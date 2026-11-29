using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Hardlight.Web
{
    /// Where a web post goes. HlWeb.Sink is the WebGL fetch bridge; tests swap in a recorder.
    public interface IWebSink
    {
        /// Starts a POST of json to route and returns a request id (see Status).
        int Post(string route, string json, bool keepalive);
        /// 0 pending, 1 ok, 2 failed.
        int Status(int id);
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
        /// The intake for desktop builds: Firestore (HlFirestore, the same create-only intake/{id} collection the web page writes; the self-hosted server
        /// and its Tailscale Funnel were turned off 2026-11-23). HL_FEEDBACK_URL or hl.web.baseUrl still point a build at a serve.mjs-style http(s) URL.
        /// It only gives a desktop build somewhere to send feedback; Enabled still needs a Surface (the Lab), so no telemetry.
        public const string DefaultBaseUrl = HlFirestore.BaseUrl;
        static string baseUrl;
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

        public const string EventRoute = "/api/event", RaidRoute = "/api/raid", FeedbackRoute = "/api/feedback";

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

        /// Returns the request id (poll Sink.Status), or 0 when nothing was sent.
        /// Feedback is for every build (kr0 2026-11-18: hit submit, pull it later): the web player posts relative to the page; a desktop build posts when a base
        /// URL is set, else 0 and the caller queues it in FeedbackOutbox. Events and raids stay silent on desktop (Enabled).
        public static int PostFeedback(string json) => Enabled || BaseUrl.Length > 0 ? Send(FeedbackRoute, json, false) : 0;

        /// True off the web player: a feedback post that fails or has no address is kept in FeedbackOutbox and sent later.
        public static bool FeedbackQueues => Override != true && Application.platform != RuntimePlatform.WebGLPlayer;

        /// The surface a feedback post carries: the Lab's own, "web" on the web player, "desktop" on a desktop build.
        public static string FeedbackSurface => SurfaceSet || !FeedbackQueues ? Surface : "desktop";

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

        // Off WebGL: a plain HTTP POST (or a Firestore REST commit for a firestore:// URL), used only when a surface configured itself (Enabled)
        // or for user-pressed feedback. Status is polled like the fetch bridge.
        sealed class DesktopSink : IWebSink
        {
            readonly System.Collections.Generic.Dictionary<int, UnityEngine.Networking.UnityWebRequest> live = new System.Collections.Generic.Dictionary<int, UnityEngine.Networking.UnityWebRequest>();
            readonly System.Collections.Generic.Dictionary<int, float> doneAt = new System.Collections.Generic.Dictionary<int, float>();
            readonly System.Collections.Generic.List<int> drop = new System.Collections.Generic.List<int>();
            readonly System.Collections.Generic.HashSet<int> unsendable = new System.Collections.Generic.HashSet<int>();
            int next = 1;
            // A fire-and-forget event is never polled: dispose a finished request 30 s after it finished (a poller has long read it by then).
            void Sweep()
            {
                float now = UnityEngine.Time.realtimeSinceStartup; drop.Clear();
                foreach (var kv in live)
                {
                    if (!kv.Value.isDone) continue;
                    if (!doneAt.TryGetValue(kv.Key, out float t)) doneAt[kv.Key] = now; else if (now - t > 30f) drop.Add(kv.Key);
                }
                foreach (int id in drop) { live[id].Dispose(); live.Remove(id); doneAt.Remove(id); }
            }
            public int Post(string url, string json, bool keepalive)
            {
                Sweep();
                if (HlFirestore.IsFirestore(url))
                {
                    string route = HlFirestore.RouteOf(url), commit = HlFirestore.Request(route, json);
                    if (commit == null)
                    {
                        // Over its cap even without the shot, or an unknown route: the rules would refuse it for good, so report it done (the outbox drops it) instead of retrying forever.
                        Debug.LogWarning("[Hardlight.Web] " + route + " dropped: not sendable to Firestore");
                        int bad = next++; unsendable.Add(bad); return bad;
                    }
                    url = HlFirestore.CommitUrl; json = commit;
                }
                else if (!url.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return 0;   // a relative route means nothing off the web
                var r = new UnityEngine.Networking.UnityWebRequest(url, "POST")
                {
                    uploadHandler = new UnityEngine.Networking.UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(json ?? "")),
                    downloadHandler = new UnityEngine.Networking.DownloadHandlerBuffer(),
                };
                r.SetRequestHeader("Content-Type", "application/json");
                r.SendWebRequest();
                int id = next++; live[id] = r; return id;
            }
            public int Status(int id)
            {
                if (unsendable.Remove(id)) return 1;
                if (!live.TryGetValue(id, out var r)) return 2;
                if (!r.isDone) return 0;
                int st = r.result == UnityEngine.Networking.UnityWebRequest.Result.Success ? 1 : 2;
                r.Dispose(); live.Remove(id); doneAt.Remove(id); return st;
            }
        }
    }
}
