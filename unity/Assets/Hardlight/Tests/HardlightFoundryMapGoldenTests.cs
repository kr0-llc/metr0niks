using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Gen.Maps;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // Slice M2 of design/plans/2026-11-23-foundry-authored-map.md, the sim half: op 2's District builds from foundry.json
    // (AuthoredMap.Has("foundry")) and the raid seed moves nothing in it. Slice M4 (the Convoy lane) edits the file by hand, so the
    // generator's nav parity is retired (the file is hand-authored; the bake is archived); the grid pin is Gen/Tests/FoundryMapBakeTests.
    // One rule per test.
    public class HardlightFoundryMapGoldenTests
    {
        static RaidLevel FromFile() => AuthoredMap.Build(AuthoredMap.LoadCached("foundry"), new FoundryKitShapes(), DistrictProfile.FoundrySeed);

        [Test]
        public void OpTwosDistrict_BuildsFromTheFoundryMap()
        {
            Assert.IsTrue(AuthoredMap.Has("foundry"), "Resources/Maps/foundry.json");
            var d = new District(11, new List<HlEvent>(), ProfileId.FoundryBelt);
            Assert.AreEqual(ProfileId.FoundryBelt, d.Level.Profile);
            Assert.AreEqual(0, d.Level.Foundry.Draws, "no FoundryGen draws: the level came from the file");
            Assert.AreEqual(FromFile().Marks.Count, d.Level.Marks.Count, "marks");
        }

        [Test]
        public void TheFoundryDistrict_CarvesTheSameChunksAtEveryRaidSeed()
        {
            var a = new District(4, new List<HlEvent>(), ProfileId.FoundryBelt); var b = new District(9001, new List<HlEvent>(), ProfileId.FoundryBelt);
            Assert.AreEqual(a.Grid.Hash(), b.Grid.Hash(), "the raid seed moves nothing");
            Assert.AreEqual(a.Chunks.Count, b.Chunks.Count, "chunks");
            Assert.AreEqual(a.Anchored, b.Anchored, "anchored");
        }

        [Test]
        public void TheAlert_SetsOnlyHowManyStrikeSitesTheOpAsks()
        {
            var lo = new District(4, new List<HlEvent>(), ProfileId.FoundryBelt, 2); var hi = new District(4, new List<HlEvent>(), ProfileId.FoundryBelt, 4);
            var p = DistrictProfile.Foundry;
            Assert.AreEqual((p.StrikeSitesAt(2), p.StrikeSitesAt(4)), (lo.Level.Mission.SitesWanted, hi.Level.Mission.SitesWanted));
            Assert.AreEqual(lo.Level.Mission.Strike.Length, hi.Level.Mission.Strike.Length, "the map's three compounds");
            Assert.AreEqual(lo.Grid.Hash(), hi.Grid.Hash());
        }

        [Test]
        public void TheHandshakesMapHash_CoversTheFoundryMap()
        {
            ulong both = District.MapsHash();
            CollectionAssert.Contains(District.MapNames, "foundry");
            var keep = AuthoredMap.Source;
            try
            {
                AuthoredMap.Source = n => n == "foundry" ? AuthoredMap.FileSource(n) + " " : AuthoredMap.FileSource(n);
                Assert.AreNotEqual(both, District.MapsHash(), "one byte more in foundry.json moves the hash");
            }
            finally { AuthoredMap.Source = keep; }
        }
    }
}
