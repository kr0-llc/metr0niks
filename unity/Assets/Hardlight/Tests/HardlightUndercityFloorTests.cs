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
                    Assert.Less(dc.Pos.x, d.Level.AvA, "inside the Undercity band");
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
            int outside = 0; foreach (var dc in off) if (dc.Pos.x >= lv.AvA + 10f) outside++;   // a band-edge cell's crack may run a few metres over
            int outsideOn = 0; foreach (var dc in on) if (dc.Pos.x >= lv.AvA + 10f) outsideOn++;
            Assert.AreEqual(outside, outsideOn, "the other bands are untouched");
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
