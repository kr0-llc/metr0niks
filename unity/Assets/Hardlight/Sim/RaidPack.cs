using System;
using System.Collections.Generic;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    // GDD-D149 (Proposed, built under ship-first 2026-11-20; kr0: "Improve Walker ai combat tactics. They should work like packs of wolves and try to
    // avoid getting camped like when player sits on roof and shots them."). Police walkers (Elites too; never the Bulwark, its own AI) hunting one
    // mech are its pack. Built on the drone squad's pattern (RaidSquad): a think every PackThink offset by Id, at most LurkRays sight rays a think.
    //   (1) Lead and flanks: the walker nearest the mech leads and fights as before. Each other walker within PackFlankFrom walks to a place PackRingR
    //       from the mech, PackFlankDeg to one side of the lead's bearing, then the other side, then straight behind; once there, or after PackSlotMax,
    //       it fights as the lead does. If the lead falls, the nearest walker leads (each think re-picks it).
    //   (2) Staggered rams: no two ram tells at one mech start closer than PackRamGap (every walker, pack or not, the sprint's ram too).
    //   (3) No standing under a roof: a mech that has stood RoofRise or more above a walker's floor for RoofAfter makes it lurk: a spot on its own floor
    //       LurkStep off and out of the mech's sight, else it backs off straight away until LurkFar off or out of sight. Lurkers do not shoot and do not
    //       walk back into the open. Back within RoofRise for RoofClear: a lurker in sight rushes (a sprint with its tell, the sprint wait set aside for
    //       this rush only); one out of sight hunts again.
    //   (4) Calling it in: a mech with a lurking pack for PackCallAfter has PackCallSize riot drones land PackCallLo to PackCallHi from it, again every
    //       PackCallEvery while the pack lurks, at most PackCallMax alive. Called: they pay nothing (as the Juggernaut's).
    //   A Decoy beats every part (the hunt's Decoy branch runs first and drops the pack role). Review round 1 (coordinator's call): the last walker
    //   hunting a mech never lurks (a lurk needs at least 2 pack walkers; a lurker left alone hunts again), so a wave can always be finished from
    //   where the pilot stands; Marked plays no part (the wave's tail marks everyone after CloseInAfter). Only wave walkers form packs: trickle and
    //   Crackdown walkers fight as before. A lurker that stays in the mech's sight for LurkMax in all gives up (it hunts, and does not lurk again for
    //   LurkRest); a backed-off walker holds its point until the mech moves LurkReplan, so it never drifts back into the open or re-cues.
    // Events: SquadMove with A the walker: B 5 it lurks (X..Z its spot, or the back-off point), B 6 it rushes (X..Z the mech; a WalkerSprintTell comes
    // the same tick); BossCall with A the lowest-Id lurker, B drones called, X..Z that walker, X2 2 (the pack's call; the drones land with EnemySpawn).
    public sealed partial class Enemy
    {
        // Pk: 0 hunt (the lead, or no place), 1 walking to its flank place, 2 flanked (fights as the lead), 3 lurking (at or going to a hidden spot),
        // 4 backing off. PkX, PkZ: the place or spot; PkT: seconds walking to the place; PkMech: the mech the role is for (-1 none).
        // UpT: seconds its mech has stood RoofRise above its floor (to RoofAfter); DownT: seconds back within it (to RoofClear). Hashed for walkers.
        public byte Pk; public float PkX, PkZ, PkT, UpT, DownT; public int PkMech = -1;
        // Review round 1: PkT while lurking is the seconds seen there (to LurkMax); PkHeld: it holds a back-off point in sight; PkMX, PkMZ: where the
        // mech stood when the spot or point was picked; LurkCd: seconds before it may lurk again after giving up. Hashed for walkers.
        public bool PkHeld; public float PkMX, PkMZ, LurkCd;
        // Exploit audit 2026-11-20: PkHp: its HP last lurking tick (EX-1: a hit from the mech it hides from makes it re-hide at once); PkHunt: the mech
        // (Idx + 1, 0 none) it left its lurk to hunt (EX-4: a grounded mech it saw within LurkSwitchR). Hashed for walkers.
        public float PkHp; public int PkHunt;
        /// <summary>GDD-D149: on a drone a walker pack called, the mech's Idx + 1 (0 none). Hashed when set.</summary>
        public int PackOf;
        /// <summary>GDD-D149 view hook: the walker is lurking out of sight or backing off from a mech on a roof.</summary>
        public bool Lurking => Kind == EnemyKind.Walker && Pk >= 3;
        /// <summary>GDD-D149 view hook: the walker is walking to its flank place.</summary>
        public bool Flanking => Kind == EnemyKind.Walker && Pk == 1;
    }

    public sealed partial class Mech
    {
        public int LastRamAt = -100000;                    // GDD-D149: the tick the last walker ram tell at this mech began (starts are PackRamGap apart)
        public float PackCallT = HlTune.PackCallAfter;     // GDD-D149: seconds of lurking pack left before its pack calls drones (hashed when not the default)
        public int PackCalls;                              // GDD-D155: pack calls made this wave (reset by beginWave; hashed when above 0)
    }

    public sealed partial class Raid
    {
        /// <summary>Diagnostic (not hashed): the most sight rays one walker think has cast this raid (GDD-D149 caps it at HlTune.LurkRays).</summary>
        public int PackRaysPeak;
        readonly List<Enemy> packBuf = new List<Enemy>();
        static int PackThinkTicks => Math.Max(1, (int)Math.Round(HlTune.PackThink * FixedClock.Hz));
        static int RamGapTicks => (int)Math.Round(HlTune.PackRamGap * FixedClock.Hz);

        // ---- (2) the ram beat

        bool ramFree(Mech p) => p == null || p == TruckMech || Tick - p.LastRamAt >= RamGapTicks;

        void takeRam(Mech p) { if (p != null && p != TruckMech) p.LastRamAt = Tick; }

        // ---- the pack brain (loaderAI calls packStep in the hunt, after the Decoy branch)

        bool packOn(Enemy b, Mech p) => p != null && p != TruckMech && packWalker(b);

        // A wave walker that can be in a pack (review round 1 (7): never a trickle or Crackdown walker, never the Lab's puppet, never a guard at its post).
        bool packWalker(Enemy d) => d.Kind == EnemyKind.Walker && !d.Trickle && !d.Crack && d.Id != Puppet && (d.Site < 0 || d.Alerted);

        // Review round 1 (1): the walkers hunting mech p, lurkers included. A lurk needs at least two.
        int packCount(Mech p)
        {
            int n = 0;
            foreach (var d in Enemies) if (d.Alive && !d.Dropping && packWalker(d) && huntOf(d) == p) n++;
            return n;
        }

        /// <summary>Drops the pack role (a Decoy, a new mech, the rush, the last of the pack).</summary>
        void packOff(Enemy b) { b.Pk = 0; b.PkT = 0; b.PkX = 0; b.PkZ = 0; b.PkHeld = false; b.PkMX = 0; b.PkMZ = 0; }

        bool mechMoved(Enemy b, Mech p) => Dist2(p.X, p.Z, b.PkMX, b.PkMZ) > HlTune.LurkReplan * HlTune.LurkReplan;

        // The pack's part of a hunt tick. True when it handled the tick (lurking, backing off, or the rush's start); false: the hunt goes on
        // (packGoal gives a flanker its place).
        bool packStep(Enemy b, Mech p, float dt)
        {
            if (b.LurkCd > 0) b.LurkCd = Math.Max(0, b.LurkCd - dt);
            if (!packOn(b, p)) { if (b.Pk != 0) packOff(b); b.UpT = 0; b.DownT = 0; b.PkMech = -1; return false; }
            if (b.PkMech != p.Idx) { packOff(b); b.PkMech = p.Idx; b.UpT = 0; b.DownT = 0; }
            if (p.Y - b.Y >= HlTune.RoofRise && !walksUp(b, p)) { if (p.Grounded) b.UpT = Math.Min(HlTune.RoofAfter, b.UpT + dt); b.DownT = 0; }   // in the air above it: both hold
            else { b.DownT = Math.Min(HlTune.RoofClear, b.DownT + dt); b.UpT = 0; }
            bool think = (Tick + b.Id) % PackThinkTicks == 0;
            float dx = p.X - b.X, dz = p.Z - b.Z, dist = (float)Math.Sqrt(dx * dx + dz * dz);
            if (b.Pk >= 3)
            {
                bool hurt = b.Hp < b.PkHp && b.LastBy == p.Idx; b.PkHp = b.Hp;
                if (b.DownT >= HlTune.RoofClear) return lurkEnd(b, p, dist, dt);
                int rays = 0;
                if (think && lurkSwitch(b, p, ref rays)) { packOff(b); return false; }            // EX-4: a grounded mech in sight near it: it hunts that one
                if (b.Elite || (think && packCount(p) < 2)) { packOff(b); return false; }          // the last of the pack never lurks: it hunts (EX-2: nor an Elite)
                if (dist > HlTune.LurkHold && mechMoved(b, p)) { packOff(b); return false; }      // the mech walked off over the roofs: follow the flow
                if (hurt) { rehide(b, p); think = false; }                                       // EX-1: hit by the mech it hides from: a new spot at once
                lurkTick(b, p, dist, think, dt, rays);
                if (b.PkT >= HlTune.LurkMax) { packOff(b); b.LurkCd = HlTune.LurkRest; return false; }   // seen too long: it gives up and hunts
                return true;
            }
            if (b.UpT >= HlTune.RoofAfter && dist <= HlTune.LurkHold && think && b.LurkCd <= 0 && !b.Elite && packCount(p) >= 2)   // EX-2: an Elite never lurks
            {
                startLurk(b, p);
                lurkTick(b, p, dist, false, dt);
                return true;
            }
            if (think) packThink(b, p, dist);
            if (b.Pk == 1)
            {
                b.PkT += dt;
                if (b.PkT >= HlTune.PackSlotMax || Dist2(b.X, b.Z, b.PkX, b.PkZ) <= HlTune.PackSlotNear * HlTune.PackSlotNear) { b.Pk = 2; b.PkT = 0; }   // there, or it tried long enough: it fights
            }
            return false;
        }

        // Undercity pass B (EX-1): a height a walker can walk to is not a roof. The walker's flow path (Flow, toward the nearest mech) is followed
        // down to its goal; when it ends at this mech's floor (within RoofRise of its feet, LurkWalkNear across) and is at most LurkWalkPath long,
        // the walker climbs (the terrace mound's ramps, a ramp to a deck) instead of lurking. No new state: read from the flow field each tick.
        public const float LurkWalkPath = 160f, LurkWalkNear = 8f;   // 160 (exploit-hunter EX-1, 2026-11-23): the plateau back half is 118 to 140 m of ramp from the street; 100 left a street pack lurking below
        bool walksUp(Enemy b, Mech p)
        {
            int n = Nav.NodeAt(b.X, b.Y, b.Z);
            if (n < 0 || Nav.PathMetres(Flow, n) > LurkWalkPath) return false;
            for (int k = 0; k < 128; k++) { int m = Nav.Downhill(Flow, n); if (m < 0) break; n = m; }
            float dx = Nav.NX[n] + 0.5f - p.X, dz = Nav.NZ[n] + 0.5f - p.Z;
            return Math.Abs(Nav.NY[n] - p.Y) < HlTune.RoofRise && dx * dx + dz * dz <= LurkWalkNear * LurkWalkNear;
        }

        // The hunt's goal for a flanker: its place (straight there; the wall slide and the PackSlotMax cap cover a place it cannot reach).
        bool packGoal(Enemy b, out float x, out float z)
        {
            x = b.PkX; z = b.PkZ;
            return b.Pk == 1;
        }

        // The pack of mech p: living landed wave walkers hunting it that are not lurking (they have no place), plus `self`. In list order.
        void packOf(Mech p, Enemy self)
        {
            packBuf.Clear();
            foreach (var d in Enemies)
            {
                if (!d.Alive || d.Dropping || d.Pk >= 3 || !packWalker(d)) continue;
                if (d != self && huntOf(d) != p) continue;
                packBuf.Add(d);
            }
            if (!packBuf.Contains(self)) packBuf.Add(self);
        }

        // (1) The lead is the nearest (ties by Id); every other walker within PackFlankFrom takes a place once, by Id order: k 0 the nearer side,
        // k 1 the other side, k 2 straight behind (then round again).
        void packThink(Enemy b, Mech p, float dist)
        {
            packOf(p, b);
            Enemy lead = null; float ld = float.MaxValue;
            foreach (var d in packBuf) { float q = Dist2(d.X, d.Z, p.X, p.Z); if (q < ld || (q == ld && d.Id < lead.Id)) { ld = q; lead = d; } }
            if (lead == b) { if (b.Pk == 1) packOff(b); return; }
            if (b.Pk == 2) return;
            if (dist > HlTune.PackFlankFrom) { if (b.Pk == 1) packOff(b); return; }
            int k = 0; Enemy first = null;
            foreach (var d in packBuf)
            {
                if (d == lead) continue;
                if (d.Id < b.Id) k++;
                if (first == null || d.Id < first.Id) first = d;
            }
            float lx = lead.X - p.X, lz = lead.Z - p.Z, l = (float)Math.Sqrt(lx * lx + lz * lz);
            if (l < 1e-3f) { lx = -offX(b, p); lz = -offZ(b, p); l = (float)Math.Sqrt(lx * lx + lz * lz); }
            if (l < 1e-3f) { lx = 0; lz = 1; l = 1; }
            lx /= l; lz /= l;
            float c = HlTune.PackFlankCos, s = HlTune.PackFlankSin, R = HlTune.PackRingR;
            float ax = p.X + (lx * c + lz * s) * R, az = p.Z + (lz * c - lx * s) * R;   // the lead's bearing turned +PackFlankDeg
            float bx = p.X + (lx * c - lz * s) * R, bz = p.Z + (lz * c + lx * s) * R;   // ... and -PackFlankDeg
            bool aFirst = Dist2(first.X, first.Z, ax, az) <= Dist2(first.X, first.Z, bx, bz);   // the first flanker takes the side nearer to it
            int m = k % 3;
            float sx, sz;
            if (m == 2) { sx = p.X - lx * R; sz = p.Z - lz * R; }
            else if ((m == 0) == aFirst) { sx = ax; sz = az; }
            else { sx = bx; sz = bz; }
            b.PkX = sx; b.PkZ = sz;
            if (b.Pk == 0) { b.Pk = 1; b.PkT = 0; }
        }

        static float offX(Enemy b, Mech p) => p.X - b.X;
        static float offZ(Enemy b, Mech p) => p.Z - b.Z;

        // ---- (3) the lurk

        // The roof rule fired: a hidden spot, else the back-off.
        void startLurk(Enemy b, Mech p)
        {
            if (b.K != null) gunStop(b);
            b.PkT = 0; b.PkHp = b.Hp;                      // EX-3: the seen clock starts with the lurk and runs across every spot until it ends
            int rays = 0;
            if (!seekLurk(b, p, ref rays)) backOff(b, p);
            PackRaysPeak = Math.Max(PackRaysPeak, rays);
        }

        // Four spots LurkStep off, its strafe side first: beside it either way, then back and to either side. Each must be on its own floor and fit
        // its body (no ray spent otherwise); the first the mech's eye cannot see is taken. At most LurkRays rays in all (`rays` counts this think's).
        static readonly float[] lurkSide = { 1f, -1f, 0.70710678f, -0.70710678f }, lurkBack = { 0f, 0f, 0.70710678f, 0.70710678f };
        bool seekLurk(Enemy b, Mech p, ref int rays)
        {
            float ux = b.X - p.X, uz = b.Z - p.Z, l = (float)Math.Sqrt(ux * ux + uz * uz);
            if (l < 1e-3f) { ux = -DetMath.Sin(b.Head); uz = -DetMath.Cos(b.Head); } else { ux /= l; uz /= l; }
            float ex = p.X, ey = p.Y + Move.EyeHeight, ez = p.Z;
            var g = District.Grid;
            for (int k = 0; k < 4 && rays < HlTune.LurkRays; k++)
            {
                float s = lurkSide[k] * (b.Strafe < 0 ? -1f : 1f), bk = lurkBack[k];
                float cx = b.X + (-uz * s + ux * bk) * HlTune.LurkStep, cz = b.Z + (ux * s + uz * bk) * HlTune.LurkStep;
                if (cx < b.R || cz < b.R || cx > g.W - b.R || cz > g.D - b.R) continue;
                float fl = FloorAt(cx, cz, b.R, b.Y + 1f);
                if (Math.Abs(fl - b.Y) > 1.5f || Blocked(cx, cz, fl + 0.05f, b.R, b.H)) continue;   // not its floor, or no room: no ray spent
                rays++;
                if (Los(ex, ey, ez, cx, fl + b.H * 0.6f, cz)) continue;
                bool fresh = b.Pk != 3 || Dist2(cx, cz, b.PkX, b.PkZ) > 1f;
                b.Pk = 3; b.PkX = cx; b.PkZ = cz; b.PkHeld = false; b.PkMX = p.X; b.PkMZ = p.Z;
                if (fresh) Emit(HlEv.SquadMove, b.Id, 5, cx, fl, cz);   // the view cue only on a new spot (EX-3: the seen clock runs on)
                return true;
            }
            return false;
        }

        void backOff(Enemy b, Mech p)
        {
            float ux = b.X - p.X, uz = b.Z - p.Z, l = (float)Math.Sqrt(ux * ux + uz * uz);
            if (l < 1e-3f) { ux = -DetMath.Sin(b.Head); uz = -DetMath.Cos(b.Head); l = 1f; } else { ux /= l; uz /= l; }
            bool fresh = b.Pk != 4;
            b.Pk = 4; b.PkX = p.X + ux * HlTune.LurkFar; b.PkZ = p.Z + uz * HlTune.LurkFar; b.PkHeld = false; b.PkMX = p.X; b.PkMZ = p.Z;
            if (fresh) Emit(HlEv.SquadMove, b.Id, 5, b.PkX, b.Y, b.PkZ);
        }

        // EX-1: hit by the mech it hides from: a new hidden spot LurkStep off at once; none, and it was holding a point in sight or backing off: it
        // runs to the building's base under the mech (the roof's edge hides it); else it backs off to LurkFar.
        void rehide(Enemy b, Mech p)
        {
            int rays = 0;
            bool held = b.Pk == 4 || b.PkHeld;
            if (!seekLurk(b, p, ref rays))
            {
                if (!held) backOff(b, p);
                else
                {
                    b.Pk = 3; b.PkX = p.X; b.PkZ = p.Z; b.PkHeld = false; b.PkMX = p.X; b.PkMZ = p.Z;
                    Emit(HlEv.SquadMove, b.Id, 5, p.X, b.Y, p.Z);
                }
            }
            PackRaysPeak = Math.Max(PackRaysPeak, rays);
        }

        // EX-4 (co-op): on a think, the nearest other mech that stands on the ground (not RoofRise above the walker's floor) within LurkSwitchR and in
        // its sight: it leaves the lurk and hunts that mech (PkHunt) while it lives and stays within LurkHold. One ray per mech in range.
        bool lurkSwitch(Enemy b, Mech p, ref int rays)
        {
            Mech best = null; float bd = HlTune.LurkSwitchR * HlTune.LurkSwitchR;
            foreach (var q in Mechs)
            {
                if (q == p || q.Dead || !q.Grounded || q.Y - b.Y >= HlTune.RoofRise) continue;
                float d = Dist2(q.X, q.Z, b.X, b.Z);
                if (d > bd || rays >= HlTune.LurkRays - 1) continue;
                rays++;
                if (!Los(b.X, b.Y + b.H * .6f, b.Z, q.X, q.Y + Move.ChestY, q.Z)) continue;
                best = q; bd = d;
            }
            if (best == null) return false;
            b.PkHunt = best.Idx + 1;
            return true;
        }

        // The walker's hunt target: the mech it left a lurk for (EX-4) while that one lives and is within LurkHold, else the usual (huntTarget).
        Mech huntOf(Enemy b)
        {
            if (b.PkHunt > 0 && b.PkHunt <= Mechs.Count)
            {
                var q = Mechs[b.PkHunt - 1];
                if (!q.Dead && Dist2(q.X, q.Z, b.X, b.Z) <= HlTune.LurkHold * HlTune.LurkHold) return q;
            }
            return huntTarget(b);
        }

        /// <summary>loaderAI's target: huntOf, dropping a PkHunt that no longer holds.</summary>
        Mech packTarget(Enemy b)
        {
            var q = huntOf(b);
            if (b.PkHunt > 0 && (q == null || q.Idx != b.PkHunt - 1)) b.PkHunt = 0;
            return q;
        }

        // A lurking tick: no shots, no ram; on a think, check the spot is still hidden (one ray) and look again if not; backing off, stop once
        // LurkFar off or out of sight (one ray). Then walk (to the spot, or straight away), or stand facing the mech.
        void lurkTick(Enemy b, Mech p, float dist, bool think, float dt, int rays0 = 0)
        {
            if (b.K != null) gunStop(b);
            float ex = p.X, ey = p.Y + Move.EyeHeight, ez = p.Z;
            PackRaysPeak = Math.Max(PackRaysPeak, rays0);
            if (think)
            {
                int rays = rays0 + 1;
                bool seen = Los(ex, ey, ez, b.X, b.Y + b.H * 0.6f, b.Z);   // one ray at the walker itself (at its spot, the spot's own test)
                if (b.Pk == 3)
                {
                    if (seen) b.PkT += HlTune.PackThink;                     // review round 1 (5): seen time, to LurkMax (a spot it cannot reach)
                    bool atSpot = Dist2(b.X, b.Z, b.PkX, b.PkZ) <= 2.25f;
                    if (seen && atSpot && (!b.PkHeld || mechMoved(b, p)) && !seekLurk(b, p, ref rays)) backOff(b, p);   // seen there now: another spot, or back off
                }
                else if (dist >= HlTune.LurkFar || !seen)
                {   // far enough, or out of sight: it holds here (review round 1 (6): in sight, until the mech moves LurkReplan)
                    b.Pk = 3; b.PkX = b.X; b.PkZ = b.Z; b.PkHeld = seen; b.PkMX = p.X; b.PkMZ = p.Z;
                }
                PackRaysPeak = Math.Max(PackRaysPeak, rays);
            }
            float tx, tz, want = 0f;
            if (b.Pk == 4) { tx = b.X - offX(b, p); tz = b.Z - offZ(b, p); want = Move.WalkerSpeed; }   // straight away from the mech
            else { tx = b.PkX; tz = b.PkZ; if (Dist2(b.X, b.Z, tx, tz) > 1f) want = Move.WalkerSpeed; }
            float mx = tx - b.X, mz = tz - b.Z, ml = (float)Math.Sqrt(mx * mx + mz * mz);
            if (want > 0 && ml > .05f)
            {
                float th = DetMath.Atan2(mx, mz);
                b.Head = AngTo(b.Head, th, 3f, dt);
                float fw = Math.Max(0, DetMath.Cos(DetMath.Atan2(DetMath.Sin(th - b.Head), DetMath.Cos(th - b.Head))));
                b.Vx = DetMath.Sin(b.Head) * want * fw; b.Vz = DetMath.Cos(b.Head) * want * fw;
            }
            else
            {
                b.Vx *= .8f; b.Vz *= .8f;
                if (dist > 0.1f) b.Head = AngTo(b.Head, DetMath.Atan2(offX(b, p), offZ(b, p)), 3f, dt);   // it waits facing where the mech is
            }
            bool g = true;
            int bl = MoveBody(ref b.X, ref b.Y, ref b.Z, ref b.Vy, ref g, b.Vx * dt, b.Vz * dt, b.R, b.H, Move.Gravity, dt);
            if (b.Pk == 4 && bl != 0) { b.Pk = 3; b.PkX = b.X; b.PkZ = b.Z; b.PkHeld = true; b.PkMX = p.X; b.PkMZ = p.Z; }   // backed into a wall: it holds here
        }

        // The mech came down: a lurker in sight rushes it (a sprint, its tell first, the sprint wait set aside this once); one out of sight hunts again.
        bool lurkEnd(Enemy b, Mech p, float dist, float dt)
        {
            packOff(b);
            bool sees = dist < Move.DroneSight && Math.Abs(p.Y - b.Y) < HlTune.RoofRise && Los(b.X, b.Y + b.H * .6f, b.Z, p.X, p.Y + Move.ChestY, p.Z);
            PackRaysPeak = Math.Max(PackRaysPeak, 1);
            if (!sees) return false;
            b.State = EState.Sprint; b.T = HlTune.SprintTell + HlTune.SprintTime; b.Vx = 0; b.Vz = 0;
            b.SprintCd = b.Elite ? HlTune.SprintCdElite : HlTune.SprintCd;   // the wait is set aside for this rush only: the next sprint waits as usual
            Emit(HlEv.SquadMove, b.Id, 6, p.X, p.Y, p.Z);
            Emit(HlEv.WalkerSprintTell, b.Id, p.Idx, b.X, b.Y, b.Z, HlTune.SprintTell, Grade.None, p.X, p.Y, p.Z);
            Fall(b, dt);
            return true;
        }

        // ---- (4) the call: once a tick (Step, after the squads), per mech

        void packTick(float dt)
        {
            for (int i = 0; i < Mechs.Count; i++)
            {
                var p = Mechs[i];
                Enemy caller = null;
                if (!p.Dead)
                    foreach (var e in Enemies)
                        if (e.Alive && e.Kind == EnemyKind.Walker && e.Pk >= 3 && e.PkMech == p.Idx && (caller == null || e.Id < caller.Id)) caller = e;
                if (caller == null) { p.PackCallT = HlTune.PackCallAfter; continue; }
                if ((p.PackCallT -= dt) > 0) continue;
                p.PackCallT = HlTune.PackCallEvery;
                packCall(p, caller);
            }
        }

        int packCalledAlive(Mech p)
        {
            int n = 0;
            foreach (var d in Enemies) if (d.Alive && d.PackOf == p.Idx + 1) n++;
            return n;
        }

        // PackCallSize riot drones (up to PackCallMax alive) drop in PackCallLo to PackCallHi round the mech (raid Rng). Called: no scrap, no Bandwidth,
        // no kill stats, no Perfect or Tandem pay. Owner -1: outside wave 5's minor cap, and no boss takes them down with it.
        void packCall(Mech p, Enemy caller)
        {
            int n = Math.Min(HlTune.PackCallSize, HlTune.PackCallMax - packCalledAlive(p)), W = District.Grid.W, D = District.Grid.D;
            if (n <= 0 || p.PackCalls >= HlTune.PackCallsPerWave) return;   // GDD-D155: at most PackCallsPerWave calls a wave
            p.PackCalls++;
            for (int i = 0; i < n; i++)
            {
                float a = Rng.Float() * DetMath.TwoPi, rr = Rng.Range(HlTune.PackCallLo, HlTune.PackCallHi);
                float x = Math.Max(3f, Math.Min(W - 3f, p.X + DetMath.Sin(a) * rr)), z = Math.Max(3f, Math.Min(D - 3f, p.Z + DetMath.Cos(a) * rr));
                var d = dropIn(EnemyKind.Drone, false, x, z, FloorAt(x, z, HlTune.DroneRadius, District.Grid.H));
                d.Called = true; d.Owner = -1; d.PackOf = p.Idx + 1;
            }
            Emit(HlEv.BossCall, caller.Id, n, caller.X, caller.Y, caller.Z, 0, Grade.None, 2);
        }

        // ---- the hash

        void HashPack(ref StateHasher h, Enemy e)
        {
            if (e.Kind == EnemyKind.Walker) { h.U(0x9AC4); h.U(e.Pk); h.F(e.PkX); h.F(e.PkZ); h.F(e.PkT); h.F(e.UpT); h.F(e.DownT); h.U((ulong)(e.PkMech + 1)); h.B(e.PkHeld); h.F(e.PkMX); h.F(e.PkMZ); h.F(e.LurkCd); h.F(e.PkHp); h.U((ulong)e.PkHunt); }
            if (e.PackOf != 0) { h.U(0x9ACC); h.U((ulong)e.PackOf); }
        }

        void HashPackMech(ref StateHasher h, Mech p)
        {
            h.U(0x9A3D); h.U((ulong)(uint)p.LastRamAt);
            if (p.PackCallT != HlTune.PackCallAfter) h.F(p.PackCallT);
            if (p.PackCalls > 0) { h.U(0x9A3E); h.U((ulong)p.PackCalls); }
        }
    }
}
