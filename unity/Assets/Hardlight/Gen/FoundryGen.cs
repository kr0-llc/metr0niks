using System;
using System.Collections.Generic;

namespace Hardlight.Gen
{
    // Marks the Foundry adds. Same names and order as the MarkKind members the build plan appends after `plaza` merges
    // (Gate, Site, Support, Perch, Vat, Chimney, Vent, Depot, Dock, Pickup), so the hookup is a by-name map.
    public enum FoundryMarkKind { Gate, Site, Support, Perch, Vat, Chimney, Vent, Depot, Dock, Pickup }

    // A Foundry point of interest in whole metres (y up from the street top). Ref: the gate or site index it belongs to, or -1.
    public struct FoundryMark
    {
        public FoundryMarkKind Kind; public int X, Y, Z, Ref;
        public FoundryMark(FoundryMarkKind k, int x, int y, int z, int r = -1) { Kind = k; X = x; Y = y; Z = z; Ref = r; }
    }

    // What FoundryGen draws: the RaidLevel the sim and views already read (grid, Route, Extract, standard marks), plus the Foundry's
    // own layout facts and the mission layout. Until `plaza` merges, Mission and Profile live here, not on RaidLevel (BOARD hand-off).
    public sealed class FoundryLevel
    {
        public RaidLevel Level;
        public DistrictProfile Profile;
        public MissionLayout Mission;
        public readonly List<FoundryMark> Marks = new List<FoundryMark>();     // layout marks: vats, pits (Vat at y 0), chimney, vents, perches, supports
        public readonly List<int[]> Pits = new List<int[]>();                  // ladle pit centres (x, z), PitSize square
        public readonly List<int[]> Perches = new List<int[]>();               // tall-gantry perch decks: centre x, deck top y, centre z
        public readonly List<Rect2> Halls = new List<Rect2>();
        public readonly List<Rect2> StateRects = new List<Rect2>();            // where the State's red (AwnRed, until the look slice adds GovRed) may stand
        public Rect2 ChimneyFall;                                              // the stack's footprint once it has fallen due east
        public Rect2 Tunnel;                                                   // the service tunnel's clear inside
        public int[] T;                                                        // the uplink terminal (x, y, z)
        public int Draws;                                                      // layout draws taken (a cheap check that the stream did not change)
    }

    // The Foundry Belt (op 2): a 600 x 480 m district from a seed (design/city-planning.md section 12, TDD-D38). Integer maths and
    // SplitMix64 draws only; every number is a DistrictProfile field. The streets, zones and set pieces are the profile's; the seed
    // draws hall sizes and roofs, stack and tower heights, perch heights, pit angles and props. MissionSites then places the raids'
    // spots on their own stream (TDD-D39). RaidGen (the Undercity) is untouched.
    public static class FoundryGen
    {
        // cos and sin of 0, 15, ..., 345 degrees, times 1000 (integer: no trig in Gen).
        public static readonly int[] Cos = { 1000, 966, 866, 707, 500, 259, 0, -259, -500, -707, -866, -966, -1000, -966, -866, -707, -500, -259, 0, 259, 500, 707, 866, 966 };
        public static readonly int[] Sin = { 0, 259, 500, 707, 866, 966, 1000, 966, 866, 707, 500, 259, 0, -259, -500, -707, -866, -966, -1000, -966, -866, -707, -500, -259 };

        public static FoundryLevel Generate(int seed, int v = 1) => Generate(seed, v, DistrictProfile.Foundry);

        public static FoundryLevel Generate(int seed, int v, DistrictProfile p)
        {
            if (v < 1) throw new ArgumentException("voxels per metre must be 1 or more");
            if (p == null || p.Id != ProfileId.FoundryBelt) throw new ArgumentException("FoundryGen draws the Foundry Belt profile");
            var b = new B(seed, v, p);
            b.Build();
            b.G.MarkAllDirty();
            b.F.Mission = MissionSites.Place(b.F.Level, p, seed);
            return b.F;
        }

        // The rail spur as rectangles, one per leg, RailW wide round the centreline (corners filled).
        public static List<Rect2> RailBand(DistrictProfile p)
        {
            var o = new List<Rect2>(); int h = p.RailW / 2;
            for (int i = 0; i + 1 < p.Rail.Length; i++)
            {
                int[] a = p.Rail[i], c = p.Rail[i + 1];
                o.Add(new Rect2(Math.Min(a[0], c[0]) - h, Math.Min(a[1], c[1]) - h, Math.Max(a[0], c[0]) + h, Math.Max(a[1], c[1]) + h));
            }
            return o;
        }

