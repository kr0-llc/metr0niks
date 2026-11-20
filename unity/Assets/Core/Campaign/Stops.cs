using System;
using System.Collections.Generic;

namespace Metr0niks.Core
{
    // GDD-D153: what an Unknown stop ("?") turns out to be on arrival. Byte values ride the save and the resume code (StopDone is by step,
    // not by type, so only a reorder here matters to the exposed and stall masks of slices 2 and 3).
    public enum StopType : byte { Chapel, Bazaar, Defector }

    // GDD-D153 (3): the Unknown stop's draw and the stop tunables. Engine-free and deterministic: the type of each stop is fixed by the op's
    // seed (the campaign's seed base and the op, Ops.SeedFor), the campaign's run count (OpProgress.Run) and the step, walked over the route
    // in order. Each stop draws with equal odds among the built types not yet drawn in this run, so an op has at most one of each type; a
    // route with more stops than built types draws its extra stops from every built type. A death, a quit, a resume or a code load never
    // moves the run count, so a stop met again is the same type.
    public static class Stops
    {
        // ---- the tunables (kr0 retunes here; the GDD-D153 row is the plain-words record). Slices 2 (Defector) and 3 (Night Bazaar) read them.
        public const int WipeScale = 40;               // Wipe the file: 40 x the alert's scrap scale (48 at alert 2 ... 72 at alert 5)
        public const int PlansScale = 60;              // St0len OEM Plans: 60 x the alert's scrap scale (72 ... 108)
        public const float PlansDamage = 1.25f;        // every hit on an exposed type, a step after Trace in the damage order
        public const float WipeTimeEvery = 2f;         // under a Wipe the Crackdown meter climbs one point from time every 2 s (was 1 s)
        public const int BazaarMarkup = 2;             // Night Bazaar weapons cost 2 x their garage price
        public const int BazaarNetPrice = 200;         // Supply and the third Netsight slot, each
        public const int BazaarRepairPerScrap = 2;     // the stall repairs 1 scrap per 2 armour, Tithe or not
        public const int StallGoods = 3;               // goods on the stall a visit, at most
        public const int MalfunctionOneIn = 3;         // a Netsight good bought at the stall malfunctions 1 time in 3
        public const float MalfunctionArmor = 0.25f;   // the surge burns 25% of max armour (never below 1)

        public const int TypeCount = 3;
        public const int ExposedTypes = 5;             // slice 2: Police walker, Bulwark, Rooftop sniper, Riot Captain, Juggernaut (OpProgress.Exposed)
        public const int ExposedMaskAll = (1 << ExposedTypes) - 1;
        public const int StallMaskAll = (1 << StallGoods) - 1;   // slice 3: OpProgress.StallBought, a bit per stall slot

        // Which stop types are built: the Chapel (slice 1) and the Defector (slice 2); the Night Bazaar lands with slice 3. The draw reads this table, so a
        // save or code taken under one table reloads under another with its stops redrawn (a Chapel can come back as the Defector with its
        // StopDone bit already set). The slice that builds a type therefore bumps CampaignCode.Version (and CampaignSave.CurrentVersion if
        // disk saves are on): older codes are refused, no back-compat (kr0 2026-11-18; review 2026-11-20 item 6).
        static readonly bool[] built = ShippedTypes();
        static bool[] ShippedTypes() => new[] { true /*Chapel*/, false /*Bazaar: slice 3*/, true /*Defector: slice 2, code version 12*/ };
        public static bool Built(StopType t) => (int)t < built.Length && built[(int)t];
        // Tests only (and the slices that land a type).
        public static void SetBuilt(StopType t, bool on) { if ((int)t < built.Length) built[(int)t] = on; }
        public static void ResetBuilt() { var s = ShippedTypes(); for (int i = 0; i < built.Length; i++) built[i] = s[i]; }
        // Tests only: every stop a Chapel (the tests of the Chapel's own rules, which must not meet another type by the draw).
        public static void ChapelOnly() { for (int i = 0; i < built.Length; i++) built[i] = i == (int)StopType.Chapel; }

