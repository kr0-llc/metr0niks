using System.Linq;
using Hardlight.Runtime;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // Op 2 playthrough quick fixes (2026-11-21): report wording and the dev op step. One rule per test; no scene.
    public class HardlightOp2QuickFixTests
    {
        static ReportScreen.Snap Snap(int scrapKills = 31) => new ReportScreen.Snap { Total = new WaveStats { KillsWalker = 5, ScrapKills = scrapKills }, Carried = scrapKills };

        [Test] public void AStrikeExtract_WithPayNoLineHolds_ShowsPayNotDevNotBanked()
        {
            var r = ReportScreen.Receipt(Snap(31), 31 + 75, 0, 0);   // the bank took the charges' and the quiet bonus' 75 on top of the kills
            Assert.IsFalse(r.NotBanked, "a real extract is not a dev mission");
            Assert.IsFalse(r.Lines.Any(l => l.Label == PlayerWords.NotBanked));
            var pay = r.Lines.Single(l => l.Label == PlayerWords.MissionPayLine);
            Assert.AreEqual("+75", pay.Value); Assert.AreEqual(106, ReportScreen.Sum(r), "the receipt adds up to what the bank took");
        }

        [Test] public void ADevRaid_ThatBankedLess_StillSaysNotBanked()
        {
            var r = ReportScreen.Receipt(Snap(31), 0, 0, 0);
            Assert.IsTrue(r.NotBanked); Assert.IsTrue(r.Lines.Any(l => l.Label == PlayerWords.NotBanked));
        }

        [Test] public void ASweepsSmallerShare_OnAFairCampaign_SaysSweepShare_NotDev()
        {
            var r = ReportScreen.Receipt(Snap(31), 16, 0, 0, 0, 0, devMission: false);
            Assert.IsFalse(r.NotBanked, "the BANKED stamp stays");
            Assert.IsFalse(r.Lines.Any(l => l.Label == PlayerWords.NotBanked));
            Assert.AreEqual("−15", r.Lines.Single(l => l.Label == PlayerWords.SweepShareLine).Value);
            Assert.AreEqual(16, ReportScreen.Sum(r));
        }

        [Test] public void TheContinueButton_NamesWhereItGoes()
        {
            Assert.AreEqual(PlayerWords.ToCityMap, ReportScreen.ContinueLabel(true, false));
            Assert.AreEqual(PlayerWords.ToStop, ReportScreen.ContinueLabel(false, true));
            Assert.AreEqual(PlayerWords.BackToGarage, ReportScreen.ContinueLabel(false, false));
            StringAssert.DoesNotContain("GARAGE", PlayerWords.ToStop);
        }

        [Test] public void AnOpDeath_SaysOpLost_AndNamesTheStopItWasRevealedAs()
        {
            var c = new Campaign(CampaignSave.NewCampaign(7)); c.Progress.Take(1); Assert.IsNull(c.StartOp(2, 7));
            c.Progress.Step = 1;   // back at the first Unknown stop (the checkpoint)
            var stamp = new OpStamp { OpId = 2, Step = 2, Kind = StepKind.Strike, Alert = 2 };
            var d = ReportScreen.OpDestroyedLines(Snap(), stamp, 1, 50, camp: c);
            StringAssert.StartsWith("OP LOST · BACK TO STEP 2 ", d.reached);   // GDD-D158: the op is lost; the naming still holds for any step
            StringAssert.DoesNotContain("UNKNOWN", d.reached);
            var t = Stops.TypeAt(c.Progress.OpSeed, c.Progress.Run, Ops.Get(2).Route, 1);
            if (t.HasValue) StringAssert.Contains(Stops.Title(t.Value), d.reached);
        }

        [Test] public void ADestroyedTruck_SaysTruckLost_NotMechDestroyed()
        {
            Assert.AreEqual(PlayerWords.TruckLost, ReportScreen.DestroyedWordFor(true));
            Assert.AreEqual(PlayerWords.MechDestroyed, ReportScreen.DestroyedWordFor(false));
            Assert.AreEqual(PlayerWords.TruckLost, ReportScreen.ReceiptTitle(false, true, true), "a dev death's receipt too");
            var r = new Raid(77, 1, false, HlTune.Seed, HlTune.MechSpeed, null, 2);
            r.Truck = new ConvoyTruck { Alive = false }; r.State = RaidState.Lost;
            Assert.IsTrue(ReportScreen.Snapshot(r, 0).TruckLost);
            r.Truck = null;
            Assert.IsFalse(ReportScreen.Snapshot(r, 0).TruckLost, "a mech death with no truck stays MECH DESTROYED");
        }
    }
}
