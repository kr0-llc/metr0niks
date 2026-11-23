using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Hardlight.Sim;
using Metr0niks.Core;

namespace Hardlight.Tests.QA
{
    // A persona: who is playing, what they buy in the garage, how they pilot. Headless, deterministic per seed.
    public abstract class QaPersona
    {
        public abstract string Name { get; }
        public virtual int Players => 1;
        public abstract string Plays { get; }                                  // one line for the report
        public abstract void Garage(Campaign c, int mech, int seed);            // buy/fit through the campaign API
        public abstract IQaPolicy Pilot(int mech, int seed);
        public virtual bool VerifyReplay => false;                              // co-op: replay the tape and compare the StateHash

        protected static void BuyAll(Campaign c, params string[] ids) { foreach (var id in ids) if (c.CanBuy(id) && c.Buy(id) == null) c.Fit(Parts.Get(id).Slot, id); }   // GDD-D184: buy, then fit
        protected static void Spend(Campaign c, string weapon) { while (c.UpgradePrice(weapon) > 0 && c.Save.Bank >= c.UpgradePrice(weapon)) c.Upgrade(weapon); }
    }

    public sealed class RookiePersona : QaPersona
    {
        public override string Name => "rookie";
        public override string Plays => "Stands still 10 s, aims slowly, never dashes, random-length heavy holds, taps Tab without casting, reads the Extract prompt late. Buys nothing.";
        public override void Garage(Campaign c, int mech, int seed) { }
        public override IQaPolicy Pilot(int mech, int seed) => new RookiePolicy(mech, seed);
    }

    public sealed class OptimizerPersona : QaPersona
    {
        public override string Name => "optimizer";
        public override string Plays => "Perfect-chasing autopilot plus a heavy on every near enemy; pod-greedy; casts Blackout on clusters and Marks on pillars. Garage picks a build by seed and spends the rest on upgrades.";
        static readonly string[][] Builds =
        {
            new[] { "shotgun", "strider", "cryo" }, new[] { "buster", "cryo" }, new[] { "slag", "shotgun" }, new[] { "fusion", "shotgun" },
            // Pack A: every part is for sale from level 1 (GDD-D88), so the order no longer waits on a level; the buy is limited by the bank
            new[] { "rail", "vent", "mk2" }, new[] { "plasma", "mortar" }, new[] { "winch", "nanite", "mk2" }, new[] { "rail", "mortar", "mk3" },
        };
        static readonly byte[][] Hands = { new byte[] { 1, 4 }, new byte[] { 4, 1 } };   // the Netsight hand by seed (Supply and slot 3 are locked, GDD-D79)
        public static string[] BuildFor(int seed) => Builds[Math.Abs(seed) % Builds.Length];
        public override void Garage(Campaign c, int mech, int seed)
        {
            BuyAll(c, BuildFor(seed));
            var hand = Hands[Math.Abs(seed) % Hands.Length]; for (int k = 0; k < hand.Length; k++) c.SetHand(k, hand[k]);
            Spend(c, c.FittedIn(Slot.ArmR));
            if (c.Save.Bank > 0) Spend(c, c.FittedIn(Slot.ArmL));
        }
        public override IQaPolicy Pilot(int mech, int seed) => new OptimizerPolicy(mech, true);
    }

    public sealed class CoopPersona : QaPersona
    {
        public override string Name => "coop";
        public override int Players => 2;
        public override bool VerifyReplay => true;
        public override string Plays => "Two mechs: pilot 0 holds the street (slag plating, shotgun, no powers); pilot 1 supports (fusion, cryo) and braces in Netsight to cast. On odd seeds pilot 1 drops out at 90 s.";
        public override void Garage(Campaign c, int mech, int seed)
        {
            if (mech == 0) BuyAll(c, "slag", "shotgun"); else BuyAll(c, "cryo", "strider", "fusion");
        }
        public override IQaPolicy Pilot(int mech, int seed)
        {
            if (mech == 0) return new OptimizerPolicy(0, false);
            IQaPolicy p = new OptimizerPolicy(1, true);
            return seed % 2 != 0 ? new DropOutPolicy(p, 1, 90 * 60) : p;
        }
    }

