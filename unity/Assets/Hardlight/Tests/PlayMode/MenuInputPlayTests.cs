using System.Collections;
using System.IO;
using Hardlight.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Hardlight.Tests
{
    // The menus take real device input (kr0: "i can't seem to click"): a simulated mouse moves over a button and clicks it,
    // and the keyboard's Enter presses the focused one. InputTestFixture gives the test its own devices.
    public class MenuInputPlayTests : InputTestFixture
    {

        // GDD-D210: op 1 is Liberation (First Light), ?, Uplink. These tests read UPLINK READY, so the new campaign stands at op 1's Uplink raid:
        // First Light extracted through the real rules (no scrap, full armour) and the stop left.
        static void ToUndercityUplink(Metr0niks.Core.Campaign c)
        {
            Assert.IsNull(c.StartOp(Metr0niks.Core.Ops.FirstLight));
            Assert.IsNull(c.CompleteRaid(new Metr0niks.Core.RaidResult { MaxArmor = 100f, ArmorEnd = c.MaxArmorNow(), Present = true, OpId = Metr0niks.Core.Ops.FirstLight, OpStep = 0, Kind = Metr0niks.Core.StepKind.Liberation }));
            Assert.IsNull(c.LeaveRestStop());
        }
        Mouse mouse; Keyboard keyboard; HlGame game;

        public override void Setup()
        {
            base.Setup();
            mouse = InputSystem.AddDevice<Mouse>();
            keyboard = InputSystem.AddDevice<Keyboard>();
        }

        IEnumerator Load()
        {
            HlGame.SaveDirOverride = Path.Combine(Path.GetTempPath(), "hardlight-menu-" + System.Guid.NewGuid().ToString("N"));
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Scenes/HardlightRaid.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
            for (int i = 0; i < 3; i++) yield return null;
            game = HlGame.Instance;
            Assert.NotNull(game);
        }

        public override void TearDown() { HlGame.SaveDirOverride = null; base.TearDown(); }

        static Button Find(string label)
        {
            foreach (var b in Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
                if (b.isActiveAndEnabled && b.GetComponentInChildren<Text>().text.StartsWith(label)) return b;
            Assert.Fail($"no active button '{label}'");
            return null;
        }

        IEnumerator Click(Button b)
        {
            var rt = (RectTransform)b.transform;
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, rt.TransformPoint(rt.rect.center));
            Move(mouse.position, screen);
            yield return null; yield return null;
            Press(mouse.leftButton); yield return null;
            Release(mouse.leftButton); yield return null; yield return null;
        }

        [UnityTest]
        public IEnumerator AMouseClick_OnTheTitle_ThenTheGarage_ReachesTheRaid()
        {
            yield return Load();
            Assert.AreEqual(Phase.Title, game.Phase);
            yield return Click(Find("NEW CAMPAIGN"));
            Assert.AreEqual(Phase.Garage, game.Phase, "the title's button took the click");
            Assert.AreEqual(CursorLockMode.None, Cursor.lockState, "the cursor stays free in a menu");
            yield return Click(Find("DROP IN"));
            Assert.AreEqual(Phase.Splash, game.Phase, "the garage's Drop in opens the drop splash");
            Assert.IsFalse(game.Campaign.Save.InRaid, "nothing is marked in-raid during the splash");
            yield return new WaitForSecondsRealtime(Hardlight.Runtime.Ui.DropSplash.Hold + 0.4f);
            Assert.AreEqual(Phase.Raid, game.Phase, "the splash drops in by itself: no second button");
            Assert.IsTrue(game.Campaign.Save.InRaid);
        }

        [UnityTest]
        public IEnumerator Enter_OnDropIn_ThenNoSecondConfirm_ReachesTheRaid()
        {
            yield return Load();
            game.NewCampaign(); game.ShowGarage();
            for (int i = 0; i < 3; i++) yield return null;
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(Find("DROP IN").gameObject);
            yield return null;
            PressAndRelease(keyboard.enterKey);
            for (int i = 0; i < 3; i++) yield return null;
            Assert.AreEqual(Phase.Splash, game.Phase, "Enter on DROP IN shows the splash");
            float t0 = Time.realtimeSinceStartup;
            while (game.Phase == Phase.Splash && Time.realtimeSinceStartup - t0 < 5f) yield return null;
            Assert.AreEqual(Phase.Raid, game.Phase, "and the raid starts with no second press");
            // the splash holds DropSplash.Hold, then the raid is built: about 1.1 s in the Editor (the district, views and the nav), so 2.5 s of
            // margin is honest; the old 1 s failed on the tree before the S4 merge too (verifier 2026-11-16)
            Assert.LessOrEqual(Time.realtimeSinceStartup - t0, Hardlight.Runtime.Ui.DropSplash.Hold + 2.5f);
        }

        // Verifier F1: the main Enter key extracts on UPLINK READY, and that same press must not also press BACK TO THE GARAGE on the receipt.
        [UnityTest]
        public IEnumerator Enter_Extracts_AndTheReceiptStaysUp()
        {
            yield return Load();
            game.NewCampaign(); ToUndercityUplink(game.Campaign); game.ShowGarage(); game.DropIn();
            float t0 = Time.realtimeSinceStartup;
            while (game.Phase != Phase.Raid && Time.realtimeSinceStartup - t0 < 6f) yield return null;
            Assert.AreEqual(Phase.Raid, game.Phase);
            var run = Object.FindFirstObjectByType<HlRunner>(); var r = run.Raid;
            r.Enemies.Clear(); r.Queue.Clear(); r.Wave = Metr0niks.Core.RulesProfile.Default.Waves.Length; r.Breather = 0;   // wave 5 cleared on a quiet field
            t0 = Time.realtimeSinceStartup;
            while (!r.Choosing && Time.realtimeSinceStartup - t0 < 3f) yield return null;
            Assert.IsTrue(r.Choosing, "UPLINK READY: the Extract prompt is open");
            Press(keyboard.enterKey); yield return null; yield return null; yield return null;
            Release(keyboard.enterKey);
            t0 = Time.realtimeSinceStartup;
            while (game.Phase != Phase.Report && Time.realtimeSinceStartup - t0 < 5f) yield return null;
            Assert.AreEqual(Phase.Report, game.Phase, "Enter extracted");
            yield return new WaitForSecondsRealtime(1f);
            Assert.AreEqual(Phase.Report, game.Phase, "the receipt is still up 1 s later");
            Assert.IsTrue(game.Report.ShowsReceipt);
            // a press made while the screen is up still works (the guard is only for the press that opened it)
            PressAndRelease(keyboard.enterKey);
            for (int i = 0; i < 3; i++) yield return null;
            // op 1's Uplink raid takes its node: leaving its receipt opens the city map (plan "Garage hub and city map", HlGame.RouteAfterReport), not the garage.
            Assert.AreEqual(Phase.CityMap, game.Phase, "a fresh Enter presses the continue button (ON TO THE CITY MAP after an op extract) and goes to the city map");
        }

        // Verifier F1 as the player saw it (review round 3, G2): a held main Enter on UPLINK READY, with the operating system's key auto-repeat (X11
        // sends a release and a press about every 30 ms while a key is held), extracts and keeps on "pressing" when the receipt opens 1.6 s later.
        // Before the guard, a repeat pressed BACK TO THE GARAGE and the receipt never showed.
        [UnityTest]
        public IEnumerator AHeldEnter_WithKeyRepeat_OnUplinkReady_KeepsTheReceipt()
        {
            yield return Load();
            game.NewCampaign(); ToUndercityUplink(game.Campaign); game.ShowGarage(); game.DropIn();
            float t0 = Time.realtimeSinceStartup;
            while (game.Phase != Phase.Raid && Time.realtimeSinceStartup - t0 < 6f) yield return null;
            var run = Object.FindFirstObjectByType<HlRunner>(); var r = run.Raid;
            r.Enemies.Clear(); r.Queue.Clear(); r.Wave = Metr0niks.Core.RulesProfile.Default.Waves.Length; r.Breather = 0;
            t0 = Time.realtimeSinceStartup;
            while (!r.Choosing && Time.realtimeSinceStartup - t0 < 3f) yield return null;
            Assert.IsTrue(r.Choosing, "UPLINK READY");
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 2.6f)   // held 2.6 s, auto-repeating
            {
                Press(keyboard.enterKey); yield return null; yield return new WaitForSecondsRealtime(0.03f);
                Release(keyboard.enterKey); yield return null;
            }
            Assert.AreEqual(Phase.Report, game.Phase, "the hold extracted, the receipt opened under it and was not pressed away");
            yield return new WaitForSecondsRealtime(1f);
            Assert.AreEqual(Phase.Report, game.Phase, "and it is still up 1 s after the key came up");
        }

        // Verifier F1, held: a held Enter across the screen change never submits; the guard lifts when it comes up.
        [UnityTest]
        public IEnumerator AHeldEnter_DoesNotSubmitTheNextScreen()
        {
            yield return Load();
            game.NewCampaign();
            Press(keyboard.enterKey); yield return null;
            game.ShowGarage();
            for (int i = 0; i < 10; i++) yield return null;
            Assert.AreEqual(Phase.Garage, game.Phase, "the held key did not press DROP IN");
            Assert.IsTrue(game.SubmitGuarded);
            Release(keyboard.enterKey);
            yield return new WaitForSecondsRealtime(HlGame.SubmitQuiet + 0.1f); yield return null;
            Assert.IsFalse(game.SubmitGuarded, "released: menus take Enter again");
        }

        [UnityTest]
        public IEnumerator Splash_EscReturnsToTheGarage_WithNothingWritten_AndMusicSettingSaves()
        {
            yield return Load();
            game.NewCampaign(); game.ShowGarage(); game.ShowSplash();
            Assert.AreEqual(Phase.Splash, game.Phase);
            PressAndRelease(keyboard.escapeKey);
            for (int i = 0; i < 3; i++) yield return null;
            Assert.AreEqual(Phase.Garage, game.Phase);
            Assert.IsFalse(game.Campaign.Save.InRaid, "Esc on the splash writes nothing");
            float was = game.Music;
            game.Music = 0f; game.SaveSettings();
            Assert.AreEqual(0f, PlayerPrefs.GetFloat("hl.music", 1f), "music off survives a restart");
            game.Music = was; game.SaveSettings();
        }

        [UnityTest]
        public IEnumerator EscInSettings_ClosesSettings_NotThePause()
        {
            yield return Load();
            game.NewCampaign(); game.ShowGarage(); game.DropIn();
            for (int i = 0; i < 3; i++) yield return null;
            game.SetPaused(true); game.SettingsOpen = true;
            for (int i = 0; i < 2; i++) yield return null;
            Assert.IsTrue(game.SettingsOpen);
            PressAndRelease(keyboard.escapeKey);
            for (int i = 0; i < 3; i++) yield return null;
            Assert.IsFalse(game.SettingsOpen, "Esc closed Settings");
            Assert.IsTrue(game.IsPaused, "and the pause is still up");
            Assert.IsTrue(game.Pause.gameObject.activeSelf, "the pause screen shows again");
            PressAndRelease(keyboard.escapeKey);
            for (int i = 0; i < 3; i++) yield return null;
            Assert.IsFalse(game.IsPaused, "a second Esc resumes");
        }

        [UnityTest]
        public IEnumerator EscInSettings_OnTheTitle_ClosesSettings_AndStaysOnTheTitle()
        {
            yield return Load();
            yield return Click(Find("SETTINGS"));
            Assert.IsTrue(game.SettingsOpen, "the title's SETTINGS word opens the ink Settings");
            PressAndRelease(keyboard.escapeKey);
            for (int i = 0; i < 3; i++) yield return null;
            Assert.IsFalse(game.SettingsOpen);
            Assert.AreEqual(Phase.Title, game.Phase);
        }

        [UnityTest]
        public IEnumerator TabInTitleSettings_NeverLeavesTheSettingsScreen_AndTheEffectsRowReachesTheFeelLayer()
        {
            yield return Load();
            game.SettingsOpen = true;
            for (int i = 0; i < 2; i++) yield return null;
            var es = UnityEngine.EventSystems.EventSystem.current;
            for (int i = 0; i < 12; i++)
            {
                PressAndRelease(keyboard.tabKey);
                yield return null; yield return null;
                var cur = es.currentSelectedGameObject;
                Assert.IsNotNull(cur);
                Assert.IsTrue(cur.transform.IsChildOf(game.Settings.transform), $"Tab {i + 1} landed on {cur.name}, outside Settings");
            }
            float was = game.Effects;
            game.Settings.EffectsVol.value = 30;
            Assert.AreEqual(0.3f, HlGame.EffectsVolume, 1e-4f, "the feel layer reads the Effects row");
            game.Effects = was; game.SettingsOpen = false;
        }

        [UnityTest]
        public IEnumerator EscFromTheSplash_KeepsTheSeed_NoReroll()
        {
            yield return Load();
            game.NewCampaign(); game.ShowGarage();
            int seed = game.ChosenSeed;
            game.ShowSplash();
            PressAndRelease(keyboard.escapeKey);
            for (int i = 0; i < 3; i++) yield return null;
            Assert.AreEqual(Phase.Garage, game.Phase);
            Assert.AreEqual(seed, game.ChosenSeed, "DROP IN, Esc gives the same contract and condition back");
        }

        [UnityTest]
        public IEnumerator Enter_PressesTheFocusedButton_AndEscGoesBack()
        {
            yield return Load();
            for (int i = 0; i < 3; i++) yield return null;     // the title focuses its first button
            PressAndRelease(keyboard.enterKey);
            for (int i = 0; i < 3; i++) yield return null;
            Assert.AreEqual(Phase.Garage, game.Phase);
            PressAndRelease(keyboard.escapeKey);
            for (int i = 0; i < 3; i++) yield return null;
            Assert.AreEqual(Phase.Title, game.Phase);
        }

        // UI build S3: the garage's BACK key cap and Esc both go to the title; the campaign stays in memory and CONTINUE waits.
        [UnityTest]
        public IEnumerator GarageBack_AndEsc_GoToTheTitle_WithTheCampaignKept()
        {
            yield return Load();
            game.NewCampaign(); game.Campaign.Save.Level = 2; game.ShowGarage();
            var campaign = game.Campaign;
            for (int i = 0; i < 3; i++) yield return null;
            yield return Click(Find("BACK"));
            Assert.AreEqual(Phase.Title, game.Phase, "BACK goes to the title");
            Assert.AreSame(campaign, game.Campaign, "the campaign is kept");
            Find("CONTINUE");
            game.ShowGarage();
            for (int i = 0; i < 3; i++) yield return null;
            PressAndRelease(keyboard.escapeKey);
            for (int i = 0; i < 3; i++) yield return null;
            Assert.AreEqual(Phase.Title, game.Phase, "Esc does the same");
            Assert.AreSame(campaign, game.Campaign);
        }
    }
}
