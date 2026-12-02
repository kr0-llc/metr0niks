using Metr0niks.MetroLab.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace Metr0niks.MetroLab.Tests
{
    // Ink pass 2 (view only): the look's defaults and that its shaders resolve. One rule per test.
    public class MetroInkLookTests
    {

        [Test]
        public void LineColour_IsTheInkBlack()
        {
            var go = new GameObject("t"); var look = go.AddComponent<MetroInkLook>(); look.injectPass = false;
            Assert.AreEqual("1B1A24", ColorUtility.ToHtmlStringRGB(look.lineColor));
            Object.DestroyImmediate(go);
        }

        [Test]
        public void Lines_AreThickNearAndOnePixelFar()
        {
            var go = new GameObject("t"); var look = go.AddComponent<MetroInkLook>(); look.injectPass = false;
            Assert.That(look.widthNear, Is.InRange(3f, 4.5f));
            Assert.AreEqual(1f, look.widthFar);
            Assert.Less(look.thinFrom, look.thinTo);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void Shaders_Resolve()
        {
            Assert.NotNull(Shader.Find("MetroLab/InkLit"));
            Assert.NotNull(Shader.Find("MetroLab/InkOutline"));
        }

        [Test]
        public void SomeWindowsAreLit_NotAll()
        {
            var go = new GameObject("t"); var look = go.AddComponent<MetroInkLook>(); look.injectPass = false;
            Assert.That(look.windowLit, Is.GreaterThan(0.1f).And.LessThan(0.8f));
            Object.DestroyImmediate(go);
        }
    }
}
