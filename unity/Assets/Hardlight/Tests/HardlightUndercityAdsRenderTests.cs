using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Round 4 (ads, kr0 report ee21e71c): the screens must sit in the depth prepass (queue at most 2500) so the ink outline stops drawing the walls behind a
    // mast screen across its picture; the commerce atlas remap keeps mips, filter, wrap and colour space of its source.
    public class HardlightUndercityAdsRenderTests
    {
        [Test]
        public void ScreenQueue_IsInsideThePrepassRange_AndAfterTheOpaqueQueue()
        {
            Assert.That(UndercityLandmark.ScreenQueue, Is.LessThanOrEqualTo(2500), "URP's depth and depth-normals prepasses draw queues up to 2500 only");
            Assert.That(UndercityLandmark.ScreenQueue, Is.GreaterThan(2000), "after queue 2000 opaques, so a farther wall never paints over a screen that does not write depth in its main pass");
        }

        [Test]
        public void ScreenMaterial_UsesTheScreenQueue()
        {
            var refs = BoardRefs.Load();
            if (refs == null || refs.commerce == null) Assert.Ignore("no board refs in this run");
            var m = UndercityLandmark.ScreenMaterial(refs);
            if (m == null) Assert.Ignore("no Screen shader in this run");
            Assert.AreEqual(UndercityLandmark.ScreenQueue, m.renderQueue);
            Object.DestroyImmediate(m);
        }

        [Test]
        public void UndercityRemap_KeepsMipsFilterWrapAndColourSpaceOfItsSource()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) Assert.Ignore("no GPU");
            var src = new Texture2D(64, 32, TextureFormat.RGBA32, true, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, anisoLevel = 4 };
            src.SetPixels32(new Color32[64 * 32]); src.Apply(true, false);
            var o = BoardRefs.UndercityRemap(src);
            Assert.That(o, Is.Not.Null.And.Not.SameAs(src));
            Assert.AreEqual(src.mipmapCount, o.mipmapCount, "mips kept");
            Assert.AreEqual(src.filterMode, o.filterMode); Assert.AreEqual(src.wrapMode, o.wrapMode); Assert.AreEqual(src.anisoLevel, o.anisoLevel);
            Assert.AreEqual(src.width, o.width); Assert.AreEqual(src.height, o.height);
            Assert.That(o.isDataSRGB, Is.EqualTo(src.isDataSRGB), "colour space kept");
            Object.DestroyImmediate(src);
        }
    }
}
