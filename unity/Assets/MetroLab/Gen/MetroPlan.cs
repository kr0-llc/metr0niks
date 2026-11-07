using System.Collections.Generic;
using Metr0niks.MetroLab.GenBase;

namespace Metr0niks.MetroLab
{
    // Open: paved ground between buildings (setbacks, gaps, plazas, yards, rubble lots); walkable, drawn as paving.
    public enum CellKind : byte { Lot = 0, Street = 1, Avenue = 2, Plaza = 3, Deck = 4, Park = 5, Open = 6 }
    public enum OpenKind : byte { Plaza, Parking, Freight, Rubble, Courtyard }
    public enum LotKind : byte { Filler, Tower, Wall, Ring, Dome, District }
    public enum MarkKind : byte { Insert, AvenueNear, AvenueFar, Projector, HoloRing, Deck, BrokenTop, BrokenFoot, Flyover }

    public struct Mark
    {
        public MarkKind Kind; public int X, Y, Z;
        public Mark(MarkKind k, int x, int y, int z) { Kind = k; X = x; Y = y; Z = z; }
    }

    // One building lot: its bounding rect in metres (cells may be cut away by areas), roof and look.
    public sealed class Lot
    {
        public int Id, X0, Z0, X1, Z1, Roof, Lit;
        public LotKind Kind;
        public byte Facade, Window, Base, Cap;
        public bool Setback, Neon;
        public Use Use; public Zone Zone; public bool Campus; public sbyte Shop = -1;   // building type (types on)
    }

    // The macro plan: the whole 1536 m city on 8 m cells, no voxels. One Rng(seed * 31 + 11) draws areas,
    // arterials, locals and lots in that order; each lot or area then details itself from Rng(seed * 1000003 + id).
    public sealed class MetroPlan
    {
        public const int DefaultSize = 1536, LegacySize = 1536, Cell = 8, HeightCap = 416, ChunkM = 64;   // DefaultSize: the size the old placement paths were written for
        public readonly int SizeX, SizeZ, NX, NZ, ChunksX, ChunksZ;   // city length (x) and width (z): metres, cells, chunks
        public readonly MetroSettings Settings;
        public const int Clear = 10, MaxStep = 4;   // macro walk: headroom and climb per 8 m cell
        public int ArterialW => Settings.ArtW;     // arterial and local street widths come from the settings (Legacy: 24 and 16)
        public int LocalW => Settings.LocalW;
        public int FrontageW => Settings.Mech != 0 ? System.Math.Max(40, Settings.ArtW) : 32;   // arterial under a highway
        public readonly List<(Area area, OpenKind kind)> OpenLots = new List<(Area, OpenKind)>();   // plazas, yards, rubble lots, courtyards
        public readonly List<(int x, int z)> Towers = new List<(int, int)>();
        public int HospitalBlocks;   // campus blocks reserved for hospitals
        public bool CoreCampus;   // a core block was made a campus for the Ministry
        public bool Scaled => Settings.Mech != 0 || Settings.Setback > 0 || Settings.FootGap > 0 || Settings.OpenSpace > 0;   // the new density rules are on
        public const byte RAvenue = 1, RWall = 2, RPlaza = 3, RRing = 4, RDome = 5, RInterchange = 6, RTail = 7, RDistrict = 8,
            RHighway = 9, RRail = 10, RSite = 11;

        public readonly int Seed;
        public int YMax = HeightCap;             // the tallest voxel layer a chunk holds (the Showcase raises it for the Crown)
        public ShowcaseInfo Gallery;             // non-null on Showcase Street's plan: its stops, owners and line ends
        public readonly byte[] Kind;
        public readonly int[] LotId;
        public readonly short[] Roof;
        public readonly byte[] Reserve;
        public readonly List<Lot> Lots = new List<Lot> { null };   // index = id
        public readonly List<int> ArtX = new List<int>(), ArtZ = new List<int>(), LocX = new List<int>(), LocZ = new List<int>();
        public readonly List<int> WideX = new List<int>(), WideZ = new List<int>();   // forced 32 m arterials (highway frontage)
        public readonly List<int> ElX = new List<int>();                               // forced 24 m arterial under Line 2
        public readonly Networks Net = new Networks();
        public readonly List<Box> Props = new List<Box>();                              // kiosks, vents, tram rails and masts
        public readonly List<(int x, int z)> Kiosks = new List<(int, int)>();
        public readonly List<MetroTube> Tubes = new List<MetroTube>();
        public readonly List<Area> TramLoops = new List<Area>();
        public Area Depot;                     // X1 == 0 when there is none
        public int JunctionStation = -1;       // the node where Lines 1 and 2 meet
        public readonly List<(int node, Run hall, int x)> Halls = new List<(int, Run, int)>();   // junction halls on Line 1
        public readonly List<(int node, Run hall, int x, bool plus)> LoopHalls = new List<(int, Run, int, bool)>();   // junction halls on the Loop line (Line 4)
        public byte[] Zones;                   // the zone map, one Zone per 128 m tile (null when types are off)
        public readonly List<Site> Sites = new List<Site>();
        public readonly List<List<int>> Patches = new List<List<int>>();   // slum patches, as tile indices
        public readonly List<Area> Squares = new List<Area>();             // slum market squares
        public readonly HashSet<int> SquaredTiles = new HashSet<int>();
        public readonly HashSet<int> Alleys = new HashSet<int>();          // alley cells
        public readonly List<(int x, int z)> HospitalRamps = new List<(int, int)>(), Spires = new List<(int, int)>();
        int blockIndex;
        public bool SlumShort;   // the slum share could not be met within 600 m of the plaza
        public readonly List<Box> Boxes = new List<Box>();
        public readonly List<Disc> Discs = new List<Disc>();
        public readonly List<Dome> Domes = new List<Dome>();
        public readonly List<Mark> Marks = new List<Mark>();
        public readonly List<District> Districts = new List<District>();
        public Avenue Avenue; public Plaza Plaza; public Interchange Interchange;   // the first interchange
        public readonly List<Interchange> Interchanges = new List<Interchange>();   // one per 3072 m of length
        public int InsertX, InsertZ;
        public int PrunedStreets;   // street cells the insertion flood could not reach, turned into pocket parks

