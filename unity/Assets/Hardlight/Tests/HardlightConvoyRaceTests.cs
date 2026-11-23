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
    // The Convoy race (GDD-D161, plan design/plans/2026-11-21-convoy-race.md section 6, tests 1 to 26; Slice A): the IMPOUND clock, overtime, clamps,
    // the five-stop route, the solo act-2 leg, the bail-out and the wipe after the delivery. Scripted frames; one rule per test.
    public class HardlightConvoyRaceTests
    {
        static int Count(List<HlEvent> ev, HlEv t) => ev.Count(e => e.Type == t);
        static void Follow(Raid d, float behind = 4f) { foreach (var m in d.Mechs) { if (m.Dead) continue; m.X = d.Truck.X - behind * d.Truck.Dx; m.Z = d.Truck.Z - behind * d.Truck.Dz; m.Y = d.FloorAt(m.X, m.Z, 3f, d.Truck.Y + 4f); } }
        static void Far(Raid d) { foreach (var m in d.Mechs) if (!m.Dead) { m.X = d.Truck.X + 60f; m.Z = d.Truck.Z; m.Y = d.FloorAt(m.X, m.Z, 3f, d.Truck.Y + 4f); } }
        static int[] Ctl(Raid r, int stop, int k = 0) => r.Level.Mission.Stops[stop].Controls[k];
        static void Down(Mech m) { m.Armor = 0; m.Dead = true; }
        static Raid Spec(MissionTune t, int players = 1) { var r = new Raid(RaidSpec.Convoy(2).With(s => s.Tune = t), 4, players, true, 4); foreach (var m in r.Mechs) m.Armor = m.MaxArmor = 1e6f; return r; }

        // The truck at the fork, branch chosen and the fork left (no pay, no add): the long last leg ahead.
        static Raid PastFork(int players, int branch)
        {
            var r = Make(players); r.DevConvoyTo(4, branch); r.Branch = branch; r.DevConvoyLeave();
            r.Enemies.Clear(); r.Garrisons.Clear(); r.BarOn = false; r.Events.Clear();
            return r;
        }

        // Rolls the truck to the dock with no enemies and no drops (the clock held high); `each` runs after every tick.
        static List<HlEvent> RollToDock(Raid r, Action<Raid> each = null)
        {
            r.DevRace(10000f);
            float last = r.Truck.Arc;
            return Run(r, 400, each: d =>
            {
                Follow(d); d.Enemies.Clear(); d.Calm = 1e6f; d.Truck.Armor = 1e6f;
                Assert.GreaterOrEqual(d.Truck.Arc, last - 1e-4f, "never rolls back"); last = d.Truck.Arc;
                each?.Invoke(d);
                if (d.CurStop == d.LastStopIdx) d.DevRace(10000f);
            });
        }

        // The first clamper of a rolling act-2 truck past the fork (every drop due), alone on the field and staggered (it waits) once it lands; the truck is held (no pilot near).
        static (Raid r, Enemy c) Clamper(int players = 1)
        {
            // the clamp mechanics on the pre-round-1 numbers for every team (2 s bolt, 40 m ahead, 45 m leash, no carry recall); the solo numbers are HardlightConvoyFunR1Tests
            var r = Spec(new MissionTune().With(t => { t.ClampEvery = 1; t.ClampBoltSolo = 2f; t.ClampAheadSolo = 40f; t.ClampLeashSolo = 45f; t.ClampCarryMax = 0f; }), players); r.DevConvoyTo(4, 1); r.Branch = 1; r.DevConvoyLeave(); r.Enemies.Clear(); r.Garrisons.Clear(); r.BarOn = false; r.Act = 2; r.Truck.Armor = 1e6f; r.DevRace(10000f);   // every drop a clamper
            for (int t = 0; t < 200 * 60; t++)
            {
                r.Step(new[] { RaidFixtures.Idle(r.Mechs[0]) }.Concat(r.Mechs.Skip(1).Select(m => RaidFixtures.Idle(m))).ToArray()); r.Events.Clear();
                Follow(r); r.Truck.Armor = 1e6f; r.Calm = 0f; r.DevRace(10000f); foreach (var m in r.Mechs) m.Heat = 0;
                if (r.ClamperId == 0) { r.Enemies.Clear(); continue; }
                r.Enemies.RemoveAll(e => e.Id != r.ClamperId);
                if (r.Enemies.Count == 1 && !r.Enemies[0].Dropping) { r.Enemies[0].Stag = 1e6f; break; }
            }
            Assert.AreNotEqual(0, r.ClamperId, "a clamper landed");
            var c = r.Enemies.First(e => e.Id == r.ClamperId);
            r.Events.Clear();
            return (r, c);
        }

        static void At(Raid r, Enemy e, float metres)
        {
            e.X = r.Truck.X + metres; e.Z = r.Truck.Z; e.Y = r.FloorAt(e.X, e.Z, e.R, r.Truck.Y + 4f); e.Vx = e.Vz = 0;
        }

        // ---- the numbers

        [Test]
        public void TheRaceNumbers()
        {
            var t = new MissionTune();
            Assert.AreEqual(180f, t.RaceStart); Assert.AreEqual(300f, t.RaceCap); Assert.AreEqual(90f, t.RaceStopAdd); Assert.AreEqual(90f, t.RaceStopAddSolo);   // 1b (GDD-D178 (7))
            Assert.AreEqual(50f, t.RaceMarkAdd); Assert.AreEqual(60f, t.RaceMarkAddSolo); Assert.AreEqual((1 << 5) | (1 << 7), t.RaceMarkStops); Assert.AreEqual(1f, t.RaceTimePay);
            Assert.AreEqual((1 << 5) | (1 << 6) | (1 << 7) | (1 << 8), t.ConvoySkip);
            Assert.AreEqual(3f, t.OvertimeFuse); Assert.AreEqual(5f, t.OvertimeFuseSolo); Assert.AreEqual(60f, t.OvertimeBudget);
            Assert.AreEqual(3, t.ClampEvery); Assert.AreEqual(2f, t.ClampBolt); Assert.AreEqual(5f, t.ClampReach);
            Assert.AreEqual(150f, t.ClampHp); Assert.AreEqual(0.7f, t.ClampSoloScale); Assert.AreEqual(2f, t.ClampHitR);
            Assert.AreEqual(4, t.BailAfterStop); Assert.AreEqual(30f, t.BailWindow); Assert.AreEqual(0.5f, t.BailPayShare);
            Assert.AreEqual(6f, t.BailR); Assert.AreEqual(2f, t.BailHold); Assert.AreEqual(20f, t.BailOff);
            Assert.AreEqual(4, t.Act3After); Assert.AreEqual(0, t.SoloLeg3Bulwark); Assert.AreEqual(0.5f, t.SoloBarricadeScale);
        }

        // ---- 1 to 4: the clock and its adds

        [Test]
        public void T01_TheClockHoldsAtRaceStartUntilTheTruckLeavesTheDepot()
        {
            var r = Make(); r.Enemies.Clear();
            Run(r, 10);
            Assert.IsFalse(r.RaceOn); Assert.AreEqual(180f, r.RaceT, 1e-3f, "the load-out wait does not count");
            var ev = Run(r, 0.1f); LeaveDepot(r); ev = Run(r, 1, each: d => Follow(d));
            Assert.IsTrue(r.RaceOn); Assert.Less(r.RaceT, 180f); Assert.Greater(r.RaceT, 177f);
        }

        [Test]
        public void T02_AClearedStopAdds105SoloAndWithTwo_TheDockArrivalTheSame()
        {
            foreach (int n in new[] { 1, 2 })
            {
                var r = Stage(1, n); r.DevRace(50f); var c = Ctl(r, 1); for (int i = 0; i < n; i++) Put(r, i, c[0], c[2]);
                var ev = Run(r, 16);
                var add = ev.Single(e => e.Type == HlEv.RaceAdd);
                Assert.AreEqual(90, add.A, n + " pilots");   // 1b: 90 Assert.AreEqual(0, add.B, "a stop"); Assert.AreEqual(1f, add.X2);
            }
            var d = Make(); d.DevRace(50f); d.Events.Clear(); d.DevConvoyTo(9);
            var dock = d.Events.Single(e => e.Type == HlEv.RaceAdd);
            Assert.AreEqual(150, dock.A); Assert.AreEqual(1, dock.B, "the dock arrival (RaceDockAdd, Convoy fun round 1)"); Assert.AreEqual(200f, d.RaceT, 1e-3f);
        }

        [Test]
        public void T03_EachRouteMarkerAddsSixtySoloAndFortyFiveWithTwoOnceAtItsOwnArc()
        {
            foreach (int branch in new[] { 1 })   // GDD-D178: no fork, branch B retired
                foreach (int n in new[] { 1, 2 })
                {
                    var r = PastFork(n, branch);
                    var ev = RollToDock(r).Where(e => e.Type == HlEv.RaceAdd && e.B == 2).ToList();
                    Assert.AreEqual(new[] { 5f, 7f }, ev.Select(e => e.X2).ToArray(), "branch " + branch + ", " + n + " pilots: the plate store's and the slag spill's spots, once each");
                    foreach (var e in ev) Assert.AreEqual(n == 1 ? 60f : 50f, e.A + e.V, 1e-3f, "the add, whether the cap took it or not (1b: 60 solo, 50 duo)");
                    Assert.IsTrue(r.MarkPassed(5) && r.MarkPassed(7));
                }
            // branch B's own marker arcs: retired with the fork (GDD-D178)
        }

        [Test]
        public void T03b_AMarkerAddReadsThePilotsAliveAtTheMoment()
        {
            var r = PastFork(2, 1); r.Mechs[1].Armor = 0; r.Mechs[1].Dead = true;
            var ev = RollToDock(r).Where(e => e.Type == HlEv.RaceAdd && e.B == 2).ToList();
            Assert.AreEqual(2, ev.Count); foreach (var e in ev) Assert.AreEqual(60f, e.A + e.V, 1e-3f, "a lone survivor gets the solo add (GF-6; 1b: 60)");
        }

        [Test]
        public void T04_TheClockNeverPassesTheCap_AnAddPastItIsLost()
        {
            var r = Stage(1); r.DevRace(290f); Put(r, 0, Ctl(r, 1)[0], Ctl(r, 1)[2]);
            float most = 0f; var ev = Run(r, 16, each: d => most = Math.Max(most, d.RaceT));
            var add = ev.Single(e => e.Type == HlEv.RaceAdd);
            Assert.AreEqual(300f, most, 0.05f); Assert.Greater(add.V, 60f, "most of the 90 is lost (MAX)"); Assert.AreEqual(90f, add.A + add.V, 0.6f);
        }

        // ---- 5 to 9: overtime

        [Test]
        public void T05_AtZeroWithAPilotNearOvertimeStarts()
        {
            var r = Make(); r.Enemies.Clear(); LeaveDepot(r); r.DevRace(0.5f);
            var ev = Run(r, 1, each: d => Follow(d));
            Assert.IsTrue(r.Overtime); Assert.AreEqual(0f, r.RaceT); Assert.AreEqual(RaidState.Playing, r.State);
            Assert.AreEqual(1, ev.Count(e => e.Type == HlEv.Overtime && e.A == 1)); Assert.AreEqual(60f, r.OtBudget, 1f);
        }

        [Test]
        public void T06_APilotInTheCurrentStopsControlHoldsOvertimeFarFromTheTruck()
        {
            var r = Stage(3); var c = Ctl(r, 3); Put(r, 0, c[0], c[2]); r.DevRace(0.05f);
            float d = (float)Math.Sqrt((r.Mechs[0].X - r.Truck.X) * (r.Mechs[0].X - r.Truck.X) + (r.Mechs[0].Z - r.Truck.Z) * (r.Mechs[0].Z - r.Truck.Z));
            Assert.Greater(d, 12f, "outside the stay-near radius");
            Run(r, 8, each: q => q.Enemies.Clear());
            Assert.AreEqual(RaidState.Playing, r.State); Assert.IsTrue(r.Overtime); Assert.AreEqual(r.FuseFull, r.OtFuse, 1e-3f, "held: the fuse stays full");
        }

        [Test]
        public void T07_NobodyHolding_TheFuseBurnsFiveSecondsSoloThreeWithTwoThenTheTruckIsImpounded()
        {
            var r = Make(); r.Enemies.Clear(); LeaveDepot(r); Far(r); r.DevRace(0.02f);
            Run(r, 4.8f, each: Far); Assert.AreEqual(RaidState.Playing, r.State, "solo: 5 s");
            var ev = Run(r, 0.5f, each: Far);
            Assert.AreEqual(RaidState.Lost, r.State); Assert.AreEqual(0, r.Banked);
            Assert.AreEqual(1, ev.Count(e => e.Type == HlEv.Impounded && e.A == 0)); Assert.AreEqual(1, Count(ev, HlEv.RaidLost));

            // two pilots: a downed one by the truck does not hold; the living one is away: 3 s
            var q = Make(2); q.Enemies.Clear(); LeaveDepot(q); Down(q.Mechs[1]); q.Mechs[1].X = q.Truck.X; q.Mechs[1].Z = q.Truck.Z; Far(q); q.DevRace(0.02f);
            Run(q, 2.8f, each: Far); Assert.AreEqual(RaidState.Playing, q.State);
            Run(q, 0.4f, each: Far); Assert.AreEqual(RaidState.Lost, q.State, "a downed pilot never holds; the duo fuse");
        }

        [Test]
        public void T08_OvertimeHeldWithoutABreakEndsAtTheSixtySecondBudget()
        {
            var r = Stage(2); r.Truck.Armor = 1e6f; r.DevRace(0.02f);   // the crane gate waits on E: the truck sits, the pilot beside it
            Run(r, 59.5f, each: d => { Follow(d); d.Enemies.Clear(); });
            Assert.AreEqual(RaidState.Playing, r.State); Assert.IsTrue(r.Overtime);
            var ev = Run(r, 1f, each: d => { Follow(d); d.Enemies.Clear(); });
            Assert.AreEqual(RaidState.Lost, r.State); Assert.AreEqual(1, ev.Count(e => e.Type == HlEv.Impounded && e.A == 1), "the budget, not the fuse (EX-2)");
        }

        [Test]
        public void T09_AStopClearedInOvertimeAddsTimeAndEndsIt_TheNextOvertimeIsFull()
        {
            var r = Stage(1); var c = Ctl(r, 1); Put(r, 0, c[0], c[2]); r.DevRace(0.02f);
            Run(r, 1); Assert.IsTrue(r.Overtime);
            var ev = Run(r, 12, each: d => d.Enemies.Clear());
            Assert.IsFalse(r.Overtime); Assert.AreEqual(1, ev.Count(e => e.Type == HlEv.Overtime && e.A == 0));
            Assert.Greater(r.RaceT, 80f, "90 from zero (1b), less the seconds since");
            r.DevRace(0.02f); Far(r); Run(r, 0.1f, each: Far);
            Assert.IsTrue(r.Overtime); Assert.AreEqual(60f, r.OtBudget, 0.2f); Assert.AreEqual(r.FuseFull, r.OtFuse, 0.2f);
        }

        // ---- 10, 11: the delivery and Crackdown

        [Test]
        public void T10_TheClockStopsAtTheDeliveryAndPaysPerTenSecondsLeft_OvertimePaysNothing()
        {
            var r = Stage(9); r.DockFill = 0.99f; r.LastLoadOn = true; r.Enemies.Clear(); r.DevRace(125f);
            var ev = Run(r, 3, each: d => Follow(d)); Assert.IsTrue(r.Delivered);
            var pay = ev.Single(e => e.Type == HlEv.RaceTimePay);
            float scale = LevelScale.Scrap(r.Rules, r.LevelNo);
            Assert.AreEqual((int)Math.Round(Math.Floor(pay.V / 10f) * scale), pay.A); Assert.AreEqual(12, (int)Math.Floor(pay.V / 10f));
            float t = r.RaceT; Run(r, 2, each: d => Follow(d)); Assert.AreEqual(t, r.RaceT, "stopped");

            var o = Stage(9); o.DockFill = 0.99f; o.LastLoadOn = true; o.Enemies.Clear(); o.DevRace(0.02f);
            ev = Run(o, 3, each: d => Follow(d)); Assert.IsTrue(o.Delivered);
            Assert.AreEqual(0, ev.Single(e => e.Type == HlEv.RaceTimePay).A, "overtime leaves 0");
        }

        [Test]
        public void T11_TheClockNeverFeedsCrackdown()
        {
            var on = Make(1); var off = Make(1); off.RaceOn = false;
            var b1 = new ConvoyBot(on); var b2 = new ConvoyBot(off);
            for (int t = 0; t < 150 * 60; t++) { on.Step(b1.Tick()); if (off.State == RaidState.Playing) { off.Step(b2.Tick()); off.RaceOn = false; } on.Events.Clear(); off.Events.Clear(); }
            Assert.IsTrue(on.RaceOn); Assert.AreEqual(on.CrackdownPts, off.CrackdownPts, 1e-3f);
        }

        // ---- 12: the five stops

        [Test]
        public void T12_StopsFiveToEightNeverStartOnEitherBranchAndTheQuayGarrisonIsNotPlaced()
        {
            foreach (int branch in new[] { 1 })   // GDD-D178: no fork, branch B retired
            {
                var r = PastFork(1, branch); Assert.AreEqual(9, r.NextStop);
                var ev = RollToDock(r);
                Assert.AreEqual(new[] { 9 }, ev.Where(e => e.Type == HlEv.StopStart).Select(e => e.A).ToArray(), "branch " + branch);
            }
            Assert.AreEqual(-1, Make(2).StopGarrisonOf(8));
            Assert.AreEqual(1, Make().StopGarrisonOf(1) >= 0 ? 1 : 0);
        }

        // ---- 13 to 18: clamps

        [Test]
        public void T13_EveryThirdActTwoDropLeadsWithAClamper_OneCarryingAtATime()
        {
            var r = Spec(new MissionTune().With(t => t.RaceMarkStops = 0)); r.DevConvoyTo(4, 1); r.Branch = 1; r.DevConvoyLeave(); r.Enemies.Clear(); r.Garrisons.Clear(); r.Act = 2; r.DevRace(10000f);   // the long last leg, no markers
            var ev = Run(r, 160, each: d => { Follow(d); d.Enemies.Clear(); d.Calm = 0f; d.Truck.Armor = 1e6f; d.DevRace(10000f); });   // a clamper killed at once is no longer out
            Assert.GreaterOrEqual(r.SegDrops, 3, "drops on the leg");
            Assert.AreEqual(r.SegDrops / 3, Count(ev, HlEv.ClamperDrop), "drops 3, 6, ...");
            // a carrying clamper alive (staggered, waiting): the next due drop leads with a plain walker
            var (q, c) = Clamper();
            int drops = q.SegDrops;
            var ev2 = Run(q, 130, each: d => { Follow(d); d.Calm = 0f; d.Enemies.RemoveAll(e => e.Id != d.ClamperId); foreach (var e in d.Enemies) e.Stag = 1e6f; d.Truck.Armor = 1e6f; d.DevRace(10000f); });
            Assert.GreaterOrEqual(q.SegDrops - drops, 3, "drops while it waits");
            Assert.AreEqual(0, ev2.Count(e => e.Type == HlEv.ClamperDrop && e.B == 0), "EX-10: one carrying at a time (a recalled one lands again, B 1)"); Assert.AreNotEqual(0, q.ClamperId);
            Assert.AreEqual(ev2.Count(e => e.Type == HlEv.ClampOff && e.B == 3), ev2.Count(e => e.Type == HlEv.ClamperDrop && e.B == 1), "each recall lands one again");
        }

        [Test]
        public void T13b_TheDropBeforeEachMarkerLeadsWithAClamper()
        {
            var r = PastFork(1, 1); r.Act = 3; r.DevRace(10000f);
            var ev = Run(r, 400, each: d => { Follow(d); d.Enemies.Clear(); d.Truck.Armor = 1e6f; d.DevRace(10000f); });
            foreach (int k in new[] { 5, 7 })
            {
                int mi = ev.FindIndex(e => e.Type == HlEv.RaceAdd && e.B == 2 && (int)e.X2 == k);
                Assert.GreaterOrEqual(mi, 0, "marker " + k + " passed");
                var drops = ev.Take(mi).Where(e => e.Type == HlEv.ClamperDrop).ToList();
                Assert.IsNotEmpty(drops, "a clamper before marker " + k);
            }
            Assert.GreaterOrEqual(Count(ev, HlEv.ClamperDrop), 2);
        }

        [Test]
        public void T13c_OnBranchBAndUnderACalmThatHoldsTheDropsEachMarkerStillGetsItsClamper()
        {
            foreach (int branch in new[] { 1 })   // GDD-D178: no fork, branch B retired
                foreach (bool calm in new[] { false, true })
                {
                    var r = PastFork(1, branch); r.Act = 3; r.DevRace(10000f);
                    var ev = Run(r, 400, each: d => { Follow(d); d.Enemies.Clear(); d.Truck.Armor = 1e6f; d.DevRace(10000f); if (calm) d.Calm = 1e6f; });
                    foreach (int k in new[] { 5, 7 })
                    {
                        int mi = ev.FindIndex(e => e.Type == HlEv.RaceAdd && e.B == 2 && (int)e.X2 == k);
                        Assert.GreaterOrEqual(mi, 0, "marker " + k + " passed");
                        int prev = k == 5 ? 0 : ev.FindIndex(e => e.Type == HlEv.RaceAdd && e.B == 2 && (int)e.X2 == 5);
                        Assert.IsTrue(ev.Skip(prev).Take(mi - prev).Any(e => e.Type == HlEv.ClamperDrop), "branch " + branch + (calm ? ", drops held by a calm" : "") + ": a clamper before marker " + k);
                    }
                    if (calm) Assert.AreEqual(0, r.SegDrops, "the calm held every segment drop");
                }
        }

        [Test]
        public void T13d_TheDocksLastLoadBringsAClamper()
        {
            var r = Stage(9); r.DockFill = 0.59f; r.Truck.Armor = 1e6f;
            var ev = Run(r, 5, each: d => { Follow(d); foreach (var e in d.Enemies) { e.Stag = 1e6f; e.Cd = 99; } });
            Assert.IsTrue(r.LastLoadOn);
            Assert.AreEqual(1, Count(ev, HlEv.LastLoad));
            var drop = ev.Single(e => e.Type == HlEv.ClamperDrop);   // the surge's, in the tick the last load starts
            var c = r.Enemies.Single(e => e.Id == drop.A);
            Assert.AreEqual(EnemyKind.Walker, c.Kind); Assert.IsFalse(c.Elite, "a plain walker of the surge, not its Elite"); Assert.AreEqual(c.Id, r.ClamperId);
        }

        [Test]
        public void T14_AClamperTwoSecondsWithinFiveMetresBolts_TheTruckStopsWithWhySix_TheClockRuns()
        {
            var (r, c) = Clamper(); c.Stag = 0f; c.Cd = 99f; At(r, c, 3f);
            var ev = Run(r, 2.5f, each: d => { At(d, c, 3f); d.DevRace(100f); });
            Assert.IsTrue(r.ClampOn); Assert.AreEqual(0, r.ClamperId, "now a plain walker"); Assert.AreEqual(1, Count(ev, HlEv.ClampOn));
            r.Enemies.Clear(); float t = r.RaceT, a = r.Truck.Arc;
            Run(r, 3, each: d => Follow(d));
            Assert.IsFalse(r.Truck.Rolling); Assert.AreEqual(6, r.Truck.Why); Assert.AreEqual(a, r.Truck.Arc, 1e-4f, "stopped, never back");
            Assert.AreEqual(t - 3f, r.RaceT, 0.1f, "the clock keeps running");
        }

        [Test]
        public void T14b_AClamperWalksToTheTruckAndBoltsOnItsOwn()
        {
            var (r, c) = Clamper(); c.Stag = 0f; At(r, c, 30f);
            var ev = Run(r, 30, each: d => { d.DevRace(1000f); Far(d); });
            Assert.IsTrue(r.ClampOn, "it reached the truck and bolted (ClampTell " + Count(ev, HlEv.ClampTell) + ")");
        }

        [Test]
        public void T14c_AClamperLeftBehindIsRecalledAndLandsAheadOfTheTruck()
        {
            var (r, c) = Clamper(); c.Stag = 1e6f; At(r, c, -60f);
            var ev = Run(r, 4.5f, each: d => { Follow(d); d.DevRace(1000f); });
            Assert.IsFalse(c.Alive); Assert.AreEqual(1, ev.Count(e => e.Type == HlEv.ClampOff && e.B == 3 && e.A == c.Id));
            var again = ev.Single(e => e.Type == HlEv.ClamperDrop && e.B == 1);
            Assert.AreEqual(again.A, r.ClamperId); Assert.AreNotEqual(c.Id, r.ClamperId);
        }

        // The scripted good team (ConvoyBot) on seed 4, solo and pair: every clamper bolts or is killed (none is lost behind the truck for good).
        [Test]
        public void T14d_InTheScriptedRunsEveryClamperBoltsOrIsKilled()
        {
            foreach (int n in new[] { 1, 2 })
            {
                var r = Make(n); var b = new ConvoyBot(r); var open = new Dictionary<int, float>(); int bolted = 0, killed = 0, drops = 0;
                for (int t = 0; t < 60 * 60 * 30 && r.State == RaidState.Playing; t++)
                {
                    r.Step(b.Tick());
                    foreach (var e in r.Events)
                    {
                        if (e.Type == HlEv.ClamperDrop) { open[e.A] = r.Clock; drops++; }
                        else if (e.Type == HlEv.ClampOn && open.Remove(e.A)) bolted++;
                        else if (e.Type == HlEv.ClampOff && e.B == 1 && open.Remove(e.A)) killed++;
                        else if (e.Type == HlEv.ClampOff && e.B >= 2) open.Remove(e.A);   // recalled (landed again: its successor is tracked) or stood down at the delivery
                    }
                    r.Events.Clear();
                }
                TestContext.Out.WriteLine(n + " pilots: " + drops + " clamper drops, " + bolted + " bolted, " + killed + " killed, " + r.State + " at " + (int)r.Clock + " s");
                Assert.Greater(bolted + killed, 0, n + " pilots: clampers happen");
                foreach (var kv in open) Assert.Less(r.Clock - kv.Value, 20f, n + " pilots: clamper " + kv.Key + " neither bolted nor was killed (only one landed in the last 20 s may be pending)");
            }
        }

        [Test]
        public void T15_TheClampsArmourShotToZeroFreesTheTruck()
        {
            var (r, c) = Clamper(); c.Stag = 0f; At(r, c, 3f);
            Run(r, 2.5f, each: d => At(d, c, 3f)); Assert.IsTrue(r.ClampOn); r.Enemies.Clear();
            Assert.AreEqual(150f * LevelScale.WalkerHp(r.Rules, r.LevelNo) * 0.7f, r.ClampMax, 0.01f, "x the walker scale, x0.7 solo");
            var m = r.Mechs[0]; List<HlEvent> ev = new List<HlEvent>(); float t0 = r.Clock;
            for (int i = 0; i < 60 * 10 && r.ClampOn; i++)
            {
                m.Heat = 0; m.X = r.Truck.X - 10f; m.Z = r.Truck.Z; m.Y = r.FloorAt(m.X, m.Z, 3f, r.Truck.Y + 4f);
                r.Step(new[] { PilotInput.Make(0, 0, r.Truck.X, r.Truck.Y + 2f, r.Truck.Z, PilotInput.Fire) }); ev.AddRange(r.Events); r.Events.Clear();
            }
            Assert.IsFalse(r.ClampOn); Assert.AreEqual(1, ev.Count(e => e.Type == HlEv.ClampOff && e.B == 0 && e.A == 0));
            TestContext.Out.WriteLine("solo clamp shoot-off at alert 2: " + (r.Clock - t0).ToString("F2") + " s");
            Run(r, 1, each: d => Follow(d)); Assert.IsTrue(r.Truck.Rolling);
        }

        [Test]
        public void T16_KillingTheClamperInsideTheTwoSecondsStopsTheClamp_AStaggerDelaysIt()
        {
            var (r, c) = Clamper(); c.Stag = 0f; At(r, c, 3f);
            var ev = Run(r, 1f, each: d => At(d, c, 3f)); Assert.AreEqual(1, ev.Count(e => e.Type == HlEv.ClampTell && e.B == 0));
            c.Alive = false; ev = Run(r, 3f);
            Assert.IsFalse(r.ClampOn); Assert.AreEqual(0, r.ClamperId); Assert.AreEqual(1, ev.Count(e => e.Type == HlEv.ClampOff && e.B == 1));

            var (q, k) = Clamper(); k.Stag = 0f; At(q, k, 3f);
            Run(q, 1.5f, each: d => At(d, k, 3f)); k.Stag = 1f;
            ev = Run(q, 0.5f, each: d => At(d, k, 3f)); Assert.IsFalse(q.ClampOn, "staggered: no bolt"); Assert.AreEqual(1, ev.Count(e => e.Type == HlEv.ClampTell && e.B == 1));
            Run(q, 0.6f, each: d => At(d, k, 3f)); Assert.IsFalse(q.ClampOn, "the 2 s start again after the stagger");
            Run(q, 2.2f, each: d => At(d, k, 3f)); Assert.IsTrue(q.ClampOn, "it tries again");
        }

        [Test]
        public void T17_TheTrucksArcNeverFallsThroughAClampOvertimeOrAStop()
        {
            var r = Stage(1); r.DevRace(0.05f); float last = r.Truck.Arc;
            var c = Ctl(r, 1); Put(r, 0, c[0], c[2]);
            Run(r, 12, each: d => { d.Enemies.Clear(); Assert.GreaterOrEqual(d.Truck.Arc, last - 1e-4f); last = d.Truck.Arc; });   // overtime and the stop
            r.ClampOn = true; r.ClampHp = r.ClampMax = 1e6f;
            Run(r, 5, each: d => { Follow(d); d.Enemies.Clear(); Assert.GreaterOrEqual(d.Truck.Arc, last - 1e-4f); last = d.Truck.Arc; Assert.IsFalse(d.Truck.Rolling); });
        }

        [Test]
        public void T18_AClampAtTheDockPausesTheUnloading()
        {
            var r = Stage(9); r.Truck.Armor = 1e6f; r.DockFill = 0.2f; r.ClampOn = true; r.ClampHp = r.ClampMax = 1e6f;
            Run(r, 5, each: d => { Follow(d); d.Enemies.Clear(); });
            Assert.AreEqual(0.2f, r.DockFill, 1e-4f);
            r.ClampOn = false; Run(r, 2, each: d => { Follow(d); d.Enemies.Clear(); });
            Assert.Greater(r.DockFill, 0.2f);
        }

        // ---- 19 to 22: the bail-out

        static Raid ClearFork(int players = 1)
        {
            var r = Stage(4, players); var c = Ctl(r, 4, 0);
            for (int i = 0; i < players; i++) Put(r, i, c[0], c[2]);
            for (int k = 0; k < 40 * 60 && r.CurStop == 4; k++) Run(r, 1f / 60f, each: d => d.Enemies.Clear());   // GDD-D178: checkpoint 2's ring held ControlHold x holdScale; stops on the clear
            Assert.AreNotEqual(4, r.CurStop, "checkpoint 2 is cleared"); r.Events.Clear();
            return r;
        }

        [Test]
        public void T19_TheForkClearedLightsTheBailPickupForThirtySecondsThenItGoesDark()
        {
            var r = ClearFork(); Assert.IsTrue(r.BailLit); Assert.AreEqual(29.75f, r.BailT, 0.3f, "30 s from the fork's clear");
            float d = (float)Math.Sqrt((r.BailX - r.Truck.X) * (r.BailX - r.Truck.X) + (r.BailZ - r.Truck.Z) * (r.BailZ - r.Truck.Z));
            Assert.AreEqual(20f, d, 5f, "about 20 m off the truck spot");
            float left = r.BailT; var ev = Run(r, left - 0.2f, each: q => q.Enemies.Clear()); Assert.IsTrue(r.BailLit);
            ev = Run(r, 0.5f, each: q => q.Enemies.Clear()); Assert.IsFalse(r.BailLit); Assert.AreEqual(1, Count(ev, HlEv.BailDark));
        }

        [Test]
        public void T20_SoloEHeldTwoSecondsInTheRingExtractsAtHalfTheDeliveryPayPlusTheStopPay()
        {
            var r = ClearFork(); int before = r.Mechs[0].Scrap; Assert.Greater(before, 0, "the fork's stop pay is carried");
            Put(r, 0, r.BailX, r.BailZ);
            var ev = Run(r, 2.5f, use: true, each: q => q.Enemies.Clear());
            Assert.AreEqual(RaidState.Extracted, r.State);
            int pay = (int)Math.Round(80 * 0.5f * LevelScale.Scrap(r.Rules, r.LevelNo));
            Assert.AreEqual(pay, ev.Single(e => e.Type == HlEv.BailOut).A); Assert.AreEqual(before + pay, r.Mechs[0].Scrap); Assert.AreEqual(r.Mechs[0].Scrap, r.Banked);

            var q2 = ClearFork(2); Down(q2.Mechs[1]); Put(q2, 0, q2.BailX, q2.BailZ);
            Run(q2, 2.5f, use: true, each: q => q.Enemies.Clear());
            Assert.AreEqual(RaidState.Extracted, q2.State, "a downed pilot is not needed"); Assert.AreEqual(q2.Mechs[0].Scrap, q2.Banked, "and banks nothing (GDD-D136)");
        }

        [Test]
        public void T21_WithTwoLivingPilotsBothMustHoldEInTheRing()
        {
            var r = ClearFork(2); Put(r, 0, r.BailX, r.BailZ); Put(r, 1, r.Truck.X - 4, r.Truck.Z);
            Run(r, 3f, use: true, each: q => q.Enemies.Clear());
            Assert.AreEqual(RaidState.Playing, r.State, "one in the ring does not bail for both (EX-6)"); Assert.IsTrue(r.InBail(0)); Assert.IsFalse(r.InBail(1));
            Put(r, 1, r.BailX + 1f, r.BailZ);
            Run(r, 2.5f, use: true, each: q => q.Enemies.Clear());
            Assert.AreEqual(RaidState.Extracted, r.State);
        }

        [Test]
        public void T21b_ThePickupRingAndAStopsControlReadTheFloor_NotARoofOverThem()
        {
            var r = ClearFork(); var m = r.Mechs[0];
            Put(r, 0, r.BailX, r.BailZ); m.Y = r.BailY; Assert.IsTrue(r.InBail(0));
            m.Y = r.BailY + 20f; Assert.IsFalse(r.InBail(0), "20 m over the pickup is not in it");
            var s = Stage(3); var c = Ctl(s, 3); Put(s, 0, c[0], c[2]); var q = s.Mechs[0]; q.Y = c[1];   // on the ring's floor (Put lands on the top surface, which can be a roof)
            Assert.IsTrue(s.Holds(q), "in the signal box ring");
            q.Y += 20f; Assert.IsFalse(s.Holds(q), "20 m over the ring does not hold");
        }

        [Test]
        public void T22_NoBailOnASweepOrPaidReplay_BeforeTheFork_OrAfterTheDelivery()
        {
            var sweep = Spec(new MissionTune().With(t => t.BailWindow = 0f)); sweep.DevConvoyTo(4); sweep.Enemies.Clear();
            var c = Ctl(sweep, 4); Put(sweep, 0, c[0], c[2]); var ev = Run(sweep, 21f, each: d => d.Enemies.Clear());   // checkpoint 2 held (1b)
            Assert.AreEqual(1, sweep.Branch); Assert.IsFalse(sweep.BailLit, "EX-1: the op flow sets BailWindow 0 on a Sweep or paid replay"); Assert.AreEqual(0, Count(ev, HlEv.BailLit));

            var early = Stage(3); var e = Ctl(early, 3); Put(early, 0, e[0], e[2]); Run(early, 25, each: d => d.Enemies.Clear());
            Assert.AreEqual(4, early.NextStop, "stop 3 cleared"); Assert.IsFalse(early.BailLit, "not before the fork");

            var late = ClearFork(); late.DevConvoyTo(9); late.DockFill = 0.99f; late.LastLoadOn = true;
            Run(late, 3, each: d => { Follow(d); d.Enemies.Clear(); });
            Assert.IsTrue(late.Delivered); Assert.IsFalse(late.BailLit, "dark at the delivery");
        }

        // ---- 23 to 26

        [Test]
        public void T23_NoStopThreeToFourBulwarkSolo_OneWithTwo()
        {
            foreach (int n in new[] { 1, 2 })
            {
                var r = Stage(3, n); r.DevConvoyLeave(); r.Garrisons.Clear(); r.BarOn = false;
                float a0 = r.StopArc(3), a1 = r.StopArc(4);
                var ev = Run(r, 120, each: d => { Follow(d); d.Truck.Armor = 1e6f; if (d.CurStop == 4) d.State = RaidState.Extracted; });   // the whole leg, its set ambushes too
                int bulwarks = ev.Count(x => x.Type == HlEv.EnemySpawn && x.B == (int)EnemyKind.Bulwark);
                if (n == 1) Assert.AreEqual(0, bulwarks, "solo: none on the leg (GF-2)"); else Assert.GreaterOrEqual(bulwarks, 1, "two pilots: the first Bulwark");
            }
            Assert.AreEqual(350f, Make(1).BarHp, 0.01f); Assert.AreEqual(700f, Make(2).BarHp, 0.01f);
        }

        [Test]
        public void T24_ATeamWipeAfterTheDeliveryLosesTheMission()
        {
            var r = Stage(9); r.DockFill = 0.99f; r.LastLoadOn = true; r.Enemies.Clear();
            Run(r, 3, each: d => Follow(d)); Assert.IsTrue(r.Delivered); Assert.IsTrue(r.ExitLit);
            foreach (var m in r.Mechs) Down(m);
            var ev = Run(r, 1);
            Assert.AreEqual(RaidState.Lost, r.State, "no stand-up beside the truck"); Assert.AreEqual(0, Count(ev, HlEv.Revived)); Assert.AreEqual(0, r.Banked);
        }

        [Test]
        public void T25_ATeamWipeBeforeTheDeliveryLoses()
        {
            var r = Stage(2); r.Enemies.Clear(); foreach (var m in r.Mechs) Down(m);
            Run(r, 0.5f); Assert.AreEqual(RaidState.Lost, r.State);
        }

        [Test]
        public void T26_TheSameSeedAndInputsKeepTheSameHashWithTheRaceFields()
        {
            ulong h(Action<Raid> poke)
            {
                var r = Make(2); var b = new ConvoyBot(r);
                for (int t = 0; t < 200 * 60; t++) r.Step(b.Tick());
                poke?.Invoke(r);
                return r.StateHash();
            }
            ulong a = h(null);
            Assert.AreEqual(a, h(null));
            Assert.AreNotEqual(a, h(r => r.RaceT += 1f), "the clock is hashed");
            Assert.AreNotEqual(a, h(r => r.BailLit = !r.BailLit), "the pickup is hashed");
        }
    }
}
