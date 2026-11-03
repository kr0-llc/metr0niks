using System.Collections.Generic;
using Metr0niks.CityLab;
using Metr0niks.RaidLab;

namespace Metr0niks.MetroLab
{
    // A box in metres, half-open [X0, X1) x [Y0, Y1) x [Z0, Z1). Y1 <= 0 paints the street layer.
    // Macro boxes are solid for the nav nodes (pillars, viaduct, sky bridges, the mast); the rest is cover and props.
    public struct Box
    {
        public int X0, Y0, Z0, X1, Y1, Z1; public byte Colour; public bool Macro;
        public bool Nav;   // a deck: its top carries macro nav nodes (network decks, platforms)
        public Box(int x0, int y0, int z0, int x1, int y1, int z1, byte colour, bool macro = false)
        { X0 = x0; Y0 = y0; Z0 = z0; X1 = x1; Y1 = y1; Z1 = z1; Colour = colour; Macro = macro; Nav = false; }
        public bool Overlaps(Box b, int margin) =>
            X0 - margin < b.X1 && b.X0 < X1 + margin && Z0 - margin < b.Z1 && b.Z0 < Z1 + margin;
    }

    // A flat ring or disc around (CX, CZ): R0 <= r < R1 metres, from Y0 to Y1 (Y1 <= 0 paints the street layer).
    public struct Disc
    {
        public int CX, CZ, R0, R1, Y0, Y1; public byte Colour; public bool Macro;
        public Disc(int cx, int cz, int r0, int r1, int y0, int y1, byte colour, bool macro = false)
        { CX = cx; CZ = cz; R0 = r0; R1 = r1; Y0 = y0; Y1 = y1; Colour = colour; Macro = macro; }
    }

    // A solid run in one column, in metres [Bottom, Top).
    public struct Span
    {
        public int Bottom, Top; public byte Colour;
        public Span(int b, int t, byte c) { Bottom = b; Top = t; Colour = c; }
    }

    // An integer hemisphere on the street (the plaza's domes).
    public struct Dome
    {
        public int CX, CZ, R, LotId;
        public Dome(int cx, int cz, int r) { CX = cx; CZ = cz; R = r; LotId = 0; }
    }

    public sealed class Avenue
    {
        public const int Width = 120, WallDepth = 56;
        public int X0, Z0, X1, Z1;   // the 120 m clear canyon floor
        public int Dir;              // +1: the plaza is past X1, -1: past X0
        public int ViaductZ0, ViaductZ1;
        public int Bridges, Trams, Barriers;
        public int Length => X1 - X0;
        public int CentreZ => (Z0 + Z1) / 2;
        public int NearX => Dir > 0 ? X1 - 4 : X0 + 4;   // the plaza end
        public int FarX => Dir > 0 ? X0 + 4 : X1 - 4;
    }

    public sealed class Plaza
    {
        public const int R = 152, FloorR = 160, ClearR = 144, Zone = 288;
        public int CX, CZ;
        public int Domes, Plinths;
    }

    // The stacked interchange: a stadium-shaped helix in a 384 m square. Bottom arcs (z < ZB) carry decks 1 and 3,
    // top arcs (z >= ZT) decks 2 and 4, the left lane ramps 0-24 and 48-72, the right lane 24-48 and 72-96.
    // Deck 3 also throws a straight spur across the infield; its last span broke and rests on deck 2.
    public sealed class Interchange
    {
        public const int Size = 384, R = 104, Half = 24, Thick = 4;
        public const int RIn = R - Half, ROut = R + Half;
        public static readonly int[] Tops = { 24, 48, 72, 96 };
        public int X0, Z0;
        public int XM, ZB, ZT, S;          // stadium centre line, arc centres and straight length
        public int SpurX0, SpurX1, StubZ0, TiltZ0, TiltZ1, LandZ1, L;
        public int FlyX0, FlyX1, FlyZ0, FlyZ1;   // the flyover: deck-2 level road crossing the infield and over decks 1 and 3
        public int ArcStep, LaneStep;      // pillar spacing: degrees on the arcs, metres on the lanes
        public int X1 => X0 + Size;
        public int Z1 => Z0 + Size;

