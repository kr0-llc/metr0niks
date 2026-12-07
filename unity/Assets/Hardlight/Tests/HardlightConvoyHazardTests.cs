using System;
using System.Collections.Generic;
using System.Linq;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using static Hardlight.Tests.ConvoyFixtures;

namespace Hardlight.Tests
{
    // GDD-D195 (2), Proposed: the Convoy's one-shot hazards (pour and drop; the kit thread's H1 to H6 are those two kinds, K2). Test fixtures stand in for
    // the M5 records. One rule per test.
    public class HardlightConvoyHazardTests
    {
        const int Tell = 72;   // 1.2 s at 60 Hz

        // A hazard 25 m ahead of the truck, 10 m to its left: the trigger a 3 m box 4 m up, the area a 10 m square round that spot on the floor.
        static Raid With(HazardKind kind, int door = -1, float life = 0f, int players = 1, bool overTruck = false)
        {
            var r = Stage(2, players);
            float arc = r.Truck.Arc + 25f;
            r.RoutePoint(arc, out float x, out float z); r.RoutePoint(arc + 1f, out float x2, out float z2);
            float dx = x2 - x, dz = z2 - z, l = (float)Math.Sqrt(dx * dx + dz * dz); dx /= l; dz /= l;
            float cx = overTruck ? r.Truck.X : x - dz * 10f, cz = overTruck ? r.Truck.Z : z + dx * 10f, y = overTruck ? r.Truck.Y : r.FloorAt(cx, cz, 2f, 40f);
            int ix = (int)Math.Floor(cx), iz = (int)Math.Floor(cz);
            var rec = new ConvoyHazardRec
            {
                Id = 7, Kind = kind, Stop = 2, Door = door, Life = life,
                TX = cx - 1.5f, TY = y + 4f, TZ = cz - 1.5f, TW = 3f, TH = 3f, TD = 3f,
                Rects = new[] { new HazardRect { X0 = ix - 5, Z0 = iz - 5, X1 = ix + 5, Z1 = iz + 5, Y = y } },
            };
            var doors = door >= 0 ? new[] { HardlightConvoyDoorTests.DoorAt(r, door, 60f) } : new ConvoyDoorRec[0];
            r.SetConvoyMap(new ConvoyMap { Doors = doors, Hazards = new[] { rec } });
            r.Enemies.Clear(); r.Events.Clear();
            foreach (var m in r.Mechs) Put(r, m.Idx, r.Truck.X - 4f * r.Truck.Dx, r.Truck.Z - 4f * r.Truck.Dz);
            return r;
        }

        static ConvoyHazardRec Rec(Raid r) => r.Hazards[0].Rec;
        static float Ax(Raid r) => (Rec(r).Rects[0].X0 + Rec(r).Rects[0].X1) * 0.5f;
        static float Az(Raid r) => (Rec(r).Rects[0].Z0 + Rec(r).Rects[0].Z1) * 0.5f;

        static void Steps(Raid r, int n, Action<Raid> each = null)
        {
            for (int t = 0; t < n && r.State == RaidState.Playing; t++)
            {
                var inp = new PilotInput[r.Mechs.Count];
                for (int i = 0; i < inp.Length; i++) inp[i] = RaidFixtures.Idle(r.Mechs[i]);
                r.Step(inp); each?.Invoke(r);
            }
        }

        static Enemy Walker(Raid r, float x, float z)
        {
            var w = new Enemy { Id = ++r.EnemyIds, Kind = EnemyKind.Walker, X = x, Y = Rec(r).Rects[0].Y, Z = z, Hp = 100000, MaxHp = 100000, R = 2.6f, H = 7, Cd = 99 };
            r.Enemies.Add(w); return w;
        }

        static Enemy Drone(Raid r, float up)
        {
            var d = RaidFixtures.Drone(++r.EnemyIds, Ax(r), Rec(r).Rects[0].Y + up, Az(r)); r.Enemies.Add(d); return d;
        }

        // A pilot's shot through the trigger's centre this tick (the event a minigun round emits).
        static void ShotThrough(Raid r, int by, float weapon = 0)
        {
            var c = Rec(r); var m = r.Mechs[by];
            r.Emit(HlEv.Shot, by, 0, m.X, m.Y + 4f, m.Z, weapon, Grade.None, c.CX + (c.CX - m.X), c.CY + (c.CY - m.Y - 4f), c.CZ + (c.CZ - m.Z));
        }

