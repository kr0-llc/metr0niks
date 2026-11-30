using System;
using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;

namespace Hardlight.Tests.QA
{
    // The ace's skills layer (kr0 2026-11-30: "the bot plays too passively"): jet hops, offensive and strafe dashes, a gun that never stops
    // while the feet move, the heavy used at its own range and chased for Perfects (combo x1..x4, GDD "Combo, stagger and Tandem"), and
    // Netsight cast on a looser gate. Pure policy: it reads the raid the way a player reads the screen and answers PilotInput; no Sim edits.
    // PT_OLDACE=1 (or QaFlair.Off = true) puts back today's ace: the brain then only measures, so a before/after counts the same things.
    public static class QaFlair
    {
        public static bool Off = Environment.GetEnvironmentVariable("PT_OLDACE") == "1";
    }

    // What the objective or the phase forbids this tick (set by the policy before the brain runs).
    public struct QaFlairCtx
    {
        public string ExtJet;                  // the route's own jump (the autopilot's jet cell up to a relay roof): kept, labelled
        public bool NoDash, NoJet, NoBrace;   // an Exact/Use objective or the extraction approach: no dash, no jump, no Netsight brace (E is held, the zone is small)
        public bool HasGoal; public float GoalX, GoalZ, GoalLeash;   // an objective's leash: chasing and dashing stay inside it
    }

    // Counts what a mission's events say the pilot did (PowerCast, Dash, Jet, RingStart...). The harness feeds it before it clears raid.Events.
    public sealed class QaTally
    {
        public readonly Dictionary<string, int> Casts = new Dictionary<string, int>(), Dashes = new Dictionary<string, int>(), Jets = new Dictionary<string, int>();
        public int RingStarts, BeamOns, Pings, PeakCombo = 1, LibCams;
        readonly int idx;
        public QaTally(int idx = 0) { this.idx = idx; }
        static void Bump(Dictionary<string, int> d, string k) { d.TryGetValue(k, out int v); d[k] = v + 1; }
        public int Total(Dictionary<string, int> d) { int n = 0; foreach (var kv in d) n += kv.Value; return n; }

        public void Feed(Raid r, QaFlairBrain brain)
        {
            foreach (var e in r.Events)
            {
                switch (e.Type)
                {
                    case HlEv.PowerCast: if (e.A == idx) Bump(Casts, ((Power)e.B).ToString()); break;
                    case HlEv.PingStart: if (e.A == idx) Pings++; break;
                    case HlEv.Dash: if (e.A == idx) Bump(Dashes, (brain != null && brain.DashReason != null ? brain.DashReason : "dodge")); break;
                    case HlEv.Jet: if (e.A == idx) Bump(Jets, brain != null && brain.JetReason != null ? brain.JetReason : "other"); break;
                    case HlEv.RingStart: if (e.A == idx) RingStarts++; break;
                    case HlEv.BeamOn: if (e.A == idx) BeamOns++; break;
                    case HlEv.Combo: if (e.A == idx && e.B > PeakCombo) PeakCombo = e.B; break;
                    case HlEv.LibCamBroken: LibCams++; break;
                }
            }
        }

        public JObj Report()
        {
            JObj Map(Dictionary<string, int> d) { var o = new JObj(); var k = new List<string>(d.Keys); k.Sort(StringComparer.Ordinal); foreach (var s in k) o.Put(s, d[s]); return o; }
            return new JObj().Put("casts", Map(Casts)).Put("castsTotal", Total(Casts)).Put("traceR", Pings).Put("dashes", Map(Dashes)).Put("dashesTotal", Total(Dashes))
                .Put("jets", Map(Jets)).Put("jetsTotal", Total(Jets)).Put("heavyPresses", RingStarts + BeamOns).Put("peakCombo", PeakCombo).Put("libCamsBroken", LibCams);
        }
    }

