using System;
using System.Collections.Generic;
using System.Diagnostics;
using Hardlight.Gen;
using Hardlight.Sim;
using Metr0niks.Core;

namespace Hardlight.Tests.QA
{
    // The op flow the game runs (Runtime/OpFlow.cs, Runtime/HlGame.Ops.cs), copied for the own-step path so a headless campaign needs no Runtime
    // (OpFlow does not build outside Unity: its RoomEnd reads NetHost). Same seeds, specs, plans, results, so a raid here is the raid the game builds.
    public static class QaOpFlow
    {
        public struct Stamp { public int OpId, Step, Alert; public StepKind Kind; public bool IsOp => OpId > 0; }

        public static Stamp Current(Campaign c)
        {
            var op = c.CurrentOp; var k = c.CurrentStep;
            if (op == null || !k.HasValue || Ops.IsRestStop(k.Value)) return default;
            return new Stamp { OpId = op.Id, Step = c.Progress.Step, Kind = k.Value, Alert = c.AlertNow };
        }

        // OpFlow.SpecFor: op 1's First Light is a Liberation on the Undercity (GDD-D210); op 2 is the Foundry Belt's; null is the plain Uplink. Never the training run (solo false).
        public static RaidSpec SpecFor(Stamp s)
        {
            var def = Ops.Get(s.OpId);
            if (def != null && s.Kind == StepKind.FirstLight) return RaidSpec.FirstLightMission(s.Alert);   // kr0 2026-12-02
            if (def != null && s.Kind == StepKind.Liberation) return RaidSpec.Liberation(s.Alert);
            if (def == null || def.District != DistrictId.FoundryBelt) return null;
            switch (s.Kind)
            {
                case StepKind.Convoy: return RaidSpec.Convoy(s.Alert);
                case StepKind.Strike: return RaidSpec.Strike(s.Alert);
                case StepKind.Uplink: return new RaidSpec { Kind = RaidKind.Uplink, Profile = ProfileId.FoundryBelt, Rule = RaidRule.FurnaceDraft, Alert = s.Alert, Boss = BossKind.Warden, Tune = MissionTune.Default };
                default: return null;
            }
        }

        static MissionFacts Facts(DistrictId d, StepKind k, int alert)
        {
            int id = 0; foreach (var o in Ops.All) if (o.District == d) { id = o.Id; break; }
            var spec = id > 0 ? SpecFor(new Stamp { OpId = id, Kind = k, Alert = alert }) : null;
            var profile = spec != null ? spec.Profile : ProfileId.Undercity;
            int level = Math.Max(1, Math.Min(RulesProfile.Default.MaxLevel, alert));
            CampaignExtensions.DistrictFacts(profile, level, out bool deck);
            return new MissionFacts { Deck = deck, FurnaceDraft = spec != null && spec.FurnaceDraftOn };
        }

        public static LevelPlan PlanFor(Campaign c, Stamp s, int rolledSeed) => MissionMods.ForOp(c.Save, s.OpId, s.Step, rolledSeed, Facts, c.Rules);

        public static int RaidSeed(int opSeed, int step) { var r = new SplitMix(unchecked(opSeed * 131 + step * 7 + 17)); return 1 + r.Range(0, CampaignSave.MaxSeed); }

        public static int SeedFor(Campaign c, Stamp s) => RaidSeed(c.Progress.OpSeed, s.Step);

        public static RaidResult Result(Raid raid, int idx, Stamp s)
        {
            var m = raid.Mechs[idx]; int bestCombo = 0; int p = Math.Min(idx, raid.Stats.Players.Length - 1);
            foreach (var w in raid.Stats.Players[p]) bestCombo = Math.Max(bestCombo, w.BestCombo);
            int torn = m.Dead ? 0 : raid.Stats.Total(p).Propaganda;
            CampaignExtensions.Collected(raid, idx, out int cuts, out int killed);
            return new RaidResult { Scrap = m.Scrap, Taken = m.Taken, MaxArmor = m.MaxArmor, BestCombo = bestCombo, CrateItem = m.CrateItem, Propaganda = torn, PropCuts = cuts, Killed = killed,
                ArmorEnd = m.Armor, OpId = s.OpId, OpStep = s.Step, Kind = s.Kind, Present = true };
        }

