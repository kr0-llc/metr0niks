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
    }

    /// Decides when an Esc-like browser event opens the pause: only ever opens, one per frame however many events came, and not within
    /// Debounce seconds after a real Esc press (a browser that sends both would otherwise open then close).
    public sealed class EscLikeGate
    {
        public const float Debounce = 0.3f;
        float lastRealEsc = -100f;
        public void RealEsc(float now) => lastRealEsc = now;
        public bool Opens(int escLike, bool paused, float now) => escLike > 0 && !paused && now - lastRealEsc >= Debounce;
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
        public static bool Enabled => Override ?? (Application.platform == RuntimePlatform.WebGLPlayer);
        public static bool? Override;               // tests
        public static IWebSink Sink = new FetchSink();

        public const string EventRoute = "/api/event", RaidRoute = "/api/raid", FeedbackRoute = "/api/feedback";

        public static string Uid => Guest.Uid();

        /// One small usage event (4 KB cap on the server). keepalive: it may be sent as the page closes.
        public static void PostEvent(string name, Action<HlJson> extra = null)
        {
            if (!Enabled) return;
            var j = new HlJson().Obj().Prop("event", name).Prop("build", Hardlight.Netplay.HlBuild.Id).Prop("uid", Uid);
            extra?.Invoke(j);
            Send(EventRoute, j.EndObj().ToString(), true);
        }

        public static void PostRaid(string json) { if (Enabled) Send(RaidRoute, json, false); }

        /// Returns the request id (poll Sink.Status), or 0 when nothing was sent.
        public static int PostFeedback(string json) => Enabled ? Send(FeedbackRoute, json, false) : 0;

        static int Send(string route, string json, bool keepalive)
        {
            try { return Sink.Post(route, json, keepalive); }
            catch (Exception e) { Debug.LogWarning("[Hardlight.Web] " + route + " not sent: " + e.Message); return 0; }
        }

        /// Esc-like events since the last call and clears them. Off WebGL: 0.
        public static int TakeEscLike()
        {
            if (!Enabled) return 0;
            try { return Sink.TakeEscLike(); } catch (Exception) { return 0; }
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
#else
            public int Post(string route, string json, bool keepalive) => 0;
            public int Status(int id) => 1;
#endif
        }
    }
}
