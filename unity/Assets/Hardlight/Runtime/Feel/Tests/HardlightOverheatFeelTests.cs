using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // kr0 report 8adc17c1 (2026-12-07): juice for the overheat lockout (OverheatFeel, FeelCues). Views only; one rule per test.
    public class HardlightOverheatFeelTests
    {
        [Test] public void ALockedFrame_VentsSteam_ThinningAsItCools()
        {
            float t = 0f;
            Assert.AreEqual(0, OverheatFeel.Puffs(ref t, 0.05f, 3f, 3f, false), "not every frame");
            Assert.AreEqual(OverheatFeel.PuffMax, OverheatFeel.Puffs(ref t, OverheatFeel.PuffEvery, 3f, 3f, false), "the lock's start vents hardest");
            Assert.AreEqual(OverheatFeel.PuffMin, OverheatFeel.Puffs(ref t, OverheatFeel.PuffEvery, 0.01f, 3f, false), "almost cool: a thin wisp");
        }

        [Test] public void AnUnlockedFrame_VentsNothing_AndTheBarIsPlain()
        {
            float t = 1f;
            Assert.AreEqual(0, OverheatFeel.Puffs(ref t, 1f, 0f, 3f, false));
            Assert.AreEqual(0f, t, "the vent timer resets");
            Assert.AreEqual(0f, OverheatFeel.BarPulse(0f, 1.23f, false));
        }

        [Test] public void ReducedEffects_VentHalfAsOften_AndTheBarHoldsSteady()
        {
            float t = 0f;
            Assert.AreEqual(0, OverheatFeel.Puffs(ref t, OverheatFeel.PuffEvery * 1.5f, 3f, 3f, true));
            Assert.Greater(OverheatFeel.Puffs(ref t, OverheatFeel.PuffEvery, 3f, 3f, true), 0);
            Assert.AreEqual(OverheatFeel.BarPulse(2f, 0.1f, true), OverheatFeel.BarPulse(2f, 0.37f, true), "no throb");
            Assert.Greater(OverheatFeel.BarPulse(2f, 0.1f, true), 0f);
        }

        [Test] public void TheLock_KicksTheLens_AndBlowsABigVent()
        {
            var c = FeelCues.For(new HlEvent { Type = HlEv.Overheat, A = 0 });
            Assert.Greater(c.Trauma, 0f); Assert.Greater(c.Punch, 0f);
            Assert.AreEqual(Burst.Steam, c.Burst); Assert.GreaterOrEqual(c.Count, 24);
            Assert.AreEqual(Burst.Steam, FeelCues.For(new HlEvent { Type = HlEv.Cooled, A = 0 }).Burst, "a last breath as the guns unlock");
        }
    }
}
