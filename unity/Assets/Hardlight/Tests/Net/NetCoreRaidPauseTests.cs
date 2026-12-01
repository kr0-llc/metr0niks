using System;
using System.Collections.Generic;
using Hardlight.Netplay;
using Hardlight.Sim;
using NUnit.Framework;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // NetCore co-op pause cases that step a raid (GDD-D139, protocol 17). Split from NetCoreTests so utest can shard them.
    public class NetCoreRaidPauseTests : NetCoreTestBase
    {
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