        // Every slab over the column at (x2, z2), in half-metres, as metre spans.
        public void Spans(int x2, int z2, List<Span> o)
        {
            int dx = x2 - 2 * XM;
            if (z2 < 2 * ZB)
            {
                long dz = z2 - 2 * ZB, d = (long)dx * dx + dz * dz;
                if (d >= 4L * RIn * RIn && d < 4L * ROut * ROut) { Slab(o, 24, Ink.Deck); Slab(o, 72, Ink.Deck); }
            }
            else if (z2 >= 2 * ZT)
            {
                long dz = z2 - 2 * ZT, d = (long)dx * dx + dz * dz;
                if (d >= 4L * RIn * RIn && d < 4L * ROut * ROut) { Slab(o, 48, Ink.Deck); Slab(o, 96, Ink.Deck); }
            }
            else
            {
                if (dx >= -2 * ROut && dx < -2 * RIn)
                {
                    int h = 24 * (2 * ZT - z2) / (2 * S);          // 0 at the top end, 24 where it meets deck 1
                    Slab(o, h, Ink.Deck); Slab(o, h + 48, Ink.Deck);
                }
                else if (dx >= 2 * RIn && dx < 2 * ROut)
                {
                    int h = 24 + 24 * (z2 - 2 * ZB) / (2 * S);     // 24 at deck 1, 48 at deck 2
                    Slab(o, h, Ink.Deck); Slab(o, h + 48, Ink.Deck);
                }
            }
            // the flyover at 48 runs from deck 2 across the infield and out over the bottom arc,
            // between deck 1 (24) and deck 3 (72) with 20 m clear above and below
            if (x2 >= 2 * FlyX0 && x2 < 2 * FlyX1 && z2 >= 2 * FlyZ0 && z2 < 2 * FlyZ1) Slab(o, 48, Ink.Deck);
            if (x2 >= 2 * SpurX0 && x2 < 2 * SpurX1)
            {
                if (z2 >= 2 * StubZ0 && z2 < 2 * TiltZ0) Slab(o, 72, Ink.Deck);
                else if (z2 >= 2 * TiltZ0 && z2 < 2 * TiltZ1) Slab(o, 72 - 24 * (z2 - 2 * TiltZ0) / (2 * L), Ink.Rust);
                else if (z2 >= 2 * TiltZ1 && z2 < 2 * LandZ1) Slab(o, 48, Ink.Rust);
            }
        }

        static void Slab(List<Span> o, int top, byte c)
        {
            if (top <= 0) return;
            o.Add(new Span(System.Math.Max(0, top - Thick), top, c));
        }

        public bool Contains(int x, int z) => x >= X0 && x < X1 && z >= Z0 && z < Z1;
    }

    // Places the three areas (plan Rng, in the plan's fixed order) and details them (each from its own feature Rng).
    public static class MetroAreas
    {
        public const int AvenueId = 900001, PlazaId = 900002, InterchangeId = 900003;

