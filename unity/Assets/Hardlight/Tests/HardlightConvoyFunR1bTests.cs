using System;
using System.Collections.Generic;
using System.Linq;
using Hardlight.Gen;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using static Hardlight.Tests.ConvoyFixtures;

namespace Hardlight.Tests
{
    // Convoy fun round 1b (GDD-D183, plan design/plans/2026-11-23-convoy-fun-rounds.md round 1b): no fork, checkpoint 2, the shorter act 3, the
    // furnace gate's covered bay, the walled dock with two gates and a crane deck, cover along the route, the dock gate picker and the perch rule,
    // the 1b clock, and GDD-D175's tests. Generated districts and scripted frames; one rule per test.
    public sealed class HardlightConvoyFunR1bTests
    {
        static DistrictProfile P => DistrictProfile.Foundry;
        static int[] Ctl(Raid r, int stop, int k = 0) => r.Level.Mission.Stops[stop].Controls[k];
        static void Follow(Raid d, float behind = 4f) { foreach (var m in d.Mechs) { if (m.Dead) continue; m.X = d.Truck.X - behind * d.Truck.Dx; m.Z = d.Truck.Z - behind * d.Truck.Dz; m.Y = d.FloorAt(m.X, m.Z, 3f, d.Truck.Y + 4f); } }
        static FoundryLevel gen4;
        static FoundryLevel Gen4 => gen4 ?? (gen4 = FoundryGen.Generate(4));
        static void Deck(Raid r, int i) { var d = Gen4.DeckSpot; var m = r.Mechs[i]; m.X = d[0] + 0.5f; m.Z = d[2] + 0.5f; m.Y = r.FloorAt(m.X, m.Z, 2f, r.Truck.Y + d[1] + 4f); m.Vx = m.Vz = m.Vy = 0; }
        static Raid AtDock(int players = 1) { var r = Stage(9, players); r.Truck.Armor = 1e6f; r.DevRace(10000f); return r; }

        // ---- the route

        [Test] public void TheStopList_MatchesThePlan()
        {
            var p = P;
            Assert.AreEqual(new[] { StopKind.Depot, StopKind.Capture, StopKind.CraneGate, StopKind.RailCrossing, StopKind.Checkpoint, StopKind.PlateStore, StopKind.Refuel, StopKind.SlagSpill, StopKind.QuayGate, StopKind.Dock }, p.StopKinds);
            Assert.AreEqual(10, (int)StopKind.Checkpoint, "appended, nothing renumbered");
            Assert.AreEqual("checkpoint 2", p.StopNames[4]);
            Assert.AreEqual(1, p.ControlAt[4].Length); CollectionAssert.AreEqual(new[] { 200, 150, 8 }, p.ControlAt[4][0]);
            CollectionAssert.AreEqual(new[] { 532, 184 }, p.TruckAt[9]); CollectionAssert.AreEqual(new[] { 532, 184 }, p.ConvoyRoute[p.ConvoyRoute.Length - 1]);
        }

        [Test] public void ActThree_Is600To660Metres_TheRouteInItsBand()
        {
            var m = Gen4.Mission;
            int act3 = m.Stops[9].Arc - m.Stops[4].Arc;
            TestContext.Out.WriteLine("act 3 (checkpoint 2 to the dock): " + act3 + " m; route " + m.ConvoyLen + " m");
            Assert.That(act3, Is.InRange(600, 660));
            Assert.That(m.ConvoyLen, Is.InRange(P.ConvoyLenLo, P.ConvoyLenHi));
        }

        [Test] public void NoFork_TheTruckAlwaysTakesBranchA_AndBsOldRingDoesNothing()
        {
            var r = Make(); Assert.AreEqual(1, r.Branch, "branch A from the start");
            r.DevConvoyTo(4, 2); Assert.AreEqual(1, r.Branch, "a dev jump's branch b is ignored");
            r.Enemies.Clear(); Put(r, 0, 184, 116);   // the old lane B ring
            var ev = Run(r, 25f, each: d => d.Enemies.Clear());
            Assert.AreEqual(4, r.CurStop, "standing at B's old ring clears nothing");
            Assert.AreEqual(0, ev.Count(e => e.Type == HlEv.ForkSplit || e.Type == HlEv.BranchLocked));
        }

