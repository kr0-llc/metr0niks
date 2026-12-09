using System;
using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;

namespace Hardlight.Netplay
{
    // The host: owns the seed, the level, the loadouts and the tick clock (plan section 2). It closes one frame per
    // tick from every pilot's input, broadcasts it and steps its own raid from the same frame like everyone else.
    public sealed class NetHost : NetPeer
    {
        public override bool IsHost => true;
        public int HostLevel = 1;            // the host's pick; the raid level is capped by the lowest Highest (kr0-pending, plan 8a)
        public int Seed = 1;
        public double CountdownLeft = -1;
        public Action<DesyncReport> OnDesync;     // the runner writes desync-<time>.json

        readonly Dictionary<int, int> slotOf = new Dictionary<int, int>();       // peer -> pilot slot
        readonly HashSet<int> live = new HashSet<int>();                         // peers that get frames
        readonly List<Dictionary<int, PilotInput>> pending = new List<Dictionary<int, PilotInput>>();
        readonly List<PilotInput> last = new List<PilotInput>();
        readonly List<PilotInput> log = new List<PilotInput>();                   // every closed frame, flat (the InputLog)
        readonly Dictionary<int, ulong> hostHash = new Dictionary<int, ulong>();
        readonly Dictionary<long, ulong> clientHash = new Dictionary<long, ulong>();
        readonly List<double> leftAt = new List<double>();
        RaidSetup setup; double raidStart, lastLobby, lastPing, lastDelayCheck, lastDesync = -1e9; int closed; bool dirty = true;

        public int ClosedFrames => closed;
        public IReadOnlyDictionary<int, ulong> HostHashes => hostHash;     // tests compare them with a guest's
        public PilotInput[] LastClosed;
        public RaidSetup Setup => setup;
        public Func<HlMoveTune> TuneSource;         // asked when a raid is set up: the changed tune it is built with; null or default = the default tune (TDD-D28)
        public Func<RaidSpec> SpecSource;           // asked when a raid is set up: a one-shot spec (the dev console's `convoy`); null = the plain Uplink raid
        public Func<LevelPlan> PlanSource;          // GDD-D185 (5): asked when a raid is set up: the host's roll for the room's op step (MissionMods); null or a null result = the climb's draw (LevelPlan.For)
        public Func<RulesProfile> RulesSource;      // asked when a raid is set up: the rules it is built with; null = RulesProfile.Default (GDD-D133's switch rides as Setup flag bit 2; normalised by RaidSetup.WireRules)

        readonly NetPause pause;
        public NetPause Pause => pause;            // tests read the budget and the state machine

        public NetHost(INetTransport t, Func<double> clock, NetConfig cfg = null) : base(t, clock, cfg)
        {
            pause = new NetPause(Cfg.PauseCountdown, Cfg.PauseBudget, Cfg.PauseWindow, Cfg.PauseMax, Cfg.PauseAllowance);
            var me = new PilotInfo { Slot = 0, Name = "Pilot 1", Connected = true, Token = "host", Summary = "Starter" };
            AddSlot(me);
            LocalSlot = 0; Phase = NetPhase.Lobby; LastRecv = Clock();
        }

        void AddSlot(PilotInfo p)
        {
            PilotList.Add(p); pending.Add(new Dictionary<int, PilotInput>()); last.Add(default); leftAt.Add(0);
        }

        // ---- the host's own pilot and the lobby

        public void SetLocal(string name, int level, int highest, Loadout loadout, int crackOp = 0, int crack = 0)
        {
            var p = PilotList[0]; p.Name = PilotNames.ForSlot(name, 0); p.Level = level; p.Highest = highest; p.Loadout = loadout; p.Summary = Summary(loadout);
            p.CrackOp = crackOp; p.Crack = Math.Max(0, Math.Min(CampaignSave.MaxCrack, crack));   // GDD-D158: the host's op and its meter (PushRoomOp sets the room's)
            if (HostLevel > highest) HostLevel = highest;
            dirty = true;
        }

        public void SetReady(bool ready) { PilotList[0].Ready = ready; if (!ready) CountdownLeft = -1; dirty = true; }
        /// GDD-D232 (4), slice D2: the shared map's DEPLOY vote is the room's ready rule. The host's map holds the votes and sets each slot's ready
        /// here (a guest's own PilotSet ready byte still counts too); an un-ready stops the countdown, as SetReady does.
        public void SetPilotReady(int slot, bool ready)
        {
            if (slot < 0 || slot >= PilotList.Count || PilotList[slot].Ready == ready) return;
            PilotList[slot].Ready = ready; if (!ready) CountdownLeft = -1; dirty = true;
        }
        /// The connected slots as a bit mask (bit n: slot n), the map's vote mask.
        public byte ConnectedMask() { int m = 0; for (int i = 0; i < PilotList.Count && i < 8; i++) if (PilotList[i].Connected) m |= 1 << i; return (byte)m; }

        /// TDD-D50 (c): the host's own pilot plays a dev campaign (HlGame.PushPilot).
        public void SetLocalDev(bool dev) { if (PilotList[0].Dev == dev) return; PilotList[0].Dev = dev; dirty = true; }

        /// TDD-D50 (c): the Lobby's trailing mask, a bit per slot whose pilot plays a dev campaign (at most 8 slots).
        public int DevMask() { int m = 0; for (int i = 0; i < PilotList.Count && i < 8; i++) if (PilotList[i].Dev) m |= 1 << i; return m; }

