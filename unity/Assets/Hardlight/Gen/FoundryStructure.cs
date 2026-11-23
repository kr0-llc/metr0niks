using System;
using System.Collections.Generic;

namespace Hardlight.Gen
{
    // The Foundry Belt's structure pass (design/city-planning.md section 13, Foundry kit slice 4a): the S pieces the kit asks of the
    // generator, written as voxels after section 12's layout and the mission layout, on their own stream, so every section 12 rect,
    // mark, mission spot and layout draw is decided first and stays as it was (K2). District carves them into plain blocks: they block
    // sight, break and fall by today's rules. In order: housing H1 to H6 (tenements and workshop blocks), fillers (yard walls, fences,
    // closed yard gates), the conveyor bridge, then roof cover (flue stacks on halls; tanks, shacks and plant on housing).
    // Integer maths and SplitMix64 draws only (sight lines in fixed point, Fx); every number is a DistrictProfile field.
    public static class FoundryStructure
    {
        // The stream: the seed folded with its own constants (the layout uses seed * 31 + 7, the mission seed * 0x2545F491 + 0x5173).
        public const int AlikeM = 32;   // K5: same-kind housing this close (rect to rect, metres) is never alike in both floors and mass colour

        /// <summary>Diagnostics (tests): each south-north hall pair the bridge pass looks at, and the first gate it fails ("passes" when it can
        /// hold a bridge). Null in play.</summary>
        public static Action<string> BridgeTrace;
        /// <summary>The bridge's per-position gates, in the order they are checked.</summary>
        public static readonly string[] BridgeGates = { "the 8 m chunk column", "a mark within 8 m of the south end", "a mark within 8 m of the north end", "a mark within 8 m of the lip", "a lane cell", "a plaza cell", "a street cell or west of the canyon street", "a solid cell in the span", "a solid cell under the lip" };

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
            o.Add(p.InsertPad); o.Add(p.Depot); o.Add(p.Dock); o.Add(p.QuayBerth); o.Add(p.DockQuayMouth); o.Add(p.Pickup.Grow(p.PlazaKeyGap)); o.Add(p.YardApron);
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

        // Sight lines and sampling are fixed point (Fx units a metre, long) with an integer square root: Gen decides voxels with them, so no
        // float may enter (a fused multiply-add on another build would move a tank and desync co-op from tick 0).
        public const int Fx = 16;

        public static long ISqrt(long n)
        {
            if (n < 2) return n < 0 ? 0 : n;
            long x = n, y = (x + 1) / 2;
            while (y < x) { x = y; y = (x + n / x) / 2; }
            return x;
        }

        // Lane points (x, z) every SightLaneStep m along both Convoy branches.
        public static List<int[]> LanePoints(DistrictProfile p)
        {
            var o = new List<int[]>();
            foreach (var q in new[] { p.ConvoyRoute, FoundryGen.BranchB(p) })
                for (int k = 0; k + 1 < q.Length; k++)
                {
                    int dx = q[k + 1][0] - q[k][0], dz = q[k + 1][1] - q[k][1], n = Math.Max(1, Math.Max(Math.Abs(dx), Math.Abs(dz)) / p.SightLaneStep);
                    for (int i = 0; i <= n; i++) o.Add(new[] { q[k][0] + dx * i / n, q[k][1] + dz * i / n });
                }
            return o;
        }

        // Sight lines no S cover or housing may cross (section 13 Readability rule 3, Housing): from each Perch, SniperSpot and Turret mark
        // (eye 3.5 m over it) to the terminal, to SightDiscOut m out from it towards the mark, and to every lane point within SightLaneR,
        // ending 2.5 m up. (x, y, z) pairs in Fx units.
        public static List<long[]> SightLines(FoundryLevel f)
        {
            var p = f.Profile; var o = new List<long[]>(); int tx = p.T[0], tz = p.T[1]; var lane = LanePoints(p);
            long low = Fx * 5 / 2, half = Fx / 2;
            foreach (var m in f.Level.Marks)
            {
                if (m.Kind != MarkKind.SniperSpot && m.Kind != MarkKind.Perch && m.Kind != MarkKind.Turret) continue;
                long ex = (long)m.X * Fx + half, ey = (long)m.Y * Fx + Fx * 7 / 2, ez = (long)m.Z * Fx + half;
                o.Add(new[] { ex, ey, ez, (long)tx * Fx + half, low, (long)tz * Fx + half });
                long dx = (long)(m.X - tx) * Fx, dz = (long)(m.Z - tz) * Fx, d = ISqrt(dx * dx + dz * dz);
                if (d > Fx) o.Add(new[] { ex, ey, ez, (long)tx * Fx + half + dx * p.SightDiscOut * Fx / d, low, (long)tz * Fx + half + dz * p.SightDiscOut * Fx / d });
                foreach (var q in lane)
                {
                    long hx = q[0] - m.X, hz = q[1] - m.Z;
                    if (hx * hx + hz * hz <= (long)p.SightLaneR * p.SightLaneR) o.Add(new[] { ex, ey, ez, (long)q[0] * Fx + half, low, (long)q[1] * Fx + half });
                }
            }
            return o;
        }

