using System;
using Hardlight.Sim;
using Metr0niks.Core;

namespace Hardlight.Runtime
{
    // Which op step a raid was started for (build plan slice 6a). OpId 0: not an op raid (a co-op room whose host has no op, the old
    // climb path). Kind is the step's own kind; the raid itself may play as a stand-in (OpFlow.PlayedAs).
    public struct OpStamp
    {
        public int OpId, Step, Alert;
        public StepKind Kind;
        public bool IsOp => OpId > 0;
        public static readonly OpStamp None = default;
        public override string ToString() => IsOp ? $"op {OpId} step {Step} ({Kind}, alert {Alert})" : "no op";
    }

    // Where the game goes once the report is read (HlGame.Ops).
    public enum OpAfter : byte { Garage, CityMap, RestStop }

    // The op flow's decisions, engine-free so EditMode tests (and .NET without Unity) run them: which step a drop-in plays, what it plays
    // as while its raid kind is unbuilt, the raid's seed, the RaidResult a finished raid hands the campaign, and what an extract or a loss
    // does to this pilot's own op (campaign spec sections 5 and 11). HlGame.Ops wires it to the phases, the save and the room.
    public static class OpFlow
    {
        // ---- stand-ins (build plan 16.8, default yes): a raid kind without its slice plays as an Uplink raid

        public static bool Built(StepKind k) => k == StepKind.Uplink;
        public static StepKind PlayedAs(StepKind k) => Built(k) ? k : StepKind.Uplink;

        // Every op raid plays in the Undercity for now: a Foundry District builds, but Raid's band test, Billboards.Place and
        // DistrictView.PlazaKit still read Undercity fields (slice 2 hook-up review M1), and Raid always builds HlTune.Seed's Undercity.
        public static DistrictId DistrictPlayed(DistrictId d) => DistrictId.Undercity;

        // The toast a stand-in raid shows at its start, or null when the step plays as itself.
        public static string StandInNote(StepKind k, DistrictId d)
        {
            bool kind = !Built(k), place = DistrictPlayed(d) != d;
            if (!kind && !place) return null;
            string what = kind ? $"{Name(k)} isn't built yet: playing an Uplink raid" : "Playing the Uplink raid";
            return place ? $"{what} in the Undercity (stand-in for the {Name(d)})." : what + ".";
        }

        public static string Name(StepKind k)
        {
            switch (k)
            {
                case StepKind.Uplink: return "Uplink raid";
                case StepKind.Bazaar: return "Bazaar stall";
                case StepKind.Salvage: return "Salvage yard";
                default: return k.ToString();
            }
        }

        public static string Name(DistrictId d)
        {
            switch (d)
            {
                case DistrictId.FoundryBelt: return "Foundry Belt";
                case DistrictId.NightBazaar: return "Night Bazaar";
                case DistrictId.Stacks: return "Stacks";
                case DistrictId.GlassQuarter: return "Glass Quarter";
                case DistrictId.MinistryCore: return "Ministry Core";
                default: return "Undercity";
            }
        }

        public static string OpName(int id) => id == Ops.FirstLight ? "First Light" : Ops.Get(id) != null ? Name(Ops.Get(id).District) : "?";

        // ---- the raid a step builds

        // The raid seed of one op step: fixed by the op's seed and the step, so a death and a retry play the same raid (EX-8).
        public static int RaidSeed(int opSeed, int step)
        {
            var r = new SplitMix(unchecked(opSeed * 131 + step * 7 + 17));
            return 1 + r.Range(0, CampaignSave.MaxSeed);
        }

        // The step this pilot's own op plays next, or None when the current step is a rest stop or no op is in progress.
        public static OpStamp Current(Campaign c)
        {
            var op = c.CurrentOp; var k = c.CurrentStep;
            if (op == null || !k.HasValue || Ops.IsRestStop(k.Value)) return OpStamp.None;
            return new OpStamp { OpId = op.Id, Step = c.Progress.Step, Kind = k.Value, Alert = c.AlertNow };
        }

        public enum Drop : byte { Raid, RestStop, CityMap }

        // A solo Drop in: a new save starts op 1, First Light (campaign spec section 2); an op in progress plays its step or stands at
        // its rest stop; with op 1 taken and no op in progress the city map opens to pick one.
        public static Drop SoloDrop(Campaign c, int seed, out OpStamp stamp)
        {
            stamp = OpStamp.None;
            var p = c.Progress;
            if (p == null) return Drop.CityMap;
            if (!p.InOp)
            {
                if (p.IsDone(Ops.FirstLight)) return Drop.CityMap;
                if (c.StartOp(Ops.FirstLight, seed) != null) return Drop.CityMap;
            }
            if (c.AtRestStop) return Drop.RestStop;
            stamp = Current(c);
            return stamp.IsOp ? Drop.Raid : Drop.CityMap;
        }

        // The op a co-op host's room plays (campaign spec section 11: the room plays the host's op step at the host's alert): the
        // host's current raid step, the step after the rest stop the host stands on, or First Light on a save that has not taken it.
        // None: the host has no op; the room plays the old climb raid.
        public static OpStamp RoomOp(Campaign c)
        {
            var p = c.Progress; if (p == null) return OpStamp.None;
            if (!p.InOp) return p.IsDone(Ops.FirstLight) ? OpStamp.None : StampAt(Ops.FirstLight, 0);
            var op = c.CurrentOp; int step = p.Step;
            if (Ops.IsRestStop(op.Route[step])) step++;
            if (step >= op.Route.Length) return OpStamp.None;
            var s = StampAt(op.Id, step); s.Alert = step == p.Step ? c.AlertNow : AlertAt(c, op, step);
            return s;
        }

