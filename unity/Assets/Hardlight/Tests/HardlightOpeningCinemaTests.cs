using Hardlight.Runtime;
using Hardlight.Runtime.CityMap;
using Hardlight.Runtime.Ui;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // kr0 2026-12-01 (desk c486cf57): the opening's first city map is a cinematic (camera eases in, the garage pulses amber, zoom, garage) with a
    // simplified HUD; Dao greets on the first TO METR0NIKS map instead. EditMode, no render, one rule per test.
    public sealed class HardlightOpeningCinemaTests
    {
        GameObject root; HlGame g; CityMapScreen map;
        [TearDown] public void Drop() { if (root != null) Object.DestroyImmediate(root); root = null; }

        static Campaign Opening0() { var s = CampaignSave.NewCampaign(11); s.Opening = Opening.Intro; return new Campaign(s); }
        void Open(Campaign c) { root = new GameObject("game"); g = root.AddComponent<HlGame>(); g.Campaign = c; map = CityMapScreen.Create(g); map.Show(true); }

        // ---- the state machine (no engine)

        [Test] public void Machine_RunsEase_Pulse_Zoom_Fade_Done_InOrder()
        {
            var c = new OpeningCinema(); Assert.IsFalse(c.Running);
            c.Start(); Assert.AreEqual(CinemaPhase.Ease, c.Phase);
            Assert.IsFalse(c.Tick(99f), "the camera phases wait for the camera, not the clock"); Assert.AreEqual(CinemaPhase.Ease, c.Phase);
            c.Advance(); Assert.AreEqual(CinemaPhase.Pulse, c.Phase);
            Assert.IsFalse(c.Tick(OpeningCinema.PulseTime * 0.5f)); Assert.IsTrue(c.Tick(OpeningCinema.PulseTime)); Assert.AreEqual(CinemaPhase.Zoom, c.Phase);
            c.Advance(); Assert.AreEqual(CinemaPhase.Fade, c.Phase);
            Assert.IsTrue(c.Tick(OpeningCinema.FadeTime)); Assert.AreEqual(CinemaPhase.Done, c.Phase); Assert.IsFalse(c.Running);
        }

        [Test] public void Machine_AHurry_EndsOnlyTheTimedBeatInProgress()
        {
            var c = new OpeningCinema(); c.Start(); c.Hurry(); Assert.AreEqual(CinemaPhase.Ease, c.Phase, "a camera phase is the screen's to snap");
            c.Advance(); c.Hurry(); Assert.IsTrue(c.Tick(0f)); Assert.AreEqual(CinemaPhase.Zoom, c.Phase, "one press: one beat");
            c.Hurry(); Assert.AreEqual(CinemaPhase.Zoom, c.Phase);
        }

        // ---- the screen

        [Test] public void TheCinematic_HidesTheMenuPieces_AndKeepsTheTitleAndBrackets()
        {
            Open(Opening0());
            Assert.IsTrue(map.Feed.gameObject.activeSelf && map.BankChip.gameObject.activeSelf, "the plain map shows them");
            map.PlayCinema(null);
            Assert.IsTrue(map.Cinematic); Assert.AreEqual(CinemaPhase.Ease, map.CinemaPhase);
            Assert.IsFalse(map.CityViewButton.gameObject.activeSelf, "no OPEN CITY VIEW over the cinematic");
            Assert.IsFalse(map.Feed.gameObject.activeSelf, "no Dao webcam");
            Assert.IsFalse(map.BankChip.gameObject.activeSelf, "no bank chip");
            Assert.IsFalse(map.CrackShown, "no op chip");
            Assert.IsFalse(map.OrbitRoot.gameObject.activeSelf, "no orbit card");
            Assert.AreEqual("", map.Hint.text, "no key hint");
            Assert.AreEqual(Garage, map.Selected, "the garage is the selected node");
        }

        [Test] public void TheCinematic_ShowsNoCard_EvenWhileTheCameraIsStill()
        {
            Open(Opening0()); map.PlayCinema(null);
            Until(CinemaPhase.Pulse); map.Tick(0.05f);
            Assert.IsFalse(map.World.Busy, "the pulse beat holds the camera still");
            Assert.IsFalse(map.OrbitRoot.gameObject.activeSelf, "kr0 2026-12-02: no orbit card, it is an animation");
            Assert.IsFalse(map.MarkerTag(Garage).gameObject.activeSelf, "no garage chip either");
        }
        const int Garage = CityMapScreen.Garage;

        [Test] public void TheCinematic_PicksNothing_ByKeyOrClick()
        {
            Open(Opening0()); map.PlayCinema(null);
            Assert.IsFalse(map.Select(1)); Assert.AreEqual("not now", map.PressStart()); Assert.IsFalse(map.PressDigit(0));
            map.PressOrbit(); Assert.AreEqual(MapPhase.Orbit, map.Phase); Assert.AreEqual(Garage, map.Selected);
        }

        /// Steps the map in 50 ms ticks until the cinematic reaches phase p (a bound of 20 s).
        void Until(CinemaPhase p) { for (int i = 0; i < 400 && map.CinemaPhase != p; i++) map.Tick(0.05f); }

        [Test] public void TheCinematic_EasesIn_Pulses_Zooms_ThenHandsOverToTheGarage()
        {
            Open(Opening0()); int done = 0; map.PlayCinema(() => done++);
            Assert.IsTrue(map.World.Busy, "the camera eases in");
            Until(CinemaPhase.Pulse); Assert.AreEqual(CinemaPhase.Pulse, map.CinemaPhase); Assert.IsFalse(map.World.Busy);
            Until(CinemaPhase.Zoom); Assert.AreEqual(CinemaPhase.Zoom, map.CinemaPhase); Assert.IsTrue(map.World.Busy, "zooming into the garage");
            Assert.AreEqual(0, done);
            Until(CinemaPhase.Fade); Assert.AreEqual(CinemaPhase.Fade, map.CinemaPhase); Assert.AreEqual(0, done, "the fade runs before the garage opens");
            Until(CinemaPhase.Off); Assert.AreEqual(1, done, "the garage opens once"); Assert.IsFalse(map.Cinematic);
        }

        [Test] public void AHurry_EndsOneBeatAtATime_AndNeverSkipsTheCinematic()
        {
            Open(Opening0()); int done = 0; map.PlayCinema(() => done++);
            map.Hurry(); Assert.AreEqual(CinemaPhase.Pulse, map.CinemaPhase, "the ease-in snaps to its end");
            map.Hurry(); map.Tick(0.01f); Assert.AreEqual(CinemaPhase.Zoom, map.CinemaPhase, "the pulse ends");
            map.Hurry(); Assert.AreEqual(CinemaPhase.Fade, map.CinemaPhase, "the zoom snaps");
            Assert.AreEqual(0, done, "still not in the garage");
            map.Hurry(); map.Tick(0.01f); Assert.AreEqual(1, done);
        }

        [Test] public void Back_DuringTheCinematic_HurriesIt_AndStaysOnTheMap()
        {
            Open(Opening0()); map.PlayCinema(null);
            Assert.IsTrue(map.Back(), "Esc is consumed: it does not leave the map"); Assert.AreEqual(CinemaPhase.Pulse, map.CinemaPhase);
        }

        [Test] public void AfterTheCinematic_TheMapShowsItsPiecesAgain_OnTheNextVisit()
        {
            Open(Opening0()); map.PlayCinema(null); map.Hurry(); map.Hurry(); map.Tick(0.01f); map.Hurry(); map.Hurry(); map.Tick(0.01f);
            Assert.IsFalse(map.Cinematic);
            map.Show(false); map.Show(true);
            Assert.IsTrue(map.Feed.gameObject.activeSelf && map.BankChip.gameObject.activeSelf);
            Assert.AreEqual("", map.Hint.text, "no key hint (kr0 desk 6bee529f)");
        }

        // ---- Dao

        [Test] public void Dao_DoesNotGreet_OnTheCinematicMap_ButOnTheFirstMapAfterTheGarageBeats()
        {
            Assert.IsFalse(HlGame.DaoGreetDue(true, false, Opening.Intro, false, false), "the opening's first map: garage beats not done");
            Assert.IsFalse(HlGame.DaoGreetDue(true, false, Opening.SkipBits & ~Opening.CalBlackout, false, false), "powers not calibrated yet");
            Assert.IsTrue(HlGame.DaoGreetDue(true, false, Opening.SkipBits, false, false), "TO METR0NIKS after the garage beats: Dao introduces the map");
        }

        [Test] public void EndOfDz33sContact_StartsTheCinematic_NotDao()
        {
            root = new GameObject("game"); g = root.AddComponent<HlGame>(); g.Campaign = Opening0();
            Assert.IsFalse(g.TryGreetDao(true), "no greeting before the garage beats");
            Assert.IsFalse(g.Campaign.OpeningHas(Opening.DaoMet));
        }

        [Test] public void Coop_NeverPlaysTheCinematic()
        {
            Assert.IsFalse(HlGame.MapOpening(Opening0(), true), "a room lifts the opening");
        }
    }
}