        // Nav nodes, CSR by cell: the walkable layers (metres) of cell i are NodeY[NodeStart[i] .. NodeStart[i + 1]).
        public int[] NodeStart; public short[] NodeY;
        public int NodeCount => NodeY.Length;

        public int CellIndex(int x, int z) => (z / Cell) * NX + x / Cell;
        public int Cells => NX * NZ;

        // The interchange whose square holds metres (x, z), or null.
        public Interchange InterchangeAt(int x, int z)
        {
            if (Settings.Interchange == 0) return null;
            foreach (var ic in Interchanges) if (ic.Contains(x, z)) return ic;
            return null;
        }

        // The zone of the 128 m tile under metres (x, z); None when there is no zone map.
        public Zone ZoneAt(int x, int z)
        {
            if (Zones == null || !InCity(x, z)) return Zone.None;
            return (Zone)Zones[(z / MetroZones.Tile) * MetroZones.TilesX(this) + x / MetroZones.Tile];
        }
        public bool InCity(int x, int z) => x >= 0 && z >= 0 && x < SizeX && z < SizeZ;

        MetroPlan(MetroSettings s)
        {
            Settings = s; Seed = s.Seed; SizeX = s.Length; SizeZ = s.Width; NX = SizeX / Cell; NZ = SizeZ / Cell;
            ChunksX = SizeX / ChunkM; ChunksZ = SizeZ / ChunkM;
            Kind = new byte[NX * NZ]; LotId = new int[NX * NZ]; Roof = new short[NX * NZ]; Reserve = new byte[NX * NZ];
        }

        // A plan with nothing in it, for a hand-laid level (Showcase Street). Skips Clamped(): the plot is 1024 m wide and the knob floor is 1280.
        internal static MetroPlan Blank(MetroSettings settings) => new MetroPlan(settings);

        // Today's plan (Legacy settings).
        public static MetroPlan Generate(int seed) => Generate(MetroSettings.Legacy(seed));

        public static MetroPlan Generate(MetroSettings settings)
        {
            var p = new MetroPlan(settings.Clamped());
            int seed = p.Seed;
            var rng = new Rng(unchecked(seed * 31 + 11));
            MetroAreas.Place(p, ref rng);
            MetroNetworks.Highways(p);
            MetroRail.Plan(p);
            MetroBuildings.Sites(p);   // before the old labs' district sites, so the big campuses fit at 1536 m
            MetroDistricts.Place(p, ref rng);
            p.PlaceArterials(ref rng);
            p.PlaceLocals(ref rng);
            p.PaintStreets();
            p.PruneStreets();
            MetroNetworks.Ramps(p);
            MetroRail.Stations(p);
            MetroRail.Metro(p);
            MetroZones.Build(p);
            MetroRail.Trams(p);
            p.PlaceLots(ref rng);
            MetroBuildings.Types(p);
            MetroBuildings.Ramps(p);
            MetroRail.CapRoofs(p);
            MetroAreas.Detail(p);
            MetroNetworks.Build(p);
            MetroRail.Detail(p);
            MetroBuildings.Draw(p);
            MetroBuildings.OpenProps(p);
            if (p.Scaled) p.OpenLeftovers();
            p.Marks.Insert(0, new Mark(MarkKind.Insert, p.InsertX, 0, p.InsertZ));
            p.BuildNav();
            p.BuildBuckets();
            return p;
        }

        // ---- streets ----

        void PlaceArterials(ref Rng rng)
        {
            Lines(ref rng, ArtX, SizeX); Lines(ref rng, ArtZ, SizeZ);
            var fx = new List<int>(WideX); fx.AddRange(ElX);
            Force(ArtX, fx); Force(ArtZ, WideZ);
        }

