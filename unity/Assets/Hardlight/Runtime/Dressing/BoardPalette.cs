using UnityEngine;
using RInk = Hardlight.Gen.Ink;

namespace Hardlight.Runtime.Dressing
{
    // The district's colours after the daylight boards (art/boards-hardlight/ink-gameplay.jpg, ink-level.jpg): overcast
    // grey-lavender and slate-blue concrete, cream paper, light asphalt with lane marks; neon only as small pastel accents.
    // Look only. The sim's colour indices are untouched; DistrictView remaps them here (the Feel palette stays for actors).
    public static class BoardPalette
    {
        // band: the column's band (undercity, avenue, civic, podium); the colour block of a building kind is keyed on (byte, band) once the tech-artist
        // colours it. For now every band gets today's colours.
        public static Color District(byte i, Color raw, Band band)
        {
            switch (i)
            {
                case RInk.Street: return Hex("4f6482");
                case RInk.Pave: return Hex("667f9c");
                case RInk.Cream: return Hex("d8cdb8");
                case RInk.Stone: return Hex("8191b0");
                case RInk.Indigo: return Hex("4a5f90");
                case RInk.Slate: return Hex("5f7da6");
                case RInk.Rust: return Hex("a06c70");
                case RInk.Ochre: return Hex("b09c80");
                case RInk.AwnRed: return Hex("d0407a");
                case RInk.AwnTeal: return Hex("2f9aa8");
                case RInk.Glass: return Hex("90c0e0");
                case RInk.Pillar: return Hex("7889a3");
                case RInk.Deck: return Hex("505f80");
                case RInk.Rail: return Hex("2a2b48");
                case RInk.Garden: return Hex("5f8c76");
                case RInk.Tree: return Hex("3d6258");
                case RInk.Vault: return Hex("35466a");
                case RInk.Lane: return Hex("e0dcf0");
                case RInk.Podium: return Hex("8c9ab6");
                case RInk.Tram: return Hex("bcc4e0");
                default: return raw;
            }
        }

        // Neon leads the eye but stays an accent; the grade's bloom threshold sits above windows.
        public static float Glow(byte i) => i == RInk.NeonPink || i == RInk.NeonCyan ? 1.7f : i == RInk.Holo || i == RInk.PadPaint ? 1.5f : 1.15f;

        public static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
    }
}
