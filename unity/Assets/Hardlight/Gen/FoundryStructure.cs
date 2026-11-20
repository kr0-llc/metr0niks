using System;
using System.Collections.Generic;

namespace Hardlight.Gen
{
    // The Foundry Belt's structure pass (design/city-planning.md section 13, Foundry kit slice 4a): the S pieces the kit asks of the
    // generator, written as voxels after section 12's layout and the mission layout, on their own stream, so every section 12 rect,
    // mark, mission spot and layout draw is decided first and stays as it was (K2). District carves them into plain blocks: they block
    // sight, break and fall by today's rules. In order: housing H1 to H6 (tenements and workshop blocks), fillers (yard walls, fences,
    // closed yard gates), the conveyor bridge, then roof cover (flue stacks on halls; tanks, shacks and plant on housing).
    // Integer maths and SplitMix64 draws only; every number is a DistrictProfile field.
    public static class FoundryStructure
    {
        // The stream: the seed folded with its own constants (the layout uses seed * 31 + 7, the mission seed * 0x2545F491 + 0x5173).
        public static Rng StreamFor(int seed) => new Rng(unchecked(seed * 0x3C6EF35F + 0x1B873593));

        public static void Build(FoundryLevel f, int seed, List<Rect2> keep, List<Rect2> plazas)
        {
            var s = new S(f, seed, keep, plazas);
            s.PlaceHousing();
            s.PlaceFillers();
            s.PlaceBridge();
            s.PlaceRoofCover();
            f.StructureDraws = s.Draws;
        }

        // Every housing keep-out of section 13 Housing ("None enters a zone (H6 the one exception), street, plaza, lane, rail band, compound,
        // the 63-90 m band, a perch's 8 m ring or a chimney's fall footprint"), plus section 12's pads and fixtures. Zones apart (H6 skips them).
        public static List<Rect2> HousingKeep(FoundryLevel f)
        {
            var p = f.Profile; var o = new List<Rect2>();
            foreach (var st in p.Streets) o.Add(st.Area);
            o.AddRange(p.StopPlaza);
            o.AddRange(LaneBand(p));
            o.AddRange(FoundryGen.RailBand(p));
            for (int i = 0; i < p.SiteAnchors.Length; i++) o.Add(p.SiteAnchors[i].Grow(p.SiteJitter[i]));
            o.Add(p.InsertPad); o.Add(p.Depot); o.Add(p.Dock); o.Add(p.Pickup.Grow(p.PlazaKeyGap)); o.Add(p.YardApron);
            o.Add(p.PodPad); o.Add(p.PodPadB); o.Add(p.Cache); o.Add(p.ScaleHouse); o.Add(p.Gallery); o.Add(p.Spire); o.Add(p.PipeRack); o.Add(p.FreightCar);
            o.Add(f.Tunnel.Grow(p.KeepM)); o.Add(TunnelApproach(f));
            foreach (var pa in p.PerchAt) o.Add(Deck(p, pa).Grow(p.CoverMarkM));
            foreach (var pa in p.BPerchAt) o.Add(Deck(p, pa).Grow(p.CoverMarkM));
            o.Add(f.ChimneyFall);
            return o;
        }

        // The Convoy lane band of both branches, as MissionSites draws it (lane half width plus a mech's half footprint).
        public static List<Rect2> LaneBand(DistrictProfile p)
        {
            var o = new List<Rect2>(); int lh = p.ConvoyLaneW / 2 + p.WalkFoot;
            foreach (var q in new[] { p.ConvoyRoute, FoundryGen.BranchB(p) })
                for (int k = 0; k + 1 < q.Length; k++)
                    o.Add(new Rect2(Math.Min(q[k][0], q[k + 1][0]) - lh, Math.Min(q[k][1], q[k + 1][1]) - lh, Math.Max(q[k][0], q[k + 1][0]) + lh + 1, Math.Max(q[k][1], q[k + 1][1]) + lh + 1));
            return o;
        }

        public static Rect2 TunnelApproach(FoundryLevel f) => new Rect2(f.Profile.TunnelPortal[0], f.Tunnel.Z0, f.Profile.Streets[5].Area.X0, f.Tunnel.Z1);
        static Rect2 Deck(DistrictProfile p, int[] pa) => new Rect2(pa[0] - p.PerchDeck / 2, pa[1] - p.PerchDeck / 2, pa[0] + p.PerchDeck / 2, pa[1] + p.PerchDeck / 2);

