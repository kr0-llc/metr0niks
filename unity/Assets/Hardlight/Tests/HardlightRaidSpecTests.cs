using System.Linq;
using Hardlight.Gen;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // TDD-D37: a Raid is built from a RaidSpec. The old constructor builds the Uplink / Undercity spec and must hash exactly as before; a Foundry
    // spec builds a raid on the Foundry district that steps. One rule per test.
    public class HardlightRaidSpecTests
    {
        static ulong Play(Raid r, int ticks)
        {
            var pilots = new HlAutopilot[r.Mechs.Count];
            for (int i = 0; i < pilots.Length; i++) pilots[i] = new HlAutopilot(i);
            var inp = new PilotInput[pilots.Length];
            for (int t = 0; t < ticks; t++)
            {
                for (int i = 0; i < pilots.Length; i++) inp[i] = pilots[i].Next(r);
                r.Step(inp); r.Events.Clear();
            }
            return r.StateHash();
        }

        [Test]
        public void TheUplinkUndercitySpecHashesLikeTheOldConstructor_Level1Solo()
        {
            ulong viaSpec = Play(new Raid(RaidSpec.Uplink(1), 77, 1), 1800);
            Assert.AreEqual(HardlightGoldenHashTests.Level1Solo, viaSpec, "the golden Level1Solo run, built from the spec");
            Assert.AreEqual(Play(new Raid(77, 1), 1800), viaSpec);
        }

        [Test]
        public void TheUplinkUndercitySpecHashesLikeTheOldConstructor_PairAtLevel3()
        {
            var plan = LevelPlan.For(5, 3);
            ulong old = Play(new Raid(5, 2, true, HlTune.Seed, HlTune.MechSpeed, null, 3, plan), 900);
            ulong spec = Play(new Raid(RaidSpec.Uplink(3), 5, 2, true, HlTune.Seed, HlTune.MechSpeed, null, plan), 900);
            Assert.AreEqual(old, spec);
        }

        [Test]
        public void TheOldConstructorBuildsThePlainSpec()
        {
            var r = new Raid(77, 1, level: 3);
            Assert.AreEqual(RaidKind.Uplink, r.Spec.Kind);
            Assert.AreEqual(ProfileId.Undercity, r.Spec.Profile);
            Assert.AreEqual(3, r.Spec.Alert);
            Assert.AreEqual(RaidRule.None, r.Spec.Rule);
            Assert.AreEqual(BossKind.Juggernaut, r.Spec.Boss);
            Assert.IsTrue(r.Spec.IsPlain);
            Assert.IsTrue(r.Spec.Tune.IsDefault);
            Assert.IsTrue(r.WavesOn);
        }

        [Test]
        public void ANonDefaultSpecChangesTheHash()
        {
            ulong plain = new Raid(RaidSpec.Uplink(), 77, 1).StateHash();
            Assert.AreNotEqual(plain, new Raid(RaidSpec.Uplink().With(s => s.Rule = RaidRule.FurnaceDraft), 77, 1).StateHash(), "the rule is hashed");
            Assert.AreNotEqual(plain, new Raid(RaidSpec.Uplink().With(s => s.Kind = RaidKind.Strike), 77, 1).StateHash(), "the kind is hashed");
        }

        [Test]
        public void OnlyAnUplinkRunsWaves()
        {
            Assert.IsTrue(new Raid(RaidSpec.Uplink(), 77, 1).WavesOn);
            Assert.IsFalse(new Raid(RaidSpec.Uplink().With(s => s.Kind = RaidKind.Strike), 77, 1).WavesOn);
            Assert.IsFalse(new Raid(RaidSpec.Uplink().With(s => s.Kind = RaidKind.Convoy), 77, 1).WavesOn);
        }

        [Test]
        public void TheWardenBossAsksForTheSwitch()
        {
            var r = new Raid(RaidSpec.Uplink().With(s => s.Boss = BossKind.Warden), 77, 1);
            Assert.IsTrue(WaveTable.WardenSwitch(r.Rules));
            Assert.IsFalse(WaveTable.WardenSwitch(new Raid(RaidSpec.Uplink(), 77, 1).Rules));
        }

        [Test]
        public void TheSpecsAlertIsTheLevel()
        {
            Assert.AreEqual(4, new Raid(RaidSpec.Uplink(4), 77, 1).LevelNo);
        }

        // A Foundry raid constructs and ticks: the insertion, the nav, the flow and the step all read a RaidLevel the Foundry fills.
        [TestCase(4)]
        [TestCase(42)]
        public void AFoundryUplinkRaidTicksSixHundredTicksWithAMech(int seed)
        {
            var spec = RaidSpec.Uplink(2).With(s => { s.Profile = ProfileId.FoundryBelt; s.Rule = RaidRule.FurnaceDraft; });
            var r = new Raid(spec, seed, 1, true, seed);
            Assert.AreEqual(ProfileId.FoundryBelt, r.Level.Profile);
            Assert.IsNotNull(r.Level.Mission);
            Assert.IsTrue(r.WavesOn);
            var idle = new PilotInput[1];
            for (int t = 0; t < 600; t++) { idle[0] = RaidFixtures.Idle(r.Mechs[0]); r.Step(idle); r.Events.Clear(); }
            Assert.AreEqual(RaidState.Playing, r.State);
            Assert.AreEqual(600, r.Tick);
            Assert.AreNotEqual(0UL, r.StateHash());
        }

        [Test]
        public void AFoundryStrikeAndConvoyRaidTickWithoutWaves()
        {
            foreach (var kind in new[] { RaidKind.Strike, RaidKind.Convoy })
            {
                var r = new Raid(RaidSpec.Uplink(2).With(s => { s.Profile = ProfileId.FoundryBelt; s.Kind = kind; }), 4, 1, true, 4);
                var idle = new PilotInput[1];
                for (int t = 0; t < 120; t++) { idle[0] = RaidFixtures.Idle(r.Mechs[0]); r.Step(idle); }
                // no wave: the Convoy's stops hold guards (slice 4) and the Strike its sites' guards (slice 5), standing at their posts and never a wave drop
                Assert.AreEqual(0, r.Enemies.Count(e => e.Site < 0), kind + " drops no wave");
                if (kind == RaidKind.Strike) Assert.IsTrue(r.Enemies.Count > 0 && r.Enemies.TrueForAll(e => e.Site >= 0 && !e.Alerted), kind + " has only its guards");
            }
        }
    }
}
