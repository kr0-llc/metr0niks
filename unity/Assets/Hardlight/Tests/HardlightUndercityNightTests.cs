using Hardlight.Runtime.Dressing;
using Hardlight.Runtime.Feel;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Undercity look swarm S3 (kr0 2026-11-23): the Undercity plays at night in rain; `look night off` is the day switch. One rule per test.
    public class HardlightUndercityNightTests
    {
        [SetUp] public void On() => LookProfile.SetAll(true);
        [TearDown] public void Off() => LookProfile.SetAll(true);

        [Test] public void Driver_UndercityRaidAtAutoIsFullNight()
            => Assert.AreEqual(1f, HlDayNight.TargetFor(NightMode.Auto, 0f, 0f, false, true));

        [Test] public void Driver_NightOffIsTheDaySwitch()
            => Assert.AreEqual(0f, HlDayNight.TargetFor(NightMode.Off, 0f, 1f, false, true));

        [Test] public void Driver_FixedBlendStillHolds()
            => Assert.AreEqual(0.25f, HlDayNight.TargetFor(NightMode.Fixed, 0.25f, 0f, false, true));

        [Test] public void Driver_MenusAndOtherDistrictsKeepTheSimsBlend()
        {
            Assert.AreEqual(0f, HlDayNight.TargetFor(NightMode.Auto, 0f, 0.7f, true, true), "menus show day");
            Assert.AreEqual(0.7f, HlDayNight.TargetFor(NightMode.Auto, 0f, 0.7f, false, false), "the Foundry keeps the sim's blend");
        }

        [Test] public void Blend_UndercityEndsOnItsOwnNightAndDayStaysDay()
        {
            Assert.That(HlDayNight.Blend(1f, false, true), Is.EqualTo(HlLook.UndercityNight));
            Assert.That(HlDayNight.Blend(0f, false, true), Is.EqualTo(HlLook.Day));
            Assert.That(HlDayNight.Blend(1f, false, false), Is.EqualTo(HlLook.Night), "other districts keep Night");
        }

        [Test] public void Night_IsDarkerThanTheOldNightAndBloomsOnlyEmissives()
        {
            var u = HlLook.UndercityNight; var n = HlLook.Night;
            Assert.Less(u.Ambient.maxColorComponent, 0.3f, "ambient near black-blue (was 0.42)");
            Assert.LessOrEqual(u.PostExposure, 0f, "never brighter than the frame; the LUT squash pulls the flat world down");
            Assert.Greater(u.BloomThreshold, n.BloomThreshold, "a lit wall (about 1.1) stays under the threshold");
            Assert.Greater(u.Key.r, u.Key.b, "the key is sodium orange");
            Assert.Greater(u.FlatShadow.b, u.FlatShadow.r, "the fill in the shadow step is teal");
        }

        [Test] public void Sky_DropIsZeroAtTheStreetAndSinksWithTheLens()
        {
            Assert.AreEqual(0f, HlLook.UcSkyDrop(10f));
            Assert.Greater(HlLook.UcSkyDrop(120f), HlLook.UcSkyDrop(60f));
            Assert.AreEqual(0f, HlLook.UcSkyDrop(float.NaN));
        }

        [Test] public void Pools_AreBiggerAtNightInTheUndercityAndUnchangedElsewhere()
        {
            Assert.Greater(HlNeonSpill.UcRangeScale, 1f); Assert.Greater(HlNeonSpill.UcIntensityScale, 1f);
        }

        static HlDressing.Item Sign(HlDressing.Kind k, int dir, float y, float w) => new HlDressing.Item { Kind = k, Pos = new Vector3(40f, y, 60f), Size = new Vector3(w, 1f, 0.3f), Dir = dir, Cx = 40, Cy = (int)y, Cz = 60, Colour = Color.cyan };

        [Test] public void Pools_SitOnTheStreetInFrontOfTheSignAndStayInsideTheFreeRun()
        {
            var it = Sign(HlDressing.Kind.FasciaSign, 0, 6f, 3f);   // dir 0 faces +x
            Assert.IsTrue(HlNightPools.PlaceQuad(it, 1f, 12, out var c, out var along, out var size));
            Assert.AreEqual(1f + HlNightPools.Lift, c.y, 1e-4f, "on the ground, not at the sign's height");
            Assert.Greater(c.x, it.Pos.x, "out from the wall");
            Assert.LessOrEqual(c.x + size.y * 0.5f, it.Pos.x + 12f, "inside the free run");
            Assert.AreEqual(0f, Vector3.Dot(along, Vector3.right), 1e-4f, "wide along the wall");
            Assert.GreaterOrEqual(size.x, HlNightPools.MinAcross); Assert.LessOrEqual(size.x, HlNightPools.MaxAcross);
        }

        [Test] public void Pools_HighSignsHiddenSignsAndNarrowAlleysThrowNone()
        {
            Assert.IsFalse(HlNightPools.PlaceQuad(Sign(HlDressing.Kind.FasciaSign, 0, 30f, 3f), 1f, 12, out _, out _, out _), "30 m up lights a wall, not the street");
            var h = Sign(HlDressing.Kind.FasciaSign, 0, 6f, 3f); h.Hidden = true;
            Assert.IsFalse(HlNightPools.PlaceQuad(h, 1f, 12, out _, out _, out _), "a hidden sign throws no light");
            Assert.IsFalse(HlNightPools.PlaceQuad(Sign(HlDressing.Kind.FasciaSign, 0, 6f, 3f), 1f, 2, out _, out _, out _), "no street in front");
        }

        [Test] public void Pools_TheShaderLutCompressesAPalePodiumAndHoldsNeon()
        {
            var cream = HlNeonMath.LutGradeUc(new Color(0.55f, 0.50f, 0.40f));
            Assert.Less(cream.r, 0.45f, "a pale surface (after the exposure) falls to about half");
            var pink = HlNeonMath.LutGradeUc(HlPalette.Hex("ff4f9a"));
            Assert.AreEqual(1f, pink.r, 1e-3f, "crew pink is held at identity");
            var white = HlNeonMath.LutGradeUc(Color.white);
            Assert.Greater(white.g, 0.9f, "a clipped window or sign stays white");
            var grey = HlNeonMath.LutGradeUc(new Color(0.81f, 0.81f, 0.81f));
            Assert.Greater(grey.g, 0.75f, "a white that the exposure took to 0.81 stays white (S9 figure, State banners)");
            Assert.LessOrEqual(HlNeonMath.UcCurve(0.05f), 0.0501f);
        }

        [Test] public void Wet_PicksTheNearestSourcesInFrontOfTheLensAndLobesGrowWithHeight()
        {
            var src = new System.Collections.Generic.List<HlNightPools.Src>();
            for (int i = 0; i < 40; i++) src.Add(new HlNightPools.Src { Foot = new Vector3(100f + i * 2f, 1f, 130f), H = 3f, W = 0.5f, C = Color.white });
            src.Add(new HlNightPools.Src { Foot = new Vector3(100f, 1f, 70f), H = 3f, W = 0.5f, C = Color.white });   // behind the lens
            var into = new int[HlNightPools.WetMax];
            int n = HlNightPools.Nearest(src, new Vector3(100f, 3f, 100f), Vector3.forward, into);
            Assert.AreEqual(HlNightPools.WetMax, n); Assert.AreEqual(0, into[0], "the nearest first");
            foreach (int k in into) Assert.AreNotEqual(40, k, "a source behind the lens is skipped");
            Assert.Greater(HlNightPools.LobeLength(7f), HlNightPools.LobeLength(3f));
            Assert.LessOrEqual(HlNightPools.LobeLength(40f), HlNightPools.WetCap);
        }

        // uclook fix1 (kr0 2026-11-24: "when jump the lights go away"): the street's lights follow the mech's ground point, never its height or the lens.
        static HlNightPools.Src Sr(float x, float z, float wt = 4f) => new HlNightPools.Src { Foot = new Vector3(x, 1f, z), H = 3f, W = 0.5f, C = Color.white, Wt = wt };

        [Test] public void Wet_ThePickIsAroundTheFocusAndAGentleFrontBiasKeepsASourceBesideIt()
        {
            var src = new System.Collections.Generic.List<HlNightPools.Src> { Sr(100f, 130f), Sr(70f, 90f), Sr(100f, 60f) };   // ahead, beside-behind (dot -0.4), straight behind (dot -1)
            var into = new int[8];
            int n = HlNightPools.Nearest(src, new Vector3(100f, 1f, 100f), Vector3.forward, into);
            Assert.AreEqual(2, n, "straight behind is skipped, the one beside-behind is kept (the old hard cut dropped it at -0.3)");
            Assert.AreEqual(0, into[0], "the one ahead ranks first"); Assert.AreEqual(1, into[1]);
            int m = HlNightPools.Nearest(src, new Vector3(100f, 1f, 100f), Vector3.forward, into);
            Assert.AreEqual(n, m, "the pick takes a focus, not a height: the same focus gives the same set");
            var close = new System.Collections.Generic.List<HlNightPools.Src> { Sr(101f, 101f) };
            Assert.AreEqual(1, HlNightPools.Nearest(close, new Vector3(100f, 1f, 100f), Vector3.forward, into), "a source right beside the mech is not skipped");
        }

        [Test] public void Wet_AHeldSourceKeepsItsPlaceAgainstAnAlmostEqualRival()
        {
            var src = new System.Collections.Generic.List<HlNightPools.Src> { Sr(100f, 130f), Sr(100f, 128f) };   // the second is a touch nearer
            var into = new int[1];
            HlNightPools.Nearest(src, new Vector3(100f, 1f, 100f), Vector3.forward, into);
            Assert.AreEqual(1, into[0], "unheld, the nearer wins");
            HlNightPools.Nearest(src, new Vector3(100f, 1f, 100f), Vector3.forward, into, new[] { true, false });
            Assert.AreEqual(0, into[0], "held, the shown one stays until clearly out-ranked");
        }

        [Test] public void Wet_ASourceFadesInAndOutInItsSlotInsteadOfBlinking()
        {
            var slot = new[] { -1, -1, -1 }; var lv = new float[3]; var on = new bool[3];
            HlNightPools.Retarget(slot, lv, on, new[] { 5, 6 }, 2, true);
            Assert.AreEqual(new[] { 5, 6, -1 }, slot); Assert.AreEqual(1f, lv[0]); Assert.AreEqual(1f, lv[1], "the first fill is at full");
            HlNightPools.Retarget(slot, lv, on, new[] { 6, 7 }, 2, false);   // 5 leaves, 7 arrives
            Assert.AreEqual(5, slot[0], "5 keeps its slot while it fades"); Assert.IsFalse(on[0]); Assert.IsTrue(on[1]); Assert.AreEqual(7, slot[2]); Assert.AreEqual(0f, lv[2]);
            Assert.IsTrue(HlNightPools.FadeStep(slot, lv, on, 0.1f));
            Assert.Greater(lv[0], 0.5f, "a source going out is still lit a tenth of a second later"); Assert.Less(lv[0], 1f);
            Assert.Greater(lv[2], 0f); Assert.Less(lv[2], 0.5f, "and one coming in has not popped on");
            for (int i = 0; i < 4; i++) HlNightPools.FadeStep(slot, lv, on, 0.1f);
            Assert.AreEqual(-1, slot[0], "faded out, the slot frees"); Assert.AreEqual(1f, lv[2], 1e-4f);
        }

        [Test] public void Wet_ShaderNeverSwitchesTheStreetLightOnTheMechsHeight()
        {
            var src = System.IO.File.ReadAllText("Assets/Hardlight/Shaders/HlInkLit.shader");
            StringAssert.DoesNotContain("abs(ws.y - _HlWet.y) < 0.6", src, "the mech's height must not gate the wet street");
            StringAssert.DoesNotContain("_HlWetCam.y - _HlWet.y", src, "the camera height over the street is read at the surface");
            StringAssert.Contains("float ratio = max(_HlWetCam.y - ws.y, 0.5)", src);
            StringAssert.Contains("if (abs(ws.y - sp.y) > 1.0) continue;", src, "each source lights the surface at its own foot height");
            StringAssert.Contains("abs(ws.y - _HlLampF[gi].x) > 1.0", src, "and each lamp's pool its own road");
        }
    }
}
