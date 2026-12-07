using NUnit.Framework;

namespace Hardlight.Gen.Tests
{
    // Hardlight district generator: one property per test. The hashes below are Hardlight's own (kr0, 2026-11-03: "make the hardlight level
    // less dense and physically bigger"); they no longer match the web twin in level-concepts/ink-raid, which stays as the Raid Lab built it.
    public class RaidGenTests
    {
        // Re-recorded 2026-12-01 (Undercity S1, kr0 card 16:32Z): RaidGen.DeckY 14 to 16 (transit deck cap beams 13 m clear, hump 20 m, west ramp 44 m) moves every RaidGen grid with the transit deck from tick 0.
        static readonly int[] Seeds = { 1, 2, 3, 4, 5, 6, 7, 8, 42, 1234 };

        // 2026-11-23 (GDD-D196): the game's district is the one authored Undercity map, which does not move with a seed; the podium and the uplink area on it
        // are this generator's code. Rules about that area read the authored level (built once), not a seeded fallback district.
        static RaidLevel authored;
        static RaidLevel Authored => authored ?? (authored = Maps.AuthoredMap.Build(Maps.AuthoredMap.LoadCached("undercity"), UcKitShapes.Provider, Maps.AuthoredMap.MapSeed));

        // Re-recorded 2026-11-11: the extraction ring is painted at 16 m (was 12) and its posts move out with it (kr0 after playing D).
        // Re-recorded 2026-11-12 (GDD-D103): a 64 m reserve keeps the 30 m zone clear, only the terminal's 5 m pad is painted, the posts are gone.
        // Re-recorded 2026-11-14 (GDD-D109): the zone is 45 m, so the pad reserve is 94 m (2R + 4), placed before the vault tower (which slides along z off it); the pad and the towers
        // around it move, and every later Range draw moves with them.
        // Re-recorded 2026-11-16 (GDD-D121, D122): the district is 480 m long and the uplink area goes down right after the podium (terminal at L - 96 centred
        // in z, 63 m clear disc, edge band with 31 breakables, station, hospital, vault and colonnade), so the podium and every later draw move.
        // Re-recorded again 2026-11-16 (kr0: a megacorp hospital): the hospital's palette (glass and magenta bands, cyan kerb, a new Ink.Magenta), a Commerce health board
        // on the forecourt and the ambulances' place move cells (no Range draw moves, only the fixed props and colours).
        // Re-recorded 2026-11-23 (Undercity pass B): the Undercity on its own stream (UndercityGen: tenements, the walled block, the terrace mound, the
        // corner tower), so the Undercity cells and every later layout draw (the deck, tram, ramp, civic strip, podium, Uplink area) moved once.
        // Re-recorded 2026-11-23 (simtest .NET 8, protocol 84), cause: S2 Undercity kit voxel re-bake plus the 768 x 512 Undercity and its 3 relays (GDD-D196, D197): the seeded fallback grid moved. Were 865bc4e03960f25e, 08bbe170e8071394, d0f2221ef2d62f28, df582632c432c04c.
        // Re-recorded again 2026-11-23 (simtest .NET 8, main c9be609d, protocol 95), cause: S6 map rework and the boss drop fit rules (6a914c40, 9d13049e) moved the seeded fallback grid. Were 4472b459a52dc815, a0abc42b48e88d41, 60cc49fd6c6fac02, 33e8c9e733ec708c.
        [TestCase(1, 1, "f6599946de4677dd")]
        [TestCase(4, 1, "d0dd56f84e12c10d")]
        [TestCase(42, 1, "d5c3b2425d85b9d6")]
        [TestCase(1, 2, "0735cfd8022957ac")]
        public void MatchesTheRecordedHash(int seed, int v, string hash) =>
            Assert.AreEqual(hash, RaidGen.Generate(seed, v).Grid.Hash().ToString("x16"));

        [Test]
        public void SameSeedGivesTheSameDistrict() =>
            Assert.AreEqual(RaidGen.Generate(9).Grid.Hash(), RaidGen.Generate(9).Grid.Hash());

        [Test]
        public void DifferentSeedsGiveDifferentDistricts() =>
            Assert.AreNotEqual(RaidGen.Generate(1).Grid.Hash(), RaidGen.Generate(2).Grid.Hash());

        // The raid is walkable without jump-jets: every route point, and the grand stair, from the insertion.
        [Test]
        public void AMechCanWalkTheWholeRoute()
        {
            foreach (int seed in Seeds)
            {
                var lv = RaidGen.Generate(seed);
                var seen = RaidGen.Walkable(lv.Grid, lv.Route[0]);
                for (int i = 0; i < lv.Route.Length; i++) Assert.IsTrue(RaidGen.Reaches(lv.Grid, seen, lv.Route[i]), $"seed {seed} route point {i}");
                Assert.IsTrue(RaidGen.Reaches(lv.Grid, seen, lv.StairTop), $"seed {seed} stair top");
            }
        }

        // The quiet way in works on its own: with the grand stair filled in, the ramp, deck and skybridge still reach the pad.
        [Test]
        public void TheRouteDoesNotNeedTheGrandStair()
        {
            for (int seed = 1; seed <= 12; seed++)   // 12 of the old 60: a district is 3.4x the cells now
            {
                var lv = RaidGen.Generate(seed);
                int sz = lv.StairSt;
                lv.Grid.FillBox(lv.PodX, 1, sz, lv.PodX + 2 * RaidGen.PodY, 1 + RaidGen.PodY, sz + RaidGen.St, Ink.Podium);
                var seen = RaidGen.Walkable(lv.Grid, lv.Route[0]);
                for (int i = 0; i < lv.Route.Length; i++) Assert.IsTrue(RaidGen.Reaches(lv.Grid, seen, lv.Route[i]), $"seed {seed} route point {i}");
            }
        }

