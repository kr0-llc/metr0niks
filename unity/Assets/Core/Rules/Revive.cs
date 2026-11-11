using System;

namespace Metr0niks.Core
{
    // Co-op revive (GDD Co-op "Partner down and revive"): what a down partner costs to bring back at a wave's end, and the armour it returns with.
    public static class Revive
    {
        // RevivePrice x (100 + step% x (level - 1)) / 100, rounded half up in whole scrap: 40, 44, 48, 52, 56 for levels 1 to 5 at the GDD's numbers.
        public static int Price(RulesProfile rules, int level)
        {
            int price = (int)Math.Round(rules.RevivePrice), step = (int)Math.Round(rules.RevivePriceStep * 100);
            return (price * (100 + step * (Math.Max(1, level) - 1)) + 50) / 100;
        }

        // ReviveArmor of the max, rounded half up, never below 1.
        public static float Armor(RulesProfile rules, float maxArmor) => Math.Max(1f, (float)Math.Floor(maxArmor * rules.ReviveArmor + 0.5f));   // half up, as sim.js Math.round
    }
}