        // ---- checkpoint 2

        [Test] public void CheckpointTwo_HoldingItsRingClearsIt_StartsActThree_LightsNoPickup()
        {
            var r = Stage(4); var c = Ctl(r, 4); Put(r, 0, c[0], c[2]);
            float need = r.Tune.ControlHold * r.Tune.SoloHoldScale; int ticks = 0;
            while (r.CurStop == 4 && ticks < 60 * 60) { Run(r, 1f / 60f, each: d => d.Enemies.Clear()); ticks++; }
            Assert.AreEqual(need, ticks / 60f, 0.1f, "ControlHold x the solo hold scale");
            Assert.AreEqual(3, r.Act); Assert.AreEqual(1, r.Branch); Assert.AreEqual(RaidState.Playing, r.State, "GDD-D182: no pickup, no way out but the delivery");
        }

        [Test] public void CheckpointTwo_AnEnemyInTheRingFreezesIt()
        {
            var r = Stage(4); var c = Ctl(r, 4); Put(r, 0, c[0], c[2]);
            Run(r, 5f, each: d => d.Enemies.Clear()); float t = r.StopT;
            var e = Dummy(r, c[0] + 3f, c[2]);
            Run(r, 5f, each: d => { d.Enemies.RemoveAll(x => x != e); e.Alive = true; });
            Assert.AreEqual(t, r.StopT, 0.05f, "contested: no progress"); Assert.AreEqual(4, r.CurStop);
        }

        [Test] public void CheckpointTwo_HasAHeavyGarrison_WithABulwarkFromAlertTwo()
        {
            foreach (int n in new[] { 1, 2 })   // GDD-D190: Bulwarks off, so none on the checkpoint
            {
                var r = Make(n); int g = r.StopGarrisonOf(4);
                Assert.IsFalse(r.Enemies.Any(e => e.Site == g && e.Kind == EnemyKind.Bulwark), n + " pilots: no Bulwark while D190 has them off");
            }
            RaidFixtures.WithBulwarks(() => {
            foreach (int n in new[] { 1, 2 })
            {
                var r = Make(n); int g = r.StopGarrisonOf(4);
                Assert.GreaterOrEqual(g, 0, n + " pilots: a garrison");
                var guards = r.Enemies.Where(e => e.Site == g).ToList();
                TestContext.Out.WriteLine(n + " pilots: checkpoint 2 guards " + guards.Count);
                Assert.IsTrue(guards.Any(e => e.Kind == EnemyKind.Bulwark), "a Bulwark at alert 2");
                Assert.Greater(guards.Count, r.Enemies.Count(e => e.Site == r.StopGarrisonOf(1)), "heavier than the weigh-gate's");
            }
            });
        }

        // ---- the furnace gate's covered bay

        [Test] public void TheFurnaceConsoleIs30MetresOff_TheLaneUnderTheRoofIsClear_TheHookOpen()
        {
            var f = Gen4; var g = f.Level.Grid; var p = P; var t = p.TruckAt[2]; var c = p.ControlAt[2][0];
            Assert.That(Math.Sqrt(Sq(c[0] - t[0]) + Sq(c[1] - t[1])), Is.InRange(29.0, 31.0), "the console about 30 m from the truck");
            for (int x = t[0] - p.BayLen / 2; x < t[0] + p.BayLen / 2; x++)
                for (int z = t[1] - p.ConvoyLaneW / 2; z < t[1] + p.ConvoyLaneW / 2; z++)
                {
                    for (int y = 1; y <= p.LaneClearH; y++) Assert.AreEqual(0, g.Get(x, y, z), $"lane under the roof at {x},{y},{z}");
                    Assert.AreNotEqual(0, g.Get(x, p.Headroom + 1, z), $"the roof over {x},{z}");
                }
            var drop = p.CraneDrop;
            for (int z = drop.Z0; z < drop.Z1; z++) for (int x = drop.X0; x < drop.X1; x++) Assert.IsFalse(ConvoyLevel.Covers(f, x, z), $"the crane drop {x},{z} stays open to the sky");
        }

