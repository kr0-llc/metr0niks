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
    // the FPS monitor (hl.diag.overlay), the performance log with its consent line (hl.diag.log), Report a bug (BugReportPanel: the frame
    // is grabbed with this screen hidden, then the description form takes the card until SAVE or CANCEL) and Open logs folder.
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
        public Button Back { get; private set; }
        public readonly Button[] Cameras = new Button[CameraViews.Names.Length];
        /// GDD-D192: the two language chips (ENGLISH, ESPAÑOL), in Lang order.
        public readonly Button[] LangChips = new Button[2];
        // the DISPLAY page and the bug report form
        public Button DisplayTab { get; private set; }
        public Button GameTab { get; private set; }
        public Button VSync { get; private set; }
        public readonly Button[] Scales = new Button[Diag.DisplaySettings.Scales.Length];
        public readonly Button[] RenderDistances = new Button[Diag.DisplaySettings.Distances.Length];
        public readonly Button[] Shaders = new Button[LookProfile.ShaderNames.Length];
        public Button FpsMonitor { get; private set; }
        public Button PerfLog { get; private set; }
        public Button ReportBug { get; private set; }
        public Button OpenLogs { get; private set; }
        public InputField StatusPath => statusPath;
        public Button SaveReport { get; private set; }
        public Button CancelReport { get; private set; }
        public InputField Description { get; private set; }
        public enum Page { Game, Display, Report }
        public Page Shown { get; private set; }
        bool built;
        RectTransform gamePage, displayPage, reportPage;
        Diag.ShotBoxView shotView; Text statusHead, reportCount, reportLog; InputField statusPath; string shownStatus; Canvas canvas;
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
            var root = HlUi.Node(transform, "Settings");
            Shade = HlUi.Img(root, "Shade", null, SettingsModal.Dim, Vector2.zero, new Vector2(4000, 3000), Mid); Shade.raycastTarget = true;
            var card = HlUi.Img(root, "Card", HlUi.Panel, HlUi.Paper, new Vector2(0, 0), new Vector2(1300, 940), Mid).rectTransform;
            Card = card;
            LocBind.Bind(HlUi.Label(card, Loc.T("set.title"), 84, HlUi.Ink0, new Vector2(0, 390), new Vector2(1200, 100), TextAnchor.MiddleCenter, true), "set.title");

            gamePage = HlUi.Node(card, "Game"); displayPage = HlUi.Node(card, "Display"); reportPage = HlUi.Node(card, "Report");
            BuildDisplay(displayPage); BuildReport(reportPage);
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
            float y = 305;
            Row(card, "set.vsync", y); VSync = Chip(card, y, () => SetVSync(!Diag.DisplaySettings.VSync));
            y -= 72; Row(card, "set.scale", y);
            for (int i = 0; i < Scales.Length; i++) { int k = i; Scales[i] = HlUi.Button(card, Diag.DisplaySettings.ScaleNames[i], new Vector2(CtrlX + 95 + i * 204, y), new Vector2(190, 58), HlUi.Dark, () => SetScale(k), 28); }
            y -= 72; Row(card, "set.distance", y);
            for (int i = 0; i < RenderDistances.Length; i++) { int k = i; RenderDistances[i] = HlUi.Button(card, Diag.DisplaySettings.DistanceNames[i], new Vector2(CtrlX + 95 + i * 204, y), new Vector2(190, 58), HlUi.Dark, () => SetDistance(k), 28); }
            y -= 70; Row(card, "set.shader", y);
            for (int i = 0; i < Shaders.Length; i++) { int k = i; Shaders[i] = HlUi.Button(card, LookProfile.ShaderNames[i], new Vector2(CtrlX + 75 + i * 162, y), new Vector2(152, 56), HlUi.Dark, () => SetShader(k), 24); }
            LocBind.Bind(HlUi.Label(card, Loc.T("set.diag"), 40, HlUi.Ink0, new Vector2(0, y - 62), new Vector2(1200, 56), TextAnchor.MiddleCenter, true), "set.diag");
            y -= 118; Row(card, "set.fps", y); FpsMonitor = Chip(card, y, () => SetOverlay(!Diag.DiagSettings.Overlay));
            y -= 66; Row(card, "set.perflog", y); PerfLog = Chip(card, y, () => SetLog(!Diag.DiagSettings.Log));
            HlUi.Label(card, Diag.DiagSettings.LogConsent, 26, HlUi.Ink0, new Vector2(0, y - 60), new Vector2(1100, 66), TextAnchor.MiddleLeft);
            y -= 126;   // verifier F4: the saved path box sat on the GAME and BACK buttons
            ReportBug = HlUi.Button(card, Loc.T("set.reportbug"), new Vector2(-230, y), new Vector2(420, 72), HlUi.Dark, BeginReport, 34);
            OpenLogs = HlUi.Button(card, Loc.T("set.openlogs"), new Vector2(230, y), new Vector2(420, 72), HlUi.Dark, () => Diag.BugReportPanel.Instance?.OpenLogs(), 30);
            statusHead = HlUi.Label(card, "", 26, PInk.Pink, new Vector2(0, y - 54), new Vector2(1100, 40), TextAnchor.MiddleLeft);
            statusPath = HlUi.Field(card, "", new Vector2(0, y - 96), new Vector2(1100, 52), 24); statusPath.readOnly = true;   // selectable, to copy; never widens the card
            statusPath.gameObject.SetActive(false);
        }

        /// The paper card every page sits on.
        public RectTransform Card { get; private set; }
        public Diag.ShotBoxView ShotView => shotView;

        void BuildReport(Transform card)
        {
            // Every build (TDD-D44, kr0 2026-11-18): the frozen screenshot sits under the title with the one box the player drags, the text box
            // shrinks to make room, and one line says what is sent.
            const bool web = true;
            HlUi.Label(card, "REPORT A BUG", 56, PInk.Pink, new Vector2(0, web ? 395 : 300), new Vector2(1200, 80), TextAnchor.MiddleCenter, true);
            if (web) shotView = Diag.ShotBoxView.Create(card, new Vector2(0, 175), new Vector2(640, 360));
            HlUi.Label(card, web ? "What happened? Drag a box on the picture around it." : "What happened? What were you doing just before?", web ? 30 : 34, HlUi.Ink0, new Vector2(0, web ? -40 : 230), new Vector2(1100, 50), TextAnchor.MiddleLeft);
            Description = HlUi.Field(card, "Type it here", new Vector2(0, web ? -140 : 70), new Vector2(1100, web ? 120 : 250), 30);
            Description.lineType = InputField.LineType.MultiLineNewline; Description.characterLimit = Diag.BugReport.MaxDescription;
            { var t = Description.textComponent; t.alignment = TextAnchor.UpperLeft; t.horizontalOverflow = HorizontalWrapMode.Wrap; ((Text)Description.placeholder).alignment = TextAnchor.UpperLeft; }
            Description.onValueChanged.AddListener(v => { var b = Diag.BugReportPanel.Instance; if (b != null) { b.Description = v; reportCount.text = b.CountLine; } });
            reportCount = HlUi.Label(card, "", 26, HlUi.Ink0, new Vector2(0, web ? -225 : -80), new Vector2(1100, 40), TextAnchor.MiddleRight);
            HlUi.Label(card, Diag.BugReportPanel.SendLine, 22, HlUi.Ink0, new Vector2(0, web ? -270 : -135), new Vector2(1100, 40), TextAnchor.MiddleLeft);
            reportLog = HlUi.Label(card, "", 26, HlUi.Ink0, new Vector2(0, web ? -315 : -185), new Vector2(1100, 40), TextAnchor.MiddleLeft);
            SaveReport = HlUi.Button(card, web ? "SEND" : "SAVE", new Vector2(-230, -390), new Vector2(420, 90), PInk.Pink, () => { Diag.BugReportPanel.Instance?.Save(); SyncReport(); }, 44);
            CancelReport = HlUi.Button(card, "CANCEL", new Vector2(230, -390), new Vector2(420, 90), HlUi.Dark, () => { Diag.BugReportPanel.Instance?.Cancel(); SyncReport(); }, 44);
        }

        /// Shows one page: GAME (the play rows), DISPLAY (display and diagnostics) or the bug report form (no BACK and no tabs under it).
        public void ShowPage(Page p)
        {
            Shown = p;
            gamePage.gameObject.SetActive(p == Page.Game); displayPage.gameObject.SetActive(p == Page.Display); reportPage.gameObject.SetActive(p == Page.Report);
            DisplayTab.gameObject.SetActive(p == Page.Game); GameTab.gameObject.SetActive(p == Page.Display);
            if (Back != null) Back.gameObject.SetActive(p != Page.Report);
            var es = UnityEngine.EventSystems.EventSystem.current;
            if (es != null && built && gameObject.activeInHierarchy) es.SetSelectedGameObject(p == Page.Game ? Default : p == Page.Display ? VSync.gameObject : Description.gameObject);
        }

        void BeginReport() { var b = Diag.BugReportPanel.Instance; if (b != null) b.Begin(); }

        // The form follows BugReportPanel: open after the grab, closed after SAVE or CANCEL (back on DISPLAY, the status under the buttons).
        void SyncReport()
        {
            var b = Diag.BugReportPanel.Instance;
            bool open = b != null && b.Open;
            if (open && Shown != Page.Report) { FillReport(b); ShowPage(Page.Report); }
            else if (open && formShown != b.FormId) FillReport(b);   // Open() already showed the page (F2 or ?): the form still needs its text and picture
            if (open && shotView != null) reportLog.text = b.Status ?? "";   // web: Sending... or Not sent (text kept)
            else if (!open && Shown == Page.Report) ShowPage(Page.Display);
            string st = b != null ? b.Status : null;
            if (!ReferenceEquals(st, shownStatus))
            {
                shownStatus = st;
                statusHead.text = b != null ? b.StatusHead : "";
                string path = b != null ? b.StatusPath : "";
                statusPath.gameObject.SetActive(path.Length > 0); statusPath.SetTextWithoutNotify(path);
            }
        }

        int formShown = -1;
        // The form's text and the frozen screenshot (web) for the report BugReportPanel just opened.
        void FillReport(Diag.BugReportPanel b)
        {
            formShown = b.FormId;
            Description.SetTextWithoutNotify(b.Description); reportCount.text = b.CountLine; reportLog.text = Diag.BugReportPanel.LogLine;
            if (shotView != null)
            {
                shotView.Show(b.ShotTexture, b.Box);
                if (Hardlight.Web.HlWeb.Enabled)   // evidence for the browser check: what the form was laid out on
                    Debug.Log($"[Hardlight] feedback form: screen {Screen.width}x{Screen.height}, canvas {((RectTransform)transform).rect.size}, scale {(canvas != null ? canvas.scaleFactor : 0f):0.###}, card {Card.rect.size}, shot {(b.ShotTexture != null ? b.ShotTexture.width + "x" + b.ShotTexture.height : "none")}");
            }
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
            Refresh();
            var bp = Diag.BugReportPanel.Instance;
            if (bp != null && bp.Open) FillReport(bp);   // F2 or ?: the page opens straight on the form, with its picture
            ShowPage(bp != null && bp.Open ? Page.Report : Page.Game);
            var es = UnityEngine.EventSystems.EventSystem.current;
            if (es != null) es.SetSelectedGameObject(Default);
        }

        public void Close()
        {
            if (game != null) game.SaveSettings();
            bool was = gameObject.activeSelf;
            gameObject.SetActive(false);
            if (was) Closed?.Invoke();
        }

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
            HlUi.SetText(Invert, OnOff(game.InvertY)); HlUi.SetText(Tips, OnOff(TipSettings.Show)); HlUi.SetText(Reduced, OnOff(FeelSettings.Reduced));
            HlUi.SetText(VSync, OnOff(Diag.DisplaySettings.VSync)); HlUi.SetText(FpsMonitor, OnOff(Diag.DiagSettings.Overlay)); HlUi.SetText(PerfLog, OnOff(Diag.DiagSettings.Log));
            int sc = Diag.DisplaySettings.ScaleIndex(Diag.DisplaySettings.RenderScale);
            for (int i = 0; i < Scales.Length; i++) Scales[i].GetComponent<Image>().color = i == sc ? PInk.Pink : HlUi.Dark;
            int dc = Diag.DisplaySettings.DistanceIndex(Diag.DisplaySettings.RenderDistance);
            for (int i = 0; i < RenderDistances.Length; i++) RenderDistances[i].GetComponent<Image>().color = i == dc ? PInk.Pink : HlUi.Dark;
            for (int i = 0; i < Shaders.Length; i++) Shaders[i].GetComponent<Image>().color = i == (int)LookProfile.Shader ? PInk.Pink : HlUi.Dark;
            filling = false;
        }

        void OnEnable() { OnLang(); }   // the switch itself reaches it through Loc.Follow (set at build)
        void OnLang() { if (built) Refresh(); }   // the static words follow through LocBind; the chips and values re-read here

        bool shownReduced;
        void Update()
        {
            if (shownReduced != FeelSettings.Reduced) { shownReduced = FeelSettings.Reduced; Refresh(); }
            if (canvas == null) canvas = GetComponent<Canvas>();
            bool show = !Diag.BugReportPanel.Capturing;   // the bug report's screenshot is taken without this screen
            if (canvas.enabled != show) canvas.enabled = show;
            SyncReport();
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
        public void SetVSync(bool on) { Diag.DisplaySettings.VSync = on; Refresh(); }
        /// The shader look (LookProfile.Shader): applied at once, kept on this device.
        public void SetShader(int i) { LookProfile.SetShader((ShaderLook)Mathf.Clamp(i, 0, Shaders.Length - 1)); PlayerPrefs.SetInt(LookProfile.ShaderKey, (int)LookProfile.Shader); Refresh(); }
        public void SetScale(int i) { Diag.DisplaySettings.RenderScale = Diag.DisplaySettings.Scales[Mathf.Clamp(i, 0, Scales.Length - 1)]; Refresh(); }
        public void SetDistance(int i) { Diag.DisplaySettings.RenderDistance = Diag.DisplaySettings.Distances[Mathf.Clamp(i, 0, RenderDistances.Length - 1)]; Refresh(); }
        public void SetOverlay(bool on) { Diag.DiagSettings.Overlay = on; Refresh(); }
        public void SetLog(bool on) { Diag.DiagSettings.Log = on; Refresh(); }

        /// Every label on the screen, for the "no 0.110" check.
        public IEnumerable<string> Labels() { foreach (var t in GetComponentsInChildren<Text>(true)) yield return t.text; }
    }
}
