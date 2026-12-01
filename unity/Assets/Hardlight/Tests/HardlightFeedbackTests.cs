using Hardlight.Netplay;
using Hardlight.Runtime;
using Hardlight.Runtime.Diag;
using Hardlight.Runtime.Ui;
using Metr0niks.Feedback;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // Hardlight on the shared feedback modal (Runtime/Diag/HardlightFeedback.cs, review 2026-12-01): when the card pauses and resumes a raid,
    // the co-op room's resume while the card is up, the garage's key gate, and the level and context a report carries. Pure decisions.
    public class HardlightFeedbackTests
    {
        [TearDown] public void TearDown()
        {
            if (FeedbackModal.Instance != null) UnityEngine.Object.DestroyImmediate(FeedbackModal.Instance.gameObject);
            FeedbackSource.Reset();
        }

        // ---- pause on open, resume on close

        [Test] public void Solo_TheCardPausesALiveRaid_AndResumesIt()
        {
            Assert.IsTrue(HardlightFeedback.PausesOnOpen(true, false, false), "a live, running raid pauses under the card");
            Assert.AreEqual(HardlightFeedback.CloseStep.EndFormPause, HardlightFeedback.OnClose(true, true, true, false), "its own pause ends on close");
            Assert.AreEqual(CoopPauseRules.FormClose.Resume, CoopPauseRules.OnFormClosed(false, PauseState.Running, -1, 0), "solo: EndFormPause resumes");
        }

        [Test] public void AnAlreadyPausedRaid_StaysPausedAfterTheCard()
        {
            Assert.IsFalse(HardlightFeedback.PausesOnOpen(true, true, false), "opened from the pause menu or Settings > Report a bug: no pause of its own");
            Assert.AreEqual(HardlightFeedback.CloseStep.Nothing, HardlightFeedback.OnClose(true, false, true, false), "the pause it found stays");
        }

        [Test] public void AnEndedRaid_IsNotPaused()
        {
            Assert.IsFalse(HardlightFeedback.PausesOnOpen(true, false, true));
            Assert.IsFalse(HardlightFeedback.PausesOnOpen(false, false, false), "outside a raid nothing pauses");
            Assert.AreEqual(HardlightFeedback.CloseStep.Nothing, HardlightFeedback.OnClose(false, false, false, false), "outside a raid the cursor is left alone");
        }

        [Test] public void ARunningRaid_TakesTheCursorBack_UnlessSettingsIsOpen()
        {
            Assert.AreEqual(HardlightFeedback.CloseStep.LockCursor, HardlightFeedback.OnClose(true, false, false, false));
            Assert.AreEqual(HardlightFeedback.CloseStep.Nothing, HardlightFeedback.OnClose(true, false, false, true));
        }

        [Test] public void CoOp_TheCardResumesOnlyItsOwnPause_ThroughEndFormPause()
        {
            Assert.AreEqual(HardlightFeedback.CloseStep.EndFormPause, HardlightFeedback.OnClose(true, true, true, false));
            Assert.AreEqual(CoopPauseRules.FormClose.Resume, CoopPauseRules.OnFormClosed(true, PauseState.Paused, 1, 1), "my pause: the room resumes");
            Assert.AreEqual(CoopPauseRules.FormClose.KeepPauseScreen, CoopPauseRules.OnFormClosed(true, PauseState.Paused, 0, 1), "my partner took the pause: it stays");
            Assert.AreEqual(HardlightFeedback.CloseStep.Nothing, HardlightFeedback.OnClose(true, false, true, false), "a partner's pause I found: no resume sent");
        }

        // ---- the room resuming while the card is up (review 1)

        [Test] public void CoOp_ARoomResumeWhileTheCardIsUp_KeepsMyMechMuted_UntilItCloses()
        {
            var e = CoopPauseRules.OnRoom(PauseState.Paused, PauseState.Resuming, true, keysTaken: true);
            Assert.IsFalse(e.CloseMenu, "the note's keys never drive the mech: my pause stays");
            Assert.IsTrue(e.CloseLater); Assert.IsTrue(e.ClearLatched);
            Assert.IsFalse(CoopPauseRules.CloseAfterCard(true, true, true, PauseState.Running), "still typing");
            Assert.IsTrue(CoopPauseRules.CloseAfterCard(true, false, true, PauseState.Running), "the card closed: my menu closes now");
            Assert.IsFalse(CoopPauseRules.CloseAfterCard(true, false, true, PauseState.Paused), "the room paused again: the menu stays");
            Assert.IsFalse(CoopPauseRules.CloseAfterCard(true, false, false, PauseState.Running), "already closed (EndFormPause)");
            Assert.IsTrue(CoopPauseRules.OnRoom(PauseState.Paused, PauseState.Resuming, true).CloseMenu, "no card: the countdown closes it as before");
        }

        [Test] public void TheOpenCard_TakesTheKeys()
        {
            Assert.IsFalse(HlGame.KeysTakenBy(false), "nothing open");
            Assert.IsTrue(HlGame.KeysTakenBy(true), "Settings");
            FeedbackModal.Ensure().Open(null);
            Assert.IsTrue(FeedbackModal.OwnsKeys);
            Assert.IsTrue(HlGame.KeysTakenBy(false), "the feedback card");
        }

        // ---- the garage gate (review 2)

        [Test] public void Garage_ReadsNoKeysWhileTheCardIsOpen()
        {
            Assert.IsTrue(GarageScreen.ReadsKeys(true, HlGame.KeysTakenBy(false), false), "the garage reads its keys");
            FeedbackModal.Ensure().Open(null);
            Assert.IsFalse(GarageScreen.ReadsKeys(true, HlGame.KeysTakenBy(false), false), "Q/E/WASD/Enter typed into the note never switch tabs or buy");
            Assert.IsFalse(GarageScreen.ReadsKeys(true, false, true), "the dev console");
            Assert.IsFalse(GarageScreen.ReadsKeys(false, false, false), "another screen");
        }

        // ---- what the report carries

        [Test] public void Level_InARaid_IsLevelAndDistrict_ElseTheScreen()
        {
            Assert.AreEqual("level 3 · Undercity", HardlightFeedback.LevelText(true, 3, "Undercity", "Raid"));
            Assert.AreEqual("garage", HardlightFeedback.LevelText(false, 0, "", "Garage"));
            Assert.AreEqual("", HardlightFeedback.LevelText(false, 0, "", null));
        }

        [Test] public void Context_InARaid_CarriesSeedsTickMechAndCoop()
        {
            string j = HardlightFeedback.RaidJson(3, "Undercity", 77, 4, 812, true, 1.25f, -2f, true);
            StringAssert.StartsWith("{\"inRaid\":true,\"level\":3,\"district\":\"Undercity\",\"raidSeed\":77,\"districtSeed\":4,\"tick\":812,", j);
            StringAssert.Contains("\"mech\":{\"x\":1.", j);
            StringAssert.EndsWith("\"coop\":true}", j);
            StringAssert.DoesNotContain("\"mech\"", HardlightFeedback.RaidJson(1, "A", 1, 4, 0, false, 0, 0, false), "no mech: no mech key");
        }

        [Test] public void Context_OutsideARaid_IsTheScreen()
        {
            Assert.AreEqual("{\"inRaid\":false,\"phase\":\"Garage\"}", HardlightFeedback.ScreenJson("Garage"));
            if (HlRunner.Instance == null) { Assert.AreEqual("{\"inRaid\":false,\"phase\":\"\"}", HardlightFeedback.Context()); Assert.AreEqual("", HardlightFeedback.Level()); }
        }
    }
}
