using System;
using System.Collections.Generic;
using Hardlight.Gen;

namespace Hardlight.Runtime.Dressing
{
    // One kit piece on a building (whole metres; y up from the street top, so the voxel row is 1 + Y).
    // A wall piece (Face 0..3: north, east, south, west) has its origin at (X, Y, Z) on the wall plane, runs W metres along the face
    // (KitPlan.AlongX/AlongZ) and Hgt up; its relief goes out of the wall (KitPlan.OutX/OutZ). A roof piece (Face 4) has its origin at its
    // low x, low z corner, W along x and Depth along z.
    public struct KitInstance
    {
        public int Piece;                 // KitCatalog.Pieces index
        public KitSet Set;
        public KitBuilding Kind; public KitZone Zone;
        public int Building;              // KitPlanResult.Buildings index (halls in FoundryLevel.Halls order, then the shed, smelter, scale house, spire)
        public int Face, U, W, Y, Hgt;    // U: metres along the face from its start
        public int X, Z, Depth;
        public byte Mass, Trim, Tone;     // ink roles (Hardlight.Gen.Ink bytes) and the trim tone step 0..2
        public byte Wrap;                 // 1: the low end turns the corner (or is a roof piece's end at the wall), 2: the high end
        public byte Variant;              // the piece's variant (KitPlan.V*: bay styles, window sizes, the roof cap or slope, a downpipe or a run)
        public byte Join;                 // a furnace band bay: 1 its low neighbour is band too, 2 its high one (the strip runs on unbroken)
        public bool Lit;                  // a window bay whose pane is lit by day (Roll under LitPct: about one bay in six, from the seed)
        public byte Roll;                 // a scheduled pane's lit roll 0..99 (KitPlan.LitRoll; a north light's NorthRoll): its vertex alpha (HlLook.KitRollAlpha), so the
                                          // glow material's night window schedule (_KitWin) lights it as the share rises from 16 % by day to 45 % at night
        public bool Flat;                 // K10: it faces a guarded cell under 12 m, so it draws as the flat skin (no relief)
        public int[] Cells;               // grid indices of sampled voxels behind it: the view asks the district which chunks own them
        public bool Free;                 // view only with no voxel behind it (the H1 frontage): no Cells, never dropped by a fall
        public bool DesktopOnly;          // not mounted on the web (KitPlan.FrontageWeb false)
    }

    public struct KitBuildingInfo
    {
        public Rect2 Rect; public KitBuilding Kind; public KitSet Set;
        public int Height, Base, Mid, Top; // wall height; the base (8 m, the scale house 4); middle floors; the top band (4 to 7 m, it absorbs the remainder)
        public int Doors;                 // doors placed
        // the variation draws: section 13's tuple (door bay, band length, trim tone; the roof main prop waits on slice 4) and two more the
        // walls show (wall rhythm, pipe corner). K5 counts only the section 13 fields the kind's recipe draws (KitPlan.Differ).
        public int Door, BandPct, Tone, Rhythm, Pipe;
        // housing (slice 4b): the block's mass colour (FoundryStructure drew it with the floor count, Mid), the housing rect it stands in
        // (H 1 to 6) and its own pavement (the cells a canopy or fire escape may reach over: its HousingAt rect, or H6's lot grown 4 m)
        public byte Mass; public int House; public Rect2 Own;
    }

    public sealed class KitPlanResult
    {
        public readonly List<KitInstance> Instances = new List<KitInstance>();
        public readonly List<KitBuildingInfo> Buildings = new List<KitBuildingInfo>();
        public int Skipped;               // slots left bare because the wall behind is not whole, something stands against it, or it carries a neon cell
        public int Clash;                 // K5: same-kind neighbour pairs within 32 m that still differ in fewer than 2 tuple fields (0 on every seed so far)
        public int HousingClash;          // K5 for housing: neighbour pairs the kit's tone could not lift to 2 fields (FoundryStructure's floors and mass both equal)
        public int FrontageRing;           // the housing mark ring (m) the overlay draws
        public int FrontageStrips;        // view only: the H1 frontage's placed 4 m strips
        public readonly List<KitPlan.Sight> FrontageSights = new List<KitPlan.Sight>();   // the K11 rays a frontage strip crosses (overlay, cost count)
        public readonly List<Mark> FrontageMarks = new List<Mark>();                       // the marks whose housing ring a strip enters
        public int Dropped;               // clutter and roof slopes left out by K11 (a sight line) or K12 (a roof mark's 8 m ring)
        public bool[] Guard;              // per (x, z) cell: a street, apron, plaza, lane, rail, pad or support cell (K10)
        public int L, D;

        public bool Guarded(int x, int z) => Guard != null && x >= 0 && z >= 0 && x < L && z < D && Guard[z * L + x];

        // FNV-1a over every instance: two plans with the same hash are the same kit.
        public ulong Hash()
        {
            ulong h = 1469598103934665603UL;
            void U(int v) { h ^= (uint)v; h *= 1099511628211UL; }
            foreach (var i in Instances)
            {
                U(i.Piece); U((int)i.Set); U((int)i.Kind); U((int)i.Zone); U(i.Building); U(i.Face); U(i.U); U(i.W); U(i.Y); U(i.Hgt);
                U(i.X); U(i.Z); U(i.Depth); U(i.Mass); U(i.Trim); U(i.Tone); U(i.Wrap); U(i.Variant); U(i.Join); U(i.Flat ? 1 : 0); U(i.Lit ? 1 : 0); U(i.Roll); U(i.Free ? 1 : 0); U(i.DesktopOnly ? 1 : 0);
                if (i.Cells != null) foreach (int c in i.Cells) U(c);
            }
            foreach (var b in Buildings) { U(b.Door); U(b.BandPct); U(b.Tone); U(b.Rhythm); U(b.Pipe); U(b.Mass); U(b.House); }
            U(Skipped); U(Dropped); U(Clash); U(HousingClash);
            return h;
        }
    }

    // Which kit piece goes where on the Foundry Belt's buildings (slices 1 and 2 of the kit plan): the halls, the flank shed, the smelter, the
    // scale house and the control spire's base, each from its section 13 recipe. Pure and engine-free: it reads the layout FoundryGen drew and
    // its grid, writes no voxel, and draws from its own SplitMix64 stream per building (the seed folded with a constant), never the sim's, so
    // the kit on or off gives the same sim hash (K3) and one seed gives one kit (K5).
    public static partial class KitPlan
    {
        public const int North = 0, East = 1, South = 2, West = 3, Roof = 4;
        // A wall face's frame on the ground plane: the way it runs and the way it looks. Each is the north face turned a quarter (no mirror).
        public static readonly int[] AlongX = { 1, 0, -1, 0, 1 }, AlongZ = { 0, -1, 0, 1, 0 }, OutX = { 0, 1, 0, -1, 0 }, OutZ = { 1, 0, -1, 0, 1 };
        const int SeedFold = 486187739, SeedAdd = 0x4B17, BuildingFold = 7919;
        public const int DoorGap = 3, LitPct = 16;   // LitPct: the share of window bays that glow, the voxel facade's 16 % of cells (HlInkLit step(0.84))
        public const int Near = 32;                  // K5: same-kind buildings this close (rect to rect) differ in 2 or more tuple fields
        public const int MarkRing = 8;               // K12: no roof dressing within 8 m of a roof mark
        public const int RoofMarkLow = 4;            // a mark counts as on a roof from this height up
        public const float PipeHalf = 0.25f;         // a downpipe's half width either side of its bay line

        // ---- variants (KitInstance.Variant)
        public const byte VPlain = 0, VPilaster = 1, VRail = 2;          // bay-blank (the base always carries a plinth)
        public const byte VWindow = 0, VSmall = 1, VSlit = 2, VDeep = 3; // bay-window (VDeep: `bay-window-deep`, ASSET-081 round 3)
        public const byte VSheetA = 0, VSheetB = 1;                      // bay-plated: two sheet courses (the atlas U shift moves the seams and streaks), alternating along a run
        public const byte VDeck = 1, VWalk = 2;                          // cornice or parapet laid on the roof (Face Roof): the Rust roof deck, the 4 m walk ring
        public const int NorthLo = 17, NorthN = 27;                      // a north light's roll: 17..43, so it is dark by day (share 0.16) and lit at night (0.45)
        public const int RingW = 4;                                      // the roof's walk ring (section 13 Roofs)
        public const byte VCap = 0, VSlope = 1;                          // sawtooth-roof-segment: the shell over the voxel tooth, the angled slope over the gap
        public const byte VNeonPink = 4, VNeonCyan = 5;                  // bay-workshop-front: a shop neon display (housing bases only; 0 is the WinWarm display on the schedule)
        public const byte VDown = 0, VRun = 1;                           // pipe-run: a downpipe on a bay line, a run along a floor line
        public const byte VFull = 0, VSegment = 1;                       // corner-pier: street to cornice in one piece, or one band's segment where the corner is not clear
        public const int PersonnelDoor = 4;                              // a bay-loading-door 4 m wide is the personnel door (8 m: the roller door)

