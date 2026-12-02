// SailOut: the cohesion check of the Uplink map (plan 2026-12-02 task C-1). Opens the rebuilt level (additively, when it is not the open
// scene), walks the spine (SoRoute.WalkSpine) and asserts, along the walked line: (a) frontage, (b) light coverage, (c) traffic lane ends,
// (d) overhead clearance, and lists (e) empty lots. Log: /tmp/claude-1000/cohesion-check.log. Menu: Metr0niks/SailOut/Check Cohesion.
// Not in Play. Slow (the spine walk): run it under the shared Editor lock.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SailOut.EditorTools
{
    public static class SoCohesionCheck
    {
        public const string LogPath = "/tmp/claude-1000/cohesion-check.log";
        public static readonly Rect MapRect = new Rect(-76, -84, 640, 224);   // district extents (plan section 3): x -76..564, z -84..140
        const float Eye = 3.5f, Reach = 35f, TallOver = 6f, SampleStep = 10f;

        [MenuItem("Metr0niks/SailOut/Check Cohesion")]
        public static void Menu() { var s = Run(); Debug.Log("[SailOut] cohesion check:\n" + s); }

        // Open set pieces, excepted from the frontage rule: the overpass deck (above the street), the plaza, the forecourt and the deck.
        static bool Open(Vector3 p) => p.y > 4f || p.x >= 410f;

        public static string Run()
        {
            if (EditorApplication.isPlaying) return "Check Cohesion: not in Play.";
            Scene sc = default; bool opened = false;
            for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).path == SoRebuild.M1Path) sc = SceneManager.GetSceneAt(i);
            if (!sc.IsValid()) { sc = EditorSceneManager.OpenScene(SoRebuild.M1Path, OpenSceneMode.Additive); opened = true; }
            var sb = new StringBuilder($"COHESION CHECK {System.DateTime.Now:yyyy-MM-dd HH:mm}  level {SoRebuild.M1Path}\n");
            int fails = 0;
            try
            {
                Physics.SyncTransforms();
                var spine = new List<Vector3>();
                string walk = SoRoute.WalkSpine(null, spine);
                sb.AppendLine(walk.TrimEnd());
                if (walk.Contains("FAILED") || spine.Count < 2) { sb.AppendLine("FAIL spine: the walk did not reach every beat; the rest runs on what was walked"); fails++; }
                var poses = Resample(spine, SampleStep);
                var roads = new List<(Vector3 a, Vector3 b)>();
                for (int i = 1; i < spine.Count; i++) roads.Add((spine[i - 1], spine[i]));
                var lanes = new List<SoTraffic.Lane>();
                foreach (var root in sc.GetRootGameObjects()) lanes.AddRange(root.GetComponentsInChildren<SoTraffic>(true).SelectMany(t => t.Lanes));
                foreach (var ln in lanes) if (!ln.Air && (ln.Loop == null || ln.Loop.Length == 0)) roads.Add((ln.From, ln.To));
                sb.AppendLine($"spine poses {poses.Count} every {SampleStep:0} m, {lanes.Count} traffic lanes");
                fails += Frontage(sb, poses, sc);
                fails += Light(sb, spine, sc);
                fails += LaneEnds(sb, lanes, sc);
                fails += Overhead(sb, spine);
                fails += Lots(sb, roads);
            }
            finally { if (opened) EditorSceneManager.CloseScene(sc, true); }
            sb.AppendLine(fails == 0 ? "COHESION PASS" : $"COHESION FAIL ({fails} failing rules)");
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath)); File.WriteAllText(LogPath, sb.ToString());
            return sb.ToString();
        }

        static List<(Vector3 p, Vector3 fwd)> Resample(List<Vector3> path, float step)
        {
            var r = new List<(Vector3, Vector3)>(); float cum = 0, next = 0;
            for (int i = 1; i < path.Count; i++)
            {
                var d = path[i] - path[i - 1]; float len = d.magnitude; if (len < 0.01f) continue; d /= len;
                while (next <= cum + len) { r.Add((path[i - 1] + d * (next - cum), new Vector3(d.x, 0, d.z).normalized)); next += step; }
                cum += len;
            }
            return r;
        }

        // (a) perpendicular rays at 3.5 m above the floor: a collider whose top is over 6 m above the floor within 35 m
        static int Frontage(StringBuilder sb, List<(Vector3 p, Vector3 fwd)> poses, Scene sc)
        {
            int n = 0, one = 0, both = 0, none = 0; var bad = new List<string>();
            foreach (var (p, fwd) in poses)
            {
                if (Open(p)) continue; n++;
                bool Side(Vector3 dir) => Physics.Raycast(p + Vector3.up * Eye, dir, out var h, Reach, ~0, QueryTriggerInteraction.Ignore) && h.collider.bounds.max.y > p.y + TallOver;
                bool l = Side(Vector3.Cross(Vector3.up, fwd)), r = Side(-Vector3.Cross(Vector3.up, fwd));
                if (l && r) both++; else if (l || r) one++; else { none++; bad.Add($"({p.x:0},{p.z:0})"); }
            }
            float pct = n == 0 ? 0 : 100f * both / n; bool ok = none == 0 && pct >= 70f;
            sb.AppendLine($"{(ok ? "PASS" : "FAIL")} (a) frontage: {n} street poses (open set pieces excepted): both sides {both} ({pct:0}%), one side {one}, NO frontage {none}");
            if (bad.Count > 0) sb.AppendLine("    no frontage at: " + string.Join(" ", bad));
            return ok ? 0 : 1;
        }

        // (b) every spine pose is inside some placed light's range; the longest unlit stretch is under 25 m
        static int Light(StringBuilder sb, List<Vector3> spine, Scene sc)
        {
            var lights = new List<Light>();
            foreach (var root in sc.GetRootGameObjects()) lights.AddRange(root.GetComponentsInChildren<Light>(false).Where(l => l.enabled && l.type != LightType.Directional && l.range > 0 && l.intensity > 0));
            bool Lit(Vector3 p) { var q = p + Vector3.up * 1.5f; foreach (var l in lights) if ((l.transform.position - q).sqrMagnitude <= l.range * l.range) return true; return false; }
            float gap = 0, worst = 0; Vector3 worstAt = default, gapStart = default; int dark = 0, total = 0;
            foreach (var (p, _) in Resample(spine, 5f))
            {
                total++;
                if (Lit(p)) { gap = 0; continue; }
                dark++; if (gap == 0) gapStart = p; gap += 5f; if (gap > worst) { worst = gap; worstAt = gapStart; }
            }
            bool ok = dark == 0 || worst < 25f;
            sb.AppendLine($"{(ok ? "PASS" : "FAIL")} (b) light: {lights.Count} placed lights; {dark} of {total} spine poses (every 5 m) outside every light's range; longest unlit stretch {worst:0} m from ({worstAt.x:0},{worstAt.z:0})");
            return ok ? 0 : 1;
        }

        static float SegDist(Vector3 p, Vector3 a, Vector3 b)
        {
            var ab = new Vector2(b.x - a.x, b.z - a.z); var ap = new Vector2(p.x - a.x, p.z - a.z);
            float t = ab.sqrMagnitude < 1e-4f ? 0 : Mathf.Clamp01(Vector2.Dot(ap, ab) / ab.sqrMagnitude);
            return (ap - ab * t).magnitude;
        }

        // (c) each ground lane end is within 6 m of another lane (a segment or a loop), a portal marker (a gate or garage prop) or the map edge
        static int LaneEnds(StringBuilder sb, List<SoTraffic.Lane> lanes, Scene sc)
        {
            var portals = new List<Vector3>();
            foreach (var root in sc.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("GateLarge") || t.name.Contains("Portal") || t.name.Contains("Garage")) portals.Add(t.position);
            float EdgeDist(Vector3 p) => Mathf.Min(p.x - MapRect.xMin, MapRect.xMax - p.x, p.z - MapRect.yMin, MapRect.yMax - p.z);
            int bad = 0, ends = 0; var list = new List<string>(); int airIn = 0;
            for (int i = 0; i < lanes.Count; i++)
            {
                var ln = lanes[i];
                if (ln.Air) { if (MapRect.Contains(new Vector2(ln.From.x, ln.From.z)) || MapRect.Contains(new Vector2(ln.To.x, ln.To.z))) airIn++; continue; }
                if (ln.Loop != null && ln.Loop.Length > 0) continue;
                foreach (var e in new[] { ln.From, ln.To })
                {
                    ends++; bool ok = EdgeDist(e) <= 6f || portals.Any(q => Vector2.Distance(new Vector2(q.x, q.z), new Vector2(e.x, e.z)) <= 6f);
                    for (int j = 0; j < lanes.Count && !ok; j++)
                    {
                        if (j == i || lanes[j].Air) continue;
                        var o = lanes[j];
                        if (o.Loop != null && o.Loop.Length > 1) { for (int k = 0; k < o.Loop.Length && !ok; k++) ok = SegDist(e, o.Loop[k], o.Loop[(k + 1) % o.Loop.Length]) <= 6f; }
                        else ok = SegDist(e, o.From, o.To) <= 6f;
                    }
                    if (!ok) { bad++; list.Add($"({e.x:0},{e.z:0})"); }
                }
            }
            sb.AppendLine($"{(bad == 0 ? "PASS" : "FAIL")} (c) lane ends: {ends} ground lane ends, {bad} not within 6 m of another lane, a loop, a portal ({portals.Count} markers) or the map edge; {airIn} air lane end(s) still inside the map rect (should be beyond the far ring)");
            if (list.Count > 0) sb.AppendLine("    dead ends: " + string.Join(" ", list));
            return bad == 0 ? 0 : 1;
        }

        // (d) nothing in 3.0 to 4.7 m over the spine (a 3 m wide box along the walked line, every 2.5 m)
        static int Overhead(StringBuilder sb, List<Vector3> spine)
        {
            var hits = new Dictionary<string, Vector3>();
            foreach (var (p, _) in Resample(spine, 2.5f))
                foreach (var c in Physics.OverlapBox(p + Vector3.up * 3.85f, new Vector3(1.5f, 0.85f, 1.5f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                    if (!hits.ContainsKey(c.name + c.transform.position)) hits[c.name + c.transform.position] = p;
            sb.AppendLine($"{(hits.Count == 0 ? "PASS" : "FAIL")} (d) overhead: {hits.Count} collider(s) in the 3.0 to 4.7 m band over the spine");
            foreach (var kv in hits.Take(25)) sb.AppendLine($"    {kv.Key} over ({kv.Value.x:0},{kv.Value.y:0.0},{kv.Value.z:0})");
            return hits.Count == 0 ? 0 : 1;
        }

        // (e) empty lots: 10 m cells more than 12 m from any road (spine, lane lines) where a ray from 200 m down meets only ground
        static int Lots(StringBuilder sb, List<(Vector3 a, Vector3 b)> roads)
        {
            int nx = Mathf.CeilToInt(MapRect.width / 10f), nz = Mathf.CeilToInt(MapRect.height / 10f);
            var empty = new bool[nx, nz];
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    var c = new Vector3(MapRect.xMin + i * 10 + 5, 0, MapRect.yMin + j * 10 + 5);
                    if (roads.Any(r => SegDist(c, r.a, r.b) <= 12f)) continue;
                    if (Physics.Raycast(new Vector3(c.x, 200, c.z), Vector3.down, out var h, 400f, ~0, QueryTriggerInteraction.Ignore) && h.point.y > 1f) continue;   // something stands there
                    empty[i, j] = true;
                }
            var seen = new bool[nx, nz]; var lots = new List<(Rect r, int cells)>();
            for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++)
            {
                if (!empty[i, j] || seen[i, j]) continue;
                var q = new Queue<(int, int)>(); q.Enqueue((i, j)); seen[i, j] = true; int x0 = i, x1 = i, z0 = j, z1 = j, cnt = 0;
                while (q.Count > 0)
                {
                    var (a, b) = q.Dequeue(); cnt++; x0 = Mathf.Min(x0, a); x1 = Mathf.Max(x1, a); z0 = Mathf.Min(z0, b); z1 = Mathf.Max(z1, b);
                    foreach (var (da, db) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    { int na = a + da, nb = b + db; if (na >= 0 && nb >= 0 && na < nx && nb < nz && empty[na, nb] && !seen[na, nb]) { seen[na, nb] = true; q.Enqueue((na, nb)); } }
                }
                lots.Add((new Rect(MapRect.xMin + x0 * 10, MapRect.yMin + z0 * 10, (x1 - x0 + 1) * 10, (z1 - z0 + 1) * 10), cnt));
            }
            int total = lots.Sum(l => l.cells);
            sb.AppendLine($"{(lots.Count == 0 ? "PASS" : "FAIL")} (e) empty lots: {lots.Count} lot(s), {total} cells of 10 m ({total * 100} m2) bare ground, more than 12 m from a road (todo for the dressing agents, biggest first)");
            foreach (var l in lots.OrderByDescending(l => l.cells).Take(40)) sb.AppendLine($"    lot x {l.r.xMin:0}..{l.r.xMax:0}  z {l.r.yMin:0}..{l.r.yMax:0}  ({l.cells} cells)");
            return lots.Count == 0 ? 0 : 1;
        }
    }
}
