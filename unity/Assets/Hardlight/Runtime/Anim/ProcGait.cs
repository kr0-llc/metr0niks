using UnityEngine;

namespace Hardlight.Runtime
{
    // Procedural gait helpers, all pure: a leg's phase in the cycle, its stance or swing progress, the swing's ease and lift, and
    // where a planted foot sits in the body frame after the body has moved on. Code review "Animation" Phase 0 helper; the Warden's
    // crab gait (WardenGait) is its first user. Body frame: x right, z forward, y up (Unity).
    public static class ProcGait
    {
        public struct Leg
        {
            public bool Stance;   // the foot is down
            public float T;       // 0..1 through the stance (Stance) or the swing
            public float Phase;   // the leg's own phase, 0..1 (stance is [0, duty))
        }

        /// The offset that starts leg i's swing at cycle phase swingStart (0..1) with stance share duty: legs swing in the order of their starts.
        public static float Offset(float swingStart, float duty) => Frac(duty - swingStart);

        /// A leg at cycle phase cycle (any real; wraps), its offset and the stance share duty (0 < duty < 1).
        public static Leg At(float cycle, float offset, float duty)
        {
            float p = Frac(cycle + offset);
            return p < duty ? new Leg { Stance = true, T = p / duty, Phase = p } : new Leg { Stance = false, T = (p - duty) / (1f - duty), Phase = p };
        }

        /// The swing's travel, 0..1 over the swing: slow off the ground and into the plant (smootherstep).
        public static float SwingEase(float t) { t = Mathf.Clamp01(t); return t * t * t * (t * (t * 6f - 15f) + 10f); }

        /// The swing's lift, 0 at lift-off and touch-down, 1 at mid swing.
        public static float Lift(float t) => Mathf.Sin(Mathf.PI * Mathf.Clamp01(t));

        public static float Frac(float x) { float f = x - Mathf.Floor(x); return f >= 1f ? 0f : f; }

        public static float Smooth(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }

        /// Where a world-fixed point that sits at h (body frame) now sits after the body moves on by sigma units of travel at a constant twist:
        /// u, the body's velocity per unit travel (x right, z forward), and k, its yaw per unit travel (radians, + turns right). Negative sigma looks back.
        /// Exact for a steady walk, turn or arc, so a foot placed with it stays put in the world while the body moves (y is kept).
        public static Vector3 Drift(Vector3 h, Vector2 u, float k, float sigma)
        {
            float a = -k * sigma;   // the body turns k sigma, so the point turns the other way in its frame
            float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
            float x = h.x * ca + h.z * sa, z = -h.x * sa + h.z * ca;
            // minus the integral of the turning frame's view of u over the travel: C = sin(k s)/k, S = (1 - cos(k s))/k
            float ks = k * sigma, C, S;
            if (Mathf.Abs(ks) < 1e-3f) { C = sigma * (1f - ks * ks / 6f); S = sigma * ks * 0.5f; }
            else { C = Mathf.Sin(ks) / k; S = (1f - Mathf.Cos(ks)) / k; }
            x -= u.x * C - u.y * S;
            z -= u.x * S + u.y * C;
            return new Vector3(x, h.y, z);
        }
    }
}
