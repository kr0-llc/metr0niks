using Hardlight.Netplay;
using Hardlight.Runtime;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using static Hardlight.Tests.ConvoyFixtures;

namespace Hardlight.Tests
{
    // GDD-D161 EX-1 through the op flow: a Convoy step that pays the Sweep share (a Sweep, or a step already paid in full) lights no Krew pickup.
    // The callers (HlGame.cs solo drop, HlGame.Ops.cs PushRoomOp) call OpFlow.SpecFor(Campaign, stamp) (Convoy fun round 1, EX-7: before it they passed nothing,
    // so a Sweep lit the pickup); the first tests pin SpecFor itself, the op-flow tests drive a real Campaign to the step.
    public sealed class HardlightConvoyBailSpecTests
    {
        static OpStamp Convoy() { var d = Ops.Get(2); return new OpStamp { OpId = 2, Step = 0, Kind = d.Route[0], Alert = d.Alert }; }

        [Test] public void AFullPayStepKeepsTheBail_ASweepShareStepTurnsItOff()
        {
            Assert.AreEqual(30f, OpFlow.SpecFor(Convoy()).Tune.BailWindow);
            Assert.AreEqual(0f, OpFlow.SpecFor(Convoy(), sweepShare: true).Tune.BailWindow);
            Assert.AreEqual(30f, OpFlow.SpecFor(Convoy()).Tune.BailWindow, "the Sweep tune is a copy: the default is untouched");
        }

        [Test] public void ASweepShareConvoyLightsNoPickupAtTheFork()
        {
            foreach (bool sweep in new[] { false, true })
            {
                var r = new Raid(OpFlow.SpecFor(Convoy(), sweep), 4, 1, true, 4); foreach (var m in r.Mechs) m.Armor = m.MaxArmor = 1e6f;
                r.DevConvoyTo(4); r.Enemies.Clear();
                var c = r.Level.Mission.Stops[4].Controls[0]; Put(r, 0, c[0], c[2]);
                for (int k = 0; k < 40 * 60 && r.CurStop == 4; k++) Run(r, 1f / 60f, each: d => d.Enemies.Clear());   // GDD-D180: checkpoint 2's held ring
                Assert.AreNotEqual(4, r.CurStop, "checkpoint 2 is cleared");
                Assert.AreEqual(!sweep, r.BailLit, sweep ? "a Sweep share: no pickup" : "full pay: the pickup lights");
            }
        }

        // ---- through the op flow (Convoy fun round 1, EX-7)

        [SetUp] public void BuildOps() { Ops.ResetBuilt(); Stops.ResetBuilt(); }
        [TearDown] public void ShipOps() { Ops.ResetBuilt(); Stops.ResetBuilt(); OpFlow.ResetViewsBuilt(); }

        static Campaign Op2(bool taken)
        {
            var c = new Campaign(CampaignSave.NewCampaign(11), RulesProfile.Default); c.Progress.Take(1);
            if (taken) c.Progress.Take(2);
            Assert.IsNull(c.StartOp(2, 77)); Assert.AreEqual(taken, c.Progress.Sweep);
            return c;
        }
        static OpStamp Step(Campaign c) { var s = OpFlow.Current(c); Assert.IsTrue(s.IsOp); Assert.AreEqual(StepKind.Convoy, s.Kind); return s; }

        [Test] public void TheOpFlow_AFirstRunConvoyLightsThePickup()
        {
            var c = Op2(false);
            Assert.IsFalse(OpFlow.SweepShare(c, Step(c)));
            Assert.AreEqual(30f, OpFlow.SpecFor(c, Step(c)).Tune.BailWindow);
        }

        [Test] public void TheOpFlow_ASweepConvoyLightsNoPickup()
        {
            var c = Op2(true);
            Assert.IsTrue(OpFlow.SweepShare(c, Step(c)));
            Assert.AreEqual(0f, OpFlow.SpecFor(c, Step(c)).Tune.BailWindow);
        }

        [Test] public void TheOpFlow_APaidStepReplayLightsNoPickup()
        {
            var c = Op2(false);
            c.Progress.MarkPaid(2, 0);   // the Convoy paid in full once; the op was left and resumed onto it
            Assert.IsTrue(OpFlow.SweepShare(c, Step(c)));
            Assert.AreEqual(0f, OpFlow.SpecFor(c, Step(c)).Tune.BailWindow);
        }

        [Test] public void TheOpFlow_ASweepResumedFromASaveBuildsTheSameTune()
        {
            var c = Op2(true);
            var back = UnityEngine.JsonUtility.FromJson<CampaignSave>(UnityEngine.JsonUtility.ToJson(c.Save)); back.Migrate();
            var r = new Campaign(back, RulesProfile.Default);
            Assert.AreEqual(0f, OpFlow.SpecFor(r, OpFlow.Current(r)).Tune.BailWindow);
            CollectionAssert.AreEqual(OpFlow.SpecFor(c, Step(c)).Tune.ToArray(), OpFlow.SpecFor(r, OpFlow.Current(r)).Tune.ToArray());
        }

        [Test] public void TheOpFlow_TheGuestBuildsTheHostsSweepTuneOffTheSetupWire()
        {
            var c = Op2(true); var spec = OpFlow.SpecFor(c, Step(c));
            var s = new RaidSetup { Seed = 9, DistrictSeed = 4, Level = 2, Players = 2, Plan = LevelPlan.For(9, 2), Loadouts = new[] { Loadout.Starter(), Loadout.Starter() }, Spec = spec };
            var back = new R(new W(MsgKind.Start).Setup(s).Done()).Setup();
            Assert.AreEqual(0f, back.Spec.Tune.BailWindow, "the guest's raid has no pickup either");
            CollectionAssert.AreEqual(spec.Tune.ToArray(), back.Spec.Tune.ToArray());
            var host = new Raid(spec, 9, 2, true, 4); var guest = new Raid(back.BuildSpec, 9, 2, true, 4);
            Assert.AreEqual(host.StateHash(), guest.StateHash(), "host and guest build the same raid");
        }
    }
}
