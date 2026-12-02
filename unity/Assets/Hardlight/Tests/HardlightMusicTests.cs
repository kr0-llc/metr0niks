using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Ui;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Which music plays where (kr0 2026-11-02). Pure rules; the player itself is a view and never reaches the sim.
    public class HardlightMusicTests
    {
        static MusicCue Raid(int level, int wave) => MusicPlan.For(Phase.Raid, level, wave, false, false, false);

        [Test] public void MenusGetMenuMusic_GarageAndSplashTheirOwn()
        {
            Assert.AreEqual(MusicCue.Menu, MusicPlan.For(Phase.Title, 1, 0, false, false, false));
            Assert.AreEqual(MusicCue.Menu, MusicPlan.For(Phase.Lobby, 1, 0, false, false, false));
            Assert.AreEqual(MusicCue.Garage, MusicPlan.For(Phase.Garage, 3, 0, false, false, false));
            Assert.AreEqual(MusicCue.Briefing, MusicPlan.For(Phase.Splash, 3, 0, false, false, false));
        }

        [Test] public void RaidTrackFollowsTheLevel()
        {
            Assert.AreEqual(MusicCue.RaidEarly, Raid(1, 1)); Assert.AreEqual(MusicCue.RaidEarly, Raid(2, 4));
            Assert.AreEqual(MusicCue.RaidMid, Raid(3, 1)); Assert.AreEqual(MusicCue.RaidMid, Raid(4, 2));
            Assert.AreEqual(MusicCue.FinalLevel, Raid(5, 1)); Assert.AreEqual(MusicCue.FinalLevel, Raid(5, 5));
        }

        [Test] public void BossesOnWavesThreeAndFive_ExceptTheFinalLevel()
        {
            Assert.AreEqual(MusicCue.Boss, Raid(1, 3)); Assert.AreEqual(MusicCue.Boss, Raid(4, 5));
            Assert.AreEqual(MusicCue.RaidEarly, Raid(1, 4));
        }

        [Test] public void TheEndOfARaidIsASting_AndDeathBeatsClimbComplete()
        {
            Assert.AreEqual(MusicCue.Defeat, MusicPlan.For(Phase.Raid, 2, 3, true, true, false));
            Assert.AreEqual(MusicCue.Extract, MusicPlan.For(Phase.Raid, 2, 5, true, false, false));
            Assert.AreEqual(MusicCue.Victory, MusicPlan.For(Phase.Report, 5, 5, false, false, true));
            Assert.AreEqual(MusicCue.Defeat, MusicPlan.For(Phase.Report, 1, 0, false, true, true));
        }

        [Test] public void TheOpeningTrack_TakesOnlyTheCityMapAndGarage_WhileOn()
        {
            Assert.AreEqual(MusicCue.Intro, MusicPlan.WithIntro(MusicCue.Garage, true, Phase.CityMap));
            Assert.AreEqual(MusicCue.Intro, MusicPlan.WithIntro(MusicCue.Garage, true, Phase.Garage));
            Assert.AreEqual(MusicCue.Garage, MusicPlan.WithIntro(MusicCue.Garage, false, Phase.Garage));
            Assert.AreEqual(MusicCue.Menu, MusicPlan.WithIntro(MusicCue.Menu, true, Phase.Title));
            Assert.AreEqual(MusicCue.RaidEarly, MusicPlan.WithIntro(MusicCue.RaidEarly, true, Phase.Raid));
            Assert.IsTrue(MusicPlan.Loops(MusicCue.Intro));
        }

        [Test] public void TheOpeningTrack_StaysUntilTheFirstRealCityMap()
        {
            Assert.IsTrue(HlGame.IntroMusicStays(true, Phase.CityMap, false, true), "the intro and its map cinematic");
            Assert.IsTrue(HlGame.IntroMusicStays(true, Phase.Garage, false, false), "the first garage visit");
            Assert.IsFalse(HlGame.IntroMusicStays(true, Phase.CityMap, false, false), "TO METR0NIKS: the first real map, the music returns to normal");
            Assert.IsFalse(HlGame.IntroMusicStays(true, Phase.Title, true, false), "quit to the title");
            Assert.IsFalse(HlGame.IntroMusicStays(false, Phase.Garage, true, false));
        }

        [Test] public void OnlyTheStingsDoNotLoop()
        {
            foreach (MusicCue c in System.Enum.GetValues(typeof(MusicCue)))
                Assert.AreEqual(c != MusicCue.Extract && c != MusicCue.Victory && c != MusicCue.Defeat, MusicPlan.Loops(c), c.ToString());
        }

        [Test] public void EveryCueHasAFile_AndTheFileIsShipped()
        {
            foreach (MusicCue c in System.Enum.GetValues(typeof(MusicCue)))
            {
                if (c == MusicCue.None) { Assert.IsNull(MusicPlan.File(c)); continue; }
                Assert.IsNotNull(MusicPlan.File(c), c.ToString());
                Assert.IsTrue(System.IO.File.Exists($"Assets/Hardlight/Resources/{MusicPlan.Folder}{MusicPlan.File(c)}.mp3"), c.ToString());
            }
        }

        [Test] public void NetsightMuffles_OpenAtRest_ClosedAtFull_AndNeverJumps()
        {
            Assert.AreEqual(MusicPlan.OpenCutoff, MusicPlan.CutoffHz(0f), 0.01f);
            Assert.LessOrEqual(MusicPlan.CutoffHz(1f), 1000f); Assert.GreaterOrEqual(MusicPlan.CutoffHz(1f), 600f);
            float prev = MusicPlan.CutoffHz(0f);
            for (int i = 1; i <= 100; i++) { float c = MusicPlan.CutoffHz(i / 100f); Assert.LessOrEqual(c, prev); prev = c; }
        }

        [Test] public void NetsightPitchDropsGently_AndTheDuckIsSmall()
        {
            Assert.AreEqual(1f, MusicPlan.PitchAt(0f), 1e-5f);
            Assert.Less(MusicPlan.PitchAt(1f), 1f); Assert.Greater(MusicPlan.PitchAt(1f), 0.9f);
            Assert.AreEqual(1f, MusicPlan.DuckGain(0f)); Assert.GreaterOrEqual(MusicPlan.DuckGain(1f), 0.75f); Assert.Less(MusicPlan.DuckGain(1f), 1f);
        }

        [Test] public void NetsightLayerIsSilentAtRest_AndSubtleAtFull()
        {
            Assert.AreEqual(0f, MusicPlan.LayerGain(0f));
            Assert.Greater(MusicPlan.LayerGain(1f), 0.05f); Assert.LessOrEqual(MusicPlan.LayerGain(1f), 0.2f);
        }

        [Test] public void BreathEaseMovesTowardTheTarget_WithoutOvershoot()
        {
            float b = 0f;
            for (int i = 0; i < 10; i++) { float n = MusicPlan.EaseBreath(b, 1f, 0.016f); Assert.Greater(n, b); Assert.LessOrEqual(n, 1f); b = n; }
            Assert.Less(b, 0.7f);
        }

        [Test] public void NetsightBlipsAreDeterministic_NonSilent_AndQuiet()
        {
            var x = NetsightBlips.Samples(); var y = NetsightBlips.Samples();
            Assert.AreEqual(NetsightBlips.Rate * NetsightBlips.Seconds, x.Length);
            float peak = 0f; int active = 0;
            for (int i = 0; i < x.Length; i++) { Assert.AreEqual(x[i], y[i]); float m = Mathf.Abs(x[i]); if (m > peak) peak = m; if (m > 0.01f) active++; }
            Assert.Greater(peak, 0.1f); Assert.Less(peak, 0.95f);
            Assert.Less(active, x.Length / 4);                       // sparse: mostly silence
            Assert.AreEqual(0f, x[x.Length - 1]); Assert.AreEqual(0f, x[0]);   // the loop seam is silent
        }

        [Test] public void EveryDistrictHasAName_AndLevelsClamp()
        {
            Assert.AreEqual("Underpass", DropSplash.DistrictName(1)); Assert.AreEqual("Terminus Yard", DropSplash.DistrictName(5));
            Assert.AreEqual("Terminus Yard", DropSplash.DistrictName(9)); Assert.AreEqual("Underpass", DropSplash.DistrictName(0));
        }
    }
}
