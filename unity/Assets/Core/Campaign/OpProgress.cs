using System;

namespace Metr0niks.Core
{
    // One pilot's place in the campaign's ops (TDD-D40), saved inside CampaignSave (version 7) and the resume code (version 13).
    // Done and Unlocked are bitsets by op id (Ops.Bit); Unlocked is always exactly Ops.UnlockedBy(Done). While InOp: Op is the
    // op, Step the index in its route of the step to play next, Checkpoint the Unknown stop it resumes at after a death (0: the op's
    // start), CarriedArmor the armour the next raid starts with and CheckpointArmor the armour a death goes back to. Sweep marks
    // a replay of a taken op (always IsDone(Op), never chosen by a caller). Paid and CrateOps outlive an op (exploit-hunter
    // EX-1, EX-4): Paid holds, per op, the route steps that already paid in full; CrateOps the ops whose crate item was banked.
    // OpSeed comes from SeedBase and the op id, so checkpoints, quits and leaving never reroll it (EX-8, review L6).
    // GDD-D153 (Unknown stops): Run is the campaign's run count (+1 each time an op is started fresh, a Sweep and a restart too; never on a
    // death, a quit, a resume or a code load), which with OpSeed and the step fixes each stop's type (Stops.TypeAt). StopDone holds, by
    // step, the stops of this run whose one choice was made (a vow taken or walked on, a deal); it replaces the per-op VowAsked and clears
    // when the op is started again. Exposed (slice 2: the State unit types the Stolen plans exposed, a bit each, for the rest of the campaign)
    // and StallBought (slice 3: the Night Bazaar goods bought at the checkpoint stop, a bit per good, Stops.GoodCount). GDD-D158 (save 10):
    // Crack, this op's Crackdown clock (0 at every fresh start, gone with the op); Exposed now lasts only to the end of the op (EX-5).
    // GDD-D234 (save 15, code 20): OpTicks, the whole-op timer's banked mission time (the Alert Level panel shows it plus the live raid clock).
    // Public fields only so JsonUtility reads and writes it.
    [Serializable]
    public sealed class OpProgress
    {
        public uint Done;
        public uint Unlocked = Ops.Bit(Ops.FirstLight);
        public int Op, Step, Checkpoint;
        public int CarriedArmor, CheckpointArmor;
        public bool Sweep, InOp;
        public byte[] Paid = new byte[Ops.Count];   // by op id - 1: bit n set when route step n has paid in full
        public uint CrateOps;                      // by op bit: this op's crate item has been banked
        public int OpSeed;                          // Ops.SeedFor(SeedBase, Op) while in an op
        public int SeedBase;                        // drawn once, at the first op ever started, and kept for good (0: not drawn yet)
        public int Run;                             // GDD-D153: the campaign's run count; the run in progress is run Run (0: no op ever started)
        public int StopDone;                        // GDD-D153 (4): bit n set when route step n's stop choice was made in this run
        public int Exposed;                         // GDD-D153 (8), GDD-D158 (5): the State unit types this op's Stolen plans exposed (Stops.ExposedMaskAll); cleared with the op
        public int Crack;                           // GDD-D158 (1): this op's Crackdown meter, 0..CampaignSave.MaxCrack; 0 at StartOp, gone with Clear and a lost op
        public int StallBought;                     // GDD-D153 (7), slice 3: the Bazaar goods bought at the checkpoint stop, a bit per good (Stops.StallMaskAll)
        public int OpTicks;                         // GDD-D234 (kr0 2026-12-01, "whole op timer"): this run's mission time so far, in sim ticks (60 Hz), each finished
                                                    // mission's Raid.Tick banked (Campaign.EndOpTime); stop screens do not count. 0 at a fresh start, gone with Clear and a lost op

        /// <summary>The op timer's banked seconds (OpTicks at the sim's 60 Hz).</summary>
        public double OpSeconds => OpTicks / (double)FixedClock.Hz;
        public const int MaxOpTicks = int.MaxValue / 2;   // a guard only (about 4,970 hours)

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
        }

