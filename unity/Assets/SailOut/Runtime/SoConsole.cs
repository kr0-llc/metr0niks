using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SailOut
{
    // The dev console (backquote). IMGUI like the HUD. Autocomplete is always on: while you type, the matching commands (or the
    // arguments of the command you are on) list under the input; Tab completes and cycles, Shift+Tab goes back, Up and Down walk the history.
    // Commands come from SoCmd (attribute or Register); the built-in ones are in SoCommands.
    public class SoConsole : MonoBehaviour
    {
        public static SoConsole Instance { get; private set; }
        public bool Open { get; private set; }

        readonly List<string> log = new List<string>();
        static readonly List<string> history = new List<string>();
        string input = "";
        int histPos = -1;
        string histDraft = "";
        // Tab cycle state
        List<string> cycle; int cycleIdx, cycleTokenStart; string cycleLine;
        bool caretToEnd, focus;
        Vector2 logScroll;
        int back;   // lines scrolled back from the newest (wheel, PageUp/PageDown, Home/End)
        bool hostGone;

        // fps overlay
        public bool ShowFps;
        float msSmooth;

        void Awake()
        {
            Instance = this;
            SoCmd.Scan();
            SoCommands.Init();
            Print("<color=#5cf2ff>SailOut console</color>  <color=#9aa3b8>type help; Tab completes</color>");
        }
        void OnEnable() { Application.logMessageReceived += OnLog; }
        void OnDisable() { Application.logMessageReceived -= OnLog; if (Open) { Open = false; SoInput.Console = false; SoInput.Apply(); } }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void OnLog(string msg, string stack, LogType t)
        {
            if (t == LogType.Error || t == LogType.Exception) Print("<color=#ff5577>" + Short(msg) + "</color>");
            else if (t == LogType.Warning) Print("<color=#e8c15c>" + Short(msg) + "</color>");
        }
        static string Short(string s) { s = s.Replace("\n", " "); return s.Length > 200 ? s.Substring(0, 200) + "..." : s; }

        public static void Print(string s)
        {
            var c = Instance; if (!c) return;
            foreach (var line in s.Split('\n')) c.log.Add(line);
            if (c.log.Count > 300) c.log.RemoveRange(0, c.log.Count - 300);
            c.logScroll.y = float.MaxValue;
            if (c.back > 0) c.back = Mathf.Min(c.back + s.Split('\n').Length, Mathf.Max(0, c.log.Count - 1));   // keep the lines you are reading in place
        }
        public static void Clear() { if (Instance) Instance.log.Clear(); }

        void Update()
        {
            var k = Keyboard.current;
            float dt = Time.unscaledDeltaTime;
            msSmooth = Mathf.Lerp(msSmooth <= 0 ? dt * 1000f : msSmooth, dt * 1000f, 0.1f);
            // Hardlight's own dev console host spawns in every scene; SailOut has just this console
            if (!hostGone) { var hh = GameObject.Find("HlDevHost"); if (hh) { Destroy(hh); hostGone = true; } else if (Time.frameCount > 30) hostGone = true; }
            if (k == null) return;
            if (Open) ScrollLog(k);
            if (k.backquoteKey.wasPressedThisFrame && !SoInput.Menu && !SoInput.Feedback) SetOpen(!Open);
            else if (Open && SoInput.EscPressed()) { SoInput.UseEsc(); SetOpen(false); }
        }

        void ScrollLog(Keyboard k)
        {
            int max = Mathf.Max(0, log.Count - 16);
            var m = Mouse.current;
            if (m != null) { float wy = m.scroll.ReadValue().y; if (Mathf.Abs(wy) > 0.01f) back += wy > 0 ? 3 : -3; }
            if (k.pageUpKey.wasPressedThisFrame) back += 12;
            if (k.pageDownKey.wasPressedThisFrame) back -= 12;
            if (k.homeKey.wasPressedThisFrame) back = max;
            if (k.endKey.wasPressedThisFrame) back = 0;
            back = Mathf.Clamp(back, 0, max);
        }

        public void SetOpen(bool on)
        {
            Open = on; SoInput.Console = on; SoInput.Apply();
            if (on) { focus = true; input = ""; histPos = -1; cycle = null; }
        }

        // ---------------------------------------------------------------- running

        public void Run(string line)
        {
            line = line.Trim();
            if (line.Length == 0) return;
            if (history.Count == 0 || history[history.Count - 1] != line) history.Add(line);
            Print("<color=#ff4f9a>></color> " + line);
            var w = SoCmd.Split(line);
            if (w.Count == 0) return;
            if (!SoCmd.All.TryGetValue(w[0], out var c)) { Print("<color=#ff5577>unknown command '" + w[0] + "'</color>  (help)"); return; }
            try
            {
                string r = c.Run(w.Skip(1).ToArray());
                if (!string.IsNullOrEmpty(r)) Print(r);
            }
            catch (Exception e) { Print("<color=#ff5577>" + c.Name + ": " + e.Message + "</color>"); Debug.LogException(e); }
        }

        // ---------------------------------------------------------------- completion

        public sealed class Completion
        {
            public List<string> Options = new List<string>();
            public List<string> Notes = new List<string>();
            public int TokenStart;      // index in the input where the word being typed begins
            public string Prefix;
            public SoCmd.Cmd Cmd;
        }

        public static Completion Complete(string text)
        {
            var res = new Completion();
            var words = SoCmd.Split(text);
            bool endsSpace = text.EndsWith(" ");
            int idx = words.Count == 0 ? 0 : endsSpace ? words.Count - 1 : words.Count - 1;
            string cur = words.Count == 0 ? "" : words[words.Count - 1];
            if (endsSpace && words.Count > 0 && words[words.Count - 1] != "") { words.Add(""); idx = words.Count - 1; cur = ""; }
            res.Prefix = cur;
            res.TokenStart = text.Length - cur.Length;
            IEnumerable<string> cands; Func<string, string> note = null;
            if (idx == 0)
            {
                cands = SoCmd.All.Keys;
                note = n => SoCmd.All[n].Help;
            }
            else
            {
                if (!SoCmd.All.TryGetValue(words[0], out var c) || c.Complete == null) return res;
                res.Cmd = c;
                try { cands = c.Complete(idx - 1, words.Skip(1).ToArray()) ?? Array.Empty<string>(); } catch { cands = Array.Empty<string>(); }
            }
            if (idx == 0 && SoCmd.All.TryGetValue(cur, out var exact)) res.Cmd = exact;
            var list = cands.Distinct().ToList();
            var starts = list.Where(s => s.StartsWith(cur, StringComparison.OrdinalIgnoreCase)).OrderBy(s => s, StringComparer.OrdinalIgnoreCase);
            var has = cur.Length == 0 ? Enumerable.Empty<string>() : list.Where(s => !s.StartsWith(cur, StringComparison.OrdinalIgnoreCase) && s.IndexOf(cur, StringComparison.OrdinalIgnoreCase) >= 0).OrderBy(s => s, StringComparer.OrdinalIgnoreCase);
            res.Options = starts.Concat(has).ToList();
            if (note != null) res.Notes = res.Options.Select(note).ToList();
            else if (idx > 0 && words.Count > 0 && SoCmd.All.TryGetValue(words[0], out var cc)) res.Cmd = cc;
            return res;
        }

        void TabComplete(bool back)
        {
            if (cycle == null || cycleLine != input)
            {
                var c = Complete(input);
                if (c.Options.Count == 0) return;
                cycle = c.Options; cycleTokenStart = c.TokenStart; cycleIdx = back ? cycle.Count : -1;
            }
            cycleIdx = (cycleIdx + (back ? -1 : 1) + cycle.Count) % cycle.Count;
            string pick = cycle[cycleIdx];
            string q = pick.Contains(' ') ? "\"" + pick + "\"" : pick;
            input = input.Substring(0, cycleTokenStart) + q;
            cycleLine = input;
            if (cycle.Count == 1 && !pick.EndsWith(".")) { input += " "; cycle = null; }
            caretToEnd = true;
        }

        // ---------------------------------------------------------------- drawing

        void OnGUI()
        {
            var sz = SoUi.Begin();
            if (ShowFps && !SoInput.HideUi) FpsBox(sz);
            if (!Open || SoInput.HideUi) return;
            var e = Event.current;
            // keys that must not reach the text field
            if (e.type == EventType.KeyDown)
            {
                if (e.keyCode == KeyCode.BackQuote || e.character == '`' || e.character == '~') { e.Use(); }
                else if (e.keyCode == KeyCode.Tab) { TabComplete(e.shift); e.Use(); }
                else if (e.keyCode == KeyCode.UpArrow) { Hist(-1); e.Use(); }
                else if (e.keyCode == KeyCode.DownArrow) { Hist(+1); e.Use(); }
                else if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) { string l = input; input = ""; histPos = -1; cycle = null; Run(l); e.Use(); back = 0; logScroll.y = float.MaxValue; focus = true; }
                else if (e.keyCode == KeyCode.Escape) e.Use();
            }
            float w = sz.x - 40, x = 20, y = 16;
            const float line = 24f;
            int shown = 16;
            float logH = shown * line + 16;
            var comp = Complete(input);
            int nOpt = Mathf.Min(8, comp.Options.Count);
            float sugH = (comp.Cmd != null ? 30 : 0) + nOpt * line + (nOpt > 0 ? 12 : 0);
            float h = logH + 64 + sugH;
            SoUi.Fill(new Rect(x - 6, y - 6, w + 12, h + 12), new Color(0.04f, 0.03f, 0.08f, 0.9f));
            SoUi.Fill(new Rect(x - 6, y + h + 6, w + 12, 3), SoUi.Pink);

            // the log: last `shown` lines
            var mono = new GUIStyle(SoUi.Mono) { fontSize = 18, richText = true };
            int start = Mathf.Max(0, log.Count - shown - back);
            int end = Mathf.Min(log.Count, start + shown);
            for (int i = start; i < end; i++)
                GUI.Label(new Rect(x + 8, y + 6 + (i - start) * line, w - 16, line), "<color=#d8e0f2>" + log[i] + "</color>", mono);

            if (back > 0) GUI.Label(new Rect(x + w - 330, y + logH - 26, 320, 24), "<color=#e8c15c>^ scrolled back " + back + "  (End = latest)</color>", new GUIStyle(mono) { fontSize = 16, alignment = TextAnchor.MiddleRight });

            // the input
            var ir = new Rect(x, y + logH + 4, w, 44);
            SoUi.Fill(ir, new Color(0.12f, 0.1f, 0.2f, 1f));
            GUI.Label(new Rect(ir.x + 8, ir.y, 24, ir.height), "<color=#ff4f9a><b>></b></color>", new GUIStyle(mono) { fontSize = 24, alignment = TextAnchor.MiddleLeft });
            GUI.SetNextControlName("so-console");
            var field = new GUIStyle(GUI.skin.textField) { fontSize = 22, font = mono.font, normal = { textColor = Color.white, background = null }, focused = { textColor = Color.white, background = null }, hover = { background = null }, active = { background = null }, padding = new RectOffset(4, 4, 8, 4) };
            string before = input;
            input = GUI.TextField(new Rect(ir.x + 36, ir.y, ir.width - 44, ir.height), input, 200, field);
            input = input.Replace("`", "");
            if (input != before) { histPos = -1; if (cycle != null && cycleLine != input) cycle = null; }
            if (focus || GUI.GetNameOfFocusedControl() != "so-console") { GUI.FocusControl("so-console"); focus = false; }
            if (caretToEnd)
            {
                var te = GUIUtility.GetStateObject(typeof(TextEditor), GUIUtility.keyboardControl) as TextEditor;
                if (te != null) { te.text = input; te.cursorIndex = te.selectIndex = input.Length; }
                caretToEnd = false;
            }

            // suggestions
            float sy = ir.yMax + 8;
            if (comp.Cmd != null)
            {
                GUI.Label(new Rect(x + 8, sy, w - 16, 28), "<color=#5cf2ff>" + comp.Cmd.Usage + "</color>   <color=#9aa3b8>" + comp.Cmd.Help + "</color>", mono);
                sy += 30;
            }
            int sel = cycle != null && cycleLine == input ? cycleIdx : -1;
            for (int i = 0; i < nOpt; i++)
            {
                string o = comp.Options[i];
                string pre = o.StartsWith(comp.Prefix, StringComparison.OrdinalIgnoreCase) ? o.Substring(0, comp.Prefix.Length) : "";
                string rest = o.Substring(pre.Length);
                string txt = $"<color=#ff4f9a><b>{pre}</b></color><color=#ffffff>{rest}</color>";
                if (i < comp.Notes.Count) txt += "   <color=#7d86a0>" + comp.Notes[i] + "</color>";
                if (i == sel) SoUi.Fill(new Rect(x, sy + i * line, w, line), new Color(1f, 0.31f, 0.6f, 0.28f));
                GUI.Label(new Rect(x + 40, sy + i * line, w - 60, line), txt, mono);
            }
            if (comp.Options.Count > nOpt) GUI.Label(new Rect(x + 40, sy + nOpt * line, w - 60, line), $"<color=#7d86a0>+{comp.Options.Count - nOpt} more</color>", mono);
        }

        void Hist(int dir)
        {
            if (history.Count == 0) return;
            if (histPos == -1) { if (dir > 0) return; histDraft = input; histPos = history.Count; }
            histPos = Mathf.Clamp(histPos + dir, 0, history.Count);
            input = histPos >= history.Count ? histDraft : history[histPos];
            if (histPos >= history.Count) histPos = -1;
            cycle = null; caretToEnd = true;
        }

        void FpsBox(Vector2 sz)
        {
            string s = $"<color=#5cf2ff>{1000f / Mathf.Max(0.01f, msSmooth):0} fps</color>  <color=#d8e0f2>{msSmooth:0.0} ms</color>";
#if UNITY_EDITOR
            s += $"\n<color=#d8e0f2>{UnityEditor.UnityStats.drawCalls} draws   {UnityEditor.UnityStats.triangles / 1000f:0} k tris</color>";
#endif
            var r = new Rect(sz.x - 330, sz.y - 80, 300, 56);
            SoUi.Fill(r, new Color(0.04f, 0.03f, 0.08f, 0.78f));
            GUI.Label(new Rect(r.x + 10, r.y, r.width - 10, r.height), s, new GUIStyle(SoUi.Label) { fontSize = 17, normal = { textColor = Color.white } });
        }
    }
}
