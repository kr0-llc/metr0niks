using System;
using System.Collections.Generic;

namespace Metr0niks.Core
{
    // The Elite's salvage crate (GDD Garage and drop pods, GDD-D88): one random item the pilot lacks, free. Pure and per pilot:
    // the pool is a bitmask of the unowned non-starter parts in table order, then Supply if locked, then the third Netsight slot
    // if closed. An item is an int code: 0 none, 1..N a part (Parts.All index + 1), SupplyItem, Slot3Item. The pick draws from its
    // own stream derived from the raid seed, the pilot and the crate number (never the raid's main Rng), uniform, no rarity weight.
    public static class SalvageRules
    {
        public const int NoItem = 0, SupplyItem = 100, Slot3Item = 101;
        const int SupplyBit = 40, Slot3Bit = 41;                     // part i is bit i; Parts.All must stay under 40 rows

        public static bool IsPart(int item) => item >= 1 && item <= Parts.All.Length;
        public static string PartId(int item) => IsPart(item) ? Parts.All[item - 1].Id : null;
        public static int PartItem(string id) { int i = Parts.IndexOf(id); return i < 0 ? NoItem : i + 1; }
        public static bool IsItem(int item) => IsPart(item) || item == SupplyItem || item == Slot3Item;

        static int BitOf(int item) => IsPart(item) ? item - 1 : item == SupplyItem ? SupplyBit : item == Slot3Item ? Slot3Bit : -1;
        // Every bit a pool can hold: a bit per part, Supply and the third slot. A pool off the wire is masked to this.
        public static ulong ValidBits => ((1UL << Parts.All.Length) - 1) | (1UL << SupplyBit) | (1UL << Slot3Bit);
        public static ulong Mask(ulong pool) => pool & ValidBits;
        // True when the pool holds at least one real item (a junk bit alone is nothing to give).
        public static bool HasItems(ulong pool) => (pool & ValidBits) != 0;

        public static bool InPool(ulong pool, int item) { int b = BitOf(item); return b >= 0 && (pool >> b & 1UL) != 0; }

        // What this save lacks, as a mask (0: nothing left, no crate for this pilot).
        public static ulong Pool(CampaignSave save)
        {
            ulong m = 0;
            for (int i = 0; i < Parts.All.Length; i++)
            {
                var p = Parts.All[i];
                if (Parts.IsStarter(p.Id) || Owns(save, p.Id) || IsSold(save, p.Id)) continue;   // GDD-D184 (3): a sold part never comes back from a crate
                m |= 1UL << i;
            }
            if (!SupplyUnlocked(save)) m |= 1UL << SupplyBit;
            if (save.HandOpen < CampaignSave.MaxHandOpen) m |= 1UL << Slot3Bit;
            return m;
        }

        // The pool's items in order: parts in table order, Supply, the third slot.
        public static List<int> Items(ulong pool)
        {
            var l = new List<int>();
            for (int i = 0; i < Parts.All.Length; i++) if ((pool >> i & 1UL) != 0) l.Add(i + 1);
            if ((pool >> SupplyBit & 1UL) != 0) l.Add(SupplyItem);
            if ((pool >> Slot3Bit & 1UL) != 0) l.Add(Slot3Item);
            return l;
        }

        // Uniform pick from the pool, a fixed function of (raid seed, pilot, crate number). 0 for an empty pool.
        public static int Pick(ulong pool, int raidSeed, int pilotIdx, int crateNo)
        {
            var items = Items(pool);
            if (items.Count == 0) return NoItem;
            var h = StateHasher.Start(); h.U(0x5A17A6EUL); h.U((ulong)(uint)raidSeed); h.U((ulong)(uint)pilotIdx); h.U((ulong)(uint)crateNo);
            var rng = new SplitMix(0) { S = h.Value };
            return items[rng.Range(0, items.Count)];
        }

        // Gives the pilot the item for good. Idempotent: an item already held changes nothing (no second slot, no second marker).
        // A part is owned free and not fitted; Supply sets its unlock; the slot opens the third hand slot. Returns whether anything changed.
        public static bool Apply(CampaignSave save, int item)
        {
            if (!IsItem(item)) return false;
            if (IsPart(item))
            {
                string id = Parts.All[item - 1].Id;
                if (Owns(save, id) || IsSold(save, id)) return false;   // GDD-D184 (3): never a sold part (the pool already skips it)
                save.Owned.Add(new OwnedPart { Id = id }); Mark(save, id); return true;
            }
            if (item == SupplyItem)
            {
                if (SupplyUnlocked(save)) return false;
                if (save.NetUnlocked == null || save.NetUnlocked.Length != NetsightRules.IdCount) return false;   // a broken save is Validate's to refuse
                save.NetUnlocked[NetsightRules.Supply] = true; Mark(save, CampaignSave.NewSupply); return true;
            }
            if (save.HandOpen >= CampaignSave.MaxHandOpen) return false;
            save.HandOpen = CampaignSave.MaxHandOpen; Mark(save, CampaignSave.NewSlot3); return true;
        }

        public static string NewId(int item) => IsPart(item) ? PartId(item) : item == SupplyItem ? CampaignSave.NewSupply : item == Slot3Item ? CampaignSave.NewSlot3 : null;
        public static bool IsNew(CampaignSave save, string id) => save.NewIds != null && save.NewIds.Contains(id);
        public static void MarkSeen(CampaignSave save, string id) { if (save.NewIds != null) save.NewIds.Remove(id); }

        /// GDD-D184 (3): the pilot has sold this part to Dao at least once (CampaignSave.Sold). A crate never gives it again.
        public static bool IsSold(CampaignSave save, string id) => save.Sold != null && save.Sold.Contains(id);
        /// Shows the New chip on an item (a crate item, or a part bought from Dao, GDD-D184 (2)).
        public static void MarkNew(CampaignSave save, string id) => Mark(save, id);

        static void Mark(CampaignSave save, string id) { if (save.NewIds == null) save.NewIds = new List<string>(); if (!save.NewIds.Contains(id)) save.NewIds.Add(id); }
        static bool SupplyUnlocked(CampaignSave save) => save.NetUnlocked != null && save.NetUnlocked.Length == NetsightRules.IdCount && save.NetUnlocked[NetsightRules.Supply];
        static bool Owns(CampaignSave save, string id) { foreach (var o in save.Owned) if (o.Id == id) return true; return false; }
    }
}
