using System.Collections.Generic;
using System.IO;
using Hardlight.Runtime;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Hardlight.Dev
{
    // The scene-side half of the dev tools: the backquote console (a cream ink panel), the runner hook that runs scripted steps
    // between ticks, noclip's climb keys, re-applying the session's switches to each new raid, and the launch flags
    // (-hlscenario, -hldev). Created by HlDev after the scene loads; it only exists where this assembly does.
    public sealed class DevHost : MonoBehaviour
    {
        public bool IsOpen => open;
        bool open, focusNext, bootDone;
        string input = "";
        Vector2 scroll;
        readonly List<string> lines = new List<string> { "Hardlight dev console. help lists the commands; backquote closes it. The raid is held while this is open (in co-op your mech stands still instead)." };
        int histPos = -1;
        HlRunner hooked; Raid lastRaid;
        GUIStyle label, field, title, box;
        Texture2D paperTex, fieldTex;
        static readonly Color Paper = new Color32(0xfb, 0xf6, 0xea, 255), Dark = new Color32(0x2c, 0x2a, 0x3e, 255), Pink = new Color32(0xff, 0x4f, 0x9a, 255);

        // N4: the menus' submit guard (HlGame.LateUpdate) holds while the console is open, so its Enter never presses a screen's button
        void OnEnable() { HlGame.DevConsoleOpen = () => open; }
        void OnDisable() { if (HlGame.DevConsoleOpen != null && HlGame.DevConsoleOpen.Target == (object)this) HlGame.DevConsoleOpen = null; }

        void Update()
        {
            var k = Keyboard.current;
            if (k != null && k.backquoteKey.wasPressedThisFrame) Toggle();
            var run = HlRunner.Instance;
            if (run != null)
            {
                if (hooked != run) { hooked = run; run.BeforeStep = r => HlDev.Console.RunScript(r); run.DevStamp = (r, p) => HlDev.Console.NetQueue.Stamp(r, p); }
                if (run.Raid != lastRaid) { lastRaid = run.Raid; HlDev.Console.ApplySession(); }   // a new raid starts with the session's switches
                // a co-op raid is never held: while the console is open my mech stands still (every frame, so the pause menu or the
                // lobby-to-raid switch cannot undo it), and a hold left from the lobby is dropped when the net raid goes live
                run.DevMuted = open && Net(run);
                if (Net(run) && run.Held) run.Held = false;
                if (run.Raid != null && run.Raid.Dev.NoClip && k != null)
                    run.Raid.Dev.FlyY = open || run.Held ? 0f : (k.spaceKey.isPressed ? 1f : 0f) - (k.leftCtrlKey.isPressed || k.rightCtrlKey.isPressed ? 1f : 0f);
            }
            Boot();
        }

        /// Tests: treat this solo scene as a co-op raid (the console mutes instead of holding).
        public static bool NetForTests;
        static bool Net(HlRunner run) => run.NetLive || NetForTests;

        void Toggle()
        {
            open = !open;
            var run = HlRunner.Instance;
            if (run != null)
            {
                bool wasMuted = run.DevMuted;
                if (Net(run)) run.DevMuted = open;      // a co-op raid cannot be held: my mech stands still while I type and the world keeps running
                else run.Held = open;
                if (!open && (wasMuted || Net(run))) run.Input.ClearLatched();   // nothing typed or left pending fires on the first input after
            }
            if (open)
            {
                HlDev.Console.EnsureSandbox();      // a console session never writes kr0's save
                Cursor.lockState = CursorLockMode.None; Cursor.visible = true; focusNext = true;
            }
            else
            {
                var g = HlGame.Instance;
                if (g != null && g.Phase == Phase.Raid && !g.IsPaused && !g.RaidEnded && !Application.isBatchMode) Cursor.lockState = CursorLockMode.Locked;
            }
        }

        // ---- launch flags

        void Boot()
        {
            if (bootDone) return;
            var launch = HlDev.Launch;
            if (!launch.Any) { bootDone = true; return; }
            var g = HlGame.Instance; var run = HlRunner.Instance;
            if (g == null || run == null || g.Store == null || Time.frameCount < 5) return;   // HlGame.Start has not run yet
            bootDone = true;
            var c = HlDev.Console;
            if (launch.Scenario.Length > 0) Report(launch.Scenario, c.RunScenarioFile(launch.Scenario));
            else Report("restart", c.Run("restart"));                                   // -hldev alone still needs a raid
            if (launch.Dev.Length > 0) Report(launch.Dev, c.Run(launch.Dev));
        }

        static void Report(string what, string result) => Debug.Log("HLDEV boot " + what + " -> " + result);

        // ---- the panel

        void Styles()
        {
            if (label != null) return;
            paperTex = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave }; paperTex.SetPixel(0, 0, Paper); paperTex.Apply();
            fieldTex = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave }; fieldTex.SetPixel(0, 0, new Color(1f, 1f, 1f)); fieldTex.Apply();
            var font = ConsoleFont();
            label = new GUIStyle(GUI.skin.label) { font = font, fontSize = 14, richText = true, wordWrap = true, normal = { textColor = Dark } };
            title = new GUIStyle(label) { fontSize = 15, fontStyle = FontStyle.Bold };
            field = new GUIStyle(GUI.skin.textField) { font = font, fontSize = 15, normal = { background = fieldTex, textColor = Dark }, focused = { background = fieldTex, textColor = Dark }, hover = { background = fieldTex, textColor = Dark } };
            box = new GUIStyle(GUI.skin.box) { normal = { background = paperTex } };
        }

        /// Verifier pass 3 (P3-1): Linux has neither Consolas nor Courier New, so the console drew no text. The first monospace font the OS has,
        /// else Unity's built-in LegacyRuntime font.
        public static readonly string[] Monos = { "Consolas", "Courier New", "DejaVu Sans Mono", "Liberation Mono", "Ubuntu Mono", "Noto Sans Mono", "Menlo" };
        public static Font ConsoleFont()
        {
            var have = new HashSet<string>(Font.GetOSInstalledFontNames());
            foreach (var n in Monos) if (have.Contains(n)) return Font.CreateDynamicFontFromOSFont(n, 14);
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        void OnGUI()
        {
            if (!open) return;
            var e = Event.current;
            if (e.type == EventType.KeyDown)
            {
                if (e.keyCode == KeyCode.BackQuote || e.character == '`') { e.Use(); return; }       // Update() closes the panel; the key never types
                if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) { Submit(); e.Use(); return; }
                if (e.keyCode == KeyCode.UpArrow) { History(1); e.Use(); return; }
                if (e.keyCode == KeyCode.DownArrow) { History(-1); e.Use(); return; }
                if (e.keyCode == KeyCode.Tab) { Complete(); e.Use(); return; }
            }
            Styles();
            float s = Mathf.Max(1f, Screen.height / 900f);
            GUI.matrix = Matrix4x4.Scale(Vector3.one * s);
            float w = Screen.width / s, h = Screen.height / s, ph = h * 0.42f;
            var panel = new Rect(0, h - ph, w, ph);
            GUI.Box(panel, GUIContent.none, box);
            GUI.DrawTexture(new Rect(0, h - ph, w, 3), Texture2D.whiteTexture, ScaleMode.StretchToFill, false, 0, Pink, 0, 0);
            GUI.DrawTexture(new Rect(0, h - 2, w, 2), Texture2D.whiteTexture, ScaleMode.StretchToFill, false, 0, Dark, 0, 0);
            GUILayout.BeginArea(new Rect(14, h - ph + 8, w - 28, ph - 14));
            GUILayout.Label(Brand.WordmarkCaps + " dev console", title);   // IMGUI: the pink 0 without the drawn slash (dev tool only)
            scroll = GUILayout.BeginScrollView(scroll, GUILayout.ExpandHeight(true));
            foreach (var l in lines) GUILayout.Label(l, label);
            GUILayout.EndScrollView();
            GUILayout.BeginHorizontal();
            GUILayout.Label("&gt;", title, GUILayout.Width(18));
            GUI.SetNextControlName("hlconsole");
            input = GUILayout.TextField(input, 300, field);
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
            if (focusNext) { GUI.FocusControl("hlconsole"); focusNext = false; }
        }

        void Submit()
        {
            var text = input.Trim(); input = ""; histPos = -1;
            if (text.Length == 0) return;
            var c = HlDev.Console;
            if (c.History.Count == 0 || c.History[c.History.Count - 1] != text) c.History.Add(text);
            lines.Add("<color=#ff4f9a>&gt;</color> " + Esc(text));
            string res = c.Run(text);
            Debug.Log("HLDEV " + text + " -> " + res);
            foreach (var l in res.Split('\n')) lines.Add(Esc(l));
            while (lines.Count > 300) lines.RemoveAt(0);
            scroll.y = float.MaxValue;
        }

        static string Esc(string s) => s.Replace("<", "&lt;");

        void History(int dir)
        {
            var h = HlDev.Console.History; if (h.Count == 0) return;
            histPos = Mathf.Clamp(histPos + dir, -1, h.Count - 1);
            input = histPos < 0 ? "" : h[h.Count - 1 - histPos];
        }

        void Complete()
        {
            var word = input.Trim().ToLowerInvariant(); if (word.Length == 0 || word.Contains(" ")) return;
            string hit = null; int n = 0;
            foreach (var name in HlDev.Console.CommandNames()) if (name.StartsWith(word)) { hit = name; n++; }
            if (n == 1) input = hit + " ";
        }
    }
}
