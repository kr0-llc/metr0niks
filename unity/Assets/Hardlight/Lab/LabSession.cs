using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Hardlight.Gen;
using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;

namespace Hardlight.Lab
{
    [Serializable] public struct LabValue { public string key; public float value; }

    // A preset on disk: only the sliders that differ from RulesProfile.Default, plus the lab's own switches.
    [Serializable] public sealed class LabPreset
    {
        public string name; public bool wavesOn = true; public int level = 1;
        public List<LabValue> values = new List<LabValue>();
    }

    // What the lab holds between rebuilds: a private copy of the rules the sliders edit, and the switches. RulesProfile.Default
    // is never touched. Build gives the sim its own clone, so a slider cannot change a Raid that is running (the rules never change
    // while a sim runs); Apply rebuilds.
    public sealed class LabSession
    {
        public RulesProfile Rules = Fresh();
        public HlMoveTune Move = HlMoveTune.Default.With(_ => { });      // the movement and combat numbers, a copy like Rules
        public bool WavesOn = true, God = true, Arena = true; public int Level = 1; public string PresetName = "";   // the Lab opens in the Arena, god on (Lab redesign L1)

        static RulesProfile Fresh() => RulesProfile.Default.With(_ => { });

        public void ResetAll() { Rules = Fresh(); Move = HlMoveTune.Default.With(_ => { }); WavesOn = true; God = true; Arena = true; Level = 1; PresetName = ""; }
        public float Get(Knob k) => k.Get(Rules, Move);
        public void Set(Knob k, float v) => k.Set(Rules, Move, Math.Max(k.Min, Math.Min(k.Max, v)));
        public bool Changed(Knob k) => Math.Abs(k.Get(Rules, Move) - k.Default) > 1e-6f;

        public List<Knob> ChangedKnobs() { var l = new List<Knob>(); foreach (var k in LabKnobs.All) if (Changed(k)) l.Add(k); return l; }

        // The district the next Build draws: the Arena (TDD-D46: no waves there) or the Undercity at the level.
        public RaidSpec Spec() => new RaidSpec { Profile = Arena ? ProfileId.Arena : ProfileId.Undercity, Alert = Level };

        public Raid Build(int seed)
        {
            var raid = Arena ? new Raid(Spec(), seed, 1, false, HlTune.Seed, null, null, null, Rules.With(_ => { }), Move.With(_ => { }))
                             : new Raid(seed, 1, WavesOn, HlTune.Seed, null, null, Level, null, Rules.With(_ => { }), Move.With(_ => { }));
            raid.Dev.God = God;
            return raid;
        }

        // A short hex of every slider value: two sessions with the same hash have the same rules.
        public string RulesHash()
        {
            ulong h = 14695981039346656037UL;
            foreach (var k in LabKnobs.All)
                foreach (char c in k.Key + "=" + Get(k).ToString("R", CultureInfo.InvariantCulture) + ";") { h ^= c; h *= 1099511628211UL; }
            return h.ToString("x16");
        }

        public LabPreset ToPreset(string name)
        {
            var p = new LabPreset { name = name, wavesOn = WavesOn, level = Level };
            foreach (var k in ChangedKnobs()) p.values.Add(new LabValue { key = k.Key, value = Get(k) });
            return p;
        }

        public void Load(LabPreset p)
        {
            ResetAll();
            PresetName = p.name ?? ""; WavesOn = p.wavesOn; Level = Math.Max(1, p.level);
            foreach (var v in p.values) { var k = LabKnobs.Find(v.key); if (k != null) Set(k, v.value); }   // an unknown key (a retired slider) is skipped
        }

        // ---- files: feedback/human/lab/presets/<name>.json
        public static string SafeName(string n) { foreach (char c in Path.GetInvalidFileNameChars()) n = n.Replace(c, '_'); return n.Trim().Length == 0 ? "preset" : n.Trim(); }

        public void Save(string dir, string name)
        {
            Directory.CreateDirectory(dir);
            PresetName = name;
            File.WriteAllText(Path.Combine(dir, SafeName(name) + ".json"), JsonUtility.ToJson(ToPreset(name), true));
        }

        public void LoadFile(string dir, string name) => Load(JsonUtility.FromJson<LabPreset>(File.ReadAllText(Path.Combine(dir, SafeName(name) + ".json"))));

        public static string[] PresetNames(string dir)
        {
            if (!Directory.Exists(dir)) return new string[0];
            var files = Directory.GetFiles(dir, "*.json"); Array.Sort(files);
            for (int i = 0; i < files.Length; i++) files[i] = Path.GetFileNameWithoutExtension(files[i]);
            return files;
        }
    }

    public static class LabPaths
    {
        // unity/Assets -> unity -> repo root. Overridable so tests write to a temp folder.
        public static string Root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
        public static string LabDir => Path.Combine(Root, "feedback", "human", "lab");
        public static string Presets => Path.Combine(LabDir, "presets");
        public static string Shots => Path.Combine(LabDir, "shots");
    }
}
