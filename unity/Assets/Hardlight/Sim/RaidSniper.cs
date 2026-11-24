using System;
using Metr0niks.Core;
using System.Collections.Generic;

namespace Hardlight.Sim
{
    // The rooftop sniper (GDD-D66; the GDD's Bounty sniper). It stands on top of a chunk with a line of sight to a mech, tells with a
    // red laser that tracks the mech and then locks, and fires one hard shot at the locked point. It hops to another perch when a mech
    // comes close, when it has had no sight for a while, or on a timer; if its perch chunk breaks it falls (damage and a stun) and then
    // looks for a new one. Counters: break the perch, a Blackout (it shuts off on its perch), a Ping (revealed and
    // marked), a dash across the locked point. sim.js: the Bounty sniper has no port; the numbers are the GDD's, cut to the district.
    public sealed partial class Raid
    {
        // Where a sniper could stand: a chunk top with its footprint on solid ground and the body's height clear above it.
        struct Perch { public int Chunk; public float X, Y, Z; }
        readonly List<Perch> perches = new List<Perch>();
        static readonly int[] PerchDx = { 0, 3, -3, 0, 0, 3, 3, -3, -3 }, PerchDz = { 0, 0, 0, 3, -3, 3, -3, 3, -3 };

        // Every perch within the sniper's range of the mech that has a line of sight to it, apart from `exclude`'s chunk.
        void gatherPerches(Mech target, int excludeChunk, float hi = HlRoster.SniperRangeHi, Enemy self = null)
        {
            perches.Clear();
            float lo2 = HlRoster.SniperRangeLo * HlRoster.SniperRangeLo, hi2 = hi * hi;
            float cx = target.X, cz = target.Z, cy = target.Y + Move.ChestY, r = HlRoster.SniperRadius, h = HlRoster.SniperHeight;
            var g = District.Grid;
            foreach (var c in District.Chunks)
            {
                if (c.State != ChunkState.Standing || c.Id == excludeChunk) continue;
                if (c.Kind != ChunkKind.Block && c.Kind != ChunkKind.Span) continue;
                int top = c.MaxY + 1;
                if (top < 6) continue;                                         // a roof, not a street-level slab
                float dx = c.CentreX - cx, dz = c.CentreZ - cz, d2 = dx * dx + dz * dz;
                if (d2 > (hi + 6) * (hi + 6) || d2 < (HlRoster.SniperRangeLo - 6) * (HlRoster.SniperRangeLo - 6)) continue;
                int best = -1; float bestDot = -2f, bx = 0, bz = 0;
                for (int k = 0; k < PerchDx.Length; k++)
                {
                    int px = (int)Math.Floor(c.CentreX) + PerchDx[k], pz = (int)Math.Floor(c.CentreZ) + PerchDz[k];
                    if (!g.InBounds(px, c.MaxY, pz) || District.ChunkOf[g.Index(px, c.MaxY, pz)] != c.Id) continue;   // the cell under its feet is this chunk's
                    float fx = px + 0.5f, fz = pz + 0.5f;
                    if (Blocked(fx, fz, top, r, h) || FloorAt(fx, fz, r, top) != top) continue;                     // room to stand, and flat
                    if (OnHallRoof(fx, fz, top)) continue;                                                           // RaidInteriors (GDD-D202): a hall's roof is never a perch
                    float ex = cx - fx, ez = cz - fz, el = (float)Math.Sqrt(ex * ex + ez * ez);
                    if (el * el < lo2 || el * el > hi2) continue;
                    if (!Los(fx, top + h * 0.8f, fz, cx, cy, cz)) continue;
                    float dot = el > 1e-3f ? (PerchDx[k] * ex + PerchDz[k] * ez) / el : 0f;                          // the roof edge nearest the mech
                    if (dot > bestDot) { bestDot = dot; best = k; bx = fx; bz = fz; }
                }
                if (best >= 0) perches.Add(new Perch { Chunk = c.Id, X = bx, Y = top, Z = bz });
            }
            preferFreePerches(self);
        }

        // Each sniper takes its own roof: perches another living sniper stands on, hops to or drops onto are dropped from the list while any free one
        // is left; with none free the full list stays (a repeat only when the perches run out). No RNG draw, so a replay agrees.
        void preferFreePerches(Enemy self)
        {
            if (perches.Count < 2) return;
            bool any = false;
            foreach (var o in Enemies) if (o != self && o.Alive && o.Kind == EnemyKind.Sniper && o.Host == 0) { any = true; break; }
            if (!any) return;
            int free = 0;
            for (int i = 0; i < perches.Count; i++) if (!perchTaken(perches[i].Chunk, self)) free++;
            if (free == 0 || free == perches.Count) return;
            perches.RemoveAll(q => perchTaken(q.Chunk, self));
        }

