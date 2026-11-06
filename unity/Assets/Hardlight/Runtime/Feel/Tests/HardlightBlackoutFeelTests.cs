using System;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // The Blackout feel (juicer, GDD-D74 to D77; game-feel GF-1, GF-2, GF-7, GF-8): the shut-off glyph, the reboot warning, the boss's resist,
    // the drone's fall cue and the music duck. Pure numbers and the cue map only. One rule per test.
    public class HardlightBlackoutFeelTests
    {
        static HlEvent Off(EnemyKind k, float v = 10f) => new HlEvent { Type = HlEv.EnemyOff, A = 5, B = (int)k, V = v };

        [Test]
        public void TheGlyphShowsOnEveryKindWhileOff([Values] EnemyKind kind)
        {
            Assert.IsTrue(OffLook.ShowGlyph(true, false, 4f), kind.ToString());
        }

        [Test]
        public void TheGlyphNeedsAnEnemyThatIsAliveLandedAndOff()
        {
            Assert.IsFalse(OffLook.ShowGlyph(false, false, 4f), "dead");
            Assert.IsFalse(OffLook.ShowGlyph(true, true, 4f), "still dropping in");
            Assert.IsFalse(OffLook.ShowGlyph(true, false, 0f), "rebooted");
        }

        [Test]
        public void TheGlyphIsSteadyUntilTheLastTwoSeconds()
        {
            Assert.AreEqual(0f, OffLook.FlickerHz(8f, false));
            Assert.AreEqual(0f, OffLook.FlickerHz(2.01f, false));
            Assert.Greater(OffLook.FlickerHz(1.9f, false), 0f);
        }

        [Test]
        public void TheFlickerSpeedsUpAsTheRebootNears()
        {
            Assert.Greater(OffLook.FlickerHz(0.2f, false), OffLook.FlickerHz(1.8f, false));
        }

        [Test]
        public void TheFlickerNeverPassesThreeHertz()
        {
            for (float off = 0.01f; off < 12f; off += 0.01f) Assert.LessOrEqual(OffLook.FlickerHz(off, false), 3f + 1e-4f);
        }

        [Test]
        public void ReducedEffectsKeepTheGlyphStatic()
        {
            for (float off = 0.01f; off < 12f; off += 0.05f) Assert.AreEqual(0f, OffLook.FlickerHz(off, true));
            Assert.AreEqual(1f, OffLook.Alpha(0.5f, 0f));
        }

        [Test]
        public void TheFlickerDimsTheGlyphAndNeverBlinksItOut()
        {
            for (float p = 0f; p <= 1f; p += 0.01f)
            {
                float a = OffLook.Alpha(p, 3f);
                Assert.GreaterOrEqual(a, OffLook.MinAlpha - 1e-4f); Assert.LessOrEqual(a, 1f + 1e-4f);
            }
        }

        [Test]
        public void TheGlyphIsTwoOpenLinksAndAZigzag()
        {
            foreach (int side in new[] { -1, 1 })
            {
                var a = OffLook.LinkPoint(side, 0); var b = OffLook.LinkPoint(side, OffLook.LinkPoints - 1);
                Assert.Greater(Vector2.Distance(a, b), 0.1f, "the link is open: it is broken");
                Assert.AreEqual(side, Mathf.Sign(OffLook.LinkPoint(side, OffLook.LinkPoints / 2).x), "each link sits on its own side");
            }
            Assert.GreaterOrEqual(OffLook.ZigCount, 4);
        }

        [Test]
        public void TheBossResistBarSpansItsThreeSeconds()
        {
            Assert.AreEqual(3f, OffLook.BossOffSeconds, 1e-4f);
            Assert.AreEqual(1f, OffLook.ResistShare(3f), 1e-4f);
            Assert.AreEqual(0.5f, OffLook.ResistShare(1.5f), 1e-4f);
            Assert.AreEqual(0f, OffLook.ResistShare(0f));
        }

        [Test]
        public void TheBossHintIsForBossesAndOnlyOnce()
        {
            Assert.IsTrue(OffLook.HintDue(false, (int)EnemyKind.Boss));
            Assert.IsFalse(OffLook.HintDue(true, (int)EnemyKind.Boss), "seen already");
            Assert.IsFalse(OffLook.HintDue(false, (int)EnemyKind.Walker), "not a boss");
            Assert.AreEqual("Bosses resist Blackout", OffLook.HintText);
        }

        [Test]
        public void ABossResistsWithItsOwnNoteAndAShakeAndOthersGroanQuietly()
        {
            var boss = FeelCues.For(Off(EnemyKind.Boss, 3f)); var walker = FeelCues.For(Off(EnemyKind.Walker));
            Assert.AreEqual(Sfx.BossResist, boss.Sound);
            Assert.AreNotEqual(boss.Sound, walker.Sound);
            Assert.Greater(boss.Trauma, 0f); Assert.AreEqual(0f, walker.Trauma);
            Assert.Less(boss.Trauma, FeelCues.For(new HlEvent { Type = HlEv.Heavy, G = Metr0niks.Core.Grade.Perfect }).Trauma);
        }

        [Test]
        public void EveryOrdinaryKindShareOneShutOffSound([Values(EnemyKind.Drone, EnemyKind.Walker, EnemyKind.Sniper, EnemyKind.Tick, EnemyKind.Bulwark)] EnemyKind kind)
        {
            Assert.AreEqual(Sfx.OffDown, FeelCues.For(Off(kind)).Sound);
        }

        [Test]
        public void ASwarmGoingDarkIsRateGated()
        {
            Assert.Greater(FeelCues.For(Off(EnemyKind.Drone)).Gap, 0f);
            Assert.Greater(FeelCues.For(new HlEvent { Type = HlEv.EnemyOn }).Gap, 0f);
        }

        [Test]
        public void TheRebootHasItsOwnBlipAndTheDroneLandingIsLoud()
        {
            Assert.AreEqual(Sfx.Reboot, FeelCues.For(new HlEvent { Type = HlEv.EnemyOn }).Sound);
            var down = FeelCues.For(new HlEvent { Type = HlEv.DroneDown });
            Assert.AreEqual(Sfx.Land, down.Sound); Assert.Greater(down.Volume, 0.7f); Assert.Greater(down.Trauma, 0f);
        }

        [Test]
        public void ADronesFallFromHoverTakesUnderTwelveTenths_SoTheViewHoldsOn()
        {
            float fall = OffLook.FallTime(HlTune.DroneHover);
            Assert.Greater(fall, 0.4f); Assert.Less(fall, OffLook.FallCue, "the sim's fall is short: the view extends the cue, never the rule");
        }

        [Test]
        public void TheFallTimeFollowsTheSimGravityAndItsSpeedCap()
        {
            Assert.AreEqual(Mathf.Sqrt(2f * 8f / HlTune.DropGravity), OffLook.FallTime(8f), 1e-4f);
            Assert.Greater(OffLook.FallTime(100f), OffLook.FallTime(50f));
        }

        [Test]
        public void TheSparkTrailRunsThroughTheFallAndSmouldersToTwelveTenths()
        {
            Assert.IsTrue(OffLook.TrailOn(0.3f, true));
            Assert.IsTrue(OffLook.TrailOn(1.0f, false), "landed at 0.6 s, still smouldering");
            Assert.IsFalse(OffLook.TrailOn(1.3f, false), "and then it stops");
        }

        [Test]
        public void ReducedEffectsHalveTheTrail()
        {
            Assert.AreEqual(2f * OffLook.TrailInterval(true, false), OffLook.TrailInterval(true, true), 1e-5f);
        }

        [Test]
        public void TheWhineIsStretchedToTheFallAndClamped()
        {
            Assert.AreEqual(1.4f / 0.7f, OffLook.WhinePitch(1.4f, 0.7f), 1e-4f);
            Assert.AreEqual(3f, OffLook.WhinePitch(1.4f, 0.01f));
            Assert.AreEqual(0.6f, OffLook.WhinePitch(1.4f, 60f));
        }

        [Test]
        public void TheBossShudderDiesAwayStaysUnderItsCapAndSoftensWhenReduced()
        {
            float peak = 0f, peakRed = 0f;
            for (float t = 0f; t < OffLook.ShudderSeconds; t += 0.002f) { peak = Mathf.Max(peak, Mathf.Abs(OffLook.Shudder(t, false))); peakRed = Mathf.Max(peakRed, Mathf.Abs(OffLook.Shudder(t, true))); }
            Assert.LessOrEqual(peak, OffLook.ShudderMetres + 1e-4f);
            Assert.Less(peakRed, peak * 0.5f);
            Assert.AreEqual(0f, OffLook.Shudder(OffLook.ShudderSeconds + 0.01f, false));
        }

        [Test]
        public void TheCapsAreBounded()
        {
            Assert.LessOrEqual(OffLook.MaxGlyphs, 32); Assert.LessOrEqual(OffLook.MaxWhines, 4); Assert.LessOrEqual(OffLook.MaxTrailsPerFrame, 8);
        }

        [Test]
        public void TheNewSoundsFitTheRateGate()
        {
            Assert.Less(Enum.GetValues(typeof(Sfx)).Length, 128);
            Assert.Greater((int)Sfx.BossResist, (int)Sfx.SniperLand, "appended: earlier indices did not move");
        }

        [Test]
        public void TheFallWhineClipIsAboutOneAndAHalfSeconds()
        {
            var c = HlSynth.Build(Sfx.FallWhine);
            try { Assert.AreEqual(1.4f, c.length, 0.05f); } finally { UnityEngine.Object.DestroyImmediate(c); }
        }

        [Test]
        public void TheMusicDucksToAboutHalfWhileACircleLives()
        {
            Assert.AreEqual(1f, MusicPlan.BlackoutGain(0f));
            Assert.AreEqual(1f - MusicPlan.BlackoutDuck, MusicPlan.BlackoutGain(1f), 1e-5f);
            Assert.Greater(MusicPlan.BlackoutGain(1f), 0.4f, "ducked, not muted");
        }

        [Test]
        public void TheMusicRecoversOverOneSecondAfterTheCircleEnds()
        {
            float k = 1f;
            for (int i = 0; i < 5; i++) k = MusicPlan.BlackoutStep(k, false, 0.1f);
            Assert.AreEqual(0.5f, k, 1e-4f, "half way after half a second");
            for (int i = 0; i < 5; i++) k = MusicPlan.BlackoutStep(k, false, 0.1f);
            Assert.AreEqual(0f, k, 1e-4f);
        }

        [Test]
        public void TheMusicDucksInQuicklyButNotInstantly()
        {
            float k = MusicPlan.BlackoutStep(0f, true, 0.1f);
            Assert.Greater(k, 0f); Assert.Less(k, 1f);
        }

        [Test]
        public void ALongFrameCannotJumpTheDuck()
        {
            Assert.AreEqual(MusicPlan.BlackoutStep(1f, false, 0.1f), MusicPlan.BlackoutStep(1f, false, 5f), 1e-5f);
        }
    }
}
