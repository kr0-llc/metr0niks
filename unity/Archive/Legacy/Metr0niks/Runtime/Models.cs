using System.Collections.Generic;
using UnityEngine;
using Metr0niks.Micro;
using UnityEngine.Rendering;

namespace Metr0niks
{
    public enum ModelStyle { Blocky, Rounded, Voxel, Micro }

    // Transforms a view animates. Every model is built in code from a few parts so a style is a different
    // mesh choice, not a different rig.
    public sealed class Rig
    {
        public Transform Root, Body, Torso, LegL, LegR, ArmR, ArmL, Spike, Mortar, Barrel, Shield;
        public readonly List<Renderer> Renderers = new List<Renderer>();
        public Light Muzzle;
    }

    public static class Models
    {
        public static Material Mat;   // the Voxel shader material all models share
        static readonly Dictionary<(Vector3, uint), Mesh> voxMeshes = new Dictionary<(Vector3, uint), Mesh>();
        static readonly Dictionary<uint, Material> mats = new Dictionary<uint, Material>();

        public static Material ColorMat(Color c, float emission = 0)
        {
            uint key = (uint)(Mathf.RoundToInt(c.r * 255) << 16 | Mathf.RoundToInt(c.g * 255) << 8 | Mathf.RoundToInt(c.b * 255)) ^ (uint)(emission * 1000) << 24;
            if (mats.TryGetValue(key, out var m) && m != null) { return m; }
            m = new Material(Mat) { name = "part " + ColorUtility.ToHtmlStringRGB(c) };
            m.SetColor("_Tint", c);
            m.SetFloat("_Emission", emission);
            baseEmission[m] = emission;
            if (look != null) { m.CopyPropertiesFromMaterial(look); m.SetColor("_Tint", c); m.SetFloat("_Saturation", Mathf.Max(1, look.GetFloat("_Saturation"))); }
            m.SetFloat("_Emission", emission + EmissionBoost);
            m.SetFloat("_Micro", 0);   // the lattice belongs to the world and the street, not to parts
            mats[key] = m;
            return m;
        }

        // Grime Micro parts carry their own per-voxel paint and corner AO in the mesh: the shader reads the AO from
        // uv.x, draws no coarse face edges and no lattice.
        static readonly Dictionary<uint, Material> bakedMats = new Dictionary<uint, Material>();
        public static Material BakedMat(float emission)
        {
            uint key = (uint)(emission * 1000);
            if (bakedMats.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Mat) { name = "micro part e" + emission };
            if (look != null) m.CopyPropertiesFromMaterial(look);
            m.SetColor("_Tint", Color.white);
            baseEmission[m] = emission;
            m.SetFloat("_Emission", emission + EmissionBoost);
            m.SetFloat("_Saturation", look != null ? Mathf.Max(1, look.GetFloat("_Saturation")) : 1);
            Bake(m);
            bakedMats[key] = m;
            return m;
        }

        static void Bake(Material m) { m.SetFloat("_Micro", 0); m.SetFloat("_Baked", 1); m.SetFloat("_EdgeAmount", 0); }

        // Copy the look's settings (everything but tint and emission) onto every cached part material.
        // Characters keep full saturation and get the look's glow boost, so they read against any city.
        public static float EmissionBoost;
        static readonly Dictionary<Material, float> baseEmission = new Dictionary<Material, float>();

        static Material look;
        public static void SyncLook(Material lookMat)
        {
            look = lookMat;
            foreach (var m in mats.Values)
            {
                if (m == null) continue;
                var tint = m.GetColor("_Tint");
                if (!baseEmission.TryGetValue(m, out var em)) baseEmission[m] = em = m.GetFloat("_Emission");
                m.CopyPropertiesFromMaterial(lookMat);
                m.SetColor("_Tint", tint); m.SetFloat("_Emission", em + EmissionBoost);
                m.SetFloat("_Saturation", Mathf.Max(1, lookMat.GetFloat("_Saturation")));
                m.SetFloat("_Micro", 0);
            }
            foreach (var m in bakedMats.Values)
            {
                if (m == null) continue;
                baseEmission.TryGetValue(m, out var em);
                m.CopyPropertiesFromMaterial(lookMat);
                m.SetColor("_Tint", Color.white); m.SetFloat("_Emission", em + EmissionBoost);
                m.SetFloat("_Saturation", Mathf.Max(1, lookMat.GetFloat("_Saturation")));
                Bake(m);
            }
        }

