using System;
using System.Collections.Generic;

namespace Hardlight.Gen
{
    // Append only: the values are hashed and pinned. Gate .. RoofEdge are the Foundry's (FoundryMarkKind, same names and order; the
    // hookup maps by name): the Foundry puts its layout marks and the mission marks on RaidLevel.Marks after the standard ones.
    public enum MarkKind { Insert, Uplink, Patrol, Turret, Camera, Vault, Extract, Pillar, Glass,
        Gate, Site, Support, Perch, Vat, Chimney, Vent, Depot, Dock, Pickup, Pit, Barricade, Valve, Crane, Train, Pocket, Ambush, PodPad, SniperSpot, RoofEdge,
        Relay,    // Relay: GDD-D167, an Uplink relay (RelaySites)
        Liberation,   // GDD-D208: the Liberation zone (an authored map's `liberation` landmark): X, Y, Z its centre on the floor; Holds { radius, insertion x, insertion z }
        LibCamera,    // GDD-D214: a State security camera by the Liberation zone (an authored map's `lib-camera` landmark): X, Y, Z its cell as a vault Camera's (VaultSites.CameraPoint)
        Tutorial,     // GDD-D213: a First Light training spot (an authored map's `tut-*` landmark): X, Y, Z its floor cell; Holds { role } (TutorialMarks: 0 move, 1 drones, 2 walker, 3 box)
        Droid }       // GDD-D278: a field repair droid's spot (an authored map's ext.droids row, MapDroids): X, Y, Z its floor cell; Holds { kind (0 repair, 1 overclock), broken (0, 1) }

    // A point of interest in whole metres (y up from the street top). Holds: the deck spans a pillar carries.
    public struct Mark
    {
        public MarkKind Kind; public int X, Y, Z; public int[] Holds;
        public Mark(MarkKind k, int x, int y, int z, int[] holds = null) { Kind = k; X = x; Y = y; Z = z; Holds = holds; }
    }

    // A deck span between two pillar pairs (or a pair and the deck's end). X and W are its across range, Z0 to Z1 its along range (z for a
    // deck along z, x for one along x), Y the deck top, Deck the RaidLevel.Decks index it belongs to.
    public struct Span { public int X, Z0, Z1, Y, W, Deck; }

    // An elevated deck on capped pillar pairs (District carves it into pillars, cap beams and spans): the transit deck, the metroliner station,
    // the hospital's queue canopy and the vault colonnade (city-planning section 11). Across A0..A0+W; spans cover L0..L1 along; a pair at p
    // has its pillars at along [p, p+2) and across [A0+2, A0+4) and [A0+W-4, A0+W-2), its cap beam at along [p-1, p+3) one metre under the
    // slab; the slab is Top-2..Top, the pillars stand from Floor.
    public sealed class Deck
    {
        public bool AlongX; public int A0, W, L0, L1, Top, Floor, Span0, SpanN;
        public readonly List<int> Pairs = new List<int>();
    }

    // Breakables of the uplink area's edge band (city-planning section 11): each is one chunk (District), under the boss's plow.
    public enum PropKind : byte { Mast, Monument, Board, Kiosk, Barricade, Van, Ambulance, Patrol, Planter }
    public struct Prop { public PropKind Kind; public int X, Y, Z, W, H, D; public bool Commerce; }   // Commerce: a megacorp ad board (the hospital's health board), not a State poster board

    // A spawn pocket (city-planning section 11): wave 5's rest and the charge trickle land only here. Centre in metres, radius R, and the
    // landing cells the generator counted up to RaidGen.MinPocketCells (standable, 9 m clear, a clear line at 4 m to the zone's rim).
    public struct Pocket { public int X, Y, Z, R, Cells; }

    public sealed class RaidLevel
    {
        public int Seed, VoxPerM;
        public ProfileId Profile = ProfileId.Undercity;   // which district this is (the Undercity unless FoundryGen drew it)
        public string MapName;                            // GDD-D256: the authored map file it was built from (Resources/Maps/<MapName>.json: "undercity", "foundry", "foundry2", "firstlight"; null when generated). Set by Sim/District; not hashed; the views and the hazard loader load their map by it
        public MissionLayout Mission;                     // the raids' spots: null for the Undercity, set by FoundryGen
        public UndercityLayout Under;                     // the Undercity's lots, walled block and terrace mound (UndercityGen, Undercity pass B; null elsewhere). Not hashed; read by the views and by pickSpawn's first wave (seed-derived rects): a rule that reads it must hash what it reads
        public FoundryLevel Foundry;                      // the Foundry Belt's layout (FoundryGen; null elsewhere). Not hashed; read by the views and the hazard rules: a rule that reads it must hash what it reads (hardlight-tdd.md, Foundry kit slice 2)
        public InteriorSet Interiors = InteriorSet.Empty;   // Foundry interiors (TDD-D55, ext.interiors of an authored map): the roofed halls' record. Never null, not hashed; read by the views and by a rule that hashes what it reads
        public VoxelGrid Grid;
        public readonly List<Mark> Marks = new List<Mark>();
        public readonly List<Span> Spans = new List<Span>();
        public int[][] Route;                          // waypoints in metres, insertion to extraction
        public int[] StairTop, StairFoot;
        public int StairSt;                            // z of the street the grand stair is cut into
        public int AvA, DeckX, DeckW, AvB, PodX;       // band edges along x
        public int SlumMid;                            // Undercity pass C: band 1 is x < SlumMid, band 2 SlumMid..AvB (0 off the Undercity: band 2 starts at AvA)
        public int WestRampZ = -1;                     // Undercity pass C (city-planning s14): the west on-ramp's foot z in the west lane (x AvA..DeckX), -1 none
        public int[] Streets;                          // z where each east-west street starts (St wide), west to east it runs the whole length
        public int PlazaSt, InsertSt, RampX, RampZ;    // the plaza street, the insertion street, the on-ramp foot
        public int[] Extract;                          // the extraction point (GDD-D101): the centre of its zone in metres (x, floor y, z), the Route's end
        public int ExtractR = RaidGen.ExtractR;        // the zone's radius in metres (RaidGen.ExtractR, or a smaller pad when the generator had to shrink it: ExtractRFallbacks)
        // The uplink area (GDD-D121, city-planning section 11)
        public readonly List<Deck> Decks = new List<Deck>();     // 0 the transit deck, 1 the station, 2 the queue canopy, 3 the colonnade
        public readonly List<Prop> Props = new List<Prop>();     // the edge band's 31 breakables
        public readonly List<Pocket> Pockets = new List<Pocket>();
        public readonly List<int[]> Gaps = new List<int[]>();    // radial gaps through the edge band: directions from the terminal, length about 4096
        public int Side;                                          // +1: the hospital stands on the terminal's +z side (the insertion is on the low-z street), -1 the other way
        public int[] Hospital, Forecourt, Vault, Station;         // x, z, w, d (+ the ward tower's top; the vault's height; the station's deck top)

        /// <summary>The pocket a point (metres) lies in, or -1 (for the landing pickers: wave 5's rest and the charge trickle land only in pockets).</summary>
        public int PocketAt(float x, float z)
        {
            for (int i = 0; i < Pockets.Count; i++)
            {
                var p = Pockets[i]; float dx = x - p.X, dz = z - p.Z;
                if (dx * dx + dz * dz <= p.R * p.R) return i;
            }
            return -1;
        }
    }

    // Ink Raid generator: one Hardlight Raid district from a seed. The raid climbs the district from west to east:
    //   Undercity (market shacks) -> Avenue under the transit deck -> Civic strip -> Government podium
    //   insertion on the west edge   uplink, on-ramp up to the deck   skybridge      plaza, vault, extraction pad
    //
    // Integer maths only and SplitMix64 draws. This copy no longer matches the web twin, level-concepts/ink-raid/raidgen.js
    // (kr0, 2026-11-03: "make the hardlight level less dense and physically bigger. we need more room for the mech, enemy,
    // runners to run"): the footprint is about 1.8x on each side, the avenue and the side streets take a 6.5 m mech, walkers,
    // Bulwarks and the 16 m boss side by side, and there are fewer, bigger buildings. The twin stays as the Raid Lab built it.
    public static class RaidGen
    {
        public const int L = 768, D = 512, H = 96;   // metres (Undercity pass C, GDD-D196 Proposed, kr0 2026-11-23 "much much bigger": 768 x 512; GDD-D121, kr0 2026-11-16: 480 for the uplink area; 400 from 2026-11-03, 192 x 192 before)
        public const int DeckY = 16, PodY = 20;      // top of the transit deck and of the podium
        public const int St = 20;                    // side street width (was 12): three mech widths, 16 m clear under an awning
        public const int DeckW = 34;                 // the transit deck (was 18): 26 m clear between its pillar rows (4 mech widths)
        public const int RampW = 14;                 // the on-ramp (was 8)
        // Raid Lab's walk rules (kr0, 2026-11-01, for a 10 m mech): 11 m of headroom and a 5 m square footprint. The 6.5 m mech is 3 x 3 and 7 cells now;
        // the numbers stay because the nav (HlTune.NavClear, NavFoot) is sized for the 5 x 5, 7 to 8 cell walker and Bulwark (NavRules), and Clear is also a
        // generation input (glass at PodY + Clear), so changing it moves every district hash.
        public const int Clear = 11, Foot = 2, MaxDrop = 6;
        public const int ExtractR = 70;              // the extraction zone's full radius (GDD-D282, kr0 2026-12-07 "even bigger"; 55 from 2026-11-16, 45, 30, 16 and 12 before). Equals HlTune.ZoneRadius (a test)
        public static readonly int[] ExtractRFallbacks = { 70, 62, 55 };   // EX-7: the first radius (+ 8 m) that fits the podium; never under 55, and none fires on the Undercity (T 157 m east of PodX, 250 m from a z edge)
        public const int TerminalPadR = 5;           // GDD-D103: the zone grows out of the uplink terminal, so no ring is painted; a 5 m ring marks the terminal's pad
        // The uplink area (GDD-D121; design/city-planning.md section 11), in metres from the terminal T.
        public const int PodiumStrip = 62;           // Undercity look S6: no podium tower on an authored map within 64 m of the west wall (a bare slab strip 62 m deep from x PodX + 2), for the State fortress
        public const int TerminalFromEast = 96;      // T stands at x = L - 96, z = D / 2 plus or minus 8
        public const int ClearR = 63;                // the clear disc: bare podium floor, nothing above it (63 m: the 55 m zone + 8). GDD-D282 grew the zone to 70 m and kept this disc and the band: the zone's rim now takes in the band's first breakables, cover inside the hold
        public const int BandR = 90;                 // the edge band, ClearR to BandR: breakables, the station's west edge, two canopies; buildings stand past it
        public const int GapW = 16;                  // the radial gaps through the band (6 or more, 12 m or more apart)
        public const int PropGap = 9;                // clear metres between two breakables: the boss's gap (section 10); section 11's 12 m does not fit 31 props in the band
        public const int StationTop = PodY + 20;     // the metroliner deck: 18 m clear under its slab, so the 16 m boss walks under it
        public const int CanopyTop = PodY + 15;      // the queue canopy and the colonnade: 12 m clear under their cap beams
        public const int PocketR = 10;               // a spawn pocket's radius
        public const int MinPocketCells = 12;        // ... and its landing cells (counted up to this many)

