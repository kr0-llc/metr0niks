using System;
using System.Collections.Generic;
using Hardlight.Netplay;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // The room code, the invite and the paste-anything JOIN field.
    public class NetCodeTests
    {
        [TestCase("K7MP3Q", "K7MP3Q")]
        [TestCase("k7mp3q", "K7MP3Q")]
        [TestCase("  k7mp3q \n", "K7MP3Q")]
        [TestCase("K7M-P3Q", "K7MP3Q")]
        [TestCase("K7M P3Q", "K7MP3Q")]
        [TestCase("join code K7MP3Q", "K7MP3Q")]
        public void Clean_FindsTheCode(string raw, string want) => Assert.AreEqual(want, NetCode.Clean(raw));

        [Test]
        public void Clean_TakesTheCodeOutOfAWholeInvite()
        {
            var invite = NetCode.Invite("K7MP3Q", "2026-11-02.ab12cd", "https://example.test/play");
            Assert.AreEqual("K7MP3Q", NetCode.Clean(invite));
            Assert.AreEqual("K7MP3Q", NetCode.Clean("Hey, hop in!\r\n" + invite + "\r\nsee you"));
            Assert.AreEqual("2026-11-02.ab12cd", NetCode.BuildOf(invite));
        }

        [Test]
        public void Clean_TakesTheCodeFromAJoinLink() => Assert.AreEqual("K7MP3Q", NetCode.Clean("https://example.test/play?join=k7mp3q"));

        [TestCase("")]
        [TestCase("   ")]
        [TestCase("hello")]
        [TestCase("12345")]
        [TestCase("a-b")]
        public void Clean_JunkGivesNothing(string raw) => Assert.AreEqual("", NetCode.Clean(raw));

        [Test]
        public void Variants_SwapAZeroForAnO()
        {
            var v = NetCode.Variants("K70P3Q");
            Assert.AreEqual("K70P3Q", v[0]);
            CollectionAssert.Contains(v, "K7OP3Q");
            Assert.AreEqual(1, NetCode.Variants("K7MP3Q").Count, "nothing to swap");
        }

        [Test]
        public void Invite_IsOneLineWithTheCodeAndTheBuild()
        {
            var s = NetCode.Invite("K7MP3Q", "dev");
            Assert.IsFalse(s.Contains("\n"));
            StringAssert.Contains("K7MP3Q", s); StringAssert.Contains("build dev", s);
            StringAssert.Contains("?join=K7MP3Q", NetCode.Invite("K7MP3Q", "dev", "https://x.test/p"));
        }

        [Test]
        public void Address_ParsesIpAndPort()
        {
            Assert.IsTrue(NetCode.TryParseAddress("192.168.1.5", 7777, out var ip, out var port)); Assert.AreEqual("192.168.1.5", ip); Assert.AreEqual(7777, port);
            Assert.IsTrue(NetCode.TryParseAddress(" 10.0.0.2:9000 ", 7777, out ip, out port)); Assert.AreEqual(9000, port);
            Assert.IsFalse(NetCode.TryParseAddress("300.1.1.1", 7777, out _, out _));
            Assert.IsFalse(NetCode.TryParseAddress("hello", 7777, out _, out _));
        }

        [Test]
        public void Errors_EveryCauseHasPlainWordsAndNoExceptionText()
        {
            foreach (NetErr e in Enum.GetValues(typeof(NetErr)))
            {
                if (e == NetErr.None) continue;
                var t = NetErrors.Text(e, "A", "B");
                Assert.IsNotEmpty(t, e.ToString());
                StringAssert.DoesNotContain("Exception", t);
            }
            StringAssert.Contains("build X", NetErrors.Text(NetErr.VersionMismatch, "X", "Y"));
            StringAssert.Contains("get the new zip", NetErrors.Text(NetErr.VersionMismatch, "X", "Y"));
        }
    }

    // NetFlow on a fake clock and a fake backend: timeouts, two retries with 1 s and 2 s backoff, the right toast,
    // no retry when the answer will not change.
    public class NetFlowTests
    {
        sealed class Out { public double Delay; public OpResult R = OpResult.Ok; public NetErr E; }

        sealed class Fake : IFlowBackend
        {
            public Func<double> Clock; public readonly Dictionary<string, List<Out>> Script = new Dictionary<string, List<Out>>();
            public readonly List<string> Ops = new List<string>(); string cur; double started; Out now; public bool Cancelled;
            public string Code { get; set; } = "K7MP3Q";
            public Fake On(string op, params Out[] outs) { Script[op] = new List<Out>(outs); return this; }
            void Start(string op, string tag = null)
            {
                Ops.Add(tag ?? op); cur = op; started = Clock();
                int n = 0; foreach (var s in Ops) if (s == (tag ?? op)) n++;
                if (!Script.TryGetValue(op, out var l)) l = new List<Out> { new Out() };
                now = l[Math.Min(n - 1, l.Count - 1)];
            }
            public void SignIn() => Start("SignIn");
            public void CreateSession() => Start("Create");
            public void JoinSession(string c) { Ops.Add("Join:" + c); cur = "Join"; started = Clock(); int n = 0; foreach (var s in Ops) if (s.StartsWith("Join:")) n++; var l = Script.ContainsKey("Join") ? Script["Join"] : new List<Out> { new Out() }; now = l[Math.Min(n - 1, l.Count - 1)]; }
            public void HostLan(ushort p) => Start("HostLan");
            public void JoinLan(string ip, ushort p) => Start("JoinLan");
            public OpResult Poll(out NetErr err) { err = NetErr.None; if (now == null || Clock() - started < now.Delay) return OpResult.Pending; err = now.E; return now.R; }
            public void Cancel() { Cancelled = true; now = null; }
            public int Count(string prefix) { int n = 0; foreach (var o in Ops) if (o.StartsWith(prefix)) n++; return n; }
        }

        static Out Ok(double d = 0.1) => new Out { Delay = d };
        static Out Never() => new Out { Delay = 1e9 };
        static Out Fail(NetErr e, double d = 0.1) => new Out { Delay = d, R = OpResult.Fail, E = e };

        double t;
        (NetFlow flow, Fake be) Make(Func<ApprovalState> approval = null, Func<NetErr> rej = null)
        {
            t = 0; var be = new Fake { Clock = () => t };
            return (new NetFlow(be, () => t, approval, rej), be);
        }
        void Run(NetFlow f, double seconds) { for (double e = t + seconds; t < e; t += 0.05) f.Update(); }

        [Test]
        public void HostOnline_SignsInThenCreatesAndGivesTheCode()
        {
            var (f, be) = Make(); be.On("SignIn", Ok(0.5)).On("Create", Ok(1));
            f.HostOnline(); Run(f, 3);
            Assert.AreEqual(FlowState.Done, f.State); Assert.AreEqual("K7MP3Q", f.Code);
            CollectionAssert.AreEqual(new[] { "SignIn", "Create" }, be.Ops);
        }

        [Test]
        public void SignInTimeout_RetriesAfterOneSecondAndShowsRetrying()
        {
            var (f, be) = Make(); be.On("SignIn", Never(), Ok(0.2)).On("Create", Ok(0.2));
            f.HostOnline();
            Run(f, 10.5);                                              // the 10 s timeout fires
            StringAssert.Contains("Retrying (2/3)", f.Status);
            Assert.AreEqual(1, be.Count("SignIn"), "backoff: not restarted yet");
            Run(f, 1.2);
            Assert.AreEqual(2, be.Count("SignIn"));
            Run(f, 3);
            Assert.AreEqual(FlowState.Done, f.State);
        }

        [Test]
        public void SignInKeepsTimingOut_EndsAsNoInternetAndOffersLan()
        {
            var (f, be) = Make(); be.On("SignIn", Never());
            f.HostOnline(); Run(f, 45);
            Assert.AreEqual(FlowState.Failed, f.State); Assert.AreEqual(NetErr.NoInternet, f.Error); Assert.IsTrue(f.OfferLan);
            Assert.AreEqual(3, be.Count("SignIn"), "one try and two retries");
            StringAssert.Contains("this network", f.ErrorText);
        }

        [Test]
        public void ServiceHiccup_RetriesTwiceThenGivesTheTransientToast()
        {
            var (f, be) = Make(); be.On("SignIn", Ok(0.1)).On("Create", Fail(NetErr.Transient));
            f.HostOnline(); Run(f, 12);
            Assert.AreEqual(3, be.Count("Create"));
            Assert.AreEqual(FlowState.Failed, f.State); Assert.AreEqual(NetErr.Transient, f.Error);
        }

        [Test]
        public void BackoffIsOneSecondThenTwo()
        {
            var (f, be) = Make(); be.On("SignIn", Ok(0.1)).On("Create", Fail(NetErr.Transient, 0.0));
            f.HostOnline();
            Run(f, 0.5); Assert.AreEqual(1, be.Count("Create"));
            Run(f, 0.9); Assert.AreEqual(2, be.Count("Create"), "first retry at 1 s");
            Run(f, 1.5); Assert.AreEqual(2, be.Count("Create"), "second backoff is 2 s");
            Run(f, 1.0); Assert.AreEqual(3, be.Count("Create"));
        }

        [Test]
        public void NoSuchRoom_IsNeverRetried()
        {
            var (f, be) = Make(); be.On("Join", Fail(NetErr.NoSuchRoom));
            f.JoinOnline("K7MP3Q"); Run(f, 8);
            Assert.AreEqual(FlowState.Failed, f.State); Assert.AreEqual(NetErr.NoSuchRoom, f.Error);
            Assert.AreEqual(1, be.Count("Join:"));
        }

        [Test]
        public void RoomFull_IsNeverRetried()
        {
            var (f, be) = Make(); be.On("Join", Fail(NetErr.RoomFull));
            f.JoinOnline("K7MP3Q"); Run(f, 8);
            Assert.AreEqual(NetErr.RoomFull, f.Error); Assert.AreEqual(1, be.Count("Join:"));
        }

        [Test]
        public void TypedZeroForAnO_TriesTheOtherReadingBeforeFailing()
        {
            var (f, be) = Make(); be.On("Join", Fail(NetErr.NoSuchRoom), Ok());
            f.JoinOnline("K70P3Q"); Run(f, 5);
            Assert.AreEqual(FlowState.Done, f.State);
            CollectionAssert.AreEqual(new[] { "SignIn", "Join:K70P3Q", "Join:K7OP3Q" }, be.Ops);
        }

        [Test]
        public void VersionMismatchAtApproval_IsNeverRetriedAndNamesBothBuilds()
        {
            ApprovalState a = ApprovalState.Waiting; NetFlow flow = null;
            var made = Make(() => a, () => { flow.ErrorArg = "2026-11-02.aaaa"; flow.ErrorArg2 = "old"; return NetErr.VersionMismatch; });
            flow = made.flow; var be = made.be;
            flow.JoinOnline("K7MP3Q"); Run(flow, 2); a = ApprovalState.Rejected; Run(flow, 2);
            Assert.AreEqual(NetErr.VersionMismatch, flow.Error);
            StringAssert.Contains("2026-11-02.aaaa", flow.ErrorText); StringAssert.Contains("old", flow.ErrorText);
            Assert.AreEqual(1, be.Count("Join:"));
        }

        [Test]
        public void ApprovalAfterALongFrame_IsTakenBeforeTheTimeout()   // QA-6: a cold launch's 12 s frame with the Welcome already in
        {
            ApprovalState a = ApprovalState.Waiting;
            var (f, be) = Make(() => a);
            f.JoinOnline("K7MP3Q"); Run(f, 2); Assert.AreEqual(FlowState.Working, f.State);
            a = ApprovalState.Approved; t += 12; f.Update();   // one frame, 12 s long
            Assert.AreEqual(FlowState.Done, f.State);
        }

        [Test]
        public void ApprovalTimeout_RetriesTheJoin()
        {
            var (f, be) = Make(() => ApprovalState.Waiting);
            f.JoinOnline("K7MP3Q"); Run(f, 11.5 + 1.2);
            Assert.GreaterOrEqual(be.Count("Join:"), 2);
        }

        [Test]
        public void BadPaste_FailsAtOnceWithTheBadCodeToast()
        {
            var (f, be) = Make();
            f.JoinOnline("hello"); Assert.AreEqual(NetErr.BadCode, f.Error); Assert.AreEqual(0, be.Ops.Count);
        }

        [Test]
        public void LanJoinThatNeverAnswers_SaysCantReachWithTheFirewallHint()
        {
            var (f, be) = Make(() => ApprovalState.Waiting);
            f.JoinLanAt("192.168.1.9", 7777); Run(f, 45);
            Assert.AreEqual(NetErr.LanUnreachable, f.Error); StringAssert.Contains("firewall", f.ErrorText);
        }

        [Test]
        public void Cancel_StopsTheOperationInFlight()
        {
            var (f, be) = Make(); be.On("SignIn", Never());
            f.HostOnline(); Run(f, 2); f.Cancel();
            Assert.AreEqual(FlowState.Idle, f.State); Assert.IsTrue(be.Cancelled);
        }
    }
}
