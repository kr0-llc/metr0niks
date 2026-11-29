using System;
using System.Linq;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D206 slice A (Proposed): the Burst and Live hazard kinds at GDD-D195 (2)'s numbers, plus the exploit-hunter's EX-1, EX-2 and EX-7 on them.
    // Fixture records on a quiet Uplink (no waves); the hazard is driven by direct calls (DevTripHazard, updateConvoyHazards) so nothing walks
    // between the ticks. One rule per test.
    public class HardlightHazardBurstLiveTests
    {
        const int Tell = 72;          // 1.2 s at 60 Hz
        const int LiveTicks = 360;    // 6 s

        // A quiet Uplink with one crew hazard: a burst round (x, z) of the first mech's spot + 30 m east, or a live 10 m square there.
        static Raid With(HazardKind kind, int players = 1, float seconds = 0f)
        {
            var r = RaidFixtures.Quiet(players);
            foreach (var m in r.Mechs) m.Armor = m.MaxArmor = 1e6f;
            var m0 = r.Mechs[0];
            float cx = (float)Math.Floor(m0.X) + 30.5f, cz = (float)Math.Floor(m0.Z) + 0.5f, fy = r.FloorAt(cx, cz, 0.5f, 40f);
            int ix = (int)Math.Floor(cx), iz = (int)Math.Floor(cz);
            var rec = new ConvoyHazardRec
            {
                Id = 3, Name = "U1", Kind = kind, Life = seconds,
                TX = cx - 1.5f, TY = fy + 4f, TZ = cz - 1.5f, TW = 3f, TH = 3f, TD = 3f,
                DX = cx, DY = fy + Raid.BurstUp, DZ = cz, DR = 10f,
                Rects = kind == HazardKind.Live ? new[] { new HazardRect { X0 = ix - 5, Z0 = iz - 5, X1 = ix + 5, Z1 = iz + 5, Y = fy } } : new HazardRect[0],
            };
            r.SetConvoyMap(new ConvoyMap { Hazards = new[] { rec } });
            r.ClearEnemies(); r.Events.Clear();
            return r;
        }

        static ConvoyHazardRec Rec(Raid r) => r.Hazards[0].Rec;
        static float Floor(Raid r) => Rec(r).Kind == HazardKind.Live ? Rec(r).Rects[0].Y : Rec(r).DY - Raid.BurstUp;

        // A walker whose centre is (dx, dy, dz) off the burst's centre (dy 0: centre at the burst's height; its feet stay on the floor band).
        static Enemy Walker(Raid r, float dx, float dz, float hp = 100000f)
        {
            var c = Rec(r);
            var w = new Enemy { Id = ++r.EnemyIds, Kind = EnemyKind.Walker, X = c.DX + dx, Z = c.DZ + dz, Hp = hp, MaxHp = hp, R = 2.6f, H = 4, Cd = 99 };
            w.Y = c.DY - w.H * 0.5f;   // CentreY = DY: feet 0 m over the floor (DY is floor + 2)
            r.Enemies.Add(w); return w;
        }

        static Enemy GroundWalker(Raid r, float x, float z, float hp = 100000f)
        {
            var w = new Enemy { Id = ++r.EnemyIds, Kind = EnemyKind.Walker, X = x, Y = Floor(r), Z = z, Hp = hp, MaxHp = hp, R = 2.6f, H = 7, Cd = 99 };
            r.Enemies.Add(w); return w;
        }

        static void Fire(Raid r, int by = 0)
        {
            Assert.IsTrue(r.DevTripHazard(0, by));
            for (int t = 0; t < Tell; t++) r.updateConvoyHazards();
            Assert.IsTrue(r.Events.Any(e => e.Type == HlEv.HazardFire), "fired after the tell");
        }

        static float Took(Raid r, Enemy e) => r.Events.Where(v => v.Type == HlEv.EnemyHit && v.A == e.Id).Sum(v => v.V);
        static float MechTook(Raid r, int i) => r.Events.Where(v => v.Type == HlEv.MechHit && v.A == i).Sum(v => v.V);

        static void PutMech(Raid r, int i, float x, float z, float up = 0f) { var m = r.Mechs[i]; m.X = x; m.Z = z; m.Y = Floor(r) + up; m.Grounded = up == 0f; }

        // ---- Burst

        [Test]
        public void ABurst_Deals300AtItsCentre()
        {
            var r = With(HazardKind.Burst); var w = Walker(r, 0f, 0f);
            Fire(r); Assert.AreEqual(300f, Took(r, w));
        }

        [Test]
        public void ABurst_Deals150AtItsEdge()
        {
            var r = With(HazardKind.Burst); var w = Walker(r, 10f, 0f);
            Fire(r); Assert.AreEqual(150f, Took(r, w));
        }

        [Test]
        public void ABurst_DealsNothingPastItsRadius()
        {
            var r = With(HazardKind.Burst); var w = Walker(r, 10.5f, 0f);
            Fire(r); Assert.AreEqual(0f, Took(r, w));
        }

        [Test]
        public void ABurst_FallsOffBySquaredDistance()
        {
            var r = With(HazardKind.Burst); var w = Walker(r, 5f, 0f);   // d2 / r2 = 0.25: 300 - 150 x 0.25
            Fire(r); Assert.AreEqual(262f, Took(r, w), "262.5 rounded once, to even (Math.Round)");
        }

        [Test]
        public void ABurst_Deals40ToAMechAtItsCentre_And20AtItsEdge()
        {
            var r = With(HazardKind.Burst, players: 2);
            var c = Rec(r);
            PutMech(r, 0, c.DX, c.DZ); PutMech(r, 1, c.DX, c.DZ + 10f);
            Fire(r);
            Assert.AreEqual(40f, MechTook(r, 0)); Assert.AreEqual(20f, MechTook(r, 1));
        }

        [Test]
        public void ABurst_ShovesNoMech()
        {
            var r = With(HazardKind.Burst); var c = Rec(r); PutMech(r, 0, c.DX + 3f, c.DZ);
            Fire(r); Assert.AreEqual(0f, r.Mechs[0].ShoveT);
        }

        [Test]
        public void ADroneInsideABurst_TakesIt()
        {
            var r = With(HazardKind.Burst); var c = Rec(r);
            var d = RaidFixtures.Drone(++r.EnemyIds, c.DX, c.DY, c.DZ, 100000f); d.Stag = 0f; r.Enemies.Add(d);   // not staggered (the fixture's Stag 100 takes x1.5)
            Fire(r); Assert.AreEqual(300f, Took(r, d));
        }

        [Test]
        public void ABurstsKill_IsTheTrippers_AndHazardEndCountsIt()
        {
            var r = With(HazardKind.Burst, players: 2); var w = Walker(r, 0f, 0f, hp: 100f);
            Fire(r, by: 1);
            Assert.IsFalse(w.Alive); Assert.AreEqual(1, w.LastBy, "the tripper's kill");
            var end = r.Events.Single(e => e.Type == HlEv.HazardEnd);
            Assert.AreEqual(1f, end.V, "HazardEnd's V: the hazard's kills");
        }

        [Test]
        public void ABurst_IsSpentTheTickItFires()
        {
            var r = With(HazardKind.Burst); Fire(r);
            Assert.AreEqual(HazardState.Spent, r.Hazards[0].State);
            Assert.AreEqual(1, r.Events.Count(e => e.Type == HlEv.HazardEnd));
        }

        [Test]
        public void ABurst_MissesAGroundBodyOnARoofOverIt()   // EX-7
        {
            var r = With(HazardKind.Burst); var w = Walker(r, 0f, 0f); w.Y += 7f;   // feet 7 m up: inside 10 m in 3D, off the floor band
            Fire(r); Assert.AreEqual(0f, Took(r, w));
        }

        [Test]
        public void ABurst_SkipsAnEnemyStillDroppingIn()   // EX-2
        {
            var r = With(HazardKind.Burst); var w = Walker(r, 0f, 0f); w.Dropping = true;
            Fire(r); Assert.AreEqual(0f, Took(r, w));
        }

        [Test]
        public void ABurstInAJuggernautsCoreWindow_LeavesItAbove80Percent()   // EX-1
        {
            var r = With(HazardKind.Burst); var c = Rec(r);
            var b = new Enemy { Id = ++r.EnemyIds, Kind = EnemyKind.Boss, X = c.DX, Z = c.DZ, Hp = 2000f, MaxHp = 2000f, R = 4f, H = 4, Cd = 99, Weak = 5f };
            b.Y = c.DY - b.H * 0.5f; r.Enemies.Add(b);
            Fire(r);
            Assert.AreEqual(300f * r.Tune.HazBossMul, Took(r, b), "HazBossMul of the blow, no weak-point x");
            Assert.Greater(b.Hp, 0.8f * b.MaxHp);
        }

        // ---- Live

        [Test]
        public void ALiveFloor_Lives6Seconds_ThenEndsOnce()
        {
            var r = With(HazardKind.Live); Fire(r);
            Assert.AreEqual(HazardState.Live, r.Hazards[0].State);
            for (int t = 0; t < LiveTicks - 1; t++) r.updateConvoyHazards();
            Assert.AreEqual(HazardState.Live, r.Hazards[0].State, "still live at 6 s less a tick");
            r.updateConvoyHazards();
            Assert.AreEqual(HazardState.Spent, r.Hazards[0].State);
            for (int t = 0; t < 120; t++) r.updateConvoyHazards();
            Assert.AreEqual(1, r.Events.Count(e => e.Type == HlEv.HazardEnd));
        }

        [Test]
        public void ALiveFloor_Burns40ASecondIntoAGroundEnemy_Tagged()
        {
            var r = With(HazardKind.Live); var a = Rec(r).Rects[0]; var w = GroundWalker(r, a.X0 + 2.5f, a.Z0 + 2.5f);
            Fire(r); for (int t = 0; t < LiveTicks; t++) r.updateConvoyHazards();
            Assert.AreEqual(240f, Took(r, w), 1e-3f, "40/s for 6 s");
            Assert.IsTrue(r.Events.Where(e => e.Type == HlEv.EnemyHit && e.A == w.Id).All(e => e.B == Raid.LiveHitB), "quiet pulses, B LiveHitB");
            Assert.AreEqual(0, w.LastBy, "credited to the tripper");
        }

        [Test]
        public void ALiveFloor_Burns15ASecondAnd10HeatIntoAGroundedMech()
        {
            var r = With(HazardKind.Live); var a = Rec(r).Rects[0]; PutMech(r, 0, a.X0 + 5f, a.Z0 + 5f); var m = r.Mechs[0]; m.Heat = 0f;
            Fire(r); for (int t = 0; t < LiveTicks; t++) r.updateConvoyHazards();
            Assert.AreEqual(90f, MechTook(r, 0), 1e-3f, "15/s for 6 s");
            Assert.AreEqual(60f * m.Stats.HeatMul, m.Heat, 1e-3f, "+10 heat/s for 6 s");
            Assert.IsTrue(r.Events.Where(e => e.Type == HlEv.MechHit).All(e => e.B == Raid.LiveMechB));
        }

        [Test]
        public void ALiveFloor_LeavesAJettingMechAlone()
        {
            var r = With(HazardKind.Live); var a = Rec(r).Rects[0]; PutMech(r, 0, a.X0 + 5f, a.Z0 + 5f, up: 3f);
            Fire(r); for (int t = 0; t < LiveTicks; t++) r.updateConvoyHazards();
            Assert.AreEqual(0f, MechTook(r, 0));
        }

        [Test]
        public void ALiveFloor_LeavesADroneAlone()
        {
            var r = With(HazardKind.Live); var a = Rec(r).Rects[0];
            var d = RaidFixtures.Drone(++r.EnemyIds, a.X0 + 5f, a.Y, a.Z0 + 5f, 100000f); d.Cd = 99; r.Enemies.Add(d);
            Fire(r); for (int t = 0; t < LiveTicks; t++) r.updateConvoyHazards();
            Assert.AreEqual(0f, Took(r, d));
        }

        [Test]
        public void ALiveFloor_LayNoSlagPool()
        {
            var r = With(HazardKind.Live); Fire(r);
            Assert.AreEqual(0, r.Pools.Count); Assert.IsFalse(r.Events.Any(e => e.Type == HlEv.PoolStart));
        }

        [Test]
        public void ALiveFloor_KeepsTheRecordsSeconds()
        {
            var r = With(HazardKind.Live, seconds: 2f); Fire(r);
            for (int t = 0; t < 120; t++) r.updateConvoyHazards();
            Assert.AreEqual(HazardState.Spent, r.Hazards[0].State);
        }
    }
}
