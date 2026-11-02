using System.Collections.Generic;

namespace Metr0niks.Core
{
    public enum PodType : byte { Repair, Overclock }

    // Drop pods (sim.js randomPod, M2 plan): one a wave plus a second at PodExtra odds (always from level PodTwoFrom),
    // landing PodWindowLo to PodWindowHi seconds into the wave; 70% Field repair, 30% Overclock. The draws happen in a fixed
    // order from the raid's one RNG.
    public static class PodRules
    {
        // Fills `into` with the seconds into the wave each pod lands, earliest first.
        public static void PlanTimes(RulesProfile rules, int level, ref SplitMix rng, List<float> into)
        {
            into.Clear();
            int n = 1 + (level >= rules.PodTwoFrom || rng.Float() < rules.PodExtra ? 1 : 0);
            for (int k = 0; k < n; k++) into.Add(rules.PodWindowLo + rng.Float() * (rules.PodWindowHi - rules.PodWindowLo));
            into.Sort();
        }

        public static PodType RollType(RulesProfile rules, ref SplitMix rng) => rng.Float() < rules.PodRepairOdds ? PodType.Repair : PodType.Overclock;
    }
}
