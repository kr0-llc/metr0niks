using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Hardlight.Web
{
    // A tiny JSON writer for the web telemetry and feedback (TDD-D44). Engine-free. Numbers use the invariant culture (a comma
    // decimal would break the file), strings are escaped, commas are placed by the writer. One object per Begin/End pair.
    public sealed class HlJson
    {
        readonly StringBuilder sb = new StringBuilder();
        readonly Stack<bool> first = new Stack<bool>();   // true until the first member of the open object or array is written
        bool afterKey;

        public int Length => sb.Length;
        public override string ToString() => sb.ToString();

        void Sep() { if (afterKey) { afterKey = false; return; } if (first.Count > 0) { if (first.Peek()) { first.Pop(); first.Push(false); } else sb.Append(','); } }

        public HlJson Obj() { Sep(); sb.Append('{'); first.Push(true); return this; }
        public HlJson EndObj() { first.Pop(); sb.Append('}'); return this; }
        public HlJson Arr() { Sep(); sb.Append('['); first.Push(true); return this; }
        public HlJson EndArr() { first.Pop(); sb.Append(']'); return this; }
        public HlJson Key(string k) { Sep(); Quote(k); sb.Append(':'); afterKey = true; return this; }

        public HlJson Str(string s) { Sep(); if (s == null) sb.Append("null"); else Quote(s); return this; }
        public HlJson Int(long v) { Sep(); sb.Append(v.ToString(CultureInfo.InvariantCulture)); return this; }
        public HlJson Bool(bool v) { Sep(); sb.Append(v ? "true" : "false"); return this; }
        /// A float with at most `decimals` places; NaN and infinity become 0 (JSON has neither).
        public HlJson Num(double v, int decimals = 1)
        {
            Sep();
            if (double.IsNaN(v) || double.IsInfinity(v)) { sb.Append('0'); return this; }
            sb.Append(System.Math.Round(v, decimals).ToString("0." + new string('#', System.Math.Max(0, decimals)), CultureInfo.InvariantCulture));
            return this;
        }
        /// A value already written as JSON (a nested document).
        public HlJson Raw(string json) { Sep(); sb.Append(json); return this; }

        public HlJson Prop(string k, string v) => Key(k).Str(v);
        public HlJson Prop(string k, long v) => Key(k).Int(v);
        public HlJson Prop(string k, bool v) => Key(k).Bool(v);
        public HlJson Prop(string k, double v, int decimals) => Key(k).Num(v, decimals);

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
