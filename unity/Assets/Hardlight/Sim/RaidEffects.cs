using System.Collections.Generic;

namespace Hardlight.Sim
{
    // A timed effect on a mech, for the vitals' active-effects row (GDD-D107). Read-only for views: the sim keeps the timers on the Mech.
    public enum MechEffect : byte { Overclock }

    public struct ActiveEffect
    {
        public MechEffect Kind;
        public float Left, Total;                         // seconds left, and the full length (Left / Total is the ring or bar share)
    }

    public sealed partial class Raid
    {
        /// <summary>Fills `into` (cleared first) with the mech's active effects and their time left; returns the count. No garbage: pass a
        /// list the view keeps. A dead mech has none.</summary>
        public int Effects(Mech m, List<ActiveEffect> into)
        {
            into.Clear();
            if (m == null || m.Dead) return 0;
            if (m.Overclock > 0) into.Add(new ActiveEffect { Kind = MechEffect.Overclock, Left = m.Overclock, Total = Rules.OverclockTime });
            return into.Count;
        }
    }
}