        /// <summary>The rules a solo raid plays under (HlGame.Ops.SoloRaidRules): the vows this save holds, the stops' exposed types and the Crackdown meter.</summary>
        public static RulesProfile RulesFor(Campaign c) => c.StopRules(c.Save.Vows != 0 ? c.VowedRules : null);
    }

    // The ace through campaign missions with garage visits (kr0 2026-11-30: "upgrade its weapons in the garage between missions"). A game rule limits
    // that (Campaign.CanRefit: no refits during an op once it is past step 0), so a garage visit happens at an op's start and again after a lost op
    // (the op is back at step 0, GDD-D158 (4)); between the missions of a running op there is only the Unknown stop's repair.
    //   op 1 (First Light): Liberation, Unknown stop, Uplink; then op 2 (Foundry Belt) when it opens: Convoy, ?, Strike, ?, Uplink.
    public static class QaCampaignRun
    {
        public const int MaxMissions = 10; public const float MaxSimSeconds = 6000f, MissionCapSeconds = 900f;

        public static JObj Run(int seed)
        {
            var sw = Stopwatch.StartNew(); string error = null;
            var missions = new List<object>(); var garage = new List<object>(); var stops = new List<object>();
            var totals = new Dictionary<string, double>(); double simSec = 0; int lostOps = 0, opsTaken = 0; int bankEnd = 0;
            var order = new List<int>();
            try
            {
                var c = new Campaign(CampaignSave.NewCampaign(seed));
                c.SkipOpening(); c.MeetDao(); c.MarkOpening(Opening.Trained);   // the opening's tutorial skipped as a returning player would: Dao's 30 scrap, the frame fitted, First Light plays plain
                bool justLost = false;
                while (missions.Count < MaxMissions && simSec < MaxSimSeconds)
                {
                    var p = c.Progress;
                    if (!p.InOp)
                    {
                        int next = 0; for (int id = 1; id <= Ops.Count; id++) if (Ops.Startable(id) && p.IsUnlocked(id) && !p.IsDone(id)) { next = id; break; }
                        if (next == 0) break;
                        Garage(c, next, 0, seed, garage);
                        var bad = c.StartOp(next, seed); if (bad != null) { error = "StartOp " + next + ": " + bad; break; }
                        order.Add(next); justLost = false;
                    }
                    else if (justLost && p.Step == 0) { Garage(c, p.Op, 0, seed, garage); justLost = false; }
                    if (c.AtRestStop) { RestStop(c, stops); continue; }
                    var stamp = QaOpFlow.Current(c);
                    if (!stamp.IsOp) { error = "no op step to play"; break; }
                    var row = Mission(c, stamp, seed, missions.Count, out bool extracted, out double sec, totals);
                    simSec += sec; missions.Add(row);
                    if (!extracted) { lostOps++; justLost = true; }
                    if (extracted && !c.Progress.InOp && c.Progress.IsDone(stamp.OpId)) opsTaken++;
                }
                bankEnd = c.Save.Bank;
                var totalsJ = new JObj(); var keys = new List<string>(totals.Keys); keys.Sort(StringComparer.Ordinal); foreach (var k in keys) totalsJ.Put(k, (float)totals[k]);
                return new JObj().Put("persona", "ace").Put("seed", seed)
                    .Put("note", "Refits are a game rule: Campaign.CanRefit allows them only at an op's step 0, so 'between missions' means at an op's start and after a lost op (the op restarts at step 0, GDD-D158 (4)); a running op only has the Unknown stop's repair.")
                    .Put("campaign", new JObj().Put("missionsPlayed", missions.Count).Put("simSeconds", (float)simSec).Put("opsStarted", order).Put("opsTaken", opsTaken).Put("opsLost", lostOps).Put("bankEnd", bankEnd).Put("cpuSeconds", (float)sw.Elapsed.TotalSeconds)
                        .Put("fitted", FittedList(c)).Put("upgrades", UpgradeList(c)))
                    .Put("totals", totalsJ).Put("missions", missions).Put("garage", garage).Put("stops", stops).Put("exception", error);
            }
            catch (Exception e)
            {
                error = e.GetType().Name + ": " + e.Message + " | " + (e.StackTrace ?? "").Split('\n')[0];
                return new JObj().Put("persona", "ace").Put("seed", seed).Put("missions", missions).Put("garage", garage).Put("exception", error);
            }
        }

