using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Game-feel build report 2026-11-30 (Liberation and Uplink), quick fixes GF-1, GF-5, GF-7, GF-8. Views only; one rule per test.
    public sealed class HardlightGameFeelFixesTests
    {
        [Test]
        public void GF1_AfterARestStop_TheNextSoloRaidShowsTheDropSplash_AsTheCityMapDoes()
        {
            var root = new GameObject("gf1");
            try
            {
                var g = root.AddComponent<HlGame>(); g.Campaign = new Campaign(CampaignSave.NewCampaign(11));
                Assert.IsNull(g.Campaign.StartOp(1, 5));
                Assert.IsTrue(g.NextRaidPreview().HasValue, "a raid is next in the op");
                Assert.IsTrue(HlGame.PickShowsSplash(false, g.NextRaidPreview().HasValue), "ContinueFromRestStop uses this same rule");
                Assert.IsFalse(HlGame.PickShowsSplash(true, true), "co-op drops straight in");
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void GF7_ClearToast_EmptiesTheLastRaidsToast()
        {
            var hud = HlHud.Create();
            try
            {
                var raid = new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, 1, null);
                hud.OnEvent(new HlEvent { Type = HlEv.Extracted, B = 26 }, false, raid);
                Assert.IsTrue(hud.ToastUp); StringAssert.Contains("26", hud.ToastText);
                hud.ClearToast();
                Assert.IsFalse(hud.ToastUp); Assert.IsEmpty(hud.ToastText);
            }
            finally { Object.DestroyImmediate(hud.gameObject); }
        }

        [Test]
        public void GF8_TheVaultWords_Stagger_CrackedFirst_ThenCubes_ThenOverclock()
        {
            Assert.Greater(VaultFeel.CounterDelay, 0.2f, "+N CUBES lands after the CRACKED stamp's slam");
            Assert.Greater(OverclockFeel.WordDelay, VaultFeel.CounterDelay, "OVERCLOCK follows the cubes");
            Assert.Less(OverclockFeel.WordDelay, InteractFeel.StampLife, "and still lands while CRACKED is up, in another place");
        }

        [Test]
        public void GF5_TheResponseRing_StaysInsideTheScreen_AndBelowTheHudBand()
        {
            var canvas = new Vector2(1920f, 1080f);
            var up = ResponseFeel.RingAt(new Vector2(960f, 1070f), false, canvas);
            Assert.LessOrEqual(up.y, canvas.y - ResponseFeel.RingTop, "a landing up at the top edge sits below the HUD band");
            var far = ResponseFeel.RingAt(new Vector2(-400f, 500f), false, canvas);
            Assert.AreEqual(ResponseFeel.RingEdgeX, far.x, 1e-3f);
            var behind = ResponseFeel.RingAt(new Vector2(960f, 100f), true, canvas);
            Assert.AreEqual(canvas.y - ResponseFeel.RingTop, behind.y, 1e-3f, "behind the camera the point flips through the centre (y 980), then clamps under the band");
            var mid = ResponseFeel.RingAt(new Vector2(900f, 500f), false, canvas);
            Assert.AreEqual(new Vector2(900f, 500f), mid, "an in-box landing stays put");
        }
    
        [Test]
        public void S4_TheUnlitRelayPip_IsAnOpaqueSlateDisc_WithAPaleRing()
        {
            Assert.AreEqual(1f, HlHud.PipUnlit.a, "opaque, not the see-through readout dim");
            Assert.Greater(HlHud.PipRing.r, 0.8f, "a pale ring reads over a dark street");
            Assert.Greater(HlHud.PipUnlit.r, 0.15f);
        }

        [Test]
        public void S4_TheNetsightTitle_HasADarkPlate()
        {
            Assert.Greater(Hardlight.Runtime.Ui.NetsightScreen.TitlePlate.a, 0.7f);
            Assert.Less(Hardlight.Runtime.Ui.NetsightScreen.TitlePlate.r, 0.2f, "dark behind the cream title");
            Assert.Greater(Hardlight.Runtime.Ui.NetsightScreen.TitlePlateW, 500f);
        }
}
}
