using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Metr0niks.Core.Tests
{
    // The salvage crate's item rules (GDD-D88), pure Core: pool, pick, apply. The sim's side is in Hardlight.Tests/HardlightSalvageTests.cs.
    public class SalvageRulesTests
    {
        static readonly RulesProfile P = RulesProfile.Default;
        static CampaignSave Fresh() => CampaignSave.NewCampaign(7);
        static CampaignSave Everything()
        {
            var s = Fresh();
            foreach (var item in SalvageRules.Items(SalvageRules.Pool(s))) SalvageRules.Apply(s, item);
            return s;
        }
        static int NonStarterParts => Parts.All.Count(p => !Parts.IsStarter(p.Id));

        [Test] public void TheTable_FitsTheMask() => Assert.Less(Parts.All.Length, 40);

        [Test]
        public void Pool_IsTheUnownedNonStarterParts_InTableOrder_ThenSupply_ThenSlotThree()
        {
            var items = SalvageRules.Items(SalvageRules.Pool(Fresh()));
            Assert.AreEqual(NonStarterParts + 2, items.Count);
            var parts = items.Where(SalvageRules.IsPart).ToList();
            CollectionAssert.AreEqual(Parts.All.Where(p => !Parts.IsStarter(p.Id)).Select(p => p.Id), parts.Select(SalvageRules.PartId), "table order, starters out");
            CollectionAssert.AreEqual(new[] { SalvageRules.SupplyItem, SalvageRules.Slot3Item }, items.Skip(parts.Count));
        }

        [Test]
        public void Pool_LeavesOutAnOwnedPart_AnUnlockedSupply_AndAnOpenThirdSlot()
        {
            var s = Fresh(); s.Owned.Add(new OwnedPart { Id = "rail" }); s.NetUnlocked[NetsightRules.Supply] = true;
            var items = SalvageRules.Items(SalvageRules.Pool(s));
            CollectionAssert.DoesNotContain(items, SalvageRules.PartItem("rail")); CollectionAssert.DoesNotContain(items, SalvageRules.SupplyItem);
            CollectionAssert.Contains(items, SalvageRules.Slot3Item);
            s.HandOpen = 3; CollectionAssert.DoesNotContain(SalvageRules.Items(SalvageRules.Pool(s)), SalvageRules.Slot3Item);
        }

        [Test]
        public void Pool_IsEmptyForAPilotWithEverything_AndPickGivesNothing()
        {
            var s = Everything();
            Assert.AreEqual(0UL, SalvageRules.Pool(s)); Assert.AreEqual(0, SalvageRules.Items(0).Count);
            for (int seed = 1; seed < 20; seed++) Assert.AreEqual(SalvageRules.NoItem, SalvageRules.Pick(SalvageRules.Pool(s), seed, 0, 1), "no crate for a pilot with every item");
            Assert.AreEqual(0UL, new Campaign(s, P).ToLoadout().CratePool);
        }

        [Test]
        public void Pick_IsUniform_NoRarityWeight()
        {
            ulong pool = SalvageRules.Pool(Fresh()); int n = SalvageRules.Items(pool).Count; const int Trials = 20000;
            var counts = new Dictionary<int, int>();
            for (int seed = 1; seed <= Trials; seed++) { int it = SalvageRules.Pick(pool, seed, 0, 1); counts[it] = counts.TryGetValue(it, out var c) ? c + 1 : 1; }
            Assert.AreEqual(n, counts.Count, "every item turns up");
            double want = (double)Trials / n;
            foreach (var kv in counts) Assert.That(kv.Value, Is.InRange(want * 0.8, want * 1.2), $"item {kv.Key}: {kv.Value} of {want:F0}");
        }

        [Test]
        public void Pick_IsADeterministicFunctionOfSeedPilotAndCrate()
        {
            ulong pool = SalvageRules.Pool(Fresh());
            for (int seed = 1; seed < 50; seed++) Assert.AreEqual(SalvageRules.Pick(pool, seed, 1, 2), SalvageRules.Pick(pool, seed, 1, 2));
            Assert.AreEqual(SalvageRules.Pick(pool, 12345, 0, 1), SalvageRules.Pick(pool, 12345, 0, 1));
        }

        [Test]
        public void Pick_DiffersPerPilotAndPerCrate()
        {
            ulong pool = SalvageRules.Pool(Fresh()); bool pilotDiffers = false, crateDiffers = false;
            for (int seed = 1; seed < 100; seed++)
            {
                if (SalvageRules.Pick(pool, seed, 0, 1) != SalvageRules.Pick(pool, seed, 1, 1)) pilotDiffers = true;
                if (SalvageRules.Pick(pool, seed, 0, 1) != SalvageRules.Pick(pool, seed, 0, 2)) crateDiffers = true;
            }
            Assert.IsTrue(pilotDiffers, "two pilots on one seed do not get a forced match"); Assert.IsTrue(crateDiffers, "a second crate is its own draw");
        }

        [Test]
        public void Pick_NeverTouchesTheMainRngStream()
        {
            var a = new SplitMix(99); var b = new SplitMix(99);
            ulong pool = SalvageRules.Pool(Fresh()); for (int i = 0; i < 10; i++) SalvageRules.Pick(pool, 99, 0, i);
            for (int i = 0; i < 5; i++) Assert.AreEqual(a.Next(), b.Next());
            Assert.AreEqual(a.S, b.S);
        }

        [Test]
        public void Pick_OnlyGivesAnItemFromThePool()
        {
            var s = Fresh(); s.Owned.Add(new OwnedPart { Id = "rail" }); ulong pool = SalvageRules.Pool(s);
            for (int seed = 1; seed < 500; seed++) Assert.IsTrue(SalvageRules.InPool(pool, SalvageRules.Pick(pool, seed, 0, 1)));
        }

        [Test]
        public void Apply_APart_MakesItOwnedFree_NotFitted_AndNew()
        {
            var s = Fresh(); s.Bank = 5;
            Assert.IsTrue(SalvageRules.Apply(s, SalvageRules.PartItem("mortar")));
            var c = new Campaign(s, P);
            Assert.IsTrue(c.Owns("mortar")); Assert.AreNotEqual("mortar", c.FittedIn(Slot.Shoulder)); Assert.AreEqual(5, s.Bank, "free");
            CollectionAssert.Contains(s.NewIds, "mortar"); Assert.IsNull(s.Validate(P));
            Assert.IsNull(c.Fit(Slot.Shoulder, "mortar"), "free to fit");
        }

        [Test]
        public void Apply_Supply_UnlocksIt_AndMarksIt()
        {
            var s = Fresh(); Assert.IsTrue(SalvageRules.Apply(s, SalvageRules.SupplyItem));
            Assert.IsTrue(s.NetUnlocked[NetsightRules.Supply]); CollectionAssert.Contains(s.NewIds, CampaignSave.NewSupply); Assert.IsNull(s.Validate(P));
        }

        [Test]
        public void Apply_SlotThree_OpensTheThirdHandSlot()
        {
            var s = Fresh(); Assert.AreEqual(2, s.HandOpen); Assert.IsTrue(SalvageRules.Apply(s, SalvageRules.Slot3Item));
            Assert.AreEqual(3, s.HandOpen); CollectionAssert.Contains(s.NewIds, CampaignSave.NewSlot3); Assert.IsNull(s.Validate(P));
        }

        [Test]
        public void Apply_Twice_IsANoOp_ForEveryKind()
        {
            foreach (var item in SalvageRules.Items(SalvageRules.Pool(Fresh())))
            {
                var s = Fresh(); Assert.IsTrue(SalvageRules.Apply(s, item), $"item {item}");
                int owned = s.Owned.Count, open = s.HandOpen, marks = s.NewIds.Count; bool supply = s.NetUnlocked[NetsightRules.Supply];
                Assert.IsFalse(SalvageRules.Apply(s, item), $"item {item} twice");
                Assert.AreEqual(owned, s.Owned.Count); Assert.AreEqual(open, s.HandOpen); Assert.AreEqual(marks, s.NewIds.Count); Assert.AreEqual(supply, s.NetUnlocked[NetsightRules.Supply]);
                Assert.IsNull(s.Validate(P));
            }
        }

        [Test]
        public void Apply_ToOneSave_LeavesAnotherUntouched()
        {
            var a = Fresh(); var b = Fresh();
            SalvageRules.Apply(a, SalvageRules.PartItem("rail")); SalvageRules.Apply(a, SalvageRules.Slot3Item);
            Assert.AreEqual(2, b.HandOpen); Assert.IsFalse(new Campaign(b, P).Owns("rail")); Assert.AreEqual(0, b.NewIds.Count);
        }

        [Test]
        public void Apply_RefusesACodeThatIsNoItem()
        {
            var s = Fresh(); Assert.IsFalse(SalvageRules.Apply(s, 0)); Assert.IsFalse(SalvageRules.Apply(s, 77)); Assert.IsFalse(SalvageRules.Apply(s, -3));
            Assert.AreEqual(0, s.NewIds.Count);
        }

        [Test]
        public void MarkSeen_ClearsTheNewChip()
        {
            var s = Fresh(); SalvageRules.Apply(s, SalvageRules.PartItem("rail")); Assert.IsTrue(SalvageRules.IsNew(s, "rail"));
            SalvageRules.MarkSeen(s, "rail"); Assert.IsFalse(SalvageRules.IsNew(s, "rail")); Assert.IsTrue(new Campaign(s, P).Owns("rail"));
        }

        [Test]
        public void TheExtract_BanksTheCrateItem_AndADeathDoesNot()
        {
            var c = new Campaign(Fresh(), P); c.BeginRaid();
            c.Advance(new RaidResult { Scrap = 3, MaxArmor = 100, CrateItem = SalvageRules.PartItem("rail") });
            Assert.IsTrue(c.Owns("rail")); Assert.AreEqual(3, c.Save.Bank);
            var d = new Campaign(Fresh(), P); d.BeginRaid(); d.Lose();
            Assert.IsFalse(d.Owns("rail"), "a death loses the crate: no result is ever applied");
            c.Advance(new RaidResult { Scrap = 0, MaxArmor = 100, CrateItem = SalvageRules.PartItem("rail") });
            Assert.AreEqual(1, c.Save.Owned.Count(o => o.Id == "rail"), "a second crate item changes nothing");
        }

        [Test]
        public void ToLoadout_CarriesThePool_AndTheStarterHasNone()
        {
            var s = Fresh(); Assert.AreEqual(SalvageRules.Pool(s), new Campaign(s, P).ToLoadout().CratePool); Assert.AreNotEqual(0UL, new Campaign(s, P).ToLoadout().CratePool);
            Assert.AreEqual(0UL, Loadout.Starter().CratePool);
        }

        [Test]
        public void TheLoadoutHash_CoversThePoolOnlyWhenSet()
        {
            var a = Loadout.Starter(); ulong h0 = a.Hash(); var b = Loadout.Starter(); b.CratePool = 1;
            Assert.AreNotEqual(h0, b.Hash()); Assert.AreEqual(h0, Loadout.Starter().Hash());
        }

        [Test]
        public void Pick_OnAPoolOfJunkBitsOnly_GivesNothing_AndDoesNotThrow()
        {
            ulong junk = 1UL << 50;
            Assert.AreEqual(0, SalvageRules.Items(junk).Count); Assert.IsFalse(SalvageRules.HasItems(junk));
            Assert.AreEqual(SalvageRules.NoItem, SalvageRules.Pick(junk, 1, 0, 1));
            Assert.AreEqual(0UL, SalvageRules.Mask(junk)); Assert.IsTrue(SalvageRules.HasItems(SalvageRules.Pool(Fresh())));
        }

        [Test]
        public void Apply_OnASaveWithNoNetsightArray_DoesNotThrow()
        {
            var s = Fresh(); s.NetUnlocked = null;
            Assert.DoesNotThrow(() => SalvageRules.Apply(s, SalvageRules.SupplyItem));
            Assert.IsFalse(SalvageRules.Apply(s, SalvageRules.SupplyItem));
            Assert.DoesNotThrow(() => SalvageRules.Pool(s));
            Assert.IsTrue(SalvageRules.Apply(s, SalvageRules.Slot3Item), "the other items still apply");
        }

        // ---- one crate item per climb (GDD-D92)

        [Test]
        public void ACrateItemExtracted_SetsTheFlag_AndTheNextRaidHasNoPool()
        {
            var c = new Campaign(Fresh(), P); Assert.AreNotEqual(0UL, c.ToLoadout().CratePool);
            c.BeginRaid(); c.Advance(new RaidResult { Scrap = 1, MaxArmor = 100, CrateItem = SalvageRules.PartItem("rail") });
            Assert.IsTrue(c.Save.CrateTaken); Assert.AreEqual(0UL, c.ToLoadout().CratePool, "the second raid of the climb carries no crate");
        }

        [Test]
        public void AnExtractWithoutACrateItem_LeavesTheFlagDown()
        {
            var c = new Campaign(Fresh(), P); c.BeginRaid(); c.Advance(new RaidResult { Scrap = 1, MaxArmor = 100 });
            Assert.IsFalse(c.Save.CrateTaken); Assert.AreNotEqual(0UL, c.ToLoadout().CratePool);
        }

        [Test]
        public void ANewClimb_CarriesACrateAgain()
        {
            var c = new Campaign(Fresh(), P); c.Save.Level = P.MaxLevel; c.Save.Highest = P.MaxLevel; c.BeginRaid();
            c.Advance(new RaidResult { Scrap = 1, MaxArmor = 100, CrateItem = SalvageRules.PartItem("rail") });
            Assert.AreEqual(1, c.Save.Level, "the climb finished"); Assert.IsFalse(c.Save.CrateTaken); Assert.AreNotEqual(0UL, c.ToLoadout().CratePool);
            Assert.IsTrue(c.Owns("rail"), "the item itself is kept");
        }

        [Test]
        public void ADeath_LosesTheItem_SoTheFlagStaysUnset()
        {
            var c = new Campaign(Fresh(), P); c.BeginRaid(); c.Lose();
            Assert.IsFalse(c.Save.CrateTaken); Assert.IsFalse(c.Owns("rail"));
        }

        [Test]
        public void ADeathThatLosesTheClimb_ClearsTheFlag_ForTheNextClimb()
        {
            var c = new Campaign(Fresh(), P); c.Save.Level = 3; c.Save.Highest = 3; c.Save.CrateTaken = true; c.BeginRaid(); c.Lose();
            Assert.AreEqual(1, c.Save.Level); Assert.IsFalse(c.Save.CrateTaken);
            var d = new Campaign(Fresh(), P); d.Save.CrateTaken = true; d.BeginRaid(); d.Lose();
            Assert.IsTrue(d.Save.CrateTaken, "a death on level 1 does not end a climb");
        }

        [Test]
        public void TheFlag_SurvivesTheSaveFile_AndAnOldFileReadsItFalse()
        {
            var s = Fresh(); s.CrateTaken = true;
            var back = UnityEngine.JsonUtility.FromJson<CampaignSave>(UnityEngine.JsonUtility.ToJson(s)); back.Migrate();
            Assert.IsTrue(back.CrateTaken); Assert.IsNull(back.Validate(P));
            var old = UnityEngine.JsonUtility.FromJson<CampaignSave>(UnityEngine.JsonUtility.ToJson(Fresh()).Replace("\"CrateTaken\":false,", "").Replace(",\"CrateTaken\":false", ""));
            Assert.IsFalse(old.CrateTaken);
        }

        // GDD-D184 (3): a part the pilot sold never comes back from a crate (no crate-to-sale farm).
        [Test] public void ASoldPart_NeverComesBackFromACrate()
        {
            var s = Fresh(); var c = new Campaign(s, P); s.Bank = 1000;
            Assert.IsNull(c.Buy("rail")); Assert.IsNull(c.Sell("rail"));
            int rail = SalvageRules.PartItem("rail");
            Assert.IsFalse(SalvageRules.InPool(SalvageRules.Pool(s), rail), "not in the pool");
            for (int seed = 1; seed < 400; seed++) Assert.AreNotEqual(rail, SalvageRules.Pick(SalvageRules.Pool(s), seed, 0, 1));
            Assert.IsFalse(SalvageRules.Apply(s, rail), "and never applied"); Assert.IsFalse(c.Owns("rail"));
            Assert.IsTrue(SalvageRules.InPool(SalvageRules.Pool(s), SalvageRules.PartItem("shotgun")), "an unsold part still can");
        }
    }
}
