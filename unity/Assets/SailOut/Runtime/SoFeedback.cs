using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SailOut
{
    // Feedback with a screenshot (modelled on Hardlight's BugReport): F2 or the menu's SEND FEEDBACK grabs the current frame before
    // the panel shows, then a small panel takes a note and an optional category. SEND writes <timestamp>.png and <timestamp>.json
    // (note, category, level, look, camera and mech pose, Unity version) to ~/.local/share/metr0niks-sailout/feedback/,
    // where `npm run sailout:feedback` lists them for Claude. Never sent over the network.
    public class SoFeedback : MonoBehaviour
    {
        public static SoFeedback Instance { get; private set; }
        public static readonly string[] Categories = { "look", "level", "mech", "bug", "idea" };

        public static string Dir
        {
            get
            {
                var env = Environment.GetEnvironmentVariable("SAILOUT_FEEDBACK_DIR");
                if (!string.IsNullOrEmpty(env)) return env;
                string home = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);   // ~/.local/share on Linux
                if (string.IsNullOrEmpty(home)) home = Path.GetDirectoryName(Application.persistentDataPath) ?? Application.persistentDataPath;
                return Path.Combine(home, "metr0niks-sailout", "feedback");
            }
        }

        [Serializable]
        class Report
        {
            public string id, time, status = "new", category, note, level, look, unity, screenshot;
            public int levelIndex, width, height;
            public bool freeCam;
            public float[] camPos, camRot, mechPos, mechRot;
            public float fps;
            public string source;
        }

        SoDirector director;
        Texture2D shot;
        string note = "", category = "", toast = "";
        float toastUntil;
        bool open, capturing;
        public bool Busy => open || capturing;

        void Awake() { Instance = this; director = FindFirstObjectByType<SoDirector>(); }
        void OnDestroy() { if (Instance == this) Instance = null; if (shot) Destroy(shot); }

        void Update()
        {
            var k = Keyboard.current;
            if (k == null) return;
            if (k.f2Key.wasPressedThisFrame && !Busy && !SoInput.Console) { if (SoInput.Menu) FindFirstObjectByType<SoMenu>()?.Show(false); Begin(); }
            else if (open && SoInput.EscPressed()) { SoInput.UseEsc(); Close(); }
        }

        // Grabs the frame, then opens the panel.
        public static void Begin() { if (Instance && !Instance.Busy) Instance.StartCoroutine(Instance.Grab()); }

        IEnumerator Grab()
        {
            capturing = true;
            SoInput.Feedback = true; SoInput.HideUi = true; SoInput.Apply();   // paused, our overlays hidden for the shot
            yield return null;
            yield return new WaitForEndOfFrame();
            var t = Fit(Capture());
            SoInput.HideUi = false;
            if (shot) Destroy(shot);
            shot = t; note = ""; category = "";
            capturing = false; open = true;
        }

        // The frame as shown (HUD included, our own overlays hidden); if the back buffer reads flat, the main camera instead.
        public static Texture2D Capture(int maxW = 1600)
        {
            Texture2D tex = null;
            try { tex = ScreenCapture.CaptureScreenshotAsTexture(); } catch { }
            if (tex == null || Flat(tex))
            {
                if (tex) Destroy(tex);
                tex = CameraShot(maxW);
            }
            return tex;
        }

        // Shrinks a big Editor or 4K grab to at most maxW wide so a shot stays a few hundred KB.
        public static Texture2D Fit(Texture2D t, int maxW = 1920)
        {
            if (!t || t.width <= maxW) return t;
            int h = Mathf.Max(1, t.height * maxW / t.width);
            var rt = RenderTexture.GetTemporary(maxW, h, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(t, rt);
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var o = new Texture2D(maxW, h, TextureFormat.RGB24, false);
            o.ReadPixels(new Rect(0, 0, maxW, h), 0, 0); o.Apply();
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            Destroy(t);
            return o;
        }

        static bool Flat(Texture2D t)
        {
            var first = t.GetPixel(t.width / 2, t.height / 2);
            for (int i = 1; i < 12; i++)
                if ((t.GetPixel(t.width * i / 13, t.height * (i * 5 % 12 + 1) / 13) - first).maxColorComponent > 0.02f) return false;
            return true;
        }

        static Texture2D CameraShot(int w)
        {
            var cam = Camera.main;
            if (!cam) return null;
            int h = Mathf.Max(1, w * Screen.height / Mathf.Max(1, Screen.width));
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
            var old = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = old;
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            return tex;
        }

        void Close()
        {
            open = false; SoInput.Feedback = false; SoInput.Apply();
            if (shot) { Destroy(shot); shot = null; }
        }

        // ---- saving

        public static string NewId()
        {
            string id = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            Directory.CreateDirectory(Dir);
            string b = id; int n = 2;
            while (File.Exists(Path.Combine(Dir, id + ".json"))) id = b + "-" + n++;
            return id;
        }

        // Saves a screenshot (null: grabs one now) and the context under a new id. Returns the path of the .json.
        public static string Save(Texture2D tex, string note, string category, string source)
        {
            string id = NewId();
            string png = Path.Combine(Dir, id + ".png"), json = Path.Combine(Dir, id + ".json");
            if (tex != null) File.WriteAllBytes(png, tex.EncodeToPNG());
            var d = FindFirstObjectByType<SoDirector>();
            var lv = d ? d.Levels : null;
            var cam = Camera.main;
            var mech = d ? d.Mech : null;
            var r = new Report
            {
                id = id, time = DateTime.Now.ToString("o"), category = category ?? "", note = note ?? "", source = source,
                level = lv != null && lv.Current >= 0 && lv.Current < lv.Levels.Count ? lv.Levels[lv.Current].Name : "",
                levelIndex = lv != null ? lv.Current : -1,
                look = d && d.GetComponent<SoLook>() ? (d.GetComponent<SoLook>().Toon ? "toon" : "lit") : "",
                unity = Application.unityVersion, screenshot = tex != null ? id + ".png" : "",
                freeCam = d && d.FreeCam, width = Screen.width, height = Screen.height,
                camPos = cam ? V(cam.transform.position) : null, camRot = cam ? V(cam.transform.eulerAngles) : null,
                mechPos = mech ? V(mech.transform.position) : null, mechRot = mech ? V(mech.transform.eulerAngles) : null,
                fps = 1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime),
            };
            File.WriteAllText(json, JsonUtility.ToJson(r, true));
            return json;
        }
        static float[] V(Vector3 v) => new[] { Mathf.Round(v.x * 100) / 100, Mathf.Round(v.y * 100) / 100, Mathf.Round(v.z * 100) / 100 };

        // A screenshot straight to the folder (the console's `shot`).
        public static string QuickShot(string note) { var t = Capture(); var p = Save(t, note, "", "console"); if (t) Destroy(t); return p; }

        public static void Toast(string s, float seconds = 6f) { if (Instance) { Instance.toast = s; Instance.toastUntil = Time.unscaledTime + seconds; } }

        // ---- panel

        void OnGUI()
        {
            if (SoInput.HideUi) return;
            var sz = SoUi.Begin();
            if (Time.unscaledTime < toastUntil && !SoInput.Menu)
            {
                var r = new Rect(20, sz.y - 70, Mathf.Min(sz.x - 40, 1500), 50);
                SoUi.Fill(r, new Color(0.04f, 0.03f, 0.08f, 0.85f));
                SoUi.Text(r, "  <color=#5cf2ff>" + toast + "</color>", SoUi.Label, Color.white);
            }
            if (!open) return;
            SoUi.Shade(sz);
            float cx = sz.x / 2f, cy = sz.y / 2f;
            var card = new Rect(cx - 520, cy - 400, 1040, 800);
            SoUi.Card(card);
            SoUi.Text(new Rect(card.x + 30, card.y + 14, 700, 70), "SEND FEEDBACK", new GUIStyle(SoUi.Label) { fontSize = 48, fontStyle = FontStyle.Bold });
            if (shot)
            {
                float w = 480, h = w * shot.height / shot.width;
                var tr = new Rect(card.x + 30, card.y + 100, w, h);
                SoUi.Fill(new Rect(tr.x - 3, tr.y - 3, tr.width + 6, tr.height + 6), SoUi.Ink);
                GUI.DrawTexture(tr, shot, ScaleMode.ScaleToFit, false);
            }
            else SoUi.Text(new Rect(card.x + 30, card.y + 100, 480, 60), "<color=#ff4f9a>no screenshot (the frame read blank)</color>", SoUi.Label);
            var lv = director ? director.Levels : null;
            string lname = lv != null && lv.Current >= 0 && lv.Current < lv.Levels.Count ? lv.Levels[lv.Current].Name : "";
            SoUi.Text(new Rect(card.x + 540, card.y + 100, 470, 280),
                $"Saved with the shot:\n<b>{lname}</b>\nlook {(director && director.GetComponent<SoLook>() && director.GetComponent<SoLook>().Toon ? "toon" : "lit")}, {(director && director.FreeCam ? "free cam" : "mech")}, Unity {Application.unityVersion}\n\n<size=16>to {Dir}</size>", SoUi.Label);
            SoUi.Text(new Rect(card.x + 30, card.y + 395, 200, 40), "<b>Kind</b> (optional)", SoUi.Label);
            for (int i = 0; i < Categories.Length; i++)
                if (SoUi.Chip(new Rect(card.x + 30 + i * 196, card.y + 440, 180, 52), Categories[i].ToUpperInvariant(), category == Categories[i])) category = category == Categories[i] ? "" : Categories[i];
            SoUi.Text(new Rect(card.x + 30, card.y + 505, 400, 40), "<b>What did you see?</b>", SoUi.Label);
            GUI.SetNextControlName("so-note");
            var prev = GUI.backgroundColor; GUI.backgroundColor = new Color(1f, 0.97f, 0.8f);
            var ta = new GUIStyle(SoUi.Field) { wordWrap = true, fontSize = 22 };
            note = GUI.TextArea(new Rect(card.x + 30, card.y + 545, 980, 130), note, 500, ta);
            GUI.backgroundColor = prev;
            if (GUI.GetNameOfFocusedControl() == "") GUI.FocusControl("so-note");
            SoUi.Text(new Rect(card.x + 700, card.y + 500, 310, 40), $"<color=#9aa3b8>{note.Length}/500</color>", new GUIStyle(SoUi.Label) { alignment = TextAnchor.MiddleRight });
            if (SoUi.Button(new Rect(card.x + 30, card.y + 700, 300, 70), "SEND", SoUi.Pink, 36)) Send();
            if (SoUi.Button(new Rect(card.x + 350, card.y + 700, 300, 70), "CANCEL", SoUi.Dark, 34)) Close();
        }

        void Send()
        {
            try
            {
                string p = Save(shot, note, category, "panel");
                Toast("Feedback saved: " + p);
                Debug.Log("[SailOut] feedback saved: " + p);
            }
            catch (Exception e) { Toast("Feedback failed: " + e.Message); Debug.LogError(e); }
            Close();
        }

        void OnDisable() { if (open || capturing) { open = capturing = false; SoInput.Feedback = false; SoInput.HideUi = false; SoInput.Apply(); } }
    }
}