        static Transform Node(Transform parent, string name, Vector3 pos)
        {
            var t = new GameObject(name).transform; t.SetParent(parent, false); t.localPosition = pos; return t;
        }

        enum Shape { Box, Round, Cyl }

        static Transform Part(Rig rig, Transform parent, string name, ModelStyle style, Shape shape, Vector3 pos, Vector3 size, Color col, float emission = 0, Quaternion? rot = null)
        {
            var go = new GameObject(name); var t = go.transform; t.SetParent(parent, false); t.localPosition = pos; t.localRotation = rot ?? Quaternion.identity;
            var mf = go.AddComponent<MeshFilter>(); var mr = go.AddComponent<MeshRenderer>();
            if (style == ModelStyle.Micro)
            {
                var ms = shape == Shape.Cyl ? Micro.Shape.Cylinder : shape == Shape.Round ? Micro.Shape.Sphere : Micro.Shape.Box;
                mf.sharedMesh = MicroParts.Get(ms, size, col, emission > 0, t.position.y);
                mr.sharedMaterial = BakedMat(emission);
            }
            else if (style == ModelStyle.Voxel)
            {
                mf.sharedMesh = VoxMesh(size, col);
                mr.sharedMaterial = ColorMat(Color.white, emission);
            }
            else
            {
                Mesh mesh = MeshKit.Cube;
                if (style == ModelStyle.Rounded) mesh = shape == Shape.Cyl ? MeshKit.Cylinder : shape == Shape.Round ? MeshKit.Sphere : MeshKit.Capsule;
                else if (shape == Shape.Cyl) mesh = MeshKit.Cylinder;
                mf.sharedMesh = mesh;
                var s = size;
                if (mesh == MeshKit.Cylinder) s = new Vector3(size.x, size.y * .5f, size.z);   // the unit cylinder is 2 tall
                if (mesh == MeshKit.Capsule) s = new Vector3(size.x, size.y * .5f, size.z);
                t.localScale = s;
                mr.sharedMaterial = ColorMat(col, emission);
            }
            mr.shadowCastingMode = ShadowCastingMode.On;
            rig.Renderers.Add(mr);
            return t;
        }

