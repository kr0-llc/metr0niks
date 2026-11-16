using System;
using Metr0niks.Core;
using NUnit.Framework;

namespace Metr0niks.Core.Tests
{
    // DetMath (TDD-D36): platform-proof Sin, Cos and Atan2. One rule per test. The two pinned hashes come from
    // tests/core/detmath-table.mjs, a model of DetMath's float arithmetic: if a pin fails here while npm test passes,
    // this runtime rounds differently from IEEE single precision (or the model and the C# drifted apart).
    public class DetMathTests
    {
        const ulong GoldenBits = 0x2515E38B41ACBE89UL;
        const ulong FingerprintBits = 0x8836EFA01E90E6A8UL;
        const double Bound = 2e-6;
        const float Range = 64f * 3.14159265f;

        static int Bits(float v) => BitConverter.SingleToInt32Bits(v);

        static float[] Sweep()
        {
            var r = new SplitMix(20261116);
            var xs = new float[200000];
            for (int i = 0; i < xs.Length; i++) xs[i] = r.Range(-Range, Range);
            return xs;
        }

        [Test]
        public void SinCos_StayWithinTheBoundOfSystemMath_OverASeededSweep()
        {
            double es = 0, ec = 0;
            foreach (float x in Sweep())
            {
                es = Math.Max(es, Math.Abs(DetMath.Sin(x) - Math.Sin(x)));
                ec = Math.Max(ec, Math.Abs(DetMath.Cos(x) - Math.Cos(x)));
            }
            Assert.That(es, Is.LessThan(Bound), "sin");
            Assert.That(ec, Is.LessThan(Bound), "cos");
        }

        [Test]
        public void SinCos_StayWithinTheBoundOfSystemMath_OnADenseGrid()
        {
            double e = 0;
            for (int i = -400000; i <= 400000; i++)
            {
                float x = i * 0.0005f;                               // [-200, 200], every table cell many times
                e = Math.Max(e, Math.Abs(DetMath.Sin(x) - Math.Sin(x)));
                e = Math.Max(e, Math.Abs(DetMath.Cos(x) - Math.Cos(x)));
            }
            Assert.That(e, Is.LessThan(Bound));
        }

        [Test]
        public void SinCos_ExactAtZeroAndCloseAtQuarterTurns()
        {
            Assert.AreEqual(Bits(0f), Bits(DetMath.Sin(0f)));
            Assert.AreEqual(Bits(-0f), Bits(DetMath.Sin(-0f)), "Sin keeps -0, like Math.Sin");
            Assert.AreEqual(1f, DetMath.Cos(0f));
            Assert.AreEqual(1f, DetMath.Cos(-0f));
            for (int k = -128; k <= 128; k++)
            {
                float x = k * DetMath.HalfPi;
                Assert.That(Math.Abs(DetMath.Sin(x) - Math.Sin(x)), Is.LessThan(Bound), "sin k = " + k);
                Assert.That(Math.Abs(DetMath.Cos(x) - Math.Cos(x)), Is.LessThan(Bound), "cos k = " + k);
            }
            Assert.That(Math.Abs(DetMath.Sin(DetMath.Pi) - Math.Sin(DetMath.Pi)), Is.LessThan(Bound));
            Assert.That(Math.Abs(DetMath.Sin(-DetMath.Pi) - Math.Sin(-DetMath.Pi)), Is.LessThan(Bound));
            Assert.That(Math.Abs(DetMath.Cos(DetMath.Pi) + 1.0), Is.LessThan(Bound));
        }

        [Test]
        public void SinCos_NaNAndInfinitiesGiveZero_HugeStaysInRange()
        {
            Assert.AreEqual(0f, DetMath.Sin(float.NaN));
            Assert.AreEqual(0f, DetMath.Cos(float.NaN));
            Assert.AreEqual(0f, DetMath.Sin(float.PositiveInfinity));
            Assert.AreEqual(0f, DetMath.Sin(float.NegativeInfinity));
            Assert.AreEqual(0f, DetMath.Cos(float.PositiveInfinity));
            Assert.AreEqual(0f, DetMath.Cos(float.NegativeInfinity));
            foreach (float x in new[] { 16777216f, -16777216f, 1e20f, -1e20f, float.MaxValue, float.MinValue, 25000f })
            {
                float s = DetMath.Sin(x), c = DetMath.Cos(x);
                Assert.That(s, Is.InRange(-1f, 1f), "sin " + x);
                Assert.That(c, Is.InRange(-1f, 1f), "cos " + x);
                Assert.AreEqual(Bits(s), Bits(DetMath.Sin(x)), "same bits twice");
            }
            Assert.That(Math.Abs(DetMath.Sin(25000f) - Math.Sin(25000f)), Is.LessThan(Bound), "still accurate at 25,000");
        }

