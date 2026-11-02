namespace Metr0niks.Core
{
    // The fixed tick every sim steps at. Rules take Dt from here; nothing reads a wall clock.
    public static class FixedClock
    {
        public const int Hz = 60;
        public const float Dt = 1f / Hz;
    }
}