        // A wall rhythm: a cycle of (piece, variant), read by bay index, so two neighbouring bays always differ (each cycle has no two equal
        // neighbours, its ends included). Three rhythms a recipe: the tuple's Rhythm field picks one.
        static int Pv(int piece, int variant) => piece * 8 + variant;
        static readonly int Bb0 = Pv(KitCatalog.BayBlank, VPlain), Bb1 = Pv(KitCatalog.BayBlank, VPilaster), Bb2 = Pv(KitCatalog.BayBlank, VRail),
            W0 = Pv(KitCatalog.BayWindow, VWindow), W2 = Pv(KitCatalog.BayWindow, VSlit), Wd = Pv(KitCatalog.BayWindow, VDeep), Wp = Pv(KitCatalog.BayWindowPair, 0),
            P0 = Pv(KitCatalog.BayPlated, 0), Bbb0 = Pv(KitCatalog.BayBlankBase, VPlain), Bbb1 = Pv(KitCatalog.BayBlankBase, VPilaster), Bbb2 = Pv(KitCatalog.BayBlankBase, VRail);
        // A hall's middle bays above the band (section 13, kr0 2026-11-20; tech-artist slice 2b changes 5 and 6): the bays of a face are cut
        // into runs (MidRuns, one cut a face, so window runs stack floor over floor): window runs of WinRunMin..WinRunMax bays, gaps of
        // GapMin..GapMax between them. A window run cycles bay-window, bay-window-pair and bay-window-deep by bay index; a gap of 3 bays or
        // more is a course of bay-plated on some floors (PlatePct, per floor: plating runs along one floor), its sheets alternating; the rest
        // is bay-blank, plain and pilastered alternating. So no two neighbours are alike (piece and variant, as K4 reads "alike"), no plated
        // bay stands alone and no window run is under 3. Long faces (the street faces) start and end on any run; short faces get fewer windows.
        static readonly int[] WinCycle = { W0, Wp, Wd }, BlankCycle = { Bb0, Bb1 }, PlateCycle = { P0, Pv(KitCatalog.BayPlated, VSheetB) };
        public const int WinRunMin = 3, WinRunMax = 5, GapMin = 2, GapMax = 5, PlateMin = 3;
        public const int WinAfterGapLong = 100, WinAfterGapShort = 35, PlatePct = 35;   // percent: a window run after a gap (long, short face); a gap of 3+ plated on a floor
        public const int AcPct = 7, StackPct = 5;
        public const int CanopyH = 2;                                    // a canopy's slot: the 2 m under the base top                        // wall-ac on a blank or plated middle bay, pipe-stack on a bay line between two of them

        sealed class Recipe
        {
            public KitBuilding Kind; public KitSet Set; public byte Mass, Trim, CapTrim; public int Base, Cap;
            public int[][] Mid, BaseRow;   // rhythms for the middle floors and the base bays
            public bool Band, Teeth, Pipes, Rollers, Personnel; public int RollerFace = -1;   // RollerFace -1: the long faces
            public bool Mix;               // middles in runs (MidRuns: window runs, plated courses, blank gaps), not a rhythm
            public bool Windows;           // Mix: window runs (halls); without, the runs are plated courses and blank bays (the shed)
            public bool Clutter;           // wall clutter on the middle bays and a canopy over the roller doors (halls)
        }

        // Section 13's recipes, as the section 12 kinds exist in FoundryGen's layout.
        static readonly Recipe Hall = new Recipe
        {
            Kind = KitBuilding.Hall, Set = KitSet.F, Mass = Ink.Slate, Trim = Ink.Rust, CapTrim = Ink.Rust, Base = KitCatalog.HallBase, Cap = KitCatalog.Cornice,
            // a hall reads as a tall shed (concept A): the furnace band row on the first floor over the base, above it blank and plated bays and a
            // few windows (Mix, section 13 as kr0 answered it 2026-11-20); no storey rail (a rust rail every storey read as stacked offices)
            Mid = new[] { new[] { Bb0, Bb1 }, new[] { Bb0, Bb1, Bb0, Bb1 }, new[] { Bb1, Bb0, Bb1, Bb0 } }, BaseRow = new[] { new[] { Bbb0, Bbb1 }, new[] { Bbb1, Bbb0 }, new[] { Bbb0, Bbb2, Bbb1, Bbb2 } },
            Band = true, Teeth = true, Pipes = true, Rollers = true, Personnel = true, Mix = true, Windows = true, Clutter = true,
        };
        static readonly Recipe Shed = new Recipe
        {
            Kind = KitBuilding.Shed, Set = KitSet.F, Mass = Ink.Rust, Trim = Ink.Ochre, CapTrim = Ink.Ochre, Base = KitCatalog.HallBase, Cap = KitCatalog.Parapet,
            // its middles in runs too (plated courses of 3 or more on one floor, never a lone plate: tech-artist change 6), no windows
            Mid = new[] { new[] { Bb0, Bb1 } }, BaseRow = new[] { new[] { Bbb0, Bbb1 }, new[] { Bbb1, Bbb0 }, new[] { Bbb0, Bbb2 } },
            Pipes = true, Rollers = true, RollerFace = East, Mix = true,
        };
        static readonly Recipe Smelter = new Recipe
        {
            Kind = KitBuilding.Smelter, Set = KitSet.F, Mass = Ink.Rust, Trim = Ink.Ochre, CapTrim = Ink.Ochre, Base = KitCatalog.HallBase, Cap = KitCatalog.Cornice,
            // the small window: the pair (two narrow windows)
            Mid = new[] { new[] { Wp, Bb0 }, new[] { Wp, Bb1 }, new[] { Wp, Bb0, Wp, Bb1 } }, BaseRow = new[] { new[] { Bb0, Bb1 }, new[] { Bb1, Bb2 }, new[] { Bb2, Bb0 } },
            Pipes = true, Rollers = true, RollerFace = East,
        };
        static readonly Recipe ScaleHouse = new Recipe
        {
            Kind = KitBuilding.ScaleHouse, Set = KitSet.St, Mass = Ink.Slate, Trim = Ink.Slate, CapTrim = Ink.AwnRed, Base = KitCatalog.Floor, Cap = KitCatalog.Parapet,
            Mid = new[] { new[] { Bb0, Bb1 }, new[] { Bb0, Bb1 }, new[] { Bb0, Bb1 } }, BaseRow = new[] { new[] { W0, Bb0 }, new[] { Bb0, W0 }, new[] { W0, Bb1 } },
        };
        static readonly Recipe Spire = new Recipe
        {
            Kind = KitBuilding.Spire, Set = KitSet.St, Mass = Ink.Indigo, Trim = Ink.Slate, CapTrim = Ink.Slate, Base = KitCatalog.HallBase, Cap = KitCatalog.Cornice,
            Mid = new[] { new[] { W2, Bb0, Bb1, Bb0 }, new[] { W2, Bb1, Bb0, Bb1 }, new[] { W2, Bb0, Bb2, Bb0 } }, BaseRow = new[] { new[] { Bb0, Bb2 }, new[] { Bb2, Bb0 }, new[] { Bb0, Bb1, Bb2, Bb1 } },
        };

        /// A seeded 0..99 for one window bay (floor -1: the base; a roof's north lights use face Roof and the tooth index): its own hash, so it
        /// draws nothing from a building's stream. Under LitPct the pane is lit by day (KitInstance.Lit); the roll is the pane's vertex alpha.
        public static int LitRoll(int seed, int building, int face, int bay, int floor)
        {
            unchecked
            {
                uint h = (uint)seed * 2654435761u ^ (uint)(building + 1) * 40503u ^ (uint)(face + 1) * 668265263u ^ (uint)(bay + 1) * 374761393u ^ (uint)(floor + 1) * 2246822519u;
                h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16;
                return (int)(h % 100u);
            }
        }

        /// A north light's roll: NorthLo..NorthLo + NorthN - 1, above the day's share and under the night's (dark glass by day, WinWarm at night).
        public static int NorthRoll(int seed, int building, int bay, int tooth) => NorthLo + LitRoll(seed, building, Roof, bay, tooth) % NorthN;

