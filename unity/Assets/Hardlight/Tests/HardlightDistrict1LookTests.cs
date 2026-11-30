using System.Collections.Generic;
using System.IO;
using Hardlight.Gen;
using Hardlight.Runtime.Dressing;
using Hardlight.Runtime.Feel;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // District 1 Undercity look pass (tech-artist build 2026-11-30, feedback/synthetic/tech-artist/2026-11-30-undercity-look.md): the six look
    // switches and the pure rules behind them. View only: nothing here reads or writes the sim.
    public class HardlightDistrict1LookTests
    {
        static readonly string[] Switches = { "uclanewires", "crewpool", "ucpodium", "ucsafered", "covertone", "ucwindim" };

        [TearDown] public void Reset() => LookProfile.SetAll(true);

        [Test]
        public void Switches_DefaultOnExceptWindowDim_AndLookOldNewFlipThem()
        {
            LookProfile.SetAll(true);
            Assert.That(LookProfile.UcLaneWires && LookProfile.CrewPool && LookProfile.UcPodium && LookProfile.UcSafeRed && LookProfile.CoverTone, Is.True, "look new: the five on");
            Assert.That(LookProfile.UcWinDim, Is.False, "item 3 waits for kr0: off by default");
            LookProfile.SetAll(false);
            foreach (var n in Switches) Assert.That(LookProfile.Get(n), Is.False, "look old: " + n + " off");
            foreach (var n in Switches) { LookProfile.Set(n, true); Assert.That(LookProfile.Get(n), Is.True, n + " by name"); }
            Assert.That(LookProfile.Describe(), Does.Contain("ucwindim on").And.Contain("covertone on"));
            CollectionAssert.IsNotSubsetOf(Switches, LookProfile.Names, "not in the pinned switch list");
        }

        [Test]
        public void BuildStamp_ChangesWithEachBuildSwitch()
        {
            LookProfile.SetAll(true); int all = LookProfile.UcBuildStamp;
            LookProfile.Set("uclanewires", false); Assert.That(LookProfile.UcBuildStamp, Is.Not.EqualTo(all));
            LookProfile.SetAll(true); LookProfile.Set("ucsafered", false); Assert.That(LookProfile.UcBuildStamp, Is.Not.EqualTo(all));
            LookProfile.SetAll(true); LookProfile.Set("covertone", false); Assert.That(LookProfile.UcBuildStamp, Is.Not.EqualTo(all));
        }

        // item 5
        [Test]
        public void SafeRed_RedGroundLightInTheSlumGoesSodiumAtTheSameValue()
        {
            var red = new Color(0.9f, 0.12f, 0.1f, 0.4f); var slum = new Vector3(14f, 1f, 418f); var plaza = new Vector3(600f, 21f, 150f);
            var g = UcSafeStreet.Ground(red, slum, true);
            Color.RGBToHSV(g, out float h, out float s, out float v); Color.RGBToHSV(red, out _, out _, out float v0);
            Assert.That(h * 360f, Is.EqualTo(UcSafeStreet.SodiumHue).Within(1f), "sodium hue");
            Assert.That(v, Is.EqualTo(v0).Within(1e-3f), "same value");
            Assert.That(g.a, Is.EqualTo(red.a), "alpha is data: kept");
            Assert.That(UcSafeStreet.Ground(red, plaza, true), Is.EqualTo(red), "the State's own ground keeps its red");
            Assert.That(UcSafeStreet.Ground(red, slum, false), Is.EqualTo(red), "switch off: as before");
            var magenta = new Color(0.9f, 0.1f, 0.6f); var sodium = HlNightPools.Sodium; var white = HlNightPools.WarmWhite; var pale = new Color(0.8f, 0.6f, 0.6f);
            Assert.That(UcSafeStreet.Ground(magenta, slum, true), Is.EqualTo(magenta), "pink is the crew's, not red");
            Assert.That(UcSafeStreet.Ground(sodium, slum, true), Is.EqualTo(sodium));
            Assert.That(UcSafeStreet.Ground(white, slum, true), Is.EqualTo(white));
            Assert.That(UcSafeStreet.Ground(pale, slum, true), Is.EqualTo(pale), "a washed-out pink-grey is not State red");
            Assert.That(UcSafeStreet.IsRed(HlPalette.Hex("c23a2c")), Is.True, "the State red hex");
        }

        // item 6
        [Test]
        public void CoverTone_SolidLiftsOnlyItsTop_ClutterStepsBack()
        {
            var c = new Color(0.4f, 0.42f, 0.5f, 0.3f); Color.RGBToHSV(c, out float h0, out float s0, out float v0);
            var top = CoverTone.Of(true, c, Vector3.up); Color.RGBToHSV(top, out float h1, out float s1, out float v1);
            Assert.That(v1 - v0, Is.EqualTo(CoverTone.Lift).Within(1e-3f)); Assert.That(h1, Is.EqualTo(h0).Within(1e-3f)); Assert.That(s1, Is.EqualTo(s0).Within(1e-3f));
            Assert.That(CoverTone.Of(true, c, Vector3.forward), Is.EqualTo(c), "a solid prop's sides keep their value");
            Color.RGBToHSV(CoverTone.Of(false, c, Vector3.forward), out _, out _, out float v2);
            Assert.That(v2 - v0, Is.EqualTo(CoverTone.Drop).Within(1e-3f), "clutter steps toward the asphalt on every face");
            Assert.That(top.a, Is.EqualTo(c.a), "alpha is data");
            Color.RGBToHSV(CoverTone.Of(true, Color.white, Vector3.up), out _, out _, out float v3); Assert.That(v3, Is.LessThanOrEqualTo(1f), "clamped");
            Color.RGBToHSV(CoverTone.Of(false, Color.black, Vector3.up), out _, out _, out float v4); Assert.That(v4, Is.GreaterThanOrEqualTo(0f), "clamped");
        }

        [Test]
        public void CoverTone_BlocksReadsTheGridOverTheFloor()
        {
            var g = new VoxelGrid(16, 8, 16, 1f);
            for (int x = 0; x < 16; x++) for (int z = 0; z < 16; z++) g.Set(x, 0, z, 1);   // the street
            var at = new Vector3(8.5f, 1f, 8.5f); var half = new Vector2(0.4f, 0.4f);
            Assert.That(CoverTone.Blocks(g, at, half, 0f, 0), Is.False, "open street: clutter");
            g.Set(8, 2, 8, 1);
            Assert.That(CoverTone.Blocks(g, at, half, 0f, 0), Is.True, "a solid voxel at the hip: cover");
            g.Set(8, 2, 8, 0); g.Set(8, 5, 8, 1);
            Assert.That(CoverTone.Blocks(g, at, half, 0f, 0), Is.False, "overhead, not cover");
            Assert.That(CoverTone.Blocks(null, at, half, 0f, 0), Is.False);
        }

        // item 4
        [Test]
        public void PodiumPaint_KeepsMoreValueAtNight_WhiteOverRed_DayUnchanged()
        {
            Assert.That(UndercityGroundView.NightPaint(0f, true, true), Is.EqualTo(1f)); Assert.That(UndercityGroundView.NightPaint(0f, true, false), Is.EqualTo(1f));
            Assert.That(UndercityGroundView.NightPaint(1f, false, true), Is.EqualTo(0.5f), "off: the old 0.5 for all paint");
            Assert.That(UndercityGroundView.NightPaint(1f, false, false), Is.EqualTo(0.5f));
            Assert.That(UndercityGroundView.NightPaint(1f, true, false), Is.EqualTo(UndercityGroundView.PodiumNight));
            Assert.That(UndercityGroundView.NightPaint(1f, true, true), Is.EqualTo(UndercityGroundView.WhiteNight));
            Assert.That(UndercityGroundView.WhiteNight * UndercityGround.Hex(UndercityGround.PaintWhite).linear.maxColorComponent, Is.LessThan(1f), "white paint stays under the bloom threshold");
            Assert.That(UndercityGroundView.IsWhitePaint(UndercityGround.Hex(UndercityGround.PaintWhite).linear), Is.True);
            Assert.That(UndercityGroundView.IsWhitePaint(UndercityGround.Hex(UndercityGround.StateRed).linear), Is.False);
            Assert.That(UndercityGroundView.IsWhitePaint(UndercityGround.Hex(UndercityGround.Joint).linear), Is.False);
        }

        // item 2
        [Test]
        public void CrewPool_FadesWithJumpHeight_AndIsNeverACrewColour()
        {
            Assert.That(HlCrewPool.HeightFade(0f), Is.EqualTo(1f)); Assert.That(HlCrewPool.HeightFade(-1f), Is.EqualTo(1f));
            Assert.That(HlCrewPool.HeightFade(HlCrewPool.FadeHeight), Is.EqualTo(0f)); Assert.That(HlCrewPool.HeightFade(6f), Is.EqualTo(0.5f).Within(1e-4f));
            Color.RGBToHSV(HlCrewPool.Cold, out float h, out float s, out _);
            Assert.That(s, Is.LessThan(0.25f), "cold white, not pink or cyan (no selection ring)");
            Assert.That(HlCrewPool.Gain, Is.LessThan(0.3f), "soft");
        }

        // item 1
        [Test]
        public void LaneWires_FewerOverTheFightLanes_MarketUnchanged()
        {
            var font = UcSignFont.Parse(File.ReadAllText("Assets/Hardlight/Runtime/Resources/Undercity/sign-words.json"));
            int onAll = 0, offAll = 0, onLane = 0, onLights = 0, offLights = 0;
            var list = new List<UcPiece>();
            for (int seed = 1; seed <= 6; seed++)
            {
                var lv = RaidGen.Generate(seed, 1);
                LookProfile.UcLaneWires = false; list.Clear(); UndercityPlan.PlaceInto(lv, null, seed, font, list);
                foreach (var p in list) if (UndercityPlan.IsOverhead(p)) { offAll++; if (UndercityPlan.IsLights(p)) offLights++; Assert.That(UndercityPlan.IsLaneWire(p), Is.False, "off: no lane wire flag"); }
                LookProfile.UcLaneWires = true; list.Clear(); UndercityPlan.PlaceInto(lv, null, seed, font, list);
                foreach (var p in list) if (UndercityPlan.IsOverhead(p)) { onAll++; if (UndercityPlan.IsLaneWire(p)) onLane++; if (UndercityPlan.IsLights(p)) onLights++; }
            }
            TestContext.WriteLine($"overhead wires, 6 seeds: off {offAll} (lights {offLights}), on {onAll} (lights {onLights}, lane wires {onLane})");
            Assert.That(onLane, Is.GreaterThan(0), "the lanes still carry some wires");
            Assert.That(onAll, Is.LessThan(offAll), "fewer wires");
            Assert.That(onLights, Is.LessThan(offLights), "fewer string lights");
            Assert.That(UndercityDressing.LaneBulbGain, Is.LessThan(UndercityDressing.StringGain));
        }
    }
}