        // A gate's plaza: PlazaSize centred on its route point.
        public static Rect2 Plaza(DistrictProfile p, int gate)
        {
            int[] c = p.ConvoyRoute[p.GateAt[gate]], s = p.PlazaSize[gate];
            return new Rect2(c[0] - s[0] / 2, c[1] - s[1] / 2, c[0] + s[0] - s[0] / 2, c[1] + s[1] - s[1] / 2);
        }

        // The slag yard's clear disc as its bounding square.
        public static Rect2 DiscSquare(DistrictProfile p)
        {
            int r = p.ExtractR + p.DiscMargin;
            return new Rect2(p.T[0] - r, p.T[1] - r, p.T[0] + r + 1, p.T[1] + r + 1);
        }

        // Twice the distance from (cx, cz) to the middle of cell (x, z), squared: the integer circle test RaidGen uses.
        public static long Dd(int x, int z, int cx, int cz) { long dx = 2 * x + 1 - 2 * cx, dz = 2 * z + 1 - 2 * cz; return dx * dx + dz * dz; }

        // c * r / 1000 rounded half away from zero (c from Cos or Sin): a point r metres out along a compass slot.
        public static int Along(int c, int r) => (c * r + (c >= 0 ? 500 : -500)) / 1000;

        public static int ISqrt(long n)
        {
            if (n <= 0) return 0;
            long r = n, q = (r + 1) / 2;
            while (q < r) { r = q; q = (r + n / r) / 2; }
            return (int)r;
        }

        // A free square: solid floor under every cell of the (2 half + 1) square round (x, z) and rows 1..rows empty above it.
        public static bool FreeSquare(VoxelGrid g, int x, int z, int half, int rows)
        {
            int v = (int)g.VoxPerM;
            for (int zz = (z - half) * v; zz <= (z + half) * v; zz++)
                for (int xx = (x - half) * v; xx <= (x + half) * v; xx++)
                {
                    if (!g.InBounds(xx, 0, zz) || g.Get(xx, 0, zz) == 0) return false;
                    for (int y = 1; y <= rows * v; y++) if (g.Get(xx, y, zz) != 0) return false;
                }
            return true;
        }

        // The mech walk with the profile's numbers: RaidGen.Walkable with the clearance, half footprint and drop as arguments
        // (the Foundry walks with RaidGen.Clear, 11 m, what the nav bakes, and a 7 m footprint for the 6 m mech). Returns the reached cells, indexed like the grid.
        // Pass a buffer (any earlier result for a grid of the same size) to reuse it: it is cleared, not reallocated (28 M cells).
        public static bool[] Walk(VoxelGrid g, int[] from, int clearM, int footM, int maxDropM, bool[] seen = null)
        {
            int v = (int)g.VoxPerM, clear = clearM * v, foot = footM * v, maxDrop = maxDropM * v;
            if (seen == null || seen.Length != g.W * g.H * g.D) seen = new bool[g.W * g.H * g.D];
            else Array.Clear(seen, 0, seen.Length);
            bool Stand(int x, int y, int z)
            {
                if (g.Get(x, y - 1, z) == 0) return false;
                for (int k = 0; k < clear; k++) if (g.Get(x, y + k, z) != 0) return false;
                for (int dz = -foot; dz <= foot; dz++)
                    for (int dx = -foot; dx <= foot; dx++)
                    {
                        if (!g.InBounds(x + dx, 0, z + dz)) return false;
                        for (int k = v; k < clear; k++) if (g.Get(x + dx, y + k, z + dz) != 0) return false;
                    }
                return true;
            }
            var q = new Queue<int>();
            int sx = from[0] * v, sz = from[2] * v;
            for (int y = 1; y < g.H; y++) if (Stand(sx, y, sz)) { int i0 = g.Index(sx, y, sz); q.Enqueue(i0); seen[i0] = true; break; }
            int[] dxs = { 1, -1, 0, 0 }, dzs = { 0, 0, 1, -1 };
            int plane = g.W * g.D;
            while (q.Count > 0)
            {
                int i = q.Dequeue(), y = i / plane, r = i - y * plane, z = r / g.W, x = r - z * g.W;
                for (int k = 0; k < 4; k++)
                {
                    int nx = x + dxs[k], nz = z + dzs[k];
                    if (nx < 0 || nz < 0 || nx >= g.W || nz >= g.D) continue;
                    for (int ny = Math.Min(g.H - 1, y + v); ny >= Math.Max(1, y - maxDrop); ny--)
                    {
                        if (g.Get(nx, ny - 1, nz) == 0) continue;
                        if (Stand(nx, ny, nz)) { int j = g.Index(nx, ny, nz); if (!seen[j]) { seen[j] = true; q.Enqueue(j); } }
                        break;
                    }
                }
            }
            return seen;
        }

