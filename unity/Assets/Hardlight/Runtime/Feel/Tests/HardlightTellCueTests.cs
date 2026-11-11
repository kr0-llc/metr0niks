using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // Workstream B, juicer part: the three attacks that kill a moving player are heard before they land.
    // A tell is as loud as its strike, sounds once, and a cancelled sniper tell cuts its tone. One rule per test.
    public class HardlightTellCueTests
    {
        static HlEvent Ev(HlEv t, int a = 7, int b = 0) => new HlEvent { Type = t, A = a, B = b };

        [Test]
        public void TheWalkerRamWindUpHasItsOwnLoudSound()
        {
            var c = FeelCues.For(Ev(HlEv.WalkerTell));
            Assert.AreEqual(Sfx.RamWindup, c.Sound);
            Assert.GreaterOrEqual(c.Volume, 0.9f);
            Assert.Greater(c.Volume, 0.5f, "louder than the old 0.5 cue");
        }

        [Test]
        public void TheSniperLockToneIsDistinctFromTheLaserAndLoud()
        {
            var lockC = FeelCues.For(Ev(HlEv.SniperLock)); var laser = FeelCues.For(Ev(HlEv.SniperTell, 7, 0));
            Assert.AreEqual(Sfx.SniperLock, lockC.Sound);
            Assert.AreNotEqual(laser.Sound, lockC.Sound);
            Assert.Greater(lockC.Volume, laser.Volume);
        }

        [Test]
        public void TheBulwarkBashWindUpHasItsOwnSoundDistinctFromTheWalkers()
        {
            var c = FeelCues.For(Ev(HlEv.BulwarkTell));
            Assert.AreEqual(Sfx.BashWind, c.Sound);
            Assert.AreNotEqual(FeelCues.For(Ev(HlEv.WalkerTell)).Sound, c.Sound);
            Assert.GreaterOrEqual(c.Volume, 0.8f);
        }

        [Test]
        public void ACancelledSniperTellCutsTheLaserTone()
        {
            Assert.AreEqual(Sfx.SniperLaser, FeelCues.For(Ev(HlEv.SniperTell, 7, 1)).Stop);
            Assert.AreEqual(Sfx.None, FeelCues.For(Ev(HlEv.SniperTell, 7, 0)).Stop, "the tell that starts the laser cuts nothing");
        }

        [Test]
        public void ACancelledSniperTellStopsItsTone_InTheLedger()
        {
            var v = new TellVoices();
            Assert.IsTrue(v.Note(Ev(HlEv.SniperTell, 7, 0), out _));
            Assert.IsTrue(v.Active(HlEv.SniperTell, 7));
            Assert.IsFalse(v.Note(Ev(HlEv.SniperTell, 7, 1), out bool stop));
            Assert.IsTrue(stop, "a running tone is cut");
            Assert.IsFalse(v.Active(HlEv.SniperTell, 7));
            v.Note(Ev(HlEv.SniperTell, 8, 1), out stop);
            Assert.IsFalse(stop, "a cancel with no tone running cuts nothing");
        }

        [Test]
        public void EachTellIsVoicedOncePerTell_NeverTwice()
        {
            var v = new TellVoices();
            foreach (var t in new[] { HlEv.WalkerTell, HlEv.BulwarkTell, HlEv.SniperTell })
            {
                Assert.IsTrue(v.Note(Ev(t), out _), t + " first");
                Assert.IsFalse(v.Note(Ev(t), out _), t + " repeat is refused");
            }
        }

        [Test]
        public void ATellCanBeVoicedAgainAfterItsStrike()
        {
            var v = new TellVoices();
            Assert.IsTrue(v.Note(Ev(HlEv.WalkerTell), out _)); v.Note(Ev(HlEv.WalkerCharge), out _);
            Assert.IsTrue(v.Note(Ev(HlEv.WalkerTell), out _));
            Assert.IsTrue(v.Note(Ev(HlEv.BulwarkTell), out _)); v.Note(Ev(HlEv.BulwarkBash), out _);
            Assert.IsTrue(v.Note(Ev(HlEv.BulwarkTell), out _));
            Assert.IsTrue(v.Note(Ev(HlEv.SniperTell), out _)); v.Note(Ev(HlEv.SniperShot), out _);
            Assert.IsTrue(v.Note(Ev(HlEv.SniperTell), out _));
        }

        [Test]
        public void TwoEnemiesTellIndependently()
        {
            var v = new TellVoices();
            Assert.IsTrue(v.Note(Ev(HlEv.WalkerTell, 1), out _)); Assert.IsTrue(v.Note(Ev(HlEv.WalkerTell, 2), out _));
        }

        [Test]
        public void TheNewTellSoundsAreSynthesised()
        {
            foreach (var s in new[] { Sfx.RamWindup, Sfx.BashWind, Sfx.SniperDrop, Sfx.SniperLock, Sfx.SniperLaser })
            {
                var clip = HlSynth.Build(s);
                Assert.IsNotNull(clip, s.ToString()); Assert.Greater(clip.samples, 1000, s.ToString());
            }
        }

        [Test]
        public void TheLaserToneEndsAtTheLock()
        {
            float expect = HlRoster.SniperWind - HlRoster.SniperLockAt;
            Assert.AreEqual(expect, HlSynth.Build(Sfx.SniperLaser).length, 0.02f);
        }

        [Test]
        public void ARamTellStaysQuietForAPartnerButTheBossKeepsItsOwnSound()
        {
            var raid = new Raid(HlTune.Seed, 1, waves: false);
            raid.Enemies.Add(new Enemy { Id = 900, Kind = EnemyKind.Boss, Alive = true });
            Assert.AreEqual(Sfx.None, FeelCues.For(Ev(HlEv.WalkerTell, 900), 0, raid).Sound, "the boss's charge is voiced by BossTell, not twice");
            raid.Enemies.Add(new Enemy { Id = 901, Kind = EnemyKind.Walker, Alive = true });
            Assert.AreEqual(Sfx.RamWindup, FeelCues.For(Ev(HlEv.WalkerTell, 901), 0, raid).Sound);
        }

        [Test]
        public void TheFeelFilterSilencesARepeatedTellButNotTheFirst()
        {
            var v = new TellVoices();
            var e = Ev(HlEv.WalkerTell);
            Assert.AreEqual(Sfx.RamWindup, v.Filter(e, FeelCues.For(e)).Sound);
            Assert.AreEqual(Sfx.None, v.Filter(e, FeelCues.For(e)).Sound, "the second one is silent");
            var b = Ev(HlEv.BulwarkTell);
            Assert.AreEqual(Sfx.BashWind, v.Filter(b, FeelCues.For(b)).Sound);
            Assert.AreEqual(Sfx.None, v.Filter(b, FeelCues.For(b)).Sound);
        }

        [Test]
        public void TheFeelFilterKeepsTheStopOnlyWhenALaserIsRunning()
        {
            var v = new TellVoices();
            var on = Ev(HlEv.SniperTell, 7, 0); var off = Ev(HlEv.SniperTell, 7, 1);
            Assert.AreEqual(Sfx.SniperLaser, v.Filter(on, FeelCues.For(on)).Sound);
            Assert.AreEqual(Sfx.SniperLaser, v.Filter(off, FeelCues.For(off)).Stop);
            Assert.AreEqual(Sfx.None, v.Filter(off, FeelCues.For(off)).Stop, "already cut");
        }

        // ---- review round 1: a tell interrupted by a Blackout (Raid.reboot ends it with no strike event)

        [TestCase(HlEv.WalkerTell)]
        [TestCase(HlEv.BulwarkTell)]
        [TestCase(HlEv.SniperTell)]
        public void ATellInterruptedByAReboot_IsVoicedAgainOnTheNextTell(HlEv kind)
        {
            var v = new TellVoices(); var tell = Ev(kind);
            Assert.AreNotEqual(Sfx.None, v.Filter(tell, FeelCues.For(tell)).Sound);
            var on = Ev(HlEv.EnemyOn); v.Filter(on, FeelCues.For(on));
            Assert.AreNotEqual(Sfx.None, v.Filter(tell, FeelCues.For(tell)).Sound, "the reboot closed the tell");
        }

        [Test]
        public void AKilledEnemysTellIsClosedToo()
        {
            var v = new TellVoices(); var tell = Ev(HlEv.WalkerTell);
            v.Filter(tell, FeelCues.For(tell));
            var dead = Ev(HlEv.EnemyKilled); v.Filter(dead, FeelCues.For(dead));
            Assert.IsFalse(v.Active(HlEv.WalkerTell, 7));
        }

        [Test]
        public void ASniperShutOffWithItsLaserRunning_CutsTheTone()
        {
            var v = new TellVoices(); var tell = Ev(HlEv.SniperTell, 7, 0);
            v.Filter(tell, FeelCues.For(tell));
            var off = Ev(HlEv.EnemyOff);
            Assert.AreEqual(Sfx.SniperLaser, v.Filter(off, FeelCues.For(off)).Stop);
            Assert.AreEqual(Sfx.None, v.Filter(off, FeelCues.For(off)).Stop, "nothing left to cut");
        }

        [Test]
        public void ACancelWithNoLaserRunningPlaysNoDropBlip()
        {
            var v = new TellVoices(); var on = Ev(HlEv.SniperTell, 7, 0); var off = Ev(HlEv.SniperTell, 7, 1);
            v.Filter(on, FeelCues.For(on));
            Assert.AreEqual(Sfx.SniperDrop, v.Filter(off, FeelCues.For(off)).Sound, "the laser goes dark");
            Assert.AreEqual(Sfx.None, v.Filter(off, FeelCues.For(off)).Sound, "no tone was running");
        }

        [Test]
        public void TheBossWalkerTellAddsNoShake()
        {
            var raid = new Raid(HlTune.Seed, 1, waves: false);
            raid.Enemies.Add(new Enemy { Id = 900, Kind = EnemyKind.Boss, Alive = true });
            Assert.AreEqual(0f, FeelCues.For(Ev(HlEv.WalkerTell, 900), 0, raid).Trauma, "the boss shakes on its own BossTell");
        }

        [Test]
        public void HlFeelRoutesTellCuesThroughTheLedger()
        {
            var v = new TellVoices(); var raid = new Raid(HlTune.Seed, 1, waves: false);
            raid.Enemies.Add(new Enemy { Id = 7, Kind = EnemyKind.Walker, Alive = true });
            var tell = Ev(HlEv.WalkerTell);
            Assert.AreEqual(Sfx.RamWindup, HlFeel.CueFor(tell, 0, raid, -1, v).Sound);
            Assert.AreEqual(Sfx.None, HlFeel.CueFor(tell, 0, raid, -1, v).Sound, "the repeat is silent");
            HlFeel.CueFor(Ev(HlEv.EnemyOn), 0, raid, -1, v);
            Assert.AreEqual(Sfx.RamWindup, HlFeel.CueFor(tell, 0, raid, -1, v).Sound, "voiced again after the reboot");
        }

        [Test]
        public void TheAudioCutClearsOnlyTheNamedSound()
        {
            var voices = new[] { Sfx.SniperLaser, Sfx.Kill, Sfx.SniperLaser, Sfx.None };
            Assert.AreEqual(2, Hardlight.Runtime.Feel.HlAudio.Cut(voices, Sfx.SniperLaser));
            CollectionAssert.AreEqual(new[] { Sfx.None, Sfx.Kill, Sfx.None, Sfx.None }, voices);
        }
    }
}
