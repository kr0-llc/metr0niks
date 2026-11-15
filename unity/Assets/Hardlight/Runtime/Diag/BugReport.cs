using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;

namespace Hardlight.Runtime.Diag
{
    // The bug report zip (Settings > Diagnostics > Report a bug). Built on this computer and never uploaded: the player sends the file to kr0.
    // metr0niks-bug-<build>-<yyyyMMdd-HHmmss>.zip holds description.txt, system.txt, settings.json (hl.* settings only), Player.log and
    // Player-prev.log when they exist, the perf CSVs only when the player opted in to the log, and screenshot.png. No device name, no
    // unique id. Build is a pure file builder (tests drive it); SystemText and SettingsNow read the device and PlayerPrefs.
    public static class BugReport
    {
        public const int MaxDescription = 500;
        public static string Dir => Path.Combine(Application.persistentDataPath, "bug-reports");

        /// The settings the zip may carry: hl.* prefs that describe how the game is set up. Never hl.name, hl.nettoken or hl.lastsession.
        public static readonly string[] SettingKeys =
        {
            "hl.volume", "hl.music", "hl.mouse", "hl.invertY", "hl.camera", "hl.tips",
            DisplaySettings.VSyncKey, DisplaySettings.ScaleKey, DiagSettings.OverlayKey, DiagSettings.LogKey,
        };

        public sealed class Input
        {
            public string Description = "";
            public string SystemText = "";
            public IDictionary<string, string> Settings;
            public byte[] Screenshot;                       // PNG, or null
            public string PlayerLog, PlayerPrevLog;         // paths; a missing file is left out
            public bool PerfLogOn;                          // the player's opt-in: perf CSVs go in only when true
            public string PerfLogDir;
            public string BuildId = "dev";
            public DateTime Now;
        }

        public static string FileName(string buildId, DateTime now)
        {
            var id = new StringBuilder();
            foreach (char c in string.IsNullOrEmpty(buildId) ? "dev" : buildId) id.Append(char.IsLetterOrDigit(c) || c == '.' || c == '-' ? c : '_');
            return "metr0niks-bug-" + id + "-" + now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".zip";
        }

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

        /// Writes the zip into outDir and returns its path. Throws on an IO failure (the panel shows the message).
        public static string Build(string outDir, Input i)
        {
            Directory.CreateDirectory(outDir);
            string path = Path.Combine(outDir, FileName(i.BuildId, i.Now));
            using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write))
            using (var zip = new ZipArchive(fs, ZipArchiveMode.Create))
            {
                Text(zip, "description.txt", Trim(i.Description) + "\n");
                Text(zip, "system.txt", i.SystemText ?? "");
                Text(zip, "settings.json", SettingsJson(i.Settings));
                CopyIn(zip, i.PlayerLog, "Player.log");
                CopyIn(zip, i.PlayerPrevLog, "Player-prev.log");
                if (i.PerfLogOn && !string.IsNullOrEmpty(i.PerfLogDir))
                    foreach (var f in PerfLogWriter.Sessions(i.PerfLogDir)) CopyIn(zip, f, "perf/" + Path.GetFileName(f));
                if (i.Screenshot != null && i.Screenshot.Length > 0)
                {
                    var e = zip.CreateEntry("screenshot.png", System.IO.Compression.CompressionLevel.NoCompression);
                    using (var s = e.Open()) s.Write(i.Screenshot, 0, i.Screenshot.Length);
                }
            }
            return path;
        }

        static void Text(ZipArchive zip, string name, string text)
        {
            var e = zip.CreateEntry(name);
            using (var s = e.Open()) { var b = new UTF8Encoding(false).GetBytes(text); s.Write(b, 0, b.Length); }
        }

        // The game may still be writing the file (Player.log, this session's CSV): open it shared and copy what is there.
        static void CopyIn(ZipArchive zip, string src, string name)
        {
            if (string.IsNullOrEmpty(src) || !File.Exists(src)) return;
            try
            {
                using (var r = new FileStream(src, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    var e = zip.CreateEntry(name);
                    using (var s = e.Open()) r.CopyTo(s);
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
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