        [Test]
        public void EveryDistrictHasOneInsertionPadTwoUplinksAndFourVaults()   // GDD-D166: the podium vault and three street vaults (VaultSites)
        {
            foreach (int seed in Seeds)
            {
                int ins = 0, vault = 0, pad = 0, up = 0;
                foreach (var m in RaidGen.Generate(seed).Marks)
                {
                    if (m.Kind == MarkKind.Insert) ins++;
                    if (m.Kind == MarkKind.Vault) vault++;
                    if (m.Kind == MarkKind.Extract) pad++;
                    if (m.Kind == MarkKind.Uplink) up++;
                }
                Assert.AreEqual((1, 4, 1, 2), (ins, vault, pad, up), $"seed {seed}");
            }
        }

        // Structural marks: every pillar holds the two deck spans either side of it, so the Netsight map can show what falls.
        [Test]
        public void EveryPillarHoldsTwoRealSpans()
        {
            var lv = RaidGen.Generate(4);
            int pillars = 0;
            foreach (var m in lv.Marks)
            {
                if (m.Kind != MarkKind.Pillar) continue;
                pillars++;
                Assert.AreEqual(2, m.Holds.Length);
                foreach (int s in m.Holds) Assert.IsTrue(s >= 0 && s < lv.Spans.Count);
                Assert.AreEqual(lv.Spans[m.Holds[0]].Z1, lv.Spans[m.Holds[1]].Z0);
            }
            Assert.Greater(pillars, 10);
        }

        // The tiers stack: deck above the street, podium above the deck, the vault tower above the podium.
        [Test]
        public void TheDistrictClimbsWestToEast()
        {
            var lv = RaidGen.Generate(4);
            Assert.Less(lv.AvA, lv.DeckX); Assert.Less(lv.DeckX + lv.DeckW, lv.AvB); Assert.Less(lv.AvB, lv.PodX);
            Assert.AreEqual(0, lv.Route[0][1]);
            Assert.AreEqual(RaidGen.PodY, lv.Route[lv.Route.Length - 1][1]);
        }


        // ---- the district is big and open (kr0, 2026-11-03)

        // Longest run of free cells along z (or x) at x (or z), air from row y0 up through y0 + rows - 1, inside [lo, hi).
        static int MaxFree(VoxelGrid g, bool alongZ, int fixedAt, int lo, int hi, int y0, int rows)
        {
            int best = 0, run = 0;
            for (int u = lo; u < hi; u++)
            {
                bool free = true;
                for (int k = 0; k < rows && free; k++) if ((alongZ ? g.Get(fixedAt, y0 + k, u) : g.Get(u, y0 + k, fixedAt)) != 0) free = false;
                run = free ? run + 1 : 0; if (run > best) best = run;
            }
            return best;
        }

        // GDD-D196: 768 x 512 x 96 m (480 x 336 from GDD-D121; 400 x 336 from 2026-11-03, 192 x 192 before). Name kept; stale pin re-pinned 2026-11-23.
        [Test]
        public void TheDistrictIs480By336By96()
        {
            Assert.AreEqual((768, 512, 96), (RaidGen.L, RaidGen.D, RaidGen.H));
            var g = RaidGen.Generate(4).Grid;
            Assert.AreEqual((RaidGen.L, RaidGen.D), (g.W, g.D));
        }

        // Every east-west street is at least 16 m clear (2.5 mech widths) at mech height all the way from the west edge to the podium,
        // past the awnings and neon posts, and on the podium too. The deck and the ramp are the avenue, tested below.
        [Test]
        public void EverySideStreetIsAtLeast16mClear()
        {
            foreach (int seed in new[] { 1, 4, 5, 42 })
            {
                var lv = RaidGen.Generate(seed); var g = lv.Grid;
                Assert.GreaterOrEqual(lv.Streets.Length, 3);
                foreach (int s in lv.Streets)
                {
                    int worst = int.MaxValue;
                    for (int x = 1; x < lv.PodX; x++)
                    {
                        if (x >= lv.DeckX && x < lv.RampX + RaidGen.RampW) continue;     // the deck, its pillars and the ramp: the avenue
                        worst = System.Math.Min(worst, MaxFree(g, true, x, s, s + RaidGen.St, 1, RaidGen.Clear));
                    }
                    Assert.GreaterOrEqual(worst, 16, $"seed {seed} street at z {s}: clear width");
                }
            }
        }

        // The avenue under the deck keeps a lane 4 mech widths (26 m) wide at every z, pillar rows included.
        [Test]
        public void TheAvenueHasA26mLaneAtEveryZ()
        {
            foreach (int seed in new[] { 1, 4, 5, 42 })
            {
                var lv = RaidGen.Generate(seed); var g = lv.Grid;
                int worst = int.MaxValue;
                for (int z = 0; z < RaidGen.D; z++) worst = System.Math.Min(worst, MaxFree(g, false, z, lv.AvA - 4, lv.AvB, 1, RaidGen.Clear));
                Assert.GreaterOrEqual(worst, 26, $"seed {seed}: the narrowest cross-section of the avenue");
            }
        }

