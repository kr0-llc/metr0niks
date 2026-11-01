using NUnit.Framework;
using UnityEngine;

namespace InkPoc.Tests
{
    public class InkPocTests
    {
        [Test]
        public void TimingRingMeetsTheCrosshairAtThePerfectMoment()
        {
            Assert.AreEqual(1f, MechPilot.RingScale(MechPilot.PerfectAt), 1e-4f);
            Assert.Greater(MechPilot.RingScale(0f), 1.5f);
            Assert.Less(MechPilot.RingScale(MechPilot.ChargeFull), 0.5f);
        }

        [Test]
        public void PerfectWindowIsNarrowAndCentred()
        {
            Assert.IsTrue(MechPilot.IsPerfect(MechPilot.PerfectAt));
            Assert.IsTrue(MechPilot.IsPerfect(MechPilot.PerfectAt + MechPilot.PerfectWindow * 0.9f));
            Assert.IsFalse(MechPilot.IsPerfect(MechPilot.PerfectAt + MechPilot.PerfectWindow * 1.5f));
            Assert.IsFalse(MechPilot.IsPerfect(0.1f));
        }

        [Test]
        public void LegsSwingOppositeAndStandStillAtIdle()
        {
            for (float ph = 0; ph < 6.3f; ph += 0.5f)
            {
                var l = Breaker.LegPose(ph, 1f);
                var r = Breaker.LegPose(ph + Mathf.PI, 1f);
                Assert.AreEqual(-l.x, r.x, 1e-3f);
                Assert.GreaterOrEqual(l.y, 0f, "knees never bend backwards");
                Assert.AreEqual(Vector2.zero, Breaker.LegPose(ph, 0f));
            }
        }

        [Test]
        public void RaySphereHitsInFrontOnly()
        {
            var ray = new Ray(Vector3.zero, Vector3.forward);
            Assert.IsTrue(MechPilot.RaySphere(ray, new Vector3(0, 0, 10), 1f, out float d));
            Assert.AreEqual(9f, d, 1e-3f);
            Assert.IsFalse(MechPilot.RaySphere(ray, new Vector3(0, 0, -10), 1f, out _));
            Assert.IsFalse(MechPilot.RaySphere(ray, new Vector3(3, 0, 10), 1f, out _));
        }
    }
}
