using System.Collections.Generic;
using Metr0niks.MetroLab.GenBase;

namespace Metr0niks.MetroLab
{
    // Showcase Street, Stage 1 (design/city-planning.md section 8): one straight street, hand-laid, x 400 to 1904, every built
    // row of section 4 standing once at true scale. It fills the same plan fields the generator fills (Lots with a Use, Sites,
    // Net, Boxes, Discs) on a blank plan, reuses the generator's builders, then calls the same BuildNav and BuildBuckets, so
    // chunks, skyline, ink and overlays need no change. No seed; every integer is written here or drawn from Rng(Seed * 1000003 + id).
    public static class MetroShowcase
    {
        const int A = ShowcaseManifest.Axis;
        public const int BazaarId = 940001, ChopId = 940002, MarketId = 940003, TenementId = 940004, CrownId = 940005, PlinthId = 940006, MegaId = 940007;
        static int Z(int rel) => A + rel;
        public const int CrownTop = 600, HqTop = 352, MegaTop = 200, TunnelWall = 64, PortalDepth = 64, BackdropEdge = 64;

        public static MetroSettings Settings()
        {
            var s = MetroSettings.Default(4);
            s.Length = ShowcaseManifest.PlotX; s.Width = ShowcaseManifest.PlotZ;
            s.Avenue = 0; s.Plaza = 0; s.Interchange = 0; s.Highways = 0; s.Districts = 0; s.Rail = 1; s.Metro = 0; s.Trams = 0;
            s.Neon = 0;   // no lot carries a neon strip: pink and cyan sit on the rows that own them, never by a dice roll
            return s;
        }

        public static MetroPlan Build()
        {
            var p = MetroPlan.Blank(Settings());
            var g = p.Gallery = new ShowcaseInfo();
            p.YMax = 640;   // the Crown reaches 600 m
            p.Avenue = new Avenue(); p.Plaza = new Plaza { CX = -10000, CZ = -10000 }; p.Interchange = new Interchange();
            p.Net.Ground = p.Net.Node(NodeKind.Ground, 0, 0, 0);

            Street(p);
            Rail(p, g);
            Own(p, g, 2, () => PlinthStretch(p, g, ShowcaseManifest.Stretches[0], 400, 640));
            Own(p, g, 4, () => Bazaar(p));
            Own(p, g, 5, () => ChopShop(p));
            Own(p, g, 6, () => Market(p));
            Own(p, g, 7, () => Tenement(p));
            Own(p, g, 9, () => Kiosk(p));
            Own(p, g, 10, () => Megablock(p));
            Own(p, g, 11, () => Blocks(p));
            Own(p, g, 13, () => Post(p));
            ElPillars(p);
            Own(p, g, 8, () => Junction(p));
            Own(p, g, 14, () => Spire(p));
            Own(p, g, 15, () => SiteRow(p, SiteKind.Factory, 1152, 36, 1344, 292));
            Own(p, g, 16, () => SiteRow(p, SiteKind.Data, 1360, 36, 1552, 228));
            Own(p, g, 17, () => SiteRow(p, SiteKind.Power, 1152, -420, 1536, -36));
            Own(p, g, 18, () => BaseRow(p));
            Own(p, g, 19, () => HospitalRow(p));
            Own(p, g, 20, () => HqRow(p));
            Own(p, g, 21, () => Crown(p));
            Own(p, g, 26, () => Ends(p, g));
            PlinthRest(p, g);
            Walls(p);
            Lamps(p);
            Backdrop(p, g);

            MetroRail.CapRoofs(p);
            MetroNetworks.Build(p);
            RemovePillarsIn(p, ShowcaseManifest.CrossX - 2, 0, ShowcaseManifest.CrossX + ShowcaseManifest.ElW + 2, PortalDepth);   // the tunnels are solid: no pillar through their mass
            RemovePillarsIn(p, ShowcaseManifest.CrossX - 2, ShowcaseManifest.PlotZ - PortalDepth, ShowcaseManifest.CrossX + ShowcaseManifest.ElW + 2, ShowcaseManifest.PlotZ);
            MetroRail.Detail(p);
            Own(p, g, 3, () => Terminal(p));
            for (int i = 0; i < p.NX * p.NZ; i++)   // the rest of the plot is ground a mech can cross (the generator's OpenLeftovers)
                if (p.Kind[i] == (byte)CellKind.Lot && p.LotId[i] == 0 && p.Reserve[i] == 0) p.Kind[i] = (byte)CellKind.Open;
            p.Marks.Add(new Mark(MarkKind.Insert, 420, 0, Z(0))); p.InsertX = 420; p.InsertZ = Z(0);
            Stops(p, g);
            p.BuildNav();
            p.BuildBuckets();
            return p;
        }

        // ---- helpers ----

        static void Own(MetroPlan p, ShowcaseInfo g, int row, System.Action build)
        {
            int b0 = p.Boxes.Count, d0 = p.Discs.Count;
            build();
            g.Owners.Add(new ShowcaseInfo.Owner { Row = row, Box0 = b0, Box1 = p.Boxes.Count, Disc0 = d0, Disc1 = p.Discs.Count });
        }

        // Axis-relative box, z from the street's axis.
        static void Bx(MetroPlan p, int x0, int y0, int rz0, int x1, int y1, int rz1, byte c, bool macro = false) =>
            p.Boxes.Add(new Box(x0, y0, Z(rz0), x1, y1, Z(rz1), c, macro));

        // Flips what a builder drew since b0 and d0 across the z range [zLo, zHi): the generator draws a front toward -z, the south side faces +z.
        static void MirrorZ(MetroPlan p, int b0, int d0, int zLo, int zHi)
        {
            int s = zLo + zHi;
            for (int k = b0; k < p.Boxes.Count; k++) { var b = p.Boxes[k]; int z0 = s - b.Z1, z1 = s - b.Z0; b.Z0 = z0; b.Z1 = z1; p.Boxes[k] = b; }
            for (int k = d0; k < p.Discs.Count; k++) { var d = p.Discs[k]; d.CZ = s - d.CZ; p.Discs[k] = d; }
        }

        static void Fill(MetroPlan p, int x0, int z0, int x1, int z1, CellKind k, byte reserve = 0)
        {
            for (int cz = z0 / 8; cz < z1 / 8; cz++)
                for (int cx = x0 / 8; cx < x1 / 8; cx++)
                {
                    int i = cz * p.NX + cx; p.Kind[i] = (byte)k; if (reserve != 0 && p.Reserve[i] == 0) p.Reserve[i] = reserve;
                }
        }

        // A lot with its cells (by cell centre), look and type. Axis-relative z.
        static Lot MakeLot(MetroPlan p, int x0, int rz0, int x1, int rz1, int roof, Use use, Zone zone, byte facade, byte window, byte bas, byte cap, int lit, bool setback = false)
        {
            var lot = p.NewLot(LotKind.Filler, x0, Z(rz0), x1, Z(rz1), roof);
            lot.Use = use; lot.Zone = zone; lot.Facade = facade; lot.Window = window; lot.Base = bas; lot.Cap = cap; lot.Lit = lit;
            lot.Neon = false; lot.Setback = setback;
            for (int cz = lot.Z0 / 8; cz < lot.Z1 / 8; cz++)
                for (int cx = lot.X0 / 8; cx < lot.X1 / 8; cx++) p.Claim(cz * p.NX + cx, lot);
            return lot;
        }

        // ---- the street: kerb to kerb, a dashed centre line, plain walls closing Stage 1's ends ----

        static void Street(MetroPlan p)
        {
            Fill(p, ShowcaseManifest.Stage1X0, Z(-ShowcaseManifest.StripHalf), ShowcaseManifest.Stage1X1, Z(ShowcaseManifest.StripHalf), CellKind.Street);
            for (int x = ShowcaseManifest.Stage1X0 + 8; x + 8 <= ShowcaseManifest.Stage1X1; x += 16) Bx(p, x, 0, -1, x + 8, 0, 1, Ink.Lane);   // painted median, no pillars in Stage 1
        }

        static void Walls(MetroPlan p)
        {
            foreach (int x in new[] { ShowcaseManifest.Stage1X0 - 16, ShowcaseManifest.Stage1X1 })
            {
                Bx(p, x, 0, -100, x + 16, 64, 100, Ink.Stone, true);
                Bx(p, x, 64, -100, x + 16, 66, 100, Ink.Slate);
            }
        }

        // Lamps 6 m tall (about a mech) every 32 m along both kerbs from x 896 on; sodium is street light only.
        static void Lamps(MetroPlan p)
        {
            for (int x = 896; x + 2 <= ShowcaseManifest.Stage1X1 - 16; x += 32)
                foreach (int rz in new[] { -26, 24 })
                {
                    Bx(p, x, 0, rz, x + 2, 5, rz + 2, Ink.Slate);
                    Bx(p, x - 1, 5, rz - 1, x + 3, 6, rz + 3, MetroInk.Sodium);
                }
        }

