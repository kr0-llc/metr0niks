using Hardlight.Runtime;
using Hardlight.Runtime.Diag;
using Hardlight.Sim;
using Hardlight.Web;
using UnityEngine;

namespace Hardlight.Lab
{
    // Feedback from the Lab through the web build's intake (Lab redesign L5, TDD-D44, D48): the game's own BugReportPanel takes the screenshot on
    // F2 and posts text, box and screenshot to /api/feedback with surface "lab" plus a "lab" object (what the Lab was doing). The Lab has no
    // HlGame, so there is no ink Settings form: this draws the same form in the Lab's IMGUI over the panel's state (BugReportPanel.OwnForm).
    // With no base URL the form says where to set one rather than failing quietly. While it is open the raid pauses and the mech holds still.
    public sealed class LabFeedback : MonoBehaviour
    {
        public LabPanel Panel;
        public BugReportPanel Report { get; private set; }
        public const string SurfaceId = "lab";
        public const string NoUrlLine = "No feedback address is set, so nothing can be sent. Set the environment variable HL_FEEDBACK_URL (for example http://kr0-linux:8080) before starting Unity, or type it below. Until then Save zip keeps the report as a file.";

        bool wasOpen, pausedByUs, prevPaused; string urlField; Vector2 dragFrom; bool dragging;

        void Awake()
        {
            HlWeb.Surface = SurfaceId;
            BugReportPanel.OwnForm = true; BugReportPanel.LabJson = Json; FeedbackHotkey.ExtraFocus = () => GUIUtility.keyboardControl != 0;
            Report = GetComponent<BugReportPanel>(); if (Report == null) Report = gameObject.AddComponent<BugReportPanel>();
            urlField = HlWeb.BaseUrl;
        }

        void OnDestroy()
        {
            if (BugReportPanel.LabJson == (System.Func<string>)Json) { BugReportPanel.OwnForm = false; BugReportPanel.LabJson = null; }
            HlWeb.Surface = null; FeedbackHotkey.ExtraFocus = null;
            if (Panel != null) Panel.Modal = false;
        }

        void Update()
        {
            if (Report == null || Panel == null) return;
            bool open = Report.Open || Report.Holding;
            if (open == wasOpen) return;
            wasOpen = open; Panel.Modal = open;
            var run = HlRunner.Instance;
            if (open) { if (run != null) { prevPaused = run.Paused; run.Paused = true; pausedByUs = true; } }
            else if (pausedByUs) { if (run != null) run.Paused = prevPaused; pausedByUs = false; }
        }

        // ---- the context (the "lab" object of the post)
        string Json() => Json(Panel.Session, Panel.Mode, Panel.Possess != null && Panel.Possess.Body != null ? LabPossess.KindName(Panel.Possess.Body) : null,
                              Panel.CombatOn, Panel.Spawner, HlRunner.Instance != null ? HlRunner.Instance.Raid : null);

        public static string Json(LabSession s, LabMode mode, string possessing, bool combat, LabSpawner sp, Raid raid)
        {
            var j = new HlJson().Obj();
            j.Prop("mode", mode == LabMode.Arena ? "arena" : "tuning").Prop("preset", s.PresetName ?? "").Prop("rulesHash", s.RulesHash());
            j.Prop("district", s.Arena ? "arena" : "undercity").Prop("level", s.Level).Prop("god", s.God).Prop("combat", combat);
            j.Key("possessing"); if (string.IsNullOrEmpty(possessing)) j.Raw("null"); else j.Str(possessing);
            j.Key("changed").Arr();
            foreach (var k in s.ChangedKnobs()) j.Obj().Prop("key", k.Key).Prop("value", s.Get(k), 4).Prop("default", k.Default, 4).Prop("live", k.Live).EndObj();
            j.EndArr();
            j.Key("spawned").Obj().Prop("total", sp.Total).Key("units").Obj();
            for (int i = 0; i < LabSpawner.Units.Length; i++) if (sp.ByUnit[i] > 0) j.Prop(LabSpawner.Name(LabSpawner.Units[i]), sp.ByUnit[i]);
            j.EndObj().EndObj();
            if (raid != null)
            {
                int alive = 0; foreach (var e in raid.Enemies) if (e.Alive && e.Kind != EnemyKind.Part) alive++;
                j.Prop("alive", alive).Prop("tick", raid.Tick).Prop("raidSeed", raid.Seed);
                if (raid.Mechs.Count > 0) j.Key("mech").Obj().Prop("x", raid.Mechs[0].X, 1).Prop("z", raid.Mechs[0].Z, 1).EndObj();
            }
            return j.EndObj().ToString();
        }

