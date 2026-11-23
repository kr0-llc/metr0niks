using System;
using System.Collections.Generic;
using Hardlight.Runtime;
using Hardlight.Runtime.Ui;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Hardlight.Tests
{
    // GDD-D153 (7), Unknown stops slice 3: the Night Bazaar, Dao's stall. The goods and their prices, the stock (up to three goods the pilot
    // lacks, fixed by the draw), buying (owned for good, fitted at once, each once a visit), the Netsight malfunction (1 in 3, fixed by the
    // draw, never below 1 armour, the checkpoint keeps it), the stall's repair rate, walking on, co-op, and the stop screen. EditMode, no scene,
    // one rule per test.
    public sealed class HardlightNightBazaarTests
    {
        static readonly RulesProfile P = RulesProfile.Default;
        GameObject root;

        [SetUp] public void EveryStopABazaar() { Ops.ResetBuilt(); Stops.SetBuilt(StopType.Chapel, false); Stops.SetBuilt(StopType.Defector, false); Stops.SetBuilt(StopType.Bazaar, true); }
        [TearDown] public void Ship() { Ops.ResetBuilt(); Stops.ResetBuilt(); OpFlow.ResetViewsBuilt(); if (root != null) Object.DestroyImmediate(root); root = null; }

        static string Extract(Campaign c, float armourEnd = 60f)
        {
            var op = c.CurrentOp;
            return c.CompleteRaid(new RaidResult { MaxArmor = 100f, ArmorEnd = armourEnd, Present = true, OpId = op.Id, OpStep = c.Progress.Step, Kind = op.Route[c.Progress.Step] });
        }

        // op 2 (alert 2) at its first stop, a Night Bazaar, with a deep bank
        static Campaign AtBazaar(int seed = 77, int bank = 2000)
        {
            var c = new Campaign(CampaignSave.NewCampaign(11), P); c.Progress.Take(1);
            Assert.IsNull(c.StartOp(2, seed)); Assert.IsNull(Extract(c));
            Assert.AreEqual(StopType.Bazaar, c.CurrentStop); c.Save.Bank = bank; return c;
        }

        // A stall whose card `slot` holds a good that passes `want` (the seed base searched from 1).
        static Campaign Find(Func<Campaign, int, bool> want, out int slot)
        {
            for (int seed = 1; seed < 3000; seed++)
            {
                var c = AtBazaar(seed); var stock = c.StallStock();
                for (int i = 0; i < stock.Length; i++) if (want(c, stock[i])) { slot = i; return c; }
            }
            Assert.Fail("no stall like that in 3000 seeds"); slot = -1; return null;
        }
        static bool Burns(Campaign c, int good) { var p = c.Progress; return Stops.Malfunctions(p.OpSeed, p.Run, p.Step, good); }

        // ---- the goods and their prices

        [Test] public void TheGoods_AreTheSevenExoticWeapons_SupplyAndTheThirdSlot()
        {
            CollectionAssert.AreEqual(new[] { "shotgun", "rail", "buster", "winch", "plasma", "mortar", "vent" }, Stops.BazaarWeapons);
            foreach (var id in Stops.BazaarWeapons) { var part = Parts.Get(id); Assert.IsTrue(part.IsWeapon && part.Rarity != Rarity.Common, id); }
            Assert.AreEqual(SalvageRules.SupplyItem, Stops.GoodItem(Stops.SupplyGood)); Assert.AreEqual(SalvageRules.Slot3Item, Stops.GoodItem(Stops.Slot3Good));
            Assert.AreEqual(Stops.GoodCount, Stops.BazaarWeapons.Count + 2);
        }

        [Test] public void AWeapon_CostsTwiceItsGaragePrice_88To384()
        {
            for (int g = 0; g < Stops.BazaarWeapons.Count; g++) Assert.AreEqual(2 * Parts.Price(Parts.Get(Stops.BazaarWeapons[g]), P), Stops.GoodPrice(P, g), Stops.BazaarWeapons[g]);
            Assert.AreEqual(88, Stops.GoodPrice(P, 0), "Shotgun"); Assert.AreEqual(384, Stops.GoodPrice(P, 1), "Rail rifle");
        }

        [Test] public void ANetsightGood_Costs200()
        {
            Assert.AreEqual(200, Stops.GoodPrice(P, Stops.SupplyGood)); Assert.AreEqual(200, Stops.GoodPrice(P, Stops.Slot3Good));
        }

        // ---- the stock

        [Test] public void TheStock_IsUpToThreeGoodsThePilotLacks_TheSameEachTimeItIsRead()
        {
            var c = AtBazaar(); var stock = c.StallStock();
            Assert.AreEqual(Stops.StallGoods, stock.Length, "a new pilot lacks all nine");
            Assert.AreEqual(stock.Length, new HashSet<int>(stock).Count, "no good twice");
            CollectionAssert.AreEqual(stock, c.StallStock());
        }

        [Test] public void TheStock_NeverHoldsAGoodThePilotOwns()
        {
            var c = AtBazaar();
            foreach (var id in Stops.BazaarWeapons) if (!c.Owns(id)) c.Save.Owned.Add(new OwnedPart { Id = id });
            c.Save.NetUnlocked[NetsightRules.Supply] = true;
            var stock = c.StallStock();
            CollectionAssert.AreEqual(new[] { Stops.Slot3Good }, stock, "only the third slot is left");
            c.Save.HandOpen = CampaignSave.MaxHandOpen; Assert.AreEqual(0, c.StallStock().Length, "nothing left to sell");
        }

        [Test] public void EveryGood_ComesUpOnSomeStall()
        {
            var seen = new HashSet<int>();
            for (int run = 1; run <= 200; run++) foreach (int g in Stops.StallStock(CampaignSave.NewCampaign(3), 4242, run, 1, 0)) seen.Add(g);
            Assert.AreEqual(Stops.GoodCount, seen.Count);
        }

        [Test] public void ABoughtGood_KeepsItsCard_SoTheStockNeverShifts()
        {
            var c = AtBazaar(); var before = c.StallStock();
            Assert.IsNull(c.BuyAtStall(0));
            CollectionAssert.AreEqual(before, c.StallStock()); Assert.IsTrue(c.StallSold(before[0]));
        }

        // ---- buying

        [Test] public void BuyingAWeapon_PaysOwnsAndFitsIt_TheOldPartStays()
        {
            var c = Find((cc, g) => !Stops.IsNetGood(g), out int slot);
            int good = c.StallStock()[slot]; var part = Parts.Get(Stops.BazaarWeapons[good]);
            string old = c.FittedIn(part.Slot); int bank = c.Save.Bank;
            Assert.IsNull(c.BuyAtStall(slot, out bool burnt));
            Assert.IsFalse(burnt, "weapons never malfunction");
            Assert.AreEqual(bank - Stops.GoodPrice(P, good), c.Save.Bank);
            Assert.IsTrue(c.Owns(part.Id)); Assert.AreEqual(part.Id, c.FittedIn(part.Slot), "fitted at once");
            Assert.IsTrue(old == null || Parts.IsStarter(old) || c.Owns(old), "the part it replaced stays owned");
            Assert.IsNull(c.Save.Validate(P));
        }

        [Test] public void BuyingIsTheOnlyRefitDuringAnOp()
        {
            var c = AtBazaar(); Assert.IsFalse(c.CanRefit(), "the garage refits are shut mid-op");
            Assert.AreEqual(Campaign.RefitRefused, c.Fit(Slot.ArmR, "minigun"));
            Assert.AreEqual(Campaign.DaoClosed, c.Buy("shotgun"), "GDD-D184 (2): Dao's garage shop is shut mid-op too");
            Assert.IsNull(c.BuyAtStall(0));
        }

        // GDD-D184 (1), review M2: a part the pilot has sold to Dao is never offered at the stall either (one pool with the crate).
        [Test] public void ASoldWeapon_IsNeverOfferedAtTheStall()
        {
            bool weaponSeen = false;
            for (int seed = 1; seed <= 40; seed++)
            {
                var c = AtBazaar(seed);
                foreach (int g in c.StallStock()) weaponSeen |= !Stops.IsNetGood(g);
                foreach (var id in Stops.BazaarWeapons) if (!Parts.IsStarter(id) && !c.Owns(id) && !c.Save.Sold.Contains(id)) c.Save.Sold.Add(id);
                foreach (int g in c.StallStock()) Assert.IsTrue(Stops.IsNetGood(g), $"seed {seed}: {Stops.GoodName(g)} was sold to Dao");
            }
            Assert.IsTrue(weaponSeen, "unsold, the stalls do offer weapons");
        }

        [Test] public void AGood_IsBoughtOnceAVisit()
        {
            var c = AtBazaar(); Assert.IsNull(c.BuyAtStall(0)); int bank = c.Save.Bank;
            Assert.AreEqual("already bought", c.BuyAtStall(0)); Assert.AreEqual(bank, c.Save.Bank);
        }

        [Test] public void AsManyAsTheBankCovers()
        {
            var c = AtBazaar(); var stock = c.StallStock();
            for (int i = 0; i < stock.Length; i++) Assert.IsNull(c.BuyAtStall(i), "slot " + i);
            foreach (int g in stock) Assert.IsTrue(c.StallSold(g));
        }

        [Test] public void AGoodTheBankCannotPay_IsRefused_AndChangesNothing()
        {
            var c = AtBazaar(bank: 10); var stock = c.StallStock(); int carried = c.Progress.CarriedArmor;
            Assert.AreEqual("not enough scrap", c.BuyAtStall(0));
            Assert.AreEqual(10, c.Save.Bank); Assert.AreEqual(0, c.Progress.StallBought); Assert.AreEqual(carried, c.Progress.CarriedArmor);
            Assert.IsTrue(SalvageRules.InPool(SalvageRules.Pool(c.Save), Stops.GoodItem(stock[0])), "still lacked");
        }

        [Test] public void BoughtGoods_AreOwnedForGood_PastTheOp()
        {
            var c = Find((cc, g) => !Stops.IsNetGood(g), out int slot);
            string id = Stops.BazaarWeapons[c.StallStock()[slot]];
            Assert.IsNull(c.BuyAtStall(slot)); Assert.IsNull(c.LeaveOp());
            Assert.IsTrue(c.Owns(id)); Assert.AreEqual(0, c.Progress.StallBought, "the visit's marks go with the op");
        }

        [Test] public void Supply_GoesInAnEmptySlot()
        {
            var c = Find((cc, g) => g == Stops.SupplyGood && !Burns(cc, g), out int slot);
            c.Save.Hand = new byte[] { (byte)NetsightRules.Blackout, 0, 0 };
            Assert.IsNull(c.BuyAtStall(slot));
            Assert.IsTrue(c.NetUnlocked(NetsightRules.Supply)); Assert.AreEqual(NetsightRules.Supply, c.Save.Hand[1]);
            Assert.IsNull(c.Save.Validate(P));
        }

        [Test] public void Supply_WithNoEmptySlot_WaitsForTheGarage()
        {
            var c = Find((cc, g) => g == Stops.SupplyGood && !Burns(cc, g), out int slot);
            var hand = (byte[])c.Save.Hand.Clone();
            Assert.IsNull(c.BuyAtStall(slot));
            Assert.IsTrue(c.NetUnlocked(NetsightRules.Supply)); CollectionAssert.AreEqual(hand, c.Save.Hand, "both open slots are full");
        }

        [Test] public void TheThirdSlot_OpensHoldingThePowerNotInASlot()
        {
            var c = Find((cc, g) => g == Stops.Slot3Good && !Burns(cc, g), out _);
            c.Save.NetUnlocked[NetsightRules.Supply] = true;   // Blackout and Decoy in hand, Supply unlocked and out (no longer on the stall)
            int slot = Array.IndexOf(c.StallStock(), Stops.Slot3Good); Assert.GreaterOrEqual(slot, 0);
            Assert.IsNull(c.BuyAtStall(slot));
            Assert.AreEqual(CampaignSave.MaxHandOpen, c.Save.HandOpen); Assert.AreEqual(NetsightRules.Supply, c.Save.Hand[2]);
            Assert.IsNull(c.Save.Validate(P));
        }

        // ---- the malfunction (1 in 3, fixed by the draw)

        [Test] public void AMalfunction_StillInstalls_AndBurnsAQuarterOfMaxArmour_TheCheckpointKeepsIt()
        {
            var c = Find((cc, g) => Stops.IsNetGood(g) && Burns(cc, g), out int slot);
            int good = c.StallStock()[slot], before = c.Progress.CarriedArmor, max = c.MaxArmorNow();
            Assert.IsNull(c.BuyAtStall(slot, out bool burnt));
            Assert.IsTrue(burnt);
            Assert.IsFalse(SalvageRules.InPool(SalvageRules.Pool(c.Save), Stops.GoodItem(good)), "it still installs");
            Assert.AreEqual((int)Math.Floor(max * 0.25f + 0.5f), c.MalfunctionLoss());
            Assert.AreEqual(Math.Max(1, before - c.MalfunctionLoss()), c.Progress.CarriedArmor);
            Assert.AreEqual(c.Progress.CarriedArmor, c.Progress.CheckpointArmor, "a death comes back to the burnt armour");
        }

        [Test] public void AMalfunction_NeverTakesTheMechBelow1()
        {
            var c = Find((cc, g) => Stops.IsNetGood(g) && Burns(cc, g), out int slot);
            c.Progress.CarriedArmor = c.Progress.CheckpointArmor = 3;
            Assert.IsNull(c.BuyAtStall(slot, out bool burnt)); Assert.IsTrue(burnt);
            Assert.AreEqual(1, c.Progress.CarriedArmor);
        }

        [Test] public void TheMalfunction_IsFixedByTheDraw_SoAQuitDoesNotDodgeIt()
        {
            var c = Find((cc, g) => Stops.IsNetGood(g) && Burns(cc, g), out int slot);
            Assert.IsNull(c.QuitAtRestStop()); Assert.IsNull(c.StartOp(2), "resume at the stall");
            Assert.IsNull(c.BuyAtStall(slot, out bool burnt)); Assert.IsTrue(burnt);
        }

        [Test] public void WeaponsNeverMalfunction_NetsightGoodsAbout1In3()
        {
            int n = 0, burns = 0;
            for (int run = 1; run <= 1500; run++)
            {
                for (int g = 0; g < Stops.BazaarWeapons.Count; g++) Assert.IsFalse(Stops.Malfunctions(4242, run, 1, g));
                n += 2; if (Stops.Malfunctions(4242, run, 1, Stops.SupplyGood)) burns++; if (Stops.Malfunctions(4242, run, 1, Stops.Slot3Good)) burns++;
            }
            Assert.That(burns, Is.InRange(n / 3 - 90, n / 3 + 90));
        }

        // ---- walking on, a death, a new stop

        [Test] public void WalkingOn_ClosesTheStall_RepairStaysOpen()
        {
            var c = AtBazaar();
            Assert.IsNull(c.WalkOnFromStall());
            Assert.IsFalse(c.StallOpen); Assert.AreEqual("the stall is closed", c.BuyAtStall(0));
            Assert.IsNull(c.StallRepair(10));
        }

        [Test] public void ADeathAfterTheStall_LosesTheOp_ButKeepsWhatWasBought()
        {
            var c = AtBazaar();
            Assert.IsNull(c.BuyAtStall(0)); int owned = c.Save.Owned.Count, bank = c.Save.Bank;
            Assert.IsNull(c.LeaveRestStop()); c.BeginRaid(); c.LoseOp();
            Assert.AreEqual(0, c.Progress.Step, "GDD-D158: a lost mission loses the op"); Assert.AreEqual(0, c.Progress.StallBought, "the new run's stall is fresh");
            Assert.AreEqual(owned, c.Save.Owned.Count, "what was bought is owned for good"); Assert.AreEqual(bank, c.Save.Bank);
        }

        [Test] public void ANewStop_StartsWithNothingBought()
        {
            var c = AtBazaar(); Assert.IsNull(c.BuyAtStall(0)); Assert.AreNotEqual(0, c.Progress.StallBought);
            Assert.IsNull(c.LeaveRestStop()); Assert.IsNull(Extract(c));
            Assert.AreEqual(3, c.Progress.Step); Assert.AreEqual(0, c.Progress.StallBought);
        }

        // ---- repair: 1 scrap per 2 armour (1 per armour under Tithe)

        [Test] public void TheStall_Repairs1ScrapPer2Armour()
        {
            var c = AtBazaar();
            Assert.AreEqual(5, c.StallRepairPrice(10)); Assert.AreEqual(6, c.StallRepairPrice(11)); Assert.AreEqual(0, c.StallRepairPrice(0));
            int bank = c.Save.Bank, before = c.Progress.CarriedArmor;
            Assert.IsNull(c.StallRepair(10));
            Assert.AreEqual(bank - 5, c.Save.Bank); Assert.AreEqual(before + 10, c.Progress.CarriedArmor); Assert.AreEqual(c.Progress.CarriedArmor, c.Progress.CheckpointArmor);
        }

        [Test] public void TheStallRate_IgnoresTheVows_ExceptTithe()
        {
            var c = AtBazaar(); c.Save.Vows = Vows.AllMask & ~(1 << 2);
            Assert.AreEqual(5, c.StallRepairPrice(10));
            c.Save.Vows = 1 << 2; Assert.AreEqual(10, c.StallRepairPrice(10), "Tithe doubles the stall's price");
        }

        [Test] public void TheChapelsRepair_IsNotTheStalls()
        {
            var c = AtBazaar();
            Assert.IsNotNull(c.SafehouseRepair(10), "the Chapel's repair is the Chapel's");
            Stops.ChapelOnly(); Assert.IsNotNull(c.StallRepair(10), "no stall at a Chapel");
        }

        // ---- co-op: solo only (a co-op stop is a Chapel)

        [Test] public void ACoOpVisit_SellsNothing()
        {
            var c = AtBazaar(); root = new GameObject("game"); var g = root.AddComponent<HlGame>(); g.Campaign = c;
            g.ArriveAtStop(true);
            Assert.AreEqual(StopType.Chapel, g.CurrentStop);
            Assert.IsNotNull(g.BuyAtStall(0, out _)); Assert.IsNotNull(g.WalkOnFromStall()); Assert.AreEqual(2000, c.Save.Bank);
        }

        // ---- the stop screen

        SafehouseScreen Open(Campaign c)
        {
            root = new GameObject("game"); var g = root.AddComponent<HlGame>(); g.Campaign = c;
            var sh = SafehouseScreen.Create(g); sh.Show(true); return sh;
        }

        [Test] public void TheScreen_TitlesTheNightBazaar_ShowsItsGoodsAndRepair()
        {
            var c = AtBazaar(); c.Progress.CarriedArmor = 40; var sh = Open(c);
            Assert.AreEqual("NIGHT BAZAAR", sh.Title.text);
            for (int i = 0; i < 3; i++) Assert.IsTrue(sh.Cards[i].gameObject.activeSelf, "card " + i);
            StringAssert.Contains(Stops.GoodName(c.StallStock()[0]).ToUpperInvariant(), sh.Cards[0].GetComponentInChildren<Text>().text);
            Assert.IsTrue(sh.WalkOn.gameObject.activeSelf); Assert.IsTrue(sh.Repair.gameObject.activeSelf); Assert.IsTrue(sh.Repair.interactable);
            Assert.IsTrue(sh.Continue.interactable, "a good never holds Continue back");
            Assert.AreEqual(10 + (int)StopType.Bazaar, sh.ChapelScene, "the ASSET-083 stall art");
        }

        [Test] public void TheScreen_MarksABoughtGoodSold()
        {
            var c = AtBazaar(); var sh = Open(c);
            Assert.IsNull(sh.DoTake(0));
            StringAssert.Contains("SOLD", sh.Cards[0].GetComponentInChildren<Text>().text); Assert.IsFalse(sh.Cards[0].interactable);
        }

        [Test] public void TheScreen_SaysMalfunction()
        {
            var c = Find((cc, g) => Stops.IsNetGood(g) && Burns(cc, g), out int slot); var sh = Open(c);
            Assert.IsNull(sh.DoTake(slot));
            Assert.IsTrue(sh.LastMalfunction); StringAssert.StartsWith(StopText.Malfunction, sh.Msg.text);
        }

        // review 2026-11-20 S3: the message says the armour really lost, after the clamp to 1
        [Test] public void TheScreen_SaysTheRealLoss_WhenTheClampAt1Bites()
        {
            var c = Find((cc, g) => Stops.IsNetGood(g) && Burns(cc, g), out int slot);
            c.Progress.CarriedArmor = c.Progress.CheckpointArmor = 3; Assert.Greater(c.MalfunctionLoss(), 2);
            var sh = Open(c);
            Assert.IsNull(sh.DoTake(slot));
            Assert.AreEqual(2, sh.LastMalfunctionLoss, "3 down to 1"); Assert.AreEqual(StopText.MalfunctionLine(2), sh.Msg.text);
        }

        // ---- the juicer pass (game-feel 2026-11-20 GF-2, GF-3, GF-4, GF-5, GF-9)

        [Test] public void TheScreen_OpensBehindAQuestionMark_ThatLifts()
        {
            var sh = Open(AtBazaar());
            Assert.AreEqual(1f, sh.RevealCoverShown, "the \"?\" first");
            sh.TickFeel(StopFeel.RevealTime + 0.01f);
            Assert.AreEqual(0f, sh.RevealCoverShown, "then the stall");
        }

        [Test] public void ABuy_StampsSold_AndCountsTheBankDown()
        {
            var c = Find((cc, g) => !Burns(cc, g), out int slot); var sh = Open(c); int before = c.Save.Bank;   // a good that does not malfunction
            Assert.IsNull(sh.DoTake(slot));
            Assert.AreEqual(StopFeel.Sold, sh.StampShown); Assert.IsTrue(sh.Counting);
            StringAssert.Contains("Bank " + before + " scrap", sh.Info.text, "the count starts at the old bank");
            sh.TickFeel(Hardlight.Runtime.Feel.GarageCues.CountTime + 0.01f);
            StringAssert.Contains("Bank " + c.Save.Bank + " scrap", sh.Info.text); Assert.IsFalse(sh.Counting);
            sh.TickFeel(StopFeel.StampHold + StopFeel.StampFade); Assert.IsNull(sh.StampShown, "the stamp goes");
        }

        [Test] public void AMalfunction_StampsRed_ShakesThePanel_AndFlashesOnce()
        {
            var c = Find((cc, g) => Stops.IsNetGood(g) && Burns(cc, g), out int slot); var sh = Open(c);
            Assert.IsNull(sh.DoTake(slot));
            Assert.AreEqual(StopFeel.Malfunction, sh.StampShown); Assert.Greater(sh.FlashShown, 0f);
            sh.TickFeel(0.011f); Assert.AreNotEqual(Vector2.zero, sh.PanelOffset, "the panel jolts");
            sh.TickFeel(1f); Assert.AreEqual(Vector2.zero, sh.PanelOffset); Assert.AreEqual(0f, sh.FlashShown);
        }

        [Test] public void AWeaponCard_NamesItsSlot_AndThePartItReplaces()
        {
            var c = AtBazaar(); int shotgun = 0; var fitted = c.Save.Fitted;
            var text = StopText.GoodCard(shotgun, 88, false, fitted);
            var part = Parts.Get(Stops.BazaarWeapons[shotgun]); var old = Parts.Get(fitted[(int)part.Slot]);
            Assert.IsNotNull(old, "a starter is fitted in that slot");
            StringAssert.Contains("replaces your " + old.Name, text);
            StringAssert.Contains("arm", text.ToLowerInvariant());
        }

        [Test] public void ANetsightCard_StatesTheMalfunctionsCost()
        {
            StringAssert.Contains("1 in 3: surge, lose 25% armour", StopText.GoodCard(Stops.SupplyGood, 200, false));
            StringAssert.Contains("1 in 3: surge, lose 25% armour", StopText.GoodCard(Stops.Slot3Good, 200, false));
        }

        [Test] public void AnEmptyStall_SaysDaoHasNothing_AndOffersOnlyRepair()
        {
            var c = AtBazaar(); c.Progress.CarriedArmor = 40;
            foreach (var id in Stops.BazaarWeapons) if (!c.Owns(id)) c.Save.Owned.Add(new OwnedPart { Id = id });
            c.Save.NetUnlocked[NetsightRules.Supply] = true; c.Save.HandOpen = CampaignSave.MaxHandOpen;
            Assert.AreEqual(0, c.StallStock().Length);
            var sh = Open(c);
            Assert.AreEqual(StopText.StallEmpty, sh.VowsLine.text); Assert.IsTrue(sh.VowsLine.gameObject.activeSelf);
            Assert.IsFalse(sh.WalkOn.gameObject.activeSelf); Assert.IsFalse(sh.Prompt.gameObject.activeSelf);
            Assert.IsTrue(sh.Repair.gameObject.activeSelf); Assert.AreNotEqual(StopText.StallShut, sh.Note.text);
        }

        [Test] public void TheScreen_AfterWalkingOn_ShowsWhatWasBought()
        {
            var c = AtBazaar(); var sh = Open(c); var first = c.StallStock()[0];
            Assert.IsNull(sh.DoTake(0)); Assert.IsNull(sh.DoWalkOn());
            Assert.IsFalse(sh.Cards[0].gameObject.activeSelf); Assert.IsTrue(sh.VowsLine.gameObject.activeSelf);
            StringAssert.Contains(Stops.GoodName(first), sh.VowsLine.text);
        }
    }
}
