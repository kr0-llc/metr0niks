using System.IO;
using System.Linq;
using Hardlight.Gen;
using Hardlight.Runtime;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine.InputSystem;

namespace Metr0niks.Sandbox.Tests
{
    // The Sandbox's lists and keys. Rules stay in the game: these tests only check what the Sandbox offers and that it calls the game's own entry points.
    public class SandboxTests
    {
        static WorldEntry Find(System.Collections.Generic.List<WorldEntry> l, string id) => l.First(w => w.Id == id);

        [Test]
        public void Worlds_ComeFromTheMapsFolder_AndFirstLightIsLoadable()
        {
            var dir = Path.Combine(Path.GetTempPath(), "sbmaps" + System.Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
            try
            {
                foreach (var n in new[] { "undercity", "foundry", "foundry2", "example", "firstlight" }) File.WriteAllText(Path.Combine(dir, n + ".json"), "{}");
                var l = SandboxCatalogue.Worlds(dir, "none.json", _ => true);
                Assert.That(Find(l, "undercity").Pickable, Is.True);
                Assert.That(Find(l, "foundry2").Label, Is.EqualTo("Foundry 2"));
                Assert.That(Find(l, "foundry2").Map, Is.EqualTo("foundry2"));
                Assert.That(l.Any(w => w.Id == "example"), Is.False);
                Assert.That(Find(l, "firstlight").Pickable, Is.True);
                Assert.That(Find(l, "firstlight").Kind, Is.EqualTo(WorldKind.FirstLight));
                var fl = SandboxCatalogue.SpecFor(Find(l, "firstlight"), SandboxCatalogue.Missions()[0], 1);
                Assert.That(fl.FirstLight && fl.Kind == RaidKind.Liberation, Is.True);
                Assert.That(Find(l, "open-arena").Pickable, Is.True);
            }
            finally { Directory.Delete(dir, true); }
        }

        [Test]
        public void SailOutLevels_ListedFromData_OrGreyedWhenTheFileIsMissing()
        {
            var missing = SandboxCatalogue.Worlds("none", "none.json", _ => true);
            Assert.That(Find(missing, "sailout-levels").Disabled, Is.EqualTo("waiting on SailOut's levels.json"));
            var f = Path.GetTempFileName();
            try
            {
                File.WriteAllText(f, "[{\"name\":\"Neon City 1\",\"scene\":\"x\",\"note\":\"first\"},{\"name\":\"Neon Undercity\",\"scene\":\"y\",\"note\":\"\"}]");
                var l = SandboxCatalogue.Worlds("none", f, _ => true);
                Assert.That(Find(l, "sailout:Neon City 1").Kind, Is.EqualTo(WorldKind.SailOutLevel));
                Assert.That(Find(l, "sailout:Neon Undercity").Pickable, Is.True);
                Assert.That(l.Any(w => w.Id == "sailout-levels"), Is.False);
            }
            finally { File.Delete(f); }
        }

        [Test]
        public void SailOutLevels_NotBuiltHere_AreGreyedWithAHint_AndAMissingPackIsNoted()
        {
            var f = Path.GetTempFileName();
            try
            {
                File.WriteAllText(f, "[{\"name\":\"Neon City 1\",\"scene\":\"Assets/SailOut/Levels/A.unity\",\"note\":\"street\"},{\"name\":\"Foundry v2\",\"scene\":\"Assets/SailOut/Levels/FoundryV2.unity\",\"note\":\"works\"}]");
                // this checkout has the Lab and the Foundry scene, not the Neon level, and neither pack
                System.Func<string, bool> scenes = p => p == SandboxCatalogue.SailOutLab || p.EndsWith("FoundryV2.unity");
                var l = SandboxCatalogue.Worlds("none", f, scenes, _ => false);
                var neon = Find(l, "sailout:Neon City 1"); var fo = Find(l, "sailout:Foundry v2");
                Assert.That(neon.Pickable, Is.False);
                Assert.That(neon.Disabled, Does.StartWith("not built in this checkout (A.unity)"));
                Assert.That(fo.Pickable, Is.True);
                Assert.That(fo.Note, Does.Contain(SandboxCatalogue.IndustrialPackDir));
                Assert.That(SandboxCatalogue.LevelBlock(new SailOutLevel { name = "Foundry v2", scene = "x" }, IsLab), Does.Contain("packs:link"));
                var withPacks = SandboxCatalogue.Worlds("none", f, scenes, _ => true);
                Assert.That(Find(withPacks, "sailout:Foundry v2").Note, Is.EqualTo("works"));
            }
            finally { File.Delete(f); }
        }

        static bool IsLab(string p) => p == SandboxCatalogue.SailOutLab;

        [Test]
        public void Missions_CoverEveryRaidKind_AndTheArenaHostsOnlyWalk()
        {
            var ms = SandboxCatalogue.Missions();
            foreach (RaidKind k in System.Enum.GetValues(typeof(RaidKind))) Assert.That(ms.Any(m => !m.Walk && !m.Warden && m.Kind == k), Is.True, k.ToString());
            var l = SandboxCatalogue.Worlds("none", "none.json", _ => true);
            var open = Find(l, "open-arena");
            foreach (var m in ms) Assert.That(SandboxCatalogue.MissionBlock(open, m) == null, Is.EqualTo(m.Walk), m.Label);
            var uc = new WorldEntry { Kind = WorldKind.Undercity }; var fo = new WorldEntry { Kind = WorldKind.Authored };
            Assert.That(SandboxCatalogue.MissionBlock(uc, ms.First(m => m.Kind == RaidKind.Convoy)), Is.Not.Null);
            Assert.That(SandboxCatalogue.MissionBlock(fo, ms.First(m => m.Kind == RaidKind.Convoy)), Is.Null);
            Assert.That(SandboxCatalogue.MissionBlock(fo, ms.First(m => m.Kind == RaidKind.Liberation)), Is.Not.Null);
        }

        [Test]
        public void SpecFor_NamesTheRightProfile()
        {
            var ms = SandboxCatalogue.Missions();
            Assert.That(SandboxCatalogue.SpecFor(new WorldEntry { Kind = WorldKind.OpenArena }, ms[0], 2).Profile, Is.EqualTo(ProfileId.Arena));
            Assert.That(SandboxCatalogue.SpecFor(new WorldEntry { Kind = WorldKind.Authored }, ms.First(m => m.Kind == RaidKind.Strike), 2).Profile, Is.EqualTo(ProfileId.FoundryBelt));
            Assert.That(SandboxCatalogue.SpecFor(new WorldEntry { Kind = WorldKind.Undercity }, ms.First(m => m.Kind == RaidKind.Liberation), 2).Kind, Is.EqualTo(RaidKind.Liberation));
        }

        [Test]
        public void OpenArena_RaidBuildsThroughTheGame_WithoutADistrictBranch()
        {
            try
            {
                ArenaGen.Open = true; ArenaGen.OpenCover = false;
                var r = new Raid(SandboxCatalogue.SpecFor(new WorldEntry { Kind = WorldKind.OpenArena }, SandboxCatalogue.Missions()[0], 1), 4, 1, false, HlTune.Seed);
                Assert.That(r.District.Grid.W, Is.EqualTo(ArenaGen.OpenSize));
                Assert.That(RaidSpec.FromWire(1, 0, (byte)ProfileId.Arena, 0, 0), Is.Null, "an arena never comes from the wire");
            }
            finally { ArenaGen.Open = false; ArenaGen.OpenCover = true; }
        }

        [Test]
        public void KeyGate_StandsDownForTextFocusAndTheFeedbackCard()
        {
            Assert.That(SandboxGate.KeysLive(false, false), Is.True);
            Assert.That(SandboxGate.KeysLive(true, false), Is.False, "a Sandbox text field has focus");
            Assert.That(SandboxGate.KeysLive(false, true), Is.False, "the feedback card owns the keyboard");
        }

        [Test]
        public void Watch_EndsWhenF9TurnsTheAutopilotOff_AndDoesNotFreeTheCamera()
        {
            var m = new SandboxMode();
            Assert.That(m.ToggleWatch(), Is.True);
            Assert.That(m.WantFree, Is.False, "Watch keeps the chase camera so the HUD keeps ticking");
            Assert.That(m.Reconcile(true), Is.False, "autopilot still on: Watch goes on");
            Assert.That(m.Reconcile(false), Is.True, "F9 turned the autopilot off: Watch is over");
            Assert.That(m.Watching, Is.False);
            Assert.That(m.Reconcile(false), Is.False, "outside Watch F9 is the game's own");
            Assert.That(m.ToggleWatch(), Is.True); Assert.That(m.ToggleWatch(), Is.False, "F10 again hands the mech back");
        }

        [Test]
        public void EscPause_FreezesTheWorldButKeepsTheCamera_AndComposesWithTheFreeze()
        {
            var m = new SandboxMode();
            m.ToggleEsc();
            Assert.That(m.WantPaused, Is.True); Assert.That(m.WantFree, Is.False);
            m.Frozen = true; m.EscPaused = false;
            Assert.That(m.WantPaused, Is.True, "F4 alone still freezes"); Assert.That(m.WantFree, Is.True);
            m.EscPaused = true; m.Frozen = false;
            Assert.That(m.WantPaused, Is.True, "unfreezing under the Esc card does not run the world");
            m.Reset();
            Assert.That(m.WantPaused, Is.False); Assert.That(m.Watching, Is.False);
        }

        [Test]
        public void Strip_EscSaysPauseOrResume_AndWatchDoesNotListMechControls()
        {
            var s = new SandboxState { Playing = true };
            Assert.That(SandboxKeys.StripText(s, KeyMap.Default), Does.Contain("Esc pause"));
            s.Paused = true;
            Assert.That(SandboxKeys.StripText(s, KeyMap.Default), Does.Contain("Esc resume"));
            var w = new SandboxState { Playing = true, Watching = true };
            string t = SandboxKeys.StripText(w, KeyMap.Default);
            Assert.That(t, Does.Contain("the AI plays")); Assert.That(t, Does.Not.Contain("LMB fire")); Assert.That(t, Does.Not.Contain("F9"));
        }

        [Test]
        public void Keys_AreNotKeyMapDefaultsOrGameFKeys_AndStripShowsOnlyLiveKeys()
        {
            foreach (Act a in System.Enum.GetValues(typeof(Act))) Assert.That(SandboxKeys.All, Has.No.Member(KeyMap.DefaultKey(a)), a.ToString());
            foreach (var k in new[] { Key.F1, Key.F2, Key.F8, Key.F9, Key.F11 }) Assert.That(SandboxKeys.All, Has.No.Member(k));
            var running = new SandboxState { Panel = false, Playing = true };
            string s = SandboxKeys.StripText(running, KeyMap.Default);
            Assert.That(s, Does.Contain("F10 watch the AI")); Assert.That(s, Does.Not.Contain("step")); Assert.That(s, Does.Not.Contain("F3"));
            running.Frozen = true; running.HasLast = true; running.Pick = "Walker";
            s = SandboxKeys.StripText(running, KeyMap.Default);
            Assert.That(s, Does.Contain(". step one tick")); Assert.That(s, Does.Contain("F3 spawn Walker at aim"));
            Assert.That(SandboxKeys.StripText(new SandboxState { Playing = false }, KeyMap.Default), Does.Not.Contain("F4"));
            Assert.That(SandboxKeys.All, Has.Member(Key.F12));
            Assert.That(SandboxKeys.StripText(new SandboxState { Playing = false }, KeyMap.Default), Does.Contain("F12 sound off"));
            Assert.That(SandboxKeys.StripText(new SandboxState { Playing = false, Muted = true }, KeyMap.Default), Does.Contain("F12 sound on"));
        }

        [Test]
        public void StartState_IsTheSameForEveryWorldAndMission()
        {
            // kr0 2026-12-09 (G1): every WorldKind x every mission starts frozen, god on, no world freeze, no Watch, no free cam
            foreach (WorldKind k in System.Enum.GetValues(typeof(WorldKind)))
                foreach (var m in SandboxCatalogue.Missions())
                {
                    var st = SandboxStart.For(k, m, false);
                    string who = k + " / " + m.Label;
                    Assert.That(st.CombatFrozen, Is.True, who); Assert.That(st.God, Is.True, who);
                    Assert.That(st.WorldFrozen, Is.False, who); Assert.That(st.Watching, Is.False, who); Assert.That(st.FreeCam, Is.False, who);
                    Assert.That(st.Playtest, Is.False, who);
                    Assert.That(st.WavesOff, Is.EqualTo(m.Walk || k == WorldKind.Arena || k == WorldKind.OpenArena), who);
                }
        }

        [Test]
        public void Playtest_IsCombatOnGodOff()
        {
            foreach (WorldKind k in System.Enum.GetValues(typeof(WorldKind)))
                foreach (var m in SandboxCatalogue.Missions())
                {
                    var st = SandboxStart.For(k, m, true);
                    Assert.That(st.CombatFrozen, Is.False, k + " / " + m.Label); Assert.That(st.God, Is.False, k + " / " + m.Label);
                    Assert.That(st.WorldFrozen || st.Watching || st.FreeCam, Is.False);
                }
        }

        [Test]
        public void TopBar_NamesMapMissionAlert_AndTheStateChips()
        {
            Assert.That(SandboxBar.Title("Foundry 2", "Convoy", 3), Is.EqualTo("SANDBOX \u00B7 Foundry 2 \u203A Convoy \u203A Alert 3"));
            var start = SandboxBar.Chips(false, false, false, true, false, false, false);
            Assert.That(start, Is.EqualTo(new[] { "INSPECT", "COMBAT FROZEN", "GOD" }));
            var all = SandboxBar.Chips(true, true, false, true, true, true, true);
            Assert.That(all, Is.EqualTo(new[] { "PLAYTEST", "PAUSED", "COMBAT FROZEN", "GOD", "WORLD FROZEN", "WATCHING", "SOUND OFF" }));
            Assert.That(SandboxBar.Chips(true, false, true, false, false, false, false), Is.EqualTo(new[] { "PLAYTEST" }));
        }

        [Test]
        public void Strip_SaysCombatIsFrozen_AndDropsF9()
        {
            var s = new SandboxState { Playing = true, CombatOn = false };
            string t = SandboxKeys.StripText(s, KeyMap.Default);
            Assert.That(t, Does.Contain("F5 start combat (FROZEN)")); Assert.That(t, Does.Not.Contain("F9"));
            s.CombatOn = true;
            t = SandboxKeys.StripText(s, KeyMap.Default);
            Assert.That(t, Does.Contain("F5 stop combat")); Assert.That(t, Does.Not.Contain("FROZEN")); Assert.That(t, Does.Not.Contain("F9"));
            Assert.That(SandboxKeys.All, Has.No.Member(Key.F9), "F9 still belongs to the game");
        }

        [Test]
        public void FeedbackLevel_NamesTheAlert_NotTuning()
        {
            string l = SandboxBar.Level("Foundry", "Convoy", 3, false, true, false);
            Assert.That(l, Does.Contain("alert 3")); Assert.That(l, Does.Contain("inspect")); Assert.That(l, Does.Contain("frozen")); Assert.That(l, Does.Not.Contain("tuning"));
            Assert.That(SandboxBar.Level("Open Arena", "Walk", 1, true, false, true), Does.Contain("playtest").And.Contain("watching"));
        }

        // ---- Review tab (G3)
        [Test]
        public void Review_EveryLabUnitHasAnEntryWithClips_AndTheBreakerIsThere()
        {
            var l = SandboxReview.Entries();
            foreach (var u in Hardlight.Lab.LabSpawner.Units)
            {
                var e = l.FirstOrDefault(x => x.Unit == u);
                Assert.That(e, Is.Not.Null, u + " has no review entry");
                Assert.That(Hardlight.Lab.LabAnim.ClipsOf(e.Rig), Is.Not.Empty, u + " has no clips");
                Assert.That(e.Elite, Is.EqualTo(u == Hardlight.Lab.LabUnit.EliteWalker));
            }
            Assert.That(l.Any(x => x.Unit == null && x.Rig == Hardlight.Lab.LabAnim.RigKind.Mech), Is.True);
            Assert.That(l.Select(x => x.Name).Distinct().Count(), Is.EqualTo(l.Count));
        }

        [Test]
        public void Review_CompareOffset_PlacesBEightMetresBesideA_AcrossTheFacing()
        {
            foreach (float yaw in new[] { 0f, 1f, 2.5f, -1.2f })
            {
                var o = SandboxReview.CompareOffset(yaw);
                var fwd = new UnityEngine.Vector3(UnityEngine.Mathf.Sin(yaw), 0f, UnityEngine.Mathf.Cos(yaw));
                Assert.That(o.magnitude, Is.EqualTo(SandboxReview.CompareGapM).Within(1e-4f));
                Assert.That(UnityEngine.Vector3.Dot(o, fwd), Is.EqualTo(0f).Within(1e-4f), "beside, not behind");
                Assert.That(o.y, Is.EqualTo(0f));
            }
            Assert.That(SandboxReview.CompareGapM, Is.EqualTo(8f));
        }

        [Test]
        public void Review_ContextCarriesUnitClipTimeSpeedTurnAndLook()
        {
            var j = new Metr0niks.Feedback.FeedbackJson().Obj();
            SandboxReview.WriteContext(j, "Juggernaut", false, "Pillar slam", 0.5f, 0.25f, 90f, "look x", false, "Walker");
            string s = j.EndObj().ToString();
            Assert.That(s, Does.Contain("\"review\":{").And.Contain("\"unit\":\"Juggernaut\"").And.Contain("\"clip\":\"Pillar slam\"").And.Contain("\"time\":0.5")
                .And.Contain("\"speed\":0.25").And.Contain("\"turn\":90").And.Contain("\"look\":\"look x\"").And.Contain("\"compare\":\"Walker\""));
            Assert.That(SandboxReview.TimeText(0.5f, 2f), Is.EqualTo("0.50 / 2.00 s"));
            Assert.That(SandboxReview.Speeds[0], Is.EqualTo(0.25f)); Assert.That(SandboxReview.Speeds[SandboxReview.Speeds.Length - 1], Is.EqualTo(2f));
        }
    }
}