        [Test]
        public void TwoMinigunRounds_DoNotTrip_TheThirdDoes()   // kr0 2026-12-01 (09508d2a): a few hits, easy but deliberate; 2026-12-07: 3, was 4
        {
            var r = With(HazardKind.Pour);
            for (int i = 0; i < 2; i++) ShotThrough(r, 0);
            r.updateConvoyHazards(); Assert.AreEqual(HazardState.Armed, r.Hazards[0].State, "2 of 3");
            r.Events.Clear();   // the hazards read this tick's events: the next round is a new one
            ShotThrough(r, 0); r.updateConvoyHazards(); Assert.AreEqual(HazardState.Tell, r.Hazards[0].State, "3");
        }

        [Test]
        public void TwoShotgunBlasts_TripIt()   // a shotgun shot counts 2
        {
            var r = With(HazardKind.Pour);
            ShotThrough(r, 0, 1); r.updateConvoyHazards(); Assert.AreEqual(HazardState.Armed, r.Hazards[0].State, "one blast is not enough");
            r.Events.Clear(); ShotThrough(r, 0, 1); r.updateConvoyHazards(); Assert.AreEqual(HazardState.Tell, r.Hazards[0].State);
        }

        [Test]
        public void AHeldMinigunAtTheTrigger_TripsIt()
        {
            var r = With(HazardKind.Pour); var m = r.Mechs[0]; var c = Rec(r);
            Raid.Forward(m.Aim, out float fx, out float fz);   // the trigger 10 m straight ahead of the mech at its gun's height, nothing between
            c.TX = m.X + fx * 10f - 1.5f; c.TZ = m.Z + fz * 10f - 1.5f; c.TY = m.Y + HlTune.EyeHeight - 2.5f; c.TH = 4f;
            for (int t = 0; t < 120 && r.Hazards[0].State == HazardState.Armed; t++) { m.Heat = 0; r.Step(new[] { PilotInput.Make(0, 0, c.CX, c.CY, c.CZ, PilotInput.Fire) }); }
            Assert.AreNotEqual(HazardState.Armed, r.Hazards[0].State, "two seconds of fire trips it");
            Assert.AreEqual(0, r.Hazards[0].By);
        }

        [Test]
        public void EnemyFire_NeverTrips()
        {
            var r = With(HazardKind.Drop); var c = Rec(r);
            for (int i = 0; i < 50; i++)
            {
                r.Emit(HlEv.EnemyShot, 1, 0, c.CX, c.CY, c.CZ);
                r.Emit(HlEv.Shot, -1, 0, c.CX - 10, c.CY, c.CZ, 0, Grade.None, c.CX + 10, c.CY, c.CZ);   // not a pilot
                r.Orbs.Add(new Orb { X = c.CX, Y = c.CY, Z = c.CZ, Life = 1, Dmg = 50, From = 99 });
            }
            r.updateConvoyHazards(); Steps(r, 30);
            Assert.AreEqual(HazardState.Armed, r.Hazards[0].State); Assert.AreEqual(0f, r.Hazards[0].Hit);
        }

        [Test]
        public void TheTell_Is1Point2Seconds_NothingFiresBefore()
        {
            var r = With(HazardKind.Drop); var w = Walker(r, Ax(r), Az(r)); float hp = w.Hp;
            r.DevTripHazard(0); Assert.IsTrue(r.Events.Any(e => e.Type == HlEv.HazardTripped && e.A == 7 && e.Y2 == Tell));
            Steps(r, Tell - 1, d => { w.X = Ax(d); w.Z = Az(d); });
            Assert.IsFalse(r.Events.Any(e => e.Type == HlEv.HazardFire)); Assert.AreEqual(hp, w.Hp);
            Steps(r, 1);
            Assert.IsTrue(r.Events.Any(e => e.Type == HlEv.HazardFire && e.A == 7));
        }

        [Test]
        public void APour_LaysASlagPoolOverItsRect_ForEightSeconds_CreditedToTheTripper()
        {
            var r = With(HazardKind.Pour, players: 2); r.DevTripHazard(0, 1); Steps(r, Tell);
            var p = r.Pools.Single(); var a = Rec(r).Rects[0];
            Assert.AreEqual(new[] { a.X0, a.Z0, a.X1, a.Z1 }, new[] { p.X0, p.Z0, p.X1, p.Z1 });
            Assert.AreEqual(8 * 60, p.Life); Assert.AreEqual(1, p.By); Assert.AreEqual(HazardState.Live, r.Hazards[0].State);
        }