        public static void Place(MetroPlan p, ref Rng rng)
        {
            int S = p.SizeX, SZ = p.SizeZ; var st = p.Settings;
            // The avenue and plaza share one band; the interchange sits in the other half of the city.
            bool flip = rng.Range(0, 2) == 1;
            int za = 264 + 8 * rng.Range(0, 21);                       // avenue Z0 before the flip, 264..424
            int lo = za + 412, zi = lo + 8 * rng.Range(0, (SZ - 416 - lo) / 8 + 1);
            int dir = rng.Range(0, 2) == 0 ? 1 : -1;
            int len = System.Math.Min(768 + 8 * rng.Range(0, 25), (S - 504) / 8 * 8);   // clamps to fit small cities
            int xs;
            if (S <= DefaultCore)
                xs = 32 + 8 * rng.Range(0, (S - 32 - 32 - len - 440) / 8 + 1);
            else
            {
                // one capital, in the middle third of the length: the plaza centre lands in [L/3, 2L/3]
                int pcx = S / 3 + 8 * rng.Range(0, S / 3 / 8 + 1);
                len = System.Math.Min(len, (dir > 0 ? pcx - Plaza.R - 32 : S - pcx - Plaza.R - 32) / 8 * 8);
                xs = dir > 0 ? pcx - Plaza.R - len : S - (pcx + Plaza.R + len);
            }
            int xi = 32 + 8 * rng.Range(0, (S - 64 - Interchange.Size) / 8 + 1);
            int sLen = 96 + 16 * rng.Range(0, 3);
            int tilt = 96 + 16 * rng.Range(0, 3);
            int domes = 2 + rng.Range(0, 2);
            var domeR = new int[domes];
            for (int i = 0; i < domes; i++) domeR[i] = 40 + 8 * rng.Range(0, 4);

            var av = p.Avenue = new Avenue { Dir = dir };
            av.Z0 = flip ? SZ - (za + Avenue.Width) : za; av.Z1 = av.Z0 + Avenue.Width;
            if (dir > 0) { av.X0 = xs; av.X1 = xs + len; }
            else { av.X1 = S - xs; av.X0 = av.X1 - len; }
            var pz = p.Plaza = new Plaza { CX = dir > 0 ? av.X1 + Plaza.R : av.X0 - Plaza.R, CZ = av.CentreZ, Domes = domes };

            // Highways: the canyon leg must clear the plaza, its domes and the holo ring; redraw the interchange x
            // (plan Rng, at most 40 tries), else leave the canyon leg out.
            if (st.Highways != 0 && st.Legs >= 3 && st.Interchange != 0)
            {
                var dms = new List<Dome>();
                int a0 = dir > 0 ? 180 : 0; int[] sl = domes == 2 ? new[] { 120, 240 } : new[] { 90, 150, 210 };
                for (int i = 0; i < domes && st.Plaza != 0; i++)
                {
                    int ang = a0 + sl[i], d = Plaza.FloorR + domeR[i];
                    dms.Add(new Dome(pz.CX + d * Geo.Cos(ang) / 4096, pz.CZ + d * Geo.Sin(ang) / 4096, domeR[i]));
                }
                var pzc = st.Plaza != 0 ? pz : new Plaza { CX = -10000, CZ = -10000 };
                int t = 0;
                var redraw = new Rng(unchecked(p.Seed * 1000003 + MetroNetworks.CanyonId));   // its own stream: the plan's draws never depend on the highway knobs
                while (t < 40 && !MetroNetworks.CanyonClear(xi + Interchange.Size / 2, pzc, dms, av)) { xi = 32 + 8 * redraw.Range(0, (S - 64 - Interchange.Size) / 8 + 1); t++; }
                p.Net.CanyonBlocked = t == 40;
            }

            int icz = flip ? SZ - (zi + Interchange.Size) : zi;
            var ic = p.Interchange = MakeInterchange(xi, icz, sLen, tilt);
            p.Interchanges.Add(ic);
            // one more interchange per 3072 m of length, in the same band, each from its own Rng
            for (int k = 1; k < (S + 3071) / 3072 && st.Interchange != 0; k++)
            {
                var r2 = new Rng(unchecked(p.Seed * 1000003 + InterchangeId + 10 * k));
                int seg = S / ((S + 3071) / 3072);
                for (int t = 0; t < 40; t++)
                {
                    int x = 32 + 8 * r2.Range(0, (S - 64 - Interchange.Size) / 8 + 1);
                    if (t < 20) x = System.Math.Max(32, System.Math.Min(S - 32 - Interchange.Size, seg * k + 8 * r2.Range(0, System.Math.Max(1, (seg - Interchange.Size) / 8))));
                    if (p.Interchanges.Exists(o => System.Math.Abs(o.X0 - x) < Interchange.Size + 448)) continue;
                    p.Interchanges.Add(MakeInterchange(x, icz, sLen, tilt));
                    break;
                }
            }

            // Domes ring the plaza away from the avenue (a = the avenue's direction from the plaza centre).
            int a = dir > 0 ? 180 : 0;
            int[] slots = domes == 2 ? new[] { 120, 240 } : new[] { 90, 150, 210 };
            for (int i = 0; i < domes && st.Plaza != 0; i++)
            {
                int ang = a + slots[i], d = Plaza.FloorR + domeR[i];
                p.Domes.Add(new Dome(pz.CX + d * Geo.Cos(ang) / 4096, pz.CZ + d * Geo.Sin(ang) / 4096, domeR[i]));
            }

            // Reserve the cells: interchange, avenue (clear then walls), plaza floor and mouth, domes, plaza ring, tails.
            for (int cz = 0; cz < p.NZ; cz++)
                for (int cx = 0; cx < p.NX; cx++)
                {
                    int x = cx * 8 + 4, z = cz * 8 + 4, i = cz * p.NX + cx;
                    if (p.InterchangeAt(x, z) != null) { p.Reserve[i] = MetroPlan.RInterchange; p.Kind[i] = (byte)CellKind.Deck; continue; }
                    if (st.Avenue != 0 && x >= av.X0 && x < av.X1 && z >= av.Z0 && z < av.Z1) { p.Reserve[i] = MetroPlan.RAvenue; p.Kind[i] = (byte)CellKind.Avenue; continue; }
                    if (st.Avenue != 0 && x >= av.X0 && x < av.X1 && z >= av.Z0 - Avenue.WallDepth && z < av.Z1 + Avenue.WallDepth) { p.Reserve[i] = MetroPlan.RWall; continue; }
                    long dx = x - pz.CX, dz = z - pz.CZ, d2 = dx * dx + dz * dz;
                    if (st.Plaza == 0) continue;
                    bool mouth = st.Avenue != 0 && z >= av.Z0 && z < av.Z1 && (dir > 0 ? x >= av.X1 && x < pz.CX : x < av.X0 && x >= pz.CX);
                    if (d2 < (long)Plaza.FloorR * Plaza.FloorR || mouth) { p.Reserve[i] = MetroPlan.RPlaza; p.Kind[i] = (byte)CellKind.Plaza; continue; }
                    foreach (var dm in p.Domes)
                    {
                        long ex = x - dm.CX, ez = z - dm.CZ;
                        if (ex * ex + ez * ez < (long)dm.R * dm.R) { p.Reserve[i] = MetroPlan.RDome; break; }
                    }
                    if (p.Reserve[i] != 0) continue;
                    if (System.Math.Abs(dx) < Plaza.Zone && System.Math.Abs(dz) < Plaza.Zone) p.Reserve[i] = MetroPlan.RRing;
                }
            // Two street tails: from the avenue's far end and from the plaza's far side, out to the city edge.
            for (int cx = 0; cx < p.NX && st.Avenue != 0; cx++)
            {
                int x = cx * 8 + 4;
                bool tail = dir > 0 ? x < av.X0 : x >= av.X1;
                bool feed = dir > 0 ? x >= pz.CX : x < pz.CX;
                if (!tail && !feed) continue;
                for (int z = av.CentreZ - 12; z < av.CentreZ + 12; z += 8)
                {
                    int i = (z / 8) * p.NX + cx;
                    byte r = p.Reserve[i];
                    if (r == 0 || r == MetroPlan.RRing) { p.Reserve[i] = MetroPlan.RTail; p.Kind[i] = (byte)CellKind.Street; }
                }
            }
        }