        /// <param name="radii">The pad radii to try, largest first (default ExtractRFallbacks); the first whose square fits the podium and clears the plaza's cover is taken.</param>
        public static RaidLevel Generate(int seed, int v = 1, int[] radii = null) => Generate(seed, v, radii, null);

        /// <param name="under">The Undercity's tunables (null: UndercityGen.Default). A test passes its own (M12: they move nothing east of the avenue).</param>
        public static RaidLevel Generate(int seed, int v, int[] radii, UndercityGen.Tune under) => Generate(seed, v, radii, under, null, null);

        /// <param name="map">An authored map (Undercity pass C, Maps.AuthoredMap.Build): its streets, bands, lots, prims and west ramp replace the draws;
        /// the podium and the uplink area are still drawn, from this seed (the map's fixed one).</param>
        public static RaidLevel Generate(int seed, int v, int[] radii, UndercityGen.Tune under, Maps.MapSpec map, Maps.IKitShapes kits)
        {
            if (v < 1) throw new ArgumentException("voxels per metre must be 1 or more");
            if (map != null && (map.L != L || map.D != D || map.H != H)) throw new FormatException($"map {map.Map} is {map.L} x {map.D} x {map.H}; RaidGen builds {L} x {D} x {H}");
            var b = new B(seed, v) { Radii = radii ?? ExtractRFallbacks, Under = under, Map = map, Kits = kits ?? UcKitShapes.Provider };
            b.Build();
            b.G.MarkAllDirty();
            VaultSites.Place(b.Lv);   // GDD-D166: the street vaults and every vault's cameras, on their own stream (no voxel, no layout draw)
            if (map != null && map.Relays.Count > 0)   // Undercity pass C: the map's own relays
            {
                var spots = new List<int[]>();
                foreach (var r in map.Relays) spots.Add(new[] { r.X, r.Y, r.Z });   // GDD-D197: the map's N relays, every one needed
                RelaySites.PlaceAuthored(b.Lv, spots);
            }
            // GDD-D197: a map with no authored relay list (and a generated level) has no relay, and the Uplink terminal is open
            UndercityGen.MarkVaultFaces(b.Lv);   // Undercity pass B: the lots a street vault's door is set in (the views leave them bare)
            return b.Lv;
        }

        sealed class B
        {
            public readonly VoxelGrid G; public readonly RaidLevel Lv = new RaidLevel(); public int[] Radii; public UndercityGen.Tune Under; public Maps.MapSpec Map; public Maps.IKitShapes Kits;
            readonly int v; Rng R;   // never readonly: Rng is a mutable struct
            readonly List<int[]> reserved = new List<int[]>();

            public B(int seed, int v)
            {
                this.v = v;
                R = new Rng(unchecked(seed * 31 + 7));
                G = new VoxelGrid(L * v, H * v + 1, D * v, v);
                Lv.Seed = seed; Lv.VoxPerM = v; Lv.Grid = G;
            }

            int Range(int lo, int hiEx) => R.Range(lo, hiEx);
            bool Pct(int p) => R.Range(0, 100) < p;
            byte Pick(params byte[] a) => a[R.Range(0, a.Length)];

            // A box in whole metres: x along, y up from the street top, z across.
            void Box(int x, int y, int z, int w, int h, int d, byte c) =>
                G.FillBox(x * v, 1 + y * v, z * v, (x + w) * v, 1 + (y + h) * v, (z + d) * v, c);
            int MapZ(string kind)
            {
                foreach (var m in Map.Landmarks) if (m.Kind == kind) return m.Z;
                throw new FormatException("map: no '" + kind + "' landmark");
            }
            void Paint(int x, int z, int w, int d, byte c) => G.FillBox(x * v, 0, z * v, (x + w) * v, 1, (z + d) * v, c);
            void AddMark(MarkKind k, int x, int y, int z, int[] holds = null) => Lv.Marks.Add(new Mark(k, x, y, z, holds));

            bool Overlaps(int[] r, int x, int z, int w, int d) => x < r[0] + r[2] && r[0] < x + w && z < r[1] + r[3] && r[1] < z + d;
            bool Free(int x, int z, int w, int d) { foreach (var r in reserved) if (Overlaps(r, x, z, w, d)) return false; return true; }
            // The first reserved rect a lot runs into (lowest x), so a lot can shrink to fit before it or jump past it.
            int[] Blocker(int x, int z, int w, int d)
            {
                int[] b = null;
                foreach (var r in reserved) if (Overlaps(r, x, z, w, d) && (b == null || r[0] < b[0])) b = r;
                return b;
            }

            // A crown of leaves or a dome: cells whose centre is within r metres of (cx, cy, cz), in doubled integer units.
            void Ball(int cx, int cy, int cz, int r, byte c, bool upperOnly = false)
            {
                for (int y = (upperOnly ? cy : cy - r) * v; y < (cy + r) * v; y++)
                    for (int z = (cz - r) * v; z < (cz + r) * v; z++)
                        for (int x = (cx - r) * v; x < (cx + r) * v; x++)
                        {
                            int dx = 2 * x + 1 - 2 * cx * v, dy = 2 * y + 1 - 2 * cy * v, dz = 2 * z + 1 - 2 * cz * v;
                            if (dx * dx + dy * dy + dz * dz <= 4 * r * r * v * v) G.Set(x, 1 + y, z, c);
                        }
            }

            void Windows(int x, int y0, int z, int w, int d, int h, byte c, int lit)
            {
                for (int y = y0 + 2; y < y0 + h - 2; y += 4)
                    for (int u = x + 1; u < x + w - 1; u += 3)
                    {
                        if (Pct(lit)) Box(u, y, z, 1, 2, 1, c);
                        if (Pct(lit)) Box(u, y, z + d - 1, 1, 2, 1, c);
                    }
            }

