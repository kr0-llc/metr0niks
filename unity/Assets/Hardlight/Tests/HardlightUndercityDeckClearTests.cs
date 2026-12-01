using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Gen.Maps;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // Undercity S1 (design/plans/2026-12-01-undercity-s1-deck-beams.md, kr0 2026-12-01 card): the transit deck is RaidGen.DeckY 16, so its cap
    // beams sit 13 m clear over the street (the plan's 12 m rounded down), the slab 14 m, the skybridge hump 20 m (plan 19 m) and the west ramp rises
    // 16 m in 44 m. Grid y 1 is where a mech stands, so a solid cell at grid y c over a standing column is c - 1 m clear; the plan's floors (12 m,
    // 19 m) are what the tests hold. Low props under the deck (a relay, a mast: under 7 m) are not the deck, so the scan starts at grid y 7.
    // Engine-free: the authored map that ships, one layout.
    public class HardlightUndercityDeckClearTests
    {
        static RaidLevel lv;

        [OneTimeSetUp] public void Load() { lv = AuthoredMap.Build(AuthoredMap.LoadCached("undercity"), UcKitShapes.Provider, AuthoredMap.MapSeed); }
        [OneTimeTearDown] public void Drop() { lv = null; }

        // The lowest solid cell above a standing column (street solid at y 0, air at y 1), or -1 for none below the grid top.
        static int LowestOver(int x, int z)
        {
            var g = lv.Grid;
            if (g.Get(x, 0, z) == 0 || g.Get(x, 1, z) != 0) return -2;   // not a standing column
            for (int y = 7; y < g.H; y++) if (g.Get(x, y, z) != 0) return y;
            return -1;
        }

        [Test]
        public void DeckIs16mTop_AndEverySolidOverTheLaneIs12mClearOrMore()
        {
            Assert.AreEqual(16, RaidGen.DeckY);
            int cols = 0; var bad = new List<string>();
            for (int x = lv.DeckX; x < lv.DeckX + lv.DeckW; x++)
                for (int z = 0; z < lv.Grid.D; z++)
                {
                    int c = LowestOver(x, z);
                    if (c < 0) continue;
                    cols++;
                    if (c - 1 < 12 && bad.Count < 8) bad.Add($"({x},{z}) lowest solid y {c}: {c - 1} m clear");
                }
            Assert.Greater(cols, 200, "the lane under the deck has standing columns");
            Assert.IsEmpty(bad, string.Join("; ", bad));
        }

        [Test]
        public void CapBeamRows_SitAtY13_AndTheSlabUndersideAtY14()
        {
            int z = lv.Decks[0].Pairs[0], x = lv.DeckX + 6;   // file y = grid y - 1 (RaidGen.Box)
            Assert.AreEqual(0, lv.Grid.Get(x, 13, z), "air under the beam");
            Assert.AreNotEqual(0, lv.Grid.Get(x, 14, z), "the cap beam (file y DeckY - 3 = 13)");
            Assert.AreNotEqual(0, lv.Grid.Get(x, 15, z + 8), "the slab underside (file y DeckY - 2 = 14) between beams");
            Assert.AreEqual(0, lv.Grid.Get(x, 14, z + 8), "air under the slab between beams");
        }

        [Test]
        public void SkybridgeHumpOverTheSpine_IsAtLeast19mClear()
        {
            int hc = ((lv.AvB + lv.PodX) / 2 - RaidGen.St / 2) & ~3, cols = 0, min = int.MaxValue;
            for (int x = hc; x < hc + RaidGen.St; x++)
                for (int z = lv.PlazaSt; z < lv.PlazaSt + RaidGen.St; z++)
                {
                    int c = LowestOver(x, z);
                    if (c < 0) continue;
                    cols++; min = System.Math.Min(min, c - 1);
                }
            Assert.Greater(cols, 100, "standing columns under the hump");
            Assert.GreaterOrEqual(min, 19, "the hump underside (DeckY + 6 - 2) is 19 m over the street");
        }

        [Test]
        public void EveryCapBeamRow_KeepsStreetNodesAcrossTheLane()
        {
            var nav = new Nav(lv.Grid); var bad = new List<string>();
            int rows = 0;
            bool Has(int x, int z) { if (z < 0 || z >= nav.ND * Nav.S) return false; foreach (int n in nav.Cols[(z / Nav.S) * nav.NW + x / Nav.S]) if (nav.Alive[n] && nav.NY[n] <= 2) return true; return false; }
            foreach (int pz in lv.Decks[0].Pairs)
                for (int z = pz - 1; z < pz + 3; z++)
                {   // per lane cell: a street node in the open span either side of the beam (4 m before, 6 m after) means one in the beam row
                    rows++;
                    for (int x = lv.DeckX + 8; x < lv.DeckX + lv.DeckW - 8; x += Nav.S)
                        if (Has(x, pz - 5) && Has(x, pz + 6) && !Has(x, z)) bad.Add($"no y 1 node at x {x} z {z} (beam row z {pz})");
                }
            Assert.Greater(rows, 20);
            Assert.IsEmpty(bad, string.Join("; ", bad));
        }

        [Test]
        public void WestRamp_Rises16mIn44m_AndStaysInItsRow()
        {
            var spec = AuthoredMap.LoadCached("undercity"); var r = spec.Ramps[0];
            Assert.AreEqual(44, r.L); Assert.AreEqual(16, r.Y1); Assert.AreEqual(RaidGen.DeckY, r.Y1); Assert.AreEqual(2 * RaidGen.DeckY + 12, r.L);
            Assert.AreEqual(346, r.Z); Assert.Less(r.Z + r.L, 408, "clear of the insertion street");
            Assert.AreNotEqual(0, lv.Grid.Get(r.X + 2, 16, r.Z + 44 - 4), "the ramp's flat head stands at the deck height");
        }
    }
}
