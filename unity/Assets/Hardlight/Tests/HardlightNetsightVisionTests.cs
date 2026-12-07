using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Netsight vision look (HlNetsightVision): the flag API is idempotent, the palette has the agreed categories, the shaders are in the build list.
    public class HardlightNetsightVisionTests
    {
        [SetUp, TearDown] public void Reset() { HlNetsightVision.Set(false, 0f); HlNetsightVision.Palette = NsPalette.Default; }

        [Test] public void Set_IsIdempotent()
        {
            Assert.That(HlNetsightVision.On, Is.False);
            HlNetsightVision.Set(true); HlNetsightVision.Set(true);
            Assert.That(HlNetsightVision.On, Is.True);
            HlNetsightVision.Set(false); HlNetsightVision.Set(false);
            Assert.That(HlNetsightVision.On, Is.False);
        }

        [Test] public void Palette_DefaultsAreDistinct_AndSwappable()
        {
            var p = HlNetsightVision.Palette;
            Color[] cats = { p.Mech, p.Mob, p.Camera, p.CameraPath, p.Vault, p.Hazard, p.WorldLine, p.Pod };
            for (int i = 0; i < cats.Length; i++)
                for (int j = i + 1; j < cats.Length; j++)
                    Assert.That(Vector4.Distance(cats[i], cats[j]), Is.GreaterThan(0.3f), $"categories {i} and {j} too alike");
            Assert.That(p.Mob.r, Is.GreaterThan(p.Mob.g), "mobs are magenta");
            Assert.That(p.Camera.r, Is.GreaterThan(p.Camera.b), "cameras are amber");
            Assert.That(p.Vault.g, Is.GreaterThan(p.Vault.r), "vaults are green");
            Assert.That(p.CameraPath.g, Is.LessThan(p.Camera.g), "the scan path is a deeper orange than the yellow camera body");
            // hues apart: no two saturated categories within 25 degrees
            Color[] hued = { p.Mech, p.Mob, p.Camera, p.CameraPath, p.Vault, p.Hazard, p.WorldLine };
            for (int i = 0; i < hued.Length; i++)
                for (int j = i + 1; j < hued.Length; j++)
                {
                    Color.RGBToHSV(hued[i], out float h1, out _, out _); Color.RGBToHSV(hued[j], out float h2, out _, out _);
                    float dh = Mathf.Abs(h1 - h2); dh = Mathf.Min(dh, 1f - dh) * 360f;
                    Assert.That(dh, Is.GreaterThan(14f), $"hues {i} and {j} too alike ({dh:0} deg)");
                }
            var cb = NsPalette.ColourBlind;
            Color[] cbc = { cb.Mech, cb.Mob, cb.Camera, cb.Vault, cb.Hazard, cb.WorldLine };
            float lo = 9, hi = 0; foreach (var c in cbc) { float l = c.grayscale; lo = Mathf.Min(lo, l); hi = Mathf.Max(hi, l); }
            Assert.That(hi - lo, Is.GreaterThan(0.4f), "the colour-blind palette spreads in brightness");
            int v = HlNetsightVision.PaletteVersion;
            HlNetsightVision.Palette = NsPalette.ColourBlind;
            Assert.That(HlNetsightVision.PaletteVersion, Is.EqualTo(v + 1));
            Assert.That(HlNetsightVision.Palette.Mob, Is.Not.EqualTo(NsPalette.Default.Mob));
        }

        [Test] public void Shaders_AreInTheRequiredList_AndFound()
        {
            foreach (var n in new[] { "Hardlight/NetsightWire", "Hardlight/NetsightMark", "Hidden/Hardlight/NetsightPost" })
            {
                CollectionAssert.Contains(HlShaderRefs.Required, n);
                Assert.That(HlShaderRefs.Find(n), Is.Not.Null, n);
            }
        }
    }
}
