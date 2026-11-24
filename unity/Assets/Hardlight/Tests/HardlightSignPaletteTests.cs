using Hardlight.Runtime.Dressing;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Undercity look swarm S1 (kr0 2026-11-23): pink and cyan are the Krew's only; shop, stall and blade signs are sodium amber, orange, warm white
    // and red. No lime, no violet.
    public class HardlightSignPaletteTests
    {
        static bool InPalette(Color c)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            return s < 0.25f || h * 360f <= 50f || h * 360f >= 350f;   // warm white, or red to amber
        }

        [Test]
        public void ShopGlow_CyanLilacPinkAndLimeLeaveTheKitGlowInThePalette()
        {
            var cases = new[] { new Color(0.1f, 0.9f, 1f), new Color(0.7f, 0.4f, 1f), new Color(1f, 0.2f, 0.55f), new Color(0.7f, 0.95f, 0.1f) };
            for (int x = 0; x < 40; x++)
                foreach (var c in cases)
                    Assert.IsTrue(InPalette(UndercityKitView.ShopGlow(c, new Vector3(x * 3.1f, 10f, x * 1.7f)).gamma), $"{c} at {x}");
        }

        [Test]
        public void ShopGlow_AmberRedAndWhiteStayAndBrightnessIsKept()
        {
            var amber = new Color(1f, 0.69f, 0.23f); var white = new Color(1f, 0.94f, 0.82f);
            Assert.AreEqual(amber, UndercityKitView.ShopGlow(amber, Vector3.one)); Assert.AreEqual(white, UndercityKitView.ShopGlow(white, Vector3.one));
            var o = UndercityKitView.ShopGlow(new Color(0f, 1.8f, 2f), Vector3.zero);
            Assert.AreEqual(2f, Mathf.Max(o.r, Mathf.Max(o.g, o.b)), 1e-4f);
        }

        [Test]
        public void ShopSignColours_NoCyanLimeOrVioletOnAShop()
        {
            foreach (var role in new[] { UcColour.Food, UcColour.Repair, UcColour.Salvage, UcColour.Bar, UcColour.BarWhite, UcColour.Warm })
                Assert.IsTrue(InPalette(UndercityPlan.ColourOf(role)), role.ToString());
        }
    }
}