    public sealed class QaFlairBrain
    {
        readonly int idx; readonly Random rng;
        public const float HeatCap = 75f;   // a dash or a jet adds 10 heat (GDD "Heat"); a gun that never stops sits near 85, so the brief's 60 would never open
        public readonly bool Active;
        public QaFlairCtx Ctx;
        public string DashReason, JetReason;                 // why this tick's dash or jet went out (read by QaTally on the Dash and Jet events of the same step)
        // what the pilot did (a press counts when it took: cooldown or ring state says so on the next tick)
        public readonly Dictionary<string, int> DashBy = new Dictionary<string, int>(), JetBy = new Dictionary<string, int>();
        public int HeavyPresses, QPresses, TraceCasts;
        public float Seconds, SecMoving, SecFireMove, SecX2, SecX4;
        Raid last;
        string pendDash, pendJet; bool pendQ; float prevRing = -1; bool prevBeaming;
        float hopT, strafeT, meleeHopT, pingAt = -99f; int strafeSign = 1; byte prevAbil;

        public QaFlairBrain(int idx, int seed) { this.idx = idx; rng = new Random(seed * 104729 + idx * 17 + 3); Active = !QaFlair.Off; hopT = 2f + (float)rng.NextDouble() * 2f; }

        /// <summary>Standing at a spot where E is held or the zone is small (GDD-D101, D167): the charge, a relay's reach (14 m) or the terminal's: no dash, jump or brace there.</summary>
        public static bool NearSpot(Raid r, Mech p)
        {
            if (r.Phase == ExtractPhase.Charge) return true;
            if (r.Phase != ExtractPhase.Approach) return false;
            if (r.RelaysLocked) { var rg = HlAutopilot.RelayGoal(r, p); if (rg != null && Dist(rg.X, rg.Z, p.X, p.Z) < 14f) return true; }
            else if (Dist(r.ExtractX, r.ExtractZ, p.X, p.Z) < 14f) return true;
            return false;
        }

        static void Bump(Dictionary<string, int> d, string k) { d.TryGetValue(k, out int v); d[k] = v + 1; }
        static float Dist(float ax, float az, float bx, float bz) { float dx = ax - bx, dz = az - bz; return (float)Math.Sqrt(dx * dx + dz * dz); }
        static bool Melee(Enemy e) => e.Kind != EnemyKind.Drone && e.Kind != EnemyKind.Sniper;
        static bool Ramming(Enemy e) => e.Armored && (e.State == EState.Tell || e.State == EState.Charge);
        static bool Sees(Raid r, Mech p, Enemy e) => r.Los(p.X, p.Y + r.Move.EyeHeight, p.Z, e.X, e.CentreY, e.Z);

        // ---- the heavy at its own range (GDD "Heavy weapons and the timing ring"): where a press is worth the ATB
        public static float HeavyRange(Raid r, Mech p, Enemy e)
        {
            switch (p.Stats.Heavy)
            {
                case HeavyKind.Pile: return r.Move.PileReach + e.R + 2f;         // a Perfect into thin air is a Miss (GDD-D159): the spike must reach
                case HeavyKind.Buster: return 50f;                                // the blast carries: any enemy in the street
                case HeavyKind.Winch: return r.Move.WinchRange - 6f;              // the cable must reach it (the autopilot's own number)
                default: return 0f;                                               // plasma is a held beam on an energy meter, the autopilot holds it
            }
        }

        /// <summary>OptimizerPolicy.HeavyGate: an enemy the heavy would reach, with a line to it.</summary>
        public static bool HeavyGate(Raid r, Mech p)
        {
            if (p.Stats.Heavy == HeavyKind.Plasma) return false;
            foreach (var e in r.Enemies)
            {
                if (!e.Alive || e.Dropping) continue;
                float rng2 = HeavyRange(r, p, e); float dx = e.X - p.X, dz = e.Z - p.Z;
                if (dx * dx + dz * dz < rng2 * rng2 && Sees(r, p, e)) return true;
            }
            return false;
        }

