namespace Hardlight.Gen
{
    // The ink boards' palette (art/boards-hardlight/ink-*.jpg): cream paper, muted indigo, slate, hot pink #ff4f9a, cyan.
    // Cell value = index. Glow cells (neon, lit windows, hologram, pad paint) mesh with vertex alpha 0 for emission.
    // Keep in step with P and RGB in level-concepts/ink-raid/raidgen.js.
    public static class Ink
    {
        public const byte Street = 1, Pave = 2, Cream = 3, Stone = 4, Indigo = 5, Slate = 6, Rust = 7, Ochre = 8, AwnRed = 9,
            AwnTeal = 10, Glass = 11, Pillar = 12, Deck = 13, Rail = 14, Garden = 15, Tree = 16, NeonPink = 17, NeonCyan = 18,
            WinWarm = 19, WinCyan = 20, PadPaint = 21, Holo = 22, Vault = 23, Lane = 24, Podium = 25, Tram = 26,
            Magenta = 27;   // the megacorp magenta (kr0 2026-11-16, the hospital's accent): off crew pink #ff4f9a by 40 degrees of hue; the boards slice may tint it further

        public static readonly uint[] Rgb =
        {
            0x000000,
            0x9a98a8, 0xc8c2b4, 0xf1e6d0, 0xd9d6d0, 0x5a5f8a, 0x8a93a3, 0xa8674a, 0xd6a75c, 0xc8584f, 0x4f8f8a,
            0xb8d4dc, 0xbcb6aa, 0x6f6f80, 0x4a4a5a, 0x7f9a6a, 0x4f6a4a, 0xff4f9a, 0x44e0ff, 0xffc870,
            0x7ff0ff, 0xff4f9a, 0x44e0ff, 0x3e4258, 0xf1e6d0, 0xe4ded2, 0xe8e2d4, 0xc24cd6,
        };

        public static bool Glows(byte c) => c == NeonPink || c == NeonCyan || c == WinWarm || c == WinCyan || c == PadPaint || c == Holo || c == Magenta;
    }
}
