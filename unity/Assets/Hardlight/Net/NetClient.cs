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
        /// The host's last word was a Lobby message (it is in its lobby, not in a raid). A pilot whose game is still in a raid while
        /// this is true was left behind by the room's end (a rejoin after the host's EndRaid, or a missed end tick).
        public bool HostInLobby { get; private set; }
        public const double LobbyGiveUp = 2.0;
        double lobbyInRaidSince = -1;
        public Loadout Loadout; public int Level = 1, Highest = 1; public bool Ready;
        /// TDD-D50 (c): this pilot plays a dev campaign; sent as PilotSet's trailing byte (a host without it reads a clean pilot).
        public bool Dev { get; private set; }
        bool sentHello; double helloAt; NetErr? byeWhy;
        /// QA-1: a Start came and the host's first Frame has not (the host builds the raid then and is silent): the silence limit is
        /// Cfg.StartSilence, not HostSilence. Cleared by the first Frame, the end of the raid and a Lobby message.
        public bool InStartHandoff { get; private set; }
        double handoffSince;
        /// How long the last start handoff lasted, Start to the host's first Frame, in seconds (logged as `HLNET start handoff`; -1 none yet).
        public double LastHandoff { get; private set; } = -1;
        /// The silence the guest takes before it calls the host gone, now (QA-1).
        public double SilenceLimit => InStartHandoff && Phase == NetPhase.Raid ? Cfg.StartSilence : Cfg.HostSilence;

        public NetClient(INetTransport t, Func<double> clock, string token, string name, NetConfig cfg = null) : base(t, clock, cfg)
        {
            Token = token; Name = name; Phase = NetPhase.Lobby; LastRecv = Clock(); LocalSlot = -1;
        }

        /// <summary>GDD-D158: the op this pilot has in progress (0 none) and its meter there, sent as PilotSet's two trailing int32 (the room plays
        /// at the highest meter among the pilots whose op is the room's, NetHost.RoomCrack).</summary>
        public int CrackOp, Crack;

        // GDD-D158 round 4 (EX-1, EX-2): the host's recorded result of this pilot's last raid in the room, from the Welcome of a rejoin.
        byte roomEnd; int roomEndOp, roomEndStep, roomEndCrack;
        /// <summary>Takes the host's recorded result once (end NetHost.EndExtracted or EndLost; op 0 a climb room; crack the raid's end meter).
        /// False when none came.</summary>
        public bool TakeRoomEnd(out byte end, out int op, out int step, out int crack)
        {
            end = roomEnd; op = roomEndOp; step = roomEndStep; crack = roomEndCrack; roomEnd = 0;
            return end != 0;
        }

        public void SetLocal(string name, int level, int highest, Loadout loadout, int crackOp = 0, int crack = 0)
        {
            Name = name; Level = level; Highest = highest; Loadout = loadout;
            CrackOp = Math.Max(0, crackOp); Crack = Math.Max(0, Math.Min(CampaignSave.MaxCrack, crack)); SendSet();
        }

        public void SetReady(bool ready) { Ready = ready; SendSet(); }

        /// TDD-D50 (c): the dev mark of this pilot's campaign (HlGame.PushPilot); a change is sent at once.
        public void SetDev(bool dev) { if (Dev == dev) return; Dev = dev; SendSet(); }

        void SendSet()
        {
            if (!Welcomed || Phase != NetPhase.Lobby) return;
            Send(0, new W(MsgKind.PilotSet).Str(Name).I(Level).I(Highest).Bool(Ready).Str(Summary(Loadout)).Loadout(Loadout ?? Metr0niks.Core.Loadout.Starter())
                .B((byte)(Dev ? 1 : 0)).I(CrackOp).I(Crack).Done());   // TDD-D50 (c): the trailing dev byte; GDD-D158: then the op and its meter
        }

        // ---- the co-op city map (protocol 117, GDD-D232, TDD-D56): the host's map state, this pilot's intents and cursor (MapSync)

        byte[] mapBytes; bool mapNew; ushort intentSeq;
        /// The newest map state the host sent (null until one came).
        public byte[] MapBytes => mapBytes;
        /// A map state newer than the last one taken; false when none came since.
        public bool TakeMapState(out byte[] encoded) { encoded = mapBytes; if (!mapNew) return false; mapNew = false; return true; }
        /// A click on the shared map: the host applies it (last action wins) and answers with the new state.
        public void SendMapIntent(byte kind, byte arg) { if (Welcomed && Phase == NetPhase.Lobby) Send(0, MapSync.IntentMsg(++intentSeq, kind, arg)); }
        public override void SendCursor(MapCursor c) { if (!Welcomed || Phase != NetPhase.Lobby) return; c.Slot = (byte)Math.Max(0, LocalSlot); Send(0, MapSync.CursorMsg(c)); }

        public void CancelReady() { Ready = false; if (Welcomed) Send(0, new W(MsgKind.Cancel).Done()); }

        public override void Pump()
        {
            double now = Clock();
            while (T.TryPoll(out var ev)) Handle(ev, now);
            if (byeWhy.HasValue && Frames.Count == 0) { var w = byeWhy.Value; byeWhy = null; Say(w); End(w); T.Shutdown(); }
            if (Phase == NetPhase.Ended) return;
            if (sentHello && now - LastRecv > SilenceLimit) { Say(NetErr.HostLeft); End(NetErr.HostLeft); T.Shutdown(); }   // no host message for 5 s (30 s while the host builds the raid, QA-1)
        }

        void Handle(NetEv ev, double now)
        {
            if (ev.Kind == NetEvKind.Connected && !sentHello)
            {
                sentHello = true; LastRecv = now;       // the wire is up: introduce ourselves
                Send(0, new W(MsgKind.Hello).Str(BuildId).I(HlBuild.Protocol).Str(Token).Str(Name).Str(MathId).Str(MapId).Done());   // protocol 9: the math tag; 62: the map hash last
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
                    LocalSlot = r.I(); r.Str(); Welcomed = true; roomEnd = 0;   // round 5: every Welcome replaces the last one's result, so none outlives it
                    if (r.More) { byte e = r.B(); int op = r.I(), step = r.I(), crack = r.More ? r.I() : 0; if (e == NetHost.EndExtracted || e == NetHost.EndLost) { roomEnd = e; roomEndOp = op; roomEndStep = step; roomEndCrack = Math.Max(0, Math.Min(CampaignSave.MaxCrack, crack)); } }   // protocol 33 (round 4, the meter round 5)
                    SendSet(); break;
                case MsgKind.MapState:   // protocol 117: the host's map; an older one (seq) is dropped
                    {
                        var b = new byte[Metr0niks.Core.CityMapState.EncodedSize]; for (int i = 0; i < b.Length; i++) b[i] = r.B();
                        if (mapBytes == null || MapSync.Newer(MapSync.SeqOf(b), MapSync.SeqOf(mapBytes))) { mapBytes = b; mapNew = true; }
                        break;
                    }
                case MsgKind.Cursor:     // protocol 117: a partner's pointer, relayed by the host (or the host's own)
                    {
                        var c = MapSync.ReadCursor(r);
                        if (c.Slot != LocalSlot) TakeCursor(c);
                        break;
                    }
                case MsgKind.Lobby:
                    HostInLobby = true; InStartHandoff = false;
                    if (Phase == NetPhase.Raid)
                    {
                        // still stepping the last frames: the lobby waits for our EndRaid. But a raid with no frames left while the host sits
                        // in its lobby (we missed the end tick: a fast-forward over it, or a resync asked after the host ended) gives up after
                        // LobbyGiveUp seconds and ends the host-ended way (review 2026-11-07); HlGame banks nothing and counts no death.
                        if (Frames.Count > 0) { lobbyInRaidSince = -1; break; }
                        if (lobbyInRaidSince < 0) lobbyInRaidSince = now;
                        if (now - lobbyInRaidSince < LobbyGiveUp) break;
                        EndRaid();
                    }
                    ReadLobby(r); break;
                case MsgKind.Start:
                    {
                        LocalSlot = r.I(); DelayTicks = r.I(); SyncTarget = r.I();
                        try { PendingSetup = r.Setup(); }
                        catch (InvalidDataException) { Rejected = NetErr.VersionMismatch; RejectedBuild = "another tune layout"; Say(Rejected.Value, RejectedBuild, BuildId); End(Rejected.Value); T.Shutdown(); break; }   // a tune this build cannot read: refuse, do not sit in the lobby
                        Players = PendingSetup.Players; HostInLobby = false; lobbyInRaidSince = -1;
                        Frames.Reset(); Phase = NetPhase.Raid; LastFrameAt = now; lastHashSent = 0; ClearPause(); ClearCursors();
                        InStartHandoff = true; handoffSince = now;   // QA-1: the host builds the raid now; its first Frame ends the wait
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
                        if (InStartHandoff) { InStartHandoff = false; LastHandoff = now - handoffSince; UnityEngine.Debug.Log($"HLNET start handoff {LastHandoff:0.0} s"); }   // QA-1: the host is stepping
                        if (!Frames.Push(tick, f)) { AskResync(); return; }
                        LastFrameAt = now;
                        // our input for tick + D leaves now, one per frame (a frame that was a duplicate sends nothing)
                        if (tick >= Frames.NextTick - 1 && LocalSampler != null && Frames.Count < 30)
                            Send(0, new W(MsgKind.Input).I(tick + DelayTicks).Input(LocalSampler()).Done());
                        break;
                    }
                case MsgKind.Pause:
                    {
                        if (Phase != NetPhase.Raid) break;
                        var st = (PauseState)r.B(); int by = r.B(), tick = r.I(), ms = r.I(); int refused = r.More ? r.B() : 0;
                        if (refused == 1) Say(NetErr.PauseLimit); else if (refused == 2) Say(NetErr.PauseTimeUsed);
                        if (st != PauseState) LastFrameAt = now;     // a change is news: no RECONNECTING flash on resume
                        PauseState = st > PauseState.Resuming ? PauseState.Running : st; PausedBy = by; PausedAtTick = tick; ResumeAtLocal = now + ms / 1000.0;
                        break;   // frames queued up to the tick still step: the host closed them before it paused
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
            Phase = NetPhase.Lobby; Frames.Reset(); PendingSetup = null; SyncTarget = 0; Ready = false; Quiet = false; lastHashSent = 0; lobbyInRaidSince = -1; ClearPause(); InStartHandoff = false;
            foreach (var p in PilotList) p.Ready = false;
            SendSet();
        }

        /// This pilot asks the host to pause or resume the raid (GDD-D139); the host decides and tells every machine.
        public override void RequestPause(bool on) { if (Phase == NetPhase.Raid && Welcomed) Send(0, PauseAsk(on)); }

        void AskResync() { Frames.Reset(); Say(NetErr.Desync); Send(0, new W(MsgKind.Hash).I(-1).U(0).Done()); }

        public int HostOpId, HostOpStep, HostOpAlert; public byte HostOpKind;
        double countdownAt;
        /// The host's countdown run on by this machine's clock since the last Lobby message said it (they come once a second; -1 none).
        public double CountdownNow => CountdownShown < 0 ? -1 : Math.Max(0, CountdownShown - (Clock() - countdownAt));   // the op step the host's room plays (0: none)

        void ReadLobby(R r)
        {
            EffectiveLevelShown = r.I(); HostLevelShown = r.I(); SeedShown = r.I(); CountdownShown = r.F(); countdownAt = Clock();
            int n = r.B();
            PilotList.Clear();
            for (int i = 0; i < n; i++)
                PilotList.Add(new PilotInfo { Slot = r.I(), Name = r.Str(), Level = r.I(), Highest = r.I(), Ready = r.Bool(), Connected = r.Bool(), PingMs = r.I(), Summary = r.Str(), Token = r.Str() });
            if (LocalSlot >= 0 && LocalSlot < n) { PingMs = PilotList[LocalSlot].PingMs; Ready = PilotList[LocalSlot].Ready; }
            if (r.More) { HostOpId = r.I(); HostOpStep = r.I(); HostOpKind = r.B(); HostOpAlert = r.I(); }   // slice 6a: the room's op (NetHost.SetOp)
            else { HostOpId = 0; HostOpStep = 0; HostOpKind = 0; HostOpAlert = 0; }
            int devMask = r.More ? r.B() : 0;   // TDD-D50 (c): the dev pilots, a bit per slot after the op block (an older host: none)
            for (int i = 0; i < PilotList.Count; i++) PilotList[i].Dev = i < 8 && (devMask & (1 << i)) != 0;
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