        /// TDD-D50 round 2 (exploit-hunter EX-1): a raid built with the host's dev console numbers (a changed move tune, `tune`, or the
        /// GDD-D133 rules switch, `bosses warden`) is a dev room too, so no pilot banks it.
        /// Sandbox 8a fix pass: the tune is compared field by field too, not only by IsDefault's hash.
        public static bool DevSetup(RaidSetup s) => s != null && ((s.Move != null && (!s.Move.IsDefault || !s.Move.SameAs(HlMoveTune.Default))) || s.Rules != null);

        /// Sandbox 8a fix pass (exploit-hunter EX-1): a guest does not trust the Setup's dev-room bit alone. It re-derives the room from the tune and
        /// rules it received, so a patched host that sends a tuned raid with the bit off still banks nothing on the guest.
        public static bool GuestDevRoom(RaidSetup s) => s != null && (s.DevRoom || DevSetup(s));

        /// TDD-D50 (c): a room with a connected dev pilot is a dev room: its raid banks nothing on any machine.
        public bool DevRoomNow { get { foreach (var p in PilotList) if (p.Connected && p.Dev) return true; return false; } }

        /// <summary>GDD-D158 (7), exploit-hunter EX-2: the meter a co-op raid starts at. An op room: the highest meter among the connected pilots
        /// whose own op is the room's op (a pilot from another op does not count). A climb room (OpId 0): the host's climb clock alone. The one
        /// place the rule lives.</summary>
        public int RoomCrack()
        {
            int m = 0;
            foreach (var p in PilotList)
            {
                if (p.Slot != 0 && !p.Connected) continue;
                if (OpId > 0 ? p.CrackOp == OpId : p.Slot == 0) m = Math.Max(m, p.Crack);
            }
            return Math.Max(0, Math.Min(CampaignSave.MaxCrack, m));
        }

        /// <summary>GDD-D158: the host's own meter for the room's op (or its climb clock, op -1), kept fresh with the room's op (HlGame.PushRoomOp,
        /// every lobby frame and at the start).</summary>
        public void SetLocalCrack(int op, int crack)
        {
            var p = PilotList[0]; int c = Math.Max(0, Math.Min(CampaignSave.MaxCrack, crack));
            if (p.CrackOp == op && p.Crack == c) return;
            p.CrackOp = op; p.Crack = c; dirty = true;
        }

        public void SetLevel(int level) { HostLevel = Math.Max(1, Math.Min(PilotList[0].Highest, level)); dirty = true; }

        // The op step the room plays (Foundry slice 6a, campaign spec section 11): the host's op, step, step kind (a Metr0niks.Core.StepKind)
        // and alert. OpId 0: no op, the room plays the climb level. Sent at the end of the Lobby message, so every guest knows which op
        // step its result names.
        public int OpId, OpStep, OpAlert; public byte OpKind;
        /// <summary>GDD-D234: the host's op time banked for the room's op (Campaign.OpTicksFor; HlGame.PushRoomOp sets it), sent in the Setup.</summary>
        public int OpTicks;
        public Action BeforeRaid;                 // asked first thing when the raid is set up: the game pushes its current op (SetOp) and seed
        public void SetOp(int id, int step, byte kind, int alert)
        {
            if (id <= 0) { id = 0; step = 0; kind = 0; alert = 0; }
            if (id == OpId && step == OpStep && kind == OpKind && alert == OpAlert) return;
            OpId = id; OpStep = step; OpKind = kind; OpAlert = alert; dirty = true;
        }

        // The raid level: the host's pick, capped at the lowest Highest among the pilots (kr0-pending GDD co-op rule a).
        public int EffectiveLevel
        {
            get
            {
                if (OpId > 0) return Math.Max(1, Math.Min(RulesProfile.Default.MaxLevel, OpAlert));   // an op raid: the host's op alert (spec section 11), never capped
                int lv = Math.Max(1, HostLevel);
                foreach (var p in PilotList) if (p.Connected) lv = Math.Min(lv, Math.Max(1, p.Highest));
                return Math.Min(lv, RulesProfile.Default.MaxLevel);
            }
        }

        public bool AllReady { get { foreach (var p in PilotList) if (p.Connected && !p.Ready) return false; return true; } }

        public bool CanStart => Phase == NetPhase.Lobby && AllReady && CountdownLeft < 0;

        public bool RequestStart()
        {
            if (!CanStart) return false;
            CountdownLeft = Cfg.Countdown; dirty = true; return true;
        }

        public void CancelStart() { if (CountdownLeft >= 0) { CountdownLeft = -1; dirty = true; } }

        // ---- the co-op city map (protocol 117, GDD-D232, TDD-D56): the host owns the map's state (the game's CityMapState, encoded), takes the
        // guests' intents in arrival order (last action wins) and relays every pilot's cursor at most 10 a second per slot (MapSync).

        byte[] mapBytes; double lastMap;
        readonly Queue<(int slot, byte kind, byte arg)> mapIntents = new Queue<(int, byte, byte)>();
        readonly CursorGate[] relay = { new CursorGate(MapSync.Interval, false), new CursorGate(MapSync.Interval, false), new CursorGate(MapSync.Interval, false), new CursorGate(MapSync.Interval, false) };
        /// GDD-D232 (4), fix pass S4: the room deploys from the shared map, so the map's votes (SetPilotReady) are the only ready: a guest's
        /// PilotSet ready byte and its Cancel are read and ignored. Off for a dev-spec room or a scripted lobby start (the lobby's READY).
        public bool MapVotes;
        int IntentsFrom(int slot) { int n = 0; foreach (var t in mapIntents) if (t.slot == slot) n++; return n; }

