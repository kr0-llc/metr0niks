using System;
using System.Collections.Generic;
using Metr0niks.CityLab;

namespace Metr0niks.RaidLab
{
    public enum MarkKind { Insert, Uplink, Patrol, Turret, Camera, Vault, Extract, Pillar, Glass }

    // A point of interest in whole metres (y up from the street top). Holds: the deck spans a pillar carries.
    public struct Mark
    {
        public MarkKind Kind; public int X, Y, Z; public int[] Holds;
        public Mark(MarkKind k, int x, int y, int z, int[] holds = null) { Kind = k; X = x; Y = y; Z = z; Holds = holds; }
    }

    public struct Span { public int X, Z0, Z1, Y, W; }

    public sealed class RaidLevel
    {
        public int Seed, VoxPerM;
        public VoxelGrid Grid;
        public readonly List<Mark> Marks = new List<Mark>();
        public readonly List<Span> Spans = new List<Span>();
        public int[][] Route;                          // waypoints in metres, insertion to extraction
        public int[] StairTop, StairFoot;
        public int AvA, DeckX, DeckW, AvB, PodX;       // band edges along x
    }

    // Ink Raid generator: one Hardlight Raid district from a seed. The raid climbs the district from west to east:
    //   Undercity (market shacks) -> Avenue under the transit deck -> Civic strip -> Government podium
    //   insertion on the west edge   uplink, on-ramp up to the deck   skybridge      plaza, vault, extraction pad
    //
    // Integer maths only, and the same SplitMix64 draws in the same order as the web twin,
    // level-concepts/ink-raid/raidgen.js, so a seed gives the same grid hash in both. Change one, change the other.
    public static class RaidGen
    {
        public const int L = 144, D = 144, H = 64;   // metres
        public const int DeckY = 10, PodY = 14;      // top of the transit deck and of the podium
        public const int Clear = 6;                  // metres of headroom a mech needs to walk

        public static RaidLevel Generate(int seed, int v = 1)
        {
            if (v < 1) throw new ArgumentException("voxels per metre must be 1 or more");
            var b = new B(seed, v);
            b.Build();
            b.G.MarkAllDirty();
            return b.Lv;
        }

        sealed class B
        {
            public readonly VoxelGrid G; public readonly RaidLevel Lv = new RaidLevel();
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
                for (int y = y0 + 2; y < y0 + h - 2; y += 3)
                    for (int u = x + 1; u < x + w - 1; u += 3)
                    {
                        if (Pct(lit)) Box(u, y, z, 1, 2, 1, c);
                        if (Pct(lit)) Box(u, y, z + d - 1, 1, 2, 1, c);
                    }
            }

