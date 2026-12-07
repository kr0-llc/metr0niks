using UnityEngine;

namespace Hardlight.Runtime.Feel
{
    // kr0 report 8adc17c1 (2026-12-07): "we need some juice for the overheat condition for the mech". The lockout (Mech.Over > 0) reads on
    // the frame and the HUD, not only in a toast: the onset kicks the lens and vents a big burst (FeelCues, HlEv.Overheat), the frame keeps
    // venting steam off its back while it is locked (the puffs thin as it cools), and the heat bar throbs white-hot. Views only: pure here,
    // HlFeel vents the steam and HlHud throbs the bar.
    public static class OverheatFeel
    {
        public const float PuffEvery = 0.2f, VentY = 4.5f;
        public const int PuffMax = 6, PuffMin = 2;
        public const float BarHz = 4f, BarMax = 0.55f, BarCalm = 0.3f;

        /// The steam puffs to vent this frame (0 most frames): the vent timer runs while locked, one burst every PuffEvery (twice that
        /// under reduced effects), PuffMax at the lock's start thinning to PuffMin as it runs out. over: seconds of lock left; lockout: its length.
        public static int Puffs(ref float t, float dt, float over, float lockout, bool reduced)
        {
            if (over <= 0f) { t = 0f; return 0; }
            t += Mathf.Max(0f, dt);
            if (t < PuffEvery * (reduced ? 2f : 1f)) return 0;
            t = 0f;
            float share = Mathf.Clamp01(over / Mathf.Max(0.01f, lockout));
            return Mathf.RoundToInt(Mathf.Lerp(PuffMin, PuffMax, share));
        }

        /// The heat bar's white-hot throb while locked (0..BarMax toward white): none when not locked, a steady BarCalm under reduced effects.
        public static float BarPulse(float over, float time, bool reduced)
            => over <= 0f ? 0f : reduced ? BarCalm : BarMax * (0.5f + 0.5f * Mathf.Sin(time * BarHz * 2f * Mathf.PI));
    }
}
