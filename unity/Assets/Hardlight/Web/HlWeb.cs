using System;
using System.Runtime.InteropServices;
using Metr0niks.Feedback;
using UnityEngine;

namespace Hardlight.Web
{
    /// Where a web post goes. HlWeb.Sink is the WebGL fetch bridge; tests swap in a recorder. Post and Status come from the shared feedback
    /// intake's sink (Metr0niks.Feedback), so the web player's feedback rides the same bridge (HardlightFeedback sets FeedbackIntake.Sink to it).
    public interface IWebSink : IFeedbackSink
    {
        /// Esc-like events since the last call (fullscreen left, pointer lock lost with focus) and clears them; the browser ate the Esc key.
        int TakeEscLike() => 0;
        /// The game itself is about to release the pointer (dev console, raid end, a menu): the browser's pointer-lock loss is not an Esc.
        void GameReleased() { }
        /// True when pointer lock is genuinely active on the host page (off WebGL: always true).
        bool PointerLocked() => true;
    }

    /// Decides when an Esc-like browser event opens the pause. The caller drains the count every frame in every phase (Frame), so a count
    /// left from a menu, a raid end or the garage never lands on the next raid; it acts only in a live raid that has not ended. It only
    /// ever opens, once per frame however many events came, and not within Debounce seconds after a real Esc or after the game released
    /// the pointer itself (HlWeb.GameReleasedPointer). A real Esc within Debounce after an Esc-like opened the pause is the same press and
    /// does not toggle it closed (RealEscToggles).
    public sealed class EscLikeGate
    {
        public const float Debounce = 0.3f;
        float lastRealEsc = -100f, openedAt = -100f;
        public void RealEsc(float now) => lastRealEsc = now;
        public bool Opens(int escLike, bool paused, float now) => Frame(escLike, true, paused, now, -100f);

        /// One frame: escLike is the count just drained; liveRaid is a raid that is playing and not ended; releasedAt is when the game last
        /// released the pointer itself. True: open the pause now.
        public bool Frame(int escLike, bool liveRaid, bool paused, float now, float releasedAt)
        {
            bool open = escLike > 0 && liveRaid && !paused && now - lastRealEsc >= Debounce && now - releasedAt >= Debounce;
            if (open) openedAt = now;
            return open;
        }

        /// A real Esc toggles the pause unless an Esc-like opened it just now (the same press seen twice).
        public bool RealEscToggles(float now) => now - openedAt >= Debounce;
    }

    /// The guest id: a 32-hex Guid kept in PlayerPrefs (hl.web.uid), saved at once. Uid is the seam for Google sign-in later.
    public static class Guest
    {
        public const string Key = "hl.web.uid";
        public static Func<string> Uid = GuestUid;
        static string cached;

        public static string GuestUid()
        {
            if (cached != null) return cached;
            string s = null;
            try { s = PlayerPrefs.GetString(Key, ""); } catch (Exception) { }
            if (string.IsNullOrEmpty(s) || s.Length != 32)
            {
                s = Guid.NewGuid().ToString("N");
                try { PlayerPrefs.SetString(Key, s); PlayerPrefs.Save(); } catch (Exception) { }
            }
            return cached = s;
        }
        public static void ResetCache() => cached = null;   // tests
    }

    // The web bridge (TDD-D44): one static place the game side posts events, raids and feedback to the server. Off the WebGL player
    // (Editor, Windows, Mac, Linux) Enabled is false and nothing is sent. Failures are logged once and never reach the game.
    public static class HlWeb
    {
        /// Sending is on for the WebGL player, or for another surface that set both Surface and BaseUrl itself (a desktop lab build). The
        /// itch builds set neither, so they stay silent.
        public static bool Enabled => Override ?? (Application.platform == RuntimePlatform.WebGLPlayer || (SurfaceSet && BaseUrl.Length > 0));
        public static bool? Override;               // tests
        public static IWebSink Sink = Application.platform == RuntimePlatform.WebGLPlayer ? (IWebSink)new FetchSink() : new DesktopSink();

        /// Which game sent a post ("web" by default; the Hardlight Lab sets its own). Rides on every event, raid file and feedback post.
        public static string Surface { get => surface; set { SurfaceSet = !string.IsNullOrEmpty(value); surface = SurfaceSet ? value : DefaultSurface; } }
        public const string DefaultSurface = "web";
        static string surface = DefaultSurface;
        public static bool SurfaceSet { get; private set; }

        /// Where posts go: empty = relative to the page (the web build). Order: HL_FEEDBACK_URL, then the PlayerPrefs key hl.web.baseUrl, then DefaultBaseUrl.
        public const string BaseUrlKey = "hl.web.baseUrl", BaseUrlEnv = "HL_FEEDBACK_URL";
        /// The intake for desktop builds: Firestore (FeedbackFirestore, the same create-only intake/{id} collection the web page writes). HL_FEEDBACK_URL
        /// or hl.web.baseUrl still point a build at a serve.mjs-style http(s) URL. Enabled still needs a Surface (the Lab), so no telemetry.
        /// Feedback itself goes through FeedbackIntake (unity/Assets/Feedback), which resolves the same address.
        public const string DefaultBaseUrl = FeedbackFirestore.BaseUrl;
        static string baseUrl;

