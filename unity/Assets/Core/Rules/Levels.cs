using System;

namespace Metr0niks.Core
{
    public enum Contract : byte { BringItDown, FullCombo, WreckingCrew }
    public enum Condition : byte { Reinforced, HeatWave, ScrapStorm }
    public enum Twist : byte { DeeperInsertion, Wave5Elsewhere, Wave4Elite }

    // One level's contract, condition and twist, drawn from the climb seed on its own RNG, never the same contract or
    // condition two levels running (M2 plan).
    public sealed class LevelPlan
    {
        public int Level; public Contract Contract; public Condition Condition; public Twist Twist;

        public static LevelPlan For(int climbSeed, int level)
        {
            var rng = new SplitMix(climbSeed * 92821 + 7);
            LevelPlan prev = null, p = null;
            for (int l = 1; l <= Math.Max(1, level); l++)
            {
                p = new LevelPlan { Level = l };
                do p.Contract = (Contract)rng.Range(0, 3); while (prev != null && p.Contract == prev.Contract);
                do p.Condition = (Condition)rng.Range(0, 3); while (prev != null && p.Condition == prev.Condition);
                p.Twist = (Twist)rng.Range(0, 3);
                prev = p;
            }
            return p;
        }

        public static string Name(Contract c) => c == Contract.BringItDown ? "Bring it down" : c == Contract.FullCombo ? "Full combo" : "Wrecking crew";
        public static string Desc(RulesProfile rules, Contract c) => c == Contract.BringItDown ? $"Drop {rules.ContractSpans} deck spans" : c == Contract.FullCombo ? $"Reach a x{rules.ComboMax} combo" : $"Break {rules.ContractChunks} chunks";
        public static int Goal(RulesProfile rules, Contract c) => c == Contract.BringItDown ? rules.ContractSpans : c == Contract.FullCombo ? rules.ComboMax : rules.ContractChunks;
        public static string Name(Condition c) => c == Condition.Reinforced ? "Reinforced" : c == Condition.HeatWave ? "Heat wave" : "Scrap storm";
        public static string Desc(Condition c) => c == Condition.Reinforced ? "Chunks hold longer; collapse scrap doubles"
            : c == Condition.HeatWave ? "Heat drains 30% slower; the ATB fills 15% faster" : "Scrap +30%; one more drone a wave";
        public static string Desc(Twist t) => t == Twist.DeeperInsertion ? "You drop in one band further on"
            : t == Twist.Wave5Elsewhere ? "Wave 5 lands on the deck" : "An Elite walker joins wave 4";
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
