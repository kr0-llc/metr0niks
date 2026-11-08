using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // Whose screen the feel lands on (kr0 2026-11-07: "in 2p mode I see my teammate's heavy weapon info like 'perfect' or 'good'").
    // A partner's own event keeps its world burst and a world sound; the stamp, flash, punch, shake, hit-stop and hum are mine only.
    // This machine is mech 0 in these tests; the partner is mech 1. One rule per test.
    public class HardlightPartnerFeelTests
    {
        const int Me = 0, Partner = 1;
        static HlEvent Heavy(Grade g, int mech) => new HlEvent { Type = HlEv.Heavy, G = g, A = mech };

        [Test]
        public void APartnersPerfectHasNoHitStopHere()
        {
            Assert.AreEqual(0f, FeelCues.For(Heavy(Grade.Perfect, Partner), Me).HitStop);
        }

        [Test]
        public void APartnersPerfectHasNoFlashHere()
        {
            Assert.AreEqual(0f, FeelCues.For(Heavy(Grade.Perfect, Partner), Me).Flash);
        }

        [Test]
        public void APartnersPerfectHasNoPunchOrShakeHere()
        {
            var c = FeelCues.For(Heavy(Grade.Perfect, Partner), Me);
            Assert.AreEqual(0f, c.Punch); Assert.AreEqual(0f, c.Trauma);
        }

        [Test]
        public void MyPerfectKeepsItsHitStopFlashAndPunch()
        {
            var mine = FeelCues.For(Heavy(Grade.Perfect, Me), Me);
            var plain = FeelCues.For(Heavy(Grade.Perfect, Me));
            Assert.AreEqual(plain.HitStop, mine.HitStop); Assert.AreEqual(plain.Flash, mine.Flash); Assert.AreEqual(plain.Punch, mine.Punch);
            Assert.Greater(mine.HitStop, 0f);
        }

        [Test]
        public void APartnersPerfectStillBurstsAndSoundsInTheStreet()
        {
            var c = FeelCues.For(Heavy(Grade.Perfect, Partner), Me);
            Assert.AreEqual(Burst.Shards, c.Burst); Assert.Greater(c.Count, 0);
            Assert.AreNotEqual(Sfx.None, c.Sound); Assert.IsTrue(c.World, "placed at the partner, fading with distance");
        }

        [Test]
        public void APartnersRingHumIsNotPlayedHere()
        {
            Assert.AreEqual(Sfx.None, FeelCues.For(new HlEvent { Type = HlEv.RingStart, A = Partner }, Me).Sound);
            Assert.AreEqual(Sfx.RingHum, FeelCues.For(new HlEvent { Type = HlEv.RingStart, A = Me }, Me).Sound);
        }

        [Test]
        public void APartnersRefusalIsSilentHere()
        {
            Assert.AreEqual(Sfx.None, FeelCues.For(new HlEvent { Type = HlEv.HeavyDenied, A = Partner }, Me).Sound);
        }

        [Test]
        public void APartnersDashIsHeardInTheStreetWithoutALensKick()
        {
            var c = FeelCues.For(new HlEvent { Type = HlEv.Dash, A = Partner }, Me);
            Assert.AreEqual(Sfx.Dash, c.Sound); Assert.IsTrue(c.World); Assert.AreEqual(0f, c.Punch);
        }

        [Test]
        public void APartnersHitTakesNoDamageEdgeHere()
        {
            Assert.AreEqual(0f, FeelCues.For(new HlEvent { Type = HlEv.MechHit, A = Partner, V = 30 }, Me).Flash);
        }

        [Test]
        public void ATickOnAPartnerDoesNotShakeMyScreen()
        {
            var c = FeelCues.For(new HlEvent { Type = HlEv.TickLatched, A = 7, B = Partner }, Me);
            Assert.AreEqual(0f, c.Trauma); Assert.AreEqual(0f, c.Flash); Assert.IsTrue(c.World);
        }

        [Test]
        public void SoloEventsAreAllMine()
        {
            Assert.IsFalse(FeelCues.Partners(Heavy(Grade.Perfect, Me), Me));
            Assert.IsFalse(FeelCues.Partners(new HlEvent { Type = HlEv.EnemyHit, A = 3, B = Me }, Me));
        }

        [Test]
        public void PartnersCoversTheShooterSideToo()
        {
            Assert.IsTrue(FeelCues.Partners(new HlEvent { Type = HlEv.EnemyHit, A = 3, B = Partner }, Me));
        }

        [Test]
        public void TheGuestSeesTheHostsPerfectAsAPartners()
        {
            Assert.AreEqual(0f, FeelCues.For(Heavy(Grade.Perfect, 0), 1).HitStop);
            Assert.Greater(FeelCues.For(Heavy(Grade.Perfect, 1), 1).HitStop, 0f);
        }

        [Test]
        public void APartnerScopedHudShowsNoStampImpactOrEdge()
        {
            var hud = HlFeelHud.Create(null);
            try
            {
                hud.Partner = true;
                hud.Stamp(Grade.Perfect); hud.Impact(); hud.Hurt(1f);
                Assert.IsFalse(hud.Stamping); Assert.IsFalse(hud.ImpactShowing); Assert.AreEqual(0f, hud.EdgeAlpha);
            }
            finally { Object.DestroyImmediate(hud.gameObject); }
        }

        [Test]
        public void MyHudStampsMyPerfect()
        {
            bool was = FeelSettings.Reduced; FeelSettings.Reduced = false;
            var hud = HlFeelHud.Create(null);
            try
            {
                hud.Stamp(Grade.Perfect); hud.Impact();
                Assert.IsTrue(hud.Stamping); Assert.IsTrue(hud.ImpactShowing);
            }
            finally { Object.DestroyImmediate(hud.gameObject); FeelSettings.Reduced = was; }
        }

        // ---- review round 1: pods, knocks and enemy strikes that carry no mech id

        static Raid Pair() => new Raid(HlTune.Seed, 2, waves: false);

        [Test]
        public void APodAPartnerTookGivesMeNoPunchOrShake()
        {
            var c = FeelCues.For(new HlEvent { Type = HlEv.PodTaken, V = Partner }, Me);
            Assert.AreEqual(0f, c.Punch); Assert.AreEqual(0f, c.Trauma); Assert.IsTrue(c.World);
        }

        [Test]
        public void APodITookStillPunches()
        {
            Assert.Less(FeelCues.For(new HlEvent { Type = HlEv.PodTaken, V = Me }, Me).Punch, 0f);
        }

        [Test]
        public void APodAnEnemyStoleIsAWorldEvent()
        {
            Assert.IsFalse(FeelCues.Partners(new HlEvent { Type = HlEv.PodTaken, V = -5 }, Me));
        }

        [Test]
        public void TheLedgerRemembersWhoKnockedAnEnemy()
        {
            var k = new KnockLedger();
            k.Note(new HlEvent { Type = HlEv.Knock, A = 9, B = Partner });
            Assert.AreEqual(Partner, k.Knocker(9)); Assert.AreEqual(-1, k.Knocker(4));
        }

        [Test]
        public void APartnersKnockIntoAWallHoldsNoFrameHere()
        {
            Assert.AreEqual(0f, FeelCues.For(new HlEvent { Type = HlEv.KnockImpact, A = 9 }, Me, Pair(), Partner).HitStop);
        }

        [Test]
        public void MyKnockIntoAWallHoldsTheFrame()
        {
            Assert.Greater(FeelCues.For(new HlEvent { Type = HlEv.KnockImpact, A = 9 }, Me, Pair(), Me).HitStop, 0f);
        }

        [Test]
        public void SoloKnockImpactsAlwaysHold()
        {
            Assert.Greater(FeelCues.For(new HlEvent { Type = HlEv.KnockImpact, A = 9 }, Me, new Raid(HlTune.Seed, 1, waves: false), -1).HitStop, 0f);
        }

        static HlEvent SniperHitAt(Mech m) => new HlEvent { Type = HlEv.SniperShot, B = 1, X2 = m.X, Y2 = m.Y + 4f, Z2 = m.Z };

        [Test]
        public void ASniperHitIsAimedAtTheNearestMech()
        {
            var r = Pair(); r.Mechs[Partner].X = r.Mechs[Me].X + 60f;
            Assert.AreEqual(Partner, FeelCues.TargetOf(SniperHitAt(r.Mechs[Partner]), r));
        }

        [Test]
        public void ASniperHitOnMyPartnerDoesNotFlashMyScreen()
        {
            var r = Pair(); r.Mechs[Partner].X = r.Mechs[Me].X + 60f;
            var e = SniperHitAt(r.Mechs[Partner]);
            Assert.AreEqual(0f, FeelCues.For(e, Me, r).Flash);
            Assert.IsTrue(FeelCues.Partners(e, Me, r), "the HUD mutes its impact frame and edges too");
        }

        [Test]
        public void ASniperHitOnMeFlashes()
        {
            var r = Pair(); r.Mechs[Partner].X = r.Mechs[Me].X + 60f;
            Assert.Greater(FeelCues.For(SniperHitAt(r.Mechs[Me]), Me, r).Flash, 0f);
        }

        [Test]
        public void ABulwarkBashOnMyPartnerMutesMyImpactFrame()
        {
            var r = Pair(); r.Mechs[Partner].X = r.Mechs[Me].X + 60f; var m = r.Mechs[Partner];
            Assert.IsTrue(FeelCues.Partners(new HlEvent { Type = HlEv.BulwarkBash, B = 1, X = m.X + 3f, Y = m.Y, Z = m.Z }, Me, r));
        }
    }
}
