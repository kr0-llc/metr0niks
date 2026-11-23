using System;
using System.Collections.Generic;

namespace Hardlight.Gen
{
    // Marks the Foundry adds. Same names and order as the MarkKind members Gate .. RoofEdge (Pit: a ladle pit in the slag yard floor,
    // apart from a Vat on the gallery deck), so Generate maps them onto RaidLevel.Marks by name.
    // GDD-D132's Convoy appends: Barricade (a lane blocker), Valve (the spill's posts), Crane (the furnace gate's hook, the plate store's
    // gantry), Train (at the rail crossing), Pocket (the plate store's lift spawns), Ambush (a leg's spawn pocket, Ref = leg), PodPad
    // (supply pod landing), SniperSpot (branch B's gantries over the west road), RoofEdge (standable roofs beside branch A's canyon street).
    // Gate marks a Convoy stop's truck spot (Ref = stop index, 1 to 8).
    public enum FoundryMarkKind { Gate, Site, Support, Perch, Vat, Chimney, Vent, Depot, Dock, Pickup, Pit, Barricade, Valve, Crane, Train, Pocket, Ambush, PodPad, SniperSpot, RoofEdge }

    // A Foundry point of interest in whole metres (y up from the street top). Ref: the gate or site index it belongs to, or -1.
    public struct FoundryMark
    {
        public FoundryMarkKind Kind; public int X, Y, Z, Ref;
        public FoundryMark(FoundryMarkKind k, int x, int y, int z, int r = -1) { Kind = k; X = x; Y = y; Z = z; Ref = r; }
    }

    // What FoundryGen draws: the RaidLevel the sim and views already read (grid, Route, Extract, standard marks), plus the Foundry's
    // own layout facts and the mission layout. Mission and Profile are also on Level (RaidLevel.Mission, RaidLevel.Profile), and every mark
    // here is copied onto Level.Marks (FoundryGen.Generate), so a District built from Level alone sees the whole Foundry.
    public sealed class FoundryLevel
    {
        public RaidLevel Level;
        public DistrictProfile Profile;
        public MissionLayout Mission;
        public readonly List<FoundryMark> Marks = new List<FoundryMark>();     // layout marks: vats, pits, chimney, vents, perches (Support marks are the mission's)
        public readonly List<int[]> Pits = new List<int[]>();                  // ladle pit centres (x, z), PitSize square
        public readonly List<int[]> Perches = new List<int[]>();               // tall-gantry perch decks: centre x, deck top y, centre z
        public readonly List<Rect2> Halls = new List<Rect2>();                 // foundry halls: the canyon rows, then the east halls (the shed is apart)
        public readonly List<int[]> BranchPerches = new List<int[]>();         // branch B's sniper gantry decks: centre x, deck top y, centre z
        public Rect2 Shed;                                                     // the flank shed west of the canyon street (zero if it did not fit)
        public readonly List<Rect2> StateRects = new List<Rect2>();            // where the State's red (AwnRed, until the look slice adds GovRed) may stand
        public Rect2 ChimneyFall;                                              // the stack's footprint once it has fallen due east
        public Rect2 Tunnel;                                                   // the service tunnel's clear inside
        public int[] T;                                                        // the uplink terminal (x, y, z)
        public int Draws;                                                      // layout draws taken (a cheap check that the stream did not change)
        // The structure pass (FoundryStructure, section 13, slice 4a): voxels on its own stream after the mission layout, so nothing above moves.
        // View facts, unhashed (the grid they wrote is what the sim hashes).
        public readonly List<Housing> Housing = new List<Housing>();           // H1 to H6 blocks as built
        public readonly List<(int A, int B)> HousingAlike = new List<(int A, int B)>();   // K5: housing pairs within 32 m alike in floors and mass that no colour could part (indices into Housing)
        public readonly List<Rect2> HousingHeld = new List<Rect2>();           // lattice strips of a housing rect held open by a mark or a keep-out (K6's forced gaps)
        public readonly List<Filler> Fillers = new List<Filler>();             // fences, yard walls, closed yard gates
        public readonly List<RoofPiece> RoofCover = new List<RoofPiece>();     // flue stacks on halls, tanks, shacks and plant on housing
        public ConveyorBridge Bridge;                                          // at most one (Built false: none fitted)
        public int StructureDraws;                                             // the structure stream's draws
        // The Convoy level (ConvoyLevel, GDD-D183): every box it wrote (x, y, z, w, h, d in metres above the floor; part bit), and the cover blocks with their route metres
        public readonly List<int[]> ConvoyBoxes = new List<int[]>();
        public readonly List<ConvoyCover> Cover = new List<ConvoyCover>();
        public int[] DeckSpot;                                                 // the dock's crane deck: centre x, top y, centre z (null: not built)
        public Rect2[] DockGates;                                              // west and east gate openings (the wall cells left open), null: not built
        // The ground pass (FoundryGround, slice F2): wall trench cuts and loading docks as voxels, on its own stream after the structure pass.
        public readonly List<GroundTrenchRun> Trenches = new List<GroundTrenchRun>();   // wall trench runs (cuts are their Open spans)
        public readonly List<GroundDock> Docks = new List<GroundDock>();                // loading docks, at most DockPerHall a hall
        public int GroundDraws;                                                // the ground stream's draws
        // The industry pass (FoundryIndustry, slice E): pipes, the ore line, cranes and the tank farm, S as voxels and D as view records,
        // on its own stream after the ground pass. View facts, unhashed (the grid they wrote is what the sim hashes).
        public readonly List<IndustryPiece> Industry = new List<IndustryPiece>();
        public readonly List<string> IndustryDropped = new List<string>();     // each piece group a keep-out dropped, and why
        public int IndustryDraws;                                              // the industry stream's draws
        // The war works (FoundryWorks, slice G): parts yards, the assembly alcove, the test yard, the siding, the section gantry and the power
        // rows, S as voxels, D as view records and the alcove as a cut, on its own stream after the industry pass. View facts, unhashed.
        public readonly List<WorksPiece> Works = new List<WorksPiece>();
        public readonly List<string> WorksDropped = new List<string>();        // each piece or group a keep-out dropped, and why
        public int WorksDraws;                                                 // the works stream's draws
    }

