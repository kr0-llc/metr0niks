using System;
using System.Collections.Generic;
using System.IO;
using Hardlight.Sim;
using Metr0niks.Core;

namespace Hardlight.Netplay
{
    // A guest: sends its own input tagged tick + D for each frame it receives, steps only on host frames, and shows
    // what the host tells it (the lobby, the countdown, pings). A dropped guest rejoins its own slot by token and
    // fast-forwards from the host's InputLog (plan 2.6).
    public sealed class NetClient : NetPeer
    {
        public override bool IsHost => false;
        public readonly string Token;
        public int HostLevelShown, EffectiveLevelShown, SeedShown; public double CountdownShown = -1;
        public NetErr? Rejected; public string RejectedBuild = "";
        public bool Welcomed { get; private set; }
        public Loadout Loadout; public int Level = 1, Highest = 1; public bool Ready;
        bool sentHello; double helloAt; NetErr? byeWhy;

        public NetClient(INetTransport t, Func<double> clock, string token, string name, NetConfig cfg = null) : base(t, clock, cfg)
        {
            Token = token; Name = name; Phase = NetPhase.Lobby; LastRecv = Clock(); LocalSlot = -1;
        }

        public void SetLocal(string name, int level, int highest, Loadout loadout)
        {
            Name = name; Level = level; Highest = highest; Loadout = loadout; SendSet();
        }

        public void SetReady(bool ready) { Ready = ready; SendSet(); }

        void SendSet()
        {
            if (!Welcomed || Phase != NetPhase.Lobby) return;
            Send(0, new W(MsgKind.PilotSet).Str(Name).I(Level).I(Highest).Bool(Ready).Str(Summary(Loadout)).Loadout(Loadout ?? Metr0niks.Core.Loadout.Starter()).Done());
        }

        public void CancelReady() { Ready = false; if (Welcomed) Send(0, new W(MsgKind.Cancel).Done()); }

        public override void Pump()
        {
            double now = Clock();
            while (T.TryPoll(out var ev)) Handle(ev, now);
            if (byeWhy.HasValue && Frames.Count == 0) { var w = byeWhy.Value; byeWhy = null; Say(w); End(w); T.Shutdown(); }
            if (Phase == NetPhase.Ended) return;
            if (sentHello && now - LastRecv > Cfg.HostSilence) { Say(NetErr.HostLeft); End(NetErr.HostLeft); T.Shutdown(); }   // no host message for 5 s
        }

        void Handle(NetEv ev, double now)
        {
            if (ev.Kind == NetEvKind.Connected && !sentHello)
            {
                sentHello = true; LastRecv = now;       // the wire is up: introduce ourselves
                Send(0, new W(MsgKind.Hello).Str(BuildId).I(HlBuild.Protocol).Str(Token).Str(Name).Done());
                return;
            }
            if (ev.Kind == NetEvKind.Disconnected)
            {
                if (Phase == NetPhase.Ended || byeWhy.HasValue) return;
                Say(NetErr.Dropped); End(NetErr.Dropped); return;
            }
            if (ev.Kind != NetEvKind.Data) return;
            R r; try { r = new R(ev.Data); } catch (Exception) { return; }
            LastRecv = now;
            try { OnMessage(r, now); } catch (Exception e) { Log.Add("bad message: " + e.Message); UnityEngine.Debug.LogWarning("HLNET bad message: " + e); }
        }

