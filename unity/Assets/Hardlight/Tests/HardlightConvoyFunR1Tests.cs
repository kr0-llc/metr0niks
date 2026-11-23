using System;
using System.Collections.Generic;
using System.Linq;
using Hardlight.Netplay;
using Hardlight.Runtime;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using static Hardlight.Tests.ConvoyFixtures;

namespace Hardlight.Tests
{
    // Convoy fun round 1 (design/plans/2026-11-23-convoy-fun-rounds.md, GDD-D176 Proposed): the race-block knobs keyed on Mechs.Count (EX-2), the solo
    // clamper, the dock, the fork's drain, split and timeout (EX-5), a dropped (Away) or departed (Left) partner (EX-3, EX-4), the bail ring on the truck's
    // floor (F8) and the dev checks that know the race (F6). Scripted frames; one rule per test.
    public sealed class HardlightConvoyFunR1Tests
    {
        static int[] Ctl(Raid r, int stop, int k = 0) => r.Level.Mission.Stops[stop].Controls[k];
        static void Down(Mech m) { m.Armor = 0; m.Dead = true; }
        static void At(Raid r, Enemy e, float metres) { e.X = r.Truck.X + metres; e.Z = r.Truck.Z; e.Y = r.FloorAt(e.X, e.Z, e.R, r.Truck.Y + 4f); e.Vx = e.Vz = 0; }
        static void Follow(Raid d, float behind = 4f) { foreach (var m in d.Mechs) { if (m.Dead) continue; m.X = d.Truck.X - behind * d.Truck.Dx; m.Z = d.Truck.Z - behind * d.Truck.Dz; m.Y = d.FloorAt(m.X, m.Z, 3f, d.Truck.Y + 4f); } }
        static Raid Spec(MissionTune t, int players = 1) { var r = new Raid(RaidSpec.Convoy(2).With(s => s.Tune = t), 4, players, true, 4); foreach (var m in r.Mechs) m.Armor = m.MaxArmor = 1e6f; return r; }

        // Runs with per-tick inputs: mech i holds E when use(i), and the host's Ext carries `partners` (AwayBit/LeftBit).
        static List<HlEvent> Go(Raid r, float seconds, Func<int, bool> use = null, byte partners = 0, Action<Raid> each = null, Func<int, int, PilotInput, PilotInput> edit = null)
        {
            var seen = new List<HlEvent>(); int n = (int)Math.Round(seconds * 60);
            for (int t = 0; t < n && r.State == RaidState.Playing; t++)
            {
                var inp = new PilotInput[r.Mechs.Count];
                for (int i = 0; i < inp.Length; i++)
                {
                    r.Mechs[i].Heat = 0; inp[i] = RaidFixtures.Idle(r.Mechs[i]).WithUse(use != null && use(i));
                    if (i == 0) inp[i] = inp[i].WithPartners(partners);
                    if (edit != null) inp[i] = edit(t, i, inp[i]);
                }
                r.Step(inp); each?.Invoke(r);
                seen.AddRange(r.Events); r.Events.Clear();
            }
            return seen;
        }

        // The first clamper of a rolling act-2 truck past the fork (every drop a clamper), alone and staggered once it lands.
        static (Raid r, Enemy c, HlEvent drop) Clamper(int players = 1)
        {
            var r = Spec(new MissionTune().With(t => t.ClampEvery = 1), players); r.DevConvoyTo(4, 1); r.Branch = 1; r.DevConvoyLeave(); r.Enemies.Clear(); r.Garrisons.Clear(); r.BarOn = false; r.Act = 2; r.Truck.Armor = 1e6f; r.DevRace(10000f);
            HlEvent drop = default; bool got = false;
            for (int t = 0; t < 200 * 60; t++)
            {
                r.Step(r.Mechs.Select(m => RaidFixtures.Idle(m)).ToArray());
                foreach (var e in r.Events) if (e.Type == HlEv.ClamperDrop && !got) { drop = e; got = true; }
                r.Events.Clear();
                Follow(r); r.Truck.Armor = 1e6f; r.Calm = 0f; r.DevRace(10000f); foreach (var m in r.Mechs) m.Heat = 0;
                if (r.ClamperId == 0) { r.Enemies.Clear(); got = false; continue; }
                r.Enemies.RemoveAll(e => e.Id != r.ClamperId);
                if (r.Enemies.Count == 1 && !r.Enemies[0].Dropping) { r.Enemies[0].Stag = 1e6f; break; }
            }
            Assert.AreNotEqual(0, r.ClamperId, "a clamper landed"); Assert.IsTrue(got);
            var c = r.Enemies.First(e => e.Id == r.ClamperId);
            r.Events.Clear();
            return (r, c, drop);
        }

