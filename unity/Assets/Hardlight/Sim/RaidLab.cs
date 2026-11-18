using System;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    /// <summary>What the Lab's pilot asks a possessed enemy to do this tick (TDD-D47, Lab redesign L3): a move direction on the floor
    /// plan (length up to 1), the aim point, the primary attack (Fire, LMB) and the second move where the kind has one (Alt, RMB).</summary>
    public struct PuppetInput
    {
        public float Mx, Mz, Ax, Ay, Az;
        public bool Fire, Alt;
    }

    // Lab-only hooks (TDD-D47, Hardlight Lab redesign L2 and L3). Only the Lab assembly calls them, between ticks; like SpawnAt, a raid that used
    // them is not replayable from its InputLog. Nothing here is hashed, logged or sent: with Puppet 0 a raid runs and hashes as before.
    public sealed partial class Raid
    {
        /// <summary>Drops a Warden in at x, z exactly as wave 5's drop does (the same drop-in, then wardenBody); it lands on the highest
        /// floor under x, z and its legs, platforms and riders come at touch-down (landWarden). Not the charge's boss: Extract never waits on it.</summary>
        public Enemy SpawnWardenAt(float x, float z)
        {
            var w = dropIn(EnemyKind.Boss, false, x, z, FloorAt(x, z, HlWarden.HitR, District.Grid.H));
            wardenBody(w);
            return w;
        }

        // ---- the puppet (L3): one enemy the Lab drives instead of its AI. It is still knocked, shut off, staggered, dropped and carried
        // like any enemy (updateBot runs all of that before the hook); only the hunt is the pilot's. Each kind moves at its own speed and
        // attacks with its own tell, cooldown and damage.

        /// <summary>The possessed enemy's id; 0 none. Set through Possess and Release.</summary>
        public int Puppet { get; private set; }
        /// <summary>The pilot's input for the next tick (the Lab sets it every frame).</summary>
        public PuppetInput PuppetIn;

        /// <summary>True for an enemy the Lab can drive: alive, not a Warden (its tick runs before the hook) and not a Warden's part.</summary>
        public static bool CanPossess(Enemy e) => e != null && e.Alive && e.Kind != EnemyKind.Part && e.W == null;

        /// <summary>Hands enemy `id` to the pilot. False (and nothing changes) when there is no such enemy or it cannot be possessed.</summary>
        public bool Possess(int id)
        {
            Enemy e = null; foreach (var x in Enemies) if (x.Id == id) { e = x; break; }
            if (!CanPossess(e)) return false;
            Puppet = id; PuppetIn = default;
            PuppetIn.Ax = e.X + DetMath.Sin(e.Head) * 20f; PuppetIn.Ay = e.CentreY; PuppetIn.Az = e.Z + DetMath.Cos(e.Head) * 20f;
            return true;
        }

        /// <summary>The puppet goes back to its own AI from the state it is in (a charge it started runs out as usual).</summary>
        public void Release() { Puppet = 0; PuppetIn = default; }

        /// <summary>The puppet's body, or null when there is none or it has died.</summary>
        public Enemy PuppetBody()
        {
            if (Puppet == 0) return null;
            foreach (var e in Enemies) if (e.Id == Puppet) return e.Alive ? e : null;
            return null;
        }

        // The pilot's tick, in place of the kind switch in updateBot.
        void puppetTick(Enemy b, float dt)
        {
            var i = PuppetIn;
            switch (b.Kind)
            {
                case EnemyKind.Drone: puppetDrone(b, dt, i); break;
                case EnemyKind.Sniper: puppetSniper(b, dt, i); break;
                case EnemyKind.Tick: puppetTickDrone(b, dt, i); break;
                case EnemyKind.Bulwark: puppetBulwark(b, dt, i); break;
                case EnemyKind.Boss: puppetBoss(b, dt, i); break;
                default: puppetWalker(b, dt, i); break;
            }
        }

        // The pilot's move, cut to length 1.
        static void puppetMove(in PuppetInput i, out float mx, out float mz)
        {
            mx = i.Mx; mz = i.Mz; float l = (float)Math.Sqrt(mx * mx + mz * mz);
            if (l > 1f) { mx /= l; mz /= l; }
        }

        float aimYaw(Enemy b, in PuppetInput i) => DetMath.Atan2(i.Ax - b.X, i.Az - b.Z);

        // A ground body walks the pilot's way at `speed` (through MoveBody: walls, steps, gravity) and turns toward the aim at `turn` rad/s.
        int puppetWalk(Enemy b, float dt, in PuppetInput i, float speed, float turn)
        {
            puppetMove(i, out float mx, out float mz);
            b.Head = AngTo(b.Head, aimYaw(b, i), turn, dt);
            b.Vx = mx * speed; b.Vz = mz * speed;
            bool g = true;
            return MoveBody(ref b.X, ref b.Y, ref b.Z, ref b.Vy, ref g, b.Vx * dt, b.Vz * dt, b.R, b.H, Move.Gravity, dt);
        }

        // The living mech nearest the aim point within `r` of it, else null.
        Mech mechAtAim(in PuppetInput i, float r)
        {
            Mech best = null; float bd = r * r;
            foreach (var q in Mechs) { if (q.Dead) continue; float d2 = Dist2(q.X, q.Z, i.Ax, i.Az); if (d2 < bd) { bd = d2; best = q; } }
            return best;
        }

        // Riot drone: flies at hover height over the floor under it; LMB winds up (DroneTell) and fires an orb at the aim point, or at the chest of a
        // mech within 12 m of it. The orb, its speed, damage and the cooldown are the drone's own.
        void puppetDrone(Enemy b, float dt, in PuppetInput i)
        {
            puppetMove(i, out float mx, out float mz);
            b.Head = AngTo(b.Head, aimYaw(b, i), 4f, dt);
            b.Cd -= dt * (b.Overclocked ? Rules.EnemyOverclockMul : 1f);
            if (b.Wind <= 0 && i.Fire && b.Cd <= 0) { b.Wind = HlTune.DroneWindUp; Emit(HlEv.DroneTell, b.Id, 0, b.X, b.Y, b.Z, HlTune.DroneWindUp); }
            if (b.Wind > 0 && (b.Wind -= dt) <= 0)
            {
                b.Wind = 0; b.Cd = Move.DroneFireEvery;
                float ox = b.X + DetMath.Sin(b.Head) * 1.5f, oz = b.Z + DetMath.Cos(b.Head) * 1.5f, oy = b.Y - .4f;
                var p = mechAtAim(i, 12f);
                float tx = (p != null ? p.X : i.Ax) - ox, ty = (p != null ? p.Y + Move.ChestY : i.Ay) - oy, tz = (p != null ? p.Z : i.Az) - oz;
                float td = Math.Max(0.1f, (float)Math.Sqrt(tx * tx + ty * ty + tz * tz)), s = Move.DroneShotSpeed;
                Orbs.Add(new Orb { X = ox, Y = oy, Z = oz, Vx = tx / td * s, Vy = ty / td * s, Vz = tz / td * s, Life = HlTune.DroneShotLife, Dmg = Move.DroneShotDmg * b.DmgMul, From = b.Id });
                Emit(HlEv.EnemyShot, b.Id, 0, ox, oy, oz);
            }
            float want = b.Wind > 0 ? 0f : Move.DroneSpeed;                                 // winding up it holds still, as the AI's does
            b.Vx += (mx * want - b.Vx) * Math.Min(1, 4 * dt); b.Vz += (mz * want - b.Vz) * Math.Min(1, 4 * dt);
            float alt = FloorAt(b.X, b.Z, 1f, b.Y) + HlTune.DroneHover;
            if (District.Ray(b.X, b.Y, b.Z, 0, 1, 0, 12, out _, out int cy, out _, out _)) alt = Math.Min(alt, cy - 2f);
            float vy = Math.Max(-6, Math.Min(6, (alt - b.Y) * 2));
            float nxp = b.X + b.Vx * dt, nzp = b.Z + b.Vz * dt;
            if (!DroneSolid(nxp, b.Y, nzp, b.R)) { b.X = nxp; b.Z = nzp; }
            else if (!DroneSolid(nxp, b.Y, b.Z, b.R)) { b.X = nxp; b.Vz = 0; }
            else if (!DroneSolid(b.X, b.Y, nzp, b.R)) { b.Z = nzp; b.Vx = 0; }
            if (!DroneSolid(b.X, b.Y + vy * dt, b.Z, b.R)) b.Y += vy * dt;
        }

        // Police walker (and the Elite): walks at WalkerSpeed; LMB tells (WalkerTell), then rams along the aim (its tell, charge, damage, shove and
        // cooldown run through loaderAI's own states).
        void puppetWalker(Enemy b, float dt, in PuppetInput i)
        {
            if (b.State != EState.Hunt) { loaderAI(b, dt); return; }
            b.Cd -= dt;
            if (i.Fire && b.Cd <= 0 && aimDir(b, i, out float cx, out float cz))
            {
                b.State = EState.Tell; b.T = HlTune.WalkerTell; b.Cx = cx; b.Cz = cz; b.Vx = b.Vz = 0;
                Emit(HlEv.WalkerTell, b.Id, 0, b.X, b.Y, b.Z); Fall(b, dt); return;
            }
            puppetWalk(b, dt, i, Move.WalkerSpeed, 3f);
        }

        // The unit vector on the floor plan from the body to the aim point. False when the aim is on the body.
        static bool aimDir(Enemy b, in PuppetInput i, out float cx, out float cz)
        {
            float dx = i.Ax - b.X, dz = i.Az - b.Z, l = (float)Math.Sqrt(dx * dx + dz * dz);
            cx = cz = 0; if (l < 0.5f) return false;
            cx = dx / l; cz = dz / l; return true;
        }

        // Rooftop sniper: it does not walk. LMB: the red laser on the aim point (SniperTell), locked SniperLockAt before the shot, then fireSniper (its
        // damage, hit radius and wall check); RMB: a leap (crouch, then stepHop's legs over the roofs) to the floor under the aim point.
        void puppetSniper(Enemy b, float dt, in PuppetInput i)
        {
            if (b.State == EState.Jump) { stepHop(b, dt); return; }
            sniperBody(b, dt);
            if (b.FallFrom > 0 || b.Stag > 0) { b.Wind = 0; return; }
            float ex = b.X, ey = b.Y + b.H * 0.8f, ez = b.Z;
            b.Head = AngTo(b.Head, aimYaw(b, i), 6f, dt);
            b.Cd -= dt * (b.Overclocked ? Rules.EnemyOverclockMul : 1f);
            if (b.Wind <= 0)
            {
                if (i.Alt && puppetLeap(b, i)) return;
                if (i.Fire && b.Cd <= 0) { b.Wind = HlRoster.SniperWind; b.Ax = i.Ax; b.Ay = i.Ay; b.Az = i.Az; Emit(HlEv.SniperTell, b.Id, 0, ex, ey, ez, HlRoster.SniperWind); }
                return;
            }
            float was = b.Wind; b.Wind -= dt;
            if (b.Wind > HlRoster.SniperLockAt) { b.Ax = i.Ax; b.Ay = i.Ay; b.Az = i.Az; }                            // the laser follows the aim
            else if (was > HlRoster.SniperLockAt) Emit(HlEv.SniperLock, b.Id, 0, ex, ey, ez, 0, Grade.None, b.Ax, b.Ay, b.Az);
            if (b.Wind > 0) return;
            b.Wind = 0;
            b.Cd = LevelNo >= HlRoster.SniperHardFrom ? HlRoster.SniperEveryHard : HlRoster.SniperEvery;
            fireSniper(b, ex, ey, ez);
        }

        // The sniper's leap to where the pilot aims: a spot it has room to stand on, within its range. False when there is none.
        bool puppetLeap(Enemy b, in PuppetInput i)
        {
            float fx = i.Ax, fz = i.Az;
            if (Dist2(fx, fz, b.X, b.Z) > HlRoster.SniperRangeHi * HlRoster.SniperRangeHi || Dist2(fx, fz, b.X, b.Z) < 4f) return false;
            float top = FloorAt(fx, fz, HlRoster.SniperRadius, i.Ay + 1.5f);
            if (Blocked(fx, fz, top, HlRoster.SniperRadius, HlRoster.SniperHeight)) return false;
            var c = District.ChunkAtCell((int)Math.Floor(fx), (int)Math.Floor(top - 0.5f), (int)Math.Floor(fz));
            b.State = EState.Jump; b.Wind = 0; b.Vy = 0; b.FallFrom = 0; b.T = 0; b.Perch = c != null ? c.Id : -1;
            b.FinX = fx; b.FinY = top; b.FinZ = fz; b.Crouch = HlRoster.SniperCrouch;
            Emit(HlEv.SniperCrouch, b.Id, 0, b.X, b.Y, b.Z, HlRoster.SniperCrouch, Grade.None, fx, top, fz);
            return true;
        }

        // Tick drone: runs at TickSpeed and climbs a wall it runs into (GDD-D104's grabWall and climbStep); LMB latches onto a mech within
        // TickLatchRange (its heat, fuse and blast then run in latchedStep as for any tick).
        void puppetTickDrone(Enemy b, float dt, in PuppetInput i)
        {
            if (b.Latch >= 0) { latchedStep(b, dt); return; }
            puppetMove(i, out float mx, out float mz);
            float ml = (float)Math.Sqrt(mx * mx + mz * mz);
            if (i.Fire)
                foreach (var q in Mechs)
                    if (!q.Dead && Dist2(q.X, q.Z, b.X, b.Z) < HlRoster.TickLatchRange * HlRoster.TickLatchRange && Math.Abs(q.Y + Move.ChestY - b.Y) < 6) { latch(b, q); return; }
            if (b.Climbing) { climbStep(b, mx, mz, dt); return; }
            float ox = b.X, oy = b.Y, oz = b.Z;
            bool stood = oy - FloorAt(ox, oz, b.R, oy) < 0.05f;
            int blk = puppetWalk(b, dt, i, HlRoster.TickSpeed, 14f);
            if (stood && blk != 0 && ml > 0.2f) grabWall(b, blk, mx, mz, ml);
        }

        // Bulwark: walks at BulwarkSpeed and turns its shield to the aim at its own slow BulwarkTurn; LMB tells (BulwarkTell) and bashes (bulwarkAI's
        // Tell state: BashTell, then bash). The shield's break timer runs as in bulwarkAI.
        void puppetBulwark(Enemy b, float dt, in PuppetInput i)
        {
            if (b.State == EState.Tell) { bulwarkAI(b, dt); return; }
            b.Cd -= dt;
            if (b.Shield > 0 && (b.Shield -= dt) <= 0) { b.Shield = 0; Emit(HlEv.ShieldUp, b.Id, 0, b.X, b.CentreY, b.Z); }
            if (b.State == EState.Recover && (b.T -= dt) <= 0) b.State = EState.Hunt;
            if (b.State == EState.Hunt && i.Fire && b.Cd <= 0 && aimDir(b, i, out float cx, out float cz))
            {
                b.State = EState.Tell; b.T = HlRoster.BashTell; b.Cx = cx; b.Cz = cz;
                Emit(HlEv.BulwarkTell, b.Id, 0, b.X, b.Y, b.Z); Fall(b, dt); return;
            }
            puppetWalk(b, dt, i, HlRoster.BulwarkSpeed, HlRoster.BulwarkTurn);
        }

        // Juggernaut: walks at BossSpeed; LMB tells and charges along the aim (bossAI's Tell, Charge and Recover: its plow, damage and shove);
        // RMB rears up for the ground smash SmashAhead toward the aim (SmashTell, the lock, then doSmash: damage, chunks, the quake ring, the core).
        void puppetBoss(Enemy b, float dt, in PuppetInput i)
        {
            if (b.State == EState.Smash)
            {
                b.Vx = 0; b.Vz = 0; Fall(b, dt);
                float was = b.T;
                if (b.T > HlRoster.SmashLock) puppetSmashAim(b, i);
                b.Head = AngTo(b.Head, DetMath.Atan2(b.Ax - b.X, b.Az - b.Z), 6f, dt);
                b.T -= dt;
                if (was > HlRoster.SmashLock && b.T <= HlRoster.SmashLock) Emit(HlEv.SmashTell, b.Id, -2, b.Ax, b.Ay, b.Az, b.T);
                if (b.T <= 0) doSmash(b);
                return;
            }
            if (b.State != EState.Hunt) { bossAI(b, dt); return; }   // Tell, Charge, Recover (and a block, a slam or a grab it was in)
            b.Cd -= dt; b.SmashCd -= dt;
            if (i.Alt && b.SmashCd <= 0)
            {
                b.State = EState.Smash; b.T = HlRoster.SmashTell; b.Vx = 0; b.Vz = 0;
                puppetSmashAim(b, i);
                Emit(HlEv.SmashTell, b.Id, 0, b.Ax, b.Ay, b.Az, HlRoster.SmashTell);   // B: the target mech's index (0 in the Lab); the views start the tell on B >= 0
                return;
            }
            if (i.Fire && b.Cd <= 0 && aimDir(b, i, out float cx, out float cz))
            {
                b.State = EState.Tell; b.T = HlRoster.BossTell; b.Cx = cx; b.Cz = cz; b.Vx = b.Vz = 0;
                Emit(HlEv.WalkerTell, b.Id, 0, b.X, b.Y, b.Z);
                Emit(HlEv.BossTell, b.Id, 1, b.X, b.Y, b.Z, HlRoster.BossTell);
                Fall(b, dt); return;
            }
            puppetWalk(b, dt, i, HlRoster.BossSpeed, HlRoster.BossTurn);
        }

        void puppetSmashAim(Enemy b, in PuppetInput i)
        {
            if (!aimDir(b, i, out float cx, out float cz)) Forward(b.Head, out cx, out cz);
            b.Ax = b.X + cx * HlRoster.SmashAhead; b.Az = b.Z + cz * HlRoster.SmashAhead; b.Ay = b.Y;
        }
    }
}