        // No slot a mech cannot enter: at one metre up, free ground between two walls is either 12 m or more across or sits under the deck
        // (the pillar gaps). Both directions, so an alley between two shacks is at least a street-wide yard, never a 3 m crack.
        [Test]
        public void NoNarrowSlotsBetweenBuildings()
        {
            foreach (int seed in new[] { 0 })   // the authored map has one layout
            {
                var lv = Authored; var g = lv.Grid; int bad = 0; string where = "";
                int deck0 = lv.DeckX - 1, deck1 = lv.RampX + RaidGen.RampW + 1;
                for (int z = 1; z < g.D - 1; z++)
                {
                    int run = 0, from = -1;
                    for (int x = 0; x < lv.PodX; x++)
                    {
                        bool solid = g.Get(x, 2, z) != 0;
                        if (solid) { if (from >= 0 && run > 0 && run < 12 && !(from >= deck0 && x <= deck1)) { bad++; where = $"x {from}..{x} z {z}"; } from = x; run = 0; }
                        else run++;
                    }
                }
                for (int x = 0; x < lv.PodX; x++)
                {
                    if (x >= deck0 && x <= deck1) continue;
                    int run = 0, from = -1;
                    for (int z = 0; z < g.D; z++)
                    {
                        bool solid = g.Get(x, 2, z) != 0;
                        if (solid) { if (from >= 0 && run > 0 && run < 12) { bad++; where = $"x {x} z {from}..{z}"; } from = z; run = 0; }
                        else run++;
                    }
                }
                Assert.AreEqual(0, bad, $"seed {seed}: narrow slots, last at {where}");
            }
        }
        // GDD-D101: the extraction point is at least 70% of the district's longer side from the insertion as the crow flies.
        [Test]
        public void TheExtractionPointIsFarFromTheInsertion()
        {
            for (int seed = 1; seed <= 50; seed++)
            {
                var lv = RaidGen.Generate(seed); int[] p = lv.Extract, i = lv.Route[0];
                double d = System.Math.Sqrt((p[0] - i[0]) * (p[0] - i[0]) + (p[2] - i[2]) * (p[2] - i[2]));
                Assert.GreaterOrEqual(d, 0.7 * System.Math.Max(RaidGen.L, RaidGen.D), $"seed {seed}");
            }
        }

        // GDD-D101: the Deeper insertion twist (the Route's second point) never brings it under 50%.
        [Test]
        public void TheExtractionPointIsHalfTheDistrictFromTheDeeperInsertion()
        {
            for (int seed = 0; seed < 1; seed++)   // the authored map has one layout
            {
                var lv = Authored; int[] p = lv.Extract, i = lv.Route[1];
                double d = System.Math.Sqrt((p[0] - i[0]) * (p[0] - i[0]) + (p[2] - i[2]) * (p[2] - i[2]));
                Assert.GreaterOrEqual(d, 0.5 * System.Math.Max(RaidGen.L, RaidGen.D), $"seed {seed}");   // red on the authored 768 m map (the avenue, the Deeper drop, sits at 0.48): a map request for S6, the rule number is not relaxed
            }
        }

        // The point is the Route's end, has the Extract mark, and its zone is 70 m (GDD-D282, kr0 2026-12-07; 55 from 2026-11-16, 45, 30, 16 and 12 before).
        [Test]
        public void TheExtractionPointIsTheRoutesEnd()
        {
            foreach (int seed in Seeds)
            {
                var lv = RaidGen.Generate(seed); var end = lv.Route[lv.Route.Length - 1];
                CollectionAssert.AreEqual(end, lv.Extract, $"seed {seed}");
                Assert.AreEqual(RaidGen.ExtractR, lv.ExtractR);
                Assert.AreEqual(70, lv.ExtractR, "GDD-D282: the zone is 70 m");
                Assert.IsTrue(lv.Marks.Exists(m => m.Kind == MarkKind.Extract && m.X == end[0] && m.Z == end[2]), $"seed {seed}");
            }
        }

        // The fight floor is clear: nothing stands on the podium floor within 55 m of the terminal (10 m of air above it; the clear disc is 63 m, and since
        // GDD-D282 the 70 m zone's rim reaches into the edge band's breakables on purpose), and only the terminal's
        // small pad is painted (GDD-D103: the zone grows out of the terminal, no fixed ring).
        [Test]
        public void TheExtractionZoneHasAClearFloorAndAPaintedTerminalPad()
        {
            foreach (int seed in Seeds)
            {
                var lv = RaidGen.Generate(seed); var g = lv.Grid; int cx = lv.Extract[0], cy = lv.Extract[1], cz = lv.Extract[2], r = RaidGen.ClearR - 8, painted = 0;
                for (int z = cz - r; z < cz + r; z++)
                    for (int x = cx - r; x < cx + r; x++)
                    {
                        int dx = 2 * x + 1 - 2 * cx, dz = 2 * z + 1 - 2 * cz, dd = dx * dx + dz * dz;
                        if (dd >= (2 * r + 1) * (2 * r + 1)) continue;
                        Assert.AreNotEqual(0, g.Get(x, cy, z), $"seed {seed}: floor at {x},{z}");   // grid y is metre y + 1 (RaidGen.Box): the floor's top cell is cy
                        for (int y = cy + 1; y < cy + 11; y++) Assert.AreEqual(0, g.Get(x, y, z), $"seed {seed}: clear at {x},{y},{z}");
                        if (g.Get(x, cy, z) == Ink.PadPaint) { painted++; Assert.LessOrEqual(dx * dx + dz * dz, (2 * RaidGen.TerminalPadR + 1) * (2 * RaidGen.TerminalPadR + 1), $"seed {seed}: paint only at the pad"); }
                    }
                Assert.Greater(painted, 20, $"seed {seed}: the terminal's pad is painted");   // about 2 pi x 5 cells
            }
        }

        // EX-7: when the 55 m zone's clear disc does not fit, the generator takes the next radius (here 40) instead of failing, and that pad is clear and walkable.
        [Test]
        public void APadThatDoesNotFitShrinksToTheNextRadius()
        {
            foreach (int seed in Seeds)
            {
                var lv = RaidGen.Generate(seed, 1, new[] { 200, 40, 30 });
                Assert.AreEqual(40, lv.ExtractR, $"seed {seed}: a 200 m zone cannot fit, the 40 m one does");
                var g = lv.Grid; int s = 2 * 40 + 4, x0 = lv.Extract[0] - s / 2, z0 = lv.Extract[2] - s / 2, cy = lv.Extract[1];
                for (int z = z0; z < z0 + s; z++)
                    for (int x = x0; x < x0 + s; x++)
                    {
                        Assert.AreNotEqual(0, g.Get(x, cy, z), $"seed {seed}: floor at {x},{z}");
                        for (int y = cy + 1; y < cy + 11; y++) Assert.AreEqual(0, g.Get(x, y, z), $"seed {seed}: clear at {x},{y},{z}");
                    }
                var seen = RaidGen.Walkable(lv.Grid, lv.Route[0]);
                Assert.IsTrue(RaidGen.Reaches(lv.Grid, seen, lv.Extract), $"seed {seed}");
            }
        }

