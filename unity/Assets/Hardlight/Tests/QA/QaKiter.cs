using System;
using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;

namespace Hardlight.Tests.QA
{
    // Added by the playtester (2026-11-03). A policy that can report its own numbers into the run JSON.
    public interface IQaReport { JObj Report(); }

    // The movement brain shared by the kiter and the ace: never stands still, breaks line of sight, keeps away from every
    // threat, dashes across orbs, sniper locks and wound-up rams, shakes latched ticks, jets out of melee. Reads the raid
    // the way a player reads the screen (positions, telegraphs); no Sim changes.
    public sealed class QaMover
    {
        readonly int idx; readonly Random rng;
        readonly Nav.Field reach = new Nav.Field(), walk = new Nav.Field(); readonly int[] one = new int[1];
        float gx, gz; bool hasGoal; int goalTick = -1000;
        float stuckT, lastX, lastZ; float sx = 1;
        // stats
        public int Dashes, Jets, Shakes, OrbDodges, LockDodges, RamDodges, SlamDodges;
        public float DamageTelegraphed, DamageUntelegraphed, ThreatSeconds, SecondsMoving, Seconds;
        public float SecondsLosBroken, SecondsExposed;
        public float MinDistToThreat = 999f;
        float prevArmor = -1; bool prevTelegraph;
        public readonly Dictionary<string, float> DamageBy = new Dictionary<string, float>();
        string prevCause = "none";
        public bool PodHunt;
        public float Engage;                       // > 0: prefer a spot about this many metres from the nearest enemy (the ace must kill things); 0: get as far away as possible (the kiter)
        int walkGoal = -1, walkTick = -1000;

        public QaMover(int idx, int seed) { this.idx = idx; rng = new Random(seed * 7919 + idx * 31 + 5); }

        public struct Out { public float Mx, Mz; public byte Buttons; public float Ax, Ay, Az; public bool Danger; public bool Tele; public string DashWhy, JetWhy; }   // Tele: a telegraphed threat is being dodged (the flair brain leaves the feet alone); *Why: why this tick's dash or jet went out

