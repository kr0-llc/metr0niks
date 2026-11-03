using Hardlight.Runtime;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // The Netsight paper map (the juicer's pass): one rule per test. Views only; nothing here reads or writes the sim.
    public class HardlightNetsightMapTests
    {
        [Test]
        public void EveryPictogramIsDrawn()
        {
            foreach (var s in new[] { NetsightArt.Mech(), NetsightArt.MechHolo(), NetsightArt.Drone(), NetsightArt.Walker(), NetsightArt.Crown(), NetsightArt.Crate(), NetsightArt.Pillar(),
                NetsightArt.Blackout(), NetsightArt.Ping(), NetsightArt.Mark(), NetsightArt.Supply(), NetsightArt.Reticle(), NetsightArt.Compass(), NetsightArt.Splat() })
            { Assert.IsNotNull(s); Assert.Greater(s.texture.width, 0); }
        }

        [Test]
        public void ThePictogramIsInkedAroundAWhiteFill()
        {
            var tex = NetsightArt.Crate().texture;
            var edge = tex.GetPixel(tex.width / 2, (int)(tex.height * 0.5f * (1f - 0.52f) - 2));   // just outside the box's bottom edge: the ink outline
            var mid = tex.GetPixel(tex.width / 2 + 10, tex.height / 2 + 8);                          // inside the box, off the cross: the white fill
            Assert.Greater(mid.r, 0.9f, "fill is white so the Image tint shows");
            Assert.Less(edge.a > 0.5f ? edge.r : 0f, 0.3f, "the outline is dark ink");
        }

        [Test]
        public void EveryPowerHasAPictogramAColourAndAVerb()
        {
            foreach (Power p in new[] { Power.Blackout, Power.StructuralMark, Power.Ping, Power.Decoy, Power.Supply })
            {
                Assert.IsNotNull(NetsightArt.Of(p)); Assert.IsNotEmpty(NetsightView.Verb(p)); Assert.IsNotEmpty(NetsightView.Name(p));
                Assert.AreNotEqual(Color.clear, NetsightView.ColourOf(p)); Assert.AreNotEqual(Color.clear, HlHud.CardTint(p));
            }
        }

        [Test]
        public void ADashRingNeverExceedsItsDashCap()
        {
            var go = new GameObject("dash test");
            try
            {
                var d = new NetsightDash(go.transform, new Material(Shader.Find("Hidden/InternalErrorShader") ?? Shader.Find("Sprites/Default")), "ring");
                d.Ring(Vector3.zero, 500f, 0.5f, 0.2f, 0.1f, 0f);
                var mesh = d.Go.GetComponent<MeshFilter>().sharedMesh;
                Assert.LessOrEqual(mesh.vertexCount, NetsightDash.MaxDashes * 4);
                Assert.Greater(mesh.vertexCount, 0);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void ADashLineHasGaps()
        {
            var go = new GameObject("dash test");
            try
            {
                var d = new NetsightDash(go.transform, new Material(Shader.Find("Sprites/Default")), "line");
                d.Line(Vector3.zero, new Vector3(30, 0, 0), 0.4f, 2f, 2f, 0f);
                var mesh = d.Go.GetComponent<MeshFilter>().sharedMesh;
                Assert.Greater(mesh.vertexCount, 8, "several dashes");
                Assert.Less(mesh.vertexCount / 4, 30f / 2f, "fewer dashes than a solid line cut every 2 m: there are gaps");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void TheMapOpensInAboutAThirdOfASecondAndClosesFaster()
        {
            Assert.That(NetsightScreen.OpenTime, Is.InRange(0.15f, 0.4f));
            Assert.Less(NetsightScreen.CloseTime, NetsightScreen.OpenTime);
            Assert.Less(NetsightScreen.DeniedTime, 1f, "a refused cast flashes briefly and never blocks the next try");
        }
    }
}
