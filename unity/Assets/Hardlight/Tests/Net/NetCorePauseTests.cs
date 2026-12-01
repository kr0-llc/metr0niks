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
    public class NetCorePauseTests : NetCoreTestBase
    {
        // ---- co-op dev console (the host's dev bytes ride its own input; protocol 4)

        [Test]
        public void Messages_DevBytesRoundTrip()
        {
            var inp = PilotInput.Make(0.5f, 0, 10, 2, 10, PilotInput.Fire).WithDev((byte)(DevOps.Set | DevOps.God | DevOps.InfAmmo), DevOps.Spawn, DevOps.PackSpawn(EnemyKind.Walker, true, 5));
            var back = new R(new W(MsgKind.Input).Input(inp).Done()).Input();
            Assert.AreEqual(inp, back); Assert.AreEqual(inp.DevArg, back.DevArg);
            Assert.AreEqual(123, HlBuild.Protocol, "a dev byte in each input is a message change (4), the crate pool in each loadout another (5), the flag bytes another (6), the Ext byte another (7), the boss switch bit another (8), DetMath and the fingerprint another (9), the Warden another (10), the mission tune and the raid spec another (11)");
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
        public void CoopDev_HostGodLandsOnHostAndGuestOnTheSameTick()
        {
            var rig = new Rig(); var c = rig.Add(); rig.StartRaid(); rig.Run(1);
            rig.HostDev.Enqueue(Dev(DevOps.God)); rig.Run(4);
            Assert.IsTrue(rig.GodAt.ContainsKey(rig.Host) && rig.GodAt.ContainsKey(c), "god reached both raids");
            Assert.AreEqual(rig.GodAt[rig.Host], rig.GodAt[c], "same tick on both machines");
            Assert.IsTrue(rig.Raids[rig.Host].Dev.God); Assert.IsTrue(rig.Raids[c].Dev.God);
            AssertSameHashesFrom(rig, rig.Host, c, rig.GodAt[rig.Host] + 120);
            Assert.AreEqual(0, rig.Desyncs);
        }

        [Test]
        public void CoopDev_HostSpawnAndWaveGiveEqualEnemiesAndHashes()
        {
            var rig = new Rig(); var c = rig.Add(); rig.StartRaid(); rig.Run(1);
            rig.Probe = r => r.Enemies.Count * 100 + r.Row;
            rig.HostDev.Enqueue(Dev(0, DevOps.Spawn, DevOps.PackSpawn(EnemyKind.Drone, false, 3))); rig.Run(1);
            int drones = 0; foreach (var e in rig.Raids[rig.Host].Enemies) if (e.Kind == EnemyKind.Drone) drones++;
            Assert.GreaterOrEqual(drones, 3, "three drones dropped in");
            rig.HostDev.Enqueue(Dev(0, DevOps.Wave, 2)); rig.Run(2);
            Assert.AreEqual(2, rig.Raids[rig.Host].Row); Assert.AreEqual(2, rig.Raids[c].Row);
            int same = 0;
            foreach (var kv in rig.Probes[rig.Host]) if (rig.Probes[c].TryGetValue(kv.Key, out var v)) { Assert.AreEqual(kv.Value, v, "enemies and wave at tick " + kv.Key); same++; }
            Assert.Greater(same, 120);
            AssertSameHashes(rig, rig.Host, c, 3);
            Assert.AreEqual(0, rig.Desyncs);
        }

        [Test]
        public void CoopDev_ARejoiningGuestFastForwardsThroughADevOp()
        {
            var rig = new Rig(); var c = rig.Add("tok-d"); rig.StartRaid(); rig.Run(2);
            rig.HostDev.Enqueue(Dev(DevOps.God | DevOps.Freeze, DevOps.Spawn, DevOps.PackSpawn(EnemyKind.Walker, false, 3))); rig.Run(2);
            rig.Net.Drop(rig.Wires[c]); rig.Run(2);
            rig.Cl.Remove(c); rig.Raids.Remove(c);
            var back = rig.Add("tok-d"); rig.Run(4);
            Assert.IsTrue(back.Welcomed); Assert.Greater(back.SyncTarget, 0, "it fast-forwarded");
            Assert.IsTrue(rig.Raids[back].Dev.God && rig.Raids[back].Dev.Freeze, "the dev op came back with the backlog");
            AssertSameHashes(rig, rig.Host, back, 3);
        }

        [Test]
        public void CoopDev_AGuestsDevBytesAreZeroedByTheHost()
        {
            var rig = new Rig(); var c = rig.Add();
            rig.GuestDev = Dev(DevOps.God | DevOps.Freeze | DevOps.InfHeat, DevOps.KillAll);
            rig.StartRaid(); rig.Run(3);
            Assert.AreEqual(0, rig.Host.LastClosed[1].DevFlags); Assert.AreEqual(0, rig.Host.LastClosed[1].DevOp);
            Assert.IsFalse(rig.Raids[rig.Host].Dev.Any); Assert.IsFalse(rig.Raids[c].Dev.Any);
            AssertSameHashes(rig, rig.Host, c, 3);
            Assert.AreEqual(0, rig.Desyncs);
        }
        [Test]
        public void CoopDev_AStampSurvivesTheDelayShrinking()
        {
            var rig = new Rig(); var c = rig.Add(); rig.StartRaid(); rig.Run(1);
            rig.HostDev.Enqueue(Dev(DevOps.God)); rig.Run(1.0 / 60);          // the stamped sample waits at tick n + D
            var delay = typeof(NetPeer).GetProperty("DelayTicks");
            delay.SetValue(rig.Host, rig.Host.DelayTicks - 3);                  // the next closes write over the ticks already queued
            rig.Run(3);
            Assert.IsTrue(rig.GodAt.ContainsKey(rig.Host) && rig.GodAt.ContainsKey(c), "god still landed on both");
            Assert.AreEqual(rig.GodAt[rig.Host], rig.GodAt[c]);
            AssertSameHashes(rig, rig.Host, c, 3);
            Assert.AreEqual(0, rig.Desyncs);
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
        public void CoopDev_TheHostsInputLogWithDevOpsReplaysToTheSameHash()
        {
            var rig = new Rig(); var c = rig.Add(); rig.StartRaid(); rig.Run(1);
            rig.HostDev.Enqueue(Dev(DevOps.God | DevOps.InfHeat, DevOps.Spawn, DevOps.PackSpawn(EnemyKind.Walker, false, 5)));
            rig.HostDev.Enqueue(Dev(DevOps.God | DevOps.InfHeat, DevOps.Wave, 2));
            rig.HostDev.Enqueue(Dev(DevOps.InfHeat, DevOps.KillAll));
            rig.Run(2);
            var live = rig.Raids[rig.Host]; Assert.IsTrue(live.Dev.Used && live.Dev.InfHeat);
            var replay = rig.HostLog.Replay();
            Assert.AreEqual(live.Tick, replay.Tick);
            Assert.AreEqual(live.StateHash(), replay.StateHash(), "the log carries the dev ops");
            Assert.IsTrue(replay.Dev.Used);
        }

        [Test]
        public void Lobby_AProtocol5PeerIsRefused()
        {
            var rig = new Rig(); var ct = rig.Net.Client(rig.Wires[rig.Host]); rig.Run(0.2);
            ct.Send(0, new W(MsgKind.Hello).Str(rig.Cfg.Build ?? HlBuild.Id).I(5).Str("old5").Str("Protocol 5 guest").Done());
            rig.Run(0.5);
            bool rejected = false; while (ct.TryPoll(out var ev)) if (ev.Kind == NetEvKind.Data && new R(ev.Data).Kind == MsgKind.Reject) rejected = true;
            Assert.IsTrue(rejected, "a build without the flag bytes is refused"); Assert.AreEqual(1, rig.Host.Pilots.Count);
            Assert.AreEqual(123, HlBuild.Protocol);   // 5 is the crate pool build, which has no flag bytes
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
        public void Pause_AGuestPauses_BothStopOnTheSameTick_WithNoStallAndNoHostSilence()
        {
            var rig = new Rig(); var c = rig.Add(); rig.StartRaid(); rig.Run(2);
            c.RequestPause(true); rig.Run(0.5);
            Assert.AreEqual(PauseState.Paused, rig.Host.PauseState); Assert.AreEqual(PauseState.Paused, c.PauseState);
            Assert.AreEqual(1, rig.Host.PausedBy); Assert.AreEqual(1, c.PausedBy, "the guest sees who paused");
            int n = rig.Raids[rig.Host].Tick;
            Assert.AreEqual(n, rig.Raids[c].Tick, "both stand on the closed tick N");
            Assert.AreEqual(n, rig.Host.ClosedFrames); Assert.AreEqual(n, c.PausedAtTick);
            for (int s = 0; s < 30; s++)
            {
                rig.Run(1.0);
                Assert.IsFalse(c.Stalled, "no RECONNECTING while paused"); Assert.IsFalse(rig.Host.Stalled);
                Assert.AreEqual(NetPhase.Raid, c.Phase, "no HostSilence: the pings keep flowing");
            }
            Assert.AreEqual(n, rig.Raids[rig.Host].Tick); Assert.AreEqual(n, rig.Raids[c].Tick, "30 s paused: not one tick moved");
            Assert.AreEqual(0, rig.Desyncs);
        }

        [Test]
        public void Pause_EitherPilotResumes_ThroughAThreeSecondCountdown_WithNoBurst()
        {
            var rig = new Rig(); var c = rig.Add(); rig.StartRaid(); rig.Run(2);
            c.RequestPause(true); rig.Run(5);
            int n = rig.Raids[rig.Host].Tick;
            rig.Host.RequestPause(false); rig.Run(0.2);
            Assert.AreEqual(PauseState.Resuming, rig.Host.PauseState); Assert.AreEqual(PauseState.Resuming, c.PauseState, "the host resumed the guest's pause");
            Assert.That(c.ResumeIn, Is.InRange(2.5, 3.0));
            rig.Run(2.5); Assert.AreEqual(n, rig.Raids[c].Tick, "the world stays still through the countdown");
            Assert.IsTrue(rig.RunUntil(() => c.PauseState == PauseState.Running, 1.0));
            rig.Run(1.0);
            int moved = rig.Raids[rig.Host].Tick - n;
            Assert.That(moved, Is.InRange(50, 75), "about a second of ticks a second after the resume: no burst to catch up");
            Assert.IsFalse(c.Stalled);
        }

        [Test]
        public void Pause_APausedRunHashesTickForTickLikeAnUnpausedRun()
        {
            var plain = new Rig(); var pc = plain.Add(); plain.StartRaid(); plain.Run(10);
            var rig = new Rig(); var c = rig.Add(); rig.StartRaid(); rig.Run(3);
            c.RequestPause(true); rig.Run(8); c.RequestPause(false); rig.Run(4);
            rig.Host.RequestPause(true); rig.Run(2); c.RequestPause(false); rig.Run(10);
            AssertSameHashes(rig, rig.Host, c, 5);
            int same = 0;
            foreach (var kv in plain.Hashes[plain.Host]) if (rig.Hashes[rig.Host].TryGetValue(kv.Key, out var h)) { Assert.AreEqual(kv.Value, h, "a pause changed the raid at tick " + kv.Key); same++; }
            Assert.GreaterOrEqual(same, 6, "hashes compared with the unpaused run");
            Assert.AreEqual(0, rig.Desyncs);
        }

        [Test]
        public void Pause_ARejoinWhilePaused_FastForwardsToNAndSitsOnThePause()
        {
            var rig = new Rig(); var c = rig.Add("tok-p"); rig.StartRaid(); rig.Run(3);
            rig.Host.RequestPause(true); rig.Run(0.5);
            int n = rig.Raids[rig.Host].Tick;
            rig.Net.Drop(rig.Wires[c]); rig.Run(2);
            Assert.AreEqual(PauseState.Paused, rig.Host.PauseState, "the host's pause outlives the guest's drop");
            rig.Cl.Remove(c); rig.Raids.Remove(c);
            var back = rig.Add("tok-p"); rig.Run(3);
            Assert.IsTrue(back.Welcomed); Assert.AreEqual(PauseState.Paused, back.PauseState); Assert.AreEqual(0, back.PausedBy);
            Assert.AreEqual(n, rig.Raids[back].Tick, "fast-forwarded to N and stopped there");
            Assert.IsFalse(back.Stalled);
            rig.Host.RequestPause(false); rig.Run(5);
            Assert.Greater(rig.Raids[back].Tick, n);
            AssertSameHashes(rig, rig.Host, back, 1);
        }

        [Test]
        public void Pause_AResyncWhilePaused_LandsOnNAndPaused()
        {
            var rig = new Rig(); var c = rig.Add(); rig.StartRaid(); rig.Run(3);
            c.RequestPause(true); rig.Run(0.5);
            int n = rig.Raids[rig.Host].Tick;
            rig.Wires[c].Send(0, new W(MsgKind.Hash).I(-1).U(0).Done());   // the guest asks for a resync (a gap in its frames)
            rig.Run(2);
            Assert.AreEqual(2, rig.Setups[c], "the guest rebuilt from a second Start");
            Assert.AreEqual(PauseState.Paused, c.PauseState); Assert.AreEqual(n, rig.Raids[c].Tick);
        }

        [Test]
        public void Pause_ThePauserLeaving_StartsTheCountdown_AndTheHostFightsOn()
        {
            var rig = new Rig(); var c = rig.Add(); rig.StartRaid(); rig.Run(2);
            c.RequestPause(true); rig.Run(1);
            int n = rig.Raids[rig.Host].Tick;
            rig.Net.Drop(rig.Wires[c]); rig.Run(0.5);
            Assert.AreEqual(PauseState.Resuming, rig.Host.PauseState);
            rig.Run(4);
            Assert.AreEqual(PauseState.Running, rig.Host.PauseState); Assert.Greater(rig.Raids[rig.Host].Tick, n);
        }

        [Test]
        public void Pause_TheFourthPauseInSixtySecondsIsRefused_AndTheGuestIsTold()
        {
            var rig = new Rig(); var c = rig.Add(); rig.StartRaid(); rig.Run(1);
            for (int i = 0; i < 3; i++) { c.RequestPause(true); rig.Run(0.5); Assert.AreEqual(PauseState.Paused, rig.Host.PauseState); c.RequestPause(false); rig.Run(3.5); }
            int t = rig.Raids[rig.Host].Tick;
            c.RequestPause(true); rig.Run(1);
            Assert.AreEqual(PauseState.Running, rig.Host.PauseState, "the raid runs"); Assert.Greater(rig.Raids[rig.Host].Tick, t);
            Assert.IsTrue(c.Log.Contains(NetErr.PauseLimit + ":"), "the guest hears the pause limit");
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

        [Test]
        public void Pause_ADroppedPilotKeepsTheirSlotThroughALongPause()
        {
            var rig = new Rig(); var c = rig.Add("tok-w"); rig.StartRaid(); rig.Run(2);
            rig.Net.Drop(rig.Wires[c]); rig.Run(10);
            rig.Host.RequestPause(true); rig.Run(70);   // 80 s since the drop, 70 of them paused
            rig.Host.RequestPause(false); rig.Run(4);
            Assert.AreEqual("tok-w", rig.Host.Pilots[1].Token, "the 60 s window does not run while the room is paused");
            rig.Cl.Remove(c); rig.Raids.Remove(c);
            var back = rig.Add("tok-w"); rig.Run(3);
            Assert.IsTrue(back.Welcomed); Assert.IsNull(back.Rejected);
        }

        [Test]
        public void Pause_PastThePausedSecondsAllowance_TheGuestIsRefusedAndTold()
        {
            var rig = new Rig(new NetConfig { PauseAllowance = 5 }); var c = rig.Add(); rig.StartRaid(); rig.Run(1);
            c.RequestPause(true); rig.Run(7);
            Assert.AreNotEqual(PauseState.Paused, rig.Host.PauseState, "past the allowance the pause counts down by itself");
            rig.Run(4); Assert.AreEqual(PauseState.Running, rig.Host.PauseState);
            c.RequestPause(true); rig.Run(1);
            Assert.AreEqual(PauseState.Running, rig.Host.PauseState, "the raid keeps running");
            Assert.IsTrue(c.Log.Contains(NetErr.PauseTimeUsed + ":"), "the guest hears why");
            rig.Host.RequestPause(true); rig.Run(0.5);
            Assert.AreEqual(PauseState.Paused, rig.Host.PauseState, "the host has their own allowance");
        }

        [Test]
        public void Pause_ANewRaidStartsRunning()
        {
            var rig = new Rig(new NetConfig { Countdown = 0.2 }); var c = rig.Add(); rig.StartRaid(); rig.Run(1);
            rig.Host.RequestPause(true); rig.Run(0.5);
            rig.Host.EndRaid(); c.EndRaid();
            Assert.AreEqual(PauseState.Running, rig.Host.PauseState); Assert.AreEqual(PauseState.Running, c.PauseState);
        }
    }
}
