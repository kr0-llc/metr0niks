using Hardlight.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // The brand strings and the shared primitive meshes: kr0 and Metr0niks keep their pink 0, and a view that asks for a cube twice gets one mesh.
    public class HardlightBrandTests
    {
        [Test] public void CrewPink_IsFf4f9a()
        {
            Assert.AreEqual("#ff4f9a", Brand.PinkHex);
            Assert.AreEqual("FF4F9A", ColorUtility.ToHtmlStringRGB(Brand.Pink));
            Assert.AreEqual(Hardlight.InkKit.Ink.Pink, Brand.Pink);
        }

        [Test] public void Wordmark_HasAPinkZero()
        {
            Assert.AreEqual("Metr<color=#ff4f9a>0</color>niks", Brand.Wordmark());
            Assert.AreEqual("<color=#ff4f9a>", Brand.PinkTag);
        }

        [Test] public void PrimitiveMeshes_ReturnTheSameInstanceTwice()
        {
            foreach (var t in new[] { PrimitiveType.Cube, PrimitiveType.Sphere, PrimitiveType.Cylinder, PrimitiveType.Quad })
            {
                var a = PrimitiveMeshes.Get(t);
                Assert.IsNotNull(a, t.ToString());
                Assert.AreSame(a, PrimitiveMeshes.Get(t), t.ToString());
            }
            Assert.AreNotSame(PrimitiveMeshes.Get(PrimitiveType.Cube), PrimitiveMeshes.Get(PrimitiveType.Sphere));
        }

        [Test] public void GroundQuad_IsOneSharedFlatSquare()
        {
            var q = PrimitiveMeshes.GroundQuad();
            Assert.AreSame(q, PrimitiveMeshes.GroundQuad());
            Assert.AreEqual(4, q.vertexCount);
            Assert.AreEqual(6, q.triangles.Length);
            Assert.AreEqual(0f, q.bounds.size.y, 1e-6f);
            Assert.AreEqual(1f, q.bounds.size.x, 1e-6f);
            Assert.AreEqual(1f, q.bounds.size.z, 1e-6f);
        }
    }
}