        bool perchTaken(int chunk, Enemy self)
        {
            foreach (var o in Enemies)
            {
                if (o == self || !o.Alive || o.Kind != EnemyKind.Sniper || o.Host != 0) continue;
                if (o.Perch == chunk) return true;
                if (o.Perch < 0 && o.Dropping)   // still falling onto its roof: the chunk below it
                    for (int y = (int)Math.Floor(o.Y); y >= 0; y--)
                    {
                        var c = District.ChunkAtCell((int)Math.Floor(o.X), y, (int)Math.Floor(o.Z));
                        if (c != null) { if (c.Id == chunk) return true; break; }
                    }
            }
            return false;
        }

        // A random living mech to hunt, picked on the raid's one RNG.
        Mech sniperTarget()
        {
            int living = 0; foreach (var q in Mechs) if (!q.Dead) living++;
            if (living == 0) return null;
            int pick = Rng.Range(0, living);
            foreach (var q in Mechs) if (!q.Dead && pick-- == 0) return q;
            return null;
        }

        // Wave placement: on a roof edge in sight of a living mech; with none to be found, from the street.
        void spawnSniper()
        {
            var t = sniperTarget();
            if (t == null) return;
            gatherPerches(t, -1);
            if (perches.Count > 0)
            {
                var p = perches[Rng.Range(0, perches.Count)];
                dephase(dropIn(EnemyKind.Sniper, false, p.X, p.Z, p.Y));
                return;
            }
            int n = pickSpawn(BandOf(Wave), true);
            if (n >= 0) dephase(dropIn(EnemyKind.Sniper, false, Nav.NX[n], Nav.NZ[n], Nav.NY[n]));
        }

        // GDD-D143 (kr0, 2026-11-20: "snipers keep coming until the boss dies"): in an Uplink raid's boss wave, while a boss is alive, the snipers are kept at
        // UplinkSniperCap: UplinkSniperRefill seconds after the count falls below it a new one drops onto a rooftop in sight of a mech (spawnSniper, so the
        // perch and the SniperShotGap spacing rules hold). The timer restarts whenever the field is full or no boss lives, so nothing comes after the boss dies.
        float refillT;
        void updateSniperRefill(float dt)
        {
            float every = Tune.UplinkSniperRefill;
            if (every <= 0f || Spec.Kind != RaidKind.Uplink || Wave != Rules.Waves.Length || State != RaidState.Playing) return;
            bool boss = false; int snipers = 0;
            foreach (var e in Enemies)
            {
                if (!e.Alive) continue;
                if (e.Kind == EnemyKind.Boss) boss = true;
                else if (e.Kind == EnemyKind.Sniper && e.Host == 0) snipers++;
            }
            foreach (int q in Queue) if (q == 3) snipers++;   // the wave's own snipers still to drop count against the cap
            if (!boss || snipers >= Tune.UplinkSniperCap) { refillT = every; return; }
            if ((refillT -= dt) > 0f) return;
            refillT = every;
            spawnSniper();
        }

        // Two snipers must not fire on one tick (a double shot the player cannot read). Each wave sniper's opening cooldown is pushed until its shot is
        // SniperShotGap from every other living sniper's; the same happens at every re-arm. No RNG draw, so a replay agrees. (An extra id-based opening
        // offset was tried and dropped: it changed the level-3 boss autopilot run for no gain, since the spacing already separates the openings.)
        public const float SniperShotGap = 0.25f;
        void dephase(Enemy s) { s.Cd = SpacedCd(s, s.Cd); }

        // The cooldown `cd` for `b`, pushed later in steps of SniperShotGap until its shot lands at least that far from every other living sniper's
        // (a sniper winding up fires in Wind seconds, one cooling down in Cd + SniperWind). Used at spawn and at every re-arm, so the re-arm jitter
        // cannot walk two snipers back onto one tick. No RNG draw, so a replay agrees.
        internal float SpacedCd(Enemy b, float cd)
        {
            for (int pass = 0; pass < 8; pass++)
            {
                bool hit = false;
                foreach (var o in Enemies)
                {
                    if (o == b || !o.Alive || o.Kind != EnemyKind.Sniper) continue;
                    float other = o.Wind > 0 ? o.Wind : o.Cd + HlRoster.SniperWind;
                    if (Math.Abs(other - (cd + HlRoster.SniperWind)) < SniperShotGap) { cd += SniperShotGap; hit = true; }
                }
                if (!hit) break;
            }
            return cd;
        }