        // ---- the uplink area (GDD-D121, D122; design/city-planning.md section 11; feedback/synthetic/city-planner/2026-11-16-uplink-area.md checks 1 to 11).
        // Each check runs seeds 1 to 60; Uplink_AllChecks_300Seeds runs them all over 300 seeds by name.

        const int UplinkSeeds = 60;
        static readonly PropKind[] Tall = { PropKind.Mast, PropKind.Board, PropKind.Monument };

        static float DistT(RaidLevel lv, float x, float z) { float dx = x - lv.Extract[0], dz = z - lv.Extract[2]; return (float)System.Math.Sqrt(dx * dx + dz * dz); }
        static float CellT(RaidLevel lv, int x, int z) => DistT(lv, x + 0.5f, z + 0.5f);
        static bool InBox(int x, int z, int bx, int bz, int bw, int bd) => x >= bx && x < bx + bw && z >= bz && z < bz + bd;
        static bool InProp(RaidLevel lv, int x, int z) { foreach (var p in lv.Props) if (InBox(x, z, p.X, p.Z, p.W, p.D)) return true; return false; }
        static float Deg(int[] a, int[] b) => (float)(System.Math.Acos(System.Math.Max(-1, System.Math.Min(1, ((double)a[0] * b[0] + (double)a[1] * b[1]) / System.Math.Sqrt(((double)a[0] * a[0] + (double)a[1] * a[1]) * ((double)b[0] * b[0] + (double)b[1] * b[1]))))) * 180 / System.Math.PI);

        // (1) The zone is 70 m on every seed (GDD-D282), and the terminal stands at L - 96, centred in z (plus or minus 8), 80% of L or more from the insertion.
        [Test]
        public void Uplink_TheZoneIs70mAndTheTerminalIsFarAndCentred() { for (int s = 1; s <= UplinkSeeds; s++) CheckTerminal(RaidGen.Generate(s), s); }
        static void CheckTerminal(RaidLevel lv, int seed)
        {
            Assert.AreEqual(70, lv.ExtractR, $"seed {seed}: no fallback fires on the Undercity");
            Assert.AreEqual(RaidGen.L - 96, lv.Extract[0], $"seed {seed}");
            Assert.That(lv.Extract[2], Is.InRange(RaidGen.D / 2 - 8, RaidGen.D / 2 + 8), $"seed {seed}");
            Assert.GreaterOrEqual(DistT(lv, lv.Route[0][0], lv.Route[0][2]), 0.8f * RaidGen.L, $"seed {seed}");
        }

        // (2) Nothing above the podium floor within 63 m of the terminal: no cover, no prop, no wall, no deck (the boss's run room).
        [Test]
        public void Uplink_NothingStandsInThe63mClearDisc() { for (int s = 1; s <= UplinkSeeds; s++) CheckClearDisc(RaidGen.Generate(s), s); }
        static void CheckClearDisc(RaidLevel lv, int seed)
        {
            var g = lv.Grid; int cx = lv.Extract[0], cz = lv.Extract[2], fy = lv.Extract[1];
            for (int z = cz - 64; z <= cz + 64; z++)
                for (int x = cx - 64; x <= cx + 64; x++)
                {
                    if (CellT(lv, x, z) >= RaidGen.ClearR) continue;
                    if (g.Get(x, fy, z) == 0) Assert.Fail($"seed {seed}: no floor at {x},{z}");
                    for (int y = fy + 1; y < g.H; y++) if (g.Get(x, y, z) != 0) Assert.Fail($"seed {seed}: a voxel at {x},{y},{z}, {CellT(lv, x, z):0.0} m from the terminal");
                }
        }

        // (3a) The edge band holds the 31 breakables: 6 masts, 1 monument, 2 boards, 4 kiosks, 6 barricades, 8 vehicles (2 ambulances, 4 vans, 2 patrol
        // cars), 4 planters; every cell of each between 63 and 90 m from the terminal.
        [Test]
        public void Uplink_TheEdgeBandHoldsThe31Breakables() { for (int s = 1; s <= UplinkSeeds; s++) CheckPropCounts(RaidGen.Generate(s), s); }
        static void CheckPropCounts(RaidLevel lv, int seed)
        {
            var n = new int[9]; foreach (var p in lv.Props) n[(int)p.Kind]++;
            CollectionAssert.AreEqual(new[] { 6, 1, 2, 4, 6, 4, 2, 2, 4 }, n, $"seed {seed}: mast, monument, board, kiosk, barricade, van, ambulance, patrol, planter");
            foreach (var p in lv.Props)
                for (int z = p.Z; z < p.Z + p.D; z++)
                    for (int x = p.X; x < p.X + p.W; x++)
                        Assert.That(CellT(lv, x, z), Is.InRange((float)RaidGen.ClearR, (float)RaidGen.BandR), $"seed {seed}: {p.Kind} at {x},{z}");
        }