        // True when the rect reaches into the slag yard's band (BandOuter from T): F9 keeps props off it, section 13 keeps housing off it.
        public static bool InBand(DistrictProfile p, Rect2 r)
        {
            long dx = Math.Max(0, Math.Max(r.X0 - p.T[0], p.T[0] - (r.X1 - 1))), dz = Math.Max(0, Math.Max(r.Z0 - p.T[1], p.T[1] - (r.Z1 - 1)));
            return dx * dx + dz * dz < (long)p.BandOuter * p.BandOuter;
        }

        // The filler stacks FoundryGen fills the strip north of the scrap yard with (StackX x FillerZ): a housing lot over one clears it.
        public static List<Rect2> FillerStacks(DistrictProfile p)
        {
            var o = new List<Rect2>();
            foreach (int sz in p.FillerZ) foreach (int sx in p.StackX) o.Add(new Rect2(sx, sz, sx + p.StackW, sz + p.StackD));
            return o;
        }

        // The tall things K8 measures housing against: the stack and the four towers, centre (x, z) and height, read off the grid.
        public static List<int[]> Tall(FoundryLevel f)
        {
            var p = f.Profile; var g = f.Level.Grid; var o = new List<int[]>();
            o.Add(new[] { p.Stack.CX, p.Stack.CZ, TopM(g, p.Stack.CX, p.Stack.CZ) });
            foreach (int tx in p.TowerX) foreach (int tz in p.TowerZ) o.Add(new[] { tx, tz, TopM(g, tx, tz) });
            return o;
        }

        // The highest solid metre of column (x, z) in metres (0: the street).
        public static int TopM(VoxelGrid g, int x, int z)
        {
            int v = (int)g.VoxPerM, xx = x * v, zz = z * v;
            if (!g.InBounds(xx, 0, zz)) return 0;
            int y = g.H - 1;
            while (y > 0 && g.Get(xx, y, zz) == 0) y--;
            return y / v;
        }

        // Sight lines no S cover may cross (section 13 Readability rule 3): each SniperSpot to branch B's west road lane, each Perch and Turret
        // to the terminal and 40 m out from it towards the mark. (x, y, z) pairs in metres.
        public static List<double[]> SightLines(FoundryLevel f)
        {
            var p = f.Profile; var o = new List<double[]>(); int tx = p.T[0], tz = p.T[1], laneX = p.ConvoyBranchB[1][0];
            int z0 = Math.Min(p.ConvoyBranchB[1][1], p.ConvoyBranchB[2][1]), z1 = Math.Max(p.ConvoyBranchB[1][1], p.ConvoyBranchB[2][1]);
            foreach (var m in f.Level.Marks)
            {
                if (m.Kind == MarkKind.SniperSpot)
                    for (int z = z0; z <= z1; z += 8) o.Add(new double[] { m.X + 0.5, m.Y + 3.5, m.Z + 0.5, laneX + 0.5, 2.5, z + 0.5 });
                else if (m.Kind == MarkKind.Perch || m.Kind == MarkKind.Turret)
                {
                    double d = Math.Sqrt((double)(m.X - tx) * (m.X - tx) + (double)(m.Z - tz) * (m.Z - tz));
                    o.Add(new double[] { m.X + 0.5, m.Y + 3.5, m.Z + 0.5, tx + 0.5, 2.5, tz + 0.5 });
                    if (d > 1) o.Add(new double[] { m.X + 0.5, m.Y + 3.5, m.Z + 0.5, tx + (m.X - tx) * 40.0 / d + 0.5, 2.5, tz + (m.Z - tz) * 40.0 / d + 0.5 });
                }
            }
            return o;
        }

        // K8's skyline lines: from five points on the run's centreline (eye 8.5 m up, x 150 to 550) to a metre over the stack, each tower and
        // the uplink tower, stopping at the target's rim (x, y, z pairs in metres). Roof cover stays off them, so the structure hides none.
        public static List<double[]> SkyLines(FoundryLevel f)
        {
            var p = f.Profile; var g = f.Level.Grid; var tall = Tall(f); var o = new List<double[]>(); int runZ = p.Streets[0].Area.CZ;
            var targets = new List<double[]> { new double[] { tall[0][0] + 0.5, tall[0][2] + 1, tall[0][1] + 0.5, p.Stack.W / 2 + 1 } };
            for (int i = 1; i < tall.Count; i++) targets.Add(new double[] { tall[i][0] + 0.5, tall[i][2] + 1, tall[i][1] + 0.5, p.TowerDHi / 2 + 1 });
            targets.Add(new double[] { p.Spire.CX + 0.5, TopM(g, p.Spire.CX, p.Spire.CZ) + 1, p.Spire.CZ + 0.5, p.UplinkW / 2 + 2 });
            foreach (var t in targets)
                for (int k = 0; k < 5; k++)
                {
                    double x = 150 + 100 * k + 0.5, y = 8.5, z = runZ + 0.5, dx = t[0] - x, dy = t[1] - y, dz = t[2] - z, k1 = 1 - t[3] / Math.Sqrt(dx * dx + dz * dz);
                    o.Add(new[] { x, y, z, x + dx * k1, y + dy * k1, z + dz * k1 });
                }
            return o;
        }

