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
        public Campaign(CampaignSave save, RulesProfile rules = null) { Save = save; Rules = rules ?? RulesProfile.Default; if (save != null) save.Vows &= Vows.KeptMask | CampaignSave.RelinkSpikeBit; }   // GDD-D224, GDD-D233: a cut vow is lost at load (a carried Relink spike stays)

        // GDD-D144, TDD-D49 (Proposed): the rules under the vows this save holds. No vows: Rules itself. The campaign's own sums (max
        // armour, the Chapel repair price) and the solo raid read this; Rules stays the base the vows apply to.
        RulesProfile vowedFor; int vowedMask = -1;
        public RulesProfile VowedRules
        {
            get
            {
                int m = Save.Vows & Vows.AllMask;
                if (vowedMask != m || vowedFor == null) { vowedFor = Vows.Apply(Rules, m); vowedMask = m; }
                return vowedFor;
            }
        }

        // TDD-D50: marks the campaign as dev (a dev console command edited it). Nothing clears it: Advance, Lose, LeaveOp and a finished
        // climb keep it; only CampaignSave.NewCampaign starts clean.
        public void MarkDev() => Save.Dev = true;
        public bool IsDev => Save.Dev;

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

        // ---- the new campaign's opening (GDD-D181): which beats are done, and the three that change the save
        public int OpeningBits => Save.Opening;
        public bool OpeningHas(int bit) => Opening.Has(Save.Opening, bit);
        /// The garage beats are done (a frame equipped, every power calibrated): DROP IN goes live and the Undercity opens on the map.
        public bool OpeningGarageDone => Opening.GarageDone(Save.Opening);
        public void MarkOpening(int bit) => Save.Opening |= bit & Opening.All;
        /// Beat 3: EQUIP on the first frame. Every default part goes on (the starter loadout), and the frame counts as chosen.
        public void EquipFirstFrame()
        {
            for (int i = 0; i < Parts.SlotCount; i++)
            {
                var st = Parts.Starter[i]; if (st == null) continue;
                if (!Owns(st)) Save.Owned.Add(new OwnedPart { Id = st });
                Save.Fitted[i] = st;
            }
            MarkOpening(Opening.FrameEquipped);
        }
        /// Beat 6: Dao's first visit gives Opening.DaoGift scrap, once a campaign. True when it paid now.
        public bool MeetDao()
        {
            if (OpeningHas(Opening.DaoMet)) return false;
            MarkOpening(Opening.DaoMet);
            Save.Bank = (int)Math.Min(Rules.MaxBank, (long)Save.Bank + Opening.DaoGift);
            return true;
        }
        /// Tests and the QA run only (GDD-D249, no player path): skip the first garage visit (frame equipped with its defaults, powers calibrated). Dao's greeting still waits.
        public void SkipOpening() { if (!OpeningHas(Opening.FrameEquipped)) EquipFirstFrame(); MarkOpening(Opening.SkipBits); }   // tests and the QA run only, GDD-D249; a refit made after EQUIP stays
        public string FittedIn(Slot s) => Save.Fitted[(int)s];

        public Loadout ToLoadout()
        {
            var l = new Loadout();
            for (int i = 0; i < Parts.SlotCount; i++) l.Fitted[i] = Save.Fitted[i];
            if (Loadout.HandValid(Save.Hand)) l.Hand = (byte[])Save.Hand.Clone();
            for (int id = 0; id < l.NetMk.Length && Save.NetMk != null && id < Save.NetMk.Length; id++) l.NetMk[id] = (byte)Math.Max(1, Math.Min(3, (int)Save.NetMk[id]));
            foreach (var o in Save.Owned) { l.Wear[o.Id] = o.Wear; l.Mk[o.Id] = o.Mk; }
            // One crate item per climb (GDD-D92) or per op: inside an op, none on a Sweep, a replayed step or an op whose crate was banked (EX-4),
            // and only on the op's uplink raid (campaign spec section 5, review M1)
            bool none = Save.OpState != null && Save.OpState.InOp
                ? !Rules.CratePerOp || CurrentStep != StepKind.Uplink || !StepPaysFull() || Save.OpState.CrateBanked(Save.OpState.Op)
                : Save.CrateTaken;
            l.CratePool = none ? 0UL : SalvageRules.Pool(Save);
            return l;
        }

        // ---- the garage

        // Refits happen only before an op (kr0 2026-11-18, q-foundry-refit: "Only before the op"): no frame, part, loadout or upgrade
        // change once an op has moved on from its start. An Unknown stop offers repair (the Chapel), never a refit. Every refit action below
        // (SetHand, Fit, Upgrade, UpgradeNet) answers RefitRefused (Dao's Buy and Sell answer DaoClosed under the same rule, GDD-D184 (2)) while this is false; a view reads CanRefit to grey its controls and
        // shows RefitRefused. An op still at its first step (started, or lost and starting over: Step 0, nothing extracted) has not begun,
        // so it refits. Repair All of worn parts is upkeep, not a refit, and stays. A climb or dev raid (no op) refits as before.
        public const string RefitRefused = "no refits during an op: finish or leave it first (a Chapel offers repair)";
        public bool CanRefit()
        {
            var p = Save.OpState;
            return p == null || !p.InOp || p.Step == 0;
        }

        // Puts power 1, 4 or 5 in hand slot 0..2. A slot at or past HandOpen and a locked ability answer "locked"; Ping and id 2 are
        // refused ("no such slot or power"). A power already in another slot swaps places, so the hand never repeats. Returns null or why not.
        public string SetHand(int slot, int power)
        {
            if (!CanRefit()) return RefitRefused;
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
            if (!CanRefit()) return RefitRefused;
            if (!NetsightRules.Upgradable(id)) return "no such ability";
            if (!NetUnlocked(id)) return "locked";
            int mk = NetMkOf(id);
            if (mk >= 3) return "already Mk III";
            int price = NetsightRules.UpgradePrice(Rules, mk);
            if (Save.Bank < price) return "not enough scrap";
            Save.Bank -= price; Save.NetMk[id] = (byte)(mk + 1);
            return null;
        }

        public bool CanBuy(string id) { var p = Parts.Get(id); return p != null && !Owns(id) && Save.Bank >= Parts.Price(p, Rules); }

        // GDD-D184 (2), Proposed: buys a part from Dao. It pays the full garage price and goes in the inventory, not fitted, marked New
        // (fitting is Spooky J's, Fit). Dao trades under the refit rule (CanRefit: between ops and before an op's first mission), so a buy
        // mid-op can never shift a Night Bazaar stall's stock (exploit-hunter EX-1). Null, or why not.
        public const string DaoClosed = "Dao trades between ops: finish or leave the op first";
        public string Buy(string id)
        {
            if (!CanRefit()) return DaoClosed;
            var p = Parts.Get(id);
            if (p == null) return "unknown part";
            if (Owns(id)) return "already owned";
            int price = Parts.Price(p, Rules);
            if (Save.Bank < price) return "not enough scrap";
            Save.Bank -= price;
            Save.Owned.Add(new OwnedPart { Id = id });
            SalvageRules.MarkNew(Save, id);
            return null;
        }

        // ---- selling to Dao (GDD-D184 (3), Proposed)

        /// True while this part sits in one of the mech's slots.
        public bool IsFitted(string id) { if (id == null) return false; foreach (var f in Save.Fitted) if (f == id) return true; return false; }
        /// What Dao pays for an owned part now (Parts.SellPrice at its Mk and wear, base rules: no vow changes it); 0 when not owned.
        public int SellPrice(string id) { var p = Parts.Get(id); var o = Owned(id); return p == null || o == null ? 0 : Parts.SellPrice(p, o.Mk, o.Wear, Rules); }
        public const string SellStarter = "starter parts can't be sold", SellFitted = "take it off the mech first";
        /// Null when the part can be sold, else why not: not owned, a starter part, or fitted. Netsight unlocks are not parts and never sell.
        public string SellRefusal(string id)
        {
            if (Parts.Get(id) == null) return "unknown part";
            if (!Owns(id)) return "not owned";
            if (Parts.IsStarter(id)) return SellStarter;
            if (IsFitted(id)) return SellFitted;
            return null;
        }
        public bool CanSell(string id) => SellRefusal(id) == null;

        /// Sells an owned part to Dao: SellPrice goes into the bank (capped at MaxBank), the part leaves the inventory (its Mk and wear with
        /// it) and is marked sold, so a salvage crate never gives it back; it can be bought again at full price. Null, or why not.
        public string Sell(string id)
        {
            if (!CanRefit()) return DaoClosed;   // GDD-D184 (2), exploit-hunter EX-2: no selling mid-op either
            var why = SellRefusal(id);
            if (why != null) return why;
            int price = SellPrice(id);
            Save.Owned.Remove(Owned(id));
            Save.Bank = (int)Math.Min(Rules.MaxBank, (long)Save.Bank + price);
            if (Save.Sold == null) Save.Sold = new List<string>();
            if (!Save.Sold.Contains(id)) Save.Sold.Add(id);
            SalvageRules.MarkSeen(Save, id);
            return null;
        }

        // Fits an owned part (free), or empties a slot that has no starter part (id null).
        public string Fit(Slot slot, string id)
        {
            if (!CanRefit()) return RefitRefused;
            if (id == null) { if (Parts.Starter[(int)slot] != null) return "this slot can't be empty"; Save.Fitted[(int)slot] = null; ClampCarried(); return null; }
            var p = Parts.Get(id);
            if (p == null || p.Slot != slot) return "wrong slot";
            if (!Owns(id)) return "not owned";
            Save.Fitted[(int)slot] = id;
            ClampCarried();
            return null;
        }

        public int UpgradePrice(string id) { var p = Parts.Get(id); var o = Owned(id); return p == null || o == null || !p.IsWeapon || o.Mk >= 3 ? 0 : Parts.UpgradePrice(p, o.Mk, Rules); }

        public string Upgrade(string id)
        {
            if (!CanRefit()) return RefitRefused;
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
        public void BeginRaid(int seed = 0) => BeginRaid(seed, 0, 0);   // unstamped: a crash keeps the pre-6a rule

        // The same, stamped with the op step the raid plays (opId -1: a climb or dev raid), so a crash resolves the right way (EX-7).
        // GDD-D158 (7): a climb raid at level 1 starts the climb's clock fresh.
        public void BeginRaid(int seed, int opId, int opStep)
        {
            if (Save.InRaid && Save.InRaidCoop) ResolveInterrupted();   // a held co-op mark the pilot never rejoined for: it is lost now (round 4)
            Save.InRaid = true; Save.InRaidCoop = false; Save.InRaidLevel = Save.Level;
            Save.InRaidOp = opId; Save.InRaidStep = opStep;
            if (opId < 0 && Save.Level <= 1) Save.ClimbCrack = 0;
            if (SeedCode.IsValid(seed)) Save.ClimbSeed = seed;
        }

        // ---- the Crackdown clock (GDD-D158, Accepted by kr0 2026-11-21: "it's like risk of rain. during the op. the op ends and we're done")

        /// <summary>The climb's clock as the next climb raid starts it: 0 at level 1 (the climb starts over), else what the last climb raid left.</summary>
        public int ClimbCrackNow => Save.Level <= 1 ? 0 : Math.Max(0, Math.Min(CampaignSave.MaxCrack, Save.ClimbCrack));

        /// <summary>The meter this pilot's next solo raid starts at: the op's in an op, else the climb's.</summary>
        public int CrackNow { get { var p = Save.OpState; return p != null && p.InOp ? Math.Max(0, Math.Min(CampaignSave.MaxCrack, p.Crack)) : ClimbCrackNow; } }

        /// <summary>The meter for a room playing this op (opId > 0; -1 the climb): this pilot's op meter when its own op is that op, the climb's
        /// clock for a climb room, else -1 (this pilot's meter does not count: exploit-hunter EX-2).</summary>
        public int CrackFor(int opId)
        {
            var p = Save.OpState;
            if (opId > 0) return p != null && p.InOp && p.Op == opId ? Math.Max(0, Math.Min(CampaignSave.MaxCrack, p.Crack)) : -1;
            return opId < 0 ? ClimbCrackNow : -1;
        }

        /// <summary>A mission's end (extract, death or quit, before the loss is applied): the meter the raid ended at (a co-op room's end meter
        /// for every pilot whose own op is the room's op, EX-2) becomes this op's meter, never lower than it was (EX-3), or the climb's for a climb raid (opId -1). A raid of
        /// another pilot's op, or one unstamped (0), touches neither. True when a meter was set.</summary>
        /// <param name="reset">GDD-D208 (EX-5/GF-5): a Liberation extracted LIBERATED (Raid.CrackdownResets): this op's meter goes back to 0, so the next mission starts fresh.</param>
        public bool EndCrack(int opId, int end, bool reset = false)
        {
            end = Math.Max(0, Math.Min(CampaignSave.MaxCrack, end));
            var p = Save.OpState;
            if (opId > 0) { if (p == null || !p.InOp || p.Op != opId) return false; p.Crack = reset ? 0 : Math.Max(p.Crack, end); return true; }   // EX-3: never lowers this op's meter, but a Liberation's extract resets it
            if (opId < 0) { Save.ClimbCrack = end; return true; }
            return false;
        }

        // ---- the whole-op timer (GDD-D234, kr0 2026-12-01: "whole op timer"): the Alert Level panel's clock runs from the first mission's drop to
        // the op's end, like Risk of Rain 2's run timer. Mission time only: each finished mission's Raid.Tick is banked here; the ? stop's screen
        // and the city map do not count. It starts over with every new run of the op (StartOp, a lost op, a won op: OpProgress.Clear, LoseOp).

        /// <summary>The op time banked before the next mission of this op (opId > 0), in sim ticks: this pilot's own when its op in progress is
        /// that op, else 0 (a climb raid, another pilot's op).</summary>
        public int OpTicksFor(int opId)
        {
            var p = Save.OpState;
            return opId > 0 && p != null && p.InOp && p.Op == opId ? Math.Max(0, Math.Min(OpProgress.MaxOpTicks, p.OpTicks)) : 0;
        }

        /// <summary>A mission's end (extract, death or quit; called with EndCrack, before the extract or the loss is applied): the raid's own
        /// mission time (Raid.Tick) is added to this op's timer. Only this pilot's own op takes it. True when it banked. A lost op then starts the
        /// timer over (LoseOp), and the op's last extract clears it with the op.</summary>
        public bool EndOpTime(int opId, int ticks)
        {
            var p = Save.OpState;
            if (opId <= 0 || p == null || !p.InOp || p.Op != opId) return false;
            p.OpTicks = (int)Math.Min(OpProgress.MaxOpTicks, (long)Math.Max(0, p.OpTicks) + Math.Max(0, ticks));
            return true;
        }

        // An extract: the player banks its wallet, its fitted non-starter parts wear by WearShare x damage taken / max armour,
        // and the climb goes up a level (EX-7). Extracting the last level completes the climb: back to level 1, keeping everything.
        public void Advance(RaidResult res)
        {
            BankExtract(res);
            var r = Save.Records;
            if (Save.Level >= Rules.MaxLevel) { r.ClimbsComplete++; Save.Level = 1; Save.CrateTaken = false; }   // a new climb may carry a crate again
            else { Save.Level++; Save.Highest = Math.Max(Save.Highest, Save.Level); }
        }

        public bool ClimbCompleteAfter(int level) => level >= Rules.MaxLevel;

        // A death (or a raid left mid-way): back to DeathResetLevel; the raid's scrap is lost, parts and the bank stay, no wear.
        // The seed is not kept: every drop-in rolls a new one (kr0 2026-11-02, supersedes EX-3).
        public void Lose(int? resetLevel = null)
        {
            Save.InRaid = false; Save.Records.Deaths++;
            int before = Save.Level;
            Save.Level = Math.Max(1, Math.Min(resetLevel ?? Rules.DeathResetLevel, Save.Level));
            if (Save.Level < before) Save.CrateTaken = false;   // the climb is lost: the next one may carry a crate (the item itself was lost with the death)
        }

        /// <summary>Marks the raid begun as a co-op raid (HlGame.StartNetDrop, after BeginRaid): a crash then waits for the host's result.</summary>
        public void MarkCoopRaid() { if (Save.InRaid) Save.InRaidCoop = true; }

        /// <summary>True while a co-op raid's mark is held after a load, waiting for the host's recorded result (OpFlow.RoomEnd).</summary>
        public bool CoopEndPending => Save.InRaid && Save.InRaidCoop;

        // On load: a raid left without an end event counts as a death. A raid stamped with an op step (BeginRaid's opId > 0) is that raid
        // lost: in this pilot's own step the op is lost (GDD-D158 (4): a crash is a wipe; LoseOp), anyone else's (a guest in another pilot's op)
        // counts the death and moves nothing (LoseOp(false), EX-7). A climb or dev raid (-1) is the climb's death. A file from before
        // slice 6a (0) keeps the old rule: inside an op the op's raid, else the climb's.
        // holdCoop (the game's load, round 4): a co-op raid's mark is kept for the host's result instead (CoopEndPending); false resolves it.
        public bool ResolveInterrupted(bool holdCoop = false)
        {
            if (!Save.InRaid) return false;
            if (holdCoop && Save.InRaidCoop) return false;
            Save.InRaidCoop = false;
            var p = Save.OpState;
            if (Save.InRaidOp > 0) LoseOp(p != null && p.InOp && p.Op == Save.InRaidOp && p.Step == Save.InRaidStep);
            else if (Save.InRaidOp == 0 && p != null && p.InOp) LoseOp();
            else Lose();
            return true;
        }

        // One extract's banking, shared by the climb and the ops: the wallet, the crate item, wear on fitted non-starter parts
        // (WearShare x damage taken / max armour) and the records.
        // sweep: the raid pays at Sweep rates (a Sweep, a replayed step, a foreign step), so the new-poster bonus does too (exploit-hunter EX-3).
        void BankExtract(RaidResult res, bool sweep = false)
        {
            Save.Bank = Math.Min(Rules.MaxBank, Save.Bank + res.Scrap);
            if (res.CrateItem != 0)   // the salvage crate's item: owned free (a death never reaches here)
            {
                SalvageRules.Apply(Save, res.CrateItem);
                if (Save.OpState == null || !Save.OpState.InOp) Save.CrateTaken = true;   // no more crates this climb; an op keeps its own mark (CrateOps, review L5)
            }
            float wear = Rules.WearShare * res.Taken / Math.Max(1f, res.MaxArmor);
            foreach (var id in Save.Fitted)
            {
                if (id == null || Parts.IsStarter(id)) continue;
                var o = Owned(id); if (o != null) o.Wear = Math.Min(1f, o.Wear + wear);
            }
            Save.InRaid = false;
            var r = Save.Records; r.Extracts++; r.MostBanked = Math.Max(r.MostBanked, res.Scrap);
            r.BestCombo = Math.Max(r.BestCombo, res.BestCombo);
            r.Torn = (int)Math.Min(SaveRecords.MaxTorn, Math.Max(0L, (long)r.Torn + Math.Max(0, res.Propaganda)));   // GDD-D135: the tally banks where scrap banks (EX-3: clamped, never wraps)
            // GDD-D140 (TDD-D45): each cut this pilot tore and had not collected pays Collection.NewPosterBonus (the tear's 1 was paid in the raid)
            // and joins the collection, once per cut per save; GDD-D141: the monsters this pilot killed join the bestiary. Unknown bits are dropped.
            // I3: a cut CollectTorn already filed this raid (or in a raid the pilot then lost) is in Posters with its bonus owed: it pays here, once.
            int cuts = res.PropCuts & Collection.PosterMaskAll;
            int newCuts = cuts & (~r.Posters | r.PostersOwed);
            long bonus = (long)Collection.Count(newCuts) * Collection.NewPosterBonus;
            if (sweep) bonus = SweepScrap((int)bonus);   // at most 126, so the int cast is safe
            Save.Bank = (int)Math.Min(Rules.MaxBank, (long)Save.Bank + bonus);
            r.Posters |= cuts; r.PostersOwed &= ~newCuts;
            LastBonusCuts = newCuts;
            r.Bestiary |= res.Killed & Collection.MonsterMaskAll;
            ClampCarried();   // wear can lower the max under an op's stored armour
        }

        /// The cuts the last BankExtract paid the new-poster bonus for (the report's NEW POSTERS line). Not saved; the Runtime zeroes it at a drop in.
        public int LastBonusCuts;

        /// I3 (kr0's web report row I3, 2026-11-22): the cuts a pilot tore join the collection the moment they are torn, not at the bank, so a
        /// death, a lost raid or a quit keeps them. Each cut new to Posters is also owed its NewPosterBonus, which BankExtract pays on an
        /// extract that carries the cut (unchanged: a bonus is scrap, and scrap banks only on an extract). A dev campaign files nothing
        /// (TDD-D50); the caller skips a raid that banks nothing (a dev raid or room). Returns true when the collection grew (the caller saves).
        public bool CollectTorn(int cuts)
        {
            if (Save.Dev) return false;
            var r = Save.Records ?? (Save.Records = new SaveRecords());
            int fresh = cuts & Collection.PosterMaskAll & ~r.Posters;
            if (fresh == 0) return false;
            r.Posters |= fresh; r.PostersOwed |= fresh;
            return true;
        }

        /// kr0 2026-11-23 (Review Desk q-collection-at-tear: "Monsters follow posters too"): a monster the pilot kills joins the bestiary the
        /// moment it dies, not at the bank, so a death, a lost raid or a quit keeps it. A monster carries no bonus, so nothing is owed (BankExtract
        /// still ORs res.Killed in, a no-op for kinds filed here). A dev campaign files nothing (TDD-D50); the caller skips a raid that banks
        /// nothing and gates the Warden (CampaignExtensions.KillsFiled). Returns true when the bestiary grew (the caller saves).
        public bool CollectKilled(int killed)
        {
            if (Save.Dev) return false;
            var r = Save.Records ?? (Save.Records = new SaveRecords());
            int fresh = killed & Collection.MonsterMaskAll & ~r.Bestiary;
            if (fresh == 0) return false;
            r.Bestiary |= fresh;
            return true;
        }

        // ---- the ops (GDD-D123/D124, campaign spec sections 4 and 5, TDD-D40, exploit-hunter 2026-11-16 EX-1 to EX-9). The climb's
        // Advance and Lose stay for the old path until slice 6a moves the game onto ops.

        public OpProgress Progress => Save.OpState;
        public OpDef CurrentOp => Save.OpState != null && Save.OpState.InOp ? Ops.Get(Save.OpState.Op) : null;
        // The step to play next, or null outside an op.
        public StepKind? CurrentStep { get { var op = CurrentOp; return op == null ? (StepKind?)null : op.Route[Save.OpState.Step]; } }
        public bool AtRestStop { get { var k = CurrentStep; return k.HasValue && Ops.IsRestStop(k.Value); } }

        // GDD-D153 (3): the type of the Unknown stop the pilot stands on, or null when the current step is a mission or no op is in progress.
        // Fixed by the op's seed, the run count and the step (Stops.TypeAt), so a death, a quit or a code load shows the same type.
        public StopType? CurrentStop => CurrentStopFor(false);
        // GDD-D153 (10): in a co-op op every Unknown stop plays as a Chapel (repair, no vows) until stops ride the room setup.
        public StopType? CurrentStopFor(bool coop)
        {
            var op = CurrentOp; if (op == null || !AtRestStop) return null;
            if (coop) return StopType.Chapel;
            var p = Save.OpState;
            return Stops.TypeAt(p.OpSeed, p.Run, op.Route, p.Step);
        }

        // The alert the next raid of the op runs at (1..MaxAlert): the op's own. 0 outside an op. (The Salvage yard's +1 left with the yard, GDD-D153.)
        public int AlertNow
        {
            get
            {
                var op = CurrentOp; if (op == null) return 0;
                return Math.Max(1, Math.Min(Rules.MaxAlert, op.Alert));
            }
        }

        // The fitted mech's max armour as a whole number (an op starts here; carried armour is clamped to it).
        public int MaxArmorNow() => Math.Max(1, (int)Math.Floor(ToLoadout().Derive(VowedRules).MaxArmor + 0.5f));
        // The lowest armour an op's raid starts with: MinStartArmorFrac of the max, rounded up (EX-5: no death loop at 12 armour).
        public int MinStartArmor() => Math.Min(MaxArmorNow(), (int)Math.Ceiling(MaxArmorNow() * Math.Max(0f, Rules.MinStartArmorFrac)));
        // The armour the next raid starts with: carried inside an op (clamped to the max after a refit, never under the floor),
        // full outside one (the garage repairs for free only between ops).
        public int ArmorNow() => Save.OpState != null && Save.OpState.InOp ? Math.Max(MinStartArmor(), Math.Min(Save.OpState.CarriedArmor, MaxArmorNow())) : MaxArmorNow();

        // Keeps the stored armour inside the fitted mech's max after a refit (Validate checks it).
        void ClampCarried()
        {
            var p = Save.OpState; if (p == null || !p.InOp) return;
            int max = MaxArmorNow();
            p.CarriedArmor = Math.Min(p.CarriedArmor, max); p.CheckpointArmor = Math.Min(p.CheckpointArmor, max);
        }

        // Starts op id at full armour, or resumes it at its last Unknown stop with the armour it had there when it is the op in
        // progress: never a restart (EX-2). A fresh start (a first run, a Sweep, or a start after leaving) is a new run: the run count goes up
        // by one and the op's stops draw anew (GDD-D153 (3)); a resume moves nothing. A taken op runs as a Sweep, decided by this pilot's own Done bit, never by the caller.
        // The seed (SeedCode range; anything else falls back to the save's raid seed) becomes the save's seed base the first time
        // any op starts; each op's seed is then Ops.SeedFor(base, id), so no quit, leave or restart rerolls it (EX-8, review L6). Starting a different op while one is in progress is refused: LeaveOp first.
        // Returns null or why not.
        public string StartOp(int id, int seed = 0)
        {
            var p = Save.OpState; var op = Ops.Get(id);
            if (Save.InRaid) return "in a raid";   // review L3
            if (p == null || op == null) return "no such op";
            if (!p.IsUnlocked(id)) return "locked";
            if (p.InOp)
            {
                if (p.Op != id) return $"op {p.Op} is in progress";
                return null;   // GDD-D158 (4): a quit at a stop or the city map keeps the op where it stands (no checkpoint rewind)
            }
            if (!Ops.DistrictBuilt(op.District)) return "not built yet: its district is not in this build";   // GDD-D153 (1): only built districts start
            var unbuilt = Ops.FirstUnbuilt(id);   // no stand-ins (kr0 2026-11-18): an op with a step kind that is not built yet is not startable
            if (unbuilt.HasValue) return $"not built yet: its route has a {unbuilt.Value} step (it opens when {Ops.UnbuiltKinds(id)} {(Ops.UnbuiltKinds(id).Contains(",") ? "are" : "is")} built)";
            p.Clear();
            p.InOp = true; p.Op = id; p.Sweep = p.IsDone(id);
            p.Run = p.Run < int.MaxValue ? p.Run + 1 : 1;   // GDD-D153 (3): a new run, so the stops draw anew
            if (p.SeedBase == 0) p.SeedBase = SeedCode.IsValid(seed) ? seed : SeedCode.IsValid(Save.ClimbSeed) ? Save.ClimbSeed : 1;
            p.OpSeed = Ops.SeedFor(p.SeedBase, id);
            p.CarriedArmor = p.CheckpointArmor = MaxArmorNow();   // an op starts at full armour
            return null;
        }

        // Leaves the op in progress without taking it. Banked scrap, unlocks, the paid steps and the crate mark stay, so starting it
        // again pays a step that already paid at Sweep rates (EX-1, EX-2). Refused mid-raid: a raid ends as an extract or a loss.
        public string LeaveOp()
        {
            if (Save.InRaid) return "in a raid";
            if (Save.OpState == null || !Save.OpState.InOp) return "no op in progress";
            Save.OpState.Clear();
            return null;
        }

        // True when this pilot's current step would pay in full: a first run of the op and a step that has not paid before.
        public bool StepPaysFull() { var p = Save.OpState; return CurrentOp != null && !p.Sweep && !p.StepPaid(p.Op, p.Step); }

        // An extract. The result must name this pilot's own op and step and say the pilot was there (EX-3); anything else (a guest
        // in someone else's op, a stale result) only banks the scrap at SweepPay with no crate item and moves nothing, and the
        // return says so. A matching extract banks in full on a step's first pay, else at SweepPay with no crate (a Sweep, or a
        // step replayed after a checkpoint resume: EX-1); carries ArmorEnd as a whole number clamped to the max; and moves to the
        // next step. Extracting the last step (the uplink raid) takes the district's node if this pilot's own save can (EX-3)
        // and unlocks the next ops; reaching an Unknown stop saves the op there (the checkpoint, GDD-D153 (2)). Null: the route moved.
        public string CompleteRaid(RaidResult res)
        {
            var p = Save.OpState; var op = CurrentOp;
            if (!res.Present) return "not present at the extract: nothing banked";
            bool mine = op != null && res.OpId == op.Id && res.OpStep == p.Step && res.Kind == op.Route[p.Step] && Ops.IsRaid(res.Kind);
            if (!mine)
            {
                res.Scrap = SweepScrap(res.Scrap); res.CrateItem = 0;
                BankExtract(res, sweep: true);
                return op == null ? "no op in progress: banked at Sweep pay" : "not this pilot's op step: banked at Sweep pay";
            }
            bool full = StepPaysFull();
            if (!full) res.Scrap = SweepScrap(res.Scrap);
            if (!full || !Rules.CratePerOp || p.CrateBanked(op.Id) || op.Route[p.Step] != StepKind.Uplink) res.CrateItem = 0;   // the crate is the uplink raid's only
            BankExtract(res, sweep: !full);
            if (full) p.MarkPaid(op.Id, p.Step);
            if (res.CrateItem != 0) p.CrateOps |= Ops.Bit(op.Id);
            p.Step++;
            if (p.Step >= op.Route.Length)
            {
                if (Ops.Unlockable(op.Id, p.Done) && p.IsUnlocked(op.Id)) p.Take(op.Id);   // the node is taken for good
                p.Clear(); return null;
            }
            float end = Math.Max(0f, Math.Min(MaxArmorNow(), res.ArmorEnd));
            p.CarriedArmor = Math.Max(1, (int)Math.Ceiling(end));   // a mech that got out with any armour carries at least 1
            if (Ops.IsRestStop(op.Route[p.Step])) ReachRestStop();
            return null;
        }

        int SweepScrap(int scrap) => Math.Max(0, (int)Math.Floor(scrap * Rules.SweepPay + 0.5f));

        // Saves the op at the Unknown stop it stands on (GDD-D153 (2): every stop is the checkpoint): a later death resumes here. A new
        // stop's stall buys start empty. Returns null or why not.
        public string ReachRestStop()
        {
            var p = Save.OpState;
            if (!AtRestStop) return "not at a stop";
            if (p.Checkpoint != p.Step) p.StallBought = 0;   // slice 3's "this visit": the buys belong to the checkpoint stop
            p.Checkpoint = p.Step; p.CheckpointArmor = p.CarriedArmor;
            return null;
        }

        // Moves on from the stop to the next step of the route. The armour a death goes back to is set here, after any
        // repair or refit at the stop (EX-5). Leaving a solo Defector or Night Bazaar walks on: its one choice is made (GDD-D153 (4)), so a
        // death back to it shows what was taken and offers nothing new. A Chapel's vow is answered before its Continue. A co-op visit (a
        // Chapel for the room, GDD-D153 (10)) closes the stop's solo choice too (exploit-hunter 2026-11-20 EX-1): a later solo resume at the
        // same stop shows its own type with nothing left to take, never a Defector deal or Bazaar stock after the co-op repair.
        public string LeaveRestStop(bool coop = false)
        {
            var bad = ReachRestStop();
            if (bad != null) return bad;
            if (coop || CurrentStop == StopType.Defector || CurrentStop == StopType.Bazaar) Save.OpState.MarkStopDone(Save.OpState.Step);
            ClampCarried();
            Save.OpState.CheckpointArmor = Save.OpState.CarriedArmor;
            Save.OpState.Step++;
            return null;
        }

        // Quitting from a stop keeps the op there: relaunching it (StartOp) resumes at this stop, the same type with what was taken. A co-op
        // visit's quit closes the stop's solo choice (EX-1, as LeaveRestStop).
        public string QuitAtRestStop(bool coop = false)
        {
            var bad = ReachRestStop();
            if (bad == null && coop) Save.OpState.MarkStopDone(Save.OpState.Step);
            return bad;
        }

        // kr0 2026-11-23: "it doesn't make sense to pay to repair at the chapel": the Chapel repairs for free (the Night Bazaar's stall still charges).
        public int SafehouseRepairPrice(int armour) => 0;

        // Repairs up to this much armour at a Chapel (capped at the mech's max) and pays for it. Repair stays open after the stop's choice
        // (GDD-D153 (4)). Returns null or why not. coop: the co-op Chapel (GDD-D153 (10)).
        public string SafehouseRepair(int armour, bool coop = false)
        {
            var p = Save.OpState;
            if (CurrentStopFor(coop) != StopType.Chapel) return "not at a Chapel";
            ClampCarried();
            int now = Math.Min(p.CarriedArmor, MaxArmorNow());
            int add = Math.Min(armour, MaxArmorNow() - now);
            if (add <= 0) return armour <= 0 ? "nothing to repair" : "armour is full";
            int price = SafehouseRepairPrice(add);
            if (Save.Bank < price) return "not enough scrap";
            Save.Bank -= price;
            p.CarriedArmor = now + add;
            if (p.Checkpoint == p.Step) p.CheckpointArmor = p.CarriedArmor;
            if (coop) p.MarkStopDone(p.Step);   // EX-1: a co-op repair at the Chapel rate closes the stop's solo choice (no deal or stock after it)
            return null;
        }

        // ---- Chapel vows (GDD-D144, TDD-D49; GDD-D153 (6): offered once a visit, a later Chapel in this run or another offers again)

        // The vows this Chapel offers (up to 3, the same each time this run meets it: Vows.Offer by op seed, run count and step), or null
        // when this step is not a Chapel, its choice was made this run, or the pilot holds every vow. coop: GDD-D153 (10), a co-op stop is a
        // Chapel with repair and no vows, so it never offers (the Runtime decides co-op once, on arrival at the stop: HlGame.ArriveAtStop).
        public VowDef[] VowOffer(bool coop = false)
        {
            var p = Save.OpState;
            if (coop || CurrentStopFor(false) != StopType.Chapel || p.StopAnswered(p.Step)) return null;
            var offer = Vows.Offer(p.OpSeed, p.Run, p.Step, Save.Vows);
            return offer.Length == 0 ? null : offer;
        }

        // GDD-D144 (kr0 2026-11-20): the vows this Chapel shows and its chapel art join the pilot's collection the moment they are
        // shown (a stop is between missions: nothing to bank or lose). The Runtime calls it when the stop screen opens; TakeVow and
        // SkipVow call it too, so an answered offer is always collected. An answered offer shows no vows, but the chapel still counts. A
        // dev campaign adds nothing (TDD-D50). Returns true when the collection grew (the caller saves). coop: the co-op Chapel shows its
        // art but no vows, so only the art is collected.
        public bool SeeSafehouse(bool coop = false)
        {
            if (Save.Dev || CurrentStopFor(coop) != StopType.Chapel) return false;
            var r = Save.Records ?? (Save.Records = new SaveRecords());
            int vows = r.VowsSeen, chapels = r.Chapels;
            var offer = VowOffer(coop);
            if (offer != null) foreach (var v in offer) r.VowsSeen |= v.Bit;
            r.Chapels |= 1 << Collection.ChapelFor(Save.OpState.Op);
            return r.VowsSeen != vows || r.Chapels != chapels;
        }

        // Takes one of the offered vows for the rest of the campaign. Returns null or why not (a co-op stop offers none).
        public string TakeVow(int id, bool coop = false)
        {
            var offer = VowOffer(coop);
            if (offer == null) return "no vow is offered here";
            if (Array.FindIndex(offer, v => v.Id == id) < 0) return "that vow is not offered";
            SeeSafehouse();
            var p = Save.OpState;
            Save.Vows |= 1 << id;
            p.MarkStopDone(p.Step);
            ClampCarried();   // Glass and Quick Feet lower the max
            return null;
        }

        // Walks on with no vow: the offer is answered and does not come back this run.
        public string SkipVow(bool coop = false)
        {
            if (VowOffer(coop) == null) return "no vow is offered here";
            SeeSafehouse();
            var p = Save.OpState; p.MarkStopDone(p.Step);
            return null;
        }

        // ---- Meet the Defector (GDD-D153 (8), slice 2; GDD-D158): Expunge records or Stolen plans, one a visit, or walk on. Solo only: a co-op stop
        // is a Chapel (GDD-D153 (10)), so every call here reads the solo draw and the Runtime never offers it in co-op.

        // True while this solo stop is a Defector whose choice is still open.
        public bool DefectorOpen { get { var p = Save.OpState; return CurrentStopFor(false) == StopType.Defector && !p.StopAnswered(p.Step); } }
        public int WipePrice() => Stops.WipePrice(Rules, AlertNow);
        public int PlansPrice() => Stops.PlansPrice(Rules, AlertNow);
        // The Plans this Defector offers (Stops.Unit types, up to Stops.PlansCards, none already exposed); empty when not a Defector or every
        // offerable type is exposed (8 with a Warden in the rules, 7 without). GDD-D233: back beside Expunge records.
        public int[] PlansOffer()
        {
            var p = Save.OpState;
            if (CurrentStopFor(false) != StopType.Defector) return new int[0];
            return Stops.PlansOffer(p.OpSeed, p.Run, p.Step, p.Exposed, WaveTable.WardenSwitch(Rules));
        }

        // GDD-D158 (6), Expunge records (renamed from Wipe the file): takes Stops.ExpungeCrack off this op's Crackdown meter at once, never
        // below 0, at WipePrice. Refused (greyed) while the meter is at 0. The only way the meter falls. Null or why not.
        public string TakeExpunge()
        {
            if (!DefectorOpen) return "no deal is offered here";
            if (Save.OpState.Crack <= 0) return "no records to expunge";
            int price = WipePrice();
            if (Save.Bank < price) return "not enough scrap";
            var p = Save.OpState;
            Save.Bank -= price; p.Crack = Math.Max(0, p.Crack - Stops.ExpungeCrack); p.MarkStopDone(p.Step);
            return null;
        }

        // GDD-D158 (5), Stolen plans (renamed from St0len OEM Plans): about 1 in Stops.PlansOneIn of the named type's mobs carry a weak point
        // (x Stops.PlansDamage) to the end of this op, and this op's Crackdown meter jumps Stops.PlansCrack at once (clamped). The first time a
        // pilot acquires a type's plans, its weak-point lore joins the monster collection for good (Records.PlansLore; none on a dev campaign).
        // unit must be one of PlansOffer. Null or why not.
        public string TakePlans(int unit)
        {
            if (!DefectorOpen) return "no deal is offered here";
            if (Array.IndexOf(PlansOffer(), unit) < 0) return "those plans are not offered here";
            int price = PlansPrice();
            if (Save.Bank < price) return "not enough scrap";
            var p = Save.OpState;
            Save.Bank -= price; p.Exposed |= 1 << unit; p.MarkStopDone(p.Step);
            p.Crack = (int)Math.Min(CampaignSave.MaxCrack, (long)Math.Max(0, p.Crack) + Stops.PlansCrack);
            if (!Save.Dev) { var r = Save.Records ?? (Save.Records = new SaveRecords()); r.PlansLore |= 1 << unit; }
            return null;
        }

        // Walks on from the Defector with no deal: the choice is made and does not come back this run.
        public string WalkOnFromDefector()
        {
            if (!DefectorOpen) return "no deal is offered here";
            var p = Save.OpState; p.MarkStopDone(p.Step);
            return null;
        }

        // The rules a solo raid plays under, over r (the vowed rules, or a dev profile): the types this op's Stolen plans exposed and the
        // meter it starts at (GDD-D158: the op's, or the climb's outside an op; CrackNow) and the op time banked (GDD-D234). r itself when none is set, so a raid with nothing
        // exposed and a meter at 0 is the same raid as before.
        public RulesProfile StopRules(RulesProfile r)
        {
            var p = Save.OpState; if (r == null) r = Rules;
            int exposed = p != null && p.InOp ? p.Exposed & Stops.ExposedMaskAll : 0;
            int start = CrackNow, relinks = CarriesRelink ? 1 : 0;   // GDD-D240: a carried Relink spike arms the solo raid
            int opTicks = p != null && p.InOp ? OpTicksFor(p.Op) : 0;   // GDD-D234: the op timer banked so far (a view input, never hashed)
            if (exposed == 0 && start == 0 && relinks == 0 && opTicks == 0) return r;
            return r.With(q => { q.WeakPoints = exposed; q.CrackStart = start; q.Relinks = relinks; q.OpTicksStart = opTicks; });
        }

        // ---- the Relink spike (GDD-D162, GDD-D240, kr0 2026-12-01: "Bazaar only"): a fixed card beside the stall's weapon, a flat cheap price,
        // one carried, kept across missions, ops and a lost op until it fires; never in a Chapel. Solo only for now (the co-op jack is backlog).

        public bool CarriesRelink => Save != null && (Save.Vows & CampaignSave.RelinkSpikeBit) != 0;
        public int RelinkPrice => Math.Max(0, Rules.RelinkPrice);
        /// <summary>True while the stall shows the Relink card: the stall is open this visit (a solo Bazaar, not walked on).</summary>
        public bool RelinkOnSale => StallOpen;

        /// <summary>Buys a Relink spike at the stall: pays RelinkPrice and carries it. It takes no goods slot and never closes the stall. Null or why not.</summary>
        public string BuyRelink()
        {
            if (!StallOpen) return "the stall is closed";
            if (CarriesRelink) return "you already carry one";
            if (Save.Bank < RelinkPrice) return "not enough scrap";
            Save.Bank -= RelinkPrice; Save.Vows |= CampaignSave.RelinkSpikeBit;
            return null;
        }

        /// <summary>The carried spike fired in a solo raid (Mech.RelinkUsed): it is spent at once, whatever happens after (a lost mission, a quit, a
        /// crash), GDD-D162 (6). True when one was dropped (save the file).</summary>
        public bool SpendRelink()
        {
            if (!CarriesRelink) return false;
            Save.Vows &= ~CampaignSave.RelinkSpikeBit; return true;
        }

        // ---- the Night Bazaar (GDD-D153 (7), slice 3): Dao's stall. Up to three goods the pilot lacks, each bought once, as many as the bank
        // covers, owned for good and fitted at once (the only refit during an op), until the pilot walks on; repair at 1 scrap per 2 armour
        // stays open. Solo only (a co-op stop is a Chapel).

        public bool AtBazaar => CurrentStopFor(false) == StopType.Bazaar;
        // True while the stall still sells this visit (the stop's choice not made: no walk on, no Continue).
        public bool StallOpen { get { var p = Save.OpState; return AtBazaar && !p.StopAnswered(p.Step); } }
        // The stall's goods this visit (Stops good indexes), empty away from a Bazaar.
        public int[] StallStock()
        {
            if (!AtBazaar) return new int[0];
            var p = Save.OpState;
            return Stops.StallStock(Save, p.OpSeed, p.Run, p.Step, p.StallBought);
        }
        public bool StallSold(int good) { var p = Save.OpState; return p != null && good >= 0 && good < Stops.GoodCount && (p.StallBought >> good & 1) != 0; }
        public int StallPrice(int good) => Stops.GoodPrice(Rules, good);
        // The armour a malfunction burns: MalfunctionArmor of the mech's max, rounded half up.
        public int MalfunctionLoss() => (int)Math.Floor(MaxArmorNow() * Stops.MalfunctionArmor + 0.5f);

        public string BuyAtStall(int slot) => BuyAtStall(slot, out _);
        // Buys the weapon on the stall's card: pays StallPrice, owns it for good (SalvageRules.Apply) and fits it now (the part it replaces stays
        // owned). GDD-D224: one weapon a visit, so any buy already made at this stop (an older save's included) refuses another. Null or why not.
        public string BuyAtStall(int slot, out bool malfunction)
        {
            malfunction = false;
            if (!StallOpen) return "the stall is closed";
            var stock = StallStock();
            if (slot < 0 || slot >= stock.Length) return "no such good";
            int good = stock[slot];
            if (StallSold(good) || Save.OpState.StallBought != 0) return "already bought";
            int item = Stops.GoodItem(good);
            if (!SalvageRules.InPool(SalvageRules.Pool(Save), item)) return "already owned";
            int price = StallPrice(good);
            if (Save.Bank < price) return "not enough scrap";
            var p = Save.OpState;
            Save.Bank -= price;
            SalvageRules.Apply(Save, item);
            p.StallBought |= 1 << good;
            FitStallGood(good);
            if (Stops.Malfunctions(p.OpSeed, p.Run, p.Step, good))
            {
                malfunction = true;
                p.CarriedArmor = Math.Max(1, Math.Min(p.CarriedArmor, MaxArmorNow()) - MalfunctionLoss());
            }
            ClampCarried();
            if (p.Checkpoint == p.Step) p.CheckpointArmor = p.CarriedArmor;
            return null;
        }

        void FitStallGood(int good)
        {
            if (good >= 0 && good < Stops.BazaarWeapons.Count)
            {
                var part = Parts.Get(Stops.BazaarWeapons[good]);
                Save.Fitted[(int)part.Slot] = part.Id;
                return;
            }
            if (!Loadout.HandValid(Save.Hand)) Save.Hand = Loadout.MigrateHand(Save.Hand);
            if (good == Stops.SupplyGood)
            {
                if (Array.IndexOf(Save.Hand, (byte)NetsightRules.Supply) >= 0) return;
                for (int i = 0; i < Save.HandOpen && i < Save.Hand.Length; i++) if (Save.Hand[i] == 0) { Save.Hand[i] = (byte)NetsightRules.Supply; return; }
                return;   // no empty slot: it waits for the garage
            }
            if (good == Stops.Slot3Good)
            {
                int last = Loadout.HandSize - 1;
                if (Save.HandOpen <= last || Save.Hand[last] != 0) return;
                foreach (int power in new[] { NetsightRules.Blackout, NetsightRules.Decoy, NetsightRules.Supply })
                    if (NetUnlocked(power) && Array.IndexOf(Save.Hand, (byte)power) < 0) { Save.Hand[last] = (byte)power; return; }
            }
        }

        // Walks on from the stall: it closes for this visit (repair stays open).
        public string WalkOnFromStall()
        {
            if (!StallOpen) return "the stall is closed";
            var p = Save.OpState; p.MarkStopDone(p.Step);
            return null;
        }

        // Scrap to repair this much armour at the stall: 1 per StallArmourPerScrap armour (2), rounded up.
        public int StallRepairPrice(int armour) { int per = StallArmourPerScrap; return armour <= 0 ? 0 : (armour + per - 1) / per; }
        /// <summary>Armour the stall repairs per scrap: Stops.BazaarRepairPerScrap, always (GDD-D224: Tithe is cut).</summary>
        public int StallArmourPerScrap => Stops.BazaarRepairPerScrap;

        // Repairs up to this much armour at the Night Bazaar (capped at the mech's max) and pays for it. Open before and after the choice.
        public string StallRepair(int armour)
        {
            var p = Save.OpState;
            if (!AtBazaar) return "not at the Night Bazaar";
            ClampCarried();
            int now = Math.Min(p.CarriedArmor, MaxArmorNow());
            int add = Math.Min(armour, MaxArmorNow() - now);
            if (add <= 0) return armour <= 0 ? "nothing to repair" : "armour is full";
            int price = StallRepairPrice(add);
            if (Save.Bank < price) return "not enough scrap";
            Save.Bank -= price;
            p.CarriedArmor = now + add;
            if (p.Checkpoint == p.Step) p.CheckpointArmor = p.CarriedArmor;
            return null;
        }

        // GDD-D158 (4): a lost mission loses the op. A wipe (or a lost Convoy truck), a quit or a crash in this pilot's own op raid: that raid's
        // scrap and crate item are lost (never banked) and the op starts over from its first step with full armour, a new run (its stops draw
        // anew), no stop choices or stall buys, no Stolen plans and a fresh meter. Kept: the bank, parts, vows, Bazaar goods, unlocks, the paid
        // steps (a replay pays at Sweep rates, EX-1) and the collection. ownStep false (a guest's death in someone else's op) counts the death and
        // moves nothing (EX-3). Every mission of every op, op 1's Liberation and Uplink raid included: kr0 2026-11-30, "Losing a mission
        // means you lose the OP run" (the GF-3 default that kept a lost op 1 Uplink raid at its step is gone).
        public void LoseOp(bool ownStep = true)
        {
            Save.InRaid = false; Save.Records.Deaths++;
            var p = Save.OpState;
            if (!ownStep || p == null || !p.InOp) return;
            p.Step = 0; p.Checkpoint = 0;
            p.Run = p.Run < int.MaxValue ? p.Run + 1 : 1;
            p.StopDone = 0; p.StallBought = 0; p.Exposed = 0; p.Crack = 0; p.OpTicks = 0;   // GDD-D234: the op timer starts over with the new run
            p.CarriedArmor = p.CheckpointArmor = MaxArmorNow();
        }
    }

    // What a finished raid hands the campaign for one player.
    public struct RaidResult
    {
        public int Scrap, BestCombo;
        public float Taken, MaxArmor;
        public int CrateItem;                         // the salvage crate item this player carried out (SalvageRules item code, 0: none)
        public int Propaganda;                        // GDD-D135: State boards this player tore down in the raid (banked into Records.Torn on an extract)
        public int PropCuts;                          // GDD-D140: the poster cuts this player tore in the raid (Collection bits; 0 for a downed pilot)
        public int Killed;                            // GDD-D141: the monsters this player landed the killing blow on (Collection bits; 0 for a downed pilot)
        // Ops (TDD-D40, exploit-hunter EX-3, EX-5); the climb ignores them. Present: this pilot extracted from this raid.
        public float ArmorEnd;                        // the mech's armour at the extract, carried to the op's next raid
        public int OpId, OpStep;                      // the op and route step the raid was started for
        public StepKind Kind;                         // the raid kind it played
        public bool Present;                          // covers EX-3's AliveAtActivation: in Hardlight a dead mech cannot extract
        public bool Coop;                             // a co-op raid (the net was live): it played without the solo stop rules (the exposed types)
    }
}
