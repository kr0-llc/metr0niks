using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Hardlight.Web
{
    /// Feedback that could not be sent yet: one JSON file per post under feedback-outbox (kr0 2026-11-18). Written silently when there is no address
    /// or a send fails; OutboxSender sends them later and deletes each once sent. At most Cap files: the oldest are dropped. Plain System.IO, so
    /// EditMode tests point it at a temp folder.
    public sealed class FeedbackOutbox
    {
        public const int Cap = 50;
        public const string FolderName = "feedback-outbox";
        /// Tests point the default outbox at a temp folder.
        public static string DirOverride;
        static FeedbackOutbox shared;
        public static FeedbackOutbox Default => shared != null && shared.Dir == DefaultDir ? shared : shared = new FeedbackOutbox(DefaultDir);
        public static string DefaultDir => DirOverride ?? Path.Combine(Application.persistentDataPath, FolderName);

        public string Dir { get; }
        readonly int cap;
        static int counter;

        public FeedbackOutbox(string dir, int cap = Cap) { Dir = dir; this.cap = Math.Max(1, cap); }

        /// Writes the post as <yyyyMMddHHmmssfff>-<n>.json and drops the oldest files past the cap. Returns the path.
        public string Enqueue(string json, DateTime now)
        {
            Directory.CreateDirectory(Dir);
            string path = Path.Combine(Dir, now.ToString("yyyyMMddHHmmssfff", System.Globalization.CultureInfo.InvariantCulture) + "-" + (++counter % 100000).ToString("00000") + ".json");
            File.WriteAllText(path, json ?? "", new System.Text.UTF8Encoding(false));
            var all = Pending();
            for (int i = 0; i < all.Count - cap; i++) Delete(all[i]);
            return path;
        }

        /// The queued files, oldest first.
        public List<string> Pending()
        {
            var list = new List<string>();
            if (!Directory.Exists(Dir)) return list;
            try { list.AddRange(Directory.GetFiles(Dir, "*.json")); } catch (IOException) { }
            list.Sort(StringComparer.Ordinal);
            return list;
        }

        public void Delete(string path) { try { File.Delete(path); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
    }

    /// Sends the outbox, one file at a time: on the first Tick (startup), then every RetrySeconds, and straight after each success until it is empty.
    /// A failed send (or no address) waits for the next retry. The caller passes the clock, the sink and the full intake URL, so tests drive it.
    public sealed class OutboxSender
    {
        public const float RetrySeconds = 300f;
        readonly FeedbackOutbox box;
        string inflight; int inflightId; float nextTry = float.NegativeInfinity;
        public OutboxSender(FeedbackOutbox box) { this.box = box; }
        public bool Busy => inflight != null;

        /// url: the full feedback intake URL, or empty when none is set.
        public void Tick(float now, IWebSink sink, string url)
        {
            if (inflight != null)
            {
                int st = sink.Status(inflightId);
                if (st == 0) return;
                if (st == 1) { box.Delete(inflight); inflight = null; }
                else { inflight = null; nextTry = now + RetrySeconds; return; }
            }
            else if (now < nextTry) return;
            var all = box.Pending();
            if (string.IsNullOrEmpty(url) || all.Count == 0) { nextTry = now + RetrySeconds; return; }
            string json;
            try { json = File.ReadAllText(all[0]); } catch (IOException) { nextTry = now + RetrySeconds; return; }
            int id;
            try { id = sink.Post(url, json, false); } catch (Exception) { id = 0; }
            if (id <= 0) { nextTry = now + RetrySeconds; return; }
            inflight = all[0]; inflightId = id;
        }
    }

    /// Runs the outbox on desktop builds from the first scene on. Off the web player only; the web build never queues.
    public sealed class FeedbackOutboxHost : MonoBehaviour
    {
        OutboxSender sender;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Application.platform == RuntimePlatform.WebGLPlayer || FindFirstObjectByType<FeedbackOutboxHost>() != null) return;
            var go = new GameObject("FeedbackOutbox") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go); go.AddComponent<FeedbackOutboxHost>();
        }

        void Update()
        {
            if (sender == null) sender = new OutboxSender(FeedbackOutbox.Default);
            string url = HlWeb.BaseUrl.Length > 0 ? HlWeb.Url(HlWeb.FeedbackRoute) : "";
            try { sender.Tick(Time.realtimeSinceStartup, HlWeb.Sink, url); } catch (Exception e) { Debug.LogWarning("[Hardlight.Web] outbox: " + e.Message); }
        }
    }
}
