using System;
using System.Collections.Generic;
using Hardlight.Sim;
using UnityEngine;
using Metr0niks.Core;

namespace Hardlight.Netplay
{
    // Toasts: one per cause, plain words, 5 s, stackable (the lobby draws them in the HUD ink look).
    public sealed class NetToasts
    {
        public struct Toast { public string Text; public double Until; public bool Bad; }
        public readonly List<Toast> Items = new List<Toast>();
        public const double Seconds = 5.0; public const int Max = 4;
        public void Push(string text, double now, bool bad = true)
        {
            for (int i = 0; i < Items.Count; i++) if (Items[i].Text == text) { Items.RemoveAt(i); break; }     // the same cause refreshes, it does not stack
            Items.Add(new Toast { Text = text, Until = now + Seconds, Bad = bad });
            while (Items.Count > Max) Items.RemoveAt(0);
        }
        public void Expire(double now) { Items.RemoveAll(t => t.Until < now); }
    }

    // The one object the UI and the game talk to: owns the session, the flow, the host or client, and the toasts.
    [DefaultExecutionOrder(-100)]
    public sealed class NetLink : MonoBehaviour
    {
        public NetSession Session; public NetFlow Flow; public NetHost Host; public NetClient Client;
        public readonly NetToasts Toasts = new NetToasts();
        public INetFeed Feed => (INetFeed)Host ?? Client;
        public NetPeer Peer => (NetPeer)Host ?? Client;
        public bool Lan { get; private set; }
        public string LastJoinInput = "", LastJoinCode = ""; public bool CanRejoin;
        public Action<DesyncReport> OnDesync;
        public bool Active => Flow != null && (Flow.State == FlowState.Working || Host != null || Client != null);
        public static double Now => Time.realtimeSinceStartupAsDouble;
        string token; INetTransport clientT;
        public string Name = "Pilot";

        public static NetLink Create(Transform parent)
        {
            var go = new GameObject("HlNetLink"); go.transform.SetParent(parent, false);
            var l = go.AddComponent<NetLink>();
            l.Session = go.AddComponent<NetSession>();
            return l;
        }

        string Token { get { if (token == null) { var t = PlayerPrefs.GetString("hl.nettoken", ""); token = t.Length > 0 ? t : Fresh(); } return token; } }
        string Fresh() { var t = Guid.NewGuid().ToString("N").Substring(0, 12); try { PlayerPrefs.SetString("hl.nettoken", t); PlayerPrefs.Save(); } catch (Exception) { } return t; }

        // Use an existing host or client (tests, the loopback PlayMode run) instead of going through the session.
        public void Adopt(NetHost h) { Host = h; Client = null; Flow = NetFlow.Completed(FlowMode.HostLan); Lan = true; Hook(h); h.OnDesync = r => OnDesync?.Invoke(r); }
        public void Adopt(NetClient c) { Client = c; Host = null; CanRejoin = false; Flow = NetFlow.Completed(FlowMode.JoinLan); Lan = true; Hook(c); }

        public void SetProfile(string p) { Session.Profile = p ?? ""; if (!string.IsNullOrEmpty(p)) token = p; }

        void NewFlow(Func<ApprovalState> approval = null)
        {
            Flow = new NetFlow(Session, () => Now, approval, RejectionOf);
        }

        NetErr RejectionOf()
        {
            if (Client == null) return NetErr.Other;
            if (Client.Rejected.HasValue) { Flow.ErrorArg = Client.RejectedBuild; Flow.ErrorArg2 = HlBuild.Id; return Client.Rejected.Value; }
            return Lan ? NetErr.Timeout : NetErr.Transient;
        }

        ApprovalState ApprovalOf()
        {
            if (Client == null) return ApprovalState.Waiting;
            // QA-6 (2026-11-30): a Welcome can sit in the queue through one long frame (a cold first launch compiles shaders for seconds);
            // pump it before the flow judges the step, so the Approval step's 10 s clock never fails a pilot the host already let in.
            Client.Pump();
            if (Client.Welcomed) return ApprovalState.Approved;
            if (Client.Phase == NetPhase.Ended) return ApprovalState.Rejected;
            return ApprovalState.Waiting;
        }

        // ---- the buttons

