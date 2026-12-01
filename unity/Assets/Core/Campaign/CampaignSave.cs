using System;
using System.Collections.Generic;

namespace Metr0niks.Core
{
    [Serializable]
    public sealed class OwnedPart { public string Id; public float Wear; public int Mk = 1; }

    [Serializable]
    // Overtimes: retired by GDD-D102 (no Overtime); never counted or shown, kept so old saves and the share code still read.
    public sealed class SaveRecords
    {
        public int Extracts, Deaths, BestCombo, Overtimes, ClimbsComplete; public int MostBanked;
        // GDD-D135, TDD-D43 (Proposed): State propaganda boards this pilot tore down, lifetime. Banks only on an extract (as scrap does);
        // a save from before it reads 0 (JsonUtility leaves a missing field at 0, so no version bump). At most MaxTorn (EX-3).
        public int Torn;
        public const int MaxTorn = 1000000;
        // GDD-D140, GDD-D141, TDD-D45 (Proposed): the poster collection and the bestiary, bitmasks in Collection's order. Bank only on an
        // extract; a new campaign starts them empty. Validate refuses a bit past Collection.PosterCuts (14: State 8, ads 6) / Monsters.
        // A bestiary bit is a monster this pilot killed (kr0 2026-11-20), not one that spawned.
        public int Posters, Bestiary;
        // I3 (kr0's web report 2026-11-18, GDD text owed to the gdd-keeper): a cut joins Posters the moment the pilot tears it
        // (Campaign.CollectTorn), so a death or a lost raid keeps it; its NewPosterBonus still pays only on a bank. PostersOwed holds the cuts
        // collected that way whose bonus has not been banked yet (always inside Posters). A save from before it reads 0 (JsonUtility), so
        // nothing already collected is paid again; the resume code carries it in the poster int's high bits (CampaignCode.OwedShift).
        public int PostersOwed;
        // GDD-D144 (kr0 2026-11-20, save version 6): the vows this pilot has been shown at a Safehouse (a bit per Vows.All id, taken or not)
        // and the chapel arts seen (Collection.ChapelIds). Set the moment they are shown (Campaign.SeeSafehouse), never on a dev campaign;
        // a new campaign starts them empty. Validate refuses a bit past the tables.
        public int VowsSeen, Chapels;
        // GDD-D158 (5), exploit-hunter EX-5: the monsters whose Stolen plans this pilot has ever acquired, a bit per Stops.Unit (Stops.ExposedMaskAll).
        // Set the first time (Campaign.TakePlans, never on a dev campaign) and kept for good, even when the op is lost: the monster page's
        // weak-point lore. Save version 10, code version 15.
        public int PlansLore;
    }

