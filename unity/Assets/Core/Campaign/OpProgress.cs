using System;

namespace Metr0niks.Core
{
    // One pilot's place in the campaign's ops (TDD-D40), saved inside CampaignSave (version 4) and the resume code (version 5).
    // Done and Unlocked are bitsets by op id (Ops.Bit); Unlocked is always exactly Ops.UnlockedBy(Done). While InOp: Op is the
    // op, Step the index in its route of the step to play next, Checkpoint the rest stop it resumes at after a death (0: the op's
    // start), CarriedArmor the armour the next raid starts with and CheckpointArmor the armour a death goes back to. Sweep marks
    // a replay of a taken op (always IsDone(Op), never chosen by a caller). Paid and CrateOps outlive an op (exploit-hunter
    // EX-1, EX-4): Paid holds, per op, the route steps that already paid in full; CrateOps the ops whose crate item was banked.
    // OpSeed comes from SeedBase and the op id, so checkpoints, quits and leaving never reroll it (EX-8, review L6); SalvagePending is reserved for the
    // Salvage yard's item (slice 10; 0 none, else a SalvageRules item code). Public fields only so JsonUtility reads and writes it.
    [Serializable]
    public sealed class OpProgress
    {
        public uint Done;
        public uint Unlocked = Ops.Bit(Ops.FirstLight);
        public int Op, Step, Checkpoint;
        public int CarriedArmor, CheckpointArmor;
        public bool Sweep, InOp;
        public byte[] Paid = new byte[Ops.Count];   // by op id - 1: bit n set when route step n has paid in full
        public byte[] VowAsked = new byte[Ops.Count];   // GDD-D144: by op id - 1: bit n set when route step n's Safehouse vow offer was answered (taken or walked on); outlives an op
        public uint CrateOps;                      // by op bit: this op's crate item has been banked
        public int OpSeed;                          // Ops.SeedFor(SeedBase, Op) while in an op
        public int SeedBase;                        // drawn once, at the first op ever started, and kept for good (0: not drawn yet)
        public int SalvagePending;

        public static OpProgress Fresh() => new OpProgress { Unlocked = Ops.Bit(Ops.FirstLight) };

        // A save or code from before ops (save version 3, code version 4 or older): op 1 unlocked, and done when the pilot has
        // ever extracted, so an existing pilot is not sent back through First Light (build plan 16.7, default yes; EX-7).
        public static OpProgress ForOldSave(int extracts)
        {
            var p = Fresh();
            if (extracts > 0) p.Take(Ops.FirstLight);
            return p;
        }

        public bool IsDone(int id) => (Done & Ops.Bit(id)) != 0;
        public bool IsUnlocked(int id) => (Unlocked & Ops.Bit(id)) != 0;
        public bool CrateBanked(int id) => (CrateOps & Ops.Bit(id)) != 0;
        public bool StepPaid(int id, int step) => Paid != null && id >= 1 && id <= Paid.Length && step >= 0 && step < 8 && (Paid[id - 1] >> step & 1) != 0;
        public void MarkPaid(int id, int step) { if (Paid == null || Paid.Length != Ops.Count) Paid = new byte[Ops.Count]; if (id >= 1 && id <= Ops.Count && step >= 0 && step < 8) Paid[id - 1] |= (byte)(1 << step); }

        // Missing arrays (an older or hand-edited file) read as empty.
        public void FillMissing()
        {
            if (Paid == null || Paid.Length != Ops.Count) { var b = new byte[Ops.Count]; if (Paid != null) Array.Copy(Paid, b, Math.Min(Paid.Length, b.Length)); Paid = b; }
            if (VowAsked == null || VowAsked.Length != Ops.Count) { var b = new byte[Ops.Count]; if (VowAsked != null) Array.Copy(VowAsked, b, Math.Min(VowAsked.Length, b.Length)); VowAsked = b; }
        }

        public bool VowAnswered(int id, int step) => VowAsked != null && id >= 1 && id <= VowAsked.Length && step >= 0 && step < 8 && (VowAsked[id - 1] >> step & 1) != 0;
        public void MarkVowAsked(int id, int step) { FillMissing(); if (id >= 1 && id <= Ops.Count && step >= 0 && step < 8) VowAsked[id - 1] |= (byte)(1 << step); }

