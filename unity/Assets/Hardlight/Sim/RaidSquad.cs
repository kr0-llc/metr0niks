using System;
using System.Collections.Generic;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    // GDD-D142 (Proposed, built under ship-first 2026-11-19; kr0: "the game feels like I can just stand in a single spot and shoot"): the riot drones
    // hunting one mech are its squad. Each drone re-plans every SquadThink (offset by its Id): it takes a slot spread across SquadArc round the mech
    // (all the way round, and one drone behind the aim, when the pilot camps), ducks to cover after a hit and pops out somewhere else, and waits its
    // turn to fire, so orbs come as a beat from different sides. Exploit-hunter plan findings (2026-11-19) folded in: camping is a trailing window
    // (EX-1), only a hit sends a drone to cover, at most floor(n / 3) hide and never when the pilot camps (EX-4), the zone camps after 10 s (EX-5),
    // cover ends after CoverMax and at once when the drone is Marked (EX-6). No new hit: orb damage, speed and cooldown are unchanged.
    public sealed partial class Mech
    {
        public float[] CampHX, CampHZ;                    // GDD-D142, EX-1: positions every StillSample over CampWindow (a ring; CampAt the newest, CampN filled)
        public int CampAt, CampN;
        public float CampT;                               // seconds the samples have stayed within CampBox of where it stands (at the last sample)
        public bool Camping; public float CampX, CampZ;   // camping now, and where it stood when it began (the views' ring)
        public int Turn;                                  // the drone holding this mech's fire turn (a tell or a burst under way; 0 none)
        public int LastOrbAt = -100000;                   // the tick the last drone orb at this mech left
    }

    public sealed partial class Enemy
    {
        // Sq: 0 engage (no slot yet: the old strafe), 1 cover, 2 peek, 3 engage from its slot, 4 engage from the flank slot behind a camping pilot.
        // SqT: seconds left in cover; SqX..Z: the goal (slot, cover or peek spot); SqHp: health at the last think (a hit since is Hp < SqHp);
        // SqAll: seconds in cover and peek together (EX-6); CoverCd: seconds to the next hide. Hashed for drones only.
        public byte Sq; public float SqT, SqX, SqY, SqZ, SqHp, SqAll, CoverCd;
        /// <summary>EX-2: a unit a boss called (its drones, GDD-D144, and its tick swarm): no scrap, no Bandwidth, no kill stats, no Perfect or Tandem pay.</summary>
        public bool Called;
        /// <summary>GDD-D144: the Juggernaut's seconds to its next rubble hurl and drone call; its call roar is under way; the hurl's target mech (-1 none). Hashed when Dread.</summary>
        public float HurlCd, CallCd; public bool Calling; public int HurlAt = -1;
        /// <summary>GDD-D142 view hook: the drone is ducking to cover or holding there.</summary>
        public bool InCover => Kind == EnemyKind.Drone && Sq == 1;
    }

    public sealed partial class Raid
    {
        /// <summary>Diagnostic (not hashed): the most sight rays one drone decision has cast this raid (GDD-D142 caps it at HlTune.SquadRays).</summary>
        public int SquadRaysPeak;
        readonly List<Enemy> squadBuf = new List<Enemy>();
        static int ThinkTicks => Math.Max(1, (int)Math.Round(HlTune.SquadThink * FixedClock.Hz));
        static int CampSampleTicks => Math.Max(1, (int)Math.Round(HlTune.StillSample * FixedClock.Hz));
        static int CampLen => Math.Max(1, (int)Math.Round(HlTune.CampWindow / HlTune.StillSample));

        // ---- once a tick (Step, before the enemies): the camping window and the fire turns

        void squadTick()
        {
            for (int i = 0; i < Mechs.Count; i++)
            {
                var p = Mechs[i];
                if (p.CampHX == null) { p.CampHX = new float[CampLen]; p.CampHZ = new float[CampLen]; }
                if (p.Dead)
                {
                    p.CampN = 0; p.CampT = 0; p.Turn = 0;
                    if (p.Camping) { p.Camping = false; Emit(HlEv.Camping, p.Idx, 0, p.CampX, p.Y, p.CampZ); }
                    continue;
                }
                if (Tick % CampSampleTicks == 0) campSample(p);
                bool zone = Charging && InZone(p);   // EX-5: holding the charging zone camps only after CampAfterZone
                bool camp = p.CampT >= (zone ? HlTune.CampAfterZone : HlTune.CampAfter);
                if (camp != p.Camping)
                {
                    p.Camping = camp;
                    if (camp) { p.CampX = p.X; p.CampZ = p.Z; }
                    Emit(HlEv.Camping, p.Idx, camp ? 1 : 0, p.CampX, p.Y, p.CampZ);
                }
                if (p.Turn != 0)
                {
                    Enemy d = null; foreach (var e in Enemies) if (e.Id == p.Turn) { d = e; break; }
                    if (d == null || !d.Alive || (d.Wind <= 0 && d.Burst == 0) || d.HeldBy != 0 || d.Off > 0 || d.Dropping) p.Turn = 0;
                }
            }
        }

        // EX-1: a new sample, then CampT = how far back the samples stay within CampBox of where the mech stands now (a dash-hop inside the box keeps counting).
        void campSample(Mech p)
        {
            int len = p.CampHX.Length;
            p.CampAt = (p.CampAt + 1) % len; p.CampHX[p.CampAt] = p.X; p.CampHZ[p.CampAt] = p.Z;
            if (p.CampN < len) p.CampN++;
            float box2 = HlTune.CampBox * HlTune.CampBox; int n = 0;
            for (int k = 0; k < p.CampN; k++)
            {
                int at = (p.CampAt - k + len) % len;
                if (Dist2(p.CampHX[at], p.CampHZ[at], p.X, p.Z) > box2) break;
                n++;
            }
            p.CampT = Math.Max(0, n - 1) * HlTune.StillSample;
        }

        /// <summary>True when the mech is camping (GDD-D142): its squad spreads all the way round, walkers sprint at it, the Juggernaut's waits run faster.</summary>
        public bool IsCamping(Mech p) => p != null && p != TruckMech && p.Camping && !p.Dead;

        // ---- the fire turn: one tell at a time per mech, the next SquadFireGap after the last orb left (a burst keeps its turn for its second orb)

        bool turnFree(Mech p, Enemy b) =>
            p == TruckMech || p.Turn == b.Id || (p.Turn == 0 && Tick - p.LastOrbAt >= (int)Math.Round(HlTune.SquadFireGap * FixedClock.Hz));

        void takeTurn(Mech p, Enemy b) { if (p != TruckMech) p.Turn = b.Id; }

        void orbLeft(Mech p, Enemy b)
        {
            if (p == TruckMech) return;
            p.LastOrbAt = Tick;
            if (p.Turn == b.Id && b.Burst == 0) p.Turn = 0;
        }

        // ---- the squad brain (droneAI calls it while the drone hunts a mech; not when lured, pod-bound, Marked or hunting the truck)

        bool squadOn(Enemy b, Mech p) => p != null && p != TruckMech && !b.Marked && b.PodId < 0;

        // Cover and peek timers every tick, a plan every SquadThink. Returns nothing: the drone's Sq and goal say what to do.
        void squadStep(Enemy b, Mech p, bool sees, float dt)
        {
            if (b.CoverCd > 0) b.CoverCd = Math.Max(0, b.CoverCd - dt);
            if (b.Sq == 1 || b.Sq == 2)
            {
                b.SqAll += dt;
                if (b.SqAll >= HlTune.CoverMax) { endCover(b); return; }   // EX-6: never longer than CoverMax, then the ordinary hunt
                if (b.Sq == 1) { b.Wind = 0; if ((b.SqT -= dt) <= 0) startPeek(b, p); }
                else if (sees) endCover(b);                                // popped out in sight: it fights on its turn
                return;
            }
            if ((Tick + b.Id) % ThinkTicks == 0) droneThink(b, p);
        }

        // Leaves the squad (Marked, lured, a pod, the truck): out of cover at once (EX-6), back to the old hunt.
        void squadLeave(Enemy b)
        {
            if (b.Sq == 1 || b.Sq == 2) endCover(b);
            b.Sq = 0;
        }

        void endCover(Enemy b)
        {
            b.Sq = 0; b.SqAll = 0; b.SqT = 0; b.SqHp = b.Hp;
            b.CoverCd = HlTune.CoverCd;   // EX-4: counted from the end of the peek
        }

        void droneThink(Enemy b, Mech p)
        {
            bool hit = b.Hp < b.SqHp;
            b.SqHp = b.Hp;
            squadOf(p, b);
            int n = squadBuf.Count, hidden = 0;
            foreach (var d in squadBuf) if (d.Sq == 1) hidden++;
            // EX-4: only a hit sends it to cover; at most floor(n / CoverShare) hidden; never while its pilot camps; not mid tell or burst
            if (hit && b.CoverCd <= 0 && !p.Camping && hidden < n / HlTune.CoverShare && b.Wind <= 0 && b.Burst == 0 && seekCover(b, p)) return;
            slotFor(b, p, out float sx, out float sz, out bool flank);
            byte was = b.Sq;
            b.Sq = flank ? (byte)4 : (byte)3; b.SqX = sx; b.SqZ = sz; b.SqY = b.Y;
            if (flank && was != 4) Emit(HlEv.SquadMove, b.Id, 3, sx, b.Y, sz);
        }

        // The squad of mech p: living landed drones (not held, not Marked) hunting it, plus `self`. In list order (Id order for wave drops).
        void squadOf(Mech p, Enemy self)
        {
            squadBuf.Clear();
            foreach (var d in Enemies)
            {
                if (!d.Alive || d.Kind != EnemyKind.Drone || d.Dropping || d.HeldBy != 0 || d.Thrown || d.Marked) continue;
                if (d != self && huntTarget(d) != p) continue;
                squadBuf.Add(d);
            }
            if (!squadBuf.Contains(self)) squadBuf.Add(self);
        }

        static float Wrap(float a)
        {
            while (a > DetMath.Pi) a -= DetMath.TwoPi;
            while (a <= -DetMath.Pi) a += DetMath.TwoPi;
            return a;
        }

        // The drone's slot (squadBuf filled): SquadArc round the mech centred on the squad's mean bearing, ranked by bearing (ties by Id), at
        // SquadSlotK x DroneRange. A camping pilot: all the way round, and the lowest-Id drone behind its aim (flank).
        void slotFor(Enemy b, Mech p, out float x, out float z, out bool flank)
        {
            int n = squadBuf.Count; flank = false;
            float r = Move.DroneRange * HlTune.SquadSlotK, a;
            float my = DetMath.Atan2(b.X - p.X, b.Z - p.Z);
            if (p.Camping)
            {
                int lowest = int.MaxValue; foreach (var d in squadBuf) lowest = Math.Min(lowest, d.Id);
                float back = Wrap(p.Aim + DetMath.Pi);
                if (b.Id == lowest) { a = back; flank = true; }
                else
                {
                    float mine = Wrap(my - back); if (mine < 0) mine += DetMath.TwoPi; int rank = 0;
                    foreach (var d in squadBuf)
                    {
                        if (d == b || d.Id == lowest) continue;
                        float o = Wrap(DetMath.Atan2(d.X - p.X, d.Z - p.Z) - back); if (o < 0) o += DetMath.TwoPi;
                        if (o < mine || (o == mine && d.Id < b.Id)) rank++;
                    }
                    a = back + (rank + 1) * DetMath.TwoPi / n;
                }
            }
            else
            {
                float cx = 0, cz = 0;
                foreach (var d in squadBuf)
                {
                    float ux = d.X - p.X, uz = d.Z - p.Z, l = (float)Math.Sqrt(ux * ux + uz * uz);
                    if (l > 1e-3f) { cx += ux / l; cz += uz / l; }
                }
                float centre = cx * cx + cz * cz > 1e-6f ? DetMath.Atan2(cx, cz) : my;
                if (n <= 1) a = centre;
                else
                {
                    float mine = Wrap(my - centre); int rank = 0;
                    foreach (var d in squadBuf)
                    {
                        if (d == b) continue;
                        float o = Wrap(DetMath.Atan2(d.X - p.X, d.Z - p.Z) - centre);
                        if (o < mine || (o == mine && d.Id < b.Id)) rank++;
                    }
                    float arc = HlTune.SquadArc * (DetMath.Pi / 180f);
                    a = centre - arc * 0.5f + rank * arc / (n - 1);
                }
            }
            x = p.X + DetMath.Sin(a) * r; z = p.Z + DetMath.Cos(a) * r;
        }

        // Cover: the first of four spots CoverStep to its sides and back (the strafe side first) that is open air and hidden from the mech's eye.
        // At most SquadRays sight rays. True when it ducks.
        static readonly float[] coverSide = { 1f, -1f, 0.70710678f, -0.70710678f }, coverBack = { 0f, 0f, 0.70710678f, 0.70710678f };
        bool seekCover(Enemy b, Mech p)
        {
            float ux = b.X - p.X, uz = b.Z - p.Z, l = (float)Math.Sqrt(ux * ux + uz * uz);
            if (l < 1e-3f) return false;
            ux /= l; uz /= l;
            float ex = p.X, ey = p.Y + Move.EyeHeight, ez = p.Z; int rays = 0;
            for (int k = 0; k < 4 && rays < HlTune.SquadRays; k++)
            {
                float s = coverSide[k] * b.Strafe, bk = coverBack[k];
                float cx = b.X + (-uz * s + ux * bk) * HlTune.CoverStep, cz = b.Z + (ux * s + uz * bk) * HlTune.CoverStep;
                if (DroneSolid(cx, b.Y, cz, b.R)) continue;   // inside a wall: no ray spent
                rays++;
                if (Los(ex, ey, ez, cx, b.Y, cz)) continue;
                SquadRaysPeak = Math.Max(SquadRaysPeak, rays);
                b.Sq = 1; b.SqX = cx; b.SqY = b.Y; b.SqZ = cz; b.SqAll = 0; b.Wind = 0;
                b.SqT = Rng.Range(HlTune.CoverHoldLo, HlTune.CoverHoldHi) + HlTune.CoverStep / HlTune.CoverSpeed;   // the dash there, then the hold
                Emit(HlEv.SquadMove, b.Id, 1, cx, b.Y, cz);
                return true;
            }
            SquadRaysPeak = Math.Max(SquadRaysPeak, rays);
            return false;
        }

        // Peek: its slot, or the slot turned 20 degrees either way round the mech, whichever the mech's eye sees first (at most 3 rays); none: the slot.
        void startPeek(Enemy b, Mech p)
        {
            squadOf(p, b);
            slotFor(b, p, out float sx, out float sz, out _);
            float ex = p.X, ey = p.Y + Move.EyeHeight, ez = p.Z, y = Math.Max(b.Y, p.Y + HlTune.DroneHover);
            float ox = sx - p.X, oz = sz - p.Z, px = sx, pz = sz; int rays = 0;
            const float c = 0.93969262f, s = 0.34202014f;   // cos and sin of 20 degrees (no trig in the rule)
            for (int k = 0; k < 3; k++)
            {
                float tx = k == 0 ? sx : p.X + ox * c + oz * (k == 1 ? s : -s), tz = k == 0 ? sz : p.Z - ox * (k == 1 ? s : -s) + oz * c;
                if (DroneSolid(tx, y, tz, b.R)) continue;
                rays++;
                if (Los(ex, ey, ez, tx, y, tz)) { px = tx; pz = tz; break; }
            }
            SquadRaysPeak = Math.Max(SquadRaysPeak, rays);
            b.Sq = 2; b.SqX = px; b.SqY = y; b.SqZ = pz;
            Emit(HlEv.SquadMove, b.Id, 2, px, y, pz);
        }

        // ---- the hash (StateHash): drones' squad state, walkers' sprint and stomp clocks, a called unit; mechs' camping window and fire turn

        void HashSquad(ref StateHasher h, Enemy e)
        {
            if (e.Kind == EnemyKind.Drone) { h.U(0x5C0D); h.U(e.Sq); h.F(e.SqT); h.F(e.SqX); h.F(e.SqY); h.F(e.SqZ); h.F(e.SqHp); h.F(e.SqAll); h.F(e.CoverCd); }
            if (e.Kind == EnemyKind.Walker) { h.U(0x5791); h.F(e.SprintCd); h.F(e.StompCd); }   // GDD-D143
            if (e.Called) h.U(0xCA11);
            if (e.Dread) { h.U(0x4021); h.F(e.HurlCd); h.F(e.CallCd); h.B(e.Calling); h.U((ulong)(e.HurlAt + 1)); }   // GDD-D144
            if (!e.Roster && e.Owner != 0) { h.U(0x0A7E); h.U((ulong)e.Owner); }
        }

        void HashSquadMech(ref StateHasher h, Mech p)
        {
            h.U(0xCA4F); h.U((ulong)p.CampAt); h.U((ulong)p.CampN); h.F(p.CampT); h.B(p.Camping); h.F(p.CampX); h.F(p.CampZ);
            h.U((ulong)p.Turn); h.U((ulong)(uint)p.LastOrbAt);
            if (p.CampHX != null) for (int k = 0; k < p.CampN; k++) { int at = (p.CampAt - k + p.CampHX.Length) % p.CampHX.Length; h.F(p.CampHX[at]); h.F(p.CampHZ[at]); }
        }
    }
}
