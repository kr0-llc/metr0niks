using System;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    public static class CampaignExtensions
    {
        // Banks one finished raid's player into the campaign (Core's Campaign knows nothing of a Raid).
        public static void Advance(this Campaign campaign, Raid raid, int idx)
        {
            var m = raid.Mechs[idx];
            int bestCombo = 0;
            foreach (var w in raid.Stats.Players[Math.Min(idx, raid.Stats.Players.Length - 1)]) bestCombo = Math.Max(bestCombo, w.BestCombo);
            campaign.Advance(new RaidResult
            {
                Scrap = m.Scrap, Taken = m.Taken, MaxArmor = m.MaxArmor, Overtime = raid.Overtime, BestCombo = bestCombo,
                Crate = m.CratePart > 0 ? Parts.All[m.CratePart - 1].Id : null,   // the Elite's salvage crate this pilot carried out
            });
        }
    }
}
