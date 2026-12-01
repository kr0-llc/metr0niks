using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D208 Liberation (S1, RaidLiberation): hold the Undercity's zone through five waves. Engine-free, one rule per test. The enemies are
    // frozen (Dev.Freeze: a drop still lands) and the mechs god-moded unless a test says otherwise, so a rule is read without a fight in the way.
    public class HardlightLiberationTests
    {
        const float Dt = 1f / 60f;

        static Raid Lib(int players = 1, int alert = 1, int seed = 77)
        {
            var r = new Raid(RaidSpec.Liberation(alert), seed, players);
            r.Dev.God = true; r.Dev.Freeze = true;
            return r;
        }

        static List<HlEvent> Run(Raid r, float secs, PilotInput[] inp = null, Action<Raid> each = null)
        {
            var seen = new List<HlEvent>();
            inp = inp ?? new PilotInput[r.Mechs.Count];
            int n = (int)Math.Round(secs * 60f);
            for (int t = 0; t < n && r.State == RaidState.Playing; t++)
            {
                r.Step(inp);
                seen.AddRange(r.Events); r.Events.Clear();
                each?.Invoke(r);
            }
            return seen;
        }

        static void InZone(Raid r, Mech m) => r.DevTeleport(m, r.LibX, r.LibZ, r.LibY);
        static void OutOfZone(Raid r, Mech m) => r.DevTeleport(m, r.LibX - r.LibR - 20f, r.LibZ, null);
        static int Count(List<HlEvent> ev, HlEv t) { int n = 0; foreach (var e in ev) if (e.Type == t) n++; return n; }
        static float D(float ax, float az, float bx, float bz) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));

        // Every wave kills itself once landed (dev kills each second) while the mechs stand in the zone: the whole mission, played.
        static List<HlEvent> PlayOut(Raid r, float secs = 400f)
        {
            foreach (var m in r.Mechs) InZone(r, m);
            int k = 0;
            return Run(r, secs, null, x => { if (++k % 60 == 0 && !x.Liberated) foreach (var e in x.Enemies.ToArray()) if (e.Alive && !e.Dropping) x.DevKill(e); });
        }

        static Raid played; static List<HlEvent> playedEv;
        static List<HlEvent> Played() { if (played == null) { played = Lib(); played.DevLibCamBreak(); playedEv = PlayOut(played); } return playedEv; }   // GDD-D214: the cameras down first (HardlightLibCameraTests has the rule)

        // ---- the spec and the map

        [Test] public void TheSpec_IsKindLiberation_OnTheUndercity_AndRoundTripsTheWire()
        {
            var s = RaidSpec.Liberation(3);
            Assert.AreEqual(RaidKind.Liberation, s.Kind); Assert.AreEqual(ProfileId.Undercity, s.Profile); Assert.AreEqual(3, s.Alert); Assert.IsFalse(s.IsPlain);
            var b = s.WireBytes(); var w = RaidSpec.FromWire(3, b[0], b[1], b[2], b[3]);
            Assert.IsNotNull(w); Assert.AreEqual(RaidKind.Liberation, w.Kind);
            Assert.IsNull(RaidSpec.FromWire(1, (byte)(RaidKind.Liberation + 1), b[1], b[2], b[3]), "a newer kind is refused");
        }

        [Test] public void TheZone_IsTheMapsMark_25Metres()
        {
            var r = Lib();
            Assert.IsTrue(r.HasLibZone); Assert.AreEqual(25f, r.LibR); Assert.AreEqual(160.5f, r.LibX); Assert.AreEqual(205.5f, r.LibZ);
        }

        [Test] public void TheMechs_DropIn60To90Metres_FromTheZonesEdge()
        {
            var r = Lib(2);
            foreach (var m in r.Mechs) Assert.That(D(m.X, m.Z, r.LibX, r.LibZ) - r.LibR, Is.InRange(60f, 90f), "mech " + m.Idx);
        }

        [Test] public void ALiberation_HasNoRelays()
        {
            var r = Lib(); Run(r, 1f);
            Assert.AreEqual(0, r.Relays.Count); Assert.IsFalse(r.RelaysLocked);
        }

        // ---- the waves

        [Test] public void AnEliteComes_OnWaves3And5_AtAlerts1And3_AndNoWaveHoldsABoss()
        {
            foreach (int alert in new[] { 1, 3 })
            {
                var r = Lib(1, alert);
                Assert.AreEqual(5, r.Rules.Waves.Length);
                for (int n = 1; n <= 5; n++)
                {
                    WaveTable.Counts(r.Rules, n, alert, null, out _, out _, out int elites);
                    Assert.AreEqual(n == 3 || n == 5 ? 1 : 0, elites, $"alert {alert} wave {n}");
                    Assert.IsFalse(WaveTable.HasBoss(r.Rules, n, alert), $"alert {alert} wave {n}: no boss");
                }
            }
        }

        [Test] public void Wave5_IsWave4_PlusAnEliteAndASniper()
        {
            var r = Lib();
            var w4 = r.Rules.Waves[3]; var w5 = r.Rules.Waves[4]; var r4 = r.Rules.Roster[3]; var r5 = r.Rules.Roster[4];
            CollectionAssert.AreEqual(new[] { w4[0], w4[1], w4[2] + 1 }, w5);
            CollectionAssert.AreEqual(new[] { r4[0] + 1, r4[1], r4[2] }, r5);
        }

        [Test] public void Wave5_KillCount_IsItsRoster()
        {
            var r = Lib(); r.DevLibJump(5);
            int roster = 0; foreach (var k in r.Queue) roster++; foreach (var k in r.Held) if (k != 255) roster++;
            Assert.AreEqual(roster, r.WaveQuota); Assert.Greater(roster, 0);
            bool elite = false; foreach (var k in r.Queue) if (k == 2) elite = true; foreach (var k in r.Held) if (k == 2) elite = true;
            Assert.IsTrue(elite, "wave 5 carries its Elite");
            Assert.IsTrue(r.KillWave, "wave 5 ends on its kill count");
        }

        // GDD-D242 (4): 12 s (was 20)
        [Test] public void Wave1_IsCalled_12SecondsAfterTheDrop_WithNobodyInTheZone()
        {
            var r = Lib();
            Assert.AreEqual(12f, LibTune.StartAfter);
            var ev = Run(r, 11.9f); Assert.AreEqual(0, Count(ev, HlEv.LibIncoming));
            ev = Run(r, 0.2f); Assert.AreEqual(1, Count(ev, HlEv.LibIncoming));
        }

        [Test] public void Wave1_IsCalled_OnTheFirstZoneEntry()
        {
            var r = Lib(); Run(r, 2f); InZone(r, r.Mechs[0]);
            var ev = Run(r, 0.1f);
            Assert.AreEqual(1, Count(ev, HlEv.LibIncoming)); Assert.IsTrue(r.LibStarted);
        }

        [Test] public void AWave_Lands3Seconds_AfterItIsCalled()
        {
            int called = -1, landed = -1;
            var ev = Played();
            for (int i = 0; i < ev.Count; i++)
            {
                if (ev[i].Type == HlEv.LibIncoming && called < 0) called = i;
                if (ev[i].Type == HlEv.WaveStart && landed < 0) landed = i;
            }
            Assert.That(called, Is.GreaterThanOrEqualTo(0)); Assert.Greater(landed, called);
            Assert.AreEqual(LibTune.CallAhead, ev[called].V);
            // the tick gap: replay the start of a fresh raid and count ticks between the call and the wave
            var q = Lib(); InZone(q, q.Mechs[0]); int tc = -1, tw = -1;
            for (int t = 0; t < 600 && tw < 0; t++) { q.Step(new PilotInput[1]); foreach (var e in q.Events) { if (e.Type == HlEv.LibIncoming) tc = q.Tick; if (e.Type == HlEv.WaveStart) tw = q.Tick; } q.Events.Clear(); }
            Assert.AreEqual(Math.Round(LibTune.CallAhead * 60), tw - tc);
        }

        [Test] public void EachWave_IsCalledFromAnotherSector_ThanTheLast()
        {
            var ev = Played(); int last = -1, calls = 0;
            foreach (var e in ev)
            {
                if (e.Type != HlEv.LibIncoming) continue;
                calls++;
                Assert.That(e.B, Is.InRange(0, 2)); Assert.AreNotEqual(last, e.B, "wave " + e.A); last = e.B;
            }
            Assert.AreEqual(5, calls);
        }

        [Test] public void WaveUnits_Land55To80Metres_FromTheZone_InTheCalledSector()
        {
            var r = Lib(); InZone(r, r.Mechs[0]); int sector = -1, n = 0, inSector = 0; string miss = "";
            foreach (var e in Run(r, 12f))
            {
                if (e.Type == HlEv.LibIncoming) sector = e.B;
                if (e.Type != HlEv.EnemySpawn) continue;
                n++; Assert.That(D(e.X, e.Z, r.LibX, r.LibZ), Is.InRange(LibTune.RingLo - 1f, LibTune.RingHi + 1f));
                if (r.SectorOf(e.X, e.Z) == sector) inSector++; else miss += $" kind {e.B} at {e.X},{e.Z} sector {r.SectorOf(e.X, e.Z)} called {sector};";
            }
            Assert.Greater(n, 0); Assert.AreEqual(n, inSector, "every wave-1 unit in its called sector:" + miss);
        }

        // ---- the fill

        [Test] public void TheFill_RunsAtTheShareOfLivingMechsInside()
        {
            var solo = Lib(); solo.DevLibJump(1); InZone(solo, solo.Mechs[0]);
            Run(solo, 6f);
            Assert.AreEqual(6f / 100f, solo.LibFill, 0.002f, "solo: 20 s a segment (GDD-D227)");
            var pair = Lib(2); pair.DevLibJump(1); InZone(pair, pair.Mechs[0]); OutOfZone(pair, pair.Mechs[1]);
            Run(pair, 6f);
            Assert.AreEqual(3f / 100f, pair.LibFill, 0.002f, "one of two inside: half the rate");
        }

        [Test] public void GDD_D227_TheFillTakes100s_AndWavesLand55To80m_OutsideTheCameras()
        {
            Assert.AreEqual(20f, LibTune.SegmentTime); Assert.AreEqual(100f, LibTune.SegmentTime * LibTune.Segments, "100 s in all");
            Assert.AreEqual(55f, LibTune.RingLo); Assert.AreEqual(80f, LibTune.RingHi);
            var r = Lib();
            foreach (var c in r.LibCameras) Assert.Less(D(c.X, c.Z, r.LibX, r.LibZ), LibTune.RingLo, "every State camera stands inside the landing ring");
        }

        [Test] public void TheFill_Pauses_WithNobodyInside()
        {
            var r = Lib(); r.DevLibJump(1); OutOfZone(r, r.Mechs[0]);
            Run(r, 5f);
            Assert.AreEqual(0f, r.LibFill);
        }

        [Test] public void TheFill_NeverDrains()
        {
            var r = Lib(); r.DevLibJump(1); InZone(r, r.Mechs[0]); Run(r, 5f);
            float f = r.LibFill; OutOfZone(r, r.Mechs[0]); Run(r, 10f);
            Assert.AreEqual(f, r.LibFill);
        }

        [Test] public void TheFill_StopsAtTheWavesSegmentEnd()
        {
            var r = Lib(); r.DevLibJump(1); InZone(r, r.Mechs[0]);
            Run(r, 40f);
            Assert.AreEqual(0.2f, r.LibFill, 1e-5f, "wave 1 fills one segment only");
            Assert.AreEqual(0, r.LibWavesEnded, "its units still stand (frozen, far out)");
        }

        [Test] public void AWaveUnitOnTheGround_ContestsTheZone_AndHoldsTheFill()
        {
            var r = Lib(); r.DevLibJump(1); InZone(r, r.Mechs[0]);
            var w = r.SpawnAt(EnemyKind.Walker, false, r.LibX + 5f, r.LibZ + 5f);
            var ev = Run(r, 2f);   // it lands
            Assert.AreEqual(1, Count(ev, HlEv.LibContested), "the hold says so once");
            float f = r.LibFill;
            Run(r, 3f);
            Assert.AreEqual(f, r.LibFill, "held while it stands inside");
            Assert.IsTrue(r.LibHeld); Assert.IsTrue(r.LibContests(w));
        }

        [Test] public void AParkedUnitInside_StopsContestingAfter15Seconds_SoTheFillGoesOn()
        {
            var r = Lib(); r.DevLibJump(1); InZone(r, r.Mechs[0]);
            var b = r.SpawnAt(EnemyKind.Bulwark, false, r.LibX + 6f, r.LibZ);   // frozen: a Bulwark parked in the square
            Run(r, 2f);
            Assert.IsTrue(r.LibContests(b));
            float f = r.LibFill;
            Run(r, LibTune.ContestFor + 1f);
            Assert.IsFalse(r.LibContests(b), "past ContestFor it no longer contests");
            Assert.AreEqual(LibTune.ContestFor, b.LibIn, 0.05f);
            float g = r.LibFill; Run(r, 3f);
            Assert.Greater(r.LibFill, g, "the fill goes on with it still standing there"); Assert.Greater(g, f - 1e-6f);
        }

        [Test] public void ACrackdownPatrolInside_HoldsTheFill_ThenLetsGoAfter15Seconds()   // review M1, kr0's correction: patrols contest like any ground unit
        {
            var r = Lib(); r.DevLibJump(1); InZone(r, r.Mechs[0]);
            var p = r.SpawnAt(EnemyKind.Walker, false, r.LibX + 5f, r.LibZ); p.Trickle = true; p.Crack = true;
            Run(r, 2f);
            Assert.IsTrue(r.LibContests(p)); Assert.IsTrue(r.LibHeld);
            float f = r.LibFill; Run(r, 3f);
            Assert.AreEqual(f, r.LibFill, "held while the patrol stands inside");
            Run(r, LibTune.ContestFor);
            Assert.IsFalse(r.LibContests(p), "past ContestFor it lets go");
            float g = r.LibFill; Run(r, 2f);
            Assert.Greater(r.LibFill, g);
        }

        [Test] public void ASpilledWaveUnitInside_HoldsTheFill()
        {
            var r = Lib(); r.DevLibJump(1); InZone(r, r.Mechs[0]);
            var w = r.SpawnAt(EnemyKind.Walker, false, r.LibX + 5f, r.LibZ); w.Spill = true;
            Run(r, 2f);
            Assert.IsTrue(r.LibContests(w)); Assert.IsTrue(r.LibHeld);
            float f = r.LibFill; Run(r, 2f);
            Assert.AreEqual(f, r.LibFill);
        }

        [Test] public void PatrolKills_CountTowardTheWavesKillCount()
        {
            var r = Lib(); r.DevLibJump(1); Run(r, 0.5f);
            int k = r.WaveKills;
            var m = r.Mechs[0]; var p = r.SpawnAt(EnemyKind.Walker, false, m.X + 12f, m.Z); p.Trickle = true; p.Crack = true;   // by the mech: inside the patrol leash
            Run(r, 2f); Assert.IsTrue(p.Alive); r.DevKill(p);
            Assert.AreEqual(k + 1, r.WaveKills);
        }

        [Test] public void TheHash_MovesWithTheFillAndAUnitsContestClock()
        {
            var r = Lib(); r.DevLibJump(1); Run(r, 0.5f);
            ulong a = r.StateHash();
            r.DevLibFill(0.1f); ulong b = r.StateHash(); Assert.AreNotEqual(a, b, "the fill");
            r.Enemies[0].LibIn = 3f; Assert.AreNotEqual(b, r.StateHash(), "a unit's contest clock");
        }

        [Test] public void ALatchedTick_NeverContests_AndAFreeTickOnTheGroundDoes()
        {
            var r = Lib(); r.DevLibJump(1); InZone(r, r.Mechs[0]);
            var t = r.SpawnAt(EnemyKind.Tick, false, r.LibX + 4f, r.LibZ);
            Run(r, 2f);
            Assert.IsTrue(r.LibContests(t), "a free tick standing inside contests");
            t.Latch = 0;
            Assert.IsFalse(r.LibContests(t), "latched on a mech it never contests");
        }

        [Test] public void AnAirDrone_NeverContests()
        {
            var r = Lib(); r.DevLibJump(1); InZone(r, r.Mechs[0]);
            var d = r.SpawnAt(EnemyKind.Drone, false, r.LibX + 4f, r.LibZ);
            Run(r, 2f);
            Assert.IsFalse(r.LibContests(d)); Assert.AreEqual(0, r.LibContesting);
        }

        // ---- the gate: kills AND a full segment

        [Test] public void AWave_DoesNotEnd_OnItsKillsAlone()
        {
            var r = Lib(); r.DevLibJump(1); OutOfZone(r, r.Mechs[0]);
            Run(r, 6f); foreach (var e in r.Enemies.ToArray()) r.DevKill(e); Run(r, 2f);
            Assert.IsTrue(r.LibWaveCleared, "its kills are met"); Assert.AreEqual(0, r.LibWavesEnded, "but segment 1 is empty");
        }

        [Test] public void AWave_DoesNotEnd_OnAFullSegmentAlone()
        {
            var r = Lib(); r.DevLibJump(1); Run(r, 6f);
            r.DevLibFill(0.2f); Run(r, 2f);
            Assert.IsFalse(r.LibWaveCleared); Assert.AreEqual(0, r.LibWavesEnded, "its units still stand");
        }

        // GDD-D242 (4): a 5 s breather after waves 1 and 2
        [Test] public void AWave_Ends_OnItsKillsAndAFullSegment_ThenAFiveSecondBreather_AfterWave1()
        {
            var r = Lib(); r.DevLibJump(1); Run(r, 8f);
            r.DevLibFill(0.2f); foreach (var e in r.Enemies.ToArray()) r.DevKill(e);
            var ev = Run(r, 0.1f);
            Assert.AreEqual(1, r.LibWavesEnded); Assert.AreEqual(1, Count(ev, HlEv.LibWave)); Assert.AreEqual(1, Count(ev, HlEv.WaveCleared));
            Assert.AreEqual(5f, LibTune.EarlyBreather); Assert.AreEqual(LibTune.EarlyBreather, r.Breather, 0.2f);
            ev = Run(r, LibTune.EarlyBreather + 0.1f);
            Assert.AreEqual(1, Count(ev, HlEv.LibIncoming)); Assert.AreEqual(1, Count(ev, HlEv.WaveStart)); Assert.AreEqual(2, r.Wave);
        }

        [Test] public void TheBreather_AfterWave2_IsFiveSeconds()
        {
            var r = Lib(); r.DevLibJump(2); Run(r, 10f);
            r.DevLibFill(0.4f); foreach (var e in r.Enemies.ToArray()) r.DevKill(e);
            Run(r, 0.1f);
            Assert.AreEqual(2, r.LibWavesEnded); Assert.AreEqual(LibTune.EarlyBreather, r.Breather, 0.2f);
        }

        [Test] public void TheBreather_FromWave3_IsEightSeconds()
        {
            var r = Lib(); r.DevLibJump(3); Run(r, 12f);
            r.DevLibFill(0.6f); foreach (var e in r.Enemies.ToArray()) r.DevKill(e);
            Run(r, 0.1f);
            Assert.AreEqual(3, r.LibWavesEnded); Assert.AreEqual(8f, LibTune.Breather); Assert.AreEqual(LibTune.Breather, r.Breather, 0.2f);
        }

        // ---- GDD-D242: First Light's waves 1 and 2 teach one thing each (a Liberation's own rows; the Uplink's table is untouched)

        [Test] public void LiberationWave1_IsFourDrones_NoWalker_NoTicks()
        {
            var r = Lib();
            CollectionAssert.AreEqual(new[] { 4, 0, 0 }, r.Rules.Waves[0]); CollectionAssert.AreEqual(new[] { 0, 0, 0 }, r.Rules.Roster[0]);
            WaveTable.Counts(r.Rules, 1, 1, null, out int d, out int w, out int el); WaveTable.Roster(r.Rules, 1, 1, out int sn, out int t, out int bu);
            Assert.AreEqual(4, d); Assert.AreEqual(0, w + el + sn + t + bu);
        }

        [Test] public void LiberationWave2_IsFourDronesAndTwoWalkers_NoTicks()
        {
            var r = Lib();
            WaveTable.Counts(r.Rules, 2, 1, null, out int d, out int w, out int el); WaveTable.Roster(r.Rules, 2, 1, out int sn, out int t, out int bu);
            Assert.AreEqual(4, d); Assert.AreEqual(2, w); Assert.AreEqual(0, el + sn + t + bu);
        }

        [Test] public void Wave1_Drops_ItsFourDrones()
        {
            var r = Lib(); r.DevLibJump(1);
            Assert.AreEqual(4, r.Queue.Count + r.HeldCount); foreach (var k in r.Queue) Assert.AreEqual(0, k, "drones only");
        }

        [Test] public void Wave1Drones_HoldFire_TheOpeningGrace_AfterLanding()
        {
            var r = Lib(); r.DevLibJump(1);
            Enemy landed = null;
            for (int t = 0; t < 20 * 60 && landed == null; t++)
            {
                Run(r, 1f / 60f);
                foreach (var e in r.Enemies) if (e.Kind == EnemyKind.Drone && !e.Dropping) { landed = e; break; }
            }
            Assert.IsNotNull(landed);
            Assert.AreEqual(4f, HlTune.OpeningGrace);
            Assert.GreaterOrEqual(landed.Cd, HlTune.OpeningGrace - 0.05f, "its first orb waits 4 s");
        }

        [Test] public void TheUplinksSharedTable_IsUnchanged()
        {
            var p = RulesProfile.Default;
            CollectionAssert.AreEqual(new[] { 2, 1, 0 }, p.Waves[0]); CollectionAssert.AreEqual(new[] { 2, 1, 0 }, p.Waves[1]);
            CollectionAssert.AreEqual(new[] { 0, 0, 0 }, p.Roster[0]); CollectionAssert.AreEqual(new[] { 0, 3, 0 }, p.Roster[1], "the first splice response keeps its tick pack");
            Assert.AreEqual(2, WaveTable.FirstTickWave(p));
        }

        [Test] public void TheFirstTicks_InALiberation_AreWave3s_AndOpenIt()
        {
            var r = Lib();
            Assert.AreEqual(3, WaveTable.FirstTickWave(r.Rules));
            r.DevLibJump(3);
            Assert.AreEqual(4, r.Queue[0], "wave 3 opens with its tick pack");
        }

        [Test] public void APlayedLiberation_LandsItsFirstTick_InWave3()
        {
            int wave = 0, first = -1;
            foreach (var e in Played())
            {
                if (e.Type == HlEv.WaveStart) wave = e.A;
                if (e.Type == HlEv.EnemySpawn && e.B == (int)EnemyKind.Tick && first < 0) first = wave;
            }
            Assert.AreEqual(3, first);
        }

        // ---- LIBERATED, the bounty and the extract

        [Test] public void TheExtract_OpensOnlyAt100Percent_WithWave5Ended()
        {
            var r = Lib(); r.DevLibCamBreak(); r.DevLibJump(5); r.DevLibFill(1f); Run(r, 2f);
            Assert.IsFalse(r.Liberated); Assert.IsFalse(r.Choosing, "wave 5's kills are not met");
            var ev = PlayOut(r, 120f);
            Assert.IsTrue(r.Liberated); Assert.AreEqual(1, Count(ev, HlEv.Liberated)); Assert.AreEqual(1, Count(ev, HlEv.ChooseStart));
        }

        [Test] public void Wave4Ended_At80Percent_IsNotLiberated()
        {
            var r = Lib(); r.DevLibJump(4); r.DevLibFill(0.8f); var ev = PlayOut(r, 40f);
            Assert.AreEqual(4, r.LibWavesEnded); Assert.IsFalse(r.Liberated); Assert.AreEqual(0, Count(ev, HlEv.Liberated));
        }

        [Test] public void TheBounty_Is30TimesTheAlertsScrapScale_ToEveryLivingPilot_Once()
        {
            foreach (int alert in new[] { 1, 3 })
            {
                var r = Lib(2, alert); r.DevLibCamBreak(); r.DevLibJump(5); r.DevLibFill(1f);
                r.Mechs[1].Dead = true;
                int[] before = { r.Mechs[0].Scrap, r.Mechs[1].Scrap };
                int expect = (int)Math.Floor(30 * LevelScale.Scrap(r.Rules, alert) + 0.5f);
                var ev = Run(r, 120f, null, x => { if (!x.Liberated) foreach (var e in x.Enemies.ToArray()) if (e.Alive && !e.Dropping) x.DevKill(e); before[0] = x.Liberated ? before[0] : x.Mechs[0].Scrap; });
                Assert.IsTrue(r.Liberated, "alert " + alert);
                Assert.AreEqual(expect, r.LibBounty, "alert " + alert);
                Assert.AreEqual(1, Count(ev, HlEv.Liberated));
                foreach (var e in ev) if (e.Type == HlEv.Liberated) { Assert.AreEqual(expect, e.A); Assert.AreEqual(1, e.B, "only the living pilot"); }
            }
        }

        [Test] public void TheBountyLandsInMissionScrap_OnTheLiberatedTick()
        {
            var r = Lib(); r.DevLibCamBreak(); r.DevLibJump(5); r.DevLibFill(1f); int scrapBefore = 0;
            Run(r, 120f, null, x => { if (!x.Liberated) { foreach (var e in x.Enemies.ToArray()) if (e.Alive && !e.Dropping) x.DevKill(e); scrapBefore = x.Mechs[0].Scrap; } });
            Assert.IsTrue(r.Liberated);
            Assert.GreaterOrEqual(r.Mechs[0].Scrap - scrapBefore, r.LibBounty);
        }

        [Test] public void NoPatrolLands_OnceLiberated()
        {
            var r = Lib(); r.DevLibCamBreak(); r.DevLibJump(5); r.DevLibFill(1f); r.DevCrackdown(20000);
            Run(r, 120f, null, x => { if (!x.Liberated) foreach (var e in x.Enemies.ToArray()) if (e.Alive && !e.Dropping) x.DevKill(e); });
            Assert.IsTrue(r.Liberated);
            var ev = Run(r, 5f);
            Assert.AreEqual(0, Count(ev, HlEv.CrackdownDrop));
        }

        [Test] public void TheExtract_AfterLiberated_ResetsTheOpsCrackdown()
        {
            var r = Lib(); r.DevLibCamBreak(); r.DevLibJump(5); r.DevLibFill(1f); r.DevCrackdown(3000);
            for (int t = 0; t < 120 * 60 && !r.Liberated; t++) { r.Step(new PilotInput[1]); r.Events.Clear(); if (t % 60 == 0) foreach (var e in r.Enemies.ToArray()) if (e.Alive && !e.Dropping) r.DevKill(e); }
            Assert.IsTrue(r.Liberated); Assert.IsTrue(r.Choosing, "the Extract prompt is open");
            var go = new PilotInput[1]; go[0].Buttons = PilotInput.Extract;
            Run(r, 0.1f, go);
            Assert.AreEqual(RaidState.Extracted, r.State); Assert.IsTrue(r.CrackdownResets);
            Ops.BuildEverything(); Stops.ChapelOnly();
            try
            {
                var c = new Campaign(CampaignSave.NewCampaign(7), RulesProfile.Default); c.Progress.Take(1); Assert.IsNull(c.StartOp(2, 77)); c.Progress.Crack = 2400;
                Assert.IsTrue(c.EndCrack(2, r.CrackdownPts, r.CrackdownResets)); Assert.AreEqual(0, c.Progress.Crack, "a Liberation's extract starts the op's meter over");
                c.Progress.Crack = 2400; Assert.IsTrue(c.EndCrack(2, 100)); Assert.AreEqual(2400, c.Progress.Crack, "any other mission still never lowers it");
            }
            finally { Ops.ResetBuilt(); Stops.ResetBuilt(); }
        }

        // ---- the Crackdown and the vaults

        [Test] public void Crackdown_CountsDouble_FromWave4sEnd()
        {
            var r = Lib(); r.DevLibJump(4);
            Assert.IsFalse(r.CrackdownLate, "wave 4 in play");
            r.DevLibFill(0.8f); PlayOut(r, 30f);
            Assert.AreEqual(4, r.LibWavesEnded); Assert.IsTrue(r.CrackdownLate);
        }

        [Test] public void ThePatrolCap_HoldsUntilWave5Lands()
        {
            var r = Lib(); r.DevLibJump(4); Assert.IsTrue(r.PreClimax);
            r.DevLibJump(5); Assert.IsFalse(r.PreClimax);
        }

        [Test] public void OnlyTheBand2Vault_Opens()
        {
            var r = Lib(); Run(r, 0.1f);
            int band2 = 0;
            for (int i = 0; i < r.Vaults.Count; i++)
            {
                r.DevCrackVault(i);
                bool two = r.Vaults[i].Band == LibTune.VaultBand; if (two) band2++;
                Assert.AreEqual(two, r.Vaults[i].Cracked, $"vault {i} band {r.Vaults[i].Band}");
                Assert.AreEqual(!two, r.VaultShut(i));
            }
            Assert.AreEqual(1, band2, "the Undercity has one band-2 vault");
        }

        [Test] public void Pods_Land15To40Metres_FromTheZonesCentre()
        {
            var r = Lib(); Run(r, 0.1f);
            for (int i = 0; i < 6; i++)
            {
                int n = r.podNode(); Assert.GreaterOrEqual(n, 0);
                Assert.That(D(r.Nav.NX[n], r.Nav.NZ[n], r.LibX, r.LibZ), Is.InRange(LibTune.PodLo, LibTune.PodHi));
            }
        }

        // ---- the whole mission

        [Test] public void TheWholeMission_EndsLiberated_WithFiveWavesEnded()
        {
            var ev = Played();
            Assert.IsTrue(played.Liberated); Assert.AreEqual(5, played.LibWavesEnded); Assert.AreEqual(1f, played.LibFill, 1e-5f);
            Assert.AreEqual(5, Count(ev, HlEv.LibWave)); Assert.AreEqual(5, Count(ev, HlEv.LibSegment));
        }

        [Test] public void TheSameSeedAndInputs_GiveTheSameHash()
        {
            var a = Lib(2); var b = Lib(2);
            PlayOut(a, 30f); PlayOut(b, 30f);
            Assert.AreEqual(a.StateHash(), b.StateHash());
        }
    }
}
