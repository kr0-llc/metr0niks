using System;
using System.Collections.Generic;

namespace Hardlight.Gen
{
    // The Foundry Belt's ground pass (slice F2, design/plans/2026-11-22-foundry-floor-f2.md): loading docks and wall trenches as voxels,
    // written after section 12's layout, the mission layout and section 13's structure, on their own stream, so every rect, mark, mission
    // spot, structure piece and draw before it stays as it was (K2). The sim grid is 1 m and nothing lies under the y = 0 floor layer, so:
    //  - a loading dock is a DockH (1 m) step of voxels, DockW x DockD, against a hall face on two bays of the kit's 4 m lattice (KitPlan
    //    puts its roller door there), front and sides open, a DockApron of free floor in front; at most DockPerHall a hall;
    //  - a wall trench run lies TrenchOff m off a hall face (the cut cells are Off - 1 and Off out from the face, 2 m wide), TrenchKeep m of
    //    kept floor at each end, then grates (floor kept) of GrateLo..GrateHi and open lengths (the floor voxel removed, 1 m deep) of
    //    OpenLo..OpenHi. 1 m is under HlTune.StepUp, and 2 m is narrower than every footprint but the tick's, so nothing is ever trapped.
    //  - wall trenches run along the halls, the flank shed and the smelter (TrenchRects; F1b's view drew those three, so the fix pass after
    //    F2 gave Gen the shed and smelter faces back; their runs may lie in a site anchor, Anchors), docks only along the halls;
    //  - a dock never crosses a DockBlock line out from its wall (EX-1): every dock cell shares District's 12 m street chunk with the wall
    //    cell behind it, so the dock breaks with its hall's wall and never stands as a chunk of its own.
    // Never in a street, the Convoy lane band, a plaza, a pad, the rail band, the slag yard disc, a gameplay mark's reach, a perch ring, a
    // filler, housing or the tunnel and its approach. Integer maths and SplitMix64 draws only; every number is a DistrictProfile field.
    public static class FoundryGround
    {
        // The stream: the seed folded with its own constants (layout seed * 31 + 7, mission seed * 0x2545F491 + 0x5173, structure
        // seed * 0x3C6EF35F + 0x1B873593).
        public static Rng StreamFor(int seed) => new Rng(unchecked(seed * 0x2C1B3C6D + 0x297A2D39));

        public const int North = 0, East = 1, South = 2, West = 3;   // KitPlan's face numbers
        public static readonly int[] AlongX = { 1, 0, -1, 0 }, AlongZ = { 0, -1, 0, 1 }, OutX = { 0, 1, 0, -1 }, OutZ = { 1, 0, -1, 0 };

        public static void Build(FoundryLevel f, int seed)
        {
            var s = new S(f, seed);
            s.PlaceDocks();
            s.PlaceTrenches();
            f.GroundDraws = s.Draws;
        }

        /// <summary>Where face f of a footprint starts (a point on the wall plane) and how long it is (KitPlan.FaceOrigin's twin).</summary>
        public static void FaceOrigin(Rect2 r, int f, out int ox, out int oz, out int len)
        {
            switch (f)
            {
                case North: ox = r.X0; oz = r.Z1; len = r.W; break;
                case East: ox = r.X1; oz = r.Z1; len = r.D; break;
                case South: ox = r.X1; oz = r.Z0; len = r.W; break;
                default: ox = r.X0; oz = r.Z0; len = r.D; break;
            }
        }

        /// <summary>A face of length len is corner + bays x Bay + corner (KitPlan.Face's twin, on the profile's GroundBay and GroundCorner).</summary>
        public static void Face(DistrictProfile p, int len, out int c0, out int bays)
        {
            if (len < 2 * p.GroundCorner) { c0 = len; bays = 0; return; }
            bays = (len - 2 * p.GroundCorner) / p.GroundBay;
            int left = len - 2 * p.GroundCorner - bays * p.GroundBay;
            c0 = p.GroundCorner + left / 2;
        }