        // A hall middle draw (its own hash, floor offset so it never equals the window roll's): k counts the runs of a face (floor -1: the cut).
        static int MidRoll(int seed, int building, int face, int k, int floor) => LitRoll(seed, building, face, k, floor + 64);

        /// The run cut of a face of n bays (MidRuns): run[i] is the run bay i is in, win[i] whether that run is a window run.
        public static void MidRuns(int seed, int building, int face, int n, bool windows, bool longFace, int[] run, bool[] win)
        {
            int i = 0, k = 0;
            bool w = windows && MidRoll(seed, building, face, 0, -2) % 2 == 0;
            while (i < n)
            {
                int d = MidRoll(seed, building, face, k, -1);
                int len = w ? WinRunMin + d % (WinRunMax - WinRunMin + 1) : GapMin + d % (GapMax - GapMin + 1);
                if (len > n - i) len = n - i;
                if (w && len < WinRunMin) w = false;   // a tail too short for a window run is a gap
                for (int j = i; j < i + len; j++) { run[j] = k; win[j] = w; }
                i += len; k++;
                w = windows && !w && MidRoll(seed, building, face, k, -4) < (longFace ? WinAfterGapLong : WinAfterGapShort);
            }
        }

        /// A face of length len is corner + bays x 4 m + corner; bays = floor((len - 4) / 4) and the 0 to 3 m left over widens the corners (2 to 4 m each).
        public static void Face(int len, out int c0, out int bays, out int c1)
        {
            if (len < 2 * KitCatalog.CornerMin) { c0 = len; bays = 0; c1 = 0; return; }
            bays = (len - 2 * KitCatalog.CornerMin) / KitCatalog.Bay;
            int left = len - 2 * KitCatalog.CornerMin - bays * KitCatalog.Bay;
            c0 = KitCatalog.CornerMin + left / 2; c1 = KitCatalog.CornerMin + left - left / 2;
        }

        /// A hall mass of height h is the 8 m base + mid floors of 4 m + the top band, which takes the 0 to 3 m left over. False under 12 m.
        public static bool Floors(int h, out int mid, out int top) => Floors(h, KitCatalog.HallBase, out mid, out top);

        /// A mass with a base of baseH: base + mid floors of 4 m + the top band (4 to 7 m). False under baseH + 4.
        public static bool Floors(int h, int baseH, out int mid, out int top)
        {
            mid = 0; top = 0;
            if (h < baseH + KitCatalog.TopBand) return false;
            mid = (h - baseH - KitCatalog.TopBand) / KitCatalog.Floor;
            top = h - baseH - mid * KitCatalog.Floor;
            return true;
        }

        /// Where face f of a footprint starts (a point on the wall plane) and how long it is.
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

        /// The 1 m cell behind (in the wall) or in front of metre u of a face that starts at (ox, oz).
        public static void Cell(int ox, int oz, int f, int u, bool front, out int x, out int z)
        {
            int s = front ? 1 : -1;
            x = (2 * ox + AlongX[f] * (2 * u + 1) + s * OutX[f]) >> 1;
            z = (2 * oz + AlongZ[f] * (2 * u + 1) + s * OutZ[f]) >> 1;
        }

        /// The kit chunk (64 m) an instance belongs to: the one holding its pivot.
        public static int ChunkKey(in KitInstance i) => ChunkKey(i.X, i.Z);
        public static int ChunkKey(int x, int z) => (Math.Max(0, z) / KitCatalog.ChunkM) * 1024 + Math.Max(0, x) / KitCatalog.ChunkM;

        /// Whether a kind's recipe places doors (so the door bay shows) and a furnace band (so the band length shows).
        public static bool HasDoor(KitBuilding k) => k == KitBuilding.Hall || k == KitBuilding.Shed || k == KitBuilding.Smelter;
        public static bool HasBand(KitBuilding k) => k == KitBuilding.Hall;
        /// Off by default; a lone false front read as a floating slab, 2026-11-21; kr0 decides. HONEST COVER CONFLICT: when on, the H1 frontage is a
        /// free-standing view-only front with no voxel or collider, so mechs and shots pass through it; it breaks section 13 rule 2 (honest cover)
        /// unless it becomes voxels (a Gen slice and one pin re-record) or kr0 changes the rule.
        public static bool FrontageOn = false;
        /// The view-only H1 frontage (KitPlan.Frontage).
        public static bool IsFrontage(KitBuilding k) => k == KitBuilding.Frontage;
        /// A housing block (slice 4b): a tenement or a workshop block, set H.
        public static bool IsHousing(KitBuilding k) => k == KitBuilding.Tenement || k == KitBuilding.Workshop;

        /// The section 13 tuple fields two buildings of one kind differ in (K5): door bay and band length where the kind draws them, and the
        /// trim tone; on housing the floor count and the mass colour (FoundryStructure's draws) and the trim tone. The roof main prop and its
        /// corner are not built yet; rhythm and pipe corner vary too but are not counted.
        public static int Differ(in KitBuildingInfo a, in KitBuildingInfo b) =>
            IsHousing(a.Kind) ? (a.Mid != b.Mid ? 1 : 0) + (a.Mass != b.Mass ? 1 : 0) + (a.Tone != b.Tone ? 1 : 0)
            : (HasDoor(a.Kind) && a.Door != b.Door ? 1 : 0) + (HasBand(a.Kind) && a.BandPct != b.BandPct ? 1 : 0) + (a.Tone != b.Tone ? 1 : 0);

        /// A voxel the kit never covers: neon, holo and crew colour cells keep showing (a skin over them would hide the district's own light).
        /// WinWarm is not here: the hall's and smelter's voxel furnace windows sit in the base and the furnace band row stands for them.
        public static bool Neon(byte c) => c == Ink.NeonPink || c == Ink.NeonCyan || c == Ink.Holo || c == Ink.Magenta || c == Ink.WinCyan;

        /// K5's neighbours: two footprints 32 m or less apart, edge to edge.
        public static bool Neighbours(Rect2 a, Rect2 b) => a.GapSq(b) <= (long)Near * Near;

        // A lane's centreline point's z, whether the profile's (x, z) or the mission's (x, 0, z).
        static int Lz(int[] q) => q.Length >= 3 ? q[2] : q[1];

        /// K10's cells: every street, the yard apron, the stop plazas, the Convoy lanes, the rail band, the pads and the Strike supports.
        public static bool[] GuardCells(DistrictProfile p, MissionLayout m)
        {
            var g = new bool[p.L * p.D];
            void Fill(Rect2 r)
            {
                int x0 = Math.Max(0, r.X0), z0 = Math.Max(0, r.Z0), x1 = Math.Min(p.L, r.X1), z1 = Math.Min(p.D, r.Z1);
                for (int z = z0; z < z1; z++) for (int x = x0; x < x1; x++) g[z * p.L + x] = true;
            }
            void Line(int[][] q, int half)
            {
                if (q == null) return;
                for (int i = 0; i + 1 < q.Length; i++)
                    Fill(new Rect2(Math.Min(q[i][0], q[i + 1][0]) - half, Math.Min(Lz(q[i]), Lz(q[i + 1])) - half, Math.Max(q[i][0], q[i + 1][0]) + half, Math.Max(Lz(q[i]), Lz(q[i + 1])) + half));
            }
            if (p.Streets != null) foreach (var s in p.Streets) Fill(s.Area);
            if (p.StopPlaza != null) foreach (var r in p.StopPlaza) Fill(r);
            if (p.Rail != null) foreach (var r in FoundryGen.RailBand(p)) Fill(r);
            Fill(p.YardApron); Fill(p.InsertPad); Fill(p.Depot); Fill(p.Dock); Fill(p.Pickup); Fill(p.PodPad); Fill(p.PodPadB);
            int lane = Math.Max(p.TruckLaneW, p.ConvoyLaneW) / 2;
            Line(p.ConvoyRoute, lane); Line(p.ConvoyBranchB, lane);
            if (m != null)
            {
                Line(m.ConvoyRoute, lane); Line(m.ConvoyBranchB, lane);
                if (m.Strike != null)
                    foreach (var s in m.Strike)
                        if (s.Support != null && s.Support.Length >= 3) Fill(new Rect2(s.Support[0], s.Support[2], s.Support[0] + 1, s.Support[2] + 1));
            }
            return g;
        }

        // ---- K11 rule 3: the sight lines no dressing may cross (from a Perch, SniperSpot or Turret mark to the lane and to the disc)

        /// A sight segment in plan metres (y up from the street top).
        public struct Sight { public float Ax, Ay, Az, Bx, By, Bz; }
        public const int SightStep = 16;      // lane samples every 16 m along both branches
        public const float SightEye = 4f;     // aimed at a mech's middle over the lane

