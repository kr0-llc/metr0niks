using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Metr0niks.Feedback
{
    // The session log a report carries (kr0 2026-12-01). A desktop player reads its own Player.log (Application.consoleLogPath): the head with
    // the device and GPU lines and the newest tail. The Editor (whose Editor.log holds every other session too) and the web player (no file)
    // use the ring: every Debug.Log of this run, errors with their first stack lines, from the first scene on. Then FeedbackLogText scrubs and fits it.
    public static class FeedbackLogs
    {
        public const int RingLines = 800;
        static readonly object gate = new object();
        static readonly Queue<string> ring = new Queue<string>();
        static bool hooked;

        /// Tests and hosts: swap where the raw log comes from.
        public static Func<string> Source;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Hook()
        {
            lock (gate) ring.Clear();
            Source = null;
            if (hooked) return;
            Application.logMessageReceivedThreaded += OnLog;
            hooked = true;
        }

        static void OnLog(string message, string stack, LogType type)
        {
            string line;
            try { line = FeedbackLogText.Line(DateTime.Now, type.ToString(), message, stack); } catch (Exception) { return; }
            lock (gate)
            {
                ring.Enqueue(line);
                while (ring.Count > RingLines) ring.Dequeue();
            }
        }

        /// This run's log lines from the ring, oldest first.
        public static string Ring()
        {
            lock (gate) return string.Join("\n", ring);
        }

        /// The log as a report sends it: scrubbed and under FeedbackLogText.MaxChars. Never throws; "" when there is nothing.
        public static string Collect()
        {
            try
            {
                string raw = Source != null ? Source() : Raw();
                string head = "# " + Application.productName + " " + Application.version + " · " + Application.platform + " · Unity " + Application.unityVersion + " · "
                    + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " · up " + Mathf.RoundToInt(Time.realtimeSinceStartup) + " s\n";
                return FeedbackLogText.Prepare(head + (raw ?? ""));
            }
            catch (Exception e) { return "# logs not read: " + e.GetType().Name; }
        }

        static string Raw()
        {
#if !UNITY_EDITOR && !UNITY_WEBGL
            string file = ReadPlayerLog(Application.consoleLogPath);
            if (!string.IsNullOrEmpty(file)) return "# Player.log\n" + file;
#endif
            return "# this run's log\n" + Ring();
        }

        /// The head and the newest tail of a log file another writer holds open; null when it cannot be read.
        public static string ReadPlayerLog(string path, int max = FeedbackLogText.MaxChars * 2)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            try
            {
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    long len = fs.Length;
                    if (len <= max) { using (var r = new StreamReader(fs, Encoding.UTF8)) return r.ReadToEnd(); }
                    var head = new byte[FeedbackLogText.HeadChars]; int hn = fs.Read(head, 0, head.Length);
                    fs.Seek(len - (max - hn), SeekOrigin.Begin);
                    var tail = new byte[max - hn]; int tn = 0, k;
                    while (tn < tail.Length && (k = fs.Read(tail, tn, tail.Length - tn)) > 0) tn += k;
                    return Encoding.UTF8.GetString(head, 0, hn) + "\n[... " + ((len - hn - tn) / 1024) + " KB of log cut ...]\n" + Encoding.UTF8.GetString(tail, 0, tn);
                }
            }
            catch (Exception) { return null; }
        }
    }
}
