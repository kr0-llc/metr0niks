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

        // kr0 2026-11-11: "tabbing in and out of netsight should feel faster and more like an overlay" (was 0.12 s in, 0.08 s out)
        [Test]
        public void TheBlend_ReachesTheOverviewWithin006s()
        {
            float b = 0; for (int i = 0; i < 6; i++) b = NetsightBlend.Step(b, true, 0.01f);
            Assert.AreEqual(1f, b, 1e-4f);
            Assert.Less(NetsightBlend.Step(0, true, 0.03f), 1f, "the frame still settles over a few frames");
        }

        [Test]
        public void TheBlend_ReturnsToTheChaseWithin004s()
        {
            float b = 1; for (int i = 0; i < 4; i++) b = NetsightBlend.Step(b, false, 0.01f);
            Assert.AreEqual(0f, b, 1e-4f);
        }

        // ---- the jerk (kr0 2026-11-11: "there's some jerkiness"): a 230 m camera flight in a few frames, the overview's lens leaking into
        // the chase, the street HUD a tick behind the map, and the map's pieces built on the first open

        static void WithCamera(System.Action<ChaseCamera, Camera> body)
        {
            var go = new GameObject("net cam test"); var camGo = new GameObject("cam test cam");
            try { var cam = camGo.AddComponent<Camera>(); var cc = go.AddComponent<ChaseCamera>(); cc.Cam = cam; body(cc, cam); }
            finally { Object.DestroyImmediate(go); Object.DestroyImmediate(camGo); }
        }

        [Test]
        public void TheCamera_CutsToTheOverview_OnTheFirstFrameOfTheOpen()
        {
            WithCamera((cc, cam) =>
            {
                var feet = new Vector3(100, 0, 100);
                cc.Follow(feet, null, 0.016f);
                cc.Netsight = NetsightBlend.Step(0, true, 1f / 60f); cc.Follow(feet, null, 0.016f);
                Assert.Greater(cam.transform.position.y - feet.y, 150f, "already up at the overview, not partway through a flight");
                Assert.AreEqual(58f, cam.transform.eulerAngles.x, 0.01f, "looking down at the map");
            });
        }

        [Test]
        public void TheCamera_CutsBackToTheChase_OnTheFirstFrameOfTheClose()
        {
            WithCamera((cc, cam) =>
            {
                var feet = new Vector3(100, 0, 100);
                cc.Follow(feet, null, 0.016f); var chase = cam.transform.position;
                cc.Netsight = 1f; cc.Follow(feet, null, 0.016f);
                cc.Netsight = NetsightBlend.Step(1f, false, 1f / 60f); cc.Follow(feet, null, 0.016f);
                Assert.Greater(cc.Netsight, 0f, "the paper is still fading out");
                Assert.AreEqual(chase.y, cam.transform.position.y, 0.5f, "but the camera is back behind the mech");
            });
        }

        [Test]
        public void TheOverviewLens_NeverLeaksIntoTheChase()
        {
            WithCamera((cc, cam) =>
            {
                var feet = new Vector3(100, 0, 100);
                cc.Follow(feet, null, 0.016f); float chaseFov = cam.fieldOfView;
                cc.Netsight = 1f; for (int i = 0; i < 30; i++) cc.Follow(feet, null, 0.016f);
                Assert.AreEqual(ChaseCamera.NetFov, cam.fieldOfView, 1e-3f, "the overview's lens while open");
                Assert.AreEqual(chaseFov, cc.ChaseFov, 1e-3f, "the chase lens is untouched while the map is open");
                cc.Netsight = 0f; cc.Follow(feet, null, 0.016f);
                Assert.AreEqual(chaseFov, cam.fieldOfView, 1e-3f, "the first frame back has the chase's own lens (it used to zoom out from 34 over a second)");
            });
        }

        [Test]
        public void TheMapScreen_IsBuiltAtLoad_AndAnOpenOnlySwitchesItsCanvas()
        {
            var host = new GameObject("net screen test");
            try
            {
                var s = NetsightScreen.Create(host.transform, null, null);
                Assert.GreaterOrEqual(s.WarmedMarkers, NetsightScreen.WarmCrew + NetsightScreen.WarmFoes + NetsightScreen.WarmPods, "markers made at load, not on the first open");
                Assert.IsFalse(s.CanvasOn, "closed: the canvas is off");
                int children = host.GetComponentsInChildren<Transform>(true).Length;
                s.SetOpen(true, true);
                Assert.IsTrue(s.CanvasOn);
                Assert.AreEqual(children, host.GetComponentsInChildren<Transform>(true).Length, "opening builds nothing");
                s.SetOpen(false, true);
                Assert.IsFalse(s.CanvasOn);
            }
            finally { Object.DestroyImmediate(host); }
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