        // K8's skyline lines: from five points on the run's centreline (eye 8.5 m up, x 150 to 550) to a metre over the stack, each tower and
        // the uplink tower, stopping at the target's rim (Fx units). Roof cover and housing stay off them, so the structure hides none.
        public static List<long[]> SkyLines(FoundryLevel f)
        {
            var p = f.Profile; var g = f.Level.Grid; var tall = Tall(f); var o = new List<long[]>(); int runZ = p.Streets[0].Area.CZ;
            var targets = new List<int[]> { new[] { tall[0][0], tall[0][2] + 1, tall[0][1], p.Stack.W / 2 + 1 } };
            for (int i = 1; i < tall.Count; i++) targets.Add(new[] { tall[i][0], tall[i][2] + 1, tall[i][1], p.TowerDHi / 2 + 1 });
            targets.Add(new[] { p.Spire.CX, TopM(g, p.Spire.CX, p.Spire.CZ) + 1, p.Spire.CZ, p.UplinkW / 2 + 2 });
            foreach (var t in targets)
                for (int k = 0; k < 5; k++)
                {
                    long x = (150 + 100 * k) * Fx + Fx / 2, y = Fx * 17 / 2, z = (long)runZ * Fx + Fx / 2;
                    long dx = (long)t[0] * Fx + Fx / 2 - x, dy = (long)t[1] * Fx - y, dz = (long)t[2] * Fx + Fx / 2 - z, hd = ISqrt(dx * dx + dz * dz), rim = (long)t[3] * Fx;
                    if (hd <= rim) continue;
                    o.Add(new[] { x, y, z, x + dx * (hd - rim) / hd, y + dy * (hd - rim) / hd, z + dz * (hd - rim) / hd });
                }
            return o;
        }

        // True when the segment (Fx units) passes through the box [r] x [y0, y1) in metres: a bounding-box test, then integer samples every
        // quarter metre (n = ceil(length / 0.25 m), sample i at s0 + (s1 - s0) * i / n, truncated).
        public static bool Crosses(long[] s, Rect2 r, int y0, int y1)
        {
            long bx0 = (long)r.X0 * Fx, bx1 = (long)r.X1 * Fx, bz0 = (long)r.Z0 * Fx, bz1 = (long)r.Z1 * Fx, by0 = (long)y0 * Fx, by1 = (long)y1 * Fx;
            if (Math.Max(s[0], s[3]) < bx0 || Math.Min(s[0], s[3]) >= bx1 || Math.Max(s[2], s[5]) < bz0 || Math.Min(s[2], s[5]) >= bz1 || Math.Max(s[1], s[4]) < by0 || Math.Min(s[1], s[4]) >= by1) return false;
            long dx = s[3] - s[0], dy = s[4] - s[1], dz = s[5] - s[2], q = Fx / 4, n = Math.Max(1, (ISqrt(dx * dx + dy * dy + dz * dz) + q - 1) / q);
            for (long i = 0; i <= n; i++)
            {
                long x = s[0] + dx * i / n, y = s[1] + dy * i / n, z = s[2] + dz * i / n;
                if (x >= bx0 && x < bx1 && z >= bz0 && z < bz1 && y >= by0 && y < by1) return true;
            }
            return false;
        }

