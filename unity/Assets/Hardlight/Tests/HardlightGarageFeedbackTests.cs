using System.Linq;
using Hardlight.Runtime;
using Hardlight.Runtime.Garage;
using Hardlight.Runtime.Ui;
using Hardlight.Web;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Hardlight.Tests
{
    // Garage follow-ups from kr0's 2026-11-22 player feedback (feedback/human/web/2026-11-22-triage.md: B2, V1, U1, U2, I2). Views only;
    // one rule per test.
    public class HardlightGarageFeedbackTests
    {
        HlGame g;
        [SetUp] public void Make() { g = new GameObject("game").AddComponent<HlGame>(); g.Campaign = new Campaign(CampaignSave.NewCampaign(7)); }
        [TearDown] public void Drop() { Object.DestroyImmediate(g.gameObject); }

        // ---- B2: the web garage had no background (the plate's built-in shader was stripped from the player)

        [Test]
        public void TheBayPlate_DrawsWithAShaderTheBuildKeeps()
        {
            Assert.That(HlShaderRefs.Required, Does.Contain(GarageBayPlate.CardShader));
            Assert.That(HlShaderRefs.Missing(), Is.Empty, "Resources/HlShaderRefs.asset holds it, so the player build has it");
            Assert.IsNotNull(HlShaderRefs.Find(GarageBayPlate.CardShader));
        }

        [Test]
        public void TheBayPlate_UsesNoBuiltInUnlitShader()
        {
            var cam = new GameObject("cam").AddComponent<Camera>();
            try
            {
                Assert.IsTrue(GarageBayPlate.Set(true, cam, null, null));
                foreach (var r in GarageBayPlate.Current.Quad.GetComponentsInChildren<Renderer>(true))
                    Assert.That(r.sharedMaterial.shader.name, Does.StartWith("Hardlight/"), r.name + ": a shader in HlShaderRefs, never Unlit/*");
            }
            finally { GarageBayPlate.Set(false, cam, null, null); if (GarageBayPlate.Current != null) Object.DestroyImmediate(GarageBayPlate.Current.gameObject); Object.DestroyImmediate(cam.gameObject); }
        }

        // ---- f112ddaa (kr0 2026-11-23, "what is this bubble thing"): the depth card had a see-through hole round the district's hidden mech

        [Test]
        public void TheBayPlateDepthCard_NeverFadesOut_SoNoBubbleOpensInTheBay()
        {
            var cam = new GameObject("cam").AddComponent<Camera>();
            try
            {
                GarageBayPlate.Set(true, cam, null, null);
                var back = GarageBayPlate.Current.Quad.Cast<Transform>().FirstOrDefault(t => t.name == "bay plate depth");
                Assert.IsNotNull(back, "the depth card is there");
                var m = back.GetComponent<Renderer>().sharedMaterial;
                Assert.IsTrue(m.HasProperty("_SeeThrough"));
                Assert.AreEqual(0f, m.GetFloat("_SeeThrough"), "an actor-style wall: InkLit never clips it round the mech");
            }
            finally { GarageBayPlate.Set(false, cam, null, null); if (GarageBayPlate.Current != null) Object.DestroyImmediate(GarageBayPlate.Current.gameObject); Object.DestroyImmediate(cam.gameObject); }
        }

        // ---- I2: kr0 as graffiti on the bay, not a tag on the pad

        [Test]
        public void TheKr0Graffiti_IsOnThePlate_AndThePadTagIsGone()
        {
            var cam = new GameObject("cam").AddComponent<Camera>();
            try
            {
                GarageBayPlate.Set(true, cam, null, null);
                var gr = GarageBayPlate.Current.Graffiti;
                Assert.IsNotNull(gr, "the decal loaded");
                Assert.AreSame(GarageBayPlate.Current.Quad, gr.parent, "painted on the plate: it moves and crops with it");
                Assert.AreEqual(GarageBayPlate.GraffitiU - 0.5f, gr.localPosition.x, 1e-4f);
                Assert.AreEqual(GarageBayPlate.GraffitiV - 0.5f, gr.localPosition.y, 1e-4f);
                Assert.Less(gr.localPosition.z, 0f, "in front of the plate");
                Assert.IsNull(cam.transform.Cast<Transform>().FirstOrDefault(t => t.name == "kr0 tag"), "the pad's kr0 tag is dropped (I2 replaces it)");
            }
            finally { GarageBayPlate.Set(false, cam, null, null); if (GarageBayPlate.Current != null) Object.DestroyImmediate(GarageBayPlate.Current.gameObject); Object.DestroyImmediate(cam.gameObject); }
        }

        [Test]
        public void TheKr0Graffiti_StaysOnScreen_At16x9And21x9()
        {
            float pa = 2752f / 1536f;
            foreach (float aspect in new[] { 16f / 9f, 16f / 10f, 21f / 9f })
            {
                GarageBayPlate.Layout(46f, aspect, pa, 1f, out var size, out var off);
                float h = 2f * Mathf.Tan(23f * Mathf.Deg2Rad), w = h * aspect;
                float gx = off.x + (GarageBayPlate.GraffitiU - 0.5f) * size.x, gy = off.y + (GarageBayPlate.GraffitiV - 0.5f) * size.y;
                Assert.Less(Mathf.Abs(gx), w / 2f, aspect + ": across");
                float halfW = GarageBayPlate.GraffitiW * size.x / 2f, halfH = GarageBayPlate.GraffitiW * pa * 0.25f * size.y;
                Assert.Less(Mathf.Abs(gy) + halfH, h / 2f, aspect + ": its top under the screen's top edge");
                float px = 540f / (h / 2f);   // camera units at d = 1 to the 1080-tall UI canvas
                Assert.Greater((gx - halfW) * px, GarageScreen.RailX + GarageScreen.RailW / 2f + 10f, aspect + ": clear of the slot and FRAME column");
                Assert.Less((gx + halfW) * px, GarageScreen.ColX - GarageScreen.ColW / 2f, aspect + ": clear of the data column");
            }
        }

        // ---- U1: the bar at the top centre is gone; the space is the announcement line

        [Test]
        public void TheTopCentre_HasNoStateMark_AndHoldsTheAnnouncementLine()
        {
            var s = GarageScreen.Create(g); s.Show(true); s.Refresh();
            Assert.IsNull(s.Terminal.Find("StateMark"), "kr0: just remove it");
            var hp = s.HintPanel;
            Assert.AreEqual(GarageScreen.HintX, hp.anchoredPosition.x, 0.5f); Assert.Less(Mathf.Abs(GarageScreen.HintX), 60f, "top centre");
            Assert.AreEqual(GarageScreen.TopY, hp.anchoredPosition.y, 0.5f);
            Assert.LessOrEqual(hp.anchoredPosition.y + hp.sizeDelta.y / 2, 540f - GarageScreen.Bezel, "under the bezel");
            float feedsLeft = GarageScreen.ColX + GarageScreen.ColW / 2 - 3f * GarageScreen.FeedW - 2f * GarageScreen.FeedGap;
            Assert.Less(hp.anchoredPosition.x + hp.sizeDelta.x / 2, feedsLeft, "clear of the crew feeds");
            Assert.IsFalse(s.HintUp, "feedback e7c09bdd: no first-visit tip bar, ever");
        }

        [Test]
        public void TheSlotNudge_NeverMovesTheViewUpOrDown()   // feedback 4d4d1b25
        {
            var n = Hardlight.Runtime.Garage.GarageMech.LevelNudge(new Vector3(0.4f, 1.2f, -0.3f));
            Assert.AreEqual(0f, n.y); Assert.AreEqual(0.4f, n.x, 1e-4f); Assert.AreEqual(-0.3f, n.z, 1e-4f);
        }

        [Test]
        public void ADraftTag_IsNeverShown()   // feedback 9366bb2a
        {
            Assert.AreEqual("So you're Spooky's new pilot.", Hardlight.Runtime.Ui.Transmission.StripDraft("[Draft] So you're Spooky's new pilot."));
            Assert.AreEqual("Plain line.", Hardlight.Runtime.Ui.Transmission.StripDraft("Plain line."));
        }

        // ---- V1: the F2 screenshot kept its colours (the old GPU downscale encoded them twice)

        [Test]
        public void TheShotDownscale_KeepsAFlatColourExactly_AndAveragesBlocks()
        {
            int w = 2560, h = 1140; var src = new byte[w * h * 4];
            for (int i = 0; i < w * h; i++) { src[i * 4] = 255; src[i * 4 + 1] = 126; src[i * 4 + 2] = 219; src[i * 4 + 3] = 255; }
            Metr0niks.Feedback.FeedbackShot.Fit(w, h, out int ow, out int oh);
            var dst = Metr0niks.Feedback.FeedbackShot.Downscale(src, w, h, ow, oh);
            Assert.AreEqual(ow * oh * 4, dst.Length);
            for (int i = 0; i < ow * oh; i += 997) { Assert.AreEqual(255, dst[i * 4]); Assert.AreEqual(126, dst[i * 4 + 1], "not washed to 186"); Assert.AreEqual(219, dst[i * 4 + 2]); }
            var two = new byte[] { 0, 0, 0, 255, 200, 100, 50, 255 };
            var one = Metr0niks.Feedback.FeedbackShot.Downscale(two, 2, 1, 1, 1);
            CollectionAssert.AreEqual(new byte[] { 100, 50, 25, 255 }, one, "a 2:1 box average");
        }
    
        // ---- kr0 web report b720394b: the perf block sat on the item card header, and rain fell behind the bay

        [Test]
        public void PerfOverlay_LeavesTheTopRight_InTheGarage()
        {
            Hardlight.Runtime.Diag.PerfOverlay.Place(Phase.Garage, out var a, out _);
            Hardlight.Runtime.Diag.PerfOverlay.Place(Phase.Raid, out var r, out _);
            Assert.That(a, Is.EqualTo(Vector2.zero), "garage: bottom left, clear of the item card");
            Assert.That(r, Is.EqualTo(new Vector2(1f, 1f)), "in play: the usual top right");
        }

        [Test]
        public void TheGarageStage_BuildsNoRainBehindTheBay()
        {
            var amb = new GameObject("amb").AddComponent<GarageAmbient>();
            try
            {
                amb.Init(Vector3.zero, Vector3.zero, Vector3.one, Vector3.zero, Vector3.one, Vector3.zero, Vector3.one);
                Assert.That(amb.GetComponentsInChildren<ParticleSystem>(true).Count(p => p.name.Contains("rain")), Is.EqualTo(0));
            }
            finally { Object.DestroyImmediate(amb.gameObject); }
        }

        // ---- kr0 web reports cd402106, b22cb563, a554c436: DZ33 asks for every power, no key badges on the power cards, no top hint card

        [Test]
        public void Dz33sNetsightLine_AsksToEquipAllThePowers()
        {
            Assert.That(HlGame.OpeningLines.Netsight, Does.Contain("Equip all the powers you can"));
        }

        [Test]
        public void TheCalibrateHintCard_StaysHidden_AndThePowerCardsShowNoKeyBadge()
        {
            g.Campaign.Save.Opening = 0;
            var gs = GarageScreen.Create(g);
            var op = gs.GetComponent<GarageOpening>();
            if (op != null) { Assert.IsFalse(op.CalibrateCard.gameObject.activeSelf); }
            foreach (var cap in gs.GetComponentsInChildren<UnityEngine.UI.Image>(true).Where(i => i.name == "Key" && (i.transform.parent.name.StartsWith("Power") || i.transform.parent.name == "Trace card")))
                Assert.IsFalse(cap.gameObject.activeSelf);
        }
}
}
