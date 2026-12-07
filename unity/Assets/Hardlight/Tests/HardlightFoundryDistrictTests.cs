using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // The slice 2 hookup: District takes a profile. The Undercity stays the default (RaidGen pins and goldens guard that); the Foundry
    // builds its chunks and a nav layer from FoundryGen's level at the alert-2 mission layout.
    public class HardlightFoundryDistrictTests
    {
        [Test]
        public void TheFoundryDistrict_BuildsChunksAndItsGridBakesANav_OnSeed4()
        {
            var d = new District(4, new List<HlEvent>(), ProfileId.FoundryBelt);
            Assert.AreEqual(ProfileId.FoundryBelt, d.Level.Profile);
            Assert.IsNotNull(d.Level.Mission);
            Assert.Greater(d.Chunks.Count, 2);
            // M2: op 2 builds the authored foundry.json (FoundryGen on the pinned seed only baked its first version)
            var map = Hardlight.Gen.Maps.AuthoredMap.Build(Hardlight.Gen.Maps.AuthoredMap.Parse(Hardlight.Gen.Maps.AuthoredMap.FileSource("foundry")), new Hardlight.Gen.Maps.FoundryKitShapes(), DistrictProfile.FoundrySeed);
            Assert.AreEqual(map.Grid.Hash(), d.Level.Grid.Hash(), "built from the authored foundry.json (M2)");
            var nav = new Nav(d.Grid);
            Assert.Greater(nav.LiveCount, 0);
            int goal = nav.NodeAt(d.Level.Extract[0], d.Level.Extract[1], d.Level.Extract[2]);
            Assert.GreaterOrEqual(goal, 0, "the terminal stands on a nav node");
            Assert.IsTrue(d.Level.Marks.Exists(m => m.Kind == MarkKind.Site));
            var d2 = new District(4, new List<HlEvent>(), ProfileId.FoundryBelt);
            Assert.AreEqual(d.Chunks.Count, d2.Chunks.Count, "two builds match");
        }

        [Test]
        public void TwoOp2Raids_WithDifferentRaidSeeds_BuildTheSameFoundryGrid()   // slice M0
        {
            var a = new District(4, new List<HlEvent>(), ProfileId.FoundryBelt);
            var b = new District(9001, new List<HlEvent>(), ProfileId.FoundryBelt);
            Assert.AreEqual(a.Level.Grid.Hash(), b.Level.Grid.Hash(), "one Foundry whatever the raid seed");
            Assert.AreEqual(4242, DistrictProfile.FoundrySeed);
        }

        [Test]
        public void TheDefaultDistrict_IsTheUndercity()
        {
            var d = new District(4, new List<HlEvent>());
            Assert.AreEqual(ProfileId.Undercity, d.Level.Profile);
            Assert.IsNull(d.Level.Mission);
            // Undercity pass C: the default district is the one authored Undercity map (GDD-D196), not RaidGen's seeded layout.
            Assert.AreEqual(Hardlight.Gen.Maps.AuthoredMap.Build(Hardlight.Gen.Maps.AuthoredMap.LoadCached("undercity"), UcKitShapes.Provider, 4).Grid.Hash(), d.Level.Grid.Hash());
            // Relay (GDD-D167), Liberation (GDD-D208), LibCamera (GDD-D214), Tutorial (GDD-D213) and Droid (GDD-D278) sit after the Foundry kinds in the enum; the authored Undercity always places its relays, its Liberation zone and its droids.
            Assert.IsTrue(d.Level.Marks.TrueForAll(m => m.Kind <= MarkKind.Glass || m.Kind == MarkKind.Relay || m.Kind == MarkKind.Liberation || m.Kind == MarkKind.LibCamera || m.Kind == MarkKind.Tutorial || m.Kind == MarkKind.Droid), "no Foundry mark kind on the Undercity (review L5)");
        }
    }
}
