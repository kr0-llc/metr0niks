// SailOut Uplink network ends and traffic (plan 2026-12-02-sailout-level-cohesion, task C-10; baseline 2026-12-02-cohesion-baseline.txt (c)).
// Runs in M5 before Slim(); the one call line there is SoDressTraffic.Run(root). Idempotent: it deletes its own holder first and (as
// lanes are rebuilt by M2..M4 each M5) only edits lanes that are already final.
//  1. Air lanes run to beyond the far ring (the map rect plus FarMargin) at both ends, so no air lane starts or ends inside the city and
//     every one crosses the seams. Cars are added in proportion (capped) so the density inside the city holds.
//  2. A ground lane end that meets a wall (or is not joined to another lane) gets a garage mouth (kit GateLarge00, the vaults' gate) set in
//     that wall: the lane runs up to the door and the cars drive into it instead of stopping and vanishing in the street.
//  3. A FlyingTrain line (a 3-carriage train each way) over the avenue's long axis, city edge to city edge.
//  4. A ground freight line at the north edge on kit rail, from the city's west edge to a tunnel mouth in the north platform.
// All dressing here is visual: no collider, script or trigger survives on any piece.
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SailOut.EditorTools
{
    public static class SoDressTraffic
    {
        const string NC = "Assets/_DLNK/Neon City/[Prefabs]/City Builder/";
        const string GatePath = NC + "3_Active/Doors/GateLarge00/GateLarge00 Variant.prefab";
        const string Moving = NC + "2_Deco/Street Deco/Cars/MovingCars/";
        const string Rail = NC + "2_Deco/Street Deco/Railway/";
        const string TrainDir = SoSceneBuilder.LevelDir + "/Sections";
        const float FarMargin = 140f;   // air lanes end this far outside the map rect: past the far ring
        const float GateScale = 1.5f;

        [UnityEditor.MenuItem("Metr0niks/SailOut/Dress Traffic (needs M5 scene, not saved)")]
        static void Menu()
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
            var root = scene.GetRootGameObjects().First(g => g.name == "Undercity (rebuild)").transform;
            Debug.Log("[SailOut] SoDressTraffic (test, scene not saved): " + Dress(root));
        }

        public static void Run(Transform root) => Debug.Log("[SailOut] SoDressTraffic: " + Dress(root));

        static string Dress(Transform root)
        {
            var old = root.Find("Traffic dress"); if (old) Object.DestroyImmediate(old.gameObject);
            var h = new GameObject("Traffic dress").transform; h.SetParent(root);
            Physics.SyncTransforms();
            var ps = root.gameObject.scene.GetPhysicsScene();
            var all = root.GetComponentsInChildren<SoTraffic>(true).ToList();

            // 1. air lanes to the far ring
            var far = new Rect(SoCohesionCheck.MapRect.xMin - FarMargin, SoCohesionCheck.MapRect.yMin - FarMargin, SoCohesionCheck.MapRect.width + 2 * FarMargin, SoCohesionCheck.MapRect.height + 2 * FarMargin);
            int extended = 0, airTotal = 0;
            foreach (var tr in all)
                foreach (var ln in tr.Lanes.Where(l => l.Air && (l.Loop == null || l.Loop.Length == 0)))
                {
                    airTotal++;
                    float len0 = Vector3.Distance(ln.From, ln.To);
                    var d = (ln.To - ln.From); d.y = 0; d.Normalize();
                    if (d.sqrMagnitude < 0.5f) continue;
                    bool changed = false;
                    while (far.Contains(new Vector2(ln.To.x, ln.To.z))) { ln.To += d * 20f; changed = true; }
                    while (far.Contains(new Vector2(ln.From.x, ln.From.z))) { ln.From -= d * 20f; changed = true; }
                    if (!changed) continue;
                    extended++;
                    float ratio = Vector3.Distance(ln.From, ln.To) / Mathf.Max(1f, len0);
                    ln.Cars = Mathf.Max(ln.Cars, Mathf.RoundToInt(ln.Cars * Mathf.Min(ratio, 1.5f)));
                }

            // 2. ground lane ends
            var gates = new List<Vector3>();
            foreach (var g in root.GetComponentsInChildren<Transform>(true)) if (g.name.StartsWith("GateLarge")) gates.Add(g.position);
            var owner = new Dictionary<SoTraffic.Lane, SoTraffic>();
            foreach (var tr in all) foreach (var l in tr.Lanes) owner[l] = tr;
            var ground = owner.Keys.Where(l => !l.Air && (l.Loop == null || l.Loop.Length == 0)).ToList();
            int portals = 0, toEdge = 0, loops = 0, open = 0; var openList = new List<string>(); var gone = new HashSet<SoTraffic.Lane>();
            for (int i = 0; i < ground.Count; i++)
                foreach (bool atTo in new[] { false, true })
                {
                    var ln = ground[i]; if (gone.Contains(ln)) continue;
                    var e = atTo ? ln.To : ln.From; var other = atTo ? ln.From : ln.To;
                    var d = e - other; d.y = 0; if (d.sqrMagnitude < 1f) continue; d.Normalize();
                    if (Edge(e) <= 6f || gates.Any(q => Flat(q, e) <= 6f)) continue;
                    // the end meets a wall within 8 m, or no lane joins it within 6 m and a wall stands within 30 m
                    bool joined = false;
                    for (int j = 0; j < ground.Count && !joined; j++) if (j != i && !gone.Contains(ground[j])) joined = SegDist(e, ground[j].From, ground[j].To) <= 6f;
                    if (TryWall(ps, e, d, joined ? 8f : 30f, out var hit))
                    {
                        var gate = Gate(h, ps, hit);
                        if (!gate) continue;
                        gates.Add(gate.transform.position);
                        var ne = e + d * Mathf.Max(0f, Vector3.Dot(hit.point - e, d) - 1.2f);   // up to 1.2 m short of the door
                        if (atTo) ln.To = ne; else ln.From = ne;
                        portals++; continue;
                    }
                    if (joined) continue;
                    // open street end: run on to the map edge when it is near, else turn the lane and its opposite twin into a loop
                    float toEdgeD = EdgeAlong(e, d);
                    if (toEdgeD <= 25f)
                    {
                        var ne = e + d * Mathf.Max(0f, toEdgeD - 4f);
                        if (atTo) ln.To = ne; else ln.From = ne;
                        toEdge++; continue;
                    }
                    SoTraffic.Lane twin = null; var ld = (ln.To - ln.From).normalized;
                    foreach (var o in ground)
                        if (o != ln && !gone.Contains(o) && Vector3.Dot((o.To - o.From).normalized, ld) < -0.9f && SegDist(o.From, ln.From, ln.To) <= 8f && SegDist(o.To, ln.From, ln.To) <= 8f && Flat(o.From, ln.To) <= 12f && Flat(o.To, ln.From) <= 15f) { twin = o; break; }
                    if (twin != null && owner[ln] == owner[twin])
                    {
                        var tr = owner[ln];
                        tr.Lanes.Remove(ln); tr.Lanes.Remove(twin); gone.Add(ln); gone.Add(twin);
                        tr.Lanes.Add(new SoTraffic.Lane { Loop = new[] { ln.From, ln.To, twin.From, twin.To }, Speed = ln.Speed, Cars = ln.Cars + twin.Cars });
                        loops++; continue;
                    }
                    open++; openList.Add($"({e.x:0},{e.z:0})");
                }

            // 3. FlyingTrain line over the avenue's long axis (z 41), one train each way
            var trainCar = TrainPrefab("SoTrainFlying", new[] { Moving + "FlyingTrain00.prefab", Moving + "FlyingTrain00b Variant.prefab", Moving + "FlyingTrain00.prefab" }, 90f, 10.6f);
            if (trainCar)
            {
                var tt = new GameObject("Flying train line").transform; tt.SetParent(h);
                var st = tt.gameObject.AddComponent<SoTraffic>(); st.AirCars = new[] { trainCar }; st.AirScale = 2f; st.GroundCars = new GameObject[0];
                float x0 = far.xMin, x1 = far.xMax;
                st.Lanes.Add(new SoTraffic.Lane { From = new Vector3(x0, 50f, 38f), To = new Vector3(x1, 50f, 38f), Speed = 26f, Cars = 3, Air = true });
                st.Lanes.Add(new SoTraffic.Lane { From = new Vector3(x1, 58f, 44f), To = new Vector3(x0, 58f, 44f), Speed = 22f, Cars = 3, Air = true });
            }

            // 4. freight line at the north edge
            string freight = Freight(h, ps, root, gates);
            foreach (var t in h.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            return $"{airTotal} air lanes ({extended} extended to the far ring), {portals} garage mouths, {toEdge} ends run to the map edge, {loops} loops, {open} open ends left {string.Join(" ", openList)}; train line {(trainCar ? "yes" : "NO")}; {freight}";
        }

        static float Edge(Vector3 p) { var r = SoCohesionCheck.MapRect; return Mathf.Min(p.x - r.xMin, r.xMax - p.x, p.z - r.yMin, r.yMax - p.z); }
        static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
        // Metres from `e` along `d` to the map rect's edge.
        static float EdgeAlong(Vector3 e, Vector3 d)
        {
            var r = SoCohesionCheck.MapRect; float t = float.MaxValue;
            if (d.x > 0.01f) t = Mathf.Min(t, (r.xMax - e.x) / d.x); else if (d.x < -0.01f) t = Mathf.Min(t, (r.xMin - e.x) / d.x);
            if (d.z > 0.01f) t = Mathf.Min(t, (r.yMax - e.z) / d.z); else if (d.z < -0.01f) t = Mathf.Min(t, (r.yMin - e.z) / d.z);
            return t;
        }
        static float SegDist(Vector3 p, Vector3 a, Vector3 b)
        {
            var ab = new Vector2(b.x - a.x, b.z - a.z); var ap = new Vector2(p.x - a.x, p.z - a.z);
            float t = ab.sqrMagnitude < 1e-4f ? 0 : Mathf.Clamp01(Vector2.Dot(ap, ab) / ab.sqrMagnitude);
            return (ap - ab * t).magnitude;
        }

        // A wall ahead of `e` along `d` within `max` m: a near-vertical face met by rays at 1.5 and 3.5 m.
        static bool TryWall(PhysicsScene ps, Vector3 e, Vector3 d, float max, out RaycastHit hit)
        {
            hit = default; float best = float.MaxValue;
            foreach (float y in new[] { 1.5f, 3.5f })
                if (ps.Raycast(new Vector3(e.x, e.y + y, e.z), d, out var h, max, ~0, QueryTriggerInteraction.Ignore) && Mathf.Abs(h.normal.y) < 0.3f && h.distance < best)
                { best = h.distance; hit = h; }
            return best < float.MaxValue;
        }

        // A kit garage mouth (the vaults' GateLarge00, scripts and colliders stripped) set against the wall at `hit`, facing out of it.
        static GameObject Gate(Transform parent, PhysicsScene ps, RaycastHit hit, float scale = GateScale)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(GatePath); if (!pf) return null;
            var g = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent);
            PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            Strip(g);
            var n = new Vector3(hit.normal.x, 0, hit.normal.z).normalized;
            float floor = hit.point.y;
            if (ps.Raycast(hit.point + n * 2f + Vector3.up * 3f, Vector3.down, out var fh, 8f, ~0, QueryTriggerInteraction.Ignore)) floor = fh.point.y;
            g.transform.localScale = Vector3.one * scale;
            g.transform.SetPositionAndRotation(new Vector3(hit.point.x, floor, hit.point.z) + n * 0.2f, Quaternion.LookRotation(n, Vector3.up));
            return g;
        }

        static void Strip(GameObject g)
        {
            foreach (var mb in g.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(mb);
            foreach (var t in g.GetComponentsInChildren<Transform>(true).Where(t => t && t.name.StartsWith("[ColliderActive]")).ToArray()) Object.DestroyImmediate(t.gameObject);
            foreach (var c in g.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var l in g.GetComponentsInChildren<LODGroup>(true)) Object.DestroyImmediate(l);
        }

        // A coupled train as one prefab asset: the pieces in a row along z (each turned by `yaw` first so its length runs along z), the
        // whole centred. SoTraffic drives it nose-first along +z, so the pieces' own long axis must be z after the yaw.
        static GameObject TrainPrefab(string name, string[] pieces, float yaw, float spacing)
        {
            var root = new GameObject(name);
            for (int k = 0; k < pieces.Length; k++)
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(pieces[k]); if (!pf) { Object.DestroyImmediate(root); return null; }
                var g = (GameObject)PrefabUtility.InstantiatePrefab(pf, root.transform);
                PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                Strip(g);
                g.transform.localPosition = new Vector3(0, 0, (k - (pieces.Length - 1) / 2f) * spacing);
                g.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            }
            if (!AssetDatabase.IsValidFolder(TrainDir)) AssetDatabase.CreateFolder(SoSceneBuilder.LevelDir, "Sections");
            var asset = PrefabUtility.SaveAsPrefabAsset(root, $"{TrainDir}/{name}.prefab");
            Object.DestroyImmediate(root);
            return asset;
        }

        // The freight line: kit rail laid on the ground along x at FreightZ from the city's west edge to where a platform wall stops it,
        // a tunnel mouth in that wall, and a 4-carriage kit freight train (UrbanTrain00) on a ground lane between the two.
        const float FreightZ = 186f, FreightX0 = -126f;
        static string Freight(Transform h, PhysicsScene ps, Transform root, List<Vector3> gates)
        {
            var rail = AssetDatabase.LoadAssetAtPath<GameObject>(Rail + "CityTerrain_Rail_10x10.prefab");
            var car = TrainPrefab("SoTrainFreight", new[] { Rail + "UrbanTrain00.prefab", Rail + "UrbanTrain00b.prefab", Rail + "UrbanTrain00.prefab", Rail + "UrbanTrain00b.prefab" }, 0f, 10.6f);
            if (!rail || !car) return "freight: kit rail or train missing";
            // walk east from the west edge while a 4.5 m tall, 6 m wide box is free; the end is the first blocked step
            float x = FreightX0; float y = -1.2f;
            while (x < 700f && !Physics.CheckBox(new Vector3(x + 1, y + 3.5f, FreightZ), new Vector3(1f, 2.4f, 3.2f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) x += 2f;
            float xEnd = x - 1f;
            var ground = new GameObject("Freight rail").transform; ground.SetParent(h);
            int tiles = 0;
            for (float tx = FreightX0 + 5f; tx < xEnd - 1f; tx += 10f)
                if (Lay(rail, ground, tx, FreightZ, y + 0.05f)) tiles++;
            // a tunnel mouth where it ends at a wall
            string tun = "no wall";
            RaycastHit hit = default; bool wall = false;
            foreach (float dz in new[] { 0f, 1.5f, -1.5f, 3f, -3f, 5f, -5f })
                if (!wall) wall = TryWall(ps, new Vector3(xEnd, y, FreightZ + dz), Vector3.right, 20f, out hit);
            if (wall)
            {
                var gate = Gate(h, ps, hit, 2.2f);
                if (gate) { gates.Add(gate.transform.position); xEnd = hit.point.x - 1.5f; tun = "tunnel mouth at x " + hit.point.x.ToString("0"); }
            }
            var tt = new GameObject("Freight line").transform; tt.SetParent(h);
            var st = tt.gameObject.AddComponent<SoTraffic>(); st.GroundCars = new[] { car }; st.AirCars = new GameObject[0]; st.GroundScale = 1.3f;
            st.Lanes.Add(new SoTraffic.Lane { From = new Vector3(FreightX0, y + 0.3f, FreightZ), To = new Vector3(xEnd, y + 0.3f, FreightZ), Speed = 14f, Cars = 2 });
            return $"freight rail {tiles} tiles x {FreightX0:0}..{xEnd:0} at z {FreightZ}, {tun}";
        }

        // A kit tile with its bounds centred on (x, z), its top at y, turned so its rails run along x; colliders stripped.
        static bool Lay(GameObject pf, Transform parent, float x, float z, float y)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent);
            PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            Strip(g);
            g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0, 90, 0));
            var rs = g.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) { Object.DestroyImmediate(g); return false; }
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            g.transform.position += new Vector3(x - b.center.x, y - b.max.y, z - b.center.z);
            return true;
        }
    }
}
