using NUnit.Framework;
using Metr0niks.CityLab;

namespace Metr0niks.RaidLab.Tests
{
    // Raid Lab generator: one property per test. The hashes are shared with tests/raid-lab/raidgen-check.mjs,
    // so a pass here and there means Unity and the web lab build the same district from a seed.
    public class RaidGenTests
    {
        static readonly int[] Seeds = { 1, 2, 3, 4, 5, 6, 7, 8, 42, 1234 };

        [TestCase(1, 1, "920bf7be9d3bf839")]
        [TestCase(4, 1, "ce245b23bbd8a985")]
        [TestCase(42, 1, "d8507e4c9dbce3f1")]
        [TestCase(1, 2, "f57b0d7ecdb70640")]
        public void MatchesTheWebTwin(int seed, int v, string hash) =>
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
            for (int seed = 1; seed <= 300; seed++)
            {
                var lv = RaidGen.Generate(seed);
                int sz = lv.StairFoot[2] - 4;
                lv.Grid.FillBox(lv.PodX, 1, sz, lv.PodX + 2 * RaidGen.PodY, 1 + RaidGen.PodY, sz + 8, Ink.Podium);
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
