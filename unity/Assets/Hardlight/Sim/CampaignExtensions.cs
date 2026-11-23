using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    public static class CampaignExtensions
    {
        // Hardlight's feasibility test for the contract draw: Bring it down only where the district has overpass spans.
        public static Func<int, Contract, bool> ContractCheck(this District d, RulesProfile rules)
        {
            bool spans = d.SpanCount > 0;
            return (level, c) => LevelPlan.Feasible(rules, level, c, spans);
        }

        // GDD-D185 (2): what a district built at this profile and level gives the modifier pools: its overpass spans, and whether one stands in
        // band 3 (the deck Wave 4 elsewhere lands on; the same test as Raid.SpanInBand(c, 3)). Every raid builds its district from HlTune.Seed,
        // so this depends on the profile and the level alone: built once per pair and kept (deterministic, never saved).
        static readonly Dictionary<int, (int spans, bool deck)> districtFacts = new Dictionary<int, (int, bool)>();
        public static void DistrictFacts(ProfileId profile, int level, out int spans, out bool deck)
        {
            int key = (int)profile * 64 + Math.Max(0, Math.Min(63, level));
            if (!districtFacts.TryGetValue(key, out var f))
            {
                var d = new District(HlTune.Seed, null, profile, level);
                var lv = d.Level; int n = 0; bool dk = false;
                foreach (var c in d.Chunks)
                {
                    if (c == null || c.Kind != ChunkKind.Span) continue;
                    n++;
                    if (c.CentreX >= lv.DeckX - 2 && c.CentreX < lv.AvB + 10 && c.MaxY + 1 >= RaidGen.DeckY) dk = true;
                }
                districtFacts[key] = f = (n, dk);
            }
            spans = f.spans; deck = f.deck;
        }

        // GDD-D140 and GDD-D141 (TDD-D45): what pilot idx's save collects from the raid. Nothing for a downed pilot (GDD-D136) or a raid a
        // dev switch or a co-op dev input touched (exploit-hunter EX-2). The Warden joins the bestiary by play only in a raid whose spec asks
        // for it (GDD-D187, the Foundry Uplink) or once its switch ships (WardenFiled): the dev console's `bosses warden` never fills its card. OpFlow.Result uses the same.
        public static void Collected(Raid raid, int idx, out int cuts, out int killed)
        {
            cuts = killed = 0;
            if (idx < 0 || idx >= raid.Mechs.Count || raid.Mechs[idx].Dead || raid.Dev.Any || raid.Dev.Used) return;
            cuts = raid.PropagandaCuts(idx);
            killed = KillsFiled(raid, idx);
        }

        /// GDD-D141 (kr0 2026-11-20): the monsters pilot idx killed this raid (not the ones that spawned), the Warden only where WardenFiled. No down or dev check: HlGame.CollectTorn files these at the kill (kr0 2026-11-23) and gates the dev raids itself.
        public static int KillsFiled(Raid raid, int idx)
        {
            int killed = raid.KilledMask(idx);
            return WardenFiled(raid) ? killed : killed & ~(1 << Collection.Warden);
        }

        /// GDD-D187: the Warden's card fills by play in a raid whose spec asks for it (the Foundry Uplink), or once its switch ships in
        /// RulesProfile.Default; never from the dev console's `bosses warden` (a plain spec on the switched profile). PropagandaFx uses the same.
        public static bool WardenFiled(Raid raid) => raid != null && (raid.Spec.Boss == BossKind.Warden || WaveTable.WardenSwitch(RulesProfile.Default));

        // Banks one finished raid's player into the campaign (Core's Campaign knows nothing of a Raid).
        public static void Advance(this Campaign campaign, Raid raid, int idx)
        {
            var m = raid.Mechs[idx];
            // A pilot who is down when the team extracts moves on with the team but banks nothing from the raid: no scrap, no crate
            // item (kr0 2026-11-18, GDD-D136: the ops rule applies to the climb too; replaces GDD-D114's "banks what they carried").
            bool down = m.Dead;
            int bestCombo = 0;
            foreach (var w in raid.Stats.Players[Math.Min(idx, raid.Stats.Players.Length - 1)]) bestCombo = Math.Max(bestCombo, w.BestCombo);
            int torn = raid.Stats.Total(Math.Min(idx, raid.Stats.Players.Length - 1)).Propaganda;   // GDD-D135: banked into Records.Torn with the scrap
            Collected(raid, idx, out int cuts, out int killed);
            campaign.Advance(new RaidResult
            {
                Scrap = down ? 0 : m.Scrap, Taken = m.Taken, MaxArmor = m.MaxArmor, BestCombo = bestCombo,
                CrateItem = down ? 0 : m.CrateItem, Propaganda = down ? 0 : torn, PropCuts = cuts, Killed = killed,   // GDD-D136: a downed pilot banks no tally either. CrateItem: the Elite's salvage crate this pilot carried out (a SalvageRules item code)
            });
        }
    }
}
