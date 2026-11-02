using System;
using System.Collections.Generic;

namespace Hardlight.Netplay
{
    public enum FlowState { Idle, Working, Done, Failed }
    public enum FlowMode { None, HostOnline, JoinOnline, HostLan, JoinLan }
    public enum OpResult { Pending, Ok, Fail }
    public enum ApprovalState { Waiting, Approved, Rejected }

    // The slow, failing part of NetSession as a backend the flow can drive; a fake one in the tests.
    public interface IFlowBackend
    {
        void SignIn();
        void CreateSession();
        void JoinSession(string code);
        void HostLan(ushort port);
        void JoinLan(string ip, ushort port);
        OpResult Poll(out NetErr err);          // the last op's result; err only when Fail
        void Cancel();                          // abandon the op in flight (a timeout or the player's Cancel)
        string Code { get; }
    }

    // Host and join as a plain state machine on an injected clock (plan section 3): sign-in 10 s, create or join 15 s,
    // approval 10 s; a timeout or a service hiccup retries twice with 1 s and 2 s backoff ("Retrying (2/3)"); a bad code,
    // a full room, a version mismatch and a closed host are never retried. If sign-in cannot be done, LAN is offered.
    public sealed class NetFlow
    {
        public const double SignInTimeout = 10, CreateTimeout = 15, JoinTimeout = 15, ApprovalTimeout = 10;
        public const int Attempts = 3;

        public FlowState State { get; private set; }
        public FlowMode Mode { get; private set; }
        public string Status { get; private set; } = "";
        public NetErr Error { get; private set; }
        public bool OfferLan { get; private set; }
        public int Attempt { get; private set; }
        public string Code { get; private set; } = "";
        public string ErrorArg = "", ErrorArg2 = "";
        public string ErrorText => Error == NetErr.None ? "" : NetErrors.Text(Error, ErrorArg, ErrorArg2);

        enum Step { SignIn, Create, JoinCode, LanHost, LanJoin, Approval }
        readonly IFlowBackend be; readonly Func<double> clock; readonly Func<ApprovalState> approval; readonly Func<NetErr> rejection;
        readonly List<Step> steps = new List<Step>(); int idx; double stepStart, retryAt = -1;
        List<string> variants; int variant; string lanIp; ushort lanPort;

        public NetFlow(IFlowBackend backend, Func<double> clock, Func<ApprovalState> approval = null, Func<NetErr> rejection = null)
        { be = backend; this.clock = clock; this.approval = approval ?? (() => ApprovalState.Approved); this.rejection = rejection ?? (() => NetErr.Other); }

        public bool Busy => State == FlowState.Working;

        // A flow that has already succeeded: tests and the loopback PlayMode run adopt a ready-made host or client.
        public static NetFlow Completed(FlowMode mode) => new NetFlow(null, () => 0) { State = FlowState.Done, Mode = mode, Status = "Connected." };

        public void HostOnline()
        {
            if (!Begin(FlowMode.HostOnline)) return;
            steps.Add(Step.SignIn); steps.Add(Step.Create); Run();
        }

        public void JoinOnline(string raw)
        {
            string code = NetCode.Clean(raw);
            if (code.Length == 0) { Fail(NetErr.BadCode); return; }
            if (!Begin(FlowMode.JoinOnline)) return;
            variants = NetCode.Variants(code); variant = 0; Code = code;
            steps.Add(Step.SignIn); steps.Add(Step.JoinCode); steps.Add(Step.Approval); Run();
        }

        public void HostLanAt(ushort port)
        {
            if (!Begin(FlowMode.HostLan)) return;
            lanPort = port; steps.Add(Step.LanHost); Run();
        }

        public void JoinLanAt(string raw, ushort defaultPort)
        {
            if (!NetCode.TryParseAddress(raw, defaultPort, out var ip, out var port)) { Fail(NetErr.BadCode); ErrorArg = ""; return; }
            if (!Begin(FlowMode.JoinLan)) return;
            lanIp = ip; lanPort = port; steps.Add(Step.LanJoin); steps.Add(Step.Approval); Run();
        }

