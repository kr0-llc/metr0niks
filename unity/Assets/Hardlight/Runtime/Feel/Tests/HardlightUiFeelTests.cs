using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // The UI build's feel layer (juicer, 2026-11-16): the splash, wipe, report, pause, button and title motion (UiMotion), the HUD's
    // banner, strip and Bandwidth tick motion (HudMotion, TickWatch), the interface cue rows (UiCues) and the Effects volume on every cue.
    // One rule per test.
    public class HardlightUiFeelTests
    {
        static readonly float[] Times = Samples();
        static float[] Samples() { var t = new float[301]; for (int i = 0; i < t.Length; i++) t[i] = i * 0.01f - 0.5f; return t; }

        [Test]
        public void SplashPanelScalesFrom106ToOneIn120ms()
        {
            Assert.AreEqual(1.06f, UiMotion.Pop(0f, UiMotion.SplashFrom, UiMotion.SplashIn, false), 1e-4f);
            Assert.AreEqual(1f, UiMotion.Pop(0.12f, UiMotion.SplashFrom, UiMotion.SplashIn, false), 1e-4f);
        }

        [Test]
        public void SplashNameStampsAfterThePanelAndBeforeTheStickers()
        {
            Assert.Greater(UiMotion.NameAt, UiMotion.SplashIn);
            Assert.Less(UiMotion.NameAt + UiMotion.NameSlam, UiMotion.StickerAt0);
            Assert.Less(UiMotion.StickerAt0, UiMotion.StickerAt1);
        }

        [Test]
        public void SplashIntroEndsBeforeTheSkipOpens()
        {
            Assert.LessOrEqual(UiMotion.StickerAt1 + UiMotion.StickerPop, Hardlight.Runtime.Ui.DropSplash.SkipAfter);
        }

        [Test]
        public void SlamAcceleratesIntoThePaper()
        {
            float early = UiMotion.StampFrom - UiMotion.Slam(UiMotion.StampSlam * 0.5f, UiMotion.StampFrom, UiMotion.StampSlam, false);
            float late = UiMotion.Slam(UiMotion.StampSlam * 0.5f, UiMotion.StampFrom, UiMotion.StampSlam, false) - 1f;
            Assert.Less(early, late, "ease-in: the second half covers more ground than the first");
        }

        [Test]
        public void ReducedEffectsNeverScaleOrMoveAMenu()
        {
            foreach (float t in Times)
            {
                Assert.AreEqual(1f, UiMotion.Slam(t, UiMotion.StampFrom, UiMotion.StampSlam, true));
                Assert.AreEqual(1f, UiMotion.Pop(t, UiMotion.SplashFrom, UiMotion.SplashIn, true));
                Assert.AreEqual(0f, UiMotion.Shake(t, true));
                Assert.AreEqual(0f, UiMotion.PauseOffset(t, true));
                Assert.AreEqual(Vector3.zero, UiMotion.Breath(t * 10f, true));
            }
            Assert.AreEqual(1f, UiMotion.ButtonScale(true, true, true));
        }

        [Test]
        public void ReducedEffectsStillFadeIn()
        {
            float half = UiMotion.Appear(UiMotion.FadeTime * 0.5f, true);
            Assert.Greater(half, 0f); Assert.Less(half, 1f);
            Assert.AreEqual(1f, UiMotion.Appear(UiMotion.FadeTime, true));
            Assert.AreEqual(0f, UiMotion.Appear(-0.01f, true), "nothing shows before it is due");
        }

        [Test]
        public void NoMenuMotionScalesPastTheCap()
        {
            foreach (float t in Times)
            {
                Assert.LessOrEqual(UiMotion.Slam(t, UiMotion.StampFrom, UiMotion.StampSlam, false), UiMotion.MaxScale);
                Assert.LessOrEqual(UiMotion.Slam(t, UiMotion.NameFrom, UiMotion.NameSlam, false), UiMotion.MaxScale);
                Assert.LessOrEqual(UiMotion.Pop(t, UiMotion.CountPopFrom, UiMotion.CountPop, false), UiMotion.MaxScale);
            }
        }

        [Test]
        public void InkWipeCoversThenClearsInTime()
        {
            Assert.AreEqual(1f, UiMotion.WipeCover(0f, false));
            Assert.AreEqual(0f, UiMotion.WipeCover(UiMotion.WipeTime, false));
            float prev = 2f;
            for (float t = 0f; t <= UiMotion.WipeTime; t += 0.01f) { float c = UiMotion.WipeCover(t, false); Assert.LessOrEqual(c, prev); prev = c; }
        }

        [Test]
        public void ReducedWipeIsAFadeThatEnds()
        {
            Assert.AreEqual(0.5f, UiMotion.WipeCover(UiMotion.WipeFadeTime * 0.5f, true), 1e-4f);
            Assert.AreEqual(0f, UiMotion.WipeCover(UiMotion.WipeFadeTime, true));
        }

        [Test]
        public void StampShakeIsCappedAndShort()
        {
            float max = 0f;
            foreach (float t in Times) max = Mathf.Max(max, Mathf.Abs(UiMotion.Shake(t, false)));
            Assert.LessOrEqual(max, UiMotion.ShakePx);
            Assert.Greater(max, 0f);
            Assert.AreEqual(0f, UiMotion.Shake(UiMotion.ShakeTime, false));
        }

        [Test]
        public void PauseSlidesUpToRest()
        {
            Assert.AreEqual(-UiMotion.PauseSlide, UiMotion.PauseOffset(0f, false), 1e-4f);
            Assert.AreEqual(0f, UiMotion.PauseOffset(UiMotion.PauseIn, false), 1e-4f);
            Assert.AreEqual(1f, UiMotion.PauseAlpha(UiMotion.PauseIn));
        }

        [Test]
        public void ButtonGrowsOnHoverAndDipsOnPress()
        {
            Assert.Greater(UiMotion.ButtonScale(true, false, false), 1f);
            Assert.Less(UiMotion.ButtonScale(true, true, false), 1f);
            Assert.AreEqual(1f, UiMotion.ButtonScale(false, false, false));
        }

        [Test]
        public void TitleBreathStaysSmall()
        {
            for (float t = 0f; t < 60f; t += 0.25f) Assert.LessOrEqual(UiMotion.Breath(t, false).magnitude, 0.4f);
        }

        [Test]
        public void CountProgressRunsZeroToOne()
        {
            Assert.AreEqual(0f, UiMotion.CountProgress(100, 100, 140));
            Assert.AreEqual(0.5f, UiMotion.CountProgress(120, 100, 140), 1e-4f);
            Assert.AreEqual(1f, UiMotion.CountProgress(140, 100, 140));
            Assert.AreEqual(1f, UiMotion.CountProgress(100, 100, 100), "no count: done");
        }

        // ---- the HUD

        [Test]
        public void BannerSlamsDownToRest()
        {
            Assert.AreEqual(HudMotion.BannerFrom, HudMotion.BannerScale(0f, false), 1e-4f);
            Assert.AreEqual(1f, HudMotion.BannerScale(HudMotion.BannerSlam, false), 1e-4f);
        }

        [Test]
        public void BannerHoldsStillInTheMiddle()
        {
            Assert.AreEqual(1f, HudMotion.BannerScale(0.5f, false), 1e-4f);
            Assert.AreEqual(0f, HudMotion.BannerSlide(0.5f, false));
        }

        [Test]
        public void BannerIsOffTheCrosshairByOneSecond()
        {
            Assert.LessOrEqual(HudMotion.BannerGone, 1f);
            float slide = HudMotion.BannerSlide(HudMotion.BannerGone, false);
            Assert.GreaterOrEqual(slide - 2700f * 0.5f, 0f, "the 2700 px band's left edge is right of the screen centre");
        }

        [Test]
        public void ReducedBannerFadesOutByTheSameMoment()
        {
            Assert.AreEqual(1f, HudMotion.BannerAlphaCap(HudMotion.BannerHold, true));
            Assert.AreEqual(0f, HudMotion.BannerAlphaCap(HudMotion.BannerGone, true));
            Assert.AreEqual(1f, HudMotion.BannerAlphaCap(HudMotion.BannerGone, false), "full effects slide it out instead");
        }

        [Test]
        public void ReducedEffectsNeverScaleOrSlideTheHud()
        {
            foreach (float t in Times)
            {
                Assert.AreEqual(1f, HudMotion.BannerScale(t, true));
                Assert.AreEqual(0f, HudMotion.BannerSlide(t, true));
                Assert.AreEqual(1f, HudMotion.StripScale(t, true));
                Assert.AreEqual(1f, HudMotion.TickScale(t, true));
            }
        }

        [Test]
        public void NoHudMotionScalesPastTheCap()
        {
            foreach (float t in Times)
            {
                Assert.LessOrEqual(HudMotion.BannerScale(t, false), UiMotion.MaxScale);
                Assert.LessOrEqual(HudMotion.StripScale(t, false), UiMotion.MaxScale);
                Assert.LessOrEqual(HudMotion.TickScale(t, false), UiMotion.MaxScale);
            }
        }

        [Test]
        public void StripPopsFrom108ToOneIn100ms()
        {
            Assert.AreEqual(1.08f, HudMotion.StripScale(0f, false), 1e-4f);
            Assert.AreEqual(1f, HudMotion.StripScale(HudMotion.StripPop, false), 1e-4f);
        }

        [Test]
        public void TickPulseIsOneBumpBackToRest()
        {
            Assert.AreEqual(1f, HudMotion.TickScale(0f, false), 1e-4f);
            Assert.AreEqual(HudMotion.TickPeak, HudMotion.TickScale(HudMotion.TickPulse * 0.5f, false), 1e-3f);
            Assert.AreEqual(1f, HudMotion.TickScale(HudMotion.TickPulse, false));
        }

        [Test]
        public void BeatIgnoresTheNumbers()
        {
            Assert.IsTrue(HudMotion.SameBeat("HOLD THE ZONE · 40%", "HOLD THE ZONE · 100%"));
        }

        [Test]
        public void BeatTellsTwoBeatsApart()
        {
            Assert.IsFalse(HudMotion.SameBeat("HOLD THE ZONE · 99%", "UPLINK READY"));
            Assert.IsFalse(HudMotion.SameBeat("HOLD THE ZONE", "HOLD THE ZONE · 5%"), "a longer line is another beat");
        }

        [Test]
        public void NoStripIsItsOwnBeat()
        {
            Assert.IsTrue(HudMotion.SameBeat(null, null));
            Assert.IsFalse(HudMotion.SameBeat(null, "GET TO THE UPLINK"));
        }

        [Test]
        public void TickChimesOncePerCrossing()
        {
            var w = new TickWatch(3);
            Assert.IsFalse(w.Step(0, false));
            Assert.IsTrue(w.Step(0, true));
            Assert.IsFalse(w.Step(0, true), "staying lit is not a new crossing");
            Assert.IsFalse(w.Step(0, false));
            Assert.IsTrue(w.Step(0, true), "spent and refilled: a second crossing");
        }

        [Test]
        public void TickAlreadyLitAtTheStartNeverChimes()
        {
            var w = new TickWatch(3);
            Assert.IsFalse(w.Step(1, true));
            w.Reset();
            Assert.IsFalse(w.Step(1, true), "a new raid only learns the state");
        }

        [Test]
        public void TickLitUnderTheMapDoesNotChimeLater()
        {
            var w = new TickWatch(3);
            w.Step(2, false);
            Assert.IsFalse(w.Step(2, true, false), "lit while the map hides the HUD");
            Assert.IsFalse(w.Step(2, true, true), "the map closing over a lit tick");
        }

        // ---- the cue rows and the volume

        [Test]
        public void BandwidthChimeRisesWithTheSlot()
        {
            Assert.Less(UiCues.BwChime(0).Pitch, UiCues.BwChime(1).Pitch);
            Assert.Less(UiCues.BwChime(1).Pitch, UiCues.BwChime(2).Pitch);
        }

        [Test]
        public void CountTickRisesAndIsRateLimited()
        {
            Assert.Less(UiCues.CountTick(0f).Pitch, UiCues.CountTick(1f).Pitch);
            Assert.GreaterOrEqual(UiCues.CountTick(0.5f).Gap, 0.1f, "about 30 chimes over the count, not 50");
        }

        [Test]
        public void StampIsLouderThanACountTick()
        {
            Assert.Greater(UiCues.Stamp(true).Volume, UiCues.CountTick(1f).Volume);
            Assert.Greater(UiCues.NameStamp.Volume, UiCues.Sticker.Volume * 0.9f);
        }

        [Test]
        public void StampSaysDoneAndFailedApart()
        {
            Assert.AreNotEqual(UiCues.StampAfter(true).Sound, UiCues.StampAfter(false).Sound);
        }

        [Test]
        public void EveryUiCueHasASynthSound()
        {
            var cues = new[] { UiCues.SplashIn, UiCues.NameStamp, UiCues.Sticker, UiCues.InkWipe, UiCues.CountTick(0.5f), UiCues.CountDone, UiCues.Stamp(true), UiCues.Stamp(false),
                UiCues.StampAfter(true), UiCues.StampAfter(false), UiCues.PauseIn, UiCues.BeatTick, UiCues.BwChime(0), UiCues.EffectsPreview };
            foreach (var c in cues) { Assert.AreNotEqual(Sfx.None, c.Sound); Assert.Greater(c.Volume, 0f); Assert.LessOrEqual(c.Volume, 1f); }
        }

        [Test]
        public void HoverIsQuieterThanAClick()
        {
            Assert.Less(UiSfx.Level(Sfx.UiHover, 1f, 0.5f, 1f), UiSfx.Level(Sfx.UiClick, 1f, 0.5f, 1f));
        }

        [Test]
        public void EffectsVolumeScalesEveryUiSound()
        {
            Assert.AreEqual(0.25f, UiSfx.Level(Sfx.UiClick, 1f, 0.5f, 0.5f), 1e-5f);
        }

        [Test]
        public void EffectsAtZeroSilencesUiSounds()
        {
            Assert.AreEqual(0f, UiSfx.Level(Sfx.UiConfirm, 1f, 0.5f, 0f));
        }

        [Test]
        public void EffectsVolumeScalesTheWorldVoices()
        {
            Assert.AreEqual(0.4f, HlAudio.Mixed(0.8f, 0.5f), 1e-5f);
            Assert.AreEqual(0.8f, HlAudio.Mixed(0.8f, 2f), 1e-5f, "clamped to full");
        }

        [Test]
        public void HlAudioMasterIsTheBaseWithNoGame()
        {
            var go = new GameObject("audio test");
            Assume.That(HlGame.Instance == null, "EditMode: no game, so the effects volume is 1");
            try { var a = go.AddComponent<HlAudio>(); a.Master = 0.6f; Assert.AreEqual(0.6f, a.Master, 1e-5f); }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void PodArrowUpLeftSitsBelowTheTopLeftStack()
        {
            Assert.IsTrue(PodWatch.EdgeArrow(new Vector3(-400, 1500, 30), 1920, 1080, 190, out var pos, out _));
            Assert.LessOrEqual(pos.y, 1080f - 438f - 30f, "the stack ends at y 438 (Comms); the arrow keeps half its size clear");
        }

        [Test]
        public void PodArrowOnTopEdgeSitsBelowThePartnerCard()
        {
            Assert.IsTrue(PodWatch.EdgeArrow(new Vector3(300, 2000, 30), 1920, 1080, 190, out var pos, out _));
            Assert.Greater(pos.x, Hardlight.Runtime.Ui.PartnerCard.At.x, "the arrow lands under the co-op card's span");
            float cardFoot = -Hardlight.Runtime.Ui.PartnerCard.At.y + Hardlight.Runtime.Ui.PartnerCard.Size.y;
            Assert.LessOrEqual(pos.y, 1080f - cardFoot - 30f, "half an arrow clear of the card's foot");
        }

        [Test]
        public void UiSoundTakesAFreeVoiceFirst()
        {
            Assert.AreEqual(2, UiSfx.Pick(new[] { true, true, false, true }, new[] { 1f, 2f, 3f, 0.5f }));
        }

        [Test]
        public void UiSoundStealsTheOldestVoice()
        {
            Assert.AreEqual(3, UiSfx.Pick(new[] { true, true, true, true }, new[] { 1f, 2f, 3f, 0.5f }));
        }

        [Test]
        public void PodArrowZoneCoversTheCommsCard()
        {
            Assert.GreaterOrEqual(PodWatch.HudTopLeftW, Hardlight.Runtime.Ui.CommsCard.At.x + Hardlight.Runtime.Ui.CommsCard.Width);
            Assert.GreaterOrEqual(PodWatch.HudTopLeftH, -Hardlight.Runtime.Ui.CommsCard.At.y + Hardlight.Runtime.Ui.CommsCard.Height);
        }
    }
}