        // True when the segment passes through the box [r] x [y0, y1) (sampled every quarter metre).
        public static bool Crosses(double[] s, Rect2 r, int y0, int y1)
        {
            double dx = s[3] - s[0], dy = s[4] - s[1], dz = s[5] - s[2], len = Math.Sqrt(dx * dx + dy * dy + dz * dz);
            int n = Math.Max(1, (int)Math.Ceiling(len * 4));
            for (int i = 0; i <= n; i++)
            {
                double t = (double)i / n, x = s[0] + dx * t, y = s[1] + dy * t, z = s[2] + dz * t;
                if (x >= r.X0 && x < r.X1 && z >= r.Z0 && z < r.Z1 && y >= y0 && y < y1) return true;
            }
            return false;
        }

        sealed class S
        {
            readonly FoundryLevel f; readonly DistrictProfile p; readonly VoxelGrid g; readonly int v;
            readonly List<Rect2> keep, plazas, hKeep, stacks, built = new List<Rect2>();
            readonly List<double[]> sight;
            readonly List<int[]> tall;
            Rng R; public int Draws;

            public S(FoundryLevel f, int seed, List<Rect2> keep, List<Rect2> plazas)
            {
                this.f = f; p = f.Profile; g = f.Level.Grid; v = (int)g.VoxPerM; this.keep = keep; this.plazas = plazas;
                R = StreamFor(seed);
                hKeep = HousingKeep(f); stacks = FillerStacks(p); sight = SightLines(f); sight.AddRange(SkyLines(f)); tall = Tall(f);
            }

            int Range(int lo, int hiIncl) { Draws++; return R.Range(lo, hiIncl + 1); }
            bool Pct(int pc) { Draws++; return R.Range(0, 100) < pc; }

            void Box(int x, int y, int z, int w, int h, int d, byte c) => g.FillBox(x * v, 1 + y * v, z * v, (x + w) * v, 1 + (y + h) * v, (z + d) * v, c);
            void Box(Rect2 r, int y, int h, byte c) => Box(r.X0, y, r.Z0, r.W, h, r.D, c);

            bool NearMark(Rect2 r, int m) { foreach (var k in f.Level.Marks) if (r.Grow(m).Contains(k.X, k.Z)) return true; return false; }
            bool NearAmbush(Rect2 r, int m) { foreach (var k in f.Level.Marks) if (k.Kind == MarkKind.Ambush && r.Grow(m).Contains(k.X, k.Z)) return true; return false; }
            static bool Hits(List<Rect2> list, Rect2 r) { foreach (var k in list) if (k.Overlaps(r)) return true; return false; }

            // Any solid cell in rows 1 .. up over the rect (metres), the cells of the given rects excepted.
            bool Solid(Rect2 r, int up, List<Rect2> except = null)
            {
                for (int z = r.Z0; z < r.Z1; z++)
                    for (int x = r.X0; x < r.X1; x++)
                    {
                        if (except != null) { bool skip = false; foreach (var e in except) if (e.Contains(x, z)) { skip = true; break; } if (skip) continue; }
                        for (int y = 1; y <= up * v; y++) if (g.Get(x * v, y, z * v) != 0) return true;
                    }
                return false;
            }

            // Half the height of the lowest stack or tower within SkylineR of the rect (K8), or the cap given.
            int SkyCap(Rect2 r, int cap)
            {
                foreach (var t in tall)
                {
                    long dx = Math.Max(0, Math.Max(r.X0 - t[0], t[0] - (r.X1 - 1))), dz = Math.Max(0, Math.Max(r.Z0 - t[1], t[1] - (r.Z1 - 1)));
                    if (dx * dx + dz * dz <= (long)p.SkylineR * p.SkylineR) cap = Math.Min(cap, t[2] / 2);
                }
                return cap;
            }

            // ---- housing (section 13 Housing; K8, K9)

            public void PlaceHousing()
            {
                for (int i = 0; i < p.HousingAt.Length; i++) PlaceRect(i);
                PlaceH6();
            }

