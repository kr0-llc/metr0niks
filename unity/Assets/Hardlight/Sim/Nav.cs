using System;
using System.Collections.Generic;
using Hardlight.Gen;

namespace Hardlight.Sim
{
    // Where a walker or Bulwark can stand, baked once as 2 m nodes with heights, using Raid Lab's walk rules
    // (solid underfoot, NavClear m of air above, a 5 x 5 m footprint clear from 1 m above the feet). The nodes are sized for the enemies that follow the
    // flow field, not for the mech: the walker and Bulwark are 5 x 5 and 7 to 8 cells tall (NavRules), the 6.5 m mech is 3 x 3 and 7 cells and moves by
    // its own body test, so it fits everywhere a node stands (and more). NavClear is 11, three cells above the Bulwark's 8; Elites and the boss are wider
    // or taller than a node and are checked by Fits. Several nodes per column
    // when there are several levels (street, deck, podium). Flow fields run over it; a broken or landed chunk
    // rebakes only its own area.
    public sealed class Nav
    {
        public const int S = HlTune.NavStep;
        public readonly int NW, ND;
        readonly VoxelGrid g;
        public readonly List<int>[] Cols;                       // column -> node ids
        public readonly List<int> NX = new List<int>(), NY = new List<int>(), NZ = new List<int>();
        public readonly List<bool> Alive = new List<bool>();
        readonly Stack<int> free = new Stack<int>();
        public int Count => NX.Count;
        public int LiveCount { get; private set; }

        // The 8 neighbours of every node, filled on first use and refilled when a rebake touches the node's column or the next one (the flow field
        // asks for them 16 times a node; with 33 000 nodes in the 1.8x district that was a 30 ms hitch twice a second).
        int[] nb = new int[0], nbStamp = new int[0]; readonly int[] colStamp;

        public float BossHeight = HlRoster.BossHeight;   // the raid sets it from its tune (2.5 mech heights)

        readonly int clearM;   // metres of headroom a node needs (HlTune.NavClear unless a test or measurement asks for another)

        readonly Func<int, int, int, bool> barred;   // RaidInteriors: no node where this says true (a hall's roof); null on every map without an interior

        public Nav(VoxelGrid grid, int clear = HlTune.NavClear, Func<int, int, int, bool> barred = null)
        {
            g = grid; clearM = clear; this.barred = barred; NW = g.W / S; ND = g.D / S;
            Cols = new List<int>[NW * ND];
            colStamp = new int[NW * ND]; for (int i = 0; i < colStamp.Length; i++) colStamp[i] = 1;
            for (int i = 0; i < Cols.Length; i++) Cols[i] = new List<int>(2);
            Rebake(0, 0, g.W - 1, g.D - 1);
        }

        // Raid Lab's Stand (RaidGen.Walkable), for one cell.
        public bool Stand(int x, int y, int z)
        {
            int clear = clearM, foot = HlTune.NavFoot;
            if (y < 1 || (g.Get(x, y - 1, z) == 0 && !OverCut(x, y, z))) return false;
            for (int k = 0; k < clear; k++) if (g.Get(x, y + k, z) != 0) return false;
            for (int dz = -foot; dz <= foot; dz++)
                for (int dx = -foot; dx <= foot; dx++)
                {
                    int cx = x + dx, cz = z + dz;
                    if (cx < 0 || cz < 0 || cx >= g.W || cz >= g.D) return false;
                    for (int k = 1; k < clear; k++) if (g.Get(cx, y + k, cz) != 0) return false;
                }
            return true;
        }

        // Over a ground cut (slice F2, the Foundry's wall trenches): a cell at y 1 whose floor voxel is cut away stands on the street when any
        // cell of its NavFoot square keeps its floor voxel, which is what RaidWorld.FloorAt gives a walker there (it walks over a 2 m cut and
        // never drops in). Only y 0 holes count, and only the Foundry's ground pass makes them.
        public bool OverCut(int x, int y, int z)
        {
            if (y != 1 || g.Get(x, 0, z) != 0) return false;
            int foot = HlTune.NavFoot;
            for (int dz = -foot; dz <= foot; dz++)
                for (int dx = -foot; dx <= foot; dx++)
                {
                    int cx = x + dx, cz = z + dz;
                    if (cx >= 0 && cz >= 0 && cx < g.W && cz < g.D && g.Get(cx, 0, cz) != 0) return true;
                }
            return false;
        }

