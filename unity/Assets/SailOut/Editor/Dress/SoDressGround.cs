// SailOut Uplink ground dressing (visual critic 2026-12-02 A-5, A-6; plan 2026-12-02-sailout-level-cohesion section 6, C-8).
// Runs inside M5 before Slim() so everything it adds merges. Kept out of SoRebuild.cs; the one call line there is SoDressGround.Run(root).
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SailOut.EditorTools
{
    public static class SoDressGround
    {
        const string KitGround = "Assets/_DLNK/Neon City/[Prefabs]/City Builder/0_Basic/Building Elements/Basic Shapes/Horizontal/CityTerrain_Base_10x10.prefab";
        const string WaterMat = "Assets/_DLNK/Neon City/Source/Materials/Special/Misc/Water 1.mat";
        const string FloorMat = SoSceneBuilder.Root + "/Materials/SoCityFloor.mat";

        const string NC = "Assets/_DLNK/Neon City/[Prefabs]/City Builder/";
        const string Deco = NC + "2_Deco/Street Deco/";

        // C-8 ground detail, all visual only (every collider on a dressing piece is stripped, so the spine lanes the mech walks are
        // untouched): kerbs, sidewalk strips, a drain cover now and then and a zebra crossing on each kit link road; graffiti planes on
        // the street walls of the slums and the north band. The pieces go in before Slim so they merge with the rest of the level.
        public static void Run(Transform root)
        {
            FixFloors();
            var old = root.Find("Ground dress"); if (old) Object.DestroyImmediate(old.gameObject);
            var holder = new GameObject("Ground dress").transform; holder.SetParent(root);
            Physics.SyncTransforms();
            var ps = root.gameObject.scene.GetPhysicsScene();
            int kerbs = 0, walks = 0, drains = 0, bars = 0;
            foreach (var link in root.GetComponentsInChildren<Transform>().Where(t => t.name == "Link road").ToArray())
            {
                var rs = link.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) continue;
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                if (b.size.x < b.size.z) continue;   // the dressing runs along x; the three link roads all do
                RoadEdges(holder, ps, b, ref kerbs, ref walks, ref drains, ref bars);
            }
            int g1 = Graffiti(holder, ps, new Rect(-76, -60, 140, 140), 70, 2026);    // slums (Low Town island)
            int g2 = Graffiti(holder, ps, new Rect(54, 66, 170, 46), 24, 2027);       // north band
            Debug.Log($"[SailOut] SoDressGround: {kerbs} kerbs, {walks} sidewalk pieces, {drains} drains, {bars} crossing bars, graffiti {g1} slums + {g2} north band");
        }

        // Places a prefab with its bounds centred on (x, z), its lowest point at y, yaw about up, optional scale; no colliders, scripts or LODs.
        static GameObject Put(string path, Transform parent, float x, float z, float y, float yaw, Vector3? scale = null)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (!pf) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var m in go.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(m);
            foreach (var l in go.GetComponentsInChildren<LODGroup>(true)) Object.DestroyImmediate(l);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0, yaw, 0));
            if (scale.HasValue) go.transform.localScale = scale.Value;
            var rs = go.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) { Object.DestroyImmediate(go); return null; }
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            go.transform.position = new Vector3(x - b.center.x, y - b.min.y, z - b.center.z);
            foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            return go;
        }

        // Kerb, two 1 m sidewalk strips, a drain cover every 20 m (alternating sides) and a zebra crossing mid-road, along an x-running road.
        static void RoadEdges(Transform holder, PhysicsScene ps, Bounds b, ref int kerbs, ref int walks, ref int drains, ref int bars)
        {
            float top = b.max.y, zc = b.center.z, hw = b.extents.z, x0 = b.min.x + 2f, x1 = b.max.x - 2f;
            var kerb = Deco + "Sidewalk/Curb/CurbLow00.prefab";
            var walk = Deco + "Sidewalk/Sidewalk Base/CityTerrain_Sidewalk_5.prefab";
            var drain = Deco + "Street Furniture/SewerCover002.prefab";
            // free = nothing of height over 0.4 m already stands there (a wall, a prop, the gate work of another task)
            bool Free(float x, float z) => !ps.Raycast(new Vector3(x, top + 5f, z), Vector3.down, out var h, 6f, ~0, QueryTriggerInteraction.Ignore) || h.point.y < top + 0.4f;
            foreach (float s in new[] { -1f, 1f })
            {
                float edge = zc + s * hw;
                for (float x = x0 + 1f; x < x1; x += 2f)
                    if (Free(x, edge + s * 0.6f) && Put(kerb, holder, x, edge + s * 0.1f, top, 90) != null) kerbs++;
                for (float x = x0 + 2.5f; x < x1 - 2f; x += 5f)
                    foreach (float off in new[] { 0.7f, 1.7f })
                        if (Free(x, edge + s * off) && Put(walk, holder, x, edge + s * off, top - 0.04f, 90) != null) walks++;
                for (float x = x0 + 10f + (s > 0 ? 10f : 0f); x < x1 - 4f; x += 20f)
                    if (Put(drain, holder, x, edge - s * 0.6f, top, 0) != null) drains++;
            }
            // zebra crossing: 8 bars of the 6 m road line, stretched to the road's width, across both lanes mid-road
            var bar = Deco + "Road Marks/RoadMark000.prefab";
            float cx = b.center.x;
            for (int k = 0; k < 8; k++)
                if (Put(bar, holder, cx - 3.15f + k * 0.9f, zc, top + 0.02f, 90, new Vector3(2f * hw / 6f, 1f, 1f)) != null) bars++;
        }

        // Graffiti planes (the pack's 1 x 1 m tags, scaled 2 to 3.4 m) on vertical street-wall faces found by a ray from a street point,
        // 1.4 to 2.8 m up, at least 5 m apart. Each plane is turned so the side its mesh normal faces looks out of the wall.
        static int Graffiti(Transform holder, PhysicsScene ps, Rect zone, int want, int seed)
        {
            var paths = Enumerable.Range(0, 35).Select(i => Deco + $"Graffiti/GraffitiPlane{i:00}.prefab").Where(p => AssetDatabase.LoadAssetAtPath<GameObject>(p)).ToArray();
            if (paths.Length == 0) return 0;
            var rnd = new System.Random(seed); var placed = new System.Collections.Generic.List<Vector3>();
            for (int attempt = 0; attempt < 4000 && placed.Count < want; attempt++)
            {
                var o = new Vector3(zone.xMin + (float)rnd.NextDouble() * zone.width, 8f, zone.yMin + (float)rnd.NextDouble() * zone.height);
                if (!ps.Raycast(o, Vector3.down, out var gh, 40f, ~0, QueryTriggerInteraction.Ignore) || gh.point.y > 0.6f || gh.normal.y < 0.9f) continue;   // street level only
                float yaw = (float)rnd.NextDouble() * 360f; var dir = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                var from = gh.point + Vector3.up * 1.6f;
                if (!ps.Raycast(from, dir, out var wh, 7f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(wh.normal.y) > 0.12f) continue;
                if (wh.point.y - gh.point.y > 3f) continue;
                float h = gh.point.y + 1.4f + (float)rnd.NextDouble() * 1.4f;
                var at = new Vector3(wh.point.x, h, wh.point.z) + wh.normal * 0.04f;
                if (placed.Any(q => (q - at).sqrMagnitude < 25f)) continue;
                // the wall must run on both sides of the tag, or it hangs over a gap: two more rays 1.3 m either way along it
                var side = Vector3.Cross(Vector3.up, wh.normal);
                if (!ps.Raycast(new Vector3(at.x, h, at.z) + side * 1.3f + wh.normal * 0.5f, -wh.normal, 1f, ~0, QueryTriggerInteraction.Ignore) ||
                    !ps.Raycast(new Vector3(at.x, h, at.z) - side * 1.3f + wh.normal * 0.5f, -wh.normal, 1f, ~0, QueryTriggerInteraction.Ignore)) continue;
                float sc = 2f + (float)rnd.NextDouble() * 1.4f;
                var go = Put(paths[rnd.Next(paths.Length)], holder, at.x, at.z, 0f, 0f, Vector3.one * sc);
                if (!go) continue;
                var mf = go.GetComponentInChildren<MeshFilter>();
                var fn = mf && mf.sharedMesh && mf.sharedMesh.normals.Length > 0 ? mf.transform.TransformDirection(mf.sharedMesh.normals[0]) : Vector3.right;
                go.transform.rotation = Quaternion.FromToRotation(fn, wh.normal) * go.transform.rotation;
                var rs = go.GetComponentsInChildren<Renderer>(); var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
                go.transform.position += at - bb.center;
                placed.Add(at);
            }
            return placed.Count;
        }

        // A-5. (a) The far city floor was a lit near-black plane that never swapped to toon, so past the kit ground it read as a black
        // strip. It is now the kit's own pavement material (toon-tagged, so L swaps it), tiled every 10 m and lifted to a dark but
        // readable value. (b) The slums' floor "Water 1" turned flat mint with dark blobs in toon and near-black in lit: it is the same
        // pavement, tiled to the island, kept at the kit ground's value so it matches the streets round it.
        public static void FixFloors()
        {
            var ground = AssetDatabase.LoadAssetAtPath<GameObject>(KitGround)?.GetComponentInChildren<Renderer>()?.sharedMaterial;
            if (!ground) { Debug.LogWarning("[SailOut] SoDressGround: kit ground material not found"); return; }
            var tex = ground.GetTexture("_BaseMap");

            var fm = AssetDatabase.LoadAssetAtPath<Material>(FloorMat);
            if (!fm) { fm = new Material(ground); AssetDatabase.CreateAsset(fm, FloorMat); }
            Pavement(fm, ground, tex, new Color(0.30f, 0.30f, 0.36f), new Vector2(250f, 180f));   // plane UV 0..1 over 2500 x 1800 m: a tile per 10 m

            var w = AssetDatabase.LoadAssetAtPath<Material>(WaterMat);
            if (w)
            {
                Pavement(w, ground, tex, new Color(0.8f, 0.8f, 0.85f), new Vector2(12f, 12f));   // island floor, UV 0..1 over 116 m
                foreach (var prop in new[] { "_EmissionColor" }) if (w.HasProperty(prop)) w.SetColor(prop, Color.black);
            }
            AssetDatabase.SaveAssets();
        }

        // Toon pavement on `m`: the kit ground's shader and look values, with a texture, tint and tiling of its own.
        // The "orig" tag (the lit shader L swaps back to) is the ground's.
        static void Pavement(Material m, Material ground, Texture tex, Color tint, Vector2 tiling)
        {
            m.shader = ground.shader;
            m.CopyPropertiesFromMaterial(ground);
            m.SetOverrideTag(SailOut.SoLook.Tag, ground.GetTag(SailOut.SoLook.Tag, false));
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", tint);
            m.SetTextureScale("_BaseMap", tiling); m.SetTextureOffset("_BaseMap", Vector2.zero);
            if (m.HasProperty("_ColorDim")) m.SetColor("_ColorDim", Color.Lerp(tint * 0.35f, new Color(0.07f, 0.05f, 0.16f), 0.55f));
            EditorUtility.SetDirty(m);
        }

        // A-6. The CYBERBR0 sign text used the GUI/Text Shader (ignores depth, draws both faces) and showed through the slum block
        // behind it. SoSignText swaps in SailOut/SignText at runtime; the font's own material stays on the renderer in the saved scene.
        public static void DepthTestSign(GameObject text)
        {
            var c = text.GetComponent<SailOut.SoSignText>() ?? text.AddComponent<SailOut.SoSignText>();
            c.Sh = Shader.Find("SailOut/SignText");
        }

        // Applies A-5 and A-6 to the built level scene without a full M5 rebuild (the floors are assets; the sign is one component).
        public static void PatchBuiltLevel()
        {
            FixFloors();
            var sc = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(SoRebuild.M1Path, UnityEditor.SceneManagement.OpenSceneMode.Additive);
            foreach (var g in sc.GetRootGameObjects())
                foreach (var t in g.GetComponentsInChildren<Transform>(true))
                    if (t.name == "Sign text" && t.parent && t.parent.name == "Start shop") DepthTestSign(t.gameObject);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(sc);
            UnityEditor.SceneManagement.EditorSceneManager.CloseScene(sc, true);
        }

        [MenuItem("Metr0niks/SailOut/Dress Ground Floors (A-5)")]
        static void FixFloorsMenu() => FixFloors();
    }
}
