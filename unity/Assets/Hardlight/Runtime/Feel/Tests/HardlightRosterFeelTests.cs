using System;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using NUnit.Framework;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // The roster's cues (GDD-D66): the event-to-cue map and the synth, one rule per test.
    public class HardlightRosterFeelTests
    {
        static HlEvent Ev(HlEv t, int b = 0, float v = 0) => new HlEvent { Type = t, B = b, V = v };

        [Test]
        public void EveryRosterEventThatShouldBeHeardHasASound()
        {
            foreach (var t in new[] { HlEv.SniperLock, HlEv.SniperShot, HlEv.SniperHop, HlEv.SniperFell, HlEv.TickLatched, HlEv.TickShaken, HlEv.ShieldBlock,
                HlEv.ShieldBreak, HlEv.ShieldUp, HlEv.BulwarkTell, HlEv.BulwarkBash, HlEv.BossTell, HlEv.BossSlam, HlEv.BossWeak, HlEv.BossCall, HlEv.BossDown })
                Assert.AreNotEqual(Sfx.None, FeelCues.For(Ev(t, 1)).Sound, t.ToString());
            Assert.AreNotEqual(Sfx.None, FeelCues.For(Ev(HlEv.SniperTell, 0)).Sound, "the laser coming on is heard");
            Assert.AreEqual(Sfx.SniperLaser, FeelCues.For(Ev(HlEv.SniperTell, 1)).Stop, "a cancelled laser cuts its tone");
            Assert.AreEqual(Sfx.SniperDrop, FeelCues.For(Ev(HlEv.SniperTell, 1)).Sound, "and plays one short falling blip");
            Assert.AreEqual(Sfx.None, FeelCues.For(Ev(HlEv.BossPhase, 1)).Sound, "phase 1 is just the landing; the new phases are heard");
            Assert.AreNotEqual(Sfx.None, FeelCues.For(Ev(HlEv.BossPhase, 2)).Sound);
        }

        [Test]
        public void ASniperHitIsLouderThanAMiss_AndABossSlamIsTheLoudestThingInTheRaid()
        {
            Assert.Greater(FeelCues.For(Ev(HlEv.SniperShot, 1)).Trauma, FeelCues.For(Ev(HlEv.SniperShot, 0)).Trauma);
            float slam = FeelCues.For(Ev(HlEv.BossSlam, 2)).Trauma;
            foreach (var t in new[] { HlEv.ShieldBreak, HlEv.BulwarkBash, HlEv.SniperShot, HlEv.KnockImpact, HlEv.ChunkBroken, HlEv.MechHit })
                Assert.Greater(slam, FeelCues.For(Ev(t, 1, 30)).Trauma, t.ToString());
        }

        [Test]
        public void OnlyWalkerSizedBodiesDieHeavy()
        {
            foreach (var k in new[] { EnemyKind.Walker, EnemyKind.Bulwark, EnemyKind.Boss }) Assert.IsTrue(RosterCues.Big((int)k), k.ToString());
            foreach (var k in new[] { EnemyKind.Drone, EnemyKind.Tick, EnemyKind.Sniper }) Assert.IsFalse(RosterCues.Big((int)k), k.ToString());
            Assert.Less(FeelCues.For(Ev(HlEv.EnemyKilled, (int)EnemyKind.Tick)).Count, FeelCues.For(Ev(HlEv.EnemyKilled, (int)EnemyKind.Boss)).Count + 1);
        }

        [Test]
        public void TheRosterSoundsAreSynthesisedAndAudible()
        {
            foreach (var s in new[] { Sfx.SniperLaser, Sfx.SniperLock, Sfx.SniperCrack, Sfx.TickLatch, Sfx.TickShake, Sfx.ShieldBlock, Sfx.ShieldBreak, Sfx.ShieldUp,
                Sfx.BulwarkBash, Sfx.BossPhase, Sfx.BossRoar, Sfx.BossSlamTell, Sfx.BossSlam, Sfx.BossWeak, Sfx.BossDown })
            {
                var clip = HlSynth.Build(s);
                Assert.IsNotNull(clip, s.ToString()); Assert.Greater(clip.samples, 64, s.ToString());
            }
        }
    }
}