        // A front cell section 13 K6 counts as an allowed gap: inside a mark's HousingMarkM ring or a Housing keep-out (the keep list, a
        // zone, the 63-90 m band, a sight line under the rect's cap).
        public static bool HeldCell(FoundryLevel f, List<Rect2> hKeep, List<long[]> lines, int cap, int x, int z)
        {
            var p = f.Profile; var c = new Rect2(x, z, x + 1, z + 1);
            foreach (var k in hKeep) if (k.Contains(x, z)) return true;
            foreach (var zn in p.Zones) if (zn.Area.Contains(x, z)) return true;
            if (InBand(p, c)) return true;
            foreach (var m in f.Level.Marks) if (c.Grow(p.HousingMarkM).Contains(m.X, m.Z)) return true;
            foreach (var s in lines) if (Crosses(s, c, 0, cap + 1)) return true;
            return false;
        }

        // Every line housing and roof cover stay off: the sight lines and the skyline lines.
        public static List<long[]> AllLines(FoundryLevel f) { var o = SightLines(f); o.AddRange(SkyLines(f)); return o; }

        // Half the height of the lowest stack or tower within SkylineR of the rect (K8), or the cap given.
        public static int SkyCap(DistrictProfile p, List<int[]> tall, Rect2 r, int cap)
        {
            foreach (var t in tall)
            {
                long dx = Math.Max(0, Math.Max(r.X0 - t[0], t[0] - (r.X1 - 1))), dz = Math.Max(0, Math.Max(r.Z0 - t[1], t[1] - (r.Z1 - 1)));
                if (dx * dx + dz * dz <= (long)p.SkylineR * p.SkylineR) cap = Math.Min(cap, t[2] / 2);
            }
            return cap;
        }

        sealed class S
        {
            readonly FoundryLevel f; readonly DistrictProfile p; readonly VoxelGrid g; readonly int v;
            readonly List<Rect2> keep, plazas, hKeep, stacks, built = new List<Rect2>();
            readonly List<long[]> sight;
            readonly List<int[]> tall;
            Rng R; public int Draws;