        // ---- the El: the terminal, the Junction station, the Cross line, the Junction's stair ----

        static void Rail(MetroPlan p, ShowcaseInfo g)
        {
            var net = p.Net; int top = MetroRail.Top;
            var l1 = net.Line("Line 1", NetKind.El, true, 416);
            var term = MetroNetworks.Flat(l1, 416, Z(-72), 512, Z(-48), top, true); term.Station = true;
            MetroNetworks.Flat(l1, 512, Z(ShowcaseManifest.ElZ0), 808, Z(ShowcaseManifest.ElZ1), top, true);
            var hall = MetroNetworks.Flat(l1, 808, Z(-72), 856, Z(24), top, true); hall.Station = true;
            var cross = net.Line("Line 2", NetKind.El, false, 0);
            MetroNetworks.Flat(cross, ShowcaseManifest.CrossX, 0, ShowcaseManifest.CrossX + ShowcaseManifest.ElW, ShowcaseManifest.PlotZ, top, false);
            int tn = net.Node(NodeKind.Terminal, 464, top, Z(-60)), jn = net.Node(NodeKind.Junction, ShowcaseManifest.CrossX + 6, top, Z(-54));
            int eS = net.Node(NodeKind.Edge, ShowcaseManifest.CrossX + 6, top, 0), eN = net.Node(NodeKind.Edge, ShowcaseManifest.CrossX + 6, top, ShowcaseManifest.PlotZ);
            l1.Nodes.Add(tn); l1.Nodes.Add(jn);
            cross.Nodes.Add(eS); cross.Nodes.Add(jn); cross.Nodes.Add(eN);
            // the Junction's stair runs south from the hall's low end, down onto open ground (40 m over 80 m)
            var st = net.Line("Stair", NetKind.Stair, false, Z(-72));
            var run = MetroNetworks.Graded(st, 848, Z(-152), 856, Z(-72), 0, top, false, true); run.Step = 4;
            int foot = net.Node(NodeKind.Landing, 852, 0, Z(-152));
            st.Nodes.Add(jn); st.Nodes.Add(foot); net.Links.Add((foot, net.Ground));
            foreach (var l in net.Lines)
                if (l.Kind == NetKind.El)
                    foreach (var r in l.Runs)
                        ReserveRun(p, r);
            g.Ends.Add(new ShowcaseInfo.End { Node = tn, Kind = EndKind.Terminal, X = 464, Z = Z(-60) });
            g.Ends.Add(new ShowcaseInfo.End { Node = jn, Kind = EndKind.Junction, X = ShowcaseManifest.CrossX + 6, Z = Z(-54) });
            g.Ends.Add(new ShowcaseInfo.End { Node = foot, Kind = EndKind.StairFoot, X = 852, Z = Z(-152) });
            g.Ends.Add(new ShowcaseInfo.End { Node = eS, Kind = EndKind.Tunnel, X = ShowcaseManifest.CrossX + 6, Z = 0 });
            g.Ends.Add(new ShowcaseInfo.End { Node = eN, Kind = EndKind.Tunnel, X = ShowcaseManifest.CrossX + 6, Z = ShowcaseManifest.PlotZ });   // no run-out on the Showcase: its overview sees both plot edges (city-planning.md section 2)
        }

        static void RemovePillarsIn(MetroPlan p, int x0, int z0, int x1, int z1) =>
            p.Boxes.RemoveAll(b => b.Colour == Ink.Pillar && b.X0 >= x0 && b.X1 <= x1 && b.Z0 >= z0 && b.Z1 <= z1);

        static void ReserveRun(MetroPlan p, Run r)   // corridors: free ground under the El is reserved, as the generator does
        {
            for (int cz = System.Math.Max(0, r.Z0 / 8); cz < System.Math.Min(p.NZ, (r.Z1 + 7) / 8); cz++)
                for (int cx = System.Math.Max(0, r.X0 / 8); cx < System.Math.Min(p.NX, (r.X1 + 7) / 8); cx++)
                {
                    int i = cz * p.NX + cx;
                    if (p.Reserve[i] == 0) p.Reserve[i] = MetroPlan.RRail;
                }
        }

        // Row 3: buffer stops at the dead end and an arched glass roof over the platform (the deck, canopy and sign come with the network).
        static void Terminal(MetroPlan p)
        {
            int y = MetroRail.Top;
            Bx(p, 416, y, -62, 420, y + 3, -50, Ink.Slate, true);                  // buffer stops
            Bx(p, 418, y + 3, -64, 422, y + 4, -48, Ink.Rust);
            for (int k = 0; k < 3; k++) Bx(p, 418 + 2 * k, y + 10 + 2 * k, -70 + 2 * k, 510 - 2 * k, y + 12 + 2 * k, -50 - 2 * k, Ink.Glass);   // the arch, in three steps up to 52
            for (int x = 424; x < 512; x += 16) Bx(p, x, y, -72, x + 2, y + 14, -70, Ink.Slate);              // ribs
        }

        // The garage's cells are not Lot, so MetroNetworks.Pillars puts no El pillar at x 588 or 636 (they would stand through its roof).
        // Three more, at x 572 and 644 either side of it and at 700 (the market's alley takes 684), keep the longest span to 72 m.
        static void ElPillars(MetroPlan p)
        {
            foreach (int x in new[] { 572, 644, 700 })
            {
                int top = MetroRail.Top - 4, z = Z((ShowcaseManifest.ElZ0 + ShowcaseManifest.ElZ1) / 2);
                p.Boxes.Add(new Box(x - 2, 0, z - 2, x + 2, top, z + 2, Ink.Pillar, true));
                p.Boxes.Add(new Box(x - 2, top - 2, Z(ShowcaseManifest.ElZ0), x + 2, top, Z(ShowcaseManifest.ElZ1), Ink.Pillar, true));
            }
        }

        // Row 8: a glass hall over the Junction, 48 x 96 m: glazed walls 12 m high with a lit cyan band, an arched glass roof, two cyan transit signs on the faces the
        // street sees, openings for the Line 1 deck (west) and the Cross line (north and south). The decks, canopy, sign and stair come with the network.
        static void Junction(MetroPlan p)
        {
            int y = MetroRail.Top;
            for (int k = 0; k < 3; k++) Bx(p, 810 + 2 * k, y + 16 + 2 * k, -70 + 2 * k, 854 - 2 * k, y + 18 + 2 * k, 22 - 2 * k, Ink.Glass);
            int cx0 = ShowcaseManifest.CrossX - 4, cx1 = ShowcaseManifest.CrossX + ShowcaseManifest.ElW + 4;   // the Cross line's opening, 20 wide
            // west: Line 1's deck comes in at z -60..-48, so z -64..-44 stays open
            GlassWall(p, 808, -72, 810, -64, y); GlassWall(p, 808, -44, 810, 24, y);
            GlassWall(p, 854, -72, 856, 24, y);                                                   // east: a closed face
            GlassWall(p, 810, -72, cx0, -70, y); GlassWall(p, cx1, -72, 854, -70, y);             // south, round the Cross line
            GlassWall(p, 810, 22, cx0, 24, y); GlassWall(p, cx1, 22, 854, 24, y);                 // north, the same
            for (int z = -72; z < 24; z += 24) { Bx(p, 808, y, z, 810, y + 16, z + 2, Ink.Slate); Bx(p, 854, y, z, 856, y + 16, z + 2, Ink.Slate); }   // ribs
            Bx(p, 806, y + 12, -40, 808, y + 16, -8, Ink.NeonCyan);                              // the transit signs, on the west and east faces
            Bx(p, 856, y + 12, -40, 858, y + 16, -8, Ink.NeonCyan);
        }

        // A glass wall piece from the deck to 16 m (city-planning section 2: 16 m clear): glass, a lit cyan band at 6..8 m, glass.
        static void GlassWall(MetroPlan p, int x0, int rz0, int x1, int rz1, int y)
        {
            Bx(p, x0, y, rz0, x1, y + 6, rz1, Ink.Glass); Bx(p, x0, y + 6, rz0, x1, y + 8, rz1, Ink.WinCyan); Bx(p, x0, y + 8, rz0, x1, y + 16, rz1, Ink.Glass);
        }

        // ---- row 4, the Night Bazaar: containers three high, tarps over the crowd lane, nine sign kinds, the kr0 sign ----

