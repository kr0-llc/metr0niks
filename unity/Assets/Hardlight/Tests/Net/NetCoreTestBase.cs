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
    public abstract class NetCoreTestBase
    {
        protected sealed class Rig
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

        protected static void AssertSameHashes(Rig rig, NetPeer a, NetPeer b, int atLeast = 3)
        {
            int same = 0;
            foreach (var kv in rig.Hashes[a]) if (rig.Hashes[b].TryGetValue(kv.Key, out var h)) { Assert.AreEqual(kv.Value, h, "StateHash differs at tick " + kv.Key); same++; }
            Assert.GreaterOrEqual(same, atLeast, "hashes compared");
        }

        // every hash both machines have from tick `from` on is equal, and there is at least one
        protected static void AssertSameHashesFrom(Rig rig, NetPeer a, NetPeer b, int from)
        {
            int same = 0;
            foreach (var kv in rig.Hashes[a]) if (kv.Key >= from && rig.Hashes[b].TryGetValue(kv.Key, out var h)) { Assert.AreEqual(kv.Value, h, "StateHash differs at tick " + kv.Key); same++; }
            Assert.GreaterOrEqual(same, 1, "a hash compared at or after tick " + from);
        }

        protected static PilotInput Dev(byte flags, byte op = 0, short arg = 0) => default(PilotInput).WithDev((byte)(DevOps.Set | flags), op, arg);

        protected static Rig OpRoom(int hostOp, int hostCrack, int guestOp, int guestCrack, out NetClient c)
        {
            var rig = new Rig(new NetConfig { Countdown = 0.2 });
            rig.Host.SetLocal("Host", 1, 5, Loadout.Starter(), hostOp, hostCrack);
            c = rig.Add(); c.SetLocal("Guest tok1", 1, 5, Loadout.Starter(), guestOp, guestCrack);
            rig.Host.SetOp(2, 0, (byte)StepKind.Convoy, 2); rig.Run(0.5);
            return rig;
        }

        protected static Loadout Winch() { var l = Loadout.Starter(); l.Fitted[(int)Parts.Get("winch").Slot] = "winch"; return l; }

        // ---- QA-1 (2026-11-30): the host builds the raid on its main thread right after the Start and is silent for seconds

        // the countdown runs out and the host sends the Start; then the host "builds" (does not pump) for `seconds`
        protected static NetClient StartWithHostBuild(Rig rig, double seconds)
        {
            var c = rig.Add(); rig.Host.SetReady(true); c.SetReady(true); rig.Run(0.5);
            Assert.IsTrue(rig.Host.RequestStart());
            Assert.IsTrue(rig.RunUntil(() => rig.Host.Phase == NetPhase.Raid, 8), "the countdown ends");
            rig.Silent.Add(rig.Host); rig.Run(seconds); rig.Silent.Clear();
            return c;
        }

        // ---- the lobby after a raid (kr0, 2026-11-07: "after finishing a raid and going back to the garage both players are
        // basically disconnected; the lobby should continue")

        protected static void EndBoth(Rig rig, NetClient c, int at)
        {
            rig.EndAt = at;
            Assert.IsTrue(rig.RunUntil(() => rig.Host.Phase == NetPhase.Lobby && c.Phase == NetPhase.Lobby, 10), "both machines end the raid");
            rig.EndAt = -1;
        }

        // ---- GDD-D158 round 4 (exploit-hunter EX-1, EX-2): the host records how its raid ended for each guest; a rejoin takes it

        protected static NetClient DropThenRejoinAfterTheEnd(Rig rig, string token, byte end)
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

        // ---- the crew Flag (GDD-D91; protocol 6): view-only bytes in each input, the same board on every machine

        protected static Hardlight.Runtime.Flag FirstFlag(Rig rig, NetPeer p) => rig.Boards.TryGetValue(p, out var b) && b.Count > 0 ? b.Live[0] : null;
    }
}