            // Lots packed along the rect's long side on the 4 m lattice: a drawn length, then the rect's gap; a lot that touches a mark, a
            // keep-out, the band or anything standing (a filler stack it may clear aside) slides one lattice step and the step is held open.
            void PlaceRect(int i)
            {
                var r = p.HousingAt[i]; bool alongX = r.W >= r.D, ten = p.HousingTenement[i]; int L = p.Lattice;
                int a0 = alongX ? r.X0 : r.Z0, a1 = alongX ? r.X1 : r.Z1, lo = p.HousingLotLo[i], hi = p.HousingLotHi[i], gap = p.HousingGap[i];
                int prevFloors = -1; byte prevMass = 0;
                for (int a = a0; a + lo <= a1;)
                {
                    int len = Math.Min(L * Range(lo / L, hi / L), a1 - a), rem = a1 - a;
                    if (rem - len < lo + gap) len = rem <= hi ? rem : Math.Max(lo, rem - lo - gap);   // the tail joins this lot, or leaves room for one more
                    Rect2 Lot(int n) => alongX ? new Rect2(a, r.Z0, a + n, r.Z1) : new Rect2(r.X0, a, r.X1, a + n);
                    while (len > lo && !LotFree(Lot(len))) len -= L;              // a mark ahead: a shorter lot before it
                    var lot = Lot(len);
                    if (!LotFree(lot) || !PutBlock(lot, i + 1, ten ? HousingKind.Tenement : HousingKind.Workshop, ref prevFloors, ref prevMass, -1)) { a += L; continue; }
                    a += len + gap;
                }
                Hold(i, alongX, a0, a1, lo, gap);
            }

            // K6's forced gaps: every lattice strip of rect i no block stands on that a mark, a keep-out or something standing takes, and every
            // run of free strips too short for a lot; a free run of at most the rect's gap between two blocks is an alley, not held.
            void Hold(int i, bool alongX, int a0, int a1, int lo, int gap)
            {
                var r = p.HousingAt[i]; int L = p.Lattice;
                Rect2 Strip(int a, int n) => alongX ? new Rect2(a, r.Z0, a + n, r.Z1) : new Rect2(r.X0, a, r.X1, a + n);
                bool Built(int a) => f.Housing.Exists(h => h.H == i + 1 && h.Rect.Overlaps(Strip(a, L)));
                var state = new int[(a1 - a0) / L];                           // 1 built, 2 taken, 0 free
                for (int k = 0; k < state.Length; k++) { int a = a0 + k * L; state[k] = Built(a) ? 1 : !LotFree(Strip(a, L)) ? 2 : 0; }
                for (int k = 0; k < state.Length;)
                {
                    if (state[k] == 1) { k++; continue; }
                    int e = k; while (e < state.Length && state[e] != 1) e++;
                    bool bounded = k > 0 && e < state.Length;
                    for (int u = k; u < e; u++)
                    {
                        if (state[u] == 0) { int fe = u; while (fe < e && state[fe] == 0) fe++; int run = (fe - u) * L;
                            bool alley = bounded && fe - k == e - k && u == k && run <= gap;
                            if (!alley && run < lo) for (int w = u; w < fe; w++) f.HousingHeld.Add(Strip(a0 + w * L, L));
                            u = fe - 1; }
                        else f.HousingHeld.Add(Strip(a0 + u * L, L));
                    }
                    k = e;
                }
            }

            bool LotFree(Rect2 lot)
            {
                if (!lot.Inside(p.L, p.D) || Hits(hKeep, lot) || InBand(p, lot) || NearMark(lot, p.HousingMarkM)) return false;
                foreach (var z in p.Zones) if (z.Area.Overlaps(lot)) return false;
                foreach (var s in stacks) if (s.Overlaps(lot) && NearAmbush(s, p.WalkFoot + p.AmbushCoverR)) return false;   // its cover stays
                return !Solid(lot, p.H, stacks);
            }

