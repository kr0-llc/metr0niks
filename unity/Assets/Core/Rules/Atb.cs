using System;

namespace Metr0niks.Core
{
    // The ATB charge behind the heavy weapon (GDD T.atb): fills to AtbFill at the mech's rate, faster under an Overclock
    // pod (x OverclockMul, GDD-D107), a Heat wave and a full combo.
    public static class Atb
    {
        public static float Fill(RulesProfile rules, float atb, float dt, float rate, bool overclock, bool heatWave, int combo) =>
            Math.Min(rules.AtbFill, atb + dt * rate * (overclock ? rules.OverclockMul : 1f)
                * (heatWave ? rules.HeatWaveAtb : 1f) * (combo >= rules.ComboMax ? 1 + rules.ComboAtbAt4 : 1));

        public static bool Ready(RulesProfile rules, float atb) => atb >= rules.AtbFill;
    }
}