        // The fork cleared (stop 4): the Krew pickup is lit and the field empty.
        static Raid ClearFork(int players)
        {
            var r = Stage(4, players); var c = Ctl(r, 4); Put(r, 0, c[0], c[2]);
            Run(r, 2.5f, each: d => d.Enemies.Clear());
            Assert.IsTrue(r.BailLit); r.Enemies.Clear(); r.Events.Clear();
            return r;
        }

        // ---- the numbers

        [Test] public void Defaults_MatchThePlan()
        {
            var t = MissionTune.Default;
            Assert.AreEqual(1.5f, t.SoloTruckArmor); Assert.AreEqual(1.15f, t.DuoTruckArmor); Assert.AreEqual(1f, t.SoloTruckAggro); Assert.AreEqual(1.25f, t.TruckAggro);
            Assert.AreEqual(1f, t.SoloGateRespEnd);
            Assert.AreEqual(60f, t.ClampAheadSolo); Assert.AreEqual(40f, t.ClampAhead); Assert.AreEqual(3f, t.ClampBoltSolo); Assert.AreEqual(2f, t.ClampBolt);
            Assert.AreEqual(70f, t.ClampLeashSolo); Assert.AreEqual(45f, t.ClampLeash); Assert.AreEqual(40f, t.ClampCarryMax);
            Assert.AreEqual(300f, t.RaceCap); Assert.AreEqual(115f, t.RaceStopAdd); Assert.AreEqual(115f, t.RaceStopAddSolo); Assert.AreEqual(150f, t.RaceDockAdd);
            Assert.AreEqual(75f, t.RaceMarkAddSolo); Assert.AreEqual(60f, t.RaceMarkAdd); Assert.AreEqual(180f, t.RaceStart);
            Assert.AreEqual(70f, t.DockUnloadSolo); Assert.AreEqual(80f, t.DockUnload); Assert.AreEqual(0.5f, t.DockContestFill);
            Assert.AreEqual(2, t.LastLoadDropsCapSolo); Assert.AreEqual(4, t.LastLoadDropsCap); Assert.AreEqual(10f, t.ForkSplitMax);
        }

        [Test] public void TheWire_CountsTheNewFields_AndFitsItsByte_Protocol44()
        {
            Assert.AreEqual(44, HlBuild.Protocol);
            Assert.Less(MissionTune.WireCount, 256, "the Setup message writes the count as one byte");
            var back = MissionTune.FromArray(MissionTune.Default.ToArray());
            Assert.IsNotNull(back); CollectionAssert.AreEqual(MissionTune.Default.ToArray(), back.ToArray());
        }

        // ---- count keys (EX-2): Mechs.Count, so a downed partner neither helps nor hurts

        [Test] public void ADuoWithOnePilotDown_KeepsTheDuoNumbers()
        {
            var r = Make(2); Down(r.Mechs[1]);
            Assert.AreEqual(80f, r.DockUnloadTime); Assert.AreEqual(4, r.LastLoadDropsMax); Assert.AreEqual(2f, r.ClampBoltTime); Assert.AreEqual(3f, r.FuseFull);
            var s = Make(1);
            Assert.AreEqual(70f, s.DockUnloadTime); Assert.AreEqual(2, s.LastLoadDropsMax); Assert.AreEqual(3f, s.ClampBoltTime); Assert.AreEqual(5f, s.FuseFull);
        }

        [Test] public void AStopClearAdds115_ForAnyTeam()
        {
            foreach (int n in new[] { 1, 2 })
            {
                var r = Stage(1, n); r.DevRace(100f); var c = Ctl(r, 1);
                for (int i = 0; i < n; i++) Put(r, i, c[0] + i, c[2]);
                var add = Run(r, 16, each: d => d.Enemies.Clear()).Single(e => e.Type == HlEv.RaceAdd && e.B == 0);
                Assert.AreEqual(115f, add.A + add.V, 0.6f, n + " pilots");
            }
        }