        [Test]
        public void ARecordsLife_SetsThePour_H6Is12Seconds()
        {
            var r = With(HazardKind.Pour, life: 12f); r.DevTripHazard(0); Steps(r, Tell);
            Assert.AreEqual(12 * 60, r.Pools.Single().Life);
        }

        [Test]
        public void APour_Burns50ASecondToAGroundEnemy()   // GDD-D195 (12), Accepted (kr0 2026-11-24, "Yes, double it"): twice a slag pool's 25
        {
            var r = With(HazardKind.Pour); var w = Walker(r, Ax(r), Az(r)); r.DevTripHazard(0); Steps(r, Tell, d => { w.X = Ax(d); w.Z = Az(d); });
            float hp = w.Hp; Steps(r, 60, d => { w.X = Ax(d); w.Z = Az(d); w.Y = Rec(d).Rects[0].Y; });
            Assert.AreEqual(50f, hp - w.Hp, 1f);
        }

        [Test]
        public void ASabotageSlagPool_StillBurns25ASecond()   // (12) is the Convoy hazard's pour only: a vat's pool keeps D165's 25
        {
            var r = With(HazardKind.Pour); var a = Rec(r).Rects[0]; r.DevTripHazard(0); Steps(r, Tell);   // the Convoy pour turns pools on; the vat pool sits 40 m off it
            int ox = 40; float cx = (a.X0 + a.X1) * 0.5f + ox, cz = (a.Z0 + a.Z1) * 0.5f;
            r.Pools.Add(new SlagPool { Id = 999, Vat = 0, By = -1, X0 = a.X0 + ox, Z0 = a.Z0, X1 = a.X1 + ox, Z1 = a.Z1, Y = a.Y, Life = 60 * 10 });
            var w = Walker(r, cx, cz); float hp = w.Hp;
            Steps(r, 60, d => { w.X = cx; w.Z = cz; w.Y = a.Y; });
            Assert.AreEqual(25f, hp - w.Hp, 1f);
            Assert.AreEqual(2f, MissionTune.Default.HazPourEnemyMul);
        }

        [Test]
        public void APour_BurnsAMechInIt_WithASlagHit()
        {
            var r = With(HazardKind.Pour); r.DevTripHazard(0); Steps(r, Tell);
            Put(r, 0, Ax(r), Az(r)); float arm = r.Mechs[0].Armor; r.Events.Clear();
            Steps(r, 60, d => Put(d, 0, Ax(d), Az(d)));
            Assert.AreEqual(10f, arm - r.Mechs[0].Armor, 1f);
        }

        [Test]
        public void APour_EndsWhenItsPoolCools_ThenItIsSpent()
        {
            var r = With(HazardKind.Pour); r.DevTripHazard(0); Steps(r, Tell + 8 * 60 + 2);
            Assert.AreEqual(HazardState.Spent, r.Hazards[0].State); Assert.AreEqual(0, r.Pools.Count);
        }

        [Test]
        public void ADrop_Deals600ToAGroundEnemyInItsRect()
        {
            var r = With(HazardKind.Drop); var w = Walker(r, Ax(r), Az(r)); r.DevTripHazard(0);
            Steps(r, Tell - 1, d => { w.X = Ax(d); w.Z = Az(d); w.Y = Rec(d).Rects[0].Y; }); float hp = w.Hp;
            Steps(r, 1);
            Assert.AreEqual(600f, hp - w.Hp, 1f);
        }

        [Test]
        public void ADrop_CrushesADroneAt19m()
        {
            var r = With(HazardKind.Drop); var d = Drone(r, 19f); r.DevTripHazard(0);
            Steps(r, Tell - 1, q => { d.X = Ax(q); d.Z = Az(q); d.Y = Rec(q).Rects[0].Y + 19f; });
            Steps(r, 1);
            Assert.IsFalse(d.Alive);
        }

        [Test]
        public void ADrop_LeavesADroneAt21mUntouched()
        {
            var r = With(HazardKind.Drop); var d = Drone(r, 21f); r.DevTripHazard(0);
            Steps(r, Tell - 1, q => { d.X = Ax(q); d.Z = Az(q); d.Y = Rec(q).Rects[0].Y + 21f; }); float hp = d.Hp;
            Steps(r, 1);
            Assert.IsTrue(d.Alive); Assert.AreEqual(hp, d.Hp);
        }

