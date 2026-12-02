using System;
using Hardlight.Gen;
using Hardlight.Sim;
using Metr0niks.Core;

namespace Hardlight.Runtime
{
    // Which op step a raid was started for (build plan slice 6a). OpId 0: not an op raid (a co-op room whose host has no op, the old
    // climb path). Kind is the step's own kind (only built kinds start: Ops.KindBuilt).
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

    // The op flow's decisions, engine-free so EditMode tests (and .NET without Unity) run them: which step a drop-in plays, the raid's seed, the RaidResult a finished raid hands the campaign, and what an extract or a loss
    // does to this pilot's own op (campaign spec sections 5 and 11). HlGame.Ops wires it to the phases, the save and the room.
    public static class OpFlow
    {
        // ---- the raid a step plays: only built kinds start (Ops.KindBuilt, kr0 2026-11-18: no stand-ins)

        // Every op raid plays in the Undercity for now: a Foundry District builds, but Raid's band test, Billboards.Place and
        // DistrictView.PlazaKit still read Undercity fields (slice 2 hook-up review M1), and Raid always builds HlTune.Seed's Undercity.
        public static DistrictId DistrictPlayed(DistrictId d) => d == DistrictId.FoundryBelt ? DistrictId.FoundryBelt : DistrictId.Undercity;

        /// <summary>The raid spec a step builds (null: the plain Uplink raid in the Undercity). Op 2 is the Foundry Belt's: its Convoy, Strike and Uplink raids run on the
        /// Foundry with the Furnace draft (the Convoy at normal heat, RaidSpec.FurnaceDraftOn); every other district still plays the plain raid until its slice lands.</summary>
        /// GDD-D187 (Proposed, ship-first, 2026-11-23): the Foundry Uplink's boss is the Warden (no wave-3 Juggernaut, no D143 extra snipers or refill).

        /// `sweepShare` (GDD-D161, EX-1): the step pays the Sweep share (a Sweep, or a step already paid in full: !Campaign.StepPaysFull()), (GDD-D182: the Convoy's bail is gone, so no kind reads it today; kept for the callers).
        public static RaidSpec SpecFor(OpStamp s, bool sweepShare = false)
        {
            if (!s.IsOp) return null;
            var def = Ops.Get(s.OpId);
            if (def != null && s.Kind == StepKind.FirstLight) return RaidSpec.FirstLightMission(s.Alert);   // kr0 2026-12-02: op 1's first mission (the cameras-and-drones hunt, then three waves) on the Liberation machinery, solo and co-op
            if (def != null && s.Kind == StepKind.Liberation) return RaidSpec.Liberation(s.Alert);   // GDD-D208: the plain five-wave Liberation (a mission type for later ops; GDD-D251's easier one is First Light only)
            if (def == null || def.District != DistrictId.FoundryBelt) return null;
            switch (s.Kind)
            {
                case StepKind.Convoy: return RaidSpec.Convoy(s.Alert);   // GDD-D182: no bail, so the Sweep share changes nothing in the Convoy spec   // GDD-D161 EX-1: no bail on a Sweep or a paid replay
                case StepKind.Strike: return RaidSpec.Strike(s.Alert);
                case StepKind.Uplink: return FoundryUplink(s.Alert);
                default: return null;
            }
        }

        /// <summary>GDD-D161 (EX-7, Convoy fun round 1): the step `s` pays the Sweep share on campaign `c`: the op runs as a Sweep, or this step has already paid
        /// in full (a replay after a resume). Read off the stamp's own step, so a room op stamped past the host's rest stop asks about the raid step, not the stop.</summary>
        public static bool SweepShare(Campaign c, OpStamp s)
        {
            var p = c != null ? c.Progress : null;
            return s.IsOp && p != null && p.InOp && p.Op == s.OpId && (p.Sweep || p.StepPaid(s.OpId, s.Step));
        }
        /// <summary>The spec the op flow builds for `s` on campaign `c` (both callers: the solo drop and the co-op room op): a Sweep share lights no Krew pickup.</summary>
        public static RaidSpec SpecFor(Campaign c, OpStamp s) => SpecFor(c, s, false);
        /// <summary>The same for a solo drop (solo true): GDD-D213, a solo pilot's first First Light trains (Opening.Trains: op 1 step 0, no Sweep,
        /// the Trained bit clear). The room op passes false: co-op never trains.</summary>
        public static RaidSpec SpecFor(Campaign c, OpStamp s, bool solo)
        {
            bool sweep = SweepShare(c, s);
            var spec = SpecFor(s, sweep);
            if (spec != null && spec.FirstLight && c != null && Opening.Trains(c.Save.Opening, solo, s.OpId, s.Step, sweep || c.Progress != null && c.Progress.Sweep)) spec.Tutorial = true;   // kr0 2026-12-02: only the First Light mission trains
            return spec;
        }

