using System;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // kr0 2026-12-01 (feedback 543ed50c): a drone orb no longer flies on forever. It leaves at the drone's shot speed, loses speed and damage
    // with the distance it has flown ((flown / range)^2 toward DroneShotEndSpeed / DroneShotEndDmg) and is gone at DroneShotRange
    // (Raid.updateOrbs, Raid.OrbFalloff). Red bolts (ricochet, Elite minigun) keep their own flight. One rule per test; engine-free (sim tier).
    public class HardlightDroneFalloffTests
    {
        static Raid Quiet() { var r = new Raid(HlTune.Seed, 1, waves: false); r.Enemies.Clear(); r.Queue.Clear(); r.Events.Clear(); return r; }

        static PilotInput Idle(Mech m)
        { Raid.Forward(m.Aim, out float fx, out float fz); return PilotInput.Make(0, 0, m.X + fx * 40, m.Y + HlTune.EyeHeight, m.Z + fz * 40, 0); }

        // An orb high over the mech, flying straight up (clear of every wall and the mech's hit box).
        static Orb Upward(Raid r, bool red = false)
        {
            var m = r.Mechs[0];
            return new Orb { X = m.X, Y = r.District.Grid.H + 20f, Z = m.Z, Vy = HlTune.DroneShotSpeed, Life = HlTune.DroneShotLife, Dmg = HlTune.DroneShotDmg, Red = red };
        }

        static float Speed(Orb o) => (float)Math.Sqrt(o.Vx * o.Vx + o.Vy * o.Vy + o.Vz * o.Vz);

        [Test]
        public void ADroneOrb_SlowsAsItFlies()
        {
            var r = Quiet(); r.Orbs.Add(Upward(r)); var m = r.Mechs[0];
            float last = Speed(r.Orbs[0]);
            Assert.AreEqual(HlTune.DroneShotSpeed, last, 1e-4f, "it leaves at today's speed");
            for (int t = 0; t < 4 * FixedClock.Hz; t++)
            {
                r.Step(new[] { Idle(m) });
                float s = Speed(r.Orbs[0]);
                Assert.That(s, Is.LessThan(last), "slower every tick");
                last = s;
            }
            Assert.AreEqual(HlTune.DroneShotSpeed * Raid.OrbSpeedMul(r.Orbs[0].Flown), last, 0.01f, "on the speed curve");
            Assert.That(last, Is.LessThan(HlTune.DroneShotSpeed * 0.9f));
        }

        [Test]
        public void ADroneOrb_DoesLessDamageFarThanNear()
        {
            float near = Hit(0f), far = Hit(70f);
            Assert.AreEqual(HlTune.DroneShotDmg, near, 1e-3f, "full damage at the muzzle");
            Assert.AreEqual(HlTune.DroneShotDmg * Raid.OrbDmgMul(70f), far, 1e-3f);
            Assert.That(far, Is.LessThan(near * 0.6f));
            Assert.That(Raid.OrbDmgMul(HlTune.DroneRange), Is.GreaterThan(0.8f), "near full damage at the drone's own range");
            Assert.AreEqual(HlTune.DroneShotEndDmg, Raid.OrbDmgMul(HlTune.DroneShotRange), 1e-5f);
        }

        // The armor an orb that has already flown `flown` metres takes off a still mech when it lands on its chest.
        static float Hit(float flown)
        {
            var r = Quiet(); var m = r.Mechs[0];
            r.Orbs.Add(new Orb { X = m.X, Y = m.Y + 5, Z = m.Z, Life = 1, Dmg = HlTune.DroneShotDmg, Flown = flown });
            float before = m.Armor;
            r.Step(new[] { Idle(m) });
            return before - m.Armor;
        }

        [Test]
        public void ADroneOrb_IsGonePastItsRange()
        {
            var r = Quiet(); r.Orbs.Add(Upward(r)); var m = r.Mechs[0];
            float y0 = r.Orbs[0].Y, top = y0; int ticks = 0;
            while (r.Orbs.Count > 0 && ticks < 30 * FixedClock.Hz) { top = r.Orbs[0].Y; r.Step(new[] { Idle(m) }); ticks++; }
            Assert.AreEqual(0, r.Orbs.Count, "the orb ends");
            Assert.That(ticks * FixedClock.Dt, Is.LessThan(HlTune.DroneShotLife), "the range ends it, not the safety life");
            Assert.AreEqual(HlTune.DroneShotRange, top - y0, 1f, "after about DroneShotRange metres");
        }

        [Test]
        public void ARedBolt_KeepsItsSpeed()
        {
            var r = Quiet(); r.Orbs.Add(Upward(r, red: true)); var m = r.Mechs[0];
            for (int t = 0; t < 2 * FixedClock.Hz; t++) r.Step(new[] { Idle(m) });
            Assert.AreEqual(HlTune.DroneShotSpeed, Speed(r.Orbs[0]), 1e-4f);
        }
    }
}
