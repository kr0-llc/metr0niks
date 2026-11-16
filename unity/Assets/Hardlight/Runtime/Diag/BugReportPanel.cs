using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Hardlight.Runtime.Diag
{
    // "Report a bug" in Settings > Diagnostics. Press it: the frame is grabbed with the settings drawer hidden (Capturing, the LabPanel
    // pattern), then the drawer turns into a description box (500 characters) with Save and Cancel. Save writes the zip (BugReport.Build)
    // under persistentDataPath/bug-reports, opens that folder and says "Saved. Send this zip to kr0." Nothing is uploaded.
    public sealed class BugReportPanel : MonoBehaviour
    {
        /// True for the frame the screenshot is taken: the settings drawer draws nothing.
        public static bool Capturing { get; private set; }
        public static BugReportPanel Instance { get; private set; }

        public bool Open { get; private set; }
        public string Status { get; private set; }
        // Status is "<sentence>: <path>"; the sentence wraps as a label, the path sits in a width-clamped field
        string StatusHead { get { int i = Status.IndexOf(": ", StringComparison.Ordinal); return i < 0 ? Status : Status.Substring(0, i + 1); } }
        string StatusPath { get { int i = Status.IndexOf(": ", StringComparison.Ordinal); return i < 0 ? "" : Status.Substring(i + 2); } }
        string description = "";
        byte[] shot;

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        public void Begin() { if (!Open && !Capturing) StartCoroutine(Grab()); }

        IEnumerator Grab()
        {
            Texture2D tex = null;
            try { Capturing = true; yield return null; yield return new WaitForEndOfFrame(); tex = ScreenCapture.CaptureScreenshotAsTexture(); }
            finally { Capturing = false; }                                   // the drawer comes back whatever happens
            try { shot = tex != null ? tex.EncodeToPNG() : null; } catch (Exception) { shot = null; }
            if (tex != null) Destroy(tex);
            description = ""; Status = null; Open = true;
        }

        /// Settings > Diagnostics rows (always drawn under the settings).
        public void DiagnosticsRows()
        {
            if (GUILayout.Button("Report a bug")) Begin();
            if (GUILayout.Button("Open logs folder")) OpenFolder(LogsFolder());
            if (!string.IsNullOrEmpty(Status)) { GUILayout.Label(StatusHead); GUILayout.TextField(StatusPath, GUILayout.Width(Ui.SettingsModal.W - 60f)); }   // the path is selectable (to copy) and clipped to the drawer: a long path must not widen the scroll view
        }

        /// The report form; drawn in place of the settings while Open. Returns true while it owns the drawer.
        public bool FormGui()
        {
            if (!Open) return false;
            GUILayout.Label("REPORT A BUG");
            GUILayout.Label("What happened? What were you doing just before?");
            description = BugReport.Trim(GUILayout.TextArea(description, BugReport.MaxDescription, GUILayout.MinHeight(120)));
            GUILayout.Label($"{description.Length}/{BugReport.MaxDescription}" + (shot != null ? "   screenshot attached" : "   no screenshot"));
            GUILayout.Label("The zip includes the game's log and this screenshot. Nothing is sent anywhere.");
            GUILayout.Label(DiagSettings.Log ? "The zip includes your performance log." : "Tip: turn on Keep performance log, play until it happens, then report.");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Save")) Save();
            if (GUILayout.Button("Cancel")) { Open = false; shot = null; }
            GUILayout.EndHorizontal();
            return true;
        }

        void Save()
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
