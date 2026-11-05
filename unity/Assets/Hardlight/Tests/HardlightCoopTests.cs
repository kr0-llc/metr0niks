using System.Diagnostics;
using Hardlight.Sim;
using NUnit.Framework;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // Step 1 of the multiplayer plan: the sim already takes N pilots; these pin what two mechs do with extract, Overtime,
    // pods, scrap, Bandwidth and Netsight, and measure what a fast-forward costs. Co-op prompt rules are kr0-pending
    // (plan section 8c).
    public class HardlightCoopTests
    {
        static Raid Two(bool waves = false) => new Raid(HlTune.Seed, 2, waves, HlTune.Seed, HlTune.MechSpeed);

        static PilotInput Idle(Mech m, byte b = 0)
        {
            Raid.Forward(m.Aim, out float fx, out float fz);
            return PilotInput.Make(0, 0, m.X + fx * 40, m.Y + HlTune.EyeHeight, m.Z + fz * 40, b);
        }

        static void Step(Raid r, byte b0 = 0, byte b1 = 0) => r.Step(new[] { Idle(r.Mechs[0], b0), Idle(r.Mechs[1], b1) });

        // the prompt is open: wave 5 cleared on a quiet field
        static Raid AtPrompt()
        {
            var r = Two(true); r.Enemies.Clear(); r.Queue.Clear(); r.Wave = RulesProfile.Default.Waves.Length; r.Breather = 0;
            Step(r); Assert.IsTrue(r.Choosing, "the Extract or Overtime prompt is open");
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
        public void Prompt_OvertimeNeedsEveryLivingPilot()
        {
            var r = AtPrompt();
            Step(r, PilotInput.Overtime, 0); Step(r);
            Assert.IsTrue(r.Choosing, "one vote is not enough"); Assert.IsFalse(r.Overtime);
            Step(r, 0, PilotInput.Overtime);
            Assert.IsTrue(r.Overtime, "the second vote starts it"); Assert.IsFalse(r.Choosing);
        }

        [Test]
        public void Prompt_ADeadPilotDoesNotBlockOvertime()
        {
            var r = AtPrompt();
            r.Mechs[1].Dead = true; r.Mechs[1].Armor = 0;
            Step(r, PilotInput.Overtime, 0);
            Assert.IsTrue(r.Overtime, "the living pilot alone decides");
        }

        [Test]
        public void Prompt_SoloIsUnchanged()
        {
            var r = new Raid(HlTune.Seed, 1, true); r.Enemies.Clear(); r.Queue.Clear(); r.Wave = RulesProfile.Default.Waves.Length; r.Breather = 0;
            r.Step(new[] { Idle(r.Mechs[0]) }); Assert.IsTrue(r.Choosing);
            r.Step(new[] { Idle(r.Mechs[0], PilotInput.Overtime) }); Assert.IsTrue(r.Overtime);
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
        public void Netsight_BracesOnlyThePilotWhoHoldsTab()
        {
            var r = Two(); Step(r, PilotInput.Netsight, 0);
            Assert.IsTrue(r.Mechs[0].Braced); Assert.IsFalse(r.Mechs[1].Braced);
            Assert.IsTrue(r.Mechs[0].InMap); Assert.IsFalse(r.Mechs[1].InMap);
        }

        [Test]
        public void Bandwidth_IsEachPilotsOwn()
        {
            var r = Two(); float v = r.Mechs[1].Bw.Value;
            r.Mechs[0].Bw.Add(10f);
            Assert.AreEqual(10f, r.Mechs[0].Bw.Value, 0.01f); Assert.AreEqual(v, r.Mechs[1].Bw.Value, 0.01f, "the partner's meter did not move (GDD-D79)");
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
            var sw = Stopwatch.StartNew();
            for (int t = 0; t < ticks; t++) { f[0] = ap0.Next(r); f[1] = ap1.Next(r); r.Step(f); r.Events.Clear(); }
            return sw.Elapsed.TotalMilliseconds / ticks;
        }

        [Test]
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