            // Draws floors and mass (stepping off the previous lot's), caps the height (TenCap / ShopCap, K8's skyline, or the given
            // height for H6), clears the filler stacks it stands on and writes the block. False when no floor fits.
            bool PutBlock(Rect2 lot, int h, HousingKind kind, ref int prevFloors, ref byte prevMass, int height)
            {
                bool ten = kind == HousingKind.Tenement; int fl = p.HousingFloor;
                int bas = ten ? p.TenBase : p.ShopBase, top = ten ? p.TenTop : p.ShopTop;
                int lo = ten ? p.TenFloorLo : p.ShopFloorLo, hi = ten ? p.TenFloorHi : p.ShopFloorHi;
                int cap = SkyCap(lot, height > 0 ? height : ten ? p.TenCap : p.ShopCap);
                int fit = height > 0 ? (cap - bas - top) / fl : Math.Min(hi, (cap - bas - top) / fl);   // H6 stands as tall as its neighbour allows
                byte[] masses = ten ? new[] { Ink.Rust, Ink.Ochre, Ink.AwnTeal } : new[] { Ink.Ochre, Ink.Rust };
                int floors = Range(lo, Math.Max(lo, hi)); byte mass = masses[Range(0, masses.Length - 1)];
                if (fit < Math.Max(lo, p.HousingMinFloors) && !(height > 0 && fit >= p.HousingMinFloors)) return false;
                if (height > 0) floors = fit;                                   // H6: the floors its roof holds, the top band takes the rest
                else
                {
                    if (floors > fit) floors = lo + (floors - lo) % (fit - lo + 1);
                    if (floors == prevFloors && fit > lo) floors = floors == fit ? lo : floors + 1;
                }
                if (mass == prevMass) mass = masses[(Array.IndexOf(masses, mass) + 1) % masses.Length];
                int hgt = height > 0 ? Math.Min(height, cap) : bas + floors * fl + top;
                if (hgt < bas + floors * fl + Math.Min(top, 1)) return false;
                foreach (var s in stacks) if (s.Overlaps(lot)) g.FillBox(s.X0 * v, 1, s.Z0 * v, s.X1 * v, 1 + p.StackHHi * v, s.Z1 * v, 0);
                Box(lot, 0, hgt, mass);
                Box(lot, bas - 1, 1, Ink.Slate);                                // the base's top course (the shopfront line)
                Box(lot, hgt - 1, 1, ten ? Ink.Slate : Ink.Rust);               // the top band's cap course
                f.Housing.Add(new Housing { Rect = lot, Kind = kind, H = h, Floors = floors, Height = hgt, Mass = mass });
                built.Add(lot); prevFloors = floors; prevMass = mass;
                return true;
            }

            // H6: a workshop block in a canyon slot the generator left empty, where HallFree still passes, a canyon (CanyonLo) off its
            // neighbours, at the neighbour hall's roof minus H6Below; never a hall.
            void PlaceH6()
            {
                var ca = p.CanyonArea; var rows = new SortedDictionary<int, List<int>>();
                for (int i = 0; i < f.Halls.Count; i++) { var h = f.Halls[i]; if (!ca.Contains(h.X0, h.Z0)) continue; if (!rows.ContainsKey(h.Z0)) rows[h.Z0] = new List<int>(); rows[h.Z0].Add(i); }
                int L = p.Lattice, pf = -1; byte pm = 0;
                foreach (var row in rows.Values)
                {
                    row.Sort((u, w) => f.Halls[u].X0.CompareTo(f.Halls[w].X0));
                    var z = f.Halls[row[0]];
                    for (int k = 0; k <= row.Count; k++)
                    {
                        int s0 = k == 0 ? ca.X0 : f.Halls[row[k - 1]].X1 + p.CanyonLo, s1 = k == row.Count ? ca.X1 : f.Halls[row[k]].X0 - p.CanyonLo;
                        s0 = (s0 + L - 1) / L * L; s1 = s1 / L * L;
                        Rect2 best = default; int bw = 0;
                        for (int x0 = s0; x0 + p.H6WMin <= s1; x0 += L)
                            for (int x1 = s1; x1 - x0 >= Math.Max(p.H6WMin, bw + 1); x1 -= L)
                            {
                                var c = new Rect2(x0, z.Z0, x1, z.Z1);
                                if (HallFree(c) && !NearMark(c, p.HousingMarkM) && !Solid(c, p.H)) { best = c; bw = c.W; break; }
                            }
                        if (bw == 0) continue;
                        int nb = k == 0 ? row[0] : k == row.Count ? row[k - 1] : (best.X0 - f.Halls[row[k - 1]].X1 <= f.Halls[row[k]].X0 - best.X1 ? row[k - 1] : row[k]);
                        var n = f.Halls[nb];
                        int roof = TopM(g, n.X0 + 1, n.Z1 - 1);                      // a flat cell: the last tooth stops short of the north edge
                        PutBlock(best, 6, HousingKind.Workshop, ref pf, ref pm, roof - p.H6Below);
                    }
                }
            }

