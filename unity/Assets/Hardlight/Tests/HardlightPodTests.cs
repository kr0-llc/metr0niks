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
    }
}