        [Test] public void ADroneOverTheBayRoof_HasNoLineToTheTruck()
        {
            var r = Stage(2); var t = r.Truck;
            Assert.IsFalse(r.Los(t.X, P.Headroom + 13f, t.Z, t.X, t.Y + 2f, t.Z), "10 m over the roof");
            Assert.IsTrue(r.Los(t.X + 40f, t.Y + 4f, t.Z, t.X + 5f, t.Y + 2f, t.Z), "down the lane from the open end");
        }

        // ---- the walled dock

        [Test] public void TheDock_HasTwoGatesOnTheRoute_AndWallsElsewhere()
        {
            var f = Gen4; var g = f.Level.Grid; var p = P; var d = p.Dock;
            Assert.AreEqual(2, f.DockGates.Length);
            foreach (var gate in f.DockGates)
            {
                Assert.AreEqual(p.DockGateW, gate.D);
                for (int z = gate.Z0; z < gate.Z1; z++) for (int x = gate.X0; x < gate.X1; x++) for (int y = 1; y <= p.DockWallH + 1; y++) Assert.AreEqual(0, g.Get(x, y, z), $"gate open at {x},{y},{z}");
            }
            Assert.AreNotEqual(0, g.Get(d.CX, 3, d.Z0)); Assert.AreNotEqual(0, g.Get(d.CX, 3, d.Z1 - 1));
            Assert.AreNotEqual(0, g.Get(d.X0, 3, d.Z0 + 3)); Assert.AreNotEqual(0, g.Get(d.X1 - 1, 3, d.Z1 - 3));
            Assert.AreEqual(0, g.Get(d.X0, p.DockWallH + 2, d.Z0 + 3), "6 m walls");
        }

        [Test] public void TheCraneDeck_HasANavNodeOnItWithALineToBothGates()
        {
            var r = AtDock(); var ds = Gen4.DeckSpot;
            int n = r.Nav.NodeAt(ds[0], r.Truck.Y + ds[1], ds[2]);
            Assert.GreaterOrEqual(n, 0); Assert.AreEqual(r.Truck.Y + ds[1], r.Nav.NY[n], 1.5f, "a node on the deck top");
            foreach (var gate in Gen4.DockGates)
            {
                float ex = gate.CX < ds[0] ? ds[0] - P.DeckHalfX + 1f : ds[0] + P.DeckHalfX - 1f;   // a pilot at the deck's edge on that side
                Assert.IsTrue(r.Los(ex, r.Truck.Y + ds[1] + 4f, ds[2], gate.CX + 0.5f, r.Truck.Y + 2f, gate.CZ), "a line to the gate at " + gate);
            }
        }

        [Test] public void TheLastLoad_ComesThroughTheGates_InTurn_NeverInside()
        {
            var r = AtDock(); r.DockFill = 0.59f; var d = P.Dock; var xs = new List<float>();
            Run(r, 70f, each: q =>
            {
                Follow(q); q.Truck.Armor = 1e6f; if (q.LastLoadOn) q.DockFill = 0.7f;
                foreach (var e in q.Events) if (e.Type == HlEv.EnemySpawn) xs.Add(e.X);
                q.Enemies.Clear();
            });
            Assert.IsTrue(r.LastLoadOn); Assert.GreaterOrEqual(r.LastDrops, 2);
            Assert.IsNotEmpty(xs);
            foreach (float x in xs) Assert.IsTrue(x < d.X0 || x >= d.X1, "a last-load body landed inside the walls at x " + x);
            Assert.IsTrue(xs.Any(x => x < d.X0) && xs.Any(x => x >= d.X1), "both gates");
        }

