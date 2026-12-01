using System;
using Hardlight.Gen.Maps;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // Foundry 2's grey box (plan tasks M1 and M2): resources/Maps/foundry2.json loads through the Foundry reader, and each mission builds on it and runs
    // without an exception. The shipped "foundry" map is untouched: District.FoundryMapName only switches in the FoundryLab scene.
    public class HardlightFoundry2MapTests
    {
        string was;
        [SetUp] public void Use() { was = District.FoundryMapName; District.FoundryMapName = "foundry2"; }
        [TearDown] public void Restore() { District.FoundryMapName = was; }

        static Raid Make(RaidSpec s) => new Raid(s, HlTune.Seed, 1, true, HlTune.Seed, null, null, null, null, null);

        [Test]
        public void TheMapLoadsAndHasThreeRelaysAndATerminal()
        {
            Assert.IsTrue(AuthoredMap.Has("foundry2"));
            var r = Make(OpFlow_FoundryUplink());
            Assert.AreEqual(3, r.Relays.Count);
            Assert.AreEqual(475f, r.ExtractX, 0.01f);
            Assert.AreEqual(255f, r.ExtractZ, 0.01f);
        }

        [Test]
        public void TheShippedFoundryIsUntouchedBySwitchingBack()
        {
            District.FoundryMapName = "foundry";
            var r = Make(RaidSpec.Convoy(2));
            Assert.AreNotEqual(475f, r.ExtractX, "foundry.json terminal is elsewhere");
        }

        [TestCase(RaidKind.Convoy)] [TestCase(RaidKind.Strike)] [TestCase(RaidKind.Uplink)]
        public void EachMissionRunsFor30SecondsOnTheMap(RaidKind kind)
        {
            var spec = kind == RaidKind.Convoy ? RaidSpec.Convoy(2) : kind == RaidKind.Strike ? RaidSpec.Strike(2) : OpFlow_FoundryUplink();
            var r = Make(spec);
            Assert.NotNull(r.Mechs[0]);
            for (int i = 0; i < 60 * 30; i++) r.Step(new[] { new PilotInput() });
            Assert.IsTrue(r.Mechs[0].Y >= 0f && !float.IsNaN(r.Mechs[0].X));
        }

        // Walkability by street, with the Foundry's own mech walk: the insertion reaches every route point, the terminal, the depot, the dock, the pickup,
        // each Sabotage site's ground entry and the three lane corners; nothing the missions need is walled off.
        [Test]
        public void EverythingTheMissionsNeedIsReachableOnFoot()
        {
            var lv = new District(HlTune.Seed, null, Hardlight.Gen.ProfileId.FoundryBelt, 2).Level;
            var f = lv.Foundry; var p = f.Profile; var m = f.Mission; var g = lv.Grid;
            var seen = Hardlight.Gen.FoundryGen.Walk(g, lv.Route[0], p.WalkClear, p.WalkFoot, p.MaxDrop);
            for (int i = 0; i < lv.Route.Length; i++) Assert.IsTrue(Hardlight.Gen.RaidGen.Reaches(g, seen, lv.Route[i], 4), "route point " + i);
            Assert.IsTrue(Hardlight.Gen.RaidGen.Reaches(g, seen, lv.Extract, 4), "the terminal");
            Assert.IsTrue(Hardlight.Gen.RaidGen.Reaches(g, seen, m.Depot, 4), "the depot");
            Assert.IsTrue(Hardlight.Gen.RaidGen.Reaches(g, seen, m.Dock, 4), "the dock");
            Assert.IsTrue(Hardlight.Gen.RaidGen.Reaches(g, seen, m.Pickup, 4), "the pickup");
            foreach (var pt in m.ConvoyRoute) Assert.IsTrue(Hardlight.Gen.RaidGen.Reaches(g, seen, pt, 4), "convoy route point " + pt[0] + "," + pt[2]);
            for (int i = 0; i < m.Strike.Length; i++) Assert.IsTrue(Hardlight.Gen.RaidGen.Reaches(g, seen, m.Strike[i].Entry, 4), "site " + (i + 1) + " entry");
            Assert.AreEqual(3, m.Strike.Length);
        }

        // The Warden's clear disc (GDD: 63 m round the terminal): no grid column in it holds a solid voxel above the floor row (row 0).
        [Test]
        public void TheWardensClearDiscHoldsNothingStanding()
        {
            var r = Make(OpFlow_FoundryUplink());
            var g = new District(HlTune.Seed, null, Hardlight.Gen.ProfileId.FoundryBelt, 2).Level.Grid;
            float v = g.VoxPerM, cx = r.ExtractX * v, cz = r.ExtractZ * v, rad = 63f * v; int bad = 0, sx = -1, sz = -1, sy = -1;
            for (int z = 0; z < g.D; z++)
                for (int x = 0; x < g.W; x++)
                {
                    float dx = x + 0.5f - cx, dz = z + 0.5f - cz;
                    if (dx * dx + dz * dz >= rad * rad) continue;
                    for (int y = 1; y < g.H; y++)
                        if (g.Get(x, y, z) != 0) { if (bad++ == 0) { sx = x; sz = z; sy = y; } break; }
                }
            Assert.AreEqual(0, bad, bad + " columns stand in the clear disc, first at voxel " + sx + "," + sy + "," + sz);
        }

        // OpFlow lives in the Runtime assembly; the same spec in sim terms (the Foundry's Warden Uplink).
        static RaidSpec OpFlow_FoundryUplink() => new RaidSpec { Kind = RaidKind.Uplink, Profile = Hardlight.Gen.ProfileId.FoundryBelt, Rule = RaidRule.FurnaceDraft, Alert = 2, Boss = BossKind.Warden, Tune = MissionTune.Default };
    }
}
