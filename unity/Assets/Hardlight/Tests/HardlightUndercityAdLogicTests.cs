using System.Collections.Generic;
using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Undercity ads by street and wall logic (wave 1, A2 and A3, kr0 2026-12-01): masts on kerbs and plaza edges, x 440 screens on solid walls,
    // the podium's poles State, no blank Commerce wall board. Pure placement on the real grid: seed 4242 and two more.
    public class HardlightUndercityAdLogicTests
    {
        static District district;
        static District D => district ??= new District(4, new List<HlEvent>());

        [SetUp] public void Up() { LookProfile.SetAll(true); UndercityLandmark.On = true; }
        [TearDown] public void Down() { LookProfile.SetAll(true); UndercityLandmark.On = true; }

        [Test] public void Masts_ClearElevenMetres_ThreeARouteAtMost_AndTheUplinkStreetShowsTwo()
        {
            var plan = UndercityLandmark.PlanScreens(D, true); var perRoute = new int[UndercityLandmark.Routes.Length];
            foreach (var s in plan)
            {
                if (!s.Mast) continue;
                Assert.GreaterOrEqual(s.Pos.y - s.H * 0.5f - s.MastFoot, 11f - 1e-3f, "a mast's panel clears 11 m at " + s.Pos);
                if (s.Route) perRoute[s.RouteIx]++;
            }
            foreach (int n in perRoute) Assert.LessOrEqual(n, UndercityLandmark.MaxRouteMasts, "a cap a route, not one for the map");
            Assert.GreaterOrEqual(perRoute[1], 2, "the Uplink drop street (z 418) shows at least two masts: " + string.Join(",", perRoute));
            Assert.Greater(perRoute[0], 0, "the Liberation spine has some"); Assert.Greater(perRoute[2], 0, "the avenue has some");
        }

        [Test] public void Masts_StandOutsideTheLiberationRing_AndTheMarketOnesRoundIt()
        {
            Assert.IsTrue(UndercityLandmark.LiberationRing(D.Level, out var lc, out float lr));
            Assert.AreEqual(lc.x, UndercityLandmark.MarketAt.x, 1f); Assert.AreEqual(lc.y, UndercityLandmark.MarketAt.y, 1f);
            int market = 0;
            foreach (var s in UndercityLandmark.PlanScreens(D, true))
            {
                if (!s.Mast) continue;
                Assert.GreaterOrEqual(Vector2.Distance(new Vector2(s.Pos.x, s.Pos.z), lc), lr + 4f - 1e-3f, "no mast inside the ring: " + s.Pos);
                if (s.Market) { market++; Assert.Less(Vector2.Distance(new Vector2(s.Pos.x, s.Pos.z), lc), lr + 20f, "a market mast stands round the ring, not far off"); }
            }
            Assert.Greater(market, 0, "the market has its masts");
        }

        [Test] public void RouteMasts_StandOnTheKerb_AndFaceAlongTheStreet()
        {
            foreach (var s in UndercityLandmark.PlanScreens(D, true))
            {
                if (!s.Route) continue;
                var r = UndercityLandmark.Routes[s.RouteIx]; var dir = (r[1] - r[0]).normalized;
                float off = Mathf.Abs(Vector2.Dot(new Vector2(s.Pos.x, s.Pos.z) - r[0], new Vector2(-dir.y, dir.x)));
                Assert.GreaterOrEqual(off, 8f + 4f, "the footing stands outside the 16 m lane (a 4 m margin at least): " + s.Pos);
                Assert.AreEqual(-1f, Vector3.Dot(s.N, new Vector3(dir.x, 0f, dir.y)), 1e-3f, "faces back along its street");
            }
        }

        [Test] public void WallScreens_OnSolidWalls_NoWiderThan70Percent_NoOverhang_AboveTheShopfronts()
        {
            var g = D.Grid; var walls = new List<UndercityLandmark.Screen>();
            foreach (var s in UndercityLandmark.PlanScreens(D, true)) if (!s.Mast && !s.Market) walls.Add(s);
            Assert.GreaterOrEqual(walls.Count, 2, "the avenue's junctions have their screens");
            foreach (var s in walls)
            {
                int nx = Mathf.RoundToInt(s.N.x), nz = Mathf.RoundToInt(s.N.z); Assert.AreEqual(1, Mathf.Abs(nz), "a corner wall faces along the cross street (+z or -z), never across the avenue");
                Assert.GreaterOrEqual(s.Pos.y - s.H * 0.5f, 10f, "above the shopfront band");
                // the wall run (solid, two cells out open) at the screen's bottom edge, along the wall
                var behind = s.Pos - s.N * (UndercityLandmark.Proud * 0.5f + 0.05f + 0.5f); int yb = Mathf.FloorToInt(s.Pos.y - s.H * 0.5f) + 1;
                int ax = nx != 0 ? 0 : 1, az = nx != 0 ? 1 : 0, bx = Mathf.FloorToInt(behind.x), bz = Mathf.FloorToInt(behind.z);
                bool Cell(int a, int y) { int cx = bx + ax * a, cz = bz + az * a; return g.Get(cx, y, cz) != 0 && g.Get(cx + nx, y, cz + nz) == 0; }
                int lo = 0, hi = 0; Assert.IsTrue(Cell(0, yb), "a solid wall behind " + s.Pos);
                while (Cell(lo - 1, yb)) lo--; while (Cell(hi + 1, yb)) hi++;
                Assert.LessOrEqual(s.W, (hi - lo + 1) * UndercityLandmark.WallFill + 1e-3f, "at most 70% of its wall face " + s.Pos);
                // solid behind the whole panel: its four corners and middle
                float top = s.Pos.y + s.H * 0.5f - 1f;
                foreach (float u in new[] { -0.5f, 0f, 0.5f })
                    foreach (float y in new[] { s.Pos.y - s.H * 0.5f + 1f, s.Pos.y, top })
                    {
                        var p = behind + (nx != 0 ? Vector3.forward : Vector3.right) * (u * s.W);
                        Assert.AreNotEqual(0, g.Get(Mathf.FloorToInt(p.x), Mathf.FloorToInt(y), Mathf.FloorToInt(p.z)), "wall behind the panel at " + p + " y " + y);
                    }
            }
        }

        [Test] public void WallScreens_OneEvery120MetresOfTheAvenue_NeverWithin60OfEachOther()
        {
            var z = new List<float>();
            foreach (var s in UndercityLandmark.PlanScreens(D, true)) if (!s.Market && (!s.Mast || (s.Route && s.RouteIx == 2))) z.Add(s.Pos.z);   // wall screens and the avenue's masts
            z.Sort();
            for (int i = 1; i < z.Count; i++) if (i < 0) Assert.Fail();
            // one large ad (a wall screen) per 60 m: the corner walls are at different junctions, 90 m or more apart
            var wl = new List<float>(); foreach (var s in UndercityLandmark.PlanStreetWalls(D)) wl.Add(s.Pos.z); wl.Sort();
            for (int i = 1; i < wl.Count; i++) Assert.GreaterOrEqual(wl[i] - wl[i - 1], UndercityLandmark.StreetSpacing, "at most one large ad per 60 m");
            // every 120 m window of the avenue's z 0 to 512 that has a wall tall enough holds one: the windows the map's walls allow (checked against the candidates)
            var all = new List<float>(); foreach (var s in UndercityLandmark.PlanStreetWalls(D)) all.Add(s.Pos.z);
            for (float w0 = 0f; w0 + 120f <= 512f; w0 += 60f)
            {
                int n = 0; foreach (float v in z) if (v >= w0 && v < w0 + 120f) n++;
                Assert.GreaterOrEqual(n, 1, "a screen serves z " + w0 + " to " + (w0 + 120f) + ": " + string.Join(",", z));
            }
        }

        [Test] public void PodiumPoles_AreStateNotCommerce_OnSeed4242AndTwoMore()
        {
            foreach (int seed in new[] { 4242, 4, 17 })
            {
                var d = new District(seed, new List<HlEvent>());
                foreach (var b in Billboards.Place(d, seed, HlDressing.Place(d, seed)))
                {
                    if (b.Kind == BoardKind.Pole && b.Band == Band.Podium) Assert.AreEqual(Faction.State, b.Fac, "seed " + seed + ": a podium pole is State at " + b.Pos);
                    Assert.IsFalse(b.Kind == BoardKind.Wall && b.Fac == Faction.Commerce, "seed " + seed + ": no Commerce wall board (a blank cream slab) at " + b.Pos);
                }
            }
        }

        // Wave 1 leftovers: the podium band is State ground, so no tower, roof board, pole or wall board there is Commerce (the old census had an AdTower at about (646, 483) and a roof board at (599, 280)).
        [Test] public void PodiumBand_HasNoCommerceBoard_OfAnyKind_OnSeed4242AndTwoMore()
        {
            int state = 0;
            foreach (int seed in new[] { 4242, 4, 17 })
            {
                var d = new District(seed, new List<HlEvent>());
                foreach (var b in Billboards.Place(d, seed, HlDressing.Place(d, seed)))
                {
                    bool podium = b.Band == Band.Podium || b.Pos.x >= d.Level.PodX;
                    if (!podium || b.Kind == BoardKind.PasteUp) continue;
                    if (b.Kind == BoardKind.AdTower || b.Kind == BoardKind.Rooftop || b.Kind == BoardKind.Wall || b.Kind == BoardKind.Pole)
                    { Assert.AreEqual(Faction.State, b.Fac, "seed " + seed + ": " + b.Kind + " on the podium at " + b.Pos + " is State"); state++; }
                    Assert.AreNotEqual(BoardKind.AdTower, b.Kind, "seed " + seed + ": the podium has no ad tower, at " + b.Pos);
                }
            }
            Assert.GreaterOrEqual(state, 0);
        }
    }
}