            public void Build()
            {
                G.FillBox(0, 0, 0, G.W, 1, G.D, Ink.Street);

                // Rows of blocks along x, split by 20 m east-west streets; every band shares them, so streets run through.
                // Five or six rows that fill D exactly (the old loop could leave a last row 100 m deep).
                var rows = new List<int[]>(); var streets = new List<int>();
                int plazaSt, insertSt, stairSt, avA, podX;
                if (Map != null)
                {
                    // the authored map: the east-west streets (kind street, the full length), the spine and the stair (landmarks), the bands
                    foreach (var r in Map.Streets) if (r.Kind == "street" && r.X == 0 && r.W == L) { if (r.D != St) throw new FormatException($"east-west street at z {r.Z} is {r.D} m (RaidGen.St {St})"); streets.Add(r.Z); }
                    streets.Sort();
                    for (int i = 0, z = 0; i <= streets.Count; i++) { int z1 = i < streets.Count ? streets[i] : D; rows.Add(new[] { z, z1 }); if (i < streets.Count) z = streets[i] + St; }
                    plazaSt = MapZ("spine"); stairSt = MapZ("stair");
                    insertSt = streets.Find(s => Map.Insert.Z >= s && Map.Insert.Z < s + St);
                    if (!streets.Contains(plazaSt) || !streets.Contains(stairSt) || !streets.Contains(insertSt) || plazaSt == insertSt || stairSt == plazaSt || stairSt == insertSt)
                        throw new FormatException("map: the spine, the stair and the insertion need three different east-west streets");
                    avA = Map.Bands[1]; podX = Map.Bands[3];
                    if (Map.Bands[2] != avA + 14 + DeckW + RampW + 20) throw new FormatException($"map bands: band 4 starts at {Map.Bands[2]}, RaidGen's avenue puts AvB at {avA + 14 + DeckW + RampW + 20}");
                }
                else
                {
                int nr = 5 + Range(0, 1), each = (D - (nr - 1) * St) / nr;
                for (int z = 0, i = 0; i < nr; i++)
                {
                    int depth = i == nr - 1 ? D - z : each + Range(-2, 3);
                    rows.Add(new[] { z, z + depth });
                    if (i < nr - 1) { z += depth; streets.Add(z); z += St; }
                }
                int n = streets.Count;
                plazaSt = streets[Range(1, n - 1)];                       // the skybridge lands here
                insertSt = Pct(50) ? streets[0] : streets[n - 1];
                stairSt = streets.Find(s => s != plazaSt && s != insertSt); // the loud way up (n >= 3, so one exists)
                avA = 296 + Range(0, 17);
                podX = L - 256 + Range(0, 9);                              // pass C: the podium keeps s11's offsets from T; the megablock strip avB..podX is about 120 m
                }

                // Bands along x: undercity | west lane | deck pillars | ramp | east lane | civic strip | podium.
                int deckX = avA + 14, deckW = DeckW, rampX = deckX + deckW;   // the ramp runs flush to the deck edge
                int avB = rampX + RampW + 20;   // the east lane beside the ramp
                int pc = plazaSt + St / 2;                                     // plaza centre line
                int dmid = deckX + deckW / 2;                                  // the centre lane under the deck
                Lv.AvA = avA; Lv.SlumMid = Map != null ? Map.Bands[0] : UndercityGen.SlumMidOf(avA); Lv.DeckX = deckX; Lv.DeckW = deckW; Lv.AvB = avB; Lv.PodX = podX; Lv.StairSt = stairSt;
                Lv.Streets = streets.ToArray(); Lv.PlazaSt = plazaSt; Lv.InsertSt = insertSt; Lv.RampX = rampX;

                // ---- Undercity (pass B, 2026-11-23): coherent tenements, the walled block and the terrace mound on the Undercity's own stream
                // (UndercityGen, seed ^ UndercityGen.Stream). Nothing in it draws from this stream, so x >= AvA never moves for an Undercity change.
                // The rows, the streets, the insertion street, AvA and the 4 m avenue kerb are this stream's, drawn above as before.
                Lv.Under = Map != null ? UndercityGen.FromMap(G, v, Map, Kits, Lv.Streets, rows, insertSt, avA, Lv.SlumMid)
                    : UndercityGen.Build(G, v, Lv.Seed, rows, Lv.Streets, insertSt, avA, plazaSt, Under);

                // ---- The avenue and the transit deck on paired pillars every 16 m; each pair holds the spans either side.
                for (int z = 0; z < D; z += 8) Paint(dmid, z, 1, 4, Ink.Lane);
                Box(deckX, DeckY - 2, 0, deckW, 2, D, Ink.Deck);
                Box(deckX + 4, DeckY - 1, 0, 1, 1, D, Ink.Rail);
                Box(deckX + deckW - 5, DeckY - 1, 0, 1, 1, D, Ink.Rail);
                var pillarZ = new List<int>();
                for (int z = 8; z < D - 2; z += 16)
                {
                    Box(deckX + 2, 0, z, 2, DeckY - 3, 2, Ink.Pillar);
                    Box(deckX + deckW - 4, 0, z, 2, DeckY - 3, 2, Ink.Pillar);
                    Box(deckX, DeckY - 3, z - 1, deckW, 1, 4, Ink.Pillar);
                    pillarZ.Add(z);
                }
                for (int i = 0; i <= pillarZ.Count; i++)
                    Lv.Spans.Add(new Span { X = deckX, Z0 = i == 0 ? 0 : pillarZ[i - 1] + 1, Z1 = i == pillarZ.Count ? D : pillarZ[i] + 1, Y = DeckY, W = deckW });
                for (int i = 0; i < pillarZ.Count; i++)
                {
                    AddMark(MarkKind.Pillar, deckX + 3, 0, pillarZ[i] + 1, new[] { i, i + 1 });
                    AddMark(MarkKind.Pillar, deckX + deckW - 3, 0, pillarZ[i] + 1, new[] { i, i + 1 });
                }
                var transit = new Deck { AlongX = false, A0 = deckX, W = deckW, L0 = 0, L1 = D, Top = DeckY, Floor = 0, Span0 = 0, SpanN = pillarZ.Count + 1 };
                transit.Pairs.AddRange(pillarZ); Lv.Decks.Add(transit);
                int tramZ = Range(0, D - 60);
                for (int k = 0; k < 2; k++)                                    // a parked tram, two cars
                {
                    Box(deckX + 3, DeckY, tramZ + k * 28, 5, 5, 26, Ink.Tram);
                    Box(deckX + 3, DeckY + 3, tramZ + k * 28 + 1, 5, 1, 24, Ink.WinCyan);
                }

                // On-ramp beside the deck's east edge, 1 m up for every 2 m along, clear of the skybridge (the bridge slab would
                // leave too little headroom over the steps). 14 m wide and a 12 m landing, so two mechs pass.
                int rampLen = 2 * DeckY + 12;
                int rz = Range(St + 4, D - rampLen - 4);
                if (rz < plazaSt + St + 2 && plazaSt - 2 < rz + rampLen) rz = plazaSt + St + 2 + rampLen <= D - 4 ? plazaSt + St + 2 : plazaSt - 2 - rampLen;
                for (int i = 0; i < DeckY; i++) Box(rampX, 0, rz + 2 * i, RampW, i + 1, 2, Ink.Pave);
                Box(rampX, 0, rz + 2 * DeckY, RampW, DeckY, 12, Ink.Pave);
                Box(rampX - 2, DeckY - 2, rz + 2 * DeckY, 2, 2, 12, Ink.Deck);   // the deck edge over the last 2 m of the landing
                int rampTopZ = rz + 2 * DeckY + 6; Lv.RampZ = rz;

                // Undercity pass C (city-planning s14): the west on-ramp, in the west lane (x AvA..DeckX), rising along +z inside the row past the
                // insertion street, so the slum reaches the deck on foot. Its 2 DeckY + 12 m (44) sit inside one row, so every east-west street still meets the lane.
                {
                    int si = streets.IndexOf(insertSt), wr = insertSt == streets[0] ? si + 1 : si;   // the row on the district's inner side of the insertion street
                    int rz0 = rows[wr][0] + 4, rz1 = rows[wr][1] - 4;
                    if (Map != null)
                    {
                        foreach (var mr in Map.Ramps)
                            if (mr.X == avA && mr.Dir == 2)
                            {
                                if (mr.W != RampW || mr.L != rampLen || mr.Y1 != DeckY) throw new FormatException("map: the west ramp is RampW wide, 2 DeckY + 12 long and rises to DeckY");
                                for (int i = 0; i < DeckY; i++) Box(avA, 0, mr.Z + 2 * i, RampW, i + 1, 2, Ink.Pave);
                                Box(avA, 0, mr.Z + 2 * DeckY, RampW, DeckY, 12, Ink.Pave);
                                Lv.WestRampZ = mr.Z;
                            }
                    }
                    else if (rz1 - rz0 >= rampLen)
                    {
                        int wz = rz0 + Range(0, rz1 - rz0 - rampLen + 1);
                        for (int i = 0; i < DeckY; i++) Box(avA, 0, wz + 2 * i, RampW, i + 1, 2, Ink.Pave);
                        Box(avA, 0, wz + 2 * DeckY, RampW, DeckY, 12, Ink.Pave);
                        Lv.WestRampZ = wz;
                    }
                }

                // Deck parapets, open where the ramp and the skybridge join.
                for (int z = 0; z < D; z++)
                {
                    bool wgap = Lv.WestRampZ >= 0 && z >= Lv.WestRampZ + 2 * DeckY && z < Lv.WestRampZ + rampLen;
                    if (!wgap) Box(deckX, DeckY, z, 1, 1, 1, Ink.Rail);
                    bool gap = (z >= rz + 2 * DeckY && z < rz + rampLen) || (z >= plazaSt && z < plazaSt + St);
                    if (!gap) Box(deckX + deckW - 1, DeckY, z, 1, 1, 1, Ink.Rail);
                }

                // ---- Skybridge from the deck to the podium over the plaza street, flat, then 6 steps up to the podium.
                for (int x = deckX + deckW; x < podX; x++)
                {
                    int top = DeckY + (x < podX - 12 ? 0 : Math.Min(PodY - DeckY, ((x - (podX - 12)) >> 1) + 1));
                    if (Map != null)
                    {   // Undercity look S6: over the band-4 north-south street the span steps up 6 m and stays up 44 m, so the boss (16 m tall) crosses the spine under it (underside 20 m clear over the street)
                        int hc = ((avB + podX) / 2 - St / 2) & ~3, a0 = hc - 12, a1 = hc + St + 12, hump = 0;
                        if (x >= a0 && x < a0 + 12) hump = Math.Min(6, ((x - a0) >> 1) + 1);
                        else if (x >= a0 + 12 && x < a1) hump = 6;
                        else if (x >= a1 && x < a1 + 12) hump = 6 - Math.Min(6, ((x - a1) >> 1) + 1);
                        top = Math.Max(top, DeckY + hump);
                    }
                    Box(x, top - 2, plazaSt, 1, 2, St, Ink.Deck);
                }

                // ---- Civic strip (pass C, city-planning s14 band 4): whole pack_08 megablocks in two lot columns either side of a 20 m north-south
                // street, at most one per row and column, flush to a street, the rows on the spine 48 m or lower; voxel offices where none fits.
                int civicMid = ((avB + podX) / 2 - St / 2) & ~3;
                var megas = UcKitShapes.OfRole(UcKitRole.Megablock); var megaUse = new int[UcKitShapes.All.Length];
                if (Map != null)
                {
                    foreach (var m in Map.Lots)
                    {
                        if (m.X < avB || m.Y != 0) continue;
                        if (m.X >= podX) throw new FormatException($"map lot {m.Shape} at x {m.X}: the podium is drawn (no street lots past PodX {podX})");
                        var l = UndercityGen.StampMapLot(Lv.Under, G, v, Kits, m, 4);
                        reserved.Add(new[] { l.X, l.Z, l.W, l.D });
                    }
                }
                else if (Lv.Under != null && megas.Count > 0)
                {
                    Lv.Under.Cross.Add(new[] { civicMid, St });
                    for (int ri = 0; ri < rows.Count; ri++)
                        foreach (var col in new[] { new[] { avB, civicMid }, new[] { civicMid + St, podX - 6 } })
                        {
                            int z0 = rows[ri][0], z1 = rows[ri][1], cw = col[1] - col[0];
                            bool spineRow = z1 == plazaSt || z0 == plazaSt + St;
                            int face = z0 == 0 ? 2 : z1 >= D ? 3 : Pct(50) ? 2 : 3;
                            UcKitShape pick = null; int best = int.MaxValue, pr = 0;
                            int k0 = Range(0, megas.Count);
                            for (int j = 0; j < megas.Count; j++)
                            {
                                var s = megas[(k0 + j) % megas.Count]; int r = s.RotFacing(face);
                                if (s.WX(r) > cw || s.WZ(r) > z1 - z0 - 4 || spineRow && s.H > 48) continue;
                                if (megaUse[s.Id] < best) { best = megaUse[s.Id]; pick = s; pr = r; }
                            }
                            if (pick == null || !Pct(80)) continue;
                            megaUse[pick.Id]++;
                            int w = pick.WX(pr), d = pick.WZ(pr), bx = col[0] == avB ? avB : col[1] - w,   // flush to the east lane (the band-3 vault faces, VaultSites) or to the podium wall
                                 bz = face == 2 ? z1 - d : z0;
                            UndercityGen.StampKit(Lv.Under, G, v, pick, bx, 0, bz, pr, 4, ri, face == 2 ? 1 : -1, face);
                            reserved.Add(new[] { bx, bz, w, d });
                            if (Pct(30)) AddMark(MarkKind.Camera, bx, Math.Min(pick.H, 12), bz);
                        }
                }
                else foreach (var row in rows)
                    for (int x = avB; x < podX - 6;)
                    {
                        int z0 = row[0], z1 = row[1];
                        int w = Math.Min(Range(18, 33), podX - x);
                        if (podX - x - w < 18) w = podX - x;                    // no sliver of lot left against the podium wall
                        if (Free(x, z0, w, z1 - z0) && Pct(65))
                        {
                            int h = Range(18, 37); byte wall = Pick(Ink.Slate, Ink.Indigo, Ink.Stone);
                            Box(x, 0, z0, w, h, z1 - z0, wall);
                            Box(x, h, z0, w, 1, z1 - z0, Ink.Stone);
                            Windows(x, 0, z0, w, z1 - z0, h, Ink.WinCyan, 35);
                            if (Pct(30)) AddMark(MarkKind.Camera, x, Math.Min(h, 12), z0);
                        }
                        x += w;
                    }

                // ---- The government podium, with a grand stair cut into its west face on another street.
                Box(podX, 0, 0, L - podX, PodY, D, Ink.Podium);
                for (int i = 0; i < PodY; i++) Box(podX + 2 * i, i + 1, stairSt, 2, PodY - i - 1, St, 0);
                AddMark(MarkKind.Turret, podX + 2 * PodY + 1, PodY, stairSt - 2);
                AddMark(MarkKind.Turret, podX + 2 * PodY + 1, PodY, stairSt + St + 1);
                reserved.Add(new[] { podX, stairSt - 1, 2 * PodY + 2, St + 2 });

                // ---- The uplink area goes down right after the podium and its stair (GDD-D121, city-planning section 11): the terminal T 96 m
                // from the east edge, centred in z; a 63 m clear disc; the 63 to 90 m edge band with its breakables and radial gaps; the
                // metroliner station east, the hospital on the side away from the insertion, the vault and its colonnade opposite. Later steps
                // keep out of its 180 m square.
                int tx = L - TerminalFromEast, tz = Map != null ? MapZ("terminal") : D / 2 + Range(-8, 9);
                int exR = Radii[Radii.Length - 1];
                foreach (int tryR in Radii) if (tx - tryR - 8 >= podX && tz - tryR - 8 >= 0 && tz + tryR + 8 <= D) { exR = tryR; break; }
                Lv.ExtractR = exR; Lv.Extract = new[] { tx, PodY, tz };
                Uplink(tx, tz, insertSt == streets[0] ? 1 : -1, podX, pc);

                // ---- The hologram plaza (an uplink plinth) where the skybridge lands, up to the uplink area's square.
                int plW = Math.Min(80, tx - BandR - podX), plD = 80, plX = podX, plZ = Math.Max(2, Math.Min(D - plD - 2, pc - plD / 2));
                reserved.Add(new[] { plX, plZ, plW, plD });
                for (int x = plX + 2; x < plX + plW - 2; x++) { Box(x, PodY - 1, plZ + 2, 1, 1, 1, Ink.Lane); Box(x, PodY - 1, plZ + plD - 3, 1, 1, 1, Ink.Lane); }
                int hx = plX + plW / 2;
                Box(hx - 7, PodY, pc - 7, 14, 1, 14, Ink.Stone);
                Box(hx - 6, PodY + 1, pc - 6, 12, 1, 12, Ink.Holo);
                Box(hx - 6, PodY + 7, pc, 12, 5, 1, Ink.Holo);
                AddMark(MarkKind.Uplink, hx, PodY + 1, pc);
                AddMark(MarkKind.Turret, plX + 2, PodY, plZ + 2); AddMark(MarkKind.Turret, plX + plW - 3, PodY, plZ + plD - 3);
                // Cover in the plaza: a few waist-high planters and barriers either side of the approach, never in the uplink area or a pocket.
                for (int i = 0; i < 4; i++)
                    foreach (int side in new[] { -1, 1 })
                    {
                        if (!Pct(60)) continue;
                        int cx = plX + 10 + 17 * i + Range(0, 4), cz = pc + side * Range(16, 30); bool big = Pct(40);
                        if (Math.Abs(cx - hx) < 14 && Math.Abs(cz - pc) < 14) continue;
                        if (cx + 6 > plX + plW - 2 || InPocket(cx, cz, 6, 6)) continue;
                        Box(cx, PodY, cz, big ? 6 : 5, big ? 5 : 3, big ? 3 : 5, big ? Ink.Stone : Ink.Garden);
                        if (!big && Pct(60)) Ball(cx + 2, PodY + 6, cz + 2, 3, Ink.Tree);
                    }

                // Podium towers on the rows, with 20 m walkways between them, rooftop gardens and glass skywalks.
                byte[] towerWalls = { Ink.Stone, Ink.Cream, Ink.Indigo, Ink.Glass };
                foreach (var row in rows)
                {
                    int z0 = row[0], z1 = row[1];
                    int prevX1 = -1, prevH = 0;
                    for (int x = podX + 2 + (Map != null ? PodiumStrip : 0); x < L - 8;)   // the authored map keeps a bare slab strip along the podium's west edge (the State fortress runs along it)
                    {
                        int w = Math.Min(Range(30, 53), L - x), d = z1 - z0;
                        var bl = Blocker(x, z0, w, d);
                        if (bl != null && bl[0] - x < 28) { x = bl[0] + bl[2] + 2; prevX1 = -1; continue; }
                        if (bl != null) w = bl[0] - x - 2;
                        if (!Pct(70)) { x += w + St; prevX1 = -1; continue; }
                        int h = Math.Min(Range(PodY + 14, PodY + 61), H - 6); byte wall = towerWalls[Range(0, towerWalls.Length)];
                        if (NearT(x, z0, w, d) < 120) h = Math.Min(h, Lv.Hospital[4] - 10);   // the hospital's ward tower is the tallest roof within 120 m of T
                        int set = h - PodY > 24 ? PodY + (h - PodY) * 3 / 5 : h;
                        Box(x, PodY, z0, w, set - PodY, d, wall);
                        if (set < h) Box(x + 3, set, z0 + 3, w - 6, h - set, d - 6, wall);
                        Windows(x, PodY, z0, w, d, set - PodY, wall == Ink.Glass ? Ink.WinWarm : Ink.WinCyan, 40);
                        int rx = set < h ? x + 3 : x, rzz = set < h ? z0 + 3 : z0, rw = set < h ? w - 6 : w, rd = set < h ? d - 6 : d;
                        int roof = Range(0, 4);
                        if (roof == 0)                                         // rooftop garden: beds and trees
                        {
                            Box(rx + 1, h, rzz + 1, rw - 2, 1, rd - 2, Ink.Garden);
                            for (int t = 0; t < 2; t++)
                            {
                                int ex = rx + 4 + Range(0, Math.Max(1, rw - 8)), ez = rzz + 4 + Range(0, Math.Max(1, rd - 8));
                                Box(ex, h + 1, ez, 1, 3, 1, Ink.Rust); Ball(ex, h + 6, ez, 3, Ink.Tree);
                            }
                        }
                        else if (roof == 1 && rw >= 14 && rd >= 14) Ball(rx + (rw >> 1), h, rzz + (rd >> 1), 6, Ink.Glass, true);   // glass dome
                        else if (roof == 2) Box(rx + 3, h, rzz + 3, 4, 6, 4, Ink.Rail);
                        if (prevX1 >= 0 && prevX1 + St == x && Pct(60))        // a glass skywalk over the walkway
                        {
                            int sy = Math.Min(prevH, h) - Range(6, 13);
                            if (sy > PodY + Clear) { Box(prevX1, sy, z0 + (d >> 1) - 3, St, 3, 6, Ink.Glass); AddMark(MarkKind.Glass, prevX1 + St / 2, sy, z0 + (d >> 1)); }
                        }
                        prevX1 = x + w; prevH = set;
                        x += w + St;
                    }
                }

                // ---- The raid: insertion, uplinks (a deck pillar's panel and the plaza plinth), patrols and the route.
                int ix = 3, iz = insertSt + St / 2;
                // the street uplink is a panel set into the deck pillar nearest the insertion street, so it adds no obstacle
                int up = pillarZ[0];
                foreach (int z in pillarZ) if (Math.Abs(z - iz) < Math.Abs(up - iz)) up = z;
                Box(deckX + 2, 3, up, 1, 4, 2, Ink.NeonCyan);
                AddMark(MarkKind.Insert, ix, 0, iz);
                AddMark(MarkKind.Uplink, deckX + 1, 0, up + 1);
                int cross = Gap(rz - 10);                                      // a z between two pillar pairs, in front of the ramp foot
                AddMark(MarkKind.Patrol, avA - 24, 0, iz); AddMark(MarkKind.Patrol, dmid, 0, cross);
                AddMark(MarkKind.Patrol, dmid, DeckY, pc); AddMark(MarkKind.Patrol, hx + 12, PodY, pc + 14);
                AddMark(MarkKind.Turret, rampX + RampW - 3, DeckY, rz + 2 * DeckY + 10);
                // The vault is off the Route (GDD-D121): from the plaza the Route runs through the approach gap's pocket to the terminal.
                Lv.Route = new[]
                {
                    new[] { ix, 0, iz }, new[] { Map != null ? avA + 7 : dmid, 0, iz }, new[] { dmid, 0, cross }, new[] { rampX + RampW / 2, 0, cross },
                    new[] { rampX + RampW / 2, DeckY, rampTopZ }, new[] { dmid, DeckY, rampTopZ }, new[] { dmid, DeckY, pc },
                    new[] { podX + 2, PodY, pc }, new[] { hx - 12, PodY, pc }, new[] { approachX, PodY, approachZ },
                    new[] { tx, PodY, tz },
                };
                Lv.StairTop = new[] { podX + 2 * PodY + 2, PodY, stairSt + St / 2 };
                Lv.StairFoot = new[] { podX - 3, 0, stairSt + St / 2 };
                KeepGoodPockets();
            }

