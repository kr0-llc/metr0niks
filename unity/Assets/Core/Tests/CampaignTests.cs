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
        public void APartCostsItsGddPriceTimesTheScale()
        {
            foreach (var p in Parts.All) Assert.AreEqual((int)Math.Round(p.Cost * P.PriceScale), Parts.Price(p, P), p.Id);
            Assert.AreEqual(P.ScrapMagnet, Loadout.Starter().Derive(P).Magnet);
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
        public void BuyingCostsThePrice_AndPutsThePartInTheInventory_NotFitted_MarkedNew()
        {
            int price = Parts.Price(Parts.Get("shotgun"), P);
            var c = Fresh(price - 1);
            Assert.AreEqual("not enough scrap", c.Buy("shotgun"));
            c.Save.Bank = price + 5;
            Assert.IsNull(c.Buy("shotgun"));
            Assert.AreEqual(5, c.Save.Bank);
            Assert.IsTrue(c.Owns("shotgun")); Assert.AreEqual("minigun", c.FittedIn(Slot.ArmR), "GDD-D184 (2): buying fits nothing");
            Assert.IsTrue(SalvageRules.IsNew(c.Save, "shotgun"), "marked New");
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
            var c = Fresh(300); c.Buy("shotgun"); c.Fit(Slot.ArmR, "shotgun");   // GDD-D184: a buy goes to the inventory; Spooky J fits it
            int bank = c.Save.Bank;
            c.Advance(new RaidResult { Scrap = 40, Taken = 50f, MaxArmor = 100f, BestCombo = 3 });
            Assert.AreEqual(bank + 40, c.Save.Bank);
            Assert.AreEqual(P.WearShare * 50f / 100f, c.Owned("shotgun").Wear, 1e-5f);
            Assert.AreEqual(0f, c.Owned("pile").Wear, "a starter part never wears");
            Assert.AreEqual(2, c.Save.Level); Assert.AreEqual(3, c.Save.Records.BestCombo);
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

        // ---- selling to Dao (GDD-D184 (3), Proposed): one rule per test

        // The default profile's sell table: 40% of the garage price, rounded down (the row's Shotgun 17, Plasma cutter 31, Rail rifle 76).
        static readonly System.Collections.Generic.Dictionary<string, int> DefaultSellTable = new System.Collections.Generic.Dictionary<string, int>
        {
            { "shotgun", 17 }, { "plasma", 31 }, { "rail", 76 }, { "buster", 63 }, { "winch", 38 }, { "cryo", 20 }, { "mortar", 70 }, { "vent", 28 },
            { "strider", 35 }, { "treads", 48 }, { "composite", 10 }, { "slag", 56 }, { "nanite", 66 }, { "mk2", 42 }, { "mk3", 84 }, { "fusion", 98 },
            { "uplink", 38 },
        };

        [Test]
        public void TheSellPrice_IsFortyPercentOfTheGaragePrice_ForEveryPart()
        {
            foreach (var p in Parts.All)
            {
                if (Parts.IsStarter(p.Id)) continue;
                Assert.AreEqual(Math.Max(1, Parts.Price(p, P) * 40 / 100), Parts.SellPrice(p, 1, 0f, P), p.Id);
                if (P == RulesProfile.Default) { Assert.IsTrue(DefaultSellTable.ContainsKey(p.Id), "the table names " + p.Id); Assert.AreEqual(DefaultSellTable[p.Id], Parts.SellPrice(p, 1, 0f, P), p.Id); }
            }
        }

        [Test]
        public void TheSellPrice_AddsFortyPercentOfTheUpgradeScrap_RoundedDown()
        {
            var rail = Parts.Get("rail");
            int spent = Parts.UpgradePrice(rail, 1, P) + Parts.UpgradePrice(rail, 2, P);
            Assert.AreEqual(spent, Parts.UpgradeSpent(rail, 3, P));
            Assert.AreEqual(Parts.Price(rail, P) * 40 / 100 + spent * 40 / 100, Parts.SellPrice(rail, 3, 0f, P));
            Assert.AreEqual(0, Parts.UpgradeSpent(Parts.Get("slag"), 3, P), "a part that does not upgrade paid nothing for it");
        }

        [Test]
        public void TheSellPrice_LosesTheRepairCostOfItsWear_NeverBelowOne()
        {
            var p = Parts.Get("slag");
            Assert.AreEqual(Parts.Price(p, P) * 40 / 100 - Parts.RepairPrice(p, 0.3f, P), Parts.SellPrice(p, 1, 0.3f, P));
            var epic = Parts.Get("mk3");   // an Epic repairs at 75% of its price: fully worn, the repair is worth more than the 40% sale
            Assert.AreEqual(1, Parts.SellPrice(epic, 1, 1f, P), "a part worn past its value still sells for 1");
        }

        [Test]
        public void Selling_PaysTheBank_TakesThePartOut_AndMarksItSold()
        {
            var c = Fresh(P.MaxBank); c.Buy("rail"); int bank = c.Save.Bank; int price = c.SellPrice("rail");
            Assert.IsNull(c.Sell("rail"));
            Assert.AreEqual(bank + price, c.Save.Bank); Assert.IsFalse(c.Owns("rail")); CollectionAssert.Contains(c.Save.Sold, "rail");
            Assert.IsFalse(SalvageRules.IsNew(c.Save, "rail"), "no New mark left on a sold part");
            Assert.IsNull(c.Buy("rail"), "a sold part can be bought back at full price"); Assert.AreEqual(1, c.Owned("rail").Mk, "at Mk I");
            Assert.IsNull(c.Save.Validate(P));
        }

        [Test]
        public void StarterFittedAndUnownedParts_AreNeverSold()
        {
            var c = Fresh(P.MaxBank); c.Buy("shotgun"); c.Fit(Slot.ArmR, "shotgun"); int bank = c.Save.Bank;
            Assert.AreEqual(Campaign.SellFitted, c.Sell("shotgun"), "fitted");
            Assert.AreEqual(Campaign.SellStarter, c.Sell("minigun"), "a starter part, even off the mech");
            Assert.AreEqual(Campaign.SellStarter, c.Sell("pile"), "a fitted starter part");
            Assert.AreEqual("not owned", c.Sell("rail"));
            Assert.AreEqual("unknown part", c.Sell("supply"), "a Netsight unlock is not a part");
            Assert.AreEqual(bank, c.Save.Bank); Assert.IsTrue(c.Owns("shotgun")); Assert.IsTrue(c.Owns("minigun"));
        }

        [Test]
        public void BuyingThenSelling_NeverProfits_AtTheGarage_AtTheBazaar_OrWithUpgrades()
        {
            foreach (var p in Parts.All)
            {
                if (Parts.IsStarter(p.Id)) continue;
                for (int mk = 1; mk <= (p.IsWeapon ? 3 : 1); mk++)
                {
                    int paid = Parts.Price(p, P) + Parts.UpgradeSpent(p, mk, P);
                    Assert.Less(Parts.SellPrice(p, mk, 0f, P), paid, $"{p.Id} Mk {mk} at the garage");
                    if (System.Linq.Enumerable.Contains(Stops.BazaarWeapons, p.Id))
                        Assert.Less(Parts.SellPrice(p, mk, 0f, P), Stops.BazaarMarkup * Parts.Price(p, P) + Parts.UpgradeSpent(p, mk, P), $"{p.Id} Mk {mk} from the Bazaar");
                }
            }
            var c = Fresh(P.MaxBank); int start = c.Save.Bank;
            Assert.IsNull(c.Buy("rail")); Assert.IsNull(c.Upgrade("rail")); Assert.IsNull(c.Upgrade("rail")); Assert.IsNull(c.Sell("rail"));
            Assert.Less(c.Save.Bank, start, "a full buy, upgrade, sell loop loses scrap");
        }

        [Test]
        public void RepairingBeforeASale_GainsNothing()
        {
            foreach (var p in Parts.All)
            {
                if (Parts.IsStarter(p.Id)) continue;
                foreach (float wear in new[] { 0.05f, 0.2f, 0.5f, 1f })
                {
                    int sellWorn = Parts.SellPrice(p, 1, wear, P), repairThenSell = Parts.SellPrice(p, 1, 0f, P) - Parts.RepairPrice(p, wear, P);
                    Assert.LessOrEqual(repairThenSell, sellWorn, $"{p.Id} at {wear}");
                    if (Parts.Price(p, P) * 40 / 100 - Parts.RepairPrice(p, wear, P) >= 1) Assert.AreEqual(repairThenSell, sellWorn, $"{p.Id} at {wear}: neutral");
                }
            }
        }

        [Test]
        public void ASave_RejectsASoldMarkOnAStarterAnUnknownOrATwicePart()
        {
            var s = CampaignSave.NewCampaign(7); s.Sold.Add("rail"); Assert.IsNull(s.Validate(P));
            s.Sold.Add("rail"); Assert.IsNotNull(s.Validate(P), "twice");
            s = CampaignSave.NewCampaign(7); s.Sold.Add("minigun"); Assert.IsNotNull(s.Validate(P), "a starter");
            s = CampaignSave.NewCampaign(7); s.Sold.Add("flux"); Assert.IsNotNull(s.Validate(P), "not a part");
        }

        [Test]
        public void AVersion11Save_LoadsWithNothingSold()
        {
            var c = Fresh(200); c.Buy("shotgun");
            var json = UnityEngine.JsonUtility.ToJson(c.Save).Replace("\"Version\":" + CampaignSave.CurrentVersion, "\"Version\":11").Replace(",\"Sold\":[]", "").Replace("\"Sold\":[],", "");
            StringAssert.DoesNotContain("Sold", json);
            var old = UnityEngine.JsonUtility.FromJson<CampaignSave>(json); old.Migrate();
            Assert.AreEqual(CampaignSave.CurrentVersion, old.Version); Assert.IsNotNull(old.Sold); Assert.AreEqual(0, old.Sold.Count);
            Assert.IsTrue(old.Owned.Exists(o => o.Id == "shotgun")); Assert.IsNull(old.Validate(P));
        }
    }
}