        [Test] public void TheDockPicker_FallsBackToItsSpot_SoTheLockAndEliteAlwaysArm()
        {
            var r = AtDock(); var d = P.Dock;
            var fb = P.DockGateSpawn[0]; int keep = r.Nav.NodeAt(fb[0], r.Truck.Y, fb[1]);
            for (int n = 0; n < r.Nav.Count; n++)   // every node beyond the west gate but the fallback's is gone
                if (n != keep && r.Nav.NX[n] < d.X0 && r.Nav.NX[n] > d.X0 - 70f && Math.Abs(r.Nav.NZ[n] - r.Truck.Z) <= 10f) r.Nav.Alive[n] = false;
            r.DockFill = 0.59f;
            var ev = Run(r, 2f, each: q => { Follow(q); q.Truck.Armor = 1e6f; });
            Assert.IsTrue(r.LastLoadOn, "the surge landed");
            Assert.IsTrue(r.Enemies.Any(e => e.Alive && e.Elite), "the Elite armed the lock");
            Assert.IsTrue(ev.Any(e => e.Type == HlEv.EnemySpawn && e.X < d.X0), "at the west gate");
        }

        [Test] public void TheElite_LandsInALineFromAGate()
        {
            var r = AtDock(); r.DockFill = 0.59f; Enemy el = null;
            Run(r, 1f, each: q => { Follow(q); q.Truck.Armor = 1e6f; });
            el = r.Enemies.First(e => e.Alive && e.Elite);
            for (int k = 0; k < 600 && el.Dropping; k++) Run(r, 1f / 60f, each: q => { Follow(q); q.Truck.Armor = 1e6f; el.Cd = 99; el.Stag = 1e6f; });   // it drops in from 45 m
            var gate = Gen4.DockGates[0];
            Assert.IsTrue(r.Los(el.X, el.Y + 3f, el.Z, gate.CX + 1f, r.Truck.Y + 3f, gate.CZ), "the Elite in a line from the west gate");
            Assert.AreEqual(r.Truck.Y, el.Y, 3.5f, "on the street, not a roof");
        }

        // ---- the perch

        [Test] public void APilotOnTheCraneDeck_HoldsFillsTheUnloadAndIsPaid()
        {
            var r = AtDock(); Deck(r, 0); var m = r.Mechs[0];
            Assert.IsTrue(r.OnDeck(m)); Assert.IsTrue(r.Holds(m), "holds overtime");
            Run(r, 5f, each: q => { Deck(q, 0); q.Enemies.Clear(); });
            Assert.Greater(r.DockFill, 0.05f, "the unload fills with only the deck pilot");
            int s0 = m.Scrap; r.DockFill = 0.999f; r.LastLoadOn = true;
            Run(r, 0.5f, each: q => { Deck(q, 0); q.Enemies.Clear(); });
            Assert.IsTrue(r.Delivered); Assert.Greater(m.Scrap, s0, "paid at DELIVERED");
        }

        [Test] public void AtTheDock_ADroneHuntsTheDeckPilot_AWalkerStillTheTruck()
        {
            var r = AtDock(); Deck(r, 0); r.Enemies.Clear();
            var drone = Dummy(r, r.Truck.X - 6f, r.Truck.Z);
            var walker = r.SpawnAt(EnemyKind.Walker, false, r.Truck.X - 6f, r.Truck.Z + 1f);   // the truck nearer than the deck pilot (Deck stands 0.5 m east of its centre)
            Assert.AreSame(r.Mechs[0], r.huntTarget(drone), "EX-3: the perch is not a free gun");
            Assert.AreSame(r.TruckMech, r.huntTarget(walker), "a walker keeps the truck rule");
        }

        // ---- cover

