using System;
using System.Collections.Generic;
using System.IO;
using Hardlight.Gen;
using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;

namespace Metr0niks.Sandbox
{
    public enum WorldKind { Arena, OpenArena, Undercity, Authored, SailOutScene, SailOutLevel, Pending }

    /// One thing the World tab can load. Disabled is the reason it cannot be picked now (null = pickable).
    public sealed class WorldEntry
    {
        public string Label, Id, Group, Map, Scene, Note, Disabled;
        public WorldKind Kind;
        public bool Pickable => Disabled == null;
    }

    /// One row of the Mission tab: Walk, or a RaidKind (Warden is the Uplink with the Warden for its boss).
    public sealed class MissionEntry
    {
        public string Label; public bool Walk, Warden; public RaidKind Kind;
    }

    [Serializable] public sealed class SailOutLevel { public string name, scene, note; }
    [Serializable] sealed class SailOutLevelList { public SailOutLevel[] items; }

    // What the Sandbox offers, built from what the game has: the maps on disk, RaidKind, the SailOut level list. No rule here: a new map, kind or
    // SailOut level appears with no Sandbox edit. Engine-light (JsonUtility and file reads only) so EditMode tests call it directly.
    public static class SandboxCatalogue
    {
        public const string MapsDir = "Assets/Hardlight/Resources/Maps";
        public const string SailOutLevelsFile = "Assets/SailOut/levels.json";
        public const string SailOutLab = "Assets/SailOut/Scenes/SailOutLab.unity", SailOutUplink = "Assets/SailOut/Scenes/SailOutUplink.unity";
        /// The contract with SailOut: the Sandbox writes the picked level's name here (Editor SessionState), then loads SailOutLab; SailOut's SoLevels reads it on Start and clears it.
        public const string SailOutLevelKey = "metr0niks.sandbox.sailoutLevel";
        public const string FirstLightNote = "needs map loading from the First Light work";
        public const string GroupHardlight = "Hardlight", GroupSailOut = "SailOut";

        public static string Title(string map)
        {
            if (map.Length == 0) return map;
            int i = map.Length; while (i > 0 && char.IsDigit(map[i - 1])) i--;
            string word = map.Substring(0, i), num = map.Substring(i);
            if (word.Length == 0) return map;
            word = char.ToUpperInvariant(word[0]) + word.Substring(1);
            return num.Length > 0 ? word + " " + num : word;
        }

        /// A map file the current code can load: the Undercity, or a Foundry kit map (District.FoundryMapName takes it).
        public static WorldKind? LoadableKind(string map) => map == "undercity" ? WorldKind.Undercity : map.StartsWith("foundry", StringComparison.Ordinal) ? WorldKind.Authored : (WorldKind?)null;

        public static List<WorldEntry> Worlds(string mapsDir = MapsDir, string sailoutLevels = SailOutLevelsFile, Func<string, bool> sceneExists = null)
        {
            sceneExists = sceneExists ?? File.Exists;
            var l = new List<WorldEntry>();
            l.Add(new WorldEntry { Label = "Arena", Id = "arena", Group = GroupHardlight, Kind = WorldKind.Arena, Note = "160 m, four buildings, a deck" });
            l.Add(new WorldEntry { Label = "Open Arena", Id = "open-arena", Group = GroupHardlight, Kind = WorldKind.OpenArena, Note = "flat 300 m, no buildings" });
            var maps = new List<string>();
            if (Directory.Exists(mapsDir)) foreach (var f in Directory.GetFiles(mapsDir, "*.json")) maps.Add(Path.GetFileNameWithoutExtension(f));
            maps.Sort(StringComparer.Ordinal);
            bool lit = false;
            foreach (var m in maps)
            {
                if (m == "example") continue;
                bool fl = m.StartsWith("firstlight", StringComparison.Ordinal);
                if (fl) lit = true;
                var k = LoadableKind(m);
                l.Add(new WorldEntry { Label = m == "firstlight" ? "First Light" : Title(m), Id = m, Group = GroupHardlight, Map = m, Kind = k ?? WorldKind.Pending,
                    Disabled = k.HasValue ? null : fl ? FirstLightNote : "no map loader for this file yet" });
            }
            if (!lit) l.Add(new WorldEntry { Label = "First Light", Id = "firstlight", Group = GroupHardlight, Kind = WorldKind.Pending, Disabled = FirstLightNote });

            // SailOut: the two direct scenes, then every level SailOut lists as data (no reference to its code)
            l.Add(Scene("SailOut Lab", SailOutLab, sceneExists)); l.Add(Scene("SailOut Uplink", SailOutUplink, sceneExists));
            var lv = Levels(sailoutLevels);
            if (lv == null) l.Add(new WorldEntry { Label = "SailOut levels", Id = "sailout-levels", Group = GroupSailOut, Kind = WorldKind.Pending, Disabled = "waiting on SailOut's levels.json" });
            else foreach (var s in lv)
                l.Add(new WorldEntry { Label = s.name, Id = "sailout:" + s.name, Group = GroupSailOut, Kind = WorldKind.SailOutLevel, Scene = SailOutLab, Note = s.note,
                    Disabled = sceneExists(SailOutLab) ? null : "scene missing: " + SailOutLab });
            return l;
        }

