using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using static Hardlight.Tests.RaidFixtures;

namespace Hardlight.Tests
{
    // Workstream A (fix pass): the repair pod, one rule per test.
    public class HardlightPodTests
    {
        [Test]
        public void TheDefaultProfile_HealsFortyPercent_NotFifty()
        {
            Assert.AreEqual(0.4f, RulesProfile.Default.PodHeal, 1e-6f);
        }

        [Test]
        public void ARepairPod_HealsFortyPercentOfMaxArmour()
        {
            var r = new Raid(HlTune.Seed, 1, false); var m = r.Mechs[0]; m.Armor = 10f;
            r.Pods.Add(new Pod { Id = 77, Type = PodType.Repair, X = m.X + 1f, Y = m.Y, Z = m.Z, Landed = true });
            r.Step(new[] { Idle(m) });
            Assert.AreEqual(10f + m.MaxArmor * 0.4f, m.Armor, 1e-3f);
        }
        // GDD-D270 (kr0 2026-12-07, ported from SailOut): a repair pod waits for a mech at full armour; an Overclock does not.
        [Test]
        public void ARepairPod_WaitsForAMechAtFullArmour_ThenHealsOnceHurt()
        {
            var r = new Raid(HlTune.Seed, 1, false); var m = r.Mechs[0]; m.Armor = m.MaxArmor;
            r.Pods.Add(new Pod { Id = 77, Type = PodType.Repair, X = m.X + 1f, Y = m.Y, Z = m.Z, Landed = true });
            r.Step(new[] { Idle(m) });
            Assert.AreEqual(1, r.Pods.Count, "the repair pod is still on the floor");
            Assert.AreEqual(0, r.PodsTakenByMechs);
            Assert.IsTrue(r.RepairWaits(r.Pods[0], m));
            m.Armor = m.MaxArmor - 30f;
            Assert.IsFalse(r.RepairWaits(r.Pods[0], m));
            r.Step(new[] { Idle(m) });
            Assert.AreEqual(0, r.Pods.Count, "taken once the mech is hurt");
            Assert.AreEqual(m.MaxArmor, m.Armor, 1e-3f);
        }

        [Test]
        public void AnOverclockPod_IsTakenAtFullArmour()
        {
            var r = new Raid(HlTune.Seed, 1, false); var m = r.Mechs[0]; m.Armor = m.MaxArmor;
            r.Pods.Add(new Pod { Id = 78, Type = PodType.Overclock, X = m.X + 1f, Y = m.Y, Z = m.Z, Landed = true });
            r.Step(new[] { Idle(m) });
            Assert.AreEqual(0, r.Pods.Count);
            Assert.Greater(m.Overclock, 0f);
        }
    }
}
