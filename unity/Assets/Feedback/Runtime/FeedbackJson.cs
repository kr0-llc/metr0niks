using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Metr0niks.Feedback
{
    // A tiny JSON writer for feedback reports and the Firestore commit (a copy of Hardlight.Web.HlJson, so this assembly stands alone). Engine-free. Numbers use the invariant culture (a comma
    // decimal would break the file), strings are escaped, commas are placed by the writer. One object per Begin/End pair.
    public sealed class FeedbackJson
    {
        readonly StringBuilder sb = new StringBuilder();
        readonly Stack<bool> first = new Stack<bool>();   // true until the first member of the open object or array is written
        bool afterKey;

        public int Length => sb.Length;
        public override string ToString() => sb.ToString();

        void Sep() { if (afterKey) { afterKey = false; return; } if (first.Count > 0) { if (first.Peek()) { first.Pop(); first.Push(false); } else sb.Append(','); } }

        public FeedbackJson Obj() { Sep(); sb.Append('{'); first.Push(true); return this; }
        public FeedbackJson EndObj() { first.Pop(); sb.Append('}'); return this; }
        public FeedbackJson Arr() { Sep(); sb.Append('['); first.Push(true); return this; }
        public FeedbackJson EndArr() { first.Pop(); sb.Append(']'); return this; }
        public FeedbackJson Key(string k) { Sep(); Quote(k); sb.Append(':'); afterKey = true; return this; }

        public FeedbackJson Str(string s) { Sep(); if (s == null) sb.Append("null"); else Quote(s); return this; }
        public FeedbackJson Int(long v) { Sep(); sb.Append(v.ToString(CultureInfo.InvariantCulture)); return this; }
        public FeedbackJson Bool(bool v) { Sep(); sb.Append(v ? "true" : "false"); return this; }
        /// A float with at most `decimals` places; NaN and infinity become 0 (JSON has neither).
        public FeedbackJson Num(double v, int decimals = 1)
        {
            Sep();
            if (double.IsNaN(v) || double.IsInfinity(v)) { sb.Append('0'); return this; }
            sb.Append(System.Math.Round(v, decimals).ToString("0." + new string('#', System.Math.Max(0, decimals)), CultureInfo.InvariantCulture));
            return this;
        }
        /// A value already written as JSON (a nested document).
        public FeedbackJson Raw(string json) { Sep(); sb.Append(json); return this; }

        public FeedbackJson Prop(string k, string v) => Key(k).Str(v);
        public FeedbackJson Prop(string k, long v) => Key(k).Int(v);
        public FeedbackJson Prop(string k, bool v) => Key(k).Bool(v);
        public FeedbackJson Prop(string k, double v, int decimals) => Key(k).Num(v, decimals);

        void Quote(string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }
    }
}
