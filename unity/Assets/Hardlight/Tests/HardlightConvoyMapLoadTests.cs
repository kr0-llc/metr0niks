using System.Linq;
using Hardlight.Gen.Maps;
using Hardlight.Sim;
using NUnit.Framework;
using static Hardlight.Tests.ConvoyFixtures;

namespace Hardlight.Tests
{
    // GDD-D195: op 2's Convoy reads the authored foundry.json's door and hazard records (Raid.ConvoyMapFor = FromAuthoredMap). One rule per test.
    public class HardlightConvoyMapLoadTests
    {
        static MapSpec Spec => AuthoredMap.Has("foundry") ? AuthoredMap.LoadCached("foundry") : null;

        [Test]
        public void TheBakedMap_GivesTheConvoyItsDoorsAndHazards_OrNoneCleanly()
        {
            var r = Make(); var s = Spec;
            int doors = s == null ? 0 : FoundryMapMissions.Doors(s).Count, hz = s == null ? 0 : FoundryMapMissions.Hazards(s).Count(h => h.Missions == null || h.Missions.Contains("convoy"));
            Assert.AreEqual(doors, r.Doors.Count); Assert.AreEqual(hz, r.Hazards.Count);
            if (doors > 0) Assert.Greater(r.Doors.Count, 0);
            if (hz > 0) Assert.Greater(r.Hazards.Count, 0);
        }

        [Test]
        public void SecondsClearsAndTheH2Pair_AreRead()
        {
            var r = Make(); if (r.Hazards.Count == 0) Assert.Inconclusive("foundry.json has no hazard records yet");
            var h6 = r.Hazards.FirstOrDefault(h => h.Rec.Name == "H6"); if (h6 != null) Assert.AreEqual(12f, h6.Rec.Seconds);
            var h3 = r.Hazards.FirstOrDefault(h => h.Rec.Name == "H3"); if (h3 != null) { Assert.Greater(h3.Rec.Clears.Length, 0); Assert.AreEqual(HazardKind.Drop, h3.Rec.Kind); }
            int pair = r.Hazards.Count(h => h.Rec.Group == "H2");
            Assert.AreEqual(r.Hazards.Select(h => h.Rec.Group).Distinct().Count(), r.HazardGroups);
            if (pair == 2) Assert.AreEqual(r.Hazards.Count - 1, r.HazardGroups, "H2a and H2b are one");
        }

        [Test]
        public void TheSweepRecord_LoadsAsASweep()
        {
            var r = Make(); var h8 = r.Hazards.FirstOrDefault(h => h.Rec.Kind == HazardKind.Sweep);
            if (h8 == null) Assert.Inconclusive("no sweep record yet");
            Assert.Greater(h8.Rec.Arm, 0f); Assert.Less(h8.Rec.From, h8.Rec.To); Assert.Greater(h8.Rec.Life, 0f);
        }

        [Test]
        public void AnUplinkRaid_ReadsNoConvoyRecords()   // GDD-D206 slice C: the Undercity's own crew hazards U1 to U6 arm in its Uplink, never foundry.json's
        {
            var r = new Raid(RaidSpec.Uplink(), 4, 1, true, 4);
            Assert.AreEqual(0, r.Doors.Count);
            Assert.IsTrue(r.Hazards.All(h => h.Rec.Name.StartsWith("U")), string.Join(",", r.Hazards.Select(h => h.Rec.Name)));
        }
    }
}