        // A box built from small cubes with a little colour noise and chipped corners: the "voxel-built" style.
        static Mesh VoxMesh(Vector3 size, Color col)
        {
            uint ck = (uint)(Mathf.RoundToInt(col.r * 255) << 16 | Mathf.RoundToInt(col.g * 255) << 8 | Mathf.RoundToInt(col.b * 255));
            if (voxMeshes.TryGetValue((size, ck), out var cached)) return cached;
            const float V = .12f;
            int nx = Mathf.Max(1, Mathf.RoundToInt(size.x / V)), ny = Mathf.Max(1, Mathf.RoundToInt(size.y / V)), nz = Mathf.Max(1, Mathf.RoundToInt(size.z / V));
            var verts = new List<Vector3>(); var norms = new List<Vector3>(); var cols = new List<Color32>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            bool Solid(int x, int y, int z)
            {
                if (x < 0 || y < 0 || z < 0 || x >= nx || y >= ny || z >= nz) return false;
                int edges = (x == 0 || x == nx - 1 ? 1 : 0) + (y == 0 || y == ny - 1 ? 1 : 0) + (z == 0 || z == nz - 1 ? 1 : 0);
                return !(edges == 3 && nx > 2 && ny > 2 && nz > 2);   // chip the corners
            }
            var off = new Vector3(-nx * V * .5f, -ny * V * .5f, -nz * V * .5f);
            Vector3[] dirs = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            for (int z = 0; z < nz; z++)
                for (int y = 0; y < ny; y++)
                    for (int x = 0; x < nx; x++)
                    {
                        if (!Solid(x, y, z)) continue;
                        float j = .86f + .22f * Sim.World.Hash(x * 3 + 1, y * 5 + 2, z * 7 + (int)ck);
                        Color32 c = new Color(col.r * j, col.g * j, col.b * j, 1);
                        var o = off + new Vector3(x, y, z) * V;
                        foreach (var n in dirs)
                        {
                            if (Solid(x + (int)n.x, y + (int)n.y, z + (int)n.z)) continue;
                            Vector3 u, v, p = o;
                            if (n == Vector3.right) { u = Vector3.up; v = Vector3.forward; p += Vector3.right * V; }
                            else if (n == Vector3.left) { u = Vector3.forward; v = Vector3.up; }
                            else if (n == Vector3.up) { u = Vector3.forward; v = Vector3.right; p += Vector3.up * V; }
                            else if (n == Vector3.down) { u = Vector3.right; v = Vector3.forward; }
                            else if (n == Vector3.forward) { u = Vector3.right; v = Vector3.up; p += Vector3.forward * V; }
                            else { u = Vector3.up; v = Vector3.right; }
                            u *= V; v *= V; int b = verts.Count;
                            verts.Add(p); verts.Add(p + u); verts.Add(p + u + v); verts.Add(p + v);
                            for (int k = 0; k < 4; k++) { norms.Add(n); cols.Add(c); }
                            uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(1, 0)); uvs.Add(new Vector2(1, 1)); uvs.Add(new Vector2(0, 1));
                            tris.Add(b); tris.Add(b + 1); tris.Add(b + 2); tris.Add(b); tris.Add(b + 2); tris.Add(b + 3);
                        }
                    }
            var m = new Mesh { name = "vox part", indexFormat = IndexFormat.UInt32 };
            m.SetVertices(verts); m.SetNormals(norms); m.SetColors(cols); m.SetUVs(0, uvs); m.SetTriangles(tris, 0); m.RecalculateBounds();
            voxMeshes[(size, ck)] = m;
            return m;
        }

        // Test hook: forget every cached material and mesh (and destroy them), so static state does not leak between tests.
        public static void ResetCaches()
        {
            foreach (var m in mats.Values) if (m != null) Object.DestroyImmediate(m);
            foreach (var m in bakedMats.Values) if (m != null) Object.DestroyImmediate(m);
            foreach (var m in voxMeshes.Values) if (m != null) Object.DestroyImmediate(m);
            mats.Clear(); bakedMats.Clear(); voxMeshes.Clear(); baseEmission.Clear(); look = null;
        }

        // Measurement hook: cold bake time and triangles of each rig kind in the Micro style. Every kind is baked in
        // an isolated mesh cache (MicroParts.Isolate), so it is safe in Play mode: live rigs keep their meshes.
        public static string BakeReport()
        {
            var root = new GameObject("bake report").transform;
            var kinds = new (string, System.Func<Rig>)[]
            {
                ("mech", () => Mech(root, ModelStyle.Micro, new Color(.88f, .44f, .17f))), ("bot", () => Bot(root, ModelStyle.Micro)), ("loader", () => Loader(root, ModelStyle.Micro)),
                ("scuttler", () => Scuttler(root, ModelStyle.Micro)), ("bulwark", () => Bulwark(root, ModelStyle.Micro)), ("sniper", () => Sniper(root, ModelStyle.Micro)),
            };
            var sb = new System.Text.StringBuilder();
            foreach (var (name, make) in kinds)
            {
                using var scope = MicroParts.Isolate();
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var rig = make();
                double ms = sw.Elapsed.TotalMilliseconds;
                int tris = 0, verts = 0;
                foreach (var r in rig.Renderers) { var mesh = r.GetComponent<MeshFilter>().sharedMesh; tris += (int)(mesh.GetIndexCount(0) / 3); verts += mesh.vertexCount; }
                sb.Append(name + ": bake_ms=" + ms.ToString("F1") + " tris=" + tris + " verts=" + verts + " parts=" + rig.Renderers.Count + "; ");
                Object.DestroyImmediate(rig.Root.gameObject);
            }
            Object.DestroyImmediate(root.gameObject);
            return sb.ToString();
        }