        static List<object> FittedList(Campaign c) { var l = new List<object>(); foreach (var id in c.Save.Fitted) if (id != null) { var o = c.Owned(id); l.Add(id + (o != null && o.Mk > 1 ? "@Mk" + o.Mk : "")); } return l; }
        static JObj UpgradeList(Campaign c) { var o = new JObj(); foreach (var id in new[] { Power.Blackout, Power.Decoy, Power.Trace, Power.Supply }) o.Put(id.ToString(), c.NetMkOf((int)id)); return o; }

        static void Log(List<object> log, Campaign c, string action, string id, int mk, int price, int before, string note = null)
        {
            var p = c.Progress;
            log.Add(new JObj().Put("op", p.InOp ? p.Op : 0).Put("step", p.InOp ? p.Step : 0).Put("action", action).Put("id", id).Put("mk", mk).Put("price", price).Put("bankBefore", before).Put("bankAfter", c.Save.Bank).Put("note", note));
        }

        // A garage visit: repair all, one heavy-weapon part if the bank covers it, the Netsight hand, then the bank into upgrades (heavy arm, light arm, shoulder, Blackout).
        static readonly string[][] Heavies = { new[] { "buster", "winch", "plasma" }, new[] { "winch", "buster", "plasma" }, new[] { "plasma", "buster", "winch" } };
        static void Garage(Campaign c, int op, int step, int seed, List<object> log)
        {
            if (!c.CanRefit()) { Log(log, c, "refused", c.Progress.InOp ? "op" + c.Progress.Op : "-", 0, 0, c.Save.Bank, Campaign.RefitRefused); return; }
            int before = c.Save.Bank; int spent = c.RepairAll();
            if (spent > 0) Log(log, c, "repair-all", "-", 0, spent, before);
            foreach (var id in Heavies[Math.Abs(seed) % Heavies.Length])
            {
                if (c.Owns(id) || !c.CanBuy(id)) continue;
                before = c.Save.Bank; int price = Parts.Price(Parts.Get(id), c.Rules);
                if (c.Buy(id) != null) continue;
                var bad = c.Fit(Parts.Get(id).Slot, id); Log(log, c, "buy+fit", id, 1, price, before, bad);
                break;
            }
            before = c.Save.Bank; bool h0 = c.SetHand(0, (int)Power.Blackout) == null, h1 = c.SetHand(1, (int)Power.Decoy) == null;
            Log(log, c, "set-hand", "Blackout,Decoy", 0, 0, before, h0 && h1 ? null : "refused");
            foreach (var slot in new[] { Slot.ArmL, Slot.ArmR, Slot.Shoulder })
            {
                string id = c.FittedIn(slot); if (id == null) continue;
                for (int guard = 0; guard < 3; guard++)
                {
                    int price = c.UpgradePrice(id); if (price <= 0 || c.Save.Bank < price) break;
                    before = c.Save.Bank; if (c.Upgrade(id) != null) break; Log(log, c, "upgrade", id, c.Owned(id).Mk, price, before);
                }
            }
            for (int guard = 0; guard < 3; guard++)
            {
                int price = c.NetUpgradePrice((int)Power.Blackout); if (price <= 0 || c.Save.Bank < price) break;
                before = c.Save.Bank; if (c.UpgradeNet((int)Power.Blackout) != null) break; Log(log, c, "upgrade-net", "Blackout", c.NetMkOf((int)Power.Blackout), price, before);
            }
        }

