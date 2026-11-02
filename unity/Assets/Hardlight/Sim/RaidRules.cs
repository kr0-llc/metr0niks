using System;
using Metr0niks.Core;

namespace Hardlight.Sim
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
        public static string Desc(Contract c) => c == Contract.BringItDown ? $"Drop {RulesProfile.Default.ContractSpans} deck spans" : c == Contract.FullCombo ? $"Reach a x{RulesProfile.Default.ComboMax} combo" : $"Break {RulesProfile.Default.ContractChunks} chunks";
        public static int Goal(Contract c) => c == Contract.BringItDown ? RulesProfile.Default.ContractSpans : c == Contract.FullCombo ? RulesProfile.Default.ComboMax : RulesProfile.Default.ContractChunks;
        public static string Name(Condition c) => c == Condition.Reinforced ? "Reinforced" : c == Condition.HeatWave ? "Heat wave" : "Scrap storm";
        public static string Desc(Condition c) => c == Condition.Reinforced ? "Chunks hold longer; collapse scrap doubles"
            : c == Condition.HeatWave ? "Heat drains 30% slower; the ATB fills 15% faster" : "Scrap +30%; one more drone a wave";
        public static string Desc(Twist t) => t == Twist.DeeperInsertion ? "You drop in one band further on"
            : t == Twist.Wave5Elsewhere ? "Wave 5 lands on the deck" : "An Elite walker joins wave 4";
    }

    // Level scaling by role (M2 plan GF-2): every knob in HlTune.
    public static class LevelScale
    {
        public static float WalkerCount(int l) => 1 + RulesProfile.Default.LvWalkerCount * (l - 1);
        public static float DroneCount(int l) => 1 + RulesProfile.Default.LvDroneCount * (l - 1);
        public static float WalkerHp(int l) => 1 + RulesProfile.Default.LvWalkerHp * (l - 1);
        public static float DroneHp(int l) => 1 + RulesProfile.Default.LvDroneHp * (l - 1);
        public static float Dmg(int l) => 1 + RulesProfile.Default.LvDmg * (l - 1);
        public static float Scrap(int l) => 1 + RulesProfile.Default.LvScrap * (l - 1);
    }
}