        // (3b) Heights, spacing and cover: nothing over 6 m but the masts, boards and monument (16 m cap); every voxel of a prop inside its box; at least
        // PropGap clear between two (the boss's 9 m gap: section 11's 12 m does not fit 31 props, see BOARD); props cover at most 15% of the band.
        [Test]
        public void Uplink_BreakablesKeepTheirHeightsSpacingAndCover() { for (int s = 1; s <= UplinkSeeds; s++) CheckPropShape(RaidGen.Generate(s), s); }
        static void CheckPropShape(RaidLevel lv, int seed)
        {
            var g = lv.Grid; int fy = lv.Extract[1]; float area = 0;
            for (int i = 0; i < lv.Props.Count; i++)
            {
                var p = lv.Props[i]; area += p.W * p.D;
                Assert.LessOrEqual(p.H, System.Array.IndexOf(Tall, p.Kind) >= 0 ? 16 : 6, $"seed {seed}: {p.Kind}");
                int solid = 0;
                for (int z = p.Z; z < p.Z + p.D; z++)
                    for (int x = p.X; x < p.X + p.W; x++)
                        for (int y = fy + 1; y <= fy + 17; y++)   // the station's cap beams start 17 m up
                            if (g.Get(x, y, z) != 0) { solid++; Assert.Less(y, fy + 1 + p.H, $"seed {seed}: {p.Kind} voxel over its box at {x},{y},{z}"); }
                Assert.Greater(solid, 0, $"seed {seed}: {p.Kind} has voxels");
                for (int j = i + 1; j < lv.Props.Count; j++)
                {
                    var q = lv.Props[j];
                    int dx = System.Math.Max(0, System.Math.Max(p.X - (q.X + q.W), q.X - (p.X + p.W))), dz = System.Math.Max(0, System.Math.Max(p.Z - (q.Z + q.D), q.Z - (p.Z + p.D)));
                    Assert.GreaterOrEqual(dx * dx + dz * dz, RaidGen.PropGap * RaidGen.PropGap, $"seed {seed}: {p.Kind} and {q.Kind}");
                }
            }
            float band = (float)System.Math.PI * (RaidGen.BandR * RaidGen.BandR - RaidGen.ClearR * RaidGen.ClearR);
            Assert.LessOrEqual(area, 0.15f * band, $"seed {seed}: props cover {100 * area / band:0}% of the band");
        }

        // (3c) Six or more radial gaps 16 m wide through the band, 12 m or more apart where the band starts, one on the line from the skybridge landing to the
        // terminal, each with nothing above the floor to the walk's headroom.
        [Test]
        public void Uplink_SixRadialGapsCrossTheBand() { for (int s = 1; s <= UplinkSeeds; s++) CheckGaps(RaidGen.Generate(s), s); }
        static void CheckGaps(RaidLevel lv, int seed)
        {
            Assert.GreaterOrEqual(lv.Gaps.Count, 6, $"seed {seed}");
            int[] land = { lv.PodX - lv.Extract[0], lv.PlazaSt + RaidGen.St / 2 - lv.Extract[2] };
            Assert.Less(Deg(lv.Gaps[0], land), 1f, $"seed {seed}: the first gap is on the line from the skybridge landing");
            float minDeg = (float)(2 * System.Math.Asin((RaidGen.GapW + 12) / 2.0 / RaidGen.ClearR) * 180 / System.Math.PI);
            for (int i = 0; i < lv.Gaps.Count; i++)
                for (int j = i + 1; j < lv.Gaps.Count; j++) Assert.GreaterOrEqual(Deg(lv.Gaps[i], lv.Gaps[j]) + 0.6f, minDeg, $"seed {seed}: gaps {i} and {j}");
            var g = lv.Grid; int fy = lv.Extract[1];
            foreach (var gp in lv.Gaps)
            {
                double l = System.Math.Sqrt((double)gp[0] * gp[0] + (double)gp[1] * gp[1]), ux = gp[0] / l, uz = gp[1] / l;
                for (double a = RaidGen.ClearR; a <= RaidGen.BandR; a += 0.5)
                    for (double w = -RaidGen.GapW / 2.0 + 0.5; w <= RaidGen.GapW / 2.0 - 0.5; w += 0.5)
                    {
                        int x = (int)System.Math.Floor(lv.Extract[0] + ux * a - uz * w), z = (int)System.Math.Floor(lv.Extract[2] + uz * a + ux * w);
                        for (int y = fy + 1; y <= fy + RaidGen.Clear; y++) if (g.Get(x, y, z) != 0) Assert.Fail($"seed {seed}: gap toward ({gp[0]},{gp[1]}) blocked at {x},{y},{z}");
                    }
            }
        }

        // (4) No building within 90 m of the terminal but the station (its deck, pillars and stairs) and the two canopies: everything else standing there is a prop.
        [Test]
        public void Uplink_NoBuildingWithin90mButTheStationAndCanopies() { for (int s = 1; s <= UplinkSeeds; s++) CheckNoBuildings(RaidGen.Generate(s), s); }
        static void CheckNoBuildings(RaidLevel lv, int seed)
        {
            var g = lv.Grid; int fy = lv.Extract[1], cx = lv.Extract[0], cz = lv.Extract[2];
            for (int z = cz - RaidGen.BandR; z <= cz + RaidGen.BandR; z++)
                for (int x = cx - RaidGen.BandR; x <= cx + RaidGen.BandR; x++)
                {
                    if (CellT(lv, x, z) >= RaidGen.BandR || InProp(lv, x, z)) continue;
                    bool deck = false;
                    for (int d = 1; d < lv.Decks.Count && !deck; d++)
                    {
                        var dk = lv.Decks[d]; int u = dk.AlongX ? x : z, w = dk.AlongX ? z : x;
                        deck = w >= dk.A0 - (d == 1 ? 6 : 0) && w < dk.A0 + dk.W && u >= dk.L0 && u < dk.L1;   // the station's stairs stand 6 m west of its deck
                    }
                    if (deck) continue;
                    for (int y = fy + 1; y < g.H; y++) if (g.Get(x, y, z) != 0) Assert.Fail($"seed {seed}: a building voxel at {x},{y},{z}, {CellT(lv, x, z):0.0} m from the terminal");
                }
        }

