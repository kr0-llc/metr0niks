namespace Hardlight.Gen.Maps
{
    // Stamps an authored map's kit lot (design/plans/2026-11-23-authored-maps.md): a KitShape's runs under rot r (Unity yaw 90 r about the
    // footprint centre; the same maths as UcKitShape), its rotated footprint's min corner at (x, z), standing at y. Runs y0 <= y < y1.
    // pct (100, 150, 200; MapLot.ScalePct) scales it: the footprint and the run heights round to whole metres ((n * pct + 50) / 100), and
    // each scaled column reads the source column under its centre (nearest cell), integers only, so every peer stamps the same voxels.
    public static class KitStamp
    {
        public static int Sc(int n, int pct) => pct == 100 ? n : (n * pct + 50) / 100;
        public static int W(KitShape s, int pct) => System.Math.Max(1, Sc(s.W, pct));
        public static int D(KitShape s, int pct) => System.Math.Max(1, Sc(s.D, pct));
        public static int Top(KitShape s, int pct) => Sc(s.H, pct);
        public static int WX(KitShape s, int r, int pct = 100) => (r & 1) == 0 ? W(s, pct) : D(s, pct);
        public static int WZ(KitShape s, int r, int pct = 100) => (r & 1) == 0 ? D(s, pct) : W(s, pct);

        public static int Stamp(VoxelGrid g, int v, KitShape s, int x, int y, int z, int r, int pct = 100)
        {
            if (pct <= 0) pct = 100;
            int sw = W(s, pct), sd = D(s, pct), wx = WX(s, r, pct), wz = WZ(s, r, pct), n = 0;
            for (int k = 0; k < wz; k++)
                for (int i = 0; i < wx; i++)
                {
                    UcKitShape.LocalOf(sw, sd, r, i, k, out int sx, out int sz);          // the scaled local column
                    int lx = System.Math.Min(s.W - 1, (2 * sx + 1) * s.W / (2 * sw));    // the source column under its centre
                    int lz = System.Math.Min(s.D - 1, (2 * sz + 1) * s.D / (2 * sd));
                    var run = s.Runs[lz * s.W + lx];
                    for (int j = 0; j + 2 < run.Length; j += 3)
                    {
                        int y0 = Sc(run[j], pct), y1 = Sc(run[j + 1], pct); byte ink = run[j + 2];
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
