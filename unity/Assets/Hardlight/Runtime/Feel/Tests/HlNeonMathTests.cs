using System.Globalization;
using System.IO;
using Hardlight.Runtime.Feel;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Cyberpunk lighting round 1 (BOARD.md plan item 12): the pure twins of the neon look. Look only; nothing here touches a rule.
    public class HlNeonMathTests
    {
        static readonly ulong[] DistrictHashes = { 0x0123456789ABCDEFUL, 0xCBF29CE484222325UL, 0x00001000000001B3UL };
        static uint Seed(int s, ulong dh) => HlNeonMath.WinSeed(unchecked((ulong)s * 0x9E3779B97F4A7C15UL) ^ dh);

        static float Chroma(Vector3 c) { float l = c.x * 0.299f + c.y * 0.587f + c.z * 0.114f; return (c - new Vector3(l, l, l)).magnitude; }

        // ---- grade

        [Test]
        public void NeonGrade_LeavesLightAloneAndDesaturatesFacades()
        {
            foreach (var c in new[] { new Color(3f, 0.24f, 0.97f), new Color(1.1f, 0.6f, 0.2f), new Color(0.12f, 2.2f, 3f) })
            {
                var o = HlNeonMath.NeonGrade(c);
                Assert.That(o.r, Is.EqualTo(c.r).Within(1e-3f)); Assert.That(o.g, Is.EqualTo(c.g).Within(1e-3f)); Assert.That(o.b, Is.EqualTo(c.b).Within(1e-3f));
            }
            var pc = new Vector3(0.62f, 0.48f, 0.40f);   // a facade, perceptual
            var d = HlNeonMath.NeonDesat(pc, 0.3f);
            Assert.That(Chroma(d) / Chroma(pc), Is.EqualTo(HlNeonMath.NeonBaseSat).Within(1e-4f), "facades keep 0.82 of their chroma");
            Assert.That(HlNeonMath.NeonBaseSat, Is.EqualTo(1f + HlLook.Night.Saturation / 100f).Within(1e-6f), "the Volume's -18 moved into the ink pass");
        }

        [Test]
        public void NeonGrade_KneeIsContinuous()
        {
            var pc = new Vector3(0.9f, 0.3f, 0.5f);
            float prev = Chroma(HlNeonMath.NeonDesat(pc, 0.8f));
            for (float m = 0.8f; m <= 1.2f; m += 0.002f)
            {
                float c = Chroma(HlNeonMath.NeonDesat(pc, m));
                Assert.That(Mathf.Abs(c - prev), Is.LessThan(0.004f), "at " + m);
                Assert.That(c, Is.GreaterThanOrEqualTo(prev - 1e-6f), "chroma never drops as a pixel gets brighter");
                prev = c;
            }
        }

        // ---- LUT

        [Test]
        public void Lut_HoldsTheCanonHexes()
        {
            foreach (var hex in new[] { "ff4f9a", "38e1ff", "e0283c" })
                foreach (float k in new[] { HlNeonMath.LutContribution, 1f })
                {
                    var c = HlPalette.Hex(hex); var o = HlNeonMath.LutMap(c, k);
                    HlNeonMath.Hsv(c, out float h0, out _, out float v0); HlNeonMath.Hsv(o, out float h1, out _, out float v1);
                    Assert.That(HlNeonMath.HueGap(h0, h1), Is.LessThanOrEqualTo(8f), hex + " hue at " + k);
                    Assert.That(Mathf.Abs(v1 - v0), Is.LessThanOrEqualTo(0.08f), hex + " value at " + k);
                }
            var red = HlNeonMath.LutMap(HlPalette.Hex("e0283c")); var pink = HlNeonMath.LutMap(HlPalette.Hex("ff4f9a")); var cyan = HlNeonMath.LutMap(HlPalette.Hex("38e1ff"));
            Assert.That(HlPalette.IsGovernmentRed(red), Is.True, "red stays government red");
            Assert.That(HlPalette.IsGovernmentRed(cyan), Is.False, "cyan never becomes it");
            // pink already passes IsGovernmentRed's channel test (r > g + 0.3 and r > b + 0.3) at identity, so pink and red are kept apart by hue
            HlNeonMath.Hsv(red, out float hr, out _, out _); HlNeonMath.Hsv(pink, out float hp, out _, out _);
            Assert.That(HlNeonMath.HueGap(hr, hp), Is.GreaterThanOrEqualTo(15f), "the pink-red hue gap");
        }

        [Test]
        public void Lut_ContributionZeroIsIdentityAndTheFacadesAreGraded()
        {
            var grey = new Color(0.45f, 0.45f, 0.48f);
            var o = HlNeonMath.LutMap(grey, 0f);
            Assert.That(o.r, Is.EqualTo(grey.r)); Assert.That(o.g, Is.EqualTo(grey.g)); Assert.That(o.b, Is.EqualTo(grey.b));
            var g = HlNeonMath.LutGrade(grey);
            Assert.That(Mathf.Abs(g.r - grey.r) + Mathf.Abs(g.g - grey.g) + Mathf.Abs(g.b - grey.b), Is.GreaterThan(0.03f), "a facade mid is toned");
            var black = HlNeonMath.LutGrade(Color.black);
            Assert.That(black.r + black.g + black.b, Is.LessThan(1e-4f), "ink black stays black");
        }

        [Test]
        public void Lut_TextureIsA32StripOfTheGrade()
        {
            var t = HlLut.Build(keepReadable: true);
            try
            {
                Assert.That(t.width, Is.EqualTo(HlLut.Size * HlLut.Size)); Assert.That(t.height, Is.EqualTo(HlLut.Size));
                Assert.That(UnityEngine.Experimental.Rendering.GraphicsFormatUtility.IsSRGBFormat(t.graphicsFormat), Is.False, "ColorLookup refuses sRGB");
                foreach (var (r, g, b) in new[] { (0, 0, 0), (31, 31, 31), (16, 8, 24), (31, 9, 19), (7, 28, 31) })
                {
                    var want = HlNeonMath.LutGrade(new Color(r / 31f, g / 31f, b / 31f));
                    var got = t.GetPixel(b * 32 + r, g);
                    Assert.That(got.r, Is.EqualTo(want.r).Within(0.005f)); Assert.That(got.g, Is.EqualTo(want.g).Within(0.005f)); Assert.That(got.b, Is.EqualTo(want.b).Within(0.005f));
                }
            }
            finally { Object.DestroyImmediate(t); }
        }

        // ---- windows

        [Test]
        public void Windows_AQuarterLitInRunsAndNoDarkFloor()
        {
            int lit = 0, n = 0, accent = 0;
            foreach (var dh in DistrictHashes)
                for (int s = 1; s <= 8; s++)
                {
                    uint seed = Seed(s, dh);
                    for (int row = -3; row < 30; row++)
                    {
                        int floorLit = 0;
                        for (int x = -24; x < 24; x++)
                        {
                            bool on = HlNeonMath.WindowLit(seed, row, x);
                            if (on) { floorLit++; if (HlNeonMath.WindowAccent(seed, row, x)) accent++; }
                            float e = HlNeonMath.WindowEmission(seed, row, x);
                            if (on) Assert.That(e, Is.InRange(HlNeonMath.WinEmitMin, HlNeonMath.WinEmitMax));
                            else Assert.That(e, Is.EqualTo(0f));
                        }
                        Assert.That(floorLit / 48f, Is.InRange(0.20f, 0.35f), "floor " + row + " seed " + seed);
                        lit += floorLit; n += 48;
                    }
                }
            Assert.That(lit / (float)n, Is.InRange(0.25f, 0.30f), "aggregate lit share");
            Assert.That(accent / (float)lit, Is.InRange(1f / 12f - 0.03f, 1f / 12f + 0.03f), "pink or cyan: 1 in 12");
        }

        [Test]
        public void Windows_RunsAreTwoToFourCells()
        {
            uint seed = Seed(3, DistrictHashes[0]);
            for (int row = 0; row < 20; row++)
            {
                int run = 0;
                for (int x = -40; x < 40; x++)
                {
                    if (HlNeonMath.WindowLit(seed, row, x)) { run++; continue; }
                    if (run > 0 && x > -38) Assert.That(run, Is.InRange(HlNeonMath.WinRunMin, HlNeonMath.WinRunMax), "a run (runs of neighbouring blocks never touch)");
                    run = 0;
                }
            }
        }

        [Test]
        public void Windows_SameSeedSamePatternOtherHashOtherPattern()
        {
            uint a = Seed(1, DistrictHashes[0]), b = Seed(1, DistrictHashes[1]);
            int differ = 0, n = 0;
            for (int row = 0; row < 20; row++)
                for (int x = -30; x < 30; x++)
                {
                    Assert.That(HlNeonMath.WindowGlow(a, row, x), Is.EqualTo(HlNeonMath.WindowGlow(a, row, x)));
                    if (HlNeonMath.WindowLit(a, row, x) != HlNeonMath.WindowLit(b, row, x)) differ++;
                    n++;
                }
            Assert.That(differ / (float)n, Is.GreaterThan(0.15f), "a different district lights other rooms");
            Assert.That(HlNeonMath.WinSeed(0xFFFFFFFFFFFFFFFFUL), Is.LessThan(1u << 24), "the seed fits a float exactly");
        }

        [Test]
        public void Windows_GlowFadesOutBy160m()
        {
            Assert.That(HlNeonMath.WindowFade(40f), Is.EqualTo(1f));
            Assert.That(HlNeonMath.WindowFade(120f), Is.InRange(0.4f, 0.6f));
            Assert.That(HlNeonMath.WindowFade(160f), Is.EqualTo(0f));
        }

        // ---- haze

        [Test]
        public void Haze_NothingNearMonotonicAndCapped()
        {
            foreach (float y in new[] { 0f, 30f, 80f, 200f })
            {
                Assert.That(HlNeonMath.HazeWeight(10f, y), Is.EqualTo(0f));
                Assert.That(HlNeonMath.HazeWeight(60f, y), Is.EqualTo(0f));
                float prev = 0f;
                for (float d = 0f; d <= 600f; d += 5f)
                {
                    float w = HlNeonMath.HazeWeight(d, y);
                    Assert.That(w, Is.GreaterThanOrEqualTo(prev)); Assert.That(w, Is.LessThanOrEqualTo(HlNeonMath.HazeMax + 1e-6f));
                    prev = w;
                }
            }
            Assert.That(HlNeonMath.HazeWeight(300f, 0f), Is.EqualTo(HlNeonMath.HazeMax).Within(1e-5f));
            Assert.That(HlNeonMath.HazeWeight(300f, 200f), Is.LessThan(HlNeonMath.HazeMax * 0.5f), "tower tops keep a navy sky line");
        }

        // ---- the shaders carry the same numbers (source scan)

        static string Src(string name) => File.ReadAllText(Path.Combine("Assets/Hardlight/Shaders", name));
        static string F(float v, string fmt) => v.ToString(fmt, CultureInfo.InvariantCulture);
        static string V3(Vector3 v) => "float3(" + F(v.x, "F4") + ", " + F(v.y, "F4") + ", " + F(v.z, "F4") + ")";

        [Test]
        public void Shaders_PinTheNeonConstants()
        {
            var outline = Src("HlInkOutline.shader");
            StringAssert.Contains("smoothstep(" + F(HlNeonMath.EmitKneeLo, "0.0") + ", " + F(HlNeonMath.EmitKneeHi, "0.0") + ", max(col.r, max(col.g, col.b)))", outline);
            StringAssert.Contains("return " + F(HlNeonMath.HazeMax, "0.00") + " * smoothstep(" + F(HlNeonMath.HazeNear, "0.0") + ", " + F(HlNeonMath.HazeFar, "0.0") + ", depth) * lerp(1.0, "
                + F(HlNeonMath.HazeTopKeep, "0.00") + ", smoothstep(" + F(HlNeonMath.HazeLowY, "0.0") + ", " + F(HlNeonMath.HazeHighY, "0.0") + ", y));", outline);
            var lit = Src("HlInkLit.shader");
            StringAssert.Contains("747796405u", lit); StringAssert.Contains("2891336453u", lit); StringAssert.Contains("277803737u", lit);
            StringAssert.Contains("0x" + HlNeonMath.SaltShift.ToString("X8") + "u", lit); StringAssert.Contains("0x" + HlNeonMath.SaltPair.ToString("X8") + "u", lit);
            StringAssert.Contains("% " + HlNeonMath.WinBlock + "u", lit);
            StringAssert.Contains("HlFloorDiv(x, " + HlNeonMath.WinBlock + ")", lit);
            StringAssert.Contains("? l0 : " + HlNeonMath.WinPairLit + " - l0", lit);
            StringAssert.Contains("int l0 = " + HlNeonMath.WinRunMin + " + (int)(hp % 3u);", lit);
            StringAssert.Contains("(" + HlNeonMath.WinBlock + " - len) / 2 + (int)((h >> 4u) % " + (2 * HlNeonMath.WinJitter + 1) + "u) - " + HlNeonMath.WinJitter, lit);
            StringAssert.Contains("% " + HlNeonMath.WinAccentOneIn + "u == 0u", lit);
            StringAssert.Contains(F(HlNeonMath.WinEmitMin, "0.0") + " + " + F(HlNeonMath.WinEmitMax - HlNeonMath.WinEmitMin, "0.0") + " * (float)(hr & 255u) / 255.0", lit);
            StringAssert.Contains("saturate((" + F(HlNeonMath.WinFadeEnd, "0.0") + " - distC) / " + F(HlNeonMath.WinFadeSpan, "0.0") + ")", lit);
            StringAssert.Contains("tungsten = " + V3(HlNeonMath.WinTungsten), lit); StringAssert.Contains("sodium = " + V3(HlNeonMath.WinSodium), lit);
            StringAssert.Contains("pink = " + V3(HlNeonMath.WinPink), lit); StringAssert.Contains("cyan = " + V3(HlNeonMath.WinCyan), lit);
            // the window colours are the canon hexes, linear
            foreach (var (v, hex) in new[] { (HlNeonMath.WinTungsten, "ffd08a"), (HlNeonMath.WinSodium, "ffb347"), (HlNeonMath.WinPink, "ff4f9a"), (HlNeonMath.WinCyan, "38e1ff") })
            {
                var c = HlPalette.Hex(hex).linear;
                Assert.That(v.x, Is.EqualTo(c.r).Within(1e-3f), hex); Assert.That(v.y, Is.EqualTo(c.g).Within(1e-3f), hex); Assert.That(v.z, Is.EqualTo(c.b).Within(1e-3f), hex);
            }
        }
    }
}