        /// <summary>The Netsight brace gate (GDD "Netsight": Tab braces the mech, no move or fire, half damage): open when nothing can hurt a standing mech in half a second.</summary>
        public bool SafeGate(Raid r, Mech p)
        {
            if (Ctx.NoBrace) return false;
            foreach (var e in r.Enemies)
            {
                if (!e.Alive) continue;
                if (e.Kind == EnemyKind.Sniper && e.Wind > 0) return false;        // a lock winding on us
                float d = Dist(e.X, e.Z, p.X, p.Z);
                if (Melee(e) && d < (e.Kind == EnemyKind.Tick ? 16f : 12f)) return false;
                if (Ramming(e) && d < 25f) return false;
            }
            foreach (var q in r.Orbs) if (Dist(q.X, q.Z, p.X, p.Z) < 14f) return false;
            return true;
        }

        // the bookkeeping at the top of a tick: what the last tick's presses did, and the seconds counters
        void Account(Raid r, Mech p, float dt)
        {
            last = r; Seconds += dt;
            if (pendDash != null) { if (p.DashCd > 0) Bump(DashBy, pendDash); pendDash = null; }
            if (pendJet != null) { if (p.JetCd > 0) Bump(JetBy, pendJet); pendJet = null; }
            if (pendQ) { if (p.AbilCd > 0) QPresses++; pendQ = false; }
            if (prevRing < 0 && p.Ring >= 0) HeavyPresses++;
            if (!prevBeaming && p.Beaming) HeavyPresses++;
            prevRing = p.Ring; prevBeaming = p.Beaming;
            bool moving = p.Speed > 2f;
            if (moving) SecMoving += dt;
            if (moving && p.Firing) SecFireMove += dt;
            if (p.Combo >= 2) SecX2 += dt;
            if (p.Combo >= r.Rules.ComboMax) SecX4 += dt;
            DashReason = JetReason = null;
        }

