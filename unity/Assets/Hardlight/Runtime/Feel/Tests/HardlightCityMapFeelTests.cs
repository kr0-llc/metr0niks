using Hardlight.Runtime.CityMap;
using Hardlight.Runtime.Feel;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // The city map's feel (GDD-D230, juicer 2026-11-30): CityMapFeel's pure numbers and StepHolo's feed. View rules only; no sound plays
    // (AudioGate mutes automated runs). One rule per test.
    public class HardlightCityMapFeelTests
    {
        static StepRow Row(int i, StepKind k, StepMark m) => new StepRow { Index = i, Kind = k, Mark = m };

        [Test]
        public void ThePlanetTurnsSlowly_AndEasesIn_AfterAMove()
        {
            Assert.AreEqual(0f, CityMapFeel.Turn(5f, 0f, false, false), 1e-5f, "no pop when a camera move ends");
            float max = 0f; for (float t = 0f; t < CityMapFeel.TurnPeriod; t += 0.1f) max = Mathf.Max(max, Mathf.Abs(CityMapFeel.Turn(t, 9f, false, false)));
            Assert.That(max, Is.GreaterThan(CityMapFeel.TurnDeg * 0.9f).And.LessThanOrEqualTo(CityMapFeel.TurnDeg + 1e-4f));
            Assert.GreaterOrEqual(CityMapFeel.TurnPeriod, 20f, "a slow turn, not a spin");
        }

        [Test]
        public void TheDistrictDriftsLessThanThePlanet()
        {
            float p = 0f, d = 0f;
            for (float t = 0f; t < 30f; t += 0.1f) { p = Mathf.Max(p, Mathf.Abs(CityMapFeel.Turn(t, 9f, false, false))); d = Mathf.Max(d, Mathf.Abs(CityMapFeel.Turn(t, 9f, true, false))); }
            Assert.Less(d, p * 0.5f, "the route has to stay put to be read");
        }

        [Test]
        public void ReducedEffects_HoldTheCameraStill()
        {
            Assert.AreEqual(0f, CityMapFeel.Turn(3f, 9f, false, true));
            Assert.AreEqual(0f, CityMapFeel.Hover(3f, 9f, true));
            Assert.AreEqual(Vector2.zero, CityMapFeel.LandShake(0.05f, true));
        }

        [Test]
        public void TheNextMarker_PulsesMoreThanAKrewOrStateOne()
        {
            float Max(MarkMood m) { float x = 0f; for (float t = 0f; t < 10f; t += 0.02f) x = Mathf.Max(x, CityMapFeel.MarkerPulse(m, t, false)); return x; }
            Assert.Greater(Max(MarkMood.Next), Max(MarkMood.Krew));
            Assert.Greater(Max(MarkMood.Next), Max(MarkMood.State));
            Assert.AreEqual(1f, Max(MarkMood.Still), 1e-5f, "a coming-soon marker stays still");
        }

        [Test]
        public void NoMarkerPulse_StrobesOrPassesTheCap()
        {
            Assert.LessOrEqual(Mathf.Max(CityMapFeel.NextHz, CityMapFeel.KrewHz, CityMapFeel.StateHz, CityMapFeel.CurrentHz), CityMapFeel.MaxHz);
            foreach (MarkMood m in System.Enum.GetValues(typeof(MarkMood)))
                for (float t = 0f; t < 10f; t += 0.05f) Assert.LessOrEqual(CityMapFeel.MarkerPulse(m, t, false), CityMapFeel.MaxPulse);
        }

        [Test]
        public void ReducedEffects_HoldEveryMarkerAndNodeSteady()
        {
            foreach (MarkMood m in System.Enum.GetValues(typeof(MarkMood))) Assert.AreEqual(1f, CityMapFeel.MarkerPulse(m, 0.7f, true));
            Assert.AreEqual(1f, CityMapFeel.NodePulse(Row(1, StepKind.Unknown, StepMark.Ahead), 0.4f, true));
            Assert.AreEqual(1f, CityMapFeel.NodePulse(Row(0, StepKind.Liberation, StepMark.Current), 0.4f, true));
        }

        [Test]
        public void MarkerMoods_FollowTheMapColours_AmberNextPinkKrewRedState()
        {
            Assert.AreEqual(MarkMood.Next, CityMapFeel.MoodOf(1, DistrictState.Open, false));
            Assert.AreEqual(MarkMood.Krew, CityMapFeel.MoodOf(1, DistrictState.Done, false));
            Assert.AreEqual(MarkMood.Krew, CityMapFeel.MoodOf(CityMapState.Garage, DistrictState.Locked, false), "the garage is the Krew's");
            Assert.AreEqual(MarkMood.State, CityMapFeel.MoodOf(3, DistrictState.Locked, false));
            Assert.AreEqual(MarkMood.Still, CityMapFeel.MoodOf(2, DistrictState.Open, true), "coming soon is grey and still");
        }

        [Test]
        public void TheQuestionMarkNode_Breathes()
        {
            var q = Row(1, StepKind.Unknown, StepMark.Ahead);
            float lo = 9f, hi = 0f; for (float t = 0f; t < 2f; t += 0.02f) { float s = CityMapFeel.NodePulse(q, t, false); lo = Mathf.Min(lo, s); hi = Mathf.Max(hi, s); }
            Assert.AreEqual(1f, lo, 1e-3f); Assert.AreEqual(1f + CityMapFeel.UnknownAmp, hi, 1e-3f);
        }

        [Test]
        public void TheCurrentNodeBeats_AndAheadAndDoneNodesStayStill()
        {
            float hi = 0f; for (float t = 0f; t < 2f; t += 0.02f) hi = Mathf.Max(hi, CityMapFeel.NodePulse(Row(0, StepKind.Liberation, StepMark.Current), t, false));
            Assert.Greater(hi, 1.1f);
            Assert.AreEqual(1f, CityMapFeel.NodePulse(Row(2, StepKind.Uplink, StepMark.Ahead), 0.3f, false));
            Assert.AreEqual(1f, CityMapFeel.NodePulse(Row(0, StepKind.Liberation, StepMark.Done), 0.3f, false));
        }

        [Test]
        public void TheRouteLightsUp_InOrder_InUnderASecond_EvenWithSixSteps()
        {
            Assert.AreEqual(0f, CityMapFeel.RevealScale(1, 0f, false), "the second node waits its turn");
            Assert.Greater(CityMapFeel.RevealScale(0, CityMapFeel.RevealGap, false), 0f);
            float end = 5 * CityMapFeel.RevealGap + CityMapFeel.RevealPop;
            Assert.LessOrEqual(end, 1f);
            for (int i = 0; i < 6; i++) Assert.AreEqual(1f, CityMapFeel.RevealScale(i, end, false), 1e-4f);
            Assert.Greater(CityMapFeel.RevealPitch(3), CityMapFeel.RevealPitch(2), "the ticks climb");
        }

        [Test]
        public void ReducedEffects_ShowTheRouteAtOnce()
        {
            for (int i = 0; i < 6; i++) Assert.AreEqual(1f, CityMapFeel.RevealScale(i, 0f, true));
        }

        [Test]
        public void Flashes_AreOneShot_CappedAndDimmedUnderReducedEffects()
        {
            Assert.LessOrEqual(CityMapFeel.FlashAlpha(0f, 5f, 0.3f, false), CityMapFeel.MaxFlash);
            Assert.AreEqual(0f, CityMapFeel.FlashAlpha(CityMapFeel.DiveFlashTime, CityMapFeel.DiveFlash, CityMapFeel.DiveFlashTime, false));
            Assert.Less(CityMapFeel.FlashAlpha(0f, CityMapFeel.DiveFlash, CityMapFeel.DiveFlashTime, true), CityMapFeel.FlashAlpha(0f, CityMapFeel.DiveFlash, CityMapFeel.DiveFlashTime, false) * 0.5f);
            Assert.GreaterOrEqual(CityMapFeel.MinFlashGap, CityMapFeel.LandFlashTime * 0.9f, "two flashes never run into a strobe");
        }

        [Test]
        public void TheDeployKick_RisesFastAndIsGoneBeforeTheRushLands()
        {
            Assert.AreEqual(0f, CityMapFeel.RushKick(0f, false), 1e-5f);
            float peak = 0f, at = 0f; for (float t = 0f; t < 0.4f; t += 0.005f) { float k = CityMapFeel.RushKick(t, false); if (k > peak) { peak = k; at = t; } }
            Assert.That(peak, Is.GreaterThan(CityMapFeel.RushKickFov * 0.6f).And.LessThanOrEqualTo(CityMapFeel.RushKickFov));
            Assert.Less(at, 0.12f, "the onset is quick");
            Assert.Less(CityMapFeel.RushKickTime, OrbitWorld.RushTime);
        }

        [Test]
        public void TheLandingShake_DecaysAndNeverPassesItsCap()
        {
            for (float t = 0f; t < 0.4f; t += 0.01f) { var s = CityMapFeel.LandShake(t, false); Assert.LessOrEqual(Mathf.Abs(s.x), CityMapFeel.LandShakeDeg); Assert.LessOrEqual(Mathf.Abs(s.y), CityMapFeel.LandShakeDeg); }
            Assert.AreEqual(Vector2.zero, CityMapFeel.LandShake(CityMapFeel.LandShakeTime, false));
        }

        [Test]
        public void TheCardsPopIn_Fast_AndOnlyFadeUnderReducedEffects()
        {
            Assert.AreEqual(CityMapFeel.CardFrom, CityMapFeel.CardScale(0f, false), 1e-5f);
            Assert.AreEqual(1f, CityMapFeel.CardScale(CityMapFeel.CardPop, false), 1e-5f);
            Assert.AreEqual(1f, CityMapFeel.CardAlpha(CityMapFeel.CardFade, false));
            Assert.LessOrEqual(CityMapFeel.CardPop + CityMapFeel.StepCardDelay, 0.25f, "the step card is readable inside a quarter second");
            Assert.AreEqual(1f, CityMapFeel.CardScale(0f, true), "reduced: no scale");
        }

        [Test]
        public void EveryMapMoment_HasASound_AndTheLandingIsLouderThanAHover()
        {
            foreach (MapCue c in System.Enum.GetValues(typeof(MapCue))) Assert.AreNotEqual(Sfx.None, CityMapFeel.CueFor(c).Sound, c.ToString());
            Assert.Greater(CityMapFeel.CueFor(MapCue.Land).Volume * UiSfx.Gain(CityMapFeel.CueFor(MapCue.Land).Sound),
                CityMapFeel.CueFor(MapCue.Hover).Volume * UiSfx.Gain(CityMapFeel.CueFor(MapCue.Hover).Sound));
            Assert.Less(CityMapFeel.CueFor(MapCue.Reveal).Volume, CityMapFeel.CueFor(MapCue.Dive).Volume, "the route's ticks sit under the dive");
        }

        [Test]
        public void TheNextOpsPing_GrowsAndFades_AndStopsUnderReducedEffects()
        {
            Assert.Less(CityMapFeel.PingSize(0f), CityMapFeel.PingSize(CityMapFeel.PingLife * 0.5f));
            Assert.Greater(CityMapFeel.PingFade(0f, false), CityMapFeel.PingFade(CityMapFeel.PingLife * 0.8f, false));
            Assert.AreEqual(0f, CityMapFeel.PingFade(CityMapFeel.PingLife, false));
            Assert.AreEqual(0f, CityMapFeel.PingFade(0.1f, true));
            Assert.LessOrEqual(CityMapFeel.PingLife, CityMapFeel.PingEvery, "one ping is gone before the next leaves");
        }

        // ---- the step card's holo feed

        [Test]
        public void TheHoloTunesIn_WithOneDip_NotAFlicker()
        {
            Assert.AreEqual(StepHolo.TuneDip, StepHolo.TuneAlpha(0f, false), 1e-5f);
            float last = 0f; for (float t = 0f; t <= StepHolo.TuneTime; t += 0.01f) { float a = StepHolo.TuneAlpha(t, false); Assert.GreaterOrEqual(a, last - 1e-5f, "it only rises"); last = a; }
            Assert.AreEqual(1f, StepHolo.TuneAlpha(StepHolo.TuneTime, false));
            Assert.AreEqual(1f, StepHolo.TuneAlpha(0f, true), "reduced: no dip");
        }

        [Test]
        public void TheHoloCaption_TypesOn_AndShowsAtOnceUnderReducedEffects()
        {
            Assert.AreEqual(1f, StepHolo.CaptionHidden(0f, false));
            Assert.AreEqual(0f, StepHolo.CaptionHidden(StepHolo.TypeTime, false));
            Assert.AreEqual(0f, StepHolo.CaptionHidden(0f, true));
        }

        [Test]
        public void AHoloBlip_LightsWhenTheScanCrossesIt_ThenFades()
        {
            Assert.AreEqual(1f, StepHolo.BlipLight(0f, 0f), 1e-5f);
            Assert.Greater(StepHolo.BlipLight(0f, 20f), StepHolo.BlipLight(0f, 120f), "it fades behind the bar");
            Assert.Less(StepHolo.BlipLight(0f, -20f), 0.5f, "dim before the bar reaches it");
        }

        [Test]
        public void TheHolo_KeepsUnderFortyImages_AndTheCaptionIsWholeWhileItTypesOn()
        {
            var go = new GameObject("t", typeof(RectTransform));
            try
            {
                var h = StepHolo.Build(go.transform, Vector2.zero);
                h.Show(StepKind.Uplink);
                Assert.LessOrEqual(h.GetComponentsInChildren<UnityEngine.UI.Image>(false).Length, 40, "the images showing");
                Assert.AreEqual(StepHolo.CaptionFor(StepKind.Uplink), h.Caption, "the wipe hides it; the text is never cut");
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
