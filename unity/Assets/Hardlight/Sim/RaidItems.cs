using System;
using System.Collections.Generic;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    // Pack A (plan A2): the rail rifle (Arm-R light gun), the plasma cutter (Arm-L heavy, a held beam on an energy meter), the mag-winch (Arm-L heavy, on the ATB ring), the siege mortar and
    // Cryo flash-vent (the shoulder's Q), the Nanite core, and the Elite's salvage crate. The Reactor Mk2 is only stats (power
    // shortens the ATB fill: Core). Numbers: HlTune "Pack A items". No new RNG draw outside the plasma's spread, so a raid
    // without these parts plays and hashes exactly as before.
    public sealed partial class Raid
    {
        // ---- per tick: the shoulder active's cooldown and press, the Nanite core

        void updateItems(Mech p, float dt, bool abilityPressed)
        {
            var st = p.Stats;
            if (p.AbilCd > 0) { p.AbilCd -= dt; if (p.AbilCd <= 0) { p.AbilCd = 0; Emit(HlEv.AbilityReady, p.Idx); } }
            if (abilityPressed && st.Active != ActiveKind.None) castActive(p);
            if (st.Nanite) updateNanite(p, dt);
        }

        // ---- plasma cutter (heavy arm, hold RMB): a short hitscan beam, 14 hits a second, on an energy meter. PlasmaCap seconds from full,
        // then it locks out until the meter has refilled at PlasmaRecharge seconds a second. It ignores walker armour and does 4x the
        // minigun's structure damage a hit. No ATB ring while it is fitted; the Arm-R gun is untouched.

        // The meter as a fraction of the raid's PlasmaCap (Sandbox 8b); null reads the default. Views pass raid.Move.
        public static float BeamFrac(Mech p, HlMoveTune tune = null) { float cap = (tune ?? HlMoveTune.Default).PlasmaCap; return p.BeamE < 0 ? 1f : Math.Min(1f, p.BeamE / cap); }

        void updateBeam(Mech p, float dt, bool press, bool held)
        {
            if (p.BeamE < 0 || p.BeamE > Move.PlasmaCap) p.BeamE = Move.PlasmaCap;   // Sandbox 8b: a PlasmaCap pushed below a full meter trims it (never at the defaults: BeamE never passes the cap)
            p.Cue -= dt; p.BeamCool -= dt;
            if (held && p.Over <= 0 && !p.BeamLock && p.BeamE > 0)
            {
                if (!p.Beaming) { p.Beaming = true; Emit(HlEv.BeamOn, p.Idx, 0, p.X, p.Y, p.Z, p.BeamE); shakeTicks(p, 1, Grade.None); }   // lighting the beam smashes the ticks riding the mech
                p.BeamE = Math.Max(0, p.BeamE - dt);
                if (p.BeamCool <= 0) { firePlasma(p); p.BeamCool = Math.Max(p.BeamCool, -dt) + 1f / Move.PlasmaRate; }
                if (p.BeamE <= 0) { p.BeamLock = true; p.Beaming = false; Emit(HlEv.BeamOff, p.Idx, 1, p.X, p.Y, p.Z, 0); }
                return;
            }
            if (p.Beaming) { p.Beaming = false; Emit(HlEv.BeamOff, p.Idx, 0, p.X, p.Y, p.Z, p.BeamE); }
            else if (press && (p.BeamLock || p.Over > 0) && p.Cue <= 0) { p.Cue = .6f; Emit(HlEv.HeavyDenied, p.Idx); }
            if (p.BeamE < Move.PlasmaCap)
            {
                p.BeamE = Math.Min(Move.PlasmaCap, p.BeamE + Move.PlasmaRecharge * dt);
                if (p.BeamLock && p.BeamE >= Move.PlasmaCap) { p.BeamLock = false; Emit(HlEv.BeamReady, p.Idx); }
            }
        }

        // The nozzle: on the heavy arm, the side the bunker-buster fires from.
        public static void HeavyMuzzle(Mech p, out float x, out float y, out float z, HlMoveTune t = null)
        {
            Forward(p.Aim, out float fx, out float fz);
            t = t ?? HlMoveTune.Default; float s = t.MechScale;
            x = p.X + fx * 4f * s + fz * 2.8f * s; z = p.Z + fz * 4f * s - fx * 2.8f * s; y = p.Y + t.EyeHeight - 1.2f * s;
        }

        void firePlasma(Mech p)
        {
            HeavyMuzzle(p, out float tx, out float ty, out float tz, Move);
            float dx = p.AimX - tx, dy = p.AimY - ty, dz = p.AimZ - tz, d = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (d < 4f) { Forward(p.Aim, out dx, out dz); dy = 0; d = 1; }
            if (pointBlank(p)) shootTicks(p);
            float sp = Move.PlasmaSpread;
            float ux = dx / d + (Rng.Float() - .5f) * sp, uy = dy / d + (Rng.Float() - .5f) * sp * .5f, uz = dz / d + (Rng.Float() - .5f) * sp;
            float ul = (float)Math.Sqrt(ux * ux + uy * uy + uz * uz); ux /= ul; uy /= ul; uz /= ul;
            float best = Move.PlasmaRange; Enemy hit = null;
            foreach (var e in Enemies)
            {
                if (!e.Alive) continue;
                if (RaySphere(tx, ty, tz, ux, uy, uz, e.X, e.CentreY, e.Z, HitRadius(e), out float t) && t < best) { best = t; hit = e; }
            }
            int kind = 0;
            if (District.Ray(tx, ty, tz, ux, uy, uz, best, out int hx, out int hy, out int hz, out float wd) && wd < best)
            {
                best = wd; hit = null; kind = 2;
                District.Damage(hx, hy, hz, Move.PlasmaStruct, p.Idx);
            }
            // a light hit scales with the Arm-R gun's Mk; the cutter is a heavy, so swap that for its own Mk
            if (hit != null) { kind = 1; tutBeam = true; hitEnemy(hit, Move.PlasmaDmg * p.Stats.HeavyUp / p.Stats.GunUp, p.Idx, HitKind.Light, Grade.None, true); tutBeam = false; }   // GDD-D213 (review M2): the beam is the cutter's heavy in First Light's HEAVY
            Emit(HlEv.Shot, p.Idx, kind, tx, ty, tz, 2, Grade.None, tx + ux * best, ty + uy * best, tz + uz * best);
            propRay(p.Idx, tx, ty, tz, ux, uy, uz, best);   // GDD-D135
            camRay(p.Idx, tx, ty, tz, ux, uy, uz, best);    // GDD-D166
            vaultBeam(p.Idx, tx + ux * best, ty + uy * best, tz + uz * best);   // GDD-D166: a beam held on a door is the hold
            addHeat(p, Move.PlasmaHeat);
        }

        // ---- rail rifle: one slug along the aim, through every enemy in line and up to three voxels; full damage to walkers.
        // Each voxel puts RailStructVoxel into its chunk, one chunk taking at most RailStructCap from a slug.

        readonly int[] railIds = new int[3]; readonly float[] railSums = new float[3];   // cleared at the top of each shot
        readonly HashSet<int> blastDone = new HashSet<int>();                              // cleared before each blast; the blasts never nest

        void fireRail(Mech p)
        {
            Muzzle(p, out float tx, out float ty, out float tz, Move);
            float dx = p.AimX - tx, dy = p.AimY - ty, dz = p.AimZ - tz, d = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (d < 4f) { Forward(p.Aim, out dx, out dz); dy = 0; d = 1; }
            if (pointBlank(p)) shootTicks(p);
            float ux = dx / d, uy = dy / d, uz = dz / d;
            float end = Move.RailRange, travelled = 0;
            var ids = railIds; var sums = railSums; Array.Clear(ids, 0, 3); Array.Clear(sums, 0, 3);
            int voxels = 0;
            while (voxels < (int)HlTune.RailVoxels)
            {
                float ox = tx + ux * travelled, oy = ty + uy * travelled, oz = tz + uz * travelled;
                if (!District.Ray(ox, oy, oz, ux, uy, uz, end - travelled, out int hx, out int hy, out int hz, out float wd)) break;
                var c = District.ChunkAtCell(hx, hy, hz);
                if (c != null && c.Kind != ChunkKind.Ground)
                {
                    int slot = -1;
                    for (int k = 0; k < voxels; k++) if (ids[k] == c.Id) slot = k;
                    if (slot < 0) { slot = voxels; ids[slot] = c.Id; }
                    float amount = Math.Min(Move.RailStructVoxel, Move.RailStructCap - sums[slot]);
                    if (amount > 0) { sums[slot] += amount; District.Damage(hx, hy, hz, amount, p.Idx); }
                }
                else if (c != null) { voxels = (int)HlTune.RailVoxels; end = travelled + wd + 0.5f; break; }   // the ground stops a slug
                voxels++;
                travelled += wd + 1f;
                if (voxels >= (int)HlTune.RailVoxels) end = Math.Min(end, travelled);
            }
            int pierced = 0;
            foreach (var e in Enemies)
            {
                if (!e.Alive) continue;
                if (RaySphere(tx, ty, tz, ux, uy, uz, e.X, e.CentreY, e.Z, HitRadius(e), out float t) && t < end)
                { hitEnemy(e, Move.RailDmg, p.Idx, HitKind.Light, Grade.None, true); pierced++; }
            }
            Emit(HlEv.Shot, p.Idx, pierced > 0 ? 1 : voxels > 0 ? 2 : 0, tx, ty, tz, 3, Grade.None, tx + ux * end, ty + uy * end, tz + uz * end);
            propRay(p.Idx, tx, ty, tz, ux, uy, uz, end);   // GDD-D135
            camRay(p.Idx, tx, ty, tz, ux, uy, uz, end);    // GDD-D166
            addHeat(p, Move.RailHeat);
        }

        // ---- mag-winch (GDD-D168): the ATB heavy. The ring shot launches a cable along the aim (WinchRange, WinchRangePerfect on a Perfect)
        // and latches the first enemy or wall it meets for WinchLatch s; the launch moves nothing. The latch deals WinchDmg x the ring's grade
        // and power; a Perfect stuns the enemy PileStun (replacing the 1 s Perfect stagger), never a boss. A Perfect on a pillar tears it out
        // and latches nothing. While latched each RMB release is one reel pulse (updateWinch).

        // Light targets are reeled to the mech; walkers (in code the heavy kinds: walkers, the Elite, Bulwarks, bosses, a Warden's parts) reel the mech to them.
        public static bool WinchLight(Enemy e) => e.Kind == EnemyKind.Drone || e.Kind == EnemyKind.Tick || e.Kind == EnemyKind.Sniper;

        bool fireWinch(Mech p, Grade grade)
        {
            bool perfect = grade == Grade.Perfect;
            float range = perfect ? Move.WinchRangePerfect : Move.WinchRange;
            Muzzle(p, out float tx, out float ty, out float tz, Move);
            float dx = p.AimX - tx, dy = p.AimY - ty, dz = p.AimZ - tz, d = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (d < 4f) { Forward(p.Aim, out dx, out dz); dy = 0; d = 1; }
            float ux = dx / d, uy = dy / d, uz = dz / d, best = range; Enemy hit = null;
            foreach (var e in Enemies)
                if (e.Alive && !e.Dropping && !ownRiders.Contains(e.Id) && RaySphere(tx, ty, tz, ux, uy, uz, e.X, e.CentreY, e.Z, HitRadius(e), out float t) && t < best) { best = t; hit = e; }   // K-3: the cable passes its own pilot's riders
            bool wall = District.Ray(tx, ty, tz, ux, uy, uz, best, out int hx, out int hy, out int hz, out float wd) && wd < best;
            if (wall && hit != null && hit.Kind == EnemyKind.Sniper && hit.Perch >= 0)
            {   // GF-1 (build): aimed at a perched sniper, the cable does not bite its own roof edge (ledgeCell). It walks on past ledge cells in
                // quarter-metre steps (R3-1: the first real wall behind them, such as cover standing above its feet, still stops it)
                int sx = hx, sy = hy, sz = hz; float at = wd;
                for (int k = 0; k < 400 && wall && ledgeCell(hit, hx, hy, hz); k++)
                {
                    at += 0.25f;
                    if (at >= best) { wall = false; break; }
                    if (!District.Ray(tx + ux * at, ty + uy * at, tz + uz * at, ux, uy, uz, best - at, out int nx, out int ny, out int nz, out float nd)) { wall = false; break; }
                    if (nx == sx && ny == sy && nz == sz) continue;   // still inside the skipped cell
                    hx = sx = nx; hy = sy = ny; hz = sz = nz; wd = at + nd; at = wd;
                    if (wd >= best) wall = false;
                }
            }
            if (wall) { best = wd; hit = null; }
            float px = tx + ux * best, py = ty + uy * best, pz = tz + uz * best;
            int what = 0; bool connected = false;
            if (hit != null)
            {
                connected = !hit.Called;                  // EX-3: a called unit pays no Perfect
                if (hit.Kind == EnemyKind.Tick && hit.Latch >= 0 && hit.Latch < Mechs.Count && hit.Latch != p.Idx)
                {   // GDD-D170 (8): a tick riding a partner: every tick comes off that partner, thrown and stunned (shakeTicks, TickShakeStun), and only
                    // the latched one stays to be reeled (its throw is cancelled; a Perfect's stun below replaces its shake stun)
                    shakeTicks(Mechs[hit.Latch], 3, Grade.None, p.Idx);   // K-4: V 3, each credited to the winch pilot (KnockBy); B stays the partner
                    hit.KnockT = 0; hit.KVx = hit.KVz = 0;
                }
                bool noStun = hit.Kind == EnemyKind.Boss || hit.WinchStun || hit.WinchLock > 0;   // GDD-D168: a boss is never stunned; GDD-D170 (5): nor a unit inside its winch lockout
                hitEnemy(hit, Move.WinchDmg, p.Idx, HitKind.Heavy, grade, false, HlTune.PileStun, noStun, true);   // one stun of PileStun, no Tandem stagger on it (GDD-D170 (5))
                if (perfect && !noStun && hit.Alive && staggerWritten) hit.WinchStun = true;   // only when this hit wrote the stun (review 8)
                if (hit.Alive && !hit.Dropping && hit.HeldBy == 0) { what = WinchLight(hit) ? 1 : 3; winchLatch(p, what, hit.Id, hit.X, hit.CentreY, hit.Z, grade); }
            }
            else if (wall)
            {
                var c = District.ChunkAtCell(hx, hy, hz);
                if (c != null && c.Kind != ChunkKind.Ground)
                {
                    if (perfect && c.Kind == ChunkKind.Pillar) { District.Damage(hx, hy, hz, c.Hp + 1f, p.Idx); what = 4; }
                    else { District.Damage(hx, hy, hz, perfect ? Move.WinchStructPerfect : Move.WinchStruct, p.Idx); }
                }
                if (what == 0) { what = 2; winchLatch(p, 2, 0, px, py, pz, grade); p.WinchCx = hx; p.WinchCy = hy; p.WinchCz = hz; }   // review 7: the anchor cell
            }
            Emit(HlEv.WinchHook, p.Idx, what, px, py, pz, best, grade);
            propRay(p.Idx, tx, ty, tz, ux, uy, uz, best);   // GDD-D135
            camRay(p.Idx, tx, ty, tz, ux, uy, uz, best);    // GDD-D166
            vaultStrike(p.Idx, tx + ux * best, ty + uy * best, tz + uz * best);   // GDD-D166: the hook on a door
            addHeat(p, HlTune.PileHeat);
            return connected;                             // true only when an enemy was hooked: what a Perfect's Bandwidth reads (GDD-D102)
        }

        void winchLatch(Mech p, int on, int id, float x, float y, float z, Grade grade)
        {
            p.WinchOn = on; p.WinchId = id; p.WinchAx = x; p.WinchAy = y; p.WinchAz = z; p.WinchNo = 0; p.WinchCx = p.WinchCy = p.WinchCz = 0;
            p.WinchT = Move.WinchLatch; p.WinchLeft = grade == Grade.Miss ? HlTune.WinchMissPulses : HlTune.WinchPulses;   // GDD-D170 (6)
            p.WinchYankT = 0; p.WinchQueued = false; p.WinchHeld = false; p.WinchGrace = 0;
        }

        // GDD-D170 (5), after each enemy's tick: a winch stun that has run out starts the lockout, which then counts down.
        void winchLockTick(Enemy e, float dt)
        {
            if (e.WinchStun && e.Stag <= 0) { e.WinchStun = false; e.WinchLock = Move.WinchStunLock; }
            else if (e.WinchLock > 0) e.WinchLock = Math.Max(0, e.WinchLock - dt);
        }

        // GF-1 (build), R3-1: a wall cell that is a perched sniper's own ledge: its top within WinchLedgeDrop under the sniper's feet and no
        // higher than 0.5 m over them, within WinchLedgeNear of it on the flat.
        static bool ledgeCell(Enemy s, int hx, int hy, int hz)
        {
            float wx = hx + .5f - s.X, wz = hz + .5f - s.Z;
            return hy + 1 >= s.Y - HlTune.WinchLedgeDrop && hy + 1 <= s.Y + 0.5f && wx * wx + wz * wz <= HlTune.WinchLedgeNear * HlTune.WinchLedgeNear;
        }

        // GDD-D170 (7): how far short of a wall anchor or a heavy enemy a mech pull stops (on the flat).
        float mechStop(Enemy t) => (t != null ? t.R : 0f) + Move.MechRadius + 1f;

        // GF-1 (build): a sniper still standing on its perch.
        static bool onLedge(Enemy e) => e.Kind == EnemyKind.Sniper && e.Perch >= 0;

        // GF-1 (build): how far the sniper is from its perch chunk's edge along (ux, uz) on the flat (0 if it has no perch chunk).
        float ledgeClear(Enemy e, float ux, float uz)
        {
            if (e.Perch < 0 || e.Perch >= District.Chunks.Count) return 0f;
            var c = District.Chunks[e.Perch];
            float tx = ux > 1e-4f ? (c.MaxX + 1 - e.X) / ux : ux < -1e-4f ? (c.MinX - e.X) / ux : float.MaxValue;
            float tz = uz > 1e-4f ? (c.MaxZ + 1 - e.Z) / uz : uz < -1e-4f ? (c.MinZ - e.Z) / uz : float.MaxValue;
            return Math.Max(0f, Math.Min(tx, tz));
        }

        Enemy winchTarget(Mech p)
        {
            foreach (var e in Enemies) if (e.Id == p.WinchId) return e;
            return null;
        }

        // One tick of a latch (from updatePile, after the mech moved). A pulse fires on the release edge of a press that began after the latch
        // (GF-5); a release during a running yank is buffered once and fires the tick that yank ends (GF-7). A pull of the mech waits out any
        // other shove (EX-4). No ring, no ATB, no heat, no HeavyDenied.
        void updateWinch(Mech p, float dt, bool press, bool down)
        {
            bool yanking = p.WinchYankT > 0;
            if (yanking) p.WinchYankT -= dt;
            p.WinchT -= dt;
            if (p.InNet) { press = false; p.WinchHeld = false; }   // EX-1 (build), R3-3: an open map keeps the latch and its clock, pulses nothing and cancels a held press
            Enemy t = p.WinchOn == 2 ? null : winchTarget(p);
            if (p.WinchOn != 2)
            {
                if (t == null || !t.Alive || t.Dropping || t.HeldBy != 0) { winchDrop(p, 2); return; }   // dead, lifted by the Juggernaut, or dropping in again
                p.WinchAx = t.X; p.WinchAy = t.CentreY; p.WinchAz = t.Z;   // the cable follows it
                if (p.WinchOn == 3 && p.WinchYankT > 0 && Dist2(p.X, p.Z, t.X, t.Z) <= mechStop(t) * mechStop(t))
                {   // review R-2: an enemy walking into the pull: the yank ends once the mech is at its stop (never into it, never past it)
                    p.ShoveT = 0; p.WinchYankT = 0; p.ShoveX = p.ShoveZ = 0;
                }
            }
            else if (!District.Solid(p.WinchCx, p.WinchCy, p.WinchCz)) { winchDrop(p, 2); return; }   // review 7: the wall it hooked is gone
            if (p.Over > 0 || Dist2(p.X, p.Z, p.WinchAx, p.WinchAz) > Move.WinchSnap * Move.WinchSnap) { winchDrop(p, 3); return; }
            if (press) p.WinchHeld = true;
            if (p.WinchHeld && !down) { p.WinchHeld = false; if (p.WinchLeft > 0) p.WinchQueued = true; }
            if (p.WinchQueued && p.WinchYankT <= 0 && p.WinchT > 0 && (p.WinchOn == 1 || p.ShoveT <= 0)) { p.WinchQueued = false; winchPulse(p, t); }   // N-1: no new pulse after the 3 s
            // GDD-D170 (2), reversed by kr0 2026-11-22: the stun just runs out with time. A knocked enemy skips its own stagger clock this tick
            // (updateBot steps the knock instead), so a yanked one has the tick taken off here (the mechs step before the enemies).
            if (p.WinchOn == 1 && t.KnockT > 0 && t.KnockBy == p.Idx && p.WinchYankT > 0 && t.Stag > 0) t.Stag = Math.Max(0, t.Stag - (t.SlowT > 0 ? dt * Move.VentSlow : dt));   // K-1: only this pilot's own running yank
            if (yanking && p.WinchOn != 1 && p.WinchYankT <= 0 && p.ShoveT <= 0) { p.Vx = p.Vz = 0; }   // review R-6: a mech pull ends where it stops (no slide into the stop's 1 m), unless a chained pulse goes on
            if (p.WinchLeft <= 0 && p.WinchYankT <= 0) { winchDrop(p, 0); return; }
            if (p.WinchT <= 0 && p.WinchYankT <= 0) { winchDrop(p, 1); return; }   // review N-1: a running yank finishes inside the latch (a late third pulse ends B 0)
            if (p.WinchOn == 1 && p.WinchYankT <= 0 && !p.WinchQueued && !onLedge(t) && Dist2(p.X, p.Z, t.X, t.Z) <= (Move.WinchStandoff + 0.05f) * (Move.WinchStandoff + 0.05f)) winchDrop(p, 5);   // GDD-D170 (3): home, the drum locks (GF-1 build: never while a sniper is still on its ledge)
            else if (p.WinchOn != 1 && p.WinchYankT <= 0 && p.ShoveT <= 0 && !p.WinchQueued && Dist2(p.X, p.Z, p.WinchAx, p.WinchAz) <= (mechStop(t) + 0.05f) * (mechStop(t) + 0.05f)) winchDrop(p, 5);   // GDD-D170 (7): the mech is home at its wall or enemy
        }

        // One reel pulse: WinchPulseDist m at WinchPulseSpeed m/s, in whole ticks. A light enemy is knocked toward the mech, stopping at
        // WinchStandoff (KStruct 0: it never damages a wall, EX-7); the mech is shoved toward the wall or the heavy enemy, horizontal only,
        // stopping R + MechRadius + 1 short. A pulse with nowhere to go does nothing and spends nothing.
        bool winchPulse(Mech p, Enemy t)
        {
            float dist, ux, uz;
            if (p.WinchOn == 1)
            {
                float ex = p.X - t.X, ez = p.Z - t.Z, hd = (float)Math.Sqrt(ex * ex + ez * ez);
                if (hd < 1e-3f) return false;
                float stop = Move.WinchStandoff;
                if (onLedge(t))
                {   // GF-1 (build): a sniper on its perch stops 7 m away in 3D, not on the flat, so a pull from the street carries it off the roof
                    float dy = t.Y - p.Y;
                    stop = Math.Max((float)Math.Sqrt(Math.Max(0f, Move.WinchStandoff * Move.WinchStandoff - dy * dy)), t.R + Move.MechRadius + 1f);
                }
                ux = ex / hd; uz = ez / hd;
                bool last = p.WinchNo == HlTune.WinchPulses - 1;
                dist = last ? hd - stop : Math.Min(Move.WinchPulseDist, hd - stop);   // GDD-D170 (1): the third pulse reels home
                if (onLedge(t))
                {   // GF-1 (build): a pull on a sniper still on its roof always carries it toward the edge: at least to clear its perch (all the way on the third)
                    float clear = ledgeClear(t, ux, uz) + t.R + 0.5f;
                    dist = Math.Max(dist, last ? clear : Math.Min(Move.WinchPulseDist, clear));
                }
            }
            else
            {
                float ex = p.WinchAx - p.X, ez = p.WinchAz - p.Z, l = (float)Math.Sqrt(ex * ex + ez * ez);
                if (l < 1e-3f) return false;
                float room = l - mechStop(t);
                dist = p.WinchNo == HlTune.WinchPulses - 1 ? room : Math.Min(Move.WinchPulseDist, room); ux = ex / l; uz = ez / l;   // GDD-D170 (7): the third pulse reels the mech home (a Miss latch's one pulse pulls 8 m)
            }
            if (dist <= 0.05f) return false;
            int n = Math.Max(1, (int)Math.Round(dist / Move.WinchPulseSpeed * FixedClock.Hz));
            float time = n * FixedClock.Dt, v = dist / time, left = time - 0.5f * FixedClock.Dt;   // exactly n ticks of motion
            if (p.WinchOn == 1) { t.KnockT = left; t.KVx = ux * v; t.KVz = uz * v; t.KStruct = 0; t.KnockBy = p.Idx; if (t.Kind == EnemyKind.Sniper) t.YankBy = p.Idx + 1; }   // GDD-D170 (4): a yank off a perch is this pilot's fall
            else { p.ShoveT = left; p.ShoveX = ux * v; p.ShoveZ = uz * v; p.SlamDmg = 0; p.SlamBy = 0; }   // EX-4: never a spear slam on its own pilot
            p.WinchYankT = left; p.WinchLeft--; p.WinchNo++;
            Emit(HlEv.WinchReel, p.Idx, p.WinchOn == 1 ? 1 : p.WinchOn == 2 ? 2 : 3, p.WinchAx, p.WinchAy, p.WinchAz, p.WinchLeft, Grade.None, dist, time, 0);
            return true;
        }

        // The cable lets go (B: 0 spent, 1 timeout, 2 target gone, 3 overheat or snap, 4 death, revive or teleport, 5 home: GDD-D170 (3)). RMB is swallowed for
        // WinchGrace, or as long as a Miss launch's retract still runs (GF-4). A light target's running yank finishes; a mech pull's stops (N-1).
        internal void winchDrop(Mech p, int why)
        {
            if (p.WinchOn == 0) return;
            if (p.WinchOn == 1)
            {   // GF-6 (build): a reeled target keeps none of the yank's speed once the cable lets go (a yank still running finishes)
                var t = winchTarget(p);
                if (t != null && t.Alive) { t.Vx = t.Vz = 0; if (t.KnockT <= 0) { t.KVx = t.KVz = 0; } }
                if (t != null && t.Alive && p.WinchYankT > 0 && t.KnockT > 0 && t.KnockBy == p.Idx) t.Stag = Math.Max(0, t.Stag - t.KnockT);   // K-2: a yank cut short (B 3, B 4) counts its rest against the stun now (approximate under a Cryo slow)
            }
            else if (p.WinchYankT > 0) { p.ShoveT = 0; p.ShoveX = p.ShoveZ = 0; p.Vx = p.Vz = 0; }   // review N-1: a mech pull cut short (overheat, snap, death, target gone) stops the push with it
            Emit(HlEv.WinchRelease, p.Idx, why, p.WinchAx, p.WinchAy, p.WinchAz);
            p.WinchOn = 0; p.WinchId = 0; p.WinchLeft = 0; p.WinchNo = 0; p.WinchT = 0; p.WinchYankT = 0; p.WinchQueued = false; p.WinchHeld = false;
            p.WinchAx = p.WinchAy = p.WinchAz = 0; p.WinchCx = p.WinchCy = p.WinchCz = 0;
            p.WinchGrace = why == 4 ? 0 : Math.Max(HlTune.WinchGrace, p.Retract);
        }

        // ---- the shoulder's Q

        void deny(Mech p, int why, float left) => Emit(HlEv.AbilityDenied, p.Idx, why, p.X, p.Y, p.Z, left);

        void castActive(Mech p)
        {
            var st = p.Stats;
            if (st.Active == ActiveKind.FlashVent)
            {
                if (p.AbilCd > 0) { deny(p, 0, p.AbilCd); return; }   // the vent works in a lockout: that is its job
                ventDump(p);
                return;
            }
            // siege mortar
            if (p.Over > 0) { deny(p, 1, p.Over); return; }
            if (p.AbilCd > 0) { deny(p, 0, p.AbilCd); return; }
            float dx = p.AimX - p.X, dz = p.AimZ - p.Z, d = (float)Math.Sqrt(dx * dx + dz * dz);
            if (d < Move.MortarMin) { deny(p, 2, 0); return; }   // too close: nothing fires, the cooldown does not start
            float k = d > Move.MortarMax ? Move.MortarMax / d : 1f;
            float tx = p.X + dx * k, tz = p.Z + dz * k, ty = k < 1f ? FloorAt(tx, tz, 0.3f, p.Y + 20f) : p.AimY;
            float px = p.X, py = p.Y + Move.MechHeight, pz = p.Z;
            for (int i = 0; i < 2; i++)
            {
                float t = Move.MortarFlight + i * Move.MortarGap;
                Shells.Add(new Shell { X = tx, Y = ty, Z = tz, T = t, By = p.Idx, Idx = i });
                Emit(HlEv.MortarLaunch, p.Idx, i, px, py, pz, t, Grade.None, tx, ty, tz);
            }
            addHeat(p, Move.MortarHeat);
            p.AbilCd = Move.MortarCd / Math.Max(0.1f, st.DmgMul);
        }

        void ventDump(Mech p)
        {
            bool locked = p.Over > 0;
            p.Heat = 0; p.Over = 0;
            if (locked) Emit(HlEv.Cooled, p.Idx);
            float r2 = Move.VentRadius * Move.VentRadius, dmg = Move.VentDmg * p.Stats.DmgMul * p.Stats.ActiveUp;
            float cy = p.Y + Move.MechHeight * 0.5f;
            shakeTicks(p, 0, Grade.None);   // the vent throws the ticks off (and the burst below then catches them)
            foreach (var e in Enemies)
            {
                if (!e.Alive || e.Dropping) continue;
                float dx = e.X - p.X, dy = e.CentreY - cy, dz = e.Z - p.Z;
                if (dx * dx + dy * dy + dz * dz > r2) continue;
                e.SlowT = Move.VentTime;
                hitEnemy(e, dmg, p.Idx, HitKind.Impact, Grade.None);
            }
            Emit(HlEv.VentDump, p.Idx, locked ? 1 : 0, p.X, p.Y, p.Z, Move.VentRadius);
            p.AbilCd = Move.VentCd;
        }

        // Shells in flight: each lands when its timer runs out. 30 damage at the centre falling to 15 at the edge of the
        // splash (x power x Mk), then the 3x3x3 hole: MortarStruct into every chunk the offsets reach.
        void updateShells(float dt)
        {
            for (int i = 0; i < Shells.Count;)
            {
                var s = Shells[i]; s.T -= dt;
                if (s.T > 0) { Shells[i] = s; i++; continue; }
                Shells.RemoveAt(i);
                shellImpact(s);
            }
        }

        void shellImpact(Shell s)
        {
            var by = s.By >= 0 && s.By < Mechs.Count ? Mechs[s.By] : null;
            float mul = by != null ? by.Stats.DmgMul * by.Stats.ActiveUp : 1f, r = Move.MortarSplash;
            Emit(HlEv.MortarImpact, s.By, s.Idx, s.X, s.Y, s.Z, r);
            camBlast(s.By, s.X, s.Y, s.Z, r);   // GDD-D166: any weapon breaks a camera, the mortar's splash too
            propBlast(s.By, s.X, s.Y, s.Z, r);  // GDD-D135: any weapon tears a board, the mortar's splash too (protocol 43)
            hasSrc = true; srcX = s.X; srcZ = s.Z;   // a Bulwark's shield reads a blast from where it lands, not from the mech
            foreach (var e in Enemies)
            {
                if (!e.Alive || e.Dropping) continue;
                float dx = e.X - s.X, dy = e.CentreY - s.Y, dz = e.Z - s.Z, d = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
                if (d > r + e.R * 0.5f) continue;
                float k = Math.Min(1f, d / r);
                hitEnemy(e, (Move.MortarCentre + (Move.MortarEdge - Move.MortarCentre) * k) * mul, s.By, HitKind.Impact, Grade.None);
            }
            hasSrc = false;
            int cx0 = (int)Math.Floor(s.X), cy0 = (int)Math.Floor(s.Y - 0.05f), cz0 = (int)Math.Floor(s.Z);
            var done = blastDone; done.Clear();
            for (int k = 0; k < BlastOffsets.Length; k += 3)
            {
                int cx = cx0 + BlastOffsets[k], cy = cy0 + BlastOffsets[k + 1], cz = cz0 + BlastOffsets[k + 2];
                var c = District.ChunkAtCell(cx, cy, cz);
                if (c == null || c.Kind == ChunkKind.Ground || !done.Add(c.Id)) continue;
                District.Damage(cx, cy, cz, Move.MortarStruct, s.By);
            }
        }

        // ---- Nanite core: after NaniteDelay seconds without damage, NaniteRate armour a second. The wear stays what the damage made.

        void updateNanite(Mech p, float dt)
        {
            p.UnhitT += dt;
            if (p.UnhitT < Move.NaniteDelay) return;
            if (p.Armor >= p.MaxArmor)
            {
                if (p.NaniteAcc > 0) { Emit(HlEv.NaniteRepair, p.Idx, 0, p.X, p.Y, p.Z, p.NaniteAcc); p.NaniteAcc = 0; }
                return;
            }
            float heal = Math.Min(Move.NaniteRate * dt, p.MaxArmor - p.Armor);
            bool first = p.UnhitT - dt < Move.NaniteDelay;
            p.Armor += heal; p.NaniteAcc += heal;
            if (first || p.NaniteAcc >= Move.NaniteRate * HlTune.NaniteCue)
            {
                Emit(HlEv.NaniteRepair, p.Idx, first ? 1 : 0, p.X, p.Y, p.Z, p.NaniteAcc); p.NaniteAcc = 0;
            }
        }

        // ---- the Elite's salvage crate (GDD-D88): the first Elite (or the boss in an Elite's slot) carries it from its spawn, if any living pilot lacks
        // an item. Where it falls, the nearest living mech that lacks an item and is within PodTake takes it, and the item is picked then, for
        // that pilot, from SalvageRules.Pick (its own stream: raid seed, pilot, and 1: one roll a pilot a raid, GDD-D166; the raid's Rng is never drawn). The item reaches
        // the save when the pilot extracts (CampaignExtensions.Advance); a death loses it with the scrap. Untouched at extract: CrateLost.

        bool crateWanted()
        {
            // GDD-D166 (EX-8, review R9): the pilots who can still take an item, less the crates already on the street and a living carrier's
            int want = 0;
            foreach (var q in Mechs) if (!q.Dead && q.CrateItem == 0 && SalvageRules.HasItems(q.Loadout.CratePool)) want++;
            if (want == 0) return false;
            int owed = Crates.Count;
            if (CarrierId > 0) foreach (var e in Enemies) if (e.Id == CarrierId && e.Alive) { owed++; break; }
            return want > owed;
            return false;
        }

        void dropCrate(Enemy b)
        {
            if (b.Id != CarrierId || CarrierId <= 0) return;
            CarrierId = -1;
            if (!crateWanted()) return;
            var c = new Crate { Id = ++CrateIds, X = b.X, Y = b.Y, Z = b.Z };
            Crates.Add(c);
            Emit(HlEv.CrateDropped, c.Id, 0, c.X, c.Y, c.Z);
        }

        void updateCrates(float dt)
        {
            for (int i = Crates.Count - 1; i >= 0; i--)
            {
                var c = Crates[i]; Mech taker = null; float best = HlTune.PodTake * HlTune.PodTake;
                foreach (var q in Mechs)
                {
                    if (q.Dead || q.CrateItem != 0 || !SalvageRules.HasItems(q.Loadout.CratePool) || Math.Abs(q.Y - c.Y) > 6) continue;   // a pilot with every item cannot take it; GDD-D166: nor one already carrying a crate item
                    float d = Dist2(q.X, q.Z, c.X, c.Z);
                    if (d <= best) { best = d; taker = q; }
                }
                if (taker == null) continue;
                int item = SalvageRules.Pick(taker.Loadout.CratePool, Seed, taker.Idx, 1);   // GDD-D166 (build audit EX-5): one roll a pilot a raid, whichever crate it opens (was c.Id: two crates were two rolls)
                Crates.RemoveAt(i);
                if (item == SalvageRules.NoItem) continue;
                taker.CrateItem = item;
                Emit(HlEv.CratePicked, taker.Idx, item, c.X, c.Y, c.Z);
                Emit(HlEv.CrateOpened, taker.Idx, item, c.X, c.Y, c.Z);
            }
        }
    }
}
