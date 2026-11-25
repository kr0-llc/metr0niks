using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // uclook fix1 (kr0 2026-11-24: "the ground texture in some places doesn't seem right"): the Undercity's ground decals are the street's own grey, the ground marks lie wholly on open
    // street, and a mark never shares a plane with a floor decal. View rules only.
    public class HardlightUndercityGroundFixTests
    {
        [SetUp] public void On() => LookProfile.SetAll(true);
        [TearDown] public void Off() => LookProfile.SetAll(true);

        [Test] public void Grime_OnTheUndercityIsTheSurfacesGreyNotNavy()
        {
            var raid = new Raid(HlTune.Seed, 1, false, HlTune.Seed);
            var decals = new List<HlDressing.Decal>(); var piles = new List<HlDressing.Pile>();
            HlDressing.PlaceGround(raid.District, HlTune.Seed, decals, piles);
            int n = 0;
            foreach (var d in decals)
            {
                if (d.Kind != HlDressing.DecalKind.Grime) continue;
                n++;
                Assert.Less(d.Colour.b - d.Colour.r, 0.1f, $"a grime blot at {d.Pos} is the surface's grey (the old navy 3d4866 was +0.16 blue over red), got {d.Colour}");
            }
            Assert.Greater(n, 100, "the Undercity still has grime blots (they are tinted, not removed)");
        }

        [Test] public void StreetCast_KeepsAColourInTheStreetsHueFamily()
        {
            var c = HlDressing.StreetCast(new Color(0.4f, 0.4f, 0.4f));
            Assert.AreEqual(0.4f, c.r, 1e-5f); Assert.Less(c.g, 0.4f); Assert.Greater(c.b, 0.4f); Assert.Less(c.b - c.g, 0.07f, "a half step of the night street tint, no more");
        }

        [Test] public void MarkFits_NeedsTheWholeMarkOnOpenStreet()
        {
            var g = new VoxelGrid(24, 8, 24, 1f);
            for (int x = 0; x < 24; x++) for (int z = 0; z < 24; z++) g.Set(x, 0, z, x < 12 ? (byte)1 : (byte)0);   // street for x < 12, nothing beyond
            for (int y = 1; y <= 4; y++) g.Set(5, y, 20, 1);                                                            // a wall column at (5, 20)
            Assert.IsTrue(UndercityPlan.MarkFits(g, new Vector3(6f, 1.03f, 6f), 4f, 3f, 0f), "inside the street");
            Assert.IsFalse(UndercityPlan.MarkFits(g, new Vector3(11f, 1.03f, 6f), 4f, 3f, 0f), "a patch whose edge hangs past the kerb");
            Assert.IsFalse(UndercityPlan.MarkFits(g, new Vector3(5f, 1.03f, 19f), 4f, 3f, 0f), "a patch whose edge middle is over a wall foot");
            Assert.IsFalse(UndercityPlan.MarkFits(g, new Vector3(10.5f, 1.03f, 6f), 3f, 3f, 45f), "a turned mark's corner is tested too");
        }

        [Test] public void GroundMarks_LieWhollyOnStreetAndAboveTheFloorDecals()
        {
            var font = UcSignFont.Parse(System.IO.File.ReadAllText("Assets/Hardlight/Runtime/Resources/Undercity/sign-words.json"));
            int marks = 0;
            for (int seed = 1; seed <= 3; seed++)
            {
                var lv = RaidGen.Generate(seed, 1); var list = new List<UcPiece>();
                UndercityPlan.PlaceInto(lv, null, seed, font, list);
                foreach (var p in list)
                {
                    if (!UndercityPlan.IsGroundMark(p)) continue;
                    var k = UndercityPlan.MarkOf(p);
                    if (k == UndercityPlan.Mark.Cones || k == UndercityPlan.Mark.Crates) continue;   // boxes, not flat marks
                    marks++;
                    Assert.IsTrue(UndercityPlan.MarkFits(lv.Grid, p.Pos, p.Size.x, p.Size.z, p.Proud), $"seed {seed}: {k} at {p.Pos} {p.Size.x}x{p.Size.z} yaw {p.Proud} hangs off open street");
                }
            }
            Assert.Greater(marks, 50, "the sweep saw ground marks");
            Assert.Greater(UndercityDressing.MarkLift, 0.012f, "a mark lies above the highest floor decal lift (UndercityFloor.LiftCoverInner 0.009)");
        }

        [Test] public void PuddleDarkening_IsSoftOnAPodiumOrARoof()
        {
            var src = System.IO.File.ReadAllText("Assets/Hardlight/Shaders/HlInkLit.shader");
            StringAssert.Contains("float puddleK = 1.0 - 0.7 * smoothstep(2.0, 6.0, ws.y);", src);
            StringAssert.Contains("c *= lerp(1.0, 0.72, puddle * _HlWet.w * puddleK);", src);
        }
    }
}
