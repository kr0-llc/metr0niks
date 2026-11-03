using Hardlight.Runtime;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // The camera views (kr0, 2026-11-02): one rule per test. The views only move the lens; the aim ray is cast from the camera (HlInput.Aim),
    // so the sim input never depends on which view is on.
    public class HardlightCameraViewTests
    {
        const float D = 21f, Min = 10f, H = 9.5f, S = 4.2f, F = 58f;
        static ViewParams V(CameraView v) => CameraViews.For(v, D, Min, H, S, F);

        [Test]
        public void Chase_IsTodaysCamera()
        {
            var p = V(CameraView.Chase);
            Assert.AreEqual(D, p.Distance); Assert.AreEqual(H, p.Height); Assert.AreEqual(S, p.Shoulder); Assert.AreEqual(F, p.Fov); Assert.AreEqual(Min, p.MinDistance);
        }

        [Test]
        public void FarChase_IsThirtyPercentFartherAndFourMetresHigher()
        {
            var p = V(CameraView.FarChase);
            Assert.AreEqual(D * 1.3f, p.Distance, 1e-4f); Assert.AreEqual(H + 4f, p.Height, 1e-4f); Assert.AreEqual(S, p.Shoulder);
        }

        [Test]
        public void Shoulder_IsCloserAndOffsetFurtherRight()
        {
            var p = V(CameraView.Shoulder);
            Assert.Less(p.Distance, D); Assert.Greater(p.Shoulder, S); Assert.Less(p.MinDistance, Min);
        }

        [Test]
        public void TopDown_LooksDownAndSitsOnTheMech()
        {
            var p = V(CameraView.TopDown);
            Assert.GreaterOrEqual(p.PitchMin, 40f); Assert.AreEqual(0f, p.Shoulder); Assert.Greater(p.Distance, D);
            Assert.AreEqual(CameraViews.PitchLo, V(CameraView.Chase).PitchMin, "the other views keep the free pitch range");
        }

        [Test]
        public void TheSetting_IsSavedAsHlCamera_AndClamped()
        {
            Assert.AreEqual("hl.camera", CameraViews.Key);
            var was = PlayerPrefs.GetInt(CameraViews.Key, -1);
            try
            {
                CameraViews.Save(2); Assert.AreEqual(2, CameraViews.Load());
                CameraViews.Save(99); Assert.AreEqual(CameraViews.Names.Length - 1, CameraViews.Load());
                CameraViews.Save(-5); Assert.AreEqual(0, CameraViews.Load());
            }
            finally { if (was < 0) PlayerPrefs.DeleteKey(CameraViews.Key); else PlayerPrefs.SetInt(CameraViews.Key, was); }
        }

        [Test]
        public void TheHandCard_ShowsKeyNameCostAndReady()
        {
            var ready = HlHud.HandText(2, Power.Ping, true); var short_ = HlHud.HandText(2, Power.Ping, false);
            StringAssert.Contains("2", ready); StringAssert.Contains("PING", ready); StringAssert.Contains("20", ready); StringAssert.Contains("READY", ready);
            StringAssert.DoesNotContain("READY", short_);
        }
    }
}