        // Gravity on a body that does not walk. Tracks the height it began a fall from; on touching down after a real fall
        // it takes the fall damage and a stun, and its perch is forgotten.
        void sniperBody(Enemy b, float dt)
        {
            if (b.Host != 0) return;   // GDD-D133: a seated Warden rider is carried (RaidWarden.placeParts)
            float y0 = b.Y; bool g = true;
            MoveBody(ref b.X, ref b.Y, ref b.Z, ref b.Vy, ref g, 0, 0, b.R, b.H, Move.Gravity, dt);
            if (!g) { b.FallFrom = Math.Max(b.FallFrom, y0); return; }
            if (b.FallFrom <= 0) { b.YankBy = 0; return; }   // GDD-D170 (4): a yank that left it on its feet is no fall
            float drop = b.FallFrom - b.Y; b.FallFrom = 0;
            bool rider = b.Slot >= 0; b.Slot = -1;   // GDD-D133: an unseated Warden rider takes the flat fall (no stun bonus on its own fall)
            int credit = b.Perch >= 0 && b.Perch < District.Chunks.Count ? District.Chunks[b.Perch].LastBy : -1;
            int yank = b.YankBy - 1; b.YankBy = 0;   // GDD-D170 (4): yanked off by a mag-winch pulse: a flat fall, the winch pilot's
            b.Perch = -1; b.Wind = 0; b.JumpIn = HlRoster.SniperRetry;
            if (drop < HlRoster.SniperFallMin) return;
            Emit(HlEv.SniperFell, b.Id, 0, b.X, b.Y, b.Z, HlRoster.SniperFallDmg);
            if (yank >= 0)
            {
                float stag = b.Stag; b.Stag = 0;   // no stun multiplier on the fall, even inside the winch's own stun
                hitEnemy(b, HlRoster.SniperFallDmg, yank, HitKind.Collapse, Metr0niks.Core.Grade.None);
                b.Stag = Math.Max(stag, HlRoster.SniperStun);
                return;
            }
            if (!rider) b.Stag = HlRoster.SniperStun;
            hitEnemy(b, HlRoster.SniperFallDmg, credit, HitKind.Collapse, Metr0niks.Core.Grade.None);
            if (rider) b.Stag = HlRoster.SniperStun;
        }

