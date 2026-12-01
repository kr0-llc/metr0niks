using NUnit.Framework;

namespace Metr0niks.Core.Tests
{
    // GDD-D234 (kr0 2026-12-01, "whole op timer"): OpProgress.OpTicks in the campaign save (version 15). JsonUtility keeps this file in the
    // Unity tier; the timer's rules are in OpTimerTests (sim tier).
    public class OpTimerSaveTests
    {
        static readonly RulesProfile P = RulesProfile.Default;
        const int Min = 60 * 60;

        [SetUp] public void BuildEveryKind() { Ops.BuildEverything(); Stops.ChapelOnly(); }
        [TearDown] public void ShipTheTables() { Ops.ResetBuilt(); Stops.ResetBuilt(); }

        static Campaign AtOp1Uplink(int libTicks)
        {
            var c = new Campaign(CampaignSave.NewCampaign(7), P); Assert.IsNull(c.StartOp(1));
            Assert.IsTrue(c.EndOpTime(1, libTicks));
            var op = c.CurrentOp;
            Assert.IsNull(c.CompleteRaid(new RaidResult { MaxArmor = 100f, ArmorEnd = 60f, Present = true, OpId = op.Id, OpStep = 0, Kind = op.Route[0] }));
            Assert.IsNull(c.LeaveRestStop()); Assert.AreEqual(StepKind.Uplink, c.CurrentStep); return c;
        }

        [Test] public void TheSave_RoundTripsTheTimer()
        {
            var c = AtOp1Uplink(5 * Min + 17);
            var back = UnityEngine.JsonUtility.FromJson<CampaignSave>(UnityEngine.JsonUtility.ToJson(c.Save)); back.Migrate();
            Assert.AreEqual(5 * Min + 17, back.OpState.OpTicks); Assert.IsNull(back.Validate(P));
        }

        [Test] public void AVersion14Save_LoadsWithTheTimerAtZero()
        {
            var c = AtOp1Uplink(5 * Min);
            var json = UnityEngine.JsonUtility.ToJson(c.Save).Replace("\"Version\":" + CampaignSave.CurrentVersion, "\"Version\":14").Replace(",\"OpTicks\":" + (5 * Min), "");
            StringAssert.DoesNotContain("OpTicks", json);
            var old = UnityEngine.JsonUtility.FromJson<CampaignSave>(json); old.Migrate();
            Assert.AreEqual(CampaignSave.CurrentVersion, old.Version); Assert.AreEqual(0, old.OpState.OpTicks); Assert.IsNull(old.Validate(P));
        }

    }
}
