using UnityEngine;

namespace Metr0niks.Micro
{
    // Per-voxel paint for Grime Micro rig parts: noise, worn edges and grime fading with height. A lean copy of the
    // board generator's StyleFx.Apply for style B (ArtBoardTests keeps the two equal); the palette and faction
    // logic of the other boards stay in ArtBoards.
    public static class MicroPaint
    {
        public const uint ChipColour = 0xD6CEC0, GrimeColour = 0x2E2820;

        // heightOffset: height of the model's origin above the ground, so a part high on a mech is cleaner.
        // lite = rig parts: no per-voxel noise or grime jitter in the colours (the shader adds the noise from the same hash,
        // so the greedy mesher can merge flat runs and a rig stays inside its triangle budget).
        public static void Apply(VoxelModel m, float grimeHeight, float heightOffset = 0, bool isGround = false, bool lite = false)
        {
            var src = (uint[])m.Cells.Clone();
            for (int z = 0; z < m.D; z++)
                for (int y = 0; y < m.H; y++)
                    for (int x = 0; x < m.W; x++)
                    {
                        int k = m.Index(x, y, z);
                        uint c = src[k];
                        if (c == 0) continue;
                        uint rgb = VoxelModel.Rgb(c);
                        byte glow = VoxelModel.GlowOf(c);
                        byte info = m.Info[k];
                        var wy = m.CellCenter(x, y, z).y + heightOffset;
                        uint h = Hash(m.Origin.x + x, m.Origin.y + y, m.Origin.z + z);

                        if (glow == 0 && !lite)
                        {
                            float n = ((h & 3) - 1.5f) * .055f;   // four levels, about +-8%
                            rgb = Scale(rgb, 1 + n);
                        }
                        if (glow == 0 && !isGround && (info & VoxelModel.FlagTag) == 0)
                        {
                            int open = 0;
                            if (m.Get(x + 1, y, z) == 0) open++; if (m.Get(x - 1, y, z) == 0) open++;
                            if (m.Get(x, y + 1, z) == 0) open++; if (m.Get(x, y - 1, z) == 0) open++;
                            if (m.Get(x, y, z + 1) == 0) open++; if (m.Get(x, y, z - 1) == 0) open++;
                            bool shapeEdge = (info & VoxelModel.FlagShapeEdge) != 0;   // worn paint on exposed part edges
                            if (open >= 1 && ((shapeEdge && ((h >> 4) & 7) < 4) || (open >= 3 && ((h >> 4) & 7) < 2))) rgb = Mix(rgb, ChipColour, .5f);
                        }
                        if (glow == 0 && !isGround && wy < grimeHeight)
                        {
                            float g = (1 - Mathf.Clamp01(wy / grimeHeight)) * .38f * (lite ? .85f : .7f + ((h >> 8) & 3) * .1f);
                            rgb = Mix(rgb, GrimeColour, g);
                        }
                        m.Cells[k] = VoxelModel.Pack(rgb == 0 ? 0x010101u : rgb, glow);
                    }
        }

        public static uint Hash(int x, int y, int z) => MicroGrid.Hash(x, y, z);

        static uint Scale(uint rgb, float f)
        {
            int r = Mathf.Clamp(Mathf.RoundToInt((rgb >> 16 & 255) * f), 0, 255), g = Mathf.Clamp(Mathf.RoundToInt((rgb >> 8 & 255) * f), 0, 255), b = Mathf.Clamp(Mathf.RoundToInt((rgb & 255) * f), 0, 255);
            return (uint)(r << 16 | g << 8 | b);
        }

        static uint Mix(uint a, uint b, float t)
        {
            int r = Mathf.RoundToInt(Mathf.Lerp(a >> 16 & 255, b >> 16 & 255, t)), g = Mathf.RoundToInt(Mathf.Lerp(a >> 8 & 255, b >> 8 & 255, t)), bl = Mathf.RoundToInt(Mathf.Lerp(a & 255, b & 255, t));
            return (uint)(r << 16 | g << 8 | bl);
        }
    }
}