        /// <summary>The cell at metre u along face f (origin ox, oz), out metres in front of the wall (out -1: the wall cell behind it).</summary>
        public static void Cell(int ox, int oz, int f, int u, int outM, out int x, out int z)
        {
            x = (2 * ox + AlongX[f] * (2 * u + 1) + (2 * outM + 1) * OutX[f]) >> 1;
            z = (2 * oz + AlongZ[f] * (2 * u + 1) + (2 * outM + 1) * OutZ[f]) >> 1;
        }

        /// <summary>The buildings that take wall trenches, in GroundTrenchRun.Hall order: the halls (FoundryLevel.Halls' indices), then the
        /// shed and the smelter where they stand (F1b's TrenchFaces: the kit's halls, shed and smelter).</summary>
        public static List<Rect2> TrenchRects(FoundryLevel f)
        {
            var o = new List<Rect2>(f.Halls);
            if (f.Shed.W > 0 && f.Shed.D > 0) o.Add(f.Shed);
            var sm = f.Profile.Smelter;
            if (sm.W > 0 && sm.D > 0) o.Add(sm);
            return o;
        }

        /// <summary>True when a dock's cell (x, z) and the wall cell behind it (wx, wz) lie in one DockBlock street chunk (District.Carve's
        /// x / 12, z / 12 key), so the dock is part of its hall's wall chunk (EX-1).</summary>
        public static bool SameBlock(DistrictProfile p, int x, int z, int wx, int wz) => x / p.DockBlock == wx / p.DockBlock && z / p.DockBlock == wz / p.DockBlock;

        /// <summary>True when (x, z) is an open trench cell (the floor voxel cut away).</summary>
        public static bool IsCut(FoundryLevel f, int x, int z)
        {
            foreach (var t in f.Trenches)
            {
                int a = t.AlongX ? x : z, b = t.AlongX ? z : x;
                if (b != t.Line - 1 && b != t.Line) continue;
                foreach (var o in t.Open) if (a >= o[0] && a < o[1]) return true;
            }
            return false;
        }

        // The gameplay reach discs GroundPlan keeps its floor quiet in (GroundPlan.Reach), in quarter metres so every test is an integer
        // one: truck spots 8 m, control rings, the pads, the slag yard disc, and the site, support, valve, gate and pit marks 4 m.
        public struct Disc { public long X4, Z4, R4; }
        public static List<Disc> Reach(FoundryLevel f)
        {
            var p = f.Profile; var o = new List<Disc>();
            foreach (var t in p.TruckAt) o.Add(new Disc { X4 = 4L * t[0], Z4 = 4L * t[1], R4 = 32 });
            foreach (var cs in p.ControlAt) foreach (var c in cs) o.Add(new Disc { X4 = 4L * c[0], Z4 = 4L * c[1], R4 = 4L * Math.Max(4, c[2] + 2) });
            foreach (var r in new[] { p.PodPad, p.PodPadB, p.InsertPad, p.Pickup, p.Cache })
                o.Add(new Disc { X4 = 2L * (r.X0 + r.X1), Z4 = 2L * (r.Z0 + r.Z1), R4 = 3L * Math.Max(r.W, r.D) + 8 });
            o.Add(new Disc { X4 = 4L * p.T[0], Z4 = 4L * p.T[1], R4 = 4L * (p.ExtractR + p.DiscMargin + 2) });
            foreach (var m in f.Level.Marks)
                if (m.Kind == MarkKind.Site || m.Kind == MarkKind.Support || m.Kind == MarkKind.Valve || m.Kind == MarkKind.Gate || m.Kind == MarkKind.Pit)
                    o.Add(new Disc { X4 = 4L * m.X + 2, Z4 = 4L * m.Z + 2, R4 = 16 });
            return o;
        }

