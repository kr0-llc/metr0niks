using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D209 (S2, 2026-11-29): the Uplink raid is relays, then the hack, then the boss, with no counted waves. The terminal is lit (locked) at the
    // drop; the drop lands wave 1's roster; each splice lands the next roster as a response (RaidRelays); the activation cancels what has not
    // landed; Crackdown's full tier table runs from the drop and counts double from the third splice. One rule per test; driven by hand.
    public class HardlightUplinkResponseTests
    {
        const int Hz = FixedClock.Hz;
        const byte GodFreeze = DevOps.Set | DevOps.God | DevOps.Freeze, God = DevOps.Set | DevOps.God;
        static readonly int Delay = (int)Math.Round(RelayTune.RespDelay * Hz);

        static Raid New(int alert = 1, int players = 1, RulesProfile rules = null) => new Raid(HlTune.Seed, players, true, HlTune.Seed, null, null, alert, null, rules);
        static Raid Foundry() => new Raid(RaidSpec.Uplink(2).With(s => s.Profile = ProfileId.FoundryBelt), 77, 1, true, 4242);

        static PilotInput[] In(Raid r, byte dev, bool use = false)
        {
            var inp = new PilotInput[r.Mechs.Count];
            for (int i = 0; i < inp.Length; i++) { inp[i] = RaidFixtures.Idle(r.Mechs[i]); if (use) inp[i] = inp[i].WithUse(true); }
            inp[0] = inp[0].WithDev(dev, 0, 0);
            return inp;
        }

        // Steps n ticks, keeping every event (the raid's list is cleared each tick).
        static List<HlEvent> Run(Raid r, int ticks, byte dev = GodFreeze, bool use = false)
        {
            var ev = new List<HlEvent>();
            for (int t = 0; t < ticks && r.State == RaidState.Playing; t++) { r.Step(In(r, dev, use)); ev.AddRange(r.Events); r.Events.Clear(); }
            return ev;
        }

        // The drop has happened and wave 1's roster is cleared away (nothing on the street but the relay guards to come).
        static Raid Dropped(Raid r)
        {
            Run(r, (int)(1.2f * Hz));
            r.Queue.Clear(); r.Held.Clear(); r.ClearEnemies(); r.Events.Clear();
            return r;
        }

        static int Roster(Raid r, int n)
        {
            WaveTable.Counts(r.Rules, n, r.LevelNo, r.Plan, out int drones, out int walkers, out int elites);
            WaveTable.Roster(r.Rules, n, r.LevelNo, out int snipers, out int ticks, out _);
            return drones + walkers + elites + snipers + ticks;   // Bulwarks are off (GDD-D190); no Crackdown extras below tier 6
        }

        static int Count(List<HlEvent> ev, HlEv type) { int n = 0; foreach (var e in ev) if (e.Type == type) n++; return n; }

        [Test]
        public void TheDrop_LightsTheLockedTerminal_ShowsTheRelays_AndLaysTheTrail()
        {
            var r = New(); var ev = Run(r, 2);
            Assert.AreEqual(ExtractPhase.Approach, r.Phase, "the terminal is lit from the drop");
            Assert.AreEqual(1, Count(ev, HlEv.ExtractOpen));
            Assert.IsTrue(r.RelaysLocked, "locked until the relays are spliced"); Assert.IsTrue(r.RelaysShown, "the relays show from the drop");
            Assert.Greater(r.Scraps.Count, 0, "the trail runs from the insertion");
            Assert.GreaterOrEqual(r.TrailGoalRelay, 0, "through the relays first");
        }

        [Test]
        public void TheDrop_LandsWave1sRoster_WithNoWaveCounter()
        {
            var r = New(); var ev = Run(r, (int)(1.5f * Hz));
            Assert.AreEqual(1, r.Wave);
            Assert.AreEqual(0, Count(ev, HlEv.WaveStart), "no counted wave");
            var call = ev.Find(e => e.Type == HlEv.SpliceResponse);
            Assert.AreEqual(1, call.A, "the drop calls wave 1's roster"); Assert.AreEqual(-1, call.B, "no splice called it");
            Assert.AreEqual(Roster(r, 1), r.Queue.Count + Count(ev, HlEv.EnemySpawn), "wave 1's roster");
            Assert.IsFalse(r.KillWave, "nothing waits on a kill count");
        }

        [Test]
        public void ASplice_LandsTheNextRoster_RespDelayAfterIt()
        {
            var r = Dropped(New());
            int at = r.Tick + 1;
            r.DevSpliceRelay(0, 0);
            var call = r.Events.Find(e => e.Type == HlEv.SpliceResponse);
            Assert.AreEqual(2, call.A, "the first splice calls wave 2's roster"); Assert.AreEqual(0, call.B); Assert.AreEqual(RelayTune.RespDelay, call.V, 1e-4f);
            Assert.AreEqual(1, r.ResponsesPending);
            r.Events.Clear();
            var before = Run(r, Delay - 2);
            Assert.AreEqual(0, Count(before, HlEv.EnemySpawn), "nothing lands before the delay");
            var after = Run(r, 4);
            Assert.Greater(Count(after, HlEv.EnemySpawn), 0, "its first drop lands RespDelay after the splice");
            Assert.AreEqual(2, r.Wave); Assert.AreEqual(0, r.ResponsesPending);
        }

        [Test]
        public void EachSplice_LandsItsRowOnce_AndNoneLandsTheBoss()
        {
            var r = Dropped(New());
            var rows = new List<int>();
            for (int i = 0; i < r.RelaysPlaced; i++)
            {
                r.DevSpliceRelay(i, 0);
                foreach (var e in r.Events) if (e.Type == HlEv.SpliceResponse) rows.Add(e.A);
                r.DevSpliceRelay(i, 0);   // a spliced relay splices no more
                r.Events.Clear();
                Run(r, Delay + 2);
            }
            CollectionAssert.AreEqual(new[] { 2, 3, 4 }, rows.GetRange(0, Math.Min(3, rows.Count)), "splices 1 to 3: waves 2, 3 and 4's rosters, once each");
            Assert.AreEqual(Math.Min(3, r.RelaysPlaced), rows.Count);
            Assert.AreEqual(ExtractPhase.Approach, r.Phase, "the boss waits for the hack");
        }

        [Test]
        public void TheFirstResponse_IsWave2sRoster_OpeningWithItsTicks()
        {
            var r = Dropped(New());
            r.DevSpliceRelay(0, 0); r.Events.Clear();
            var ev = Run(r, Delay + 1);
            Assert.AreEqual(Roster(r, 2), r.Queue.Count + r.HeldCount + Count(ev, HlEv.EnemySpawn), "wave 2's roster");
            var first = ev.Find(e => e.Type == HlEv.EnemySpawn);
            Assert.AreEqual((int)EnemyKind.Tick, first.B, "it opens with its tick pack");
        }

        [Test]
        public void TheThirdResponse_LandsInThreeGroups()
        {
            var r = Dropped(New());
            r.DevSpliceRelay(0, 0); r.DevSpliceRelay(1, 0); r.Events.Clear();
            Run(r, Delay + 2); r.Queue.Clear(); r.Held.Clear(); r.ClearEnemies();
            r.DevSpliceRelay(2, 0);
            Run(r, Delay + 2);
            Assert.AreEqual(4, r.Wave);
            Assert.Greater(r.Held.Count, 0, "wave 4's later groups wait behind the first");
        }

        [Test]
        public void AResponse_Lands60To100mFromTheSplicer_TowardItsNextGoal()
        {
            var r = Dropped(New());
            var m = r.Mechs[0];
            r.DevSpliceRelay(0, 0);
            float ax = m.X, az = m.Z, gx = r.RespGX, gz = r.RespGZ;
            var call = r.Events.Find(e => e.Type == HlEv.SpliceResponse); r.Events.Clear();
            float ux = call.X - ax, uz = call.Z - az, ul = (float)Math.Sqrt(ux * ux + uz * uz);
            var ev = Run(r, Delay + 6 * Hz);   // before the approach trickle (ApproachGrace after the drop)
            int landed = 0;
            foreach (var e in ev)
            {
                if (e.Type != HlEv.EnemySpawn || e.B == (int)EnemyKind.Sniper) continue;   // a sniper takes a rooftop perch in sight of its pilot
                float dx = e.X - ax, dz = e.Z - az, d = (float)Math.Sqrt(dx * dx + dz * dz);
                Assert.That(d, Is.InRange(RelayTune.RespLo - 8f, RelayTune.RespHi + 8f), "kind " + e.B);   // a tick pack spreads round its node
                if (ul > 1f && e.B != (int)EnemyKind.Tick) Assert.GreaterOrEqual((dx * ux + dz * uz) / (d * ul), RelayTune.RespCos - 1e-3f, "toward the next goal");
                landed++;
            }
            Assert.Greater(landed, 0);
        }

        [Test]
        public void TheHack_NeedsOnlyTheSplices_WithNoKill()
        {
            var r = Dropped(New());
            r.DevSpliceRelays();
            r.DevTeleport(r.Mechs[0], r.ExtractX, r.ExtractZ);
            var ev = Run(r, 4 * Hz, GodFreeze, use: true);
            Assert.GreaterOrEqual(r.Phase, ExtractPhase.Boss, "activated");
            Assert.AreEqual(0, Count(ev, HlEv.EnemyKilled), "with no kill");
        }

        [Test]
        public void AHackRightAfterTheThirdSplice_CancelsTheUnlandedResponses_AndWave5StaysInItsCap()
        {
            var r = Dropped(New());
            r.DevSpliceRelays();
            Run(r, Delay + 3 * Hz);   // wave 4's first group is dropping
            r.DevTeleport(r.Mechs[0], r.ExtractX, r.ExtractZ);
            var ev = Run(r, 3 * Hz, GodFreeze, use: true);
            Assert.GreaterOrEqual(r.Phase, ExtractPhase.Boss, "activated");
            var cut = ev.Find(e => e.Type == HlEv.ResponseCancelled);
            Assert.AreEqual(HlEv.ResponseCancelled, cut.Type, "the unlanded response units were cancelled");
            Assert.Greater(cut.A, 0);
            Assert.AreEqual(0, r.ResponsesPending);
            int start = r.Wave5Minors(), cap = Math.Max(r.Wave5CapNow, start);
            for (int t = 0; t < 30 * Hz && r.State == RaidState.Playing; t++)
            {
                r.Step(In(r, GodFreeze)); r.Events.Clear();
                Assert.LessOrEqual(r.Wave5Minors(), cap, "tick " + r.Tick + ": the living responses count inside wave 5's cap");
            }
        }

        [Test]
        public void TheApproachTrickle_RunsFromApproachGraceAfterTheDrop()
        {
            var r = Dropped(New(2));   // GDD-D226 (1): alert 1 waits for the first splice (HardlightUplinkEaseTests)
            int Trickle() { int n = 0; foreach (var e in r.Enemies) if (e.Alive && e.Trickle && !e.Crack && !e.Relay) n++; return n; }
            Run(r, (int)((r.Rules.ApproachGrace - 1.5f) * Hz));
            Assert.AreEqual(0, Trickle(), "nothing before the grace");
            Run(r, 2 * Hz);
            Assert.Greater(Trickle(), 0, "the trickle starts ApproachGrace after the drop");
        }

        [Test]
        public void Crackdown_RunsItsFullTierTable_FromTheDrop()
        {
            var rules = RulesProfile.Default.With(p => p.CrackStart = HlTune.CrackTierAt(3));   // tier 3: up to 4 patrol units alive
            var r = New(1, 1, rules);
            Run(r, 2);
            Assert.IsFalse(r.PreClimax, "no pre-climax cap in an Uplink raid");
            int most = 0;
            for (int t = 0; t < 150 * Hz && r.State == RaidState.Playing; t++)
            {
                r.Step(In(r, God)); r.Events.Clear();
                int n = 0; foreach (var e in r.Enemies) if (e.Alive && e.Crack) n++;
                most = Math.Max(most, n);
            }
            Assert.Greater(most, HlTune.CrackWaveCap, "patrols past the old cap of 2 before any splice");
            Assert.AreEqual(0, r.RelaysSpliced);
        }

        [Test]
        public void Crackdown_CountsDouble_FromTheThirdSplice()
        {
            var r = Dropped(New());
            Assert.IsFalse(r.CrackdownLate, "the drop");
            r.DevSpliceRelay(0, 0); r.DevSpliceRelay(1, 0);
            Assert.IsFalse(r.CrackdownLate, "two splices");
            r.DevSpliceRelay(2, 0);
            Assert.IsTrue(r.CrackdownLate, "the third splice");
            int p0 = r.CrackdownPts; Run(r, Hz);
            Assert.AreEqual(p0 + HlTune.CrackPerSecond * HlTune.CrackLateMul, r.CrackdownPts, "a second weighs x2");
        }

        [Test]
        public void TheHunterCap_IsTheWalksFromTheThirdSplice()
        {
            var r = Dropped(New());
            Assert.AreEqual(HunterTune.CapEarly, r.HunterCap, "the drop");
            r.DevSpliceRelay(0, 0); r.DevSpliceRelay(1, 0);
            Assert.AreEqual(HunterTune.CapEarly, r.HunterCap, "two splices");
            r.DevSpliceRelay(2, 0);
            Assert.AreEqual(HunterTune.CapWalk, r.HunterCap, "the third splice");
        }

        // Review M1 (2026-11-30): a response never lands on or by a living mech, whoever walks or stands in its arc.
        static void NoDropNear(List<HlEvent> ev, Raid r, string who)
        {
            foreach (var e in ev)
            {
                if (e.Type != HlEv.EnemySpawn || e.B == (int)EnemyKind.Sniper) continue;   // a sniper takes its own rooftop perch
                foreach (var q in r.Mechs)
                {
                    float dx = e.X - q.X, dz = e.Z - q.Z;
                    Assert.GreaterOrEqual((float)Math.Sqrt(dx * dx + dz * dz), HlTune.SpawnNear - 4f, who + ": kind " + e.B + " by mech " + q.Idx);   // a tick pack spreads round its node
                }
            }
        }

        [Test]
        public void ASoloPilotWhoWalksIntoTheArc_GetsNoDropOnIt()
        {
            var r = Dropped(New());
            r.DevSpliceRelay(0, 0);
            var call = r.Events.Find(e => e.Type == HlEv.SpliceResponse); r.Events.Clear();
            r.DevTeleport(r.Mechs[0], call.X, call.Z);   // it dashed toward the next relay, into the arc
            var ev = Run(r, Delay + 6 * Hz);
            Assert.Greater(Count(ev, HlEv.EnemySpawn), 0, "the response landed");
            NoDropNear(ev, r, "solo");
        }

        [Test]
        public void APartnerStandingInTheArc_GetsNoDropOnIt()
        {
            var r = Dropped(New(1, 2));
            r.DevSpliceRelay(0, 0);
            var call = r.Events.Find(e => e.Type == HlEv.SpliceResponse); r.Events.Clear();
            r.DevTeleport(r.Mechs[1], call.X, call.Z);
            var ev = Run(r, Delay + 6 * Hz);
            Assert.Greater(Count(ev, HlEv.EnemySpawn), 0, "the response landed");
            NoDropNear(ev, r, "co-op");
        }

        [Test]
        public void ASpliceByPilot1_AnchorsAtPilot1()
        {
            var r = Dropped(New(1, 2));
            var g = r.Relays[0];
            r.DevTeleport(r.Mechs[1], g.X, g.Z, g.Floor);
            float x = r.Mechs[1].X, z = r.Mechs[1].Z;
            r.DevSpliceRelay(0, 1);
            Run(r, Delay + 1);
            Assert.IsTrue(r.RespOn, "the response is landing");
            Assert.AreEqual(x, r.RespAX, 1e-4f); Assert.AreEqual(z, r.RespAZ, 1e-4f);
        }

        [Test]
        public void TheLastTwoOfARoster_AreMarked()
        {
            var r = Dropped(New());
            r.DevSpliceRelay(0, 0);
            Run(r, Delay + 15 * Hz);   // wave 2's roster has landed (frozen, nobody fights)
            Assert.AreEqual(0, r.Unlanded);
            var wave = new List<Enemy>(); foreach (var e in r.Enemies) if (Raid.isWaveUnit(e)) wave.Add(e);
            Assume.That(wave.Count > HlTune.MarkLast, "more than two landed");
            foreach (var e in wave) Assert.IsFalse(e.Marked, "not while more than two are left");
            for (int i = HlTune.MarkLast; i < wave.Count; i++) { wave[i].LastBy = 0; r.DevKill(wave[i]); }
            Run(r, 1);
            for (int i = 0; i < HlTune.MarkLast; i++) Assert.IsTrue(wave[i].Marked, "the last two close in");
        }

        [Test]
        public void ARosterThatDragsOn_IsMarkedAfterCloseInAfter()
        {
            var r = Dropped(New()); var m = r.Mechs[0];
            r.Wave = 1;
            var far = new List<Enemy>();
            for (int i = 0; i < 4; i++)
            {
                var e = r.SpawnAt(EnemyKind.Drone, false, m.X + 200 + 3 * i, m.Z + 200); e.Dropping = false; far.Add(e);
            }
            Run(r, (int)((HlTune.CloseInAfter - 2f) * Hz));
            foreach (var e in far) Assert.IsFalse(e.Marked, "not yet: more than two are left and the tail is young");
            Run(r, 4 * Hz);
            foreach (var e in far) Assert.IsTrue(e.Marked, "every straggler is marked so it closes in");
        }

        [Test]
        public void EachResponse_PlansItsOwnPods()
        {
            var r = Dropped(New());
            int before = r.PodsDue;
            r.DevSpliceRelay(0, 0);
            Run(r, Delay + 1);
            Assert.Greater(r.PodsDue, before, "the response's pods join the ones still due");
        }

        [Test]
        public void TheFoundryUplink_RunsSpliceResponsesToo()
        {
            var r = Dropped(Foundry());
            Assert.AreEqual(ExtractPhase.Approach, r.Phase);
            r.DevSpliceRelay(0, 0);
            var call = r.Events.Find(e => e.Type == HlEv.SpliceResponse);
            Assert.AreEqual(2, call.A); Assert.AreEqual(1, r.ResponsesPending);
            Run(r, Delay + 2);
            Assert.AreEqual(2, r.Wave);
        }

        [Test]
        public void ALiberation_KeepsItsCountedWaves()
        {
            var r = new Raid(RaidSpec.Liberation(1), 77, 1);
            Assert.IsFalse(r.Responses);
            Run(r, 2);
            Assert.AreEqual(ExtractPhase.Waves, r.Phase);
        }
    }
}
