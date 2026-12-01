using Hardlight.Sim;

namespace Hardlight.Runtime.Ui
{
    /// <summary>GDD-D250: progressive disclosure in First Light's training. The HUD shows only what the beat in play has taught: armour from the
    /// start, heat once JET AND DASH asks for it, scrap from SHOOT, the heavy's line from HEAVY, and the Bandwidth bar, the cast list and TAB when
    /// the beats end. Views only (the rules and the save are untouched); any raid that does not train shows everything, as before.</summary>
    public static class TrainingReveal
    {
        public const int Heat = 1, Scrap = 2, Heavy = 4, Power = 8, All = Heat | Scrap | Heavy | Power;

        /// <summary>The HUD pieces shown now, as a bit mask of Heat, Scrap, Heavy and Power.</summary>
        public static int Mask(Raid r)
        {
            if (r == null || !r.TutActive) return All;
            switch (r.TutStage)
            {
                case TutStep.Move: return 0;
                case TutStep.JetDash: return Heat;
                case TutStep.Shoot: return Heat | Scrap;
                default: return Heat | Scrap | Heavy;   // HEAVY, HOLD E
            }
        }

        public static bool Has(int mask, int piece) => (mask & piece) == piece;
    }
}