        /// <summary>Runs after the policy has built its input (the mover's feet, the optimizer's hands): measures it, and when Active adds the skills.</summary>
        public PilotInput Apply(Raid r, PilotInput inp, QaMover.Out m)
        {
            var p = r.Mechs[idx]; float dt = FixedClock.Dt; var rules = r.Rules;
            Account(r, p, dt);
            byte b = inp.Buttons; float mx = inp.MoveXf, mz = inp.MoveZf;
            string mdash = (b & PilotInput.Dash) != 0 ? (m.DashWhy ?? "dodge") : null, mjet = (b & PilotInput.Jet) != 0 ? (m.JetWhy ?? Ctx.ExtJet ?? "mover") : null;
            if (Active && !p.Dead)
            {
                // ---- one look at the street
                Enemy near = null, melee = null, ram = null, shooter = null; float nd = 1e9f, md = 1e9f, sd = 1e9f;
                foreach (var e in r.Enemies)
                {
                    if (!e.Alive || e.Dropping) continue;
                    float d = Dist(e.X, e.Z, p.X, p.Z);
                    if (d < nd) { nd = d; near = e; }
                    if (Melee(e) && d < md) { md = d; melee = e; }
                    if (Ramming(e) && d < 25f) ram = e;
                    if ((e.Kind == EnemyKind.Drone || e.Kind == EnemyKind.Sniper) && d < sd && d < 80f && r.Los(e.X, e.CentreY, e.Z, p.X, p.Y + HlTune.EyeHeight, p.Z)) { sd = d; shooter = e; }
                }
                bool dashed = (b & PilotInput.Dash) != 0, jetted = (b & PilotInput.Jet) != 0;
                bool dashOk = p.DashCd <= 0 && p.Over <= 0 && (p.Prev & PilotInput.Dash) == 0 && p.Heat < HeatCap && !Ctx.NoDash && !dashed && !p.Stats.NoDash;
                if (dashOk && Ctx.HasGoal && Dist(p.X, p.Z, Ctx.GoalX, Ctx.GoalZ) > Ctx.GoalLeash * 0.6f) dashOk = false;   // a dash is 9 m: not out of an objective's leash
                bool jetOk = p.JetCd <= 0 && p.JetReady && p.Grounded && p.Over <= 0 && (p.Prev & PilotInput.Jet) == 0 && p.Heat < HeatCap && !Ctx.NoJet && !jetted && !p.Stats.NoDash;
                bool pile = p.Stats.Heavy == HeavyKind.Pile;
                bool charged = p.Ring < 0 && p.Over <= 0 && p.Retract <= 0 && p.Atb >= rules.AtbFill;
                // ---- the gun never stops: a visible target is fired on whatever the feet do (the autopilot's fire gate: heat under 85, never into a Bulwark's shield)
                if ((b & PilotInput.Fire) == 0 && near != null && nd < 90f && p.Heat < 85f && near.Kind != EnemyKind.Bulwark && Sees(r, p, near)) b |= PilotInput.Fire;
                // ---- the heavy: hold the ring to its target so the release lands on it (the autopilot only holds while it has a target; a kill or a dodge must not cut it)
                if (p.Stats.Heavy != HeavyKind.Plasma && p.WinchOn == 0 && p.Ring >= 0 && p.Ring < rules.RingTarget - dt * 0.5f) b |= PilotInput.Heavy;
                // ---- combo: a charged spike chases a walker (Perfects build x2..x4 and keep the 16 s clock from running out), a short dash closes the last metres
                if (pile && (charged || p.Ring >= 0) && !m.Tele && !Ctx.NoJet)
                {
                    Enemy t = null; float td = 1e9f;
                    foreach (var e in r.Enemies)
                    {
                        if (!e.Alive || e.Dropping || !Melee(e)) continue;
                        float d = Dist(e.X, e.Z, p.X, p.Z);
                        if (d < td && d < 45f && Sees(r, p, e)) { td = d; t = e; }
                    }
                    bool inGoal = t != null && (!Ctx.HasGoal || Dist(t.X, t.Z, Ctx.GoalX, Ctx.GoalZ) < Ctx.GoalLeash);
                    if (t != null && inGoal)
                    {
                        float eff = HeavyRange(r, p, t), dx = t.X - p.X, dz = t.Z - p.Z, d = Math.Max(0.1f, td);
                        if (d > eff - 1.5f) { mx = dx / d; mz = dz / d; }
                        else if (p.Ring >= 0) { mx = -dz / d * strafeSign * 0.4f; mz = dx / d * strafeSign * 0.4f; }   // in reach and the ring is running: stay, slide sideways
                        if (charged && dashOk && d > eff + 3f && d <= eff + 8.5f) { b |= PilotInput.Dash; dashed = true; dashOk = false; DashReason = "gapclose"; mdash = null; }
                    }
                }
                // ---- strafe across the line of fire when a gun has us in the open
                strafeT -= dt;
                if (shooter != null && !dashed && dashOk && strafeT <= 0f && !m.Tele)
                {
                    strafeSign = -strafeSign;
                    float dx = p.X - shooter.X, dz = p.Z - shooter.Z, l = Math.Max(0.1f, (float)Math.Sqrt(dx * dx + dz * dz));
                    float sx = -dz / l * strafeSign, sz = dx / l * strafeSign;
                    if (r.Los(p.X, p.Y + 1f, p.Z, p.X + sx * 9f, p.Y + 1f, p.Z + sz * 9f))   // the lane is clear for a dash's length
                    { mx = sx; mz = sz; b |= PilotInput.Dash; dashed = true; dashOk = false; DashReason = "strafe"; mdash = null; strafeT = 3.5f + (float)rng.NextDouble() * 2f; }
                }
                // ---- jumps: over a ram when the dash is spent, out of melee, and a hop every few seconds while fighting
                if (nd < 60f) { hopT -= dt; meleeHopT -= dt; }
                if (jetOk)
                {
                    string why = null;
                    if (ram != null && p.DashCd > 0 && !dashed) why = "ram";
                    else if (melee != null && md < 8f && meleeHopT <= 0f) why = "melee";
                    else if (hopT <= 0f && nd < 60f) why = "hop";
                    if (why != null)
                    {
                        b |= PilotInput.Jet; jetted = true; JetReason = why; mjet = null; hopT = 3f + (float)rng.NextDouble() * 3f; meleeHopT = 2f;
                        if (why == "ram") { float dx = p.X - ram.X, dz = p.Z - ram.Z, l = Math.Max(0.1f, (float)Math.Sqrt(dx * dx + dz * dz)); mx = -dz / l * strafeSign; mz = dx / l * strafeSign; }   // over and across its line
                        else if (mx * mx + mz * mz < 0.04f) { mx = (float)Math.Sin(p.Leg); mz = (float)Math.Cos(p.Leg); }                                                                          // a hop in place still goes somewhere
                    }
                }
                // ---- R Trace needs no brace (GDD "Netsight"): a sniper or a pack, Bandwidth for it with a cushion of 10
                if ((r.Clock - pingAt) > 6f && p.PingCd <= 0 && p.Bw.Value >= HlTune.PingCost + 10f)
                {
                    int n = 0; bool sn = false; foreach (var e in r.Enemies) if (e.Alive && !e.Dropping && !e.Marked) { n++; if (e.Kind == EnemyKind.Sniper) sn = true; }
                    if (sn || n >= 4) { pendTrace = true; pingAt = r.Clock; TraceCasts++; }
                }
            }
            // ---- what went out (the executed ones are counted next tick)
            if ((b & PilotInput.Dash) != 0 && (p.Prev & PilotInput.Dash) == 0 && p.DashCd <= 0) { pendDash = DashReason ?? mdash ?? "dodge"; if (DashReason == null) DashReason = pendDash; }
            if ((b & PilotInput.Jet) != 0 && (p.Prev & PilotInput.Jet) == 0 && p.JetCd <= 0) { pendJet = JetReason ?? mjet ?? "other"; if (JetReason == null) JetReason = pendJet; }
            if ((b & PilotInput.Ability) != 0 && (prevAbil & PilotInput.Ability) == 0 && p.AbilCd <= 0) pendQ = true;
            prevAbil = b;
            var o = PilotInput.Make(mx, mz, inp.AimXf, inp.AimYf, inp.AimZf, b); o.Ext = inp.Ext;
            if (pendTrace) { o = o.WithSlot(HlTune.PingSlot, p.X, p.Y, p.Z); pendTrace = false; }
            return o;
        }
        bool pendTrace;

