using System.Collections.Generic;
using Hardlight.Runtime.Dressing;
using Hardlight.Runtime.Feel;
using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Ui
{
    // Settings in ink (ASSET-060 settings B, kr0 2026-11-03 "a and b for now"): one uGUI screen for the title and the pause, in place of
    // the old IMGUI drawer. Rows: camera view (four chips), master, music and effects volume (0 to 100%), mouse (30% to 300% of the
    // default), invert Y, show tips, reduced effects (the same switch as F8). Values read as percents or words. Every change writes its
    // PlayerPrefs key at once; Esc (HlGame) and BACK close it and flush. In a raid the pause keeps SettingsModal's dim and HUD rules.
    // A second page, DISPLAY (merge of main, Mac performance plan kr0 2026-11-15, f1035ff5): VSync (hl.vsync), render scale (hl.renderScale),
    // the FPS monitor (hl.diag.overlay), the performance log with its consent line (hl.diag.log), Report a bug (the shared feedback modal,
    // FeedbackModal: the frame is grabbed with this screen hidden, then the modal opens over it) and Open logs folder.
    public sealed class SettingsScreen : MonoBehaviour
    {
        HlGame game;
        public bool IsOpen => gameObject.activeSelf;
        public Image Shade { get; private set; }
        public Slider Master { get; private set; }
        public Slider MusicVol { get; private set; }
        public Slider EffectsVol { get; private set; }
        public Slider Mouse { get; private set; }
        public Button Invert { get; private set; }
        public Button Tips { get; private set; }
        public Button Reduced { get; private set; }
        /// GDD-D253: the Radar chip on the DISPLAY page.
        public Button Radar { get; private set; }
        /// kr0 2026-12-03: the Colour vision chips on the DISPLAY page (OFF, PROTANOPIA, DEUTERANOPIA, TRITANOPIA), in ColorVision.Mode order.
        public readonly Button[] ColourModes = new Button[4];
        /// kr0 2026-12-06: the Shader dropdown on the DISPLAY page: the button names the look on; it opens a list of every look (LookProfile.Menu).
        public Button ShaderPick { get; private set; }
        /// The dropdown's entries, in LookProfile.Menu order (the shipped looks file, Sandbox slice 5), and the panel that holds them (shut until ShaderPick
        /// is clicked). Sized in Build, never in a field initialiser: the list is data read at runtime (LookProfile.LoadShipped), not in a constructor.
        public Button[] Shaders { get; private set; } = new Button[0];
        public GameObject ShaderList { get; private set; }
        /// kr0 2026-12-07: the look profiles in the Shader list (LookProfile.Builtins, then the saved slots), SAVE CURRENT and CLEAR.
        public Button[] Profiles { get; private set; } = new Button[0];
        public Button SaveLook { get; private set; }
        public Button ClearLook { get; private set; }
        public Button Back { get; private set; }
        public readonly Button[] Cameras = new Button[CameraViews.Names.Length];
        /// GDD-D192: the two language chips (ENGLISH, ESPAÑOL), in Lang order.
        public readonly Button[] LangChips = new Button[2];
        // the DISPLAY page
        public Button DisplayTab { get; private set; }
        public Button GameTab { get; private set; }
        public Button VSync { get; private set; }
        public readonly Button[] Scales = new Button[Diag.DisplaySettings.Scales.Length];
        public readonly Button[] RenderDistances = new Button[Diag.DisplaySettings.Distances.Length];
        public Button FpsMonitor { get; private set; }
        public Button PerfLog { get; private set; }
        public Button ReportBug { get; private set; }
        public Button OpenLogs { get; private set; }
        public enum Page { Game, Display }
        public Page Shown { get; private set; }
        bool built;
        RectTransform gamePage, displayPage;
        Canvas canvas;
        Text masterV, musicV, effectsV, mouseV;
        bool filling;
        public System.Action Closed;          // the screen that opened it takes the focus back
        public GameObject Default => Cameras[0].gameObject;

        public const int MouseMin = 30, MouseMax = 300;   // percent of HlGame.MouseDefault

        public static SettingsScreen Create(HlGame g)
        {
            var c = HlUi.Canvas("HlSettings", 45); if (g != null) c.transform.SetParent(g.transform, false);
            var s = c.gameObject.AddComponent<SettingsScreen>(); s.game = g; s.Build(); s.gameObject.SetActive(false); return s;
        }

        static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);
        const float LabelX = -420f, CtrlX = -200f;

        void Build()
        {
            LookProfile.LoadShipped();   // once per run; a missing or bad file keeps the code table (the Shader row's first label reads Menu)
            var root = HlUi.Node(transform, "Settings");
            Shade = HlUi.Img(root, "Shade", null, SettingsModal.Dim, Vector2.zero, new Vector2(4000, 3000), Mid); Shade.raycastTarget = true;
            var card = HlUi.Img(root, "Card", HlUi.Panel, HlUi.Paper, new Vector2(0, 0), new Vector2(1300, 940), Mid).rectTransform;
            Card = card;
            LocBind.Bind(HlUi.Label(card, Loc.T("set.title"), 84, HlUi.Ink0, new Vector2(0, 390), new Vector2(1200, 100), TextAnchor.MiddleCenter, true), "set.title");

            gamePage = HlUi.Node(card, "Game"); displayPage = HlUi.Node(card, "Display");
            BuildDisplay(displayPage);
            DisplayTab = LocBind.Bind(HlUi.Button(card, Loc.T("set.display"), new Vector2(430, -390), new Vector2(300, 80), HlUi.Dark, () => ShowPage(Page.Display), 34), "set.display");
            GameTab = LocBind.Bind(HlUi.Button(card, Loc.T("set.game"), new Vector2(-430, -390), new Vector2(300, 80), HlUi.Dark, () => ShowPage(Page.Game), 34), "set.game");
            var frame = card; card = gamePage;
            float y = 300;
            Row(card, "set.language", y);   // GDD-D192: English or Spanish, live
            for (int i = 0; i < LangChips.Length; i++) { var l = (Lang)i; LangChips[i] = HlUi.Button(card, Loc.Native(l), new Vector2(CtrlX + 95 + i * 204, y), new Vector2(190, 60), HlUi.Dark, () => SetLanguage(l), 28); }
            y -= 76; Row(card, "set.camera", y);
            for (int i = 0; i < Cameras.Length; i++) { int k = i; Cameras[i] = HlUi.Button(card, Loc.T("set.cam" + i), new Vector2(CtrlX + 95 + i * 204, y), new Vector2(190, 60), HlUi.Dark, () => SetCamera(k), 28); }
            y -= 72; Row(card, "set.master", y); Master = HlUi.Slider(card, new Vector2(140, y), 680, 0, 100, v => SetMaster((int)v)); masterV = Value(card, y);
            y -= 68; Row(card, "set.music", y); MusicVol = HlUi.Slider(card, new Vector2(140, y), 680, 0, 100, v => SetMusic((int)v)); musicV = Value(card, y);
            y -= 68; Row(card, "set.effects", y); EffectsVol = HlUi.Slider(card, new Vector2(140, y), 680, 0, 100, v => SetEffects((int)v)); effectsV = Value(card, y);
            y -= 68; Row(card, "set.mouse", y); Mouse = HlUi.Slider(card, new Vector2(140, y), 680, MouseMin, MouseMax, v => SetMouse((int)v)); mouseV = Value(card, y);
            y -= 72; Row(card, "set.invert", y); Invert = Chip(card, y, () => SetInvert(!game.InvertY));
            y -= 68; Row(card, "set.tips", y); Tips = Chip(card, y, () => SetTips(!TipSettings.Show));
            y -= 68; Row(card, "set.reduced", y); Reduced = Chip(card, y, () => SetReduced(!FeelSettings.Reduced));
            LocBind.Bind(HlUi.Label(card, Loc.T("set.f8"), 26, HlUi.Ink0, new Vector2(240, y), new Vector2(400, 40), TextAnchor.MiddleLeft), "set.f8");
            Back = LocBind.Bind(HlUi.Button(frame, Loc.T("set.back"), new Vector2(0, -390), new Vector2(420, 90), PInk.Pink, Close, 44), "set.back");
            ShowPage(Page.Game); if (!built) Loc.Follow(this, OnLang); built = true;
        }

        void BuildDisplay(Transform card)
        {
            // Rows step 60 (not 70) since the Shader row came in (kr0 2026-12-06), so the log buttons stay clear of the GAME tab.
            float y = 305;
            Row(card, "set.vsync", y); VSync = Chip(card, y, () => SetVSync(!Diag.DisplaySettings.VSync));
            y -= 60; Row(card, "set.scale", y);
            for (int i = 0; i < Scales.Length; i++) { int k = i; Scales[i] = HlUi.Button(card, Diag.DisplaySettings.ScaleNames[i], new Vector2(CtrlX + 95 + i * 204, y), new Vector2(190, 54), HlUi.Dark, () => SetScale(k), 28); }
            y -= 60; Row(card, "set.distance", y);
            for (int i = 0; i < RenderDistances.Length; i++) { int k = i; RenderDistances[i] = HlUi.Button(card, Diag.DisplaySettings.DistanceNames[i], new Vector2(CtrlX + 95 + i * 204, y), new Vector2(190, 54), HlUi.Dark, () => SetDistance(k), 28); }
            y -= 60; Row(card, "set.radar", y); Radar = Chip(card, y, () => SetRadar(!RadarSettings.On));   // GDD-D253: the minimap radar on or off (the Game page is full to the tabs)
            y -= 60; Row(card, "set.colourvision", y);   // kr0 2026-12-03: the colourblind palette (ColorVision), four chips
            for (int i = 0; i < ColourModes.Length; i++) { int k = i; ColourModes[i] = HlUi.Button(card, ColorVision.ChipNames[i], new Vector2(CtrlX + 95 + i * 204, y), new Vector2(190, 54), HlUi.Dark, () => SetColourMode(k), 24); }
            y -= 60; Row(card, "set.shader", y);   // kr0 2026-12-06: FLAT (default) or FLAT KIT (the Flat Kit asset, soft cel without the pack), live
            ShaderPick = HlUi.Button(card, Loc.T(LookProfile.MenuKey(LookProfile.DefaultMenuIndex)), new Vector2(CtrlX + 197, y), new Vector2(394, 54), HlUi.Dark, ToggleShaderList, 28);
            LocBind.Bind(HlUi.Label(card, Loc.T("set.diag"), 40, HlUi.Ink0, new Vector2(0, y - 62), new Vector2(1200, 56), TextAnchor.MiddleCenter, true), "set.diag");
            y -= 122; Row(card, "set.fps", y); FpsMonitor = Chip(card, y, () => SetOverlay(!Diag.DiagSettings.Overlay));
            y -= 64; Row(card, "set.perflog", y); PerfLog = Chip(card, y, () => SetLog(!Diag.DiagSettings.Log));
            HlUi.Label(card, Diag.DiagSettings.LogConsent, 26, HlUi.Ink0, new Vector2(0, y - 60), new Vector2(1100, 66), TextAnchor.MiddleLeft);
            y -= 128;   // verifier F4: the saved path box sat on the GAME and BACK buttons
            ReportBug = HlUi.Button(card, Loc.T("set.reportbug"), new Vector2(-230, y), new Vector2(420, 72), HlUi.Dark, Metr0niks.Feedback.FeedbackModal.Begin, 34);
            OpenLogs = HlUi.Button(card, Loc.T("set.openlogs"), new Vector2(230, y), new Vector2(420, 72), HlUi.Dark, Diag.BugReport.OpenLogsFolder, 30);
            BuildShaderList(card);   // last, so the open list draws over every row
        }

        // The dropdown's list: a paper sheet with an ink edge over the page (it eats clicks around it), the looks in two columns, and under them
        // PROFILES (kr0 2026-12-07: "i also want multiple profiles for looks"): the built-in looks, the saved slots, SAVE CURRENT and CLEAR.
        public const float ProfilesDrop = 150f;   // the looks block sits this much higher to make room for the profiles under it
        // The dropdown is built from LookProfile.Menu, which the Sandbox Look tab can change in a run (UseShipped): Update rebuilds the sheet when ShippedStamp moves,
        // so a button never picks a look other than its label (reviewer 2026-12-09, must-fix 2).
        int shownStamp = -1;
        /// Rebuilds the Shader sheet when the shipped list changed since it was built (Update and Open call it; the tests too).
        public void SyncShipped() { if (shownStamp != LookProfile.ShippedStamp && displayPage != null) RebuildShaderList(); }
        void RebuildShaderList()
        {
            bool open = ShaderList != null && ShaderList.activeSelf;
            if (ShaderList != null) { ShaderList.SetActive(false); if (Application.isPlaying) Destroy(ShaderList); else DestroyImmediate(ShaderList); }
            BuildShaderList(displayPage);
            if (open) ShaderList.SetActive(true);
            Refresh();
        }

        void BuildShaderList(Transform card)
        {
            LookProfile.LoadShipped();   // once per run; a missing or bad file keeps the code table
            shownStamp = LookProfile.ShippedStamp;
            Shaders = new Button[LookProfile.Menu.Length];
            Profiles = new Button[LookProfile.ProfileCount];
            var shade = HlUi.Img(card, "Shader list", HlUi.Panel, new Color(0.04f, 0.04f, 0.06f, 0.55f), Vector2.zero, new Vector2(1300, 940), Mid);
            shade.raycastTarget = true; ShaderList = shade.gameObject;
            var close = shade.gameObject.AddComponent<Button>(); close.transition = Selectable.Transition.None; close.onClick.AddListener(CloseShaderList);
            int rows = (Shaders.Length + 1) / 2;
            var sheet = HlUi.Img(shade.rectTransform, "Sheet", HlUi.Panel, HlUi.Paper, new Vector2(0, 0), new Vector2(900, 150 + rows * 70 + 2 * ProfilesDrop), Mid);
            sheet.raycastTarget = true;
            LocBind.Bind(HlUi.Label(sheet.rectTransform, Loc.T("set.shader"), 40, HlUi.Ink0, new Vector2(0, (rows * 70) / 2f + 30 + ProfilesDrop), new Vector2(860, 56), TextAnchor.MiddleCenter, true), "set.shader");
            for (int i = 0; i < Shaders.Length; i++)
            {
                int k = i; float x = i % 2 == 0 ? -215 : 215, yy = (rows - 1) * 35f - (i / 2) * 70f - 20f + ProfilesDrop;
                string key = LookProfile.MenuKey(i);
                Shaders[i] = LocBind.Bind(HlUi.Button(sheet.rectTransform, Loc.T(key), new Vector2(x, yy), new Vector2(410, 58), HlUi.Dark, () => { SetShader(k); CloseShaderList(); }, 26), key);
            }
            float py = (rows - 1) * 35f - (rows - 1) * 70f - 20f + ProfilesDrop - 85f;   // under the last row of looks
            LocBind.Bind(HlUi.Label(sheet.rectTransform, Loc.T("set.profiles"), 36, HlUi.Ink0, new Vector2(0, py), new Vector2(860, 50), TextAnchor.MiddleCenter, true), "set.profiles");
            for (int i = 0; i < Profiles.Length; i++)
            {
                int k = i; float x = (i % 3 - 1) * 290f, yy = py - 65f - (i / 3) * 66f;
                Profiles[i] = HlUi.Button(sheet.rectTransform, ProfileWord(i), new Vector2(x, yy), new Vector2(276, 56), HlUi.Dark, () => { SetProfile(k); CloseShaderList(); }, 24);
            }
            float by = py - 65f - 2 * 66f - 14f;
            SaveLook = LocBind.Bind(HlUi.Button(sheet.rectTransform, Loc.T("set.savelook"), new Vector2(-215, by), new Vector2(410, 58), PInk.Pink, SaveCurrentLook, 26), "set.savelook");
            ClearLook = LocBind.Bind(HlUi.Button(sheet.rectTransform, Loc.T("set.clearlook"), new Vector2(215, by), new Vector2(410, 58), HlUi.Dark, ClearActiveSlot, 26), "set.clearlook");
            ShaderList.SetActive(false);
        }

        /// A profile button's words: a built-in's name, a saved slot's "My look n", or "Empty slot".
        public static string ProfileWord(int id)
        {
            if (!LookProfile.IsSlot(id)) return Loc.T("set.prof" + id);
            int n = id - LookProfile.Builtins.Length;
            return LookProfile.SlotSet(n, out _) ? Loc.T("set.myslot") + " " + (n + 1) : Loc.T("set.slotempty");
        }
        public void ToggleShaderList() { if (ShaderList != null) { ShaderList.SetActive(!ShaderList.activeSelf); Refresh(); } }
        public void CloseShaderList() { if (ShaderList != null) ShaderList.SetActive(false); }

        /// The paper card every page sits on.
        public RectTransform Card { get; private set; }

        /// Shows one page: GAME (the play rows) or DISPLAY (display and diagnostics).
        public void ShowPage(Page p)
        {
            CloseShaderList();
            Shown = p;
            gamePage.gameObject.SetActive(p == Page.Game); displayPage.gameObject.SetActive(p == Page.Display);
            DisplayTab.gameObject.SetActive(p == Page.Game); GameTab.gameObject.SetActive(p == Page.Display);
            var es = UnityEngine.EventSystems.EventSystem.current;
            if (es != null && built && gameObject.activeInHierarchy) es.SetSelectedGameObject(p == Page.Game ? Default : VSync.gameObject);
        }

        static void Row(Transform card, string key, float y) => LocBind.Bind(HlUi.Label(card, Loc.T(key), 38, HlUi.Ink0, new Vector2(LabelX, y), new Vector2(380, 60), TextAnchor.MiddleLeft), key);
        static Text Value(Transform card, float y) => HlUi.Label(card, "", 36, HlUi.Ink0, new Vector2(560, y), new Vector2(150, 60), TextAnchor.MiddleRight, true);
        static Button Chip(Transform card, float y, System.Action click) => HlUi.Button(card, Loc.T("set.off"), new Vector2(CtrlX + 95, y), new Vector2(190, 64), HlUi.Dark, click, 30);

        // ---- the words on the rows

        public static string Percent(int pct) => Mathf.Clamp(pct, 0, 999) + "%";
        public static string MusicWord(int pct) => pct <= 0 ? Loc.T("set.off") : Percent(pct);
        public static string OnOff(bool on) => Loc.T(on ? "set.on" : "set.off");
        public static int ToPercent(float v01) => Mathf.RoundToInt(Mathf.Clamp01(v01) * 100f);
        public static int MousePercent(float sens) => Mathf.Clamp(Mathf.RoundToInt(sens / HlGame.MouseDefault * 100f), MouseMin, MouseMax);

        // ---- open and close

        public void Open(bool netLive)
        {
            gameObject.SetActive(true);
            Shade.color = SettingsModal.DimFor(netLive);
            SyncShipped();
            Refresh();
            ShowPage(Page.Game);
            var es = UnityEngine.EventSystems.EventSystem.current;
            if (es != null) es.SetSelectedGameObject(Default);
        }

        public void Close()
        {
            CloseShaderList();
            if (game != null) game.SaveSettings();
            bool was = gameObject.activeSelf;
            gameObject.SetActive(false);
            if (was) Closed?.Invoke();
        }

        /// An ON/OFF chip: pink when on, dark when off, like the other choices (QA 2026-12-02: both states looked the same).
        static void Toggle(Button b, bool on) { HlUi.SetText(b, OnOff(on)); b.GetComponent<Image>().color = on ? PInk.Pink : HlUi.Dark; }

        /// Reads every value back from the game and the switches (F8 can flip reduced effects while this is open).
        public void Refresh()
        {
            if (game == null) return;
            filling = true;
            int cam = Mathf.Clamp(game.CameraIndex, 0, Cameras.Length - 1);
            for (int i = 0; i < Cameras.Length; i++) { Cameras[i].GetComponent<Image>().color = i == cam ? PInk.Pink : HlUi.Dark; HlUi.SetText(Cameras[i], Loc.T("set.cam" + i)); }
            for (int i = 0; i < LangChips.Length; i++) LangChips[i].GetComponent<Image>().color = i == (int)Loc.Current ? PInk.Pink : HlUi.Dark;
            Master.SetValueWithoutNotify(ToPercent(game.Volume)); masterV.text = Percent(ToPercent(game.Volume));
            MusicVol.SetValueWithoutNotify(ToPercent(game.Music)); musicV.text = MusicWord(ToPercent(game.Music));
            EffectsVol.SetValueWithoutNotify(ToPercent(game.Effects)); effectsV.text = Percent(ToPercent(game.Effects));
            Mouse.SetValueWithoutNotify(MousePercent(game.MouseSensitivity)); mouseV.text = Percent(MousePercent(game.MouseSensitivity));
            Toggle(Invert, game.InvertY); Toggle(Tips, TipSettings.Show); Toggle(Reduced, FeelSettings.Reduced);
            Toggle(Radar, RadarSettings.On);
            for (int i = 0; i < ColourModes.Length; i++) ColourModes[i].GetComponent<Image>().color = i == (int)ColorVision.Mode ? PInk.Pink : HlUi.Dark;
            int sh = LookProfile.MenuIndex;
            if (ShaderPick != null) HlUi.SetText(ShaderPick, Loc.T(LookProfile.MenuKey(sh)));
            for (int i = 0; i < Shaders.Length; i++) Shaders[i].GetComponent<Image>().color = i == sh ? PInk.Pink : HlUi.Dark;
            int prof = LookProfile.ActiveProfile;
            for (int i = 0; i < Profiles.Length; i++) { if (Profiles[i] == null) continue; HlUi.SetText(Profiles[i], ProfileWord(i)); Profiles[i].GetComponent<Image>().color = i == prof ? PInk.Pink : HlUi.Dark; }
            if (ClearLook != null) ClearLook.interactable = LookProfile.IsSlot(prof);
            Toggle(VSync, Diag.DisplaySettings.VSync); Toggle(FpsMonitor, Diag.DiagSettings.Overlay); Toggle(PerfLog, Diag.DiagSettings.Log);
            int sc = Diag.DisplaySettings.ScaleIndex(Diag.DisplaySettings.RenderScale);
            for (int i = 0; i < Scales.Length; i++) Scales[i].GetComponent<Image>().color = i == sc ? PInk.Pink : HlUi.Dark;
            int dc = Diag.DisplaySettings.DistanceIndex(Diag.DisplaySettings.RenderDistance);
            for (int i = 0; i < RenderDistances.Length; i++) RenderDistances[i].GetComponent<Image>().color = i == dc ? PInk.Pink : HlUi.Dark;
            filling = false;
        }

        void OnEnable() { OnLang(); }   // the switch itself reaches it through Loc.Follow (set at build)
        void OnLang() { if (built) Refresh(); }   // the static words follow through LocBind; the chips and values re-read here

        bool shownReduced;
        void Update()
        {
            SyncShipped();
            if (shownReduced != FeelSettings.Reduced) { shownReduced = FeelSettings.Reduced; Refresh(); }
            if (canvas == null) canvas = GetComponent<Canvas>();
            bool show = !Metr0niks.Feedback.FeedbackModal.Capturing;   // the feedback screenshot is taken without this screen
            if (canvas.enabled != show) canvas.enabled = show;
        }

        // ---- each row writes its key at once (flushed on close)

        /// GDD-D192: the Language chip. Every open screen re-reads its words in Loc.Changed; the choice is kept on this device.
        public void SetLanguage(Lang l) { LangSettings.Choose(l); Refresh(); }
        public void SetCamera(int i) { game.CameraIndex = Mathf.Clamp(i, 0, Cameras.Length - 1); CameraViews.Save(game.CameraIndex); Refresh(); }
        public void SetMaster(int pct) { if (filling) return; game.Volume = Mathf.Clamp(pct, 0, 100) / 100f; PlayerPrefs.SetFloat(HlGame.VolumeKey, game.Volume); Refresh(); }
        public void SetMusic(int pct) { if (filling) return; game.Music = Mathf.Clamp(pct, 0, 100) / 100f; PlayerPrefs.SetFloat(HlMusic.Key, game.Music); Refresh(); }
        public void SetEffects(int pct) { if (filling) return; game.Effects = Mathf.Clamp(pct, 0, 100) / 100f; PlayerPrefs.SetFloat(HlGame.EffectsKey, game.Effects); Refresh(); }
        public void SetMouse(int pct) { if (filling) return; game.MouseSensitivity = HlGame.MouseDefault * Mathf.Clamp(pct, MouseMin, MouseMax) / 100f; PlayerPrefs.SetFloat(HlGame.MouseKey, game.MouseSensitivity); Refresh(); }
        public void SetInvert(bool on) { game.InvertY = on; PlayerPrefs.SetInt(HlGame.InvertKey, on ? 1 : 0); Refresh(); }
        public void SetTips(bool on) { TipSettings.Show = on; Refresh(); }
        public void SetReduced(bool on) { FeelSettings.Reduced = on; PlayerPrefs.SetInt(FeelSettings.Key, on ? 1 : 0); Refresh(); }
        // DISPLAY: each switch is main's own setting (it writes its key and applies at once)
        public void SetRadar(bool on) { RadarSettings.On = on; Refresh(); }   // GDD-D253
        public void SetColourMode(int i) { ColorVision.Mode = (ColorVision.Kind)Mathf.Clamp(i, 0, ColourModes.Length - 1); Refresh(); }   // kept on this device; views read it as they build
        public void SetShader(int i) { LookProfile.PickMenu(Mathf.Clamp(i, 0, Shaders.Length - 1)); Refresh(); }   // saved on this device, applies at once (LookProfile.Changed)
        /// kr0 2026-12-07: a look profile (the whole set at once; an empty slot does nothing), SAVE CURRENT into the active or first free slot, CLEAR the active slot.
        public void SetProfile(int id) { LookProfile.PickProfile(Mathf.Clamp(id, 0, Profiles.Length - 1)); Refresh(); }
        public void SaveCurrentLook() { LookProfile.SaveSlot(LookProfile.SaveTarget()); Refresh(); }
        public void ClearActiveSlot() { int a = LookProfile.ActiveProfile; if (LookProfile.IsSlot(a)) LookProfile.ClearSlot(a - LookProfile.Builtins.Length); Refresh(); }
        public void SetVSync(bool on) { Diag.DisplaySettings.VSync = on; Refresh(); }
        public void SetScale(int i) { Diag.DisplaySettings.RenderScale = Diag.DisplaySettings.Scales[Mathf.Clamp(i, 0, Scales.Length - 1)]; Refresh(); }
        public void SetDistance(int i) { Diag.DisplaySettings.RenderDistance = Diag.DisplaySettings.Distances[Mathf.Clamp(i, 0, RenderDistances.Length - 1)]; Refresh(); }
        public void SetOverlay(bool on) { Diag.DiagSettings.Overlay = on; Refresh(); }
        public void SetLog(bool on) { Diag.DiagSettings.Log = on; Refresh(); }

        /// Every label on the screen, for the "no 0.110" check.
        public IEnumerable<string> Labels() { foreach (var t in GetComponentsInChildren<Text>(true)) yield return t.text; }
    }
}
