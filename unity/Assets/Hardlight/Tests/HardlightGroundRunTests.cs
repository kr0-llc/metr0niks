using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using static Hardlight.Tests.RaidFixtures;

namespace Hardlight.Tests
{
    // GDD-D280 (kr0 2026-12-07): hold Shift after a ground dash to run. The run is fast at low heat and slows as heat climbs,
    // adds HlTune.RunHeat a second with no drain, and ends on release, an overheat or the air. One rule per test.
    public class HardlightGroundRunTests
    {
        static List<HlEvent> Run(Raid r, int ticks, byte b, float mx = 0, float mz = 0)
        {
            var got = new List<HlEvent>();
            for (int t = 0; t < ticks; t++) { r.Step(new[] { Idle(r.Mechs[0], b, mx, mz) }); got.AddRange(r.Events); r.Events.Clear(); }
            return got;
        }

        static int Ticks(float s) => (int)(s * FixedClock.Hz) + 1;

        // A quiet raid with the mech in the open, dashed and held into a run along +x (the burst is over).
        static Raid Running(out Mech m, float heat = 0f)
        {
            var r = Quiet(); r.Dev.God = true; m = r.Mechs[0]; m.Heat = heat;
            Run(r, Ticks(HlTune.DashTime + 0.1f), PilotInput.Dash, 1f, 0f);
            return r;
        }

        [Test]
        public void HoldingShiftAfterADash_Runs()
        {
            var r = Running(out var m);
            Assert.IsTrue(m.Running, "the hold began with a dash");
            Assert.IsTrue(m.RunOn, "on the ground, moving, out of the burst");
        }

        [Test]
        public void ATap_DoesNotRun()
        {
            var r = Quiet(); var m = r.Mechs[0];
            Run(r, 1, PilotInput.Dash, 1f, 0f);
            Run(r, Ticks(HlTune.DashTime + 0.1f), 0, 1f, 0f);
            Assert.IsFalse(m.Running); Assert.IsFalse(m.RunOn);
        }

        [Test]
        public void RunSpeed_IsTopAtNoHeat_AndFloorAtFull()
        {
            var r = Quiet(); var m = r.Mechs[0];
            m.Heat = 0f; Assert.AreEqual(HlTune.RunTop, r.RunSpeed(m), 1e-4f);
            m.Heat = 100f; Assert.AreEqual(HlTune.RunFloor, r.RunSpeed(m), 1e-4f);
            m.Heat = 50f; Assert.AreEqual(HlTune.RunFloor + (HlTune.RunTop - HlTune.RunFloor) * 0.35355f, r.RunSpeed(m), 1e-3f, "front-loaded: (1 - 0.5)^1.5");
            m.Heat = 30f; Assert.That(r.RunSpeed(m), Is.LessThan(HlTune.RunTop - 1.5f), "the first 30 heat costs about 2 m/s");
            Assert.That(HlTune.RunFloor, Is.GreaterThan(HlTune.MechSpeed), "the slowest run still beats a walk");
        }

        [Test]
        public void TheRun_TargetsItsSpeed_NotTheWalk()
        {
            var r = Running(out var m);
            Run(r, 6, PilotInput.Dash, 1f, 0f);
            Assert.That(m.Speed, Is.GreaterThan(HlTune.MechSpeed + 1f), "faster than a walk");
            Assert.That(m.Speed, Is.LessThanOrEqualTo(r.RunSpeed(m) + 0.05f), "no faster than the run speed for its heat");
        }

        [Test]
        public void TheRun_AddsHeat_AndStopsTheDrain()
        {
            var r = Running(out var m);
            float h0 = m.Heat;
            Run(r, Ticks(1f), PilotInput.Dash, 1f, 0f);
            Assert.AreEqual(h0 + HlTune.RunHeat, m.Heat, 0.6f, "about RunHeat a second, with no drain");
        }

        [Test]
        public void LettingGo_EndsTheRun_AndHeatDrainsAgain()
        {
            var r = Running(out var m);
            Run(r, Ticks(0.5f), PilotInput.Dash, 1f, 0f);
            float h = m.Heat;
            Run(r, Ticks(0.5f), 0, 1f, 0f);
            Assert.IsFalse(m.Running);
            Assert.That(m.Heat, Is.LessThan(h));
        }

        [Test]
        public void StandingStill_PausesTheRun_WithoutHeat()
        {
            var r = Running(out var m);
            Run(r, Ticks(0.3f), PilotInput.Dash, 1f, 0f);
            Run(r, 2, PilotInput.Dash, 0f, 0f);
            float h = m.Heat;
            Run(r, Ticks(0.5f), PilotInput.Dash, 0f, 0f);
            Assert.IsTrue(m.Running, "still holding"); Assert.IsFalse(m.RunOn, "not moving");
            Assert.That(m.Heat, Is.LessThan(h), "the drain runs while it stands");
        }

        [Test]
        public void ALongRun_Overheats_AndTheLockoutEndsIt()
        {
            var r = Running(out var m, heat: 70f);
            var ev = Run(r, Ticks(4f), PilotInput.Dash, 1f, 0f);   // 70 + 10 (the dash) - the burst's drain, then 8 a second
            Assert.IsTrue(ev.Exists(e => e.Type == HlEv.Overheat && e.A == 0));
            Assert.IsFalse(m.Running, "an overheat ends the run");
            Assert.That(m.Speed, Is.LessThanOrEqualTo(HlTune.MechSpeed + 0.01f), "back to a walk while locked");
        }

        [Test]
        public void AnOverclock_RunsWithNoHeat()
        {
            var r = Running(out var m);
            m.Overclock = 10f; float h = m.Heat;
            Run(r, Ticks(1f), PilotInput.Dash, 1f, 0f);
            Assert.IsTrue(m.RunOn); Assert.AreEqual(h, m.Heat, 1e-4f);
        }

        [Test]
        public void InTheAir_TheRunPauses()
        {
            var r = Running(out var m);
            Run(r, 1, PilotInput.Dash | PilotInput.Jet, 1f, 0f);
            Run(r, 3, PilotInput.Dash, 1f, 0f);
            Assert.IsFalse(m.Grounded); Assert.IsFalse(m.RunOn); Assert.IsTrue(m.Running, "it runs on again on landing while held");
        }

        [Test]
        public void AChangedRunTune_ChangesTheHash()
        {
            var a = new Raid(HlTune.Seed, 1, waves: false);
            var b = new Raid(HlTune.Seed, 1, waves: false, move: HlMoveTune.Default.With(t => t.RunHeat = 12f));
            Assert.AreNotEqual(a.StateHash(), b.StateHash());
        }
    

        [Test]
        public void ARelinkReboot_EndsTheRun()
        {
            var r = Running(out var m);
            m.RelinkT = 1f;
            Run(r, 2, PilotInput.Dash, 1f, 0f);
            Assert.IsFalse(m.Running); Assert.IsFalse(m.RunOn);
        }

        [Test]
        public void SiegeTreads_NeverRun()
        {
            var r = Quiet(); var m = r.Mechs[0]; m.Stats.NoDash = true;
            Run(r, Ticks(1f), PilotInput.Dash, 1f, 0f);
            Assert.IsFalse(m.Running); Assert.That(m.Speed, Is.LessThanOrEqualTo(HlTune.MechSpeed + 0.01f));
        }

        [Test]
        public void AShove_EndsTheRun()
        {
            var r = Running(out var m);
            m.ShoveT = 0.2f; m.ShoveX = 0f; m.ShoveZ = 4f;
            Run(r, 1, PilotInput.Dash, 1f, 0f);
            Assert.IsFalse(m.Running);
        }
    }
}
