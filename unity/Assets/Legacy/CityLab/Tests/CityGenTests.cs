using System;
using NUnit.Framework;

namespace Metr0niks.CityLab.Tests
{
    // City Lab generator and mesher: one property per test. Names start with Metr0niks via the namespace,
    // so the verifier's --filter Metr0niks picks them up.
    public class CityGenTests
    {
        static readonly Concept[] All = (Concept[])Enum.GetValues(typeof(Concept));

        [Test]
        public void SameSeedGivesTheSameCity()
        {
            foreach (var c in All)
                Assert.AreEqual(CityGen.Generate(CitySpec.Gdd(c, 42)).Hash(), CityGen.Generate(CitySpec.Gdd(c, 42)).Hash(), c.ToString());
        }

        [Test]
        public void DifferentSeedsGiveDifferentCities()
        {
            foreach (var c in All)
                Assert.AreNotEqual(CityGen.Generate(CitySpec.Gdd(c, 1)).Hash(), CityGen.Generate(CitySpec.Gdd(c, 2)).Hash(), c.ToString());
        }

        [Test]
        public void EveryConceptBuildsAboveTheStreet()
        {
            foreach (var c in All)
            {
                var g = CityGen.Generate(CitySpec.Gdd(c, 7));
                int street = g.W * g.D;
                Assert.Greater(g.CountSolid(), street + street / 10, c + " should put real volume on the street");
            }
        }

        [Test]
        public void GddSpecMatchesTheMapSize()
        {
            var g = CityGen.Generate(CitySpec.Gdd(Concept.OverpassCanyon, 3, 2));
            Assert.AreEqual(432, g.W); Assert.AreEqual(96, g.D); Assert.AreEqual(17, g.H);   // 216 x 48 x 8 m at 2 per metre, plus the street layer
        }

        [Test]
        public void NothingIsBuiltInTheTopLayerOrTheVoidBelow()
        {
            // Buildings are clipped half a metre below the ceiling, so the top layer stays empty in every concept.
            foreach (var c in All)
            {
                var g = CityGen.Generate(CitySpec.Gdd(c, 11));
                for (int z = 0; z < g.D; z++)
                    for (int x = 0; x < g.W; x++)
                    {
                        Assert.AreEqual(0, g.Get(x, g.H - 1, z), c + " top layer");
                        Assert.AreNotEqual(0, g.Get(x, 0, z), c + " street layer");
                    }
            }
        }

        [Test]
        public void EveryConceptBuildsAtEverySizeAndResolution()
        {
            foreach (var c in All)
                foreach (float v in new[] { 1f, 4f })
                {
                    var g = CityGen.Generate(CitySpec.Sandbox(c, 3, v));
                    Assert.AreEqual((int)(128 * v), g.W); Assert.AreEqual((int)(24 * v) + 1, g.H);
                    Assert.Greater(g.CountSolid(), g.W * g.D, c + " at " + v + " vox/m");
                    Assert.Greater(CityGen.Generate(CitySpec.Gdd(c, 3, v)).CountSolid(), (int)(216 * v) * (int)(48 * v), c + " GDD at " + v);
                }
        }

        [Test]
        public void OneVoxelMakesSixQuads()
        {
            var g = new VoxelGrid(16, 4, 16, 1);
            g.Set(5, 2, 5, Palette.Brick);
            var o = new MeshBuffers();
            GreedyMesher.MeshChunk(g, 0, 0, o);
            Assert.AreEqual(6, o.Quads);
        }

        [Test]
        public void GreedyMergesAFlatSlabIntoOneQuadPerSide()
        {
            var g = new VoxelGrid(16, 2, 16, 1);
            g.FillBox(0, 0, 0, 16, 1, 16, Palette.Street);
            var o = new MeshBuffers();
            GreedyMesher.MeshChunk(g, 0, 0, o);
            Assert.AreEqual(5, o.Quads, "top plus four sides; the underside is skipped");
        }

