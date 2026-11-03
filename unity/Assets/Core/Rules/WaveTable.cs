using System;

namespace Metr0niks.Core
{
    // The wave table at a level (M2 GF-2, GDD T.waves): walkers +35% and drones +15% a level (drones capped), a Scrap storm
    // one more drone, the Wave4Elite twist one more Elite. The wave after the last is Overtime: wave 4 plus one walker, no Elite.
    public static class WaveTable
    {
        public static bool IsOvertime(RulesProfile rules, int wave) => wave > rules.Waves.Length;

        public static void Counts(RulesProfile rules, int wave, int level, LevelPlan plan, out int drones, out int walkers, out int elites)
        {
            bool ot = IsOvertime(rules, wave);
            var w = rules.Waves[ot ? 3 : wave - 1];
            walkers = (int)Math.Round(w[1] * LevelScale.WalkerCount(rules, level));
            drones = (int)Math.Round(w[0] * LevelScale.DroneCount(rules, level)) + (plan != null && plan.Condition == Condition.ScrapStorm ? 1 : 0);
            drones = Math.Min(rules.DroneCap, drones);
            elites = w[2] + (plan != null && plan.Twist == Twist.Wave4Elite && wave == 4 ? 1 : 0);
            if (ot) { walkers += 1; elites = 0; }
        }

        // The roster beyond Counts (GDD-D66): rooftop snipers, tick drones and Bulwarks of a wave at a level. Overtime uses wave 4's row.
        // Snipers and Bulwarks follow the walker count, ticks the drone count up to TickCap. A missing row counts as empty.
        public static void Roster(RulesProfile rules, int wave, int level, out int snipers, out int ticks, out int bulwarks)
        {
            int i = IsOvertime(rules, wave) ? 3 : wave - 1;
            var r = i >= 0 && i < rules.Roster.Length ? rules.Roster[i] : new[] { 0, 0, 0 };
            snipers = (int)Math.Round(r[0] * LevelScale.WalkerCount(rules, level));
            bulwarks = (int)Math.Round(r[2] * LevelScale.WalkerCount(rules, level));
            ticks = Math.Min(rules.TickCap, (int)Math.Round(r[1] * LevelScale.DroneCount(rules, level)));
        }

        // True when this wave at this level holds a boss in place of an Elite (never in Overtime).
        public static bool HasBoss(RulesProfile rules, int wave, int level)
        {
            if (IsOvertime(rules, wave)) return false;
            foreach (var b in rules.Bosses) if (b[0] == wave && level >= b[1]) return true;
            return false;
        }
    }
}