        void sniperAI(Enemy b, float dt)
        {
            if (b.Host != 0) { riderAI(b, dt); return; }   // GDD-D133 (RaidWarden): seated on a Warden's platform
            if (b.State == EState.Jump) { stepHop(b, dt); return; }
            sniperBody(b, dt);
            if (b.FallFrom > 0 || b.Stag > 0) { b.Wind = 0; return; }   // falling, or just landed hard
            var p = PerchMech(b.X, b.Z) ?? nearestPlayer(b.X, b.Z);   // GDD-D183 (EX-3): at the dock a sniper takes a pilot on the crane deck first
            if (p == null) return;
            float ex = b.X, ey = b.Y + b.H * 0.8f, ez = b.Z;
            float dx = p.X - b.X, dz = p.Z - b.Z, dist = (float)Math.Sqrt(dx * dx + dz * dz);
            float cy = p.Y + Move.ChestY;
            bool sees = dist < HlRoster.SniperSight && Los(ex, ey, ez, p.X, cy, p.Z);
            b.Head = AngTo(b.Head, DetMath.Atan2(dx, dz), 6f, dt);
            b.Cd -= dt * (b.Overclocked ? Rules.EnemyOverclockMul : 1f); b.JumpIn -= dt;
            if (sees) b.T = 0; else b.T += dt;                                   // T: seconds without sight of a mech
            bool winding = b.Wind > 0, near = dist < HlRoster.SniperNearHop;
            b.Retry -= dt;
            // QA-1: it must commit. Two leaps without a shot, or 15 s as one of the last enemies without one, and it comes down to the street and closes in.
            if (b.Marked && !winding) b.Idle += dt;
            if (b.Hops >= HlRoster.SniperMaxHops || b.Idle >= HlRoster.SniperCommitAfter) b.Street = true;
            if (b.Street && !winding && !sees)
            {
                if (b.Perch < 0 && b.Idle >= HlRoster.SniperRedeployAfter) { b.Idle = 0; b.Hops = 0; b.Street = false; redeploy(b, pickSpawn(0, true)); return; }
                if (b.Perch >= 0 && b.Retry <= 0) { if (comeDown(b, p)) return; b.Retry = HlRoster.SniperRetry; }
            }
            bool wantHop = !b.Street && (b.Perch < 0 ? b.JumpIn <= 0 : (near || b.T >= HlRoster.SniperBlindHop || (b.JumpIn <= 0 && !winding) || (b.Marked && !winding && dist > HlRoster.SniperMarkedHi)));
            if (wantHop && b.Retry <= 0)
            {
                if (tryHop(b, p)) return;
                b.Retry = HlRoster.SniperRetry;
            }
            if (b.T >= (b.Marked ? HlRoster.SniperMarkedGiveUp : HlRoster.SniperGiveUp) && comeDown(b, p)) return;     // no sight and no roof to hop to: it fights from the street
            if (!winding)
            {
                if (sees && b.Cd <= 0)
                {
                    float spaced = SpacedCd(b, 0f);   // GDD-D143: a sniper that comes back into sight waits for its shot to clear every other's (the spawn and re-arm spacing alone left two shots on one tick)
                    if (spaced > 0f) { b.Cd = spaced; return; }
                    b.Wind = HlRoster.SniperWind; b.Ax = p.X; b.Ay = cy; b.Az = p.Z;
                    Emit(HlEv.SniperTell, b.Id, 0, ex, ey, ez, HlRoster.SniperWind);
                }
                return;
            }
            if (!sees) { b.Wind = 0; b.Cd = SpacedCd(b, 0.6f); Emit(HlEv.SniperTell, b.Id, 1, ex, ey, ez, 0); return; }   // lost it: the laser goes dark
            float was = b.Wind; b.Wind -= dt;
            if (b.Wind > HlRoster.SniperLockAt) { b.Ax = p.X; b.Ay = cy; b.Az = p.Z; }                            // the laser still follows the mech
            else if (was > HlRoster.SniperLockAt) Emit(HlEv.SniperLock, b.Id, 0, ex, ey, ez, 0, Metr0niks.Core.Grade.None, b.Ax, b.Ay, b.Az);
            if (b.Wind > 0) return;
            b.Wind = 0;
            b.Cd = SpacedCd(b, (LevelNo >= HlRoster.SniperHardFrom ? HlRoster.SniperEveryHard : HlRoster.SniperEvery) * (0.9f + Rng.Float() * 0.2f));
            fireSniper(b, ex, ey, ez);
        }

        // One shot at the locked point. A wall in the way stops it. A mech still inside SniperHitR of the point is hit.
        void fireSniper(Enemy b, float ex, float ey, float ez)
        {
            float dx = b.Ax - ex, dy = b.Ay - ey, dz = b.Az - ez, len = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (len < 1e-3f) return;
            float ux = dx / len, uy = dy / len, uz = dz / len, end = len;
            if (District.Ray(ex, ey, ez, ux, uy, uz, len, out _, out _, out _, out float wd) && wd < len - 0.5f) end = wd;
            float tx = ex + ux * end, ty = ey + uy * end, tz = ez + uz * end;
            bool hit = false, blocked = end < len;
            b.Hops = 0; b.Idle = 0; b.Street = false; float dmg = HlRoster.SniperDmg * b.DmgMul;
            if (!blocked)
                foreach (var q in Mechs)
                {
                    if (q.Dead) continue;
                    float mx = q.X - tx, my = q.Y + Move.ChestY - ty, mz = q.Z - tz;
                    if (mx * mx + my * my + mz * mz > HlRoster.SniperHitR * HlRoster.SniperHitR) continue;
                    hitMech(q, dmg, 0, tx, ty, tz); hit = true;
                }
            Emit(HlEv.SniperShot, b.Id, hit ? 1 : 0, ex, ey, ez, dmg, Metr0niks.Core.Grade.None, tx, ty, tz);
        }