        /// <summary>The site anchors as HousingKeep grows them (SiteJitter). A hall's runs and every dock keep out of them; the shed's and
        /// the smelter's runs may lie inside (the smelter stands in its own site's anchor, and F1b drew its trench), still off every reach
        /// disc and mark square.</summary>
        public static List<Rect2> Anchors(DistrictProfile p)
        {
            var o = new List<Rect2>();
            for (int i = 0; i < p.SiteAnchors.Length; i++) o.Add(p.SiteAnchors[i].Grow(p.SiteJitter[i]));
            return o;
        }

        /// <summary>The MarkClearM square round every ground mark (y 1 or under) and every mission spot on the ground (ambush pockets, lift
        /// pockets, valves, stop posts and controls, Strike guard posts and street ways in): no cut and no dock there.</summary>
        public static List<Rect2> MarkKeep(FoundryLevel f)
        {
            var o = new List<Rect2>(); int c = f.Profile.MarkClearM;
            Rect2 Sq(int x, int z) => new Rect2(x - c, z - c, x + c + 1, z + c + 1);
            foreach (var m in f.Level.Marks) if (m.Y <= 1) o.Add(Sq(m.X, m.Z));
            var ms = f.Mission;
            if (ms == null) return o;
            if (ms.Ambush != null) foreach (var a in ms.Ambush) if (a[3] <= 1) o.Add(Sq(a[2], a[4]));
            if (ms.LiftPockets != null) foreach (var q in ms.LiftPockets) if (q[1] <= 1) o.Add(Sq(q[0], q[2]));
            if (ms.Valves != null) foreach (var q in ms.Valves) o.Add(Sq(q[0], q[2]));
            if (ms.Strike != null)   // a Strike site's guard posts and street way in (inside its anchor: they matter for the shed's and smelter's runs)
                foreach (var st in ms.Strike)
                {
                    if (st.Posts != null) foreach (var q in st.Posts) if (q[1] <= 1) o.Add(Sq(q[0], q[2]));
                    if (st.Entry != null && st.Entry[1] <= 1) o.Add(Sq(st.Entry[0], st.Entry[2]));
                }
            if (ms.Stops != null)
                foreach (var st in ms.Stops)
                {
                    if (st.Posts != null) foreach (var q in st.Posts) o.Add(Sq(q[0], q[2]));
                    if (st.Controls != null) foreach (var q in st.Controls) o.Add(Sq(q[0], q[q.Length - 1]));
                }
            return o;
        }

        /// <summary>True when a box (metres, x0..x1 and z0..z1 exclusive) comes nearer than R to a disc (GroundPlan.Near on any box).</summary>
        public static bool Near(List<Disc> reach, int x0, int z0, int x1, int z1)
        {
            foreach (var d in reach)
            {
                long dx = Math.Max(Math.Max(4L * x0 - d.X4, 0), d.X4 - 4L * x1), dz = Math.Max(Math.Max(4L * z0 - d.Z4, 0), d.Z4 - 4L * z1);
                if (dx * dx + dz * dz < d.R4 * d.R4) return true;
            }
            return false;
        }

        /// <summary>The 8 m floor lattice cell GroundPlan draws (GroundPlan.Cell).</summary>
        public const int FloorCell = 8;

        /// <summary>True when a world point lies in a zone the floor treats as a yard (not the lane or a plaza, a street, the rail band,
        /// housing or water): GroundPlan.ZoneAt's yard zones, read without the view.</summary>
        public static bool Yard(FoundryLevel f, List<Rect2> lane, List<Rect2> rail, int x, int z)
        {
            var p = f.Profile; var g = f.Level.Grid;
            if (x < 0 || z < 0 || x >= p.L || z >= p.D) return false;
            if (g.Get(x * (int)g.VoxPerM, 0, z * (int)g.VoxPerM) == Ink.Indigo) return false;
            foreach (var r in lane) if (r.Contains(x, z)) return false;
            foreach (var r in p.StopPlaza) if (r.Contains(x, z)) return false;
            foreach (var st in p.Streets) if (st.Area.Contains(x, z)) return false;
            foreach (var r in rail) if (r.Contains(x, z)) return false;
            if (p.HousingAt != null) foreach (var h in p.HousingAt) if (h.Contains(x, z)) return false;
            return true;
        }