        // Feature detail: boxes, discs and marks, each area from its own Rng(seed * 1000003 + featureId).
        public static void Detail(MetroPlan p)
        {
            if (p.Settings.Avenue != 0) DetailAvenue(p, new Rng(unchecked(p.Seed * 1000003 + AvenueId)));
            if (p.Settings.Plaza != 0) DetailPlaza(p, new Rng(unchecked(p.Seed * 1000003 + PlazaId)));
            if (p.Settings.Interchange != 0)
                for (int k = 0; k < p.Interchanges.Count; k++)
                    DetailInterchange(p, p.Interchanges[k], new Rng(unchecked(p.Seed * 1000003 + InterchangeId + 10 * k)), k == 0);
        }

        static void DetailAvenue(MetroPlan p, Rng rng)
        {
            var av = p.Avenue; var B = p.Boxes;
            for (int x = av.X0 + 8; x + 12 <= av.X1; x += 32) B.Add(new Box(x, 0, av.CentreZ - 1, x + 12, 0, av.CentreZ + 1, Ink.Lane));
            // tram viaduct along one side: 12 m wide, deck top at 32, pillars every 48 m
            int side = rng.Range(0, 2);
            av.ViaductZ0 = side == 0 ? av.Z0 + 4 : av.Z1 - 16; av.ViaductZ1 = av.ViaductZ0 + 12;
            bool el = p.Settings.Rail != 0;   // with the El on, Line 1 is the viaduct (raised to 40) and draws itself
            int vy = el ? 40 : 32;
            if (!el)
            {
                B.Add(new Box(av.X0, 28, av.ViaductZ0, av.X1, 32, av.ViaductZ1, Ink.Deck, true));
                B.Add(new Box(av.X0, 32, av.ViaductZ0, av.X1, 34, av.ViaductZ0 + 2, Ink.Rail, true));
                B.Add(new Box(av.X0, 32, av.ViaductZ1 - 2, av.X1, 34, av.ViaductZ1, Ink.Rail, true));
                for (int x = av.X0 + 24; x < av.X1; x += 48)
                    B.Add(new Box(x - 2, 0, av.ViaductZ0 + 4, x + 2, 28, av.ViaductZ0 + 8, Ink.Pillar, true));
            }
            // lamps every 32 m on both kerbs (outside the viaduct strip)
            for (int x = av.X0 + 16; x < av.X1; x += 32)
            {
                int zs = side == 0 ? av.ViaductZ1 + 2 : av.Z0 + 2, zn = side == 0 ? av.Z1 - 4 : av.ViaductZ0 - 4;
                B.Add(new Box(x, 0, zs, x + 2, 4, zs + 2, Ink.Slate)); B.Add(new Box(x, 4, zs, x + 2, 6, zs + 2, Ink.NeonCyan));
                B.Add(new Box(x, 0, zn, x + 2, 4, zn + 2, Ink.Slate)); B.Add(new Box(x, 4, zn, x + 2, 6, zn + 2, Ink.NeonCyan));
            }
            // sky bridges, 16 m wide, between 120 and 320 m, only where both walls stand
            int n = 3 + rng.Range(0, 4), seg = av.Length / n;
            var bridgeX = new List<int>();
            for (int i = 0; i < n; i++)
            {
                int bx = av.X0 + i * seg + 8 + 8 * rng.Range(0, System.Math.Max(1, (seg - 32) / 8));
                int y = 120 + 8 * rng.Range(0, 26);
                for (int t = 0; t < 4; t++, bx += 8)
                {
                    if (bx + 16 > av.X1) break;
                    int lowRoof = System.Math.Min(WallRoof(p, bx, av.Z0 - 4, bx + 16), WallRoof(p, bx, av.Z1 + 4, bx + 16));
                    if (lowRoof < 200) continue;
                    int yy = System.Math.Min(y, lowRoof / 8 * 8 - 16);
                    B.Add(new Box(bx, yy, av.Z0 - 8, bx + 16, yy + 6, av.Z1 + 8, Ink.Slate, true));
                    B.Add(new Box(bx, yy + 6, av.Z0 - 8, bx + 2, yy + 8, av.Z1 + 8, Ink.NeonPink, true));
                    bridgeX.Add(bx); av.Bridges++;
                    break;
                }
            }
            // never fewer than three: walk the canyon for more spots where both walls stand, 48 m from any other bridge
            for (int bx = av.X0 + 8; av.Bridges < 3 && bx + 16 <= av.X1; bx += 8)
            {
                bool near = false;
                foreach (int x in bridgeX) if (System.Math.Abs(x - bx) < 48) near = true;
                if (near) continue;
                int lowRoof = System.Math.Min(WallRoof(p, bx, av.Z0 - 4, bx + 16), WallRoof(p, bx, av.Z1 + 4, bx + 16));
                if (lowRoof < 200) continue;
                int yy = System.Math.Min(120 + 8 * rng.Range(0, 26), lowRoof / 8 * 8 - 16);
                B.Add(new Box(bx, yy, av.Z0 - 8, bx + 16, yy + 6, av.Z1 + 8, Ink.Slate, true));
                B.Add(new Box(bx, yy + 6, av.Z0 - 8, bx + 2, yy + 8, av.Z1 + 8, Ink.NeonPink, true));
                bridgeX.Add(bx); av.Bridges++;
            }
            // cover: overturned trams (24 x 6 x 8) and barrier rows (12 x 3 x 2), clear of the viaduct strip
            int cz0 = side == 0 ? av.ViaductZ1 + 8 : av.Z0 + 8, cz1 = side == 0 ? av.Z1 - 8 : av.ViaductZ0 - 8;
            var placed = new List<Box>();
            int trams = 6 + rng.Range(0, 5);
            for (int i = 0, tries = 0; i < trams && tries < 200; tries++)
            {
                int tx = av.X0 + 16 + 4 * rng.Range(0, (av.Length - 56) / 4), tz = cz0 + 2 * rng.Range(0, (cz1 - cz0 - 8) / 2);
                var b = new Box(tx, 0, tz, tx + 24, 6, tz + 8, Ink.Tram);
                if (Clashes(placed, b, 12)) continue;
                placed.Add(b); B.Add(b); B.Add(new Box(tx, 2, tz - 1, tx + 24, 4, tz, Ink.WinCyan));
                i++; av.Trams++;
            }
            int bars = 8 + rng.Range(0, 7);
            for (int i = 0, tries = 0; i < bars && tries < 200; tries++)
            {
                bool alongX = rng.Range(0, 2) == 0;
                int bx = av.X0 + 16 + 2 * rng.Range(0, (av.Length - 44) / 2), bz = cz0 + 2 * rng.Range(0, (cz1 - cz0 - 12) / 2);
                var b = alongX ? new Box(bx, 0, bz, bx + 12, 3, bz + 2, Ink.Ochre) : new Box(bx, 0, bz, bx + 2, 3, bz + 12, Ink.Ochre);
                if (Clashes(placed, b, 12)) continue;
                placed.Add(b); B.Add(b);
                i++; av.Barriers++;
            }
            // trams parked on the viaduct
            for (int x = av.X0 + 40 + 8 * rng.Range(0, 8); x + 24 < av.X1; x += 160 + 8 * rng.Range(0, 12))
            {
                B.Add(new Box(x, vy, av.ViaductZ0 + 3, x + 24, vy + 6, av.ViaductZ1 - 3, Ink.Tram, !el));
                B.Add(new Box(x, vy + 2, av.ViaductZ0 + 2, x + 24, vy + 4, av.ViaductZ1 - 2, Ink.WinCyan, !el));
            }
            // neon signs on the canyon faces: a panel on each podium, a tall blade on the tower above it
            foreach (var lot in p.Lots)
            {
                if (lot == null || lot.Kind != LotKind.Wall) continue;
                bool south = lot.Z1 <= av.Z0;
                byte c = rng.Range(0, 2) == 0 ? Ink.NeonPink : Ink.NeonCyan;
                int podium = lot.Roof / 3 / 4 * 4, w = lot.X1 - lot.X0;
                int px = lot.X0 + 4, pw = System.Math.Max(16, w - 8 - 8 * rng.Range(0, 2));
                int py = 10 + 2 * rng.Range(0, 4);
                if (podium > py + 8 && w >= 24)
                {
                    int zf = south ? av.Z0 : av.Z1 - 2;
                    B.Add(new Box(px, py, zf, px + pw, py + 4, zf + 2, c));
                }
                int bxx = lot.X0 + 8 * rng.Range(0, System.Math.Max(1, w / 8 - 1)), by = podium + 12 + 4 * rng.Range(0, 4);
                int zb = south ? av.Z0 - 8 : av.Z1 + 6;
                if (by + 30 < lot.Roof) B.Add(new Box(bxx + 2, by, zb, bxx + 6, by + 28, zb + 2, c == Ink.NeonPink ? Ink.NeonCyan : Ink.NeonPink));
            }
            // a hologram ring hung over the avenue's middle, facing down its length
            {
                int hx = av.X0 + av.Length / 2, hy = 96;
                foreach (int r in new[] { 36, 24 })
                    for (int a = 0; a < 360; a += r == 36 ? 5 : 7)
                    {
                        int z = av.CentreZ + r * Geo.Cos(a) / 4096, y = hy + r * Geo.Sin(a) / 4096;
                        B.Add(new Box(hx, y - 2, z - 2, hx + 4, y + 2, z + 2, Ink.Holo));
                    }
            }
            p.Marks.Add(new Mark(MarkKind.AvenueNear, av.NearX, 0, av.CentreZ));
            p.Marks.Add(new Mark(MarkKind.AvenueFar, av.FarX, 0, av.CentreZ));
        }

