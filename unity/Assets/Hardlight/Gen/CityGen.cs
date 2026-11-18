using System;

namespace Hardlight.Gen
{
    // The five concepts from art/city-concepts/ (research/2026-10-31-procedural-voxel-cityscapes.md).
    public enum Concept { OverpassCanyon, HillsideTerraces, GlassGrid, RingRuins, CanalDistricts }

    public struct CitySpec
    {
        public Concept Concept;
        public int Seed;
        public float LengthM, WidthM, HeightM;   // x, z, y in metres; the GDD map is 216 x 48 x 8
        public float VoxPerM;                    // 1, 2 or 4

        public static CitySpec Gdd(Concept c, int seed, float voxPerM = 2) =>
            new CitySpec { Concept = c, Seed = seed, LengthM = 216, WidthM = 48, HeightM = 8, VoxPerM = voxPerM };
        public static CitySpec Sandbox(Concept c, int seed, float voxPerM = 2) =>
            new CitySpec { Concept = c, Seed = seed, LengthM = 128, WidthM = 128, HeightM = 24, VoxPerM = voxPerM };
    }

    // Layout first, noise only for detail: each concept places lots, streets and a landmark as boxes in metres,
    // then the boxes are rasterised into the grid. The bottom voxel layer is the street; heights count from its top.
    public static class CityGen
    {
        public static VoxelGrid Generate(CitySpec s)
        {
            if (s.VoxPerM <= 0) throw new ArgumentException("VoxPerM must be positive");
            var b = new Builder(s);
            switch (s.Concept)
            {
                case Concept.OverpassCanyon: OverpassCanyon(b); break;
                case Concept.HillsideTerraces: HillsideTerraces(b); break;
                case Concept.GlassGrid: GlassGrid(b); break;
                case Concept.RingRuins: RingRuins(b); break;
                case Concept.CanalDistricts: CanalDistricts(b); break;
            }
            b.G.MarkAllDirty();
            return b.G;
        }

        sealed class Builder
        {
            public readonly VoxelGrid G;
            public readonly float L, Wd, Hm, V;
            public Rng R;
            public readonly int Seed;

            public Builder(CitySpec s)
            {
                L = s.LengthM; Wd = s.WidthM; Hm = s.HeightM; V = s.VoxPerM; Seed = s.Seed;
                R = new Rng(s.Seed * 31 + (int)s.Concept);
                G = new VoxelGrid(Vox(L), Vox(Hm) + 1, Vox(Wd), V);
                G.FillBox(0, 0, 0, G.W, 1, G.D, Palette.Street);
            }

            public int Vox(float m) => Math.Max(1, Rd(m * V));
            // half up, the same everywhere (Math.Round goes to even at .5, which made 0.5 m details flicker at 1 vox/m)
            public static int Rd(float v) => (int)Math.Floor(v + .5f);

            // A box in metres: x along, y up from the street, z across. Always at least one voxel thick.
            public void Box(float x, float y, float z, float w, float h, float d, byte c)
            {
                int x0 = Rd(x * V), z0 = Rd(z * V), y0 = 1 + Rd(y * V);
                int x1 = Math.Max(x0 + 1, Rd((x + w) * V));
                int y1 = Math.Max(y0 + 1, 1 + Rd((y + h) * V));
                int z1 = Math.Max(z0 + 1, Rd((z + d) * V));
                G.FillBox(x0, y0, z0, x1, y1, z1, c);
            }

            // Paints the street layer itself (lane lines, rings, water).
            public void Paint(float x, float z, float w, float d, byte c)
            {
                int x0 = Rd(x * V), z0 = Rd(z * V);
                G.FillBox(x0, 0, z0, Math.Max(x0 + 1, Rd((x + w) * V)), 1, Math.Max(z0 + 1, Rd((z + d) * V)), c);
            }

            // A building: a solid body, a roof cap, and rows of lit windows on its two long faces.
            public void Building(float x, float z, float w, float d, float h, byte body, byte roof, byte window, float litChance)
            {
                h = Math.Min(h, Hm - .5f);
                x = Rd(x * V) / V; z = Rd(z * V) / V;   // snap, so windows land on the wall and not in front of it
                Box(x, 0, z, w, h, d, body);
                Box(x, h, z, w, .5f, d, roof);
                if (window == 0) return;
                for (float y = 1; y < h - .6f; y += 2)
                    for (float u = x + 1; u < x + w - 1; u += 2)
                    {
                        if (R.Chance(litChance)) Box(u, y, z, .5f, .5f, .02f, window);                  // front face
                        if (R.Chance(litChance)) Box(u, y, z + d - .5f, .5f, .5f, .5f, window);        // back face
                    }
            }
        }