        static readonly byte[] BoxCol = { Ink.Rust, Ink.Ochre, Ink.AwnTeal, Ink.Slate, Ink.Rust, Ink.Indigo };
        // cyber cafe, VR escape room, adult VR parlour, hugging lounge, hostess club, karaoke, capsule hotel, mahjong den, cyber clinic
        static readonly byte[] BazaarSigns = { Ink.NeonCyan, Ink.NeonPink, Ink.NeonPink, Ink.WinWarm, Ink.NeonPink, Ink.NeonCyan, Ink.NeonCyan, Ink.WinWarm, Ink.NeonCyan };

        static void Bazaar(MetroPlan p)
        {
            var r = new Rng(unchecked(p.Seed * 1000003 + BazaarId));
            const int x0 = 400, x1 = 560;
            // back rows, 12 x 6 m containers on a 16 x 10 m pitch, up to three high; the crowd lane z -60..-48 under the El stays clear
            for (int rz = -100; rz + 6 <= -64; rz += 10)
                for (int x = x0 + 8; x + 12 <= x1; x += 16)
                {
                    int n = r.Range(0, 100) < 85 ? 1 + r.Range(0, 3) : 0;
                    for (int l = 0; l < n; l++) Bx(p, x + (l == 1 ? 1 : 0), 6 * l, rz, x + (l == 1 ? 13 : 12), 6 * l + 6, rz + 6, BoxCol[r.Range(0, BoxCol.Length)], true);
                }
            // the front row on the street side, two high, with the nine signs hung on it (seven columns, two of them carry a second sign above)
            int col = 0;
            for (int x = x0 + 8; x + 12 <= x1; x += 16)
            {
                if (x + 12 > 496 && x < 518) continue;   // the stair tower and its landing
                Bx(p, x, 0, -46, x + 12, 6, -40, BoxCol[r.Range(0, BoxCol.Length)], true);
                Bx(p, x, 6, -46, x + 12, 12, -40, BoxCol[r.Range(0, BoxCol.Length)], true);
                Bx(p, x + 1, 6, -40, x + 11, 10, -38, BazaarSigns[col]);
                if (col < 2) Bx(p, x + 1, 12, -40, x + 11, 16, -38, BazaarSigns[7 + col]);
                col++;
            }
            // patched tarps over the lane, tied to the El's pillars: 14 m up, clear of the 12 m headroom
            for (int x = x0; x + 24 <= x1; x += 24)
                Bx(p, x + 2, 14, -60, x + 22, 16, -48, (x / 24 & 1) == 0 ? Ink.AwnTeal : Ink.Ochre);
            // the terminal's stair tower: solid, 40 m, against the hall's street face
            Bx(p, 504, 0, -48, 512, MetroRail.Top, -40, Ink.Slate, true);
            Bx(p, 504, MetroRail.Top - 6, -42, 512, MetroRail.Top - 2, -40, Ink.NeonCyan);
            Kr0Sign(p, 440, -38, 8);
        }

        // The kr0 sign, rebuilt in engine: two white tube letters and a 0 in brand pink #ff4f9a (Ink.NeonPink). 2 m pixels, 14 m tall.
        static readonly string[] GlyphK = { "X...X", "X..X.", "X.X..", "XX...", "X.X..", "X..X.", "X...X" };
        static readonly string[] GlyphR = { "XXXX.", "X...X", "X....", "X....", "X....", "X....", "X...." };
        static readonly string[] GlyphZero = { "XXXXX", "X...X", "X...X", "X...X", "X...X", "X...X", "XXXXX" };

        public static void Kr0Sign(MetroPlan p, int x, int rz, int y)
        {
            var glyphs = new[] { GlyphK, GlyphR, GlyphZero };
            for (int g = 0; g < 3; g++)
                for (int row = 0; row < 7; row++)
                    for (int col = 0; col < 5; col++)
                        if (glyphs[g][row][col] == 'X')
                            { int px = x + (2 - g) * 12 + (4 - col) * 2; Bx(p, px, y + (6 - row) * 2, rz, px + 2, y + (6 - row) * 2 + 2, rz + 2, g == 2 ? Ink.NeonPink : Ink.Cream); }   // mirrored: from the street, looking south, +x is on the left
        }

        // ---- row 5, the Chop Shop: a 64 x 64 m garage, a 16 x 10 m shutter, crew light inside, a side stair, a roof lookout with a dish ----

        static void ChopShop(MetroPlan p)
        {
            const int x0 = 576, x1 = 640, back = -100, front = -36, h = 24;
            Fill(p, x0, Z(back), x1, Z(front), CellKind.Open);   // not Lot: the El's pillars are never put through the garage's roof (see ElPillars)
            Bx(p, x0, 0, back, x1, h - 4, back + 4, Ink.Rust, true);                      // back wall
            Bx(p, x0, 0, back + 4, x0 + 4, h - 4, front, Ink.Rust, true);                // west wall
            Bx(p, x1 - 4, 0, back + 4, x1, h - 4, front, Ink.Rust, true);                // east wall
            Bx(p, x0 + 4, 0, front - 4, 600, h - 4, front, Ink.Rust, true);              // front wall, west of the shutter
            Bx(p, 616, 0, front - 4, x1 - 4, h - 4, front, Ink.Rust, true);              // and east of it
            Bx(p, 600, 10, front - 4, 616, h - 4, front, Ink.Rust, true);                // the lintel: the opening is 16 wide, 10 high
            Bx(p, x0, h - 4, back, x1, h, front, Ink.Slate, true);                       // roof
            Bx(p, 600, 8, front - 4, 616, 10, front - 2, Ink.Slate);                     // the rolled-up shutter
            // crew light inside: pink strips along the ceiling, a cyan one over the bay; a pad of pink paint at the threshold
            Bx(p, x0 + 8, h - 6, back + 4, x1 - 8, h - 4, back + 6, Ink.NeonPink);
            Bx(p, x0 + 8, h - 6, -68, x1 - 8, h - 4, -66, Ink.NeonPink);
            Bx(p, x0 + 8, h - 6, -82, x1 - 8, h - 4, -80, Ink.NeonCyan);
            Bx(p, 596, 0, front, 620, 0, front + 4, Ink.PadPaint);
            Bx(p, 620, 12, front, 628, 20, front + 2, Ink.NeonPink);                     // the crew tag on the front
            Bx(p, 606, 14, front, 610, 20, front + 2, Ink.NeonCyan);
            // the side stair on the west wall: six treads up to the roof
            for (int k = 0; k < 6; k++) Bx(p, x0 - 8, 0, back + 4 + 4 * k, x0, 4 * (k + 1), back + 8 + 4 * k, Ink.Ochre, true);
            // the roof lookout and its dish (30 m, under the El's 32)
            Bx(p, 620, h, -92, 632, h + 4, -84, Ink.Slate, true);
            Bx(p, 625, h + 4, -89, 627, h + 6, -87, Ink.Slate);
            p.Discs.Add(new Disc(626, Z(-88), 0, 4, h + 6, h + 8, Ink.Cream));
        }

        // ---- rows 6 and 7: slum lots on a 32 m pitch with 8 m alleys; laundry above 12 m ----

        // Fills the rect with slum lots: blocks of 8 to 24 m lots on a 32 m pitch, the 8 m between them alleys (the last row and column run to the edge).
        static List<int> SlumField(MetroPlan p, int id, int x0, int rz0, int x1, int rz1, Use use, Zone zone, int hLo, int hHi, int skipX0 = 0, int skipX1 = 0)
        {
            var rng = new Rng(unchecked(p.Seed * 1000003 + id));
            var alleys = new List<int>();
            int kind = 0;
            for (int bz = rz0; bz < rz1; bz += 32)
                for (int bx = x0; bx < x1; bx += 32)
                {
                    if (skipX1 > skipX0 && bx >= skipX0 && bx < skipX1 && bz == rz0) continue;   // the market square
                    int ex = bx + 32 >= x1 ? x1 : bx + 24, ez = bz + 32 >= rz1 ? rz1 : bz + 24;
                    for (int s = bx; s < ex;)
                    {
                        int w = System.Math.Min(ex - s, 8 * (1 + rng.Range(0, 3)));
                        int roof = hLo + 8 * rng.Range(0, (hHi - hLo) / 8 + 1);
                        var lot = MakeLot(p, s, bz, s + w, ez, roof, use, zone, SlumFacade(rng), Ink.WinWarm, Ink.Rust, Ink.Rust, 35);
                        lot.Shop = (sbyte)(kind++ % 8);
                        MetroBuildings.Silhouette(p, lot);
                        s += w;
                    }
                }
            for (int cz = Z(rz0) / 8; cz < Z(rz1) / 8; cz++)   // what no lot took is an alley
                for (int cx = x0 / 8; cx < x1 / 8; cx++)
                {
                    int i = cz * p.NX + cx;
                    if (p.LotId[i] != 0 || p.Kind[i] == (byte)CellKind.Street) continue;
                    p.Kind[i] = (byte)CellKind.Street; p.Alleys.Add(i); alleys.Add(i);
                }
            return alleys;
        }

