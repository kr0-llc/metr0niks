using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Hardlight.Tests.QA
{
    // An ordered JSON object, built by Add and written by QaJson.Write. Keeps the QA files stable and diff-friendly.
    public sealed class JObj : List<KeyValuePair<string, object>>
    {
        public JObj Put(string key, object value) { Add(new KeyValuePair<string, object>(key, value)); return this; }
    }

    public static class QaJson
    {
        public static string Write(object v) { var sb = new StringBuilder(); Emit(sb, v, 0); sb.Append('\n'); return sb.ToString(); }

        static void Emit(StringBuilder sb, object v, int depth)
        {
            switch (v)
            {
                case null: sb.Append("null"); break;
                case bool b: sb.Append(b ? "true" : "false"); break;
                case string s: Str(sb, s); break;
                case float f: sb.Append(float.IsNaN(f) || float.IsInfinity(f) ? "null" : System.Math.Round(f, 3).ToString("0.###", CultureInfo.InvariantCulture)); break;
                case double d: sb.Append(double.IsNaN(d) || double.IsInfinity(d) ? "null" : System.Math.Round(d, 3).ToString("0.###", CultureInfo.InvariantCulture)); break;
                case JObj o:
                    if (o.Count == 0) { sb.Append("{}"); break; }
                    sb.Append("{\n");
                    for (int i = 0; i < o.Count; i++)
                    {
                        sb.Append(' ', (depth + 1) * 2); Str(sb, o[i].Key); sb.Append(": "); Emit(sb, o[i].Value, depth + 1);
                        sb.Append(i + 1 < o.Count ? ",\n" : "\n");
                    }
                    sb.Append(' ', depth * 2).Append('}');
                    break;
                case IEnumerable e when !(v is string):
                    {
                        var items = new List<object>(); bool flat = true;
                        foreach (var x in e) { items.Add(x); if (x is JObj || x is IEnumerable && !(x is string)) flat = false; }
                        if (items.Count == 0) { sb.Append("[]"); break; }
                        if (flat) { sb.Append('['); for (int i = 0; i < items.Count; i++) { if (i > 0) sb.Append(", "); Emit(sb, items[i], depth); } sb.Append(']'); break; }
                        sb.Append("[\n");
                        for (int i = 0; i < items.Count; i++) { sb.Append(' ', (depth + 1) * 2); Emit(sb, items[i], depth + 1); sb.Append(i + 1 < items.Count ? ",\n" : "\n"); }
                        sb.Append(' ', depth * 2).Append(']');
                        break;
                    }
                default: sb.Append(System.Convert.ToString(v, CultureInfo.InvariantCulture)); break;
            }
        }

        static void Str(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                if (c == '"' || c == '\\') sb.Append('\\').Append(c);
                else if (c == '\n') sb.Append("\\n");
                else if (c == '\r') sb.Append("\\r");
                else if (c == '\t') sb.Append("\\t");
                else if (c < 32) sb.Append("\\u").Append(((int)c).ToString("x4"));
                else sb.Append(c);
            }
            sb.Append('"');
        }
    }
}
