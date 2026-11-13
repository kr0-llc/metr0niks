using UnityEngine;

namespace Hardlight.Runtime.Ui
{
    // The nudge wiggle on a HUD element (GDD-D106): every Period a short shake with a scale pulse, still in between. No strobe: no
    // colour or brightness flicker. Reduced effects: no motion at all, a steady highlight (the HUD tints the element Highlight).
    public static class TipWiggle
    {
        public const float Period = 2f, Shake = 0.5f, MaxAngle = 6f, MaxPulse = 0.1f, Hz = 6f;
        public static readonly Color Highlight = new Color(1f, 0.31f, 0.6f);   // the crew pink, #ff4f9a

        /// 0..1 through the shake part of the cycle; -1 outside it.
        static float Phase(float t) { float p = t % Period; return p < Shake ? p / Shake : -1f; }

        /// Tilt in degrees: a decaying side-to-side shake.
        public static float Angle(float t, bool reduced)
        {
            float k = Phase(t); if (reduced || k < 0f) return 0f;
            return MaxAngle * (1f - k) * Mathf.Sin(k * Shake * Hz * 2f * Mathf.PI);
        }

        /// Scale factor: one swell and back over the shake.
        public static float Scale(float t, bool reduced)
        {
            float k = Phase(t); if (reduced || k < 0f) return 1f;
            return 1f + MaxPulse * Mathf.Sin(k * Mathf.PI);
        }
    }
}
