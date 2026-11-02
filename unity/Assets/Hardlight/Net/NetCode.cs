using System.Collections.Generic;
using System.Text;

namespace Hardlight.Netplay
{
    // The 6-character room code and the invite line. JOIN is one field: paste the code, the whole invite, lowercase,
    // spaces or dashes; Clean finds the code. Engine-free.
    public static class NetCode
    {
        public const int Length = 6;
        public const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";   // what we would generate: no 0, O, 1, I

        // The first valid code in whatever was pasted, upper case; "" when there is none.
        public static string Clean(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            var tokens = Tokens(raw);
            // A token after "code" or "join" is the code even when other 6-letter words come first.
            for (int i = 0; i + 1 < tokens.Count; i++)
                if ((tokens[i] == "CODE" || tokens[i] == "JOIN") && tokens[i + 1].Length == Length) return tokens[i + 1];
            foreach (var t in tokens) if (t.Length == Length) return t;
            // "K7M P3Q" or "K7M-P3Q": a code split by a space or a dash
            var joined = new StringBuilder();
            foreach (var t in tokens) joined.Append(t);
            if (tokens.Count > 1 && joined.Length == Length) return joined.ToString();
            return "";
        }

        static List<string> Tokens(string raw)
        {
            var list = new List<string>(); var sb = new StringBuilder();
            foreach (var c in raw)
            {
                if (c < 128 && char.IsLetterOrDigit(c)) sb.Append(char.ToUpperInvariant(c));
                else if (sb.Length > 0) { list.Add(sb.ToString()); sb.Length = 0; }
            }
            if (sb.Length > 0) list.Add(sb.ToString());
            return list;
        }

        public static bool IsCode(string code) => code != null && code.Length == Length && Clean(code) == code;

        // Codes to try for one pasted code: as typed, then 0 and O, 1 and I swapped (a typed zero for an O).
        public static List<string> Variants(string code)
        {
            var list = new List<string> { code };
            string a = code.Replace('0', 'O'), b = code.Replace('O', '0'), c = code.Replace('1', 'I'), d = code.Replace('I', '1');
            foreach (var v in new[] { a, b, c, d, a.Replace('1', 'I'), b.Replace('I', '1') }) if (!list.Contains(v)) list.Add(v);
            return list;
        }

        public static string Spaced(string code) => code != null && code.Length == Length ? code.Substring(0, 3) + " " + code.Substring(3) : code;

        // One line a friend can paste anywhere. The play link joins when kr0 picks a host; until then it is left out.
        public static string Invite(string code, string build, string playLink = null)
        {
            var s = "Hardlight Raid | join code " + code + " | build " + build;
            if (!string.IsNullOrEmpty(playLink)) s += " | " + playLink + (playLink.Contains("?") ? "&" : "?") + "join=" + code;
            return s;
        }

        // The build named in an invite, or "" (so JOIN can warn before connecting).
        public static string BuildOf(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            int i = raw.IndexOf("build ", System.StringComparison.OrdinalIgnoreCase);
            if (i < 0) return "";
            int s = i + 6, e = s;
            while (e < raw.Length && !char.IsWhiteSpace(raw[e]) && raw[e] != '|') e++;
            return raw.Substring(s, e - s);
        }

        // LAN address: "192.168.1.5" or "192.168.1.5:7777". False for junk.
        public static bool TryParseAddress(string raw, ushort defaultPort, out string ip, out ushort port)
        {
            ip = ""; port = defaultPort;
            if (string.IsNullOrWhiteSpace(raw)) return false;
            raw = raw.Trim();
            int colon = raw.LastIndexOf(':');
            if (colon > 0) { if (!ushort.TryParse(raw.Substring(colon + 1), out port)) return false; raw = raw.Substring(0, colon); }
            var parts = raw.Split('.');
            if (parts.Length != 4) return false;
            foreach (var p in parts) if (!int.TryParse(p, out int n) || n < 0 || n > 255) return false;
            ip = raw; return true;
        }
    }
}
