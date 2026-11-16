using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Hardlight.Gen;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // Investigation, not a rule (research/2026-11-16-boss-event-findings.md): why kr0 did not see the Juggernaut's fist smash, why shooting the held drone is
    // hard, how the sniper aims, how many minor mobs pile up during the boss event, and how much floor the boss has at the uplink. Nothing here asserts a
    // rule and nothing is autopilot: every mech is a scripted PilotInput (stand, or fire at a chosen target id).
    // Run: unity command test run --mode EditMode --filter HardlightBossEventMeasure. Output: Assert.Pass text and, when BOSS_PROBE_OUT is set, a file there.
    public static class BossEventProbe
    {
        const int HZ = (int)FixedClock.Hz;
        public static Raid Make(int level, int seed = HlTune.Seed)
        {
            var l = new[] { Loadout.Starter() };
            var r = new Raid(seed, 1, true, seed, HlTune.MechSpeed, l, level);
            r.Dev.God = true;
            return r;
        }

        // The mech stands 3 m from the terminal and holds E through the real activation (round 2: the dev jump is not staged, GDD-D116). Before round 2 this was a dev jump to
        // wave 5 (the "Before" tables of the findings). `before` runs at the lit terminal, before the hold (the planted approach leftovers).
        public static Raid AtActivation(int level, int seed = HlTune.Seed, float stand = 3f, Action<Raid> before = null)
        {
            var r = BossStage.AtApproach(1, level, seed, freeze: false, god: true);
            before?.Invoke(r);
            BossStage.Activate(r, null, stand);
            r.Events.Clear();
            return r;
        }

        public static PilotInput Stand(Raid r) { var m = r.Mechs[0]; Raid.Forward(m.Aim, out float fx, out float fz); return PilotInput.Make(0, 0, m.X + fx * 40, m.Y + HlTune.EyeHeight, m.Z + fz * 40, 0); }

        public static PilotInput FireAt(Raid r, float x, float y, float z, bool fire)
            => PilotInput.Make(0, 0, x, y, z, fire ? PilotInput.Fire : (byte)0);

        public static Enemy Find(Raid r, EnemyKind k) { foreach (var e in r.Enemies) if (e.Alive && e.Kind == k) return e; return null; }

        static int Count(Raid r, Func<Enemy, bool> f) { int n = 0; foreach (var e in r.Enemies) if (e.Alive && f(e)) n++; return n; }

        // ---- 1. the pillars near the terminal, and the slam rules

        // The cap beam on each pillar, as RaidBoss.ensureCaps builds it.
        static int[] CapOf(Raid r)
        {
            var capOf = new int[r.District.Chunks.Count];
            foreach (var c in r.District.Chunks) if (c.Kind == ChunkKind.Cap) foreach (int pid in c.Holds) if (pid < capOf.Length) capOf[pid] = c.Id;
            return capOf;
        }

        // The slam's target rule (RaidBoss.slamTarget, without the "span the boss stands on" filter): a standing pillar with a standing cap within `reach` of the boss and
        // within `mechRange` of the mech.
        static int EligiblePillars(Raid r, int[] capOf, float bx, float bz, float mx, float mz, float reach, float mechRange)
        {
            int n = 0;
            foreach (var c in r.District.Chunks)
            {
                if (c.Kind != ChunkKind.Pillar || c.State != ChunkState.Standing || capOf[c.Id] == 0) continue;
                if (r.District.Chunks[capOf[c.Id]].State != ChunkState.Standing) continue;
                float bd = (c.CentreX - bx) * (c.CentreX - bx) + (c.CentreZ - bz) * (c.CentreZ - bz), md = (c.CentreX - mx) * (c.CentreX - mx) + (c.CentreZ - mz) * (c.CentreZ - mz);
                if (bd <= reach * reach && md < mechRange * mechRange) n++;
            }
            return n;
        }

        public static string Pillars(int seed = HlTune.Seed)
        {
            var r = Make(1, seed); var sb = new StringBuilder(); var capOf = CapOf(r);
            float ex = r.ExtractX, ez = r.ExtractZ, ey = r.ExtractY;
            int total = 0, capped = 0; foreach (var c in r.District.Chunks) if (c.Kind == ChunkKind.Pillar) { total++; if (capOf[c.Id] != 0) capped++; }
            sb.AppendLine($"seed {seed}: terminal ({ex:0},{ey:0},{ez:0}), ExtractR {r.Level.ExtractR}, district {r.District.Grid.W}x{r.District.Grid.D} m; pillars {total}, with a cap beam {capped}");
            float nearest = float.MaxValue; Chunk nc = null;
            foreach (var c in r.District.Chunks)
            {
                if (c.Kind != ChunkKind.Pillar || capOf[c.Id] == 0) continue;
                float d = (float)Math.Sqrt((c.CentreX - ex) * (c.CentreX - ex) + (c.CentreZ - ez) * (c.CentreZ - ez));
                if (d < nearest) { nearest = d; nc = c; }
            }
            sb.AppendLine($"nearest capped pillar to the terminal: {nearest:0.0} m at ({nc.CentreX:0},{nc.CentreY:0},{nc.CentreZ:0}) y {nc.MinY}-{nc.MaxY}");
            foreach (float rad in new[] { 30f, 45f, 60f, 75f, 90f, 120f })
            {
                int n = 0; foreach (var c in r.District.Chunks) if (c.Kind == ChunkKind.Pillar && capOf[c.Id] != 0 && (c.CentreX - ex) * (c.CentreX - ex) + (c.CentreZ - ez) * (c.CentreZ - ez) <= rad * rad) n++;
                sb.AppendLine($"  capped pillars within {rad:0} m of the terminal: {n}");
            }
            // every boss position inside the zone on a nav node: how many have an eligible pillar for a mech standing at the terminal, and for a mech anywhere in the zone
            int nodes = 0, okMechAtTerminal = 0, okAny = 0;
            for (int n = 0; n < r.Nav.Count; n++)
            {
                if (!r.Nav.Alive[n] || Math.Abs(r.Nav.NY[n] - ey) > HlTune.AroundFloor) continue;
                float dx = r.Nav.NX[n] - ex, dz = r.Nav.NZ[n] - ez; if (dx * dx + dz * dz > 45f * 45f) continue;
                nodes++;
                if (EligiblePillars(r, capOf, r.Nav.NX[n], r.Nav.NZ[n], ex + 3, ez, HlRoster.BossSlamReach, HlRoster.BossSlamMechRange) > 0) okMechAtTerminal++;
                if (EligiblePillars(r, capOf, r.Nav.NX[n], r.Nav.NZ[n], r.Nav.NX[n], r.Nav.NZ[n], HlRoster.BossSlamReach, HlRoster.BossSlamMechRange) > 0) okAny++;
            }
            sb.AppendLine($"nav nodes inside the 45 m zone at the pad's floor: {nodes}; with an eligible pillar for the boss standing there and the mech at the terminal: {okMechAtTerminal}; with the mech beside the boss: {okAny}");
            return sb.ToString();
        }

        sealed class Tally { public int Slam, Throw, BlockUp, Charge, Grab, GripBreak, Call; public float P2 = -1, P3 = -1; public float FirstSlam = -1, FirstThrow = -1, FirstBlock = -1, FirstCharge = -1; }

        static void Read(Raid r, Enemy boss, Tally t, float clock)
        {
            foreach (var e in r.Events)
            {
                if (boss == null || e.A != boss.Id) continue;
                switch (e.Type)
                {
                    case HlEv.BossSlam: case HlEv.Smash: t.Slam++; if (t.FirstSlam < 0) t.FirstSlam = clock; break;   // round 2: the ground smash (GDD-D119) counts as a slam
                    case HlEv.BossThrow: t.Throw++; if (t.FirstThrow < 0) t.FirstThrow = clock; break;
                    case HlEv.BossBlockUp: t.BlockUp++; if (t.FirstBlock < 0) t.FirstBlock = clock; break;
                    case HlEv.WalkerCharge: t.Charge++; if (t.FirstCharge < 0) t.FirstCharge = clock; break;
                    case HlEv.BossGrab: t.Grab++; break;
                    case HlEv.BossGripBreak: t.GripBreak++; break;
                    case HlEv.BossCall: t.Call++; break;
                    case HlEv.BossPhase: if (e.B == 2 && t.P2 < 0) t.P2 = clock; if (e.B == 3 && t.P3 < 0) t.P3 = clock; break;
                }
            }
            r.Events.Clear();
        }

        // 60 s with the boss alone (no wave: the queue is emptied after it lands, the minors are cleared) and a mech that stands in the zone.
        //   mode 0: stands and does not shoot (the boss keeps its health, so it never leaves phase 1)
        //   mode 1: stands and holds fire on the boss's centre
        //   mode 2: stands, does not shoot, and the boss is set to 60% health (phase 2 from the start)
        public static string BossAlone(int level, int mode, float seconds = 60f)
        {
            var r = AtActivation(level);
            var m = r.Mechs[0];
            Enemy boss = null; int guard = 0;
            while ((boss = Find(r, EnemyKind.Boss)) == null || boss.Dropping) { r.Step(new[] { Stand(r) }); r.Events.Clear(); if (++guard > 1200) return "boss never landed"; }
            r.Queue.Clear(); foreach (var e in r.Enemies) if (e.Kind != EnemyKind.Boss) e.Alive = false;
            if (mode == 2) boss.Hp = boss.MaxHp * 0.6f;
            var t = new Tally(); float start = r.Clock, minD = 1e9f, maxD = 0; int ticks = (int)(seconds * HZ);
            for (int i = 0; i < ticks; i++)
            {
                boss = Find(r, EnemyKind.Boss); if (boss == null) break;
                float dd = (float)Math.Sqrt((boss.X - m.X) * (boss.X - m.X) + (boss.Z - m.Z) * (boss.Z - m.Z)); minD = Math.Min(minD, dd); maxD = Math.Max(maxD, dd);
                bool fire = mode == 1 && m.Over <= 0 && m.Heat < 70;
                r.Step(new[] { FireAt(r, boss.X, boss.CentreY, boss.Z, fire) });
                Read(r, boss, t, r.Clock - start);
                if (m.Dead) break;
            }
            boss = Find(r, EnemyKind.Boss);
            return $"level {level} mode {mode} ({new[] { "stand, no fire", "stand, fire at boss", "stand, no fire, boss at 60% hp" }[mode]}) {seconds:0} s: slams {t.Slam} (first {t.FirstSlam:0.0}), throws {t.Throw}, grabs {t.Grab}, blocks {t.BlockUp} (first {t.FirstBlock:0.0}), charges {t.Charge} (first {t.FirstCharge:0.0}), phase2 at {t.P2:0.0}, phase3 at {t.P3:0.0}; boss hp {(boss != null ? boss.Hp : 0):0}/{(boss != null ? boss.MaxHp : 0):0}; boss-mech distance {minD:0}-{maxD:0} m; mech armour {m.Armor:0}";
        }


        // Control: the same boss in phase 2 where pillars exist (the nearest capped pillar to the terminal, 214 m away on the avenue deck), mech and boss both near it, 60 s.
        // Shows the slam works and how often it fires when a target is in reach. dx: how far from the pillar the mech stands.
        public static string SlamAtPillar(int level, float dx = 14f)
        {
            var r = Make(level); var capOf = CapOf(r); var m = r.Mechs[0];
            Chunk best = null; float bd = float.MaxValue;
            foreach (var c in r.District.Chunks) if (c.Kind == ChunkKind.Pillar && capOf[c.Id] != 0) { float d = (c.CentreX - r.ExtractX) * (c.CentreX - r.ExtractX) + (c.CentreZ - r.ExtractZ) * (c.CentreZ - r.ExtractZ); if (d < bd) { bd = d; best = c; } }
            r.DevTeleport(m, best.CentreX - dx, best.CentreZ); r.Queue.Clear(); r.ClearEnemies();
            var b = r.SpawnAt(EnemyKind.Boss, false, (float)Math.Round(best.CentreX + 8f), (float)Math.Round(best.CentreZ + 8f));
            b.Dropping = false; b.Y = r.FloorAt(b.X, b.Z, b.R, m.Y + 1.5f); b.Vy = 0;
            b.Phase = 2; b.Aux = 0; b.Cd = 999; b.Swarm = 999; b.BlockCd = 999; b.ThrowCd = 999; b.Hp = b.MaxHp * 0.6f; b.Head = (float)Math.Atan2(m.X - b.X, m.Z - b.Z);
            var t = new Tally(); float first = -1;
            for (int i = 0; i < 60 * HZ; i++)
            {
                var bb = Find(r, EnemyKind.Boss); if (bb == null) break;
                r.Step(new[] { FireAt(r, bb.X, bb.CentreY, bb.Z, false) }); Read(r, bb, t, i / (float)HZ);
            }
            return $"level {level}: capped pillar at ({best.CentreX:0},{best.CentreZ:0}), boss near it in phase 2, mech {dx:0} m west of it, 60 s: slams {t.Slam} (first at {t.FirstSlam:0.0} s), charges {t.Charge}";
        }

        // ---- 2. shooting the held drone

        // The camera's ray as HlAim.Point casts it: the chase camera (Distance 21, Height 9.5 above the feet, pitch 12 deg: about 20.5 m behind and 13.9 m above the mech's feet)
        // looking at `tx,ty,tz`; the aim point is where the ray first meets an enemy sphere (HitRadius) or the grid. Returns the id of the enemy the cursor lands on.
        static void CursorAim(Raid r, Mech m, float tx, float ty, float tz, out float ax, out float ay, out float az, out int onId)
        {
            Raid.Forward(m.Aim, out float fx, out float fz);
            float ox = m.X - fx * 20.5f, oy = m.Y + 13.9f, oz = m.Z - fz * 20.5f;
            float dx = tx - ox, dy = ty - oy, dz = tz - oz, l = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz); dx /= l; dy /= l; dz /= l;
            float skip = 20.5f, best = HlAimReach; onId = 0;
            foreach (var e in r.Enemies)
                if (e.Alive && Raid.RaySphere(ox, oy, oz, dx, dy, dz, e.X, e.CentreY, e.Z, Raid.HitRadius(e), out float t) && t > skip && t < best) { best = t; onId = e.Id; }
            if (r.District.Ray(ox + dx * skip, oy + dy * skip, oz + dz * skip, dx, dy, dz, best - skip, out _, out _, out _, out float wd) && skip + wd < best) { best = skip + wd; onId = 0; }
            ax = ox + dx * best; ay = oy + dy * best; az = oz + dz * best;
        }
        const float HlAimReach = 260f;

        // A boss `dist` m ahead of the mech, ready to throw, with a hovering drone beside it. aimMode: 0 muzzle line straight at the drone's centre, 1 the camera cursor on
        // the drone's centre (HlAim), 2 muzzle line at the boss's centre (a pilot shooting "at the boss"). Reaction: seconds after the grab starts before the pilot aims at the drone
        // (until then the mech fires at the boss's centre). Returns the outcome with the real hit code.
        public static string HeldDrone(int level, float dist, int aimMode, float reaction)
        {
            var r = Make(level); var m = r.Mechs[0];
            r.DevTeleport(m, m.X, m.Z); m.Aim = (float)Math.PI / 2; Raid.Forward(m.Aim, out float fx, out float fz);
            r.Queue.Clear(); r.ClearEnemies();
            var b = r.SpawnAt(EnemyKind.Boss, false, (float)Math.Round(m.X + fx * dist), (float)Math.Round(m.Z + fz * dist));
            b.Dropping = false; b.Y = r.FloorAt(b.X, b.Z, b.R, m.Y + 1.5f); b.Vy = 0;
            b.Phase = 1; b.Cd = 999; b.Aux = 999; b.Swarm = 999; b.BlockCd = 999; b.ThrowCd = 0; b.SmashCd = 999; b.Hp = b.MaxHp = 1e6f; b.Head = (float)Math.Atan2(m.X - b.X, m.Z - b.Z);
            var d = r.SpawnAt(EnemyKind.Drone, false, b.X + 4f, b.Z + 6f); d.Dropping = false; d.Vy = 0; d.Y = b.Y + 8f; d.Cd = 9999f; d.Wind = 0;
            r.Events.Clear();
            float hp0 = d.Hp; int dHits = 0, bHits = 0, shots = 0; float dDmg = 0; float tGrab = -1, tKill = -1, tThrow = -1, tNow = 0; string firstBlock = "";
            int guard = 0; var held = new List<string>();
            for (int i = 0; i < 6 * HZ; i++)
            {
                if (b.State == EState.Grab || b.State == EState.Throw) { if (tGrab < 0) tGrab = tNow; }
                float since = tGrab < 0 ? -1 : tNow - tGrab;
                PilotInput inp;
                if (tGrab < 0) inp = FireAt(r, b.X, b.CentreY, b.Z, false);          // not grabbed yet: nobody fires
                else
                {
                    bool aimDrone = aimMode != 2 && since >= reaction;
                    float tx = aimDrone ? d.X : b.X, ty = aimDrone ? d.CentreY : b.CentreY, tz = aimDrone ? d.Z : b.Z;
                    if (aimDrone && aimMode == 1) CursorAim(r, m, tx, ty, tz, out tx, out ty, out tz, out int on);
                    inp = FireAt(r, tx, ty, tz, m.Over <= 0 && m.Heat < 90);
                }
                r.Step(new[] { inp }); tNow += FixedClock.Dt;
                foreach (var e in r.Events)
                {
                    if (e.Type == HlEv.Shot) shots++;
                    if (e.Type == HlEv.EnemyHit) { if (e.A == d.Id) { dHits++; dDmg += e.V; } else if (e.A == b.Id) bHits++; }
                    if (e.Type == HlEv.BossGripBreak && e.B == d.Id && tKill < 0) tKill = tNow;
                    if (e.Type == HlEv.BossThrow && tThrow < 0) tThrow = tNow;
                }
                r.Events.Clear();
                if (tKill >= 0 || tThrow >= 0) break;
                if (++guard > 6 * HZ) break;
            }
            string outcome = tKill >= 0 ? $"drone shot dead {tKill - tGrab:0.00} s after the grab began" : tThrow >= 0 ? $"THROWN {tThrow - tGrab:0.00} s after the grab (drone had taken {dDmg:0}/{hp0:0})" : "no outcome";
            string[] am = { "muzzle on drone", "camera cursor on drone", "muzzle on boss" };
            return $"level {level} boss {dist:0} m away, {am[aimMode]}, reaction {reaction:0.0} s: {outcome}; hits on drone {dHits} ({dDmg:0} dmg of {hp0:0} hp), on boss {bHits}, shots {shots}; grab began t={tGrab:0.00}";
        }

        // ---- 3. the sniper's lock

        public static string SniperNumbers()
        {
            var sb = new StringBuilder();
            float v = HlTune.MechSpeed, dash = HlTune.DashSpeed;
            sb.AppendLine($"lock {HlRoster.SniperLockAt} s before the shot: a mech walking at {v} m/s moves {v * HlRoster.SniperLockAt:0.00} m, dashing at {dash} m/s moves {dash * HlRoster.SniperLockAt:0.00} m (hit sphere {HlRoster.SniperHitR} m round the locked chest point; mech radius {Move_Radius:0.00} m)");
            sb.AppendLine($"tracking phase {HlRoster.SniperWind - HlRoster.SniperLockAt:0.00} s, then locked {HlRoster.SniperLockAt} s; shot every {HlRoster.SniperEvery} s (+-10%), damage {HlRoster.SniperDmg} x level");
            return sb.ToString();
        }
        const float Move_Radius = HlTune.MechRadius;

        // A sniper on a roof 60 m out, a mech that stands, runs sideways, or dashes at the tell: shots hit or missed over 40 s.
        public static string SniperDodge(int mode)
        {
            var r = Make(1); var m = r.Mechs[0]; r.Dev.God = false;
            // a street position with open sight lines down the insertion street: the mech's start and a sniper dropped 60 m east of it on the same floor
            r.Queue.Clear(); r.ClearEnemies();
            var s = r.SpawnAt(EnemyKind.Sniper, false, m.X + 60f, m.Z); s.Dropping = false; s.Y = r.FloorAt(s.X, s.Z, s.R, m.Y + 1.5f); s.Vy = 0; s.Perch = -1; s.JumpIn = 999f; s.Hops = 0; s.Street = true; s.Hp = s.MaxHp = 1e6f;
            int hits = 0, shots = 0; float dir = 1;
            for (int i = 0; i < 40 * HZ; i++)
            {
                s = Find(r, EnemyKind.Sniper); if (s == null) break;
                bool winding = s.Wind > 0; float mx = 0, mz = 0; byte btn = 0;
                if (mode >= 1 && winding && s.Wind <= 0.5f) { mz = dir; if (mode == 2) btn = PilotInput.Dash; }
                if (!winding && mode >= 1 && i % 90 == 0) dir = -dir;
                r.Step(new[] { PilotInput.Make(mx, mz, s.X, s.CentreY, s.Z, btn) });
                foreach (var e in r.Events) if (e.Type == HlEv.SniperShot) { shots++; if (e.B == 1) hits++; }
                r.Events.Clear();
                m.Armor = m.MaxArmor; m.Heat = 0;
            }
            return $"mode {mode} ({new[] { "stand", "run sideways at the lock", "dash sideways at the lock" }[mode]}): {shots} shots, {hits} hit";
        }

        // ---- 4. mob accumulation

        // From the activation, 120 s. brain 0: the mech stands and does not shoot. brain 1: it shoots the nearest visible minor (not the boss, not a sniper out of sight) while its heat allows.
        // plant: put two approach-trickle drones (Trickle = true, as the approach leaves them) beside the boss's landing before step 1.
        public static string Mobs(int level, int brain, bool plant, float seconds = 120f)
        {
            var r = AtActivation(level, before: q => { if (plant) for (int k = 0; k < 2; k++) { var e = q.SpawnAt(EnemyKind.Drone, false, q.ExtractX + 70 + k * 6, q.ExtractZ + (k * 2 - 1) * 10); e.Trickle = true; } });
            var m = r.Mechs[0]; var sb = new StringBuilder();
            var tal = new Tally(); int maxAll = 0, kills = 0; float tMax = 0; int sumSecs = 0, sumMinor = 0;
            int ticks = (int)(seconds * HZ);
            sb.AppendLine($"level {level}, {(brain == 0 ? "mech stands, no fire" : brain == 1 ? "mech shoots the nearest visible minor" : "mech shoots only the boss")}{(plant ? ", 2 approach-trickle drones planted" : "")}; per 10 s: alive minors (drone/walker/elite/sniper/tick/bulwark), swarm, trickle, queue, boss hp%, mech armour");
            for (int i = 0; i <= ticks; i++)
            {
                Enemy tgt = null; float bd = 1e9f;
                if (brain == 2) tgt = Find(r, EnemyKind.Boss);
                if (brain == 1)
                    foreach (var e in r.Enemies)
                    {
                        if (!e.Alive || e.Kind == EnemyKind.Boss || e.Dropping) continue;
                        float d = (e.X - m.X) * (e.X - m.X) + (e.Z - m.Z) * (e.Z - m.Z); if (d >= bd || d > 90 * 90) continue;
                        if (!r.Los(m.X, m.Y + HlTune.EyeHeight, m.Z, e.X, e.CentreY, e.Z)) continue;
                        bd = d; tgt = e;
                    }
                PilotInput inp = tgt != null ? FireAt(r, tgt.X, tgt.CentreY, tgt.Z, m.Over <= 0 && m.Heat < 70) : Stand(r);
                r.Step(new[] { inp });
                foreach (var e in r.Events) if (e.Type == HlEv.EnemyKilled) kills++;
                Read(r, Find(r, EnemyKind.Boss), tal, i / (float)HZ);
                if (i % HZ == 0)
                {
                    int dr = Count(r, e => e.Kind == EnemyKind.Drone && !e.Trickle), wk = Count(r, e => e.Kind == EnemyKind.Walker && !e.Trickle && !e.Elite), el = Count(r, e => e.Kind == EnemyKind.Walker && e.Elite);
                    int sn = Count(r, e => e.Kind == EnemyKind.Sniper), tk = Count(r, e => e.Kind == EnemyKind.Tick && e.Owner == 0), bw = Count(r, e => e.Kind == EnemyKind.Bulwark);
                    int sw = Count(r, e => e.Kind == EnemyKind.Tick && e.Owner != 0), tr = Count(r, e => e.Trickle);
                    int minors = Count(r, e => e.Kind != EnemyKind.Boss), bossHp = 0; var b = Find(r, EnemyKind.Boss); if (b != null) bossHp = (int)Math.Round(100f * b.Hp / b.MaxHp);
                    if (minors > maxAll) { maxAll = minors; tMax = i / (float)HZ; }
                    sumMinor += minors; sumSecs++;
                    if ((i / HZ) % 10 == 0) sb.AppendLine($"  t={i / HZ,3}s minors {minors,2} ({dr}/{wk}/{el}/{sn}/{tk}/{bw}) swarm {sw} trickle {tr} queue {r.Queue.Count} boss {(b != null ? bossHp : -1)}% armour {m.Armor:0}");
                }
            }
            sb.AppendLine($"  max minors alive {maxAll} at t={tMax:0}s, mean {sumMinor / (float)Math.Max(1, sumSecs):0.0}, kills {kills}, boss slams {tal.Slam}, throws {tal.Throw}, grabs {tal.Grab}, grip breaks {tal.GripBreak}, blocks {tal.BlockUp}, charges {tal.Charge}, swarm calls {tal.Call}, phase 2 at {tal.P2:0.0}, phase 3 at {tal.P3:0.0}; extract phase {r.Phase}, boss alive {(Find(r, EnemyKind.Boss) != null)}");
            return sb.ToString();
        }

        // ---- 5. the pad: free floor round the terminal

        public static string Pad(int seed = HlTune.Seed)
        {
            var r = Make(1, seed); var g = r.District.Grid; var sb = new StringBuilder();
            int ex = (int)r.ExtractX, ez = (int)r.ExtractZ, ey = (int)r.ExtractY + 1, W = 70;   // the podium's top voxel is y = ExtractY; the free floor starts one voxel above it
            int pS = 2 * r.Level.ExtractR + 4;
            sb.AppendLine($"seed {seed}: grid {g.W} x {g.D} x {g.H} m; terminal ({ex},{ey},{ez}); ExtractR {r.Level.ExtractR}; PodX {r.Level.PodX}; pad reserve x {ex - pS / 2}..{ex + pS / 2}, z {ez - pS / 2}..{ez + pS / 2}; map edge {g.W - ex} m east of the terminal, {Math.Min(ez, g.D - ez)} m to the nearest z edge");
            foreach (var mk in r.Level.Marks) if (mk.Kind == MarkKind.Vault || mk.Kind == MarkKind.Uplink || mk.Kind == MarkKind.Extract) sb.AppendLine($"  mark {mk.Kind} ({mk.X},{mk.Y},{mk.Z})");
            var st = new byte[2 * W + 1, 2 * W + 1];   // 0 void/edge, 1 solid at the floor (cover, wall), 2 overhang within 17 m, 3 free
            var colour = new Dictionary<byte, int>();
            for (int dx = -W; dx <= W; dx++)
                for (int dz = -W; dz <= W; dz++)
                {
                    int x = ex + dx, z = ez + dz; byte s;
                    if (x < 0 || z < 0 || x >= g.W || z >= g.D || g.Get(x, ey - 1, z) == 0) s = 0;
                    else
                    {
                        bool low = false, high = false;
                        for (int y = ey; y < ey + 4; y++) if (g.Get(x, y, z) != 0) { low = true; if (dx * dx + dz * dz <= 60 * 60) { byte c = g.Get(x, y, z); colour[c] = colour.TryGetValue(c, out int q) ? q + 1 : 1; } break; }
                        if (!low) for (int y = ey + 4; y < ey + 17; y++) if (g.Get(x, y, z) != 0) { high = true; break; }
                        s = low ? (byte)1 : high ? (byte)2 : (byte)3;
                    }
                    st[dx + W, dz + W] = s;
                }
            int free60 = 0, free45 = 0, low60 = 0, over60 = 0, void60 = 0, cells60 = 0;
            for (int dx = -60; dx <= 60; dx++)
                for (int dz = -60; dz <= 60; dz++)
                {
                    if (dx * dx + dz * dz > 3600) continue; cells60++;
                    byte s = st[dx + W, dz + W]; if (s == 3) { free60++; if (dx * dx + dz * dz <= 2025) free45++; } else if (s == 1) low60++; else if (s == 2) over60++; else void60++;
                }
            sb.AppendLine($"within 60 m ({cells60} m2): free for the boss (17 m of headroom, no cover) {free60} m2 ({100 * free60 / cells60}%), solid at floor level {low60}, overhang under 17 m {over60}, no floor / off the map {void60}; free within the 45 m zone: {free45} of {(int)(Math.PI * 2025)} m2");
            // largest inscribed disc among free cells (distance to the nearest non-free cell)
            float bestR = 0; int bx = 0, bz = 0;
            for (int dx = -W + 1; dx < W; dx += 1)
                for (int dz = -W + 1; dz < W; dz += 1)
                {
                    if (st[dx + W, dz + W] != 3) continue;
                    float md = 1e9f;
                    for (int ox = -W; ox <= W && md > bestR * bestR; ox++)
                        for (int oz = -W; oz <= W; oz++)
                        {
                            int ax = dx + ox + W, az = dz + oz + W; byte s = ax < 0 || az < 0 || ax >= 2 * W + 1 || az >= 2 * W + 1 ? (byte)0 : st[ax, az];
                            if (s != 3) { float d = ox * ox + oz * oz; if (d < md) md = d; }
                        }
                    float rr = (float)Math.Sqrt(md); if (rr > bestR) { bestR = rr; bx = dx; bz = dz; }
                }
            sb.AppendLine($"largest open disc: radius {bestR:0.0} m centred {bx:+0;-0;0},{bz:+0;-0;0} m from the terminal (x east, z north); the boss body is {HlRoster.BossRadius} m radius, the zone {HlTune.ZoneRadius:0} m");
            var cs = new StringBuilder(); foreach (var kv in colour) cs.Append($"{kv.Key}:{kv.Value} "); sb.AppendLine("floor-level solid voxels within 60 m by Ink colour id (3 Cream, 4 Stone, 5 Indigo, 6 Slate, 12+ garden/tree): " + cs);
            sb.AppendLine("map (5 m cells, worst of the block; . free, o overhang, # solid at floor, ' ' no floor; T terminal; x east to the right, z north up)");
            for (int dz = W - 2; dz >= -W; dz -= 5)
            {
                var row = new StringBuilder();
                for (int dx = -W; dx <= W - 3; dx += 5)
                {
                    byte worst = 3; for (int a = 0; a < 5; a++) for (int c = 0; c < 5; c++) { int ax = dx + a + W, az = dz - c + W; if (ax > 2 * W || az < 0) continue; byte s = st[ax, az]; if (s < worst) worst = s; }
                    row.Append(Math.Abs(dx) < 3 && Math.Abs(dz) < 3 ? 'T' : worst == 3 ? '.' : worst == 2 ? 'o' : worst == 1 ? '#' : ' ');
                }
                sb.AppendLine("  " + row);
            }
            return sb.ToString();
        }

        public static void Write(string name, string text)
        {
            var dir = Environment.GetEnvironmentVariable("BOSS_PROBE_OUT");
            if (!string.IsNullOrEmpty(dir)) { Directory.CreateDirectory(dir); File.WriteAllText(Path.Combine(dir, name + ".txt"), text); }
        }
    }

    public class HardlightBossEventMeasure
    {
        [Explicit("a measure for kr0's boss-event notes"), Test] public void Pillars() { var s = BossEventProbe.Pillars(); BossEventProbe.Write("pillars", s); Assert.Pass(s); }
        [Explicit("a measure for kr0's boss-event notes"), Test] public void Pad() { var s = BossEventProbe.Pad(); BossEventProbe.Write("pad", s); Assert.Pass(s); }
        [Explicit("a measure for kr0's boss-event notes"), Test]
        public void BossAlone()
        {
            var sb = new StringBuilder();
            foreach (int lv in new[] { 1, 3 }) for (int mode = 0; mode < 3; mode++) sb.AppendLine(BossEventProbe.BossAlone(lv, mode));
            BossEventProbe.Write("boss-alone", sb.ToString()); Assert.Pass(sb.ToString());
        }
        [Explicit("a measure for kr0's boss-event notes"), Test] public void SlamControl() { var s = BossEventProbe.SlamAtPillar(1) + "\n" + BossEventProbe.SlamAtPillar(3); BossEventProbe.Write("slam-control", s); Assert.Pass(s); }
        [Explicit("a measure for kr0's boss-event notes"), Test]
        public void HeldDrone()
        {
            var sb = new StringBuilder();
            foreach (int lv in new[] { 1, 3 }) foreach (float d in new[] { 20f, 30f, 40f }) foreach (int am in new[] { 0, 1, 2 }) foreach (float re in new[] { 0f, 0.3f })
                sb.AppendLine(BossEventProbe.HeldDrone(lv, d, am, re));
            BossEventProbe.Write("held-drone", sb.ToString()); Assert.Pass(sb.ToString());
        }
        [Explicit("a measure for kr0's boss-event notes"), Test]
        public void Sniper() { var sb = new StringBuilder(BossEventProbe.SniperNumbers()); for (int m = 0; m < 3; m++) sb.AppendLine(BossEventProbe.SniperDodge(m)); BossEventProbe.Write("sniper", sb.ToString()); Assert.Pass(sb.ToString()); }
        [Explicit("a measure for kr0's boss-event notes"), Test]
        public void Mobs()
        {
            var sb = new StringBuilder();
            foreach (int lv in new[] { 1, 3 }) foreach (int brain in new[] { 0, 1, 2 }) sb.AppendLine(BossEventProbe.Mobs(lv, brain, true));
            BossEventProbe.Write("mobs", sb.ToString()); Assert.Pass(sb.ToString());
        }
    }
}