            public S(FoundryLevel f, int seed, List<Rect2> keep, List<Rect2> plazas)
            {
                this.f = f; p = f.Profile; g = f.Level.Grid; v = (int)g.VoxPerM; this.keep = keep; this.plazas = plazas;
                R = StreamFor(seed);
                hKeep = HousingKeep(f); stacks = FillerStacks(p); sight = AllLines(f); tall = Tall(f);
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

            int SkyCap(Rect2 r, int cap) => FoundryStructure.SkyCap(p, tall, r, cap);

            // ---- housing (section 13 Housing; K8, K9)

            public void PlaceHousing()
            {
                for (int i = 0; i < p.HousingAt.Length; i++) PlaceRect(i);
                PlaceH6();
            }

            // Lots packed along the rect's long side on the 4 m lattice: a drawn length, then the rect's gap; a lot that touches a mark, a
            // keep-out, a sight line, the band or anything standing (a filler stack it may clear aside) shortens on the lattice down to
            // HousingLotMin, else slides one lattice step (section 13 Housing, city-planner 2026-11-20).
            void PlaceRect(int i)
            {
                var r = p.HousingAt[i]; bool alongX = r.W >= r.D, ten = p.HousingTenement[i]; int L = p.Lattice, min = p.HousingLotMin;
                int a0 = alongX ? r.X0 : r.Z0, a1 = alongX ? r.X1 : r.Z1, lo = p.HousingLotLo[i], hi = p.HousingLotHi[i], gap = p.HousingGap[i];
                int prevFloors = -1; byte prevMass = 0;
                Rect2 Lot(int a, int n) => alongX ? new Rect2(a, r.Z0, a + n, r.Z1) : new Rect2(r.X0, a, r.X1, a + n);
                int Cap(Rect2 lot) => SkyCap(lot, ten ? p.TenCap : p.ShopCap);
                for (int a = a0; a + min <= a1;)
                {
                    int len = Math.Min(L * Range(lo / L, hi / L), a1 - a), rem = a1 - a;
                    if (rem - len < lo + gap) len = rem <= hi ? rem : Math.Max(lo, rem - lo - gap);   // the tail joins this lot, or leaves room for one more
                    len = Math.Min(len, rem);
                    while (len > min && !LotFree(Lot(a, len), Cap(Lot(a, len)))) len -= L;   // a mark ahead: a shorter lot before it
                    var lot = Lot(a, len);
                    if (!LotFree(lot, Cap(lot)) || !PutBlock(lot, i + 1, ten ? HousingKind.Tenement : HousingKind.Workshop, ref prevFloors, ref prevMass, -1)) { a += L; continue; }
                    a += len + gap;
                }
                // K6's log: every lattice strip no block stands on that a mark, a keep-out or a sight line holds open
                for (int a = a0; a + L <= a1; a += L)
                {
                    var st = Lot(a, L);
                    if (!f.Housing.Exists(h => h.H == i + 1 && h.Rect.Overlaps(st)) && !LotFree(st, Cap(st), false)) f.HousingHeld.Add(st);
                }
            }

            // A lot is free off the keep-outs, the band, every mark's ring and every sight or skyline line under its cap; with standing true,
            // also off anything standing (a filler stack it would clear aside excepted, unless that stack is an ambush pocket's cover).
            bool LotFree(Rect2 lot, int cap, bool standing = true)
            {
                if (!lot.Inside(p.L, p.D) || Hits(hKeep, lot) || InBand(p, lot) || NearMark(lot, p.HousingMarkM)) return false;
                foreach (var z in p.Zones) if (z.Area.Overlaps(lot)) return false;
                foreach (var ln in sight) if (Crosses(ln, lot, 0, cap + 1)) return false;
                if (!standing) return true;
                foreach (var s in stacks) if (s.Overlaps(lot) && NearAmbush(s, p.WalkFoot + p.AmbushCoverR)) return false;   // its cover stays
                return !Solid(lot, p.H, stacks);
            }

            // Draws floors and mass (the mass by K5's Tone), caps the height (TenCap / ShopCap, K8's skyline, or the given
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
                mass = Tone(lot, kind, floors, mass, prevMass, masses, out int alike);
                int hgt = height > 0 ? Math.Min(height, cap) : bas + floors * fl + top;
                if (hgt < bas + floors * fl + Math.Min(top, 1)) return false;
                if (height > 0 && hgt < p.H6MinH) return false;                 // H6 under H6MinH would be one jet from the street (exploit audit EX-2): skip the slot
                var block = new Housing { Rect = lot, Kind = kind, H = h, Floors = floors, Height = hgt, Mass = mass };
                foreach (var s in stacks)
                    if (s.Overlaps(lot))
                    {
                        g.FillBox(s.X0 * v, 1, s.Z0 * v, s.X1 * v, 1 + p.StackHHi * v, s.Z1 * v, 0);
                        foreach (var o in f.Housing) if (o.Rect.Overlaps(s)) Paint(o);       // a stack across two lots: the first block stays whole
                    }
                Paint(block);
                if (alike >= 0) f.HousingAlike.Add((alike, f.Housing.Count));
                f.Housing.Add(block);
                built.Add(lot); prevFloors = floors; prevMass = mass;
                return true;
            }

            // K5's housing colour (section 13 Housing, architect budget ruling 2026-11-21): from the drawn colour, cycling the kind's palette,
            // the first colour no same-kind block already built within 32 m shares together with the same floor count, preferring one that
            // also differs from the previous lot's (the party wall). No Rng draw and the floors stay, so only voxel colours move. When no
            // colour clears (workshops have 2), the draw stays, stepped off the previous lot's as before, and the pair is logged.
            byte Tone(Rect2 lot, HousingKind kind, int floors, byte drawn, byte prevMass, byte[] masses, out int alike)
            {
                int at = Array.IndexOf(masses, drawn), n = masses.Length; byte clear = 0; bool any = false; alike = -1;
                for (int k = 0; k < n; k++)
                {
                    byte c = masses[(at + k) % n];
                    if (Alike(lot, kind, floors, c) >= 0) continue;
                    if (c != prevMass) return c;
                    if (!any) { clear = c; any = true; }
                }
                if (any) return clear;
                byte m = drawn == prevMass ? masses[(at + 1) % n] : drawn;
                alike = Alike(lot, kind, floors, m);
                return m;
            }

            int Alike(Rect2 lot, HousingKind kind, int floors, byte mass)
            {
                for (int i = 0; i < f.Housing.Count; i++)
                {
                    var o = f.Housing[i];
                    if (o.Kind == kind && o.Floors == floors && o.Mass == mass && o.Rect.GapSq(lot) <= (long)FoundryStructure.AlikeM * FoundryStructure.AlikeM) return i;
                }
                return -1;
            }

