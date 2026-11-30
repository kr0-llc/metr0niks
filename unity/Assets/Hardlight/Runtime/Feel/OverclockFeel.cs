using UnityEngine;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Feel
{
    // The Overclock feel numbers (GDD-D107; kr0 2026-11-13: "when picking up overdrive we need some juice to know what happened").
    // Pure, so the tests read them. Views only: the sim never reads any of it.
    public static class OverclockFeel
    {
        public const string Word = "OVERCLOCK";
        public const float WordDelay = 0.5f;           // GF-8: the word follows the flare, tint and punch, so a vault crack's CRACKED (0 s) and +N CUBES (0.25 s) do not stack with it
        public const float StampTime = 0.8f;           // the big word under the crosshair
        public const float EdgeAlpha = 0.5f;           // the screen-edge tint at the pickup (scaled by FeelSettings.Flash)
        public const float PunchDeg = -3f;             // lens punch, zoom in; none with reduced effects
        public const float Trauma = 0.08f;             // a small shake (scaled by FeelSettings.ShakeScale)
        public const float PickupVolume = 0.85f, EndVolume = 0.4f, PartnerVolume = 0.45f;
        public const float FlareTime = 0.55f, FlareRadius = 7f;
        public const float AuraRadius = 3.4f, AuraFadeIn = 0.25f, AuraFadeOut = 1.5f;
        public const int Streaks = 14;
        public static readonly Color Colour = PInk.Pink;

        /// Aura strength 0..1 from the effect's time left: a quick rise at the pickup, a soft fade over the last second and a half.
        public static float AuraStrength(float left, float total)
        {
            if (left <= 0f || total <= 0f) return 0f;
            float rise = Mathf.Clamp01((total - left) / AuraFadeIn);
            float fall = Mathf.Clamp01(left / AuraFadeOut);
            return Mathf.Min(rise, fall);
        }

        /// The aura's breathing: a steady glow with reduced effects (no shimmer motion).
        public static float Pulse(float time, bool reduced) => reduced ? 1f : 0.78f + 0.22f * Mathf.Sin(time * 9f);

        /// The heat bar's glow while heat builds faster: 0 off, up to 1; steady when reduced.
        public static float HeatGlow(bool active, float time, bool reduced) => !active ? 0f : reduced ? 0.8f : 0.55f + 0.45f * (0.5f + 0.5f * Mathf.Sin(time * 7f));

        /// How many rising shimmer lines the aura draws (none with reduced effects).
        public static int Shimmer(bool reduced) => reduced ? 0 : 6;

        /// Whether the pickup's screen-space pieces (word, edge tint, lens punch) play: only on the taker's own screen.
        public static bool ScreenPieces(int mech, int local) => mech == local;

        /// The pickup's strength on this machine: the taker's own full, a partner's smaller (burst and sound at the partner's mech only).
        public static float Scale(int mech, int local) => mech == local ? 1f : 0.55f;
    }
}
