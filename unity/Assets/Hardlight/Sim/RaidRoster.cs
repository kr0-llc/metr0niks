using System;
using System.Collections.Generic;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    // What the rooftop sniper, tick drone, Bulwark and boss share (HlRoster): scrap and Bandwidth by kind, the landing hook,
    // what dies with a boss, and where a boss may land. The enemies themselves are in RaidSniper, RaidTick, RaidBulwark
    // and RaidBoss.
    public sealed partial class Raid
    {
        // A tick pack mid-drop: how many are still to land, the pack's centre and which one is next (hashed while it lasts).
        int packLeft, packIdx; float packX, packY, packZ;

        static void ScrapRange(EnemyKind kind, out int lo, out int hi)
        {
            switch (kind)
            {
                case EnemyKind.Drone: lo = HlTune.DroneScrapMin; hi = HlTune.DroneScrapMax; break;
                case EnemyKind.Sniper: lo = HlRoster.SniperScrapMin; hi = HlRoster.SniperScrapMax; break;
                case EnemyKind.Tick: lo = HlRoster.TickScrapMin; hi = HlRoster.TickScrapMax; break;
                case EnemyKind.Bulwark: lo = HlRoster.BulwarkScrapMin; hi = HlRoster.BulwarkScrapMax; break;
                case EnemyKind.Boss: lo = HlRoster.BossScrapMin; hi = HlRoster.BossScrapMax; break;
                default: lo = HlTune.WalkerScrapMin; hi = HlTune.WalkerScrapMax; break;
            }
        }

        public static float KillBandwidth(EnemyKind kind)
        {
            switch (kind)
            {
                case EnemyKind.Drone: return HlTune.BwDrone;
                case EnemyKind.Sniper: return HlTune.BwSniper;
                case EnemyKind.Tick: return HlTune.BwTick;
                case EnemyKind.Bulwark: return HlTune.BwBulwark;
                case EnemyKind.Boss: return HlTune.BwBoss;
                default: return HlTune.BwWalker;
            }
        }

        // A drop-in touched down (stepDrop): the sniper learns its perch, the boss begins phase 1.
        void landRoster(Enemy b)
        {
            if (b.Kind == EnemyKind.Sniper)
            {
                b.Perch = chunkUnder(b);
                b.JumpIn = Rng.Range(HlRoster.SniperHopMin, HlRoster.SniperHopMax);
            }
            else if (b.Kind == EnemyKind.Boss && b.W != null) landWarden(b);   // GDD-D133 (RaidWarden)
            else if (b.Kind == EnemyKind.Boss)
            {
                b.Phase = 1; b.Aux = HlRoster.BossSlamEvery * 0.5f; b.BlockCd = HlRoster.BlockFirst; b.ThrowCd = HlRoster.ThrowFirst; b.SmashCd = HlRoster.SmashFirst;   // GDD-D119: the first smash no sooner than SmashFirst   // GDD-D105: the first block BlockFirst after it lands
                b.Dread = true; b.QuakeCd = HlRoster.QuakeRingFirst; b.LeapCd = HlRoster.LeapFirst; b.Quaking = false; b.Volley = 0; b.HurlCd = HlRoster.HurlFirst; b.CallCd = HlRoster.CallFirst; b.Calling = false;   // GDD-D147: the hurl and the drone call   // kr0 2026-11-18: the dread kit is live from the landing
                if (b.Deck3 && (b.DeckStep == 0 || b.DeckStep == DeckOpen || b.DeckStep == DeckLanded)) { b.SmashCd = HlRoster.DeckStreetSmashFirst; b.Cd = Math.Max(b.Cd, HlRoster.DeckStreetSmashFirst); }   // GDD-D134: no deck, it opens with a ground smash no sooner than 3 s; ridden down (DeckStep 0, re-landing), the same 3 s guard covers the 2.5 s core punish window
                Emit(HlEv.BossPhase, b.Id, 1, b.X, b.Y, b.Z, b.Hp / b.MaxHp);
            }
        }

        // The chunk a body stands on (its feet's cell), or -1 for none.
        int chunkUnder(Enemy b)
        {
            var c = District.ChunkAtCell((int)Math.Floor(b.X), (int)Math.Floor(b.Y - 0.5f), (int)Math.Floor(b.Z));
            return c != null ? c.Id : -1;
        }

        // What dies with an enemy of the roster (called by killBot): a boss takes the tick swarm it called with it.
        void rosterDown(Enemy b)
        {
            if (b.Kind == EnemyKind.Sniper) { b.Wind = 0; return; }
            if (b.Kind != EnemyKind.Boss) return;
            if (b.W != null) wardenDown(b);   // GDD-D133: seated riders drop and fight on; its parts and ticks go below
            if (b.Grip != 0) dropHeld(b);   // the held drone falls and fights on
            foreach (var t in Enemies)
            {
                if (!t.Alive || t.Owner != b.Id) continue;
                t.Alive = false; t.Hp = 0;
                if (t.Kind != EnemyKind.Part) Emit(HlEv.BossWipe, t.Id, b.Id, t.X, t.CentreY, t.Z, 0, Grade.None, b.X, b.CentreY, b.Z);   // GDD-D221: it dies with the boss (views only)
                Emit(HlEv.EnemyKilled, t.Id, (int)t.Kind, t.X, t.CentreY, t.Z, 0, Grade.None);
            }
            Emit(HlEv.BossDown, b.Id, 0, b.X, b.CentreY, b.Z, b.Phase);
        }

        // A node the boss fits on: wave placement tries a few picks for one whose 7 m footprint and full height are clear.
        // An Elite's drop-in: a node it fits with a route to a mech over nodes it fits (up to 12 picks, then the first). A pick that already fits draws nothing extra.
        const int EliteTries = 12;
        int pickEliteSpawn(int band)
        {
            if (band > 0 && atPoint() && ChargeBossId == 0 && BossLandNode >= 0) return BossLandNode;   // GDD-D116: an Elite in the boss slot takes the marked spot too
            if (band > 0 && atPoint()) { BodyOf(EnemyKind.Walker, true, out float er, out float eh); int pn = pickPointLanding(er, eh); if (pn >= 0) return pn; }   // GDD-D105: wave 5's Elite lands by the terminal like the boss
            int first = -1;
            for (int tries = 0; tries < EliteTries; tries++)
            {
                int n = pickSpawn(band, true);
                if (n < 0) continue;
                if (first < 0) first = n;
                if (EliteRouteOk(n)) return n;
            }
            return nearestEliteFit(first, band);
        }

        // 2026-11-16: when none of the picks fit (band 5 seed 4: the band's sight set is all podium-prop nodes no Elite fits), the nearest node to the first pick
        // that is in the band, outside the zone, fits the Elite and has an Elite route. No draw, so a raid whose picks fit is unchanged.
        int nearestEliteFit(int first, int band)
        {
            if (first < 0) return first;
            int best = -1; float bd = float.MaxValue;
            for (int n = 0; n < Nav.Count; n++)
            {
                if (!Nav.Alive[n] || !InBand(band, n) || nearZone(n) || !Nav.Fits(n, Nav.FitElite)) continue;
                float d = Dist2(Nav.NX[n], Nav.NZ[n], Nav.NX[first], Nav.NZ[first]);
                if (d >= bd || !EliteRouteOk(n)) continue;
                best = n; bd = d;
            }
            return best >= 0 ? best : first;
        }

        int pickEliteNear()
        {
            int first = -1;
            for (int tries = 0; tries < EliteTries; tries++)
            {
                int n = pickNear(true);
                if (n < 0) continue;
                if (first < 0) first = n;
                if (EliteRouteOk(n)) return n;
            }
            return first;
        }

        /// <summary>Diagnostics only (a test sets it; never read by a rule): one line per boss spawn candidate, its fit inputs and result.</summary>
        internal static System.Action<string> BossTrace;
        int pickBossSpawn()
        {
            if (atPoint() && ChargeBossId == 0 && BossLandNode >= 0) return BossLandNode;   // GDD-D116: the spot fixed (and marked) at the activation
            if (atPoint()) { int pn = pickPointLanding(HlRoster.BossRadius, Move.BossHeight); if (pn >= 0) return pn; }   // GDD-D105: wave 5's boss lands by the terminal, never on it
            int first = -1, clear = -1;   // clear: the first draw whose body fits even if the boss's flow does not reach it (better than a wall)
            for (int tries = 0; tries < 12; tries++)
            {
                int n = pickSpawn(BandOf(Wave), true);
                if (n < 0) continue;
                if (first < 0) first = n;
                if (clear < 0 && !Blocked(Nav.NX[n], Nav.NZ[n], Nav.NY[n], HlRoster.BossRadius, Move.BossHeight)) clear = n;
                if (BossTrace != null) BossTrace($"draw {tries} node {n} at {Nav.NX[n]},{Nav.NY[n]},{Nav.NZ[n]} blocked {Blocked(Nav.NX[n], Nav.NZ[n], Nav.NY[n], HlRoster.BossRadius, Move.BossHeight)} route {BossRouteOk(n)} tick {Tick} goals {goals.Count} navN {Nav.Count}");
                if (!Blocked(Nav.NX[n], Nav.NZ[n], Nav.NY[n], HlRoster.BossRadius, Move.BossHeight) && BossRouteOk(n)) return n;
            }
            // GDD-D196: on the hand-made Undercity the 12 random draws can all miss a band whose fitting nodes are rare (band 4, the overpass), and the
            // boss then dropped into a wall. Only after the draws fail: the first node of the band, scanning on from the first draw, whose whole body fits.
            if (first >= 0)
                for (int i = 1; i < Nav.Count; i++)
                {
                    int n = (first + i) % Nav.Count;
                    if (Nav.Alive[n] && InBand(BandOf(Wave), n) && !Blocked(Nav.NX[n], Nav.NZ[n], Nav.NY[n], HlRoster.BossRadius, Move.BossHeight) && BossRouteOk(n)) { BossTrace?.Invoke($"scan picked {n} at {Nav.NX[n]},{Nav.NY[n]},{Nav.NZ[n]}"); return n; }
                }
            BossTrace?.Invoke($"no fit: first {first} clear {clear}");
            return clear >= 0 ? clear : first;
        }

        // The boss dropped in again close to a mech (the straggler recall): a node pickNear finds whose footprint and full height are clear.
        int pickBossNear()
        {
            int first = -1;
            for (int tries = 0; tries < 12; tries++)
            {
                int n = pickNear(true);
                if (n < 0) continue;
                if (first < 0) first = n;
                if (!Blocked(Nav.NX[n], Nav.NZ[n], Nav.NY[n], HlRoster.BossRadius, Move.BossHeight) && BossRouteOk(n)) return n;
            }
            return first;
        }
    }
}