            void Paint(Housing b)
            {
                int bas = b.Kind == HousingKind.Tenement ? p.TenBase : p.ShopBase;
                Box(b.Rect, 0, b.Height, b.Mass);
                Box(b.Rect, bas - 1, 1, Ink.Slate);                                 // the base's top course (the shopfront line)
                Box(b.Rect, b.Height - 1, 1, b.Kind == HousingKind.Tenement ? Ink.Slate : Ink.Rust);   // the top band's cap course
            }

            // H6: a workshop block on the free part of a canyon slot the generator left empty (section 13 Housing, city-planner 2026-11-20):
            // the slot (CanyonLo off its neighbours, the row's depth) less the rail band, every keep-out grown by a mech's footing, the
            // plazas, every mark's ring, anything standing and every line under its height; the largest lattice rect of at least H6WMin square,
            // as tall as the lower neighbour hall's roof minus H6Below. HallFree need not pass; never a hall (F16).
            void PlaceH6()
            {
                var ca = p.CanyonArea; var rows = new SortedDictionary<int, List<int>>();
                for (int i = 0; i < f.Halls.Count; i++) { var h = f.Halls[i]; if (!ca.Contains(h.X0, h.Z0)) continue; if (!rows.ContainsKey(h.Z0)) rows[h.Z0] = new List<int>(); rows[h.Z0].Add(i); }
                int L = p.Lattice, pf = -1; byte pm = 0;
                var grown = new List<Rect2>(); foreach (var k in hKeep) grown.Add(k.Grow(p.WalkFoot + 1));
                foreach (var row in rows.Values)
                {
                    row.Sort((u, w) => f.Halls[u].X0.CompareTo(f.Halls[w].X0));
                    int rz0 = int.MaxValue, rz1 = int.MinValue;
                    foreach (int u in row) { rz0 = Math.Min(rz0, f.Halls[u].Z0); rz1 = Math.Max(rz1, f.Halls[u].Z1); }
                    rz0 = (rz0 + L - 1) / L * L; rz1 = rz1 / L * L;
                    for (int k = 0; k <= row.Count; k++)
                    {
                        int s0 = k == 0 ? ca.X0 : f.Halls[row[k - 1]].X1 + p.CanyonLo, s1 = k == row.Count ? ca.X1 : f.Halls[row[k]].X0 - p.CanyonLo;
                        s0 = (s0 + L - 1) / L * L; s1 = s1 / L * L;
                        int nx = (s1 - s0) / L, nz = (rz1 - rz0) / L;
                        if (nx * L < p.H6WMin || nz * L < p.H6WMin) continue;
                        int roof = int.MaxValue;                                          // the lower neighbour's flat roof cell (the last tooth stops short of the north edge)
                        if (k > 0) { var n = f.Halls[row[k - 1]]; roof = Math.Min(roof, TopM(g, n.X0 + 1, n.Z1 - 1)); }
                        if (k < row.Count) { var n = f.Halls[row[k]]; roof = Math.Min(roof, TopM(g, n.X0 + 1, n.Z1 - 1)); }
                        int ht = roof - p.H6Below;
                        var free = new bool[nx, nz];
                        for (int cx = 0; cx < nx; cx++)
                            for (int cz = 0; cz < nz; cz++)
                            {
                                var c = new Rect2(s0 + cx * L, rz0 + cz * L, s0 + (cx + 1) * L, rz0 + (cz + 1) * L);
                                bool ok = c.Inside(p.L, p.D) && !Hits(grown, c) && !Hits(keep, c) && !Hits(plazas, c) && !Hits(built, c) && !NearMark(c, p.HousingMarkM) && !InBand(p, c) && !Solid(c, p.H);
                                if (ok) foreach (var ln in sight) if (Crosses(ln, c, 0, ht + 1)) { ok = false; break; }
                                free[cx, nz - 1 - cz] = ok;   // stored north to south so ties keep the slot's north part (nearer its row's faces)
                            }
                        Rect2 best = default; int ba = 0;
                        for (int x0 = 0; x0 < nx; x0++)
                            for (int z0 = 0; z0 < nz; z0++)
                            {
                                if (!free[x0, z0]) continue;
                                int zMax = nz;
                                for (int x1 = x0; x1 < nx && free[x1, z0]; x1++)
                                {
                                    int z1 = z0; while (z1 < zMax && free[x1, z1]) z1++;
                                    zMax = z1;
                                    int w = (x1 - x0 + 1) * L, d = (zMax - z0) * L;
                                    if (w >= p.H6WMin && d >= p.H6WMin && w * d > ba) { ba = w * d; best = new Rect2(s0 + x0 * L, rz0 + (nz - zMax) * L, s0 + (x1 + 1) * L, rz0 + (nz - z0) * L); }
                                }
                            }
                        if (ba == 0) continue;
                        PutBlock(best, 6, HousingKind.Workshop, ref pf, ref pm, ht);
                    }
                }
            }

