namespace Hardlight.Gen
{
    // Which district a level was drawn for. The values match Metr0niks.Core.DistrictId (Undercity 1, FoundryBelt 2, ...) so a cast
    // carries one to the other; Gen references no other assembly, so it keeps its own enum, named so it never clashes with Core's
    // in a file that imports both namespaces.
    public enum ProfileId : byte { Undercity = 1, FoundryBelt = 2, Arena = 200 }   // Arena: the Lab's own district (ArenaGen, TDD-D46), 200 so it never takes a Core.DistrictId value (3 is the Night Bazaar); RaidSpec.FromWire refuses it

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
        public int[][] Rail;                // the spur's centreline, (x, z) corners; the last is its buffer stop (slice M4: in the O3 pocket)
        public Rect2 QuayTrack;             // slice M4: the quay's own yard track (x 508-536), buffer-stopped at both ends, not joined to the spur
        public Rect2[] RailBuffers;         // slice M4: the buffer stops at the rail ends (the spur's, the quay track's two)
        public int RailW, RailBufferH;
        public Rect2 InsertPad, Depot, Dock, Pickup, YardApron;
        public int[] Insert;                // the insertion point (x, z)
        public int[][] Route;               // the uplink raid's waypoints (x, z), insertion to terminal
        public int[] T;                     // the uplink terminal (x, z): the slag yard's centre

        // ---- the Convoy (section 12 "Convoy route" and "Stops", GDD-D132 proposed; build plan slice 2 "Route-length change")
        public int[][] ConvoyRoute;         // branch A's centreline (x, z): the depot's truck spot to the dock, right-angle corners only
        public int[][] ConvoyBranchB;       // branch B from the fork to the rejoin, both included (x, z); B is A with this in place of A's fork..rejoin
        public int ForkAt, RejoinAt;        // the ConvoyRoute index of the fork and of the rejoin
        public StopKind[] StopKinds;        // depot, the eight stops, dock, in route order
        public string[] StopNames;
        public int[][] TruckAt;             // per stop: the truck spot (x, z), the truck's centre, on branch A (and on B)
        public int[][][] ControlAt;         // per stop: control spots (x, z, ring radius; 0 for a console or cache); none at the depot and dock
        public Rect2[] StopPlaza;           // per stop: the plaza rectangle (the depot's yard, the dock)
        public int ConvoyLenLo, ConvoyLenHi, BranchBExtraLo, BranchBExtraHi, FilletR, Fillets;
        public int StopMinGap, ControlLo, ControlHi, ControlWalkPct;   // F3 route between truck spots; F4 control distance; F15 walk <= pct of straight
        public int TruckLaneW, ConvoyLaneW, LaneClearH, LaneMargin;
        public int PlazaGap, PlazaKeyGap;   // plazas apart from each other; from the dock and Pickup
        public int StopPosts;               // guard posts per stop plaza (none at the depot and dock), off the lane
        // fixtures
        public Rect2 ScaleHouse; public int ScaleH;                    // the weigh-gate's scale house (State)
        public int[] CraneHook; public Rect2 CraneDrop;                // the furnace gate's ladle crane hook and its container's footprint
        public int[] TrainAt; public int TrainLen, ShuntClear;         // the train's centre on the spur at the rail crossing; spur clear beyond the lane for the shunt
        public int[][] GantryLegs; public int GantryLeg, GantryDeckT;  // the plate store's gantry crane (deck top at DeckY)
        public Rect2 Cache, PodPad, PodPadB;                           // the refuel cache and pod pad (paint), branch B's pod pad on the west road
        public int[][] ValveAt; public Rect2 SpillCrust;               // the slag spill's three valve posts (marks) and its crust lane
        public int BarricadeStop, BarricadeAt, BarricadeClear;         // a lane barricade BarricadeAt m of route after that stop's truck spot; lane clear both sides
        // ---- the Convoy level (GDD-D183, fun round 1b; Gen/ConvoyLevel.cs): voxels after the layout, no draws
        public int ConvoyLevelParts;                                   // bits: 1 the furnace gate's covered bay, 2 the dock's walls and crane deck, 4 the route cover (0: none, the sweep's steps)
        public Rect2 QuayBerth, DockQuayMouth;                         // DockQuayMouth: kept open east of the dock's east gate; QuayBerth: the old dock's quay, still painted, where the avenue and the dock road end (F12)
        public int BayLen, BayRoofT, BayWallH, BayWallOff, BayPost;    // the furnace bay: roof over the truck spot BayLen along, bottom at Headroom + 1; a wall BayWallOff off the centreline away from the console
        public int DockWallH, DockWallT, DockGateW;                    // the dock's walls round Dock, two gates (west and east) DockGateW wide on the route's line
        public int DeckTop, DeckHalfX, DeckHalfZ;                      // the dock's crane deck: top at DeckTop (DeckY: a mech walks under it, NavClear 11), over the truck spot, on GantryLeg legs; a pilot on it counts as with the truck (Raid.OnDeck)
        public int[][] DockGateSpawn; public int DockSpawnLo, DockSpawnHi; // the last load's fallback spot outside each gate (west, east), and how far beyond a gate a surge lands
        public int CoverEvery, CoverLo, CoverHi, CoverLen, CoverH, CoverIn, CoverT;   // route cover: a block every CoverEvery m (CoverLo to CoverHi when blocked), CoverLen long, CoverIn m off the centreline's lane edge, CoverT thick
        public Rect2[] ConvoyPlazaCover;                               // fixed cover blocks: the furnace bay's mouth and checkpoint 2's plaza
        // spawn pockets (game-feel, architect 2026-11-16)
        public int[][] LiftPocketAt; public int[] LiftRoofFrom;        // the plate store's lift pockets on the ground, and where a scan south finds a hall roof
        public int PocketLo, PocketHi, PocketSpreadDeg, RoofMinY, RoofScan;
        public int AmbushOffLo, AmbushOffHi, AmbushShift;              // ambush pockets beside each leg: off the centreline, along it
        public int AmbushOffStep, AmbushShiftStep;                     // the scan's steps out from the lane and along it
        public int AmbushCoverR, AmbushCoverH;                         // a pocket has cover with a wall or hall AmbushCoverH tall within AmbushCoverR of its footprint
        public int RoofLevelHalf, RoofEdgeIn;                          // a roof pocket's level square (half side); a roof-edge mark this far in from the edge
        public int[][] BPerchAt; public int BPerchYLo, BPerchYHi;      // branch B's sniper gantries over the west road
        public int RoofEdgeR;                                          // branch A's roof edges within this of the canyon street's lane
        public Rect2 ShedArea; public int ShedDLo, ShedDHi, ShedHLo, ShedHHi;   // the flank shed (x fixed, z drawn) west of the canyon street