    // A wall trench run (slice F2): along x (a north or south hall face) or z, on the world line Line (the cut cells are Line - 1 and Line,
    // so the run's centre line is the metre boundary at Line), from A0 to A1 (metres, A1 exclusive), off building Hall's face Face (Hall
    // indexes FoundryGround.TrenchRects: the halls, then the shed and the smelter, as F1b drew them; KitPlan's face numbers: 0 north, 1 east,
    // 2 south, 3 west). Open: the cut spans (a0, a1 exclusive pairs), the floor voxel removed, 1 m deep; the
    // rest of the run (2 m at each end, the grates between) keeps its floor voxel.
    public struct GroundTrenchRun { public bool AlongX; public int Line, A0, A1, Hall, Face; public List<int[]> Open; }

    // A loading dock (slice F2): a DockH m step of voxels in Rect against hall Hall's face Face, its 8 m front on bays Bay and Bay + 1 of the
    // kit's 4 m bay lattice for that face (KitPlan.Face). Apron: the free floor in front of it.
    public struct GroundDock { public Rect2 Rect, Apron; public int Hall, Face, Bay, H; }

    public enum HousingKind : byte { Tenement, Workshop }

    // A housing block (section 13 Housing): its footprint on the 4 m lattice, which rect (1 to 6), floors of HousingFloor over a base,
    // the roof height (metres, the top band absorbs the rest) and the mass colour (an Ink index).
    public struct Housing
    {
        public Rect2 Rect; public HousingKind Kind; public int H, Floors, Height; public byte Mass;
    }

    public enum FillerKind : byte { Fence, YardWall, YardGate }
    public struct Filler { public FillerKind Kind; public Rect2 Rect; public int Height; }

    public enum RoofPieceKind : byte { FlueStack, Tank, Shack, Plant }
    // A roof cover piece (S): its footprint, the roof it stands on (y, metres) and its height. Hall: the FoundryLevel.Halls index, or -1 on housing (House: Housing index).
    public struct RoofPiece { public RoofPieceKind Kind; public Rect2 Rect; public int Y, Height, Hall, House; }

    // The conveyor bridge (section 13): BridgeW wide along x, from Rect.Z0 to Rect.Z1 over the canyon between a south-row and a north-row hall,
    // rows Bottom..Top (Top flush with the lower roof). It touches the hall it hangs from (HeldSouth: the south one) and stops Joint metres
    // short of the other, in another chunk lattice cell, so it stands while that end stands (District links by face; plain blocks).
    public struct ConveyorBridge { public bool Built; public Rect2 Rect; public int Top, Bottom, South, North, Joint; public bool HeldSouth; public Rect2 Lip; }   // Joint: bridge end to the far wall, or to the landing Lip (W 0: none; fix round W)