        sealed class S
        {
            readonly FoundryLevel f; readonly DistrictProfile p; readonly VoxelGrid g; readonly int v;
            Rng R;   // never readonly: Rng is a mutable struct
            public int Draws;
            readonly List<Rect2> keep = new List<Rect2>(), rail, lane;
            readonly List<Disc> reach;
            readonly List<Rect2> anchors;   // the site anchors: kept for docks and hall runs, not for the shed's and smelter's own walls
            bool building;                  // the run being placed is on the shed or the smelter (TrenchRects past the halls)
            readonly Dictionary<int, bool> cellOk = new Dictionary<int, bool>();

            public S(FoundryLevel f, int seed)
            {
                this.f = f; p = f.Profile; g = f.Level.Grid; v = (int)g.VoxPerM; R = StreamFor(seed);
                rail = FoundryGen.RailBand(p); lane = FoundryStructure.LaneBand(p); reach = Reach(f);
                anchors = Anchors(p);
                foreach (var k in FoundryStructure.HousingKeep(f)) if (!anchors.Contains(k)) keep.Add(k);
                keep.Add(FoundryGen.DiscSquare(p));
                if (p.HousingAt != null) keep.AddRange(p.HousingAt);
                foreach (var h in f.Housing) keep.Add(h.Rect.Grow(1));
                foreach (var fl in f.Fillers) keep.Add(fl.Rect.Grow(1));
                keep.AddRange(MarkKeep(f));
            }

            int Range(int lo, int hiIncl) { Draws++; return R.Range(lo, hiIncl + 1); }

            byte Floor(int x, int z) => g.Get(x * v, 0, z * v);
            bool Air(int x, int y, int z) => g.Get(x * v, y * v, z * v) == 0;   // y in metres from the street top (y 1: the first metre over the floor)
            bool In(int x, int z) => x >= 0 && z >= 0 && x < p.L && z < p.D && g.InBounds(x * v, 0, z * v);
            bool Kept(int x, int z)
            {
                foreach (var r in keep) if (r.Contains(x, z)) return true;
                if (!building) foreach (var r in anchors) if (r.Contains(x, z)) return true;
                return false;
            }

            // The floor lattice cell under (x, z) takes a trench: a yard zone at its centre, clear of every reach disc, off the rail band.
            bool CellOk(int x, int z)
            {
                int cx = x / FloorCell, cz = z / FloorCell, key = cz * 4096 + cx;
                if (cellOk.TryGetValue(key, out bool ok)) return ok;
                int x0 = cx * FloorCell, z0 = cz * FloorCell;
                var cellR = new Rect2(x0, z0, x0 + FloorCell, z0 + FloorCell);
                ok = Yard(f, lane, rail, Math.Min(x0 + FloorCell / 2, p.L - 1), Math.Min(z0 + FloorCell / 2, p.D - 1)) && !Near(reach, x0, z0, x0 + FloorCell, z0 + FloorCell);
                foreach (var r in rail) if (r.Overlaps(cellR)) ok = false;
                cellOk[key] = ok;
                return ok;
            }

            // ---- loading docks: one a hall at most, on the face with the most free margin that has two free bays

            bool DockCellFree(int x, int z, bool needYard)
            {
                if (!In(x, z) || Kept(x, z)) return false;
                byte fl = Floor(x, z);
                if (fl != Ink.Street && fl != Ink.Pave) return false;
                for (int y = 1; y <= p.DockHead; y++) if (!Air(x, y, z)) return false;
                if (Near(reach, x, z, x + 1, z + 1)) return false;
                if (needYard && !Yard(f, lane, rail, x, z)) return false;
                return true;
            }

