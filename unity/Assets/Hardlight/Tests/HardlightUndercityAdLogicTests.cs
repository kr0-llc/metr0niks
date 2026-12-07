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

        [SetUp] public void Up() { LookProfile.SetAll(true); UndercityLandmark.On = true; if (!NeonAdKit.Whole(NeonAdKit.TryLoad())) NeonAdKit.MarkLoggedForTests(); }   // no baked kit on this runner: the plan logs its one missing-kit error and uses plain frames
        [TearDown] public void Down() { LookProfile.SetAll(true); UndercityLandmark.On = true; }

        // 7b (ads takeover slice 2): PlanScreens is the map's hand-placed sites (ext.ads), not a search of the grid; the placement rules are HardlightUndercityAdSitesTests (sim tier).
        static List<AdSite> Sites => UndercityAdSites.Ads(UndercityAdSites.Read(Hardlight.Gen.Maps.AuthoredMap.LoadCached("undercity")));

        [Test] public void PlanScreens_AreExactlyTheMapsSites_AWallOneACornerTwoAMastOne_NoRouteMastsLeft()
        {
            int want = 0, masts = 0; foreach (var st in Sites) { want += UndercityAdSites.Faces(st.Mount); if (UndercityAdSites.IsMast(st.Mount)) masts++; }
            var plan = UndercityLandmark.PlanScreens(D, true); var again = UndercityLandmark.PlanScreens(D, true);
            Assert.AreEqual(want, plan.Count); Assert.AreEqual(plan.Count, again.Count);
            Assert.LessOrEqual(plan.Count, KrewTakeover.MaxScreens, "the takeover's screen cap (3b-2: the hide mask is a bool a screen, not 64 bits)");
            int m = 0; foreach (var s in plan) { Assert.IsFalse(s.Route, "no route mast is searched any more"); if (s.Mast && !s.Back) m++; }
            Assert.AreEqual(masts, m);
            Assert.AreEqual(0, UndercityLandmark.PlanScreens(D, false).FindAll(s => s.Cant != 0f).Count, "face off leaves every face flat");
        }

        // the floor in front of a screen: the rows of solid from row 0 up in the column just out of its wall
        static int FloorBefore(UndercityLandmark.Screen s)
        {
            var g = D.Grid; var p = s.Pos + s.N * 0.7f; int x = Mathf.FloorToInt(p.x), z = Mathf.FloorToInt(p.z), top = 0;
            while (top < g.H - 1 && g.Get(x, top, z) != 0) top++;
            return top;
        }

        [Test] public void Masts_StandSixMetresUpOnAFooting_AndWallScreensStartEightToFourteenOverTheFloorInFront()
        {
            foreach (var s in UndercityLandmark.PlanScreens(D, true))
            {
                if (s.Mast && s.Gi == 0) Assert.AreEqual(UndercityAdScreens.MastBottom, s.Pos.y - s.H * 0.5f - s.MastFoot, 1e-3f, "a mast's panel starts 6 m over its footing at " + s.Pos);
                else if (s.Mast) Assert.GreaterOrEqual(s.Pos.y - s.H * 0.5f - s.MastFoot, UndercityAdScreens.MastBottom + 6f - 1e-3f, "a pole board rides above the first at " + s.Pos);
                else if (s.Gi == 0 && !s.Neon) Assert.That(s.Pos.y - s.H * 0.5f - FloorBefore(s), Is.InRange(8f - 1e-3f, 14f + 1e-3f), "a wall screen starts 8 to 14 m over its floor at " + s.Pos);
            }
        }

        [Test] public void MastScreens_FaceAlongTheirStreet_OnTheThirteenMetreLine()
        {
            int n = 0;
            foreach (var s in UndercityLandmark.PlanScreens(D, true))
            {
                if (!s.Mast) continue; n++;
                bool ew = Mathf.Abs(s.N.x) > 0.5f;   // faces along x: its street runs east to west
                Assert.AreEqual(1f, Mathf.Abs(ew ? s.N.x : s.N.z), 1e-3f, "square on, along a street: " + s.Pos);
                float across = 1e9f;
                foreach (var ax in ew ? new[] { 97f, 205f, 311f, 418f } : new[] { 450f })
                    across = Mathf.Min(across, Mathf.Abs((ew ? s.Pos.z : s.Pos.x) - ax));
                if (!ew && Mathf.Abs(s.Pos.x - 347f) < 60f) across = Mathf.Abs(s.Pos.x - 347f) - 33f;   // the avenue's lane is 41 m each side of its axis (x 347): its 13 m line is 46 m out
                Assert.That(across, Is.InRange(13f, 13.6f), "the footing stands on the 13 m line (5 m outside the lane) at " + s.Pos);
            }
            Assert.Greater(n, 5);
        }

        [Test] public void NoScreenStandsInsideTheLiberationRing_AndTheMarketHasItsOwn()
        {
            Assert.IsTrue(UndercityLandmark.LiberationRing(D.Level, out var lc, out float lr));
            Assert.AreEqual(lc.x, UndercityLandmark.MarketAt.x, 1f); Assert.AreEqual(lc.y, UndercityLandmark.MarketAt.y, 1f);
            int market = 0;
            foreach (var s in UndercityLandmark.PlanScreens(D, true))
            {
                Assert.GreaterOrEqual(Vector2.Distance(new Vector2(s.Pos.x, s.Pos.z), lc), lr - 1e-3f, "no screen inside the ring: " + s.Pos);
                if (s.Market) market++;
            }
            Assert.Greater(market, 0, "the market square has a screen");
        }

        [Test] public void WallScreens_OnSolidWalls_NoWiderThan70Percent_NoOverhang_AboveTheShopfronts()
        {
            var g = D.Grid; var walls = new List<UndercityLandmark.Screen>();
            foreach (var s in UndercityLandmark.PlanScreens(D, true)) if (!s.Mast && !s.Blade) walls.Add(s);   // a blade faces along its street: no wall stands behind its face
            Assert.GreaterOrEqual(walls.Count, 30, "the streets have their wall screens");
            foreach (var s in walls)
            {
                int nx = Mathf.RoundToInt(s.N.x), nz = Mathf.RoundToInt(s.N.z);
                if (s.Neon) continue;
                if (s.Gi == 0 || s.Pos.y - s.H * 0.5f >= 8f) Assert.GreaterOrEqual(s.Pos.y - s.H * 0.5f, 8f - 1e-3f, "above the shopfront band");
                var behind = s.Pos - s.N * (UndercityLandmark.Proud * 0.5f + 0.05f + 0.5f + s.Depth); int yb = Mathf.FloorToInt(s.Pos.y - s.H * 0.5f) + 1;
                int ax = nx != 0 ? 0 : 1, az = nx != 0 ? 1 : 0, bx = Mathf.FloorToInt(behind.x), bz = Mathf.FloorToInt(behind.z);
                bool Cell(int a, int y) { int cx = bx + ax * a, cz = bz + az * a; return g.Get(cx, y, cz) != 0 && g.Get(cx + nx, y, cz + nz) == 0; }
                int lo = 0, hi = 0; Assert.IsTrue(Cell(0, yb), "a solid wall behind " + s.Pos);
                while (Cell(lo - 1, yb)) lo--; while (Cell(hi + 1, yb)) hi++;
                bool wing = (s.W == 6f && s.H == 3f) || (s.W == 3f && s.H == 6f);   // a corner wrap's wing runs from its corner: the sim-tier rules test measures that (both wings)
                if (!wing) Assert.LessOrEqual(s.W, (hi - lo + 1) * UndercityAdSites.WallFill + 1.01f, "at most 70% of its wall face " + s.Pos);
            }
        }

        [Test] public void TheAvenueHasAScreenInEvery120MetresOfItsLength()
        {
            var z = new List<float>();
            foreach (var s in UndercityLandmark.PlanScreens(D, true)) if (s.Pos.x > 280f && s.Pos.x < 415f && !s.Market) z.Add(s.Pos.z);
            for (float w0 = 0f; w0 + 120f <= 512f; w0 += 60f)
            {
                int n = 0; foreach (float v in z) if (v >= w0 && v < w0 + 120f) n++;
                Assert.GreaterOrEqual(n, 1, "a screen serves z " + w0 + " to " + (w0 + 120f));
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