        // A sniper that has gone SniperGiveUp seconds without sight of a mech and has no roof to hop to drops into the street at a spot a mech can
        // see, so a wave can always be finished (the GDD: a sniper that finds no roof fights from the street). False when there is no such spot.
        bool comeDown(Enemy b, Mech p)
        {
            perchNodes.Clear();
            float lo2 = HlRoster.SniperStreetLo * HlRoster.SniperStreetLo, hi2 = HlRoster.SniperStreetHi * HlRoster.SniperStreetHi;
            for (int n = 0; n < Nav.Count; n++)
            {
                if (!Nav.Alive[n] || Math.Abs(Nav.NY[n] - p.Y) > 6) continue;
                float d2 = Dist2(Nav.NX[n], Nav.NZ[n], p.X, p.Z);
                if (d2 < lo2 || d2 > hi2) continue;
                if (Los(Nav.NX[n] + 0.5f, Nav.NY[n] + HlRoster.SniperHeight * 0.8f, Nav.NZ[n] + 0.5f, p.X, p.Y + Move.ChestY, p.Z)) perchNodes.Add(n);
            }
            if (perchNodes.Count == 0) { b.T = (b.Marked ? HlRoster.SniperMarkedGiveUp : HlRoster.SniperGiveUp) - (b.Marked ? 1f : 3f); return false; }   // nothing in sight of the mech: look again in 3 s (1 s when marked)
            int pick = perchNodes[Rng.Range(0, perchNodes.Count)];
            b.X = Nav.NX[pick]; b.Z = Nav.NZ[pick]; b.Y = Nav.NY[pick] + HlTune.DropHeight * 0.4f;
            if (Level.Interiors.Any) b.Y = Math.Max(Nav.NY[pick], CapDropY(b.X, b.Z, b.Y, b.H, b.R));   // RaidInteriors (GDD-D202)
            b.Dropping = true; b.Vy = 0; b.Perch = -1; b.Retry = 0; b.Wind = 0; b.T = 0; b.FallFrom = 0; b.JumpIn = HlRoster.SniperRetry; b.State = EState.Hunt;
            Emit(HlEv.EnemySpawn, b.Id, (int)b.Kind, b.X, Nav.NY[pick], b.Z, 0);
            return true;
        }
        readonly List<int> perchNodes = new List<int>();

        // Leap to another perch in sight of the mech. False when there is none. It crouches first (the tell), then leaps; a perch
        // further than SniperLeapMax is reached by several leaps over other roofs. In the air or crouching it does not shoot, and any hit lands.
        bool tryHop(Enemy b, Mech p)
        {
            gatherPerches(p, b.Perch, b.Marked ? HlRoster.SniperMarkedHi : HlRoster.SniperRangeHi, b);
            perches.RemoveAll(q => !ChainReaches(b.X, b.Y, b.Z, q.X, q.Y, q.Z));   // a far perch with no roof chain within SniperLeapMax is no perch for this sniper
            if (perches.Count == 0) return false;
            var to = perches[Rng.Range(0, perches.Count)];
            b.Hops++; b.State = EState.Jump; b.Wind = 0; b.Vy = 0; b.FallFrom = 0; b.T = 0; b.Perch = to.Chunk;
            b.FinX = to.X; b.FinY = to.Y; b.FinZ = to.Z;
            b.Crouch = HlRoster.SniperCrouch;
            Emit(HlEv.SniperCrouch, b.Id, 0, b.X, b.Y, b.Z, HlRoster.SniperCrouch, Metr0niks.Core.Grade.None, to.X, to.Y, to.Z);
            return true;
        }

        // Where the next leap lands: the final perch when it is within reach, else the roof within reach that gets nearest to it. False when neither
        // exists: a leap never exceeds SniperLeapMax (the old last line made one long leap of 50.9 m on the hand-made Undercity).
        bool nextLeg(float x, float y, float z, float finX, float finY, float finZ, out float cx, out float cz, out float cy)
        {
            float dFin = (float)Math.Sqrt(Dist2(x, z, finX, finZ));
            cx = finX; cz = finZ; cy = finY;
            if (dFin <= HlRoster.SniperLeapMax && finY - y <= HlRoster.SniperLeapRise) return true;
            float best = dFin - 6f, lm2 = HlRoster.SniperLeapMax * HlRoster.SniperLeapMax; bool found = false;
            foreach (var c in District.Chunks)
            {
                if (c.State != ChunkState.Standing || (c.Kind != ChunkKind.Block && c.Kind != ChunkKind.Span) || c.MaxY + 1 < 6) continue;
                if (Dist2(c.CentreX, c.CentreZ, x, z) > lm2 || Dist2(c.CentreX, c.CentreZ, x, z) < 36f) continue;
                if (c.MaxY + 1 - y > HlRoster.SniperLeapRise) continue;
                float dd = (float)Math.Sqrt(Dist2(c.CentreX, c.CentreZ, finX, finZ));
                if (dd >= best || !standOn(c, out var o) || Dist2(o.X, o.Z, x, z) > lm2) continue;   // the landing spot, not only the roof's centre, is within the leap max
                best = dd; found = true; cx = o.X; cz = o.Z; cy = o.Y;
            }
            return found;
        }