        static OpStamp StampAt(int id, int step) { var op = Ops.Get(id); return new OpStamp { OpId = id, Step = step, Kind = op.Route[step], Alert = op.Alert }; }

        static int AlertAt(Campaign c, OpDef op, int step)
        {
            int a = op.Alert;
            if (step > 0 && op.Route[step - 1] == StepKind.Salvage) a += c.Rules.SalvageAlertUp;
            return Math.Max(1, Math.Min(c.Rules.MaxAlert, a));
        }

        // Before a co-op raid, on every machine: a pilot in the room's op, standing on the rest stop just before the room's step, moves
        // on from it (Continue); a pilot with no op in progress joins the room's op when it starts at step 0 and is open on that pilot's
        // own map and not yet taken, so friends who start together progress together. Nothing else changes a pilot's own op.
        public static void JoinRoomOp(Campaign c, OpStamp room, int seed)
        {
            var p = c.Progress; if (!room.IsOp || p == null || c.Save.InRaid) return;
            if (p.InOp)
            {
                if (p.Op == room.OpId && c.AtRestStop && p.Step + 1 == room.Step) c.LeaveRestStop();
                return;
            }
            if (room.Step == 0 && p.IsUnlocked(room.OpId) && !p.IsDone(room.OpId)) c.StartOp(room.OpId, seed);
        }

        // True when the raid was started for this pilot's own op step (so its result moves this pilot's route).
        public static bool OwnStep(Campaign c, OpStamp s)
        {
            var p = c.Progress;
            return s.IsOp && p != null && p.InOp && p.Op == s.OpId && p.Step == s.Step && c.CurrentStep == s.Kind;
        }

        // ---- the end of the raid

        // What a finished raid hands the campaign for one pilot. Present: this pilot was in the raid when the team extracted (kr0
        // 2026-11-15: a team extract carries a downed pilot). Kind is the step's kind, never the stand-in, so the result names the step.
        public static RaidResult Result(Raid raid, int idx, OpStamp s, bool present)
        {
            var m = raid.Mechs[idx];
            int bestCombo = 0;
            foreach (var w in raid.Stats.Players[Math.Min(idx, raid.Stats.Players.Length - 1)]) bestCombo = Math.Max(bestCombo, w.BestCombo);
            return new RaidResult
            {
                Scrap = m.Scrap, Taken = m.Taken, MaxArmor = m.MaxArmor, BestCombo = bestCombo, CrateItem = m.CrateItem,
                ArmorEnd = m.Armor, OpId = s.OpId, OpStep = s.Step, Kind = s.Kind, Present = present,
            };
        }

        // An extract. In this pilot's own op step: Campaign.CompleteRaid (full pay on a first run, armour carried, the next step; a
        // rest stop is reached and checkpointed; the last step takes the node). Anyone else (a guest in another pilot's op): banked
        // at Sweep pay with no crate (EX-3), plus the uplink node rule of campaign spec section 11 (CreditNode). Returns where the
        // game goes after the report; note says what happened, for the log and the toast.
        public static OpAfter Extracted(Campaign c, OpStamp s, RaidResult res, bool alive, out string note)
        {
            note = null;
            var p = c.Progress;
            bool firstLightBefore = p != null && p.IsDone(Ops.FirstLight);
            if (OwnStep(c, s))
            {
                note = c.CompleteRaid(res);
                if (!p.InOp) return p.IsDone(s.OpId) ? OpAfter.CityMap : OpAfter.Garage;
                return c.AtRestStop ? OpAfter.RestStop : OpAfter.Garage;
            }
            note = c.CompleteRaid(res);
            if (CreditNode(c, s, res.Present && alive)) note = (note == null ? "" : note + "; ") + $"op {s.OpId}'s uplink node taken";
            return !firstLightBefore && p != null && p.IsDone(Ops.FirstLight) ? OpAfter.CityMap : OpAfter.Garage;
        }

        // Campaign spec section 11: an uplink node counts for a pilot present at its extract when the district is open on that pilot's
        // own map and the pilot was alive (the sim does not record "alive at the terminal": alive at the extract stands in). A pilot whose
        // own op in progress is that op stops there (its node is taken). Only for a raid that was not the pilot's own step (OwnStep goes
        // through CompleteRaid). Returns true when the node was taken now.
        public static bool CreditNode(Campaign c, OpStamp s, bool presentAndAlive)
        {
            var p = c.Progress; var op = Ops.Get(s.OpId);
            if (p == null || op == null || !presentAndAlive) return false;
            if (s.Step != op.Route.Length - 1 || s.Kind != StepKind.Uplink) return false;
            if (!p.IsUnlocked(s.OpId) || p.IsDone(s.OpId)) return false;
            p.Take(s.OpId);
            if (p.InOp && p.Op == s.OpId) p.Clear();
            return true;
        }

        // A death or a lost raid. In this pilot's own op step: LoseRaid(true), back to the last rest stop with its armour (a destroyed
        // Convoy truck lands here too: no truck resumes, kr0 2026-11-16). A guest in another pilot's op: LoseRaid(false), the death is
        // counted and nothing of its own op moves (EX-3). Not an op raid: the climb's Lose.
        public static OpAfter Lost(Campaign c, OpStamp s)
        {
            if (!s.IsOp) { c.Lose(); return OpAfter.Garage; }
            c.LoseRaid(OwnStep(c, s));
            return OpAfter.Garage;
        }

        // The armour a solo op raid starts with (Campaign.ArmorNow: carried, never under the floor). Co-op raids start full until
        // slice 3's RaidSpec carries each pilot's start armour on the wire.
        public static int StartArmor(Campaign c) => c.ArmorNow();
    }
}
