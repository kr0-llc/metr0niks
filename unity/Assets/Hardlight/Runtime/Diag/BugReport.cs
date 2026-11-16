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
    // unique id; the copied logs have the home folder as ~ and relay codes masked. Build is a pure file builder (tests drive it); SystemText and SettingsNow read the device and PlayerPrefs.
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

        /// Test hook: called before each entry is written (name, stored). A test throws from it to make an attempt fail.
        public static Action<string, bool> EntryHook;

        /// Writes the report into outDir and returns its path: the zip, or, if no zip could be written, a plain folder of the same files.
        /// A failed attempt leaves no partial zip behind (review M3): first the usual Deflate zip, then a stored zip (no DeflateStream, so no
        /// native zlib in the Mono player), then the folder. Throws only when the folder fails too (the panel shows the message).
        public static string Build(string outDir, Input i)
        {
            PerfLogWriter.FlushAll();                                  // this session's rows nearest the glitch are on disk before the copy (M2)
            Directory.CreateDirectory(outDir);
            string path = Path.Combine(outDir, FileName(i.BuildId, i.Now));
            var files = Files(i);
            foreach (bool stored in new[] { false, true })
            {
                try { WriteZip(path, files, stored); return path; }
                catch (Exception e)
                {
                    try { if (File.Exists(path)) File.Delete(path); } catch (Exception) { }
                    Debug.LogWarning("[Hardlight] bug report zip " + (stored ? "(stored) " : "") + "failed: " + e.Message);
                }
            }
            string dir = path.Substring(0, path.Length - ".zip".Length);
            Directory.CreateDirectory(dir);
            foreach (var f in files)
            {
                var target = Path.Combine(dir, f.name.Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.WriteAllBytes(target, f.bytes);
            }
            return dir;
        }

        // Every entry's bytes, read once: the logs are redacted (home folder to ~, relay codes masked) on the way in (review S2).
        static List<(string name, byte[] bytes)> Files(Input i)
        {
            var utf8 = new UTF8Encoding(false);
            string home = HomeDir();
            var list = new List<(string, byte[])>
            {
                ("description.txt", utf8.GetBytes(Trim(i.Description) + "\n")),
                ("system.txt", utf8.GetBytes(i.SystemText ?? "")),
                ("settings.json", utf8.GetBytes(SettingsJson(i.Settings))),
            };
            AddLog(list, i.PlayerLog, "Player.log", home);
            AddLog(list, i.PlayerPrevLog, "Player-prev.log", home);
            if (i.PerfLogOn && !string.IsNullOrEmpty(i.PerfLogDir))
                foreach (var f in PerfLogWriter.Sessions(i.PerfLogDir)) AddLog(list, f, "perf/" + Path.GetFileName(f), home);
            if (i.Screenshot != null && i.Screenshot.Length > 0) list.Add(("screenshot.png", i.Screenshot));
            return list;
        }

        static void WriteZip(string path, List<(string name, byte[] bytes)> files, bool stored)
        {
            using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write))
            using (var zip = new ZipArchive(fs, ZipArchiveMode.Create))
            {
                foreach (var f in files)
                {
                    EntryHook?.Invoke(f.name, stored);
                    bool png = f.name.EndsWith(".png", StringComparison.Ordinal);
                    var e = stored || png ? zip.CreateEntry(f.name, System.IO.Compression.CompressionLevel.NoCompression) : zip.CreateEntry(f.name);
                    using (var s = e.Open()) s.Write(f.bytes, 0, f.bytes.Length);
                }
            }
        }

        // The game may still be writing the file (Player.log, this session's CSV): open it shared and read what is there.
        static void AddLog(List<(string, byte[])> list, string src, string name, string home)
        {
            if (string.IsNullOrEmpty(src) || !File.Exists(src)) return;
            try
            {
                string text;
                using (var r = new FileStream(src, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var sr = new StreamReader(r)) text = sr.ReadToEnd();
                list.Add((name, new UTF8Encoding(false).GetBytes(Redact(text, home))));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        static string HomeDir() { try { return Environment.GetFolderPath(Environment.SpecialFolder.UserProfile); } catch (Exception) { return null; } }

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
