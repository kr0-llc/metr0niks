using UnityEngine;

namespace Hardlight.Runtime
{
    // The studio's name and colour in one place: kr0 and Metr0niks are written with a zero, and the 0 is crew pink (CLAUDE.md, Brand).
    public static class Brand
    {
        public const string PinkHex = "#ff4f9a";
        public const string PinkTag = "<color=" + PinkHex + ">";                          // opens a pink rich-text run; close it with </color>
        public const string WordmarkText = "Metr" + PinkTag + "0</color>niks";           // Metr<color=#ff4f9a>0</color>niks

        public static readonly Color Pink = Parse(PinkHex);

        public static string Wordmark() => WordmarkText;

        static Color Parse(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }
    }
}
