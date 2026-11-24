using Hardlight.Gen;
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

        // The sweep the sample cases missed: every glow face of every kit building on the map, through the recolour DrawKit uses.
        [Test]
        public void KitGlow_EveryFaceOfEveryKitLotIsInThePaletteOnceRecoloured()
        {
            var lv = RaidGen.Generate(1, 1); var seen = new System.Collections.Generic.HashSet<string>(); int faces = 0;
            foreach (var l in lv.Under.Lots)
            {
                var sh = UndercityKitView.ShapeOf(l); if (sh == null) continue;
                var m = UndercityKitView.MeshNamed(sh.Mesh); if (m == null) continue;
                bool civic = UndercityKitView.IsCivic(l);
                var k = UndercityHousingView.Data(m);
                for (int t = 0; t < k.T.Length; t += 3)
                {
                    if (!k.Glow[t / 3]) continue;
                    for (int v = 0; v < 3; v++)
                    {
                        var c = UndercityKitView.GlowOf(civic, UndercityKitView.Colour(k.C[k.T[t + v]]), new Vector3(l.KX + k.V[k.T[t]].x, k.V[k.T[t]].y, l.KZ + k.V[k.T[t]].z));
                        Assert.IsTrue(InPalette(c.gamma), $"{sh.Mesh} (civic {civic}) glow {c.gamma}");
                        faces++;
                    }
                }
            }
            Assert.Greater(faces, 1000, "the sweep saw the glow faces");
        }

        // The lit window accents live in the shader and the shader is every district's: the warm pair is gated on the Undercity materials' own float
        // (_KitGround: DistrictView and the kit set it only there), and the original pink, cyan and violet constants stay exactly for the Foundry, the Convoy and the Strike.
        [Test]
        public void WindowShader_WarmAccentsAreGatedOnTheUndercityAndTheOriginalsStay()
        {
            var src = System.IO.File.ReadAllText("Assets/Hardlight/Shaders/HlInkLit.shader");
            StringAssert.Contains("plain = plain || _KitGround > 0.001;", src);
            StringAssert.Contains("_KitGround > 0.001 ? float3(1.0, 0.95, 0.85) : float3(1.0, 0.31, 0.6)", src);
            StringAssert.Contains("_KitGround > 0.001 ? float3(1.0, 0.62, 0.25) : float3(0.27, 0.88, 1.0)", src);
            StringAssert.Contains("float3 violet = float3(0.5776, 0.0742, 1.0000), cyan = float3(0.0395, 0.7529, 1.0000);", src);
        }
    }
}
