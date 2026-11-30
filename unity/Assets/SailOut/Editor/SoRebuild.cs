// SailOut: the Undercity rebuilt section by section from the Neon demo scenes (plan: design/plans/2026-11-30-sailout-undercity-rebuild.md).
// A section is a subtree of a demo scene, lifted whole as its artist built it: saved as a prefab under Levels/Sections/ with the demo's
// baked lightmaps (SoBakedLight), its demo cameras and old-Input scripts switched off, and no static batching. The level scene places
// sections and carries the demo's sky, fog and ambient. Kit assets only.
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace SailOut.EditorTools
{
    public static class SoRebuild
    {
        const string Demos = "Assets/_DLNK/Neon City/Scene/";
        const string SectionDir = SoSceneBuilder.LevelDir + "/Sections";
        public const string M1Path = SoSceneBuilder.LevelDir + "/UndercityRebuild.unity";

        public sealed class Look { public bool Fog; public FogMode Mode; public Color FogColor; public float Density, Start, End; public Material Sky; public AmbientMode Amb; public Color AmbSky, AmbEq, AmbGround; public float AmbI; public float ReflI; }

        // One subtree of a demo scene as a prefab with its lightmaps. Returns the prefab and the demo's look.
        public static (GameObject prefab, Look look) Section(string scene, string subtree, string name)
        {
            if (!AssetDatabase.IsValidFolder(SectionDir)) AssetDatabase.CreateFolder(SoSceneBuilder.LevelDir, "Sections");
            var sc = EditorSceneManager.OpenScene(Demos + scene + ".unity", OpenSceneMode.Single);
            var look = new Look
            {
                Fog = RenderSettings.fog, Mode = RenderSettings.fogMode, FogColor = RenderSettings.fogColor, Density = RenderSettings.fogDensity,
                Start = RenderSettings.fogStartDistance, End = RenderSettings.fogEndDistance, Sky = RenderSettings.skybox, Amb = RenderSettings.ambientMode,
                AmbSky = RenderSettings.ambientSkyColor, AmbEq = RenderSettings.ambientEquatorColor, AmbGround = RenderSettings.ambientGroundColor,
                AmbI = RenderSettings.ambientIntensity, ReflI = RenderSettings.reflectionIntensity,
            };
            var t = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).First(x => x.name == subtree);
            var go = t.gameObject;
            // The demos' 2021 bakes do not load in Unity 6 (no lightmaps come with the scene), so a section is lit in real time and
            // keeps static batching. If a demo ever brings lightmaps, SoBakedLight carries them over (and batching is dropped for it).
            var maps = LightmapSettings.lightmaps;
            if (maps != null && maps.Length > 0)
            {
                var bl = go.AddComponent<SoBakedLight>();
                bl.Color = maps.Select(m => m.lightmapColor).ToArray();
                bl.Dir = maps.Select(m => m.lightmapDir).ToArray();
                bl.Mask = maps.Select(m => m.shadowMask).ToArray();
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    if (r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;
                    bl.Renderers.Add(r); bl.Index.Add(r.lightmapIndex); bl.ScaleOffset.Add(r.lightmapScaleOffset);
                }
                foreach (var x in go.GetComponentsInChildren<Transform>(true))
                    GameObjectUtility.SetStaticEditorFlags(x.gameObject, GameObjectUtility.GetStaticEditorFlags(x.gameObject) & ~StaticEditorFlags.BatchingStatic);
            }
            foreach (var c in go.GetComponentsInChildren<Camera>(true)) c.gameObject.SetActive(false);
            foreach (var a in go.GetComponentsInChildren<AudioListener>(true)) a.enabled = false;
            foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true))
            {
                var s = mb ? MonoScript.FromMonoBehaviour(mb) : null;
                if (s && s.text.Contains("Input.")) mb.enabled = false;
            }
            int merged = Merge(go, name);
            Debug.Log($"[SailOut] section {name}: {merged} renderers merged");
            string path = $"{SectionDir}/{name}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            return (prefab, look);
        }

        // The street cell nearest `near` with open sky over it (a ray from 400 m lands under 1.5 m).
        public static Vector3 OpenStreet(UnityEngine.SceneManagement.Scene scene, Vector3 near)
        {
            Physics.SyncTransforms();
            var ps = scene.GetPhysicsScene();
            for (int r = 0; r < 80; r += 2)
                for (int a = 0; a < 16; a++)
                {
                    float ang = a * Mathf.PI / 8f;
                    var p = near + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * r;
                    if (ps.Raycast(new Vector3(p.x, 400f, p.z), Vector3.down, out var h, 800f) && h.point.y < 1.5f && h.point.y > -2f)
                        return h.point + Vector3.up * 0.2f;
                }
            return near;
        }

        public static void Apply(Look l)
        {
            RenderSettings.fog = l.Fog; RenderSettings.fogMode = l.Mode; RenderSettings.fogColor = l.FogColor; RenderSettings.fogDensity = l.Density;
            RenderSettings.fogStartDistance = l.Start; RenderSettings.fogEndDistance = l.End; RenderSettings.skybox = l.Sky; RenderSettings.ambientMode = l.Amb;
            RenderSettings.ambientSkyColor = l.AmbSky; RenderSettings.ambientEquatorColor = l.AmbEq; RenderSettings.ambientGroundColor = l.AmbGround;
            RenderSettings.ambientIntensity = l.AmbI; RenderSettings.reflectionIntensity = l.ReflI;
        }

        // M1, the slums: Neon City demo 2's Low Town with its High Town skyline round it.
        [MenuItem("Metr0niks/SailOut/Rebuild M1 Slums")]
        public static SoLevel M1()
        {
            var low = Section("NeonScene01", "Low Town", "M1_LowTown");
            var high = Section("NeonScene01", "High Town", "M1_HighTown");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Apply(low.look);
            RenderSettings.ambientIntensity = 1f;   // the demo's 2 was tuned for its (lost) bake: at 2 the street reads as dusk, not night
            var root = new GameObject("Undercity (rebuild)");
            var slums = new GameObject("1 Slums").transform; slums.SetParent(root.transform);
            PrefabUtility.InstantiatePrefab(low.prefab, slums);
            PrefabUtility.InstantiatePrefab(high.prefab, slums);
            var spawn = new GameObject("SailOut Spawn");
            spawn.transform.SetPositionAndRotation(OpenStreet(scene, new Vector3(-10f, 0f, -40f)), Quaternion.Euler(0, 0, 0));
            // Low Town is an island (x -66..54, z -50..70, streets at -1 m): a two-lane ring road round it and a kit ground beyond,
            // so the district has an edge to drive and nothing falls into the void.
            var ring = new Rect(-76, -60, 140, 140);
            RingRoad(root.transform, ring, -1f);
            Ground(root.transform, ring, -1.05f, 30f);   // just past the road; M2 joins the next section here
            int lanes = Traffic(scene, root.transform, new Rect(-75, -95, 140, 170));
            RingTraffic(root.GetComponentInChildren<SoTraffic>(), ring, -1f);
            Debug.Log($"[SailOut] M1 traffic: {lanes} lanes");
            EditorSceneManager.SaveScene(scene, M1Path);
            return new SoLevel { Name = "Undercity rebuild", Scene = M1Path, Note = "M1 slums: Neon City demo Low Town and High Town, lifted whole" };
        }

        // A demo section is thousands of small renderers (Low Town about 10,000): 95 ms a frame just to cull and submit them.
        // Merge the still ones into one mesh per material per 40 m cell (LOD 0 only, the far LODs dropped), keep every collider,
        // light and moving part as it was.
        // An animator or a script on the renderer or any parent up to the section root: the part may move.
        static bool Live(Transform t, Transform root)
        {
            for (var x = t; x != null; x = x.parent)
            {
                if (x.GetComponent<Animator>() || x.GetComponent<Animation>()) return true;
                // the TopDown Wizard's TD* scripts only group and zone the demo; anything else nearby may move the part
                foreach (var m in x.GetComponents<MonoBehaviour>())
                    if (m && !(m is SoBakedLight) && !m.GetType().Name.StartsWith("TD") && (x == t || x == t.parent)) return true;
                if (x == root) break;
            }
            return false;
        }

        static int Merge(GameObject go, string name)
        {
            const float Cell = 40f;
            var skip = new HashSet<Renderer>();
            foreach (var lg in go.GetComponentsInChildren<LODGroup>(true))
            {
                var lods = lg.GetLODs();
                for (int i = 1; i < lods.Length; i++) foreach (var r in lods[i].renderers) if (r) skip.Add(r);
                foreach (var r in lods.Length > 0 ? lods[0].renderers : new Renderer[0]) if (r) r.enabled = r.enabled;
            }
            var groups = new Dictionary<(int, int, int, Material), List<CombineInstance>>();
            var done = new List<MeshRenderer>();
            foreach (var mr in go.GetComponentsInChildren<MeshRenderer>(false))
            {
                if (!mr.enabled || skip.Contains(mr)) continue;
                if (Live(mr.transform, go.transform)) continue;   // moving or scripted parts stay live
                var mf = mr.GetComponent<MeshFilter>();
                if (!mf || !mf.sharedMesh || !mf.sharedMesh.isReadable && false) continue;
                var c = mr.bounds.center;
                var key0 = (Mathf.FloorToInt(c.x / Cell), Mathf.FloorToInt(c.y / Cell), Mathf.FloorToInt(c.z / Cell));
                var mats = mr.sharedMaterials;
                for (int sm = 0; sm < mf.sharedMesh.subMeshCount && sm < mats.Length; sm++)
                {
                    if (!mats[sm]) continue;
                    var key = (key0.Item1, key0.Item2, key0.Item3, mats[sm]);
                    if (!groups.TryGetValue(key, out var list)) groups[key] = list = new List<CombineInstance>();
                    list.Add(new CombineInstance { mesh = mf.sharedMesh, subMeshIndex = sm, transform = go.transform.worldToLocalMatrix * mr.transform.localToWorldMatrix });
                }
                done.Add(mr);
            }
            if (groups.Count == 0) return 0;
            string bagPath = $"{SectionDir}/{name}_meshes.asset";
            AssetDatabase.DeleteAsset(bagPath);
            var bag = ScriptableObject.CreateInstance<SoMeshBag>();
            AssetDatabase.CreateAsset(bag, bagPath);
            var holder = new GameObject("Merged").transform; holder.SetParent(go.transform, false);
            int n = 0;
            foreach (var kv in groups)
            {
                var m = new Mesh { name = $"{name}_{n}", indexFormat = IndexFormat.UInt32 };
                m.CombineMeshes(kv.Value.ToArray(), true, true);
                m.RecalculateBounds();
                AssetDatabase.AddObjectToAsset(m, bag);
                var part = new GameObject(kv.Key.Item4.name); part.transform.SetParent(holder, false);
                part.AddComponent<MeshFilter>().sharedMesh = m;
                var r = part.AddComponent<MeshRenderer>(); r.sharedMaterial = kv.Key.Item4;
                part.isStatic = true;
                n++;
            }
            foreach (var mr in done) { Object.DestroyImmediate(mr); }
            foreach (var lg in go.GetComponentsInChildren<LODGroup>(true)) Object.DestroyImmediate(lg);
            foreach (var r in skip) if (r) Object.DestroyImmediate(r);
            AssetDatabase.SaveAssets();
            return done.Count;
        }

        // Traffic for a section: find the streets (open-sky cells at street level, from rays every 2 m), take the longest straight
        // runs along x and z that are at least 8 m wide, and put two ground lanes on each (one each way) and air lanes above them.
        public static int Traffic(UnityEngine.SceneManagement.Scene scene, Transform parent, Rect area)
        {
            Physics.SyncTransforms();
            var ps = scene.GetPhysicsScene();
            const float step = 2f;
            int nx = Mathf.CeilToInt(area.width / step), nz = Mathf.CeilToInt(area.height / step);
            var street = new bool[nx, nz]; var top = new float[nx, nz];
            for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++)
            {
                // street: the floor under the cell is at street level and nothing hangs lower than 6 m over it (signs and cables
                // above that are fine: cars pass under them)
                var p = new Vector3(area.xMin + i * step, 6f, area.yMin + j * step);
                if (ps.Raycast(p, Vector3.down, out var h, 20f)) { top[i, j] = h.point.y; street[i, j] = h.point.y < 1.5f && h.point.y > -2f && !ps.Raycast(h.point + Vector3.up * 0.3f, Vector3.up, out _, 5.5f); }
            }
            var runs = new List<(Vector3 a, Vector3 b, float len)>();
            // along x: for each row, runs of street cells whose cells are also street 4 m to each side (8 m wide)
            for (int j = 2; j < nz - 2; j++)
            {
                int start = -1;
                for (int i = 0; i <= nx; i++)
                {
                    bool ok = i < nx && street[i, j] && street[i, j - 2] && street[i, j + 2];
                    if (ok && start < 0) start = i;
                    if (!ok && start >= 0) { if ((i - start) * step >= 50) runs.Add((new Vector3(area.xMin + start * step, 0, area.yMin + j * step), new Vector3(area.xMin + (i - 1) * step, 0, area.yMin + j * step), (i - start) * step)); start = -1; }
                }
            }
            for (int i = 2; i < nx - 2; i++)
            {
                int start = -1;
                for (int j = 0; j <= nz; j++)
                {
                    bool ok = j < nz && street[i, j] && street[i - 2, j] && street[i + 2, j];
                    if (ok && start < 0) start = j;
                    if (!ok && start >= 0) { if ((j - start) * step >= 50) runs.Add((new Vector3(area.xMin + i * step, 0, area.yMin + start * step), new Vector3(area.xMin + i * step, 0, area.yMin + (j - 1) * step), (j - start) * step)); start = -1; }
                }
            }
            // keep the longest runs that are not near-duplicates of a kept one (parallel within 10 m)
            var kept = new List<(Vector3 a, Vector3 b, float len)>();
            foreach (var r in runs.OrderByDescending(r => r.len))
            {
                bool alongX = Mathf.Abs(r.a.z - r.b.z) < 0.1f;
                if (kept.Any(k => (Mathf.Abs(k.a.z - k.b.z) < 0.1f) == alongX && (alongX ? Mathf.Abs(k.a.z - r.a.z) : Mathf.Abs(k.a.x - r.a.x)) < 10f)) continue;
                kept.Add(r);
                if (kept.Count >= 6) break;
            }
            const string Cars = "Assets/_DLNK/Neon City/[Prefabs]/City Builder/2_Deco/Street Deco/Cars/";
            var holder = new GameObject("Traffic"); holder.transform.SetParent(parent);
            var tr = holder.AddComponent<SoTraffic>();
            tr.GroundScale = 1f; tr.AirScale = 1f;
            tr.GroundCars = new[] { "UrbanCar00", "UrbanCar00b", "UrbanCar00c", "UrbanCar00d", "UrbanCar00e Variant" }.Select(c => AssetDatabase.LoadAssetAtPath<GameObject>(Cars + c + ".prefab")).Where(x => x).ToArray();
            tr.AirCars = new[] { "FloatingCar00", "FloatingCar00b", "FloatingCar00c", "FloatingCar00d", "FloatingCar00e Variant" }.Select(c => AssetDatabase.LoadAssetAtPath<GameObject>(Cars + c + ".prefab")).Where(x => x).ToArray();
            var rng = new System.Random(11);
            foreach (var r in kept)
            {
                var dir = (r.b - r.a).normalized; var side = Vector3.Cross(Vector3.up, dir) * 1.8f;
                tr.Lanes.Add(new SoTraffic.Lane { From = r.a + side + Vector3.up * 0.05f, To = r.b + side + Vector3.up * 0.05f, Speed = 9, Cars = Mathf.Max(2, (int)(r.len / 22f)) });
                tr.Lanes.Add(new SoTraffic.Lane { From = r.b - side + Vector3.up * 0.05f, To = r.a - side + Vector3.up * 0.05f, Speed = 8, Cars = Mathf.Max(2, (int)(r.len / 22f)) });
            }
            // air lanes: through the canyons over the streets and across the whole district, at several heights
            for (int k = 0; k < kept.Count; k++)
            {
                var r = kept[k]; var dir = (r.b - r.a).normalized;
                float y = 18 + 9 * (k % 4);
                tr.Lanes.Add(new SoTraffic.Lane { From = r.a - dir * 200 + Vector3.up * y, To = r.b + dir * 200 + Vector3.up * y, Speed = 22, Cars = 3, Air = true });
            }
            for (int k = 0; k < 4; k++)
            {
                float z = area.yMin + area.height * (0.2f + 0.2f * k), y = 45 + 12 * k;
                tr.Lanes.Add(new SoTraffic.Lane { From = new Vector3(area.xMin - 300, y, z), To = new Vector3(area.xMax + 300, y, z), Speed = 30 + 4 * k, Cars = 5, Air = true });
                tr.Lanes.Add(new SoTraffic.Lane { From = new Vector3(area.xMin + area.width * (0.25f * k + 0.1f), y + 6, area.yMax + 300), To = new Vector3(area.xMin + area.width * (0.25f * k + 0.1f), y + 6, area.yMin - 300), Speed = 26, Cars = 4, Air = true });
            }
            return tr.Lanes.Count;
        }

        const string Road = "Assets/_DLNK/Neon City/[Prefabs]/City Builder/0_Basic/Streets Build/Streets/Road/Optimized/";
        const string Terrain = "Assets/_DLNK/Neon City/[Prefabs]/City Builder/0_Basic/Building Elements/Basic Shapes/Horizontal/";

        // A kit piece with its bounds centred on (x, z), its top at y, turned by yaw.
        static GameObject Fit(string path, Transform parent, float x, float z, float y, float yaw)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!pf) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0, yaw, 0));
            var rs = go.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            go.transform.position = new Vector3(x - b.center.x, y - b.max.y, z - b.center.z);
            return go;
        }

        // Two lanes of 5 m road tiles (StreetRoad00 and 01) round the rect, 10 m wide, centred on its edge.
        static void RingRoad(Transform parent, Rect r, float y)
        {
            var holder = new GameObject("Ring road").transform; holder.SetParent(parent);
            for (float x = r.xMin; x < r.xMax + 5; x += 10)
                foreach (var z in new[] { r.yMin, r.yMax })
                { Fit(Road + "StreetRoad00.prefab", holder, x, z - 2.5f, y, 0); Fit(Road + "StreetRoad01.prefab", holder, x, z + 2.5f, y, 180); }
            for (float z = r.yMin + 5; z < r.yMax - 5; z += 10)
                foreach (var x in new[] { r.xMin, r.xMax })
                { Fit(Road + "StreetRoad00.prefab", holder, x - 2.5f, z, y, 90); Fit(Road + "StreetRoad01.prefab", holder, x + 2.5f, z, y, 270); }
            foreach (var t in holder.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
        }

        // Kit city ground (CityTerrain_Base_10x10) round the ring out to `reach` metres, just under the road.
        static void Ground(Transform parent, Rect ring, float y, float reach)
        {
            var holder = new GameObject("Ground").transform; holder.SetParent(parent);
            var outer = new Rect(ring.xMin - reach, ring.yMin - reach, ring.width + 2 * reach, ring.height + 2 * reach);
            var inner = new Rect(ring.xMin + 6, ring.yMin + 6, ring.width - 12, ring.height - 12);   // the island has its own floor
            for (float x = outer.xMin; x < outer.xMax; x += 10)
                for (float z = outer.yMin; z < outer.yMax; z += 10)
                {
                    if (inner.Contains(new Vector2(x + 5, z + 5))) continue;
                    var go = Fit(Terrain + "CityTerrain_Base_10x10.prefab", holder, x + 5, z + 5, y, 0);
                    if (go) go.isStatic = true;
                }
        }

        // Two loops round the ring road, one each way, so cars turn the corners instead of piling up at them.
        static void RingTraffic(SoTraffic tr, Rect r, float y)
        {
            if (!tr) return;
            Vector3[] Loop(float inset) => new[] { new Vector3(r.xMin + inset, y + 0.1f, r.yMin + inset), new Vector3(r.xMax - inset, y + 0.1f, r.yMin + inset), new Vector3(r.xMax - inset, y + 0.1f, r.yMax - inset), new Vector3(r.xMin + inset, y + 0.1f, r.yMax - inset) };
            var outer = Loop(-2.5f); var inner = Loop(2.5f); System.Array.Reverse(inner);
            tr.Lanes.Add(new SoTraffic.Lane { Loop = outer, Speed = 11, Cars = 9 });
            tr.Lanes.Add(new SoTraffic.Lane { Loop = inner, Speed = 10, Cars = 8 });
        }
    }
}
