using System;
using System.Collections;
using System.IO;
using Hardlight.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Hardlight.Lab
{
    // FoundryLab feedback (kr0 2026-12-01: "give feedback system to foundrylab like we have for sailout"). F2 grabs the frame (the lab panel hidden for the shot),
    // then a card takes a screenshot you can draw on, a kind and a note. SEND writes <timestamp>.png and <timestamp>.json (note, kind, map, mission, tuning, mech and
    // camera pose, free cam, fps, Unity version) to ~/.local/share/metr0niks-foundrylab/feedback/ (env FOUNDRYLAB_FEEDBACK_DIR), where
    // `npm run foundrylab:feedback` lists them for Claude. Never sent over the network. Modelled on SailOut's SoFeedback; Hardlight's own in-game form (BugReport)
    // is untouched.
    public sealed class FoundryLabFeedback : MonoBehaviour
    {
        public static readonly string[] Kinds = { "layout", "look", "mission", "feel", "bug", "idea" };

        public static string Dir
        {
            get
            {
                var env = Environment.GetEnvironmentVariable("FOUNDRYLAB_FEEDBACK_DIR");
                if (!string.IsNullOrEmpty(env)) return env;
                string home = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);   // ~/.local/share on Linux
                if (string.IsNullOrEmpty(home)) home = Path.GetDirectoryName(Application.persistentDataPath) ?? Application.persistentDataPath;
                return Path.Combine(home, "metr0niks-foundrylab", "feedback");
            }
        }

        [Serializable]
        class Report
        {
            public string id, time, status = "new", category, note, map, mission, unity, screenshot, source;
            public int tuning, width, height;
            public bool freeCam, god, marked;
            public float[] camPos, camRot, mechPos, mechRot;
            public float fps, clock;
        }

        public FoundryLabApp App;
        public bool Busy => open || capturing;
        public bool HideUi { get; private set; }

        Texture2D shot; Color32[] orig; Vector2? last;
        bool includeShot = true, marked, open, capturing;
        int ink;
        string note = "", category = "", toast = "";
        float toastUntil;
        static readonly Color32[] Inks = { new Color32(255, 79, 154, 255), new Color32(92, 242, 255, 255), new Color32(255, 214, 64, 255) };
        static readonly string[] InkNames = { "Pink", "Cyan", "Yellow" };

        void Update()
        {
            var k = Keyboard.current; if (k == null) return;
            if (k.f2Key.wasPressedThisFrame && !Busy) StartCoroutine(Grab());
            else if (open && k.escapeKey.wasPressedThisFrame) Close();
        }

        IEnumerator Grab()
        {
            capturing = true; HideUi = true; App?.SetMuted(true);
            yield return null;
            yield return new WaitForEndOfFrame();
            var t = Fit(Capture());
            HideUi = false;
            if (shot) Destroy(shot);
            shot = t; note = ""; category = ""; includeShot = true; marked = false; last = null;
            orig = shot ? shot.GetPixels32() : null;
            capturing = false; open = true;
        }

        static Texture2D Capture(int maxW = 1600)
        {
            Texture2D tex = null;
            try { tex = ScreenCapture.CaptureScreenshotAsTexture(); } catch { }
            if (tex == null || Flat(tex)) { if (tex) Destroy(tex); tex = CameraShot(maxW); }
            return tex;
        }

        static Texture2D Fit(Texture2D t, int maxW = 1920)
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
            var cam = Camera.main; if (!cam) return null;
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
            open = false; App?.SetMuted(false);
            if (shot) { Destroy(shot); shot = null; }
        }

        void OnDisable() { if (open || capturing) { open = capturing = false; HideUi = false; App?.SetMuted(false); } }
        void OnDestroy() { if (shot) Destroy(shot); }

        // ---- saving

        static string NewId()
        {
            string id = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            Directory.CreateDirectory(Dir);
            string b = id; int n = 2;
            while (File.Exists(Path.Combine(Dir, id + ".json"))) id = b + "-" + n++;
            return id;
        }

        string Save(Texture2D tex, string text, string kind, string source, bool wasMarked)
        {
            string id = NewId(), png = Path.Combine(Dir, id + ".png"), json = Path.Combine(Dir, id + ".json");
            if (tex != null) File.WriteAllBytes(png, tex.EncodeToPNG());
            var cam = Camera.main; var run = HlRunner.Instance; var raid = run != null ? run.Raid : null;
            var m = raid != null && raid.Mechs.Count > 0 ? raid.Mechs[0] : null;
            var r = new Report
            {
                id = id, time = DateTime.Now.ToString("o"), category = kind ?? "", note = text ?? "", source = source,
                map = App != null ? App.MapName : "", mission = App != null ? App.MissionName : "", tuning = App != null ? App.Tuning : 0,
                god = App != null && App.God, freeCam = App != null && App.FreeCam,
                unity = Application.unityVersion, screenshot = tex != null ? id + ".png" : "", marked = wasMarked, width = Screen.width, height = Screen.height,
                camPos = cam ? V(cam.transform.position) : null, camRot = cam ? V(cam.transform.eulerAngles) : null,
                mechPos = m != null ? V(new Vector3(m.X, m.Y, m.Z)) : null, mechRot = m != null ? V(new Vector3(0, m.Aim * Mathf.Rad2Deg, 0)) : null,
                fps = 1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime), clock = raid != null ? raid.Clock : 0f,
            };
            File.WriteAllText(json, JsonUtility.ToJson(r, true));
            return json;
        }

        static float[] V(Vector3 v) => new[] { Mathf.Round(v.x * 100) / 100, Mathf.Round(v.y * 100) / 100, Mathf.Round(v.z * 100) / 100 };

        // ---- card

        void OnGUI()
        {
            if (HideUi) return;
            LabUi.Begin(out float w, out float h);
            if (Time.unscaledTime < toastUntil && !open) { GUI.Box(new Rect(8, h - 44, Mathf.Min(w - 16, 900), 32), GUIContent.none); GUI.Label(new Rect(16, h - 40, Mathf.Min(w - 32, 880), 28), "<color=#5cf2ff>" + toast + "</color>"); }
            if (!open) return;
            GUI.Box(new Rect(0, 0, w, h), GUIContent.none);
            var card = new Rect(w / 2 - 400, Mathf.Max(8, h / 2 - 270), 800, 540);
            GUI.Box(card, GUIContent.none);
            GUILayout.BeginArea(new Rect(card.x + 14, card.y + 10, card.width - 28, card.height - 20));
            GUILayout.Label("<b>SEND FEEDBACK</b>   F2 opens it, Esc closes it");
            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical(GUILayout.Width(440));
            if (shot)
            {
                float pw = 436, ph = pw * shot.height / shot.width;
                var tr = GUILayoutUtility.GetRect(pw, ph);
                var pc = GUI.color; if (!includeShot) GUI.color = new Color(1, 1, 1, 0.25f);
                GUI.DrawTexture(tr, shot, ScaleMode.ScaleToFit, false);
                GUI.color = pc;
                if (includeShot) Draw(tr);
            }
            else GUILayout.Label("<color=#ff4f9a>no screenshot (the frame read blank)</color>");
            GUILayout.EndVertical();
            GUILayout.BeginVertical();
            includeShot = GUILayout.Toggle(includeShot, "Include the screenshot");
            if (includeShot)
            {
                GUILayout.Label("Mark it: drag on the picture");
                GUILayout.BeginHorizontal();
                for (int i = 0; i < Inks.Length; i++) if (GUILayout.Toggle(ink == i, InkNames[i], "Button")) ink = i;
                GUILayout.EndHorizontal();
                if (marked && GUILayout.Button("Clear marks")) { shot.SetPixels32(orig); shot.Apply(); marked = false; }
            }
            GUILayout.Space(6);
            GUILayout.Label("Saved with it: " + (App != null ? App.MapName + " · " + App.MissionName + " · tuning " + App.Tuning + (App.FreeCam ? " · free cam" : "") : ""));
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            GUILayout.Label("Kind (optional)");
            GUILayout.BeginHorizontal();
            foreach (var k in Kinds) if (GUILayout.Toggle(category == k, k, "Button")) category = k; else if (category == k) category = "";
            GUILayout.EndHorizontal();
            GUILayout.Label("What did you see?");
            GUI.SetNextControlName("fl-note");
            note = GUILayout.TextArea(note, 500, GUILayout.Height(96));
            if (GUI.GetNameOfFocusedControl() == "") GUI.FocusControl("fl-note");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("SEND", GUILayout.Height(34))) Send();
            if (GUILayout.Button("CANCEL", GUILayout.Height(34))) Close();
            GUILayout.Label(note.Length + "/500");
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        // Pen strokes on the screenshot itself: a round brush stamped along the drag.
        void Draw(Rect tr)
        {
            var e = Event.current;
            if (e.type == EventType.MouseUp) { last = null; return; }
            if ((e.type != EventType.MouseDown && e.type != EventType.MouseDrag) || e.button != 0 || !tr.Contains(e.mousePosition)) return;
            // the picture is drawn aspect-fit inside tr: its own rect
            float sa = (float)shot.width / shot.height, ra = tr.width / tr.height;
            var img = ra > sa ? new Rect(tr.x + (tr.width - tr.height * sa) / 2, tr.y, tr.height * sa, tr.height) : new Rect(tr.x, tr.y + (tr.height - tr.width / sa) / 2, tr.width, tr.width / sa);
            if (!img.Contains(e.mousePosition)) return;
            var px = new Vector2((e.mousePosition.x - img.x) / img.width * shot.width, (1f - (e.mousePosition.y - img.y) / img.height) * shot.height);
            var from = e.type == EventType.MouseDown || last == null ? px : last.Value;
            int rad = Mathf.Max(3, shot.width / 220);
            var buf = shot.GetPixels32();
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(from, px) / (rad * 0.5f)));
            for (int s = 0; s <= steps; s++)
            {
                var c = Vector2.Lerp(from, px, s / (float)steps);
                for (int y = -rad; y <= rad; y++)
                    for (int x = -rad; x <= rad; x++)
                    {
                        if (x * x + y * y > rad * rad) continue;
                        int ix = (int)c.x + x, iy = (int)c.y + y;
                        if (ix < 0 || iy < 0 || ix >= shot.width || iy >= shot.height) continue;
                        buf[iy * shot.width + ix] = Inks[ink];
                    }
            }
            shot.SetPixels32(buf); shot.Apply(false);
            last = px; marked = true; e.Use();
        }

        void Send()
        {
            try
            {
                string p = Save(includeShot ? shot : null, note, category, "panel", includeShot && marked);
                toast = "Feedback saved: " + p; toastUntil = Time.unscaledTime + 6f;
                Debug.Log("[FoundryLab] feedback saved: " + p);
            }
            catch (Exception e) { toast = "Feedback failed: " + e.Message; toastUntil = Time.unscaledTime + 6f; Debug.LogError(e); }
            Close();
        }
    }
}
