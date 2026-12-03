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
            Assert.AreEqual(TipId.Netsight, Ui_ScoutTip(r)); Assert.AreEqual(Hardlight.Runtime.Ui.ObjectiveStrip.CheckNetsight, Hardlight.Runtime.Ui.ObjectiveStrip.Line(r));
            var m = r.Mechs[0]; var net = new PilotInput[1]; net[0] = PilotInput.Make(0, 0, m.X + 40, m.Y + 4, m.Z, 0).WithVision(true);   // GDD-D267: vision, then Trace, then leave
            for (int t = 0; t < 12; t++) { r.Step(net); r.Events.Clear(); }
            Assert.IsNull(Ui_ScoutTip(r), "gone once vision is on"); Assert.AreEqual(Hardlight.Runtime.Ui.ObjectiveStrip.TraceCameras, Hardlight.Runtime.Ui.ObjectiveStrip.Line(r));
            var tr = new PilotInput[1]; tr[0] = net[0].WithSlot(HlTune.PingSlot, m.X, m.Y, m.Z);
            r.Step(tr); r.Events.Clear(); for (int t = 0; t < 4; t++) { r.Step(net); r.Events.Clear(); }
            Assert.AreEqual(Hardlight.Runtime.Ui.ObjectiveStrip.LeaveNetsight, Hardlight.Runtime.Ui.ObjectiveStrip.Line(r), "traced: the strip says leave");
            for (int t = 0; t < 12; t++) { r.Step(none); r.Events.Clear(); }
            StringAssert.StartsWith("DESTROY", Hardlight.Runtime.Ui.ObjectiveStrip.Line(r));
        }
        static TipId? Ui_ScoutTip(Raid r) => Hardlight.Runtime.Ui.ControlHint.ScoutTip(r);
    }
}
