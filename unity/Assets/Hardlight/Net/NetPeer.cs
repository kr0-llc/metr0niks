using System;
using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;

namespace Hardlight.Netplay
{
    public enum NetPhase { Lobby, Raid, Ended }

    public sealed class NetConfig
    {
        public int MaxPilots = 2;                 // 4 behind a flag; art and balance for 3 and 4 wait (plan 2.8)
        public int MinDelay = 4, MaxDelay = 12;   // ticks
        public double HostSilence = 5.0;          // no host message for this long: the host is gone
        /// QA-1 (2026-11-30): from a Start until the host's first Frame the host is building the raid on its main thread (seconds, more on a
        /// slow machine or the web) and sends nothing, so a guest waits this long instead of HostSilence. It matches Unity Transport's own 30 s
        /// disconnect timeout: a host still blocked past it is gone at the transport anyway.
        public double StartSilence = 30.0;
        public double StallAfter = 0.25;          // a missing frame this long: "Reconnecting"
        public double RejoinWindow = 60.0;
        public double Countdown = 3.0;
        public int HashEvery = 60;
        public double PauseCountdown = NetPause.PauseCountdown, PauseWindow = NetPause.PauseWindow, PauseMax = NetPause.PauseMax;   // GDD-D139: the co-op pause
        public int PauseBudget = NetPause.PauseBudget;
        public double PauseAllowance = NetPause.PauseAllowance;   // paused seconds per pilot per raid (EX-2, kr0's starting value)
        public string Build;                      // tests: a pretend build id; null = HlBuild.Id
        public string MathTag;                    // tests: a pretend DetMath fingerprint tag; null = HlBuild.MathTag (TDD-D36)
        public string MapTag;                     // tests: a pretend map hash; null = HlBuild.MapTag (Foundry map M2: the authored maps' hash)
    }

    public sealed class DesyncReport
    {
        public int Tick, Slot; public ulong HostHash, ClientHash; public string Build; public List<PilotInput> LastInputs = new List<PilotInput>(); public int Players;
    }

    // What HlRunner talks to: a feed of frames (host and client alike), the setup to build a raid from, and the notes
    // and verdicts for the UI. The solo path never touches this.
    public interface INetFeed
    {
        bool IsHost { get; }
        NetPhase Phase { get; }
        NetErr EndReason { get; }
        int LocalSlot { get; }
        int Players { get; }
        Func<PilotInput> LocalSampler { get; set; }
        void Pump();
        bool TakeSetup(out RaidSetup setup);
        bool TryNextFrame(out PilotInput[] frame);
        int Backlog { get; }
        int SyncTarget { get; }
        bool Stalled { get; }
        int PingMs { get; }
        int DelayTicks { get; }
        void AfterStep(int tick, Func<ulong> hash);
        IReadOnlyList<PilotInfo> Pilots { get; }
        event Action<NetErr, string> Note;
        void Leave(NetErr reason = NetErr.None);
        // GDD-D139, protocol 17: the co-op pause. The host owns it (NetPause) and holds its frames while it is not Running.
        PauseState PauseState { get; }
        int PausedBy { get; }                 // the slot that paused (NetPause.NoSlot while Running)
        double ResumeIn { get; }              // seconds left on the resume countdown (0 unless Resuming)
        void RequestPause(bool on);           // this pilot asks the room to pause (true) or resume (false)
    }

    // Shared by host and client: the transport, the clock, notes, the frame buffer and the hash book.
    public abstract class NetPeer : INetFeed
    {
        protected readonly INetTransport T; protected readonly Func<double> Clock; protected readonly NetConfig Cfg;
        protected readonly FrameBuffer Frames = new FrameBuffer();
        protected RaidSetup PendingSetup; protected readonly List<PilotInfo> PilotList = new List<PilotInfo>();
        protected double LastRecv, LastFrameAt;
        public readonly List<string> Log = new List<string>();      // notes in order (tests, the log file)

        protected NetPeer(INetTransport t, Func<double> clock, NetConfig cfg) { T = t; Clock = clock; Cfg = cfg ?? new NetConfig(); }

