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
    public class NetCoreSyncTests : NetCoreTestBase
    {
        // ---- frames

        [Test]
        public void Frames_TwoRaidsEndWithEqualStateHash()
        {
            var rig = new Rig(); var c = rig.Add(); rig.StartRaid();
            rig.Run(8);
            Assert.GreaterOrEqual(rig.Raids[rig.Host].Tick, 400);
            AssertSameHashes(rig, rig.Host, c, 5);
            Assert.AreEqual(0, rig.Desyncs);
        }

        // GDD-D168: the guest winches through its own inputs: it fires the ring on a full bar (topped up on both raids on one tick), the
        // cable latches a drone kept on its aim line, and its RMB clicks reel it. Both machines see the same latch and pulses and keep
        // equal hashes every tick.
        [Test]
        public void Frames_AGuestsWinchReelKeepsTheHashesEqual()
        {
            var rig = new Rig(); var c = rig.Add(lo: Winch()); rig.StartRaid();
            int t0 = Math.Max(rig.Raids[rig.Host].Tick + 20, 80);
            bool started = false;
            rig.GuestButtons = () =>
            {   // the guest's own view of its mech, as a player would read the HUD
                if (!rig.Raids.TryGetValue(c, out var gr)) return 0;
                var g = gr.Mechs[1];
                if (g.WinchOn != 0) return g.WinchHeld ? (byte)0 : PilotInput.Heavy;   // click, click
                if (g.Ring >= 0) return g.Ring < 0.95f ? PilotInput.Heavy : (byte)0;   // hold to the target, release
                if (!started && gr.Tick >= t0 && g.Atb >= gr.Rules.AtbFill) { started = true; return PilotInput.Heavy; }
                return 0;
            };
            rig.Probe = r =>
            {
                var g = r.Mechs[1];
                if (r.Tick == t0) g.Atb = r.Rules.AtbFill;
                if (r.Tick >= t0 && g.WinchOn == 0 && (r.Tick == t0 || g.Ring >= 0))
                {   // a drone 15 m down the guest's aim line, kept there until the cable flies
                    Raid.Muzzle(g, out float tx, out float ty, out float tz);
                    float dx = g.AimX - tx, dy = g.AimY - ty, dz = g.AimZ - tz, d = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
                    Enemy e = null; foreach (var q in r.Enemies) if (q.Alive && q.Hp == 5001) e = q;
                    if (e == null) { e = r.SpawnAt(EnemyKind.Drone, false, tx, tz); e.Hp = e.MaxHp = 5001; }
                    e.Dropping = false; e.X = tx + dx / d * 15f; e.Y = ty + dy / d * 15f; e.Z = tz + dz / d * 15f; e.Cd = 999; e.KnockT = 0;
                }
                return g.WinchOn * 10 + g.WinchLeft;
            };
            Assert.IsTrue(rig.RunUntil(() => rig.Raids[rig.Host].Tick > t0 + 240 && rig.Raids[c].Tick > t0 + 240, 12), "both raids ran past the latch");
            bool latched = false, pulsed = false;
            for (int t = t0; t <= t0 + 240; t++)
            {
                Assert.AreEqual(rig.Probes[rig.Host][t], rig.Probes[c][t], "the same winch state at tick " + t);
                int v = rig.Probes[rig.Host][t]; if (v >= 10) latched = true; if (v >= 10 && v % 10 < HlTune.WinchPulses) pulsed = true;
            }
            Assert.IsTrue(latched, "the guest latched"); Assert.IsTrue(pulsed, "and reeled");
            AssertSameHashesFrom(rig, rig.Host, c, t0);
            Assert.AreEqual(0, rig.Desyncs);
        }

        // G: a Tandem and a revive on the same ticks on both machines (the same change applied to each raid as it steps, as the PlayMode
        // extract test does): the two raids keep equal hashes through both, and both see the same result.
        [Test]
        public void Frames_ATandemAndAReviveKeepTheHashesEqual()
        {
            var rig = new Rig { RulesFor = RulesProfile.Default.With(q => q.ReviveAtClear = true) }; var c = rig.Add(); rig.StartRaid();   // GDD-D152: the revive rule path, on, on both machines
            int t0 = Math.Max(rig.Raids[rig.Host].Tick + 20, 80);   // wave 1 is on (it begins at tick 60)
            rig.Probe = r =>
            {
                if (r.Tick == t0) { var w = r.SpawnAt(EnemyKind.Walker, false, r.Mechs[0].X + 25, r.Mechs[0].Z); w.Dropping = false; w.Hp = w.MaxHp = 5000; r.hitEnemy(w, r.Move.PileDmg, 0, HitKind.Heavy, Grade.Perfect); }
                if (r.Tick == t0 + 30) foreach (var e in r.Enemies) if (e.PerfBy == 0) r.hitEnemy(e, r.Move.PileDmg, 1, HitKind.Heavy, Grade.Perfect);
                if (r.Tick == t0 + 60) { r.Mechs[1].Dead = true; r.Mechs[1].Armor = 0; r.Mechs[0].Scrap = 100; r.Scraps.Clear(); r.Queue.Clear(); r.ClearEnemies(); }
                if (r.Tick == t0 + 61) r.DevSpliceRelay(0, 0);   // GDD-D209: no wave clears in an Uplink raid; the revive comes at a splice (the same tick on both machines)
                return r.Mechs[1].Dead ? 1 : 0;
            };
            Assert.IsTrue(rig.RunUntil(() => rig.Raids[rig.Host].Tick > t0 + 120 && rig.Raids[c].Tick > t0 + 120, 8), "both raids ran past the revive");
            foreach (var r in new[] { rig.Raids[rig.Host], rig.Raids[c] })
            {
                Assert.AreEqual(1, r.Stats.Total(1).Tandems, "the guest's Perfect chained on the host's");
                Assert.IsFalse(r.Mechs[1].Dead, "the guest is back after the splice"); Assert.AreEqual(1, r.Stats.Total(0).Revives);
                Assert.AreEqual(Revive.Price(r.Rules, r.LevelNo), r.Stats.Total(0).ReviveSpent, "the host paid");
            }
            Assert.AreEqual(1, rig.Probes[rig.Host][t0 + 60]); Assert.AreEqual(0, rig.Probes[rig.Host][t0 + 61], "revived on the next tick's splice");
            AssertSameHashesFrom(rig, rig.Host, c, t0);
            Assert.AreEqual(0, rig.Desyncs);
        }

        // GDD-D166: the guest holds E at a vault door through the wire (the Ext byte's Use bit); both machines crack it on the same tick and keep equal hashes.
        [Test]
        public void Frames_AGuestsHoldAtAVaultCracksItOnBothMachines()
        {
            var rig = new Rig { GuestUse = true }; var c = rig.Add(); rig.StartRaid();
            Assert.Greater(rig.Raids[rig.Host].Vaults.Count, 1, "an Undercity raid has its vaults");
            rig.Probe = r =>
            {
                var v = r.Vaults[1]; var m = r.Mechs[1];
                m.X = v.X; m.Z = v.Z; m.Y = v.Floor; m.Vx = m.Vz = 0;   // the guest stands at the door after every step, on both machines
                return v.Cracked ? 1 : 0;
            };
            Assert.IsTrue(rig.RunUntil(() => rig.Raids[rig.Host].Vaults[1].Cracked && rig.Raids[c].Vaults[1].Cracked, 8), "cracked on both");
            int t0 = rig.Raids[rig.Host].Vaults[1].CrackedTick;
            Assert.AreEqual(t0, rig.Raids[c].Vaults[1].CrackedTick, "the same tick");
            Assert.AreEqual(1, rig.Raids[c].Vaults[1].CrackedBy, "by the guest");
            rig.Run(2);
            AssertSameHashesFrom(rig, rig.Host, c, t0);
            Assert.AreEqual(0, rig.Desyncs);
        }

        [Test]
        public void Frames_StaySyncedWithDelayJitterAndLoss()
        {
            var rig = new Rig(); rig.Net.OneWay = 0.05; rig.Net.Jitter = 0.04; rig.Net.LossChance = 0.15;
            var c = rig.Add(); rig.StartRaid(); rig.Run(10);
            AssertSameHashes(rig, rig.Host, c, 6);
            Assert.AreEqual(0, rig.Desyncs, "late and resent messages never change what the host decided");
        }

        [Test]
        public void Frames_ALateInputIsRepeatedNotWaitedFor()
        {
            var rig = new Rig(); rig.Net.OneWay = 0.012; var c = rig.Add(); rig.StartRaid(); rig.Run(1.0);
            rig.Net.OneWay = 0.35;                                     // the link goes slow: inputs now miss their tick
            int before = rig.Host.ClosedFrames; rig.Run(2.0);
            Assert.GreaterOrEqual(rig.Host.ClosedFrames - before, 110, "the host clock never waited for the slow guest");
            rig.Net.OneWay = 0.012; rig.Run(3.0);
            AssertSameHashes(rig, rig.Host, c, 3);
        }

        [Test]
        public void Frames_TheGuestStallsWhenFramesStop_AndRecoversWhenTheyReturn()
        {
            var rig = new Rig(); var c = rig.Add(); rig.StartRaid(); rig.Run(1.0);
            Assert.IsFalse(c.Stalled);
            rig.Silent.Add(rig.Host); rig.Run(0.6);
            Assert.IsTrue(c.Stalled, "no frame for 250 ms reads as Reconnecting");
            rig.Silent.Clear(); rig.Run(1.0); Assert.IsFalse(c.Stalled);
        }

        [Test]
        public void Frames_TheHostsPingReachesTheGuestAndSetsTheDelay()
        {
            var rig = new Rig(); rig.Net.OneWay = 0.04; var c = rig.Add(); rig.Run(3.0);
            Assert.That(c.PingMs, Is.InRange(60, 140));
            rig.StartRaid(); Assert.GreaterOrEqual(rig.Host.DelayTicks, 6);
        }

        // ---- leaving

        [Test]
        public void HostLeft_ACleanQuitTellsTheGuest()
        {
            var rig = new Rig(); var c = rig.Add(); rig.StartRaid(); rig.Run(1);
            rig.Host.Leave(); rig.Run(0.5);
            Assert.AreEqual(NetPhase.Ended, c.Phase); Assert.AreEqual(NetErr.HostLeft, c.EndReason);
        }

        [Test]
        public void HostLeft_AVanishedHostIsCaughtAfterFiveSeconds()
        {
            var rig = new Rig(); var c = rig.Add(); rig.StartRaid(); rig.Run(1);
            rig.Silent.Add(rig.Host); rig.Run(4.0); Assert.AreEqual(NetPhase.Raid, c.Phase, "not yet");
            rig.Run(1.6); Assert.AreEqual(NetErr.HostLeft, c.EndReason);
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
        public void StartHandoff_AHostBuildLongerThanFiveSecondsDoesNotDropTheGuest()
        {
            var rig = new Rig(); var c = StartWithHostBuild(rig, 12.0);   // a slow web host: well past HostSilence
            Assert.AreEqual(NetPhase.Raid, c.Phase, "the guest still waits for the host's first frame");
            Assert.IsTrue(c.InStartHandoff);
            rig.Run(3.0);
            Assert.AreEqual(NetPhase.Raid, c.Phase); Assert.IsFalse(c.InStartHandoff, "the host's first frame ends the wait");
            Assert.GreaterOrEqual(c.LastHandoff, 11.9, "the wait is measured (the HLNET start handoff log line)");
            Assert.AreEqual(NetErr.None, c.EndReason);
            AssertSameHashes(rig, rig.Host, c, 1);
        }

        [Test]
        public void StartHandoff_EndsAtTheFirstFrame_ThenFiveSecondsOfSilenceIsAHostLeft()
        {
            var rig = new Rig(); var c = StartWithHostBuild(rig, 6.0); rig.Run(1.0);
            Assert.IsFalse(c.InStartHandoff); Assert.AreEqual(rig.Cfg.HostSilence, c.SilenceLimit);
            rig.Silent.Add(rig.Host); rig.Run(4.0); Assert.AreEqual(NetPhase.Raid, c.Phase, "not yet");
            rig.Run(1.6); Assert.AreEqual(NetErr.HostLeft, c.EndReason);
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
        public void GuestDrop_HostIdlesTheirMechAndTheRaidGoesOn()
        {
            var rig = new Rig(); var c = rig.Add(); rig.StartRaid(); rig.Run(2);
            rig.Net.Drop(rig.Wires[c]); rig.Run(0.5);
            Assert.IsFalse(rig.Host.Pilots[1].Connected);
            Assert.AreEqual(default(PilotInput), rig.Host.LastClosed[1], "a gone pilot stands idle");
            int t = rig.Host.ClosedFrames; rig.Run(1); Assert.Greater(rig.Host.ClosedFrames, t);
        }

        // ---- desync

        [Test]
        public void Desync_OneCorruptedStateTripsTheCheckWarnsAndResyncs()
        {
            var rig = new Rig(); var c = rig.Add(); rig.StartRaid(); rig.Run(2.5);
            var warned = new List<NetErr>(); rig.Host.Note += (e, t) => warned.Add(e);
            rig.Raids[c].Mechs[1].Armor -= 7;                          // the guest's game drifts
            rig.Run(3.0);
            Assert.GreaterOrEqual(rig.Desyncs, 1); CollectionAssert.Contains(warned, NetErr.Desync);
            Assert.AreEqual(120 * 2, rig.LastDesync.LastInputs.Count, "the report carries the last 120 inputs");
            Assert.AreEqual(NetPhase.Raid, rig.Host.Phase);
            rig.Run(4.0);
            AssertSameHashes(rig, rig.Host, c, 3);                     // the rejoin path put them back in step
        }

        [Test]
        public void Desync_ASecondMismatchWithinThirtySecondsEndsTheRoom()
        {
            var rig = new Rig(); var c = rig.Add(); rig.StartRaid(); rig.Run(2.5);
            rig.Raids[c].Mechs[1].Armor -= 7; rig.Run(3.0); Assert.AreEqual(1, rig.Desyncs);
            rig.Run(2.0); rig.Raids[c].Mechs[1].Armor -= 7; rig.Run(3.0);
            Assert.AreEqual(NetPhase.Ended, rig.Host.Phase); Assert.AreEqual(NetErr.DesyncEnd, rig.Host.EndReason);
        }
    }
}
