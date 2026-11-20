using Hardlight.Runtime.Ui;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // The Safehouse chapel's motion (kr0 2026-11-20: full screen, animated like the start screen; BOARD Review Desk rulings item 5). The curves are
    // pure (ChapelFeel); the screen only applies them. One rule per test.
    public class HardlightChapelFeelTests
    {
        [Test]
        public void TheDrift_NeverShowsAnEdge()
        {
            // the scale's spare margin on each side always covers the offset at 1920 x 1080
            for (float t = 0f; t < 120f; t += 0.25f)
            {
                ChapelFeel.Drift(t, false, out var off, out var k);
                Assert.GreaterOrEqual((k - 1f) * 1920f * 0.5f + 1e-3f, Mathf.Abs(off.x), "t " + t);
                Assert.GreaterOrEqual((k - 1f) * 1080f * 0.5f + 1e-3f, Mathf.Abs(off.y), "t " + t);
            }
        }

        [Test]
        public void ReducedEffects_HoldTheChapelStill()
        {
            ChapelFeel.Drift(7.3f, true, out var off, out var k);
            Assert.AreEqual(Vector2.zero, off); Assert.AreEqual(1f, k);
            Assert.AreEqual(1f, ChapelFeel.Flicker(3.1f, 0.4f, true));
            Assert.AreEqual(1f, ChapelFeel.Breath(3.1f, true));
            Assert.IsFalse(ChapelFeel.Mote(3.1f, 2, true, out _), "no dust");
        }

        [Test]
        public void CandlesFlicker_SoftlyAndNeverOut()
        {
            float lo = 1f, hi = 0f;
            for (float t = 0f; t < 10f; t += 1f / 60f) { float f = ChapelFeel.Flicker(t, 1.3f, false); lo = Mathf.Min(lo, f); hi = Mathf.Max(hi, f); }
            Assert.GreaterOrEqual(lo, ChapelFeel.FlickerMin - 1e-4f, "a candle never goes out");
            Assert.LessOrEqual(hi, 1f + 1e-4f);
            Assert.Greater(hi - lo, 0.1f, "but it does move");
        }

        [Test]
        public void TheFlicker_IsNoStrobe()
        {
            // frame to frame at 60 fps it changes by under 5%: a soft flame, not a flashing light
            for (float t = 0f; t < 10f; t += 1f / 60f)
                Assert.Less(Mathf.Abs(ChapelFeel.Flicker(t + 1f / 60f, 0.7f, false) - ChapelFeel.Flicker(t, 0.7f, false)), 0.05f);
        }

        [Test]
        public void DustStaysInTheLampLight()
        {
            for (int i = 0; i < ChapelFeel.Motes; i++)
                for (float t = 0f; t < 60f; t += 0.5f)
                {
                    ChapelFeel.Mote(t, i, false, out var at);
                    Assert.GreaterOrEqual(at.x, ChapelFeel.MoteLeft - 12.01f); Assert.LessOrEqual(at.x, ChapelFeel.MoteLeft + ChapelFeel.MoteSpan + 12.01f);
                    Assert.GreaterOrEqual(at.y, ChapelFeel.MoteBottom); Assert.LessOrEqual(at.y, ChapelFeel.MoteBottom + ChapelFeel.MoteRise);
                    Assert.LessOrEqual(Mathf.Abs(at.x), 960f); Assert.LessOrEqual(Mathf.Abs(at.y), 540f);
                }
        }

        [Test]
        public void AStop_KeepsItsChapelScene_AndEveryPosterGetsUsed()
        {
            int n = ChapelFeel.Posters.Length;
            Assert.AreEqual(ChapelFeel.Pick(77, 1, n), ChapelFeel.Pick(77, 1, n), "the same stop, the same scene");
            Assert.AreEqual(-1, ChapelFeel.Pick(77, 1, 0), "no posters: the drawn chapel");
            var seen = new bool[n];
            for (int s = 0; s < 64; s++) { int at = ChapelFeel.Pick(s * 7919, s % 5, n); Assert.IsTrue(at >= 0 && at < n); seen[at] = true; }
            foreach (var b in seen) Assert.IsTrue(b, "every variant comes up");
        }
    }
}
