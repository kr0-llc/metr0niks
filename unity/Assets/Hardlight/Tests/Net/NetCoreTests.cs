using System;
using System.Collections.Generic;
using Hardlight.Netplay;
using Hardlight.Sim;
using NUnit.Framework;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // The host, the client and the frame protocol over the loopback wire, on a fake clock: the messages, lobby and rules checks that step no raid
    // (the raid cases are in NetCoreRaidTests and NetCoreRaidPauseTests; the shared Rig and helpers are in NetCoreTestBase).
    public class NetCoreTests : NetCoreTestBase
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

        [Test]
        public void Setup_AnOpTimerOutOfRange_IsRefused()
        {
            var s = new RaidSetup { Seed = 1, DistrictSeed = HlTune.Seed, Level = 1, Players = 1, Loadouts = new[] { Loadout.Starter() }, OpTicks = -1 };
            Assert.Throws<System.IO.InvalidDataException>(() => new R(new W(MsgKind.Start).Setup(s).Done()).Setup());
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

        // the transport flushes at the end of the frame: the host's own build (same frame as its TakeSetup) must come a Pump after the Start
        [Test]
        public void StartHandoff_TheHostTakesItsSetupOnlyOnThePumpAfterTheStartIsSent()
        {
            var rig = new Rig(); var c = rig.Add(); rig.Host.SetReady(true); c.SetReady(true); rig.Run(0.5);
            Assert.IsTrue(rig.Host.RequestStart());
            Assert.IsTrue(rig.RunUntil(() => rig.Host.Phase == NetPhase.Raid, 8));
            Assert.IsTrue(rig.Host.SetupHeld); Assert.IsFalse(rig.Raids.ContainsKey(rig.Host), "no build on the Start's own frame");
            rig.Run(1.0 / 60);
            Assert.IsFalse(rig.Host.SetupHeld); Assert.IsTrue(rig.Raids.ContainsKey(rig.Host), "the next Pump hands the setup over");
        }

        [Test]
        public void StartHandoff_AHostThatNeverComesBackIsCaughtAtTheStartSilence()
        {
            var rig = new Rig(); var c = StartWithHostBuild(rig, rig.Cfg.StartSilence - 1.0);
            Assert.AreEqual(NetPhase.Raid, c.Phase, "not yet");
            rig.Silent.Add(rig.Host); rig.Run(2.0);
            Assert.AreEqual(NetErr.HostLeft, c.EndReason);
        }

        [Test]
        public void ALaterWelcome_WithNoRecord_DropsAnUntakenResult()   // review round 2 item 4: no stale result outlives a Welcome
        {
            var rig = new Rig(); var c = rig.Add("tok-stale"); rig.Run(0.5); Assert.IsTrue(c.Welcomed);
            var ht = rig.Wires[rig.Host]; int to = rig.Wires[c].LocalId;
            ht.Send(to, new W(MsgKind.Welcome).I(1).Str(HlBuild.Id).B(NetHost.EndLost).I(2).I(0).I(900).Done()); rig.Run(0.2);
            ht.Send(to, new W(MsgKind.Welcome).I(1).Str(HlBuild.Id).Done()); rig.Run(0.2);
            Assert.IsFalse(c.TakeRoomEnd(out _, out _, out _, out _), "the later Welcome had no result, so the earlier one is gone");
            ht.Send(to, new W(MsgKind.Welcome).I(1).Str(HlBuild.Id).B(NetHost.EndLost).I(2).I(0).I(900).Done()); rig.Run(0.2);
            Assert.IsTrue(c.TakeRoomEnd(out var e, out int op, out _, out int crack)); Assert.AreEqual(NetHost.EndLost, e); Assert.AreEqual(2, op); Assert.AreEqual(900, crack);
        }

        [Test]
        public void MissedTheEnd_RunsTheEndPathOnlyForANetRaidThatLeftPlayingWithoutEnding()
        {
            Assert.IsTrue(Hardlight.Runtime.HlGame.MissedTheEnd(true, RaidState.Extracted, false));
            Assert.IsTrue(Hardlight.Runtime.HlGame.MissedTheEnd(true, RaidState.Lost, false));
            Assert.IsFalse(Hardlight.Runtime.HlGame.MissedTheEnd(true, RaidState.Playing, false), "still playing");
            Assert.IsFalse(Hardlight.Runtime.HlGame.MissedTheEnd(true, RaidState.Extracted, true), "the end event already ran");
            Assert.IsFalse(Hardlight.Runtime.HlGame.MissedTheEnd(false, RaidState.Extracted, false), "solo dispatches every event");
        }

        // ---- co-op dev console (the host's dev bytes ride its own input; protocol 4)

        [Test]
        public void Messages_DevBytesRoundTrip()
        {
            var inp = PilotInput.Make(0.5f, 0, 10, 2, 10, PilotInput.Fire).WithDev((byte)(DevOps.Set | DevOps.God | DevOps.InfAmmo), DevOps.Spawn, DevOps.PackSpawn(EnemyKind.Walker, true, 5));
            var back = new R(new W(MsgKind.Input).Input(inp).Done()).Input();
            Assert.AreEqual(inp, back); Assert.AreEqual(inp.DevArg, back.DevArg);
            Assert.AreEqual(146, HlBuild.Protocol, "a dev byte in each input is a message change (4), the crate pool in each loadout another (5), the flag bytes another (6), the Ext byte another (7), the boss switch bit another (8), DetMath and the fingerprint another (9), the Warden another (10), the mission tune and the raid spec another (11)");
        }

        // ---- protocol 9: the DetMath fingerprint in the join payload (TDD-D36)

        [Test]
        public void ThePayload_CarriesTheMathFingerprint_AndASameBuildMismatchIsRefusedAsMath()
        {
            string idProto = HlBuild.Id + "|" + HlBuild.Protocol;
            Assert.AreEqual(idProto + "|" + DetMath.Fingerprint().ToString("x16"), NetSession.ConnectionPayload());
            Assert.AreEqual("M|" + HlBuild.MathTag, NetSession.RefuseReason(idProto + "|0000000000000000"), "same build, other math");
            Assert.AreEqual("V|" + HlBuild.Id, NetSession.RefuseReason(HlBuild.Id + "|8"), "a protocol 8 build sends no fingerprint");
            Assert.AreEqual("V|" + HlBuild.Id, NetSession.RefuseReason("other.build|" + HlBuild.Protocol + "|" + HlBuild.MathTag), "another build");
            Assert.AreEqual("V|" + HlBuild.Id, NetSession.RefuseReason(""));
            StringAssert.Contains("math", NetErrors.Text(NetErr.MathMismatch, "x", "y"));
        }

        [Test]
        public void LateRule_DoesNotRepeatADevOp()
        {
            var rep = LateRule.Repeat(Dev(DevOps.God, DevOps.Wave, 3));
            Assert.AreEqual(0, rep.DevOp); Assert.AreEqual(0, rep.DevArg);
        }

        [Test]
        public void KeepDev_AnOverwrittenSampleKeepsItsDevBytes()
        {
            var old = Dev(DevOps.God, DevOps.Wave, 3); var mine = PilotInput.Make(1, 0, 5, 1, 5, PilotInput.Fire);
            var m = NetHost.KeepDev(old, mine, out bool carry);
            Assert.IsFalse(carry); Assert.AreEqual(old.DevFlags, m.DevFlags); Assert.AreEqual(DevOps.Wave, m.DevOp); Assert.AreEqual(3, m.DevArg);
            Assert.AreEqual(mine.Buttons, m.Buttons, "the newer devices win");
        }

        [Test]
        public void KeepDev_TwoOpsKeepTheOlderAndCarryTheNewer()
        {
            var old = Dev(DevOps.God, DevOps.Wave, 3); var mine = Dev(DevOps.God | DevOps.Freeze, DevOps.KillAll);
            var m = NetHost.KeepDev(old, mine, out bool carry);
            Assert.IsTrue(carry); Assert.AreEqual(DevOps.Wave, m.DevOp); Assert.AreEqual(mine.DevFlags, m.DevFlags, "the newer flags win");
        }

        [Test]
        public void LateRule_DoesNotRepeatAFlag()
        {
            var rep = LateRule.Repeat(PilotInput.Make(1, 0, 5, 1, 5, 0).WithFlag((byte)Hardlight.Runtime.FlagKind.Enemy, 7));
            Assert.AreEqual(0, rep.Flag); Assert.AreEqual(0, rep.FlagId);
        }

        [Test]
        public void KeepFlag_AnUnsentHostFlagSurvivesANewerSample()
        {
            var old = PilotInput.Make(0, 0, 5, 1, 5, 0).WithFlag((byte)((byte)Hardlight.Runtime.FlagKind.Here | PilotInput.FlagFromMap | PilotInput.FlagAtP), 0); old.Px = 80; old.Py = 16; old.Pz = 96;
            var mine = PilotInput.Make(1, 0, 6, 1, 6, PilotInput.Fire);
            var m = NetHost.KeepFlag(old, mine);
            Assert.AreEqual(old.Flag, m.Flag); Assert.AreEqual(80, m.Px); Assert.AreEqual(96, m.Pz);
            Assert.AreEqual(mine.Buttons, m.Buttons, "the newer devices win");
            var newer = mine.WithFlag((byte)Hardlight.Runtime.FlagKind.Enemy, 4);
            var kept = NetHost.KeepFlag(old, newer);
            Assert.AreEqual(old.Flag, kept.Flag, "the older press wins (it was echoed: the sender is authoritative)"); Assert.AreEqual(old.FlagId, kept.FlagId); Assert.AreEqual(80, kept.Px);
            var cast = mine.WithSlot(HlTune.PingSlot, 3, 0, 4);
            var k2 = NetHost.KeepFlag(old, cast);
            Assert.AreEqual(cast.Px, k2.Px, "a cast keeps its cursor"); Assert.AreEqual(PilotInput.FlagAtP, k2.Flag & PilotInput.FlagAtP, "a map flag shares the cast's map cursor"); Assert.AreEqual(cast.AimX, k2.AimX, "the aim is never touched");
            var aimOld = PilotInput.Make(0, 0, 5, 1, 5, 0).WithFlag((byte)((byte)Hardlight.Runtime.FlagKind.Here | PilotInput.FlagAtP), 0); aimOld.Px = 80; aimOld.Pz = 96;
            var k3 = NetHost.KeepFlag(aimOld, cast);
            Assert.AreEqual(0, k3.Flag & PilotInput.FlagAtP, "a crosshair flag falls back to the aim on a cast tick"); Assert.AreEqual(cast.Px, k3.Px); Assert.AreEqual(cast.AimX, k3.AimX);
        }

        [Test]
        public void Lobby_AProtocol5PeerIsRefused()
        {
            var rig = new Rig(); var ct = rig.Net.Client(rig.Wires[rig.Host]); rig.Run(0.2);
            ct.Send(0, new W(MsgKind.Hello).Str(rig.Cfg.Build ?? HlBuild.Id).I(5).Str("old5").Str("Protocol 5 guest").Done());
            rig.Run(0.5);
            bool rejected = false; while (ct.TryPoll(out var ev)) if (ev.Kind == NetEvKind.Data && new R(ev.Data).Kind == MsgKind.Reject) rejected = true;
            Assert.IsTrue(rejected, "a build without the flag bytes is refused"); Assert.AreEqual(1, rig.Host.Pilots.Count);
            Assert.AreEqual(146, HlBuild.Protocol);   // 5 is the crate pool build, which has no flag bytes
        }

        // ---- protocol 7: the Ext byte (Use, E held: start the boss at the extraction point, GDD-D101)

        [Test]
        public void Messages_TheUseBitRoundTrips()
        {
            var inp = PilotInput.Make(0.5f, 0, 10, 2, 10, PilotInput.Fire).WithUse(true);
            var back = new R(new W(MsgKind.Input).Input(inp).Done()).Input();
            Assert.AreEqual(inp, back); Assert.IsTrue(back.Using);
        }

        [Test]
        public void Lobby_AProtocol6PeerIsRefused()
        {
            var rig = new Rig(); var ct = rig.Net.Client(rig.Wires[rig.Host]); rig.Run(0.2);
            ct.Send(0, new W(MsgKind.Hello).Str(rig.Cfg.Build ?? HlBuild.Id).I(6).Str("old6").Str("Protocol 6 guest").Done());
            rig.Run(0.5);
            bool rejected = false; while (ct.TryPoll(out var ev)) if (ev.Kind == NetEvKind.Data && new R(ev.Data).Kind == MsgKind.Reject) rejected = true;
            Assert.IsTrue(rejected, "a build without the Ext byte is refused"); Assert.AreEqual(1, rig.Host.Pilots.Count);
        }

        [Test]
        public void LateRule_RepeatsAHeldUse()
        {
            var rep = LateRule.Repeat(PilotInput.Make(0, 0, 5, 1, 5, 0).WithUse(true));
            Assert.IsTrue(rep.Using, "E is a hold: a late frame keeps it held");
        }

        // ---- protocol 17: the co-op pause (GDD-D139). The host stops closing frames; nothing in the raid moves.

        [Test]
        public void Messages_ThePauseMessageRoundTrips()
        {
            var r = new R(NetPeer.PauseMessage(PauseState.Resuming, 1, 1234, 2500, 1));
            Assert.AreEqual(MsgKind.Pause, r.Kind);
            Assert.AreEqual((byte)PauseState.Resuming, r.B()); Assert.AreEqual(1, r.B()); Assert.AreEqual(1234, r.I()); Assert.AreEqual(2500, r.I()); Assert.AreEqual(1, r.B());
            Assert.IsFalse(r.More);
            var ask = new R(NetPeer.PauseAsk(true)); Assert.AreEqual(MsgKind.Pause, ask.Kind); Assert.AreEqual(1, ask.B()); Assert.IsFalse(ask.More);
        }

        const int PrePause = 16;   // the last protocol without the Pause message (16: main's poster cut, GDD-D140)

        [Test]
        public void Lobby_APeerWithoutThePauseMessageIsRefused()
        {
            var rig = new Rig(); var ct = rig.Net.Client(rig.Wires[rig.Host]); rig.Run(0.2);
            ct.Send(0, new W(MsgKind.Hello).Str(rig.Cfg.Build ?? HlBuild.Id).I(PrePause).Str("old-prepause").Str("Pre-pause guest").Str(rig.Cfg.MathTag ?? HlBuild.MathTag).Done());
            rig.Run(0.5);
            bool rejected = false; while (ct.TryPoll(out var ev)) if (ev.Kind == NetEvKind.Data && new R(ev.Data).Kind == MsgKind.Reject) rejected = true;
            Assert.IsTrue(rejected, "a build without the Pause message is refused"); Assert.AreEqual(1, rig.Host.Pilots.Count);
            Assert.That(HlBuild.Protocol, Is.GreaterThan(PrePause), "the Pause message is in every newer protocol (18: the Riot Captain's kit, GDD-D142; 19 to 22: the smarter mobs, GDD-D145..D147; all sim changes)");
        }

        [Test]
        public void Pause_ARequestOutsideARaidIsIgnored()
        {
            var rig = new Rig(); var c = rig.Add(); rig.Run(1);
            rig.Wires[c].Send(0, NetPeer.PauseAsk(true)); rig.Run(0.5);
            Assert.AreEqual(PauseState.Running, rig.Host.PauseState); Assert.AreEqual(NetPhase.Lobby, rig.Host.Phase);
            rig.Host.RequestPause(true); Assert.AreEqual(PauseState.Running, rig.Host.PauseState);
        }

        [Test]
        public void RejoinClock_TheWindowDoesNotRunWhilePaused()
        {
            Assert.AreEqual(150, NetHost.RejoinClock(100, 120, 170), 1e-9, "left before the pause: the paused 50 s are given back");
            Assert.AreEqual(170, NetHost.RejoinClock(130, 120, 170), 1e-9, "left during the pause: the window starts at the resume");
        }
    }
}
