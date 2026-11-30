// SailOut: the Undercity remade with the Neon packs (kr0 2026-11-30: "remake undercity but with our new assets").
// Reads Hardlight's own authored map (Assets/Hardlight/Resources/Maps/undercity.json) through Hardlight's engine-free generator, so the
// streets, avenue, transit deck, podium, mound, kerbs and relays are the game's, metre for metre. Then:
//   - everything that is not a building is meshed from the voxels into one walkable ground (toon, vertex colours from the ink palette);
//   - every building lot (and every big filler box) is cut out and replaced by a Neon premade building fitted to the lot;
//   - street-facing slum facades get Neon Ads screens and holograms.
// Reads Hardlight code, never changes it. View only: no rules, nothing hashed.
using System;
using System.Collections.Generic;
using System.Linq;
using Hardlight.Gen;
using Hardlight.Gen.Maps;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SailOut.EditorTools
{
    public static class SoUndercity
    {
        const string Premade = "Assets/_DLNK/Neon City/[Prefabs]/City Builder/1_Premade/";
        const string Ads = "Assets/_DLNK/Neon props - Ads/[Prefabs]/";
        static readonly string[] BuildingDirs =
        {
            "Neon Buildings/Decorative/Buildings", "Neon Buildings/Realistic/Buildings", "Essential/Decorative/Building",
        };
        static readonly string[] AdDirs = { "Screen Vertical", "Screen Curved Vertical", "Holo Flat Vertical", "Screen Wide", "Holo Flat Wide", "Neon Basic", "Screen Square", "Holo Flat Logo" };

        sealed class Piece { public GameObject Prefab; public Vector3 Size, Center; public float MinY; public string Name; }
        sealed class Slot { public int X, Z, W, D, Y0, Top, Band; public bool Slum; public int Faces; }

        [MenuItem("Metr0niks/SailOut/Build Neon Undercity")]
        public static string BuildMenu() => Build().Name;

        public static SoLevel Build()
        {
            var spec = AuthoredMap.Load("undercity");
            var lv = AuthoredMap.Build(spec, UcKitShapes.Provider, AuthoredMap.MapSeed);
            var g = lv.Grid;
            var u = lv.Under;
            var rng = new System.Random(1130);

            // 1. The building slots: kit lots and the big filler boxes. Each gets its real height from the voxels before it is cut.
            var slots = new List<Slot>();
            foreach (var l in u.Lots)
            {
                bool kit = l.Kind == UcLotKind.Kit;
                int x = kit ? l.KX : l.X, z = kit ? l.KZ : l.Z, w = kit ? l.KW : l.W, d = kit ? l.KD : l.D, y0 = 1 + (kit ? l.Y : 0);
                slots.Add(new Slot { X = x, Z = z, W = w, D = d, Y0 = y0, Band = l.Band, Slum = l.Band <= 2, Faces = l.Faces });
            }
            foreach (var p in u.Prims)
                if (p[4] >= 10 && p[3] >= 6 && p[5] >= 6)
                    slots.Add(new Slot { X = p[0], Z = p[2], W = p[3], D = p[5], Y0 = 1 + p[1], Band = 4, Slum = false, Faces = 15 });
            // The uplink area's hospital and vault tower stand on the podium.
            foreach (var b in new[] { lv.Hospital, lv.Vault })
                if (b != null) slots.Add(new Slot { X = b[0], Z = b[1], W = b[2], D = b[3], Y0 = 1 + RaidGen.PodY, Band = 5, Faces = 15 });
            var cut = new VoxelGrid(g.W, g.H, g.D, g.VoxPerM);
            Array.Copy(g.Cells, cut.Cells, g.Cells.Length);
            foreach (var s in slots)
            {
                s.Top = s.Y0;
                for (int x = Math.Max(0, s.X); x < Math.Min(g.W, s.X + s.W); x++)
                    for (int z = Math.Max(0, s.Z); z < Math.Min(g.D, s.Z + s.D); z++)
                        for (int y = s.Y0; y < g.H; y++)
                            if (g.Get(x, y, z) != 0) { s.Top = Math.Max(s.Top, y + 1); cut.Cells[cut.Index(x, y, z)] = 0; }
            }
            slots.RemoveAll(s => s.Top - s.Y0 < 4);

            // 2. The scene: night stage, the ground mesh, the buildings, the ads.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SoSceneBuilder.Stage(false);
            RenderSettings.fogDensity = 0.0035f;
            RenderSettings.ambientLight = new Color(0.45f, 0.37f, 0.62f);   // the city glow lifts the shadows: facades read at night
            var root = new GameObject("Neon Undercity");
            Ground(cut, root.transform);

            var pieces = Pieces();
            bakes.Clear(); lore = null;
            string bagPath = SoSceneBuilder.LevelDir + "/NeonUndercity_Buildings.asset";
            AssetDatabase.DeleteAsset(bagPath);
            bakeBag = ScriptableObject.CreateInstance<SoMeshBag>();
            AssetDatabase.CreateAsset(bakeBag, bagPath);
            var bRoot = new GameObject("Buildings").transform; bRoot.SetParent(root.transform);
            int placed = 0;
            foreach (var s in slots) if (Place(s, pieces, bRoot, rng)) placed++;

            var adRoot = new GameObject("Neon Ads").transform; adRoot.SetParent(root.transform);
            int ads = AdsOn(slots, AdPieces(), adRoot, rng);

            var dRoot = new GameObject("Dressing").transform; dRoot.SetParent(root.transform);
            int lamps = Lamps(cut, lv, dRoot, rng);
            int cars = Cars(cut, lv, dRoot, rng);
            int deck = DeckAds(lv, AdPieces(), dRoot, rng);
            int lines = StreetLines(cut, lv, dRoot);
            int sky = SkyRoute(g, lv, dRoot, rng);
            Physics.SyncTransforms();
            int ring = UplinkScreens(lv, AdPieces(), dRoot, rng);
            int glow = SignLights(root.transform, rng);
            LevelPost(root.transform);
            Uplink(lv, dRoot);
            int quiet = Quiet(root.transform, glow);
            AssetDatabase.SaveAssets();

            var spawn = new GameObject("SailOut Spawn");
            spawn.transform.SetPositionAndRotation(new Vector3(spec.Insert.X + 6, 1, spec.Insert.Z), Quaternion.Euler(0, 90, 0));   // facing east, up the district

            string dst = SoSceneBuilder.LevelDir + "/NeonUndercity.unity";
            EditorSceneManager.SaveScene(scene, dst);
            return new SoLevel { Name = "Neon Undercity", Scene = dst, Note = $"Hardlight's Undercity map: {placed} buildings, {ads + deck} ads, {lamps} lamps, {cars} cars, {sky} sky pieces" };
        }

        // The voxels minus the buildings, greedy-meshed per 64 m tile (4 x 4 chunks) with a collider each.
        static void Ground(VoxelGrid g, Transform parent)
        {
            var mats = new[] { Load<Material>("Assets/_DLNK/Neon City/Source/Materials/Generic/Asphalt/AsphaltWater00.mat") ?? GroundMaterial(),
                               Load<Material>("Assets/_DLNK/Neon City/Source/Materials/Generic/Tiles/DiamondConcrete00.mat") ?? GroundMaterial() };
            var buf = new MeshBuffers();
            var meshes = new List<Mesh>();
            var gRoot = new GameObject("Ground").transform; gRoot.SetParent(parent);
            for (int tx = 0; tx < g.ChunksX; tx += 4)
                for (int tz = 0; tz < g.ChunksZ; tz += 4)
                {
                    var pos = new List<Vector3>(); var nrm = new List<Vector3>(); var uv = new List<Vector2>(); var top = new List<int>(); var side = new List<int>();
                    for (int cx = tx; cx < Math.Min(tx + 4, g.ChunksX); cx++)
                        for (int cz = tz; cz < Math.Min(tz + 4, g.ChunksZ); cz++)
                        {
                            GreedyMesher.MeshChunk(g, cx, cz, buf, Night, Ink.Glows);
                            int b = pos.Count;
                            for (int i = 0; i < buf.Vertices; i++)
                            {
                                var v3 = new Vector3(buf.Pos[3 * i], buf.Pos[3 * i + 1], buf.Pos[3 * i + 2]);
                                var n3 = new Vector3(buf.Nrm[3 * i], buf.Nrm[3 * i + 1], buf.Nrm[3 * i + 2]);
                                pos.Add(v3); nrm.Add(n3);
                                // World-space UVs: wet asphalt tiles every 8 m on top, concrete every 6 m up the sides.
                                uv.Add(n3.y > 0.5f ? new Vector2(v3.x / 8f, v3.z / 8f) : new Vector2((Mathf.Abs(n3.x) > 0.5f ? v3.z : v3.x) / 6f, v3.y / 6f));
                            }
                            for (int q = 0; q < buf.Idx.Count; q += 6)
                            {
                                var list = buf.Nrm[3 * buf.Idx[q] + 1] > 0.5f ? top : side;
                                for (int k = 0; k < 6; k++) list.Add(b + buf.Idx[q + k]);
                            }
                        }
                    if (top.Count + side.Count == 0) continue;
                    var m = new Mesh { name = $"ground_{tx}_{tz}", indexFormat = IndexFormat.UInt32 };
                    m.SetVertices(pos); m.SetNormals(nrm); m.SetUVs(0, uv); m.subMeshCount = 2;
                    m.SetTriangles(top, 0); m.SetTriangles(side, 1); m.RecalculateBounds(); m.RecalculateTangents();
                    meshes.Add(m);
                    var go = new GameObject(m.name);
                    go.transform.SetParent(gRoot);
                    go.AddComponent<MeshFilter>().sharedMesh = m;
                    go.AddComponent<MeshRenderer>().sharedMaterials = mats;
                    go.AddComponent<MeshCollider>().sharedMesh = m;
                    go.isStatic = true;
                }
            // The meshes live in one asset beside the level (both generated, both out of git).
            string path = SoSceneBuilder.LevelDir + "/NeonUndercity_Ground.asset";
            AssetDatabase.DeleteAsset(path);
            var holder = ScriptableObject.CreateInstance<SoMeshBag>();
            AssetDatabase.CreateAsset(holder, path);
            foreach (var m in meshes) AssetDatabase.AddObjectToAsset(m, holder);
            AssetDatabase.SaveAssets();
        }

        // Hardlight's inks are paper and ink; at night in Neon the same inks go dark slate with a violet cast, glow inks keep their colour.
        static uint[] night;
        static uint[] Night
        {
            get
            {
                if (night != null) return night;
                night = new uint[Ink.Rgb.Length];
                for (int i = 0; i < night.Length; i++)
                {
                    uint c = Ink.Rgb[i];
                    float r = ((c >> 16) & 255) / 255f, gg = ((c >> 8) & 255) / 255f, b = (c & 255) / 255f;
                    if (!Ink.Glows((byte)i)) { r = 0.05f + r * 0.1f; gg = 0.045f + gg * 0.09f; b = 0.08f + b * 0.13f; }
                    night[i] = ((uint)(r * 255) << 16) | ((uint)(gg * 255) << 8) | (uint)(b * 255);
                }
                return night;
            }
        }

        static Material GroundMaterial()
        {
            var m = SoSceneBuilder.Mat("SoUndercityGround", Shader.Find("FlatKit/Stylized Surface"), Color.white, new Color(0.35f, 0.3f, 0.5f));
            m.SetFloat("_VertexColorsEnabled", 1); m.EnableKeyword("DR_VERTEX_COLORS_ON");
            m.SetColor("_BaseColor", new Color(0.55f, 0.5f, 0.68f));          // night asphalt under the moon; the inks multiply in
            m.SetColor("_ColorDim", new Color(0.12f, 0.09f, 0.2f));
            EditorUtility.SetDirty(m);
            return m;
        }

        static List<Piece> Pieces()
        {
            var list = new List<Piece>();
            foreach (var dir in BuildingDirs)
                foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { Premade + dir }))
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    if (path.Contains("Optimized")) continue;
                    var p = Measure(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                    if (p == null || p.Size.x > 60 || p.Size.z > 60 || p.Size.y < 8) continue;   // the 122 m city blocks and the platform are not single lots
                    list.Add(p);
                }
            return list;
        }

        static List<Piece> AdPieces()
        {
            var list = new List<Piece>();
            foreach (var dir in AdDirs)
                foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { Ads + dir }))
                {
                    var p = Measure(AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)));
                    if (p != null) list.Add(p);
                }
            return list;
        }

        static Piece Measure(GameObject prefab)
        {
            if (!prefab) return null;
            var rs = prefab.GetComponentsInChildren<Renderer>(true).Where(r => !(r is ParticleSystemRenderer)).ToArray();
            if (rs.Length == 0) return null;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            return new Piece { Prefab = prefab, Size = b.size, Center = b.center - prefab.transform.position, MinY = b.min.y - prefab.transform.position.y, Name = prefab.name };
        }

        // The piece whose shape is nearest the lot's (height over width), from the best few for variety; scaled to the lot,
        // stretched in height by at most a third either way, and turned so its long side runs along the lot's.
        static readonly Dictionary<(GameObject, bool), (Mesh mesh, Material[] mats)> bakes = new Dictionary<(GameObject, bool), (Mesh, Material[])>();
        static SoMeshBag bakeBag;

        // Every visible mesh of the prefab (LOD 0 only) merged into one mesh, one submesh per material, in the prefab's own space.
        static (Mesh mesh, Material[] mats) Baked(Piece pc, bool low = false)
        {
            if (bakes.TryGetValue((pc.Prefab, low), out var b)) return b;
            var tmp = (GameObject)PrefabUtility.InstantiatePrefab(pc.Prefab);
            tmp.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); tmp.transform.localScale = Vector3.one;
            var skip = new HashSet<Renderer>();
            foreach (var lg in tmp.GetComponentsInChildren<LODGroup>(true))
            {
                var lods = lg.GetLODs();
                int keep = low ? lods.Length - 1 : 0;   // low: each LOD group's last level, the far version
                for (int i = 0; i < lods.Length; i++) if (i != keep) foreach (var r in lods[i].renderers) if (r) skip.Add(r);
            }
            var byMat = new Dictionary<Material, List<CombineInstance>>();
            foreach (var mf in tmp.GetComponentsInChildren<MeshFilter>(false))
            {
                var r = mf.GetComponent<MeshRenderer>();
                if (!r || !r.enabled || skip.Contains(r) || !mf.sharedMesh) continue;
                var mats = r.sharedMaterials;
                for (int sm = 0; sm < mf.sharedMesh.subMeshCount && sm < mats.Length; sm++)
                {
                    if (!mats[sm]) continue;
                    if (!byMat.TryGetValue(mats[sm], out var list)) byMat[mats[sm]] = list = new List<CombineInstance>();
                    list.Add(new CombineInstance { mesh = mf.sharedMesh, subMeshIndex = sm, transform = mf.transform.localToWorldMatrix });
                }
            }
            Object.DestroyImmediate(tmp);
            var parts = new List<CombineInstance>(); var matList = new List<Material>();
            foreach (var kv in byMat)
            {
                var part = new Mesh { indexFormat = IndexFormat.UInt32 };
                part.CombineMeshes(kv.Value.ToArray(), true, true);
                parts.Add(new CombineInstance { mesh = part, transform = Matrix4x4.identity });
                matList.Add(kv.Key);
            }
            var mesh = new Mesh { name = "bake_" + pc.Name + (low ? "_low" : ""), indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(parts.ToArray(), false, false);
            mesh.RecalculateBounds();
            foreach (var p in parts) Object.DestroyImmediate(p.mesh);
            AssetDatabase.AddObjectToAsset(mesh, bakeBag);
            b = (mesh, matList.ToArray());
            bakes[(pc.Prefab, low)] = b;
            return b;
        }

        static bool Place(Slot s, List<Piece> pieces, Transform parent, System.Random rng)
        {
            float h = s.Top - s.Y0, lw = Mathf.Max(s.W, s.D), ls = Mathf.Min(s.W, s.D);
            float want = h / ls;
            var pick = pieces.Where(p => s.Slum ? p.Size.y <= 90 : p.Size.y >= 20)
                .OrderBy(p => Mathf.Abs(Mathf.Log(want / (p.Size.y / Mathf.Min(p.Size.x, p.Size.z)))) + 0.4f * Mathf.Abs(Mathf.Log((lw / ls) / (Mathf.Max(p.Size.x, p.Size.z) / Mathf.Min(p.Size.x, p.Size.z)))))
                .Take(4).ToList();
            if (pick.Count == 0) return false;
            var pc = pick[rng.Next(pick.Count)];
            bool turn = (pc.Size.x >= pc.Size.z) != (s.W >= s.D);
            float px = turn ? pc.Size.z : pc.Size.x, pz = turn ? pc.Size.x : pc.Size.z;
            float sxz = Mathf.Min(s.W / px, s.D / pz) * 0.96f;
            float sy = sxz * Mathf.Clamp(h / (pc.Size.y * sxz), 0.75f, 1.33f);
            // One baked mesh per building type (a premade is 100 to 4000 renderers; 300 of them ran at 3 fps), a box collider round it.
            float sxzFor = Mathf.Min(s.W / px, s.D / pz) * 0.96f;
            float syFor = sxzFor * Mathf.Clamp(h / (pc.Size.y * sxzFor), 0.75f, 1.33f);
            // Near: the full mesh; far: the pack's lowest LOD levels; then culled. A box collider round it.
            var baked = Baked(pc);
            var far = Baked(pc, true);
            var go = new GameObject(pc.Name);
            go.transform.SetParent(parent);
            Renderer Part(string n, (Mesh mesh, Material[] mats) bk)
            {
                var c = new GameObject(n); c.transform.SetParent(go.transform, false);
                c.AddComponent<MeshFilter>().sharedMesh = bk.mesh;
                var r = c.AddComponent<MeshRenderer>(); r.sharedMaterials = bk.mats; r.shadowCastingMode = ShadowCastingMode.Off;
                c.isStatic = true;
                return r;
            }
            var near = Part("near", baked);
            bool hasLow = far.mesh.vertexCount > 0 && far.mesh.triangles.Length * 4 < baked.mesh.triangles.Length;
            var lowR = hasLow ? Part("far", far) : null;
            // Farther still: a box the building's size with lit windows, one draw call (a premade is 40 to 140 materials).
            var boxGo = new GameObject("box"); boxGo.transform.SetParent(go.transform, false);
            boxGo.AddComponent<MeshFilter>().sharedMesh = WindowBox(baked.mesh.bounds, go.transform, pc, sxzFor, syFor);
            var boxR = boxGo.AddComponent<MeshRenderer>(); boxR.sharedMaterial = WindowMaterial(); boxR.shadowCastingMode = ShadowCastingMode.Off;
            boxGo.isStatic = true;
            var lg = go.AddComponent<LODGroup>();
            lg.SetLODs(lowR != null
                ? new[] { new LOD(0.3f, new[] { near }), new LOD(0.12f, new[] { lowR }), new LOD(0.004f, new Renderer[] { boxR }) }
                : new[] { new LOD(0.22f, new[] { near }), new LOD(0.004f, new Renderer[] { boxR }) });
            lg.RecalculateBounds();
            var bc = go.AddComponent<BoxCollider>(); bc.center = baked.mesh.bounds.center; bc.size = baked.mesh.bounds.size;
            go.isStatic = true;
            var rot = Quaternion.Euler(0, (turn ? 90 : 0) + (rng.Next(2) * 180), 0);
            go.transform.rotation = rot;
            go.transform.localScale = new Vector3(sxz, sy, sxz);
            var c = rot * Vector3.Scale(pc.Center, new Vector3(sxz, sy, sxz));
            go.transform.position = new Vector3(s.X + s.W * 0.5f - c.x, s.Y0 - pc.MinY * sy, s.Z + s.D * 0.5f - c.z);
            foreach (var cam in go.GetComponentsInChildren<Camera>(true)) cam.enabled = false;
            return true;
        }

        // Screens and holograms on the slum's street faces and on some megablock faces, at shop-sign to mid-tower height.
        static int AdsOn(List<Slot> slots, List<Piece> ads, Transform parent, System.Random rng)
        {
            if (ads.Count == 0) return 0;
            int n = 0;
            foreach (var s in slots)
                for (int f = 0; f < 4; f++)
                {
                    if ((s.Faces & (1 << f)) == 0) continue;
                    if (rng.NextDouble() > (s.Slum ? 0.55 : 0.3)) continue;
                    var a = ads[rng.Next(ads.Count)];
                    float h = s.Top - s.Y0;
                    Vector3 normal = f == 0 ? Vector3.right : f == 1 ? Vector3.left : f == 2 ? Vector3.forward : Vector3.back;
                    float along = (f < 2 ? s.D : s.W);
                    var at = new Vector3(f == 0 ? s.X + s.W : f == 1 ? s.X : s.X + s.W * 0.5f, s.Y0 + h * (0.25f + 0.45f * (float)rng.NextDouble()),
                                         f == 2 ? s.Z + s.D : f == 3 ? s.Z : s.Z + s.D * 0.5f);
                    at += (f < 2 ? Vector3.forward : Vector3.right) * (float)((rng.NextDouble() - 0.5) * along * 0.6) + normal * 1.2f;
                    // The panel's thin side faces out of the wall.
                    bool thinX = a.Size.x < a.Size.z;
                    var rot = Quaternion.LookRotation(normal) * Quaternion.Euler(0, thinX ? 90 : 0, 0);
                    float scale = Mathf.Clamp(Mathf.Min(along * 0.5f, h * 0.35f) / Mathf.Max(a.Size.y, Mathf.Max(a.Size.x, a.Size.z)), 0.6f, 3f);
                    var go = BakedCopy(a.Prefab, parent);
                    if (!go) continue;
                    Lorify(go, a.Prefab, rng);
                    go.transform.SetPositionAndRotation(at, rot);
                    go.transform.localScale = Vector3.one * scale;
                    n++;
                }
            return n;
        }

        // The packs' own lights (hundreds in the buildings, one per car) and their cable and trail lines: off. Only the street lamps,
        // the sign glow and the Uplink light are real lights; the rest of the glow is emissive.
        static int Quiet(Transform root, int _ = 0)
        {
            int n = 0;
            var keep = new HashSet<Light>();
            foreach (var name in new[] { "Street lights", "Uplink", "Sign glow" })
            {
                var t = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == name);
                if (t) foreach (var l in t.GetComponentsInChildren<Light>(true)) keep.Add(l);
            }
            foreach (var l in root.GetComponentsInChildren<Light>(true)) if (!keep.Contains(l)) { l.enabled = false; n++; }
            foreach (var lr in root.GetComponentsInChildren<LineRenderer>(true)) { lr.enabled = false; n++; }
            foreach (var r in root.GetComponentsInChildren<Renderer>(true)) if (!(r is ParticleSystemRenderer)) r.shadowCastingMode = ShadowCastingMode.Off;
            return n;
        }

        static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);
        const string Deco = "Assets/_DLNK/Neon City/[Prefabs]/City Builder/2_Deco/";

        // The top of the ground at (x, z) in metres, from the cut grid (buildings removed).
        static int GroundTop(VoxelGrid g, int x, int z, int from = 60)
        {
            for (int y = Math.Min(from, g.H - 1); y >= 0; y--) if (g.Get(x, y, z) != 0) return y + 1;
            return 0;
        }

        static GameObject Put(string path, Transform parent, Vector3 at, float yaw, float scale)
        {
            var pf = Load<GameObject>(path);
            if (!pf) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent);
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            go.transform.localScale = Vector3.one * scale;
            return go;
        }

        static readonly Color[] LampTints = { new Color(1f, 0.31f, 0.6f), new Color(0.36f, 0.95f, 1f), new Color(1f, 0.72f, 0.35f), new Color(0.62f, 0.45f, 1f) };

        // Street lights down both kerbs of every east-west street, at mech scale (x2), each with a coloured pool of light.
        static int Lamps(VoxelGrid g, RaidLevel lv, Transform parent, System.Random rng)
        {
            var root = new GameObject("Street lights").transform; root.SetParent(parent);
            int n = 0;
            foreach (var z0 in lv.Streets ?? new int[0])
                for (int x = 10; x < g.W - 10; x += 32)
                    foreach (var z in new[] { z0 + 2, z0 + RaidGen.St - 3 })
                    {
                        if (z < 0 || z >= g.D) continue;
                        int y = GroundTop(g, x, z, 30);
                        if (y <= 0 || y > 24 || g.Get(x, y + 2, z) != 0 || g.Get(x, y + 12, z) != 0) continue;
                        var go = BakedCopy(Load<GameObject>(Deco + "Lighting/Lighting_Deco002c_lgt.prefab"), root);
                        if (!go) continue;
                        go.transform.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(0, z == z0 + 2 ? 0 : 180, 0));
                        go.transform.localScale = Vector3.one * 2f;
                        if (n % 2 == 0)   // a real light at every second lamp: the pools overlap, half the cost
                        {
                            var l = new GameObject("lamp light").AddComponent<Light>();
                            l.transform.SetParent(go.transform, false); l.transform.localPosition = new Vector3(0, 6.2f, 0);
                            l.type = LightType.Point; l.range = 40f; l.intensity = 16f; l.color = LampTints[rng.Next(LampTints.Length)]; l.shadows = LightShadows.None;
                        }
                        n++;
                    }
            return n;
        }

        // Parked cars on the kerbs and two lanes of flying traffic over every street.
        static int Cars(VoxelGrid g, RaidLevel lv, Transform parent, System.Random rng)
        {
            var root = new GameObject("Traffic").transform; root.SetParent(parent);
            string[] parked = { "UrbanCar00", "UrbanCar00b", "UrbanCar00c", "UrbanCar00d", "UrbanCar00e Variant" };
            int n = 0;
            foreach (var z0 in lv.Streets ?? new int[0])
            {
                for (int x = 20; x < g.W - 20; x += 22)
                {
                    if (rng.NextDouble() > 0.3) continue;
                    int z = z0 + (rng.Next(2) == 0 ? 5 : RaidGen.St - 6);
                    if (z < 0 || z >= g.D) continue;
                    int y = GroundTop(g, x, z, 30);
                    if (y <= 0 || y > 24 || g.Get(x, y + 1, z) != 0) continue;
                    if (Put(Deco + "Street Deco/Cars/" + parked[rng.Next(parked.Length)] + ".prefab", root, new Vector3(x, y, z), 90 + 180 * rng.Next(2), 1.8f)) n++;
                }
            }
            // Moving traffic (SoTraffic): two ground lanes and two air lanes on every east-west street, plus air lanes over the cross streets.
            var tr = root.gameObject.AddComponent<SoTraffic>();
            tr.GroundCars = parked.Select(c => Load<GameObject>(Deco + "Street Deco/Cars/" + c + ".prefab")).Where(x => x).ToArray();
            tr.AirCars = new[] { "FloatingCar00", "FloatingCar00b", "FloatingCar00c", "FloatingCar00d", "FloatingCar00e Variant" }
                .Select(c => Load<GameObject>(Deco + "Street Deco/Cars/" + c + ".prefab")).Where(x => x).ToArray();
            foreach (var z0 in lv.Streets ?? new int[0])
            {
                float zc = z0 + RaidGen.St * 0.5f;
                int gy = GroundTop(g, g.W / 2, (int)zc, 30);
                tr.Lanes.Add(new SoTraffic.Lane { From = new Vector3(0, 1, zc - 4), To = new Vector3(g.W, 1, zc - 4), Speed = 16, Cars = 3 });
                tr.Lanes.Add(new SoTraffic.Lane { From = new Vector3(g.W, 1, zc + 4), To = new Vector3(0, 1, zc + 4), Speed = 14, Cars = 3 });
                tr.Lanes.Add(new SoTraffic.Lane { From = new Vector3(0, 32 + rng.Next(10), zc - 3), To = new Vector3(g.W, 32 + rng.Next(10), zc - 3), Speed = 30, Cars = 4, Air = true });
                tr.Lanes.Add(new SoTraffic.Lane { From = new Vector3(g.W, 52 + rng.Next(14), zc + 3), To = new Vector3(0, 52 + rng.Next(14), zc + 3), Speed = 38, Cars = 4, Air = true });
                n += 22;
            }
            if (lv.Under != null)
                foreach (var cr in lv.Under.Cross)
                {
                    float xc = cr[0] + cr[1] * 0.5f;
                    tr.Lanes.Add(new SoTraffic.Lane { From = new Vector3(xc, 44 + rng.Next(20), 0), To = new Vector3(xc, 44 + rng.Next(20), g.D), Speed = 34, Cars = 3, Air = true });
                    n += 4;
                }
            return n;
        }

        // Screens along both edges of the transit deck and the station, facing the street below.
        static int DeckAds(RaidLevel lv, List<Piece> ads, Transform parent, System.Random rng)
        {
            var root = new GameObject("Deck ads").transform; root.SetParent(parent);
            var wide = ads.Where(a => Mathf.Max(a.Size.x, a.Size.z) > a.Size.y * 1.3f).ToList();
            if (wide.Count == 0) wide = ads;
            int n = 0;
            foreach (var dk in lv.Decks)
                for (int p = dk.L0 + 12; p < dk.L1 - 12; p += 36)
                    foreach (int side in new[] { -1, 1 })
                    {
                        var a = wide[rng.Next(wide.Count)];
                        float across = side < 0 ? dk.A0 - 1.2f : dk.A0 + dk.W + 1.2f;
                        var at = dk.AlongX ? new Vector3(p, dk.Top - 3, across) : new Vector3(across, dk.Top - 3, p);
                        var normal = dk.AlongX ? new Vector3(0, 0, side) : new Vector3(side, 0, 0);
                        bool thinX = a.Size.x < a.Size.z;
                        var go = BakedCopy(a.Prefab, root);
                        if (!go) continue;
                        Lorify(go, a.Prefab, rng);
                        go.transform.SetPositionAndRotation(at, Quaternion.LookRotation(normal) * Quaternion.Euler(0, thinX ? 90 : 0, 0));
                        go.transform.localScale = Vector3.one * Mathf.Clamp(10f / Mathf.Max(a.Size.x, a.Size.z), 0.8f, 3f);
                        n++;
                    }
            return n;
        }

        // The Uplink: a giant hologram over the terminal, a pink light on the fight floor and sky beams round the podium.
        static void Uplink(RaidLevel lv, Transform parent)
        {
            if (lv.Extract == null) return;
            var root = new GameObject("Uplink").transform; root.SetParent(parent);
            var c = new Vector3(lv.Extract[0], 1 + lv.Extract[1], lv.Extract[2]);
            var holo = AssetDatabase.FindAssets("t:Prefab", new[] { Ads + "Holo Round Wide Extra" }).Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault()
                    ?? AssetDatabase.FindAssets("t:Prefab", new[] { Ads + "Holo Relief" }).Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault();
            if (holo != null)
            {
                var p = Measure(Load<GameObject>(holo));
                var go = Put(holo, root, c + Vector3.up * 30f, 0, Mathf.Clamp(40f / Mathf.Max(p.Size.x, p.Size.y, p.Size.z), 1f, 12f));
                if (go)
                {
                    go.name = "Uplink hologram";   // the State's eye over its own Uplink
                    var eye = LoreFor("Logo").FirstOrDefault(e => e.file.Contains("state"));
                    if (eye != null) foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                        r.sharedMaterials = r.sharedMaterials.Select(m => m && m.shader.name == "SailOut/NeonScreen" ? eye.holo : m).ToArray();
                }
            }
            var l = new GameObject("Uplink light").AddComponent<Light>();
            l.transform.SetParent(root); l.transform.position = c + Vector3.up * 18f;
            l.type = LightType.Point; l.range = 80f; l.intensity = 12f; l.color = new Color(1f, 0.31f, 0.6f); l.shadows = LightShadows.None;
            string[] beams = { "StreetFocusLarge00 Variant", "StreetFocusLarge00b Variant", "StreetFocusLarge00c Variant" };
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                var at = c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (lv.ExtractR + 10);
                var beam = Put(Deco + "Lighting/Deco/" + beams[i % 3] + ".prefab", root, at, i * 60, 1f);
                if (beam) beam.transform.localScale = new Vector3(5f, 1.6f, 5f);   // wide columns of light, 150 m up
            }
        }

        // Street markings: glowing kerb lines along both edges of every street, a dashed amber centre line, and zebra crossings
        // where the cross streets meet them. One unlit mesh; it reads the streets from the air and at night.
        static int StreetLines(VoxelGrid g, RaidLevel lv, Transform parent)
        {
            var pos = new List<Vector3>(); var col = new List<Color>(); var idx = new List<int>();
            void Quad(float x0, float z0, float x1, float z1, float y, Color c)
            {
                int b = pos.Count;
                pos.Add(new Vector3(x0, y, z0)); pos.Add(new Vector3(x0, y, z1)); pos.Add(new Vector3(x1, y, z1)); pos.Add(new Vector3(x1, y, z0));
                for (int i = 0; i < 4; i++) col.Add(c);
                idx.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
            }
            var kerb = new Color(0.3f, 0.9f, 1f) * 2.2f; var dash = new Color(1f, 0.7f, 0.25f) * 1.8f; var zebra = new Color(0.9f, 0.9f, 1f) * 1.2f;
            var cross = lv.Under != null ? lv.Under.Cross : new List<int[]>();
            int n = 0;
            foreach (var z0 in lv.Streets ?? new int[0])
                for (int x = 0; x < g.W; x += 4)
                {
                    float zc = z0 + RaidGen.St * 0.5f;
                    if (GroundTop(g, x, (int)zc, 4) != 1) continue;   // only where the street is at street level and open
                    bool inCross = cross.Any(c => x >= c[0] && x < c[0] + c[1]);
                    float y = 1.03f;
                    if (inCross) { for (int k = 0; k < 6; k++) Quad(x, z0 + 2 + 3 * k, x + 4, z0 + 3.2f + 3 * k, y, zebra); n++; continue; }
                    if (GroundTop(g, x, z0 + 1, 4) == 1) Quad(x, z0 + 0.6f, x + 4, z0 + 1.0f, y, kerb);
                    if (GroundTop(g, x, z0 + RaidGen.St - 2, 4) == 1) Quad(x, z0 + RaidGen.St - 1.0f, x + 4, z0 + RaidGen.St - 0.6f, y, kerb);
                    if ((x / 4) % 2 == 0) Quad(x, zc - 0.25f, x + 3, zc + 0.25f, y, dash);
                    n++;
                }
            var m = new Mesh { name = "street_lines", indexFormat = IndexFormat.UInt32 };
            m.SetVertices(pos); m.SetColors(col); m.SetTriangles(idx, 0); m.RecalculateNormals(); m.RecalculateBounds();
            AssetDatabase.AddObjectToAsset(m, bakeBag);
            var go = new GameObject("Street lines");
            go.transform.SetParent(parent);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            go.AddComponent<MeshRenderer>().sharedMaterial = LineMaterial();
            return n;
        }

        static Material LineMaterial()
        {
            string path = SoSceneBuilder.Root + "/Materials/SoStreetLines.mat";
            var m = Load<Material>(path);
            if (m) return m;
            m = new Material(Shader.Find("Sprites/Default"));   // unlit, vertex coloured, HDR colours bloom
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        // The High City route (kr0 2026-11-30, "I like some of the neon high city vertical gameplay"): a ramp of sky-bridge tiles off
        // the insertion street, then a chain of floating islands that climbs over the district toward the podium, joined by bridges.
        // Everything at x2 (the kit is built for people). Walkable: each piece is baked with a mesh collider.
        static int SkyRoute(VoxelGrid g, RaidLevel lv, Transform parent, System.Random rng)
        {
            const string HC = Premade + "High City/";
            var root = new GameObject("High City route").transform; root.SetParent(parent);
            var streets = lv.Streets ?? new int[0];
            if (streets.Length == 0) return 0;
            // the street nearest the map's middle carries the route
            float mid = g.D * 0.5f;
            int z0 = streets.OrderBy(z => Mathf.Abs(z + RaidGen.St * 0.5f - mid)).First();
            float zc = z0 + RaidGen.St * 0.5f;
            float endX = lv.PodX > 0 ? lv.PodX - 20 : g.W - 120;
            string[] islands = { "PlatformIsland06", "PlatformIsland07", "PlatformIsland05", "PlatformIsland08", "PlatformIsland04" };
            var tile = Load<GameObject>(HC + "Platform Floating/PlatformBridge00_5x5.prefab");
            int n = 0;
            // The ramp: 10 m tiles rising 1 m each from the street to the first island.
            float x = 70, y = 1;
            float firstY = 20;
            while (y < firstY && tile)
            {
                Walkable(tile, root, new Vector3(x, y, zc), 0, 2f); n++;
                x += 10; y += 1f;
            }
            // Islands, climbing; each one at least 6 m over the roofs it hangs over.
            var stops = new List<Vector3>();
            int k = 0;
            for (float ix = x + 30; ix < endX; ix += 85, k++)
            {
                float iz = zc + (k % 2 == 0 ? -1 : 1) * (6 + rng.Next(8));
                float roof = 0;
                for (int dx = -24; dx <= 24; dx += 4) for (int dz = -20; dz <= 20; dz += 4)
                    roof = Mathf.Max(roof, GroundTopAll(g, (int)ix + dx, (int)iz + dz));
                float iy = Mathf.Max(firstY + 7 * k, roof + 6);
                var p = Load<GameObject>(HC + "Platform Floating/" + islands[k % islands.Length] + ".prefab");
                if (p) { Walkable(p, root, new Vector3(ix, iy, iz), rng.Next(4) * 90, 2f); n++; stops.Add(new Vector3(ix, iy, iz)); }
            }
            // Bridges: tiles from the ramp top to the first island and between islands, stepping evenly.
            var path = new List<Vector3> { new Vector3(x - 10, firstY - 1, zc) };
            path.AddRange(stops);
            for (int i = 0; i + 1 < path.Count && tile; i++)
            {
                var a = path[i]; var b = path[i + 1];
                var flat = new Vector3(b.x - a.x, 0, b.z - a.z);
                int steps = Mathf.Max(2, Mathf.CeilToInt(flat.magnitude / 7f));   // 10 m tiles every 7 m: they overlap, no gaps on a turn
                float yaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
                for (int sIdx = 0; sIdx <= steps; sIdx++)
                {
                    float t = sIdx / (float)steps;
                    Walkable(tile, root, Vector3.Lerp(a, b, t), yaw, 2f); n++;
                }
            }
            return n;
        }

        static float GroundTopAll(VoxelGrid g, int x, int z)
        {
            if (x < 0 || z < 0 || x >= g.W || z >= g.D) return 0;
            for (int y = g.H - 1; y >= 0; y--) if (g.Get(x, y, z) != 0) return y + 1;
            return 0;
        }

        // A prefab drawn as its baked mesh (no collider, no scripts): ads, lamp poles. Keeps the prefab's own pivot.
        static GameObject BakedCopy(GameObject prefab, Transform parent)
        {
            var pc = Measure(prefab);
            if (pc == null) return null;
            var baked = Baked(pc);
            var go = new GameObject(pc.Name);
            go.transform.SetParent(parent);
            go.AddComponent<MeshFilter>().sharedMesh = baked.mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = baked.mats; mr.shadowCastingMode = ShadowCastingMode.Off;
            go.isStatic = true;
            return go;
        }

        // A kit piece baked to one mesh with a mesh collider, its top centre at `at`.
        static void Walkable(GameObject prefab, Transform parent, Vector3 at, float yaw, float scale)
        {
            var pc = Measure(prefab);
            if (pc == null) return;
            var baked = Baked(pc);
            var go = new GameObject(pc.Name);
            go.transform.SetParent(parent);
            go.AddComponent<MeshFilter>().sharedMesh = baked.mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = baked.mats; mr.shadowCastingMode = ShadowCastingMode.Off;
            go.AddComponent<MeshCollider>().sharedMesh = baked.mesh;
            var rot = Quaternion.Euler(0, yaw, 0);
            go.transform.rotation = rot; go.transform.localScale = Vector3.one * scale;
            var b = baked.mesh.bounds;
            var topCentre = rot * new Vector3(b.center.x, b.max.y, b.center.z) * scale;
            go.transform.position = at - topCentre;
            go.isStatic = true;
        }

        // A coloured light at most screens and holograms, so the ads light the street and the walls round them.
        static int SignLights(Transform root, System.Random rng)
        {
            var holder = new GameObject("Sign glow").transform; holder.SetParent(root);
            int n = 0;
            foreach (var t in root.GetComponentsInChildren<Transform>(true).Where(t => t.parent && (t.parent.name == "Neon Ads" || t.parent.name == "Deck ads" || t.parent.name == "Uplink screens") && t.name != "pole").ToList())
            {
                int tag = t.name.IndexOf("|lore#");
                if (rng.NextDouble() > (tag >= 0 ? 0.6 : 0.25)) continue;
                var l = new GameObject("glow").AddComponent<Light>();
                l.transform.SetParent(holder);
                l.transform.position = t.position + t.forward * 4f;
                l.type = LightType.Point; l.range = 22f; l.intensity = 8f; l.shadows = LightShadows.None;
                l.color = tag >= 0 && ColorUtility.TryParseHtmlString(t.name.Substring(tag + 5), out var gc) ? gc : LampTints[rng.Next(LampTints.Length)];
                n++;
            }
            return n;
        }

        // This level's grade: brighter than the rig's default and more bloom, so the city reads lit, not dark.
        static void LevelPost(Transform root)
        {
            string path = SoSceneBuilder.Root + "/Rendering/SailOut-UndercityPost.asset";
            var profile = Load<VolumeProfile>(path);
            if (!profile)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
                var bloom = profile.Add<UnityEngine.Rendering.Universal.Bloom>(true);
                bloom.intensity.Override(2.2f); bloom.threshold.Override(0.8f); bloom.scatter.Override(0.75f);
                var ca = profile.Add<UnityEngine.Rendering.Universal.ColorAdjustments>(true); ca.postExposure.Override(0.9f); ca.saturation.Override(18f); ca.contrast.Override(8f);
                profile.Add<UnityEngine.Rendering.Universal.Tonemapping>(true).mode.Override(UnityEngine.Rendering.Universal.TonemappingMode.ACES);
                foreach (var c in profile.components) { c.name = c.GetType().Name; AssetDatabase.AddObjectToAsset(c, profile); }
                AssetDatabase.SaveAssets();
            }
            var v = new GameObject("Undercity grade").AddComponent<Volume>();
            v.transform.SetParent(root);
            v.isGlobal = true; v.priority = 10; v.sharedProfile = profile;
        }

        // The building's bounds as a box with window UVs in metres (one window cell every 4 m), in the building's own space.
        static Mesh WindowBox(Bounds b, Transform t, Piece pc, float sxz, float sy)
        {
            var mn = b.min; var mx = b.max;
            var pos = new List<Vector3>(); var uv = new List<Vector2>(); var idx = new List<int>(); var nrm = new List<Vector3>();
            void Face(Vector3 o, Vector3 u, Vector3 v, float um, float vm, Vector3 n)
            {
                int i = pos.Count;
                pos.Add(o); pos.Add(o + u); pos.Add(o + u + v); pos.Add(o + v);
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(um / 4f, 0)); uv.Add(new Vector2(um / 4f, vm / 4f)); uv.Add(new Vector2(0, vm / 4f));
                for (int k = 0; k < 4; k++) nrm.Add(n);
                idx.AddRange(new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
            }
            var sz = mx - mn;
            float wx = sz.x * sxz, wz = sz.z * sxz, hy = sz.y * sy;
            Face(new Vector3(mn.x, mn.y, mn.z), new Vector3(sz.x, 0, 0), new Vector3(0, sz.y, 0), wx, hy, Vector3.back);
            Face(new Vector3(mx.x, mn.y, mx.z), new Vector3(-sz.x, 0, 0), new Vector3(0, sz.y, 0), wx, hy, Vector3.forward);
            Face(new Vector3(mn.x, mn.y, mx.z), new Vector3(0, 0, -sz.z), new Vector3(0, sz.y, 0), wz, hy, Vector3.left);
            Face(new Vector3(mx.x, mn.y, mn.z), new Vector3(0, 0, sz.z), new Vector3(0, sz.y, 0), wz, hy, Vector3.right);
            Face(new Vector3(mn.x, mx.y, mn.z), new Vector3(0, 0, sz.z), new Vector3(sz.x, 0, 0), 0.01f, 0.01f, Vector3.up);
            var m = new Mesh { name = "box_" + pc.Name };
            m.SetVertices(pos); m.SetUVs(0, uv); m.SetNormals(nrm); m.SetTriangles(idx, 0); m.RecalculateBounds();
            AssetDatabase.AddObjectToAsset(m, bakeBag);
            return m;
        }

        // Dark facade with scattered warm and cyan windows, emissive: what a far tower reads as at night.
        static Material WindowMaterial()
        {
            string path = SoSceneBuilder.Root + "/Materials/SoWindows.mat";
            var m = Load<Material>(path);
            if (m) return m;
            string texPath = SoSceneBuilder.Root + "/Materials/SoWindows.png";
            var tex = new Texture2D(64, 64, TextureFormat.RGB24, false);
            var rnd = new System.Random(4);
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) tex.SetPixel(x, y, Color.black);
            for (int cy = 0; cy < 4; cy++) for (int cx = 0; cx < 4; cx++)   // 4 x 4 window cells per tile, each 16 px
            {
                if (rnd.NextDouble() > 0.45) continue;
                var c = rnd.NextDouble() < 0.7 ? new Color(1f, 0.75f, 0.45f) : new Color(0.4f, 0.9f, 1f);
                c *= 0.5f + 0.5f * (float)rnd.NextDouble();
                for (int y = 4; y < 12; y++) for (int x = 3; x < 13; x++) tex.SetPixel(cx * 16 + x, cy * 16 + y, c);
            }
            tex.Apply();
            System.IO.File.WriteAllBytes(texPath, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(texPath);
            var ti = (TextureImporter)AssetImporter.GetAtPath(texPath); ti.filterMode = FilterMode.Point; ti.wrapMode = TextureWrapMode.Repeat; ti.SaveAndReimport();
            var t2 = Load<Texture2D>(texPath);
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", new Color(0.09f, 0.08f, 0.13f));
            m.SetFloat("_Smoothness", 0.2f);
            m.EnableKeyword("_EMISSION"); m.SetTexture("_EmissionMap", t2); m.SetColor("_EmissionColor", Color.white * 1.6f);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        // ASSET-107 (art-director, drafts for kr0's marks): our lore's State, megacorp and Krew propaganda in the kit's screen shapes.
        // About two screens in three show one; the rest keep the pack's own ads, so the city still reads as a mixed street.
        [Serializable] sealed class LoreSet { public List<LoreAd> ads = new List<LoreAd>(); }
        [Serializable] sealed class LoreAd
        {
            public string file, shape, family, slogan_en, glow_color; public bool transparent;
            [NonSerialized] public Material opaque, holo;
        }
        static Dictionary<string, List<LoreAd>> lore;

        static List<LoreAd> LoreFor(string shape)
        {
            if (lore == null)
            {
                lore = new Dictionary<string, List<LoreAd>>();
                const string dir = SoSceneBuilder.Root + "/Ads/";
                var json = System.IO.File.Exists(dir + "ads.json") ? System.IO.File.ReadAllText(dir + "ads.json") : null;
                var set = json != null ? JsonUtility.FromJson<LoreSet>(json) : new LoreSet();
                if (!AssetDatabase.IsValidFolder(dir + "Materials")) AssetDatabase.CreateFolder(SoSceneBuilder.Root + "/Ads", "Materials");
                foreach (var a in set.ads)
                {
                    var tex = Load<Texture2D>(dir + a.file);
                    if (!tex) continue;
                    a.opaque = LoreMat(dir + "Materials/" + System.IO.Path.GetFileNameWithoutExtension(a.file) + ".mat", tex, a, false);
                    a.holo = LoreMat(dir + "Materials/" + System.IO.Path.GetFileNameWithoutExtension(a.file) + "_holo.mat", tex, a, true);
                    if (!lore.TryGetValue(a.shape, out var list)) lore[a.shape] = list = new List<LoreAd>();
                    list.Add(a);
                }
            }
            return lore.TryGetValue(shape, out var l) ? l : new List<LoreAd>();
        }

        static Material LoreMat(string path, Texture2D tex, LoreAd a, bool holo)
        {
            var m = Load<Material>(path);
            if (!m) { m = new Material(Shader.Find("SailOut/NeonScreen")); AssetDatabase.CreateAsset(m, path); }
            m.SetTexture("_MainTex", tex);
            m.SetColor("_EmissiveColor", Color.white);
            m.SetFloat("_EmissionIntensity", a.family == "state" ? 0.85f : 1.3f);   // the cream State posters glare at full strength
            m.SetFloat("_StripesIntensity", 0.35f);
            m.SetFloat("_GlitchIntensity", a.family == "krew" ? 3f : 1.2f);
            m.SetFloat("_SoTransparent", holo ? 1 : 0);
            if (holo) m.EnableKeyword("_SO_TRANSPARENT"); else m.DisableKeyword("_SO_TRANSPARENT");
            m.SetFloat("_SrcBlend", holo ? (float)BlendMode.SrcAlpha : 1f);
            m.SetFloat("_DstBlend", holo ? (float)BlendMode.OneMinusSrcAlpha : 0f);
            m.SetFloat("_ZWrite", holo ? 0 : 1);
            m.SetFloat("_Opacity", holo ? 0.85f : 1f);
            m.renderQueue = holo ? 3000 : 2000;
            EditorUtility.SetDirty(m);
            return m;
        }

        static string ShapeOf(GameObject prefab)
        {
            var p = AssetDatabase.GetAssetPath(prefab);
            if (p.Contains("Ultra")) return "UltraWide";
            if (p.Contains("Vertical")) return "Vertical";
            if (p.Contains("Wide")) return "Wide";
            if (p.Contains("Square")) return "Square";
            if (p.Contains("Logo") || p.Contains("Holo Round")) return "Logo";
            return null;
        }

        static void Lorify(GameObject go, GameObject prefab, System.Random rng, bool always = false)
        {
            var shape = ShapeOf(prefab);
            if (shape == null || (!always && rng.NextDouble() > 0.65)) return;
            var pool = LoreFor(shape);
            if (pool.Count == 0) return;
            var a = pool[rng.Next(pool.Count)];
            bool any = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterials = r.sharedMaterials.Select(m =>
                {
                    if (!m || m.shader.name != "SailOut/NeonScreen") return m;
                    any = true;
                    return m.GetFloat("_SoTransparent") > 0.5f ? a.holo : a.opaque;
                }).ToArray();
            if (any) go.name += "|lore" + a.glow_color;
        }

        // A ring of big State and megacorp screens on poles round the Uplink's fight floor, facing the terminal: the
        // propaganda the Krew's hack takes over (SoUplinkMission flickers and glitches every screen in the zone).
        static int UplinkScreens(RaidLevel lv, List<Piece> ads, Transform parent, System.Random rng)
        {
            if (lv.Extract == null) return 0;
            var root = new GameObject("Uplink screens").transform; root.SetParent(parent);
            var big = ads.Where(a => { var sh = ShapeOf(a.Prefab); return sh == "Wide" || sh == "Vertical" || sh == "UltraWide"; }).ToList();
            if (big.Count == 0) return 0;
            var c = new Vector3(lv.Extract[0], 1 + lv.Extract[1], lv.Extract[2]);
            var poleMat = SoSceneBuilder.Mat("SoPole", Shader.Find("FlatKit/Stylized Surface"), new Color(0.12f, 0.11f, 0.16f), new Color(0.05f, 0.04f, 0.08f));
            int n = 0;
            const int count = 14;
            for (int i = 0; i < count; i++)
            {
                float a = (i + 0.5f) * Mathf.PI * 2f / count;
                var at = c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (lv.ExtractR + 6 + rng.Next(10));
                if (Physics.Raycast(at + Vector3.up * 60f, Vector3.down, out var hit, 120f)) at.y = hit.point.y;
                var pc = big[rng.Next(big.Count)];
                var go = BakedCopy(pc.Prefab, root);
                if (!go) continue;
                Lorify(go, pc.Prefab, rng, true);
                float scale = Mathf.Clamp(16f / Mathf.Max(pc.Size.x, pc.Size.y, pc.Size.z), 1f, 6f);
                var toTerminal = new Vector3(c.x - at.x, 0, c.z - at.z).normalized;
                bool thinX = pc.Size.x < pc.Size.z;
                float lift = 9f + rng.Next(6);
                go.transform.SetPositionAndRotation(at + Vector3.up * lift, Quaternion.LookRotation(-toTerminal) * Quaternion.Euler(0, thinX ? 90 : 0, 0));
                go.transform.localScale = Vector3.one * scale;
                var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pole.name = "pole"; pole.transform.SetParent(root);
                pole.transform.position = at + Vector3.up * (lift * 0.5f); pole.transform.localScale = new Vector3(0.8f, lift * 0.5f, 0.8f);
                pole.GetComponent<Renderer>().sharedMaterial = poleMat;
                n++;
            }
            return n;
        }
    }
}