            bool DockFits(Rect2 hall, int face, int bay, out GroundDock dock)
            {
                dock = default;
                FaceOrigin(hall, face, out int ox, out int oz, out int len);
                Face(p, len, out int c0, out _);
                int u0 = c0 + bay * p.GroundBay;
                for (int du = -p.DockSide; du < p.DockW + p.DockSide; du++)
                    for (int o = 0; o < p.DockD + p.DockApron; o++)
                    {
                        Cell(ox, oz, face, u0 + du, o, out int x, out int z);
                        if (!DockCellFree(x, z, true)) return false;
                    }
                for (int du = 0; du < p.DockW; du++)
                {
                    Cell(ox, oz, face, u0 + du, -1, out int x, out int z);   // the wall behind: whole from the street to the door's head
                    if (!In(x, z)) return false;
                    for (int y = 1; y <= p.DockHead; y++) if (Air(x, y, z)) return false;
                    Cell(ox, oz, face, u0 + du, p.DockD - 1, out int fx, out int fz);   // EX-1: the front cell in the wall cell's street chunk
                    if (!SameBlock(p, fx, fz, x, z)) return false;
                }
                Cell(ox, oz, face, u0, 0, out int ax, out int az); Cell(ox, oz, face, u0 + p.DockW - 1, p.DockD - 1, out int bx, out int bz);
                Cell(ox, oz, face, u0, p.DockD, out int px, out int pz); Cell(ox, oz, face, u0 + p.DockW - 1, p.DockD + p.DockApron - 1, out int qx, out int qz);
                dock = new GroundDock
                {
                    Rect = new Rect2(Math.Min(ax, bx), Math.Min(az, bz), Math.Max(ax, bx) + 1, Math.Max(az, bz) + 1),
                    Apron = new Rect2(Math.Min(px, qx), Math.Min(pz, qz), Math.Max(px, qx) + 1, Math.Max(pz, qz) + 1),
                    Face = face, Bay = bay, H = p.DockH,
                };
                return true;
            }

            int FreeMargin(Rect2 hall, int face)
            {
                FaceOrigin(hall, face, out int ox, out int oz, out int len);
                int n = 0;
                for (int u = 0; u < len; u++)
                    for (int o = 0; o < p.HallMargin; o++)
                    {
                        Cell(ox, oz, face, u, o, out int x, out int z);
                        if (In(x, z) && !Kept(x, z) && Air(x, 1, z) && Floor(x, z) != 0) n++;
                    }
                return n;
            }

            public void PlaceDocks()
            {
                if (p.DockPerHall <= 0) return;
                for (int hi = 0; hi < f.Halls.Count; hi++)
                {
                    var hall = f.Halls[hi];
                    var order = new List<int[]>();   // (free margin, face)
                    for (int face = 0; face < 4; face++) order.Add(new[] { FreeMargin(hall, face), face });
                    order.Sort((a, b) => a[0] != b[0] ? b[0].CompareTo(a[0]) : a[1].CompareTo(b[1]));
                    int placed = 0;
                    foreach (var fo in order)
                    {
                        if (placed >= p.DockPerHall) break;
                        int face = fo[1];
                        FaceOrigin(hall, face, out _, out _, out int len);
                        Face(p, len, out _, out int bays);
                        var fits = new List<GroundDock>();
                        for (int b = 1; b <= bays - 3; b++)   // KitPlan's roller picks: never the corner bay, one bay off the far corner
                        {
                            if (!DockFits(hall, face, b, out var d)) continue;
                            bool clash = false;
                            foreach (var o in f.Docks) if (o.Rect.Grow(p.DockSide).Overlaps(d.Rect)) clash = true;
                            if (!clash) fits.Add(d);
                        }
                        if (fits.Count == 0) continue;
                        var dock = fits[Range(0, fits.Count - 1)];
                        dock.Hall = hi;
                        g.FillBox(dock.Rect.X0 * v, v, dock.Rect.Z0 * v, dock.Rect.X1 * v, v + dock.H * v, dock.Rect.Z1 * v, Ink.Stone);   // y in voxels: the first metre over the floor
                        f.Docks.Add(dock);
                        placed++;
                    }
                }
            }