        // ---- Strike (section 12 "Strike sites")
        public int StrikeSites, StrikeSitesHigh, StrikeHighAlert;
        public int SiteSize, SiteGap, SiteMinSpacing, SiteKeyGap, MissionTries;
        public int[] SiteJitter;            // per site: how far a compound may slide; 0 for a walled site (its walls never move)
        public Rect2[] SiteAnchors;         // ladle gantry, smelter yard, cooling towers pump house
        public int SharedGateSite, SharedGate;   // site 1 shares the furnace gate's plaza (stop 2; one raid plays at a time)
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
        public Rect2 CanyonArea; public int HallWLo, HallWHi, HallDLo, HallDHi, HallHLo, HallHHi, CanyonLo, CanyonHi, HallMargin, CanyonHalls, EastHallsLo, EastHallsHi, HallBandY;   // section 12 (review 2026-11-16): five canyon halls, one or two east halls, and the flank shed apart
        public Rect2[] EastHalls; public int HallExtraPct;   // the first east hall always, the second at HallExtraPct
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

        // ---- structure (design/city-planning.md section 13, Foundry kit slice 4a; FoundryStructure): housing H1 to H6, yard walls,
        // fences and gates, roof cover and the conveyor bridge, all voxels (S) on their own stream after MissionSites. Structure false is
        // for tests only (K2, K14: the section 12 district as it was). Every number is a T.
        public bool Structure;
        public Rect2[] HousingAt;           // H1 to H5 (H6 is found in an empty canyon slot)
        public bool[] HousingTenement;      // per rect: tenement (true) or workshop block
        public int[] HousingLotLo, HousingLotHi, HousingGap;   // per rect: a lot's length along the rect's long side, the gap between lots (H2: 4 m, closed by yard walls)
        public int[] HousingBack;           // per rect: the back side that takes a yard wall (0 west, 1 east, 2 south, 3 north)
        public int Lattice;                 // new footprints sit on this world lattice (section 13: 4 m)
        public int HousingFloor;            // a housing floor (3 m)
        public int TenBase, TenFloorLo, TenFloorHi, TenTop, TenCap;     // tenement: base, floors, top band, roof cap (floors that pass the cap are not drawn)
        public int ShopBase, ShopFloorLo, ShopFloorHi, ShopTop, ShopCap; // workshop block
        public int H6MinH;                  // H6's least height: mirrors the Sim jet reach from the street, 16.41 m (JetApex 15.4 + HlTune.StepUp 1.01), plus margin, like BridgeChunk mirrors HlTune.UpperChunk; a shorter H6 is skipped
        public int H6Below, H6WMin, HousingMinFloors;   // H6: the neighbour hall's roof minus this; its least width and depth; a block needs this many floors
        public int HousingLotMin;           // a lot that touches a mark, keep-out or sight line shortens on the lattice down to this before it slides (section 13: 12 m)
        public int YardBackM;               // a filler (yard wall, gate, fence) keeps this far (box) off a tenement, so no tenement roof is one jet off its top (exploit audit EX-4)
        public int HousingMarkM;            // a lot keeps this far (box) from every mark: an ambush pocket's cover ring, WalkFoot + AmbushCoverR + 1
        public int SkylineR;                // no housing over half a stack's or tower's height within this
        public int FillerH, FillerT, FillerRun, FillerOpen, GateW, GateH, FillerMarkM;   // fence and yard wall 3 m x 1 m; 36 m runs then 12 m open; the closed yard gate 8 x 4
        public int FlueW, FlueH, FluesHi, TankW, TankH, ShackH, PlantH, CoverEdgeIn, CoverMarkM, CoverTries, CoverRoofCap;   // roof cover; CoverRoofCap: a tenement's roof with its cover
        public int CoverPerchM;             // roof cover keeps this far (box) off every Perch and SniperSpot mark: a cover top plus a jet and a dash reach about 24 m (exploit audit EX-5)
        public int SightLaneR, SightLaneStep, SightDiscOut;   // sight lines (section 13 rule 3): each Perch, SniperSpot and Turret to lane points this close, every step m, and to the terminal and this far out from it
        public int BridgeW, BridgeT, BridgeSpanMax, BridgeUnder, BridgeEdgeIn, BridgeJointMax, BridgeMarkM;   // the conveyor bridge
        public int BridgeLipJoint;          // a landing lip stops this far (metres) from the bridge end: the joint a mech crosses on foot (section 13, fix round W)
        // ---- ground relief (slice F2, FoundryGround): wall trench cuts (the floor voxel removed, 1 m deep) and loading docks (a 1 m step), on
        // their own stream after the structure. Ground false is for tests (the world as before F2). Every number is a T.
        public bool Ground;
        public int DockPerHall, DockW, DockD, DockH, DockApron, DockSide, DockHead, DockMin;   // DockSide: free metres either side; DockHead: clear rows over dock and apron; DockMin: the least docks a seed should get (tests)
        public int DockBlock;               // District's street chunk cell (Sim HlTune.StreetChunk, 12 m; Gen cannot see Sim): a dock never crosses its line out from the wall (EX-1)
        public int GroundBay, GroundCorner;  // the kit's bay lattice (KitCatalog.Bay, CornerMin; Gen cannot see Runtime): a dock's front is two bays
        public int TrenchOff, TrenchMin, TrenchKeep, TrenchGapDock, GrateLo, GrateHi, OpenLo, OpenHi, GrateMaxPct, MarkClearM;   // TrenchOff: the run's line off the face (cut cells Off - 1 and Off); TrenchKeep: kept floor at each end
        public int BridgeChunk;             // District's upper chunk cell (Sim HlTune.UpperChunk, 8 m; Gen cannot see Sim): the bridge's joint end stops outside that hall's cell
        // ---- mid-scale industry (slice E, FoundryIndustry; design/plans/2026-11-22-foundry-industry-e.md): pipes, the ore line, cranes and the
        // tank farm as voxels (S) at or under IndSolidMax and on every off-street top; galleries, jibs and anything higher over a street,
        // plaza, lane, rail or pad view only (D, no voxel). On their own stream after the ground pass. Industry false is for tests (the world
        // as before E). Every number is a T.
        public bool Industry;
        public int IndSolidMax, IndOverMin;  // S at or under this over a street (14); D overhead never under IndOverMin over a street, plaza, lane, rail or pad (K10: 12)
        public int IndMarkM, IndPerchM, IndLaneM, IndHousingM, IndFillerM, IndGroundM, IndBridgeM;   // keep-outs (box): marks, S tops off Perch and SniperSpot (K12), lane band, housing, fillers, F2 cuts and docks, the conveyor bridge
        public int R1X0, R1X1, R1Z;          // the gas main: west housing's x, east housing's end, the pipe's axis (z)
        public int R1Module, R1BellowsEvery; // pipe module length; every this many modules a bellows
        public int[] C1Corridor;             // the pipe bridge: west and east bound of the towers' x (4 m off the Stop 5 and 6 plazas), the x step
        public int[] C1SouthZ1;              // the south tower's north edge, tried in order (span 32 then 40 m to the north tower)
        public int C1NorthZ0, C1Truss, C1GateLo, C1GateHi;   // the north tower's south edge; truss module; the height gates' distance off the bridge
        public Rect2 OreHopper, OreT1, OreT2; public int OreGalleryY, OreTrestle1X, OreTrestle2Z, OreGalleryW;   // the ore line (T1, T2 10 x 10), gallery underside, trestles
        public int[][] K2At; public int K2Plinth, K2Jib, K2StackM, K2PadM, K2RailM;   // scrap-yard slewing crane: candidate plinth corners, plinth, jib sweep, keep-offs
        public Rect2 K3Plinth;               // the quay slewing crane's plinth
        public int[] K4At;                   // the quay portal crane's centre (x, z)
        public Rect2 TankFarm;               // the quay tank farm's ring (x, z)
        // ---- the war works (slice G, FoundryWorks; design/plans/2026-11-23-foundry-war-works-g.md): parts yards, the first east hall's open
        // front, the test yard, the siding, the section gantry and the power rows, after the industry pass on their own stream. Sites from the
        // Step 0 free-cell scan (seeds 1-60 and 4242). Works false is for tests (the world as before G). Every number is a T.
        public bool Works;
        public int WorksIndM, WorksConvoyM, WorksGateM, WorksDeckM;   // keep-outs: E's footprints, Convoy 1b's dock, plaza and controls, the dock gates' approach, the crane deck
        public int WorksStreetBand, WorksStreetChunk, WorksUpperChunk;   // District's chunk cells (HlTune.StreetBand, StreetChunk, UpperChunk; Gen cannot see Sim)
        public Rect2[] WorksYardA, WorksYardB; public int WorksYardBMax, WorksYardChunkMax, WorksRowD, WorksAisle, WorksGap;   // parts yards: candidate rects, rows, gaps
        public int AlcoveW, AlcoveD, AlcoveH, AlcoveFrameIn, AlcoveRoofMin, AlcoveSpineTop;   // W3: the alcove cut in the first east hall's south face, the frame's distance in
        public Rect2 TestYard; public int[] StandAt, TestGate; public int StandBraceTop; public int[][] BlastWallAt, WreckAt; public int WreckLo, WreckHi;   // W4
        public int SidingX0, SidingZ, SidingGap; public int[] TurnoutAt;   // W5: the first buffer stop's x, the cars' centre line, the coupling gap; the turnout's west x and its north z (onto the spur)
        public int[] RunwayX; public int RunwaySouthZ, RunwayY, RunwayLoadY;   // W6: legs' x span, the legs' z, runway underside, the hung load's underside
        public int[] HallRow, TestYardRow;   // W9: transformer rows (x, z, yaw)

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
        /// <summary>GDD-D183 (GF-6): the Convoy level parts every new Foundry profile takes (7: all). Tests and the verifier's stepped sweep set it, then put it back; play never changes it.</summary>
        public static int ConvoyLevelPartsDefault = 7;
        /// <summary>Slice M0 (design/plans/2026-11-23-foundry-authored-map.md): every op-2 raid builds the Foundry from this one seed; the raid seed still rolls the waves. 4242 because every Foundry slice (F1 to F2, E) was built and captured on it.</summary>
        public const int FoundrySeed = 4242;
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
                new Zone("quay", new Rect2(508, 15, 600, 256)),
                new Zone("control spire", new Rect2(430, 272, 600, 470)),
                new Zone("east margin", new Rect2(429, 92, 508, 272)),
            },
            // Streets. Slice M4 (design/plans/2026-11-23-foundry-m4-lane-edits.md): the lane streets are 24 m wall to wall, so the run
            // ends at the spine's east wall (x 428), the avenue runs from the canyon to the spine, the spine is two streets (the avenue's
            // north wall and the apron's south wall cut it) and the connector is the gallery apron, a back street behind the 16 m opening O1.
            // Every end meets a line, a plaza or a back street (F12); the east lane runs to the north edge (section 12 had z 317-440).
            Streets = new[]
            {
                new Street("run", new Rect2(112, 54, 428, 78), true),
                new Street("avenue", new Rect2(188, 104, 428, 128), true),
                new Street("north street", new Rect2(118, 293, 428, 317), true),
                new Street("west road", new Rect2(118, 82, 142, 317), false),
                new Street("spine north", new Rect2(404, 54, 428, 128), false),
                new Street("spine south", new Rect2(404, 172, 428, 317), false),
                new Street("east lane", new Rect2(372, 317, 396, 480), false),
                new Street("canyon street", new Rect2(188, 104, 212, 293), false),
                new Street("quay apron street", new Rect2(404, 172, 564, 196), true),
                new Street("dock road", new Rect2(540, 128, 564, 196), false),
            },
            Rail = new[] { new[] { 0, 26 }, new[] { 350, 26 }, new[] { 350, 98 } },   // slice M4, city-planner ruling 2026-11-23: the spur ends at its buffer stop in the O3 pocket
            QuayTrack = new Rect2(508, 152, 536, 168), RailBuffers = new[] { new Rect2(342, 98, 358, 100), new Rect2(508, 152, 510, 168), new Rect2(534, 152, 536, 168) },
            RailW = 16, RailBufferH = 2,
            InsertPad = new Rect2(16, 50, 48, 82), Depot = new Rect2(64, 46, 112, 86), Dock = new Rect2(508, 168, 556, 204),   // 1b: the walled bay at the apron street's east end (was the quay berth, QuayBerth)
            Pickup = new Rect2(504, 36, 528, 60), YardApron = new Rect2(430, 272, 470, 330),
            // the yard apron starts at x 430 (was 428): the slag spill's plaza (section 12: x 396-430) ends there
            Insert = new[] { 32, 66 },
            Route = new[] { new[] { 32, 66 }, new[] { 130, 92 }, new[] { 130, 305 }, new[] { 384, 305 }, new[] { 384, 350 }, new[] { 512, 352 } },   // slice M7: the Uplink route on open ground round M4's walls (scrap yard, west road, north street, the east lane's mouth, the yard apron)
            T = new[] { 512, 352 },

            ConvoyRoute = new[] { new[] { 76, 66 }, new[] { 416, 66 }, new[] { 416, 116 }, new[] { 200, 116 }, new[] { 200, 305 }, new[] { 416, 305 }, new[] { 416, 184 }, new[] { 532, 184 } },   // 1b (GDD-D183): the dock road leg dropped
            ConvoyBranchB = new[] { new[] { 200, 116 }, new[] { 130, 116 }, new[] { 130, 305 }, new[] { 200, 305 } },
            ForkAt = 3, RejoinAt = 4,
            StopKinds = new[] { StopKind.Depot, StopKind.Capture, StopKind.CraneGate, StopKind.RailCrossing, StopKind.Checkpoint, StopKind.PlateStore, StopKind.Refuel, StopKind.SlagSpill, StopKind.QuayGate, StopKind.Dock },
            StopNames = new[] { "depot", "weigh-gate", "furnace gate", "rail crossing", "checkpoint 2", "plate store", "refuel", "slag spill", "quay gate", "dock" },
            TruckAt = new[] { new[] { 76, 66 }, new[] { 136, 66 }, new[] { 206, 66 }, new[] { 330, 66 }, new[] { 224, 116 }, new[] { 260, 305 }, new[] { 356, 305 }, new[] { 416, 262 }, new[] { 480, 184 }, new[] { 532, 184 } },
            ControlAt = new[]
            {
                new int[0][], new[] { new[] { 170, 66, 12 } }, new[] { new[] { 236, 60, 0 } }, new[] { new[] { 368, 48, 8 } },   // 1b: the furnace console at 30 m (was 242, 60)
                new[] { new[] { 200, 150, 8 } }, new[] { new[] { 226, 298, 0 } }, new[] { new[] { 380, 340, 0 } },   // 1b: checkpoint 2, one ring at the old lane A spot; M4: the skipped plate store's console on the street (232, 285 is walled off)
                new[] { new[] { 407, 226, 0 } }, new[] { new[] { 447, 178, 0 } }, new int[0][],   // 1b: the skipped quay gate's console off the walled dock (was 516, 176); M4: the skipped slag spill's console on the spine (the margin pocket is H6's), the quay gate's off the apron's south wall
            },
            StopPlaza = new[]
            {
                // slice M4: each plaza follows the walls (the stop bay and the street beside it, F4)
                new Rect2(64, 46, 112, 86), new Rect2(128, 42, 168, 78), new Rect2(190, 42, 236, 78), new Rect2(326, 42, 362, 78), new Rect2(212, 104, 252, 140),
                new Rect2(228, 293, 292, 317), new Rect2(324, 293, 388, 317), new Rect2(404, 242, 428, 286), new Rect2(448, 172, 492, 196), new Rect2(508, 168, 556, 204),
            },
            ConvoyLenLo = 1150, ConvoyLenHi = 1250, BranchBExtraLo = 120, BranchBExtraHi = 200, FilletR = 24, Fillets = 6,
            StopMinGap = 40, ControlLo = 30, ControlHi = 45, ControlWalkPct = 160,
            TruckLaneW = 8, ConvoyLaneW = 16, LaneClearH = 6, LaneMargin = 4,
            PlazaGap = 8, PlazaKeyGap = 16, StopPosts = 2,
            ScaleHouse = new Rect2(168, 48, 184, 58), ScaleH = 8,   // slice M4: the weigh-gate choke's south post (4 m into the street)
            CraneHook = new[] { 230, 66 }, CraneDrop = new Rect2(224, 62, 236, 70),
            TrainAt = new[] { 350, 66 }, TrainLen = 64, ShuntClear = 64,
            // the plate store's gantry: slice M4 moved it off the north street over the plate pocket (a flank perch, X8)
            GantryLegs = new[] { new[] { 250, 321 }, new[] { 284, 321 }, new[] { 250, 357 }, new[] { 284, 357 } }, GantryLeg = 2, GantryDeckT = 2,
            Cache = new Rect2(377, 337, 383, 343), PodPad = new Rect2(368, 331, 376, 339), PodPadB = new Rect2(134, 206, 142, 214),   // beside B's truck lane (x 126-134) on the west road
            ValveAt = new[] { new[] { 434, 214 }, new[] { 434, 230 }, new[] { 434, 246 } }, SpillCrust = new Rect2(412, 218, 420, 242),   // slice M4: the valves inside the margin pocket
            // the architect's barricade (2026-11-16): on the avenue at x 388, past the spine corner's fillet (x 392) and 30 m clear of the
            // spur band (x 358); 143 m of route after the rail crossing's truck spot (the build plan's 150 put it at x 381, 23 m from the band)
            BarricadeStop = 3, BarricadeAt = 211, BarricadeClear = 30,   // slice M4b: the barricade in the 10 m pinch at x 320 (was x 388, 143 m)
            ConvoyLevelParts = ConvoyLevelPartsDefault, QuayBerth = new Rect2(528, 80, 576, 128), DockQuayMouth = new Rect2(556, 172, 600, 196),
            BayLen = 24, BayRoofT = 2, BayWallH = 8, BayWallOff = 10, BayPost = 2,
            DockWallH = 6, DockWallT = 2, DockGateW = 16, DeckTop = 14, DeckHalfX = 8, DeckHalfZ = 11,
            DockGateSpawn = new[] { new[] { 478, 184 }, new[] { 578, 184 } }, DockSpawnLo = 20, DockSpawnHi = 60,
            CoverEvery = 70, CoverLo = 60, CoverHi = 80, CoverLen = 12, CoverH = 4, CoverIn = 8, CoverT = 1,
            ConvoyPlazaCover = new[] { new Rect2(184, 74, 192, 75), new Rect2(184, 57, 192, 58), new Rect2(236, 107, 248, 108), new Rect2(240, 124, 252, 125) },
            LiftPocketAt = new[] { new[] { 244, 345 }, new[] { 300, 348 } }, LiftRoofFrom = new[] { 306, 284 },
            PocketLo = 40, PocketHi = 70, PocketSpreadDeg = 60, RoofMinY = 20, RoofScan = 24,
            AmbushOffLo = 20, AmbushOffHi = 60, AmbushShift = 24, AmbushOffStep = 2, AmbushShiftStep = 4, AmbushCoverR = 6, AmbushCoverH = 4,
            RoofLevelHalf = 1, RoofEdgeIn = 2,
            BPerchAt = new[] { new[] { 102, 180 }, new[] { 102, 260 } }, BPerchYLo = 20, BPerchYHi = 28,
            RoofEdgeR = 30,
            ShedArea = new Rect2(150, 140, 180, 285), ShedDLo = 48, ShedDHi = 72, ShedHLo = 24, ShedHHi = 28,

            StrikeSites = 3, StrikeSitesHigh = 4, StrikeHighAlert = 4,
            SiteSize = 60, SiteGap = 80, SiteMinSpacing = 120, SiteKeyGap = 40, SiteJitter = new[] { 4, 0, 0 }, MissionTries = 8,
            SiteAnchors = new[] { new Rect2(170, 38, 230, 98), new Rect2(80, 342, 140, 402), new Rect2(240, 366, 300, 426) },
            SharedGateSite = 0, SharedGate = 2,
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

            CanyonArea = new Rect2(220, 140, 396, 285),   // east of the canyon street (x 212 + HallMargin); the flank shed takes its west flank
            HallWLo = 40, HallWHi = 43, HallDLo = 48, HallDHi = 56, HallHLo = 24, HallHHi = 32, CanyonLo = 24, CanyonHi = 25, HallMargin = 8,
            CanyonHalls = 5, EastHallsLo = 1, EastHallsHi = 2, HallBandY = 3,
            // east halls north of the quay apron street, clear of the quay gate's plaza and 10 m off the perch gantries (section 12 has the
            // second at z 208-256; 256 would stand under the perch at (545,262))
            EastHalls = new[] { new Rect2(444, 206, 490, 250), new Rect2(520, 204, 576, 248) }, HallExtraPct = 50,
            ToothH = 3, ToothD = 4, ToothPitch = 8, TowerWaistPct = 60, TowerWaistIn = 2,
            StackX = new[] { 4, 40, 76 }, StackZ = new[] { 3, 96, 128 }, FillerZ = new[] { 160, 196, 232, 268 },
            StackW = 16, StackD = 12, StackHLo = 6, StackHHi = 12,
            CraneAt = new[] { 100, 112 }, CraneW = 3, CraneH = 30, CraneJib = 28,
            FreightCar = new Rect2(430, 158, 494, 162), FreightH = 5, FreightPct = 50,
            BollardStep = 12, BollardSouthOff = 9, BollardNorthOff = 8, KeepM = 2, RubbleH = 4,

            WalkClear = RaidGen.Clear, WalkFoot = 3, MaxDrop = 6, RoofClimb = 4, RoofGap = 6,

            // H3 runs to the map edge (z 0, section 13 says 4): a 4 m strip behind its blocks was a walker-proof pocket (K14; for the city-planner)
            // section 13 Housing: H1 west front, H2 west back (three 48 m lots, 4 m gaps walled), H3 run south-east, H4 rail side, H5 east lane
            Structure = true,
            HousingAt = new[] { new Rect2(64, 196, 108, 244), new Rect2(8, 156, 56, 308), new Rect2(368, 0, 488, 36), new Rect2(120, 0, 336, 16), new Rect2(348, 420, 368, 464) },
            HousingTenement = new[] { true, true, true, false, false },
            HousingLotLo = new[] { 16, 48, 24, 16, 16 }, HousingLotHi = new[] { 48, 48, 48, 32, 44 }, HousingGap = new[] { 8, 0, 8, 8, 8 },   // H2's lots share a party wall: a 4 m walled alley was a walker-proof pocket (exploit audit EX-2)
            HousingBack = new[] { 0, 0, 2, 2, 0 },
            Lattice = 4, HousingFloor = 3,
            TenBase = 4, TenFloorLo = 4, TenFloorHi = 6, TenTop = 3, TenCap = 25,   // 19, 22 or 25 m (city-planner, slice 4a review)
            ShopBase = 4, ShopFloorLo = 1, ShopFloorHi = 3, ShopTop = 3, ShopCap = 16,
            H6Below = 4, H6MinH = 18, H6WMin = 12, HousingMinFloors = 1, HousingMarkM = 10, SkylineR = 96, HousingLotMin = 12, YardBackM = 6,
            FillerH = 3, FillerT = 1, FillerRun = 36, FillerOpen = 12, GateW = 8, GateH = 5, FillerMarkM = 4,   // GateH, TankH 5: full cover both ways (a 4 m top stopped drone orbs, not the mech's muzzle; EX-3)
            FlueW = 2, FlueH = 8, FluesHi = 2, TankW = 4, TankH = 5, ShackH = 3, PlantH = 2, CoverEdgeIn = 4, CoverMarkM = 8, CoverTries = 8, CoverRoofCap = 28, CoverPerchM = 24,
            SightLaneR = 102, SightLaneStep = 8, SightDiscOut = 40,   // SightLaneR: the sniper's longest pick (HlRoster.SniperRangeHi)
            BridgeW = 4, BridgeT = 4, BridgeSpanMax = 25, BridgeUnder = 14, BridgeEdgeIn = 4, BridgeJointMax = 3, BridgeMarkM = 8, BridgeChunk = 8, BridgeLipJoint = 2,
            Ground = true,
            DockPerHall = 1, DockW = 8, DockD = 4, DockH = 1, DockApron = 3, DockSide = 1, DockHead = 8, DockMin = 4, DockBlock = 12, GroundBay = 4, GroundCorner = 2,
            TrenchOff = 4, TrenchMin = 12, TrenchKeep = 2, TrenchGapDock = 2, GrateLo = 2, GrateHi = 6, OpenLo = 4, OpenHi = 8, GrateMaxPct = 70, MarkClearM = 4,
            // slice E (plan s2): R1 x 102-342 (6 m off H5, not the plan's 4: housing keeps 6), C1 between the Stop 5 and 6 plazas, the ore line
            // in the smelter yard, K2 north of the scrap yard's east stacks, K3 and K4 on the quay, the tank farm east of the second east hall
            Industry = true,
            IndSolidMax = 14, IndOverMin = 12,
            IndMarkM = 8, IndPerchM = 24, IndLaneM = 4, IndHousingM = 6, IndFillerM = 2, IndGroundM = 2, IndBridgeM = 4,
            R1X0 = 102, R1X1 = 342, R1Z = 477, R1Module = 8, R1BellowsEvery = 8,
            C1Corridor = new[] { 298, 314, 2 }, C1SouthZ1 = new[] { 289, 281 }, C1NorthZ0 = 321, C1Truss = 8, C1GateLo = 16, C1GateHi = 32,
            OreHopper = new Rect2(48, 432, 54, 438), OreT1 = new Rect2(56, 430, 66, 440), OreT2 = new Rect2(106, 430, 116, 440),
            OreGalleryY = 16, OreTrestle1X = 85, OreTrestle2Z = 412, OreGalleryW = 4,
            K2At = new[] { new[] { 104, 116 }, new[] { 104, 120 }, new[] { 104, 136 }, new[] { 104, 140 } }, K2Plinth = 10, K2Jib = 45, K2StackM = 8, K2PadM = 16, K2RailM = 10,
            K3Plinth = new Rect2(588, 29, 598, 39),   // the plan's z 40-50 met the run's south bollard row (z 41): 2 m south of it
            K4At = new[] { 591, 150 },
            TankFarm = new Rect2(584, 206, 600, 242),   // the ring; its third transformer and racks stand north of it, to z 246
            // slice G (plan s2, re-sited by the Step 0 scan): W1 north of the plate store across the pipe and a rack on its west strip; W2 up
            // to 3 of the quay corner (its last row flush with the map edge), the gap between the east halls and the second hall's lot (the
            // dock road's east verge cut off the road's edge from the mech's walk, K14); the test yard
            // (W4) on the quay corner and the siding (W5) on the strip between the avenue and the spur (the plan's sites lay on the spur's
            // rail band); the gantry (W6) legs south of the dock, its runway over the dock at 30 m to the second hall's wall
            Works = true,
            WorksIndM = 4, WorksConvoyM = 8, WorksGateM = 16, WorksDeckM = 4,
            WorksStreetBand = 12, WorksStreetChunk = 12, WorksUpperChunk = 8,
            WorksYardA = new[] { new Rect2(252, 332, 292, 366), new Rect2(216, 276, 224, 290) },
            WorksYardB = new[] { new Rect2(576, 252, 600, 288), new Rect2(498, 212, 512, 236), new Rect2(516, 212, 576, 238) },
            WorksYardBMax = 3, WorksYardChunkMax = 24, WorksRowD = 8, WorksAisle = 8, WorksGap = 2,
            AlcoveW = 24, AlcoveD = 20, AlcoveH = 20, AlcoveFrameIn = 8, AlcoveRoofMin = 3, AlcoveSpineTop = 18,
            TestYard = new Rect2(576, 92, 600, 138), StandAt = new[] { 578, 104 }, TestGate = new[] { 104, 124 }, StandBraceTop = 40,
            BlastWallAt = new[] { new[] { 578, 96, 0 }, new[] { 586, 96, 0 } },
            WreckAt = new[] { new[] { 577, 129 }, new[] { 584, 129 }, new[] { 591, 129 } }, WreckLo = 3, WreckHi = 3,   // one row, 2 m apart: a second row left 3 m mech-only gaps (K14)
            SidingX0 = 443, SidingZ = 142, SidingGap = 1, TurnoutAt = new[] { 427, 152 },
            RunwayX = new[] { 516, 536 }, RunwaySouthZ = 141, RunwayY = 30, RunwayLoadY = 16,   // the legs 4 m off the dock road's west edge (x 540): the mech's walk keeps its kerb cells (K14)
            HallRow = new[] { 436, 258, 1 }, TestYardRow = new[] { 597, 92, 1 },
        };

        // Strike sites at an alert (D129: 3, or StrikeSitesHigh at alert StrikeHighAlert and up).
        public int StrikeSitesAt(int alert) => alert >= StrikeHighAlert ? StrikeSitesHigh : StrikeSites;
    }
}