        // Highway frontage goes into the arterial list; generated lines within 96 m of it are dropped.
        static void Force(List<int> art, List<int> wide)
        {
            if (wide.Count == 0) return;
            art.RemoveAll(a => wide.Exists(w => System.Math.Abs(a - w) < 96));
            foreach (int w in wide) if (!art.Contains(w)) art.Add(w);
            art.Sort();
        }

        // Width of the arterial starting at `at` (x-lines when xLine): wider under a highway (32, or 40 with Mech), else ArtW.
        public int ArtW(int at, bool xLine) => (xLine ? WideX : WideZ).Contains(at) ? FrontageW : ArterialW;

        void Lines(ref Rng rng, List<int> o, int Size)
        {
            int lo = Settings.ArtMin, n = (Settings.ArtMax - lo) / 8 + 1;
            for (int p = 64 + 8 * rng.Range(0, 9); p + ArterialW <= Size - 32; p += lo + 8 * rng.Range(0, n)) o.Add(p);
        }

        // Locals cut every strip between arterials (and the city edge) down to blocks of at most BlockMax (96) m.
        void PlaceLocals(ref Rng rng)
        {
            Locals(ref rng, ArtX, LocX, true); Locals(ref rng, ArtZ, LocZ, false);
        }

        void Locals(ref Rng rng, List<int> art, List<int> o, bool xLine)
        {
            int s0 = 0, max = Settings.BlockMax;
            // Legacy blocks may be as short as 24 m; with Mech scale a block is at least two thirds of the maximum
            int minB = Settings.Mech != 0 ? System.Math.Max(24, max * 2 / 3 / 8 * 8) : 24;
            for (int k = 0; k <= art.Count; k++)
            {
                int s1 = k < art.Count ? art[k] : (xLine ? SizeX : SizeZ);
                while (s1 - s0 > max)
                {
                    int b = s1 - s0, hi = System.Math.Min(max, b - minB - LocalW);
                    int lo = Settings.Mech != 0 ? System.Math.Max(minB, (b - LocalW - max + 7) / 8 * 8) : minB;   // leave a remainder that fits
                    if (hi < lo) break;   // too short to cut into two blocks of the minimum: one long block
                    int a = lo + 8 * rng.Range(0, (hi - lo) / 8 + 1);
                    o.Add(s0 + a); s0 += a + LocalW;
                }
                if (k < art.Count) s0 = art[k] + ArtW(art[k], xLine);
            }
        }

        void PaintStreets()
        {
            // arterials: x-lines cut the avenue walls and the plaza ring; z-lines run along the avenue, so only the ring
            foreach (int x in ArtX) PaintLine(x, ArtW(x, true), true, true);
            foreach (int z in ArtZ) PaintLine(z, ArtW(z, false), false, true);
            foreach (int x in LocX) PaintLine(x, LocalW, true, false);
            foreach (int z in LocZ) PaintLine(z, LocalW, false, false);
        }

        void PaintLine(int at, int w, bool alongZ, bool arterial)
        {
            for (int c = at / Cell; c < (at + w) / Cell; c++)
                for (int k = 0; k < (alongZ ? NZ : NX); k++)
                {
                    int i = alongZ ? k * NX + c : c * NX + k;
                    byte r = Reserve[i];
                    bool ok = r == 0 || r == RTail || r == RHighway || r == RRail || (arterial && (r == RRing || (r == RWall && alongZ)));
                    if (ok) Kind[i] = (byte)CellKind.Street;
                }
        }

        // Flood the ground from the insertion street; street cells it cannot reach become pocket parks.
        void PruneStreets()
        {
            InsertX = -1;
            foreach (int z in ArtZ)
            {
                foreach (int x in ArtX)
                    if (Kind[CellIndex(x + 8, z + 8)] == (byte)CellKind.Street && Reserve[CellIndex(x + 8, z + 8)] != RSite) { InsertX = x + 12; InsertZ = z + 12; break; }
                if (InsertX >= 0) break;
            }
            if (InsertX < 0) { InsertX = ArtX[0] + 12; InsertZ = ArtZ[0] + 12; }
            var seen = new bool[NX * NZ];
            var q = new Queue<int>();
            int s = CellIndex(InsertX, InsertZ); seen[s] = true; q.Enqueue(s);
            while (q.Count > 0)
            {
                int i = q.Dequeue(), cx = i % NX, cz = i / NX;
                for (int d = 0; d < 4; d++)
                {
                    int nx = cx + (d == 0 ? 1 : d == 1 ? -1 : 0), nz = cz + (d == 2 ? 1 : d == 3 ? -1 : 0);
                    if (nx < 0 || nz < 0 || nx >= NX || nz >= NZ) continue;
                    int j = nz * NX + nx;
                    if (seen[j] || Kind[j] == (byte)CellKind.Lot) continue;
                    seen[j] = true; q.Enqueue(j);
                }
            }
            for (int i = 0; i < NX * NZ; i++)
                if (Kind[i] == (byte)CellKind.Street && !seen[i]) { Kind[i] = (byte)CellKind.Park; PrunedStreets++; }
        }