        static int WallRoof(MetroPlan p, int x0, int z, int x1)
        {
            int lo = int.MaxValue;
            for (int x = x0; x < x1; x += 8)
            {
                int i = p.CellIndex(x, z);
                if (p.Kind[i] != (byte)CellKind.Lot || p.LotId[i] == 0) return 0;
                lo = System.Math.Min(lo, (int)p.Roof[i]);
            }
            return lo;
        }

        static bool Clashes(List<Box> list, Box b, int margin)
        {
            foreach (var o in list) if (o.Overlaps(b, margin)) return true;
            return false;
        }

        static void DetailPlaza(MetroPlan p, Rng rng)
        {
            var pz = p.Plaza; var D = p.Discs;
            D.Add(new Disc(pz.CX, pz.CZ, 138, 142, 0, 0, Ink.Lane));
            D.Add(new Disc(pz.CX, pz.CZ, 18, 20, 0, 0, Ink.Holo));                  // the Holo ring
            D.Add(new Disc(pz.CX, pz.CZ, 0, 12, 0, 4, Ink.Podium, true));           // plinth
            D.Add(new Disc(pz.CX, pz.CZ, 0, 3, 4, 36, Ink.Slate, true));            // mast
            D.Add(new Disc(pz.CX, pz.CZ, 12, 16, 30, 32, Ink.Holo, true));          // projector halo
            int n = 8 + rng.Range(0, 5);
            for (int i = 0; i < n; i++)
            {
                int a = i * 360 / n + rng.Range(-6, 7);
                int r = (i & 1) == 0 ? 56 + 8 * rng.Range(0, 4) : 96 + 8 * rng.Range(0, 4);
                int cx = pz.CX + r * Geo.Cos(a) / 4096, cz = pz.CZ + r * Geo.Sin(a) / 4096;
                p.Boxes.Add(new Box(cx - 8, 0, cz - 8, cx + 8, 6, cz + 8, Ink.Stone));
                p.Boxes.Add(new Box(cx - 8, 6, cz - 8, cx + 8, 7, cz + 8, Ink.NeonPink));
                pz.Plinths++;
            }
            p.Marks.Add(new Mark(MarkKind.Projector, pz.CX, 0, pz.CZ));
            p.Marks.Add(new Mark(MarkKind.HoloRing, pz.CX - p.Avenue.Dir * 20, 0, pz.CZ));
        }

