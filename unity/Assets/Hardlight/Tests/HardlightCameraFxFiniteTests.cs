using Hardlight.Runtime.Feel;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // World-vanish guard (2026-11-16): slow frames must never push the FOV punch spring to Infinity or NaN.
    public class HardlightCameraFxFiniteTests
    {
        [TestCase(1f / 60f), TestCase(0.1f), TestCase(0.2f), TestCase(0.5f), TestCase(5f)]
        public void PunchSpring_StaysFiniteAndSettles(float dt)
        {
            float p = 6f, v = 0f;
            for (int i = 0; i < 2000; i++)
            {
                PunchSpring.Step(ref p, ref v, dt);
                Assert.IsFalse(float.IsNaN(p) || float.IsInfinity(p) || float.IsNaN(v) || float.IsInfinity(v));
                Assert.LessOrEqual(System.Math.Abs(p), PunchSpring.Limit);
            }
            Assert.Less(System.Math.Abs(p), 0.01f);
        }

        [Test]
        public void PunchSpring_ResetsANonFiniteState()
        {
            float p = float.NaN, v = float.PositiveInfinity;
            PunchSpring.Step(ref p, ref v, 0.016f);
            Assert.AreEqual(0f, p); Assert.AreEqual(0f, v);
        }
    }
}
