using System;

namespace Hardlight.Sim
{
    public enum Power : byte { None, Blackout, StructuralMark }   // the sim's names; the screen says "Brownout" (NC-1)

    // One per-raid Netsight meter, 0 to 100, shared by every mech: fills on credited kills, Perfects and chunk breaks,
    // and any mech can spend it on a power (M3 plan). Hashed by the raid.
    public sealed class Bandwidth
    {
        public float Value;
        public float Add(float n) { float got = Math.Min(HlTune.BandwidthMax - Value, Math.Max(0, n)); Value += got; return got; }
        public bool Spend(float cost) { if (Value + 1e-4f < cost) return false; Value -= cost; return true; }
        public static float Cost(Power p) => p == Power.Blackout ? HlTune.BlackoutCost : p == Power.StructuralMark ? HlTune.MarkCost : 0f;
    }

    // A Brownout circle: enemies inside see only BlackoutSight for BlackoutTime.
    public struct Blackout { public float X, Z, T; }
}
