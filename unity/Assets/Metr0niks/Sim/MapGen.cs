using System;
using System.Collections.Generic;

namespace Metr0niks.Sim
{
    // Park-Miller stream, the same generator as sim.js, so a seed means the same thing in both builds.
    public sealed class Rng
    {
        long seed;
        public Rng(int s) { seed = Math.Max(1, s % 2147483647); }
        public float Next() { seed = seed * 16807 % 2147483647; return (seed - 1) / 2147483646f; }
        public int Range(int min, int maxIncl) => min + (int)(Next() * (maxIncl - min + 1));
        public float Range(float a, float b) => a + (b - a) * Next();
        public long State => seed;
    }

    // A seeded slice of Overpass Sector 4: the Underpass plaza under an elevated deck on pillars, brick and
    // concrete blocks with lit windows, container stacks, a water tower on legs and barrier cover.
    // The layout pass is rules first (lots, streets, landmarks); the seed only varies sizes, heights and colours.
    public static class MapGen
    {
        public const int W = 64, D = 48, H = 10;
        public const int DeckY0 = 20, DeckY1 = 27, DeckZ = 5;
        public static readonly int[] PillarsX = { 4, 16, 28, 40, 52 };
        public static readonly float[][] Spawn = { new[] { 30.5f, 30.5f }, new[] { 33.5f, 30.5f } };

        static readonly uint[] Hues =
        {
            World.Rgb(150, 82, 64), World.Rgb(168, 112, 70), World.Rgb(132, 96, 80), World.Rgb(186, 150, 96),
            World.Rgb(120, 124, 130), World.Rgb(96, 108, 120), World.Rgb(158, 140, 120), World.Rgb(110, 88, 96)
        };
        static readonly uint[] ContainerHues =
        {
            World.Rgb(196, 72, 52), World.Rgb(52, 112, 168), World.Rgb(214, 160, 52), World.Rgb(64, 140, 96), World.Rgb(224, 112, 43)
        };

        public static World Build(int seed)
        {
            var rng = new Rng(seed * 7919 + 13);
            var w = new World(W, D, H);
            w.AddStructure(StructKind.Ground, 0, true);   // structure 0: nothing

            // rim: an unbreakable kerb so nothing walks off the map
            var edge = w.AddStructure(StructKind.Edge, World.Rgb(118, 116, 110), true);
            for (int x = 0; x < W; x++) { w.Set(x, 0, 0, Mat.Edge, edge); w.Set(x, D - 1, 0, Mat.Edge, edge); w.Set(x, 0, 1, Mat.Edge, edge); w.Set(x, D - 1, 1, Mat.Edge, edge); }
            for (int y = 0; y < D; y++) { w.Set(0, y, 0, Mat.Edge, edge); w.Set(W - 1, y, 0, Mat.Edge, edge); w.Set(0, y, 1, Mat.Edge, edge); w.Set(W - 1, y, 1, Mat.Edge, edge); }

            // the overpass: 2x2 pillars, then one span per pillar gap (spans never hold each other up)
            foreach (int px in PillarsX)
            {
                var p = w.AddStructure(StructKind.Pillar, World.Rgb(140, 138, 132), true);
                w.Fill(px, 23, 0, 2, 2, DeckZ, Mat.Concrete, p);
            }
            for (int k = 0; k < PillarsX.Length; k++)
            {
                int x0 = k == 0 ? 1 : PillarsX[k - 1] + 6, x1 = k == PillarsX.Length - 1 ? W - 1 : PillarsX[k] + 6;
                if (k == 0) x0 = 1;
                var span = w.AddStructure(StructKind.Span, World.Rgb(70, 72, 78), false);
                w.Fill(x0, DeckY0, DeckZ, x1 - x0, DeckY1 - DeckY0 + 1, 1, Mat.Deck, span);
                for (int x = x0; x < x1; x++) { w.Set(x, DeckY0, DeckZ + 1, Mat.Rail, span); w.Set(x, DeckY1, DeckZ + 1, Mat.Rail, span); }
            }

            // blocks: two bands of lots north and south of the overpass, with streets between them
            var keepClear = new List<int[]> { new[] { 24, 28, 16, 12 } };   // the spawn plaza, x,y,w,d
            BuildBand(w, rng, 2, 3, 17, keepClear);
            BuildBand(w, rng, 2, 31, 44, keepClear);

            // container stacks in the freight corner (each box is its own structure; upper boxes rest on lower ones)
            Stack(w, rng, 44, 29, 3); Stack(w, rng, 49, 29, 2); Stack(w, rng, 44, 34, 2); Stack(w, rng, 8, 30, 3);

            // water tower: four steel legs and a tank on top; shoot the legs out and it comes down
            WaterTower(w, 36, 9);

            // barrier cover in the plaza and under the deck
            var bar = w.AddStructure(StructKind.Barrier, World.Rgb(168, 160, 146), true);
            int[][] bars = { new[] { 26, 33, 4 }, new[] { 34, 34, 4 }, new[] { 22, 25, 3 }, new[] { 38, 25, 3 }, new[] { 10, 22, 3 }, new[] { 56, 22, 3 } };
            foreach (var b in bars) w.Fill(b[0], b[1], 0, b[2], 1, 1, Mat.Barrier, bar);

            // rubble heaps
            var rub = w.AddStructure(StructKind.Rubble, World.Rgb(104, 100, 94), true);
            for (int k = 0; k < 5; k++)
            {
                int rx = rng.Range(4, W - 6), ry = rng.Range(19, 28);
                if (rx > 22 && rx < 42) continue;
                w.Fill(rx, ry, 0, 2, 1, 1, Mat.Rubble, rub);
            }

            w.RebuildWalk();
            w.BuildChunks();
            return w;
        }

