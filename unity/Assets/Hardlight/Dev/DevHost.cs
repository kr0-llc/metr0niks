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
        readonly List<string> lines = new List<string> { "Hardlight dev console. help lists the commands; backquote closes it. The mission is held while this is open (in co-op your mech stands still instead)." };
        int histPos = -1;
        // Tab completion (DevConsole.Complete.cs): the list under the line, cached per input; repeated Tab cycles through it
        List<DevConsole.Suggestion> sugg = new List<DevConsole.Suggestion>(); string suggFor, usage;
        List<DevConsole.Suggestion> cycleList; string cycleBase, cycleShown; int cycleIdx; bool moveEnd;
        GUIStyle hint;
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
                Hardlight.Runtime.HlCursor.Free(); Cursor.visible = true; focusNext = true;   // the game's own release: not an Esc on the web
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
            hint = new GUIStyle(label) { fontSize = 13, wordWrap = false, clipping = TextClipping.Clip };
        }

        /// Verifier pass 3 (P3-1) drew no text on Linux with Consolas; then (2026-11-18) Unity 6.6's IMGUI text path refused OS fonts made by
        /// CreateDynamicFontFromOSFont ("Unable to load font face", the console's text came out washed out). Unity's built-in font always loads.
        public static Font ConsoleFont() => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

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
                if (e.keyCode == KeyCode.Tab) { Complete(e.shift); e.Use(); return; }
                if (e.character == '\t') { e.Use(); return; }                                       // the Tab character never types
            }
            Styles();
            GUI.color = GUI.contentColor = GUI.backgroundColor = Color.white;   // another OnGUI may leave a tint or fade behind; the console draws at full ink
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
            Suggestions(w - 28);
            GUILayout.BeginHorizontal();
            GUILayout.Label(">", title, GUILayout.Width(18));
            GUI.SetNextControlName("hlconsole");
            input = GUILayout.TextField(input, 300, field);
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
            if (focusNext) { GUI.FocusControl("hlconsole"); focusNext = false; }
            if (moveEnd && e.type == EventType.Repaint)
            {
                var te = (TextEditor)GUIUtility.GetStateObject(typeof(TextEditor), GUIUtility.keyboardControl);
                if (te != null) { te.text = input; te.MoveTextEnd(); }
                moveEnd = false;
            }
        }

        // ---- completion

        const string Dim = "#8a8798", Ink = "#2c2a3e", Hot = "#ff4f9a";

        // The suggestion rows above the input: while the name is typed, one row per command (name, args, help); then the command's usage
        // and its argument values on one line, the cycled one in pink. A command this machine would refuse in co-op is grey.
        void Suggestions(float width)
        {
            if (input != suggFor)
            {
                suggFor = input; var c = HlDev.Console;
                sugg = input.Trim().Length == 0 ? new List<DevConsole.Suggestion>() : c.Suggest(input);
                usage = c.Usage(input);
                if (input != cycleShown) cycleList = null;
            }
            if (usage != null) GUILayout.Label("<color=" + Dim + ">" + Esc(usage) + "</color>", hint, GUILayout.Width(width));
            var shown = cycleList ?? sugg;
            if (shown.Count == 0) return;
            if (usage == null)
            {
                int rows = Mathf.Min(6, shown.Count);
                int from = cycleList != null ? Mathf.Clamp(cycleIdx - rows + 1, 0, shown.Count - rows) : 0;
                for (int i = from; i < from + rows; i++)
                {
                    var s = shown[i]; bool on = cycleList != null && i == cycleIdx;
                    string col = on ? Hot : s.Blocked ? Dim : Ink;
                    GUILayout.Label("<color=" + col + "><b>" + s.Text + "</b></color>  <color=" + Dim + ">" + Esc(s.Hint ?? "") + (s.Blocked ? " (off here)" : "") + "</color>", hint, GUILayout.Width(width));
                }
                if (shown.Count > rows) GUILayout.Label("<color=" + Dim + ">... " + (shown.Count - rows) + " more (Tab cycles)</color>", hint, GUILayout.Width(width));
            }
            else
            {
                var sb = new System.Text.StringBuilder();
                for (int i = 0; i < shown.Count; i++)
                {
                    bool on = cycleList != null && i == cycleIdx;
                    sb.Append("<color=").Append(on ? Hot : shown[i].Blocked ? Dim : Ink).Append(">").Append(on ? "<b>" : "").Append(Esc(shown[i].Text)).Append(on ? "</b>" : "").Append("</color>   ");
                }
                GUILayout.Label(sb.ToString(), label, GUILayout.Width(width));
            }
        }

        // Tab: complete the word or extend it to the common prefix; when that adds nothing, cycle through the matches (Shift+Tab goes back).
        void Complete(bool back)
        {
            var c = HlDev.Console;
            if (cycleList != null && input == cycleShown)
            {
                cycleIdx = (cycleIdx + (back ? cycleList.Count - 1 : 1)) % cycleList.Count;
                input = cycleShown = DevConsole.Replace(cycleBase, cycleList[cycleIdx].Text); moveEnd = true; return;
            }
            cycleList = null;
            var next = c.Complete(input);
            if (next != input) { input = next; moveEnd = true; return; }
            var s = c.Suggest(input);
            if (s.Count > 1)
            {
                cycleBase = input; cycleList = s; cycleIdx = back ? s.Count - 1 : 0;
                input = cycleShown = DevConsole.Replace(input, s[cycleIdx].Text); moveEnd = true;
            }
        }

        void Submit()
        {
            var text = input.Trim(); input = ""; histPos = -1;
            if (text.Length == 0) return;
            var c = HlDev.Console;
            if (c.History.Count == 0 || c.History[c.History.Count - 1] != text) c.History.Add(text);
            lines.Add("<color=" + Hot + ">\u203A</color> <color=" + Ink + ">" + Esc(text) + "</color>");
            string res = c.Run(text);
            Debug.Log("HLDEV " + text + " -> " + res);
            foreach (var l in res.Split('\n')) lines.Add(Esc(l));
            while (lines.Count > 300) lines.RemoveAt(0);
            scroll.y = float.MaxValue;
        }

        static string Esc(string s) => s.Replace("<", "\u2039");   // IMGUI rich text has no entities: a ‹ can never open a tag

        void History(int dir)
        {
            var h = HlDev.Console.History; if (h.Count == 0) return;
            histPos = Mathf.Clamp(histPos + dir, -1, h.Count - 1);
            input = histPos < 0 ? "" : h[h.Count - 1 - histPos]; moveEnd = true;
        }
    }
}
