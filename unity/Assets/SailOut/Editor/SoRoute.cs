// SailOut: route proof tools (plan 2026-12-01 step 1, tasks M-1 and M-2): candidate roofs and decks, and an A* walk with Bell-E's
// real CharacterController (scripted Move steps, as TrimStuckLanes does) over the open level scene.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SailOut.EditorTools
{
    public static class SoRoute
    {
        // Flat open-sky surfaces between y lo and hi in a rect (2 m grid), each with the nearest street cell (y < 1) and its distance.
        public static string Roofs(float xmin, float zmin, float xmax, float zmax, float lo, float hi)
        {
            var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); var ps = sc.GetPhysicsScene(); Physics.SyncTransforms();
            var sb = new System.Text.StringBuilder();
            var spots = new List<(Vector3 p, float street, Vector3 sp)>();
            float H(float x, float z) => ps.Raycast(new Vector3(x, 80, z), Vector3.down, out var h, 120, ~0, QueryTriggerInteraction.Ignore) ? h.point.y : -99f;
            for (float x = xmin; x < xmax; x += 3) for (float z = zmin; z < zmax; z += 3)
            {
                float y = H(x, z); if (y < lo || y > hi) continue;
                bool flat = true; for (int a = -1; a <= 1 && flat; a++) for (int b = -1; b <= 1 && flat; b++) if (Mathf.Abs(H(x + a * 2.5f, z + b * 2.5f) - y) > 0.25f) flat = false;
                if (!flat) continue;
                // street cell: nearest open street (y<1, nothing within 5 m overhead) within 14 m
                float best = 99; Vector3 bp = default;
                for (float r = 2; r <= 14 && best > 90; r += 2) for (int k = 0; k < 24; k++)
                { float ang = k * Mathf.PI / 12; var q = new Vector3(x + Mathf.Cos(ang) * r, 0, z + Mathf.Sin(ang) * r); float sy = H(q.x, q.z); if (sy > -1.5f && sy < 1f && !ps.Raycast(new Vector3(q.x, sy + 0.3f, q.z), Vector3.up, 6f, ~0, QueryTriggerInteraction.Ignore)) { best = r; bp = new Vector3(q.x, sy, q.z); break; } }
                spots.Add((new Vector3(x, y, z), best, bp));
            }
            foreach (var s in spots.OrderBy(s => s.street).ThenBy(s => s.p.y).Take(60)) sb.AppendLine($"roof {s.p.x:0},{s.p.y:0.0},{s.p.z:0}  street {s.street:0} m at {s.sp.x:0},{s.sp.y:0.0},{s.sp.z:0}");
            return sb.ToString();
        }


        static CharacterController Ctl(out GameObject go)
        {
            go = new GameObject("walk"); go.transform.localScale = Vector3.one * 0.4348f;
            var cc = go.AddComponent<CharacterController>(); cc.height = 8.6f; cc.radius = 1.8f; cc.center = new Vector3(0, 4.4f, 0); cc.stepOffset = 1.2f; cc.slopeLimit = 50f; cc.skinWidth = 0.1f;
            Physics.SyncTransforms(); return cc;
        }

        // Every spot the controller reaches from `from` inside rect (2 m moves, 8 directions, drops over 1.2 m refused). Text: counts per
        // height band and, per band over 2.5 m, a few sample positions.
        public static List<Vector3> LastFlood = new List<Vector3>();   // the nodes of the last Flood
        public static string Flood(Vector3 from, Rect rect, int max)
        {
            var cc = Ctl(out var go);
            var seen = new Dictionary<Vector3Int, Vector3>(); var q = new Queue<Vector3>();
            Vector3Int Key(Vector3 p) => new Vector3Int(Mathf.RoundToInt(p.x / 2f), Mathf.RoundToInt(p.y / 1.5f), Mathf.RoundToInt(p.z / 2f));
            seen[Key(from)] = from; q.Enqueue(from);
            var dirs = new List<Vector3>(); for (int i = 0; i < 8; i++) dirs.Add(Quaternion.Euler(0, i * 45, 0) * Vector3.forward);
            while (q.Count > 0 && seen.Count < max)
            {
                var n = q.Dequeue();
                foreach (var d in dirs)
                {
                    go.transform.position = n; Physics.SyncTransforms();
                    for (int s = 0; s < 8; s++) cc.Move(d * 0.25f + Vector3.down * 0.3f);
                    var p = go.transform.position;
                    if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(n.x, n.z)) < 1.75f || p.y < n.y - 1.2f || p.y > FloodMaxY || !rect.Contains(new Vector2(p.x, p.z))) continue;
                    var k = Key(p); if (seen.ContainsKey(k)) continue; seen[k] = p; q.Enqueue(p);
                }
            }
            Object.DestroyImmediate(go); LastFlood = seen.Values.ToList();
            var sb = new System.Text.StringBuilder($"flood {seen.Count} nodes (cap {max})\n");
            foreach (var g in seen.Values.GroupBy(v => Mathf.FloorToInt(v.y / 2f)).OrderBy(g => g.Key))
                sb.AppendLine($"y {g.Key * 2}..{g.Key * 2 + 2}: {g.Count()}  e.g. " + string.Join(" ", g.Where((v, i) => i % Mathf.Max(1, g.Count() / 6) == 0).Take(6).Select(v => $"({v.x:0},{v.y:0.0},{v.z:0})")));
            return sb.ToString();
        }


        // Jump proof: Bell-E's jump (15 m/s up, gravity 30, 1.5x on the way down) at run speed 8 m/s toward `dir`, with the jet burst
        // (17 m/s up) at the best of several moments. Tries start points along the approach; returns the first that lands above minY.
        public static string JumpTest(Vector3 from, Vector3 dir, float minY)
        {
            var cc = Ctl(out var go); dir.y = 0; dir.Normalize(); string best = "no landing above " + minY;
            for (float back = 0; back <= 8; back += 1)
                for (float jt = 0.0f; jt <= 1.0f; jt += 0.05f)
                {
                    go.transform.position = from - dir * back; Physics.SyncTransforms();
                    float vy = 15f, t = 0; bool jet = false; int stuck = 0; bool grounded = false;
                    for (int i = 0; i < 600; i++)
                    {
                        float dt = 1f / 60f; t += dt;
                        if (!jet && t >= jt) { vy = 17f; jet = true; }
                        vy -= 30f * (vy < 0 ? 1.5f : 1f) * dt;
                        var before = go.transform.position;
                        var fl = cc.Move((dir * 8f + Vector3.up * vy) * dt);
                        if ((cc.collisionFlags & CollisionFlags.Below) != 0 && vy < 0) { grounded = true; break; }
                        if (go.transform.position.y < from.y - 6f) break;
                    }
                    if (grounded && go.transform.position.y > minY) { var p = go.transform.position; Object.DestroyImmediate(go); return $"JUMP OK from {from - dir * back} jet at {jt:0.00} s lands ({p.x:0.0},{p.y:0.0},{p.z:0.0})"; }
                }
            Object.DestroyImmediate(go); return best;
        }

        public static float FloodMaxY = 99f;
        public static float Penalty = 0.6f;   // cost per metre above street level: the route follows streets unless a relay is up
        public static System.Func<Vector3, bool> Allow;   // optional: a step that ends where this says false is refused (SoRoute.WalkSpine keeps legs off the map's north void)
        sealed class Node { public Vector3 P; public Node Prev; public float G, F; }

        // A* from `from` to within `tol` m of `to` (horizontal), each step a 2 m controller move in one of 8 directions. Drops over
        // 1.2 m are refused (a walk back must be possible). Returns the path and the controller's distance.
        public static List<Vector3> Walk(Vector3 from, Vector3 to, float tol, int maxExpand, out int expanded)
        {
            var go = new GameObject("walk"); go.transform.localScale = Vector3.one * 0.4348f;
            var cc = go.AddComponent<CharacterController>(); cc.height = 8.6f; cc.radius = 1.8f; cc.center = new Vector3(0, 4.4f, 0); cc.stepOffset = 1.2f; cc.slopeLimit = 50f; cc.skinWidth = 0.1f;
            Physics.SyncTransforms();
            var open = new List<Node>(); var seen = new Dictionary<Vector3Int, float>();
            Vector3Int Key(Vector3 p) => new Vector3Int(Mathf.RoundToInt(p.x / 2f), Mathf.RoundToInt(p.y / 1.5f), Mathf.RoundToInt(p.z / 2f));
            float Hn(Vector3 p) => Vector2.Distance(new Vector2(p.x, p.z), new Vector2(to.x, to.z));
            var start = new Node { P = from, G = 0, F = Hn(from) }; open.Add(start); seen[Key(from)] = 0;
            expanded = 0; Node goal = null;
            var dirs = new List<Vector3>(); for (int i = 0; i < 8; i++) dirs.Add(Quaternion.Euler(0, i * 45, 0) * Vector3.forward);
            while (open.Count > 0 && expanded < maxExpand)
            {
                int bi = 0; for (int i = 1; i < open.Count; i++) if (open[i].F < open[bi].F) bi = i;
                var n = open[bi]; open[bi] = open[open.Count - 1]; open.RemoveAt(open.Count - 1);
                if (Hn(n.P) <= tol && Mathf.Abs(n.P.y - to.y) < 6f) { goal = n; break; }
                expanded++;
                foreach (var d in dirs)
                {
                    go.transform.position = n.P; Physics.SyncTransforms();
                    for (int s = 0; s < 8; s++) cc.Move(d * 0.25f + Vector3.down * 0.3f);
                    cc.Move(Vector3.down * 0.3f);
                    var p = go.transform.position;
                    float moved = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(n.P.x, n.P.z));
                    if (moved < 1.75f || p.y < n.P.y - 1.2f || !cc.isGrounded || (Allow != null && !Allow(p))) continue;   // a step must end on the floor (no floating off an edge)
                    var k = Key(p); float g = n.G + moved * (1f + Penalty * Mathf.Max(0f, p.y - 1.5f));
                    if (seen.TryGetValue(k, out var og) && og <= g) continue;
                    seen[k] = g; open.Add(new Node { P = p, Prev = n, G = g, F = g + Hn(p) * 1.5f });
                }
            }
            Object.DestroyImmediate(go);
            var path = new List<Vector3>(); for (var n = goal; n != null; n = n.Prev) path.Add(n.P); path.Reverse();
            return path;
        }

        // C-0: walk the whole run, insertion to the Uplink plaza, leg by leg through every SoSpine beat with Bell-E's controller. `start` is
        // the insertion; the slum roof relay is a street leg to its jump base (the jump itself is proved by JumpTest). Legs may not end a step
        // north of z 70 between x 52 and 224 except within 12 m of the overpass's north ramp foot (OverpassX, 69). Returns a per-leg report.
        public static string WalkSpine(Vector3? start = null, List<Vector3> pathOut = null)
        {
            var beats = SoRebuild.SpinePoints(); var sb = new System.Text.StringBuilder();
            Allow = p => !(p.z > 70f && p.x > 52f && p.x < 224f) || (Mathf.Abs(p.x - SoRebuild.OverpassX) < 12f && p.z < 76f);
            var from = start ?? beats[0].At; float total = 0, maxZ = -999; int fails = 0;
            try
            {
                for (int i = 1; i < beats.Length; i++)
                {
                    var b = beats[i];
                    var path = Walk(from, b.At, b.Tol, 300000, out int ex);
                    if (path.Count == 0) { sb.AppendLine($"LEG {i} -> {b.Name} ({b.At.x:0},{b.At.y:0.0},{b.At.z:0}): NO PATH from ({from.x:0},{from.y:0.0},{from.z:0}) after {ex} expansions"); fails++; continue; }
                    float len = 0, zmax = -999; float zx = 0;
                    for (int k = 0; k < path.Count; k++) { if (k > 0) len += Vector3.Distance(path[k - 1], path[k]); if (path[k].x > 52f && path[k].x < 224f && path[k].z > zmax) { zmax = path[k].z; zx = path[k].x; } }
                    total += len; maxZ = Mathf.Max(maxZ, zmax); pathOut?.AddRange(path);
                    sb.AppendLine($"LEG {i} -> {b.Name}: {len:0} m, {len / 8f:0} s, {ex} exp, max z {zmax:0} (x 52..224) at x {zx:0}, ends ({path[path.Count - 1].x:0},{path[path.Count - 1].y:0.0},{path[path.Count - 1].z:0})");
                    from = path[path.Count - 1];
                }
            }
            finally { Allow = null; }
            sb.Insert(0, $"SPINE {(fails == 0 ? "OK" : fails + " LEG(S) FAILED")}: {beats.Length - 1} legs, {total:0} m, {total / 8f:0} s at 8 m/s, max z in x 52..224 {maxZ:0}\n");
            return sb.ToString();
        }

        public static string WalkText(Vector3 from, Vector3 to, float tol, int maxExpand)
        {
            var path = Walk(from, to, tol, maxExpand, out int ex);
            if (path.Count == 0) return $"NO PATH from {from} to {to} after {ex} expansions";
            float len = 0; for (int i = 1; i < path.Count; i++) len += Vector3.Distance(path[i - 1], path[i]);
            // thin the path to about every 14 m for the report
            var sb = new System.Text.StringBuilder($"PATH {path.Count} nodes, {len:0} m, {len / 8f:0} s at 8 m/s, {ex} expansions\n"); float acc = 99;
            for (int i = 0; i < path.Count; i++) { if (i > 0) acc += Vector3.Distance(path[i - 1], path[i]); if (acc >= 14 || i == path.Count - 1) { sb.AppendLine($"({path[i].x:0.#},{path[i].y:0.0},{path[i].z:0.#})"); acc = 0; } }
            return sb.ToString();
        }
    }
}