        // ---- lots ----

        void PlaceLots(ref Rng rng)
        {
            // domes
            for (int d = 0; d < Domes.Count; d++)
            {
                var dm = Domes[d];
                var lot = NewLot(LotKind.Dome, dm.CX - dm.R, dm.CZ - dm.R, dm.CX + dm.R, dm.CZ + dm.R, dm.R);
                dm.LotId = lot.Id; Domes[d] = dm;
                for (int i = 0; i < NX * NZ; i++) if (Reserve[i] == RDome) Claim(i, lot);
            }
            // district sites: one lot each, filled by the old labs' generators
            for (int k = 0; k < Districts.Count; k++)
            {
                var d = Districts[k];
                var lot = NewLot(LotKind.District, d.X0, d.Z0, d.X1, d.Z1, 0);
                d.LotId = lot.Id; Districts[k] = d;
                for (int cz = d.Z0 / 8; cz < d.Z1 / 8; cz++)
                    for (int cx = d.X0 / 8; cx < d.X1 / 8; cx++) Claim(cz * NX + cx, lot);
            }
            // avenue walls: continuous lots between cross streets, 200..400 m
            var av = Avenue;
            if (Settings.Avenue != 0)
            foreach (int zRow in new[] { av.Z0 - 8, av.Z1 })
            {
                int zLo = zRow < av.Z0 ? av.Z0 - Avenue.WallDepth : av.Z1, zHi = zLo + Avenue.WallDepth;
                int x = av.X0;
                while (x < av.X1)
                {
                    if (Kind[CellIndex(x, zRow)] != (byte)CellKind.Lot) { x += 8; continue; }
                    int w = 32 + 8 * rng.Range(0, 5), end = x;
                    while (end < av.X1 && end < x + w && Kind[CellIndex(end, zRow)] == (byte)CellKind.Lot) end += 8;
                    var lot = NewLot(LotKind.Wall, x, zLo, end, zHi, 200 + 8 * rng.Range(0, 26));
                    for (int cz = zLo / 8; cz < zHi / 8; cz++)
                        for (int cx = x / 8; cx < end / 8; cx++)
                        {
                            int i = cz * NX + cx;
                            if (Reserve[i] == RWall && Kind[i] == (byte)CellKind.Lot) Claim(i, lot);
                        }
                    x = end;
                }
            }
            // filler blocks between the street lines
            var bx = Blocks(ArtX, LocX, true); var bz = Blocks(ArtZ, LocZ, false);
            for (int k = 0; k + 1 < bz.Count; k += 2)
                for (int m = 0; m + 1 < bx.Count; m += 2)
                    FillBlock(ref rng, bx[m], bz[k], bx[m + 1], bz[k + 1]);
        }

        // The open intervals between street lines, as [start, end) pairs.
        List<int> Blocks(List<int> art, List<int> loc, bool xLine)
        {
            var lines = new List<(int a, int w)>();
            foreach (int a in art) lines.Add((a, ArtW(a, xLine)));
            foreach (int a in loc) lines.Add((a, LocalW));
            lines.Sort((p, q) => p.a.CompareTo(q.a));
            var o = new List<int>(); int s = 0;
            foreach (var l in lines) { if (l.a > s) { o.Add(s); o.Add(l.a); } s = l.a + l.w; }
            int size = xLine ? SizeX : SizeZ;
            if (s < size) { o.Add(s); o.Add(size); }
            return o;
        }

        public bool Free(int i) => Kind[i] == (byte)CellKind.Lot && LotId[i] == 0 && (Reserve[i] == 0 || Reserve[i] == RRing || Reserve[i] == RRail);

