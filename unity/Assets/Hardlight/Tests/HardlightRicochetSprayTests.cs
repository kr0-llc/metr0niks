using System;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D128 (Proposed, kr0 on the Review Desk: "the ricochet bullets look weird they should spray back"): a stopped shot returns as a spray. One rule per test.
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

        [Test]
        public void TheBolts_FlyAtFixedOffsetsOfMinus12_5_0_Plus12_5Degrees_SameSpeedLifeAndStart()
        {
            var r = Quiet(); var b = Blocking(r, out var m);
            r.hitEnemy(b, 22f, 0, HitKind.Light, Grade.None);
            Assert.AreEqual(3, r.Orbs.Count);
            var mid = r.Orbs[1]; double a0 = Math.Atan2(mid.Vx, mid.Vz);
            double[] want = { -12.5, 0, 12.5 };
            for (int k = 0; k < 3; k++)
            {
                var o = r.Orbs[k];
                double d = (Math.Atan2(o.Vx, o.Vz) - a0) * 180.0 / Math.PI; d = Math.IEEERemainder(d, 360.0);
                Assert.AreEqual(Math.Abs(want[k]), Math.Abs(d), 0.05, $"bolt {k}");
                Assert.AreEqual(HlRoster.RicochetSpeed, Math.Sqrt(o.Vx * o.Vx + o.Vy * o.Vy + o.Vz * o.Vz), 0.01);
                Assert.AreEqual(mid.X, o.X); Assert.AreEqual(mid.Y, o.Y); Assert.AreEqual(mid.Z, o.Z); Assert.AreEqual(HlRoster.RicochetLife, o.Life);
            }
            Assert.AreNotEqual(Math.Sign(Math.Atan2(r.Orbs[0].Vx, r.Orbs[0].Vz) - a0), Math.Sign(Math.Atan2(r.Orbs[2].Vx, r.Orbs[2].Vz) - a0), "either side of the middle");
            double toShooter = Math.Atan2(m.X - mid.X, m.Z - mid.Z);
            Assert.AreEqual(toShooter, a0, 0.02, "the middle bolt flies at the shooter");
        }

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
