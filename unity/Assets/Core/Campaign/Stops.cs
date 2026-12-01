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
        public const int WipeScale = 40;               // Expunge records (was Wipe the file): 40 x the alert's scrap scale (48 at alert 2 ... 72 at alert 5)
        public const int PlansScale = 60;              // Stolen plans: 60 x the alert's scrap scale (72 ... 108)
        public const float PlansDamage = 1.5f;         // every hit on a marked mob, a step after Trace in the damage order (kr0 2026-11-20: was 1.25; a boss only while its weak point is open)
        public const int PlansOneIn = 10;              // a mob of an exposed type carries the marker 1 time in 10 (10%, kr0 2026-11-21), rolled at its spawn (Stops.PlansRoll)
        public const int PlansCap = 6;                 // at most this many marked mobs alive (a boss never counts)
        public const int PlansSmallCap = 2;            // ... of which at most this many drones and ticks together
        public const int PlansCards = 2;                // the Defector offers at most this many Plans, as many cards
        public const int PlansCrack = 1250;            // GDD-D158 (5): Stolen plans add this many points to this op's Crackdown meter at once (kr0 2026-11-21)
        public const int ExpungeCrack = 1000;          // GDD-D158 (6): Expunge records takes this many off this op's meter at once, never below 0
        public const int BazaarPercent = 75;           // GDD-D241 (kr0 2026-12-01): Night Bazaar weapons cost 75% of their garage price, rounded down (25% off; was 2 x)
        public const int BazaarNetPrice = 200;         // Supply and the third Netsight slot, each (GDD-D224: no longer stocked)
        public const int BazaarRepairPerScrap = 2;     // the stall repairs 1 scrap per 2 armour, Tithe or not
        public const int StallGoods = 1;               // GDD-D224 (kr0 2026-11-30): one weapon on the stall a visit (was 3)
        public const int MalfunctionOneIn = 3;         // GDD-D224: the Malfunction rule is cut with the Netsight goods; dormant (Malfunctions is always false)
        public const float MalfunctionArmor = 0.25f;   // dormant with it

        public const int TypeCount = 3;
        public const int ExposedTypes = 8;             // Police walker, Bulwark, Rooftop sniper, Riot Captain, Juggernaut, Riot drone, Tick drone, Warden (OpProgress.Exposed; one byte)
        public const int ExposedMaskAll = (1 << ExposedTypes) - 1;
        public const int GoodCount = 9;                // slice 3: the exotic goods, BazaarWeapons then Supply and the third slot
        public const int StallMaskAll = (1 << GoodCount) - 1;    // slice 3: OpProgress.StallBought, a bit per good bought at this stop (by good, so the stock never shifts after a buy)

        // Which stop types are built: all three, the Chapel (slice 1), the Defector (slice 2) and the Night Bazaar (slice 3). The draw reads this table, so a
        // save or code taken under one table reloads under another with its stops redrawn (a Chapel can come back as the Defector with its
        // StopDone bit already set). The slice that builds a type therefore bumps CampaignCode.Version (and CampaignSave.CurrentVersion if
        // disk saves are on): older codes are refused, no back-compat (kr0 2026-11-18; review 2026-11-20 item 6).
        static readonly bool[] built = ShippedTypes();
        static bool[] ShippedTypes() => new[] { true /*Chapel*/, true /*Bazaar: slice 3, code version 13*/, true /*Defector: slice 2, code version 12*/ };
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

        // ---- Meet the Defector (GDD-D153 (8), slice 2; GDD-D158): Expunge records or Stolen plans, pick one or walk on, paid from the bank

        // The eight State unit types the Stolen plans can expose, a bit each in OpProgress.Exposed and RulesProfile.WeakPoints. The order rides
        // the save and the code: never reorder. The Warden is offered only while the rules field it (Plans offer's wardenOn).
        public enum Unit : byte { Walker, Bulwark, Sniper, RiotCaptain, Juggernaut, Drone, Tick, Warden }
        static readonly string[] unitNames = { "Police walker", "Bulwark", "Rooftop sniper", "Riot Captain", "Juggernaut", "Riot drone", "Tick drone", "Warden" };
        public static string UnitName(int unit) => unit >= 0 && unit < unitNames.Length ? unitNames[unit] : "?";

        // A deal's price: its scale x the alert's scrap scale (LevelScale.Scrap), rounded half up. Expunge 48, 56, 64, 72 and Plans 72, 84, 96, 108 at
        // alerts 2 to 5 under the default profile.
        public static int WipePrice(RulesProfile rules, int alert) => DealPrice(WipeScale, rules, alert);
        public static int PlansPrice(RulesProfile rules, int alert) => DealPrice(PlansScale, rules, alert);
        static int DealPrice(int scale, RulesProfile rules, int alert) => (int)Math.Floor(scale * LevelScale.Scrap(rules ?? RulesProfile.Default, Math.Max(1, alert)) + 0.5f);

        // The Plans the Defector offers: up to PlansCards distinct unit types not yet exposed (the Warden only when wardenOn), fixed by the op
        // seed, the run and the step (a death or a quit shows the same ones). Empty when every offerable type is exposed. GDD-D233 brings
        // Stolen plans back beside Expunge records (GDD-D224 had cut them).
        public static int[] PlansOffer(int opSeed, int run, int step, int exposed, bool wardenOn)
        {
            var open = new List<int>(ExposedTypes);
            for (int u = 0; u < ExposedTypes; u++) if ((exposed >> u & 1) == 0 && (wardenOn || u != (int)Unit.Warden) && (Collection.BulwarksOn || u != (int)Unit.Bulwark)) open.Add(u);   // GDD-D190: no Plan for a Bulwark while it is off
            var rng = Stream(0xDEF3C7UL, opSeed, run, step, 0);
            var pick = new List<int>(PlansCards);
            while (pick.Count < PlansCards && open.Count > 0)
            {
                int i = rng.Range(0, open.Count);
                pick.Add(open[i]); open.RemoveAt(i);
            }
            return pick.ToArray();
        }

        // How many types the Plans can still expose in all: 8 with the Warden, 7 without; one fewer while Bulwarks are off (GDD-D190).
        public static int Offerable(bool wardenOn) => (wardenOn ? ExposedTypes : ExposedTypes - 1) - (Collection.BulwarksOn ? 0 : 1);

        // A mob's weak-point roll, 1 in PlansOneIn: a stateless hash of the raid seed and the mob's id with its own salt, so the draw never moves
        // the raid's Rng and the same raid rolls the same mobs.
        public static bool PlansRoll(int raidSeed, int enemyId) => Stream(0x91A25DUL, raidSeed, 0, 0, enemyId).Range(0, PlansOneIn) == 0;

        // ---- the Night Bazaar (GDD-D153 (7), slice 3; GDD-D224): the stall, StallGoods (one) weapon the pilot lacks, plus repair

        // The goods by index (the order rides OpProgress.StallBought: never reorder). 0..6 the weapons, at BazaarPercent of their garage price (rounded down);
        // 7 Supply and 8 the third Netsight slot, at BazaarNetPrice each.
        static readonly string[] bazaarWeapons = { "shotgun", "rail", "buster", "winch", "plasma", "mortar", "vent" };
        public static readonly IReadOnlyList<string> BazaarWeapons = Array.AsReadOnly(bazaarWeapons);   // read-only: its order rides the save (review 2026-11-20 S7)
        public const int SupplyGood = 7, Slot3Good = 8;
        public static bool IsNetGood(int good) => good == SupplyGood || good == Slot3Good;
        // The good's SalvageRules item code (a part, SupplyItem or Slot3Item), or NoItem.
        public static int GoodItem(int good) =>
            good >= 0 && good < BazaarWeapons.Count ? SalvageRules.PartItem(BazaarWeapons[good]) : good == SupplyGood ? SalvageRules.SupplyItem : good == Slot3Good ? SalvageRules.Slot3Item : SalvageRules.NoItem;
        public static string GoodName(int good) =>
            good >= 0 && good < BazaarWeapons.Count ? Parts.Get(BazaarWeapons[good]).Name : good == SupplyGood ? "Supply" : good == Slot3Good ? "Third Netsight slot" : "?";
        // GDD-D241: 33 (Shotgun) to 144 (Rail rifle) under the default PriceScale (was 88 to 384); 200 for a Netsight good.
        public static int GoodPrice(RulesProfile rules, int good) =>
            IsNetGood(good) ? BazaarNetPrice : good >= 0 && good < BazaarWeapons.Count ? GarageGoodPrice(rules, good) * BazaarPercent / 100 : 0;
        /// <summary>GDD-D241: the garage's price for a stall weapon (the card strikes it through beside the stall's); 0 for a Netsight good.</summary>
        public static int GarageGoodPrice(RulesProfile rules, int good) =>
            good >= 0 && good < BazaarWeapons.Count ? Parts.Price(Parts.Get(BazaarWeapons[good]), rules ?? RulesProfile.Default) : 0;

        // The stall's goods this visit (good indexes, up to StallGoods): every weapon in an order shuffled by the op seed, the run and the step
        // (GDD-D224: Supply and the third slot are never stocked; the shuffle still runs over all nine so a weapon's place never moves), keeping the ones the pilot lacks (SalvageRules.Pool) or bought here (bought, OpProgress.StallBought). A good bought here stays on its
        // card, so the stock never shifts after a buy, and a death or a quit shows the same stall.
        public static int[] StallStock(CampaignSave save, int opSeed, int run, int step, int bought)
        {
            ulong pool = SalvageRules.Pool(save);
            var order = new int[GoodCount];
            for (int i = 0; i < GoodCount; i++) order[i] = i;
            var rng = Stream(0xBA2AA2UL, opSeed, run, step, 0);
            for (int i = GoodCount - 1; i > 0; i--) { int j = rng.Range(0, i + 1); int t = order[i]; order[i] = order[j]; order[j] = t; }
            var l = new List<int>(StallGoods);
            foreach (int g in order)
            {
                if (l.Count >= StallGoods) break;
                if (IsNetGood(g)) continue;
                if ((bought >> g & 1) != 0 || SalvageRules.InPool(pool, GoodItem(g))) l.Add(g);
            }
            return l.ToArray();
        }

        // GDD-D224: the Malfunction rule is cut (it only ever touched the Netsight goods, which the stall no longer stocks): never.
        public static bool Malfunctions(int opSeed, int run, int step, int good) => false;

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