        [Test] public void ReachingTheDockAdds150_ForAnyTeam()
        {
            foreach (int n in new[] { 1, 2 })
            {
                var r = Make(n); r.DevConvoyTo(8); r.DevConvoyLeave(); r.DevRace(10f); r.Events.Clear();
                var add = Run(r, 120, each: d => { Follow(d); d.Enemies.Clear(); d.Truck.Armor = 1e6f; if (d.RaceT < 5f && d.CurStop != d.LastStopIdx) d.DevRace(10f); })
                    .FirstOrDefault(e => e.Type == HlEv.RaceAdd && e.B == 1);
                Assert.AreEqual(HlEv.RaceAdd, add.Type, n + " pilots reach the dock");
                Assert.AreEqual(150f, add.A + add.V, 0.6f, n + " pilots");
            }
        }

        [Test] public void AMarkerAddStillFollowsThePilotsAlive()
        {
            Assert.AreEqual(75f, MissionTune.Default.RaceMarkAddSolo); Assert.AreEqual(60f, MissionTune.Default.RaceMarkAdd);   // the live read is HardlightConvoyRaceTests.T03b (a downed partner: the solo add)
        }

        // ---- the truck

        [Test] public void TheTruck_Solo1Point5_Duo1Point15()
        {
            float s = Make(1).Truck.MaxArmor, d = Make(2).Truck.MaxArmor, plain = 800f * LevelScale.Dmg(RulesProfile.Default, 2);
            Assert.AreEqual(plain * 1.5f, s, 0.05f); Assert.AreEqual(plain * 1.15f, d, 0.05f);
        }

        [Test] public void ASoloEnemyHuntsTheMech_WhenTheTruckIsATenthFarther_ADuoEnemyStillHuntsTheTruck()
        {
            foreach (int n in new[] { 1, 2 })
            {
                var r = Stage(1, n); r.Enemies.Clear();
                var e = Dummy(r, r.Truck.X + 22f, r.Truck.Z);   // 22 m to the truck
                for (int i = 0; i < n; i++) { var m = r.Mechs[i]; m.X = e.X + 20f; m.Z = e.Z + 40f * i; m.Y = r.FloorAt(m.X, m.Z, 3f, 40f); }   // the nearest mech 20 m away
                var who = r.huntTarget(e);
                if (n == 1) Assert.AreSame(r.Mechs[0], who, "solo: aggro 1.0, the truck is farther, the mech draws the fire");
                else Assert.AreSame(r.TruckMech, who, "duo: aggro 1.25 still hunts the truck");
            }
        }

        [Test] public void SoloGateResponseEnds_OnceTheGuardsAreDown_DuoUnchanged()
        {
            foreach (int n in new[] { 1, 2 })
            {
                var r = Stage(2, n, keepGuards: true); int gi = r.StopGarrisonOf(2);
                foreach (var e in r.Enemies) if (e.Site == gi) { e.Alive = false; e.Hp = 0; }
                Run(r, 0.5f);
                var g = r.Garrisons[gi];
                if (n == 1) Assert.GreaterOrEqual(g.RespCount, MissionTune.Default.ResponseMax, "solo: no more response drones");
                else Assert.Less(g.RespCount, MissionTune.Default.ResponseMax, "duo: unchanged");
            }
        }

        // ---- the clamper

        [Test] public void ASoloClamperLands60MetresAhead_ADuoOne40()
        {
            foreach (int n in new[] { 1, 2 })
            {
                var (r, c, drop) = Clamper(n);
                float d = (float)Math.Sqrt((drop.X - r.Truck.X) * (drop.X - r.Truck.X) + (drop.Z - r.Truck.Z) * (drop.Z - r.Truck.Z));
                float want = n == 1 ? 60f : 40f;
                Assert.That(d, Is.InRange(want - 14f, want + 14f), n + " pilots: lands about " + want + " m ahead (" + d + ")");
            }
        }

        [Test] public void ASoloClamperBoltsAt3Seconds_ADuoOneAt2()
        {
            foreach (int n in new[] { 1, 2 })
            {
                var (r, c, _) = Clamper(n); c.Stag = 0f; c.Cd = 99f; At(r, c, 3f);
                float want = n == 1 ? 3f : 2f; float at = -1f; int tick = 0;
                Go(r, want + 1f, each: d => { tick++; At(d, c, 3f); d.DevRace(100f); if (d.ClampOn && at < 0f) at = tick / 60f; });
                Assert.AreEqual(want, at, 0.05f, n + " pilots");
            }
        }

