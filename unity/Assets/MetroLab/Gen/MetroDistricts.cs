using System.Collections.Generic;
using Metr0niks.CityLab;
using Metr0niks.RaidLab;

namespace Metr0niks.MetroLab
{
    public enum DistrictKind : byte { Raid, City }

    // A district site: a square of ordinary city filled with an older lab's generator, unchanged:
    // Raid Lab's ink district (RaidGen, 192 m) or a City Lab concept (CityGen, 128 m, palette mapped to Ink).
    public struct District
    {
        public DistrictKind Kind; public Concept Concept;
        public int X0, Z0, Size, SourceSeed, LotId;
        public int X1 => X0 + Size;
        public int Z1 => Z0 + Size;
    }

    public static class MetroDistricts
    {
        public const int RaidSize = RaidGen.L, CitySize = 128, Margin = 32, Apron = 16;
        // City Lab concepts were drawn for the 1.6 m prototype mech: generate them at a quarter size with 4 voxels per
        // metre, then stamp 1 voxel = 1 m, so the 128 x 128 x 48 grid is the concept at x4 (streets 12 to 16 m).
        public const float CityLength = 32, CityHeight = 12, CityVoxPerM = 4;
        static readonly Concept[] Concepts = { Concept.GlassGrid, Concept.OverpassCanyon, Concept.CanalDistricts };

        // Plan step (plan Rng, after the areas): two Raid sites and two City sites on free ground, 32 m from anything reserved.
        public static void Place(MetroPlan p, ref Rng rng)
        {
            var kinds = new[] { DistrictKind.Raid, DistrictKind.City, DistrictKind.Raid, DistrictKind.City };
            for (int k = 0; k < kinds.Length && k < p.Settings.Districts; k++)
            {
                int size = kinds[k] == DistrictKind.Raid ? RaidSize : CitySize;
                var concept = Concepts[rng.Range(0, Concepts.Length)];
                for (int t = 0; t < 40; t++)
                {
                    int x = 32 + 8 * rng.Range(0, (p.SizeX - 64 - size) / 8 + 1);
                    int z = 32 + 8 * rng.Range(0, (p.SizeZ - 64 - size) / 8 + 1);
                    if (p.Settings.Types != 0 && p.Scaled && OutsideRing(p, x, z, x + size, z + size) == false) continue;   // keep the inner-city ring for the slums
                    if (!Free(p, x - Margin, z - Margin, x + size + Margin, z + size + Margin, 0)) continue;
                    if (!Free(p, x - 64, z - 64, x + size + 64, z + size + 64, MetroPlan.RInterchange)) continue;   // the areas' 64 m gap
                    var d = new District { Kind = kinds[k], Concept = concept, X0 = x, Z0 = z, Size = size, SourceSeed = unchecked(p.Seed * 1000003 + 800000 + k) };
                    for (int cz = (z - Apron) / 8; cz < (z + size + Apron) / 8; cz++)
                        for (int cx = (x - Apron) / 8; cx < (x + size + Apron) / 8; cx++)
                        {
                            int i = cz * p.NX + cx;
                            bool inside = cx * 8 >= x && cx * 8 < x + size && cz * 8 >= z && cz * 8 < z + size;
                            if (inside) p.Reserve[i] = MetroPlan.RDistrict;
                            else { p.Reserve[i] = MetroPlan.RTail; p.Kind[i] = (byte)CellKind.Street; }   // the street apron, so the site is never sealed in
                        }
                    p.Districts.Add(d);
                    break;
                }
            }
        }

        // True when the rect lies wholly outside the 600 m slum ring around the plaza (Chebyshev).
        public static bool OutsideRing(MetroPlan p, int x0, int z0, int x1, int z1)
        {
            int cx = p.Settings.Plaza != 0 ? p.Plaza.CX : p.SizeX / 2, cz = p.Settings.Plaza != 0 ? p.Plaza.CZ : p.SizeZ / 2;
            int dx = System.Math.Max(0, System.Math.Max(x0 - cx, cx - x1)), dz = System.Math.Max(0, System.Math.Max(z0 - cz, cz - z1));
            return System.Math.Max(dx, dz) >= MetroZones.SlumNear;
        }

        // No reserved cell in the rect (only = 0), or none of that one reserve (clipped to the city).
        static bool Free(MetroPlan p, int x0, int z0, int x1, int z1, byte only)
        {
            if (only == 0 && (x0 < 0 || z0 < 0 || x1 > p.SizeX || z1 > p.SizeZ)) return false;
            x0 = System.Math.Max(0, x0); z0 = System.Math.Max(0, z0); x1 = System.Math.Min(p.SizeX, x1); z1 = System.Math.Min(p.SizeZ, z1);
            for (int cz = z0 / 8; cz < z1 / 8; cz++)
                for (int cx = x0 / 8; cx < x1 / 8; cx++)
                {
                    byte r = p.Reserve[cz * p.NX + cx];
                    if (only == 0 ? r != 0 : r == only) return false;
                }
            return true;
        }

