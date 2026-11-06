using System;
using UnityEngine;

namespace CircuitForms.EditorTools
{
    // The art directions to try. Palette numbers are the pack's SimplePalette files; -1 keeps the shipped texture.
    public static class CfLookTable
    {
        public const int Gray = 999;   // the pack's Gray_Value strip

        public static CfLook[] Build(Func<int, Texture2D> palette)
        {
            Texture2D P(int n) => n < 0 ? null : palette(n);
            return new[]
            {
                new CfLook { Name = "Stock", EnvPalette = P(-1), MechPalette = P(-1), Glow = 1f, SunIntensity = 1f,
                    Sun = Color.white, Ambient = C(0.55f, 0.55f, 0.58f), Sky = C(0.14f, 0.15f, 0.18f) },
                new CfLook { Name = "Night Grid", EnvPalette = P(31), MechPalette = P(39), Glow = 2f, SunIntensity = 0.25f,
                    Sun = C(0.5f, 0.6f, 1f), Ambient = C(0.08f, 0.09f, 0.16f), Sky = C(0.02f, 0.02f, 0.06f),
                    Outline = C(0.1f, 0.9f, 1f), Fog = C(0.02f, 0.03f, 0.09f), FogDensity = 0.012f },
                new CfLook { Name = "Rust Sun", EnvPalette = P(3), MechPalette = P(0), Glow = 0.4f, SunIntensity = 1.6f,
                    Sun = C(1f, 0.72f, 0.45f), Ambient = C(0.4f, 0.3f, 0.26f), Sky = C(0.75f, 0.45f, 0.25f),
                    Fog = C(0.75f, 0.45f, 0.25f), FogDensity = 0.01f },
                new CfLook { Name = "Paper", EnvPalette = P(Gray), MechPalette = P(0), Glow = 0.3f, SunIntensity = 1.2f,
                    Sun = Color.white, Ambient = C(0.75f, 0.73f, 0.68f), Sky = C(0.93f, 0.91f, 0.85f),
                    Outline = C(0.08f, 0.07f, 0.07f), Fog = C(0.93f, 0.91f, 0.85f), FogDensity = 0.014f },
                new CfLook { Name = "Blueprint", EnvPalette = P(8), MechPalette = P(8), Glow = 1f, SunIntensity = 0.4f,
                    Sun = Color.white, Ambient = C(0.3f, 0.4f, 0.7f), Sky = C(0.05f, 0.12f, 0.3f),
                    Outline = C(0.85f, 0.93f, 1f), Fog = C(0.05f, 0.12f, 0.3f), FogDensity = 0.008f },
            };
        }

        static Color C(float r, float g, float b) => new Color(r, g, b);
    }
}
