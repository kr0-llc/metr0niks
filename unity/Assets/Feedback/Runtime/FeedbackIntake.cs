using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

namespace Metr0niks.Feedback
{
    /// Where a post goes. FeedbackIntake.Sink: an HTTP sink off the web player; Hardlight's WebGL build swaps in its fetch bridge (HlWeb.Sink);
    /// tests swap in a recorder.
    public interface IFeedbackSink
    {
        /// Starts a POST of json to url and returns a request id (see Status), or 0 when nothing was sent.
        int Post(string url, string json, bool keepalive);
        /// 0 pending, 1 ok, 2 failed.
        int Status(int id);
    }

    // The feedback intake every scene posts to (kr0 2026-11-18: hit submit, pull it later). Desktop: Firestore by default (the same
    // create-only intake/{id} collection the web page writes), or the http(s) URL in HL_FEEDBACK_URL or the pref hl.web.baseUrl. A post with no
    // address, or one that fails, is kept in the FeedbackOutbox and sent later. The web player posts relative to its own page and never queues.
    public static class FeedbackIntake
    {
        public const string Route = "/api/feedback";
        public const string BaseUrlKey = "hl.web.baseUrl", BaseUrlEnv = "HL_FEEDBACK_URL";
        public const string DefaultBaseUrl = FeedbackFirestore.BaseUrl;

        static bool OnWeb => Application.platform == RuntimePlatform.WebGLPlayer;
        public static IFeedbackSink Sink = OnWeb ? (IFeedbackSink)new NoSink() : new FeedbackHttpSink();

        /// Tests: force the desktop (true) or web (false) behaviour.
        public static bool? QueuesOverride;
        /// True off the web player: a post that fails or has no address is kept in the outbox.
        public static bool Queues => QueuesOverride ?? !OnWeb;

        static string baseUrl;

        // Play mode with domain reload off keeps statics: a scene's sink, a test's override and an old address never leak into the next run.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Sink = OnWeb ? (IFeedbackSink)new NoSink() : new FeedbackHttpSink(); QueuesOverride = null; baseUrl = null; }

        /// Order: HL_FEEDBACK_URL, then the pref hl.web.baseUrl, then DefaultBaseUrl (empty on the web player: relative to the page).
        public static string BaseUrl
        {
            get
            {
                if (baseUrl != null) return baseUrl;
                string e = null, p = null;
                try { e = Environment.GetEnvironmentVariable(BaseUrlEnv); } catch (Exception) { }
                try { p = PlayerPrefs.GetString(BaseUrlKey, ""); } catch (Exception) { }
#if UNITY_WEBGL && !UNITY_EDITOR
                return baseUrl = ResolveBaseUrl(e, p, "");
#else
                return baseUrl = ResolveBaseUrl(e, p, DefaultBaseUrl);
#endif
            }
            set => baseUrl = value == null ? null : value.Trim().TrimEnd('/');
        }

        /// The first non-empty of env, pref, default, trimmed and without a trailing slash.
        public static string ResolveBaseUrl(string env, string pref, string def)
        {
            foreach (var s in new[] { env, pref, def }) { var t = (s ?? "").Trim().TrimEnd('/'); if (t.Length > 0) return t; }
            return "";
        }

        /// The full intake URL, or "" off the web with no address.
        public static string Url => BaseUrl.Length > 0 || !Queues ? BaseUrl + Route : "";

        /// Posts a report body. Returns the request id (poll Status), or 0 when nothing was sent (the caller queues it when Queues).
        public static int Post(string json)
        {
            string url = Url;
            if (url.Length == 0) return 0;
            try { return Sink.Post(url, json, false); }
            catch (Exception e) { Debug.LogWarning("[Feedback] not sent: " + e.Message); return 0; }
        }

        public static int Status(int id)
        {
            try { return Sink.Status(id); } catch (Exception) { return 2; }
        }

        /// Keeps a post for later. Returns false when it could not be written.
        public static bool Queue(string json)
        {
            try { FeedbackOutbox.Default.Enqueue(json, DateTime.Now); return true; }
            catch (Exception e) { Debug.LogWarning("[Feedback] outbox: " + e.Message); return false; }
        }

        sealed class NoSink : IFeedbackSink
        {
            public int Post(string url, string json, bool keepalive) => 0;
            public int Status(int id) => 2;
        }
    }

    // Off the web player: a plain HTTP POST, or a Firestore REST commit for a firestore:// URL. Status is polled like the fetch bridge.
    // Hardlight's desktop sink wraps this one for its events and raids.
    public sealed class FeedbackHttpSink : IFeedbackSink
    {
        readonly Dictionary<int, UnityWebRequest> live = new Dictionary<int, UnityWebRequest>();
        readonly Dictionary<int, float> doneAt = new Dictionary<int, float>();
        readonly List<int> drop = new List<int>();
        readonly HashSet<int> unsendable = new HashSet<int>();
        int next = 1;

        // A fire-and-forget post is never polled: dispose a finished request 30 s after it finished (a poller has long read it by then).
        void Sweep()
        {
            float now = Time.realtimeSinceStartup; drop.Clear();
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
            if (string.IsNullOrEmpty(url)) return 0;
            if (FeedbackFirestore.IsFirestore(url))
            {
                string route = FeedbackFirestore.RouteOf(url), commit = FeedbackFirestore.Request(route, json);
                if (commit == null)
                {
                    // Over its cap even without the shot, or an unknown route: the rules would refuse it for good, so report it done (the outbox drops it) instead of retrying forever.
                    Debug.LogWarning("[Feedback] " + route + " dropped: not sendable to Firestore");
                    int bad = next++; unsendable.Add(bad); return bad;
                }
                url = FeedbackFirestore.CommitUrl; json = commit;
            }
            else if (!url.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return 0;   // a relative route means nothing off the web
            var r = new UnityWebRequest(url, "POST")
            {
                uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(json ?? "")),
                downloadHandler = new DownloadHandlerBuffer(),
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
            int st = r.result == UnityWebRequest.Result.Success ? 1 : 2;
            r.Dispose(); live.Remove(id); doneAt.Remove(id); return st;
        }
    }
}
