using System;
using System.Collections;
using System.IO;
using Hardlight.Sim;
using Hardlight.Web;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Hardlight.Runtime.Diag
{
    // "Report a bug" in Settings > Diagnostics (the ink SettingsScreen, merge of main into the UI build: no IMGUI). Press it: the frame is
    // grabbed with the Settings screen hidden (Capturing), cut to 1280 px wide and kept on screen for one dragged box, then Settings shows the
    // description form (500 characters) with SEND and CANCEL. SEND posts the text, box, build, system text, raid context and the PNG to
    // /api/feedback on every build (TDD-D44). On the web "Sent" or "Not sent (text kept)". On desktop a post with no address or a failed one is
    // written to the FeedbackOutbox and says "Saved, sends when online" (kr0 2026-11-18: hit submit, pull it later); the outbox retries on its own.
    // F2 or a typed ? opens the form from anywhere on every build (GDD-D139) and pauses the raid under it,
    // in co-op for everyone (HlGame.SetPaused asks the room); closing the form resumes what it paused.
    public sealed class BugReportPanel : MonoBehaviour
    {
        /// True for the frame the screenshot is taken: the Settings screen draws nothing.
        public static bool Capturing { get; private set; }
        public static BugReportPanel Instance { get; private set; }
        /// A host with no HlGame (the Hardlight Lab) draws this form itself: F2 leaves it open, and the screenshot is kept for its box. LabJson adds the host's context to the post.
        public static bool OwnForm; public static Func<string> LabJson;

        public bool Open { get; private set; }
        public int FormId { get; private set; }   // counts the forms opened: the Settings page fills each one once
        public string Status { get; private set; }
        // Status is "<sentence>: <path>"; the sentence wraps as a label, the path sits in a read-only field (selectable, to copy)
        public string StatusHead { get { if (string.IsNullOrEmpty(Status)) return ""; int i = Status.IndexOf(": ", StringComparison.Ordinal); return i < 0 ? Status : Status.Substring(0, i + 1); } }
        public string StatusPath { get { if (string.IsNullOrEmpty(Status)) return ""; int i = Status.IndexOf(": ", StringComparison.Ordinal); return i < 0 ? "" : Status.Substring(i + 2); } }
        string description = "";
        byte[] shot;
        Texture2D shotTex;                       // web only: the (downscaled) picture the form shows and the box is dragged on
        int sendId; bool sending, fromHotkey, watching, pausedByUs; float holdUntil;   // fromHotkey: F2 or ? is opening or holding the form
        /// True for a moment after a successful send, so the F2 path can show "Sent" before it closes Settings.
        public bool Holding => Time.unscaledTime < holdUntil;
        public const float SentHold = 1.5f;

        /// The one box dragged on the screenshot (web form), 0..1 of the image from the top left.
        public FeedbackBox Box;
        public Texture2D ShotTexture => shotTex;
        public bool Sending => sending;
        public const string WebLine = "Sent with this screenshot, your build, system info and where your mech stands.";
        /// What the form says it sends and where: the web player posts to its own page's server; a desktop build to the hosted intake (queued until it can).
        public static string SendLine => Application.platform == RuntimePlatform.WebGLPlayer || HlWeb.BaseUrl.Length == 0 ? WebLine
            : "Sent to " + HlWeb.BaseUrl.Replace("https://", "").Replace("http://", "") + " with this screenshot, your build, system info and where your mech stands.";

        /// The form's text, cut to BugReport.MaxDescription.
        public string Description { get => description; set => description = BugReport.Trim(value ?? ""); }
        public bool HasShot => shot != null;
        /// The counter and the lines under the box, as the form prints them.
        public string CountLine => $"{description.Length}/{BugReport.MaxDescription}" + (shot != null ? "   screenshot attached" : "   no screenshot");
        public static string LogLine => "";

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; ClearTex(); Hook(null); }
        void OnDisable() => Hook(null);

        // ? arrives as typed text (Keyboard.onTextInput), so any layout's ? works, wherever the key sits
        Keyboard hooked; bool typedQuestion;
        void Hook(Keyboard k)
        {
            if (hooked == k) return;
            if (hooked != null) hooked.onTextInput -= OnText;
            hooked = k;
            if (hooked != null) hooked.onTextInput += OnText;
        }
        void OnText(char c) { if (c == '?') typedQuestion = true; }

        void Update()
        {
            var k = Keyboard.current;
            Hook(k);
            bool f2 = FeedbackHotkey.AnyF2();
            bool q = typedQuestion; typedQuestion = false;
            bool console = HlGame.DevConsoleOpen != null && HlGame.DevConsoleOpen();
            bool typing = FeedbackHotkey.TextFieldFocused();
            HealStuckHotkey();
            // kr0 2026-12-01: F2 opens the form on every screen. F2 types nothing, so a focused text field (the lobby's join box) never blocks it.
            if (FeedbackHotkey.WantsF2(f2, console) || (q && FeedbackHotkey.Wants('?', typing, console, Open)))
                if (!Open && !Capturing && !sending && !fromHotkey) StartCoroutine(FromHotkey());
            Poll();
            WatchHotkey();
        }

        void ClearTex() { if (shotTex != null) { Destroy(shotTex); shotTex = null; } }

        public void Begin() { if (!Open && !Capturing) StartCoroutine(Grab()); }

        IEnumerator Grab()
        {
            Texture2D tex = null;
            try
            {
                Capturing = true; yield return null; yield return new WaitForEndOfFrame(); tex = ScreenCapture.CaptureScreenshotAsTexture();
                // the WebGL back buffer can read back blank (one flat colour): draw the raid camera into a texture instead
                if (tex == null || ShotCheck.Flat(tex)) { if (tex != null) Destroy(tex); tex = CameraShot(); }
            }
            finally { Capturing = false; }                                   // the screen comes back whatever happens
            ClearTex();
            if (tex != null) tex = Fit(tex);
            try { shot = tex != null ? tex.EncodeToPNG() : null; } catch (Exception) { shot = null; }
            shotTex = tex;
            description = ""; Status = null; Box = default; Open = true; FormId++;
        }

        // The raid camera (or the main one) drawn into a texture at screen size: no UI, but the world the player saw.
        static Texture2D CameraShot()
        {
            var run = HlRunner.Instance; var cam = run != null && run.Cam != null ? run.Cam : Camera.main;
            if (cam == null || Screen.width <= 0 || Screen.height <= 0) return null;
            int w = Screen.width, h = Screen.height;
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32); var prevTarget = cam.targetTexture; var prev = RenderTexture.active;
            try
            {
                var req = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = rt };
                if (UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(cam, req)) UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam, req);
                else { cam.targetTexture = rt; cam.Render(); }
                RenderTexture.active = rt;
                var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
                t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
                return t;
            }
            catch (Exception e) { Debug.LogWarning("[Hardlight] feedback camera shot failed: " + e.Message); return null; }
            finally { cam.targetTexture = prevTarget; RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt); }
        }

        // The picture at most ShotSize.MaxWidth wide (a 4K frame as base64 PNG would pass the server's 6 MB cap). Scaled on the CPU, on the
        // bytes as captured: the GPU blit this replaced encoded the colours twice and washed every large Editor shot out (feedback V1).
        static Texture2D Fit(Texture2D tex)
        {
            ShotSize.Fit(tex.width, tex.height, out int w, out int h);
            if (w == tex.width && h == tex.height) return tex;
            byte[] src;
            try
            {
                if (tex.format != TextureFormat.RGBA32) { var c = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false); c.SetPixels32(tex.GetPixels32()); c.Apply(false); Destroy(tex); tex = c; }
                src = tex.GetRawTextureData();
            }
            catch (Exception) { return tex; }
            var bytes = ShotSize.Downscale(src, tex.width, tex.height, w, h);
            if (bytes == null) return tex;
            var small = new Texture2D(w, h, TextureFormat.RGBA32, false);
            small.LoadRawTextureData(bytes); small.Apply(false);
            Destroy(tex); return small;
        }

        // F2 or ?: grab the frame, then open Settings on the form. The raid pauses under it (GDD-D139): solo the sim stands still; co-op
        // asks the room to pause for everyone (a refused pause keeps the menu open on a running raid with my mech muted, as before).
        // Closing the form (or Esc) resumes what it paused (WatchHotkey).
        // A hotkey open whose coroutine was stopped part way (its object switched off, an exception in a screen it opened) would leave fromHotkey
        // set and F2 dead until a restart: after a few seconds with no grab, no form and no watch, it lets go.
        float hotkeySince;
        void HealStuckHotkey()
        {
            if (FeedbackHotkey.Stuck(fromHotkey, Capturing, Open, watching, Time.unscaledTime - hotkeySince)) { fromHotkey = false; Debug.LogWarning("[Hardlight] feedback hotkey was stuck: reset"); }
        }

        IEnumerator FromHotkey()
        {
            fromHotkey = true; hotkeySince = Time.unscaledTime;
            yield return Grab();
            var run = HlRunner.Instance; var game = run != null ? run.Game : null;
            if (game == null) { fromHotkey = false; if (!OwnForm) Cancel(); yield break; }
            pausedByUs = false;
            if (game.Phase == Phase.Raid && !game.IsPaused && !game.RaidEnded) { game.SetPaused(true); pausedByUs = true; }   // SetPaused asks the room only for a standing pilot (EX-6)
            HlCursor.Free(); Cursor.visible = true;
            game.SettingsOpen = true;
            watching = true;   // from here, the form closing puts things back
        }

        void WatchHotkey()
        {
            if (!watching) return;
            var run = HlRunner.Instance; var game = run != null ? run.Game : null;
            bool settingsOpen = game != null && game.SettingsOpen;
            if ((Open || Holding) && settingsOpen) return;
            fromHotkey = false; watching = false;
            if (Open) Cancel();
            if (game == null) return;
            if (settingsOpen) game.SettingsOpen = false;
            if (pausedByUs && game.Phase == Phase.Raid && game.IsPaused) game.EndFormPause();   // co-op: resumes only a pause this pilot made (review 7)
            else if (game.Phase == Phase.Raid && !game.IsPaused) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
            pausedByUs = false;
        }

        public void Cancel() { Open = false; shot = null; ClearTex(); Box = default; }
        public void OpenLogs() => OpenFolder(LogsFolder());

        FeedbackPost.Context Context()
        {
            var run = HlRunner.Instance; var game = run != null ? run.Game : null; var raid = run != null ? run.Raid : null;
            if (raid == null || game == null || game.Phase != Phase.Raid) return default;
            var c = new FeedbackPost.Context { InRaid = true, Level = raid.LevelNo, RaidSeed = raid.Seed, DistrictSeed = HlTune.Seed, Tick = raid.Tick };
            int i = Mathf.Clamp(run.LocalIdx, 0, raid.Mechs.Count - 1);
            if (i >= 0 && i < raid.Mechs.Count) { c.MechX = raid.Mechs[i].X; c.MechZ = raid.Mechs[i].Z; }
            return c;
        }

        // Post the form. The result comes through Poll: Sent closes the form. Not sent keeps it and its text on the web; on desktop the post is
        // queued in the FeedbackOutbox (no address, or the send failed) and the form closes on "Saved, sends when online".
        string pendingJson;
        public void Save()
        {
            if (sending) return;
            pendingJson = FeedbackPost.Build(Hardlight.Netplay.HlBuild.Id, HlWeb.Uid, description, Box, BugReport.SystemText(), Context(), HlWeb.Base64(shot), LabJson?.Invoke());
            sendId = HlWeb.PostFeedback(pendingJson);
            if (sendId <= 0) { if (HlWeb.FeedbackQueues) Queue(); else Status = "Not sent (text kept)"; return; }
            sending = true; Status = "Sending...";
        }

        void Queue()
        {
            try { FeedbackOutbox.Default.Enqueue(pendingJson, DateTime.Now); }
            catch (Exception e) { Status = "Not saved (text kept)"; Debug.LogWarning("[Hardlight] feedback outbox: " + e.Message); return; }
            Done("Saved, sends when online");
        }

        void Done(string status) { Status = status; holdUntil = Time.unscaledTime + SentHold; Open = false; shot = null; ClearTex(); Box = default; pendingJson = null; }

        /// Reads the pending post's outcome (called every frame; tests call it after Save).
        public void Poll()
        {
            if (!sending) return;
            int st = HlWeb.Sink.Status(sendId);
            if (st == 1) { sending = false; Done("Sent"); }
            else if (st == 2) { sending = false; if (HlWeb.FeedbackQueues) Queue(); else Status = "Not sent (text kept)"; }
        }

        static string LogsFolder()
        {
            var p = BugReport.PlayerLogPath;
            var d = p != null ? Path.GetDirectoryName(p) : null;
            return !string.IsNullOrEmpty(d) && Directory.Exists(d) ? d : Application.persistentDataPath;
        }

        static void OpenFolder(string dir)
        {
            try { Directory.CreateDirectory(dir); Application.OpenURL(new Uri(dir).AbsoluteUri); }
            catch (Exception e) { Debug.LogWarning("[Hardlight] could not open " + dir + ": " + e.Message); }
        }
    }

    // The ? hotkey's guard (GDD-D139): a typed ? opens the feedback form unless the player is typing (a uGUI text field has focus: the seed
    // or name field, the form's own box), the IMGUI dev console is open, or the form is already open.
    public static class FeedbackHotkey
    {
        public static bool Wants(char ch, bool textFieldFocused, bool consoleOpen, bool formOpen) => ch == '?' && !textFieldFocused && !consoleOpen && !formOpen;
        /// F2 opens the form on every screen: only the dev console (which takes every key) holds it back; a focused text field does not (F2 types nothing).
        public static bool WantsF2(bool f2Pressed, bool consoleOpen) => f2Pressed && !consoleOpen;
        /// A hotkey open that never reached the form or its watch (the coroutine was stopped) for longer than StuckAfter seconds.
        public static bool Stuck(bool fromHotkey, bool capturing, bool formOpen, bool watching, float since) => fromHotkey && !capturing && !formOpen && !watching && since > StuckAfter;
        public const float StuckAfter = 3f;
        /// F2 on any keyboard this frame (a second keyboard device, such as a gaming keyboard's macro pad, can be Keyboard.current).
        public static bool AnyF2()
        {
            var cur = Keyboard.current;
            if (cur != null && cur.f2Key.wasPressedThisFrame) return true;
            var all = InputSystem.devices;
            for (int i = 0; i < all.Count; i++) if (all[i] is Keyboard kb && kb != cur && kb.f2Key.wasPressedThisFrame) return true;
            return false;
        }

        /// A uGUI InputField holds the keyboard focus now.
        /// A host with its own IMGUI text fields (the Lab) says here when one has the keyboard.
        public static System.Func<bool> ExtraFocus;
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { ExtraFocus = null; BugReportPanel.OwnForm = false; BugReportPanel.LabJson = null; Hardlight.Web.HlWeb.Surface = null; }

        public static bool TextFieldFocused()
        {
            if (ExtraFocus != null && ExtraFocus()) return true;
            var es = UnityEngine.EventSystems.EventSystem.current;
            var go = es != null ? es.currentSelectedGameObject : null;
            if (go == null) return false;
            var f = go.GetComponent<UnityEngine.UI.InputField>();
            return f != null && f.isFocused;
        }
    }

    // A captured frame that is one flat colour (the WebGL back buffer read after it was cleared) is no screenshot.
    public static class ShotCheck
    {
        public static bool Flat(Texture2D t)
        {
            if (t == null || t.width <= 0 || t.height <= 0) return true;
            try
            {
                var px = new Color32[25];
                for (int j = 0, i = 0; j < 5; j++) for (int k = 0; k < 5; k++, i++) px[i] = t.GetPixel((int)((k + 0.5f) / 5f * t.width), (int)((j + 0.5f) / 5f * t.height));
                return Flat(px);
            }
            catch (Exception) { return false; }   // not readable: trust it
        }

        /// Every sample within 2 levels of the first: a blank picture.
        public static bool Flat(Color32[] px)
        {
            if (px == null || px.Length == 0) return true;
            var a = px[0];
            foreach (var p in px) if (Math.Abs(p.r - a.r) > 2 || Math.Abs(p.g - a.g) > 2 || Math.Abs(p.b - a.b) > 2) return false;
            return true;
        }
    }

    // Puts the diagnostics on the game object (HlGame.LoadSettings calls it once) and the display settings on the screen.
    public static class DiagHost
    {
        public static void Ensure(GameObject go)
        {
            if (go.GetComponent<PerfOverlay>() == null) go.AddComponent<PerfOverlay>();
            if (go.GetComponent<DiagLog>() == null) go.AddComponent<DiagLog>();
            if (go.GetComponent<BugReportPanel>() == null) go.AddComponent<BugReportPanel>();
            if (go.GetComponent<WebHost>() == null) go.AddComponent<WebHost>();
            DisplaySettings.Apply();
        }
    }
}
