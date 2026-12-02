// SailOut Uplink skyline anchors (plan 2026-12-02 section 6, task C-11; visual critic "nothing over the podium is visible from the
// insertion or the relays"). (1) The State tower: one tall closed tower behind the podium with red aircraft beacons every 30 m of height. Its
// height is raised until a ray from 3.5 m over the R1 roof, the overpass deck and the plaza clears everything that has a collider and
// reaches the tower's top. (2) A crown tower on the megablock row, so the row has a skyline of its own. Visual dressing; one box collider per
// tower (so lot and sightline checks see it), well off the spine. Runs inside M5 before Slim(). Menu: Metr0niks/SailOut/Dress Skyline (C-11).
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static SailOut.EditorTools.SoDressEastKit;

namespace SailOut.EditorTools
{
    public static class SoDressSkyline
    {
        const float Top = -1f;
        const string StateTower = Prem + "Neon Buildings/Decorative/Buildings/NeonBuilding_Decorative02.prefab";   // 45 x 234 x 44 at scale 1
        const string CrownTower = Prem + "Neon Buildings/Decorative/Buildings/NeonBuilding_Decorative07.prefab";   // 17 x 92 x 15 at scale 1
        // eye points the tower's top must be seen from (x, y, z): R1 roof, the overpass deck, the plaza (eye = floor + 3.5 m)
        static readonly Vector3[] Eyes = { new Vector3(-31f, 8f + 3.5f, -1f), new Vector3(160f, 7f + 3.5f, 41f), new Vector3(426f, -1f + 3.5f, 62f) };

        public static string Run(Transform root)
        {
            var h = Holder(root, "Skyline dress");
            Physics.SyncTransforms();
            var ps = root.gameObject.scene.GetPhysicsScene();
            var msg = StateTowerAt(h, ps) + "; " + Crown(h, ps);
            Debug.Log("[SailOut] SoDressSkyline: " + msg); return "[SailOut] SoDressSkyline: " + msg;
        }

        static Material RedMat()
        {
            string path = SoSceneBuilder.LevelDir + "/Sections/C11_Beacon.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "C11_Beacon" }; AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", new Color(1f, 0.08f, 0.05f)); EditorUtility.SetDirty(m); return m;
        }

        static readonly RaycastHit[] Hits = new RaycastHit[64];
        // Eyes that see the point `to`: no collider outside `own` between them (the tower's own box is skipped).
        static string Blockers = "";
        static int Seen(PhysicsScene ps, Vector3 to, Transform own)
        {
            int clear = 0; Blockers = "";
            foreach (var e in Eyes)
            {
                var d = to - e; float len = d.magnitude; bool ok = true;
                int n = ps.Raycast(e, d / len, Hits, len - 1f, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++) if (!Hits[i].collider.transform.IsChildOf(own)) { ok = false; Blockers += $" [{Hits[i].collider.name}@{Hits[i].point.x:0},{Hits[i].point.y:0},{Hits[i].point.z:0}]"; break; }
                if (ok) clear++;
            }
            return clear;
        }

