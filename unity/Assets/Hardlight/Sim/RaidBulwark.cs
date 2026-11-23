using System;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    // The Bulwark (GDD-D40, GDD-D66): a slow walker behind a riot shield that faces its heading. The shield blocks everything that
    // arrives within ShieldHalfAngle of its front: the minigun, shotgun, rail, plasma, a heavy that is not Perfect, and blasts
    // that land in front of it. It is slow to turn, so a second mech or a strafing one gets behind it. A Perfect heavy breaks the
    // shield for ShieldBreak seconds from any side (the hit's damage goes through from the front), and so does a collapse landing on it.
    // At BashRange it tells for BashTell, then bashes: damage, a shove, and a blow into whatever chunk is in front of it.
    public sealed partial class Raid
    {
        // Where the last blast or hit that is not a mech's shot came from, for the shield (set around a splash, cleared after).
        bool hasSrc; float srcX, srcZ;

        // True when the shield stops this hit (no damage, no stagger). May break the shield as a side effect.
        bool shieldStops(Enemy e, int by, HitKind kind, Grade grade)
        {
            if (e.Shield > 0) return false;                                   // already broken
            if (slagHit) return false;                                        // a slag pool burns through and leaves the shield up (EX-4, RaidHazards)
            bool perfect = kind == HitKind.Heavy && grade == Grade.Perfect;
            if (kind == HitKind.Collapse) { breakShield(e); return false; }   // debris landing on it breaks it; the damage goes through
            if (!hitSource(by, out float sx, out float sz)) return false;      // no known direction (a stray): not blocked
            if (perfect) { breakShield(e); return false; }
            if (!InFront(e, sx, sz)) return false;
            Emit(HlEv.ShieldBlock, e.Id, by, e.X, e.CentreY, e.Z);
            return true;
        }

        // True when the hit came from behind the Bulwark: outside its front half-plane. Where it came from is read as shieldStops reads it.
        bool hitFromBehind(Enemy e, int by)
        {
            if (slagHit) return false;                                        // a pool has no side: its 25 a second is exact (RaidHazards)
            if (!hitSource(by, out float sx, out float sz)) return false;
            float dx = sx - e.X, dz = sz - e.Z;
            return dx * DetMath.Sin(e.Head) + dz * DetMath.Cos(e.Head) < 0f;
        }

        void breakShield(Enemy e)
        {
            if (e.Shield > 0) return;
            e.Shield = HlRoster.ShieldBreak;
            Emit(HlEv.ShieldBreak, e.Id, 0, e.X, e.CentreY, e.Z, HlRoster.ShieldBreak);
        }

        // Where a hit came from: the blast's source while a splash is resolved, else the shooting mech. False when unknown.
        bool hitSource(int by, out float sx, out float sz)
        {
            if (hasSrc) { sx = srcX; sz = srcZ; return true; }
            if (by >= 0 && by < Mechs.Count) { sx = Mechs[by].X; sz = Mechs[by].Z; return true; }
            sx = sz = 0; return false;
        }

        // True when (x, z) lies inside the shield's arc in front of the enemy's heading.
        public static bool InFront(Enemy e, float x, float z) => InArc(e, x, z, HlRoster.ShieldHalfAngle);

        // True when (x, z) lies within halfDeg degrees either side of the enemy's heading (the Bulwark's shield, the Juggernaut's block).
        public static bool InArc(Enemy e, float x, float z, float halfDeg)
        {
            float dx = x - e.X, dz = z - e.Z, l = (float)Math.Sqrt(dx * dx + dz * dz);
            if (l < 1e-3f) return true;
            return (dx * DetMath.Sin(e.Head) + dz * DetMath.Cos(e.Head)) / l >= DetMath.Cos(halfDeg * (DetMath.Pi / 180f));
        }

        void bulwarkAI(Enemy b, float dt)
        {
            b.Cd -= dt;
            if (b.Marked && b.Shield <= 0 && (b.Idle += dt) >= HlRoster.BulwarkCrackEvery) { b.Idle = 0; breakShield(b); }   // QA-1
            if (b.Shield > 0 && (b.Shield -= dt) <= 0) { b.Shield = 0; Emit(HlEv.ShieldUp, b.Id, 0, b.X, b.CentreY, b.Z); }
            if (b.State == EState.Tell)
            {
                b.Head = AngTo(b.Head, DetMath.Atan2(b.Cx, b.Cz), HlRoster.BulwarkTellTurn, dt);   // mid-charge it barely turns
                Fall(b, dt);
                if ((b.T -= dt) <= 0) { bash(b); b.State = EState.Recover; b.T = HlRoster.BashRecover; b.Cd = HlRoster.BashCooldown; }
                return;
            }
            if (b.State == EState.Recover)                                       // after the blow it keeps coming: it walks at the nearest mech while it recovers
            {
                var q = nearestPlayer(b.X, b.Z);
                if (q != null) walk(b, dt, q.X - b.X, q.Z - b.Z, true); else Fall(b, dt);
                if ((b.T -= dt) <= 0) b.State = EState.Hunt;
                return;
            }
            float gx, gz;
            var p = huntTarget(b);
            if (DecoyFor(b.X, b.Z, out var dec))                                // a Decoy: it walks at the hologram and does not bash
            {
                float lx = dec.X - b.X, lz = dec.Z - b.Z;
                if ((float)Math.Sqrt(lx * lx + lz * lz) <= HlTune.DecoyStop) { b.Vx *= .8f; b.Vz *= .8f; walk(b, dt, 0, 0, false); return; }
                gx = dec.X; gz = dec.Z;
            }
            else
            {
                if (p == null) { Fall(b, dt); return; }
                float dx = p.X - b.X, dz = p.Z - b.Z, dist = (float)Math.Sqrt(dx * dx + dz * dz);
                bool sees = dist < Move.DroneSight && Math.Abs(p.Y - b.Y) < 4 && Los(b.X, b.Y + b.H * .6f, b.Z, p.X, p.Y + Move.ChestY, p.Z);
                float off = Math.Abs(DetMath.Atan2(DetMath.Sin(DetMath.Atan2(dx, dz) - b.Head), DetMath.Cos(DetMath.Atan2(dx, dz) - b.Head)));
                if (sees && dist < HlRoster.BashRange && b.Cd <= 0 && off < 0.6f)
                {
                    b.State = EState.Tell; b.T = HlRoster.BashTell; b.Cx = dx / dist; b.Cz = dz / dist;
                    Emit(HlEv.BulwarkTell, b.Id, 0, b.X, b.Y, b.Z);
                    return;
                }
                gx = p.X; gz = p.Z;
                if (!sees || dist > 12)
                {
                    int nx = NextNode(b);
                    if (nx >= 0) { gx = Nav.NX[nx]; gz = Nav.NZ[nx]; }
                }
            }
            walk(b, dt, gx - b.X, gz - b.Z, true);
        }

        // Turn toward (mx, mz) at its slow rate and walk forward in proportion to how well it faces it.
        void walk(Enemy b, float dt, float mx, float mz, bool move)
        {
            float ml = (float)Math.Sqrt(mx * mx + mz * mz);
            if (move && ml > .05f)
            {
                float th = DetMath.Atan2(mx, mz);
                b.Head = AngTo(b.Head, th, HlRoster.BulwarkTurn, dt);
                float err = Math.Abs(DetMath.Atan2(DetMath.Sin(th - b.Head), DetMath.Cos(th - b.Head)));
                float fw = err < 1.8f ? Math.Max(HlRoster.BulwarkKeepWalk, DetMath.Cos(err)) : 0f;   // it never stops pressing forward while it turns
                b.Vx = DetMath.Sin(b.Head) * HlRoster.BulwarkSpeed * fw; b.Vz = DetMath.Cos(b.Head) * HlRoster.BulwarkSpeed * fw;
            }
            else { b.Vx *= .8f; b.Vz *= .8f; }
            bool g = true;
            MoveBody(ref b.X, ref b.Y, ref b.Z, ref b.Vy, ref g, b.Vx * dt, b.Vz * dt, b.R, b.H, Move.Gravity, dt);
        }

        // The bash: a blow in the shield's arc. A mech inside BashHitR and the arc takes the damage and a shove; the chunk in front takes BashStruct.
        void bash(Enemy b)
        {
            float fx = DetMath.Sin(b.Head), fz = DetMath.Cos(b.Head);
            bool hit = false;
            foreach (var q in Mechs)
            {
                if (q.Dead || Math.Abs(q.Y - b.Y) > 4) continue;
                float dx = q.X - b.X, dz = q.Z - b.Z, d = (float)Math.Sqrt(dx * dx + dz * dz);
                if (d > HlRoster.BashHitR || !InFront(b, q.X, q.Z)) continue;
                hitMech(q, HlRoster.BashDmg * b.DmgMul, 1, q.X, q.Y + Move.ChestY, q.Z); hit = true;
                if (!q.Stats.Immune) { q.ShoveT = 0.3f; q.ShoveX = fx * HlRoster.BashShove / 0.3f; q.ShoveZ = fz * HlRoster.BashShove / 0.3f; }
            }
            if (Truck != null) bashTruck(b);
            Emit(HlEv.BulwarkBash, b.Id, hit ? 1 : 0, b.X + fx * b.R, b.Y + b.H * 0.4f, b.Z + fz * b.R);
            // the blow into the world: low and high, so a pillar in front of it takes it
            for (int k = 0; k < 2; k++)
                if (District.Ray(b.X, b.Y + (k == 0 ? 1.5f : b.H * 0.6f), b.Z, fx, 0, fz, b.R + 3.5f, out int hx, out int hy, out int hz, out _))
                { District.Damage(hx, hy, hz, HlRoster.BashStruct, -1); break; }
        }
    }
}