    // One player's campaign file (versioned JSON data; the Runtime's HlSaveStore writes it with a temp file and a rename).
    // Public fields only so Unity's JsonUtility reads and writes it; the rules live in Campaign.
    [Serializable]
    public sealed class CampaignSave
    {
        public const int CurrentVersion = 15;   // 15: the whole-op timer, OpProgress.OpTicks (GDD-D234, kr0 2026-12-01; a version 14 save reads 0); 14: the Undercity's op is Liberation, ?, the Uplink raid (GDD-D210): an op in progress is cleared, op 1's paid steps go unless it is taken; 13: the op Crackdown (GDD-D158): OpProgress.Crack, ClimbCrack and Records.PlansLore; OpProgress.Wipe and Heat gone, Exposed cleared outside an op; 12: the parts sold to Dao (Sold, GDD-D184); 11: the new campaign's opening beats (Opening, GDD-D181); 10: four ops in story order, not six (GDD-D172); 9: OpProgress.Heat (the Plans' Crackdown cost) and Exposed uses all 8 bits (drone, tick, Warden; GDD-D153 (8) reworked); 8: the Defector and the Night Bazaar built (GDD-D153 slices 2, 3: StallBought is a bit per good, not per slot); 7: Unknown stops (GDD-D153): OpProgress.Run, StopDone (replaces VowAsked), Wipe, Exposed, StallBought; 6: the vows and chapel arts seen (GDD-D144 collection); 5: Safehouse vows (TDD-D49); 2: Netsight levels, unlocks and open hand slots (GDD-D79); 3: blueprints gone, NewIds (GDD-D88); 4: op progress (TDD-D40)
        public int Version = CurrentVersion;
        public int Bank;
        public int Opening = Metr0niks.Core.Opening.All;   // GDD-D181: the opening's beats done (Opening bits); HlGame.NewCampaign starts a player's campaign at 0
        public List<OwnedPart> Owned = new List<OwnedPart>();
        public string[] Fitted = new string[6];
        public int Level = 1, Highest = 1;
        public const int MaxSeed = 1 << 30;
        public int ClimbSeed = 1;                     // the seed of the last (or next) raid, kept so a run can be replayed (kr0 2026-11-02; supersedes EX-3)
        public bool InRaid;                           // set at Drop in, cleared at the end: a file left with it is a death
        public int InRaidLevel;
        // The op step the in-raid mark was set for (Foundry 6a, exploit-hunter EX-7): -1 a climb or dev raid, 0 unknown (a file from before
        // 6a), else the op id with InRaidStep its route step. ResolveInterrupted loses only this pilot's own step. A missing field reads 0.
        public int InRaidOp, InRaidStep;
        // The in-raid mark is a co-op raid's (GDD-D158 round 4, exploit-hunter EX-1 and EX-2): a crash or a drop there takes the host's
        // recorded result when the pilot rejoins the room (OpFlow.RoomEnd); the load holds it (ResolveInterrupted(holdCoop)) and the next
        // raid this pilot starts resolves it as lost. A JSON save without the field reads false, so no version bump (TDD-D50's bool rule).
        public bool InRaidCoop;
        public SaveRecords Records = new SaveRecords();
        public byte[] Hand = Loadout.DefaultHand();   // the Netsight hand, three power ids (Loadout.Hand); an old save without it reads as the default
        public byte[] NetMk = { 1, 1, 1, 1, 1, 1 };   // each Netsight ability's level 1..3 by power id (1, 3, 4, 5 used); never lost on a death
        public bool[] NetUnlocked = { false, true, false, true, true, false };   // by power id: Blackout, Ping, Decoy true; Supply false (the unlock rule is open: only the dev command sets it)
        public int HandOpen = 2;                      // hand slots open, 2 or 3 (the third is locked; the unlock rule is open)
        public const int MaxHandOpen = 3;
        // What a salvage crate gave that the garage has not shown yet: part ids, "supply", "slot3" (GDD-D88). Drives the "New" chip.
        // A version 2 save's Salvaged list is no longer read (JsonUtility drops the field; owned parts stay owned).
        public List<string> NewIds = new List<string>();
        // GDD-D92: a crate item has been extracted in this climb, so later raids of the climb carry no crate. Cleared when a climb ends (finished, or
        // a death that drops the level). A missing field reads false, so no version bump; the resume code carries it (version 4), or pasting a code would be a second crate.
        public bool CrateTaken;
        // GDD-D184 (3), save version 12: every part id this pilot has sold to Dao, ever (buying it back keeps the mark). A salvage crate never
        // gives one of these again (SalvageRules.Pool). A version 11 save reads it empty (nothing was ever sold). Never a starter part.
        public List<string> Sold = new List<string>();
        public const string NewSupply = "supply", NewSlot3 = "slot3";
        // The campaign's ops (TDD-D40): done and unlocked ops, and the place in the op being played. The op table is code data (Ops.All).
        public OpProgress OpState = OpProgress.Fresh();
        // GDD-D144, TDD-D49 (Proposed): the Chapel vows held, a bit per Vows.All id; lasts the whole campaign, a new campaign clears it.
        // Bit 30 (RelinkSpikeBit) is not a vow: it is the Relink spike the pilot carries (GDD-D162, GDD-D240), kept here so the save and the
        // code need no new field (as I3's owed bonuses ride the poster int); it also lasts until it fires or a new campaign.
        public int Vows;
        public const int RelinkSpikeBit = 1 << 30;
        // TDD-D50 (Accepted, kr0 2026-11-19; exploit-hunter EX-1): a dev console command edited this campaign. A dev campaign banks nothing
        // from a raid (HlGame.EndDevRaid) and the resume code carries the mark (op flag bit 2). Set by Campaign.MarkDev; only a new
        // campaign starts clean. A JSON save without the field reads false, so no version bump.
        public bool Dev;
        // GDD-D158 (Accepted, kr0 2026-11-21): the climb's own Crackdown clock (the op's lives in OpProgress.Crack). A climb raid starts at it and
        // banks its end meter into it; it goes back to 0 whenever the climb starts at level 1 (Campaign.ClimbCrackNow). 0..MaxCrack.
        public int ClimbCrack;
        public const int MaxCrack = int.MaxValue / 2;   // = HlTune.CrackMax (test-pinned): the meter has no top tier, only this guard

