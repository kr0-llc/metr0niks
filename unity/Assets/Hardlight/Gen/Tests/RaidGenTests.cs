using NUnit.Framework;

namespace Hardlight.Gen.Tests
{
    // Hardlight district generator: one property per test. The hashes below are Hardlight's own (kr0, 2026-11-03: "make the hardlight level
    // less dense and physically bigger"); they no longer match the web twin in level-concepts/ink-raid, which stays as the Raid Lab built it.
    public class RaidGenTests
    {
        static readonly int[] Seeds = { 1, 2, 3, 4, 5, 6, 7, 8, 42, 1234 };

        [TestCase(1, 1, "e53f15bdbfccb285")]
        [TestCase(4, 1, "5eed4ffce3d3883b")]
        [TestCase(42, 1, "98377d12342fd190")]
        [TestCase(1, 2, "ecc95cb54b8830fc")]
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