        public Out Next(Raid r)
        {
            var p = r.Mechs[idx]; var o = new Out(); float dt = FixedClock.Dt; Seconds += dt;
            if (prevArmor >= 0 && p.Armor < prevArmor - 0.001f)
            {
                float d = prevArmor - p.Armor;
                if (prevTelegraph) DamageTelegraphed += d; else DamageUntelegraphed += d;
                DamageBy.TryGetValue(prevCause, out float v); DamageBy[prevCause] = v + d;
            }
            prevArmor = p.Armor;
            string cause = "none"; bool tele = false;
            // ---- threats
            float nearD = 999f; Enemy nearE = null; int latched = 0; bool anyRanged = false, losBroken = true;
            float ex = 0, ez = 0, ew = 0;
            foreach (var e in r.Enemies)
            {
                if (!e.Alive || e.Dropping) continue;
                float dx = p.X - e.X, dz = p.Z - e.Z, d = (float)Math.Sqrt(dx * dx + dz * dz);
                if (e.Kind == EnemyKind.Tick && e.Latch == idx) latched++;
                if (d < nearD) { nearD = d; nearE = e; }
                float w = 1f / (1f + d * 0.06f) / (1f + d * 0.06f);
                ex += dx / Math.Max(d, 0.5f) * w; ez += dz / Math.Max(d, 0.5f) * w; ew += w;
                if (e.Kind == EnemyKind.Drone || e.Kind == EnemyKind.Sniper)
                {
                    anyRanged = true;
                    if (d < 90 && r.Los(e.X, e.CentreY, e.Z, p.X, p.Y + HlTune.EyeHeight, p.Z)) losBroken = false;
                }
            }
            if (nearD < 999f) { ThreatSeconds += nearD < 40f ? dt : 0; if (nearD < MinDistToThreat) MinDistToThreat = nearD; }
            if (anyRanged) { if (losBroken) SecondsLosBroken += dt; else SecondsExposed += dt; }
            // ---- goal (every half second, or when reached)
            bool reached = hasGoal && (gx - p.X) * (gx - p.X) + (gz - p.Z) * (gz - p.Z) < 16f;
            if (!hasGoal || reached || r.Tick - goalTick >= 30) PickGoal(r, p);
            Steer(r, p, gx, gz, out float mx, out float mz);
            if (mx == 0 && mz == 0) { float dx = gx - p.X, dz = gz - p.Z, l = Math.Max(0.1f, (float)Math.Sqrt(dx * dx + dz * dz)); mx = dx / l; mz = dz / l; }
            // separation: when something is close, lean away from the pack
            if (ew > 0 && nearD < 14f)
            {
                float l = Math.Max(0.01f, (float)Math.Sqrt(ex * ex + ez * ez)); float k = Math.Min(1.2f, (14f - nearD) / 8f);
                mx += ex / l * k; mz += ez / l * k;
            }
            // ---- reactions
            byte b = 0; bool dashReady = p.DashCd <= 0 && p.Over <= 0 && (p.Prev & PilotInput.Dash) == 0;
            float dmx = 0, dmz = 0; bool wantDash = false, shakeDash = false;
            if (latched > 0)
            {
                cause = "tick-latched"; tele = true;
                if (dashReady) { wantDash = true; shakeDash = true; dmx = mx; dmz = mz; if (dmx == 0 && dmz == 0) dmx = 1; Shakes++; }
            }
            foreach (var q in r.Orbs)
            {
                float dx = p.X - q.X, dz = p.Z - q.Z, d2 = dx * dx + dz * dz;
                if (d2 > 14f * 14f || dx * q.Vx + dz * q.Vz <= 0) continue;
                cause = "orb"; tele = true;
                float vl = (float)Math.Sqrt(q.Vx * q.Vx + q.Vz * q.Vz) + 1e-3f;
                if (dashReady && !wantDash) { sx = -sx; dmx = -q.Vz / vl * sx; dmz = q.Vx / vl * sx; wantDash = true; OrbDodges++; }
                else if (!wantDash) { mx = -q.Vz / vl * sx; mz = q.Vx / vl * sx; }   // side-step on foot
                break;
            }
            foreach (var e in r.Enemies)
            {
                if (!e.Alive) continue;
                float dx = p.X - e.X, dz = p.Z - e.Z, l = Math.Max(0.1f, (float)Math.Sqrt(dx * dx + dz * dz));
                if (e.Kind == EnemyKind.Sniper && e.Wind > 0 && e.Wind <= HlRoster.SniperLockAt + 0.15f)
                {
                    cause = "sniper-lock"; tele = true;
                    if (dashReady && !wantDash) { sx = -sx; dmx = -dz / l * sx; dmz = dx / l * sx; wantDash = true; LockDodges++; }
                }
                else if (e.Armored && (e.State == EState.Tell || e.State == EState.Charge) && l < 24f)
                {
                    cause = e.Kind == EnemyKind.Boss ? "boss-ram" : e.Kind == EnemyKind.Bulwark ? "bulwark-bash" : "walker-ram"; tele = true;
                    if (dashReady && !wantDash) { sx = -sx; dmx = -dz / l * sx; dmz = dx / l * sx; wantDash = true; RamDodges++; }
                    else if (!wantDash) { mx = -dz / l * sx; mz = dx / l * sx; }
                }
                else if (e.Kind == EnemyKind.Boss && e.State == EState.Slam)
                {
                    float ax = p.X - e.Ax, az = p.Z - e.Az, al = Math.Max(0.1f, (float)Math.Sqrt(ax * ax + az * az));
                    if (al < HlRoster.BossStompR + 5f) { cause = "boss-slam"; tele = true; mx = ax / al; mz = az / al; if (dashReady && !wantDash) { dmx = mx; dmz = mz; wantDash = true; SlamDodges++; } }
                }
            }
            if (wantDash) { b |= PilotInput.Dash; mx = dmx; mz = dmz; Dashes++; }
            // a jump: out of melee with anything fast (ticks, walkers close), or when stuck
            float mv = (p.X - lastX) * (p.X - lastX) + (p.Z - lastZ) * (p.Z - lastZ); lastX = p.X; lastZ = p.Z;
            if (mv < 0.0004f) stuckT += dt; else stuckT = 0;
            bool jet = false; string jwhy = null;
            if (p.JetCd <= 0 && p.JetReady && (p.Prev & PilotInput.Jet) == 0)
            {
                if (stuckT > 0.5f) { jet = true; jwhy = "stuck"; }
                else if (nearE != null && nearD < 5f && !wantDash) { jet = true; jwhy = "melee"; }
            }
            if (jet) { b |= PilotInput.Jet; Jets++; stuckT = 0; }
            if (nearD < 25f && cause == "none") cause = "near-" + nearE.Kind.ToString().ToLowerInvariant();
            prevCause = cause; prevTelegraph = tele;
            if (mx * mx + mz * mz > 0.01f) SecondsMoving += dt;
            o.Mx = mx; o.Mz = mz; o.Buttons = b; o.Tele = tele; o.DashWhy = wantDash ? (shakeDash ? "shake" : "dodge") : null; o.JetWhy = jet ? jwhy : null;
            bool still = mx == 0 && mz == 0;
            o.Ax = p.X + (still ? 0 : mx) * 40f; o.Ay = p.Y + HlTune.EyeHeight; o.Az = p.Z + (still ? 40f : mz) * 40f;
            o.Danger = nearD < 18f || tele || latched > 0;
            return o;
        }

