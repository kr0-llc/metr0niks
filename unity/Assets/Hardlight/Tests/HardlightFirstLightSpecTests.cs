using Hardlight.Runtime;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D251 (kr0 2026-12-01): which specs are the First Light mission. Unity tier (OpFlow lives in Runtime); the rules are in HardlightFirstLightEasierTests.
    public class HardlightFirstLightSpecTests
    {
        static OpStamp Stamp(int op, int step) { var d = Ops.Get(op); return new OpStamp { OpId = op, Step = step, Kind = d.Route[step], Alert = d.Alert }; }

        // ---- the flag

        [Test] public void OnlyTheFirstLightSpecs_AreFirstLight()
        {
            Assert.IsFalse(RaidSpec.Liberation(1).FirstLight, "the plain Liberation (dev command, tests, other ops)");
            Assert.IsTrue(RaidSpec.FirstLightTraining(1).FirstLight, "the tutorial");
            Assert.IsTrue(OpFlow.SpecFor(Stamp(1, 0)).FirstLight, "op 1 step 0 (solo and co-op share this spec)");
            Assert.IsNull(OpFlow.SpecFor(Stamp(1, 2)), "op 1's Uplink is the plain Undercity raid");
            Assert.IsFalse(OpFlow.SpecFor(Stamp(2, 0)).FirstLight, "a Convoy is not First Light");
        }

    }
}