        static readonly byte[] ShackColours = { Palette.Brick, Palette.Ochre, Palette.Slate, Palette.Rust };

        // A. Shanty blocks on 3 m alleys either side of a road deck 5 m up on paired pillars every 12 m (GDD map).
        static void OverpassCanyon(Builder b)
        {
            float deckW = Math.Min(8, b.Wd * .2f), deckZ = (b.Wd - deckW) / 2, deckY = Math.Min(5, b.Hm - 1.5f);
            b.Paint(0, deckZ + deckW / 2 - .25f, b.L, .5f, Palette.LaneYellow);
            FillLots(b, 1, 1, b.L - 1, deckZ - 1, plazaAt: b.L * .15f);
            FillLots(b, 1, deckZ + deckW + 1, b.L - 1, b.Wd - 1, plazaAt: -1);
            // deck and pillars (the support rule: pillars every 12 m hold the span above)
            b.Box(0, deckY, deckZ, b.L * .78f, .5f, deckW, Palette.Asphalt);
            b.Box(0, deckY + .5f, deckZ, b.L * .78f, .5f, .5f, Palette.Concrete);
            b.Box(0, deckY + .5f, deckZ + deckW - .5f, b.L * .78f, .5f, .5f, Palette.Concrete);
            for (float x = 5; x < b.L * .78f - 2; x += 12)
            {
                b.Box(x, 0, deckZ + 1, 2, deckY, 2, Palette.Pillar);
                b.Box(x, 0, deckZ + deckW - 3, 2, deckY, 2, Palette.Pillar);
            }
            // water tower over the plaza
            float tx = b.L * .15f, tz = deckZ * .3f, ty = Math.Min(4, b.Hm - 3.5f);
            for (int leg = 0; leg < 4; leg++) b.Box(tx + (leg % 2) * 6, 0, tz + (leg / 2) * 6, 1, ty, 1, Palette.Steel);
            b.Box(tx - .5f, ty, tz - .5f, 8, Math.Min(3, b.Hm - ty - .5f), 8, Palette.TankBlue);
        }

        // Rows of shacks along x with 3 m alleys, two rows deep, with awnings and a kept-clear plaza.
        static void FillLots(Builder b, float x0, float z0, float x1, float z1, float plazaAt)
        {
            float rowD = Math.Min(6, (z1 - z0 - 3) / 2);
            if (rowD < 2) return;
            for (int row = 0; row < 2; row++)
            {
                float z = row == 0 ? z0 : z1 - rowD;
                for (float x = x0; x < x1 - 3;)
                {
                    float w = b.R.Range(3f, 7f);
                    if (plazaAt >= 0 && x + w > plazaAt - 3 && x < plazaAt + 11) { x += w + 3; continue; }
                    if (b.R.Chance(.88f))
                    {
                        float h = b.R.Range(2f, 5.5f);
                        b.Building(x, z, Math.Min(w, x1 - x), rowD, h, b.R.Pick(ShackColours), Palette.RoofTeal, Palette.WindowCyan, .25f);
                        if (b.R.Chance(.4f)) b.Box(x + w, 2, z + .5f, 3, .25f, rowD - 1, Palette.Awning);
                    }
                    else b.Box(x + 1, 0, z + 1, 2, 1, 2, Palette.Concrete);   // a barrier or stall
                    x += w + 3;
                }
            }
        }

        // B. A value-noise heightfield cut into 1 m terraces, with houses on the flat steps.
        static void HillsideTerraces(Builder b)
        {
            float maxH = b.Hm - 3;
            for (float x = 0; x < b.L; x += 1)
                for (float z = 0; z < b.Wd; z += 1)
                {
                    float n = Noise(b.Seed, x / 22f, z / 22f) * .7f + Noise(b.Seed + 9, x / 7f, z / 7f) * .3f;
                    float slope = z / b.Wd * .35f;
                    float h = (float)Math.Floor((n * .75f + slope) * maxH);
                    if (h < 1) { b.Paint(x, z, 1, 1, Palette.Sand); continue; }
                    b.Box(x, 0, z, 1, h, 1, h > maxH * .55f ? Palette.Moss : Palette.Earth);
                }
            var colours = new[] { Palette.Terracotta, Palette.Ochre, Palette.Plaster, Palette.NeonPink };
            for (int i = 0; i < (int)(b.L * b.Wd / 40); i++)
            {
                float x = b.R.Range(0, b.L - 3), z = b.R.Range(0, b.Wd - 3);
                int top = TopAt(b, x + 1, z + 1);
                if (top <= 1 || top != TopAt(b, x + 2, z + 2)) continue;   // only on a flat step
                float y = (top - 1) / b.V, h = b.R.Range(1.5f, 3f);
                if (y + h > b.Hm - .5f) continue;
                b.Box(x, y, z, 2.5f, h, 2.5f, b.R.Pick(colours));
                if (b.R.Chance(.5f)) b.Box(x + .5f, y + 1, z - .01f, .5f, .5f, .02f, Palette.WindowWarm);
            }
        }

