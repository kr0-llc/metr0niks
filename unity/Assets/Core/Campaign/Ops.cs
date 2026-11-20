using System;

namespace Metr0niks.Core
{
    // What one step of an op's route is (campaign spec section 5): a raid (Uplink, Strike, Convoy, Hold) or a rest stop
    // (Safehouse, Bazaar stall, Salvage yard). A kind without its slice is not built (Ops.KindBuilt): an op whose route has one cannot be started (kr0 2026-11-18, no stand-ins).
    public enum StepKind : byte { Uplink, Strike, Convoy, Safehouse, Bazaar, Salvage, Hold }

    // The six districts of the city map, by op id (op n is district n).
    public enum DistrictId : byte { Undercity = 1, FoundryBelt, NightBazaar, Stacks, GlassQuarter, MinistryCore }

    // Who waits at the uplink node (kr0 2026-11-16: "teams of snipers for now. reuse other bosses"). Named OpBoss so it never
    // clashes with a Hardlight boss type in a file that imports both namespaces.
    public enum OpBoss : byte { Juggernaut, SniperTeam, SniperTeamLarge, SniperTeamAndJuggernaut }

    // Each district's signature rule (campaign spec section 4). The raid reads it; Core only carries it.
    public enum DistrictRule : byte { None, DeckSpans, FurnaceDraft, PodThieves, SniperEveryBlock, PairedDrones, EveryRule }

    // One district's fixed op: its alert (the level scale it plays at), its route of raids and rest stops (always ending in the
    // uplink raid), the ops that must be done before it unlocks, its boss and its signature rule. Design data: never in the save.
    public sealed class OpDef
    {
        public int Id;
        public DistrictId District;
        public int Alert;
        public StepKind[] Route;
        public int[] Requires;
        public OpBoss Boss;
        public DistrictRule Rule;
    }

    // The op table (campaign spec section 4, GDD-D123/D124): one table, the one home of each op's alert and route (TDD-D41).
    // Op ids are 1..Count; the save keeps done and unlocked ops as bitsets, op n at bit n - 1.
    public static class Ops
    {
        public const int FirstLight = 1, Count = 6;
        public const uint AllBits = (1u << Count) - 1u;

        public static readonly OpDef[] All =
        {
            new OpDef { Id = 1, District = DistrictId.Undercity, Alert = 1, Route = new[] { StepKind.Uplink },
                Requires = new int[0], Boss = OpBoss.Juggernaut, Rule = DistrictRule.DeckSpans },
            new OpDef { Id = 2, District = DistrictId.FoundryBelt, Alert = 2,
                Route = new[] { StepKind.Convoy, StepKind.Safehouse, StepKind.Strike, StepKind.Safehouse, StepKind.Uplink },
                Requires = new[] { 1 }, Boss = OpBoss.SniperTeam, Rule = DistrictRule.FurnaceDraft },
            new OpDef { Id = 3, District = DistrictId.NightBazaar, Alert = 2,
                Route = new[] { StepKind.Strike, StepKind.Safehouse, StepKind.Convoy, StepKind.Bazaar, StepKind.Uplink },
                Requires = new[] { 1 }, Boss = OpBoss.Juggernaut, Rule = DistrictRule.PodThieves },
            new OpDef { Id = 4, District = DistrictId.Stacks, Alert = 3,
                Route = new[] { StepKind.Strike, StepKind.Convoy, StepKind.Safehouse, StepKind.Strike, StepKind.Salvage, StepKind.Uplink },
                Requires = new[] { 2, 3 }, Boss = OpBoss.SniperTeamLarge, Rule = DistrictRule.SniperEveryBlock },
            new OpDef { Id = 5, District = DistrictId.GlassQuarter, Alert = 4,
                Route = new[] { StepKind.Strike, StepKind.Safehouse, StepKind.Convoy, StepKind.Bazaar, StepKind.Uplink },
                Requires = new[] { 4 }, Boss = OpBoss.Juggernaut, Rule = DistrictRule.PairedDrones },
            new OpDef { Id = 6, District = DistrictId.MinistryCore, Alert = 5,
                Route = new[] { StepKind.Strike, StepKind.Safehouse, StepKind.Convoy, StepKind.Safehouse, StepKind.Strike, StepKind.Uplink },
                Requires = new[] { 5 }, Boss = OpBoss.SniperTeamAndJuggernaut, Rule = DistrictRule.EveryRule },
        };