        public static List<Sight> SightLines(FoundryLevel f)
        {
            var o = new List<Sight>();
            if (f == null || f.Level == null || f.Profile == null) return o;
            var targets = new List<float[]>();
            void Lane(int[][] q)
            {
                if (q == null) return;
                for (int i = 0; i + 1 < q.Length; i++)
                {
                    float ax = q[i][0], az = Lz(q[i]), bx = q[i + 1][0], bz = Lz(q[i + 1]);
                    float len = (float)Math.Sqrt((bx - ax) * (bx - ax) + (bz - az) * (bz - az));
                    for (float s = 0; s < len; s += SightStep) targets.Add(new[] { ax + (bx - ax) * s / len, SightEye, az + (bz - az) * s / len });
                }
            }
            Lane(f.Profile.ConvoyRoute); Lane(FoundryGen.BranchB(f.Profile));
            if (f.T != null && f.T.Length >= 3) targets.Add(new float[] { f.T[0], f.T[1] + 1, f.T[2] });
            foreach (var m in f.Level.Marks)
            {
                if (m.Kind != MarkKind.Perch && m.Kind != MarkKind.SniperSpot && m.Kind != MarkKind.Turret) continue;
                foreach (var t in targets) o.Add(new Sight { Ax = m.X + 0.5f, Ay = m.Y + 2f, Az = m.Z + 0.5f, Bx = t[0], By = t[1], Bz = t[2] });
            }
            return o;
        }

        /// The box a wall or roof piece fills in plan metres (x, y, z), its relief included (a downpipe straddles its bay line).
        public static void Box(in KitInstance i, float relief, out float x0, out float y0, out float z0, out float x1, out float y1, out float z1)
        {
            if (i.Face == Roof) { x0 = i.X; z0 = i.Z; x1 = i.X + i.W; z1 = i.Z + i.Depth; y0 = i.Y; y1 = i.Y + i.Hgt + relief; return; }
            int f = i.Face;
            bool down = KitCatalog.TryGet(i.Piece, out var p) && p.Shape == KitShape.Pipe && i.Variant == VDown;
            float lo = down ? -PipeHalf : 0f, hi = down ? PipeHalf : i.W;
            float ax = i.X + AlongX[f] * lo, az = i.Z + AlongZ[f] * lo, bx = i.X + AlongX[f] * hi, bz = i.Z + AlongZ[f] * hi;
            x0 = Math.Min(ax, bx) + Math.Min(0f, OutX[f] * relief); x1 = Math.Max(ax, bx) + Math.Max(0f, OutX[f] * relief);
            z0 = Math.Min(az, bz) + Math.Min(0f, OutZ[f] * relief); z1 = Math.Max(az, bz) + Math.Max(0f, OutZ[f] * relief);
            y0 = i.Y; y1 = i.Y + i.Hgt;
        }

        /// True when the segment passes through the box (slab test).
        public static bool Crosses(in Sight s, float x0, float y0, float z0, float x1, float y1, float z1)
        {
            float t0 = 0f, t1 = 1f;
            bool Slab(float a, float b, float lo, float hi)
            {
                float d = b - a;
                if (Math.Abs(d) < 1e-6f) return a >= lo && a <= hi;
                float u0 = (lo - a) / d, u1 = (hi - a) / d;
                if (u0 > u1) { float t = u0; u0 = u1; u1 = t; }
                if (u0 > t0) t0 = u0;
                if (u1 < t1) t1 = u1;
                return t0 <= t1;
            }
            return Slab(s.Ax, s.Bx, x0, x1) && Slab(s.Ay, s.By, y0, y1) && Slab(s.Az, s.Bz, z0, z1);
        }

        /// The wall height of a footprint in the grid: the lowest column top that a quarter or more of its west edge shares (the teeth
        /// stand above it; a notch something cut into the edge does not lower it).
        public static int WallTop(VoxelGrid g, Rect2 r)
        {
            if (r.D <= 0) return 0;
            var tops = new int[r.D];
            for (int z = r.Z0; z < r.Z1; z++)
            {
                int y = 0;
                while (y + 1 < g.H && g.Get(r.X0, 1 + y, z) != 0) y++;
                tops[z - r.Z0] = y;
            }
            Array.Sort(tops);
            for (int i = 0; i < tops.Length; )
            {
                int j = i; while (j < tops.Length && tops[j] == tops[i]) j++;
                if ((j - i) * 4 >= tops.Length) return tops[i];
                i = j;
            }
            return tops[0];
        }

        public static KitPlanResult Build(FoundryLevel f, int seed)
        {
            var res = new KitPlanResult();
            if (f == null || f.Level == null || f.Level.Grid == null || f.Profile == null || f.Level.VoxPerM != 1) return res;
            var sights = SightLines(f);
            var b = new B { G = f.Level.Grid, P = f.Profile, Res = res, Marks = f.Level.Marks, Sights = sights, Docks = f.Docks };
            res.L = f.Profile.L; res.D = f.Profile.D;
            res.Guard = GuardCells(f.Profile, f.Mission);
            for (int i = 0; i < f.Halls.Count; i++) b.Building(f.Halls[i], Hall, seed);
            if (f.Shed.W > 0 && f.Shed.D > 0) b.Building(f.Shed, Shed, seed);
            var p = f.Profile;
            if (p.Smelter.W > 0 && p.Smelter.D > 0) b.Building(p.Smelter, Smelter, seed);
            if (p.ScaleHouse.W > 0 && p.ScaleHouse.D > 0) b.Building(p.ScaleHouse, ScaleHouse, seed);
            if (p.Spire.W > 0 && p.Spire.D > 0) b.Building(p.Spire, Spire, seed);
            // the housing blocks (slice 4b), after every section 12 kind so their indices and streams leave the halls' kit as it was
            for (int k = 0; k < f.Housing.Count; k++) b.House(f.Housing[k], OwnPavement(f, f.Housing[k]), seed);
            // the view-only H1 frontage, last, so every building before it keeps its index and stream
            if (FrontageOn) b.Frontage(f, seed);
            DropBlindingClutter(res, sights);
            return res;
        }

        // K11 rule 3: a clutter piece whose box a sight line crosses is left out (the lines cross walls only where a voxel blocks them anyway).
        static void DropBlindingClutter(KitPlanResult res, List<Sight> lines)
        {
            if (lines.Count == 0) return;
            int w = 0;
            for (int k = 0; k < res.Instances.Count; k++)
            {
                var i = res.Instances[k];
                bool keep = true;
                if (KitCatalog.TryGet(i.Piece, out var p) && p.Clutter)
                {
                    Box(i, p.Relief, out float x0, out float y0, out float z0, out float x1, out float y1, out float z1);
                    foreach (var s in lines)
                    {
                        if (Math.Max(s.Ax, s.Bx) < x0 || Math.Min(s.Ax, s.Bx) > x1 || Math.Max(s.Az, s.Bz) < z0 || Math.Min(s.Az, s.Bz) > z1 || Math.Max(s.Ay, s.By) < y0) continue;
                        if (Crosses(s, x0, y0, z0, x1, y1, z1)) { keep = false; break; }
                    }
                }
                if (keep) res.Instances[w++] = i; else res.Dropped++;
            }
            res.Instances.RemoveRange(w, res.Instances.Count - w);
        }

        sealed partial class B
        {
            public VoxelGrid G; public DistrictProfile P; public KitPlanResult Res; public List<Mark> Marks;
            public List<GroundDock> Docks;   // slice F2: Gen's loading docks; the bays a hall's dock stands on always take its roller door
            int dockRows;                    // slice F2: while a dock's door is placed, its front rows under this height may hold the dock
            readonly List<int> cells = new List<int>();
            Rng R;                        // never readonly: Rng is a mutable struct
            public List<Sight> Sights;    // K11 rule 3: a canopy group that would cross one is left out whole
            int index, Seed; Recipe rec; Rect2 cur; byte tone;