        void FillBlock(ref Rng rng, int x0, int z0, int x1, int z1)
        {
            bool any = false, allFree = true;
            for (int cz = z0 / 8; cz < z1 / 8; cz++)
                for (int cx = x0 / 8; cx < x1 / 8; cx++)
                {
                    int i = cz * NX + cx;
                    if (Free(i)) any = true;
                    if (Reserve[i] != 0 || Kind[i] != (byte)CellKind.Lot) allFree = false;
                }
            if (!any) return;
            var st = Settings;
            if (st.Types != 0 && Scaled && SplitAtSlum(ref rng, x0, z0, x1, z1)) return;
            if (st.Types != 0 && MetroBuildings.Block(this, blockIndex++, x0, z0, x1, z1, allFree)) return;   // a campus or a slum block
            if (allFree && rng.Range(0, 100) < st.ParkChance)
            {
                for (int cz = z0 / 8; cz < z1 / 8; cz++)
                    for (int cx = x0 / 8; cx < x1 / 8; cx++) Kind[cz * NX + cx] = (byte)CellKind.Park;
                return;
            }
            bool alongX = x1 - x0 >= z1 - z0;
            int len = alongX ? x1 - x0 : z1 - z0, dep = alongX ? z1 - z0 : x1 - x0;
            bool scaled = st.Mech != 0 || st.Setback > 0 || st.FootGap > 0 || st.OpenSpace > 0;   // the new density rules (Legacy has none)
            int rows = (scaled ? dep >= 96 : dep > 56) ? 2 : 1, half = dep / 16 * 8;
            for (int r = 0; r < rows; r++)
            {
                int d0 = r == 0 ? 0 : half, d1 = rows == 1 ? dep : r == 0 ? half : dep;
                for (int s = 0; s < len;)
                {
                    int w = st.LotMin + 8 * rng.Range(0, (st.LotMax - st.LotMin) / 8 + 1);
                    if (len - s - w < st.LotMin) w = len - s;
                    int lx0 = alongX ? x0 + s : x0 + d0, lz0 = alongX ? z0 + d0 : z0 + s;
                    int lx1 = alongX ? x0 + s + w : x0 + d1, lz1 = alongX ? z0 + d1 : z0 + s + w;
                    bool first = s == 0; s += w; bool last = s >= len;
                    // the building's footprint inside the lot rect: setback from the street on block edges, building gap
                    // toward the next lot along the strip and toward the other row (Legacy: the whole rect)
                    int fx0 = lx0, fz0 = lz0, fx1 = lx1, fz1 = lz1;
                    if (scaled)
                    {
                        int sLo = first ? st.Setback : 0, sHi = last ? st.Setback : st.FootGap;
                        int aLo = r == 0 ? st.Setback : 0, aHi = r == rows - 1 ? st.Setback : st.FootGap;
                        if (alongX) { fx0 += sLo; fx1 -= sHi; fz0 += aLo; fz1 -= aHi; } else { fz0 += sLo; fz1 -= sHi; fx0 += aLo; fx1 -= aHi; }
                    }
                    bool has = false, ring = false;
                    for (int cz = lz0 / 8; cz < lz1 / 8; cz++)
                        for (int cx = lx0 / 8; cx < lx1 / 8; cx++)
                        {
                            int i = cz * NX + cx;
                            if (Free(i)) { has = true; ring |= Reserve[i] == RRing; }
                        }
                    if (!has) continue;
                    int roof; LotKind kind;
                    if (ring) { roof = 160 + 8 * rng.Range(0, 21); kind = LotKind.Ring; }
                    else if (rng.Range(0, 100) < st.TowerChance && TowerFits((lx0 + lx1) / 2, (lz0 + lz1) / 2)) { roof = 200 + 8 * rng.Range(0, 16); kind = LotKind.Tower; }
                    else
                    {
                        int cheb = System.Math.Max(System.Math.Abs((lx0 + lx1) / 2 - SizeX / 2), System.Math.Abs((lz0 + lz1) / 2 - SizeZ / 2) * SizeX / SizeZ);
                        int hi = FillerCap(cheb);
                        roof = 24 + 8 * rng.Range(0, (hi - 24) / 8 + 1); kind = LotKind.Filler;
                    }
                    if (scaled && (fx1 - fx0 < 16 || fz1 - fz0 < 16 || (kind == LotKind.Filler && st.OpenSpace > 0 && Hash(lx0, lz0, Seed) % 100 < (uint)st.OpenSpace)))
                    {
                        MakeOpen(lx0, lz0, lx1, lz1);   // left empty: a plaza, yard, rubble lot or courtyard for a fight
                        continue;
                    }
                    var lot = NewLot(kind, fx0, fz0, fx1, fz1, roof);   // the lot record is the footprint
                    if (kind == LotKind.Tower) Towers.Add(((fx0 + fx1) / 2, (fz0 + fz1) / 2));
                    for (int cz = lz0 / 8; cz < lz1 / 8; cz++)
                        for (int cx = lx0 / 8; cx < lx1 / 8; cx++)
                        {
                            int i = cz * NX + cx;
                            if (!Free(i)) continue;
                            if (cx * 8 + 4 >= fx0 && cx * 8 + 4 < fx1 && cz * 8 + 4 >= fz0 && cz * 8 + 4 < fz1) Claim(i, lot);   // by cell centre: frontage streets sit 4 m off the grid
                            else if (scaled) Kind[i] = (byte)CellKind.Open;   // setback and gap
                        }
                }
            }
        }

