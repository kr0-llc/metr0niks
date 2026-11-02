using System;

namespace Metr0niks.Core
{
    // The Perfect-heavy combo (GDD T.combo): each Perfect adds one up to ComboMax, a Miss or a long pause resets it,
    // each step above one adds ComboStep to a kill's scrap.
    public static class Combo
    {
        public static int AfterPerfect(RulesProfile rules, int combo) => Math.Min(rules.ComboMax, combo + 1);
        public static bool Expired(RulesProfile rules, float secondsSinceLastPerfect) => secondsSinceLastPerfect >= rules.ComboDecay;
        public static float ScrapBonus(RulesProfile rules, int combo) => combo > 1 ? rules.ComboStep * (combo - 1) : 0f;
    }
}
