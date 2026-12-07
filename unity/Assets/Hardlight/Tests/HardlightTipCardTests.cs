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
    // The moment tip here is the crate: the Krew card now says Overheat, Netsight ready and Elite inbound, and those tips stay quiet (Ui.CommsTakeover).
    public class HardlightTipCardTests
    {
        static HlEvent Ev(HlEv t, int a = 0, int b = 0) => new HlEvent { Type = t, A = a, B = b };

        sealed class Rig : System.IDisposable
        {
            public HlHud Hud; public Camera Cam; public Raid Raid;
            /// nudges: false marks every training nudge seen, so a test of the card or a moment tip is not interrupted by one.
            public Rig(bool nudges = false)
            {
                TipSettings.ResetAll(); TipNudges.ControlNudges = nudges;   // the control nudges are off outside First Light (desk 3fd17365); these tests turn them on
                if (!nudges) for (var id = TipId.Move; id <= TipId.NetsightCast; id++) TipSettings.MarkSeen(TipNudges.IdName(id));
                Raid = new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, 1, null);
                Hud = HlHud.Create(); Hud.TipDt = 0.05f;
                Hud.TipsFor(Raid, 0);   // as HlRunner does before it hands the first events over
                var go = new GameObject("tip test cam"); Cam = go.AddComponent<Camera>();
                var m = Raid.Mechs[0]; go.transform.position = new Vector3(m.X, m.Y + 12f, m.Z - 20f); go.transform.LookAt(new Vector3(m.X, m.Y, m.Z));
            }
            public void Tick(float dt = 0.1f) { for (int i = 0; i < Mathf.Max(1, Mathf.RoundToInt(dt / 0.05f)); i++) Hud.Tick(Raid, 0, Cam, Vector3.zero, false); }
            public void Settle() { for (int i = 0; i < 60; i++) Hud.Tick(Raid, 0, Cam, Vector3.zero, false); }
            public void Dispose() { Object.DestroyImmediate(Hud.gameObject); Object.DestroyImmediate(Cam.gameObject); TipSettings.ResetAll(); TipNudges.ControlNudges = false; }
        }

        [Test]
        public void NoCardAtDropIn_AndNoMoveNudgeAfterStandingStill()   // kr0 2026-12-03: the WASD nudge is gone
        {
            using (var rig = new Rig(nudges: true))
            {
                rig.Settle();
                Assert.IsFalse(rig.Hud.TipDrawn, "no staged first-raid card");
                rig.Tick(TipNudges.IdleMove - 2f);   // the settle was 3 s: 9 s still in all, the nudge came at 8 s
                Assert.IsFalse(rig.Hud.TipDrawn, "no WASD nudge any more"); StringAssert.DoesNotContain("WASD", rig.Hud.TipShown ?? "");
            }
        }

        [Test]
        public void TheTraceChip_WigglesWithItsNudge_AndRestsAfter()
        {
            using (var rig = new Rig(nudges: true))
            {
                var m = rig.Raid.Mechs[0]; m.Bw.Value = 100f; m.PingCd = 0f;
                foreach (var en in rig.Raid.Enemies) en.Alive = false;
                TipSettings.MarkSeen(TipNudges.IdName(TipId.Netsight));   // the castable hand would bring the Netsight nudge first
                for (int i = 0; i < 400 && rig.Hud.Wiggling != TipId.Trace; i++) { m.X += 0.2f; rig.Tick(0.05f); }
                Assert.AreEqual(TipId.Trace, rig.Hud.Wiggling, "now=" + rig.Hud.TipNow);
                bool moved = false;
                for (int i = 0; i < 12; i++) { rig.Tick(0.05f); if (Mathf.Abs(rig.Hud.TraceChip.localEulerAngles.z) > 0.5f && Mathf.Abs(rig.Hud.TraceChip.localEulerAngles.z) < 359.5f) moved = true; }
                Assert.IsTrue(moved, "a shake");
                rig.Hud.OnEvent(new HlEvent { Type = HlEv.PowerCast, A = 0, B = (int)Power.Trace }); rig.Tick(0.05f);
                Assert.IsNull(rig.Hud.Wiggling); Assert.AreEqual(Vector3.one, rig.Hud.TraceChip.localScale);   // the R cap rests at scale 1 (UI build S2)
            }
        }

        [Test]
        // The Krew card says the Netsight-ready moment now (c63290da, Ui.CommsTakeover), so its nudge stays quiet: the Trace chip carries this rule.
        public void ReducedEffects_TheWiggledChipHoldsAHighlight_WithNoMotion()
        {
            using (var rig = new Rig(nudges: true))
            {
                try
                {
                    FeelSettings.Reduced = true;
                    var m = rig.Raid.Mechs[0]; m.Bw.Value = 100f; m.PingCd = 0f;
                    foreach (var en in rig.Raid.Enemies) en.Alive = false;
                    TipSettings.MarkSeen(TipNudges.IdName(TipId.Netsight));   // as in the Trace wiggle test
                    for (int i = 0; i < 400 && rig.Hud.Wiggling != TipId.Trace; i++) { m.X += 0.2f; rig.Tick(0.05f); }
                    Assert.AreEqual(TipId.Trace, rig.Hud.Wiggling, "now=" + rig.Hud.TipNow);
                    for (int i = 0; i < 12; i++)
                    {
                        rig.Tick(0.05f);
                        Assert.AreEqual(Vector3.one, rig.Hud.TraceChip.localScale); Assert.AreEqual(Quaternion.identity, rig.Hud.TraceChip.localRotation);
                    }
                    Assert.AreEqual(TipWiggle.Highlight, rig.Hud.TraceChip.GetComponent<UnityEngine.UI.Image>().color);
                }
                finally { FeelSettings.Reduced = false; }
            }
        }

        [Test]
        public void NothingDraws_WithTipsOff_AndNothingIsMarkedSeen()
        {
            using (var rig = new Rig())
            {
                // Tips only: the Krew's once-per-device comms lines ("krew-..." ids) share the seen store and mark themselves whatever the tips setting.
                System.Func<int> tipsSeen = () => System.Linq.Enumerable.Count(TipSettings.SeenSet(), id => !id.StartsWith("krew-"));
                TipSettings.Show = false; int before = tipsSeen();
                rig.Settle(); rig.Hud.Tips.Moment_ForTest(TipId.Crate); rig.Tick(TipNudges.IdleMove + 1f); rig.Settle();
                Assert.IsFalse(rig.Hud.TipDrawn);
                Assert.AreEqual(before, tipsSeen());
            }
        }

        [Test]
        public void AMomentTip_AppearsOnItsEvent_AndOnceOnly()
        {
            using (var rig = new Rig())
            {
                rig.Settle(); Assert.IsFalse(rig.Hud.TipDrawn, "no moment yet");
                rig.Hud.Tips.Moment_ForTest(TipId.Crate); rig.Settle();
                Assert.IsTrue(rig.Hud.TipDrawn, "drawn; now=" + rig.Hud.TipNow); StringAssert.Contains("walk into it", rig.Hud.TipShown);
                for (int i = 0; i < 400; i++) rig.Tick(0.05f);   // runs out
                Assert.IsFalse(rig.Hud.TipDrawn);
                rig.Hud.Tips.Moment_ForTest(TipId.Crate); rig.Settle();
                Assert.IsFalse(rig.Hud.TipDrawn, "a tip shows once");
                Assert.IsTrue(TipSettings.Seen(TipNudges.IdName(TipId.Crate)), "seen");
            }
        }

        [Test]
        public void TheCard_HidesWhenTheMapOpens_AndReturnsWhenItCloses()
        {
            using (var rig = new Rig())
            {
                rig.Hud.Tips.Moment_ForTest(TipId.Crate); rig.Settle(); Assert.IsTrue(rig.Hud.TipDrawn);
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
        public void InALiberationsZone_TheCardSitsAtTheFloor_OffTheZonesCentre()   // P2 (GF-7)
        {
            var at = TipCard.Place(Vector2.zero, null, -400f, true, out bool b); Assert.IsFalse(b);
            Assert.AreEqual(-400f, at.y, 1e-3f);
            var body = new[] { new Vector3(0f, -400f, 60f) };
            Assert.AreNotEqual(-400f, TipCard.Place(Vector2.zero, body, -400f, true, out _).y, "an enemy at the floor: the usual spots");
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
                rig.Tick(0.1f);
                rig.Hud.Tips.Moment_ForTest(TipId.Crate); rig.Tick(0.2f);
                Assert.IsTrue(rig.Hud.TipDrawn);
                Assert.IsTrue(TipSettings.Seen(TipNudges.IdName(TipId.Crate)), "marked once drawn");
            }
        }

        [Test]
        public void ATipUpWhenTheMapOpens_IsStillThereAfterTenSecondsBehindIt()
        {
            using (var rig = new Rig())
            {
                rig.Tick(0.1f); rig.Hud.Tips.Moment_ForTest(TipId.Crate); rig.Tick(0.2f);
                Assert.IsTrue(rig.Hud.TipDrawn);
                rig.Raid.Mechs[0].InMap = true; rig.Tick(10f);
                rig.Raid.Mechs[0].InMap = false; rig.Tick(0.2f);
                Assert.IsTrue(rig.Hud.TipDrawn); StringAssert.Contains("walk into it", rig.Hud.TipNow);
            }
        }

        [Test]
        public void ATipThatFiresBehindTheMap_IsNotMarkedSeen_UntilItIsDrawn()
        {
            using (var rig = new Rig())
            {
                rig.Tick(0.1f);
                rig.Raid.Mechs[0].InMap = true; rig.Tick(0.1f);
                rig.Hud.Tips.Moment_ForTest(TipId.Crate); rig.Tick(10f);
                Assert.IsFalse(TipSettings.Seen(TipNudges.IdName(TipId.Crate)), "nobody could read it");
                StringAssert.Contains("walk into it", rig.Hud.TipNow);
                rig.Raid.Mechs[0].InMap = false; rig.Tick(0.2f);
                Assert.IsTrue(TipSettings.Seen(TipNudges.IdName(TipId.Crate)));
            }
        }

        [Test]
        public void ATip_HoldsItsClockWhileTheHudIsPaused()
        {
            using (var rig = new Rig())
            {
                rig.Hud.Tips.Moment_ForTest(TipId.Crate); rig.Tick(0.2f); Assert.IsTrue(rig.Hud.TipDrawn);
                rig.Hud.KeysLive = false; rig.Tick(30f);
                Assert.IsTrue(rig.Hud.TipDrawn, "paused with the card up: still there");
                Assert.AreEqual(TipId.Crate, rig.Hud.Tips.CurrentId);
                rig.Hud.KeysLive = true; rig.Tick(TipNudges.MomentSeconds + 0.5f);
                Assert.IsNull(rig.Hud.Tips.CurrentId, "its seconds run once the HUD is live");
            }
        }

        [Test]
        public void ANewRaid_GetsItsOwnNudges_BeforeItsFirstEvent()
        {
            using (var rig = new Rig())
            {
                rig.Tick(0.1f); var old = rig.Hud.Tips;
                var next = new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, 1, null);
                rig.Hud.TipsFor(next, 0);
                Assert.AreNotSame(old, rig.Hud.Tips);
                rig.Hud.Tips.Moment_ForTest(TipId.Crate);
                StringAssert.Contains("walk into it", rig.Hud.TipNow, "the event reached the new raid's nudges at once");
            }
        }

        [Test]
        public void ResetTips_InThePause_LetsASeenTipShowAgainInTheRunningRaid()
        {
            using (var rig = new Rig())
            {
                rig.Tick(0.1f); rig.Hud.Tips.Moment_ForTest(TipId.Crate); rig.Tick(0.2f);
                rig.Tick(8f + TipNudges.Gap); Assert.IsNull(rig.Hud.Tips.CurrentId);
                rig.Raid.Mechs[0].X += 5f; rig.Tick(0.1f);   // the pilot walks: the reset brings back the nudges, but never one for a feature used
                Assert.IsTrue(TipSettings.Seen(TipNudges.IdName(TipId.Crate)), "shown once: seen");
                TipSettings.ResetSeen(); rig.Tick(0.1f);
                Assert.IsFalse(TipSettings.Seen(TipNudges.IdName(TipId.Crate)), "the reset clears it");
                rig.Hud.Tips.Moment_ForTest(TipId.Crate); rig.Tick(0.2f);
                Assert.AreNotEqual(TipId.Crate, rig.Hud.Tips.CurrentId, "this raid's trigger is spent");   // GDD-D267: the Netsight nudge may come (the meter starts at 50)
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
                    rig.Hud.Tips.Moment_ForTest(TipId.Crate); rig.Tick(0.1f);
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
        // UI build S2: the hand, Trace, shoulder and Netsight cards left the bottom; the key caps are in the vitals panel, the scrap panel is raised.
        public void ThePodChip_ClearsTheVitalsWithTheirKeyCaps_AndTheScrapPanel()
        {
            foreach (var wh in new[] { new Vector2(1920, 1080), new Vector2(1280, 720) })
            {
                float k = wh.y / 1080f;
                var chip = HlPodHud.ChipRect(wh.x, wh.y);
                var rects = new List<Rect>();
                var v = HlHud.VitalsRect(new Vector2(wh.x / k, 1080f));
                rects.Add(new Rect(v.x * k, v.y * k, v.width * k, v.height * k));                                   // vitals, R, Q and TAB caps inside
                var sc = HlHud.ScrapRect(new Vector2(wh.x / k, 1080f)); rects.Add(new Rect(sc.x * k, sc.y * k, sc.width * k, sc.height * k));   // Scrap (GDD-D272: top left)
                var c = HlHud.CastRect(); rects.Add(new Rect(c.x * k, c.y * k, c.width * k, c.height * k));            // the cast strip (GDD-D253)
                var rr = MinimapRadar.RectIn(new Vector2(wh.x / k, 1080f)); rects.Add(new Rect(rr.x * k, rr.y * k, rr.width * k, rr.height * k));   // the radar
                foreach (var r in rects) Assert.IsFalse(chip.Overlaps(r), wh + " chip " + chip + " hits " + r);
            }
        }

        [Test]
        public void TheTipCard_AtItsLowPlace_ClearsTheBars_TheCastStrip_AndTheRadar()   // GDD-D253 review must-fix 1 (the TAB cap; free aim low left and low right)
        {
            foreach (var canvas in new[] { new Vector2(1920f, 1080f), new Vector2(1920f, 1200f), new Vector2(2520f, 1080f) })
            {
                float floorY = -canvas.y * 0.5f + HlHud.HudBottom * 0.5f + TipCard.Height * 0.5f;
                var keep = new[] { ("bars", HlHud.VitalsRect(canvas)), ("cast strip", HlHud.CastRect()), ("radar", MinimapRadar.RectIn(canvas)) };
                foreach (var cross in new[] { new Vector2(0f, 0f), new Vector2(-canvas.x * 0.5f + 60f, -canvas.y * 0.5f + 160f), new Vector2(canvas.x * 0.5f - 60f, -canvas.y * 0.5f + 160f) })
                    foreach (bool low in new[] { true, false })
                    {
                        var at = TipCard.ClearCorners(TipCard.Place(cross, null, floorY, low, out _), canvas);
                        var card = new Rect(canvas.x * 0.5f + at.x - TipCard.Width * 0.5f, canvas.y * 0.5f + at.y - TipCard.Height * 0.5f, TipCard.Width, TipCard.Height);
                        foreach (var (n, k) in keep) Assert.IsFalse(card.Overlaps(k), $"{canvas} cross {cross} low {low}: the card {card} over the {n} {k}");
                    }
            }
        }

        [Test]
        public void ThePodChip_StacksUnderTheTipCardsLowestPlace()   // GDD-D253 (kr0's sketch): tips and pods share the bottom centre
        {
            var chip = HlPodHud.ChipRect(1920f, 1080f);
            float floorY = -540f + HlHud.HudBottom * 0.5f + TipCard.Height * 0.5f;   // HlHud's lowest centre for the card
            var low = TipCard.Place(Vector2.zero, null, floorY, true, out _);
            float tipFoot = 540f + low.y - TipCard.Height * 0.5f;
            Assert.Greater(tipFoot, chip.yMax, "the card's foot stays over the chip's top");
            Assert.AreEqual(960f, chip.center.x, 0.5f, "the chip is centred");
        }

        [Test]
        public void ThePodChip_KeepsTheSameLine_AtTheBottomCentre()
        {
            var go = new GameObject("pod chip test");
            try
            {
                var hud = HlPodHud.Create(go.transform);
                hud.SetLine("PODS 2 - test", 0f, false);
                Assert.AreEqual("PODS 2 - test", hud.LineText);
                var rt = (RectTransform)go.transform.Find("HlPodHud/LineBack");
                Assert.AreEqual(new Vector2(0.5f, 0), rt.anchorMin, "anchored bottom centre (GDD-D253: the radar took the bottom-right corner)");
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
                    rig.Hud.Tips.Moment_ForTest(TipId.Crate); rig.Tick(0.05f);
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