        void PickGoal(Raid r, Mech p)
        {
            goalTick = r.Tick; hasGoal = true;
            var nav = r.Nav; int me = nav.NodeAt(p.X, p.Y, p.Z);
            if (me < 0) { gx = p.X + (float)(rng.NextDouble() * 2 - 1) * 20f; gz = p.Z + (float)(rng.NextDouble() * 2 - 1) * 20f; return; }
            one[0] = me; nav.Flow(reach, one);
            // a pod worth taking while nothing is on us
            if (PodHunt)
            {
                float nearest2 = 1e9f;
                foreach (var e in r.Enemies) if (e.Alive && !e.Dropping) { float dx = e.X - p.X, dz = e.Z - p.Z; nearest2 = Math.Min(nearest2, dx * dx + dz * dz); }
                if (nearest2 > 22f * 22f)
                    foreach (var pod in r.Pods)
                    {
                        float dx = pod.X - p.X, dz = pod.Z - p.Z;
                        if (dx * dx + dz * dz < 45f * 45f && Math.Abs(pod.Y - p.Y) < 5f) { gx = pod.X; gz = pod.Z; return; }
                    }
            }
            int n = nav.Count, step = Math.Max(1, n / 500), start = rng.Next(step);
            float best = -1e9f; float bx = p.X, bz = p.Z;
            for (int i = start; i < n; i += step)
            {
                if (!nav.Alive[i]) continue;
                float cx = nav.NX[i], cy = nav.NY[i], cz = nav.NZ[i];
                float dx = cx - p.X, dz = cz - p.Z, dm = (float)Math.Sqrt(dx * dx + dz * dz);
                if (dm < 8f || dm > 55f || Math.Abs(cy - p.Y) > 3f) continue;
                if (nav.PathMetres(reach, i) > 80f) continue;
                float minD = 80f; bool seen = false;
                foreach (var e in r.Enemies)
                {
                    if (!e.Alive || e.Dropping) continue;
                    float ddx = cx - e.X, ddz = cz - e.Z, d = (float)Math.Sqrt(ddx * ddx + ddz * ddz);
                    float w = e.Kind == EnemyKind.Tick ? 0.7f : e.Kind == EnemyKind.Boss ? 0.7f : 1f;
                    d *= w; if (d < minD) minD = d;
                    if ((e.Kind == EnemyKind.Drone || e.Kind == EnemyKind.Sniper) && d < 90f && r.Los(e.X, e.CentreY, e.Z, cx, cy + HlTune.EyeHeight, cz)) seen = true;
                }
                float score;
                if (Engage > 0f) score = -Math.Abs(minD - Engage) - (seen ? 4f : 0f) - dm * 0.05f + (float)rng.NextDouble() * 4f;
                else score = minD - (seen ? 22f : 0f) - dm * 0.15f + (float)rng.NextDouble() * 4f;
                if (score > best) { best = score; bx = cx; bz = cz; }
            }
            gx = bx; gz = bz;
        }

