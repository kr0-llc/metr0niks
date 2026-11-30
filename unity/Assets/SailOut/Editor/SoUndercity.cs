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
            RenderSettings.ambientLight = new Color(0.34f, 0.27f, 0.5f);   // the city glow lifts the shadows: facades read at night
            var root = new GameObject("Neon Undercity");
            Ground(cut, root.transform);

            var pieces = Pieces();
            bakes.Clear();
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
            Uplink(lv, dRoot);
            int quiet = Quiet(root.transform);
            AssetDatabase.SaveAssets();

            var spawn = new GameObject("SailOut Spawn");
            spawn.transform.SetPositionAndRotation(new Vector3(spec.Insert.X + 6, 1, spec.Insert.Z), Quaternion.Euler(0, 90, 0));   // facing east, up the district

            string dst = SoSceneBuilder.LevelDir + "/NeonUndercity.unity";
            EditorSceneManager.SaveScene(scene, dst);
            return new SoLevel { Name = "Neon Undercity", Scene = dst, Note = $"Hardlight's Undercity map: {placed} buildings, {ads + deck} ads, {lamps} lamps, {cars} cars" };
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
        static readonly Dictionary<GameObject, (Mesh mesh, Material[] mats)> bakes = new Dictionary<GameObject, (Mesh, Material[])>();
        static SoMeshBag bakeBag;

        // Every visible mesh of the prefab (LOD 0 only) merged into one mesh, one submesh per material, in the prefab's own space.
        static (Mesh mesh, Material[] mats) Baked(Piece pc)
        {
            if (bakes.TryGetValue(pc.Prefab, out var b)) return b;
            var tmp = (GameObject)PrefabUtility.InstantiatePrefab(pc.Prefab);
            tmp.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); tmp.transform.localScale = Vector3.one;
            var skip = new HashSet<Renderer>();
            foreach (var lg in tmp.GetComponentsInChildren<LODGroup>(true))
            {
                var lods = lg.GetLODs();
                for (int i = 1; i < lods.Length; i++) foreach (var r in lods[i].renderers) if (r) skip.Add(r);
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
            var mesh = new Mesh { name = "bake_" + pc.Name, indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(parts.ToArray(), false, false);
            mesh.RecalculateBounds();
            foreach (var p in parts) Object.DestroyImmediate(p.mesh);
            AssetDatabase.AddObjectToAsset(mesh, bakeBag);
            b = (mesh, matList.ToArray());
            bakes[pc.Prefab] = b;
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
            var baked = Baked(pc);
            var go = new GameObject(pc.Name);
            go.transform.SetParent(parent);
            go.AddComponent<MeshFilter>().sharedMesh = baked.mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = baked.mats; mr.shadowCastingMode = ShadowCastingMode.Off;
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
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(a.Prefab, parent);
                    go.transform.SetPositionAndRotation(at, rot);
                    go.transform.localScale = Vector3.one * scale;
                    n++;
                }
            return n;
        }

        // The packs' own lights (hundreds in the buildings, one per car) and their cable and trail lines: off. Only the street lamps,
        // the sign glow and the Uplink light are real lights; the rest of the glow is emissive.
        static int Quiet(Transform root)
        {
            int n = 0;
            var keep = new HashSet<Light>();
            foreach (var name in new[] { "Street lights", "Uplink" })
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
                        var go = Put(Deco + "Lighting/Lighting_Deco002c_lgt.prefab", root, new Vector3(x, y, z), z == z0 + 2 ? 0 : 180, 2f);
                        if (!go) continue;
                        var tint = LampTints[rng.Next(LampTints.Length)];
                        foreach (var l in go.GetComponentsInChildren<Light>(true)) { l.range = 26f; l.intensity = 6f; l.color = tint; l.shadows = LightShadows.None; }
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
                for (int lane = 0; lane < 2; lane++)
                {
                    float y = 34 + 16 * lane + rng.Next(8);
                    var go = Put(Deco + "Street Deco/Cars/MovingCars/Car Line Spawner.prefab", root,
                        new Vector3(lane == 0 ? 0 : g.W, y, z0 + RaidGen.St * 0.5f + (lane == 0 ? -3 : 3)), lane == 0 ? 0 : 180, 1.5f);
                    if (go) n++;
                }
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
                        var go = (GameObject)PrefabUtility.InstantiatePrefab(a.Prefab, root);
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
                if (go) go.name = "Uplink hologram";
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
    }
}
