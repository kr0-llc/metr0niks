using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace Hardlight.Runtime.Diag
{
    // Hardlight's helpers around the shared feedback modal (unity/Assets/Feedback; HardlightFeedback registers it): the device text a report
    // carries (no device name, no unique id), the hl.* settings, the log paths and Settings' Open logs folder, and Redact for a log line.
    public static class BugReport
    {
        public const int MaxDescription = Metr0niks.Feedback.FeedbackReport.MaxText;

        /// The settings a report may carry: hl.* prefs that describe how the game is set up. Never hl.name, hl.nettoken or hl.lastsession.
        public static readonly string[] SettingKeys =
        {
            "hl.volume", "hl.music", "hl.mouse", "hl.invertY", "hl.camera", "hl.tips",
            DisplaySettings.VSyncKey, DisplaySettings.ScaleKey, DisplaySettings.DistKey, DiagSettings.OverlayKey, DiagSettings.LogKey,
        };

        /// settings.json: only keys that start with "hl.", sorted, as a flat JSON object of strings.
        public static string SettingsJson(IDictionary<string, string> settings)
        {
            var keys = new List<string>();
            if (settings != null) foreach (var k in settings.Keys) if (k != null && k.StartsWith("hl.", StringComparison.Ordinal)) keys.Add(k);
            keys.Sort(StringComparer.Ordinal);
            var sb = new StringBuilder("{\n");
            for (int i = 0; i < keys.Count; i++)
                sb.Append("  \"").Append(Esc(keys[i])).Append("\": \"").Append(Esc(settings[keys[i]])).Append('"').Append(i < keys.Count - 1 ? ",\n" : "\n");
            return sb.Append("}\n").ToString();
        }

        static string Esc(string s)
        {
            if (s == null) return "";
            var sb = new StringBuilder(s.Length);
            foreach (char c in s)
            {
                if (c == '"' || c == '\\') sb.Append('\\').Append(c);
                else if (c < ' ') sb.Append("\\u").Append(((int)c).ToString("x4"));
                else sb.Append(c);
            }
            return sb.ToString();
        }

        public static string Trim(string description)
        {
            description = description ?? "";
            return description.Length > MaxDescription ? description.Substring(0, MaxDescription) : description;
        }

        static readonly System.Text.RegularExpressions.Regex CodeRx =
            new System.Text.RegularExpressions.Regex(@"(relay code\s*[=:]\s*)[A-Za-z0-9_-]+", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        /// A log line safe to share: the user's home folder becomes ~ (both slash styles), co-op relay codes ("relay code=", as NetSession logs them) become ****; other codes (error code: 404) stay.
        public static string Redact(string text, string home)
        {
            if (string.IsNullOrEmpty(text)) return text ?? "";
            if (!string.IsNullOrEmpty(home) && home.Length > 1)
            {
                home = home.TrimEnd('/', '\\');
                text = text.Replace(home, "~");
                var fwd = home.Replace('\\', '/'); if (fwd != home) text = text.Replace(fwd, "~");
            }
            return CodeRx.Replace(text, "$1****");
        }

        // ---- what the device says (no device name, no unique id)

        public static string SystemText()
        {
            var sb = new StringBuilder();
            float scale = DisplaySettings.RenderScale;
            sb.Append("Build: ").Append(Hardlight.Netplay.HlBuild.Id).Append('\n');
            sb.Append("Unity: ").Append(Application.unityVersion).Append('\n');
            sb.Append("Platform: ").Append(Application.platform).Append('\n');
            sb.Append("OS: ").Append(SystemInfo.operatingSystem).Append('\n');
            sb.Append("CPU: ").Append(SystemInfo.processorType).Append(", ").Append(SystemInfo.processorCount).Append(" threads, ").Append(SystemInfo.processorFrequency).Append(" MHz\n");
            sb.Append("GPU: ").Append(SystemInfo.graphicsDeviceName).Append(" (").Append(SystemInfo.graphicsDeviceVendor).Append(")\n");
            sb.Append("Graphics API: ").Append(SystemInfo.graphicsDeviceVersion).Append('\n');
            sb.Append("VRAM: ").Append(SystemInfo.graphicsMemorySize).Append(" MB\n");
            sb.Append("RAM: ").Append(SystemInfo.systemMemorySize).Append(" MB\n");
            var res = Screen.currentResolution;
            sb.Append("Screen: ").Append(res.width).Append('x').Append(res.height).Append(" @ ").Append(res.refreshRateRatio.value.ToString("0.##", CultureInfo.InvariantCulture)).Append(" Hz, dpi ").Append(Screen.dpi.ToString("0", CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("Window: ").Append(Screen.width).Append('x').Append(Screen.height).Append(", ").Append(Screen.fullScreenMode).Append('\n');
            sb.Append("Render size: ").Append(Mathf.RoundToInt(Screen.width * scale)).Append('x').Append(Mathf.RoundToInt(Screen.height * scale)).Append(" (scale ").Append(scale.ToString("0.##", CultureInfo.InvariantCulture)).Append(")\n");
            sb.Append("Render distance: ").Append(DisplaySettings.RenderDistance.ToString("0", CultureInfo.InvariantCulture)).Append(" m\n");
            sb.Append("Quality: ").Append(QualitySettings.names.Length > 0 ? QualitySettings.names[QualitySettings.GetQualityLevel()] : "?").Append('\n');
            sb.Append("VSync: ").Append(QualitySettings.vSyncCount > 0 ? "on" : "off").Append(" (setting ").Append(DisplaySettings.VSync ? "on" : "off").Append(")\n");
            sb.Append("Target frame rate: ").Append(Application.targetFrameRate).Append('\n');
            sb.Append("Perf log: ").Append(DiagSettings.Log ? "on" : "off").Append('\n');
            return sb.ToString();
        }

        /// The hl.* settings this device has stored now (only the keys in SettingKeys that are set).
        public static Dictionary<string, string> SettingsNow()
        {
            var d = new Dictionary<string, string>();
            foreach (var k in SettingKeys)
            {
                if (!PlayerPrefs.HasKey(k)) continue;
                bool isFloat = k == "hl.volume" || k == "hl.music" || k == "hl.mouse" || k == DisplaySettings.ScaleKey;
                d[k] = isFloat ? PlayerPrefs.GetFloat(k, 0f).ToString("0.###", CultureInfo.InvariantCulture) : PlayerPrefs.GetInt(k, 0).ToString(CultureInfo.InvariantCulture);
            }
            return d;
        }

        /// Settings > Display > Open logs folder: the folder Player.log is in (persistentDataPath where the platform has none).
        public static void OpenLogsFolder()
        {
            var p = PlayerLogPath; var d = p != null ? Path.GetDirectoryName(p) : null;
            string dir = !string.IsNullOrEmpty(d) && Directory.Exists(d) ? d : Application.persistentDataPath;
            try { Directory.CreateDirectory(dir); Application.OpenURL(new Uri(dir).AbsoluteUri); }
            catch (Exception e) { Debug.LogWarning("[Hardlight] could not open " + dir + ": " + e.Message); }
        }

        /// Player.log and Player-prev.log, from Unity's log path (null where the platform has none).
        public static string PlayerLogPath => string.IsNullOrEmpty(Application.consoleLogPath) ? null : Application.consoleLogPath;
        public static string PlayerPrevLogPath
        {
            get
            {
                var p = PlayerLogPath; if (p == null) return null;
                return Path.Combine(Path.GetDirectoryName(p) ?? "", Path.GetFileNameWithoutExtension(p) + "-prev" + Path.GetExtension(p));
            }
        }
    }
}