            // ---- fillers (section 13 Street wall and fillers; K6, K14)

            public void PlaceFillers()
            {
                var fk = FillerKeep();
                // the cooling towers' zone edges (no street runs along them): fence
                // (the south run leaves its first lattice step open: section 12's tower plant stands 3 m inside the south-west corner, and the
                // closed corner made a slot a mech fits and a walker cannot reach; K14)
                var ct = p.Zones[4].Area;
                Run(fk, FillerKind.Fence, ct.X0, ct.Z0, ct.X1, ct.Z0 + p.FillerT, true, new Rect2(ct.X0, ct.Z0, ct.X0 + p.Lattice, ct.Z0 + p.FillerT));
                Run(fk, FillerKind.Fence, ct.X0, ct.Z1 - p.FillerT, ct.X1, ct.Z1, true);
                Run(fk, FillerKind.Fence, ct.X0, ct.Z0 + p.FillerT, ct.X0 + p.FillerT, ct.Z1 - p.FillerT, false);
                Run(fk, FillerKind.Fence, ct.X1 - p.FillerT, ct.Z0 + p.FillerT, ct.X1, ct.Z1 - p.FillerT, false);
                // the spur's south side, along its first leg, outside the rail band's grown keep-out (inside it no piece could stand); never
                // across H4's front, which its workshops take (a fence there would seal their alleys against the map edge; exploit audit EX-7)
                var leg = FoundryGen.RailBand(p)[0]; int fz1 = leg.Z0 - p.WalkFoot - 1; var h4 = p.HousingAt[3];
                // nor within FillerOpen of a filler stack: the stacks along the south edge make bays a fence would close into walker-proof pockets
                var spurKeep = new List<Rect2>(fk) { new Rect2(h4.X0 - p.Lattice, fz1 - p.FillerT, h4.X1 + p.Lattice, fz1) };
                foreach (int sz in p.StackZ) foreach (int sx in p.StackX) spurKeep.Add(new Rect2(sx, sz, sx + p.StackW, sz + p.StackD).Grow(p.FillerOpen));   // section 12's container stacks
                Run(spurKeep, FillerKind.Fence, Math.Max(0, leg.X0), fz1 - p.FillerT, leg.X1, fz1, true);
                // housing backs: a yard wall with one closed yard gate, where the rect has a block; a tenement's wall stands YardBackM off it
                for (int i = 0; i < p.HousingAt.Length; i++)
                {
                    if (!f.Housing.Exists(h => h.H == i + 1)) continue;
                    var r = p.HousingAt[i]; int t = p.FillerT, b = p.HousingTenement[i] ? p.YardBackM : 0; Rect2 w;
                    switch (p.HousingBack[i])
                    {
                        case 0: w = new Rect2(r.X0 - b - t, r.Z0, r.X0 - b, r.Z1); break;
                        case 1: w = new Rect2(r.X1 + b, r.Z0, r.X1 + b + t, r.Z1); break;
                        case 2: w = new Rect2(r.X0, r.Z0 - b - t, r.X1, r.Z0 - b); break;
                        default: w = new Rect2(r.X0, r.Z1 + b, r.X1, r.Z1 + b + t); break;
                    }
                    if (!w.Inside(p.L, p.D)) continue;
                    bool ax = w.W > w.D; int len = ax ? w.W : w.D, mid = (ax ? w.X0 : w.Z0) + (len - p.GateW) / 2 / p.Lattice * p.Lattice;
                    var gate = ax ? new Rect2(mid, w.Z0, mid + p.GateW, w.Z1) : new Rect2(w.X0, mid, w.X1, mid + p.GateW);
                    bool gated = Put(fk, FillerKind.YardGate, gate, p.GateH, p.HousingMarkM);
                    Run(fk, FillerKind.YardWall, w.X0, w.Z0, w.X1, w.Z1, ax, gated ? gate : default);
                }
                // H2's gaps between its lots (none while HousingGap is 0: the lots share a party wall), closed by a yard wall at each end
                var h2 = f.Housing.FindAll(h => h.H == 2); h2.Sort((u, w) => u.Rect.Z0.CompareTo(w.Rect.Z0));
                for (int k = 0; p.HousingGap[1] > 0 && k + 1 < h2.Count; k++)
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
                foreach (var b in f.Housing) if (b.Kind == HousingKind.Tenement && b.Rect.Grow(p.YardBackM).Overlaps(r)) return false;   // no tenement roof one jet off its top (EX-4)
                Box(r, 0, h, kind == FillerKind.Fence ? Ink.Slate : kind == FillerKind.YardGate ? Ink.Ochre : Ink.Rust);
                f.Fillers.Add(new Filler { Kind = kind, Rect = r, Height = h });
                return true;
            }

