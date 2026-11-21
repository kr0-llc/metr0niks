using UnityEngine;

namespace Hardlight.Runtime
{
    // The build version in the bottom-left corner of every screen (kr0 2026-11-18): small, low contrast, in the same form as the itch
    // builds (2026-11-18.642678da, baked by tools/playtest/build.sh into Resources/HlBuild.txt). In the Editor there is no baked id, so it
    // shows today's date and the checkout's git short hash, marked "editor". One object for the whole session, drawn by a top-most overlay
    // canvas, so the title, garage, city map, raid HUD, receipts, settings and loading screens all carry it.
    // It sits in the bottom HudBottom band's far-left corner, under every layout's lowest left-hand element (a bottom margin of Margin px at
    // 1080 p, Height px tall), so it never covers a HUD piece.
    public sealed class BuildStamp : MonoBehaviour
    {
        public const float Height = 13f, Margin = 2f, Left = 6f, FontPx = 11f;   // at 1080 p
        static BuildStamp instance;
        string text;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (instance != null) return;
            var go = new GameObject("BuildStamp") { hideFlags = HideFlags.DontSave };
            DontDestroyOnLoad(go);
            instance = go.AddComponent<BuildStamp>();
        }

        /// The text shown: the baked build id; in a development player " dev" is added; in the Editor, date.hash plus " editor".
        public static string Text()
        {
            var id = Hardlight.Netplay.HlBuild.Id;
#if UNITY_EDITOR
            if (id == "dev") return System.DateTime.Now.ToString("yyyy-MM-dd") + "." + (GitShort() ?? "local") + " editor";
#endif
            return Debug.isDebugBuild && !Application.isEditor ? id + " dev" : id;
        }

#if UNITY_EDITOR
        static string gitShort;
        static string GitShort()
        {
            if (gitShort != null) return gitShort.Length == 0 ? null : gitShort;
            gitShort = "";
            try
            {
                var p = new System.Diagnostics.ProcessStartInfo("git", "rev-parse --short HEAD")
                { WorkingDirectory = Application.dataPath, RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true };
                using (var proc = System.Diagnostics.Process.Start(p))
                {
                    var o = proc.StandardOutput.ReadToEnd().Trim();
                    proc.WaitForExit(2000);
                    if (proc.ExitCode == 0) gitShort = o;
                }
            }
            catch (System.Exception) { }
            return gitShort.Length == 0 ? null : gitShort;
        }
#endif

        /// The stamp's rect in screen pixels (IMGUI, top-left origin) for a screen of this size.
        public static Rect Place(float screenW, float screenH)
        {
            float s = screenH / 1080f;
            return new Rect(Left * s, screenH - (Height + Margin) * s, 420f * s, Height * s);
        }

        // Drawn by a top-most overlay canvas (uGUI, no IMGUI in the player's path: HardlightUiBuildTests.NoRuntimeType_DeclaresOnGUI). The canvas
        // scales with the screen height from a 1080 p reference, so the 1080 p numbers above are its pixels.
        void Start()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 32767;   // over every camera and overlay canvas
            var scaler = gameObject.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920f, 1080f); scaler.matchWidthOrHeight = 1f;
            text = Text();
            Label("shadow", new Vector2(1f, -1f), new Color(0f, 0f, 0f, 0.35f));
            Label("stamp", Vector2.zero, new Color(1f, 1f, 1f, 0.42f));
        }

        // photo mode (fix round W) hides the stamp; off brings it back
        Canvas canvas;
        void LateUpdate()
        {
            if (canvas == null) canvas = GetComponent<Canvas>();
            ApplyPhoto(canvas);
        }

        /// The stamp's canvas follows photo mode: off while HlPhoto.On, on again after.
        public static void ApplyPhoto(Canvas c) { if (c != null && c.enabled == HlPhoto.On) c.enabled = !HlPhoto.On; }

        void Label(string name, Vector2 nudge, Color colour)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(Left, Margin) + nudge; rt.sizeDelta = new Vector2(420f, Height);
            var t = go.AddComponent<UnityEngine.UI.Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); t.fontSize = Mathf.RoundToInt(FontPx);
            t.alignment = TextAnchor.LowerLeft; t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false; t.color = colour; t.text = text;
        }
    }
}
