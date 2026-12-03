using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // The juice pass for the roster: each extra exists, is rate limited, and the hold-frame caps stay under the existing ones.
    public class HardlightRosterFxTests
    {
        static Extra X(HlEv t, int b = 0, float v = 0) => RosterExtras.For(new HlEvent { Type = t, B = b, V = v });

        [Test] public void ALatchedTickPulsesTheScreenEdgeLightly() { var x = X(HlEv.TickLatched); Assert.Greater(x.Hurt, 0f); Assert.Less(x.Hurt, 0.2f); }
        [Test] public void ATickBoomFlashesTheHeatBar() { Assert.IsTrue(X(HlEv.TickBoom).HeatFlash); Assert.Greater(X(HlEv.TickBoom).Hurt, X(HlEv.TickLatched).Hurt); }
        [Test] public void TheSniperLeapLeavesATrail() { Assert.IsTrue(X(HlEv.SniperHop).Trail); Assert.LessOrEqual(RosterExtras.MaxTrails, 8); }
        [Test] public void OnlyABashThatHitsGetsTheInkImpactFrame() { Assert.IsTrue(X(HlEv.BulwarkBash, 1).Impact); Assert.IsFalse(X(HlEv.BulwarkBash, 0).Impact); }
        [Test] public void AShieldBlockLayersADeflectPing() { Assert.AreEqual(Sfx.Ping, X(HlEv.ShieldBlock).Second); Assert.Greater(X(HlEv.ShieldBlock).SecondPitch, 1.5f); }
        [Test] public void TheBossRoarPushesTheCameraButPhaseOneDoesNot() { Assert.Greater(X(HlEv.BossPhase, 2).Push, 0f); Assert.AreEqual(0f, X(HlEv.BossPhase, 1).Push); }
        [Test] public void TheBossFallGetsAnImpactFrame() { Assert.IsTrue(X(HlEv.BossDown).Impact); }

        [Test]
        public void EveryExtraIsRateLimited()
        {
            foreach (var t in new[] { HlEv.TickLatched, HlEv.TickBeep, HlEv.TickBoom, HlEv.TickShaken, HlEv.SniperHop, HlEv.ShieldBlock })
                Assert.Greater(X(t).Gap, 0f, t.ToString());
            Assert.Greater(X(HlEv.BulwarkBash, 1).Gap, 0f); Assert.Greater(X(HlEv.BossDown).Gap, 0f);
        }

        [Test]
        public void HeldFramesStayUnderTheCapAndReducedEffectsDropThem()
        {
            foreach (var t in new[] { HlEv.ShieldBreak, HlEv.BossSlam, HlEv.BossDown })
            {
                Assert.IsTrue(RosterExtras.HoldsFrame(t), t.ToString());
                float hs = FeelCues.For(new HlEvent { Type = t, B = 1 }).HitStop;
                Assert.Greater(hs, 0f); Assert.LessOrEqual(hs, 0.08f);
            }
            bool was = FeelSettings.Reduced;
            try { FeelSettings.Reduced = true; Assert.AreEqual(0f, FeelSettings.HitStop(0.08f)); Assert.IsFalse(FeelSettings.ImpactFrame); }
            finally { FeelSettings.Reduced = was; }
        }

        // kr0 report d5f062a6: snipers are easy to lose; a ping column over them and a bolder hop trail.
        [Test] public void ThePerchPingGrowsWithDistanceAndIsCapped()
        {
            float near = Hardlight.Runtime.SniperView.BeaconWidth(10f, false, false, 0f), far = Hardlight.Runtime.SniperView.BeaconWidth(70f, false, false, 0f), huge = Hardlight.Runtime.SniperView.BeaconWidth(9999f, false, false, 0f);
            Assert.Greater(far, near); Assert.AreEqual(Hardlight.Runtime.SniperView.BeaconBase * Hardlight.Runtime.SniperView.BeaconMax, huge, 1e-4f);
        }
        [Test] public void TheAimingPingIsWiderThanTheIdleOne() => Assert.Greater(Hardlight.Runtime.SniperView.BeaconWidth(40f, true, true, 0f), Hardlight.Runtime.SniperView.BeaconWidth(40f, false, true, 0f));
        [Test] public void ReducedEffectsKeepTheAimingPingSteady() => Assert.AreEqual(Hardlight.Runtime.SniperView.BeaconWidth(40f, true, true, 0.01f), Hardlight.Runtime.SniperView.BeaconWidth(40f, true, true, 0.5f), 1e-6f);
        [Test] public void TheHopTrailIsBoldAndLastsHalfASecond() { Assert.GreaterOrEqual(RosterExtras.TrailWidth, 1f); Assert.GreaterOrEqual(RosterExtras.TrailLife, 0.5f); }
    }
}
