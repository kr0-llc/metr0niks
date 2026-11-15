using Metr0niks.Core;

namespace Hardlight.Runtime.Diag
{
    // The solo raid's frame accumulator, out of HlRunner so it can be tested (Mac performance plan, S2 and S4). Same stepping as before:
    // a frame adds min(dt, MaxFrame) * rate to the accumulator and takes whole ticks out of it. Pure: no UnityEngine.
    public static class FrameClock
    {
        /// The longest frame the sim follows; the rest of a hitch is dropped (the views still run the whole frame).
        public const float MaxFrame = 0.25f;

        /// Adds one frame of dt (seconds, scaled by rate) to acc and returns the whole ticks it holds, taking them out of acc.
        /// lost is the part of dt the sim dropped (seconds of real frame time over MaxFrame), 0 on a normal frame.
        public static int Advance(ref float acc, float dt, float rate, out float lost)
        {
            float used = dt < MaxFrame ? dt : MaxFrame;
            lost = dt - used; if (lost < 0f) lost = 0f;
            acc += used * rate;
            int ticks = 0;
            while (acc >= FixedClock.Dt) { acc -= FixedClock.Dt; ticks++; }
            return ticks;
        }
    }
}