        public abstract bool IsHost { get; }
        public NetPhase Phase { get; protected set; }
        public NetErr EndReason { get; protected set; }
        public int LocalSlot { get; protected set; }
        public int Players { get; protected set; }
        public Func<PilotInput> LocalSampler { get; set; }
        public int SyncTarget { get; protected set; }
        public int PingMs { get; protected set; }
        public int DelayTicks { get; protected set; } = 6;
        public IReadOnlyList<PilotInfo> Pilots => PilotList;
        public int Backlog => Frames.Count;
        public bool Stalled => Phase == NetPhase.Raid && PauseState == PauseState.Running && Frames.Count == 0 && PendingSetup == null && Clock() - LastFrameAt > Cfg.StallAfter;   // a paused room is still, not stalled
        public PauseState PauseState { get; protected set; }
        public int PausedBy { get; protected set; } = NetPause.NoSlot;
        public int PausedAtTick { get; protected set; }       // the closed tick the room stands on (the last Pause message's tick)
        protected double ResumeAtLocal;
        public double ResumeIn => PauseState == PauseState.Resuming ? Math.Max(0, ResumeAtLocal - Clock()) : 0;
        public abstract void RequestPause(bool on);
        protected void ClearPause() { PauseState = PauseState.Running; PausedBy = NetPause.NoSlot; PausedAtTick = 0; ResumeAtLocal = 0; }

        /// Host to all (protocol 17): the room's pause state, who paused, the closed tick it stands on, the countdown left in ms, and
        /// whether this copy answers the receiver's own refused request: 0 no, 1 the 3-per-60 s budget, 2 the paused seconds are used up.
        public static byte[] PauseMessage(PauseState st, int by, int tick, int countdownMs, byte refused) =>
            new W(MsgKind.Pause).B((byte)st).B((byte)Math.Max(0, Math.Min(NetPause.NoSlot, by))).I(tick).I(countdownMs).B(refused).Done();
        /// Guest to host: pause (1) or resume (0).
        public static byte[] PauseAsk(bool on) => new W(MsgKind.Pause).B((byte)(on ? 1 : 0)).Done();
        public event Action<NetErr, string> Note;
        public string Name = "Pilot";
        public bool Quiet;                         // the raid is over: say nothing more (the log still hears it)
        protected string BuildId => Cfg.Build ?? HlBuild.Id;
        protected string MathId => Cfg.MathTag ?? HlBuild.MathTag;
        protected string MapId => Cfg.MapTag ?? HlBuild.MapTag;

        // ---- the co-op city map (protocol 117, GDD-D232, TDD-D56; MapSync): every pilot's last map pointer, by slot
        public const int CursorSlots = 4;
        public readonly MapCursor[] Cursors = new MapCursor[CursorSlots];
        protected readonly double[] CursorAt = new double[CursorSlots];
        /// Slot's pointer is on the map and fresh (a pilot sends Off when it leaves the map; a silent one goes stale after MapSync.CursorStale s).
        public bool CursorLive(int slot) => slot >= 0 && slot < CursorSlots && slot != LocalSlot && Cursors[slot].OnMap && Clock() - CursorAt[slot] < MapSync.CursorStale;
        protected bool TakeCursor(MapCursor c)
        {
            if (c.Slot >= CursorSlots || c.Space > MapCursor.Card) return false;
            Cursors[c.Slot] = c; CursorAt[c.Slot] = Clock(); return true;
        }
        protected void ClearCursors() { for (int i = 0; i < CursorSlots; i++) { Cursors[i] = default; CursorAt[i] = 0; } }
        /// This pilot's pointer (the caller rate-caps it with a CursorGate): the host sends it to every guest, a guest to the host. Lobby phase only.
        public abstract void SendCursor(MapCursor c);

        public abstract void Pump();
        public abstract void AfterStep(int tick, Func<ulong> hash);
        public abstract void Leave(NetErr reason = NetErr.None);

        public bool TakeSetup(out RaidSetup s) { s = PendingSetup; PendingSetup = null; return s != null; }
        public bool TryNextFrame(out PilotInput[] f) => Frames.TryPop(out f);

        protected void Say(NetErr e, string a = "", string b = "") { Log.Add(e + ":" + a); UnityEngine.Debug.Log("HLNET note " + e + " " + a); if (!Quiet) Note?.Invoke(e, NetErrors.Text(e, a, b)); }
        protected void End(NetErr why) { Phase = NetPhase.Ended; EndReason = why; }
        protected void Send(int peer, byte[] data) => T.Send(peer, data);

        public static string Summary(Loadout l)
        {
            if (l == null) return "Starter";
            var s = l.Derive(RulesProfile.Default);
            return s.Gun + " / " + s.Heavy;
        }
    }
}
