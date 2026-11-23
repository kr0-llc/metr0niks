using System;
using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // Pack A (decisions/2026-11-02-hardlight-phase-2-plan.md, A2): rail rifle, plasma cutter, siege mortar, Cryo flash-vent,
    // Nanite core, Reactor Mk2, mag-winch, and the Elite's salvage crate. One rule per test; the sim is driven by hand
    // (enemies placed, a mech stood where it can see the thing under test), no scene.
    public class HardlightItemTests
    {
        static Loadout With(params string[] ids) { var l = Loadout.Starter(); foreach (var id in ids) l.Fitted[(int)Parts.Get(id).Slot] = id; return l; }
        static Raid Quiet(params string[] parts) => new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { With(parts) });

        static PilotInput At(float x, float y, float z, byte b = 0) => PilotInput.Make(0, 0, x, y, z, b);
        static int Count(Raid r, HlEv t) { int n = 0; foreach (var e in r.Events) if (e.Type == t) n++; return n; }
        static HlEvent First(Raid r, HlEv t) { foreach (var e in r.Events) if (e.Type == t) return e; Assert.Fail("no " + t); return default; }
        static void Idle(Raid r, int ticks) { for (int i = 0; i < ticks; i++) r.Step(null); }

        static Enemy Drone(Raid r, float x, float y, float z, float hp = 1000)
        {
            var e = new Enemy { Id = ++r.EnemyIds, Kind = EnemyKind.Drone, X = x, Y = y, Z = z, Hp = hp, MaxHp = hp, R = HlTune.DroneRadius, H = 2, Cd = 999 };
            r.Enemies.Add(e); return e;
        }

        static Enemy Walker(Raid r, float x, float feetY, float z, float hp = 1000, bool elite = false)
        {
            var e = new Enemy { Id = ++r.EnemyIds, Kind = EnemyKind.Walker, Elite = elite, X = x, Y = feetY, Z = z, Hp = hp, MaxHp = hp, R = HlTune.WalkerRadius, H = HlTune.WalkerHeight, Cd = 999 };
            r.Enemies.Add(e); if (elite && r.CarrierId == 0) r.CarrierId = e.Id; return e;
        }

        // A walker that stands still for the whole test (recovering from a charge, forever): no movement, its clock still runs.
        static Enemy Post(Raid r, float x, float centreY, float z, float cd = 999)
        {
            var e = Walker(r, x, centreY - HlTune.WalkerHeight / 2, z); e.State = EState.Recover; e.T = 99999f; e.Cd = cd; return e;
        }

        static void Aim(Mech m, float x, float y, float z) { m.AimX = x; m.AimY = y; m.AimZ = z; }

        // A direction along which the muzzle sees `len` metres of air. Returns the yaw; the mech is turned to it.
        static float ClearYaw(Raid r, Mech m, float len)
        {
            for (int a = 0; a < 24; a++)
            {
                float yaw = a * (float)Math.PI / 12f; m.Aim = yaw;
                Raid.Muzzle(m, out float tx, out float ty, out float tz); Raid.Forward(yaw, out float fx, out float fz);
                if (!r.District.Ray(tx, ty, tz, fx, 0, fz, len, out _, out _, out _, out _)) return yaw;
            }
            Assert.Fail("no clear line"); return 0;
        }

        // The point `dist` metres out along the muzzle line at yaw, at muzzle height.
        static void Along(Mech m, float yaw, float dist, out float x, out float y, out float z)
        {
            m.Aim = yaw; Raid.Muzzle(m, out float tx, out float ty, out float tz); Raid.Forward(yaw, out float fx, out float fz);
            x = tx + fx * dist; y = ty; z = tz + fz * dist;
        }

        static Chunk StreetPillar(Raid r, int skip = 0)
        {
            foreach (var c in r.District.Chunks) if (c.Kind == ChunkKind.Pillar && c.MinY <= 2 && skip-- == 0) return c;
            return null;
        }

        // Stands the mech `dist` m from the pillar with the muzzle line to its centre ending on the pillar. Returns the aim point.
        static bool Stand(Raid r, Chunk c, float dist, out float ax, out float ay, out float az, bool needSight = true)
        {
            var m = r.Mechs[0]; ax = ay = az = 0;
            for (int a = 0; a < 36; a++)
            {
                double ang = a * Math.PI / 18;
                float x = c.CentreX + (float)Math.Sin(ang) * dist, z = c.CentreZ + (float)Math.Cos(ang) * dist, y = r.FloorAt(x, z, HlTune.MechRadius, 1.5f);
                if (r.Blocked(x, z, y, HlTune.MechRadius, HlTune.MechHeight)) continue;
                m.X = x; m.Y = y; m.Z = z; m.Vx = m.Vz = m.Vy = 0; m.Grounded = true;
                m.Aim = (float)Math.Atan2(c.CentreX - x, c.CentreZ - z);
                Raid.Muzzle(m, out float tx, out float ty, out float tz);
                ax = c.CentreX; ay = c.CentreY; az = c.CentreZ; Aim(m, ax, ay, az);
                if (!needSight) return true;
                float dx = ax - tx, dy = ay - ty, dz = az - tz, d = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
                if (r.District.Ray(tx, ty, tz, dx / d, dy / d, dz / d, d + 3f, out int hx, out int hy, out int hz, out _) && r.District.ChunkAtCell(hx, hy, hz)?.Id == c.Id) return true;
            }
            return false;
        }

        // ---- plasma cutter (Arm-L heavy: hold RMB for a beam on an energy meter)

        static PilotInput Beam(float x, float y, float z, byte extra = 0) => At(x, y, z, (byte)(PilotInput.Heavy | extra));

        [Test]
        public void Plasma_IsAnArmLHeavy_AndTheArmRGunStaysTheMinigun()
        {
            var d = Parts.Get("plasma");
            Assert.AreEqual((Slot.ArmL, HeavyKind.Plasma), (d.Slot, d.Heavy.Value)); Assert.IsNull(d.Gun);
            var r = Quiet("plasma");
            Assert.AreEqual(HeavyKind.Plasma, r.Mechs[0].Stats.Heavy); Assert.AreEqual(GunKind.Minigun, r.Mechs[0].Stats.Gun);
            Assert.AreEqual("minigun", r.Mechs[0].Loadout.Fitted[(int)Slot.ArmR]);
        }

        [Test]
        public void Plasma_CutsAPillarInUnderTwoSeconds()
        {
            var r = Quiet("plasma"); var m = r.Mechs[0]; var c = StreetPillar(r);
            Assert.IsTrue(Stand(r, c, 14f, out float ax, out float ay, out float az), "a spot with a clear line to a street pillar");
            int ticks = 0;
            while (c.State == ChunkState.Standing && ticks < 150) { r.Step(new[] { Beam(ax, ay, az) }); ticks++; if (m.Over > 0) break; }
            Assert.AreEqual(ChunkState.Gone, c.State, $"cut down within the lockout; ticks {ticks}");
            Assert.Less(ticks * FixedClock.Dt, 2f);
        }

        [Test]
        public void Plasma_DoesFourTimesTheMiniguns_StructurePerShot()
        {
            Assert.AreEqual(4f * HlTune.GunStruct, HlTune.PlasmaStruct, 1e-5f);
        }

        [Test]
        public void Plasma_IgnoresWalkerArmour_AndTheMinigunDoesNot()
        {
            var r = Quiet("plasma"); var m = r.Mechs[0];
            float yaw = ClearYaw(r, m, 40f); Along(m, yaw, 15f, out float wx, out float wy, out float wz);
            var w = Walker(r, wx, wy - HlTune.WalkerHeight / 2, wz);
            r.Step(new[] { Beam(wx, wy, wz) });
            float plasma = First(r, HlEv.EnemyHit).V;
            Assert.AreEqual(Math.Round(HlTune.PlasmaDmg * r.Mechs[0].Stats.DmgMul), plasma, "full damage to the walker");
            var r2 = Quiet(); var m2 = r2.Mechs[0]; yaw = ClearYaw(r2, m2, 40f); Along(m2, yaw, 15f, out wx, out wy, out wz);
            Walker(r2, wx, wy - HlTune.WalkerHeight / 2, wz);
            r2.Step(new[] { At(wx, wy, wz, PilotInput.Fire) });
            Assert.AreEqual(Math.Round(HlTune.GunDmg * HlTune.WalkerMinigun), First(r2, HlEv.EnemyHit).V, "the minigun halves it");
        }

        [Test]
        public void Plasma_ReachesItsShortRangeOnly()
        {
            foreach (var (dist, hits) in new[] { (18f, true), (HlTune.PlasmaRange + 10f, false) })
            {
                var r = Quiet("plasma"); var m = r.Mechs[0];
                float yaw = ClearYaw(r, m, dist + 20f); Along(m, yaw, dist, out float x, out float y, out float z);
                Drone(r, x, y, z);
                r.Step(new[] { Beam(x, y, z) });
                Assert.AreEqual(hits, Count(r, HlEv.EnemyHit) > 0, $"target at {dist} m");
            }
        }

        [Test]
        public void Plasma_HitsFourteenASecondWhileHeld_AndStaysOffTheOverheatLine()
        {
            var a = Quiet("plasma"); int shots = 0;
            for (int i = 0; i < 60; i++) { a.Step(new[] { Beam(a.Mechs[0].X + 30, a.Mechs[0].Y + 5, a.Mechs[0].Z) }); shots += Count(a, HlEv.Shot); a.Events.Clear(); }
            Assert.That(shots, Is.InRange(13, 15), "14 hits a second");
            for (int i = 0; i < 180; i++) a.Step(new[] { Beam(a.Mechs[0].X + 30, a.Mechs[0].Y + 5, a.Mechs[0].Z) });
            Assert.AreEqual(0f, a.Mechs[0].Over, "a full meter of beam does not overheat the mech on its own");
        }

        [Test]
        public void Plasma_DrainsInAboutFourSeconds_ThenLocksOut()
        {
            var r = Quiet("plasma"); var m = r.Mechs[0]; int ticks = 0, shotsAfter = 0; bool off = false;
            var aim = Beam(m.X + 30, m.Y + 5, m.Z);
            while (!m.BeamLock && ticks < 600) { r.Step(new[] { aim }); ticks++; foreach (var e in r.Events) if (e.Type == HlEv.BeamOff && e.B == 1) off = true; r.Events.Clear(); }
            Assert.That(ticks * FixedClock.Dt, Is.InRange(HlTune.PlasmaCap - 0.1f, HlTune.PlasmaCap + 0.1f), "about 4 s from full");
            Assert.IsTrue(off, "BeamOff with the dry flag"); Assert.IsFalse(m.Beaming);
            for (int i = 0; i < 30; i++) { r.Step(new[] { aim }); shotsAfter += Count(r, HlEv.Shot); r.Events.Clear(); }
            Assert.AreEqual(0, shotsAfter, "locked out: holding the button fires nothing");
        }

        [Test]
        public void Plasma_RechargesAtOneAndAHalfTimesTheDrain_ThenTheLockoutEnds()
        {
            var r = Quiet("plasma"); var m = r.Mechs[0]; var aim = Beam(m.X + 30, m.Y + 5, m.Z);
            for (int i = 0; i < 600 && !m.BeamLock; i++) r.Step(new[] { aim });
            r.Events.Clear(); int ticks = 0, ready = 0;
            while (m.BeamLock && ticks < 600) { r.Step(new[] { At(m.X + 30, m.Y + 5, m.Z) }); ticks++; ready += Count(r, HlEv.BeamReady); r.Events.Clear(); }
            Assert.AreEqual(1, ready, "one tick cue when it is ready");
            Assert.That(ticks * FixedClock.Dt, Is.InRange(HlTune.PlasmaCap / HlTune.PlasmaRecharge - 0.1f, HlTune.PlasmaCap / HlTune.PlasmaRecharge + 0.1f), "about 2.7 s from empty");
            Assert.AreEqual(1.5f, HlTune.PlasmaRecharge, "1.5x the drain of 1 s a second");
            int shots = 0; for (int i = 0; i < 10; i++) { r.Step(new[] { aim }); shots += Count(r, HlEv.Shot); }
            Assert.Greater(shots, 0, "it fires again once recharged");
        }

        [Test]
        public void Plasma_LettingGoEarly_DoesNotLockOut_AndRefillsTheMeter()
        {
            var r = Quiet("plasma"); var m = r.Mechs[0]; var aim = Beam(m.X + 30, m.Y + 5, m.Z);
            for (int i = 0; i < 90; i++) r.Step(new[] { aim });   // 1.5 s of beam
            Assert.AreEqual(HlTune.PlasmaCap - 1.5f, m.BeamE, 0.05f); Assert.IsFalse(m.BeamLock);
            for (int i = 0; i < 60; i++) r.Step(new[] { At(m.X + 30, m.Y + 5, m.Z) });   // 1 s off: 1.5 s of beam back
            Assert.AreEqual(HlTune.PlasmaCap, m.BeamE, 0.05f); Assert.IsFalse(m.BeamLock);
            Assert.AreEqual(1f, Raid.BeamFrac(m), 0.02f);
        }

        [Test]
        public void Plasma_HasNoAtbRing_AndTheMinigunStillFiresBesideIt()
        {
            var r = Quiet("plasma"); var m = r.Mechs[0]; m.Atb = 1000f;
            r.Step(new[] { Beam(m.X + 30, m.Y + 5, m.Z, PilotInput.Fire) });
            Assert.AreEqual(0, Count(r, HlEv.RingStart), "RMB is the beam, not the ring"); Assert.That(m.Ring, Is.LessThan(0f));
            r.Events.Clear();
            var kinds = new HashSet<float>();
            for (int i = 0; i < 30; i++) { r.Step(new[] { Beam(m.X + 30, m.Y + 5, m.Z, PilotInput.Fire) }); foreach (var e in r.Events) if (e.Type == HlEv.Shot) kinds.Add(e.V); r.Events.Clear(); }
            Assert.IsTrue(kinds.Contains(0f) && kinds.Contains(2f), "minigun rounds (0) and beam hits (2) together");
        }

        [Test]
        public void Plasma_AnOverheatedMechCannotHoldTheBeam()
        {
            var r = Quiet("plasma"); var m = r.Mechs[0]; m.Over = 2f; int shots = 0;
            for (int i = 0; i < 20; i++) { r.Step(new[] { Beam(m.X + 30, m.Y + 5, m.Z) }); shots += Count(r, HlEv.Shot); r.Events.Clear(); }
            Assert.AreEqual(0, shots);
        }

        [Test]
        public void Plasma_BurnsAnEnemyInRangeDown()
        {
            var r = Quiet("plasma"); var m = r.Mechs[0];
            float yaw = ClearYaw(r, m, 40f); Along(m, yaw, 12f, out float x, out float y, out float z);
            var w = Post(r, x, y, z); w.Hp = w.MaxHp = 30;   // a walker standing still: a drone would drift out of the beam
            for (int i = 0; i < 60 && w.Alive; i++) r.Step(new[] { Beam(x, y, z) });
            Assert.IsFalse(w.Alive, "30 hp burns away within a second");
        }

        // ---- the other arm keeps its default

        [Test]
        public void Rail_FittedOnArmR_KeepsThePileBunkerOnArmL()
        {
            var r = Quiet("rail"); var m = r.Mechs[0];
            Assert.AreEqual((GunKind.Rail, HeavyKind.Pile), (m.Stats.Gun, m.Stats.Heavy)); Assert.AreEqual("pile", m.Loadout.Fitted[(int)Slot.ArmL]);
            m.Atb = 1000f;
            r.Step(new[] { At(m.X + 30, m.Y + 5, m.Z, PilotInput.Heavy) });
            Assert.AreEqual(1, Count(r, HlEv.RingStart), "the pile-bunker's ATB ring still opens");
        }

        [Test]
        public void Winch_FittedOnArmL_KeepsTheMinigunOnArmR()
        {
            var r = Quiet("winch"); var m = r.Mechs[0];
            Assert.AreEqual((GunKind.Minigun, HeavyKind.Winch), (m.Stats.Gun, m.Stats.Heavy)); Assert.AreEqual("minigun", m.Loadout.Fitted[(int)Slot.ArmR]);
            r.Step(new[] { At(m.X + 30, m.Y + 5, m.Z, PilotInput.Fire) });
            Assert.AreEqual(0f, First(r, HlEv.Shot).V, "the minigun still fires (gun id 0)");
        }

        [Test]
        public void Mortar_FiresAnywhereAroundTheMech_NotJustWhereTheHeadFaces()
        {
            foreach (var yawOff in new[] { 0f, (float)Math.PI / 2, (float)Math.PI, -(float)Math.PI / 2 })
            {
                var r = Quiet("mortar"); var m = r.Mechs[0];
                m.Aim = 0f;   // the torso looks +z; the cursor goes around the whole circle
                float tx = m.X + (float)Math.Sin(yawOff) * 20f, tz = m.Z + (float)Math.Cos(yawOff) * 20f;
                r.Step(new[] { At(tx, m.Y, tz, PilotInput.Ability) });   // the shell does not wait for the torso to turn
                Assert.AreEqual(2, Count(r, HlEv.MortarLaunch), $"fires at {yawOff} rad from the torso");
                var l = First(r, HlEv.MortarLaunch);
                Assert.AreEqual(tx, l.X2, 0.2f); Assert.AreEqual(tz, l.Z2, 0.2f);
            }
        }

        // ---- rail rifle

        [Test]
        public void Rail_PiercesEveryEnemyInTheLine_ForFullDamage()
        {
            var r = Quiet("rail"); var m = r.Mechs[0];
            float yaw = ClearYaw(r, m, 100f);
            Along(m, yaw, 30f, out float x1, out float y1, out float z1); Along(m, yaw, 55f, out float x2, out float y2, out float z2); Along(m, yaw, 80f, out float x3, out float y3, out float z3);
            var d1 = Drone(r, x1, y1, z1); var d2 = Drone(r, x2, y2, z2); var w3 = Walker(r, x3, y3 - HlTune.WalkerHeight / 2, z3);
            r.Step(new[] { At(x3, y3, z3, PilotInput.Fire) });
            float want = (float)Math.Round(HlTune.RailDmg * m.Stats.DmgMul);
            Assert.AreEqual(1000 - want, d1.Hp); Assert.AreEqual(1000 - want, d2.Hp);
            Assert.AreEqual(1000 - want, w3.Hp, "walkers take the full 34 x power");
            var shot = First(r, HlEv.Shot); Assert.AreEqual(3f, shot.V); Assert.AreEqual(1, shot.B);
        }

        [Test]
        public void Rail_FiresOneSlugEvery1point1Seconds()
        {
            var r = Quiet("rail"); var m = r.Mechs[0]; float yaw = ClearYaw(r, m, 100f); Along(m, yaw, 60f, out float x, out float y, out float z);
            int shots = 0; var times = new List<float>();
            for (int i = 0; i < 160; i++) { r.Step(new[] { At(x, y, z, PilotInput.Fire) }); int n = Count(r, HlEv.Shot); if (n > 0) times.Add(r.Clock); shots += n; r.Events.Clear(); if (m.Over > 0) break; }
            Assert.AreEqual(3, shots);
            Assert.AreEqual(HlTune.RailEvery, times[1] - times[0], 2 * FixedClock.Dt);
        }

        [Test]
        public void Rail_ADrawnSlugStopsInsideThreeVoxels_AndOneChunkTakesAtMostTheCap()
        {
            var r = Quiet("rail"); var c = StreetPillar(r);
            Assert.IsTrue(Stand(r, c, 25f, out float ax, out float ay, out float az));
            r.Step(new[] { At(ax, ay, az, PilotInput.Fire) });
            float total = 0; int hits = 0;
            foreach (var e in r.Events) if (e.Type == HlEv.ChunkDamaged && e.A == c.Id) { total += e.V; hits++; }
            Assert.That(hits, Is.InRange(1, 3), "at most three voxels");
            Assert.That(total, Is.InRange(HlTune.RailStructVoxel, HlTune.RailStructCap), "one chunk takes at most the cap from one slug");
            Assert.Less(c.Hp, c.MaxHp);
        }

        [Test]
        public void Rail_CostsHeatAndIsSlowToMove()
        {
            var r = Quiet("rail"); var m = r.Mechs[0]; float yaw = ClearYaw(r, m, 60f); Along(m, yaw, 40f, out float x, out float y, out float z);
            r.Step(new[] { At(x, y, z, PilotInput.Fire) });
            Assert.AreEqual(HlTune.RailHeat * m.Stats.HeatMul, m.Heat + 0f, 0.5f);
            Assert.Less(m.Stats.Speed, 100f, "speed -4 on the stat bar");
        }

        // ---- siege mortar

        [Test]
        public void Mortar_LobsTwoShellsOnTheCursor_ThenCoolsDown7sOverPower()
        {
            var r = Quiet("mortar"); var m = r.Mechs[0];
            float tx = m.X + 40, ty = m.Y, tz = m.Z;
            r.Step(new[] { At(tx, ty, tz, PilotInput.Ability) });
            Assert.AreEqual(2, Count(r, HlEv.MortarLaunch)); Assert.AreEqual(2, r.Shells.Count);
            Assert.AreEqual(HlTune.MortarCd / m.Stats.DmgMul, m.AbilCd, 2 * FixedClock.Dt);
            Assert.AreEqual(HlTune.MortarHeat * m.Stats.HeatMul, m.Heat, 0.5f);
            r.Events.Clear();
            r.Step(new[] { At(tx, ty, tz, 0) }); r.Step(new[] { At(tx, ty, tz, PilotInput.Ability) });
            Assert.AreEqual(0, Count(r, HlEv.MortarLaunch)); Assert.AreEqual(0, First(r, HlEv.AbilityDenied).B, "still cooling");
            int impacts = 0;
            for (int i = 0; i < 90; i++) { r.Step(new[] { At(tx, ty, tz, 0) }); impacts += Count(r, HlEv.MortarImpact); r.Events.Clear(); }
            Assert.AreEqual(2, impacts); Assert.AreEqual(0, r.Shells.Count);
        }

        [Test]
        public void Mortar_AShellDeals30AtTheCentreFallingTo15AtTheEdgeOfItsSplash()
        {
            var r = Quiet("mortar"); var m = r.Mechs[0]; float mul = m.Stats.DmgMul;
            float yaw = ClearYaw(r, m, 90f); Along(m, yaw, 30f, out float tx, out _, out float tz); float ty = m.Y + HlTune.WalkerHeight / 2;
            Along(m, yaw, 30f + HlTune.MortarSplash, out float ex, out _, out float ez); Along(m, yaw, 30f + HlTune.MortarSplash + 6f, out float fx, out _, out float fz);
            var centre = Post(r, tx, ty, tz); var edge = Post(r, ex, ty, ez); var far = Post(r, fx, ty, fz);
            r.SpaceMul = 0f;   // GDD-D171's spacing margin would ease posts this close apart; the test measures the splash, so they hold their marks
            r.Step(new[] { At(tx, ty, tz, PilotInput.Ability) });
            for (int i = 0; i < 50; i++) r.Step(new[] { At(tx, ty, tz, 0) });   // the first shell has landed (0.8 s), the second has not (1.1 s)
            Assert.AreEqual(1000 - Math.Round(HlTune.MortarCentre * mul), centre.Hp, 0.01f, "30 x power at the centre");
            Assert.AreEqual(1000 - Math.Round(HlTune.MortarEdge * mul), edge.Hp, 0.01f, "15 x power at the edge");
            Assert.AreEqual(1000f, far.Hp, "outside the splash");
        }

        [Test]
        public void Mortar_TooCloseFiresNothingAndStartsNoCooldown()
        {
            var r = Quiet("mortar"); var m = r.Mechs[0];
            r.Step(new[] { At(m.X + HlTune.MortarMin - 5f, m.Y, m.Z, PilotInput.Ability) });
            Assert.AreEqual(0, r.Shells.Count); Assert.AreEqual(0f, m.AbilCd); Assert.AreEqual(2, First(r, HlEv.AbilityDenied).B);
        }

        [Test]
        public void Mortar_RangeStopsAtItsMaximum_AndAnOverheatLocksIt()
        {
            var r = Quiet("mortar"); var m = r.Mechs[0];
            r.Step(new[] { At(m.X + 300, m.Y, m.Z, PilotInput.Ability) });
            var launch = First(r, HlEv.MortarLaunch);
            Assert.AreEqual(HlTune.MortarMax, launch.X2 - m.X, 0.5f, "the shell lands at the maximum range");
            var r2 = Quiet("mortar"); var m2 = r2.Mechs[0]; m2.Over = 2f;
            r2.Step(new[] { At(m2.X + 40, m2.Y, m2.Z, PilotInput.Ability) });
            Assert.AreEqual(0, r2.Shells.Count); Assert.AreEqual(1, First(r2, HlEv.AbilityDenied).B);
        }

        [Test]
        public void Mortar_BlastsAHoleThatBringsDownAPillar()
        {
            var r = Quiet("mortar"); var c = StreetPillar(r);
            Assert.IsTrue(Stand(r, c, 34f, out float ax, out float ay, out float az, needSight: false));
            r.Step(new[] { At(ax, ay, az, PilotInput.Ability) });
            for (int i = 0; i < 80; i++) r.Step(new[] { At(ax, ay, az, 0) });
            Assert.AreEqual(ChunkState.Gone, c.State, "two shells of 80 against 150 health");
        }

        // ---- Cryo flash-vent

        [Test]
        public void Vent_DumpsAllHeatEvenInALockout_ThenRechargesFor10s()
        {
            var r = Quiet("vent"); var m = r.Mechs[0]; m.Heat = 100; m.Over = 2.5f;
            r.Step(new[] { At(m.X + 30, m.Y, m.Z, PilotInput.Ability) });
            Assert.AreEqual(0f, m.Over); Assert.AreEqual(0f, m.Heat); Assert.AreEqual(1, Count(r, HlEv.Cooled)); Assert.AreEqual(1, Count(r, HlEv.VentDump));
            Assert.AreEqual(HlTune.VentCd, m.AbilCd, 2 * FixedClock.Dt);
            r.Events.Clear(); r.Step(new[] { At(m.X + 30, m.Y, m.Z, 0) }); r.Step(new[] { At(m.X + 30, m.Y, m.Z, PilotInput.Ability) });
            Assert.AreEqual(0, Count(r, HlEv.VentDump)); Assert.AreEqual(0, First(r, HlEv.AbilityDenied).B);
        }

        [Test]
        public void Vent_SlowsEnemiesWithin4mTo40PercentFor3s_AndHurtsThemFor8()
        {
            var r = Quiet("vent"); var m = r.Mechs[0];
            var near = Post(r, m.X + 12f, m.Y + HlTune.WalkerHeight / 2, m.Z, 5f); var far = Post(r, m.X + 34f, m.Y + HlTune.WalkerHeight / 2, m.Z + 10f, 5f);
            r.Step(new[] { At(m.X + 30, m.Y, m.Z, PilotInput.Ability) });
            Assert.AreEqual(HlTune.VentTime, near.SlowT, 2 * FixedClock.Dt); Assert.AreEqual(0f, far.SlowT);
            Assert.AreEqual(1000 - Math.Round(HlTune.VentDmg * m.Stats.DmgMul), near.Hp, 0.01f);
            Assert.AreEqual(1000f, far.Hp);
            near.Cd = far.Cd = 5f; near.State = far.State = EState.Recover;
            for (int i = 0; i < 60; i++) r.Step(new[] { At(m.X + 30, m.Y, m.Z, 0) });
            Assert.AreEqual(5f - 1f * HlTune.VentSlow, near.Cd, 0.1f, "its clock ran at 40%");
            Assert.AreEqual(4f, far.Cd, 0.1f, "the control ran at full speed");
        }

        // ---- Nanite repair core

        static void Hit(Raid r, Mech m, float dmg) => r.Orbs.Add(new Orb { X = m.X, Y = m.Y + HlTune.ChestY, Z = m.Z, Life = 1f, Dmg = dmg });

        [Test]
        public void Nanite_RepairsTwoArmourASecondAfterThreeSecondsUnhit()
        {
            var r = Quiet("nanite"); var m = r.Mechs[0]; m.Armor = m.MaxArmor - 40f;
            float start = m.Armor;
            Idle(r, 175);   // 2.9 s
            Assert.AreEqual(start, m.Armor, 1e-3f, "nothing before three seconds");
            Idle(r, 5 + 60);   // 1 s of repair past the delay
            Assert.AreEqual(start + HlTune.NaniteRate, m.Armor, 0.15f);
            Assert.Greater(Count(r, HlEv.NaniteRepair), 0);
        }

        [Test]
        public void Nanite_AHitStartsTheThreeSecondsAgain_AndStillWearsTheParts()
        {
            var r = Quiet("nanite"); var m = r.Mechs[0]; m.Armor = m.MaxArmor - 40f;
            Idle(r, 200);
            float healed = m.Armor; Assert.Greater(healed, m.MaxArmor - 40f);
            Hit(r, m, 10f); r.Step(null);
            Assert.AreEqual(healed - 10f, m.Armor, 0.1f); Assert.AreEqual(10f, m.Taken, 1e-3f, "damage counts for wear when taken");
            float after = m.Armor; Idle(r, 150);
            Assert.AreEqual(after, m.Armor, 1e-3f, "quiet for 2.5 s: still waiting");
        }

        [Test]
        public void Nanite_NeverRepairsPastMaxArmour()
        {
            var r = Quiet("nanite"); var m = r.Mechs[0]; m.Armor = m.MaxArmor - 1f;
            Idle(r, 400);
            Assert.AreEqual(m.MaxArmor, m.Armor, 1e-3f);
        }

        // ---- mag-winch (the ring is skipped: firePile is the moment the ring resolves). GDD-D168: the launch latches and moves nothing; the
        // reel pulses are HardlightWinchReelTests.

        [Test]
        public void Winch_LatchesADrone_AndHurtsItBy20TimesTheGrade()
        {
            var r = Quiet("winch"); var m = r.Mechs[0]; float yaw = ClearYaw(r, m, 60f);
            Along(m, yaw, HlTune.WinchRange - 4f, out float x, out float y, out float z);
            var d = Drone(r, x, y, z); Aim(m, x, y, z);
            r.firePile(m, Grade.Good);
            var hook = First(r, HlEv.WinchHook);
            Assert.AreEqual(1000 - Math.Round(HlTune.WinchDmg * m.Stats.DmgMul), d.Hp, 0.01f);
            Assert.AreEqual(1, hook.B, "a light enemy latched");
            Assert.AreEqual((1, d.Id), (m.WinchOn, m.WinchId));
            Assert.AreEqual(0f, d.KnockT, "the launch moves nothing");
        }

        [Test]
        public void Winch_ReachesEightMetresOfGddAndTenOnAPerfect()
        {
            Assert.AreEqual(8f * HlTune.Len, HlTune.WinchRange); Assert.AreEqual(10f * HlTune.Len, HlTune.WinchRangePerfect);
            var r = Quiet("winch"); var m = r.Mechs[0]; float yaw = ClearYaw(r, m, 70f);
            Along(m, yaw, HlTune.WinchRange + 3f, out float x, out float y, out float z);
            Drone(r, x, y, z); Aim(m, x, y, z); r.firePile(m, Grade.Good);
            Assert.AreEqual(0, First(r, HlEv.WinchHook).B, "just past a Good's reach");
            r.Events.Clear(); r.firePile(m, Grade.Perfect);
            Assert.AreEqual(1, First(r, HlEv.WinchHook).B, "but inside a Perfect's");
        }

        [Test]
        public void Winch_AWalkerLatches_TheLaunchMovesNothing_APulseReelsTheMech()
        {
            var r = Quiet("winch"); var m = r.Mechs[0]; float yaw = ClearYaw(r, m, 60f);
            Along(m, yaw, HlTune.WinchRange - 8f, out float x, out float y, out float z);
            var w = Walker(r, x, y - HlTune.WalkerHeight / 2, z); w.State = EState.Recover; w.T = 99999f; Aim(m, x, y, z);
            float before = (float)Math.Sqrt((w.X - m.X) * (w.X - m.X) + (w.Z - m.Z) * (w.Z - m.Z));
            r.firePile(m, Grade.Good);
            Assert.AreEqual(3, First(r, HlEv.WinchHook).B); Assert.AreEqual(3, m.WinchOn);
            Assert.AreEqual(0f, m.ShoveT, "the launch moves nothing");
            r.Step(new[] { At(x, y, z, PilotInput.Heavy) }); r.Step(new[] { At(x, y, z, 0) });   // one click: one pulse
            for (int i = 0; i < 16; i++) r.Step(new[] { At(x, y, z, 0) });
            float after = (float)Math.Sqrt((w.X - m.X) * (w.X - m.X) + (w.Z - m.Z) * (w.Z - m.Z));
            Assert.AreEqual(before - HlTune.WinchPulseDist, after, 0.6f, "pulled 8 m toward the walker");
        }

        [Test]
        public void Winch_APerfectTearsOutAPillar_AGoodOnlyScratchesItAndLatchesTheWall()
        {
            var good = Quiet("winch"); var c = StreetPillar(good);
            Assert.IsTrue(Stand(good, c, HlTune.WinchRange - 6f, out _, out _, out _));
            good.firePile(good.Mechs[0], Grade.Good);
            Assert.AreEqual(ChunkState.Standing, c.State); Assert.AreEqual(c.MaxHp - HlTune.WinchStruct, c.Hp, 0.01f);
            Assert.AreEqual(2, First(good, HlEv.WinchHook).B); Assert.AreEqual(2, good.Mechs[0].WinchOn);
            Assert.AreEqual(0f, good.Mechs[0].ShoveT, "the launch moves nothing");
            var perfect = Quiet("winch"); var c2 = StreetPillar(perfect);
            Assert.IsTrue(Stand(perfect, c2, HlTune.WinchRange - 6f, out _, out _, out _));
            perfect.firePile(perfect.Mechs[0], Grade.Perfect);
            Assert.AreEqual(ChunkState.Gone, c2.State); Assert.AreEqual(4, First(perfect, HlEv.WinchHook).B);
            Assert.AreEqual(0, perfect.Mechs[0].WinchOn, "a torn pillar latches nothing");
        }

        // ---- GDD-D102 (EX-1): a Perfect pays its 15 Bandwidth only on an enemy, never on a wall chunk

        [Test]
        public void APerfectOnAWallChunk_PaysNoPerfectBandwidth()
        {
            var r = Quiet("winch"); var c = StreetPillar(r); var m = r.Mechs[0];
            Assert.IsTrue(Stand(r, c, HlTune.WinchRange - 6f, out _, out _, out _));
            m.Bw.Value = 0;
            r.firePile(m, Grade.Perfect);
            Assert.AreEqual(ChunkState.Gone, c.State, "the Perfect hooked the pillar");
            Assert.AreEqual(r.Stats.Total(0).Chunks * HlTune.BwChunk, m.Bw.Value, 1e-4f, "only the chunk-break gain, no +15");
        }

        [Test]
        public void APerfectOnAnEnemy_Pays15Bandwidth()
        {
            var r = Quiet("winch"); var m = r.Mechs[0]; float yaw = ClearYaw(r, m, 60f);
            Along(m, yaw, HlTune.WinchRange - 8f, out float x, out float y, out float z);
            var w = Walker(r, x, y - HlTune.WalkerHeight / 2, z); w.Hp = w.MaxHp = 9999; Aim(m, x, y, z);
            m.Bw.Value = 0;
            r.firePile(m, Grade.Perfect);
            Assert.AreEqual(3, First(r, HlEv.WinchHook).B, "the walker was hooked");
            Assert.AreEqual(HlTune.BwPerfect, m.Bw.Value, 1e-4f);
            Assert.AreEqual(15f, HlTune.BwPerfect);
        }

        [Test]
        public void Winch_AMissRetractsLikeThePile()
        {
            var r = Quiet("winch"); var m = r.Mechs[0];
            r.firePile(m, Grade.Miss);
            Assert.AreEqual(HlTune.PileRetract, m.Retract);
            Assert.AreEqual(0.5f * HlTune.PileMult(Grade.Good), HlTune.PileMult(Grade.Miss));
        }

        // ---- Reactor Mk2

        [Test]
        public void Mk2_FillsTheAtbSoonerThanTheStarterReactor()
        {
            int Ticks(Raid r)
            {
                var m = r.Mechs[0]; int t = 0;
                while (!Atb.Ready(r.Rules, m.Atb) && t < 1000) { r.Step(new[] { At(m.X + 30, m.Y, m.Z, 0) }); t++; }
                return t;
            }
            int mk1 = Ticks(Quiet()), mk2 = Ticks(Quiet("mk2"));
            Assert.AreEqual(RulesProfile.Default.AtbFill * 60f, mk1, 3);
            Assert.AreEqual(RulesProfile.Default.AtbFill / 1.15f * 60f, mk2, 3, "power +15 fills in 6 / 1.15 s");
        }

        // ---- the salvage crate

        [Test]
        public void SalvageCrate_TheFirstEliteDropsItWhereItFalls_NobodyElseDoes()
        {
            var r = Quiet(); var m = r.Mechs[0]; m.Loadout.CratePool = SalvageRules.Pool(CampaignSave.NewCampaign(7));
            var plain = Walker(r, m.X + 20, m.Y, m.Z);
            var elite = Walker(r, m.X + 40, m.Y, m.Z + 20, elite: true);
            var second = Walker(r, m.X + 60, m.Y, m.Z + 30, elite: true);
            r.hitEnemy(plain, 9999, 0, HitKind.Light, Grade.None);
            Assert.AreEqual(0, r.Crates.Count, "a plain walker carries nothing");
            r.hitEnemy(second, 9999, 0, HitKind.Light, Grade.None);
            Assert.AreEqual(0, r.Crates.Count, "the second Elite is not the carrier");
            r.hitEnemy(elite, 9999, 0, HitKind.Light, Grade.None);
            Assert.AreEqual(1, r.Crates.Count); Assert.AreEqual(1, Count(r, HlEv.CrateDropped));
            Assert.AreEqual(elite.X, r.Crates[0].X);
        }

        [Test]
        public void SalvageCrate_AMechWalksIntoIt_AndTakesAnItem()
        {
            var r = Quiet(); var m = r.Mechs[0]; m.Loadout.CratePool = SalvageRules.Pool(CampaignSave.NewCampaign(7));
            var elite = Walker(r, m.X + 3, m.Y, m.Z, elite: true);
            r.hitEnemy(elite, 9999, 0, HitKind.Light, Grade.None);
            r.Step(null);
            Assert.AreEqual(1, Count(r, HlEv.CratePicked)); Assert.AreEqual(0, r.Crates.Count);
            Assert.IsTrue(SalvageRules.IsItem(m.CrateItem));
        }

        // ---- determinism, hashes and the autopilot

        [Test]
        public void ADefaultLoadoutHashesLikeBefore_AndEveryNewPartChangesTheLoadoutHash()
        {
            ulong baseline = Loadout.Starter().Hash();
            foreach (var id in new[] { "plasma", "rail", "winch", "mortar", "vent", "nanite", "mk2" })
                Assert.AreNotEqual(baseline, With(id).Hash(), id);
        }

        static ulong Play(Raid r, int ticks, Dictionary<HlEv, int> seen = null, Dictionary<float, int> shots = null)
        {
            var pilot = new HlAutopilot(0);
            for (int t = 0; t < ticks; t++)
            {
                r.Step(new[] { pilot.Next(r) });
                foreach (var e in r.Events)
                {
                    if (seen != null) { seen.TryGetValue(e.Type, out int n); seen[e.Type] = n + 1; }
                    if (shots != null && e.Type == HlEv.Shot) { shots.TryGetValue(e.V, out int n); shots[e.V] = n + 1; }
                }
                r.Events.Clear();
            }
            return r.StateHash();
        }

        // the plan LevelPlan.For(5, 3) drew before the garage rework's contract draw, pinned so this tests the weapons, not the draw
        static Raid Level3(Loadout l) => new Raid(5, 1, true, HlTune.Seed, HlTune.MechSpeed, new[] { l }, 3, new LevelPlan { Level = 3, Contract = Contract.WreckingCrew, Condition = Condition.HeatWave, Twist = Twist.DeeperInsertion });

        [Test]
        public void ARaidWithEveryNewPart_ReplaysToTheSameHash()
        {
            var l = With("plasma", "mortar", "nanite", "mk2");
            Assert.AreEqual(Play(Level3(l), 1500), Play(Level3(l), 1500));
            var l2 = With("rail", "winch", "vent", "nanite", "mk2");
            Assert.AreEqual(Play(Level3(l2), 1500), Play(Level3(l2), 1500));
        }

        [Test]
        public void TheAutopilotUsesTheNewWeapons()
        {
            HlTune.CrackdownOn = false;   // GDD-D179's low-Crackdown health would change this run's kills; the rule here is the autopilot's weapon use
            try
            {
                var seen = new Dictionary<HlEv, int>(); var shots = new Dictionary<float, int>();
                Play(Level3(With("plasma", "mortar")), 4800, seen, shots);   // 80 s (was 40): on the rebuilt Undercity (collision, protocol 84) the first wave reaches the mech later; 40 s saw 2 plasma shots
                Assert.That(shots.ContainsKey(2f) && shots[2f] > 10, "plasma fired " + (shots.ContainsKey(2f) ? shots[2f] : 0));
                Assert.Greater(seen.ContainsKey(HlEv.MortarLaunch) ? seen[HlEv.MortarLaunch] : 0, 0, "the mortar fired");
                seen.Clear(); shots.Clear();
                Play(Level3(With("winch", "mortar")), 4800, seen, shots);   // 80 s, as above
                Assert.Greater(seen.ContainsKey(HlEv.WinchHook) ? seen[HlEv.WinchHook] : 0, 0, "the winch fired");
                Assert.Greater(seen.ContainsKey(HlEv.MortarLaunch) ? seen[HlEv.MortarLaunch] : 0, 0, "the mortar fired");
                seen.Clear(); shots.Clear();
                Play(Level3(With("rail", "vent")), 4800, seen, shots);   // GDD-D138: 80 s (was 40): with the new wave numbers the vent's three-close trigger no longer comes inside 40 s on this seed
                Assert.That(shots.ContainsKey(3f) && shots[3f] > 3, "the rail fired");
                Assert.Greater(seen.ContainsKey(HlEv.VentDump) ? seen[HlEv.VentDump] : 0, 0, "the vent fired");
            }
            finally { HlTune.CrackdownOn = true; }
        }
    }
}