            // ---- wall trenches

            // A metre along a face's trench line takes the trench: the two cut cells are free street, the two rims are floor with air over
            // them, nothing is kept there, no dock is near, and the floor cell draws a trench.
            bool TrenchOk(int face, int line, int a)
            {
                bool ax = face == North || face == South;
                for (int k = -2; k <= 1; k++)
                {
                    int b = line + k, x = ax ? a : b, z = ax ? b : a;
                    if (!In(x, z) || !Air(x, 1, z)) return false;
                    bool cut = k == -1 || k == 0;
                    byte fl = Floor(x, z);
                    if (cut ? fl != Ink.Street : fl == 0) return false;
                    if (!cut) continue;
                    if (Kept(x, z) || !CellOk(x, z)) return false;
                    foreach (var d in f.Docks) if (d.Rect.Grow(p.TrenchGapDock).Contains(x, z) || d.Apron.Grow(p.TrenchGapDock).Contains(x, z)) return false;
                }
                return true;
            }

            public void PlaceTrenches()
            {
                var rects = TrenchRects(f);
                for (int hi = 0; hi < rects.Count; hi++)
                {
                    var r = rects[hi]; building = hi >= f.Halls.Count;
                    for (int face = 0; face < 4; face++)
                    {
                        bool ax = face == North || face == South;
                        int line = face == North ? r.Z1 + p.TrenchOff : face == South ? r.Z0 - p.TrenchOff : face == East ? r.X1 + p.TrenchOff : r.X0 - p.TrenchOff;
                        // the cut cells are line - 1 and line, offsets TrenchOff - 1 and TrenchOff from the face; the run's centre line is the metre line `line`
                        int a0 = (ax ? r.X0 : r.Z0) + 2, a1 = (ax ? r.X1 : r.Z1) - 2, run0 = -1;
                        for (int a = a0; a <= a1; a++)
                        {
                            bool ok = a < a1 && TrenchOk(face, line, a);
                            if (ok) { if (run0 < 0) run0 = a; continue; }
                            if (run0 >= 0 && a - run0 >= p.TrenchMin) Run(ax, line, run0, a, hi, face);
                            run0 = -1;
                        }
                    }
                }
            }

            // One run: TrenchKeep at both ends, then grates and open lengths alternating from the stream; grates at most GrateMaxPct of the
            // middle or the run rolls once more, then it is all grate.
            void Run(bool ax, int line, int a0, int a1, int hall, int face)
            {
                int lo = a0 + p.TrenchKeep, hi = a1 - p.TrenchKeep, mid = hi - lo;
                List<int[]> open = null;
                for (int roll = 0; roll < 2 && open == null; roll++)
                {
                    var o = new List<int[]>(); int pos = lo, cut = 0;
                    while (pos < hi)
                    {
                        pos += Range(p.GrateLo, p.GrateHi);
                        if (pos >= hi) break;
                        int len = Math.Min(Range(p.OpenLo, p.OpenHi), hi - pos);
                        if (len < p.OpenLo) break;
                        o.Add(new[] { pos, pos + len }); cut += len; pos += len;
                    }
                    if (mid > 0 && (long)(mid - cut) * 100 <= (long)p.GrateMaxPct * mid) open = o;
                }
                open = open ?? new List<int[]>();
                foreach (var s in open)
                    for (int a = s[0]; a < s[1]; a++)
                        for (int b = line - 1; b <= line; b++)
                        {
                            int x = ax ? a : b, z = ax ? b : a;
                            g.FillBox(x * v, 0, z * v, (x + 1) * v, v, (z + 1) * v, 0);   // the floor metre, y 0 to v voxels
                        }
                f.Trenches.Add(new GroundTrenchRun { AlongX = ax, Line = line, A0 = a0, A1 = a1, Hall = hall, Face = face, Open = open });
            }
        }
    }
}
