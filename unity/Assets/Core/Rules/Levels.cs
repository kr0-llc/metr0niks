using System;
using System.Collections.Generic;

namespace Metr0niks.Core
{
    public enum Contract : byte { BringItDown, FullCombo, WreckingCrew }
    // None (appended, GDD-D215, kr0 2026-11-30: MissionMods.ConditionsOn): no sector condition.
    public enum Condition : byte { Reinforced, HeatWave, ScrapStorm, None }
    // None (GDD-D185 (2), appended: the byte rides the Setup wire and the hash): a Convoy or a Sabotage draws no twist.
    public enum Twist : byte { DeeperInsertion, Wave5Elsewhere, Wave4Elite, None }

    // The climb's (dev only) draw; op missions draw through MissionMods (GDD-D185). One level's contract, condition and twist, drawn from the climb seed on its own RNG, never the same contract or
    // condition two levels running (M2 plan). A contract the level can't satisfy is never drawn (GDD Contracts): the caller may
    // pass its own feasibility test, else Feasible reads the rules (Core stays engine-free).
    public sealed class LevelPlan
    {
        public int Level; public Contract Contract; public Condition Condition; public Twist Twist;

        public static readonly Contract[] All = { Contract.BringItDown, Contract.FullCombo, Contract.WreckingCrew };

        // Whether `c` can be done at `level` under these rules: Bring it down needs overpass spans (a build passes whether its district has
        // any; the default assumes it does, as Hardlight's one district has).
        public static bool Feasible(RulesProfile rules, int level, Contract c, bool hasSpans = true) => c != Contract.BringItDown || hasSpans;

        public static LevelPlan For(int climbSeed, int level, Func<int, Contract, bool> can = null)
        {
            if (can == null) can = (lv, c) => Feasible(RulesProfile.Default, lv, c);
            var rng = new SplitMix(climbSeed * 92821 + 7);
            var cands = new List<Contract>();
            LevelPlan prev = null, p = null;
            for (int l = 1; l <= Math.Max(1, level); l++)
            {
                p = new LevelPlan { Level = l };
                cands.Clear();
                foreach (var c in All) if (can(l, c) && (prev == null || c != prev.Contract)) cands.Add(c);
                if (cands.Count == 0) foreach (var c in All) if (can(l, c)) cands.Add(c);
                p.Contract = cands.Count > 0 ? cands[rng.Range(0, cands.Count)] : Contract.FullCombo;
                do p.Condition = (Condition)rng.Range(0, 3); while (prev != null && p.Condition == prev.Condition);
                p.Twist = (Twist)rng.Range(0, 3);
                prev = p;
            }
            // GDD-D215 (kr0 2026-11-30): no condition and no twist for now. The draws above still run, so the contract stays the one it was.
            if (p != null) { if (!MissionMods.ConditionsOn) p.Condition = Condition.None; if (!MissionMods.TwistsOn) p.Twist = Twist.None; }
            return p;
        }

        public static string Name(Contract c) => c == Contract.BringItDown ? "Bring it down" : c == Contract.FullCombo ? "Full combo" : "Wrecking crew";

        // What to do and how, in plain words (one read is enough).
        public static string Desc(RulesProfile rules, Contract c)
        {
            switch (c)
            {
                case Contract.BringItDown: return $"Drop {rules.ContractSpans} overpass spans: break the pillars under one.";
                case Contract.FullCombo: return $"Reach a x{rules.ComboMax} combo: each Perfect heavy adds one; a Miss resets it.";
                default: return $"Destroy {rules.ContractBlocks} blocks: shoot buildings and pillars apart.";
            }
        }

        public static int Goal(RulesProfile rules, Contract c) => c == Contract.BringItDown ? rules.ContractSpans : c == Contract.FullCombo ? rules.ComboMax : rules.ContractBlocks;

        // "Bring it down: 1 of 2 spans" (the report's and the pause's line).
        public static string Progress(Contract c, int progress, int goal)
        {
            switch (c)
            {
                case Contract.BringItDown: return $"{Name(c)}: {progress} of {goal} spans";
                case Contract.FullCombo: return $"{Name(c)}: best x{Math.Max(1, progress)} of x{goal}";
                default: return $"{Name(c)}: {progress} of {goal} blocks";
            }
        }

        // The pay, rounded half up in whole numbers: 15, 17, 18, 20, 21 for levels 1 to 5 at the GDD's numbers (pay x (100 + step% x (level - 1)) / 100).
        public static int Pay(RulesProfile rules, int level)
        {
            int pay = (int)Math.Round(rules.ContractPay), step = (int)Math.Round(rules.ContractPayStep * 100);
            return (pay * (100 + step * (Math.Max(1, level) - 1)) + 50) / 100;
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
