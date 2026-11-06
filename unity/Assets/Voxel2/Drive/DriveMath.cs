using System;

namespace Voxel2
{
    // Pure maths for the drive toy. No UnityEngine here; angles in degrees, yaw 0 = +Z.
    public static class DriveMath
    {
        public static float Wrap180(float a)
        {
            if (float.IsNaN(a) || float.IsInfinity(a)) return 0f;
            a %= 360f;
            if (a > 180f) a -= 360f;
            if (a < -180f) a += 360f;
            return a;
        }

        // Turn `heading` toward `desired` by the shortest way, at most maxRate deg/s.
        public static float StepHeading(float heading, float desired, float maxRate, float dt)
        {
            if (dt <= 0f || maxRate <= 0f || float.IsNaN(desired) || float.IsNaN(heading)) return heading;
            float diff = Wrap180(desired - heading);
            float step = maxRate * dt;
            if (Math.Abs(diff) <= step) return Wrap180(desired);
            return Wrap180(heading + Math.Sign(diff) * step);
        }

        // Torso twist relative to the legs, kept inside +/- limit.
        public static float ClampTorso(float relative, float limit)
        {
            float r = Wrap180(relative);
            limit = Math.Abs(limit);
            return r > limit ? limit : (r < -limit ? -limit : r);
        }

        // Speed the legs aim for: stick amount, slowed while the legs are turned away from the heading.
        public static float TargetSpeed(float maxSpeed, float stick, float headingError)
        {
            if (float.IsNaN(stick) || stick <= 0f) return 0f;
            if (stick > 1f) stick = 1f;
            float align = (float)Math.Cos(Math.Min(Math.Abs(Wrap180(headingError)), 90f) * Math.PI / 180.0);
            if (align < 0.2f) align = 0.2f;
            return maxSpeed * stick * align;
        }

        // Move `speed` toward `target` with separate accelerate and brake rates (units/s^2).
        public static float RampSpeed(float speed, float target, float accel, float brake, float dt)
        {
            if (dt <= 0f || float.IsNaN(target) || float.IsNaN(speed)) return float.IsNaN(speed) ? 0f : speed;
            float rate = target > speed ? accel : brake;
            float step = rate * dt;
            if (Math.Abs(target - speed) <= step) return target;
            return speed + Math.Sign(target - speed) * step;
        }
    }
}
