using System;
using System.Collections.Generic;

namespace Hardlight.Gen
{
    // Undercity pass B (BOARD "Undercity pass B: plan", 2026-11-23; city-planning s3, s10; ASSET-100 canon fight street and stack terrace): the
    // Undercity band (x < AvA - 4) as coherent buildings on their own stream. RaidGen draws the rows, the streets, the insertion street and AvA from
    // the layout stream and then calls Build once; nothing here draws from that stream, so x >= AvA never moves for an Undercity change (test M12).
    //
    //   Lots     on the 4 m lattice, 16 to 24 m wide, two deep per row; 25% empty lots and 16 to 24 m yards (never on a map-edge half); every
    //            lot has a base (a 6 to 8 m shop floor, Rust or Ochre; a kerb lot's is 8 m of Slate or Stone, EX-6), a middle of 3 m floors with
    //            windows on 4 m bays at the floor lines, and a top (a 1 m roof slab and a 1 m parapet ring). 12 to 36 m: the cap falls from 36 m
    //            at the west edge to 20 m on the kerb, 24 m beside the mound. No awning slabs, neon bars or roof tanks in the voxels (the views).
    //   Walled   one block, 56 to 68 m, 40 to 52 m tall, in a row not beside the insertion street and not on the map edge; a 20 m gate street
    //            through it, each half 16 m or more, a fused mass 12 to 16 m deep and 2 or 3 floors tall over the gate at the top (voxels in the
    //            halves' chunks, not a Span). It ends 20 m or more short of the kerb, so a kerb lot always stands between it and the avenue.
    //   Mound    one terrace mound against the west edge, in a row beside the insertion street, its front over that street: four 8 m ramp lanes
    //            in a zigzag on the front face (1 m up per 2 m along z, a 4 m landing at each end), each lane's tread behind its
    //            flight, a top plateau 20 m up.
    //   Tower    the corner tower landmark (cyberpunk_tower): one (sometimes two) corner lots beside the insertion street get an 8 m base over
    //            the lot and a 12 x 10 m shaft to 28 to 32 m over the street corner, so the view's kit tower has voxels under it.
    //
    // Integer maths only; the layout record (UndercityLayout) is published on RaidLevel.Under and is not hashed.
    public static partial class UndercityGen
    {
        public const int Stream = 0x0C1D7;   // the Undercity's own stream: seed ^ Stream

        /// <summary>Undercity tunables (a test may pass its own; the shipped district uses Default).</summary>
        public sealed class Tune
        {
            public int EmptyPct = 25, YardPct = 30, LitPct = 30;
            public int HMin = 12, HWest = 36, HKerb = 20, HMound = 24;
            public int WalledLo = 40, WalledHi = 52;
            public int TowerLo = 28, TowerHi = 32, SecondTowerPct = 50;
            // Undercity pass C (city-planning s14): whole kit buildings (UndercityGen.Kit.cs). False builds pass B's tenements, walled block and mound.
            public bool Kit = true;
            public int KitEmptyPct = 20, KitAlleyPct = 45, KitClusterLo = 2, KitClusterHi = 5;
        }
        public static readonly Tune Default = new Tune();

        public const int LotLo = 16, LotHi = 24, Lattice = 4, KerbW = 4, Yard = 16;
        public const int Gate = 20, Lane = 8;

        public static UndercityLayout Build(VoxelGrid g, int v, int seed, List<int[]> rows, int[] streets, int insertSt, int avA, Tune t) =>
            Build(g, v, seed, rows, streets, insertSt, avA, -1, t);

        /// <param name="spine">The skybridge street's z (the market square sits on it; pass C), or -1.</param>
        public static UndercityLayout Build(VoxelGrid g, int v, int seed, List<int[]> rows, int[] streets, int insertSt, int avA, int spine, Tune t)
        {
            t = t ?? Default;
            if (t.Kit) return new KitBuilder(g, v, seed, t).Run(rows, streets, insertSt, avA, spine);
            var b = new Builder(g, v, seed, t);
            return b.Run(rows, streets, insertSt, avA);
        }

        /// <summary>After VaultSites: flags the lots a street vault's door is set in (the views leave them bare).</summary>
        public static void MarkVaultFaces(RaidLevel lv)
        {
            if (lv.Under == null) return;
            foreach (var m in lv.Marks)
            {
                if (m.Kind != MarkKind.Vault || m.X >= lv.AvA) continue;
                foreach (var l in lv.Under.Lots)
                    if (m.X >= l.X - 1 && m.X <= l.X + l.W && m.Z >= l.Z - 1 && m.Z <= l.Z + l.D) l.VaultFace = true;
            }
        }

