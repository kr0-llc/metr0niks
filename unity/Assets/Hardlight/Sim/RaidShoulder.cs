using System;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    // GDD-D147 (7), kr0 2026-11-20 (Review Desk): "If I'm next it for too long it should bash me and push me fast back." The Juggernaut's shoulder bash.
    // A closeness count climbs while any living mech stands within ShoulderNear of its centre (floor plan, within ShoulderRise of its height) and falls
    // ShoulderDrain times as fast otherwise; it is frozen while the weak points or the chest core are open (being close in an opening is the reward).
    // At ShoulderDwell, from its walk only (the next free moment: never mid charge, leap, smash, hurl, grab, call or block), it drops its shoulder for
    // ShoulderTell with a ShoulderR ring round its feet, then bashes every mech inside the ring: ShoulderDmg x the level's damage, and a push straight
    // out ShoulderPush m in ShoulderPushTime s (the ram pushes 11 m in 0.3 s). Siege treads (Immune) take the damage and stay. A stagger or a Blackout
    // cancels the tell. The cooldown (ShoulderCd, ShoulderCdRage enraged) runs from the tell, and the count starts again from 0. Live once it lands
    // (Dread): the Uplink Juggernaut and the wave-3 overpass one; the Warden never runs bossAI.
    // The tell is an overlay on the walk (State stays Hunt, ShoulderT > 0), so no new EState and no new Blackout or stagger case in Raid.cs.
    // Events: BossTell B 7 (the tell: X..Z its feet, V the tell seconds, X2 the ring radius; V 0 when a stagger or a Blackout cancelled it), then
    // BulwarkBash with A the boss (B 1 a mech was hit; X..Z its feet; V mechs hit; X2 the ring radius) and a MechHit B 7 for each mech hit.
    public sealed partial class Enemy
    {
        /// <summary>GDD-D147 (7): the closeness count (seconds), seconds to the next bash, seconds left of the shoulder drop's tell (0 none). Hashed when Dread.</summary>
        public float ShoulderN, ShoulderCd, ShoulderT;
    }

    public sealed partial class Raid
    {
        /// <summary>GDD-D147 view hook: the Juggernaut has dropped its shoulder (the bash's tell; its ring is HlRoster.ShoulderR round its feet).</summary>
        public static bool ShoulderTelling(Enemy e) => e.Kind == EnemyKind.Boss && e.W == null && e.ShoulderT > 0;

        // A living mech within the count's reach of the boss (floor plan ShoulderNear, height ShoulderRise).
        bool shoulderClose(Enemy b)
        {
            float r2 = HlRoster.ShoulderNear * HlRoster.ShoulderNear;
            foreach (var q in Mechs) if (!q.Dead && Math.Abs(q.Y - b.Y) < HlRoster.ShoulderRise && Dist2(q.X, q.Z, b.X, b.Z) < r2) return true;
            return false;
        }

        // Every bossAI tick once landed (Dread): the cooldown and the count. Frozen while an opening is up.
        void shoulderClock(Enemy b, float dt)
        {
            if (b.ShoulderCd > 0) b.ShoulderCd = Math.Max(0, b.ShoulderCd - dt);
            if (b.Weak > 0) return;
            if (shoulderClose(b)) b.ShoulderN = Math.Min(HlRoster.ShoulderDwell, b.ShoulderN + dt);
            else b.ShoulderN = Math.Max(0, b.ShoulderN - dt * HlRoster.ShoulderDrain);
        }

        // From the walk (State Hunt): the tell under way, or a new one. True when it handled the tick.
        bool shoulderStep(Enemy b, float dt, bool rage)
        {
            if (b.ShoulderT > 0)
            {
                b.Vx = 0; b.Vz = 0; Fall(b, dt);
                if ((b.ShoulderT -= dt) <= 0) { b.ShoulderT = 0; shoulderBash(b); }
                return true;
            }
            if (b.ShoulderN < HlRoster.ShoulderDwell || b.ShoulderCd > 0 || b.Weak > 0) return false;
            b.ShoulderT = HlRoster.ShoulderTell; b.ShoulderN = 0; b.ShoulderCd = rage ? HlRoster.ShoulderCdRage : HlRoster.ShoulderCd;
            b.Vx = 0; b.Vz = 0;
            Emit(HlEv.BossTell, b.Id, 7, b.X, b.Y, b.Z, HlRoster.ShoulderTell, Grade.None, HlRoster.ShoulderR);
            Fall(b, dt);
            return true;
        }

        // bossClock (every tick, staggered or shut off too): a stagger or a Blackout knocks the tell down.
        void shoulderCancel(Enemy b)
        {
            if (b.ShoulderT <= 0 || (b.Stag <= 0 && b.Off <= 0)) return;
            b.ShoulderT = 0;
            Emit(HlEv.BossTell, b.Id, 7, b.X, b.Y, b.Z, 0f, Grade.None, HlRoster.ShoulderR);
        }

        // The bash: every mech inside ShoulderR (and within ShoulderRise of its height) is hit and pushed straight out from its centre.
        void shoulderBash(Enemy b)
        {
            float r2 = HlRoster.ShoulderR * HlRoster.ShoulderR, dmg = HlRoster.ShoulderDmg * b.DmgMul, v = HlRoster.ShoulderPush / HlRoster.ShoulderPushTime;
            int hits = 0;
            foreach (var q in Mechs)
            {
                if (q.Dead || Math.Abs(q.Y - b.Y) >= HlRoster.ShoulderRise) continue;
                float dx = q.X - b.X, dz = q.Z - b.Z, d2 = dx * dx + dz * dz;
                if (d2 >= r2) continue;
                hits++;
                hitMech(q, dmg, 7, q.X, q.Y + Move.ChestY, q.Z);
                q.SlamDmg = 0; q.SlamBy = 0;     // review round 1 (9): the bash replaces a pending Elite spear shove, so no spear wall slam follows it
                if (q.Stats.Immune) continue;   // siege treads: the damage, no push
                float d = (float)Math.Sqrt(d2), ux, uz;
                if (d > 1e-3f) { ux = dx / d; uz = dz / d; } else { ux = DetMath.Sin(b.Head); uz = DetMath.Cos(b.Head); }
                q.ShoveT = HlRoster.ShoulderPushTime; q.ShoveX = ux * v; q.ShoveZ = uz * v;
            }
            Emit(HlEv.BulwarkBash, b.Id, hits > 0 ? 1 : 0, b.X, b.Y, b.Z, hits, Grade.None, HlRoster.ShoulderR);
        }

        void HashShoulder(ref StateHasher h, Enemy e)
        {
            if (e.Dread) { h.U(0x5B0D); h.F(e.ShoulderN); h.F(e.ShoulderCd); h.F(e.ShoulderT); }
        }
    }
}
