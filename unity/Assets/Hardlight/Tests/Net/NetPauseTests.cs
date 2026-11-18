using Hardlight.Netplay;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D139: the co-op pause state machine the host owns (Net/NetPause.cs). One rule per test.
    public class NetPauseTests
    {
        static NetPause Live() { var p = new NetPause(); p.Begin(); return p; }

        [Test]
        public void Request_OutsideARaid_IsRefused()
        {
            var p = new NetPause();
            Assert.AreEqual(PauseResult.Refused, p.Request(1, true, 0));
            Assert.AreEqual(PauseRefusal.NotInRaid, p.LastRefusal);
            Assert.AreEqual(PauseState.Running, p.State);
            p.Begin(); p.End();
            Assert.AreEqual(PauseResult.Refused, p.Request(0, true, 1), "after the raid ended too");
        }

        [Test]
        public void Request_APilotPauses_AndTheRoomNamesThem()
        {
            var p = Live();
            Assert.AreEqual(PauseResult.Paused, p.Request(1, true, 10));
            Assert.AreEqual(PauseState.Paused, p.State); Assert.AreEqual(1, p.By); Assert.IsTrue(p.Frozen);
        }

        [Test]
        public void Request_EitherPilotResumes_IntoAThreeSecondCountdown()
        {
            var p = Live(); p.Request(1, true, 10);
            Assert.AreEqual(PauseResult.Resuming, p.Request(0, false, 12), "the partner resumes: nobody is held hostage");
            Assert.AreEqual(PauseState.Resuming, p.State); Assert.IsTrue(p.Frozen, "the world stays still through the countdown");
            Assert.AreEqual(3.0, p.ResumeIn(12), 1e-9);
            Assert.IsFalse(p.Tick(14.9)); Assert.AreEqual(PauseState.Resuming, p.State);
            Assert.IsTrue(p.Tick(15.0)); Assert.AreEqual(PauseState.Running, p.State); Assert.AreEqual(NetPause.NoSlot, p.By);
        }

        [Test]
        public void Request_ThePauserResumesToo()
        {
            var p = Live(); p.Request(0, true, 10);
            Assert.AreEqual(PauseResult.Resuming, p.Request(0, false, 11));
        }

        [Test]
        public void Request_APauseDuringTheCountdown_PausesAgain()
        {
            var p = Live(); p.Request(0, true, 10); p.Request(0, false, 11);
            Assert.AreEqual(PauseResult.Paused, p.Request(1, true, 12));
            Assert.AreEqual(PauseState.Paused, p.State); Assert.AreEqual(1, p.By);
            Assert.IsFalse(p.Tick(20), "the old countdown is gone");
        }

        [Test]
        public void Request_RepeatsAreUnchanged()
        {
            var p = Live();
            Assert.AreEqual(PauseResult.Unchanged, p.Request(0, false, 1), "resume on a running room");
            p.Request(0, true, 2);
            Assert.AreEqual(PauseResult.Unchanged, p.Request(1, true, 3), "pause on a paused room");
            Assert.AreEqual(0, p.By, "the first pauser keeps the name");
            p.Request(1, false, 4);
            Assert.AreEqual(PauseResult.Unchanged, p.Request(0, false, 5), "resume during the countdown");
        }

        [Test]
        public void Budget_ThreePausesPerPilotPerSixtySeconds_TheFourthIsRefused()
        {
            var p = Live();
            for (int i = 0; i < NetPause.PauseBudget; i++)
            {
                Assert.AreEqual(PauseResult.Paused, p.Request(1, true, 10 + i * 5), "pause " + (i + 1));
                p.Request(1, false, 11 + i * 5); p.Tick(15 + i * 5);
            }
            Assert.AreEqual(PauseResult.Refused, p.Request(1, true, 30));
            Assert.AreEqual(PauseRefusal.Budget, p.LastRefusal);
            Assert.AreEqual(PauseState.Running, p.State, "a refused pilot leaves the raid running");
        }

        [Test]
        public void Budget_IsPerPilot()
        {
            var p = Live();
            for (int i = 0; i < 3; i++) { p.Request(1, true, i * 5); p.Request(1, false, i * 5 + 1); p.Tick(i * 5 + 4.5); }
            Assert.AreEqual(PauseResult.Paused, p.Request(0, true, 20), "the partner still has their three");
        }

        [Test]
        public void Budget_RefillsAsTheWindowRolls()
        {
            var p = Live();
            for (int i = 0; i < 3; i++) { p.Request(1, true, i * 5); p.Request(1, false, i * 5 + 1); p.Tick(i * 5 + 4.5); }
            Assert.AreEqual(0, p.BudgetLeft(1, 59.9));
            Assert.AreEqual(1, p.BudgetLeft(1, 60.0), "the first pause left the window");
            Assert.AreEqual(PauseResult.Paused, p.Request(1, true, 60.0));
        }

        [Test]
        public void Budget_APauseDuringTheCountdownCountsAsAStart()
        {
            var p = Live(); p.Request(1, true, 0); p.Request(1, false, 1); p.Request(1, true, 2);
            Assert.AreEqual(1, p.BudgetLeft(1, 3));
        }

        [Test]
        public void Max_APauseEndsByItselfAfterThreeHundredSeconds_ThroughTheCountdown()
        {
            var p = new NetPause(allowance: 1000); p.Begin(); p.Request(0, true, 100);   // past the 120 s allowance: the cap alone
            Assert.IsFalse(p.Tick(399.9)); Assert.AreEqual(PauseState.Paused, p.State);
            Assert.IsTrue(p.Tick(400)); Assert.AreEqual(PauseState.Resuming, p.State);
            Assert.IsTrue(p.Tick(403)); Assert.AreEqual(PauseState.Running, p.State);
        }

        [Test]
        public void Leaving_ThePauserLeavingStartsTheCountdown()
        {
            var p = Live(); p.Request(1, true, 10);
            Assert.IsTrue(p.PilotLeft(1, 12)); Assert.AreEqual(PauseState.Resuming, p.State);
            Assert.AreEqual(15, p.ResumeAt, 1e-9);
        }

        [Test]
        public void Leaving_TheOtherPilotLeavingKeepsThePause()
        {
            var p = Live(); p.Request(0, true, 10);
            Assert.IsFalse(p.PilotLeft(1, 12)); Assert.AreEqual(PauseState.Paused, p.State);
        }

        [Test]
        public void Begin_ANewRaidRunsWithFullBudgets()
        {
            var p = Live();
            for (int i = 0; i < 3; i++) { p.Request(1, true, i * 5); p.Request(1, false, i * 5 + 1); }
            p.Begin();
            Assert.AreEqual(PauseState.Running, p.State); Assert.AreEqual(NetPause.PauseBudget, p.BudgetLeft(1, 16));
        }

        [Test]
        public void Request_ABadSlotIsRefused()
        {
            var p = Live();
            Assert.AreEqual(PauseResult.Refused, p.Request(-1, true, 0)); Assert.AreEqual(PauseRefusal.BadSlot, p.LastRefusal);
        }
    
        [Test]
        public void Allowance_PastItsSecondsAPilotIsRefused()
        {
            var p = new NetPause(allowance: 120); p.Begin();
            p.Request(1, true, 0); p.Request(1, false, 100); p.Tick(103);   // 103 s used (the countdown counts)
            Assert.AreEqual(103, p.Used(1, 103), 1e-9);
            Assert.AreEqual(PauseResult.Paused, p.Request(1, true, 200)); p.Tick(217);
            Assert.AreEqual(PauseState.Resuming, p.State, "at 120 s the pause counts down by itself");
            p.Tick(221);
            Assert.AreEqual(PauseResult.Refused, p.Request(1, true, 300)); Assert.AreEqual(PauseRefusal.Allowance, p.LastRefusal);
            Assert.AreEqual(PauseResult.Paused, p.Request(0, true, 300), "the partner keeps their own seconds");
        }

        [Test]
        public void Allowance_ThePauserIsChargedEvenWhenThePartnerResumes()
        {
            var p = Live(); p.Request(1, true, 0); p.Request(0, false, 10); p.Tick(13);
            Assert.AreEqual(13, p.Used(1, 13), 1e-9); Assert.AreEqual(0, p.Used(0, 13), 1e-9);
        }

        [Test]
        public void Allowance_ANewRaidGivesItBack()
        {
            var p = Live(); p.Request(1, true, 0); p.Tick(50); p.Begin();
            Assert.AreEqual(0, p.Used(1, 60), 1e-9);
        }
    }
}