        public void HostOnline() { Reset(); Lan = false; NewFlow(); Flow.HostOnline(); }
        public void HostLan(ushort port = NetSession.DefaultPort) { Reset(); Lan = true; NewFlow(); Flow.HostLanAt(port); }

        public void JoinOnline(string raw)
        {
            Reset(); Lan = false; LastJoinInput = raw; NewFlow(ApprovalOf); Flow.JoinOnline(raw); LastJoinCode = Flow.Code;
            string b = NetCode.BuildOf(raw);
            if (b.Length > 0 && b != HlBuild.Id) Toasts.Push(NetErrors.Text(NetErr.VersionMismatch, b, HlBuild.Id), Now, true);   // the invite names another build: warn, the host's check still decides
        }

        public void JoinLan(string addr, ushort port = NetSession.DefaultPort) { Reset(); Lan = true; LastJoinInput = addr; lastLanPort = port; NewFlow(ApprovalOf); Flow.JoinLanAt(addr, port); }
        ushort lastLanPort = NetSession.DefaultPort;   // Rejoin goes back to the same port (-hlport)

        // The dropped pilot's way back: the same code, the same token, so the host gives back their slot.
        public void Rejoin()
        {
            if (!CanRejoin) return;
            if (Lan) JoinLan(LastJoinInput, lastLanPort); else JoinOnline(LastJoinInput);
        }

        public void Cancel() { Flow?.Cancel(); Reset(); Flow = null; }

        // The local pilot as the lobby shows it and the host builds the raid from.
        public void SetLocalPilot(string name, int level, int highest, Loadout loadout, int crackOp = 0, int crack = 0)
        {
            Name = name;
            if (Host != null) Host.SetLocal(name, level, highest, loadout, crackOp, crack);   // GDD-D158: the pilot's op in progress and its Crackdown meter
            else if (Client != null) Client.SetLocal(name, level, highest, loadout, crackOp, crack);
        }

        public void Leave()
        {
            Reset();
        }

        void Reset()
        {
            if (Host != null || Client != null) { try { Peer.Leave(); } catch (Exception) { } }
            Host = null; Client = null; CanRejoin = false;
            Session.CloseSession();
        }

        // ---- per frame

        void Update()
        {
            double now = Now;
            Toasts.Expire(now);
            if (Flow == null) return;
            // A joiner's NetClient starts as soon as the wire exists, so its Hello can answer the Approval step.
            if (Host == null && Session.Transport != null && (Client == null || clientT != Session.Transport) && Flow.State == FlowState.Working)
            {
                if (Flow.Mode == FlowMode.JoinOnline || Flow.Mode == FlowMode.JoinLan)
                {
                    Client = new NetClient(Session.Transport, () => Now, Token, Name); clientT = Session.Transport;
                    Hook(Client);
                }
            }
            var was = Flow.State;
            Flow.Update();
            if (was == FlowState.Working && Flow.State == FlowState.Failed)
            {
                Toasts.Push(Flow.ErrorText, now);
                if (Flow.Error == NetErr.Dropped || Flow.Error == NetErr.NoInternet) { }
                Session.CloseSession(); Client = null; Host = null;
            }
            if (was == FlowState.Working && Flow.State == FlowState.Done && (Flow.Mode == FlowMode.HostOnline || Flow.Mode == FlowMode.HostLan) && Host == null)
            {
                Host = new NetHost(Session.Transport, () => Now) { TuneSource = TuneSource, RulesSource = RulesSource, SpecSource = SpecSource }; Hook(Host);
                Host.OnDesync = r => OnDesync?.Invoke(r);
            }
            var peer = Peer;
            if (peer != null)
            {
                peer.Pump();
                if (peer.Phase == NetPhase.Ended && Client != null && Flow.State == FlowState.Done)
                    CanRejoin = Client.EndReason == NetErr.Dropped;      // a drop can rejoin; a host who left cannot
            }
        }

        public Func<HlMoveTune> TuneSource;          // set by the game: the runner's tune, read when a hosted raid starts
        public Func<RaidSpec> SpecSource;            // set by the game: the runner's one-shot spec (the dev console's `convoy`), read when a hosted raid starts
        public Func<RulesProfile> RulesSource;       // set by the game: the runner's rules (the dev console's `bosses`), read when a hosted raid starts

        void Hook(NetPeer p) { p.Note += (e, text) => Toasts.Push(text, Now, e != NetErr.PilotRejoined); }
    }
}