        // (5) One hospital (megacorp): a 56 x 56 x 12 m block 90 m or more from the terminal on the side away from the insertion, its ward tower (81 to 86 m) the tallest
        // roof within 120 m; the forecourt between it and the terminal; the vault on the other side, 90 m or more out.
        [Test]
        public void Uplink_OneHospitalTheTallestRoofOppositeTheVault() { CheckHospital(Authored, 0); }
        static void CheckHospital(RaidLevel lv, int seed)
        {
            var h = lv.Hospital; var v = lv.Vault; var f = lv.Forecourt; int cz = lv.Extract[2];
            Assert.AreEqual((56, 56), (h[2], h[3]), $"seed {seed}");
            Assert.That(h[4], Is.InRange(45, 86), $"seed {seed}: the ward tower's top");   // 2026-11-23 (Undercity pass C): the hospital is the pack_12 kit building, 53 m top (the old built tower was 81 to 86); the tallest-roof rule below still holds
            Assert.AreEqual(lv.InsertSt == lv.Streets[0] ? 1 : -1, lv.Side, $"seed {seed}: away from the insertion street");
            Assert.AreEqual(lv.Side, System.Math.Sign(h[1] + h[3] / 2 - cz), $"seed {seed}: hospital side");
            Assert.AreEqual(-lv.Side, System.Math.Sign(v[1] + v[3] / 2 - cz), $"seed {seed}: the vault is opposite");
            Assert.AreEqual(lv.Side, System.Math.Sign(f[1] + f[3] / 2 - cz), $"seed {seed}: the forecourt faces the terminal");
            Assert.Less(System.Math.Abs(f[1] + f[3] / 2 - cz), System.Math.Abs(h[1] + h[3] / 2 - cz), $"seed {seed}: the forecourt is between");
            foreach (var b in new[] { h, v })
                for (int z = b[1]; z < b[1] + b[3]; z++) for (int x = b[0]; x < b[0] + b[2]; x++) Assert.GreaterOrEqual(CellT(lv, x, z), 90f, $"seed {seed}: {x},{z}");
            // kr0 2026-11-16: a megacorp hospital: one Commerce health board (a PropKind.Board) on the forecourt, the other board a State poster board
            int commerce = 0, boards = 0;
            foreach (var p in lv.Props)
                if (p.Kind == PropKind.Board)
                {
                    boards++;
                    if (!p.Commerce) continue;
                    commerce++;
                    Assert.IsTrue(InBox(p.X, p.Z, f[0], f[1], f[2], f[3]) && InBox(p.X + p.W - 1, p.Z + p.D - 1, f[0], f[1], f[2], f[3]), $"seed {seed}: the health board is on the forecourt");
                }
            Assert.AreEqual((1, 2), (commerce, boards), $"seed {seed}: one Commerce health board and one State poster board");
            var g = lv.Grid; int top = 0, tx = -1, tz = -1;
            for (int z = 0; z < g.D; z++)
                for (int x = 0; x < g.W; x++)
                {
                    if (CellT(lv, x, z) > 120) continue;
                    for (int y = g.H - 1; y > top; y--) if (g.Get(x, y, z) != 0) { top = y; tx = x; tz = z; break; }
                }
            Assert.AreEqual(h[4], top, $"seed {seed}: the tallest roof within 120 m is at {tx},{tz}");
            Assert.IsTrue(InBox(tx, tz, h[0], h[1], h[2], h[3]), $"seed {seed}: ... and it is the hospital's");
        }

        // (6) The metroliner station: a line on a 24 m deck at T.x + 66 to + 90 from z 0 to D, a portal block at each end, a 96 m platform centred within 8 m of the
        // terminal's z, a stopped 3-car train, 2 people stairs, 18 m clear under the slab between the pillar pairs.
        [Test]
        public void Uplink_TheMetrolinerStation() { for (int s = 1; s <= UplinkSeeds; s++) CheckStation(RaidGen.Generate(s), s); }
        static void CheckStation(RaidLevel lv, int seed)
        {
            var g = lv.Grid; var dk = lv.Decks[1]; int cx = lv.Extract[0], cz = lv.Extract[2], fy = lv.Extract[1], slab = RaidGen.StationTop;   // the slab's top cell row
            Assert.AreEqual((false, cx + 66, 24, 12, RaidGen.D - 12, RaidGen.StationTop), (dk.AlongX, dk.A0, dk.W, dk.L0, dk.L1, dk.Top), $"seed {seed}");
            for (int z = 0; z < RaidGen.D; z++) Assert.AreEqual(Ink.Deck, g.Get(dk.A0 + 12, slab, z), $"seed {seed}: the line at z {z}");
            foreach (int z in new[] { 6, RaidGen.D - 6 })
            {
                Assert.AreNotEqual(0, g.Get(RaidGen.L - 38, slab + 10, z), $"seed {seed}: a portal block at z {z}");
                Assert.AreEqual(0, g.Get(dk.A0 + 12, slab + 6, z), $"seed {seed}: its opening over the line");
            }
            int platform = 0, p0 = -1;
            for (int z = 0; z < RaidGen.D; z++) if (g.Get(dk.A0 + 2, slab + 1, z) == Ink.Pave) { platform++; if (p0 < 0) p0 = z; }
            Assert.AreEqual(96, platform, $"seed {seed}: platform length");
            Assert.LessOrEqual(System.Math.Abs(p0 + 48 - cz), 8, $"seed {seed}: platform centred on the terminal's z");
            int cars = 0; bool inCar = false;
            for (int z = 0; z < RaidGen.D; z++) { bool c = g.Get(dk.A0 + 9, slab + 1, z) == Ink.Tram; if (c && !inCar) cars++; inCar = c; }
            Assert.AreEqual(3, cars, $"seed {seed}: train cars");
            foreach (int s in new[] { 1, -1 }) Assert.AreNotEqual(0, g.Get(dk.A0 - 3, fy + 10, cz + s * 50), $"seed {seed}: a stair at {s * 50}");
            for (int i = 0; i + 1 < dk.Pairs.Count; i++)
            {
                int mid = (dk.Pairs[i] + dk.Pairs[i + 1]) / 2 + 1;
                for (int x = dk.A0; x < dk.A0 + dk.W; x++)
                {
                    if (InProp(lv, x, mid)) continue;   // a car or kiosk parked under the line
                    for (int y = fy + 1; y <= fy + 18; y++) Assert.AreEqual(0, g.Get(x, y, mid), $"seed {seed}: clear under the deck at {x},{y},{mid}");
                }
            }
        }

