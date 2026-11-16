namespace Hardlight.Gen
{
    // SplitMix64: small, fast and identical on every platform, so a seed is a whole city.
    public struct Rng
    {
        ulong s;
        public Rng(int seed) { s = (ulong)(uint)seed * 0x9E3779B97F4A7C15UL + 0x632BE59BD9B4E019UL; }

        public ulong Next()
        {
            ulong z = s += 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        public float Float() => (Next() >> 40) / (float)(1 << 24);           // [0, 1)
        public int Range(int lo, int hiExclusive) => hiExclusive <= lo ? lo : lo + (int)(Next() % (ulong)(hiExclusive - lo));
        public float Range(float lo, float hi) => lo + (hi - lo) * Float();
        public bool Chance(float p) => Float() < p;
        public T Pick<T>(T[] a) => a[Range(0, a.Length)];
    }
}
