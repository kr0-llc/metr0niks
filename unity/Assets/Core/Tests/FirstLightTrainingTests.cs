using Metr0niks.Core;
using NUnit.Framework;

namespace Metr0niks.Core.Tests
{
    // GDD-D213 (4): First Light trains only a solo pilot's first First Light (op 1, step 0), never on a Sweep, until the Trained bit is set (the beats
    // done or skipped, or a training run lost). The bit is part of Opening.All (a save from before the opening has played past it) and not of
    // SkipBits (tests and the QA run jump past the garage beats with it, never the training). GDD-D249: CO-OP opens only once Done. One rule per test.
    public class FirstLightTrainingTests
    {
        [Test] public void ASoloFirstFirstLight_Trains() => Assert.IsTrue(Opening.Trains(0, true, 1, 0, false));
        [Test] public void Coop_NeverTrains() => Assert.IsFalse(Opening.Trains(0, false, 1, 0, false));
        [Test] public void ASweep_NeverTrains() => Assert.IsFalse(Opening.Trains(0, true, 1, 0, true));
        [Test] public void AnotherStep_NeverTrains() => Assert.IsFalse(Opening.Trains(0, true, 1, 2, false));
        [Test] public void AnotherOp_NeverTrains() => Assert.IsFalse(Opening.Trains(0, true, 2, 0, false));
        [Test] public void OnceTrained_FirstLightPlaysPlain() => Assert.IsFalse(Opening.Trains(Opening.Trained, true, 1, 0, false));
        [Test] public void All_HoldsTheTrainedBit() => Assert.IsTrue(Opening.Has(Opening.All, Opening.Trained));
        [Test] public void SkipBits_LeaveTheTrainedBitClear() => Assert.IsFalse(Opening.Has(Opening.SkipBits, Opening.Trained));
        [Test] public void TheTrainedBit_SharesNoBitWithTheGarageBeats() => Assert.AreEqual(0, (Opening.Intro | Opening.GarageMet | Opening.FrameEquipped | Opening.EquipSaid | Opening.PowersMet | Opening.CalAll | Opening.DaoMet) & Opening.Trained);

        // QA-5 (2026-11-30): the console's `freshsave` trains like the title's NEW CAMPAIGN, past the garage beats it skips
        [Test] public void AConsoleFreshCampaign_Trains() => Assert.IsTrue(Opening.Trains(Opening.ConsoleFresh, true, 1, 0, false));
        [Test] public void AConsoleFreshCampaign_HasTheGarageBeatsDone() => Assert.IsTrue(Opening.GarageDone(Opening.ConsoleFresh) && Opening.Has(Opening.ConsoleFresh, Opening.Intro | Opening.DaoMet));

        // GDD-D249: the onboarding is Done only with the garage beats and the training; a fresh player campaign (0) and the console's are not
        [Test] public void AFreshCampaign_IsNotDone() => Assert.IsFalse(Opening.Done(0));
        [Test] public void TheGarageBeatsAlone_AreNotDone() => Assert.IsFalse(Opening.Done(Opening.SkipBits | Opening.DaoMet));
        [Test] public void AConsoleFreshCampaign_IsNotDone() => Assert.IsFalse(Opening.Done(Opening.ConsoleFresh));
        [Test] public void TheGarageBeatsAndTheTraining_AreDone() => Assert.IsTrue(Opening.Done(Opening.SkipBits | Opening.Trained));
        [Test] public void AStandInCampaign_IsDone() => Assert.IsTrue(Opening.Done(new Campaign(CampaignSave.NewCampaign(1)).Save.Opening));

        [Test] public void MarkingTheBit_EndsTraining()
        {
            var c = new Campaign(CampaignSave.NewCampaign(1)); c.Save.Opening = 0;
            Assert.IsTrue(Opening.Trains(c.Save.Opening, true, 1, 0, false));
            c.MarkOpening(Opening.Trained);
            Assert.IsFalse(Opening.Trains(c.Save.Opening, true, 1, 0, false));
        }
    }
}