        public static CampaignSave NewCampaign(int climbSeed)
        {
            var s = new CampaignSave { ClimbSeed = climbSeed };
            for (int i = 0; i < Parts.SlotCount; i++)
            {
                s.Fitted[i] = Parts.Starter[i];
                if (Parts.Starter[i] != null) s.Owned.Add(new OwnedPart { Id = Parts.Starter[i] });
            }
            return s;
        }

        // Rejects every bad range (EX-8). Returns null when the file is fine, else what is wrong.
        public string Validate(RulesProfile rules)
        {
            if (Version < 1 || Version > CurrentVersion) return $"unknown save version {Version}";
            if (OpState == null) return "op progress missing";
            if ((Opening & ~Metr0niks.Core.Opening.All) != 0) return "an unknown opening beat is marked";
            var opBad = OpState.Validate(rules);
            if (opBad != null) return opBad;
            if ((Vows & ~(Metr0niks.Core.Vows.AllMask | RelinkSpikeBit)) != 0) return "a vow is held that does not exist";
            if (Bank < 0 || Bank > rules.MaxBank) return $"scrap {Bank} is out of range";
            if (ClimbCrack < 0 || ClimbCrack > MaxCrack) return $"climb Crackdown {ClimbCrack} is out of range";
            if (Records != null && (Records.PlansLore & ~Stops.ExposedMaskAll) != 0) return "the Stolen plans lore holds an unknown unit type";
            if (Records != null && (Records.Torn < 0 || Records.Torn > SaveRecords.MaxTorn)) return $"boards torn {Records.Torn} out of range";
            if (Records != null && (Records.Posters & ~Collection.PosterMaskAll) != 0) return "the poster collection holds an unknown cut";
            if (Records != null && (Records.PostersOwed & ~Records.Posters) != 0) return "a poster bonus is owed for a cut not collected";
            if (Records != null && (Records.Bestiary & ~Collection.MonsterMaskAll) != 0) return "the bestiary holds an unknown monster";
            if (Records != null && (Records.VowsSeen & ~Metr0niks.Core.Vows.AllMask) != 0) return "the vow collection holds an unknown vow";
            if (Records != null && (Records.Chapels & ~Collection.ChapelMaskAll) != 0) return "the chapel collection holds an unknown chapel";
            if (Level < 1 || Level > rules.MaxLevel) return $"level {Level} is out of range";
            if (Highest < 1 || Highest > rules.MaxLevel) return $"highest level {Highest} is out of range";
            if (Level > Highest + 1) return $"level {Level} is above the highest reached + 1";
            if (ClimbSeed <= 0 || ClimbSeed > MaxSeed) return "raid seed out of range";
            if (Owned == null || Fitted == null || Fitted.Length != Parts.SlotCount) return "missing parts";
            var seen = new HashSet<string>();
            foreach (var o in Owned)
            {
                var p = Parts.Get(o?.Id);
                if (p == null) return $"unknown part {o?.Id}";
                if (!seen.Add(o.Id)) return $"part {o.Id} owned twice";
                if (o.Mk < 1 || o.Mk > 3) return $"{o.Id} Mk {o.Mk} out of range";
                if (o.Wear < 0 || o.Wear > 1 || float.IsNaN(o.Wear)) return $"{o.Id} wear out of range";
            }
            var sold = new HashSet<string>();
            foreach (var id in Sold ?? new List<string>())
            {
                if (Parts.Get(id) == null) return $"sold part {id} is not a part";
                if (Parts.IsStarter(id)) return $"starter part {id} cannot have been sold";
                if (!sold.Add(id)) return $"part {id} marked sold twice";
            }
            foreach (var id in NewIds ?? new List<string>()) if (id != NewSupply && id != NewSlot3 && Parts.Get(id) == null) return $"new marker {id} is not an item";
            if (HandOpen < 2 || HandOpen > MaxHandOpen) return $"hand slots {HandOpen} out of range";
            if (NetMk == null || NetMk.Length != NetsightRules.IdCount) return "Netsight levels missing";
            if (NetUnlocked == null || NetUnlocked.Length != NetsightRules.IdCount) return "Netsight unlocks missing";
            for (int id = 0; id < NetsightRules.IdCount; id++)
            {
                if (NetMk[id] < 1 || NetMk[id] > 3) return $"Netsight level {NetMk[id]} out of range";
                if (NetMk[id] > 1 && (!NetsightRules.Upgradable(id) || !NetUnlocked[id])) return "a locked Netsight ability has a level above 1";
            }
            if (!Loadout.HandValid(Hand)) return "the Netsight hand must hold Blackout, Decoy or Supply, none twice";
            for (int i = 0; i < Loadout.HandSize; i++)
            {
                if (i >= HandOpen) { if (Hand[i] != 0) return "a locked hand slot holds an ability"; continue; }
                if (Hand[i] == 0) continue;   // an open slot may be empty
                if (!NetUnlocked[Hand[i]]) return "the hand holds a locked ability";
            }
            for (int i = 0; i < Fitted.Length; i++)
            {
                var id = Fitted[i];
                if (string.IsNullOrEmpty(id)) { if (Parts.Starter[i] != null) return $"slot {(Slot)i} is empty"; continue; }
                var p = Parts.Get(id);
                if (p == null) return $"unknown fitted part {id}";
                if ((int)p.Slot != i) return $"{id} is in the wrong slot";
                if (!seen.Contains(id)) return $"{id} is fitted but not owned";
            }
            if (OpState.InOp)
            {
                int max = new Campaign(this, rules).MaxArmorNow();   // the fitted mech's own max (exploit-hunter EX-7)
                if (OpState.CarriedArmor > max || OpState.CheckpointArmor > max) return "op armour above the mech's maximum";
            }
            return null;
        }