        // Fix pass S5 (GDD-D232 (6)): a Hello that comes during the start countdown waits for it to end and never stops it. When the countdown
        // ends in a raid the Hello is answered as any mid-raid Hello (a new pilot is told the mission is on: join when it ends); when it is
        // called off the pilot joins the lobby.
        readonly List<(int peer, byte[] data)> heldHellos = new List<(int, byte[])>();
        public int HeldHellos => heldHellos.Count;
        void ReleaseHellos(double now)
        {
            if (heldHellos.Count == 0 || CountdownLeft >= 0) return;
            var q = new List<(int peer, byte[] data)>(heldHellos); heldHellos.Clear();
            foreach (var h in q) { try { OnHello(h.peer, new R(h.data), now); } catch (Exception e) { Log.Add("bad hello: " + e.Message); } }
        }

        /// The map state the room last heard (null until the game sets one).
        public byte[] MapBytes => mapBytes;
        /// The game's map state changed: every guest hears it now (and again each second while the room is in its lobby, and right after a Welcome).
        public void SetMapState(byte[] encoded)
        {
            if (encoded == null || (mapBytes != null && SameBytes(encoded, mapBytes))) return;
            mapBytes = (byte[])encoded.Clone();
            if (Phase == NetPhase.Lobby) BroadcastMap(Clock());
        }
        void BroadcastMap(double now) { lastMap = now; var m = MapSync.StateMsg(mapBytes); foreach (var kv in slotOf) Send(kv.Key, m); }
        static bool SameBytes(byte[] a, byte[] b) { if (a.Length != b.Length) return false; for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false; return true; }
        /// A guest's map intent, oldest first (the game applies it through CityMapState and sets the new state).
        public bool TakeMapIntent(out int slot, out byte kind, out byte arg)
        {
            if (mapIntents.Count == 0) { slot = -1; kind = 0; arg = 0; return false; }
            var t = mapIntents.Dequeue(); slot = t.slot; kind = t.kind; arg = t.arg; return true;
        }
        public override void SendCursor(MapCursor c)
        {
            if (Phase != NetPhase.Lobby) return;
            c.Slot = 0; var m = MapSync.CursorMsg(c);
            foreach (var kv in slotOf) Send(kv.Key, m);
        }
        void RelayCursors(double now)
        {
            for (int s = 1; s < relay.Length; s++)
            {
                if (!relay[s].Take(now, out var c)) continue;
                var m = MapSync.CursorMsg(c);
                foreach (var kv in slotOf) if (kv.Value != s) Send(kv.Key, m);
            }
        }

        // ---- the raid

        void BeginRaid()
        {
            BeforeRaid?.Invoke();
            var conn = new List<PilotInfo>(); foreach (var p in PilotList) if (p.Connected) conn.Add(p);
            PilotList.Clear(); pending.Clear(); last.Clear(); leftAt.Clear(); devCarry.Clear(); hostDevFlags = 0; later.Clear();
            var peers = new Dictionary<int, int>(slotOf); slotOf.Clear();
            foreach (var p in conn) { p.Slot = PilotList.Count; p.Ready = false; AddSlot(p); }
            foreach (var kv in peers) foreach (var p in PilotList) if (p.Token == TokenOfPeer(kv.Key)) slotOf[kv.Key] = p.Slot;
            Players = PilotList.Count;
            raidTokens.Clear();
            foreach (var p in PilotList) if (p.Slot != 0 && p.Token != "") { endOf.Remove(p.Token); raidTokens.Add(p.Token); }   // round 4: a pilot in this raid takes this raid's result, never an older one
            raidOp = OpId; raidStep = OpStep;
            int lvl = EffectiveLevel;
            var loadouts = new Loadout[Players];
            for (int i = 0; i < Players; i++) loadouts[i] = PilotList[i].Loadout ?? Loadout.Starter();
            setup = new RaidSetup { Seed = Seed, DistrictSeed = HlTune.Seed, Level = lvl, Players = Players, Plan = PlanSource?.Invoke() ?? LevelPlan.For(Seed, lvl), Loadouts = loadouts, Move = TuneSource?.Invoke(), Rules = RaidSetup.WireRules(RulesSource?.Invoke()), Spec = SpecSource?.Invoke() };
            setup.DevRoom = DevRoomNow || DevSetup(setup);   // TDD-D50 (c): Setup bit 16; round 2 (EX-1): the host's dev tune or rules switch too
            setup.CrackStart = RoomCrack();   // GDD-D158: the room's meter
            setup.OpTicks = OpId > 0 ? Math.Max(0, Math.Min(OpProgress.MaxOpTicks, OpTicks)) : 0;   // GDD-D234: the host's op timer for the room's op
            int maxRtt = 0; foreach (var p in PilotList) if (p.Slot != 0) maxRtt = Math.Max(maxRtt, p.PingMs);
            DelayTicks = DelayFor(maxRtt);
            closed = 0; log.Clear(); hostHash.Clear(); clientHash.Clear(); CountdownLeft = -1;
            Frames.Reset(); raidStart = Clock(); LastFrameAt = raidStart;
            heldSetup = setup; PendingSetup = null; Phase = NetPhase.Raid; SyncTarget = 0;   // QA-1: the host's own setup waits for the next Pump (ReleaseHeldSetup)
            pause.Begin(); ClearPause(); ClearCursors(); foreach (var g in relay) g.Reset();
            foreach (var kv in slotOf) { SendStart(kv.Key); }
        }

