using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Hardlight.Gen;
using Hardlight.Gen.Maps;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // Foundry casting hall slice f (design/plans/2026-11-24-foundry-casting-hall.md, GDD-D202 to D204 Proposed): the sim rules gated on the interior record
    // (Sim/RaidInteriors.cs). Engine-free (sim tier). The fixture is the real Foundry with a test hall stamped into a free patch of it (prims plus an
    // ext.interiors record injected through AuthoredMap.Source): 48 x 48 m, floor 0, ceiling 24, roof 26, a 2 m wall ring, a west portal, one 12 m open bay, one
    // 2 x 2 column, and an 8 m deck on four legs (the legs in one 12 m chunk block, the deck running on into the next). One rule per test.
    public class HardlightHallRulesTests
    {
        const int W = 48, Ceil = 24, Roof = 26;
        static int hx, hz;                              // the hall's west and south edges (plus 4: off the 12 m chunk grid)
        static string baseJson, hallJson;

        // The real foundry.json now carries the casting hall's ext.interiors record (slice e); these tests splice their own test hall, so the real record is cut out first.
        static string WithoutTheRealHall(string json)
        {
            int a = json.IndexOf("\"interiors\": [", StringComparison.Ordinal);
            if (a < 0) return json;
            int b = json.IndexOf("}],\n", a, StringComparison.Ordinal) + "}],\n".Length;
            return json.Substring(0, a) + json.Substring(b);
        }

        static void Find()
        {
            if (hallJson != null) return;
            baseJson = WithoutTheRealHall(AuthoredMap.FileSource("foundry"));
            var lv = AuthoredMap.Build(AuthoredMap.Parse(baseJson), new FoundryKitShapes(), DistrictProfile.FoundrySeed);
            var g = lv.Grid; int gw = g.W, gd = g.D;
            var sum = new int[(gw + 1) * (gd + 1)];
            for (int z = 0; z < gd; z++)
                for (int x = 0; x < gw; x++)
                {
                    int occ = 0; for (int y = 1; y < g.H; y++) if (g.Cells[g.Index(x, y, z)] != 0) { occ = 1; break; }
                    sum[(z + 1) * (gw + 1) + x + 1] = occ + sum[z * (gw + 1) + x + 1] + sum[(z + 1) * (gw + 1) + x] - sum[z * (gw + 1) + x];
                }
            bool free(int x0, int z0, int x1, int z1) => sum[z1 * (gw + 1) + x1] - sum[z0 * (gw + 1) + x1] - sum[z1 * (gw + 1) + x0] + sum[z0 * (gw + 1) + x0] == 0;
            for (int z = ((gd - 60) / 12) * 12; z >= 12 && hallJson == null; z -= 12)
                for (int x = ((gw - 60) / 12) * 12; x >= 12; x -= 12)
                    if (free(x - 6, z - 6, x + W + 6, z + W + 6)) { hx = x + 4; hz = z + 4; break; }   // not on the 12 m chunk grid, as the real hall (x 244) is not
            Assert.Greater(hx, 0, "no free 60 x 60 m patch in the Foundry for the test hall");
            hallJson = Splice(baseJson);
        }

        static string P(string ink, int x, int y, int z, int w, int h, int d) =>
            "{\"kind\":\"box\",\"ink\":\"" + ink + "\",\"x\":" + x + ",\"y\":" + y + ",\"z\":" + z + ",\"w\":" + w + ",\"h\":" + h + ",\"d\":" + d + "}";

        static string Splice(string json)
        {
            var p = new List<string>
            {
                P("Slate", hx, 0, hz, W, Roof, 2), P("Slate", hx, 0, hz + W - 2, W, Roof, 2), P("Slate", hx, 0, hz + 2, 2, Roof, W - 4), P("Slate", hx + W - 2, 0, hz + 2, 2, Roof, W - 4),   // the wall ring
                P("Slate", hx, Ceil, hz, W, Roof - Ceil, W),                                  // the roof slab, record y 24 to 26
                P("Air", hx + 22, Ceil, hz + 22, 12, Roof - Ceil, 12),                        // the open bay
                P("Air", hx, 0, hz + 20, 2, 12, 8),                                           // the west portal
                P("Rust", hx + 40, 0, hz + 10, 2, Ceil, 2),                                   // a full-height column
                P("Rust", hx + 9, 0, hz + 13, 2, 8, 2), P("Rust", hx + 16, 0, hz + 13, 2, 8, 2), P("Rust", hx + 9, 0, hz + 18, 2, 8, 2), P("Rust", hx + 16, 0, hz + 18, 2, 8, 2),     // the legs, the west block
                P("Rust", hx + 8, 8, hz + 12, 28, 1, 8),                                     // the deck, over the legs' 12 m block and the next one
            };
            string rec = "\"interiors\": [{\"id\": \"test-hall\", \"rect\": [" + hx + "," + hz + "," + (hx + W) + "," + (hz + W) + "], \"floorY\": 0, \"ceilY\": " + Ceil + ", \"roofY\": " + Roof
                + ", \"bays\": [" + (hx + 22) + "," + (hz + 22) + "," + (hx + 34) + "," + (hz + 34) + "], \"portals\": [" + hx + "," + (hz + 20) + "," + (hx + 2) + "," + (hz + 28) + ",0,12]}],";
            int a = json.IndexOf("\"prims\": [", StringComparison.Ordinal), b = json.IndexOf("\"ext\": {", StringComparison.Ordinal);
            Assert.Greater(a, 0); Assert.Greater(b, 0);
            string o = json.Substring(0, a) + "\"prims\": [" + string.Join(",", p) + "," + json.Substring(a + "\"prims\": [".Length, b - a - "\"prims\": [".Length)
                + "\"ext\": {" + rec + json.Substring(b + "\"ext\": {".Length);
            return o;
        }

        // A Convoy raid on the Foundry with (or without) the test hall in its map file; the file source is the real one again once it is built.
        static Raid Build(bool hall)
        {
            Find();
            var keep = AuthoredMap.Source;
            try { AuthoredMap.Source = n => n == "foundry" ? (hall ? hallJson : baseJson) : keep(n); return ConvoyFixtures.Make(); }
            finally { AuthoredMap.Source = keep; }
        }

        static Raid StageAt(bool hall, int stop)
        {
            var r = Build(hall); r.DevConvoyTo(stop, 1); r.Enemies.RemoveAll(e => e.Site < 0); r.Events.Clear(); return r;
        }

        static Raid shared;
        static Raid Hall() { if (shared == null) shared = Build(true); shared.Enemies.Clear(); shared.Events.Clear(); return shared; }

        static Interior It(Raid r) => r.Level.Interiors.Items[0];
        static bool Inside(Raid r, float x, float z) => r.Level.Interiors.InteriorAt(x, z) >= 0;

        // two spots under the roof: clear of the deck (z 12 to 20), the bay (x 22 to 34, z 22 to 34) and the column
        static float RoofedX => hx + 8f; static float RoofedZ => hz + 38f;
        static float BayX => hx + 28f; static float BayZ => hz + 28f;

        static void Land(Raid r, Enemy e)
        {
            var idle = new PilotInput[r.Mechs.Count];
            for (int i = 0; i < idle.Length; i++) idle[i] = RaidFixtures.Idle(r.Mechs[i], 0);
            for (int t = 0; t < 1500 && e.Dropping && e.Alive; t++) { for (int i = 0; i < idle.Length; i++) { r.Mechs[i].Heat = 0; idle[i] = RaidFixtures.Idle(r.Mechs[i], 0); } r.Step(idle); }
        }

        // ---- the fixture itself

        [Test]
        public void TheTestHall_IsRead_AndItsRecordAndGridAgree()
        {
            var r = Hall(); var it = It(r);
            Assert.AreEqual(1, r.Level.Interiors.Count);
            Assert.AreEqual(new IRect(hx, hz, hx + W, hz + W), it.Rect);
            var g = r.District.Grid;
            Assert.AreNotEqual(0, g.Cells[g.Index(hx + 10, Ceil + 1, hz + 10)], "the slab sits on grid rows ceil + 1 to roof (record y + 1)");
            Assert.AreEqual(0, g.Cells[g.Index(hx + 28, Ceil + 1, hz + 28)], "the bay is open");
            Assert.AreEqual(0, g.Cells[g.Index(hx + 10, Ceil, hz + 10)], "the clear height ends under the slab");
        }

        // ---- the one drop rule: one test per kind

        static readonly EnemyKind[] Kinds = { EnemyKind.Walker, EnemyKind.Drone, EnemyKind.Sniper, EnemyKind.Tick, EnemyKind.Bulwark };

        [Test]
        public void ADrop_UnderTheRoof_StartsUnderTheCeiling_AndLandsOnTheFloor_ForEveryKind()   // walkers, drones, snipers (and the rest) through dropIn (SpawnAt is the Lab's wave spawn)
        {
            foreach (var k in Kinds)
            {
                var r = Hall();
                var e = r.SpawnAt(k, false, RoofedX, RoofedZ);
                Assert.LessOrEqual(e.Y + e.H, Ceil - Raid.DropMargin + 1e-3f, k + " starts under the ceiling, not over it");
                Assert.Less(e.Y, Ceil, k + " does not start on or over the roof");
                Land(r, e);
                Assert.IsFalse(e.Dropping, k + " lands");
                Assert.Less(e.Y, 12f, k + " lands on the hall's floor, not on its roof");
            }
        }

        [Test]
        public void AnEliteWalker_UnderTheRoof_StartsUnderTheCeiling()
        {
            var r = Hall(); var e = r.SpawnAt(EnemyKind.Walker, true, RoofedX, RoofedZ);
            Assert.LessOrEqual(e.Y + e.H, Ceil - Raid.DropMargin + 1e-3f); Assert.IsTrue(e.Elite);
        }

        [Test]
        public void ADrop_OverTheOpenBay_FallsFromTheSky_ThroughTheBay_ForEveryKind()
        {
            foreach (var k in Kinds)
            {
                var r = Hall();
                var e = r.SpawnAt(k, false, BayX, BayZ);
                if (k == EnemyKind.Tick) Assert.AreEqual(1f + HlRoster.TickDropHeight, e.Y, 1e-3f, "a tick drops 14 m, as today");
                else Assert.Greater(e.Y, Ceil + 2f, k + ": a bay drop starts over the roof line, as today");
                Land(r, e);
                Assert.IsFalse(e.Dropping, k + " lands"); Assert.Less(e.Y, 12f, k + " came down through the bay to the floor");
            }
        }

        [Test]
        public void ADrop_OutsideTheHall_IsNotCapped()
        {
            var r = Hall();
            var e = r.SpawnAt(EnemyKind.Walker, false, hx - 8f, hz + 24f);
            Assert.Greater(e.Y, Ceil + 2f, "outside the rect the drop is the old 45 m");
        }

        [Test]
        public void ADrop_AtTheBayEdge_IsCappedUnderTheRoof_ForWalkerEliteAndDrone()   // the footprint must fit the bay, or the slab lip catches it
        {
            foreach (var (k, el) in new[] { (EnemyKind.Walker, false), (EnemyKind.Walker, true), (EnemyKind.Drone, false) })
            {
                var r = Hall();
                var e = r.SpawnAt(k, el, hx + 22.5f, hz + 28f);   // half a metre inside the bay's west edge
                Assert.LessOrEqual(e.Y + e.H, Ceil - Raid.DropMargin + 1e-3f, k + (el ? " elite" : "") + " at the bay edge starts under the ceiling");
                Land(r, e); Assert.Less(e.Y, 12f);
            }
        }

        [Test]
        public void ADropOverTheDeck_StillStartsUnderTheCeiling_AndLandsOnTheDeck()
        {
            var r = Hall(); var e = r.SpawnAt(EnemyKind.Walker, false, hx + 30f, hz + 16f);   // over the deck's east block
            Assert.LessOrEqual(e.Y + e.H, Ceil - Raid.DropMargin + 1e-3f);
            Land(r, e); Assert.IsFalse(e.Dropping); Assert.AreEqual(9f, e.Y, 1.1f, "on the deck (underside y 8, top y 9)");
        }

        [Test]
        public void ADoorGroup_InTheHall_StepsOutAndLaunchesUnderTheRoof()   // door walkers, hatch drones, the clamper's door path: spawnGroup through dropIn
        {
            var r = StageAt(true, 2); r.Act = 2;
            float y = r.FloorAt(hx + 34f, hz + 38f, 2f, 10f);
            var rec = new ConvoyDoorRec { Id = 40, X = hx + 40f, Y = y, Z = hz + 36f, HatchY = y + 10f, RouteM = r.Truck.Arc + 60f, Facing = 3, MX0 = hx + 30, MZ0 = hz + 36, MX1 = hx + 38, MZ1 = hz + 42 };
            r.SetConvoyMap(new ConvoyMap { Doors = new[] { rec } }); r.Enemies.Clear(); r.Events.Clear();
            var made = r.DoorSpawn(new List<EnemyKind> { EnemyKind.Walker, EnemyKind.Walker, EnemyKind.Drone, EnemyKind.Drone }, true, 0, false);
            Assert.IsNotNull(made); Assert.AreEqual(4, made.Count);
            foreach (var e in made)
            {
                Assert.IsTrue(Inside(r, e.X, e.Z), "the door's mouth and hatch are in the hall");
                Assert.LessOrEqual(e.Y + e.H, Ceil - Raid.DropMargin + 1e-3f, e.Kind + " out of the door starts under the ceiling");
            }
            foreach (var e in made.Where(q => q.Kind == EnemyKind.Drone)) Assert.GreaterOrEqual(e.Y, rec.HatchY - 1e-3f, "drones still launch from the hatch");
            Assert.IsTrue(r.HatchOpen(rec.X, rec.Z, rec.HatchY), "the hatch is under the ceiling with no deck over it");
        }

        [Test]
        public void ADoorHatch_UnderADeck_OrOverTheCeiling_IsNotOpen()
        {
            var r = Hall();
            Assert.IsTrue(r.HatchOpen(hx + 8f, hz + 38f, 10f), "clear air under the ceiling");
            Assert.IsFalse(r.HatchOpen(hx + 30f, hz + 16f, 3f), "under the 8 m deck");
            Assert.IsFalse(r.HatchOpen(hx + 8f, hz + 38f, Ceil - 1f), "a drone's 2 m body does not fit under the ceiling");
            Assert.IsTrue(r.HatchOpen(hx + 28f, hz + 28f, Ceil + 10f), "over the open bay the sky is open");
            Assert.IsTrue(r.HatchOpen(hx - 10f, hz + 5f, 30f), "outside the hall nothing changes");
        }

        [Test]
        public void EveryDoorOfTheMap_HasItsHatchOpen()   // keeps decks off door hatches (Convoy hook 1): trivially true until the hall map lands, then it pins D3
        {
            var r = Build(false);
            Assert.Greater(r.Doors.Count, 0);
            foreach (var d in r.Doors.Where(q => r.Level.Interiors.InteriorAt(q.Rec.X, q.Rec.Z) >= 0)) Assert.IsTrue(r.HatchOpen(d.Rec.X, d.Rec.Z, d.Rec.HatchY), "door " + d.Rec.Id + ": no deck or roof over its hatch");
        }

        [Test]
        public void TheClamper_OutOfTheHallDoor_StartsUnderTheCeiling()
        {
            var r = StageAt(true, 2); r.Act = 2;
            float y = r.FloorAt(hx + 34f, hz + 38f, 2f, 10f);
            var rec = new ConvoyDoorRec { Id = 41, X = hx + 40f, Y = y, Z = hz + 36f, HatchY = y + 10f, RouteM = r.Truck.Arc + 60f, Facing = 3, MX0 = hx + 30, MZ0 = hz + 36, MX1 = hx + 38, MZ1 = hz + 42 };
            r.SetConvoyMap(new ConvoyMap { Doors = new[] { rec } }); r.Enemies.Clear(); r.Events.Clear();
            r.dropClamper(0);
            var c = r.Enemies.Find(e => e.Id == r.ClamperId);
            Assert.IsNotNull(c); Assert.IsTrue(Inside(r, c.X, c.Z));
            Assert.LessOrEqual(c.Y + c.H, Ceil - Raid.DropMargin + 1e-3f);
        }

        [Test]
        public void ARedeploy_AndASniperComingDown_UnderTheRoof_StartUnderTheCeiling()   // RaidEnemies.redeploy and RaidSniper.comeDown set Y by hand
        {
            var r = Hall();
            int n = r.Nav.NodeAt(RoofedX, 1f, RoofedZ); Assert.GreaterOrEqual(n, 0);
            var e = r.SpawnAt(EnemyKind.Walker, false, RoofedX, RoofedZ);
            e.Dropping = false; e.Y = 1f;
            typeof(Raid).GetMethod("redeploy", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(r, new object[] { e, n });
            Assert.IsTrue(e.Dropping); Assert.LessOrEqual(e.Y + e.H, Ceil - Raid.DropMargin + 1e-3f, "redeploy starts under the ceiling");
            var s = r.SpawnAt(EnemyKind.Sniper, false, RoofedX, RoofedZ); s.Dropping = false; s.Y = 1f;
            var m = r.Mechs[0]; m.X = RoofedX + 40f; m.Z = RoofedZ; m.Y = 1f;   // the nearest sight lines are inside the hall
            var comeDown = typeof(Raid).GetMethod("comeDown", BindingFlags.NonPublic | BindingFlags.Instance);
            bool ok = (bool)comeDown.Invoke(r, new object[] { s, m });
            if (ok && Inside(r, s.X, s.Z)) Assert.LessOrEqual(s.Y + s.H, Ceil - Raid.DropMargin + 1e-3f, "a sniper coming down inside the hall starts under the ceiling");
        }

        // ---- nothing on the roof

        [Test]
        public void TheNav_HasNoNodeOnTheHallsRoof_Walls_OrLintels_ButHasOnesOnTheFloorAndBay()
        {
            var r = Hall(); var it = It(r); int under = 0, over = 0;
            for (int n = 0; n < r.Nav.Count; n++)
            {
                if (!r.Nav.Alive[n] || !it.Rect.Contains(r.Nav.NX[n] + 0.5f, r.Nav.NZ[n] + 0.5f)) continue;
                if (r.Nav.NY[n] >= Ceil + 1 && !it.InOpenBay(r.Nav.NX[n] + 0.5f, r.Nav.NZ[n] + 0.5f)) over++; else under++;
            }
            Assert.AreEqual(0, over, "no node stands on the roof"); Assert.Greater(under, 100, "the floor and the deck are walkable");
        }

        [Test]
        public void ADropBy_AnyOnTheRoof_FloorOrAnodeOnTheRoofSlab_IsPutUnderIt()   // dropIn's floor clamp: a Lab spawn, the boss's and pack's FloorAt(x, z, r, H) pick the roof
        {
            var r = Hall();
            float roofTop = r.FloorAt(RoofedX, RoofedZ, 2f, r.District.Grid.H);
            Assert.GreaterOrEqual(roofTop, Roof, "the plain floor scan finds the roof (the fixture checks the rule is needed)");
            Assert.Less(r.UnderRoofFloor(RoofedX, RoofedZ, roofTop, 2f), 12f, "the clamped floor is the hall's floor");
            Assert.AreEqual(roofTop, r.UnderRoofFloor(hx - 6f, hz + 24f, roofTop, 2f), "outside the rect a floor is left alone");
        }

        [Test]
        public void NoSniperPerch_IsOnTheHallRoof_ButItIsOnWithoutTheRecord()
        {
            var r = Hall();
            var m = r.Mechs[0];
            var gather = typeof(Raid).GetMethod("gatherPerches", BindingFlags.NonPublic | BindingFlags.Instance);
            var list = (IList)typeof(Raid).GetField("perches", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(r);
            var keep = r.Level.Interiors; bool found = false;
            bool onRoof()   // the record kept aside: the control reads the roof's rect while the rule's own record is swapped out
            {
                foreach (var p in list)
                {
                    var t = p.GetType(); float x = (float)t.GetField("X").GetValue(p), y = (float)t.GetField("Y").GetValue(p), z = (float)t.GetField("Z").GetValue(p);
                    if (keep.InteriorAt(x, z) >= 0 && y >= Ceil) return true;
                }
                return false;
            }
            try
            {
                r.Level.Interiors = InteriorSet.Empty;
                // a stand round the hall, 40 to 90 m out on open floor, from which the bare roof is in a sniper's sight (the control)
                for (int ring = 40; ring <= 90 && !found; ring += 10)
                    for (int k = 0; k < 24 && !found; k++)
                    {
                        double a = k * Math.PI / 12; m.X = hx + W / 2 + (float)Math.Cos(a) * ring; m.Z = hz + W / 2 + (float)Math.Sin(a) * ring;
                        if (m.X < 4 || m.Z < 4 || m.X > r.District.Grid.W - 4 || m.Z > r.District.Grid.D - 4) continue;
                        m.Y = r.FloorAt(m.X, m.Z, 3f, 3f);
                        if (m.Y > 2f) continue;
                        gather.Invoke(r, new object[] { m, -1, HlRoster.SniperRangeHi, null });
                        found = onRoof();
                    }
            }
            finally { r.Level.Interiors = keep; }
            Assert.IsTrue(found, "control: with no record the bare roof is a perch from some stand (the test would catch the rule missing)");
            gather.Invoke(r, new object[] { m, -1, HlRoster.SniperRangeHi, null });
            Assert.IsFalse(onRoof(), "a hall's roof is never chosen");
        }

        [Test]
        public void ARepairPod_LaidOverTheHall_LandsUnderTheRoof()
        {
            var r = Hall(); r.Pods.Clear();
            typeof(Raid).GetMethod("layTruckPod", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(r, new object[] { RoofedX, RoofedZ, 0.1f });
            Assert.AreEqual(1, r.Pods.Count);
            Assert.Less(r.Pods[0].Y, Ceil, "the pod's node is on the floor, not on the roof"); Assert.AreEqual(RoofedX, r.Pods[0].X, 3f);
            for (int i = 0; i < 12; i++) { r.dropPod(); }
            foreach (var p in r.Pods) if (Inside(r, p.X, p.Z)) Assert.Less(p.Y, Ceil, "no pod node is on the roof");
        }

        // ---- the immune shell

        static Chunk At(Raid r, int x, int row, int z) => r.District.ChunkAtCell(x, row, z);

        [Test]
        public void TheShell_IsTheWallRing_TheSlab_TheColumn_AndNotTheDeckOrItsLegs()
        {
            var r = Hall(); var it = It(r); var d = r.District;
            Assert.IsTrue(r.IsShellCell(it, hx, 3, hz + 10), "the west wall");
            Assert.IsTrue(r.IsShellCell(it, hx + 10, 3, hz + W - 1), "the north wall");
            Assert.IsTrue(r.IsShellCell(it, hx + 10, Ceil + 1, hz + 10), "the slab");
            Assert.IsTrue(r.IsShellCell(it, hx + 40, 10, hz + 10), "the column's cells, the full-height run");
            Assert.IsFalse(r.IsShellCell(it, hx + 9, 4, hz + 13), "a leg is not shell");
            Assert.IsFalse(r.IsShellCell(it, hx + 30, 9, hz + 14), "the deck is not shell");
            Assert.IsFalse(r.IsShellCell(it, hx + 28, Ceil + 1, hz + 28), "the bay is open, and empty cells are never shell");
            Assert.IsTrue(d.Shell.Contains(At(r, hx, 3, hz + 10).Id)); Assert.IsTrue(d.Shell.Contains(At(r, hx + 10, Ceil + 1, hz + 10).Id)); Assert.IsTrue(d.Shell.Contains(At(r, hx + 40, 10, hz + 10).Id));
            Assert.IsFalse(d.Shell.Contains(At(r, hx + 9, 4, hz + 13).Id), "the legs' chunk"); Assert.IsFalse(d.Shell.Contains(At(r, hx + 30, 9, hz + 14).Id), "the deck's east chunk");
            Assert.IsFalse(d.Shell.Contains(District.GroundId));
        }

        [Test]
        public void TheShell_TakesNoDamage_FromAMinigun_AHeavy_OrACharge()
        {
            var r = Build(true); var d = r.District; var it = It(r);
            var cells = new[] { new[] { hx, 3, hz + 10 }, new[] { hx + 10, Ceil + 1, hz + 10 }, new[] { hx + 40, 10, hz + 10 }, new[] { hx + W - 1, 20, hz + W - 1 } };   // wall, roof slab, column, a corner
            foreach (var c in cells)
            {
                var ch = At(r, c[0], c[1], c[2]); Assert.IsNotNull(ch); float hp = ch.Hp;
                for (int i = 0; i < 400; i++) Assert.IsFalse(d.Damage(c[0], c[1], c[2], HlTune.GunStruct, 0), "a minigun burst");
                Assert.IsFalse(d.Damage(c[0], c[1], c[2], HlTune.MortarStruct * 50f, 0), "a mortar");
                Assert.IsFalse(d.Damage(c[0], c[1], c[2], HlRoster.BossPlow * 50f, -1), "the boss's plow");
                d.Break(ch);   // the boss's slam breaks a chunk directly
                Assert.AreEqual(ChunkState.Standing, ch.State); Assert.AreEqual(hp, ch.Hp);
                Assert.AreEqual(0, d.Collapse(new List<Chunk> { ch }, 0, false), "a plain collapse");
                Assert.AreEqual(0, d.Collapse(new List<Chunk> { ch }, 0, true), "a Sabotage charge (GDD-D164's supports fall to it; a hall's shell does not)");
                Assert.AreEqual(ChunkState.Standing, ch.State);
            }
            for (int i = 0; i < 600; i++) d.Step(0.0166667f);
            foreach (var c in cells) Assert.AreEqual(ChunkState.Standing, At(r, c[0], c[1], c[2]).State, "after 10 s the shell still stands");
        }

        [Test]
        public void TheShell_NeverFalls_WhenTheWallsFoundationOrAnythingItRestsOnGoes()
        {
            var r = Build(true); var d = r.District;
            var roof = At(r, hx + 10, Ceil + 1, hz + 10); var wall = At(r, hx, 3, hz + 10); var col = At(r, hx + 40, 10, hz + 10);
            // shoot the ground under a wall cell chunk away: the ground itself cannot go; what the shell rests on being gone changes nothing
            foreach (var c in d.Chunks.ToArray()) if (c.Kind == ChunkKind.Block && c.State == ChunkState.Standing && !d.Shell.Contains(c.Id) && c.MinX >= hx && c.MaxX < hx + W && c.MinZ >= hz && c.MaxZ < hz + W) d.Break(c);
            for (int i = 0; i < 600; i++) d.Step(0.0166667f);
            Assert.AreEqual(ChunkState.Standing, roof.State); Assert.AreEqual(ChunkState.Standing, wall.State); Assert.AreEqual(ChunkState.Standing, col.State);
        }

        [Test]
        public void ADeck_BreaksAndFalls_WhenItsLegsGo_AndTheShellAroundItStays()
        {
            var r = Build(true); var d = r.District;
            var legs = At(r, hx + 9, 4, hz + 13); var deckEast = At(r, hx + 30, 9, hz + 14);
            Assert.AreEqual(ChunkState.Standing, deckEast.State);
            Assert.IsTrue(d.Damage(hx + 9, 4, hz + 13, 1e6f, 0), "the legs' chunk breaks (it is not shell)");
            Assert.AreEqual(ChunkState.Gone, legs.State);
            Assert.AreNotEqual(ChunkState.Standing, deckEast.State, "the deck's far end has nothing under it now and creaks");
            for (int i = 0; i < 600 && deckEast.State != ChunkState.Gone; i++) d.Step(0.0166667f);
            Assert.AreEqual(ChunkState.Gone, deckEast.State, "and falls");
            Assert.AreEqual(ChunkState.Standing, At(r, hx + 10, Ceil + 1, hz + 10).State, "the roof over it stands");
            Assert.AreEqual(ChunkState.Standing, At(r, hx, 3, hz + 10).State, "the wall stands");
        }

        // ---- gated: a map with no interior plays as today

        [Test]
        public void AMapWithNoInterior_HasNoShell_NoBar_AndTheDropRuleIsAnIdentity()
        {
            var r = Build(false);
            Assert.IsFalse(r.Level.Interiors.Any); Assert.AreEqual(0, r.District.Shell.Count);
            Assert.AreEqual(46f, r.CapDropY(hx + 8f, hz + 38f, 46f, 7f)); Assert.AreEqual(7.25f, r.UnderRoofFloor(hx + 8f, hz + 38f, 7.25f, 2f));
            Assert.IsFalse(r.OnHallRoof(hx + 8f, hz + 38f, 100f));
            var u = new Raid(4, 1, true, 4); Assert.IsFalse(u.Level.Interiors.Any); Assert.AreEqual(0, u.District.Shell.Count);
        }

    }
}
