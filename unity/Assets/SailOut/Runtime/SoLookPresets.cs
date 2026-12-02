using UnityEngine;

namespace SailOut
{
    // The factory values of the named looks (art: tech-artist 2026-12-01, kr0: "too dark, textures not cartoony").
    // Current is the field defaults of SoToonProfile, kept exactly as it was (time of day off: the scene's own light).
    // The four candidates each set a time of day and re-tune the toon recipe around it; Mobs and Player get their own
    // rim and ink so drones (government red) and Bell-E (crew cyan) read against every light.
    public static class SoLookPresets
    {
        public const string Default = "Current bright";
        public static readonly string[] Titles = { "Current", "Current bright", "Night neon", "Neon dusk", "Golden hour", "Overcast day", "Neon night", "Steel rain", "Sodium district", "Noir neon" };

        static Color C(float r, float g, float b, float a = 1f) => new Color(r, g, b, a);

        public static string Note(string title)
        {
            switch (title)
            {
                case "Night neon": return "Cyberpunk night, lifted: moonlit blue ambient, hazy violet fog, signs bloom hard.";
                case "Neon dusk": return "Magenta-orange horizon, violet streets, neon still the loudest light. The recommended default.";
                case "Golden hour": return "Low warm sun, peach haze, long toon bands; neon turns into accents.";
                case "Overcast day": return "Flat bright daylight, cool blue shadows, thick ink: the most cartoon.";
                case "Neon night": return "The audit's readable night: blue-violet air, grey-blue fog, neon the only saturated light, textures show.";
                case "Steel rain": return "Cold teal-steel rain alley: wet grey-green air, low saturation, signs pop as cyan and white.";
                case "Sodium district": return "Sodium-lamp orange night: amber haze, brown shadows, government red and crew cyan stay the clear accents.";
                case "Noir neon": return "Near-monochrome ink noir: hard contrast, thick ink, one hot pink and cyan neon accent.";
                case "Current bright": return "Current's violet palette, fog and ink with the light lifted everywhere; mobs get a white-hot rim, thick ink and a bright core.";
                default: return "The look as it was: scene light, dark violet fog.";
            }
        }

        // kr0 2026-12-02: "I like Current but the mobs are hard to see and it's a bit too dark. everywhere."
        // Current's palette (violet shade bands, dark violet fog, ink) with a time of day that lifts the light, and mobs on their own toon.
        static void CurrentBright(SoToonProfile p)
        {
            // Calibrated 2026-12-02 in the Uplink scene (tech-artist): the first pass lifted everything to a pale lavender wash (r14 mean 136, sd 64).
            // Exposure was the lever that mattered; ambient is cooler (less violet, so teal paving and red signs keep their hue), the ink stays thick but a hair lifted so it keeps a violet-black.
            p.TimeOfDay = true;
            p.OutlineFade = true; p.OutlineFadeStart = 15f; p.OutlineFadeEnd = 50f; p.OutlineDepth = 0.08f;   // A-4: ground at grazing angles inked a black horizon band 30-90 m out (near-black pixels 22% -> 6% at r20)
            p.OutlineColor = C(0.12f, 0.07f, 0.22f);
            p.TextureImpact = 0.85f;
            p.ShadowDarken = 0.78f; p.ShadowTint = C(0.34f, 0.26f, 0.54f); p.ShadowTintAmount = 0.4f;
            p.SecondBandColor = C(0.3f, 0.23f, 0.5f); p.SecondBandSize = 0.7f; p.LightContribution = 0.8f;
            p.SunColor = C(0.95f, 0.88f, 1.1f); p.SunIntensity = 0.9f; p.SunPitch = 48f; p.SunYaw = 200f;
            p.AmbientSky = C(0.5f, 0.55f, 0.8f); p.AmbientEquator = C(0.42f, 0.46f, 0.68f); p.AmbientGround = C(0.26f, 0.27f, 0.44f); p.AmbientIntensity = 1.1f;
            p.SkyTop = C(0.06f, 0.04f, 0.24f); p.SkyHorizon = C(0.34f, 0.16f, 0.5f); p.SkyExponent = 0.6f;
            p.FogNear = C(0.2f, 0.12f, 0.34f, 0f); p.FogMid = C(0.3f, 0.16f, 0.46f, 0.4f); p.FogFar = C(0.36f, 0.18f, 0.5f, 0.5f); p.FogStart = 30f; p.FogEnd = 420f;
            p.GroundMist = C(0.2f, 0.26f, 0.44f, 0.35f); p.GroundMistAmount = 0.25f;
            p.PostExposure = 0.7f; p.PostSaturation = 4f; p.PostContrast = 0f; p.BloomThreshold = 1.1f; p.BloomIntensity = 1.5f;
            p.Mobs.Mode = SoLookShader.OwnToon;
            p.Mobs.Shade = 0.9f; p.Mobs.Rim = 0.8f; p.Mobs.RimColor = C(3f, 2.4f, 1.6f);   // M3: white-hot rim
            p.Mobs.Outline = 2f; p.Mobs.OutlineColor = C(0.02f, 0.01f, 0.04f); p.Mobs.Glow = 4f;
        }