        [Test] public void ASoloClamper65MetresBehindIsNotRecalled_ADuoOneIs()
        {
            foreach (int n in new[] { 1, 2 })
            {
                var (r, c, _) = Clamper(n); At(r, c, -65f);
                var ev = Go(r, 6f, each: d => { At(d, c, -65f); d.DevRace(1000f); });
                int recalls = ev.Count(e => e.Type == HlEv.ClampOff && e.B == 3);
                if (n == 1) { Assert.AreEqual(0, recalls, "solo leash 70 m"); Assert.IsTrue(c.Alive); }
                else Assert.AreEqual(1, recalls, "duo leash 45 m");
            }
        }

        [Test] public void TheFallbackLandingBand_StaysInsideTheLeashLess10()
        {
            Make(1).ClampFallbackBand(out float lo, out float hi); Assert.AreEqual(36f, lo, 1e-3f); Assert.AreEqual(60f, hi, 1e-3f);
            Make(2).ClampFallbackBand(out lo, out hi); Assert.AreEqual(24f, lo, 1e-3f); Assert.AreEqual(35f, hi, 1e-3f);
        }

        [Test] public void AClamperCarrying40Seconds_IsRecalledEvenWhileStaggeredBesideTheTruck()
        {
            var (r, c, _) = Clamper(1); c.Stag = 1e6f; At(r, c, 3f);
            var early = Go(r, 39f, each: d => { At(d, c, 3f); c.Stag = 1e6f; d.DevRace(1000f); });
            Assert.AreEqual(0, early.Count(e => e.Type == HlEv.ClampOff), "still carrying"); Assert.IsTrue(c.Alive);
            var ev = Go(r, 2f, each: d => { if (c.Alive) { At(d, c, 3f); c.Stag = 1e6f; } d.DevRace(1000f); });
            Assert.AreEqual(1, ev.Count(e => e.Type == HlEv.ClampOff && e.B == 4 && e.A == c.Id), "recalled: carried too long");
            Assert.AreEqual(1, ev.Count(e => e.Type == HlEv.ClamperDrop && e.B == 1), "and lands ahead again");
            Assert.IsFalse(c.Alive); Assert.AreNotEqual(c.Id, r.ClamperId);
        }

        // ---- the cap

        [Test] public void TheCapIs300_AnAddPastItReportsItsLoss()
        {
            var r = Stage(1); r.DevRace(250f); var c = Ctl(r, 1); Put(r, 0, c[0], c[2]);
            var add = Run(r, 16, each: d => d.Enemies.Clear()).Single(e => e.Type == HlEv.RaceAdd);
            Assert.LessOrEqual(r.RaceT, 300f); Assert.Greater(add.V, 0f, "MAX: seconds lost"); Assert.AreEqual(115f, add.A + add.V, 0.6f);
        }

        // ---- the dock

        [Test] public void TheDockUnloads_Solo70_Duo80_Contested50Percent()
        {
            foreach (int n in new[] { 1, 2 })
                foreach (bool contest in new[] { false, true })
                {
                    var r = Stage(9, n); r.DockFill = 0f; r.Truck.Armor = 1e6f; r.DevRace(1000f);
                    var e = contest ? Dummy(r, r.Truck.X + 6f, r.Truck.Z) : null;
                    Run(r, 10f, each: d => { Follow(d); d.Truck.Armor = 1e6f; if (e != null) { e.Cd = 99; e.Stag = 1e6f; e.Alive = true; } d.Enemies.RemoveAll(x => x != e); });
                    float want = 10f / (n == 1 ? 70f : 80f) * (contest ? 0.5f : 1f);
                    Assert.AreEqual(want, r.DockFill, 0.004f, n + " pilots, contested " + contest);
                }
        }

        [Test] public void TheLastLoadDrops_Solo2_Duo4()
        {
            foreach (int n in new[] { 1, 2 })
            {
                var r = Stage(9, n); r.DockFill = 0.59f; r.Truck.Armor = 1e6f; r.DevRace(10000f);
                Run(r, 120f, each: d => { Follow(d); d.Truck.Armor = 1e6f; d.DevRace(10000f); d.Enemies.Clear(); if (d.LastLoadOn) d.DockFill = 0.7f; });
                Assert.IsTrue(r.LastLoadOn);
                Assert.AreEqual(n == 1 ? 2 : 4, r.LastDrops, n + " pilots");
            }
        }

