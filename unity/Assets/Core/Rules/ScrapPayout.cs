using System;

namespace Metr0niks.Core
{
    // What a kill pays (kr0 2026-11-02: a normal kill pays half; only a Perfect heavy kill pays in full). Operations run
    // in this order so a moved rule keeps its float result.
    public static class ScrapPayout
    {
        public struct Kill
        {
            public int Rolled;               // the cubes rolled from the enemy's range
            public bool PerfectHeavy;        // killed by a Perfect heavy
            public float EliteMul;           // 1 for a normal enemy
            public int Level;
            public bool ScrapStorm, Overtime, CollapseKill;
            public bool Trickle;             // GDD-D101: dropped by the approach or charge trickle
            public int Combo;                // the credited player's combo
        }

        public static int Cubes(RulesProfile rules, in Kill k)
        {
            float mul = 1;
            if (k.PerfectHeavy) mul *= rules.PerfectKillScrap; else mul *= rules.NormalKillScrap;
            mul *= k.EliteMul;
            mul *= LevelScale.Scrap(rules, k.Level);
            if (k.ScrapStorm) mul *= rules.ScrapStormMul;
            if (k.Overtime) mul *= rules.OvertimeScrap;
            if (k.Trickle) mul *= rules.TrickleScrap;
            float pct = Combo.ScrapBonus(rules, k.Combo);
            if (k.CollapseKill) pct += rules.CollapseKillBonus;
            return (int)Math.Round(k.Rolled * mul * (1 + pct));
        }
    }
}