        // Sites nearest (604, 62), behind the Uplink plaza's vault building on the link road's axis, that are free; the smallest scale that lets every eye see the top (the tower's near top edge) wins, else the
        // best-seen one is kept at scale 2.5 (a 585 m tower).
        static string StateTowerAt(Transform parent, PhysicsScene ps)
        {
            var sites = new System.Collections.Generic.List<Vector2>();
            for (float x = 600f; x <= 640f; x += 6f) for (float z = 20f; z <= 104f; z += 6f) sites.Add(new Vector2(x, z));
            sites = sites.OrderBy(s => (s - new Vector2(604f, 62f)).sqrMagnitude).ToList();   // behind the plaza's State frontage, on its axis
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(StateTower)) return "State tower prefab missing";
            string log = "State tower: no free site"; int bestClear = -1; Vector2 bestSite = default; Vector2 bestScale = default;
            // (footprint scale, height scale): a needle gets taller until every eye clears the High Town blocks beside the R1 roof (about 700 m)
            foreach (var sc in new[] { new Vector2(1.3f, 1.3f), new Vector2(1.3f, 1.8f), new Vector2(1.3f, 2.4f), new Vector2(1.3f, 3.0f), new Vector2(1.3f, 3.4f) })
            {
                int tried = 0;
                foreach (var s in sites)
                {
                    if (tried >= 6) break;
                    if (SoDressGate2.Taken(ps, s.x, s.y, 45f * sc.x / 2f + 3f, 44f * sc.x / 2f + 3f)) continue;
                    tried++;
                    var go = Put(StateTower, parent, s.x, s.y, Top, 0, new Vector3(sc.x, sc.y, sc.x));
                    if (go == null) return "State tower not placed";
                    var b = BoundsOf(go);
                    var box = new GameObject("Tower collider"); box.transform.SetParent(go.transform, true); box.transform.position = b.center;
                    box.AddComponent<BoxCollider>().size = b.size; box.isStatic = true;
                    Physics.SyncTransforms();
                    // the near top edge: the top corner of the box nearest the eyes (x - extents), at the tower's centre z
                    int clear = Seen(ps, new Vector3(b.min.x, b.max.y - 0.5f, b.center.z), go.transform);
                    log = $"State tower scale {sc.x}x{sc.y} at ({s.x:0},{s.y:0}) top {b.max.y:0} m, {clear}/3 eyes see the top" + Blockers;
                    if (clear > bestClear) { bestClear = clear; bestSite = s; bestScale = sc; }
                    if (clear == Eyes.Length) { Beacons(go, parent, b); return log; }
                    Object.DestroyImmediate(go); Physics.SyncTransforms();
                }
            }
            if (bestScale.x > 0)
            {
                var go = Put(StateTower, parent, bestSite.x, bestSite.y, Top, 0, new Vector3(bestScale.x, bestScale.y, bestScale.x));
                var b = BoundsOf(go);
                var box = new GameObject("Tower collider"); box.transform.SetParent(go.transform, true); box.transform.position = b.center;
                box.AddComponent<BoxCollider>().size = b.size; box.isStatic = true; Physics.SyncTransforms();
                Beacons(go, parent, b);
                return $"State tower scale {bestScale.x}x{bestScale.y} at ({bestSite.x:0},{bestSite.y:0}) top {b.max.y:0} m, best {bestClear}/3 eyes see the top";
            }
            return log;
        }

        // Four emissive cubes round the shaft every 30 m of height, a red light on top and a red pool at the foot.
        static void Beacons(GameObject go, Transform parent, Bounds b)
        {
            var mat = RedMat();
            for (float y = 30f; y <= b.max.y - 2f; y += (y < 180f ? 30f : 60f))
                foreach (var (dx, dz) in new[] { (1f, 1f), (-1f, 1f), (1f, -1f), (-1f, -1f) })
                {
                    var c = GameObject.CreatePrimitive(PrimitiveType.Cube); c.name = "Beacon"; c.transform.SetParent(go.transform, true);
                    c.transform.position = new Vector3(b.center.x + dx * (b.extents.x + 0.3f), y, b.center.z + dz * (b.extents.z + 0.3f)); c.transform.localScale = Vector3.one * 2.4f;
                    Object.DestroyImmediate(c.GetComponent<Collider>()); c.GetComponent<Renderer>().sharedMaterial = mat; c.isStatic = true;
                }
            PointAt(parent, "State tower crown", new Vector3(b.center.x, b.max.y + 3f, b.center.z), new Color(1f, 0.1f, 0.08f), 40f, 30f);
            PointAt(parent, "State tower base", new Vector3(b.min.x - 4f, 8f, b.center.z), new Color(1f, 0.15f, 0.1f), 24f, 14f);
        }

        // A lower crown tower on the row: the first free site on a short list, scaled 1.4.
        static string Crown(Transform parent, PhysicsScene ps)
        {
            foreach (var s in new[] { new Vector2(372f, 24f), new Vector2(392f, 20f), new Vector2(352f, 30f), new Vector2(412f, 22f), new Vector2(330f, 22f), new Vector2(380f, 90f), new Vector2(340f, 96f) })
            {
                float sc = 1.4f; float w = 17f * sc / 2f + 2f, d = 15f * sc / 2f + 2f;
                if (SoDressGate2.Taken(ps, s.x, s.y, w, d)) continue;
                var go = Put(CrownTower, parent, s.x, s.y, Top, 0, Vector3.one * sc); if (go == null) continue;
                var b = BoundsOf(go);
                var box = new GameObject("Tower collider"); box.transform.SetParent(go.transform, true); box.transform.position = b.center;
                box.AddComponent<BoxCollider>().size = b.size; box.isStatic = true; Physics.SyncTransforms();
                PointAt(parent, "Crown light", new Vector3(s.x, b.max.y + 2f, s.y), new Color(0.5f, 0.95f, 1f), 28f, 16f);
                return $"Crown tower at ({s.x:0},{s.y:0}) top {b.max.y:0} m";
            }
            return "Crown tower: no free site";
        }

        [MenuItem("Metr0niks/SailOut/Dress Skyline (C-11)")]
        static void Menu()
        {
            var sc = EditorSceneManager.OpenScene(SoRebuild.M1Path, OpenSceneMode.Additive);
            try { var root = sc.GetRootGameObjects().First(g => g.name == "Undercity (rebuild)").transform; System.IO.File.WriteAllText("/tmp/claude-1000/dress-east/last_skyline.txt", Run(root)); EditorSceneManager.SaveScene(sc); }
            finally { EditorSceneManager.CloseScene(sc, true); }
        }
    }
}
