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

    // A preset or tuning profile on disk: only the sliders that differ from RulesProfile.Default (values), plus the lab's own switches. An old preset
    // has name, wavesOn, level and values; JsonUtility leaves the profile fields (created, alert, playtest, note, build, protocol, rulesHash) at their
    // defaults for it, so it loads as before. A profile (Sandbox Tune > Profiles) fills all of them; wavesOn and level are then the session's, not read.
    [Serializable] public sealed class LabPreset
    {
        public string name; public bool wavesOn = true; public int level = 1;
        public string created = "", note = "", build = "", rulesHash = "";
        public int alert, protocol;          // alert: the alert the profile was saved at (start state, informational); 0 in an old preset
        public bool playtest;                // the Sandbox mode it was saved in (informational)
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
        public void Set(Knob k, float v) { k.Set(Rules, Move, Math.Max(k.Min, Math.Min(k.Max, v))); Rev++; }
        public int Rev;                  // counts slider writes: the panel pushes the Live ones into the running raid when it moves
        public bool Changed(Knob k) => Math.Abs(k.Get(Rules, Move) - k.Default) > 1e-6f;

        public List<Knob> ChangedKnobs() { var l = new List<Knob>(); foreach (var k in LabKnobs.All) if (Changed(k)) l.Add(k); return l; }

        // Live tuning (TDD-D48): write every Live slider into the running raid's own Rules and Move copies (Build made them, never
        // RulesProfile.Default), set MechSpeed (readonly on Raid, per raid) and re-derive each mech's stats from its loadout (armour keeps its
        // fraction). Called between ticks. Restart knobs are left: the raid built them in its constructor.
        public static readonly System.Reflection.FieldInfo MechSpeedField = typeof(Raid).GetField("MechSpeed");
        public void PushLive(Raid raid)
        {
            foreach (var k in LabKnobs.All) if (k.Live) k.Set(raid.Rules, raid.Move, Get(k));
            MechSpeedField?.SetValue(raid, Move.MechSpeed);
            foreach (var m in raid.Mechs)
            {
                float be = m.BeamE, cd = m.AbilCd; bool lk = m.BeamLock, bm = m.Beaming;      // DevSetLoadout resets the ability state: a slider must not cancel a held beam or refill the shoulder active
                raid.DevSetLoadout(m, m.Loadout);
                m.BeamE = be; m.AbilCd = cd; m.BeamLock = lk; m.Beaming = bm;
            }
        }

        // A short hex of the Restart sliders, the district and the level: what the running raid was built from. Live sliders are not in it.
        public string RestartKey()
        {
            ulong h = 14695981039346656037UL;
            foreach (var k in LabKnobs.All)
                if (!k.Live) foreach (char c in k.Key + "=" + Get(k).ToString("R", CultureInfo.InvariantCulture) + ";") { h ^= c; h *= 1099511628211UL; }
            return h.ToString("x16") + "|" + (Arena ? "arena" : "undercity") + "|" + Level;
        }

        public List<Knob> PendingRestart() { var l = new List<Knob>(); foreach (var k in LabKnobs.All) if (!k.Live && Changed(k)) l.Add(k); return l; }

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

        // A tuning profile (kr0 2026-12-09, Sandbox slice 6): the changed knobs and the rules hash, stamped with when, the build and the alert it was made at.
        public LabPreset ToProfile(string name, int alert, bool playtest, string note = "", DateTime? now = null)
        {
            var p = ToPreset(name);
            p.created = (now ?? DateTime.Now).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
            p.alert = alert; p.playtest = playtest; p.note = note ?? ""; p.build = Hardlight.Netplay.HlBuild.Id; p.protocol = Hardlight.Netplay.HlBuild.Protocol; p.rulesHash = RulesHash();
            return p;
        }

        // Loads a profile's knobs only: every slider back to default first, then the profile's values (an unknown key is skipped). The district, the level,
        // the waves switch and god stay as they are. Rev moves, so the panel pushes it into the running raid and every new raid (PushLive) until reset.
        public void LoadProfile(LabPreset p)
        {
            Rules = Fresh(); Move = HlMoveTune.Default.With(_ => { });
            PresetName = p.name ?? "";
            foreach (var v in p.values) { var k = LabKnobs.Find(v.key); if (k != null) Set(k, v.value); }
            Rev++;
        }

        // Writes the profile file (scratch folder, or an Export folder): <dir>/<SafeName>.json. Refuses the repo's feedback/ folder (kr0's verdicts live in feedback/human).
        public string SaveProfile(string dir, string name, int alert, bool playtest, string note = "")
        {
            if (LabPaths.IsFeedbackPath(dir)) throw new IOException("tuning profiles are never written under feedback/");
            Directory.CreateDirectory(dir);
            PresetName = name;
            string path = Path.Combine(dir, SafeName(name) + ".json");
            File.WriteAllText(path, JsonUtility.ToJson(ToProfile(name, alert, playtest, note), true));
            return path;
        }

        public static bool TryReadProfile(string dir, string name, out LabPreset p)
        {
            p = null; string path = Path.Combine(dir, SafeName(name) + ".json");
            if (!File.Exists(path)) return false;
            try { p = JsonUtility.FromJson<LabPreset>(File.ReadAllText(path)); } catch (Exception) { p = null; }
            if (p == null) return false;
            if (string.IsNullOrEmpty(p.name)) p.name = name;
            if (p.values == null) p.values = new List<LabValue>();
            return true;
        }

        // ---- files: the old presets in feedback/human/lab/presets/<name>.json (read only now; Sandbox profiles go to LabPaths.ScratchProfiles)
        /// A file-safe name: invalid characters become _, spaces become dashes (so `tune profile NAME` and a copied npm command work); empty gives "preset".
        public static string SafeName(string n) { n = n ?? ""; foreach (char c in Path.GetInvalidFileNameChars()) n = n.Replace(c, '_'); n = n.Trim().Replace(' ', '-'); return n.Length == 0 ? "preset" : n; }

        // sweepFile: tuning-runs/lab-presets.jsonl. A save also appends the preset as one sweep row (LabSweepRow, TDD-D48).
        public void Save(string dir, string name, string sweepFile = null, string note = "")
        {
            Directory.CreateDirectory(dir);
            PresetName = name;
            File.WriteAllText(Path.Combine(dir, SafeName(name) + ".json"), JsonUtility.ToJson(ToPreset(name), true));
            if (!string.IsNullOrEmpty(sweepFile)) LabSweepRow.Append(sweepFile, LabSweepRow.Line(this, name, note));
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
        /// Scratch tuning profiles: this machine only (kr0 2026-12-09: a save never writes into feedback/human, kr0's verdicts). Overridable so tests write to a temp folder.
        public static string ScratchProfiles => Path.Combine(Application.persistentDataPath, "sandbox", "tuning");   // a getter: persistentDataPath may not be read from a type initialiser
        /// Where the Editor-only Export copies a profile to check in on purpose.
        public static string ExportProfiles => Path.Combine(Root, "tuning-runs", "profiles");
        /// True for a path inside a feedback/ folder anywhere (the repo's feedback/human and feedback/synthetic).
        public static bool IsFeedbackPath(string dir)
        {
            var parts = Path.GetFullPath(dir).Replace('\\', '/').Split('/');
            foreach (var s in parts) if (s == "feedback") return true;
            return false;
        }
        public static string LabDir => Path.Combine(Root, "feedback", "human", "lab");
        public static string Presets => Path.Combine(LabDir, "presets");   // the old presets: read only in the Sandbox ("legacy")
        public static string SweepFile => Path.Combine(Root, "tuning-runs", "lab-presets.jsonl");
        public static string Shots => Path.Combine(LabDir, "shots");
    }
}
