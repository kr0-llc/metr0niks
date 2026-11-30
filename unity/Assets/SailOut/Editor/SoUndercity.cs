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
            RenderSettings.fogDensity = 0.004f;
            var root = new GameObject("Neon Undercity");
            Ground(cut, root.transform);

            var pieces = Pieces();
            var bRoot = new GameObject("Buildings").transform; bRoot.SetParent(root.transform);
            int placed = 0;
            foreach (var s in slots) if (Place(s, pieces, bRoot, rng)) placed++;

            var adRoot = new GameObject("Neon Ads").transform; adRoot.SetParent(root.transform);
            int ads = AdsOn(slots, AdPieces(), adRoot, rng);

            var spawn = new GameObject("SailOut Spawn");
            spawn.transform.SetPositionAndRotation(new Vector3(spec.Insert.X + 6, 1, spec.Insert.Z), Quaternion.Euler(0, 90, 0));   // facing east, up the district

            string dst = SoSceneBuilder.LevelDir + "/NeonUndercity.unity";
            EditorSceneManager.SaveScene(scene, dst);
            return new SoLevel { Name = "Neon Undercity", Scene = dst, Note = $"Hardlight's Undercity map, {placed} Neon buildings, {ads} ads" };
        }

        // The voxels minus the buildings, greedy-meshed per 64 m tile (4 x 4 chunks) with a collider each.
        static void Ground(VoxelGrid g, Transform parent)
        {
            var mat = GroundMaterial();
            var buf = new MeshBuffers();
            var meshes = new List<Mesh>();
            var gRoot = new GameObject("Ground").transform; gRoot.SetParent(parent);
            for (int tx = 0; tx < g.ChunksX; tx += 4)
                for (int tz = 0; tz < g.ChunksZ; tz += 4)
                {
                    var pos = new List<Vector3>(); var nrm = new List<Vector3>(); var col = new List<Color32>(); var idx = new List<int>();
                    for (int cx = tx; cx < Math.Min(tx + 4, g.ChunksX); cx++)
                        for (int cz = tz; cz < Math.Min(tz + 4, g.ChunksZ); cz++)
                        {
                            GreedyMesher.MeshChunk(g, cx, cz, buf, Night, Ink.Glows);
                            int b = pos.Count;
                            for (int i = 0; i < buf.Vertices; i++)
                            {
                                pos.Add(new Vector3(buf.Pos[3 * i], buf.Pos[3 * i + 1], buf.Pos[3 * i + 2]));
                                nrm.Add(new Vector3(buf.Nrm[3 * i], buf.Nrm[3 * i + 1], buf.Nrm[3 * i + 2]));
                                uint c = buf.Col[i];
                                col.Add(new Color32((byte)(c >> 24), (byte)(c >> 16), (byte)(c >> 8), 255));
                            }
                            foreach (var k in buf.Idx) idx.Add(b + k);
                        }
                    if (idx.Count == 0) continue;
                    var m = new Mesh { name = $"ground_{tx}_{tz}", indexFormat = IndexFormat.UInt32 };
                    m.SetVertices(pos); m.SetNormals(nrm); m.SetColors(col); m.SetTriangles(idx, 0); m.RecalculateBounds();
                    meshes.Add(m);
                    var go = new GameObject(m.name);
                    go.transform.SetParent(gRoot);
                    go.AddComponent<MeshFilter>().sharedMesh = m;
                    go.AddComponent<MeshRenderer>().sharedMaterial = mat;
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
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pc.Prefab, parent);
            go.name = pc.Name;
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
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(a.Prefab, parent);
                    go.transform.SetPositionAndRotation(at, rot);
                    go.transform.localScale = Vector3.one * scale;
                    n++;
                }
            return n;
        }
    }
}