            // The middle of the gap between two pillar pairs nearest z (pairs stand at z = 8, 24, 40 ...).
            static int Gap(int z) => 16 + 16 * Math.Max(0, (z - 8) >> 4);

            // ================= the uplink area (city-planning section 11) =================
            // Integer maths only: directions are vectors about 4096 long (a 5 degree table, and the approach line normalised), distances are
            // compared squared in doubled units (a cell's centre is at x + 0.5).

            int TX, TZ, Sd, approachX, approachZ;
            readonly List<int[]> blocked = new List<int[]>();   // rects (x, z, w, d) no gap may cross and no free prop may stand on

            static readonly int[] Cos72 =
            {
                4096, 4080, 4034, 3956, 3849, 3712, 3547, 3355, 3138, 2896, 2633, 2349, 2048, 1731, 1401, 1060, 711, 357, 0, -357, -711, -1060, -1401, -1731,
                -2048, -2349, -2633, -2896, -3138, -3355, -3547, -3712, -3849, -3956, -4034, -4080, -4096, -4080, -4034, -3956, -3849, -3712, -3547, -3355,
                -3138, -2896, -2633, -2349, -2048, -1731, -1401, -1060, -711, -357, 0, 357, 711, 1060, 1401, 1731, 2048, 2349, 2633, 2896, 3138, 3355,
                3547, 3712, 3849, 3956, 4034, 4080,
            };
            const int Unit = 4096, Cos26 = 3681, Sin26 = 1796, CosSep = 3697;   // two gaps 25.5 degrees or more apart: their 16 m corridors are 12 m apart at 63 m; candidates turn by 26
            static int[] Dir(int i) { i = ((i % 72) + 72) % 72; return new[] { Cos72[i], Cos72[(i + 54) % 72] }; }
            static int[] Rot(int[] g, int c, int s) => new[] { (g[0] * c - g[1] * s) / Unit, (g[0] * s + g[1] * c) / Unit };   // by the angle whose cos, sin x 4096 are c, s
            static long ISqrt(long n) { if (n <= 0) return 0; long r = (long)Math.Sqrt(n); while (r * r > n) r--; while ((r + 1) * (r + 1) <= n) r++; return r; }
            static int[] Norm(int x, int z) { long l = ISqrt((long)x * x + (long)z * z); return new[] { (int)(x * (long)Unit / l), (int)(z * (long)Unit / l) }; }
            static int FloorDiv(long a, long b) => (int)(a >= 0 ? a / b : -((-a + b - 1) / b));
            int AtX(int[] g, int r) => TX + FloorDiv((long)g[0] * r, Unit);
            int AtZ(int[] g, int r) => TZ + FloorDiv((long)g[1] * r, Unit);
            // The z start of a box from a to b metres from T along z on side s (+1: +z).
            int Zs(int s, int a, int b) => s > 0 ? TZ + a : TZ - b;
            long D2(int x, int z) { long dx = 2 * x + 1 - 2 * TX, dz = 2 * z + 1 - 2 * TZ; return dx * dx + dz * dz; }   // (2 x distance)^2 of the cell's centre
            // A cell in the corridor of gap g: along it 62 to 91 m from T, its centre within GapW / 2 of the line (pad 1: within GapW / 2 + 1, so no
            // part of a free prop's cell reaches the 16 m corridor).
            bool InCorridor(int[] g, int x, int z, int pad = 0)
            {
                long dx = 2 * x + 1 - 2 * TX, dz = 2 * z + 1 - 2 * TZ, along = dx * g[0] + dz * g[1];
                if (along < 2L * (ClearR - 1) * Unit || along > 2L * (BandR + 1) * Unit) return false;
                return Math.Abs(dx * g[1] - dz * g[0]) < (long)(GapW + 2 * pad) * Unit;
            }
            bool RectInCorridor(int[] g, int[] r, int pad = 0)
            {
                int x0 = Math.Max(r[0], TX - BandR - 2), x1 = Math.Min(r[0] + r[2], TX + BandR + 2), z0 = Math.Max(r[1], TZ - BandR - 2), z1 = Math.Min(r[1] + r[3], TZ + BandR + 2);
                for (int z = z0; z < z1; z++) for (int x = x0; x < x1; x++) if (InCorridor(g, x, z, pad)) return true;
                return false;
            }
            static int[] RectOf(Prop p) => new[] { p.X, p.Z, p.W, p.D };
            static long Gap2(int[] a, int[] b)
            {
                long dx = Math.Max(0, Math.Max(a[0] - (b[0] + b[2]), b[0] - (a[0] + a[2]))), dz = Math.Max(0, Math.Max(a[1] - (b[1] + b[3]), b[1] - (a[1] + a[3])));
                return dx * dx + dz * dz;
            }
            bool InPocket(int x, int z, int w, int d)
            {
                foreach (var p in Lv.Pockets) if (Overlaps(new[] { p.X - p.R, p.Z - p.R, 2 * p.R + 1, 2 * p.R + 1 }, x, z, w, d)) return true;
                return false;
            }