        // Rebakes every column whose cell lies in the box (metres, inclusive).
        public void Rebake(int x0, int z0, int x1, int z1)
        {
            int c0 = Math.Max(0, x0 / S), c1 = Math.Min(NW - 1, x1 / S), r0 = Math.Max(0, z0 / S), r1 = Math.Min(ND - 1, z1 / S);
            for (int sz = Math.Max(0, r0 - 1); sz <= Math.Min(ND - 1, r1 + 1); sz++)
                for (int sx = Math.Max(0, c0 - 1); sx <= Math.Min(NW - 1, c1 + 1); sx++) colStamp[sz * NW + sx]++;
            BumpWide(c0, r0, c1, r1);
            for (int cz = r0; cz <= r1; cz++)
                for (int cx = c0; cx <= c1; cx++)
                {
                    var col = Cols[cz * NW + cx];
                    foreach (int n in col) { Alive[n] = false; free.Push(n); LiveCount--; }
                    col.Clear();
                    int x = cx * S + 1, z = cz * S + 1;
                    for (int y = 1; y < g.H - 1; y++)
                    {
                        if ((g.Get(x, y - 1, z) == 0 && !OverCut(x, y, z)) || g.Get(x, y, z) != 0) continue;
                        if (!Stand(x, y, z) || (barred != null && barred(x, y, z))) continue;
                        int id;
                        if (free.Count > 0) { id = free.Pop(); NX[id] = x; NY[id] = y; NZ[id] = z; Alive[id] = true; }
                        else { id = NX.Count; NX.Add(x); NY.Add(y); NZ.Add(z); Alive.Add(true); }
                        col.Add(id); LiveCount++; if (id < nbStamp.Length) nbStamp[id] = 0;   // a reused id: its neighbours are not the old ones
                    }
                }
        }

        // The node under a point: same column (or a neighbour if the column is empty), closest height at or below y + 2.
        public int NodeAt(float x, float y, float z)
        {
            int best = -1; float bd = float.MaxValue;
            int cx = (int)Math.Floor(x / S), cz = (int)Math.Floor(z / S);
            for (int r = 0; r <= 2 && best < 0; r++)
                for (int dz = -r; dz <= r; dz++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (Math.Max(Math.Abs(dx), Math.Abs(dz)) != r) continue;
                        int ax = cx + dx, az = cz + dz;
                        if (ax < 0 || az < 0 || ax >= NW || az >= ND) continue;
                        foreach (int n in Cols[az * NW + ax])
                        {
                            float dy = y - NY[n], d = Math.Abs(dy) + (dy < -2 ? 20 : 0) + r * 2;
                            if (d < bd) { bd = d; best = n; }
                        }
                    }
            return best;
        }

        static readonly int[] DX = { 1, -1, 0, 0, 1, 1, -1, -1 }, DZ = { 0, 0, 1, -1, 1, -1, 1, -1 }, Cost = { 10, 10, 10, 10, 14, 14, 14, 14 };

        // The neighbours of a node: in each of 8 directions, the node 2 m along whose height is reachable
        // (up at most NavMaxUp, down at most NavMaxDrop), closest in height.
        public int Neighbour(int n, int dir)
        {
            if (n * 8 + 7 >= nb.Length) { Array.Resize(ref nb, Math.Max(nb.Length * 2, (n + 1024) * 8)); Array.Resize(ref nbStamp, nb.Length / 8); }
            int cs = colStamp[(NZ[n] / S) * NW + NX[n] / S];
            if (nbStamp[n] != cs)
            {
                for (int k = 0; k < 4; k++) nb[n * 8 + k] = Find(n, k);
                for (int k = 4; k < 8; k++)
                {   // no corner cutting: both straight neighbours must exist
                    int m = Find(n, k);
                    if (m >= 0 && (nb[n * 8 + (DX[k] > 0 ? 0 : 1)] < 0 || nb[n * 8 + (DZ[k] > 0 ? 2 : 3)] < 0)) m = -1;
                    nb[n * 8 + k] = m;
                }
                nbStamp[n] = cs;
            }
            return nb[n * 8 + dir];
        }

        int Find(int n, int dir)
        {
            int cx = NX[n] / S + DX[dir], cz = NZ[n] / S + DZ[dir];
            if (cx < 0 || cz < 0 || cx >= NW || cz >= ND) return -1;
            int best = -1, bd = int.MaxValue, y = NY[n];
            foreach (int m in Cols[cz * NW + cx])
            {
                int dy = NY[m] - y;
                if (dy > HlTune.NavMaxUp || dy < -HlTune.NavMaxDrop) continue;
                int d = Math.Abs(dy);
                if (d < bd) { bd = d; best = m; }
            }
            return best;
        }

        // ---- flow field: a Dijkstra from one or more goal nodes, cost 10 per straight 2 m and 14 per diagonal

