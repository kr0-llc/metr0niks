using System;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    /// <summary>GDD-D142: one Elite's kit state (Enemy.K; null on every other enemy and on every Elite when RulesProfile.EliteKit is off).
    /// Hashed with its enemy (Raid.HashEliteKit). No randomness: every timer and aim is fixed.</summary>
    public sealed class EliteKit
    {
        public float GunT, GunCd, ShotT, GunBar;          // seconds left in the burst; the vent; to the next bolt; the gun barred after a spear hit (review)
        public int Shots;                                 // bolts left in this burst
        public float SpearCd;                             // seconds to the next throw (SpearFirst + rank x SpearRankDelay after it lands)
        public float LockT, LockCd;                       // the riot lock's seconds up; seconds before the next may start (from the lock's end)
        public bool LockWant;                             // a hit left it at LockAt or less: it locks at its next chance (Hunt or Recover)
        public bool SurgeUsed; public float SurgeRe;      // the surge is spent; seconds until a Blackout-cancelled surge re-arms (review)
        public float AimX, AimY, AimZ; public bool Locked; public int Target = -1;   // the spear's aim point, locked for the last SpearLock; the mech it tracks
    }

    public sealed partial class Enemy
    {
        /// <summary>GDD-D142: the Riot Captain's kit (null: no kit).</summary>
        public EliteKit K;
        /// <summary>GDD-D142: locked or surging: takes less damage, no stagger, no knock-back.</summary>
        public bool Steadfast => K != null && (K.LockT > 0 || State == EState.Surge);
        /// <summary>GDD-D142 view hook: the riot lock is up (plates clamped, white-gold).</summary>
        public bool RiotLocked => K != null && K.LockT > 0;
        /// <summary>GDD-D142 view hook: the lock's tell (T is the seconds left of HlElite.LockTell).</summary>
        public bool RiotLockTelling => K != null && State == EState.Lock;
        /// <summary>GDD-D142 view hook: spinning the spear in front while it tells and charges a ram (front light and impact hits do half).</summary>
        public bool SpearSpin => K != null && (State == EState.Tell || State == EState.Charge) && Off <= 0 && Stag <= 0;
        /// <summary>GDD-D142 view hook: the surge's pull (T is the seconds left of HlElite.SurgeTime; the slam lands when it runs out).</summary>
        public bool Surging => K != null && State == EState.Surge;
        /// <summary>GDD-D142 view hook: the burst is on (the gun arm tracks the mech).</summary>
        public bool GunFiring => K != null && K.GunT > 0;
    }

    /// <summary>GDD-D142: a thrown shock spear: flies straight from the hand at HlElite.SpearSpeed until a wall, a mech or its Life stops it.</summary>
    public struct Spear { public float X, Y, Z, Vx, Vy, Vz, Life, Dmg, Slam; public int From; }

    // GDD-D142 (Proposed): the Riot Captain's kit, Orisa-style: the riot gun (Augmented Fusion Driver), the shock spear (Energy Javelin),
    // the riot lock (Fortify), the spear-spin ram (Javelin Spin) and the Riot surge (Terra Surge). The AI runs from loaderAI for an Elite
    // with a kit, in this order from Hunt or Recover: surge, lock, ram (loaderAI's own tell), spear, gun (a sub-clock in Hunt; it keeps walking).
    public sealed partial class Raid
    {
        public readonly System.Collections.Generic.List<Spear> Spears = new System.Collections.Generic.List<Spear>();

        // An Elite drops in with its kit (switch on). Its first throw waits SpearFirst, plus SpearRankDelay for each other live Elite with a kit (review).
        void armElite(Enemy e)
        {
            if (!e.Elite || !Rules.EliteKit) return;
            int rank = 0;
            foreach (var o in Enemies) if (o != e && o.Alive && o.K != null) rank++;
            e.K = new EliteKit { SpearCd = HlElite.SpearFirst + HlElite.SpearRankDelay * rank };
        }

        /// <summary>Tests and the Lab: gives a hand-built Elite its kit as a drop-in would.</summary>
        public void ArmElite(Enemy e) => armElite(e);

        // The kit's clocks, every tick loaderAI runs (catch-up never scales them).
        void eliteClock(Enemy b, float dt)
        {
            var k = b.K;
            if (k.GunCd > 0) k.GunCd = Math.Max(0, k.GunCd - dt);
            if (k.GunBar > 0) k.GunBar = Math.Max(0, k.GunBar - dt);
            if (k.SpearCd > 0) k.SpearCd = Math.Max(0, k.SpearCd - dt);
            if (k.LockT > 0)
            {
                k.LockT -= dt;
                if (k.LockT <= 0) { k.LockT = 0; k.LockCd = HlElite.LockCd; Emit(HlEv.RiotLock, b.Id, 2, b.X, b.CentreY, b.Z); }
            }
            else if (k.LockCd > 0 && b.State != EState.Lock) k.LockCd = Math.Max(0, k.LockCd - dt);
            if (k.SurgeRe > 0 && (k.SurgeRe -= dt) <= 0) { k.SurgeRe = 0; k.SurgeUsed = false; }
        }

        // The kit's own states (Spear, Lock, Surge). True when it ran this tick.
        bool eliteStates(Enemy b, float dt)
        {
            switch (b.State)
            {
                case EState.Spear: spearTell(b, dt); return true;
                case EState.Lock:
                    Fall(b, dt);
                    if ((b.T -= dt) <= 0) { b.State = EState.Hunt; b.T = 0; b.K.LockT = HlElite.LockTime; Emit(HlEv.RiotLock, b.Id, 1, b.X, b.CentreY, b.Z, HlElite.LockTime); }
                    return true;
                case EState.Surge:
                    Fall(b, dt);
                    if ((b.T -= dt) <= 0) surgeSlam(b);
                    return true;
            }
            return false;
        }

        // Surge, then lock, from Hunt or Recover. True when one started.
        bool eliteStart(Enemy b)
        {
            var k = b.K;
            if (!k.SurgeUsed && LevelNo >= HlElite.SurgeFrom && b.Hp <= HlElite.SurgeAt * b.MaxHp && mechNearSurge(b) && !otherEliteBusy(b))
            {
                k.SurgeUsed = true; gunStop(b);
                b.State = EState.Surge; b.T = HlElite.SurgeTime; b.Vx = b.Vz = 0;
                Emit(HlEv.SurgeStart, b.Id, 0, b.X, b.Y, b.Z, HlElite.SurgeTime, Grade.None, HlElite.SurgePullR, HlElite.SurgeR);
                return true;
            }
            if (k.LockWant)
            {
                k.LockWant = false; gunStop(b);
                b.State = EState.Lock; b.T = HlElite.LockTell; b.Vx = b.Vz = 0;
                Emit(HlEv.RiotLock, b.Id, 0, b.X, b.CentreY, b.Z, HlElite.LockTell);
                return true;
            }
            return false;
        }

        bool mechNearSurge(Enemy b)
        {
            foreach (var q in Mechs)
                if (!q.Dead && Math.Abs(q.Y - b.Y) < HlElite.SurgeHeight && Dist2(q.X, q.Z, b.X, b.Z) <= HlElite.SurgePullR * HlElite.SurgePullR) return true;
            return false;
        }

        // Review: only one Elite at a time is in a spear tell or a surge; the others wait.
        bool otherEliteBusy(Enemy b)
        {
            foreach (var o in Enemies) if (o != b && o.Alive && o.K != null && (o.State == EState.Spear || o.State == EState.Surge)) return true;
            return false;
        }

        // ---- riot gun

        void gunStop(Enemy b)
        {
            var k = b.K; if (k == null || k.GunT <= 0) return;
            k.GunT = 0; k.Shots = 0; k.ShotT = 0; k.GunCd = HlElite.GunVent;
            Emit(HlEv.EliteGun, b.Id, 0, b.X, b.CentreY, b.Z, HlElite.GunVent);
        }

        void muzzle(Enemy b, out float x, out float y, out float z)
        {
            float fx = DetMath.Sin(b.Head), fz = DetMath.Cos(b.Head);   // right of the heading is (fz, -fx)
            x = b.X + fx * HlElite.MuzzleFwd * b.R + fz * HlElite.MuzzleSide * b.R;
            z = b.Z + fz * HlElite.MuzzleFwd * b.R - fx * HlElite.MuzzleSide * b.R;
            y = b.Y + HlElite.MuzzleUp * b.H;
        }

        internal void spearHand(Enemy b, out float x, out float y, out float z)
        {
            float fx = DetMath.Sin(b.Head), fz = DetMath.Cos(b.Head);   // left of the heading is (-fz, fx)
            x = b.X - fz * HlElite.HandSide * b.R; z = b.Z + fx * HlElite.HandSide * b.R; y = b.Y + HlElite.HandUp * b.H;
        }

        // In Hunt, not drawn by a Decoy: a burst at a mech GunMin..GunMax away, in sight, within GunCone of the heading; then the vent.
        void gunTick(Enemy b, Mech p, float dist, float dt)
        {
            var k = b.K;
            muzzle(b, out float ox, out float oy, out float oz);
            float cy = p.Y + Move.ChestY;
            bool ok = dist >= HlElite.GunMin && dist <= HlElite.GunMax && InArc(b, p.X, p.Z, HlElite.GunCone) && Los(ox, oy, oz, p.X, cy, p.Z);
            if (k.GunT <= 0)
            {
                if (!ok || k.GunCd > 0 || k.GunBar > 0) return;
                k.GunT = HlElite.GunBurst; k.Shots = LevelNo >= HlElite.GunFullFrom ? HlElite.GunShots : HlElite.GunShotsL1; k.ShotT = 0;
                Emit(HlEv.EliteGun, b.Id, 1, ox, oy, oz, HlElite.GunBurst);
            }
            if (k.Shots > 0 && k.ShotT <= 0)
            {
                k.Shots--; k.ShotT += HlElite.GunBurst / (LevelNo >= HlElite.GunFullFrom ? HlElite.GunShots : HlElite.GunShotsL1);
                if (ok && k.GunBar <= 0)   // a bolt slot out of sight, range or arc (or barred) is spent unfired
                {
                    float tx = p.X - ox, ty = cy - oy, tz = p.Z - oz, td = (float)Math.Sqrt(tx * tx + ty * ty + tz * tz), s = HlElite.BoltSpeed;
                    Orbs.Add(new Orb { X = ox, Y = oy, Z = oz, Vx = tx / td * s, Vy = ty / td * s, Vz = tz / td * s, Life = HlElite.BoltLife, Dmg = HlElite.BoltDmg * b.DmgMul, From = b.Id, Red = true });
                    Emit(HlEv.EnemyShot, b.Id, 1, ox, oy, oz);
                }
            }
            k.ShotT -= dt;
            if ((k.GunT -= dt) <= 0)
            {
                k.GunT = 0; k.Shots = 0; k.ShotT = 0; k.GunCd = HlElite.GunVent;
                Emit(HlEv.EliteGun, b.Id, 0, b.X, b.CentreY, b.Z, HlElite.GunVent);
            }
        }

        // ---- shock spear

        // In Hunt, not drawn by a Decoy, nobody else in a spear tell or surge: starts the tell at a mech SpearMin..SpearMax away in sight.
        bool spearStart(Enemy b, Mech p, float dist)
        {
            var k = b.K;
            if (k.SpearCd > 0 || p.Idx < 0 || dist < HlElite.SpearMin || dist > HlElite.SpearMax || otherEliteBusy(b)) return false;
            spearHand(b, out float hx, out float hy, out float hz);
            float cy = p.Y + Move.ChestY;
            if (!Los(hx, hy, hz, p.X, cy, p.Z)) return false;
            gunStop(b);
            b.State = EState.Spear; b.T = HlElite.SpearTell; b.Vx = b.Vz = 0;
            k.Target = p.Idx; k.Locked = false; k.AimX = p.X; k.AimY = cy; k.AimZ = p.Z;
            Emit(HlEv.SpearTell, b.Id, p.Idx, hx, hy, hz, HlElite.SpearTell, Grade.None, k.AimX, k.AimY, k.AimZ);
            return true;
        }

        // The wind-up: tracks the mech until SpearLock is left, then locks (leading it by its velocity x the flight time), then throws.
        void spearTell(Enemy b, float dt)
        {
            var k = b.K;
            Fall(b, dt);
            var q = k.Target >= 0 && k.Target < Mechs.Count ? Mechs[k.Target] : null;
            if (!k.Locked && q != null && !q.Dead) { k.AimX = q.X; k.AimY = q.Y + Move.ChestY; k.AimZ = q.Z; }
            b.Head = AngTo(b.Head, DetMath.Atan2(k.AimX - b.X, k.AimZ - b.Z), 6f, dt);
            b.T -= dt;
            spearHand(b, out float hx, out float hy, out float hz);
            if (!k.Locked && b.T <= HlElite.SpearLock)
            {
                k.Locked = true;
                if (q != null && !q.Dead)
                {   // review: lead by the mech's velocity x the spear's flight time at the lock
                    float fl = (float)Math.Sqrt(Dist2(hx, hz, k.AimX, k.AimZ)) / HlElite.SpearSpeed;
                    k.AimX += q.Vx * fl; k.AimZ += q.Vz * fl;
                }
                Emit(HlEv.SpearTell, b.Id, -2, hx, hy, hz, b.T, Grade.None, k.AimX, k.AimY, k.AimZ);
            }
            if (b.T > 0) return;
            float dx = k.AimX - hx, dy = k.AimY - hy, dz = k.AimZ - hz, d = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (d < 1e-3f) { dx = DetMath.Sin(b.Head); dz = DetMath.Cos(b.Head); dy = 0; d = 1; }
            float s = HlElite.SpearSpeed;
            Spears.Add(new Spear { X = hx, Y = hy, Z = hz, Vx = dx / d * s, Vy = dy / d * s, Vz = dz / d * s, Life = HlElite.SpearLife, Dmg = HlElite.SpearDmg * b.DmgMul, Slam = HlElite.SpearSlam * b.DmgMul, From = b.Id });
            Emit(HlEv.SpearThrow, b.Id, k.Target, hx, hy, hz, s, Grade.None, dx / d, dy / d, dz / d);
            b.State = EState.Hunt; b.T = 0; k.Locked = false; k.SpearCd = HlElite.SpearEvery;
        }

        void updateSpears(float dt)
        {
            for (int i = Spears.Count - 1; i >= 0; i--)
            {
                var s = Spears[i];
                s.X += s.Vx * dt; s.Y += s.Vy * dt; s.Z += s.Vz * dt; s.Life -= dt;
                if (s.Life <= 0) { Spears.RemoveAt(i); continue; }
                if (District.Solid((int)Math.Floor(s.X), (int)Math.Floor(s.Y), (int)Math.Floor(s.Z)))
                {
                    Emit(HlEv.SpearHit, s.From, -1, s.X, s.Y, s.Z); Spears.RemoveAt(i); continue;
                }
                Mech hit = null;
                foreach (var q in Mechs)
                {
                    if (q.Dead) continue;
                    float dx = s.X - q.X, dz = s.Z - q.Z, dy = s.Y - (q.Y + Move.ChestY);
                    if (dx * dx + dz * dz < Move.OrbHitR * Move.OrbHitR && Math.Abs(dy) < Move.OrbHitHalfH) { hit = q; break; }
                }
                if (hit == null) { Spears[i] = s; continue; }
                Spears.RemoveAt(i);
                spearHits(s, hit);
            }
        }

        void spearHits(Spear s, Mech q)
        {
            hitMech(q, s.Dmg, 4, s.X, s.Y, s.Z);
            Emit(HlEv.SpearHit, s.From, q.Idx, s.X, s.Y, s.Z, s.Dmg);
            foreach (var e in Enemies) if (e.Id == s.From && e.K != null) { e.K.GunBar = HlElite.GunBarAfterSpear; break; }   // review: no bolt right after a spear hit
            if (q.Dead || q.Stats.Immune || q.SpearImmT > 0) return;   // siege treads, or just slammed (review): no shove, no wall slam
            float l = (float)Math.Sqrt(s.Vx * s.Vx + s.Vz * s.Vz); if (l < 1e-3f) return;
            float t = HlElite.ShoveTime;
            q.ShoveT = t; q.ShoveX = s.Vx / l * HlElite.SpearShove / t; q.ShoveZ = s.Vz / l * HlElite.SpearShove / t;
            q.SlamDmg = s.Slam; q.SlamBy = s.From;
        }

        // moveMech: a spear shove that meets a wall slams (SlamDmg); a shove that ends free clears it.
        void spearWallSlam(Mech p, bool shoving, int blocked)
        {
            if (p.SpearImmT > 0) p.SpearImmT = Math.Max(0, p.SpearImmT - FixedClock.Dt);
            if (p.SlamDmg <= 0) return;
            if (shoving && blocked != 0)
            {
                float d = p.SlamDmg; int by = p.SlamBy; p.SlamDmg = 0; p.SlamBy = 0; p.SpearImmT = HlElite.SpearShoveImmune;
                hitMech(p, d, 5, p.X, p.Y + Move.ChestY, p.Z);
                Emit(HlEv.SpearSlam, p.Idx, by, p.X, p.Y, p.Z, d);
            }
            else if (p.ShoveT <= 0) { p.SlamDmg = 0; p.SlamBy = 0; }
        }

        // ---- Riot surge

        // moveMech: every Elite in its pull (enemy list order) draws the mech toward it at SurgePull (treads at half), stopping SurgeStop out.
        // A dashing mech is not drawn. A displacement only: Vx and the walk model are untouched.
        void surgePull(Mech p, float dt, out float px, out float pz)
        {
            px = pz = 0;
            if (p.DashT > 0 || p.Dead) return;
            foreach (var e in Enemies)
            {
                if (!e.Alive || e.K == null || e.State != EState.Surge || e.Off > 0) continue;
                if (Math.Abs(p.Y - e.Y) >= HlElite.SurgeHeight) continue;
                float dx = e.X - (p.X + px), dz = e.Z - (p.Z + pz), d = (float)Math.Sqrt(dx * dx + dz * dz);
                if (d > HlElite.SurgePullR || d <= HlElite.SurgeStop) continue;
                float step = Math.Min(HlElite.SurgePull * (p.Stats.Immune ? HlElite.SurgeTreadsMul : 1f) * dt, d - HlElite.SurgeStop);
                px += dx / d * step; pz += dz / d * step;
            }
        }

        // The pull ran out: the slam, SurgeDmgIn at the centre to SurgeDmgOut at SurgeR, then a shove out (not for treads, review).
        void surgeSlam(Enemy b)
        {
            int n = 0;
            foreach (var q in Mechs)
            {
                if (q.Dead || Math.Abs(q.Y - b.Y) >= HlElite.SurgeHeight) continue;
                float dx = q.X - b.X, dz = q.Z - b.Z, d = (float)Math.Sqrt(dx * dx + dz * dz);
                if (d > HlElite.SurgeR) continue;
                n++;
                hitMech(q, SurgeDamage(d) * b.DmgMul, 6, q.X, q.Y + Move.ChestY, q.Z);
                if (q.Dead || q.Stats.Immune) continue;
                float ux, uz; if (d > 1e-3f) { ux = dx / d; uz = dz / d; } else { ux = DetMath.Sin(b.Head); uz = DetMath.Cos(b.Head); }
                float t = HlElite.ShoveTime;
                q.ShoveT = t; q.ShoveX = ux * HlElite.SurgeShove / t; q.ShoveZ = uz * HlElite.SurgeShove / t; q.SlamDmg = 0; q.SlamBy = 0;
            }
            Emit(HlEv.SurgeSlam, b.Id, n, b.X, b.Y, b.Z, HlElite.SurgeR);
            b.State = EState.Recover; b.T = HlTune.WalkerRecover;
        }

        /// <summary>The slam's damage (before DmgMul) at d metres from the centre: SurgeDmgIn falling linearly to SurgeDmgOut at SurgeR, 0 beyond.</summary>
        public static float SurgeDamage(float d) => d > HlElite.SurgeR ? 0f : HlElite.SurgeDmgIn + (HlElite.SurgeDmgOut - HlElite.SurgeDmgIn) * Math.Max(0f, d) / HlElite.SurgeR;

        // ---- the hit path (RaidCombat.hitEnemy)

        // Locked, surging or spinning: the smallest multiplier that applies (they never stack).
        float eliteTaken(Enemy e, int by, HitKind kind)
        {
            float m = 1f;
            if (e.K.LockT > 0) m = Math.Min(m, HlElite.LockTaken);
            if (e.State == EState.Surge) m = Math.Min(m, HlElite.SurgeTaken);
            if (e.SpearSpin && (kind == HitKind.Light || kind == HitKind.Impact) && hitSource(by, out float sx, out float sz) && InArc(e, sx, sz, HlElite.SpinCone)) m = Math.Min(m, HlElite.SpinTaken);
            return m;
        }

        // A Perfect heavy cancelled the lock's tell or the spear's (hitEnemy's stagger block).
        void eliteCancelled(Enemy e, EState was)
        {
            if (was == EState.Lock) { e.K.LockWant = false; e.K.LockCd = HlElite.LockCdCancelled; Emit(HlEv.RiotLock, e.Id, 4, e.X, e.CentreY, e.Z); }
            else if (was == EState.Spear) { e.K.Locked = false; e.K.SpearCd = HlElite.SpearEvery; }
        }

        // After a hit that did not kill: at LockAt or less, it wants to lock (unless locked, telling or cooling down).
        void lockWanted(Enemy e)
        {
            var k = e.K;
            if (k.LockCd <= 0 && k.LockT <= 0 && e.State != EState.Lock && e.Hp <= HlElite.LockAt * e.MaxHp) k.LockWant = true;
        }

        // A Blackout shuts it off: the lock ends (14 s before the next), a spear tell is cancelled (SpearEvery before the next), a lock tell is lost, a surge before its slam is cancelled and re-arms after SurgeRearm.
        void eliteOff(Enemy e)
        {
            var k = e.K;
            gunStop(e);
            if (e.State == EState.Spear) { k.Locked = false; k.SpearCd = HlElite.SpearEvery; }   // a cut spear tell is a cancelled one: the next throw waits SpearEvery (it must not reboot into an instant throw)
            if (k.LockT > 0 || e.State == EState.Lock)
            {
                k.LockT = 0; k.LockWant = false; k.LockCd = HlElite.LockCd;
                if (e.State == EState.Lock) { e.State = EState.Hunt; e.T = 0; }
                Emit(HlEv.RiotLock, e.Id, 3, e.X, e.CentreY, e.Z);
            }
            if (e.State == EState.Surge)
            {
                e.State = EState.Hunt; e.T = 0; k.SurgeRe = HlElite.SurgeRearm;
                Emit(HlEv.SurgeSlam, e.Id, -1, e.X, e.Y, e.Z, 0);
            }
        }

        void HashEliteKit(ref StateHasher h, Enemy e)
        {
            var k = e.K;
            h.U(0xE1173); h.F(k.GunT); h.F(k.GunCd); h.F(k.ShotT); h.F(k.GunBar); h.U((ulong)k.Shots); h.F(k.SpearCd); h.F(k.LockT); h.F(k.LockCd);
            h.B(k.LockWant); h.B(k.SurgeUsed); h.F(k.SurgeRe); h.F(k.AimX); h.F(k.AimY); h.F(k.AimZ); h.B(k.Locked); h.U((ulong)(k.Target + 1));
        }

        void HashSpears(ref StateHasher h)
        {
            if (Spears.Count == 0) return;
            h.U(0x5BEA2); h.U((ulong)Spears.Count);
            foreach (var s in Spears) { h.F(s.X); h.F(s.Y); h.F(s.Z); h.F(s.Vx); h.F(s.Vy); h.F(s.Vz); h.F(s.Life); h.F(s.Dmg); h.F(s.Slam); h.U((ulong)s.From); }
        }
    }
}