            public void Building(Rect2 r, Recipe recipe, int seed)
            {
                index = Res.Buildings.Count; rec = recipe; cur = r; Seed = seed;
                R = new Rng(unchecked(seed * SeedFold + SeedAdd + index * BuildingFold));
                // the variation draws, always taken in this order so one building's stream never depends on another's
                int t = R.Range(0, 3);
                int bandPct = 60 + 20 * R.Range(0, 3), doorsWanted = R.Range(1, 3), doorA = R.Range(0, 1 << 16), doorB = R.Range(0, 1 << 16);
                int rhythm = R.Range(0, 3), pipe = R.Range(0, 4);
                var info = new KitBuildingInfo { Rect = r, Kind = recipe.Kind, Set = recipe.Set, Base = recipe.Base, BandPct = bandPct, Door = doorA % 4, Tone = t, Rhythm = rhythm, Pipe = pipe };
                Distinct(ref info);
                tone = (byte)info.Tone; rhythm = info.Rhythm; pipe = info.Pipe;
                int h = WallTop(G, r);
                info.Height = h;
                if (r.W <= 0 || r.D <= 0 || !Floors(h, recipe.Base, out int mid, out int top)) { Res.Buildings.Add(info); return; }
                info.Mid = mid; info.Top = top;
                int longLen = Math.Max(r.W, r.D), topY = recipe.Base + mid * KitCatalog.Floor;
                int[] midRow = recipe.Mid[rhythm % recipe.Mid.Length], baseRow = recipe.BaseRow[rhythm % recipe.BaseRow.Length];
                int personnelFace = -1;
                if (recipe.Personnel)
                    for (int k = 0; k < 4 && personnelFace < 0; k++) { int f = (info.Door + k) % 4; FaceOrigin(r, f, out _, out _, out int l); if (l != longLen) personnelFace = f; }
                var bandAt = new List<int>(); var bandBay = new List<int>();
                for (int f = 0; f < 4; f++)
                {
                    FaceOrigin(r, f, out int ox, out int oz, out int len);
                    Face(len, out int c0, out int bays, out int c1);
                    bool turns = f == North || f == South;       // the north and south faces carry the corner round (one owner a corner, no overlap)
                    // what stands on each bay and level (0 the base, 1 + m the middle floors, mid + 1 the top band): a piece and variant (Pv), or -1
                    var at = new int[bays, mid + 2];
                    for (int i = 0; i < bays; i++) for (int lv = 0; lv < mid + 2; lv++) at[i, lv] = -1;
                    // roller doors: a hall has 1 or 2 on each long face, the shed and the smelter one on their east face (toward the street or the
                    // yard gate); a hall's personnel door is on one short face (the side door on the other, `door-metal-side`, waits on kr0 and
                    // is not placed). A door goes in the first bay from its draw that is clear.
                    var door = new int[bays];                    // 0 none, 1 a roller's first bay, 2 its second, 3 a personnel door
                    // slice F2's hook: a Gen loading dock on this hall face holds its two bays, and its roller door stands on the dock's top
                    int dockBay = -1, dockH = 0;
                    if (rec.Kind == KitBuilding.Hall && Docks != null)
                        foreach (var dk in Docks)
                            if (dk.Hall == index && dk.Face == f && dk.Bay >= 0 && dk.Bay + 1 < bays && door[dk.Bay] == 0 && door[dk.Bay + 1] == 0)
                            { dockBay = dk.Bay; dockH = dk.H; door[dockBay] = 1; door[dockBay + 1] = 2; }
                    bool rollerFace = recipe.Rollers && (recipe.RollerFace < 0 ? len == longLen : f == recipe.RollerFace);
                    if (rollerFace && bays >= 4)
                    {
                        int d1 = Pick(f, ox, oz, c0, bays, 1 + (info.Door * 5 + doorA / 4 + f * 7) % (bays - 3), bays - 3, door);
                        if (d1 >= 0 && recipe.RollerFace < 0 && doorsWanted > 1)
                        {
                            int first = d1 + 2 + DoorGap, room = bays - 3 - first;   // start bays left for a second door, one bay off the far corner
                            if (room >= 0) Pick(f, ox, oz, c0, bays, first + (doorB + f * 13) % (room + 1), bays - 3, door, first);
                        }
                    }
                    if (f == personnelFace && bays >= 1)
                    {
                        int pd = bays / 2;
                        if (Clear(f, ox, oz, c0 + pd * KitCatalog.Bay, PersonnelDoor, 0, recipe.Base)) door[pd] = 3;
                    }
                    // the middles' run cut (Mix): one a face, so window runs stack floor over floor
                    var mrun = new int[bays]; var mwin = new bool[bays];
                    if (recipe.Mix) MidRuns(seed, index, f, bays, recipe.Windows, len == longLen, mrun, mwin);
                    int bandN = Math.Max(1, bays * info.BandPct / 100), band0 = (bays - bandN) / 2;
                    bool bandFace = recipe.Band && len == longLen && mid >= 1;

                    // corners: one pier from the street to the cornice (the Blender pier keeps its foot and 8 m belt and stretches above it;
                    // any chunk behind it that falls drops it); where something stands against the corner, one segment a band instead
                    for (int side = 0; side < 2; side++)
                    {
                        int u = side == 0 ? 0 : len - c1, w = side == 0 ? c0 : c1;
                        if (w <= 0) continue;
                        byte wrap = (byte)(!turns ? 0 : side == 0 ? 1 : 2);
                        if (top > 1 && Clear(f, ox, oz, u, w, 0, h - 1) && Wall(KitCatalog.CornerPier, KitZone.Base, f, ox, oz, u, w, 0, h - 1, wrap)) continue;
                        Wall(KitCatalog.CornerPier, KitZone.Base, f, ox, oz, u, w, 0, recipe.Base, wrap, false, VSegment);
                        for (int m = 0; m < mid; m++) Wall(KitCatalog.CornerPier, KitZone.Middle, f, ox, oz, u, w, recipe.Base + m * KitCatalog.Floor, KitCatalog.Floor, wrap, false, VSegment);
                        if (top > 1) Wall(KitCatalog.CornerPier, KitZone.Top, f, ox, oz, u, w, topY, top - 1, wrap, false, VSegment);
                    }
                    // bays
                    bandAt.Clear(); bandBay.Clear();
                    for (int i = 0; i < bays; i++)
                    {
                        int u = c0 + i * KitCatalog.Bay;
                        dockRows = i == dockBay ? dockH : 0;   // a dock's door: its lowest rows stand behind the dock's voxels, so its sill reads at the dock's top
                        bool roller = door[i] == 1 && Wall(KitCatalog.BayLoadingDoor, KitZone.Base, f, ox, oz, u, 2 * KitCatalog.Bay, 0, recipe.Base, 0);
                        dockRows = 0;
                        if (roller)
                        {
                            info.Doors++; at[i, 0] = Pv(KitCatalog.BayLoadingDoor, 0); if (i + 1 < bays) at[i + 1, 0] = at[i, 0];
                            if (recipe.Clutter) Canopy(f, ox, oz, u, 2 * KitCatalog.Bay);
                        }
                        else if (door[i] == 3 && Wall(KitCatalog.BayLoadingDoor4, KitZone.Base, f, ox, oz, u, PersonnelDoor, 0, recipe.Base, 0)) { info.Doors++; at[i, 0] = Pv(KitCatalog.BayLoadingDoor4, 0); }
                        else if (door[i] != 2)
                        {
                            int pv = baseRow[i % baseRow.Length];
                            int roll = LitRoll(seed, index, f, i, -1);
                            if (Wall(pv / 8, KitZone.Base, f, ox, oz, u, KitCatalog.Bay, 0, recipe.Base, 0, IsWindow(pv) && roll < LitPct, (byte)(pv % 8), false, (byte)roll)) at[i, 0] = pv;
                            if (door[i] == 1 && i + 1 < bays) door[i + 1] = 0;   // a roller that did not fit after all: its second bay is a plain base bay too
                        }
                        for (int m = 0; m < mid; m++)
                        {
                            int y = recipe.Base + m * KitCatalog.Floor;
                            // the furnace band row: the first middle floor, straight over the 8 m base (y 8 to 12; kr0, 2026-11-20, Review Desk)
                            if (bandFace && m == 0 && i >= band0 && i < band0 + bandN)
                            {
                                if (Wall(KitCatalog.BayFurnaceBand, KitZone.Middle, f, ox, oz, u, KitCatalog.Bay, y, KitCatalog.Floor, 0)) { bandAt.Add(Res.Instances.Count - 1); bandBay.Add(i); at[i, 1 + m] = Pv(KitCatalog.BayFurnaceBand, 0); }
                                continue;
                            }
                            int pv = recipe.Mix ? MidPick(seed, f, i, m, mrun, mwin, bays, bandFace && m == 0 ? band0 : -1, bandN) : midRow[i % midRow.Length];
                            int roll = LitRoll(seed, index, f, i, m);
                            if (Wall(pv / 8, KitZone.Middle, f, ox, oz, u, KitCatalog.Bay, y, KitCatalog.Floor, 0, IsWindow(pv) && roll < LitPct, (byte)(pv % 8), false, (byte)roll)) at[i, 1 + m] = pv;
                        }
                    }
                    // the top band: a frieze in 8 m panels (two bays; an odd last bay alone), under the top line
                    if (top > 1)
                        for (int i = 0; i < bays; i += 2)
                            if (Wall(KitCatalog.BayBlank, KitZone.Top, f, ox, oz, c0 + i * KitCatalog.Bay, (i + 1 < bays ? 2 : 1) * KitCatalog.Bay, topY, top - 1, 0))
                            { at[i, mid + 1] = Bb0; if (i + 1 < bays) at[i + 1, mid + 1] = Bb0; }
                    // the furnace strip runs on unbroken: each band bay knows whether its neighbours are band too
                    for (int k = 0; k < bandAt.Count; k++)
                    {
                        var it = Res.Instances[bandAt[k]];
                        it.Join = (byte)((k > 0 && bandBay[k - 1] == bandBay[k] - 1 ? 1 : 0) | (k + 1 < bandAt.Count && bandBay[k + 1] == bandBay[k] + 1 ? 2 : 0));
                        Res.Instances[bandAt[k]] = it;
                    }
                    // the top line: a cornice or a parapet across corners and bays, in 8 m runs like the frieze under it
                    int cap = recipe.Cap;
                    if (c0 > 0) Wall(cap, KitZone.Top, f, ox, oz, 0, c0, h - 1, 1, (byte)(turns ? 1 : 0));
                    for (int i = 0; i < bays; i += 2) Wall(cap, KitZone.Top, f, ox, oz, c0 + i * KitCatalog.Bay, (i + 1 < bays ? 2 : 1) * KitCatalog.Bay, h - 1, 1, 0);
                    if (c1 > 0) Wall(cap, KitZone.Top, f, ox, oz, len - c1, c1, h - 1, 1, (byte)(turns ? 2 : 0));
                    int line = -1;
                    if (recipe.Pipes) line = Pipes(f, ox, oz, c0, bays, mid, top, topY, pipe, door, bandFace ? band0 : -1, bandFace ? bandN : 0, len == longLen, at);
                    if (recipe.Clutter) WallClutter(f, ox, oz, c0, bays, mid, line, at);
                }
                if (recipe.Teeth) Teeth(r, h);
                Decks(r, h);
                Res.Buildings.Add(info);
            }