        // A big block that straddles a slum tile edge is cut there (no street between): the slum part fills as a slum block,
        // the rest as an ordinary one, so every slum tile gets its own lots, alleys and square.
        bool SplitAtSlum(ref Rng rng, int x0, int z0, int x1, int z1)
        {
            if (Zones == null) return false;
            const int T = MetroZones.Tile; int tx = MetroZones.TilesX(this), tz = MetroZones.TilesZ(this);
            bool Slum(int i, int j) => i >= 0 && j >= 0 && i < tx && j < tz && Zones[j * tx + i] == (byte)Zone.Slum;
            for (int bx = (x0 / T + 1) * T; bx < x1; bx += T)
            {
                if (bx - x0 < 32 || x1 - bx < 32) continue;
                bool diff = false;
                for (int j = z0 / T; j <= (z1 - 1) / T; j++) diff |= Slum(bx / T - 1, j) != Slum(bx / T, j);
                if (!diff) continue;
                FillBlock(ref rng, x0, z0, bx, z1); FillBlock(ref rng, bx, z0, x1, z1);
                return true;
            }
            for (int bz = (z0 / T + 1) * T; bz < z1; bz += T)
            {
                if (bz - z0 < 32 || z1 - bz < 32) continue;
                bool diff = false;
                for (int i = x0 / T; i <= (x1 - 1) / T; i++) diff |= Slum(i, bz / T - 1) != Slum(i, bz / T);
                if (!diff) continue;
                FillBlock(ref rng, x0, z0, x1, bz); FillBlock(ref rng, x0, bz, x1, z1);
                return true;
            }
            return false;
        }

        // Lot cells nothing claimed (and nothing reserved) are ground, so a mech can walk them.
        void OpenLeftovers()
        {
            for (int i = 0; i < NX * NZ; i++)
                if (Kind[i] == (byte)CellKind.Lot && LotId[i] == 0 && Reserve[i] == 0) Kind[i] = (byte)CellKind.Open;
        }

        // The lot rect of a tower must stay TowerGap from every tower already placed (Chebyshev, centre to centre).
        bool TowerFits(int cx, int cz)
        {
            int gap = Settings.TowerGap; if (gap == 0) return true;
            foreach (var t in Towers) if (System.Math.Max(System.Math.Abs(t.x - cx), System.Math.Abs(t.z - cz)) < gap) return false;
            return true;
        }

        static uint Hash(int a, int b, int c)
        {
            unchecked
            {
                uint h = (uint)(a * 73856093) ^ (uint)(b * 19349663) ^ (uint)(c * 83492791);
                h ^= h >> 15; h *= 0x2C1B3C6DU; h ^= h >> 12; h *= 0x297A2D39U; h ^= h >> 15;
                return h;
            }
        }

        // An open lot: the whole lot rect (building, setback and gap) stays ground; the flavour comes from a hash.
        void MakeOpen(int x0, int z0, int x1, int z1)
        {
            var kind = (OpenKind)(Hash(z0, x0, Seed + 7) % 5);
            bool any = false;
            for (int cz = z0 / 8; cz < z1 / 8; cz++)
                for (int cx = x0 / 8; cx < x1 / 8; cx++)
                {
                    int i = cz * NX + cx;
                    if (!Free(i)) continue;
                    Kind[i] = (byte)(kind == OpenKind.Courtyard ? CellKind.Park : CellKind.Open); any = true;
                }
            if (any) OpenLots.Add((new Area(x0, z0, x1, z1), kind));
        }

        // The filler height cap at Chebyshev distance cheb from the city centre: core cap falling to the edge cap,
        // linear (legacy: 160 - 96 * cheb / half) or steep (quadratic, falls fast near the core).
        int FillerCap(int cheb)
        {
            int half = SizeX / 2, core = Settings.CoreCap, edge = Settings.EdgeCap;
            cheb = System.Math.Min(cheb, half);
            if (Settings.Steep == 0) return core - (core - edge) * cheb / half;
            long u = half - cheb;
            return edge + (int)((core - edge) * u * u / ((long)half * half));
        }

        static readonly byte[] Facades = { Ink.Cream, Ink.Stone, Ink.Indigo, Ink.Slate, Ink.Cream, Ink.Ochre, Ink.Indigo, Ink.Stone };
        static readonly byte[] Windows = { Ink.WinWarm, Ink.WinCyan, Ink.WinWarm, Ink.Glass };
        static readonly byte[] Bases = { Ink.Podium, Ink.AwnRed, Ink.AwnTeal, Ink.Stone, Ink.Podium };

        public Lot NewLot(LotKind kind, int x0, int z0, int x1, int z1, int roof)
        {
            var lot = new Lot { Id = Lots.Count, Kind = kind, X0 = x0, Z0 = z0, X1 = x1, Z1 = z1, Roof = System.Math.Min(roof, HeightCap) };
            var r = new Rng(unchecked(Seed * 1000003 + lot.Id));   // the lot's own look
            lot.Facade = Facades[r.Range(0, Facades.Length)];
            lot.Window = Windows[r.Range(0, Windows.Length)];
            lot.Base = Bases[r.Range(0, Bases.Length)];
            lot.Cap = r.Range(0, 3) == 0 ? Ink.Rust : Ink.Slate;
            lot.Lit = 15 + r.Range(0, 40);
            lot.Neon = r.Range(0, 100) < Settings.Neon;
            lot.Setback = kind == LotKind.Wall || (lot.Roof >= 120 && x1 - x0 >= 32 && z1 - z0 >= 32);
            Lots.Add(lot);
            return lot;
        }

