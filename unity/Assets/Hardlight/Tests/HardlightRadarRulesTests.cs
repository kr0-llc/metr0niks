using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D253 (minimap radar "Krew Ears"): the radar's rules, engine-free (sim tier). Hand-made grid, no view types.
    public class HardlightRadarRulesTests
    {
        // a building in the middle of an 80 x 80 street: x 28..31, z 20..39, 20 m tall
        static VoxelGrid Street()
        {
            var g = new VoxelGrid(80, 30, 80, 1f);
            for (int x = 28; x < 32; x++) for (int y = 0; y < 20; y++) for (int z = 20; z < 40; z++) g.Set(x, y, z, 1);
            return g;
        }
        static Mech MechAt(float x, float z, int idx = 0) => new Mech { Idx = idx, X = x, Y = 1f, Z = z };
        static Enemy Drone(float x, float z, int id = 1) => new Enemy { Id = id, Kind = EnemyKind.Drone, X = x, Y = 2f, Z = z, R = 1f, H = 2f };
        static readonly Mech North = MechAt(30f, 8f);          // the building stands between it and (30, 50)
        static readonly Mech East = MechAt(60f, 50f, 1);       // in the open with (30, 50)

        [Test] public void AnEnemyInTheOpen_IsSeen() =>
            Assert.AreEqual(RadarMark.Seen, RadarRules.Judge(Street(), new List<Mech> { North }, Drone(45f, 12f), new NoiseLog(), 0f));

        [Test] public void AQuietEnemyBehindABuilding_IsNotPainted() =>
            Assert.AreEqual(RadarMark.None, RadarRules.Judge(Street(), new List<Mech> { North }, Drone(30f, 50f), new NoiseLog(), 0f));

        [Test] public void BehindAWallFromOneMech_ButSeenByThePartner_IsSeen() =>
            Assert.AreEqual(RadarMark.Seen, RadarRules.Judge(Street(), new List<Mech> { North, East }, Drone(30f, 50f), new NoiseLog(), 0f));

        [Test]
        public void ADeadMech_SeesNothing()
        {
            var dead = MechAt(45f, 5f); dead.Dead = true;
            Assert.AreEqual(RadarMark.None, RadarRules.Judge(Street(), new List<Mech> { dead }, Drone(45f, 12f), new NoiseLog(), 0f));
        }

        [Test]
        public void AHiddenEnemyThatFired_IsHeardAtTheShotSpot_NotWhereItStandsNow()
        {
            var noise = new NoiseLog(); var e = Drone(30f, 50f, 7);
            noise.Note(new HlEvent { Type = HlEv.EnemyShot, A = 7, X = 26f, Y = 2f, Z = 55f }, null, 10f);
            e.X = 34f; e.Z = 60f;   // it moved on after the shot
            Assert.AreEqual(RadarMark.Heard, RadarRules.Judge(Street(), new List<Mech> { North }, e, noise, 12.9f));
            Assert.IsTrue(noise.Heard(7, 12.9f, out float x, out float z));
            Assert.AreEqual(26f, x); Assert.AreEqual(55f, z);
        }

        [Test]
        public void NoiseOlderThanThreeSeconds_IsForgotten()
        {
            var noise = new NoiseLog();
            noise.Note(new HlEvent { Type = HlEv.EnemyShot, A = 7, X = 26f, Z = 55f }, null, 10f);
            Assert.AreEqual(RadarMark.None, RadarRules.Judge(Street(), new List<Mech> { North }, Drone(30f, 50f, 7), noise, 13.1f));
        }

        [Test]
        public void ANoiseKinds_AreHeard_AWalkerStompShockwaveOnly()
        {
            var n = new NoiseLog();
            Assert.IsFalse(n.Note(new HlEvent { Type = HlEv.EnemySpawn, A = 1 }, null, 0f), "a spawn behind cover is not a noise (kr0 2026-12-02)");
            Assert.IsTrue(n.Note(new HlEvent { Type = HlEv.WalkerStompTell, A = 2 }, null, 0f));
            Assert.IsTrue(n.Note(new HlEvent { Type = HlEv.WardenStomp, A = 3 }, null, 0f));
            Assert.IsTrue(n.Note(new HlEvent { Type = HlEv.Shockwave, A = 4, B = 2 }, null, 0f), "a police walker's stomp");
            Assert.IsFalse(n.Note(new HlEvent { Type = HlEv.Shockwave, A = 5, B = 0 }, null, 0f), "a boss's smash wave is not a mob's noise");
            Assert.IsFalse(n.Note(new HlEvent { Type = HlEv.EnemyHit, A = 6 }, null, 0f));
        }

        [Test]
        public void ATracedEnemy_IsTraced_AndPastRangeItPinsToTheRim()
        {
            var e = Drone(30f, 50f); e.Ping = 4f;
            Assert.AreEqual(RadarMark.Traced, RadarRules.Judge(Street(), new List<Mech> { North }, e, new NoiseLog(), 0f));
            Assert.IsTrue(RadarRules.Paints(RadarMark.Traced, 200f), "Trace paints at any range");
            Assert.IsFalse(RadarRules.Paints(RadarMark.Seen, 61f), "seen past 60 m is off the scope");
            Assert.IsFalse(RadarRules.Paints(RadarMark.Heard, 61f));
            Assert.IsTrue(RadarRules.ToScope(0f, 200f, 0f, 100f, out float u, out float v), "pinned");
            Assert.AreEqual(0f, u, 1e-3f); Assert.AreEqual(100f, v, 1e-3f);
        }

        [Test]
        public void AnEliteBehindAWall_IsSeen()
        {
            var e = Drone(30f, 50f); e.Kind = EnemyKind.Walker; e.Elite = true; e.H = 6f;
            Assert.AreEqual(RadarMark.Seen, RadarRules.Judge(Street(), new List<Mech> { North }, e, new NoiseLog(), 0f));
        }

        [Test]
        public void APart_IsNeverPainted()
        {
            var e = Drone(45f, 12f); e.Kind = EnemyKind.Part;
            Assert.AreEqual(RadarMark.None, RadarRules.Judge(Street(), new List<Mech> { North }, e, new NoiseLog(), 0f));
        }

        // the pulse's radius is Range x phase: the frame step that crosses d metres
        static (float, float) Crossing(float d) { float t = d / RadarRules.Range * RadarRules.Period; return (t - 0.01f, t + 0.01f); }

        [Test]
        public void AHeardRing_IsPaintedWhenThePulseCrossesTheSpotHeard_NotWhereTheEnemyIsNow()   // review must-fix 2
        {
            var (a10, b10) = Crossing(10f); var (a50, b50) = Crossing(50f);
            Assert.IsFalse(RadarRules.PaintsNow(RadarMark.Heard, a10, b10, 10f, 50f), "the pulse at 10 m, where it stands now: no ring (no leak)");
            Assert.IsTrue(RadarRules.PaintsNow(RadarMark.Heard, a50, b50, 10f, 50f), "the pulse at 50 m, where it was heard");
            Assert.AreEqual(50f, RadarRules.SweepDist(RadarMark.Heard, 10f, 50f));
        }

        [Test]
        public void ASeenOrTracedBlip_IsPaintedWhereItStands()
        {
            var (a10, b10) = Crossing(10f); var (a50, b50) = Crossing(50f);
            Assert.IsTrue(RadarRules.PaintsNow(RadarMark.Seen, a10, b10, 10f, 50f));
            Assert.IsFalse(RadarRules.PaintsNow(RadarMark.Seen, a50, b50, 10f, 50f));
            Assert.IsTrue(RadarRules.PaintsNow(RadarMark.Traced, a10, b10, 10f, float.MaxValue));
            Assert.IsFalse(RadarRules.PaintsNow(RadarMark.None, a10, b10, 10f, 10f));
        }

        [Test]
        public void ASiteAlert_IsHeardForThatGarrisonsLivingGuards_AtTheSiteCentre()
        {
            var a = Drone(10f, 10f, 1); a.Site = 4; var b = Drone(12f, 10f, 2); b.Site = 4; b.Alive = false;
            var c = Drone(14f, 10f, 3); c.Site = 5; var d = Drone(16f, 10f, 4);
            var n = new NoiseLog();
            Assert.IsTrue(n.NoteIn(new HlEvent { Type = HlEv.SiteAlert, A = 4, X = 40f, Z = 44f }, new List<Enemy> { a, b, c, d }, 1f));
            Assert.IsTrue(n.Heard(1, 2f, out float x, out float z)); Assert.AreEqual(40f, x); Assert.AreEqual(44f, z);
            Assert.IsFalse(n.Heard(2, 2f, out _, out _), "a dead guard");
            Assert.IsFalse(n.Heard(3, 2f, out _, out _), "another site's guard");
            Assert.IsFalse(n.Heard(4, 2f, out _, out _), "no site");
        }

        [Test]
        public void ALanding_IsHeardWhereTheEnemyStoodThen_AndTheSpotDoesNotFollowIt()
        {
            var e = Drone(20f, 30f, 9); var n = new NoiseLog();
            Assert.IsTrue(n.NoteIn(new HlEvent { Type = HlEv.EnemyLanded, A = 9 }, new List<Enemy> { e }, 1f));
            e.X = 35f; e.Z = 12f;
            Assert.IsTrue(n.Heard(9, 2f, out float x, out float z));
            Assert.AreEqual(20f, x); Assert.AreEqual(30f, z);
        }

        [Test]
        public void ThePulse_PaintsEachDistanceOncePerPass()
        {
            foreach (float d in new[] { 0f, 5f, 30f, 59.9f, 60f, 140f })
            {
                int n = 0; float t = 0.01f;   // one full pass with its wrap inside
                for (int i = 0; i < 240; i++) { float t1 = t + RadarRules.Period / 240f; if (RadarRules.Swept(t, t1, d)) n++; t = t1; }
                Assert.AreEqual(1, n, "distance " + d);
            }
        }

        [Test]
        public void ABlip_FadesFromOneToZero_OverOnePeriod()
        {
            Assert.AreEqual(1f, RadarRules.Fade(0f), 1e-4f);
            Assert.AreEqual(0.5f, RadarRules.Fade(1.2f), 1e-4f);
            Assert.AreEqual(0f, RadarRules.Fade(2.4f), 1e-4f);
            Assert.AreEqual(0f, RadarRules.Fade(3f), 1e-4f);
        }

        [Test]
        public void ReducedEffects_PaintsEverythingOnceAPeriod_AtItsEdge()
        {
            int n = 0; float t = 0.1f;
            for (int i = 0; i < 480; i++) { float t1 = t + RadarRules.Period / 240f; if (RadarRules.Swept(t, t1, 30f, true)) n++; t = t1; }
            Assert.AreEqual(2, n, "two edges in two periods");
            Assert.IsTrue(RadarRules.Swept(2.39f, 2.41f, 5f, true)); Assert.IsFalse(RadarRules.Swept(1.0f, 1.1f, 5f, true));
        }

        [Test]
        public void APatrolLanding_GivesATwoSecondChevron_TowardIt()
        {
            Assert.IsTrue(RadarRules.Chevron(new HlEvent { Type = HlEv.CrackdownDrop, X = 12f, Z = -40f }, out float x, out float z));
            Assert.AreEqual(12f, x); Assert.AreEqual(-40f, z);
            Assert.IsFalse(RadarRules.Chevron(new HlEvent { Type = HlEv.EnemySpawn }, out _, out _));
            Assert.IsTrue(RadarRules.ChevronUp(1.99f)); Assert.IsFalse(RadarRules.ChevronUp(2f));
        }

        [Test] public void ALevelUp_Ripples() { Assert.IsTrue(RadarRules.Ripple(new HlEvent { Type = HlEv.CrackdownTier, A = 3 })); Assert.IsFalse(RadarRules.Ripple(new HlEvent { Type = HlEv.CrackdownDrop })); }

        [Test] public void TheRimTurnsRed_AtAlertLevelFive_NotFour() { Assert.IsTrue(RadarRules.RimRed(5)); Assert.IsFalse(RadarRules.RimRed(4)); }

        [Test]
        public void TheScope_IsHiddenInTheMap_WithTheSettingOff_AndBeforeShoot()
        {
            int all = TrainingReveal.All;
            Assert.IsTrue(RadarRules.Shown(all, true, true, true, false));
            Assert.IsFalse(RadarRules.Shown(all, true, false, true, false), "the Netsight map");
            Assert.IsFalse(RadarRules.Shown(all, false, true, true, false), "the Settings row off");
            Assert.IsFalse(RadarRules.Shown(TrainingReveal.Heat, true, true, true, false), "First Light before SHOOT");
            Assert.IsTrue(RadarRules.Shown(TrainingReveal.Heat | TrainingReveal.Scrap, true, true, true, false), "from SHOOT");
            Assert.IsFalse(RadarRules.Shown(all, true, true, false, false), "not playing");
            Assert.IsFalse(RadarRules.Shown(all, true, true, true, true), "a pause or end card");
        }

        [Test]
        public void CameraUp_TurnsWithTheCameraYaw()
        {
            RadarRules.ToScope(0f, 30f, 0f, 60f, out float u, out float v);   // camera looks +z: +z is up
            Assert.AreEqual(0f, u, 1e-3f); Assert.AreEqual(30f, v, 1e-3f);
            RadarRules.ToScope(30f, 0f, (float)Math.PI / 2f, 60f, out u, out v);   // camera looks +x: +x is up
            Assert.AreEqual(0f, u, 1e-3f); Assert.AreEqual(30f, v, 1e-3f);
            RadarRules.ToScope(0f, 30f, (float)Math.PI / 2f, 60f, out u, out v);   // camera looks +x: +z is to the left
            Assert.AreEqual(-30f, u, 1e-3f); Assert.AreEqual(0f, v, 1e-3f);
        }
    }
}