        static void BuildBand(World w, Rng rng, int x0, int y0, int y1, List<int[]> clear)
        {
            int x = x0;
            while (x < W - 4)
            {
                int lw = rng.Range(5, 9);
                if (x + lw > W - 2) lw = W - 2 - x;
                if (lw < 4) break;
                int y = y0;
                while (y < y1 - 3)
                {
                    int ld = rng.Range(5, 8);
                    if (y + ld > y1) ld = y1 - y;
                    bool blocked = false;
                    foreach (var c in clear) if (x < c[0] + c[2] && x + lw > c[0] && y < c[1] + c[3] && y + ld > c[1]) blocked = true;
                    if (!blocked && rng.Next() < .82f) Block(w, rng, x, y, lw, ld, rng.Range(3, 8));
                    y += ld + rng.Range(2, 3);
                }
                x += lw + rng.Range(2, 4);
            }
        }

        static void Block(World w, Rng rng, int x0, int y0, int bw, int bd, int h)
        {
            var hue = Hues[(int)(rng.Next() * Hues.Length) % Hues.Length];
            var s = w.AddStructure(StructKind.Building, hue, true);
            bool lit = rng.Next() < .7f;
            for (int z = 0; z < h; z++)
                for (int y = y0; y < y0 + bd; y++)
                    for (int x = x0; x < x0 + bw; x++)
                    {
                        bool facade = x == x0 || x == x0 + bw - 1 || y == y0 || y == y0 + bd - 1;
                        bool corner = (x == x0 || x == x0 + bw - 1) && (y == y0 || y == y0 + bd - 1);
                        Mat m = z == h - 1 ? Mat.Roof : Mat.Building;
                        if (facade && !corner && z > 0 && z < h - 1 && z % 2 == 1 && ((x + y) % 3 != 0))
                        {
                            // lit windows glow; dark ones are plain glass-coloured wall
                            if (lit && World.Hash(x, y, z) < .6f) m = Mat.Window;
                            else { w.Set(x, y, z, Mat.Building, s, World.Rgb(40, 58, 70)); continue; }
                        }
                        w.Set(x, y, z, m, s);
                    }
            // a lamp-lit doorway at street level on the long side
            int dx = x0 + bw / 2;
            w.Set(dx, y0, 0, Mat.Lamp, s);
        }

        static void Stack(World w, Rng rng, int x, int y, int n)
        {
            for (int k = 0; k < n; k++)
            {
                var c = ContainerHues[(int)(rng.Next() * ContainerHues.Length) % ContainerHues.Length];
                var s = w.AddStructure(StructKind.Container, c, k == 0);
                w.Fill(x, y, k, 4, 2, 1, Mat.Container, s);
            }
        }

        static void WaterTower(World w, int x, int y)
        {
            foreach (var l in new[] { new[] { x, y }, new[] { x + 5, y }, new[] { x, y + 5 }, new[] { x + 5, y + 5 } })
            {
                var leg = w.AddStructure(StructKind.Pillar, World.Rgb(214, 170, 52), true);
                w.Fill(l[0], l[1], 0, 1, 1, 4, Mat.Steel, leg);
            }
            var tank = w.AddStructure(StructKind.Tank, World.Rgb(120, 150, 160), false);
            w.Fill(x, y, 4, 6, 6, 3, Mat.Tank, tank);
        }
    }
}