        /// <summary>Writes a look's values onto a fresh profile (the field defaults are Current).</summary>
        public static void Fill(SoToonProfile p, string title)
        {
            if (title == "Current" || string.IsNullOrEmpty(title)) return;
            if (title == "Current bright") { CurrentBright(p); return; }
            p.TimeOfDay = true;
            p.OutlineFade = true; p.OutlineFadeStart = 15f; p.OutlineFadeEnd = 90f; p.OutlineDepth = 0.04f;
            p.SecondBandSize = 0.55f; p.LightContribution = 0.6f;   // the ink must fade out by 90 m or far blocks fill black (a trailing comment here once swallowed these two values and darkened every named look)
            p.Mobs.Mode = SoLookShader.OwnToon; p.Player.Mode = SoLookShader.OwnToon;
            p.Mobs.Outline = 1f; p.Mobs.OutlineColor = C(0.03f, 0.01f, 0.04f); p.Mobs.Rim = 0.4f; p.Mobs.RimColor = C(1.6f, 0.25f, 0.3f); p.Mobs.Shade = 0.6f; p.Mobs.Glow = 2.5f;
            p.Player.Outline = 0.8f; p.Player.OutlineColor = C(0.02f, 0.01f, 0.05f); p.Player.Rim = 0.4f; p.Player.RimColor = C(0.2f, 1.1f, 1.3f); p.Player.Shade = 0.6f; p.Player.Glow = 2.5f;
            switch (title)
            {
                case "Night neon":
                    p.TextureImpact = 0.75f;
                    p.ShadowDarken = 0.68f; p.ShadowTint = C(0.1f, 0.07f, 0.24f); p.ShadowTintAmount = 0.4f; p.SecondBandColor = C(0.2f, 0.17f, 0.4f);
                    p.SunColor = C(0.6f, 0.7f, 1.2f); p.SunIntensity = 1.0f; p.SunPitch = 52f; p.SunYaw = 150f;
                    p.AmbientSky = C(0.38f, 0.4f, 0.72f); p.AmbientEquator = C(0.3f, 0.28f, 0.52f); p.AmbientGround = C(0.16f, 0.12f, 0.26f); p.AmbientIntensity = 1.2f;
                    p.SkyTop = C(0.04f, 0.03f, 0.16f); p.SkyHorizon = C(0.3f, 0.12f, 0.46f); p.SkyExponent = 0.6f;
                    p.FogNear = C(0.12f, 0.08f, 0.24f, 0f); p.FogMid = C(0.3f, 0.2f, 0.55f, 0.4f); p.FogFar = C(0.45f, 0.26f, 0.72f, 0.65f); p.FogStart = 30f; p.FogEnd = 420f;
                    p.GroundMist = C(0.12f, 0.2f, 0.36f, 0.4f); p.GroundMistAmount = 0.3f;
                    p.PostExposure = 0.95f; p.PostSaturation = 18f; p.PostContrast = 4f; p.BloomThreshold = 0.9f; p.BloomIntensity = 2f;
                    break;
                case "Neon dusk":
                    p.TextureImpact = 0.7f;
                    p.ShadowDarken = 0.7f; p.ShadowTint = C(0.32f, 0.2f, 0.42f); p.ShadowTintAmount = 0.3f; p.SecondBandColor = C(0.3f, 0.2f, 0.42f);
                    p.SunColor = C(1.3f, 0.7f, 0.55f); p.SunIntensity = 1.0f; p.SunPitch = 20f; p.SunYaw = 205f;
                    p.AmbientSky = C(0.55f, 0.46f, 0.66f); p.AmbientEquator = C(0.46f, 0.36f, 0.5f); p.AmbientGround = C(0.24f, 0.18f, 0.26f); p.AmbientIntensity = 0.85f;
                    p.SkyTop = C(0.1f, 0.07f, 0.34f); p.SkyHorizon = C(1f, 0.46f, 0.52f); p.SkyExponent = 0.45f;
                    p.FogNear = C(0.3f, 0.16f, 0.42f, 0f); p.FogMid = C(0.55f, 0.32f, 0.55f, 0.35f); p.FogFar = C(0.95f, 0.5f, 0.6f, 0.6f); p.FogStart = 30f; p.FogEnd = 420f;
                    p.GroundMist = C(0.3f, 0.2f, 0.45f, 0.4f); p.GroundMistAmount = 0.25f;
                    p.PostExposure = 0.7f; p.PostSaturation = 16f; p.PostContrast = 6f; p.BloomThreshold = 1.0f; p.BloomIntensity = 1.5f;
                    break;
                case "Golden hour":
                    p.TextureImpact = 0.65f;
                    p.ShadowDarken = 0.64f; p.ShadowTint = C(0.3f, 0.14f, 0.32f); p.ShadowTintAmount = 0.45f; p.SecondBandColor = C(0.34f, 0.2f, 0.3f);
                    p.RimColor = C(1.2f, 0.62f, 0.3f); p.ShineColor = C(1.2f, 0.8f, 0.5f);
                    p.SunColor = C(1.3f, 0.78f, 0.45f); p.SunIntensity = 1.3f; p.SunPitch = 24f; p.SunYaw = 140f;
                    p.AmbientSky = C(0.62f, 0.52f, 0.58f); p.AmbientEquator = C(0.5f, 0.38f, 0.38f); p.AmbientGround = C(0.28f, 0.2f, 0.2f); p.AmbientIntensity = 1.05f;
                    p.SkyTop = C(0.36f, 0.5f, 0.86f); p.SkyHorizon = C(1f, 0.72f, 0.42f); p.SkyExponent = 0.7f;
                    p.FogNear = C(0.7f, 0.5f, 0.4f, 0f); p.FogMid = C(0.92f, 0.62f, 0.46f, 0.35f); p.FogFar = C(1f, 0.74f, 0.5f, 0.6f); p.FogStart = 35f; p.FogEnd = 450f;
                    p.GroundMist = C(0.9f, 0.6f, 0.4f, 0.35f); p.GroundMistAmount = 0.2f;
                    p.PostExposure = 0.4f; p.PostSaturation = 14f; p.PostContrast = 6f; p.BloomThreshold = 1.3f; p.BloomIntensity = 1.0f; p.GlowBoost = 2f;
                    break;
                case "Overcast day":
                    p.TextureImpact = 0.6f;
                    p.ShadowDarken = 0.66f; p.ShadowTint = C(0.25f, 0.26f, 0.5f); p.ShadowTintAmount = 0.45f; p.SecondBandColor = C(0.4f, 0.42f, 0.6f);
                    p.OutlineThickness = 2; p.OutlineNormals = 0.2f;
                    p.SunColor = C(1.05f, 1f, 0.92f); p.SunIntensity = 1.1f; p.SunPitch = 55f; p.SunYaw = 40f;
                    p.AmbientSky = C(0.72f, 0.8f, 0.92f); p.AmbientEquator = C(0.56f, 0.6f, 0.68f); p.AmbientGround = C(0.32f, 0.32f, 0.36f); p.AmbientIntensity = 1.0f;
                    p.SkyTop = C(0.42f, 0.64f, 0.95f); p.SkyHorizon = C(0.86f, 0.93f, 1f); p.SkyExponent = 0.8f;
                    p.FogNear = C(0.7f, 0.78f, 0.9f, 0f); p.FogMid = C(0.76f, 0.84f, 0.96f, 0.35f); p.FogFar = C(0.84f, 0.9f, 1f, 0.6f); p.FogStart = 40f; p.FogEnd = 480f;
                    p.GroundMist = C(0.72f, 0.74f, 0.8f, 0.3f); p.GroundMistAmount = 0.15f;
                    p.PostExposure = 0.1f; p.LightContribution = 0.3f; p.PostSaturation = 20f; p.PostContrast = 8f; p.BloomThreshold = 1.6f; p.BloomIntensity = 0.8f; p.GlowBoost = 1.6f;
                    break;
                case "Neon night":
                    p.TextureImpact = 0.7f; p.SunPitch = 48f;
                    p.OutlineFadeStart = 25f; p.OutlineFadeEnd = 140f; p.OutlineThickness = 1; p.OutlineColor = C(0.03f, 0.03f, 0.08f); p.OutlineDepth = 0.04f; p.OutlineNormals = 0.3f;
                    p.ShadowDarken = 0.75f; p.ShadowTint = C(0.16f, 0.14f, 0.3f); p.ShadowTintAmount = 0.3f; p.SecondBand = true; p.SecondBandColor = C(0.28f, 0.26f, 0.44f); p.SecondBandSize = 0.55f;
                    p.LightContribution = 0.7f; p.LightFalloff = 0.35f; p.ShadowsFromLights = 0.35f;
                    p.SunColor = C(0.78f, 0.84f, 1.1f); p.SunIntensity = 1.35f; p.SunYaw = 150f;
                    p.AmbientSky = C(0.5f, 0.55f, 0.74f); p.AmbientEquator = C(0.42f, 0.42f, 0.58f); p.AmbientGround = C(0.24f, 0.22f, 0.32f); p.AmbientIntensity = 1.15f;
                    p.SkyTop = C(0.05f, 0.06f, 0.2f); p.SkyHorizon = C(0.34f, 0.22f, 0.5f); p.SkyExponent = 0.6f;
                    p.FogNear = C(0.14f, 0.14f, 0.26f, 0f); p.FogMid = C(0.24f, 0.24f, 0.42f, 0.28f); p.FogFar = C(0.34f, 0.3f, 0.52f, 0.5f); p.FogStart = 45f; p.FogEnd = 380f;
                    p.GroundMist = C(0.14f, 0.22f, 0.36f, 0.3f); p.GroundMistAmount = 0.2f;
                    p.PostExposure = 0.9f; p.PostSaturation = 6f; p.PostContrast = 6f; p.BloomThreshold = 1.0f; p.BloomIntensity = 1.4f; p.GlowBoost = 2.2f;
                    break;
                case "Steel rain":
                    p.TextureImpact = 0.75f; p.SunPitch = 55f;
                    p.OutlineFadeStart = 25f; p.OutlineFadeEnd = 130f; p.OutlineColor = C(0.02f, 0.04f, 0.06f); p.OutlineNormals = 0.3f;
                    p.ShadowDarken = 0.72f; p.ShadowTint = C(0.1f, 0.17f, 0.21f); p.ShadowTintAmount = 0.35f; p.SecondBandColor = C(0.2f, 0.29f, 0.34f); p.LightContribution = 0.7f; p.LightFalloff = 0.35f;
                    p.SunColor = C(0.72f, 0.88f, 0.98f); p.SunIntensity = 1.3f; p.SunYaw = 160f;
                    p.AmbientSky = C(0.48f, 0.6f, 0.66f); p.AmbientEquator = C(0.38f, 0.47f, 0.53f); p.AmbientGround = C(0.2f, 0.25f, 0.29f); p.AmbientIntensity = 1.15f;
                    p.SkyTop = C(0.04f, 0.07f, 0.1f); p.SkyHorizon = C(0.22f, 0.36f, 0.42f); p.SkyExponent = 0.6f;
                    p.FogNear = C(0.1f, 0.16f, 0.2f, 0f); p.FogMid = C(0.2f, 0.31f, 0.37f, 0.3f); p.FogFar = C(0.3f, 0.43f, 0.49f, 0.55f); p.FogStart = 40f; p.FogEnd = 360f;
                    p.GroundMist = C(0.2f, 0.34f, 0.4f, 0.35f); p.GroundMistAmount = 0.28f;
                    p.PostExposure = 0.9f; p.PostSaturation = -4f; p.PostContrast = 8f; p.BloomThreshold = 1.1f; p.BloomIntensity = 1.3f; p.GlowBoost = 2.4f;
                    break;
                case "Sodium district":
                    p.TextureImpact = 0.7f; p.SunPitch = 45f;
                    p.OutlineFadeStart = 25f; p.OutlineFadeEnd = 130f; p.OutlineColor = C(0.05f, 0.03f, 0.03f); p.OutlineNormals = 0.3f;
                    p.ShadowDarken = 0.72f; p.ShadowTint = C(0.22f, 0.13f, 0.14f); p.ShadowTintAmount = 0.35f; p.SecondBandColor = C(0.34f, 0.24f, 0.22f); p.LightContribution = 0.7f; p.LightFalloff = 0.35f;
                    p.SunColor = C(1.2f, 0.76f, 0.42f); p.SunIntensity = 1.3f; p.SunYaw = 200f;
                    p.AmbientSky = C(0.6f, 0.5f, 0.44f); p.AmbientEquator = C(0.5f, 0.4f, 0.35f); p.AmbientGround = C(0.26f, 0.2f, 0.18f); p.AmbientIntensity = 1.1f;
                    p.SkyTop = C(0.07f, 0.05f, 0.08f); p.SkyHorizon = C(0.7f, 0.38f, 0.16f); p.SkyExponent = 0.55f;
                    p.FogNear = C(0.18f, 0.12f, 0.1f, 0f); p.FogMid = C(0.38f, 0.25f, 0.17f, 0.3f); p.FogFar = C(0.55f, 0.35f, 0.21f, 0.55f); p.FogStart = 40f; p.FogEnd = 380f;
                    p.GroundMist = C(0.4f, 0.26f, 0.16f, 0.3f); p.GroundMistAmount = 0.2f;
                    p.RimColor = C(1.2f, 0.62f, 0.3f); p.ShineColor = C(1.2f, 0.8f, 0.5f);
                    p.PostExposure = 0.8f; p.PostSaturation = 0f; p.PostContrast = 8f; p.BloomThreshold = 1.1f; p.BloomIntensity = 1.3f; p.GlowBoost = 2.2f;
                    p.Mobs.RimColor = C(1.8f, 0.15f, 0.2f); p.Mobs.Rim = 0.5f;
                    break;
                case "Noir neon":
                    p.TextureImpact = 0.8f; p.SunPitch = 40f;
                    p.OutlineThickness = 2; p.OutlineFadeStart = 30f; p.OutlineFadeEnd = 150f; p.OutlineColor = C(0f, 0f, 0.02f); p.OutlineNormals = 0.35f; p.OutlineDepth = 0.03f;
                    p.ShadowDarken = 0.55f; p.ShadowTint = C(0.04f, 0.04f, 0.09f); p.ShadowTintAmount = 0.5f; p.SecondBandColor = C(0.14f, 0.14f, 0.2f); p.SecondBandSize = 0.5f; p.LightContribution = 0.8f; p.LightFalloff = 0.3f;
                    p.SunColor = C(0.9f, 0.95f, 1.1f); p.SunIntensity = 1.5f; p.SunYaw = 170f;
                    p.AmbientSky = C(0.46f, 0.47f, 0.54f); p.AmbientEquator = C(0.36f, 0.36f, 0.42f); p.AmbientGround = C(0.18f, 0.18f, 0.22f); p.AmbientIntensity = 1.1f;
                    p.SkyTop = C(0.02f, 0.02f, 0.04f); p.SkyHorizon = C(0.16f, 0.16f, 0.2f); p.SkyExponent = 0.5f;
                    p.FogNear = C(0.08f, 0.08f, 0.1f, 0f); p.FogMid = C(0.17f, 0.17f, 0.21f, 0.3f); p.FogFar = C(0.3f, 0.3f, 0.35f, 0.55f); p.FogStart = 35f; p.FogEnd = 340f;
                    p.GroundMist = C(0.2f, 0.2f, 0.26f, 0.3f); p.GroundMistAmount = 0.2f;
                    p.RimColor = C(1.3f, 0.2f, 0.7f); p.ShineColor = C(1f, 0.9f, 0.95f);
                    p.PostExposure = 0.85f; p.PostSaturation = -22f; p.PostContrast = 18f; p.BloomThreshold = 0.9f; p.BloomIntensity = 1.8f; p.GlowBoost = 3.4f;
                    p.Mobs.Glow = 3.4f; p.Player.Glow = 3.4f; p.Mobs.Outline = 1.5f; p.Player.Outline = 1.2f;
                    break;
            }
        }
    }
}