            bool HallFree(Rect2 r)
            {
                foreach (var k in plazas) if (k.Overlaps(r)) return false;
                var gr = r.Grow(p.HallMargin);
                foreach (var k in keep) if (k.Overlaps(gr)) return false;
                return gr.Inside(p.L, p.D);
            }

            // ---- fillers (section 13 Street wall and fillers; K6, K14)

            public void PlaceFillers()
            {
                var fk = FillerKeep();
                // the cooling towers' zone edges (no street runs along them): fence
                var ct = p.Zones[4].Area;
                Run(fk, FillerKind.Fence, ct.X0, ct.Z0, ct.X1, ct.Z0 + p.FillerT, true);
                Run(fk, FillerKind.Fence, ct.X0, ct.Z1 - p.FillerT, ct.X1, ct.Z1, true);
                Run(fk, FillerKind.Fence, ct.X0, ct.Z0 + p.FillerT, ct.X0 + p.FillerT, ct.Z1 - p.FillerT, false);
                Run(fk, FillerKind.Fence, ct.X1 - p.FillerT, ct.Z0 + p.FillerT, ct.X1, ct.Z1 - p.FillerT, false);
                // the spur's south side, along its first leg
                var leg = FoundryGen.RailBand(p)[0];
                Run(fk, FillerKind.Fence, Math.Max(0, leg.X0), leg.Z0 - p.FillerT, leg.X1, leg.Z0, true);
                // housing backs: a yard wall with one closed yard gate, where the rect has a block
                for (int i = 0; i < p.HousingAt.Length; i++)
                {
                    if (!f.Housing.Exists(h => h.H == i + 1)) continue;
                    var r = p.HousingAt[i]; int t = p.FillerT; Rect2 w;
                    switch (p.HousingBack[i])
                    {
                        case 0: w = new Rect2(r.X0 - t, r.Z0, r.X0, r.Z1); break;
                        case 1: w = new Rect2(r.X1, r.Z0, r.X1 + t, r.Z1); break;
                        case 2: w = new Rect2(r.X0, r.Z0 - t, r.X1, r.Z0); break;
                        default: w = new Rect2(r.X0, r.Z1, r.X1, r.Z1 + t); break;
                    }
                    if (!w.Inside(p.L, p.D)) continue;
                    bool ax = w.W > w.D; int len = ax ? w.W : w.D, mid = (ax ? w.X0 : w.Z0) + (len - p.GateW) / 2 / p.Lattice * p.Lattice;
                    var gate = ax ? new Rect2(mid, w.Z0, mid + p.GateW, w.Z1) : new Rect2(w.X0, mid, w.X1, mid + p.GateW);
                    bool gated = Put(fk, FillerKind.YardGate, gate, p.GateH, p.HousingMarkM);
                    Run(fk, FillerKind.YardWall, w.X0, w.Z0, w.X1, w.Z1, ax, gated ? gate : default);
                }
                // H2's 4 m gaps between its lots, closed by a yard wall at each end
                var h2 = f.Housing.FindAll(h => h.H == 2); h2.Sort((u, w) => u.Rect.Z0.CompareTo(w.Rect.Z0));
                for (int k = 0; k + 1 < h2.Count; k++)
                {
                    int z0 = h2[k].Rect.Z1, z1 = h2[k + 1].Rect.Z0; var r = p.HousingAt[1];
                    if (z1 - z0 != p.HousingGap[1]) continue;
                    Put(fk, FillerKind.YardWall, new Rect2(r.X0, z0, r.X0 + p.FillerT, z1), p.FillerH, p.FillerMarkM);
                    Put(fk, FillerKind.YardWall, new Rect2(r.X1 - p.FillerT, z0, r.X1, z1), p.FillerH, p.FillerMarkM);
                }
            }

            // What a filler stays off: the housing keep-outs (streets, plazas, lane, rail, compounds, pads, tunnel, the fall) grown by a mech's
            // half footprint and a metre, so no street, plaza or pad cell a mech stood on before loses its footing (K14), and the blocks.
            List<Rect2> FillerKeep() { var o = new List<Rect2>(); foreach (var k in hKeep) o.Add(k.Grow(p.WalkFoot + 1)); o.AddRange(built); return o; }

            // A filler line in 4 m pieces from (x0, z0) to (x1, z1), FillerRun built then FillerOpen open, never through the skip rect.
            void Run(List<Rect2> fk, FillerKind kind, int x0, int z0, int x1, int z1, bool alongX, Rect2 skip = default)
            {
                int a0 = alongX ? x0 : z0, a1 = alongX ? x1 : z1, L = p.Lattice, period = p.FillerRun + p.FillerOpen;
                for (int a = a0; a + L <= a1; a += L)
                {
                    if ((a - a0) % period >= p.FillerRun) continue;
                    var r = alongX ? new Rect2(a, z0, a + L, z1) : new Rect2(x0, a, x1, a + L);
                    if (skip.W > 0 && skip.Overlaps(r)) continue;
                    Put(fk, kind, r, p.FillerH, p.FillerMarkM);
                }
            }

