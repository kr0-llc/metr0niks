using System;
using System.Collections.Generic;
using Metr0niks.Core;

namespace Metr0niks.Core
{
    // The climb's rules over one player's save (M2 plan): buy, fit (swapping to an owned part is free), Mk upgrades,
    // wear and Repair All, Advance on an extract, Lose on a death, and each level's plan. Engine-free; the Runtime
    // writes the save at the moments EX-1 names (Drop in, the death event, Extracted).
    public sealed class Campaign
    {
        public CampaignSave Save;
        public readonly RulesProfile Rules;
        public Campaign(CampaignSave save, RulesProfile rules = null) { Save = save; Rules = rules ?? RulesProfile.Default; }

        public LevelPlan Plan => PlanFor(Save.ClimbSeed);
        public LevelPlan PlanFor(int seed) => LevelPlan.For(seed, Save.Level);

        // Typed or rolled garage seed. A replay code "1234-L2" sets the seed and the level, so the same code is the same raid
        // (R1 of the answers review); plain text sets the seed only. Returns false for blank text (the caller keeps its rolled seed).
        public bool ApplyCode(string text, int rolledSeed)
        {
            bool typed = SeedCode.TryParseCode(Rules, text, out int seed, out int level);
            if (!typed) seed = rolledSeed;
            if (SeedCode.IsValid(seed)) Save.ClimbSeed = seed;
            if (typed && level > 0) Save.Level = level;
            return typed;
        }
        public OwnedPart Owned(string id) { foreach (var o in Save.Owned) if (o.Id == id) return o; return null; }
        public bool Owns(string id) => Owned(id) != null;
        public string FittedIn(Slot s) => Save.Fitted[(int)s];

        public Loadout ToLoadout()
        {
            var l = new Loadout();
            for (int i = 0; i < Parts.SlotCount; i++) l.Fitted[i] = Save.Fitted[i];
            if (Loadout.HandValid(Save.Hand)) l.Hand = (byte[])Save.Hand.Clone();
            for (int id = 0; id < l.NetMk.Length && Save.NetMk != null && id < Save.NetMk.Length; id++) l.NetMk[id] = (byte)Math.Max(1, Math.Min(3, (int)Save.NetMk[id]));
            foreach (var o in Save.Owned) { l.Wear[o.Id] = o.Wear; l.Mk[o.Id] = o.Mk; }
            return l;
        }

        // ---- the garage

        // Puts power 1, 4 or 5 in hand slot 0..2. A slot at or past HandOpen and a locked ability answer "locked"; Ping and id 2 are
        // refused ("no such slot or power"). A power already in another slot swaps places, so the hand never repeats. Returns null or why not.
        public string SetHand(int slot, int power)
        {
            if (slot < 0 || slot >= Loadout.HandSize || !Loadout.InHandSet(power)) return "no such slot or power";
            if (slot >= Save.HandOpen || !NetUnlocked(power)) return "locked";
            if (!Loadout.HandValid(Save.Hand)) Save.Hand = Loadout.MigrateHand(Save.Hand);
            int at = Array.IndexOf(Save.Hand, (byte)power);
            if (at >= 0) Save.Hand[at] = Save.Hand[slot];
            Save.Hand[slot] = (byte)power;
            return null;
        }

        // ---- Netsight ability levels (GDD-D79): the weapon upgrade path again, one price ladder for every ability

        public bool NetUnlocked(int id) => id > 0 && Save.NetUnlocked != null && id < Save.NetUnlocked.Length && Save.NetUnlocked[id];
        public int NetMkOf(int id) => NetsightRules.Upgradable(id) && Save.NetMk != null && id < Save.NetMk.Length ? Math.Max(1, Math.Min(3, (int)Save.NetMk[id])) : 1;
        // 0 when the ability can't go up (Mk III, locked or not an ability).
        public int NetUpgradePrice(int id) => !NetsightRules.Upgradable(id) || !NetUnlocked(id) || NetMkOf(id) >= 3 ? 0 : NetsightRules.UpgradePrice(Rules, NetMkOf(id));

