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
            new Raid(HlTune.Seed, players, false, HlTune.Seed, HlTune.MechSpeed, null, level, new LevelPlan { Level = level, Contract = Contract.BringItDown, Condition = Condition.HeatWave, Twist = Twist.Wave4Elite });

        static IEnumerable<Text> Texts(Component c) => c.GetComponentsInChildren<Text>(true);

        // ---- no IMGUI in the player's path

        [Test]
        public void NoRuntimeType_DeclaresOnGUI()
        {
            var bad = typeof(HlGame).Assembly.GetTypes()
                .Where(t => t.Namespace == null || !t.Namespace.Contains(".Dev"))
                .Where(t => t.GetMethod("OnGUI", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly) != null)
                .Select(t => t.FullName).ToList();
            CollectionAssert.IsEmpty(bad, "IMGUI in Hardlight.Runtime: " + string.Join(", ", bad));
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
            Assert.AreEqual("NEW CLIMB", title.Primary.GetComponentInChildren<Text>().text);
            Assert.IsFalse(title.NewClimbWord.gameObject.activeSelf, "no second NEW CLIMB in the small words");
            WithCampaign(2); title.Show(true);
            Assert.AreEqual("CONTINUE · LEVEL 2", title.Primary.GetComponentInChildren<Text>().text);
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
                Assert.AreEqual(TitleBackdrop.Mode.LiveGarage, b.Current, "the live bay is the default");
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

        [Test]
        public void TheSplash_HasAPanelForEveryLevel()
        {
            for (int lvl = 1; lvl <= 5; lvl++)
            {
                var t = DropSplash.Panel(lvl);
                Assert.IsNotNull(t, "level " + lvl);
                Assert.LessOrEqual(Mathf.Max(t.width, t.height), 2048);
            }
        }

        [Test]
        public void TheSplash_LettersLevelDistrictContractCondition_AndHasNoButton()
        {
            WithCampaign(3);
            var s = DropSplash.Create(g); s.Show(true);
            Assert.AreEqual("LEVEL 3 OF 5", s.Level.text);
            Assert.AreEqual(DropSplash.DistrictName(3).ToUpperInvariant(), s.District.text);
            Assert.AreEqual(0, s.GetComponentsInChildren<Button>(true).Length, "no DEPLOY: the splash drops in by itself");
            Assert.IsFalse(Texts(s).Any(t => t.text.Contains("REPLAY") || t.text.Contains("Twist")), "no seed and no twist");
            Assert.AreEqual(TipText.BriefingLine, s.Job.text, "the one-line job under the stickers");
            StringAssert.Contains("Uplink", s.Job.text); StringAssert.Contains("Juggernaut", s.Job.text);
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
            var r = MakeRaid(); g.LastPlan = r.Plan; r.ContractDone = true;
            var snap = ReportScreen.Snapshot(r, 0);
            r.ContractDone = false; r.ContractProgress = 0;          // a teardown after the end
            Assert.IsTrue(snap.ContractDone);
            var rep = ReportScreen.Create(g); rep.Show(true);
            typeof(HlGame).GetProperty("LastReport").SetValue(g, snap);
            rep.Open(r);
            StringAssert.StartsWith("DONE", rep.Stamp.text);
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

        [Test]
        public void TheReport_StampsDoneWithThePay_OrFailed()
        {
            Assert.AreEqual("DONE +18", ReportScreen.StampText(true, 18));
            Assert.AreEqual("DONE", ReportScreen.StampText(true, 0));
            Assert.AreEqual("FAILED", ReportScreen.StampText(false, 0));
        }

        [Test]
        public void TheReport_ShowsOneBestMoment()
        {
            var w = new WaveStats { BestCombo = 6, Perfect = 15, KillsWalker = 29, Spans = 2 };
            Assert.AreEqual("BEST: COMBO x6", ReportScreen.BestMoment(w).head);
            w.BestCombo = 1; Assert.AreEqual("BEST: 2 SPANS DROPPED", ReportScreen.BestMoment(w).head);
        }

        [Test]
        public void TheReport_ListsAtMostThreePartsToBuy()
        {
            var l = ReportScreen.BuyNow(new List<(string, int)> { ("a", 10), ("b", 90), ("c", 40), ("d", 70) });
            Assert.AreEqual(3, l.Count); Assert.AreEqual("b", l[0].name);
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
            StringAssert.Contains("still in the raid", ReportScreen.PartnerLine(ReportScreen.Snapshot(r, 1).Partners[0], "Dz33"));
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
        public void TheMapHint_IsShort_AndListsTheOpenSlotsKeys()
        {
            Assert.AreEqual("<b>TAB</b> CLOSE  ·  <b>1 2</b> CAST  ·  <b>WHEEL</b> ZOOM", PlayerWords.MapHint(2));
            StringAssert.Contains("<b>1 2 3</b> CAST", PlayerWords.MapHint(3));
            var map = NetsightScreen.Create(g.transform, HlUi.Letter, HlUi.Shout);
            Assert.AreEqual(PlayerWords.MapHint(2), map.HintText);
            map.SetCastSlots(3); Assert.AreEqual(PlayerWords.MapHint(3), map.HintText);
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
        public void TheGarageLink_SaysNetsightPowers_AndNoTextSaysNetsightHand()
        {
            var s = Garage();
            Assert.AreEqual("Netsight powers", s.PowersLink.GetComponentInChildren<Text>().text);
            foreach (var t in Texts(s)) Assert.IsFalse(Regex.IsMatch(t.text, @"(?i)netsight\s+hand|resume\s+code"), t.text);   // the keys ("1 and 2 cast") are PlayerWords' own, so not OldWords here
            StringAssert.Contains(PlayerWords.PowersCaps, s.PowersHint.text);
        }

        [Test]
        public void AnOpenButEmptyThirdSlot_SaysOneAndTwo_OnGaragePauseNudgeAndMap()
        {
            var s = Garage(3);   // HandOpen 3, Hand {1, 4, 0}: reachable (the crate gives slot 3 before Supply), S3 review M2
            var save = g.Campaign.Save; var l = g.Campaign.ToLoadout();
            Assert.AreEqual(3, save.HandOpen); Assert.AreEqual(0, save.Hand[2]);
            StringAssert.Contains("1 and 2 cast", s.PowersHint.text, "garage");
            CollectionAssert.Contains(PauseScreen.ControlRows(l, PlayerWords.CastSlots(save)).SelectMany(r => r).Select(x => x.key).ToList(), "1-2", "pause");
            StringAssert.StartsWith("1 and 2", new TipNudges(l).TextOf(TipId.NetsightCast), "nudge");
            Assert.AreEqual(PlayerWords.MapHint(2), PlayerWords.MapHint(PlayerWords.CastSlots(l)), "map");
        }

        [Test]
        public void ThePowersHint_SaysOneAndTwoCast_UntilTheThirdSlotOpens()
        {
            StringAssert.Contains("1 and 2 cast at the map cursor", Garage(2).PowersHint.text);
            Object.DestroyImmediate(g.gameObject); g = new GameObject("game").AddComponent<HlGame>();
            StringAssert.Contains("1 to 3 cast at the map cursor", Garage(3, 5).PowersHint.text);
        }

        [Test]
        public void TraceStaysTraceR_ApartFromThePowers()
        {
            var s = Garage();
            var cards = s.GetComponentsInChildren<Button>(true).Where(b => b.name.StartsWith("Power card") || b.name == "Trace card").ToList();
            Assert.AreEqual(4, cards.Count);
            var trace = cards.Single(b => b.name == "Trace card").GetComponentInChildren<Text>().text;
            StringAssert.Contains(PlayerWords.TraceCaps, trace);
            foreach (var b in cards.Where(b => b.name != "Trace card")) StringAssert.DoesNotContain("TRACE", b.GetComponentInChildren<Text>().text);
            var names = cards.Where(b => b.name != "Trace card").Select(b => b.GetComponentInChildren<Text>().text).ToList();
            Assert.IsTrue(names.Any(t => t.Contains("BLACKOUT")) && names.Any(t => t.Contains("DECOY")) && names.Any(t => t.Contains("SUPPLY")), "the powers are Blackout, Decoy and Supply");
        }

        [Test]
        public void TheScrapChip_SaysSCRAPn()
        {
            var s = Garage(); g.Campaign.Save.Bank = 140; s.Refresh();
            Assert.AreEqual("SCRAP 140", s.Scrap.text);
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

        [Test]
        public void AFold_ClosesWhenATabIsPicked_OnReopen_AndBeforeEscLeaves()
        {
            var s = Garage();
            LogAssert.ignoreFailingMessages = true;
            try
            {
                s.PowersLink.onClick.Invoke(); Assert.IsTrue(s.PowersOpen);
                s.GetComponentsInChildren<Button>(true).First(b => b.name == "Tab CORE").onClick.Invoke();
                Assert.IsFalse(s.PowersOpen, "the mech in the bay shows the picked part, not paper");
                s.PowersLink.onClick.Invoke(); s.Show(false); s.Show(true);
                Assert.IsFalse(s.PowersOpen, "a fresh visit starts closed");
                s.PowersLink.onClick.Invoke();
                Assert.IsTrue(s.CloseFolds(), "Esc closes the fold first ...");
                Assert.IsFalse(s.CloseFolds(), "... and leaves only when none is open");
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
        public void TheContractNote_NeverCoversTheErrorLineOrTheButtons()
        {
            var s = Garage();
            var note = Corners(s.Note);
            Assert.IsTrue(Overlap(note, Corners(s.Note)), "self-test: a quad overlaps itself");
            foreach (var r in new[] { s.Message.rectTransform, (RectTransform)s.ActionButton.transform, (RectTransform)s.UpgradeButton.transform, (RectTransform)s.RepairButton.transform })
                Assert.IsFalse(Overlap(note, Corners(r)), r.name + " under the pinned note");
        }

        [Test]
        public void TheSeedFold_KeepsTheSeedAndTwist_ButNoCodeButton()
        {
            var s = Garage();
            var fold = s.transform.GetComponentsInChildren<RectTransform>(true).First(r => r.name == "SeedFold");
            Assert.IsFalse(fold.GetComponentsInChildren<Button>(true).Any(), "the code left the Replay a seed fold");
            Assert.IsNotNull(fold.GetComponentInChildren<InputField>(true));
            Assert.IsTrue(fold.GetComponentsInChildren<Text>(true).Any(t => t.text.Contains("twist")));
            Assert.AreEqual(1, s.GetComponentsInChildren<Button>(true).Count(b => b.GetComponentInChildren<Text>() != null && b.GetComponentInChildren<Text>().text.Contains("CODE")));
        }

        [Test]
        public void TheGarage_HasABackKeyCapTopLeft()
        {
            var s = Garage();
            Assert.AreEqual("BACK", s.BackButton.GetComponentInChildren<Text>().text);
            var p = ((RectTransform)s.BackButton.transform).anchoredPosition;
            Assert.Less(p.x, -800); Assert.Greater(p.y, 440);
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
            Assert.IsNull(map.LegendText(NetsightScreen.LegendRow.Crew), "nothing on the map, no card");
            map.ShowLegend(NetsightScreen.LegendRow.Crew | NetsightScreen.LegendRow.Pod);
            Assert.AreEqual("CREW", map.LegendText(NetsightScreen.LegendRow.Crew));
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
        public void TheMapTitle_CarriesTheHudsWaveLine_AndNeverSaysOutOfFive()
        {
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1);
            r.Wave = 3; r.Phase = ExtractPhase.Waves;
            Assert.AreEqual("NETSIGHT  ·  " + HudText.WaveLine(r), NetsightView.Title(r), "the HUD hides its line while the map is open (S3 review M1)");
            StringAssert.StartsWith("NETSIGHT  ·  WAVE 3/4", NetsightView.Title(r));
            r.Wave = 0; Assert.AreEqual("NETSIGHT  ·  GET READY", NetsightView.Title(r));
            r.Wave = 5; r.Phase = ExtractPhase.Approach; StringAssert.Contains(PlayerWords.UplinkCaps, NetsightView.Title(r));
            for (int w = 0; w <= 5; w++) { r.Wave = w; foreach (ExtractPhase ph in System.Enum.GetValues(typeof(ExtractPhase))) { r.Phase = ph; StringAssert.DoesNotContain("/5", NetsightView.Title(r)); } }
        }

        // ---- the names sweep: one scan over every player string in Hardlight/Runtime (and the dev console's help)

        internal static readonly Regex OldWords = new Regex(@"(?i)netsight\s+hand|resume\s+code|replay\s+code|\b1\s+and\s+2\s+cast|\b1\s+to\s+3\b|<b>1</b>,\s*<b>2</b>");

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
        public void TheMapRoster_NamesTheBossJuggernaut()
        {
            var lit = new Regex("\"((?:[^\"\\\\]|\\\\.)*)\"");
            foreach (var rel in new[] { "Runtime/Ui/NetsightScreen.cs", "Runtime/NetsightView.cs" })
                foreach (var line in File.ReadAllLines(Path.Combine(Application.dataPath, "Hardlight", rel)))
                    foreach (Match m in lit.Matches(HardlightBandwidthGainTests.StripComment(line)))
                        Assert.IsFalse(HardlightHudLayoutTests.IsBadBoss(m.Groups[1].Value), rel + ": " + m.Groups[1].Value);
        }
    }
}
