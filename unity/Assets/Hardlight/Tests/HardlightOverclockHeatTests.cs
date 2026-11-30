using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using static Hardlight.Tests.RaidFixtures;

namespace Hardlight.Tests
{
    // GDD-D189: an Overclock builds no heat and overheats its taker at the end. One rule per test.
    public class HardlightOverclockHeatTests
    {
        static readonly RulesProfile P = RulesProfile.Default;

        static List<HlEvent> Run(Raid r, int ticks, byte b = 0)
        {
            var got = new List<HlEvent>();
            for (int t = 0; t < ticks; t++) { r.Step(new[] { Idle(r.Mechs[0], b) }); got.AddRange(r.Events); r.Events.Clear(); }
            return got;
        }

        static int Ticks(float s) => (int)(s * FixedClock.Hz) + 2;

        [Test]
        public void TheGunBuildsNoHeat_WhileItRuns()
        {
            var r = Quiet(); r.Dev.God = true; r.Mechs[0].Overclock = 15f;
            Run(r, 120, PilotInput.Fire);
            Assert.AreEqual(0f, r.Mechs[0].Heat);
        }

        [Test]
        public void ADashBuildsNoHeat_WhileItRuns()
        {
            var r = Quiet(); r.Mechs[0].Overclock = 15f;
            Run(r, 2, PilotInput.Dash);
            Assert.AreEqual(0f, r.Mechs[0].Heat);
        }

        [Test]
        public void TakingOneEndsALockoutAtOnce()
        {
            var r = Quiet(); var m = r.Mechs[0]; m.Over = 2f; m.Heat = 100f;
            r.Pods.Add(new Pod { Id = 77, Type = PodType.Overclock, X = m.X + 1, Y = m.Y, Z = m.Z, Landed = true });
            var ev = Run(r, 1);
            Assert.That(m.Over, Is.EqualTo(0f));
            Assert.IsTrue(ev.Exists(e => e.Type == HlEv.Cooled && e.A == 0));
        }

        [Test]
        public void TheEnd_OverheatsTheTaker_WithAForcedEvent()
        {
            var r = Quiet(); var m = r.Mechs[0]; r.Dev.God = true; m.Overclock = 1f;
            var ev = Run(r, Ticks(1f));
            var oh = ev.Find(e => e.Type == HlEv.Overheat && e.A == 0);
            Assert.AreEqual(1, oh.B, "B 1: the forced overheat");
            Assert.That(m.Over, Is.GreaterThan(P.HeatLockout - 0.2f));
            Assert.AreEqual(1, ev.FindAll(e => e.Type == HlEv.Overheat).Count);
        }

        [Test]
        public void ARefreshMovesTheEnd_AndTheOverheatComesOnce()
        {
            var r = Quiet(); var m = r.Mechs[0]; r.Dev.God = true; m.Overclock = 1f;
            var ev = Run(r, 30);
            m.Overclock = 2f;   // a second pod: restarts the clock
            ev.AddRange(Run(r, Ticks(2.2f)));
            Assert.AreEqual(1, ev.FindAll(e => e.Type == HlEv.Overheat).Count);
        }

        [Test]
        public void ADeathEndsItWithNoOverheat()
        {
            var r = Quiet(); var m = r.Mechs[0]; m.Overclock = 0.5f; m.Dead = true;
            var ev = Run(r, Ticks(1f));
            Assert.IsFalse(ev.Exists(e => e.Type == HlEv.Overheat));
        }

        [Test]
        public void StillWaterShortensTheEndLockout_TheCutOverdriveLeavesIt()
        {
            Assert.AreEqual(2.5f, Vows.Apply(P, 1 << 1).HeatLockout * Vows.Apply(P, 1 << 1).OverclockEndLockMul, 1e-4f);
            var od = Vows.Apply(P, 1 << 7);   // GDD-D224: Overdrive is cut
            Assert.AreEqual(P.HeatLockout * P.OverclockEndLockMul, od.HeatLockout * od.OverclockEndLockMul, 1e-4f);
        }

        [Test]
        public void TheSameRunHashesTheSame()
        {
            ulong Play() { var r = Quiet(); r.Mechs[0].Overclock = 2f; for (int t = 0; t < 400; t++) { r.Step(new[] { Idle(r.Mechs[0], PilotInput.Fire) }); r.Events.Clear(); } return r.StateHash(); }
            Assert.AreEqual(Play(), Play());
        }
    }
}
