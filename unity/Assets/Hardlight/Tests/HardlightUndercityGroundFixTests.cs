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
            StringAssert.Contains("c *= lerp(1.0, 0.84 - 0.10 * saturate(_HlWetK.w), puddle * _HlWet.w * puddleK);", src);   // the sheen strength deepens the water a little (0.74 at most); puddleK still thins it on a podium or a roof
        }

        // uclook fix2 (kr0 2026-11-25: the puddles read as leopard spots): fewer, larger, lower contrast, gathered at kerbs and wall feet.
        [Test] public void Puddles_AreFewAndGatherAtAStreetsEdge()
        {
            var g = new VoxelGrid(64, 8, 64, 1f);
            for (int x = 0; x < 64; x++) for (int z = 0; z < 64; z++) g.Set(x, 0, z, 1);
            for (int y = 1; y <= 5; y++) for (int z = 0; z < 64; z++) g.Set(0, y, z, 1);   // a wall along x = 0
            var k = Hardlight.Runtime.Feel.HlNightPools.BuildKerb(g);
            Assert.AreEqual(255, k[10 * 64 + 0], "a wall cell is all edge");
            Assert.Greater(k[10 * 64 + 1], 200, "the foot of the wall is nearly all edge");
            Assert.AreEqual(0, k[10 * 64 + 20], "twenty metres in is mid-street");
            int mid = 0, edge = 0, nm = 0, ne = 0;
            for (float x = 0.5f; x < 400f; x += 1f)
                for (float z = 0.5f; z < 400f; z += 1f)
                {
                    float f = Hardlight.Runtime.Feel.HlWeather.PuddleNoise(x, z);
                    nm++; if (f > Hardlight.Runtime.Feel.HlWeather.PuddleFrom) mid++;
                    ne++; if (f + Hardlight.Runtime.Feel.HlNightPools.KerbBias > Hardlight.Runtime.Feel.HlWeather.PuddleFrom) edge++;
                }
            Assert.Less(mid / (float)nm, 0.08f, "mid-street puddles cover under 8% (it was about a fifth)");
            Assert.Greater(edge / (float)ne, 2f * mid / nm, "a street's edge holds at least twice as much water");
        }
    }
}