        static readonly Color Navy = new Color(.15f, .19f, .29f), GovDark = new Color(.09f, .1f, .13f), Steel = new Color(.36f, .38f, .44f), Hazard = new Color(.85f, .66f, .23f), PoliceWhite = new Color(.84f, .85f, .89f);
        static readonly Color Gunmetal = new Color(.29f, .31f, .34f), Dark = new Color(.16f, .17f, .19f), Glass = new Color(.25f, .84f, .91f);

        // Tim-o's canon palette (art/characters/tim-o/canon/hero-v1.webp, the board B hero): salmon body, sage panels,
        // cream joints and eye ring, a dark lens. The Micro style paints the same part tree with it.
        static readonly Color Salmon = Hex(0xEE9F78), Sage = Hex(0x8DB59C), Cream = Hex(0xD9C7A0), GunGrey = Hex(0x4B4E55), GunDark = Hex(0x2E3036), Lens = Hex(0x15181D), SpikeGrey = Hex(0x6A6D72);
        static Color Hex(uint rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);

        public static Rig Mech(Transform parent, ModelStyle s, Color accent)
        {
            bool mc = s == ModelStyle.Micro;   // canon colours and a round, reactor-backed Tim-o
            Color body = mc ? Salmon : Gunmetal, shinC = mc ? Salmon : Dark, panel = mc ? (accent == EntityViews.P1 ? Sage : accent) : accent, chestC = mc ? Salmon : accent;
            Color gun = mc ? GunDark : Dark, steel = mc ? GunGrey : Gunmetal, hipC = mc ? Cream : Dark;
            var r = new Rig();
            r.Root = Node(parent, "mech", Vector3.zero);
            r.Body = Node(r.Root, "body", Vector3.zero);
            r.LegL = Node(r.Body, "leg L", new Vector3(-.22f, .72f, 0));
            r.LegR = Node(r.Body, "leg R", new Vector3(.22f, .72f, 0));
            foreach (var leg in new[] { r.LegL, r.LegR })
            {
                Part(r, leg, "thigh", s, Shape.Box, new Vector3(0, -.2f, 0), new Vector3(.2f, .42f, .24f), body);
                Part(r, leg, "shin", s, Shape.Box, new Vector3(0, -.52f, .04f), new Vector3(.17f, .36f, .2f), shinC);
                if (mc) Part(r, leg, "knee pad", s, Shape.Round, new Vector3(0, -.3f, .1f), new Vector3(.2f, .19f, .15f), Sage);
                Part(r, leg, "foot", s, Shape.Box, new Vector3(0, -.68f, .08f), new Vector3(.24f, .1f, .38f), mc ? Salmon : Gunmetal);
                if (mc) Part(r, leg, "toe cap", s, Shape.Box, new Vector3(0, -.66f, .26f), new Vector3(.26f, .08f, .08f), Sage);
            }
            Part(r, r.Body, "hip", s, mc ? Shape.Round : Shape.Box, new Vector3(0, .78f, 0), mc ? new Vector3(.5f, .26f, .36f) : new Vector3(.56f, .2f, .32f), mc ? Salmon : Dark);
            r.Torso = Node(r.Body, "torso", new Vector3(0, 1.08f, 0));
            Part(r, r.Torso, "chest", s, mc ? Shape.Round : Shape.Box, new Vector3(0, 0, 0), mc ? new Vector3(.68f, .56f, .6f) : new Vector3(.64f, .44f, .54f), chestC);
            if (mc)
            {
                // the swoosh over the top, the chin plate, and the eye: cream ring round a dark lens
                Part(r, r.Torso, "swoosh", s, Shape.Box, new Vector3(0, .24f, -.02f), new Vector3(.5f, .08f, .5f), Sage, 0, Quaternion.Euler(0, 0, -10));
                Part(r, r.Torso, "chin plate", s, Shape.Box, new Vector3(0, -.14f, .26f), new Vector3(.42f, .12f, .2f), Sage);
                Part(r, r.Torso, "eye ring", s, Shape.Cyl, new Vector3(0, .06f, .27f), new Vector3(.2f, .06f, .2f), Cream, 0, Quaternion.Euler(90, 0, 0));
                Part(r, r.Torso, "eye lens", s, Shape.Round, new Vector3(0, .06f, .3f), new Vector3(.13f, .13f, .07f), Lens);
            }
            else Part(r, r.Torso, "cockpit", s, Shape.Box, new Vector3(0, .06f, .28f), new Vector3(.34f, .14f, .06f), Glass, 1.4f);
            Part(r, r.Torso, "back", s, Shape.Box, new Vector3(0, .04f, -.32f), new Vector3(.44f, .3f, .14f), mc ? Salmon : Gunmetal);
            if (mc)
            {
                // the reactor pack: two tall cylinders with cream caps (the canon silhouette, and the 1.6 m top)
                foreach (float x in new[] { -.15f, .15f })
                {
                    Part(r, r.Torso, "reactor", s, Shape.Cyl, new Vector3(x, .2f, -.42f), new Vector3(.18f, .5f, .18f), Salmon);
                    Part(r, r.Torso, "reactor cap", s, Shape.Cyl, new Vector3(x, .47f, -.42f), new Vector3(.19f, .05f, .19f), Cream, .35f);
                }
            }
            r.Mortar = Part(r, r.Torso, "mortar", s, Shape.Box, new Vector3(-.16f, .32f, -.12f), new Vector3(.26f, .18f, .3f), steel);
            // the other styles scale the mortar box by its size, which also scales its tube child; Micro has no scaled parts, so it gets the scaled size
            if (mc) Part(r, r.Mortar, "tube", s, Shape.Cyl, new Vector3(0, .09f, .09f), new Vector3(.14f, .2f, .14f), gun, 0, Quaternion.Euler(-35, 0, 0));
            else Part(r, r.Mortar, "tube", s, Shape.Cyl, new Vector3(0, .5f, .3f), new Vector3(.6f, .8f, .6f), Dark, 0, Quaternion.Euler(-35, 0, 0));
            r.ArmR = Node(r.Torso, "arm R (minigun)", new Vector3(.44f, 0, .02f));
            Part(r, r.ArmR, "shoulder", s, Shape.Round, new Vector3(0, .08f, 0), mc ? new Vector3(.25f, .22f, .26f) : new Vector3(.22f, .22f, .22f), panel);
            Part(r, r.ArmR, "gun", s, Shape.Box, new Vector3(0, -.06f, .2f), new Vector3(.16f, .16f, .44f), mc ? Salmon : Dark);
            r.Barrel = Part(r, r.ArmR, "barrel", s, Shape.Cyl, new Vector3(0, -.06f, .5f), new Vector3(.08f, .28f, .08f), mc ? GunDark : Gunmetal, 0, Quaternion.Euler(90, 0, 0));
            r.ArmL = Node(r.Torso, "arm L (pile-bunker)", new Vector3(-.46f, -.02f, .02f));
            Part(r, r.ArmL, "shoulder", s, Shape.Round, new Vector3(0, .1f, 0), mc ? new Vector3(.27f, .24f, .28f) : new Vector3(.24f, .24f, .24f), panel);
            Part(r, r.ArmL, "bunker", s, Shape.Box, new Vector3(0, -.08f, .16f), new Vector3(.22f, .22f, .42f), mc ? Salmon : Gunmetal);
            r.Spike = Node(r.ArmL, "spike", new Vector3(0, -.08f, .36f));
            Part(r, r.Spike, "spike", s, Shape.Cyl, new Vector3(0, 0, .1f), new Vector3(.07f, .3f, .07f), mc ? SpikeGrey : new Color(.85f, .85f, .8f), 0, Quaternion.Euler(90, 0, 0));
            var lg = new GameObject("muzzle light").AddComponent<Light>();
            lg.transform.SetParent(r.Barrel, false); lg.type = LightType.Point; lg.range = 3; lg.intensity = 0; lg.color = new Color(1, .75f, .4f); lg.shadows = LightShadows.None;
            r.Muzzle = lg;
            return r;
        }

