namespace Metr0niks.Core
{
    // SplitMix64: a raid's one random stream. Identical on every platform; its state goes into the state hash.
    public struct SplitMix
    {
        public ulong S;
        public SplitMix(int seed) { S = (ulong)(uint)seed * 0x9E3779B97F4A7C15UL + 0x632BE59BD9B4E019UL; }

        public ulong Next()
        {
            ulong z = S += 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        public float Float() => (Next() >> 40) / (float)(1 << 24);            // [0, 1)
        public int Range(int lo, int hiExclusive) => hiExclusive <= lo ? lo : lo + (int)(Next() % (ulong)(hiExclusive - lo));
        public float Range(float lo, float hi) => lo + (hi - lo) * Float();
    }
}
