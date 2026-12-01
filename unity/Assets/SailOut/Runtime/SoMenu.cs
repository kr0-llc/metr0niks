using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SailOut
{
    // The pause menu, laid out like Hardlight's pause (PauseScreen): paper cards over the dimmed game. Left: PAUSED with RESUME, LEVELS,
    // LOOK, SETTINGS, SEND FEEDBACK and QUIT. Middle: a yellow note with where you are. Right: CONTROLS. LEVELS and SETTINGS open a big card.
    // Esc opens and closes it, pauses time and frees the mouse (this used to be SoDirector's Esc).
    public class SoMenu : MonoBehaviour
    {
        public SoDirector Director;
        public bool Open { get; private set; }
        enum Page { Main, Levels, Settings }
        Page page;
        bool confirmQuit;
        Vector2 keyScroll;

        // The tool keys, always listed under the game's own controls.
        static readonly string[,] ToolKeys =
        {
            { "Esc", "this menu" }, { "F2", "send feedback + screenshot" }, { "`", "dev console" },
        };

        void Start() { SoSettings.Apply(Director); }

        void Update()
        {
            if (SoInput.Feedback || SoInput.Console) return;
            if (SoInput.EscPressed())
            {
                SoInput.UseEsc();
                if (!Open) Show(true);
                else if (page != Page.Main) page = Page.Main;
                else Show(false);
            }
            if (!Open && !SoInput.Blocked)
            {
                var m = Mouse.current;
                if (m != null && m.leftButton.wasPressedThisFrame && !SoInput.Lab && Cursor.lockState != CursorLockMode.Locked) SoInput.Apply();   // click to grab the mouse again
            }
        }

        public void Show(bool on)
        {
            Open = on; page = Page.Main; confirmQuit = false;
            SoInput.Menu = on; SoInput.Apply();
            if (!on) { try { PlayerPrefs.Save(); } catch { } }
        }

        void OnGUI()
        {
            if (!Open || SoInput.HideUi) return;
            var sz = SoUi.Begin();
            SoUi.Shade(sz);
            float cx = sz.x / 2f, cy = sz.y / 2f + 20;
            if (page == Page.Levels) { LevelsPage(cx, cy); return; }
            if (page == Page.Settings) { SettingsPage(cx, cy); return; }
            MainPage(cx, cy);
        }

        void MainPage(float cx, float cy)
        {
            // left: the menu
            var menu = new Rect(cx - 940, cy - 400, 560, 840);
            SoUi.Card(menu);
            SoUi.Text(new Rect(menu.x, menu.y + 14, menu.width, 100), "PAUSED", SoUi.Big);
            SoUi.Text(new Rect(menu.x, menu.y + 108, menu.width, 34), SoUi.Wordmark + "  <size=18>SailOut</size>", new GUIStyle(SoUi.Label) { alignment = TextAnchor.MiddleCenter });
            var look = Director ? Director.GetComponent<SoLook>() : null;
            float y = menu.y + 160; const float bw = 440, bh = 70, gap = 16;
            float bx = menu.x + (menu.width - bw) / 2;
            if (confirmQuit)
            {
                SoUi.Text(new Rect(menu.x + 40, y, menu.width - 80, 120), "Quit to the desktop? Unsaved Play mode changes in the Editor are lost.", SoUi.Label);
                if (SoUi.Button(new Rect(bx, y + 150, 210, 76), "QUIT", SoUi.Pink, 32)) Quit();
                if (SoUi.Button(new Rect(bx + 230, y + 150, 210, 76), "KEEP", SoUi.Dark, 32)) confirmQuit = false;
            }
            else
            {
                if (SoUi.Button(new Rect(bx, y, bw, 96), "RESUME", SoUi.Pink, 46)) Show(false);
                y += 96 + gap;
                if (SoUi.Button(new Rect(bx, y, bw, bh), "LEVELS", SoUi.Dark, 38)) page = Page.Levels;
                y += bh + gap;
                string lk = look ? "LOOK: " + look.Label : "LOOK";   // lit, then each named look (SoLook.Cycle)
                if (SoUi.Button(new Rect(bx, y, bw, bh), lk, SoUi.Dark, look != null && look.Label.Length > 10 ? 30 : 38) && look) look.Cycle();
                y += bh + gap;
                var frames = Director ? Director.GetComponentInChildren<SoFrames>() : null;
                if (!frames && Director && Director.Mech) frames = Director.Mech.GetComponent<SoFrames>();
                if (frames && SoUi.Button(new Rect(bx, y, bw, bh), "FRAME: " + frames.Label.ToUpperInvariant(), SoUi.Dark, frames.Label.Length > 8 ? 32 : 38)) frames.Cycle();   // P-1: Bell-E, FRAME Basic, Breaker
                if (frames) y += bh + gap;
                if (SoUi.Button(new Rect(bx, y, bw, bh), "SETTINGS", SoUi.Dark, 38)) page = Page.Settings;
                y += bh + gap;
                if (SoUi.Button(new Rect(bx, y, bw, bh), "SEND FEEDBACK", SoUi.Dark, 34)) { Show(false); Metr0niks.Feedback.FeedbackModal.Begin(); }
                y += bh + gap;
                if (SoUi.Button(new Rect(bx, y, bw, bh), "QUIT TO DESKTOP", SoUi.Dark, 34)) confirmQuit = true;
            }

            // middle: the yellow note
            var note = new Rect(cx - 340, cy - 400, 580, 430);
            SoUi.Card(note, SoUi.Note);
            SoUi.Text(new Rect(note.x + 24, note.y + 14, 400, 50), "<color=#ff4f9a><b>WHERE YOU ARE</b></color>", SoUi.Label);
            var lv = Director ? Director.Levels : null;
            string lname = lv != null && lv.Current >= 0 && lv.Current < lv.Levels.Count ? lv.Levels[lv.Current].Name : "(none)";
            string lnote = lv != null && lv.Current >= 0 && lv.Current < lv.Levels.Count ? lv.Levels[lv.Current].Note : "";
            var mech = Director ? Director.Mech : null;
            string mode = Director && Director.FreeCam ? "Free cam" : "Mech";
            SoUi.Text(new Rect(note.x + 24, note.y + 70, 530, 60), "<b>" + lname + "</b>", SoUi.Label);
            SoUi.Text(new Rect(note.x + 24, note.y + 124, 530, 120), lnote, SoUi.Small);
            var p = Director && Director.FreeCam && Director.Free ? Director.Free.transform.position : mech ? mech.transform.position : Vector3.zero;
            SoUi.Text(new Rect(note.x + 24, note.y + 250, 530, 150),
                $"{mode}  at  {p.x:0} {p.y:0} {p.z:0}\nLook: {(look && look.Toon ? "toon (Flat Kit)" : "lit (the packs' own)")}\n{(1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime)):0} fps", SoUi.Label);
            SoUi.Card(new Rect(note.x, note.yMax + 20, note.width, 390), SoUi.Dark);
            SoUi.Text(new Rect(note.x + 24, note.yMax + 30, 530, 360),
                "<color=#ffffff>Found something wrong, or have an idea?</color>\n<color=#5cf2ff>F2</color> <color=#d8e0f2>grabs a screenshot and a note and saves them for Claude to read.</color>\n\n<color=#5cf2ff>`</color> <color=#d8e0f2>opens the dev console (type, Tab completes).</color>", SoUi.Label);

            // right: controls
            var keys = new Rect(cx + 280, cy - 400, 660, 840);
            SoUi.Card(keys);
            SoUi.Text(new Rect(keys.x + 30, keys.y + 14, 500, 70), "CONTROLS", new GUIStyle(SoUi.Label) { fontSize = 48, fontStyle = FontStyle.Bold });
            var rows = ControlRows(Director && Director.FreeCam);
            var view = new Rect(keys.x + 24, keys.y + 90, keys.width - 48, keys.height - 110);
            float rh = 38;
            keyScroll = GUI.BeginScrollView(view, keyScroll, new Rect(0, 0, view.width - 20, rows.Count * rh + 10));
            for (int i = 0; i < rows.Count; i++)
            {
                SoUi.Fill(new Rect(0, i * rh + 2, 160, rh - 6), SoUi.Dark);
                GUI.Label(new Rect(0, i * rh + 2, 160, rh - 6), "<b>" + rows[i].Key + "</b>", new GUIStyle(SoUi.Label) { fontSize = 19, alignment = TextAnchor.MiddleCenter, wordWrap = false, normal = { textColor = Color.white } });
                SoUi.Text(new Rect(176, i * rh, view.width - 200, rh), rows[i].Word, new GUIStyle(SoUi.Label) { fontSize = 21 });
            }
            GUI.EndScrollView();
        }

        struct Row { public string Key, Word; }
        static List<Row> ControlRows(bool free)
        {
            var list = new List<Row>();
            // The game's own list lives in SoHud (private); read it so the menu never drifts from the HUD.
            var f = typeof(SoHud).GetField(free ? "FreeKeys" : "MechKeys", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            if (f?.GetValue(null) is string[,] a)
                for (int i = 0; i < a.GetLength(0); i++) list.Add(new Row { Key = a[i, 0], Word = a[i, 1] });
            if (!free)
            {
                // P-1: the frame switch, and the weapon keys say so on the frames without weapons
                list.Add(new Row { Key = "F5", Word = "frame: Bell-E, FRAME Basic, Breaker" });
                if (!SoFrames.Armed)
                    for (int i = 0; i < list.Count; i++)
                        if (list[i].Key == "L / R mouse" || list[i].Key == "V" || list[i].Key == "G") list[i] = new Row { Key = list[i].Key, Word = "no weapons on this frame" };
            }
            for (int i = 0; i < ToolKeys.GetLength(0); i++) list.Add(new Row { Key = ToolKeys[i, 0], Word = ToolKeys[i, 1] });
            return list;
        }

        void LevelsPage(float cx, float cy)
        {
            var card = new Rect(cx - 560, cy - 430, 1120, 840);
            SoUi.Card(card);
            SoUi.Text(new Rect(card.x, card.y + 14, card.width, 90), "LEVELS", SoUi.Big);
            var lv = Director ? Director.Levels : null;
            if (lv != null)
                for (int i = 0; i < lv.Levels.Count; i++)
                {
                    int col = i / 8, row = i % 8;
                    var r = new Rect(card.x + 40 + col * 540, card.y + 120 + row * 78, 520, 66);
                    bool on = i == lv.Current;
                    string n = i < 9 ? (i + 1).ToString() : i == 9 ? "0" : "";
                    if (SoUi.Button(r, (n.Length > 0 ? n + "   " : "") + lv.Levels[i].Name, on ? SoUi.Pink : SoUi.Dark, 25) && !lv.Loading) { lv.Load(i); Show(false); }
                }
            if (SoUi.Button(new Rect(card.x + card.width / 2 - 150, card.yMax - 100, 300, 76), "BACK", SoUi.Dark, 34)) page = Page.Main;
        }

        void SettingsPage(float cx, float cy)
        {
            var card = new Rect(cx - 560, cy - 430, 1120, 840);
            SoUi.Card(card);
            SoUi.Text(new Rect(card.x, card.y + 14, card.width, 90), "SETTINGS", SoUi.Big);
            float y = card.y + 130, lx = card.x + 50, cxr = card.x + 420;
            var big = new GUIStyle(SoUi.Label) { fontSize = 28, fontStyle = FontStyle.Bold };

            SoUi.Text(new Rect(lx, y, 360, 60), "Mouse speed", big);
            SoSettings.Mouse = SoUi.Slider(new Rect(cxr, y + 8, 440, 44), SoSettings.Mouse, SoSettings.MouseMin, SoSettings.MouseMax);
            SoUi.Text(new Rect(cxr + 460, y, 200, 60), $"{SoSettings.Mouse * 100:0}%", big);
            y += 80;
            SoUi.Text(new Rect(lx, y, 360, 60), "Invert Y", big);
            if (SoUi.Chip(new Rect(cxr, y + 4, 140, 52), "ON", SoSettings.InvertY)) SoSettings.InvertY = true;
            if (SoUi.Chip(new Rect(cxr + 160, y + 4, 140, 52), "OFF", !SoSettings.InvertY)) SoSettings.InvertY = false;
            y += 80;
            SoUi.Text(new Rect(lx, y, 360, 60), "Field of view", big);
            float fov = SoSettings.Fov > 0 ? SoSettings.Fov : SoSettings.FovNow();
            float nf = SoUi.Slider(new Rect(cxr, y + 8, 440, 44), fov, SoSettings.FovMin, SoSettings.FovMax);
            if (!Mathf.Approximately(nf, fov)) SoSettings.Fov = nf;
            SoUi.Text(new Rect(cxr + 460, y, 200, 60), $"{(SoSettings.Fov > 0 ? SoSettings.Fov : fov):0}", big);
            y += 80;
            SoUi.Text(new Rect(lx, y, 360, 60), "Volume", big);
            SoSettings.Volume = SoUi.Slider(new Rect(cxr, y + 8, 440, 44), SoSettings.Volume, 0f, 1f);
            SoUi.Text(new Rect(cxr + 460, y, 200, 60), $"{SoSettings.Volume * 100:0}%", big);
            y += 80;
            SoUi.Text(new Rect(lx, y, 360, 60), "VSync", big);
            if (SoUi.Chip(new Rect(cxr, y + 4, 140, 52), "ON", SoSettings.VSync)) SoSettings.VSync = true;
            if (SoUi.Chip(new Rect(cxr + 160, y + 4, 140, 52), "OFF", !SoSettings.VSync)) SoSettings.VSync = false;
            y += 80;
            SoUi.Text(new Rect(lx, y, 360, 60), "Window", big);
            bool fs = Screen.fullScreen;
            if (SoUi.Chip(new Rect(cxr, y + 4, 200, 52), "FULLSCREEN", fs)) Screen.fullScreen = true;
            if (SoUi.Chip(new Rect(cxr + 220, y + 4, 200, 52), "WINDOWED", !fs)) Screen.fullScreen = false;
            y += 80;
            SoUi.Text(new Rect(lx, y, 360, 60), "Resolution", big);
            var res = Resolutions();
            for (int i = 0; i < res.Count; i++)
            {
                var r = res[i];
                bool on = Screen.width == r.x && Screen.height == r.y;
                if (SoUi.Chip(new Rect(cxr + (i % 3) * 220, y + 4 + (i / 3) * 60, 200, 52), $"{r.x} x {r.y}", on)) Screen.SetResolution(r.x, r.y, Screen.fullScreen);
            }
            if (SoUi.Button(new Rect(card.x + card.width / 2 - 150, card.yMax - 100, 300, 76), "BACK", SoUi.Dark, 34)) { page = Page.Main; try { PlayerPrefs.Save(); } catch { } }
        }

        static List<Vector2Int> resList;
        static List<Vector2Int> Resolutions()
        {
            if (resList != null) return resList;
            resList = new List<Vector2Int>();
            var seen = new HashSet<Vector2Int>();
            var all = Screen.resolutions;
            for (int i = all.Length - 1; i >= 0 && resList.Count < 6; i--)
            {
                var v = new Vector2Int(all[i].width, all[i].height);
                if (v.y < 720 || !seen.Add(v)) continue;
                resList.Add(v);
            }
            if (resList.Count == 0) resList.Add(new Vector2Int(Screen.width, Screen.height));
            return resList;
        }

        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void OnDisable() { if (Open) { SoInput.Menu = false; SoInput.Apply(); } }
    }
}