        // An Unknown stop (GDD-D153): repair where it is offered, no vow, no deal, then on.
        static void RestStop(Campaign c, List<object> stops)
        {
            var t = c.CurrentStop; string what = t.HasValue ? t.Value.ToString() : "?"; int before = c.Save.Bank; float armBefore = c.Progress.CarriedArmor;
            if (t == StopType.Chapel) { if (c.VowOffer() != null) c.SkipVow(); c.SafehouseRepair(c.MaxArmorNow()); }
            else if (t == StopType.Defector) c.WalkOnFromDefector();
            else if (t == StopType.Bazaar) { c.StallRepair(c.MaxArmorNow()); c.WalkOnFromStall(); }
            stops.Add(new JObj().Put("op", c.Progress.Op).Put("step", c.Progress.Step).Put("stop", what).Put("armourBefore", armBefore).Put("armourAfter", c.Progress.CarriedArmor).Put("bankBefore", before).Put("bankAfter", c.Save.Bank));
            c.LeaveRestStop();
        }

        // One raid of the op, built as HlGame.DropIn builds it, played by the ace, ended as OpExtracted / OpLost end it.
        static JObj Mission(Campaign c, QaOpFlow.Stamp s, int seed, int index, out bool extracted, out double seconds, Dictionary<string, double> totals)
        {
            int raidSeed = QaOpFlow.SeedFor(c, s); var plan = QaOpFlow.PlanFor(c, s, seed); var spec = QaOpFlow.SpecFor(s); var rules = QaOpFlow.RulesFor(c);
            int level = s.Alert; int bankBefore = c.Save.Bank;
            c.BeginRaid(raidSeed, s.OpId, s.Step);
            var lo = new[] { c.ToLoadout() };
            var raid = spec == null ? new Raid(raidSeed, 1, true, HlTune.Seed, null, lo, level, plan, rules, null)
                                    : new Raid(spec.With(x => x.Alert = level), raidSeed, 1, true, HlTune.Seed, null, lo, plan, rules, null);
            var m = raid.Mechs[0]; m.Armor = Math.Max(1f, Math.Min(m.MaxArmor, c.ArmorNow()));   // AfterOpStart: the carried armour
            float armourStart = m.Armor;
            var pilot = new QaOpPilot(0, seed * 97 + index, QaStyle.Ace); var tally = new QaTally(0); var hits = new QaHitAttrib();
            var inp = new PilotInput[1]; int cap = (int)(MissionCapSeconds * FixedClock.Hz); int kills = 0; string exc = null; var sw = Stopwatch.StartNew();
            try
            {
                while (raid.State == RaidState.Playing && raid.Tick < cap)
                {
                    inp[0] = pilot.Next(raid); hits.Before(raid); raid.Step(inp); hits.After(raid);
                    foreach (var e in raid.Events) if (e.Type == HlEv.EnemyKilled) kills++;
                    tally.Feed(raid, pilot.Flair); raid.Events.Clear();
                }
            }
            catch (Exception e) { exc = e.GetType().Name + ": " + e.Message + " | " + (e.StackTrace ?? "").Split('\n')[0]; }
            seconds = raid.Tick * (double)FixedClock.Dt;
            extracted = raid.State == RaidState.Extracted && exc == null;
            string outcome = exc != null ? "exception" : raid.State == RaidState.Extracted ? "extracted" : raid.State == RaidState.Lost ? (m.Dead ? "dead" : "lost") : "timeout";
            int scrap = m.Scrap; string note = null;
            c.EndCrack(s.OpId, raid.CrackdownPts, raid.CrackdownResets);   // HlGame.BankCrackdown
            if (extracted)
            {
                var res = QaOpFlow.Result(raid, 0, s); bool alive = !m.Dead;
                if (!alive) { res.Scrap = 0; res.CrateItem = 0; res.Propaganda = 0; res.PropCuts = 0; res.Killed = 0; res.ArmorEnd = Math.Max(1f, res.ArmorEnd); }
                note = c.CompleteRaid(res);
            }
            else c.LoseOp(true);   // a lost mission (a wipe, a destroyed truck, a timeout) loses the op run
            var flat = Flat(tally, pilot.Flair);
            foreach (var kv in flat) { totals.TryGetValue(kv.Key, out double v); totals[kv.Key] = kv.Key == "peakCombo" ? Math.Max(v, kv.Value) : v + kv.Value; }
            totals.TryGetValue("kills", out double tk); totals["kills"] = tk + kills; totals.TryGetValue("deaths", out double td); totals["deaths"] = td + hits.Deaths; totals.TryGetValue("seconds", out double ts); totals["seconds"] = ts + seconds;
            var ace = new JObj(); var keys = new List<string>(flat.Keys); keys.Sort(StringComparer.Ordinal); foreach (var k in keys) ace.Put(k, (float)flat[k]);
            var o = new JObj().Put("n", index + 1).Put("op", s.OpId).Put("step", s.Step).Put("kind", s.Kind.ToString()).Put("alert", level).Put("seed", raidSeed).Put("outcome", outcome).Put("seconds", (float)seconds)
                .Put("kills", kills).Put("deaths", hits.Deaths).Put("firstDeathSec", hits.FirstDeathSec).Put("scrap", scrap).Put("bankBefore", bankBefore).Put("bankAfter", c.Save.Bank)
                .Put("armourStart", armourStart).Put("armourEnd", m.Armor).Put("armourLost", hits.Report()).Put("wave", raid.Wave).Put("phase", raid.Phase.ToString()).Put("note", note).Put("ace", ace).Put("cpuMs", (int)sw.ElapsedMilliseconds).Put("exception", exc);
            if (raid.Spec.Kind == RaidKind.Liberation) o.Put("liberation", new JObj().Put("liberated", raid.Liberated).Put("wavesEnded", raid.LibWavesEnded).Put("fill", raid.LibFill).Put("camerasLeft", raid.LibCamsLeft));
            return o;
        }

