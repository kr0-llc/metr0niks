using UnityEngine;

namespace Metr0niks.ArtBoards
{
    public enum Faction { Crew, Government, Neutral }

    // One board look: voxel size, how colour is treated per voxel, lights, and post. The three styles differ in
    // the voxels themselves (size, palette, per-voxel treatment), not only in post.
    public sealed class BoardStyle
    {
        public string Letter, Name, File;
        public string[] Notes;
        public string Subtitle;
        public float Voxel;                 // metres, at the 10 m mech
        public bool Proto;                  // board D: the original prototype's flat slab look and cast
        public float GrimeHeight = 8.75f;   // grime fades out this high (1.4 m on the 1.6 m mech, scaled to 10 m)
        public int MechVoxels => Mathf.RoundToInt(BoardSubjects.MechHeight / Voxel);

        // per-voxel treatment
        public bool Palette8, Noise, Chips, Grime, Tags, AO, EdgeGlow, Holo;
        public float BodyDark = 1;          // multiplies body colours (Hardlight's dark matte)

        // light and colour
        public Color BoardBg, PanelBg, Ink;
        public Color Key; public float KeyIntensity; public Vector3 KeyAngles;
        public Color Rim; public float RimIntensity; public Vector3 RimAngles;
        public Color AmbSky, AmbGround;
        public float AOStrength, Gloss, GlowGain = 1;
        public Color LampColor; public float LampIntensity;   // a sodium point lamp per panel (0 = none)
        public Color CrewFill; public float CrewFillIntensity; // near the crew a cool fill replaces the sodium lamp (0 = sodium)
        public float CrewBody = 1;                             // brightness of crew bodies (Hardlight darkens only the others)
        public Color FogColor; public float FogAmount, FogHeight = 1;

        // post
        public bool Aces; public float Bloom, BloomThreshold = 1, Vignette, Exposure;

        public static readonly uint[] Eight =
        {
            0xEE9F78, // salmon
            0x8DB59C, // sage
            0xD9C7A0, // cream
            0x2B2F3A, // ink
            0x5D6675, // slate
            0x9A968E, // concrete
            0xFF9A2E, // sodium
            0xD5DAE2, // police white (cyan stays in the light, so the police never borrow the crew's cream or sage)
        };

