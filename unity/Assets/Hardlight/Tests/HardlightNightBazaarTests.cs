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
    // GDD-D153 (7), Unknown stops slice 3, trimmed by GDD-D224: the Night Bazaar stall (not Dao's, GDD-D222). The weapons and their prices, the
    // stock (one weapon the pilot lacks, fixed by the draw; never Supply or the third Netsight slot), buying (owned for good, fitted at once, each
    // once a visit; nothing malfunctions), the stall's repair rate (always 1 scrap per 2 armour), walking on, co-op, and the stop screen.
    // EditMode, no scene, one rule per test.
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

        // ---- the goods and their prices

        [Test] public void TheGoods_AreTheSevenExoticWeapons_SupplyAndTheThirdSlot()
        {
            CollectionAssert.AreEqual(new[] { "shotgun", "rail", "buster", "winch", "plasma", "mortar", "vent" }, Stops.BazaarWeapons);
            foreach (var id in Stops.BazaarWeapons) { var part = Parts.Get(id); Assert.IsTrue(part.IsWeapon && part.Rarity != Rarity.Common, id); }
            Assert.AreEqual(SalvageRules.SupplyItem, Stops.GoodItem(Stops.SupplyGood)); Assert.AreEqual(SalvageRules.Slot3Item, Stops.GoodItem(Stops.Slot3Good));
            Assert.AreEqual(Stops.GoodCount, Stops.BazaarWeapons.Count + 2);
        }

        // GDD-D241 (kr0 2026-12-01): 75% of the garage price, rounded down
        [Test] public void AWeapon_Costs75PercentOfItsGaragePrice_RoundedDown_33To144()
        {
            for (int g = 0; g < Stops.BazaarWeapons.Count; g++)
            {
                int garage = Parts.Price(Parts.Get(Stops.BazaarWeapons[g]), P);
                Assert.AreEqual(garage, Stops.GarageGoodPrice(P, g));
                Assert.AreEqual(garage * 3 / 4, Stops.GoodPrice(P, g), Stops.BazaarWeapons[g]);
            }
            int[] want = { 33, 144, 118, 72, 59, 131, 52 };   // shotgun, rail, buster, winch, plasma, mortar, vent
            for (int g = 0; g < want.Length; g++) Assert.AreEqual(want[g], Stops.GoodPrice(P, g), Stops.BazaarWeapons[g]);
        }

        [Test] public void EveryStallWeapon_IsBelowItsGaragePrice()
        {
            for (int g = 0; g < Stops.BazaarWeapons.Count; g++) Assert.Less(Stops.GoodPrice(P, g), Stops.GarageGoodPrice(P, g), Stops.BazaarWeapons[g]);
        }

        // GDD-D241: the guard in case selling to Dao returns (parts cannot be sold today): a stall buy sold back always loses scrap
        [Test] public void TheStallPercent_StaysAboveDaosSellPercent_SoAStallBuySoldBackLoses()
        {
            Assert.Greater(Stops.BazaarPercent, Parts.SellPercent);
            for (int g = 0; g < Stops.BazaarWeapons.Count; g++)
                Assert.Less(Parts.SellPrice(Parts.Get(Stops.BazaarWeapons[g]), 1, 0f, P), Stops.GoodPrice(P, g), Stops.BazaarWeapons[g]);
        }

        // GDD-D241 (QA: a 384 rifle against a 218 bank): a first-run bank of about 218 buys at least one stall weapon
        [Test] public void AFirstRunBank_Of218_BuysAtLeastOneStallWeapon()
        {
            int cheapest = int.MaxValue;
            for (int g = 0; g < Stops.BazaarWeapons.Count; g++) cheapest = System.Math.Min(cheapest, Stops.GoodPrice(P, g));
            Assert.LessOrEqual(cheapest, 218);
            for (int g = 0; g < Stops.BazaarWeapons.Count; g++) Assert.LessOrEqual(Stops.GoodPrice(P, g), 218, "every stall weapon fits the first-run bank: " + Stops.BazaarWeapons[g]);
        }

        // ---- the stock

        // GDD-D224 (kr0 2026-11-30): the stall holds one weapon a visit
        [Test] public void TheStock_IsOneWeaponThePilotLacks_TheSameEachTimeItIsRead()
        {
            var c = AtBazaar(); var stock = c.StallStock();
            Assert.AreEqual(1, stock.Length, "a new pilot lacks all seven weapons: one on the rack");
            Assert.AreEqual(stock.Length, new HashSet<int>(stock).Count, "no good twice");
            CollectionAssert.AreEqual(stock, c.StallStock());
        }

        [Test] public void TheStock_NeverHoldsAGoodThePilotOwns()
        {
            var c = AtBazaar();
            var first = Stops.BazaarWeapons[c.StallStock()[0]]; c.Save.Owned.Add(new OwnedPart { Id = first });
            foreach (int g in c.StallStock()) Assert.AreNotEqual(first, Stops.BazaarWeapons[g]);
            foreach (var id in Stops.BazaarWeapons) if (!c.Owns(id)) c.Save.Owned.Add(new OwnedPart { Id = id });
            Assert.AreEqual(0, c.StallStock().Length, "every weapon owned: nothing left to sell (the Netsight goods are never stocked)");
        }

        [Test] public void EveryWeapon_ComesUpOnSomeStall()
        {
            var seen = new HashSet<int>();
            for (int run = 1; run <= 200; run++) foreach (int g in Stops.StallStock(CampaignSave.NewCampaign(3), 4242, run, 1, 0)) seen.Add(g);
            Assert.AreEqual(Stops.BazaarWeapons.Count, seen.Count);
        }

        // GDD-D224: Supply (good 7) and the third Netsight slot (good 8) are cut from the stall, over 200 seeds and runs
        [Test] public void TheStall_NeverStocksGoods7Or8()
        {
            for (int seed = 1; seed <= 200; seed++)
            {
                var stock = Stops.StallStock(CampaignSave.NewCampaign(seed), seed * 7, 1 + seed % 4, 1 + seed % 3, 0);
                CollectionAssert.DoesNotContain(stock, Stops.SupplyGood); CollectionAssert.DoesNotContain(stock, Stops.Slot3Good);
            }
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
            int armour = c.Progress.CarriedArmor;
            Assert.IsNull(c.BuyAtStall(slot, out bool burnt));
            Assert.IsFalse(burnt, "GDD-D224: nothing malfunctions"); Assert.AreEqual(armour, c.Progress.CarriedArmor);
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
                foreach (int g in c.StallStock()) Assert.Fail($"seed {seed}: {Stops.GoodName(g)} was sold to Dao");
            }
            Assert.IsTrue(weaponSeen, "unsold, the stalls do offer weapons");
        }

        // review 2026-11-30 (4): an older save paused mid-visit after buying another card (one bit already in StallBought) buys nothing more
        [Test] public void AnEarlierBuyThisVisit_RefusesAnotherWeapon_EvenOnAnOldSave()
        {
            var c = AtBazaar(); int good = c.StallStock()[0], other = (good + 1) % Stops.BazaarWeapons.Count;
            c.Progress.StallBought = 1 << other; int bank = c.Save.Bank;
            Assert.AreEqual("already bought", c.BuyAtStall(0)); Assert.AreEqual(bank, c.Save.Bank); Assert.IsFalse(c.Owns(Stops.BazaarWeapons[good]), "not bought");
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

        // ---- repair: 1 scrap per 2 armour, always (GDD-D224: Tithe is cut)

        [Test] public void TheStall_Repairs1ScrapPer2Armour()
        {
            var c = AtBazaar();
            Assert.AreEqual(5, c.StallRepairPrice(10)); Assert.AreEqual(6, c.StallRepairPrice(11)); Assert.AreEqual(0, c.StallRepairPrice(0));
            int bank = c.Save.Bank, before = c.Progress.CarriedArmor;
            Assert.IsNull(c.StallRepair(10));
            Assert.AreEqual(bank - 5, c.Save.Bank); Assert.AreEqual(before + 10, c.Progress.CarriedArmor); Assert.AreEqual(c.Progress.CarriedArmor, c.Progress.CheckpointArmor);
        }

        [Test] public void TheStallRate_IgnoresEveryVow_TitheIncluded()
        {
            var c = AtBazaar(); c.Save.Vows = Vows.AllMask;
            Assert.AreEqual(5, c.StallRepairPrice(10));
            c.Save.Vows = 1 << 2; Assert.AreEqual(5, c.StallRepairPrice(10), "a stray Tithe bit doubles nothing");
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
            Assert.IsTrue(sh.Cards[0].gameObject.activeSelf); Assert.IsTrue(sh.Cards[1].gameObject.activeSelf, "GDD-D240: the Relink card beside the weapon"); Assert.IsFalse(sh.Cards[2].gameObject.activeSelf, "one weapon and the spike, two cards");
            StringAssert.DoesNotContain("Dao", sh.Prompt.text, "GDD-D222: the stall is not Dao's");
            StringAssert.Contains(Stops.GoodName(c.StallStock()[0]).ToUpperInvariant(), sh.Cards[0].GetComponentInChildren<Text>().text);
            Assert.IsFalse(sh.WalkOn.gameObject.activeSelf, "77e888aa: CONTINUE walks on, no second link"); Assert.IsTrue(sh.Repair.gameObject.activeSelf); Assert.IsTrue(sh.Repair.interactable);
            Assert.IsTrue(sh.Continue.interactable, "a good never holds Continue back");
            Assert.AreEqual(10 + (int)StopType.Bazaar, sh.ChapelScene, "the ASSET-083 stall art");
        }

        // kr0 report 77e888aa: one row, centred: the weapon, the Relink spike (GDD-D240), then the Repair card
        [Test] public void TheScreen_LinesUpWeaponSpikeAndRepair_InOneRow()
        {
            var sh = Open(AtBazaar());
            Assert.AreEqual(SafehouseScreen.CardXFor(0, 3), ((RectTransform)sh.Cards[0].transform).anchoredPosition.x, 1e-3f);
            Assert.AreEqual(SafehouseScreen.CardXFor(1, 3), ((RectTransform)sh.Cards[1].transform).anchoredPosition.x, 1e-3f);
            Assert.AreEqual(SafehouseScreen.CardXFor(2, 3), ((RectTransform)sh.Repair.transform).anchoredPosition.x, 1e-3f);
            foreach (var b in new[] { sh.Cards[0], sh.Cards[1], sh.Repair }) Assert.AreEqual(SafehouseScreen.CardRowY, ((RectTransform)b.transform).anchoredPosition.y, 1e-3f);
        }

        // GDD-D240: the Relink card buys a spike (CARRIED after), and a second press refuses
        [Test] public void TheScreen_RelinkCard_BuysASpike_ThenReadsCarried()
        {
            var c = AtBazaar(); var sh = Open(c); int bank = c.Save.Bank;
            StringAssert.Contains("RELINK SPIKE", sh.Cards[1].GetComponentInChildren<Text>().text);
            Assert.IsNull(sh.DoTake(1));
            Assert.IsTrue(c.CarriesRelink); Assert.AreEqual(bank - c.RelinkPrice, c.Save.Bank);
            StringAssert.Contains("CARRIED", sh.Cards[1].GetComponentInChildren<Text>().text); Assert.IsFalse(sh.Cards[1].interactable);
            Assert.IsNotNull(sh.DoTake(1));
        }

        [Test] public void TheScreen_MarksABoughtGoodSold()
        {
            var c = AtBazaar(); var sh = Open(c);
            Assert.IsNull(sh.DoTake(0));
            StringAssert.Contains("SOLD", sh.Cards[0].GetComponentInChildren<Text>().text); Assert.IsFalse(sh.Cards[0].interactable);
        }

        // GDD-D224: the screen never shows a Netsight card, only weapons
        [Test] public void TheScreen_ShowsOnlyWeaponCards()
        {
            var c = AtBazaar(); var sh = Open(c);
            for (int i = 0; i < c.StallStock().Length; i++)
            {
                var t = sh.Cards[i].GetComponentInChildren<Text>().text;
                StringAssert.DoesNotContain("SUPPLY", t); StringAssert.DoesNotContain("NETSIGHT", t.ToUpperInvariant()); StringAssert.DoesNotContain("surge", t);
            }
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
            var c = AtBazaar(); int slot = 0; var sh = Open(c); int before = c.Save.Bank;
            Assert.IsNull(sh.DoTake(slot));
            Assert.AreEqual(StopFeel.Sold, sh.StampShown); Assert.IsTrue(sh.Counting);
            StringAssert.Contains("Bank " + before + " scrap", sh.Info.text, "the count starts at the old bank");
            sh.TickFeel(Hardlight.Runtime.Feel.GarageCues.CountTime + 0.01f);
            StringAssert.Contains("Bank " + c.Save.Bank + " scrap", sh.Info.text); Assert.IsFalse(sh.Counting);
            sh.TickFeel(StopFeel.StampHold + StopFeel.StampFade); Assert.IsNull(sh.StampShown, "the stamp goes");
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

        // GDD-D241: the card shows the garage price struck through and "-25%" after the stall's price; a sold card shows neither
        [Test] public void AWeaponCard_StrikesTheGaragePrice_AndSaysMinus25Percent()
        {
            int shotgun = 0, price = Stops.GoodPrice(P, shotgun), garage = Stops.GarageGoodPrice(P, shotgun);
            var text = StopText.GoodCard(shotgun, price, false, null, garage);
            StringAssert.Contains(price + " scrap", text);
            Assert.IsTrue(text.Contains(StopText.Struck(garage.ToString())), "the struck garage price (ordinal: a culture compare drops the combining stroke)");
            StringAssert.Contains("-25%", text);
            Assert.AreEqual("4\u03364\u0336", StopText.Struck("44"));
            var sold = StopText.GoodCard(shotgun, price, true, null, garage);
            StringAssert.DoesNotContain("-25%", sold);
        }

        // GDD-D240: every weapon owned leaves the Relink card and repair; once walked on, repair only
        [Test] public void AnEmptyStall_OffersOnlyTheRelinkSpikeAndRepair()
        {
            var c = AtBazaar(); c.Progress.CarriedArmor = 40;
            foreach (var id in Stops.BazaarWeapons) if (!c.Owns(id)) c.Save.Owned.Add(new OwnedPart { Id = id });
            Assert.AreEqual(0, c.StallStock().Length);
            var sh = Open(c);
            Assert.IsTrue(sh.Cards[0].gameObject.activeSelf); Assert.IsFalse(sh.Cards[1].gameObject.activeSelf);
            StringAssert.Contains("RELINK SPIKE", sh.Cards[0].GetComponentInChildren<Text>().text);
            Assert.IsFalse(sh.WalkOn.gameObject.activeSelf, "77e888aa: CONTINUE walks on at a stall"); Assert.IsTrue(sh.Repair.gameObject.activeSelf); Assert.AreNotEqual(StopText.StallShut, sh.Note.text);
            Assert.IsNull(sh.DoWalkOn());
            Assert.IsFalse(sh.Cards[0].gameObject.activeSelf); Assert.AreEqual(StopText.StallEmpty, sh.VowsLine.text); Assert.IsTrue(sh.VowsLine.gameObject.activeSelf);
            Assert.IsFalse(sh.WalkOn.gameObject.activeSelf); Assert.IsTrue(sh.Repair.gameObject.activeSelf);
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
