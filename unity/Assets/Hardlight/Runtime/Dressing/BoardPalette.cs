using UnityEngine;
using RInk = Hardlight.Gen.Ink;

namespace Hardlight.Runtime.Dressing
{
    // The district's colours after the daylight boards (art/boards-hardlight/ink-gameplay.jpg, ink-level.jpg): overcast
    // grey-lavender and slate-blue concrete, cream paper, light asphalt with lane marks; neon only as small pastel accents.
    // Look only. The sim's colour indices are untouched; DistrictView remaps them here (the Feel palette stays for actors).
    //
    // District ambience (BOARD.md item 5, tech-artist): under LookProfile.Kinds each building kind gets one colour block, keyed on
    // (wall byte, band), the same map BuildingKinds.Of uses, so a Rust wall in the undercity is the noodle shack's brick while the
    // same byte elsewhere keeps the base colour. Saturation sits about 15 percent under the base so neon stays the only saturated
    // light (art/style/hardlight-ink.md). Government red lives on the State annex's stripe (BuildingKinds.StateRed), never on a block.
    public static class BoardPalette
    {
        public static Color District(byte i, Color raw, Band band)
        {
            if (LookProfile.Kinds && Block(BuildingKinds.Of(band, i), i, out var block)) return block;
            return Base(i, raw);
        }

        /// The colour block of a kind for one of its wall bytes; false when the kind has none (None, or a byte it does not own).
        public static bool Block(BuildingKind kind, byte wall, out Color c)
        {
            c = default;
            switch (kind)
            {
                case BuildingKind.Noodle:     c = wall == RInk.Ochre ? Hex("9c8c7a") : Hex("8f6866"); return true;   // brick and plaster, dusty
                case BuildingKind.Clinic:     c = wall == RInk.Stone ? Hex("a7adbb") : Hex("d2c9b6"); return true;   // plaster (undercity) or pale stone (civic)
                case BuildingKind.Transit:    c = Hex("5c7294"); return true;                                        // slate, a step greyer than the base
                case BuildingKind.StateAnnex: c = Hex("7b7e99"); return true;                                        // grey-violet (F4), the red is the stripe
                case BuildingKind.Megacorp:
                    c = wall == RInk.Glass ? Hex("8ab4cf") : wall == RInk.Indigo ? Hex("56678f") : wall == RInk.Cream ? Hex("cfc8bb") : Hex("8e9ab0");
                    return true;
                default: return false;
            }
        }

        // The base colours (every band, Kinds off): today's district.
        public static Color Base(byte i, Color raw)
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
