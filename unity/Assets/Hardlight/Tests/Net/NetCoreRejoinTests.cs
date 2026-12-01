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
    public class NetCoreRejoinTests : NetCoreTestBase
    {
        [Test]
        public void Rejoin_AFastForwardFromTheInputLogEqualsTheLiveHash()
        {
            var rig = new Rig(); var c = rig.Add("tok-r"); rig.StartRaid(); rig.Run(5);
            rig.Net.Drop(rig.Wires[c]); rig.Run(3);
            rig.Cl.Remove(c); rig.Raids.Remove(c);
            var back = rig.Add("tok-r"); rig.Run(0.2);
            rig.Run(4);
            Assert.IsTrue(back.Welcomed); Assert.AreEqual(1, back.LocalSlot, "same pilot, same slot");
            Assert.IsTrue(rig.Host.Pilots[1].Connected);
            Assert.GreaterOrEqual(back.SyncTarget, 300, "it fast-forwarded the raid so far");
            AssertSameHashes(rig, rig.Host, back, 4);
        }

        [Test]
        public void Rejoin_ThePilotComingBackBeforeTheTransportNoticedTheDeathTakesTheirSeat()
        {
            var rig = new Rig(); var c = rig.Add("tok-g"); rig.StartRaid(); rig.Run(3);
            var back = rig.Add("tok-g"); rig.Run(4);      // the old wire was never dropped
            Assert.IsTrue(back.Welcomed); Assert.AreEqual(1, back.LocalSlot, "same pilot, same seat");
            Assert.AreEqual(2, rig.Host.Pilots.Count);
        }

        [Test]
        public void Rejoin_ANewPersonCannotJoinARaidInProgress()
        {
            var rig = new Rig(); rig.Add("a"); rig.StartRaid();
            var late = rig.Add("stranger"); rig.Run(1);
            Assert.AreEqual(NetErr.RaidInProgress, late.Rejected);
        }

        [Test]
        public void AfterARaid_HostAndGuestAreBackInTheLobby_Connected_WithReadyCleared()
        {
            var rig = new Rig(); var c = rig.Add(); rig.StartRaid(); rig.Run(1);
            EndBoth(rig, c, rig.Raids[rig.Host].Tick + 30);
            rig.Run(1.5);   // a lobby broadcast reaches the guest
            Assert.AreEqual(NetPhase.Lobby, rig.Host.Phase); Assert.AreEqual(NetPhase.Lobby, c.Phase);
            Assert.AreEqual(2, rig.Host.Pilots.Count); Assert.AreEqual(2, c.Pilots.Count, "the guest sees the room");
            foreach (var p in rig.Host.Pilots) { Assert.IsTrue(p.Connected, p.Name); Assert.IsFalse(p.Ready, p.Name + " Ready resets every raid"); }
            Assert.IsFalse(c.Ready);
            Assert.IsFalse(rig.Host.Quiet); Assert.IsFalse(c.Quiet);
            Assert.AreEqual(0, rig.Desyncs);
        }

        [Test]
        public void AfterARaid_ASecondStartDeliversASecondSetup_AndTheRaidsStayInSync()
        {
            var rig = new Rig(); var c = rig.Add(); rig.StartRaid(); rig.Run(1);
            EndBoth(rig, c, rig.Raids[rig.Host].Tick + 30);
            rig.Run(1.5);
            rig.StartRaid();
            Assert.IsTrue(rig.RunUntil(() => rig.Setups[c] == 2, 2), "the guest got a second Setup"); Assert.AreEqual(2, rig.Setups[rig.Host]);
            rig.Run(4);
            Assert.Greater(rig.Raids[c].Tick, 120);
            AssertSameHashes(rig, rig.Host, c, 2);
            Assert.AreEqual(0, rig.Desyncs);
        }

        [Test]
        public void AfterARaid_APilotWhoDroppedMidRaidIsNotInTheLobby()
        {
            var rig = new Rig(); var c = rig.Add(); rig.StartRaid(); rig.Run(1);
            rig.Net.Drop(rig.Wires[c]); rig.Run(0.5);
            Assert.IsFalse(rig.Host.Pilots[1].Connected);
            rig.EndAt = rig.Raids[rig.Host].Tick + 10;
            Assert.IsTrue(rig.RunUntil(() => rig.Host.Phase == NetPhase.Lobby, 5));
            Assert.AreEqual(1, rig.Host.Pilots.Count, "only the host is left in the lobby");
            rig.Host.SetReady(true); Assert.IsTrue(rig.Host.RequestStart(), "the lobby works with the pilots who are left");
        }

        [Test]
        public void AfterARaid_AGuestStillSteppingFinishesOnTheSameHash_AndIgnoresTheLobbyUntilThen()
        {
            var rig = new Rig(); var c = rig.Add(); rig.StartRaid(); rig.Run(1);
            int end = rig.Raids[rig.Host].Tick + 30;
            rig.Silent.Add(c);                                   // the guest's machine freezes: frames queue on its wire
            rig.EndAt = end;
            Assert.IsTrue(rig.RunUntil(() => rig.Host.Phase == NetPhase.Lobby, 5));
            rig.Run(1.2);                                        // the host is back in the lobby and broadcasting
            Assert.AreEqual(NetPhase.Raid, c.Phase);
            ulong hostHash = rig.Raids[rig.Host].StateHash();
            Assert.AreEqual(end, rig.Raids[rig.Host].Tick);
            rig.Silent.Clear();
            Assert.IsTrue(rig.RunUntil(() => c.Phase == NetPhase.Lobby, 5), "the guest steps its last frames, then ends");
            Assert.AreEqual(end, rig.Raids[c].Tick, "the guest stopped on the host's end tick");
            Assert.AreEqual(hostHash, rig.Raids[c].StateHash(), "the same end state");
            rig.Run(1.5); Assert.AreEqual(2, c.Pilots.Count); Assert.AreEqual(0, rig.Desyncs, "a late hash after the end is not a desync");
        }

        // ---- left behind by the room's end (review 2026-11-07, findings 1 and 2)

        [Test]
        public void AfterARaid_AGuestWhoRejoinsAfterTheHostEndedGetsTheLobbyNotARaid_AndIsLeftBehind()
        {
            var rig = new Rig(); var c = rig.Add("tok-late"); rig.StartRaid(); rig.Run(1);
            rig.Net.Drop(rig.Wires[c]); rig.Run(0.5);
            rig.EndAt = rig.Raids[rig.Host].Tick + 10;
            Assert.IsTrue(rig.RunUntil(() => rig.Host.Phase == NetPhase.Lobby, 5)); rig.EndAt = -1;
            int setups = rig.Setups[rig.Host];
            var again = rig.Add("tok-late");                       // Rejoin: the same token after the end
            Assert.IsTrue(rig.RunUntil(() => again.Welcomed && again.HostInLobby, 4), "welcomed into the lobby");
            rig.Run(1);
            Assert.AreEqual(NetPhase.Lobby, again.Phase, "no Start: the raid is over");
            Assert.IsFalse(rig.Setups.ContainsKey(again), "no Setup reaches the rejoiner");
            Assert.AreEqual(setups, rig.Setups[rig.Host]);
            Assert.IsTrue(Hardlight.Runtime.HlGame.LeftBehind(true, false, again), "a game still in the raid ends it the host-ended way (no death)");
            Assert.IsFalse(Hardlight.Runtime.HlGame.LeftBehind(false, false, again), "a game already in the lobby is not left behind");
            Assert.IsFalse(Hardlight.Runtime.HlGame.LeftBehind(true, true, again), "a raid that ended here is not");
        }

        [Test]
        public void AGuestWhoDropped_AndRejoinsAfterAWipe_IsToldTheRaidWasLost()
        {
            var rig = new Rig(); var again = DropThenRejoinAfterTheEnd(rig, "tok-wipe", NetHost.EndLost);
            Assert.IsTrue(again.TakeRoomEnd(out var end, out int op, out int step, out int crack));
            Assert.AreEqual(NetHost.EndLost, end); Assert.AreEqual(2, op); Assert.AreEqual(2, step, "the raid's op step, as at its start"); Assert.AreEqual(rig.Raids[rig.Host].CrackdownPts, crack, "the raid's end meter");
            Assert.IsFalse(again.TakeRoomEnd(out _, out _, out _, out _), "taken once");
        }

        [Test]
        public void AGuestWhoDropped_AndRejoinsAfterAnExtract_IsToldItExtracted()
        {
            var rig = new Rig(); var again = DropThenRejoinAfterTheEnd(rig, "tok-out", NetHost.EndExtracted);
            Assert.IsTrue(again.TakeRoomEnd(out var end, out int op, out _, out _));
            Assert.AreEqual(NetHost.EndExtracted, end); Assert.AreEqual(2, op);
            Assert.AreEqual(NetHost.EndExtracted, rig.Host.EndFor("tok-out").End); Assert.AreEqual(NetHost.EndNone, rig.Host.EndFor("someone").End);
        }

        [Test]
        public void ARaidWithNoRecordedEnd_SendsNoResult()   // the room ended without a result (a raid that banked nothing): the op stays as it was
        {
            var rig = new Rig(); var again = DropThenRejoinAfterTheEnd(rig, "tok-none", NetHost.EndNone);
            Assert.IsFalse(again.TakeRoomEnd(out _, out _, out _, out _));
            var fresh = new Rig(); var c = fresh.Add("tok-new"); fresh.Run(0.5);
            Assert.IsTrue(c.Welcomed); Assert.IsFalse(c.TakeRoomEnd(out _, out _, out _, out _), "a first join carries none");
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
        public void TheNextRaid_ClearsTheRecord_ForThePilotsInIt()
        {
            var rig = new Rig(); var again = DropThenRejoinAfterTheEnd(rig, "tok-next", NetHost.EndLost);
            Assert.AreEqual(NetHost.EndLost, rig.Host.EndFor("tok-next").End);
            rig.HostEnd = 0; rig.StartRaid();
            Assert.AreEqual(NetHost.EndNone, rig.Host.EndFor("tok-next").End, "a pilot in a new raid takes that raid's result, never an older one");
            rig.Host.RecordEnd(NetHost.EndExtracted);
            Assert.AreEqual(NetHost.EndExtracted, rig.Host.EndFor("tok-next").End);
        }

        [Test]
        public void RecordEnd_OnlyInARaid_AndOnlyARealEnd()
        {
            var rig = new Rig(); rig.Add("tok-x"); rig.Run(0.5);
            rig.Host.RecordEnd(NetHost.EndLost); Assert.AreEqual(NetHost.EndNone, rig.Host.EndFor("tok-x").End, "the lobby records nothing");
            rig.StartRaid(); rig.Host.RecordEnd(7); Assert.AreEqual(NetHost.EndNone, rig.Host.EndFor("tok-x").End);
            rig.Host.RecordEnd(NetHost.EndLost); Assert.AreEqual(0, rig.Host.EndFor("tok-x").Op, "a climb room's raid is op 0");
        }

        [Test]
        public void MidRaid_ARejoinWaitingForItsStartIsNotLeftBehind()
        {
            var rig = new Rig(); var c = rig.Add("tok-mid"); rig.StartRaid(); rig.Run(1);
            rig.Net.Drop(rig.Wires[c]); rig.Run(0.5);
            var again = rig.Add("tok-mid");
            Assert.IsTrue(rig.RunUntil(() => again.Welcomed, 3));
            Assert.IsFalse(again.HostInLobby, "the host is in a raid: it sends a Start, never a Lobby");
            Assert.IsFalse(Hardlight.Runtime.HlGame.LeftBehind(true, false, again));
            Assert.IsTrue(rig.RunUntil(() => again.Phase == NetPhase.Raid, 3), "the rejoin gets its Start");
        }

        [Test]
        public void AfterARaid_AGuestThatNeverEndsItsRaidGivesUpAfterTwoSecondsOfLobbyWithNoFrames()
        {
            // the guest's game never called EndRaid (its end event was stepped over): the net layer still gets it out
            var rig = new Rig(); var c = rig.Add(); rig.StartRaid(); rig.Run(1);
            rig.EndAt = rig.Raids[rig.Host].Tick + 20; rig.EndOnlyHost = true;
            Assert.IsTrue(rig.RunUntil(() => rig.Host.Phase == NetPhase.Lobby, 5));
            rig.Run(1.0);
            Assert.AreEqual(NetPhase.Raid, c.Phase, "a second of lobby is not enough to give up");
            Assert.IsTrue(rig.RunUntil(() => c.Phase == NetPhase.Lobby, NetClient.LobbyGiveUp + 2), "it gives up");
            Assert.IsTrue(c.HostInLobby); rig.Run(1.5); Assert.AreEqual(2, c.Pilots.Count, "and sees the lobby");
            Assert.AreEqual(0, rig.Desyncs);
        }

        [Test]
        public void AfterARaid_AGuestThatAsksForAResyncAfterTheHostEndedIsNotLeftWaiting()
        {
            var rig = new Rig(); var c = rig.Add(); rig.StartRaid(); rig.Run(1);
            rig.EndAt = rig.Raids[rig.Host].Tick + 20; rig.EndOnlyHost = true;
            Assert.IsTrue(rig.RunUntil(() => rig.Host.Phase == NetPhase.Lobby, 5));
            typeof(NetClient).GetMethod("AskResync", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(c, null);   // a gap after the end
            Assert.IsTrue(rig.RunUntil(() => c.Phase == NetPhase.Lobby, NetClient.LobbyGiveUp + 3), "no answer to the resync: it gives up the raid");
            Assert.AreEqual(0, rig.Desyncs);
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

        [Test]
        public void Flag_AGuestsFlagLandsOnBothBoardsOnTheSameTick()
        {
            var rig = new Rig(); var c = rig.Add(); rig.StartRaid(); rig.Run(1);
            rig.GuestFlag.Enqueue(default(PilotInput).WithFlag((byte)Hardlight.Runtime.FlagKind.Here, 0)); rig.Run(1);
            var h = FirstFlag(rig, rig.Host); var g = FirstFlag(rig, c);
            Assert.IsNotNull(h, "on the host's board"); Assert.IsNotNull(g, "on the guest's board");
            Assert.AreEqual(1, h.Slot); Assert.AreEqual(1, g.Slot, "the guest's colour");
            Assert.AreEqual(h.PlacedTick, g.PlacedTick, "same tick on both machines");
            Assert.AreEqual(h.X, g.X); Assert.AreEqual(h.Z, g.Z);
            AssertSameHashesFrom(rig, rig.Host, c, h.PlacedTick);
            Assert.AreEqual(0, rig.Desyncs);
        }

        [Test]
        public void Flag_AHostsFlagLandsOnBothBoardsOnTheSameTick()
        {
            var rig = new Rig(); var c = rig.Add(); rig.StartRaid(); rig.Run(1);
            rig.HostFlag.Enqueue(default(PilotInput).WithFlag((byte)Hardlight.Runtime.FlagKind.Here, 0)); rig.Run(1);
            var h = FirstFlag(rig, rig.Host); var g = FirstFlag(rig, c);
            Assert.IsNotNull(h); Assert.IsNotNull(g);
            Assert.AreEqual(0, g.Slot); Assert.AreEqual(h.PlacedTick, g.PlacedTick);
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
    }
}
