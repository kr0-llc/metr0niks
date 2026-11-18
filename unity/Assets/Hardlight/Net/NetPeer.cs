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
        public double StallAfter = 0.25;          // a missing frame this long: "Reconnecting"
        public double RejoinWindow = 60.0;
        public double Countdown = 3.0;
        public int HashEvery = 60;
        public string Build;                      // tests: a pretend build id; null = HlBuild.Id
        public string MathTag;                    // tests: a pretend DetMath fingerprint tag; null = HlBuild.MathTag (TDD-D36)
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
        public bool Stalled => Phase == NetPhase.Raid && Frames.Count == 0 && PendingSetup == null && Clock() - LastFrameAt > Cfg.StallAfter;
        public event Action<NetErr, string> Note;
        public string Name = "Pilot";
        public bool Quiet;                         // the raid is over: say nothing more (the log still hears it)
        protected string BuildId => Cfg.Build ?? HlBuild.Id;
        protected string MathId => Cfg.MathTag ?? HlBuild.MathTag;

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
