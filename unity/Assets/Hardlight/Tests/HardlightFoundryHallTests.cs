using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Gen.Maps;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // Foundry casting hall, slice e (design/plans/2026-11-24-foundry-casting-hall.md): the voxels the record describes, walked by the sim's own nav.
    // One map, one build; one rule per test.
    public class HardlightFoundryHallTests
    {
        static RaidLevel lv; static Nav nav;

        [OneTimeSetUp]
        public void Build()
        {
            lv = AuthoredMap.Build(AuthoredMap.Parse(AuthoredMap.FileSource("foundry")), new FoundryKitShapes(), DistrictProfile.FoundrySeed);
            nav = new Nav(lv.Grid);
        }

        static int Node(float x, float z) => nav.NodeAt(x, 1, z);

        // An Elite (7 x 7 cells, 10 tall) rolls the lane west to east through both 24 m portals: the flow field with Elite fit reaches the far side.
        [Test]
        public void AnEliteWalksTheLaneThroughTheWestAndEastPortals()
        {
            var f = new Nav.Field();
            nav.Flow(f, new List<int> { Node(230, 66) }, Nav.FitElite);
            for (int x = 246; x <= 314; x += 4)
                Assert.AreNotEqual(int.MaxValue, f.Dist[Node(x, 66)], $"an Elite at x {x}, z 66 reaches x 230");
            Assert.AreNotEqual(int.MaxValue, f.Dist[Node(330, 66)], "an Elite east of the east portal reaches the west side");
        }

        // The walk from the lane into D3's mouth through the north gap (8 m, as every other door): walkers (the nav's 5 x 5 body) pass.
        [Test]
        public void AWalkerWalksFromTheLaneThroughTheNorthGapToD3sMouth()
        {
            var f = new Nav.Field();
            nav.Flow(f, new List<int> { Node(262, 66) });
            Assert.AreNotEqual(int.MaxValue, f.Dist[Node(262, 97)], "D3's mouth reaches the lane");
            Assert.AreNotEqual(int.MaxValue, f.Dist[Node(262, 116)], "the avenue reaches the lane through the gap");
        }


        // The ramp RS (x 282-298, z 47-52, 1 m up for 2 m along) walks from its foot to DS8's floor: the nav's up-step is 2 m. The foot stands in the alcove's
        // mouth (a pilot's mech passes the lane cover skip on its 4 m west side); the nav bakes no node between the lane and the alcove (the skip is inside
        // the 5 x 5 footprint), so no walker uses the link: the south ground is the pilot's and the jets', not a walker route.
        [Test]
        public void TheRampWalksFromItsFootUpToTheEightMetreDeck()
        {
            var f = new Nav.Field();
            int foot = Node(280, 49);
            Assert.GreaterOrEqual(foot, 0, "a node at the ramp's foot");
            nav.Flow(f, new List<int> { foot });
            int deck = nav.NodeAt(306, 10, 47);
            Assert.GreaterOrEqual(deck, 0, "a node on DS8");
            Assert.AreEqual(10, nav.NY[deck], "the deck feet row (slab row 9)");
            Assert.AreNotEqual(int.MaxValue, f.Dist[deck], "DS8 is reached by the ramp");
            int corridor = Node(256, 49);
            Assert.AreNotEqual(int.MaxValue, f.Dist[corridor], "the south ground's corridor (z 47-52) joins the ramp's foot");
        }

        // The pilot's link: the alcove's west end (x 278-282, z 47-54) is free floor to 12 m, wider than a 3.1 m mech, between the lane and the ramp's foot.
        [Test]
        public void TheAlcoveLetsAMechInToTheRampsFoot()
        {
            var g = lv.Grid;
            for (int z = 47; z < 54; z++) for (int x = 278; x < 282; x++) for (int y = 1; y <= 12; y++) Assert.AreEqual(0, g.Get(x, y, z), $"solid at {x},{y - 1},{z}");
            for (int x = 278; x < 282; x++) Assert.AreNotEqual(0, g.Get(x, 0, 53), "floor");
        }

        // DN8 and DN16 are jet-only: no walk from the lane reaches them.
        [Test]
        public void TheNorthDecksAreJetOnly()
        {
            var f = new Nav.Field();
            nav.Flow(f, new List<int> { Node(270, 66) });
            foreach (var (x, y, z, what) in new[] { (300, 10, 86, "DN8"), (306, 18, 96, "DN16") })
            {
                int n = nav.NodeAt(x, y, z);
                Assert.GreaterOrEqual(n, 0, what + " has floor nodes"); Assert.AreEqual(y, nav.NY[n], what + " floor");
                Assert.AreEqual(int.MaxValue, f.Dist[n], what + " is not walkable from the lane");
            }
        }

        // On slice f's rules the real hall switches on: a Convoy raid on foundry.json has the interior and a shell, and every door's hatch is open under the cap.
        [Test]
        public void TheRealHall_SwitchesOnSliceFsRules_AndD3sHatchStaysOpen()
        {
            var r = ConvoyFixtures.Make();
            Assert.IsTrue(r.Level.Interiors.Any, "the casting hall's record");
            Assert.Greater(r.District.Shell.Count, 0, "the immune shell");
            Assert.Less(10, r.Level.Interiors.Items[0].CeilY - 12 - 1, "D3's hatch is under ceilY - h - 1");
        }
    }
}
