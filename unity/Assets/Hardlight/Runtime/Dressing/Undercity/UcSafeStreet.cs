using UnityEngine;

namespace Hardlight.Runtime.Dressing
{
    /// District 1 item 5 (`look ucsafered`, tech-artist 2026-11-30): red is the State's colour; on the ground of the slum bands, where the crew drops
    /// in and no State unit stands, a red light reads as a hazard or an enemy. Ground light there (wet-street lobes, night pools, sign-lit puddles)
    /// takes sodium at the same value instead. The sign itself keeps its colour. Pure, view only.
    public static class UcSafeStreet
    {
        /// The slum bands: the west of the Undercity map (the drop street at x 14, the low slum to the market's west edge).
        public const float MaxX = 120f;
        /// A colour counts as State red when its hue is within RedHue degrees of 0 and its saturation is at least MinSat.
        public const float RedHue = 22f, MinSat = 0.35f, SodiumHue = 30f, SodiumSat = 0.85f;

        public static bool InSafe(Vector3 at) => at.x < MaxX;

        public static bool IsRed(Color c)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            float deg = h * 360f;
            return s >= MinSat && v > 0.001f && (deg <= RedHue || deg >= 360f - RedHue);
        }

        /// The ground light a source of colour c throws at 'at': sodium at c's value when c is red and 'at' is in the slum bands (and the switch is on), else c. Alpha kept.
        public static Color Ground(Color c, Vector3 at, bool on)
        {
            if (!on || !InSafe(at) || !IsRed(c)) return c;
            Color.RGBToHSV(c, out _, out _, out float v);
            var o = Color.HSVToRGB(SodiumHue / 360f, SodiumSat, v, true); o.a = c.a; return o;
        }
    }
}