        public void Cancel()
        {
            if (State != FlowState.Working) return;
            be.Cancel(); State = FlowState.Idle; Status = "Cancelled."; Error = NetErr.None;
        }

        bool Begin(FlowMode mode)
        {
            if (State == FlowState.Working) { Error = NetErr.Busy; return false; }
            steps.Clear(); idx = 0; Attempt = 1; retryAt = -1; Mode = mode; State = FlowState.Working; Error = NetErr.None;
            ErrorArg = ErrorArg2 = ""; OfferLan = false; Code = ""; return true;
        }

        void Run()
        {
            if (idx >= steps.Count) { State = FlowState.Done; Status = Mode == FlowMode.HostOnline ? "Room open." : "Connected."; if (Mode == FlowMode.HostOnline) Code = be.Code; return; }
            stepStart = clock();
            var s = steps[idx];
            switch (s)
            {
                case Step.SignIn: Status = Prefix() + "Signing in..."; be.SignIn(); break;
                case Step.Create: Status = Prefix() + "Creating a room..."; be.CreateSession(); break;
                case Step.JoinCode: Status = Prefix() + "Joining " + variants[variant] + "..."; be.JoinSession(variants[variant]); break;
                case Step.LanHost: Status = "Opening a room on this network..."; be.HostLan(lanPort); break;
                case Step.LanJoin: Status = "Connecting to " + lanIp + ":" + lanPort + "..."; be.JoinLan(lanIp, lanPort); break;
                case Step.Approval: Status = Prefix() + "Waiting for the host..."; break;
            }
        }

        string Prefix() => Attempt > 1 ? $"Retrying ({Attempt}/{Attempts}). " : "";

        double TimeoutOf(Step s) => s == Step.SignIn ? SignInTimeout : s == Step.Create ? CreateTimeout : s == Step.Approval ? ApprovalTimeout : JoinTimeout;

        public void Update()
        {
            if (State != FlowState.Working) return;
            double now = clock();
            if (retryAt >= 0)
            {
                if (now < retryAt) return;
                retryAt = -1; Run(); return;
            }
            var s = steps[idx];
            if (s == Step.Approval)
            {
                var a = approval();
                if (a == ApprovalState.Approved) { idx++; Run(); return; }
                if (a == ApprovalState.Rejected) { FailStep(rejection()); return; }
            }
            else
            {
                var r = be.Poll(out var err);
                if (r == OpResult.Ok) { idx++; Run(); return; }
                if (r == OpResult.Fail) { FailStep(err); return; }
            }
            if (now - stepStart > TimeoutOf(s)) { be.Cancel(); FailStep(NetErr.Timeout); }
        }

        void FailStep(NetErr err)
        {
            var s = steps[idx];
            // a typed zero for an O: try the next reading of the code before saying there is no such room
            if (s == Step.JoinCode && err == NetErr.NoSuchRoom && variant + 1 < variants.Count) { variant++; Run(); return; }
            if (s == Step.Approval && NetErrors.Retryable(err)) { int j = steps.IndexOf(Step.JoinCode); if (j < 0) j = steps.IndexOf(Step.LanJoin); if (j >= 0) idx = j; }   // redo the connect, not just the wait
            if (NetErrors.Retryable(err) && Attempt < Attempts)
            {
                Attempt++; retryAt = clock() + (Attempt == 2 ? 1.0 : 2.0);
                Status = $"Retrying ({Attempt}/{Attempts})..."; return;
            }
            if (s == Step.SignIn && NetErrors.Retryable(err)) { OfferLan = true; Fail(NetErr.NoInternet); return; }
            if (s == Step.LanJoin || (s == Step.Approval && Mode == FlowMode.JoinLan)) { if (err == NetErr.Timeout) { Fail(NetErr.LanUnreachable); ErrorArg = lanPort.ToString(); return; } }
            Fail(err);
        }

        void Fail(NetErr err) { State = FlowState.Failed; Error = err; Status = ErrorText; }
    }
}