        sealed class Builder
        {
            readonly VoxelGrid G; readonly int v; readonly Tune T; Rng R;
            UndercityLayout U; int E, rowsN;

            public Builder(VoxelGrid g, int v, int seed, Tune t) { G = g; this.v = v; T = t; R = new Rng(seed ^ Stream); }

            int Range(int lo, int hiEx) => R.Range(lo, hiEx);
            bool Pct(int p) => R.Range(0, 100) < p;
            byte Pick(params byte[] a) => a[R.Range(0, a.Length)];
            int Lat(int lo, int hi) => Lattice * Range(lo / Lattice, hi / Lattice + 1);   // a multiple of 4 in [lo, hi]

            void Box(int x, int y, int z, int w, int h, int d, byte c)
            {
                if (w <= 0 || h <= 0 || d <= 0) return;
                G.FillBox(x * v, 1 + y * v, z * v, (x + w) * v, 1 + (y + h) * v, (z + d) * v, c);
            }

            public UndercityLayout Run(List<int[]> rows, int[] streets, int insertSt, int avA)
            {
                E = avA - KerbW; rowsN = rows.Count;
                U = new UndercityLayout { Stream = Stream, AvA = avA, Kerb = E, InsertSt = insertSt, Streets = streets };
                foreach (var r in rows) U.Rows.Add(new[] { r[0], r[1] });
                int si = Array.IndexOf(streets, insertSt);   // rows si and si + 1 lie beside the insertion street
                int mr = Pct(50) ? si : si + 1;
                var walledRows = new List<int>();
                for (int r = 1; r < rowsN - 1; r++) if (r != si && r != si + 1) walledRows.Add(r);
                int wr = walledRows[Range(0, walledRows.Count)];

                Mound(mr, rows[mr], mr == si ? 1 : -1);
                int blockEnd = Walled(wr, rows[wr]);

                for (int r = 0; r < rowsN; r++)
                {
                    int z0 = rows[r][0], z1 = rows[r][1], mid = (z0 + z1) >> 1;
                    int start = r == mr ? U.Terrace.W + Yard : r == wr ? blockEnd : 0;
                    if (r == mr) U.Yards.Add(new[] { U.Terrace.W, z0, Yard, z1 - z0 });
                    foreach (var hv in z1 - z0 >= 20 ? new[] { new[] { z0, mid, -1 }, new[] { mid, z1, 1 } } : new[] { new[] { z0, z1, 0 } })
                    {
                        bool edge = hv[2] < 0 && hv[0] == 0 || hv[2] > 0 && hv[1] == G.D / v;
                        Half(r, hv[0], hv[1], hv[2], edge, start, mr);
                    }
                }
                foreach (var l in U.Lots) Faces(l);
                Towers(si);
                foreach (var l in U.Lots) TrimParapet(l);
                return U;
            }

            // ---- one half-row of lots from x = start to the kerb
            void Half(int row, int a, int bb, int face, bool edge, int x, int mr)
            {
                while (E - x >= LotLo)
                {
                    int rem = E - x;
                    if (rem < 2 * LotLo) { Lot(row, face, x, a, rem, bb - a, UcLotKind.Kerb, mr); break; }   // the kerb lot (16 to 31 m), never empty
                    int w = Math.Min(Lat(LotLo, LotHi), rem - LotLo);
                    w -= w % Lattice;
                    if (!edge && Pct(T.EmptyPct)) { U.Yards.Add(new[] { x, a, w, bb - a }); x += w; continue; }
                    Lot(row, face, x, a, w, bb - a, UcLotKind.Tenement, mr);
                    x += w;
                    if (!edge && Pct(T.YardPct)) { int y = Lat(Yard, LotHi); if (E - x - y >= LotLo) { U.Yards.Add(new[] { x, a, y, bb - a }); x += y; } }
                }
            }

            int Cap(UcLot l, int mr)
            {
                if (l.Kind == UcLotKind.Kerb) return T.HKerb;
                int xc = l.X + l.W / 2, cap = T.HKerb + (T.HWest - T.HKerb) * Math.Max(0, E - xc) / E;
                if (l.NearMound) cap = Math.Min(cap, T.HMound);
                return Math.Max(T.HMin, cap);
            }