        // Takes the op's uplink node for good and opens every op that needs it. Nothing ever relocks.
        public void Take(int id)
        {
            Done |= Ops.Bit(id);
            Unlocked |= Ops.UnlockedBy(Done);
        }

        // Leaves the op (finished or left). Done, Unlocked, Paid and CrateOps are kept; a pending Salvage item is forfeited.
        public void Clear()
        {
            InOp = false; Sweep = false;
            Op = 0; Step = 0; Checkpoint = 0;
            CarriedArmor = 0; CheckpointArmor = 0;
            OpSeed = 0; SalvagePending = 0;
        }

        // The highest armour any save may carry: the profile's base armour at the stat bar's cap. CampaignSave.Validate also
        // checks an op's armour against the fitted mech's own max.
        public static int ArmorCap(RulesProfile rules) => (int)Math.Ceiling(rules.MechArmor * MechStats.StatMax / 100f);

        // Null when the block is fine, else what is wrong (EX-8 of the M2 plan; exploit-hunter EX-7).
        public string Validate(RulesProfile rules)
        {
            if ((Done & ~Ops.AllBits) != 0 || (Unlocked & ~Ops.AllBits) != 0 || (CrateOps & ~Ops.AllBits) != 0) return "an op past op " + Ops.Count + " is marked";
            if (!IsUnlocked(Ops.FirstLight)) return "op 1 is not unlocked";
            if ((Done & ~Ops.UnlockedBy(Done)) != 0) return "an op is done before the ops it needs";
            if (Unlocked != Ops.UnlockedBy(Done)) return "the unlocked ops do not follow from the ops done";
            if (SeedBase < 0 || SeedBase > CampaignSave.MaxSeed) return "op seed base out of range";
            if (Paid == null || Paid.Length != Ops.Count) return "paid steps missing";
            for (int id = 1; id <= Ops.Count; id++) if ((Paid[id - 1] >> Ops.Get(id).Route.Length) != 0) return $"op {id} has a paid step past its route";
            if (VowAsked == null || VowAsked.Length != Ops.Count) return "vow offers missing";
            for (int id = 1; id <= Ops.Count; id++) if ((VowAsked[id - 1] >> Ops.Get(id).Route.Length) != 0) return $"op {id} has an answered vow offer past its route";
            int cap = ArmorCap(rules);
            if (CarriedArmor < 0 || CheckpointArmor < 0) return "negative armour";
            if (CarriedArmor > cap || CheckpointArmor > cap) return "armour above the mech's maximum";
            if (!InOp)
            {
                if (Op != 0 || Step != 0 || Checkpoint != 0 || Sweep || OpSeed != 0 || SalvagePending != 0) return "op progress is set outside an op";
                return null;
            }
            var def = Ops.Get(Op);
            if (def == null) return $"unknown op {Op}";
            if (!IsUnlocked(Op)) return $"op {Op} is not unlocked";
            if (Sweep != IsDone(Op)) return Sweep ? $"op {Op} is a Sweep before its node is taken" : $"op {Op} is taken: it can only run as a Sweep";
            if (Step < 0 || Step >= def.Route.Length) return $"step {Step} is past op {Op}'s route";
            if (Checkpoint < 0 || Checkpoint > Step) return $"checkpoint {Checkpoint} is out of range";
            if (Checkpoint > 0 && !Ops.IsRestStop(def.Route[Checkpoint])) return $"checkpoint {Checkpoint} is not a rest stop";
            if (SeedBase <= 0 || OpSeed != Ops.SeedFor(SeedBase, Op)) return "op seed does not match the op";
            if (!Sweep) for (int i = 0; i < Step; i++) if (Ops.IsRaid(def.Route[i]) && !StepPaid(Op, i)) return $"op {Op} is past raid step {i}, which never paid";
            if (SalvagePending != 0 && !SalvageRules.IsItem(SalvagePending)) return $"pending salvage {SalvagePending} is not an item";
            return null;
        }
    }
}