        [Test]
        public void ADrop_Hits60AndShovesAMechOutOfTheRect()
        {
            var r = With(HazardKind.Drop); r.DevTripHazard(0);
            Steps(r, Tell - 1, d => Put(d, 0, Ax(d) + 3f, Az(d))); float arm = r.Mechs[0].Armor;
            Steps(r, 1);
            Assert.AreEqual(60f, arm - r.Mechs[0].Armor, 1e-3f);
            Assert.IsTrue(r.Events.Any(e => e.Type == HlEv.MechHit && e.B == Raid.HazardHitB));
            Steps(r, 30);
            Assert.IsFalse(Rec(r).Rects[0].Contains(r.Mechs[0].X, r.Mechs[0].Z), "shoved out over the nearest edge");
        }

        [Test]
        public void ADrop_ShutsItsDoor_AndTheDoorIsSkipped()
        {
            var r = With(HazardKind.Drop, door: 3); r.DevTripHazard(0); Steps(r, Tell);
            Assert.IsTrue(r.Doors[0].Shut); Assert.AreEqual(7, r.Doors[0].ShutBy);
            Assert.IsTrue(r.Events.Any(e => e.Type == HlEv.DoorShut && e.A == 3 && e.B == 7));
            Assert.AreEqual(-1, r.PickDoor());
        }

        [Test]
        public void AKill_IsCreditedToThePilotWhoTrippedIt()
        {
            var r = With(HazardKind.Drop, players: 2); var w = Walker(r, Ax(r), Az(r)); w.Hp = w.MaxHp = 100; w.LastBy = 0;
            r.DevTripHazard(0, 1); Steps(r, Tell - 1, d => { w.X = Ax(d); w.Z = Az(d); w.Y = Rec(d).Rects[0].Y; });
            Steps(r, 1);
            Assert.IsFalse(w.Alive); Assert.AreEqual(1, r.Mechs[1].Kills); Assert.AreEqual(0, r.Mechs[0].Kills);
        }

        [Test]
        public void TheTruckAndAClamp_AreNeverHurt_EvenUnderTheArea()
        {
            foreach (var k in new[] { HazardKind.Drop, HazardKind.Pour })
            {
                var r = With(k, overTruck: true); r.Truck.Shield = 0; r.ClampOn = true; r.ClampHp = r.ClampMax = 500f;
                float arm = r.Truck.Armor; r.DevTripHazard(0); Steps(r, Tell + 120);
                Assert.AreEqual(arm, r.Truck.Armor, 1e-4f, k.ToString()); Assert.AreEqual(500f, r.ClampHp, 1e-4f, k.ToString());
            }
        }

        [Test]
        public void AHazardFiresOnce()
        {
            var r = With(HazardKind.Drop); r.DevTripHazard(0); Steps(r, Tell + 5);
            Assert.IsFalse(r.DevTripHazard(0)); for (int i = 0; i < 20; i++) ShotThrough(r, 0); r.updateConvoyHazards(); Steps(r, Tell + 5);
            Assert.AreEqual(1, r.Events.Count(e => e.Type == HlEv.HazardFire));
        }

        [Test]
        public void AnUntouchedHazard_IsNotHashed_ATrippedOneIs()
        {
            var a = Stage(2); a.SetConvoyMap(null); var b = With(HazardKind.Drop); a.Enemies.Clear(); a.Events.Clear();
            foreach (var m in a.Mechs) Put(a, m.Idx, a.Truck.X - 4f * a.Truck.Dx, a.Truck.Z - 4f * a.Truck.Dz);
            Assert.AreEqual(a.StateHash(), b.StateHash());
            b.DevTripHazard(0); Assert.AreNotEqual(a.StateHash(), b.StateHash());
        }

        [Test]
        public void ARecordsSeconds_SetsThePour_AndItsClearsAreRead()
        {
            var r = With(HazardKind.Pour); Rec(r).Seconds = 10f; Rec(r).Clears = new[] { new[] { 1, 2, 3, 4, 40, 4 } };
            Assert.AreEqual(10f, Rec(r).Life); Assert.AreEqual(40, r.Hazards[0].Rec.Clears[0][4]);
            ulong untouched = r.StateHash(); r.DevTripHazard(0); Steps(r, Tell);
            Assert.AreEqual(10 * 60, r.Pools.Single().Life); Assert.AreNotEqual(untouched, r.StateHash());
        }

