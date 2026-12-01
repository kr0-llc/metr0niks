using System;
using System.Collections.Generic;
using Hardlight.Netplay;
using Hardlight.Sim;
using NUnit.Framework;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // The host, the client and the frame protocol over the loopback wire, on a fake clock. Each machine steps its own
    // Raid only from frames, exactly as the game does.
    public class NetCoreTests
    {
        sealed class Rig
        {
            public double T = 100; public LoopbackNet Net; public NetHost Host; public readonly List<NetClient> Cl = new List<NetClient>();
            public readonly Dictionary<NetPeer, Raid> Raids = new Dictionary<NetPeer, Raid>();
            public readonly Dictionary<NetPeer, Dictionary<int, ulong>> Hashes = new Dictionary<NetPeer, Dictionary<int, ulong>>();
            public readonly List<NetPeer> Silent = new List<NetPeer>();      // peers that stop pumping (a frozen machine)
            public readonly Dictionary<NetPeer, LoopbackTransport> Wires = new Dictionary<NetPeer, LoopbackTransport>();
            public NetConfig Cfg = new NetConfig();
            public DesyncReport LastDesync; public int Desyncs;
            public int EndAt = -1; public bool EndOnlyHost;                   // the raid "leaves Playing" at this tick on every machine: each calls its own EndRaid
            public byte HostEnd;                                             // round 4: how the host's raid ended (NetHost.RecordEnd before its EndRaid; 0 none)
            public readonly Dictionary<NetPeer, int> Setups = new Dictionary<NetPeer, int>();
            public readonly Dictionary<NetPeer, RaidSetup> SetupOf = new Dictionary<NetPeer, RaidSetup>();   // the last Setup each machine built from (TDD-D50 c)
            // co-op dev: the host's console stamps one of these into each of its next inputs (as HlRunner.SampleLocal does); a guest's
            // input carries GuestDev on every tick (a hacked guest). GodAt is the first tick each machine's raid had god on; Probe counts per tick.
            public readonly Queue<PilotInput> HostDev = new Queue<PilotInput>();
            public PilotInput? GuestDev;
            public Func<byte> GuestButtons;                                  // GDD-D168: extra buttons OR'ed into the guest's next sample (the winch test's clicks)
            public bool GuestUse;                                            // GDD-D166: the guest holds E (the Ext byte's Use bit) on every input
            public readonly Dictionary<NetPeer, int> GodAt = new Dictionary<NetPeer, int>();
            public Func<Raid, int> Probe;
            public readonly Dictionary<NetPeer, Dictionary<int, int>> Probes = new Dictionary<NetPeer, Dictionary<int, int>>();
            public RulesProfile RulesFor;                                    // set by a test: the rules every machine builds with (the wire carries only the GDD-D133 switch), e.g. ReviveAtClear on (GDD-D152)
            public InputLog HostLog;                                         // every frame the host stepped, from its own Setup
            // the crew Flag (protocol 6): a press queued for the host's or the guest's next sample; each machine feeds its own FlagBoard
            public readonly Queue<PilotInput> HostFlag = new Queue<PilotInput>(), GuestFlag = new Queue<PilotInput>();
            public readonly Dictionary<NetPeer, Hardlight.Runtime.FlagBoard> Boards = new Dictionary<NetPeer, Hardlight.Runtime.FlagBoard>();
            int n1, n2;

            public Rig(NetConfig cfg = null)
            {
                if (cfg != null) Cfg = cfg;
                Net = new LoopbackNet(() => T);
                var ht = Net.Host(); Host = new NetHost(ht, () => T, Cfg); Wires[Host] = ht;
                Host.LocalSampler = () =>
                {
                    var p = PilotInput.Make(1, 0, 100, 1, 100, (byte)(n1++ % 50 < 10 ? PilotInput.Fire : 0));
                    if (HostDev.Count > 0) { var d = HostDev.Dequeue(); p = p.WithDev(d.DevFlags, d.DevOp, d.DevArg); }
                    if (HostFlag.Count > 0) { var fl = HostFlag.Dequeue(); p = p.WithFlag(fl.Flag, fl.FlagId); }
                    return p;
                };
                Host.OnDesync = r => { LastDesync = r; Desyncs++; };
                Host.SetLocal("Host", 1, 5, Loadout.Starter());
            }

            public NetClient Add(string token = "tok1", string build = null, int highest = 5, Loadout lo = null, string math = null, string map = null)
            {
                var ct = Net.Client(Wires[Host]);
                var c = new NetClient(ct, () => T, token, "Guest " + token, build == null && math == null && map == null ? Cfg : new NetConfig { Build = build ?? Cfg.Build, MathTag = math ?? Cfg.MathTag, MapTag = map ?? Cfg.MapTag });
                c.LocalSampler = () =>
                {
                    var p = PilotInput.Make(0, 1, 100, 1, 100, (byte)((n2++ % 70 < 20 ? PilotInput.Fire : 0) | (GuestButtons != null ? GuestButtons() : 0)));
                    if (GuestFlag.Count > 0) { var fl = GuestFlag.Dequeue(); p = p.WithFlag(fl.Flag, fl.FlagId); }
                    if (GuestUse) p = p.WithUse(true);
                    return GuestDev is PilotInput d ? p.WithDev(d.DevFlags, d.DevOp, d.DevArg) : p;
                };
                c.SetLocal("Guest " + token, 1, highest, lo ?? Loadout.Starter());
                Cl.Add(c); Wires[c] = ct; return c;
            }

            IEnumerable<NetPeer> All() { yield return Host; foreach (var c in Cl) yield return c; }

            public void Run(double seconds)
            {
                for (double end = T + seconds; T < end; )
                {
                    T += 1.0 / 60; foreach (var p in new List<NetPeer>(All())) { if (!Silent.Contains(p)) p.Pump(); StepPeer(p); }
                }
            }

            public bool RunUntil(Func<bool> done, double max)
            {
                for (double end = T + max; T < end; ) { Run(1.0 / 60); if (done()) return true; }
                return done();
            }

            void StepPeer(NetPeer p)
            {
                if (p.TakeSetup(out var s)) { if (RulesFor != null) s.Rules = RulesFor; SetupOf[p] = s; if (p is NetHost) HostLog = s.NewLog(); Setups[p] = (Setups.TryGetValue(p, out var k) ? k : 0) + 1; Raids[p] = s.Build(); if (!Hashes.ContainsKey(p)) Hashes[p] = new Dictionary<int, ulong>(); else Hashes[p].Clear(); }
                if (!Raids.TryGetValue(p, out var r)) return;
                while (p.TryNextFrame(out var f))
                {
                    if (p is NetHost) HostLog.Record(f);
                    r.Step(f); r.Events.Clear();
                    if (!Boards.TryGetValue(p, out var board)) Boards[p] = board = new Hardlight.Runtime.FlagBoard();
                    board.Feed(r.Tick, f, r);
                    if (r.Dev.God && !GodAt.ContainsKey(p)) GodAt[p] = r.Tick;
                    if (Probe != null) { if (!Probes.ContainsKey(p)) Probes[p] = new Dictionary<int, int>(); Probes[p][r.Tick] = Probe(r); }
                    var rr = r; var pp = p;
                    p.AfterStep(r.Tick, () => { var h = rr.StateHash(); Hashes[pp][rr.Tick] = h; return h; });
                    if (EndAt > 0 && r.Tick >= EndAt) { if (p is NetHost h) { if (HostEnd != 0) h.RecordEnd(HostEnd, r.CrackdownPts); h.EndRaid(); break; } else if (!EndOnlyHost) { ((NetClient)p).EndRaid(); break; } }
                }
            }

            // both in the lobby, ready, and the countdown run: the raid is on
            public void StartRaid()
            {
                Host.SetReady(true); foreach (var c in Cl) c.SetReady(true);
                Run(0.5); Assert.IsTrue(Host.RequestStart(), "the host can start when all are ready");
                Assert.IsTrue(RunUntil(() => Host.Phase == NetPhase.Raid && Raids.ContainsKey(Cl[0]), 8), "the countdown ends in a raid");
            }
        }

        static void AssertSameHashes(Rig rig, NetPeer a, NetPeer b, int atLeast = 3)
        {
            int same = 0;
            foreach (var kv in rig.Hashes[a]) if (rig.Hashes[b].TryGetValue(kv.Key, out var h)) { Assert.AreEqual(kv.Value, h, "StateHash differs at tick " + kv.Key); same++; }
            Assert.GreaterOrEqual(same, atLeast, "hashes compared");
        }

        // every hash both machines have from tick `from` on is equal, and there is at least one
        static void AssertSameHashesFrom(Rig rig, NetPeer a, NetPeer b, int from)
        {
            int same = 0;
            foreach (var kv in rig.Hashes[a]) if (kv.Key >= from && rig.Hashes[b].TryGetValue(kv.Key, out var h)) { Assert.AreEqual(kv.Value, h, "StateHash differs at tick " + kv.Key); same++; }
            Assert.GreaterOrEqual(same, 1, "a hash compared at or after tick " + from);
        }

        static PilotInput Dev(byte flags, byte op = 0, short arg = 0) => default(PilotInput).WithDev((byte)(DevOps.Set | flags), op, arg);

        // ---- messages and buffers

        [Test]
        public void Messages_PilotInputAndSetupRoundTrip()
        {
            var inp = PilotInput.Make(0.5f, -1f, 12.5f, 3f, -7.25f, PilotInput.Fire | PilotInput.Dash).WithPower(Power.Blackout, 10, 2, 30);
            var back = new R(new W(MsgKind.Input).Input(inp).Done()); Assert.AreEqual(MsgKind.Input, back.Kind); Assert.AreEqual(inp, back.Input());
            var lo = Loadout.Starter(); lo.Fitted[(int)Parts.Get("cryo").Slot] = "cryo"; lo.Wear["cryo"] = 0.25f; lo.Mk["cryo"] = 2;
            var s = new RaidSetup { Seed = 4242, DistrictSeed = HlTune.Seed, Level = 3, Players = 2, Plan = LevelPlan.For(4242, 3), Loadouts = new[] { Loadout.Starter(), lo } };
            var s2 = new R(new W(MsgKind.Start).Setup(s).Done()).Setup();
            Assert.AreEqual(3, s2.Level); Assert.AreEqual(s.Plan.Contract, s2.Plan.Contract); Assert.AreEqual(s.Plan.Twist, s2.Plan.Twist);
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
            Assert.AreEqual(3, back.Level); Assert.AreEqual(s.Plan.Contract, back.Plan.Contract);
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

        static Rig OpRoom(int hostOp, int hostCrack, int guestOp, int guestCrack, out NetClient c)
        {
            var rig = new Rig(new NetConfig { Countdown = 0.2 });
            rig.Host.SetLocal("Host", 1, 5, Loadout.Starter(), hostOp, hostCrack);
            c = rig.Add(); c.SetLocal("Guest tok1", 1, 5, Loadout.Starter(), guestOp, guestCrack);
            rig.Host.SetOp(2, 0, (byte)StepKind.Convoy, 2); rig.Run(0.5);
            return rig;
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
            var plan = new LevelPlan { Level = 1, Contract = Contract.WreckingCrew, Condition = Condition.ScrapStorm, Twist = Twist.None };
            var rig = new Rig(); rig.Host.PlanSource = () => plan; var c = rig.Add(); rig.StartRaid(); rig.Run(2);
            var g = rig.Raids[c].Plan;
            Assert.AreEqual(Contract.WreckingCrew, g.Contract); Assert.AreEqual(Condition.ScrapStorm, g.Condition); Assert.AreEqual(Twist.None, g.Twist);
            Assert.AreEqual(Twist.None, rig.Raids[rig.Host].Plan.Twist, "the host plays its own roll");
            AssertSameHashes(rig, rig.Host, c, 2); Assert.AreEqual(0, rig.Desyncs);
        }

        [Test]
        public void Setup_WithNoPlanSource_KeepsTheClimbsDraw()
        {
            var rig = new Rig(); rig.Host.PlanSource = () => null; rig.Add(); rig.StartRaid();
            var want = LevelPlan.For(rig.Host.Seed, rig.SetupOf[rig.Host].Level);
            Assert.AreEqual(want.Contract, rig.SetupOf[rig.Cl[0]].Plan.Contract); Assert.AreEqual(want.Twist, rig.SetupOf[rig.Cl[0]].Plan.Twist);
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

        static Loadout Winch() { var l = Loadout.Starter(); l.Fitted[(int)Parts.Get("winch").Slot] = "winch"; return l; }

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

        // ---- QA-1 (2026-11-30): the host builds the raid on its main thread right after the Start and is silent for seconds

        // the countdown runs out and the host sends the Start; then the host "builds" (does not pump) for `seconds`
        static NetClient StartWithHostBuild(Rig rig, double seconds)
        {
            var c = rig.Add(); rig.Host.SetReady(true); c.SetReady(true); rig.Run(0.5);
            Assert.IsTrue(rig.Host.RequestStart());
            Assert.IsTrue(rig.RunUntil(() => rig.Host.Phase == NetPhase.Raid, 8), "the countdown ends");
            rig.Silent.Add(rig.Host); rig.Run(seconds); rig.Silent.Clear();
            return c;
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
    
        // ---- the lobby after a raid (kr0, 2026-11-07: "after finishing a raid and going back to the garage both players are
        // basically disconnected; the lobby should continue")

        static void EndBoth(Rig rig, NetClient c, int at)
        {
            rig.EndAt = at;
            Assert.IsTrue(rig.RunUntil(() => rig.Host.Phase == NetPhase.Lobby && c.Phase == NetPhase.Lobby, 10), "both machines end the raid");
            rig.EndAt = -1;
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

        // ---- GDD-D158 round 4 (exploit-hunter EX-1, EX-2): the host records how its raid ended for each guest; a rejoin takes it

        static NetClient DropThenRejoinAfterTheEnd(Rig rig, string token, byte end)
        {
            var c = rig.Add(token); rig.Host.SetOp(2, 2, (byte)StepKind.Strike, 2); rig.Run(0.5);
            rig.StartRaid(); rig.Run(1);
            rig.Net.Drop(rig.Wires[c]); rig.Run(0.5);                       // the guest pulls the cable (or its game crashes)
            rig.HostEnd = end; rig.EndAt = rig.Raids[rig.Host].Tick + 10;
            Assert.IsTrue(rig.RunUntil(() => rig.Host.Phase == NetPhase.Lobby, 5)); rig.EndAt = -1;
            var again = rig.Add(token);                                      // the same token: a rejoin, or a restarted game
            Assert.IsTrue(rig.RunUntil(() => again.Welcomed && again.HostInLobby, 4));
            return again;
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

        // ---- co-op dev console (the host's dev bytes ride its own input; protocol 4)

        [Test]
        public void Messages_DevBytesRoundTrip()
        {
            var inp = PilotInput.Make(0.5f, 0, 10, 2, 10, PilotInput.Fire).WithDev((byte)(DevOps.Set | DevOps.God | DevOps.InfAmmo), DevOps.Spawn, DevOps.PackSpawn(EnemyKind.Walker, true, 5));
            var back = new R(new W(MsgKind.Input).Input(inp).Done()).Input();
            Assert.AreEqual(inp, back); Assert.AreEqual(inp.DevArg, back.DevArg);
            Assert.AreEqual(117, HlBuild.Protocol, "a dev byte in each input is a message change (4), the crate pool in each loadout another (5), the flag bytes another (6), the Ext byte another (7), the boss switch bit another (8), DetMath and the fingerprint another (9), the Warden another (10), the mission tune and the raid spec another (11)");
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

        // ---- the crew Flag (GDD-D91; protocol 6): view-only bytes in each input, the same board on every machine

        static Hardlight.Runtime.Flag FirstFlag(Rig rig, NetPeer p) => rig.Boards.TryGetValue(p, out var b) && b.Count > 0 ? b.Live[0] : null;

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

        [Test]
        public void Lobby_AProtocol5PeerIsRefused()
        {
            var rig = new Rig(); var ct = rig.Net.Client(rig.Wires[rig.Host]); rig.Run(0.2);
            ct.Send(0, new W(MsgKind.Hello).Str(rig.Cfg.Build ?? HlBuild.Id).I(5).Str("old5").Str("Protocol 5 guest").Done());
            rig.Run(0.5);
            bool rejected = false; while (ct.TryPoll(out var ev)) if (ev.Kind == NetEvKind.Data && new R(ev.Data).Kind == MsgKind.Reject) rejected = true;
            Assert.IsTrue(rejected, "a build without the flag bytes is refused"); Assert.AreEqual(1, rig.Host.Pilots.Count);
            Assert.AreEqual(117, HlBuild.Protocol);   // 5 is the crate pool build, which has no flag bytes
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