        // ---- the fork (audit F9, EX-5)

        [Test] public void AForkLaneDrains_WhenItsPilotLeaves()
        {
            var r = Stage(4); var a = Ctl(r, 4, 0);
            Put(r, 0, a[0], a[2]); Run(r, 1.5f, each: d => d.Enemies.Clear());
            Assert.AreEqual(1.5f, r.ForkFill(0), 0.05f);
            Put(r, 0, r.Truck.X - 4f * r.Truck.Dx, r.Truck.Z - 4f * r.Truck.Dz); Run(r, 1f, each: d => d.Enemies.Clear());
            Assert.AreEqual(0.5f, r.ForkFill(0), 0.05f, "drains at the fill's rate");
            Assert.AreEqual(0, r.Branch);
        }

        [Test] public void OneSecondOnA_ThenTwoOnB_LocksB()
        {
            var r = Stage(4); var a = Ctl(r, 4, 0); var b = Ctl(r, 4, 1);
            Put(r, 0, a[0], a[2]); Run(r, 1f, each: d => d.Enemies.Clear());
            Put(r, 0, b[0], b[2]); var ev = Run(r, 2.1f, each: d => d.Enemies.Clear());
            Assert.AreEqual(2, r.Branch); Assert.AreEqual(1, ev.Count(e => e.Type == HlEv.BranchLocked && e.A == 1));
        }

        [Test] public void BothLanesHeld_NeitherFills_AndTheChipSaysSplit()
        {
            var r = Stage(4, 2); var a = Ctl(r, 4, 0); var b = Ctl(r, 4, 1);
            Put(r, 0, a[0], a[2]); Put(r, 1, b[0], b[2]);
            var ev = Run(r, 5f, each: d => d.Enemies.Clear());
            Assert.AreEqual(0, r.Branch, "no lane-A tie win"); Assert.IsTrue(r.ForkSplit);
            Assert.AreEqual(0f, r.ForkFill(0), 1e-4f); Assert.AreEqual(0f, r.ForkFill(1), 1e-4f);
            Assert.AreEqual(1, ev.Count(e => e.Type == HlEv.ForkSplit && e.A == 1));
            Put(r, 1, a[0] + 1f, a[2]);   // the partner walks onto lane A: it ends
            Run(r, 2.1f, each: d => d.Enemies.Clear());
            Assert.AreEqual(1, r.Branch); Assert.IsFalse(r.ForkSplit);
        }

        [Test] public void After10SecondsOfSplit_TheLaneHeldLongerLocks()
        {
            foreach (int first in new[] { 0, 1 })
            {
                var r = Stage(4, 2); var c0 = Ctl(r, 4, first); var c1 = Ctl(r, 4, 1 - first);
                Put(r, 0, c0[0], c0[2]); Put(r, 1, r.Truck.X - 4f * r.Truck.Dx, r.Truck.Z - 4f * r.Truck.Dz);
                Run(r, 1f, each: d => d.Enemies.Clear());
                Put(r, 1, c1[0], c1[2]);
                Run(r, 9.5f, each: d => d.Enemies.Clear());
                Assert.AreEqual(0, r.Branch, "still split at 9.5 s");
                var ev = Run(r, 1f, each: d => d.Enemies.Clear());
                Assert.AreEqual(first + 1, r.Branch, "the lane held first locks");
                Assert.AreEqual(1, ev.Count(e => e.Type == HlEv.ForkSplit && e.A == 0 && e.B == first));
            }
        }

        // ---- a dropped (Away) or departed (Left) partner (EX-3, EX-4)

        [Test] public void AnAwayPartner_IsNotNeededForTheBail_TheHostBailsAlone()
        {
            var r = ClearFork(2); Put(r, 0, r.BailX, r.BailZ); Put(r, 1, r.Truck.X - 4f, r.Truck.Z);
            var ev = Go(r, 2.5f, use: i => i == 0, partners: PilotInput.AwayBit(1));
            Assert.AreEqual(1, ev.Count(e => e.Type == HlEv.BailOut)); Assert.AreEqual(RaidState.Extracted, r.State);
            var q = ClearFork(2); Put(q, 0, q.BailX, q.BailZ); Put(q, 1, q.Truck.X - 4f, q.Truck.Z);
            Go(q, 2.5f, use: i => i == 0);
            Assert.AreEqual(RaidState.Playing, q.State, "a connected partner is still needed (a rule; not changed)");
        }