    public sealed class FeelPersona : QaPersona
    {
        public override string Name => "feel";
        public override string Plays => "The plain autopilot (what F9 sends), rotating the weapon kit by seed so every gun and heavy is seen; the recorder logs press-to-cue timing and event density.";
        static readonly string[][] Kits = { new string[0], new[] { "shotgun" }, new[] { "buster" }, new[] { "shotgun", "buster", "treads" } };
        public override void Garage(Campaign c, int mech, int seed) { BuyAll(c, Kits[Math.Abs(seed) % Kits.Length]); }
        public override IQaPolicy Pilot(int mech, int seed) => new AutopilotPolicy(mech);
    }

    // GDD-D145 (smarter mobs): the pilot kr0 described ("I can just stand in a single spot and shoot"). The plain autopilot's aim and fire, but
    // it never moves while it has a target, never dashes or jets; with nothing in sight it walks the autopilot's route (so the raid goes on).
    public sealed class CamperPersona : QaPersona
    {
        public override string Name => "camper";
        public override string Plays => "Stands, aims and fires at whatever it sees; never dodges (no dash, no jet, no strafe while it has a target); walks the route only when nothing is in sight. Starter kit.";
        public override void Garage(Campaign c, int mech, int seed) { }
        public override IQaPolicy Pilot(int mech, int seed) => new CamperPolicy(mech);
    }

    public sealed class CamperPolicy : IQaPolicy
    {
        readonly HlAutopilot ap; readonly int idx;
        public CamperPolicy(int idx) { this.idx = idx; ap = new HlAutopilot(idx); }
        public PilotInput Next(Raid r)
        {
            var i = ap.Next(r);
            byte b = (byte)(i.Buttons & ~(PilotInput.Dash | PilotInput.Jet));
            bool fighting = i.Has(PilotInput.Fire) || i.Has(PilotInput.Heavy) || EnemyInSight(r, r.Mechs[idx]);   // round 2: it stands while anything is in sight (it took the autopilot's sidesteps before)
            var o = PilotInput.Make(fighting ? 0 : i.MoveXf, fighting ? 0 : i.MoveZf, i.AimXf, i.AimYf, i.AimZf, b);
            o.Ext = i.Ext;
            return o;
        }

        // A living, landed enemy within a drone's sight range with a line from the mech's eye to it.
        public static bool EnemyInSight(Raid r, Mech m)
        {
            if (m.Dead) return false;
            float ey = m.Y + HlTune.EyeHeight, s2 = HlTune.DroneSight * HlTune.DroneSight;
            foreach (var e in r.Enemies)
            {
                if (!e.Alive || e.Dropping) continue;
                float dx = e.X - m.X, dz = e.Z - m.Z;
                if (dx * dx + dz * dz <= s2 && r.Los(m.X, ey, m.Z, e.X, e.CentreY, e.Z)) return true;
            }
            return false;
        }
    }

    public static class QaRunner
    {
        public static readonly QaPersona[] Personas = { new RookiePersona(), new OptimizerPersona(), new CoopPersona(), new FeelPersona(), new KiterPersona(), new AcePersona(), new ZoneAcePersona(), new CamperPersona() };
        public const float MaxSeconds = 900f;                                   // a run that lasts longer than this is a timeout

        // What a player is assumed to carry into level L (scrap banked from the earlier levels; level 1 starts empty).
        public static int EntryBank(int level) => level <= 1 ? 0 : (level - 1) * 130;

        public static QaPersona Find(string name) { foreach (var p in Personas) if (p.Name == name) return p; throw new ArgumentException("no persona " + name); }

        public static string FileName(string persona, int seed, int level) => $"{persona}-{seed}-L{level}.json";