            static bool IsWindow(int pv) => KitCatalog.Pieces[pv / 8].Window;
            static bool Plain(int pv) => pv >= 0 && (pv / 8 == KitCatalog.BayBlank || pv / 8 == KitCatalog.BayPlated);   // a bay wall clutter may sit on

            // A middle bay from its face's run cut: a window run cycles the window variants by bay index; a gap of PlateMin bays or more is a
            // plated course on this floor when its roll says so (sheets alternating), else blank bays alternating plain and pilastered. Every
            // cycle runs by the bay index plus one offset a face, so two neighbours never match, inside a run or where two gaps meet (two
            // window runs never meet: MidRuns puts a gap after each).
            // On the band floor the band bays (band0 .. band0 + bandN - 1) are not the run's: a run the band cuts keeps only the part on
            // this side of it, and a window run or plated course left under its minimum there is blank bays instead.
            int MidPick(int seed, int f, int i, int m, int[] run, bool[] win, int bays, int band0, int bandN)
            {
                int k = run[i], off = MidRoll(seed, index, f, 0, -3);
                bool InBand(int j) => band0 >= 0 && j >= band0 && j < band0 + bandN;
                int a = i, b = i; while (a > 0 && run[a - 1] == k && !InBand(a - 1)) a--; while (b + 1 < bays && run[b + 1] == k && !InBand(b + 1)) b++;
                int len = b - a + 1;
                if (win[i] && len >= WinRunMin) return WinCycle[(i + off) % WinCycle.Length];
                if (!win[i] && len >= PlateMin && MidRoll(seed, index, f, k, m) < PlatePct) return PlateCycle[(i + off) % PlateCycle.Length];
                return BlankCycle[(i + off) % BlankCycle.Length];
            }

            // K5: against every earlier building of its kind within 32 m, this one differs in 2 or more section 13 fields. If the draws do
            // not, the tone, door bay and band length step through their 36 combinations in a fixed order (no draw is taken, so the stream
            // does not move) and the first with the fewest clashing neighbours wins; any clash left is counted in Clash for K5 to report.
            void Distinct(ref KitBuildingInfo info)
            {
                // housing scores the fields still missing (2 - Differ, summed), not the clashing pairs: a pair FoundryStructure drew alike in
                // floors and mass clashes whatever the tone, and the tone must still differ from it (one field rather than none)
                bool house = IsHousing(info.Kind);
                int t0 = info.Tone, d0 = info.Door, b0 = (info.BandPct - 60) / 20, best = -1, bestClash = int.MaxValue, bestScore = int.MaxValue;
                for (int k = 0; k < 36 && bestScore > 0; k++)
                {
                    Combo(ref info, t0, d0, b0, k);
                    int clash = 0, missing = 0;
                    foreach (var o in Res.Buildings)
                    {
                        if (o.Kind != info.Kind || !Neighbours(o.Rect, info.Rect)) continue;
                        int d = Differ(o, info);
                        if (d < 2) { clash++; missing += 2 - d; }
                    }
                    int score = house ? missing : clash;
                    if (score < bestScore) { bestScore = score; bestClash = clash; best = k; }
                }
                Combo(ref info, t0, d0, b0, best);
                if (IsHousing(info.Kind)) Res.HousingClash += bestClash; else Res.Clash += bestClash;
            }

            static void Combo(ref KitBuildingInfo info, int t0, int d0, int b0, int k)
            {
                info.Tone = (t0 + k % 3) % 3; info.Door = (d0 + (k / 3) % 4) % 4; info.BandPct = 60 + 20 * ((b0 + k / 12) % 3);
            }

            // The first start bay from `want` (wrapping inside first..last) where a 2-bay roller door is clear and its bays are free; -1 if none.
            int Pick(int f, int ox, int oz, int c0, int bays, int want, int last, int[] door, int first = 1)
            {
                int n = last - first + 1;
                if (n <= 0) return -1;
                for (int k = 0; k < n; k++)
                {
                    int d = first + ((want - first + k) % n + n) % n;
                    if (d + 1 >= bays || door[d] != 0 || door[d + 1] != 0) continue;
                    if (!Clear(f, ox, oz, c0 + d * KitCatalog.Bay, 2 * KitCatalog.Bay, 0, rec.Base)) continue;
                    door[d] = 1; door[d + 1] = 2;
                    return d;
                }
                return -1;
            }

            // A downpipe on one bay line of each long face (its end from the tuple's pipe corner) from the street to the top band, run by
            // run, each run only over levels where a kit bay stands on either side of the line (wall clutter sits on a bay, never on a bare
            // wall: section 13 Recipes, K4); a band floor between band bays and a base next to a door are left out. On a hall's pipe corner face,
            // if it is long, pipe-run-h along the floor line over the band, on plain bays from the downpipe toward the middle. Returns the line.
            int Pipes(int f, int ox, int oz, int c0, int bays, int mid, int top, int topY, int corner, int[] door, int band0, int bandN, bool longFace, int[,] at)
            {
                if (bays < 3 || !longFace) return -1;
                int line = (corner & 1) == 0 ? 1 : bays - 1;
                int u = c0 + line * KitCatalog.Bay;
                bool On(int lv) => at[line - 1, lv] >= 0 || at[line, lv] >= 0;
                bool byDoor = door[line - 1] != 0 || door[line] != 0;
                if (!byDoor && On(0)) Wall(KitCatalog.PipeRun, KitZone.Base, f, ox, oz, u, 1, 0, rec.Base, 0, false, VDown, true);
                // the middle in runs (a broken block drops a run whole), short of a band floor the line runs through
                bool inBand = band0 >= 0 && mid >= 1 && line - 1 >= band0 && line < band0 + bandN;
                for (int m = inBand ? 1 : 0; m < mid; )
                {
                    if (!On(1 + m)) { m++; continue; }
                    int m1 = m; while (m1 < mid && On(1 + m1)) m1++;
                    Wall(KitCatalog.PipeRun, KitZone.Middle, f, ox, oz, u, 1, rec.Base + m * KitCatalog.Floor, (m1 - m) * KitCatalog.Floor, 0, false, VDown, true);
                    m = m1;
                }
                if (top > 1 && On(mid + 1)) Wall(KitCatalog.PipeRun, KitZone.Top, f, ox, oz, u, 1, topY, top - 1, 0, false, VDown, true);
                if (f != corner || mid < 2 || rec.Kind != KitBuilding.Hall) return line;
                int n = 2 + (corner >> 1) % 2;
                for (int k = 0; k < n; k++)
                {
                    int bay = line == 1 ? 1 + k : bays - 2 - k;
                    if (bay < 0 || bay >= bays || !Plain(at[bay, 2])) break;
                    Wall(KitCatalog.PipeRunH, KitZone.Middle, f, ox, oz, c0 + bay * KitCatalog.Bay, KitCatalog.Bay, rec.Base + KitCatalog.Floor, 1, 0, false, VRun, true);
                }
                return line;
            }