        public sealed class Field
        {
            public int[] Dist = new int[0];
            public void Ensure(int n) { if (Dist.Length < n) Dist = new int[n + 1024]; }
        }

        // Dial's algorithm: the edge costs are 10 and 14, so 15 circular buckets hold the whole frontier and a pass is linear in the nodes
        // (the heap version took 12 ms on the 33 000 nodes of the 1.8x district; these are the same distances).
        readonly List<int>[] buckets = MakeBuckets();
        static List<int>[] MakeBuckets() { var b = new List<int>[15]; for (int i = 0; i < b.Length; i++) b[i] = new List<int>(512); return b; }

        // ---- wide bodies (QA run 3, 2026-11-03: the boss wedged in 10 of 18 drops). The nodes above are baked for a 5 m wide walker or Bulwark (NavFoot, NavClear);
        // the boss (R 3.7, 16 m tall) were routed through gaps and under overhangs they do not fit. A wide flow field only walks nodes whose
        // footprint and height are clear for the body plus FitMargin; it is checked lazily per node and rechecked when a rebake lands within reach.
        public const int FitNone = 0, FitElite = 1, FitBoss = 2;   // FitElite: an Elite walker, 7 x 7 cells and 10 tall (NavRules), wider and taller than the nodes' own 5 x 5 and 11 m
        public const float BossMargin = 1.2f;   // a cell of slack each side past the body's own cell footprint (RaidWorld.Foot): the body drifts off a node centre by a few cm and its footprint shifts a cell
        public const float GoalFree = 12f;                             // nodes this close to a goal are always walkable, so a mech in a tight spot can still be reached
        readonly byte[][] fitV = { new byte[0], new byte[0], new byte[0] };
        int[] fitStamp = new int[0]; int[] wideStamp; int wideClock = 1;

        public bool Fits(int n, int cls)
        {
            if (cls == FitNone) return true;
            if (n >= fitStamp.Length) { int len = Math.Max(n + 1024, fitStamp.Length * 2); Array.Resize(ref fitStamp, len); for (int i = 1; i < 3; i++) Array.Resize(ref fitV[i], len); }
            if (wideStamp == null) { wideStamp = new int[NW * ND]; }
            int col = (NZ[n] / S) * NW + NX[n] / S, st = wideStamp[col];
            if (fitStamp[n] != st + 1 || fitV[cls][n] == 0)
            {
                if (fitStamp[n] != st + 1) { fitV[1][n] = 0; fitV[2][n] = 0; fitStamp[n] = st + 1; }
                float r = (cls == FitElite ? HlTune.WalkerRadius * HlTune.EliteSize : HlRoster.BossRadius) + BossMargin, h = cls == FitElite ? HlTune.WalkerHeight * HlTune.EliteSize : BossHeight;
                int k = Math.Max(0, (int)Math.Round(r - 0.5f)), x0 = NX[n] - k, x1 = NX[n] + k, z0 = NZ[n] - k, z1 = NZ[n] + k;
                // NY is the feet cell (the first air cell over the floor voxel), so the body fills NY .. NY + h - 0.05; the feet layer itself is left out (a stair or a 1 m step may stand under a wide foot), the rest up to the top is tested
                int y0 = NY[n] + 1, y1 = Math.Min(g.H - 1, (int)Math.Floor(NY[n] + h - 0.05f));
                bool ok = true;
                for (int cz = z0; cz <= z1 && ok; cz++)
                    for (int cx = x0; cx <= x1 && ok; cx++)
                    {
                        if (cx < 0 || cz < 0 || cx >= g.W || cz >= g.D) { ok = false; break; }
                        for (int y = y0; y <= y1; y++) if (g.Get(cx, y, cz) != 0) { ok = false; break; }
                    }
                fitV[cls][n] = (byte)(ok ? 1 : 2);
            }
            return fitV[cls][n] == 1;
        }

        bool NearGoal(int m, IList<int> goals)
        {
            for (int i = 0; i < goals.Count; i++)
            {
                int gn = goals[i]; if (gn < 0) continue;
                float dx = NX[m] - NX[gn], dz = NZ[m] - NZ[gn];
                if (dx * dx + dz * dz <= GoalFree * GoalFree && Math.Abs(NY[m] - NY[gn]) <= 8) return true;
            }
            return false;
        }

        void BumpWide(int c0, int r0, int c1, int r1)
        {
            if (wideStamp == null) return;
            wideClock++;
            for (int sz = Math.Max(0, r0 - 3); sz <= Math.Min(ND - 1, r1 + 3); sz++)
                for (int sx = Math.Max(0, c0 - 3); sx <= Math.Min(NW - 1, c1 + 3); sx++) wideStamp[sz * NW + sx] = wideClock;
        }

