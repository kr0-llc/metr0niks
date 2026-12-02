using System;
using System.IO;
using Hardlight.Runtime;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // Foundry slice 6a: the op flow in the game (build plan section 7, campaign spec sections 2, 5 and 11). EditMode, no scene, no
    // autopilot, music off (AudioGate). OpFlow holds the decisions HlGame.Ops wires to the phases; these tests drive it on a Campaign.
    public sealed class HardlightOpFlowTests
    {
        // Ops 2 to 6 start only once their kinds and districts are built (kr0 2026-11-18, no stand-ins; GDD-D153 (1)); the route tests build
        // them all, and the tests of the gate itself call Ops.ResetBuilt() first. Stop types stay as shipped: every stop is a Chapel.
        [SetUp] public void BuildEveryKind() { Ops.BuildEverything(); Stops.ChapelOnly(); foreach (StepKind k in Enum.GetValues(typeof(StepKind))) OpFlow.SetViewsBuilt(k, true); }
        [TearDown] public void ShipTheTable() { Ops.ResetBuilt(); Stops.ResetBuilt(); OpFlow.ResetViewsBuilt(); }

        [Test] public void ReleaseGate_ClosedByHand_Op2IsNotPlayable()
        {
            OpFlow.ResetViewsBuilt(); Ops.ResetBuilt();
            Assert.IsTrue(OpFlow.Playable(2), "the shipped default: every kind has views");
            OpFlow.SetViewsBuilt(StepKind.Convoy, false); OpFlow.SetViewsBuilt(StepKind.Strike, false);   // the mechanism, closed by hand
            Assert.IsFalse(OpFlow.ViewsBuilt(StepKind.Convoy)); Assert.IsFalse(OpFlow.ViewsBuilt(StepKind.Strike));
            Assert.IsTrue(OpFlow.ViewsBuilt(StepKind.Uplink)); Assert.IsTrue(OpFlow.ViewsBuilt(StepKind.Unknown));
            Assert.IsTrue(OpFlow.Playable(1)); Assert.IsFalse(OpFlow.Playable(2));
            Assert.AreEqual("Convoy and Sabotage", OpFlow.ViewlessKinds(2));
        }

        [Test] public void ReleaseGate_SoloDropIntoAViewlessStep_OpensTheMap()
        {
            OpFlow.ResetViewsBuilt(); Ops.ResetBuilt();
            OpFlow.SetViewsBuilt(StepKind.Convoy, false); OpFlow.SetViewsBuilt(StepKind.Strike, false);
            var c = Fresh(); c.Progress.Take(1); Assert.IsNull(c.StartOp(2, 7));
            Assert.AreEqual(OpFlow.Drop.CityMap, OpFlow.SoloDrop(c, 77, out var s)); Assert.IsFalse(s.IsOp);
            OpFlow.SetViewsBuilt(StepKind.Convoy, true);
            Assert.AreEqual(OpFlow.Drop.CityMap, OpFlow.SoloDrop(c, 77, out s), "the whole op is gated: its Strike still has no views");
            OpFlow.SetViewsBuilt(StepKind.Strike, true);
            Assert.AreEqual(OpFlow.Drop.Raid, OpFlow.SoloDrop(c, 77, out s)); Assert.AreEqual(StepKind.Convoy, s.Kind);
        }

        static Campaign Fresh(int seed = 11) => new Campaign(CampaignSave.NewCampaign(seed));

        static RaidResult Res(OpStamp s, int scrap, float armorEnd, bool present = true) => new RaidResult
        {
            Scrap = scrap, MaxArmor = RulesProfile.Default.MechArmor, ArmorEnd = armorEnd,
            OpId = s.OpId, OpStep = s.Step, Kind = s.Kind, Present = present,
        };

        static OpStamp Stamp(int op, int step) => new OpStamp { OpId = op, Step = step, Kind = Ops.Get(op).Route[step], Alert = Ops.Get(op).Alert };

        // Plays this pilot's current step as a solo raid and extracts it.
        static OpAfter PlayAndExtract(Campaign c, int scrap, float armorEnd)
        {
            Assert.AreEqual(OpFlow.Drop.Raid, OpFlow.SoloDrop(c, 77, out var s));
            c.BeginRaid(OpFlow.RaidSeed(c.Progress.OpSeed, s.Step));
            return OpFlow.Extracted(c, s, Res(s, scrap, armorEnd), true, out _);
        }

        // GDD-D210: op 1 is Liberation (First Light), ?, Uplink: First Light's extract stands at the stop, Continue plays the Uplink raid.
        static void ToOp1Uplink(Campaign c) { Assert.AreEqual(OpAfter.RestStop, PlayAndExtract(c, 40, 80)); Assert.IsNull(c.LeaveRestStop()); }
        static Campaign AfterFirstLight() { var c = Fresh(); ToOp1Uplink(c); Assert.AreEqual(OpAfter.CityMap, PlayAndExtract(c, 40, 80)); return c; }

        // ---- First Light (the Undercity op's Liberation) and the Undercity's Uplink raid

        [Test] public void ANewSave_DropsIntoFirstLight_ALiberation_AtAlert1()
        {
            var c = Fresh();
            Assert.AreEqual(OpFlow.Drop.Raid, OpFlow.SoloDrop(c, 77, out var s));
            Assert.AreEqual(Ops.FirstLight, s.OpId); Assert.AreEqual(0, s.Step); Assert.AreEqual(StepKind.FirstLight, s.Kind); Assert.AreEqual(1, s.Alert);
            Assert.IsTrue(c.Progress.InOp);
        }

        [Test] public void FirstLight_BuildsTheFirstLightMissionSpec_AndTheUplinkStepThePlainRaid()
        {
            var spec = OpFlow.SpecFor(Stamp(1, 0));
            Assert.IsNotNull(spec); Assert.AreEqual(RaidKind.Liberation, spec.Kind); Assert.IsTrue(spec.FirstLight, "kr0 2026-12-02: the First Light kind runs the hunt then three waves"); Assert.AreEqual(1, spec.Alert);
            var plain = OpFlow.SpecFor(new OpStamp { OpId = 1, Step = 0, Kind = StepKind.Liberation, Alert = 1 });
            Assert.AreEqual(RaidKind.Liberation, plain.Kind); Assert.IsFalse(plain.FirstLight, "a plain Liberation stays the five-wave mission");
            Assert.IsNull(OpFlow.SpecFor(Stamp(1, 2)), "the Undercity's Uplink raid is the plain raid");
        }

        [Test] public void FirstLight_IsTheMissionsName_TheOpIsTheUndercity()
        {
            Assert.AreEqual("Undercity", OpFlow.OpName(1)); Assert.AreEqual("Foundry Belt", OpFlow.OpName(2));
            Assert.AreEqual("First Light", OpFlow.MissionTitle(Stamp(1, 0))); Assert.IsNull(OpFlow.MissionTitle(Stamp(1, 2))); Assert.IsNull(OpFlow.MissionTitle(Stamp(2, 0)));
            Assert.AreEqual("Liberation", OpFlow.Name(StepKind.Liberation)); Assert.AreEqual("First Light", OpFlow.Name(StepKind.FirstLight));
        }

        [Test] public void FirstLightExtract_GoesToTheStop_NotTheMap()
        {
            var c = Fresh();
            Assert.AreEqual(OpAfter.RestStop, PlayAndExtract(c, 40, 80));
            Assert.IsFalse(c.Progress.IsDone(1)); Assert.IsFalse(c.Progress.IsUnlocked(2)); Assert.AreEqual(OpFlow.Drop.RestStop, OpFlow.SoloDrop(c, 77, out _));
        }

        [Test] public void ALostUndercityUplink_LosesTheOpRun_OnTheCityMap()   // kr0 2026-11-30: "Losing a mission means you lose the OP run"
        {
            var c = Fresh(); ToOp1Uplink(c); OpFlow.SoloDrop(c, 77, out var s); c.BeginRaid(5);
            Assert.AreEqual(StepKind.Uplink, s.Kind);
            Assert.AreEqual(OpAfter.CityMap, OpFlow.Lost(c, s));
            Assert.IsTrue(c.Progress.InOp); Assert.AreEqual(0, c.Progress.Step); Assert.AreEqual(c.MaxArmorNow(), c.ArmorNow());
            Assert.AreEqual(OpFlow.Drop.Raid, OpFlow.SoloDrop(c, 77, out s)); Assert.AreEqual(StepKind.FirstLight, s.Kind, "Drop in plays First Light again");
        }

        [Test] public void TheUndercityUplinkExtract_OpensTheCityMap()
        {
            var c = Fresh(); ToOp1Uplink(c); int bank = c.Save.Bank;
            Assert.AreEqual(OpAfter.CityMap, PlayAndExtract(c, 40, 80));
            Assert.IsTrue(c.Progress.IsDone(1)); Assert.IsTrue(c.Progress.IsUnlocked(2)); Assert.IsFalse(c.Progress.IsUnlocked(3), "story order: op 3 waits for op 2 (GDD-D172)");
            Assert.IsFalse(c.Progress.InOp); Assert.AreEqual(bank + 40, c.Save.Bank, "a first run pays in full");
            Assert.AreEqual(OpFlow.Drop.CityMap, OpFlow.SoloDrop(c, 77, out _), "with op 1 taken and no op in progress, Drop in opens the map");
            Assert.IsNull(c.Save.Validate(RulesProfile.Default));
        }

        [Test] public void ADeathInFirstLight_LosesOp1_BackToItsStart_OnTheCityMap()
        {
            var c = Fresh(); OpFlow.SoloDrop(c, 77, out var s); c.BeginRaid(5); int deaths = c.Save.Records.Deaths;
            Assert.AreEqual(OpAfter.CityMap, OpFlow.Lost(c, s), "GDD-D158: a lost op's report routes to the city map");
            Assert.AreEqual(deaths + 1, c.Save.Records.Deaths); Assert.IsFalse(c.Save.InRaid);
            Assert.IsTrue(c.Progress.InOp); Assert.AreEqual(0, c.Progress.Step); Assert.IsFalse(c.Progress.IsDone(1));
        }

        // ---- a route step by step, rest stops and death

        [Test] public void Op2_PlaysItsRoute_StepByStep_WithRestStops()
        {
            var c = AfterFirstLight();
            Assert.IsNull(c.StartOp(2, 77));
            Assert.AreEqual(OpFlow.Drop.Raid, OpFlow.SoloDrop(c, 77, out var s));
            Assert.AreEqual(StepKind.Convoy, s.Kind); Assert.AreEqual(2, s.Alert);
            Assert.AreEqual(OpAfter.RestStop, PlayAndExtract(c, 30, 70));
            Assert.AreEqual(1, c.Progress.Step); Assert.AreEqual(1, c.Progress.Checkpoint, "reaching the Chapel writes the checkpoint");
            Assert.AreEqual(OpFlow.Drop.RestStop, OpFlow.SoloDrop(c, 77, out _));
            Assert.IsNull(c.LeaveRestStop());
            Assert.AreEqual(OpFlow.Drop.Raid, OpFlow.SoloDrop(c, 77, out s)); Assert.AreEqual(StepKind.Strike, s.Kind);
            Assert.AreEqual(OpAfter.RestStop, PlayAndExtract(c, 30, 60));
            Assert.IsNull(c.LeaveRestStop());
            Assert.AreEqual(OpAfter.CityMap, PlayAndExtract(c, 30, 50), "the uplink raid takes the node");
            Assert.IsTrue(c.Progress.IsDone(2)); Assert.IsFalse(c.Progress.InOp);
        }

        [Test] public void DeathMidOp_LosesTheOp_BackToItsStart_AtFullArmour()
        {
            var c = AfterFirstLight(); c.StartOp(2, 77);
            PlayAndExtract(c, 30, 70);                                   // Convoy done, Chapel reached at 70 armour
            Assert.IsNull(c.LeaveRestStop());
            Assert.AreEqual(OpFlow.Drop.Raid, OpFlow.SoloDrop(c, 77, out var s)); Assert.AreEqual(2, s.Step);
            c.BeginRaid(9); int bank = c.Save.Bank;
            int run = c.Progress.Run;
            Assert.AreEqual(OpAfter.CityMap, OpFlow.Lost(c, s));
            Assert.IsTrue(c.Progress.InOp, "the op stays chosen"); Assert.AreEqual(0, c.Progress.Step, "GDD-D158: a lost mission loses the op");
            Assert.AreEqual(0, c.Progress.Checkpoint); Assert.AreEqual(c.MaxArmorNow(), c.Progress.CarriedArmor, "full armour");
            Assert.AreEqual(run + 1, c.Progress.Run, "a new run");
            Assert.IsTrue(c.Progress.StepPaid(2, 0), "paid steps stay paid");
            Assert.AreEqual(bank, c.Save.Bank, "banked scrap stays"); Assert.IsTrue(c.Progress.IsDone(1), "nothing relocks");
            Assert.AreEqual(OpFlow.Drop.Raid, OpFlow.SoloDrop(c, 77, out var again), "Drop in after the loss plays the op's first mission");
            Assert.AreEqual(0, again.Step);
            Assert.IsNull(c.Save.Validate(RulesProfile.Default));
        }

        [Test] public void ADeathBeforeAnyRestStop_ResumesAtTheOpsStart()
        {
            var c = AfterFirstLight(); c.StartOp(2, 77);
            OpFlow.SoloDrop(c, 77, out var s); c.BeginRaid(9);
            OpFlow.Lost(c, s);                                           // the Convoy lost (a dead pilot or a destroyed truck: no truck resumes)
            Assert.AreEqual(0, c.Progress.Step); Assert.AreEqual(c.MaxArmorNow(), c.Progress.CarriedArmor);
        }

        [Test] public void QuittingAtARestStop_SavesThere_AndResumesThere()
        {
            var dir = Path.Combine(Path.GetTempPath(), "hl-opflow-" + Guid.NewGuid().ToString("N"));
            try
            {
                var c = AfterFirstLight(); c.StartOp(2, 77);
                PlayAndExtract(c, 30, 70);
                Assert.IsNull(c.QuitAtRestStop());
                var store = new HlSaveStore(dir);                         // a temp folder: never kr0's save
                Assert.IsTrue(store.Write(c.Save));
                StringAssert.StartsWith(Path.GetTempPath(), store.Path);
                var back = new Campaign(store.Load());
                Assert.IsNotNull(back.Save, store.LastError);
                Assert.IsTrue(back.Progress.InOp); Assert.AreEqual(2, back.Progress.Op); Assert.AreEqual(1, back.Progress.Step); Assert.AreEqual(1, back.Progress.Checkpoint);
                Assert.AreEqual(70, back.Progress.CarriedArmor);
                Assert.AreEqual(OpFlow.Drop.RestStop, OpFlow.SoloDrop(back, 77, out _));
            }
            finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        }

        // ---- resume code only (kr0 2026-11-18): the op, checkpoint and armour travel in the code (code v5's op block)

        static Campaign ViaCode(Campaign c)
        {
            var code = CampaignCode.Encode(c.Save);
            Assert.IsNull(CampaignCode.Decode(code, RulesProfile.Default, out var save), code);
            return new Campaign(save);
        }

        [Test] public void TheResumeCode_CarriesAnOpAtItsRestStop_AndResumesThere()
        {
            var c = AfterFirstLight(); c.StartOp(2, 77);
            PlayAndExtract(c, 30, 70);                                    // the Chapel, 70 armour, checkpoint written
            c.QuitAtRestStop();
            var back = ViaCode(c);
            Assert.IsTrue(back.Progress.InOp); Assert.AreEqual(2, back.Progress.Op); Assert.AreEqual(1, back.Progress.Step); Assert.AreEqual(1, back.Progress.Checkpoint);
            Assert.AreEqual(70, back.Progress.CarriedArmor); Assert.AreEqual(70, back.Progress.CheckpointArmor);
            Assert.AreEqual(c.Progress.OpSeed, back.Progress.OpSeed, "the op's raids are the same raids");
            Assert.IsTrue(back.Progress.StepPaid(2, 0), "the paid Convoy stays paid");
            Assert.AreEqual(c.Save.Bank, back.Save.Bank);
            Assert.AreEqual(OpFlow.Drop.RestStop, OpFlow.SoloDrop(back, 77, out _));
        }

        [Test] public void TheResumeCode_CarriesAnOpBetweenStops_AndADeathStillLosesTheOp()
        {
            var c = AfterFirstLight(); c.StartOp(2, 77);
            PlayAndExtract(c, 30, 70); c.LeaveRestStop();                 // past the Chapel, about to play the Strike
            var back = ViaCode(c);
            Assert.AreEqual(2, back.Progress.Step); Assert.AreEqual(1, back.Progress.Checkpoint); Assert.AreEqual(70, back.Progress.CheckpointArmor);
            Assert.AreEqual(OpFlow.Drop.Raid, OpFlow.SoloDrop(back, 77, out var s)); Assert.AreEqual(StepKind.Strike, s.Kind);
            Assert.AreEqual(OpFlow.RaidSeed(c.Progress.OpSeed, 2), OpFlow.SeedFor(back, s, 1, null), "the same step seed after the round trip");
            back.BeginRaid(9, s.OpId, s.Step); OpFlow.Lost(back, s);
            Assert.AreEqual(0, back.Progress.Step, "the death loses the op"); Assert.AreEqual(back.MaxArmorNow(), back.Progress.CarriedArmor);
        }

        [Test] public void TheResumeCode_CarriesTheOpsDoneAndUnlocked_AndASweep()
        {
            var c = AfterFirstLight();
            var back = ViaCode(c);
            Assert.IsTrue(back.Progress.IsDone(1)); Assert.IsTrue(back.Progress.IsUnlocked(2) && !back.Progress.IsUnlocked(3));
            Assert.AreEqual(OpFlow.Drop.CityMap, OpFlow.SoloDrop(back, 77, out _));
            Assert.IsNull(back.StartOp(1, 5)); Assert.IsTrue(back.Progress.Sweep, "a taken op replays as a Sweep after the round trip");
            Assert.IsTrue(ViaCode(back).Progress.Sweep);
        }

        [Test] public void OneOpAtATime()
        {
            var c = AfterFirstLight(); c.Progress.Take(2); c.StartOp(3, 77);
            Assert.IsNotNull(c.StartOp(2, 77), "another op needs the one in progress left first");
            Assert.IsNull(c.LeaveOp()); Assert.IsNull(c.StartOp(2, 77));
        }

        // ---- the raid a step builds

        [Test] public void DistrictPlayed_IsTheFoundryForTheFoundry_ElseTheUndercity()
        {
            foreach (var op in Ops.All) Assert.AreEqual(op.District == DistrictId.FoundryBelt ? DistrictId.FoundryBelt : DistrictId.Undercity, OpFlow.DistrictPlayed(op.District));
        }

        // ---- no stand-ins (kr0 2026-11-18, q-foundry-standin-pay): an op with a kind that is not built is not startable

        [Test] public void Op1AndOp2AreStartable_WhileTheOtherDistrictsAreNotBuilt()
        {
            Ops.ResetBuilt();
            var c = AfterFirstLight();
            Assert.IsTrue(c.Progress.IsUnlocked(2) && !c.Progress.IsUnlocked(3), "op 2 is open on the map, op 3 waits for it (GDD-D172) ...");
            c.Progress.Take(2);
            for (int id = 3; id <= Ops.Count; id++) Assert.IsFalse(Ops.Startable(id), "op " + id + "'s district is not built (GDD-D153 (1))");
            Assert.IsTrue(Ops.Startable(1) && Ops.Startable(2), "op 2 (Convoy, ?, Sabotage, ?, Uplink) is all built");
            var err = c.StartOp(3, 77);
            StringAssert.Contains("not built yet", err); Assert.IsFalse(c.Progress.InOp, "nothing started");
            Assert.AreEqual("not built yet (the Ministry Core district)", OpFlow.NotBuiltLine(3)); Assert.IsNull(OpFlow.NotBuiltLine(1)); Assert.IsNull(OpFlow.NotBuiltLine(2));
            Assert.AreEqual("not built yet (the Glass Quarter district)", OpFlow.NotBuiltLine(4));
            StringAssert.Contains("districts", OpFlow.NextOpsLine);
        }

        [Test] public void AfterOp1_TheMapOpens_OnlyOp2Starts_AndSoloDropKeepsTheMap()
        {
            Ops.ResetBuilt();
            var c = Fresh(); ToOp1Uplink(c);
            Assert.AreEqual(OpAfter.CityMap, PlayAndExtract(c, 40, 80));
            Assert.IsTrue(c.Progress.IsDone(1)); Assert.IsFalse(c.Progress.InOp);
            for (int id = 3; id <= Ops.Count; id++) Assert.IsNotNull(c.StartOp(id, 5), "op " + id);
            Assert.AreEqual(OpFlow.Drop.CityMap, OpFlow.SoloDrop(c, 77, out var s)); Assert.IsFalse(s.IsOp);
            Assert.IsNull(c.StartOp(1, 5), "op 1 still starts as a Sweep"); Assert.IsTrue(c.Progress.Sweep);
            Assert.IsNull(c.Save.Validate(RulesProfile.Default));
        }

        [Test] public void FlippingAKindOn_OpensTheOpsThatNeedOnlyIt()
        {
            Ops.ResetBuilt();
            Ops.SetBuilt(StepKind.Strike, false); Assert.IsFalse(Ops.Startable(2), "op 2 needs Strike");
            Ops.SetBuilt(StepKind.Strike, true); Assert.IsTrue(Ops.Startable(2));
            Assert.IsFalse(Ops.Startable(3), "op 3's district is not built"); Assert.IsFalse(Ops.Startable(4), "nor op 4's");
            Ops.SetDistrictBuilt(DistrictId.MinistryCore, true); Assert.IsTrue(Ops.Startable(3), "building the Ministry Core district opens op 3");
        }

        [Test] public void ARoomStamp_OnAnUnbuiltKind_IsAFreeRaid()
        {
            Ops.ResetBuilt(); Ops.SetBuilt(StepKind.Strike, false);
            Assert.IsFalse(OpFlow.CheckRoomStamp(2, 2, (byte)StepKind.Strike, 2, 2, RulesProfile.Default).IsOp);
            Assert.IsTrue(OpFlow.CheckRoomStamp(1, 2, (byte)StepKind.Uplink, 1, 1, RulesProfile.Default).IsOp);
            Assert.IsTrue(OpFlow.CheckRoomStamp(1, 0, (byte)StepKind.FirstLight, 1, 1, RulesProfile.Default).IsOp, "kr0 2026-12-02: op 1 step 0 is First Light");
            Assert.IsFalse(OpFlow.CheckRoomStamp(1, 0, (byte)StepKind.Liberation, 1, 1, RulesProfile.Default).IsOp, "a plain Liberation is no longer op 1's first step");
            Assert.IsFalse(OpFlow.CheckRoomStamp(1, 0, (byte)StepKind.Uplink, 1, 1, RulesProfile.Default).IsOp, "op 1 step 0 is no Uplink raid any more");
        }

        [Test] public void AStepsRaidSeed_IsFixed_AndValid()
        {
            for (int op = 1; op < 50; op++)
                for (int step = 0; step < 6; step++)
                {
                    int s = OpFlow.RaidSeed(op * 977, step);
                    Assert.AreEqual(s, OpFlow.RaidSeed(op * 977, step)); Assert.IsTrue(SeedCode.IsValid(s));
                }
            Assert.AreNotEqual(OpFlow.RaidSeed(5, 0), OpFlow.RaidSeed(5, 2));
        }

        [Test] public void TheResult_NamesTheStep_AndCarriesTheArmour()
        {
            var raid = new Raid(3, 1); var m = raid.Mechs[0]; m.Scrap = 33; m.Armor = 41.5f; m.CrateItem = 0;
            var r = OpFlow.Result(raid, 0, Stamp(2, 2), true);
            Assert.AreEqual(33, r.Scrap); Assert.AreEqual(41.5f, r.ArmorEnd); Assert.AreEqual(2, r.OpId); Assert.AreEqual(2, r.OpStep);
            Assert.AreEqual(StepKind.Strike, r.Kind, "the step's own kind"); Assert.IsTrue(r.Present);
        }

        [Test] public void TheResult_CarriesTheBoardsTorn_ForALivingPilot_AndZeroForADeadOne()
        {
            var raid = new Raid(3, 1); raid.Stats.At(0, 1).Propaganda = 2; raid.Stats.At(0, 3).Propaganda = 1;
            Assert.AreEqual(3, OpFlow.Result(raid, 0, Stamp(1, 0), true).Propaganda, "QA-1: an op raid banks its torn boards (GDD-D135)");
            raid.Mechs[0].Dead = true;
            Assert.AreEqual(0, OpFlow.Result(raid, 0, Stamp(1, 0), true).Propaganda, "GDD-D136: a down pilot banks no tally, as CampaignExtensions.Advance");
        }

        // ---- co-op (campaign spec section 11)

        [Test] public void TheRoom_PlaysTheHostsStep_AndTheStepAfterARestStop()
        {
            var host = Fresh();
            Assert.AreEqual(Ops.FirstLight, OpFlow.RoomOp(host).OpId, "a host without op 1 opens the room on First Light");
            PlayAndExtract(host, 30, 90);
            Assert.AreEqual(2, OpFlow.RoomOp(host).Step, "at op 1's stop the room plays the Undercity's Uplink raid");
            Assert.IsNull(host.LeaveRestStop()); PlayAndExtract(host, 30, 90);
            Assert.IsFalse(OpFlow.RoomOp(host).IsOp, "op 1 taken and no op in progress: a climb room");
            host.StartOp(2, 77); PlayAndExtract(host, 30, 70);              // at the Chapel
            var room = OpFlow.RoomOp(host);
            Assert.AreEqual(2, room.OpId); Assert.AreEqual(2, room.Step); Assert.AreEqual(StepKind.Strike, room.Kind); Assert.AreEqual(2, room.Alert);
            OpFlow.JoinRoomOp(host, room, 77);
            Assert.AreEqual(2, host.Progress.Step, "the host moves on from its rest stop at the drop");
            Assert.IsTrue(OpFlow.OwnStep(host, room));
        }

        [Test] public void AFreshGuest_JoinsTheRoomsFirstLight_AndProgressesTogether()
        {
            var guest = Fresh(5); var room = Stamp(1, 0);
            OpFlow.JoinRoomOp(guest, room, 5);
            Assert.IsTrue(OpFlow.OwnStep(guest, room));
            guest.BeginRaid(5); int bank = guest.Save.Bank;
            Assert.AreEqual(OpAfter.RestStop, OpFlow.Extracted(guest, room, Res(room, 40, 60), true, out _));
            Assert.AreEqual(1, guest.Progress.Step, "on to op 1's stop with the room"); Assert.AreEqual(bank + 40, guest.Save.Bank, "full pay: it was the guest's own step too");
        }

        [Test] public void AGuestOutsideTheRoomsOp_BanksAtSweepPay_AndMovesNothing()
        {
            var guest = AfterFirstLight(); guest.Progress.Take(2); guest.StartOp(3, 7);   // the guest's own op is 3; the room plays op 2's Convoy
            var room = Stamp(2, 0);
            OpFlow.JoinRoomOp(guest, room, 7);
            Assert.AreEqual(3, guest.Progress.Op, "one op at a time: the guest's own op stays");
            guest.BeginRaid(7); int bank = guest.Save.Bank;
            OpFlow.Extracted(guest, room, Res(room, 100, 60), true, out var note);
            Assert.AreEqual(bank + (int)Math.Floor(100 * RulesProfile.Default.SweepPay + 0.5f), guest.Save.Bank, "Sweep pay outside the pilot's own step");
            Assert.AreEqual(3, guest.Progress.Op); Assert.AreEqual(0, guest.Progress.Step); Assert.IsNotNull(note);
        }

        [Test] public void AGuestsLoss_InAnotherPilotsOp_PassesLoseOpFalse()
        {
            var guest = AfterFirstLight(); guest.StartOp(2, 7);
            PlayAndExtract(guest, 30, 70); guest.LeaveRestStop();           // the guest's own op 2 stands at step 2, checkpoint 1
            var room = Stamp(3, 0);
            Assert.IsFalse(OpFlow.OwnStep(guest, room));
            guest.BeginRaid(7); int deaths = guest.Save.Records.Deaths;
            OpFlow.Lost(guest, room);
            Assert.AreEqual(deaths + 1, guest.Save.Records.Deaths, "the death counts");
            Assert.AreEqual(2, guest.Progress.Step, "LoseOp(false): the guest's own op does not move");
            Assert.IsFalse(guest.Save.InRaid);
        }

        [Test] public void AGuestsLoss_InLockstep_OnItsOwnStep_LosesItsOp()
        {
            var guest = AfterFirstLight(); guest.StartOp(2, 7);
            PlayAndExtract(guest, 30, 70); guest.LeaveRestStop();
            var room = Stamp(2, 2);
            Assert.IsTrue(OpFlow.OwnStep(guest, room));
            guest.BeginRaid(7); OpFlow.Lost(guest, room);
            Assert.AreEqual(0, guest.Progress.Step, "a team wipe on its own step: the op is lost (GDD-D158)"); Assert.AreEqual(0, guest.Progress.Checkpoint);
        }

        // A guest who paid op 2's raid steps on their own save, then left it at the second Chapel (step 3) while the room plays step 4.
        static Campaign GuestWhoPaidTheRoute()
        {
            var g = AfterFirstLight(); g.StartOp(2, 7);
            PlayAndExtract(g, 30, 70); g.LeaveRestStop();                   // Convoy paid, Chapel
            PlayAndExtract(g, 30, 60);                                      // Strike paid, at the second Chapel (step 3)
            return g;
        }

        [Test] public void UplinkNodeCredit_ForAPresentLivingGuest_WhoPaidTheRoute()
        {
            var guest = GuestWhoPaidTheRoute();
            var room = Stamp(2, Ops.Get(2).Route.Length - 1);
            Assert.IsFalse(OpFlow.OwnStep(guest, room), "the guest stands on step 3");
            guest.BeginRaid(7);
            OpFlow.Extracted(guest, room, Res(room, 50, 60), true, out var note);
            Assert.IsTrue(guest.Progress.IsDone(2)); StringAssert.Contains("UPLINK TAKEN", note);
            Assert.IsFalse(guest.Progress.InOp, "the guest's op 2 closes with its node");
            Assert.IsNull(guest.Save.Validate(RulesProfile.Default));
        }

        [Test] public void NoUplinkNodeCredit_WhenLocked_NotTheUplinkStep_OrTheRouteUnpaid()
        {
            var uplink = Stamp(2, Ops.Get(2).Route.Length - 1);
            var locked = Fresh(); locked.BeginRaid(7); int bank = locked.Save.Bank;   // op 2 is not open: op 1 not taken
            OpFlow.Extracted(locked, uplink, Res(uplink, 50, 60), true, out var note);
            Assert.IsFalse(locked.Progress.IsDone(2), "a fresh save can't be carried to a node");
            Assert.AreEqual(bank, locked.Save.Bank, "EX-3: an op not open on the pilot's map pays nothing"); Assert.IsFalse(locked.Save.InRaid);

            var strike = GuestWhoPaidTheRoute(); strike.BeginRaid(7); var s = Stamp(2, 2);
            OpFlow.Extracted(strike, s, Res(s, 50, 60), true, out _);
            Assert.IsFalse(strike.Progress.IsDone(2), "only the uplink raid takes the node");

            var taxi = AfterFirstLight(); taxi.BeginRaid(7);               // op 2 open, its route never played
            OpFlow.Extracted(taxi, uplink, Res(uplink, 50, 60), true, out _);
            Assert.IsFalse(taxi.Progress.IsDone(2), "EX-4: no node without the route's raid steps paid");
        }

        [Test] public void AGuestBehindInTheSameOp_DoesNotTakeTheNode()
        {
            var guest = AfterFirstLight(); guest.StartOp(2, 7);            // the guest is at op 2's start; the room plays op 2's uplink
            var room = Stamp(2, Ops.Get(2).Route.Length - 1);
            guest.BeginRaid(7);
            OpFlow.Extracted(guest, room, Res(room, 50, 60), true, out _);
            Assert.IsFalse(guest.Progress.IsDone(2)); Assert.IsTrue(guest.Progress.InOp); Assert.AreEqual(0, guest.Progress.Step);
            Assert.IsNull(guest.Save.Validate(RulesProfile.Default));
        }

        // ---- the team's win moves every pilot on (kr0 2026-11-18, q-foundry-node-down; reverses EX-2 and review M8)

        [Test] public void ADownedPilot_OnTheirOwnUplinkStep_TakesTheNode_ButBanksNothing()
        {
            var c = Fresh(); ToOp1Uplink(c); OpFlow.SoloDrop(c, 77, out var s); c.BeginRaid(5); int bank = c.Save.Bank;   // GDD-D210: op 1's Uplink step
            var res = Res(s, 100, 0); res.CrateItem = 3;
            Assert.AreEqual(OpAfter.CityMap, OpFlow.Extracted(c, s, res, false, out var note));
            Assert.IsTrue(c.Progress.IsDone(1), "the team extracted: the node is this pilot's too"); Assert.IsFalse(c.Progress.InOp);
            Assert.AreEqual(bank, c.Save.Bank, "died in the raid: none of its scrap"); Assert.IsFalse(c.Save.InRaid);
            Assert.IsFalse(c.Progress.CrateBanked(1), "nor its crate item");
            StringAssert.Contains("bank nothing", note);
            Assert.IsNull(c.Save.Validate(RulesProfile.Default));
        }

        [Test] public void ADownedPilot_OnAnEarlierStep_AdvancesAndBanksNothing()
        {
            var c = AfterFirstLight(); c.StartOp(2, 77); OpFlow.SoloDrop(c, 77, out var s); c.BeginRaid(5); int bank = c.Save.Bank;
            OpFlow.Extracted(c, s, Res(s, 40, 0), false, out _);
            Assert.AreEqual(1, c.Progress.Step, "the team's extract carries a downed pilot through a raid step");
            Assert.AreEqual(bank, c.Save.Bank); Assert.GreaterOrEqual(c.Progress.CarriedArmor, 1, "they come back with at least 1 armour");
            Assert.IsNull(c.Save.Validate(RulesProfile.Default));
        }

        [Test] public void ADownedGuest_WhoPaidTheRoute_TakesTheNode_ButNeverWithoutIt()
        {
            var uplink = Stamp(2, Ops.Get(2).Route.Length - 1);
            var guest = GuestWhoPaidTheRoute(); guest.BeginRaid(7); int bank = guest.Save.Bank;
            OpFlow.Extracted(guest, uplink, Res(uplink, 50, 0), false, out _);
            Assert.IsTrue(guest.Progress.IsDone(2), "down at the extract, route paid on their own save"); Assert.AreEqual(bank, guest.Save.Bank);
            var taxi = AfterFirstLight(); taxi.BeginRaid(7);
            OpFlow.Extracted(taxi, uplink, Res(uplink, 50, 0), false, out _);
            Assert.IsFalse(taxi.Progress.IsDone(2), "EX-4 still holds for a downed guest");
        }

        [Test] public void AnAbsentPilot_BanksNothing_AndTakesNoNode()
        {
            var c = Fresh(); OpFlow.SoloDrop(c, 77, out var s); c.BeginRaid(5); int bank = c.Save.Bank;
            OpFlow.Extracted(c, s, Res(s, 100, 50, present: false), true, out _);
            Assert.AreEqual(bank, c.Save.Bank); Assert.IsFalse(c.Progress.IsDone(1));
        }

        // ---- co-op armour (EX-1), seeds (EX-6), the room's stamp (EX-8), the crash (EX-7)

        [Test] public void ACoopRaid_NeverRefillsArmour()
        {
            Assert.AreEqual(10f, OpFlow.CoopArmorEnd(30, 20, 80), "started at 30 carried, took 20");
            Assert.AreEqual(0f, OpFlow.CoopArmorEnd(30, 45, 55));
            Assert.AreEqual(25f, OpFlow.CoopArmorEnd(90, 10, 25), "never above what the mech ended with");
        }

        [Test] public void OpRaidSeeds_AreTheSteps_AndATypedSeedOnlyPlaysASweep()
        {
            var c = AfterFirstLight(); c.StartOp(2, 77);
            var s = Stamp(2, 0);
            int want = OpFlow.RaidSeed(c.Progress.OpSeed, 0);
            Assert.AreEqual(want, OpFlow.SeedFor(c, s, 5, null)); Assert.AreEqual(want, OpFlow.SeedFor(c, s, 6, 4242), "a typed seed does not pick a first run's raid");
            c.LeaveOp(); c.Progress.Take(2); c.StartOp(2, 77);
            Assert.IsTrue(c.Progress.Sweep);
            Assert.AreEqual(4242, OpFlow.SeedFor(c, s, 6, 4242), "a Sweep may play a typed seed");
            var fresh = Fresh(9); var fl = Stamp(1, 0);
            int before = OpFlow.SeedFor(fresh, fl, 321, 4242);
            OpFlow.SoloDrop(fresh, 321, out _);
            Assert.AreEqual(321, fresh.Progress.SeedBase, "the roll, never the typed seed, is the seed base");
            Assert.AreEqual(before, OpFlow.RaidSeed(fresh.Progress.OpSeed, 0), "the preview before the op started is the raid it plays");
        }

        [Test] public void TheRoomsStamp_IsCheckedAgainstTheOpAndTheSetup()
        {
            var r = RulesProfile.Default;
            Assert.AreEqual(2, OpFlow.CheckRoomStamp(2, 2, (byte)StepKind.Strike, 2, 2, r).OpId);
            Assert.IsFalse(OpFlow.CheckRoomStamp(2, 2, (byte)StepKind.Strike, 1, 1, r).IsOp, "a wrong alert");
            Assert.IsFalse(OpFlow.CheckRoomStamp(2, 2, (byte)StepKind.Strike, 2, 1, r).IsOp, "the setup built another level");
            Assert.IsFalse(OpFlow.CheckRoomStamp(2, 1, (byte)StepKind.Unknown, 2, 2, r).IsOp, "an Unknown stop is no mission");
            Assert.IsFalse(OpFlow.CheckRoomStamp(2, 2, (byte)StepKind.Convoy, 2, 2, r).IsOp, "the wrong kind");
            Assert.IsFalse(OpFlow.CheckRoomStamp(9, 0, 0, 2, 2, r).IsOp); Assert.IsFalse(OpFlow.CheckRoomStamp(2, 7, 0, 2, 2, r).IsOp);
            Assert.AreEqual(4, OpFlow.CheckRoomStamp(3, 5, (byte)StepKind.Uplink, 4, 4, r).Alert, "op 3's Uplink after its second stop runs at the op's own alert");
            Assert.IsFalse(OpFlow.CheckRoomStamp(3, 5, (byte)StepKind.Uplink, 5, 5, r).IsOp, "no stop raises the alert (the Salvage yard is dropped, GDD-D153)");
        }

        [Test] public void ACrash_InAnotherPilotsOp_IsADeathThatMovesNothing()
        {
            var guest = AfterFirstLight(); guest.StartOp(2, 7);
            PlayAndExtract(guest, 30, 70); guest.LeaveRestStop();           // own op 2 at step 2, checkpoint 1
            guest.BeginRaid(7, 3, 0); int deaths = guest.Save.Records.Deaths;   // the room's op 3
            Assert.IsTrue(guest.ResolveInterrupted());
            Assert.AreEqual(2, guest.Progress.Step, "LoseOp(false)"); Assert.AreEqual(deaths + 1, guest.Save.Records.Deaths);
            guest.BeginRaid(7, 2, 2);                                       // its own step
            Assert.IsTrue(guest.ResolveInterrupted()); Assert.AreEqual(0, guest.Progress.Step, "its own step: the op is lost");
            var climb = AfterFirstLight(); climb.StartOp(2, 7); PlayAndExtract(climb, 30, 70); climb.LeaveRestStop();
            climb.Save.Level = 3; climb.BeginRaid(7, -1, 0);              // a dev climb raid
            Assert.IsTrue(climb.ResolveInterrupted());
            Assert.AreEqual(2, climb.Progress.Step, "a climb raid's crash leaves the op alone"); Assert.AreEqual(RulesProfile.Default.DeathResetLevel, climb.Save.Level);
        }

        [Test] public void TheClimbPath_StaysForARaidWithNoOp()
        {
            var c = Fresh(); c.Save.Level = 2; c.BeginRaid(7);
            OpFlow.Lost(c, OpStamp.None);
            Assert.AreEqual(RulesProfile.Default.DeathResetLevel, c.Save.Level);
        }

        // ---- the save's folder

        [Test] public void TheSaveFolder_IsNeverKr0sRealSave_UnlessARealSessionAsks()
        {
            string[] none = new string[0];
            Assert.AreEqual("/x/y", HlSaveStore.ResolveDir("/x/y", none, null, true, true, true), "a code override wins");
            Assert.AreEqual("/a/b", HlSaveStore.ResolveDir(null, new[] { "Unity", "-hlsavedir", "/a/b" }, "/env", false, false, false), "-hlsavedir");
            Assert.AreEqual("/env", HlSaveStore.ResolveDir(null, none, "/env", false, false, false), "HL_SAVE_DIR");
            var noSave = HlSaveStore.ResolveDir(null, new[] { "-hlnosave" }, null, false, false, false);
            Assert.IsNotNull(noSave); StringAssert.StartsWith(Path.GetTempPath(), noSave);
            var auto = HlSaveStore.ResolveDir(null, none, null, true, true, true);
            Assert.IsNotNull(auto, "an automated run ignores the Editor opt-in"); StringAssert.StartsWith(Path.GetTempPath(), auto);
            Assert.AreNotEqual(auto, HlSaveStore.ResolveDir(null, none, null, true, false, false), "a fresh folder each time");
            Assert.AreEqual(HlSaveStore.EditorSandbox, HlSaveStore.ResolveDir(null, none, null, false, true, false), "Editor play: the sandbox");
            Assert.IsNull(HlSaveStore.ResolveDir(null, none, null, false, true, true), "Editor play with kr0's opt-in: the real save");
            Assert.IsNull(HlSaveStore.ResolveDir(null, none, null, false, false, false), "a built player: the real save");
        }

        [Test] public void UnderTheTestRunner_TheGamesSave_IsNotTheRealOne()
        {
            var real = Path.Combine(Application.persistentDataPath, "hardlight");
            var dir = HlGame.SaveDir();
            Assert.IsNotNull(dir); Assert.AreNotEqual(real, dir);
            Assert.AreNotEqual(real, new HlSaveStore(dir).Dir);
            Assert.IsFalse(HlGame.PersistCampaign, "resume code only by default (kr0 2026-11-18, TDD-D40, plan 16.6)");
        }

        [Test] public void Backups_AreTimestamped_AndNeverOverwritten()
        {
            var dir = Path.Combine(Path.GetTempPath(), "hl-opflow-bak-" + Guid.NewGuid().ToString("N"));
            try
            {
                var store = new HlSaveStore(dir);
                var a = CampaignSave.NewCampaign(7); a.Bank = 111; Assert.IsTrue(store.Write(a)); Assert.IsTrue(store.Backup());
                var b = CampaignSave.NewCampaign(8); b.Bank = 222; Assert.IsTrue(store.Write(b)); Assert.IsTrue(store.Backup());
                var all = store.Backups();
                Assert.AreEqual(2, all.Length, "a second new campaign keeps the first backup");
                StringAssert.Contains("\"Bank\": 111", File.ReadAllText(all[0]) + File.ReadAllText(all[1]));
                StringAssert.Contains("\"Bank\": 222", File.ReadAllText(all[0]) + File.ReadAllText(all[1]));
                Assert.IsFalse(File.Exists(store.Path));
            }
            finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        }
    }
}
