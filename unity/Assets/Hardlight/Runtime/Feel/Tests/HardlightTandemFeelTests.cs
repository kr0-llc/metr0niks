using System.Collections.Generic;
using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // Tandem juice (workstream G, GDD-D98, GDD Feel "Grade stamps"): the chained hit plays TANDEM in place of PERFECT, on both screens, with
    // its own sound, the full five-frame hold and a deeper punch; a plain Perfect never does. The sim's tick is Heavy (Perfect, by the
    // chaining mech), EnemyHit (Perfect) and then Tandem. Mech 0 anchored, mech 1 chains, enemy 7. One rule per test.
    public class HardlightTandemFeelTests
    {
        const int Enemy = 7, Anchor = 0, Chainer = 1;

        static HlEvent Heavy(int mech, Grade g = Grade.Perfect) => new HlEvent { Type = HlEv.Heavy, A = mech, G = g };
        static HlEvent Hit(int mech, Grade g = Grade.Perfect) => new HlEvent { Type = HlEv.EnemyHit, A = Enemy, B = mech, G = g, V = 60 };
        static HlEvent Tandem() => new HlEvent { Type = HlEv.Tandem, A = Enemy, B = Chainer, G = Grade.Perfect, V = 90, X2 = Anchor };

        static List<HlEvent> ChainedTick() => new List<HlEvent> { Heavy(Chainer), Hit(Chainer), Tandem() };
        static List<HlEvent> PlainTick() => new List<HlEvent> { Heavy(Chainer), Hit(Chainer) };

        static List<Cue> Cues(List<HlEvent> tick, int local)
        {
            var c = new List<Cue>();
            foreach (var e in tick) c.Add(TandemCues.CueFor(e, tick, local));
            return c;
        }

        static int Count(List<Cue> cues, System.Func<Cue, bool> f) { int n = 0; foreach (var c in cues) if (f(c)) n++; return n; }

        [TestCase(Anchor)] [TestCase(Chainer)]
        public void AChainedTick_PlaysTheTandemSoundOnce_OnBothScreens(int local)
        {
            Assert.AreEqual(1, Count(Cues(ChainedTick(), local), c => c.Sound == Sfx.Tandem));
        }

        [Test]
        public void AChainedTick_PlaysNoPerfectSound()
        {
            Assert.AreEqual(0, Count(Cues(ChainedTick(), Chainer), c => c.Sound == Sfx.Perfect));
        }

        [TestCase(Anchor)] [TestCase(Chainer)]
        public void AChainedTick_HoldsTheFrameOnce(int local)
        {
            Assert.AreEqual(1, Count(Cues(ChainedTick(), local), c => c.HitStop > 0f));
        }

        [Test]
        public void AChainedTick_StampsOnce_AndThePerfectStampIsSkipped()
        {
            var tick = ChainedTick();
            int tandems = 0; foreach (var e in tick) if (e.Type == HlEv.Tandem) tandems++;
            Assert.AreEqual(1, tandems, "TandemFx.Play runs once per Tandem event");
            Assert.IsTrue(TandemCues.Chained(tick, tick[0]), "HlFeel and HlRunner skip the PERFECT stamp and grade line for this Heavy");
        }

        [Test]
        public void ThePerfectCueIsSuppressedForTheChainedHit()
        {
            var tick = ChainedTick();
            Assert.IsTrue(TandemCues.Chained(tick, tick[1]), "its EnemyHit too");
            var c = TandemCues.CueFor(tick[0], tick, Chainer);
            Assert.AreEqual(Sfx.None, c.Sound); Assert.AreEqual(0f, c.HitStop); Assert.AreEqual(0f, c.Punch); Assert.AreEqual(0f, c.Flash);
        }

        [Test]
        public void TheChainedHeavyKeepsItsWorldBurst()
        {
            var tick = ChainedTick();
            Assert.AreEqual(FeelCues.For(tick[0]).Burst, TandemCues.CueFor(tick[0], tick, Chainer).Burst);
        }

        [Test]
        public void APlainPerfect_NeverPlaysTheTandem()
        {
            var cues = Cues(PlainTick(), Chainer);
            Assert.AreEqual(0, Count(cues, c => c.Sound == Sfx.Tandem));
            Assert.AreEqual(1, Count(cues, c => c.Sound == Sfx.Perfect), "it keeps its own PERFECT");
        }

        [Test]
        public void APlainPerfect_IsNeverChained()
        {
            var tick = PlainTick();
            Assert.IsFalse(TandemCues.Chained(tick, tick[0]));
        }

        [Test]
        public void TheAnchorsOwnPerfectInTheSameTick_IsNotChained()
        {
            var tick = new List<HlEvent> { Heavy(Anchor), Hit(Anchor), Heavy(Chainer), Hit(Chainer), Tandem() };
            Assert.IsFalse(TandemCues.Chained(tick, tick[0])); Assert.IsFalse(TandemCues.Chained(tick, tick[1]));
        }

        [Test]
        public void AGoodNeverChains()
        {
            var tick = new List<HlEvent> { Heavy(Chainer, Grade.Good), Tandem() };
            Assert.IsFalse(TandemCues.Chained(tick, tick[0]));
        }

        [Test]
        public void TheTandemHolds_TheFiveFrameCap()
        {
            Assert.AreEqual(5f / 60f, FeelCues.For(Tandem()).HitStop, 1e-6f);
        }

        [Test]
        public void TheTandemHoldsLongerThanAPerfect()
        {
            Assert.Greater(FeelCues.For(Tandem()).HitStop, FeelCues.For(Heavy(0)).HitStop);
        }

        [Test]
        public void TheTandemPunchesDeeperThanAPerfect_WithinTheCameraClamp()
        {
            float t = FeelCues.For(Tandem()).Punch;
            Assert.Less(t, FeelCues.For(Heavy(0)).Punch); Assert.GreaterOrEqual(t, -9f);
        }

        [Test]
        public void TheTandemHasItsOwnSound()
        {
            Assert.AreEqual(Sfx.Tandem, FeelCues.For(Tandem()).Sound);
            Assert.AreNotEqual(FeelCues.For(Heavy(0)).Sound, FeelCues.For(Tandem()).Sound);
        }

        [Test]
        public void TheAnswerIsAFifthAboveThePerfectNote()
        {
            Assert.AreEqual(1.5f, TandemCues.NoteB / TandemCues.NoteA, 1e-6f);
        }

        [Test]
        public void TheTandemLandsOnBothScreens()
        {
            Assert.IsFalse(FeelCues.Partners(Tandem(), Anchor)); Assert.IsFalse(FeelCues.Partners(Tandem(), Chainer));
        }

        [Test]
        public void TheStampIsBiggerThanPerfect()
        {
            Assert.Greater(TandemCues.StampFont, TandemCues.PerfectFont);
        }

        [Test]
        public void TheStampHalvesAreTheTwoPilotsColours()
        {
            Assert.AreEqual(PartnerCard.Host, TandemCues.Left(Tandem()), "TAN: the anchoring pilot (host orange)");
            Assert.AreEqual(PartnerCard.Guest, TandemCues.Right(Tandem()), "DEM: the chaining pilot (guest cyan)");
        }

        [Test]
        public void TheStampNeverFlickers()
        {
            float lastS = float.MaxValue, lastA = 2f;
            for (float t = 0f; t < 1f; t += 1f / 120f)
            {
                float s = TandemCues.StampScale(t, false), a = TandemCues.StampAlpha(t);
                if (s < 0) break;
                Assert.LessOrEqual(s, lastS + 1e-5f, "one slam, then it holds"); Assert.LessOrEqual(a, lastA + 1e-5f, "it only fades out");
                lastS = s; lastA = a;
            }
        }

        [Test]
        public void ReducedEffects_DropTheHoldAndTheSlam()
        {
            bool was = FeelSettings.Reduced;
            try
            {
                FeelSettings.Reduced = true;
                Assert.AreEqual(0f, FeelSettings.HitStop(TandemCues.HitStop));
                Assert.AreEqual(TandemCues.StampSize, TandemCues.StampScale(0f, true));
            }
            finally { FeelSettings.Reduced = was; }
        }

        [Test]
        public void TheTetherLastsAThirdOfASecond()
        {
            Assert.AreEqual(0.3f, TandemCues.TetherLife, 1e-6f);
            Assert.LessOrEqual(TandemCues.MaxTethers, 2);
        }

        [Test]
        public void ARevive_IsAWorldMomentWithItsOwnSound()
        {
            var c = FeelCues.For(new HlEvent { Type = HlEv.Revived, A = 1, B = 0, V = 40 });
            Assert.AreEqual(Sfx.ReviveUp, c.Sound); Assert.IsTrue(c.World); Assert.AreNotEqual(Burst.None, c.Burst);
        }

        [Test]
        public void AShortWallet_IsAQuietNote_NoShakeNoHold()
        {
            var c = FeelCues.For(new HlEvent { Type = HlEv.ReviveShort, A = 1, B = 0, X = 31, V = 44 });
            Assert.AreEqual(Sfx.ReviveShort, c.Sound); Assert.Less(c.Volume, 0.5f); Assert.AreEqual(0f, c.Trauma); Assert.AreEqual(0f, c.HitStop);
        }
    }
}