        static int TopAt(Builder b, float xm, float zm)
        {
            int x = (int)(xm * b.V), z = (int)(zm * b.V);
            for (int y = b.G.H - 1; y >= 0; y--) if (b.G.Get(x, y, z) != 0) return y + 1;
            return 0;
        }

        // C. Glass towers on a street grid; height falls off from the centre, crowned with neon. A billboard on legs.
        static void GlassGrid(Builder b)
        {
            const float street = 4, block = 12;
            var glass = new[] { Palette.GlassDeep, Palette.GlassMid, Palette.GlassPale, Palette.Steel };
            float cx = b.L / 2, cz = b.Wd / 2, maxR = (float)Math.Sqrt(cx * cx + cz * cz);
            for (float bx = street; bx + 6 < b.L; bx += block + street)
                for (float bz = street; bz + 6 < b.Wd; bz += block + street)
                {
                    float bw = Math.Min(block, b.L - street - bx), bd = Math.Min(block, b.Wd - street - bz);
                    b.Paint(bx - street / 2 - .25f, bz, .5f, bd, Palette.LaneYellow);
                    bool plaza = Math.Abs(bx + bw / 2 - cx) < block && Math.Abs(bz + bd / 2 - cz) < block * .75f;
                    if (plaza) { Billboard(b, bx + 1, bz + bd / 2); continue; }
                    // split the block into one, two or four towers
                    int split = b.R.Pick(new[] { 1, 2, 2, 4 });
                    for (int i = 0; i < split; i++)
                    {
                        float tw = split == 1 ? bw : bw / 2 - .5f, td = split == 4 ? bd / 2 - .5f : bd;
                        float tx = bx + (split == 1 ? 0 : (i % 2) * (bw / 2 + .5f)), tz = bz + (split == 4 ? (i / 2) * (bd / 2 + .5f) : 0);
                        float r = (float)Math.Sqrt((tx - cx) * (tx - cx) + (tz - cz) * (tz - cz)) / maxR;
                        float h = Math.Max(3, (1 - r * .8f) * b.Hm * b.R.Range(.6f, 1.05f));
                        byte g = b.R.Pick(glass);
                        b.Building(tx, tz, tw, td, h, g, Palette.Steel, b.R.Chance(.5f) ? Palette.NeonPink : Palette.WindowCyan, .3f);
                        float top = Math.Min(h, b.Hm - .5f);
                        b.Box(tx, top - .25f, tz, tw, .25f, .25f, b.R.Chance(.4f) ? Palette.NeonPink : Palette.NeonCyan);
                    }
                }
        }

        static void Billboard(Builder b, float x, float z)
        {
            float legH = Math.Min(5, b.Hm - 3);
            b.Box(x, 0, z, .5f, legH, .5f, Palette.Steel);
            b.Box(x + 9, 0, z, .5f, legH, .5f, Palette.Steel);
            b.Box(x - .5f, legH, z, 10.5f, Math.Min(3, b.Hm - legH - .5f), .5f, Palette.NeonPink);
        }