        public JObj Report()
        {
            JObj Map(Dictionary<string, int> d) { var o = new JObj(); var k = new List<string>(d.Keys); k.Sort(StringComparer.Ordinal); foreach (var s in k) o.Put(s, d[s]); return o; }
            int dn = 0, jn = 0; foreach (var v in DashBy.Values) dn += v; foreach (var v in JetBy.Values) jn += v;
            var rep = new JObj().Put("flair", Active ? "on" : "off (PT_OLDACE)").Put("dashesByReason", Map(DashBy)).Put("dashesTaken", dn).Put("jetsByReason", Map(JetBy)).Put("jetsTaken", jn)
                .Put("heavyPresses", HeavyPresses).Put("qPresses", QPresses).Put("traceCasts", TraceCasts)
                .Put("secondsFiringWhileMoving", SecFireMove).Put("secondsMoving", SecMoving).Put("secondsComboX2Plus", SecX2).Put("secondsComboX4", SecX4).Put("seconds", Seconds);
            if (last != null) { var t = last.Stats.Total(Math.Min(idx, last.Stats.Players.Length - 1)); rep.Put("perfect", t.Perfect).Put("good", t.Good).Put("miss", t.Miss).Put("bestCombo", t.BestCombo); }
            return rep;
        }
    }
}