        // QA-1 (2026-11-30): the Start leaves with the transport's end-of-frame flush, but the game builds the raid from the setup on the
        // same frame and blocks for seconds, so the Start used to reach the guest only after the build, past its 5 s silence limit. The
        // host's own setup is held until the next Pump: the Start is on the wire, the guest is in its start handoff (Cfg.StartSilence),
        // and only then does this machine build. The tick clock is unchanged (raidStart is set in BeginRaid; frames due meanwhile queue).
        RaidSetup heldSetup;
        /// The host's setup is sent but not yet handed to this machine's game (one Pump after BeginRaid; tests).
        public bool SetupHeld => heldSetup != null;
        void ReleaseHeldSetup() { if (heldSetup != null && Phase == NetPhase.Raid) { PendingSetup = heldSetup; heldSetup = null; } }

        // The raid is over on this machine (it left Playing): the room goes back to the lobby instead of closing (kr0, 2026-11-07:
        // "after finishing a raid and going back to the garage both players are basically disconnected; the lobby should continue").
        // Each machine calls its own EndRaid on the same end tick, so no message is needed: frames stop, Ready clears, a pilot who
        // dropped during the raid leaves the list, and the lobby broadcasts again. Late Input and Hash messages are ignored.
        public void EndRaid()
        {
            if (Phase != NetPhase.Raid) return;
            Phase = NetPhase.Lobby; live.Clear(); Frames.Reset(); PendingSetup = null; heldSetup = null; SyncTarget = 0; CountdownLeft = -1;
            pause.End(); ClearPause();
            log.Clear(); hostHash.Clear(); clientHash.Clear(); LastClosed = null;
            for (int s = PilotList.Count - 1; s >= 1; s--)
                if (!PilotList[s].Connected)
                {
                    var gone = PilotList[s].Token; var stale = new List<int>(); foreach (var kv in tokenOf) if (kv.Value == gone) stale.Add(kv.Key); foreach (var k in stale) tokenOf.Remove(k);
                    PilotList.RemoveAt(s); pending.RemoveAt(s); last.RemoveAt(s); leftAt.RemoveAt(s);
                    var fix = new Dictionary<int, int>(); foreach (var kv in slotOf) fix[kv.Key] = kv.Value > s ? kv.Value - 1 : kv.Value;
                    slotOf.Clear(); foreach (var kv in fix) slotOf[kv.Key] = kv.Value;
                }
            for (int i = 0; i < PilotList.Count; i++) { PilotList[i].Slot = i; PilotList[i].Ready = false; pending[i].Clear(); last[i] = default; }
            Players = PilotList.Count; Quiet = false; dirty = true; ClearCursors(); foreach (var g in relay) g.Reset();
        }

        // ---- how the room's last raid ended, per pilot (GDD-D158 round 4; exploit-hunter EX-1, EX-2): a pilot who dropped or crashed mid-mission
        // and rejoins this room (or its next lobby) takes the host's result for that raid, sent on its Welcome. Keyed by the pilot's token (its
        // slot's identity across a reconnect and a restart); a raid the pilot plays again replaces it (BeginRaid clears it).
        public const byte EndNone = 0, EndExtracted = 1, EndLost = 2;
        public struct RoomEnd { public byte End; public int Op, Step, Crack; }   // Crack: the raid's end meter (round 5)
        readonly Dictionary<string, RoomEnd> endOf = new Dictionary<string, RoomEnd>();
        int raidOp, raidStep;
        readonly List<string> raidTokens = new List<string>();   // the raid's guests at its start (a dropped slot's token is blanked after its 60 s)

        /// <summary>The host's raid ended (HlGame: an extract, EndExtracted; a team wipe, EndLost), called on the end tick before EndRaid drops
        /// the pilots who left, with the raid's end meter (Raid.CrackdownPts): every guest slot of the raid, connected or dropped, gets the result with the raid's op step (0, 0 a climb room).
        /// A host who quits closes the room instead (a mission the host ended keeps the guest's op).</summary>
        public void RecordEnd(byte end, int crack = 0)
        {
            if (Phase != NetPhase.Raid || (end != EndExtracted && end != EndLost)) return;
            foreach (var t in raidTokens) endOf[t] = new RoomEnd { End = end, Op = raidOp, Step = raidStep, Crack = Math.Max(0, Math.Min(CampaignSave.MaxCrack, crack)) };
        }
        /// <summary>The recorded result for a pilot token (End 0: none).</summary>
        public RoomEnd EndFor(string token) => token != null && endOf.TryGetValue(token, out var e) ? e : default;

        string TokenOfPeer(int peer) => tokenOf.TryGetValue(peer, out var t) ? t : "";
        readonly Dictionary<int, string> tokenOf = new Dictionary<int, string>();

        // input delay from the slowest round trip: a client's input for tick n+D leaves when frame n arrives, so it needs
        // about one RTT to reach the host before the host closes that tick
        public int DelayFor(int rttMs) => Math.Max(Cfg.MinDelay, Math.Min(Cfg.MaxDelay, (int)Math.Ceiling(rttMs / 16.667) + 2));

        // Start plus every closed frame so far: the late-join and rejoin path, and the desync resync.
        void SendStart(int peer)
        {
            int slot = slotOf[peer];
            Send(peer, new W(MsgKind.Start).I(slot).I(DelayTicks).I(closed).Setup(setup).Done());
            const int chunk = 240;
            for (int s = 0; s < closed; s += chunk)
            {
                int n = Math.Min(chunk, closed - s);
                var w = new W(MsgKind.Backlog).I(s).I(n);
                for (int k = 0; k < n * Players; k++) w.Input(log[s * Players + k]);
                Send(peer, w.Done());
            }
            live.Add(peer);
            if (pause.Frozen) Send(peer, PauseNow(Clock(), 0));   // a rejoin or resync while paused lands on tick N and sits on the pause
        }