        /// GDD-D185 (2): the facts the modifier pools read for a mission of district d (MissionMods.Fits): the spec the step builds (SpecFor:
        /// its profile and its furnace draft) and the band-3 deck of the district that spec builds (CampaignExtensions.DistrictFacts).
        public static MissionFacts Facts(DistrictId d, StepKind k, int alert)
        {
            int id = 0; foreach (var o in Ops.All) if (o.District == d) { id = o.Id; break; }
            var spec = id > 0 ? SpecFor(new OpStamp { OpId = id, Kind = k, Alert = alert }) : null;
            var profile = spec != null ? spec.Profile : ProfileId.Undercity;
            int level = Math.Max(1, Math.Min(RulesProfile.Default.MaxLevel, alert));   // Raid.LevelNo: the level the district is built at
            CampaignExtensions.DistrictFacts(profile, level, out bool deck);
            return new MissionFacts { Deck = deck, FurnaceDraft = spec != null && spec.FurnaceDraftOn };
        }

        /// GDD-D185: the modifiers op step s rolls for this pilot's save (solo, and the host's for a room), with this build's district facts.
        public static LevelPlan PlanFor(Campaign c, OpStamp s, int rolledSeed) =>
            s.IsOp && c != null ? MissionMods.ForOp(c.Save, s.OpId, s.Step, rolledSeed, Facts, c.Rules) : null;
        /// <summary>GDD-D187: the Foundry Belt's Uplink at an alert: the Furnace draft on, the Warden its wave-5 boss (Raid swaps in the one-row boss table), the default tune.</summary>
        public static RaidSpec FoundryUplink(int alert = 2) => new RaidSpec { Kind = RaidKind.Uplink, Profile = ProfileId.FoundryBelt, Rule = RaidRule.FurnaceDraft, Alert = alert, Boss = BossKind.Warden, Tune = MissionTune.Default };

        // ---- the release gate on views (release pass 2026-11-18, playtester run 2 finding 1): a kind whose rules are built (Ops.KindBuilt)
        // but whose views are not (no truck, route or stop for the Convoy; no site or charge for the Strike, until the Foundry juicer slice
        // V-c lands; they have, 2026-11-19, so every kind ships built) must not be played. View-side only: Core's Ops table is untouched. The dev `op N` command sets DevViewsBypass so the
        // Foundry thread can still test op 2; `convoy` and `strike` never go through an op.

        static readonly bool[] Views = DefaultViews();
        static bool[] DefaultViews()
        {
            var v = new bool[Enum.GetValues(typeof(StepKind)).Length];
            for (int i = 0; i < v.Length; i++) v[i] = true;
            return v;
        }

        /// Dev bypass (the `op N` console command): every kind counts as having its views.
        public static bool DevViewsBypass;

        /// True when a kind's raid or stop has the views a player needs to play it (or the dev bypass is on).
        public static bool ViewsBuilt(StepKind k) => DevViewsBypass || ((int)k < Views.Length && Views[(int)k]);
        public static void SetViewsBuilt(StepKind k, bool built) => Views[(int)k] = built;
        public static void ResetViewsBuilt() { var d = DefaultViews(); for (int i = 0; i < Views.Length; i++) Views[i] = d[i]; DevViewsBypass = false; }

        /// The first kind on op id's route with no views, or null.
        public static StepKind? FirstViewless(int id)
        {
            var def = Ops.Get(id); if (def == null) return null;
            foreach (var k in def.Route) if (!ViewsBuilt(k)) return k;
            return null;
        }

        /// What the city map and HlGame.PickOp let a player start or resume: the rules are built (Ops.Startable) and every step has its views.
        public static bool Playable(int id) => Ops.Startable(id) && !FirstViewless(id).HasValue;

