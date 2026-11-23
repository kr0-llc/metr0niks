using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    public class HardlightCrownFinClearTests
    {
        // kr0 web report c90e851d: a mech walked through a megacorp tower's glass crown fin. The fin hangs past the roof edge, clear of the
        // mech's body (radius MechRadius) when its centre is at the edge, so no walkable spot overlaps it.
        [Test] public void MegacorpCrownFin_HangsClearOfTheMechAtTheRoofEdge()
        {
            Assert.Greater(HlDressing.FinGap - 0.3f, HlTune.MechRadius, "fin inner face (gap minus half its 0.6 m thickness) is outside the mech radius");
        }
    }
}