            // Hall wall clutter on the middle floors over the band (section 13 Recipes, ASSET-081 round 3 pack): an AC unit on a blank or plated
            // bay, a pipe stack one floor tall on the bay line between two of them; each from its own hash, so the building's stream is untouched.
            void WallClutter(int f, int ox, int oz, int c0, int bays, int mid, int downLine, int[,] at)
            {
                for (int m = 1; m < mid; m++)
                {
                    int y = rec.Base + m * KitCatalog.Floor;
                    for (int i = 0; i < bays; i++)
                    {
                        int u = c0 + i * KitCatalog.Bay, d = LitRoll(Seed, index, f, i, m + 128);
                        if (Plain(at[i, 1 + m]) && d < AcPct)
                            Wall(KitCatalog.WallAc, KitZone.Middle, f, ox, oz, u + 1 + d % 2, 1, y + 1, 1, 0, false, 0, true);
                        if (i > 0 && i != downLine && Plain(at[i - 1, 1 + m]) && Plain(at[i, 1 + m]) && d >= AcPct && d < AcPct + StackPct)
                            Wall(KitCatalog.PipeStack, KitZone.Middle, f, ox, oz, u, 1, y, KitCatalog.Floor, 0, false, VDown, true);
                    }
                }
            }

            // A canopy over a roller door (section 13: at the base top, 2 m out, only over margin cells), in 4 m pieces, cantilevered from the wall
            // (`canopy-post` waits on kr0 and is not placed). Placed whole or not at all: the two cells out from the wall along it must be margin cells (inside
            // the building's HallMargin ring, section 13: the generator keeps that ring off every street, rail and plaza) and unguarded (no street, apron, plaza, lane, rail or pad) and empty up to the base top, and no sight line may cross it (K10, K11).
            public static bool InMargin(Rect2 ring, int x, int z) => x >= ring.X0 && x < ring.X1 && z >= ring.Z0 && z < ring.Z1;
            void Canopy(int f, int ox, int oz, int u, int w)
            {
                int y = rec.Base - CanopyH;
                var ring = cur.Grow(P.HallMargin);
                for (int du = 0; du < w; du++)
                {
                    KitPlan.Cell(ox, oz, f, u + du, true, out int x1, out int z1);
                    for (int d = 0; d < (int)KitCatalog.CanopyOut; d++)
                    {
                        int x = x1 + OutX[f] * d, z = z1 + OutZ[f] * d;
                        if (!InMargin(ring, x, z) || Res.Guarded(x, z)) return;
                        for (int dy = 0; dy < rec.Base; dy++) if (G.Get(x, 1 + dy, z) != 0) return;
                    }
                }
                var probe = new KitInstance { Piece = KitCatalog.Canopy, Face = f, U = u, W = w, Y = 0, Hgt = rec.Base, X = ox + AlongX[f] * u, Z = oz + AlongZ[f] * u };
                Box(probe, KitCatalog.CanopyOut, out float bx0, out float by0, out float bz0, out float bx1, out float by1, out float bz1);
                if (Sights != null) foreach (var s in Sights) if (Crosses(s, bx0, by0, bz0, bx1, by1, bz1)) { Res.Dropped++; return; }
                int n0 = Res.Instances.Count;
                bool ok = true;
                for (int k = 0; k < w && ok; k += KitCatalog.Bay) ok = Wall(KitCatalog.Canopy, KitZone.Base, f, ox, oz, u + k, KitCatalog.Bay, y, CanopyH, 0, false, 0, true);
                if (!ok) Res.Instances.RemoveRange(n0, Res.Instances.Count - n0);
            }

            // Whether a slot's wall is whole behind it and nothing stands in front of it (no instance is added).
            bool Clear(int f, int ox, int oz, int u, int w, int y, int hgt)
            {
                for (int du = 0; du < w; du++)
                {
                    Cell(ox, oz, f, u + du, false, out int bx, out int bz);
                    Cell(ox, oz, f, u + du, true, out int fx, out int fz);
                    for (int dy = 0; dy < hgt; dy++) { byte c = G.Get(bx, 1 + y + dy, bz); if (c == 0 || Neon(c) || G.Get(fx, 1 + y + dy, fz) != 0) return false; }
                }
                return true;
            }

            // One wall piece, if the wall behind it is whole and nothing stands against it. Under 12 m a piece that faces a guarded cell is
            // flat (K10), and an end does not turn a corner into one; a clutter piece that would have to be flat is left out instead.
            bool Wall(int piece, KitZone zone, int f, int ox, int oz, int u, int w, int y, int hgt, byte wrap, bool lit = false, byte variant = 0, bool clutter = false, byte roll = 0)
            {
                bool flat = false; cells.Clear();
                for (int du = 0; du < w; du++)
                {
                    Cell(ox, oz, f, u + du, false, out int bx, out int bz);
                    Cell(ox, oz, f, u + du, true, out int fx, out int fz);
                    for (int dy = 0; dy < hgt; dy++)
                    {
                        byte c = G.Get(bx, 1 + y + dy, bz);
                        if (c == 0 || Neon(c) || (G.Get(fx, 1 + y + dy, fz) != 0 && y + dy >= dockRows)) { if (!clutter) Res.Skipped++; return false; }
                        bool su = du % KitCatalog.Bay == 0 || du == w - 1, sy = dy % KitCatalog.Floor == 0 || dy == hgt - 1;
                        if (su && sy) cells.Add(G.Index(bx, 1 + y + dy, bz));
                    }
                    if (y < KitCatalog.ClearUnder && Res.Guarded(fx, fz)) flat = true;
                }
                if (clutter && flat) return false;
                if ((wrap & 1) != 0 && !CornerFree(ox, oz, f, u - 1, y, hgt)) wrap &= 0xFE;
                if ((wrap & 2) != 0 && !CornerFree(ox, oz, f, u + w, y, hgt)) wrap &= 0xFD;
                if (flat) wrap = 0;
                byte trim = piece == rec.Cap ? rec.CapTrim : rec.Trim;
                if (rec.Set == KitSet.H && (piece == KitCatalog.BayShutter || piece == KitCatalog.Canopy)) trim = Ink.AwnTeal;   // the shutter curtain and the awning cloth (section 13: AwnTeal shutters)
                Res.Instances.Add(new KitInstance
                {
                    Piece = piece, Set = rec.Set, Kind = rec.Kind, Zone = zone, Building = index, Face = f, U = u, W = w, Y = y, Hgt = hgt,
                    X = ox + AlongX[f] * u, Z = oz + AlongZ[f] * u, Depth = 0, Mass = rec.Mass, Trim = trim, Tone = tone, Wrap = wrap, Variant = variant, Lit = lit && KitCatalog.Pieces[piece].Window, Roll = KitCatalog.Pieces[piece].Window ? roll : (byte)0, Flat = flat, Cells = cells.ToArray(),
                });
                return true;
            }

            // The cell diagonally off a corner (in front of metre u, which is one past the face's end): empty, and not guarded under 12 m.
            bool CornerFree(int ox, int oz, int f, int u, int y, int hgt)
            {
                Cell(ox, oz, f, u, true, out int x, out int z);
                for (int dy = 0; dy < hgt; dy++) if (G.Get(x, 1 + y + dy, z) != 0) return false;
                return !(y < KitCatalog.ClearUnder && Res.Guarded(x, z));
            }

            // K12: a roof mark (a roof edge, perch, sniper spot or lift pocket at roof height) within 8 m of a roof footprint.
            bool NearRoofMark(int x0, int z0, int x1, int z1, int h)
            {
                if (Marks == null) return false;
                foreach (var m in Marks)
                {
                    if (m.Kind != MarkKind.RoofEdge && m.Kind != MarkKind.Perch && m.Kind != MarkKind.SniperSpot && m.Kind != MarkKind.Pocket) continue;
                    if (m.Y < Math.Max(RoofMarkLow, h - 1)) continue;
                    int dx = Math.Max(0, Math.Max(x0 - m.X, m.X - (x1 - 1))), dz = Math.Max(0, Math.Max(z0 - m.Z, m.Z - (z1 - 1)));
                    if (dx * dx + dz * dz <= MarkRing * MarkRing) return true;
                }
                return false;
            }

