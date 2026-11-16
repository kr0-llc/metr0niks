using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Hardlight.Runtime.Diag
{
    // "Report a bug" in Settings > Diagnostics (the ink SettingsScreen, merge of main into the UI build: no IMGUI). Press it: the frame is
    // grabbed with the Settings screen hidden (Capturing), then Settings shows the description form (500 characters) with SAVE and CANCEL.
    // Save writes the zip (BugReport.Build) under persistentDataPath/bug-reports, opens that folder and says "Saved. Send this zip to kr0."
    // Nothing is uploaded.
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

        /// The form's text, cut to BugReport.MaxDescription.
        public string Description { get => description; set => description = BugReport.Trim(value ?? ""); }
        public bool HasShot => shot != null;
        /// The counter and the lines under the box, as the form prints them.
        public string CountLine => $"{description.Length}/{BugReport.MaxDescription}" + (shot != null ? "   screenshot attached" : "   no screenshot");
        public const string ZipLine = "The zip includes the game's log and this screenshot. Nothing is sent anywhere.";
        public static string LogLine => DiagSettings.Log ? "The zip includes your performance log." : "Tip: turn on Keep performance log, play until it happens, then report.";

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        public void Begin() { if (!Open && !Capturing) StartCoroutine(Grab()); }

        IEnumerator Grab()
        {
            Texture2D tex = null;
            try { Capturing = true; yield return null; yield return new WaitForEndOfFrame(); tex = ScreenCapture.CaptureScreenshotAsTexture(); }
            finally { Capturing = false; }                                   // the screen comes back whatever happens
            try { shot = tex != null ? tex.EncodeToPNG() : null; } catch (Exception) { shot = null; }
            if (tex != null) Destroy(tex);
            description = ""; Status = null; Open = true;
        }

        public void Cancel() { Open = false; shot = null; }
        public void OpenLogs() => OpenFolder(LogsFolder());

        public void Save()
        {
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
            DisplaySettings.Apply();
        }
    }
}
