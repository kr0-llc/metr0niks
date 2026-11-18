using UnityEngine;

namespace Hardlight.Runtime
{
    // The build version in the bottom-left corner of every screen (kr0 2026-11-18): small, low contrast, in the same form as the itch
    // builds (2026-11-18.642678da, baked by tools/playtest/build.sh into Resources/HlBuild.txt). In the Editor there is no baked id, so it
    // shows today's date and the checkout's git short hash, marked "editor". One object for the whole session, drawn by IMGUI after every
    // camera and overlay canvas, so the title, garage, city map, raid HUD, receipts, settings and loading screens all carry it.
    // It sits in the bottom HudBottom band's far-left corner, under every layout's lowest left-hand element (a bottom margin of Margin px at
    // 1080 p, Height px tall), so it never covers a HUD piece.
    public sealed class BuildStamp : MonoBehaviour
    {
        public const float Height = 13f, Margin = 2f, Left = 6f, FontPx = 11f;   // at 1080 p
        static BuildStamp instance;
        GUIStyle style, shadow;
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

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (text == null) text = Text();
            float s = Screen.height / 1080f;
            int px = Mathf.Max(9, Mathf.RoundToInt(FontPx * s));
            if (style == null || style.fontSize != px)
            {
                style = new GUIStyle(GUI.skin.label) { fontSize = px, alignment = TextAnchor.LowerLeft, wordWrap = false, clipping = TextClipping.Overflow, padding = new RectOffset(), margin = new RectOffset(), normal = { textColor = new Color(1f, 1f, 1f, 0.42f) } };
                shadow = new GUIStyle(style) { normal = { textColor = new Color(0f, 0f, 0f, 0.35f) } };
            }
            GUI.depth = -1000;
            var r = Place(Screen.width, Screen.height);
            GUI.Label(new Rect(r.x + 1, r.y + 1, r.width, r.height), text, shadow);
            GUI.Label(r, text, style);
        }
    }
}
