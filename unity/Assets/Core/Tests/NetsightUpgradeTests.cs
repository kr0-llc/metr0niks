using System.Collections.Generic;
using NUnit.Framework;

namespace Metr0niks.Core.Tests
{
    // Netsight ability upgrades (GDD-D79): one rule per test. Power ids: 1 Blackout, 3 Ping, 4 Decoy, 5 Supply.
    public class NetsightUpgradeTests
    {
        static readonly RulesProfile P = RulesProfile.Default;
        static Campaign Fresh(int bank = 0) { var s = CampaignSave.NewCampaign(7); s.Bank = bank; return new Campaign(s, P); }
        static Campaign Unlocked(int bank = 0) { var c = Fresh(bank); c.Save.NetUnlocked[NetsightRules.Supply] = true; return c; }

        [Test] public void Cost_Blackout_FallsAtEachLevel() { Assert.AreEqual(40, NetsightRules.Cost(40, 1)); Assert.AreEqual(34, NetsightRules.Cost(40, 2)); Assert.AreEqual(28, NetsightRules.Cost(40, 3)); }
        [Test] public void Cost_Decoy_FallsAtEachLevel() { Assert.AreEqual(25, NetsightRules.Cost(25, 1)); Assert.AreEqual(21, NetsightRules.Cost(25, 2)); Assert.AreEqual(18, NetsightRules.Cost(25, 3)); }
        [Test] public void Cost_Supply_RoundsHalfUp() { Assert.AreEqual(50, NetsightRules.Cost(50, 1)); Assert.AreEqual(43, NetsightRules.Cost(50, 2), "42.5 rounds up"); Assert.AreEqual(35, NetsightRules.Cost(50, 3)); }
        [Test] public void Cost_Ping_FallsAtEachLevel() { Assert.AreEqual(20, NetsightRules.Cost(20, 1)); Assert.AreEqual(17, NetsightRules.Cost(20, 2)); Assert.AreEqual(14, NetsightRules.Cost(20, 3)); }

        [Test] public void UpgradePrice_IsThirtyFiveThenSeventy()
        {
            Assert.AreEqual(35, NetsightRules.UpgradePrice(P, 1)); Assert.AreEqual(70, NetsightRules.UpgradePrice(P, 2)); Assert.AreEqual(0, NetsightRules.UpgradePrice(P, 3));
        }

        [Test] public void UpgradeNet_SpendsTheScrapAndRaisesTheLevel()
        {
            var c = Fresh(200);
            Assert.IsNull(c.UpgradeNet(NetsightRules.Blackout)); Assert.AreEqual(2, c.NetMkOf(NetsightRules.Blackout)); Assert.AreEqual(165, c.Save.Bank);
            Assert.IsNull(c.UpgradeNet(NetsightRules.Blackout)); Assert.AreEqual(3, c.NetMkOf(NetsightRules.Blackout)); Assert.AreEqual(95, c.Save.Bank);
        }
        [Test] public void UpgradeNet_IsRefusedWhenShort() { var c = Fresh(34); Assert.AreEqual("not enough scrap", c.UpgradeNet(NetsightRules.Decoy)); Assert.AreEqual(1, c.NetMkOf(NetsightRules.Decoy)); Assert.AreEqual(34, c.Save.Bank); }
        [Test] public void UpgradeNet_IsRefusedAtMkIII() { var c = Fresh(500); c.UpgradeNet(NetsightRules.Ping); c.UpgradeNet(NetsightRules.Ping); Assert.AreEqual("already Mk III", c.UpgradeNet(NetsightRules.Ping)); Assert.AreEqual(395, c.Save.Bank); }
        [Test] public void UpgradeNet_IsRefusedForLockedSupply() { var c = Fresh(500); Assert.AreEqual("locked", c.UpgradeNet(NetsightRules.Supply)); Assert.AreEqual(500, c.Save.Bank); Assert.AreEqual(0, c.NetUpgradePrice(NetsightRules.Supply)); }
        [Test] public void UpgradeNet_PingUpgradesLikeTheOthers() { var c = Fresh(100); Assert.IsNull(c.UpgradeNet(NetsightRules.Ping)); Assert.AreEqual(2, c.NetMkOf(NetsightRules.Ping)); }
        [Test] public void UpgradeNet_AllFourToMkIII_CostFourHundredTwenty()
        {
            var c = Unlocked(420);
            foreach (int id in new[] { 1, 3, 4, 5 }) { Assert.IsNull(c.UpgradeNet(id)); Assert.IsNull(c.UpgradeNet(id)); Assert.AreEqual(3, c.NetMkOf(id)); }
            Assert.AreEqual(0, c.Save.Bank);
        }