        /// The kinds on op id's route with no views, by name ("Strike, Convoy"), or null.
        public static string ViewlessKinds(int id)
        {
            var def = Ops.Get(id); if (def == null) return null;
            var seen = new System.Collections.Generic.List<string>();
            foreach (var k in def.Route) if (!ViewsBuilt(k) && !seen.Contains(Name(k))) seen.Add(Name(k));
            if (seen.Count == 0) return null;
            return seen.Count == 1 ? seen[0] : string.Join(", ", seen.GetRange(0, seen.Count - 1)) + " and " + seen[seen.Count - 1];
        }

        /// What PickOp and the city map say for an op the release cannot play yet.
        public static string ComingSoonLine(int id)
        {
            var k = ViewlessKinds(id);
            return k == null ? null : $"Coming soon: the {k} {(k.Contains(" and ") ? "missions are" : "mission is")} not in this build yet";
        }

        // Why an op cannot start yet, for the city map and the Start button, or null when it can (Ops.Startable). GDD-D153 (1): an op whose
        // district is not built names the district; otherwise the not built kinds are named.
        public static string NotBuiltLine(int id)
        {
            var def = Ops.Get(id); if (def == null) return null;
            if (!Ops.DistrictBuilt(def.District)) return $"not built yet (the {Name(def.District)} district)";
            var kinds = Ops.UnbuiltKinds(id);
            return kinds == null ? null : $"not built yet ({kinds})";
        }

        // The line under the map when no op beyond the built districts can start: what unlocks the rest.
        public const string NextOpsLine = "The next ops open as their districts are built.";

        public static string Name(StepKind k)
        {
            switch (k)
            {
                case StepKind.Uplink: return "Uplink raid";
                case StepKind.Strike: return "Sabotage";   // GDD-D151: the Strike mission type reads Sabotage
                case StepKind.Unknown: return "Unknown";   // GDD-D153 (11): UNKNOWN as its label, "?" on the route; the type shows only on arrival
                case StepKind.Liberation: return "Liberation";   // GDD-D208
                case StepKind.FirstLight: return FirstLightTitle;   // kr0 2026-12-02: op 1's first mission, the onboarding
                default: return k.ToString();
            }
        }

        public static string Name(DistrictId d)
        {
            switch (d)
            {
                case DistrictId.FoundryBelt: return "Foundry Belt";
                case DistrictId.GlassQuarter: return "Glass Quarter";
                case DistrictId.MinistryCore: return "Ministry Core";
                default: return "Undercity";
            }
        }

        // GDD-D210: an op is named by its district (op 1 is the Undercity's op); First Light names op 1's first mission, the Liberation.
        public static string OpName(int id) => Ops.Get(id) != null ? Name(Ops.Get(id).District) : "?";

        public const string FirstLightTitle = "First Light";
        /// GDD-D210: a mission's own title, or null when it has none: First Light is the Undercity op's first mission (step 0, the Liberation),
        /// the pilot's first mission and tutorial.
        public static string MissionTitle(OpStamp s) => s.IsOp && s.OpId == Ops.FirstLight && s.Step == 0 && s.Kind == StepKind.FirstLight ? FirstLightTitle : null;

        // ---- the raid a step builds

        // The raid seed of one op step: fixed by the op's seed and the step, so a death and a retry play the same raid (EX-8).
        public static int RaidSeed(int opSeed, int step)
        {
            var r = new SplitMix(unchecked(opSeed * 131 + step * 7 + 17));
            return 1 + r.Range(0, CampaignSave.MaxSeed);
        }

        // The seed an op step's raid plays, solo and co-op (6a review M1/M3, exploit-hunter EX-6): RaidSeed of this pilot's op seed. An op
        // not started yet uses the seed base it will get (the save's, or rolledSeed for the first op ever, which StartOp then keeps). A
        // typed seed applies only to a Sweep of a taken op; it never becomes the seed base.
        public static int SeedFor(Campaign c, OpStamp s, int rolledSeed, int? typedSeed)
        {
            var p = c.Progress;
            if (typedSeed.HasValue && SeedCode.IsValid(typedSeed.Value) && p != null && p.IsDone(s.OpId)) return typedSeed.Value;
            int opSeed;
            if (p != null && p.InOp && p.Op == s.OpId) opSeed = p.OpSeed;
            else
            {
                int b = p != null && p.SeedBase != 0 ? p.SeedBase : SeedCode.IsValid(rolledSeed) ? rolledSeed : SeedCode.IsValid(c.Save.ClimbSeed) ? c.Save.ClimbSeed : 1;
                opSeed = Ops.SeedFor(b, s.OpId);
            }
            return RaidSeed(opSeed, s.Step);
        }

