using System.Collections;
using System.Collections.Generic;
using Metr0niks.MetroLab.GenBase;

namespace Metr0niks.MetroLab
{
    // Can an 8 m mech get there? Macro: BFS over the plan's nav nodes. Voxel: BFS over standing spots in a grid.
    public static class MetroWalk
    {
        // ---- macro ----

        // Every node reachable from the node at (x, z, y) metres. Neighbours (4-way) link within MaxStep metres.
        public static bool[] Macro(MetroPlan p, int x, int z, int y)
        {
            var seen = new bool[p.NodeCount];
            int s = p.NodeAt(x, z, y);
            if (s < 0) return seen;
            int NX = p.NX, NZ = p.NZ;
            var cellOf = new int[p.NodeCount];
            for (int i = 0; i < NX * NZ; i++) for (int k = p.NodeStart[i]; k < p.NodeStart[i + 1]; k++) cellOf[k] = i;
            var q = new Queue<int>(); seen[s] = true; q.Enqueue(s);
            while (q.Count > 0)
            {
                int n = q.Dequeue(), c = cellOf[n], cx = c % NX, cz = c / NX, ny = p.NodeY[n];
                for (int d = 0; d < 4; d++)
                {
                    int ax = cx + (d == 0 ? 1 : d == 1 ? -1 : 0), az = cz + (d == 2 ? 1 : d == 3 ? -1 : 0);
                    if (ax < 0 || az < 0 || ax >= NX || az >= NZ) continue;
                    int j = az * NX + ax;
                    for (int k = p.NodeStart[j]; k < p.NodeStart[j + 1]; k++)
                        if (!seen[k] && System.Math.Abs(p.NodeY[k] - ny) <= MetroPlan.MaxStep) { seen[k] = true; q.Enqueue(k); }
                }
            }
            return seen;
        }

        // ---- voxel ----

        public struct Rules
        {
            public int Foot, Head, Up, Down;
            // vm 2: 3 x 3 footprint (6 m), 5 voxels (10 m) headroom, 1 up (2 m), 3 down (6 m).
            // vm 1: 5 x 5, 9 m headroom, 1 m step, 6 m drop.
            public static Rules For(int vm) => vm == 2 ? new Rules { Foot = 3, Head = 5, Up = 1, Down = 3 } : new Rules { Foot = 5, Head = 9, Up = 1, Down = 6 };
        }

        // A flood over standing spots (anchor x, z = footprint min corner; y = the first layer of the mech's body).
        public sealed class Flood
        {
            public readonly VoxelGrid G; public readonly Rules R;
            readonly BitArray seen;
            public int Visited { get; private set; }

            public Flood(VoxelGrid g, Rules r) { G = g; R = r; seen = new BitArray(g.W * g.H * g.D); }

            int Key(int x, int y, int z) => (y * G.D + z) * G.W + x;
            public bool Seen(int x, int y, int z) => x >= 0 && z >= 0 && y >= 0 && x < G.W && z < G.D && y < G.H && seen[Key(x, y, z)];

            // Footprint fully clear for Head layers from y, and at least one footprint cell solid underneath.
            public bool Stands(int x, int z, int y)
            {
                if (x < 0 || z < 0 || x + R.Foot > G.W || z + R.Foot > G.D || y < 1 || y >= G.H) return false;
                bool support = false;
                for (int dz = 0; dz < R.Foot; dz++)
                    for (int dx = 0; dx < R.Foot; dx++)
                    {
                        if (G.Cells[G.Index(x + dx, y - 1, z + dz)] != 0) support = true;
                        int top = System.Math.Min(G.H, y + R.Head);
                        for (int v = y; v < top; v++) if (G.Cells[G.Index(x + dx, v, z + dz)] != 0) return false;
                    }
                return support;
            }

            // Floods from the standing spot nearest (x, z) at or below y within a small radius. False if none.
            public bool Run(int x, int z, int y)
            {
                int sx = -1, sz = -1, sy = -1;
                for (int r = 0; r < 8 && sx < 0; r++)
                    for (int dz = -r; dz <= r && sx < 0; dz++)
                        for (int dx = -r; dx <= r && sx < 0; dx++)
                            for (int yy = y; yy >= System.Math.Max(1, y - R.Down); yy--)
                                if (Stands(x + dx, z + dz, yy)) { sx = x + dx; sz = z + dz; sy = yy; break; }
                if (sx < 0) return false;
                var q = new Queue<int>();
                seen[Key(sx, sy, sz)] = true; q.Enqueue(Key(sx, sy, sz)); Visited = 1;
                int plane = G.W * G.D;
                while (q.Count > 0)
                {
                    int k = q.Dequeue(), cy = k / plane, rem = k % plane, cz = rem / G.W, cx = rem % G.W;
                    for (int d = 0; d < 4; d++)
                    {
                        int nx = cx + (d == 0 ? 1 : d == 1 ? -1 : 0), nz = cz + (d == 2 ? 1 : d == 3 ? -1 : 0);
                        for (int ny = cy + R.Up; ny >= cy - R.Down; ny--)
                        {
                            if (!Stands(nx, nz, ny)) continue;
                            int nk = Key(nx, ny, nz);
                            if (!seen[nk]) { seen[nk] = true; q.Enqueue(nk); Visited++; }
                            break;   // the highest spot in reach: a mech steps onto the top, never under it
                        }
                    }
                }
                return true;
            }

            // Was any spot at layer y (or any layer when y < 0) reached with its footprint centre within r voxels of (x, z)?
            public bool Reached(int x, int z, int r, int y)
            {
                int h = R.Foot / 2;
                for (int az = z - r - h; az <= z + r - h; az++)
                    for (int ax = x - r - h; ax <= x + r - h; ax++)
                    {
                        if (ax < 0 || az < 0 || ax >= G.W || az >= G.D) continue;
                        if (y >= 0) { if (Seen(ax, y, az)) return true; continue; }
                        for (int yy = 1; yy < G.H; yy++) if (Seen(ax, yy, az)) return true;
                    }
                return false;
            }
        }
    }
}
