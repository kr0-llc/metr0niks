using System;
using System.Linq;
using NUnit.Framework;

namespace Metr0niks.Core.Tests
{
    // Pack A of the Hardlight item plan (decisions/2026-11-02-hardlight-phase-2-plan.md, A2): the parts table, the sources and
    // the unlock rules, once per profile. The sim effects are tested in Hardlight.Tests/HardlightItemTests.cs.
    [TestFixtureSource(typeof(TestProfiles), nameof(TestProfiles.All))]
    public class ItemPartTests
    {
        readonly RulesProfile P;
        public ItemPartTests(RulesProfile profile) { P = profile; }

        static readonly string[] PackA = { "rail", "plasma", "mortar", "vent", "nanite", "mk2", "winch" };

        Campaign Fresh(int bank = 0) { var s = CampaignSave.NewCampaign(7); s.Bank = bank; return new Campaign(s, P); }
        // Plays level L out: the climb goes up one level (and finishing the last level goes back to 1 with a finished climb).
        static void Extract(Campaign c) => c.Advance(new RaidResult { Scrap = 0, MaxArmor = 100 });

        [Test]
        public void PackA_HasTheGddNumbers()
        {
            var plasma = Parts.Get("plasma"); Assert.AreEqual((Slot.ArmL, Rarity.Rare, 45), (plasma.Slot, plasma.Rarity, plasma.Cost));
            Assert.AreEqual((5f, 12f, 20f), (plasma.Power, plasma.Weight, plasma.Heat)); Assert.AreEqual(HeavyKind.Plasma, plasma.Heavy); Assert.IsNull(plasma.Gun, "the cutter is a heavy now, not a light gun");
            var rail = Parts.Get("rail"); Assert.AreEqual((Slot.ArmR, Rarity.Epic, 110), (rail.Slot, rail.Rarity, rail.Cost));
            Assert.AreEqual((15f, 22f, -4f, 15f), (rail.Power, rail.Weight, rail.Speed, rail.Heat)); Assert.AreEqual(GunKind.Rail, rail.Gun);
            var winch = Parts.Get("winch"); Assert.AreEqual((Slot.ArmL, Rarity.Rare, 55), (winch.Slot, winch.Rarity, winch.Cost));
            Assert.AreEqual(16f, winch.Weight); Assert.AreEqual(HeavyKind.Winch, winch.Heavy);
            var mortar = Parts.Get("mortar"); Assert.AreEqual((Slot.Shoulder, Rarity.Epic, 100), (mortar.Slot, mortar.Rarity, mortar.Cost));
            Assert.AreEqual((5f, 24f, -4f, 0f), (mortar.Power, mortar.Weight, mortar.Speed, mortar.Heat)); Assert.AreEqual(ActiveKind.Mortar, mortar.Active);
            var vent = Parts.Get("vent"); Assert.AreEqual((Slot.Shoulder, Rarity.Rare, 40), (vent.Slot, vent.Rarity, vent.Cost));
            Assert.AreEqual((10f, -15f), (vent.Weight, vent.Heat)); Assert.AreEqual(ActiveKind.FlashVent, vent.Active);
            var nanite = Parts.Get("nanite"); Assert.AreEqual((Slot.Core, Rarity.Epic, 95), (nanite.Slot, nanite.Rarity, nanite.Cost));
            Assert.AreEqual((10f, 8f), (nanite.Weight, nanite.Heat)); Assert.IsTrue(nanite.Nanite);
            var mk2 = Parts.Get("mk2"); Assert.AreEqual((Slot.Reactor, Rarity.Rare, 60), (mk2.Slot, mk2.Rarity, mk2.Cost));
            Assert.AreEqual((15f, 6f, 8f, 10f), (mk2.Power, mk2.Speed, mk2.Weight, mk2.Heat));
        }

        [Test]
        public void EveryPackAPart_HasAVerbACostInItsRarityBandAndASynergyLane()
        {
            foreach (var id in PackA)
            {
                var p = Parts.Get(id);
                Assert.IsFalse(string.IsNullOrWhiteSpace(p.Verb), id + " verb");
                Assert.AreNotEqual(Lanes.None, p.Lanes, id + " lane");
                Assert.That(p.Cost, p.Rarity == Rarity.Common ? Is.InRange(15, 30) : p.Rarity == Rarity.Rare ? Is.InRange(25, 90) : Is.InRange(95, 140), id + " cost band");
                Assert.AreEqual((int)Math.Round(p.Cost * P.PriceScale), Parts.Price(p, P), id + " price follows the profile");
            }
        }

