using System.Linq;
using Hardlight.Gen;
using Hardlight.Netplay;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // TDD-D41: MissionTune is the one home for every mission number of slices 3 to 8. One rule per test.
    public class HardlightMissionTuneTests
    {
        // build plan section 13 (the MissionTune rows), and section 4's garrison tunables
        [Test]
        public void Defaults_MatchThePlan()
        {
            var t = new MissionTune();
            Assert.AreEqual(12f, t.ConvoyNearR, "kr0 2026-11-18: closer like in overwatch escort");
            Assert.AreEqual(3f, t.TruckSpeed); Assert.AreEqual(800f, t.TruckArmor);
            Assert.AreEqual(3f, t.GateHold); Assert.AreEqual(2, t.AmbushesPerLeg); Assert.AreEqual(6, t.AmbushRecipes);
            Assert.AreEqual(0, t.ActStart0); Assert.AreEqual(3, t.ActStart1); Assert.AreEqual(7, t.ActStart2);
            Assert.AreEqual(40f, t.SegmentDrop0); Assert.AreEqual(35f, t.SegmentDrop1); Assert.AreEqual(30f, t.SegmentDrop2); Assert.AreEqual(20f, t.StopLull);
            Assert.AreEqual(0.7f, t.Stop1GarrisonShare); Assert.AreEqual(211f, t.BarricadeAt);
            Assert.AreEqual(30f, t.LoadOutWait); Assert.AreEqual(0, t.UplinkSnipers, "GDD-D143: no extra snipers unless an Uplink spec sets them");
            Assert.AreEqual(12f, t.CaptureR); Assert.AreEqual(15f, t.CaptureTime);
            Assert.AreEqual(8f, t.ControlR); Assert.AreEqual(30f, t.ControlHold); Assert.AreEqual(25f, t.ShuntCalm);
            Assert.AreEqual(6f, t.RingHeightCap); Assert.AreEqual(45f, t.RingTraceAt); Assert.AreEqual(90f, t.RingCreditAt); Assert.AreEqual(5f, t.RingCredit);
            Assert.AreEqual(0.67f, t.SoloHoldScale); Assert.AreEqual(8f, t.StopWaveStagger); Assert.AreEqual(20f, t.TruckShield);
            Assert.AreEqual(2f, t.BranchHold); Assert.AreEqual(20f, t.ForkCalm);
            Assert.AreEqual(30f, t.BranchAPay); Assert.AreEqual(25f, t.BranchALull); Assert.AreEqual(40f, t.BranchBDropEvery); Assert.AreEqual(2, t.BranchBSniperPings); Assert.AreEqual(0.25f, t.BranchBPodRepair);
            Assert.AreEqual(3, t.LoadLifts); Assert.AreEqual(25f, t.LoadLiftTime);
            Assert.AreEqual(40f, t.RefuelTime); Assert.AreEqual(0.30f, t.RefuelRepair); Assert.AreEqual(0.15f, t.StopRepair);
            Assert.AreEqual(3, t.SpillValves); Assert.AreEqual(120f, t.ValveHp); Assert.AreEqual(1f, t.CrustSpeed); Assert.AreEqual(24f, t.SpillLen);
            Assert.AreEqual(80f, t.DockUnload); Assert.AreEqual(10f, t.DockContestR); Assert.AreEqual(0.5f, t.DockContestFill); Assert.AreEqual(0.5f, t.DockCheckpointAt);
            Assert.AreEqual(0.6f, t.LastLoadAt); Assert.AreEqual(20f, t.LastLoadDropEvery); Assert.AreEqual(0.95f, t.DockLockAt);
            Assert.AreEqual(0, t.TruckResumes); Assert.AreEqual(10f, t.StopPay);
            Assert.AreEqual(25f, t.GuardSight); Assert.AreEqual(40f, t.GuardHear);
            Assert.AreEqual(15f, t.ResponseEvery); Assert.AreEqual(4, t.ResponseCap); Assert.AreEqual(40f, t.ResponseLo); Assert.AreEqual(70f, t.ResponseHi); Assert.AreEqual(20f, t.QuietAfter);
            Assert.AreEqual(4f, t.PlantHold); Assert.AreEqual(4f, t.PlantR); Assert.AreEqual(25f, t.FuseTime); Assert.AreEqual(3f, t.DisarmHold);
            Assert.AreEqual(40f, t.ChargeMechDmg); Assert.AreEqual(2f, t.PickupHold);
            Assert.AreEqual(0.5f, t.GarrisonShare); Assert.AreEqual(2, t.Site3Bulwarks);
            Assert.AreEqual(3, t.TeamSize); Assert.AreEqual(2f / 3f, t.TeamHpShare); Assert.AreEqual(9, t.TeamCubes); Assert.AreEqual(8f, t.TeamMinGap);
            Assert.AreEqual(6f, t.TeamHopLo); Assert.AreEqual(9f, t.TeamHopHi);
            Assert.AreEqual(6f, t.PoolSize); Assert.AreEqual(8f, t.PoolTime); Assert.AreEqual(25f, t.PoolEnemyDps); Assert.AreEqual(10f, t.PoolMechDps); Assert.AreEqual(8f, t.PoolHeat);
            Assert.AreEqual(0.5f, t.SoloStopRespMul, "GDD-D169 tuning R1: a solo stop's response at half"); Assert.AreEqual(1f, t.SoloGateRespEnd, "R3 on (Convoy fun round 1)"); Assert.AreEqual(1.5f, t.SoloTruckArmor, "R2 shipped (Convoy fun round 1)");
            Assert.AreEqual(1.25f, t.TruckAggro); Assert.AreEqual(55f, t.SegDropLo); Assert.AreEqual(85f, t.SegDropHi);
            Assert.AreEqual(0.45f, t.AmbushAt1); Assert.AreEqual(0.85f, t.AmbushAt2); Assert.AreEqual(1.5f, t.SoloTruckArmor); Assert.AreEqual(0.7f, t.SoloGarrisonScale);
            Assert.AreEqual(0.3f, t.NearGrace); Assert.AreEqual(15f, t.RestClearAfter); Assert.AreEqual(90f, t.RestClearR); Assert.AreEqual(50f, t.PayR); Assert.AreEqual(12f, t.PayDy);
            Assert.AreEqual(8, t.ResponseMax); Assert.AreEqual(3, t.SpillDropsCap); Assert.AreEqual(4, t.LastLoadDropsCap); Assert.AreEqual(3, t.MaxResumes); Assert.AreEqual(60f, t.LockBreak);
            Assert.AreEqual(1f, t.VentCue); Assert.AreEqual(4f, t.VentJet); Assert.AreEqual(6f, t.VentCalm); Assert.AreEqual(10f, t.VentCool);   // unused, GDD-D163
            Assert.AreEqual(0.2f, t.PoolPulse); Assert.AreEqual(2f, t.PoolReachY); Assert.AreEqual(8f, t.PoolPourR);
            Assert.AreEqual(1.5f, t.ChimneyCreak); Assert.AreEqual(0.8f, t.ChimneySwing);
            Assert.AreEqual(10f, t.HazBurstR, "GDD-D206 slice A, D195 (2)'s numbers");
            Assert.AreEqual(300f, t.HazBurstCentre);
            Assert.AreEqual(150f, t.HazBurstEdge);
            Assert.AreEqual(40f, t.HazBurstMech);
            Assert.AreEqual(6f, t.HazLiveTime);
            Assert.AreEqual(40f, t.HazLiveEnemyDps);
            Assert.AreEqual(15f, t.HazLiveMechDps);
            Assert.AreEqual(10f, t.HazLiveHeat);
            Assert.AreEqual(0.5f, t.HazLiveReachY);
            Assert.AreEqual(0.25f, t.HazBossMul, "EX-1");
            Assert.AreEqual(3f, t.HazTripWindow, "GF-5; kr0 2026-12-07 (09508d2a): 3 s");
            Assert.AreEqual(3f, t.HazTripHits, "kr0 2026-12-07 (09508d2a): easier to blow up, 3 hits");
        }

        [Test]
        public void TheDefaultTuneIsDefaultAndAChangeIsNot()
        {
            Assert.IsTrue(new MissionTune().IsDefault);
            Assert.IsFalse(new MissionTune().With(t => t.ConvoyNearR = 15f).IsDefault);
            Assert.IsFalse(new MissionTune().With(t => t.ResponseCap = 5).IsDefault, "an int field counts");
        }

        [Test]
        public void ItHashesIntoTheRaidOnlyWhenChanged()
        {
            ulong plain = new Raid(77, 1).StateHash();
            Assert.AreEqual(plain, new Raid(RaidSpec.Uplink(), 77, 1).StateHash(), "no spec: as ever");
            Assert.AreEqual(plain, new Raid(RaidSpec.Uplink().With(s => s.Tune = new MissionTune()), 77, 1).StateHash(), "a fresh default tune adds nothing");
            Assert.AreNotEqual(plain, new Raid(RaidSpec.Uplink().With(s => s.Tune = new MissionTune().With(t => t.GuardSight = 30f)), 77, 1).StateHash(), "a changed tune hashes");
        }

        [Test]
        public void TheWireFormRoundTrips()
        {
            var t = new MissionTune().With(x => { x.ConvoyNearR = 15f; x.ResponseCap = 6; x.TeamHpShare = 0.5f; });
            var back = MissionTune.FromArray(t.ToArray());
            Assert.IsNotNull(back);
            Assert.AreEqual(15f, back.ConvoyNearR); Assert.AreEqual(6, back.ResponseCap); Assert.AreEqual(0.5f, back.TeamHpShare);
            Assert.IsTrue(t.ToArray().SequenceEqual(back.ToArray()));
            Assert.IsNull(MissionTune.FromArray(new float[3]), "another build's field count is refused");
        }

        [Test]
        public void TrySetByName()
        {
            var t = new MissionTune();
            Assert.IsTrue(t.TrySet("conVoyNearR", 20f)); Assert.AreEqual(20f, t.ConvoyNearR);
            Assert.IsTrue(t.TrySet("ResponseCap", 3f)); Assert.AreEqual(3, t.ResponseCap);
            Assert.IsFalse(t.TrySet("NoSuchField", 1f));
        }

        static RaidSetup Setup(RaidSpec spec) => new RaidSetup { Seed = 9, DistrictSeed = 4, Level = 3, Players = 2, Plan = LevelPlan.For(9, 3), Loadouts = new[] { Loadout.Starter(), Loadout.Starter() }, Spec = spec };
        static RaidSetup Wire(RaidSetup s) => new R(new W(MsgKind.Start).Setup(s).Done()).Setup();

        [Test]
        public void ARaidSetupCarriesAChangedTuneAndTheSpec()
        {
            var spec = RaidSpec.Uplink().With(s => { s.Kind = RaidKind.Strike; s.Profile = ProfileId.FoundryBelt; s.Rule = RaidRule.FurnaceDraft; s.Boss = BossKind.Warden; s.Tune = new MissionTune().With(t => { t.ConvoyNearR = 15f; t.ResponseCap = 5; }); });
            var back = Wire(Setup(spec));
            Assert.AreEqual(RaidKind.Strike, back.Spec.Kind); Assert.AreEqual(ProfileId.FoundryBelt, back.Spec.Profile);
            Assert.AreEqual(RaidRule.FurnaceDraft, back.Spec.Rule); Assert.AreEqual(BossKind.Warden, back.Spec.Boss);
            Assert.AreEqual(3, back.Spec.Alert, "the alert is the setup's Level");
            Assert.AreEqual(15f, back.Spec.Tune.ConvoyNearR); Assert.AreEqual(5, back.Spec.Tune.ResponseCap);
            Assert.AreEqual(Setup(spec).Build().StateHash(), back.Build().StateHash(), "both machines build the same raid");
        }

        [Test]
        public void ATuneChangedOnAPlainSpecRidesAloneAndAPlainSpecAddsNoBytes()
        {
            var none = new W(MsgKind.Start).Setup(Setup(null)).Done();
            Assert.AreEqual(none.Length, new W(MsgKind.Start).Setup(Setup(RaidSpec.Uplink(3))).Done().Length, "a plain spec is the old message");
            var tuned = Wire(Setup(RaidSpec.Uplink().With(s => s.Tune = new MissionTune().With(t => t.QuietAfter = 30f))));
            Assert.IsTrue(tuned.Spec.IsPlain); Assert.AreEqual(30f, tuned.Spec.Tune.QuietAfter);
            Assert.IsNull(Wire(Setup(null)).Spec);
        }

        [Test]
        public void TheLogReplaysTheSpec()
        {
            var s = Setup(RaidSpec.Uplink().With(x => { x.Kind = RaidKind.Strike; x.Rule = RaidRule.FurnaceDraft; }));
            var log = s.NewLog(); Assert.IsNotNull(log.Spec); Assert.AreEqual(RaidKind.Strike, log.Spec.Kind);
            Assert.IsFalse(log.Replay().WavesOn, "a Strike has no waves");
        }

        [Test]
        public void ATuneWithNonFiniteOrNegativeValuesIsRefused()
        {
            foreach (float bad in new[] { float.NaN, float.PositiveInfinity, -1f })
            {
                var v = new MissionTune().ToArray(); v[0] = bad;
                Assert.IsNull(MissionTune.FromArray(v), "value " + bad);
            }
            var spec = RaidSpec.Uplink().With(x => x.Tune = new MissionTune().With(t => t.QuietAfter = 30f));
            var bytes = new W(MsgKind.Start).Setup(Setup(spec)).Done();
            // corrupt the first float of the tune block to NaN: find it after the flag byte (the spec has no spec bytes, only the tune)
            int at = 1 + 4 * 4 + 1 + 4 + 1;   // kind, four ints, the flag byte, the name hash, the count
            System.BitConverter.GetBytes(float.NaN).CopyTo(bytes, at);
            Assert.Throws<System.IO.InvalidDataException>(() => new R(bytes).Setup());
        }

        [Test]
        public void TheSpecHashesItsTuneWithoutReflectionOnTheHotPath()
        {
            var spec = RaidSpec.Uplink().With(s => s.Tune = new MissionTune().With(t => t.GuardSight = 30f));
            var a = StateHasher.Start(); spec.Hash(ref a);
            var b = StateHasher.Start(); spec.Hash(ref b);
            Assert.AreEqual(a.Value, b.Value);
            Assert.AreNotEqual(StateHasher.Start().Value, a.Value);
            var c = StateHasher.Start(); RaidSpec.Uplink().Hash(ref c);
            Assert.AreEqual(StateHasher.Start().Value, c.Value, "a plain spec adds nothing");
        }

        [Test]
        public void TheWardenSpecKeepsACustomProfile()
        {
            var custom = RulesProfile.Default.With(p => p.MechArmor = 77f);
            var r = new Raid(RaidSpec.Uplink().With(s => s.Boss = BossKind.Warden), 77, 1, true, HlTune.Seed, null, null, null, custom);
            Assert.IsTrue(WaveTable.WardenSwitch(r.Rules));
            Assert.AreEqual(77f, r.Rules.MechArmor);
        }

        [Test]
        public void ARaidSpecOutOfRangeIsRefused()
        {
            Assert.IsNull(RaidSpec.FromWire(1, 9, 1, 0, 0));
            Assert.IsNull(RaidSpec.FromWire(1, 0, 0, 0, 0), "profile 0 is none");
            Assert.IsNotNull(RaidSpec.FromWire(1, 2, 2, 1, 1));
        }
    }
}