        PilotInput PendingFor(int slot, int tick)
        {
            if (!PilotList[slot].Connected) return default;
            if (pending[slot].TryGetValue(tick, out var v)) { pending[slot].Remove(tick); if (slot > 0) v = NoDev(v); last[slot] = v; return v; }
            return LateRule.Repeat(last[slot]);
        }

        // The host's own sample for tick k. When the delay shrinks, k can already hold an earlier sample: its dev bytes (the host's
        // console, stamped once) must not be lost with it, so they are merged in (KeepDev); an op that cannot fit waits for the next sample.
        readonly Queue<PilotInput> devCarry = new Queue<PilotInput>();
        byte hostDevFlags;

        void PutLocal(int k, PilotInput s)
        {
            if ((s.DevFlags & DevOps.Set) != 0) hostDevFlags = s.DevFlags;
            if (pending[0].TryGetValue(k, out var old))
            {
                var mine = s;
                s = KeepDev(old, s, out bool carry);
                if (carry) devCarry.Enqueue(mine);
                s = KeepFlag(old, s);
            }
            if (s.DevOp == 0 && devCarry.Count > 0) { var c = devCarry.Dequeue(); s = s.WithDev(hostDevFlags, c.DevOp, c.DevArg); }
            if ((s.DevFlags & DevOps.Set) != 0) s.DevFlags = hostDevFlags;
            pending[0][k] = s;
            // a later tick queued before the delay shrank must not put back older flags after these
            if (hostDevFlags != 0) { later.Clear(); foreach (var kv in pending[0]) if (kv.Key > k && (kv.Value.DevFlags & DevOps.Set) != 0 && kv.Value.DevFlags != hostDevFlags) later.Add(kv.Key); foreach (var t in later) { var v = pending[0][t]; v.DevFlags = hostDevFlags; pending[0][t] = v; } }
        }
        readonly List<int> later = new List<int>();

        /// What tick k's host input carries when a newer sample s replaces old there: the newer flag byte, and an op from either. When
        /// both carry an op, the older one stays and `carryNew` asks the caller to send s's op with the next sample.
        public static PilotInput KeepDev(PilotInput old, PilotInput s, out bool carryNew)
        {
            carryNew = false;
            bool o = (old.DevFlags & DevOps.Set) != 0, nw = (s.DevFlags & DevOps.Set) != 0;
            if (!o) return s;
            if (!nw) return s.WithDev(old.DevFlags, old.DevOp, old.DevArg);
            if (old.DevOp != 0 && s.DevOp != 0) { carryNew = true; return s.WithDev(s.DevFlags, old.DevOp, old.DevArg); }
            return s.DevOp != 0 ? s : s.WithDev(s.DevFlags, old.DevOp, old.DevArg);
        }

        /// The crew Flag (protocol 6) when a newer sample s replaces old at the same tick: the older press is kept (the sender is
        /// authoritative: that press was already echoed on the host's screen). Both carrying one cannot happen in play (presses are 15 ticks
        /// apart, a delay step is at most 8), but the older still wins. Its press point comes along unless s casts a hand slot (Px..Pz then
        /// hold the cast: a map flag shares that map cursor, a crosshair flag falls back to the aim point with FlagAtP cleared).
        public static PilotInput KeepFlag(PilotInput old, PilotInput s)
        {
            if (old.Flag == 0) return s;
            s.Flag = old.Flag; s.FlagId = old.FlagId;
            if ((old.Flag & PilotInput.FlagAtP) != 0)
            {
                if (s.Power == 0) { s.Px = old.Px; s.Py = old.Py; s.Pz = old.Pz; }
                else if ((old.Flag & PilotInput.FlagFromMap) == 0) s.Flag = (byte)(s.Flag & ~PilotInput.FlagAtP);   // a crosshair flag rides the aim (never touched: the sim reads it); a map flag shares the cast's map cursor
            }
            return s;
        }

        // Dev bytes ride only the host's own input (slot 0, the host's console): a guest's are zeroed, so a guest can never inject a dev op.
        public static PilotInput NoDev(PilotInput p) { p.DevFlags = 0; p.DevOp = 0; p.DevArg = 0; return p; }

        void CloseFrame()
        {
            int n = closed;
            if (LocalSampler != null) PutLocal(n + DelayTicks, LocalSampler());
            var f = new PilotInput[Players];
            for (int s = 0; s < Players; s++) f[s] = PendingFor(s, n);
            foreach (var d in pending) { if (d.Count > 64) { var old = new List<int>(); foreach (var k in d.Keys) if (k < n) old.Add(k); foreach (var k in old) d.Remove(k); } }
            log.AddRange(f); closed++; LastClosed = f;
            Frames.Push(n, f);
            LastFrameAt = Clock();
            if (live.Count > 0)
            {
                var w = new W(MsgKind.Frame).I(n).B((byte)DelayTicks).B((byte)Players);
                foreach (var p in f) w.Input(p);
                var data = w.Done();
                foreach (var peer in live) Send(peer, data);
            }
        }

        // ---- the pump