            UcLot Lot(int row, int face, int x, int z, int w, int d, UcLotKind kind, int mr)
            {
                var l = new UcLot { Kind = kind, Row = row, Half = face, X = x, Z = z, W = w, D = d };
                l.NearMound = row == mr && x < U.Terrace.W + Yard + LotHi || Math.Abs(row - mr) == 1 && x < U.Terrace.W;   // its neighbour east of the yard, and the lots facing it across a street
                bool kerb = kind == UcLotKind.Kerb;
                l.Base = kerb ? 8 : Range(6, 9);
                l.BaseInk = kerb ? Pick(Ink.Slate, Ink.Stone) : Pick(Ink.Rust, Ink.Ochre);
                l.WallInk = kerb ? Pick(Ink.Cream, Ink.Slate, Ink.Stone) : Pick(Ink.Cream, Ink.Cream, Ink.Rust, Ink.Ochre);
                if (l.WallInk == l.BaseInk) l.WallInk = Ink.Cream;
                l.RoofInk = kerb ? Ink.Slate : Pick(Ink.Rust, Ink.AwnTeal);   // slum roofs Rust or teal tar (pass A reads Slate as State: no shop frame there)
                int cap = Cap(l, mr), nfMin = (T.HMin - l.Base - 2 + 2) / 3, nfMax = (cap - l.Base - 2) / 3;
                l.Floors = Math.Max(nfMin, nfMax - Range(0, 2));   // its cap or one floor under: the gradient reads
                Draw(l);
                U.Lots.Add(l);
                return l;
            }

            void Draw(UcLot l)
            {
                l.Roof = l.Base + 3 * l.Floors + 1; l.Top = l.Roof + 1;
                Box(l.X, 0, l.Z, l.W, l.Base, l.D, l.BaseInk);
                Box(l.X, l.Base, l.Z, l.W, 3 * l.Floors, l.D, l.WallInk);
                Box(l.X, l.Roof - 1, l.Z, l.W, 1, l.D, l.RoofInk);
                Parapet(l.X, l.Roof, l.Z, l.W, l.D, l.WallInk);
                Windows(l.X, l.Z, l.W, l.D, l.Base, l.Floors);
                l.CrownX = l.X + l.W / 2; l.CrownZ = l.Z + l.D / 2;
            }

            void Parapet(int x, int y, int z, int w, int d, byte c)
            {
                Box(x, y, z, w, 1, 1, c); Box(x, y, z + d - 1, w, 1, 1, c);
                Box(x, y, z, 1, 1, d, c); Box(x + w - 1, y, z, 1, 1, d, c);
            }

            // A parapet cell against a taller wall (a neighbour lot, the walled block, the tower's shaft) goes: a 1 m ledge there reads as a floor to
            // the dressing (a pole board stood on one) and frames nothing.
            void TrimParapet(UcLot l)
            {
                int gy = 1 + l.Roof * v;
                for (int z = l.Z; z < l.Z + l.D; z++)
                    for (int x = l.X; x < l.X + l.W; x++)
                    {
                        if (x != l.X && x != l.X + l.W - 1 && z != l.Z && z != l.Z + l.D - 1) continue;
                        if (G.Get(x * v, gy, z * v) == 0) continue;
                        for (int k = 0; k < 4; k++)
                        {
                            int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), nz = z + (k == 2 ? 1 : k == 3 ? -1 : 0);
                            if (G.Get(nx * v, gy, nz * v) != 0 && G.Get(nx * v, gy + v, nz * v) != 0) { Box(x, l.Roof, z, 1, 1, 1, 0); break; }
                        }
                    }
            }

            // 2 m tall windows a metre over each floor line, 2 m wide on the 4 m bays, on all four faces; LitPct of them lit (the rest stay wall).
            void Windows(int x, int z, int w, int d, int b, int floors)
            {
                for (int f = 0; f < floors; f++)
                {
                    int y = b + 3 * f + 1;
                    for (int u = x + 1; u + 2 <= x + w - 1; u += Lattice)
                    {
                        if (Pct(T.LitPct)) Box(u, y, z, 2, 2, 1, Ink.WinWarm);
                        if (Pct(T.LitPct)) Box(u, y, z + d - 1, 2, 2, 1, Ink.WinWarm);
                    }
                    for (int u = z + 1; u + 2 <= z + d - 1; u += Lattice)
                    {
                        if (Pct(T.LitPct)) Box(x, y, u, 1, 2, 2, Ink.WinWarm);
                        if (Pct(T.LitPct)) Box(x + w - 1, y, u, 1, 2, 2, Ink.WinWarm);
                    }
                }
            }