        public static Rig Bot(Transform parent, ModelStyle s)
        {
            bool mc = s == ModelStyle.Micro; var r = new Rig(); var c = mc ? Navy : new Color(.55f, .27f, .22f);
            r.Root = Node(parent, "patrol bot", Vector3.zero); r.Body = Node(r.Root, "body", Vector3.zero);
            Part(r, r.Body, "tread L", s, Shape.Box, new Vector3(-.3f, .14f, 0), new Vector3(.18f, .26f, .8f), Dark);
            Part(r, r.Body, "tread R", s, Shape.Box, new Vector3(.3f, .14f, 0), new Vector3(.18f, .26f, .8f), Dark);
            Part(r, r.Body, "hull", s, Shape.Box, new Vector3(0, .42f, 0), new Vector3(.56f, .34f, .7f), c);
            r.Torso = Node(r.Body, "turret", new Vector3(0, mc ? .92f : .7f, 0));
            if (mc) Part(r, r.Body, "neck", s, Shape.Box, new Vector3(0, .68f, 0), new Vector3(.2f, .3f, .2f), Steel);   // the Micro bot stands as tall as Tune.BotHeight
            Part(r, r.Torso, "dome", s, Shape.Round, Vector3.zero, new Vector3(.42f, .26f, .42f), mc ? Steel : Gunmetal);
            Part(r, r.Torso, "eye", s, Shape.Box, new Vector3(0, .02f, .2f), new Vector3(.2f, .07f, .05f), new Color(1, .35f, .29f), 1.6f);
            r.Barrel = Part(r, r.Torso, "barrel", s, Shape.Cyl, new Vector3(0, 0, .36f), new Vector3(.08f, .32f, .08f), Dark, 0, Quaternion.Euler(90, 0, 0));
            return r;
        }