        // Older versions up to this one. A version 1 save had Supply in the hand's third slot, which is locked now: it loads the defaults
        // for the new fields (no other migration, GDD-D79). A missing array reads as its default.
        public void Migrate()
        {
            if (Version < 2) { Hand = Loadout.DefaultHand(); HandOpen = 2; }
            if (Version < 4 || OpState == null) OpState = OpProgress.ForOldSave(Records != null ? Records.Extracts : 0);   // TDD-D40: op 1 unlocked, done if the pilot ever extracted
            OpState.FillMissing();
            if (Version < 5) Vows = 0;   // TDD-D49: a version 4 save holds no vows
            if (Version < 6 && Records != null) { Records.VowsSeen = 0; Records.Chapels = 0; }   // GDD-D144: a version 5 save has seen nothing yet
            if (Version < 7)   // GDD-D153: no run counted, no stop answered, no Wipe, nothing exposed or bought; an op in progress counts as run 1 (no back-compat promised, kr0)
            {
                OpState.StopDone = 0; OpState.Exposed = 0; OpState.StallBought = 0;
                OpState.Run = OpState.InOp ? 1 : 0;
            }
            if (Version < 8) { OpState.StopDone = 0; OpState.StallBought = 0; }   // a version 7 save drew Chapels only and kept StallBought by stall slot: no choice carries over
            if (Version < 11) Opening = Metr0niks.Core.Opening.All;   // GDD-D181: a save from before the opening has played past it
            if (Version < 10)   // GDD-D172: six ops became four in story order; ops 1 and 2 keep their districts, the old ops 3 to 6 (other districts) are dropped
            {
                uint keep = Ops.Bit(1) | Ops.Bit(2);
                OpState.Done &= keep; OpState.CrateOps &= keep;
                OpState.Unlocked = (OpState.Unlocked & keep) | Ops.UnlockedBy(OpState.Done);
                if (OpState.InOp && OpState.Op > 2) OpState.Clear();
                for (int i = 2; i < OpState.Paid.Length; i++) OpState.Paid[i] = 0;
            }
            if (Version < 13)   // GDD-D158: a version 12 save starts every clock at 0 and keeps no Stolen plans outside an op (no shim: the per-raid meter had nothing to carry)
            {
                ClimbCrack = 0; OpState.Crack = 0;
                if (!OpState.InOp) OpState.Exposed = 0;
                if (Records != null) Records.PlansLore = 0;
            }
            if (Version < 14)   // GDD-D210: op 1's route grew from one Uplink raid to Liberation, ?, Uplink, so no op in progress carries over (no back-compat,
            {                   // kr0); the bank, parts, unlocks and taken ops stay. Op 1's paid bits meant the old route's steps: kept only when it is taken (a Sweep pays the share anyway).
                if (OpState.InOp) OpState.Clear();
                if (!OpState.IsDone(Ops.FirstLight) && OpState.Paid != null && OpState.Paid.Length > 0) OpState.Paid[0] = 0;
            }
            if (Version < 15) OpState.OpTicks = 0;   // GDD-D234: a version 14 save has no op timer: an op in progress starts it at 0 (its missions so far are not counted)
            OpState.DropLostRetry();   // kr0 2026-11-30: a lost op 1 Uplink raid waiting for its retry (the old GF-3 default) is a lost op
            if (Version < CurrentVersion) Version = CurrentVersion;
            if (NetMk == null) NetMk = new byte[] { 1, 1, 1, 1, 1, 1 };
            if (NetUnlocked == null) NetUnlocked = new[] { false, true, false, true, true, false };
            if (!Loadout.HandValid(Hand)) Hand = Loadout.MigrateHand(Hand);   // a hand with a removed power (Structural mark, Ping)
            if (NetUnlocked.Length == NetsightRules.IdCount)
            {
                bool closed = false;   // a locked ability, or one in a slot that is not open, goes back to the defaults
                for (int i = 0; i < Loadout.HandSize; i++) if (Hand[i] != 0 && (i >= HandOpen || !NetUnlocked[Hand[i]])) { Hand[i] = 0; closed = true; }
                if (closed) Hand = Loadout.MigrateHand(Hand);
            }
            if (NewIds == null) NewIds = new List<string>();
            if (Sold == null) Sold = new List<string>();   // GDD-D184: a version 11 save sold nothing
            for (int i = 0; i < Fitted.Length; i++) if (Fitted[i] == "") Fitted[i] = null;
            // a part that moved slot (the plasma cutter went from Arm-R to Arm-L, 2026-11-02): fit it where it belongs, the starter back where it was
            for (int i = 0; i < Fitted.Length; i++)
            {
                var mp = Parts.Get(Fitted[i]);
                if (mp == null || (int)mp.Slot == i) continue;
                if (Fitted[(int)mp.Slot] == Parts.Starter[(int)mp.Slot]) Fitted[(int)mp.Slot] = mp.Id;
                Fitted[i] = Parts.Starter[i];
            }
        }
    }
}