        [Test] public void Cover_InnerFace8Outer9_Gaps60To80_TwoAtTheBayMouthAndTwoInCheckpointTwo()
        {
            var f = Gen4; var p = P; var route = f.Cover.Where(c => !c.Plaza).OrderBy(c => c.RouteM).ToList();
            Assert.GreaterOrEqual(route.Count, 8, "cover along the route");
            for (int i = 1; i < route.Count; i++)
            {
                int gap = route[i].RouteM - route[i - 1].RouteM;
                Assert.GreaterOrEqual(gap, p.CoverLo, "gap " + i);
                if (!route[i].AfterSkip) Assert.LessOrEqual(gap, p.CoverHi, "gap " + i);
            }
            foreach (var c in f.Cover)
            {
                var a = c.Area; double best = double.MaxValue, outer = 0; bool alongX = a.W > a.D;
                foreach (var s in Samples(p.ConvoyRoute))
                {
                    if (alongX ? s[0] < a.X0 || s[0] >= a.X1 : s[1] < a.Z0 || s[1] >= a.Z1) continue;   // beside the block, across the lane
                    double din = alongX ? Math.Max(a.Z0 - s[1], s[1] - a.Z1) : Math.Max(a.X0 - s[0], s[0] - a.X1);
                    if (din >= 0 && din < best) { best = din; outer = alongX ? Math.Max(a.Z1 - s[1], s[1] - a.Z0) : Math.Max(a.X1 - s[0], s[0] - a.X0); }
                }
                Assert.That(best, Is.InRange(8.0, 9.0), "inner face of " + a);
                Assert.LessOrEqual(outer, 10.5, "outer face of " + a);
            }
            var bayMouth = p.StopPlaza[2].Grow(12); var cp2 = p.StopPlaza[4];
            Assert.AreEqual(2, f.Cover.Count(c => c.Plaza && bayMouth.Overlaps(c.Area) && !cp2.Overlaps(c.Area)), "two at the furnace bay's mouth");
            Assert.AreEqual(2, f.Cover.Count(c => c.Plaza && cp2.Overlaps(c.Area)), "two in checkpoint 2's plaza");
            foreach (var c in f.Cover)
                for (int s = 1; s < 5; s++)
                    foreach (var ctl in p.ControlAt.SelectMany(x => x))
                    {
                        if (ctl[2] > 0) Assert.IsFalse(c.Area.Grow(ctl[2]).Contains(ctl[0], ctl[1]), $"{c.Area} on a ring at {ctl[0]},{ctl[1]}");
                    }
            var t2 = p.TruckAt[2]; var con = p.ControlAt[2][0];
            for (int k = 0; k <= 20; k++)
            {
                int x = t2[0] + (con[0] - t2[0]) * k / 20, z = t2[1] + (con[1] - t2[1]) * k / 20;
                Assert.IsFalse(f.Cover.Any(c => c.Area.Grow(2).Contains(x, z)), $"the console path at {x},{z}");
            }
        }

        [Test] public void APilotBehindCover_IsInsideTheRingAndHolds()
        {
            var r = Stage(1); r.Enemies.Clear(); r.Garrisons.Clear();
            var c = Gen4.Cover.Where(x => !x.Plaza).OrderBy(x => x.RouteM).First();
            var a = c.Area; int[] best = null; double bd = double.MaxValue;
            foreach (var s in Samples(P.ConvoyRoute)) { double d = Math.Abs(s[0] - (a.X0 + a.X1) / 2.0) + Math.Abs(s[1] - (a.Z0 + a.Z1) / 2.0); if (d < bd) { bd = d; best = s; } }
            float tx = best[0], tz = best[1]; r.Truck.X = tx; r.Truck.Z = tz;   // the truck on the centreline beside the block
            bool alongX = a.W > a.D; float off = 1f + HlTune.MechRadius;
            float mx = alongX ? a.CX : (a.X0 > tx ? a.X1 + off : a.X0 - off), mz = alongX ? (a.Z0 > tz ? a.Z1 + off : a.Z0 - off) : a.CZ;
            var m = r.Mechs[0]; m.X = mx; m.Z = mz; m.Y = r.Truck.Y;
            Assert.IsTrue(r.Holds(r.Mechs[0]), $"behind the block at {mx},{mz}, truck {tx},{tz}");
        }

        [Test] public void ConvoyLevelParts_BuildsOnlyTheChosenParts()
        {
            var keep = DistrictProfile.ConvoyLevelPartsDefault;
            try
            {
                foreach (int parts in new[] { 0, 1, 2, 4, 7 })
                {
                    DistrictProfile.ConvoyLevelPartsDefault = parts; var f = FoundryGen.Generate(4);
                    foreach (int bit in new[] { 1, 2, 4 })
                        Assert.AreEqual((parts & bit) != 0, f.ConvoyBoxes.Any(b => b[6] == bit), $"parts {parts}, bit {bit}");
                    Assert.AreEqual((parts & 2) != 0, f.DeckSpot != null);
                }
            }
            finally { DistrictProfile.ConvoyLevelPartsDefault = keep; }
        }

        // ---- the clock

