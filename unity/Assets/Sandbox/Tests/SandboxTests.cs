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

        // ---- Play tab and level switching (slice 2)
        static System.Collections.Generic.List<WorldEntry> AllWorlds()
        {
            var dir = Path.Combine(Path.GetTempPath(), "sbmaps" + System.Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
            try
            {
                foreach (var n in new[] { "undercity", "foundry", "foundry2", "example", "firstlight", "mystery" }) File.WriteAllText(Path.Combine(dir, n + ".json"), "{}");
                return SandboxCatalogue.Worlds(dir, "none.json", _ => true);
            }
            finally { Directory.Delete(dir, true); }
        }

        [Test]
        public void NextAndPrevious_CycleOnlyPickableHardlightWorlds_AndWrap()
        {
            var l = AllWorlds();
            Assert.That(l.Any(w => w.Group == SandboxCatalogue.GroupSailOut), Is.True, "the list does hold SailOut entries");
            Assert.That(l.Any(w => w.Kind == WorldKind.Pending && w.Group == SandboxCatalogue.GroupHardlight), Is.True, "and a greyed Hardlight file");
            var seen = new System.Collections.Generic.List<string>();
            var cyc = l.Where(SandboxCatalogue.Cyclable).Select(w => w.Id).ToList();
            Assert.That(cyc, Does.Not.Contain("mystery"), "a greyed file is skipped");
            var cur = l[0];
            for (int i = 0; i < cyc.Count; i++) { seen.Add(cur.Id); cur = SandboxCatalogue.Step(l, cur, 1); }
            Assert.That(cur, Is.SameAs(l[0]), "next wraps to the start");
            Assert.That(seen.Distinct().OrderBy(x => x), Is.EqualTo(cyc.OrderBy(x => x)));
            foreach (var id in cyc) { var w = Find(l, id); Assert.That(w.Group, Is.EqualTo(SandboxCatalogue.GroupHardlight)); Assert.That(w.Pickable, Is.True); Assert.That(w.Kind, Is.Not.EqualTo(WorldKind.SailOutScene)); Assert.That(w.Kind, Is.Not.EqualTo(WorldKind.SailOutLevel)); }
            var first = Find(l, cyc[0]); var last = Find(l, cyc[cyc.Count - 1]);
            Assert.That(SandboxCatalogue.Step(l, first, -1), Is.SameAs(last), "previous wraps to the end");
            Assert.That(SandboxCatalogue.Step(l, last, 1), Is.SameAs(first));
            Assert.That(SandboxCatalogue.Step(l, Find(l, cyc[1]), -1), Is.SameAs(first));
        }

        [Test]
        public void NewMap_ResetsTheMissionToWalk_NoSilentCarryOver()
        {
            var ms = SandboxCatalogue.Missions();
            Assert.That(SandboxCatalogue.MissionForNewMap(ms).Walk, Is.True);
            var fo = new WorldEntry { Kind = WorldKind.Authored, Label = "Foundry" }; var uc = new WorldEntry { Kind = WorldKind.Undercity, Label = "Undercity" };
            var warden = ms.First(m => m.Warden);
            Assert.That(SandboxCatalogue.MissionBlock(uc, warden), Is.Null, "the Undercity can host Warden: that is exactly the carry-over the rule stops");
            Assert.That(SandboxCatalogue.MissionForNewMap(ms), Is.Not.SameAs(warden));
        }

        [Test]
        public void MissionNote_SaysWhatHappens_AndWhyWhenItIsGreyed()
        {
            var ms = SandboxCatalogue.Missions(); var warden = ms.First(m => m.Warden);
            var fo = new WorldEntry { Kind = WorldKind.Authored }; var uc = new WorldEntry { Kind = WorldKind.Undercity }; var open = new WorldEntry { Kind = WorldKind.OpenArena };
            Assert.That(SandboxCatalogue.MissionNote(fo, warden), Does.Contain("40 m").And.Contain("grey slab"));
            Assert.That(SandboxCatalogue.MissionNote(uc, warden), Does.Contain("normal Uplink").And.Contain("no skip"));
            Assert.That(SandboxCatalogue.MissionNote(open, warden), Is.EqualTo(SandboxCatalogue.MissionBlock(open, warden)), "greyed: the reason");
            Assert.That(SandboxCatalogue.MissionNote(uc, ms.First(m => !m.Walk && m.Kind == RaidKind.Uplink && !m.Warden)), Is.EqualTo("this map hosts it"));
            Assert.That(SandboxCatalogue.MissionNote(fo, ms[0]), Does.StartWith("Walk"));
        }

        [Test]
        public void Setup_RoundTripsThroughAJson_AndTakeClearsIt()
        {
            var session = new Hardlight.Lab.LabSession();
            var k = Hardlight.Lab.LabKnobs.All.First(x => x.Live && !x.IsFlag);
            session.Set(k, k.Max); session.PresetName = "mine";
            var st = new SandboxSetup { world = "foundry2", mission = "Convoy", alert = 4, playtest = true, tab = "Tune", tuning = session.ToPreset(session.PresetName) };
            var back = SandboxSetup.FromJson(st.ToJson());
            Assert.That(back.world, Is.EqualTo("foundry2")); Assert.That(back.mission, Is.EqualTo("Convoy")); Assert.That(back.alert, Is.EqualTo(4));
            Assert.That(back.playtest, Is.True); Assert.That(back.tab, Is.EqualTo("Tune"));
            var s2 = new Hardlight.Lab.LabSession(); s2.Load(back.tuning);
            Assert.That(s2.Get(k), Is.EqualTo(k.Max).Within(1e-4f)); Assert.That(s2.ChangedKnobs().Count, Is.EqualTo(session.ChangedKnobs().Count));
            Assert.That(s2.RulesHash(), Is.EqualTo(session.RulesHash()));
            SandboxSetup.Saved = st.ToJson();
            Assert.That(SandboxSetup.Take(), Is.Not.Null); Assert.That(SandboxSetup.Saved, Is.Null); Assert.That(SandboxSetup.Take(), Is.Null, "taken once");
            Assert.That(SandboxSetup.FromJson("not json {"), Is.Null); Assert.That(SandboxSetup.FromJson(""), Is.Null);
            Assert.That(SandboxSetup.FromJson("{\"alert\":99}").alert, Is.EqualTo(5), "an alert out of range is clamped");
        }

        // ---- Tune > Profiles (slice 6)

        static Hardlight.Lab.Knob K(string key) => Hardlight.Lab.LabKnobs.Find(key);
        static string Temp() { var d = Path.Combine(Path.GetTempPath(), "sbtune" + System.Guid.NewGuid().ToString("N")); Directory.CreateDirectory(d); return d; }

        [Test]
        public void Profile_RoundTripsThroughJson_WithItsStamps()
        {
            var dir = Temp();
            try
            {
                var a = new Hardlight.Lab.LabSession();
                a.Set(K("RingGood"), 0.42f); a.Set(K("Wave2.Walkers"), 3); a.Set(K("AirDash"), 0); a.Set(K("GunDmg"), 7f);
                string path = a.SaveProfile(dir, "feel one", 4, true, "a note");
                Assert.That(Path.GetDirectoryName(path), Is.EqualTo(dir)); Assert.That(File.Exists(path), Is.True);
                Assert.That(Hardlight.Lab.LabSession.TryReadProfile(dir, "feel one", out var p), Is.True);
                Assert.That(p.alert, Is.EqualTo(4)); Assert.That(p.playtest, Is.True); Assert.That(p.note, Is.EqualTo("a note"));
                Assert.That(p.rulesHash, Is.EqualTo(a.RulesHash())); Assert.That(p.created, Is.Not.Empty); Assert.That(p.build, Is.Not.Empty);
                Assert.That(p.values.Count, Is.EqualTo(4), "only the changed knobs");
                var b = new Hardlight.Lab.LabSession { Level = 3 };   // the profile never touches the level
                b.LoadProfile(p);
                Assert.That(b.RulesHash(), Is.EqualTo(a.RulesHash())); Assert.That(b.Level, Is.EqualTo(3));
                Assert.That(b.Rev, Is.GreaterThan(0), "Rev moves so the panel pushes the values into the raid");
            }
            finally { Directory.Delete(dir, true); }
        }

        [Test]
        public void OldPresetFormat_StillLoads_AndShowsAsLegacy()
        {
            var legacy = Temp(); var scratch = Temp(); var repo = Path.Combine(Temp(), "none");
            try
            {
                File.WriteAllText(Path.Combine(legacy, "old.json"), "{\"name\":\"old\",\"wavesOn\":false,\"level\":3,\"values\":[{\"key\":\"AtbFill\",\"value\":5},{\"key\":\"GoneSlider\",\"value\":9}]}");
                var l = SandboxTune.List(scratch, legacy, repo);
                Assert.That(l.Count, Is.EqualTo(1)); Assert.That(l[0].From, Is.EqualTo(SandboxTune.Origin.Legacy)); Assert.That(l[0].Label, Does.Contain("legacy"));
                Assert.That(Hardlight.Lab.LabSession.TryReadProfile(l[0].Dir, l[0].Name, out var p), Is.True);
                Assert.That(p.alert, Is.EqualTo(0)); Assert.That(p.rulesHash, Is.Empty);
                var s = new Hardlight.Lab.LabSession(); s.LoadProfile(p);
                Assert.That(s.Rules.AtbFill, Is.EqualTo(5f)); Assert.That(s.ChangedKnobs().Count, Is.EqualTo(1), "an unknown key is skipped");
                Assert.That(SandboxTune.Delete(legacy, "old"), Is.True, "Delete is a plain file helper; the tab offers it for scratch profiles only");
            }
            finally { Directory.Delete(legacy, true); Directory.Delete(scratch, true); }
        }

        [Test]
        public void Diff_ListsExactlyTheChangedKnobs_WithTheirDefaults()
        {
            var s = new Hardlight.Lab.LabSession();
            Assert.That(SandboxTune.Diff(s), Is.Empty);
            s.Set(K("RingGood"), 0.5f); s.Set(K("Wave1.Drones"), 5); s.Set(K("GunDmg"), K("GunDmg").Default);   // the last one is a no-op
            var d = SandboxTune.Diff(s);
            Assert.That(d.Select(r => r.Knob.Key).OrderBy(x => x), Is.EqualTo(new[] { "RingGood", "Wave1.Drones" }));
            var rg = d.First(r => r.Knob.Key == "RingGood");
            Assert.That(rg.Default, Is.EqualTo(K("RingGood").Default)); Assert.That(rg.Value, Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(rg.Tag, Is.EqualTo("LIVE")); Assert.That(d.First(r => r.Knob.Key == "Wave1.Drones").Tag, Is.EqualTo("SPAWNS"));
            Assert.That(SandboxTune.DiffLine(rg), Does.StartWith("RingGood: ").And.Contain("->").And.Contain("[LIVE]"));
        }

        [Test]
        public void Compare_ListsTheDifferencesBetweenNowAndAProfile()
        {
            var other = new Hardlight.Lab.LabPreset { name = "x", values = { new Hardlight.Lab.LabValue { key = "RingGood", value = 0.5f }, new Hardlight.Lab.LabValue { key = "AtbFill", value = 9 }, new Hardlight.Lab.LabValue { key = "Retired", value = 1 } } };
            var s = new Hardlight.Lab.LabSession(); s.Set(K("RingGood"), 0.5f); s.Set(K("DashCooldown"), 1f);
            var rows = SandboxTune.Compare(s, other);
            Assert.That(rows.Select(r => r.Key).OrderBy(x => x), Is.EqualTo(new[] { "AtbFill", "DashCooldown" }), "RingGood is equal; a retired key is skipped");
            var a = rows.First(r => r.Key == "AtbFill");
            Assert.That(a.Current, Is.EqualTo(K("AtbFill").Default)); Assert.That(a.Other, Is.EqualTo(9f).Within(1e-5f));
            Assert.That(SandboxTune.Compare(s, s.ToPreset("same")), Is.Empty);
        }

        [Test]
        public void SaveGoesUnderPersistentDataPath_NeverFeedback_AndLogsNoSweepRow()
        {
            Assert.That(Hardlight.Lab.LabPaths.ScratchProfiles, Does.StartWith(UnityEngine.Application.persistentDataPath));
            Assert.That(Hardlight.Lab.LabPaths.IsFeedbackPath(Hardlight.Lab.LabPaths.ScratchProfiles), Is.False);
            var s = new Hardlight.Lab.LabSession(); s.Set(K("RingGood"), 0.5f);
            Assert.Throws<IOException>(() => s.SaveProfile(Path.Combine(Hardlight.Lab.LabPaths.Root, "feedback", "human", "sandbox", "tuning"), "x", 1, false));
            Assert.That(Hardlight.Lab.LabPaths.IsFeedbackPath(Hardlight.Lab.LabPaths.Presets), Is.True, "the legacy presets folder is under feedback and read only");
            var dir = Temp(); var sweep = Path.Combine(Hardlight.Lab.LabPaths.Root, "tuning-runs", "lab-presets.jsonl");
            long before = File.Exists(sweep) ? new FileInfo(sweep).Length : -1;
            try
            {
                s.SaveProfile(dir, "x", 1, false);
                Assert.That(File.Exists(sweep) ? new FileInfo(sweep).Length : -1, Is.EqualTo(before), "a save appends no sweep row");
                Assert.Throws<IOException>(() => SandboxTune.Export(dir, "x", Path.Combine(Hardlight.Lab.LabPaths.Root, "feedback", "human", "x")));
                var exp = Path.Combine(dir, "export"); Assert.That(File.Exists(SandboxTune.Export(dir, "x", exp)), Is.True);
                Assert.That(SandboxTune.List(dir, "none", exp).Select(e => e.From.ToString()).ToArray(), Is.EqualTo(new[] { "Scratch", "Repo" }));
                Assert.That(SandboxTune.Delete(dir, "x"), Is.True); Assert.That(SandboxTune.Delete(dir, "x"), Is.False);
                var row = Hardlight.Lab.LabSweepRow.Line(s, "x", "", null, Hardlight.Lab.LabSweepRow.SandboxSource);
                Assert.That(row, Does.Contain("\"source\":\"sandbox\""));
            }
            finally { Directory.Delete(dir, true); }
        }

        // ---- Tune > Profiles > Apply to game (slice 7)

        [Test]
        public void Apply_RequestListsEveryChangedKnob_WithFileAndSymbol()
        {
            var s = new Hardlight.Lab.LabSession();
            Assert.That(SandboxApply.Changes(s), Is.Empty);
            s.Set(Hardlight.Lab.LabKnobs.Find("HeatLockout"), 4f);     // a RulesProfile field
            s.Set(Hardlight.Lab.LabKnobs.Find("DashSpeed"), 30f);      // an HlMoveTune field, default is HlTune.DashSpeed
            s.Set(Hardlight.Lab.LabKnobs.Find("PileMultGood"), 2f);    // a method per grade: manual
            s.Set(Hardlight.Lab.LabKnobs.Find("Wave2.Drones"), 5f);    // an array cell: manual
            var ch = SandboxApply.Changes(s);
            Assert.That(ch.Count, Is.EqualTo(s.ChangedKnobs().Count).And.EqualTo(4));
            var hl = ch.First(c => c.Key == "HeatLockout"); Assert.That(hl.Symbol, Is.EqualTo("RulesProfile.HeatLockout")); Assert.That(hl.File, Is.EqualTo(SandboxApply.RulesFile)); Assert.That(hl.New, Is.EqualTo(4f));
            var ds = ch.First(c => c.Key == "DashSpeed"); Assert.That(ds.Symbol, Is.EqualTo("HlTune.DashSpeed")); Assert.That(ds.File, Is.EqualTo(SandboxApply.HlTuneFile)); Assert.That(ds.Old, Is.EqualTo(Hardlight.Sim.HlTune.DashSpeed));
            Assert.That(ch.First(c => c.Key == "PileMultGood").IsManual, Is.True);
            Assert.That(ch.First(c => c.Key == "Wave2.Drones").IsManual, Is.True);
            var json = SandboxApply.RequestJson(s, "my profile", "b1", Hardlight.Netplay.HlBuild.Protocol, new System.DateTime(2026, 12, 9, 10, 30, 0));
            foreach (var c in ch) Assert.That(json, Does.Contain("\"key\":\"" + c.Key + "\""));
            Assert.That(json, Does.Contain("\"symbol\":\"HlTune.DashSpeed\"").And.Contain("\"file\":\"" + SandboxApply.HlTuneFile + "\"").And.Contain("\"symbol\":\"manual\""));
            Assert.That(json, Does.Contain("\"name\":\"my-profile\"").And.Contain("\"protocol\":" + Hardlight.Netplay.HlBuild.Protocol).And.Contain("\"rulesHash\":\"" + s.RulesHash() + "\""));
        }

        [Test]
        public void Apply_EveryKnobMapsToAFieldOrIsManual_AndWriteRefusesEmptyAndFeedback()
        {
            foreach (var k in Hardlight.Lab.LabKnobs.All)
            {
                var (file, symbol, note) = SandboxApply.SourceOf(k);
                if (symbol == SandboxApply.Manual) Assert.That(note, Is.Not.Empty, k.Key);
                else { Assert.That(file, Does.EndWith(".cs"), k.Key); Assert.That(symbol, Does.EndWith("." + k.Key)); }
            }
            var dir = Temp();
            try
            {
                var s = new Hardlight.Lab.LabSession();
                Assert.Throws<System.InvalidOperationException>(() => SandboxApply.Write(s, dir, "x", "b", 1, System.DateTime.Now));
                s.Set(Hardlight.Lab.LabKnobs.Find("RingGood"), 0.2f);
                Assert.Throws<IOException>(() => SandboxApply.Write(s, Path.Combine(Hardlight.Lab.LabPaths.Root, "feedback", "human", "apply"), "x", "b", 1, System.DateTime.Now));
                var when = new System.DateTime(2026, 12, 9);
                var path = SandboxApply.Write(s, dir, "My Tune", "b", 1, when);
                Assert.That(Path.GetFileName(path), Is.EqualTo("2026-12-09-My-Tune.json"));
                Assert.That(File.ReadAllText(path), Does.Contain("RulesProfile.RingGood"));
            }
            finally { Directory.Delete(dir, true); }
        }

        [Test]
        public void Apply_MechScaleIsManual_AndNamesWithSpacesBecomeDashes_AndTheCommandIsQuoted()
        {
            var (_, symbol, note) = SandboxApply.SourceOf(Hardlight.Lab.LabKnobs.Find("MechScale"));
            Assert.That(symbol, Is.EqualTo(SandboxApply.Manual)); Assert.That(note, Does.Contain("MechRadius"));
            Assert.That(Hardlight.Lab.LabSession.SafeName(" feel one "), Is.EqualTo("feel-one"));
            Assert.That(Hardlight.Lab.LabSession.SafeName("  "), Is.EqualTo("preset"));
            Assert.That(SandboxApply.DryCommand("/a b/c.json"), Is.EqualTo("npm run tune:apply -- --dry \"/a b/c.json\""));
        }

        [Test]
        public void ReviewOrbit_PointerBoundsAreInScaledUnits_AndEverySandboxFieldIsNamedSb()
        {
            // 1080p: k = 1.57. A pointer at x 500 px is inside a 396-unit panel (622 px); at 1.0 scale it would be outside.
            Assert.IsTrue(SandboxReview.OverUi(500f, 600f, 1080f, 1.57f, 396f, 74f, 30f));
            Assert.IsFalse(SandboxReview.OverUi(700f, 600f, 1080f, 1.57f, 396f, 74f, 30f));
            Assert.IsTrue(SandboxReview.OverUi(900f, 110f, 1080f, 1.57f, 396f, 74f, 30f), "the top bar reaches 74 units = 116 px");
            Assert.IsTrue(SandboxReview.OverUi(900f, 1040f, 1080f, 1.57f, 396f, 74f, 30f), "the strip reaches 30 units up from the foot");
            Assert.IsTrue(SandboxApp.IsSandboxField(SandboxTune.NoteField)); Assert.IsTrue(SandboxApp.IsSandboxField(SandboxTune.NameField));
            Assert.IsFalse(SandboxApp.IsSandboxField("")); Assert.IsFalse(SandboxApp.IsSandboxField(null));
        }

        [Test]
        public void Strip_EveryState_FitsAtMostThreeShortLines_AndPNeverShowsTwice()
        {
            var puppet = Hardlight.Lab.LabPossess.Controls(new Enemy { Kind = EnemyKind.Sniper }, KeyMap.Default);
            for (int bits = 0; bits < 256; bits++)
            {
                var s = new SandboxState
                {
                    Panel = (bits & 1) != 0, Playing = (bits & 2) != 0, Paused = (bits & 4) != 0, Frozen = (bits & 8) != 0, Watching = (bits & 16) != 0, FreeCam = (bits & 32) != 0,
                    CombatOn = (bits & 64) != 0, HasLast = true, Pick = "Elite walker", Muted = (bits & 128) != 0,
                };
                var lines = SandboxKeys.StripLines(s, KeyMap.Default);
                Assert.That(lines.Count, Is.InRange(1, 3), "bits " + bits);
                foreach (var ln in lines) Assert.That(ln.Length, Is.LessThanOrEqualTo(SandboxKeys.LineChars), ln);
                s.Possessing = true; s.Puppet = puppet;
                var text = SandboxKeys.StripText(s, KeyMap.Default);
                Assert.That(System.Text.RegularExpressions.Regex.Matches(text, "P back").Count, Is.LessThanOrEqualTo(1), text);
            }
            var p = SandboxKeys.StripText(new SandboxState { Playing = true, Possessing = true, Puppet = puppet }, KeyMap.Default);
            Assert.That(System.Text.RegularExpressions.Regex.Matches(p, "P back").Count, Is.EqualTo(1));
            var free = SandboxKeys.StripText(new SandboxState { Playing = true, FreeCam = true }, KeyMap.Default);
            Assert.That(free, Does.Contain("hold RMB look").And.Contain("Home back to the mech").And.Contain("wheel speed"));
        }

        [Test]
        public void FreeCam_StartsBehindAndAboveTheMech_LookingAtIt()
        {
            foreach (float aim in new[] { 0f, 1.2f, -2.5f })
            {
                var mech = new UnityEngine.Vector3(100f, 3f, 80f);
                var pose = Hardlight.Lab.LabFlyCam.BehindAbove(mech, aim);
                var fwd = new UnityEngine.Vector3(UnityEngine.Mathf.Sin(aim), 0f, UnityEngine.Mathf.Cos(aim));
                var d = pose.position - mech;
                Assert.That(UnityEngine.Vector3.Dot(d, fwd), Is.EqualTo(-12f).Within(1e-3f), "12 m behind");
                Assert.That(d.y, Is.EqualTo(8f).Within(1e-3f), "8 m above");
                Assert.That(UnityEngine.Vector3.Dot(pose.rotation * UnityEngine.Vector3.forward, (mech - pose.position).normalized), Is.GreaterThan(0.99f), "looks at the mech");
            }
        }

        [Test]
        public void Layout_LeftPanelEndsAboveTheVitals_AndSlidersStartBelowTheObjectives()
        {
            // 1920 x 1080: scale 22/14 px a unit, 687 units tall
            float k = Hardlight.Lab.LabUi.Scale(1080), h = 1080f / k, stripH = 52f;
            float ph = SandboxLayout.LeftPanelHeight(h, stripH, 1080, k);
            float bottomPx = (8f + ph) * k;
            Assert.That(bottomPx, Is.LessThanOrEqualTo(1080f - HlHudVitalsTop()), "the panel's foot is above the vitals' top edge");
            Assert.That(ph, Is.GreaterThan(300f), "still a usable panel");
            float topPx = SandboxLayout.SliderTop(1080, k) * k;
            Assert.That(topPx, Is.GreaterThanOrEqualTo(SandboxLayout.SliderTopPx - 1f), "below the alert panel and the top of the objectives box");
        }

        [TestCase(1280, 720)]
        [TestCase(1920, 1080)]
        [TestCase(3840, 2160)]
        public void Layout_TopBarStaysBetweenThePanelOrScrapAndTheHudRightColumn(int sw, int sh)
        {
            float k = Hardlight.Lab.LabUi.Scale(sh), w = sw / k, pxPerUnit = k, hudScale = sh / 1080f;
            foreach (bool panelOpen in new[] { true, false })
            {
                SandboxLayout.TopBarSpan(w, panelOpen, sh, k, out float left, out float right);
                float hudLeftPx = sw - SandboxLayout.HudRightPx * hudScale;
                Assert.That(right * pxPerUnit, Is.LessThanOrEqualTo(hudLeftPx + 0.01f), "clear of the Alert Level panel and the timer");
                Assert.That(right, Is.GreaterThanOrEqualTo(left), "never inverted");
                if (panelOpen) Assert.That(left, Is.GreaterThanOrEqualTo(SandboxLayout.PanelX + SandboxLayout.PanelW), "right of the left panel");
                else Assert.That(left * pxPerUnit, Is.GreaterThanOrEqualTo(SandboxLayout.ScrapRightPx * hudScale), "right of the scrap counter");
            }
        }

        [Test]
        public void Layout_TopBarStacksWhenNarrow_AndGrowsItsHeight()
        {
            Assert.That(SandboxLayout.TopBarStacked(500f), Is.True);
            Assert.That(SandboxLayout.TopBarStacked(900f), Is.False);
            Assert.That(SandboxLayout.TopBarHeight(500f), Is.GreaterThan(SandboxLayout.TopBarHeight(900f)));
        }

        [TestCase(720)]
        [TestCase(1080)]
        [TestCase(2160)]
        public void Layout_SliderColumnSitsBelowTheObjectivesAndAboveTheRadar(int sh)
        {
            float k = Hardlight.Lab.LabUi.Scale(sh), s = sh / 1080f;
            float topPx = SandboxLayout.SliderTop(sh, k) * k;
            Assert.That(topPx, Is.GreaterThanOrEqualTo(Hardlight.Runtime.Ui.ObjectivesBox.MaxBottom * s - 0.01f), "below the OBJECTIVES box at its tallest");
            float bottomPx = (SandboxLayout.SliderTop(sh, k) + SandboxLayout.SliderHeight(sh, k)) * k;
            Assert.That(bottomPx, Is.LessThanOrEqualTo(SandboxLayout.RadarTopPx * s + 0.01f), "above the minimap radar");
            Assert.That(SandboxLayout.SliderHeight(sh, k), Is.GreaterThanOrEqualTo(120f), "still a usable list");
        }

        [Test]
        public void Layout_PanelContentIsNarrowerThanThePanel()
        {
            Assert.That(SandboxLayout.PanelInner(SandboxLayout.PanelW), Is.LessThan(SandboxLayout.PanelW - 16f), "room for the scrollbar and the box padding");
        }

        static float HlHudVitalsTop() => Hardlight.Runtime.HlHud.VitalsBottom + Hardlight.Runtime.HlHud.VitalsH;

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
        public void Review_TimeTextAndSpeeds()   // the F2 review context JSON is FeedbackJson (Metr0niks.Feedback, not referenced by this test assembly): checked by hand
        {
            Assert.That(SandboxReview.TimeText(0.5f, 2f), Is.EqualTo("0.50 / 2.00 s"));
            Assert.That(SandboxReview.Speeds[0], Is.EqualTo(0.25f)); Assert.That(SandboxReview.Speeds[SandboxReview.Speeds.Length - 1], Is.EqualTo(2f));
        }

        [Test]
        public void Look_Pick_AppliesToTheRaid_AndLeavesSettingsPlayerPrefsUntouched()
        {
            string Pref(string k) => UnityEngine.PlayerPrefs.HasKey(k) ? UnityEngine.PlayerPrefs.GetInt(k).ToString() : "none";
            string sh = Pref(Hardlight.Runtime.Dressing.LookProfile.ShaderKey), st = Pref(Hardlight.Runtime.Dressing.LookProfile.StyleKey);
            int n = 0; System.Action h = () => n++;
            Hardlight.Runtime.Dressing.LookProfile.Changed += h;
            try
            {
                for (int i = 0; i < Hardlight.Runtime.Dressing.LookProfile.Menu.Length; i++)
                {
                    SandboxLook.Pick(i);
                    Assert.That(Hardlight.Runtime.Dressing.LookProfile.MenuIndex, Is.EqualTo(i), "entry " + i + " is the look on after a pick");
                }
                Assert.That(n, Is.GreaterThan(0), "a pick raises LookProfile.Changed, which the raid's look follows");
            }
            finally { Hardlight.Runtime.Dressing.LookProfile.Changed -= h; SandboxLook.Pick(Hardlight.Runtime.Dressing.LookProfile.DefaultMenuIndex); }
            Assert.That(Pref(Hardlight.Runtime.Dressing.LookProfile.ShaderKey), Is.EqualTo(sh));
            Assert.That(Pref(Hardlight.Runtime.Dressing.LookProfile.StyleKey), Is.EqualTo(st));
        }

        [Test]
        public void Look_Tunables_AreWithinTheConsoleRanges_AndResetToTheirDefaults()
        {
            try
            {
                foreach (var t in SandboxLook.Tunables)
                {
                    Assert.That(t.Default, Is.InRange(t.Min, t.Max), t.Key);
                    t.Set(t.Max); Assert.That(t.Get(), Is.EqualTo(t.Max).Within(1e-3f), t.Key + " max");
                    t.Set(t.Min); Assert.That(t.Get(), Is.EqualTo(t.Min).Within(1e-3f), t.Key + " min");
                    t.Set(t.Default); Assert.That(t.Get(), Is.EqualTo(t.Default).Within(1e-3f), t.Key + " reset");
                }
            }
            finally { Hardlight.Runtime.Dressing.LookProfile.ResetLook(); }
        }

        // ---- slice 5 fix pass: the Look tab's rows (tech-artist 2026-12-09)

        static SandboxLook.LookState State(Hardlight.Runtime.Dressing.ShaderLook look, bool pack = true) => new SandboxLook.LookState
        {
            Shader = look, Pack = pack, InkV2 = true, CelSwitch = true, Neon = true, Facade = true, StateSkin = true, NightMayShow = true, District = true,
        };

        [Test]
        public void Look_LivePredicates_FollowTheLookNow()
        {
            var L = Hardlight.Runtime.Dressing.ShaderLook.Flat;
            bool Live(string k, SandboxLook.LookState s) => SandboxLook.Live(k, s, out _);
            var fk = State(Hardlight.Runtime.Dressing.ShaderLook.FlatKit);          // the default look, with the pack
            Assert.That(Live("flatsteps", fk), Is.False); Assert.That(Live("flatshadow", fk), Is.False);
            Assert.That(Live("celband", fk), Is.False); Assert.That(Live("celline", fk), Is.False); Assert.That(Live("celenemy", fk), Is.False);
            Assert.That(Live("lineweight", fk), Is.False); Assert.That(Live("actorline", fk), Is.False);
            Assert.That(Live("flatgrade", fk), Is.True); Assert.That(Live("facadefade", fk), Is.True); Assert.That(Live("sodium", fk), Is.True); Assert.That(Live("grime", fk), Is.True);
            Assert.That(Live("roofvariety", fk), Is.True); Assert.That(Live("statefleet", fk), Is.True);
            var fkNoPack = State(Hardlight.Runtime.Dressing.ShaderLook.FlatKit, false);   // no Flat Kit in the build: the Soft cel look
            Assert.That(Live("celline", fkNoPack), Is.True); Assert.That(Live("lineweight", fkNoPack), Is.True); Assert.That(Live("flatsteps", fkNoPack), Is.False);
            var flat = State(L);
            Assert.That(Live("flatsteps", flat), Is.True); Assert.That(Live("flatshadow", flat), Is.True); Assert.That(Live("celline", flat), Is.True); Assert.That(Live("celband", flat), Is.False);
            Assert.That(Live("actorline", flat), Is.False, "the flat looks use the cel lines");
            var soft = State(Hardlight.Runtime.Dressing.ShaderLook.SoftCel);
            Assert.That(Live("flatsteps", soft), Is.False); Assert.That(Live("flatgrade", soft), Is.True); Assert.That(Live("celline", soft), Is.True);
            var cel = State(Hardlight.Runtime.Dressing.ShaderLook.Cel);
            Assert.That(Live("celband", cel), Is.True); Assert.That(Live("celline", cel), Is.True); Assert.That(Live("flatgrade", cel), Is.False); Assert.That(Live("actorline", cel), Is.False);
            cel.CelSwitch = false; Assert.That(Live("celband", cel), Is.False, "the cel switch"); Assert.That(Live("actorline", cel), Is.True, "Cel with the switch off draws the Ink lines");
            var ink = State(Hardlight.Runtime.Dressing.ShaderLook.Ink);
            Assert.That(Live("actorline", ink), Is.True); Assert.That(Live("enemyline", ink), Is.True); Assert.That(Live("celline", ink), Is.False); Assert.That(Live("lineweight", ink), Is.True); Assert.That(Live("silhouette", ink), Is.True);
            var plain = State(Hardlight.Runtime.Dressing.ShaderLook.Plain); plain.InkV2 = false;   // HlLook.InkV2 is off under Plain
            Assert.That(Live("lineweight", plain), Is.False); Assert.That(Live("celline", plain), Is.False); Assert.That(Live("actorline", plain), Is.False);
            var arena = State(L); arena.District = false;
            Assert.That(Live("facadefade", arena), Is.False); Assert.That(Live("grime", arena), Is.False); Assert.That(Live("sodium", arena), Is.False);
            SandboxLook.Live("grime", arena, out string why); Assert.That(why, Does.Contain("district"));
            var day = State(L); day.NightMayShow = false;
            Assert.That(Live("sodium", day), Is.False); Assert.That(Live("grime", day), Is.True);
            SandboxLook.Live("sodium", day, out why); Assert.That(why, Does.Contain("night"));
            var nofac = State(L); nofac.Facade = false; Assert.That(Live("facadefade", nofac), Is.False);
            var noskin = State(L); noskin.StateSkin = false; Assert.That(Live("statefleet", noskin), Is.False);
        }

        [Test]
        public void Look_Snap_RoundsToTheStep_AndStaysInRange()
        {
            Assert.That(SandboxLook.Snap(4.4731f, 2f, 10f, 0.5f), Is.EqualTo(4.5f).Within(1e-4f));
            Assert.That(SandboxLook.Snap(0.5612f, 0.3f, 0.8f, 0.05f), Is.EqualTo(0.55f).Within(1e-4f));
            Assert.That(SandboxLook.Snap(2.2f, 1f, 6f, 0.25f), Is.EqualTo(2.25f).Within(1e-4f));
            Assert.That(SandboxLook.Snap(3.6f, 1f, 4f, 1f), Is.EqualTo(4f));
            Assert.That(SandboxLook.Snap(99f, 2f, 10f, 0.5f), Is.EqualTo(10f));
            Assert.That(SandboxLook.Snap(-5f, 2f, 10f, 0.5f), Is.EqualTo(2f));
            Assert.That(SandboxLook.Snap(0.42f, 0f, 1f, 0f), Is.EqualTo(0.42f), "no step: only clamped");
            Assert.That(SandboxLook.Snap(float.NaN, 2f, 10f, 0.5f), Is.EqualTo(2f));
            foreach (var t in SandboxLook.Tunables.Concat(SandboxLook.InkTunables))
            {
                Assert.That(t.Step, Is.GreaterThan(0f), t.Key); Assert.That(t.Default, Is.InRange(t.Min, t.Max), t.Key);
                Assert.That(SandboxLook.Snap(t.Default, t.Min, t.Hi, t.Step), Is.EqualTo(t.Default).Within(t.Step * 0.51f), t.Key + ": the default is on or beside the grid");
                Assert.That(SandboxLook.Snap(t.Hi, t.Min, t.Hi, t.Step), Is.LessThanOrEqualTo(t.Hi + 1e-4f), t.Key + " top");
            }
            var enemy = SandboxLook.Tunables.First(t => t.Key == "celenemy");
            Hardlight.Runtime.Dressing.LookProfile.SetCelValue("celline", "3");
            try { Assert.That(enemy.Hi, Is.EqualTo(3f), "enemy lines are never wider than the mech's"); }
            finally { Hardlight.Runtime.Dressing.LookProfile.ResetLook(); }
            Assert.That(SandboxLook.Tunables.First(t => t.Key == "statefleet").Buttons, Is.True, "state fleet is three buttons");
        }

        [Test]
        public void Look_CommitGate_AllowsAboutTenAHalfSecond()
        {
            var g = new SandboxLook.CommitGate();
            Assert.That(g.Ready(1.00f), Is.True); Assert.That(g.Ready(1.02f), Is.False); Assert.That(g.Ready(1.09f), Is.False);
            Assert.That(g.Ready(1.11f), Is.True); Assert.That(g.Ready(1.15f), Is.False);
        }

        [Test]
        public void Look_RebuildSwitches_AreTheOnesTheConsoleRebuildsAfter()
        {
            foreach (var n in new[] { "decals", "signrule", "kinds", "boards", "props", "boardwords", "Sign-Rule" }) Assert.That(SandboxLook.NeedsRebuild(n), Is.True, n);
            foreach (var n in new[] { "night", "neon", "cel", "fog", "rain", "stateskin", "kit", "" }) Assert.That(SandboxLook.NeedsRebuild(n), Is.False, n);
            Assert.DoesNotThrow(SandboxLook.RebuildDressing, "no raid in a test: nothing to rebuild");
            Assert.That(SandboxLook.Tunables.First(t => t.Key == "roofvariety").Rebuild, Is.True);
        }

        [System.Serializable] public class QItem { public string id, kind, title, ask, from, added, status; public string[] options, links; }
        [System.Serializable] public class QFile { public QItem[] items; }

        [Test]
        public void Look_ProposeDefaultQuestion_AppendsOneValidOpenQuestion_AndOnlyOnce()
        {
            var ship = Hardlight.Runtime.Dressing.LookProfile.CodeShipped();
            string real = File.Exists(SandboxLook.QuestionsPath) ? File.ReadAllText(SandboxLook.QuestionsPath) : "{\n  \"items\": [\n    { \"id\": \"q-x\", \"status\": \"open\" }\n  ]\n}";
            int before = UnityEngine.JsonUtility.FromJson<QFile>(real).items.Length;
            string text = SandboxLook.ProposeDefaultQuestion(real, ship, 7, "2099-01-01", out var id);
            Assert.That(text, Is.Not.Null); Assert.That(id, Is.EqualTo("q-default-look-cel-2099-01-01"));
            Assert.That(id, Does.Match("^q-[a-z0-9-]+$"));
            var f = UnityEngine.JsonUtility.FromJson<QFile>(text);
            Assert.That(f.items.Length, Is.EqualTo(before + 1));
            var q = f.items[f.items.Length - 1];
            Assert.That(q.id, Is.EqualTo(id)); Assert.That(q.status, Is.EqualTo("open")); Assert.That(q.from, Is.EqualTo("sandbox")); Assert.That(q.added, Is.EqualTo("2099-01-01"));
            Assert.That(q.options.Length, Is.EqualTo(3)); Assert.That(q.title, Is.Not.Empty); Assert.That(q.ask, Is.Not.Empty);
            Assert.That(SandboxLook.ProposeDefaultQuestion(text, ship, 7, "2099-01-01", out _), Is.Null, "the same question is not added twice");
            Assert.That(SandboxLook.ProposeDefaultQuestion(real, ship, 2, "2099-01-01", out _), Is.Null, "the default is not proposed");
            var hid = Hardlight.Runtime.Dressing.LookProfile.CodeShipped(); hid.looks[7].hidden = true;
            Assert.That(SandboxLook.ProposeDefaultQuestion(real, hid, 7, "2099-01-01", out _), Is.Null, "a hidden look is not proposed");
            Assert.That(SandboxLook.ProposeDefaultQuestion(real, ship, 99, "2099-01-01", out _), Is.Null);
            // an empty list, and a file whose items are not the last key
            var one = UnityEngine.JsonUtility.FromJson<QFile>(SandboxLook.ProposeDefaultQuestion("{\"items\": []}", ship, 7, "2099-01-01", out _));
            Assert.That(one.items.Length, Is.EqualTo(1));
            var mid = UnityEngine.JsonUtility.FromJson<QFile>(SandboxLook.ProposeDefaultQuestion("{\"items\": [ {\"id\": \"q-a]\", \"status\": \"open\"} ], \"tail\": [1, 2]}", ship, 7, "2099-01-01", out _));
            Assert.That(mid.items.Length, Is.EqualTo(2), "items need not be the last key, and a ] inside a string is not its end");
            Assert.That(SandboxLook.ProposeDefaultQuestion("", ship, 7, "2099-01-01", out _), Is.Null);
            Assert.That(SandboxLook.ProposeDefaultQuestion("{\"nope\": 1}", ship, 7, "2099-01-01", out _), Is.Null);
        }

        [Test]
        public void Look_Profiles_SaveLoadDelete_InAScratchFolder_AndRestoreDescribe()
        {
            var dir = Path.Combine(Path.GetTempPath(), "sblooks" + System.Guid.NewGuid().ToString("N"));
            try
            {
                SandboxLook.Pick(4); Hardlight.Runtime.Dressing.LookProfile.SetCelValue("celline", "8");
                string before = Hardlight.Runtime.Dressing.LookProfile.Describe();
                SandboxLook.Save(dir, "My Look 1", Hardlight.Runtime.Dressing.LookProfile.Capture());
                Assert.That(SandboxLook.Names(dir), Is.EqualTo(new[] { "My-Look-1" }));
                Hardlight.Runtime.Dressing.LookProfile.SetAll(true); SandboxLook.Pick(9);
                Assert.That(SandboxLook.TryLoad(dir, "My-Look-1", out var s), Is.True);
                Hardlight.Runtime.Dressing.LookProfile.Apply(s);
                Assert.That(Hardlight.Runtime.Dressing.LookProfile.Describe(), Is.EqualTo(before));
                Assert.That(SandboxLook.Delete(dir, "My-Look-1"), Is.True);
                Assert.That(SandboxLook.Names(dir), Is.Empty);
                Assert.That(SandboxLook.SafeName("../x y"), Is.EqualTo("x-y"));
                Assert.Throws<System.ArgumentException>(() => SandboxLook.Save(dir, "///", Hardlight.Runtime.Dressing.LookProfile.Capture()));
            }
            finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); Hardlight.Runtime.Dressing.LookProfile.SetAll(true); SandboxLook.Pick(Hardlight.Runtime.Dressing.LookProfile.DefaultMenuIndex); }
        }
    }
}
