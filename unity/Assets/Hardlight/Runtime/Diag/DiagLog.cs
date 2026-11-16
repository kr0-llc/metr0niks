using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace Hardlight.Runtime.Diag
{
    // The opt-in performance log (Settings > Diagnostics > Keep performance log, hl.diag.log, default off). When on, one CSV per session in
    // persistentDataPath/logs/: a row per frame (time, dt, sim ticks, lost ms, alpha, the local mech's grounded, jet and dash, the camera's
    // under-deck blend) and a line for every error or exception. 20 MB cap per session, the last 3 sessions kept. Nothing leaves the
    // computer; the bug report zips the files only when this is on. Reads the runner and never writes a rule.
    public sealed class DiagLog : MonoBehaviour
    {
        public const string Header = "t,dt_ms,ticks,lost_ms,alpha,grounded,jet,dash,cam_low";
        public static string Dir => Path.Combine(Application.persistentDataPath, "logs");

        PerfLogWriter writer;
        HlRunner run;
        static FieldInfo lowField;   // ChaseCamera's under-deck blend is private; read by reflection, only while logging

        void Awake() { run = GetComponent<HlRunner>(); }

        void OnEnable() { Application.logMessageReceived += OnLog; }
        void OnDisable() { Application.logMessageReceived -= OnLog; Stop(); }
        void OnApplicationQuit() { Stop(); }

        void Stop() { if (writer != null) { writer.Dispose(); writer = null; } }

        void LateUpdate()
        {
            bool on = DiagSettings.Log;
            if (!on) { Stop(); return; }
            if (writer == null)
            {
                try { writer = PerfLogWriter.Begin(true, Dir, DateTime.Now); }
                catch (Exception e) { Debug.LogWarning("[Hardlight] perf log off: " + e.Message); DiagSettings.Log = false; return; }
            }
            bool grounded = false, jet = false, dash = false; float low = 0f;
            if (run != null && run.Raid != null && run.LocalIdx < run.Raid.Mechs.Count)
            {
                var m = run.Raid.Mechs[run.LocalIdx];
                grounded = m.Grounded; jet = m.JetT > 0f; dash = m.DashT > 0f;
            }
            if (run != null && run.Chase != null)
            {
                if (lowField == null) lowField = typeof(ChaseCamera).GetField("low", BindingFlags.NonPublic | BindingFlags.Instance);
                if (lowField != null) low = (float)lowField.GetValue(run.Chase);
            }
            writer.Row(Time.realtimeSinceStartup, Time.unscaledDeltaTime, run != null ? run.TicksThisFrame : 0, run != null ? run.LostSeconds : 0f,
                run != null ? run.Alpha : 0f, grounded, jet, dash, low);
        }

        void OnLog(string msg, string stack, LogType type)
        {
            if (writer == null || (type != LogType.Error && type != LogType.Exception && type != LogType.Assert)) return;
            writer.Line(Time.realtimeSinceStartup, type.ToString(), msg);
        }
    }

    // The file side of the log, apart from the MonoBehaviour so tests can drive it. Row formatting reuses a char buffer (no allocation in the
    // writer); DiagLog's reflection read of the camera's private `low` boxes one float per logged frame.
    public sealed class PerfLogWriter : IDisposable
    {
        public const long MaxBytes = 20L * 1024 * 1024;
        public const int KeepSessions = 3;
        public const string Prefix = "perf-", Ext = ".csv";

        public string Path { get; }
        public long Bytes { get; private set; }
        public bool Capped { get; private set; }
        readonly StreamWriter w;
        readonly char[] buf = new char[160];
        readonly long max;

        PerfLogWriter(string path, long max)
        {
            Path = path; this.max = max;
            Open.Add(this);
            w = new StreamWriter(new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.ReadWrite), new System.Text.UTF8Encoding(false), 1 << 16);
            Raw(DiagLog.Header + "\n");
        }

        /// Opens this session's file (perf-yyyyMMdd-HHmmss.csv) and keeps only the newest KeepSessions files. Off: null, and nothing is touched.
        public static PerfLogWriter Begin(bool on, string dir, DateTime now, long max = MaxBytes)
        {
            if (!on) return null;
            Directory.CreateDirectory(dir);
            Prune(dir, KeepSessions - 1);
            string name = Prefix + now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            string path = System.IO.Path.Combine(dir, name + Ext);
            for (int i = 2; File.Exists(path); i++) path = System.IO.Path.Combine(dir, name + "-" + i + Ext);
            return new PerfLogWriter(path, max);
        }

        /// The session files in dir, oldest first.
        public static string[] Sessions(string dir)
        {
            if (!Directory.Exists(dir)) return new string[0];
            var f = Directory.GetFiles(dir, Prefix + "*" + Ext);
            Array.Sort(f, (a, b) => { int c = File.GetLastWriteTimeUtc(a).CompareTo(File.GetLastWriteTimeUtc(b)); return c != 0 ? c : string.CompareOrdinal(a, b); });
            return f;
        }

        /// Deletes the oldest session files until at most keep remain.
        public static void Prune(string dir, int keep)
        {
            var f = Sessions(dir);
            for (int i = 0; i < f.Length - keep; i++) { try { File.Delete(f[i]); } catch (IOException) { } }
        }

        public void Row(float t, float dt, int ticks, float lost, float alpha, bool grounded, bool jet, bool dash, float low)
        {
            if (Capped) return;
            int n = 0;
            n = Num(buf, n, t, 3); buf[n++] = ',';
            n = Num(buf, n, dt * 1000f, 2); buf[n++] = ',';
            n = Num(buf, n, ticks, 0); buf[n++] = ',';
            n = Num(buf, n, lost * 1000f, 1); buf[n++] = ',';
            n = Num(buf, n, alpha, 3); buf[n++] = ',';
            buf[n++] = grounded ? '1' : '0'; buf[n++] = ',';
            buf[n++] = jet ? '1' : '0'; buf[n++] = ',';
            buf[n++] = dash ? '1' : '0'; buf[n++] = ',';
            n = Num(buf, n, low, 2); buf[n++] = '\n';
            Write(buf, n);
        }

        /// An error or exception line: "#Error,t,first line of the message" (commas and quotes stripped, 300 chars at most).
        public void Line(float t, string kind, string msg)
        {
            if (Capped) return;
            if (msg == null) msg = "";
            int nl = msg.IndexOf('\n'); if (nl >= 0) msg = msg.Substring(0, nl);
            if (msg.Length > 300) msg = msg.Substring(0, 300);
            Raw("#" + kind + "," + t.ToString("0.000", CultureInfo.InvariantCulture) + "," + msg.Replace(',', ';').Replace('"', '\'') + "\n");
        }

        void Raw(string s) { var c = s.ToCharArray(); Write(c, c.Length); }

        void Write(char[] c, int n)
        {
            if (Bytes + n > max) { Capped = true; const string note = "#cap,20 MB reached; the rest of this session is not logged\n"; w.Write(note); Bytes += note.Length; w.Flush(); return; }
            w.Write(c, 0, n); Bytes += n;
        }

        public void Flush() => w.Flush();
        public void Dispose() { Open.Remove(this); try { w.Flush(); w.Dispose(); } catch (Exception) { } }

        // The writers still open: the bug report flushes them first, so the rows nearest the glitch (up to 64 KB in the buffer, about 20 s)
        // are in the zip (review M2).
        static readonly System.Collections.Generic.List<PerfLogWriter> Open = new System.Collections.Generic.List<PerfLogWriter>();
        public static void FlushAll() { foreach (var o in Open) { try { o.w.Flush(); } catch (Exception) { } } }

        /// Writes v with the given decimals (invariant, no allocation) into b at n; returns the new end.
        public static int Num(char[] b, int n, float v, int decimals)
        {
            if (float.IsNaN(v) || float.IsInfinity(v)) { b[n++] = '0'; return n; }
            if (v < 0f) { b[n++] = '-'; v = -v; }
            long scale = 1; for (int i = 0; i < decimals; i++) scale *= 10;
            long q = (long)Math.Round(v * (double)scale);
            long whole = q / scale, frac = q % scale;
            n = Digits(b, n, whole);
            if (decimals > 0)
            {
                b[n++] = '.';
                for (long d = scale / 10; d > 0; d /= 10) { b[n++] = (char)('0' + frac / d % 10); }
            }
            return n;
        }

        static int Digits(char[] b, int n, long v)
        {
            if (v == 0) { b[n++] = '0'; return n; }
            int start = n;
            while (v > 0) { b[n++] = (char)('0' + v % 10); v /= 10; }
            Array.Reverse(b, start, n - start);
            return n;
        }
    }
}
