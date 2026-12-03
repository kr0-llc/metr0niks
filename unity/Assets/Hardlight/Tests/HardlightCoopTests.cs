using System.Diagnostics;
using Hardlight.Sim;
using NUnit.Framework;
using Metr0niks.Core;
using static Hardlight.Tests.RaidFixtures;

namespace Hardlight.Tests
{
    // Step 1 of the multiplayer plan: the sim already takes N pilots; these pin what two mechs do with extract,
    // pods, scrap, Bandwidth and Netsight, and measure what a fast-forward costs. Co-op prompt rules are kr0-pending
    // (plan section 8c).
    public class HardlightCoopTests
    {
        static Raid Two(bool waves = false) => new Raid(HlTune.Seed, 2, waves, HlTune.Seed, HlTune.MechSpeed);

        static void Step(Raid r, byte b0 = 0, byte b1 = 0) => r.Step(new[] { Idle(r.Mechs[0], b0), Idle(r.Mechs[1], b1) });

        // the prompt is open: wave 5 cleared on a quiet field
        static Raid AtPrompt()
        {
            var r = Two(true); r.Enemies.Clear(); r.Queue.Clear(); r.DevSetStage(RulesProfile.Default.Waves.Length); r.Breather = 0;   // GDD-D228: the boss stage, not wave 5
            Step(r); Assert.IsTrue(r.Choosing, "the Extract prompt is open");
            return r;
        }

        [Test]
        public void Prompt_ExtractTakesAnyLivingPilotsPress()
        {
            var r = AtPrompt();
            Step(r, 0, PilotInput.Extract);
            Assert.AreEqual(RaidState.Extracted, r.State, "the second pilot's press alone extracts");
        }

        [Test]
        public void Prompt_ADeadPilotsPressDoesNotExtract()
        {
            var r = AtPrompt();
            r.Mechs[1].Dead = true; r.Mechs[1].Armor = 0;
            Step(r, 0, PilotInput.Extract);
            Assert.IsTrue(r.Choosing, "only a living pilot's press extracts");
        }

        [Test]
        public void Scrap_EachCubeGoesToTheMechNearestIt()
        {
            var r = Two(); var m1 = r.Mechs[1];
            r.Scraps.Add(new ScrapCube { X = m1.X, Y = m1.Y + 0.5f, Z = m1.Z, Worth = 5, Settled = true });
            for (int i = 0; i < 90; i++) Step(r);
            Assert.AreEqual(5, r.Mechs[1].Scrap + r.Mechs[0].Scrap, "banked once");
            Assert.AreEqual(0, r.Mechs[0].Scrap, "the far mech gets none");
        }

        [Test]
        public void Netsight_OpensOnlyForThePilotWhoOpensIt()
        {
            var r = Two(); Step(r, PilotInput.Netsight, 0);
            Assert.IsTrue(r.Mechs[0].InMap); Assert.IsFalse(r.Mechs[1].InMap);
        }

        [Test]
        public void Bandwidth_IsEachPilotsOwn()
        {
            var r = Two(); float v = r.Mechs[1].Bw.Value; float v0 = r.Mechs[0].Bw.Value;
            r.Mechs[0].Bw.Add(10f);
            Assert.AreEqual(v0 + 10f, r.Mechs[0].Bw.Value, 0.01f); Assert.AreEqual(v, r.Mechs[1].Bw.Value, 0.01f, "the partner's meter did not move (GDD-D79)");
        }

        [Test]
        public void Raid_TwoMechsReplayFromTheInputLogToTheSameHash()
        {
            var log = new InputLog(HlTune.Seed, 2); var r = new Raid(HlTune.Seed, 2); var ap0 = new HlAutopilot(0); var ap1 = new HlAutopilot(1);
            var f = new PilotInput[2];
            for (int t = 0; t < 600; t++) { f[0] = ap0.Next(r); f[1] = ap1.Next(r); log.Record(f); r.Step(f); r.Events.Clear(); }
            Assert.AreEqual(r.StateHash(), log.Replay().StateHash());
        }

        // The budget is relative, not absolute: a calibration loop (plain float work, no allocation) is timed in this process just before, so a
        // machine under load (several Editors open) slows the loop and the raid alike. Warm up first, then take the median of several runs.
        static double CalibrationMs()
        {
            var sw = Stopwatch.StartNew(); float acc = 0.1f;
            for (int i = 0; i < 2_000_000; i++) acc = acc * 1.0000001f + (float)System.Math.Sqrt(i + acc);
            if (acc == 0.123f) UnityEngine.Debug.Log(acc);   // keep the loop alive
            return sw.Elapsed.TotalMilliseconds;
        }

        static double RaidMsPerTick(int ticks)
        {
            var r = new Raid(HlTune.Seed, 2); var ap0 = new HlAutopilot(0); var ap1 = new HlAutopilot(1); var f = new PilotInput[2];
            // Only Raid.Step is timed: the autopilot that feeds it is a QA bot (about 9 ms a tick of its own, measured 2026-12-03 against 0.17 ms for the Step), not the sim.
            long stepTicks = 0; var sw = new Stopwatch();
            for (int t = 0; t < ticks; t++) { f[0] = ap0.Next(r); f[1] = ap1.Next(r); sw.Restart(); r.Step(f); stepTicks += sw.ElapsedTicks; r.Events.Clear(); }
            return stepTicks * 1000.0 / Stopwatch.Frequency / ticks;
        }

        // Nightly (kr0 2026-12-01: no red tests in the default tier): a wall-clock budget scaled by a calibration loop, red whenever other Editors share the machine.
        [Test, Category("Nightly")]
        public void FastForward_CostPerTickLeavesAFiveMinuteRaidUnderTheBudget()
        {
            RaidMsPerTick(300); CalibrationMs();   // warm up the JIT and the caches
            var runs = new double[5]; var cal = new double[5];
            for (int i = 0; i < runs.Length; i++) { cal[i] = CalibrationMs(); runs[i] = RaidMsPerTick(1200); }
            System.Array.Sort(runs); System.Array.Sort(cal);
            double msPerTick = runs[2], calMs = cal[2];
            // On an idle machine the loop takes about calUnit ms and a tick under 1 ms; the budget is 1 ms scaled by how much slower the loop is now.
            const double calUnit = 4.0;
            double budget = 1.0 * System.Math.Max(1.0, calMs / calUnit);
            UnityEngine.Debug.Log($"[Hardlight.Net] Raid.Step with 2 mechs: median {msPerTick:0.000} ms a tick (calibration {calMs:0.0} ms, budget {budget:0.000} ms); a 5-minute raid (18000 ticks) fast-forwards in about {msPerTick * 18000 / 1000:0.0} s in the Editor");
            Assert.Less(msPerTick, budget, "even the Editor must stay far inside real time (budget scaled by the in-process calibration loop)");
        }
    }
}