        [Test]
        public void H2aAndH2b_CountOnceInNOfMFire()
        {
            var r = With(HazardKind.Drop); var a = Rec(r);
            ConvoyHazardRec Copy(int id, string name) => new ConvoyHazardRec { Id = id, Name = name, Kind = a.Kind, TX = a.TX, TY = a.TY, TZ = a.TZ, TW = a.TW, TH = a.TH, TD = a.TD, Rects = a.Rects };
            r.SetConvoyMap(new ConvoyMap { Hazards = new[] { Copy(1, "H1"), Copy(2, "H2a"), Copy(3, "H2b") } });
            Assert.AreEqual(2, r.HazardGroups);
            r.DevTripHazard(1); r.DevTripHazard(2); Steps(r, Tell + 2);
            Assert.AreEqual(1, r.HazardGroupsFired, "H2a and H2b are one");
            r.DevTripHazard(0); Steps(r, Tell + 2);
            Assert.AreEqual(2, r.HazardGroupsFired);
        }

        // A sweep (M4b's H8) round a pivot 12 m off the truck's left: arm 10 m, 0 to 180 degrees in 4 s, load 6 m up, band 4 m.
        static Raid WithSweep(out ConvoyHazardRec rec)
        {
            var r = With(HazardKind.Pour); var a = Rec(r);
            rec = new ConvoyHazardRec { Id = 8, Name = "H8", Kind = HazardKind.Sweep, TX = a.TX, TY = a.TY, TZ = a.TZ, TW = 3, TH = 3, TD = 3,
                PX = Ax(r), PY = a.Rects[0].Y, PZ = Az(r), Arm = 10, From = 0, To = 180, Height = 6, Width = 4, Life = 4 };
            r.SetConvoyMap(new ConvoyMap { Hazards = new[] { rec } });
            return r;
        }

        [Test]
        public void ASweep_SwingsFromToOverItsSeconds_HittingEachBodyInItsBandOnce()
        {
            var r = WithSweep(out var h);
            var w = new Enemy { Id = ++r.EnemyIds, Kind = EnemyKind.Walker, X = h.PX, Y = h.PY, Z = h.PZ + 6f, Hp = 100000, MaxHp = 100000, R = 2.6f, H = 7, Cd = 99 }; r.Enemies.Add(w);   // at 90 degrees
            var low = RaidFixtures.Drone(++r.EnemyIds, h.PX - 6f, h.PY + 5f, h.PZ + 0.5f); r.Enemies.Add(low);   // the sweep record has no Rects: place by the pivot
            var high = RaidFixtures.Drone(++r.EnemyIds, h.PX - 6f, h.PY + 9f, h.PZ + 0.5f); r.Enemies.Add(high);
            r.DevTripHazard(0); float hp = w.Hp; var angles = new List<float>();
            Steps(r, Tell + 4 * 60 + 2, d =>
            {
                w.X = h.PX; w.Z = h.PZ + 6f; w.Y = h.PY;
                if (low.Alive) { low.X = h.PX - 6f; low.Z = h.PZ + 0.5f; low.Y = h.PY + 5f; }    // at 180 degrees, under the load
                high.X = h.PX - 6f; high.Z = h.PZ + 0.5f; high.Y = h.PY + 9f;                    // over it
                foreach (var e in d.Events) if (e.Type == HlEv.HazardSweep && e.A == 8) angles.Add(e.V);
                d.Events.Clear();
            });
            Assert.AreEqual(600f, hp - w.Hp, 1f, "the walker once");
            Assert.IsFalse(low.Alive, "a drone under the load is crushed"); Assert.IsTrue(high.Alive, "one over it is not");
            Assert.AreEqual(0f, angles.First(), 1e-3f); Assert.AreEqual(180f, angles.Last(), 1e-3f);
            for (int i = 1; i < angles.Count; i++) Assert.GreaterOrEqual(angles[i], angles[i - 1]);
            Assert.AreEqual(HazardState.Spent, r.Hazards[0].State); Assert.AreEqual(1, r.HazardGroupsFired);
        }

        [Test]
        public void HostAndReplayAgree()
        {
            ulong Play() { var r = With(HazardKind.Pour); Walker(r, Ax(r), Az(r)); r.DevTripHazard(0); Steps(r, Tell + 200); return r.StateHash(); }
            Assert.AreEqual(Play(), Play());
        }
    }
}