        public string UpgradeNet(int id)
        {
            if (!NetsightRules.Upgradable(id)) return "no such ability";
            if (!NetUnlocked(id)) return "locked";
            int mk = NetMkOf(id);
            if (mk >= 3) return "already Mk III";
            int price = NetsightRules.UpgradePrice(Rules, mk);
            if (Save.Bank < price) return "not enough scrap";
            Save.Bank -= price; Save.NetMk[id] = (byte)(mk + 1);
            return null;
        }

        // Is the part on sale yet? Starter parts and Shop parts once the highest level reached is SourceLevel; a Blueprint once
        // that level has been extracted (the highest level reached is above it; the last level needs a finished climb); a Crate
        // part once a salvage crate has carried it out. SourceLevel is capped at the profile's MaxLevel.
        public bool Unlocked(string id)
        {
            var p = Parts.Get(id); if (p == null) return false;
            if (Parts.IsStarter(id) || Owns(id)) return true;
            int lv = Math.Min(p.SourceLevel, Rules.MaxLevel);
            switch (p.Source)
            {
                case PartSource.Shop: return Save.Highest >= lv;
                case PartSource.Blueprint: return lv >= Rules.MaxLevel ? Save.Records.ClimbsComplete > 0 : Save.Highest > lv;
                default: return Save.Salvaged.Contains(id);
            }
        }

        public bool CanBuy(string id) { var p = Parts.Get(id); return p != null && !Owns(id) && Unlocked(id) && Save.Bank >= Parts.Price(p, Rules); }

        // Buys a part and fits it. Returns null, or why not.
        public string Buy(string id)
        {
            var p = Parts.Get(id);
            if (p == null) return "unknown part";
            if (Owns(id)) return "already owned";
            if (!Unlocked(id)) return "locked";
            int price = Parts.Price(p, Rules);
            if (Save.Bank < price) return "not enough scrap";
            Save.Bank -= price;
            Save.Owned.Add(new OwnedPart { Id = id });
            Save.Fitted[(int)p.Slot] = id;
            return null;
        }

        // Fits an owned part (free), or empties a slot that has no starter part (id null).
        public string Fit(Slot slot, string id)
        {
            if (id == null) { if (Parts.Starter[(int)slot] != null) return "this slot can't be empty"; Save.Fitted[(int)slot] = null; return null; }
            var p = Parts.Get(id);
            if (p == null || p.Slot != slot) return "wrong slot";
            if (!Owns(id)) return "not owned";
            Save.Fitted[(int)slot] = id;
            return null;
        }

        public int UpgradePrice(string id) { var p = Parts.Get(id); var o = Owned(id); return p == null || o == null || !p.IsWeapon || o.Mk >= 3 ? 0 : Parts.UpgradePrice(p, o.Mk, Rules); }

        public string Upgrade(string id)
        {
            var p = Parts.Get(id); var o = Owned(id);
            if (p == null || o == null) return "not owned";
            if (!p.IsWeapon) return "only weapons upgrade";
            if (o.Mk >= 3) return "already Mk III";
            int price = Parts.UpgradePrice(p, o.Mk, Rules);
            if (Save.Bank < price) return "not enough scrap";
            Save.Bank -= price; o.Mk++;
            return null;
        }

        public int RepairPrice(string id) { var p = Parts.Get(id); var o = Owned(id); return p == null || o == null ? 0 : Parts.RepairPrice(p, o.Wear, Rules); }

        public int RepairAllPrice()
        {
            int sum = 0; foreach (var o in OwnedInSlotOrder()) sum += RepairPrice(o.Id); return sum;
        }

