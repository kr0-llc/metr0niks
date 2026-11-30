using System;
using System.Collections.Generic;

namespace Metr0niks.Core
{
    /// What a mission's district gives its modifiers to work with (GDD-D185 (2)): the overpass spans it can drop, whether an overpass deck
    /// stands in band 3 for Wave 4 elsewhere, and whether the Foundry Belt's furnace draft already runs (Heat wave would add nothing). Core
    /// cannot build a district: Hardlight measures it (OpFlow.Facts); MissionMods.DefaultFacts reads the op table alone.
    public struct MissionFacts
    {
        public int Spans;
        public bool Deck;
        public bool FurnaceDraft;
    }

    /// The next mission of an op as the city map reads it (GDD-D185 (6)): its op, route step, kind, alert and three modifiers.
    public struct MissionPreview
    {
        public int OpId, Step, Alert;
        public StepKind Kind;
        public LevelPlan Plan;
    }

    // GDD-D185 (Proposed, kr0 2026-11-23: "determined at random not by dao"): each op mission draws a contract, a sector condition and a twist
    // on its own stream, from pools filtered by the mission's kind and district so nothing drawn does nothing; a mission never repeats the
    // contract or the condition of the mission before it in the same run; a new run draws anew. Engine-free and deterministic. The stream is
    // keyed by the op seed, the run, the attempt and the step (never the raid seed's Rng), so the raid seed, enemy and pod placement, stops and
    // every golden pin stay put. LevelPlan.For stays the climb's draw (dev only, GDD-D185 (7)).
    public static class MissionMods
    {
        // The built modifiers (the plan's Pool table); design-only rows join once built (slice F). Order is the draw's: never reorder.
        public static readonly Contract[] Contracts = { Contract.BringItDown, Contract.FullCombo, Contract.WreckingCrew };
        public static readonly Condition[] Conditions = { Condition.Reinforced, Condition.HeatWave, Condition.ScrapStorm };
        public static readonly Twist[] Twists = { Twist.DeeperInsertion, Twist.Wave5Elsewhere, Twist.Wave4Elite };

        const ulong Salt = 0x4D4F4453UL;   // "MODS"

        /// GDD-D215 (kr0 2026-11-30): "lets just get rid of twists and conditions everywhere for now". Every mission (op, Sweep, climb, dev, co-op room)
        /// carries Condition.None and Twist.None; the draws still run underneath, so every contract stays the one it was. Flip to bring them back.
        public static readonly bool ConditionsOn = false, TwistsOn = false;

        /// The switches applied to a drawn plan (the contract is never touched).
        public static LevelPlan Off(LevelPlan p)
        {
            if (p == null) return null;
            if (!ConditionsOn) p.Condition = Condition.None;
            if (!TwistsOn) p.Twist = Twist.None;
            return p;
        }

        // ---- the pools (GDD-D185 (2))

        /// Bring it down only where the district has enough overpass spans to finish it; Full combo and Wrecking crew on every kind.
        public static bool Fits(Contract c, StepKind kind, MissionFacts f, RulesProfile rules = null) =>
            c != Contract.BringItDown || f.Spans >= Math.Max(2, (rules ?? RulesProfile.Default).ContractSpans);

        /// Reinforced and Scrap storm on every kind; Heat wave never where the furnace draft already gives the same.
        public static bool Fits(Condition c, StepKind kind, MissionFacts f) => c != Condition.HeatWave || !f.FurnaceDraft;

        /// The twists only on an Uplink raid. GDD-D209 (5): an Uplink raid has no counted waves, so only Deeper insertion fits it; Wave 4 elsewhere
        /// went to the backlog and Elite on wave 4 to Liberation (its pool joins with Liberation's step kind, slice S3). A Liberation (op 1's First Light, GDD-D210) draws none (GF-6: the first mission teaches the plain rules).
        public static bool Fits(Twist t, StepKind kind, MissionFacts f) => kind == StepKind.Uplink && t == Twist.DeeperInsertion;

        /// A Convoy or a Sabotage has no waves: Scrap storm there is only its scrap (GDD-D185 (2)). The splash and the Esc menu read this.
        public static bool HasWaves(StepKind kind) => kind == StepKind.Uplink || kind == StepKind.Liberation;   // GDD-D208: a Liberation is five waves

        /// The facts the op table alone gives (no district built): spans and a deck as the Undercity has them, the furnace draft where the op's
        /// rule is the draft and the mission is not a Convoy (RaidSpec.FurnaceDraftOn). Hardlight passes measured facts instead (OpFlow.Facts).
        public static MissionFacts DefaultFacts(DistrictId d, StepKind kind, int alert)
        {
            OpDef op = null; foreach (var o in Ops.All) if (o.District == d) { op = o; break; }
            return new MissionFacts { Spans = 99, Deck = true, FurnaceDraft = op != null && op.Rule == DistrictRule.FurnaceDraft && kind != StepKind.Convoy };
        }

        // ---- the roll

        /// One mission's draw on its own stream: (op seed, run, attempt, step). prev is the mission before it in this run (null for the first):
        /// its contract and condition are left out when the pool leaves another. alert sets the plan's level (the contract's pay). The switches
        /// (ConditionsOn, TwistsOn) apply to what it returns.
        public static LevelPlan Roll(int opSeed, int run, int attempt, int step, StepKind kind, int alert, MissionFacts f, LevelPlan prev, RulesProfile rules = null) =>
            Off(Draw(opSeed, run, attempt, step, kind, alert, f, prev, rules));