    // The Foundry Belt (op 2): a 600 x 480 m district from a seed (design/city-planning.md section 12, TDD-D38). Integer maths and
    // SplitMix64 draws only; every number is a DistrictProfile field. The streets, zones and set pieces are the profile's; the seed
    // draws hall sizes and roofs, stack and tower heights, perch heights, pit angles and props. MissionSites then places the raids'
    // spots on their own stream (TDD-D39). RaidGen (the Undercity) is untouched.
    public static class FoundryGen
    {
        // cos and sin of 0, 15, ..., 345 degrees, times 1000 (integer: no trig in Gen).
        public const int Slots = 24;   // the compass: 15 degree slots
        public static readonly int[] Cos = { 1000, 966, 866, 707, 500, 259, 0, -259, -500, -707, -866, -966, -1000, -966, -866, -707, -500, -259, 0, 259, 500, 707, 866, 966 };
        public static readonly int[] Sin = { 0, 259, 500, 707, 866, 966, 1000, 966, 866, 707, 500, 259, 0, -259, -500, -707, -866, -966, -1000, -966, -866, -707, -500, -259 };

        public static FoundryLevel Generate(int seed, int v = 1) => Generate(seed, v, DistrictProfile.Foundry);

        public static FoundryLevel Generate(int seed, int v, DistrictProfile p, int alert = 2)
        {
            if (v < 1) throw new ArgumentException("voxels per metre must be 1 or more");
            if (p == null || p.Id != ProfileId.FoundryBelt) throw new ArgumentException("FoundryGen draws the Foundry Belt profile");
            var b = new B(seed, v, p);
            b.Build();
            ConvoyLevel.Build(b.F, p);   // GDD-D183 (1b): the furnace bay, the dock's walls and crane deck, the route cover; no draws, before the mission layout reads the grid
            b.F.Mission = MissionSites.Place(b.F.Level, p, seed, alert);
            var lv = b.F.Level;
            lv.Mission = b.F.Mission; lv.Profile = ProfileId.FoundryBelt; lv.Foundry = b.F;   // Foundry: the layout for the kit view (unhashed)
            // the layout marks, then the mission's, onto the standard list by name (the enums share names and order)
            foreach (var m in b.F.Marks) lv.Marks.Add(new Mark(ToMark(m.Kind), m.X, m.Y, m.Z));
            foreach (var m in b.F.Mission.Marks) lv.Marks.Add(new Mark(ToMark(m.Kind), m.X, m.Y, m.Z));
            // section 13's structure, last and on its own stream: every section 12 rect, mark, mission spot and draw above is already decided (K2)
            if (p.Structure) FoundryStructure.Build(b.F, seed, b.Keep, b.Plazas);
            // slice F2's ground pass, after the structure and on its own stream: every rect, mark, spot and piece above stays as it was
            if (p.Ground) FoundryGround.Build(b.F, seed);
            // slice E's industry pass, after the ground and on its own stream: it keeps off every trench run and dock laid above
            if (p.Industry) FoundryIndustry.Build(b.F, seed);
            // slice G's war works, after the industry and on its own stream: it keeps off E's pieces and Convoy 1b's dock, plazas and cover
            if (p.Works) FoundryWorks.Build(b.F, seed);
            b.G.MarkAllDirty();
            return b.F;
        }

        // A Foundry mark kind as the MarkKind of the same name (Ref is not carried: Level.Marks has no Ref; read the FoundryLevel for it).
        public static MarkKind ToMark(FoundryMarkKind k) => (MarkKind)Enum.Parse(typeof(MarkKind), k.ToString());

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

        // A stop's plaza (the profile's table rectangle).
        public static Rect2 Plaza(DistrictProfile p, int stop) => p.StopPlaza[stop];

        // ---- route arcs: integer millimetres along a right-angled polyline (x, z) with every corner filleted at R
        // What a 90 degree fillet of radius R takes off the polyline: R (2 - pi / 2), per million (maths, not a tunable).
        public const long FilletCutPpm = 429204;

        static long CornerCutMm(int[][] q, int k, int r)
        {
            long ax = q[k][0] - q[k - 1][0], az = q[k][1] - q[k - 1][1], bx = q[k + 1][0] - q[k][0], bz = q[k + 1][1] - q[k][1];
            long cross = ax * bz - az * bx, dot = ax * bx + az * bz;
            if (cross == 0 && dot > 0) return 0;                                // straight on
            if (dot != 0) throw new ArgumentException($"the Convoy route turns other than 90 degrees at {q[k][0]},{q[k][1]}");
            return r * FilletCutPpm / 1000;
        }

        static long SegMm(int[][] q, int k) { long dx = q[k + 1][0] - q[k][0], dz = q[k + 1][1] - q[k][1]; return 1000L * ISqrt(dx * dx + dz * dz); }

        // The filleted length of a polyline in mm.
        public static long LengthMm(int[][] q, int r)
        {
            long len = 0;
            for (int k = 0; k + 1 < q.Length; k++) { len += SegMm(q, k); if (k > 0) len -= CornerCutMm(q, k, r); }
            return len;
        }