        // The step this pilot's own op plays next, or None when the current step is an Unknown stop or no op is in progress.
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
            if (c.CurrentOp != null && !Ops.DistrictBuilt(c.CurrentOp.District)) return Drop.CityMap;   // GDD-D153 (1): an op in an unbuilt district (a hand-made code) goes to the map, where it can be left
            if (c.CurrentOp != null && Ops.Startable(c.CurrentOp.Id) && !Playable(c.CurrentOp.Id)) return Drop.CityMap;   // review 2026-11-18: a viewless op (op 2) goes to the map note, even from its rest stop
            if (c.AtRestStop) return Drop.RestStop;
            stamp = Current(c);
            if (stamp.IsOp && (!Ops.KindBuilt(stamp.Kind) || !ViewsBuilt(stamp.Kind))) { stamp = OpStamp.None; return Drop.CityMap; }   // an op resumed on a kind not built (or with no views yet, e.g. a resume code into op 2): the map, where it can be left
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
            return StampAt(op.Id, step, c.Rules);
        }

        static OpStamp StampAt(int id, int step, RulesProfile rules = null) { var op = Ops.Get(id); return new OpStamp { OpId = id, Step = step, Kind = op.Route[step], Alert = AlertAt(rules ?? RulesProfile.Default, op, step) }; }

        // The alert an op's step runs at: the op's own (Campaign.AlertNow's rule; the Salvage yard's +1 left with the yard, GDD-D153).
        public static int AlertAt(RulesProfile rules, OpDef op, int step) => Math.Max(1, Math.Min(rules.MaxAlert, op.Alert));

        // The op step the room says it plays, checked on every machine (exploit-hunter EX-8, 6a review M2): a known op, a raid step on its
        // route of that kind, the alert that step runs at, and the raid level the setup built (the alert, capped at MaxLevel). Anything else
        // is None: the raid plays, but as a free raid that moves no op.
        public static OpStamp CheckRoomStamp(int id, int step, byte kind, int alert, int setupLevel, RulesProfile rules)
        {
            var op = Ops.Get(id);
            if (op == null || step < 0 || step >= op.Route.Length || (byte)op.Route[step] != kind || !Ops.IsRaid(op.Route[step]) || !Ops.KindBuilt(op.Route[step])) return OpStamp.None;
            if (alert != AlertAt(rules, op, step) || setupLevel != Math.Max(1, Math.Min(rules.MaxLevel, alert))) return OpStamp.None;
            return StampAt(id, step, rules);
        }

