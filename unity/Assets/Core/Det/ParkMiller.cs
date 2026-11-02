using System;

namespace Metr0niks.Core
{
    // Park-Miller minimal standard generator, kept for parity with tests/reference-sim/sim.js (the voxel build's stream).
    public sealed class ParkMiller
    {
        long seed;
        public ParkMiller(int s) { seed = Math.Max(1, s % 2147483647); }
        public float Next() { seed = seed * 16807 % 2147483647; return (seed - 1) / 2147483646f; }
        public int Range(int min, int maxIncl) => min + (int)(Next() * (maxIncl - min + 1));
        public float Range(float a, float b) => a + (b - a) * Next();
        public long State => seed;
    }
}