        // Repair All in slot order; a part the scrap can't cover is skipped. Returns the scrap spent.
        public int RepairAll()
        {
            int spent = 0;
            foreach (var o in OwnedInSlotOrder())
            {
                int price = RepairPrice(o.Id);
                if (price <= 0 || price > Save.Bank) continue;
                Save.Bank -= price; spent += price; o.Wear = 0;
            }
            return spent;
        }

        List<OwnedPart> OwnedInSlotOrder()
        {
            var l = new List<OwnedPart>(Save.Owned);
            l.Sort((a, b) => { int s = Parts.Get(a.Id).Slot.CompareTo(Parts.Get(b.Id).Slot); return s != 0 ? s : string.CompareOrdinal(a.Id, b.Id); });
            return l;
        }

        // ---- the climb

        // Marks the raid in the file. The seed is saved only if it fits Validate (it always should: SeedCode makes 1..Max).
        public void BeginRaid(int seed = 0)
        {
            Save.InRaid = true; Save.InRaidLevel = Save.Level;
            if (SeedCode.IsValid(seed)) Save.ClimbSeed = seed;
        }

        // An extract: the player banks its wallet, its fitted non-starter parts wear by WearShare x damage taken / max armour,
        // and the climb goes up a level (EX-7). Extracting the last level completes the climb: back to level 1, keeping everything.
        public void Advance(RaidResult res)
        {
            Save.Bank = Math.Min(Rules.MaxBank, Save.Bank + res.Scrap);
            if (res.Crate != null) GrantSalvage(res.Crate);
            float wear = Rules.WearShare * res.Taken / Math.Max(1f, res.MaxArmor);
            foreach (var id in Save.Fitted)
            {
                if (id == null || Parts.IsStarter(id)) continue;
                var o = Owned(id); if (o != null) o.Wear = Math.Min(1f, o.Wear + wear);
            }
            Save.InRaid = false;
            var r = Save.Records; r.Extracts++; r.MostBanked = Math.Max(r.MostBanked, res.Scrap);
            if (res.Overtime) r.Overtimes++;
            r.BestCombo = Math.Max(r.BestCombo, res.BestCombo);
            if (Save.Level >= Rules.MaxLevel) { r.ClimbsComplete++; Save.Level = 1; }
            else { Save.Level++; Save.Highest = Math.Max(Save.Highest, Save.Level); }
        }

        // A salvage crate brought out of a raid: the part joins the garage for good (the shop price still applies). A part you already
        // have or have salvaged before pays Rules.SalvageRefund of its price instead. Returns the scrap refunded (0 for a new part).
        public int GrantSalvage(string id)
        {
            var p = Parts.Get(id);
            if (p == null || p.Source != PartSource.Crate) return 0;
            if (!Save.Salvaged.Contains(id) && !Owns(id)) { Save.Salvaged.Add(id); return 0; }
            int refund = (int)Math.Round(Parts.Price(p, Rules) * Rules.SalvageRefund);
            Save.Bank = Math.Min(Rules.MaxBank, Save.Bank + refund);
            return refund;
        }

        public bool ClimbCompleteAfter(int level) => level >= Rules.MaxLevel;

        // A death (or a raid left mid-way): back to DeathResetLevel; the raid's scrap is lost, parts and the bank stay, no wear.
        // The seed is not kept: every drop-in rolls a new one (kr0 2026-11-02, supersedes EX-3).
        public void Lose(int? resetLevel = null)
        {
            Save.InRaid = false; Save.Records.Deaths++;
            Save.Level = Math.Max(1, Math.Min(resetLevel ?? Rules.DeathResetLevel, Save.Level));
        }

        // On load: a raid left without an end event counts as a death.
        public bool ResolveInterrupted()
        {
            if (!Save.InRaid) return false;
            Lose(); return true;
        }
    }

    // What a finished raid hands the campaign for one player.
    public struct RaidResult
    {
        public int Scrap, BestCombo;
        public float Taken, MaxArmor;
        public bool Overtime;
        public string Crate;                          // the part id of a salvage crate this player carried out (null: none)
    }
}