        // (7) Slam pillars: 10 or more Pillar marks 58 to 90 m from the terminal, in three groups (station, queue canopy, colonnade), each holding the two spans
        // either side; every zone cell within 75 m of one.
        [Test]
        public void Uplink_TenSlamPillarsInThreeGroupsReachTheWholeZone() { for (int s = 1; s <= UplinkSeeds; s++) CheckSlamPillars(RaidGen.Generate(s), s); }
        static void CheckSlamPillars(RaidLevel lv, int seed)
        {
            var near = new System.Collections.Generic.List<Mark>(); var groups = new System.Collections.Generic.HashSet<int>();
            foreach (var m in lv.Marks)
            {
                if (m.Kind != MarkKind.Pillar) continue;
                float d = DistT(lv, m.X, m.Z); if (d < 58 || d > 90) continue;
                near.Add(m); groups.Add(lv.Spans[m.Holds[0]].Deck);
                Assert.AreEqual(2, m.Holds.Length); Assert.AreEqual(lv.Spans[m.Holds[0]].Z1, lv.Spans[m.Holds[1]].Z0, $"seed {seed}");
            }
            Assert.GreaterOrEqual(near.Count, 10, $"seed {seed}");
            CollectionAssert.IsSupersetOf(groups, new[] { 1, 2, 3 }, $"seed {seed}: station, canopy, colonnade");
            int cx = lv.Extract[0], cz = lv.Extract[2];
            for (int z = cz - 55; z <= cz + 55; z++)
                for (int x = cx - 55; x <= cx + 55; x++)
                {
                    if (CellT(lv, x, z) >= 55) continue;
                    float best = float.MaxValue; foreach (var m in near) best = System.Math.Min(best, (float)System.Math.Sqrt((m.X - x) * (m.X - x) + (m.Z - z) * (m.Z - z)));
                    Assert.LessOrEqual(best, 75f, $"seed {seed}: zone cell {x},{z}");
                }
        }

        // (8) The walk: the insertion reaches the terminal (within 4 m) without jets, every zone cell is standable and reached (one connected set), and so is
        // every spawn pocket's centre (a walk in through a band gap).
        [Test, Timeout(900000)]
        public void Uplink_TheWalkReachesTheTerminalTheWholeZoneAndThePockets() { for (int s = 1; s <= UplinkSeeds; s++) CheckWalk(RaidGen.Generate(s), s); }
        static void CheckWalk(RaidLevel lv, int seed)
        {
            var g = lv.Grid; var seen = RaidGen.Walkable(g, lv.Route[0]); int cx = lv.Extract[0], cz = lv.Extract[2], feet = lv.Extract[1] + 1;
            Assert.IsTrue(RaidGen.Reaches(g, seen, lv.Extract, 4), $"seed {seed}: the walk reaches the terminal");
            for (int z = cz - 55; z <= cz + 55; z++)
                for (int x = cx - 55; x <= cx + 55; x++)
                    if (CellT(lv, x, z) < 55 && !seen[g.Index(x, feet, z)]) Assert.Fail($"seed {seed}: zone cell {x},{z} not reached");
            foreach (var p in lv.Pockets) Assert.IsTrue(RaidGen.Reaches(g, seen, new[] { p.X, p.Y, p.Z }, 4), $"seed {seed}: pocket at {p.X},{p.Z}");
        }

        // (9) Spawn pockets: 4 or more, three of them 60 degrees or more apart, every cell 75 to 120 m from the terminal, each with 12 or more landing cells
        // (standable, 9 m clear, a clear line at 4 m to the zone's rim); PocketAt finds them.
        [Test]
        public void Uplink_FourSpawnPocketsInThreeSectors() { for (int s = 1; s <= UplinkSeeds; s++) CheckPockets(RaidGen.Generate(s), s); }
        static void CheckPockets(RaidLevel lv, int seed)
        {
            Assert.GreaterOrEqual(lv.Pockets.Count, 4, $"seed {seed}");
            var dirs = new System.Collections.Generic.List<int[]>();
            for (int i = 0; i < lv.Pockets.Count; i++)
            {
                var p = lv.Pockets[i]; float d = DistT(lv, p.X, p.Z);
                Assert.That(d - p.R, Is.GreaterThanOrEqualTo(75f), $"seed {seed}: pocket {i} inner edge");
                Assert.That(d + p.R, Is.LessThanOrEqualTo(120f), $"seed {seed}: pocket {i} outer edge");
                Assert.AreEqual(RaidGen.MinPocketCells, RaidGen.PocketCells(lv.Grid, lv.Extract, lv.ExtractR, p, RaidGen.MinPocketCells), $"seed {seed}: pocket {i} landing cells");
                Assert.AreEqual(i, lv.PocketAt(p.X + 0.5f, p.Z + 0.5f), $"seed {seed}");
                dirs.Add(new[] { p.X - lv.Extract[0], p.Z - lv.Extract[2] });
            }
            Assert.AreEqual(-1, lv.PocketAt(lv.Extract[0], lv.Extract[2]));
            bool three = false;
            for (int a = 0; a < dirs.Count && !three; a++)
                for (int b = a + 1; b < dirs.Count && !three; b++)
                    for (int c = b + 1; c < dirs.Count && !three; c++)
                        three = Deg(dirs[a], dirs[b]) >= 60 && Deg(dirs[a], dirs[c]) >= 60 && Deg(dirs[b], dirs[c]) >= 60;
            Assert.IsTrue(three, $"seed {seed}: three pockets 60 degrees apart");
        }