        [Test] public void AnAwayMech_HoldsNoOvertime()
        {
            var r = Stage(1, 2); r.Enemies.Clear(); r.DevRace(0.1f);
            Put(r, 0, r.Truck.X + 80f, r.Truck.Z); Put(r, 1, r.Truck.X - 4f, r.Truck.Z);   // only the Away partner stands by the truck
            var ev = Go(r, 5f, partners: PilotInput.AwayBit(1), each: d => d.Enemies.Clear());
            Assert.AreEqual(1, ev.Count(e => e.Type == HlEv.Impounded), "nobody present holds: the fuse runs out");
            Assert.IsFalse(r.Holds(r.Mechs[1]));
        }

        [Test] public void ARejoin_ClearsAway_AndChangesNothingElse()
        {
            var r = Stage(1, 2); r.Enemies.Clear();
            var ev = Go(r, 1f, partners: PilotInput.AwayBit(1), each: d => d.Enemies.Clear());
            Assert.IsTrue(r.IsAway(1)); Assert.AreEqual(1, ev.Count(e => e.Type == HlEv.PilotAway && e.A == 1 && e.B == 1));
            float armor = r.Mechs[1].Armor;
            ev = Go(r, 1f, each: d => d.Enemies.Clear());
            Assert.IsFalse(r.IsAway(1)); Assert.AreEqual(1, ev.Count(e => e.Type == HlEv.PilotAway && e.A == 1 && e.B == 0));
            Assert.IsFalse(r.Mechs[1].Dead); Assert.AreEqual(armor, r.Mechs[1].Armor); Assert.IsFalse(r.HasLeft(1));
        }

        [Test] public void Left_DownsTheMechForGood()
        {
            var r = Stage(1, 2); r.Enemies.Clear();
            var ev = Go(r, 0.5f, partners: (byte)(PilotInput.AwayBit(1) | PilotInput.LeftBit(1)), each: d => d.Enemies.Clear());
            Assert.IsTrue(r.Mechs[1].Dead); Assert.IsTrue(r.HasLeft(1));
            Assert.AreEqual(1, ev.Count(e => e.Type == HlEv.MechDead && e.A == 1 && e.B == 2)); Assert.AreEqual(1, ev.Count(e => e.Type == HlEv.PilotLeft));
            r.Mechs[1].Dead = false; r.Mechs[1].Armor = 100f;   // a revive of any kind
            Go(r, 0.5f, each: d => d.Enemies.Clear());
            Assert.IsTrue(r.Mechs[1].Dead, "no way back, even with the bits gone");
            Assert.AreEqual(RaidState.Playing, r.State, "the host fights on alone");
        }

        [Test] public void AGuestCannotSetTheBitsOnItsOwnInput()
        {
            var r = ClearFork(2); Put(r, 0, r.BailX, r.BailZ); Put(r, 1, r.Truck.X - 4f, r.Truck.Z);
            Go(r, 2.5f, use: i => i == 0, edit: (t, i, p) => i == 1 ? p.WithPartners((byte)(PilotInput.AwayBit(1) | PilotInput.LeftBit(1))) : p);
            Assert.IsFalse(r.IsAway(1)); Assert.IsFalse(r.Mechs[1].Dead); Assert.AreEqual(RaidState.Playing, r.State);
        }

        [Test] public void AwayAndLeft_HostAndReplayHashAlike()
        {
            Raid A() => Stage(1, 2);
            var h = A(); var g = A();
            Func<int, int, PilotInput, PilotInput> plan = (t, i, p) => i == 0 ? p.WithPartners(t < 60 ? (byte)0 : t < 240 ? PilotInput.AwayBit(1) : (byte)(PilotInput.AwayBit(1) | PilotInput.LeftBit(1))) : p;
            for (int s = 0; s < 6; s++)
            {
                Go(h, 1f, edit: plan == null ? null : (t, i, p) => plan(t + s * 60, i, p));
                Go(g, 1f, edit: (t, i, p) => plan(t + s * 60, i, p));
                Assert.AreEqual(h.StateHash(), g.StateHash(), "second " + s);
            }
            Assert.IsTrue(h.HasLeft(1));
            var plain = A(); Go(plain, 6f);
            Assert.AreNotEqual(plain.StateHash(), h.StateHash(), "the flags are in the hash");
        }

