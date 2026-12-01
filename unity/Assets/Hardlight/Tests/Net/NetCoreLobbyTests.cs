using System;
using System.Collections.Generic;
using Hardlight.Netplay;
using Hardlight.Sim;
using NUnit.Framework;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // Split from NetCoreTests (kr0 2026-12-01: faster tests): one topic per class so utest can run them on parallel shards.
    // The rig and the shared helpers are in NetCoreTestBase.
    public class NetCoreLobbyTests : NetCoreTestBase
    {
        // ---- messages and buffers

        [Test]
        public void Messages_PilotInputAndSetupRoundTrip()
        {
            var inp = PilotInput.Make(0.5f, -1f, 12.5f, 3f, -7.25f, PilotInput.Fire | PilotInput.Dash).WithPower(Power.Blackout, 10, 2, 30);
            var back = new R(new W(MsgKind.Input).Input(inp).Done()); Assert.AreEqual(MsgKind.Input, back.Kind); Assert.AreEqual(inp, back.Input());
            var lo = Loadout.Starter(); lo.Fitted[(int)Parts.Get("cryo").Slot] = "cryo"; lo.Wear["cryo"] = 0.25f; lo.Mk["cryo"] = 2;
            var s = new RaidSetup { Seed = 4242, DistrictSeed = HlTune.Seed, Level = 3, Players = 2, Plan = LevelPlan.For(4242, 3), Loadouts = new[] { Loadout.Starter(), lo } };
            var s2 = new R(new W(MsgKind.Start).Setup(s).Done()).Setup();
            Assert.AreEqual(3, s2.Level); Assert.AreEqual(s.Plan.Condition, s2.Plan.Condition); Assert.AreEqual(s.Plan.Twist, s2.Plan.Twist);
            Assert.AreEqual(lo.Hash(), s2.Loadouts[1].Hash(), "loadout survives the wire");
        }

        [Test]
        public void FrameBuffer_KeepsOrderIgnoresDuplicatesAndFlagsAGap()
        {
            var b = new FrameBuffer(); var f = new PilotInput[1];
            Assert.IsTrue(b.Push(0, f)); Assert.IsTrue(b.Push(1, f)); Assert.IsTrue(b.Push(1, f), "a duplicate is ignored");
            Assert.AreEqual(2, b.Count);
            Assert.IsFalse(b.Push(5, f)); Assert.IsTrue(b.Gap);
        }

        [Test]
        public void LateRule_RepeatsTheHeldInputWithoutANewPower()
        {
            var inp = PilotInput.Make(1, 0, 5, 1, 5, PilotInput.Fire).WithPower(Power.Blackout, 1, 1, 1);
            var rep = LateRule.Repeat(inp);
            Assert.AreEqual(inp.MoveX, rep.MoveX); Assert.AreEqual(inp.Buttons, rep.Buttons); Assert.AreEqual(0, rep.Power);
        }

        [Test]
        public void InputDelay_FollowsTheRoundTripWithinFourToTwelveTicks()
        {
            var h = new NetHost(new LoopbackNet(() => 0).Host(), () => 0);
            Assert.AreEqual(4, h.DelayFor(17)); Assert.AreEqual(4, h.DelayFor(0));
            Assert.AreEqual(7, h.DelayFor(83)); Assert.AreEqual(12, h.DelayFor(900));
        }

        // ---- the lobby

        [Test]
        public void Lobby_GuestIsWelcomedAndSeenByBoth()
        {
            var rig = new Rig(); var c = rig.Add();
            rig.Run(1.0);
            Assert.IsTrue(c.Welcomed); Assert.AreEqual(1, c.LocalSlot);
            Assert.AreEqual(2, rig.Host.Pilots.Count); Assert.AreEqual(2, c.Pilots.Count);
            Assert.AreEqual("Host", c.Pilots[0].Name);
        }

        [Test]
        public void Lobby_RaidLevelIsTheHostsPickCappedAtTheLowestHighest()
        {
            var rig = new Rig(); rig.Host.SetLocal("Host", 5, 5, null); rig.Host.SetLevel(5);
            rig.Add(highest: 2); rig.Run(1.0);
            Assert.AreEqual(2, rig.Host.EffectiveLevel, "a high host does not drag a low friend up");
            rig.Host.SetLevel(1); Assert.AreEqual(1, rig.Host.EffectiveLevel, "the host can pick lower");
        }

        // ---- Foundry slice 6a: the room's op rides at the end of the Lobby message (review M4/M7)

        [Test]
        public void Lobby_TheRoomsOpReachesTheGuest_AndSetsTheRaidLevel()
        {
            var rig = new Rig(); var c = rig.Add(highest: 1);
            rig.Host.SetOp(2, 2, (byte)StepKind.Strike, 2); rig.Run(1.5);
            Assert.AreEqual(2, c.HostOpId); Assert.AreEqual(2, c.HostOpStep); Assert.AreEqual((byte)StepKind.Strike, c.HostOpKind); Assert.AreEqual(2, c.HostOpAlert);
            Assert.AreEqual(2, rig.Host.EffectiveLevel, "an op room plays the host's op alert, not capped by a guest's Highest");
            Assert.AreEqual(2, c.EffectiveLevelShown);
            rig.Host.SetOp(0, 3, 1, 4); rig.Run(1.5);
            Assert.AreEqual(0, c.HostOpId, "no op: the climb room"); Assert.AreEqual(0, rig.Host.OpAlert);
            Assert.AreEqual(1, rig.Host.EffectiveLevel, "back to the climb level, capped at the lowest Highest");
            rig.Host.SetOp(6, 0, (byte)StepKind.Strike, 9);
            Assert.AreEqual(RulesProfile.Default.MaxLevel, rig.Host.EffectiveLevel, "clamped to the max level");
        }

        // ---- TDD-D50 (c): a dev pilot makes a dev room (PilotSet's trailing dev byte, the Lobby's trailing mask, Setup bit 16)

        [Test]
        public void DevByte_RidesPilotSet_ToTheHost()
        {
            var rig = new Rig(); var c = rig.Add(); rig.Run(0.5);
            Assert.IsFalse(rig.Host.Pilots[1].Dev, "a clean guest");
            c.SetDev(true); rig.Run(0.5);
            Assert.IsTrue(rig.Host.Pilots[1].Dev, "the guest's dev campaign reaches the host");
            c.SetDev(false); rig.Run(0.5);
            Assert.IsFalse(rig.Host.Pilots[1].Dev);
        }

        [Test]
        public void APilotSetWithoutTheDevByte_ReadsClean()
        {
            var rig = new Rig(); var c = rig.Add(); rig.Run(0.5);
            c.SetDev(true); rig.Run(0.5); Assert.IsTrue(rig.Host.Pilots[1].Dev);
            var old = new W(MsgKind.PilotSet).Str(c.Name).I(1).I(5).Bool(false).Str("Starter").Loadout(Loadout.Starter()).Done();   // the message before TDD-D50
            rig.Wires[c].Send(0, old); rig.Run(0.5);
            Assert.IsFalse(rig.Host.Pilots[1].Dev, "no trailing byte: a clean pilot");
        }

        [Test]
        public void DevMask_RidesTheLobby_ToEveryGuest()
        {
            var rig = new Rig(); var c = rig.Add(); rig.Run(0.5);
            rig.Host.SetLocalDev(true); rig.Run(1.5);
            Assert.AreEqual(1, rig.Host.DevMask());
            Assert.IsTrue(c.Pilots[0].Dev, "the host's card shows DEV on the guest"); Assert.IsFalse(c.Pilots[1].Dev);
            c.SetDev(true); rig.Run(1.5);
            Assert.AreEqual(3, rig.Host.DevMask()); Assert.IsTrue(c.Pilots[1].Dev, "the guest's own mark comes back in the mask");
            rig.Host.SetLocalDev(false); c.SetDev(false); rig.Run(1.5);
            Assert.AreEqual(0, rig.Host.DevMask()); Assert.IsFalse(c.Pilots[0].Dev); Assert.IsFalse(c.Pilots[1].Dev);
        }

        [Test]
        public void ALobbyWithoutTheDevMask_ReadsClean()
        {
            var rig = new Rig(); var c = rig.Add(); rig.Host.SetLocalDev(true); rig.Run(1.5);
            Assert.IsTrue(c.Pilots[0].Dev);
            var w = new W(MsgKind.Lobby).I(1).I(1).I(rig.Host.Seed).F(-1f).B(2);   // a Lobby from before TDD-D50: the op block, no mask
            foreach (var p in rig.Host.Pilots) w.I(p.Slot).Str(p.Name).I(p.Level).I(p.Highest).Bool(p.Ready).Bool(p.Connected).I(p.PingMs).Str(p.Summary).Str(p.Token == "host" ? "host" : "");
            w.I(0).I(0).B(0).I(0);
            rig.Wires[rig.Host].Send(rig.Wires[c].LocalId, w.Done());
            rig.T += 0.1; c.Pump();
            Assert.AreEqual(2, c.Pilots.Count); Assert.IsFalse(c.Pilots[0].Dev, "no mask: every pilot clean"); Assert.IsFalse(c.Pilots[1].Dev);
        }

        [Test]
        public void TheDevRoomBit_RoundTripsInTheSetup_AndLeavesTheOtherBits()
        {
            var s = new RaidSetup { Seed = 4242, DistrictSeed = HlTune.Seed, Level = 3, Players = 2, Plan = LevelPlan.For(4242, 3), Loadouts = new[] { Loadout.Starter(), Loadout.Starter() }, Rules = RulesProfile.WardenUplink, DevRoom = true };
            var back = new R(new W(MsgKind.Start).Setup(s).Done()).Setup();
            Assert.IsTrue(back.DevRoom); Assert.AreSame(RulesProfile.WardenUplink, back.Rules, "the Warden bit still reads");
            Assert.AreEqual(3, back.Level); Assert.AreEqual(s.Plan.Condition, back.Plan.Condition);
            s.DevRoom = false; back = new R(new W(MsgKind.Start).Setup(s).Done()).Setup();
            Assert.IsFalse(back.DevRoom); Assert.AreSame(RulesProfile.WardenUplink, back.Rules);
            s.Rules = null; s.DevRoom = true; back = new R(new W(MsgKind.Start).Setup(s).Done()).Setup();
            Assert.IsTrue(back.DevRoom); Assert.IsNull(back.Rules, "bit 16 is not the Warden bit");
            Assert.AreEqual(16, RaidSetup.DevRoomBit);
            Assert.AreEqual(0, RaidSetup.DevRoomBit & (RaidSetup.TuneBit | RaidSetup.MissionBit | RaidSetup.WardenBit | RaidSetup.SpecBit | 32), "a spare bit (32 is the retired Overtime bit)");
        }

        [Test]
        public void TheHost_SetsTheDevRoomBit_WhenAPilotIsDev()
        {
            var rig = new Rig(new NetConfig { Countdown = 0.2 }); var c = rig.Add(); rig.Run(0.5);
            c.SetDev(true); rig.Run(0.5);
            rig.StartRaid();
            Assert.IsTrue(rig.Host.Setup.DevRoom, "a dev guest makes a dev room");
            Assert.IsTrue(rig.SetupOf[c].DevRoom, "the guest reads it off the wire");
            rig.Run(4.0);
            AssertSameHashes(rig, rig.Host, c);   // no Sim field, no hash term: the raid itself is the same
        }

        [Test]
        public void ARoomWithNoDevPilot_IsNoDevRoom()
        {
            var rig = new Rig(new NetConfig { Countdown = 0.2 }); var c = rig.Add(); rig.Run(0.5);
            rig.StartRaid();
            Assert.IsFalse(rig.Host.Setup.DevRoom); Assert.IsFalse(rig.SetupOf[c].DevRoom);
        }

        [Test]
        public void ADevHost_MakesADevRoom()
        {
            var rig = new Rig(new NetConfig { Countdown = 0.2 }); var c = rig.Add(); rig.Host.SetLocalDev(true); rig.Run(0.5);
            rig.StartRaid();
            Assert.IsTrue(rig.Host.Setup.DevRoom); Assert.IsTrue(rig.SetupOf[c].DevRoom);
        }

        // TDD-D50 round 2 (exploit-hunter EX-1): a host's `tune` or `bosses warden` is a dev room, so neither pilot banks under the host's numbers
        [Test]
        public void AHostsDevTune_MakesADevRoom()
        {
            var tune = HlMoveTune.Default.With(m => m.MechScale = 0.5f);
            var rig = new Rig(new NetConfig { Countdown = 0.2 }); rig.Host.TuneSource = () => tune; var c = rig.Add(); rig.Run(0.5);
            rig.StartRaid();
            Assert.IsTrue(rig.Host.Setup.DevRoom, "the host's tune"); Assert.IsTrue(rig.SetupOf[c].DevRoom, "the guest reads it off the wire");
        }

        [Test]
        public void AHostsWardenSwitch_MakesADevRoom()
        {
            var rig = new Rig(new NetConfig { Countdown = 0.2 }); rig.Host.RulesSource = () => RulesProfile.WardenUplink; var c = rig.Add(); rig.Run(0.5);
            rig.StartRaid();
            Assert.IsTrue(rig.Host.Setup.DevRoom); Assert.IsTrue(rig.SetupOf[c].DevRoom);
        }

        [Test]
        public void TheDefaultTuneAndRules_AreNoDevRoom()
        {
            var rig = new Rig(new NetConfig { Countdown = 0.2 }); rig.Host.TuneSource = () => new HlMoveTune(); rig.Host.RulesSource = () => RulesProfile.Default; var c = rig.Add(); rig.Run(0.5);
            rig.StartRaid();
            Assert.IsFalse(rig.Host.Setup.DevRoom); Assert.IsFalse(rig.SetupOf[c].DevRoom);
            Assert.IsFalse(NetHost.DevSetup(null)); Assert.IsFalse(NetHost.DevSetup(new RaidSetup()));
            Assert.IsTrue(NetHost.DevSetup(new RaidSetup { Rules = RulesProfile.WardenUplink }));
            Assert.IsTrue(NetHost.DevSetup(new RaidSetup { Move = HlMoveTune.Default.With(m => m.GunRange = 100f) }));
        }

        // ---- GDD-D158 (protocol 32), EX-2: an op room plays at the highest meter among the pilots whose own op is the room's op; a climb room
        // at the host's climb clock. The meter rides as RaidSetup.CrackStart; PilotSet carries each pilot's op and meter.

        [Test]
        public void Setup_CarriesCrackStart_AndBuildsWithIt()
        {
            var s = new RaidSetup { Seed = 4242, DistrictSeed = HlTune.Seed, Level = 2, Players = 1, Loadouts = new[] { Loadout.Starter() }, CrackStart = 2800 };
            var back = new R(new W(MsgKind.Start).Setup(s).Done()).Setup();
            Assert.AreEqual(2800, back.CrackStart);
            Assert.IsNull(back.Rules, "the meter is not in the wire rules");
            Assert.IsFalse(NetHost.DevSetup(back), "a meter never makes a dev room");
            var r = back.Build();
            Assert.AreEqual(2800, r.Rules.CrackStart); Assert.AreEqual(2800, r.CrackdownStart);
            Assert.AreEqual(2800, back.NewLog().Rules.CrackStart, "the log builds the same raid");
            var plain = new RaidSetup { Seed = 1, Players = 1, Level = 1, Loadouts = new[] { Loadout.Starter() } };
            Assert.AreEqual(0, plain.CrackStart); Assert.IsNull(plain.RulesFor(), "no meter: the wire rules as they are");
        }

        [Test]
        public void Setup_ACrackStartOutOfRange_IsRefused()
        {
            var s = new RaidSetup { Seed = 1, DistrictSeed = HlTune.Seed, Level = 1, Players = 1, Loadouts = new[] { Loadout.Starter() }, CrackStart = CampaignSave.MaxCrack + 1 };
            Assert.Throws<System.IO.InvalidDataException>(() => new R(new W(MsgKind.Start).Setup(s).Done()).Setup());
            s.CrackStart = -1;
            Assert.Throws<System.IO.InvalidDataException>(() => new R(new W(MsgKind.Start).Setup(s).Done()).Setup());
        }

        // ---- GDD-D234 (protocol 117, kr0 2026-12-01 "whole op timer"): the host's op time banked so far rides the Setup, so the guest's
        // Alert Level panel shows the same op timer. A view input: no rule reads it, no hash takes it.

        [Test]
        public void Setup_CarriesTheOpTimer_IntoTheBuiltRaidsRules()
        {
            var s = new RaidSetup { Seed = 4242, DistrictSeed = HlTune.Seed, Level = 2, Players = 1, Loadouts = new[] { Loadout.Starter() }, OpTicks = 60 * 754 };
            var back = new R(new W(MsgKind.Start).Setup(s).Done()).Setup();
            Assert.AreEqual(60 * 754, back.OpTicks);
            Assert.IsFalse(NetHost.DevSetup(back), "an op timer never makes a dev room");
            Assert.AreEqual(60 * 754, back.Build().Rules.OpTicksStart); Assert.AreEqual(60 * 754, back.NewLog().Rules.OpTicksStart);
            Assert.AreEqual(0, back.Build().Rules.CrackStart, "the timer alone sets no meter");
        }

        [Test]
        public void Setup_AnOpTimerOutOfRange_IsRefused()
        {
            var s = new RaidSetup { Seed = 1, DistrictSeed = HlTune.Seed, Level = 1, Players = 1, Loadouts = new[] { Loadout.Starter() }, OpTicks = -1 };
            Assert.Throws<System.IO.InvalidDataException>(() => new R(new W(MsgKind.Start).Setup(s).Done()).Setup());
        }

        [Test]
        public void TheRoomsOpTimer_IsTheHosts_AndTheGuestReadsTheSame()
        {
            var rig = OpRoom(2, 0, 2, 0, out var c);
            rig.Host.OpTicks = 60 * 300;
            rig.StartRaid();
            Assert.AreEqual(60 * 300, rig.Host.Setup.OpTicks); Assert.AreEqual(60 * 300, rig.SetupOf[c].OpTicks, "the guest reads it off the wire");
            Assert.AreEqual(rig.Raids[rig.Host].Rules.OpTicksStart, rig.Raids[c].Rules.OpTicksStart, "both raids carry the same op timer");
            Assert.IsTrue(rig.RunUntil(() => rig.Raids[rig.Host].Tick >= 300 && rig.Raids[c].Tick >= 300, 20), "300 ticks on both");
            AssertSameHashes(rig, rig.Host, c, 3);
            Assert.AreEqual(0, rig.Desyncs, "the op timer is a view input: no desync");
        }

        [Test]
        public void AClimbRoom_SendsNoOpTimer()
        {
            var rig = new Rig(new NetConfig { Countdown = 0.2 });
            rig.Host.SetLocal("Host", 1, 5, Loadout.Starter()); var c = rig.Add(); c.SetLocal("Guest tok1", 1, 5, Loadout.Starter()); rig.Run(0.5);
            rig.Host.OpTicks = 999;
            rig.StartRaid();
            Assert.AreEqual(0, rig.SetupOf[c].OpTicks, "no op: the timer is the raid's own");
        }

        [Test]
        public void RoomCrack_IsTheHighestMeter_AmongThePilotsOfTheRoomsOp()
        {
            var rig = OpRoom(2, 1200, 2, 3100, out var c);
            Assert.AreEqual(3100, rig.Host.RoomCrack(), "the guest's meter is higher");
            rig.Host.SetLocalCrack(2, 4000); Assert.AreEqual(4000, rig.Host.RoomCrack());
            rig.StartRaid();
            Assert.AreEqual(4000, rig.Host.Setup.CrackStart); Assert.AreEqual(4000, rig.SetupOf[c].CrackStart, "the guest reads it off the wire");
        }

        [Test]
        public void RoomCrack_IgnoresAPilotFromAnotherOp()   // EX-2: a high meter from op 3 never starts op 2's room
        {
            var rig = OpRoom(2, 500, 3, 9000, out _);
            Assert.AreEqual(500, rig.Host.RoomCrack());
            rig.Host.SetLocalCrack(0, 0); Assert.AreEqual(0, rig.Host.RoomCrack(), "a host with no op in progress brings no meter either");
        }

        [Test]
        public void RoomCrack_IgnoresADisconnectedPilot()
        {
            var rig = OpRoom(2, 500, 2, 9000, out _);
            Assert.AreEqual(9000, rig.Host.RoomCrack());
            foreach (var p in rig.Host.Pilots) if (p.Slot != 0) p.Connected = false;
            Assert.AreEqual(500, rig.Host.RoomCrack());
        }

        [Test]
        public void RoomCrack_InAClimbRoom_IsTheHostsClimbClockAlone()   // a free raid: the guest's op meter never counts
        {
            var rig = new Rig(new NetConfig { Countdown = 0.2 });
            rig.Host.SetLocal("Host", 1, 5, Loadout.Starter(), -1, 700);
            var c = rig.Add(); c.SetLocal("Guest tok1", 1, 5, Loadout.Starter(), 2, 9000); rig.Run(0.5);
            Assert.AreEqual(0, rig.Host.OpId); Assert.AreEqual(700, rig.Host.RoomCrack());
        }

        [Test]
        public void APilotSetResend_UpdatesTheRoomsMeter()   // PushPilot after a mission: the new meter reaches the host on the next push
        {
            var rig = OpRoom(2, 400, 2, 600, out var c);
            Assert.AreEqual(600, rig.Host.RoomCrack());
            c.SetLocal("Guest tok1", 1, 5, Loadout.Starter(), 2, 2500); rig.Run(0.5);
            Assert.AreEqual(2500, rig.Host.RoomCrack(), "the guest's PilotSet carried its new meter");
            c.SetLocal("Guest tok1", 1, 5, Loadout.Starter(), 0, 0); rig.Run(0.5);
            Assert.AreEqual(400, rig.Host.RoomCrack(), "the guest left its op: its meter no longer counts");
        }

        [Test]
        public void TwoPilotsAtDifferentMeters_BuildTheRoomsMeter_AndHashAlike_Over600Ticks()
        {
            foreach (var (host, guest) in new[] { (2000, 500), (500, 2000) })
            {
                var rig = OpRoom(2, host, 2, guest, out var c);
                rig.StartRaid();
                Assert.AreEqual(2000, rig.Host.Setup.CrackStart); Assert.AreEqual(2000, rig.SetupOf[c].CrackStart, "both machines build at the room's meter");
                Assert.IsTrue(rig.RunUntil(() => rig.Raids[rig.Host].Tick >= 600 && rig.Raids[c].Tick >= 600, 20), "600 ticks on both");
                Assert.AreEqual(HlTune.CrackTierOf(2000), rig.Raids[rig.Host].CrackdownTier, "tier 3 from the start");
                Assert.AreEqual(rig.Raids[rig.Host].CrackdownStart, rig.Raids[c].CrackdownStart);
                AssertSameHashes(rig, rig.Host, c, 5);
                Assert.AreEqual(0, rig.Desyncs);
            }
        }

        [Test]
        public void Lobby_AMessageWithoutTheOpFields_ReadsAsNoOp()
        {
            var old = new R(new W(MsgKind.Lobby).I(1).Done()); old.I();
            Assert.IsFalse(old.More, "an older host's Lobby ends here");
            var now = new R(new W(MsgKind.Lobby).I(1).I(2).Done()); now.I();
            Assert.IsTrue(now.More); Assert.AreEqual(2, now.I()); Assert.IsFalse(now.More);
        }

        [Test]
        public void Start_AsksForTheOpFirst_SoTheSetupPlaysTheCurrentStep()
        {
            var rig = new Rig(new NetConfig { Countdown = 0.2 }); var c = rig.Add();
            rig.Host.SetOp(2, 0, (byte)StepKind.Convoy, 2); rig.Run(0.5);
            rig.Host.BeforeRaid = () => rig.Host.SetOp(5, 0, (byte)StepKind.Strike, 4);   // the host's op moved after the last Lobby
            rig.Host.SetReady(true); c.SetReady(true); rig.Run(0.5);
            Assert.IsTrue(rig.Host.RequestStart());
            Assert.IsTrue(rig.RunUntil(() => rig.Host.Setup != null, 6), "the raid started");
            Assert.AreEqual(4, rig.Host.Setup.Level, "the setup plays the op step pushed at the start");
            Assert.AreEqual(5, rig.Host.OpId);
        }

        [Test]
        public void Lobby_StartWaitsForEveryoneReady_AndAnUnreadyCancelsTheCountdown()
        {
            var rig = new Rig(); var c = rig.Add(); rig.Run(0.5);
            rig.Host.SetReady(true); Assert.IsFalse(rig.Host.CanStart, "the guest is not ready");
            c.SetReady(true); rig.Run(0.5); Assert.IsTrue(rig.Host.CanStart);
            rig.Host.RequestStart(); rig.Run(1.0); Assert.Greater(rig.Host.CountdownLeft, 0);
            c.CancelReady(); rig.Run(0.5);
            Assert.Less(rig.Host.CountdownLeft, 0, "anyone can cancel the countdown"); Assert.AreEqual(NetPhase.Lobby, rig.Host.Phase);
        }

        [Test]
        public void Lobby_ThirdPilotIsTurnedAwayRoomFull()
        {
            var rig = new Rig(); rig.Add("a"); rig.Run(0.5); var c = rig.Add("b"); rig.Run(0.5);
            Assert.AreEqual(NetErr.RoomFull, c.Rejected); Assert.AreEqual(NetPhase.Ended, c.Phase);
        }

        [Test]
        public void Lobby_OtherProtocolIsRejected()
        {
            var rig = new Rig(); var ct = rig.Net.Client(rig.Wires[rig.Host]); rig.Run(0.2);
            ct.Send(0, new W(MsgKind.Hello).Str(rig.Cfg.Build ?? HlBuild.Id).I(HlBuild.Protocol - 1).Str("old").Str("Old guest").Done());
            rig.Run(0.5);
            bool rejected = false; while (ct.TryPoll(out var ev)) if (ev.Kind == NetEvKind.Data && new R(ev.Data).Kind == MsgKind.Reject) rejected = true;
            Assert.IsTrue(rejected, "a Hello with protocol 2 gets a Reject"); Assert.AreEqual(1, rig.Host.Pilots.Count);
        }

        [Test]
        public void Lobby_SameBuildOtherMathIsRejectedAsMath()
        {
            var rig = new Rig(new NetConfig { MathTag = "00000000000000aa" }); var c = rig.Add("a", math: "00000000000000bb"); rig.Run(0.5);
            Assert.AreEqual(NetErr.MathMismatch, c.Rejected); Assert.AreEqual("00000000000000aa", c.RejectedBuild, "the host's tag");
            Assert.AreEqual(1, rig.Host.Pilots.Count);
            var ok = new Rig(new NetConfig { MathTag = "00000000000000aa" }); var d = ok.Add("a", math: "00000000000000aa"); ok.Run(0.5);
            Assert.IsNull(d.Rejected); Assert.AreEqual(2, ok.Host.Pilots.Count);
        }

        // Foundry map M2 (protocol 62): the Hello carries the authored maps' hash; a guest whose map files differ is refused as a version mismatch
        [Test]
        public void Lobby_SameBuildOtherMapsIsRejectedAsVersion()
        {
            var rig = new Rig(new NetConfig { MapTag = "00000000000000aa" }); var c = rig.Add("a", map: "00000000000000bb"); rig.Run(0.5);
            Assert.AreEqual(NetErr.VersionMismatch, c.Rejected); Assert.AreEqual(1, rig.Host.Pilots.Count);
            var ok = new Rig(new NetConfig { MapTag = "00000000000000aa" }); var d = ok.Add("a", map: "00000000000000aa"); ok.Run(0.5);
            Assert.IsNull(d.Rejected); Assert.AreEqual(2, ok.Host.Pilots.Count);
        }

        [Test]
        public void Lobby_OtherBuildIsRejectedNamingTheHostsBuild()
        {
            var rig = new Rig(new NetConfig { Build = "2026-11-02.new" }); var c = rig.Add("a", build: "2026-11-01.old"); rig.Run(0.5);
            Assert.AreEqual(NetErr.VersionMismatch, c.Rejected); Assert.AreEqual("2026-11-02.new", c.RejectedBuild);
            StringAssert.Contains("2026-11-02.new", c.Log.Count > 0 ? NetErrors.Text(NetErr.VersionMismatch, c.RejectedBuild, "2026-11-01.old") : "");
            Assert.AreEqual(1, rig.Host.Pilots.Count, "the host never added them");
        }

        [Test]
        public void Lobby_GuestLeavingFreesTheSlot()
        {
            var rig = new Rig(); var c = rig.Add(); rig.Run(0.5);
            c.Leave(); rig.Run(0.5);
            Assert.AreEqual(1, rig.Host.Pilots.Count);
        }

        [Test]
        public void Lobby_LoadoutsReachTheRaid_AndSlotOneIsTheGuest()
        {
            var lo = Loadout.Starter(); lo.Fitted[(int)Parts.Get("cryo").Slot] = "cryo";
            var rig = new Rig(); rig.Add(lo: lo); rig.StartRaid();
            Assert.AreEqual(2, rig.Raids[rig.Host].Mechs.Count);
            Assert.AreEqual("cryo", rig.Raids[rig.Host].Mechs[1].Loadout.Fitted[(int)Parts.Get("cryo").Slot]);
            Assert.AreEqual(1, rig.Cl[0].LocalSlot);
            Assert.AreEqual(rig.Raids[rig.Host].Mechs[1].Loadout.Hash(), rig.Raids[rig.Cl[0]].Mechs[1].Loadout.Hash());
        }

        [Test]
        public void Setup_HostTuneReachesTheGuest_AndTheTwoRaidsStayInSync()
        {
            var tune = HlMoveTune.Default.With(m => { m.MechSpeed = 11f; m.MechScale = 0.55f; });
            var rig = new Rig(); rig.Host.TuneSource = () => tune; var c = rig.Add(); rig.StartRaid(); rig.Run(4);
            Assert.AreEqual(11f, rig.Raids[rig.Cl[0]].MechSpeed); Assert.AreEqual(0.55f, rig.Raids[rig.Cl[0]].Move.MechScale);
            AssertSameHashes(rig, rig.Host, c, 3); Assert.AreEqual(0, rig.Desyncs);
        }

        // GDD-D185 (5): the host's roll is the room's: the Setup carries it (Twist.None included) and both machines build it and stay in sync
        [Test]
        public void Setup_CarriesTheHostsMissionRoll_ToTheGuest()
        {
            var plan = new LevelPlan { Level = 1, Condition = Condition.ScrapStorm, Twist = Twist.None };
            var rig = new Rig(); rig.Host.PlanSource = () => plan; var c = rig.Add(); rig.StartRaid(); rig.Run(2);
            var g = rig.Raids[c].Plan;
            Assert.AreEqual(Condition.ScrapStorm, g.Condition); Assert.AreEqual(Twist.None, g.Twist);
            Assert.AreEqual(Twist.None, rig.Raids[rig.Host].Plan.Twist, "the host plays its own roll");
            AssertSameHashes(rig, rig.Host, c, 2); Assert.AreEqual(0, rig.Desyncs);
        }

        [Test]
        public void Setup_WithNoPlanSource_KeepsTheClimbsDraw()
        {
            var rig = new Rig(); rig.Host.PlanSource = () => null; rig.Add(); rig.StartRaid();
            var want = LevelPlan.For(rig.Host.Seed, rig.SetupOf[rig.Host].Level);
            Assert.AreEqual(want.Condition, rig.SetupOf[rig.Cl[0]].Plan.Condition); Assert.AreEqual(want.Twist, rig.SetupOf[rig.Cl[0]].Plan.Twist);
        }

        [Test]
        public void Setup_DefaultTuneSourceStillGivesTheDefaultRaid()
        {
            var rig = new Rig(); rig.Host.TuneSource = () => new HlMoveTune(); rig.Add(); rig.StartRaid();
            Assert.IsTrue(rig.Raids[rig.Cl[0]].Move.IsDefault);
        }

        // GDD-D133's switch on the wire (Setup flag bit 2): the preset comes back as the preset, the default as null
        [Test]
        public void Setup_TheWardenSwitchRoundTrips_AndTheDefaultComesBackNull()
        {
            var s = new RaidSetup { Seed = 77, DistrictSeed = HlTune.Seed, Level = 1, Players = 2, Plan = LevelPlan.For(77, 1), Loadouts = new[] { Loadout.Starter(), Loadout.Starter() }, Rules = RulesProfile.WardenUplink };
            var on = new R(new W(MsgKind.Start).Setup(s).Done()).Setup();
            Assert.AreSame(RulesProfile.WardenUplink, on.Rules); Assert.IsTrue(WaveTable.WardenSwitch(on.Rules));
            s.Rules = null;
            Assert.IsNull(new R(new W(MsgKind.Start).Setup(s).Done()).Setup().Rules, "no switch: null, Default");
            s.Rules = RulesProfile.Default;
            Assert.IsNull(new R(new W(MsgKind.Start).Setup(s).Done()).Setup().Rules, "the Default profile: null");
        }

        // the host normalises: whatever its RulesSource gives, it builds from what the guest will read back
        [Test]
        public void Setup_TheHostNormalisesItsRules_ToThePresetOrNull()
        {
            Assert.AreSame(RulesProfile.WardenUplink, RaidSetup.WireRules(RulesProfile.WardenUplink.With(p => p.MaxLevel = p.MaxLevel)));
            Assert.IsNull(RaidSetup.WireRules(RulesProfile.Default.With(p => p.MaxLevel = p.MaxLevel)));
            Assert.IsNull(RaidSetup.WireRules(null));
            var odd = RulesProfile.WardenUplink.With(p => p.MaxLevel = p.MaxLevel);
            var rig = new Rig(); rig.Host.RulesSource = () => odd; var c = rig.Add(); rig.StartRaid();
            Assert.AreSame(RulesProfile.WardenUplink, rig.Raids[rig.Host].Rules, "the host builds from the preset, not its own object");
            Assert.AreSame(RulesProfile.WardenUplink, rig.Raids[c].Rules);
        }

        // GDD-D134 in co-op: the host's `bosses warden` reaches the guest; wave 3's deck Juggernaut lands, smashes and rides
        // its span down on the same ticks on both machines, hashes equal throughout
        [Test]
        public void Setup_TheWardenSwitch_HostAndGuestStayInSyncThroughTheDeckSmash()
        {
            var rig = new Rig(); rig.Host.RulesSource = () => RulesProfile.WardenUplink; var c = rig.Add(); rig.StartRaid(); rig.Run(1);
            Assert.IsTrue(WaveTable.WardenSwitch(rig.Raids[c].Rules), "the guest builds with the switch on");
            rig.Probe = r => { foreach (var e in r.Enemies) if (e.Deck3) return 1 + e.DeckStep * 10 + (e.Span + 1) * 100; return 0; };
            rig.HostDev.Enqueue(Dev(DevOps.God, DevOps.Wave, 3));
            bool rode = false;
            for (int i = 0; i < 40 * 60 && !rode; i++)
            {
                rig.Run(1.0 / 60);
                foreach (var e in rig.Raids[rig.Host].Enemies) if (e.Deck3 && e.DeckStep == Raid.DeckRide) rode = true;
            }
            Assert.IsTrue(rode, "the deck Juggernaut smashed its span and rode it");
            rig.Run(4);
            int same = 0, seen = 0;
            foreach (var kv in rig.Probes[rig.Host]) if (rig.Probes[c].TryGetValue(kv.Key, out var v)) { Assert.AreEqual(kv.Value, v, "deck state at tick " + kv.Key); same++; if (v != 0) seen++; }
            Assert.Greater(seen, 60, "both machines saw the deck boss");
            AssertSameHashes(rig, rig.Host, c, 10);
            Assert.AreEqual(0, rig.Desyncs);
        }
    }
}
