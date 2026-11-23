using System;
using System.Collections.Generic;
using System.Linq;
using Hardlight.Sim;
using NUnit.Framework;
using static Hardlight.Tests.ConvoyFixtures;

namespace Hardlight.Tests
{
    // GDD-D195 (1), Proposed: spawn doors. Test fixtures stand in for the kit thread's M4 records (foundry.json has none yet). One rule per test.
    public class HardlightConvoyDoorTests
    {
        // ---- fixtures: a door `ahead` route metres from the truck, its mouth `side` metres across the lane (+ left of the heading)

        public static ConvoyDoorRec DoorAt(Raid r, int id, float ahead, float side = 6f)
        {
            float arc = r.Truck.Arc + ahead;
            r.RoutePoint(arc, out float x, out float z); r.RoutePoint(arc + 1f, out float x2, out float z2);
            float dx = x2 - x, dz = z2 - z, l = (float)Math.Sqrt(dx * dx + dz * dz); if (l < 1e-3f) { dx = 0; dz = 1; l = 1; }
            dx /= l; dz /= l;
            float mx = x - dz * side, mz = z + dx * side, dxo = x - dz * (side + 3f), dzo = z + dx * (side + 3f);
            float y = r.FloorAt(mx, mz, 2f, 40f);
            return new ConvoyDoorRec { Id = id, X = dxo, Y = y, Z = dzo, HatchY = y + 14f, RouteM = arc, Facing = 0,
                MX0 = (int)Math.Floor(mx) - 2, MZ0 = (int)Math.Floor(mz) - 2, MX1 = (int)Math.Floor(mx) + 2, MZ1 = (int)Math.Floor(mz) + 2 };
        }

        public static Raid WithDoors(params float[] aheads)
        {
            var r = Stage(2); var doors = new List<ConvoyDoorRec>();
            for (int i = 0; i < aheads.Length; i++) doors.Add(DoorAt(r, 10 + i, aheads[i]));
            r.SetConvoyMap(new ConvoyMap { Doors = doors.ToArray() });
            r.Enemies.Clear(); r.Events.Clear();
            return r;
        }

