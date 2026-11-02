using UnityEngine;
using RInk = Metr0niks.RaidLab.Ink;

namespace Hardlight.Runtime.Dressing
{
    // The district's colours after the daylight boards (art/boards-hardlight/ink-gameplay.jpg, ink-level.jpg): overcast
    // grey-lavender and slate-blue concrete, cream paper, light asphalt with lane marks; neon only as small pastel accents.
    // Look only. The sim's colour indices are untouched; DistrictView remaps them here (the Feel palette stays for actors).
    public static class BoardPalette
    {
        public static Color District(byte i, Color raw)
        {
            switch (i)
            {
                case RInk.Street: return Hex("a4a6b4");
                case RInk.Pave: return Hex("b9baca");
                case RInk.Cream: return Hex("ddd5c3");
                case RInk.Stone: return Hex("b9bccb");
                case RInk.Indigo: return Hex("66719a");
                case RInk.Slate: return Hex("8794ae");
                case RInk.Rust: return Hex("a87564");
                case RInk.Ochre: return Hex("bea383");
                case RInk.AwnRed: return Hex("d0577f");
                case RInk.AwnTeal: return Hex("4fa3ad");
                case RInk.Glass: return Hex("a9c9e0");
                case RInk.Pillar: return Hex("a3a6b8");
                case RInk.Deck: return Hex("808399");
                case RInk.Rail: return Hex("42445c");
                case RInk.Garden: return Hex("7e9a84");
                case RInk.Tree: return Hex("587767");
                case RInk.Vault: return Hex("484c6a");
                case RInk.Lane: return Hex("eae6f0");
                case RInk.Podium: return Hex("bcbed4");
                case RInk.Tram: return Hex("d3d7e6");
                default: return raw;
            }
        }

        // Neon leads the eye but stays an accent; the grade's bloom threshold sits above windows.
        public static float Glow(byte i) => i == RInk.NeonPink || i == RInk.NeonCyan ? 2.6f : i == RInk.Holo || i == RInk.PadPaint ? 2.0f : 1.3f;

        public static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
    }
}