        public override void Pump()
        {
            double now = Clock();
            while (T.TryPoll(out var ev)) Handle(ev);
            if (Phase == NetPhase.Ended) return;
            ReleaseHellos(now);
            if (Phase == NetPhase.Lobby)
            {
                if (CountdownLeft >= 0)
                {
                    if (!AllReady) { CountdownLeft = -1; dirty = true; }
                    else { CountdownLeft -= Math.Max(0, now - lastLobbyTick); if (CountdownLeft <= 0) { BeginRaid(); lastLobbyTick = now; return; } }
                }
                lastLobbyTick = now;
                if (dirty || now - lastLobby > 1.0) BroadcastLobby(now);
                if (mapBytes != null && now - lastMap > 1.0) BroadcastMap(now);   // protocol 117: the map state each second (TDD-D56)
                RelayCursors(now);
            }
            else if (Phase == NetPhase.Raid)
            {
                ReleaseHeldSetup();   // QA-1: the Start went out with the last frame's flush; now this machine may build
                if (pause.Tick(now)) PauseChanged(now);
                if (!pause.Frozen)   // GDD-D139: a paused room closes no frame, so every machine stands on the same tick
                {
                    int due = (int)((now - raidStart) * FixedClock.Hz);
                    if (due - closed > 8) { raidStart += (due - closed - 8) / (double)FixedClock.Hz; due = closed + 8; }
                    while (closed < due) CloseFrame();
                }
                if (!pause.Frozen) for (int s = 1; s < PilotList.Count; s++) if (!PilotList[s].Connected && PilotList[s].Token != "" && now - leftAt[s] > Cfg.RejoinWindow) PilotList[s].Token = "";   // the slot's 60 s are up (frozen while paused, EX-1)
            }
            if (now - lastPing > 1.0)
            {
                lastPing = now;
                foreach (var kv in slotOf) if (PilotList[kv.Value].Connected) Send(kv.Key, new W(MsgKind.Ping).U((ulong)(now * 1000)).I(PilotList[kv.Value].PingMs).Done());
                if (Phase == NetPhase.Raid && pause.Frozen) { var pm = PauseNow(now, 0); foreach (var peer in live) Send(peer, pm); }   // the state again each second (the countdown stays true)
            }
            if (Phase == NetPhase.Raid && !pause.Frozen && now - lastDelayCheck > 2.0)
            {
                lastDelayCheck = now; int maxRtt = 0;
                foreach (var p in PilotList) if (p.Slot != 0 && p.Connected) maxRtt = Math.Max(maxRtt, p.PingMs);
                int d = DelayFor(maxRtt);
                if (d >= DelayTicks + 2 || d < DelayTicks - 2) DelayTicks = d;
            }
        }
        double lastLobbyTick;

        // ---- the co-op pause (GDD-D139, protocol 17)

        /// The host's own pilot asks to pause or resume.
        public override void RequestPause(bool on) { if (Phase == NetPhase.Raid) AskPause(0, on, Clock(), -1); }

        void AskPause(int slot, bool on, double now, int peer)
        {
            var res = pause.Request(slot, on, now);
            if (res == PauseResult.Refused)
            {
                var why = pause.LastRefusal;
                if (why != PauseRefusal.Budget && why != PauseRefusal.Allowance) return;
                byte code = why == PauseRefusal.Allowance ? RefusedTime : RefusedBudget;
                if (slot == 0) Say(code == RefusedTime ? NetErr.PauseTimeUsed : NetErr.PauseLimit); else if (peer >= 0) Send(peer, PauseNow(now, code));
                return;
            }
            if (res != PauseResult.Unchanged) PauseChanged(now);
        }

        void PauseChanged(double now)
        {
            bool wasFrozen = PauseState != PauseState.Running;
            PauseState = pause.State; PausedBy = pause.By; PausedAtTick = closed; ResumeAtLocal = pause.ResumeAt;
            if (pause.Frozen && !wasFrozen) frozenSince = now;
            if (!pause.Frozen && wasFrozen)
            {
                raidStart = now - closed / (double)FixedClock.Hz; LastFrameAt = now;   // no burst of frames on resume
                for (int s = 0; s < leftAt.Count; s++) leftAt[s] = RejoinClock(leftAt[s], frozenSince, now);   // EX-1: the rejoin window does not run while paused
            }
            var m = PauseNow(now, 0);
            foreach (var peer in live) Send(peer, m);
        }

        double frozenSince;
        public const byte RefusedBudget = 1, RefusedTime = 2;   // the Pause message's trailing byte to a refused guest

        byte[] PauseNow(double now, byte refused) => PauseMessage(pause.State, pause.By, closed, (int)Math.Round(pause.ResumeIn(now) * 1000), refused);

        /// When a dropped pilot's 60 s rejoin window counts from after a pause frozen from `since` to `now`: a pilot who left before the
        /// pause gets the paused span back; one who left during it counts from the resume (exploit EX-1).
        public static double RejoinClock(double leftAt, double since, double now) => leftAt < since ? leftAt + (now - since) : now;

        void BroadcastLobby(double now)
        {
            lastLobby = now; dirty = false;
            var w = new W(MsgKind.Lobby).I(EffectiveLevel).I(HostLevel).I(Seed).F((float)CountdownLeft).B((byte)PilotList.Count);
            foreach (var p in PilotList) w.I(p.Slot).Str(p.Name).I(p.Level).I(p.Highest).Bool(p.Ready).Bool(p.Connected).I(p.PingMs).Str(p.Summary).Str(p.Token == "host" ? "host" : "");
            w.I(OpId).I(OpStep).B(OpKind).I(OpAlert);   // slice 6a: the room's op, trailing (a guest without it reads no op)
            w.B((byte)DevMask());                       // TDD-D50 (c): the dev pilots, trailing after the op (an older guest stops reading before it)
            var data = w.Done();
            foreach (var kv in slotOf) Send(kv.Key, data);
        }

