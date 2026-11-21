using System;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    // GDD-D146 (Proposed, built under ship-first 2026-11-19; kr0: "The walker is also running too slow and doesn't feel like a menace"): the police
    // walker keeps its walk (1.3 x, GDD-D138) and gains two moves, each with a tell a sidestep or a dash beats.
    //   Sprint: a mech in sight SprintLo to SprintHi away (a camping mech, GDD-D145: any range in sight past WalkerEngage) and its sprint ready: it
    //     stands and paws the ground for SprintTell, then runs at SprintSpeed (under a mech's top speed) for up to SprintTime, turning only SprintTurn
    //     rad/s, so a sidestep makes it overshoot. No contact damage. Inside WalkerEngage it goes straight into its ordinary ram tell.
    //   Stomp: a grounded mech within StompR outside its front +-StompFront (beside or behind it) while its ram cools down (reviewer F5: the ram
    //     stays the answer to a mech beside it when it is ready, its tell aims at the mech): it rears up for
    //     StompTell with a ring of the full reach, then stamps a shockwave out to StompR (StompDmg x the level's damage to mechs on the ground and not
    //     dashing; the 4 m ledge rule of every quake applies, EX-7).
    // A Decoy beats both (it walks at the hologram, as before). The Bulwark is untouched (its own AI). Each cooldown is set as its tell starts, and
    // again as the move ends, so a cancelled tell still waits (reviewer F6).
    public sealed partial class Enemy
    {
        public float SprintCd, StompCd;                   // GDD-D146: seconds to the walker's next sprint and stomp (hashed for walkers)
    }

    public sealed partial class Raid
    {
        static readonly float StompFrontCos = 0.70710678f;   // cos(HlTune.StompFront), 45 degrees (no trig in the rule)
        /// <summary>QA-2 (GF-7, a bug fix, 2026-11-21): a camping mech draws a sprint only past WalkerEngage + this many metres; nearer, the walker's ordinary ram
        /// tell is the one tell (a sprint tell that went straight into the ram tell read as two). Pinned in HardlightWalkerMenaceTests.</summary>
        public static float CampSprintGap = 3f;

        // Every loaderAI tick: the clocks run.
        void walkerClocks(Enemy b, float dt)
        {
            if (b.SprintCd > 0) b.SprintCd = Math.Max(0, b.SprintCd - dt);
            if (b.StompCd > 0) b.StompCd = Math.Max(0, b.StompCd - dt);
        }

        // The sprint and the stomp under way. True when it handled the tick; false when a Decoy broke it off (the hunt's Decoy branch runs).
        bool walkerMove(Enemy b, Mech p, float dt)
        {
            if (DecoyFor(b.X, b.Z, out _)) { b.State = EState.Hunt; b.T = 0; return false; }   // a Decoy beats both
            if (b.State == EState.Stomp)
            {
                Fall(b, dt);
                if ((b.T -= dt) > 0) return true;
                float dmg = HlTune.StompDmg * b.DmgMul;
                Quakes.Add(new Quake { X = b.X, Y = b.Y, Z = b.Z, R = 0, Dmg = dmg, From = b.Id, Hit = 0, Max = HlTune.StompR, Speed = HlTune.StompSpeed, Dash = true });
                Emit(HlEv.Shockwave, b.Id, 2, b.X, b.Y, b.Z, HlTune.StompR, Grade.None, HlTune.StompSpeed, dmg, 0);   // B 2: a walker's stomp
                b.State = EState.Recover; b.T = HlTune.StompRecover; b.StompCd = HlTune.StompCd;
                return true;
            }
            // the sprint: T above SprintTime is the tell (it stands and faces its mech), then the run
            if (p == null) { endSprint(b); return true; }
            float dx = p.X - b.X, dz = p.Z - b.Z, dist = (float)Math.Sqrt(dx * dx + dz * dz);
            float was = b.T; b.T -= dt;
            if (b.T > HlTune.SprintTime)
            {
                if (dist > 0.1f) b.Head = AngTo(b.Head, DetMath.Atan2(dx, dz), 12f, dt);
                b.Vx = 0; b.Vz = 0; Fall(b, dt);
                return true;
            }
            if (was > HlTune.SprintTime) Emit(HlEv.WalkerSprint, b.Id, p.Idx, b.X, b.Y, b.Z, HlTune.SprintTime);
            if (dist < Move.WalkerEngage && Math.Abs(p.Y - b.Y) < 4 && dist > 0.1f && ramFree(p))   // GDD-D149: on the pack's ram beat (else it runs on)
            {   // in its charge range: straight into the ordinary ram tell (its ram cooldown forced to 0)
                takeRam(p);
                b.State = EState.Tell; b.T = HlTune.WalkerTell; b.Cx = dx / dist; b.Cz = dz / dist; b.Cd = 0;
                b.SprintCd = b.Elite ? HlTune.SprintCdElite : HlTune.SprintCd;
                Emit(HlEv.WalkerTell, b.Id, 0, b.X, b.Y, b.Z);
                Fall(b, dt);
                return true;
            }
            if (dist > 0.1f) b.Head = AngTo(b.Head, DetMath.Atan2(dx, dz), HlTune.SprintTurn, dt);
            b.Vx = DetMath.Sin(b.Head) * HlTune.SprintSpeed; b.Vz = DetMath.Cos(b.Head) * HlTune.SprintSpeed;
            bool g = true;
            int bl = MoveBody(ref b.X, ref b.Y, ref b.Z, ref b.Vy, ref g, b.Vx * dt, b.Vz * dt, b.R, b.H, Move.Gravity, dt);
            if (bl != 0 || b.T <= 0) endSprint(b);   // blocked, or it ran out: it stops and blows
            return true;
        }

        void endSprint(Enemy b)
        {
            b.State = EState.Recover; b.T = HlTune.SprintRecover; b.Vx = 0; b.Vz = 0;
            b.SprintCd = b.Elite ? HlTune.SprintCdElite : HlTune.SprintCd;
        }

        // In the hunt, before its ram tell: a stomp at a mech beside or behind it, else a sprint at a mech far off. True when one started.
        bool walkerStart(Enemy b, Mech p, float dx, float dz, float dist, bool sees)
        {
            if (b.StompCd <= 0 && b.Cd > 0 && p.Grounded && Math.Abs(p.Y - b.Y) < 4 && dist < HlTune.StompR && dist > 0.1f
                && (dx * DetMath.Sin(b.Head) + dz * DetMath.Cos(b.Head)) / dist < StompFrontCos)
            {
                b.State = EState.Stomp; b.T = HlTune.StompTell; b.Vx = 0; b.Vz = 0; b.StompCd = HlTune.StompCd;   // reviewer F6: the cooldown runs from the tell (a stagger, Blackout or Decoy keeps it)
                Emit(HlEv.WalkerStompTell, b.Id, p.Idx, b.X, b.Y, b.Z, HlTune.StompTell, Grade.None, HlTune.StompR);
                return true;
            }
            if (b.SprintCd <= 0 && sees && !b.Flanking && ((dist >= HlTune.SprintLo && dist <= HlTune.SprintHi) || (IsCamping(p) && dist > Move.WalkerEngage + CampSprintGap)))
            {
                b.State = EState.Sprint; b.T = HlTune.SprintTell + HlTune.SprintTime; b.Vx = 0; b.Vz = 0; b.SprintCd = b.Elite ? HlTune.SprintCdElite : HlTune.SprintCd;   // F6, as the stomp
                Emit(HlEv.WalkerSprintTell, b.Id, p.Idx, b.X, b.Y, b.Z, HlTune.SprintTell, Grade.None, p.X, p.Y, p.Z);
                return true;
            }
            return false;
        }

        /// <summary>GDD-D146 view hook: the walker paws the ground before a sprint (its back strip flares).</summary>
        public static bool SprintTelling(Enemy e) => e.Kind == EnemyKind.Walker && e.State == EState.Sprint && e.T > HlTune.SprintTime;
        /// <summary>GDD-D146 view hook: the walker is running.</summary>
        public static bool Sprinting(Enemy e) => e.Kind == EnemyKind.Walker && e.State == EState.Sprint && e.T <= HlTune.SprintTime;
    }
}