            // A free prop's box is good when every cell is in the band, it crosses no gap and nothing blocked, and it keeps PropGap from every prop.
            bool PropOk(int[] r)
            {
                if (r[0] < TX - BandR || r[1] < 0 || r[1] + r[3] > D) return false;
                foreach (var b in blocked) if (Overlaps(b, r[0], r[1], r[2], r[3])) return false;
                foreach (var p in Lv.Props) if (Gap2(RectOf(p), r) < (long)PropGap * PropGap) return false;
                for (int z = r[1]; z < r[1] + r[3]; z++)
                    for (int x = r[0]; x < r[0] + r[2]; x++)
                    {
                        long d = D2(x, z);
                        if (d < 4L * ClearR * ClearR || d >= 4L * BandR * BandR) return false;
                    }
                for (int z = r[1]; z < r[1] + r[3]; z++)
                    for (int x = r[0]; x < r[0] + r[2]; x++)
                        foreach (var g in Lv.Gaps) if (InCorridor(g, x, z, 1)) return false;
                return true;
            }

            void AddProp(PropKind k, int x, int z, int w, int h, int d, bool commerce = false) => Lv.Props.Add(new Prop { Kind = k, X = x, Y = PodY, Z = z, W = w, H = h, D = d, Commerce = commerce });

            // Tries rings of radii round the band from a random start; the long side lies radial (along the major axis of the direction) or
            // tangential, then the other way round. Returns false when nothing fits.
            bool PlaceFree(PropKind k, int len, int wid, int h, bool radial, int[] radii, Func<int[], bool> extra = null)
            {
                int start = Range(0, 72);
                for (int turn = 0; turn < (len == wid ? 1 : 2); turn++)
                for (int s = 0; s < 72; s++)
                {
                    var g = Dir(start + s);
                    bool alongX = Math.Abs(g[0]) >= Math.Abs(g[1]) ? radial == (turn == 0) : radial != (turn == 0);
                    int w = alongX ? len : wid, d = alongX ? wid : len;
                    foreach (int rr in radii)
                    {
                        int cx = AtX(g, rr), cz = AtZ(g, rr); var box = new[] { cx - w / 2, cz - d / 2, w, d };
                        if (!PropOk(box) || (extra != null && !extra(box))) continue;
                        AddProp(k, box[0], box[1], w, h, d); return true;
                    }
                }
                return false;
            }

            void Uplink(int tx, int tz, int side, int podX, int pc)
            {
                TX = tx; TZ = tz; Sd = side; Lv.Side = side;
                int stX = tx + 66, stW = 24, portX = L - 40;
                reserved.Add(new[] { tx - BandR, tz - BandR, 2 * BandR + 1, 2 * BandR + 1 });   // the area square: only this section's pieces
                reserved.Add(new[] { portX, 0, L - portX, D });                                   // the station's strip, edge to edge
                Lv.Station = new[] { stX, 0, stW, D, StationTop };
                Lv.Forecourt = new[] { tx - 44, Zs(side, 64, 90), 56, 26 };
                int[] colonnade = { tx - 60, Zs(-side, 66, 80), 52, 14 };            // the colonnade's canopy (the walk to the vault behind it may take parked cars)
                Lv.Hospital = new[] { tx - 44, Zs(side, 90, 146), 56, 56, 0 };
                Lv.Vault = new[] { tx - 52, Zs(-side, 91, 127), 36, 36, 0 };
                // the station's stairs, its west pillar row and everything east of + 85; under the deck between the pillar rows (x + 71 to + 85) parked
                // cars and kiosks may stand
                blocked.Add(new[] { tx + 59, tz + 39, 8, 22 }); blocked.Add(new[] { tx + 59, tz - 61, 8, 22 });
                blocked.Add(new[] { tx + 67, tz - BandR - 1, 4, 2 * BandR + 3 }); blocked.Add(new[] { tx + 85, tz - BandR - 1, BandR, 2 * BandR + 3 });
                blocked.Add(Lv.Forecourt); blocked.Add(colonnade);

                // Fixed breakables: the hospital's gate line (3 barricades, 12 m gaps), 2 ambulances and the Commerce health board in the forecourt; a kiosk at each station
                // stair's foot, and a barricade by one stair.
                for (int i = 0; i < 3; i++) AddProp(PropKind.Barricade, tx - 40 + 20 * i, Zs(side, 64, 66), 8, 3, 2);
                AddProp(PropKind.Ambulance, tx - 30, Zs(side, 79, 84), 10, 3, 5);
                AddProp(PropKind.Ambulance, tx - 10, Zs(side, 79, 84), 10, 3, 5);
                AddProp(PropKind.Board, tx + 10, Zs(side, 76, 88), 2, 14, 12, true);   // the hospital's health ad board, in the Commerce family (kr0: a megacorp hospital)
                AddProp(PropKind.Kiosk, stX - 7, Zs(1, 61, 65), 4, 4, 4);
                AddProp(PropKind.Kiosk, stX - 7, Zs(-1, 61, 65), 4, 4, 4);
                AddProp(PropKind.Barricade, tx + 44, Zs(-side, 46, 54), 2, 3, 8);

                // The approach line from the skybridge landing to T, and the State monument 76 m out, 25 to 40 degrees off it (the beacon stays in sight).
                var g0 = Norm(podX - tx, pc - tz);
                int[][] offs = { new[] { 3547, 2048 }, new[] { 3355, 2349 }, new[] { 3712, 1731 }, new[] { 3138, 2633 } };   // 30, 35, 25, 40 degrees
                ChooseGaps(g0); Lv.Gaps.Clear();                         // caches what the fixed pieces leave free
                int flip = Pct(50) ? 1 : -1, bestGaps = -1; int[] bestBox = null;
                foreach (int mr in new[] { 76, 72, 80 })                 // the spot that leaves the most gaps (the first such)
                foreach (var o in offs)
                    foreach (int sg in new[] { flip, -flip })
                    {
                        var g = Rot(g0, o[0], sg * o[1]); int cx = AtX(g, mr), cz = AtZ(g, mr); var box = new[] { cx - 8, cz - 8, 16, 16 };
                        if (!PropOk(box)) continue;
                        AddProp(PropKind.Monument, box[0], box[1], 16, 16, 16);
                        int n = ChooseGaps(g0);
                        Lv.Props.RemoveAt(Lv.Props.Count - 1); Lv.Gaps.Clear();
                        if (n > bestGaps) { bestGaps = n; bestBox = box; }
                        if (bestGaps >= 7) break;
                    }
                if (bestBox != null) AddProp(PropKind.Monument, bestBox[0], bestBox[1], 16, 16, 16);
                ChooseGaps(g0);

                // Six Sodium masts on the 76 m ring, 48 m or more apart; a State poster board; then the free breakables. A greedy pass can strand a
                // prop, so up to 48 passes from new random starts, keeping the first that places all 31 (else the fullest).
                int keep = Lv.Props.Count; List<Prop> bestSet = null;
                for (int pass = 0; pass < 48; pass++)
                {
                    Lv.Props.RemoveRange(keep, Lv.Props.Count - keep);
                    PlaceTheRest();
                    if (bestSet == null || Lv.Props.Count > bestSet.Count) bestSet = new List<Prop>(Lv.Props);
                    if (Lv.Props.Count >= 31) break;
                }
                Lv.Props.Clear(); Lv.Props.AddRange(bestSet);

                // Spawn pockets (section 11): on the approach line 105 m out; along each other gap, 105 m out; and under the station north and
                // south of T where that is still free. Each is reserved so no tower stands on it; KeepGoodPockets drops one that ends up without landing cells.
                approachX = AtX(g0, 105); approachZ = AtZ(g0, 105);
                AddPocket(approachX, approachZ);
                for (int i = 1; i < Lv.Gaps.Count; i++) AddPocket(AtX(Lv.Gaps[i], 105), AtZ(Lv.Gaps[i], 105));
                AddPocket(stX + stW / 2, tz + 70); AddPocket(stX + stW / 2, tz - 70);

                // ---- build it: the terminal's pad ring, the station, the hospital, the vault and its colonnade, the breakables.
                int rIn = (2 * TerminalPadR - 1) * (2 * TerminalPadR - 1), rOut = (2 * TerminalPadR + 1) * (2 * TerminalPadR + 1);
                for (int x = tx - TerminalPadR - 1; x <= tx + TerminalPadR; x++)
                    for (int z = tz - TerminalPadR - 1; z <= tz + TerminalPadR; z++)
                    {
                        long dd = D2(x, z);
                        if (dd >= rIn && dd < rOut) Box(x, PodY - 1, z, 1, 1, 1, Ink.PadPaint);
                    }
                AddMark(MarkKind.Extract, tx, PodY, tz);
                Station(stX, stW, portX);
                Hospital(Lv.Hospital[0], Lv.Hospital[1]);
                Vault(Lv.Vault[0], Lv.Vault[1]);
                foreach (var p in Lv.Props) BuildProp(p);
            }