        public static OpDef Get(int id) => id >= 1 && id <= All.Length ? All[id - 1] : null;

        public static uint Bit(int id) => id >= 1 && id <= Count ? 1u << (id - 1) : 0u;

        // True when every op this one needs is in done (op 1 needs none).
        public static bool Unlockable(int id, uint done)
        {
            var def = Get(id);
            if (def == null) return false;
            foreach (int r in def.Requires) if ((done & Bit(r)) == 0) return false;
            return true;
        }

        // Every op the done set opens. Unlocks are only ever OR-ed into a save, so nothing relocks.
        public static uint UnlockedBy(uint done)
        {
            uint u = 0;
            for (int id = 1; id <= Count; id++) if (Unlockable(id, done)) u |= Bit(id);
            return u;
        }

        // The op's seed (EX-8, review L6): fixed by the save's seed base and the op id, so quitting, leaving and starting the op
        // again never rerolls its layouts or stock. 1..CampaignSave.MaxSeed.
        public static int SeedFor(int seedBase, int id)
        {
            var r = new SplitMix(unchecked(seedBase * 31 + id));
            return 1 + r.Range(0, CampaignSave.MaxSeed);
        }

        // Which step kinds are built (kr0 2026-11-18, q-foundry-standin-pay: "dont have standins. continue until these are built"). Indexed by
        // StepKind. An op whose route holds an unbuilt kind is listed on the city map but cannot be started (Campaign.StartOp). Slice 4
        // flipped Convoy, slice 5 flips Strike (and Hold with the boss steps); the Bazaar stall and Salvage yard are slice 10's rest stops.
        static readonly bool[] Built = { true /*Uplink*/, true /*Strike: slice 5, the scripted run completes (HardlightStrikeTests)*/, true /*Convoy: slice 4, the scripted run completes (HardlightConvoyTests)*/, true /*Safehouse*/, false /*Bazaar*/, false /*Salvage*/, false /*Hold*/ };
        public static bool KindBuilt(StepKind k) => (int)k < Built.Length && Built[(int)k];
        // Tests only (and the slices that land a kind): flip one kind, or put the table back to what ships.
        public static void SetBuilt(StepKind k, bool built) => Built[(int)k] = built;
        public static void ResetBuilt() { for (int i = 0; i < Built.Length; i++) Built[i] = i == (int)StepKind.Uplink || i == (int)StepKind.Strike || i == (int)StepKind.Safehouse || i == (int)StepKind.Convoy; }

        // The first step kind of the op's route that is not built yet, or null when every step is (the op can be started).
        public static StepKind? FirstUnbuilt(int id)
        {
            var def = Get(id); if (def == null) return null;
            foreach (var k in def.Route) if (!KindBuilt(k)) return k;
            return null;
        }
        public static bool Startable(int id) => Get(id) != null && !FirstUnbuilt(id).HasValue;

        // The kinds that name an op as not built yet, for the city map: "Convoy, Strike" or null.
        public static string UnbuiltKinds(int id)
        {
            var def = Get(id); if (def == null) return null;
            var seen = new System.Collections.Generic.List<StepKind>();
            foreach (var k in def.Route) if (!KindBuilt(k) && !seen.Contains(k)) seen.Add(k);
            return seen.Count == 0 ? null : string.Join(", ", seen.ConvertAll(k => k == StepKind.Strike ? "Sabotage" : k.ToString()));   // GDD-D151: the Strike mission reads Sabotage
        }

        public static bool IsRestStop(StepKind k) => k == StepKind.Safehouse || k == StepKind.Bazaar || k == StepKind.Salvage;
        public static bool IsRaid(StepKind k) => !IsRestStop(k);
    }
}
