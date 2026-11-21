using System;
using System.Collections.Generic;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    // One guarded site's alert state (GDD-D129, build plan slice 3): its guards stand at their posts until one sees a mech (GuardSight) or a
    // mech fires within GuardHear of one; the alert spreads to this site's guards and no other; while it holds, a response drone drops
    // every ResponseEvery seconds (at most ResponseCap alive, ResponseLo to ResponseHi metres from the site's centre); after QuietAfter seconds
    // with no sight, no gunfire and no hit the site is quiet again and its guards stand down where they are. The Strike's sites and the
    // Convoy's stops are Garrisons; the objective code (RaidStrike, RaidConvoy) adds them and reads Alerts and Alerted.
    public sealed class Garrison
    {
        public int Id;
        public float X, Z;                 // the site's centre: the response lands round it
        public bool Alerted;
        public float Calm, RespT;          // seconds since the last sight, gunfire or hit; seconds to the next response drone
        public int Alerts;                 // alerts raised so far (a second alert at one site is the Strike's double response)
        public int RespCount;                  // response drones called by the current alert (RaidGarrison caps them at MissionTune.ResponseMax)
        public float Mul = 1f;             // the objective's response scale: the rate and the cap both multiply by it (the Strike sets 2 on a second alert)
    }

    public sealed partial class Enemy
    {
        // Guard state (RaidGarrison); all default, and hashed only for a guard or a response drone, so every other raid hashes as before.
        public int Site = -1;              // the Garrison this enemy guards (-1 none)
        public int Post;                   // its post index at the site (the objective's own meaning)
        public bool Alerted;               // a guard that has been called up: it hunts like any enemy
        public float GuardHp;              // its health last tick (a drop is a hit)
        public int RespOf = -1;            // the Garrison this enemy is a response drone of (-1 none)
    }

    public sealed partial class Raid
    {
        public readonly List<Garrison> Garrisons = new List<Garrison>();

        public MissionTune Tune => Spec.Tune;

        /// <summary>Adds a guarded site centred at (x, z) metres; returns it.</summary>
        public Garrison AddGarrison(float x, float z)
        {
            var g = new Garrison { Id = Garrisons.Count, X = x, Z = z };
            Garrisons.Add(g);
            return g;
        }

        /// <summary>Puts a guard of a site on its post: it lands at once (no drop-in), standing on the floor at (x, y, z) metres, and does nothing until the site is alerted.</summary>
        public Enemy AddGuard(Garrison g, EnemyKind kind, bool elite, float x, float y, float z, int post = 0)
        {
            var e = dropIn(kind, elite, x, z, y);
            e.Dropping = false; e.Y = y + (kind == EnemyKind.Drone ? HlTune.DroneHover : 0f); e.Vy = 0;
            e.Site = g.Id; e.Post = post; e.GuardHp = e.Hp; e.Alerted = g.Alerted;   // a guard added to an alerted site is up at once
            return e;
        }

        int garrEv;   // Events.Count at the start of this Step: the events after it are this tick's
        bool heavyThisTick(int mech)
        {
            for (int i = garrEv; i < Events.Count; i++) if (Events[i].Type == HlEv.Heavy && Events[i].A == mech) return true;   // a heavy blow is gunfire too (Heavy fires on a press, not a held button)
            return false;
        }

        /// <summary>Steam may hide a mech from a guard's eyes (slice 8, RaidHazards.steamHides: not from a guard within SteamSeeR); gunfire is still heard.</summary>
        bool hiddenFromGuards(Mech m, Enemy guard) => steamHides(m, guard);

        // Once a tick, after the objective: sight, gunfire and hits raise the alert, quiet lowers it, an alerted site calls its response.
        void updateGarrisons(float dt)
        {
            var T = Tune;
            float sight2 = T.GuardSight * T.GuardSight, hear2 = T.GuardHear * T.GuardHear;
            foreach (var g in Garrisons)
            {
                int cause = -1;
                foreach (var e in Enemies)
                {
                    if (e.Site != g.Id || e.Dropping) continue;
                    if (!e.Alive) { if (e.GuardHp > 0) { if (cause < 0) cause = 2; e.GuardHp = 0; } continue; }   // killed in one blow this tick (a corpse stays listed until the end of Step): a hit all the same
                    if (e.Hp < e.GuardHp - 1e-4f && cause < 0) cause = 2;   // hit
                    e.GuardHp = e.Hp;
                    if (e.Off > 0) continue;                                 // a shut-off guard neither sees nor hears
                    foreach (var m in Mechs)
                    {
                        if (m.Dead) continue;
                        float d2 = Dist2(e.X, e.Z, m.X, m.Z);
                        if ((m.Firing || m.Beaming || heavyThisTick(m.Idx)) && d2 <= hear2 && cause < 0) cause = 1;   // gunfire
                        if (d2 <= sight2 && !hiddenFromGuards(m, e) && Los(e.X, e.CentreY, e.Z, m.X, m.Y + Move.ChestY, m.Z)) { cause = 0; }   // sight outranks the others
                    }
                }
                if (cause >= 0)
                {
                    g.Calm = 0;
                    if (!g.Alerted) alertSite(g, cause);
                }
                else if (g.Alerted && (g.Calm += dt) >= T.QuietAfter) quietSite(g);
                if (g.Alerted) updateResponse(g, dt);
            }
        }

        // The alert reaches this site's guards only.
        void alertSite(Garrison g, int cause)
        {
            g.Alerted = true; g.Alerts++; g.Calm = 0; g.RespCount = 0; g.RespT = Tune.ResponseEvery / g.Mul;
            foreach (var e in Enemies) if (e.Alive && e.Site == g.Id) e.Alerted = true;
            Emit(HlEv.SiteAlert, g.Id, cause, g.X, 0, g.Z, g.Alerts);
        }

        void quietSite(Garrison g)
        {
            g.Alerted = false; g.Calm = 0;
            foreach (var e in Enemies) if (e.Alive && e.Site == g.Id) e.Alerted = false;
            Emit(HlEv.SiteQuiet, g.Id, 0, g.X, 0, g.Z);
        }

        // One drone every ResponseEvery seconds while the site is alerted and under its cap; the clock waits while the cap is full.
        void updateResponse(Garrison g, float dt)
        {
            var T = Tune;
            int alive = 0; foreach (var e in Enemies) if (e.Alive && e.RespOf == g.Id) alive++;
            if (alive >= (int)Math.Round(T.ResponseCap * g.Mul) || g.RespCount >= T.ResponseMax) return;
            if ((g.RespT -= dt) > 0) return;
            g.RespT = T.ResponseEvery / g.Mul;
            int n = pickAroundSite(g, T.ResponseLo, T.ResponseHi);
            if (n < 0) return;
            var d = dropIn(EnemyKind.Drone, false, Nav.NX[n], Nav.NZ[n], Nav.NY[n]);
            d.RespOf = g.Id; g.RespCount++;
            Emit(HlEv.ResponseDrop, d.Id, g.Id, d.X, Nav.NY[n], d.Z);
        }

        // A standable node lo to hi metres from the site's centre, drawn from the raid's own stream (a raid with no garrison never reaches this).
        int pickAroundSite(Garrison g, float lo, float hi)
        {
            cands.Clear();
            for (int n = 0; n < Nav.Count; n++)
            {
                if (!Nav.Alive[n]) continue;
                float d2 = Dist2(Nav.NX[n], Nav.NZ[n], g.X, g.Z);
                if (d2 >= lo * lo && d2 <= hi * hi) cands.Add(n);
            }
            return cands.Count > 0 ? cands[Rng.Range(0, cands.Count)] : -1;
        }

        void HashGarrisons(ref StateHasher h)
        {
            if (Garrisons.Count == 0) return;
            h.U(0x6A22); h.U((ulong)Garrisons.Count);
            foreach (var g in Garrisons) { h.F(g.X); h.F(g.Z); h.B(g.Alerted); h.F(g.Calm); h.F(g.RespT); h.U((ulong)g.Alerts); h.F(g.Mul); if (g.RespCount > 0) h.U((ulong)g.RespCount); }
        }
    }
}
