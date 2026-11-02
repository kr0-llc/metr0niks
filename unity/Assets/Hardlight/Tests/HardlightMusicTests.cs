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
        static MusicCue Raid(int level, int wave, bool ot = false) => MusicPlan.For(Phase.Raid, level, wave, ot, false, false, false);

        [Test] public void MenusGetMenuMusic_GarageAndBriefingTheirOwn()
        {
            Assert.AreEqual(MusicCue.Menu, MusicPlan.For(Phase.Title, 1, 0, false, false, false, false));
            Assert.AreEqual(MusicCue.Menu, MusicPlan.For(Phase.Lobby, 1, 0, false, false, false, false));
            Assert.AreEqual(MusicCue.Garage, MusicPlan.For(Phase.Garage, 3, 0, false, false, false, false));
            Assert.AreEqual(MusicCue.Briefing, MusicPlan.For(Phase.Briefing, 3, 0, false, false, false, false));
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

        [Test] public void OvertimeBeatsEverything() { Assert.AreEqual(MusicCue.Overtime, Raid(5, 6, true)); Assert.AreEqual(MusicCue.Overtime, Raid(1, 3, true)); }

        [Test] public void TheEndOfARaidIsASting_AndDeathBeatsClimbComplete()
        {
            Assert.AreEqual(MusicCue.Defeat, MusicPlan.For(Phase.Raid, 2, 3, false, true, true, false));
            Assert.AreEqual(MusicCue.Extract, MusicPlan.For(Phase.Raid, 2, 5, false, true, false, false));
            Assert.AreEqual(MusicCue.Victory, MusicPlan.For(Phase.Report, 5, 5, false, false, false, true));
            Assert.AreEqual(MusicCue.Defeat, MusicPlan.For(Phase.Report, 1, 0, false, false, true, true));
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
            Assert.IsTrue(System.IO.File.Exists("Assets/Hardlight/Resources/HlAudio/Music/music-netsight.mp3"));
        }

        [Test] public void NetsightDucksTheRaidTrack_AndFadesTheLayerIn()
        {
            Assert.AreEqual(1f, MusicPlan.DuckGain(0f)); Assert.AreEqual(0f, MusicPlan.LayerGain(0f));
            Assert.Less(MusicPlan.DuckGain(1f), 0.6f); Assert.Greater(MusicPlan.LayerGain(1f), 0.3f);
        }

        [Test] public void EveryDistrictHasAName_AndLevelsClamp()
        {
            Assert.AreEqual("Underpass", BriefingScreen.DistrictName(1)); Assert.AreEqual("Terminus Yard", BriefingScreen.DistrictName(5));
            Assert.AreEqual("Terminus Yard", BriefingScreen.DistrictName(9)); Assert.AreEqual("Underpass", BriefingScreen.DistrictName(0));
        }
    }
}