        sealed class B
        {
            public readonly VoxelGrid G; public readonly FoundryLevel F = new FoundryLevel(); public readonly RaidLevel Lv = new RaidLevel();
            readonly DistrictProfile p; readonly int v; Rng R;   // never readonly: Rng is a mutable struct
            readonly List<Rect2> keep = new List<Rect2>();       // what random fill (halls, stacks, bollards) must stay off

            public B(int seed, int v, DistrictProfile p)
            {
                this.p = p; this.v = v;
                R = new Rng(unchecked(seed * 31 + 7));
                G = new VoxelGrid(p.L * v, p.H * v + 1, p.D * v, v);
                Lv.Seed = seed; Lv.VoxPerM = v; Lv.Grid = G;
                F.Level = Lv; F.Profile = p;
            }

            int Range(int lo, int hiIncl) { F.Draws++; return R.Range(lo, hiIncl + 1); }
            bool Pct(int pc) { F.Draws++; return R.Range(0, 100) < pc; }
            byte Pick(params byte[] a) { F.Draws++; return a[R.Range(0, a.Length)]; }

            void Box(int x, int y, int z, int w, int h, int d, byte c) =>
                G.FillBox(x * v, 1 + y * v, z * v, (x + w) * v, 1 + (y + h) * v, (z + d) * v, c);
            void Box(Rect2 r, int y, int h, byte c) => Box(r.X0, y, r.Z0, r.W, h, r.D, c);
            void Paint(int x, int z, int w, int d, byte c) => G.FillBox(x * v, 0, z * v, (x + w) * v, 1, (z + d) * v, c);
            void Outline(Rect2 r, byte c)
            {
                Paint(r.X0, r.Z0, r.W, 1, c); Paint(r.X0, r.Z1 - 1, r.W, 1, c);
                Paint(r.X0, r.Z0, 1, r.D, c); Paint(r.X1 - 1, r.Z0, 1, r.D, c);
            }
            void AddMark(FoundryMarkKind k, int x, int y, int z, int r = -1) => F.Marks.Add(new FoundryMark(k, x, y, z, r));
            bool Free(Rect2 r) { foreach (var k in keep) if (k.Overlaps(r)) return false; return r.Inside(p.L, p.D); }

            // A round column (tower) of radius r metres round (cx, cz), from y up h metres.
            void Cylinder(int cx, int cz, int r, int y, int h, byte c)
            {
                for (int z = cz - r; z <= cz + r; z++)
                    for (int x = cx - r; x <= cx + r; x++)
                        if (Dd(x, z, cx, cz) <= 4L * r * r) Box(x, y, z, 1, h, 1, c);
            }