            public void Build()
            {
                G.FillBox(0, 0, 0, G.W, 1, G.D, Ink.Street);

                // Rows of blocks along x, split by 8 m east-west streets; every band shares them, so streets run through.
                var rows = new List<int[]>(); var streets = new List<int>();
                for (int z = 0; ;)
                {
                    int depth = Range(16, 25);
                    if (z + depth + 8 + 14 > D) { rows.Add(new[] { z, D }); break; }
                    rows.Add(new[] { z, z + depth }); z += depth;
                    streets.Add(z); z += 8;
                }
                int n = streets.Count;
                int plazaSt = streets[Range(1, n - 1)];                       // the skybridge lands here
                int insertSt = Pct(50) ? streets[0] : streets[n - 1];
                int stairSt = streets.Find(s => s != plazaSt && s != insertSt); // the loud way up (n >= 3, so one exists)

                int avA = 36 + Range(0, 9), deckX = avA + 2, deckW = 12, avB = deckX + deckW + 2;
                int podX = avB + 14 + Range(0, 7);
                int pc = plazaSt + 4;                                          // plaza centre line
                Lv.AvA = avA; Lv.DeckX = deckX; Lv.DeckW = deckW; Lv.AvB = avB; Lv.PodX = podX;

                // ---- Undercity: shacks two deep on every row, awnings and neon on the street faces.
                byte[] shackWalls = { Ink.Cream, Ink.Rust, Ink.Ochre, Ink.Slate, Ink.Cream };
                foreach (var row in rows)
                {
                    int z0 = row[0], z1 = row[1], mid = (z0 + z1) >> 1;
                    int[][] halves = z1 - z0 >= 16 ? new[] { new[] { z0, mid, -1 }, new[] { mid, z1, 1 } } : new[] { new[] { z0, z1, 0 } };
                    foreach (var hv in halves)
                    {
                        int a = hv[0], bb = hv[1], face = hv[2];
                        for (int x = 0; x < avA - 4;)
                        {
                            int w = Math.Min(Range(5, 11), avA - x), h = Range(5, 15);
                            byte wall = shackWalls[Range(0, shackWalls.Length)];
                            Box(x, 0, a, w, h, bb - a, wall);
                            Box(x, h, a, w, 1, bb - a, Pick(Ink.Slate, Ink.Slate, Ink.Rust, Ink.AwnTeal));
                            Windows(x, 0, a, w, bb - a, h, Ink.WinWarm, 30);
                            int fz = face < 0 ? a - 2 : bb;
                            bool streetSide = face < 0 ? a > 0 : face > 0 && bb < D;
                            if (streetSide && Pct(55)) Box(x + 1, 3, fz, w - 2, 1, 2, Pick(Ink.AwnRed, Ink.AwnTeal));
                            if (streetSide && Pct(25)) { int sz = face < 0 ? a - 1 : bb, sh = Range(3, 7); Box(x + w - 1, 5, sz, 1, sh, 1, Pick(Ink.NeonPink, Ink.NeonCyan)); }
                            if (Pct(30)) Box(x + 1, h + 1, a + 1, 2, 2, 2, Pick(Ink.Rail, Ink.Rust));   // tank or AC unit
                            x += w + (Pct(20) ? 2 : 0);
                        }
                    }
                }

                // ---- The avenue and the transit deck on paired pillars every 12 m; each pair holds the spans either side.
                for (int z = 0; z < D; z += 6) Paint(avA + 7, z, 1, 3, Ink.Lane);
                Box(deckX, DeckY - 2, 0, deckW, 2, D, Ink.Deck);
                Box(deckX + 3, DeckY - 1, 0, 1, 1, D, Ink.Rail);
                Box(deckX + deckW - 4, DeckY - 1, 0, 1, 1, D, Ink.Rail);
                var pillarZ = new List<int>();
                for (int z = 6; z < D - 2; z += 12)
                {
                    Box(deckX + 1, 0, z, 2, DeckY - 3, 2, Ink.Pillar);
                    Box(deckX + deckW - 3, 0, z, 2, DeckY - 3, 2, Ink.Pillar);
                    Box(deckX, DeckY - 3, z - 1, deckW, 1, 4, Ink.Pillar);
                    pillarZ.Add(z);
                }
                for (int i = 0; i <= pillarZ.Count; i++)
                    Lv.Spans.Add(new Span { X = deckX, Z0 = i == 0 ? 0 : pillarZ[i - 1] + 1, Z1 = i == pillarZ.Count ? D : pillarZ[i] + 1, Y = DeckY, W = deckW });
                for (int i = 0; i < pillarZ.Count; i++)
                {
                    AddMark(MarkKind.Pillar, deckX + 2, 0, pillarZ[i] + 1, new[] { i, i + 1 });
                    AddMark(MarkKind.Pillar, deckX + deckW - 2, 0, pillarZ[i] + 1, new[] { i, i + 1 });
                }
                int tz = Range(0, D - 40);
                for (int k = 0; k < 2; k++)                                    // a parked tram, two cars
                {
                    Box(deckX + 2, DeckY, tz + k * 20, 4, 4, 18, Ink.Tram);
                    Box(deckX + 2, DeckY + 2, tz + k * 20 + 1, 4, 1, 16, Ink.WinCyan);
                }

                // On-ramp beside the avenue, up to the deck's east edge, 1 m up for every 2 m along.
                int rz = Range(4, D - 2 * DeckY - 8);
                // keep the ramp clear of the skybridge over the plaza street (its slab leaves too little headroom over the steps)
                if (rz < plazaSt + 10 && plazaSt - 2 < rz + 2 * DeckY + 4) rz = plazaSt + 10 + 2 * DeckY + 4 <= D - 4 ? plazaSt + 10 : plazaSt - 2 - 2 * DeckY - 4;
                for (int i = 0; i < DeckY; i++) Box(avB, 0, rz + 2 * i, 6, i + 1, 2, Ink.Pave);
                Box(avB, 0, rz + 2 * DeckY, 6, DeckY, 4, Ink.Pave);
                Box(avB - 2, DeckY - 2, rz + 2 * DeckY, 2, 2, 4, Ink.Deck);
                reserved.Add(new[] { avB, rz, 6, 2 * DeckY + 4 });

                // Deck parapets, open where the ramp and the skybridge join.
                for (int z = 0; z < D; z++)
                {
                    Box(deckX, DeckY, z, 1, 1, 1, Ink.Rail);
                    bool gap = (z >= rz + 2 * DeckY && z < rz + 2 * DeckY + 4) || (z >= plazaSt && z < plazaSt + 8);
                    if (!gap) Box(deckX + deckW - 1, DeckY, z, 1, 1, 1, Ink.Rail);
                }

                // ---- Skybridge from the deck to the podium over the plaza street, flat, then 4 steps up to the podium.
                for (int x = deckX + deckW; x < podX; x++)
                {
                    int top = DeckY + (x < podX - 8 ? 0 : Math.Min(4, ((x - (podX - 8)) >> 1) + 1));
                    Box(x, top - 2, plazaSt, 1, 2, 8, Ink.Deck);
                }

                // ---- Civic strip: mid-rise offices between the avenue and the podium wall.
                foreach (var row in rows)
                    for (int x = avB; x < podX - 4;)
                    {
                        int z0 = row[0], z1 = row[1];
                        int w = Math.Min(Range(6, 12), podX - x);
                        if (Free(x, z0, w, z1 - z0) && Pct(85))
                        {
                            int h = Range(12, 25); byte wall = Pick(Ink.Slate, Ink.Indigo, Ink.Stone);
                            Box(x, 0, z0, w, h, z1 - z0, wall);
                            Box(x, h, z0, w, 1, z1 - z0, Ink.Stone);
                            Windows(x, 0, z0, w, z1 - z0, h, Ink.WinCyan, 35);
                            if (Pct(30)) AddMark(MarkKind.Camera, x, Math.Min(h, 8), z0);
                        }
                        x += w;
                    }

                // ---- The government podium, with a grand stair cut into its west face on another street.
                Box(podX, 0, 0, L - podX, PodY, D, Ink.Podium);
                for (int i = 0; i < PodY; i++) Box(podX + 2 * i, i + 1, stairSt, 2, PodY - i - 1, 8, 0);
                AddMark(MarkKind.Turret, podX + 2 * PodY + 1, PodY, stairSt - 2);
                AddMark(MarkKind.Turret, podX + 2 * PodY + 1, PodY, stairSt + 9);

                // Plaza with the hologram plinth (an uplink), the vault tower east of it, and the extraction pad on the far edge.
                int plX = podX, plZ = Math.Max(2, Math.Min(D - 38, pc - 18)), plW = 36, plD = 36;
                reserved.Add(new[] { plX, plZ, plW, plD }); reserved.Add(new[] { podX, stairSt - 1, 2 * PodY + 2, 10 });
                for (int x = plX + 2; x < plX + plW - 2; x++) { Box(x, PodY - 1, plZ + 2, 1, 1, 1, Ink.Lane); Box(x, PodY - 1, plZ + plD - 3, 1, 1, 1, Ink.Lane); }
                int hx = plX + 18;
                Box(hx - 4, PodY, pc - 4, 8, 1, 8, Ink.Stone);
                Box(hx - 3, PodY + 1, pc - 3, 6, 1, 6, Ink.Holo);
                Box(hx - 3, PodY + 5, pc, 6, 4, 1, Ink.Holo);
                AddMark(MarkKind.Uplink, hx, PodY + 1, pc);
                AddMark(MarkKind.Turret, plX + 2, PodY, plZ + 2); AddMark(MarkKind.Turret, plX + plW - 3, PodY, plZ + plD - 3);
                // Cover in the plaza: waist-high planters and barriers either side of the approach, the fight happens here.
                for (int i = 0; i < 4; i++)
                    foreach (int side in new[] { -1, 1 })
                    {
                        if (!Pct(75)) continue;
                        int cx = plX + 4 + 8 * i + Range(0, 3), cz = pc + side * Range(7, 13); bool big = Pct(40);
                        if (Math.Abs(cx - hx) < 7 && Math.Abs(cz - pc) < 7) continue;
                        Box(cx, PodY, cz, big ? 4 : 3, big ? 3 : 2, big ? 2 : 3, big ? Ink.Stone : Ink.Garden);
                        if (!big && Pct(60)) Ball(cx + 1, PodY + 4, cz + 1, 2, Ink.Tree);
                    }

                int vx = plX + plW, vH = Range(40, 57), vz = Math.Max(0, Math.Min(D - 20, pc - 10));
                Box(vx, PodY, vz, 20, vH - PodY, 20, Ink.Cream);
                for (int y = PodY + 6; y < vH - 2; y += 6) Box(vx - 1, y, vz - 1, 22, 1, 22, Ink.Indigo);   // ink bands
                Box(vx + 4, vH, vz + 4, 12, 3, 12, Ink.Stone);
                Box(vx + 9, vH + 3, vz + 9, 2, Math.Min(6, H - vH - 4), 2, Ink.Rail);                       // mast
                Box(vx, PodY, pc - 3, 1, 8, 6, Ink.Vault);
                Box(vx - 1, PodY + 3, pc + 4, 1, 1, 1, Ink.NeonCyan);                                      // biometric scanner
                AddMark(MarkKind.Vault, vx - 1, PodY, pc);
                reserved.Add(new[] { vx, vz, 20, 20 });

                int padZ = insertSt == streets[0] ? D - 22 : 6, padX = L - 20;
                for (int x = padX; x < padX + 16; x++)
                    for (int z = padZ; z < padZ + 16; z++)
                    {
                        bool e = x == padX + 1 || x == padX + 14 || z == padZ + 1 || z == padZ + 14;
                        bool hh = (x == padX + 5 || x == padX + 10) && z >= padZ + 4 && z < padZ + 12 || (z == padZ + 7 || z == padZ + 8) && x > padX + 5 && x < padX + 10;
                        if ((e && x > padX && x < padX + 15 && z > padZ && z < padZ + 15) || hh) Box(x, PodY - 1, z, 1, 1, 1, Ink.PadPaint);
                    }
                foreach (var c in new[] { new[] { 0, 0 }, new[] { 15, 0 }, new[] { 0, 15 }, new[] { 15, 15 } }) Box(padX + c[0], PodY, padZ + c[1], 1, 2, 1, Ink.NeonPink);
                AddMark(MarkKind.Extract, padX + 8, PodY, padZ + 8);
                reserved.Add(new[] { padX - 2, padZ - 2, 20, 20 });
                // A walkway from the plaza, past the vault's west face, along to the pad, kept clear of towers.
                int wz0 = Math.Min(pc, padZ), wz1 = Math.Max(pc, padZ + 16);
                reserved.Add(new[] { vx - 8, wz0, 8, wz1 - wz0 }); reserved.Add(new[] { vx - 8, padZ, padX - vx + 8, 16 });

                // Podium towers on the rows, with 8 m walkways between them, rooftop gardens and glass skywalks.
                byte[] towerWalls = { Ink.Stone, Ink.Cream, Ink.Indigo, Ink.Glass };
                foreach (var row in rows)
                {
                    int z0 = row[0], z1 = row[1];
                    int prevX1 = -1, prevH = 0;
                    for (int x = podX + 2; x < L - 6;)
                    {
                        int w = Math.Min(Range(14, 23), L - x), d = z1 - z0;
                        var bl = Blocker(x, z0, w, d);
                        if (bl != null && bl[0] - x < 12) { x = bl[0] + bl[2] + 2; prevX1 = -1; continue; }
                        if (bl != null) w = bl[0] - x - 2;
                        if (!Pct(85)) { x += w + 8; prevX1 = -1; continue; }
                        int h = Math.Min(Range(PodY + 10, PodY + 41), H - 4); byte wall = towerWalls[Range(0, towerWalls.Length)];
                        int set = h - PodY > 18 ? PodY + (h - PodY) * 3 / 5 : h;
                        Box(x, PodY, z0, w, set - PodY, d, wall);
                        if (set < h) Box(x + 2, set, z0 + 2, w - 4, h - set, d - 4, wall);
                        Windows(x, PodY, z0, w, d, set - PodY, wall == Ink.Glass ? Ink.WinWarm : Ink.WinCyan, 40);
                        int rx = set < h ? x + 2 : x, rzz = set < h ? z0 + 2 : z0, rw = set < h ? w - 4 : w, rd = set < h ? d - 4 : d;
                        int roof = Range(0, 4);
                        if (roof == 0)                                         // rooftop garden: beds and trees
                        {
                            Box(rx + 1, h, rzz + 1, rw - 2, 1, rd - 2, Ink.Garden);
                            for (int t = 0; t < 2; t++)
                            {
                                int ex = rx + 3 + Range(0, Math.Max(1, rw - 6)), ez = rzz + 3 + Range(0, Math.Max(1, rd - 6));
                                Box(ex, h + 1, ez, 1, 2, 1, Ink.Rust); Ball(ex, h + 4, ez, 2, Ink.Tree);
                            }
                        }
                        else if (roof == 1 && rw >= 10 && rd >= 10) Ball(rx + (rw >> 1), h, rzz + (rd >> 1), 4, Ink.Glass, true);   // glass dome
                        else if (roof == 2) Box(rx + 2, h, rzz + 2, 3, 4, 3, Ink.Rail);
                        if (prevX1 >= 0 && prevX1 + 8 == x && Pct(60))         // a glass skywalk over the walkway
                        {
                            int sy = Math.Min(prevH, h) - Range(4, 9);
                            if (sy > PodY + 6) { Box(prevX1, sy, z0 + (d >> 1) - 2, 8, 2, 4, Ink.Glass); AddMark(MarkKind.Glass, prevX1 + 4, sy, z0 + (d >> 1)); }
                        }
                        prevX1 = x + w; prevH = set;
                        x += w + 8;
                    }
                }

                // ---- The raid: insertion, uplinks, patrols and the route the Netsight map draws.
                int ix = 1, iz = insertSt + 4;
                AddMark(MarkKind.Insert, ix, 0, iz);
                AddMark(MarkKind.Uplink, avA + 7, 0, iz);
                AddMark(MarkKind.Patrol, avA - 10, 0, iz); AddMark(MarkKind.Patrol, avA + 7, 0, rz - 4);
                AddMark(MarkKind.Patrol, deckX + 8, DeckY, pc); AddMark(MarkKind.Patrol, hx + 6, PodY, pc + 8);
                AddMark(MarkKind.Turret, deckX + deckW - 2, DeckY, rz + 2 * DeckY + 6);
                Lv.Route = new[]
                {
                    new[] { ix, 0, iz }, new[] { avA + 7, 0, iz }, new[] { avA + 7, 0, rz + 1 }, new[] { avB - 1, 0, rz + 1 },
                    new[] { avB + 3, DeckY, rz + 2 * DeckY + 2 }, new[] { deckX + 9, DeckY, rz + 2 * DeckY + 2 }, new[] { deckX + 9, DeckY, pc },
                    new[] { podX + 1, PodY, pc }, new[] { hx - 6, PodY, pc }, new[] { vx - 2, PodY, pc }, new[] { vx - 4, PodY, padZ + 8 },
                    new[] { padX + 8, PodY, padZ + 8 },
                };
                Lv.StairTop = new[] { podX + 2 * PodY + 2, PodY, stairSt + 4 };
                Lv.StairFoot = new[] { podX - 2, 0, stairSt + 4 };
            }
        }

        // Mech walk test: breadth-first over standable cells (solid below, Clear m of air above), one metre up per step,
        // any drop up to 4 m. Returns the reached cells, indexed like the grid.
        public static bool[] Walkable(VoxelGrid g, int[] from)
        {
            int v = (int)g.VoxPerM, clear = Clear * v, maxDrop = 4 * v;
            var seen = new bool[g.W * g.H * g.D];
            bool Stand(int x, int y, int z)
            {
                if (g.Get(x, y - 1, z) == 0) return false;
                for (int k = 0; k < clear; k++) if (g.Get(x, y + k, z) != 0) return false;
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
                        if (!Stand(nx, ny, nz)) continue;
                        int i = g.Index(nx, ny, nz);
                        if (!seen[i]) { seen[i] = true; q.Enqueue((nx, ny, nz)); }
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