        // Domain reload off: a Lab scene stopped mid-run (no OnDestroy) must not leave Surface "lab" on, or the next Hardlight Play sends telemetry.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Surface = null; Override = null; baseUrl = null; }

        public static string BaseUrl
        {
            get
            {
                if (baseUrl != null) return baseUrl;
                string e = null, p = null;
                try { e = Environment.GetEnvironmentVariable(BaseUrlEnv); } catch (Exception) { }
                try { p = PlayerPrefs.GetString(BaseUrlKey, ""); } catch (Exception) { }
#if UNITY_WEBGL && !UNITY_EDITOR
                // The web player posts relative to its own page (the server rejects cross-origin posts, CSP connect-src 'self'): no default address.
                return baseUrl = ResolveBaseUrl(e, p, "");
#else
                return baseUrl = ResolveBaseUrl(e, p, DefaultBaseUrl);
#endif
            }
            set => baseUrl = (value ?? "").Trim().TrimEnd('/');
        }
        /// The first non-empty of env, pref, default, trimmed and without a trailing slash.
        public static string ResolveBaseUrl(string env, string pref, string def)
        {
            foreach (var s in new[] { env, pref, def }) { var t = (s ?? "").Trim().TrimEnd('/'); if (t.Length > 0) return t; }
            return "";
        }
        public static string Url(string route) => BaseUrl + route;

        /// When the game last released the pointer itself (unscaled seconds); EscLikeGate ignores Esc-like events just after it.
        public static float GameReleasedAt { get; private set; } = -100f;
        /// Call before the game unlocks the cursor on its own (dev console, raid end, a menu it opens): not an Esc.
        public static void GameReleasedPointer()
        {
            GameReleasedAt = Time.unscaledTime;
            if (!Enabled) return;
            try { Sink.GameReleased(); } catch (Exception) { }
        }

        public const string EventRoute = "/api/event", RaidRoute = "/api/raid";

        public static string Uid => Guest.Uid();

        /// One small usage event (4 KB cap on the server). keepalive: it may be sent as the page closes.
        public static void PostEvent(string name, Action<HlJson> extra = null)
        {
            if (!Enabled) return;
            var j = new HlJson().Obj().Prop("event", name).Prop("build", Hardlight.Netplay.HlBuild.Id).Prop("uid", Uid).Prop("surface", Surface);
            extra?.Invoke(j);
            Send(EventRoute, j.EndObj().ToString(), true);
        }

        public static void PostRaid(string json) { if (Enabled) Send(RaidRoute, json, false); }

        static int Send(string route, string json, bool keepalive)
        {
            try { return Sink.Post(Url(route), json, keepalive); }
            catch (Exception e) { Debug.LogWarning("[Hardlight.Web] " + route + " not sent: " + e.Message); return 0; }
        }

        /// Esc-like events since the last call and clears them. Off WebGL: 0.
        public static int TakeEscLike()
        {
            if (!Enabled) return 0;
            try { return Sink.TakeEscLike(); } catch (Exception) { return 0; }
        }

        /// True when the browser actually holds pointer lock (or off WebGL, where Cursor.lockState is authoritative).
        public static bool PointerLocked
        {
            get
            {
                if (Override != true && Application.platform != RuntimePlatform.WebGLPlayer) return true;
                try { return Sink.PointerLocked(); } catch (Exception) { return true; }
            }
        }

        public static string Base64(byte[] png) => png == null ? "" : Convert.ToBase64String(png);

        sealed class FetchSink : IWebSink
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            [DllImport("__Internal")] static extern int HlWebPost(string route, string json, int keepalive);
            [DllImport("__Internal")] static extern int HlWebStatus(int id);
            public int Post(string route, string json, bool keepalive) => HlWebPost(route, json, keepalive ? 1 : 0);
            public int Status(int id) => HlWebStatus(id);
            [DllImport("__Internal")] static extern int HlWebTakeEscLike();
            public int TakeEscLike() => HlWebTakeEscLike();
            [DllImport("__Internal")] static extern void HlWebGameReleased();
            public void GameReleased() => HlWebGameReleased();
            [DllImport("__Internal")] static extern int HlWebPointerLocked();
            public bool PointerLocked() => HlWebPointerLocked() != 0;
#else
            public int Post(string route, string json, bool keepalive) => 0;
            public int Status(int id) => 1;
            public bool PointerLocked() => true;
#endif
        }

        // Off WebGL: the shared feedback assembly's HTTP sink (a plain POST, or a Firestore REST commit for a firestore:// URL), used only when
        // a surface configured itself (Enabled). Status is polled like the fetch bridge.
        sealed class DesktopSink : IWebSink
        {
            readonly FeedbackHttpSink http = new FeedbackHttpSink();
            public int Post(string url, string json, bool keepalive) => http.Post(url, json, keepalive);
            public int Status(int id) => http.Status(id);
        }
    }
}