        // kr0 2026-11-30 ("Losing a mission means you lose the OP run"): a save or code written under the old GF-3 default held a lost op 1
        // Uplink raid at its step, waiting for a retry. Play never leaves an op past an Unknown stop with no checkpoint (Continue from a stop
        // sets it), so that state is told apart by it and loses the op as every other loss does: back to step 0 (LoseOp already gave the new
        // run, full armour and a fresh meter). Returns true when it moved. CampaignSave.Migrate and CampaignCode.Decode call it.
        public bool DropLostRetry()
        {
            var def = InOp ? Ops.Get(Op) : null;
            if (def == null || Checkpoint != 0 || Step <= 0 || Step >= def.Route.Length) return false;
            for (int i = 1; i < Step; i++)
                if (Ops.IsRestStop(def.Route[i])) { Step = 0; StopDone = 0; StallBought = 0; return true; }
            return false;
        }

        // GDD-D153 (4): the stop at this step of the run in progress has had its one choice (vow, deal or walk on).
        public bool StopAnswered(int step) => step >= 0 && step < 8 && (StopDone >> step & 1) != 0;
        public void MarkStopDone(int step) { if (step >= 0 && step < 8) StopDone |= 1 << step; }

        // Takes the op's uplink node for good and opens every op that needs it. Nothing ever relocks.
        public void Take(int id)
        {
            Done |= Ops.Bit(id);
            Unlocked |= Ops.UnlockedBy(Done);
        }

        // Leaves the op (finished or left). Done, Unlocked, Paid, CrateOps, SeedBase and Run are kept; this run's stop choices, the stall's
        // buys, the op's Crackdown, its timer and its Stolen plans go (GDD-D153: starting it again resets its stops; GDD-D158 (1), (5)).
        public void Clear()
        {
            InOp = false; Sweep = false;
            Op = 0; Step = 0; Checkpoint = 0;
            CarriedArmor = 0; CheckpointArmor = 0;
            OpSeed = 0;
            StopDone = 0; StallBought = 0; Crack = 0; Exposed = 0; OpTicks = 0;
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
            if (Run < 0) return "negative run count";
            if ((Exposed & ~Stops.ExposedMaskAll) != 0) return "an unknown unit type is exposed";
            if ((StallBought & ~Stops.StallMaskAll) != 0) return "an unknown Bazaar good is marked bought";
            if (Crack < 0 || Crack > CampaignSave.MaxCrack) return "the op's Crackdown is out of range";
            if (OpTicks < 0 || OpTicks > MaxOpTicks) return "the op timer is out of range";
            int cap = ArmorCap(rules);
            if (CarriedArmor < 0 || CheckpointArmor < 0) return "negative armour";
            if (CarriedArmor > cap || CheckpointArmor > cap) return "armour above the mech's maximum";
            if (!InOp)
            {
                if (Op != 0 || Step != 0 || Checkpoint != 0 || Sweep || OpSeed != 0) return "op progress is set outside an op";
                if (StopDone != 0 || StallBought != 0) return "a stop choice is set outside an op";
                if (Crack != 0 || Exposed != 0) return "an op's Crackdown or Stolen plans are set outside an op";
                if (OpTicks != 0) return "the op timer is set outside an op";
                return null;
            }
            var def = Ops.Get(Op);
            if (def == null) return $"unknown op {Op}";
            if (!IsUnlocked(Op)) return $"op {Op} is not unlocked";
            if (!Ops.DistrictBuilt(def.District)) return $"op {Op}'s district is not in this build";   // GDD-D153 (1): no op in progress in an unbuilt district
            if (Sweep != IsDone(Op)) return Sweep ? $"op {Op} is a Sweep before its node is taken" : $"op {Op} is taken: it can only run as a Sweep";
            if (Step < 0 || Step >= def.Route.Length) return $"step {Step} is past op {Op}'s route";
            if (Checkpoint < 0 || Checkpoint > Step) return $"checkpoint {Checkpoint} is out of range";
            if (Checkpoint > 0 && !Ops.IsRestStop(def.Route[Checkpoint])) return $"checkpoint {Checkpoint} is not an Unknown stop";
            if (Run < 1) return "an op is in progress with no run count";
            for (int i = 0; i < 32; i++)
                if ((StopDone >> i & 1) != 0 && (i >= def.Route.Length || !Ops.IsRestStop(def.Route[i]) || i > Step)) return $"stop choice {i} is not a stop reached in this run";
            if (StallBought != 0 && Checkpoint == 0) return "stall goods are bought with no stop reached";
            if (SeedBase <= 0 || OpSeed != Ops.SeedFor(SeedBase, Op)) return "op seed does not match the op";
            if (!Sweep) for (int i = 0; i < Step; i++) if (Ops.IsRaid(def.Route[i]) && !StepPaid(Op, i)) return $"op {Op} is past raid step {i}, which never paid";
            return null;
        }
    }
}