            // Open faces from the voxels: at 1 m up, the cells just outside the face are mostly air.
            void Faces(UcLot l)
            {
                int D = G.D / v;
                for (int k = 0; k < 4; k++)
                {
                    int open = 0, n = 0;
                    if (k < 2)
                    {
                        int ox = k == 0 ? l.X + l.W : l.X - 1;
                        if (ox < 0) continue;
                        for (int z = l.Z; z < l.Z + l.D; z++, n++) if (G.Get(ox * v, 1 + v, z * v) == 0) open++;
                    }
                    else
                    {
                        int oz = k == 2 ? l.Z + l.D : l.Z - 1;
                        if (oz < 0 || oz >= D) continue;
                        for (int x = l.X; x < l.X + l.W; x++, n++) if (G.Get(x * v, 1 + v, oz * v) == 0) open++;
                        bool street = false;
                        foreach (int s in U.Streets) if (oz >= s && oz < s + RaidGen.St) street = true;
                        if (street) l.StreetFaces |= 1 << k;
                    }
                    if (n > 0 && 2 * open > n) l.Faces |= 1 << k;
                }
                l.Corner = (l.Faces & 3) != 0 && (l.Faces & 12) != 0;
            }

            // ---- the walled block: returns the x where the row's lots start again (the block's east end)
            int Walled(int row, int[] rz)
            {
                int z0 = rz[0], z1 = rz[1], d = z1 - z0;
                int w1 = Lat(LotLo, LotHi), w2 = Lat(LotLo, LotHi);
                int maxLen = E - 20;                                         // a kerb lot of 20 m or more stays between it and the avenue
                while (w1 + Gate + w2 > maxLen && (w1 > LotLo || w2 > LotLo)) { if (w1 >= w2) w1 -= Lattice; else w2 -= Lattice; }
                if (w1 + Gate + w2 < 56 && w1 + Gate + w2 + Lattice <= maxLen) w2 += Lattice;   // 56 m or more where the band allows
                int b = Range(6, 9), nfLo = (T.WalledLo - b - 2 + 2) / 3, nfHi = (T.WalledHi - b - 2) / 3;
                int nf = Range(nfLo, nfHi + 1);
                byte baseInk = Pick(Ink.Rust, Ink.Ochre), wall = Pick(Ink.Cream, Ink.Ochre, Ink.Rust), roof = Pick(Ink.Rust, Ink.AwnTeal);
                if (wall == baseInk) wall = Ink.Cream;
                var W = new UcWalled { Row = row, X = 0, Z = z0, W = w1 + Gate + w2, D = d, GateX = w1, GateW = Gate };
                W.West = new UcLot { Kind = UcLotKind.WalledHalf, Row = row, X = 0, Z = z0, W = w1, D = d, Base = b, Floors = nf, BaseInk = baseInk, WallInk = wall, RoofInk = roof };
                W.East = new UcLot { Kind = UcLotKind.WalledHalf, Row = row, X = w1 + Gate, Z = z0, W = w2, D = d, Base = b, Floors = nf, BaseInk = baseInk, WallInk = wall, RoofInk = roof };
                Draw(W.West); Draw(W.East);
                U.Lots.Add(W.West); U.Lots.Add(W.East);
                // the fused mass over the gate: 12 to 16 m deep in the row's middle, 2 or 3 floors tall, its top the halves' roof course
                int md = Lat(12, 16), mf = Range(2, 4);
                W.MassD = md; W.MassZ = z0 + (d - md) / 2; W.MassY0 = b + 3 * (nf - mf); W.MassY1 = b + 3 * nf + 1;
                Box(w1, W.MassY0, W.MassZ, Gate, 3 * mf, md, wall);
                Box(w1, W.MassY1 - 1, W.MassZ, Gate, 1, md, roof);
                Box(w1, W.MassY1, W.MassZ, Gate, 1, 1, wall); Box(w1, W.MassY1, W.MassZ + md - 1, Gate, 1, 1, wall);
                for (int f = 0; f < mf; f++)
                    for (int u = w1 + 1; u + 2 <= w1 + Gate - 1; u += Lattice)
                    {
                        if (Pct(T.LitPct)) Box(u, W.MassY0 + 3 * f + 1, W.MassZ, 2, 2, 1, Ink.WinWarm);
                        if (Pct(T.LitPct)) Box(u, W.MassY0 + 3 * f + 1, W.MassZ + md - 1, 2, 2, 1, Ink.WinWarm);
                    }
                W.Roof = W.West.Roof; W.Top = W.West.Top;
                U.Walled = W;
                return W.W;
            }

