using System;

namespace Metr0niks.Core
{
    // Heat bar rules (GDD T.heat): it drains at the mech's rate, and an overheat locks the guns for HeatLockout seconds
    // while the bar empties.
    public static class Heat
    {
        public static float Drained(RulesProfile rules, float heat, float drainRate, bool heatWave, float dt) =>
            Math.Max(0, heat - drainRate * (heatWave ? rules.HeatWaveDrain : 1f) * dt);

        public static float DrainedWhileLocked(RulesProfile rules, float heat, float dt) => Math.Max(0, heat - dt * 100f / rules.HeatLockout);
    }
}
