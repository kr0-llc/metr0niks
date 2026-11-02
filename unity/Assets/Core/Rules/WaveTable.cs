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
    }
}
