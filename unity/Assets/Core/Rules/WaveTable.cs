using System;

namespace Metr0niks.Core
{
    // The wave table at a level (M2 GF-2, GDD T.waves): walkers +35% and drones +15% a level (drones capped), a Scrap storm
    // one more drone, the Wave4Elite twist one more Elite. There is no wave after the last (GDD-D102: Overtime removed).
    public static class WaveTable
    {
        // GDD-D244: swarm (a Liberation wave or a splice response under the Swarm vow) multiplies the drone and tick counts by rules.SwarmMul after
        // their caps, so a swarm unit counts 1 / SwarmMul toward DroneCap and TickCap. The boss stage passes false.
        public static void Counts(RulesProfile rules, int wave, int level, LevelPlan plan, out int drones, out int walkers, out int elites) =>
            Counts(rules, wave, level, plan, false, out drones, out walkers, out elites);

        public static void Counts(RulesProfile rules, int wave, int level, LevelPlan plan, bool swarm, out int drones, out int walkers, out int elites)
        {
            var w = rules.Waves[wave - 1];
            walkers = (int)Math.Round(w[1] * LevelScale.WalkerCount(rules, level));
            if (wave == 1 && level > rules.Wave1WalkerMaxLevel) walkers = 0;   // GDD-D138: the wave-1 walker is a level 1 and 2 opener only
            drones = (int)Math.Round(w[0] * LevelScale.DroneCount(rules, level)) + (plan != null && plan.Condition == Condition.ScrapStorm ? 1 : 0);
            drones = Math.Min(rules.DroneCap, drones) * (swarm ? Math.Max(1, rules.SwarmMul) : 1);
            elites = w[2] + (plan != null && plan.Twist == Twist.Wave4Elite && wave == 4 ? 1 : 0);
        }

        // The roster beyond Counts (GDD-D66): rooftop snipers, tick drones and Bulwarks of a wave at a level. 
        // Snipers and Bulwarks follow the walker count, ticks the drone count up to TickCap. A missing row counts as empty.
        public static void Roster(RulesProfile rules, int wave, int level, out int snipers, out int ticks, out int bulwarks) =>
            Roster(rules, wave, level, false, out snipers, out ticks, out bulwarks);

        public static void Roster(RulesProfile rules, int wave, int level, bool swarm, out int snipers, out int ticks, out int bulwarks)
        {
            int i = wave - 1;
            var r = i >= 0 && i < rules.Roster.Length ? rules.Roster[i] : new[] { 0, 0, 0 };
            snipers = (int)Math.Round(r[0] * LevelScale.WalkerCount(rules, level));
            bulwarks = (int)Math.Round(r[2] * LevelScale.WalkerCount(rules, level));
            ticks = Math.Min(rules.TickCap, (int)Math.Round(r[1] * LevelScale.DroneCount(rules, level))) * (swarm ? Math.Max(1, rules.SwarmMul) : 1);
        }

        /// <summary>GDD-D242: the first wave whose roster holds ticks (2 on the shared table, 3 in a Liberation); it opens with its tick pack, so
        /// Spooky J's dash-off line rides on the first ticks the pilot meets. 0 when no row has ticks.</summary>
        public static int FirstTickWave(RulesProfile rules)
        {
            for (int i = 0; i < rules.Roster.Length; i++) if (rules.Roster[i].Length > 1 && rules.Roster[i][1] > 0) return i + 1;
            return 0;
        }

        // True when this wave at this level holds a boss in place of an Elite .
        public static bool HasBoss(RulesProfile rules, int wave, int level) => BossOf(rules, wave, level, out _);

        // GDD-D133's switch: the first row for this wave at this level and its kind (the third column; a row without it is a Juggernaut).
        public static bool BossOf(RulesProfile rules, int wave, int level, out BossKind kind)
        {
            foreach (var b in rules.Bosses)
                if (b[0] == wave && level >= b[1]) { kind = b.Length > 2 ? (BossKind)b[2] : BossKind.Juggernaut; return true; }
            kind = BossKind.Juggernaut;
            return false;
        }

        /// <summary>The boss this wave holds at this level (Juggernaut when it holds none: ask HasBoss first).</summary>
        public static BossKind BossKindOf(RulesProfile rules, int wave, int level) { BossOf(rules, wave, level, out var k); return k; }

        /// <summary>GDD-D133: the switch is on when any boss row holds the Warden (RulesProfile.WardenUplink). Off, the Juggernaut is the Uplink boss and wave 3 holds the Elite.</summary>
        public static bool WardenSwitch(RulesProfile rules)
        {
            foreach (var b in rules.Bosses) if (b.Length > 2 && b[2] == (int)BossKind.Warden) return true;
            return false;
        }

        /// <summary>GDD-D134: with the switch on, a Juggernaut in any wave before the last (the Uplink's) lands on the overpass deck and smashes the road.</summary>
        public static bool DeckJuggernaut(RulesProfile rules, int wave, int level) =>
            WardenSwitch(rules) && wave < rules.Waves.Length && BossOf(rules, wave, level, out var k) && k == BossKind.Juggernaut;
    }
}
