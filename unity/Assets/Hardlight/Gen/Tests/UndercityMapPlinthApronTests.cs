using System;
using System.Collections.Generic;
using NUnit.Framework;
using Hardlight.Gen.Maps;

namespace Hardlight.Gen.Tests
{
    // Level critique fixes 2026-12-07, slice 1a (design/plans/2026-12-07-level-critique-fixes.md): four 9 x 9 x 9 blocks on the podium floor (file y 20)
    // round the hologram plinth mark (548,205), written by tools/maps/undercity_compose.py. The fight itself is at the terminal (672,262), 125 m away:
    // the blocks are the approach's cover, so the boss's 63 m clear disc is untouched (RaidGenTests.Uplink_NothingStandsInThe63mClearDisc).
    public class UndercityMapPlinthApronTests
    {
        const int PlinthX = 548, PlinthZ = 205;
        static readonly int[][] Centres = { new[] { 527, 233 }, new[] { 555, 233 }, new[] { 527, 177 }, new[] { 555, 177 } };
        RaidLevel L; MapSpec spec; List<MapPrim> blocks;

        [OneTimeSetUp]
        public void Load()
        {
            var file = AuthoredMap.FileSource("undercity");
            Assume.That(file, Is.Not.Null, "Resources/Maps/undercity.json is missing (run from unity/)");
            spec = AuthoredMap.Parse(file);
            L = AuthoredMap.Build(spec, UcKitShapes.Provider, AuthoredMap.MapSeed);
            blocks = new List<MapPrim>();
            foreach (var c in Centres)
            {
                var q = spec.Prims.Find(p => p.Y == 20 && p.W == 9 && p.H == 9 && p.D == 9 && p.X == c[0] - 4 && p.Z == c[1] - 4);
                Assert.IsNotNull(q, $"apron block at {c[0]},{c[1]}"); blocks.Add(q);
            }
        }

        [OneTimeTearDown] public void Drop() { L = null; spec = null; blocks = null; }

        static double Sq(double v) => v * v;

        [Test]
        public void FourBlocksStand29To35mFromThePlinth_TwoPodiumAndTwoStone()
        {
            int podium = 0, stone = 0;
            foreach (var q in blocks)
            {
                double d = Math.Sqrt(Sq(q.X + 4 - PlinthX) + Sq(q.Z + 4 - PlinthZ));
                Assert.That(d, Is.InRange(28.5, 35.5), $"block {q.X},{q.Z}");
                if (q.Ink == "Podium") podium++; else if (q.Ink == "Stone") stone++;
            }
            Assert.AreEqual((2, 2), (podium, stone));
        }

        [Test]
        public void TheBlocksAreSolidInTheGrid_OnThePodiumFloor_AndOffTheLinkAndTheTerminalsDisc()
        {
            var g = L.Grid; int tx = L.Extract[0], tz = L.Extract[2];
            foreach (var q in blocks)
            {
                Assert.AreNotEqual(0, g.Get(q.X + 4, 20, q.Z + 4), "podium floor under it");
                for (int y = 21; y <= 29; y++) Assert.AreNotEqual(0, g.Get(q.X + 4, y, q.Z + 4), $"block {q.X},{q.Z} solid at grid y {y}");
                Assert.AreEqual(0, g.Get(q.X + 4, 30, q.Z + 4), "nothing over it");
            }
            foreach (var q in blocks)
                if (q.Z > PlinthZ) Assert.Greater(q.Z, 215, $"block {q.X},{q.Z} on the link");
            foreach (var q in blocks)
            {
                double near = Math.Sqrt(Sq(Math.Max(q.X - tx, Math.Max(0, tx - (q.X + q.W - 1)))) + Sq(Math.Max(q.Z - tz, Math.Max(0, tz - (q.Z + q.D - 1)))));
                Assert.Greater(near, 63, $"block {q.X},{q.Z} in the terminal's clear disc");
            }
        }

        // The State figure's plane (UndercityLandmark.HoloAt 572,262, facing west, 72 m either side) stays clear to the sky: no block on x 568..576.
        [Test]
        public void NoBlockStandsInTheHologramsPlane()
        {
            foreach (var q in blocks) Assert.IsTrue(q.X + q.W <= 568 || q.X >= 577, $"block {q.X},{q.Z} on the figure's plane");
        }

        [Test]
        public void NeighbouringBlocksKeepA16mLane_AndTheRingKeepsTheLinkAndTheMouthOpen()
        {
            for (int i = 0; i < blocks.Count; i++)
                for (int j = i + 1; j < blocks.Count; j++)
                {
                    var a = blocks[i]; var b = blocks[j];
                    double gx = Math.Max(0, Math.Max(a.X - (b.X + b.W), b.X - (a.X + a.W))), gz = Math.Max(0, Math.Max(a.Z - (b.Z + b.D), b.Z - (a.Z + a.D)));
                    if (gx == 0 && gz == 0) Assert.Fail("blocks overlap");
                    Assert.GreaterOrEqual(Math.Sqrt(gx * gx + gz * gz), 16.0, $"blocks {a.X},{a.Z} and {b.X},{b.Z}");
                }
            // the link: nothing above the floor on z 195..215 across the apron's x range
            var g = L.Grid;
            for (int z = 195; z <= 215; z++) for (int x = 516; x <= 580; x++)
                if (x < 541 || x > 555) for (int y = 21; y < 30; y++) Assert.AreEqual(0, g.Get(x, y, z), $"link cell {x},{y},{z}");
        }
    }
}