        const int DefaultCore = MetroPlan.DefaultSize;

        static Interchange MakeInterchange(int xi, int z0, int sLen, int tilt)
        {
            var ic = new Interchange { X0 = xi, Z0 = z0, S = sLen, L = tilt };
            ic.XM = ic.X0 + Interchange.Size / 2;
            ic.ZB = ic.Z0 + Interchange.Size / 2 - sLen / 2; ic.ZT = ic.ZB + sLen;
            ic.SpurX0 = ic.XM - 24; ic.SpurX1 = ic.XM + 24;
            ic.StubZ0 = ic.ZB - Interchange.RIn - 8;
            ic.LandZ1 = ic.ZT + Interchange.RIn + 16;
            ic.TiltZ1 = ic.ZT + Interchange.RIn - 16;
            ic.TiltZ0 = ic.TiltZ1 - tilt;
            ic.FlyX0 = ic.XM - 72; ic.FlyX1 = ic.XM - 32;
            ic.FlyZ0 = ic.ZB - Interchange.ROut + 8; ic.FlyZ1 = ic.ZT + Interchange.RIn + 16;
            return ic;
        }

        static void DetailInterchange(MetroPlan p, Interchange ic, Rng rng, bool marks)
        {
            var B = p.Boxes;
            ic.ArcStep = 26 + rng.Range(0, 10);
            ic.LaneStep = 48 + 8 * rng.Range(0, 3);
            const int R = Interchange.R;
            for (int a = 180 + ic.ArcStep / 2; a < 360; a += ic.ArcStep)
            {
                int x = ic.XM + R * Geo.Cos(a) / 4096, z = ic.ZB + R * Geo.Sin(a) / 4096;
                Pillar(B, x, z, 0, 20);
                if (x + 4 > ic.FlyX0 && x - 4 < ic.FlyX1) { Pillar(B, x, z, 24, 44); Pillar(B, x, z, 48, 68); }   // through the flyover
                else Pillar(B, x, z, 24, 68);
            }
            for (int z = ic.ZB - Interchange.RIn + 24; z < ic.ZT + Interchange.RIn - 16; z += 48) Pillar(B, (ic.FlyX0 + ic.FlyX1) / 2, z, 0, 44);
            for (int a = ic.ArcStep / 2; a < 180; a += ic.ArcStep)
            {
                int x = ic.XM + R * Geo.Cos(a) / 4096, z = ic.ZT + R * Geo.Sin(a) / 4096;
                Pillar(B, x, z, 0, 44); Pillar(B, x, z, 48, 92);
            }
            for (int z = ic.ZB + ic.LaneStep / 2; z < ic.ZT; z += ic.LaneStep)
            {
                int hl = 24 * (ic.ZT - z) / ic.S, hr = 24 + 24 * (z - ic.ZB) / ic.S;
                Pillar(B, ic.XM - R, z, 0, hl - 4); Pillar(B, ic.XM - R, z, hl, hl + 44);
                Pillar(B, ic.XM + R, z, 0, hr - 4); Pillar(B, ic.XM + R, z, hr, hr + 44);
            }
            for (int z = ic.TiltZ0 - 24; z > ic.ZB - Interchange.RIn + 8; z -= 48) Pillar(B, ic.XM, z, 0, 68);
            B.Add(new Box(ic.SpurX0, 72, ic.TiltZ0 - 2, ic.SpurX1, 74, ic.TiltZ0, Ink.Rust));   // the snapped joint
            if (!marks) return;
            for (int k = 0; k < 4; k++)
                p.Marks.Add(new Mark(MarkKind.Deck, ic.XM, Interchange.Tops[k], (k & 1) == 0 ? ic.ZB - R : ic.ZT + R));
            p.Marks.Add(new Mark(MarkKind.Flyover, (ic.FlyX0 + ic.FlyX1) / 2, 48, ic.ZB - R));
            p.Marks.Add(new Mark(MarkKind.BrokenTop, ic.XM, 72, ic.TiltZ0 - 8));
            p.Marks.Add(new Mark(MarkKind.BrokenFoot, ic.XM, 48, ic.TiltZ1 + 4));
        }