        static readonly byte[] SlumFacades = { Ink.Rust, Ink.AwnTeal, Ink.Ochre, Ink.Rust, Ink.Ochre };   // AwnRed is awning cloth only: it reads as State red from above
        static byte SlumFacade(Rng r) => SlumFacades[r.Range(0, SlumFacades.Length)];

        // Cables and laundry across the alleys, always above 12 m so mechs keep their headroom.
        static void Laundry(MetroPlan p, List<int> alleys)
        {
            alleys.Sort();
            int k = 0;
            foreach (int i in alleys)
            {
                if (k++ % 3 != 0) continue;
                int x = (i % p.NX) * 8, z = (i / p.NX) * 8, y = 14 + 2 * (int)(MetroBuildings.Hash(i, 3, 5) % 3);
                p.Boxes.Add(new Box(x, y, z + 3, x + 8, y + 2, z + 5, (k & 1) == 0 ? Ink.Rail : Ink.AwnTeal));   // 2 m thick: a 1 m box can fall between 2 m voxel centres
            }
        }

        // Shop fronts (awning and sign) on every lot, facing the street: the south side is drawn mirrored.
        static void Shops(MetroPlan p, int firstLot, bool south)
        {
            for (int id = firstLot; id < p.Lots.Count; id++)
            {
                var lot = p.Lots[id];
                if (lot == null || lot.Shop < 0) continue;
                int b0 = p.Boxes.Count;
                MetroBuildings.Shop(p, lot);
                if (south) MirrorZ(p, b0, p.Discs.Count, lot.Z0, lot.Z1);
            }
        }

        static void Market(MetroPlan p)
        {
            int first = p.Lots.Count;
            var alleys = SlumField(p, MarketId, 656, -100, 720, -36, Use.Market, Zone.Undercity, 8, 32);
            Shops(p, first, true);
            Laundry(p, alleys);
            Stalls(p, first);
            // the El's pillar at x 700 stands in open ground: the cell it needs is taken out of the lot that claimed it
            int hole = p.CellIndex(696, Z(-56));
            p.LotId[hole] = 0; p.Roof[hole] = 0; p.Kind[hole] = (byte)CellKind.Open;
        }

        // Row 6 is a market, not a tenement: no window grid on its walls (MetroChunks, behind Gallery), awning cloth on every lot face, and a stall on a 2 m stump
        // on the lower roofs: a table, a post and a cloth canopy in AwnRed or AwnTeal. Roofs of 16 or less only: the El's deck is at 36 and nothing under it passes 32.
        static void Stalls(MetroPlan p, int first)
        {
            int k = 0;
            for (int id = first; id < p.Lots.Count; id++)
            {
                var lot = p.Lots[id]; if (lot == null) continue;
                byte cloth = (k++ & 1) == 0 ? Ink.AwnRed : Ink.AwnTeal;
                for (int x = lot.X0; x + 8 <= lot.X1; x += 16) p.Boxes.Add(new Box(x, 4, lot.Z1 - 2, x + 8, 6, lot.Z1, cloth));   // cloth on the +z face, every 16 m
                int cx = (lot.X0 + lot.X1) / 2 / 2 * 2, cz = (lot.Z0 + lot.Z1) / 2 / 2 * 2;
                if (!p.InCity(cx, cz) || p.LotId[p.CellIndex(cx, cz)] != lot.Id) continue;
                int r = p.Roof[p.CellIndex(cx, cz)];
                bool underEl = lot.Z0 < Z(-48) && lot.Z1 > Z(-72);
                if (r > (underEl ? 16 : 24) || lot.X1 - lot.X0 < 16 || lot.Z1 - lot.Z0 < 16) continue;
                p.Boxes.Add(new Box(cx - 4, r, cz - 2, cx + 4, r + 2, cz + 2, Ink.Rust));          // the stump: 2 m
                p.Boxes.Add(new Box(cx - 4, r + 2, cz - 2, cx + 4, r + 4, cz + 2, Ink.Ochre));     // the stall's table
                p.Boxes.Add(new Box(cx - 4, r + 4, cz - 2, cx - 2, r + 8, cz, Ink.Slate));         // a post
                p.Boxes.Add(new Box(cx - 6, r + 8, cz - 4, cx + 6, r + 10, cz + 4, cloth));        // the canopy
            }
        }

        static void Tenement(MetroPlan p)
        {
            int first = p.Lots.Count;
            Fill(p, 528, Z(36), 560, Z(68), CellKind.Street);   // the 32 x 32 m market square at the street corner of the east end: trash heaps, a burning barrel
            var alleys = SlumField(p, TenementId, 400, 36, 560, 100, Use.Slum, Zone.Slum, 16, 64, 528, 560);
            p.Squares.Add(new Area(528, Z(36), 560, Z(68)));
            MetroBuildings.Squares(p);
            Shops(p, first, false);
            Laundry(p, alleys);
            // rope bridges and a trash chute: a bridge at 20 m across the alley, a chute down the back wall
            Bx(p, 448, 20, 60, 456, 22, 68, Ink.Rail); Bx(p, 496, 22, 60, 504, 24, 68, Ink.Rail);
            Bx(p, 404, 0, 96, 408, 40, 100, Ink.Slate);
        }

        // ---- row 9: the metro kiosk, 16 x 8 m, a stair canopy with a cyan panel, in the plinth strip ----

        static void Kiosk(MetroPlan p)
        {
            for (int x = 768; x < 784; x += 8)
            {
                Bx(p, x + 1, 0, 29, x + 7, 4, 35, Ink.Slate);
                Bx(p, x + 1, 4, 31, x + 7, 6, 33, Ink.NeonCyan);
                p.Kiosks.Add((x + 4, Z(32)));
            }
        }

        // ---- row 10: a residential megablock, 96 x 96 m, 200 m: twin slabs round a courtyard, a skybridge ----

        static void Megablock(MetroPlan p)
        {
            var lot = MakeLot(p, 896, 36, 992, 132, MegaTop, Use.Mega, Zone.Stacks, Ink.Stone, Ink.WinWarm, Ink.Stone, Ink.Slate, 50);
            MetroBuildings.Silhouette(p, lot);
            Bx(p, 912, 120, 76, 976, 128, 92, Ink.Stone, true);   // the skybridge across the courtyard
            for (int x = 904; x < 984; x += 16) Bx(p, x, 8, 34, x + 6, 10, 36, Ink.Slate);   // balcony and AC grid: a row of units on the street face
        }

        // ---- row 11: two ordinary 48 x 48 m blocks, Stacks and Corp ----

        static void Blocks(MetroPlan p)
        {
            var a = MakeLot(p, 1008, 36, 1056, 84, 128, Use.Ordinary, Zone.Stacks, Ink.Stone, Ink.WinWarm, Ink.Stone, Ink.Slate, 40, true);
            var b = MakeLot(p, 1744, 36, 1792, 84, 160, Use.Ordinary, Zone.Xenu, Ink.Cream, Ink.WinCyan, Ink.Cream, Ink.Slate, 45, true);
            foreach (var lot in new[] { a, b })
                for (int cz = lot.Z0 / 8; cz < lot.Z1 / 8; cz++)
                    for (int cx = lot.X0 / 8; cx < lot.X1 / 8; cx++)
                    {
                        int i = cz * p.NX + cx;
                        p.Roof[i] = (short)(lot.Roof - 8 * (int)(MetroBuildings.Hash(lot.Id, cx, cz) % 3));   // varied roof
                    }
            Bx(p, 1020, 128, 48, 1028, 134, 56, Ink.Slate); Bx(p, 1036, 125, 62, 1048, 128, 70, Ink.Slate);   // a tank and a vent on the roof
        }

        // ---- row 13: a police post, 32 x 48 m, a roof cradle and one red beacon ----

        static void Post(MetroPlan p)
        {
            var lot = MakeLot(p, 1040, -84, 1072, -36, 32, Use.Post, Zone.Stacks, Ink.Slate, Ink.WinWarm, Ink.Slate, Ink.Slate, 10);
            int x = (lot.X0 + lot.X1) / 2, z = (lot.Z0 + lot.Z1) / 2, y = lot.Roof;
            p.Boxes.Add(new Box(x - 6, y, z - 6, x + 6, y + 2, z + 6, Ink.Pave, true));   // the drone cradle
            p.Boxes.Add(new Box(x - 1, y + 2, z - 1, x + 1, y + 10, z + 1, Ink.Slate));
            p.Boxes.Add(new Box(x - 1, y + 10, z - 1, x + 1, y + 12, z + 1, MetroInk.GovRed));
        }

        // ---- rows 15 to 18: the sites, the generator's own builders ----

