namespace Hardlight.Gen.Maps
{
    // Stamps an authored map's kit lot (design/plans/2026-11-23-authored-maps.md): a KitShape's runs under rot r (Unity yaw 90 r about the
    // footprint centre; the same maths as UcKitShape), its rotated footprint's min corner at (x, z), standing at y. Runs y0 <= y < y1.
    public static class KitStamp
    {
        public static int WX(KitShape s, int r) => (r & 1) == 0 ? s.W : s.D;
        public static int WZ(KitShape s, int r) => (r & 1) == 0 ? s.D : s.W;

        public static int Stamp(VoxelGrid g, int v, KitShape s, int x, int y, int z, int r)
        {
            int wx = WX(s, r), wz = WZ(s, r), n = 0;
            for (int k = 0; k < wz; k++)
                for (int i = 0; i < wx; i++)
                {
                    UcKitShape.LocalOf(s.W, s.D, r, i, k, out int lx, out int lz);
                    var run = s.Runs[lz * s.W + lx];
                    for (int j = 0; j + 2 < run.Length; j += 3)
                    {
                        int y0 = run[j], y1 = run[j + 1]; byte ink = run[j + 2];
                        if (y1 <= y0 || ink == 0) continue;
                        g.FillBox((x + i) * v, 1 + (y + y0) * v, (z + k) * v, (x + i + 1) * v, 1 + (y + y1) * v, (z + k + 1) * v, ink);
                        n += y1 - y0;
                    }
                }
            return n;
        }

        /// <summary>FNV-1a 64 of the runs as the bake writes them (per column: count, then the triples).</summary>
        public static ulong Hash(KitShape s)
        {
            ulong h = 14695981039346656037UL;
            foreach (var run in s.Runs)
            {
                h ^= (byte)(run.Length / 3); h *= 1099511628211UL;
                foreach (var b in run) { h ^= b; h *= 1099511628211UL; }
            }
            return h;
        }
    }
}