            public void Build()
            {
                G.FillBox(0, 0, 0, G.W, 1, G.D, Ink.Street);
                var plazas = new Rect2[p.GateAt.Length];
                for (int i = 0; i < plazas.Length; i++) plazas[i] = Plaza(p, i);
                var rail = RailBand(p);
                Rect2 disc = DiscSquare(p);
                Rect2 a1 = p.SiteAnchors[0], a2 = p.SiteAnchors[1], a3 = p.SiteAnchors[2];
                Rect2 smelterYard = p.Zones[3].Area;
                int tz0 = p.TunnelPortal[1] - p.TunnelW / 2, tz1 = tz0 + p.TunnelW;
                F.Tunnel = new Rect2(a3.X1, tz0, p.TunnelPortal[0], tz1);
                var approach = new Rect2(p.TunnelPortal[0], tz0, p.Streets[5].Area.X0, tz1);   // portal to the east lane
                int j = p.SiteJitter;

                foreach (var s in p.Streets) keep.Add(s.Area);
                keep.AddRange(rail); keep.AddRange(plazas);
                keep.Add(p.InsertPad); keep.Add(p.Depot); keep.Add(p.Dock); keep.Add(p.Pickup); keep.Add(p.YardApron); keep.Add(disc);
                keep.Add(a1.Grow(j)); keep.Add(a2.Grow(j)); keep.Add(a3.Grow(j)); keep.Add(smelterYard); keep.Add(p.Gallery);
                keep.Add(F.Tunnel.Grow(2)); keep.Add(approach); keep.Add(p.Spire); keep.Add(p.PipeRack); keep.Add(p.FreightCar);
                foreach (var s in p.Site1Steps) keep.Add(new Rect2(s[0], s[1], s[2], s[3]));
                foreach (var s in p.Site2Steps) keep.Add(new Rect2(s[0], s[1], s[2], s[3]));
                foreach (var pa in p.PerchAt) keep.Add(new Rect2(pa[0] - p.PerchDeck / 2, pa[1] - p.PerchDeck / 2, pa[0] + p.PerchDeck / 2, pa[1] + p.PerchDeck / 2).Grow(2));
                keep.Add(new Rect2(p.CraneAt[0], p.CraneAt[1], p.CraneAt[0] + 3, p.CraneAt[1] + 3));

                // ---- floor paint: rails, pads, yards, the slag yard disc and the terminal's ring
                for (int i = 0; i + 1 < p.Rail.Length; i++)
                {
                    int[] a = p.Rail[i], c = p.Rail[i + 1];
                    if (a[1] == c[1]) { int x0 = Math.Min(a[0], c[0]), x1 = Math.Max(a[0], c[0]); Paint(x0, a[1] - 3, x1 - x0 + 1, 1, Ink.Rail); Paint(x0, a[1] + 2, x1 - x0 + 1, 1, Ink.Rail); }
                    else { int z0 = Math.Min(a[1], c[1]), z1 = Math.Max(a[1], c[1]); Paint(a[0] - 3, z0, 1, z1 - z0 + 1, Ink.Rail); Paint(a[0] + 2, z0, 1, z1 - z0 + 1, Ink.Rail); }
                }
                Outline(p.InsertPad, Ink.Lane);
                Paint(p.Depot.X0, p.Depot.Z0, p.Depot.W, p.Depot.D, Ink.Pave); Outline(p.Depot, Ink.Lane);
                Paint(p.Dock.X0, p.Dock.Z0, p.Dock.W, p.Dock.D, Ink.Pave); Outline(p.Dock, Ink.Lane);
                Paint(p.Dock.X1, p.Dock.Z0, p.L - p.Dock.X1, p.Dock.D, Ink.Indigo);    // the slag barge's water
                Outline(p.Pickup, Ink.Lane);
                int tx = p.T[0], tzc = p.T[1], dr = p.ExtractR + p.DiscMargin;
                long rIn = (2 * p.TerminalPadR - 1) * (2 * p.TerminalPadR - 1), rOut = (2 * p.TerminalPadR + 1) * (2 * p.TerminalPadR + 1), rDisc = 4L * dr * dr;
                for (int z = tzc - dr; z <= tzc + dr; z++)
                    for (int x = tx - dr; x <= tx + dr; x++)
                    {
                        long dd = Dd(x, z, tx, tzc);
                        if (dd >= rIn && dd < rOut) Paint(x, z, 1, 1, Ink.PadPaint);
                        else if (dd < rDisc) Paint(x, z, 1, 1, Ink.Podium);
                    }

                // ---- scrap yard: container stacks on a grid with 20 m lanes, a loading crane; the same stacks fill the strip north of it
                byte[] boxes = { Ink.Rust, Ink.Ochre, Ink.Slate, Ink.AwnTeal };
                foreach (int[] zs in new[] { p.StackZ, p.FillerZ })
                    foreach (int sz in zs)
                        foreach (int sx in p.StackX)
                        {
                            var r = new Rect2(sx, sz, sx + p.StackW, sz + p.StackD);
                            if (!Free(r)) continue;
                            int h = Range(p.StackHLo, p.StackHHi); byte c = boxes[Range(0, boxes.Length - 1)];
                            Box(r, 0, h, c);
                            for (int y = 3; y < h; y += 3) Box(r.X0, y, r.Z0, r.W, 1, 1, Ink.Slate);   // container seams on the south face
                        }
                Box(p.CraneAt[0], 0, p.CraneAt[1], 3, p.CraneH, 3, Ink.Ochre);
                Box(p.CraneAt[0] - p.CraneJib, p.CraneH - 3, p.CraneAt[1], p.CraneJib + 3, 3, 3, Ink.Ochre);

                // ---- the slag run's aprons: bollards (1 m), never in a plaza, a crossing street, the rail band or a site's set piece
                var run = p.Streets[0].Area;
                for (int x = run.X0; x < run.X1; x += p.BollardStep)
                    foreach (int z in new[] { run.Z0 - 9, run.Z1 + 8 })
                        if (Free(new Rect2(x, z, x + 1, z + 1))) Box(x, 0, z, 1, 1, 1, Ink.Ochre);

                // ---- rail: the buffer stop at the quay and, half the time, a freight car on the east leg
                int[] end = p.Rail[p.Rail.Length - 1];
                Box(end[0] - 2, 0, end[1] - p.RailW / 2 + 2, 2, p.RailBufferH, p.RailW - 4, Ink.Rust);
                if (Pct(p.FreightPct)) { Box(p.FreightCar, 0, p.FreightH, Ink.Rust); Box(p.FreightCar.X0, p.FreightH, p.FreightCar.Z0, p.FreightCar.W, 1, p.FreightCar.D, Ink.Slate); }

                // ---- site 1, the ladle gantry: the gallery deck on three legs over the north apron, four vats, a container stair
                Box(p.Gallery, p.DeckY - p.GalleryThick, p.GalleryThick, Ink.Deck);
                for (int i = 0; i < p.GalleryLegX.Length; i++)
                {
                    int lx = p.GalleryLegX[i];
                    Box(lx, 0, p.GalleryLegZ, p.LegSize, p.DeckY - p.GalleryThick, p.LegSize, Ink.Rust);
                    AddMark(FoundryMarkKind.Support, lx + p.LegSize / 2, 0, p.GalleryLegZ + p.LegSize / 2, 0);
                }
                foreach (int vx in p.VatX)
                {
                    Box(vx, p.DeckY, p.VatZ, p.VatSize, p.VatH, p.VatSize, Ink.Ochre);
                    Box(vx + 1, p.DeckY + p.VatH - 1, p.VatZ + 1, p.VatSize - 2, 1, p.VatSize - 2, Ink.WinWarm);   // slag glow, inside the rim
                    AddMark(FoundryMarkKind.Vat, vx + p.VatSize / 2, p.DeckY, p.VatZ + p.VatSize / 2, 0);
                }
                foreach (var s in p.Site1Steps) Box(s[0], 0, s[1], s[2] - s[0], s[4], s[3] - s[1], Pick(Ink.Rust, Ink.Ochre, Ink.AwnTeal));

                // ---- site 2, the smelter yard: a walled yard with one gate east, the smelter and its 60 m stack (falls due east)
                var sy = smelterYard; int wt = p.WallT, wh = p.WallH;
                Box(sy.X0, 0, sy.Z0, sy.W, wh, wt, Ink.Rust);
                Box(sy.X0, 0, sy.Z1 - wt, sy.W, wh, wt, Ink.Rust);
                Box(sy.X0, 0, sy.Z0, wt, wh, sy.D, Ink.Rust);
                Box(sy.X1 - wt, 0, sy.Z0, wt, wh, p.YardGateZ - sy.Z0, Ink.Rust);
                Box(sy.X1 - wt, 0, p.YardGateZ + p.YardGateW, wt, wh, sy.Z1 - p.YardGateZ - p.YardGateW, Ink.Rust);
                Box(p.Smelter, 0, p.SmelterH, Ink.Rust);
                Box(p.Smelter, p.SmelterH, 1, Ink.Ochre);
                for (int z = p.Smelter.Z0 + 2; z < p.Smelter.Z1 - 2; z += 4) { Box(p.Smelter.X0, 8, z, 1, 2, 2, Ink.WinWarm); Box(p.Smelter.X1 - 1, 8, z, 1, 2, 2, Ink.WinWarm); }
                Box(p.Stack, 0, p.ChimneyH, Ink.Rust);
                for (int y = 12; y < p.ChimneyH; y += 12) Box(p.Stack, y, 1, Ink.Ochre);
                AddMark(FoundryMarkKind.Chimney, p.Stack.CX, 0, p.Stack.CZ, 1);
                AddMark(FoundryMarkKind.Support, p.Stack.CX, 0, p.Stack.CZ, 1);
                F.ChimneyFall = new Rect2(p.Stack.X0, p.Stack.Z0, p.Stack.CX + p.ChimneyH, p.Stack.Z1);
                foreach (var s in p.Site2Steps) Box(s[0], 0, s[1], s[2] - s[0], s[4], s[3] - s[1], Pick(Ink.Rust, Ink.Ochre, Ink.AwnTeal));

                // ---- site 3, the cooling towers: a walled pump-house compound, the covered service tunnel east, four towers, pipes
                Box(a3.X0, 0, a3.Z0, a3.W, wh, wt, Ink.Stone);
                Box(a3.X0, 0, a3.Z1 - wt, a3.W, wh, wt, Ink.Stone);
                Box(a3.X0, 0, a3.Z0, wt, wh, a3.D, Ink.Stone);
                Box(a3.X1 - wt, 0, a3.Z0, wt, wh, tz0 - a3.Z0, Ink.Stone);
                Box(a3.X1 - wt, 0, tz1, wt, wh, a3.Z1 - tz1, Ink.Stone);
                Box(p.PumpHouse, 0, p.PumpH, Ink.Stone);
                AddMark(FoundryMarkKind.Support, p.PumpHouse.CX, 0, p.PumpHouse.CZ, 2);
                int tl = p.TunnelPortal[0] - a3.X1;
                int th = p.TunnelClear + p.TunnelRoofT;   // the tunnel's walls carry its roof slab: TunnelClear of air (the streets' headroom), then the slab
                Box(a3.X1, 0, tz0 - wt, tl, th, wt, Ink.Stone);
                Box(a3.X1, 0, tz1, tl, th, wt, Ink.Stone);
                Box(a3.X1, p.TunnelClear, tz0 - wt, tl, p.TunnelRoofT, p.TunnelW + 2 * wt, Ink.Slate);
                for (int i = 0; i < p.TowerX.Length; i++)
                    for (int k = 0; k < p.TowerZ.Length; k++)
                    {
                        int r = Range(p.TowerDLo, p.TowerDHi) / 2, h = Range(p.TowerHLo, p.TowerHHi);
                        Cylinder(p.TowerX[i], p.TowerZ[k], r, 0, h * 3 / 5, Ink.Stone);
                        Cylinder(p.TowerX[i], p.TowerZ[k], r - 2, h * 3 / 5, h - h * 3 / 5, Ink.Stone);
                    }
                foreach (var pipe in p.Pipes) Box(pipe, 0, p.PipeH, Ink.Slate);
                Box(p.PipeRack, p.RackTop - 2, 2, Ink.Rail);
                Box(p.PipeRack.X0 + 2, 0, p.PipeRack.Z0 + 2, 2, p.RackTop - 2, 2, Ink.Rust);
                Box(p.PipeRack.X1 - 4, 0, p.PipeRack.Z0 + 2, 2, p.RackTop - 2, 2, Ink.Rust);

                // ---- the control spire (State: annex grey-violet, a red stripe and light ring) and its uplink tower
                Box(p.Spire, 0, p.SpireH, Ink.Indigo);
                Box(p.Spire.X0 - 1, p.StripeY, p.Spire.Z0 - 1, p.Spire.W + 2, 2, p.Spire.D + 2, Ink.AwnRed);
                int ux = p.Spire.CX - p.UplinkW / 2, uz = p.Spire.CZ - p.UplinkW / 2;
                Box(ux, p.SpireH, uz, p.UplinkW, p.UplinkTop - p.SpireH, p.UplinkW, Ink.Slate);
                Box(ux - 1, p.UplinkTop - 4, uz - 1, p.UplinkW + 2, 1, p.UplinkW + 2, Ink.AwnRed);
                F.StateRects.Add(p.Spire.Grow(2));

                // ---- the slag yard: ladle pits round the disc (floor glow; depth is the hazard slice's), radial gaps between them
                PlacePits();

                // ---- sniper perches: tall gantry decks round the yard, 64 to 110 m from T, heights drawn
                for (int i = 0; i < p.PerchAt.Length; i++)
                {
                    int px = p.PerchAt[i][0], pz = p.PerchAt[i][1], y = Range(p.PerchYLo, p.PerchYHi), hd = p.PerchDeck / 2;
                    Box(px - hd, y - 2, pz - hd, p.PerchDeck, 2, p.PerchDeck, Ink.Deck);
                    foreach (int cx in new[] { px - hd, px + hd - 2 })
                        foreach (int cz in new[] { pz - hd, pz + hd - 2 })
                            Box(cx, 0, cz, 2, y - 2, 2, Ink.Rust);
                    F.Perches.Add(new[] { px, y, pz });
                    AddMark(FoundryMarkKind.Perch, px, y, pz, i);
                }

                // ---- steam vents in the yard (marks only; D131 behaviour is slice 8)
                int vo = Range(0, 7);
                for (int k = 0; k < p.VentCount; k++)
                {
                    int s = (vo + k * (24 / Math.Max(1, p.VentCount))) % 24;
                    AddMark(FoundryMarkKind.Vent, tx + Along(Cos[s], p.VentR), 0, tzc + Along(Sin[s], p.VentR));
                }

                // ---- furnace canyons: two rows of foundry halls along 24 m canyons, kept HallMargin off every street, rail and plaza
                var ca = p.CanyonArea;
                int dA = Range(p.HallDLo, p.HallDHi), canyon = Range(p.CanyonLo, p.CanyonHi);
                int zB = ca.Z0 + dA + canyon, dB = Math.Min(Range(p.HallDLo, p.HallDHi), ca.Z1 - zB);
                foreach (var row in new[] { new[] { ca.Z0, dA }, new[] { zB, dB } })
                {
                    if (row[1] < p.HallDLo) continue;
                    for (int x = ca.X0; x + p.HallWLo <= ca.X1;)
                    {
                        int w = Math.Min(Range(p.HallWLo, p.HallWHi), ca.X1 - x);
                        int gap = Range(p.CanyonLo, p.CanyonHi);
                        if (w < p.HallWLo) break;
                        var r = new Rect2(x, row[0], x + w, row[0] + row[1]);
                        if (Free(r.Grow(p.HallMargin))) Hall(r);
                        x += w + gap;
                    }
                }
                { var r = new Rect2(p.EastHall.X0, p.EastHall.Z0, p.EastHall.X1, p.EastHall.Z1); if (Free(r.Grow(p.HallMargin))) Hall(r); }

                // ---- the RaidLevel the sim reads: route, insertion, terminal, bands (Raid's band test needs a profile switch: hookup)
                Lv.Route = new int[p.Route.Length][];
                for (int i = 0; i < p.Route.Length; i++) Lv.Route[i] = new[] { p.Route[i][0], p.PodY, p.Route[i][1] };
                Lv.Extract = new[] { tx, p.PodY, tzc };
                Lv.ExtractR = p.ExtractR;
                F.T = Lv.Extract;
                Lv.AvA = p.BandX[0]; Lv.DeckX = p.BandX[1]; Lv.DeckW = 0; Lv.AvB = p.BandX[2]; Lv.PodX = p.BandX[3];
                Lv.Streets = new[] { p.Streets[0].Area.Z0, p.Streets[1].Area.Z0, p.Streets[2].Area.Z0 };
                Lv.InsertSt = p.Streets[0].Area.Z0; Lv.PlazaSt = p.Streets[2].Area.Z0; Lv.StairSt = 0;
                Lv.RampX = 0; Lv.RampZ = 0;
                Lv.StairTop = new[] { p.YardApron.CX, p.PodY, p.YardApron.CZ }; Lv.StairFoot = Lv.StairTop;
                Lv.Marks.Add(new Mark(MarkKind.Insert, p.Insert[0], 0, p.Insert[1]));
                Lv.Marks.Add(new Mark(MarkKind.Uplink, tx, p.PodY, tzc));
                Lv.Marks.Add(new Mark(MarkKind.Extract, tx, p.PodY, tzc));
                for (int i = 1; i + 1 < p.Route.Length; i++) Lv.Marks.Add(new Mark(MarkKind.Patrol, p.Route[i][0], 0, p.Route[i][1]));
                Lv.Marks.Add(new Mark(MarkKind.Turret, p.Spire.X0 - 2, 0, p.Spire.Z0 - 2));
                Lv.Marks.Add(new Mark(MarkKind.Turret, p.Spire.X1 + 1, 0, p.Spire.Z0 - 2));
            }

