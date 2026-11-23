using System.Collections.Generic;
using System.Linq;
using Hardlight.Sim;
using NUnit.Framework;
using static Hardlight.Tests.ConvoyFixtures;

namespace Hardlight.Tests
{
    // GDD-D195 dev: the truck god switch. Scripted frames; one rule per test.
    public class HardlightTruckGodTests
    {
        static void Shoot(Raid r, float dmg) { r.Orbs.Add(new Orb { X = r.Truck.X, Y = r.Truck.Y + 2, Z = r.Truck.Z, Life = 5, Dmg = dmg, From = 99 }); }

        [Test]
        public void TruckGodIsOffByDefault_AndAShotHurtsTheTruck()
        {
            var r = Stage(1); Assert.IsFalse(r.Dev.TruckGod); Assert.IsFalse(r.Dev.Any);
            float a = r.Truck.Armor; r.Truck.Shield = 0; Shoot(r, 50); Run(r, 0.2f);
            Assert.Less(r.Truck.Armor, a);
        }

        [Test]
        public void TruckGodOn_SixtySecondsOfFireLeavesTheArmourUnchanged()
        {
            var r = Stage(1); r.Dev.TruckGod = true; r.Truck.Shield = 0; float a = r.Truck.Armor;
            Run(r, 60, each: d => { d.Truck.Shield = 0; Shoot(d, 500); });
            Assert.AreEqual(a, r.Truck.Armor, 1e-4f); Assert.IsTrue(r.Truck.Alive); Assert.AreEqual(RaidState.Playing, r.State);
        }

        [Test]
        public void TruckGodOn_AClampStillStopsTheTruckAndTheClockStillRuns()
        {
            var r = Stage(4); r.Dev.TruckGod = true; r.ClampOn = true; r.ClampHp = r.ClampMax = 1e6f;
            float t = r.RaceT, a = r.Truck.Arc;
            Run(r, 3, each: d => { var m = d.Mechs[0]; m.X = d.Truck.X - 4 * d.Truck.Dx; m.Z = d.Truck.Z - 4 * d.Truck.Dz; });
            Assert.IsFalse(r.Truck.Rolling); Assert.AreEqual(a, r.Truck.Arc, 1e-3f, "still stopped by the clamp");
            Assert.Less(r.RaceT, t - 1f, "the clock still runs");
        }

        [Test]
        public void TruckGodRidesTheHostInputAsBit32_AndTheRaidAppliesIt()
        {
            Assert.AreEqual(32, DevOps.TruckGod);
            var f = new DevFlags { TruckGod = true };
            Assert.AreEqual(DevOps.TruckGod, DevOps.FlagsOf(f));
            var r = Make(); var inp = new[] { RaidFixtures.Idle(r.Mechs[0]).WithDev((byte)(DevOps.Set | DevOps.TruckGod), 0, 0) };
            r.Step(inp); Assert.IsTrue(r.Dev.TruckGod); Assert.IsFalse(r.Dev.God);
            r.Step(new[] { RaidFixtures.Idle(r.Mechs[0]).WithDev(DevOps.Set, 0, 0) }); Assert.IsFalse(r.Dev.TruckGod, "the host's state is the raid's");
        }

        [Test]
        public void TruckGodHostAndReplayAgree()
        {
            ulong Play()
            {
                var r = Make(); var d = RaidFixtures.Idle(r.Mechs[0]).WithDev((byte)(DevOps.Set | DevOps.TruckGod), 0, 0);
                for (int i = 0; i < 120; i++) r.Step(new[] { d });
                return r.StateHash();
            }
            Assert.AreEqual(Play(), Play());
        }

        [Test]
        public void TruckGodOff_TheHashIsUnchanged_OnlyOnChangesIt()
        {
            var a = Make(); var b = Make();
            b.Dev.TruckGod = true;
            Assert.AreNotEqual(a.StateHash(), b.StateHash(), "hashed while on");
            b.Dev.TruckGod = false;
            Assert.AreEqual(a.StateHash(), b.StateHash(), "off again: as a normal raid");
        }

        [Test]
        public void TruckGodCountsAsADevRaid_SoItBanksNothing()
        {
            var r = Make(); r.Dev.TruckGod = true;
            Assert.IsTrue(r.Dev.Any, "Dev.Any is what every bank and collect path refuses on");
        }
    }
}