        // One run: new campaign (title) -> garage choices through Campaign.Buy/Fit/Upgrade -> Drop in -> raid -> extract or death -> Campaign.Advance/Lose.
        public static JObj Run(QaPersona persona, int seed, int level, float maxSeconds = MaxSeconds)
        {
            var sw = Stopwatch.StartNew();
            var head = new JObj().Put("persona", persona.Name).Put("plays", persona.Plays).Put("seed", seed).Put("level", level).Put("players", persona.Players);
            JObj body = null; string error = null; var garage = new List<object>();
            try
            {
                int np = persona.Players;
                var camps = new Campaign[np]; var pilots = new IQaPolicy[np]; var loadouts = new Loadout[np];
                for (int i = 0; i < np; i++)
                {
                    var save = CampaignSave.NewCampaign(seed * 10 + i); save.Level = level; save.Highest = level; save.Bank = EntryBank(level);
                    camps[i] = new Campaign(save);
                    persona.Garage(camps[i], i, seed);
                    loadouts[i] = camps[i].ToLoadout(); pilots[i] = persona.Pilot(i, seed);
                    var fitted = new List<object>(); foreach (var id in camps[i].Save.Fitted) if (id != null) fitted.Add(id + (camps[i].Owned(id) != null && camps[i].Owned(id).Mk > 1 ? "@Mk" + camps[i].Owned(id).Mk : ""));
                    garage.Add(new JObj().Put("pilot", i).Put("entryBank", EntryBank(level)).Put("bankAfterGarage", camps[i].Save.Bank).Put("fitted", fitted));
                }
                var plan = camps[0].PlanFor(seed);
                foreach (var c in camps) c.BeginRaid(seed);
                var raid = new Raid(seed, np, true, HlTune.Seed, HlTune.MechSpeed, loadouts, level, plan);
                var log = new InputLog(seed, np, loadouts, level, plan);
                var rec = new QaRecorder(np); var inp = new PilotInput[np];
                int cap = (int)(maxSeconds * FixedClock.Hz);
                while (raid.State == RaidState.Playing && raid.Tick < cap)
                {
                    for (int i = 0; i < np; i++) inp[i] = pilots[i].Next(raid);
                    log.Record(inp); rec.Before(raid, inp); raid.Step(inp); rec.After(raid, inp); raid.Events.Clear();
                }
                body = rec.Finish(raid, (float)sw.Elapsed.TotalMilliseconds);
                var after = new List<object>();
                for (int i = 0; i < np; i++)
                {
                    if (raid.State == RaidState.Extracted) camps[i].Advance(raid, i); else if (raid.State == RaidState.Lost) camps[i].Lose();
                    after.Add(new JObj().Put("pilot", i).Put("bank", camps[i].Save.Bank).Put("level", camps[i].Save.Level).Put("scrapHeld", raid.Mechs[i].Scrap).Put("damageTaken", raid.Mechs[i].Taken));
                }
                body.Put("campaignAfter", after);
                if (pilots[0] is IQaReport rep) body.Put("policy", rep.Report());
                if (persona.VerifyReplay)
                {
                    ulong live = raid.StateHash(), again = log.Replay().StateHash();
                    body.Put("replayHashMatch", live == again);
                }
                head.Put("plan", new JObj().Put("contract", plan.Contract.ToString()).Put("condition", plan.Condition.ToString()).Put("twist", plan.Twist.ToString()));
                head.Put("garage", garage);
            }
            catch (Exception e) { error = e.GetType().Name + ": " + e.Message + " | " + FirstLines(e.StackTrace, 4); }
            var o = head;
            if (body != null) foreach (var kv in body) o.Put(kv.Key, kv.Value);
            else o.Put("outcome", "exception");
            o.Put("exception", error);
            return o;
        }

        static string FirstLines(string s, int n)
        {
            if (s == null) return "";
            var lines = s.Split('\n'); var sb = new System.Text.StringBuilder();
            for (int i = 0; i < lines.Length && i < n; i++) { if (i > 0) sb.Append(" ; "); sb.Append(lines[i].Trim()); }
            return sb.ToString();
        }

        public static string Write(string dir, JObj run)
        {
            Directory.CreateDirectory(dir);
            string persona = null; int seed = 0, level = 0;
            foreach (var kv in run) { if (kv.Key == "persona") persona = (string)kv.Value; else if (kv.Key == "seed") seed = (int)kv.Value; else if (kv.Key == "level") level = (int)kv.Value; }
            var path = Path.Combine(dir, FileName(persona, seed, level));
            File.WriteAllText(path, QaJson.Write(run));
            return path;
        }
    }
}
