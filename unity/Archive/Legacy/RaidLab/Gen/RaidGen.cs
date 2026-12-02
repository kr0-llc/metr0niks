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
        public int StairSt;                            // z of the street the grand stair is cut into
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
        public const int L = 192, D = 192, H = 96;   // metres
        public const int DeckY = 14, PodY = 20;      // top of the transit deck and of the podium
        public const int St = 12;                    // street width
        // The mech is about 10 m tall and 5 m wide (kr0, 2026-11-01): it needs 11 m of headroom and a 5 m square footprint.
        public const int Clear = 11, Foot = 2, MaxDrop = 6;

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

                // Rows of blocks along x, split by 12 m east-west streets; every band shares them, so streets run through.
                var rows = new List<int[]>(); var streets = new List<int>();
                for (int z = 0; ;)
                {
                    int depth = Range(22, 33);
                    if (z + depth + St + 20 > D) { rows.Add(new[] { z, D }); break; }
                    rows.Add(new[] { z, z + depth }); z += depth;
                    streets.Add(z); z += St;
                }
                int n = streets.Count;
                int plazaSt = streets[Range(1, n - 1)];                       // the skybridge lands here
                int insertSt = Pct(50) ? streets[0] : streets[n - 1];
                int stairSt = streets.Find(s => s != plazaSt && s != insertSt); // the loud way up (n >= 3, so one exists)

                int avA = 48 + Range(0, 13), deckX = avA + 2, deckW = 18, avB = deckX + deckW + 2;
                int podX = avB + 18 + Range(0, 9);
                int pc = plazaSt + St / 2;                                     // plaza centre line
                Lv.AvA = avA; Lv.DeckX = deckX; Lv.DeckW = deckW; Lv.AvB = avB; Lv.PodX = podX; Lv.StairSt = stairSt;

                // ---- Undercity: shacks two deep on every row, awnings and neon on the street faces.
                byte[] shackWalls = { Ink.Cream, Ink.Rust, Ink.Ochre, Ink.Slate, Ink.Cream };
                foreach (var row in rows)
                {
                    int z0 = row[0], z1 = row[1], mid = (z0 + z1) >> 1;
                    int[][] halves = z1 - z0 >= 20 ? new[] { new[] { z0, mid, -1 }, new[] { mid, z1, 1 } } : new[] { new[] { z0, z1, 0 } };
                    foreach (var hv in halves)
                    {
                        int a = hv[0], bb = hv[1], face = hv[2];
                        for (int x = 0; x < avA - 9;)                          // a 4 m kerb is left along the avenue
                        {
                            int w = Math.Min(Range(7, 14), avA - 4 - x), h = Range(7, 21);
                            byte wall = shackWalls[Range(0, shackWalls.Length)];
                            Box(x, 0, a, w, h, bb - a, wall);
                            Box(x, h, a, w, 1, bb - a, Pick(Ink.Slate, Ink.Slate, Ink.Rust, Ink.AwnTeal));
                            Windows(x, 0, a, w, bb - a, h, Ink.WinWarm, 30);
                            int fz = face < 0 ? a - 2 : bb;
                            bool streetSide = face < 0 ? a > 0 : face > 0 && bb < D;
                            if (streetSide && Pct(55)) Box(x + 1, 4, fz, w - 2, 1, 2, Pick(Ink.AwnRed, Ink.AwnTeal));
                            if (streetSide && Pct(25)) { int sz = face < 0 ? a - 1 : bb, sh = Range(4, 9); Box(x + w - 1, 7, sz, 1, sh, 1, Pick(Ink.NeonPink, Ink.NeonCyan)); }
                            if (Pct(30)) Box(x + 1, h + 1, a + 1, 3, 3, 3, Pick(Ink.Rail, Ink.Rust));   // tank or AC unit
                            x += w + (Pct(20) ? 3 : 0);
                        }
                    }
                }

                // ---- The avenue and the transit deck on paired pillars every 16 m; each pair holds the spans either side.
                for (int z = 0; z < D; z += 6) Paint(avA + 11, z, 1, 3, Ink.Lane);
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
                int tz = Range(0, D - 60);
                for (int k = 0; k < 2; k++)                                    // a parked tram, two cars
                {
                    Box(deckX + 3, DeckY, tz + k * 28, 5, 5, 26, Ink.Tram);
                    Box(deckX + 3, DeckY + 3, tz + k * 28 + 1, 5, 1, 24, Ink.WinCyan);
                }

                // On-ramp beside the avenue, up to the deck's east edge, 1 m up for every 2 m along, clear of the skybridge
                // (the bridge's slab would leave too little headroom over the steps).
                int rampLen = 2 * DeckY + 6;
                int rz = Range(St + 4, D - rampLen - 4);
                if (rz < plazaSt + St + 2 && plazaSt - 2 < rz + rampLen) rz = plazaSt + St + 2 + rampLen <= D - 4 ? plazaSt + St + 2 : plazaSt - 2 - rampLen;
                for (int i = 0; i < DeckY; i++) Box(avB, 0, rz + 2 * i, 8, i + 1, 2, Ink.Pave);
                Box(avB, 0, rz + 2 * DeckY, 8, DeckY, 6, Ink.Pave);
                Box(avB - 2, DeckY - 2, rz + 2 * DeckY, 2, 2, 6, Ink.Deck);
                reserved.Add(new[] { avB, rz - St, 8, rampLen + St });   // the ramp and an apron in front of its foot, so a mech can line up

                // Deck parapets, open where the ramp and the skybridge join.
                for (int z = 0; z < D; z++)
                {
                    Box(deckX, DeckY, z, 1, 1, 1, Ink.Rail);
                    bool gap = (z >= rz + 2 * DeckY && z < rz + rampLen) || (z >= plazaSt && z < plazaSt + St);
                    if (!gap) Box(deckX + deckW - 1, DeckY, z, 1, 1, 1, Ink.Rail);
                }

                // ---- Skybridge from the deck to the podium over the plaza street, flat, then 6 steps up to the podium.
                for (int x = deckX + deckW; x < podX; x++)
                {
                    int top = DeckY + (x < podX - 12 ? 0 : Math.Min(PodY - DeckY, ((x - (podX - 12)) >> 1) + 1));
                    Box(x, top - 2, plazaSt, 1, 2, St, Ink.Deck);
                }

                // ---- Civic strip: mid-rise offices between the avenue and the podium wall.
                foreach (var row in rows)
                    for (int x = avB; x < podX - 6;)
                    {
                        int z0 = row[0], z1 = row[1];
                        int w = Math.Min(Range(8, 16), podX - x);
                        if (Free(x, z0, w, z1 - z0) && Pct(85))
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

                // Plaza with the hologram plinth (an uplink), the vault tower east of it, and the extraction pad on the far edge.
                int plW = 48, plD = 48, plX = podX, plZ = Math.Max(2, Math.Min(D - plD - 2, pc - plD / 2));
                reserved.Add(new[] { plX, plZ, plW, plD }); reserved.Add(new[] { podX, stairSt - 1, 2 * PodY + 2, St + 2 });
                for (int x = plX + 2; x < plX + plW - 2; x++) { Box(x, PodY - 1, plZ + 2, 1, 1, 1, Ink.Lane); Box(x, PodY - 1, plZ + plD - 3, 1, 1, 1, Ink.Lane); }
                int hx = plX + plW / 2;
                Box(hx - 5, PodY, pc - 5, 10, 1, 10, Ink.Stone);
                Box(hx - 4, PodY + 1, pc - 4, 8, 1, 8, Ink.Holo);
                Box(hx - 4, PodY + 7, pc, 8, 5, 1, Ink.Holo);
                AddMark(MarkKind.Uplink, hx, PodY + 1, pc);
                AddMark(MarkKind.Turret, plX + 2, PodY, plZ + 2); AddMark(MarkKind.Turret, plX + plW - 3, PodY, plZ + plD - 3);
                // Cover in the plaza: waist-high planters and barriers either side of the approach, the fight happens here.
                for (int i = 0; i < 5; i++)
                    foreach (int side in new[] { -1, 1 })
                    {
                        if (!Pct(75)) continue;
                        int cx = plX + 5 + 9 * i + Range(0, 3), cz = pc + side * Range(9, 17); bool big = Pct(40);
                        if (Math.Abs(cx - hx) < 8 && Math.Abs(cz - pc) < 8) continue;
                        Box(cx, PodY, cz, big ? 5 : 4, big ? 5 : 3, big ? 2 : 4, big ? Ink.Stone : Ink.Garden);
                        if (!big && Pct(60)) Ball(cx + 2, PodY + 6, cz + 2, 3, Ink.Tree);
                    }

                int vS = 28, vx = plX + plW, vH = Range(60, 85), vz = Math.Max(0, Math.Min(D - vS, pc - vS / 2));
                Box(vx, PodY, vz, vS, vH - PodY, vS, Ink.Cream);
                for (int y = PodY + 8; y < vH - 2; y += 8) Box(vx - 1, y, vz - 1, vS + 2, 1, vS + 2, Ink.Indigo);   // ink bands
                Box(vx + 6, vH, vz + 6, vS - 12, 3, vS - 12, Ink.Stone);
                Box(vx + 13, vH + 3, vz + 13, 2, Math.Min(8, H - vH - 4), 2, Ink.Rail);                           // mast
                Box(vx, PodY, pc - 4, 1, 12, 8, Ink.Vault);
                Box(vx - 1, PodY + 4, pc + 5, 1, 1, 1, Ink.NeonCyan);                                            // biometric scanner
                AddMark(MarkKind.Vault, vx - 1, PodY, pc);
                reserved.Add(new[] { vx, vz, vS, vS });

                int pS = 24, padZ = insertSt == streets[0] ? D - pS - 6 : 6, padX = L - pS - 4;
                for (int x = padX; x < padX + pS; x++)
                    for (int z = padZ; z < padZ + pS; z++)
                    {
                        bool e = (x == padX + 1 || x == padX + pS - 2 || z == padZ + 1 || z == padZ + pS - 2) && x > padX && x < padX + pS - 1 && z > padZ && z < padZ + pS - 1;
                        bool hh = (x == padX + 8 || x == padX + 15) && z >= padZ + 6 && z < padZ + 18 || (z == padZ + 11 || z == padZ + 12) && x > padX + 8 && x < padX + 15;
                        if (e || hh) Box(x, PodY - 1, z, 1, 1, 1, Ink.PadPaint);
                    }
                foreach (var c in new[] { new[] { 0, 0 }, new[] { pS - 1, 0 }, new[] { 0, pS - 1 }, new[] { pS - 1, pS - 1 } }) Box(padX + c[0], PodY, padZ + c[1], 1, 3, 1, Ink.NeonPink);
                AddMark(MarkKind.Extract, padX + pS / 2, PodY, padZ + pS / 2);
                reserved.Add(new[] { padX - 2, padZ - 2, pS + 4, pS + 4 });
                // A walkway from the plaza, past the vault's west face, along to the pad, kept clear of towers.
                int wz0 = Math.Min(pc, padZ), wz1 = Math.Max(pc, padZ + pS);
                reserved.Add(new[] { vx - St, wz0, St, wz1 - wz0 }); reserved.Add(new[] { vx - St, padZ, padX - vx + St, pS });

                // Podium towers on the rows, with 12 m walkways between them, rooftop gardens and glass skywalks.
                byte[] towerWalls = { Ink.Stone, Ink.Cream, Ink.Indigo, Ink.Glass };
                foreach (var row in rows)
                {
                    int z0 = row[0], z1 = row[1];
                    int prevX1 = -1, prevH = 0;
                    for (int x = podX + 2; x < L - 8;)
                    {
                        int w = Math.Min(Range(18, 31), L - x), d = z1 - z0;
                        var bl = Blocker(x, z0, w, d);
                        if (bl != null && bl[0] - x < 16) { x = bl[0] + bl[2] + 2; prevX1 = -1; continue; }
                        if (bl != null) w = bl[0] - x - 2;
                        if (!Pct(85)) { x += w + St; prevX1 = -1; continue; }
                        int h = Math.Min(Range(PodY + 14, PodY + 61), H - 6); byte wall = towerWalls[Range(0, towerWalls.Length)];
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
                AddMark(MarkKind.Patrol, avA - 14, 0, iz); AddMark(MarkKind.Patrol, avA + 11, 0, rz - 6);
                AddMark(MarkKind.Patrol, deckX + 12, DeckY, pc); AddMark(MarkKind.Patrol, hx + 8, PodY, pc + 10);
                AddMark(MarkKind.Turret, deckX + deckW - 3, DeckY, rz + 2 * DeckY + 8);
                Lv.Route = new[]
                {
                    new[] { ix, 0, iz }, new[] { avA + 11, 0, iz }, new[] { avA + 11, 0, rz - 6 }, new[] { avB + 4, 0, rz - 4 },
                    new[] { avB + 4, DeckY, rz + 2 * DeckY + 3 }, new[] { deckX + 12, DeckY, rz + 2 * DeckY + 3 }, new[] { deckX + 12, DeckY, pc },
                    new[] { podX + 2, PodY, pc }, new[] { hx - 8, PodY, pc }, new[] { vx - 3, PodY, pc }, new[] { vx - 6, PodY, padZ + pS / 2 },
                    new[] { padX + pS / 2, PodY, padZ + pS / 2 },
                };
                Lv.StairTop = new[] { podX + 2 * PodY + 2, PodY, stairSt + St / 2 };
                Lv.StairFoot = new[] { podX - 3, 0, stairSt + St / 2 };
            }
        }

        // Mech walk test: breadth-first over standable cells, one metre up per step, any drop up to MaxDrop.
        // Standable: solid under the centre, Clear m of air above it, and across the whole 5 m footprint the air from
        // 1 m above the feet up (so a stair's next step can sit under the mech's feet, but walls and awnings can't).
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
