using System;
using System.Collections.Generic;
using NUnit.Framework;
using Hardlight.Gen.Maps;

namespace Hardlight.Gen.Tests
{
    // Level critique fixes 2026-12-07, slice 2 (design/plans/2026-12-07-level-critique-fixes.md): the transit deck's leg (x 320..353, top file y 16)
    // holds three stalled tram cars (12 x 14 x 8, ink Tram) and one gantry, written by tools/maps/undercity_compose.py. One rule per test.
    public class UndercityDeckCoverTests
    {
        const int DeckTop = 16;
        RaidLevel L; MapSpec spec; List<MapPrim> cars;

        [OneTimeSetUp]
        public void Load()
        {
            var file = AuthoredMap.FileSource("undercity");
            Assume.That(file, Is.Not.Null, "Resources/Maps/undercity.json is missing (run from unity/)");
            spec = AuthoredMap.Parse(file);
            L = AuthoredMap.Build(spec, UcKitShapes.Provider, AuthoredMap.MapSeed);
            cars = spec.Prims.FindAll(p => p.Ink == "Tram" && p.Y == DeckTop && p.W == 12 && p.D == 14 && p.H == 8);
        }

        [OneTimeTearDown] public void Drop() { L = null; spec = null; cars = null; }

        [Test]
        public void ThreeCarsStandOnTheDeck_AlternatingSides_AndAreSolidInTheGrid()
        {
            Assert.AreEqual(3, cars.Count);
            cars.Sort((a, b) => b.Z.CompareTo(a.Z));
            var g = L.Grid; int lo = L.DeckX, hi = L.DeckX + L.DeckW;
            for (int i = 0; i < 3; i++)
            {
                var c = cars[i];
                Assert.GreaterOrEqual(c.X, lo, "on the deck"); Assert.LessOrEqual(c.X + c.W, hi, "on the deck");
                Assert.AreEqual(i % 2 == 1, c.X + c.W / 2 < (lo + hi) / 2, $"car {i} alternates sides");
                for (int y = DeckTop + 1; y <= DeckTop + 8; y++) Assert.AreNotEqual(0, g.Get(c.X + 6, y, c.Z + 7), $"car {c.X},{c.Z} solid at grid y {y}");
                Assert.AreEqual(0, g.Get(c.X + 6, DeckTop + 10, c.Z + 7), "nothing over it");
            }
        }

        [Test]
        public void EveryCarKeeps14mOfOpenDeckBesideIt_AndNoPillarMarkIsUnderOne()
        {
            int lo = L.DeckX, hi = L.DeckX + L.DeckW;
            foreach (var c in cars)
            {
                int west = c.X - lo, east = hi - (c.X + c.W);
                Assert.GreaterOrEqual(Math.Max(west, east), 14, $"car {c.X},{c.Z}: deck beside it");
                foreach (var m in L.Marks)
                    if (m.Kind == MarkKind.Pillar) Assert.IsFalse(m.X >= c.X && m.X < c.X + c.W && m.Z >= c.Z && m.Z < c.Z + c.D, $"car {c.X},{c.Z} over the pillar at {m.X},{m.Z}");
            }
            // the lane: at every z of the leg the open deck cells (no solid at y DeckTop + 1 .. + 8) form a run of at least 14 m
            var g = L.Grid;
            for (int z = 205; z <= 475; z++)
            {
                int best = 0, run = 0;
                for (int x = lo; x < hi; x++)
                {
                    bool open = true; for (int y = DeckTop + 1; y <= DeckTop + 8 && open; y++) if (g.Get(x, y, z) != 0 && g.Get(x, y, z) != Ink.Rail) open = false;
                    run = open ? run + 1 : 0; best = Math.Max(best, run);
                }
                Assert.GreaterOrEqual(best, 14, $"z {z}: open deck run");
            }
        }

        [Test]
        public void TheGantryClears14mOverTheDeck_PostsAtBothEdges_NeonOnTheBar()
        {
            var g = L.Grid; int lo = L.DeckX;
            var bar = spec.Prims.Find(p => p.Ink == "Slate" && p.W == 27 && p.H == 2 && p.D == 2);
            Assert.IsNotNull(bar, "crossbar");
            Assert.AreEqual(DeckTop + 14, bar.Y, "its underside is 14 m over the deck");
            Assert.IsNotNull(spec.Prims.Find(p => p.Ink == "NeonCyan" && p.X == bar.X && p.W == 27 && p.H == 1 && p.Y == bar.Y + 2), "the neon strip");
            for (int z = bar.Z; z < bar.Z + bar.D; z++)
            {
                for (int x = lo; x < lo + L.DeckW; x++)
                {
                    bool post = x >= 324 && x < 326 || x >= 349 && x < 351;
                    if (post) continue;
                    for (int y = DeckTop + 1; y <= DeckTop + 14; y++) Assert.IsTrue(g.Get(x, y, z) == 0 || g.Get(x, y, z) == Ink.Rail, $"gantry cell {x},{y},{z} under the bar");
                }
                Assert.AreNotEqual(0, g.Get(324, DeckTop + 7, z), "west post"); Assert.AreNotEqual(0, g.Get(350, DeckTop + 7, z), "east post");
            }
        }
    }
}
