namespace Metr0niks.MetroLab.GenBase
{
    // Colours as 0xRRGGBB, indexed by cell value. Glow cells (lit windows, neon, paint) draw with vertex alpha 0,
    // which the Metr0niks/Voxel shader turns into emission.
    public static class Palette
    {
        public const byte Street = 1, Asphalt = 2, Concrete = 3, Brick = 4, Ochre = 5, Slate = 6, Rust = 7, Awning = 8,
            RoofTeal = 9, Pillar = 10, LaneYellow = 11, TankBlue = 12, Earth = 13, Moss = 14, Terracotta = 15, Plaster = 16,
            GlassDeep = 17, GlassMid = 18, GlassPale = 19, Steel = 20, NeonPink = 21, NeonCyan = 22, Rubble = 23,
            Sand = 24, Water = 25, Quay = 26, Bridge = 27, WindowWarm = 28, WindowCyan = 29, RingPaint = 30;

        public static readonly uint[] Rgb =
        {
            0x000000, // 0 empty
            0x6a6670, 0x3d3d46, 0x8f8f98, 0xa65b3d, 0xc99a4a, 0x6d7480, 0x8a4a3a, 0xc94f4f,
            0x3b8aa8, 0x9a9aa4, 0xe8c43a, 0x4f8fb0, 0x7a6a58, 0x5d6f5a, 0xd86b4a, 0xe8dcc4,
            0x3a5f9e, 0x4a78c0, 0x8fb0e0, 0x55627f, 0xff4f9a, 0x44e0ff, 0x8a8070,
            0x9a8a68, 0x2f5d6e, 0x7b7568, 0xbdb7a8, 0xffc45a, 0x7ff0ff, 0xe8c43a,
        };

        public static bool Glows(byte c) => c == NeonPink || c == NeonCyan || c == WindowWarm || c == WindowCyan || c == RingPaint || c == LaneYellow;
    }
}