        // The draw before the switches: the chain in ForStep runs on it, so a mission's prev is the plan it would have drawn.
        static LevelPlan Draw(int opSeed, int run, int attempt, int step, StepKind kind, int alert, MissionFacts f, LevelPlan prev, RulesProfile rules)
        {
            rules = rules ?? RulesProfile.Default;
            var rng = Stream(opSeed, run, attempt, step);
            var p = new LevelPlan { Level = Math.Max(1, Math.Min(rules.MaxLevel, alert)) };
            var cs = new List<Contract>(Contracts.Length);
            foreach (var c in Contracts) if (Fits(c, kind, f, rules) && (prev == null || c != prev.Contract)) cs.Add(c);
            if (cs.Count == 0) foreach (var c in Contracts) if (Fits(c, kind, f, rules)) cs.Add(c);
            p.Contract = cs.Count > 0 ? cs[rng.Range(0, cs.Count)] : Contract.FullCombo;
            var ds = new List<Condition>(Conditions.Length);
            foreach (var d in Conditions) if (Fits(d, kind, f) && (prev == null || d != prev.Condition)) ds.Add(d);
            if (ds.Count == 0) foreach (var d in Conditions) if (Fits(d, kind, f)) ds.Add(d);
            p.Condition = ds.Count > 0 ? ds[rng.Range(0, ds.Count)] : Condition.Reinforced;
            var ts = new List<Twist>(Twists.Length);
            foreach (var t in Twists) if (Fits(t, kind, f)) ts.Add(t);
            p.Twist = ts.Count > 0 ? ts[rng.Range(0, ts.Count)] : Twist.None;
            return p;
        }

        /// The draw of route[step] in one run of op: every mission step from the first is rolled in order, each with the one before as prev
        /// (Unknown stops are skipped: "the mission before it"). Null when step is not a mission step of op.
        public static LevelPlan ForStep(int opSeed, int run, int attempt, OpDef op, int step, Func<DistrictId, StepKind, int, MissionFacts> facts = null, RulesProfile rules = null)
        {
            if (op == null || step < 0 || step >= op.Route.Length || !Ops.IsRaid(op.Route[step])) return null;
            rules = rules ?? RulesProfile.Default;
            facts = facts ?? DefaultFacts;
            int alert = Math.Max(1, Math.Min(rules.MaxAlert, op.Alert));   // OpFlow.AlertAt and Campaign.AlertNow
            LevelPlan prev = null;
            for (int i = 0; i <= step; i++)
            {
                var k = op.Route[i];
                if (!Ops.IsRaid(k)) continue;
                prev = Draw(opSeed, run, attempt, i, k, alert, facts(op.District, k, alert), prev, rules);
            }
            return Off(prev);
        }

        /// The draw the pilot whose save this is plays at op opId's step (solo, and the host's for a room). The op in progress uses its own seed
        /// and run; an op not started uses the seed and run StartOp will give it (the save's seed base, else rolledSeed for the first op ever,
        /// and the next run). The attempt is the save's death count: a lost mission is a lost op (GDD-D158) and draws anew; a quit at a stop,
        /// the city map, a resume or a code load moves nothing, so they show the same draw.
        public static LevelPlan ForOp(CampaignSave save, int opId, int step, int rolledSeed = 0, Func<DistrictId, StepKind, int, MissionFacts> facts = null, RulesProfile rules = null)
        {
            var op = Ops.Get(opId); var p = save != null ? save.OpState : null;
            if (op == null || p == null) return null;
            Key(save, opId, rolledSeed, out int opSeed, out int run);
            return ForStep(opSeed, run, Attempt(save), op, step, facts, rules);
        }

        /// GDD-D185 (6): the city map's mission panel: the next mission of op opId (the step the op in progress plays next, past the Unknown stop
        /// it stands on), or its first mission when it has not started. Exactly the draw ForOp gives the drop. Null for an unknown op or a route
        /// with no mission left.
        public static MissionPreview? Preview(CampaignSave save, int opId, int rolledSeed = 0, Func<DistrictId, StepKind, int, MissionFacts> facts = null, RulesProfile rules = null)
        {
            var op = Ops.Get(opId); var p = save != null ? save.OpState : null;
            if (op == null || p == null) return null;
            rules = rules ?? RulesProfile.Default;
            int step = p.InOp && p.Op == opId ? p.Step : 0;
            while (step < op.Route.Length && !Ops.IsRaid(op.Route[step])) step++;
            if (step >= op.Route.Length) return null;
            return new MissionPreview
            {
                OpId = opId, Step = step, Kind = op.Route[step], Alert = Math.Max(1, Math.Min(rules.MaxAlert, op.Alert)),
                Plan = ForOp(save, opId, step, rolledSeed, facts, rules),
            };
        }

        // The op seed and run a draw keys on (Campaign.StartOp's rules for an op not started yet).
        static void Key(CampaignSave save, int opId, int rolledSeed, out int opSeed, out int run)
        {
            var p = save.OpState;
            if (p.InOp && p.Op == opId) { opSeed = p.OpSeed; run = p.Run; return; }
            int b = p.SeedBase != 0 ? p.SeedBase : SeedCode.IsValid(rolledSeed) ? rolledSeed : SeedCode.IsValid(save.ClimbSeed) ? save.ClimbSeed : 1;
            opSeed = Ops.SeedFor(b, opId);
            run = p.Run < int.MaxValue ? p.Run + 1 : 1;
        }

        static int Attempt(CampaignSave save) => save.Records != null ? save.Records.Deaths : 0;

        // The draw's own stream (never the raid's Rng), as Stops.Stream: the salt, then the op seed, the run, the attempt and the step.
        static SplitMix Stream(int opSeed, int run, int attempt, int step)
        {
            var h = StateHasher.Start(); h.U(Salt); h.U((ulong)(uint)opSeed); h.U((ulong)(uint)run); h.U((ulong)(uint)attempt); h.U((ulong)(uint)step);
            return new SplitMix(0) { S = h.Value };
        }
    }
}
