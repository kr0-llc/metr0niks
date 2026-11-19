using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Tech-artist build 2026-11-07 (kr0: "mech is just pink; give it a cooler cyberpunk skin", "sniper model looks stupid; redo using
    // canon art"): the logic around the mech skin and the rebuilt sniper's two-bone pose. View logic only; no rule is touched.
    public class MechSkinSniperLookTests
    {
        [Test] public void SniperLamp_GrowsWithDistance_AndNeverShrinks()
        {
            Assert.AreEqual(1f, SniperView.GlintScale(10f), 1e-4f, "close: the lamp as built");
            Assert.AreEqual(2f, SniperView.GlintScale(70f), 1e-4f);
            Assert.AreEqual(SniperView.GlintMax, SniperView.GlintScale(900f), 1e-4f, "capped");
        }

        static bool IsCrewNeon(Color c)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            float deg = h * 360f;
            return ((deg >= 315f && deg <= 350f) || (deg >= 180f && deg <= 200f)) && s > 0.45f && v > 0.5f;
        }

        [Test]
        public void DefaultSkin_IsTheCyberpunkOne_AndTheOldPinkStaysSelectable()
        {
            Assert.That(MechSkins.Selected, Is.EqualTo(0));
            Assert.That(MechSkins.Current.Stock, Is.False);
            Assert.That(MechSkins.All, Has.Some.Matches<MechSkin>(s => s.Stock));
        }

        [Test]
        public void Skins_HaveNoGovernmentRed()
        {
            foreach (var s in MechSkins.All)
                foreach (var c in new[] { s.BodyDark, s.BodyLight, s.AccentDark, s.AccentLight })
                    Assert.That(HlPalette.IsGovernmentRed(c), Is.False, s.Name + " " + ColorUtility.ToHtmlStringRGB(c));
            for (int p = 0; p < 4; p++)
            {
                MechSkins.Neon(p, out var tag, out var lamp);
                Assert.That(IsCrewNeon(tag) && IsCrewNeon(lamp), Is.True, "pilot " + p + " neon must be crew pink or cyan");
            }
        }

        [Test]
        public void Skins_DarkIsDarkerThanLight()
        {
            foreach (var s in MechSkins.All)
            {
                if (s.Stock) continue;
                Assert.That(s.BodyDark.grayscale, Is.LessThan(s.BodyLight.grayscale), s.Name + " body");
                Assert.That(s.AccentDark.grayscale, Is.LessThan(s.AccentLight.grayscale), s.Name + " accent");
            }
        }

        [Test]
        public void Neon_TellsTheFourPilotsApart_AndWraps()
        {
            var seen = new System.Collections.Generic.HashSet<string>();
            for (int p = 0; p < 4; p++)
            {
                MechSkins.Neon(p, out var tag, out var lamp);
                Assert.That(seen.Add(ColorUtility.ToHtmlStringRGB(tag) + ColorUtility.ToHtmlStringRGB(lamp)), Is.True, "pilot " + p + " repeats");
            }
            MechSkins.Neon(4, out var t4, out var l4); MechSkins.Neon(0, out var t0, out var l0);
            Assert.That(t4, Is.EqualTo(t0)); Assert.That(l4, Is.EqualTo(l0));
            MechSkins.Neon(-1, out var tn, out _);   // never throws on a bad index
            Assert.That(IsCrewNeon(tn), Is.True);
        }

        [Test]
        public void Paint_TurnsTheSkinOnAndStockTurnsItOff()
        {
            var m = new Material(HlPalette.Lit);
            try
            {
                MechSkins.Paint(m, MechSkins.All[0], 1);
                Assert.That(m.GetColor("_SkinTag").a, Is.EqualTo(1f));
                Assert.That(m.GetColor("_SkinLight").a, Is.EqualTo(1f));
                Assert.That(m.GetFloat("_GradeKeep"), Is.EqualTo(0f));
                MechSkins.Neon(1, out var tag, out _);
                Assert.That(Vector4.Distance(m.GetColor("_SkinTag"), new Color(tag.r, tag.g, tag.b, 1f)), Is.LessThan(1e-3f), "pilot 2 tags in its own colour");
                var stock = System.Array.Find(MechSkins.All, s => s.Stock);
                MechSkins.Paint(m, stock, 1);
                Assert.That(m.GetColor("_SkinTag").a, Is.EqualTo(0f), "stock = today's pink look (shader branch off)");
                Assert.That(m.GetColor("_SkinLight").a, Is.EqualTo(0f));
                Assert.That(m.GetFloat("_SkinRim"), Is.EqualTo(0f));
            }
            finally { Object.DestroyImmediate(m); }
        }

        [Test]
        public void InkLit_SkinDefaultsAreOff()
        {
            var m = new Material(HlPalette.Lit);
            try
            {
                Assert.That(m.HasProperty("_SkinTag") && m.HasProperty("_SkinLight") && m.HasProperty("_SkinGlow"), Is.True);
                Assert.That(m.GetColor("_SkinTag").a + m.GetColor("_SkinLight").a, Is.EqualTo(0f), "a material that never meets a skin keeps today's look");
                Assert.That(m.GetFloat("_SkinRim"), Is.EqualTo(0f), "no rim unless a skin asks");
            }
            finally { Object.DestroyImmediate(m); }
        }

        [Test]
        public void Joint_KeepsBothBoneLengthsWhenInReach()
        {
            var a = new Vector3(0.2f, 1.9f, 0f); var c = new Vector3(0.4f, 0.3f, 0.05f);
            var j = SniperPose.Joint(a, c, 0.86f, 0.9f, Vector3.forward);
            Assert.That(Vector3.Distance(a, j), Is.EqualTo(0.86f).Within(1e-3f));
            Assert.That(Vector3.Distance(j, c), Is.EqualTo(0.9f).Within(1e-3f));
            Assert.That(j.z, Is.GreaterThan(0.05f), "the knee bends towards the hint (forward)");
        }

        [Test]
        public void Joint_OutOfReach_Straightens_AndNeverNaN()
        {
            var a = Vector3.zero; var c = new Vector3(0, -5f, 0);
            var j = SniperPose.Joint(a, c, 1f, 1f, Vector3.forward);
            Assert.That(Vector3.Distance(a, j), Is.EqualTo(1f).Within(1e-3f));
            Assert.That(j.y, Is.LessThan(-0.99f));
            var k = SniperPose.Joint(a, a, 1f, 1f, Vector3.down);   // degenerate: target on the root, hint along the fallback axis
            Assert.That(float.IsNaN(k.x) || float.IsNaN(k.y) || float.IsNaN(k.z), Is.False);
            Assert.That(Vector3.Distance(a, k), Is.EqualTo(1f).Within(1e-3f));
        }

        [Test]
        public void Point_AimsTheBoneUpAxisAtTheTarget()
        {
            var t = new GameObject("bone").transform;
            try
            {
                var a = new Vector3(1, 2, 3); var b = new Vector3(1.5f, 1f, 3.2f);
                SniperPose.Point(t, a, b, Vector3.forward);
                Assert.That(t.localPosition, Is.EqualTo(a));
                Assert.That(Vector3.Dot(t.up, (b - a).normalized), Is.GreaterThan(0.9999f));
            }
            finally { Object.DestroyImmediate(t.gameObject); }
        }

        [Test]
        public void Sniper_RifleIsAboutFourFifthsOfItsHeight()
        {
            // canon turnaround: the rifle is a little shorter than the machine; stock end at -0.665, muzzle at Tip
            float len = SniperView.Tip + 0.665f;
            Assert.That(len / SniperView.RigHeight, Is.InRange(0.65f, 0.85f));
        }
    }
}
