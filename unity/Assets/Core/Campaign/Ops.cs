using System;

namespace Metr0niks.Core
{
    // What one step of an op's route is (GDD-D153): a mission (Uplink, Strike, Convoy, Hold) or an Unknown stop ("?"), the op's checkpoint,
    // whose type (Chapel, Night Bazaar, Meet the Defector: Stops.TypeAt) shows only on arrival. The Safehouse, the Bazaar stall as a known step and the
    // Salvage yard route steps are retired (D153: no known stops). A kind without its slice is not built (Ops.KindBuilt): an op whose route has one cannot
    // be started (kr0 2026-11-18, no stand-ins). The byte values ride the co-op Lobby message (NetHost.OpKind): renumbering is a protocol bump.
    // GDD-D210: Liberation (GDD-D208, hold a zone through 5 waves) is appended as 5, the first mission of the Undercity's op (First Light).
    public enum StepKind : byte { Uplink, Strike, Convoy, Unknown, Hold, Liberation = 5, FirstLight = 6 }
    // kr0 2026-12-02: FirstLight is op 1's first mission, the onboarding: check Netsight, destroy the six State cameras and the patrolling drones across the
    // slums, then hold the zone three waves and extract. It plays on the Liberation machinery (RaidKind.Liberation with RaidSpec.FirstLight); a plain Liberation
    // stays a mission type for later ops. No persisted StepKind byte: a save keeps ops by id and step, the kind is read from this table; only the co-op
    // Lobby message carries it (NetHost.OpKind), so a new value there is the protocol bump.

    // The four districts of the city map in story order, by op id (op n is district n; GDD-D172, LORE-D13). The Night Bazaar is an Unknown
    // stop, not a district.
    public enum DistrictId : byte { Undercity = 1, FoundryBelt, MinistryCore, GlassQuarter }

    // Who waits at the uplink node (kr0 2026-11-16: "teams of snipers for now. reuse other bosses"). Named OpBoss so it never
    // clashes with a Hardlight boss type in a file that imports both namespaces.
    public enum OpBoss : byte { Juggernaut, SniperTeam, SniperTeamLarge, SniperTeamAndJuggernaut, Warden }   // appended only, never renumbered (GDD-D187: Warden)

    // Each district's signature rule (campaign spec section 4). The raid reads it; Core only carries it.
    public enum DistrictRule : byte { None, DeckSpans, FurnaceDraft, SniperEveryBlock, PairedDrones }

    // One district's fixed op: its alert (the level scale it plays at), its route of missions and Unknown stops (always ending in the
    // uplink raid, GDD-D153 (1): routes are data), the ops that must be done before it unlocks, its boss and its signature rule. Design data: never in the save.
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

    // The op table (campaign spec section 4, GDD-D123/D124, GDD-D172): one table, the one home of each op's alert and route (TDD-D41).
    // Op ids are 1..Count in story order, each unlocking the next; the save keeps done and unlocked ops as bitsets, op n at bit n - 1.
    public static class Ops
    {
        // FirstLight is op 1's id, the Undercity's op (GDD-D210: First Light names its first mission, the Liberation, not the op).
        public const int FirstLight = 1, Count = 4;
        public const uint AllBits = (1u << Count) - 1u;