        // True when a sniper at (x, y, z) reaches the perch by leaps that are each within SniperLeapMax (the legs nearer the perch every time, so it ends).
        internal bool ChainReaches(float x, float y, float z, float tx, float ty, float tz)
        {
            for (int leg = 0; leg < 24; leg++)
            {
                if (!nextLeg(x, y, z, tx, ty, tz, out float cx, out float cz, out float cy)) return false;
                if (Dist2(cx, cz, tx, tz) < 0.25f) return true;
                x = cx; z = cz; y = cy;
            }
            return false;
        }

        void planLeg(Enemy b)
        {
            if (nextLeg(b.X, b.Y, b.Z, b.FinX, b.FinY, b.FinZ, out float cx, out float cz, out float cy)) { b.Cx = cx; b.Cz = cz; b.Aux = cy; return; }
            // no roof within reach on the way (the chain was cut after the perch was chosen): stay where it is, as if this were the last leg
            b.FinX = b.X; b.FinY = b.Y; b.FinZ = b.Z; b.Cx = b.X; b.Cz = b.Z; b.Aux = b.Y;
        }

        // The centre-most spot on a chunk's top where the sniper has room to stand.
        bool standOn(Chunk c, out Perch o)
        {
            o = default;
            int top = c.MaxY + 1; var g = District.Grid;
            for (int k = 0; k < PerchDx.Length; k++)
            {
                int px = (int)Math.Floor(c.CentreX) + PerchDx[k], pz = (int)Math.Floor(c.CentreZ) + PerchDz[k];
                if (!g.InBounds(px, c.MaxY, pz) || District.ChunkOf[g.Index(px, c.MaxY, pz)] != c.Id) continue;
                float fx = px + 0.5f, fz = pz + 0.5f;
                if (Blocked(fx, fz, top, HlRoster.SniperRadius, HlRoster.SniperHeight) || FloorAt(fx, fz, HlRoster.SniperRadius, top) != top || OnHallRoof(fx, fz, top)) continue;
                o = new Perch { Chunk = c.Id, X = fx, Y = top, Z = fz };
                return true;
            }
            return false;
        }

        void launchLeg(Enemy b)
        {
            planLeg(b);
            b.Ax = b.X; b.Ay = b.Y; b.Az = b.Z; b.T = HlRoster.SniperHopTime;
            Emit(HlEv.SniperHop, b.Id, 0, b.X, b.Y, b.Z, HlRoster.SniperHopTime, Metr0niks.Core.Grade.None, b.Cx, b.Aux, b.Cz);
        }

        void stepHop(Enemy b, float dt)
        {
            if (b.Crouch > 0)                                                   // squatting for the leap: the tell
            {
                if ((b.Crouch -= dt) > 0) return;
                b.Crouch = 0; launchLeg(b); return;
            }
            b.T -= dt;
            float f = 1f - Math.Max(0f, b.T) / HlRoster.SniperHopTime;
            b.X = b.Ax + (b.Cx - b.Ax) * f; b.Z = b.Az + (b.Cz - b.Az) * f;
            b.Y = b.Ay + (b.Aux - b.Ay) * f + 4f * HlRoster.SniperHopArc * f * (1f - f);   // a parabola: up, over, down
            if (b.T > 0) return;
            b.X = b.Cx; b.Z = b.Cz; b.Y = b.Aux; b.Vy = 0;
            bool last = Dist2(b.X, b.Z, b.FinX, b.FinZ) < 0.25f;
            Emit(HlEv.SniperLand, b.Id, last ? 1 : 0, b.X, b.Y, b.Z);
            if (!last) { b.Crouch = HlRoster.SniperChain; return; }               // another roof on the way: a short squat, then the next leap
            b.State = EState.Hunt;
            b.JumpIn = Rng.Range(HlRoster.SniperHopMin, HlRoster.SniperHopMax);
            b.Cd = Math.Max(b.Cd, 0.8f);
            Emit(HlEv.EnemyLanded, b.Id, (int)b.Kind, b.X, b.Y, b.Z);
        }
    }
}