        // The type of the Unknown stop at route[step], or null when that step is not an Unknown stop. opSeed is Ops.SeedFor(base, op);
        // run is OpProgress.Run, the campaign's run count for the run in progress.
        public static StopType? TypeAt(int opSeed, int run, StepKind[] route, int step)
        {
            if (route == null || step < 0 || step >= route.Length || route[step] != StepKind.Unknown) return null;
            var rng = new SplitMix(unchecked(opSeed * 7919 + run * 104729 + 61));
            var drawn = new bool[TypeCount];
            var pool = new List<StopType>(TypeCount);
            StopType pick = StopType.Chapel;
            for (int i = 0; i <= step; i++)
            {
                if (route[i] != StepKind.Unknown) continue;
                pool.Clear();
                for (int t = 0; t < TypeCount; t++) if (built[t] && !drawn[t]) pool.Add((StopType)t);
                if (pool.Count == 0) for (int t = 0; t < TypeCount; t++) if (built[t]) pool.Add((StopType)t);   // more stops than types: every built type
                if (pool.Count == 0) pool.Add(StopType.Chapel);   // nothing built (a test's table): the Chapel, never a crash
                pick = pool[rng.Range(0, pool.Count)];
                drawn[(int)pick] = true;
            }
            return pick;
        }

        // The number of Unknown stops on a route.
        public static int CountOn(StepKind[] route) { int n = 0; if (route != null) foreach (var k in route) if (k == StepKind.Unknown) n++; return n; }

        // ---- Meet the Defector (GDD-D153 (8), slice 2): two deals, pick one or walk on, paid from the bank

        // The five State unit types the St0len OEM Plans can expose, a bit each in OpProgress.Exposed and RulesProfile.WeakPoints. The order rides
        // the save and the code: never reorder.
        public enum Unit : byte { Walker, Bulwark, Sniper, RiotCaptain, Juggernaut }
        static readonly string[] unitNames = { "Police walker", "Bulwark", "Rooftop sniper", "Riot Captain", "Juggernaut" };
        public static string UnitName(int unit) => unit >= 0 && unit < unitNames.Length ? unitNames[unit] : "?";

        // A deal's price: its scale x the alert's scrap scale (LevelScale.Scrap), rounded half up. Wipe 48, 56, 64, 72 and Plans 72, 84, 96, 108 at
        // alerts 2 to 5 under the default profile.
        public static int WipePrice(RulesProfile rules, int alert) => DealPrice(WipeScale, rules, alert);
        public static int PlansPrice(RulesProfile rules, int alert) => DealPrice(PlansScale, rules, alert);
        static int DealPrice(int scale, RulesProfile rules, int alert) => (int)Math.Floor(scale * LevelScale.Scrap(rules ?? RulesProfile.Default, Math.Max(1, alert)) + 0.5f);

        // The unit type this Defector's Plans name: drawn with equal odds from the types not yet exposed, fixed by the op seed, the run and the
        // step (a death or a quit shows the same one). -1 when all five are exposed (the Plans are not offered).
        public static int PlansUnit(int opSeed, int run, int step, int exposed)
        {
            var open = new List<int>(ExposedTypes);
            for (int u = 0; u < ExposedTypes; u++) if ((exposed >> u & 1) == 0) open.Add(u);
            if (open.Count == 0) return -1;
            var rng = Stream(0xDEF3C7UL, opSeed, run, step, 0);
            return open[rng.Range(0, open.Count)];
        }

        // A draw's own stream (never the raid's): the salt names the draw, then the op seed, the run count, the step and one more key.
        static SplitMix Stream(ulong salt, int opSeed, int run, int step, int key)
        {
            var h = StateHasher.Start(); h.U(salt); h.U((ulong)(uint)opSeed); h.U((ulong)(uint)run); h.U((ulong)(uint)step); h.U((ulong)(uint)key);
            return new SplitMix(0) { S = h.Value };
        }

        // The arrival title (GDD-D153 (11)): CHAPEL, NIGHT BAZAAR, THE DEFECTOR. Player words; the route shows "?" and UNKNOWN before arrival.
        public static string Title(StopType t) => t == StopType.Bazaar ? "NIGHT BAZAAR" : t == StopType.Defector ? "THE DEFECTOR" : "CHAPEL";
    }
}
