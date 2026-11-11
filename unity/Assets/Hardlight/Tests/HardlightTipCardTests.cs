using System.Collections.Generic;
using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Workstream C1, the tip card in the HUD (view only): one rule per test.
    public class HardlightTipCardTests
    {
        static HlEvent Ev(HlEv t, int a = 0, int b = 0) => new HlEvent { Type = t, A = a, B = b };

        sealed class Rig : System.IDisposable
        {
            public HlHud Hud; public Camera Cam; public Raid Raid;
            public Rig()
            {
                TipSettings.ResetAll(); FirstRaidTip.Reset();
                Raid = new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, 1, null);
                Hud = HlHud.Create(); Hud.TipDt = 0.05f;
                var go = new GameObject("tip test cam"); Cam = go.AddComponent<Camera>();
                var m = Raid.Mechs[0]; go.transform.position = new Vector3(m.X, m.Y + 12f, m.Z - 20f); go.transform.LookAt(new Vector3(m.X, m.Y, m.Z));
            }
            public void Tick(float dt = 0.1f) { for (int i = 0; i < Mathf.Max(1, Mathf.RoundToInt(dt / 0.05f)); i++) Hud.Tick(Raid, 0, Cam, Vector3.zero, false); }
            public void Settle() { for (int i = 0; i < 60; i++) Hud.Tick(Raid, 0, Cam, Vector3.zero, false); }
            public void Dispose() { Object.DestroyImmediate(Hud.gameObject); Object.DestroyImmediate(Cam.gameObject); TipSettings.ResetAll(); FirstRaidTip.Reset(); }
        }

        [Test]
        public void TheFirstCard_DrawsAtDropIn_WithTipsOn()
        {
            using (var rig = new Rig())
            {
                rig.Settle();
                Assert.IsTrue(rig.Hud.TipDrawn);
                StringAssert.Contains("WASD", rig.Hud.TipShown);
            }
        }

        [Test]
        public void NothingDraws_WithTipsOff_AndNothingIsMarkedSeen()
        {
            using (var rig = new Rig())
            {
                TipSettings.Show = false;
                rig.Settle(); rig.Hud.OnEvent(Ev(HlEv.WaveCleared, 1)); rig.Settle();
                Assert.IsFalse(rig.Hud.TipDrawn);
                Assert.AreEqual(0, TipSettings.SeenSet().Count);
            }
        }

        [Test]
        public void AMomentTip_AppearsOnItsEvent_AndOnceOnly()
        {
            using (var rig = new Rig())
            {
                FirstRaidTip.MarkDone(); rig.Hud.TipsRestart_ForTest();      // past the cards: moment tips only
                rig.Settle(); Assert.IsFalse(rig.Hud.TipDrawn, "no card, no moment yet");
                rig.Hud.OnEvent(Ev(HlEv.Overheat)); rig.Settle();
                Assert.IsTrue(rig.Hud.TipDrawn, "drawn; now=" + rig.Hud.TipNow); StringAssert.Contains("Heat 100", rig.Hud.TipShown);
                for (int i = 0; i < 400; i++) rig.Tick(0.05f);   // runs out
                Assert.IsFalse(rig.Hud.TipDrawn);
                rig.Hud.OnEvent(Ev(HlEv.Overheat)); rig.Settle();
                Assert.IsFalse(rig.Hud.TipDrawn, "a tip shows once");
                Assert.IsTrue(TipSettings.Seen("overheat"), "seen");
            }
        }

        [Test]
        public void TheCard_HidesWhenTheMapOpens_AndReturnsWhenItCloses()
        {
            using (var rig = new Rig())
            {
                rig.Settle(); Assert.IsTrue(rig.Hud.TipDrawn);
                rig.Raid.Mechs[0].InMap = true; rig.Tick();
                Assert.IsFalse(rig.Hud.TipDrawn, "the Netsight map owns the screen");
                rig.Raid.Mechs[0].InMap = false; rig.Settle();
                Assert.IsTrue(rig.Hud.TipDrawn);
            }
        }

        [Test]
        public void TheCardState_FadesInAndOut_AndChimesOncePerTip()
        {
            var s = new TipCardState();
            s.Step("A", false, 0.05f); Assert.IsTrue(s.Chime); Assert.Less(s.Alpha, 1f); Assert.Greater(s.Alpha, 0f);
            s.Step("A", false, 1f); Assert.AreEqual(1f, s.Alpha); Assert.IsFalse(s.Chime, "once");
            s.Step(null, false, 0.1f); Assert.Less(s.Alpha, 1f); Assert.IsTrue(s.Visible, "fading out, not cut");
            s.Step(null, false, 1f); Assert.IsFalse(s.Visible);
            s.Step("B", false, 0.05f); Assert.IsTrue(s.Chime, "the next tip chimes");
        }

        [Test]
        public void TheCardState_Suppressed_IsGoneAtOnce_AndChimesOnReturn()
        {
            var s = new TipCardState();
            s.Step("A", true, 0.1f); Assert.IsFalse(s.Visible); Assert.IsFalse(s.Chime, "no chime behind the map");
            s.Step("A", false, 0.1f); Assert.IsTrue(s.Chime);
        }

        [Test]
        public void ThePlacement_IsUnderTheCrosshair_NeverOverIt_AndAvoidsAnEnemy()
        {
            var cross = new Vector2(10, 20);
            var p = TipCard.Place(cross, null, -1000f);
            Assert.AreEqual(cross.x, p.x); Assert.Less(p.y + TipCard.Height * 0.5f, cross.y - 150f, "below the ring and the grade text");
            var enemy = new[] { new Vector2(cross.x, p.y) };
            var q = TipCard.Place(cross, enemy, -1000f);
            Assert.AreNotEqual(p.y, q.y, "an enemy under the card moves it");
            Assert.IsTrue(q.y + TipCard.Height * 0.5f < cross.y - 100f || q.y - TipCard.Height * 0.5f > cross.y + 100f, "still clear of the crosshair");
            var low = TipCard.Place(cross, null, cross.y - 100f);
            Assert.Greater(low.y, cross.y, "no room below the hand's strip: above the ring");
        }
    }
}