        // ---- the form
        void OnGUI()
        {
            if (Report == null || BugReportPanel.Capturing || !(Report.Open || Report.Holding)) return;
            LabUi.Begin(out float w, out float h);
            if (!Report.Open) { var t = new Rect(w / 2 - 200, h / 2 - 30, 400, 60); GUI.Box(t, GUIContent.none); GUI.Label(new Rect(t.x + 12, t.y + 16, t.width - 24, 30), Report.Status, LabUi.Heading); return; }

            var r = new Rect(40, 40, w - 80, h - 80);
            GUI.Box(r, GUIContent.none);
            GUILayout.BeginArea(new Rect(r.x + 14, r.y + 10, r.width - 28, r.height - 20));
            GUILayout.Label("FEEDBACK  (F2)", LabUi.Heading);
            bool web = HlWeb.Enabled;
            if (!web)
            {
                GUI.contentColor = new Color(1f, 0.55f, 0.4f);
                GUILayout.Label(NoUrlLine, LabUi.Small);
                GUI.contentColor = Color.white;
                GUILayout.BeginHorizontal();
                GUILayout.Label("Address", GUILayout.Width(70)); urlField = GUILayout.TextField(urlField ?? "");
                if (GUILayout.Button("Use", GUILayout.Width(60))) UseUrl(urlField);
                GUILayout.EndHorizontal();
            }
            else GUILayout.Label($"Sends to {HlWeb.BaseUrl} as surface \"{HlWeb.Surface}\" with the screenshot, your box, the text and what the Lab is doing (mode, preset, changed sliders, spawned units).", LabUi.Small);

            float room = r.height - 20 - 270 - (web ? 0 : 90);
            var imgBox = GUILayoutUtility.GetRect(10, Mathf.Max(120, room), GUILayout.ExpandWidth(true));
            DrawShot(imgBox);

            GUILayout.Label("Drag a box on the picture round what you mean (a second drag replaces it). Then say what you saw.", LabUi.Small);
            Report.Description = GUILayout.TextArea(Report.Description, GUILayout.Height(96));
            GUILayout.Label(Report.CountLine + (string.IsNullOrEmpty(Report.Status) ? "" : "   ·   " + Report.Status), LabUi.Small);
            GUILayout.BeginHorizontal();
            GUI.enabled = !Report.Sending;
            if (web) { if (GUILayout.Button("Send", GUILayout.Height(34))) Report.Save(); }
            else if (GUILayout.Button("Save zip", GUILayout.Height(34))) Report.Save();
            GUI.enabled = true;
            if (GUILayout.Button("Cancel (F2)", GUILayout.Height(34))) Report.Cancel();
            if (GUILayout.Button("Clear box", GUILayout.Width(110), GUILayout.Height(34))) Report.Box = default;
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        void UseUrl(string url)
        {
            HlWeb.BaseUrl = url;
            try { PlayerPrefs.SetString(HlWeb.BaseUrlKey, HlWeb.BaseUrl); PlayerPrefs.Save(); } catch (System.Exception) { }
        }

        // The screenshot fitted into the area, with the dragged box over it in orange.
        void DrawShot(Rect area)
        {
            var tex = Report.ShotTexture;
            if (tex == null) { GUI.Label(area, Report.HasShot ? "(screenshot attached; no preview)" : "(no screenshot)", LabUi.Small); return; }
            float s = Mathf.Min(area.width / tex.width, area.height / tex.height);
            var img = new Rect(area.x + (area.width - tex.width * s) / 2, area.y, tex.width * s, tex.height * s);
            GUI.DrawTexture(img, tex, ScaleMode.StretchToFill, false);
            var e = Event.current;
            if (e.type == EventType.MouseDown && img.Contains(e.mousePosition)) { dragging = true; dragFrom = e.mousePosition; e.Use(); }
            else if (dragging && (e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
            {
                var a = Clamp(dragFrom, img); var b = Clamp(e.mousePosition, img);
                Report.Box = FeedbackBox.Normalise(a.x - img.x, a.y - img.y, b.x - img.x, b.y - img.y, img.width, img.height);
                if (e.type == EventType.MouseUp) dragging = false;
                e.Use();
            }
            var bx = Report.Box;
            if (bx.Valid)
            {
                var br = new Rect(img.x + bx.X * img.width, img.y + bx.Y * img.height, bx.W * img.width, bx.H * img.height);
                var c = GUI.color; GUI.color = LabUi.Accent;
                GUI.DrawTexture(new Rect(br.x, br.y, br.width, 3), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(br.x, br.yMax - 3, br.width, 3), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(br.x, br.y, 3, br.height), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(br.xMax - 3, br.y, 3, br.height), Texture2D.whiteTexture);
                GUI.color = c;
            }
        }

        static Vector2 Clamp(Vector2 p, Rect r) => new Vector2(Mathf.Clamp(p.x, r.x, r.xMax), Mathf.Clamp(p.y, r.y, r.yMax));
    }
}