        [Test]
        public void EverySynergyLaneButNetsightHasThreeOrMoreParts()
        {
            foreach (var lane in new[] { Lanes.Heat, Lanes.Timing, Lanes.City, Lanes.Swarm })
                Assert.GreaterOrEqual(Parts.All.Count(p => (p.Lanes & lane) != 0), 3, lane.ToString());
        }

        [Test]
        public void EveryPackAPartHasADistinctSource_AndOnlyCrateAndBlueprintPartsAreHeldBack()
        {
            Assert.AreEqual(PartSource.Shop, Parts.Get("plasma").Source); Assert.AreEqual(PartSource.Shop, Parts.Get("vent").Source); Assert.AreEqual(PartSource.Shop, Parts.Get("mk2").Source);
            Assert.AreEqual(PartSource.Blueprint, Parts.Get("winch").Source); Assert.AreEqual(PartSource.Blueprint, Parts.Get("rail").Source); Assert.AreEqual(PartSource.Blueprint, Parts.Get("mortar").Source);
            Assert.AreEqual(PartSource.Crate, Parts.Get("nanite").Source);
            CollectionAssert.AreEqual(new[] { "nanite" }, Parts.OfSource(PartSource.Crate).Select(p => p.Id));
        }

        [Test]
        public void ASaveWithThePlasmaCutterOnArmR_MovesItToArmL()
        {
            var s = CampaignSave.NewCampaign(7); s.Owned.Add(new OwnedPart { Id = "plasma" });
            s.Fitted[(int)Slot.ArmR] = "plasma";
            s.Migrate();
            Assert.AreEqual("plasma", s.Fitted[(int)Slot.ArmL]); Assert.AreEqual("minigun", s.Fitted[(int)Slot.ArmR]);
            Assert.IsNull(s.Validate(P), "the migrated save is valid");
        }

        [Test]
        public void TheStatsReachTheLoadout()
        {
            MechStats Of(string id) { var l = Loadout.Starter(); l.Fitted[(int)Parts.Get(id).Slot] = id; return l.Derive(P); }
            Assert.AreEqual(HeavyKind.Plasma, Of("plasma").Heavy); Assert.AreEqual(GunKind.Minigun, Of("plasma").Gun, "the cutter leaves the Arm-R minigun alone"); Assert.AreEqual(GunKind.Rail, Of("rail").Gun);
            Assert.AreEqual(HeavyKind.Pile, Of("rail").Heavy, "the rail rifle leaves the Arm-L pile-bunker alone"); Assert.AreEqual(GunKind.Minigun, Of("winch").Gun, "the winch leaves the Arm-R minigun alone");
            Assert.AreEqual(HeavyKind.Winch, Of("winch").Heavy);
            Assert.AreEqual(ActiveKind.Mortar, Of("mortar").Active); Assert.AreEqual(ActiveKind.FlashVent, Of("vent").Active);
            Assert.IsTrue(Of("nanite").Nanite); Assert.IsFalse(Loadout.Starter().Derive(P).Nanite);
            Assert.AreEqual(ActiveKind.None, Loadout.Starter().Derive(P).Active);
            Assert.AreEqual(1.15f, Of("mk2").AtbRate, 1e-5f, "power +15 is the ATB rate");
            Assert.AreEqual(115f, Of("rail").Power, 1e-4f);
            Assert.AreEqual(108f, Of("rail").Weight, 1e-4f);
        }

        [Test]
        public void TheShoulderActivesAndWinchAreWeapons_AndTheyUpgradeLikeOne()
        {
            var c = Fresh(500);
            foreach (var id in new[] { "winch", "mortar", "vent" }) Assert.IsTrue(Parts.Get(id).IsWeapon, id);
            Assert.IsFalse(Parts.Get("nanite").IsWeapon); Assert.IsFalse(Parts.Get("mk2").IsWeapon);
            c.Save.Highest = P.MaxLevel; c.Save.Records.ClimbsComplete = 1;
            Assert.IsNull(c.Buy("mortar")); Assert.IsNull(c.Upgrade("mortar"));
            Assert.AreEqual(1f + P.UpgradeDmg, c.ToLoadout().Derive(P).ActiveUp, 1e-5f);
            c.Salvage("nanite"); c.Buy("nanite"); Assert.AreEqual("only weapons upgrade", c.Upgrade("nanite"));
        }