        static Site AddSite(MetroPlan p, SiteKind k, int x0, int rz0, int x1, int rz1)
        {
            var s = new Site { Kind = k, X0 = x0, Z0 = Z(rz0), X1 = x1, Z1 = Z(rz1) };
            Fill(p, x0, s.Z0, x1, s.Z1, CellKind.Street, MetroPlan.RSite);   // the yard is street: units deploy straight out
            p.Sites.Add(s);
            return s;
        }

        static void SiteRow(MetroPlan p, SiteKind k, int x0, int rz0, int x1, int rz1)
        {
            var s = AddSite(p, k, x0, rz0, x1, rz1); int si = p.Sites.Count - 1;
            switch (k)
            {
                case SiteKind.Factory: MetroBuildings.Factory(p, s, si); break;
                case SiteKind.Power:
                    {
                        s.TowerR = 36;   // 72 m cooling towers, all in the west half
                        int b0 = p.Boxes.Count, d0 = p.Discs.Count;
                        MetroBuildings.Power(p, s, si);
                        MirrorZ(p, b0, d0, s.Z0, s.Z1);   // the towers and the switchyard face the street, as the base's gate does
                        break;
                    }
                default: MetroBuildings.Data(p, s, si); break;
            }
        }

        static void BaseRow(MetroPlan p)
        {
            var s = AddSite(p, SiteKind.Base, 1552, -228, 1744, -36); int si = p.Sites.Count - 1;
            s.SpireTop = 192;
            int b0 = p.Boxes.Count, d0 = p.Discs.Count;
            MetroBuildings.Base(p, s, si);
            MirrorZ(p, b0, d0, s.Z0, s.Z1);   // the gate and apron face the street (+z), the bunker and its spire stand at the far south end
            s.GateZ = s.Z0 + s.Z1 - s.GateZ;
        }

        // ---- row 19: the hospital: cross-plan wards on a podium, the ambulance ramp, a cyan ring on the helipad ----

        static void HospitalRow(MetroPlan p)
        {
            var lot = MakeLot(p, 1808, -132, 1904, -36, 120, Use.Hospital, Zone.Medical, Ink.Cream, Ink.WinWarm, Ink.AwnTeal, Ink.Cream, 55);
            MetroBuildings.Silhouette(p, lot);
            int b0 = p.Boxes.Count, d0 = p.Discs.Count;
            MetroBuildings.Hospital(p, lot);
            MirrorZ(p, b0, d0, lot.Z0, lot.Z1);   // the gate and its queue face the street
            int hx = (lot.X0 + lot.X1) / 2;
            Bx(p, hx - 2, 64, lot.Z1 - A, hx + 2, 88, lot.Z1 - A + 2, Ink.NeonCyan);          // the cyan cross glyph on the ward face (never red): a 4 m bar up and a 24 m bar across
            Bx(p, hx - 12, 74, lot.Z1 - A, hx + 12, 78, lot.Z1 - A + 2, Ink.NeonCyan);
            Bx(p, lot.X0 + 4, 6, lot.Z1 - A + 2, lot.X1 - 4, 8, lot.Z1 - A + 8, Ink.AwnTeal);   // a canopy over the queue's shacks
            foreach (int gx in new[] { hx - 10, hx + 8 }) Bx(p, gx, 0, lot.Z1 - A + 2, gx + 2, 8, lot.Z1 - A + 4, Ink.Slate);   // the gate: two posts and a bar
            Bx(p, hx - 10, 6, lot.Z1 - A + 2, hx + 10, 8, lot.Z1 - A + 4, Ink.Slate);
            MetroBuildings.Ramps(p);
        }

        // ---- row 20: the tech HQ, a glass blade on a podium, a hologram crown, a podium ad ----

        static void HqRow(MetroPlan p)
        {
            var lot = MakeLot(p, 1568, 36, 1664, 132, HqTop, Use.Hq, Zone.Xenu, Ink.Glass, Ink.WinCyan, Ink.Cream, Ink.Cream, 45);
            Blade(p, lot);
            // the podium ad on the street face, and a hologram crown: two continuous cyan rings above the tallest edge, 4 m thick
            p.Boxes.Add(new Box(lot.X0, 8, lot.Z0 - 2, lot.X0 + 32, 14, lot.Z0, MetroInk.CorpAccent));
            int mx = (lot.X0 + lot.X1) / 2, mz = (lot.Z0 + lot.Z1) / 2;
            p.Discs.Add(new Disc(mx, mz, 36, 40, HqTop + 8, HqTop + 12, Ink.Holo));
            p.Discs.Add(new Disc(mx, mz, 24, 28, HqTop + 16, HqTop + 20, Ink.Holo));
            foreach (int gx in new[] { 1600, 1628 }) { Bx(p, gx, 24, 40, gx + 4, 32, 44, Ink.Slate); Bx(p, gx, 32, 40, gx + 4, 34, 44, Ink.WinCyan); }   // two guard posts on the podium at the entrance
            for (int x = 1572; x < 1664; x += 24) Bx(p, x, 0, 34, x + 2, 2, 36, MetroInk.CorpAccent);   // the forecourt's bollards: CorpAccent (it glows; whether they are lit is kr0's open question)
        }

        // The blade: a 24 m podium over the whole lot and a 48 x 64 m glass blade on it whose top 28 percent slants down toward the street in 8 m steps of 14 m,
        // with its two long edges cut 24 m lower (a chamfer). The tallest cells are HqTop.
        internal static void Blade(MetroPlan p, Lot lot)
        {
            int cx0 = lot.X0 / 8, cz0 = lot.Z0 / 8, cw = (lot.X1 - lot.X0) / 8, cd = (lot.Z1 - lot.Z0) / 8;
            for (int cz = cz0; cz < cz0 + cd; cz++)
                for (int cx = cx0; cx < cx0 + cw; cx++)
                {
                    int i = cz * p.NX + cx;
                    if (p.LotId[i] != lot.Id) continue;
                    int bx = cx - cx0, bz = cz - cz0, h = 24;
                    if (bx >= 3 && bx < 9 && bz >= 2 && bz < 10)
                    {
                        h = lot.Roof - 14 * (9 - bz);
                        if (bx == 3 || bx == 8) h -= 24;
                    }
                    p.Roof[i] = (short)h;
                }
        }

        // ---- row 14: the surveillance spire: an 8 x 8 m shaft, two red banners, a 24 m head of 13 red searchlights ----

        static void Spire(MetroPlan p)
        {
            const int x0 = 1088, x1 = 1096, top = 124;
            Bx(p, x0, 0, -44, x1, top, -36, Ink.Slate, true);                                   // the shaft, 8 x 8
            Bx(p, 1086, 40, -48, 1088, 64, -32, MetroInk.GovRed);                              // two banners on the west face, the one the eye shot sees, at a third and two thirds of the height
            Bx(p, 1086, 80, -48, 1088, 104, -32, MetroInk.GovRed);
            Bx(p, 1080, top, -52, 1104, top + 4, -28, Ink.Slate);                              // the head: a 24 x 24 m platform
            for (int i = 0; i < 3; i++)                                                         // eight searchlights round its rim, 4 m each
                for (int j = 0; j < 3; j++)
                    if (i != 1 || j != 1) Bx(p, 1080 + 10 * i, top + 4, -52 + 10 * j, 1084 + 10 * i, top + 8, -48 + 10 * j, MetroInk.GovRed);
            Bx(p, 1086, top + 8, -46, 1098, top + 12, -34, Ink.Slate);                         // a second tier
            foreach (var (lx, lz) in new[] { (1086, -46), (1094, -46), (1086, -38), (1094, -38) }) Bx(p, lx, top + 12, lz, lx + 4, top + 16, lz + 4, MetroInk.GovRed);
            Bx(p, 1090, top + 12, -42, 1094, top + 16, -38, MetroInk.GovRed);                  // and one at the centre
            p.Spires.Add((1092, Z(-40)));
        }

        // ---- row 21: the megacorp Uplink Crown (place.uplink-crowns, canon uplink-tower-v1.jpg): a heavy tapering lattice, ten dishes on its faces,
        // cyan signal rings on spokes, Ochre beacons, one giant tilted bowl of a dish at the top, and a fan of guy cables to anchors 112 m north ----