            // ---- the conveyor bridge (section 13 Landmarks; K7)

            // At most one: a south-row hall to the facing north-row hall, overlapping in x by BridgeW plus BridgeEdgeIn each side, top flush with
            // the lower roof and the other end (its sawtooth included) within RoofClimb, the underside BridgeUnder or more, ends BridgeMarkM off
            // every mark. It hangs from the end with the shorter raw joint and stops outside the other hall's 8 m chunk cell, so District cuts it
            // into plain blocks held by one hall: shoot that end out and it falls. The raw joint is the far wall's offset in its cell (fixed by
            // section 12's hall edges); over BridgeJointMax a landing lip (section 13, fix round W) hangs from the far wall inside that hall's own
            // cell, the bridge's width and thickness, top flush, and stops BridgeLipJoint short of the bridge end: it falls with the far hall. A
            // pair with a 1-3 m raw joint needs no lip and is always preferred, so a seed that had a bridge keeps the same one.
            public void PlaceBridge()
            {
                var ca = p.CanyonArea; var south = new List<int>(); var north = new List<int>();
                for (int i = 0; i < f.Halls.Count; i++) { var h = f.Halls[i]; if (!ca.Contains(h.X0, h.Z0)) continue; (h.Z0 == ca.Z0 ? south : north).Add(i); }
                var streets = new List<Rect2>(); foreach (var st in p.Streets) streets.Add(st.Area);
                var lanes = LaneBand(p);
                var plain = new List<ConveyorBridge>(); var lipped = new List<ConveyorBridge>(); int L = p.Lattice, C = p.BridgeChunk;   // C: District's upper chunk cell (HlTune.UpperChunk)
                foreach (int si in south)
                    foreach (int ni in north)
                    {
                        Rect2 s = f.Halls[si], n = f.Halls[ni];
                        int ox0 = Math.Max(s.X0, n.X0), ox1 = Math.Min(s.X1, n.X1), span = n.Z0 - s.Z1;
                        string why = null; int gate = -1; bool needsLip = false;
                        if (span <= 0 || span > p.BridgeSpanMax) why = BridgeTrace == null ? "-" : "no pair facing within " + p.BridgeSpanMax + " m";
                        int hs = 0, hn = 0, top = 0;
                        if (why == null)
                        {
                            hs = TopM(g, s.X0 + 1, s.Z1 - 1); hn = TopM(g, n.X0 + 1, n.Z0 + p.ToothD); top = Math.Min(hs, hn);
                            if (hs - top > p.RoofClimb) why = "the south roof over the climb";
                            else if (hn + p.ToothH - top > p.RoofClimb) why = "the tooth box";
                            else if (top - p.BridgeT < p.BridgeUnder) why = BridgeTrace == null ? "-" : "underside under " + p.BridgeUnder + " m";
                        }
                        if (why == null)
                        {
                            // the raw joint: hang from the south hall (ends one cell short of the north hall's chunk cell) or the north one
                            int eS = Math.Min(n.Z0 - 1, n.Z0 / C * C), jS = n.Z0 - eS;
                            int sN = Math.Max(s.Z1 + 1, ((s.Z1 - 1) / C + 1) * C), jN = sN - s.Z1;
                            bool held = jS <= jN; int j = held ? jS : jN;
                            bool lip = j > p.BridgeJointMax; int joint = lip ? p.BridgeLipJoint : j; needsLip = lip;
                            int z0 = held ? s.Z1 : sN, z1 = held ? eS : n.Z0;
                            int lz0 = held ? eS + joint : s.Z1, lz1 = held ? n.Z0 : sN - joint;   // the lip, in the far hall's cell
                            for (int bx = (ox0 + p.BridgeEdgeIn + L - 1) / L * L; bx + p.BridgeW + p.BridgeEdgeIn <= ox1; bx += L)
                            {
                                var r = new Rect2(bx, z0, bx + p.BridgeW, z1); var lr = lip ? new Rect2(bx, lz0, bx + p.BridgeW, lz1) : default;
                                var e0 = new Rect2(bx, s.Z1 - p.BridgeW, bx + p.BridgeW, s.Z1); var e1 = new Rect2(bx, n.Z0, bx + p.BridgeW, n.Z0 + p.BridgeW);
                                int at;
                                if (bx / C != (bx + p.BridgeW - 1) / C) at = 0;           // one chunk column, so one hall chunk holds each end
                                else if (NearMark(e0, p.BridgeMarkM)) at = 1;
                                else if (NearMark(e1, p.BridgeMarkM)) at = 2;
                                else if (lip && NearMark(lr, p.BridgeMarkM)) at = 3;
                                else if (Hits(lanes, r) || (lip && Hits(lanes, lr))) at = 4;   // K7: over no lane, plaza or street, east of the canyon street
                                else if (Hits(plazas, r) || (lip && Hits(plazas, lr))) at = 5;
                                else if (Hits(streets, r) || (lip && Hits(streets, lr)) || r.X0 < p.Streets[7].Area.X1) at = 6;
                                else if (Solid(r, top)) at = 7;
                                else if (lip && Solid(lr, top)) at = 8;
                                else at = 9;
                                if (at > gate) gate = at;
                                if (at < 9) continue;
                                var c = new ConveyorBridge { Built = true, Rect = r, Top = top, Bottom = top - p.BridgeT, South = si, North = ni, Joint = joint, HeldSouth = held, Lip = lr };
                                (lip ? lipped : plain).Add(c);
                            }
                            if (gate < 0) why = BridgeTrace == null ? "-" : "x overlap under " + (p.BridgeW + 2 * p.BridgeEdgeIn) + " m";
                            else if (gate < 9) why = BridgeGates[gate];
                        }
                        if (BridgeTrace != null) BridgeTrace($"S{si} {s} N{ni} {n}: {why ?? (needsLip ? "passes with a landing lip" : "passes")}");
                    }
                var cands = plain.Count > 0 ? plain : lipped;
                if (cands.Count == 0) return;
                var b = cands[Range(0, cands.Count - 1)];
                Box(b.Rect, b.Bottom, p.BridgeT - 1, Ink.Rust);
                Box(b.Rect, b.Top - 1, 1, Ink.Ochre);                               // the belt deck, walkable
                if (b.Lip.W > 0) { Box(b.Lip, b.Bottom, p.BridgeT - 1, Ink.Rust); Box(b.Lip, b.Top - 1, 1, Ink.Ochre); }   // the landing lip, flush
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
                    else { if (Pct(50)) want.Add(RoofPieceKind.Plant); if (Pct(50) && b.H != 6) want.Add(RoofPieceKind.Tank); }   // H6: plant only, PlantH under its H6Below (a 5 m tank would top the neighbour's roof; s13 H6)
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
                if (NearMark(r, p.CoverMarkM) || (f.Bridge.Built && (r.Grow(p.CoverMarkM).Overlaps(f.Bridge.Rect) || (f.Bridge.Lip.W > 0 && r.Grow(p.CoverMarkM).Overlaps(f.Bridge.Lip))))) return false;   // a lip counts as the bridge's far end
                foreach (var m in f.Level.Marks) if ((m.Kind == MarkKind.Perch || m.Kind == MarkKind.SniperSpot) && r.Grow(p.CoverPerchM).Contains(m.X, m.Z)) return false;   // no cover top is a launch pad to a perch (EX-5)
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