            // ---- the terrace mound
            int tz0, tdz, tFront;
            // A box on the mound in front-relative depth: u from the front face (the street side) into the row.
            void BoxU(int x, int w, int u0, int u1, int y, int h, byte c)
            {
                if (u1 <= u0) return;
                int z = tFront < 0 ? tz0 + u0 : tz0 + tdz - u1;
                Box(x, y, z, w, h, u1 - u0, c);
            }
            int ZOf(int u0, int u1) => tFront < 0 ? tz0 + u0 : tz0 + tdz - u1;

            public const int Landing = 4;   // a flat 4 m landing at each end of a flight, so a 5 x 5 m walker turns from one lane into the next

            void Mound(int row, int[] rz, int front)
            {
                tz0 = rz[0]; tdz = rz[1] - rz[0]; tFront = front;
                const int K = 4, t = 5;                                                // four terraces 5 m apart, the top 20 m up (ramp path about 80 m, under 90)
                int P = Lat(8, 16), Wm = K * Lane + P, F = 2 * t + 2 * Landing;        // F: the flight zone's depth from the front face
                var M = new UcTerrace { Row = row, X = 0, Z = tz0, W = Wm, D = tdz, Front = front, Steps = K, Rise = t, TopY = K * t, PlateauW = P };
                byte body = Ink.Ochre, ramp = Ink.Pave;
                BoxU(0, P, 0, tdz, 0, K * t, body);                                   // the top plateau
                for (int j = 1; j <= K; j++)
                {
                    int lx = Wm - Lane * j, hj = j * t, h0 = (j - 1) * t;
                    bool up = (j & 1) == 1;                                            // odd lanes rise into the row, even lanes back toward the front
                    int tu = up ? F : F + 2 * t;                                       // an even lane's tread starts behind a second flight from its back landing
                    BoxU(lx, Lane, tu, tdz, 0, hj, body);                              // the lane's tread, behind its flight
                    if (!up)
                    {
                        for (int i = 0; i < t; i++) BoxU(lx, Lane, F + 2 * i, F + 2 * i + 2, 0, h0 + i + 1, ramp);
                        M.Ramps.Add(new UcRamp { X = lx, W = Lane, Z = ZOf(F, F + 2 * t), L = 2 * t, Y0 = h0, Y1 = hj, Dir = -front });
                    }
                    BoxU(lx, Lane, up ? 0 : F - Landing, up ? Landing : F, 0, h0, ramp);   // bottom landing (lane 1's is the street)
                    BoxU(lx, Lane, up ? F - Landing : 0, up ? F : Landing, 0, hj, ramp);   // top landing
                    for (int i = 0; i < t; i++)
                    {
                        int u0 = up ? Landing + 2 * i : F - Landing - 2 - 2 * i;
                        BoxU(lx, Lane, u0, u0 + 2, 0, h0 + i + 1, ramp);
                    }
                    int rise = up ? -front : front;                                     // +u runs toward -front in z
                    M.Ramps.Add(new UcRamp { X = lx, W = Lane, Z = ZOf(Landing, Landing + 2 * t), L = 2 * t, Y0 = h0, Y1 = hj, Dir = rise });
                    int tzz = ZOf(tu, tdz);
                    if (j < K) M.Treads.Add(new UcTread { X = lx, Z = tzz, W = Lane, D = tdz - tu, Y = hj, SX = lx, SZ = tzz, SW = Lane, SD = tdz - tu });
                    else M.Treads.Add(new UcTread { X = 0, Z = tzz, W = P + Lane, D = tdz - tu, Y = hj, SX = lx, SZ = tzz, SW = Lane, SD = tdz - tu });
                }
                // shacks on the plateau's back, 2 m in from every edge and off the top's clear strip (lane 4); the water tower behind them
                int sw = Math.Min(P - 4, 6);
                for (int u = F + 2; u + 4 <= tdz - 10;)
                {
                    int sd = Range(4, 7), sh = Range(3, 7);
                    if (u + sd > tdz - 10) break;
                    byte c = Pick(Ink.Rust, Ink.Ochre, Ink.Cream);
                    BoxU(2, sw, u, u + sd, K * t, sh, c);
                    M.Shacks.Add(new[] { 2, ZOf(u, u + sd), sw, sd, sh });
                    u += sd + Range(2, 5);
                }
                M.TowerX = P / 2; M.TowerZ = ZOf(tdz - 6, tdz - 5);
                U.Terrace = M;
            }

