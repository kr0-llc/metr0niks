using System;
using System.Collections.Generic;
using Metr0niks.CityLab;

namespace Hardlight.Sim
{
    // Where a 10 m mech or walker can stand, baked once as 2 m nodes with heights, using Raid Lab's walk rules
    // (solid underfoot, 11 m clear above, a 5 m footprint clear from 1 m above the feet). Several nodes per column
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

        public Nav(VoxelGrid grid)
        {
            g = grid; NW = g.W / S; ND = g.D / S;
            Cols = new List<int>[NW * ND];
            for (int i = 0; i < Cols.Length; i++) Cols[i] = new List<int>(2);
            Rebake(0, 0, g.W - 1, g.D - 1);
        }

        // Raid Lab's Stand (RaidGen.Walkable), for one cell.
        public bool Stand(int x, int y, int z)
        {
            int clear = HlTune.NavClear, foot = HlTune.NavFoot;
            if (y < 1 || g.Get(x, y - 1, z) == 0) return false;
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

        // Rebakes every column whose cell lies in the box (metres, inclusive).
        public void Rebake(int x0, int z0, int x1, int z1)
        {
            int c0 = Math.Max(0, x0 / S), c1 = Math.Min(NW - 1, x1 / S), r0 = Math.Max(0, z0 / S), r1 = Math.Min(ND - 1, z1 / S);
            for (int cz = r0; cz <= r1; cz++)
                for (int cx = c0; cx <= c1; cx++)
                {
                    var col = Cols[cz * NW + cx];
                    foreach (int n in col) { Alive[n] = false; free.Push(n); LiveCount--; }
                    col.Clear();
                    int x = cx * S + 1, z = cz * S + 1;
                    for (int y = 1; y < g.H - 1; y++)
                    {
                        if (g.Get(x, y - 1, z) == 0 || g.Get(x, y, z) != 0) continue;
                        if (!Stand(x, y, z)) continue;
                        int id;
                        if (free.Count > 0) { id = free.Pop(); NX[id] = x; NY[id] = y; NZ[id] = z; Alive[id] = true; }
                        else { id = NX.Count; NX.Add(x); NY.Add(y); NZ.Add(z); Alive.Add(true); }
                        col.Add(id); LiveCount++;
                    }
                }
        }

        public int ColOf(float x, float z)
        {
            int cx = (int)Math.Floor(x / S), cz = (int)Math.Floor(z / S);
            if (cx < 0 || cz < 0 || cx >= NW || cz >= ND) return -1;
            return cz * NW + cx;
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
            if (best >= 0 && dir >= 4)
            {   // no corner cutting: both straight neighbours must exist
                if (Neighbour(n, DX[dir] > 0 ? 0 : 1) < 0 || Neighbour(n, DZ[dir] > 0 ? 2 : 3) < 0) return -1;
            }
            return best;
        }

        // ---- flow field: a Dijkstra from one or more goal nodes, cost 10 per straight 2 m and 14 per diagonal

        public sealed class Field
        {
            public int[] Dist = new int[0];
            public void Ensure(int n) { if (Dist.Length < n) Dist = new int[n + 1024]; }
        }

        readonly List<(int d, int n)> heap = new List<(int, int)>();

        public void Flow(Field f, IList<int> goals)
        {
            f.Ensure(Count);
            for (int i = 0; i < f.Dist.Length; i++) f.Dist[i] = int.MaxValue;
            heap.Clear();
            for (int i = 0; i < goals.Count; i++) { int gn = goals[i]; if (gn >= 0 && Alive[gn]) { f.Dist[gn] = 0; Push(0, gn); } }
            while (heap.Count > 0)
            {
                var (d, n) = Pop();
                if (d > f.Dist[n]) continue;
                for (int k = 0; k < 8; k++)
                {
                    int m = Neighbour(n, k);
                    if (m < 0) continue;
                    int nd = d + Cost[k];
                    if (nd < f.Dist[m]) { f.Dist[m] = nd; Push(nd, m); }
                }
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

        public float PathMetres(Field f, int n) => n < 0 || n >= f.Dist.Length || f.Dist[n] == int.MaxValue ? float.MaxValue : f.Dist[n] * S / 10f;

        void Push(int d, int n)
        {
            heap.Add((d, n)); int i = heap.Count - 1;
            while (i > 0) { int p = (i - 1) >> 1; if (heap[p].d <= heap[i].d) break; (heap[p], heap[i]) = (heap[i], heap[p]); i = p; }
        }

        (int, int) Pop()
        {
            var top = heap[0]; int last = heap.Count - 1;
            heap[0] = heap[last]; heap.RemoveAt(last);
            int i = 0;
            while (true)
            {
                int l = 2 * i + 1, r = l + 1, m = i;
                if (l < heap.Count && heap[l].d < heap[m].d) m = l;
                if (r < heap.Count && heap[r].d < heap[m].d) m = r;
                if (m == i) break;
                (heap[m], heap[i]) = (heap[i], heap[m]); i = m;
            }
            return top;
        }
    }
}
