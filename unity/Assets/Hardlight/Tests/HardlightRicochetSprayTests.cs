using System;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D128 and GDD-D263 (kr0 on the Review Desk: "the ricochet bullets look weird they should spray back"): a stopped shot returns as a spray. One rule per test.
    public class HardlightRicochetSprayTests
    {
        [TearDown] public void Restore() => HlRoster.RicochetSpray = 3;

        static Raid Quiet(int mechs = 1)
        {
            var l = new Loadout[mechs]; for (int i = 0; i < mechs; i++) l[i] = Loadout.Starter();
            return new Raid(HlTune.Seed, mechs, false, HlTune.Seed, HlTune.MechSpeed, l, 3);
        }

        // A ricochet block held up, facing mech 0 standing 20 m in front of it.
        static Enemy Blocking(Raid r, out Mech m)
        {
            m = r.Mechs[0]; Raid.Forward(m.Aim, out float fx, out float fz);
            r.Queue.Clear(); r.ClearEnemies(); r.Orbs.Clear();
            var b = r.SpawnAt(EnemyKind.Boss, false, m.X + fx * 20f, m.Z + fz * 20f);
            b.Dropping = false; b.Y = r.FloorAt(b.X, b.Z, b.R, m.Y + 1.5f); b.Vy = 0;
            b.Phase = 1; b.Cd = 999; b.Aux = 999; b.Swarm = 999; b.BlockCd = 999; b.ThrowCd = 999; b.SmashCd = 999; b.Hp = b.MaxHp = 100000f;
            b.Head = (float)Math.Atan2(m.X - b.X, m.Z - b.Z);
            b.State = EState.Block; b.Guard = true; b.T = 999f; b.Ricochet = true;
            r.Events.Clear();
            return b;
        }

        static float Cut(Mech m, float base_) => (float)Math.Round(base_ * m.Stats.DmgMul * m.Stats.GunUp * (1f - HlRoster.RicochetCut), MidpointRounding.AwayFromZero);

        [Test]
        public void TheSpray_IsThreeBolts_ByDefault() => Assert.AreEqual(3, HlRoster.RicochetSpray);

        [TestCase(22f), TestCase(9f), TestCase(4f), TestCase(2f)]
        public void TheTotalDamage_IsUnchanged_SplitInWholeNumbers(float shot)
        {
            var r = Quiet(); var b = Blocking(r, out var m);
            r.hitEnemy(b, shot, 0, HitKind.Light, Grade.None);
            float total = 0; int R = (int)Cut(m, shot);
            for (int k = 0; k < r.Orbs.Count; k++)
            {
                var o = r.Orbs[k]; total += o.Dmg;
                Assert.AreEqual(Math.Floor(o.Dmg), o.Dmg, "whole numbers"); Assert.Greater(o.Dmg, 0f, "no 0 bolt");
            }
            Assert.AreEqual(R, total);
            Assert.AreEqual(Math.Min(3, R), r.Orbs.Count);
            Assert.AreEqual(r.Orbs.Count, r.Events.FindAll(e => e.Type == HlEv.Ricochet).Count, "one Ricochet a bolt");
            if (r.Orbs.Count == 3) Assert.AreEqual(R / 3 + (R % 3 > 0 ? 1 : 0), r.Orbs[0].Dmg, "the first R mod 3 get one more");
        }

        static double Off(Orb o, double a0) { double d = (Math.Atan2(o.Vx, o.Vz) - a0) * 180.0 / Math.PI; return Math.IEEERemainder(d, 360.0); }

        // GDD-D263 (kr0 2026-12-07, "it's like two streams now"): every bolt inside the cone round the shooter, one per slot, same speed, life and start.
        [Test]
        public void TheBolts_FillOneCone_OneEvenSlotEach_SameSpeedLifeAndStart()
        {
            var r = Quiet(); var b = Blocking(r, out var m);
            r.hitEnemy(b, 22f, 0, HitKind.Light, Grade.None);
            Assert.AreEqual(3, r.Orbs.Count);
            var o0 = r.Orbs[0]; double a0 = Math.Atan2(m.X - o0.X, m.Z - o0.Z);
            float slot = HlRoster.RicochetConeDeg / 3f;
            for (int k = 0; k < 3; k++)
            {
                var o = r.Orbs[k]; double d = Off(o, a0), centre = -HlRoster.RicochetConeDeg / 2 + slot * (k + 0.5);
                Assert.AreEqual(centre, d, slot * HlRoster.RicochetJitter / 2 + 0.05, $"bolt {k} in its slot");
                Assert.AreEqual(HlRoster.RicochetSpeed, Math.Sqrt(o.Vx * o.Vx + o.Vy * o.Vy + o.Vz * o.Vz), 0.01);
                Assert.AreEqual(o0.X, o.X); Assert.AreEqual(o0.Y, o.Y); Assert.AreEqual(o0.Z, o.Z); Assert.AreEqual(HlRoster.RicochetLife, o.Life);
            }
        }

        // The two-streams bug: a light shot of 2 cut damage made bolts at -12.5 and 0 only. Now its 2 bolts sit either side of the shooter line.
        [Test]
        public void ALightShot_OfTwoDamage_SpraysTwoBolts_EitherSideOfTheShooter()
        {
            var r = Quiet(); var b = Blocking(r, out var m);
            float shot = 3f; while (Cut(m, shot) < 2f) shot += 1f; while (Cut(m, shot) > 2f) shot -= 0.5f;
            r.hitEnemy(b, shot, 0, HitKind.Light, Grade.None);
            Assert.AreEqual(2, r.Orbs.Count);
            double a0 = Math.Atan2(m.X - r.Orbs[0].X, m.Z - r.Orbs[0].Z);
            Assert.Less(Off(r.Orbs[0], a0), 0); Assert.Greater(Off(r.Orbs[1], a0), 0);
        }

        // Volleys differ: a stream of stopped shots fills the cone rather than drawing the same three lines.
        [Test]
        public void SuccessiveVolleys_ShiftInsideTheCone()
        {
            var r = Quiet(); var b = Blocking(r, out var m);
            var seen = new System.Collections.Generic.HashSet<int>();
            for (int v = 0; v < 6; v++)
            {
                r.Orbs.Clear(); r.hitEnemy(b, 22f, 0, HitKind.Light, Grade.None);
                double a0 = Math.Atan2(m.X - r.Orbs[0].X, m.Z - r.Orbs[0].Z);
                foreach (var o in r.Orbs) { double d = Off(o, a0); Assert.LessOrEqual(Math.Abs(d), HlRoster.RicochetConeDeg / 2 + 0.05); seen.Add((int)Math.Round(d * 2)); }
            }
            Assert.Greater(seen.Count, 9, "the bolts land on many angles, not three");
        }

        // ---- GDD-D263: reflected bolts hurt the State's mobs.

        static Enemy DroneInLine(Raid r, Enemy b, Mech m, float along = 8f)
        {
            float dx = m.X - b.X, dz = m.Z - b.Z, l = (float)Math.Sqrt(dx * dx + dz * dz);
            var d = r.SpawnAt(EnemyKind.Drone, false, b.X + dx / l * along, b.Z + dz / l * along);
            d.Dropping = false; d.Cd = 999; d.Vx = d.Vz = 0;
            return d;
        }

        static void Fly(Raid r, int ticks) { for (int i = 0; i < ticks; i++) r.Step(new PilotInput[r.Mechs.Count]); }

        [Test]
        public void ABolt_HitsADroneInItsLine_AndStopsThere()
        {
            HlRoster.RicochetSpray = 1;
            var r = Quiet(); var b = Blocking(r, out var m);
            var d = DroneInLine(r, b, m); d.Y = b.CentreY; d.Hp = d.MaxHp = 1000f;
            float mechHp = m.Armor;
            r.hitEnemy(b, 22f, 0, HitKind.Light, Grade.None);
            Assert.AreEqual(1, r.Orbs.Count);
            Fly(r, 30);
            Assert.Less(d.Hp, 1000f, "the drone took the bolt");
            Assert.AreEqual(0, r.Orbs.FindAll(o => o.Red).Count, "the bolt stopped on the drone");
            Assert.AreEqual(mechHp, m.Armor, "and never reached the mech");
        }

        [Test]
        public void ABolt_NeverHitsTheBossThatFiredIt()
        {
            HlRoster.RicochetSpray = 1;
            var r = Quiet(); var b = Blocking(r, out _);
            float hp = b.Hp; r.hitEnemy(b, 22f, 0, HitKind.Light, Grade.None);
            Fly(r, 5);
            Assert.AreEqual(hp, b.Hp);
        }

        [Test]
        public void ABoltKill_IsTheShooters_ButACalledUnitPaysNothing()
        {
            HlRoster.RicochetSpray = 1;
            var r = Quiet(); var b = Blocking(r, out var m);
            var d = DroneInLine(r, b, m); d.Y = b.CentreY; d.Hp = 1f; d.Called = true;
            int kills = m.Kills;
            r.hitEnemy(b, 22f, 0, HitKind.Light, Grade.None); Fly(r, 30);
            Assert.IsFalse(d.Alive); Assert.AreEqual(kills, m.Kills, "called: no kill stat");
            var r2 = Quiet(); var b2 = Blocking(r2, out var m2);
            var d2 = DroneInLine(r2, b2, m2); d2.Y = b2.CentreY; d2.Hp = 1f;
            r2.hitEnemy(b2, 22f, 0, HitKind.Light, Grade.None); Fly(r2, 30);
            Assert.IsFalse(d2.Alive); Assert.AreEqual(m2.Kills, 1, "a normal drone is the shooter's kill");
        }

        [Test]
        public void ABlocksBolts_KillAtMostTwoMobs()
        {
            HlRoster.RicochetSpray = 1;
            var r = Quiet(); var b = Blocking(r, out var m);
            var ds = new Enemy[3];
            for (int i = 0; i < 3; i++) { ds[i] = DroneInLine(r, b, m, 6f + 3f * i); ds[i].Y = b.CentreY; ds[i].Hp = 1f; }
            for (int i = 0; i < 3; i++) { r.hitEnemy(b, 22f, 0, HitKind.Light, Grade.None); Fly(r, 30); }
            int dead = 0; foreach (var d in ds) if (!d.Alive) dead++;
            Assert.AreEqual(HlRoster.RicochetMobCap, dead);
            Assert.AreEqual(2, HlRoster.RicochetMobCap);
        }

        [Test]
        public void AnEliteBolt_StillHitsOnlyMechs() => Assert.AreEqual(0, new Orb { Red = true }.Shooter, "only a ricochet carries a shooter");

        [Test]
        public void AtMost24RedBolts_PerBoss_TheRestIsAbsorbed()
        {
            var r = Quiet(); var b = Blocking(r, out _);
            for (int k = 0; k < 12; k++) r.hitEnemy(b, 22f, 0, HitKind.Light, Grade.None);
            int red = 0; foreach (var o in r.Orbs) if (o.Red && o.From == b.Id) red++;
            Assert.AreEqual(HlRoster.RicochetMax, red); Assert.AreEqual(24, HlRoster.RicochetMax);
            int ev = r.Events.FindAll(e => e.Type == HlEv.Ricochet).Count;
            r.hitEnemy(b, 22f, 0, HitKind.Light, Grade.None);
            Assert.AreEqual(red, r.Orbs.Count, "at the cap the shot is absorbed");
            Assert.AreEqual(ev, r.Events.FindAll(e => e.Type == HlEv.Ricochet).Count);
        }

        [Test]
        public void SprayOne_IsTodaysSingleBolt()
        {
            HlRoster.RicochetSpray = 1;
            var r = Quiet(); var b = Blocking(r, out var m);
            r.hitEnemy(b, 22f, 0, HitKind.Light, Grade.None);
            Assert.AreEqual(1, r.Orbs.Count); Assert.AreEqual(Cut(m, 22f), r.Orbs[0].Dmg);
            var o = r.Orbs[0]; Assert.AreEqual(Math.Atan2(m.X - o.X, m.Z - o.Z), Math.Atan2(o.Vx, o.Vz), 0.02);
        }

        [Test]
        public void TwoCoopMachines_SprayTheSame()
        {
            ulong H()
            {
                var r = Quiet(2); var b = Blocking(r, out _);
                r.hitEnemy(b, 22f, 0, HitKind.Light, Grade.None); r.hitEnemy(b, 13f, 1, HitKind.Light, Grade.None);
                for (int i = 0; i < 60; i++) r.Step(new PilotInput[2]);
                return r.StateHash();
            }
            Assert.AreEqual(H(), H());
        }
    }
}