        static WorldEntry Scene(string label, string path, Func<string, bool> exists) =>
            new WorldEntry { Label = label, Id = "scene:" + path, Group = GroupSailOut, Kind = WorldKind.SailOutScene, Scene = path, Disabled = exists(path) ? null : "scene missing: " + path };

        /// The levels SailOut lists, or null when the file is missing or unreadable.
        public static SailOutLevel[] Levels(string file = SailOutLevelsFile)
        {
            try
            {
                if (!File.Exists(file)) return null;
                var w = JsonUtility.FromJson<SailOutLevelList>("{\"items\":" + File.ReadAllText(file) + "}");
                return w != null ? w.items : null;
            }
            catch (Exception) { return null; }
        }

        public static List<MissionEntry> Missions()
        {
            var l = new List<MissionEntry> { new MissionEntry { Label = "Walk (no enemies)", Walk = true } };
            foreach (RaidKind k in Enum.GetValues(typeof(RaidKind))) l.Add(new MissionEntry { Label = k.ToString(), Kind = k });
            l.Add(new MissionEntry { Label = "Warden", Kind = RaidKind.Uplink, Warden = true });
            return l;
        }

        /// Why the loaded world cannot host this mission (null = it can). Foundry kit maps host Convoy, Strike and Uplink; the Undercity Liberation and Uplink;
        /// the arenas only Walk (they carry no mission sites).
        public static string MissionBlock(WorldEntry w, MissionEntry m)
        {
            if (m.Walk) return null;
            switch (w.Kind)
            {
                case WorldKind.Arena: case WorldKind.OpenArena: return "the arena has no mission sites: use Walk and the Spawn tab";
                case WorldKind.Undercity: return m.Kind == RaidKind.Strike || m.Kind == RaidKind.Convoy ? "needs the Foundry's mission sites" : null;
                case WorldKind.Authored: return m.Kind == RaidKind.Liberation ? "this map has no Liberation zone" : null;
                default: return "not a Hardlight map";
            }
        }

        public static RaidSpec SpecFor(WorldEntry w, MissionEntry m, int level)
        {
            switch (w.Kind)
            {
                case WorldKind.Arena: case WorldKind.OpenArena: return new RaidSpec { Profile = ProfileId.Arena, Alert = level };
                case WorldKind.Authored:
                    if (m.Walk) return RaidSpec.Convoy(level);   // the same map, asleep
                    if (m.Warden || m.Kind == RaidKind.Uplink) return Hardlight.Runtime.OpFlow.FoundryUplink(level);
                    return m.Kind == RaidKind.Strike ? RaidSpec.Strike(level) : m.Kind == RaidKind.Convoy ? RaidSpec.Convoy(level) : new RaidSpec { Kind = m.Kind, Profile = ProfileId.FoundryBelt, Alert = level };
                default:
                    if (m.Walk) return RaidSpec.Uplink(level);
                    if (m.Kind == RaidKind.Liberation) return RaidSpec.Liberation(level);
                    if (m.Warden) return RaidSpec.Uplink(level).With(s => s.Boss = BossKind.Warden);
                    return m.Kind == RaidKind.Uplink ? RaidSpec.Uplink(level) : new RaidSpec { Kind = m.Kind, Alert = level };
            }
        }
    }
}
