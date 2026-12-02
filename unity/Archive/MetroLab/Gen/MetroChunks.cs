using System.Collections.Generic;
using Metr0niks.MetroLab.GenBase;

namespace Metr0niks.MetroLab
{
    // Voxels on demand. A chunk is a 64 x 64 m footprint at full height; a window is any rect of the city.
    // Both read only the plan, fill every feature that overlaps (clipped) in a fixed order and keep no state,
    // so a chunk is the same cut from any window. vm = metres per voxel (2 for streaming, 1 for tests and captures).
    // Layer 0 is the street; voxel layer v >= 1 covers metres [(v - 1) * vm, v * vm).
    public static class MetroChunks
    {
        public static VoxelGrid Chunk(MetroPlan p, int cx, int cz, int vm) =>
            Window(p, cx * MetroPlan.ChunkM, cz * MetroPlan.ChunkM, (cx + 1) * MetroPlan.ChunkM, (cz + 1) * MetroPlan.ChunkM, vm, p.YMax);

        public static VoxelGrid Window(MetroPlan p, int x0, int z0, int x1, int z1, int vm, int yTop)
        {
            var g = new VoxelGrid((x1 - x0) / vm, yTop / vm + 1, (z1 - z0) / vm, 1f / vm);
            var f = new Filler(p, g, x0, z0, vm);
            f.Columns();
            f.Districts();
            f.Domes();
            f.Interchange();
            // only the boxes and discs bucketed to the tiles this window touches, in plan order
            var idx = new List<int>();
            p.BoxesIn(x0, z0, x1, z1, idx);
            foreach (int k in idx) f.Box(p.Boxes[k]);
            p.DiscsIn(x0, z0, x1, z1, idx);
            foreach (int k in idx) f.Disc(p.Discs[k]);
            return g;
        }

        // Window lattice: one window row per 4 m floor, panes on two of every three 2 m columns.
        static uint Hash(int a, int b, int c)
        {
            unchecked
            {
                uint h = (uint)(a * 73856093) ^ (uint)(b * 19349663) ^ (uint)(c * 83492791);
                h ^= h >> 15; h *= 0x2C1B3C6DU; h ^= h >> 12; h *= 0x297A2D39U; h ^= h >> 15;
                return h;
            }
        }

        sealed class Filler
        {
            readonly MetroPlan p; readonly VoxelGrid g; readonly int x0, z0, vm;
            readonly List<Span> spans = new List<Span>();
            public Filler(MetroPlan p, VoxelGrid g, int x0, int z0, int vm) { this.p = p; this.g = g; this.x0 = x0; this.z0 = z0; this.vm = vm; }

            // Voxel range [lo, hi) whose centres lie in metres [m0, m1), relative to origin o.
            int Lo(int m0, int o) => Geo.CeilDiv(2 * (m0 - o) - vm, 2 * vm);
            int VLo(int m) => 1 + System.Math.Max(0, Lo(m, 0));
            int VHi(int m) => System.Math.Min(g.H, 1 + Lo(m, 0));

            // Street layer, lot columns and park trees, column by column.
            public void Columns()
            {
                for (int vz = 0; vz < g.D; vz++)
                    for (int vx = 0; vx < g.W; vx++)
                    {
                        int wx = x0 + vx * vm, wz = z0 + vz * vm;
                        if (!p.InCity(wx, wz)) continue;
                        int i = p.CellIndex(wx, wz);
                        var kind = (CellKind)p.Kind[i];
                        byte street = kind switch
                        {
                            CellKind.Street => Ink.Street, CellKind.Avenue => Ink.Street, CellKind.Plaza => Ink.Pave,
                            CellKind.Deck => Ink.Street, CellKind.Park => Ink.Garden, _ => Ink.Pave,
                        };
                        if ((kind == CellKind.Street || kind == CellKind.Deck) && StreetLane(wx, wz)) street = Ink.Lane;   // arterials run on under the interchange
                        if (kind == CellKind.Plaza && (wx % 16 == 0 || wz % 16 == 0)) street = Ink.Lane;   // paving joints
                        g.Set(vx, 0, vz, street);
                        if (kind == CellKind.Lot && p.LotId[i] != 0) LotColumn(vx, vz, wx, wz, i);
                        else if (kind == CellKind.Park) Tree(vx, vz, wx, wz);
                    }
            }

            bool StreetLane(int wx, int wz)
            {
                // dashed centre lines on the arterials
                foreach (int a in p.ArtX) { int m = a + p.ArtW(a, true) / 2; if (wx >= m - 1 && wx < m + 1) return (wz / 8 & 1) == 0; }
                foreach (int a in p.ArtZ) { int m = a + p.ArtW(a, false) / 2; if (wz >= m - 1 && wz < m + 1) return (wx / 8 & 1) == 0; }
                return false;
            }