        void OnMessage(R r, double now)
        {
            switch (r.Kind)
            {
                case MsgKind.Reject:
                    Rejected = (NetErr)r.I(); RejectedBuild = r.Str();
                    Say(Rejected.Value, RejectedBuild, BuildId); End(Rejected.Value); T.Shutdown(); break;
                case MsgKind.Welcome:
                    LocalSlot = r.I(); r.Str(); Welcomed = true; SendSet(); break;
                case MsgKind.Lobby: if (Phase == NetPhase.Raid) break; ReadLobby(r); break;     // still stepping the last frames: the lobby waits for our EndRaid
                case MsgKind.Start:
                    {
                        LocalSlot = r.I(); DelayTicks = r.I(); SyncTarget = r.I();
                        try { PendingSetup = r.Setup(); }
                        catch (InvalidDataException) { Rejected = NetErr.VersionMismatch; RejectedBuild = "another tune layout"; Say(Rejected.Value, RejectedBuild, BuildId); End(Rejected.Value); T.Shutdown(); break; }   // a tune this build cannot read: refuse, do not sit in the lobby
                        Players = PendingSetup.Players;
                        Frames.Reset(); Phase = NetPhase.Raid; LastFrameAt = now; lastHashSent = 0;
                        break;
                    }
                case MsgKind.Backlog:
                    {
                        if (Phase != NetPhase.Raid) break;          // the raid ended here: frames past its end tick are not ours to step
                        int start = r.I(), n = r.I();
                        for (int i = 0; i < n; i++)
                        {
                            var f = new PilotInput[Players]; for (int s = 0; s < Players; s++) f[s] = r.Input();
                            if (!Frames.Push(start + i, f)) { AskResync(); return; }
                        }
                        LastFrameAt = now; break;
                    }
                case MsgKind.Frame:
                    {
                        if (Phase != NetPhase.Raid) break;
                        int tick = r.I(); DelayTicks = r.B(); int n = r.B();
                        var f = new PilotInput[n]; for (int s = 0; s < n; s++) f[s] = r.Input();
                        if (!Frames.Push(tick, f)) { AskResync(); return; }
                        LastFrameAt = now;
                        // our input for tick + D leaves now, one per frame (a frame that was a duplicate sends nothing)
                        if (tick >= Frames.NextTick - 1 && LocalSampler != null && Frames.Count < 30)
                            Send(0, new W(MsgKind.Input).I(tick + DelayTicks).Input(LocalSampler()).Done());
                        break;
                    }
                case MsgKind.Ping:
                    {
                        ulong t = r.U(); PingMs = r.I();
                        Send(0, new W(MsgKind.Pong).U(t).Done()); break;
                    }
                case MsgKind.Bye:
                    {
                        var why = (NetErr)r.I();
                        if (why == NetErr.HostClosed && Phase == NetPhase.Raid) why = NetErr.HostLeft;
                        // frames still queued are stepped first, so a host who extracts and leaves does not cost us the result
                        if (Frames.Count > 0 && Phase == NetPhase.Raid) { byeWhy = why; break; }
                        Say(why); End(why); T.Shutdown(); break;
                    }
            }
        }

        // The raid is over on this machine (it left Playing on the same tick as the host's): back to the lobby, still connected.
        // Frames after the end tick are dropped, Ready clears, and the next Lobby message refreshes the list.
        public void EndRaid()
        {
            if (Phase != NetPhase.Raid) return;
            Phase = NetPhase.Lobby; Frames.Reset(); PendingSetup = null; SyncTarget = 0; Ready = false; Quiet = false; lastHashSent = 0;
            foreach (var p in PilotList) p.Ready = false;
            SendSet();
        }

        void AskResync() { Frames.Reset(); Say(NetErr.Desync); Send(0, new W(MsgKind.Hash).I(-1).U(0).Done()); }

        void ReadLobby(R r)
        {
            EffectiveLevelShown = r.I(); HostLevelShown = r.I(); SeedShown = r.I(); CountdownShown = r.F();
            int n = r.B();
            PilotList.Clear();
            for (int i = 0; i < n; i++)
                PilotList.Add(new PilotInfo { Slot = r.I(), Name = r.Str(), Level = r.I(), Highest = r.I(), Ready = r.Bool(), Connected = r.Bool(), PingMs = r.I(), Summary = r.Str(), Token = r.Str() });
            if (LocalSlot >= 0 && LocalSlot < n) { PingMs = PilotList[LocalSlot].PingMs; Ready = PilotList[LocalSlot].Ready; }
        }

        int lastHashSent;
        public override void AfterStep(int tick, Func<ulong> hash)
        {
            if (tick % Cfg.HashEvery != 0 || Frames.Count > 30 || Phase != NetPhase.Raid) return;   // not while fast-forwarding
            Send(0, new W(MsgKind.Hash).I(tick).U(hash()).Done()); lastHashSent = tick;
        }

        public override void Leave(NetErr reason = NetErr.None)
        {
            if (Phase != NetPhase.Ended) { try { Send(0, new W(MsgKind.Bye).I(0).Done()); } catch (Exception) { } End(NetErr.None); }
            T.Shutdown();
        }
    }
}