            // ---- the corner tower landmark: a corner lot beside the insertion street (the row across from the mound), facing that street
            void Towers(int si)
            {
                int ins = U.InsertSt, placed = 0; UcLot first = null;
                for (int pass = 0; pass < 3 && placed < 2; pass++)
                {
                    if (pass == 1 && first != null) continue;                        // pass 1: no corner on the insertion street, any street corner
                    if (pass == 2 && !Pct(T.SecondTowerPct)) break;
                    var c = new List<UcLot>();
                    foreach (var l in U.Lots)
                    {
                        if (l.Kind != UcLotKind.Tenement || !l.Corner || l.W < LotLo || l.D < 14 || l.NearMound || l.StreetFaces == 0) continue;
                        bool onIns = (l.StreetFaces & 4) != 0 && l.Z + l.D == ins || (l.StreetFaces & 8) != 0 && l.Z == ins + RaidGen.St;
                        if (pass == 0 && !onIns) continue;
                        if (pass == 2 && (first == null || Math.Abs(l.X - first.X) + Math.Abs(l.Z - first.Z) < 60)) continue;
                        c.Add(l);
                    }
                    if (c.Count == 0) continue;
                    var tl = c[Range(0, c.Count)];
                    Tower(tl);
                    if (first == null) first = tl;
                    placed++;
                }
            }

            void Tower(UcLot l)
            {
                Box(l.X, 0, l.Z, l.W, l.Top, l.D, 0);                                    // clear the tenement drawn there
                l.Kind = UcLotKind.Tower; l.Base = 8; l.Floors = 0;
                l.BaseInk = Pick(Ink.Rust, Ink.Ochre); l.WallInk = Pick(Ink.Cream, Ink.Ochre); l.RoofInk = Ink.Slate;
                if (l.WallInk == l.BaseInk) l.WallInk = Ink.Cream;
                Box(l.X, 0, l.Z, l.W, l.Base, l.D, l.BaseInk);
                Box(l.X, l.Base, l.Z, l.W, 1, l.D, l.RoofInk);
                l.Roof = l.Base + 1; l.Top = l.Roof + 1;
                Parapet(l.X, l.Roof, l.Z, l.W, l.D, l.BaseInk);
                // the shaft (12 x 10 m: cyberpunk_tower's 10 x 8.5 m footprint at 1.2) over the corner where the open x face meets the street face
                int sw = 12, sd = 10;
                bool east = (l.Faces & 1) != 0, south = l.Z == U.InsertSt + RaidGen.St || (l.StreetFaces & 8) != 0 && l.Z + l.D != U.InsertSt;
                l.ShaftW = sw; l.ShaftD = Math.Min(sd, l.D - 2);
                l.ShaftX = east ? l.X + l.W - sw : l.X; l.ShaftZ = south ? l.Z : l.Z + l.D - l.ShaftD;
                int floors = (Range(T.TowerLo, T.TowerHi + 1) - l.Base - 2) / 3;
                l.ShaftTop = l.Base + 3 * floors + 2;
                Box(l.ShaftX, l.Base, l.ShaftZ, sw, 3 * floors, l.ShaftD, l.WallInk);
                Box(l.ShaftX, l.Base + 3 * floors, l.ShaftZ, sw, 1, l.ShaftD, l.RoofInk);
                Parapet(l.ShaftX, l.Base + 3 * floors + 1, l.ShaftZ, sw, l.ShaftD, l.WallInk);
                Windows(l.ShaftX, l.ShaftZ, sw, l.ShaftD, l.Base, floors);
                l.CrownX = l.ShaftX + sw / 2; l.CrownZ = l.ShaftZ + l.ShaftD / 2;
            }
        }
    }
}