        // A tilted bowl made of 2 m cubes: radius R, depth at the rim (depthQ, in quarter metres), tilted from straight up by tiltDeg and turned yawDeg (0 faces south, 90 east),
        // both whole degrees. (cx, cy, cz) is the bowl's middle in plan metres. Integer maths only (a sine table, 64-bit fixed point, no platform trig): the plan
        // and its golden are the same on every CPU and under IL2CPP. Units: offsets u, v, w in 1/4 m, directions in 1/1024 or 1/2^20, sums in 2^-22 m.
        static void Bowl(MetroPlan p, int cx, int cy, int cz, int R, int depthQ, int tiltDeg, int yawDeg, byte col, byte rim)
        {
            long st = ShowcaseInfo.Sin1024(tiltDeg), ct = ShowcaseInfo.Cos1024(tiltDeg), sp = ShowcaseInfo.Sin1024(yawDeg), cp = ShowcaseInfo.Cos1024(yawDeg);
            long nx = st * sp / 1, ny = ct * 1024, nz = -st * cp / 1;                          // n in 1/2^20 (= 1/1024 twice): n = (sin t sin p, cos t, -sin t cos p)
            long ex = cp, ez = sp;                                                            // e1, horizontal, 1/1024
            long fx = -ez * ct, fy = (ez * nx - ex * nz) / 1024, fz = ex * ct;                // e2 = e1 x n, 1/2^20
            long R4 = 4L * R, rimIn = 40L * R - 64;                                           // rim band: r > R - 1.6 m
            var seen = new HashSet<long>();
            for (long u = -R4; u <= R4; u += 3)                                               // a step of .75 m
                for (long v = -R4; v <= R4; v += 3)
                {
                    long r2 = u * u + v * v;
                    if (r2 > R4 * R4) continue;
                    long wn = depthQ * r2;                                                    // w = depth * r2 / R4^2 (quarter metres), kept as a fraction
                    long den = R4 * R4;
                    long X = cx * 4194304L + (u * ex * 1024 + v * fx + FloorDiv(wn * nx, den));   // 2^-22 m
                    long Y = cy * 4194304L + (v * fy + FloorDiv(wn * ny, den));
                    long Z = cz * 4194304L + (u * ez * 1024 + v * fz + FloorDiv(wn * nz, den));
                    int ix = (int)(FloorDiv(X, 8388608L) * 2), iy = (int)(FloorDiv(Y, 8388608L) * 2), iz = (int)(FloorDiv(Z, 8388608L) * 2);
                    if (!seen.Add(((long)ix << 40) ^ ((long)iy << 20) ^ (long)iz)) continue;
                    p.Boxes.Add(new Box(ix, iy, iz, ix + 2, iy + 2, iz + 2, r2 * 100 > rimIn * rimIn ? rim : col));
                }
        }

        static long FloorDiv(long a, long b) { long q = a / b; return (a % b != 0 && ((a < 0) != (b < 0))) ? q - 1 : q; }

        static int Ev(double v) => (int)System.Math.Round(v / 2) * 2;

