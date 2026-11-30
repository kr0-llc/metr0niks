using System;
using System.Linq;
using Hardlight.Gen;
using Hardlight.Netplay;
using Hardlight.Runtime;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // Op 2 is the Foundry Belt's op (build plan slice 5 hook-up): each raid step builds its own spec, so it banks and advances the op with the op's stamp.
    public sealed class HardlightOpSpecTests
    {
        static OpStamp Stamp(int op, int step) { var d = Ops.Get(op); return new OpStamp { OpId = op, Step = step, Kind = d.Route[step], Alert = d.Alert }; }

        [Test] public void Op2_EachRaidStepBuildsTheRightSpec_AndTheUnknownStopsBuildNone()
        {
            var route = Ops.Get(2).Route;
            Assert.AreEqual(new[] { StepKind.Convoy, StepKind.Unknown, StepKind.Strike, StepKind.Unknown, StepKind.Uplink }, route);
            var s1 = OpFlow.SpecFor(Stamp(2, 0)); Assert.AreEqual(RaidKind.Convoy, s1.Kind); Assert.AreEqual(ProfileId.FoundryBelt, s1.Profile); Assert.AreEqual(2, s1.Alert);
            Assert.IsFalse(s1.FurnaceDraftOn, "the Convoy runs at normal heat");
            Assert.IsNull(OpFlow.SpecFor(Stamp(2, 1)), "an Unknown stop is no mission");
            var s3 = OpFlow.SpecFor(Stamp(2, 2)); Assert.AreEqual(RaidKind.Strike, s3.Kind); Assert.AreEqual(ProfileId.FoundryBelt, s3.Profile); Assert.IsTrue(s3.FurnaceDraftOn);
            Assert.IsNull(OpFlow.SpecFor(Stamp(2, 3)));
            var s5 = OpFlow.SpecFor(Stamp(2, 4)); Assert.AreEqual(BossKind.Warden, s5.Boss, "GDD-D187"); Assert.AreEqual(0, s5.Tune.UplinkSnipers); Assert.AreEqual(RaidKind.Uplink, s5.Kind); Assert.AreEqual(ProfileId.FoundryBelt, s5.Profile); Assert.IsTrue(s5.FurnaceDraftOn);
            Assert.IsNull(OpFlow.SpecFor(OpStamp.None)); Assert.IsNull(OpFlow.SpecFor(Stamp(1, 2)), "the Undercity's Uplink raid stays the plain Undercity raid");
            Assert.AreEqual(RaidKind.Liberation, OpFlow.SpecFor(Stamp(1, 0)).Kind, "GDD-D210: First Light is a Liberation");
            Assert.IsNull(OpFlow.SpecFor(new OpStamp { OpId = 3, Step = 0, Kind = StepKind.Strike, Alert = 2 }), "other districts play the plain raid until their slice");
        }

        [Test] public void Op2_EachSpecBuildsARaidThatStepsOnTheFoundry()
        {
            foreach (int step in new[] { 0, 2, 4 })
            {
                var spec = OpFlow.SpecFor(Stamp(2, step));
                var r = new Raid(spec, 4242, 1, true, HlTune.Seed);
                Assert.AreEqual(ProfileId.FoundryBelt, r.Spec.Profile, "step " + step);
                for (int t = 0; t < 600; t++) r.Step(null);
                Assert.AreEqual(RaidState.Playing, r.State, "step " + step);
                if (step == 0) Assert.IsNotNull(r.Truck); else Assert.IsNull(r.Truck);
                if (step == 2) Assert.Greater(r.Strikes.Count, 0, "the Strike's sites are laid");
            }
        }

        [Test] public void Op2_TheUplinkStepReachesItsBossOnTheFoundry()
        {
            var r = new Raid(OpFlow.SpecFor(Stamp(2, 4)), 4242, 1, true, HlTune.Seed);
            foreach (var m in r.Mechs) m.Armor = m.MaxArmor = 1e6f;
            r.DevJumpWave(r.Rules.Waves.Length);
            for (int t = 0; t < 60 * 90; t++) r.Step(null);
            Assert.IsTrue(r.Enemies.Any(e => e.Alive && e.Kind == EnemyKind.Boss) || r.Wave >= r.Rules.Waves.Length, "the last wave's boss (the Warden, GDD-D187) is on the field");
        }

        [Test] public void Op2_TheHostsSpecRidesTheSetupWire_ForEveryRaidStep()
        {
            foreach (int step in new[] { 0, 2, 4 })
            {
                var spec = OpFlow.SpecFor(Stamp(2, step));
                var s = new RaidSetup { Seed = 9, DistrictSeed = 4, Level = 2, Players = 2, Plan = LevelPlan.For(9, 2), Loadouts = new[] { Loadout.Starter(), Loadout.Starter() }, Spec = spec };
                var back = new R(new W(MsgKind.Start).Setup(s).Done()).Setup();
                Assert.AreEqual(spec.Kind, back.Spec.Kind); Assert.AreEqual(spec.Profile, back.Spec.Profile); Assert.AreEqual(spec.Rule, back.Spec.Rule); Assert.AreEqual(spec.Boss, back.Spec.Boss); Assert.AreEqual(2, back.BuildSpec.Alert);
            }
        }
    }
}
