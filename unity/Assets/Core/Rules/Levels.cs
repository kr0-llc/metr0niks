using System;

namespace Metr0niks.Core
{
    // None (appended, GDD-D215, kr0 2026-11-30: MissionMods.ConditionsOn): no sector condition.
    public enum Condition : byte { Reinforced, HeatWave, ScrapStorm, None }
    // None (GDD-D185 (2), appended: the byte rides the Setup wire and the hash): a Convoy or a Sabotage draws no twist.
    public enum Twist : byte { DeeperInsertion, Wave5Elsewhere, Wave4Elite, None }

    // The climb's (dev only) draw; op missions draw through MissionMods (GDD-D185). One level's condition and twist, drawn from the climb seed on
    // its own RNG, never the same condition two levels running (M2 plan). Contracts are gone (GDD-D236).
    public sealed class LevelPlan
    {
        public int Level; public Condition Condition; public Twist Twist;

        public static LevelPlan For(int climbSeed, int level)
        {
            var rng = new SplitMix(climbSeed * 92821 + 7);
            LevelPlan prev = null, p = null;
            for (int l = 1; l <= Math.Max(1, level); l++)
            {
                p = new LevelPlan { Level = l };
                do p.Condition = (Condition)rng.Range(0, 3); while (prev != null && p.Condition == prev.Condition);
                p.Twist = (Twist)rng.Range(0, 3);
                prev = p;
            }
            // GDD-D215 (kr0 2026-11-30): no condition and no twist for now.
            if (p != null) { if (!MissionMods.ConditionsOn) p.Condition = Condition.None; if (!MissionMods.TwistsOn) p.Twist = Twist.None; }
            return p;
        }

        public static string Name(Condition c) => c == Condition.None ? "" : c == Condition.Reinforced ? "Reinforced" : c == Condition.HeatWave ? "Heat wave" : "Scrap storm";
        public static string Desc(Condition c) => c == Condition.None ? "" : c == Condition.Reinforced ? "Chunks hold longer; collapse scrap doubles"
            : c == Condition.HeatWave ? "Heat drains 30% slower; the ATB fills 15% faster" : "Scrap +30%; one more drone a wave";
        /// GDD-D185 (2): on a Convoy or a Sabotage (no waves) Scrap storm is only its scrap, and says so.
        public static string Desc(Condition c, bool waves) => !waves && c == Condition.ScrapStorm ? "Scrap drops +30%" : Desc(c);
        public static string Desc(Twist t) => t == Twist.None ? "" : t == Twist.DeeperInsertion ? "You drop in one band further on"
            : t == Twist.Wave5Elsewhere ? "Wave 4 lands in another band" : "An Elite walker joins wave 4";
    }

    // Level scaling by role (M2 plan GF-2): every knob in RulesProfile.
    public static class LevelScale
    {
        public static float WalkerCount(RulesProfile rules, int l) => 1 + rules.LvWalkerCount * (l - 1);
        public static float DroneCount(RulesProfile rules, int l) => 1 + rules.LvDroneCount * (l - 1);
        public static float WalkerHp(RulesProfile rules, int l) => 1 + rules.LvWalkerHp * (l - 1);
        public static float DroneHp(RulesProfile rules, int l) => 1 + rules.LvDroneHp * (l - 1);
        public static float Dmg(RulesProfile rules, int l) => 1 + rules.LvDmg * (l - 1);
        public static float Scrap(RulesProfile rules, int l) => 1 + rules.LvScrap * (l - 1);
    }
}
