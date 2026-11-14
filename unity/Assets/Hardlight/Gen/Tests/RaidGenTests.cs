using NUnit.Framework;

namespace Hardlight.Gen.Tests
{
    // Hardlight district generator: one property per test. The hashes below are Hardlight's own (kr0, 2026-11-03: "make the hardlight level
    // less dense and physically bigger"); they no longer match the web twin in level-concepts/ink-raid, which stays as the Raid Lab built it.
    public class RaidGenTests
    {
        static readonly int[] Seeds = { 1, 2, 3, 4, 5, 6, 7, 8, 42, 1234 };

        // Re-recorded 2026-11-11: the extraction ring is painted at 16 m (was 12) and its posts move out with it (kr0 after playing D).
        // Re-recorded 2026-11-12 (GDD-D103): a 64 m reserve keeps the 30 m zone clear, only the terminal's 5 m pad is painted, the posts are gone.
        // Re-recorded 2026-11-14 (GDD-D109): the zone is 45 m, so the pad reserve is 94 m (2R + 4), placed before the vault tower (which slides along z off it); the pad and the towers
        // around it move, and every later Range draw moves with them.
        [TestCase(1, 1, "0e74eb910f8e62d9")]
        [TestCase(4, 1, "3de5769e2f07cedf")]
        [TestCase(42, 1, "c069facf625ea9dd")]
        [TestCase(1, 2, "b46075e2c9026d40")]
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
        public void EveryDistrictHasOneInsertionVaultAndPadAndTwoUplinks()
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
                Assert.AreEqual((1, 1, 1, 2), (ins, vault, pad, up), $"seed {seed}");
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

