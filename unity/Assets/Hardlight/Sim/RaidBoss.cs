using System;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    // The wave-3 boss (GDD-D51 Juggernaut, GDD-D71), scaled to this district: 2.5 mech heights, a 7 m body that fits a street. It takes
    // the Elite's slot from level 3 (RulesProfile.Bosses). Three phases, set by its health:
    //   1  armoured charge: a tell, then a plowing run; half damage from the minigun and shotgun.
    //   2  (two thirds health) pillar-grab slam: it picks a pillar near a mech, tells, and tears out that pillar and its partner, which
    //      drops the span they hold through the usual collapse rules. Weak points open after each slam: hits count double, armour ignored.
    //   3  (half health since kr0 2026-11-18; a third before) enraged: faster, shorter cooldowns, and it calls a tick swarm now and every BossSwarmEvery seconds;
    //      a charge chains into the ground smash and a throw is a volley of two.
    // kr0 2026-11-18 ("much more terrifying"), once it lands (Dread): from phase 2 a quake ring (a 34 m shockwave, jump or dash), and in every phase a leap slam
    // at a mech 16 to 42 m away (a fixed red ring where it lands). The wave-3 Juggernaut's fallen span burns (RaidDeckBoss, updateWrecks).
    // It never takes pods, ignores a Decoy, is not knocked back, and a Perfect heavy staggers it as usual (which cancels a charge or a slam).
    // GDD-D105: in every phase it folds its super-arm into a shield (a tell, then a hold) BlockFirst after it lands and every BlockEvery after;
    // every second block reflects shots as red bolts, and when the block drops its chest core opens for CoreTime (the slam's weak-point window).
    public sealed partial class Raid
    {
        int[] capOf;   // pillar chunk id -> the cap beam that stands on it (0 none); built on first use, never changes

        void ensureCaps()
        {
            if (capOf != null) return;
            capOf = new int[District.Chunks.Count];
            foreach (var c in District.Chunks)
                if (c.Kind == ChunkKind.Cap) foreach (int pid in c.Holds) if (pid < capOf.Length) capOf[pid] = c.Id;
        }

        void bossAI(Enemy b, float dt)
        {
            if (b.Phase == 0) { b.Phase = 1; }
            if (b.DeckStep != 0 && deckAI(b, dt)) return;   // GDD-D134 (RaidDeckBoss): holding its span, then the road smash
            float hp = b.Hp / b.MaxHp;
            if (b.Phase < 3 && hp <= HlRoster.BossPhase3 && !b.Deck3) enterPhase(b, 3, hp);   // GDD-D134: the wave-3 Juggernaut has no phase 3
            else if (b.Phase < 2 && hp <= (b.Deck3 ? HlRoster.DeckPhase2 : HlRoster.BossPhase2)) enterPhase(b, 2, hp);
            bool rage = b.Phase >= 3;
            float sm = rage ? HlRoster.BossEnrageSpeed : 1f;
            // GDD-D147: against a camping mech its waits run faster; reviewer F4: only when that mech is the one it fights (the leap and the smash: its
            // nearest mech; the hurl: a camper within the hurl's reach), never because a partner stands still somewhere else
            bool dreadOn = b.Dread && !b.Deck3;
            float cw = dreadOn && IsCamping(nearestPlayer(b.X, b.Z)) ? HlRoster.CampWaitMul : 1f;
            float cwh = dreadOn && camperInHurlReach(b) ? HlRoster.CampWaitMul : 1f;
            b.Cd -= dt; b.Aux -= dt; b.Swarm -= dt; b.ThrowCd -= dt; b.SmashCd -= dt * cw;
            if (b.Dread) { b.QuakeCd -= dt; b.LeapCd -= dt * cw; b.HurlCd -= dt * cwh; b.CallCd -= dt; }   // kr0 2026-11-18: the quake ring and the leap slam; GDD-D147: the hurl and the call
            if (b.Dread) shoulderClock(b, dt);   // GDD-D147 (7) (RaidShoulder): the closeness count and the bash's cooldown
            if (b.Quaking && b.State != EState.Roar) b.Quaking = false;      // a Blackout knocked the quake ring's tell down
            if (b.Calling && b.State != EState.Roar) b.Calling = false;      // ... or the drone call's roar
            b.BlockCd -= dt;                                           // GDD-D105: counted from each block's start, the block itself included
            // GDD-D134: ridden down, its SmashCd still holds the first landing's SmashFirst (4 s; it never ran on the deck), so it reads 3 s after this
            // landing at SmashFirst - DeckStreetSmashFirst: the guard ends there (no new clock, nothing hashed changes once it is back to 0)
            if (b.DeckStep == DeckLanded && b.SmashCd <= HlRoster.SmashFirst - HlRoster.DeckStreetSmashFirst) b.DeckStep = 0;
            if (b.State == EState.Block) { bossBlock(b, dt); return; }
            if (b.State == EState.Tell)
            {
                b.Head = AngTo(b.Head, DetMath.Atan2(b.Cx, b.Cz), 12, dt);
                if ((b.T -= dt) <= 0) { b.State = EState.Charge; b.T = HlRoster.BossCharge; b.HitDone = false; b.Retry = 0; Emit(HlEv.WalkerCharge, b.Id, 0, b.X, b.Y, b.Z); }
                Fall(b, dt); return;
            }
            if (b.State == EState.Charge) { bossCharge(b, dt, sm, rage); return; }
            if (b.State == EState.Recover) { Fall(b, dt); if ((b.T -= dt) <= 0) b.State = EState.Hunt; return; }
            if (b.State == EState.Roar)
            {
                Fall(b, dt);
                if ((b.T -= dt) <= 0) { if (b.Quaking) doQuakeRing(b); else if (b.Calling) { callDrones(b); b.State = EState.Hunt; } else { callSwarm(b); b.State = EState.Hunt; } }
                return;
            }
            if (b.State == EState.Jump) { bossLeapCrouch(b, dt); return; }   // kr0 2026-11-18: the leap's crouch (the flight runs in updateBot)
            if (b.State == EState.Smash) { bossSmashTell(b, dt); return; }
            if (b.State == EState.Grab) { bossGrab(b, dt); return; }
            if (b.State == EState.Throw) { bossThrowTell(b, dt); return; }
            if (b.State == EState.Hurl) { bossHurlTell(b, dt); return; }   // GDD-D147: the rubble hurl's tell
            if (b.State == EState.Slam)
            {
                float tx = b.Ax - b.X, tz = b.Az - b.Z;
                b.Head = AngTo(b.Head, DetMath.Atan2(tx, tz), 4f, dt);
                Fall(b, dt);
                if ((b.T -= dt) <= 0) doSlam(b);
                return;
            }
            if (b.Dread && shoulderStep(b, dt, rage)) return;   // GDD-D147 (7) (RaidShoulder): from its walk only, the shoulder drop's tell and the bash
            var p = nearestPlayer(b.X, b.Z);
            if (p == null) { Fall(b, dt); return; }
            float dx = p.X - b.X, dz = p.Z - b.Z, dist = (float)Math.Sqrt(dx * dx + dz * dz);
            bool sees = dist < Move.DroneSight * 1.2f && Math.Abs(p.Y - b.Y) < 6 && Los(b.X, b.Y + b.H * .5f, b.Z, p.X, p.Y + Move.ChestY, p.Z);
            if (rage && b.Swarm <= 0 && swarmAlive(b) < HlRoster.BossSwarmMax)
            {
                b.State = EState.Roar; b.T = HlRoster.BossRoar; b.Quaking = false; b.Calling = false;
                Emit(HlEv.BossTell, b.Id, 3, b.X, b.Y, b.Z, HlRoster.BossRoar);
                return;
            }
            if (b.Dread && !b.Deck3 && b.DeckStep == 0 && b.CallCd <= 0 && calledAlive(b) < HlRoster.CallMax)
            {   // GDD-D147: the drone call: a roar, then CallSize riot drones land round it
                b.State = EState.Roar; b.T = HlRoster.CallTell; b.Calling = true; b.Quaking = false; b.Vx = 0; b.Vz = 0;
                b.CallCd = rage ? HlRoster.CallEveryRage : HlRoster.CallEvery;
                Emit(HlEv.BossTell, b.Id, 6, b.X, b.Y, b.Z, HlRoster.CallTell);
                return;
            }
            if (b.BlockCd <= 0 && b.Weak <= 0 && b.DeckStep != DeckOpen) { startBlock(b, rage); return; }   // GDD-D105: never during a charge or a slam, nor while the core is already open
            if (b.Dread && b.Phase >= HlRoster.QuakeRingPhase && b.QuakeCd <= 0 && b.DeckStep == 0 && startQuakeRing(b, rage)) return;   // kr0 2026-11-18: the quake ring
            Chunk inReach = null; bool looked = false;   // GDD-D119: the pillar slam stays preferred when a pillar is in reach
            if (b.Phase >= 2 && b.Aux <= 0)
            {
                var pillar = inReach = slamTarget(b, p); looked = true;
                if (pillar != null)
                {
                    b.State = EState.Slam; b.T = HlRoster.BossSlamTell; b.Perch = pillar.Id;
                    b.Ax = pillar.CentreX; b.Ay = pillar.CentreY; b.Az = pillar.CentreZ;
                    Emit(HlEv.BossTell, b.Id, 2, b.X, b.Y, b.Z, HlRoster.BossSlamTell, Grade.None, b.Ax, b.Ay, b.Az);
                    return;
                }
                b.Aux = 0.5f;   // nothing to grab yet: look again shortly
            }
            bool opening = b.DeckStep == DeckOpen;   // GDD-D134 fallback: no deck, it opens with a ground smash (street under the deck: pillars in reach everywhere)
            if (opening && b.DeckT >= HlRoster.DeckStreetSmashFirst + HlRoster.DeckStreetOpenWindow) { b.DeckStep = 0; opening = false; }   // no mech in the smash's range: it fights as usual
            if (b.SmashCd <= 0 && (opening || (looked ? inReach : slamTarget(b, p)) == null) && startSmash(b)) { b.DeckStep = 0; return; }   // GDD-D119: no pillar in reach: the ground smash
            if (b.Dread && !opening && b.LeapCd <= 0 && startLeap(b)) return;   // kr0 2026-11-18: the leap slam at a mech 16 to 42 m away (the wave-3 boss: from the end of its 3 s guard)
            if (b.Dread && !b.Deck3 && b.DeckStep == 0 && b.HurlCd <= 0 && startHurl(b, rage)) return;   // GDD-D147: the rubble hurl at a mech 30 to 70 m away (a camper from 12 m)
            if (!opening && b.DeckStep != DeckLanded && b.ThrowCd <= 0 && startGrab(b)) return;     // GDD-D111: after the roar, block and slam checks, before the charge tell
            if (!opening && b.DeckStep != DeckLanded && sees && dist < HlRoster.BossTellRange && b.Cd <= 0)
            {
                b.State = EState.Tell; b.T = HlRoster.BossTell; b.Cx = dx / dist; b.Cz = dz / dist;
                Emit(HlEv.WalkerTell, b.Id, 0, b.X, b.Y, b.Z);
                Emit(HlEv.BossTell, b.Id, 1, b.X, b.Y, b.Z, HlRoster.BossTell);
                return;
            }
            if (dist > 45f && BossIsolated(b))
            {   // QA run 3: no route this body fits leads to the mechs from here (the walker route runs under a deck or an overhang): drop in again near them
                if ((b.Iso += dt) >= 1.5f)
                {   // only to a spot with a route, and not again for 10 s: a mech under a deck has none, and the boss must not hop around it
                    int to = pickBossNear(); b.Iso = -10f;
                    if (BossRouteOk(to)) { redeploy(b, to); if (b.Dropping) return; }
                }
            }
            else b.Iso = Math.Min(0f, b.Iso) < 0 ? Math.Min(0f, b.Iso + dt) : Math.Max(0, b.Iso - dt);
            float gx = p.X, gz = p.Z;
            if (!sees || dist > 14)
            {
                int nx = NextNode(b);
                if (nx >= 0) { gx = Nav.NX[nx]; gz = Nav.NZ[nx]; }
            }
            float mx = gx - b.X, mz = gz - b.Z, ml = (float)Math.Sqrt(mx * mx + mz * mz);
            if (ml > .05f)
            {
                float th = DetMath.Atan2(mx, mz);
                b.Head = AngTo(b.Head, th, HlRoster.BossTurn, dt);
                float fw = Math.Max(0, DetMath.Cos(DetMath.Atan2(DetMath.Sin(th - b.Head), DetMath.Cos(th - b.Head))));
                float spd = bossSpeed(b, p, dist, rage);
                b.Vx = DetMath.Sin(b.Head) * spd * fw; b.Vz = DetMath.Cos(b.Head) * spd * fw;
            }
            else { b.Vx *= .8f; b.Vz *= .8f; }
            bool g = true;
            MoveBody(ref b.X, ref b.Y, ref b.Z, ref b.Vy, ref g, b.Vx * dt, b.Vz * dt, b.R, b.H, Move.Gravity, dt);
        }

        /// <summary>GDD-D110: the Juggernaut's walking speed: BossSpeed (5.46 m/s), x1.35 when the nearest mech is over BossGallopFrom (30 m) away, x1.25 enraged, never past BossMaxSpeed
        /// and never past the nearest mech's own top speed (but never under its walk), so a mech on foot is caught by its mistakes whatever its weight.</summary>
        internal float bossSpeed(Enemy b, Mech p, float nearest, bool rage)
        {
            float v = HlRoster.BossSpeed;
            if (nearest > HlRoster.BossGallopFrom) v *= HlRoster.BossGallop;
            if (rage) v *= HlRoster.BossEnrageSpeed;
            v = Math.Min(v, HlRoster.BossMaxSpeed);
            float top = MechSpeed * p.Stats.TopSpeedMul;
            return Math.Max(HlRoster.BossSpeed, Math.Min(v, top));
        }

        void enterPhase(Enemy b, int phase, float hp)
        {
            b.Phase = phase;
            if (phase == 2) b.Aux = 1f;
            if (phase == 3) { b.Swarm = 0; b.Cd = Math.Min(b.Cd, 0.5f); }
            Emit(HlEv.BossPhase, b.Id, phase, b.X, b.Y, b.Z, hp);
        }

        // The plowing run: it keeps its heading, rams a mech once, and breaks what is in its way (up to three blows) without stopping.
        void bossCharge(Enemy b, float dt, float sm, bool rage)
        {
            b.Head = DetMath.Atan2(b.Cx, b.Cz);
            bool g = true; float speed = HlRoster.BossChargeSpeed * sm;
            int bl = MoveBody(ref b.X, ref b.Y, ref b.Z, ref b.Vy, ref g, b.Cx * speed * dt, b.Cz * speed * dt, b.R, b.H, Move.Gravity, dt);
            float reach = b.R + Move.MechRadius + .3f;
            foreach (var q in Mechs)
            {
                if (q.Dead || b.HitDone || Math.Abs(q.Y - b.Y) > 8 || Dist2(q.X, q.Z, b.X, b.Z) >= reach * reach) continue;
                b.HitDone = true;
                hitMech(q, HlRoster.BossDmg * b.DmgMul, 1, q.X, q.Y + Move.ChestY, q.Z);
                if (!q.Stats.Immune) { q.ShoveT = 0.3f; q.ShoveX = b.Cx * HlRoster.BossShove / 0.3f; q.ShoveZ = b.Cz * HlRoster.BossShove / 0.3f; }
            }
            if (bl != 0)
            {
                for (int k = 0; k < 2; k++)
                    if (District.Ray(b.X, b.Y + (k == 0 ? 2f : b.H * 0.4f), b.Z, b.Cx, 0, b.Cz, b.R + 2f, out int hx, out int hy, out int hz, out _))
                    { District.Damage(hx, hy, hz, HlRoster.BossPlow, -1); break; }
                b.Retry++;
            }
            if (b.HitDone || b.Retry >= 3 || (b.T -= dt) <= 0)
            {
                b.State = EState.Recover; b.T = HlRoster.BossRecover; b.Cd = HlRoster.BossCooldown * (rage ? HlRoster.BossEnrageCooldown : 1f);
                if (b.Phase >= HlRoster.ChainPhase && b.Dread && !b.Deck3 && HlRoster.EnrageChain && b.DeckStep == 0) startSmash(b);   // GDD-D147: from phase 2 (kr0 2026-11-18: enraged only) the charge chains into the ground smash's tell (a mech in its 8 to 22 m)
            }
        }

        // The standing pillar the boss will tear out: within reach of the boss, nearest to a mech within threatening range, its cap beam
        // still up, and never one that holds the span the boss is standing on.
        Chunk slamTarget(Enemy b, Mech p)
        {
            ensureCaps();
            var uc = District.ChunkAtCell((int)Math.Floor(b.X), (int)Math.Floor(b.Y - 0.5f), (int)Math.Floor(b.Z));
            var under = uc != null && uc.Kind == ChunkKind.Span ? uc : null;
            Chunk best = null; float bd = HlRoster.BossSlamMechRange * HlRoster.BossSlamMechRange, reach2 = HlRoster.BossSlamReach * HlRoster.BossSlamReach;
            foreach (var c in District.Chunks)
            {
                if (c.Kind != ChunkKind.Pillar || c.State != ChunkState.Standing || c.Id >= capOf.Length || capOf[c.Id] == 0) continue;
                if (District.Chunks[capOf[c.Id]].State != ChunkState.Standing) continue;
                if (Dist2(c.CentreX, c.CentreZ, b.X, b.Z) > reach2) continue;
                if (under != null && under.Holds.Contains(capOf[c.Id])) continue;
                float md = Dist2(c.CentreX, c.CentreZ, p.X, p.Z);
                if (md < bd) { bd = md; best = c; }
            }
            return best;
        }

        // The blow lands: the pillar and its partner under the same cap beam are torn out (the cap loses its support and creaks, and the
        // spans it holds follow), the ground shakes under the boss, and its weak points open.
        void doSlam(Enemy b)
        {
            ensureCaps();
            int broken = 0;
            var t = b.Perch >= 0 && b.Perch < District.Chunks.Count ? District.Chunks[b.Perch] : null;
            if (t != null && t.Kind == ChunkKind.Pillar && t.Id < capOf.Length && capOf[t.Id] != 0)
                foreach (int pid in District.Chunks[capOf[t.Id]].Holds)
                {
                    var pc = District.Chunks[pid];
                    if (pc.State != ChunkState.Standing) continue;
                    pc.LastBy = -1; District.Break(pc); broken++;
                }
            foreach (var q in Mechs)
                if (!q.Dead && Math.Abs(q.Y - b.Y) < 6 && Dist2(q.X, q.Z, b.X, b.Z) < HlRoster.BossStompR * HlRoster.BossStompR)
                    hitMech(q, HlRoster.BossStompDmg * b.DmgMul, 1, q.X, q.Y, q.Z);
            b.Perch = -1; b.Aux = HlRoster.BossSlamEvery; b.Weak = HlRoster.BossWeakTime;
            b.State = EState.Recover; b.T = HlRoster.BossRecover * 2f; b.Cd = Math.Max(b.Cd, HlRoster.BossCooldown * 0.5f);
            Emit(HlEv.BossSlam, b.Id, broken, b.Ax, b.Ay, b.Az);
            Emit(HlEv.BossWeak, b.Id, 0, b.X, b.CentreY, b.Z, HlRoster.BossWeakTime);
        }

        // ---- GDD-D105: the shield block. The super-arm folds into a shield over BlockTell (nothing stopped yet), then holds BlockHold: hits
        // from its front BlockHalfAngle are stopped (bossBlocks), from the sides and back they land as usual. It stands and turns slowly to the
        // nearest mech. Every RicochetEvery-th block reflects. When the block drops the chest core opens for CoreTime.

        void startBlock(Enemy b, bool rage)
        {
            b.State = EState.Block; b.T = HlRoster.BlockTell; b.Guard = false; b.Blocks++; b.BoltKills = 0;   // GDD-D263: the mob-kill cap is per block
            b.Ricochet = b.Blocks % HlRoster.RicochetEvery == 0;
            b.BlockCd = rage ? HlRoster.BlockEveryEnraged : HlRoster.BlockEvery;
            b.Vx = 0; b.Vz = 0;
            Emit(HlEv.BossBlockTell, b.Id, b.Ricochet ? 1 : 0, b.X, b.Y, b.Z, HlRoster.BlockTell);
        }

        void bossBlock(Enemy b, float dt)
        {
            var p = nearestPlayer(b.X, b.Z);
            if (p != null) b.Head = AngTo(b.Head, DetMath.Atan2(p.X - b.X, p.Z - b.Z), HlRoster.BlockTurn, dt);
            b.Vx = 0; b.Vz = 0; Fall(b, dt);
            if (b.Guard || (b.T -= dt) > 0) return;      // the hold itself counts down in bossClock, in real time
            b.Guard = true; b.T = HlRoster.BlockHold;
            Emit(HlEv.BossBlockUp, b.Id, b.Ricochet ? 1 : 0, b.X, b.Y, b.Z, HlRoster.BlockHold);
        }

        // Every tick, before the stagger and Blackout early returns (review round 1): the core window (Weak) and the block's hold count down in
        // real time, so the core is open exactly CoreTime and a hold lasts exactly BlockHold. A stagger or a Blackout breaks a block (the tell or
        // the hold) without opening the core (architect's call, 2026-11-13); only the hold running out or a Perfect into the shield opens it.
        void bossClock(Enemy b, float dt)
        {
            if (b.Weak > 0) b.Weak = Math.Max(0, b.Weak - dt);
            if (b.Grip != 0 && (b.Stag > 0 || b.Off > 0)) breakGrip(b, b.Off > 0 ? 2 : 1);   // GDD-D111: a Perfect stagger or a Blackout lets the drone go
            shoulderCancel(b);   // GDD-D147 (7): a stagger or a Blackout knocks the shoulder drop's tell down
            if (b.State != EState.Block) return;
            if (b.Stag > 0 || b.Off > 0) { breakBlock(b); return; }
            if (b.Guard && (b.T -= dt) <= 0) dropBlock(b, -1);
        }

        // A stagger or a Blackout knocks the block down: no core window. BossBlockDrop with B -2 and V 0.
        void breakBlock(Enemy b)
        {
            b.State = EState.Hunt; b.Guard = false; b.T = 0;
            Emit(HlEv.BossBlockDrop, b.Id, -2, b.X, b.CentreY, b.Z, 0f);
        }

        // The block drops (it ran out, or a Perfect heavy into the shield by mech `by`): the vents over the chest core open for CoreTime.
        void dropBlock(Enemy b, int by)
        {
            b.State = EState.Hunt; b.Guard = false; b.T = 0;
            b.Weak = Math.Max(b.Weak, HlRoster.CoreTime);
            Emit(HlEv.BossBlockDrop, b.Id, by, b.X, b.CentreY, b.Z, HlRoster.CoreTime);
            Emit(HlEv.BossWeak, b.Id, 1, b.X, b.CentreY, b.Z, HlRoster.CoreTime);
        }

        // True when the raised shield stops this hit (no damage, no stagger). shot: the hit's damage after the shooter's side of the damage
        // order (power, upgrade, Overclock, grade). A collapse is never stopped. A Perfect heavy into the shield is not stopped either: its
        // damage goes through, it staggers as usual, and dropAfter asks the caller to drop the block once the hit has landed.
        // On a ricochet block a stopped gun shot from a mech flies back at that mech (ricochet).
        bool bossBlocks(Enemy e, int by, HitKind kind, Grade grade, float shot, out bool dropAfter)
        {
            dropAfter = false;
            if (!e.Blocking || kind == HitKind.Collapse) return false;
            if (!hitSource(by, out float sx, out float sz)) return false;            // no known direction: not blocked
            if (!InArc(e, sx, sz, HlRoster.BlockHalfAngle)) return false;            // the sides and the back land as usual
            if (kind == HitKind.Heavy && grade == Grade.Perfect) { dropAfter = true; return false; }
            Emit(HlEv.ShieldBlock, e.Id, by, e.X, e.CentreY, e.Z);
            if (e.Ricochet && kind == HitKind.Light && by >= 0 && by < Mechs.Count && !Mechs[by].Dead) ricochet(e, Mechs[by], shot);
            return true;
        }

        // A stopped shot flies back from the shield at the shooter's chest as a red bolt (an Orb with Red): it deals the shot's damage minus
        // RicochetCut, rounded once, to the first living mech it reaches (the shooter, or a partner in its way), and dies on a wall. GDD-D263: it
        // also hits the first mob in its line (RaidEnemies.boltHitsMob). It flies RicochetSpeed in a straight line, so a dash or a strafe dodges it.
        void ricochet(Enemy e, Mech to, float shot)
        {
            float dmg = (float)Math.Round(shot * (1f - HlRoster.RicochetCut), MidpointRounding.AwayFromZero);   // rounded once, half up (as the TDD's other money and damage halves)
            if (dmg <= 0) return;
            float fx = DetMath.Sin(e.Head), fz = DetMath.Cos(e.Head), out_ = e.R + HlRoster.RicochetOut;
            float ox = e.X + fx * out_, oy = e.CentreY, oz = e.Z + fz * out_;
            float tx = to.X - ox, ty = to.Y + Move.ChestY - oy, tz = to.Z - oz, td = (float)Math.Sqrt(tx * tx + ty * ty + tz * tz);
            if (td < 1e-3f) return;
            float s = HlRoster.RicochetSpeed, ux = tx / td, uy = ty / td, uz = tz / td;
            // GDD-D128, reworked for GDD-D263 (kr0 2026-12-07: "it's like two streams now"): one spread, not fixed lines. The rounded damage is split in whole numbers
            // over m = min(n, damage) bolts (the first R mod m get one more), so a light shot never leaves a lopsided pair. The m bolts share a cone of RicochetConeDeg
            // round the line to the shooter, one even slot each, and each volley shifts every bolt inside its slot by a hashed jitter (the boss's volley count), so
            // a stream of stopped shots fills the cone instead of drawing the same lines. No more than RicochetMax red bolts of this boss alive (the rest is absorbed).
            int n = Math.Max(1, HlRoster.RicochetSpray), total = (int)dmg, alive = 0;
            int m = Math.Min(n, total);
            foreach (var o in Orbs) if (o.Red && o.From == e.Id) alive++;
            e.Sprays++;
            float slot = HlRoster.RicochetConeDeg / m;   // a lone bolt (m 1) flies at the shooter
            for (int k = 0; k < m; k++)
            {
                int part = total / m + (k < total % m ? 1 : 0);
                if (part <= 0 || alive >= HlRoster.RicochetMax) continue;
                float yawDeg = 0f;
                if (n > 1 && m > 1) yawDeg = -HlRoster.RicochetConeDeg * 0.5f + slot * (k + 0.5f) + (SprayJitter(e.Id, e.Sprays, k) - 0.5f) * slot * HlRoster.RicochetJitter;
                float bx = ux, bz = uz;
                if (yawDeg != 0f)
                {
                    float rad = yawDeg * (float)(Math.PI / 180.0), c = DetMath.Cos(rad), sn = DetMath.Sin(rad);
                    bx = ux * c + uz * sn; bz = -ux * sn + uz * c;
                }
                Orbs.Add(new Orb { X = ox, Y = oy, Z = oz, Vx = bx * s, Vy = uy * s, Vz = bz * s, Life = HlRoster.RicochetLife, Dmg = part, From = e.Id, Red = true, Shooter = to.Idx + 1 });
                alive++;
                Emit(HlEv.Ricochet, e.Id, to.Idx, ox, oy, oz, part, Grade.None, ox + bx * td, oy + uy * td, oz + bz * td);
            }
        }

        /// GDD-D263 spray jitter in [0, 1): an integer hash of the boss, its volley count and the bolt, so every co-op machine draws the same spread.
        internal static float SprayJitter(int boss, int volley, int bolt)
        {
            uint h = (uint)boss * 0x9E3779B1u ^ (uint)volley * 0x85EBCA77u ^ (uint)bolt * 0xC2B2AE3Du;
            h ^= h >> 15; h *= 0x2C1B3C6Du; h ^= h >> 12; h *= 0x297A2D39u; h ^= h >> 15;
            return (h & 0xFFFF) / 65536f;
        }

        // ---- GDD-D111: the drone grab and throw. The Juggernaut snatches a hovering drone with its super arm (Grab, GrabTime), holds it overhead with a red ring on the
        // ground where it will land (Throw, ThrowTell; the aim tracks the target until the last LobLock seconds, then locks), and releases it: the drone leaves the wave
        // as ammo (no scrap, Bandwidth or kill credit) and a Lob flies a ballistic arc. Mechs only take the burst. Shooting the held drone dead, a Perfect stagger and a
        // Blackout break the grip.

        // The throw's target: the nearest living mech ThrowMin to ThrowMax away on the floor plan, ties by the lower Idx (so co-op machines pick the same one). A mech
        // closer than ThrowMin is not a target but does not switch the throw off for a partner (EX-5).
        Mech throwTarget(Enemy b)
        {
            Mech best = null; float bd = float.MaxValue, lo2 = HlRoster.ThrowMin * HlRoster.ThrowMin, hi2 = HlRoster.ThrowMax * HlRoster.ThrowMax;
            foreach (var q in Mechs)
            {
                if (q.Dead) continue;
                float d2 = Dist2(q.X, q.Z, b.X, b.Z);
                if (d2 < lo2 || d2 > hi2 || d2 >= bd) continue;
                bd = d2; best = q;
            }
            return best;
        }

        // What it will grab (GDD-D174): a drone GrabLo to GrabHi above its feet or a plain walker on its floor (GrabWalkerLo to GrabWalkerHi), the nearest to the
        // boss on the floor plan within GrabReach; alive, not dropping, not shut off, not held; ties by the lower Id. Never the Riot Captain, a Bulwark, a sniper,
        // a tick, a boss or a Warden part, nor an unalerted garrison guard, nor a walker knocked back, seated on a Warden or on a mech's mag-winch (latched, stunned or yanked: no stealing a catch).
        Enemy grabbable(Enemy b)
        {
            Enemy best = null; float bd = HlRoster.GrabReach * HlRoster.GrabReach;
            foreach (var d in Enemies)
            {
                if (!d.Alive || d.Dropping || d.Off > 0 || d.OffFall || d.HeldBy != 0 || d.Thrown) continue;
                if (d.Site >= 0 && !d.Alerted) continue;   // GDD-D174 (review item 3): a garrison guard at its post (unalerted) is never grabbed
                float up = d.Y - b.Y;
                if (d.Kind == EnemyKind.Drone) { if (up < HlRoster.GrabLo || up > HlRoster.GrabHi) continue; }
                else if (d.Kind != EnemyKind.Walker || d.Elite || d.KnockT > 0 || d.Climbing || d.Host != 0 || d.WinchStun || d.YankBy != 0 || winched(d)
                         || up < HlRoster.GrabWalkerLo || up > HlRoster.GrabWalkerHi) continue;
                float d2 = Dist2(d.X, d.Z, b.X, b.Z);
                if (d2 > bd || (best != null && d2 >= bd)) continue;   // the list runs in Id order, so a tie keeps the lower Id
                bd = d2; best = d;
            }
            return best;
        }

        bool startGrab(Enemy b)
        {
            var t = throwTarget(b); if (t == null) return false;
            var d = grabbable(b); if (d == null) return false;
            b.State = EState.Grab; b.T = HlRoster.GrabTime; b.Grip = d.Id; d.HeldBy = b.Id; d.Wind = 0; b.Vx = 0; b.Vz = 0;
            if (d.Kind == EnemyKind.Walker)   // GDD-D174: a lifted walker drops its ram, sprint, stomp or tell and its pack role; if the grip breaks it lands and hunts afresh
            {
                d.State = EState.Hunt; d.T = 0; d.HitDone = false; d.Vx = 0; d.Vy = 0; d.Vz = 0;
                if (d.Pk != 0) packOff(d);
            }
            Emit(HlEv.BossGrab, b.Id, d.Id, d.X, d.Y, d.Z, HlRoster.GrabTime);
            return true;
        }

        bool winched(Enemy d)
        {
            foreach (var q in Mechs) if ((q.WinchOn == 1 || q.WinchOn == 3) && q.WinchId == d.Id) return true;
            return false;
        }

        Enemy gripOf(Enemy b)
        {
            if (b.Grip == 0) return null;
            foreach (var e in Enemies) if (e.Id == b.Grip) return e;
            return null;
        }

        // Where the held drone sits: over the boss's head, on the side of its super arm.
        void fistOf(Enemy b, out float x, out float y, out float z)
        {
            float fx = DetMath.Sin(b.Head), fz = DetMath.Cos(b.Head);
            x = b.X + fx * b.R * 0.6f; z = b.Z + fz * b.R * 0.6f; y = b.Y + b.H + 1.5f;
        }

        void bossGrab(Enemy b, float dt)
        {
            var d = gripOf(b);
            if (d == null || !d.Alive) { b.Grip = 0; b.State = EState.Hunt; return; }
            b.Vx = 0; b.Vz = 0; Fall(b, dt);
            b.Head = AngTo(b.Head, DetMath.Atan2(d.X - b.X, d.Z - b.Z), 8f, dt);
            float left = Math.Max(b.T, dt);                                  // the drone is drawn to the fist over what is left of the grab
            fistOf(b, out float fx, out float fy, out float fz);
            float k = Math.Min(1f, dt / left);
            d.X += (fx - d.X) * k; d.Y += (fy - d.Y) * k; d.Z += (fz - d.Z) * k; d.Vx = 0; d.Vy = 0; d.Vz = 0;
            if ((b.T -= dt) > 0) return;
            d.X = fx; d.Y = fy; d.Z = fz;
            b.State = EState.Throw; b.T = HlRoster.ThrowTell;
            aimThrow(b, true);
            Emit(HlEv.BossThrowTell, b.Id, 0, b.Ax, b.Ay, b.Az, HlRoster.ThrowTell);
        }

        // The aim: the target's position plus its velocity x LobLead x the flight time, on its floor. With no target in range the last aim stays.
        void aimThrow(Enemy b, bool first)
        {
            var t = throwTarget(b);
            if (t == null) { if (first) { b.Ax = b.X; b.Ay = b.Y; b.Az = b.Z; } return; }
            fistOf(b, out float fx, out float fy, out float fz);
            float range = (float)Math.Sqrt(Dist2(t.X, t.Z, fx, fz)), flight = Math.Max(HlRoster.LobFlightMin, Math.Min(HlRoster.LobFlightMax, range / HlRoster.LobSpeed));
            b.Ax = t.X + t.Vx * HlRoster.LobLead * flight; b.Az = t.Z + t.Vz * HlRoster.LobLead * flight; b.Ay = t.Y;
        }

        void bossThrowTell(Enemy b, float dt)
        {
            var d = gripOf(b);
            if (d == null || !d.Alive) { b.Grip = 0; b.State = EState.Hunt; return; }
            b.Vx = 0; b.Vz = 0; Fall(b, dt);
            if (b.T > HlRoster.LobLock) aimThrow(b, false);                  // the ring tracks the target until the last LobLock seconds
            b.Head = AngTo(b.Head, DetMath.Atan2(b.Ax - b.X, b.Az - b.Z), 6f, dt);
            fistOf(b, out float fx, out float fy, out float fz);
            d.X = fx; d.Y = fy; d.Z = fz; d.Vx = 0; d.Vy = 0; d.Vz = 0;
            if ((b.T -= dt) > 0) return;
            release(b, d);
        }

        float throwCooldown(Enemy b) => (b.Phase >= 3 ? HlRoster.ThrowEveryEnraged : HlRoster.ThrowEvery) * (LevelNo <= 1 ? HlRoster.ThrowLevel1Mul : 1f);

        // The throw: the drone leaves the wave as ammo and a Lob flies at the aim point.
        void release(Enemy b, Enemy d)
        {
            float x = d.X, y = d.Y, z = d.Z;
            float dx = b.Ax - x, dz = b.Az - z, range = (float)Math.Sqrt(dx * dx + dz * dz);
            float flight = Math.Max(HlRoster.LobFlightMin, Math.Min(HlRoster.LobFlightMax, range / HlRoster.LobSpeed));
            float g = HlRoster.LobGravity;
            Lobs.Add(new Lob { X = x, Y = y, Z = z, Vx = dx / flight, Vz = dz / flight, Vy = (b.Ay - y + 0.5f * g * flight * (flight + FixedClock.Dt)) / flight, T = flight, Dmg = HlRoster.LobDmgNear * b.DmgMul, From = b.Id, Ax = b.Ax, Az = b.Az });
            d.Alive = false; d.Hp = 0; d.Thrown = true; d.HeldBy = 0;        // spent as ammo: no scrap, Bandwidth or kill credit, no EnemyKilled
            b.Grip = 0; b.State = EState.Recover; b.T = HlRoster.ThrowRecover; b.ThrowCd = throwCooldown(b);
            if (b.Dread && b.Phase >= 3 && b.Volley + 1 < HlRoster.ThrowVolley) { b.Volley++; b.ThrowCd = HlRoster.ThrowVolleyGap; }   // kr0 2026-11-18: an enraged volley, the next grab right after
            else b.Volley = 0;
            Emit(HlEv.BossThrow, b.Id, d.Id, x, y, z, flight, Grade.None, b.Ax, b.Ay, b.Az);
        }

        // The held drone was shot dead (killBot): the grip breaks, the boss recovers and its throw cooldown starts over. The drone then dies as usual: it pays the
        // normal half even on a Perfect, like a shut-off unit (GDD-D174, EX-1/EX-2; killBot reads HeldBy before this clears it).
        void gripShot(Enemy d)
        {
            Enemy b = null; foreach (var e in Enemies) if (e.Alive && e.Grip == d.Id) { b = e; break; }
            d.HeldBy = 0;
            if (b == null) return;
            b.Grip = 0; b.State = EState.Recover; b.T = HlRoster.GripRecover; b.ThrowCd = throwCooldown(b); b.Volley = 0;
            Emit(HlEv.BossGripBreak, b.Id, d.Id, d.X, d.Y, d.Z, 0f);
        }

        // A Perfect stagger (1) or a Blackout (2) on the boss: the drone is let go and falls (it lands and fights on).
        void breakGrip(Enemy b, int why)
        {
            var d = gripOf(b);
            b.Grip = 0; b.ThrowCd = throwCooldown(b); b.Volley = 0;
            if (b.State == EState.Grab || b.State == EState.Throw) { b.State = EState.Hunt; b.T = 0; }
            if (d != null) { d.HeldBy = 0; d.Dropping = true; d.Vy = 0; gripFloor(b, d); Emit(HlEv.BossGripBreak, b.Id, d.Id, d.X, d.Y, d.Z, why); }
        }

        // The boss died holding it: the drone falls.
        void dropHeld(Enemy b)
        {
            var d = gripOf(b); b.Grip = 0;
            if (d != null) { d.HeldBy = 0; d.Dropping = true; d.Vy = 0; gripFloor(b, d); }
        }

        // GDD-D174 (EX-5): a walker let go from the fist falls from 17.75 m up and 2.2 m out, so a roof can be under it. If it would land more than GrabWalkerHi
        // above the boss's feet, it falls at the nearest column (square rings out from where it is, rows then columns: one fixed order) whose floor lies within
        // GrabWalkerLo..GrabWalkerHi of the boss's feet; none within GripFloorScan, at the boss's own spot. It still lands as a drop (the landing hit, D174).
        void gripFloor(Enemy b, Enemy d)
        {
            if (d.Kind == EnemyKind.Drone) return;
            float lo = b.Y + HlRoster.GrabWalkerLo, hi = b.Y + HlRoster.GrabWalkerHi;
            float f = FloorAt(d.X, d.Z, d.R, d.Y); if (f <= hi) return;
            int cx = (int)Math.Floor(d.X), cz = (int)Math.Floor(d.Z);
            for (int k = 1; k <= HlRoster.GripFloorScan; k++)
                for (int z = cz - k; z <= cz + k; z++)
                    for (int x = cx - k; x <= cx + k; x++)
                    {
                        if (Math.Abs(z - cz) != k && Math.Abs(x - cx) != k) continue;   // the ring only
                        float fx = x + 0.5f, fz = z + 0.5f, fl = FloorAt(fx, fz, d.R, d.Y);
                        if (fl < lo || fl > hi) continue;
                        d.X = fx; d.Z = fz; return;
                    }
            d.X = b.X; d.Z = b.Z;
        }

        // Thrown drones in flight: a ballistic arc to the aim point, a burst there (or on whatever solid it meets coming down). Mechs only; no map damage, no shove.
        void updateLobs(float dt)
        {
            for (int i = Lobs.Count - 1; i >= 0; i--)
            {
                var l = Lobs[i];
                l.Vy -= HlRoster.LobGravity * dt;
                l.X += l.Vx * dt; l.Y += l.Vy * dt; l.Z += l.Vz * dt; l.T -= dt;
                bool burst = l.T <= 0 || (l.Vy < 0 && District.Solid((int)Math.Floor(l.X), (int)Math.Floor(l.Y), (int)Math.Floor(l.Z)));
                if (!burst) { Lobs[i] = l; continue; }
                Lobs.RemoveAt(i);
                float near2 = HlRoster.LobNear * HlRoster.LobNear, far2 = HlRoster.LobFar * HlRoster.LobFar;
                foreach (var q in Mechs)
                {
                    if (q.Dead || Math.Abs(q.Y - l.Y) > HlTune.MechHeight) continue;
                    float d2 = Dist2(q.X, q.Z, l.X, l.Z);
                    if (d2 <= near2) hitMech(q, (float)Math.Round(l.Dmg), 0, l.X, l.Y, l.Z);   // both bursts round once, like every other damage number
                    else if (d2 <= far2) hitMech(q, (float)Math.Round(l.Dmg * HlRoster.LobDmgFar / HlRoster.LobDmgNear), 0, l.X, l.Y, l.Z);
                }
                Emit(HlEv.LobImpact, l.From, l.Slab ? 1 : 0, l.X, l.Y, l.Z, HlRoster.LobFar);   // B 1: a rubble slab (GDD-D147)
            }
        }

        // ---- GDD-D119: the ground fist smash. With no pillar in slam reach and a grounded mech SmashLo to SmashHi away, it rears up (SmashTell): the ring
        // SmashAhead in front of it toward that mech tracks it until the last SmashLock seconds, then locks. The fists come down: SmashDmg within SmashR of the
        // impact, chunks within SmashBreakR take SmashStruct, a shockwave (Quake) runs out to QuakeR for QuakeDmg to mechs on the ground, and the core opens SmashCore.

        // The smash's target: the nearest living grounded mech SmashLo to SmashHi away on the floor plan, ties by the lower Idx (co-op machines agree).
        Mech smashTarget(Enemy b)
        {
            Mech best = null; float bd = float.MaxValue, lo2 = HlRoster.SmashLo * HlRoster.SmashLo, hi2 = HlRoster.SmashHi * HlRoster.SmashHi;
            foreach (var q in Mechs)
            {
                if (q.Dead || !q.Grounded || Math.Abs(q.Y - b.Y) > 8f) continue;
                float d2 = Dist2(q.X, q.Z, b.X, b.Z);
                if (d2 < lo2 || d2 > hi2 || d2 >= bd) continue;
                bd = d2; best = q;
            }
            return best;
        }

        // The impact point: SmashAhead from the boss toward the mech, on the boss's floor.
        void aimSmash(Enemy b, Mech t)
        {
            float dx = t.X - b.X, dz = t.Z - b.Z, l = (float)Math.Sqrt(dx * dx + dz * dz);
            if (l < 1e-3f) { Forward(b.Head, out dx, out dz); l = 1f; }
            b.Ax = b.X + dx / l * HlRoster.SmashAhead; b.Az = b.Z + dz / l * HlRoster.SmashAhead; b.Ay = b.Y;
        }

        bool startSmash(Enemy b)
        {
            var t = smashTarget(b); if (t == null) return false;
            b.State = EState.Smash; b.T = HlRoster.SmashTell; b.Vx = 0; b.Vz = 0;
            aimSmash(b, t);
            Emit(HlEv.SmashTell, b.Id, t.Idx, b.Ax, b.Ay, b.Az, HlRoster.SmashTell);
            return true;
        }

        void bossSmashTell(Enemy b, float dt)
        {
            b.Vx = 0; b.Vz = 0; Fall(b, dt);
            float was = b.T;
            if (b.T > HlRoster.SmashLock) { var t = smashTarget(b); if (t != null) aimSmash(b, t); }   // the ring tracks the mech until the lock
            b.Head = AngTo(b.Head, Metr0niks.Core.DetMath.Atan2(b.Ax - b.X, b.Az - b.Z), 6f, dt);   // DetMath, not System.Math (detmath-ban)
            b.T -= dt;
            if (was > HlRoster.SmashLock && b.T <= HlRoster.SmashLock) Emit(HlEv.SmashTell, b.Id, -2, b.Ax, b.Ay, b.Az, b.T);   // locked
            if (b.T <= 0) doSmash(b);
        }

        void doSmash(Enemy b)
        {
            float x = b.Ax, y = b.Ay, z = b.Az; int hit = 0, mask = 0;
            for (int i = 0; i < Mechs.Count; i++)
            {
                var q = Mechs[i];
                if (q.Dead || Math.Abs(q.Y - y) > 6f || Dist2(q.X, q.Z, x, z) > HlRoster.SmashR * HlRoster.SmashR) continue;
                hitMech(q, HlRoster.SmashDmg * b.DmgMul, 1, q.X, q.Y, q.Z); hit++; if (i < 31) mask |= 1 << i;   // the blow's mechs are not hit again by the wave
            }
            smashChunks(x, y, z);
            Quakes.Add(new Quake { X = x, Y = y, Z = z, R = 0, Dmg = HlRoster.QuakeDmg * b.DmgMul, From = b.Id, Hit = mask, Max = HlRoster.QuakeR, Speed = HlRoster.QuakeSpeed });
            b.SmashCd = b.Phase >= 2 ? HlRoster.SmashEveryP2 : HlRoster.SmashEvery;
            b.Weak = Math.Max(b.Weak, HlRoster.SmashCore);
            b.State = EState.Recover; b.T = HlRoster.BossRecover; b.Cd = Math.Max(b.Cd, HlRoster.BossCooldown * 0.5f);
            Emit(HlEv.Smash, b.Id, hit, x, y, z, HlRoster.SmashR);
            Emit(HlEv.Shockwave, b.Id, 0, x, y, z, HlRoster.QuakeR, Grade.None, HlRoster.QuakeSpeed, HlRoster.QuakeDmg * b.DmgMul, 0);
            Emit(HlEv.BossWeak, b.Id, 2, b.X, b.CentreY, b.Z, HlRoster.SmashCore);
        }

        // Every standing chunk (not the ground) whose floor plan comes within SmashBreakR of the impact and that stands at the impact's floor takes SmashStruct.
        void smashChunks(float x, float y, float z)
        {
            float r2 = HlRoster.SmashBreakR * HlRoster.SmashBreakR; int W = District.Grid.W, D = District.Grid.D;
            for (int i = 0; i < District.Chunks.Count; i++)
            {
                var c = District.Chunks[i];
                if (c == null || c.Kind == ChunkKind.Ground || c.State != ChunkState.Standing || c.Cells.Count == 0) continue;
                if (c.MinY > y + 4f || c.MaxY + 1 < y) continue;
                float nx = Math.Max(c.MinX, Math.Min(x, c.MaxX + 1)), nz = Math.Max(c.MinZ, Math.Min(z, c.MaxZ + 1));
                if (Dist2(nx, nz, x, z) > r2) continue;
                int cell = c.Cells[0];
                District.Damage(cell % W, cell / (W * D), (cell / W) % D, HlRoster.SmashStruct, -1);
            }
        }

        // The shockwaves run out at their Speed to their Max (the smash's: QuakeSpeed to QuakeR); a living mech on the ground the ring passes takes its damage once.
        // A mech in the air as it passes is missed; so is a dashing mech, on the quake ring (Dash, kr0 2026-11-18).
        void updateQuakes(float dt)
        {
            for (int i = Quakes.Count - 1; i >= 0; i--)
            {
                var w = Quakes[i];
                float max = w.Max > 0 ? w.Max : HlRoster.QuakeR, sp = w.Speed > 0 ? w.Speed : HlRoster.QuakeSpeed;
                float r0 = w.R; w.R = Math.Min(max, w.R + sp * dt);
                for (int k = 0; k < Mechs.Count && k < 31; k++)
                {
                    var q = Mechs[k];
                    if ((w.Hit & (1 << k)) != 0 || q.Dead || !q.Grounded || Math.Abs(q.Y - w.Y) > 4f) continue;
                    if (w.Dash && q.DashT > 0) continue;
                    float d2 = Dist2(q.X, q.Z, w.X, w.Z);
                    if (d2 <= r0 * r0 || d2 > w.R * w.R) continue;
                    w.Hit |= 1 << k;
                    hitMech(q, (float)Math.Round(w.Dmg), 1, q.X, q.Y, q.Z);
                }
                if (w.R >= max) Quakes.RemoveAt(i); else Quakes[i] = w;
            }
        }

        // GDD-D116: the staged boss touches down on its marker: whoever stands under it takes the stomp (BossStompDmg within BossStompR, as the pillar slam's).
        void landingStomp(Enemy b)
        {
            float r = b.W != null ? HlWarden.LandStompR : HlRoster.BossStompR, dmg = b.W != null ? HlWarden.LandStompDmg : HlRoster.BossStompDmg;   // GDD-D133: the Warden's 16 m ring
            foreach (var q in Mechs)
                if (!q.Dead && Math.Abs(q.Y - b.Y) < 6 && Dist2(q.X, q.Z, b.X, b.Z) < r * r)
                    hitMech(q, dmg * b.DmgMul, 3, q.X, q.Y, q.Z);
        }

        // GDD-D117: a heavy hit on the held drone (a Perfect or not) breaks the grip: the drone falls, the boss recovers GripRecover and its throw cooldown starts over.
        void gripHeavy(Enemy d)
        {
            Enemy b = null; foreach (var e in Enemies) if (e.Alive && e.Grip == d.Id) { b = e; break; }
            d.HeldBy = 0; d.Dropping = true; d.Vy = 0;
            if (b == null) return;
            gripFloor(b, d);
            b.Grip = 0; b.State = EState.Recover; b.T = HlRoster.GripRecover; b.ThrowCd = throwCooldown(b); b.Volley = 0;
            Emit(HlEv.BossGripBreak, b.Id, d.Id, d.X, d.Y, d.Z, 3f);
        }

        // ---- the dread kit (kr0 2026-11-18: "the juggernaut is way too easy. he should be much more terrifying"; HlRoster). Live once it lands (Dread).

        // The quake ring: a living mech on its floor within QuakeRingR. It rears up (the Roar pose, Quaking) for QuakeRingTell with a red ring of the full reach
        // on the ground (BossTell B 4: V the tell, X2 the reach, Y2 the ring's speed, Z2 its damage), then pounds: a shockwave out to QuakeRingR at QuakeRingSpeed.
        bool startQuakeRing(Enemy b, bool rage)
        {
            bool near = false; float r2 = HlRoster.QuakeRingR * HlRoster.QuakeRingR;
            foreach (var q in Mechs) if (!q.Dead && Math.Abs(q.Y - b.Y) < 6f && Dist2(q.X, q.Z, b.X, b.Z) <= r2) { near = true; break; }
            if (!near) return false;
            b.State = EState.Roar; b.Quaking = true; b.T = HlRoster.QuakeRingTell; b.Vx = 0; b.Vz = 0;
            b.QuakeCd = rage ? HlRoster.QuakeRingEveryRage : HlRoster.QuakeRingEvery;
            Emit(HlEv.BossTell, b.Id, 4, b.X, b.Y, b.Z, HlRoster.QuakeRingTell, Grade.None, HlRoster.QuakeRingR, HlRoster.QuakeRingSpeed, HlRoster.QuakeRingDmg * b.DmgMul);
            return true;
        }

        void doQuakeRing(Enemy b)
        {
            b.Quaking = false;
            float dmg = HlRoster.QuakeRingDmg * b.DmgMul;
            Quakes.Add(new Quake { X = b.X, Y = b.Y, Z = b.Z, R = 0, Dmg = dmg, From = b.Id, Hit = 0, Max = HlRoster.QuakeRingR, Speed = HlRoster.QuakeRingSpeed, Dash = true });
            b.State = EState.Recover; b.T = HlRoster.BossRecover;
            Emit(HlEv.Shockwave, b.Id, 1, b.X, b.Y, b.Z, HlRoster.QuakeRingR, Grade.None, HlRoster.QuakeRingSpeed, dmg, 0);   // B 1: the quake ring (0: a smash's or a leap's wave)
        }

        /// <summary>kr0 2026-11-18: the leap's crouch (State Jump, T above LeapAir): a Perfect stagger or a Blackout still knocks it down.</summary>
        internal static bool LeapCrouch(Enemy e) => e.Kind == EnemyKind.Boss && e.W == null && e.State == EState.Jump && e.T > HlRoster.LeapAir;
        /// <summary>kr0 2026-11-18: the leap in the air (State Jump, T at most LeapAir): committed, it lands whatever hits it.</summary>
        internal static bool LeapAirborne(Enemy e) => e.Kind == EnemyKind.Boss && e.W == null && e.State == EState.Jump && e.T <= HlRoster.LeapAir;

        // The leap's target: the nearest living mech LeapLo to LeapHi away on the floor plan and within LeapRise of the boss's feet, ties by the lower Idx.
        Mech leapTarget(Enemy b)
        {
            Mech best = null; float bd = float.MaxValue, lo2 = HlRoster.LeapLo * HlRoster.LeapLo, hi2 = HlRoster.LeapHi * HlRoster.LeapHi;
            foreach (var q in Mechs)
            {
                if (q.Dead || Math.Abs(q.Y - b.Y) > HlRoster.LeapRise) continue;
                float d2 = Dist2(q.X, q.Z, b.X, b.Z);
                if (d2 < lo2 || d2 > hi2 || d2 >= bd) continue;
                bd = d2; best = q;
            }
            return best;
        }

        // Where it lands: the mech's spot, or the first of three points stepped back toward the boss (85, 70, 55% of the way), where the body fits on a
        // floor within LeapRise of its feet. False: nowhere it fits.
        bool leapSpot(Enemy b, Mech t, out float x, out float y, out float z)
        {
            float dx = t.X - b.X, dz = t.Z - b.Z;
            for (int k = 0; k < 4; k++)
            {
                float f = 1f - 0.15f * k, px = b.X + dx * f, pz = b.Z + dz * f;
                float fl = FloorAt(px, pz, b.R, t.Y + 1f);
                if (Math.Abs(fl - b.Y) > HlRoster.LeapRise || Blocked(px, pz, fl, b.R, b.H)) continue;
                x = px; y = fl; z = pz; return true;
            }
            x = y = z = 0; return false;
        }

        // The crouch: the landing point is fixed now (BossTell B 5: X..Z the boss, V the crouch seconds, X2..Z2 the landing point), so moving out of the ring dodges it.
        bool startLeap(Enemy b)
        {
            var t = leapTarget(b); if (t == null) return false;
            if (!leapSpot(b, t, out float x, out float y, out float z)) { b.LeapCd = HlRoster.LeapRetry; return false; }
            b.State = EState.Jump; b.T = HlRoster.LeapTell + HlRoster.LeapAir; b.Vx = 0; b.Vz = 0;
            b.LeapCd = b.Phase >= 3 ? HlRoster.LeapEveryRage : HlRoster.LeapEvery;   // a leap a Perfect knocks out of its crouch still spends the cooldown (set again at the landing)
            b.Ax = x; b.Ay = y; b.Az = z;
            if (b.DeckStep == DeckLanded) b.DeckStep = 0;
            Emit(HlEv.BossTell, b.Id, 5, b.X, b.Y, b.Z, HlRoster.LeapTell, Grade.None, x, y, z);
            return true;
        }

        void bossLeapCrouch(Enemy b, float dt)
        {
            b.Vx = 0; b.Vz = 0; Fall(b, dt);
            b.Head = AngTo(b.Head, DetMath.Atan2(b.Ax - b.X, b.Az - b.Z), 6f, dt);
            if ((b.T -= dt) > HlRoster.LeapAir) return;
            b.FinX = b.X; b.FinY = b.Y; b.FinZ = b.Z; b.Vy = 0;   // up: the flight runs from here (updateBot, bossLeapAir)
            Emit(HlEv.BossLeap, b.Id, 0, b.X, b.Y, b.Z, HlRoster.LeapAir, Grade.None, b.Ax, b.Ay, b.Az);
        }

        // The flight: a straight line on the floor plan from the take-off to the landing point and a parabola LeapArc high, over LeapAir. It passes over what is in its way.
        void bossLeapAir(Enemy b, float dt)
        {
            b.Vx = 0; b.Vz = 0; b.Vy = 0;
            b.T -= dt;
            float s = 1f - Math.Max(0f, b.T) / HlRoster.LeapAir;
            b.X = b.FinX + (b.Ax - b.FinX) * s; b.Z = b.FinZ + (b.Az - b.FinZ) * s;
            b.Y = b.FinY + (b.Ay - b.FinY) * s + 4f * HlRoster.LeapArc * s * (1f - s);
            if (b.T <= 0) leapLand(b);
        }

        // The landing: LeapDmg within LeapR (those mechs are not hit again by the wave), props within SmashBreakR break, the smash's shockwave runs out, the core opens LeapCore.
        // The eight ring directions leapLand tries around a landing spot a fallen chunk took while the boss was in the air (fixed, no trig in the rule).
        static readonly float[] leapDx = { 1f, 0.70710678f, 0f, -0.70710678f, -1f, -0.70710678f, 0f, 0.70710678f };
        static readonly float[] leapDz = { 0f, 0.70710678f, 1f, 0.70710678f, 0f, -0.70710678f, -1f, -0.70710678f };

        void leapLand(Enemy b)
        {
            // the spot was clear at the take-off; a chunk may have fallen on it since: land at the nearest clear spot on rings of 2, 4 and 6 m, else where it is
            if (Blocked(b.Ax, b.Az, b.Ay, b.R, b.H))
            {
                bool found = false;
                for (int ring = 1; ring <= 3 && !found; ring++)
                    for (int k = 0; k < 8; k++)
                    {
                        float px = b.Ax + leapDx[k] * 2f * ring, pz = b.Az + leapDz[k] * 2f * ring, fl = FloorAt(px, pz, b.R, b.Ay + 1f);
                        if (Math.Abs(fl - b.Ay) > HlRoster.LeapRise || Blocked(px, pz, fl, b.R, b.H)) continue;
                        b.Ax = px; b.Ay = fl; b.Az = pz; found = true; break;
                    }
                if (!found) { b.Ax = b.X; b.Az = b.Z; b.Ay = FloorAt(b.X, b.Z, b.R, b.Y + 1f); }
            }
            b.X = b.Ax; b.Y = b.Ay; b.Z = b.Az; b.Vy = 0;
            int hit = 0, mask = 0; float r2 = HlRoster.LeapR * HlRoster.LeapR;
            for (int i = 0; i < Mechs.Count; i++)
            {
                var q = Mechs[i];
                if (q.Dead || Math.Abs(q.Y - b.Y) > 6f || Dist2(q.X, q.Z, b.X, b.Z) > r2) continue;
                hitMech(q, HlRoster.LeapDmg * b.DmgMul, 1, q.X, q.Y, q.Z); hit++; if (i < 31) mask |= 1 << i;
            }
            smashChunks(b.X, b.Y, b.Z);
            Quakes.Add(new Quake { X = b.X, Y = b.Y, Z = b.Z, R = 0, Dmg = HlRoster.QuakeDmg * b.DmgMul, From = b.Id, Hit = mask, Max = HlRoster.QuakeR, Speed = HlRoster.QuakeSpeed });
            bool rage = b.Phase >= 3;
            b.LeapCd = rage ? HlRoster.LeapEveryRage : HlRoster.LeapEvery;
            b.Weak = Math.Max(b.Weak, HlRoster.LeapCore);
            b.State = EState.Recover; b.T = HlRoster.LeapRecover; b.Cd = Math.Max(b.Cd, HlRoster.BossCooldown * 0.5f);
            Emit(HlEv.BossLeapLand, b.Id, hit, b.X, b.Y, b.Z, HlRoster.LeapR);
            Emit(HlEv.Shockwave, b.Id, 0, b.X, b.Y, b.Z, HlRoster.QuakeR, Grade.None, HlRoster.QuakeSpeed, HlRoster.QuakeDmg * b.DmgMul, 0);
            Emit(HlEv.BossWeak, b.Id, 4, b.X, b.CentreY, b.Z, HlRoster.LeapCore);
        }

        // The wave-3 Juggernaut's fallen span burns (deckLand): WreckCount fires spread along its long axis on the rubble (one at the boss when the span is gone).
        void spawnWrecks(Enemy b, Chunk s)
        {
            int n = s != null ? HlRoster.WreckCount : 1;
            bool alongX = s != null && s.MaxX - s.MinX >= s.MaxZ - s.MinZ;
            float len = s == null ? 0f : alongX ? s.MaxX + 1 - s.MinX : s.MaxZ + 1 - s.MinZ;
            float cx = s != null ? s.CentreX : b.X, cz = s != null ? s.CentreZ : b.Z;
            for (int k = 0; k < n; k++)
            {
                float off = (k - (n - 1) * 0.5f) * len / n;
                float x = alongX ? cx + off : cx, z = alongX ? cz : cz + off;
                float y = FloorAt(x, z, 1f, b.Y + 2f);
                Wrecks.Add(new Wreck { X = x, Y = y, Z = z, R = HlRoster.WreckR, T = HlRoster.WreckTime, Arm = HlRoster.WreckArm, Pulse = 0, Dmg = HlRoster.WreckDmg * b.DmgMul, From = b.Id });
                Emit(HlEv.Wreck, b.Id, k, x, y, z, HlRoster.WreckR, Grade.None, HlRoster.WreckTime, HlRoster.WreckArm, 0);
            }
        }

        // The fires: each hurts every living mech whose feet are in it (floor plan within R, from 1 m under its floor to WreckHigh over it) every WreckEvery once Arm has run out.
        void updateWrecks(float dt)
        {
            for (int i = Wrecks.Count - 1; i >= 0; i--)
            {
                var w = Wrecks[i];
                w.T -= dt;
                if (w.T <= 0) { Wrecks.RemoveAt(i); continue; }
                if (w.Arm > 0) { w.Arm -= dt; Wrecks[i] = w; continue; }
                w.Pulse -= dt;
                if (w.Pulse <= 0)
                {
                    w.Pulse += HlRoster.WreckEvery;
                    float r2 = w.R * w.R;
                    foreach (var q in Mechs)
                    {
                        if (q.Dead || q.Y < w.Y - 1f || q.Y > w.Y + HlRoster.WreckHigh || Dist2(q.X, q.Z, w.X, w.Z) > r2) continue;
                        hitMech(q, (float)Math.Round(w.Dmg), 2, q.X, q.Y, q.Z);
                    }
                }
                Wrecks[i] = w;
            }
        }

        int swarmAlive(Enemy b)
        {
            int n = 0;
            foreach (var t in Enemies) if (t.Alive && t.Kind == EnemyKind.Tick && t.Owner == b.Id) n++;   // reviewer F7: its ticks only (called drones have their own cap)
            return n;
        }

        // The enraged boss calls ticks down round itself, up to BossSwarmMax alive at once.
        void callSwarm(Enemy b)
        {
            int n = Math.Min(HlRoster.BossSwarmSize, HlRoster.BossSwarmMax - swarmAlive(b));
            for (int i = 0; i < n; i++)
            {
                float a = i * 6.2831853f / n + b.Id, rr = b.R + 3.5f;
                float x = b.X + DetMath.Cos(a) * rr, z = b.Z + DetMath.Sin(a) * rr;
                float floor = FloorAt(x, z, HlRoster.TickRadius, b.Y + 6f);
                if (Blocked(x, z, floor, HlRoster.TickRadius, HlRoster.TickHeight)) { x = b.X; z = b.Z; floor = b.Y; }
                var t = dropIn(EnemyKind.Tick, false, x, z, floor); t.Owner = b.Id; t.Called = true;   // EX-2: the swarm pays nothing
            }
            b.Swarm = HlRoster.BossSwarmEvery;
            Emit(HlEv.BossCall, b.Id, n, b.X, b.Y, b.Z, 0, Grade.None, 0);
        }

        // ---- GDD-D147 (Proposed, ship-first 2026-11-19): the rubble hurl and the drone call

        // A camping mech the hurl could pick (HurlCampLo to HurlHi away; sight is left to hurlTarget, so no ray a tick).
        bool camperInHurlReach(Enemy b)
        {
            float hi2 = HlRoster.HurlHi * HlRoster.HurlHi, lo2 = HlRoster.HurlCampLo * HlRoster.HurlCampLo;
            foreach (var q in Mechs) { if (!IsCamping(q)) continue; float d2 = Dist2(q.X, q.Z, b.X, b.Z); if (d2 >= lo2 && d2 <= hi2) return true; }
            return false;
        }

        int calledAlive(Enemy b)
        {
            int n = 0;
            foreach (var d in Enemies) if (d.Alive && d.Kind == EnemyKind.Drone && d.Owner == b.Id) n++;
            return n;
        }

        // The call: CallSize drones (at most up to CallMax alive) drop in CallLo to CallHi round it (raid Rng), Owner the boss, Called.
        void callDrones(Enemy b)
        {
            b.Calling = false;
            int n = Math.Min(HlRoster.CallSize, HlRoster.CallMax - calledAlive(b)), W = District.Grid.W, D = District.Grid.D;
            for (int i = 0; i < n; i++)
            {
                float a = Rng.Float() * DetMath.TwoPi, rr = Rng.Range(HlRoster.CallLo, HlRoster.CallHi);
                float x = Math.Max(3f, Math.Min(W - 3f, b.X + DetMath.Sin(a) * rr)), z = Math.Max(3f, Math.Min(D - 3f, b.Z + DetMath.Cos(a) * rr));
                var d = dropIn(EnemyKind.Drone, false, x, z, FloorAt(x, z, HlTune.DroneRadius, District.Grid.H));
                d.Owner = b.Id; d.Called = true;
            }
            Emit(HlEv.BossCall, b.Id, n, b.X, b.Y, b.Z, 0, Grade.None, 1);
        }

        // The hurl's target: a camping mech HurlCampLo to HurlHi away in sight first (the lowest Idx), else the farthest mech HurlLo to HurlHi away
        // in sight (ties by the lower Idx). One sight ray per mech in range; a miss waits HurlRetry.
        Mech hurlTarget(Enemy b)
        {
            Mech camp = null, far = null; float fd = -1f, hi2 = HlRoster.HurlHi * HlRoster.HurlHi, lo2 = HlRoster.HurlLo * HlRoster.HurlLo, clo2 = HlRoster.HurlCampLo * HlRoster.HurlCampLo;
            float ey = b.Y + b.H * 0.9f;
            foreach (var q in Mechs)
            {
                if (q.Dead) continue;
                float d2 = Dist2(q.X, q.Z, b.X, b.Z);
                if (d2 > hi2) continue;
                bool campOk = camp == null && IsCamping(q) && d2 >= clo2, farOk = d2 >= lo2 && d2 > fd;
                if (!campOk && !farOk) continue;
                if (!Los(b.X, ey, b.Z, q.X, q.Y + Move.ChestY, q.Z)) continue;
                if (campOk) camp = q;
                if (farOk) { far = q; fd = d2; }
            }
            return camp ?? far;
        }

        void aimHurl(Enemy b, Mech t)
        {
            fistOf(b, out float fx, out _, out float fz);
            float range = (float)Math.Sqrt(Dist2(t.X, t.Z, fx, fz)), flight = Math.Max(HlRoster.LobFlightMin, Math.Min(HlRoster.LobFlightMax, range / HlRoster.LobSpeed));
            b.Ax = t.X + t.Vx * HlRoster.HurlLead * flight; b.Az = t.Z + t.Vz * HlRoster.HurlLead * flight; b.Ay = t.Y;
        }

        bool startHurl(Enemy b, bool rage)
        {
            var t = hurlTarget(b);
            if (t == null) { b.HurlCd = HlRoster.HurlRetry; return false; }
            b.State = EState.Hurl; b.T = HlRoster.HurlTell; b.HurlAt = t.Idx; b.Vx = 0; b.Vz = 0;
            b.HurlCd = rage ? HlRoster.HurlEveryRage : HlRoster.HurlEvery;
            aimHurl(b, t);
            Emit(HlEv.BossHurlTell, b.Id, t.Idx, b.Ax, b.Ay, b.Az, HlRoster.HurlTell);
            return true;
        }

        // The tell: it rips the slab up and holds it overhead; the ring follows its mech until the last LobLock, then locks; then it throws.
        void bossHurlTell(Enemy b, float dt)
        {
            b.Vx = 0; b.Vz = 0; Fall(b, dt);
            var t = b.HurlAt >= 0 && b.HurlAt < Mechs.Count ? Mechs[b.HurlAt] : null;
            if (b.T > HlRoster.LobLock && t != null && !t.Dead) aimHurl(b, t);
            b.Head = AngTo(b.Head, DetMath.Atan2(b.Ax - b.X, b.Az - b.Z), 6f, dt);
            float was = b.T; b.T -= dt;
            if (was > HlRoster.LobLock && b.T <= HlRoster.LobLock) Emit(HlEv.BossHurlTell, b.Id, -2, b.Ax, b.Ay, b.Az, b.T);   // locked
            if (b.T > 0) return;
            fistOf(b, out float x, out float y, out float z);
            float dx = b.Ax - x, dz = b.Az - z, range = (float)Math.Sqrt(dx * dx + dz * dz);
            float flight = Math.Max(HlRoster.LobFlightMin, Math.Min(HlRoster.LobFlightMax, range / HlRoster.LobSpeed)), g = HlRoster.LobGravity;
            Lobs.Add(new Lob { X = x, Y = y, Z = z, Vx = dx / flight, Vz = dz / flight, Vy = (b.Ay - y + 0.5f * g * flight * (flight + FixedClock.Dt)) / flight, T = flight, Dmg = HlRoster.LobDmgNear * b.DmgMul, From = b.Id, Ax = b.Ax, Az = b.Az, Slab = true });
            Emit(HlEv.BossHurl, b.Id, b.HurlAt, x, y, z, flight, Grade.None, b.Ax, b.Ay, b.Az);
            b.State = EState.Recover; b.T = HlRoster.HurlRecover; b.HurlAt = -1;
        }

        /// <summary>GDD-D147 view hook: the Juggernaut holds a slab overhead (the hurl's tell).</summary>
        public static bool HurlTelling(Enemy e) => e.Kind == EnemyKind.Boss && e.State == EState.Hurl;
    }
}
