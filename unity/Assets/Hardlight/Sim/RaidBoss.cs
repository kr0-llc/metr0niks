using System;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    // The wave-3 boss (GDD-D51 Juggernaut, GDD-D71), scaled to this district: 2.5 mech heights, a 7 m body that fits a street. It takes
    // the Elite's slot from level 3 (RulesProfile.Bosses). Three phases, set by its health:
    //   1  armoured charge: a tell, then a plowing run; half damage from the minigun and shotgun.
    //   2  (two thirds health) pillar-grab slam: it picks a pillar near a mech, tells, and tears out that pillar and its partner, which
    //      drops the span they hold through the usual collapse rules. Weak points open after each slam: hits count double, armour ignored.
    //   3  (one third health) enraged: faster, shorter cooldowns, and it calls a tick swarm now and every BossSwarmEvery seconds.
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
            float hp = b.Hp / b.MaxHp;
            if (b.Phase < 3 && hp <= HlRoster.BossPhase3) enterPhase(b, 3, hp);
            else if (b.Phase < 2 && hp <= HlRoster.BossPhase2) enterPhase(b, 2, hp);
            bool rage = b.Phase >= 3;
            float sm = rage ? HlRoster.BossEnrageSpeed : 1f;
            b.Cd -= dt; b.Aux -= dt; b.Swarm -= dt;
            b.BlockCd -= dt;                                           // GDD-D105: counted from each block's start, the block itself included
            if (b.State == EState.Block) { bossBlock(b, dt); return; }
            if (b.State == EState.Tell)
            {
                b.Head = AngTo(b.Head, (float)Math.Atan2(b.Cx, b.Cz), 12, dt);
                if ((b.T -= dt) <= 0) { b.State = EState.Charge; b.T = HlRoster.BossCharge; b.HitDone = false; b.Retry = 0; Emit(HlEv.WalkerCharge, b.Id, 0, b.X, b.Y, b.Z); }
                Fall(b, dt); return;
            }
            if (b.State == EState.Charge) { bossCharge(b, dt, sm, rage); return; }
            if (b.State == EState.Recover) { Fall(b, dt); if ((b.T -= dt) <= 0) b.State = EState.Hunt; return; }
            if (b.State == EState.Roar)
            {
                Fall(b, dt);
                if ((b.T -= dt) <= 0) { callSwarm(b); b.State = EState.Hunt; }
                return;
            }
            if (b.State == EState.Slam)
            {
                float tx = b.Ax - b.X, tz = b.Az - b.Z;
                b.Head = AngTo(b.Head, (float)Math.Atan2(tx, tz), 4f, dt);
                Fall(b, dt);
                if ((b.T -= dt) <= 0) doSlam(b);
                return;
            }
            var p = nearestPlayer(b.X, b.Z);
            if (p == null) { Fall(b, dt); return; }
            float dx = p.X - b.X, dz = p.Z - b.Z, dist = (float)Math.Sqrt(dx * dx + dz * dz);
            bool sees = dist < Move.DroneSight * 1.2f && Math.Abs(p.Y - b.Y) < 6 && Los(b.X, b.Y + b.H * .5f, b.Z, p.X, p.Y + Move.ChestY, p.Z);
            if (rage && b.Swarm <= 0 && swarmAlive(b) < HlRoster.BossSwarmMax)
            {
                b.State = EState.Roar; b.T = HlRoster.BossRoar;
                Emit(HlEv.BossTell, b.Id, 3, b.X, b.Y, b.Z, HlRoster.BossRoar);
                return;
            }
            if (b.BlockCd <= 0 && b.Weak <= 0) { startBlock(b, rage); return; }   // GDD-D105: never during a charge or a slam, nor while the core is already open
            if (b.Phase >= 2 && b.Aux <= 0)
            {
                var pillar = slamTarget(b, p);
                if (pillar != null)
                {
                    b.State = EState.Slam; b.T = HlRoster.BossSlamTell; b.Perch = pillar.Id;
                    b.Ax = pillar.CentreX; b.Ay = pillar.CentreY; b.Az = pillar.CentreZ;
                    Emit(HlEv.BossTell, b.Id, 2, b.X, b.Y, b.Z, HlRoster.BossSlamTell, Grade.None, b.Ax, b.Ay, b.Az);
                    return;
                }
                b.Aux = 0.5f;   // nothing to grab yet: look again shortly
            }
            if (sees && dist < HlRoster.BossTellRange && b.Cd <= 0)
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
                float th = (float)Math.Atan2(mx, mz);
                b.Head = AngTo(b.Head, th, HlRoster.BossTurn, dt);
                float fw = Math.Max(0, (float)Math.Cos(Math.Atan2(Math.Sin(th - b.Head), Math.Cos(th - b.Head))));
                b.Vx = (float)Math.Sin(b.Head) * HlRoster.BossSpeed * sm * fw; b.Vz = (float)Math.Cos(b.Head) * HlRoster.BossSpeed * sm * fw;
            }
            else { b.Vx *= .8f; b.Vz *= .8f; }
            bool g = true;
            MoveBody(ref b.X, ref b.Y, ref b.Z, ref b.Vy, ref g, b.Vx * dt, b.Vz * dt, b.R, b.H, Move.Gravity, dt);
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
            b.Head = (float)Math.Atan2(b.Cx, b.Cz);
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
            b.State = EState.Block; b.T = HlRoster.BlockTell; b.Guard = false; b.Blocks++;
            b.Ricochet = b.Blocks % HlRoster.RicochetEvery == 0;
            b.BlockCd = rage ? HlRoster.BlockEveryEnraged : HlRoster.BlockEvery;
            b.Vx = 0; b.Vz = 0;
            Emit(HlEv.BossBlockTell, b.Id, b.Ricochet ? 1 : 0, b.X, b.Y, b.Z, HlRoster.BlockTell);
        }

        void bossBlock(Enemy b, float dt)
        {
            var p = nearestPlayer(b.X, b.Z);
            if (p != null) b.Head = AngTo(b.Head, (float)Math.Atan2(p.X - b.X, p.Z - b.Z), HlRoster.BlockTurn, dt);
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
        // RicochetCut, rounded once, to the first living mech it reaches (the shooter, or a partner in its way), and dies on a wall. Enemies
        // are never hit by it. It flies RicochetSpeed in a straight line, so a dash or a strafe dodges it.
        void ricochet(Enemy e, Mech to, float shot)
        {
            float dmg = (float)Math.Round(shot * (1f - HlRoster.RicochetCut), MidpointRounding.AwayFromZero);   // rounded once, half up (as the TDD's other money and damage halves)
            if (dmg <= 0) return;
            float fx = (float)Math.Sin(e.Head), fz = (float)Math.Cos(e.Head), out_ = e.R + HlRoster.RicochetOut;
            float ox = e.X + fx * out_, oy = e.CentreY, oz = e.Z + fz * out_;
            float tx = to.X - ox, ty = to.Y + Move.ChestY - oy, tz = to.Z - oz, td = (float)Math.Sqrt(tx * tx + ty * ty + tz * tz);
            if (td < 1e-3f) return;
            float s = HlRoster.RicochetSpeed;
            Orbs.Add(new Orb { X = ox, Y = oy, Z = oz, Vx = tx / td * s, Vy = ty / td * s, Vz = tz / td * s, Life = HlRoster.RicochetLife, Dmg = dmg, From = e.Id, Red = true });
            Emit(HlEv.Ricochet, e.Id, to.Idx, ox, oy, oz, dmg, Grade.None, to.X, to.Y + Move.ChestY, to.Z);
        }

        int swarmAlive(Enemy b)
        {
            int n = 0;
            foreach (var t in Enemies) if (t.Alive && t.Owner == b.Id) n++;
            return n;
        }

        // The enraged boss calls ticks down round itself, up to BossSwarmMax alive at once.
        void callSwarm(Enemy b)
        {
            int n = Math.Min(HlRoster.BossSwarmSize, HlRoster.BossSwarmMax - swarmAlive(b));
            for (int i = 0; i < n; i++)
            {
                float a = i * 6.2831853f / n + b.Id, rr = b.R + 3.5f;
                float x = b.X + (float)Math.Cos(a) * rr, z = b.Z + (float)Math.Sin(a) * rr;
                float floor = FloorAt(x, z, HlRoster.TickRadius, b.Y + 6f);
                if (Blocked(x, z, floor, HlRoster.TickRadius, HlRoster.TickHeight)) { x = b.X; z = b.Z; floor = b.Y; }
                dropIn(EnemyKind.Tick, false, x, z, floor).Owner = b.Id;
            }
            b.Swarm = HlRoster.BossSwarmEvery;
            Emit(HlEv.BossCall, b.Id, n, b.X, b.Y, b.Z);
        }
    }
}