        // D. A cleared arena in the middle with a painted ring, a rubble belt, mid-rise around it and towers at the rim.
        static void RingRuins(Builder b)
        {
            float cx = b.L / 2, cz = b.Wd / 2, ry = Math.Min(cx, cz), rx = Math.Min(cx, ry * 2.2f);
            var mid = new[] { Palette.Slate, Palette.Brick, Palette.Rubble };
            var rim = new[] { Palette.Slate, Palette.Rust, Palette.Steel };
            for (float x = 0; x < b.L; x += 2)
                for (float z = 0; z < b.Wd; z += 2)
                {
                    float d = (float)Math.Sqrt(((x + 1 - cx) / rx) * ((x + 1 - cx) / rx) + ((z + 1 - cz) / ry) * ((z + 1 - cz) / ry));
                    if (d < .45f) continue;                                      // the clear floor
                    if (d < .5f) { b.Paint(x, z, 2, 2, Palette.RingPaint); continue; }
                    float h; byte c;
                    if (d < .62f) { h = b.R.Pick(new[] { 0f, 0, .5f, 1, 1.5f }); c = Palette.Rubble; }
                    else if (d < .8f) { h = b.R.Range(1, b.Hm * .45f); c = b.R.Pick(mid); }
                    else { h = b.R.Range(b.Hm * .4f, b.Hm - .5f); c = b.R.Pick(rim); }
                    if (h <= 0) continue;
                    b.Box(x, 0, z, 2, h, 2, c);
                    if (h > 2 && b.R.Chance(.15f)) b.Box(x + .5f, h - 1.5f, z - .01f, .5f, .5f, .02f, Palette.WindowWarm);
                }
            for (int i = 0; i < 4; i++)   // pylons on the ring, at 45, 135, 225 and 315 degrees
            {
                // cos and sin of 45 + 90 i degrees as float literals (TDD-D36: no System.Math trig in Gen); the same
                // bits the old (float)Math.Cos/Sin gave, so the city does not move.
                float ca = i == 0 || i == 3 ? 0.70710677f : -0.70710677f, sa = i < 2 ? 0.70710677f : -0.70710677f;
                b.Box(cx + ca * rx * .47f - .75f, 0, cz + sa * ry * .47f - .75f, 1.5f, Math.Min(6, b.Hm - .5f), 1.5f, Palette.Ochre);
            }
        }

        // E. Islands of mid-rise blocks on a canal grid, with bridges across the canals.
        static void CanalDistricts(Builder b)
        {
            b.Paint(0, 0, b.L, b.Wd, Palette.Water);
            const float canal = 4;
            var body = new[] { Palette.Terracotta, Palette.Ochre, Palette.Slate, Palette.Brick };
            float islandW = 14, islandD = Math.Min(12, (b.Wd - canal) / 2 - canal);
            if (islandD < 6) islandD = b.Wd - 2 * canal;
            for (float ix = canal / 2; ix + 6 < b.L; ix += islandW + canal)
                for (float iz = canal; iz + 4 < b.Wd; iz += islandD + canal)
                {
                    float w = Math.Min(islandW, b.L - ix - canal / 2), d = Math.Min(islandD, b.Wd - iz - canal);
                    if (w < 4 || d < 4) continue;
                    b.Box(ix, 0, iz, w, .5f, d, Palette.Quay);
                    int n = b.R.Range(2, 5);
                    for (int i = 0; i < n; i++)
                    {
                        float bw = b.R.Range(3, 6), bd = b.R.Range(3, 6);
                        float bx = ix + b.R.Range(.5f, Math.Max(.6f, w - bw - .5f)), bz = iz + b.R.Range(.5f, Math.Max(.6f, d - bd - .5f));
                        b.Building(bx, bz, Math.Min(bw, ix + w - bx), Math.Min(bd, iz + d - bz), b.R.Range(2, b.Hm * .8f), b.R.Pick(body), Palette.Slate, Palette.WindowWarm, .3f);
                    }
                    // a bridge east across the canal and one south
                    b.Box(ix + w, .5f, iz + d / 2 - 1, canal, .5f, 2, Palette.Bridge);
                    b.Box(ix + w / 2 - 1, .5f, iz + d, 2, .5f, canal, Palette.Bridge);
                }
        }

        // Smooth value noise in [0, 1] on an integer lattice, hashed from the seed.
        static float Noise(int seed, float x, float z)
        {
            int xi = (int)Math.Floor(x), zi = (int)Math.Floor(z);
            float fx = x - xi, fz = z - zi;
            fx = fx * fx * (3 - 2 * fx); fz = fz * fz * (3 - 2 * fz);
            float a = Lattice(seed, xi, zi), c = Lattice(seed, xi + 1, zi), e = Lattice(seed, xi, zi + 1), g = Lattice(seed, xi + 1, zi + 1);
            return (a + (c - a) * fx) + ((e + (g - e) * fx) - (a + (c - a) * fx)) * fz;
        }

        static float Lattice(int seed, int x, int z)
        {
            uint h = (uint)(x * 374761393 + z * 668265263 + seed * 1442695041);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xffffff) / (float)0x1000000;
        }
    }
}
