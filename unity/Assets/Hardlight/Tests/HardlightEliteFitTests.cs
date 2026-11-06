using Hardlight.Gen;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // Nav.FitElite (TDD-D28 part 2, 2026-11-06): an Elite walker is 7 x 7 cells and 10 tall, wider than the nav's 5 x 5 nodes, so its flow field only walks
    // nodes with room for it (like the boss). Walkers, Bulwarks and drones keep the plain field. One rule per test.
    public class HardlightEliteFitTests
    {
        const int W = 90, D = 70, H = 40;

        // A floor with a wall across x 40..43; openings at the given z ranges [z0, z1). Goal side x < 40, start side x > 43.
        static VoxelGrid Wall(params int[][] openings)
        {
            var g = new VoxelGrid(W, H, D, 1f);
            g.FillBox(0, 0, 0, W, 1, D, Ink.Street);
            g.FillBox(40, 1, 0, 44, 30, D, Ink.Stone);
            foreach (var o in openings) g.FillBox(40, 1, o[0], 44, 30, o[1], 0);
            return g;
        }

        static float Path(Nav nav, int cls, int x0, int z0, int x1, int z1)
        {
            var f = new Nav.Field(); nav.Flow(f, new[] { nav.NodeAt(x1, 1, z1) }, cls);
            return nav.PathMetres(f, nav.NodeAt(x0, 1, z0));
        }

        [Test] public void AnElite_DoesNotEnterA7mGap_AWalkerDoes()
        {
            var nav = new Nav(Wall(new[] { 26, 33 }));
            Assert.AreNotEqual(float.MaxValue, Path(nav, Nav.FitNone, 60, 29, 20, 29), "a walker passes 7 m");
            Assert.AreEqual(float.MaxValue, Path(nav, Nav.FitElite, 60, 29, 20, 29), "an Elite needs more than 7 m");
        }

        [Test] public void AnElite_ReachesTheMechThroughAWideGap()
        {
            var nav = new Nav(Wall(new[] { 20, 36 }));
            Assert.AreNotEqual(float.MaxValue, Path(nav, Nav.FitElite, 60, 28, 20, 28));
        }

        [Test] public void AnElite_TakesTheWideRoute_WhereTheWalkerTakesTheNarrowOne()
        {
            var nav = new Nav(Wall(new[] { 8, 15 }, new[] { 44, 62 }));
            float walker = Path(nav, Nav.FitNone, 60, 12, 20, 12), elite = Path(nav, Nav.FitElite, 60, 12, 20, 12);
            Assert.AreNotEqual(float.MaxValue, elite, "the wide opening is a route");
            Assert.Greater(elite, walker + 30f, "the Elite detours to the wide opening");
        }

        [Test] public void TheEliteField_RoutesAroundAChangeInTheDistrict()
        {
            var g = Wall(new[] { 8, 15 }, new[] { 44, 62 });
            var nav = new Nav(g);
            Assert.AreNotEqual(float.MaxValue, Path(nav, Nav.FitElite, 60, 12, 20, 12));
            g.FillBox(40, 1, 44, 44, 30, 62, Ink.Stone);   // rubble lands in the wide opening
            nav.Rebake(30, 30, 55, 70);
            Assert.AreEqual(float.MaxValue, Path(nav, Nav.FitElite, 60, 12, 20, 12), "the Elite has no route once the wide opening is shut");
            Assert.AreNotEqual(float.MaxValue, Path(nav, Nav.FitNone, 60, 12, 20, 12), "the walker still has the narrow one");
        }

        // The Elite's 10 cells of height are already inside the nodes' 11, so only its footprint decides which nodes it may use.
        [Test] public void AnElitesHeight_FitsUnderEveryNodeTheNavBakes()
        {
            Assert.LessOrEqual(NavRules.Cells(HlTune.WalkerHeight * HlTune.EliteSize), HlTune.NavClear);
            Assert.AreEqual(4, NavRules.HalfFoot(HlTune.WalkerRadius * HlTune.EliteSize + Nav.BossMargin), "with a cell of slack each side: 9 x 9");
        }

        [Test] public void AskingForTheEliteFit_DoesNotChangeTheWalkerOrBossFits()
        {
            var nav = new Nav(Wall(new[] { 20, 36 }));
            var boss = new bool[nav.Count];
            for (int n = 0; n < nav.Count; n++) if (nav.Alive[n]) boss[n] = nav.Fits(n, Nav.FitBoss);
            for (int n = 0; n < nav.Count; n++) if (nav.Alive[n]) { nav.Fits(n, Nav.FitElite); Assert.IsTrue(nav.Fits(n, Nav.FitNone)); Assert.AreEqual(boss[n], nav.Fits(n, Nav.FitBoss), $"node {n}"); }
        }

        [Test] public void TheWalkerField_IsTheSameWithOrWithoutAnEliteField()
        {
            var a = new Nav(Wall(new[] { 8, 15 }, new[] { 44, 62 })); var b = new Nav(Wall(new[] { 8, 15 }, new[] { 44, 62 }));
            var fa = new Nav.Field(); var fb = new Nav.Field(); var fe = new Nav.Field();
            b.Flow(fe, new[] { b.NodeAt(20, 1, 12) }, Nav.FitElite);
            a.Flow(fa, new[] { a.NodeAt(20, 1, 12) }); b.Flow(fb, new[] { b.NodeAt(20, 1, 12) });
            for (int n = 0; n < a.Count; n++) Assert.AreEqual(fa.Dist[n], fb.Dist[n]);
        }

        [Test] public void AnEliteFitsMostOfADistrictsStreets_ButFewerNodesThanAWalker()
        {
            var r = new Raid(4, 1, false, 4);
            int total = 0, fit = 0;
            for (int n = 0; n < r.Nav.Count; n += 3) { if (!r.Nav.Alive[n]) continue; total++; if (r.Nav.Fits(n, Nav.FitElite)) fit++; }
            Assert.Less(fit, total); Assert.Greater(fit, total / 2, $"{fit} of {total}");
        }

        [Test] public void AnEliteDropsInOnANodeItFitsWithARoute_OnEveryBand()
        {
            for (int band = 1; band <= 5; band++)
                for (int seed = 4; seed <= 6; seed++)
                {
                    var r = new Raid(seed, 1, false, seed); r.Wave = band;
                    r.Spawn(2);
                    var e = r.Enemies[r.Enemies.Count - 1];
                    Assert.IsTrue(e.Elite);
                    var inp = new PilotInput[1]; var m = r.Mechs[0];
                    for (int t = 0; t < 60 * 6 && e.Dropping; t++) { inp[0] = PilotInput.Make(0, 0, m.X + 40, m.Y + HlTune.EyeHeight, m.Z, 0); r.Step(inp); r.Events.Clear(); }
                    Assert.IsFalse(e.Dropping, $"band {band} seed {seed} landed");
                    Assert.IsFalse(r.Blocked(e.X, e.Z, e.Y, e.R, e.H), $"band {band} seed {seed}: inside geometry");
                    int n = r.Nav.NodeAt(e.X, e.Y, e.Z);
                    Assert.IsTrue(r.Nav.Fits(n, Nav.FitElite), $"band {band} seed {seed}: the node under the Elite fits it");
                }
        }
    }
}
