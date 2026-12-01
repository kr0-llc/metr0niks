using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    /// <summary>GDD-D234 (kr0 2026-12-01, "whole op timer"): RulesProfile.OpTicksStart is a view input only. Two raids on one seed, one with
    /// 10 minutes of op time banked, step the same and hash the same, so the op timer can never desync co-op or move a golden. Sim tier.</summary>
    public class HardlightOpTimerHashTests
    {
        [Test]
        public void TheBankedOpTime_ChangesNoRule_TheRaidsHashAlike()
        {
            var a = new Raid(HlTune.Seed, 1, rules: RulesProfile.Default);
            var b = new Raid(HlTune.Seed, 1, rules: RulesProfile.Default.With(q => q.OpTicksStart = 36000));
            Assert.AreEqual(36000, b.Rules.OpTicksStart);
            Assert.AreEqual(a.StateHash(), b.StateHash(), "at the drop");
            for (int t = 0; t < 900; t++)
            {
                a.Step(new[] { RaidFixtures.Idle(a.Mechs[0]) }); b.Step(new[] { RaidFixtures.Idle(b.Mechs[0]) });
                a.Events.Clear(); b.Events.Clear();
                if (t % 300 == 299) Assert.AreEqual(a.StateHash(), b.StateHash(), "tick " + a.Tick);
            }
            Assert.AreEqual(900, a.Tick); Assert.AreEqual(a.StateHash(), b.StateHash());
        }
    }
}
