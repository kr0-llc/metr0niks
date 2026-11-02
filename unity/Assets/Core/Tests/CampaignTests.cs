using System;
using NUnit.Framework;

namespace Metr0niks.Core.Tests
{
    // The garage, wear, climb and save rules, once per profile.
    [TestFixtureSource(typeof(TestProfiles), nameof(TestProfiles.All))]
    public class CampaignTests
    {
        readonly RulesProfile P;
        public CampaignTests(RulesProfile profile) { P = profile; }

        Campaign Fresh(int bank = 0) { var s = CampaignSave.NewCampaign(7); s.Bank = bank; return new Campaign(s, P); }

        // ---- parts and stats

        [Test]
        public void TheStarterLoadoutLandsOnTheBaselines()
        {
            var s = Loadout.Starter().Derive(P);
            Assert.AreEqual(P.MechArmor, s.MaxArmor, 1e-4f);
            Assert.AreEqual(1f, s.TopSpeedMul, 1e-5f);
            Assert.AreEqual(P.HeatDrain, s.Drain, 1e-4f);
            Assert.AreEqual(P.ScrapMagnet, s.Magnet);
            Assert.AreEqual(P.DashCooldown, s.DashCooldown);
        }

        [Test]
        public void APartCostsItsGddPriceTimesTheScale_AndTheMagnetPartPullsFurther()
        {
            foreach (var p in Parts.All) Assert.AreEqual((int)Math.Round(p.Cost * P.PriceScale), Parts.Price(p, P), p.Id);
            var l = Loadout.Starter(); l.Fitted[(int)Slot.Shoulder] = "magnet";
            Assert.AreEqual(P.MagnetPartRange, l.Derive(P).Magnet);
        }

        [Test]
        public void AnUpgradeAddsTheProfilesDamageStepPerMk()
        {
            var c = Fresh(300);
            Assert.AreEqual(1f, c.ToLoadout().Derive(P).GunUp);
            Assert.IsNull(c.Upgrade("minigun"));
            Assert.AreEqual(1f + P.UpgradeDmg, c.ToLoadout().Derive(P).GunUp, 1e-5f);
            Assert.IsNull(c.Upgrade("minigun"));
            Assert.AreEqual("already Mk III", c.Upgrade("minigun"));
        }

        // ---- buying and repairing

        [Test]
        public void BuyingCostsThePriceAndFitsThePart()
        {
            int price = Parts.Price(Parts.Get("shotgun"), P);
            var c = Fresh(price - 1);
            Assert.AreEqual("not enough scrap", c.Buy("shotgun"));
            c.Save.Bank = price + 5;
            Assert.IsNull(c.Buy("shotgun"));
            Assert.AreEqual(5, c.Save.Bank);
            Assert.AreEqual("shotgun", c.FittedIn(Slot.ArmR));
            Assert.AreEqual("already owned", c.Buy("shotgun"));
        }

        [Test]
        public void RepairAllChargesTheRarityRateOfThePriceTimesWear()
        {
            var c = Fresh(300); c.Buy("shotgun");
            c.Owned("shotgun").Wear = 0.5f;
            var part = Parts.Get("shotgun");
            int expected = (int)Math.Ceiling(Parts.Price(part, P) * 0.5 * Parts.RepairRate(part.Rarity) - 1e-4);
            Assert.AreEqual(expected, c.RepairAllPrice());
            int before = c.Save.Bank;
            Assert.AreEqual(expected, c.RepairAll());
            Assert.AreEqual(before - expected, c.Save.Bank); Assert.AreEqual(0f, c.Owned("shotgun").Wear);
        }

        // ---- the climb

        [Test]
        public void AnExtractBanksTheScrapWearsThePartsAndClimbsALevel()
        {
            var c = Fresh(300); c.Buy("shotgun");
            int bank = c.Save.Bank;
            c.Advance(new RaidResult { Scrap = 40, Taken = 50f, MaxArmor = 100f, Overtime = true, BestCombo = 3 });
            Assert.AreEqual(bank + 40, c.Save.Bank);
            Assert.AreEqual(P.WearShare * 50f / 100f, c.Owned("shotgun").Wear, 1e-5f);
            Assert.AreEqual(0f, c.Owned("pile").Wear, "a starter part never wears");
            Assert.AreEqual(2, c.Save.Level); Assert.AreEqual(1, c.Save.Records.Overtimes); Assert.AreEqual(3, c.Save.Records.BestCombo);
        }

        [Test]
        public void ExtractingTheLastLevelCompletesTheClimb_AndBankStopsAtTheCap()
        {
            var c = Fresh(P.MaxBank - 10); c.Save.Level = P.MaxLevel; c.Save.Highest = P.MaxLevel;
            c.Advance(new RaidResult { Scrap = 500, MaxArmor = 100f });
            Assert.AreEqual(1, c.Save.Level); Assert.AreEqual(1, c.Save.Records.ClimbsComplete);
            Assert.AreEqual(P.MaxBank, c.Save.Bank);
        }

        [Test]
        public void ADeathDropsTheClimbToTheResetLevelAndKeepsTheBank()
        {
            var c = Fresh(100); c.Save.Level = P.MaxLevel; c.Save.Highest = P.MaxLevel;
            c.Lose();
            Assert.AreEqual(Math.Min(P.DeathResetLevel, P.MaxLevel), c.Save.Level);
            Assert.AreEqual(100, c.Save.Bank); Assert.AreEqual(1, c.Save.Records.Deaths);
        }

        // ---- save and seed

        [Test]
        public void ValidateRejectsEveryRangeThatIsOutsideTheProfile()
        {
            Assert.IsNull(CampaignSave.NewCampaign(7).Validate(P));
            var s = CampaignSave.NewCampaign(7); s.Level = P.MaxLevel + 1; Assert.IsNotNull(s.Validate(P));
            s = CampaignSave.NewCampaign(7); s.Bank = P.MaxBank + 1; Assert.IsNotNull(s.Validate(P));
            s = CampaignSave.NewCampaign(7); s.Highest = P.MaxLevel + 1; Assert.IsNotNull(s.Validate(P));
            s = CampaignSave.NewCampaign(0); Assert.IsNotNull(s.Validate(P), "seed 0 is out of range");
        }

        [Test]
        public void AReplayCodeCarriesTheSeedAndALevelUpToTheProfilesMax()
        {
            Assert.IsTrue(SeedCode.TryParseCode(P, " 1234-L" + P.MaxLevel + " ", out int seed, out int level));
            Assert.AreEqual(1234, seed); Assert.AreEqual(P.MaxLevel, level);
            Assert.IsTrue(SeedCode.TryParseCode(P, "1234-L" + (P.MaxLevel + 1), out _, out level)); Assert.AreEqual(0, level, "past the max it is just text");
            Assert.IsFalse(SeedCode.TryParseCode(P, "  ", out _, out _));
        }

        [Test]
        public void SamePlanForTheSameSeedAndLevel_NeverTheSameContractTwiceRunning()
        {
            var a = LevelPlan.For(99, 3); var b = LevelPlan.For(99, 3);
            Assert.AreEqual(a.Contract, b.Contract); Assert.AreEqual(a.Condition, b.Condition); Assert.AreEqual(a.Twist, b.Twist);
            for (int s = 1; s < 30; s++) Assert.AreNotEqual(LevelPlan.For(s, 1).Contract, LevelPlan.For(s, 2).Contract);
            Assert.AreEqual(P.ContractSpans, LevelPlan.Goal(P, Contract.BringItDown));
            Assert.AreEqual(P.ComboMax, LevelPlan.Goal(P, Contract.FullCombo));
        }
    }
}
