using System.Collections.Generic;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // The stun juice (GDD-D159): HlEv.Stagger (A the enemy, B the pilot, V the stun just set: 1.5 pile Perfect, 2.5 Tandem, 1.0 other
    // heavies and the Juggernaut, 0 the Warden's leg break) maps to a spark pop, and for a big stun a held beat and a little punch that never
    // out-shout the Perfect or the Tandem; the halo lives exactly as long as the stun. One rule per test.
    public class HardlightStunFeelTests
    {
        const int Me = 0, Partner = 1;
        static HlEvent Stagger(int enemy, int pilot, float v) => new HlEvent { Type = HlEv.Stagger, A = enemy, B = pilot, V = v };

        [Test]
        public void APilePerfectStun_IsBig()
        {
            Assert.IsTrue(StunCues.Big(HlTune.PileStun, false));
        }

        [Test]
        public void AOneSecondStunFromAnotherHeavy_IsSmall()
        {
            Assert.IsFalse(StunCues.Big(HlTune.StaggerTime, false));
        }

        [Test]
        public void ATandemStun_IsBig()
        {
            Assert.IsTrue(StunCues.Big(HlTune.StaggerTime + 1.5f, false));
        }

        [Test]
        public void APilePilotsOneSecondStun_TheJuggernaut_IsBig()
        {
            Assert.IsTrue(StunCues.Big(HlTune.StaggerTime, true));
        }

        [Test]
        public void TheWardensLegBreakStagger_IsNeverBigFromHere()
        {
            Assert.IsFalse(StunCues.Big(0f, true));
        }

        [Test]
        public void ABigStun_HoldsAndPunches()
        {
            var c = FeelCues.For(Stagger(7, Me, HlTune.PileStun), Me);
            Assert.AreEqual(StunCues.Hold, c.HitStop, 1e-6f);
            Assert.Less(c.Punch, 0f);
        }

        [Test]
        public void ASmallStun_HasNoLensBeat()
        {
            var c = FeelCues.For(Stagger(7, Me, HlTune.StaggerTime), Me);
            Assert.AreEqual(0f, c.HitStop);
            Assert.AreEqual(0f, c.Punch);
        }

        [Test]
        public void EveryStun_PopsSparks()
        {
            Assert.AreEqual(Burst.Sparks, FeelCues.For(Stagger(7, Me, HlTune.StaggerTime), Me).Burst);
        }

        [Test]
        public void AStunCue_HasNoTableSound_TheCrackleIsStunFxs()
        {
            Assert.AreEqual(Sfx.None, FeelCues.For(Stagger(7, Me, HlTune.PileStun), Me).Sound);
        }

        [Test]
        public void TheStunHold_NeverPassesTheFiveFrameCap()
        {
            Assert.LessOrEqual(StunCues.Hold, TandemCues.HitStop + 1e-6f);
        }

        [Test]
        public void PerfectPlusStunPunch_StaysShallowerThanTheTandem()
        {
            float perfect = FeelCues.For(new HlEvent { Type = HlEv.Heavy, A = Me, G = Grade.Perfect }).Punch;
            Assert.Greater(perfect + StunCues.Punch, TandemCues.Punch);
        }

        [Test]
        public void APartnersStun_GivesMyLensNoBeat()
        {
            var c = FeelCues.For(Stagger(7, Partner, HlTune.PileStun), Me);
            Assert.AreEqual(0f, c.HitStop);
            Assert.AreEqual(0f, c.Punch);
        }

        [Test]
        public void APartnersStun_StillPopsSparks()
        {
            Assert.Greater(FeelCues.For(Stagger(7, Partner, HlTune.PileStun), Me).Count, 0);
        }

        [Test]
        public void AWhiffedPerfect_ReadsAsAMiss_AndNeverHolds()
        {
            var c = FeelCues.For(new HlEvent { Type = HlEv.Heavy, A = Me, G = Grade.Miss });
            Assert.AreEqual(Sfx.Miss, c.Sound);
            Assert.AreEqual(0f, c.HitStop);
        }

        [Test]
        public void APileThroughThreeCops_HoldsOnTheFirstStunOnly()
        {
            var tick = new List<HlEvent> { Stagger(3, Me, 1.5f), Stagger(4, Me, 1.5f), Stagger(5, Me, 1.5f) };
            var second = StunCues.Gate(StunCues.For(tick[1], true), tick, tick[1]);
            Assert.AreEqual(0f, second.HitStop);
            Assert.AreEqual(0f, second.Punch);
        }

        [Test]
        public void TheFirstStunInATick_KeepsItsBeat()
        {
            var tick = new List<HlEvent> { Stagger(3, Me, 1.5f), Stagger(4, Me, 1.5f) };
            Assert.Greater(StunCues.Gate(StunCues.For(tick[0], true), tick, tick[0]).HitStop, 0f);
        }

        [Test]
        public void AStunUnderATandem_LeavesTheBeatToTheTandem()
        {
            var tick = new List<HlEvent> { new HlEvent { Type = HlEv.Tandem, A = 3, B = Me }, Stagger(3, Me, 2.5f) };
            var c = StunCues.Gate(StunCues.For(tick[1], true), tick, tick[1]);
            Assert.AreEqual(0f, c.HitStop);
            Assert.AreEqual(0f, c.Punch);
        }

        [Test]
        public void TheGate_NeverTouchesTheSparks()
        {
            var tick = new List<HlEvent> { Stagger(3, Me, 1.5f), Stagger(4, Me, 1.5f) };
            Assert.AreEqual(StunCues.BurstBig, StunCues.Gate(StunCues.For(tick[1], true), tick, tick[1]).Count);
        }

        [TestCase(true, 0.5f, true)]
        [TestCase(false, 0.5f, false)]
        [TestCase(true, 0f, false)]
        public void TheHalo_ShowsOnlyWhileAliveAndStunned(bool alive, float stag, bool shown)
        {
            Assert.AreEqual(shown, StunCues.Visible(alive, stag));
        }

        [TestCase(true)] [TestCase(false)]
        public void TheHalo_IsFullSizeWellInsideAThirdOfASecond(bool big)
        {
            Assert.GreaterOrEqual(StunCues.Size(0.15f, 1.3f, big, false), 1f);
        }

        [Test]
        public void TheHalo_IsGoneTheMomentTheStunEnds()
        {
            Assert.AreEqual(0f, StunCues.Size(0.9f, 0f, true, false));
        }

        [Test]
        public void TheHalo_ShrinksAwayOverTheLastFifthOfASecond()
        {
            Assert.Less(StunCues.Size(1.4f, 0.1f, true, false), StunCues.Size(1.0f, 0.5f, true, false));
        }

        [Test]
        public void ReducedEffects_DropsThePop()
        {
            Assert.LessOrEqual(StunCues.Size(0.02f, 1.4f, true, true), 1f);
        }

        [Test]
        public void ReducedEffects_FewerSlowerDimmerBolts()
        {
            Assert.Less(StunCues.Sparks(true, true), StunCues.Sparks(true, false));
            Assert.Less(StunCues.Spin(true, true), StunCues.Spin(true, false));
            Assert.Less(StunCues.Glow(true, true), StunCues.Glow(true, false));
        }

        [Test]
        public void ABigStun_HasMoreBoltsThanASmallOne()
        {
            Assert.Greater(StunCues.Sparks(true, false), StunCues.Sparks(false, false));
        }

        [Test]
        public void ABigStun_CracklesLouderThanASmallOne()
        {
            Assert.Greater(StunCues.Volume(true), StunCues.Volume(false));
        }

        [TestCase(0.4f)] [TestCase(30f)]
        public void TheHaloRadius_StaysReadableAndCapped(float bodyR)
        {
            float r = StunCues.Radius(bodyR, true);
            Assert.GreaterOrEqual(r, 1.1f);
            Assert.LessOrEqual(r, 4.5f * 1.3f + 1e-4f);
        }

        [Test]
        public void TheHalo_IsTheStatesHazardYellow_NeverCrewPinkOrCyan()
        {
            var c = StunFx.Hazard;
            Assert.Greater(c.r, 0.9f); Assert.Greater(c.g, 0.7f); Assert.Less(c.b, 0.4f);
        }

        [Test]
        public void TheCrackleClip_IsBuiltAndShort()
        {
            var clip = HlSynth.StunCrackle();
            Assert.IsNotNull(clip);
            Assert.AreEqual(HlSynth.StunLen, clip.length, 0.02f);
        }

        [Test]
        public void TheCueTable_StillFitsTheRateGate()
        {
            Assert.Less(System.Enum.GetValues(typeof(Sfx)).Length, 128);
        }
    }
}