        public void Flow(Field f, IList<int> goals, int fit = FitNone)
        {
            f.Ensure(Count);
            var dist = f.Dist;
            for (int i = 0; i < dist.Length; i++) dist[i] = int.MaxValue;
            foreach (var b in buckets) b.Clear();
            int pending = 0;
            for (int i = 0; i < goals.Count; i++) { int gn = goals[i]; if (gn >= 0 && Alive[gn] && dist[gn] != 0) { dist[gn] = 0; buckets[0].Add(gn); pending++; } }
            for (int d = 0; pending > 0; d++)
            {
                var bucket = buckets[d % 15];
                for (int i = 0; i < bucket.Count; i++)
                {
                    int n = bucket[i]; pending--;
                    if (dist[n] != d) continue;      // reached cheaper since it was queued
                    for (int k = 0; k < 8; k++)
                    {
                        int m = Neighbour(n, k);
                        if (m < 0 || (fit != FitNone && !Fits(m, fit) && !NearGoal(m, goals))) continue;
                        int nd = d + Cost[k];
                        if (nd < dist[m]) { dist[m] = nd; buckets[nd % 15].Add(m); pending++; }
                    }
                }
                bucket.Clear();
            }
        }

        // The next node to walk to from n down the field, or -1 at the goal / unreachable.
        public int Downhill(Field f, int n)
        {
            if (n < 0 || n >= f.Dist.Length || f.Dist[n] == int.MaxValue) return -1;
            int best = -1, bd = f.Dist[n];
            for (int k = 0; k < 8; k++)
            {
                int m = Neighbour(n, k);
                if (m >= 0 && f.Dist[m] < bd) { bd = f.Dist[m]; best = m; }
            }
            return best;
        }

        // ---- the scripted pilot's extra edges (GDD-D196, lead 2026-11-23). A mech walks off any edge (it falls, no fall damage) and a jump jet lifts it up to
        // JetRiseMax, but the graph above only steps down NavMaxDrop and up NavMaxUp, so a stranded pilot on a roof could not come down. These two methods add drop and jet
        // edges for the HlAutopilot ONLY: Flow and Downhill, which every enemy uses, are untouched, so walkers and the boss still never leave a roof. Used as a
        // fallback: the autopilot asks for them only when the ordinary flow does not reach its node.
        // DropMax 96 is the district's height: a mech takes no fall damage at any height (only a collapse landing hurts; HlTune.Gravity), so no drop is illegal and the
        // limit is only 'inside the map'. The scripted pilot only; enemies never get these edges.
        public const bool UseJetEdges = false;   // FINDING: a jet edge lands the pilot on a ledge under an overhang where the graph has no node (the 11 m headroom rule), so it stranded on the plateau at (273, 9, 119); drops alone bring every other spot down and straight steering handles that plateau
        public const int DropMax = 96, JetRiseMax = 12, ReachCols = 5, JetCols = 5;

        // True when a mech on m can walk off toward n (a lower node within ReachCols columns) and fall: the fall column over n and the way out at m's height are clear.
        bool dropEdge(int m, int n)
        {
            int rise = NY[m] - NY[n]; if (rise <= HlTune.NavMaxDrop || rise > DropMax) return false;
            int x0 = NX[m], z0 = NZ[m], x1 = NX[n], z1 = NZ[n], y0 = NY[m];
            for (int i = 1; i <= 4; i++)   // the way out along the roof's height
            {
                int x = x0 + (x1 - x0) * i / 4, z = z0 + (z1 - z0) * i / 4;
                for (int k = 1; k <= 4; k++) if (g.Get(x, y0 + k, z) != 0) return false;
                if (i >= 3 && g.Get(x, y0 - 1, z) != 0) return false;   // the foot must leave the floor: the last stretch is air under it
            }
            for (int y = NY[n] + 1; y <= y0 + 2; y++) if (g.Get(x1, y, z1) != 0) return false;
            return true;
        }

        // A jet from lower m onto higher n: nothing solid in m's column up to n's level plus 3 (no ceiling over the take-off) and nothing solid along the straight line from m to n
        // at n's level (the arc is free to the landing: the pilot pushes straight at n, so a wall in between would hold it).
        bool jetEdge(int m, int n)
        {
            int x0 = NX[m], z0 = NZ[m], x1 = NX[n], z1 = NZ[n], top = NY[n] + 3;
            for (int y = NY[m] + 1; y <= top; y++) if (g.Get(x0, y, z0) != 0) return false;
            for (int i = 1; i <= 6; i++)
            {
                int x = x0 + (x1 - x0) * i / 6, z = z0 + (z1 - z0) * i / 6;
                for (int y = NY[n]; y <= top; y++) if (g.Get(x, y, z) != 0) return false;
            }
            return true;
        }

