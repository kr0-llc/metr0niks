using System;
using Metr0niks.Core;

namespace Metr0niks.Core
{
    // The raid seed (kr0, 2026-11-02): every drop-in rolls a fresh seed unless the player typed one. The seed drives the
    // raid's RNG (what drops where, when) and the level's contract, condition and twist; the district stays the Raid Lab.
    // A seed is always 1..Max, so it fits CampaignSave.Validate. Typed text: digits in range are used as they are, anything
    // else (words, long numbers) is hashed to a stable seed, so "alpha" always plays the same raid.
    public static class SeedCode
    {
        public const int Max = (1 << 30) - 1;

        public static bool IsValid(int seed) => seed > 0 && seed <= CampaignSave.MaxSeed;

        public static int Normalize(ulong v) => (int)(v % Max) + 1;

        // A fresh seed from entropy the caller supplies (the Runtime's clock and a GUID); the Sim never reads either.
        public static int Roll(int entropyA, int entropyB)
        {
            ulong h = (ulong)(uint)entropyA * 0x9E3779B97F4A7C15UL ^ (ulong)(uint)entropyB * 0xC2B2AE3D27D4EB4FUL;
            h ^= h >> 29; h *= 0xBF58476D1CE4E5B9UL; h ^= h >> 32;
            return Normalize(h);
        }

        // The replay code the report shows and the garage accepts: the seed and the level it was played at, "1234-L2".
        // A level is part of the code because the contract, condition and twist are drawn level by level from the seed.
        public static string Code(int seed, int level) => $"{seed}-L{level}";

        // Blank or whitespace: false (the caller rolls). Otherwise the typed seed; "-Ln" after it (n = 1..rules.MaxLevel, any case)
        // is the level to replay it at (0 when absent). "-5" or "abc-L9" are not codes: they hash like any other text.
        public static bool TryParseCode(RulesProfile rules, string text, out int seed, out int level)
        {
            level = 0;
            if (text != null)
            {
                string t = text.Trim();
                int i = t.LastIndexOf('-');
                if (i > 0 && i == t.Length - 3 && (t[i + 1] == 'L' || t[i + 1] == 'l') && t[i + 2] >= '1' && t[i + 2] <= '0' + rules.MaxLevel
                    && TryParse(t.Substring(0, i), out seed))
                { level = t[i + 2] - '0'; return true; }
            }
            return TryParse(text, out seed);
        }

        // Blank or whitespace: false (the caller rolls). Otherwise the typed seed.
        public static bool TryParse(string text, out int seed)
        {
            seed = 0;
            if (text == null) return false;
            text = text.Trim();
            if (text.Length == 0) return false;
            if (long.TryParse(text, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out long n) && n >= 1 && n <= Max) { seed = (int)n; return true; }
            uint h = 2166136261u;                                   // FNV-1a over the characters
            foreach (char c in text) { h ^= c; h *= 16777619u; }
            seed = Normalize(h);
            return true;
        }
    }
}
