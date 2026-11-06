using System;

namespace Hardlight.Sim
{
    // How a body's size turns into grid cells, the same arithmetic as Raid.Foot and Raid.Blocked (RaidWorld.cs), as pure functions so the nav's walk
    // rules (HlTune.NavClear, NavFoot, NavMaxUp) can be checked against the bodies they are sized for (TDD-D28, plan 2026-11-06). The nav is shared by
    // the enemies and the bots, not by the mech: the player moves by MoveBody/Blocked and was never limited by it.
    public static class NavRules
    {
        // The footprint is the cell under the point and HalfFoot cells either side: 3 x 3 for the 6.5 m mech (r 1.56), 5 x 5 for the walker (r 2.6)
        // and the Bulwark (2.7), 7 x 7 for an Elite walker (3.38).
        public static int HalfFoot(float radius) => Math.Max(0, (int)Math.Round(radius - 0.5f));

        // Cells from the feet up that the body occupies: feet .. floor(feet + h - 0.05). 7 for the mech (6.5 m) and the walker (7 m), 8 for the Bulwark (7.2 m), 10 for an Elite (9.1 m).
        public static int Cells(float height) => (int)Math.Floor(height - 0.05f) + 1;

        // A step up of stepUp metres is floor(stepUp) cells per move; over one nav node step that is the highest a node may sit above its neighbour.
        public static int MaxUp(int navStep, float stepUp) => navStep * (int)Math.Floor(stepUp);
    }
}