        public static Rig Loader(Transform parent, ModelStyle s)
        {
            bool mc = s == ModelStyle.Micro; var r = new Rig(); var c = mc ? Navy : new Color(.69f, .59f, .2f);
            r.Root = Node(parent, "heavy loader", Vector3.zero); r.Body = Node(r.Root, "body", Vector3.zero);
            Part(r, r.Body, "tread L", s, Shape.Box, new Vector3(-.48f, .2f, 0), new Vector3(.26f, .4f, 1.3f), Dark);
            Part(r, r.Body, "tread R", s, Shape.Box, new Vector3(.48f, .2f, 0), new Vector3(.26f, .4f, 1.3f), Dark);
            Part(r, r.Body, "chassis", s, Shape.Box, new Vector3(0, .62f, -.1f), new Vector3(.86f, .5f, 1.1f), c);
            Part(r, r.Body, "ore bin", s, Shape.Box, new Vector3(0, 1.02f, -.25f), new Vector3(.8f, .32f, .7f), mc ? GovDark : new Color(.4f, .37f, .33f));
            Part(r, r.Body, "cab", s, Shape.Box, new Vector3(0, 1.0f, .32f), new Vector3(.5f, .36f, .3f), mc ? Steel : Gunmetal);
            r.Torso = Node(r.Body, "plow", new Vector3(0, .42f, .7f));
            Part(r, r.Torso, "plow", s, Shape.Box, Vector3.zero, new Vector3(1.2f, .56f, .14f), mc ? Hazard : new Color(.85f, .76f, .3f));
            r.Barrel = Part(r, r.Body, "beacon", s, Shape.Round, new Vector3(0, 1.26f, .32f), new Vector3(.14f, .14f, .14f), new Color(1, .5f, .1f), 1.5f);
            return r;
        }

