using System;
using System.Collections.Generic;
using System.Linq;
using Hardlight.Sim;
using NUnit.Framework;
using static Hardlight.Tests.ConvoyFixtures;

namespace Hardlight.Tests
{
    // GDD-D195 step 2 (Convoy round 2): the Convoy on foundry.json's M4 lane (24 m streets, 16 m chokes, the 10 m pinch at x 300 to 340). Every spot the sim
    // computes or reads for a spawn or a stand must be open floor: not inside a wall or a kit lot. Built on the real map; scripted frames only. One rule per test.
    public class HardlightConvoyLaneTests
    {
        // The body a walker (or a mech) has at a spot: nothing solid in its box, on the floor the truck drives on.
        static string Closed(Raid r, string what, float x, float z, float r_, float h, float floorY)
        {
            float feet = r.FloorAt(x, z, r_, floorY + 0.5f);
            if (r.Blocked(x, z, feet, r_, h)) return $"{what} ({x:0.0},{z:0.0}) is inside a wall";
            if (Math.Abs(feet - floorY) > 3f) return $"{what} ({x:0.0},{z:0.0}) is on floor {feet:0.0}, the lane is {floorY:0.0}";
            return null;
        }

        static void Add(List<string> fail, string s) { if (s != null) fail.Add(s); }

        // The bodies that landed since `before` (enemies list index): ground ones are checked at their X, Z; a drone's box is checked at its hover over the node.
        static void CheckNew(Raid r, int before, string tag, List<string> fail, bool needFloorY = true)
        {
            for (int i = before; i < r.Enemies.Count; i++)
            {
                var e = r.Enemies[i];
                if (e.Kind == EnemyKind.Drone || e.Kind == EnemyKind.Sniper) continue;   // fliers and roof perches are not lane spots
                Add(fail, Closed(r, $"{tag} {e.Kind}#{e.Id}", e.X, e.Z, e.R, e.H, r.Truck.Y));
            }
        }

        // ---- the leg spawns: segment drops, the set ambushes, the clamper, with the doors and with the ring fallback

        [TestCase(true)]
        [TestCase(false)]
        public void EveryLegSpawn_LandsOnOpenFloor_WithAndWithoutDoors(bool doors)
        {
            var fail = new List<string>();
            for (int stop = 0; stop <= 8; stop++)
            {
                var r = Stage(stop, 2);
                if (!doors) r.SetConvoyMap(new ConvoyMap());
                r.Enemies.Clear();
                for (int act = 1; act <= 3; act++)
                {
                    r.Act = act; int b = r.Enemies.Count; r.segmentDrop(); CheckNew(r, b, $"stop {stop} act {act} drop", fail);
                }
                for (int recipe = 0; recipe < 6; recipe++)
                {
                    r.Act = 3; int b = r.Enemies.Count; r.ambush(recipe, Math.Max(1, stop)); CheckNew(r, b, $"stop {stop} ambush {recipe}", fail);
                }
                { int b = r.Enemies.Count; r.dropClamper(0); CheckNew(r, b, $"stop {stop} clamper", fail); }
                foreach (float ahead in new[] { 40f, 45f, 48f, 50f, 55f, -35f })
                    foreach (float side in new[] { 0f, 6f, -6f, 8f, -8f })
                    { int b = r.Enemies.Count; r.spawnAhead(EnemyKind.Walker, false, ahead, side); CheckNew(r, b, $"stop {stop} spawnAhead({ahead},{side})", fail); }
            }
            Assert.IsEmpty(fail, string.Join("\n", fail.Distinct()));
        }

        // ---- the garrisons stand on their posts

        [Test]
        public void EveryGarrisonGuard_StandsOnOpenFloor_SoloAndDuo()
        {
            var fail = new List<string>();
            foreach (int players in new[] { 1, 2 })
                for (int stop = 1; stop <= 8; stop++)
                {
                    var r = Stage(stop, players, keepGuards: true);
                    foreach (var e in r.Enemies)
                    {
                        if (e.Site < 0 || e.Kind == EnemyKind.Drone) continue;
                        Add(fail, Closed(r, $"stop {stop} x{players} guard {e.Kind}#{e.Id} post {e.Post}", e.X, e.Z, e.R, e.H, r.Truck.Y));
                    }
                }
            Assert.IsEmpty(fail, string.Join("\n", fail.Distinct()));
        }

        [Test]
        public void EveryStopConsole_AndTheExitRing_IsOpenFloor()
        {
            var fail = new List<string>();
            var r = Stage(0);
            var stops = r.Level.Mission.Stops;
            for (int i = 0; i < stops.Length; i++)
                foreach (var c in stops[i].Controls ?? new int[0][])
                    Add(fail, Closed(r, $"stop {i} control", c[0] + 0.5f, c[2] + 0.5f, r.Move.MechRadius, r.Move.MechHeight, r.Truck.Y));
            var d = r.Level.Mission.Dock;
            Add(fail, Closed(r, "exit ring", d[0] + r.Tune.ExitDx, d[2] + r.Tune.ExitDz, r.Move.MechRadius, r.Move.MechHeight, r.Truck.Y));
            Assert.IsEmpty(fail, string.Join("\n", fail));
        }

        [Test]
        public void TheDockGateFallbackSpots_AreOpenFloor()
        {
            var fail = new List<string>(); var r = Stage(0);
            var P = r.Level.Foundry.Profile;
            for (int g = 0; g < P.DockGateSpawn.Length; g++)
                Add(fail, Closed(r, $"dock gate {g} spawn", P.DockGateSpawn[g][0], P.DockGateSpawn[g][1], 2.6f, 7.2f, r.Truck.Y));
            Assert.IsEmpty(fail, string.Join("\n", fail));
        }

        [Test]
        public void TheDockLastLoadSurge_LandsOnOpenFloor()
        {
            var fail = new List<string>();
            var r = Stage(9, 1);
            for (int i = 0; i < 4; i++) { int b = r.Enemies.Count; r.lastLoadSurge(i == 0); CheckNew(r, b, $"surge {i}", fail); }
            Assert.IsEmpty(fail, string.Join("\n", fail));
        }

        // ---- a mech fits past the truck on both sides at every stop spot

        [Test]
        public void AMechPassesTheTruck_OnBothSides_AtEveryStopSpot()
        {
            var fail = new List<string>();
            for (int stop = 0; stop <= 9; stop++)
            {
                var r = Stage(stop);
                var t = r.Truck; float nx = -t.Dz, nz = t.Dx, mr = r.Move.MechRadius, mh = r.Move.MechHeight;
                float off = ConvoyTruckHalfW + mr + 0.1f;
                foreach (float side in new[] { 1f, -1f })
                    for (float along = -ConvoyTruckHalfL; along <= ConvoyTruckHalfL + 0.01f; along += 2f)
                    {
                        float x = t.X + t.Dx * along + side * nx * off, z = t.Z + t.Dz * along + side * nz * off;
                        Add(fail, Closed(r, $"stop {stop} {(side > 0 ? "left" : "right")} of the truck, {along:0} m along", x, z, mr, mh, t.Y));
                    }
            }
            Assert.IsEmpty(fail, string.Join("\n", fail));
        }

        const float ConvoyTruckHalfW = ConvoyTruck.HalfW, ConvoyTruckHalfL = ConvoyTruck.HalfL;
    }
}
