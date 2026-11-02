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
        public void Bandwidth_IsOnePoolForTheTeam()
        {
            var r = Two(); float v = r.Bandwidth.Value;
            r.Bandwidth.Add(10f);
            Assert.AreEqual(v + 10f, r.Bandwidth.Value, 0.01f, "one meter, whoever earned it");
        }

        [Test]
        public void Raid_TwoMechsReplayFromTheInputLogToTheSameHash()
        {
            var log = new InputLog(HlTune.Seed, 2); var r = new Raid(HlTune.Seed, 2); var ap0 = new HlAutopilot(0); var ap1 = new HlAutopilot(1);
            var f = new PilotInput[2];
            for (int t = 0; t < 600; t++) { f[0] = ap0.Next(r); f[1] = ap1.Next(r); log.Record(f); r.Step(f); r.Events.Clear(); }
            Assert.AreEqual(r.StateHash(), log.Replay().StateHash());
        }

        [Test]
        public void FastForward_CostPerTickLeavesAFiveMinuteRaidUnderTheBudget()
        {
            var r = new Raid(HlTune.Seed, 2); var ap0 = new HlAutopilot(0); var ap1 = new HlAutopilot(1); var f = new PilotInput[2];
            var sw = Stopwatch.StartNew();
            for (int t = 0; t < 1200; t++) { f[0] = ap0.Next(r); f[1] = ap1.Next(r); r.Step(f); r.Events.Clear(); }
            double msPerTick = sw.Elapsed.TotalMilliseconds / 1200;
            UnityEngine.Debug.Log($"[Hardlight.Net] Raid.Step with 2 mechs: {msPerTick:0.000} ms a tick; a 5-minute raid (18000 ticks) fast-forwards in about {msPerTick * 18000 / 1000:0.0} s in the Editor");
            Assert.Less(msPerTick, 1.0, "even the Editor must stay far inside real time");
        }
    }
}
