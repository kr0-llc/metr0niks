using System;

namespace Metr0niks.Core
{
    // The GDD timing ring: the press starts it, it meets the crosshair RingTarget seconds later, the release is graded by
    // how far it is from that moment (sim.js gradeRing).
    public static class TimingRing
    {
        public static Grade Judge(RulesProfile rules, float heldSeconds)
        {
            float e = Math.Abs(heldSeconds - rules.RingTarget);
            return e <= rules.RingPerfect + 1e-4f ? Grade.Perfect : e <= rules.RingGood + 1e-4f ? Grade.Good : Grade.Miss;
        }

        // The ring closed on the target without a release.
        public static bool Closed(RulesProfile rules, float heldSeconds) => heldSeconds >= rules.RingAutoMiss - 1e-4f;
    }
}
