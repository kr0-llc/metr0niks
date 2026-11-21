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
            Assert.AreEqual("<b>ALERT 2</b> · FOUNDRY BELT · Convoy", PauseScreen.WhereLine(Plain(2), s));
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
        public void InFirstLight_ThePauseNamesTheUndercityAndTheUplinkRaid()
        {
            var s = new OpStamp { OpId = Ops.FirstLight, Step = 0, Kind = StepKind.Uplink, Alert = 1 };
            Assert.AreEqual("<b>ALERT 1</b> · UNDERCITY · Uplink raid", PauseScreen.WhereLine(Plain(1), s));
        }

        [Test]
        public void OutsideAnOp_ThePausePrintsTheDistrictAlone()
        {
            Assert.AreEqual("<b>ALERT 3</b> · UNDERCITY", PauseScreen.WhereLine(Plain(3), OpStamp.None));
        }
    }
}