        [Test]
        public void SinIsOddAndCosEven_BitForBit()
        {
            foreach (float x in Sweep())
            {
                Assert.AreEqual(Bits(-DetMath.Sin(x)), Bits(DetMath.Sin(-x)));
                Assert.AreEqual(Bits(DetMath.Cos(x)), Bits(DetMath.Cos(-x)));
            }
        }

        [Test]
        public void SinCos_AreMonotonicInsideEachQuarterTurn()
        {
            for (int q = -8; q < 8; q++)
            {
                int m = ((q % 4) + 4) % 4;
                int sinDir = m == 0 || m == 3 ? 1 : -1;               // rising in quarters 0 and 3
                int cosDir = m >= 2 ? 1 : -1;                         // rising in quarters 2 and 3
                double lo = q * Math.PI / 2 + 1e-4, hi = (q + 1) * Math.PI / 2 - 1e-4;
                float ps = DetMath.Sin((float)lo), pc = DetMath.Cos((float)lo);
                for (int i = 1; i <= 20000; i++)
                {
                    float x = (float)(lo + (hi - lo) * i / 20000);
                    float s = DetMath.Sin(x), c = DetMath.Cos(x);
                    Assert.That((s - ps) * sinDir, Is.GreaterThanOrEqualTo(0f), "sin quarter " + q + " at " + x);
                    Assert.That((c - pc) * cosDir, Is.GreaterThanOrEqualTo(0f), "cos quarter " + q + " at " + x);
                    ps = s; pc = c;
                }
            }
        }

        [Test]
        public void SinSquaredPlusCosSquared_IsOne()
        {
            foreach (float x in Sweep())
            {
                double s = DetMath.Sin(x), c = DetMath.Cos(x);
                Assert.That(Math.Abs(s * s + c * c - 1.0), Is.LessThan(1e-5));
            }
        }

        [Test]
        public void Atan2_StaysWithinTheBoundOfSystemMath_InEveryQuadrant()
        {
            var r = new SplitMix(36);
            double e = 0;
            for (int i = 0; i < 200000; i++)
            {
                float y = r.Range(-100f, 100f), x = r.Range(-100f, 100f);
                e = Math.Max(e, Math.Abs(DetMath.Atan2(y, x) - Math.Atan2(y, x)));
            }
            for (int i = -2000; i <= 2000; i++)
            {
                double a = i * Math.PI / 2000;                        // every direction, at radii far apart
                foreach (double rad in new[] { 1e-3, 1.0, 4000.0 })
                {
                    float y = (float)(rad * Math.Sin(a)), x = (float)(rad * Math.Cos(a));
                    e = Math.Max(e, Math.Abs(DetMath.Atan2(y, x) - Math.Atan2(y, x)));
                }
            }
            Assert.That(e, Is.LessThan(Bound));
        }

