using System;
using System.IO;
using Hardlight.Lab;
using Hardlight.Runtime;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.LabTests
{
    public class LabTests
    {
        string tmp;

        [SetUp] public void SetUp() { tmp = Path.Combine(Path.GetTempPath(), "hl-lab-" + Guid.NewGuid().ToString("N")); }
        [TearDown] public void TearDown() { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); }

        static Knob K(string key) => LabKnobs.Find(key) ?? throw new AssertionException("no knob " + key);

        [Test]
        public void EveryKnobStartsAtTheDefaultAndInsideItsRange()
        {
            var s = new LabSession();
            foreach (var k in LabKnobs.All)
            {
                Assert.That(s.Get(k), Is.EqualTo(k.Default), k.Key);
                Assert.That(k.Default, Is.InRange(k.Min, k.Max), k.Key + " default outside the slider range");
            }
            Assert.That(s.ChangedKnobs(), Is.Empty);
        }

        [Test]
        public void ThePowersSliders_ComeFromTheOneRangeTable_InsideWhatTheTuneCommandTakes()
        {
            // Sandbox 8a fix pass (exploit-hunter EX-4): HlMoveTune.PowerRange is the one table; the slider sits inside what CheckValue accepts
            foreach (var f in HlMoveTune.PowerFields)
            {
                var k = K(f); Assert.IsTrue(HlMoveTune.PowerRange(f, out var r), f);
                Assert.AreEqual("Powers", k.Group, f); Assert.AreEqual(r.SliderMin, k.Min, f); Assert.AreEqual(r.SliderMax, k.Max, f);
                Assert.IsNull(HlMoveTune.CheckValue(f, k.Min), f + " slider min"); Assert.IsNull(HlMoveTune.CheckValue(f, k.Max), f + " slider max");
            }
        }

        [Test]
        public void TheWeaponsSliders_ComeFromTheOneRangeTable_InsideWhatTheTuneCommandTakes()
        {
            // Sandbox 8b: HlMoveTune.WeaponRange is the one table of the weapon and item numbers; every one is a Live slider in the Weapons group
            foreach (var f in HlMoveTune.WeaponFields)
            {
                var k = K(f); Assert.IsTrue(HlMoveTune.WeaponRange(f, out var r), f);
                Assert.AreEqual("Weapons", k.Group, f); Assert.AreEqual(r.SliderMin, k.Min, f); Assert.AreEqual(r.SliderMax, k.Max, f);
                Assert.IsTrue(k.Live, f + " is read on a shot, a cast or a tick"); Assert.IsFalse(k.NewSpawns, f);
                Assert.IsNull(HlMoveTune.CheckValue(f, k.Min), f + " slider min"); Assert.IsNull(HlMoveTune.CheckValue(f, k.Max), f + " slider max");
            }
        }

        [Test]
        public void ThePartsSliders_ComeFromTheOneRangeTable_AreLive_AndNeverPriceAPart()
        {
            // Sandbox 8c: part.<id>.<Field> for every part and the nine stat fields, ranges from PartsTune.RangeOf, Live (PushLive re-derives); no Cost or Rarity (EX-3)
            int n = 0;
            foreach (var k in LabKnobs.All)
            {
                if (k.Group != LabKnobs.PartsGroup) { Assert.IsFalse(PartsTune.IsKey(k.Key), k.Key); continue; }
                n++;
                Assert.IsTrue(PartsTune.TryParseKey(k.Key, out var id, out var f), k.Key);
                var r = PartsTune.RangeOf(f);
                Assert.AreEqual(r.SliderMin, k.Min, k.Key); Assert.AreEqual(r.SliderMax, k.Max, k.Key);
                Assert.IsTrue(k.Live, k.Key); Assert.IsFalse(k.NewSpawns, k.Key);
                Assert.AreEqual(PartsTune.Base(Parts.Get(id), f), k.Default, k.Key);
                Assert.IsNull(HlMoveTune.CheckValue(k.Key, k.Min), k.Key); Assert.IsNull(HlMoveTune.CheckValue(k.Key, k.Max), k.Key);
            }
            Assert.AreEqual(Parts.All.Length * PartsTune.FieldCount, n);
            CollectionAssert.DoesNotContain(LabKnobs.Groups, LabKnobs.PartsGroup, "the Sandbox's slider column does not list them (slice 9's Garage editor does)");
        }

        [Test]
        public void APartsSlider_PushedLive_ReDerivesTheMech_AndLeavesTheGarageAlone()
        {
            var s = new LabSession(); var raid = s.Build(HlTune.Seed); var m = raid.Mechs[0];
            m.Armor = m.MaxArmor * 0.5f; float max0 = m.MaxArmor;
            s.Set(K("part.mk1.Armor"), 100f); s.PushLive(raid);
            Assert.AreEqual((float)Math.Round(RulesProfile.Default.MechArmor * 2f), m.MaxArmor); Assert.Greater(m.MaxArmor, max0);
            Assert.AreEqual(0.5f, m.Armor / m.MaxArmor, 1e-3f);
            Assert.AreEqual(0f, Parts.Get("mk1").Armor); Assert.IsTrue(HlMoveTune.Default.Parts.IsDefault);
            var p = s.ToPreset("x"); Assert.That(p.values.Exists(v => v.key == "part.mk1.Armor" && v.value == 100f), "a profile keeps the part key");
        }

        [Test]
        public void PresetRoundTripsThroughAFileToTheSameHash()
        {
            var a = new LabSession { WavesOn = false, Level = 3 };
            a.Set(K("RingGood"), 0.42f); a.Set(K("DashCooldown"), 0.8f); a.Set(K("ComboMax"), 6); a.Set(K("AirDash"), 0); a.Set(K("Wave2.Walkers"), 3);
            a.Save(tmp, "feel one");
            var b = new LabSession();
            b.LoadFile(tmp, "feel one");
            Assert.That(b.RulesHash(), Is.EqualTo(a.RulesHash()));
            Assert.That(b.WavesOn, Is.False); Assert.That(b.Level, Is.EqualTo(3));
            Assert.That(b.Rules.RingGood, Is.EqualTo(0.42f)); Assert.That(b.Rules.Waves[1][1], Is.EqualTo(3));
            Assert.That(b.Rules.Has(Features.AirDash), Is.False);
            Assert.That(LabSession.PresetNames(tmp), Is.EqualTo(new[] { "feel-one" }), "a space becomes a dash in the file name");
        }

        [Test]
        public void ThePresetFileHoldsOnlyWhatDiffersFromDefault()
        {
            var s = new LabSession(); s.Set(K("AtbFill"), 4f);
            var p = s.ToPreset("x");
            Assert.That(p.values.Count, Is.EqualTo(1)); Assert.That(p.values[0].key, Is.EqualTo("AtbFill"));
        }

        [Test]
        public void AnUnknownKeyInAPresetIsSkipped()
        {
            var s = new LabSession();
            s.Load(new LabPreset { name = "old", values = { new LabValue { key = "GoneSlider", value = 9 }, new LabValue { key = "AtbFill", value = 5 } } });
            Assert.That(s.Rules.AtbFill, Is.EqualTo(5f));
        }

        [Test]
        public void ASliderReachesTheRebuiltRaidAndDefaultIsUntouched()
        {
            float ring = RulesProfile.Default.RingGood, cd = RulesProfile.Default.DashCooldown;
            var s = new LabSession(); s.Set(K("RingGood"), 0.5f); s.Set(K("DashCooldown"), 0.2f); s.Set(K("AirDash"), 0);
            var raid = s.Build(HlTune.Seed);
            Assert.That(raid.Rules.RingGood, Is.EqualTo(0.5f)); Assert.That(raid.Rules.DashCooldown, Is.EqualTo(0.2f));
            Assert.That(raid.Rules.Has(Features.AirDash), Is.False);
            Assert.That(RulesProfile.Default.RingGood, Is.EqualTo(ring)); Assert.That(RulesProfile.Default.DashCooldown, Is.EqualTo(cd));
            Assert.That(RulesProfile.Default.Has(Features.AirDash), Is.True);
            Assert.That(ReferenceEquals(raid.Rules, s.Rules), Is.False, "the sim gets its own copy, so a later slider move cannot change a running raid");
            s.Set(K("RingGood"), 0.1f);
            Assert.That(raid.Rules.RingGood, Is.EqualTo(0.5f));
        }

        [Test]
        public void ADefaultSessionBuildsTheSameRaidAsTheGame()
        {
            var lab = new LabSession { Arena = false, God = false }.Build(HlTune.Seed); var game = new Raid(HlTune.Seed);   // the Undercity with the lab's defaults
            for (int i = 0; i < 120; i++) { lab.Step(new PilotInput[1]); game.Step(new PilotInput[1]); }
            Assert.That(lab.StateHash(), Is.EqualTo(game.StateHash()));
        }

        [Test]
        public void WavesOffAndTheLevelJumpReachTheRaid()
        {
            var s = new LabSession { WavesOn = false, Arena = false, Level = 4 };
            var raid = s.Build(HlTune.Seed);
            Assert.That(raid.WavesOn, Is.False); Assert.That(raid.LevelNo, Is.EqualTo(4));
            for (int i = 0; i < 60 * 20; i++) raid.Step(new PilotInput[1]);
            Assert.That(raid.Enemies.Count, Is.EqualTo(0));
        }

        [Test]
        public void ResetAllPutsEveryThingBack()
        {
            var s = new LabSession { WavesOn = false, God = false, Arena = false, Level = 5 }; s.Set(K("AtbFill"), 3f);
            s.ResetAll();
            Assert.That(s.ChangedKnobs(), Is.Empty); Assert.That(s.WavesOn, Is.True); Assert.That(s.God, Is.True); Assert.That(s.Arena, Is.True); Assert.That(s.Level, Is.EqualTo(1));
        }

        [Test]
        public void ANoteHasTheTimeTheTickTheLevelTheChangesAndTheText()
        {
            var n = new LabNote
            {
                When = new DateTime(2026, 11, 2, 14, 32, 5), SceneTime = 12.34f, Tick = 740, Level = 2, Wave = 3, EnemiesAlive = 4, RulesHash = "abc",
                Changed = { "RingGood 0.4 (default 0.31)" }, Text = "dash feels floaty\nlanding is late", Shot = "shots/x.png", Preset = "floaty",
            };
            string t = LabNotes.Format(n);
            Assert.That(t, Does.StartWith("## 14:32:05 · scene 12.3 s · tick 740 · level 2 · wave 3"));
            Assert.That(t, Does.Contain("enemies alive: 4").And.Contain("RingGood 0.4 (default 0.31)").And.Contain("Preset: floaty").And.Contain("![shot](shots/x.png)"));
            Assert.That(t, Does.Contain("> dash feels floaty\n> landing is late"));
            Assert.That(LabNotes.Format(new LabNote { When = n.When }), Does.Contain("Changed: none (defaults)"));
        }

        [Test]
        public void NotesAppendToThatDaysFileUnderOneTitle()
        {
            var day = new DateTime(2026, 11, 2, 9, 0, 0);
            string p1 = LabNotes.Append(tmp, new LabNote { When = day, Text = "first" });
            string p2 = LabNotes.Append(tmp, new LabNote { When = day.AddMinutes(5), Text = "second" });
            Assert.That(p2, Is.EqualTo(p1)); Assert.That(Path.GetFileName(p1), Is.EqualTo("2026-11-02-notes.md"));
            string t = File.ReadAllText(p1);
            Assert.That(t, Does.StartWith("# Lab notes 2026-11-02"));
            Assert.That(System.Text.RegularExpressions.Regex.Matches(t, "# Lab notes").Count, Is.EqualTo(1));
            Assert.That(System.Text.RegularExpressions.Regex.Matches(t, "\n## ").Count, Is.EqualTo(2));
            Assert.That(t.IndexOf("> first"), Is.LessThan(t.IndexOf("> second")));
        }


        [Test]
        public void EveryKnobAtItsMinAndMaxBuildsARaidThatSteps()
        {
            foreach (var k in LabKnobs.All)
                foreach (float v in new[] { k.Min, k.Max })
                {
                    if (k.Group == LabKnobs.PartsGroup) continue;   // 189 knobs that change only the stat derivation: the all-min and all-max raids below cover them
                    var s = new LabSession(); s.Set(k, v);
                    Assert.That(s.Get(k), Is.EqualTo(v), k.Key);
                    var raid = s.Build(HlTune.Seed);
                    for (int i = 0; i < 30; i++) raid.Step(new PilotInput[1]);
                }
            var all = new LabSession();
            foreach (var k in LabKnobs.All) all.Set(k, k.Max);
            var big = all.Build(HlTune.Seed);
            for (int i = 0; i < 300; i++) big.Step(new PilotInput[1]);
            Assert.That(big.Rules.ComboMax, Is.EqualTo(8)); Assert.That(big.Rules.DroneCap, Is.EqualTo(20));
            var low = new LabSession();
            foreach (var k in LabKnobs.All) if (k.Group == LabKnobs.PartsGroup) low.Set(k, k.Min);
            var small = low.Build(HlTune.Seed);
            for (int i = 0; i < 300; i++) small.Step(new PilotInput[1]);
            Assert.That(small.Mechs[0].Stats.Speed, Is.GreaterThan(0f), "every part slider at its minimum still walks");
        }

        [Test]
        public void AWaveEditNeverReachesTheDefaultTable()
        {
            var s = new LabSession(); s.Set(K("Wave1.Drones"), 9);
            Assert.That(s.Rules.Waves[0][0], Is.EqualTo(9));
            Assert.That(RulesProfile.Default.Waves[0][0], Is.EqualTo(2));   // GDD-D171: wave 1 has two drones
            Assert.That(ReferenceEquals(s.Rules.Waves, RulesProfile.Default.Waves), Is.False);
            Assert.That(s.Build(HlTune.Seed).Rules.Waves[0][0], Is.EqualTo(9));
        }

        [Test]
        public void ANoteCarriesTheAnimationContext()
        {
            string t = LabNotes.Format(new LabNote { When = new DateTime(2026, 11, 2), Anim = "Breaker / Jet at 0.50 s, speed 1, turn 90", TimeScale = 0.25f, God = true });
            Assert.That(t, Does.Contain("Animation: Breaker / Jet at 0.50 s").And.Contain("Time scale: 0.25 · god mode: on"));
        }
        [Test]
        public void EveryAnimationClipHasANameAndALength()
        {
            foreach (var set in new[] { LabAnim.MechClips, LabAnim.DroneClips, LabAnim.WalkerClips })
                foreach (var c in set) { Assert.That(c.Name, Is.Not.Empty); Assert.That(c.Length, Is.GreaterThan(0)); Assert.That(c.Pose, Is.Not.Null); }
        }

        [Test]
        public void TheLabSourcesDeclareNothingInSimAndNeverEditDefault()
        {
            string lab = Path.Combine(Application.dataPath, "Hardlight", "Lab");
            Assert.That(Directory.Exists(Path.Combine(lab, "Sim")), Is.False);
            foreach (var f in Directory.GetFiles(lab, "*.cs", SearchOption.AllDirectories))
            {
                string src = File.ReadAllText(f);
                Assert.That(src, Does.Not.Contain("namespace Hardlight.Sim"), f);
                Assert.That(src, Does.Not.Contain("InternalsVisibleTo"), f);
            }
            // the lab only reads Core: it never assigns to RulesProfile.Default
            foreach (var f in Directory.GetFiles(lab, "*.cs", SearchOption.AllDirectories))
                Assert.That(System.Text.RegularExpressions.Regex.IsMatch(File.ReadAllText(f), @"RulesProfile\.Default\.[\w\[\]\.]+\s*=[^=]"), Is.False, f);
        }
        // ---- L2: the Lab's keys and the key strip

        [Test]
        public void LabKeys_NoClash()
        {
            var seen = new System.Collections.Generic.HashSet<UnityEngine.InputSystem.Key>();
            foreach (var k in LabKeys.All)
            {
                Assert.That(seen.Add(k), Is.True, k + " is used twice");
                foreach (Act a in Enum.GetValues(typeof(Act))) Assert.That(KeyMap.DefaultKey(a), Is.Not.EqualTo(k), $"{k} is the default key of {a}");
                Assert.That(Array.IndexOf(LabKeys.GameFKeys, k), Is.LessThan(0), k + " is one of the game's own F-keys");
            }
        }

        [Test]
        public void Strip_ShowsOnlyLiveKeys()
        {
            var map = KeyMap.Default;
            string arena = LabKeys.StripText(new LabState { Mode = LabMode.Arena, CombatOn = true, Playing = true }, map);
            Assert.That(arena, Does.Contain("F5 stop combat").And.Contain("F7 clear").And.Contain("WASD move").And.Not.Contain("F6"), "no spawn yet: no F6");
            string again = LabKeys.StripText(new LabState { Mode = LabMode.Arena, CombatOn = false, HasLast = true, Playing = true }, map);
            Assert.That(again, Does.Contain("F6 spawn again").And.Contain("F5 start combat"));
            string tuning = LabKeys.StripText(new LabState { Mode = LabMode.Tuning, HasLast = true, Playing = true, Sidebar = true }, map);
            Assert.That(tuning, Does.Not.Contain("F6").And.Not.Contain("move").And.Contain("F4 arena").And.Contain("F3 hide panel"));
            string over = LabKeys.StripText(new LabState { Mode = LabMode.Arena, HasLast = true }, map);
            Assert.That(over, Does.Not.Contain("F5").And.Not.Contain("F6").And.Not.Contain("F7").And.Contain("R restart"));
            var moved = KeyMap.Default; moved.Set(Act.Forward, UnityEngine.InputSystem.Key.I);
            Assert.That(LabKeys.StripText(new LabState { Playing = true }, moved), Does.Contain("IASD move"), "a rebound key shows as bound");
        }

        [Test]
        public void Strip_F6NamesThePickAndRStaysWithThePanelUp()
        {
            var map = KeyMap.Default;
            string pick = LabKeys.StripText(new LabState { Mode = LabMode.Arena, CombatOn = true, HasLast = true, Pick = "Sniper", Playing = true }, map);
            Assert.That(pick, Does.Contain("F6 spawn Sniper at aim"));
            string over = LabKeys.StripText(new LabState { Mode = LabMode.Arena, Sidebar = true }, map);
            Assert.That(over, Does.Contain("R restart"), "a raid that ended with the panel up still says how to restart");
        }

        [Test]
        public void Spawner_PickSetsF6sUnitWithoutSpawning()
        {
            var r = new LabSession().Build(Hardlight.Sim.HlTune.Seed); var sp = new LabSpawner();
            sp.Pick(LabUnit.Sniper);
            Assert.That(r.Enemies.Count, Is.EqualTo(0));
            Assert.That(sp.HasLast, Is.True); Assert.That(sp.Unit, Is.EqualTo(LabUnit.Sniper));
            sp.ResetCount();
            Assert.That(sp.HasLast, Is.True, "the pick outlives a rebuild");
        }

        [Test]
        public void Strip_ListsF2Feedback()
        {
            Assert.That(LabKeys.StripText(new LabState { Mode = LabMode.Arena, Playing = true }, KeyMap.Default), Does.Contain("F2 feedback"));
            Assert.That(LabKeys.StripText(new LabState { Playing = true, Puppet = new System.Collections.Generic.List<string> { "LMB shot" } }, KeyMap.Default), Does.Contain("F2 feedback"));
        }
    }
}