        [Test]
        public void GreedyUsesFarFewerQuadsThanPerFace()
        {
            var g = CityGen.Generate(CitySpec.Gdd(Concept.GlassGrid, 5));
            var a = new MeshBuffers(); var b = new MeshBuffers();
            int greedy = 0, naive = 0;
            for (int cz = 0; cz < g.ChunksZ; cz++)
                for (int cx = 0; cx < g.ChunksX; cx++)
                {
                    GreedyMesher.MeshChunk(g, cx, cz, a, true); greedy += a.Quads;
                    GreedyMesher.MeshChunk(g, cx, cz, b, false); naive += b.Quads;
                }
            Assert.Less(greedy * 4, naive, $"greedy {greedy} vs per-face {naive}");
        }

        [Test]
        public void FacesBetweenChunksAreCulled()
        {
            // a bar across the chunk border at x = 16 meshes to the same visible area as the bar in one piece
            var g = new VoxelGrid(32, 3, 16, 1);
            g.FillBox(8, 1, 4, 24, 2, 5, Palette.Brick);
            var o = new MeshBuffers();
            int quads = 0;
            for (int cx = 0; cx < 2; cx++) { GreedyMesher.MeshChunk(g, cx, 0, o); quads += o.Quads; }
            Assert.AreEqual(10, quads, "each half: top, bottom, front, back, one end; no faces at the border");
        }

        [Test]
        public void TrianglesFaceTheirNormals()
        {
            var g = new VoxelGrid(16, 4, 16, 1);
            g.Set(3, 1, 3, Palette.Brick);
            var o = new MeshBuffers();
            GreedyMesher.MeshChunk(g, 0, 0, o);
            for (int t = 0; t < o.Idx.Count; t += 3)
            {
                int a = o.Idx[t] * 3, b = o.Idx[t + 1] * 3, c = o.Idx[t + 2] * 3;
                float ex = o.Pos[b] - o.Pos[a], ey = o.Pos[b + 1] - o.Pos[a + 1], ez = o.Pos[b + 2] - o.Pos[a + 2];
                float fx = o.Pos[c] - o.Pos[a], fy = o.Pos[c + 1] - o.Pos[a + 1], fz = o.Pos[c + 2] - o.Pos[a + 2];
                float cx = ey * fz - ez * fy, cy = ez * fx - ex * fz, cz = ex * fy - ey * fx;
                Assert.Greater(cx * o.Nrm[a] + cy * o.Nrm[a + 1] + cz * o.Nrm[a + 2], 0);
            }
        }

        [Test]
        public void BlastOnlyDirtiesTheChunksItTouches()
        {
            var g = CityGen.Generate(CitySpec.Gdd(Concept.OverpassCanyon, 9));
            Array.Clear(g.Dirty, 0, g.Dirty.Length);
            g.FillBox(40, 1, 40, 44, 5, 44, Palette.Brick);   // inside chunk (2, 2), away from its borders
            g.Blast(42, 3, 42, 1.5f);
            for (int i = 0; i < g.Dirty.Length; i++) Assert.AreEqual(i == g.ChunkOf(42, 42), g.Dirty[i], "chunk " + i);
        }

        [Test]
        public void BlastKeepsTheStreet()
        {
            var g = new VoxelGrid(16, 4, 16, 1);
            g.FillBox(0, 0, 0, 16, 4, 16, Palette.Brick);
            g.Blast(8, 0, 8, 3);
            for (int z = 0; z < 16; z++) for (int x = 0; x < 16; x++) Assert.AreNotEqual(0, g.Get(x, 0, z));
        }

        [Test]
        public void RaycastHitsTheFirstSolidCell()
        {
            var g = new VoxelGrid(16, 8, 16, 1);
            g.Set(10, 2, 3, Palette.Brick); g.Set(12, 2, 3, Palette.Brick);
            int x, y, z;
            Assert.IsTrue(g.Raycast(.5f, 2.5f, 3.5f, 1, 0, 0, 50, out x, out y, out z));
            Assert.AreEqual(10, x); Assert.AreEqual(2, y); Assert.AreEqual(3, z);
            Assert.IsFalse(g.Raycast(.5f, 6.5f, 3.5f, 1, 0, 0, 50, out x, out y, out z));
        }
    }
}
