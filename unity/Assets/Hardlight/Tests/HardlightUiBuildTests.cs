using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Hardlight.Tests
{
    // Hardlight UI build S1 (BOARD plan 2026-11-16): title poster, drop splash, pause per canon pause-v1, ink Settings, simple report.
    // Views only; one rule per test.
    public class HardlightUiBuildTests
    {
        HlGame g;
        readonly Dictionary<string, (bool has, string s, float f, int i)> saved = new Dictionary<string, (bool, string, float, int)>();
        static readonly string[] Keys = { HlGame.VolumeKey, HlMusic.Key, HlGame.EffectsKey, HlGame.MouseKey, HlGame.InvertKey, CameraViews.Key, TipSettings.ShowKey, FeelSettings.Key };
        bool reducedWas;

        [SetUp]
        public void Make()
        {
            saved.Clear();
            foreach (var k in Keys) saved[k] = (PlayerPrefs.HasKey(k), PlayerPrefs.GetString(k, ""), PlayerPrefs.GetFloat(k, 0f), PlayerPrefs.GetInt(k, 0));
            reducedWas = FeelSettings.Reduced;
            g = new GameObject("game").AddComponent<HlGame>();
        }

        [TearDown]
        public void Drop()
        {
            Object.DestroyImmediate(g.gameObject);
            FeelSettings.Reduced = reducedWas;
            foreach (var kv in saved)
            {
                PlayerPrefs.DeleteKey(kv.Key);
                if (!kv.Value.has) continue;
                // restore by the type the game writes
                if (kv.Key == HlGame.InvertKey || kv.Key == CameraViews.Key || kv.Key == TipSettings.ShowKey || kv.Key == FeelSettings.Key) PlayerPrefs.SetInt(kv.Key, kv.Value.i);
                else PlayerPrefs.SetFloat(kv.Key, kv.Value.f);
            }
            PlayerPrefs.Save();
        }

        Campaign WithCampaign(int level = 2) { g.Campaign = new Campaign(CampaignSave.NewCampaign(7)); g.Campaign.Save.Level = level; return g.Campaign; }

        static Raid MakeRaid(int players = 1, int level = 2) =>
            new Raid(HlTune.Seed, players, false, HlTune.Seed, HlTune.MechSpeed, null, level, new LevelPlan { Level = level, Condition = Condition.HeatWave, Twist = Twist.Wave4Elite });

        static IEnumerable<Text> Texts(Component c) => c.GetComponentsInChildren<Text>(true);

        // ---- no IMGUI in the player's path

        [Test]
        public void TheTitleButton_ReadsJustContinue_WithACampaign()
        {
            Assert.AreEqual("CONTINUE", TitleScreen.PrimaryLabel(7), "no alert text (fc37fec1)");
            Assert.AreEqual("CONTINUE", TitleScreen.PrimaryLabel(1));
            Assert.AreEqual("NEW CAMPAIGN", TitleScreen.PrimaryLabel(0));
        }

        [Test]
        public void NoRuntimeType_DeclaresOnGUI()
        {
            var bad = typeof(HlGame).Assembly.GetTypes()
                .Where(t => t.Namespace == null || !t.Namespace.Contains(".Dev"))
                .Where(t => t.GetMethod("OnGUI", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly) != null)
                .Select(t => t.FullName).ToList();
            CollectionAssert.IsEmpty(bad, "IMGUI in Hardlight.Runtime: " + string.Join(", ", bad));
        }

        [Test]
        public void TheOpNote_ShowsInItsScreen_HidesOnTheTitle_AndExpires()
        {
            var go = new GameObject("op note test"); var game = go.AddComponent<HlGame>();
            try
            {
                game.ShowOpNote("Op saved at this rest stop.", false, 100f);
                game.TickOpNote(101f, Phase.Garage); Assert.AreEqual("Op saved at this rest stop.", game.OpNoteShown, "up on the menus");
                game.TickOpNote(101f, Phase.Raid); Assert.IsNull(game.OpNoteShown, "a menu note never shows in a raid");
                game.TickOpNote(101f, Phase.Title); Assert.IsNull(game.OpNoteShown, "never on the title");
                game.TickOpNote(107.9f, Phase.Garage); Assert.IsNotNull(game.OpNoteShown);
                game.TickOpNote(108.1f, Phase.Garage); Assert.IsNull(game.OpNoteShown, "gone after 8 s");
                game.ShowOpNote("Room op did not check out.", true, 200f);
                game.TickOpNote(205f, Phase.Raid); Assert.IsNotNull(game.OpNoteShown);
                game.TickOpNote(206.1f, Phase.Raid); Assert.IsNull(game.OpNoteShown, "a raid note lasts 6 s");
            }
            finally { Object.DestroyImmediate(go); }
        }

        // ---- text sizes at the 1920x1080 reference

        [Test]
        public void EveryMenuText_IsAtLeast22px()
        {
            WithCampaign();
            var r = MakeRaid(); g.LastPlan = r.Plan;
            var title = TitleScreen.Create(g); title.Show(true);
            var splash = DropSplash.Create(g); splash.Show(true);
            var pause = PauseScreen.Create(g); pause.Show(true); pause.Fill(r, 0);
            var settings = SettingsScreen.Create(g); settings.Open(false);
            var report = ReportScreen.Create(g); report.Show(true); report.Open(r);
            foreach (var c in new Component[] { title, splash, pause, settings, report })
                foreach (var t in Texts(c)) Assert.GreaterOrEqual(t.fontSize, 22, $"{c.name}/{t.name} '{t.text}'");
        }

        // ---- title

        [Test]
        public void TheTitle_SaysContinueLevelN_WithACampaign_AndNewClimbWithout()
        {
            var title = TitleScreen.Create(g); title.Show(true);
            Assert.AreEqual("NEW CAMPAIGN", title.Primary.GetComponentInChildren<Text>().text);
            Assert.IsFalse(title.NewClimbWord.gameObject.activeSelf, "no second NEW CLIMB in the small words");
            WithCampaign(2); title.Show(true);
            Assert.AreEqual("CONTINUE", title.Primary.GetComponentInChildren<Text>().text);
            Assert.IsTrue(title.NewClimbWord.gameObject.activeSelf);
        }

        [Test]
        public void TheTitle_HasNoCardControlsOrBankLine_AndTheLogoZeroIsPink()
        {
            var title = TitleScreen.Create(g); title.Show(true);
            foreach (var t in Texts(title)) { StringAssert.DoesNotContain("Banked scrap", t.text); StringAssert.DoesNotContain("LMB", t.text); }
            Assert.IsTrue(Texts(title).Any(t => t.text == "Metr<color=#ff4f9a>0</color>niks"));
        }

        [Test]
        public void NewClimb_WithACampaign_AsksFirst()
        {
            var c = WithCampaign(3);
            var title = TitleScreen.Create(g); title.Show(true);
            title.NewClimbWord.onClick.Invoke();
            Assert.IsTrue(title.Confirming, "NEW CLIMB asks once");
            Assert.AreSame(c, g.Campaign, "and nothing is dropped yet");
            StringAssert.Contains("save code", title.Ask.Message.text);
            Assert.AreEqual(new[] { "COPY SAVE CODE", "GO ON", "BACK" }, title.Ask.Buttons.Select(b => b.GetComponentInChildren<Text>().text).ToArray());
        }

        [Test]
        public void TheTitleButtons_GoQuiet_WhileTheQuestionIsUp()
        {
            WithCampaign(3);
            var title = TitleScreen.Create(g); title.Show(true);
            title.SyncInteractable();
            Assert.IsTrue(title.MainInteractable);
            Assert.IsTrue(title.QuitWord.IsInteractable());
            title.QuitWord.onClick.Invoke(); title.SyncInteractable();
            Assert.IsFalse(title.MainInteractable, "Tab and the arrows cannot reach the title behind the question");
            Assert.IsFalse(title.QuitWord.IsInteractable());
            Assert.IsTrue(title.Ask.Buttons[2].IsInteractable(), "the question's own buttons still work");
        }

        [Test]
        public void TheTitleLogo_StaysOnScreen()
        {
            var title = TitleScreen.Create(g); title.Show(true);
            var logo = Texts(title).First(t => t.text == HlUi.Logo).rectTransform;
            Assert.GreaterOrEqual(logo.anchoredPosition.x - logo.sizeDelta.x / 2f, -960f, "the M is inside the 1920 reference");
        }

        [Test]
        public void Quit_WithACampaign_AsksFirst_AndBackCancels()
        {
            WithCampaign(3);
            var title = TitleScreen.Create(g); title.Show(true);
            title.QuitWord.onClick.Invoke();
            Assert.IsTrue(title.Confirming, "QUIT asks once");
            title.Ask.Buttons[2].onClick.Invoke();
            Assert.IsFalse(title.Confirming);
        }

        [Test]
        public void TheTitle_SaveCodeCard_IsUGui_AndLoadsACode()
        {
            var title = TitleScreen.Create(g); title.Show(true);
            Assert.IsNotNull(title.ResumeField, "an InputField, not IMGUI");
            Assert.IsTrue(Texts(title).Any(t => t.text == "Have a save code?"));
        }

        [Test]
        public void TheBackdropSwitch_SetsTheCamera_ForEachMode()
        {
            var cam = new GameObject("cam").AddComponent<Camera>();
            try
            {
                var garage = new Vector3(96f, 140f, -160f);
                var b = new TitleBackdrop(); var root = new GameObject("root", typeof(RectTransform)).GetComponent<RectTransform>();
                b.Attach(root);
                Assert.AreEqual(TitleBackdrop.Mode.Loop, b.Current, "the garage loop is the default (UI S4)");
                Assert.IsFalse(b.NeedsGarage, "the 3D bay is off while the loop shows");
                b.Set(TitleBackdrop.Mode.LiveGarage, null);
                b.Place(cam, garage, 0f);
                Assert.Less(Vector3.Distance(cam.transform.position, garage), 40f, "LiveGarage: the camera is in the bay");
                Assert.AreEqual(TitleBackdrop.GarageFov, cam.fieldOfView, 1e-4f);
                Assert.Greater(Vector3.Dot(cam.transform.forward, (garage + TitleBackdrop.GarageLook - cam.transform.position).normalized), 0.99f, "and looks at the mech");
                Assert.IsTrue(b.NeedsGarage); Assert.IsFalse(b.Image.gameObject.activeSelf);
                b.Set(TitleBackdrop.Mode.CityOrbit, null); b.Place(cam, garage, 30f);
                Assert.AreEqual(TitleBackdrop.OrbitRadius, Vector3.Distance(cam.transform.position, TitleBackdrop.OrbitCentre), 0.01f, "CityOrbit: the orbit over the district");
                Assert.IsFalse(b.NeedsGarage);
                var tex = new Texture2D(16, 9);
                b.Set(TitleBackdrop.Mode.Still, tex);
                Assert.AreEqual(TitleBackdrop.Mode.Still, b.Current); Assert.IsTrue(b.Image.gameObject.activeSelf); Assert.AreSame(tex, b.Image.texture);
                b.Set(TitleBackdrop.Mode.Still, null);
                Assert.AreEqual(TitleBackdrop.Mode.LiveGarage, b.Current, "a Still with no picture falls back to the live bay");
                Object.DestroyImmediate(tex); Object.DestroyImmediate(root.gameObject);
            }
            finally { Object.DestroyImmediate(cam.gameObject); }
        }

        // ---- drop splash

        [Test]
        public void TheSplash_DropsAtHold_AndAKeySkipsOnlyAfterOneSecond()
        {
            Assert.AreEqual(2.5f, DropSplash.Hold); Assert.AreEqual(1f, DropSplash.SkipAfter);
            Assert.AreEqual(DropSplash.Step.Wait, DropSplash.Next(0.5f, true), "a key before 1 s does nothing");
            Assert.AreEqual(DropSplash.Step.Drop, DropSplash.Next(1.05f, true), "a key after 1 s skips");
            Assert.AreEqual(DropSplash.Step.Wait, DropSplash.Next(2.4f, false));
            Assert.AreEqual(DropSplash.Step.Drop, DropSplash.Next(2.5f, false), "2.5 s drops in by itself");
        }

        static OpStamp Step(int op, int step) { var d = Ops.Get(op); return new OpStamp { OpId = op, Step = step, Kind = d.Route[step], Alert = d.Alert }; }

        [Test]
        public void TheSplash_HasEveryDistrictScene()
        {
            foreach (var name in DropSplash.UndercityPanels.Concat(DropSplash.FoundryPanels))
            {
                var sc = DropSplash.Scene(name);
                Assert.IsNotNull(sc, name); Assert.IsNotNull(sc.Plate, name); Assert.IsNotNull(sc.Breaker, name); Assert.IsNotNull(sc.Seq, name);
            }
        }

        [Test]
        public void TheSplash_TitleIsTheOpsDistrict()
        {
            Assert.AreEqual("UNDERCITY", DropSplash.Title(Step(1, 0)), "op 1, First Light");
            foreach (int st in new[] { 0, 2, 4 }) Assert.AreEqual("FOUNDRY BELT", DropSplash.Title(Step(2, st)), "op 2 step " + st);
        }

        [Test]
        public void TheSplash_PanelIsPickedByDistrictAndStep()
        {
            Assert.AreEqual("smelter-row", DropSplash.PanelName(Step(2, 0), 7), "Foundry Convoy");
            Assert.AreEqual("freight-yard", DropSplash.PanelName(Step(2, 2), 7), "Foundry Sabotage");
            Assert.AreEqual("smelter-row", DropSplash.PanelName(Step(2, 4), 7), "Foundry Uplink raid");
            for (int seed = 1; seed < 40; seed++) Assert.AreEqual("underpass", DropSplash.PanelName(Step(1, 0), seed), "First Light: the r10 underpass drop, every seed");
        }

        [Test]
        public void TheSplash_OpLineNamesOpAndMissionType()
        {
            Assert.AreEqual("OP 1 · FIRST LIGHT", DropSplash.OpLine(Step(1, 0)), "kr0 2026-12-02: op 1 starts with First Light");
            Assert.AreEqual("OP 1 · UPLINK RAID", DropSplash.OpLine(Step(1, 2)), "the Undercity's Uplink raid has no name of its own");
            Assert.AreEqual("OP 2 · CONVOY", DropSplash.OpLine(Step(2, 0)), "ASSET-055 r7: no step count");
            Assert.AreEqual("OP 2 · SABOTAGE", DropSplash.OpLine(Step(2, 2)), "GDD glossary: Strike is never on screen");
            Assert.AreEqual("OP 2 · UPLINK RAID", DropSplash.OpLine(Step(2, 4)));
        }

        [Test]
        public void TheSplash_OpLineShowsNoAlertOrLevel()
        {
            foreach (var s in new[] { Step(1, 0), Step(2, 0), Step(2, 2), Step(2, 4), OpStamp.None })
            {
                var line = DropSplash.OpLine(s);
                StringAssert.DoesNotContain("ALERT", line, "kr0 2026-11-20: the alert has its own meter"); StringAssert.DoesNotContain("LEVEL", line); StringAssert.DoesNotContain("'", line);
            }
        }

        [Test]
        public void TheSplash_OutsideAnOp_ShowsTheUndercityAlone()
        {
            Assert.AreEqual("", DropSplash.OpLine(OpStamp.None), "the dev climb or a co-op climb room: no op line");
            Assert.AreEqual("UNDERCITY", DropSplash.Title(OpStamp.None));
            CollectionAssert.Contains(DropSplash.UndercityPanels, DropSplash.PanelName(OpStamp.None, 11));
        }

        [Test]
        public void TheSplash_LettersLevelAndDistrict_AndHasNoButton()
        {
            WithCampaign(3);
            var s = DropSplash.Create(g); s.Show(true);
            Assert.AreEqual("OP 1 · FIRST LIGHT", s.Level.text, "kr0 2026-12-02: a new save drops into First Light, and the splash says so");
            Assert.AreEqual("UNDERCITY", s.District.text, "First Light plays in the Undercity");
            s.Fill(OpStamp.None, 1, null); Assert.AreEqual("", s.Level.text, "outside an op (the dev climb): no op line");
            Assert.AreEqual(0, s.GetComponentsInChildren<Button>(true).Length, "no DEPLOY: the splash drops in by itself");
            Assert.IsFalse(Texts(s).Any(t => t.text.Contains("REPLAY") || t.text.Contains("Twist")), "no seed and no twist");
            Assert.AreEqual(TipText.BriefingLine, s.Job.text, "the one-line job under the stickers");
            StringAssert.Contains("Uplink", s.Job.text); StringAssert.Contains("the Juggernaut", s.Job.text);
        }

        // ---- settings

        [Test]
        public void EverySettingsRow_WritesItsKey()
        {
            var s = SettingsScreen.Create(g); s.Open(false);
            foreach (var k in Keys) PlayerPrefs.DeleteKey(k);
            s.SetCamera(2); Assert.AreEqual(2, PlayerPrefs.GetInt(CameraViews.Key, -1));
            s.SetMaster(40); Assert.AreEqual(0.4f, PlayerPrefs.GetFloat(HlGame.VolumeKey, -1f), 1e-4f);
            s.SetMusic(0); Assert.AreEqual(0f, PlayerPrefs.GetFloat(HlMusic.Key, -1f), 1e-4f);
            s.SetEffects(70); Assert.AreEqual(0.7f, PlayerPrefs.GetFloat(HlGame.EffectsKey, -1f), 1e-4f);
            s.SetMouse(200); Assert.AreEqual(HlGame.MouseDefault * 2f, PlayerPrefs.GetFloat(HlGame.MouseKey, -1f), 1e-4f);
            s.SetInvert(true); Assert.AreEqual(1, PlayerPrefs.GetInt(HlGame.InvertKey, -1));
            s.SetTips(false); Assert.AreEqual(0, PlayerPrefs.GetInt(TipSettings.ShowKey, -1));
            s.SetReduced(true); Assert.AreEqual(1, PlayerPrefs.GetInt(FeelSettings.Key, -1)); Assert.IsTrue(FeelSettings.Reduced);
        }

        [Test]
        public void SettingsShaderSheet_FollowsTheShippedList_AfterABuild()
        {
            // Sandbox Look tab Apply (slice 5): the sheet was built from the old list, so its buttons must be rebuilt, never pick a look other than their label
            const string SK = Hardlight.Runtime.Dressing.LookProfile.ShaderKey, ST = Hardlight.Runtime.Dressing.LookProfile.StyleKey;
            bool hadS = PlayerPrefs.HasKey(SK), hadT = PlayerPrefs.HasKey(ST); int oldS = PlayerPrefs.GetInt(SK, 0), oldT = PlayerPrefs.GetInt(ST, 0);
            Hardlight.Runtime.Dressing.LookProfile.ResetShipped();
            try
            {
                var s = SettingsScreen.Create(g); s.Open(false);
                Assert.AreEqual(Hardlight.Runtime.Dressing.LookProfile.Menu.Length, s.Shaders.Length);
                var d = Hardlight.Runtime.Dressing.LookProfile.CodeShipped();
                Assert.IsTrue(Hardlight.Runtime.Dressing.LookProfile.SetShippedHidden(d, 7, true)); Assert.IsTrue(Hardlight.Runtime.Dressing.LookProfile.SetShippedHidden(d, 3, true));   // Cel, Flat Kit: Two band
                Assert.IsTrue(Hardlight.Runtime.Dressing.LookProfile.UseShipped(d));
                s.SyncShipped();
                Assert.AreEqual(Hardlight.Runtime.Dressing.LookProfile.Menu.Length, s.Shaders.Length, "one button per shipped look");
                for (int i = 0; i < s.Shaders.Length; i++)
                {
                    Assert.AreEqual(Loc.T(Hardlight.Runtime.Dressing.LookProfile.MenuKey(i)), s.Shaders[i].GetComponentInChildren<Text>(true).text, "button " + i + " carries Menu[" + i + "]'s label");
                    s.Shaders[i].onClick.Invoke();
                    Assert.AreEqual(i, Hardlight.Runtime.Dressing.LookProfile.MenuIndex, "button " + i + " picks Menu[" + i + "]");
                }
            }
            finally
            {
                Hardlight.Runtime.Dressing.LookProfile.ResetShipped();
                if (hadS) PlayerPrefs.SetInt(SK, oldS); else PlayerPrefs.DeleteKey(SK);
                if (hadT) PlayerPrefs.SetInt(ST, oldT); else PlayerPrefs.DeleteKey(ST);
                Hardlight.Runtime.Dressing.LookProfile.SetStyle(Hardlight.Runtime.Dressing.LookProfile.DefaultStyle); Hardlight.Runtime.Dressing.LookProfile.SetShader(Hardlight.Runtime.Dressing.LookProfile.DefaultShader);
            }
        }

        [Test]
        public void TheSlider_DrivesItsRow()
        {
            var s = SettingsScreen.Create(g); s.Open(false);
            s.EffectsVol.value = 30;
            Assert.AreEqual(0.3f, g.Effects, 1e-4f);
            // HlGame.EffectsVolume reads Instance, set in Awake: checked in PlayMode (MenuInputPlayTests)
        }

        [Test]
        public void TheSliderArrows_StepFivePercent()
        {
            var s = SettingsScreen.Create(g); s.Open(false);
            var ink = (InkSlider)s.Master;
            Assert.AreEqual(5f, ink.Step);
            ink.value = 50;
            ink.OnMove(new UnityEngine.EventSystems.AxisEventData(null) { moveDir = UnityEngine.EventSystems.MoveDirection.Right });
            Assert.AreEqual(55f, ink.value);
            ink.OnMove(new UnityEngine.EventSystems.AxisEventData(null) { moveDir = UnityEngine.EventSystems.MoveDirection.Left });
            ink.OnMove(new UnityEngine.EventSystems.AxisEventData(null) { moveDir = UnityEngine.EventSystems.MoveDirection.Left });
            Assert.AreEqual(45f, ink.value);
        }

        [Test]
        public void Closing_SavesAndHidesTheScreen()
        {
            var s = SettingsScreen.Create(g); s.Open(false);
            g.Volume = 0.25f;                     // set without a row: only the close writes it
            PlayerPrefs.DeleteKey(HlGame.VolumeKey);
            bool closed = false; s.Closed = () => closed = true;
            s.Close();
            Assert.IsFalse(s.IsOpen); Assert.IsTrue(closed);
            Assert.AreEqual(0.25f, PlayerPrefs.GetFloat(HlGame.VolumeKey, -1f), 1e-4f);
        }

        [Test]
        public void SettingsLabels_ArePercentsOrWords_NeverDecimals()
        {
            g.Volume = 0.8f; g.Music = 0f; g.Effects = 1f; g.MouseSensitivity = 0.11f;
            var s = SettingsScreen.Create(g); s.Open(false);
            foreach (var l in s.Labels()) StringAssert.DoesNotMatch(@"\d\.\d", l, l);   // no 0.110 (the DISPLAY page's sentences end in a full stop)
            Assert.AreEqual("80%", SettingsScreen.Percent(SettingsScreen.ToPercent(0.8f)));
            Assert.AreEqual("OFF", SettingsScreen.MusicWord(0));
            Assert.AreEqual(100, SettingsScreen.MousePercent(HlGame.MouseDefault));
        }

        // Merge of main (f1035ff5, Mac performance plan): the IMGUI Display and Diagnostics rows live on the ink screen's DISPLAY page.
        [Test]
        public void TheDisplayTab_ShowsTheDisplayPage_AndGameBringsThePlayRowsBack()
        {
            var s = SettingsScreen.Create(g); s.Open(false);
            Assert.AreEqual(SettingsScreen.Page.Game, s.Shown, "Settings opens on the play rows");
            Assert.IsTrue(s.DisplayTab.gameObject.activeInHierarchy); Assert.IsFalse(s.VSync.gameObject.activeInHierarchy);
            s.DisplayTab.onClick.Invoke();
            Assert.AreEqual(SettingsScreen.Page.Display, s.Shown);
            foreach (var b in new[] { s.VSync, s.FpsMonitor, s.PerfLog, s.ReportBug, s.OpenLogs, s.Back }) Assert.IsTrue(b.gameObject.activeInHierarchy, b.name);
            Assert.IsFalse(s.Master.gameObject.activeInHierarchy, "the play rows are hidden");
            s.GameTab.onClick.Invoke();
            Assert.AreEqual(SettingsScreen.Page.Game, s.Shown); Assert.IsTrue(s.Master.gameObject.activeInHierarchy);
        }

        [Test]
        public void TheDiagnosticsRows_WriteMainsKeys_AndShowOnOff()
        {
            bool overlay = Hardlight.Runtime.Diag.DiagSettings.Overlay, log = Hardlight.Runtime.Diag.DiagSettings.Log;
            try
            {
                var s = SettingsScreen.Create(g); s.Open(false); s.ShowPage(SettingsScreen.Page.Display);
                s.SetOverlay(true); Assert.AreEqual(1, PlayerPrefs.GetInt(Hardlight.Runtime.Diag.DiagSettings.OverlayKey, -1)); Assert.AreEqual("ON", s.FpsMonitor.GetComponentInChildren<Text>().text);
                s.SetOverlay(false); Assert.AreEqual(0, PlayerPrefs.GetInt(Hardlight.Runtime.Diag.DiagSettings.OverlayKey, -1)); Assert.AreEqual("OFF", s.FpsMonitor.GetComponentInChildren<Text>().text);
                s.SetLog(true); Assert.AreEqual(1, PlayerPrefs.GetInt(Hardlight.Runtime.Diag.DiagSettings.LogKey, -1)); Assert.AreEqual("ON", s.PerfLog.GetComponentInChildren<Text>().text);
                CollectionAssert.Contains(s.Labels(), Hardlight.Runtime.Diag.DiagSettings.LogConsent, "the consent line sits under the log row");
            }
            finally { Hardlight.Runtime.Diag.DiagSettings.Overlay = overlay; Hardlight.Runtime.Diag.DiagSettings.Log = log; }
        }

        // kr0 2026-12-06: a Shader dropdown on the DISPLAY page with every look (the Flat Kit look once per style); FLAT stays the default.
        [Test]
        public void TheShaderDropdown_DefaultsToFlat_ListsEveryLook_AndSavesThePick()
        {
            var L = Hardlight.Runtime.Dressing.LookProfile.ShaderKey; var was = Hardlight.Runtime.Dressing.LookProfile.Shader;
            var K = Hardlight.Runtime.Dressing.LookProfile.StyleKey; var style = Hardlight.Runtime.Dressing.LookProfile.Style;
            bool had = PlayerPrefs.HasKey(L); int old = PlayerPrefs.GetInt(L, -1); bool hadK = PlayerPrefs.HasKey(K); int oldK = PlayerPrefs.GetInt(K, -1);
            try
            {
                PlayerPrefs.DeleteKey(L); PlayerPrefs.DeleteKey(K);
                var s = SettingsScreen.Create(g); s.Open(false); s.ShowPage(SettingsScreen.Page.Display);
                Hardlight.Runtime.Dressing.LookProfile.LoadShader((int)Hardlight.Runtime.Dressing.LookProfile.Saved); Hardlight.Runtime.Dressing.LookProfile.LoadStyle((int)Hardlight.Runtime.Dressing.LookProfile.SavedStyle); s.Refresh();
                Assert.AreEqual(10, s.Shaders.Length, "every look, Flat Kit once per style");
                Assert.AreEqual(Hardlight.Runtime.Dressing.LookProfile.ProfileCount, s.Profiles.Length, "kr0 2026-12-07: the look profiles, built-ins then slots");
                Assert.IsFalse(s.ShaderList.activeSelf, "the dropdown starts shut");
                Assert.AreEqual("FLAT KIT: BOLD", s.ShaderPick.GetComponentInChildren<Text>().text.ToUpperInvariant(), "the button names Flat Kit: Bold, the default (GDD-D276)");
                s.ShaderPick.onClick.Invoke(); Assert.IsTrue(s.ShaderList.activeSelf && s.Shaders[0].gameObject.activeInHierarchy, "the button opens the list");
                Assert.AreEqual(Hardlight.InkKit.Ink.Pink, s.Shaders[2].GetComponent<Image>().color, "Flat Kit: Bold is lit");
                s.Shaders[0].onClick.Invoke();   // Flat
                Assert.IsFalse(s.ShaderList.activeSelf, "a pick shuts the list");
                Assert.AreEqual((int)Hardlight.Runtime.Dressing.ShaderLook.Flat, PlayerPrefs.GetInt(L, -1));
                Assert.AreEqual(Hardlight.Runtime.Dressing.ShaderLook.Flat, Hardlight.Runtime.Dressing.LookProfile.Shader, "applies at once");
                Assert.AreEqual(0, Hardlight.Runtime.Dressing.LookProfile.MenuIndex);
                Assert.AreEqual(Hardlight.InkKit.Ink.Pink, s.Shaders[0].GetComponent<Image>().color);
                s.SetShader(4); Assert.AreEqual(Hardlight.Runtime.Dressing.FlatKitStyle.Comic, Hardlight.Runtime.Dressing.LookProfile.Style);
                s.SetShader(6); Assert.AreEqual(Hardlight.Runtime.Dressing.ShaderLook.Ink, Hardlight.Runtime.Dressing.LookProfile.Shader);
                s.SetShader(2); Assert.AreEqual(Hardlight.Runtime.Dressing.ShaderLook.FlatKit, Hardlight.Runtime.Dressing.LookProfile.Shader); Assert.AreEqual(Hardlight.Runtime.Dressing.FlatKitStyle.Bold, Hardlight.Runtime.Dressing.LookProfile.Style);
            }
            finally { if (had) PlayerPrefs.SetInt(L, old); else PlayerPrefs.DeleteKey(L); if (hadK) PlayerPrefs.SetInt(K, oldK); else PlayerPrefs.DeleteKey(K); Hardlight.Runtime.Dressing.LookProfile.LoadShader((int)was); Hardlight.Runtime.Dressing.LookProfile.LoadStyle((int)style); }
        }

        [Test]
        public void TheRenderScaleChips_LightTheCurrentScale()
        {
            var s = SettingsScreen.Create(g); s.Open(false);
            Assert.AreEqual(Hardlight.Runtime.Diag.DisplaySettings.Scales.Length, s.Scales.Length);
            int cur = Hardlight.Runtime.Diag.DisplaySettings.ScaleIndex(Hardlight.Runtime.Diag.DisplaySettings.RenderScale);
            for (int i = 0; i < s.Scales.Length; i++)
            {
                Assert.AreEqual(Hardlight.Runtime.Diag.DisplaySettings.ScaleNames[i], s.Scales[i].GetComponentInChildren<Text>().text);
                Assert.AreEqual(i == cur ? Hardlight.InkKit.Ink.Pink : HlUi.Dark, s.Scales[i].GetComponent<Image>().color, "chip " + i);
            }
        }

        [Test]
        public void TheReducedEffectsRow_FollowsF8()
        {
            var s = SettingsScreen.Create(g); s.Open(false);
            FeelSettings.Reduced = true; s.Refresh();
            Assert.AreEqual("ON", s.Reduced.GetComponentInChildren<Text>().text);
            FeelSettings.Reduced = false; s.Refresh();
            Assert.AreEqual("OFF", s.Reduced.GetComponentInChildren<Text>().text);
        }

        // ---- pause

        [Test]
        public void ThePause_HasOneSaveCodeButton_ThatCopiesTheCode()
        {
            WithCampaign();
            var p = PauseScreen.Create(g); p.Show(true); p.Fill(MakeRaid(), 0);
            Assert.AreEqual(1, p.GetComponentsInChildren<Button>(true).Count(b => b.GetComponentInChildren<Text>() != null && b.GetComponentInChildren<Text>().text.Contains("CODE")));
            Assert.IsFalse(Texts(p).Any(t => t.text.StartsWith("HL1-")), "the code is hidden until asked");
            HlGame.LastCopied = null;
            p.SaveCode.onClick.Invoke();
            Assert.IsNotNull(g.ResumeCode()); Assert.AreEqual(g.ResumeCode(), HlGame.LastCopied);
        }

        [Test]
        public void ThePauseKeys_FollowTheOpenCastSlots()
        {
            var two = PauseScreen.ControlRows(Loadout.Starter(), 2).SelectMany(r => r).Select(x => x.key).ToList();
            var three = PauseScreen.ControlRows(Loadout.Starter(), 3).SelectMany(r => r).Select(x => x.key).ToList();
            CollectionAssert.Contains(two, "1-2"); CollectionAssert.DoesNotContain(two, "1-3");
            CollectionAssert.Contains(three, "1-3");
            var treads = Loadout.Starter(); treads.Fitted[(int)Slot.Legs] = "treads";
            CollectionAssert.DoesNotContain(PauseScreen.ControlRows(treads, 2).SelectMany(r => r).Select(x => x.key).ToList(), "SHIFT");
        }

        // ---- report

        [Test]
        public void TheReport_HasNoWaveTableNoOtAndOneCodeButton_ThatCopiesTheCode()
        {
            WithCampaign();
            var r = MakeRaid(); g.LastPlan = r.Plan;
            var rep = ReportScreen.Create(g); rep.Show(true); rep.Open(r);
            foreach (var t in Texts(rep)) { Assert.AreNotEqual("OT", t.text.Trim()); StringAssert.DoesNotContain("<b>WAVE</b>", t.text); StringAssert.DoesNotContain("REPLAY", t.text); }
            var codeButtons = rep.GetComponentsInChildren<Button>(true).Where(b => b.GetComponentInChildren<Text>() != null && b.GetComponentInChildren<Text>().text.Contains("CODE")).ToList();
            Assert.AreEqual(1, codeButtons.Count);
            HlGame.LastCopied = null;
            rep.SaveCode.onClick.Invoke();
            Assert.IsNotNull(g.ResumeCode()); Assert.AreEqual(g.ResumeCode(), HlGame.LastCopied);
        }

        [Test]
        public void TheReportStamp_ReadsTheEndSnapshot_NotTheLiveRaid()
        {
            WithCampaign();
            var r = MakeRaid(); g.LastPlan = r.Plan; r.Stats.At(0, 1).ScrapKills = 9;
            var snap = ReportScreen.Snapshot(r, 0);
            r.Stats.At(0, 1).ScrapKills = 0;          // a teardown after the end
            Assert.AreEqual(9, snap.Total.ScrapKills);
            var rep = ReportScreen.Create(g); rep.Show(true);
            typeof(HlGame).GetProperty("LastReport").SetValue(g, snap);
            rep.Open(r);
            Assert.IsTrue(rep.Shown.Any(l => l.value == "+9"), "the receipt's kills line, from the snapshot (UI S4; signed since QA U7)");
        }

        [Test]
        public void TheReportSkipArea_IsNeverAFocusTarget()
        {
            WithCampaign();
            var r = MakeRaid(); g.LastPlan = r.Plan;
            var rep = ReportScreen.Create(g); rep.Show(true); rep.Open(r);
            var page = rep.GetComponentsInChildren<Button>(true).First(b => b.name == "Page");
            Assert.AreEqual(Navigation.Mode.None, page.navigation.mode);
        }

        // kr0 28f59145 (2026-12-02): "this poster image is empty... i should be able to click these and see a detailed view"
        [Test]
        public void ANewPosterTile_IsClickable_AndOpensTheLargeView()
        {
            WithCampaign();
            var r = MakeRaid(); g.LastPlan = r.Plan; g.PostersBefore = 0; g.Campaign.Save.Records.Posters = 1;
            var rep = ReportScreen.Create(g); rep.Show(true); rep.Open(r);
            Assert.AreEqual(1, rep.StripShown);
            var tile = rep.GetComponentsInChildren<Button>(true).First(b => b.name == "New poster 0");
            Assert.IsTrue(tile.GetComponent<Graphic>().raycastTarget, "HlUi.Img draws with raycastTarget off: the tile must turn it on or no click lands");
            tile.onClick.Invoke();
            Assert.IsTrue(rep.NewDetailOpen); Assert.IsTrue(rep.CloseDetail()); Assert.IsFalse(rep.NewDetailOpen);
        }

        [Test]
        public void ANewPosterTile_NeverShowsBlank_WithoutAPictureItShowsItsNumber()
        {
            WithCampaign();
            Assert.IsFalse(ReportScreen.PictureDrawable(null, 0), "no refs, no picture");
            Assert.AreEqual("No. 1", ReportScreen.PosterNo(0)); Assert.AreEqual("No. 1", ReportScreen.PosterNo(Collection.StateCuts), "numbered within its section, as the collection numbers it");
            var r = MakeRaid(); g.LastPlan = r.Plan; g.PostersBefore = 0; g.Campaign.Save.Records.Posters = 1;
            var rep = ReportScreen.Create(g); rep.Show(true); rep.Open(r);
            bool pic = ReportScreen.PictureDrawable(Resources.Load<Hardlight.Runtime.Dressing.BoardRefs>("HlBoardRefs"), 0);
            Assert.AreEqual(pic, rep.StripHasPicture(0), "a tile draws its picture exactly when there is one");
            if (!pic) Assert.AreEqual("No. 1", rep.StripNumber(0), "else the title card with its number");
            else Assert.IsNull(rep.StripNumber(0));
        }

        [Test]
        public void EveryPosterCut_HasAPictureForTheNewStrip()   // kr0 report 08484338: No. 6 NEW drew its title card on the Extracted report
        {
            var refs = Hardlight.Runtime.Dressing.BoardRefs.Load();
            Assert.IsNotNull(refs, "the HlBoardRefs asset loads");
            for (int i = 0; i < Collection.PosterCuts; i++) Assert.IsTrue(ReportScreen.PictureDrawable(refs, i), Collection.PosterIds[i] + " draws a picture");
        }

        [Test]
        public void TheCoopSnapshot_UsesTheGuestSlot_AndShowsThePartnerLine()
        {
            var r = MakeRaid(2);
            r.Stats.At(1, 1).KillsWalker = 5; r.Mechs[0].Dead = true; r.Mechs[0].Scrap = 40;
            var snap = ReportScreen.Snapshot(r, 1);
            Assert.AreEqual(1, snap.Slot); Assert.AreEqual(5, snap.Total.Kills);
            Assert.AreEqual(1, snap.Partners.Count); Assert.AreEqual(0, snap.Partners[0].Slot); Assert.IsTrue(snap.Partners[0].Down); Assert.AreEqual(40, snap.Partners[0].Scrap);
            var line = ReportScreen.PartnerLine(snap.Partners[0], "Dz33");
            StringAssert.Contains("Dz33", line); StringAssert.Contains("went down", line); StringAssert.Contains("40 scrap", line);
            StringAssert.Contains(ColorUtility.ToHtmlStringRGB(PartnerCard.SlotColour(0)), line, "in the partner's colour");
            Assert.AreEqual(0, ReportScreen.Snapshot(MakeRaid(1), 0).Partners.Count, "solo: no partner line");
            // the partner standing: made it out when the team extracted, still in the raid when I left (an abandon)
            r.Mechs[0].Dead = false;
            Assert.IsFalse(ReportScreen.Snapshot(r, 1).Partners[0].Extracted);
            StringAssert.Contains("still in the mission", ReportScreen.PartnerLine(ReportScreen.Snapshot(r, 1).Partners[0], "Dz33"));
            r.State = RaidState.Extracted;
            StringAssert.Contains("made it out", ReportScreen.PartnerLine(ReportScreen.Snapshot(r, 1).Partners[0], "Dz33"));
        }

        // ==== UI build S3: garage tidy, Netsight keys, names across screens

        static Loadout Hand(params byte[] h) { var l = Loadout.Starter(); l.Hand = h; return l; }

        GarageScreen Garage(int handOpen = 2, byte third = 0)
        {
            var c = WithCampaign(); c.Save.HandOpen = handOpen;
            if (third != 0) { c.Save.NetUnlocked[third] = true; c.Save.Hand[2] = third; }
            var s = GarageScreen.Create(g); s.Show(true); s.Refresh(); s.RefreshHand();
            return s;
        }

        [Test]
        public void CastKeys_SayOneAndTwo_ForTwoOpenSlots_AndOneToThree_ForThree()
        {
            Assert.AreEqual("1 and 2", PlayerWords.CastKeys(2)); Assert.AreEqual("1 to 3", PlayerWords.CastKeys(3));
            Assert.AreEqual("1 2", PlayerWords.CastKeyRow(2)); Assert.AreEqual("1 2 3", PlayerWords.CastKeyRow(3));
            Assert.AreEqual("1-2", PlayerWords.CastCap(2)); Assert.AreEqual("1-3", PlayerWords.CastCap(3));
        }

        [Test]
        public void CastSlots_ComeFromTheSave_OrFromTheLoadoutsThirdSlot()
        {
            var s = CampaignSave.NewCampaign(7);
            Assert.AreEqual(2, PlayerWords.CastSlots(s)); s.HandOpen = 3; Assert.AreEqual(2, PlayerWords.CastSlots(s), "open but empty: nothing to cast on 3");
            s.Hand[2] = 5; Assert.AreEqual(3, PlayerWords.CastSlots(s));
            Assert.AreEqual(2, PlayerWords.CastSlots((CampaignSave)null));
            Assert.AreEqual(2, PlayerWords.CastSlots(Hand(1, 4, 0))); Assert.AreEqual(3, PlayerWords.CastSlots(Hand(1, 4, 5)));
            Assert.AreEqual("1 to 3", PlayerWords.CastKeys(Hand(1, 4, 5)));
        }

        [Test]
        public void TheCastNudge_AndThePauseLine_UseTheOpenSlotsKeys()
        {
            StringAssert.StartsWith("1 and 2", new TipNudges(Hand(1, 4, 0)).TextOf(TipId.NetsightCast));
            StringAssert.StartsWith("1 to 3", new TipNudges(Hand(1, 4, 5)).TextOf(TipId.NetsightCast));
            StringAssert.Contains("<b>1 2</b> cast", PauseScreen.ControlsLine(Hand(1, 4, 0)));
            StringAssert.Contains("<b>1 2 3</b> cast", PauseScreen.ControlsLine(Hand(1, 4, 5)));
        }

        [Test]
        public void Netsight_ControlsCardFromSlots()
        {
            Assert.AreEqual("<b>MOUSE</b> aim · <b>WASD</b> move · <b>WHEEL</b> zoom\n<b>[1] [2]</b> cast · <b>R</b> trace · <b>M</b> back", PlayerWords.MapControls(2));
            StringAssert.Contains("<b>[1] [2] [3]</b> cast", PlayerWords.MapControls(3));
            var map = NetsightScreen.Create(g.transform, HlUi.Letter, HlUi.Shout);
            Assert.AreEqual(PlayerWords.MapControls(2), map.ControlsText);
            map.SetCastSlots(3); Assert.AreEqual(PlayerWords.MapControls(3), map.ControlsText);
        }

        [Test]
        public void Netsight_BandwidthBar_IsEmptyAtZero_AndFullAtMax()
        {
            var map = NetsightScreen.Create(g.transform, HlUi.Letter, HlUi.Shout);
            Assert.IsNotNull(map.BandwidthFill.sprite, "a Filled image with no sprite ignores fillAmount (run 2: full at 0)");
            var cam = new GameObject("cam").AddComponent<Camera>(); cam.transform.SetParent(g.transform, false); map.Begin(cam, "NETSIGHT");
            var r = PlainRaid(); var m = r.Mechs[0]; var hand = new Power[Loadout.HandSize]; var inside = new int[Loadout.HandSize];
            m.Bw.Value = 0f; map.DrawCursor(Vector3.zero, false, hand, inside, m);
            Assert.AreEqual(0f, map.BandwidthFill.fillAmount, 1e-4f);
            m.Bw.Value = HlTune.BandwidthMax; map.DrawCursor(Vector3.zero, false, hand, inside, m);
            Assert.AreEqual(1f, map.BandwidthFill.fillAmount, 1e-4f);
        }

        // ---- garage

        [Test]
        public void EveryGarageText_IsAtLeast22px_WithBothFoldsBuilt()
        {
            var s = Garage();
            foreach (var t in Texts(s)) Assert.GreaterOrEqual(t.fontSize, GarageScreen.MinText, $"{t.transform.parent.name}/{t.name} '{t.text}'");
            Assert.AreEqual(22, GarageScreen.MinText);
        }

        [Test]
        public void AnOpenButEmptyThirdSlot_SaysOneAndTwo_OnGaragePauseNudgeAndMap()
        {
            Garage(3);   // HandOpen 3, Hand {1, 4, 0}: reachable (the crate gives slot 3 before Supply), S3 review M2
            var save = g.Campaign.Save; var l = g.Campaign.ToLoadout();
            Assert.AreEqual(3, save.HandOpen); Assert.AreEqual(0, save.Hand[2]);
            CollectionAssert.Contains(PauseScreen.ControlRows(l, PlayerWords.CastSlots(save)).SelectMany(r => r).Select(x => x.key).ToList(), "1-2", "pause");
            StringAssert.StartsWith("1 and 2", new TipNudges(l).TextOf(TipId.NetsightCast), "nudge");
            Assert.AreEqual(PlayerWords.MapHint(2), PlayerWords.MapHint(PlayerWords.CastSlots(l)), "map");
        }

        [Test]
        public void TheScrapChip_SaysNSCRAP()
        {
            var s = Garage(); g.Campaign.Save.Bank = 140; s.Refresh();
            Assert.AreEqual("140 SCRAP", s.Scrap.text, "canon garage-shelf-v1");
        }

        [Test]
        public void SaveCode_CopiesTheResumeCode_InOneClick()
        {
            var s = Garage();
            Assert.AreEqual("SAVE CODE", s.SaveCodeButton.GetComponentInChildren<Text>().text);
            HlGame.LastCopied = null;
            s.SaveCodeButton.onClick.Invoke();
            Assert.IsNotNull(g.ResumeCode()); Assert.AreEqual(g.ResumeCode(), HlGame.LastCopied);
            Assert.AreEqual("COPIED", s.SaveCodeButton.GetComponentInChildren<Text>().text);
        }

        [Test]
        public void SaveCode_SaysSaveCodeAgain_WhenTheCodeChanges()
        {
            var s = Garage();
            s.SaveCodeButton.onClick.Invoke();
            LogAssert.ignoreFailingMessages = true;   // Refresh rebuilds the rows with Destroy, which edit mode logs
            try
            {
                s.Refresh();
                Assert.AreEqual("COPIED", s.SaveCodeButton.GetComponentInChildren<Text>().text, "the same code: still copied");
                g.Campaign.Save.Bank += 50; s.Refresh();   // a buy, fit or upgrade changes the code the same way
                Assert.AreNotEqual(HlGame.LastCopied, g.ResumeCode());
                Assert.AreEqual("SAVE CODE", s.SaveCodeButton.GetComponentInChildren<Text>().text, "copy it again");
            }
            finally { LogAssert.ignoreFailingMessages = false; }
        }

        // Separating axes for two convex quads (world corners): true when they overlap.
        static bool Overlap(Vector3[] a, Vector3[] b)
        {
            foreach (var poly in new[] { a, b })
                for (int i = 0; i < 4; i++)
                {
                    var e = poly[(i + 1) % 4] - poly[i]; var n = new Vector2(-e.y, e.x);
                    float aMin = float.MaxValue, aMax = float.MinValue, bMin = float.MaxValue, bMax = float.MinValue;
                    foreach (var p in a) { float d = Vector2.Dot(n, p); aMin = Mathf.Min(aMin, d); aMax = Mathf.Max(aMax, d); }
                    foreach (var p in b) { float d = Vector2.Dot(n, p); bMin = Mathf.Min(bMin, d); bMax = Mathf.Max(bMax, d); }
                    if (aMax <= bMin || bMax <= aMin) return false;
                }
            return true;
        }

        static Vector3[] Corners(RectTransform r) { var c = new Vector3[4]; r.GetWorldCorners(c); return c; }

        [Test]
        public void TheGarage_HasNoSeedField_AndOneCodeButton()
        {
            var s = Garage();
            Assert.IsNull(s.GetComponentInChildren<InputField>(true), "kr0 2026-11-21: no Replay a seed field in the garage");
            Assert.IsFalse(s.GetComponentsInChildren<RectTransform>(true).Any(r => r.name == "Twist"), "GDD-D185: the modifiers left the garage");
            Assert.AreEqual(1, s.GetComponentsInChildren<Button>(true).Count(b => b.GetComponentInChildren<Text>() != null && b.GetComponentInChildren<Text>().text.Contains("CODE")));
        }

        [Test]
        public void TheGarage_HasABackKeyCapTopRight()
        {
            var s = Garage();
            Assert.AreEqual("BACK", s.BackButton.GetComponentInChildren<Text>().text);
            var p = ((RectTransform)s.BackButton.transform).anchoredPosition;
            Assert.Greater(p.x, 800); Assert.Less(p.y, -440, "ASSET-082 r2 P2: the small keys sit bottom right, under DROP IN");
        }

        // ---- the map

        static Raid PlainRaid() { var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1); r.Enemies.Clear(); r.Pods.Clear(); r.Decoys.Clear(); r.Blackouts.Clear(); return r; }

        [Test]
        public void TheLegend_ListsOnlyWhatIsOnTheMap()
        {
            var r = PlainRaid();
            Assert.AreEqual(NetsightScreen.LegendRow.Crew, NetsightScreen.LegendFor(r, 0));
            r.Enemies.Add(new Enemy { Id = 1, Kind = EnemyKind.Drone });
            Assert.AreEqual(NetsightScreen.LegendRow.Crew | NetsightScreen.LegendRow.Drone, NetsightScreen.LegendFor(r, 0));
            r.Enemies.Add(new Enemy { Id = 2, Kind = EnemyKind.Boss, Elite = true, Ping = 3f });
            var l = NetsightScreen.LegendFor(r, 1);
            Assert.IsTrue(l.HasFlag(NetsightScreen.LegendRow.Walker) && l.HasFlag(NetsightScreen.LegendRow.Elite) && l.HasFlag(NetsightScreen.LegendRow.Ping) && l.HasFlag(NetsightScreen.LegendRow.Dashes));
            Assert.IsFalse(l.HasFlag(NetsightScreen.LegendRow.Pod) || l.HasFlag(NetsightScreen.LegendRow.Decoy));
            r.Enemies[1].Alive = false; r.Enemies[1].Ping = 0;
            r.Decoys.Add(new Decoy { T = 5 });
            Assert.AreEqual(NetsightScreen.LegendRow.Crew | NetsightScreen.LegendRow.Drone | NetsightScreen.LegendRow.Decoy | NetsightScreen.LegendRow.Dashes, NetsightScreen.LegendFor(r, 0));
        }

        [Test]
        public void TheLegendCard_ShowsOnlyItsRows_AndHidesWhenEmpty()
        {
            var map = NetsightScreen.Create(g.transform, HlUi.Letter, HlUi.Shout);
            map.ToggleLegend();   // UI S4: the legend shows after L
            Assert.IsNull(map.LegendText(NetsightScreen.LegendRow.Crew), "nothing on the map, no card");
            map.ShowLegend(NetsightScreen.LegendRow.Crew | NetsightScreen.LegendRow.Pod);
            Assert.AreEqual("TEAM", map.LegendText(NetsightScreen.LegendRow.Crew));
            StringAssert.StartsWith("POD", map.LegendText(NetsightScreen.LegendRow.Pod));
            Assert.IsNull(map.LegendText(NetsightScreen.LegendRow.Drone));
            Assert.IsNull(map.LegendText(NetsightScreen.LegendRow.Ping));
            map.ShowLegend(NetsightScreen.LegendRow.Ping);
            Assert.AreEqual(PlayerWords.Ping, map.LegendText(NetsightScreen.LegendRow.Ping), "one phrasing for the crew Ping");
        }

        [Test]
        public void ThePauseControls_TeachTheCrewPing()
        {
            var words = PauseScreen.ControlRows(Loadout.Starter(), 2).SelectMany(r => r).Select(x => x.word).ToList();
            CollectionAssert.Contains(words, PlayerWords.Ping);
            Assert.LessOrEqual(PauseScreen.ControlRows(Loadout.Starter(), 2).Count, 8, "still fits the CONTROLS panel");
        }

        [Test]
        public void TheMapTitle_CarriesTheHudsStripLine_AndNeverSaysOutOfFive()
        {
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1);
            r.Wave = 3; r.Phase = ExtractPhase.Waves;
            // the HUD hides its line while the map is open (S3 review M1); since S4 (GDD-D211, review M1) that line is the objective strip's
            Assert.AreEqual("NETSIGHT  ·  " + ExtractHud.Printable(ObjectiveStrip.Line(r)), NetsightView.Title(r));
            StringAssert.DoesNotContain("LEFT", NetsightView.Title(r));
            r.Wave = 5; r.Phase = ExtractPhase.Approach; Assert.AreEqual("NETSIGHT  ·  " + ExtractHud.Printable(ObjectiveStrip.Line(r)), NetsightView.Title(r), "the approach: the strip's line (relays or the hack)");
            for (int w = 0; w <= 5; w++) { r.Wave = w; foreach (ExtractPhase ph in System.Enum.GetValues(typeof(ExtractPhase))) { r.Phase = ph; StringAssert.DoesNotContain("/5", NetsightView.Title(r)); } }
        }

        // ==== UI S4 (BOARD plan 2026-11-16, kr0's 11-16 canon): garage tabs, shelf and holo; title loop; Netsight r2-a; the L key

        static string Words(Button b) => b.GetComponentInChildren<Text>().text;

        [Test]
        public void Garage_TabsCrewNames_OneOpen()
        {
            var s = Garage();
            var feed = s.TabButton(GarageScreen.Tab.Parts).GetComponentsInChildren<Text>(true).Select(x => x.text).ToList();   // garage rework: a webcam feed, the tab's word under it and the crew name on it
            Assert.IsTrue(feed.Any(x => x.StartsWith("PARTS · ") && x.Contains("SPOOKY J")), "the caption names the tab and the crew member"); CollectionAssert.Contains(feed, "REC");
            Assert.AreEqual("PARTS · SPOOKY J", PlayerWords.TabParts); Assert.AreEqual("POWERS · DZ33", PlayerWords.TabPowers);
            Assert.AreEqual(2, Enum.GetValues(typeof(GarageScreen.Tab)).Length, "GDD-D222 (2): Dao's tab is gone");
            Assert.AreEqual(GarageScreen.Tab.Parts, s.Current, "PARTS by default");
            foreach (GarageScreen.Tab t in Enum.GetValues(typeof(GarageScreen.Tab)))
            {
                s.TabButton(t).onClick.Invoke();
                Assert.AreEqual(t, s.Current, "one click opens " + t);
                int pink = 0; foreach (GarageScreen.Tab u in Enum.GetValues(typeof(GarageScreen.Tab))) if (s.TabButton(u).transform.Find("Frame/Rim").GetComponent<Image>().color == Hardlight.InkKit.Ink.Pink) pink++;
                Assert.AreEqual(1, pink, "only the open feed has a pink rim (garage r3, P2)");
                Assert.AreEqual(t == GarageScreen.Tab.Parts, s.Panel.gameObject.activeSelf, "the shelf");
                Assert.AreEqual(t == GarageScreen.Tab.Powers, s.PowersHolo.gameObject.activeSelf, "the holo");
            }
            Assert.IsTrue(s.CloseFolds(), "Esc takes an open tab back to PARTS first ...");
            Assert.AreEqual(GarageScreen.Tab.Parts, s.Current);
            Assert.IsFalse(s.CloseFolds(), "... and leaves only from PARTS");
            foreach (var t in Texts(s)) Assert.IsFalse(Regex.IsMatch(t.text, @"(?i)netsight\s+hand|resume\s+code|chop\s*shop"), t.text);
        }

        [Test]
        public void Garage_ShelfCards_ArtOrHatch_PriceOrFitted()
        {
            var s = Garage(); var c = g.Campaign;
            c.Save.Owned.Add(new OwnedPart { Id = "shotgun" }); s.Refresh();
            Assert.AreEqual(GarageScreen.ListParts(c, Slot.ArmR).Count, s.Rows.Count);
            foreach (var row in s.Rows)
            {
                var imgs = row.GetComponentsInChildren<Image>(true);
                bool art = imgs.Any(i => i.name == "Art" && i.sprite != null && i.sprite != HlUi.Hatch), hatch = imgs.Any(i => i.name == "Hatch" && i.sprite == HlUi.Hatch);
                Assert.IsTrue(art ^ hatch, row.name + ": card art or the hatched card");
                string id = row.name.Substring(4); var p = Parts.Get(id);
                string state = row.GetComponentsInChildren<Text>(true).First(t => t.name == "State").text;
                if (c.FittedIn(Slot.ArmR) == id) Assert.AreEqual(PlayerWords.Fitted, state, row.name);
                else if (c.Owns(id)) StringAssert.Contains(PlayerWords.Owned, state, row.name);
                else StringAssert.Contains(Parts.Price(p, c.Rules).ToString(), state, row.name + ": GDD-D222 (4): a part for sale shows its price");
            }
            Assert.IsTrue(s.Rows.Any(r => r.GetComponentsInChildren<Image>(true).Any(i => i.name == "Art" && i.sprite != HlUi.Hatch)) || GarageScreen.CardArt("minigun") == null, "some arm-R part has art");
        }

        [Test]
        public void Garage_PartsButton_FitsOrBuys()
        {
            var c = WithCampaign(); c.Save.Bank = 999;
            Assert.AreEqual(PlayerWords.BuyFor(Parts.Price(Parts.Get("shotgun"), c.Rules)), GarageScreen.ActionLabel(c, Slot.ArmR, "shotgun"), "GDD-D222 (4): Spooky J sells");
            Assert.AreEqual(PlayerWords.Fitted, GarageScreen.ActionLabel(c, Slot.ArmR, c.FittedIn(Slot.ArmR)), "FIT, UPGRADE and REPAIR keep their words");
        }

        [Test]
        public void Garage_PowersHolo_CostsFromBandwidth()
        {
            var s = Garage(); var c = g.Campaign; s.OpenTab(GarageScreen.Tab.Powers);
            foreach (int id in new[] { NetsightRules.Blackout, NetsightRules.Decoy })
                Assert.AreEqual($"Mk {PlayerWords.Roman(c.NetMkOf(id))} · {Mathf.RoundToInt(Bandwidth.Cost((Power)id, c.NetMkOf(id), false))}", s.PowerSub(id), "canon \"Mk II · 34\"");
            c.Save.NetMk[NetsightRules.Blackout] = 2; s.RefreshHand();
            Assert.AreEqual($"Mk II · {Mathf.RoundToInt(Bandwidth.Cost(Power.Blackout, 2, false))}", s.PowerSub(NetsightRules.Blackout), "the Mk moves the cost");
            Assert.AreEqual("1", s.PowerKey(NetsightRules.Blackout)); Assert.AreEqual("2", s.PowerKey(NetsightRules.Decoy), "the key of the slot it sits in");
        }

        [Test]
        public void Garage_SupplyLocked_CrateUnlocks()
        {
            var s = Garage(); s.OpenTab(GarageScreen.Tab.Powers);
            Assert.IsFalse(g.Campaign.NetUnlocked(NetsightRules.Supply));
            Assert.AreEqual("FROM A SALVAGE CRATE", s.PowerSub(NetsightRules.Supply), "NC-7");
            Assert.AreEqual("", s.PowerKey(NetsightRules.Supply), "no key: not in a slot");
            g.Campaign.Save.NetUnlocked[NetsightRules.Supply] = true; s.RefreshHand();
            StringAssert.StartsWith("Mk I · ", s.PowerSub(NetsightRules.Supply));
        }

        [Test]
        public void Garage_TraceAlwaysOnR()
        {
            var s = Garage(); s.OpenTab(GarageScreen.Tab.Powers);
            Assert.AreEqual("R", s.PowerKey(NetsightRules.Ping));
            Assert.AreEqual($"ALWAYS ON · {Mathf.RoundToInt(Bandwidth.Cost(Power.Trace, 1, false))}", s.PowerSub(NetsightRules.Ping));
            var before = (byte[])g.Campaign.Save.Hand.Clone();
            Assert.IsNull(s.PowerCard(NetsightRules.Ping), "Trace is not in the list of choices");
            s.PowerSlotTile(3).onClick.Invoke();
            CollectionAssert.AreEqual(before, g.Campaign.Save.Hand, "Trace never goes in a slot");
        }

        [Test]
        public void Garage_PowersHint_SlotsAndUpgradePrice()
        {
            var s = Garage(); var c = g.Campaign;
            Assert.Greater(c.NetUpgradePrice(NetsightRules.Blackout), 0);
            Assert.AreEqual("Two slots. Pick a slot, then a power to fit it.", s.PowersHint.text, "3fcfcd51: the slots are on the left, so pick a slot first");
            Object.DestroyImmediate(g.gameObject); g = new GameObject("game").AddComponent<HlGame>();
            StringAssert.StartsWith("Three slots.", Garage(3, 5).PowersHint.text, "NC-7: the slot count from the open slots");
        }

        [Test]
        public void Garage_PowerClick_FitsThePickedSlot_AndASlotClickPicksTheSlot()
        {
            var s = Garage(); var c = g.Campaign; c.Save.NetUnlocked[NetsightRules.Supply] = true; s.OpenTab(GarageScreen.Tab.Powers);
            Assert.AreEqual(0, s.PowerSlotSelected, "slot 1 is picked first");
            s.PowerSlotTile(1).onClick.Invoke();                          // slot 2 (holds Decoy)
            Assert.AreEqual(1, s.PowerSlotSelected);
            s.PowerCard(NetsightRules.Supply).onClick.Invoke();           // a power goes into the picked slot
            Assert.AreEqual(NetsightRules.Supply, c.Save.Hand[1]); Assert.AreEqual(NetsightRules.Blackout, c.Save.Hand[0]);
            Assert.AreEqual("2", s.PowerKey(NetsightRules.Supply)); Assert.AreEqual("", s.PowerKey(NetsightRules.Decoy));
            Assert.AreEqual("SUPPLY", s.PowerSlotName(1), "the slot tile shows what it holds");
            s.PowerCard(NetsightRules.Blackout).onClick.Invoke();         // kr0 2026-12-01 (b811d079): a power in another slot is not offered here
            Assert.AreEqual(NetsightRules.Supply, c.Save.Hand[1]); Assert.AreEqual(NetsightRules.Blackout, c.Save.Hand[0]);
            Assert.AreEqual("Already in slot 1", s.PowersMessage.text);
        }

        [Test]
        public void NextEmptySlot_AdvancesToTheNextEmptyOpenSlot_ElseStays()
        {
            Assert.AreEqual(1, GarageScreen.NextEmptySlot(new byte[] { 1, 0, 0 }, 3, 0));
            Assert.AreEqual(2, GarageScreen.NextEmptySlot(new byte[] { 1, 2, 0 }, 3, 0), "skips a filled slot");
            Assert.AreEqual(0, GarageScreen.NextEmptySlot(new byte[] { 0, 2, 3 }, 3, 2), "wraps round");
            Assert.AreEqual(1, GarageScreen.NextEmptySlot(new byte[] { 1, 2, 0 }, 2, 1), "a closed slot is not offered; none empty stays");
        }

        [Test]
        public void Garage_Powers_TraceIsNotAChoice_AndEquippedIsMarked_AndThePickAdvances()
        {
            var s = Garage(3, 5); var c = g.Campaign; c.Save.Hand = new byte[] { 0, 0, 0 }; c.Save.NetUnlocked[NetsightRules.Supply] = true; s.RefreshHand(); s.OpenTab(GarageScreen.Tab.Powers);
            Assert.IsNull(s.PowerCard(NetsightRules.Ping));
            s.PowerCard(NetsightRules.Blackout).onClick.Invoke();
            Assert.AreEqual(1, s.PowerSlotSelected, "on to the next empty slot");
            Assert.IsTrue(s.PowerEquippedShown(NetsightRules.Blackout)); Assert.IsFalse(s.PowerEquippedShown(NetsightRules.Decoy));
            s.PowerCard(NetsightRules.Decoy).onClick.Invoke(); s.PowerCard(NetsightRules.Supply).onClick.Invoke();
            Assert.AreEqual(2, s.PowerSlotSelected, "no empty slot left: it stays");
            Assert.AreEqual("R", s.PowerKey(NetsightRules.Ping));
        }

        // kr0 2026-11-23 (3fcfcd51): "left panel with all the power slots 1, 2, 3, R. The right panel has the powers you can select. Include
        // description of the powers that's missing right now."
        [Test]
        public void Garage_PowersLeftPanel_HasSlots1_2_3_R_AndRightRowsDescribeEachPower()
        {
            var s = Garage(); var c = g.Campaign; s.OpenTab(GarageScreen.Tab.Powers);
            Assert.IsTrue(s.PowerSlotsPanel.gameObject.activeSelf, "the slots show on POWERS");
            Assert.AreEqual("BLACKOUT", s.PowerSlotName(0)); Assert.AreEqual("DECOY", s.PowerSlotName(1));
            Assert.AreEqual("LOCKED", s.PowerSlotName(2), "the third slot is not open yet"); Assert.AreEqual("TRACE", s.PowerSlotName(3), "R is Trace, always");
            var keys = s.PowerSlotsPanel.GetComponentsInChildren<Text>(true).Where(t => t.transform.parent.name == "Key").Select(t => t.text).ToArray();
            CollectionAssert.AreEqual(new[] { "1", "2", "3", "R" }, keys);
            s.PowerSlotTile(2).onClick.Invoke();
            Assert.AreEqual(0, s.PowerSlotSelected, "a locked slot is not picked ...");
            StringAssert.StartsWith("Locked", s.PowersMessage.text, "... it says where it comes from");
            s.PowerSlotTile(3).onClick.Invoke(); Assert.AreEqual(3, s.PowerSlotSelected, "R is picked: Trace is selected, never fitted");
            c.Save.HandOpen = 3; s.RefreshHand();
            Assert.AreEqual("EMPTY", s.PowerSlotName(2), "an open third slot with no power");
            s.OpenTab(GarageScreen.Tab.Parts); Assert.IsFalse(s.PowerSlotsPanel.gameObject.activeSelf, "POWERS only");
            s.OpenTab(GarageScreen.Tab.Powers);
            foreach (int id in new[] { NetsightRules.Blackout, NetsightRules.Decoy, NetsightRules.Supply, NetsightRules.Ping })
            {
                var d = s.PowerDescText(id);
                Assert.IsNotEmpty(d, "power " + id + " has a description");
                Assert.Greater(d.Length, 40, "a sentence, not a label");
            }
            StringAssert.Contains("24 m", s.PowerDescText(NetsightRules.Blackout), "the numbers come from the tune");
            StringAssert.Contains("60 m", s.PowerDescText(NetsightRules.Decoy));
            StringAssert.Contains("25%", s.PowerDescText(NetsightRules.Ping));
            var holo = RectOf(s.PowersHolo);
            foreach (int id in new[] { NetsightRules.Blackout, NetsightRules.Decoy, NetsightRules.Supply })
            {
                var row = (RectTransform)s.PowerCard(id).transform;
                var rr = new Rect(holo.center + row.anchoredPosition - row.sizeDelta / 2f, row.sizeDelta);
                Assert.IsTrue(holo.Contains(rr.min) && holo.Contains(rr.max), "row inside the right panel");
            }
            Assert.IsFalse(RectOf(s.PowerSlotsPanel).Overlaps(holo), "left and right panels apart");
            Assert.IsFalse(RectOf(s.PowerSlotsPanel).Overlaps(RectOf((RectTransform)s.Scrap.transform.parent)), "clear of the scrap chip");
            Assert.IsFalse(RectOf(s.PowerSlotsPanel).Overlaps(RectOf((RectTransform)s.DropButton.transform)));
            foreach (var canvas in new[] { new Vector2(1920, 1080), new Vector2(1920, 1200), new Vector2(2520, 1080) })
            {
                var r = RectOf(s.PowerSlotsPanel);
                Assert.IsTrue(r.xMin >= -canvas.x / 2 && r.xMax <= canvas.x / 2 && r.yMin >= -canvas.y / 2 && r.yMax <= canvas.y / 2, $"{canvas}: the slots panel at {r}");
            }
        }

        static Rect RectOf(RectTransform r) { var size = Vector2.Scale(r.sizeDelta, (Vector2)r.localScale); return new Rect(r.anchoredPosition - Vector2.Scale(size, r.pivot), size); }   // garage rework: Dao's sheet opens at 0.8 in the column

        [Test]
        public void Garage_NoOverlap_16x9_16x10_21x9()
        {
            var s = Garage();
            var top = new List<RectTransform> { (RectTransform)s.Scrap.transform.parent, (RectTransform)s.SaveCodeButton.transform, (RectTransform)s.BackButton.transform };
            foreach (GarageScreen.Tab t in Enum.GetValues(typeof(GarageScreen.Tab))) top.Add((RectTransform)s.TabButton(t).transform);
            var pieces = new List<RectTransform>(top) { s.Panel, (RectTransform)s.DropButton.transform };
            Assert.IsTrue(RectOf(s.Panel).Overlaps(RectOf(s.Panel)), "self-test");
            for (int i = 0; i < pieces.Count; i++) for (int j = i + 1; j < pieces.Count; j++) Assert.IsFalse(RectOf(pieces[i]).Overlaps(RectOf(pieces[j])), pieces[i].name + " over " + pieces[j].name);
            foreach (var p in pieces) if (p != s.Panel) Assert.IsFalse(RectOf(s.PowersHolo).Overlaps(RectOf(p)), "the holo over " + p.name);
            // the screen keeps the whole 1920 x 1080 layout at any aspect (CanvasScaler Expand): every piece sits inside it, so 16:9, 16:10 and 21:9 all show it
            foreach (var canvas in new[] { new Vector2(1920, 1080), new Vector2(1920, 1200), new Vector2(2520, 1080) })
                foreach (var p in pieces.Concat(new[] { s.PowersHolo }))
                {
                    var r = RectOf(p);
                    Assert.IsTrue(r.xMin >= -canvas.x / 2 && r.xMax <= canvas.x / 2 && r.yMin >= -canvas.y / 2 && r.yMax <= canvas.y / 2, $"{canvas}: {p.name} at {r}");
                }
        }

        // Review S1: an error on the POWERS tab shows on the holo's own line (the shelf's line is hidden there).
        [Test]
        public void Garage_PowersError_ShowsOnTheHolo()
        {
            var s = Garage(); g.Campaign.Save.Bank = 0; s.OpenTab(GarageScreen.Tab.Powers);
            s.NetUpgradeButton.interactable = true; s.NetUpgradeButton.onClick.Invoke();
            Assert.IsNotEmpty(s.PowersMessage.text, "the refusal is said");
            Assert.IsTrue(s.PowersMessage.gameObject.activeInHierarchy, "on a line the player can see");
            Assert.IsFalse(s.Message.gameObject.activeInHierarchy, "the shelf's line is hidden on POWERS");
            s.OpenTab(GarageScreen.Tab.Parts); s.OpenTab(GarageScreen.Tab.Powers);
            Assert.IsEmpty(s.PowersMessage.text, "a fresh visit to the tab starts clear");
        }

        // Review nit: the shelf's own pieces do not overlap and stay inside the shelf.
        [Test]
        public void Garage_ShelfPieces_NoOverlap()
        {
            var s = Garage();
            var bound = new Rect(-GarageScreenShelf.x / 2, -GarageScreenShelf.y / 2, GarageScreenShelf.x, GarageScreenShelf.y);
            var set = new List<RectTransform> { s.Message.rectTransform, (RectTransform)s.ActionButton.transform, (RectTransform)s.UpgradeButton.transform, (RectTransform)s.RepairButton.transform, s.Chips.rectTransform };
            set.Add(s.Line.rectTransform);   // the part's one line
            foreach (var b in GarageScreen.Bars) set.Add(s.Panel.GetComponentsInChildren<Text>(true).First(t => t.name == "Bar " + b).rectTransform);   // review round 2: the bar labels too
            for (int i = 0; i < set.Count; i++)
            {
                var r = RectOf(set[i]);
                Assert.IsTrue(bound.Contains(r.min) && bound.Contains(r.max), set[i].name + " inside the shelf at " + r);
                Assert.IsTrue(bound.Contains(r.min - new Vector2(3, 3)) && bound.Contains(r.max + new Vector2(3, 3)), set[i].name + " 3 px inside the shelf at " + r);   // review S2
                var grown = new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 6f);
                for (int j = i + 1; j < set.Count; j++) Assert.IsFalse(grown.Overlaps(RectOf(set[j])), set[i].name + " within 3 px of " + set[j].name);
            }
        }
        static Vector2 GarageScreenShelf => GarageScreen.ColumnSize;   // garage rework: the data column

        // ==== Garage finish (BOARD.md "Garage finish: plan" (a) and (c), kr0 2026-11-20)

        // (a) kr0: "tease also the other frame choice. just label it as Not yet available but show the frame art in the selector".
        [Test]
        public void Garage_FrameStrip_ShowsBothFramesArt_LongshotGreyedAndStamped()
        {
            var s = Garage(); var f = s.Frames;
            Assert.IsTrue(f.gameObject.activeInHierarchy, "the FRAME tile is up on PARTS");
            foreach (var c in GarageFrames.Cards())
            {
                var pic = f.Picture(c.Id);
                Assert.IsNotNull(GarageFrames.Art(c), c.Id + ": the canon turnaround is in Resources");
                Assert.AreEqual(GarageFrames.Art(c), pic.texture, c.Id + ": the card shows its frame art, not the hatch");
                Assert.AreEqual(c.Uv, pic.uvRect, c.Id + ": cropped to the front pose");
            }
            var longshot = f.Card(GarageFrames.Longshot);
            Assert.AreEqual(GarageFrames.Greyed, f.Picture(GarageFrames.Longshot).color, "greyed");
            Assert.IsNotNull(longshot.Find("Veil"), "under the hatch");
            Assert.AreEqual(PlayerWords.ComingSoon, Texts(longshot).First(t => t.name == "NotYet").text);
            Assert.AreEqual(Color.white, f.Picture(GarageFrames.Breaker).color, "the Breaker in full colour");
            Assert.IsTrue(Texts(f.Card(GarageFrames.Breaker)).Any(t => t.text == PlayerWords.YourFrame));
            Assert.IsTrue(f.List.GetComponentsInChildren<Selectable>(true).All(x => x == f.Equip), "no frame card is a button: Tab and the arrows never reach it");
            Assert.IsFalse(f.Equip.interactable, "EQUIP is never live while frames are unbuilt");
            Assert.AreEqual(1, f.GetComponentsInChildren<Selectable>(true).Length, "the FRAME tile is the one button, like a slot tile");
            s.OpenTab(GarageScreen.Tab.Powers); Assert.IsFalse(f.gameObject.activeInHierarchy, "PARTS only");
        }

        // kr0 2026-11-23 (3979c72b): the frame choices work like the other slots: the FRAME tile swaps the data column to a scroll of frames.
        [Test]
        public void Garage_FrameTile_SwapsTheColumnToTheFrameList_AndASlotTileSwapsItBack()
        {
            var s = Garage(); var f = s.Frames;
            Assert.IsFalse(s.FrameOpen); Assert.IsTrue(s.Panel.gameObject.activeSelf); Assert.IsFalse(f.List.gameObject.activeSelf, "the part shelf by default");
            f.Tile.onClick.Invoke();
            Assert.IsTrue(s.FrameOpen); Assert.IsFalse(s.Panel.gameObject.activeSelf, "the shelf gives way"); Assert.IsTrue(f.List.gameObject.activeSelf, "to the frame list");
            Assert.AreEqual(Hardlight.InkKit.Ink.Pink, f.Tile.transform.Find("Rim").GetComponent<Image>().color, "the FRAME tile is the picked slot");
            Assert.AreEqual(RectOf(s.Panel), RectOf(f.List), "the list sits where the shelf was");
            Assert.IsNotNull(f.List.GetComponentInChildren<ScrollRect>(true), "scrollable");
            Assert.IsNotNull(f.Card(GarageFrames.Breaker)); Assert.IsNotNull(f.Card(GarageFrames.Longshot));
            for (int i = 0; i < 6; i++)
                Assert.AreNotEqual(Hardlight.InkKit.Ink.Pink, s.Rail.GetChild(i).Find("Rim").GetComponent<Image>().color, "no part slot tile is lit while the frames show");
            s.Rail.GetChild(1).GetComponent<Button>().onClick.Invoke();
            Assert.IsFalse(s.FrameOpen); Assert.IsTrue(s.Panel.gameObject.activeSelf); Assert.IsFalse(f.List.gameObject.activeSelf, "a slot tile brings the shelf back");
            f.Tile.onClick.Invoke(); s.OpenTab(GarageScreen.Tab.Powers);
            Assert.IsFalse(f.List.gameObject.activeSelf, "the frame list is PARTS only");
            s.OpenTab(GarageScreen.Tab.Parts); Assert.IsTrue(f.List.gameObject.activeSelf, "and is still the picked slot when PARTS opens again");
        }

        // kr0 2026-12-07: Bell-E is a coming-soon frame like the Longshot (greyed, hatched, stamped, a soft deny), with a 3D model preview
        // on its card instead of a sheet: the pack's model when the FRAME pack is linked, a plain stand-in when it is not.
        [Test]
        public void Garage_BellE_IsComingSoon_ClickShowsItsModelInTheBay_EquipStaysDisabled()
        {
            var s = Garage(); var f = s.Frames;
            var c = GarageFrames.Cards().First(x => x.Id == GarageFrames.BellE);
            Assert.IsTrue(c.Model); Assert.IsFalse(c.Available); Assert.IsFalse(GarageFrames.Available(GarageFrames.BellE), "it cannot be equipped");
            var card = f.Card(GarageFrames.BellE);
            Assert.IsNotNull(card, "Bell-E has a card in the frame list");
            Assert.AreEqual(PlayerWords.BellECaps, Texts(card).First(t => t.name == "Name").text);
            Assert.IsNotNull(GarageFrames.Art(c), "a static concept portrait like the other frames");
            Assert.AreEqual(GarageFrames.Art(c), f.Picture(GarageFrames.BellE).texture);
            Assert.AreEqual(GarageFrames.Greyed, f.Picture(GarageFrames.BellE).color, "greyed");
            Assert.IsNotNull(card.Find("Veil"), "under the hatch");
            Assert.AreEqual(PlayerWords.ComingSoon, Texts(card).First(t => t.name == "NotYet").text);
            Assert.IsFalse(Texts(card).Any(t => t.text.ToUpperInvariant().Contains("BOSS")), "no BOSS in player text");

            f.Tile.onClick.Invoke();
            string code = g.ResumeCode(); string shown = null; f.OnShowFrame += id => shown = id;
            card.GetComponent<FrameDeny>().OnPointerClick(new UnityEngine.EventSystems.PointerEventData(null));
            Assert.AreEqual(GarageFrames.BellE, f.Shown); Assert.AreEqual(GarageFrames.BellE, shown, "the bay is told to show Bell-E");
            Assert.AreEqual(0, f.Denies, "a preview, not a refusal");
            Assert.IsFalse(f.Equip.interactable, "EQUIP is disabled");
            Assert.AreEqual(PlayerWords.Equip, f.Equip.GetComponentInChildren<Text>().text);
            Assert.AreEqual(Hardlight.InkKit.Ink.Pink, card.Find("Rim").GetComponent<Image>().color, "the shown frame's card is the picked one");
            Assert.AreEqual(code, g.ResumeCode(), "the campaign code is byte-identical");

            f.Click(GarageFrames.Breaker);
            Assert.AreEqual(GarageFrames.Breaker, f.Shown); Assert.AreEqual(GarageFrames.Breaker, shown, "the Breaker card brings the Breaker back");
            Assert.AreEqual(PlayerWords.Equipped, f.Equip.GetComponentInChildren<Text>().text);
            f.Click(GarageFrames.BellE); s.Rail.GetChild(1).GetComponent<Button>().onClick.Invoke();
            Assert.AreEqual(GarageFrames.Breaker, f.Shown, "closing the frame list puts the Breaker back");
        }

        [Test]
        public void Garage_LongshotClick_IsASoftDeny_AndChangesNothing()
        {
            var s = Garage(); var f = s.Frames;
            string code = g.ResumeCode(); var tab = s.Current; var slot = s.CurrentSlot; string sel = s.Selected;
            var deny = f.Card(GarageFrames.Longshot).GetComponent<FrameDeny>();
            Assert.IsNotNull(deny, "the Longshot card catches the click");
            deny.OnPointerClick(new UnityEngine.EventSystems.PointerEventData(null));
            Assert.IsTrue(f.Click(GarageFrames.Longshot));
            Assert.AreEqual(2, f.Denies, "each click is refused");
            Assert.AreEqual(code, g.ResumeCode(), "the campaign code is byte-identical");
            Assert.AreEqual(tab, s.Current); Assert.AreEqual(slot, s.CurrentSlot); Assert.AreEqual(sel, s.Selected);
            Assert.IsFalse(f.Click(GarageFrames.Breaker), "the Breaker is the frame you have: nothing to refuse");
        }

        // (c) G9: every top-left piece clear of the others, on a first visit (the tip up) and after (the counter up), plus the new strip,
        // COLLECTION and the portraits' tabs; and all inside the 1920 x 1080 layout every aspect shows.
        [Test]
        public void Garage_TopPieces_NoOverlap_FirstVisitAndAfter_AtEveryAspect()
        {
            var s = Garage();
            for (int pass = 0; pass < 2; pass++)
            {
                if (pass == 1) { g.Campaign.Save.Bank = 50; s.Refresh(); }
                Assert.IsFalse(s.HintUp, "no tip bar on any visit");
                var pieces = new List<RectTransform> { (RectTransform)s.Scrap.transform.parent, s.StatusPanel, s.Frames.Strip, (RectTransform)s.CollectionButton.transform,
                    (RectTransform)s.SaveCodeButton.transform, (RectTransform)s.BackButton.transform, s.Panel, (RectTransform)s.DropButton.transform };
                foreach (GarageScreen.Tab t in Enum.GetValues(typeof(GarageScreen.Tab))) pieces.Add((RectTransform)s.TabButton(t).transform);
                if (s.HintPanel.gameObject.activeSelf) pieces.Add(s.HintPanel);
                Assert.IsFalse(s.StatusPanel.gameObject.activeSelf, "kr0 2026-11-21: no status strip under the rail");
                for (int i = 0; i < pieces.Count; i++) for (int j = i + 1; j < pieces.Count; j++) Assert.IsFalse(RectOf(pieces[i]).Overlaps(RectOf(pieces[j])), $"pass {pass}: {pieces[i].name} over {pieces[j].name}");
                foreach (var over in new[] { s.PowersHolo }) Assert.IsFalse(RectOf(over).Overlaps(RectOf(s.Frames.Strip)), over.name + " over the FRAME strip");
                foreach (var canvas in new[] { new Vector2(1920, 1080), new Vector2(1920, 1200), new Vector2(2520, 1080) })
                    foreach (var p in pieces)
                    {
                        var r = RectOf(p);
                        Assert.IsTrue(r.xMin >= -canvas.x / 2 && r.xMax <= canvas.x / 2 && r.yMin >= -canvas.y / 2 && r.yMax <= canvas.y / 2, $"{canvas}: {p.name} at {r}");
                    }
            }
        }

        [Test]
        public void Garage_Cards_ShowRarityMkAndWear()
        {
            var s = Garage(); var c = g.Campaign;
            c.Owned("minigun").Mk = 2;
            c.Save.Owned.Add(new OwnedPart { Id = "shotgun", Wear = 0.4f }); c.Save.Owned.Add(new OwnedPart { Id = "rail" });
            s.Refresh();
            Text Word(string row, string name) => Texts(s.Rows.First(r => r.name == "Row " + row)).First(t => t.name == name);
            Assert.AreEqual("EPIC", Word("rail", "Rarity").text); Assert.AreEqual("RARE", Word("shotgun", "Rarity").text); Assert.AreEqual("COMMON", Word("minigun", "Rarity").text);
            Assert.AreEqual("Mk II", Word("minigun", "Mk").text, "Mk on an owned weapon");
            Assert.AreEqual("Mk I", Word("rail", "Mk").text, "an owned weapon shows its Mk");
            Assert.AreEqual(40, GarageScreen.WearPct(c, "shotgun"));
            Assert.AreEqual("WORN 40%", Word("shotgun", "Worn").text); Assert.IsTrue(Word("shotgun", "Worn").gameObject.activeSelf);
            Assert.IsFalse(Word("minigun", "Worn").gameObject.activeSelf, "a starter part never wears (WearOf)");
        }

        [Test]
        public void Garage_ACardClick_UpdatesInPlace_AndTheSelectedCardStandsApart()
        {
            var s = Garage(); g.Campaign.Save.Owned.Add(new OwnedPart { Id = "shotgun" }); s.Refresh(); int builds = s.CardBuilds; var first = s.Rows[0];
            var shotgun = s.Rows.First(r => r.name == "Row shotgun");
            shotgun.onClick.Invoke();
            Assert.AreEqual("shotgun", s.Selected);
            Assert.AreEqual(builds, s.CardBuilds, "no rebuild: the focused card keeps its focus (audit G8)");
            Assert.AreSame(first, s.Rows[0]);
            Assert.AreEqual(GarageScreen.FacePicked, shotgun.transform.Find("Face").GetComponent<Image>().color, "QA U3: the picked card has its own face");
            var fitted = s.Rows.First(r => r.name == "Row " + g.Campaign.FittedIn(Slot.ArmR));
            Assert.AreEqual(GarageScreen.FacePlain, fitted.transform.Find("Face").GetComponent<Image>().color, "the fitted card, not picked, is plain");
            Assert.AreEqual(HlUi.Done, Texts(fitted).First(t => t.name == "State").color, "FITTED in teal");
        }

        [Test]
        public void Garage_AFit_SaysFittedAndItsName_AndTheLineClearsOnTheNextChange()
        {
            var s = Garage(); var c = g.Campaign; c.Save.Bank = 999; c.Buy("shotgun"); s.Refresh();   // GDD-D184: bought at Dao's, fitted here
            s.Rows.First(r => r.name == "Row shotgun").onClick.Invoke();
            s.ActionButton.onClick.Invoke();
            Assert.AreEqual("shotgun", c.FittedIn(Slot.ArmR));
            Assert.AreEqual(PlayerWords.FittedLine("Shotgun"), s.Message.text); Assert.AreEqual(HlUi.Done, s.Message.color);
            s.Refresh();
            Assert.AreEqual("", s.Message.text, "QA B6: no line outlives a change of state");
            StringAssert.StartsWith("UPGRADE · ", s.UpgradeButton.GetComponentInChildren<Text>().text, "QA U4: the upgrade has a verb");
        }

        [Test]
        public void Garage_TheSlotTab_ShowsNew_ForAnUnseenCratePart()
        {
            var s = Garage(); var c = g.Campaign;
            Assert.IsFalse(s.SlotNewShown(Slot.Shoulder));
            SalvageRules.Apply(c.Save, SalvageRules.PartItem("cryo")); s.Refresh();
            Assert.IsTrue(c.Owns("cryo")); Assert.IsTrue(s.SlotNewShown(Slot.Shoulder)); Assert.IsFalse(s.SlotNewShown(Slot.ArmR));
            SalvageRules.MarkSeen(c.Save, "cryo"); s.Refresh();
            Assert.IsFalse(s.SlotNewShown(Slot.Shoulder));
        }

        [Test]
        public void Garage_CrewTabs_CarryTheirPortraits_AndCollectionIsOnTheGarage()
        {
            var s = Garage();
            for (int i = 0; i < GarageScreen.TabCount; i++)
            {
                var t = (GarageScreen.Tab)i; var tex = Resources.Load<Texture2D>(GarageScreen.FeedPath + GarageScreen.FeedFiles[i]) ?? Krew.Portrait(GarageScreen.TabCrew[i]);   // garage r3: the painted webcam portrait
                if (tex == null) { Assert.IsNull(s.TabFace(t)); continue; }
                Assert.AreEqual(tex, s.TabFace(t).texture, t + ": the crew portrait");
            }
            Assert.AreEqual(KrewSpeaker.SpookyJ, GarageScreen.TabCrew[(int)GarageScreen.Tab.Parts]);
            Assert.IsTrue(s.CollectionButton.gameObject.activeSelf); Assert.AreEqual(PlayerWords.CollectionCaps, Words(s.CollectionButton));
        }

        // GDD-D222 (1): the garage's button reads TO METR0NIKS (the styled pink 0, slashed) whether a raid is next or not.
        [Test]
        public void Garage_TheBigButton_SaysToMetr0niks_WithTheSlashedZero()
        {
            var s = Garage(); var c = g.Campaign;
            Assert.AreEqual(PlayerWords.ToMetr0niks, Words(s.DropButton), "First Light is next");
            c.Progress.Take(Ops.FirstLight); s.Refresh();
            Assert.AreEqual(PlayerWords.ToMetr0niks, Words(s.DropButton), "no op picked");
            Assert.IsNotNull(s.DropButton.GetComponentInChildren<Text>().GetComponent<SlashedZero>(), "Brand.Style: the 0 carries its slash");
        }

        [Test]
        public void Garage_Backdrop_LiveByDefault_PlateBehindASwitch()
        {
            bool had = PlayerPrefs.HasKey(GarageScreen.BackdropKey); int was = PlayerPrefs.GetInt(GarageScreen.BackdropKey, 0);
            try
            {
                PlayerPrefs.DeleteKey(GarageScreen.BackdropKey);
                var s = Garage();
                Assert.AreEqual(GarageBackdrop.Live, GarageScreen.Backdrop); Assert.IsFalse(s.PlateImage.gameObject.activeSelf, "the live 3D bay");
                GarageScreen.Backdrop = GarageBackdrop.Plate; s.ApplyBackdrop();
                Assert.IsTrue(s.PlateImage.gameObject.activeSelf); Assert.IsNotNull(s.PlateImage.texture, "the canon plate");
                Assert.AreEqual(Resources.Load<Texture2D>(GarageScreen.PlatePath), s.PlateImage.texture, "review S6: canon garage-bay-v1, not the loop's poster");
                var fit = s.PlateImage.GetComponent<AspectRatioFitter>();
                Assert.IsNotNull(fit); Assert.AreEqual(AspectRatioFitter.AspectMode.EnvelopeParent, fit.aspectMode, "fills 16:10 and 21:9 without stretching");
                Assert.AreEqual(16f / 9f, fit.aspectRatio, 0.01f);
            }
            finally { if (had) PlayerPrefs.SetInt(GarageScreen.BackdropKey, was); else PlayerPrefs.DeleteKey(GarageScreen.BackdropKey); }
        }

        // ---- the title loop

        [Test]
        public void Title_DefaultLoop_PosterFirst()
        {
            var title = TitleScreen.Create(g); title.Show(true);
            var b = title.Backdrop;
            Assert.AreEqual(TitleBackdrop.Mode.Loop, b.Current); Assert.AreEqual(TitleBackdrop.Clip.Garage, b.LoopClip, "the garage loop by default");
            Assert.IsTrue(b.Image.gameObject.activeSelf); Assert.IsNotNull(b.Image.texture);
            Assert.AreEqual(Resources.Load<Texture2D>(TitleBackdrop.GaragePoster), b.Image.texture, "the canon poster shows first");
            Assert.IsTrue(b.CoversScreen, "the 3D camera can be off");
        }

        // kr0 2026-12-01: the co-op lobby shows a poster from its first frame, under its shade and card, so it never opens on black
        [Test]
        public void Lobby_ShowsThePosterBehindTheCard_FromItsFirstFrame()
        {
            var lobby = LobbyScreen.Create(g, null);
            try
            {
                Assert.IsNotNull(lobby.Backdrop.texture, "a poster, not the off 3D camera");
                Assert.IsTrue(lobby.CoversScreen, "the 3D district is not built or drawn behind the lobby");
                Assert.AreEqual(0, lobby.Backdrop.transform.GetSiblingIndex(), "behind the shade and the card");
                Assert.IsFalse(lobby.Backdrop.raycastTarget);
            }
            finally { Object.DestroyImmediate(lobby.gameObject); }
        }

        [Test]
        public void Title_PosterFallback_ErrorTimeoutBatchReduced()
        {
            Assert.IsTrue(TitleBackdrop.KeepPoster(true, false, false, 0f, false), "reduced effects");
            Assert.IsTrue(TitleBackdrop.KeepPoster(false, true, false, 0f, false), "batch mode");
            Assert.IsTrue(TitleBackdrop.KeepPoster(false, false, true, 0f, true), "a player error");
            Assert.IsTrue(TitleBackdrop.KeepPoster(false, false, false, 2f, false), "not prepared in 2 s");
            Assert.IsFalse(TitleBackdrop.KeepPoster(false, false, false, 1.9f, false)); Assert.IsFalse(TitleBackdrop.KeepPoster(false, false, false, 5f, true));
            var title = TitleScreen.Create(g); var b = title.Backdrop;
            FeelSettings.Reduced = true; title.Show(true);
            Assert.AreEqual("reduced", b.FallbackReason); Assert.IsNull(b.Target); Assert.AreEqual(Resources.Load<Texture2D>(TitleBackdrop.GaragePoster), b.Image.texture);
            FeelSettings.Reduced = false; title.Show(false); b.ForceVideo = true; title.Show(true);
            Assert.IsTrue(b.Preparing || b.FallbackReason != null);
            for (int i = 0; i < 30; i++) b.Tick(0.1f);   // 3 s, past PrepareTimeout
            Assert.IsNotNull(b.FallbackReason, "timed out or errored: the poster stays");
            Assert.AreEqual(Resources.Load<Texture2D>(TitleBackdrop.GaragePoster), b.Image.texture);
            if (Application.isBatchMode) { b.ForceVideo = false; title.Show(false); title.Show(true); Assert.AreEqual("batch", b.FallbackReason); }
        }

        [Test]
        public void Title_LoopStopsAndReleasesOnHide()
        {
            var title = TitleScreen.Create(g); var b = title.Backdrop; b.ForceVideo = true; FeelSettings.Reduced = false;
            title.Show(true);
            Assert.IsTrue(b.Target != null || b.FallbackReason != null, "the player got a RenderTexture (or fell back at once)");
            var rt = b.Target;
            title.Show(false);
            Assert.IsNull(b.Target, "released"); Assert.IsFalse(b.Preparing); Assert.IsFalse(b.Playing); Assert.IsFalse(b.Player.isPlaying);
            Assert.IsNull(b.Player.targetTexture);
            Assert.IsTrue(rt == null, "the RenderTexture is destroyed");
        }

        [Test]
        public void Title_ClipsLoad_NoAudioTrack()
        {
            foreach (var c in new[] { TitleBackdrop.Clip.Garage, TitleBackdrop.Clip.Rooftop })
            {
                var clip = TitleBackdrop.ClipFor(c);
                Assert.IsNotNull(clip, c + " loads as a VideoClip");
                Assert.AreEqual(0, clip.audioTrackCount, c + " has no audio");
                Assert.AreEqual(1920, (int)clip.width); Assert.AreEqual(1080, (int)clip.height);
                Assert.Greater(clip.length, 1.0);
                Assert.IsNotNull(Resources.Load<Texture2D>(TitleBackdrop.PosterPath(c)), c + " poster");
            }
        }

        // Verifier F3: a cold launch timed the prepare out and never played the loop. Now the poster stays past the timeout but the player keeps
        // preparing, a load hitch counts as at most MaxTickDt, and every showing of the title retries a loop that is not playing.
        [Test]
        public void Title_LateClip_StillCrossfadesIn()
        {
            var title = TitleScreen.Create(g); var b = title.Backdrop; b.ForceVideo = true; FeelSettings.Reduced = false;
            title.Show(true);
            if (b.FallbackReason == "error" || b.FallbackReason == "missing") Assert.Inconclusive("the player errored at once here: " + b.FallbackReason);
            Assert.IsTrue(b.Preparing);
            b.Tick(5f); Assert.IsNull(b.FallbackReason, "one 5 s load hitch counts as " + TitleBackdrop.MaxTickDt + " s");
            for (int i = 0; i < 30; i++) b.Tick(0.1f);
            Assert.AreEqual("timeout", b.FallbackReason); Assert.IsTrue(b.LateClip, "past the timeout ...");
            Assert.IsTrue(b.Preparing, "... the player keeps preparing"); Assert.IsNotNull(b.Target, "and keeps its RenderTexture");
            Assert.AreEqual(Resources.Load<Texture2D>(TitleBackdrop.GaragePoster), b.Image.texture, "the poster stays up meanwhile");
            title.Show(false); Assert.IsNull(b.Target, "hiding the title still releases it");
            title.Show(true); Assert.IsTrue(b.Preparing || b.FallbackReason != null, "a new showing retries");
        }

        [Test]
        public void Title_Wash_IsSoftEdged()
        {
            var title = TitleScreen.Create(g);
            var wash = title.GetComponentsInChildren<Image>(true).First(i => i.name == "Wash");
            Assert.AreEqual(HlUi.SoftCorner, wash.sprite, "a soft gradient, not a hard box");
            var tex = HlUi.SoftCorner.texture;
            Assert.Greater(tex.GetPixel(2, 2).a, 0.9f, "dark at the logo's corner"); Assert.Less(tex.GetPixel(63, 63).a, 0.05f, "clear at the far corner");
        }

        // Verifier F2: at 1080p the part cards cut the first letter of the name and the end of FITTED and the price.
        [Test]
        public void Garage_CardText_FitsTheCard()
        {
            var s = Garage();
            LogAssert.ignoreFailingMessages = true;   // switching slots rebuilds the cards with Destroy
            try
            {
                foreach (var slotName in GarageScreen.SlotNames)
                {
                    s.GetComponentsInChildren<Button>(true).First(b => b.name == "Tab " + slotName).onClick.Invoke();
                    foreach (var row in s.Rows)
                    {
                        var face = (RectTransform)row.transform.Find("Face");
                        var inner = new Rect(-face.sizeDelta.x / 2 + GarageScreen.CardPad - 0.5f, -face.sizeDelta.y / 2 + GarageScreen.CardPad - 0.5f, face.sizeDelta.x - 2 * GarageScreen.CardPad + 1f, face.sizeDelta.y - 2 * GarageScreen.CardPad + 1f);
                        foreach (var t in face.GetComponentsInChildren<Text>(true))
                        {
                            var r = RectOf(t.rectTransform);
                            Assert.IsTrue(inner.Contains(r.min) && inner.Contains(r.max), $"{row.name}/{t.name} '{t.text}' keeps {GarageScreen.CardPad} px from the card edge");
                            var set = t.GetGenerationSettings(t.rectTransform.rect.size); set.scaleFactor = 1f;   // measured at canvas scale 1: the Editor's Game view size sets the scale factor (0.86 in a small view), and a scaled size rounds the glyphs differently, so the same card passed or failed by window size
                            float w = t.cachedTextGeneratorForLayout.GetPreferredWidth(t.text, set), h = t.cachedTextGeneratorForLayout.GetPreferredHeight(t.text, set);
                            if (t.name != "Name") Assert.LessOrEqual(w, r.width + 0.5f, $"{row.name}/{t.name} '{t.text}' fits on one line");
                            Assert.LessOrEqual(h, r.height + 0.5f, $"{row.name}/{t.name} '{t.text}' fits its box");
                        }
                        string id = row.name.Substring(4);
                        bool hasArt = GarageScreen.CardArt(id == "empty" ? null : id) != null;
                        Assert.AreEqual(!hasArt, face.Find("Hatch") != null, row.name + ": the hatched card where there is no art");
                    }
                }
            }
            finally { LogAssert.ignoreFailingMessages = false; }
        }

        [Test]
        public void Pod_DistanceWords_HiddenOffTheMap()
        {
            Assert.AreEqual("42 m", HlPodHud.DistText(42.4f));
            Assert.AreEqual("", HlPodHud.DistText(12136f), "verifier: 12136 m is off the map");
            Assert.AreEqual("", HlPodHud.DistText(float.NaN));
        }

        // Review round 3, G1: the submit guard turns the same EventSystem back on, when the key is up and when HlGame is disabled.
        [Test]
        public void SubmitGuard_RestoresTheSameEventSystem_OnDisable()
        {
            var es = new GameObject("es a", typeof(UnityEngine.EventSystems.EventSystem)).GetComponent<UnityEngine.EventSystems.EventSystem>();
            var other = new GameObject("es b", typeof(UnityEngine.EventSystems.EventSystem)).GetComponent<UnityEngine.EventSystems.EventSystem>();
            UnityEngine.EventSystems.EventSystem current = null; g.EventSystemForGuard = () => current;
            try
            {
                var late = typeof(HlGame).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
                var disable = typeof(HlGame).GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic);
                current = es;
                late.Invoke(g, null);   // the first frame of a phase: guarded
                Assert.IsTrue(g.SubmitGuarded); Assert.IsFalse(es.sendNavigationEvents, "navigation off on the opening frame");
                current = other;   // the current one changed meanwhile
                disable.Invoke(g, null);
                Assert.IsTrue(es.sendNavigationEvents, "OnDisable turns the one it turned off back on"); Assert.IsTrue(other.sendNavigationEvents);
                Assert.IsFalse(g.SubmitGuarded);
                // the normal lift: a new phase guards, the next frame with no key down ends it on the same EventSystem
                current = es; g.ResetGuardPhaseForTest();
                late.Invoke(g, null); Assert.IsFalse(es.sendNavigationEvents);
                current = other;
                if (!HlGame.SubmitKeyDown(UnityEngine.InputSystem.Keyboard.current)) { late.Invoke(g, null); Assert.IsTrue(es.sendNavigationEvents, "lifted on the same EventSystem"); }
            }
            finally { Object.DestroyImmediate(es.gameObject); Object.DestroyImmediate(other.gameObject); }
        }

        // ---- Netsight r2-a

        static Raid NetRaid() { var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1); r.Enemies.Clear(); r.Pods.Clear(); r.Decoys.Clear(); r.Blackouts.Clear(); return r; }

        [Test]
        public void Netsight_CatchCount_RadiiAndIgnores()
        {
            var r = NetRaid(); var at = Vector3.zero;
            int id = 1;
            void Add(EnemyKind k, float x) => r.Enemies.Add(new Enemy { Id = id++, Kind = k, X = x, Z = 0f });
            Add(EnemyKind.Drone, 10f); Add(EnemyKind.Walker, 23f); Add(EnemyKind.Sniper, 5f); Add(EnemyKind.Boss, 12f);   // inside 24 m
            Add(EnemyKind.Walker, 30f); Add(EnemyKind.Tick, 40f); Add(EnemyKind.Bulwark, 59f); Add(EnemyKind.Sniper, 50f); // 24 to 60 m
            Add(EnemyKind.Drone, 70f);                                                                                      // out of both
            Assert.AreEqual(24f, HlTune.BlackoutRadius); Assert.AreEqual(60f, HlTune.DecoyRange);
            Assert.AreEqual(4, NetsightView.CatchCount(r, Power.Blackout, at), "Blackout: every enemy within 24 m");
            Assert.AreEqual(5, NetsightView.CatchCount(r, Power.Decoy, at), "Decoy: drones, walkers, ticks and Bulwarks within 60 m; snipers and the Juggernaut ignore it");
            Assert.AreEqual(0, NetsightView.CatchCount(r, Power.Supply, at)); Assert.AreEqual(0, NetsightView.CatchCount(r, Power.Trace, at));
            r.Enemies[0].Alive = false; Assert.AreEqual(3, NetsightView.CatchCount(r, Power.Blackout, at), "the dead are not caught");
            Assert.AreEqual("7 INSIDE", PlayerWords.Inside(7));
        }

        [Test]
        public void Netsight_HeaderBarMatchesHud()
        {
            var map = NetsightScreen.Create(g.transform, HlUi.Letter, HlUi.Shout);
            var meter = map.GetComponentsInChildren<RectTransform>(true).First(t => t.name == "meter");
            Assert.AreEqual(HlHud.Segments - 1, meter.Cast<Transform>().Count(t => t.name == "seg"), "the HUD's ten segments");
            Assert.AreEqual(Loadout.HandSize, meter.Cast<Transform>().Count(t => t.name.StartsWith("mark ")), "a ▼ per slot, as on the HUD");
            Assert.AreEqual(HudText.TickX(40f, NetsightScreen.MeterW) / NetsightScreen.MeterW, HudText.TickX(40f, HlHud.BarW) / HlHud.BarW, 0.02f, "a cost sits at the same share of both bars");
            Assert.IsNull(map.GetComponentsInChildren<RectTransform>(true).FirstOrDefault(t => t.name == "title"), "the old title tab is gone");
        }

        [Test]
        public void Netsight_LegendHiddenUntilL()
        {
            var map = NetsightScreen.Create(g.transform, HlUi.Letter, HlUi.Shout);
            map.ShowLegend(NetsightScreen.LegendRow.Crew | NetsightScreen.LegendRow.Drone);
            Assert.IsFalse(map.LegendOpen); Assert.IsFalse(map.LegendCardShown, "folded to the L · LEGEND cap");
            Assert.IsTrue(Texts(map).Any(t => t.text == "L · LEGEND"));
            map.ToggleLegend(); Assert.IsTrue(map.LegendCardShown, "L shows it");
            map.ToggleLegend(); Assert.IsFalse(map.LegendCardShown, "L again folds it");
        }

        [Test]
        public void Netsight_SoloSaysYou()
        {
            Assert.AreEqual("YOU", PlayerWords.MapPilot(0, true, false), "solo: YOU, never P1");
            Assert.AreEqual("P2  (YOU)", PlayerWords.MapPilot(1, true, true)); Assert.AreEqual("P1", PlayerWords.MapPilot(0, false, true));
            var lit = new Regex("\"((?:[^\"\\\\]|\\\\.)*)\"");
            foreach (var line in File.ReadAllLines(Path.Combine(Application.dataPath, "Hardlight", "Runtime", "Ui", "NetsightScreen.cs")))
                foreach (Match m in lit.Matches(HardlightBandwidthGainTests.StripComment(line))) StringAssert.DoesNotContain("(YOU)", m.Groups[1].Value, "the marker words live in PlayerWords.MapPilot");
        }

        [Test]
        public void KeyMap_LegendDefaultL_Remaps()
        {
            var m = KeyMap.Default;
            Assert.AreEqual(UnityEngine.InputSystem.Key.L, m.Get(Act.Legend));
            Assert.IsTrue(m.Set(Act.Legend, UnityEngine.InputSystem.Key.K)); Assert.AreEqual(UnityEngine.InputSystem.Key.K, m.Get(Act.Legend));
            Assert.AreEqual(UnityEngine.InputSystem.Key.K, KeyMap.Parse(m.Serialize()).Get(Act.Legend), "saved and read back");
            Assert.IsTrue(m.Set(Act.Legend, UnityEngine.InputSystem.Key.M)); Assert.AreEqual(UnityEngine.InputSystem.Key.K, m.Get(Act.Netsight), "a taken key swaps");   // GDD-D267: the map is on M
        }

        // ---- the names sweep: one scan over every player string in Hardlight/Runtime (and the dev console's help)

        internal static readonly Regex OldWords = new Regex(@"(?i)netsight\s+hand|resume\s+code|replay\s+code|\b1\s+and\s+2\s+cast|\b1\s+to\s+3\b|<b>1</b>,\s*<b>2</b>");

        [Test]
        public void TheReceiptsCollapseLine_SaysRubble_WhenNoSpanFell()
        {
            Assert.AreEqual(PlayerWords.Rubble, PlayerWords.SpansLine(0), "release pass: never \"Spans dropped ×0\" next to a scrap value");
            Assert.AreEqual("Spans dropped ×2", PlayerWords.SpansLine(2));
        }

        [Test]
        public void TheNamesScan_FailsOnPlantedOldWords_AndPassesTheNewOnes()
        {
            foreach (var bad in new[] { "Netsight hand", "NETSIGHT HAND", "COPY RESUME CODE", "a replay code", "1 and 2 cast", "1 to 3 cast a power", "<b>1</b>, <b>2</b> cast" }) Assert.IsTrue(OldWords.IsMatch(bad), bad);
            foreach (var ok in new[] { "Netsight powers", "SAVE CODE", "Replay a seed", PlayerWords.MapHint(3), "levels 1 to 5" }) Assert.IsFalse(OldWords.IsMatch(ok), ok);
        }

        [Test]
        public void NoPlayerString_OutsidePlayerWords_UsesAnOldNameOrAFixedCastKey()
        {
            var lit = new Regex("\"((?:[^\"\\\\]|\\\\.)*)\"");
            var bad = new List<string>();
            var root = Path.Combine(Application.dataPath, "Hardlight");
            var files = Directory.GetFiles(Path.Combine(root, "Runtime"), "*.cs", SearchOption.AllDirectories).Concat(new[] { Path.Combine(root, "Dev", "DevConsole.cs") });
            foreach (var f in files)
            {
                var n = f.Replace('\\', '/');
                if (n.Contains("/Tests/") || n.EndsWith("/PlayerWords.cs")) continue;
                foreach (var line in File.ReadAllLines(f))
                    foreach (Match m in lit.Matches(HardlightBandwidthGainTests.StripComment(line)))
                        if (OldWords.IsMatch(m.Groups[1].Value)) bad.Add(Path.GetFileName(f) + ": " + m.Groups[1].Value);
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        [Test]
        public void TheMapRoster_NamesTheBossByItsKind_NeverBareBoss()
        {
            var lit = new Regex("\"((?:[^\"\\\\]|\\\\.)*)\"");
            foreach (var rel in new[] { "Runtime/Ui/NetsightScreen.cs", "Runtime/NetsightView.cs" })
                foreach (var line in File.ReadAllLines(Path.Combine(Application.dataPath, "Hardlight", rel)))
                    foreach (Match m in lit.Matches(HardlightBandwidthGainTests.StripComment(line)))
                        Assert.IsFalse(HardlightHudLayoutTests.IsBadBoss(m.Groups[1].Value), rel + ": " + m.Groups[1].Value);
        }
    }
}
