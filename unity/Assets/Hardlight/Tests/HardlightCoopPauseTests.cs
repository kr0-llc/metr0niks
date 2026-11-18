using Hardlight.Netplay;
using Hardlight.Runtime;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D139, the local side of the co-op pause (Runtime/CoopPauseRules.cs): what my Esc, my menu and the feedback form send, and what a
    // room change does to my screen and my keys. One rule per test.
    public class HardlightCoopPauseTests
    {
        [Test] public void Resume_IsSentOnlyWhileTheRoomIsPaused()
        {
            Assert.IsTrue(CoopPauseRules.SendsResume(PauseState.Paused), "my pause or my partner's on my pause screen: either pilot resumes");
            Assert.IsFalse(CoopPauseRules.SendsResume(PauseState.Running), "closing a refused menu sends nothing (EX-5)");
            Assert.IsFalse(CoopPauseRules.SendsResume(PauseState.Resuming), "the countdown already runs");
        }

        [Test] public void Pause_OnlyAStandingPilotInALiveRaidStopsTheRoom()
        {
            Assert.IsTrue(CoopPauseRules.MayPauseRoom(false, true, false));
            Assert.IsFalse(CoopPauseRules.MayPauseRoom(true, true, false), "the raid ended (the 1.6 s before the report)");
            Assert.IsFalse(CoopPauseRules.MayPauseRoom(false, false, false), "extracted or lost");
            Assert.IsFalse(CoopPauseRules.MayPauseRoom(false, true, true), "a dead pilot (EX-6)");
        }

        [Test] public void FormClose_ResumesOnlyAPauseThisPilotMadeAndHolds()
        {
            Assert.AreEqual(CoopPauseRules.FormClose.Resume, CoopPauseRules.OnFormClosed(false, PauseState.Running, 255, 0), "solo");
            Assert.AreEqual(CoopPauseRules.FormClose.Resume, CoopPauseRules.OnFormClosed(true, PauseState.Paused, 1, 1), "my pause");
            Assert.AreEqual(CoopPauseRules.FormClose.KeepPauseScreen, CoopPauseRules.OnFormClosed(true, PauseState.Paused, 0, 1), "my partner paused while I typed");
            Assert.AreEqual(CoopPauseRules.FormClose.CloseLocal, CoopPauseRules.OnFormClosed(true, PauseState.Running, 255, 1), "refused: the raid ran");
            Assert.AreEqual(CoopPauseRules.FormClose.CloseLocal, CoopPauseRules.OnFormClosed(true, PauseState.Resuming, 1, 1), "the countdown runs");
        }

        [Test] public void Edge_ARoomPauseOpensMyPauseScreen()
        {
            var e = CoopPauseRules.OnRoom(PauseState.Running, PauseState.Paused, false);
            Assert.IsTrue(e.OpenMenu); Assert.IsFalse(e.ClearLatched); Assert.IsFalse(e.CloseMenu);
            Assert.IsFalse(CoopPauseRules.OnRoom(PauseState.Running, PauseState.Paused, true).OpenMenu, "already open (my own pause)");
        }

        [Test] public void Edge_TheCountdownClosesMyPauseScreenAndClearsKeys()
        {
            var e = CoopPauseRules.OnRoom(PauseState.Paused, PauseState.Resuming, true);
            Assert.IsTrue(e.CloseMenu); Assert.IsTrue(e.ClearLatched);
        }

        [Test] public void Edge_TheCountdownEndingClearsKeysAgain()
        {
            var e = CoopPauseRules.OnRoom(PauseState.Resuming, PauseState.Running, false);
            Assert.IsTrue(e.ClearLatched, "presses made during the countdown never land on tick N+1 (EX-3)");
            Assert.IsFalse(CoopPauseRules.OnRoom(PauseState.Resuming, PauseState.Running, true).CloseMenu, "a refused re-pause menu opened in the countdown stays");
        }

        [Test] public void Edge_NoChangeDoesNothing()
        {
            var e = CoopPauseRules.OnRoom(PauseState.Paused, PauseState.Paused, false);
            Assert.IsFalse(e.OpenMenu || e.CloseMenu || e.ClearLatched);
        }
    }
}
