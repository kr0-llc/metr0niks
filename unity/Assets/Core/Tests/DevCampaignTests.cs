using NUnit.Framework;

namespace Metr0niks.Core.Tests
{
    // TDD-D50 (Accepted, kr0 2026-11-19; exploit-hunter EX-1): a campaign a dev console command edited carries a dev mark that nothing
    // but a new campaign clears. One rule per test.
    public class DevCampaignTests
    {
        static readonly RulesProfile P = RulesProfile.Default;
        static Campaign Dev() { var c = new Campaign(CampaignSave.NewCampaign(4242), P); c.MarkDev(); return c; }
        static RaidResult Haul(int scrap) => new RaidResult { Scrap = scrap, Taken = 10f, MaxArmor = 100f, Present = true };

        [Test] public void MarkDev_SetsTheSaveField()
        {
            var c = new Campaign(CampaignSave.NewCampaign(7), P);
            Assert.IsFalse(c.IsDev); Assert.IsFalse(c.Save.Dev);
            c.MarkDev();
            Assert.IsTrue(c.IsDev); Assert.IsTrue(c.Save.Dev);
        }

        [Test] public void ANewCampaign_StartsClean() => Assert.IsFalse(CampaignSave.NewCampaign(7).Dev);

        [Test] public void TheMark_SurvivesAnExtract()
        {
            var c = Dev(); c.BeginRaid(77); c.Advance(Haul(30));
            Assert.IsTrue(c.Save.Dev);
        }

        [Test] public void TheMark_SurvivesADeath()
        {
            var c = Dev(); c.Save.Level = 3; c.Save.Highest = 3; c.BeginRaid(77); c.Lose();
            Assert.IsTrue(c.Save.Dev);
        }

        [Test] public void TheMark_SurvivesAFinishedClimb()
        {
            var c = Dev(); c.Save.Level = P.MaxLevel; c.Save.Highest = P.MaxLevel; c.BeginRaid(77); c.Advance(Haul(5));
            Assert.AreEqual(1, c.Save.Level, "the climb is complete"); Assert.IsTrue(c.Save.Dev);
        }

        [Test] public void TheMark_SurvivesLeavingAnOp()
        {
            var c = Dev();
            Assert.IsNull(c.StartOp(Ops.FirstLight, 99)); Assert.IsNull(c.LeaveOp());
            Assert.IsTrue(c.Save.Dev);
        }

        [Test] public void TheMark_SurvivesTheResumeCode()
        {
            var c = Dev();
            Assert.IsNull(CampaignCode.Decode(CampaignCode.Encode(c.Save), P, out var back));
            Assert.IsTrue(back.Dev);
        }

        [Test] public void ADevSave_PassesValidate() => Assert.IsNull(Dev().Save.Validate(P));

        [Test] public void TheJsonSave_KeepsTheMark_AndAnOldFileReadsClean()
        {
            var c = Dev();
            var json = UnityEngine.JsonUtility.ToJson(c.Save);
            Assert.IsTrue(UnityEngine.JsonUtility.FromJson<CampaignSave>(json).Dev);
            var old = UnityEngine.JsonUtility.FromJson<CampaignSave>(json.Replace(",\"Dev\":true", ""));
            Assert.IsFalse(old.Dev, "a save from before TDD-D50 has no field and reads clean (no version bump)");
            Assert.AreEqual(CampaignSave.CurrentVersion, old.Version);
        }
    }
}
