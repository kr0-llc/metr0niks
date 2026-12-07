using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // Juice run 2026-12-07: the Uplink ending's cues (GDD-D265): the secure payoff, the hold's climbing tick, the countdown beats. One rule per test.
    public class HardlightExtractCueTests
    {
        static HlEvent Hold(float v, int a = 0, int b = 1) => new HlEvent { Type = HlEv.ExtractHold, A = a, B = b, V = v };

        [Test] public void TheSecure_IsALowBoomWithAFlashAndNoHitStop()
        {
            var c = FeelCues.For(new HlEvent { Type = HlEv.UplinkSecure });
            Assert.AreEqual(Sfx.Boom, c.Sound); Assert.Less(c.Pitch, 0.8f); Assert.Greater(c.Flash, 0f); Assert.AreEqual(0f, c.HitStop); Assert.IsTrue(c.World);
        }

        [Test] public void TheSecure_PlaysAtTheTerminal()
        {
            Assert.AreEqual(new UnityEngine.Vector3(10f, 1f, 20f), HlFeel.Where(new HlEvent { Type = HlEv.UplinkSecure, X = 10f, Y = 1f, Z = 20f }, null));
        }

        [Test] public void TheHoldTick_ClimbsInPitchAndVolumeWithProgress()
        {
            var lo = FeelCues.For(Hold(0.1f)); var hi = FeelCues.For(Hold(0.9f));
            Assert.AreEqual(Sfx.HoldTick, lo.Sound); Assert.Greater(hi.Pitch, lo.Pitch); Assert.Greater(hi.Volume, lo.Volume);
        }

        [Test] public void TheHoldTick_IsGapLimitedAndHasNoShake()
        {
            var c = FeelCues.For(Hold(0.5f)); Assert.Greater(c.Gap, 0f); Assert.AreEqual(0f, c.Trauma);
        }

        [Test] public void AHoldLetGo_IsTheDownBlip()
        {
            Assert.AreEqual(Sfx.HoldLost, FeelCues.For(Hold(0.5f, 0, 0)).Sound);
        }

        [Test] public void APartnersHoldTick_IsSilentHere()
        {
            Assert.AreEqual(Sfx.None, FeelCues.For(Hold(0.5f, 1), 0).Sound);
            Assert.AreNotEqual(Sfx.None, FeelCues.For(Hold(0.5f, 0), 0).Sound);
        }

        [Test] public void TheCountdownStart_IsTheFirstBeatWithMildTrauma()
        {
            var c = FeelCues.For(new HlEvent { Type = HlEv.ExtractCountdown, V = 5f });
            Assert.AreEqual(Sfx.Boom, c.Sound); Assert.Greater(c.Trauma, 0f); Assert.Less(c.Trauma, 0.2f);
        }

        [Test] public void TheBeats_GrowHeavierAndTheLastTwoPitchUp()
        {
            for (int n = 5; n > 1; n--) { Assert.GreaterOrEqual(ExtractCues.Beat(n - 1).Volume, ExtractCues.Beat(n).Volume); Assert.Greater(ExtractCues.Beat(n - 1).Trauma, ExtractCues.Beat(n).Trauma); }
            Assert.Greater(ExtractCues.Beat(2).Pitch, ExtractCues.Beat(3).Pitch + 0.1f);
            Assert.Greater(ExtractCues.Beat(1).Pitch, ExtractCues.Beat(2).Pitch);
        }

        [Test] public void TheBeats_StayMildAndStrobeFree()
        {
            for (int n = 1; n <= 5; n++) { var c = ExtractCues.Beat(n); Assert.LessOrEqual(c.Trauma, 0.2f); Assert.AreEqual(0f, c.Flash); Assert.AreEqual(0f, c.HitStop); }
        }

        [Test] public void TheTicker_FiresOncePerWholeSecondFourToOne()
        {
            int last = 5; var fired = new System.Collections.Generic.List<int>();
            for (float t = 5f; t > 0f; t -= 1f / 30f)
            {
                int n = ExtractCues.TickerBeat(t, last);
                if (n != 0) { fired.Add(n); last = n; }
            }
            CollectionAssert.AreEqual(new[] { 4, 3, 2, 1 }, fired);
        }

        [Test] public void TheTicker_IsQuietWithNoCountdown()
        {
            Assert.AreEqual(0, ExtractCues.TickerBeat(0f, 5));
        }
    }
}