        // The filleted arc in mm from q[0] to (x, z) on the polyline (its first pass), or -1 off it. A point inside a fillet's
        // tangent run counts the corner as passed once beyond the vertex (stops keep out of fillets: FoundryGenTests F3).
        public static long ArcMm(int[][] q, int x, int z, int r)
        {
            long cum = 0;
            for (int k = 0; k + 1 < q.Length; k++)
            {
                if (k > 0) cum -= CornerCutMm(q, k, r);
                int[] a = q[k], b = q[k + 1];
                long dx = b[0] - a[0], dz = b[1] - a[1], px = x - a[0], pz = z - a[1];
                if (dx * pz - dz * px == 0 && x >= Math.Min(a[0], b[0]) && x <= Math.Max(a[0], b[0]) && z >= Math.Min(a[1], b[1]) && z <= Math.Max(a[1], b[1]))
                    return cum + 1000L * ISqrt(px * px + pz * pz);
                cum += SegMm(q, k);
            }
            return -1;
        }

        // The point (x, z) and the unit direction (dx, dz) at a filleted arc (mm) along the polyline (on the later leg where two meet).
        public static int[] PointAt(int[][] q, long arcMm, int r)
        {
            long cum = 0; int[] o = null;
            for (int k = 0; k + 1 < q.Length; k++)
            {
                if (k > 0) cum -= CornerCutMm(q, k, r);
                long len = SegMm(q, k);
                if (arcMm >= cum && arcMm <= cum + len)
                {
                    int[] a = q[k], b = q[k + 1]; long d = arcMm - cum;
                    int sx = Math.Sign(b[0] - a[0]), sz = Math.Sign(b[1] - a[1]);
                    o = new[] { a[0] + (int)((d * (b[0] - a[0]) + Math.Sign(b[0] - a[0]) * len / 2) / len), a[1] + (int)((d * (b[1] - a[1]) + Math.Sign(b[1] - a[1]) * len / 2) / len), sx, sz };
                }
                cum += len;
            }
            return o;
        }

