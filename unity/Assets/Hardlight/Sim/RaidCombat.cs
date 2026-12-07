using System;
using System.Collections.Generic;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    // The mech's weapons and the hit path (sim.js fireMinigun, updatePile, gradeRing, firePile, hitEnemy, knockBot, killBot).
    public sealed partial class Raid
    {
        public static void Forward(float yaw, out float fx, out float fz) { fx = DetMath.Sin(yaw); fz = DetMath.Cos(yaw); }

        // The minigun's barrel tip: on the left arm, at chest height, a little forward of the torso.
        public static void Muzzle(Mech p, out float x, out float y, out float z, HlMoveTune t = null)
        {
            Forward(p.Aim, out float fx, out float fz);
            t = t ?? HlMoveTune.Default; float s = t.MechScale;
            x = p.X + fx * 4f * s - fz * 2.8f * s; z = p.Z + fz * 4f * s + fx * 2.8f * s; y = p.Y + t.EyeHeight - 1.2f * s;
        }

        // ---- minigun: hitscan with GDD spread and heat

        void fireMinigun(Mech p)
        {
            Muzzle(p, out float tx, out float ty, out float tz, Move);
            float dx = p.AimX - tx, dy = p.AimY - ty, dz = p.AimZ - tz, d = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (d < 4f) { Forward(p.Aim, out dx, out dz); dy = 0; d = 1; }
            float sp = Move.GunSpread;
            float ux = dx / d + (Rng.Float() - .5f) * sp, uy = dy / d + (Rng.Float() - .5f) * sp * .5f, uz = dz / d + (Rng.Float() - .5f) * sp;
            float ul = (float)Math.Sqrt(ux * ux + uy * uy + uz * uz); ux /= ul; uy /= ul; uz /= ul;
            float best = Move.GunRange; Enemy hit = null;
            foreach (var e in Enemies)
            {
                if (!e.Alive) continue;
                if (RaySphere(tx, ty, tz, ux, uy, uz, e.X, e.CentreY, e.Z, HitRadius(e), out float t) && t < best) { best = t; hit = e; }
            }
            int kind = 0;
            if (District.Ray(tx, ty, tz, ux, uy, uz, best, out int hx, out int hy, out int hz, out float wd) && wd < best)
            {
                best = wd; hit = null; kind = 2;
                District.Damage(hx, hy, hz, HlTune.GunStruct, p.Idx);
            }
            if (hit != null) { kind = 1; hitEnemy(hit, Move.GunDmg, p.Idx, HitKind.Light, Grade.None); }
            Emit(HlEv.Shot, p.Idx, kind, tx, ty, tz, 0, Grade.None, tx + ux * best, ty + uy * best, tz + uz * best);
            propRay(p.Idx, tx, ty, tz, ux, uy, uz, best);   // GDD-D135
            camRay(p.Idx, tx, ty, tz, ux, uy, uz, best);    // GDD-D166
            addHeat(p, Move.GunHeat);
        }

        public static float HitRadius(Enemy e) => e.Kind == EnemyKind.Drone ? e.R * 1.4f * (e.HeldBy != 0 ? HlRoster.HeldHitMul : 1f) : e.R * 1.35f;   // GDD-D117: a held drone is hit as big as it is drawn

        public static bool RaySphere(float ox, float oy, float oz, float dx, float dy, float dz, float cx, float cy, float cz, float r, out float t)
        {
            float lx = ox - cx, ly = oy - cy, lz = oz - cz;
            float b = lx * dx + ly * dy + lz * dz, c = lx * lx + ly * ly + lz * lz - r * r, disc = b * b - c;
            t = 0;
            if (disc < 0) return false;
            t = -b - (float)Math.Sqrt(disc);
            if (t < 0) t = 0;
            return -b + Math.Sqrt(disc) > 0;
        }

        // ---- heavy: the ATB fills, a press starts the ring, the release grades it (GDD timing ring)

        void updatePile(Mech p, float dt, bool press, bool down)
        {
            p.PileT -= dt; p.Retract = Math.Max(0, p.Retract - dt); p.Cue -= dt;
            if (p.WinchOn != 0) { p.Atb = Atb.Fill(Rules, p.Atb, dt, p.Stats.AtbRate, p.Overclock > 0, HeatWaveOn, p.Combo); updateWinch(p, dt, press, down); return; }   // GDD-D168: latched, RMB reels (no ring); the ATB keeps filling
            if (p.WinchGrace > 0 && p.Ring < 0)   // GF-4: just after the cable lets go a press is swallowed (no ring, no HeavyDenied)
            {
                p.WinchGrace = Math.Max(0, p.WinchGrace - dt);
                p.Atb = Atb.Fill(Rules, p.Atb, dt, p.Stats.AtbRate, p.Overclock > 0, HeatWaveOn, p.Combo);
                return;
            }
            if (p.Ring < 0)
            {
                p.Atb = Atb.Fill(Rules, p.Atb, dt, p.Stats.AtbRate, p.Overclock > 0, HeatWaveOn, p.Combo);
                if (press)
                {
                    if (p.Over > 0 || p.Retract > 0 || !Atb.Ready(Rules, p.Atb)) { if (p.Cue <= 0) { p.Cue = .6f; Emit(HlEv.HeavyDenied, p.Idx); } }
                    else { p.Ring = 0; Emit(HlEv.RingStart, p.Idx, 0, p.X, p.Y, p.Z); }
                }
                return;
            }
            p.Ring += dt;
            if (p.Over > 0)
            {
                p.Ring = -1; p.Atb = 0; p.Retract = HlTune.PileRetract; p.LastGrade = Grade.Miss; p.ComboT = 0; setCombo(p, 1);
                Emit(HlEv.Heavy, p.Idx, 0, p.X, p.Y, p.Z, 0, Grade.Miss);
            }
            else if (!down) firePile(p, tutGrade(TimingRing.Judge(Rules, p.Ring)));   // GDD-D213: the 45 s ease widens the Perfect window in First Light's HEAVY
            else if (TimingRing.Closed(Rules, p.Ring)) firePile(p, Grade.Miss);   // the ring closed on the target without a release
        }

        readonly float[] lanceHeights = new float[2];   // refilled on every read: no garbage per heavy
        float[] LanceHeights { get { lanceHeights[0] = 2.5f * Move.MechScale; lanceHeights[1] = 6f * Move.MechScale; return lanceHeights; } }

        // ---- Shotgun (Rare, M2): six pellets of 5 in a 0.42 rad cone every 0.55 s, out to about 30 m (sim.js T.shotgun)
        void fireShotgun(Mech p)
        {
            Muzzle(p, out float tx, out float ty, out float tz, Move);
            float dx = p.AimX - tx, dy = p.AimY - ty, dz = p.AimZ - tz, d = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (d < 4f) { Forward(p.Aim, out dx, out dz); dy = 0; d = 1; }
            for (int k = 0; k < HlTune.ShotgunPellets; k++)
            {
                float sp = HlTune.ShotgunSpread;
                float ux = dx / d + (Rng.Float() - .5f) * sp, uy = dy / d + (Rng.Float() - .5f) * sp * .5f, uz = dz / d + (Rng.Float() - .5f) * sp;
                float ul = (float)Math.Sqrt(ux * ux + uy * uy + uz * uz); ux /= ul; uy /= ul; uz /= ul;
                float best = HlTune.ShotgunRange; Enemy hit = null;
                foreach (var e in Enemies)
                    if (e.Alive && RaySphere(tx, ty, tz, ux, uy, uz, e.X, e.CentreY, e.Z, HitRadius(e), out float t) && t < best) { best = t; hit = e; }
                int kind = 0;
                if (District.Ray(tx, ty, tz, ux, uy, uz, best, out int hx, out int hy, out int hz, out float wd) && wd < best)
                { best = wd; hit = null; kind = 2; District.Damage(hx, hy, hz, HlTune.ShotgunStruct, p.Idx); }
                if (hit != null) { kind = 1; hitEnemy(hit, HlTune.ShotgunDmg, p.Idx, HitKind.Light, Grade.None); }
                Emit(HlEv.Shot, p.Idx, kind, tx, ty, tz, 1, Grade.None, tx + ux * best, ty + uy * best, tz + uz * best);
                propRay(p.Idx, tx, ty, tz, ux, uy, uz, best);   // GDD-D135
                camRay(p.Idx, tx, ty, tz, ux, uy, uz, best);    // GDD-D166
            }
            addHeat(p, HlTune.ShotgunHeat);
        }

        // ---- Bunker-buster (Rare, M2): the ATB shot is a hitscan shell along the aim. 70 x grade to what it hits and to
        // everything in a 6 m blast; 200 / 100 / 50 structural by grade to every chunk the blast reaches; 12 m of recoil
        // (none with siege treads). sim.js fireBuster, made hitscan.
        static readonly int[] BlastOffsets = { 0, 0, 0, 3, 0, 0, -3, 0, 0, 0, 3, 0, 0, -3, 0, 0, 0, 3, 0, 0, -3 };

        bool fireBuster(Mech p, Grade grade)
        {
            // the cannon sits on the right arm: the minigun's left-arm muzzle, mirrored
            Forward(p.Aim, out float fx, out float fz);
            float sc = Move.MechScale;
            float tx = p.X + fx * 4f * sc + fz * 2.8f * sc, tz = p.Z + fz * 4f * sc - fx * 2.8f * sc, ty = p.Y + Move.EyeHeight - 1.2f * sc;
            float dx = p.AimX - tx, dy = p.AimY - ty, dz = p.AimZ - tz, d = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (d < 4f) { dx = fx; dz = fz; dy = 0; d = 1; }
            float ux = dx / d, uy = dy / d, uz = dz / d, best = HlTune.BusterRange; Enemy hit = null;
            foreach (var e in Enemies)
                if (e.Alive && !e.Dropping && RaySphere(tx, ty, tz, ux, uy, uz, e.X, e.CentreY, e.Z, HitRadius(e), out float t) && t < best) { best = t; hit = e; }
            bool wall = District.Ray(tx, ty, tz, ux, uy, uz, best, out int hx, out int hy, out int hz, out float wd) && wd < best;
            if (wall) { best = wd; hit = null; }
            float bx = tx + ux * best, by = ty + uy * best, bz = tz + uz * best;
            propRay(p.Idx, tx, ty, tz, ux, uy, uz, best);   // GDD-D135
            camRay(p.Idx, tx, ty, tz, ux, uy, uz, best);    // GDD-D166
            Emit(HlEv.BusterBlast, p.Idx, 0, bx, by, bz, HlTune.BusterBlast, grade, tx, ty, tz);
            vaultStrike(p.Idx, bx, by, bz); camBlast(p.Idx, bx, by, bz, HlTune.BusterBlast);   // GDD-D166: the shell on a door; the blast takes cameras
            bool connected = false;
            if (hit != null) { hitEnemy(hit, HlTune.BusterDmg, p.Idx, HitKind.Heavy, grade); connected |= !hit.Called; }   // EX-3: a called unit pays no Perfect
            foreach (var e in Enemies)
            {
                if (!e.Alive || e == hit) continue;
                float ex = e.X - bx, ey = e.CentreY - by, ez = e.Z - bz;
                if (ex * ex + ey * ey + ez * ez <= HlTune.BusterBlast * HlTune.BusterBlast) { hitEnemy(e, HlTune.BusterDmg, p.Idx, HitKind.Heavy, grade); connected |= !e.Called; }
            }
            if (wall)
            {
                float st = HlTune.BusterStruct(grade);
                var done = blastDone; done.Clear();
                for (int k = 0; k < BlastOffsets.Length; k += 3)
                {
                    int cx = hx + BlastOffsets[k], cy = hy + BlastOffsets[k + 1], cz = hz + BlastOffsets[k + 2];
                    var c = District.ChunkAtCell(cx, cy, cz);
                    if (c == null || !done.Add(c.Id)) continue;
                    District.Damage(cx, cy, cz, st, p.Idx);   // a chunk is not a hit for Bandwidth (GDD-D102)
                }
            }
            if (!p.Stats.Immune) { p.ShoveT = 0.3f; p.ShoveX = -fx * HlTune.BusterRecoil / 0.3f; p.ShoveZ = -fz * HlTune.BusterRecoil / 0.3f; }
            return connected;
        }

        readonly List<int> ownRiders = new List<int>();   // the ticks riding the winch pilot as its launch fires (filled per launch, no garbage)

        internal void firePile(Mech p, Grade grade)
        {
            var release = grade;   // GDD-D159: the release grade still sets the lance's struct damage into walls
            if (grade == Grade.Perfect && p.Stats.Heavy == HeavyKind.Pile && pileTargets(p) == 0 && ticksRiding(p) == 0) grade = Grade.Miss;   // GDD-D159: a Perfect into thin air is a Miss
            bool perfect = grade == Grade.Perfect;
            p.Atb = 0; p.Ring = -1; p.PileT = 0.4f; p.LastGrade = grade; p.ComboT = 0;
            if (perfect) setCombo(p, Combo.AfterPerfect(Rules, p.Combo));   // the +BwPerfect Bandwidth waits for the heavy to connect (GDD-D77)
            else if (grade == Grade.Miss) { setCombo(p, 1); if (p.Stats.Heavy == HeavyKind.Pile || p.Stats.Heavy == HeavyKind.Winch) p.Retract = HlTune.PileRetract; }
            var gs = Stats.At(p.Idx, Row); if (perfect) gs.Perfect++; else if (grade == Grade.Good) gs.Good++; else gs.Miss++;
            if (p.Stats.Heavy == HeavyKind.Winch) { ownRiders.Clear(); foreach (var e in Enemies) if (e.Alive && e.Kind == EnemyKind.Tick && e.Latch == p.Idx) ownRiders.Add(e.Id); }   // GDD-D170 (8), K-3: never hooked by its own pilot's cable
            shakeTicks(p, 1, grade);   // any heavy smashes the ticks riding this mech first (pile, winch, bunker-buster)
            if (p.Stats.Heavy == HeavyKind.Buster) { perfectPays(p, perfect, fireBuster(p, grade)); return; }
            if (p.Stats.Heavy == HeavyKind.Winch) { perfectPays(p, perfect, fireWinch(p, grade)); return; }
            bool connected = false;
            Forward(p.Aim, out float ca, out float sa);
            float reach = Move.PileReach;
            Emit(HlEv.Heavy, p.Idx, 0, p.X + ca * reach, p.Y + Move.EyeHeight - 1.5f * Move.MechScale, p.Z + sa * reach, 0, grade);
            addHeat(p, HlTune.PileHeat);
            foreach (var b in Enemies)
            {
                if (!inPile(p, b, ca, sa, reach)) continue;
                bool called = b.Called; hitEnemy(b, Move.PileDmg, p.Idx, HitKind.Heavy, grade, false, b.Kind == EnemyKind.Boss ? HlTune.StaggerTime : HlTune.PileStun); connected |= !called;   // EX-3: a called unit pays no Perfect; GDD-D159: the pile stuns 1.5 s (the Juggernaut keeps 1 s)
                float k = Move.PileKnock(grade);
                if (b.Alive && k > 0 && b.Kind != EnemyKind.Boss && !b.Fixed) knockBot(b, ca, sa, k, perfect ? HlTune.KnockStruct : HlTune.KnockStruct * 0.5f, p.Idx);
            }
            // the lance into the world: two heights straight ahead, each chunk once
            float st = release == Grade.Perfect ? HlTune.PileStructPerfect : release == Grade.Good ? HlTune.PileStructGood : HlTune.PileStructMiss;
            int done = -1;
            foreach (float h in LanceHeights)
            {
                float lx = p.X + ca * Move.MechRadius * .5f, lz = p.Z + sa * Move.MechRadius * .5f;
                float pl = District.Ray(lx, p.Y + h, lz, ca, 0, sa, reach + Move.MechRadius, out _, out _, out _, out float pw) ? pw : reach + Move.MechRadius;
                propRay(p.Idx, lx, p.Y + h, lz, ca, 0, sa, pl);   // GDD-D135: up to where the wall stops the lance
                camRay(p.Idx, lx, p.Y + h, lz, ca, 0, sa, pl); vaultStrike(p.Idx, lx + ca * pl, p.Y + h, lz + sa * pl);   // GDD-D166: the cameras on its way, its end on a door
                if (!District.Ray(p.X + ca * Move.MechRadius * .5f, p.Y + h, p.Z + sa * Move.MechRadius * .5f, ca, 0, sa, reach + Move.MechRadius, out int hx, out int hy, out int hz, out _)) continue;
                var c = District.ChunkAtCell(hx, hy, hz);
                if (c == null || c.Id == done) continue;
                done = c.Id;                                  // a chunk is not a hit for Bandwidth (GDD-D102)
                District.Damage(hx, hy, hz, st, p.Idx);
            }
            perfectPays(p, perfect, connected);
        }

        // GDD-D159: the pile's cone test (height band, reach, cone), shared by the hit loop and the pure whiff check.
        bool inPile(Mech p, Enemy b, float ca, float sa, float reach)
        {
            if (!b.Alive || b.Dropping) return false;
            if (b.Y > p.Y + Move.MechHeight + 2 || b.Y + b.H < p.Y - 2) return false;
            float dx = b.X - p.X, dz = b.Z - p.Z, d = (float)Math.Sqrt(dx * dx + dz * dz);
            if (d > reach + b.R + Move.MechRadius) return false;
            float ang = Math.Abs(DetMath.Atan2(ca * dz - sa * dx, ca * dx + sa * dz));
            return d <= b.R || ang <= HlTune.PileCone + DetMath.Atan2(b.R, d);
        }

        // GDD-D159: how many enemies the spike would meet now (shielded and called units count: a block is a connect). Pure: no state changes.
        internal int pileTargets(Mech p)
        {
            Forward(p.Aim, out float ca, out float sa);
            int n = 0;
            foreach (var b in Enemies) if (inPile(p, b, ca, sa, Move.PileReach)) n++;
            return n;
        }

        // A Perfect heavy pays its Bandwidth only when it hit an enemy (GDD-D77; GDD-D102: a wall chunk no longer counts, EX-1).
        internal void perfectPays(Mech p, bool perfect, bool hitEnemy) { if (perfect && hitEnemy) p.Bw.Add(HlTune.BwPerfect); }

        // ---- the hit path (GDD-D48): base x power x upgrade x Overclock (GDD-D107) x grade (heavy) x 1.5 if staggered x armour resist, rounded once; a Perfect staggers

        bool staggerWritten;   // set by the last hitEnemy when it wrote a stagger (the winch's stun flag reads it; not state, not hashed)

        public float hitEnemy(Enemy e, float base_, int by, HitKind kind, Grade grade, bool ignoreArmor = false, float stun = HlTune.StaggerTime, bool noStagger = false, bool noTandemStun = false)
        {
            staggerWritten = false;
            if (!e.Alive) return 0;
            if (e.Runner && by >= 0 && by < Mechs.Count) e.Runner = false;   // GDD-D195 (9): a pilot's hit peels a runner off the truck
            if (e.Kind == EnemyKind.Bulwark && shieldStops(e, by, kind, grade)) return 0;   // behind the shield: no damage, no stagger
            float d = base_;
            var by_ = by >= 0 && by < Mechs.Count ? Mechs[by] : null;
            if (by_ != null && (kind == HitKind.Light || kind == HitKind.Heavy))
                d *= by_.Stats.DmgMul * (kind == HitKind.Light ? by_.Stats.GunUp : by_.Stats.HeavyUp);   // T: x power, x upgrade
            if (by_ != null && by_.Overclock > 0 && kind != HitKind.Collapse) d *= Rules.OverclockDmg;   // GDD-D107: an Overclocked pilot's own hits (guns, heavies, vents, mortar)
            if (kind == HitKind.Heavy) d *= Move.PileMult(grade);
            if (kind == HitKind.Light && e.Tut != 0 && !tutBeam) d *= tutLightMul(e);   // GDD-D213 (GF-1): the light guns do a quarter to the training walker until a Good heavy lands
            bool dropAfter = false;   // GDD-D105, damage order step 1: the Juggernaut's raised shield stops a front hit (a ricochet block sends it back)
            if (e.Kind == EnemyKind.Boss && bossBlocks(e, by, kind, grade, d, out dropAfter)) return 0;
            bool perfectHeavy = grade == Grade.Perfect && kind == HitKind.Heavy;
            int anchor = e.PerfBy;
            bool tandem = perfectHeavy && !e.Called && tandemChains(e, by);   // EX-3: no Tandem on a called unit
            if (tandem) d *= Rules.TandemDamage;                                                     // GDD-D98, damage order step 6: right after the timing grade
            if (e.Kind == EnemyKind.Bulwark && hitFromBehind(e, by)) d *= HlRoster.BulwarkBackMul;   // the back is the weak side
            if (e.Stag > 0) d *= 1 + HlTune.StaggerTaken;
            if (e.Ping > 0) d *= HlTune.PingDmg;   // a pinged enemy is marked: it takes more from every hit
            bool weak = e.Kind == EnemyKind.Boss && e.Weak > 0 && !hazardHit;   // GDD-D206 EX-1: a crew hazard never opens the weak point; a boss's weak points are open: hits count double and ignore its armour
            if (e.Exposed && (e.Kind != EnemyKind.Boss || weak)) d *= Metr0niks.Core.Stops.PlansDamage;   // GDD-D153 (8): St0len OEM Plans, a marked mob (a hit has no location: the body is the weak spot), the step after Trace; a marked boss only while its weak point is open
            if (e.HeldBy != 0) d *= HlRoster.HeldDmgMul;   // GDD-D117: the drone in the Juggernaut's fist takes double
            if (e.W != null) d *= wardenHullMul(e);   // GDD-D133 (RaidWarden): the hull takes half while a rider rides
            if (e.Armored && kind == HitKind.Light && !ignoreArmor && !weak) d *= HlTune.WalkerMinigun;
            if (weak) d *= HlRoster.BossWeakMul; else if (e.Kind == EnemyKind.Boss && e.W == null && !hazardHit) d *= HlRoster.BossOutsideMul;   // (EX-1: a hazard's blow takes HazBossMul instead)   // GDD-D133: the Warden has no outside cut
            if (e.Kind == EnemyKind.Tick && kind == HitKind.Impact) d *= HlRoster.TickImpactMul;   // Cryo vent and mortar splash
            if (e.K != null) d *= eliteTaken(e, by, kind);   // GDD-D142 (RaidEliteKit): the riot lock, the surge, the spear spin (the smallest applies)
            d = (float)Math.Round(d);
            if (by >= 0) e.LastBy = by;
            e.LastKind = kind; e.LastGrade = grade;
            if (by_ != null) Stats.At(by, Row).Dealt += Math.Max(0, Math.Min(d, e.Hp));
            e.Hp -= d; e.Flash = 0.12f;
            Emit(HlEv.EnemyHit, e.Id, by, e.X, e.CentreY, e.Z, d, grade);
            if (e.Tut != 0) tutHeavyHit(e, by, kind, grade);   // GDD-D213: HEAVY passes on a Good or Perfect hit on the training walker
            if (perfectHeavy && !e.Called) tandemMark(e, by, tandem, anchor, d);
            if (e.Hp <= 0) { killBot(e); return d; }
            if (e.HeldBy != 0 && kind == HitKind.Heavy) gripHeavy(e);   // GDD-D117: any heavy hit on the held drone breaks the grip
            if (dropAfter) dropBlock(e, by);   // a Perfect into the shield drops the block (the core opens after this hit)
            if (perfectHeavy && !e.Fixed && !e.Steadfast && !noStagger)   // GDD-D168 (EX-6): noStagger skips the whole block (a winch Perfect on a boss); GDD-D133: a Perfect never staggers the Warden (only a leg break does) or its parts; GDD-D142: nor a locked or surging Elite
            {
                e.Stag = stun + (tandem && !noTandemStun ? Rules.TandemStagger : 0f);   // GDD-D170 (5): a winch stun takes no Tandem stagger; GDD-D159: the pile's Perfect passes PileStun
                staggerWritten = true; if (e.WinchStun) { e.WinchStun = false; e.WinchLock = HlTune.WinchStunLock; }   // R3-2: the winch stun it replaced ends here, so its lockout starts   // EX-2 (build): any stagger written here is not a winch stun (fireWinch sets the flag again after its own)
                var was = e.State;
                if (e.State == EState.Tell || e.State == EState.Charge || e.State == EState.Slam || e.State == EState.Grab || e.State == EState.Throw || e.State == EState.Smash || e.State == EState.Spear || e.State == EState.Lock || e.State == EState.Sprint || e.State == EState.Stomp || e.State == EState.Hurl || e.BlockTelling || LeapCrouch(e)) { e.State = EState.Recover; e.T = HlTune.WalkerRecover; e.Cd = HlTune.WalkerCooldown; e.HurlAt = -1; }   // GDD-D146: a walker's sprint or stomp too; LeapCrouch: kr0 2026-11-18, the leap's crouch (once up it is committed); Spear, Lock: GDD-D142, a Perfect cancels the throw's and the lock's tells
                if (e.K != null) { gunStop(e); eliteCancelled(e, was); }
                Emit(HlEv.Stagger, e.Id, by, e.X, e.CentreY, e.Z, e.Stag);   // V: the stun length (GDD-D159: PileStun 1.5 on a pile Perfect, +TandemStagger on a chain)
            }
            else if (kind == HitKind.Heavy && grade == Grade.Good && e.Kind != EnemyKind.Boss && !e.Fixed && !e.Steadfast && !noStagger && !e.WinchStun && !noTandemStun)   // noTandemStun: the winch, whose Good keeps no stun (its own lock rules, GDD-D170)
            {   // GDD-D264 (kr0 accepted 2026-12-07, report c0d5e441): a Good heavy staggers for less (GoodStun, a pile-bunker Good GoodPileStun), with the Perfect's
                // exclusions and never on a boss; it never lengthens a longer stagger, chains no Tandem, drops no shield and touches no winch lock
                float good = stun > HlTune.StaggerTime ? HlTune.GoodPileStun : HlTune.GoodStun;
                if (e.Stag < good)
                {
                    e.Stag = good;
                    var was = e.State;
                    if (e.State == EState.Tell || e.State == EState.Charge || e.State == EState.Slam || e.State == EState.Grab || e.State == EState.Throw || e.State == EState.Smash || e.State == EState.Spear || e.State == EState.Lock || e.State == EState.Sprint || e.State == EState.Stomp || e.State == EState.Hurl || LeapCrouch(e)) { e.State = EState.Recover; e.T = HlTune.WalkerRecover; e.Cd = HlTune.WalkerCooldown; e.HurlAt = -1; }
                    if (e.K != null) { gunStop(e); eliteCancelled(e, was); }
                    Emit(HlEv.Stagger, e.Id, by, e.X, e.CentreY, e.Z, e.Stag);
                }
            }
            if (e.K != null) lockWanted(e);   // GDD-D142: at 80% or less it locks at its next chance
            return d;
        }

        // GDD-D153 (8): the Stops.Unit bit of a State unit (public and pure) the St0len OEM Plans can expose: a Warden is a boss with W set;
        // 0 for its parts (and anything else).
        public static int ExposedBit(Enemy e)
        {
            switch (e.Kind)
            {
                case EnemyKind.Walker: return 1 << (int)(e.Elite ? Metr0niks.Core.Stops.Unit.RiotCaptain : Metr0niks.Core.Stops.Unit.Walker);
                case EnemyKind.Bulwark: return 1 << (int)Metr0niks.Core.Stops.Unit.Bulwark;
                case EnemyKind.Sniper: return 1 << (int)Metr0niks.Core.Stops.Unit.Sniper;
                case EnemyKind.Drone: return 1 << (int)Metr0niks.Core.Stops.Unit.Drone;
                case EnemyKind.Tick: return 1 << (int)Metr0niks.Core.Stops.Unit.Tick;
                case EnemyKind.Boss: return 1 << (int)(e.W == null ? Metr0niks.Core.Stops.Unit.Juggernaut : Metr0niks.Core.Stops.Unit.Warden);
                default: return 0;
            }
        }

        // GDD-D153 (8), at a mob's drop-in: a boss of an exposed type is always marked and uses no cap; any other mob of an exposed type is
        // marked 1 in Stops.PlansOneIn by a hash of the raid seed and its id (never Raid.Rng), while fewer than PlansCap marked mobs live and,
        // for a drone or tick, fewer than PlansSmallCap of those.
        void rollExposed(Enemy e)
        {
            if (Rules.WeakPoints == 0 || (Rules.WeakPoints & ExposedBit(e)) == 0 || e.Kind == EnemyKind.Part) return;
            if (e.Kind == EnemyKind.Boss) { e.Exposed = true; return; }
            bool small = e.Kind == EnemyKind.Drone || e.Kind == EnemyKind.Tick;
            // GDD-D244: the small cap counts a swarm unit as 1 / SwarmMul (in parts: a swarm unit 1, any other SwarmMul)
            int sm = Math.Max(1, Rules.SwarmMul), living = 0, smalls = 0;
            foreach (var q in Enemies)
            {
                if (!q.Alive || !q.Exposed || q.Kind == EnemyKind.Boss) continue;
                living++; if (q.Kind == EnemyKind.Drone || q.Kind == EnemyKind.Tick) smalls += q.SwarmUnit ? 1 : sm;
            }
            if (living >= Metr0niks.Core.Stops.PlansCap || (small && smalls + (e.SwarmUnit ? 1 : sm) > Metr0niks.Core.Stops.PlansSmallCap * sm)) return;
            if (Metr0niks.Core.Stops.PlansRoll(Seed, e.Id)) e.Exposed = true;
        }

        // ---- Tandem (GDD-D98): co-op only. A Perfect heavy that got past the shield chains when the partner's Perfect anchored this enemy
        // within TandemWindow and that anchor is not chained yet.
        bool tandemChains(Enemy e, int by) =>
            Mechs.Count >= 2 && by >= 0 && by < Mechs.Count && e.PerfBy >= 0 && e.PerfBy != by && !e.Chained && Tick - e.PerfTick <= TandemTicks;

        // The window in whole ticks (1.5 s = 90): an int compare, so the edge never drifts with a large float clock late in a raid.
        int TandemTicks => (int)Math.Round(Rules.TandemWindow * FixedClock.Hz);

        // A chain pays both living pilots BwTandem and marks the anchor used. Any other Perfect heavy (own, late, or the one after a chain)
        // sets a fresh anchor: open question 4 of the G plan, "after a chain the next Perfect starts a fresh anchor", so two pilots
        // alternating Perfects chain every other hit, one chain per stagger.
        void tandemMark(Enemy e, int by, bool chained, int anchor, float dmg)
        {
            if (Mechs.Count < 2 || by < 0 || by >= Mechs.Count) return;   // solo never anchors: its hash stays as it was
            if (!chained) { e.PerfBy = by; e.PerfTick = Tick; e.Chained = false; return; }
            e.Chained = true;
            var a = Mechs[by]; if (!a.Dead) a.Bw.Add(HlTune.BwTandem);
            var b = anchor >= 0 && anchor < Mechs.Count ? Mechs[anchor] : null; if (b != null && !b.Dead) b.Bw.Add(HlTune.BwTandem);
            Stats.At(by, Row).Tandems++;
            Emit(HlEv.Tandem, e.Id, by, e.X, e.CentreY, e.Z, dmg, Grade.Perfect, anchor);
        }

        void killBot(Enemy b)
        {
            if (b.Kind == EnemyKind.Part) { b.Alive = false; b.Hp = 0; partBroken(b); return; }   // GDD-D133 (RaidWarden): a leg or platform breaks: no scrap, 9 Bandwidth
            bool held = b.HeldBy != 0;   // GDD-D174 (EX-1, EX-2): a held unit's kill pays like a shut-off one's (GDD-D76: the normal half even on a Perfect)
            if (held) gripShot(b);   // GDD-D111: the boss was holding it
            b.Alive = false; b.Hp = 0;
            killedBy(b);   // GDD-D141 (kr0 2026-11-20): the last pilot to damage it files the monster in their bestiary (RaidPropaganda.cs)
            if (b.Climbing) { letGo(b); b.Y = FloorAt(b.X, b.Z, b.R, b.Y); }   // GDD-D104: shot off a wall, it falls and goes down where it lands
            var pl = b.LastBy >= 0 && b.LastBy < Mechs.Count ? Mechs[b.LastBy] : null;
            ScrapRange(b.Kind, out int lo, out int hi);
            int count = ScrapPayout.Cubes(Rules, new ScrapPayout.Kill
            {
                Rolled = lo + Rng.Range(0, hi - lo + 1),
                PerfectHeavy = b.LastKind == HitKind.Heavy && b.LastGrade == Grade.Perfect && b.Off <= 0 && !held && b.Vault < 0 && !b.Relay,   // GDD-D76: a shut-off enemy pays the normal half even on a Perfect (GDD-D174: so does one in the Juggernaut's fist); GDD-D166 (EX-6): a vault squad unit never doubles; GDD-D167: nor a relay unit
                EliteMul = b.Elite ? HlTune.EliteScrap : b.Kind == EnemyKind.Boss ? HlRoster.BossScrapMul * HlRoster.BossEase(LevelNo) * (b.Deck3 ? HlRoster.DeckEase : 1f) * (b.W != null ? HlWarden.ScrapMul : 1f)
                    : 1f,   // GDD-D134: the wave-3 Juggernaut pays x0.6
                Level = LevelNo, ScrapStorm = Has(Condition.ScrapStorm),
                Combo = pl != null ? pl.Combo : 1,
                CollapseKill = b.LastKind == HitKind.Collapse,   // T: the demolition bonus is for collapse and hazard kills only
                Trickle = b.Trickle,                             // GDD-D101: a trickle kill pays half, rounded once with the rest
            });
            count = SwarmStreamCubes(b, Rules, count);           // GDD-D244 (build default): a stream swarm unit pays a clean half of a normal one, rounded up
            bool tutFree = tutNoPay(b);                          // GDD-D213 (review M1): a training walker downed before HEAVY passes pays nothing (no farm)
            if (b.Called || tutFree) count = 0;                  // EX-2 (GDD-D147): a unit a boss called pays no scrap, no Bandwidth and no kill stats
            if (pl != null && !b.Called && !tutFree)
            {
                pl.Kills++; if (!b.Relay) pl.Bw.Add(b.Deck3 ? HlRoster.DeckBw : b.W != null ? HlWarden.KillBw : KillBandwidth(b.Kind) * SwarmBandwidthMul(b, Rules));   // GDD-D244 (build default, EX-5): a swarm unit pays half its Bandwidth   // GDD-D167, kr0 2026-11-22 ("3 none"): a relay guard or response pays no Bandwidth, as GDD-D169's cell guards   // GDD-D134: 25 for the wave-3 Juggernaut; GDD-D133 the Warden's
                var ks = Stats.At(pl.Idx, Row);
                if (b.Kind == EnemyKind.Drone || b.Kind == EnemyKind.Tick) ks.KillsDrone++; else ks.KillsWalker++;
                if (b.LastKind == HitKind.Light) ks.KillsLight++; else if (b.LastKind == HitKind.Heavy) ks.KillsHeavy++;
                else if (b.LastKind == HitKind.Collapse) ks.KillsCollapse++; else ks.KillsKnock++;
            }
            float sy = b.Kind == EnemyKind.Drone ? b.Y : b.Y + 2;
            if (b.Kind >= EnemyKind.Sniper) rosterDown(b);
            for (int k = 0; k < count; k++)
                Scraps.Add(new ScrapCube { X = b.X, Y = sy, Z = b.Z, Vx = (Rng.Float() - .5f) * 10, Vz = (Rng.Float() - .5f) * 10, Vy = 6 + Rng.Float() * 6, Worth = 1, Source = RaidStats.SrcKill });
            if (KillWave && b.Kind != EnemyKind.Boss) WaveKills++;   // GDD-D171: any mob killed counts toward the wave (a boss and its parts do not)
            Emit(HlEv.EnemyKilled, b.Id, (int)b.Kind, b.X, b.CentreY, b.Z, count, b.LastGrade);
            dropCrate(b);
            Emit(HlEv.ScrapDropped, count, 0, b.X, sy, b.Z);
            if (b.Id == ChargeBossId && Phase == ExtractPhase.Boss) bossDown();   // GDD-D101: wave 5's boss (or Elite) is down
        }

        // ---- GDD-D97: standing still. Every StillSample the mech's position goes into a ring that spans the StillWindow; it is still while every
        // sample lies under StillDist from where it stands now. Still runs the combo timer at StillComboRate (updatePlayer); Bandwidth is untouched.
        void updateStill(Mech p)
        {
            int every = Math.Max(1, (int)Math.Round(HlTune.StillSample * FixedClock.Hz));
            if (Tick % every == 0) { p.HistAt = (p.HistAt + 1) % p.HistX.Length; p.HistX[p.HistAt] = p.X; p.HistZ[p.HistAt] = p.Z; }
            float lim = Rules.StillDist * Rules.StillDist; bool still = true;
            for (int k = 0; k < p.HistX.Length && still; k++) if (Dist2(p.HistX[k], p.HistZ[k], p.X, p.Z) >= lim) still = false;
            if (still != p.Still) { p.Still = still; Emit(HlEv.Still, p.Idx, still ? 1 : 0, p.X, p.Y, p.Z); }
        }

        // ---- knockback: along the torso aim, bent a little toward a standing pillar within reach; a body that hits a
        // chunk on the way puts structural damage into it (game-feel review, item 4)

        internal void knockBot(Enemy b, float ux, float uz, float dist, float structural, int by)
        {
            if (b.Steadfast) return;   // GDD-D142: a locked or surging Elite is not knocked back
            // the nearest standing pillar inside a 30 degree cone around the aim pulls the knock up to 9 degrees its way
            float best = HlTune.KnockPullRange * HlTune.KnockPullRange, turn = 0; bool found = false;
            float cone = DetMath.Cos(HlTune.KnockPullCone * (DetMath.Pi / 180f));
            foreach (var c in District.Chunks)
            {
                if (c.Kind != ChunkKind.Pillar || c.State != ChunkState.Standing) continue;
                if (c.MaxY + 1 < b.Y || c.MinY > b.Y + b.H) continue;
                float dx = c.CentreX - b.X, dz = c.CentreZ - b.Z, d2 = dx * dx + dz * dz;
                if (d2 >= best || d2 < 1e-4f || (dx * ux + dz * uz) / (float)Math.Sqrt(d2) < cone) continue;
                best = d2; found = true;
                turn = DetMath.Atan2(ux * dz - uz * dx, ux * dx + uz * dz);   // signed angle from the aim to the pillar
            }
            if (found)
            {
                float max = HlTune.KnockPullDeg * DetMath.Pi / 180, a = Math.Max(-max, Math.Min(max, turn));
                float c0 = DetMath.Cos(a), s0 = DetMath.Sin(a);
                float nx = ux * c0 - uz * s0, nz = ux * s0 + uz * c0; ux = nx; uz = nz;
            }
            b.KnockT = HlTune.KnockTime; b.KVx = ux * dist / HlTune.KnockTime; b.KVz = uz * dist / HlTune.KnockTime;
            b.KStruct = structural; b.KnockBy = by; b.YankBy = 0;   // EX-4 (build): a knock that is not a winch yank takes the yank's fall credit away
            Emit(HlEv.Knock, b.Id, by, b.X, b.CentreY, b.Z, dist, Grade.None, ux, 0, uz);
        }

        // One tick of a knocked body. On a wall: damage the chunk it hit, stop.
        void stepKnock(Enemy b, float dt)
        {
            b.KnockT -= dt;
            float dx = b.KVx * dt, dz = b.KVz * dt; bool hitWall;
            if (b.Kind != EnemyKind.Drone)
            {
                bool g = true; float y0 = b.Y;
                int bl = MoveBody(ref b.X, ref b.Y, ref b.Z, ref b.Vy, ref g, dx, dz, b.R, b.H, Move.Gravity, dt);
                hitWall = bl != 0;
                if (!g && b.YankBy != 0) b.FallFrom = Math.Max(b.FallFrom, y0);   // GDD-D170 (4), review 2: a yanked sniper's fall counts from its perch
            }
            else
            {
                hitWall = DroneSolid(b.X + dx, b.Y, b.Z + dz, b.R);
                if (!hitWall) { b.X += dx; b.Z += dz; }
            }
            if (!hitWall) return;
            float l = (float)Math.Sqrt(b.KVx * b.KVx + b.KVz * b.KVz), ux = b.KVx / l, uz = b.KVz / l;
            b.KnockT = 0;
            if (b.KStruct <= 0) return;
            float cy = b.Kind == EnemyKind.Drone ? b.Y : b.Y + b.H * 0.5f;
            if (District.Ray(b.X, cy, b.Z, ux, 0, uz, b.R + 2.5f, out int hx, out int hy, out int hz, out _)
                || District.Ray(b.X, b.Y + 1.5f, b.Z, ux, 0, uz, b.R + 2.5f, out hx, out hy, out hz, out _))
            {
                var c = District.ChunkAtCell(hx, hy, hz);
                Emit(HlEv.KnockImpact, b.Id, c != null ? c.Id : 0, hx + .5f, hy + .5f, hz + .5f, b.KStruct);
                District.Damage(hx, hy, hz, b.KStruct, b.KnockBy);
            }
            b.KStruct = 0;
        }
    }
}
