using System;
using System.Collections.Generic;
using Hardlight.Netplay;
using Hardlight.Sim;
using NUnit.Framework;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // NetCore cases that step a raid on both machines (frames, rejoin, desync, after-raid lobby, dev ops, flags). Split from NetCoreTests so utest can
    // shard them; the shared Rig and helpers are in NetCoreTestBase.
    public class NetCoreRaidTests : NetCoreTestBase
    {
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

        [Test]
        public void AGuest_ReDerivesTheDevRoom_FromTheTuneItReceives_NotTheBitAlone()
        {
            // Sandbox 8a fix pass (exploit-hunter EX-1): a patched host sends a tuned raid with the dev-room bit off; the guest's room is dev anyway
            var tuned = new RaidSetup { Seed = 7, DistrictSeed = HlTune.Seed, Level = 1, Players = 2, Loadouts = new[] { Loadout.Starter(), Loadout.Starter() },
                Move = HlMoveTune.Default.With(m => { m.PingDmg = 5f; m.BwRegen = 50f; }), DevRoom = false };
            var back = new R(new W(MsgKind.Start).Setup(tuned).Done()).Setup();
            Assert.IsFalse(back.DevRoom, "the bit the host sent");
            Assert.IsTrue(NetHost.GuestDevRoom(back), "the guest's own check");
            var plain = new RaidSetup { Seed = 7, DistrictSeed = HlTune.Seed, Level = 1, Players = 2, Loadouts = new[] { Loadout.Starter(), Loadout.Starter() } };
            Assert.IsFalse(NetHost.GuestDevRoom(new R(new W(MsgKind.Start).Setup(plain).Done()).Setup()), "a clean setup stays clean");
            plain.DevRoom = true;
            Assert.IsTrue(NetHost.GuestDevRoom(new R(new W(MsgKind.Start).Setup(plain).Done()).Setup()), "the bit alone still counts");
            Assert.IsFalse(NetHost.GuestDevRoom(null));
        }

        [Test]
        public void APartsTunedSetup_IsADevRoom_OnTheHostAndOnTheGuest_EvenWithTheBitOff()
        {
            // Sandbox 8c (exploit-hunter EX-3): a part override rides the Setup's tune, so DevSetup and the guest's own check see it
            var tuned = new RaidSetup { Seed = 7, DistrictSeed = HlTune.Seed, Level = 1, Players = 2, Loadouts = new[] { Loadout.Starter(), Loadout.Starter() },
                Move = HlMoveTune.Default.With(m => { m.TrySet("part.mk1.Power", 90f); m.TrySet("part.jets.Armor", 150f); }), DevRoom = false };
            Assert.IsTrue(NetHost.DevSetup(tuned), "the host marks its own room");
            var back = new R(new W(MsgKind.Start).Setup(tuned).Done()).Setup();
            Assert.IsFalse(back.DevRoom, "the bit the host sent");
            Assert.IsTrue(NetHost.GuestDevRoom(back), "the guest re-derives it from the parts it received");
            Assert.IsFalse(NetHost.DevSetup(new RaidSetup { Move = HlMoveTune.Default.With(_ => { }) }), "an empty parts tune is no dev room");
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
        public void GuestDrop_HostIdlesTheirMechAndTheRaidGoesOn()
        {
            var rig = new Rig(); var c = rig.Add(); rig.StartRaid(); rig.Run(2);
            rig.Net.Drop(rig.Wires[c]); rig.Run(0.5);
            Assert.IsFalse(rig.Host.Pilots[1].Connected);
            Assert.AreEqual(default(PilotInput), rig.Host.LastClosed[1], "a gone pilot stands idle");
            int t = rig.Host.ClosedFrames; rig.Run(1); Assert.Greater(rig.Host.ClosedFrames, t);
        }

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
        public void Rejoin_InTheLobby_ThePilotComingBackBeforeTheTransportNoticedTheDeathTakesTheirSeat()
        {
            var rig = new Rig(); var c = rig.Add("tok-l"); rig.Run(2);
            var back = rig.Add("tok-l"); rig.Run(4);      // the old wire was never dropped
            Assert.IsTrue(back.Welcomed); Assert.AreEqual(1, back.LocalSlot, "same pilot, same seat");
            Assert.IsNull(back.Rejected); Assert.AreEqual(2, rig.Host.Pilots.Count);
        }

        [Test]
        public void Rejoin_ANewPersonCannotJoinARaidInProgress()
        {
            var rig = new Rig(); rig.Add("a"); rig.StartRaid();
            var late = rig.Add("stranger"); rig.Run(1);
            Assert.AreEqual(NetErr.RaidInProgress, late.Rejected);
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
    }
}
