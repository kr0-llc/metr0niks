using Hardlight.Gen;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // The Foundry's signature rule (district design section 1, TDD-D37): the Furnace draft is the Heat wave's numbers (HeatWaveDrain 0.7, HeatWaveAtb 1.15),
    // on in a Strike or an Uplink raid whose spec says so, never in the Convoy. One rule per test.
    public class HardlightFurnaceDraftTests
    {
        static Raid Make(RaidKind kind, RaidRule rule) =>
            new Raid(RaidSpec.Uplink(2).With(s => { s.Kind = kind; s.Rule = rule; }), 77, 1, waves: kind == RaidKind.Uplink);

        // heat 50 and an empty ATB, 30 idle ticks: how far heat fell and how far the ATB filled
        static void Run(Raid r, out float drained, out float filled)
        {
            var m = r.Mechs[0]; m.Heat = 50f; m.Atb = 0f;
            var inp = new PilotInput[1];
            for (int t = 0; t < 30; t++) { inp[0] = RaidFixtures.Idle(m); r.Step(inp); r.Events.Clear(); }
            drained = 50f - m.Heat; filled = m.Atb;
        }

        [Test]
        public void TheRuleOnTheSpecIsTheHeatWave()
        {
            Run(Make(RaidKind.Uplink, RaidRule.None), out float d0, out float a0);
            Run(Make(RaidKind.Uplink, RaidRule.FurnaceDraft), out float d1, out float a1);
            Assert.Greater(d0, 0f); Assert.Greater(a0, 0f);
            Assert.AreEqual(RulesProfile.Default.HeatWaveDrain, d1 / d0, 1e-3f, "heat drains at HeatWaveDrain (0.7) of the plain rate");
            Assert.AreEqual(RulesProfile.Default.HeatWaveAtb, a1 / a0, 1e-3f, "the ATB fills at HeatWaveAtb (1.15) of the plain rate");
        }

        [Test]
        public void TheDefaultNumbersAreTheFurnaceDraftsPlan()
        {
            Assert.AreEqual(0.7f, RulesProfile.Default.HeatWaveDrain);
            Assert.AreEqual(1.15f, RulesProfile.Default.HeatWaveAtb);
        }

        [Test]
        public void AStrikeRunsTheDraftToo()
        {
            Run(Make(RaidKind.Strike, RaidRule.None), out float d0, out _);
            Run(Make(RaidKind.Strike, RaidRule.FurnaceDraft), out float d1, out float a1);
            Assert.AreEqual(0.7f, d1 / d0, 1e-3f);
            Assert.IsTrue(Make(RaidKind.Strike, RaidRule.FurnaceDraft).HeatWaveOn);
        }

        [Test]
        public void TheConvoyRunsAtNormalHeat()
        {
            Run(Make(RaidKind.Convoy, RaidRule.None), out float d0, out float a0);
            Run(Make(RaidKind.Convoy, RaidRule.FurnaceDraft), out float d1, out float a1);
            Assert.AreEqual(d0, d1, 1e-6f);
            Assert.AreEqual(a0, a1, 1e-6f);
            Assert.IsFalse(Make(RaidKind.Convoy, RaidRule.FurnaceDraft).HeatWaveOn);
        }

        [Test]
        public void NoRuleLeavesHeatAlone()
        {
            Assert.IsFalse(Make(RaidKind.Uplink, RaidRule.None).HeatWaveOn);
            Assert.IsFalse(new Raid(77, 1).HeatWaveOn);
        }

        [Test]
        public void TheHeatWaveConditionStillWorksAndDoesNotStack()
        {
            var plan = new LevelPlan { Level = 1, Contract = Contract.BringItDown, Condition = Condition.HeatWave, Twist = Twist.Wave4Elite };
            var both = new Raid(RaidSpec.Uplink(1).With(s => s.Rule = RaidRule.FurnaceDraft), 77, 1, false, HlTune.Seed, null, null, plan);
            var wave = new Raid(77, 1, false, HlTune.Seed, null, null, 1, plan);
            Run(both, out float d1, out float a1); Run(wave, out float d2, out float a2);
            Assert.AreEqual(d2, d1, 1e-6f, "the condition and the rule are one boolean: no double discount");
            Assert.AreEqual(a2, a1, 1e-6f);
        }
    }
}
