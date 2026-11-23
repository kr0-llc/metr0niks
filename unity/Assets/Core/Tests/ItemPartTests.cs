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
        public void EveryPartIsForSaleFromLevelOne_NoBlueprintsNoLevelGate()
        {
            foreach (var p in Parts.All)
            {
                if (Parts.IsStarter(p.Id)) continue;
                var c = Fresh(P.MaxBank);
                Assert.AreEqual(1, c.Save.Highest); Assert.IsTrue(c.CanBuy(p.Id), p.Id);
                Assert.IsNull(c.Buy(p.Id), p.Id); Assert.IsNull(c.Fit(p.Slot, p.Id), p.Id); Assert.AreEqual(p.Id, c.FittedIn(p.Slot));
            }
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
            Assert.IsNull(c.Buy("mortar")); Assert.IsNull(c.Fit(Slot.Shoulder, "mortar")); Assert.IsNull(c.Upgrade("mortar"));
            Assert.AreEqual(1f + P.UpgradeDmg, c.ToLoadout().Derive(P).ActiveUp, 1e-5f);
            c.Buy("nanite"); Assert.AreEqual("only weapons upgrade", c.Upgrade("nanite"));
        }

        [Test]
        public void ADeathNeverTakesAnOwnedPartBack()
        {
            var c = Fresh(1000);
            Assert.IsNull(c.Buy("rail")); c.Fit(Slot.ArmR, "rail"); c.BeginRaid(); c.Lose();
            Assert.IsTrue(c.Owns("rail")); Assert.AreEqual("rail", c.FittedIn(Slot.ArmR));
        }

        [Test]
        public void ANanitePartIsAPlainShopPart()
        {
            var c = Fresh(Parts.Price(Parts.Get("nanite"), P));
            Assert.IsTrue(c.CanBuy("nanite")); Assert.IsNull(c.Buy("nanite")); Assert.IsNull(c.Fit(Slot.Core, "nanite")); Assert.AreEqual("nanite", c.FittedIn(Slot.Core));
        }

        [Test]
        public void AVersion2SaveWithASalvagedNaniteAndAnOwnedRail_LoadsWithTheSameLoadoutAndHash()
        {
            var c = Fresh(P.MaxBank); c.Buy("rail"); c.Buy("nanite"); c.Fit(Slot.ArmR, "rail"); c.Fit(Slot.Core, "nanite"); c.Save.NewIds.Clear();
            ulong want = c.ToLoadout().Hash(); int bank = c.Save.Bank;
            var json = UnityEngine.JsonUtility.ToJson(c.Save).Replace("\"Version\":" + CampaignSave.CurrentVersion, "\"Version\":2").Replace("\"NewIds\":[]", "\"Salvaged\":[\"nanite\"]");
            StringAssert.Contains("\"Salvaged\":[\"nanite\"]", json);
            var old = UnityEngine.JsonUtility.FromJson<CampaignSave>(json); Assert.AreEqual(2, old.Version); old.Migrate();
            Assert.AreEqual(CampaignSave.CurrentVersion, old.Version); Assert.IsNull(old.Validate(P));
            var c2 = new Campaign(old, P);
            Assert.IsTrue(c2.Owns("rail")); Assert.IsTrue(c2.Owns("nanite")); Assert.AreEqual("rail", c2.FittedIn(Slot.ArmR)); Assert.AreEqual("nanite", c2.FittedIn(Slot.Core));
            Assert.AreEqual(want, c2.ToLoadout().Hash()); Assert.AreEqual(bank, old.Bank, "nothing refunded");
        }

        [Test]
        public void ASaveRejectsANewMarkerThatIsNotAnItem()
        {
            var s = CampaignSave.NewCampaign(7); s.NewIds.Add("supply"); s.NewIds.Add("slot3"); s.NewIds.Add("rail"); Assert.IsNull(s.Validate(P));
            s.NewIds.Add("flux"); Assert.IsNotNull(s.Validate(P));
        }

        [Test]
        public void EveryPart_HasAShortPlainLineForTheGarage()
        {
            foreach (var p in Parts.All)
            {
                var line = string.IsNullOrEmpty(p.Verb) ? p.Desc : p.Verb;   // what the garage's detail panel shows
                Assert.IsFalse(string.IsNullOrWhiteSpace(line), p.Id + " line");
                Assert.LessOrEqual(line.Length, 115, p.Id + " line is one or two short sentences");
                Assert.LessOrEqual(p.Desc == null ? 0 : p.Desc.Length, 125, p.Id + " description");
                foreach (var bad in new[] { "BOSS", "raid", "Raid", "voxel", "ATB", "RMB", "loader" }) StringAssert.DoesNotContain(bad, line + p.Desc, p.Id + " player words only");
            }
        }
    }
}