            bool Put(List<Rect2> fk, FillerKind kind, Rect2 r, int h, int markM)
            {
                if (!r.Inside(p.L, p.D) || Hits(fk, r) || InBand(p, r) || NearMark(r, markM) || Solid(r, h)) return false;
                Box(r, 0, h, kind == FillerKind.Fence ? Ink.Slate : kind == FillerKind.YardGate ? Ink.Ochre : Ink.Rust);
                f.Fillers.Add(new Filler { Kind = kind, Rect = r, Height = h });
                return true;
            }

            // ---- the conveyor bridge (section 13 Landmarks; K7)

            // At most one: a south-row hall to the facing north-row hall, overlapping in x by BridgeW plus BridgeEdgeIn each side, top flush with
            // the lower roof and the other end (its sawtooth included) within RoofClimb, the underside BridgeUnder or more, ends BridgeMarkM off
            // every mark. It hangs from the end whose roof it meets and stops a joint short of the other (BridgeJointMax at most), outside that
            // hall's 8 m chunk cell, so District cuts it into plain blocks held by one hall: shoot that end out and it falls.
            public void PlaceBridge()
            {
                var ca = p.CanyonArea; var south = new List<int>(); var north = new List<int>();
                for (int i = 0; i < f.Halls.Count; i++) { var h = f.Halls[i]; if (!ca.Contains(h.X0, h.Z0)) continue; (h.Z0 == ca.Z0 ? south : north).Add(i); }
                var cands = new List<ConveyorBridge>(); int L = p.Lattice, C = p.BridgeChunk;   // C: District's upper chunk cell (HlTune.UpperChunk)
                foreach (int si in south)
                    foreach (int ni in north)
                    {
                        Rect2 s = f.Halls[si], n = f.Halls[ni];
                        int ox0 = Math.Max(s.X0, n.X0), ox1 = Math.Min(s.X1, n.X1), span = n.Z0 - s.Z1;
                        if (span <= 0 || span > p.BridgeSpanMax) continue;
                        int hs = TopM(g, s.X0 + 1, s.Z1 - 1), hn = TopM(g, n.X0 + 1, n.Z0 + p.ToothD), top = Math.Min(hs, hn);
                        if (hs - top > p.RoofClimb || hn + p.ToothH - top > p.RoofClimb || top - p.BridgeT < p.BridgeUnder) continue;
                        // the joint: hang from the south hall (ends one cell short of the north hall's chunk cell) or the north one
                        int eS = Math.Min(n.Z0 - 1, n.Z0 / C * C), jS = n.Z0 - eS;
                        int sN = Math.Max(s.Z1 + 1, ((s.Z1 - 1) / C + 1) * C), jN = sN - s.Z1;
                        bool held = jS <= jN; int j = held ? jS : jN;
                        if (j > p.BridgeJointMax) continue;
                        int z0 = held ? s.Z1 : sN, z1 = held ? eS : n.Z0;
                        for (int bx = (ox0 + p.BridgeEdgeIn + L - 1) / L * L; bx + p.BridgeW + p.BridgeEdgeIn <= ox1; bx += L)
                        {
                            if (bx / C != (bx + p.BridgeW - 1) / C) continue;           // one chunk column, so one hall chunk holds each end
                            var r = new Rect2(bx, z0, bx + p.BridgeW, z1);
                            var e0 = new Rect2(bx, s.Z1 - p.BridgeW, bx + p.BridgeW, s.Z1); var e1 = new Rect2(bx, n.Z0, bx + p.BridgeW, n.Z0 + p.BridgeW);
                            if (NearMark(e0, p.BridgeMarkM) || NearMark(e1, p.BridgeMarkM) || Hits(LaneBand(p), r) || Hits(plazas, r)) continue;
                            if (Solid(new Rect2(r.X0, r.Z0, r.X1, r.Z1), top)) continue;
                            cands.Add(new ConveyorBridge { Built = true, Rect = r, Top = top, Bottom = top - p.BridgeT, South = si, North = ni, Joint = j, HeldSouth = held });
                        }
                    }
                if (cands.Count == 0) return;
                var b = cands[Range(0, cands.Count - 1)];
                Box(b.Rect, b.Bottom, p.BridgeT - 1, Ink.Rust);
                Box(b.Rect, b.Top - 1, 1, Ink.Ochre);                               // the belt deck, walkable
                f.Bridge = b;
            }

