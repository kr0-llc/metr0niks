using System;
using System.Collections.Generic;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    /// <summary>The action a Warden is telling (WardenState.Act). Appended only.</summary>
    public enum WardenAct : byte { None, Claw, Stomp, Hatch }

    /// <summary>GDD-D133: one Warden's state (Enemy.W; null on every other enemy). Hashed with its enemy (Raid.HashWarden).</summary>
    public sealed class WardenState
    {
        /// <summary>The leg parts by slot: 0 front_r, 1 rear_r, 2 front_l, 3 rear_l (WardenRigData.LegUpper order; the rig's "_r" side is the Warden's
        /// left, body x -). Null once broken.</summary>
        public readonly Enemy[] Legs = new Enemy[4];
        /// <summary>The rider platforms: 0 rider_platform_r (the Warden's left, body x -), 1 rider_platform_l. Null once broken.</summary>
        public readonly Enemy[] Plats = new Enemy[2];
        /// <summary>The seated riders by platform (rooftop snipers with Host set). Null once fallen or dead.</summary>
        public readonly Enemy[] Riders = new Enemy[2];
        public byte Broken;                               // a bit per broken leg (slot order)
        public WardenAct Act; public float ActT;          // the action in its tell, and the tell's seconds left
        public float BarrageCd, ClawCd, StompCd, HatchCd, RiderGap;
        /// <summary>The gait's phase source: metres walked, and radians turned (|heading change|), both summed per tick. The view's
        /// WardenGaitInput.Travel is Walked + WardenGait.TurnRadius x Turned.</summary>
        public float Walked, Turned;
        /// <summary>The last tick's turn rate, rad/s, + to the right (the sim's and Unity's yaw).</summary>
        public float TurnRate;
        public float StepAcc;                             // metres since the last footfall
        public byte Down; public float DownT;             // 0 standing, 1 coming down (DownT seconds left), 2 down on its belly
        public int Breaker = -1;                          // the mech that broke the last leg (the collapse's credit)
        public float StrikeT, StompT;                     // view only: seconds left of the claw strike and stomp poses (hashed, never read by a rule)

        public int LegsBroken { get { int n = 0; for (int l = 0; l < 4; l++) if ((Broken & (1 << l)) != 0) n++; return n; } }
        public bool LegBroken(int l) => (Broken & (1 << l)) != 0;
        public int RidersUp { get { int n = 0; foreach (var r in Riders) if (r != null && r.Alive) n++; return n; } }

        // ---- view hooks: pose weights 0..1 for WardenGait (pure of this state; no rule reads them)
        public float ClawOpen => Act == WardenAct.Claw ? Clamp01(1f - ActT / HlWarden.ClawTell) : 0f;
        public float ClawStrike => Clamp01(StrikeT / HlWarden.StrikeShow);
        public float Stomp => Act == WardenAct.Stomp ? Clamp01(1f - ActT / HlWarden.StompTell) : Clamp01(StompT / HlWarden.StompShow);
        public float Collapse => Down == 2 ? 1f : Down == 1 ? Clamp01(1f - DownT / HlWarden.CollapseTime) : 0f;
        public bool Hatching => Act == WardenAct.Hatch;
        static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }

    /// <summary>A Warden barrage shell in flight: lands at X, Y, Z when T runs out.</summary>
    public struct WardenShell { public float X, Y, Z, T, Dmg; public int From, Idx; }

    // GDD-D133 (Accepted 2026-11-18), with GDD-D133's switch on (RulesProfile.WardenUplink): the Warden is wave 5's boss. A huge slow crab: it lands staged
    // (GDD-D116) 30 m from the terminal, walks at 1.5 m/s inside the clear disc, two rooftop snipers ride its platforms (the hull takes half while one rides),
    // four breakable legs (each break staggers it, opens its eye, slows it; four bring it down), a barrage from its stacks, claws under the front, and below
    // half a stomp under the hull and tick packs from the belly. Its legs and platforms are EnemyKind.Part enemies (Host, Slot) that it moves each tick from
    // body-fixed offsets; they have no AI and stay out of the cap, the marks and Separate. Its riders are Sniper enemies with Host set: seated, they never hop,
    // and cannot see a mech under the hull. New sim code: DetMath only (TDD-D36). Numbers: HlWarden.
    public sealed partial class Raid
    {
        /// <summary>Barrage shells in flight (GDD-D133). Hashed only when any.</summary>
        public readonly List<WardenShell> WardenShells = new List<WardenShell>();

        /// <summary>GDD-D133: this wave's boss slot holds the Warden (the switch is on).</summary>
        public bool WardenWave => WaveTable.BossOf(Rules, Wave, LevelNo, out var k) && k == BossKind.Warden;

        // ---- body frame (DetMath): forward f = (sin h, cos h), right = (cos h, -sin h)

        static void Basis(float head, out float fx, out float fz) { fx = DetMath.Sin(head); fz = DetMath.Cos(head); }
        static void ToWorld(Enemy w, float fx, float fz, float lx, float lz, out float x, out float z) { x = w.X + lx * fz + lz * fx; z = w.Z - lx * fx + lz * fz; }
        static void ToLocal(Enemy w, float fx, float fz, float x, float z, out float lx, out float lz) { float dx = x - w.X, dz = z - w.Z; lx = dx * fz - dz * fx; lz = dx * fx + dz * fz; }
        /// <summary>Leg slot l's side: -1 the Warden's left (the rig's "_r"), +1 its right; and front +1, rear -1.</summary>
        public static float LegSideX(int l) => l < 2 ? -1f : 1f;
        public static float LegSideZ(int l) => (l & 1) == 0 ? 1f : -1f;
        public static float PlatSideX(int p) => p == 0 ? -1f : 1f;

        /// <summary>True when (x, z) lies under the hull's plan (HullHalfW x HullHalfD round its centre, turned with it).</summary>
        public static bool UnderHull(Enemy w, float x, float z)
        {
            Basis(w.Head, out float fx, out float fz); ToLocal(w, fx, fz, x, z, out float lx, out float lz);
            return Math.Abs(lx) <= HlWarden.HullHalfW && Math.Abs(lz) <= HlWarden.HullHalfD;
        }

        Enemy HostOf(Enemy e)
        {
            if (e.Host == 0) return null;
            foreach (var w in Enemies) if (w.Id == e.Host && w.W != null) return w.Alive ? w : null;
            return null;
        }

        // ---- the drop: queue code 6 on a Warden wave

        void spawnWarden()
        {
            int n = atPoint() && ChargeBossId == 0 && BossLandNode >= 0 ? BossLandNode
                : atPoint() ? pickPointLanding(HlWarden.HitR, 2f * HlWarden.HitY, HlWarden.LandFrom, HlWarden.LandMechClear)
                : pickBossSpawn();
            if (n < 0) return;
            var w = dropIn(EnemyKind.Boss, false, Nav.NX[n], Nav.NZ[n], Nav.NY[n]);
            wardenBody(w);
            if (atPoint() && ChargeBossId == 0) ChargeBossId = w.Id;   // GDD-D112: Extract needs it dead
        }

        /// <summary>A dropped-in boss body made a Warden: its state, hit size and hull. The wave's drop (spawnWarden) and the Lab's
        /// (SpawnWardenAt, RaidLab.cs) both use it, so the hull's numbers live here only (TDD-D47).</summary>
        void wardenBody(Enemy w)
        {
            w.Boss = BossKind.Warden; w.W = new WardenState();
            w.Exposed = (Rules.WeakPoints & ExposedBit(w)) != 0;   // GDD-D153 (8): dropIn marked it as a Juggernaut would; the Warden has its own bit
            w.R = HlWarden.HitR; w.H = 2f * HlWarden.HitY;
            w.Hp = w.MaxHp = HlWarden.HullHp * LevelScale.WalkerHp(Rules, LevelNo) * HlRoster.BossEase(LevelNo);   // GDD-D187: 2,700 at alert 2 (the Foundry Uplink)
        }

        /// <summary>Touch-down (landRoster): its legs, platforms and riders, its first timers.</summary>
        void landWarden(Enemy w)
        {
            var s = w.W;
            w.Phase = 1; w.State = EState.Hunt;
            s.BarrageCd = HlWarden.BarrageFirst; s.ClawCd = HlWarden.ClawFirst; s.HatchCd = HlWarden.HatchFirst; s.RiderGap = HlWarden.RiderFirst;
            float g = LevelScale.WalkerHp(Rules, LevelNo) * HlRoster.BossEase(LevelNo);
            for (int l = 0; l < 4; l++) s.Legs[l] = addPart(w, l, HlWarden.LegHp * g, HlWarden.LegR, HlWarden.LegH);
            for (int p = 0; p < 2; p++) s.Plats[p] = addPart(w, 4 + p, HlWarden.PlatHp * g, HlWarden.PlatR, HlWarden.PlatH);
            for (int p = 0; p < 2; p++)
            {
                var r = dropIn(EnemyKind.Sniper, false, w.X, w.Z, w.Y + HlWarden.SeatY);
                r.Dropping = false; r.Host = w.Id; r.Slot = p; r.Owner = -1;   // Owner -1: outside the cap (Wave5Minors), never killed with the hull
                r.Perch = -1; r.JumpIn = float.MaxValue; r.Marked = true;      // marked so the wave's tail never marks (and recalls) it; it never hops
                s.Riders[p] = r;
            }
            placeParts(w);
            Emit(HlEv.BossPhase, w.Id, 1, w.X, w.Y, w.Z, w.Hp / w.MaxHp);
        }

        // A leg (slot 0..3) or a platform (4, 5): no AI, moved by its host; marked at birth so the wave's marks skip it.
        Enemy addPart(Enemy w, int slot, float hp, float r, float h)
        {
            var e = new Enemy { Id = ++EnemyIds, Kind = EnemyKind.Part, Host = w.Id, Slot = slot, Owner = w.Id, Hp = hp, MaxHp = hp, R = r, H = h, Marked = true, DmgMul = w.DmgMul, Head = w.Head, X = w.X, Y = w.Y, Z = w.Z };
            Enemies.Add(e);
            return e;
        }

        /// <summary>Puts the legs, platforms and seated riders where the body carries them (body-fixed offsets; the hull drops CollapseDrop as it collapses).</summary>
        internal void placeParts(Enemy w)
        {
            var s = w.W;
            Basis(w.Head, out float fx, out float fz);
            float drop = HlWarden.CollapseDrop * s.Collapse;
            for (int l = 0; l < 4; l++)
            {
                var e = s.Legs[l]; if (e == null || !e.Alive) continue;
                ToWorld(w, fx, fz, LegSideX(l) * HlWarden.LegX, LegSideZ(l) * HlWarden.LegZ, out e.X, out e.Z); e.Y = w.Y; e.Head = w.Head;
            }
            for (int p = 0; p < 2; p++)
            {
                ToWorld(w, fx, fz, PlatSideX(p) * HlWarden.SeatX, HlWarden.SeatZ, out float x, out float z);
                var e = s.Plats[p];
                if (e != null && e.Alive) { e.X = x; e.Z = z; e.Y = w.Y + HlWarden.PlatY - drop; e.Head = w.Head; }
                var r = s.Riders[p];
                if (r != null && r.Alive && r.Host == w.Id) { r.X = x; r.Z = z; r.Y = w.Y + HlWarden.SeatY - drop; r.Vx = r.Vz = r.Vy = 0; }
            }
        }

        // A part's tick (RaidEnemies.updateBot): nothing of its own; a Blackout's timer still runs out (EnemyOn, as reboot, so a dimmed view wakes).
        void partTick(Enemy p, float realDt)
        {
            if (p.Off > 0 && (p.Off -= realDt) <= 0) { p.Off = 0; Emit(HlEv.EnemyOn, p.Id, (int)p.Kind, p.X, p.CentreY, p.Z); }
        }

        // ---- the Warden's tick (RaidEnemies.updateBot, once it has landed): Blackout, stagger, the collapse, barrage, claws, stomp, hatch, walk

        void wardenTick(Enemy w, float dt, float realDt)
        {
            var s = w.W;
            s.TurnRate = 0f; s.RiderGap -= realDt;   // the riders' spacing runs whatever the hull does
            if (s.StrikeT > 0) s.StrikeT = Math.Max(0f, s.StrikeT - realDt);
            if (s.StompT > 0) s.StompT = Math.Max(0f, s.StompT - realDt);
            for (int p = 0; p < 2; p++)
            {
                var r = s.Riders[p];
                if (r != null && !r.Alive) { s.Riders[p] = null; Emit(HlEv.RiderFall, r.Id, 1, r.X, r.Y, r.Z, p); }   // shot dead on its seat
            }
            if (s.Down == 1 && (s.DownT -= realDt) <= 0) collapseLand(w);   // it comes down in real time, through a stagger or a Blackout
            if (!w.Alive) return;
            w.Vx = w.Vz = 0f;
            if (w.Off > 0)
            {   // GDD-D133: Blackout shuts the hull off (3 s, Raid.shutOff's boss share): it does nothing, its tell is lost, its timers wait
                s.Act = WardenAct.None;
                if ((w.Off -= realDt) <= 0) reboot(w);
                endTick(w); return;
            }
            if (w.Stag > 0)
            {   // a leg break: its timers pause, its eye is open
                w.Stag = Math.Max(0f, w.Stag - dt);
                endTick(w); return;
            }
            if (w.Phase < 2 && w.Hp <= HlWarden.Phase2 * w.MaxHp)
            {
                w.Phase = 2; s.HatchCd = HlWarden.HatchFirst; s.StompCd = 0f;
                Emit(HlEv.BossPhase, w.Id, 2, w.X, w.Y, w.Z, w.Hp / w.MaxHp);
            }
            s.BarrageCd -= dt; s.ClawCd -= dt; s.StompCd -= dt; s.HatchCd -= dt;
            if (s.BarrageCd <= 0) barrage(w);
            if (s.Act != WardenAct.None) { if ((s.ActT -= dt) <= 0) finishAct(w); }
            else if (s.Down == 0)
            {
                Basis(w.Head, out float fx, out float fz);
                Mech t;
                if (w.Phase >= 2 && s.StompCd <= 0 && (t = stompTarget(w)) != null) startStomp(w, t);
                else if (s.ClawCd <= 0 && (t = clawTarget(w, fx, fz)) != null) startClaw(w, t, fx, fz);
                else if (w.Phase >= 2 && s.HatchCd <= 0) startHatch(w);
            }
            if (s.Act == WardenAct.None && s.Down == 0) walk(w, dt);
            endTick(w);
        }

        void endTick(Enemy w)
        {
            w.Weak = w.W.Down == 2 ? Math.Max(w.Stag, 1f) : w.Stag;   // the eye: open while staggered, for good once down
            placeParts(w);
        }

        // ---- walking: toward the nearest mech, turning at Turn rad/s, stopping WalkNear from it; the centre stays inside the clear disc

        void walk(Enemy w, float dt)
        {
            var s = w.W;
            var p = nearestPlayer(w.X, w.Z);
            if (p == null) return;
            float dx = p.X - w.X, dz = p.Z - w.Z, d = DetMath.Sqrt(dx * dx + dz * dz);
            float h0 = w.Head;
            if (d > 0.5f) w.Head = AngTo(w.Head, DetMath.Atan2(dx, dz), HlWarden.Turn, dt);
            float dh = w.Head - h0;
            if (dh > DetMath.Pi) dh -= DetMath.TwoPi; else if (dh < -DetMath.Pi) dh += DetMath.TwoPi;
            s.Turned += Math.Abs(dh); s.TurnRate = dh / dt;
            if (d <= HlWarden.WalkNear) return;
            Basis(w.Head, out float fx, out float fz);
            float fw = Math.Max(0f, (dx * fx + dz * fz) / d);
            float spd = HlWarden.Speed * Math.Max(0f, 1f - HlWarden.LegSlow * s.LegsBroken) * fw;
            if (spd <= 0f) return;
            float nx = w.X + fx * spd * dt, nz = w.Z + fz * spd * dt;
            if (Wave == Rules.Waves.Length)
            {   // the Uplink's clear disc: never step further out past its rim
                float disc = Math.Max(0f, ZoneFull - HlWarden.DiscInset);
                float n2 = Dist2(nx, nz, ExtractX, ExtractZ), c2 = Dist2(w.X, w.Z, ExtractX, ExtractZ);
                if (n2 > disc * disc && n2 > c2) return;
            }
            float mx = nx - w.X, mz = nz - w.Z, moved = DetMath.Sqrt(mx * mx + mz * mz);
            w.X = nx; w.Z = nz; w.Vx = mx / dt; w.Vz = mz / dt;
            s.Walked += moved;
            if ((s.StepAcc += moved) >= HlWarden.StepEvery) { s.StepAcc -= HlWarden.StepEvery; footfall(w); }
        }

        // A footfall: each standing leg's foot breaks the props (standing chunks no taller than PropMaxH at its floor) within StepR.
        void footfall(Enemy w)
        {
            var s = w.W;
            Basis(w.Head, out float fx, out float fz);
            float r2 = HlWarden.StepR * HlWarden.StepR; int W = District.Grid.W, D = District.Grid.D;
            for (int l = 0; l < 4; l++)
            {
                if (s.LegBroken(l)) continue;
                ToWorld(w, fx, fz, LegSideX(l) * HlWarden.FootX, LegSideZ(l) * HlWarden.FootZ, out float x, out float z);
                for (int i = 0; i < District.Chunks.Count; i++)
                {
                    var c = District.Chunks[i];
                    if (c == null || c.Kind == ChunkKind.Ground || c.State != ChunkState.Standing || c.Cells.Count == 0) continue;
                    if (c.MaxY + 1 - c.MinY > HlWarden.PropMaxH || c.MinY > w.Y + 1f || c.MaxY + 1 < w.Y) continue;
                    float nx = Math.Max(c.MinX, Math.Min(x, c.MaxX + 1)), nz = Math.Max(c.MinZ, Math.Min(z, c.MaxZ + 1));
                    if (Dist2(nx, nz, x, z) > r2) continue;
                    int cell = c.Cells[0];
                    District.Damage(cell % W, cell / (W * D), (cell / W) % D, HlWarden.StepStruct, -1);
                }
            }
        }

        // ---- the barrage: 4 shells along the aim at the nearest mech 18 to 70 m out, 6 m apart, centred where it stood; rings 2.0 s ahead, 0.15 s apart

        internal Mech barrageTarget(Enemy w)
        {
            Mech best = null; float bd = float.MaxValue, lo2 = HlWarden.BarrageLo * HlWarden.BarrageLo, hi2 = HlWarden.BarrageHi * HlWarden.BarrageHi;
            foreach (var q in Mechs)
            {
                if (q.Dead) continue;
                float d2 = Dist2(q.X, q.Z, w.X, w.Z);
                if (d2 < lo2 || d2 > hi2 || d2 >= bd) continue;   // strict: a tie keeps the lower pilot
                bd = d2; best = q;
            }
            return best;
        }

        void barrage(Enemy w)
        {
            var s = w.W;
            var t = barrageTarget(w);
            if (t == null) { s.BarrageCd = HlWarden.BarrageRetry; return; }
            float dx = t.X - w.X, dz = t.Z - w.Z, l = DetMath.Sqrt(dx * dx + dz * dz);
            float ux = l > 1e-3f ? dx / l : 0f, uz = l > 1e-3f ? dz / l : 1f;
            float floor = FloorAt(t.X, t.Z, 0.5f, t.Y + 1f);
            Emit(HlEv.WardenBarrage, w.Id, t.Idx, t.X, floor, t.Z, HlWarden.ShellRing, Grade.None, ux, 0f, uz);
            for (int i = 0; i < HlWarden.Shells; i++)
            {
                float off = (i - (HlWarden.Shells - 1) * 0.5f) * HlWarden.ShellGap;   // -9, -3, 3, 9: from its side outward
                float x = t.X + ux * off, z = t.Z + uz * off, y = FloorAt(x, z, 0.5f, floor + 4f);
                float tt = HlWarden.ShellRing + i * HlWarden.ShellStagger;
                WardenShells.Add(new WardenShell { X = x, Y = y, Z = z, T = tt, Dmg = HlWarden.ShellDmg * w.DmgMul, From = w.Id, Idx = i });
                Emit(HlEv.WardenShellRing, w.Id, i, x, y, z, tt);
            }
            s.BarrageCd = w.Phase >= 2 || s.Down != 0 ? HlWarden.BarrageEveryHalf : HlWarden.BarrageEvery;
        }

        void updateWardenShells(float dt)
        {
            for (int i = 0; i < WardenShells.Count;)
            {
                var s = WardenShells[i]; s.T -= dt;
                if (s.T > 0) { WardenShells[i] = s; i++; continue; }
                WardenShells.RemoveAt(i);
                wardenShellImpact(s);
            }
        }

        void wardenShellImpact(WardenShell s)
        {
            float r2 = HlWarden.ShellR * HlWarden.ShellR; int hit = 0;
            foreach (var q in Mechs)
            {
                if (q.Dead || Math.Abs(q.Y - s.Y) > Move.MechHeight || Dist2(q.X, q.Z, s.X, s.Z) > r2) continue;
                hitMech(q, (float)Math.Round(s.Dmg), 0, s.X, s.Y, s.Z); hit++;
            }
            for (int i = 0; i < Enemies.Count; i++)
            {
                var e = Enemies[i];
                if (!e.Alive || e.Dropping || e.Id == s.From || e.Host == s.From || Math.Abs(e.Y - s.Y) > 6f || Dist2(e.X, e.Z, s.X, s.Z) > r2) continue;
                hitEnemy(e, HlWarden.ShellEnemyDmg, -1, HitKind.Impact, Grade.None);
            }
            int cx0 = (int)Math.Floor(s.X), cy0 = (int)Math.Floor(s.Y - 0.05f), cz0 = (int)Math.Floor(s.Z);   // the city is chipped as by a mortar
            var done = blastDone; done.Clear();
            for (int k = 0; k < BlastOffsets.Length; k += 3)
            {
                int cx = cx0 + BlastOffsets[k], cy = cy0 + BlastOffsets[k + 1], cz = cz0 + BlastOffsets[k + 2];
                var c = District.ChunkAtCell(cx, cy, cz);
                if (c == null || c.Kind == ChunkKind.Ground || !done.Add(c.Id)) continue;
                District.Damage(cx, cy, cz, HlTune.MortarStruct, -1);
            }
            Emit(HlEv.WardenShell, s.From, hit, s.X, s.Y, s.Z, HlWarden.ShellR, Grade.None, s.Idx);
        }

        // ---- claws, stomp and hatch: a tell (Act, ActT), then the blow

        /// <summary>A grounded mech ClawLo to ClawHi beyond the hull's front edge and within ClawHalfDeg of the heading.</summary>
        internal bool InClaw(Enemy w, Mech q, float fx, float fz)
        {
            if (q.Dead || !q.Grounded || Math.Abs(q.Y - w.Y) > 4f) return false;
            ToLocal(w, fx, fz, q.X, q.Z, out float lx, out float lz);
            float ahead = lz - HlWarden.HullHalfD;
            if (ahead < HlWarden.ClawLo || ahead > HlWarden.ClawHi) return false;
            return lx * lx <= HlWarden.ClawTan2 * lz * lz;
        }

        Mech clawTarget(Enemy w, float fx, float fz)
        {
            foreach (var q in Mechs) if (InClaw(w, q, fx, fz)) return q;
            return null;
        }

        void startClaw(Enemy w, Mech t, float fx, float fz)
        {
            var s = w.W; s.Act = WardenAct.Claw; s.ActT = HlWarden.ClawTell; s.ClawCd = HlWarden.ClawEvery;   // every 5 s: tell to tell
            ToWorld(w, fx, fz, 0f, HlWarden.HullHalfD + (HlWarden.ClawLo + HlWarden.ClawHi) * 0.5f, out float x, out float z);
            Emit(HlEv.WardenClawTell, w.Id, t.Idx, x, w.Y, z, HlWarden.ClawTell, Grade.None, HlWarden.HullHalfD + HlWarden.ClawLo, HlWarden.HullHalfD + HlWarden.ClawHi, w.Head);
        }

        void doClaw(Enemy w)
        {
            var s = w.W;
            Basis(w.Head, out float fx, out float fz);
            int hit = 0; float dmg = HlWarden.ClawDmg * w.DmgMul;
            foreach (var q in Mechs)
            {
                if (!InClaw(w, q, fx, fz)) continue;
                hitMech(q, dmg, 1, q.X, q.Y, q.Z); hit++;
                float dx = q.X - w.X, dz = q.Z - w.Z, l = DetMath.Sqrt(dx * dx + dz * dz);
                float ux = l > 1e-3f ? dx / l : fx, uz = l > 1e-3f ? dz / l : fz;
                if (!q.Stats.Immune) { q.ShoveT = 0.3f; q.ShoveX = ux * HlWarden.ClawShove / 0.3f; q.ShoveZ = uz * HlWarden.ClawShove / 0.3f; }
            }
            s.StrikeT = HlWarden.StrikeShow;
            ToWorld(w, fx, fz, 0f, HlWarden.HullHalfD + (HlWarden.ClawLo + HlWarden.ClawHi) * 0.5f, out float x, out float z);
            Emit(HlEv.WardenClaw, w.Id, hit, x, w.Y, z, dmg);
        }

        /// <summary>A grounded mech within StompR of its centre (under the hull), on its floor.</summary>
        internal Mech stompTarget(Enemy w)
        {
            float r2 = HlWarden.StompR * HlWarden.StompR;
            foreach (var q in Mechs) if (!q.Dead && q.Grounded && Math.Abs(q.Y - w.Y) <= 4f && Dist2(q.X, q.Z, w.X, w.Z) <= r2) return q;
            return null;
        }

        void startStomp(Enemy w, Mech t)
        {
            var s = w.W; s.Act = WardenAct.Stomp; s.ActT = HlWarden.StompTell; s.StompCd = HlWarden.StompEvery;
            Emit(HlEv.WardenStompTell, w.Id, t.Idx, w.X, w.Y, w.Z, HlWarden.StompTell, Grade.None, HlWarden.StompR);
        }

        void doStomp(Enemy w)
        {
            var s = w.W;
            float r2 = HlWarden.StompR * HlWarden.StompR, dmg = HlWarden.StompDmg * w.DmgMul; int hit = 0;
            foreach (var q in Mechs)
            {
                if (q.Dead || !q.Grounded || Math.Abs(q.Y - w.Y) > 4f || Dist2(q.X, q.Z, w.X, w.Z) > r2) continue;
                hitMech(q, dmg, 1, q.X, q.Y, q.Z); hit++;
            }
            s.StompT = HlWarden.StompShow;
            Emit(HlEv.WardenStomp, w.Id, hit, w.X, w.Y, w.Z, HlWarden.StompR);
        }

        void startHatch(Enemy w)
        {
            var s = w.W; s.Act = WardenAct.Hatch; s.ActT = HlWarden.HatchTell; s.HatchCd = HlWarden.HatchEvery;
            Emit(HlEv.WardenHatch, w.Id, 0, w.X, w.Y + HlWarden.BellyY, w.Z, HlWarden.HatchTell);
        }

        // The belly hatch: a tick pack (4, more with the level, at most 6) drops from under the hull; it dies with the Warden (Owner) and is outside the cap.
        void doHatch(Enemy w)
        {
            var s = w.W;
            int n = HlWarden.HatchCount(LevelNo);
            for (int i = 0; i < n; i++)
            {
                float a = i * DetMath.TwoPi / n, rr = 3f;
                float x = w.X + DetMath.Cos(a) * rr, z = w.Z + DetMath.Sin(a) * rr;
                float floor = FloorAt(x, z, HlRoster.TickRadius, w.Y + 2f);
                var t = dropIn(EnemyKind.Tick, false, x, z, floor);
                t.Owner = w.Id; t.Y = floor + HlWarden.BellyY;
            }
            Emit(HlEv.WardenHatch, w.Id, n, w.X, w.Y + HlWarden.BellyY, w.Z, 0f);
        }

        void finishAct(Enemy w)
        {
            var a = w.W.Act; w.W.Act = WardenAct.None; w.W.ActT = 0f;
            if (a == WardenAct.Claw) doClaw(w);
            else if (a == WardenAct.Stomp) doStomp(w);
            else if (a == WardenAct.Hatch) doHatch(w);
        }

        // ---- the hull's damage (Raid.hitEnemy): half while a rider rides

        float wardenHullMul(Enemy w) => w.W.RidersUp > 0 ? HlWarden.RiderHullMul : 1f;

        // ---- a part broke (Raid.killBot): 9 Bandwidth to the breaker; a leg staggers it and, the fourth, brings it down; a platform drops its rider

        void partBroken(Enemy p)
        {
            var pl = p.LastBy >= 0 && p.LastBy < Mechs.Count ? Mechs[p.LastBy] : null;
            if (pl != null && !pl.Dead) pl.Bw.Add(HlWarden.PartBw);
            var w = HostOf(p);
            if (w == null) return;
            var s = w.W;
            if (p.Slot < 4)
            {
                s.Broken |= (byte)(1 << p.Slot); s.Legs[p.Slot] = null; s.Breaker = p.LastBy;
                int n = s.LegsBroken;
                Emit(HlEv.WardenLegBreak, w.Id, p.Slot, p.X, p.Y + p.H * 0.5f, p.Z, n, Grade.None, p.LastBy);
                w.Stag = HlWarden.LegStagger; w.Weak = Math.Max(w.Weak, HlWarden.LegStagger); s.Act = WardenAct.None; s.ActT = 0f;   // the tell is lost
                Emit(HlEv.Stagger, w.Id, p.LastBy, w.X, w.CentreY, w.Z);
                if (n >= 4 && s.Down == 0)
                {
                    s.Down = 1; s.DownT = HlWarden.CollapseTime;
                    Emit(HlEv.WardenCollapse, w.Id, 0, w.X, w.Y, w.Z, HlWarden.CollapseTime, Grade.None, HlWarden.HullHalfW, HlWarden.HullHalfD, w.Head);
                }
            }
            else
            {
                int slot = p.Slot - 4; s.Plats[slot] = null;
                Emit(HlEv.WardenPlatformBreak, w.Id, slot, p.X, p.Y, p.Z, 0f, Grade.None, p.LastBy);
                var r = s.Riders[slot];
                if (r != null && r.Alive) unseat(s, r, slot);
            }
        }

        // The rider drops to the street (RaidSniper.sniperBody's fall: SniperFallDmg and SniperStun on landing) and fights on as a sniper.
        void unseat(WardenState s, Enemy r, int slot)
        {
            s.Riders[slot] = null;
            r.Host = 0; r.FallFrom = r.Y; r.Vy = 0;   // Slot kept until it lands (sniperBody: the rider's flat fall)
            r.Perch = -1; r.Wind = 0; r.State = EState.Hunt;
            r.JumpIn = HlRoster.SniperRetry; r.Marked = false;
            Emit(HlEv.RiderFall, r.Id, 0, r.X, r.Y, r.Z, slot);
        }

        // ---- four legs: the hull lands (Down 2) CollapseTime after the fourth break

        void collapseLand(Enemy w)
        {
            var s = w.W;
            s.Down = 2; s.DownT = 0f; s.Act = WardenAct.None;
            Basis(w.Head, out float fx, out float fz);
            int hit = 0;
            foreach (var q in Mechs)
            {
                if (q.Dead || Math.Abs(q.Y - w.Y) > 6f) continue;
                ToLocal(w, fx, fz, q.X, q.Z, out float lx, out float lz);
                if (Math.Abs(lx) > HlWarden.HullHalfW || Math.Abs(lz) > HlWarden.HullHalfD) continue;
                hitMech(q, HlWarden.CollapseMechDmg, 2, q.X, q.Y, q.Z); hit++;
            }
            for (int i = 0; i < Enemies.Count; i++)
            {
                var e = Enemies[i];
                if (!e.Alive || e.Dropping || e == w || e.Host == w.Id || Math.Abs(e.Y - w.Y) > 6f) continue;
                ToLocal(w, fx, fz, e.X, e.Z, out float lx, out float lz);
                if (Math.Abs(lx) > HlWarden.HullHalfW || Math.Abs(lz) > HlWarden.HullHalfD) continue;
                hitEnemy(e, HlWarden.CollapseEnemyDmg, -1, HitKind.Collapse, Grade.None);
            }
            w.H = 2f * (HlWarden.HitY - HlWarden.CollapseDrop);   // the hit sphere comes down with the hull
            Emit(HlEv.WardenCollapse, w.Id, 1, w.X, w.Y, w.Z, hit, Grade.None, HlWarden.HullHalfW, HlWarden.HullHalfD, w.Head);
            float cut = (float)Math.Round(HlWarden.CollapseHullCut * w.MaxHp);   // 25% of its full hull health, armour and riders aside
            if (s.Breaker >= 0) w.LastBy = s.Breaker;
            w.LastKind = HitKind.Collapse; w.LastGrade = Grade.None;
            w.Hp -= cut; w.Flash = 0.12f;
            Emit(HlEv.EnemyHit, w.Id, s.Breaker, w.X, w.CentreY, w.Z, cut);
            w.Weak = Math.Max(w.Weak, 1f);
            if (w.Hp <= 0) killBot(w);
        }

        // ---- the riders: seated rooftop snipers (RaidSniper.sniperAI hands a seated one here). They fire in turn, RiderGap apart at least, with the
        // sniper's tell, body lock and shot (GDD-D118), at the nearest mech they can see that is not under the hull.

        void riderAI(Enemy b, float dt)
        {
            var w = HostOf(b);
            if (w == null) { b.Host = 0; b.FallFrom = b.Y; return; }   // defensive: the hull is gone, it falls
            var s = w.W;
            b.Cd -= dt * (b.Overclocked ? Rules.EnemyOverclockMul : 1f);
            float ex = b.X, ey = b.Y + b.H * 0.8f, ez = b.Z;
            var p = riderTarget(w, ex, ey, ez);
            if (p != null) b.Head = AngTo(b.Head, DetMath.Atan2(p.X - b.X, p.Z - b.Z), 6f, dt);
            float cy = p != null ? p.Y + Move.ChestY : 0f;
            if (b.Wind <= 0)
            {
                if (p == null || b.Cd > 0 || s.RiderGap > 0) return;
                b.Wind = HlRoster.SniperWind; b.Ax = p.X; b.Ay = cy; b.Az = p.Z;
                s.RiderGap = HlWarden.RiderGap;   // the other rider's shot comes RiderGap after this one at the soonest
                Emit(HlEv.SniperTell, b.Id, 0, ex, ey, ez, HlRoster.SniperWind);
                return;
            }
            if (p == null) { b.Wind = 0; b.Cd = 0.6f; Emit(HlEv.SniperTell, b.Id, 1, ex, ey, ez, 0); return; }   // lost it (under the hull, or behind a wall)
            float was = b.Wind; b.Wind -= dt;
            if (b.Wind > HlRoster.SniperLockAt) { b.Ax = p.X; b.Ay = cy; b.Az = p.Z; }
            else if (was > HlRoster.SniperLockAt) Emit(HlEv.SniperLock, b.Id, 0, ex, ey, ez, 0, Grade.None, b.Ax, b.Ay, b.Az);
            if (b.Wind > 0) return;
            b.Wind = 0; b.Cd = HlRoster.SniperEvery;
            fireSniper(b, ex, ey, ez);
        }

        /// <summary>The nearest living mech a seated rider can see: within the sniper's sight, in line of sight, and not under the hull.</summary>
        internal Mech riderTarget(Enemy w, float ex, float ey, float ez)
        {
            Mech best = null; float bd = HlRoster.SniperSight * HlRoster.SniperSight;
            foreach (var q in Mechs)
            {
                if (q.Dead) continue;
                float d2 = Dist2(q.X, q.Z, ex, ez);
                if (d2 >= bd || UnderHull(w, q.X, q.Z)) continue;
                if (!Los(ex, ey, ez, q.X, q.Y + Move.ChestY, q.Z)) continue;
                bd = d2; best = q;
            }
            return best;
        }

        // ---- the Warden dies (Raid.rosterDown, before its parts and ticks go with it): seated riders drop to the street and fight on

        void wardenDown(Enemy w)
        {
            var s = w.W;
            for (int p = 0; p < 2; p++) { var r = s.Riders[p]; if (r != null && r.Alive) unseat(s, r, p); }   // shells in flight still land
        }

        // ---- hashing (Raid.StateHash): only Wardens, their parts and seated riders, and live shells

        void HashWarden(ref StateHasher h, Enemy e)
        {
            h.U(0x3A2D); h.U((ulong)e.Boss); h.U((ulong)e.Host); h.U((ulong)(e.Slot + 1));
            var s = e.W; if (s == null) return;
            foreach (var x in s.Legs) h.U((ulong)(x != null ? x.Id : 0));
            foreach (var x in s.Plats) h.U((ulong)(x != null ? x.Id : 0));
            foreach (var x in s.Riders) h.U((ulong)(x != null ? x.Id : 0));
            h.U(s.Broken); h.U((ulong)s.Act); h.F(s.ActT);
            h.F(s.BarrageCd); h.F(s.ClawCd); h.F(s.StompCd); h.F(s.HatchCd); h.F(s.RiderGap);
            h.F(s.Walked); h.F(s.Turned); h.F(s.TurnRate); h.F(s.StepAcc);
            h.U(s.Down); h.F(s.DownT); h.U((ulong)(s.Breaker + 1)); h.F(s.StrikeT); h.F(s.StompT);
        }

        void HashWardenShells(ref StateHasher h)
        {
            if (WardenShells.Count == 0) return;
            h.U(0x3A2E); h.U((ulong)WardenShells.Count);
            foreach (var s in WardenShells) { h.F(s.X); h.F(s.Y); h.F(s.Z); h.F(s.T); h.F(s.Dmg); h.U((ulong)s.From); h.U((ulong)s.Idx); }
        }
    }
}
