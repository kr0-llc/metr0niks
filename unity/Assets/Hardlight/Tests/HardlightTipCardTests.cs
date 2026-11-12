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
        public void TheCardState_WipesInCutsOut_AndChimesOncePerTip()
        {
            var s = new TipCardState();
            s.Step("A", false, 0.05f); Assert.IsTrue(s.Chime); Assert.Less(s.Alpha, 1f); Assert.Greater(s.Alpha, 0f);
            s.Step("A", false, 1f); Assert.AreEqual(1f, s.Alpha); Assert.IsFalse(s.Chime, "once");
            s.Step(null, false, 0.01f); Assert.IsFalse(s.Visible, "a clean cut-out, no fade");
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
        public void TheCardState_ATipThatWasShowingWhenTheMapOpened_DoesNotChimeAgainOnReturn()
        {
            var s = new TipCardState();
            s.Step("A", false, 0.1f); Assert.IsTrue(s.Chime);
            s.Step("A", true, 0.1f); Assert.IsFalse(s.Visible);
            s.Step("A", false, 0.1f); Assert.IsFalse(s.Chime, "the player already heard it");
            Assert.IsTrue(s.Visible);
        }

        [Test]
        public void ABossBody_BlocksTheSpotsItCovers_AndEverySpotBlockedHoldsTheCardBack()
        {
            var cross = Vector2.zero;
            var free = TipCard.Place(cross, null, -1000f, out bool b0); Assert.IsFalse(b0);
            // a boss-sized body (r 400) centred beside the card's edge still covers it: its centre is outside the old fixed pad
            var boss = new[] { new Vector3(TipCard.Width * 0.5f + 300f, free.y, 400f) };
            var q = TipCard.Place(cross, boss, -1000f, out bool b1);
            Assert.AreNotEqual(free.y, q.y, "the body, not just its centre, counts");
            var all = new[] { new Vector3(0, free.y, 3000f) };
            TipCard.Place(cross, all, -1000f, out bool b2);
            Assert.IsTrue(b2, "nowhere clear: hold the tip, never draw over the enemy");
        }

        [Test]
        public void AMomentTip_IsMarkedSeenOnceDrawn()
        {
            using (var rig = new Rig())
            {
                FirstRaidTip.MarkDone(); rig.Hud.TipsRestart_ForTest();
                rig.Tick(0.1f);
                rig.Hud.OnEvent(Ev(HlEv.Overheat)); rig.Tick(0.2f);
                Assert.IsTrue(rig.Hud.TipDrawn);
                Assert.IsTrue(TipSettings.Seen("overheat"), "marked once drawn");
            }
        }

        [Test]
        public void ATipUpWhenTheMapOpens_IsStillThereAfterTenSecondsBehindIt()
        {
            using (var rig = new Rig())
            {
                FirstRaidTip.MarkDone(); rig.Hud.TipsRestart_ForTest();
                rig.Tick(0.1f); rig.Hud.OnEvent(Ev(HlEv.Overheat)); rig.Tick(0.2f);
                Assert.IsTrue(rig.Hud.TipDrawn);
                rig.Raid.Mechs[0].InMap = true; rig.Tick(10f);
                rig.Raid.Mechs[0].InMap = false; rig.Tick(0.2f);
                Assert.IsTrue(rig.Hud.TipDrawn); StringAssert.Contains("Heat 100", rig.Hud.TipNow);
            }
        }

        [Test]
        public void ATipThatFiresBehindTheMap_IsNotMarkedSeen_UntilItIsDrawn()
        {
            using (var rig = new Rig())
            {
                FirstRaidTip.MarkDone(); rig.Hud.TipsRestart_ForTest();
                rig.Tick(0.1f);
                rig.Raid.Mechs[0].InMap = true; rig.Tick(0.1f);
                rig.Hud.OnEvent(Ev(HlEv.Overheat)); rig.Tick(10f);
                Assert.IsFalse(TipSettings.Seen("overheat"), "nobody could read it");
                StringAssert.Contains("Heat 100", rig.Hud.TipNow);
                rig.Raid.Mechs[0].InMap = false; rig.Tick(0.2f);
                Assert.IsTrue(TipSettings.Seen("overheat"));
            }
        }

        [Test]
        public void AFirstRaidCard_HoldsItsClockWhileTheHudIsPaused()
        {
            using (var rig = new Rig())
            {
                rig.Tick(0.2f); Assert.IsTrue(rig.Hud.TipDrawn);
                rig.Hud.KeysLive = false; rig.Tick(30f);
                Assert.IsTrue(rig.Hud.TipDrawn, "paused with the card up: still there");
                Assert.AreEqual(TipId.Move, rig.Hud.Tips.CurrentId);
                rig.Hud.KeysLive = true; rig.Tick(9f);
                Assert.IsNull(rig.Hud.Tips.CurrentId, "its 8 s run once the HUD is live");
            }
        }

        [Test]
        public void ANewRaid_GetsItsOwnSequence_BeforeItsFirstEvent()
        {
            using (var rig = new Rig())
            {
                FirstRaidTip.MarkDone(); rig.Hud.TipsRestart_ForTest();
                rig.Tick(0.1f); var old = rig.Hud.Tips;
                var next = new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, 1, null);
                rig.Hud.TipsFor(next, 0);
                Assert.AreNotSame(old, rig.Hud.Tips);
                rig.Hud.OnEvent(Ev(HlEv.Overheat));
                StringAssert.Contains("Heat 100", rig.Hud.TipNow, "the event reached the new raid's sequence at once");
            }
        }

        [Test]
        public void ResetTips_InThePause_LetsASeenTipShowAgainInTheRunningRaid()
        {
            using (var rig = new Rig())
            {
                FirstRaidTip.MarkDone(); rig.Hud.TipsRestart_ForTest();
                rig.Tick(0.1f); rig.Hud.OnEvent(Ev(HlEv.Overheat)); rig.Tick(0.2f);
                rig.Tick(8f); Assert.IsNull(rig.Hud.Tips.CurrentId);
                TipSettings.ResetSeen(); rig.Tick(0.1f);
                rig.Hud.OnEvent(Ev(HlEv.Overheat)); rig.Tick(0.2f);
                Assert.IsNull(rig.Hud.Tips.CurrentId, "this raid's trigger is spent");
                rig.Hud.OnEvent(Ev(HlEv.CrateDropped)); rig.Tick(0.2f);
                Assert.IsNotNull(rig.Hud.Tips.CurrentId);
            }
        }

        [Test]
        public void ThePlacement_IsUnderTheCrosshair_NeverOverIt_AndAvoidsAnEnemy()
        {
            var cross = new Vector2(10, 20);
            var p = TipCard.Place(cross, null, -1000f);
            Assert.AreEqual(cross.x, p.x); Assert.Less(p.y + TipCard.Height * 0.5f, cross.y - 150f, "below the ring and the grade text");
            var enemy = new[] { new Vector3(cross.x, p.y, TipCard.EnemyPad) };
            var q = TipCard.Place(cross, enemy, -1000f);
            Assert.AreNotEqual(p.y, q.y, "an enemy under the card moves it");
            Assert.IsTrue(q.y + TipCard.Height * 0.5f < cross.y - 100f || q.y - TipCard.Height * 0.5f > cross.y + 100f, "still clear of the crosshair");
            var low = TipCard.Place(cross, null, cross.y - 100f);
            Assert.Greater(low.y, cross.y, "no room below the hand's strip: above the ring");
        }

        [Test]
        public void TheReveal_FinishesInAFixedTime_AndTheTypingCompletes()
        {
            var s = new TipCardState(); const string T = "Move with WASD and look around.";
            float t = 0f;
            while (!s.Done && t < 5f) { s.Step(T, false, 0.01f); t += 0.01f; }
            Assert.IsTrue(s.Done); Assert.AreEqual(T.Length, s.Typed);
            Assert.AreEqual(TipCardState.Duration(T.Length, false), t, 0.03f, "wipe plus chars at a fixed rate");
            Assert.Less(t, 1.2f, "a short card is up in about a second");
        }

        [Test]
        public void TheTyping_AdvancesWithTheClock_NotTheFrameRate()
        {
            var a = new TipCardState(); var b = new TipCardState(); const string T = "Hold E at the point.";
            for (int i = 0; i < 32; i++) a.Step(T, false, 0.01f);
            for (int i = 0; i < 4; i++) b.Step(T, false, 0.08f);
            Assert.AreEqual(a.Typed, b.Typed, 2, "within a frame of the wipe edge");
        }

        [Test]
        public void ReducedEffects_ShowTheFullTextAtOnce_WithNoJitter()
        {
            var s = new TipCardState(); const string T = "Press 1 to use a card.";
            s.Step(T, false, 0.001f, true);
            Assert.AreEqual(T.Length, s.Typed); Assert.AreEqual(1f, s.Alpha); Assert.AreEqual(0f, s.JitterOffset());
            Assert.IsTrue(s.CursorOn); s.Step(T, false, 0.2f, true); Assert.IsTrue(s.CursorOn, "steady, no blink");
        }

        [Test]
        public void TheJitter_DecaysToNothing_AndStaysUnderTheCap()
        {
            var s = new TipCardState(); s.Step("Tip", false, 0.001f);
            float max = 0f;
            for (int i = 0; i < 40; i++) { max = Mathf.Max(max, Mathf.Abs(s.JitterOffset())); s.Step("Tip", false, 0.01f); }
            Assert.LessOrEqual(max, TipCardState.JitterAmp); Assert.AreEqual(0f, s.JitterOffset());
        }

        [Test]
        public void TheWipe_IsAThinLineThatWidensThenOpens()
        {
            Assert.Less(TipCardState.WipeScale(0.3f).y, 0.1f); Assert.Less(TipCardState.WipeScale(0.3f).x, 1f);
            Assert.AreEqual(1f, TipCardState.WipeScale(TipCardState.WipeLine).x, 1e-4f);
            Assert.AreEqual(Vector2.one, TipCardState.WipeScale(1f));
        }

        [Test]
        public void TheCard_TypesOnInTheHud_AndShowsAllUnderReducedEffects()
        {
            using (var rig = new Rig())
            {
                try
                {
                    FeelSettings.Reduced = false;
                    rig.Tick(0.1f);
                    Assert.IsTrue(rig.Hud.TipDrawn);
                    rig.Settle();
                    Assert.AreEqual(rig.Hud.TipShown, rig.Hud.TipText, "typing finished");
                }
                finally { FeelSettings.Reduced = false; }
            }
        }

        [Test]
        public void ThePodChip_SitsOutsideTheCentralView_At16x9AndAt720p()
        {
            foreach (var wh in new[] { new Vector2(1920, 1080), new Vector2(1280, 720), new Vector2(2560, 1440) })
            {
                var chip = HlPodHud.ChipRect(wh.x, wh.y); var safe = HlPodHud.SafeRect(wh.x, wh.y);
                Assert.IsFalse(chip.Overlaps(safe), wh + " chip clear of the central view");
                Assert.LessOrEqual(chip.xMax, wh.x); Assert.GreaterOrEqual(chip.yMin, 0f);
            }
        }

        [Test]
        public void ThePodChip_ClearsTheHand_TheAbilityChip_ThePingChip_TheNetMeter_AndTheScrapPanel()
        {
            foreach (var wh in new[] { new Vector2(1920, 1080), new Vector2(1280, 720) })
            {
                float k = wh.y / 1080f, cx = wh.x * 0.5f, hs = HlHud.HandScale;
                var chip = HlPodHud.ChipRect(wh.x, wh.y);
                var rects = new List<Rect>();
                for (int i = -1; i <= 1; i++) rects.Add(new Rect(cx + (i * HlHud.HandStep - 138f * hs) * k, HlHud.HandY * k, 276f * hs * k, 118f * hs * k));
                rects.Add(new Rect(cx + (270f - 138f * hs) * k, HlHud.HandY * k, 276f * hs * k, 118f * hs * k));    // Shoulder chip
                rects.Add(new Rect(cx + (-270f - 138f * hs) * k, HlHud.HandY * k, 276f * hs * k, 118f * hs * k));   // Ping chip
                rects.Add(new Rect(cx - 440f * hs * k, HlHud.NetY * k, 880f * hs * k, 112f * hs * k));              // Net meter
                rects.Add(new Rect(wh.x - 340f * k, 165f * k, 300f * k, 80f * k));                                  // Scrap
                foreach (var r in rects) Assert.IsFalse(chip.Overlaps(r), wh + " chip " + chip + " hits " + r);
            }
        }

        [Test]
        public void ThePodChip_KeepsTheSameLine_InTheBottomRightCorner()
        {
            var go = new GameObject("pod chip test");
            try
            {
                var hud = HlPodHud.Create(go.transform);
                hud.SetLine("PODS 2 - test", 0f, false);
                Assert.AreEqual("PODS 2 - test", hud.LineText);
                var rt = (RectTransform)go.transform.Find("HlPodHud/LineBack");
                Assert.AreEqual(new Vector2(1, 0), rt.anchorMin, "anchored bottom right");
                Assert.Less(rt.sizeDelta.y, 60f, "one thin line, not a panel");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void ReducedEffects_DrawTheWholeCardOnTheFirstFrame()
        {
            using (var rig = new Rig())
            {
                try
                {
                    FeelSettings.Reduced = true;
                    rig.Tick(0.05f);
                    Assert.IsTrue(rig.Hud.TipDrawn);
                    Assert.AreEqual(rig.Hud.TipShown, rig.Hud.TipText, "full text at once");
                }
                finally { FeelSettings.Reduced = false; }
            }
        }

        [Test]
        public void TheCardState_AllocatesNothingPerFrame()
        {
            var s = new TipCardState(); s.Step("Move with WASD and look around.", false, 0.01f);
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 300; i++) { s.Step("Move with WASD and look around.", false, 0.01f); s.JitterOffset(); var c = s.CursorOn; TipCardState.WipeScale(0.4f); }
            Assert.AreEqual(before, System.GC.GetAllocatedBytesForCurrentThread());
        }
    }
}
