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
        public int Building;              // KitPlanResult.Buildings index (halls in FoundryLevel.Halls order, the shed last)
        public int Face, U, W, Y, Hgt;    // U: metres along the face from its start
        public int X, Z, Depth;
        public byte Mass, Trim, Tone;     // ink roles (Hardlight.Gen.Ink bytes) and the trim tone step 0..2
        public byte Wrap;                 // 1: the low end turns the corner (or is a roof piece's end at the wall), 2: the high end
        public bool Lit;                  // a window bay whose pane is lit (about one bay in six, from the seed)
        public bool Flat;                 // K10: it faces a guarded cell under 12 m, so it draws as the flat skin (no relief)
        public int[] Cells;               // grid indices of sampled voxels behind it: the view asks the district which chunks own them
    }

    public struct KitBuildingInfo
    {
        public Rect2 Rect; public KitBuilding Kind;
        public int Height, Mid, Top;      // wall height; middle floors; the top band (4 to 7 m, it absorbs the remainder)
        public int Tone, BandPct, Doors;  // the variation draws: trim tone 0..2, furnace band share of the bays (60, 80, 100), doors placed
    }

    public sealed class KitPlanResult
    {
        public readonly List<KitInstance> Instances = new List<KitInstance>();
        public readonly List<KitBuildingInfo> Buildings = new List<KitBuildingInfo>();
        public int Skipped;               // slots left bare because the wall behind is not whole or something stands against it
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
                U(i.X); U(i.Z); U(i.Depth); U(i.Mass); U(i.Trim); U(i.Tone); U(i.Wrap); U(i.Flat ? 1 : 0); U(i.Lit ? 1 : 0);
                if (i.Cells != null) foreach (int c in i.Cells) U(c);
            }
            U(Skipped);
            return h;
        }
    }

    // Which kit piece goes where on the Foundry Belt's halls and flank shed (slice 1 of the kit plan). Pure and engine-free: it reads the
    // layout FoundryGen drew and its grid, writes no voxel, and draws from its own SplitMix64 stream per building (the seed folded with a
    // constant), never the sim's, so the kit on or off gives the same sim hash (K3) and one seed gives one kit (K5).
    public static class KitPlan
    {
        public const int North = 0, East = 1, South = 2, West = 3, Roof = 4;
        // A wall face's frame on the ground plane: the way it runs and the way it looks. Each is the north face turned a quarter (no mirror).
        public static readonly int[] AlongX = { 1, 0, -1, 0, 1 }, AlongZ = { 0, -1, 0, 1, 0 }, OutX = { 0, 1, 0, -1, 0 }, OutZ = { 1, 0, -1, 0, 1 };
        const int SeedFold = 486187739, SeedAdd = 0x4B17, BuildingFold = 7919;
        public const int PlatedPct = 25, DoorGap = 3, LitPct = 16;   // LitPct: the share of window bays that glow, the voxel facade's 16 % of cells (HlInkLit step(0.84))

        // A seeded 0..99 for one window bay: its own hash, so it draws nothing from a building's stream.
        static int LitRoll(int seed, int building, int face, int bay, int floor)
        {
            unchecked
            {
                uint h = (uint)seed * 2654435761u ^ (uint)(building + 1) * 40503u ^ (uint)(face + 1) * 668265263u ^ (uint)(bay + 1) * 374761393u ^ (uint)(floor + 1) * 2246822519u;
                h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16;
                return (int)(h % 100u);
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
        public static bool Floors(int h, out int mid, out int top)
        {
            mid = 0; top = 0;
            if (h < KitCatalog.HallBase + KitCatalog.TopBand) return false;
            mid = (h - KitCatalog.HallBase - KitCatalog.TopBand) / KitCatalog.Floor;
            top = h - KitCatalog.HallBase - mid * KitCatalog.Floor;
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
                    Fill(new Rect2(Math.Min(q[i][0], q[i + 1][0]) - half, Math.Min(q[i][1], q[i + 1][1]) - half, Math.Max(q[i][0], q[i + 1][0]) + half, Math.Max(q[i][1], q[i + 1][1]) + half));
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
            var b = new B { G = f.Level.Grid, P = f.Profile, Res = res };
            res.L = f.Profile.L; res.D = f.Profile.D;
            res.Guard = GuardCells(f.Profile, f.Mission);
            for (int i = 0; i < f.Halls.Count; i++) b.Building(f.Halls[i], KitBuilding.Hall, seed);
            if (f.Shed.W > 0 && f.Shed.D > 0) b.Building(f.Shed, KitBuilding.Shed, seed);
            return res;
        }

        sealed class B
        {
            public VoxelGrid G; public DistrictProfile P; public KitPlanResult Res;
            readonly List<int> cells = new List<int>();
            Rng R;                        // never readonly: Rng is a mutable struct
            int index; KitBuilding kind; byte mass, trim, tone;

            public void Building(Rect2 r, KitBuilding k, int seed)
            {
                index = Res.Buildings.Count; kind = k;
                R = new Rng(unchecked(seed * SeedFold + SeedAdd + index * BuildingFold));
                // the variation draws, always taken in this order so one building's stream never depends on another's
                tone = (byte)R.Range(0, 3);
                int bandPct = 60 + 20 * R.Range(0, 3), doorsWanted = R.Range(1, 3), doorA = R.Range(0, 1 << 16), doorB = R.Range(0, 1 << 16);
                // palette roles (section 13 recipes): hall = Slate mass, Rust trim; shed = Rust mass, Ochre trim (and no furnace band)
                mass = k == KitBuilding.Hall ? Ink.Slate : Ink.Rust; trim = k == KitBuilding.Hall ? Ink.Rust : Ink.Ochre;
                int h = WallTop(G, r);
                var info = new KitBuildingInfo { Rect = r, Kind = k, Height = h, Tone = tone, BandPct = bandPct };
                if (r.W <= 0 || r.D <= 0 || !Floors(h, out int mid, out int top)) { Res.Buildings.Add(info); return; }
                info.Mid = mid; info.Top = top;
                int longLen = Math.Max(r.W, r.D), topY = KitCatalog.HallBase + mid * KitCatalog.Floor;
                for (int f = 0; f < 4; f++)
                {
                    FaceOrigin(r, f, out int ox, out int oz, out int len);
                    Face(len, out int c0, out int bays, out int c1);
                    bool turns = f == North || f == South;       // the north and south faces carry the corner round (one owner a corner, no overlap)
                    // doors: a hall has 1 or 2 on each long face, the shed one toward the canyon street (its east face)
                    int d1 = -1, d2 = -1;
                    bool doorFace = k == KitBuilding.Hall ? len == longLen : f == East;
                    if (doorFace && bays >= 4)
                    {
                        d1 = 1 + (doorA + f * 7) % (bays - 3);
                        if (k == KitBuilding.Hall && doorsWanted > 1)
                        {
                            int room = bays - 3 - (d1 + 2 + DoorGap);   // start bays left for a second door, one bay off the far corner
                            if (room >= 0) d2 = d1 + 2 + DoorGap + (doorB + f * 13) % (room + 1);
                        }
                    }
                    int bandN = Math.Max(1, bays * bandPct / 100), band0 = (bays - bandN) / 2;
                    bool bandFace = k == KitBuilding.Hall && len == longLen && mid >= 1;

                    // corners: a pier from the street to the cornice, one segment a band so a broken chunk drops only its own
                    for (int side = 0; side < 2; side++)
                    {
                        int u = side == 0 ? 0 : len - c1, w = side == 0 ? c0 : c1;
                        if (w <= 0) continue;
                        byte wrap = (byte)(!turns ? 0 : side == 0 ? 1 : 2);
                        Wall(KitCatalog.CornerPier, KitZone.Base, f, ox, oz, u, w, 0, KitCatalog.HallBase, wrap);
                        for (int m = 0; m < mid; m++) Wall(KitCatalog.CornerPier, KitZone.Middle, f, ox, oz, u, w, KitCatalog.HallBase + m * KitCatalog.Floor, KitCatalog.Floor, wrap);
                        if (top > 1) Wall(KitCatalog.CornerPier, KitZone.Top, f, ox, oz, u, w, topY, top - 1, wrap);
                    }
                    // bays
                    bool doorOpen = false;                       // the bay before this one started a door that was placed
                    for (int i = 0; i < bays; i++)
                    {
                        int u = c0 + i * KitCatalog.Bay;
                        if (doorOpen) doorOpen = false;          // the door's second bay: its base is covered
                        else if ((i == d1 || i == d2) && i + 1 < bays && Wall(KitCatalog.BayLoadingDoor, KitZone.Base, f, ox, oz, u, 2 * KitCatalog.Bay, 0, KitCatalog.HallBase, 0)) { info.Doors++; doorOpen = true; }
                        else
                        {
                            Wall(KitCatalog.BayBlank, KitZone.Base, f, ox, oz, u, KitCatalog.Bay, 0, KitCatalog.Floor, 0);
                            Wall(KitCatalog.BayWindow, KitZone.Base, f, ox, oz, u, KitCatalog.Bay, KitCatalog.Floor, KitCatalog.Floor, 0, LitRoll(seed, index, f, i, -1) < LitPct);
                        }
                        for (int m = 0; m < mid; m++)
                        {
                            int piece = KitCatalog.BayWindow; bool lit = false;
                            if (bandFace && m == mid - 1 && i >= band0 && i < band0 + bandN) piece = KitCatalog.BayFurnaceBand;
                            else if (k == KitBuilding.Shed && R.Range(0, 100) < PlatedPct) piece = KitCatalog.BayPlated;
                            else lit = LitRoll(seed, index, f, i, m) < LitPct;
                            Wall(piece, KitZone.Middle, f, ox, oz, u, KitCatalog.Bay, KitCatalog.HallBase + m * KitCatalog.Floor, KitCatalog.Floor, 0, lit);
                        }
                        if (top > 1) Wall(KitCatalog.BayBlank, KitZone.Top, f, ox, oz, u, KitCatalog.Bay, topY, top - 1, 0);
                    }
                    // the top line: a cornice on a hall, a parapet on the shed, across corners and bays
                    int cap = k == KitBuilding.Hall ? KitCatalog.Cornice : KitCatalog.Parapet;
                    if (c0 > 0) Wall(cap, KitZone.Top, f, ox, oz, 0, c0, h - 1, 1, (byte)(turns ? 1 : 0));
                    for (int i = 0; i < bays; i++) Wall(cap, KitZone.Top, f, ox, oz, c0 + i * KitCatalog.Bay, KitCatalog.Bay, h - 1, 1, 0);
                    if (c1 > 0) Wall(cap, KitZone.Top, f, ox, oz, len - c1, c1, h - 1, 1, (byte)(turns ? 2 : 0));
                }
                if (k == KitBuilding.Hall) Teeth(r, h);
                Res.Buildings.Add(info);
            }

            // One wall piece, if the wall behind it is whole and nothing stands against it. Under 12 m a piece that faces a guarded cell is
            // flat (K10), and an end does not turn a corner into one.
            bool Wall(int piece, KitZone zone, int f, int ox, int oz, int u, int w, int y, int hgt, byte wrap, bool lit = false)
            {
                bool flat = false; cells.Clear();
                for (int du = 0; du < w; du++)
                {
                    Cell(ox, oz, f, u + du, false, out int bx, out int bz);
                    Cell(ox, oz, f, u + du, true, out int fx, out int fz);
                    for (int dy = 0; dy < hgt; dy++)
                    {
                        if (G.Get(bx, 1 + y + dy, bz) == 0 || G.Get(fx, 1 + y + dy, fz) != 0) { Res.Skipped++; return false; }
                        bool su = du % KitCatalog.Bay == 0 || du == w - 1, sy = dy % KitCatalog.Floor == 0 || dy == hgt - 1;
                        if (su && sy) cells.Add(G.Index(bx, 1 + y + dy, bz));
                    }
                    if (y < KitCatalog.ClearUnder && Res.Guarded(fx, fz)) flat = true;
                }
                if ((wrap & 1) != 0 && !CornerFree(ox, oz, f, u - 1, y, hgt)) wrap &= 0xFE;
                if ((wrap & 2) != 0 && !CornerFree(ox, oz, f, u + w, y, hgt)) wrap &= 0xFD;
                if (flat) wrap = 0;
                Res.Instances.Add(new KitInstance
                {
                    Piece = piece, Set = KitSet.F, Kind = kind, Zone = zone, Building = index, Face = f, U = u, W = w, Y = y, Hgt = hgt,
                    X = ox + AlongX[f] * u, Z = oz + AlongZ[f] * u, Depth = 0, Mass = mass, Trim = trim, Tone = tone, Wrap = wrap, Lit = lit, Flat = flat, Cells = cells.ToArray(),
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

            // The sawtooth teeth FoundryGen wrote (a ToothD x ToothH box across the hall every ToothPitch): one cap a bay of the north face's
            // lattice, so the caps line up with the wall bays below. A cap goes only on a whole tooth with nothing on it.
            void Teeth(Rect2 r, int h)
            {
                Face(r.W, out int c0, out int bays, out int c1);
                for (int z = r.Z0; z + P.ToothPitch <= r.Z1; z += P.ToothPitch)
                    for (int s = 0; s < bays + 2; s++)
                    {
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
                        Res.Instances.Add(new KitInstance
                        {
                            Piece = KitCatalog.SawtoothRoofSegment, Set = KitSet.F, Kind = kind, Zone = KitZone.Roof, Building = index, Face = Roof, U = u, W = w, Y = h, Hgt = P.ToothH,
                            X = r.X0 + u, Z = z, Depth = P.ToothD, Mass = mass, Trim = trim, Tone = tone, Wrap = (byte)((u == 0 ? 1 : 0) | (u + w == r.W ? 2 : 0)), Flat = false, Cells = cells.ToArray(),
                        });
                    }
            }
        }
    }
}