        [Test] public void TheHostsPartnerBits_ComeFromItsNetLayer()
        {
            var pilots = new List<PilotInfo> { new PilotInfo { Slot = 0, Connected = true }, new PilotInfo { Slot = 1, Connected = true, Token = "t" } };
            Assert.AreEqual(0, HlGame.PartnerBits(pilots));
            pilots[1].Connected = false;
            Assert.AreEqual(PilotInput.AwayBit(1), HlGame.PartnerBits(pilots), "dropped, inside the rejoin window");
            pilots[1].Token = "";
            Assert.AreEqual(PilotInput.AwayBit(1) | PilotInput.LeftBit(1), HlGame.PartnerBits(pilots), "the window ran out (NetHost clears the token)");
        }

        // ---- the bail ring (audit F8)

        [Test] public void TheBailRing_StandsOnTheTrucksFloor()
        {
            for (int seed = 4; seed <= 13; seed++)
            {
                var r = new Raid(RaidSpec.Convoy(2), seed, 1, true, seed); foreach (var m in r.Mechs) m.Armor = m.MaxArmor = 1e6f;
                r.DevConvoyTo(4); r.Enemies.Clear(); var c = Ctl(r, 4); Put(r, 0, c[0], c[2]);
                Run(r, 2.5f, each: d => d.Enemies.Clear());
                Assert.IsTrue(r.BailLit, "seed " + seed);
                Assert.LessOrEqual(Math.Abs(r.BailY - r.Truck.Y), 3f, "seed " + seed + ": the ring is on the truck's floor, not a gantry");
            }
        }

        // the dev checks (audit F6) are in Dev/Tests/HardlightConvoyFunR1DevTests.cs (the Dev assembly's tests)

        // ---- GDD-D175: a delivered truck is safe

        [Test] public void ADeliveredTruckTakesNoDamage_AndTheMissionGoesOn()
        {
            var r = Stage(9); r.Truck.Armor = 10f; r.DockFill = 0.999f; r.LastLoadOn = true; r.DevRace(10000f);
            Run(r, 0.5f, each: d => { Follow(d); d.Enemies.Clear(); });
            Assert.IsTrue(r.Delivered); float a = r.Truck.Armor;
            r.hitTruck(1e6f, -1, r.Truck.X, r.Truck.Y, r.Truck.Z);
            Assert.AreEqual(a, r.Truck.Armor); Assert.IsTrue(r.Truck.Alive); Assert.AreEqual(RaidState.Playing, r.State);
        }

        [Test] public void ADeliveredTruckIsNoLongerHunted()
        {
            var r = Stage(9); r.DockFill = 0.999f; r.LastLoadOn = true; r.DevRace(10000f);
            var e = Dummy(r, r.Truck.X + 6f, r.Truck.Z); Put(r, 0, r.Truck.X + 40f, r.Truck.Z);
            Assert.AreSame(r.TruckMech, r.huntTarget(e), "before: the truck, nearer than the mech");
            Run(r, 0.5f, each: d => { Follow(d); d.Enemies.RemoveAll(x => x != e); });
            Assert.IsTrue(r.Delivered); Put(r, 0, r.Truck.X + 40f, r.Truck.Z);
            Assert.AreSame(r.Mechs[0], r.huntTarget(e));
        }

        [Test] public void AWipeAfterTheDelivery_StillLoses()
        {
            var r = Stage(9); r.DockFill = 0.999f; r.LastLoadOn = true; r.DevRace(10000f);
            Run(r, 0.5f, each: d => { Follow(d); d.Enemies.Clear(); });
            Assert.IsTrue(r.Delivered);
            r.hitMech(r.Mechs[0], 1e7f, 0, r.Mechs[0].X, r.Mechs[0].Y, r.Mechs[0].Z);
            Run(r, 0.5f);
            Assert.AreEqual(RaidState.Lost, r.State, "GDD-D161 (6) unchanged");
        }

        // ---- determinism

        [Test] public void SameSeed_SameHash_SoloAndDuo()
        {
            foreach (int n in new[] { 1, 2 })
            {
                var a = Make(n); var b = Make(n);
                LeaveDepot(a); LeaveDepot(b);
                for (int s = 0; s < 20; s++) { Run(a, 1f, each: Follow0); Run(b, 1f, each: Follow0); Assert.AreEqual(a.StateHash(), b.StateHash(), n + " pilots, second " + s); }
            }
        }
        static void Follow0(Raid d) => Follow(d);
    }
}