        public void Claim(int i, Lot lot) { LotId[i] = lot.Id; Roof[i] = (short)lot.Roof; Kind[i] = (byte)CellKind.Lot; }

        // ---- boxes and discs bucketed per 512 m tile, once per plan ----

        public const int BucketM = 512;
        int bucketsX, bucketsZ; List<int>[] boxBucket, discBucket;

        public void BuildBuckets()
        {
            bucketsX = (SizeX + BucketM - 1) / BucketM; bucketsZ = (SizeZ + BucketM - 1) / BucketM;
            boxBucket = new List<int>[bucketsX * bucketsZ]; discBucket = new List<int>[bucketsX * bucketsZ];
            for (int k = 0; k < boxBucket.Length; k++) { boxBucket[k] = new List<int>(); discBucket[k] = new List<int>(); }
            for (int k = 0; k < Boxes.Count; k++) { var b = Boxes[k]; Bucket(boxBucket, k, b.X0, b.Z0, b.X1, b.Z1); }
            for (int k = 0; k < Discs.Count; k++) { var d = Discs[k]; Bucket(discBucket, k, d.CX - d.R1, d.CZ - d.R1, d.CX + d.R1, d.CZ + d.R1); }
        }

        void Bucket(List<int>[] where, int index, int x0, int z0, int x1, int z1)
        {
            if (x1 <= x0 || z1 <= z0) return;
            int tx0 = System.Math.Max(0, x0 / BucketM), tx1 = System.Math.Min(bucketsX - 1, (x1 - 1) / BucketM);
            int tz0 = System.Math.Max(0, z0 / BucketM), tz1 = System.Math.Min(bucketsZ - 1, (z1 - 1) / BucketM);

            for (int tz = tz0; tz <= tz1; tz++) for (int tx = tx0; tx <= tx1; tx++) where[tz * bucketsX + tx].Add(index);
        }

        // Indices (ascending, so draw order is kept) of the boxes or discs that can touch the rect [x0, x1) x [z0, z1).
        public void BoxesIn(int x0, int z0, int x1, int z1, List<int> o) => Gather(boxBucket, Boxes.Count, x0, z0, x1, z1, o);
        public void DiscsIn(int x0, int z0, int x1, int z1, List<int> o) => Gather(discBucket, Discs.Count, x0, z0, x1, z1, o);

        void Gather(List<int>[] from, int count, int x0, int z0, int x1, int z1, List<int> o)
        {
            o.Clear();
            if (from == null) { for (int k = 0; k < count; k++) o.Add(k); return; }
            int tx0 = System.Math.Max(0, x0 / BucketM), tx1 = System.Math.Min(bucketsX - 1, (x1 - 1) / BucketM);
            int tz0 = System.Math.Max(0, z0 / BucketM), tz1 = System.Math.Min(bucketsZ - 1, (z1 - 1) / BucketM);
            int tiles = 0;
            for (int tz = tz0; tz <= tz1; tz++) for (int tx = tx0; tx <= tx1; tx++) { o.AddRange(from[tz * bucketsX + tx]); tiles++; }
            if (tiles > 1) { o.Sort(); int w = 0; for (int k = 0; k < o.Count; k++) if (k == 0 || o[k] != o[k - 1]) o[w++] = o[k]; o.RemoveRange(w, o.Count - w); }
        }

        // ---- macro nav ----