            // A foundry hall: iron grey, a sawtooth roof across its long side, a row of orange furnace windows on the long faces.
            void Hall(Rect2 r)
            {
                int h = Range(p.HallHLo, p.HallHHi);
                Box(r, 0, h, Ink.Slate);
                Box(r.X0, 3, r.Z0, r.W, 1, r.D, Ink.Rust);
                for (int z = r.Z0 + 2; z + 2 <= r.Z1 - 2; z += 4) { Box(r.X0, 6, z, 1, 2, 2, Ink.WinWarm); Box(r.X1 - 1, 6, z, 1, 2, 2, Ink.WinWarm); }
                for (int z = r.Z0; z + 8 <= r.Z1; z += 8) Box(r.X0, h, z, r.W, 3, 4, Ink.Rust);
                F.Halls.Add(r);
            }

            // PitCount pits, PitSize square, centred PitRLo..PitRHi from T on the 24 compass slots: first every third slot from a drawn
            // offset (45 degrees apart), a blocked slot trying its neighbours; then, if the spire or the apron blocked one, the free slot
            // farthest round from every pit (at PitRLo or PitRHi), beside one only if nothing else fits, and PitMinApart off every pit
            // (such a pair loses its gap; F9 asks for PitGaps of them).
            // A pit never lands on the spire, a street, the yard apron, a perch or the map edge. Paint only: nothing stands up.
            void PlacePits()
            {
                var used = new bool[24]; var pits = new List<Rect2>(); int o = Range(0, 2), hs = p.PitSize / 2;
                bool Fits(int slot, int rad, bool strict, out Rect2 pit)
                {
                    int cx = p.T[0] + Along(Cos[slot], rad), cz = p.T[1] + Along(Sin[slot], rad);
                    pit = new Rect2(cx - hs, cz - hs, cx - hs + p.PitSize, cz - hs + p.PitSize);
                    if (used[slot] || !pit.Grow(1).Inside(p.L, p.D) || pit.Overlaps(p.Spire.Grow(4)) || pit.Overlaps(p.YardApron)) return false;
                    foreach (var st in p.Streets) if (pit.Overlaps(st.Area)) return false;
                    foreach (var pa in p.PerchAt) if (pit.Overlaps(new Rect2(pa[0] - p.PerchDeck, pa[1] - p.PerchDeck, pa[0] + p.PerchDeck, pa[1] + p.PerchDeck))) return false;
                    if (strict) { for (int n = -1; n <= 1; n++) if (used[(slot + n + 24) % 24]) return false; }
                    else foreach (var q in pits) if (pit.GapSq(q) < (long)p.PitMinApart * p.PitMinApart) return false;
                    return true;
                }
                void Put(int slot, Rect2 pit)
                {
                    used[slot] = true; pits.Add(pit);
                    Paint(pit.X0, pit.Z0, pit.W, pit.D, Ink.WinWarm);
                    Outline(pit, Ink.Rust);
                    F.Pits.Add(new[] { pit.X0 + hs, pit.Z0 + hs });
                    AddMark(FoundryMarkKind.Vat, pit.X0 + hs, 0, pit.Z0 + hs);
                }
                for (int k = 0; k < 24 / 3 && F.Pits.Count < p.PitCount; k++)
                {
                    int r = Range(p.PitRLo, p.PitRHi);
                    foreach (int ds in new[] { 0, 1, -1 })
                    {
                        int s = (o + 3 * k + ds + 24) % 24;
                        if (Fits(s, r, true, out var at)) { Put(s, at); break; }
                    }
                }
                while (F.Pits.Count < p.PitCount)
                {
                    int best = -1, bestD = 0; var bestPit = new Rect2();
                    for (int k = 0; k < 24; k++)
                    {
                        int s = (o + k) % 24, d = 24;
                        for (int u = 0; u < 24; u++) if (used[u]) { int a = Math.Abs(u - s); d = Math.Min(d, Math.Min(a, 24 - a)); }
                        if (d <= bestD) continue;
                        foreach (int rad in new[] { p.PitRLo, p.PitRHi })
                            if (Fits(s, rad, false, out var at)) { best = s; bestD = d; bestPit = at; break; }
                    }
                    if (best < 0) break;
                    Put(best, bestPit);
                }
            }
        }
    }
}