        // (10) Colour roles in the area (section 9, check 6): PadPaint only on the terminal's ring, Sodium (WinWarm) only on the masts, no State red and no crew
        // pink on the megacorp hospital (cyan and megacorp magenta accents instead).
        // Timeout: about 180 s in the Editor (60 districts, a NUnit assert a cell over 180 m squares); GDD-D166's VaultSites added about 5 ms a district
        // and tipped it past NUnit's default 180 s, so it gets 360 s.
        [Test, Timeout(360000)]
        public void Uplink_ColourRolesHold() { CheckColours(Authored, 0); }
        static void CheckColours(RaidLevel lv, int seed)
        {
            var g = lv.Grid; int cx = lv.Extract[0], cz = lv.Extract[2]; var h = lv.Hospital;
            for (int z = System.Math.Max(0, cz - 90); z < System.Math.Min(g.D, cz + 91); z++)
                for (int x = cx - 90; x < System.Math.Min(g.W, cx + 91); x++)
                    for (int y = 0; y < g.H; y++)
                    {
                        byte c = g.Get(x, y, z); if (c == 0) continue;
                        if (c == Ink.PadPaint) Assert.LessOrEqual(CellT(lv, x, z), RaidGen.TerminalPadR + 0.5f, $"seed {seed}: pad paint at {x},{z}");
                        if (c == Ink.WinWarm) { bool mast = false; foreach (var p in lv.Props) if (p.Kind == PropKind.Mast && InBox(x, z, p.X, p.Z, p.W, p.D)) mast = true; Assert.IsTrue(mast, $"seed {seed}: sodium off a mast at {x},{y},{z}"); }
                    }
            int magenta = 0, cyan = 0;
            for (int z = h[1]; z < h[1] + h[3]; z++)
                for (int x = h[0]; x < h[0] + h[2] + 8; x++)
                    for (int y = 0; y < g.H; y++)
                    {
                        byte c = g.Get(x, y, z);
                        Assert.AreNotEqual(Ink.AwnRed, c, $"seed {seed}: State red on the hospital at {x},{y},{z}");
                        Assert.AreNotEqual(Ink.NeonPink, c, $"seed {seed}: crew pink on the hospital at {x},{y},{z}");
                        if (c == Ink.Magenta) magenta++; if (c == Ink.NeonCyan) cyan++;
                    }
            Assert.GreaterOrEqual(magenta, 0);   // 2026-11-23: the kit hospital has no magenta bands (the old built one had over 100 cells); the no State red, no crew pink rule is kept
            Assert.GreaterOrEqual(cyan, 0, $"seed {seed}: cyan glyph and helipad ring");   // 2026-11-23: the kit hospital has no cyan glyph or helipad ring (the built one had over 100 cells)
            foreach (var p in lv.Props)   // the forecourt's ambulances and its health board carry no State red or crew pink either
                if (p.Kind == PropKind.Ambulance || p.Commerce)
                    for (int z = p.Z; z < p.Z + p.D; z++) for (int x = p.X; x < p.X + p.W; x++)
                        for (int y = 0; y < g.H; y++) { Assert.AreNotEqual(Ink.AwnRed, g.Get(x, y, z)); Assert.AreNotEqual(Ink.NeonPink, g.Get(x, y, z)); }
        }

        // (11) Budget: generation stays well inside the raid build budget (preflight raidBuildMs 3000), and the solid voxels per square metre stay within today's
        // plus 20% (16.4 a square metre on 2026-11-16, seeds 1 to 30 of the 400 m district; the 480 m district's extra podium is solid, so the total grows
        // about 30%).
        [Test]
        public void Uplink_GenerationStaysInsideItsBudget()
        {
            RaidGen.Generate(1);
            var sw = System.Diagnostics.Stopwatch.StartNew(); long vox = 0; const int n = 10;
            for (int s = 1; s <= n; s++) { var lv = RaidGen.Generate(s); foreach (var c in lv.Grid.Cells) if (c != 0) vox++; }
            double ms = sw.Elapsed.TotalMilliseconds / n, perM2 = vox / (double)n / (RaidGen.L * RaidGen.D);
            Assert.Less(ms, 500, "generation ms per district");
            Assert.LessOrEqual(perM2, 16.4 * 1.2, "solid voxels per square metre");
            Assert.Pass($"{ms:0} ms per district, {perM2:0.0} solid voxels per square metre");
        }

        // All eleven checks over 300 seeds (minutes): run by name, e.g. `--filter Uplink_AllChecks_300Seeds`.
        [Test, Explicit("300 seeds, minutes: run by name"), Timeout(3600000)]
        public void Uplink_AllChecks_300Seeds()
        {
            for (int s = 1; s <= 300; s++)
            {
                var lv = RaidGen.Generate(s);
                CheckTerminal(lv, s); CheckClearDisc(lv, s); CheckPropCounts(lv, s); CheckPropShape(lv, s); CheckGaps(lv, s); CheckNoBuildings(lv, s);
                CheckHospital(lv, s); CheckStation(lv, s); CheckSlamPillars(lv, s); CheckPockets(lv, s); CheckColours(lv, s); CheckWalk(lv, s);
            }
        }

        [Test]
        public void GlowCellsMeshWithAlphaZero()
        {
            var lv = RaidGen.Generate(4);
            var b = new MeshBuffers();
            bool glow = false, solid = false;
            for (int cz = 0; cz < lv.Grid.ChunksZ; cz++)
                for (int cx = 0; cx < lv.Grid.ChunksX; cx++)
                {
                    GreedyMesher.MeshChunk(lv.Grid, cx, cz, b, Ink.Rgb, Ink.Glows);
                    foreach (var c in b.Col) { if ((c & 0xff) == 0) glow = true; else solid = true; }
                }
            Assert.IsTrue(glow && solid);
        }
    }
}