        void Handle(NetEv ev)
        {
            double now = Clock();
            switch (ev.Kind)
            {
                case NetEvKind.Connected: break;       // a Hello follows
                case NetEvKind.Disconnected: OnGone(ev.Peer, now); break;
                case NetEvKind.Data:
                    R r; try { r = new R(ev.Data); } catch (Exception) { return; }
                    if (r.Kind == MsgKind.Hello && Phase == NetPhase.Lobby && CountdownLeft >= 0 && !slotOf.ContainsKey(ev.Peer)) { heldHellos.Add((ev.Peer, ev.Data)); return; }   // fix pass S5
                    try { OnMessage(ev.Peer, r, now); } catch (Exception e) { Log.Add("bad message: " + e.Message); UnityEngine.Debug.LogWarning("HLNET bad message: " + e); }
                    break;
            }
        }

        void OnGone(int peer, double now)
        {
            heldHellos.RemoveAll(h => h.peer == peer);
            if (!slotOf.TryGetValue(peer, out int slot)) return;
            slotOf.Remove(peer); live.Remove(peer);
            var p = PilotList[slot];
            if (Phase == NetPhase.Lobby)
            {
                PilotList.RemoveAt(slot); pending.RemoveAt(slot); last.RemoveAt(slot); leftAt.RemoveAt(slot);
                for (int i = 0; i < PilotList.Count; i++) PilotList[i].Slot = i;
                var fix = new Dictionary<int, int>(); foreach (var kv in slotOf) fix[kv.Key] = kv.Value > slot ? kv.Value - 1 : kv.Value; slotOf.Clear(); foreach (var kv in fix) slotOf[kv.Key] = kv.Value;
                CountdownLeft = -1; dirty = true; ClearCursors(); foreach (var g in relay) g.Reset(); Say(NetErr.PilotLeft, p.Name);   // slots moved down: no cursor keeps an old slot
            }
            else if (Phase == NetPhase.Raid)
            {
                p.Connected = false; leftAt[slot] = now; Say(NetErr.PilotLeft, p.Name);
                if (pause.PilotLeft(slot, now)) PauseChanged(now);   // the pauser left: the countdown starts, the host fights on
            }
        }

        void OnMessage(int peer, R r, double now)
        {
            if (r.Kind == MsgKind.Hello) { OnHello(peer, r, now); return; }
            if (!slotOf.TryGetValue(peer, out int slot)) return;
            var p = PilotList[slot];
            switch (r.Kind)
            {
                case MsgKind.PilotSet:
                    p.Name = PilotNames.ForSlot(r.Str(), slot); p.Level = r.I(); p.Highest = r.I(); bool rdy = r.Bool(); if (!MapVotes) p.Ready = rdy; p.Summary = r.Str(); p.Loadout = r.Loadout();   // fix pass S4: in a map room the map's votes are the only ready
                    p.Dev = r.More && r.B() != 0;   // TDD-D50 (c): the trailing dev byte; a guest without it is clean
                    if (r.More) { p.CrackOp = r.I(); p.Crack = Math.Max(0, Math.Min(CampaignSave.MaxCrack, r.I())); } else { p.CrackOp = 0; p.Crack = 0; }   // GDD-D158 (protocol 32): the guest's op and its meter
                    if (p.CrackOp < 0 || p.CrackOp > Ops.Count) { p.CrackOp = 0; p.Crack = 0; }   // only the host's own pilot speaks for the climb (-1)
                    if (!p.Ready) CountdownLeft = -1;
                    dirty = true; break;
                case MsgKind.Cancel: if (MapVotes) break; p.Ready = false; CountdownLeft = -1; dirty = true; break;
                case MsgKind.Input:
                    {
                        int tick = r.I(); var inp = r.Input();
                        if (Phase == NetPhase.Raid && tick >= closed && tick < closed + 64) pending[slot][tick] = inp;   // a late one (tick < closed) is dropped
                        break;
                    }
                case MsgKind.Pong:
                    {
                        double sent = r.U() / 1000.0; int ms = (int)Math.Round((now - sent) * 1000);
                        p.PingMs = p.PingMs == 0 ? ms : (p.PingMs * 3 + ms) / 4; break;
                    }
                case MsgKind.Pause: if (Phase == NetPhase.Raid) AskPause(slot, r.B() != 0, now, peer); break;
                case MsgKind.Hash: if (Phase == NetPhase.Raid) OnClientHash(slot, r.I(), r.U()); break;   // a late hash after the raid ended is dropped
                case MsgKind.Bye: T.Kick(peer); OnGone(peer, now); break;
                case MsgKind.MapIntent:   // protocol 117: a guest's click on the shared map, applied by the game in arrival order
                    { r.S(); byte k = r.B(), a = r.B(); if (Phase == NetPhase.Lobby && IntentsFrom(slot) < 16) mapIntents.Enqueue((slot, k, a)); break; }   // a cap per pilot: one spammer never starves the others
                case MsgKind.Cursor:      // protocol 117: a guest's pointer: kept for the host's view and relayed to the others (10 a second per slot)
                    {
                        var c = MapSync.ReadCursor(r); c.Slot = (byte)slot;   // the slot is the connection's, never the message's
                        if (Phase == NetPhase.Lobby && TakeCursor(c)) relay[slot].Offer(c);
                        break;
                    }
            }
        }