        // Scuttler: a small amber crawler; the sim's Flash state pulses it white before the blast.
        public static Rig Scuttler(Transform parent, ModelStyle s)
        {
            bool mc = s == ModelStyle.Micro; var r = new Rig(); var c = mc ? Hazard : new Color(.84f, .63f, .16f);
            r.Root = Node(parent, "scuttler", Vector3.zero); r.Body = Node(r.Root, "body", Vector3.zero);
            r.LegL = Node(r.Body, "leg L", new Vector3(-.16f, .2f, 0)); r.LegR = Node(r.Body, "leg R", new Vector3(.16f, .2f, 0));
            foreach (var leg in new[] { r.LegL, r.LegR }) Part(r, leg, "leg", s, Shape.Box, new Vector3(0, -.1f, 0), new Vector3(.08f, .2f, .3f), Dark);
            Part(r, r.Body, "shell", s, Shape.Round, new Vector3(0, .34f, 0), new Vector3(.4f, .26f, .5f), c);
            Part(r, r.Body, "charge", s, Shape.Box, new Vector3(0, .5f, -.05f), new Vector3(.2f, .1f, .24f), new Color(1, .3f, .22f), 1.2f);
            Part(r, r.Body, "eye", s, Shape.Box, new Vector3(0, .36f, .24f), new Vector3(.2f, .06f, .05f), new Color(1, .35f, .29f), 1.6f);
            return r;
        }

        // Bulwark: the loader body with a riot-shield slab on the front arc. The view hides the slab while the shield is broken.
        public static Rig Bulwark(Transform parent, ModelStyle s)
        {
            var r = Loader(parent, s);
            r.Root.name = "bulwark";
            r.Shield = Node(r.Body, "shield", new Vector3(0, .8f, 1.0f));
            Part(r, r.Shield, "slab", s, Shape.Box, Vector3.zero, new Vector3(1.5f, 1.15f, .12f), s == ModelStyle.Micro ? PoliceWhite : new Color(.43f, .47f, .53f));
            if (s == ModelStyle.Micro) Part(r, r.Shield, "band", s, Shape.Box, new Vector3(0, -.22f, .07f), new Vector3(1.5f, .1f, .04f), Hazard);
            Part(r, r.Shield, "window", s, Shape.Box, new Vector3(0, .3f, .07f), new Vector3(.9f, .14f, .04f), Glass, 1f);
            return r;
        }

        public static Rig Sniper(Transform parent, ModelStyle s)
        {
            var r = new Rig(); var c = new Color(.25f, .84f, .91f);
            r.Root = Node(parent, "bounty sniper", Vector3.zero); r.Body = Node(r.Root, "body", Vector3.zero);
            r.LegL = Node(r.Body, "leg L", new Vector3(-.14f, .45f, 0)); r.LegR = Node(r.Body, "leg R", new Vector3(.14f, .45f, 0));
            foreach (var leg in new[] { r.LegL, r.LegR }) Part(r, leg, "leg", s, Shape.Box, new Vector3(0, -.22f, 0), new Vector3(.1f, .45f, .12f), Dark);
            r.Torso = Node(r.Body, "torso", new Vector3(0, s == ModelStyle.Micro ? .61f : .7f, 0));
            Part(r, r.Torso, "body", s, Shape.Box, Vector3.zero, new Vector3(.36f, .42f, .3f), s == ModelStyle.Micro ? GovDark : Gunmetal);
            Part(r, r.Torso, "hood", s, Shape.Round, new Vector3(0, .28f, 0), new Vector3(.3f, .22f, .3f), c);
            Part(r, r.Torso, "scope", s, Shape.Box, new Vector3(0, .28f, .16f), new Vector3(.16f, .06f, .05f), new Color(1, .35f, .29f), 2f);
            r.Barrel = Part(r, r.Torso, "rifle", s, Shape.Cyl, new Vector3(.12f, .05f, .5f), new Vector3(.06f, .9f, .06f), Dark, 0, Quaternion.Euler(90, 0, 0));
            return r;
        }
    }
}
