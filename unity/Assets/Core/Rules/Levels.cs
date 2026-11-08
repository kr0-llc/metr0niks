using System;
using System.Collections.Generic;

namespace Metr0niks.Core
{
    // Appended only: ids are on the wire (RaidSetup) and in the raid hash, never renumber.
    public enum Contract : byte { BringItDown, FullCombo, WreckingCrew, Crush, Eviction, CleanSweep, Untouchable, CloseShave, Blitz, RepoMan }
    public enum Condition : byte { Reinforced, HeatWave, ScrapStorm }
    public enum Twist : byte { DeeperInsertion, Wave5Elsewhere, Wave4Elite }

    // One level's contract, condition and twist, drawn from the climb seed on its own RNG (M2 plan). A contract the level can't
    // satisfy is never drawn (GDD Contracts): the caller may pass its own feasibility test, else Feasible reads the rules (Core stays
    // engine-free). With five or more drawable, no two levels of a climb share a contract (GDD); with fewer, never the same twice
    // running. Never the same condition two levels running.
    public sealed class LevelPlan
    {
        public int Level; public Contract Contract; public Condition Condition; public Twist Twist;

        // The GDD's ten, in the GDD's table order (the draw order)
        public static readonly Contract[] All = { Contract.Crush, Contract.BringItDown, Contract.Eviction, Contract.FullCombo, Contract.CleanSweep,
            Contract.Untouchable, Contract.CloseShave, Contract.Blitz, Contract.WreckingCrew, Contract.RepoMan };
        public const int NoRepeatFrom = 5;

        // Whether `c` can be done at `level` under these rules: Eviction needs a rooftop sniper in that level's waves; Crush and Bring it
        // down need overpass spans (Hardlight's one district always has them); Clean sweep would not be drawn under Cold front (not built).
        public static bool Feasible(RulesProfile rules, int level, Contract c)
        {
            if (c != Contract.Eviction) return true;
            for (int w = 1; w <= rules.Waves.Length; w++) { WaveTable.Roster(rules, w, level, out int snipers, out _, out _); if (snipers > 0) return true; }
            return false;
        }

        public static LevelPlan For(int climbSeed, int level, Func<int, Contract, bool> can = null)
        {
            if (can == null) can = (lv, c) => Feasible(RulesProfile.Default, lv, c);
            var rng = new SplitMix(climbSeed * 92821 + 7);
            var cands = new List<Contract>(); var used = new List<Contract>();
            LevelPlan prev = null, p = null;
            for (int l = 1; l <= Math.Max(1, level); l++)
            {
                p = new LevelPlan { Level = l };
                int drawable = 0; foreach (var c in All) if (can(l, c)) drawable++;
                cands.Clear();
                foreach (var c in All)
                    if (can(l, c) && (drawable >= NoRepeatFrom ? !used.Contains(c) : prev == null || c != prev.Contract)) cands.Add(c);
                if (cands.Count == 0) foreach (var c in All) if (can(l, c) && (prev == null || c != prev.Contract)) cands.Add(c);
                if (cands.Count == 0) foreach (var c in All) if (can(l, c)) cands.Add(c);
                p.Contract = cands.Count > 0 ? cands[rng.Range(0, cands.Count)] : Contract.FullCombo;
                used.Add(p.Contract);
                do p.Condition = (Condition)rng.Range(0, 3); while (prev != null && p.Condition == prev.Condition);
                p.Twist = (Twist)rng.Range(0, 3);
                prev = p;
            }
            return p;
        }

        public static string Name(Contract c)
        {
            switch (c)
            {
                case Contract.BringItDown: return "Bring it down";
                case Contract.FullCombo: return "Full combo";
                case Contract.WreckingCrew: return "Wrecking crew";
                case Contract.Crush: return "Crush";
                case Contract.Eviction: return "Eviction";
                case Contract.CleanSweep: return "Clean sweep";
                case Contract.Untouchable: return "Untouchable";
                case Contract.CloseShave: return "Close shave";
                case Contract.Blitz: return "Blitz";
                default: return "Repo man";
            }
        }

