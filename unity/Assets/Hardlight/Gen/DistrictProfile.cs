namespace Hardlight.Gen
{
    // Which district a level was drawn for. The values match Metr0niks.Core.DistrictId (Undercity 1, FoundryBelt 2, ...) so a cast
    // carries one to the other; Gen references no other assembly, so it keeps its own enum, named so it never clashes with Core's
    // in a file that imports both namespaces.
    public enum ProfileId : byte { Undercity = 1, FoundryBelt = 2 }

    // A half-open rectangle in whole metres on the ground plane: [X0, X1) x [Z0, Z1). x east, z north.
    public struct Rect2
    {
        public int X0, Z0, X1, Z1;
        public Rect2(int x0, int z0, int x1, int z1) { X0 = x0; Z0 = z0; X1 = x1; Z1 = z1; }
        public int W => X1 - X0;
        public int D => Z1 - Z0;
        public int CX => (X0 + X1) / 2;
        public int CZ => (Z0 + Z1) / 2;
        public bool Contains(int x, int z) => x >= X0 && x < X1 && z >= Z0 && z < Z1;
        public bool Overlaps(Rect2 o) => X0 < o.X1 && o.X0 < X1 && Z0 < o.Z1 && o.Z0 < Z1;
        public bool Inside(int w, int d) => X0 >= 0 && Z0 >= 0 && X1 <= w && Z1 <= d;
        public Rect2 Grow(int m) => new Rect2(X0 - m, Z0 - m, X1 + m, Z1 + m);
        public Rect2 Shift(int dx, int dz) => new Rect2(X0 + dx, Z0 + dz, X1 + dx, Z1 + dz);
        // Edge-to-edge distance to another rect, squared (0 when they touch or overlap). Integer, so callers compare with gap * gap.
        public long GapSq(Rect2 o)
        {
            long gx = System.Math.Max(0, System.Math.Max(o.X0 - X1, X0 - o.X1));
            long gz = System.Math.Max(0, System.Math.Max(o.Z0 - Z1, Z0 - o.Z1));
            return gx * gx + gz * gz;
        }
        public override string ToString() => $"({X0},{Z0})-({X1},{Z1})";
    }

    // A named zone of a district (city-planning section 12): a hard rectangle.
    public struct Zone
    {
        public string Name; public Rect2 Area;
        public Zone(string name, Rect2 a) { Name = name; Area = a; }
    }

    // A street of a district's profile: its full clear rectangle; AlongX is its running direction (its width is the other side).
    public struct Street
    {
        public string Name; public Rect2 Area; public bool AlongX;
        public Street(string name, Rect2 a, bool alongX) { Name = name; Area = a; AlongX = alongX; }
        public int Width => AlongX ? Area.D : Area.W;
    }

    // A district's shape and every placeholder number its generator and mission sites use (build plan section 13, TDD-D38, TDD-D41):
    // one home for the tunables, never a literal in FoundryGen or MissionSites. Every value of Foundry is a T (tunable) kr0 has not
    // confirmed (design/city-planning.md section 12). Every Lo/Hi pair is inclusive. Each access to Undercity or Foundry returns a fresh copy, so a test may change
    // one without touching another.
    public sealed class DistrictProfile
    {
        public ProfileId Id;
        // ---- size and heights (metres)
        public int L, D, H;                 // x, z, y
        public int DeckY, PodY;             // Foundry: the gallery deck's top and the slag yard floor (street level)
        public int St, MainSt;              // side street and main street widths
        public int ExtractR, DiscMargin;    // the zone radius; the slag yard's clear disc is ExtractR + DiscMargin (63 m)
        public int TerminalPadR;            // the painted ring at the terminal's foot
        public int Headroom;                // clear metres over every street and plaza
        public int[] BandX;                 // the five bands' x edges for RaidLevel (AvA, DeckX, AvB, PodX)

        // ---- zones, streets, rail
        public Zone[] Zones;
        public Street[] Streets;
        public int[][] Rail;                // the spur's centreline, (x, z) corners; the last is the quay buffer
        public int RailW, RailBufferH;
        public Rect2 InsertPad, Depot, Dock, Pickup, YardApron;
        public int[] Insert;                // the insertion point (x, z)
        public int[][] Route;               // the uplink raid's waypoints (x, z), insertion to terminal
        public int[] T;                     // the uplink terminal (x, z): the slag yard's centre

        // ---- the Convoy (section 12 "Convoy route")
        public int[][] ConvoyRoute;         // the truck's centreline: depot, G1, G2, the corner, G3, G4, dock
        public int[] GateAt;                // the ConvoyRoute index of each gate, in order G1..G4
        public string[] GateNames;
        public int[][] PlazaSize;           // per gate: w (x), d (z), centred on the gate
        public int TrainGate;               // the gate a train crosses (G3, index 2)
        public int ConvoyGates, ConvoyLenLo, ConvoyLenHi, FilletR;
        public int TruckLaneW, ConvoyLaneW, LaneClearH, LaneMargin;
        public int PlazaGap, PlazaKeyGap;   // plazas apart from each other; from the dock and Pickup
        public int GatePostOff;             // a gate's guard posts sit this far in from the plaza's corners

        // ---- Strike (section 12 "Strike sites")
        public int StrikeSites, StrikeSitesHigh, StrikeHighAlert;
        public int SiteSize, SiteGap, SiteMinSpacing, SiteKeyGap, MissionTries;
        public int[] SiteJitter;            // per site: how far a compound may slide; 0 for a walled site (its walls never move)
        public Rect2[] SiteAnchors;         // ladle gantry, smelter yard, cooling towers pump house
        public int SharedGateSite, SharedGate;   // site 1 may overlap G2's plaza (one raid plays at a time)
        public int SitePosts, PostGap, PostClear, PostTriesPer, PostScanStep;

        // the ladle gantry (site 1): a gallery on legs over the run's north apron, vats on its deck
        public Rect2 Gallery;
        public int GalleryThick;
        public int[] GalleryLegX; public int GalleryLegZ, LegSize;
        public int[] VatX; public int VatZ, VatSize, VatH;
        public int[][] Site1Steps;          // x0, z0, x1, z1, top: a container stair from the apron to the deck (the roof route)

        // the smelter yard (site 2): a walled yard, the smelter and its chimney stack
        public int WallH, WallT, YardGateZ, YardGateW;
        public Rect2 Smelter; public int SmelterH;
        public Rect2 Stack; public int ChimneyH;          // the stack's footprint; it falls due east, ChimneyH long
        public int[][] Site2Steps;

        // the cooling towers (site 3): a walled pump-house compound, a covered service tunnel east, four towers, a pipe rack
        public Rect2 PumpHouse; public int PumpH;
        public int[] TunnelPortal; public int TunnelW, TunnelClear, TunnelRoofT, TunnelLenLo, TunnelLenHi;   // TunnelClear >= WalkClear (the nav bakes 11 m)
        public int[] TowerX, TowerZ; public int TowerDLo, TowerDHi, TowerHLo, TowerHHi;
        public Rect2 PipeRack; public int RackTop;        // from the fallen chimney's tip to the compound wall
        public Rect2[] Pipes; public int PipeH;

        // ---- the uplink slag yard (section 12 "Uplink slag yard")
        public int PitCount, PitSize, PitRLo, PitRHi, PitGapMin, PitGaps, PitMinApart, PitStride, PitEdgeM, PitSpireM, BandOuter, BandPropPct;
        public Rect2 Spire; public int SpireH, UplinkTop, UplinkW, StripeY;
        public int[][] PerchAt;             // candidate tall-gantry perches (x, z)
        public int PerchDeckT, PerchLeg;
        public int PerchDeck, PerchYLo, PerchYHi, PerchUpLo, PerchUpHi, PerchRLo, PerchRHi, PerchGap, PerchPerSector, PerchCount;
        public int VentCount, VentR;

        // ---- buildings
        public Rect2 CanyonArea; public int HallWLo, HallWHi, HallDLo, HallDHi, HallHLo, HallHHi, CanyonLo, CanyonHi, HallMargin, HallLo, HallHi;
        public Rect2[] EastHalls; public int HallExtraPct;   // the first east hall always, the second (and row B's fourth) at HallExtraPct
        public int ToothH, ToothD, ToothPitch;               // the sawtooth roof
        public int TowerWaistPct, TowerWaistIn;              // a cooling tower narrows by TowerWaistIn above TowerWaistPct of its height
        public int[] StackX, StackZ, FillerZ; public int StackW, StackD, StackHLo, StackHHi;
        public int[] CraneAt; public int CraneW, CraneH, CraneJib;
        public Rect2 FreightCar; public int FreightH, FreightPct;
        public int BollardStep, BollardSouthOff, BollardNorthOff;   // bollards every BollardStep, this far south of the run and north of it
        public int KeepM;                    // fill keeps this far off the tunnel and the perches
        public int RubbleH;                  // a collapsed site's rubble (F11; slice 5 moves it to MissionTune when collapses draw rubble)

        // ---- walks (F5, F6)
        public int WalkClear, WalkFoot, MaxDrop, RoofClimb, RoofGap;

        // The Undercity as RaidGen draws it today: read only, so nothing moves (RaidGenTests pins unchanged). Fields RaidGen has
        // no use for stay null or zero.
        public static DistrictProfile Undercity => new DistrictProfile
        {
            Id = ProfileId.Undercity,
            L = RaidGen.L, D = RaidGen.D, H = RaidGen.H, DeckY = RaidGen.DeckY, PodY = RaidGen.PodY,
            St = RaidGen.St, MainSt = RaidGen.DeckW, ExtractR = RaidGen.ExtractR, DiscMargin = 0, TerminalPadR = RaidGen.TerminalPadR,
            Headroom = RaidGen.Clear, WalkClear = RaidGen.Clear, WalkFoot = RaidGen.Foot, MaxDrop = RaidGen.MaxDrop,
        };

        // The Foundry Belt (op 2): design/city-planning.md section 12, build plan section 13. Grid 600 x 480 x 96, origin south-west.
        public static DistrictProfile Foundry => new DistrictProfile
        {
            Id = ProfileId.FoundryBelt,
            L = 600, D = 480, H = 96, DeckY = 14, PodY = 0, St = 24, MainSt = 32, ExtractR = 55, DiscMargin = 8, TerminalPadR = 5, Headroom = 12,
            BandX = new[] { 115, 150, 330, 430 },

            // Zones. The canyons start at z 92 (the table's 91 overlapped the run by 1 m: F1 allows no overlap but site 1's).
            Zones = new[]
            {
                new Zone("scrap yard", new Rect2(0, 0, 115, 150)),
                new Zone("slag run", new Rect2(115, 40, 504, 92)),
                new Zone("furnace canyons", new Rect2(150, 92, 429, 290)),
                new Zone("smelter yard", new Rect2(16, 320, 156, 455)),
                new Zone("cooling towers", new Rect2(195, 325, 345, 465)),
                new Zone("quay", new Rect2(508, 15, 600, 180)),
                new Zone("control spire", new Rect2(430, 272, 600, 470)),
            },
            // Streets. The run reaches the map edge and the west road and spine start at the run (z 82), so every end meets a line or
            // the edge (F12); the east lane runs to the north edge for the same reason (section 12 had z 317-440).
            Streets = new[]
            {
                new Street("run", new Rect2(112, 50, 600, 82), true),
                new Street("avenue", new Rect2(142, 100, 528, 132), true),
                new Street("north street", new Rect2(118, 293, 452, 317), true),
                new Street("west road", new Rect2(118, 82, 142, 317), false),
                new Street("spine", new Rect2(404, 82, 428, 317), false),
                new Street("east lane", new Rect2(372, 317, 396, 480), false),
                new Street("connector", new Rect2(188, 82, 212, 100), false),
            },
            Rail = new[] { new[] { 0, 26 }, new[] { 350, 26 }, new[] { 350, 160 }, new[] { 508, 160 } },
            RailW = 16, RailBufferH = 2,
            InsertPad = new Rect2(16, 50, 48, 82), Depot = new Rect2(64, 46, 112, 86), Dock = new Rect2(528, 80, 576, 128),
            Pickup = new Rect2(504, 36, 528, 60), YardApron = new Rect2(428, 272, 470, 330),
            Insert = new[] { 32, 66 },
            Route = new[] { new[] { 32, 66 }, new[] { 200, 66 }, new[] { 200, 116 }, new[] { 416, 116 }, new[] { 416, 305 }, new[] { 460, 305 }, new[] { 512, 352 } },
            T = new[] { 512, 352 },

            ConvoyRoute = new[] { new[] { 112, 66 }, new[] { 144, 66 }, new[] { 200, 66 }, new[] { 200, 116 }, new[] { 350, 116 }, new[] { 476, 116 }, new[] { 552, 104 } },
            GateAt = new[] { 1, 2, 4, 5 },
            GateNames = new[] { "weigh-gate", "furnace gate", "rail crossing", "quay gate" },
            PlazaSize = new[] { new[] { 40, 52 }, new[] { 56, 52 }, new[] { 64, 48 }, new[] { 64, 48 } },
            TrainGate = 2,
            ConvoyGates = 4, ConvoyLenLo = 400, ConvoyLenHi = 500, FilletR = 24,
            TruckLaneW = 8, ConvoyLaneW = 16, LaneClearH = 6, LaneMargin = 4,
            PlazaGap = 8, PlazaKeyGap = 16, GatePostOff = 4,

            StrikeSites = 3, StrikeSitesHigh = 4, StrikeHighAlert = 4,
            SiteSize = 60, SiteGap = 80, SiteMinSpacing = 120, SiteKeyGap = 40, SiteJitter = new[] { 4, 0, 0 }, MissionTries = 8,
            SiteAnchors = new[] { new Rect2(170, 38, 230, 98), new Rect2(80, 342, 140, 402), new Rect2(240, 366, 300, 426) },
            SharedGateSite = 0, SharedGate = 1,
            SitePosts = 3, PostGap = 8, PostClear = 8, PostTriesPer = 8, PostScanStep = 4,

            Gallery = new Rect2(170, 82, 230, 94), GalleryThick = 2,
            GalleryLegX = new[] { 172, 214, 226 }, GalleryLegZ = 92, LegSize = 2,
            VatX = new[] { 172, 180, 216, 224 }, VatZ = 86, VatSize = 4, VatH = 4,
            Site1Steps = new[] { new[] { 230, 84, 236, 92, 12 }, new[] { 236, 84, 242, 92, 8 }, new[] { 242, 84, 248, 92, 4 } },

            WallH = 12, WallT = 2, YardGateZ = 324, YardGateW = 12,
            Smelter = new Rect2(92, 352, 132, 392), SmelterH = 28,
            Stack = new Rect2(132, 368, 140, 376), ChimneyH = 60,
            Site2Steps = new[] { new[] { 60, 312, 68, 320, 8 }, new[] { 60, 306, 68, 312, 4 } },

            PumpHouse = new Rect2(242, 368, 266, 388), PumpH = 12,
            TunnelPortal = new[] { 345, 395 }, TunnelW = 16, TunnelClear = 12, TunnelRoofT = 2, TunnelLenLo = 30, TunnelLenHi = 60,
            TowerX = new[] { 218, 322 }, TowerZ = new[] { 350, 440 }, TowerDLo = 32, TowerDHi = 34, TowerHLo = 40, TowerHHi = 55,
            PipeRack = new Rect2(196, 368, 240, 376), RackTop = 8,
            Pipes = new[] { new Rect2(199, 326, 343, 330), new Rect2(199, 459, 343, 463) }, PipeH = 4,

            PitCount = 8, PitSize = 10, PitRLo = 66, PitRHi = 76, PitGapMin = 16, PitGaps = 6, PitMinApart = 2, PitStride = 3, PitEdgeM = 1, PitSpireM = 4, BandOuter = 90, BandPropPct = 15,
            Spire = new Rect2(492, 417, 532, 457), SpireH = 48, UplinkTop = 94, UplinkW = 8, StripeY = 40,
            PerchAt = new[]
            {
                new[] { 582, 424 }, new[] { 562, 440 },                       // sector east (-30 to 90 degrees)
                new[] { 420, 380 }, new[] { 440, 420 },                       // sector west (90 to 210)
                new[] { 470, 265 }, new[] { 505, 258 }, new[] { 545, 262 },   // sector south (210 to 330)
            },
            PerchDeckT = 2, PerchLeg = 2, PerchDeck = 8, PerchYLo = 34, PerchYHi = 44, PerchUpLo = 25, PerchUpHi = 45, PerchRLo = 64, PerchRHi = 110,
            PerchGap = 8, PerchPerSector = 2, PerchCount = 6,
            VentCount = 3, VentR = 40,

            CanyonArea = new Rect2(150, 148, 396, 285),
            HallWLo = 40, HallWHi = 43, HallDLo = 48, HallDHi = 56, HallHLo = 24, HallHHi = 32, CanyonLo = 24, CanyonHi = 26, HallMargin = 8,
            HallLo = 7, HallHi = 9,
            EastHalls = new[] { new Rect2(436, 180, 496, 230), new Rect2(520, 184, 576, 232) }, HallExtraPct = 50,
            ToothH = 3, ToothD = 4, ToothPitch = 8, TowerWaistPct = 60, TowerWaistIn = 2,
            StackX = new[] { 4, 40, 76 }, StackZ = new[] { 3, 96, 128 }, FillerZ = new[] { 160, 196, 232, 268 },
            StackW = 16, StackD = 12, StackHLo = 6, StackHHi = 12,
            CraneAt = new[] { 100, 112 }, CraneW = 3, CraneH = 30, CraneJib = 28,
            FreightCar = new Rect2(430, 158, 494, 162), FreightH = 5, FreightPct = 50,
            BollardStep = 12, BollardSouthOff = 9, BollardNorthOff = 8, KeepM = 2, RubbleH = 4,

            WalkClear = RaidGen.Clear, WalkFoot = 3, MaxDrop = 6, RoofClimb = 4, RoofGap = 6,
        };

        // Strike sites at an alert (D129: 3, or StrikeSitesHigh at alert StrikeHighAlert and up).
        public int StrikeSitesAt(int alert) => alert >= StrikeHighAlert ? StrikeSitesHigh : StrikeSites;
    }
}