            // The sawtooth teeth FoundryGen wrote (a ToothD x ToothH box across the hall every ToothPitch): one cap a bay of the north face's
            // lattice, so the caps line up with the wall bays below, its north face glazed. In the gap south of every tooth but the first, an
            // angled slope rises from the roof to the tooth's top, so the roof reads as a sawtooth (slope, crest, glazed drop) while every
            // voxel stays covered. A cap goes only on a whole tooth with nothing on it; a slope only on a bare roof gap away from roof marks.
            void Teeth(Rect2 r, int h)
            {
                roofRect = r; roofCover = new bool[r.W * r.D];
                Face(r.W, out int c0, out int bays, out int c1);
                int gap = P.ToothPitch - P.ToothD;
                for (int z = r.Z0, tooth = 0; z + P.ToothPitch <= r.Z1; z += P.ToothPitch, tooth++)
                    for (int s = 0; s < bays + 2; s++)
                    {
                        byte roll = (byte)NorthRoll(Seed, index, s, tooth);   // the cap's north light and the slope's glazed head share it
                        int u = s == 0 ? 0 : s == bays + 1 ? r.W - c1 : c0 + (s - 1) * KitCatalog.Bay, w = s == 0 ? c0 : s == bays + 1 ? c1 : KitCatalog.Bay;
                        if (w <= 0) continue;
                        bool whole = true; cells.Clear();
                        for (int x = r.X0 + u; x < r.X0 + u + w && whole; x++)
                            for (int dz = 0; dz < P.ToothD && whole; dz++)
                            {
                                for (int dy = 0; dy < P.ToothH; dy++) if (G.Get(x, 1 + h + dy, z + dz) == 0) { whole = false; break; }
                                if (whole && G.Get(x, 1 + h + P.ToothH, z + dz) != 0) whole = false;
                                bool ex = x == r.X0 + u || x == r.X0 + u + w - 1, ez = dz == 0 || dz == P.ToothD - 1;
                                if (whole && ex && ez) { cells.Add(G.Index(x, 1 + h, z + dz)); cells.Add(G.Index(x, h + P.ToothH, z + dz)); }
                            }
                        if (!whole) { Res.Skipped++; continue; }
                        byte wrap = (byte)((u == 0 ? 1 : 0) | (u + w == r.W ? 2 : 0));
                        Res.Instances.Add(new KitInstance
                        {
                            Piece = KitCatalog.SawtoothRoofSegment, Set = rec.Set, Kind = rec.Kind, Zone = KitZone.Roof, Building = index, Face = Roof, U = u, W = w, Y = h, Hgt = P.ToothH,
                            X = r.X0 + u, Z = z, Depth = P.ToothD, Mass = rec.Mass, Trim = rec.Trim, Tone = tone, Wrap = wrap, Variant = VCap, Roll = roll, Flat = false, Cells = cells.ToArray(),
                        });
                        // the slope over the gap south of this tooth: bare roof (the roof's top cell under it, nothing on it)
                        int gz = z - gap;
                        if (gap <= 0 || gz < r.Z0) continue;
                        bool bare = true; cells.Clear();
                        for (int x = r.X0 + u; x < r.X0 + u + w && bare; x++)
                            for (int dz = 0; dz < gap && bare; dz++)
                            {
                                if (G.Get(x, h, gz + dz) == 0) { bare = false; break; }
                                for (int dy = 0; dy < P.ToothH; dy++) if (G.Get(x, 1 + h + dy, gz + dz) != 0) { bare = false; break; }
                                bool ex = x == r.X0 + u || x == r.X0 + u + w - 1, ez = dz == 0 || dz == gap - 1;
                                if (bare && ex && ez) cells.Add(G.Index(x, h, gz + dz));
                            }
                        if (!bare) continue;
                        if (NearRoofMark(r.X0 + u, gz, r.X0 + u + w, z, h)) { Res.Dropped++; continue; }
                        Res.Instances.Add(new KitInstance
                        {
                            Piece = KitCatalog.SawtoothRoofSegment, Set = rec.Set, Kind = rec.Kind, Zone = KitZone.Roof, Building = index, Face = Roof, U = u, W = w, Y = h, Hgt = P.ToothH,
                            X = r.X0 + u, Z = gz, Depth = gap, Mass = rec.Mass, Trim = rec.Trim, Tone = tone, Wrap = wrap, Variant = VSlope, Roll = roll, Flat = false, Cells = cells.ToArray(),
                        });
                        for (int x = r.X0 + u; x < r.X0 + u + w; x++) for (int dz = 0; dz < gap; dz++) Covered(r, x, gz + dz);
                    }
            }

            bool[] roofCover; Rect2 roofRect;
            void Covered(Rect2 r, int x, int z) { if (roofCover != null && x >= r.X0 && x < r.X1 && z >= r.Z0 && z < r.Z1) roofCover[(z - r.Z0) * r.W + (x - r.X0)] = true; }

            // The roof deck (section 13 Roofs, kr0 2026-11-20 "rust is more of a texture"): every hall and shed roof cell no tooth or slope
            // covers is skinned flat with the Rust roof texture, the 4 m walk ring at the roof's edge in the walk colour (VWalk) so it reads over
            // it. A deck is the recipe's top line laid on the roof (cornice or parapet, Face Roof; section 13 has no roof surface id), Hgt 0,
            // a skin thick: it stands on nothing, hides nothing and keeps the shed flat (K12). Patches: the 4 m ring rows and columns, 8 m inside.
            // A housing roof (slice 4b) is all deck, `parapet` with the H atlas's Rust roof strip, round every tank, shack and plant voxel; no ring.
            void Decks(Rect2 r, int h)
            {
                bool house = IsHousing(rec.Kind);
                if (rec.Kind != KitBuilding.Hall && rec.Kind != KitBuilding.Shed && !house) return;
                if (roofRect.X0 != r.X0 || roofRect.Z0 != r.Z0 || roofCover == null || roofCover.Length != r.W * r.D) { roofRect = r; roofCover = new bool[r.W * r.D]; }
                for (int z = r.Z0; z < r.Z1; z++) for (int x = r.X0; x < r.X1; x++) if (G.Get(x, 1 + h, z) != 0) Covered(r, x, z);
                var xs = Cuts(r.W); var zs = Cuts(r.D);
                for (int a = 0; a + 1 < zs.Count; a++)
                    for (int b = 0; b + 1 < xs.Count; b++)
                    {
                        int x0 = r.X0 + xs[b], x1 = r.X0 + xs[b + 1], z0 = r.Z0 + zs[a], z1 = r.Z0 + zs[a + 1];
                        bool whole = true, bare = false; cells.Clear();
                        for (int z = z0; z < z1 && whole; z++)
                            for (int x = x0; x < x1; x++)
                            {
                                if (G.Get(x, h, z) == 0) { whole = false; break; }
                                if (!roofCover[(z - r.Z0) * r.W + (x - r.X0)]) bare = true;
                                if ((x == x0 || x == x1 - 1) && (z == z0 || z == z1 - 1)) cells.Add(G.Index(x, h, z));
                            }
                        if (!whole) { Res.Skipped++; continue; }
                        if (!bare) continue;
                        bool ring = !house && (xs[b] < RingW || xs[b + 1] > r.W - RingW || zs[a] < RingW || zs[a + 1] > r.D - RingW);
                        Res.Instances.Add(new KitInstance
                        {
                            Piece = rec.Cap, Set = rec.Set, Kind = rec.Kind, Zone = KitZone.Roof, Building = index, Face = Roof, U = xs[b], W = x1 - x0, Y = h, Hgt = 0,
                            X = x0, Z = z0, Depth = z1 - z0, Mass = rec.Mass, Trim = rec.CapTrim, Tone = tone, Wrap = 0, Variant = ring ? VWalk : VDeck, Flat = false, Cells = cells.ToArray(),
                        });
                    }
                roofCover = null;
            }

            // A roof side cut into the 4 m ring at each end and 8 m patches between (the last one shorter): the cut points from 0 to len.
            static List<int> Cuts(int len)
            {
                var o = new List<int> { 0 };
                if (len <= 2 * RingW) { if (len > RingW) o.Add(len / 2); o.Add(len); return o; }
                o.Add(RingW);
                for (int c = RingW + 2 * RingW; c < len - RingW; c += 2 * RingW) o.Add(c);
                o.Add(len - RingW); o.Add(len);
                return o;
            }
        }
    }
}
