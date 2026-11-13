using UnityEngine;
using RInk = Hardlight.Gen.Ink;

namespace Hardlight.Runtime.Feel
{
    // Hardlight's view palette, after art/boards-hardlight/ink-*.jpg: muted indigo washes, slate detail, cream only
    // in the light, hot pink #ff4f9a and cyan for the crew and the neon. Government units and their shots are red
    // (kr0, 2026-11-02). View only: the sim's colour indices are untouched; the views remap them here.
    public static class HlPalette
    {
        public static readonly Color GovRed = Hex("e0263f");        // walker and drone shells
        public static readonly Color GovRedDeep = Hex("8e1830");    // trims, joints
        public static readonly Color GovDark = Hex("2a2236");       // under-plates, plow, rotors
        public static readonly Color GovGlow = Hex("ff2a3c");       // lamps, visors, tells, orbs (HDR x)
        public static readonly Color GovPale = Hex("f0d6da");       // the light face of a shell
        public static readonly Color EliteTrim = Hex("ffb02e");     // an Elite walker's trim (still a government unit)
        // A government unit's hit flash (EnemyView's block sets HlInkLit _FlashColor): a hot State red. The shader's default flash colour is the
        // crew pink, and a minigun keeps an enemy flashing, so the Juggernaut and the Elites read crew pink under fire (ship check QA-3).
        public static readonly Color GovFlash = Hex("ff3c1e");

        static Shader lit, neon, shard, outline, podBeacon, zoneField;
        public static Shader Lit => lit != null ? lit : lit = HlShaderRefs.Find("Hardlight/InkLit");
        public static Shader Neon => neon != null ? neon : neon = HlShaderRefs.Find("Hardlight/Neon");
        public static Shader Shard => shard != null ? shard : shard = HlShaderRefs.Find("Hardlight/Shard");
        public static Shader Outline => outline != null ? outline : outline = HlShaderRefs.Find("Hardlight/InkOutline");

        public static Shader PodBeacon => podBeacon != null ? podBeacon : podBeacon = HlShaderRefs.Find("Hardlight/PodBeacon");
        public static Shader ZoneField => zoneField != null ? zoneField : zoneField = HlShaderRefs.Find("Hardlight/ZoneField");

        // Raid Lab ink index -> the Hardlight board colour. Neon and windows keep their hue.
        public static Color District(byte i, Color raw)
        {
            switch (i)
            {
                case RInk.Street: return Hex("3d3f5e");
                case RInk.Pave: return Hex("5d6080");
                case RInk.Cream: return Hex("a9a8c0");
                case RInk.Stone: return Hex("8e90ab");
                case RInk.Indigo: return Hex("3a3d68");
                case RInk.Slate: return Hex("62698a");
                case RInk.Rust: return Hex("6b4868");
                case RInk.Ochre: return Hex("757a9c");
                case RInk.AwnRed: return Hex("b83a68");
                case RInk.AwnTeal: return Hex("2c8090");
                case RInk.Glass: return Hex("7aa2c6");
                case RInk.Pillar: return Hex("7f839f");
                case RInk.Deck: return Hex("4c4f6c");
                case RInk.Rail: return Hex("2c2d42");
                case RInk.Garden: return Hex("4f6a5c");
                case RInk.Tree: return Hex("344a44");
                case RInk.WinWarm: return Hex("ffcf8a");
                case RInk.Vault: return Hex("2a2d48");
                case RInk.Lane: return Hex("c9c6dc");
                case RInk.Podium: return Hex("a6aac4");
                case RInk.Tram: return Hex("b6bcd2");
                default: return raw;
            }
        }

        // How hard a glowing district colour shines (neon brighter than lit windows, so signs lead the eye).
        public static float Glow(byte i) => i == RInk.NeonPink || i == RInk.NeonCyan ? 3.2f : i == RInk.Holo || i == RInk.PadPaint ? 2.4f : 1.5f;

        public static bool IsGovernmentRed(Color c) => c.r > c.g + 0.3f && c.r > c.b + 0.3f;

        public static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
    }
}
