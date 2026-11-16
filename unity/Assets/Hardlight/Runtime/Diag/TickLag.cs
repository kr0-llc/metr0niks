using Hardlight.InkKit;
using Metr0niks.Core;
using UnityEngine;

namespace Hardlight.Runtime.Diag
{
    // The Breaker's body lag fed from the sim ticks, not from render frames (Mac performance plan S3; review round 1, M1 and S1).
    // Each tick's velocity change is an acceleration held for exactly one tick of sim time. A frame shows the visual time
    // T = (ticks - 2 + alpha) * Dt (ActorViews draws Lerp(Prev, Cur, alpha)); Impulse integrates the lag targets of every tick
    // that overlaps [last frame's T, this frame's T], so a one-tick dash reaches the lag once, for one tick's worth of time, whether
    // the frame stepped 0, 1 or 2 ticks or runs at 30 or 144 fps. A frame whose T did not move (pause, Held, the raid over) gives 0,
    // so the lean settles. View-only: reads the sim's velocities, never writes a rule.
    public sealed class TickLag
    {
        public const int History = 64;                  // ticks kept: more than FrameClock steps in one frame (15)
        readonly Vector3[] accel = new Vector3[History]; // tick i's acceleration at accel[i % History]
        int ticks; Vector3 lastVel; bool started; float shownT = float.NaN;

        public int Ticks => ticks;

        /// After every sim tick: the mech's velocity (Breaker units). The first tick has no acceleration (no jump from zero at spawn).
        public void Tick(Vector3 vel)
        {
            accel[ticks % History] = started ? (vel - lastVel) / FixedClock.Dt : Vector3.zero;
            lastVel = vel; started = true; ticks++;
        }

        /// The visual time a frame shows for a given alpha.
        public float TimeAt(float alpha) => (ticks - 2 + Mathf.Clamp01(alpha)) * FixedClock.Dt;

        /// This frame's lag targets (pitch, roll) integrated over the visual time since the last call, in degree-seconds.
        /// legYaw turns the world acceleration into the Breaker's local frame.
        public Vector2 Impulse(float alpha, float legYaw)
        {
            float now = TimeAt(alpha);
            if (float.IsNaN(shownT) || now <= shownT) { shownT = now; return Vector2.zero; }
            float from = Mathf.Max(shownT, now - (History - 2) * FixedClock.Dt);
            shownT = now;
            var rot = Quaternion.Euler(0, -legYaw, 0);
            var sum = Vector2.zero;
            // tick i's change spans [(i - 1) Dt, i Dt]
            int first = Mathf.Max(0, Mathf.FloorToInt(from / FixedClock.Dt) + 1), last = Mathf.Min(ticks - 1, Mathf.CeilToInt(now / FixedClock.Dt));
            for (int i = first; i <= last; i++)
            {
                if (i < ticks - History) continue;
                float a = Mathf.Max(from, (i - 1) * FixedClock.Dt), b = Mathf.Min(now, i * FixedClock.Dt);
                if (b <= a) continue;
                sum += Breaker.LagTarget(rot * accel[i % History]) * (b - a);
            }
            return sum;
        }
    }
}
