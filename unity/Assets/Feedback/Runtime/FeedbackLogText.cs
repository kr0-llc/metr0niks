using System;
using System.Text;
using System.Text.RegularExpressions;

namespace Metr0niks.Feedback
{
    /// The text side of the logs a report carries (kr0 2026-12-01: every report arrives with its logs). Engine-free: scrubs what should not leave
    /// the player's machine (home folders, emails, key=value secrets, bearer tokens) and fits the log under a cap as its head (the device and GPU
    /// lines) plus its newest tail, cut on line breaks. FeedbackLogs gathers the raw text; the intake (tools/web/serve.mjs) scrubs again.
    public static class FeedbackLogText
    {
        /// Characters of log a report carries: well inside the 900 KB Firestore body next to a 650 KB shot, after JSON escaping.
        public const int MaxChars = 60000, HeadChars = 5000;

        static readonly Regex[] Homes =
        {
            new Regex(@"/home/[^/\s""']+", RegexOptions.Compiled),
            new Regex(@"/Users/[^/\s""']+", RegexOptions.Compiled),
            new Regex(@"[A-Za-z]:[\\/]+Users[\\/]+[^\\/\s""']+", RegexOptions.Compiled | RegexOptions.IgnoreCase),
        };
        static readonly Regex Email = new Regex(@"[A-Za-z0-9._%+-]{1,64}@[A-Za-z0-9.-]{1,255}\.[A-Za-z]{2,24}", RegexOptions.Compiled);
        static readonly Regex Secret = new Regex(@"(?i)\b(api[_-]?key|access[_-]?token|refresh[_-]?token|token|secret|password|passwd|auth)(\s*[=:]\s*)(""?)[^\s""&,;]+", RegexOptions.Compiled);
        static readonly Regex Bearer = new Regex(@"(?i)\bBearer\s+[A-Za-z0-9._~+/=-]+", RegexOptions.Compiled);

        /// Home folders become ~, emails <email>, secret values ***.
        public static string Scrub(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            foreach (var r in Homes) text = r.Replace(text, "~");
            text = Email.Replace(text, "<email>");
            text = Bearer.Replace(text, "Bearer ***");
            return Secret.Replace(text, m => m.Groups[1].Value + m.Groups[2].Value + m.Groups[3].Value + "***");
        }

        /// The log under max characters: the whole text when it fits, else its head (to a line break) + a cut line + its newest tail (from a line break).
        public static string Fit(string text, int max = MaxChars, int head = HeadChars)
        {
            text = text ?? "";
            if (text.Length <= max) return text;
            head = Math.Max(0, Math.Min(head, max / 2));
            int h = head > 0 ? text.LastIndexOf('\n', head - 1) : -1;
            string first = h > 0 ? text.Substring(0, h + 1) : "";
            int keep = max - first.Length - 60;
            if (keep <= 0) return text.Substring(text.Length - max);
            int s = text.Length - keep, nl = text.IndexOf('\n', s);
            if (nl >= 0 && nl < text.Length - 1) s = nl + 1;
            string cut = "\n[... " + ((s - first.Length) / 1024) + " KB of log cut ...]\n\n";
            return first + cut + text.Substring(s);
        }

        /// Scrub, then fit: what a report sends.
        public static string Prepare(string raw, int max = MaxChars) => Fit(Scrub(raw), max);

        /// How many lines look like errors (exceptions, errors, asserts).
        public static int CountErrors(string text)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            int n = 0;
            foreach (var line in text.Split('\n')) if (IsError(line)) n++;
            return n;
        }

        public static bool IsError(string line) =>
            line != null && (line.Contains("Exception") || line.StartsWith("[Error]", StringComparison.Ordinal) || line.StartsWith("[Assert]", StringComparison.Ordinal)
            || line.Contains("NullReference") || line.StartsWith("ERROR", StringComparison.Ordinal));

        /// One ring line as FeedbackLogs keeps it: "[12:03:04] [Error] message" and, for errors, the first stack lines indented.
        public static string Line(DateTime at, string type, string message, string stack, int stackLines = 8)
        {
            var sb = new StringBuilder();
            sb.Append('[').Append(at.ToString("HH:mm:ss")).Append("] ");
            if (type != "Log") sb.Append('[').Append(type).Append("] ");
            sb.Append((message ?? "").TrimEnd());
            if (!string.IsNullOrEmpty(stack) && type != "Log" && type != "Warning")
            {
                int k = 0;
                foreach (var l in stack.Split('\n'))
                {
                    if (l.Trim().Length == 0) continue;
                    if (k++ >= stackLines) { sb.Append("\n    ..."); break; }
                    sb.Append("\n    ").Append(l.TrimEnd());
                }
            }
            return sb.ToString();
        }
    }
}