            // The radial gaps, all 25.5 degrees or more apart: the approach line, then the candidates whose corridor is free (the 5 degree
            // directions and the approach line turned by steps of 26 degrees), taken greedily in angle order round from the approach line,
            // which gives the most gaps a fixed first one allows. Returns how many.
            int ChooseGaps(int[] g0)
            {
                if (gapCands == null)                                    // the candidates and what the fixed pieces leave free, once
                {
                    gapCands = new List<int[]>();
                    for (int i = 0; i < 72; i++) gapCands.Add(Dir(i));
                    int[] gp = g0, gm = g0;
                    for (int k = 1; k <= 13; k++) { gp = Rot(gp, Cos26, Sin26); gm = Rot(gm, Cos26, -Sin26); gapCands.Add(gp); gapCands.Add(gm); }
                    gapBase = Lv.Props.Count; gapFree = new bool[gapCands.Count];
                    for (int c = 0; c < gapCands.Count; c++)
                    {
                        bool ok = true;
                        foreach (var r in blocked) if (RectInCorridor(gapCands[c], r)) { ok = false; break; }
                        if (ok) foreach (var p in Lv.Props) if (RectInCorridor(gapCands[c], RectOf(p), 1)) { ok = false; break; }
                        gapFree[c] = ok;
                    }
                }
                var keys = new List<long>(); var free = new List<int[]>();
                for (int c = 0; c < gapCands.Count; c++)
                {
                    var g = gapCands[c]; bool ok = gapFree[c];
                    for (int q = gapBase; q < Lv.Props.Count && ok; q++) if (RectInCorridor(g, RectOf(Lv.Props[q]), 1)) ok = false;
                    if (!ok) continue;
                    keys.Add(TurnFrom(g0, g) * 256 + free.Count); free.Add(g);
                }
                var order = new int[free.Count]; var ka = keys.ToArray();
                for (int i = 0; i < order.Length; i++) order[i] = i;
                Array.Sort(ka, order);
                Lv.Gaps.Clear(); Lv.Gaps.Add(g0); var last = g0;
                foreach (int i in order)
                {
                    var g = free[i];
                    if (Close(g, last) || Close(g, g0)) continue;
                    Lv.Gaps.Add(g); last = g;
                }
                return Lv.Gaps.Count;
            }

            List<int[]> gapCands; bool[] gapFree; int gapBase;
            static bool Close(int[] a, int[] b) => (long)a[0] * b[0] + (long)a[1] * b[1] > (long)CosSep * Unit;
            // How far g turns from g0, as a monotonic stand-in for the angle (0 to 4 million for a whole turn; no trig).
            static long TurnFrom(int[] g0, int[] g)
            {
                long x = (long)g[0] * g0[0] + (long)g[1] * g0[1], y = (long)g0[0] * g[1] - (long)g0[1] * g[0];
                const long M = 1000000;
                if (y >= 0) return x >= 0 ? (x + y == 0 ? 0 : y * M / (x + y)) : M + (-x) * M / (-x + y);
                return x < 0 ? 2 * M + (-y) * M / (-x - y) : 3 * M + x * M / (x - y);
            }

            void PlaceTheRest()
            {
                for (int m = 0; m < 6; m++)
                    if (!PlaceFree(PropKind.Mast, 2, 2, 14, true, new[] { 76, 72, 80, 68, 84 }, b => MastsApart(b))) break;
                PlaceFree(PropKind.Board, 12, 1, 14, false, new[] { 80, 72 });   // the State poster board (the hospital's own ad board is the other)
                var free = new[] { PropKind.Van, PropKind.Van, PropKind.Van, PropKind.Van, PropKind.Patrol, PropKind.Patrol, PropKind.Planter, PropKind.Planter,
                    PropKind.Planter, PropKind.Planter, PropKind.Kiosk, PropKind.Kiosk, PropKind.Barricade, PropKind.Barricade };
                foreach (var k in free)
                {
                    bool veh = k == PropKind.Van || k == PropKind.Patrol;
                    int len = veh ? 10 : k == PropKind.Planter ? 6 : k == PropKind.Kiosk ? 4 : 8, wid = veh ? 5 : k == PropKind.Planter ? 6 : k == PropKind.Kiosk ? 4 : 2;
                    int h = veh ? 3 : k == PropKind.Planter ? 6 : k == PropKind.Kiosk ? 4 : 3;
                    PlaceFree(k, len, wid, h, false, new[] { 66, 86, 76, 71, 81, 69, 74, 79, 84 });
                }
            }

            // The distance in whole metres from T to the nearest point of a box (rounded down).
            int NearT(int x, int z, int w, int d)
            {
                long dx = Math.Max(0, Math.Max(x - TX, TX - (x + w))), dz = Math.Max(0, Math.Max(z - TZ, TZ - (z + d)));
                return (int)ISqrt(dx * dx + dz * dz);
            }

            bool MastsApart(int[] b)
            {
                foreach (var p in Lv.Props)
                    if (p.Kind == PropKind.Mast) { long dx = p.X - b[0], dz = p.Z - b[1]; if (dx * dx + dz * dz < 48L * 48) return false; }
                return true;
            }

            void AddPocket(int x, int z)
            {
                var r = new[] { x - PocketR, z - PocketR, 2 * PocketR + 1, 2 * PocketR + 1 };
                if (x - PocketR < Lv.PodX + 2 || z - PocketR < 1 || z + PocketR >= D - 1 || x + PocketR >= L - 1) return;
                long d = D2(x, z); if (d < 4L * 95 * 95 || d > 4L * 112 * 112) return;   // pocket cells stay 75 to 120 m from T
                foreach (var b in new[] { Lv.Hospital, Lv.Vault }) if (b != null && Overlaps(b, r[0], r[1], r[2], r[3])) return;
                if (InPocket(r[0], r[1], r[2], r[3])) return;
                Lv.Pockets.Add(new Pocket { X = x, Y = PodY, Z = z, R = PocketR });
                reserved.Add(r);
            }

            // An elevated deck on capped pillar pairs (see Deck): slab, cap beams, pillars, its spans and a Pillar mark per pillar holding the
            // spans either side.
            void ABox(bool alongX, int u, int y, int w, int du, int h, int dw, byte c) { if (alongX) Box(u, y, w, du, h, dw, c); else Box(w, y, u, dw, h, du, c); }
            Deck AddDeck(bool alongX, int a0, int w, int l0, int l1, int top, int floor, List<int> pairs, byte slab)
            {
                var dk = new Deck { AlongX = alongX, A0 = a0, W = w, L0 = l0, L1 = l1, Top = top, Floor = floor, Span0 = Lv.Spans.Count, SpanN = pairs.Count + 1 };
                dk.Pairs.AddRange(pairs);
                ABox(alongX, l0, top - 2, a0, l1 - l0, 2, w, slab);
                foreach (int p in pairs)
                {
                    ABox(alongX, p - 1, top - 3, a0, 4, 1, w, Ink.Pillar);
                    ABox(alongX, p, floor, a0 + 2, 2, top - 3 - floor, 2, Ink.Pillar);
                    ABox(alongX, p, floor, a0 + w - 4, 2, top - 3 - floor, 2, Ink.Pillar);
                }
                int deck = Lv.Decks.Count;
                for (int i = 0; i <= pairs.Count; i++)
                    Lv.Spans.Add(new Span { X = a0, W = w, Y = top, Z0 = i == 0 ? l0 : pairs[i - 1] + 1, Z1 = i == pairs.Count ? l1 : pairs[i] + 1, Deck = deck });
                for (int i = 0; i < pairs.Count; i++)
                    foreach (int a in new[] { a0 + 3, a0 + w - 3 })
                        AddMark(MarkKind.Pillar, alongX ? pairs[i] + 1 : a, floor, alongX ? a : pairs[i] + 1, new[] { dk.Span0 + i, dk.Span0 + i + 1 });
                Lv.Decks.Add(dk);
                return dk;
            }