        // Nodes m with an extra edge m -> n: roof nodes above n that can drop to it (n is low), and lower nodes a jet lifts onto n (n is high).
        void extraPreds(int n, List<int> into)
        {
            into.Clear();
            int cx = NX[n] / S, cz = NZ[n] / S;
            for (int dz = -JetCols; dz <= JetCols; dz++)
                for (int dx = -JetCols; dx <= JetCols; dx++)
                {
                    int ax = cx + dx, az = cz + dz; if (ax < 0 || az < 0 || ax >= NW || az >= ND) continue;
                    bool near = Math.Abs(dx) <= ReachCols && Math.Abs(dz) <= ReachCols;
                    foreach (int m in Cols[az * NW + ax])
                    {
                        if (!Alive[m] || m == n) continue;
                        int rise = NY[n] - NY[m];
                        if (UseJetEdges && rise >= 1 && rise <= JetRiseMax && rise > HlTune.NavMaxUp) { if (jetEdge(m, n)) into.Add(m); }              // jet up m -> n
                        else if (near && -rise > HlTune.NavMaxDrop && dropEdge(m, n)) into.Add(m);                       // walk off m -> n
                    }
                }
        }

        // Flow with the pilot's extra edges (cost 14, the dearest step, so a drop or a jet is taken only when nothing cheaper reaches).
        public void FlowAuto(Field f, IList<int> goals)
        {
            f.Ensure(Count);
            var dist = f.Dist;
            for (int i = 0; i < dist.Length; i++) dist[i] = int.MaxValue;
            foreach (var b in buckets) b.Clear();
            int pending = 0; var preds = new List<int>();
            for (int i = 0; i < goals.Count; i++) { int gn = goals[i]; if (gn >= 0 && Alive[gn] && dist[gn] != 0) { dist[gn] = 0; buckets[0].Add(gn); pending++; } }
            for (int d = 0; pending > 0; d++)
            {
                var bucket = buckets[d % 15];
                for (int i = 0; i < bucket.Count; i++)
                {
                    int n = bucket[i]; pending--;
                    if (dist[n] != d) continue;
                    for (int k = 0; k < 8; k++)
                    {
                        int m = Neighbour(n, k); if (m < 0) continue;
                        int nd = d + Cost[k];
                        if (nd < dist[m]) { dist[m] = nd; buckets[nd % 15].Add(m); pending++; }
                    }
                    extraPreds(n, preds);
                    foreach (int m in preds) { int nd = d + 14; if (nd < dist[m]) { dist[m] = nd; buckets[nd % 15].Add(m); pending++; } }
                }
                bucket.Clear();
            }
        }

        // The next node down a FlowAuto field: an ordinary neighbour or one of the pilot's extra edges, whichever is nearest the goal.
        public int DownhillAuto(Field f, int n)
        {
            if (n < 0 || n >= f.Dist.Length || f.Dist[n] == int.MaxValue) return -1;
            int best = -1, bd = f.Dist[n];
            for (int k = 0; k < 8; k++) { int m = Neighbour(n, k); if (m >= 0 && f.Dist[m] < bd) { bd = f.Dist[m]; best = m; } }
            var succ = new List<int>();   // nodes t with an extra edge n -> t: the extra predecessors of t include n, so scan the columns round n for t
            int cx = NX[n] / S, cz = NZ[n] / S;
            for (int dz = -JetCols; dz <= JetCols; dz++)
                for (int dx = -JetCols; dx <= JetCols; dx++)
                {
                    int ax = cx + dx, az = cz + dz; if (ax < 0 || az < 0 || ax >= NW || az >= ND) continue;
                    bool near = Math.Abs(dx) <= ReachCols && Math.Abs(dz) <= ReachCols;
                    foreach (int t in Cols[az * NW + ax])
                    {
                        if (!Alive[t] || t == n || f.Dist[t] >= bd) continue;
                        int rise = NY[t] - NY[n];
                        if ((UseJetEdges && rise >= 1 && rise <= JetRiseMax && rise > HlTune.NavMaxUp && jetEdge(n, t)) || (near && -rise > HlTune.NavMaxDrop && dropEdge(n, t))) { bd = f.Dist[t]; best = t; }
                    }
                }
            return best;
        }

        public float PathMetres(Field f, int n) => n < 0 || n >= f.Dist.Length || f.Dist[n] == int.MaxValue ? float.MaxValue : f.Dist[n] * S / 10f;
    }
}