        void OnHello(int peer, R r, double now)
        {
            string build = r.Str(); int proto = r.I(); string token = r.Str(), name = r.Str();
            if (build != BuildId || proto != HlBuild.Protocol) { Send(peer, new W(MsgKind.Reject).I((int)NetErr.VersionMismatch).Str(BuildId).Done()); return; }
            string math = r.Str();   // protocol 9 (TDD-D36): the same build must also round float math the same way; the NGO payload checks it first, this is the second check
            if (math != MathId)
            {
                UnityEngine.Debug.Log($"[Hardlight.Net] refused a pilot on build {build}: math tag {math}, host {MathId} (TDD-D36)");
                Send(peer, new W(MsgKind.Reject).I((int)NetErr.MathMismatch).Str(MathId).Done()); return;
            }
            string maps = r.Str();   // protocol 62 (Foundry map M2): the same build must also carry the same authored map files (District.MapNames)
            if (maps != MapId)
            {
                UnityEngine.Debug.Log($"[Hardlight.Net] refused a pilot on build {build}: map hash {maps}, host {MapId}");
                Send(peer, new W(MsgKind.Reject).I((int)NetErr.VersionMismatch).Str(BuildId).Done()); return;
            }
            int slot = -1;
            for (int i = 1; i < PilotList.Count; i++) if (PilotList[i].Token == token && token != "") slot = i;
            if (slot >= 0 && PilotList[slot].Connected)
            {
                // the pilot came back before the transport noticed the old connection died: the old one is a ghost, drop it
                var ghosts = new List<int>(); foreach (var kv in slotOf) if (kv.Value == slot && kv.Key != peer) ghosts.Add(kv.Key);
                foreach (var g in ghosts) { slotOf.Remove(g); live.Remove(g); tokenOf.Remove(g); T.Kick(g); }
                PilotList[slot].Connected = false;
            }
            if (Phase == NetPhase.Raid || Phase == NetPhase.Ended)
            {
                if (slot < 0 || Phase == NetPhase.Ended) { Send(peer, new W(MsgKind.Reject).I((int)(Phase == NetPhase.Ended ? NetErr.HostClosed : NetErr.RaidInProgress)).Str("").Done()); return; }
                var p = PilotList[slot]; p.Connected = true; slotOf[peer] = slot; tokenOf[peer] = token;
                Send(peer, new W(MsgKind.Welcome).I(slot).Str(BuildId).Done());
                SendStart(peer); Say(NetErr.PilotRejoined, p.Name); return;
            }
            // lobby: reuse a dropped pilot's slot or take a free one
            foreach (var kv in slotOf) if (kv.Key == peer) return;          // a repeated Hello
            if (slot < 0 && PilotList.Count >= Cfg.MaxPilots) { Send(peer, new W(MsgKind.Reject).I((int)NetErr.RoomFull).Str("").Done()); return; }
            if (slot < 0) { slot = PilotList.Count; AddSlot(new PilotInfo { Slot = slot, Name = PilotNames.ForSlot(name, slot), Token = token, Connected = true }); }
            else PilotList[slot].Connected = true;
            slotOf[peer] = slot; tokenOf[peer] = token; dirty = true; CountdownLeft = -1;
            var e = EndFor(token);   // protocol 33 (round 4): how this pilot's last raid in the room ended, for a pilot who missed its end
            Send(peer, new W(MsgKind.Welcome).I(slot).Str(BuildId).B(e.End).I(e.Op).I(e.Step).I(e.Crack).Done());
            if (mapBytes != null) Send(peer, MapSync.StateMsg(mapBytes));   // protocol 117: a late join or a rejoin sees the shared map at once (TDD-D56)
        }

        // ---- hashes (plan 2.5)

        public override void AfterStep(int tick, Func<ulong> hash)
        {
            if (tick % Cfg.HashEvery != 0) return;
            ulong h = hash(); hostHash[tick] = h;
            for (int s = 1; s < PilotList.Count; s++)
                if (clientHash.TryGetValue(Key(s, tick), out var ch)) { clientHash.Remove(Key(s, tick)); if (ch != h) Desync(s, tick, h, ch); }
            if (hostHash.Count > 40) { var old = new List<int>(); foreach (var k in hostHash.Keys) if (k < tick - Cfg.HashEvery * 20) old.Add(k); foreach (var k in old) hostHash.Remove(k); }
        }

        static long Key(int slot, int tick) => ((long)slot << 32) | (uint)tick;

        void OnClientHash(int slot, int tick, ulong h)
        {
            if (tick < 0) { ResendTo(slot); return; }      // a client asked to resync (a gap in its frames)
            if (hostHash.TryGetValue(tick, out var hh)) { if (hh != h) Desync(slot, tick, hh, h); }
            else clientHash[Key(slot, tick)] = h;
        }

        void ResendTo(int slot) { foreach (var kv in slotOf) if (kv.Value == slot) { live.Remove(kv.Key); SendStart(kv.Key); } }

        void Desync(int slot, int tick, ulong hh, ulong ch)
        {
            double now = Clock();
            var rep = new DesyncReport { Tick = tick, Slot = slot, HostHash = hh, ClientHash = ch, Build = HlBuild.Id, Players = Players };
            int from = Math.Max(0, log.Count - 120 * Players); for (int i = from; i < log.Count; i++) rep.LastInputs.Add(log[i]);
            OnDesync?.Invoke(rep);
            if (now - lastDesync < 30.0)
            {
                Say(NetErr.DesyncEnd); Leave(NetErr.DesyncEnd); return;     // a second mismatch inside 30 s ends the room
            }
            lastDesync = now; Say(NetErr.Desync);
            ResendTo(slot);
        }

        // ---- leaving

        public override void Leave(NetErr reason = NetErr.None)
        {
            if (Phase == NetPhase.Ended && T == null) return;
            var why = reason == NetErr.None ? NetErr.HostClosed : reason;
            var bye = new W(MsgKind.Bye).I((int)why).Done();
            foreach (var kv in slotOf) Send(kv.Key, bye);
            End(why == NetErr.HostClosed && Phase == NetPhase.Raid ? NetErr.HostLeft : why);
            T.Shutdown();
        }
    }
}