        [Test]
        public void ShopPartsAppearAtTheirLevel_BlueprintsAfterTheirLevelIsExtracted()
        {
            var c = Fresh(1000);
            Assert.IsTrue(c.Unlocked("plasma")); Assert.IsTrue(c.Unlocked("vent")); Assert.IsTrue(c.Unlocked("shotgun"));
            Assert.IsFalse(c.Unlocked("mk2"), "Mk2 is on sale from the level-2 climb");
            Assert.AreEqual("locked", c.Buy("mk2")); Assert.IsFalse(c.CanBuy("mk2"));
            Assert.IsFalse(c.Unlocked("winch")); Assert.IsFalse(c.Unlocked("rail")); Assert.IsFalse(c.Unlocked("mortar")); Assert.IsFalse(c.Unlocked("nanite"));
            int extracted = 0;
            for (int lv = 1; lv <= P.MaxLevel; lv++)
            {
                Extract(c); extracted = lv;
                bool reachedTwo = extracted >= 1;   // reaching level 2 is what puts Mk2 on sale
                Assert.AreEqual(reachedTwo, c.Unlocked("mk2"), $"mk2 after extracting {extracted}");
                int winch = Math.Min(2, P.MaxLevel), rail = Math.Min(3, P.MaxLevel);
                Assert.AreEqual(extracted >= winch, c.Unlocked("winch"), $"winch after extracting {extracted}");
                Assert.AreEqual(extracted >= rail, c.Unlocked("rail"), $"rail after extracting {extracted}");
                Assert.AreEqual(extracted >= rail, c.Unlocked("mortar"), $"mortar after extracting {extracted}");
                Assert.IsFalse(c.Unlocked("nanite"), "nothing but a crate unlocks it");
            }
            Assert.IsNull(c.Buy("winch")); Assert.AreEqual("winch", c.FittedIn(Slot.ArmL));
        }

        [Test]
        public void ADeathNeverTakesABlueprintBack()
        {
            var c = Fresh(1000);
            for (int i = 0; i < Math.Min(3, P.MaxLevel); i++) Extract(c);
            Assert.IsTrue(c.Unlocked("rail")); c.Lose();
            Assert.IsTrue(c.Unlocked("rail"));
        }

        [Test]
        public void ASalvageCrateUnlocksTheCrateParts_ForGood_AndAnExtraOnePaysARefund()
        {
            var c = Fresh(0);
            Assert.AreEqual("locked", c.Buy("nanite"));
            Assert.AreEqual(0, c.GrantSalvage("nanite")); Assert.IsTrue(c.Unlocked("nanite"));
            Assert.AreEqual(0, c.GrantSalvage("plasma"), "only crate parts come from a crate");
            int price = Parts.Price(Parts.Get("nanite"), P);
            c.Save.Bank = price; Assert.IsNull(c.Buy("nanite")); Assert.AreEqual(0, c.Save.Bank);
            int refund = c.GrantSalvage("nanite");
            Assert.AreEqual((int)Math.Round(price * P.SalvageRefund), refund); Assert.AreEqual(refund, c.Save.Bank);
        }

        [Test]
        public void TheExtractCarriesTheCrateIntoTheGarage()
        {
            var c = Fresh(0);
            c.Advance(new RaidResult { Scrap = 10, MaxArmor = 100, Crate = "nanite" });
            Assert.IsTrue(c.Unlocked("nanite")); CollectionAssert.Contains(c.Save.Salvaged, "nanite");
            Assert.IsNull(c.Save.Validate(P));
        }

        [Test]
        public void ASaveRejectsASalvagedPartThatIsNotACratePart()
        {
            var s = CampaignSave.NewCampaign(7); s.Salvaged.Add("plasma");
            Assert.IsNotNull(s.Validate(P));
        }
    }

    static class CampaignTestExt
    {
        public static void Salvage(this Campaign c, string id) => c.GrantSalvage(id);
    }
}
