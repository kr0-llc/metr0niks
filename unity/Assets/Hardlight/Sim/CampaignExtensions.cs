using System;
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

        // Banks one finished raid's player into the campaign (Core's Campaign knows nothing of a Raid).
        public static void Advance(this Campaign campaign, Raid raid, int idx)
        {
            var m = raid.Mechs[idx];
            int bestCombo = 0;
            foreach (var w in raid.Stats.Players[Math.Min(idx, raid.Stats.Players.Length - 1)]) bestCombo = Math.Max(bestCombo, w.BestCombo);
            int torn = raid.Stats.Total(Math.Min(idx, raid.Stats.Players.Length - 1)).Propaganda;   // GDD-D135: banked into Records.Torn with the scrap
            campaign.Advance(new RaidResult
            {
                Scrap = m.Scrap, Taken = m.Taken, MaxArmor = m.MaxArmor, BestCombo = bestCombo,
                CrateItem = m.CrateItem, Propaganda = torn,   // the Elite's salvage crate this pilot carried out (a SalvageRules item code)
            });
        }
    }
}
