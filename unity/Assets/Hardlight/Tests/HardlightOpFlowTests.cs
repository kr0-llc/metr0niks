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

        static Campaign AfterFirstLight() { var c = Fresh(); Assert.AreEqual(OpAfter.CityMap, PlayAndExtract(c, 40, 80)); return c; }

        // ---- First Light

        [Test] public void ANewSave_DropsIntoFirstLight_AtAlert1()
        {
            var c = Fresh();
            Assert.AreEqual(OpFlow.Drop.Raid, OpFlow.SoloDrop(c, 77, out var s));
            Assert.AreEqual(Ops.FirstLight, s.OpId); Assert.AreEqual(0, s.Step); Assert.AreEqual(StepKind.Uplink, s.Kind); Assert.AreEqual(1, s.Alert);
            Assert.IsTrue(c.Progress.InOp);
        }

        [Test] public void FirstLightExtract_OpensTheCityMap()
        {
            var c = Fresh(); int bank = c.Save.Bank;
            Assert.AreEqual(OpAfter.CityMap, PlayAndExtract(c, 40, 80));
            Assert.IsTrue(c.Progress.IsDone(1)); Assert.IsTrue(c.Progress.IsUnlocked(2) && c.Progress.IsUnlocked(3)); Assert.IsFalse(c.Progress.IsUnlocked(4));
            Assert.IsFalse(c.Progress.InOp); Assert.AreEqual(bank + 40, c.Save.Bank, "a first run pays in full");
            Assert.AreEqual(OpFlow.Drop.CityMap, OpFlow.SoloDrop(c, 77, out _), "with op 1 taken and no op in progress, Drop in opens the map");
            Assert.IsNull(c.Save.Validate(RulesProfile.Default));
        }

        [Test] public void ADeathInFirstLight_StaysInOp1_AtItsStart()
        {
            var c = Fresh(); OpFlow.SoloDrop(c, 77, out var s); c.BeginRaid(5); int deaths = c.Save.Records.Deaths;
            Assert.AreEqual(OpAfter.Garage, OpFlow.Lost(c, s));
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
            Assert.AreEqual(1, c.Progress.Step); Assert.AreEqual(1, c.Progress.Checkpoint, "reaching the Safehouse writes the checkpoint");
            Assert.AreEqual(OpFlow.Drop.RestStop, OpFlow.SoloDrop(c, 77, out _));
            Assert.IsNull(c.LeaveRestStop());
            Assert.AreEqual(OpFlow.Drop.Raid, OpFlow.SoloDrop(c, 77, out s)); Assert.AreEqual(StepKind.Strike, s.Kind);
            Assert.AreEqual(OpAfter.RestStop, PlayAndExtract(c, 30, 60));
            Assert.IsNull(c.LeaveRestStop());
            Assert.AreEqual(OpAfter.CityMap, PlayAndExtract(c, 30, 50), "the uplink raid takes the node");
            Assert.IsTrue(c.Progress.IsDone(2)); Assert.IsFalse(c.Progress.InOp);
        }

        [Test] public void DeathMidOp_ResumesAtTheCheckpoint_WithItsArmour()
        {
            var c = AfterFirstLight(); c.StartOp(2, 77);
            PlayAndExtract(c, 30, 70);                                   // Convoy done, Safehouse reached at 70 armour
            Assert.IsNull(c.LeaveRestStop());
            Assert.AreEqual(OpFlow.Drop.Raid, OpFlow.SoloDrop(c, 77, out var s)); Assert.AreEqual(2, s.Step);
            c.BeginRaid(9); int bank = c.Save.Bank;
            OpFlow.Lost(c, s);
            Assert.AreEqual(1, c.Progress.Step, "back at the Safehouse"); Assert.AreEqual(70, c.Progress.CarriedArmor);
            Assert.AreEqual(bank, c.Save.Bank, "banked scrap stays"); Assert.IsTrue(c.Progress.IsDone(1), "nothing relocks");
            Assert.AreEqual(OpFlow.Drop.RestStop, OpFlow.SoloDrop(c, 77, out _), "Drop in after the death stands at the rest stop");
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

        [Test] public void OneOpAtATime()
        {
            var c = AfterFirstLight(); c.StartOp(2, 77);
            Assert.IsNotNull(c.StartOp(3, 77), "another op needs the one in progress left first");
            Assert.IsNull(c.LeaveOp()); Assert.IsNull(c.StartOp(3, 77));
        }

        // ---- the raid a step builds

        [Test] public void UnbuiltKinds_PlayAsUplinkRaids_InTheUndercity_WithANote()
        {
            Assert.AreEqual(StepKind.Uplink, OpFlow.PlayedAs(StepKind.Convoy)); Assert.AreEqual(StepKind.Uplink, OpFlow.PlayedAs(StepKind.Strike));
            Assert.AreEqual(DistrictId.Undercity, OpFlow.DistrictPlayed(DistrictId.FoundryBelt));
            Assert.IsNull(OpFlow.StandInNote(StepKind.Uplink, DistrictId.Undercity), "First Light plays as itself");
            var n = OpFlow.StandInNote(StepKind.Convoy, DistrictId.FoundryBelt);
            StringAssert.Contains("Convoy", n); StringAssert.Contains("Uplink", n); StringAssert.Contains("Undercity", n); StringAssert.Contains("Foundry Belt", n);
            StringAssert.Contains("Foundry Belt", OpFlow.StandInNote(StepKind.Uplink, DistrictId.FoundryBelt));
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
            Assert.AreEqual(StepKind.Strike, r.Kind, "the step's own kind, never the stand-in"); Assert.IsTrue(r.Present);
        }

        // ---- co-op (campaign spec section 11)

        [Test] public void TheRoom_PlaysTheHostsStep_AndTheStepAfterARestStop()
        {
            var host = Fresh();
            Assert.AreEqual(Ops.FirstLight, OpFlow.RoomOp(host).OpId, "a host without op 1 opens the room on First Light");
            PlayAndExtract(host, 30, 90);
            Assert.IsFalse(OpFlow.RoomOp(host).IsOp, "op 1 taken and no op in progress: a climb room");
            host.StartOp(2, 77); PlayAndExtract(host, 30, 70);              // at the Safehouse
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
            Assert.AreEqual(OpAfter.CityMap, OpFlow.Extracted(guest, room, Res(room, 40, 60), true, out _));
            Assert.IsTrue(guest.Progress.IsDone(1)); Assert.AreEqual(bank + 40, guest.Save.Bank, "full pay: it was the guest's own step too");
        }

        [Test] public void AGuestOutsideTheRoomsOp_BanksAtSweepPay_AndMovesNothing()
        {
            var guest = AfterFirstLight(); guest.StartOp(3, 7);              // the guest's own op is 3; the room plays op 2's Convoy
            var room = Stamp(2, 0);
            OpFlow.JoinRoomOp(guest, room, 7);
            Assert.AreEqual(3, guest.Progress.Op, "one op at a time: the guest's own op stays");
            guest.BeginRaid(7); int bank = guest.Save.Bank;
            OpFlow.Extracted(guest, room, Res(room, 100, 60), true, out var note);
            Assert.AreEqual(bank + (int)Math.Floor(100 * RulesProfile.Default.SweepPay + 0.5f), guest.Save.Bank);
            Assert.AreEqual(3, guest.Progress.Op); Assert.AreEqual(0, guest.Progress.Step); Assert.IsNotNull(note);
        }

        [Test] public void AGuestsLoss_InAnotherPilotsOp_PassesLoseRaidFalse()
        {
            var guest = AfterFirstLight(); guest.StartOp(2, 7);
            PlayAndExtract(guest, 30, 70); guest.LeaveRestStop();           // the guest's own op 2 stands at step 2, checkpoint 1
            var room = Stamp(3, 0);
            Assert.IsFalse(OpFlow.OwnStep(guest, room));
            guest.BeginRaid(7); int deaths = guest.Save.Records.Deaths;
            OpFlow.Lost(guest, room);
            Assert.AreEqual(deaths + 1, guest.Save.Records.Deaths, "the death counts");
            Assert.AreEqual(2, guest.Progress.Step, "LoseRaid(false): the guest's own op does not move");
            Assert.IsFalse(guest.Save.InRaid);
        }

        [Test] public void AGuestsLoss_InLockstep_ResumesItsOwnCheckpoint()
        {
            var guest = AfterFirstLight(); guest.StartOp(2, 7);
            PlayAndExtract(guest, 30, 70); guest.LeaveRestStop();
            var room = Stamp(2, 2);
            Assert.IsTrue(OpFlow.OwnStep(guest, room));
            guest.BeginRaid(7); OpFlow.Lost(guest, room);
            Assert.AreEqual(1, guest.Progress.Step, "a team wipe: the op resumes at the last rest stop");
        }

        [Test] public void UplinkNodeCredit_ForAPresentLivingGuest_WhenTheDistrictIsOpenOnTheirMap()
        {
            var guest = AfterFirstLight();                                 // op 2 open, not in it
            var room = Stamp(2, Ops.Get(2).Route.Length - 1);
            guest.BeginRaid(7);
            OpFlow.Extracted(guest, room, Res(room, 50, 60), true, out var note);
            Assert.IsTrue(guest.Progress.IsDone(2)); StringAssert.Contains("uplink node", note);
            Assert.IsNull(guest.Save.Validate(RulesProfile.Default));
        }

        [Test] public void NoUplinkNodeCredit_WhenLocked_Dead_OrNotTheUplinkStep()
        {
            var locked = Fresh(); locked.BeginRaid(7);                     // op 2 is not open: op 1 not taken
            var uplink = Stamp(2, Ops.Get(2).Route.Length - 1);
            OpFlow.Extracted(locked, uplink, Res(uplink, 50, 60), true, out _);
            Assert.IsFalse(locked.Progress.IsDone(2), "a fresh save can't be carried to a node");

            var dead = AfterFirstLight(); dead.BeginRaid(7);
            OpFlow.Extracted(dead, uplink, Res(uplink, 50, 0), false, out _);
            Assert.IsFalse(dead.Progress.IsDone(2), "not alive");

            var strike = AfterFirstLight(); strike.BeginRaid(7); var s = Stamp(2, 2);
            OpFlow.Extracted(strike, s, Res(s, 50, 60), true, out _);
            Assert.IsFalse(strike.Progress.IsDone(2), "only the uplink raid takes the node");
        }

        [Test] public void AGuestBehindInTheSameOp_TakesTheNode_AndItsOpCloses()
        {
            var guest = AfterFirstLight(); guest.StartOp(2, 7);            // the guest is at op 2's start; the room plays op 2's uplink
            var room = Stamp(2, Ops.Get(2).Route.Length - 1);
            guest.BeginRaid(7);
            OpFlow.Extracted(guest, room, Res(room, 50, 60), true, out _);
            Assert.IsTrue(guest.Progress.IsDone(2)); Assert.IsFalse(guest.Progress.InOp);
            Assert.IsNull(guest.Save.Validate(RulesProfile.Default));
        }

        [Test] public void TheClimbPath_StaysForARaidWithNoOp()
        {
            var c = Fresh(); c.Save.Level = 2; c.BeginRaid(7);
            OpFlow.Lost(c, OpStamp.None);
            Assert.AreEqual(RulesProfile.Default.DeathResetLevel, c.Save.Level);
        }

        // ---- the save's folder

        [Test] public void TheSave_GoesToATempFolder_InAutomatedRuns()
        {
            Assert.AreEqual("/x/y", HlGame.SaveDirFor("/x/y", true));
            var auto = HlGame.SaveDirFor(null, true);
            Assert.IsNotNull(auto); StringAssert.StartsWith(Path.GetTempPath(), auto);
            Assert.AreNotEqual(auto, HlGame.SaveDirFor(null, true), "a fresh folder each time");
            Assert.IsNull(HlGame.SaveDirFor(null, false), "a real run uses persistentDataPath/hardlight");
            Assert.IsTrue(HlGame.PersistCampaign, "campaign saves are on by default (TDD-D40, plan 16.6)");
        }
    }
}