        [Test] public void TheClock_Defaults()
        {
            var t = MissionTune.Default;
            Assert.AreEqual((90f, 90f, 60f, 50f, 150f, 300f, 180f), (t.RaceStopAdd, t.RaceStopAddSolo, t.RaceMarkAddSolo, t.RaceMarkAdd, t.RaceDockAdd, t.RaceCap, t.RaceStart));
            Assert.GreaterOrEqual(Hardlight.Netplay.HlBuild.Protocol, 46);   // 46 or later (55: GDD-D158)
        }

        [Test] public void SameSeed_SameHash_SoloAndDuo()
        {
            foreach (int n in new[] { 1, 2 })
            {
                var a = Make(n); var b = Make(n); LeaveDepot(a); LeaveDepot(b);
                for (int s = 0; s < 10; s++) { Run(a, 1f, each: d => Follow(d)); Run(b, 1f, each: d => Follow(d)); Assert.AreEqual(a.StateHash(), b.StateHash(), n + " pilots, second " + s); }
            }
        }


        // ---- review fixes (2026-11-23)

        [Test] public void CheckpointTwosSniper_HasALineOntoTheRing()
        {
            var r = Make(); r.DevConvoyTo(4); r.Events.Clear(); var c = Ctl(r, 4);   // not Stage: it clears the sniper
            var sn = r.Enemies.FirstOrDefault(e => e.Alive && e.Kind == EnemyKind.Sniper);
            Assert.IsNotNull(sn, "checkpoint 2 keeps the fork's sniper");
            for (int k = 0; k < 600 && sn.Dropping; k++) Run(r, 1f / 60f, each: d => { foreach (var e in d.Enemies) { e.Cd = 99; e.Stag = 1e6f; } });
            float gy = r.FloorAt(c[0] + 0.5f, c[2] + 0.5f, 3f, r.Truck.Y + 4f);
            Assert.IsTrue(r.Los(sn.X, sn.Y + sn.H * 0.8f, sn.Z, c[0] + 0.5f, gy + 3f, c[2] + 0.5f), $"the sniper at {sn.X},{sn.Y},{sn.Z} sees the ring");
        }

        [Test] public void TheLastLoad_WalksToTheTruckThroughAGate()
        {
            var r = AtDock(); var d = P.Dock; r.DockFill = 0.59f; var spots = new List<int>();
            Run(r, 50f, each: q =>
            {
                Follow(q); q.Truck.Armor = 1e6f; if (q.LastLoadOn) q.DockFill = 0.7f;
                foreach (var e in q.Events) if (e.Type == HlEv.EnemySpawn && (e.X < d.X0 || e.X >= d.X1)) spots.Add(q.Nav.NodeAt(e.X, q.Truck.Y, e.Z));
                q.Enemies.Clear();
            });
            Assert.IsNotEmpty(spots);
            foreach (int n in spots.Where(n => n >= 0).Distinct())
            {
                float m = r.Nav.PathMetres(r.Flow, n);
                Assert.Less(m, float.MaxValue, $"the spawn node at {r.Nav.NX[n]},{r.Nav.NZ[n]} reaches the truck");
                Assert.GreaterOrEqual(m, Math.Abs(r.Nav.NX[n] - r.Truck.X) - 4f, "by the street through the gate, not over a wall");
            }
            // the walls hold: no walking node stands on a wall cell at street height (a walker must use a gate)
            for (int x = d.X0; x < d.X1; x++)
                foreach (int z in new[] { d.Z0, d.Z1 - 1 })
                {
                    int n = r.Nav.NodeAt(x, r.Truck.Y, z);
                    if (n >= 0 && r.Nav.NX[n] == x && r.Nav.NZ[n] == z) Assert.Greater(Math.Abs(r.Nav.NY[n] - r.Truck.Y), 3f, $"a street node on the wall at {x},{z}");
                }
        }