        // ---- source grids (1 m voxels), made once per source seed and shared; a pure function of the seed ----

        static readonly Dictionary<long, VoxelGrid> cache = new Dictionary<long, VoxelGrid>();
        static readonly object gate = new object();

        public static VoxelGrid Source(District d)
        {
            long key = ((long)d.Kind << 40) ^ ((long)d.Concept << 33) ^ (uint)d.SourceSeed;
            lock (gate)
            {
                if (cache.TryGetValue(key, out var g)) return g;
                if (d.Kind == DistrictKind.Raid) g = RaidGen.Generate(d.SourceSeed, 1).Grid;
                else
                {
                    g = CityGen.Generate(new CitySpec { Concept = d.Concept, Seed = d.SourceSeed, LengthM = CityLength, WidthM = CityLength, HeightM = CityHeight, VoxPerM = CityVoxPerM });
                    var map = CityToInk();
                    for (int i = 0; i < g.Cells.Length; i++) g.Cells[i] = map[g.Cells[i]];
                    Windows(g, d.SourceSeed);
                }
                if (cache.Count > 16) cache.Clear();
                cache[key] = g;
                return g;
            }
        }

        // The city's lit-window lattice on a City site's facades (at x4 CityGen's own windows fall below a voxel):
        // a 2 m window row on each 4 m floor above the ground floor, panes on two of every three metres, lit by a hash.
        static void Windows(VoxelGrid g, int seed)
        {
            var paint = new List<int>();
            for (int y = 7; y < g.H - 1; y++)
                for (int z = 0; z < g.D; z++)
                    for (int x = 0; x < g.W; x++)
                    {
                        int i = g.Index(x, y, z); byte c = g.Cells[i];
                        int ym = y - 1;
                        if (c == 0 || Ink.Glows(c) || (ym & 3) < 2 || (x + z) % 3 == 0) continue;
                        if (g.Get(x, y + 1, z) == 0) continue;   // keep roof edges plain
                        if (g.Get(x + 1, y, z) != 0 && g.Get(x - 1, y, z) != 0 && g.Get(x, y, z + 1) != 0 && g.Get(x, y, z - 1) != 0) continue;
                        paint.Add(i);
                    }
            foreach (int i in paint)
            {
                int x = i % g.W, z = (i / g.W) % g.D, y = i / (g.W * g.D);
                uint h = unchecked((uint)(seed * 73856093) ^ (uint)((x + z) / 3 * 19349663) ^ (uint)(y / 4 * 83492791));
                h ^= h >> 13; h = unchecked(h * 0x5bd1e995); h ^= h >> 15;
                g.Cells[i] = h % 100 < 35 ? (h % 3 == 0 ? Ink.WinCyan : Ink.WinWarm) : Ink.Glass;
            }
        }

        static byte[] cityToInk;

        // Nearest Ink colour for each City Lab palette entry; glowing entries map to glowing Ink colours.
        public static byte[] CityToInk()
        {
            if (cityToInk != null) return cityToInk;
            var m = new byte[256];
            for (int c = 1; c < Palette.Rgb.Length; c++)
            {
                bool glow = Palette.Glows((byte)c);
                int best = 0; long bestD = long.MaxValue;
                for (byte i = 1; i < Ink.Rgb.Length; i++)
                {
                    if (Ink.Glows(i) != glow) continue;
                    long d = Dist(Palette.Rgb[c], Ink.Rgb[i]);
                    if (d < bestD) { bestD = d; best = i; }
                }
                m[c] = (byte)best;
            }
            return cityToInk = m;
        }

        static long Dist(uint a, uint b)
        {
            long dr = (int)((a >> 16) & 255) - (int)((b >> 16) & 255), dg = (int)((a >> 8) & 255) - (int)((b >> 8) & 255), db = (int)(a & 255) - (int)(b & 255);
            return dr * dr + dg * dg + db * db;
        }

        // Height in metres of the tallest solid over the 8 m cell at metres (x, z), for the skyline.
        public static int CellTop(District d, int x, int z)
        {
            var g = Source(d);
            int top = 0;
            for (int sz = z - d.Z0; sz < z - d.Z0 + 8; sz++)
                for (int sx = x - d.X0; sx < x - d.X0 + 8; sx++)
                    for (int v = g.H - 1; v > top; v--)
                        if (g.Get(sx, v, sz) != 0) { top = v; break; }
            return top;   // layer v covers metres [v - 1, v)
        }
    }
}