        internal void BuildNav()
        {
            var blocks = new List<Span>[NX * NZ];
            var decks = new List<int>[NX * NZ];   // deck tops (Nav boxes) over each cell
            void Block(int i, int y0, int y1) { (blocks[i] ??= new List<Span>()).Add(new Span(y0, y1, 0)); }
            foreach (var b in Boxes)
            {
                if (!b.Macro || b.Y1 <= 0) continue;
                for (int cz = System.Math.Max(0, b.Z0 / 8 - 1); cz < NZ && cz * 8 < b.Z1; cz++)
                {
                    int z = cz * 8 + 4; if (z < b.Z0 || z >= b.Z1) continue;
                    for (int cx = System.Math.Max(0, b.X0 / 8 - 1); cx < NX && cx * 8 < b.X1; cx++)
                    {
                        int x = cx * 8 + 4; if (x < b.X0 || x >= b.X1) continue;
                        Block(cz * NX + cx, b.Y0, b.Y1);
                        if (b.Nav) (decks[cz * NX + cx] ??= new List<int>()).Add(b.Y1);
                    }
                }
            }
            foreach (var d in Discs)
            {
                if (!d.Macro || d.Y1 <= 0) continue;
                for (int cz = (d.CZ - d.R1) / 8; cz <= (d.CZ + d.R1) / 8; cz++)
                    for (int cx = (d.CX - d.R1) / 8; cx <= (d.CX + d.R1) / 8; cx++)
                    {
                        if (cx < 0 || cz < 0 || cx >= NX || cz >= NZ) continue;
                        long dx = cx * 8 + 4 - d.CX, dz = cz * 8 + 4 - d.CZ, r2 = dx * dx + dz * dz;
                        if (r2 >= (long)d.R0 * d.R0 && r2 < (long)d.R1 * d.R1) Block(cz * NX + cx, d.Y0, d.Y1);
                    }
            }
            NodeStart = new int[NX * NZ + 1];
            var ys = new List<short>();
            var spans = new List<Span>();
            var cand = new List<int>();
            for (int i = 0; i < NX * NZ; i++)
            {
                NodeStart[i] = ys.Count;
                bool lot = Kind[i] == (byte)CellKind.Lot;
                if (lot && decks[i] == null) continue;
                int x = (i % NX) * 8 + 4, z = (i / NX) * 8 + 4;
                spans.Clear(); cand.Clear();
                if (Kind[i] == (byte)CellKind.Deck) InterchangeAt(x, z)?.Spans(2 * x, 2 * z, spans);
                if (!lot) cand.Add(0);
                else spans.Add(new Span(0, System.Math.Max((int)Roof[i], 1), 0));   // a deck over a building: only its top
                foreach (var s in spans) cand.Add(s.Top);
                if (decks[i] != null) cand.AddRange(decks[i]);
                if (blocks[i] != null) spans.AddRange(blocks[i]);
                cand.Sort();
                int last = -1;
                foreach (int y in cand)
                {
                    if (y == last) continue;
                    bool ok = true;
                    foreach (var s in spans) if (s.Bottom < y + Clear && s.Top > y) { ok = false; break; }
                    if (ok) { ys.Add((short)y); last = y; }
                }
            }
            NodeStart[NX * NZ] = ys.Count;
            NodeY = ys.ToArray();
        }

        // The node of cell (x, z) metres at height y, or -1.
        public int NodeAt(int x, int z, int y)
        {
            if (!InCity(x, z)) return -1;
            int i = CellIndex(x, z);
            for (int k = NodeStart[i]; k < NodeStart[i + 1]; k++) if (NodeY[k] == y) return k;
            return -1;
        }

        // ---- hash ----

        public ulong PlanHash()
        {
            ulong h = 1469598103934665603UL;
            void Mix(int v) { unchecked { h ^= (uint)v; h *= 1099511628211UL; } }
            Mix(SizeX); Mix(NX); Mix(HeightCap);
            for (int i = 0; i < NX * NZ; i++) { Mix(Kind[i]); Mix(LotId[i]); Mix(Roof[i]); }
            var av = Avenue; Mix(av.X0); Mix(av.Z0); Mix(av.X1); Mix(av.Z1); Mix(av.Dir);
            Mix(Plaza.CX); Mix(Plaza.CZ);
            var ic = Interchange; Mix(ic.X0); Mix(ic.Z0); Mix(ic.S); Mix(ic.L);
            foreach (var d in Domes) { Mix(d.CX); Mix(d.CZ); Mix(d.R); }
            foreach (var b in Boxes) { Mix(b.X0); Mix(b.Y0); Mix(b.Z0); Mix(b.X1); Mix(b.Y1); Mix(b.Z1); Mix(b.Colour); }
            foreach (var d in Discs) { Mix(d.CX); Mix(d.CZ); Mix(d.R0); Mix(d.R1); Mix(d.Y0); Mix(d.Y1); Mix(d.Colour); }
            foreach (var d in Districts) { Mix((int)d.Kind); Mix((int)d.Concept); Mix(d.X0); Mix(d.Z0); Mix(d.Size); Mix(d.SourceSeed); }
            foreach (var m in Marks) { Mix((int)m.Kind); Mix(m.X); Mix(m.Y); Mix(m.Z); }
            if (!Settings.IsLegacy)   // new settings mix in only when they differ from Legacy, so today's goldens hold
            {
                for (int i = 0; i < MetroSettings.Fields.Length; i++) Mix(Settings.Get(i));
                foreach (var l in Lots) if (l != null) Mix((int)l.Use);
                foreach (var n in Net.Nodes) { Mix((int)n.Kind); Mix(n.X); Mix(n.Y); Mix(n.Z); }
                foreach (var (a, b) in Net.Edges()) { Mix(a); Mix(b); }
                if (Zones != null) foreach (byte z in Zones) Mix(z);
                foreach (var s in Sites) { Mix((int)s.Kind); Mix(s.X0); Mix(s.Z0); Mix(s.X1); Mix(s.Z1); }
                foreach (var (a, k) in OpenLots) { Mix(a.X0); Mix(a.Z0); Mix((int)k); }
            }
            return h;
        }
    }
}