        public static readonly OpDef[] All =
        {
            new OpDef { Id = 1, District = DistrictId.Undercity, Alert = 1, Route = new[] { StepKind.FirstLight, StepKind.Unknown, StepKind.Uplink },   // kr0 2026-12-02: First Light (the onboarding mission), ?, the Uplink raid (a plain Liberation is for later ops)
                Requires = new int[0], Boss = OpBoss.Juggernaut, Rule = DistrictRule.DeckSpans },
            new OpDef { Id = 2, District = DistrictId.FoundryBelt, Alert = 2,
                Route = new[] { StepKind.Convoy, StepKind.Unknown, StepKind.Strike, StepKind.Unknown, StepKind.Uplink },
                Requires = new[] { 1 }, Boss = OpBoss.Warden, Rule = DistrictRule.FurnaceDraft },   // GDD-D187 (Proposed, ship-first): the Warden at the Foundry Uplink
            new OpDef { Id = 3, District = DistrictId.MinistryCore, Alert = 4,
                Route = new[] { StepKind.Strike, StepKind.Unknown, StepKind.Convoy, StepKind.Unknown, StepKind.Strike, StepKind.Uplink },
                Requires = new[] { 2 }, Boss = OpBoss.SniperTeamLarge, Rule = DistrictRule.SniperEveryBlock },
            new OpDef { Id = 4, District = DistrictId.GlassQuarter, Alert = 5,
                Route = new[] { StepKind.Strike, StepKind.Unknown, StepKind.Convoy, StepKind.Unknown, StepKind.Uplink },
                Requires = new[] { 3 }, Boss = OpBoss.SniperTeamAndJuggernaut, Rule = DistrictRule.PairedDrones },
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
        // flipped Convoy, slice 5 Strike; the Unknown stop is built with its first type, the Chapel (GDD-D153 slice 1); Hold waits for the boss steps;
        // Liberation is built (GDD-D208 S1) and runs as op 1's first step (GDD-D210).
        static readonly bool[] Built = ShippedKinds();
        static bool[] ShippedKinds() => new[] { true /*Uplink*/, true /*Strike: slice 5 (HardlightStrikeTests)*/, true /*Convoy: slice 4 (HardlightConvoyTests)*/, true /*Unknown: GDD-D153 slice 1*/, false /*Hold*/, true /*Liberation: GDD-D208 S1 (HardlightLiberationTests)*/, true /*FirstLight: the Liberation machinery with the cameras-and-drones hunt first*/ };
        public static bool KindBuilt(StepKind k) => (int)k < Built.Length && Built[(int)k];
        // Tests only (and the slices that land a kind): flip one kind, or put the tables (kinds and districts) back to what ships.
        public static void SetBuilt(StepKind k, bool built) => Built[(int)k] = built;
        public static void ResetBuilt()
        {
            var k = ShippedKinds(); for (int i = 0; i < Built.Length; i++) Built[i] = k[i];
            var d = ShippedDistricts(); for (int i = 0; i < Districts.Length; i++) Districts[i] = d[i];
        }
        // Tests only: every kind and every district built, so any op can start.
        public static void BuildEverything()
        {
            for (int i = 0; i < Built.Length; i++) Built[i] = true;
            for (int i = 0; i < Districts.Length; i++) Districts[i] = true;
        }

        // GDD-D153 (1): which districts are built. Only the Undercity and the Foundry Belt are; an op whose district is not built reads
        // NOT BUILT YET on the city map and cannot start (Startable), whatever its route. Indexed by DistrictId - 1.
        static readonly bool[] Districts = ShippedDistricts();
        static bool[] ShippedDistricts() => new[] { true /*Undercity*/, true /*Foundry Belt*/, false /*Ministry Core*/, false /*Glass Quarter*/ };
        public static bool DistrictBuilt(DistrictId d) => (int)d >= 1 && (int)d <= Districts.Length && Districts[(int)d - 1];
        // Tests only (and the slice that lands a district).
        public static void SetDistrictBuilt(DistrictId d, bool built) { if ((int)d >= 1 && (int)d <= Districts.Length) Districts[(int)d - 1] = built; }

        // The first step kind of the op's route that is not built yet, or null when every step is.
        public static StepKind? FirstUnbuilt(int id)
        {
            var def = Get(id); if (def == null) return null;
            foreach (var k in def.Route) if (!KindBuilt(k)) return k;
            return null;
        }
        // True when the op can be started: its district is built (GDD-D153 (1)) and every step kind of its route is.
        public static bool Startable(int id) => Get(id) != null && DistrictBuilt(Get(id).District) && !FirstUnbuilt(id).HasValue;

        // The kinds that name an op as not built yet, for the city map: "Convoy, Sabotage" or null. The district gate is DistrictBuilt.
        public static string UnbuiltKinds(int id)
        {
            var def = Get(id); if (def == null) return null;
            var seen = new System.Collections.Generic.List<StepKind>();
            foreach (var k in def.Route) if (!KindBuilt(k) && !seen.Contains(k)) seen.Add(k);
            return seen.Count == 0 ? null : string.Join(", ", seen.ConvertAll(k => k == StepKind.Strike ? "Sabotage" : k.ToString()));   // GDD-D151: the Strike mission reads Sabotage
        }

        // GDD-D153: the only stop is the Unknown stop (the code keeps the name rest stop; the player word is the stop's type, CHAPEL and so on).
        public static bool IsRestStop(StepKind k) => k == StepKind.Unknown;
        public static bool IsRaid(StepKind k) => !IsRestStop(k);
    }
}