        public static readonly BoardStyle[] All =
        {
            new BoardStyle
            {
                Letter = "A", Name = "Street Block", File = "a-street-block.png", Voxel = 1.25f,
                Subtitle = "Hardlight Raid: wet night streets, sodium government, cyan and pink crew",
                Notes = new[] { "1.25 m voxels: 8 to the 10 m mech", "Flat colour, 8-colour palette", "Sodium lamps, cyan rim, no bloom" },
                Palette8 = true,
                BoardBg = C(0x12141a), PanelBg = C(0x1c2130), Ink = C(0xe9e4da),
                Key = C(0xffd8b0), KeyIntensity = 1.4f, KeyAngles = new Vector3(42, 140, 0),
                Rim = C(0x3fd8ff), RimIntensity = .4f, RimAngles = new Vector3(18, -35, 0),
                AmbSky = C(0x4a5270), AmbGround = C(0x2f2a28), AOStrength = 0, Gloss = 0, GlowGain = .55f,
                LampColor = C(0xff9a2e), LampIntensity = 7,
                Aces = false, Bloom = 0, Vignette = 0,
            },
            new BoardStyle
            {
                Letter = "B", Name = "Grime Micro", File = "b-grime-micro.png", Voxel = .3125f,
                Subtitle = "Hardlight Raid: wet night streets, sodium government, cyan and pink crew",
                Notes = new[] { "0.31 m voxels: 32 to the 10 m mech", "Noise, chips, tags, street grime", "Wet street, AO, sodium, low bloom" },
                Noise = true, Chips = true, Grime = true, Tags = true, AO = true,
                BoardBg = C(0x0f1115), PanelBg = C(0x161a22), Ink = C(0xe9e4da),
                Key = C(0xffe2c6), KeyIntensity = 1.6f, KeyAngles = new Vector3(38, 145, 0),
                Rim = C(0x7fe4ff), RimIntensity = .55f, RimAngles = new Vector3(16, -35, 0),
                AmbSky = C(0x7480b0), AmbGround = C(0x3a312a), AOStrength = 1, Gloss = 1, GlowGain = 1.1f,
                LampColor = C(0xff8a2a), LampIntensity = 7, CrewFill = C(0xe4ecff), CrewFillIntensity = 3,
                Aces = true, Bloom = .45f, BloomThreshold = 1, Vignette = .2f, Exposure = .35f,
            },
            new BoardStyle
            {
                Letter = "C", Name = "Hardlight", File = "c-hardlight.png", Voxel = .625f,
                Subtitle = "Hardlight Raid: wet night streets, sodium government, cyan and pink crew",
                Notes = new[] { "0.63 m voxels: 16 to the 10 m mech", "Dark government, glowing edges", "Holograms, fog, strong bloom" },
                EdgeGlow = true, Holo = true, AO = true, BodyDark = .55f,
                BoardBg = C(0x06070b), PanelBg = C(0x0a0d16), Ink = C(0xe9e4da),
                Key = C(0x9aa6ff), KeyIntensity = 1.2f, KeyAngles = new Vector3(40, 150, 0),
                Rim = C(0x3fd8ff), RimIntensity = .5f, RimAngles = new Vector3(15, -35, 0),
                AmbSky = C(0x2c3452), AmbGround = C(0x101218), AOStrength = .7f, Gloss = .6f, GlowGain = 1.3f,
                LampColor = C(0xff7a1a), LampIntensity = 3, CrewFill = C(0xf2eee8), CrewFillIntensity = 3.5f, CrewBody = .9f,
                FogColor = C(0x1a2440), FogAmount = .55f, FogHeight = .9f,
                Aces = true, Bloom = 1.8f, BloomThreshold = .8f, Vignette = .35f, Exposure = .1f,
            },
            new BoardStyle
            {
                Letter = "D", Name = "Prototype One", File = "d-prototype-one.png", Voxel = 1f, Proto = true,
                Subtitle = "The original prototype look: gunmetal and orange, red-lit enemies, tan town blocks",
                Notes = new[] { "1 m voxels: 10 to the 10 m mech", "Flat slabs: no noise, AO, gloss or bloom", "12 colours, one soft sun" },
                BoardBg = C(0x090c12), PanelBg = C(0x10151f), Ink = C(0xe9e4da),
                Key = C(0xfff0d8), KeyIntensity = 1.35f, KeyAngles = new Vector3(48, 140, 0),
                Rim = C(0x3fd8ff), RimIntensity = 0, RimAngles = new Vector3(18, -35, 0),
                AmbSky = C(0x9aa4c0), AmbGround = C(0x555b6c), AOStrength = 0, Gloss = 0, GlowGain = .5f,
                LampIntensity = 0,
                Aces = false, Bloom = 0, Vignette = 0,
            },
        };

        // Board D's own 12 colours (art/prototype/{mechs,enemies,world}.png)
        public static readonly uint[] PaletteD =
        {
            0x363C47, // dark steel (enemies, the road deck)
            0x5C6A80, // gunmetal blue (the Brawler, the bot, the shield slab)
            0x8D949D, // light steel (lane dashes, spike tip, plinth caps)
            0xE8742A, // orange panels
            0x2EE6FF, // cyan visor, windows, reactor
            0xD9A82B, // hazard yellow, overpass rails
            0xFF5A48, // red enemy lights
            0xD9B97A, // tan houses and crates
            0x6E9A4A, // green houses
            0xB4532F, // terracotta
            0x8F8D86, // concrete pillars
            0x7A5C46, // brown awnings, doors, crates
        };

        public static Color C(uint rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);

        public static uint FactionGlow(Faction f) => f == Faction.Crew ? 0x3FD8FFu : f == Faction.Government ? 0xFF6A10u : 0xC9D2DCu;
    }

    // Per-voxel treatment for a style, run after voxelizing. Deterministic: noise comes from a hash of the cell.
    public static class StyleFx
    {
        public const uint Pink = 0xFF4F9A, Cyan = 0x3FD8FF, ChipColour = 0xD6CEC0, GrimeColour = 0x2E2820;