            // ---- roof cover (section 13 Roofs; K11, K12, F6, F10)

            public void PlaceRoofCover()
            {
                for (int i = 0; i < f.Halls.Count; i++)
                {
                    var h = f.Halls[i]; int n = Range(0, p.FluesHi);
                    // flat bands between the teeth: [Z0 + k pitch + ToothD, Z0 + (k + 1) pitch)
                    var bands = new List<int>();
                    for (int z = h.Z0; z + p.ToothPitch <= h.Z1; z += p.ToothPitch) bands.Add(z + p.ToothD);
                    for (int k = 0; k < n; k++)
                        for (int t = 0; t < p.CoverTries; t++)
                        {
                            int xs = (h.W - 2 * p.CoverEdgeIn - p.FlueW) / p.FlueW;
                            int x = h.X0 + p.CoverEdgeIn + p.FlueW * Range(0, Math.Max(0, xs)), z = bands[Range(0, bands.Count - 1)] + 1;
                            if (TryPiece(RoofPieceKind.FlueStack, new Rect2(x, z, x + p.FlueW, z + p.FlueW), h, p.FlueH, i, -1)) break;
                        }
                }
                for (int i = 0; i < f.Housing.Count; i++)
                {
                    var b = f.Housing[i]; bool ten = b.Kind == HousingKind.Tenement;
                    var want = new List<RoofPieceKind>();
                    if (ten) { want.Add(RoofPieceKind.Tank); if (Pct(50)) want.Add(RoofPieceKind.Shack); }
                    else { if (Pct(50)) want.Add(RoofPieceKind.Plant); if (Pct(50)) want.Add(RoofPieceKind.Tank); }
                    foreach (var k in want)
                    {
                        int ht = k == RoofPieceKind.Tank ? p.TankH : k == RoofPieceKind.Shack ? p.ShackH : p.PlantH;
                        if (ten && b.Height + ht > p.CoverRoofCap) continue;
                        for (int t = 0; t < p.CoverTries; t++)
                        {
                            int xs = (b.Rect.W - 2 * p.CoverEdgeIn - p.TankW) / p.Lattice, zs = (b.Rect.D - 2 * p.CoverEdgeIn - p.TankW) / p.Lattice;
                            if (xs < 0 || zs < 0) break;
                            int x = b.Rect.X0 + p.CoverEdgeIn + p.Lattice * Range(0, xs), z = b.Rect.Z0 + p.CoverEdgeIn + p.Lattice * Range(0, zs);
                            if (TryPiece(k, new Rect2(x, z, x + p.TankW, z + p.TankW), b.Rect, ht, -1, i)) break;
                        }
                    }
                }
            }

            // A piece stands CoverEdgeIn inside its roof, on cells all at one roof height with nothing over them, CoverMarkM off every mark and the
            // bridge, a lattice step off every other piece, and on no sight line.
            bool TryPiece(RoofPieceKind kind, Rect2 r, Rect2 roof, int ht, int hall, int house)
            {
                if (!roof.Grow(-p.CoverEdgeIn).Contains(r.X0, r.Z0) || !roof.Grow(-p.CoverEdgeIn).Contains(r.X1 - 1, r.Z1 - 1)) return false;
                if (NearMark(r, p.CoverMarkM) || (f.Bridge.Built && r.Grow(p.CoverMarkM).Overlaps(f.Bridge.Rect))) return false;
                foreach (var o in f.RoofCover) if (o.Rect.Grow(p.Lattice).Overlaps(r)) return false;
                int y = TopM(g, r.X0, r.Z0);
                for (int z = r.Z0; z < r.Z1; z++) for (int x = r.X0; x < r.X1; x++) if (TopM(g, x, z) != y) return false;
                foreach (var s in sight) if (Crosses(s, r.Grow(1), y - 1, y + ht + 1)) return false;   // a metre of margin: a ray's voxel walk grazes what a sampled line misses
                Box(r, y, ht, kind == RoofPieceKind.FlueStack ? Ink.Rust : kind == RoofPieceKind.Tank ? Ink.Slate : kind == RoofPieceKind.Shack ? Ink.AwnTeal : Ink.Stone);
                f.RoofCover.Add(new RoofPiece { Kind = kind, Rect = r, Y = y, Height = ht, Hall = hall, House = house });
                return true;
            }
        }
    }
}