        // Before a co-op raid, on every machine: a pilot in the room's op, standing on the rest stop just before the room's step, moves
        // on from it (Continue); a pilot with no op in progress joins the room's op when it starts at step 0 and is open on that pilot's
        // own map and not yet taken, so friends who start together progress together. Nothing else changes a pilot's own op.
        public static void JoinRoomOp(Campaign c, OpStamp room, int seed)
        {
            var p = c.Progress; if (!room.IsOp || p == null || c.Save.InRaid) return;
            if (p.InOp)
            {
                if (p.Op == room.OpId && c.AtRestStop && p.Step + 1 == room.Step) c.LeaveRestStop(true);   // a co-op stop is a Chapel (GDD-D153 (10)); leaving it closes its solo choice (EX-1)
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
        // 2026-11-15: a team extract carries a downed pilot). Kind is the step's kind.
        public static RaidResult Result(Raid raid, int idx, OpStamp s, bool present)
        {
            var m = raid.Mechs[idx];
            int bestCombo = 0;
            int p = Math.Min(idx, raid.Stats.Players.Length - 1);
            foreach (var w in raid.Stats.Players[p]) bestCombo = Math.Max(bestCombo, w.BestCombo);
            // GDD-D135: the boards torn bank into Records.Torn as in CampaignExtensions.Advance (QA-1, 2026-11-18: an op raid banked 0); GDD-D136:
            // a pilot who is down at the extract banks no tally, like no scrap and no crate (CampaignExtensions: down ? 0 : torn).
            int torn = m.Dead ? 0 : raid.Stats.Total(p).Propaganda;
            CampaignExtensions.Collected(raid, idx, out int cuts, out int killed);   // GDD-D140, GDD-D141: the collections (0 when down or a dev raid)
            return new RaidResult
            {
                Scrap = m.Scrap, Taken = m.Taken, MaxArmor = m.MaxArmor, BestCombo = bestCombo, CrateItem = m.CrateItem, Propaganda = torn, PropCuts = cuts, Killed = killed,
                ArmorEnd = m.Armor, OpId = s.OpId, OpStep = s.Step, Kind = s.Kind, Present = present,
            };
        }

        // An extract. In this pilot's own op step: Campaign.CompleteRaid (full pay on a first run, armour carried, the next step; a
        // rest stop is reached and checkpointed; the last step takes the node). Anyone else (a guest in another pilot's op): banked
        // at Sweep pay with no crate (EX-3), plus the uplink node rule of campaign spec section 11 (CreditNode). Returns where the
        // game goes after the report; note says what happened, for the log and the toast.
        //
        // The team is what matters (kr0 2026-11-18, q-foundry-node-down, reverses EX-2 and review M8): when the team extracts, every
        // pilot in the raid advances their own op, and takes the uplink node on the op's last step, even if down or dead at the extract
        // (no revive in the raid; they come back for the next one). A pilot who died (alive false) banks nothing from that raid: no scrap,
        // no crate item, no torn-board tally (GDD-D136), the death rule. A raid outside the pilot's own step pays only when that op is open on the pilot's own map (EX-3)
        // and a guest's node needs every earlier raid step paid on the guest's own save (EX-4). A co-op extract never refills armour (EX-1).
        public static OpAfter Extracted(Campaign c, OpStamp s, RaidResult res, bool alive, out string note)
        {
            note = null;
            var p = c.Progress;
            bool firstLightBefore = p != null && p.IsDone(Ops.FirstLight);
            if (!alive) { res.Scrap = 0; res.CrateItem = 0; res.Propaganda = 0; res.PropCuts = 0; res.Killed = 0; res.ArmorEnd = Math.Max(1f, res.ArmorEnd); }   // died in the raid: nothing unbanked comes out, the pilot still moves on
            if (OwnStep(c, s))
            {
                note = c.CompleteRaid(res);
                if (!alive) note = "down at the extract: the team's win moves your op on, but you bank nothing from this mission" + (note != null && note.StartsWith("not present") ? " (" + note + ")" : "");
                if (!p.InOp) return p.IsDone(s.OpId) ? OpAfter.CityMap : OpAfter.Garage;
                return c.AtRestStop ? OpAfter.RestStop : OpAfter.Garage;
            }
            if (s.IsOp && (p == null || !p.IsUnlocked(s.OpId))) { res.Scrap = 0; res.CrateItem = 0; res.PropCuts = 0; }   // nothing banked: no new-poster pay either
            note = c.CompleteRaid(res);
            if (s.IsOp && (p == null || !p.IsUnlocked(s.OpId))) note = $"op {s.OpId} isn't open on your map: nothing banked";
            if (CreditNode(c, s, res.Present)) note = (note == null ? "" : note + "; ") + $"UPLINK TAKEN · {OpName(s.OpId)}";
            return !firstLightBefore && p != null && p.IsDone(Ops.FirstLight) ? OpAfter.CityMap : OpAfter.Garage;
        }

        // Campaign spec section 11: an uplink node counts for a pilot present at its extract (down or not: the team's win, kr0 2026-11-18)
        // when the district is open on that pilot's own map. A pilot whose own op in progress is that op stops there (its node is taken).
        // Only for a raid that was not the pilot's own step (OwnStep goes through CompleteRaid). Returns true when the node was taken now.
        public static bool CreditNode(Campaign c, OpStamp s, bool present)
        {
            var p = c.Progress; var op = Ops.Get(s.OpId);
            if (p == null || op == null || !present) return false;
            if (s.Step != op.Route.Length - 1 || s.Kind != StepKind.Uplink) return false;
            if (!p.IsUnlocked(s.OpId) || p.IsDone(s.OpId)) return false;
            for (int i = 0; i < s.Step; i++) if (Ops.IsRaid(op.Route[i]) && !p.StepPaid(s.OpId, i)) return false;   // EX-4: no taxi past the route
            p.Take(s.OpId);
            if (p.InOp && p.Op == s.OpId) p.Clear();
            return true;
        }

        // A death, a quit or a lost raid. In this pilot's own op step the op is lost (GDD-D158 (4), Campaign.LoseOp: back to its first step at
        // full armour, a new run; a destroyed Convoy truck lands here too) and the report routes to the city map. A guest in another pilot's op:
        // LoseOp(false), the death is counted and nothing of its own op moves (EX-3). Not an op raid: the climb's Lose (a free raid never loses
        // the guest's op).
        public static OpAfter Lost(Campaign c, OpStamp s)
        {
            if (!s.IsOp) { c.Lose(); return OpAfter.Garage; }
            bool own = OwnStep(c, s);
            c.LoseOp(own);
            return own ? OpAfter.CityMap : OpAfter.Garage;
        }

        // GDD-D158 round 4 (exploit-hunter EX-1, EX-2; review 1, 2): a pilot who dropped or crashed mid-mission and rejoined the host's room
        // takes the host's recorded result for that raid (NetHost.RecordEnd, sent on the Welcome). It applies only to this pilot's in-raid mark
        // for the same raid (op and step; op 0 is a climb room, marked -1). Extracted: the pilot counts as extracted and down (GDD-D136): the op
        // moves on, nothing is banked; a climb raid banks nothing and keeps the level. Lost: the raid is lost (Lost: this pilot's own op step
        // loses the op; another pilot's op or a climb raid is the climb's death). False (nothing changed) when there is no mark or it is
        // another raid's. crack: the room's end meter, taken on an extract (EndCrack). note says what happened (the toast).
        public static bool RoomEnd(Campaign c, byte end, int op, int step, int crack, out string note)
        {
            note = null;
            var save = c?.Save;
            if (save == null || !save.InRaid) return false;
            if (end != Hardlight.Netplay.NetHost.EndExtracted && end != Hardlight.Netplay.NetHost.EndLost) return false;
            var def = op > 0 ? Ops.Get(op) : null;
            if (op > 0 && (def == null || step < 0 || step >= def.Route.Length)) return false;
            if (op > 0 ? save.InRaidOp != op || save.InRaidStep != step : save.InRaidOp != -1) return false;
            var s = op > 0 ? new OpStamp { OpId = op, Step = step, Kind = def.Route[step], Alert = def.Alert } : OpStamp.None;
            save.InRaidCoop = false;
            if (end == Hardlight.Netplay.NetHost.EndLost)
            {
                bool own = OwnStep(c, s);
                Lost(c, s);
                note = own ? "Your team was wiped while you were cut off: the op is lost." : "Your team was wiped while you were cut off: it counts as a death.";
                return true;
            }
            if (!s.IsOp) { save.InRaid = false; note = "Your team extracted while you were cut off: nothing banked."; return true; }
            // The reset keys on the kind, not on a recorded LIBERATED: today a Liberation extracts only LIBERATED (RaidLiberation's prompt);
            // if a Liberation ever gets an earlier extract, the host must record LIBERATED and this must read it.
            c.EndCrack(s.OpId, crack, s.Kind == StepKind.Liberation || s.Kind == StepKind.FirstLight);   // round 5: the mission's end meter, as for a pilot who stayed (only this pilot's own op takes it, never lower); GDD-D208 (EX-5/GF-5): a Liberation extracts only LIBERATED, which resets the op's meter (Raid.CrackdownResets)
            var res = new RaidResult { MaxArmor = c.MaxArmorNow(), ArmorEnd = 1f, OpId = s.OpId, OpStep = s.Step, Kind = s.Kind, Present = true, Coop = true };
            Extracted(c, s, res, false, out var why);
            save.InRaid = false;
            note = "Your team extracted while you were cut off: " + (why ?? "you count as down at the extract, nothing banked.");
            return true;
        }

        // The armour a solo op raid starts with (Campaign.ArmorNow: carried, never under the floor). Co-op raids start full until
        // slice 3's RaidSpec carries each pilot's start armour on the wire.
        public static int StartArmor(Campaign c) => c.ArmorNow();

        // A co-op raid's armour to carry (exploit-hunter EX-1): the mech started full, so the carried armour less the damage taken, never
        // more than the mech ended with: a co-op raid, a room of one included, never refills armour.
        public static float CoopArmorEnd(float carriedBefore, float taken, float armorNow) => Math.Max(0f, Math.Min(armorNow, carriedBefore - taken));
    }
}