        static void Pillar(List<Box> b, int x, int z, int y0, int y1)
        {
            if (y1 - y0 < 2) return;
            b.Add(new Box(x - 4, y0, z - 4, x + 4, y1, z + 4, Ink.Pillar, true));
        }
    }

    public static class Geo
    {
        // sin(d) x 4096 for whole degrees 0..90 (integer table so plans hash the same everywhere).
        static readonly int[] Sin4096 =
        {
            0, 71, 143, 214, 286, 357, 428, 499, 570, 641, 711, 782, 852, 921, 991, 1060, 1129, 1198, 1266, 1334, 1401,
            1468, 1534, 1600, 1666, 1731, 1796, 1860, 1923, 1986, 2048, 2110, 2171, 2231, 2290, 2349, 2408, 2465, 2522,
            2578, 2633, 2687, 2741, 2793, 2845, 2896, 2946, 2996, 3044, 3091, 3138, 3183, 3228, 3271, 3314, 3355, 3396,
            3435, 3474, 3511, 3547, 3582, 3617, 3650, 3681, 3712, 3742, 3770, 3798, 3824, 3849, 3873, 3896, 3917, 3937,
            3956, 3974, 3991, 4006, 4021, 4034, 4046, 4056, 4065, 4074, 4080, 4086, 4090, 4094, 4095, 4096,
        };

        public static int Sin(int deg)
        {
            deg %= 360; if (deg < 0) deg += 360;
            if (deg <= 90) return Sin4096[deg];
            if (deg <= 180) return Sin4096[180 - deg];
            if (deg <= 270) return -Sin4096[deg - 180];
            return -Sin4096[360 - deg];
        }

        public static int Cos(int deg) => Sin(deg + 90);

        // Floor of sqrt(n) for n >= 0, exact.
        public static int Isqrt(long n)
        {
            if (n <= 0) return 0;
            long s = (long)System.Math.Sqrt(n);
            while (s * s > n) s--;
            while ((s + 1) * (s + 1) <= n) s++;
            return (int)s;
        }

        public static int FloorDiv(int a, int b) => a >= 0 ? a / b : -((-a + b - 1) / b);
        public static int CeilDiv(int a, int b) => -FloorDiv(-a, b);
    }
}