            void LotColumn(int vx, int vz, int wx, int wz, int i)
            {
                var lot = p.Lots[p.LotId[i]];
                if (lot.Kind == LotKind.Dome || lot.Kind == LotKind.District) return;
                int cap = p.Roof[i];   // the cell's roof: lower than the lot's under the El, higher on slum shacks
                int h = lot.Use == Use.Slum || lot.Use == Use.Market ? cap : lot.Roof;
                int cx = wx / 8, cz = wz / 8;
                if (lot.Setback)
                {
                    if (lot.Kind == LotKind.Wall)
                    {
                        var av = p.Avenue;   // the canyon-facing row stops at a third of the height
                        if (cz == av.Z0 / 8 - 1 || cz == av.Z1 / 8) h = h / 3 / 4 * 4;
                    }
                    else if (Other(cx + 1, cz, lot.Id) || Other(cx - 1, cz, lot.Id) || Other(cx, cz + 1, lot.Id) || Other(cx, cz - 1, lot.Id))
                        h = h * 2 / 3 / 4 * 4;
                }
                if (h > cap) h = cap;
                int top = VHi(h);
                // edge columns of the lot carry the facade lattice; neon strips climb one corner
                bool neon = lot.Neon && wx - lot.X0 < 2 && (wz / 2 & 3) == 1;
                int pane = (wx + wz) / 2 % 3;
                for (int v = 1; v < top; v++)
                {
                    int ym = (v - 1) * vm;
                    byte c;
                    if (ym >= h - 2) c = lot.Cap;
                    else if (ym < 6) c = lot.Base;
                    else if (neon && ym < h - 8) c = (lot.Id & 1) == 0 ? Ink.NeonPink : Ink.NeonCyan;
                    else if (ym >= 2 && ym < 6 && lot.Use >= Use.Mega && lot.Use != Use.Hospital
                             && (p.Gallery == null || p.Gallery.Tags(lot)) && Hash(lot.Id, wx / 4, wz / 4) % 200 < (uint)p.Settings.Tags) c = ((wx + wz) & 4) == 0 ? Ink.NeonPink : Ink.NeonCyan;   // crew tags low down (Showcase: slum and market lots only)
                    else if ((ym & 3) >= 2 && pane != 0 && !(p.Gallery != null && lot.Use == Use.Market))   // Showcase: a market has awnings and stalls, not a window grid
                        c = Hash(lot.Id, (wx + wz) / 4, ym / 4) % 100 < (uint)lot.Lit ? lot.Window : Ink.Glass;
                    else c = lot.Facade;
                    g.Cells[g.Index(vx, v, vz)] = c;
                }
            }

            bool Other(int cx, int cz, int id)
            {
                if (cx < 0 || cz < 0 || cx >= p.NX || cz >= p.NZ) return true;
                return p.LotId[cz * p.NX + cx] != id;
            }

            void Tree(int vx, int vz, int wx, int wz)
            {
                int cx = wx / 8, cz = wz / 8;
                if ((Hash(cx, cz, p.Seed) & 1) == 0) return;
                int lx = wx - cx * 8, lz = wz - cz * 8;
                if (lx >= 3 && lx < 5 && lz >= 3 && lz < 5)
                    for (int v = 1; v < VHi(6); v++) g.Set(vx, v, vz, Ink.Rust);
                if (lx >= 1 && lx < 7 && lz >= 1 && lz < 7)
                    for (int v = VLo(6); v < VHi(12); v++) g.Set(vx, v, vz, Ink.Tree);
            }

            public void Domes()
            {
                foreach (var d in p.Domes)
                {
                    int ax = System.Math.Max(0, Lo(d.CX - d.R, x0)), bx = System.Math.Min(g.W, Lo(d.CX + d.R, x0));
                    int az = System.Math.Max(0, Lo(d.CZ - d.R, z0)), bz = System.Math.Min(g.D, Lo(d.CZ + d.R, z0));
                    for (int vz = az; vz < bz; vz++)
                        for (int vx = ax; vx < bx; vx++)
                        {
                            long dx = 2L * x0 + (2 * vx + 1) * vm - 2L * d.CX, dz = 2L * z0 + (2 * vz + 1) * vm - 2L * d.CZ;
                            long r2 = 4L * d.R * d.R - dx * dx - dz * dz;
                            if (r2 <= 0) continue;
                            int top = Geo.Isqrt(r2) / 2;
                            int hi = VHi(top);
                            for (int v = 1; v < hi; v++)
                            {
                                int ym = (v - 1) * vm;
                                byte c = ym < 6 ? Ink.Stone : ym > top - 3 * vm ? (ym > d.R * 3 / 4 ? Ink.Glass : Ink.Cream)
                                    : (ym % 12 < 2 ? Ink.WinWarm : Ink.Cream);
                                g.Cells[g.Index(vx, v, vz)] = c;
                            }
                        }
                }
            }

            public void Interchange()
            {
                if (p.Settings.Interchange == 0) return;
                foreach (var ic in p.Interchanges) Interchange(ic);
            }

