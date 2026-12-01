using System;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Metr0niks.Feedback
{
    // What a scene tells the shared feedback modal about itself, once (kr0 2026-12-01: one feedback widget for every Metr0niks scene).
    // Game is the report's tag ("hardlight", "sailout", "foundrylab", "hardlight-lab") and its surface, so the intake, the desk filter and
    // feedback/routes.json route it. Every hook is optional; a hook that throws is treated as missing.
    public static class FeedbackSource
    {
        public static readonly string[] DefaultKinds = { "bug", "look", "level", "mech", "idea" };

        public static string Game = "";
        /// The build id (Hardlight: HlBuild.Id); Application.version when unset.
        public static Func<string> Build;
        /// Where the player is: a level, a map, a screen.
        public static Func<string> Level;
        /// The scene's own context as a raw JSON object ("{...}"), or null.
        public static Func<string> Context;
        /// The optional kind chips on the card.
        public static string[] Kinds = DefaultKinds;
        /// True while something else owns the keyboard (a dev console): F2 and ? do nothing.
        public static Func<bool> Blocked;
        /// True while one of the scene's own text fields has the keyboard (the ? key then types a ?). uGUI InputFields are checked anyway.
        public static Func<bool> TextFocus;
        /// The modal opened (after the screenshot) and closed: the scene pauses and resumes, frees and locks the cursor.
        public static Action Opened, Closed;
        /// The camera drawn into a texture when the back buffer reads blank; Camera.main when unset.
        public static Func<Camera> CameraFor;
        /// The device text sent with a report; DeviceText() when unset.
        public static Func<string> SystemText;
        /// The guest id sent with a report; a 32-hex id kept in PlayerPrefs when unset.
        public static Func<string> Uid;

        /// Registers a scene in one call. Arguments left out keep their defaults.
        public static void Register(string game, Func<string> build = null, Func<string> level = null, Func<string> context = null, string[] kinds = null,
            Func<bool> blocked = null, Func<bool> textFocus = null, Action opened = null, Action closed = null, Func<Camera> cameraFor = null, Func<string> systemText = null)
        {
            Reset();
            Game = game ?? ""; Build = build; Level = level; Context = context; Kinds = kinds != null && kinds.Length > 0 ? kinds : DefaultKinds;
            Blocked = blocked; TextFocus = textFocus; Opened = opened; Closed = closed; CameraFor = cameraFor; SystemText = systemText;
        }

        public static void Reset()
        {
            Game = ""; Build = Level = Context = SystemText = Uid = null; Kinds = DefaultKinds;
            Blocked = TextFocus = null; Opened = Closed = null; CameraFor = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() => Reset();

        // ---- what a report reads (each hook guarded)

        public static string GameId => string.IsNullOrEmpty(Game) ? "unity" : Game;
        public static string Scene { get { try { return SceneManager.GetActiveScene().name ?? ""; } catch (Exception) { return ""; } } }
        public static string BuildNow => Call(Build) ?? Application.version ?? "";
        public static string LevelNow => Call(Level) ?? "";
        public static string ContextNow => Call(Context);
        public static string SystemNow => Call(SystemText) ?? DeviceText();
        public static string UidNow => Call(Uid) ?? GuestUid();
        public static bool IsBlocked => Call(Blocked);
        public static bool HasTextFocus => Call(TextFocus);
        public static Camera CameraNow { get { try { return CameraFor != null ? CameraFor() : null; } catch (Exception) { return null; } } }
        public static void RaiseOpened() => Call(Opened, "opened");
        public static void RaiseClosed() => Call(Closed, "closed");

        /// "<game> · <scene> · <level> · build <build>", the line the card shows; empty parts are left out.
        public static string SourceLine(string game, string scene, string level, string build)
        {
            var sb = new StringBuilder();
            foreach (var p in new[] { game, scene, level, string.IsNullOrEmpty(build) ? "" : "build " + build })
            {
                if (string.IsNullOrEmpty(p)) continue;
                if (sb.Length > 0) sb.Append(" · ");
                sb.Append(p);
            }
            return sb.ToString();
        }

        static string Call(Func<string> f) { try { return f?.Invoke(); } catch (Exception e) { Debug.LogWarning("[Feedback] source hook: " + e.Message); return null; } }
        static bool Call(Func<bool> f) { try { return f != null && f(); } catch (Exception) { return false; } }
        static void Call(Action a, string what) { try { a?.Invoke(); } catch (Exception e) { Debug.LogWarning("[Feedback] " + what + " hook: " + e.Message); } }

        // ---- defaults

        public const string UidKey = "hl.web.uid";   // the same guest id Hardlight's web bridge keeps
        static string uid;
        static string GuestUid()
        {
            if (uid != null) return uid;
            string s = null;
            try { s = PlayerPrefs.GetString(UidKey, ""); } catch (Exception) { }
            if (string.IsNullOrEmpty(s) || s.Length != 32)
            {
                s = Guid.NewGuid().ToString("N");
                try { PlayerPrefs.SetString(UidKey, s); PlayerPrefs.Save(); } catch (Exception) { }
            }
            return uid = s;
        }

        /// What the device says, with no device name and no unique id.
        public static string DeviceText()
        {
            var inv = CultureInfo.InvariantCulture; var sb = new StringBuilder();
            sb.Append("Build: ").Append(Application.version).Append('\n');
            sb.Append("Unity: ").Append(Application.unityVersion).Append('\n');
            sb.Append("Platform: ").Append(Application.platform).Append('\n');
            sb.Append("OS: ").Append(SystemInfo.operatingSystem).Append('\n');
            sb.Append("CPU: ").Append(SystemInfo.processorType).Append(", ").Append(SystemInfo.processorCount).Append(" threads\n");
            sb.Append("GPU: ").Append(SystemInfo.graphicsDeviceName).Append(" (").Append(SystemInfo.graphicsDeviceVendor).Append(")\n");
            sb.Append("Graphics API: ").Append(SystemInfo.graphicsDeviceVersion).Append('\n');
            sb.Append("VRAM: ").Append(SystemInfo.graphicsMemorySize).Append(" MB\n");
            sb.Append("RAM: ").Append(SystemInfo.systemMemorySize).Append(" MB\n");
            sb.Append("Window: ").Append(Screen.width).Append('x').Append(Screen.height).Append(", ").Append(Screen.fullScreenMode).Append('\n');
            sb.Append("Quality: ").Append(QualitySettings.names.Length > 0 ? QualitySettings.names[QualitySettings.GetQualityLevel()] : "?").Append('\n');
            sb.Append("Frame time: ").Append((Time.unscaledDeltaTime * 1000f).ToString("0.0", inv)).Append(" ms\n");
            return sb.ToString();
        }
    }
}