        // What to do and how, in plain words (one read is enough).
        public static string Desc(RulesProfile rules, Contract c)
        {
            switch (c)
            {
                case Contract.BringItDown: return $"Drop {rules.ContractSpans} overpass spans: break the pillars under one.";
                case Contract.FullCombo: return $"Reach a x{rules.ComboMax} combo: Perfect heavies in a row. A Miss resets it.";
                case Contract.WreckingCrew: return $"Destroy {rules.ContractBlocks} blocks: break buildings down. One chunk is about 500.";
                case Contract.Crush: return $"Kill {rules.ContractCrush} enemies with one collapse: bring a span or a building down on a crowd.";
                case Contract.Eviction: return $"Knock the rooftop sniper off its perch {rules.ContractEvictions} times: break the roof under it.";
                case Contract.CleanSweep: return $"Take every pod that drops, at least {rules.ContractPods}. One grabbed by an enemy or left at the prompt fails it.";
                case Contract.Untouchable: return $"Clear wave 3 losing less than {Pct(rules.ContractUntouchable)}% of your max armour.";
                case Contract.CloseShave: return $"Extract with less than {Pct(rules.ContractCloseShave)}% of your max armour left.";
                case Contract.Blitz: return $"Clear waves 1 and 2 within {rules.ContractBlitz:0} s of wave 1 starting.";
                default: return $"Kill {rules.ContractRepo} enemies that grabbed a pod before you did.";
            }
        }

        static int Pct(float share) => (int)Math.Round(share * 100);

        public static int Goal(RulesProfile rules, Contract c)
        {
            switch (c)
            {
                case Contract.BringItDown: return rules.ContractSpans;
                case Contract.FullCombo: return rules.ComboMax;
                case Contract.WreckingCrew: return rules.ContractBlocks;
                case Contract.Crush: return rules.ContractCrush;
                case Contract.Eviction: return rules.ContractEvictions;
                case Contract.CleanSweep: return rules.ContractPods;
                case Contract.Untouchable: return Pct(rules.ContractUntouchable);
                case Contract.CloseShave: return Pct(rules.ContractCloseShave);
                case Contract.Blitz: return (int)Math.Round(rules.ContractBlitz);
                default: return rules.ContractRepo;
            }
        }

        // Done the moment progress reaches the goal (the others are decided at a wave clear or at extract).
        public static bool Counts(Contract c) => c != Contract.CleanSweep && c != Contract.Untouchable && c != Contract.CloseShave && c != Contract.Blitz;

        // "Bring it down: 1 of 2 spans" (the report's and the pause's line).
        public static string Progress(Contract c, int progress, int goal)
        {
            switch (c)
            {
                case Contract.BringItDown: return $"{Name(c)}: {progress} of {goal} spans";
                case Contract.FullCombo: return $"{Name(c)}: best x{Math.Max(1, progress)} of x{goal}";
                case Contract.WreckingCrew: return $"{Name(c)}: {progress} of {goal} blocks";
                case Contract.Crush: return $"{Name(c)}: best {progress} of {goal} in one collapse";
                case Contract.Eviction: return $"{Name(c)}: {progress} of {goal} knocked off";
                case Contract.CleanSweep: return $"{Name(c)}: {progress} of {goal} pods taken";
                case Contract.Untouchable: return $"{Name(c)}: lost {progress}% in wave 3, under {goal}% to pass";
                case Contract.CloseShave: return $"{Name(c)}: armour at {progress}%, under {goal}% at extract";
                case Contract.Blitz: return $"{Name(c)}: {progress} s of {goal} s";
                default: return $"{Name(c)}: {progress} of {goal} pod thieves";
            }
        }

        // The pay, rounded half up: 15, 17, 18, 20, 21 for levels 1 to 5 at the GDD's numbers.
        public static int Pay(RulesProfile rules, int level) =>
            (int)Math.Round(rules.ContractPay * (1 + rules.ContractPayStep * (Math.Max(1, level) - 1)), MidpointRounding.AwayFromZero);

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