            void Interchange(Interchange ic)
            {
                int ax = System.Math.Max(0, Lo(ic.X0, x0)), bx = System.Math.Min(g.W, Lo(ic.X1, x0));
                int az = System.Math.Max(0, Lo(ic.Z0, z0)), bz = System.Math.Min(g.D, Lo(ic.Z1, z0));
                for (int vz = az; vz < bz; vz++)
                    for (int vx = ax; vx < bx; vx++)
                    {
                        spans.Clear();
                        ic.Spans(2 * x0 + (2 * vx + 1) * vm, 2 * z0 + (2 * vz + 1) * vm, spans);
                        int x2 = 2 * x0 + (2 * vx + 1) * vm, z2 = 2 * z0 + (2 * vz + 1) * vm;
                        foreach (var s in spans)
                        {
                            int lo = VLo(s.Bottom), hi = VHi(s.Top);
                            byte top = s.Colour == Ink.Deck ? Ink.Pave : s.Colour;
                            for (int v = lo; v < hi; v++) g.Cells[g.Index(vx, v, vz)] = v == hi - 1 ? top : Ink.Slate;
                            if (s.Top > 6 && hi < g.H && (Edge(ic, x2 + 2 * vm, z2, s.Top) || Edge(ic, x2 - 2 * vm, z2, s.Top) || Edge(ic, x2, z2 + 2 * vm, s.Top) || Edge(ic, x2, z2 - 2 * vm, s.Top)))
                                g.Cells[g.Index(vx, hi, vz)] = Ink.Rail;
                        }
                    }
            }

            readonly List<Span> nb = new List<Span>();
            // True when the column at (x2, z2) half-metres carries no slab within 2 m of this top: the deck ends there.
            bool Edge(Interchange ic, int x2, int z2, int top)
            {
                nb.Clear();
                ic.Spans(x2, z2, nb);
                foreach (var s in nb) if (System.Math.Abs(s.Top - top) <= 2) return false;
                return true;
            }

            // District sites: copy the old lab's 1 m source grid, sampled at each voxel's centre.
            public void Districts()
            {
                foreach (var d in p.Districts)
                {
                    int ax = System.Math.Max(0, Lo(d.X0, x0)), bx = System.Math.Min(g.W, Lo(d.X1, x0));
                    int az = System.Math.Max(0, Lo(d.Z0, z0)), bz = System.Math.Min(g.D, Lo(d.Z1, z0));
                    if (ax >= bx || az >= bz) continue;
                    var src = MetroDistricts.Source(d);
                    for (int vz = az; vz < bz; vz++)
                        for (int vx = ax; vx < bx; vx++)
                        {
                            int sx = (2 * (x0 + vx * vm - d.X0) + vm) / 2, sz = (2 * (z0 + vz * vm - d.Z0) + vm) / 2;
                            g.Cells[g.Index(vx, 0, vz)] = src.Get(sx, 0, sz);
                            for (int v = 1; v < g.H; v++)
                            {
                                int sy = 1 + (2 * (v - 1) * vm + vm) / 2;
                                if (sy >= src.H) break;
                                g.Cells[g.Index(vx, v, vz)] = src.Cells[src.Index(sx, sy, sz)];
                            }
                        }
                }
            }

            public void Box(Box b)
            {
                int ax = System.Math.Max(0, Lo(b.X0, x0)), bx = System.Math.Min(g.W, Lo(b.X1, x0));
                int az = System.Math.Max(0, Lo(b.Z0, z0)), bz = System.Math.Min(g.D, Lo(b.Z1, z0));
                if (ax >= bx || az >= bz) return;
                if (b.Y1 <= 0) { g.FillBox(ax, 0, az, bx, 1, bz, b.Colour); return; }
                g.FillBox(ax, VLo(b.Y0), az, bx, VHi(b.Y1), bz, b.Colour);
            }

            public void Disc(Disc d)
            {
                int ax = System.Math.Max(0, Lo(d.CX - d.R1, x0)), bx = System.Math.Min(g.W, Lo(d.CX + d.R1, x0));
                int az = System.Math.Max(0, Lo(d.CZ - d.R1, z0)), bz = System.Math.Min(g.D, Lo(d.CZ + d.R1, z0));
                int lo = d.Y1 <= 0 ? 0 : VLo(d.Y0), hi = d.Y1 <= 0 ? 1 : VHi(d.Y1);
                long r0 = 4L * d.R0 * d.R0, r1 = 4L * d.R1 * d.R1;
                for (int vz = az; vz < bz; vz++)
                    for (int vx = ax; vx < bx; vx++)
                    {
                        long dx = 2L * x0 + (2 * vx + 1) * vm - 2L * d.CX, dz = 2L * z0 + (2 * vz + 1) * vm - 2L * d.CZ;
                        long r2 = dx * dx + dz * dz;
                        if (r2 < r0 || r2 >= r1) continue;
                        for (int v = lo; v < hi; v++) g.Cells[g.Index(vx, v, vz)] = d.Colour;
                    }
            }
        }
    }
}