        [Test] public void Levels_AreNeverLostOnADeath() { var c = Fresh(100); c.UpgradeNet(1); c.Save.InRaid = true; c.Lose(); Assert.AreEqual(2, c.NetMkOf(1)); }
        [Test] public void Levels_AreNeverLostWhenARaidWasLeftOpen() { var c = Fresh(100); c.UpgradeNet(1); c.Save.InRaid = true; Assert.IsTrue(c.ResolveInterrupted()); Assert.AreEqual(2, c.NetMkOf(1)); }
        [Test] public void ToLoadout_CopiesTheLevels() { var c = Fresh(100); c.UpgradeNet(4); Assert.AreEqual(2, c.ToLoadout().NetMkOf(4)); Assert.AreEqual(1, c.ToLoadout().NetMkOf(1)); }

        [Test] public void Validate_RejectsALevelOutOfRange() { var s = CampaignSave.NewCampaign(5); s.NetMk[1] = 4; Assert.IsNotNull(s.Validate(P)); s.NetMk[1] = 0; Assert.IsNotNull(s.Validate(P)); }
        [Test] public void Validate_RejectsALevelArrayOfTheWrongLength() { var s = CampaignSave.NewCampaign(5); s.NetMk = new byte[] { 1, 1, 1 }; Assert.IsNotNull(s.Validate(P)); }
        [Test] public void Validate_RejectsALevelAboveOneOnLockedSupply() { var s = CampaignSave.NewCampaign(5); s.NetMk[5] = 2; Assert.IsNotNull(s.Validate(P)); s.NetUnlocked[5] = true; Assert.IsNull(s.Validate(P)); }
        [Test] public void Validate_RejectsALevelAboveOneOnRetiredId2() { var s = CampaignSave.NewCampaign(5); s.NetMk[2] = 2; Assert.IsNotNull(s.Validate(P)); }
        [Test] public void Validate_RejectsALockedAbilityInTheHand() { var s = CampaignSave.NewCampaign(5); s.Hand = new byte[] { 1, 5, 0 }; Assert.IsNotNull(s.Validate(P)); }
        [Test] public void Validate_RejectsANonZeroLockedSlot() { var s = CampaignSave.NewCampaign(5); s.NetUnlocked[5] = true; s.Hand = new byte[] { 1, 4, 5 }; Assert.IsNotNull(s.Validate(P), "slot 3 is closed"); s.HandOpen = 3; Assert.IsNull(s.Validate(P)); }
        [Test] public void Validate_RejectsPingAndId2InTheHand() { var s = CampaignSave.NewCampaign(5); s.Hand = new byte[] { 1, 3, 0 }; Assert.IsNotNull(s.Validate(P)); s.Hand = new byte[] { 1, 2, 0 }; Assert.IsNotNull(s.Validate(P)); }
        [Test] public void Validate_RejectsARepeatInTheHand() { var s = CampaignSave.NewCampaign(5); s.Hand = new byte[] { 1, 1, 0 }; Assert.IsNotNull(s.Validate(P)); }
        [Test] public void Validate_AllowsAnEmptyOpenSlot_AndItSurvivesAJsonRoundTrip()
        {
            var s = CampaignSave.NewCampaign(5); s.HandOpen = 3; Assert.IsNull(s.Validate(P));
            var back = UnityEngine.JsonUtility.FromJson<CampaignSave>(UnityEngine.JsonUtility.ToJson(s)); back.Migrate();
            Assert.AreEqual(3, back.HandOpen); CollectionAssert.AreEqual(new byte[] { 1, 4, 0 }, back.Hand); Assert.IsNull(back.Validate(P));
        }
        [Test] public void Validate_RejectsHandOpenOutOfRange() { var s = CampaignSave.NewCampaign(5); s.HandOpen = 4; Assert.IsNotNull(s.Validate(P)); s.HandOpen = 1; Assert.IsNotNull(s.Validate(P)); }