        void Steer(Raid r, Mech p, float tx0, float tz0, out float mx, out float mz)
        {
            var nav = r.Nav; int g = nav.NodeAt(tx0, p.Y, tz0); one[0] = g;
            if (g < 0) { mx = mz = 0; return; }
            if (g != walkGoal || r.Tick - walkTick > 20) { walkGoal = g; walkTick = r.Tick; nav.Flow(walk, one); }
            int n = nav.NodeAt(p.X, p.Y, p.Z), nx = nav.Downhill(walk, n), nn = nx >= 0 ? nav.Downhill(walk, nx) : -1;
            float tx = tx0, tz = tz0;
            if (nn >= 0) { tx = nav.NX[nn]; tz = nav.NZ[nn]; } else if (nx >= 0) { tx = nav.NX[nx]; tz = nav.NZ[nx]; }
            float dx = tx - p.X, dz = tz - p.Z, l = (float)Math.Sqrt(dx * dx + dz * dz);
            if (l < 0.3f) { mx = mz = 0; return; }
            mx = dx / l; mz = dz / l;
        }

        public JObj Report()
        {
            var by = new JObj(); foreach (var kv in DamageBy) by.Put(kv.Key, kv.Value);
            return new JObj()
                .Put("seconds", Seconds).Put("secondsMoving", SecondsMoving).Put("movingShare", Seconds > 0 ? SecondsMoving / Seconds : 0f)
                .Put("dashes", Dashes).Put("jets", Jets).Put("tickShakes", Shakes).Put("orbDodges", OrbDodges).Put("sniperLockDodges", LockDodges).Put("ramDodges", RamDodges).Put("slamDodges", SlamDodges)
                .Put("armourLostTelegraphed", DamageTelegraphed).Put("armourLostUntelegraphed", DamageUntelegraphed)
                .Put("dodgeableShare", DamageTelegraphed + DamageUntelegraphed > 0 ? DamageTelegraphed / (DamageTelegraphed + DamageUntelegraphed) : 1f)
                .Put("armourLostBy", by)
                .Put("secondsWithRangedLosBroken", SecondsLosBroken).Put("secondsWithRangedLosOpen", SecondsExposed)
                .Put("secondsWithEnemyUnder40m", ThreatSeconds).Put("closestApproachM", MinDistToThreat);
        }
    }

    // The kiter: never fires, only moves, jumps and dashes. If it lives, the game does not punish a mover.
    public sealed class KiterPolicy : IQaPolicy, IQaReport
    {
        readonly QaMover mv; readonly int idx; readonly HlAutopilot way;
        public KiterPolicy(int idx, int seed) { this.idx = idx; mv = new QaMover(idx, seed); way = new HlAutopilot(idx); }
        public PilotInput Next(Raid r)
        {
            var p = r.Mechs[idx];
            if (p.Dead) return default;
            if (r.Choosing) return PilotInput.Make(0, 0, p.AimX, p.AimY, p.AimZ, PilotInput.Extract);
            var o = mv.Next(r);
            if (r.Phase == ExtractPhase.Approach || r.Phase == ExtractPhase.Charge)
            {   // GDD-D101: walk to the point, hold E there, stand in the zone (still never fires)
                var w = way.Next(r); var k = PilotInput.Make(w.MoveXf, w.MoveZf, o.Ax, o.Ay, o.Az, (byte)(o.Buttons & ~PilotInput.Dash)); k.Ext = w.Ext;
                return k;
            }
            return PilotInput.Make(o.Mx, o.Mz, o.Ax, o.Ay, o.Az, o.Buttons);
        }
        public JObj Report() => mv.Report();
    }