        static void Crown(MetroPlan p)
        {
            const int cx = 1704, rz = 60;   // the 48 x 48 m plinth is x 1680..1728, z 36..84
            Bx(p, 1680, 0, 36, 1728, 8, 84, Ink.Stone, true);   // the concrete plinth
            // eight stages of four legs and a ring: the lattice narrows from 40 m between legs (44 across) to 8 m
            const int stages = 8, stageH = 64, top = 8 + stages * stageH;
            for (int s = 0; s < stages; s++)
            {
                int y0 = 8 + s * stageH, y1 = y0 + stageH, half0 = System.Math.Max(2, 20 - 2 * s), half1 = System.Math.Max(2, 20 - 2 * (s + 1)), leg = s < 4 ? 8 : s < 6 ? 6 : 4;
                for (int k = 0; k < 4; k++)
                {
                    int sx = (k & 1) == 0 ? -1 : 1, sz = (k & 2) == 0 ? -1 : 1;
                    for (int step = 0; step < 2; step++)   // a leg is two steps per stage, so the taper reads as a slope
                    {
                        int h = half0 - (half0 - half1) * (step + 1) / 2, yy0 = y0 + step * stageH / 2, yy1 = yy0 + stageH / 2;
                        Bx(p, cx + sx * h - leg / 2, yy0, rz + sz * h - leg / 2, cx + sx * h + leg / 2, yy1, rz + sz * h + leg / 2, Ink.Slate, true);
                    }
                }
                // cross braces on the four faces at the stage's top
                int e = half1 + 2;
                Bx(p, cx - e, y1 - 2, rz - e, cx + e, y1, rz - e + 2, Ink.Slate, true); Bx(p, cx - e, y1 - 2, rz + e - 2, cx + e, y1, rz + e, Ink.Slate, true);
                Bx(p, cx - e, y1 - 2, rz - e, cx - e + 2, y1, rz + e, Ink.Slate, true); Bx(p, cx + e - 2, y1 - 2, rz - e, cx + e, y1, rz + e, Ink.Slate, true);
                // 4 m Ochre beacons on the legs every second stage
                if ((s & 1) == 1) foreach (var (bx, bz) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) }) Bx(p, cx + bx * half1 - 2, y1, rz + bz * half1 - 2, cx + bx * half1 + 2, y1 + 4, rz + bz * half1 + 2, Ink.Ochre);
                // a cyan signal ring, 4 m thick and 4 m wide, 16 to 24 m out from the lattice, on four spokes, at stages 2, 4 and 6
                if (s == 2 || s == 4 || s == 6)
                {
                    int r1 = System.Math.Min(32, half1 + 24), r0 = r1 - 4;
                    p.Discs.Add(new Disc(cx, Z(rz), r0, r1, y1 - 8, y1 - 4, Ink.NeonCyan));
                    Bx(p, cx - r0, y1 - 8, rz - 1, cx - half1 - 2, y1 - 6, rz + 1, Ink.Slate); Bx(p, cx + half1 + 2, y1 - 8, rz - 1, cx + r0, y1 - 6, rz + 1, Ink.Slate);
                    Bx(p, cx - 1, y1 - 8, rz - r0, cx + 1, y1 - 6, rz - half1 - 2, Ink.Slate); Bx(p, cx - 1, y1 - 8, rz + half1 + 2, cx + 1, y1 - 6, rz + r0, Ink.Slate);
                }
            }
            // ten mid-size dishes (6 to 12 m across) on the lattice faces, tilted nearly upright and turned outward: stage, face (0 south, 1 east, 2 north, 3 west), radius
            foreach (var (s, face, r) in new[] { (1, 0, 6), (2, 1, 5), (2, 3, 5), (3, 0, 6), (3, 2, 4), (4, 1, 5), (4, 3, 4), (5, 0, 5), (6, 2, 4), (6, 0, 4) })
            {
                int y = 8 + s * stageH + 36, half = System.Math.Max(2, 20 - 2 * s) - 2, off = half + r + 2;
                double dx = face == 1 ? off : face == 3 ? -off : 0, dz = face == 0 ? -off : face == 2 ? off : 0;
                Bowl(p, cx + (int)dx, y, Z(rz) + (int)dz, r, r * 2, 75, face * 90, Ink.Cream, Ink.Slate);
            }
            // the giant dish: a bowl 24 m in radius and 10 m deep, tilted 40 degrees and facing the street, on a mast
            Bx(p, cx - 2, top, rz - 2, cx + 2, top + 36, rz + 2, Ink.Slate, true);
            Bowl(p, cx, top + 38, Z(rz), 24, 40, 40, 0, Ink.Cream, Ink.Slate);
            Bx(p, cx - 1, top + 38, rz - 1, cx + 1, top + 96, rz + 1, Ink.Slate, true);   // the mast through it
            Bx(p, cx - 2, top + 96, rz - 2, cx + 2, top + 100, rz + 2, Ink.Ochre);        // one Ochre beacon at the very top
            // guy cables: five lines from the lattice at 360 m down to concrete anchors 112 m north, a staircase of 2 m posts every 4 m so they read as lines
            foreach (int dxa in new[] { -40, -20, 0, 20, 40 })
            {
                int sx = cx + dxa / 4, sz = rz + 10, ax = cx + dxa, az = rz + 112; const int n = 25;
                for (int k = 0; k < n; k++)
                {
                    double t0 = (double)k / n, t1 = (double)(k + 1) / n;
                    int zz = Ev(sz + (az - sz) * t0), xx = Ev(sx + (ax - sx) * t0), yHi = (int)(360 * (1 - t0)) + 2, yLo = System.Math.Max(0, (int)(360 * (1 - t1)));
                    Bx(p, xx, yLo, zz, xx + 2, yHi, zz + 4, Ink.Slate);
                }
                Bx(p, ax - 4, 0, az - 4, ax + 4, 4, az + 4, Ink.Stone, true);
            }
        }

        // ---- row 26: the Cross line's ends: a tunnel portal at each plot edge, the end face of a 64 m block of the city ----

        static void Ends(MetroPlan p, ShowcaseInfo g)
        {
            Portal(p, -A, -A + PortalDepth, false);                                           // south: plan z 0 to 64, its face looks north
            Portal(p, ShowcaseManifest.PlotZ - A - PortalDepth, ShowcaseManifest.PlotZ - A, true);   // north: plan z 960 to 1024, its face looks south
        }

        // A tunnel portal: an edge wall 72 m wide, 64 m deep and 64 m tall with a 16 m opening and 16 m clear above the deck (deck top 40, lintel from 56),
        // solid under the deck, and a cyan El sign over the opening on the face. rz0..rz1 are axis-relative.
        static void Portal(MetroPlan p, int rz0, int rz1, bool north)
        {
            int y = MetroRail.Top, x0 = ShowcaseManifest.CrossX, x1 = x0 + ShowcaseManifest.ElW, w0 = x0 - 32, w1 = x1 + 28, o0 = x0 - 2, o1 = o0 + 16;
            Bx(p, w0, 0, rz0, o0, TunnelWall, rz1, Ink.Stone, true);
            Bx(p, o1, 0, rz0, w1, TunnelWall, rz1, Ink.Stone, true);
            Bx(p, o0, y + 16, rz0, o1, TunnelWall, rz1, Ink.Stone, true);
            Bx(p, o0, 0, rz0, o1, y - 4, rz1, Ink.Stone, true);   // under the deck the wall is solid: the El goes into a tunnel, not through a gate
            if (north) Bx(p, o0, y + 16, rz0, o1, y + 18, rz0 + 2, Ink.NeonCyan);   // El signage over the portal, on the face
            else Bx(p, o0, y + 16, rz1 - 2, o1, y + 18, rz1, Ink.NeonCyan);
        }

        // ---- the backdrop: low-detail blocks of the city to 64 m short of each plot edge, so the El runs over a city and not bare paper (city-planning.md section 8) ----

        // Blocks 40 to 56 m on 16 m gaps, in bands north and south of the street, either side of the Cross line's corridor, wherever 16 m clear of every row,
        // site, street and corridor. Heights by zone, never over 128 m (the base spire and the Crown stand over them) and at most 48 m inside the base's 64 m ring.
        static void Backdrop(MetroPlan p, ShowcaseInfo g)
        {
            int c0 = ShowcaseManifest.CrossX - 16, c1 = ShowcaseManifest.CrossX + ShowcaseManifest.ElW + 20;   // the line's corridor, kept clear: 816 to 864
            int nEnd = ShowcaseManifest.PlotZ - A - BackdropEdge, sEnd = -A + BackdropEdge;
            for (int side = 1; side >= -1; side -= 2)
                for (int band = 0, edge = side > 0 ? 52 : -116; band < 12; band++)
                {
                    int d = 40 + 8 * (int)(MetroBuildings.Hash(band, side, 17) % 3);
                    int lo = side > 0 ? edge : edge - d, hi = lo + d;
                    if (hi > nEnd || lo < sEnd) break;
                    foreach (var (a, b) in new[] { (ShowcaseManifest.Stage1X0, c0), (c1, ShowcaseManifest.Stage1X1) })
                        for (int x = a, n = 0; b - x >= 40; n++)
                        {
                            int w = 40 + 8 * (int)(MetroBuildings.Hash(band * 64 + n, side, 23) % 3);
                            if (x + w + 16 > b) w = b - x;
                            BackdropBlock(p, g, x, lo, x + w, hi, band * 64 + n);
                            x += w + 16;
                        }
                    edge = side > 0 ? hi + 16 : lo - 16;
                }
        }

        static bool Free(MetroPlan p, int x0, int rz0, int x1, int rz1, int margin)
        {
            for (int cz = (Z(rz0) - margin) / 8; cz < (Z(rz1) + margin + 7) / 8; cz++)
                for (int cx = (x0 - margin) / 8; cx < (x1 + margin + 7) / 8; cx++)
                {
                    if (cx < 0 || cz < 0 || cx >= p.NX || cz >= p.NZ) return false;
                    int i = cz * p.NX + cx;
                    if (p.LotId[i] != 0 || p.Reserve[i] != 0 || p.Kind[i] != (byte)CellKind.Lot) return false;
                }
            foreach (var r in ShowcaseManifest.Rows)
                foreach (var s in r.Slots)
                    if (s.Layer == SlotLayer.Ground && x0 - margin < s.X1 && s.X0 < x1 + margin && rz0 - margin < s.Z1 && s.Z0 < rz1 + margin) return false;
            return true;
        }

        // City-planning section 8: x 640 to 760 on the north side stays open under the highway's bend, and the Stage 2 east leg's 32 m corridor runs from the bend
        // north to its portal at the plot edge (here x 760 to 792, from the strip to the edge). No backdrop block, with its 16 m gap, stands in either.
        public const int KeepX0 = 640, KeepX1 = 792, KeepRz0 = 36;
        public static bool InNorthKeep(int x0, int rz0, int x1, int rz1) => rz1 > KeepRz0 && x0 < KeepX1 && x1 > KeepX0;

        static void BackdropBlock(MetroPlan p, ShowcaseInfo g, int x0, int rz0, int x1, int rz1, int id)
        {
            if (InNorthKeep(x0 - 16, rz0 - 16, x1 + 16, rz1 + 16)) return;
            if (!Free(p, x0, rz0, x1, rz1, 16)) return;
            uint h = MetroBuildings.Hash(id, rz0, x0);
            bool north = rz0 > 0; int xm = (x0 + x1) / 2;
            int roof; Zone zone; byte facade, window = Ink.WinWarm;
            if (xm < 880) { roof = 16 + 8 * (int)(h % 5); zone = Zone.Undercity; facade = (h & 1) == 0 ? Ink.Rust : Ink.Ochre; }
            else if (xm < 1152) { roof = 64 + 8 * (int)(h % 5); zone = Zone.Stacks; facade = Ink.Stone; }
            else if (xm < 1552) { roof = 32 + 8 * (int)(h % 9); zone = Zone.Foundry; facade = (h & 1) == 0 ? Ink.Rust : Ink.Slate; }
            else if (north) { roof = 64 + 8 * (int)(h % 9); zone = Zone.Xenu; facade = Ink.Cream; window = Ink.WinCyan; }
            else { roof = 48 + 8 * (int)(h % 7); zone = Zone.Stacks; facade = Ink.Stone; }
            if (x0 < 1744 + 64 && x1 > 1552 - 64 && rz0 < -36 + 64 && rz1 > -228 - 64) roof = System.Math.Min(roof, 48);   // inside the base's ring
            var lot = MakeLot(p, x0, rz0, x1, rz1, roof, Use.Ordinary, zone, facade, window, facade, Ink.Slate, 30);
            g.Backdrop.Add(lot.Id);
            for (int cz = lot.Z0 / 8; cz < lot.Z1 / 8; cz++)
                for (int cx = lot.X0 / 8; cx < lot.X1 / 8; cx++)
                    p.Roof[cz * p.NX + cx] = (short)System.Math.Max(8, lot.Roof - 8 * (int)(MetroBuildings.Hash(lot.Id, cx, cz) % 3));   // a varied roofline
        }

        // ---- stops ----

        static void Stops(MetroPlan p, ShowcaseInfo g)
        {
            foreach (var r in ShowcaseManifest.BuiltRows())
            {
                var s = r.Slots[0];
                int xc = r.Row == 17 ? 1252 : (s.X0 + s.X1) / 2, side = r.Row == 2 || r.Row == 8 ? 0 : s.Z0 + s.Z1 > 0 ? 1 : -1;
                var st = new ShowcaseInfo.Stop
                {
                    Row = r.Row, Name = r.Name, Height = r.Height, Width = s.X1 - s.X0, Depth = s.Z1 - s.Z0, Out = side,
                    Label = $"{r.Row}  {r.Name}  {r.SpecText}  {r.Status}",
                };
                if (r.Row == 8)
                {
                    // the hall is seen from down the street, from the west lane, at its glass face and sign; the stand is the first spot in 8 m steps with no pillar in front
                    st.FaceX = s.X0; st.FaceZ = Z(-24); st.StandZ = Z(-12); st.StandX = s.X0 - 72;
                    for (int x = s.X0 - 72; x >= s.X0 - 200; x -= 8)
                        if (!ShowcaseInfo.PillarInView(p, x, st.StandZ, st.FaceX, st.FaceZ, 14f, s.X0 - x - 4)) { st.StandX = x; break; }
                }
                else if (side == 0) { st.StandX = s.X0 + 24; st.StandZ = Z(0); st.FaceX = s.X0 + 200; st.FaceZ = Z(ShowcaseManifest.ElZ0 + 6); }
                else { st.StandX = xc; st.StandZ = Z(side > 0 ? -12 : 12); st.FaceX = xc; st.FaceZ = Z(side > 0 ? s.Z0 : s.Z1); }
                st.EyeDX = ShowcaseShots.PickDX(p, st);
                if (ShowcaseShots.Tall(st)) { ShowcaseShots.PickEye(p, st, out int ex, out int ez); st.EyeX = ex; st.EyeZ = ez; }
                g.Stops.Add(st);
            }
            g.Stops.Sort((a, b) => a.StandX != b.StandX ? a.StandX.CompareTo(b.StandX) : a.Row.CompareTo(b.Row));
        }

        // ---- plinths: 8 x 8 x 2 m, 24 m apart on the plinth strip, each by the zone it belongs to ----

        // The rest of the strip (unowned: a stretch belongs to a zone, not to a row).
        static void PlinthRest(MetroPlan p, ShowcaseInfo g)
        {
            var st = ShowcaseManifest.Stretches;
            PlinthStretch(p, g, st[0], 640, 880);
            for (int k = 1; k < st.Length; k++) PlinthStretch(p, g, st[k], st[k].X0, st[k].X1);
        }

        static void PlinthStretch(MetroPlan p, ShowcaseInfo g, Stretch st, int xa, int xb)
        {
            int zc = st.North ? 32 : -32;   // centre of the strip: 28..36 or -36..-28
            int n = 0;
            for (int x = 408; x + 8 <= st.X1; x += 24)   // one grid for the whole strip, 24 m apart
            {
                if (x < st.X0) continue;
                n++;
                if (x < xa || x + 8 > xb) continue;
                Bx(p, x, 0, zc - 4, x + 8, 2, zc + 4, Ink.Stone, true);
                g.Plinths.Add((x + 4, Z(zc), 0));
                PlinthObject(p, st, n - 1, x, zc);
            }
        }

        static void PlinthObject(MetroPlan p, Stretch st, int n, int x, int zc)
        {
            int cx = x + 4;
            switch (st.Name)
            {
                case "Undercity":
                    switch (n % 5)
                    {
                        case 0: Bx(p, cx - 3, 2, zc - 3, cx + 3, 8, zc + 3, Ink.Rust, true); Bx(p, cx - 2, 8, zc - 2, cx + 1, 10, zc + 1, Ink.Ochre); break;   // trash heap
                        case 1: Bx(p, cx - 1, 2, zc - 1, cx + 1, 4, zc + 1, Ink.Rust, true); Bx(p, cx - 1, 4, zc - 1, cx + 1, 6, zc + 1, Ink.WinWarm); break;   // burning barrel
                        case 2: p.Discs.Add(new Disc(cx, Z(zc), 0, 3, 2, 4, Ink.Slate)); Bx(p, cx - 1, 4, zc - 1, cx + 1, 6, zc + 1, Ink.Cream); break;       // steaming manhole
                        case 3: Bx(p, cx - 3, 2, zc - 1, cx + 3, 4, zc + 1, Ink.Rust); break;                                                             // bench
                        default: Bx(p, cx - 4, 2, zc - 2, cx + 4, 8, zc, Ink.Slate, true); Bx(p, cx - 3, 3, zc, cx + 1, 7, zc + 2, Ink.NeonPink); Bx(p, cx + 1, 4, zc, cx + 3, 6, zc + 2, Ink.NeonCyan); break;   // wall panel with the fist-in-gear tag
                    }
                    break;
                case "Stacks":
                    switch (n % 3)
                    {
                        case 0: Bx(p, cx - 1, 2, zc - 1, cx + 1, 7, zc + 1, Ink.Slate); Bx(p, cx - 1, 7, zc - 1, cx + 2, 8, zc + 1, MetroInk.Sodium); break;      // lamp post 6 m
                        case 1: for (int v = 0; v < 3; v++) { Bx(p, cx - 3 + v * 2, 2, zc - 1, cx - 3 + v * 2 + 2, 5, zc + 1, Ink.Slate, true); Bx(p, cx - 3 + v * 2, 3, zc + 1, cx - 3 + v * 2 + 2, 5, zc + 2, MetroInk.CorpAccent); } break;   // three vending machines
                        default: Bx(p, cx - 2, 2, zc - 2, cx + 2, 6, zc + 2, Ink.Slate, true); Bx(p, cx - 2, 6, zc - 2, cx + 2, 8, zc + 2, MetroInk.CorpAccent); break;   // kiosk 3.5 m
                    }
                    break;
                case "Foundry":
                    if (n == 10) { Bx(p, cx - 4, 2, zc - 1, cx + 4, 26, zc + 1, Ink.Stone, true); break; }   // the facade wall panel (trim comes with the kit)
                    switch (n % 8)
                    {
                        case 0: Bx(p, cx - 6, 2, zc - 3, cx + 6, 8, zc + 3, Ink.Rust, true); break;                                                              // container 12 x 6 x 6
                        case 1: Bx(p, cx - 8, 2, zc - 1, cx + 8, 4, zc + 1, Ink.Rust); Bx(p, cx - 8, 4, zc - 1, cx - 6, 8, zc + 1, Ink.Rust); break;           // pipe run
                        case 2: p.Discs.Add(new Disc(cx, Z(zc), 0, 4, 2, 10, Ink.Slate, true)); break;                                                           // water tank 8 m
                        case 3: Bx(p, cx - 3, 2, zc - 2, cx + 3, 5, zc + 2, Ink.Slate, true); break;                                                             // AC bank
                        case 4: Bx(p, cx - 1, 2, zc - 1, cx + 1, 8, zc + 1, Ink.Slate); p.Discs.Add(new Disc(cx, Z(zc), 0, 4, 8, 10, Ink.Cream)); break;           // dish on a post
                        case 5: Bx(p, cx - 1, 2, zc - 1, cx + 1, 14, zc + 1, Ink.Slate); Bx(p, cx - 3, 10, zc - 1, cx + 3, 12, zc + 1, Ink.Slate); break;           // antenna mast 12 m
                        case 6: p.Discs.Add(new Disc(cx, Z(zc), 0, 3, 2, 4, Ink.Ochre, true)); Bx(p, cx - 1, 2, zc - 1, cx + 1, 5, zc + 1, Ink.Slate); break;     // cable reel
                        default: Bx(p, cx - 1, 2, zc - 1, cx + 1, 26, zc + 1, Ink.Pillar, true); Bx(p, cx - 4, 22, zc - 1, cx + 4, 24, zc + 1, Ink.Pillar); break;   // pylon 24 m
                    }
                    break;
                case "Base":
                    switch (n % 5)
                    {
                        case 0: Bx(p, cx - 3, 2, zc - 1, cx + 3, 4, zc + 1, MetroInk.GovRed, true); break;                                                       // red barricade
                        case 1: Bx(p, cx - 6, 2, zc - 1, cx + 6, 5, zc + 1, Ink.Slate, true); Bx(p, cx - 6, 3, zc - 1, cx - 2, 4, zc + 1, Ink.Ochre); break;     // stencilled barrier 12 x 3 x 2
                        case 2: Bx(p, cx - 1, 2, zc - 1, cx + 1, 4, zc + 1, Ink.Slate); break;                                                                  // bollard, unlit
                        case 3: Bx(p, cx - 1, 2, zc - 1, cx + 1, 10, zc + 1, Ink.Slate, true); Bx(p, cx - 1, 9, zc - 3, cx + 1, 10, zc + 3, Ink.Pave); break;     // drone charging post 8 m
                        default: Bx(p, cx - 3, 2, zc - 3, cx + 3, 8, zc + 1, Ink.Slate, true); Bx(p, cx - 1, 6, zc + 1, cx + 1, 8, zc + 3, MetroInk.GovRed); break; // wall turret
                    }
                    break;
                case "Corp":
                    switch (n % 3)
                    {
                        case 0: Bx(p, cx - 6, 8, zc - 1, cx + 6, 10, zc + 1, Ink.Slate); Bx(p, cx - 6, 2, zc - 1, cx - 4, 8, zc + 1, Ink.Slate); Bx(p, cx + 4, 2, zc - 1, cx + 6, 8, zc + 1, Ink.Slate); Bx(p, cx - 4, 3, zc - 1, cx + 4, 8, zc + 1, Ink.NeonCyan); break;   // billboard frame with an ad
                        case 1: Bx(p, cx - 4, 2, zc - 1, cx - 2, 8, zc + 1, Ink.Slate); Bx(p, cx + 2, 2, zc - 1, cx + 4, 8, zc + 1, Ink.Slate); Bx(p, cx - 4, 8, zc - 1, cx + 4, 14, zc + 1, Ink.NeonCyan); break;              // rooftop frame
                        default: Bx(p, cx - 5, 2, zc - 1, cx + 5, 10, zc + 1, Ink.Rust, true); Bx(p, cx - 2, 4, zc + 1, cx + 2, 8, zc + 3, Ink.NeonCyan); break;                                                          // torn tagged board
                    }
                    break;
            }
        }
    }
}