        // Branch B as a whole polyline: A to the fork, ConvoyBranchB, then A from the rejoin.
        public static int[][] BranchB(DistrictProfile p)
        {
            var o = new List<int[]>();
            for (int i = 0; i < p.ForkAt; i++) o.Add(p.ConvoyRoute[i]);
            o.AddRange(p.ConvoyBranchB);
            for (int i = p.RejoinAt + 1; i < p.ConvoyRoute.Length; i++) o.Add(p.ConvoyRoute[i]);
            return o.ToArray();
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
                if (g.Get(x, y - 1, z) == 0 && !OverCut(x, y, z)) return false;
                for (int k = 0; k < clear; k++) if (g.Get(x, y + k, z) != 0) return false;
                for (int dz = -foot; dz <= foot; dz++)
                    for (int dx = -foot; dx <= foot; dx++)
                    {
                        if (!g.InBounds(x + dx, 0, z + dz)) return false;
                        for (int k = v; k < clear; k++) if (g.Get(x + dx, y + k, z + dz) != 0) return false;
                    }
                return true;
            }
            // over a ground cut (slice F2): the first layer over a cut floor voxel stands on the street when any cell of the foot keeps its
            // floor (Nav.OverCut's rule), so a 2 m wall trench is walked over, as RaidWorld.FloorAt does
            bool OverCut(int x, int y, int z)
            {
                if (y != 1 || g.Get(x, 0, z) != 0) return false;
                for (int dz = -foot; dz <= foot; dz++)
                    for (int dx = -foot; dx <= foot; dx++)
                        if (g.InBounds(x + dx, 0, z + dz) && g.Get(x + dx, 0, z + dz) != 0) return true;
                return false;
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
                        if (g.Get(nx, ny - 1, nz) == 0 && !OverCut(nx, ny, nz)) continue;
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
            readonly List<Rect2> keep = new List<Rect2>();       // what random fill (halls, stacks, bollards) must stay off; halls keep HallMargin from it
            readonly List<Rect2> plazas = new List<Rect2>();     // the stop plazas: fill stays off them, halls may border them
            public List<Rect2> Keep => keep; public List<Rect2> Plazas => plazas;   // the structure pass's H6 test is HallFree's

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
            bool Free(Rect2 r) { foreach (var k in plazas) if (k.Overlaps(r)) return false; foreach (var k in keep) if (k.Overlaps(r)) return false; return r.Inside(p.L, p.D); }
            bool HallFree(Rect2 r) { foreach (var k in plazas) if (k.Overlaps(r)) return false; var g = r.Grow(p.HallMargin); foreach (var k in keep) if (k.Overlaps(g)) return false; return g.Inside(p.L, p.D); }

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
                for (int i = 0; i + 1 < p.StopPlaza.Length; i++) plazas.Add(p.StopPlaza[i]);
                plazas.Add(p.QuayBerth);   // GDD-D183: the layout keeps the quay berth (the old dock) as before; the walled dock is ConvoyLevel's, after the layout, so no hall moves for it
                var rail = RailBand(p);
                Rect2 disc = DiscSquare(p);
                Rect2 a1 = p.SiteAnchors[0], a2 = p.SiteAnchors[1], a3 = p.SiteAnchors[2];
                Rect2 smelterYard = p.Zones[3].Area;
                int tz0 = p.TunnelPortal[1] - p.TunnelW / 2, tz1 = tz0 + p.TunnelW;
                F.Tunnel = new Rect2(a3.X1, tz0, p.TunnelPortal[0], tz1);
                var approach = new Rect2(p.TunnelPortal[0], tz0, p.Streets[5].Area.X0, tz1);   // portal to the east lane
                int j = 0; foreach (int sj in p.SiteJitter) j = Math.Max(j, sj);

                foreach (var s in p.Streets) keep.Add(s.Area);
                keep.AddRange(rail);
                keep.Add(p.InsertPad); keep.Add(p.Depot); keep.Add(p.QuayBerth); keep.Add(p.DockQuayMouth);   // 1b: the walled Dock is not a layout keep (it sits on the apron street, kept already; ConvoyLevel builds it)
                keep.Add(p.Pickup); keep.Add(p.YardApron); keep.Add(disc);
                keep.Add(a1.Grow(j)); keep.Add(a2.Grow(j)); keep.Add(a3.Grow(j)); keep.Add(smelterYard); keep.Add(p.Gallery);
                keep.Add(F.Tunnel.Grow(p.KeepM)); keep.Add(approach); keep.Add(p.Spire); keep.Add(p.PipeRack); keep.Add(p.FreightCar);
                foreach (var s in p.Site1Steps) keep.Add(new Rect2(s[0], s[1], s[2], s[3]));
                foreach (var s in p.Site2Steps) keep.Add(new Rect2(s[0], s[1], s[2], s[3]));
                foreach (var pa in p.PerchAt) keep.Add(new Rect2(pa[0] - p.PerchDeck / 2, pa[1] - p.PerchDeck / 2, pa[0] + p.PerchDeck / 2, pa[1] + p.PerchDeck / 2).Grow(p.KeepM));
                keep.Add(new Rect2(p.CraneAt[0], p.CraneAt[1], p.CraneAt[0] + p.CraneW, p.CraneAt[1] + p.CraneW));
                foreach (var pa in p.BPerchAt) keep.Add(new Rect2(pa[0] - p.PerchDeck / 2, pa[1] - p.PerchDeck / 2, pa[0] + p.PerchDeck / 2, pa[1] + p.PerchDeck / 2).Grow(p.KeepM));
                keep.Add(p.ScaleHouse);

                // ---- floor paint: rails, pads, yards, the slag yard disc and the terminal's ring
                for (int i = 0; i + 1 < p.Rail.Length; i++)
                {
                    int[] a = p.Rail[i], c = p.Rail[i + 1];
                    if (a[1] == c[1]) { int x0 = Math.Min(a[0], c[0]), x1 = Math.Max(a[0], c[0]); Paint(x0, a[1] - 3, x1 - x0 + 1, 1, Ink.Rail); Paint(x0, a[1] + 2, x1 - x0 + 1, 1, Ink.Rail); }
                    else { int z0 = Math.Min(a[1], c[1]), z1 = Math.Max(a[1], c[1]); Paint(a[0] - 3, z0, 1, z1 - z0 + 1, Ink.Rail); Paint(a[0] + 2, z0, 1, z1 - z0 + 1, Ink.Rail); }
                }
                Outline(p.InsertPad, Ink.Lane);
                Paint(p.Depot.X0, p.Depot.Z0, p.Depot.W, p.Depot.D, Ink.Pave); Outline(p.Depot, Ink.Lane);
                Paint(p.Dock.X0, p.Dock.Z0, p.Dock.W, p.Dock.D, Ink.Pave); Outline(p.Dock, Ink.Lane);   // 1b: the walled dock bay (ConvoyLevel builds its walls)
                Paint(p.QuayBerth.X0, p.QuayBerth.Z0, p.QuayBerth.W, p.QuayBerth.D, Ink.Pave); Outline(p.QuayBerth, Ink.Lane);   // the quay berth (the old dock): the avenue and dock road still end on it
                Paint(p.QuayBerth.X1, p.QuayBerth.Z0, p.L - p.QuayBerth.X1, p.QuayBerth.D, Ink.Indigo);    // the slag barge's water
                Outline(p.Pickup, Ink.Lane);
                foreach (var pad in new[] { p.PodPad, p.PodPadB }) { Paint(pad.X0, pad.Z0, pad.W, pad.D, Ink.Pave); Outline(pad, Ink.Lane); }
                Paint(p.Cache.X0, p.Cache.Z0, p.Cache.W, p.Cache.D, Ink.Ochre);   // the refuel cache: a painted bay on the east lane (a box would block the street)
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
                int cw = p.CraneW;
                Box(p.CraneAt[0], 0, p.CraneAt[1], cw, p.CraneH, cw, Ink.Ochre);
                Box(p.CraneAt[0] - p.CraneJib, p.CraneH - cw, p.CraneAt[1], p.CraneJib + cw, cw, cw, Ink.Ochre);

                // ---- the slag run's aprons: bollards (1 m), never in a plaza, a crossing street, the rail band or a site's set piece
                var run = p.Streets[0].Area;
                for (int x = run.X0; x < run.X1; x += p.BollardStep)
                    foreach (int z in new[] { run.Z0 - p.BollardSouthOff, run.Z1 + p.BollardNorthOff })
                        if (Free(new Rect2(x, z, x + 1, z + 1))) Box(x, 0, z, 1, 1, 1, Ink.Ochre);

                // ---- rail: the buffer stop at the quay and, half the time, a freight car on the east leg
                int[] end = p.Rail[p.Rail.Length - 1];
                Box(end[0] - 2, 0, end[1] - p.RailW / 2 + 2, 2, p.RailBufferH, p.RailW - 4, Ink.Rust);
                if (Pct(p.FreightPct)) { Box(p.FreightCar, 0, p.FreightH, Ink.Rust); Box(p.FreightCar.X0, p.FreightH, p.FreightCar.Z0, p.FreightCar.W, 1, p.FreightCar.D, Ink.Slate); }

                // ---- Convoy fixtures: the weigh-gate's scale house (State: a red band), the plate store's gantry crane
                Box(p.ScaleHouse, 0, p.ScaleH - 1, Ink.Slate);
                Box(p.ScaleHouse, p.ScaleH - 1, 1, Ink.AwnRed);
                F.StateRects.Add(p.ScaleHouse);
                int gl = p.GantryLeg, gx0 = int.MaxValue, gz0 = int.MaxValue, gx1 = 0, gz1 = 0;
                foreach (var leg in p.GantryLegs)
                {
                    Box(leg[0], 0, leg[1], gl, p.DeckY - p.GantryDeckT, gl, Ink.Rust);
                    gx0 = Math.Min(gx0, leg[0]); gz0 = Math.Min(gz0, leg[1]); gx1 = Math.Max(gx1, leg[0] + gl); gz1 = Math.Max(gz1, leg[1] + gl);
                }
                Box(gx0, p.DeckY - p.GantryDeckT, gz0, gx1 - gx0, p.GantryDeckT, gz1 - gz0, Ink.Ochre);

                // ---- site 1, the ladle gantry: the gallery deck on three legs over the north apron, four vats, a container stair
                Box(p.Gallery, p.DeckY - p.GalleryThick, p.GalleryThick, Ink.Deck);
                for (int i = 0; i < p.GalleryLegX.Length; i++)
                {
                    int lx = p.GalleryLegX[i];
                    Box(lx, 0, p.GalleryLegZ, p.LegSize, p.DeckY - p.GalleryThick, p.LegSize, Ink.Rust);   // Support marks: MissionSites owns them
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
                F.ChimneyFall = new Rect2(p.Stack.X0, p.Stack.Z0, p.Stack.CX + p.ChimneyH, p.Stack.Z1);
                foreach (var s in p.Site2Steps) Box(s[0], 0, s[1], s[2] - s[0], s[4], s[3] - s[1], Pick(Ink.Rust, Ink.Ochre, Ink.AwnTeal));

                // ---- site 3, the cooling towers: a walled pump-house compound, the covered service tunnel east, four towers, pipes
                Box(a3.X0, 0, a3.Z0, a3.W, wh, wt, Ink.Stone);
                Box(a3.X0, 0, a3.Z1 - wt, a3.W, wh, wt, Ink.Stone);
                Box(a3.X0, 0, a3.Z0, wt, wh, a3.D, Ink.Stone);
                Box(a3.X1 - wt, 0, a3.Z0, wt, wh, tz0 - a3.Z0, Ink.Stone);
                Box(a3.X1 - wt, 0, tz1, wt, wh, a3.Z1 - tz1, Ink.Stone);
                Box(p.PumpHouse, 0, p.PumpH, Ink.Stone);
                int tl = p.TunnelPortal[0] - a3.X1;
                int th = p.TunnelClear + p.TunnelRoofT;   // the tunnel's walls carry its roof slab: TunnelClear of air (the streets' headroom), then the slab
                Box(a3.X1, 0, tz0 - wt, tl, th, wt, Ink.Stone);
                Box(a3.X1, 0, tz1, tl, th, wt, Ink.Stone);
                Box(a3.X1, p.TunnelClear, tz0 - wt, tl, p.TunnelRoofT, p.TunnelW + 2 * wt, Ink.Slate);
                for (int i = 0; i < p.TowerX.Length; i++)
                    for (int k = 0; k < p.TowerZ.Length; k++)
                    {
                        int r = Range(p.TowerDLo, p.TowerDHi) / 2, h = Range(p.TowerHLo, p.TowerHHi);
                        int waist = h * p.TowerWaistPct / 100;
                        Cylinder(p.TowerX[i], p.TowerZ[k], r, 0, waist, Ink.Stone);
                        Cylinder(p.TowerX[i], p.TowerZ[k], r - p.TowerWaistIn, waist, h - waist, Ink.Stone);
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
                    int dt = p.PerchDeckT, lg = p.PerchLeg;
                    Box(px - hd, y - dt, pz - hd, p.PerchDeck, dt, p.PerchDeck, Ink.Deck);
                    foreach (int cx in new[] { px - hd, px + hd - lg })
                        foreach (int cz in new[] { pz - hd, pz + hd - lg })
                            Box(cx, 0, cz, lg, y - dt, lg, Ink.Rust);
                    F.Perches.Add(new[] { px, y, pz });
                    AddMark(FoundryMarkKind.Perch, px, y, pz, i);
                }

                // ---- branch B's sniper gantries west of the west road, heights drawn
                for (int i = 0; i < p.BPerchAt.Length; i++)
                {
                    int px = p.BPerchAt[i][0], pz = p.BPerchAt[i][1], y = Range(p.BPerchYLo, p.BPerchYHi), hd = p.PerchDeck / 2;
                    int dt = p.PerchDeckT, lg = p.PerchLeg;
                    Box(px - hd, y - dt, pz - hd, p.PerchDeck, dt, p.PerchDeck, Ink.Deck);
                    foreach (int cx in new[] { px - hd, px + hd - lg })
                        foreach (int cz in new[] { pz - hd, pz + hd - lg })
                            Box(cx, 0, cz, lg, y - dt, lg, Ink.Rust);
                    F.BranchPerches.Add(new[] { px, y, pz });
                    AddMark(FoundryMarkKind.SniperSpot, px, y, pz, i);
                }

                // ---- steam vents in the yard (marks only; D131 behaviour is slice 8)
                int vstep = Slots / Math.Max(1, p.VentCount), vo = Range(0, vstep - 1);   // vents evenly round the yard from a drawn slot
                for (int k = 0; k < p.VentCount; k++)
                {
                    int s = (vo + k * vstep) % Slots;
                    AddMark(FoundryMarkKind.Vent, tx + Along(Cos[s], p.VentR), 0, tzc + Along(Sin[s], p.VentR));
                }

                // ---- furnace canyons: two rows of foundry halls along 24 m canyons, kept HallMargin off every street, rail and plaza
                var ca = p.CanyonArea;
                int dA = Range(p.HallDLo, p.HallDHi), canyon = Range(p.CanyonLo, p.CanyonHi);
                int zB = ca.Z0 + dA + canyon, dB = Math.Min(Range(p.HallDLo, p.HallDHi), ca.Z1 - zB);
                var rows = new[] { new[] { ca.Z0, dA }, new[] { zB, dB } };
                for (int ri = 0; ri < rows.Length; ri++)
                {
                    int[] row = rows[ri];
                    if (row[1] < p.HallDLo) continue;
                    for (int x = ca.X0, col = 0; x + p.HallWLo <= ca.X1; col++)
                    {
                        int w = Math.Min(Range(p.HallWLo, p.HallWHi), ca.X1 - x);
                        int gap = Range(p.CanyonLo, p.CanyonHi);
                        if (w < p.HallWLo) break;
                        var r = new Rect2(x, row[0], x + w, row[0] + row[1]);
                        if (HallFree(r))
                        {
                            int h = Hall(r);
                            if (col == 0) AddMark(FoundryMarkKind.RoofEdge, r.X0 + p.RoofEdgeIn, h + p.ToothH, r.Z0 + p.RoofEdgeIn, ri);   // a tooth top on the canyon street side
                        }
                        x += w + gap;
                    }
                }
                for (int i = 0; i < p.EastHalls.Length; i++)                // east of the spine: the first always, the others some raids
                {
                    var r = p.EastHalls[i];
                    if (HallFree(r) && (i == 0 || Pct(p.HallExtraPct))) Hall(r);
                }
                {                                                          // the flank shed: west of the canyon street, flat roof (a standable edge)
                    var sa = p.ShedArea;
                    int d = Range(p.ShedDLo, p.ShedDHi), z0 = Range(sa.Z0, sa.Z1 - d), h = Range(p.ShedHLo, p.ShedHHi);
                    var r = new Rect2(sa.X0, z0, sa.X1, z0 + d);
                    if (HallFree(r))
                    {
                        Box(r, 0, h, Ink.Slate);
                        Box(r.X0, p.HallBandY, r.Z0, r.W, 1, r.D, Ink.Rust);
                        F.Shed = r;
                        AddMark(FoundryMarkKind.RoofEdge, r.X1 - p.RoofEdgeIn, h, r.CZ, 2);
                    }
                }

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
            int Hall(Rect2 r)
            {
                int h = Range(p.HallHLo, p.HallHHi);
                Box(r, 0, h, Ink.Slate);
                Box(r.X0, p.HallBandY, r.Z0, r.W, 1, r.D, Ink.Rust);
                for (int z = r.Z0 + 2; z + 2 <= r.Z1 - 2; z += 4) { Box(r.X0, 6, z, 1, 2, 2, Ink.WinWarm); Box(r.X1 - 1, 6, z, 1, 2, 2, Ink.WinWarm); }
                for (int z = r.Z0; z + p.ToothPitch <= r.Z1; z += p.ToothPitch) Box(r.X0, h, z, r.W, p.ToothH, p.ToothD, Ink.Rust);
                F.Halls.Add(r);
                return h;
            }

            // PitCount pits, PitSize square, centred PitRLo..PitRHi from T on the 24 compass slots: first every third slot from a drawn
            // offset (45 degrees apart), a blocked slot trying its neighbours; then, if the spire or the apron blocked one, the free slot
            // farthest round from every pit (at PitRLo or PitRHi), beside one only if nothing else fits, and PitMinApart off every pit
            // (such a pair loses its gap; F9 asks for PitGaps of them).
            // A pit never lands on the spire, a street, the yard apron, a perch or the map edge. Paint only: nothing stands up.
            void PlacePits()
            {
                var used = new bool[Slots]; var pits = new List<Rect2>(); int o = Range(0, p.PitStride - 1), hs = p.PitSize / 2;
                bool Fits(int slot, int rad, bool strict, out Rect2 pit)
                {
                    int cx = p.T[0] + Along(Cos[slot], rad), cz = p.T[1] + Along(Sin[slot], rad);
                    pit = new Rect2(cx - hs, cz - hs, cx - hs + p.PitSize, cz - hs + p.PitSize);
                    if (used[slot] || !pit.Grow(p.PitEdgeM).Inside(p.L, p.D) || pit.Overlaps(p.Spire.Grow(p.PitSpireM)) || pit.Overlaps(p.YardApron)) return false;
                    foreach (var st in p.Streets) if (pit.Overlaps(st.Area)) return false;
                    foreach (var pa in p.PerchAt) if (pit.Overlaps(new Rect2(pa[0] - p.PerchDeck, pa[1] - p.PerchDeck, pa[0] + p.PerchDeck, pa[1] + p.PerchDeck))) return false;
                    if (strict) { for (int n = -1; n <= 1; n++) if (used[(slot + n + Slots) % Slots]) return false; }
                    else foreach (var q in pits) if (pit.GapSq(q) < (long)p.PitMinApart * p.PitMinApart) return false;
                    return true;
                }
                void Put(int slot, Rect2 pit)
                {
                    used[slot] = true; pits.Add(pit);
                    Paint(pit.X0, pit.Z0, pit.W, pit.D, Ink.WinWarm);
                    Outline(pit, Ink.Rust);
                    F.Pits.Add(new[] { pit.X0 + hs, pit.Z0 + hs });
                    AddMark(FoundryMarkKind.Pit, pit.X0 + hs, 0, pit.Z0 + hs);
                }
                for (int k = 0; k < Slots / p.PitStride && F.Pits.Count < p.PitCount; k++)
                {
                    int r = Range(p.PitRLo, p.PitRHi);
                    foreach (int ds in new[] { 0, 1, -1 })
                    {
                        int s = (o + p.PitStride * k + ds + Slots) % Slots;
                        if (Fits(s, r, true, out var at)) { Put(s, at); break; }
                    }
                }
                while (F.Pits.Count < p.PitCount)
                {
                    int best = -1, bestD = 0; var bestPit = new Rect2();
                    for (int k = 0; k < Slots; k++)
                    {
                        int s = (o + k) % Slots, d = Slots;
                        for (int u = 0; u < Slots; u++) if (used[u]) { int a = Math.Abs(u - s); d = Math.Min(d, Math.Min(a, Slots - a)); }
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
