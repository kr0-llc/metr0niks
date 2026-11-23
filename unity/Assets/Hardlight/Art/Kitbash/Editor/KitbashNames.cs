using System;

namespace Hardlight.Kitbash
{
    // ASSET-102: the BigMediumSmall sign words no imported kitbash name may carry (kr0, 2026-11-22: the pieces are originals, but the signage
    // changes). Editor only: the check runs in HardlightKitbashTests, never in a player. resign.py keeps the same list (WORDS).
    public static class KitbashNames
    {
        public static readonly string[] BannedWords = { "UTGL", "JTGL", "IMPLANT", "22 STAR", "MARKET 24", "TEK", "S1B", "XEKDO", "BSTN", "LPSN", "ONNEET", "DWNTN", "MOMETRO", "BURNER", "MARTINI" };

        /// kr0 2026-11-22: the pack's State slogan boards (pack 12's Prop_State_* and the master city's City_Prop_State_* copies) are not
        /// imported: the game's own propaganda kit (Billboards, BoardRefs) draws the State's boards. KitbashBuilder drops them from every prefab.
        public const string DroppedPiece = "Prop_State_";

        /// True for a node the builder drops (a State slogan board).
        public static bool Dropped(string name) => !string.IsNullOrEmpty(name) && name.IndexOf(DroppedPiece, StringComparison.Ordinal) >= 0;

        /// The banned word a name carries (as a whole word, with _ - . and spaces as separators), or null.
        public static string Banned(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            var u = " " + System.Text.RegularExpressions.Regex.Replace(name.ToUpperInvariant(), "[\\s_\\-.]+", " ") + " ";
            foreach (var w in BannedWords)
            {
                int i = u.IndexOf(w, StringComparison.Ordinal);
                while (i >= 0)
                {
                    bool before = i == 0 || !char.IsLetterOrDigit(u[i - 1]), after = i + w.Length >= u.Length || !char.IsLetterOrDigit(u[i + w.Length]);
                    if (before && after) return w;
                    i = u.IndexOf(w, i + 1, StringComparison.Ordinal);
                }
            }
            return null;
        }
    }
}