        static List<HlEvent> Opens(Raid r) => r.Events.Where(e => e.Type == HlEv.DoorOpen).ToList();
        static float DistToMouth(ConvoyDoorRec d, float x, float z)
        {
            float cx = Math.Max(d.MX0, Math.Min(x, d.MX1)), cz = Math.Max(d.MZ0, Math.Min(z, d.MZ1));
            return (float)Math.Sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz));
        }

        [Test]
        public void NoDoorRecords_TheRaidSpawnsAndHashesAsBefore()
        {
            var keep = Raid.ConvoyMapFor; Raid a, b;
            try { Raid.ConvoyMapFor = _ => null; a = Stage(2); } finally { Raid.ConvoyMapFor = keep; }
            b = Stage(2); b.SetConvoyMap(new ConvoyMap());
            Assert.AreEqual(a.StateHash(), b.StateHash());
            a.segmentDrop(); b.segmentDrop();
            Assert.AreEqual(a.StateHash(), b.StateHash(), "the ring round the truck, the same draws");
            Assert.IsFalse(b.Events.Any(e => e.Type == HlEv.DoorOpen));
        }

        [Test]
        public void ASegmentDrop_WalkersStepOutWithin6mOfTheDoorMouth()
        {
            var r = WithDoors(60f); r.Act = 2; var d = r.Doors[0].Rec;
            r.segmentDrop();
            var walkers = r.Enemies.Where(e => e.Kind == EnemyKind.Walker).ToList();
            Assert.Greater(walkers.Count, 0);
            foreach (var w in walkers) Assert.LessOrEqual(DistToMouth(d, w.X, w.Z), 6f, "every walker at the mouth");
            Assert.IsTrue(Opens(r).Any(e => e.A == d.Id && e.B == 0));
        }

        [Test]
        public void ASegmentDrop_DronesLaunchFromTheHatchOverTheDoor()
        {
            var r = WithDoors(60f); r.Act = 1; var d = r.Doors[0].Rec;
            r.segmentDrop();
            var drones = r.Enemies.Where(e => e.Kind == EnemyKind.Drone).ToList();
            Assert.Greater(drones.Count, 0);
            foreach (var e in drones) { Assert.GreaterOrEqual(e.Y, d.HatchY - 1e-3f, "out of the hatch"); Assert.Less(Math.Abs(e.X - d.X) + Math.Abs(e.Z - d.Z), 16f); }
            Assert.IsTrue(Opens(r).Any(e => e.A == d.Id && e.B == 1));
        }

        [Test]
        public void ADropHasTheSameCountWithDoorsAsWithout()
        {
            var a = Stage(2); a.Act = 2; a.Enemies.Clear(); a.segmentDrop();
            var b = WithDoors(60f); b.Act = 2; b.segmentDrop();
            Assert.AreEqual(a.Enemies.Count, b.Enemies.Count);
        }

        [Test]
        public void OnlyDoorsInThe30To120mBandServe()
        {
            var r = WithDoors(10f, 70f, 200f);
            Assert.AreEqual(1, r.PickDoor());
            Assert.AreEqual(1, r.PickDoor(), "the only one in the band, every time");
        }

        [Test]
        public void TwoDoorsInTheBand_TheNearestFirstThenTheyAlternate()
        {
            var r = WithDoors(50f, 90f);
            Assert.AreEqual(new[] { 0, 1, 0, 1 }, new[] { r.PickDoor(), r.PickDoor(), r.PickDoor(), r.PickDoor() });
        }

        [Test]
        public void NoDoorInTheBand_TheNextDoorAheadServes_NeverOneBehind()
        {
            var r = WithDoors(-50f, 10f, 200f);
            Assert.AreEqual(2, r.PickDoor());
        }

        [Test]
        public void NoDoorAhead_TheSpawnFallsBackToTheRing()
        {
            var r = WithDoors(-50f); r.Act = 2;
            Assert.AreEqual(-1, r.PickDoor());
            r.segmentDrop();
            Assert.Greater(r.Enemies.Count, 0); Assert.AreEqual(0, Opens(r).Count);
        }

        [Test]
        public void TheRearChase_ComesFromADoorAhead_NotBehindTheTruck()
        {
            var r = WithDoors(60f); var d = r.Doors[0].Rec;
            r.spawnAhead(EnemyKind.Drone, false, -40f, 5f);
            var e = r.Enemies.Single();
            Assert.Less(Math.Abs(e.X - d.X) + Math.Abs(e.Z - d.Z), 16f, "at the door 60 m ahead, not 40 m behind");
        }

        [Test]
        public void AShutDoorIsSkipped()
        {
            var r = WithDoors(50f, 90f); r.Doors[0].Shut = true;
            Assert.AreEqual(1, r.PickDoor()); Assert.AreEqual(1, r.PickDoor());
        }

        [Test]
        public void TheClamperComesOutOfTheDoorNearestClampAhead()
        {
            var r = WithDoors(35f, 65f, 110f);   // solo: ClampAhead 60 m
            r.dropClamper(0);
            var c = r.Enemies.Single(e => e.Id == r.ClamperId);
            Assert.LessOrEqual(DistToMouth(r.Doors[1].Rec, c.X, c.Z), 6f);
            Assert.IsTrue(r.Events.Any(e => e.Type == HlEv.ClamperDrop && e.A == c.Id));
        }

        [Test]
        public void AtTheDock_TheDoorsAreNotUsed()
        {
            var r = AtDock();
            Assert.AreEqual(-1, r.PickDoor());
        }

        static Raid AtDock()
        {
            var r = Make(); r.DevConvoyTo(r.LastStopIdx);
            r.SetConvoyMap(new ConvoyMap { Doors = new[] { DoorAt(r, 1, 60f) } });
            return r;
        }

        [Test]
        public void DoorsAreHashed_AndAReplayAgrees()
        {
            var a = Stage(2); var b = WithDoors(60f); a.Enemies.Clear(); a.Events.Clear();
            Assert.AreNotEqual(a.StateHash(), b.StateHash(), "the records are in the hash");
            ulong Play() { var r = WithDoors(60f, 90f); r.Act = 2; for (int i = 0; i < 3; i++) r.segmentDrop(); Run(r, 2f); return r.StateHash(); }
            Assert.AreEqual(Play(), Play());
        }
    }
}
