using Hardlight.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    /// kr0 2026-12-03: the colourblind palettes keep the six signals apart under each colour vision loss (Machado 2009, severity 1) and Map sorts a colour by hue.
    public class HardlightColorVisionTests
    {
        static readonly float[][] Prot = { new[] { 0.152286f, 1.052583f, -0.204868f }, new[] { 0.114503f, 0.786281f, 0.099216f }, new[] { -0.003882f, -0.048116f, 1.051998f } };
        static readonly float[][] Deut = { new[] { 0.367322f, 0.860646f, -0.227968f }, new[] { 0.280085f, 0.672501f, 0.047413f }, new[] { -0.011820f, 0.042940f, 0.968881f } };
        static readonly float[][] Trit = { new[] { 1.255528f, -0.076749f, -0.178779f }, new[] { -0.078411f, 0.930809f, 0.147602f }, new[] { 0.004733f, 0.691367f, 0.303900f } };

        static Vector3 Lin(Color c) => new Vector3(Mathf.GammaToLinearSpace(c.r), Mathf.GammaToLinearSpace(c.g), Mathf.GammaToLinearSpace(c.b));
        static float F(float t) => t > 0.008856f ? Mathf.Pow(t, 1f / 3f) : 7.787f * t + 16f / 116f;
        static Vector3 Lab(Vector3 l)
        {
            float x = (0.4124f * l.x + 0.3576f * l.y + 0.1805f * l.z) / 0.95047f, y = 0.2126f * l.x + 0.7152f * l.y + 0.0722f * l.z, z = (0.0193f * l.x + 0.1192f * l.y + 0.9505f * l.z) / 1.08883f;
            return new Vector3(116f * F(y) - 16f, 500f * (F(x) - F(y)), 200f * (F(y) - F(z)));
        }
        static Vector3 Seen(Color c, ColorVision.Kind kind)
        {
            var l = Lin(c); var m = kind == ColorVision.Kind.Protanopia ? Prot : kind == ColorVision.Kind.Deuteranopia ? Deut : kind == ColorVision.Kind.Tritanopia ? Trit : null;
            if (m != null) l = new Vector3(Mathf.Clamp01(m[0][0] * l.x + m[0][1] * l.y + m[0][2] * l.z), Mathf.Clamp01(m[1][0] * l.x + m[1][1] * l.y + m[1][2] * l.z), Mathf.Clamp01(m[2][0] * l.x + m[2][1] * l.y + m[2][2] * l.z));
            return Lab(l);
        }

        [TestCase(ColorVision.Kind.Off)]
        [TestCase(ColorVision.Kind.Protanopia)]
        [TestCase(ColorVision.Kind.Deuteranopia)]
        [TestCase(ColorVision.Kind.Tritanopia)]
        public void TheSixSignals_StayApart_AsTheModeSeesThem(ColorVision.Kind kind)
        {
            float need = kind == ColorVision.Kind.Off ? 25f : 30f;
            for (int a = 0; a < 6; a++)
                for (int b = a + 1; b < 6; b++)
                {
                    float d = Vector3.Distance(Seen(ColorVision.Of((ColorVision.Role)a, kind), kind), Seen(ColorVision.Of((ColorVision.Role)b, kind), kind));
                    Assert.GreaterOrEqual(d, need, $"{kind}: {(ColorVision.Role)a} vs {(ColorVision.Role)b}");
                }
        }

        [Test]
        public void Map_OffChangesNothing_AndEachModeMovesTheRedToItsMobColour()
        {
            var red = new Color(0xe0 / 255f, 0x26 / 255f, 0x3f / 255f, 1f);
            Assert.AreEqual(red, ColorVision.Map(red, ColorVision.Kind.Off));
            foreach (var k in new[] { ColorVision.Kind.Protanopia, ColorVision.Kind.Deuteranopia, ColorVision.Kind.Tritanopia })
            {
                var m = ColorVision.Map(red, k); var want = ColorVision.Of(ColorVision.Role.Mob, k);
                Assert.Less(Mathf.Abs(Mathf.Max(m.r, m.g, m.b) - Mathf.Max(red.r, red.g, red.b)), 0.01f, "brightness kept");
                Assert.Less(Vector3.Distance(new Vector3(m.r, m.g, m.b).normalized, new Vector3(want.r, want.g, want.b).normalized), 0.01f, "hue is the mode's Mob");
            }
        }

        [Test]
        public void Map_LeavesGreyAndPaleAndBlueAlone_AndKeepsAlpha()
        {
            var k = ColorVision.Kind.Deuteranopia;
            foreach (var c in new[] { new Color(0.5f, 0.5f, 0.5f), new Color(1f, 0.945f, 0.659f), new Color(0.37f, 0.72f, 1f), new Color(0.05f, 0.02f, 0.02f) })
                Assert.AreEqual(c, ColorVision.Map(c, k));
            Assert.AreEqual(0.4f, ColorVision.Map(new Color(1f, 0.31f, 0.6f, 0.4f), k).a, 1e-5f);
        }

        [Test]
        public void TheMode_IsKeptInPlayerPrefs()
        {
            int was = PlayerPrefs.GetInt(ColorVision.Key, 0);
            try { ColorVision.Mode = ColorVision.Kind.Tritanopia; ColorVision.Reload(); Assert.AreEqual(ColorVision.Kind.Tritanopia, ColorVision.Mode); }
            finally { PlayerPrefs.SetInt(ColorVision.Key, was); ColorVision.Reload(); }
        }
    
        // 2026-12-03 (kr0 "its unplayable"): a static colour of ActorViews reads ColorVision.Mode while Unity runs AddComponent, where PlayerPrefs throws;
        // the mode must read as Off then, never throw.
        sealed class ModeAtConstruction : MonoBehaviour { public ColorVision.Kind Seen = ColorVision.Mode; }

        [Test] public void TheMode_CanBeReadInsideAComponentConstructor_WithoutThrowing()
        {
            var go = new GameObject("probe");
            try { ColorVision.Reload(); Assert.DoesNotThrow(() => go.AddComponent<ModeAtConstruction>()); }
            finally { Object.DestroyImmediate(go); ColorVision.Reload(); }
        }
}
}
