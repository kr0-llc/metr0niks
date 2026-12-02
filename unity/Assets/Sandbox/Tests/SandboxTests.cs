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
        public void Worlds_ComeFromTheMapsFolder_AndFirstLightIsGreyedUntilLoadable()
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
                Assert.That(Find(l, "firstlight").Disabled, Is.EqualTo(SandboxCatalogue.FirstLightNote));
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
        public void Keys_AreNotKeyMapDefaultsOrGameFKeys_AndStripShowsOnlyLiveKeys()
        {
            foreach (Act a in System.Enum.GetValues(typeof(Act))) Assert.That(SandboxKeys.All, Does.Not.Contain(KeyMap.DefaultKey(a)), a.ToString());
            foreach (var k in new[] { Key.F1, Key.F2, Key.F8, Key.F9, Key.F11 }) Assert.That(SandboxKeys.All, Does.Not.Contain(k));
            var running = new SandboxState { Panel = false, Playing = true };
            string s = SandboxKeys.StripText(running, KeyMap.Default);
            Assert.That(s, Does.Contain("F10 watch the AI")); Assert.That(s, Does.Not.Contain("step")); Assert.That(s, Does.Not.Contain("F3"));
            running.Frozen = true; running.HasLast = true; running.Pick = "Walker";
            s = SandboxKeys.StripText(running, KeyMap.Default);
            Assert.That(s, Does.Contain(". step one tick")); Assert.That(s, Does.Contain("F3 spawn Walker at aim"));
            Assert.That(SandboxKeys.StripText(new SandboxState { Playing = false }, KeyMap.Default), Does.Not.Contain("F4"));
        }
    }
}
