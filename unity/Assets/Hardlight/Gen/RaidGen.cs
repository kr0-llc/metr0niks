using System;
using System.Collections.Generic;

namespace Hardlight.Gen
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
        public int[] Streets;                          // z where each east-west street starts (St wide), west to east it runs the whole length
        public int PlazaSt, InsertSt, RampX, RampZ;    // the plaza street, the insertion street, the on-ramp foot
        public int[] Extract;                          // the extraction point (GDD-D101): the centre of its zone in metres (x, floor y, z), the Route's end
        public int ExtractR = RaidGen.ExtractR;        // the zone's radius in metres (RaidGen.ExtractR, or a smaller pad when the generator had to shrink it: ExtractRFallbacks)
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
        public const int L = 400, D = 336, H = 96;   // metres (was 192 x 192)
        public const int DeckY = 14, PodY = 20;      // top of the transit deck and of the podium
        public const int St = 20;                    // side street width (was 12): three mech widths, 16 m clear under an awning
        public const int DeckW = 34;                 // the transit deck (was 18): 26 m clear between its pillar rows (4 mech widths)
        public const int RampW = 14;                 // the on-ramp (was 8)
        // Raid Lab's walk rules (kr0, 2026-11-01, for a 10 m mech): 11 m of headroom and a 5 m square footprint. The 6.5 m mech is 3 x 3 and 7 cells now;
        // the numbers stay because the nav (HlTune.NavClear, NavFoot) is sized for the 5 x 5, 7 to 8 cell walker and Bulwark (NavRules), and Clear is also a
        // generation input (glass at PodY + Clear), so changing it moves every district hash.
        public const int Clear = 11, Foot = 2, MaxDrop = 6;
        public const int ExtractR = 45;              // the extraction zone's full radius: 45 m of clear floor around the point (GDD-D109, kr0 2026-11-14 "even bigger diameter"; 30 from 2026-11-12, 16 and 12 before). Equals HlTune.ZoneRadius (a test)
        public static readonly int[] ExtractRFallbacks = { 45, 40, 30 };   // EX-7: the pad takes the first of these whose 2R + 4 m square clears the plaza's cover; with none it still takes the last
        public const int PadMargin = 2;              // the pad's reserve rectangle reaches this far past its 2R + 4 m square
        public const int TerminalPadR = 5;           // GDD-D103: the zone grows out of the uplink terminal, so no ring is painted; a 5 m ring marks the terminal's pad

        /// <param name="radii">The pad radii to try, largest first (default ExtractRFallbacks); the first whose square fits the podium and clears the plaza's cover is taken.</param>
        public static RaidLevel Generate(int seed, int v = 1, int[] radii = null)
        {
            if (v < 1) throw new ArgumentException("voxels per metre must be 1 or more");
            var b = new B(seed, v) { Radii = radii ?? ExtractRFallbacks };
            b.Build();
            b.G.MarkAllDirty();
            return b.Lv;
        }

        sealed class B
        {
            public readonly VoxelGrid G; public readonly RaidLevel Lv = new RaidLevel(); public int[] Radii;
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

                // Rows of blocks along x, split by 20 m east-west streets; every band shares them, so streets run through.
                // Five or six rows that fill D exactly (the old loop could leave a last row 100 m deep).
                var rows = new List<int[]>(); var streets = new List<int>();
                int nr = Range(5, 7), each = (D - (nr - 1) * St) / nr;
                for (int z = 0, i = 0; i < nr; i++)
                {
                    int depth = i == nr - 1 ? D - z : each + Range(-2, 3);
                    rows.Add(new[] { z, z + depth });
                    if (i < nr - 1) { z += depth; streets.Add(z); z += St; }
                }
                int n = streets.Count;
                int plazaSt = streets[Range(1, n - 1)];                       // the skybridge lands here
                int insertSt = Pct(50) ? streets[0] : streets[n - 1];
                int stairSt = streets.Find(s => s != plazaSt && s != insertSt); // the loud way up (n >= 3, so one exists)

                // Bands along x: undercity | west lane | deck pillars | ramp | east lane | civic strip | podium.
                int avA = 80 + Range(0, 17), deckX = avA + 14, deckW = DeckW, rampX = deckX + deckW;   // the ramp runs flush to the deck edge
                int avB = rampX + RampW + 20;   // the east lane beside the ramp
                int podX = avB + 44 + Range(0, 9);
                int pc = plazaSt + St / 2;                                     // plaza centre line
                int dmid = deckX + deckW / 2;                                  // the centre lane under the deck
                Lv.AvA = avA; Lv.DeckX = deckX; Lv.DeckW = deckW; Lv.AvB = avB; Lv.PodX = podX; Lv.StairSt = stairSt;
                Lv.Streets = streets.ToArray(); Lv.PlazaSt = plazaSt; Lv.InsertSt = insertSt; Lv.RampX = rampX;

                // ---- Undercity: fewer, bigger shacks, two deep on every row, awnings and neon on the street faces. An empty lot or
                // a 14 to 24 m yard between neighbours is an alley a mech can use; no 3 m gaps, no slots a mech cannot enter.
                byte[] shackWalls = { Ink.Cream, Ink.Rust, Ink.Ochre, Ink.Slate, Ink.Cream };
                foreach (var row in rows)
                {
                    int z0 = row[0], z1 = row[1], mid = (z0 + z1) >> 1;
                    int[][] halves = z1 - z0 >= 20 ? new[] { new[] { z0, mid, -1 }, new[] { mid, z1, 1 } } : new[] { new[] { z0, z1, 0 } };
                    foreach (var hv in halves)
                    {
                        int a = hv[0], bb = hv[1], face = hv[2]; bool edge = face < 0 && a == 0 || face > 0 && bb == D;   // the half that backs onto the map edge
                        for (int x = 0; x < avA - 4 - 16;)                     // a 4 m kerb is left along the avenue
                        {
                            int w = Math.Min(Range(18, 33), avA - 4 - x), h = Range(7, 21);
                            if (!edge && Pct(25)) { x += w; continue; }        // an empty lot (never on the map-edge wall: it would be a closed courtyard)
                            byte wall = shackWalls[Range(0, shackWalls.Length)];
                            Box(x, 0, a, w, h, bb - a, wall);
                            Box(x, h, a, w, 1, bb - a, Pick(Ink.Slate, Ink.Slate, Ink.Rust, Ink.AwnTeal));
                            Windows(x, 0, a, w, bb - a, h, Ink.WinWarm, 30);
                            int fz = face < 0 ? a - 2 : bb;
                            bool streetSide = face < 0 ? a > 0 : face > 0 && bb < D;
                            if (streetSide && Pct(30)) Box(x + 1, 4, fz, w - 2, 1, 2, Pick(Ink.AwnRed, Ink.AwnTeal));
                            if (streetSide && Pct(20)) { int sz = face < 0 ? a - 1 : bb, sh = Range(4, 9); Box(x + w - 1, 7, sz, 1, sh, 1, Pick(Ink.NeonPink, Ink.NeonCyan)); }
                            if (Pct(30)) Box(x + 1, h + 1, a + 1, 3, 3, 3, Pick(Ink.Rail, Ink.Rust));   // tank or AC unit
                            x += w + (!edge && Pct(30) ? Range(14, 25) : 0);
                        }
                    }
                }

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
                int tz = Range(0, D - 60);
                for (int k = 0; k < 2; k++)                                    // a parked tram, two cars
                {
                    Box(deckX + 3, DeckY, tz + k * 28, 5, 5, 26, Ink.Tram);
                    Box(deckX + 3, DeckY + 3, tz + k * 28 + 1, 5, 1, 24, Ink.WinCyan);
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

                // ---- Civic strip: mid-rise offices between the avenue and the podium wall, with open lots between them.
                foreach (var row in rows)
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

                // Plaza with the hologram plinth (an uplink), the vault tower east of it, and the extraction pad on the far edge.
                int plW = 80, plD = 80, plX = podX, plZ = Math.Max(2, Math.Min(D - plD - 2, pc - plD / 2));
                reserved.Add(new[] { plX, plZ, plW, plD }); reserved.Add(new[] { podX, stairSt - 1, 2 * PodY + 2, St + 2 });
                for (int x = plX + 2; x < plX + plW - 2; x++) { Box(x, PodY - 1, plZ + 2, 1, 1, 1, Ink.Lane); Box(x, PodY - 1, plZ + plD - 3, 1, 1, 1, Ink.Lane); }
                int hx = plX + plW / 2;
                Box(hx - 7, PodY, pc - 7, 14, 1, 14, Ink.Stone);
                Box(hx - 6, PodY + 1, pc - 6, 12, 1, 12, Ink.Holo);
                Box(hx - 6, PodY + 7, pc, 12, 5, 1, Ink.Holo);
                AddMark(MarkKind.Uplink, hx, PodY + 1, pc);
                AddMark(MarkKind.Turret, plX + 2, PodY, plZ + 2); AddMark(MarkKind.Turret, plX + plW - 3, PodY, plZ + plD - 3);
                var cover = new List<int[]>();   // the plaza's cover boxes (x, z, w, d: with the tree crown), so the pad can keep clear of them
                // Cover in the plaza: a few waist-high planters and barriers either side of the approach, the fight happens here.
                // Few and apart: the boss charges across this floor.
                for (int i = 0; i < 4; i++)
                    foreach (int side in new[] { -1, 1 })
                    {
                        if (!Pct(60)) continue;
                        int cx = plX + 10 + 17 * i + Range(0, 4), cz = pc + side * Range(16, 30); bool big = Pct(40);
                        if (Math.Abs(cx - hx) < 14 && Math.Abs(cz - pc) < 14) continue;
                        Box(cx, PodY, cz, big ? 6 : 5, big ? 5 : 3, big ? 3 : 5, big ? Ink.Stone : Ink.Garden);
                        cover.Add(new[] { cx, cz, 6, 6 });
                        if (!big && Pct(60)) Ball(cx + 2, PodY + 6, cz + 2, 3, Ink.Tree);
                    }

                // The extraction pad goes down BEFORE the vault (GDD-D109: its 94 m reserve overlaps the vault tower's x range, so the vault moves off it in z).
                int exR = Radii[Radii.Length - 1];
                foreach (int tryR in Radii)
                {
                    int tS = 2 * tryR + 4, tZ = insertSt == streets[0] ? D - tS - 6 : 6, tX = L - tS - 4; bool clear = tX - PadMargin >= podX && tZ - PadMargin >= 0 && tZ + tS + PadMargin <= D;
                    foreach (var cv in cover) if (Overlaps(new[] { tX - PadMargin, tZ - PadMargin, tS + 2 * PadMargin, tS + 2 * PadMargin }, cv[0], cv[1], cv[2], cv[3])) { clear = false; break; }
                    if (clear) { exR = tryR; break; }
                }
                Lv.ExtractR = exR;
                int pS = 2 * exR + 4, padZ = insertSt == streets[0] ? D - pS - 6 : 6, padX = L - pS - 4;
                int vS = 36, vx = plX + plW, vH = Range(60, 85), vz = Math.Max(0, Math.Min(D - vS, pc - vS / 2));
                if (vx < padX + pS + PadMargin && vx + vS > padX - PadMargin && vz < padZ + pS + PadMargin && vz + vS > padZ - PadMargin)   // the tower would stand on the pad: slide it along z to the pad's edge nearer the plaza street
                    vz = padZ < D / 2 ? padZ + pS + PadMargin : padZ - PadMargin - vS;
                int vc = vz + vS / 2;                                           // the vault door's z
                Box(vx, PodY, vz, vS, vH - PodY, vS, Ink.Cream);
                for (int y = PodY + 8; y < vH - 2; y += 8) Box(vx - 1, y, vz - 1, vS + 2, 1, vS + 2, Ink.Indigo);   // ink bands
                Box(vx + 8, vH, vz + 8, vS - 16, 3, vS - 16, Ink.Stone);
                Box(vx + vS / 2 - 1, vH + 3, vz + vS / 2 - 1, 2, Math.Min(8, H - vH - 4), 2, Ink.Rail);          // mast
                Box(vx, PodY, vc - 6, 1, 14, 12, Ink.Vault);
                Box(vx - 1, PodY + 4, vc + 7, 1, 1, 1, Ink.NeonCyan);                                            // biometric scanner
                AddMark(MarkKind.Vault, vx - 1, PodY, vc);
                reserved.Add(new[] { vx, vz, vS, vS });

                // The extraction point (GDD-D101, D103, D109): a 2 x R + 4 m reserve (94 m for the 45 m zone; was 64 m, and the 36 m helipad) keeps the whole zone's floor clear;
                // the uplink terminal stands on its centre (drawn by the view, no voxels), with a TerminalPadR ring painted round its foot (plain look).
                int ecx = padX + pS / 2, ecz = padZ + pS / 2, rIn = (2 * TerminalPadR - 1) * (2 * TerminalPadR - 1), rOut = (2 * TerminalPadR + 1) * (2 * TerminalPadR + 1);
                for (int x = padX; x < padX + pS; x++)
                    for (int z = padZ; z < padZ + pS; z++)
                    {
                        int ddx = 2 * x + 1 - 2 * ecx, ddz = 2 * z + 1 - 2 * ecz, dd = ddx * ddx + ddz * ddz;   // twice the distance from the centre to the cell's middle, squared
                        if (dd >= rIn && dd < rOut) Box(x, PodY - 1, z, 1, 1, 1, Ink.PadPaint);
                    }
                Lv.Extract = new[] { ecx, PodY, ecz };
                AddMark(MarkKind.Extract, padX + pS / 2, PodY, padZ + pS / 2);
                reserved.Add(new[] { padX - 2, padZ - 2, pS + 4, pS + 4 });
                // A walkway from the plaza, past the vault's west face, along to the pad, kept clear of towers.
                int wz0 = Math.Min(pc, padZ), wz1 = Math.Max(pc, padZ + pS);
                reserved.Add(new[] { vx - St, wz0, St, wz1 - wz0 }); reserved.Add(new[] { vx - St, padZ, Math.Max(0, padX - vx + St), pS });

                // Podium towers on the rows, with 20 m walkways between them, rooftop gardens and glass skywalks.
                byte[] towerWalls = { Ink.Stone, Ink.Cream, Ink.Indigo, Ink.Glass };
                foreach (var row in rows)
                {
                    int z0 = row[0], z1 = row[1];
                    int prevX1 = -1, prevH = 0;
                    for (int x = podX + 2; x < L - 8;)
                    {
                        int w = Math.Min(Range(30, 53), L - x), d = z1 - z0;
                        var bl = Blocker(x, z0, w, d);
                        if (bl != null && bl[0] - x < 28) { x = bl[0] + bl[2] + 2; prevX1 = -1; continue; }
                        if (bl != null) w = bl[0] - x - 2;
                        if (!Pct(70)) { x += w + St; prevX1 = -1; continue; }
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
                int cross = Gap(rz - 10);                                      // a z between two pillar pairs, in front of the ramp foot
                AddMark(MarkKind.Patrol, avA - 24, 0, iz); AddMark(MarkKind.Patrol, dmid, 0, cross);
                AddMark(MarkKind.Patrol, dmid, DeckY, pc); AddMark(MarkKind.Patrol, hx + 12, PodY, pc + 14);
                AddMark(MarkKind.Turret, rampX + RampW - 3, DeckY, rz + 2 * DeckY + 10);
                Lv.Route = new[]
                {
                    new[] { ix, 0, iz }, new[] { dmid, 0, iz }, new[] { dmid, 0, cross }, new[] { rampX + RampW / 2, 0, cross },
                    new[] { rampX + RampW / 2, DeckY, rampTopZ }, new[] { dmid, DeckY, rampTopZ }, new[] { dmid, DeckY, pc },
                    new[] { podX + 2, PodY, pc }, new[] { hx - 12, PodY, pc }, new[] { vx - 3, PodY, pc }, new[] { vx - 6, PodY, padZ + pS / 2 },
                    new[] { padX + pS / 2, PodY, padZ + pS / 2 },
                };
                Lv.StairTop = new[] { podX + 2 * PodY + 2, PodY, stairSt + St / 2 };
                Lv.StairFoot = new[] { podX - 3, 0, stairSt + St / 2 };
            }

            // The middle of the gap between two pillar pairs nearest z (pairs stand at z = 8, 24, 40 ...).
            static int Gap(int z) => 16 + 16 * Math.Max(0, (z - 8) >> 4);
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
