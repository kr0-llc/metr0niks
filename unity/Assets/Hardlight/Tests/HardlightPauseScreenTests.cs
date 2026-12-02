using Hardlight.Runtime;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // UI follow-ups (2026-11-21): the pause's where line names the raid's real district and, in an op, the mission type. One rule per test.
    public class HardlightPauseScreenTests
    {
        static Raid Plain(int level = 2) => new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, null, level);

        [Test]
        public void InOpTwo_ThePauseNamesTheFoundryBeltAndTheMissionType()
        {
            var s = new OpStamp { OpId = 2, Step = 1, Kind = StepKind.Convoy, Alert = 2 };
            Assert.AreEqual("FOUNDRY BELT · Convoy", PauseScreen.WhereLine(Plain(2), s));
        }

        [Test]
        public void InOpTwo_ThePauseNeverPrintsTheOldPerLevelName()
        {
            var s = new OpStamp { OpId = 2, Step = 0, Kind = StepKind.Strike, Alert = 2 };
            var line = PauseScreen.WhereLine(Plain(2), s);
            StringAssert.DoesNotContain(DropSplash.DistrictName(2), line);
            StringAssert.EndsWith("Sabotage", line);
        }

        [Test]
        public void InFirstLight_ThePauseNamesTheUndercityAndFirstLight()   // GDD-D210; kr0 2026-12-02: First Light is its own mission kind
        {
            var s = new OpStamp { OpId = Ops.FirstLight, Step = 0, Kind = StepKind.FirstLight, Alert = 1 };
            Assert.AreEqual("UNDERCITY · First Light", PauseScreen.WhereLine(Plain(1), s));
            Assert.AreEqual("UNDERCITY · Uplink raid", PauseScreen.WhereLine(Plain(1), new OpStamp { OpId = Ops.FirstLight, Step = 2, Kind = StepKind.Uplink, Alert = 1 }), "op 1's Uplink raid");
        }

        [Test]
        public void OutsideAnOp_ThePausePrintsTheDistrictAlone()
        {
            Assert.AreEqual("UNDERCITY", PauseScreen.WhereLine(Plain(3), OpStamp.None));
        }
    }
}