        public static void Apply(VoxelModel m, BoardStyle s, Faction faction, bool isGround)
        {
            var src = (uint[])m.Cells.Clone();
            uint factionGlow = BoardStyle.FactionGlow(faction);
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
                        var wy = m.CellCenter(x, y, z).y;
                        uint h = Hash(m.Origin.x + x, m.Origin.y + y, m.Origin.z + z);

                        if (s.Palette8 && glow == 0) rgb = Nearest(rgb);

                        if (s.Noise && glow == 0)
                        {
                            float n = ((h & 3) - 1.5f) * .055f;   // four levels, about +-8%
                            rgb = Scale(rgb, 1 + n);
                        }
                        if (s.Chips && glow == 0 && !isGround && (info & VoxelModel.FlagTag) == 0)
                        {
                            int open = 0;
                            if (m.Get(x + 1, y, z) == 0) open++; if (m.Get(x - 1, y, z) == 0) open++;
                            if (m.Get(x, y + 1, z) == 0) open++; if (m.Get(x, y - 1, z) == 0) open++;
                            if (m.Get(x, y, z + 1) == 0) open++; if (m.Get(x, y, z - 1) == 0) open++;
                            bool shapeEdge = (info & VoxelModel.FlagShapeEdge) != 0;   // worn paint on exposed part edges
                            if (open >= 1 && ((shapeEdge && ((h >> 4) & 7) < 4) || (open >= 3 && ((h >> 4) & 7) < 2))) rgb = Mix(rgb, ChipColour, .5f);
                        }
                        if (s.Grime && glow == 0 && !isGround && wy < s.GrimeHeight)
                        {
                            float g = (1 - Mathf.Clamp01(wy / s.GrimeHeight)) * .38f * (.7f + ((h >> 8) & 3) * .1f);
                            rgb = Mix(rgb, GrimeColour, g);
                        }
                        if (s.BodyDark < 1 && glow == 0 && faction == Faction.Crew && !isGround)
                            rgb = Scale(rgb, s.CrewBody);
                        else if (s.BodyDark < 1 && glow == 0)
                        {
                            float dark = (info & VoxelModel.FlagGlass) != 0 ? Mathf.Min(1, s.BodyDark * 1.8f) : s.BodyDark;
                            if (!isGround) rgb = Scale(Desaturate(rgb, .35f), dark);
                            else rgb = Scale(rgb, .7f);
                        }
                        if (s.EdgeGlow && ((info & VoxelModel.FlagEdge) != 0 || (info & VoxelModel.FlagAccent) != 0))
                        {
                            rgb = factionGlow; glow = (byte)((info & VoxelModel.FlagAccent) != 0 ? 26 : 60);
                        }
                        m.Cells[k] = VoxelModel.Pack(rgb == 0 ? 0x010101u : rgb, glow);
                    }
        }

        public static uint Hash(int x, int y, int z)
        {
            unchecked
            {
                uint h = (uint)(x * 73856093) ^ (uint)(y * 19349663) ^ (uint)(z * 83492791);
                h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
                return h;
            }
        }

        public static uint Nearest(uint rgb)
        {
            float r = (rgb >> 16 & 255), g = (rgb >> 8 & 255), b = (rgb & 255);
            uint best = BoardStyle.Eight[0]; float bd = float.MaxValue;
            foreach (var p in BoardStyle.Eight)
            {
                float dr = r - (p >> 16 & 255), dg = g - (p >> 8 & 255), db = b - (p & 255);
                float d = dr * dr * .3f + dg * dg * .59f + db * db * .11f;
                if (d < bd) { bd = d; best = p; }
            }
            return best;
        }

        public static uint Scale(uint rgb, float f)
        {
            int r = Mathf.Clamp(Mathf.RoundToInt((rgb >> 16 & 255) * f), 0, 255), g = Mathf.Clamp(Mathf.RoundToInt((rgb >> 8 & 255) * f), 0, 255), b = Mathf.Clamp(Mathf.RoundToInt((rgb & 255) * f), 0, 255);
            return (uint)(r << 16 | g << 8 | b);
        }

        public static uint Mix(uint a, uint b, float t)
        {
            int r = Mathf.RoundToInt(Mathf.Lerp(a >> 16 & 255, b >> 16 & 255, t)), g = Mathf.RoundToInt(Mathf.Lerp(a >> 8 & 255, b >> 8 & 255, t)), bl = Mathf.RoundToInt(Mathf.Lerp(a & 255, b & 255, t));
            return (uint)(r << 16 | g << 8 | bl);
        }

        static uint Desaturate(uint rgb, float t)
        {
            float r = rgb >> 16 & 255, g = rgb >> 8 & 255, b = rgb & 255;
            uint grey = (uint)Mathf.RoundToInt(r * .3f + g * .59f + b * .11f);
            return Mix(rgb, grey << 16 | grey << 8 | grey, t);
        }
    }
}
