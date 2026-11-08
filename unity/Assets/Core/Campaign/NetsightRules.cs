using System;

namespace Metr0niks.Core
{
    // The Netsight upgrade numbers (GDD Netsight, GDD-D75/D79). One cost function for the sim, the HUD, the garage and the map cards.
    // Power ids are the sim's Power enum: 1 Blackout, 3 Ping, 4 Decoy, 5 Supply (2 is retired).
    public static class NetsightRules
    {
        public const int Blackout = 1, Ping = 3, Decoy = 4, Supply = 5, IdCount = 6;

        public static bool Upgradable(int id) => id == Blackout || id == Ping || id == Decoy || id == Supply;
        public static bool InHand(int id) => id == Blackout || id == Decoy || id == Supply;   // Ping is on R, never in the hand

        // The Uplink antenna (GDD Parts list): Bandwidth gains x1.5, ability costs x80% applied after the upgrade, half up.
        public const float UplinkGain = 1.5f;
        public const int UplinkCostPct = 80;

        // Bandwidth cost at Mk 1..3: base x {100, 85, 70} %, integer, half up. Blackout 40/34/28, Decoy 25/21/18, Supply 50/43/35, Ping 20/17/14.
        // With the Uplink antenna the upgraded cost goes x80%, half up again: Blackout 32/27/22, Decoy 20/17/14, Supply 40/34/28, Ping 16/14/11.
        public static int Cost(int baseCost, int mk, bool uplink = false)
        {
            int pct = mk <= 1 ? 100 : mk == 2 ? 85 : 70;
            int c = (baseCost * pct + 50) / 100;
            return uplink ? (c * UplinkCostPct + 50) / 100 : c;
        }

        // Scrap to go from `mk` to the next level: 35, then 70 (0 at Mk III or out of range). Same for every ability.
        public static int UpgradePrice(RulesProfile rules, int mk) => mk == 1 ? rules.NetUpgrade2 : mk == 2 ? rules.NetUpgrade3 : 0;
    }
}