        [Test]
        public void TheDistrictIsAbout1_8TimesBiggerOnEachSide()
        {
            Assert.GreaterOrEqual(RaidGen.L, 192 * 1.6f); Assert.GreaterOrEqual(RaidGen.D, 192 * 1.6f);
            Assert.LessOrEqual(RaidGen.L, 192 * 2.2f); Assert.LessOrEqual(RaidGen.D, 192 * 2.2f);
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
            foreach (int seed in new[] { 1, 4, 5, 42 })
            {
                var lv = RaidGen.Generate(seed); var g = lv.Grid; int bad = 0; string where = "";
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
            for (int seed = 1; seed <= 50; seed++)
            {
                var lv = RaidGen.Generate(seed); int[] p = lv.Extract, i = lv.Route[1];
                double d = System.Math.Sqrt((p[0] - i[0]) * (p[0] - i[0]) + (p[2] - i[2]) * (p[2] - i[2]));
                Assert.GreaterOrEqual(d, 0.5 * System.Math.Max(RaidGen.L, RaidGen.D), $"seed {seed}");
            }
        }

        // The point is the Route's end, has the Extract mark, and its zone is 45 m (GDD-D109, kr0 2026-11-14; was 30 from 2026-11-12, 16 and 12 before).
        [Test]
        public void TheExtractionPointIsTheRoutesEnd()
        {
            foreach (int seed in Seeds)
            {
                var lv = RaidGen.Generate(seed); var end = lv.Route[lv.Route.Length - 1];
                CollectionAssert.AreEqual(end, lv.Extract, $"seed {seed}");
                Assert.AreEqual(RaidGen.ExtractR, lv.ExtractR);
                Assert.AreEqual(45, lv.ExtractR, "GDD-D109: the zone is 45 m");
                Assert.IsTrue(lv.Marks.Exists(m => m.Kind == MarkKind.Extract && m.X == end[0] && m.Z == end[2]), $"seed {seed}");
            }
        }

        // The full zone's floor is clear: nothing stands on the podium floor inside the 30 m ring (10 m of air above it), and only the terminal's
        // small pad is painted (GDD-D103: the zone grows out of the terminal, no fixed ring).
        [Test]
        public void TheExtractionZoneHasAClearFloorAndAPaintedTerminalPad()
        {
            foreach (int seed in Seeds)
            {
                var lv = RaidGen.Generate(seed); var g = lv.Grid; int cx = lv.Extract[0], cy = lv.Extract[1], cz = lv.Extract[2], r = lv.ExtractR, painted = 0;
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

        // GDD-D109 / EX-7: the whole 2R + 4 = 94 m square of the pad is floor with 10 m of air over it (no tower, no cover, no vault), and the walk guarantee holds
        // for 300 seeds, not 40: the climb seeds are random.
        [Test, Timeout(900000)]
        public void ThePadReserveIsClearAndTheWalkHolds_60Seeds() => PadReserveAndWalk(60);

        // The same over 300 seeds (about 5 minutes): run by name, e.g. `unity command test run --mode EditMode --filter ThePadReserveIsClearAndTheWalkHolds_300Seeds`.
        [Test, Explicit("300 seeds, minutes: run by name"), Timeout(1800000)]
        public void ThePadReserveIsClearAndTheWalkHolds_300Seeds() => PadReserveAndWalk(300);

        static void PadReserveAndWalk(int seeds)
        {
            for (int seed = 1; seed <= seeds; seed++)
            {
                var lv = RaidGen.Generate(seed); var g = lv.Grid;
                Assert.AreEqual(RaidGen.ExtractR, lv.ExtractR, $"seed {seed}: the fallback was not needed");
                int s = 2 * lv.ExtractR + 4, x0 = lv.Extract[0] - s / 2, z0 = lv.Extract[2] - s / 2, cy = lv.Extract[1];
                for (int z = z0; z < z0 + s; z++)
                    for (int x = x0; x < x0 + s; x++)
                    {
                        if (g.Get(x, cy, z) == 0) Assert.Fail($"seed {seed}: no floor at {x},{z}");
                        for (int y = cy + 1; y < cy + 11; y++) if (g.Get(x, y, z) != 0) Assert.Fail($"seed {seed}: solid at {x},{y},{z} in the pad reserve");
                    }
                var seen = RaidGen.Walkable(lv.Grid, lv.Route[0]);
                Assert.IsTrue(RaidGen.Reaches(lv.Grid, seen, lv.Extract), $"seed {seed}: the walk from the insertion reaches the point");
                int[] p = lv.Extract, i = lv.Route[1];
                Assert.GreaterOrEqual(System.Math.Sqrt((p[0] - i[0]) * (p[0] - i[0]) + (p[2] - i[2]) * (p[2] - i[2])), 0.5 * System.Math.Max(RaidGen.L, RaidGen.D), $"seed {seed}: the point is far from the insertion");
            }
        }

        // EX-7: when the 45 m pad does not fit the generator shrinks it (40 m, then 30 m) instead of failing, and the smaller pad is clear too.
        [Test]
        public void APadThatDoesNotFitShrinksToTheNextRadius()
        {
            foreach (int seed in Seeds)
            {
                var lv = RaidGen.Generate(seed, 1, new[] { 200, 40, 30 });
                Assert.AreEqual(40, lv.ExtractR, $"seed {seed}: a 404 m pad cannot fit, the 40 m one does");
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

        // The cover check alone (the pad fits the podium, the plaza's planters reach into it) forces 45 to 40 or 30: a 55 m pad's reserve runs into the planters on some seeds,
        // and then the generator takes the next radius that clears them, never one that does not.
        [Test]
        public void CoverInTheWay_ShrinksThePadToTheNextRadiusThatClearsIt()
        {
            int shrunk = 0;
            for (int seed = 1; seed <= 120; seed++)
            {
                var lv = RaidGen.Generate(seed, 1, new[] { 55, 45, 40 });
                if (lv.ExtractR == 55) continue;
                shrunk++;
                var g = lv.Grid; int s = 2 * lv.ExtractR + 4, x0 = lv.Extract[0] - s / 2, z0 = lv.Extract[2] - s / 2, cy = lv.Extract[1];
                for (int z = z0; z < z0 + s; z++)
                    for (int x = x0; x < x0 + s; x++)
                        for (int y = cy + 1; y < cy + 11; y++) Assert.AreEqual(0, g.Get(x, y, z), $"seed {seed}: clear at {x},{y},{z} for the {lv.ExtractR} m pad");
            }
            Assert.Greater(shrunk, 0, "the 55 m pad met the plaza's cover on at least one of 120 seeds");
        }

        [Test]
        public void TheVaultTowerNeverStandsOnThePad()
        {
            foreach (int seed in Seeds)
            {
                var lv = RaidGen.Generate(seed); var v = lv.Marks.Find(m => m.Kind == MarkKind.Vault);
                int s = 2 * lv.ExtractR + 4, x0 = lv.Extract[0] - s / 2, z0 = lv.Extract[2] - s / 2;
                Assert.IsFalse(v.X >= x0 && v.X < x0 + s && v.Z >= z0 && v.Z < z0 + s, $"seed {seed}: the vault door is off the pad");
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
