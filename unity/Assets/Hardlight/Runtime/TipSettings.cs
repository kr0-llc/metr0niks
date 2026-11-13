using System.Collections.Generic;
using UnityEngine;

namespace Hardlight.Runtime
{
    // The "Show tips" setting and the set of moment tips this device has already seen (GDD-D90, kr0 2026-11-10: "give option to not show
    // tooltips"; GDD-D106: the seen set also holds the training nudges, and a feature the player has used). View-side, in PlayerPrefs like hl.camera: not in the campaign save, so a new campaign does not bring the tips back.
    // hl.tips = 1 or 0 (default 1); hl.tips.seen = tip ids joined by commas. Turning tips back on shows only the tips not seen yet.
    public static class TipSettings
    {
        public const string ShowKey = "hl.tips", SeenKey = "hl.tips.seen";
        /// The retired first-raid card keys (GDD-D106 removed the cards): ResetAll clears them so old devices carry nothing stale.
        static readonly string[] LegacyKeys = { "hl.firstExtractDone", "hl.tips.raids" };

        public static bool Show
        {
            get => PlayerPrefs.GetInt(ShowKey, 1) == 1;
            set { PlayerPrefs.SetInt(ShowKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static HashSet<string> SeenSet()
        {
            var set = new HashSet<string>();
            foreach (var s in PlayerPrefs.GetString(SeenKey, "").Split(',')) if (s.Length > 0) set.Add(s);
            return set;
        }

        public static bool Seen(string id) => SeenSet().Contains(id);

        public static void MarkSeen(string id)
        {
            var set = SeenSet();
            if (!set.Add(id)) return;
            PlayerPrefs.SetString(SeenKey, string.Join(",", set)); PlayerPrefs.Save();
        }

        /// "Reset tips" in the pause: every moment tip can show once more. Leaves the Show switch alone.
        public static void ResetSeen() { PlayerPrefs.DeleteKey(SeenKey); PlayerPrefs.Save(); ResetCount++; }

        /// Bumped by every ResetSeen: a running raid's HUD compares it and clears its own copy of the seen set.
        public static int ResetCount { get; private set; }

        /// For tests: back to the defaults (tips on, nothing seen).
        public static void ResetAll() { PlayerPrefs.DeleteKey(ShowKey); PlayerPrefs.DeleteKey(SeenKey); PlayerPrefs.DeleteKey(LegacyKeys[0]); PlayerPrefs.DeleteKey(LegacyKeys[1]); }
    }
}
