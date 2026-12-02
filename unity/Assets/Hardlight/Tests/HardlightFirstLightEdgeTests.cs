using Hardlight.Gen.Maps;
using Hardlight.Runtime.Dressing;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // GDD-D256 (Proposed): First Light's walled slum (firstlight.json, a crop of the Undercity) is walled on all four sides by the West side's megablock
    // wall, with a shutter alcove at every street mouth; the views read the level's own map. Pure plans on the map that ships, one rule per test.
    public class HardlightFirstLightEdgeTests
    {
        static MapSpec Fl => AuthoredMap.LoadCached("firstlight");

        [Test] public void OnlyTheCroppedMap_IsWalledOnFourSides()
        {
            Assert.IsTrue(UndercityEdge.Walled(Fl)); Assert.IsFalse(UndercityEdge.Walled(AuthoredMap.LoadCached("undercity")));
        }

        [Test] public void EveryStreetMouth_OnEverySide_IsShutByAnAlcove()
        {
            var mouths = UndercityEdge.Mouths(Fl); var plan = UndercityEdge.Plan(Fl); int west = 0, east = 0;
            for (int i = 0; i < mouths.Count; i++)
            {
                if (mouths[i].What != "street") continue;
                int bays = 0, jambs = 0; foreach (var p in plan) if (p.Mouth == i) { if (p.Kind == EdgeKind.ShutterBay) bays++; if (p.Kind == EdgeKind.ShutterJamb) jambs++; }
                Assert.AreEqual(2, jambs, "mouth " + i + " " + mouths[i].Side); Assert.GreaterOrEqual(bays, 4, "mouth " + i + " " + mouths[i].Side);
                if (mouths[i].Side == EdgeSide.West) west++; else if (mouths[i].Side == EdgeSide.East) east++;
            }
            Assert.AreEqual(3, west, "the ring road's two ends and the insertion street on the west"); Assert.AreEqual(3, east, "and the same three on the east");
        }

        [Test] public void TheWall_RunsTheWholeLengthOfEachSide_AndNothingStandsInside()
        {
            var s = Fl; var rect = new Rect(0, 0, s.L, s.D);
            foreach (var side in new[] { EdgeSide.West, EdgeSide.East, EdgeSide.South, EdgeSide.North })
            {
                bool slab = false;
                foreach (var p in UndercityEdge.Plan(s))
                    if (p.Side == side && p.Kind == EdgeKind.Wall) { var f = p.Foot; if ((side == EdgeSide.West || side == EdgeSide.East ? f.height : f.width) >= (side == EdgeSide.West || side == EdgeSide.East ? s.D : s.L)) slab = true; }
                Assert.IsTrue(slab, side + ": a slab runs the whole side");
            }
            foreach (var p in UndercityEdge.Plan(s))
            {
                var f = p.Foot;
                bool overlap = f.xMin < rect.xMax - 1e-3f && f.xMax > rect.xMin + 1e-3f && f.yMin < rect.yMax - 1e-3f && f.yMax > rect.yMin + 1e-3f;
                Assert.IsFalse(overlap, p.Kind + " " + p.Side + " " + f + " is inside the playable rect");
            }
        }

        [Test] public void NoGantryPodiumDoorOrParapet_OnTheWalledMap()
        {
            foreach (var p in UndercityEdge.Plan(Fl))
                Assert.IsTrue(p.Kind == EdgeKind.Wall || p.Kind == EdgeKind.ShutterBay || p.Kind == EdgeKind.ShutterJamb, p.Kind.ToString());
        }

        [Test] public void TheFloor_ReadsTheWalledMapsStreets()
        {
            var rects = UndercityFloor.StreetRects("firstlight");
            Assert.Greater(rects.Count, 0);
            foreach (var r in rects) Assert.IsTrue(r.X0 >= 0 && r.Z0 >= 0 && r.X1 <= Fl.L && r.Z1 <= Fl.D, $"{r.X0},{r.Z0}..{r.X1},{r.Z1} inside the map");
            Assert.AreNotEqual(UndercityFloor.StreetRects("undercity").Count, rects.Count, "not the Undercity's");
        }
    }
}
