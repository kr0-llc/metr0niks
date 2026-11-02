using System;
using System.Collections.Generic;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    [Serializable]
    public sealed class OwnedPart { public string Id; public float Wear; public int Mk = 1; }

    [Serializable]
    public sealed class SaveRecords { public int Extracts, Deaths, BestCombo, Overtimes, ClimbsComplete; public int MostBanked; }

    // One player's campaign file (versioned JSON data; the Runtime's HlSaveStore writes it with a temp file and a rename).
    // Public fields only so Unity's JsonUtility reads and writes it; the rules live in HlCampaign.
    [Serializable]
    public sealed class HlSave
    {
        public const int CurrentVersion = 1;
        public int Version = CurrentVersion;
        public int Bank;
        public List<OwnedPart> Owned = new List<OwnedPart>();
        public string[] Fitted = new string[6];
        public int Level = 1, Highest = 1;
        public const int MaxSeed = 1 << 30;
        public int ClimbSeed = 1;                     // the seed of the last (or next) raid, kept so a run can be replayed (kr0 2026-11-02; supersedes EX-3)
        public bool InRaid;                           // set at Drop in, cleared at the end: a file left with it is a death
        public int InRaidLevel;
        public SaveRecords Records = new SaveRecords();

        public static HlSave NewCampaign(int climbSeed)
        {
            var s = new HlSave { ClimbSeed = climbSeed };
            for (int i = 0; i < Parts.SlotCount; i++)
            {
                s.Fitted[i] = Parts.Starter[i];
                if (Parts.Starter[i] != null) s.Owned.Add(new OwnedPart { Id = Parts.Starter[i] });
            }
            return s;
        }

        // Rejects every bad range (EX-8). Returns null when the file is fine, else what is wrong.
        public string Validate()
        {
            if (Version < 1 || Version > CurrentVersion) return $"unknown save version {Version}";
            if (Bank < 0 || Bank > RulesProfile.Default.MaxBank) return $"scrap {Bank} is out of range";
            if (Level < 1 || Level > RulesProfile.Default.MaxLevel) return $"level {Level} is out of range";
            if (Highest < 1 || Highest > RulesProfile.Default.MaxLevel) return $"highest level {Highest} is out of range";
            if (Level > Highest + 1) return $"level {Level} is above the highest reached + 1";
            if (ClimbSeed <= 0 || ClimbSeed > MaxSeed) return "raid seed out of range";
            if (Owned == null || Fitted == null || Fitted.Length != Parts.SlotCount) return "missing parts";
            var seen = new HashSet<string>();
            foreach (var o in Owned)
            {
                var p = Parts.Get(o?.Id);
                if (p == null) return $"unknown part {o?.Id}";
                if (!seen.Add(o.Id)) return $"part {o.Id} owned twice";
                if (o.Mk < 1 || o.Mk > 3) return $"{o.Id} Mk {o.Mk} out of range";
                if (o.Wear < 0 || o.Wear > 1 || float.IsNaN(o.Wear)) return $"{o.Id} wear out of range";
            }
            for (int i = 0; i < Fitted.Length; i++)
            {
                var id = Fitted[i];
                if (string.IsNullOrEmpty(id)) { if (Parts.Starter[i] != null) return $"slot {(Slot)i} is empty"; continue; }
                var p = Parts.Get(id);
                if (p == null) return $"unknown fitted part {id}";
                if ((int)p.Slot != i) return $"{id} is in the wrong slot";
                if (!seen.Contains(id)) return $"{id} is fitted but not owned";
            }
            return null;
        }

        // Older versions up to this one (only version 1 exists).
        public void Migrate()
        {
            if (Version < CurrentVersion) Version = CurrentVersion;
            for (int i = 0; i < Fitted.Length; i++) if (Fitted[i] == "") Fitted[i] = null;
        }
    }
}
