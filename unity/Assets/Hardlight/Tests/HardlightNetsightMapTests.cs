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
                NetsightArt.Blackout(), NetsightArt.Trace(), NetsightArt.Mark(), NetsightArt.Supply(), NetsightArt.Reticle(), NetsightArt.Compass(), NetsightArt.Splat() })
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
            foreach (Power p in new[] { Power.Blackout, Power.Trace, Power.Decoy, Power.Supply })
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
        public void ThePaperMapKeepsPaceWithTheCameraBlend()
        {
            Assert.LessOrEqual(NetsightScreen.OpenTime, NetsightBlend.OpenTime, "the paper is up when the camera is (kr0 2026-11-07: fast)");
            Assert.LessOrEqual(NetsightScreen.CloseTime, NetsightBlend.CloseTime, "and gone when the camera is back");
            Assert.Greater(NetsightScreen.OpenTime, 0f, "it still unfolds rather than pops");
            Assert.Less(NetsightScreen.CloseTime, NetsightScreen.OpenTime);
            Assert.Less(NetsightScreen.DeniedTime, 1f, "a refused cast flashes briefly and never blocks the next try");
        }
    
        // ---- the toggle (kr0, 2026-11-07: "netsight delayed when pressing tab ... on open it should have the cursor starting on top of mech")

        [Test]
        public void TheCursorStarts_OnTheLocalMech_ForPilotOne()
        {
            var r = new Raid(HlTune.Seed, 2, false); var m = r.Mechs[0];
            var c = NetsightBlend.CursorStart(r, 0);
            Assert.AreEqual(m.X, c.x, 1e-4f); Assert.AreEqual(m.Z, c.z, 1e-4f);
            Assert.AreEqual(NetsightBlend.CursorFloor(r, m.X, m.Z), c.y, 1e-4f, "on the map's surface over the mech");
        }

        [Test]
        public void TheCursorStarts_OnTheLocalMech_ForPilotTwo()
        {
            var r = new Raid(HlTune.Seed, 2, false); var m = r.Mechs[1];
            var c = NetsightBlend.CursorStart(r, 1);
            Assert.AreEqual(m.X, c.x, 1e-4f); Assert.AreEqual(m.Z, c.z, 1e-4f);
            Assert.AreNotEqual(new Vector2(r.Mechs[0].X, r.Mechs[0].Z), new Vector2(c.x, c.z), "pilot two's cursor is on pilot two, not pilot one");
        }

        [Test]
        public void TheBlend_ReachesTheOverviewWithin012s()
        {
            float b = 0; for (int i = 0; i < 12; i++) b = NetsightBlend.Step(b, true, 0.01f);
            Assert.AreEqual(1f, b, 1e-4f);
            Assert.Less(NetsightBlend.Step(0, true, 0.06f), 1f, "it is a blend, not a cut");
        }

        [Test]
        public void TheBlend_ReturnsToTheChaseWithin008s()
        {
            float b = 1; for (int i = 0; i < 8; i++) b = NetsightBlend.Step(b, false, 0.01f);
            Assert.AreEqual(0f, b, 1e-4f);
        }

        [Test]
        public void TheBlend_IgnoresTheTimeScale()
        {
            // the runner feeds it Time.unscaledDeltaTime: at time scale 0.05 a 60 Hz frame is still 1/60 s of blend
            float was = Time.timeScale;
            try
            {
                Time.timeScale = 0.05f;
                float b = 0; for (int i = 0; i < 8; i++) b = NetsightBlend.Step(b, true, 1f / 60f);
                Assert.AreEqual(1f, b, 1e-4f, "eight frames at 60 fps open it whatever the time scale");
            }
            finally { Time.timeScale = was; }
        }
    
        [Test]
        public void TheCursorStart_UsesTheSameHeightProbeAsAMouseMove()
        {
            // review 2026-11-07: under a deck the start used the street and the first nudge the deck top, so a cast changed target
            var r = new Raid(HlTune.Seed, 1, false); var lv = r.Level;
            float x = lv.DeckX + lv.DeckW / 2f + 0.5f, z = r.District.Grid.D / 2f + 0.5f;
            Assert.AreEqual(r.FloorAt(x, z, 1f, NetsightBlend.CursorProbe), NetsightBlend.CursorFloor(r, x, z), 1e-4f);
            var c = NetsightBlend.CursorStart(r, 0);
            Assert.AreEqual(NetsightBlend.CursorFloor(r, c.x, c.z), c.y, 1e-4f, "a zero mouse move keeps the cursor where it started");
        }
    }
}
