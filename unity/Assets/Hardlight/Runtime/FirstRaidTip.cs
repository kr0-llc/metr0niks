using UnityEngine;

namespace Hardlight.Runtime
{
    // The first-raid tip card (QA fix round 1): shown on drop-in until the player's first extract, then never again.
    // The flag lives in the settings (PlayerPrefs, like hl.camera), not in the campaign save, so a new campaign does not bring the card back.
    public static class FirstRaidTip
    {
        public const string Key = "hl.firstExtractDone";
        public const float ShowSeconds = 12f;                       // the card fades after this long into a raid, or at the first kill (H toggles it)
        public static bool Done => PlayerPrefs.GetInt(Key, 0) == 1;
        public static void MarkDone() { PlayerPrefs.SetInt(Key, 1); PlayerPrefs.Save(); }
        public static void Reset() { PlayerPrefs.DeleteKey(Key); }
        public static bool ShouldShow(bool dismissed, float raidClock, bool killed = false) => !Done && !dismissed && !killed && raidClock < ShowSeconds;

        public const string Text = "FIRST RAID" + Nl + "WASD walk  ·  mouse aim  ·  LMB minigun" + Nl + "RMB hold, let go on the ring: heavy" + Nl + "SHIFT dash  ·  SPACE jets  ·  TAB Netsight" + Nl + "Clear 5 waves, then ENTER extracts." + Nl + "H hides this";
        const string Nl = "\n";
    }
}