        [Test] public void ThePerchRule_ReachesOnly60Metres()
        {
            var r = AtDock(); Deck(r, 0); r.Enemies.Clear(); var deck = r.Mechs[0];
            var near = Dummy(r, deck.X - 40f, deck.Z); var far = Dummy(r, deck.X - 75f, deck.Z);
            Assert.AreSame(deck, r.huntTarget(near), "a drone 40 m off takes the deck pilot");
            Assert.AreNotSame(deck, r.PerchMech(far.X, far.Z), "75 m off: no perch pull");
            Assert.IsNull(r.PerchMech(far.X, far.Z)); Assert.AreSame(deck, r.PerchMech(near.X, near.Z));
        }

        [Test] public void AnAwayPartner_StandsStill()   // review #3; its bail share half is retired with the bail (GDD-D182)
        {
            var r = Stage(1, 2); r.Enemies.Clear(); Put(r, 1, r.Truck.X, r.Truck.Z + ConvoyTruck.HalfW + HlTune.MechRadius + 3f);   // beside the truck, clear of its box (protocol 54); -6 m along it was inside the box and got pushed out
            var b = r.Mechs[1]; float bx = b.X, bz = b.Z;
            for (int t = 0; t < 120; t++)
            {
                var a0 = RaidFixtures.Idle(r.Mechs[0]).WithPartners(PilotInput.AwayBit(1));
                var a1 = RaidFixtures.Idle(b, PilotInput.Fire, 1f, 0f);   // the dropped slot's input tries to move and fire
                r.Step(new[] { a0, a1 }); r.Events.Clear(); r.Enemies.Clear();
            }
            Assert.IsTrue(r.IsAway(1));
            Assert.AreEqual(bx, b.X, 0.3f, "the Away mech stands still (one tick before the bit is read)"); Assert.AreEqual(bz, b.Z, 0.3f);
            Assert.IsFalse(b.Firing, "and fires nothing");
        }

        // ---- GDD-D175: a delivered truck is safe

        [Test] public void D175_SixtySecondsOfFireAfterTheDelivery_LeaveTheTruckWhole()
        {
            var r = AtDock(); r.DockFill = 0.999f; r.LastLoadOn = true; r.Truck.Armor = r.Truck.MaxArmor;
            Run(r, 0.5f, each: q => { Follow(q); q.Enemies.Clear(); });
            Assert.IsTrue(r.Delivered); float a = r.Truck.Armor;
            Put(r, 0, r.Truck.X - 30f, r.Truck.Z); r.Mechs[0].Armor = r.Mechs[0].MaxArmor = 1e9f;
            for (int i = 0; i < 4; i++) r.SpawnAt(EnemyKind.Drone, false, r.Truck.X + 4f + i, r.Truck.Z + 2f);
            r.SpawnAt(EnemyKind.Walker, false, r.Truck.X + 5f, r.Truck.Z - 2f);
            bool hunted = false;
            Run(r, 60f, each: q => { foreach (var e in q.Enemies) if (e.Alive && q.huntTarget(e) == q.TruckMech) hunted = true; q.Truck.X = q.Truck.X; });
            Assert.AreEqual(a, r.Truck.Armor, "no damage after DELIVERED"); Assert.IsTrue(r.Truck.Alive);
            Assert.IsFalse(hunted, "no enemy hunts a delivered truck");
        }

        [Test] public void D175_AWipeAfterTheDelivery_StillLoses()
        {
            var r = AtDock(); r.DockFill = 0.999f; r.LastLoadOn = true;
            Run(r, 0.5f, each: q => { Follow(q); q.Enemies.Clear(); });
            Assert.IsTrue(r.Delivered);
            r.hitMech(r.Mechs[0], 1e12f, 0, r.Mechs[0].X, r.Mechs[0].Y, r.Mechs[0].Z);
            Run(r, 0.5f);
            Assert.AreEqual(RaidState.Lost, r.State);
        }

        static double Sq(double v) => v * v;
        static List<int[]> Samples(int[][] q)
        {
            var o = new List<int[]>();
            for (int i = 0; i + 1 < q.Length; i++)
            {
                int dx = q[i + 1][0] - q[i][0], dz = q[i + 1][1] - q[i][1], n = Math.Max(Math.Abs(dx), Math.Abs(dz));
                for (int k = 0; k <= n; k++) o.Add(new[] { q[i][0] + dx * k / n, q[i][1] + dz * k / n });
            }
            return o;
        }
    }
}
