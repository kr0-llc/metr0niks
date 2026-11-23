using Hardlight.Dev;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests.Dev
{
    // Op 2 playthrough quick fix (2026-11-21): `op next` moves a dev campaign's op on by hand (TDD-D50: a dev campaign banks no mission). One rule per test.
    public class DevOpNextTests
    {
        [Test] public void OpNext_MovesAnOpStepOnWithNothingBanked_AndTheCampaignStaysDev()
        {
            var c = new Campaign(CampaignSave.NewCampaign(7)); c.Progress.Take(1); Assert.IsNull(c.StartOp(2, 7)); c.MarkDev();
            c.Save.Bank = 40; int bank = c.Save.Bank;
            string line = DevConsole.AdvanceOpStep(c, out bool done);
            Assert.IsFalse(done); Assert.AreEqual(1, c.Progress.Step); StringAssert.Contains("step 2", line);
            Assert.IsTrue(c.AtRestStop, "step 2 is an Unknown stop"); Assert.AreEqual(1, c.Progress.Checkpoint, "a stop is checkpointed");
            DevConsole.AdvanceOpStep(c, out done); Assert.AreEqual(2, c.Progress.Step, "leaving the stop moves on");
            Assert.AreEqual(bank, c.Save.Bank, "nothing banked"); Assert.IsTrue(c.Save.Dev, "TDD-D50: still a dev campaign");
        }

        [Test] public void OpNext_PastTheLastStep_EndsTheOp()
        {
            var c = new Campaign(CampaignSave.NewCampaign(7)); c.Progress.Take(1); Assert.IsNull(c.StartOp(2, 7)); c.MarkDev();
            bool done = false; int n = 0;
            while (!done && n++ < 20) DevConsole.AdvanceOpStep(c, out done);
            Assert.IsTrue(done); Assert.IsFalse(c.Progress.InOp);
        }
    }
}