        // Everything the ace did in one mission as flat numbers (QaTally: what the events say; QaFlairBrain: what its own state says).
        static Dictionary<string, double> Flat(QaTally t, QaFlairBrain f)
        {
            var d = new Dictionary<string, double>();
            foreach (var kv in t.Jets) d["jets." + kv.Key] = kv.Value; d["jets"] = t.Total(t.Jets);
            foreach (var kv in t.Dashes) d["dashes." + kv.Key] = kv.Value; d["dashes"] = t.Total(t.Dashes);
            foreach (var kv in t.Casts) d["casts." + kv.Key] = kv.Value; d["casts"] = t.Total(t.Casts); d["traceR"] = t.Pings;
            d["heavyPresses"] = t.RingStarts + t.BeamOns; d["peakCombo"] = t.PeakCombo; d["libCamsBroken"] = t.LibCams;
            if (f != null)
            {
                var r = f.Report(); foreach (var key in new[] { "qPresses", "perfect", "good", "miss", "secondsFiringWhileMoving", "secondsMoving", "secondsComboX2Plus", "secondsComboX4" })
                    foreach (var kv in r) if (kv.Key == key) d[key] = Convert.ToDouble(kv.Value, System.Globalization.CultureInfo.InvariantCulture);
            }
            return d;
        }
    }
}
