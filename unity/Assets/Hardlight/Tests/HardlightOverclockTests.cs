using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D107, the Overclock rework: for OverclockTime the pilot who takes the pod attacks x1.5 faster (light gun fire rate and the heavy's
    // ATB fill; the ATB is in HardlightLoopTests), deals x1.25 damage and builds heat x1.5 faster. One rule per test.
    public class HardlightOverclockTests
    {
        static readonly RulesProfile P = RulesProfile.Default;

        static Raid Quiet() => new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, null, 1, null);

        static PilotInput Idle(Mech m, byte b = 0)
        {
            Raid.Forward(m.Aim, out float fx, out float fz);
            return PilotInput.Make(0, 0, m.X + fx * 40, m.Y + HlTune.EyeHeight, m.Z + fz * 40, b);
        }

        static List<HlEvent> Run(Raid r, int ticks, byte b = 0)
        {
            var got = new List<HlEvent>();
            for (int t = 0; t < ticks; t++) { r.Step(new[] { Idle(r.Mechs[0], b) }); got.AddRange(r.Events); r.Events.Clear(); }
            return got;
        }

        static Pod LandOverclock(Raid r)
        {
            var m = r.Mechs[0];
            var p = new Pod { Id = 77, Type = PodType.Overclock, X = m.X + 1, Y = m.Y, Z = m.Z, Landed = true };
            r.Pods.Add(p); return p;
        }

        static int Shots(Raid r, bool overclock)
        {
            if (overclock) r.Mechs[0].Overclock = P.OverclockTime;
            int n = 0; foreach (var e in Run(r, 60, PilotInput.Fire)) if (e.Type == HlEv.Shot && e.A == 0) n++;   // one second: the overclocked gun is not overheated yet
            return n;
        }

        [Test]
        public void Overclock_TheRulesAreItsNamedNumbers()
        {
            Assert.AreEqual(1.5f, P.OverclockMul); Assert.AreEqual(1.25f, P.OverclockDmg); Assert.AreEqual(1.5f, P.OverclockHeat); Assert.AreEqual(15f, P.OverclockTime);
            Assert.AreEqual(2f, P.EnemyOverclockMul);
        }

        [Test]
        public void Overclock_FiresTheLightGunOneAndAHalfTimesAsFast()
        {
            int plain = Shots(Quiet(), false), fast = Shots(Quiet(), true);
            Assert.AreEqual(plain * P.OverclockMul, fast, 1.01f, $"plain {plain}, overclocked {fast}");
        }

        [Test]
        public void Overclock_HitsForOneAndAQuarterDamage()
        {
            float Hit(bool oc)
            {
                var r = Quiet(); var m = r.Mechs[0]; if (oc) m.Overclock = P.OverclockTime;
                var e = new Enemy { Id = 9, Kind = EnemyKind.Drone, X = m.X + 30, Y = m.Y + HlTune.DroneHover, Z = m.Z, Hp = 1000, MaxHp = 1000, R = 1.6f, H = 2 };
                r.Enemies.Add(e);
                return r.hitEnemy(e, 40f, 0, HitKind.Light, Grade.None);
            }
            Assert.AreEqual(Hit(false) * P.OverclockDmg, Hit(true), 1f);
        }

        [Test]
        public void Overclock_BuildsHeatOneAndAHalfTimesAsFast()
        {
            float Heat(bool oc) { var r = Quiet(); if (oc) r.Mechs[0].Overclock = P.OverclockTime; Run(r, 1, PilotInput.Fire); return r.Mechs[0].Heat; }
            float plain = Heat(false);
            Assert.That(plain, Is.GreaterThan(0f));
            Assert.AreEqual(plain * P.OverclockHeat, Heat(true), 1e-3f);
        }

        [Test]
        public void Overclock_Lasts15SecondsThenEnds()
        {
            var r = Quiet(); var m = r.Mechs[0]; LandOverclock(r);
            var ev = Run(r, 1);
            Assert.That(m.Overclock, Is.GreaterThan(P.OverclockTime - 0.05f));
            ev = Run(r, (int)(P.OverclockTime * FixedClock.Hz) + 1);
            Assert.AreEqual(0f, m.Overclock);
            Assert.AreEqual(1, ev.FindAll(e => e.Type == HlEv.OverclockEnd && e.A == 0).Count, "OverclockEnd once");
        }

        [Test]
        public void Overclock_TakingThePodNamesItsKind()
        {
            var r = Quiet(); LandOverclock(r);
            var ev = Run(r, 1);
            Assert.IsTrue(ev.Exists(e => e.Type == HlEv.PodTaken && e.B == (int)PodType.Overclock && (int)e.V == 0), "PodTaken: B the kind, V the mech");
            Assert.IsTrue(ev.Exists(e => e.Type == HlEv.Overclock && e.A == 0));
        }

        [Test]
        public void Overclock_ShowsInTheActiveEffects()
        {
            var r = Quiet(); var m = r.Mechs[0]; var list = new List<ActiveEffect>();
            Assert.AreEqual(0, r.Effects(m, list));
            LandOverclock(r); Run(r, 60);
            Assert.AreEqual(1, r.Effects(m, list));
            Assert.AreEqual(MechEffect.Overclock, list[0].Kind);
            Assert.AreEqual(P.OverclockTime - 1f, list[0].Left, 0.05f);
            Assert.AreEqual(P.OverclockTime, list[0].Total);
        }

        [Test]
        public void Overclock_ReplaysToTheSameHash()
        {
            ulong Play()
            {
                var r = Quiet(); LandOverclock(r);
                for (int t = 0; t < 600; t++) { r.Step(new[] { Idle(r.Mechs[0], (byte)(t % 90 < 60 ? PilotInput.Fire : PilotInput.Heavy)) }); r.Events.Clear(); }
                return r.StateHash();
            }
            Assert.AreEqual(Play(), Play());
        }

        // ---- review round 1 (GDD-D107)

        static float HeatOneShot(bool oc) { var r = Quiet(); if (oc) r.Mechs[0].Overclock = P.OverclockTime; Run(r, 1, PilotInput.Fire); return r.Mechs[0].Heat; }

        [Test]
        public void Overclock_ASecondPodRefreshesTo15Seconds_NeverStacks()
        {
            var r = Quiet(); var m = r.Mechs[0]; r.Dev.God = true; LandOverclock(r);
            var ev = Run(r, 5 * 60);
            Assert.AreEqual(P.OverclockTime - 5f, m.Overclock, 0.05f);
            var p2 = LandOverclock(r); p2.Id = 78;
            ev.AddRange(Run(r, 1));
            Assert.AreEqual(P.OverclockTime, m.Overclock, 0.05f, "refreshed to 15 s, not 25");
            m.Heat = 0; m.Cool = 0;
            ev.AddRange(Run(r, 1, PilotInput.Fire));
            Assert.AreEqual(HeatOneShot(false) * P.OverclockHeat, m.Heat, 1e-3f, "the same multiplier, not squared");
            ev.AddRange(Run(r, (int)(P.OverclockTime * FixedClock.Hz) + 1));
            Assert.AreEqual(1, ev.FindAll(e => e.Type == HlEv.OverclockEnd).Count, "OverclockEnd once");
        }

        [Test]
        public void Overclock_TheSupplyCallInSharesTheEffect()
        {
            var r = Quiet(); var m = r.Mechs[0];
            int n = r.supplyNode(m.X + 20, m.Y, m.Z); Assert.That(n, Is.GreaterThanOrEqualTo(0));
            r.supplyDrop(n);
            var o = r.Pods[r.Pods.Count - 1];
            o.Type = PodType.Overclock; o.X = m.X + 1; o.Y = m.Y; o.Z = m.Z; o.Landed = true; o.T = 0;   // the call-in's roll forced to Overclock, under the mech
            var ev = Run(r, 1);
            Assert.AreEqual(P.OverclockTime, m.Overclock, 0.05f);
            Assert.IsTrue(ev.Exists(e => e.Type == HlEv.Overclock && e.A == 0));
        }

        static float EnemyCdDrop(EnemyKind kind, bool overclocked)
        {
            var r = Quiet(); var m = r.Mechs[0];
            r.ClearEnemies(); r.Queue.Clear(); r.Dev.God = true;
            var e = new Enemy { Id = 900, Kind = kind, X = m.X + 25, Y = kind == EnemyKind.Drone ? m.Y + HlTune.DroneHover : m.Y, Z = m.Z, Hp = 500, MaxHp = 500,
                R = 1.6f, H = 3, Cd = 50, JumpIn = 50, Overclocked = overclocked };
            r.Enemies.Add(e);
            Run(r, 1);
            return 50f - e.Cd;
        }

        [TestCase(EnemyKind.Drone)] [TestCase(EnemyKind.Sniper)]
        public void Overclock_AnEnemyThatTookOneStillFiresTwiceAsOften(EnemyKind kind)
        {
            float plain = EnemyCdDrop(kind, false), oc = EnemyCdDrop(kind, true);
            Assert.That(plain, Is.GreaterThan(0f), "its fire clock runs");
            Assert.AreEqual(plain * P.EnemyOverclockMul, oc, 1e-4f);
        }

        [Test]
        public void Overclock_AWalkerThatTookOneGainsNothing()
        {
            Assert.AreEqual(EnemyCdDrop(EnemyKind.Walker, false), EnemyCdDrop(EnemyKind.Walker, true), 1e-5f);
        }

        // Only the wave's not-yet-dropped pod times go at the wave-4 clear; a pod already falling or on the floor stays until the prompt.
        [Test]
        public void TheWave4Clear_DropsTheUnscheduledPods_LandedPodsStay()
        {
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1);
            r.Dev.God = true; r.Dev.Freeze = true;
            r.DevJumpWave(4); r.Queue.Clear(); r.ClearEnemies(); r.Events.Clear();
            Assert.That(r.PodsDue, Is.GreaterThan(0), "wave 4 has pods due");
            var m = r.Mechs[0];
            r.Pods.Add(new Pod { Id = 99, Type = PodType.Repair, X = m.X + 40, Y = m.Y, Z = m.Z, Landed = true });
            var ev = Run(r, 10 * 60);
            Assert.AreEqual(ExtractPhase.Approach, r.Phase);
            Assert.AreEqual(0, r.PodsDue);
            Assert.IsFalse(ev.Exists(e => e.Type == HlEv.PodMarker), "no wave-4 pod drops in the approach");
            Assert.IsTrue(r.Pods.Exists(o => o.Id == 99), "a landed pod stays");
        }

        static float HitWith(HitKind kind, Grade grade, bool oc)
        {
            var r = Quiet(); var m = r.Mechs[0]; if (oc) m.Overclock = P.OverclockTime;
            var e = new Enemy { Id = 9, Kind = EnemyKind.Drone, X = m.X + 30, Y = m.Y + HlTune.DroneHover, Z = m.Z, Hp = 1000, MaxHp = 1000, R = 1.6f, H = 2 };
            r.Enemies.Add(e);
            return r.hitEnemy(e, 40f, 0, kind, grade);
        }

        [Test]
        public void Overclock_APerfectHeavyHitsForOneAndAQuarter_BeforeTheGrade()
        {
            Assert.AreEqual(HitWith(HitKind.Heavy, Grade.Perfect, false) * P.OverclockDmg, HitWith(HitKind.Heavy, Grade.Perfect, true), 1f);
        }

        [Test]
        public void Overclock_LeavesCollapseDamageAlone()
        {
            Assert.AreEqual(HitWith(HitKind.Collapse, Grade.None, false), HitWith(HitKind.Collapse, Grade.None, true));
        }

        static float Cooldown(string gun, bool oc)
        {
            var l = Loadout.Starter(); l.Fitted[(int)Parts.Get(gun).Slot] = gun;
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { l }, 1, null);
            if (oc) r.Mechs[0].Overclock = P.OverclockTime;
            Run(r, 1, PilotInput.Fire);
            return r.Mechs[0].Cool + FixedClock.Dt;   // the gun's interval after its first shot
        }

        [TestCase("shotgun")] [TestCase("rail")]
        public void Overclock_FiresTheShotgunAndRailOneAndAHalfTimesAsFast(string gun)
        {
            float plain = Cooldown(gun, false);
            Assert.That(plain, Is.GreaterThan(0.3f), "it fired");
            Assert.AreEqual(plain / P.OverclockMul, Cooldown(gun, true), 1e-4f);
        }

        [Test]
        public void Overclock_ARevivedMechEndsItsLeftoverOverclock()
        {
            var r = new Raid(HlTune.Seed, 2, true, HlTune.Seed, null, null, 1);
            r.Dev.God = true; r.Dev.Freeze = true;
            r.DevJumpWave(1); r.Queue.Clear(); r.ClearEnemies(); r.Events.Clear();
            var d = r.Mechs[1]; d.Overclock = 9; d.Dead = true; d.Armor = 0; d.Ring = -1; r.Mechs[0].Scrap = 100;
            r.Step(new[] { Idle(r.Mechs[0]), Idle(d) });
            Assert.IsFalse(d.Dead);
            Assert.IsTrue(r.Events.Exists(e => e.Type == HlEv.OverclockEnd && e.A == 1));
        }
    }
}
