using Hardlight.Runtime;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // kr0 playtest 2026-12-02: First Light's SCOUT shows the Netsight key hint until Netsight opens.
    public class HardlightScoutHintTests
    {
        [Test] public void ScoutShowsTheNetsightKeyHint_UntilNetsightOpens_AndTheStripNeverNamesHiddenCameras()
        {
            var r = new Raid(RaidSpec.FirstLightTraining(1), 77, 1); r.Dev.God = true;
            var none = new PilotInput[1];
            for (int t = 0; t < 12; t++) { r.Step(none); r.Events.Clear(); }
            Assert.IsNull(Ui_ScoutTip(r), "not before SCOUT");
            r.SkipTutorial(); for (int t = 0; t < 12; t++) { r.Step(none); r.Events.Clear(); }
            Assert.AreEqual(FlPhase.Scout, r.FlPhase);
            Assert.AreEqual(TipId.Netsight, Ui_ScoutTip(r)); Assert.AreEqual("CHECK NETSIGHT", Hardlight.Runtime.Ui.ObjectiveStrip.Line(r));
            var m = r.Mechs[0]; var net = new PilotInput[1]; net[0] = PilotInput.Make(0, 0, m.X + 40, m.Y + 4, m.Z, PilotInput.Netsight);
            for (int t = 0; t < 12; t++) { r.Step(net); r.Events.Clear(); }
            Assert.IsNull(Ui_ScoutTip(r), "gone once Netsight has opened"); Assert.AreEqual("LEAVE NETSIGHT", Hardlight.Runtime.Ui.ObjectiveStrip.Line(r), "kr0 2026-12-02: open, the strip says leave");
            for (int t = 0; t < 12; t++) { r.Step(none); r.Events.Clear(); }
            StringAssert.StartsWith("DESTROY", Hardlight.Runtime.Ui.ObjectiveStrip.Line(r));
        }
        static TipId? Ui_ScoutTip(Raid r) => Hardlight.Runtime.Ui.ControlHint.ScoutTip(r);
    }
}
