using System;
using System.Collections.Generic;
using UnityEngine;

namespace SailOut
{
    // The placeable enemies (D-1, kr0 2026-12-01 F2: "place other enemies from hardlight or from our unity assets"). Filled by the Editor
    // (Metr0niks > SailOut > Build Enemy Catalogue) into Resources/SoSpawnCatalog, read by SoSpawner. A Drone entry has no prefab: it is
    // SailOut's real riot drone (SoDrone, with its AI) made by SoDrones. Every other entry stands as a target (SoSpawnTarget).
    public class SoSpawnCatalog : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public string Name;         // "assault robot": one word per console id (spaces become underscores)
            public string Group;        // "SailOut", "Protofactor", "Hardlight (view only)"
            public GameObject Prefab;   // null for the riot drone
            public bool Drone;          // SailOut's SoDrone: AI and all
            public float Hp = 300f;
            public float Yaw;           // turns the model to face +Z when it does not already
            public string Note;
            public string Id => Name.Replace(' ', '_');
        }

        public List<Entry> Entries = new List<Entry>();

        public Entry Find(string word)
        {
            if (string.IsNullOrEmpty(word)) return null;
            string w = Norm(word);
            foreach (var e in Entries) if (Norm(e.Name) == w) return e;
            Entry hit = null;
            foreach (var e in Entries) if (Norm(e.Name).StartsWith(w)) { if (hit != null) return null; hit = e; }   // a unique prefix
            return hit;
        }

        static string Norm(string s) => s.Trim().ToLowerInvariant().Replace('_', ' ').Replace('-', ' ');
    }
}