        [Test] public void ANewCampaign_HasTheDefaults()
        {
            var s = CampaignSave.NewCampaign(5);
            Assert.AreEqual(12, CampaignSave.CurrentVersion); Assert.AreEqual(2, s.HandOpen); CollectionAssert.AreEqual(new byte[] { 1, 4, 0 }, s.Hand);
            Assert.IsTrue(s.NetUnlocked[1] && s.NetUnlocked[3] && s.NetUnlocked[4]); Assert.IsFalse(s.NetUnlocked[5]); Assert.IsNull(s.Validate(P));
        }
        [Test] public void AnOldSaveWithNoNewFields_LoadsTheDefaults()
        {
            var s = CampaignSave.NewCampaign(5); s.Version = 1; s.Hand = new byte[] { 1, 4, 5 }; s.NetMk = null; s.NetUnlocked = null; s.HandOpen = 0;
            s.Migrate();
            Assert.AreEqual(CampaignSave.CurrentVersion, s.Version); CollectionAssert.AreEqual(new byte[] { 1, 4, 0 }, s.Hand); Assert.AreEqual(2, s.HandOpen);
            Assert.AreEqual(1, s.NetMk[1]); Assert.IsFalse(s.NetUnlocked[5]); Assert.IsNull(s.Validate(P));
        }

        [Test] public void ACode_RoundTripsLevelsUnlocksAndOpenSlots()
        {
            var s = CampaignSave.NewCampaign(5); s.NetUnlocked[5] = true; s.HandOpen = 3; s.Hand = new byte[] { 5, 1, 4 };
            s.NetMk[1] = 3; s.NetMk[3] = 2; s.NetMk[4] = 2; s.NetMk[5] = 3;
            Assert.IsNull(CampaignCode.Decode(CampaignCode.Encode(s), P, out var b));
            CollectionAssert.AreEqual(s.NetMk, b.NetMk); Assert.IsTrue(b.NetUnlocked[5]); Assert.AreEqual(3, b.HandOpen); CollectionAssert.AreEqual(s.Hand, b.Hand);
        }

        [Test] public void HandValid_AllowsEmptySlotsButNoRepeatOrBadId()
        {
            Assert.IsTrue(Loadout.HandValid(new byte[] { 1, 4, 0 })); Assert.IsFalse(Loadout.HandValid(new byte[] { 1, 1, 0 })); Assert.IsFalse(Loadout.HandValid(new byte[] { 1, 3, 0 })); Assert.IsFalse(Loadout.HandValid(new byte[] { 1, 2, 0 }));
        }
        [Test] public void SetHand_ARepeatSwaps() { var c = Fresh(); Assert.IsNull(c.SetHand(1, 1)); CollectionAssert.AreEqual(new byte[] { 4, 1, 0 }, c.Save.Hand); }
        [Test] public void SetHand_SlotThreeIsLocked() { var c = Fresh(); Assert.AreEqual("locked", c.SetHand(2, 1)); }
        [Test] public void SetHand_SupplyIsLocked() { var c = Fresh(); Assert.AreEqual("locked", c.SetHand(0, 5)); }
        [Test] public void SetHand_PingAndId2AreRefused() { var c = Fresh(); Assert.AreEqual("no such slot or power", c.SetHand(0, 3)); Assert.AreEqual("no such slot or power", c.SetHand(0, 2)); }
        [Test] public void SetHand_SupplyGoesInOnceUnlockedAndSlotThreeOnceOpen()
        {
            var c = Unlocked(); c.Save.HandOpen = 3;
            Assert.IsNull(c.SetHand(2, 5)); CollectionAssert.AreEqual(new byte[] { 1, 4, 5 }, c.Save.Hand); Assert.IsNull(c.Save.Validate(P));
        }

        [Test] public void Hash_CoversTheLevels_AndTheDefaultLoadoutHashIsUnchanged()
        {
            var a = Loadout.Starter(); var b = Loadout.Starter(); b.NetMk[1] = 2;
            Assert.AreNotEqual(a.Hash(), b.Hash());
            var plain = Loadout.Starter(); plain.Hand = new byte[] { 1, 4, 0 };
            Assert.AreEqual(a.Hash(), plain.Hash(), "the default hand and Mk I add nothing");
        }
    }
}