        [Test]
        public void Atan2_AxesZerosAndSpecialValues()
        {
            Assert.AreEqual(0f, DetMath.Atan2(0f, 1f));
            Assert.AreEqual(DetMath.HalfPi, DetMath.Atan2(1f, 0f));
            Assert.AreEqual(DetMath.Pi, DetMath.Atan2(0f, -1f));
            Assert.AreEqual(-DetMath.HalfPi, DetMath.Atan2(-1f, 0f));
            Assert.AreEqual(DetMath.HalfPi, DetMath.Atan2(1f, -0f));
            // The four signed-zero results that differ from Math (documented on DetMath.Atan2 and in TDD-D36).
            Assert.AreEqual(Bits(0f), Bits(DetMath.Atan2(0f, 0f)), "(+0, +0) = +0 like Math");
            Assert.AreEqual(Bits(0f), Bits(DetMath.Atan2(0f, -0f)), "(+0, -0) = 0, Math gives pi");
            Assert.AreEqual(Bits(0f), Bits(DetMath.Atan2(-0f, -0f)), "(-0, -0) = 0, Math gives -pi");
            Assert.AreEqual(Bits(0f), Bits(DetMath.Atan2(-0f, 0f)), "(-0, +0) = +0, Math gives -0");
            Assert.AreEqual(DetMath.Pi, DetMath.Atan2(-0f, -1f), "(-0, x < 0) = +pi, Math gives -pi");
            Assert.AreEqual(Bits(-0f), Bits(DetMath.Atan2(-0f, 1f)), "(-0, x > 0) = -0 like Math");
            Assert.AreEqual(0f, DetMath.Atan2(float.NaN, 1f));
            Assert.AreEqual(0f, DetMath.Atan2(1f, float.NaN));
            float inf = float.PositiveInfinity;
            foreach (var (y, x) in new[] { (inf, inf), (-inf, inf), (inf, -inf), (-inf, -inf), (1f, inf), (1f, -inf), (inf, 1f), (-inf, -1f) })
                Assert.That(Math.Abs(DetMath.Atan2(y, x) - Math.Atan2(y, x)), Is.LessThan(Bound), y + ", " + x);
            Assert.That(Math.Abs(DetMath.Atan2(1f, 1f) - Math.PI / 4), Is.LessThan(Bound));
            Assert.That(DetMath.Atan2(1e-30f, -1f), Is.LessThanOrEqualTo(DetMath.Pi));
            Assert.That(DetMath.Atan2(-1e-30f, -1f), Is.GreaterThanOrEqualTo(-DetMath.Pi));
        }

        [Test]
        public void ToInt_ClampsAndMapsNaNToZero()
        {
            Assert.AreEqual(0, DetMath.ToInt(float.NaN));
            Assert.AreEqual(int.MaxValue, DetMath.ToInt(float.PositiveInfinity));
            Assert.AreEqual(int.MinValue, DetMath.ToInt(float.NegativeInfinity));
            Assert.AreEqual(int.MaxValue, DetMath.ToInt(3e9f));
            Assert.AreEqual(int.MinValue, DetMath.ToInt(-3e9f));
            Assert.AreEqual(3, DetMath.ToInt(3.7f));
            Assert.AreEqual(-3, DetMath.ToInt(-3.7f));
            Assert.AreEqual(0, DetMath.ToInt(-0.5f));
        }

        [Test]
        public void Sqrt_IsTheRoundedSquareRoot_AndZeroBelowZero()
        {
            var r = new SplitMix(5);
            for (int i = 0; i < 10000; i++)
            {
                float v = r.Range(0f, 10000f);
                Assert.AreEqual((float)Math.Sqrt(v), DetMath.Sqrt(v));
            }
            Assert.AreEqual(0f, DetMath.Sqrt(-1f));
            Assert.AreEqual(0f, DetMath.Sqrt(float.NaN));
        }

        // One hash over the table bits and a fixed 10,000-input sweep: any platform, compiler or code change fails it.
        // The pin is the model's (tests/core/detmath-table.mjs); re-pin only with that script, never from a Unity run.
        [Test]
        public void Golden_TableAndSweepBits()
        {
            var h = StateHasher.Start();
            for (int i = 0; i < DetMath.TableLength; i++) h.U(DetMath.SinTableBits(i));
            for (int k = 0; k < 10000; k++)
            {
                float x = (float)((k - 5000) * 0.0402123f);
                h.F(DetMath.Sin(x));
                h.F(DetMath.Cos(x));
                float ay = (float)((k * 7919 % 10007 - 5003) * 0.01f);
                float ax = (float)((k * 104729 % 10009 - 5004) * 0.01f);
                h.F(DetMath.Atan2(ay, ax));
            }
            Assert.AreEqual(GoldenBits, h.Value, "0x" + h.Value.ToString("X16"));
        }

        [Test]
        public void Fingerprint_IsPinnedAndStable()
        {
            Assert.AreEqual(DetMath.Fingerprint(), DetMath.Fingerprint());
            Assert.AreEqual(FingerprintBits, DetMath.Fingerprint(), "0x" + DetMath.Fingerprint().ToString("X16"));
        }

        [Test]
        public void Fingerprint_ProbeSeesTheRoundedProduct()
        {
            // 1 + 2^-12 squared is 1 + 2^-11 + 2^-24; single precision rounds the 2^-24 away (tie to even), a fused
            // multiply-add would keep it.
            float e = (float)(1 * 0.000244140625f);
            float a = (float)(1f + e);
            float p = (float)(a * a);
            float e2 = (float)(e + e);
            float c = -(float)(1f + e2);
            Assert.AreEqual(0f, (float)(p + c));
        }
    }
}
