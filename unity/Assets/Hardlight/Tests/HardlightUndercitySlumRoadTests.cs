using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // R4 slum (kr0 report 38faf25a: "the slums needs more debris and trash placed in logical places ... curbs and roads, or at least sidewalks").
    // The street layer now paves the alleys, the plazas off the streets and the 5 m kerb strips; UndercityDebris places street debris by street logic.
    public class HardlightUndercitySlumRoadTests
    {
        [SetUp] public void Up() => LookProfile.SetAll(true);
        [TearDown] public void Down() => LookProfile.SetAll(true);

        static readonly Dictionary<int, District> districts = new Dictionary<int, District>();
        static District D(int seed)
        {
            if (!districts.TryGetValue(seed, out var d)) districts[seed] = d = new District(seed, new List<HlEvent>(), ProfileId.Undercity);
            return d;
        }
        static List<DebrisPiece> Debris(int seed)
        {
            var d = D(seed);
            var uc = UndercityPlan.Place(d, seed);
            var props = StreetProps.Place(d, seed, new List<HlDressing.Item>());
            return UndercityDebris.Plan(d, seed, uc, props, new List<HlDressing.Item>());
        }

        [Test]
        public void EverySlumStreetRectHasKerbsAndEveryPavedRectIsPaved()
        {
            foreach (var seed in new[] { 4, 4242 })
            {
                var d = D(seed); var p = UndercityFloor.Lay(d); var decals = new List<HlDressing.Decal>();
                UndercityFloor.Place(d, seed, p, decals);
                var kerbs = new List<Vector2>(); foreach (var dc in decals) if (dc.Kind == HlDressing.DecalKind.Kerb) kerbs.Add(new Vector2(dc.Pos.x, dc.Pos.z));
                int slum = 0;
                foreach (var r in UndercityFloor.StreetRects("undercity"))
                {
                    if (r.X0 >= 306) continue; slum++;
                    int side = 0; for (int z = r.Z0; z < r.Z1; z++) for (int x = r.X0; x < r.X1; x++) if (p.Kind[p.I(x, z)] == UndercityFloor.Cell.Sidewalk) side++;
                    Assert.Greater(side, 20, $"seed {seed}: street rect {r.X0},{r.Z0} {r.X1 - r.X0}x{r.Z1 - r.Z0} has a footway");
                    int k = 0; foreach (var q in kerbs) if (q.x >= r.X0 - 1 && q.x <= r.X1 + 1 && q.y >= r.Z0 - 1 && q.y <= r.Z1 + 1) k++;
                    Assert.Greater(k, 20, $"seed {seed}: street rect {r.X0},{r.Z0} has kerb stones");
                }
                Assert.Greater(slum, 8, "the slum streets were read");
                foreach (var r in UndercityFloor.PavedRects("undercity"))
                {
                    if (r.X0 >= 306) continue;
                    int side = 0, open = 0;
                    for (int z = r.Z0; z < r.Z1; z++) for (int x = r.X0; x < r.X1; x++) { var kd = p.Kind[p.I(x, z)]; if (kd == UndercityFloor.Cell.Sidewalk) side++; if (kd != UndercityFloor.Cell.Building && kd != UndercityFloor.Cell.None) open++; }
                    if (open > 0) Assert.Greater(side, 0, $"seed {seed}: paved rect axis {r.Axis} at {r.X0},{r.Z0} is paved");
                }
            }
        }

        [Test]
        public void AlleyBandsAreOnlyPavedBesideAWall()
        {
            // critic F3: an alley band is paved only beside a wall, so alleys through open lots keep some band cells as plain asphalt
            var p = UndercityFloor.Lay(D(4)); int band = 0, paved = 0;
            foreach (var r in UndercityFloor.PavedRects("undercity"))
            {
                if (r.Axis < 0 || r.Axis > 1) continue;
                for (int z = r.Z0; z < r.Z1; z++) for (int x = r.X0; x < r.X1; x++)
                {
                    int across = r.Axis == 1 ? x : z, lo = r.Axis == 1 ? r.X0 : r.Z0, hi = r.Axis == 1 ? r.X1 : r.Z1;
                    if (Mathf.Min(across - lo, hi - 1 - across) >= UndercityFloor.AlleyBand) continue;
                    var k = p.Kind[p.I(x, z)]; if (k == UndercityFloor.Cell.Building || k == UndercityFloor.Cell.None) continue;
                    band++; if (k == UndercityFloor.Cell.Sidewalk) paved++;
                }
            }
            Assert.Greater(band, 0); Assert.Less(paved, band, "some alley band cells stay asphalt (no wall beside them)");
        }

        [Test]
        public void PavedRectsLeaveTheFightLaneAlone()
        {
            var p = UndercityFloor.Lay(D(4));
            var whole = new List<UndercityFloor.StreetRect>(); foreach (var w in UndercityFloor.PavedRects("undercity")) if (w.Axis < 0 || w.Axis == 2) whole.Add(w);
            bool InWhole(int x, int z) { foreach (var w in whole) if (x >= w.X0 && x < w.X1 && z >= w.Z0 && z < w.Z1) return true; return false; }
            foreach (var r in UndercityFloor.PavedRects("undercity"))
                if (r.Axis >= 0 && r.Axis < 2)   // an alley keeps its middle as it was: only the 2 m bands at its edges turn to paver
                    for (int z = r.Z0; z < r.Z1; z++) for (int x = r.X0; x < r.X1; x++)
                    {
                        int across = r.Axis == 1 ? x : z, lo = r.Axis == 1 ? r.X0 : r.Z0, hi = r.Axis == 1 ? r.X1 : r.Z1;
                        if (across - lo < UndercityFloor.AlleyBand || hi - 1 - across < UndercityFloor.AlleyBand || InWhole(x, z)) continue;   // a kerb strip or a plaza paved across it is its own rect
                        if (p.Width[p.I(x, z)] == 0 && p.Kind[p.I(x, z)] == UndercityFloor.Cell.Sidewalk) Assert.Fail($"an alley's middle cell {x},{z} was paved");
                    }
        }

        [Test]
        public void DebrisIsPlacedByStreetLogic_NotInTheLane_NotFloating_CappedAndSpaced()
        {
            foreach (var seed in new[] { 4, 4242, 7 })
            {
                var d = D(seed); var g = d.Grid; var pl = UndercityFloor.Lay(d);
                var list = Debris(seed);
                Assert.Greater(list.Count, 40, $"seed {seed}: debris is placed");
                var caps = new Dictionary<long, int>(); int slum = 0;
                foreach (var p in list)
                {
                    if (p.Pos.x < 306f) slum++;
                    var n = new Vector3(p.Dir < 2 ? (p.Dir == 0 ? 1 : -1) : 0, 0, p.Dir >= 2 ? (p.Dir == 2 ? 1 : -1) : 0);
                    if (p.Kind != DebrisKind.Litter)
                    {
                        // the wall behind it, and the 7 m band down the middle of the street clear
                        var wall = p.Pos - n * (p.Size.z * 0.5f + UndercityDebris.WallGap + 0.4f);
                        int wx = Mathf.FloorToInt(wall.x), wz = Mathf.FloorToInt(wall.z);
                        Assert.AreEqual(UndercityFloor.Cell.Building, pl.Kind[pl.I(wx, wz)], $"seed {seed}: {p.Kind} at {p.Pos} has a wall behind it");
                        int free = HlDressing.FreeRun(g, wx, 1, wz, p.Dir, 64);
                        Assert.GreaterOrEqual(free, 12, $"seed {seed}: {p.Kind} at {p.Pos} stands in a street of {free} m");
                        float reach = p.Size.z + UndercityDebris.WallGap;
                        Assert.LessOrEqual(reach, free * 0.5f - 3.4f, $"seed {seed}: {p.Kind} at {p.Pos} keeps the 6 m lane clear");
                        caps.TryGetValue(UndercityDebris.CapKey(p), out int c); caps[UndercityDebris.CapKey(p)] = c + 1;
                    }
                    // standing: ground under every corner, nothing solid over it (no float, no sunk piece)
                    var t = Billboards.Tangent(p.Dir);
                    foreach (var sx in new[] { -0.5f, 0.5f }) foreach (var sz in new[] { -0.5f, 0.5f })
                    {
                        var q = p.Pos + t * (sx * p.Size.x) + n * (sz * p.Size.z);
                        int qx = Mathf.FloorToInt(q.x), qz = Mathf.FloorToInt(q.z);
                        Assert.AreNotEqual(0, g.Get(qx, 0, qz), $"seed {seed}: {p.Kind} at {p.Pos} has ground under it");
                        Assert.AreEqual(0, g.Get(qx, 1, qz), $"seed {seed}: {p.Kind} at {p.Pos} is not in a wall");
                    }
                    Assert.AreEqual(1f, p.Pos.y, 0.001f, "on the floor");
                }
                foreach (var kv in caps) Assert.LessOrEqual(kv.Value, UndercityDebris.CapSlum, $"seed {seed}: at most {UndercityDebris.CapSlum} a side per 100 m");
                for (int i = 0; i < list.Count; i++)
                    for (int j = i + 1; j < list.Count; j++)
                    {
                        if (list[i].Kind == DebrisKind.Litter || list[j].Kind == DebrisKind.Litter) continue;
                        var a = list[i].Pos - list[j].Pos; a.y = 0;
                        Assert.GreaterOrEqual(a.magnitude, UndercityDebris.Gap - 0.01f, $"seed {seed}: heaps keep {UndercityDebris.Gap} m apart");
                    }
                Assert.Greater(slum, 30, $"seed {seed}: the slum west of x 306 has its share");
            }
        }

        [Test]
        public void DebrisIsHeavyInTheSlumAndTidyElsewhere()
        {
            foreach (var seed in new[] { 4, 4242 })
            {
                var d = D(seed); var fp = UndercityFloor.Lay(d);
                var uc = UndercityPlan.Place(d, seed); var list = Debris(seed);
                // street length proxy: lane cells on each side of x 306 (the lane is a fixed width, so cells track metres of street)
                int laneS = 0, laneO = 0;
                for (int z = 0; z < fp.D; z++) for (int x = 0; x < fp.W; x++) if (fp.Kind[z * fp.W + x] == UndercityFloor.Cell.Lane) { if (UndercityDebris.InSlum(x + 0.5f)) laneS++; else laneO++; }
                int heapS = 0, heapO = 0, litS = 0, litO = 0;
                var doors = new List<UcPiece>(); foreach (var u in uc) if (u.Band == UcBand.Mouth && u.Shape == UcShape.MouthGlow) doors.Add(u);
                foreach (var p in list)
                {
                    bool slum = UndercityDebris.InSlum(p.Pos.x);
                    if (p.Kind == DebrisKind.Litter) { if (slum) litS++; else litO++; } else { if (slum) heapS++; else heapO++; }
                    if (slum) continue;
                    Assert.That(p.Kind == DebrisKind.Bin || p.Kind == DebrisKind.Litter, $"seed {seed}: {p.Kind} at {p.Pos} outside the slum");
                    if (p.Kind != DebrisKind.Bin) continue;
                    bool nearDoor = false;
                    float best = 999f; foreach (var m in doors) { float dd = new Vector2(m.Pos.x - p.Pos.x, m.Pos.z - p.Pos.z).magnitude - m.Size.x * 0.5f; best = Mathf.Min(best, dd); if (dd <= 2.5f) nearDoor = true; }
                    Assert.IsTrue(nearDoor, $"seed {seed}: bin at {p.Pos} is by a door, 2 m along and the wall depth (edge distance {best:F2})");
                }
                float dS = (heapS + litS) * 100f / Mathf.Max(1, laneS), dO = (heapO + litO) * 100f / Mathf.Max(1, laneO);
                TestContext.WriteLine($"seed {seed}: slum {heapS} heaps {litS} litter / {laneS} lane cells ({dS:F2}); elsewhere {heapO} heaps {litO} litter / {laneO} ({dO:F2})");
                Assert.Greater(dS, dO * 2f, $"seed {seed}: the slum is more than twice as dense as the rest");
            }
        }

        [Test]
        public void DebrisIsDeterministicAndNotForTheFoundry()
        {
            var a = Debris(4); var b = Debris(4);
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++) { Assert.AreEqual(a[i].Pos, b[i].Pos); Assert.AreEqual(a[i].Kind, b[i].Kind); }
            var f = new District(4, new List<HlEvent>(), ProfileId.FoundryBelt);
            Assert.AreEqual(0, UndercityDebris.Plan(f, 4, new List<UcPiece>(), new List<StreetProp>(), new List<HlDressing.Item>()).Count, "the Foundry gets no street debris");
        }

        [Test]
        public void DebrisHasTheStreetsKinds()
        {
            var kinds = new HashSet<DebrisKind>(); foreach (var seed in new[] { 4, 4242 }) foreach (var p in Debris(seed)) kinds.Add(p.Kind);
            foreach (var k in new[] { DebrisKind.Bin, DebrisKind.Bags, DebrisKind.Crates, DebrisKind.Cardboard, DebrisKind.Litter })
                Assert.IsTrue(kinds.Contains(k), "kind " + k);
        }
    }
}
