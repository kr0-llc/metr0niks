using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using Hardlight.Runtime.Feel;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // P3 look (Undercity polish round, deep playtest DP-19: a drone orb sampled #fd83aa at night, crew pink). `look orbred`: the orb's emission stays
    // under the night bloom's knee (threshold 1.1, knee from half of it), so the lavender bloom never lands on a clipped red, and the colour it shows
    // after the Undercity night LUT stays in the State red band, never the crew pink one. A pure model of the frame: lit core plus emission (plus the
    // fresnel rim at the edge), clipped to the LDR frame, graded by HlNeonMath.LutGradeUc.
    public class HardlightOrbHueTests
    {
        [SetUp] public void Up() => LookProfile.SetAll(true);
        [TearDown] public void Down() => LookProfile.SetAll(true);

        static float Peak(Color lin) => Mathf.Max(lin.r, Mathf.Max(lin.g, lin.b));

        // the shown sRGB colour of an orb pixel: core lit at `light`, the emission, the rim share at the edge
        static Color Shown(float light, float rim)
        {
            var lin = ActorViews.OrbCoreRed.linear * light + ActorViews.OrbEmissionFor(true).linear + ActorViews.OrbInk.linear * (ActorViews.OrbRim * 1.2f * rim);
            var ldr = new Color(Mathf.Clamp01(lin.r), Mathf.Clamp01(lin.g), Mathf.Clamp01(lin.b), 1f).gamma;
            return HlNeonMath.LutGradeUc(ldr);
        }

        [Test]
        public void OrbRed_IsOnByDefault_AndLookOldTurnsItOff()
        {
            Assert.IsTrue(LookProfile.OrbRed);
            LookProfile.SetAll(false); Assert.IsFalse(LookProfile.OrbRed);
            LookProfile.Set("orbred", true); Assert.IsTrue(LookProfile.Get("orbred"));
            Assert.That(LookProfile.Describe(), Does.Contain("orbred on"));
        }

        [Test]
        public void OrbRed_EmissionStaysUnderTheNightBloomKnee()
        {
            var e = ActorViews.OrbEmissionFor(true).linear;
            Assert.LessOrEqual(Peak(e), ActorViews.OrbPeakMax, "emission " + e);
            Assert.Less(Peak(e), HlNeonPost.BloomThreshold, "never at the night bloom's threshold");
            // the core fully lit stays under the cap too
            Assert.LessOrEqual(Peak(ActorViews.OrbCoreRed.linear + e), ActorViews.OrbPeakMax + 0.05f);
            // the old x1.3 glow is what fed the bloom (the playtest's pink)
            Assert.Greater(Peak(ActorViews.OrbEmissionFor(false).linear), HlNeonPost.BloomThreshold);
        }

        [Test]
        public void OrbRed_ShownColour_IsStateRed_NeverCrewPink()
        {
            foreach (float light in new[] { 0f, 0.3f, 0.7f, 1f })
                foreach (float rim in new[] { 0f, 1f })
                {
                    var c = Shown(light, rim);
                    HlNeonMath.Hsv(c, out float h, out float s, out float v);
                    Assert.Greater(HlNeonMath.HueGap(h, 334.4f), 12f, $"light {light} rim {rim}: {c} hue {h} sits by the crew pink");
                    Assert.Less(HlNeonMath.HueGap(h, 0f), 15f, $"light {light} rim {rim}: {c} hue {h} is not in the State red band (345 to 15; the night captures read 6 to 9, #fb5c3f)");
                    Assert.Greater(s, 0.7f, $"light {light} rim {rim}: {c} washes out (sat {s})");
                    Assert.Greater(v, 0.6f, $"light {light} rim {rim}: {c} reads on a dark street (v {v})");
                }
        }

        [Test]
        public void OrbRed_Material_CarriesTheCappedEmissionAndTheRim()
        {
            if (Shader.Find("Hardlight/Kit/InkLit") == null) Assert.Ignore("the ink shader is not loadable here");
            var m = ActorViews.OrbMaterial(true);
            var want = ActorViews.OrbEmissionFor(true); var got = m.GetColor("_EmissionColor");
            Assert.That(got.r, Is.EqualTo(want.r).Within(1e-4f)); Assert.That(got.g, Is.EqualTo(want.g).Within(1e-4f)); Assert.That(got.b, Is.EqualTo(want.b).Within(1e-4f));
            Assert.AreEqual(ActorViews.OrbRim, m.GetFloat("_SkinRim"), 1e-5f);
            Assert.IsTrue(HlPalette.IsGovernmentRed(m.GetColor("_SkinTag")), "the rim is State red");
            Assert.AreSame(m, ActorViews.OrbMaterial(true), "one cached material: a `look orbred` flip makes no new one");
        }
    }
}