    // The ace: the kiter's feet with the optimizer's hands. Aimed fire and Perfect heavies come from the autopilot's
    // targeting; Q (the shoulder active) goes with the autopilot's rules; R Ping when snipers or a pack show;
    // Netsight casts (Blackout, Decoy, Supply) only when nothing is within reach; pods when nothing is close.
    public sealed class AcePolicy : IQaPolicy, IQaReport
    {
        readonly QaMover mv; readonly OptimizerPolicy opt; readonly int idx; int pingAt = -9999; readonly HlAutopilot way;
        public readonly QaFlairBrain Brain;
        public int Pings, QPresses;
        public AcePolicy(int idx, int seed)
        {
            this.idx = idx; mv = new QaMover(idx, seed) { PodHunt = true, Engage = 16f }; way = new HlAutopilot(idx); Brain = new QaFlairBrain(idx, seed);
            opt = new OptimizerPolicy(idx, true);
            if (Brain.Active) { opt.CastGate = Brain.SafeGate; opt.HeavyGate = QaFlairBrain.HeavyGate; opt.Loose = true; }   // the skills layer (QaFlair): its heavy range and its looser brace gate
            else opt.CastGate = SafeToBrace;                                                                                   // PT_OLDACE=1: the ace as it was
        }
        static bool SafeToBrace(Raid r, Mech p)
        {
            foreach (var e in r.Enemies)
            {
                if (!e.Alive) continue; float dx = e.X - p.X, dz = e.Z - p.Z; float lim = e.Kind == EnemyKind.Tick ? 26f : 20f;
                if (dx * dx + dz * dz < lim * lim) return false; if (e.Kind == EnemyKind.Sniper && e.Wind > 0) return false;
            }
            foreach (var q in r.Orbs) { float dx = q.X - p.X, dz = q.Z - p.Z; if (dx * dx + dz * dz < 25f * 25f) return false; }
            return true;
        }
        public PilotInput Next(Raid r)
        {
            var p = r.Mechs[idx];
            if (p.Dead) return default;
            bool zonePhase = r.Phase == ExtractPhase.Approach || r.Phase == ExtractPhase.Charge; bool atSpot = QaFlairBrain.NearSpot(r, p);   // GDD-D101: the point first: no dash, no jump, no brace while walking to it and holding E
            Brain.Ctx = new QaFlairCtx { NoDash = atSpot, NoJet = atSpot, NoBrace = atSpot };
            var oi = opt.Next(r);
            if (r.Choosing) return oi;
            if (oi.Has(PilotInput.Netsight)) return oi;          // mid-cast: braced in the map (the gate said it was safe to open)
            var m = mv.Next(r);
            byte b = (byte)(oi.Buttons & ~(PilotInput.Dash | PilotInput.Jet)); b |= m.Buttons;
            var o = PilotInput.Make(m.Mx, m.Mz, oi.AimXf, oi.AimYf, oi.AimZf, b);
            if (zonePhase)
            {   // GDD-D101: the point first: the autopilot's feet and its E hold, the optimizer's hands
                var w = way.Next(r); o = PilotInput.Make(w.MoveXf, w.MoveZf, oi.AimXf, oi.AimYf, oi.AimZf, (byte)((b & ~PilotInput.Dash) | (w.Buttons & PilotInput.Jet))); o.Ext = w.Ext;   // the route's jet too: a roof relay is reached from its jet cell
                if (w.Has(PilotInput.Jet)) Brain.Ctx.ExtJet = "route";
            }
            if (!Brain.Active)
            {
                o = Brain.Apply(r, o, m);   // measures only
                if (p.PingCd <= 0 && p.Bw.Value >= HlTune.PingCost + 15f && r.Tick - pingAt > 60 * 6)
                {
                    int n = 0; bool sn = false; foreach (var e in r.Enemies) if (e.Alive && !e.Dropping && !e.Marked) { n++; if (e.Kind == EnemyKind.Sniper) sn = true; }
                    if (sn || n >= 5) { o = o.WithSlot(HlTune.PingSlot, p.X, p.Y, p.Z); pingAt = r.Tick; Pings++; }
                }
            }
            else o = Brain.Apply(r, o, m);
            if ((o.Buttons & PilotInput.Ability) != 0) QPresses++;
            return o;
        }
        public JObj Report() => mv.Report().Put("pingCasts", Pings + Brain.TraceCasts).Put("abilityTicksHeld", QPresses).Put("flair", Brain.Report());
    }

    public sealed class KiterPersona : QaPersona
    {
        public override string Name => "kiter";
        public override string Plays => "Never fires: moves all the time, breaks line of sight from drones and snipers, dashes across orbs, sniper locks and wound-up rams, shakes latched ticks with a dash, jets out of melee. Starter kit; a run ends at the cap if it lives.";
        public override void Garage(Campaign c, int mech, int seed) { }
        public override IQaPolicy Pilot(int mech, int seed) => new KiterPolicy(mech, seed);
    }

    public sealed class AcePersona : QaPersona
    {
        public override string Name => "ace";
        public override string Plays => "The kiter's movement plus aimed fire, a heavy on every near enemy (Perfect-timed), Q ability, R Trace on snipers or packs, Netsight casts when safe, pods when nothing is close. Optimizer garage by seed.";
        public override void Garage(Campaign c, int mech, int seed) { new OptimizerPersona().Garage(c, mech, seed); }
        public override IQaPolicy Pilot(int mech, int seed) => new AcePolicy(mech, seed);
    }
}
