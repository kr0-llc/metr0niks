using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // V3 floor (kr0's web playtest 20261118202128-ef6d39ef: "the floor is monotone and messy"): UndercityFloor lays the Undercity band's street
    // out (paver sidewalks and kerb stones, centre-line paint, crossings, covers, drains, squared patches) in flat value bands on the ground
    // decal mesh; `look ucfloor off` is the floor as before.
    public class HardlightUndercityFloorTests
    {
        [SetUp] public void Up() => LookProfile.SetAll(true);
        [TearDown] public void Down() => LookProfile.SetAll(true);

        static readonly Dictionary<int, District> districts = new Dictionary<int, District>();
        static District D(int seed)
        {
            if (!districts.TryGetValue(seed, out var d)) districts[seed] = d = new District(seed, new List<HlEvent>(), ProfileId.Undercity);
            return d;
        }
        static float ValueOf(Color c) { Color.RGBToHSV(c, out _, out _, out float v); return v; }
        static int Count(List<HlDressing.Decal> l, HlDressing.DecalKind k) { int n = 0; foreach (var dc in l) if (dc.Kind == k) n++; return n; }

        [Test]
        public void SidewalkWidth_TakesOnlyWhatIsBeyondTheLane()
        {
            Assert.AreEqual(0, UndercityFloor.SidewalkWidth(12));
            Assert.AreEqual(0, UndercityFloor.SidewalkWidth(16));
            Assert.AreEqual(0, UndercityFloor.SidewalkWidth(17));
            Assert.AreEqual(1, UndercityFloor.SidewalkWidth(18));
            Assert.AreEqual(2, UndercityFloor.SidewalkWidth(20));
            Assert.AreEqual(3, UndercityFloor.SidewalkWidth(22));
            Assert.AreEqual(3, UndercityFloor.SidewalkWidth(44), "at most 3 m");
        }

        [Test]
        public void TheFightLaneStaysAsphalt_NoSidewalkWithin8mOfACorridorsCentre()
        {
            foreach (var seed in new[] { 1, 2, 3, 4 })
            {
                var p = UndercityFloor.Lay(D(seed));
                int side = 0, lane = 0;
                for (int z = 0; z < p.D; z++)
                    for (int x = 0; x < p.W; x++)
                    {
                        int i = p.I(x, z);
                        if (p.Kind[i] == UndercityFloor.Cell.Lane) lane++;
                        if (p.Kind[i] != UndercityFloor.Cell.Sidewalk || p.Width[i] == 0) continue;
                        side++;
                        float lo = p.Axis[i] == 1 ? x : z, hi = lo + 1f, c = p.Centre[i];
                        float near = Mathf.Min(Mathf.Abs(lo - c), Mathf.Abs(hi - c));
                        Assert.GreaterOrEqual(near, UndercityFloor.Lane * 0.5f - 0.001f, $"seed {seed}: a sidewalk cell at {x},{z} is inside the {UndercityFloor.Lane} m lane (centre {c}, width {p.Width[i]})");
                    }
                Assert.Greater(side, 200, $"seed {seed}: sidewalks are laid"); Assert.Greater(lane, side, $"seed {seed}: more lane than sidewalk");
            }
        }

        [Test]
        public void TheLayerDrawsEveryPartInFlatAlignedBandsOnTheStreetFloor()
        {
            var street = BoardPalette.District(Ink.Street, Color.magenta, Band.Undercity); float sv = ValueOf(street);
            foreach (var seed in new[] { 1, 4 })
            {
                var d = D(seed); var g = d.Grid; var l = new List<HlDressing.Decal>();
                UndercityFloor.Place(d, seed, l);
                foreach (var k in new[] { HlDressing.DecalKind.Sidewalk, HlDressing.DecalKind.Kerb, HlDressing.DecalKind.Paint, HlDressing.DecalKind.Patch, HlDressing.DecalKind.Cover })
                    Assert.Greater(Count(l, k), 0, $"seed {seed}: {k}");
                foreach (var dc in l)
                {
                    Assert.AreEqual(0f, dc.Yaw, "squared to the grid");
                    Assert.AreEqual(Ink.Street, g.Get(Mathf.FloorToInt(dc.Pos.x), 0, Mathf.FloorToInt(dc.Pos.z)), $"on the street floor at {dc.Pos}");
                    Assert.AreEqual(0, g.Get(Mathf.FloorToInt(dc.Pos.x), 1, Mathf.FloorToInt(dc.Pos.z)), $"nothing standing on it at {dc.Pos}");
                    Assert.That(dc.Pos.y, Is.InRange(1.029f, 1.04f), "under the puddles (+0.01) and the kerb ink");
                    if (dc.Kind != HlDressing.DecalKind.Paint) Assert.LessOrEqual(Mathf.Abs(ValueOf(dc.Colour) - sv), 0.3001f, $"{dc.Kind}: a value band of the street, not a new colour");
                }
                var again = new List<HlDressing.Decal>(); UndercityFloor.Place(d, seed, again);
                Assert.AreEqual(l.Count, again.Count, "same district and seed, same floor");
            }
        }

        [Test]
        public void LookUcFloor_OnClearsTheScatteredMarksInTheBand_OffIsTheFloorAsBefore()
        {
            var d = D(4); var lv = d.Level;
            var on = new List<HlDressing.Decal>(); var off = new List<HlDressing.Decal>(); var piles = new List<HlDressing.Pile>();
            HlDressing.PlaceGround(d, 4, on, piles);
            LookProfile.Set("ucfloor", false);
            StringAssert.Contains("ucfloor off", LookProfile.Describe());
            HlDressing.PlaceGround(d, 4, off, piles);
            LookProfile.Set("ucfloor", true);
            int InBand(List<HlDressing.Decal> l, HlDressing.DecalKind k) { int n = 0; foreach (var dc in l) if (dc.Kind == k && dc.Pos.x < lv.AvA && dc.Pos.y < 1.1f) n++; return n; }
            foreach (var k in new[] { HlDressing.DecalKind.Grime, HlDressing.DecalKind.Crack, HlDressing.DecalKind.Paint })
            {
                Assert.Greater(InBand(off, k), 0, $"off: the band keeps its {k}");
                Assert.AreEqual(0, InBand(on, k), $"on: no scattered {k} on the band's ground floor");
            }
            Assert.AreEqual(InBand(off, HlDressing.DecalKind.Puddle), InBand(on, HlDressing.DecalKind.Puddle), "the wall-foot puddles stay");
            Assert.AreEqual(Count(off, HlDressing.DecalKind.Kerb), Count(on, HlDressing.DecalKind.Kerb), "the kerb ink stays");
            Assert.AreEqual(Count(off, HlDressing.DecalKind.Litter), Count(on, HlDressing.DecalKind.Litter), "litter stays");
            int East(List<HlDressing.Decal> l, HlDressing.DecalKind k) { int n = 0; foreach (var dc in l) if (dc.Kind == k && dc.Pos.x >= lv.AvA && dc.Pos.y < 1.1f) n++; return n; }
            Assert.Greater(East(off, HlDressing.DecalKind.Grime), 0, "off: the east keeps its grime");
            foreach (var k in new[] { HlDressing.DecalKind.Grime, HlDressing.DecalKind.Crack, HlDressing.DecalKind.Paint }) Assert.AreEqual(0, East(on, k), $"on: the street layer runs east, no scattered {k} there either");
        }

        // ---- R1: the street layer runs east

        [Test]
        public void TheStreetLayerRunsEastAlongEveryArterial_KerbsSidewalksAndCrossings()
        {
            var d = D(4); var lv = d.Level; var p = UndercityFloor.Lay(d);
            Assert.AreEqual(d.Grid.W, p.W, "the plan covers the whole map");
            // the x 440 street (20 m) and the east ends of the four full-length streets
            int side440 = 0, lane440 = 0, eastSide = 0, eastCross = 0;
            for (int z = 0; z < p.D; z++)
                for (int x = (int)lv.AvA; x < p.W; x++)
                {
                    var k = p.Kind[p.I(x, z)];
                    if (k == UndercityFloor.Cell.Sidewalk) { eastSide++; if (x >= 438 && x < 462) side440++; }
                    if (k == UndercityFloor.Cell.Lane && x >= 440 && x < 460) lane440++;
                }
            Assert.Greater(lane440, 100, "x 440 has lane cells"); Assert.Greater(side440, 100, "x 440 has sidewalk cells");
            Assert.Greater(eastSide, 1000, "sidewalks east of the slum");
            var mk = UndercityFloor.Mark(p, lv);
            foreach (var z in mk.Zones) if (z.x >= lv.AvA) eastCross++;
            Assert.Greater(eastCross, 4, "crossings east of the slum");
            var l = new List<HlDressing.Decal>(); UndercityFloor.Place(d, 4, l);
            int kerbEast = 0; foreach (var dc in l) if (dc.Kind == HlDressing.DecalKind.Kerb && dc.Pos.x >= lv.AvA) kerbEast++;
            Assert.Greater(kerbEast, 100, "kerb stones east of the slum");
        }

        // ---- R2: one marking set, by rule

        static bool Overlap(Rect a, float x, float z, float w, float dd, float pad = 0f)
            => a.xMin - pad < x + w * 0.5f && a.xMax + pad > x - w * 0.5f && a.yMin - pad < z + dd * 0.5f && a.yMax + pad > z - dd * 0.5f;

        [Test]
        public void NoCentreLineOrArrowSitsInACrossing_EverySeed()
        {
            foreach (var seed in new[] { 4242, 1, 7 })
            {
                var d = D(seed); var mk = UndercityFloor.Mark(UndercityFloor.Lay(d), d.Level);
                Assert.Greater(mk.Zones.Count, 10, $"seed {seed}: crossings");
                foreach (var r in mk.Items)
                {
                    if (r.Kind == UndercityFloor.PaintKind.Stripe) continue;
                    foreach (var z in mk.Zones)
                        Assert.IsFalse(Overlap(z, r.X, r.Z, r.W, r.D), $"seed {seed}: {r.Kind} at ({r.X},{r.Z}) is inside the crossing {z}");
                }
            }
        }

        [Test]
        public void EveryCrossingHasAStopLineBeforeIt_OnTheApproachHalf()
        {
            foreach (var seed in new[] { 4242, 1 })
            {
                var d = D(seed); var mk = UndercityFloor.Mark(UndercityFloor.Lay(d), d.Level);
                foreach (var z in mk.Zones)
                {
                    int hits = 0;
                    foreach (var s in mk.Stops)
                    {
                        bool near = z.width <= 3.01f
                            ? (s.yMax > z.yMin + 0.5f && s.yMin < z.yMax - 0.5f && Mathf.Abs(s.center.x - z.center.x) <= 2.6f && s.width <= 0.51f)   // street along x: stop line is a thin bar across z
                            : (s.xMax > z.xMin + 0.5f && s.xMin < z.xMax - 0.5f && Mathf.Abs(s.center.y - z.center.y) <= 2.6f && s.height <= 0.51f);
                        if (near) hits++;
                    }
                    Assert.GreaterOrEqual(hits, 1, $"seed {seed}: crossing {z} has no stop line");
                    Assert.LessOrEqual(hits, 2, $"seed {seed}: crossing {z} stop lines");
                }
                Assert.AreEqual(mk.Zones.Count, mk.Stops.Count, $"seed {seed}: one stop line a crossing");
            }
        }

        [Test]
        public void TheSpineAndTheInsertionStreetGetADoubleCentreLine_OthersADashedOne()
        {
            var d = D(4242); var lv = d.Level; var mk = UndercityFloor.Mark(UndercityFloor.Lay(d), lv);
            float spine = lv.PlazaSt + 10f, ins = lv.InsertSt + 10f;
            int dblSpine = 0, dblIns = 0, dblOther = 0, dashOnSpine = 0, dashes = 0;
            foreach (var r in mk.Items)
            {
                bool onSpine = r.Kind != UndercityFloor.PaintKind.Stripe && Mathf.Abs(r.Z - spine) < 1f, onIns = Mathf.Abs(r.Z - ins) < 1f;
                if (r.Kind == UndercityFloor.PaintKind.Double) { if (onSpine) dblSpine++; else if (onIns) dblIns++; else dblOther++; }
                if (r.Kind == UndercityFloor.PaintKind.Dash) { dashes++; if (Mathf.Abs(r.Z - spine) < 1f || Mathf.Abs(r.Z - ins) < 1f) dashOnSpine++; }
            }
            Assert.GreaterOrEqual(dblSpine, 4, "a continuous double line on the spine"); Assert.GreaterOrEqual(dblIns, 4, "and on the insertion street");
            Assert.AreEqual(0, dblOther, "no double line anywhere else"); Assert.AreEqual(0, dashOnSpine, "no dash on the two arterials");
            Assert.Greater(dashes, 50, "the other streets keep the dashed line");
            // the two lines of a pair lie 0.6 m apart, an even pair on every run
            Assert.AreEqual(0, (dblSpine + dblIns) % 2);
        }

        [Test]
        public void DashesKeepOneRhythmAlongAStreet_WholeDashesOnly()
        {
            var d = D(4242); var mk = UndercityFloor.Mark(UndercityFloor.Lay(d), d.Level);
            foreach (var r in mk.Items)
            {
                if (r.Kind != UndercityFloor.PaintKind.Dash) continue;
                float len = Mathf.Max(r.W, r.D);
                Assert.AreEqual((float)UndercityFloor.DashOn, len, 0.001f, "every dash is a whole 4 m dash");
            }
        }

        [Test]
        public void ArrowsOnlyOnArterialApproachLanes_AlignedToTheStreet()
        {
            var d = D(4242); var mk = UndercityFloor.Mark(UndercityFloor.Lay(d), d.Level);
            Assert.Greater(mk.Count(UndercityFloor.PaintKind.ArrowShaft), 4, "arterials get lane arrows");
            Assert.AreEqual(mk.Count(UndercityFloor.PaintKind.ArrowShaft) * 3, mk.Count(UndercityFloor.PaintKind.ArrowHead), "a head of three steps on every shaft");
            Assert.LessOrEqual(mk.Count(UndercityFloor.PaintKind.ArrowShaft), mk.Count(UndercityFloor.PaintKind.Stop), "no arrow without a stop line behind it");
        }

        [Test]
        public void TheBuiltFloorAddsNoDecalMesh()
        {
            var d = D(4);
            int Meshes(bool floor, out int decals)
            {
                LookProfile.Set("ucfloor", floor);
                var go = new GameObject("dressing");
                try { var dr = go.AddComponent<HlDressing>(); dr.Build(d, 4); decals = Count(dr.Decals, HlDressing.DecalKind.Sidewalk); return dr.DecalMeshCount; }
                finally { Object.DestroyImmediate(go); }
            }
            int a = Meshes(true, out int sideOn), b = Meshes(false, out int sideOff);
            Assert.Greater(sideOn, 0); Assert.AreEqual(0, sideOff);
            Assert.AreEqual(b, a, "the floor merges into the ground decal meshes (+0 draws)");
        }
    }
}