            // The metroliner station (canon junction-station-v1, plaza-siege-v1): a State line along z, edge to edge, on a 24 m deck 20 m over the
            // podium, pillar pairs every 16 m; a 96 m platform each side with a glass canopy; a stopped 3-car train on the west track; two people
            // stairs down the west face; a portal block at each line end. The deck's spans, and the train and canopy on them, fall together.
            void Station(int stX, int stW, int portX)
            {
                int top = StationTop;
                foreach (int z0 in new[] { 0, D - 12 })
                {
                    Box(portX, PodY, z0, L - portX, top + 16 - PodY, 12, Ink.Stone);
                    Box(portX, top + 14, z0, L - portX, 2, 12, Ink.Slate);
                    Box(stX + 4, top, z0, 16, 14, 12, 0);                                 // the 16 m opening the line runs through
                    Box(stX, top - 2, z0, stW, 2, 12, Ink.Deck);
                }
                var pairs = new List<int>();
                int p0 = TZ + 7; while (p0 - 16 - 1 >= 16) p0 -= 16;
                for (int p = p0; p + 3 <= D - 16; p += 16) pairs.Add(p);
                AddDeck(false, stX, stW, 12, D - 12, top, PodY, pairs, Ink.Deck);
                foreach (int rx in new[] { 7, 10, 13, 16 }) Box(stX + rx, top, 12, 1, 1, D - 24, Ink.Rail);
                foreach (int px in new[] { 0, stW - 6 })
                {
                    Box(stX + px, top, TZ - 48, 6, 1, 96, Ink.Pave);
                    Box(stX + px + (px == 0 ? 5 : 0), top + 1, TZ - 48, 1, 1, 96, Ink.Lane);
                    for (int z = TZ - 44; z < TZ + 48; z += 16) Box(stX + px + 3, top + 1, z, 1, 7, 1, Ink.Slate);
                    Box(stX + px, top + 8, TZ - 48, 6, 1, 96, Ink.Glass);
                    Box(stX + px + (px == 0 ? 0 : 5), top + 9, TZ - 48, 1, 1, 96, Ink.Slate);
                }
                Box(stX, top + 10, TZ - 6, 1, 2, 12, Ink.NeonCyan);                   // the transit sign over the west platform
                for (int k = 0; k < 3; k++)                                              // the stopped metroliner
                {
                    int z = TZ - 41 + 28 * k;
                    Box(stX + 7, top, z, 5, 5, 26, Ink.Tram);
                    Box(stX + 7, top + 3, z + 1, 5, 1, 24, Ink.WinCyan);
                }
                foreach (int s in new[] { 1, -1 })                                       // people stairs down the west face, at T's z plus and minus 40
                    for (int i = 0; i < top - PodY; i++)
                        Box(stX - 6, PodY, s > 0 ? TZ + 40 + i : TZ - 41 - i, 6, top - PodY - i, 1, Ink.Stone);
            }

            // The hospital (catalogue row 19, canon hospital-v1; a MEGACORP hospital, kr0 2026-11-16): a 56 x 56 x 12 m block, a cross-plan ward tower to
            // 81..86 m, the cyan ring glyph on the face toward T and a cyan helipad ring on the roof, a health board, a ramp up the block's
            // east side to its roof; the forecourt toward T with the queue canopy on 3 pillar pairs. Cream and glass with cyan and megacorp magenta
            // accents: never State red, never crew pink.
            void Hospital(int hx, int hz)
            {
                int top = Range(81, 87), face = Sd > 0 ? hz : hz + 55;
                Lv.Hospital[4] = top;
                reserved.Add(new[] { hx - 2, hz - 2, 70, 60 });
                // Undercity pass C (kr0 2026-11-23): the hospital is the whole pack_12 kit building, centred on its 56 x 56 lot, its front toward T.
                var kit = UcKitShapes.Find("Hospital_Cross_Tower_Main");
                if (kit != null)
                {
                    int r = kit.RotFacing(Sd > 0 ? 3 : 2), w = kit.WX(r), d = kit.WZ(r);
                    if (w <= 56 && d <= 56)
                    {
                        Lv.Hospital[4] = PodY + kit.H;
                        UndercityGen.StampKit(Lv.Under, G, v, kit, hx + (56 - w) / 2, PodY, hz + (56 - d) / 2, r, 5, -1, 0, Sd > 0 ? 3 : 2);
                        int roofRow = 0;   // (1 m voxels only) the tower's tallest solid row (S2's re-bake rounds the roof down a row), so the "tallest roof within 120 m" is exactly this
                        for (int zz = hz + (56 - d) / 2; v == 1 && zz < hz + (56 - d) / 2 + d; zz++)
                            for (int xx = hx + (56 - w) / 2; xx < hx + (56 - w) / 2 + w; xx++)
                                for (int yy = G.H - 1; yy > roofRow; yy--) if (G.Get(xx, yy, zz) != 0) { roofRow = yy; break; }
                        if (roofRow > 0) Lv.Hospital[4] = roofRow;
                        int fz0 = Lv.Forecourt[1];
                        Box(Lv.Forecourt[0], PodY - 1, fz0, 56, 1, 26, Ink.Pave);
                        Box(Lv.Forecourt[0], PodY - 1, Sd > 0 ? fz0 : fz0 + 25, 56, 1, 1, Ink.NeonCyan);
                        AddDeck(true, Zs(Sd, 68, 78), 10, TX - 40, TX + 8, CanopyTop, PodY, new List<int> { TX - 33, TX - 17, TX - 1 }, Ink.Glass);
                        return;
                    }
                }
                Box(hx, PodY, hz, 56, 12, 56, Ink.Cream);
                Windows(hx, PodY, hz, 56, 56, 12, Ink.WinCyan, 40);
                Box(hx, PodY + 11, hz, 56, 1, 56, Ink.Glass);
                int t0x = hx + 8, t0z = hz + 8, th = top - PodY - 12;
                Box(t0x, PodY + 12, t0z + 10, 40, th, 20, Ink.Cream);
                Box(t0x + 10, PodY + 12, t0z, 20, th, 40, Ink.Cream);
                Windows(t0x, PodY + 12, t0z + 10, 40, 20, th, Ink.WinCyan, 45);
                Windows(t0x + 10, PodY + 12, t0z, 20, 40, th, Ink.WinCyan, 45);
                for (int y = PodY + 24; y < top - 2; y += 12) { byte band = (y - PodY) % 24 == 0 ? Ink.Magenta : Ink.Glass; Box(t0x, y, t0z + 10, 40, 1, 20, band); Box(t0x + 10, y, t0z, 20, 1, 40, band); }   // glossy glass and megacorp magenta bands
                int gz = Sd > 0 ? t0z : t0z + 39, gcx = t0x + 20, gcy = top - 12;   // the ring glyph on the face toward T
                for (int y = gcy - 7; y < gcy + 7; y++)
                    for (int x = gcx - 7; x < gcx + 7; x++)
                    {
                        int dx = 2 * x + 1 - 2 * gcx, dy = 2 * y + 1 - 2 * gcy, dd = dx * dx + dy * dy;
                        if (dd >= 100 && dd < 169) Box(x, y, gz, 1, 1, 1, Ink.NeonCyan);
                    }
                for (int z = t0z + 10; z < t0z + 30; z++)                                // the helipad ring on the roof
                    for (int x = t0x + 10; x < t0x + 30; x++)
                    {
                        int dx = 2 * x + 1 - 2 * (t0x + 20), dz = 2 * z + 1 - 2 * (t0z + 20), dd = dx * dx + dz * dz;
                        if (dd >= 196 && dd < 289) Box(x, top - 1, z, 1, 1, 1, Ink.NeonCyan);
                    }
                Box(hx + 20, PodY + 4, face, 16, 6, 1, Ink.WinCyan);                    // the health board (megacorp b look until kr0 says State or megacorp)
                Box(hx + 27, PodY + 5, face, 2, 4, 1, Ink.Cream); Box(hx + 25, PodY + 6, face, 6, 2, 1, Ink.Cream);
                for (int i = 0; i < 12; i++) Box(hx + 56, PodY, Sd > 0 ? hz + 2 * i : hz + 54 - 2 * i, 8, i + 1, 2, Ink.Pave);   // the ambulance ramp
                Box(hx + 56, PodY, hz + 24, 8, 12, 8, Ink.Pave);
                int fz = Lv.Forecourt[1];
                Box(Lv.Forecourt[0], PodY - 1, fz, 56, 1, 26, Ink.Pave);
                Box(Lv.Forecourt[0], PodY - 1, Sd > 0 ? fz : fz + 25, 56, 1, 1, Ink.NeonCyan);          // a cyan kerb line along the forecourt's outer edge
                AddDeck(true, Zs(Sd, 68, 78), 10, TX - 40, TX + 8, CanopyTop, PodY, new List<int> { TX - 33, TX - 17, TX - 1 }, Ink.Glass);
            }

