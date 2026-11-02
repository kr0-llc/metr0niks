using System;
using System.Collections.Generic;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    // The climb's rules over one player's save (M2 plan): buy, fit (swapping to an owned part is free), Mk upgrades,
    // wear and Repair All, Advance on an extract, Lose on a death, and each level's plan. Engine-free; the Runtime
    // writes the save at the moments EX-1 names (Drop in, the death event, Extracted).
    public sealed class HlCampaign
    {
        public HlSave Save;
        public readonly RulesProfile Rules;
        public HlCampaign(HlSave save, RulesProfile rules = null) { Save = save; Rules = rules ?? RulesProfile.Default; }

        public LevelPlan Plan => PlanFor(Save.ClimbSeed);
        public LevelPlan PlanFor(int seed) => LevelPlan.For(seed, Save.Level);

        // Typed or rolled garage seed. A replay code "1234-L2" sets the seed and the level, so the same code is the same raid
        // (R1 of the answers review); plain text sets the seed only. Returns false for blank text (the caller keeps its rolled seed).
        public bool ApplyCode(string text, int rolledSeed)
        {
            bool typed = HlSeed.TryParseCode(text, out int seed, out int level);
            if (!typed) seed = rolledSeed;
            if (HlSeed.IsValid(seed)) Save.ClimbSeed = seed;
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
            foreach (var o in Save.Owned) { l.Wear[o.Id] = o.Wear; l.Mk[o.Id] = o.Mk; }
            return l;
        }

        // ---- the garage

        public bool CanBuy(string id) { var p = Parts.Get(id); return p != null && !Owns(id) && Save.Bank >= p.Price; }

        // Buys a part and fits it. Returns null, or why not.
        public string Buy(string id)
        {
            var p = Parts.Get(id);
            if (p == null) return "unknown part";
            if (Owns(id)) return "already owned";
            if (Save.Bank < p.Price) return "not enough scrap";
            Save.Bank -= p.Price;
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

        public int UpgradePrice(string id) { var p = Parts.Get(id); var o = Owned(id); return p == null || o == null || !p.IsWeapon || o.Mk >= 3 ? 0 : Parts.UpgradePrice(p, o.Mk); }

        public string Upgrade(string id)
        {
            var p = Parts.Get(id); var o = Owned(id);
            if (p == null || o == null) return "not owned";
            if (!p.IsWeapon) return "only weapons upgrade";
            if (o.Mk >= 3) return "already Mk III";
            int price = Parts.UpgradePrice(p, o.Mk);
            if (Save.Bank < price) return "not enough scrap";
            Save.Bank -= price; o.Mk++;
            return null;
        }

        public int RepairPrice(string id) { var p = Parts.Get(id); var o = Owned(id); return p == null || o == null ? 0 : Parts.RepairPrice(p, o.Wear); }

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

        // Marks the raid in the file. The seed is saved only if it fits Validate (it always should: HlSeed makes 1..Max).
        public void BeginRaid(int seed = 0)
        {
            Save.InRaid = true; Save.InRaidLevel = Save.Level;
            if (HlSeed.IsValid(seed)) Save.ClimbSeed = seed;
        }

        // An extract: player idx banks its own wallet, its fitted non-starter parts wear by 0.10 x damage taken / max armour,
        // and the climb goes up a level (EX-7). Extracting level 5 completes the climb: back to level 1, keeping everything.
        public void Advance(Raid raid, int idx)
        {
            var m = raid.Mechs[idx];
            Save.Bank = Math.Min(RulesProfile.Default.MaxBank, Save.Bank + m.Scrap);
            float wear = RulesProfile.Default.WearShare * m.Taken / Math.Max(1f, m.MaxArmor);
            foreach (var id in Save.Fitted)
            {
                if (id == null || Parts.IsStarter(id)) continue;
                var o = Owned(id); if (o != null) o.Wear = Math.Min(1f, o.Wear + wear);
            }
            Save.InRaid = false;
            var r = Save.Records; r.Extracts++; r.MostBanked = Math.Max(r.MostBanked, m.Scrap);
            if (raid.Overtime) r.Overtimes++;
            foreach (var w in raid.Stats.Players[Math.Min(idx, raid.Stats.Players.Length - 1)]) r.BestCombo = Math.Max(r.BestCombo, w.BestCombo);
            if (Save.Level >= RulesProfile.Default.MaxLevel) { r.ClimbsComplete++; Save.Level = 1; }
            else { Save.Level++; Save.Highest = Math.Max(Save.Highest, Save.Level); }
        }

        public bool ClimbCompleteAfter(int level) => level >= RulesProfile.Default.MaxLevel;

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
}
