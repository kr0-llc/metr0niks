// SailOut Uplink north dressing (plan 2026-12-02-sailout-level-cohesion, task C-2): frontage for the north band (z 66..146), the slums'
// north detour (x -76..64, z 14..66) and the avenue's north street (x 100..234, z 40..66). Runs inside M5 before Slim() so it merges.
// One pass of the same idea everywhere: lay a 10 m lot grid (the grid SoCohesionCheck uses for empty lots), keep a lane 6 m clear
// either side of the walked route and of every ground traffic lane, and put a Neon City block on each free lot: low walls and
// shopfronts nearest the street, mid blocks behind them, towers at the back, so the skyline climbs away from the route.
// Every dressing piece loses its own colliders (a cell's one box collider stands in for it), so nothing stands on a walkable lane.
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SailOut.EditorTools
{
    public static class SoDressNorth
    {
        const string NC = "Assets/_DLNK/Neon City/[Prefabs]/City Builder/";
        const string Simple = NC + "1_Premade/Essential/Decorative/Modules/Simple/";
        const string Walls = NC + "1_Premade/Neon Buildings/Streets/Street Walls/ConcreteRust/";
        const string CityWalls = NC + "1_Premade/Neon Buildings/Streets/Street Walls/CityWalls/";
        public const float GridX = -71f, GridZ = -79f;   // lot centres: x = -71 + 10 i, z = -79 + 10 j (SoCohesionCheck's cell grid)

        // The route as SoRoute.WalkSpine walked it on 2026-12-02 (x, z), north of the slums to the corporate gate and a little beyond. The
        // blocks keep clear of it; the walk is rerun by Check Cohesion after every change, so this only has to be close.
        const float RouteClear = 5f, LaneClear = 2.2f, VaultClear = 6f;   // m from the walked line (the mech is 3.6 m wide) and from a traffic lane to a lot's edge

        public static readonly Vector2[] Route = new[]
        {
            (-5f,-29f),(-13f,-29f),(-17f,-25f),(-23f,-23f),(-29f,-19f),(-32f,-12f),(-36f,-8f),(-36f,-2f),(-38f,3f),(-39f,11f),(-40f,18f),(-40f,26f),(-40f,34f),(-40f,42f),(-44f,48f),(-49f,51f),(-52f,57f),(-45f,59f),(-41f,63f),(-33f,63f),(-25f,63f),(-17f,63f),(-9f,63f),(-1f,63f),(3f,67f),(11f,67f),(19f,67f),(21f,65f),(23f,59f),(27f,55f),(31f,51f),(37f,49f),(41f,45f),(43f,39f),(47f,35f),(51f,31f),(55f,27f),(59f,23f),(63f,19f),(67f,15f),(71f,11f),(75f,7f),(81f,7f),(89f,7f),(97f,7f),(105f,8f),(112f,9f),(114f,17f),(116f,23f),(119f,28f),(122f,34f),(125f,37f),(133f,37f),(141f,37f),(148f,34f),(153f,30f),(155f,22f),(156f,15f),(160f,21f),(160f,29f),(160f,37f),(160f,43f),(160f,51f),(160f,59f),(163f,66f),(169f,68f),(177f,68f),(185f,67f),(189f,65f),(197f,65f),(204f,65f),(212f,65f),(218f,63f),(222f,59f),(226f,55f),(228f,51f),(236f,51f),(244f,51f),
        }.Select(t => new Vector2(t.Item1, t.Item2)).ToArray();

        // the street the overpass ramp lands on, westward to the avenue's NW corner: a street, not a field
        public static readonly Vector2[] RampStreet = { new Vector2(165, 68), new Vector2(150, 68), new Vector2(135, 68), new Vector2(120, 68), new Vector2(105, 68) };

        // 1 cell blocks, shortest first (heights in m at scale 1; BuildingDeco* are 10 m footprints): front row picks from the first part.
        static readonly string[] Low = { "BuildingDeco002", "BuildingDeco004b", "BuildingDeco003d", "BuildingDeco002b", "BuildingDeco004b2 Variant", "BuildingDeco003e" };
        static readonly string[] Mid = { "BuildingDeco003b", "BuildingDeco003f", "BuildingDeco003g", "BuildingDeco01", "BuildingDeco003d", "BuildingDeco003c", "BuildingDeco003g_2 Variant" };
        static readonly string[] Tall = { "BuildingDeco003c_2 Variant", "BuildingDeco01b", "BuildingDeco01b_2 Variant", "BuildingDeco003b_2 Variant", "BuildingDeco003g_2 Variant", "BuildingDeco01" };
        static readonly string[] Big = { "BuildingDeco00", "BuildingDeco00b", "BuildingDeco00_2 Variant", "BuildingDeco003c_2 Variant" };   // 2 x 2 cells
        static readonly string[] Front = { "StreetWallsPremade00", "StreetWallsPremade01", "StreetWallsPremade02", "StreetWallsPremade00", "StreetWallsPremade01" };

        public static string Stats = "";
        static System.Random vary = new System.Random(77);   // D-2 variety (heights, setbacks): its own stream, so the lot layout the cohesion check knows does not move

        public static void Run(Transform root)
        {
            Stats = ""; vary = new System.Random(77);
            var old = root.Find("North dress"); if (old) Object.DestroyImmediate(old.gameObject);
            var holder = new GameObject("North dress").transform; holder.SetParent(root);
            Physics.SyncTransforms();
            var ps = root.gameObject.scene.GetPhysicsScene();
            var roads = LaneLines(root);
            var rnd = new System.Random(2028);
            var taken = new HashSet<(int, int)>();
            int n = 0;
            // slums' north detour, the north band, and the avenue's north street (the viaduct's south side)
            n += FillZone(holder, ps, roads, taken, rnd, new Rect(-76, 14, 140, 52), 1f);
            n += FillZone(holder, ps, roads, taken, rnd, new Rect(-26, -14, 50, 28), 1f);   // the slums' inner lots between the roof relay and the detour
            n += FillZone(holder, ps, roads, taken, rnd, new Rect(-76, 66, 310, 80), 1f);
            n += FillZone(holder, ps, roads, taken, rnd, new Rect(100, 40, 134, 26), 1f);
            // where the lot grid left the route without a tall face on a side, one small block on the nearest free lot (the frontage test's own rays)
            var line = Route.Where(v => true).ToList();
            int e = EnsureFrontage(holder, ps, roads, Route, v => (v.x < 70f && v.y > 0f) || (v.x >= 70f && v.x < 244f && v.y > 40f), rnd);
            e += EnsureFrontage(holder, ps, roads, RampStreet, v => true, rnd);
            Stats += $"frontage fill: {e} extra blocks\n";
            n += e;
            Debug.Log($"[SailOut] SoDressNorth: {n} blocks");
        }

        /// <summary>All road centre lines the blocks must stay off: the walked route plus every ground traffic lane in the scene.</summary>
        public static List<(Vector2 a, Vector2 b, float clr)> LaneLines(Transform root)
        {
            var r = new List<(Vector2, Vector2, float)>();
            for (int i = 1; i < Route.Length; i++) r.Add((Route[i - 1], Route[i], RouteClear));
            for (int i = 1; i < RampStreet.Length; i++) r.Add((RampStreet[i - 1], RampStreet[i], RouteClear));
            foreach (var t in root.GetComponentsInChildren<SoTraffic>(true))
                foreach (var ln in t.Lanes)
                {
                    if (ln.Air) continue;
                    if (ln.Loop != null && ln.Loop.Length > 1) { for (int k = 0; k < ln.Loop.Length; k++) { var p = ln.Loop[k]; var q = ln.Loop[(k + 1) % ln.Loop.Length]; r.Add((new Vector2(p.x, p.z), new Vector2(q.x, q.z), LaneClear)); } }
                    else r.Add((new Vector2(ln.From.x, ln.From.z), new Vector2(ln.To.x, ln.To.z), LaneClear));
                }
            // a State vault's frontage (door, spray and pod landing 6 to 8 m out) stays open: no lot may stand within 6 m of the 10 m in front of a door
            foreach (var v in SoRebuild.VaultSpots()) { var d = v.door + v.forward * 10f; r.Add((new Vector2(v.door.x, v.door.z), new Vector2(d.x, d.z), VaultClear)); }
            return r;
        }

        static float SegDist(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a; float t = ab.sqrMagnitude < 1e-4f ? 0 : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - (a + ab * t)).magnitude;
        }

        /// <summary>Distance from the lot's rectangle (centre c, half size h) to the nearest road line (0 when a road crosses it).</summary>
        static float RectDist(Vector2 c, float h, List<(Vector2 a, Vector2 b, float clr)> roads)
        {
            float best = 1e9f;
            foreach (var (a, b, clr) in roads)
            {
                // sample the segment's closest approach to the square: the square's distance field is the max-norm distance minus h
                var ab = b - a; float len = ab.magnitude; int steps = Mathf.Max(1, Mathf.CeilToInt(len / 2f));
                for (int s = 0; s <= steps; s++)
                {
                    var p = a + ab * (s / (float)steps); var d = new Vector2(Mathf.Max(0, Mathf.Abs(p.x - c.x) - h), Mathf.Max(0, Mathf.Abs(p.y - c.y) - h));
                    float m = d.magnitude - clr; if (m < best) best = m;
                }
            }
            return best;
        }

        /// <summary>Distance from lot centre to the nearest road centre line (for the front, mid and back rows).</summary>
        static float RoadDist(Vector2 c, List<(Vector2 a, Vector2 b, float clr)> roads)
        {
            float best = 1e9f; foreach (var (a, b, _) in roads) best = Mathf.Min(best, SegDist(c, a, b)); return best;
        }

        // A lot is free when a ray from 200 m meets bare ground at each corner and the middle: nothing built there, nothing hanging over it.
        static bool FreeLot(PhysicsScene ps, float cx, float cz, float h, out float gy, bool allowUnder = false)
        {
            gy = 0; float sum = 0; int k = 0;
            foreach (var o in new[] { Vector2.zero, new Vector2(h, h), new Vector2(-h, h), new Vector2(h, -h), new Vector2(-h, -h) })
            {
                // small floating bits (a window pane, a cable box: bounds under 6 m across) do not make a lot occupied; look through them
                var from = new Vector3(cx + o.x, 200f, cz + o.y); RaycastHit hit = default; bool got = false;
                for (int tries = 0; tries < 4; tries++)
                {
                    if (!ps.Raycast(from, Vector3.down, out hit, 400f, ~0, QueryTriggerInteraction.Ignore)) return false;
                    if (hit.point.y > 1.2f && (hit.collider.bounds.size.magnitude < 6f || (allowUnder && hit.collider.bounds.min.y > 8f))) { from = new Vector3(from.x, hit.point.y - 0.05f, from.z); continue; }
                    got = true; break;
                }
                if (!got || hit.point.y > 1.2f || hit.normal.y < 0.8f) return false;
                sum += hit.point.y; k++;
            }
            gy = sum / k;
            // anything bigger standing on the lot, up to 9 m (a window pane hanging higher is swallowed by the block)
            var buf = new Collider[8]; int n = ps.OverlapBox(new Vector3(cx, gy + 5f, cz), new Vector3(h, 4f, h), buf, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (buf[i].bounds.size.magnitude >= 6f && buf[i].bounds.min.y < gy + 9f) return false;
            return true;
        }

        /// <summary>Fills the free lots of `zone` (world rect, snapped to the 10 m lot grid) with blocks; returns how many were placed.</summary>
        public static int FillZone(Transform holder, PhysicsScene ps, List<(Vector2 a, Vector2 b, float clr)> roads, HashSet<(int, int)> taken, System.Random rnd, Rect zone, float density, float clear = 0f, bool slumStyle = false)
        {
            int i0 = Mathf.CeilToInt((zone.xMin + 5f - GridX) / 10f), i1 = Mathf.FloorToInt((zone.xMax - GridX - 5f) / 10f);
            int j0 = Mathf.CeilToInt((zone.yMin + 5f - GridZ) / 10f), j1 = Mathf.FloorToInt((zone.yMax - GridZ - 5f) / 10f);
            int placed = 0, fRoad = 0, fFree = 0, fPrefab = 0, tried = 0;
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    if (taken.Contains((i, j))) continue;
                    float cx = GridX + 10f * i, cz = GridZ + 10f * j; var c = new Vector2(cx, cz);
                    tried++;
                    if (RectDist(c, 5f, roads) < 0f) { fRoad++; continue; }
                    if ((float)rnd.NextDouble() > density) continue;
                    float rd = RoadDist(c, roads);
                    // far back lots (more than 40 m off, north of z 96) take a 2 x 2 tower
                    if (rd > 40f && cz > 96f && taken.Contains((i + 1, j)) == false && taken.Contains((i, j + 1)) == false && taken.Contains((i + 1, j + 1)) == false
                        && i + 1 <= i1 && j + 1 <= j1 && rnd.NextDouble() < 0.55)
                    {
                        float bx = cx + 5f, bz = cz + 5f;
                        if (RectDist(new Vector2(bx, bz), 10f, roads) >= 0f && FreeLot(ps, bx, bz, 9f, out var by2))
                        {
                            if (Block(holder, Simple + Big[rnd.Next(Big.Length)] + ".prefab", bx, bz, by2, 19f, rnd, false) != null)
                            { taken.Add((i, j)); taken.Add((i + 1, j)); taken.Add((i, j + 1)); taken.Add((i + 1, j + 1)); placed++; continue; }
                        }
                    }
                    if (!FreeLot(ps, cx, cz, 4.8f, out var gy)) { fFree++; continue; }
                    string path; bool wall = false;
                    if (rd < 19f) { if (rnd.NextDouble() < (slumStyle || cx < 64f ? 0.45 : 0.18)) { path = (cx < 64f ? Walls + "StreetWallsPremade0" + new[] { 0, 1, 2, 3, 9 }[rnd.Next(5)] : CityWalls + "CityWallsPremade00") + ".prefab"; wall = true; } else path = Simple + Low[rnd.Next(Low.Length)] + ".prefab"; }
                    else if (rd < 36f) path = Simple + Mid[rnd.Next(Mid.Length)] + ".prefab";
                    else path = Simple + Tall[rnd.Next(Tall.Length)] + ".prefab";
                    if (wall && path.Contains("CityWalls")) { path = Simple + Low[rnd.Next(Low.Length)] + ".prefab"; wall = false; }
                    if (Block(holder, path, cx, cz, gy, 9.6f, rnd, wall) != null) { taken.Add((i, j)); placed++; } else fPrefab++;
                }
            Stats += $"{zone}: {tried} lots, {placed} placed, {fRoad} on a road, {fFree} not free, {fPrefab} prefab missing\n";
            Debug.Log($"[SailOut] SoDressNorth zone {zone}: {tried} lots, {placed} placed, {fRoad} on a road, {fFree} not free, {fPrefab} prefab missing");
            return placed;
        }

        // One block on a lot: footprint squeezed to `foot` m, height varied 0.8 to 1.3, turned a quarter at random, one box collider
        // (a child under the holder, in world space) standing for its pieces. Returns null when the prefab is missing.
        static GameObject Block(Transform holder, string path, float x, float z, float y, float foot, System.Random rnd, bool wall)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (!pf) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, holder);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (var cd in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(cd);
            foreach (var m in go.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(m);
            foreach (var l in go.GetComponentsInChildren<LODGroup>(true)) Object.DestroyImmediate(l);
            foreach (var l in go.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l);   // the light pass is its own task (C-9); no new lights here
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0, 90 * rnd.Next(4), 0));
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) { Object.DestroyImmediate(go); return null; }
            var b0 = rs[0].bounds; foreach (var r in rs) b0.Encapsulate(r.bounds);
            float f = Mathf.Min(1f, foot / Mathf.Max(b0.size.x, b0.size.z));
            float hs = wall ? 1f : 0.8f + (float)rnd.NextDouble() * 0.5f;
            if (!wall) hs *= 1f + (float)vary.NextDouble() * 0.8f;   // D-2: 0.8 to 2.1 of the old height, so a street is not a row of one height
            go.transform.localScale = new Vector3(f, f * hs, f);
            rs = go.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            go.transform.position = new Vector3(x - b.center.x, y - b.min.y, z - b.center.z);
            rs = go.GetComponentsInChildren<Renderer>(); b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            // D-2: a setback on top of two blocks in five, a smaller block of another kind (no collider of its own: the box below takes it in)
            if (!wall && vary.NextDouble() < 0.4)
            {
                string[] up = { "BuildingDeco002b", "BuildingDeco003d", "BuildingDeco004b", "BuildingDeco003e" };
                var pf2 = AssetDatabase.LoadAssetAtPath<GameObject>(Simple + up[vary.Next(up.Length)] + ".prefab");
                if (pf2)
                {
                    var top = (GameObject)PrefabUtility.InstantiatePrefab(pf2, holder);
                    PrefabUtility.UnpackPrefabInstance(top, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    foreach (var cd in top.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(cd);
                    foreach (var m in top.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(m);
                    foreach (var l in top.GetComponentsInChildren<LODGroup>(true)) Object.DestroyImmediate(l);
                    foreach (var l in top.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l);
                    top.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0, 90 * vary.Next(4), 0));
                    var tr = top.GetComponentsInChildren<Renderer>();
                    if (tr.Length > 0)
                    {
                        var tb = tr[0].bounds; foreach (var r in tr) tb.Encapsulate(r.bounds);
                        float tf = foot * (0.5f + (float)vary.NextDouble() * 0.2f) / Mathf.Max(tb.size.x, tb.size.z);
                        top.transform.localScale = new Vector3(tf, tf * (0.8f + (float)vary.NextDouble() * 0.8f), tf);
                        tr = top.GetComponentsInChildren<Renderer>(); tb = tr[0].bounds; foreach (var r in tr) tb.Encapsulate(r.bounds);
                        top.transform.position = new Vector3(b.center.x - tb.center.x, b.max.y - tb.min.y, b.center.z - tb.center.z);
                        foreach (var t in top.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
                        tr = top.GetComponentsInChildren<Renderer>(); tb = tr[0].bounds; foreach (var r in tr) tb.Encapsulate(r.bounds);
                        b.Encapsulate(tb);
                    }
                    else Object.DestroyImmediate(top);
                }
            }
            var col = new GameObject("Block collider"); col.transform.SetParent(holder); col.transform.position = b.center; col.isStatic = true;
            col.AddComponent<BoxCollider>().size = b.size;
            return go;
        }


        /// <summary>
        /// Walks `line` every 5 m and, where a perpendicular ray at 3.5 m up (the cohesion check's frontage test) meets nothing taller than 6 m
        /// within 35 m on a side, puts one small block on the nearest free lot on that side, 8 to 26 m off the line, never on a road or
        /// another block. Under an elevated street (the viaduct) the block is a 9 m wall instead of a tower, so it clears the deck.
        /// </summary>
        public static int EnsureFrontage(Transform holder, PhysicsScene ps, List<(Vector2 a, Vector2 b, float clr)> roads, IList<Vector2> line, System.Func<Vector2, bool> inZone, System.Random rnd)
        {
            int placed = 0; var low = new[] { "BuildingDeco004b", "BuildingDeco003d", "BuildingDeco004b2 Variant", "BuildingDeco003f" };
            for (int i = 1; i < line.Count; i++)
            {
                var d = line[i] - line[i - 1]; float len = d.magnitude; if (len < 0.1f) continue; d /= len;
                var nrm = new Vector2(-d.y, d.x);
                for (float t = 0; t < len; t += 2.5f)
                {
                    var p2 = line[i - 1] + d * t; if (!inZone(p2)) continue;
                    if (!ps.Raycast(new Vector3(p2.x, 60f, p2.y), Vector3.down, out var gh, 120f, ~0, QueryTriggerInteraction.Ignore) || gh.point.y > 4f) continue;
                    var p = gh.point;
                    foreach (float side in new[] { 1f, -1f })
                    {
                        var dir = new Vector3(nrm.x, 0, nrm.y) * side;
                        if (ps.Raycast(p + Vector3.up * 3.5f, dir, out var h, 35f, ~0, QueryTriggerInteraction.Ignore) && h.collider.bounds.max.y > p.y + 6f) continue;
                        bool done = false;
                        // first a 7.5 m block (a tower), nearest first; then a slim 3.6 m one (a street-edge pillar-building) where there is no room for it
                        foreach (float foot in new[] { 7.5f, 3.6f })
                        {
                            for (float off = foot > 5f ? 8f : 6.5f; off <= 34f && !done; off += foot > 5f ? 1.5f : 1f)
                            {
                                var q = p2 + nrm * side * off;
                                if (RectDist(q, foot / 2f + 0.3f, roads) < 0f) continue;
                                if (!FreeLot(ps, q.x, q.y, foot / 2f, out var gy, true)) continue;
                                bool under = ps.Raycast(new Vector3(q.x, 200f, q.y), Vector3.down, out var uh, 400f, ~0, QueryTriggerInteraction.Ignore) && uh.point.y > 8f;
                                if (under && foot < 5f) continue;
                                string path = under ? Walls + "StreetWallsPremade0" + rnd.Next(3) + ".prefab" : Simple + low[rnd.Next(low.Length)] + ".prefab";
                                var go = Block(holder, path, q.x, q.y, gy, under ? 9f : foot, rnd, under);
                                if (go != null) { Physics.SyncTransforms(); placed++; done = true; }
                            }
                            if (done) break;
                        }
                        if (!done) Stats += $"  no room: ({p2.x:0},{p2.y:0}) side {side:0}\n";
                    }
                }
            }
            return placed;
        }

        /// <summary>Debug: why a lot of half size h at q is refused.</summary>
        public static string WhyNot(Transform root, Vector2 q, float h)
        {
            Physics.SyncTransforms(); var ps = root.gameObject.scene.GetPhysicsScene(); var roads = LaneLines(root); var sb = new System.Text.StringBuilder();
            sb.Append($"({q.x:0},{q.y:0}) road margin {RectDist(q, h + 0.3f, roads):0.0}; ");
            foreach (var o in new[] { Vector2.zero, new Vector2(h, h), new Vector2(-h, -h) })
                if (ps.Raycast(new Vector3(q.x + o.x, 200f, q.y + o.y), Vector3.down, out var hit, 400f, ~0, QueryTriggerInteraction.Ignore)) sb.Append($"ray {hit.point.y:0.0}/{hit.normal.y:0.00}/{hit.collider.name}/{hit.collider.bounds.size.magnitude:0}; "); else sb.Append("ray MISS; ");
            sb.Append(FreeLot(ps, q.x, q.y, h, out _, true) ? "FREE" : "not free");
            return sb.ToString();
        }

        /// <summary>Debug map of the lot grid over `zone`: '#' on a road, 'x' not free, 'o' free, row per z (north up).</summary>
        public static string LotMap(Transform root, Rect zone)
        {
            var od = root.Find("North dress"); if (od) Object.DestroyImmediate(od.gameObject); Physics.SyncTransforms(); var ps = root.gameObject.scene.GetPhysicsScene(); var roads = LaneLines(root); var sb = new System.Text.StringBuilder();
            int i0 = Mathf.CeilToInt((zone.xMin + 5f - GridX) / 10f), i1 = Mathf.FloorToInt((zone.xMax - GridX - 5f) / 10f);
            int j0 = Mathf.CeilToInt((zone.yMin + 5f - GridZ) / 10f), j1 = Mathf.FloorToInt((zone.yMax - GridZ - 5f) / 10f);
            for (int j = j1; j >= j0; j--) { sb.Append((GridZ + 10 * j).ToString("000") + " "); for (int i = i0; i <= i1; i++) { float cx = GridX + 10 * i, cz = GridZ + 10 * j; sb.Append(RectDist(new Vector2(cx, cz), 5f, roads) < 0f ? '#' : FreeLot(ps, cx, cz, 4.8f, out _) ? 'o' : 'x'); } sb.AppendLine(); }
            return sb.ToString();
        }

        [MenuItem("Metr0niks/SailOut/Dress North (C-2)")]
        static void RunMenu()
        {
            var sc = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(SoRebuild.M1Path, UnityEditor.SceneManagement.OpenSceneMode.Single);
            Run(sc.GetRootGameObjects().First(g => g.name == "Undercity (rebuild)").transform);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(sc);
        }
    }
}