            // The vault (36 x 36 m, 60 to 68 m tall, and at most 14 m under the hospital's top, so its mast always stays under the hospital: Undercity look S6, the kit hospital is 53 m) on the far z side, 91 m or more from T, its door facing T, off the Route; joined to the band by a
            // State colonnade on 3 pillar pairs 70 to 76 m from T.
            void Vault(int vx, int vz)
            {
                int vS = 36, vH = Math.Min(Range(60, 69), Lv.Hospital[4] - 14), face = Sd > 0 ? vz + vS - 1 : vz, outward = Sd > 0 ? 1 : -1, vc = vx + vS / 2;
                Lv.Vault[4] = vH;
                reserved.Add(new[] { vx - 1, vz - 1, vS + 2, vS + 2 });
                Box(vx, PodY, vz, vS, vH - PodY, vS, Ink.Cream);
                for (int y = PodY + 8; y < vH - 2; y += 8) Box(vx - 1, y, vz - 1, vS + 2, 1, vS + 2, Ink.Indigo);   // ink bands
                Box(vx + 8, vH, vz + 8, vS - 16, 3, vS - 16, Ink.Stone);
                Box(vx + vS / 2 - 1, vH + 3, vz + vS / 2 - 1, 2, Math.Min(8, H - vH - 4), 2, Ink.Rail);          // mast
                Box(vc - 6, PodY, face, 12, 14, 1, Ink.Vault);
                Box(vc + 7, PodY + 4, face + outward, 1, 1, 1, Ink.NeonCyan);                                     // biometric scanner
                AddMark(MarkKind.Vault, vc, PodY, face + outward);
                Box(TX - 52, PodY - 1, Zs(-Sd, 78, 91), 36, 1, 13, Ink.Pave);                                    // the walk to the colonnade
                AddDeck(true, Zs(-Sd, 68, 78), 10, TX - 58, TX - 10, CanopyTop, PodY, new List<int> { TX - 51, TX - 35, TX - 19 }, Ink.Stone);
            }

            // One breakable, drawn inside its box (District makes the box one chunk).
            void BuildProp(Prop p)
            {
                bool ax = p.W >= p.D; int x = p.X, z = p.Z, w = p.W, d = p.D, y = PodY;
                switch (p.Kind)
                {
                    case PropKind.Mast:                                             // a Sodium light mast
                        Box(x, y, z, 1, 13, 1, Ink.Rail); Box(x, y + 13, z, 2, 1, 2, Ink.WinWarm); break;
                    case PropKind.Monument:                                         // a State monument: plinth, statue to 16 m, red banners
                        Box(x, y, z, 16, 6, 16, Ink.Stone); Box(x + 6, y + 6, z + 6, 4, 10, 4, Ink.Slate); Box(x + 5, y + 6, z + 7, 6, 3, 2, Ink.Slate);
                        foreach (int bx in new[] { 3, 11 }) { Box(x + bx, y + 1, z, 2, 4, 1, Ink.AwnRed); Box(x + bx, y + 1, z + 15, 2, 4, 1, Ink.AwnRed); }
                        break;
                    case PropKind.Board:                                            // a poster board on two legs (State posters: the boards slice dresses the panel)
                        if (p.Commerce)                                             // the megacorp health ad: a magenta panel, a cyan cross
                        {
                            Box(x, y, z, w, 8, 1, Ink.Rail); Box(x, y, z + d - 1, w, 8, 1, Ink.Rail); Box(x, y + 8, z, w, 6, d, Ink.Magenta);
                            Box(x, y + 9, z + d / 2 - 1, 1, 4, 2, Ink.NeonCyan); Box(x, y + 10, z + d / 2 - 3, 1, 2, 6, Ink.NeonCyan);
                        }
                        else if (ax) { Box(x, y, z, 1, 8, 1, Ink.Rail); Box(x + w - 1, y, z, 1, 8, 1, Ink.Rail); Box(x, y + 8, z, w, 6, 1, Ink.Slate); }
                        else { Box(x, y, z, 1, 8, 1, Ink.Rail); Box(x, y, z + d - 1, 1, 8, 1, Ink.Rail); Box(x, y + 8, z, 1, 6, d, Ink.Slate); }
                        break;
                    case PropKind.Kiosk:
                        Box(x, y, z, w, 3, d, Ink.Slate); Box(x, y + 3, z, w, 1, d, Ink.Stone); Box(x + 1, y + 1, z, w - 2, 1, 1, Ink.WinCyan); break;
                    case PropKind.Barricade:                                        // grey concrete
                        Box(x, y, z, w, 3, d, Ink.Stone); break;
                    case PropKind.Van:
                        Box(x, y, z, w, 3, d, Ink.Cream); Box(x, y + 2, z, w, 1, d, Ink.Slate); break;
                    case PropKind.Ambulance:                                        // megacorp white with a cyan stripe
                        Box(x, y, z, w, 3, d, Ink.Cream); Box(x, y + 1, z, w, 1, d, Ink.WinCyan); break;
                    case PropKind.Patrol:                                           // a State patrol car with a red lamp
                        Box(x, y, z, w, 2, d, Ink.Slate); Box(x + w / 2, y + 2, z + d / 2, 1, 1, 1, Ink.AwnRed); break;
                    case PropKind.Planter:
                        Box(x, y, z, 6, 3, 6, Ink.Stone); Box(x + 1, y + 2, z + 1, 4, 1, 4, Ink.Garden); Ball(x + 3, y + 4, z + 3, 2, Ink.Tree); break;
                }
            }

            // Pockets keep only if MinPocketCells or more landing cells: standable on the podium, 9 m clear (4 m round), and a clear line at 4 m up to the zone's rim.
            void KeepGoodPockets()
            {
                if (v != 1) return;                                      // the landing cells are counted on the 1 m grid the sim plays on
                for (int i = Lv.Pockets.Count - 1; i >= 0; i--)
                {
                    var p = Lv.Pockets[i]; p.Cells = PocketCells(G, Lv.Extract, ExtractR, p, MinPocketCells);
                    if (p.Cells < MinPocketCells) Lv.Pockets.RemoveAt(i); else Lv.Pockets[i] = p;
                }
            }
        }

        /// <summary>A pocket's landing cells: within its radius, standable on its floor with Clear m of air 4 m round (a 9 m clear square), and a
        /// clear line 4 m over the floor from the cell to the zone's rim on the line to the point.</summary>
        public static int PocketCells(VoxelGrid g, int[] point, int zoneR, Pocket p, int stopAt = int.MaxValue)
        {
            int n = 0, fy = p.Y;   // the floor's top cell row (grid row = metre y; the floor at metre p.Y - 1 is row p.Y)
            for (int z = p.Z - p.R; z <= p.Z + p.R; z++)
                for (int x = p.X - p.R; x <= p.X + p.R; x++)
                {
                    if ((x - p.X) * (x - p.X) + (z - p.Z) * (z - p.Z) > p.R * p.R) continue;
                    bool ok = g.Get(x, fy, z) != 0;
                    for (int dz = -4; dz <= 4 && ok; dz++)
                        for (int dx = -4; dx <= 4 && ok; dx++)
                            for (int k = 1; k <= Clear && ok; k++) if (g.Get(x + dx, fy + k, z + dz) != 0) ok = false;
                    if (ok && SeesRim(g, x, fy + 4, z, point, zoneR) && ++n >= stopAt) return n;
                }
            return n;
        }

        // A straight line at grid row y from the cell's centre to the rim point toward the zone's centre: no solid cell on it (steps of 1/4 m).
        public static bool SeesRim(VoxelGrid g, int x, int y, int z, int[] point, int zoneR)
        {
            long dx = point[0] - x, dz = point[2] - z, l = 0; { long n2 = dx * dx + dz * dz; l = (long)Math.Sqrt(n2); while (l * l > n2) l--; }
            if (l <= zoneR) return true;
            long run = l - zoneR, steps = run * 4;
            for (long s = 0; s <= steps; s++)
            {
                // position in 1/1024 m: start at the cell's centre, move s/4 m toward the point
                long px = (2 * x + 1) * 512 + dx * s * 256 / l, pz = (2 * z + 1) * 512 + dz * s * 256 / l;
                if (g.Get((int)(px >> 10), y, (int)(pz >> 10)) != 0) return false;
            }
            return true;
        }

        // Mech walk test: breadth-first over standable cells, one metre up per step, any drop up to MaxDrop.
        // Standable by a walker: solid under the centre, Clear m of air above it, and across the whole 5 x 5 m footprint the air from
        // 1 m above the feet up (so a stair's next step can sit under the feet, but walls and awnings can't).
        // Returns the reached cells, indexed like the grid.
        public static bool[] Walkable(VoxelGrid g, int[] from)
        {
            int v = (int)g.VoxPerM, clear = Clear * v, foot = Foot * v, maxDrop = MaxDrop * v;
            var seen = new bool[g.W * g.H * g.D];
            bool Stand(int x, int y, int z)
            {
                if (g.Get(x, y - 1, z) == 0) return false;
                for (int k = 0; k < clear; k++) if (g.Get(x, y + k, z) != 0) return false;
                for (int dz = -foot; dz <= foot; dz++)
                    for (int dx = -foot; dx <= foot; dx++)
                        for (int k = v; k < clear; k++) if (g.Get(x + dx, y + k, z + dz) != 0) return false;
                return true;
            }
            var q = new Queue<(int, int, int)>();
            int sx = from[0] * v, sz = from[2] * v;
            for (int y = 1; y < g.H; y++) if (Stand(sx, y, sz)) { q.Enqueue((sx, y, sz)); seen[g.Index(sx, y, sz)] = true; break; }
            int[] dxs = { 1, -1, 0, 0 }, dzs = { 0, 0, 1, -1 };
            while (q.Count > 0)
            {
                var (x, y, z) = q.Dequeue();
                for (int k = 0; k < 4; k++)
                {
                    int nx = x + dxs[k], nz = z + dzs[k];
                    if (nx < 0 || nz < 0 || nx >= g.W || nz >= g.D) continue;
                    for (int ny = Math.Min(g.H - 1, y + v); ny >= Math.Max(1, y - maxDrop); ny--)
                    {
                        if (g.Get(nx, ny - 1, nz) == 0) continue;
                        if (Stand(nx, ny, nz)) { int i = g.Index(nx, ny, nz); if (!seen[i]) { seen[i] = true; q.Enqueue((nx, ny, nz)); } }
                        break;
                    }
                }
            }
            return seen;
        }

        // True if a reached cell stands within r metres (in x and z) of the point, at the point's height (+-1 m).
        public static bool Reaches(VoxelGrid g, bool[] seen, int[] p, int r = 2)
        {
            int v = (int)g.VoxPerM;
            for (int y = (p[1] - 1) * v + 1; y <= (p[1] + 1) * v + 1; y++)
                for (int z = (p[2] - r) * v; z <= (p[2] + r) * v; z++)
                    for (int x = (p[0] - r) * v; x <= (p[0] + r) * v; x++)
                        if (g.InBounds(x, y, z) && seen[g.Index(x, y, z)]) return true;
            return false;
        }
    }
}
