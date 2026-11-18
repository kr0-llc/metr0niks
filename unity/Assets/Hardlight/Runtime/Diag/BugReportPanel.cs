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
    // grabbed with the Settings screen hidden (Capturing), then Settings shows the description form (500 characters) with SAVE and CANCEL.
    // Save writes the zip (BugReport.Build) under persistentDataPath/bug-reports, opens that folder and says "Saved. Send this zip to kr0."
    // Nothing is uploaded on desktop. On the WebGL player (HlWeb.Enabled, TDD-D44) the screenshot is cut to 1280 px wide and kept on screen for
    // one dragged box, F2 opens the form from anywhere (a solo raid pauses under it), and SAVE posts the text, box, build, system text, raid
    // context and the PNG to /api/feedback ("Sent" or "Not sent (text kept)") instead of writing the zip.
    public sealed class BugReportPanel : MonoBehaviour
    {
        /// True for the frame the screenshot is taken: the Settings screen draws nothing.
        public static bool Capturing { get; private set; }
        public static BugReportPanel Instance { get; private set; }

        public bool Open { get; private set; }
        public string Status { get; private set; }
        // Status is "<sentence>: <path>"; the sentence wraps as a label, the path sits in a read-only field (selectable, to copy)
        public string StatusHead { get { if (string.IsNullOrEmpty(Status)) return ""; int i = Status.IndexOf(": ", StringComparison.Ordinal); return i < 0 ? Status : Status.Substring(0, i + 1); } }
        public string StatusPath { get { if (string.IsNullOrEmpty(Status)) return ""; int i = Status.IndexOf(": ", StringComparison.Ordinal); return i < 0 ? "" : Status.Substring(i + 2); } }
        string description = "";
        byte[] shot;
        Texture2D shotTex;                       // web only: the (downscaled) picture the form shows and the box is dragged on
        int sendId; bool sending, fromHotkey, pausedByUs; float holdUntil;
        /// True for a moment after a successful send, so the F2 path can show "Sent" before it closes Settings.
        public bool Holding => Time.unscaledTime < holdUntil;
        public const float SentHold = 1.5f;

        /// The one box dragged on the screenshot (web form), 0..1 of the image from the top left.
        public FeedbackBox Box;
        public Texture2D ShotTexture => shotTex;
        public bool Sending => sending;
        public const string WebLine = "Sent with this screenshot, your build, system info and where your mech stands.";

        /// The form's text, cut to BugReport.MaxDescription.
        public string Description { get => description; set => description = BugReport.Trim(value ?? ""); }
        public bool HasShot => shot != null;
        /// The counter and the lines under the box, as the form prints them.
        public string CountLine => $"{description.Length}/{BugReport.MaxDescription}" + (shot != null ? "   screenshot attached" : "   no screenshot");
        public const string ZipLine = "The zip includes the game's log and this screenshot. Nothing is sent anywhere.";
        public static string LogLine => DiagSettings.Log ? "The zip includes your performance log." : "Tip: turn on Keep performance log, play until it happens, then report.";

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; ClearTex(); }

        void Update()
        {
            if (HlWeb.Enabled)
            {
                var k = Keyboard.current;
                if (k != null && k.f2Key.wasPressedThisFrame && !Open && !Capturing && !sending) StartCoroutine(FromHotkey());
            }
            Poll();
            WatchHotkey();
        }

        void ClearTex() { if (shotTex != null) { Destroy(shotTex); shotTex = null; } }

        public void Begin() { if (!Open && !Capturing) StartCoroutine(Grab()); }

        IEnumerator Grab()
        {
            Texture2D tex = null;
            try { Capturing = true; yield return null; yield return new WaitForEndOfFrame(); tex = ScreenCapture.CaptureScreenshotAsTexture(); }
            finally { Capturing = false; }                                   // the screen comes back whatever happens
            ClearTex();
            if (HlWeb.Enabled && tex != null) tex = Fit(tex);
            try { shot = tex != null ? tex.EncodeToPNG() : null; } catch (Exception) { shot = null; }
            if (HlWeb.Enabled) shotTex = tex; else if (tex != null) Destroy(tex);
            description = ""; Status = null; Box = default; Open = true;
        }

        // The picture at most ShotSize.MaxWidth wide (a 4K frame as base64 PNG would pass the server's 6 MB cap).
        static Texture2D Fit(Texture2D tex)
        {
            ShotSize.Fit(tex.width, tex.height, out int w, out int h);
            if (w == tex.width && h == tex.height) return tex;
            var rt = RenderTexture.GetTemporary(w, h, 0); var prev = RenderTexture.active;
            try
            {
                Graphics.Blit(tex, rt); RenderTexture.active = rt;
                var small = new Texture2D(w, h, TextureFormat.RGBA32, false);
                small.ReadPixels(new Rect(0, 0, w, h), 0, 0); small.Apply();
                Destroy(tex); return small;
            }
            finally { RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt); }
        }

        // F2 (web): grab the frame, then open Settings on the form. A solo raid pauses under it (the sim stands still, the cursor is free);
        // co-op cannot pause, so it runs on. Closing the form (or Esc) puts both back (WatchHotkey).
        IEnumerator FromHotkey()
        {
            yield return Grab();
            var run = HlRunner.Instance; var game = run != null ? run.Game : null;
            if (game == null) { Cancel(); yield break; }
            fromHotkey = true; pausedByUs = false;
            if (game.Phase == Phase.Raid && !run.NetLive && !game.IsPaused) { game.SetPaused(true); pausedByUs = true; }
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            if (run.NetLive) run.DevMuted = true;
            game.SettingsOpen = true;
        }

        void WatchHotkey()
        {
            if (!fromHotkey) return;
            var run = HlRunner.Instance; var game = run != null ? run.Game : null;
            bool settingsOpen = game != null && game.SettingsOpen;
            if (run != null && run.NetLive) run.DevMuted = true;   // co-op cannot pause: typing must not drive the mech (HlGame rewrites InputMuted every frame, DevMuted is the dev console's flag)
            if ((Open || Holding) && settingsOpen) return;
            fromHotkey = false;
            if (run != null && run.DevMuted && run.NetLive) { run.DevMuted = false; run.Input.ClearLatched(); }
            if (Open) Cancel();
            if (game == null) return;
            if (settingsOpen) game.SettingsOpen = false;
            if (pausedByUs) game.SetPaused(false);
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

        // Web: post the form. The result comes through Poll: Sent closes the form, Not sent keeps it and its text.
        void SaveWeb()
        {
            if (sending) return;
            string json = FeedbackPost.Build(Hardlight.Netplay.HlBuild.Id, HlWeb.Uid, description, Box, BugReport.SystemText(), Context(), HlWeb.Base64(shot));
            sendId = HlWeb.PostFeedback(json);
            if (sendId <= 0) { Status = "Not sent (text kept)"; return; }
            sending = true; Status = "Sending...";
        }

        /// Reads the pending post's outcome (called every frame; tests call it after Save).
        public void Poll()
        {
            if (!sending) return;
            int st = HlWeb.Sink.Status(sendId);
            if (st == 1) { sending = false; Status = "Sent. Thank you."; holdUntil = Time.unscaledTime + SentHold; Open = false; shot = null; ClearTex(); Box = default; }
            else if (st == 2) { sending = false; Status = "Not sent (text kept)"; }
        }

        public void Save()
        {
            if (HlWeb.Enabled) { SaveWeb(); return; }
            try
            {
                var path = BugReport.Build(BugReport.Dir, new BugReport.Input
                {
                    Description = description, SystemText = BugReport.SystemText(), Settings = BugReport.SettingsNow(), Screenshot = shot,
                    PlayerLog = BugReport.PlayerLogPath, PlayerPrevLog = BugReport.PlayerPrevLogPath,
                    PerfLogOn = DiagSettings.Log, PerfLogDir = DiagLog.Dir, BuildId = Hardlight.Netplay.HlBuild.Id, Now = DateTime.Now,
                });
                bool zip = path.EndsWith(".zip", StringComparison.OrdinalIgnoreCase);
                Status = (zip ? "Saved. Send this zip to kr0: " : "Saved as a folder (the zip failed). Zip it and send it to kr0: ") + path;   // the full path: findable when the folder does not open
                Debug.Log("[Hardlight] bug report saved: " + path);
                Open = false; shot = null;
                OpenFolder(BugReport.Dir);
            }
            catch (Exception e) { Status = "Not saved (text kept): " + e.Message; }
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
