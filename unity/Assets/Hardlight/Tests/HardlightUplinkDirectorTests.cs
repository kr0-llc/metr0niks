using System;
using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D228, D229 (Accepted, kr0 2026-11-30): the Uplink raid has no waves; the Uplink director (RaidDirector) lands a steady stream of State
    // units in groups from the drop until the hack, Risk of Rain 2's Combat Director adapted. One rule per test; driven by hand (god and freeze
    // keep the pilot alive and the units where they landed).
    public class HardlightUplinkDirectorTests
    {
        const int Hz = FixedClock.Hz;
        const byte GodFreeze = DevOps.Set | DevOps.God | DevOps.Freeze, God = DevOps.Set | DevOps.God;

        static Raid New(int alert = 1, int players = 1, RulesProfile rules = null) => new Raid(HlTune.Seed, players, true, HlTune.Seed, null, null, alert, null, rules);

        static PilotInput[] In(Raid r, byte dev, bool use = false)
        {
            var inp = new PilotInput[r.Mechs.Count];
            for (int i = 0; i < inp.Length; i++) { inp[i] = RaidFixtures.Idle(r.Mechs[i]); if (use) inp[i] = inp[i].WithUse(true); }
            inp[0] = inp[0].WithDev(dev, 0, 0);
            return inp;
        }

        static List<HlEvent> Run(Raid r, int ticks, byte dev = GodFreeze, bool use = false, Action<Raid, List<HlEvent>> each = null)
        {
            var ev = new List<HlEvent>();
            for (int t = 0; t < ticks && r.State == RaidState.Playing; t++)
            {
                r.Step(In(r, dev, use));
                each?.Invoke(r, r.Events);
                ev.AddRange(r.Events); r.Events.Clear();
            }
            return ev;
        }

        static int Stream(Raid r) { int n = 0; foreach (var e in r.Enemies) if (e.Alive && e.Stream != 0) n++; return n; }
        static int Count(List<HlEvent> ev, HlEv t) { int n = 0; foreach (var e in ev) if (e.Type == t) n++; return n; }
        static float D(float ax, float az, float bx, float bz) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));

        // ---- the drop and the opener

        [Test]
        public void TheDrop_LandsNoRoster()
        {
            var r = New(); var ev = Run(r, 3 * Hz);
            Assert.AreEqual(0, Count(ev, HlEv.EnemySpawn), "nothing lands at the drop");
            Assert.AreEqual(0, r.Queue.Count + r.Held.Count, "no roster waits");
            Assert.IsTrue(r.StreamOn, "the stream runs from the drop");
            Assert.AreEqual(1, r.UplinkStage);
        }

        [Test]
        public void Alert1_Opener_IsExactlyTwoDrones_InSightOfTheInsertion_AtFirstA1()
        {
            var r = New(); float ix = r.Mechs[0].X, iy = r.Mechs[0].Y, iz = r.Mechs[0].Z;
            Run(r, (int)(DirTune.FirstA1 * Hz) - 2);
            Assert.AreEqual(0, Stream(r), "no stream unit before FirstA1 (15 s or later)");
            var ev = Run(r, 3);
            var g = ev.Find(e => e.Type == HlEv.StreamGroup);
            Assert.AreEqual(HlEv.StreamGroup, g.Type); Assert.AreEqual(1f, g.Z2, "the opener"); Assert.AreEqual(2, g.B);
            Assert.AreEqual(2, Stream(r));
            foreach (var e in r.Enemies)
            {
                Assert.AreEqual(EnemyKind.Drone, e.Kind); Assert.AreEqual(2, e.Stream);
                float d = D(e.X, e.Z, ix, iz);
                Assert.That(d, Is.InRange(DirTune.OpenerLo - DirTune.Ring - 1f, DirTune.OpenerHi + DirTune.Ring + 1f));
            }
            Assert.IsTrue(r.Los(ix, iy + r.Move.EyeHeight, iz, g.X, g.Y + 2f, g.Z), "the spot is in sight of the insertion");
        }

        [Test]
        public void TheOpenersDrones_HoldFire_OpeningGrace()
        {
            var r = New(); Run(r, (int)(DirTune.FirstA1 * Hz) + 1);
            var landed = new List<Enemy>();
            Run(r, 4 * Hz, GodFreeze, false, (q, ev) => { foreach (var e in ev) if (e.Type == HlEv.EnemyLanded) foreach (var x in q.Enemies) if (x.Id == e.A) Assert.GreaterOrEqual(x.Cd, HlTune.OpeningGrace - 1e-3f, "holds fire"); });
        }

        [Test]
        public void FromAlert2_TheFirstAttempt_Is8sAfterTheDrop_AndNoOpener()
        {
            var r = New(2);
            Run(r, (int)(DirTune.FirstLater * Hz) - 2);
            Assert.AreEqual(0, Stream(r));
            var ev = Run(r, 3);
            var g = ev.Find(e => e.Type == HlEv.StreamGroup);
            Assert.AreEqual(HlEv.StreamGroup, g.Type); Assert.AreEqual(0f, g.Z2, "a card, not the opener");
        }

        // ---- the group

        [Test]
        public void AGroup_LandsInOneTick_AtOneSpot_UnderTheGroupCap()
        {
            var r = New(3);
            int groups = 0;
            Run(r, 90 * Hz, GodFreeze, false, (q, ev) =>
            {
                for (int i = 0; i < ev.Count; i++)
                {
                    if (ev[i].Type != HlEv.StreamGroup) continue;
                    groups++;
                    var g = ev[i];
                    Assert.LessOrEqual(g.B, DirTune.GroupCap(3));
                    int spawns = 0;
                    for (int k = 0; k < i; k++) if (ev[k].Type == HlEv.EnemySpawn) foreach (var e in q.Enemies) if (e.Id == ev[k].A && e.Stream != 0) { spawns++; Assert.LessOrEqual(D(e.X, e.Z, g.X, g.Z), DirTune.Ring + 0.6f, "on the ring round the spot"); }
                    Assert.AreEqual(g.B, spawns, "every unit lands the same tick");
                }
            });
            Assert.Greater(groups, 0);
        }

        [Test]
        public void WalkerGroups_HoldAtMost3_AndSnipersAndElites_LandAlone()
        {
            var r = New(5, 1, RulesProfile.Default.With(p => p.CrackStart = 2000));
            int seen = 0;
            Run(r, 180 * Hz, God, false, (q, ev) =>
            {
                foreach (var g in ev)
                {
                    if (g.Type != HlEv.StreamGroup) continue;
                    seen++;
                    if (g.A == (int)EnemyKind.Walker && g.Y2 == 0) Assert.LessOrEqual(g.B, DirTune.WalkersMax);
                    if (g.A == (int)EnemyKind.Sniper || g.Y2 == 1) Assert.AreEqual(1, g.B);
                }
            });
            Assert.Greater(seen, 0);
        }

        [Test]
        public void TooCheap_DropsDrones_OnceCreditsPass60()
        {
            var set = new int[4];
            int n = Raid.AffordableSet(61 * 1000000L, true, true, false, false, 5, false, false, set);
            Assert.AreEqual(1, n); Assert.AreEqual(1, set[0], "the walker alone");
            n = Raid.AffordableSet(60 * 1000000L, true, true, false, false, 5, false, false, set);
            Assert.AreEqual(2, n, "at 60 the drone still fits");
            n = Raid.AffordableSet(61 * 1000000L, true, false, false, false, 5, false, false, set);
            Assert.AreEqual(1, n); Assert.AreEqual(0, set[0], "never an empty set: the drone stays when it is all there is");
        }

        [Test]
        public void ThePick_IsWeightTimesCost_OverAThousandDraws()
        {
            var set = new int[4];
            int n = Raid.AffordableSet(100 * 1000000L, true, true, true, true, 5, false, false, set);
            Assert.AreEqual(3, n, "walker, sniper, Elite (the drone is too cheap)");
            int total = Raid.SetWeight(set, n);
            Assert.AreEqual(2 * 30 + 1 * 40 + 1 * 100, total);
            var c = new int[4]; var rng = new SplitMix(5);
            for (int i = 0; i < 1000; i++) c[Raid.PickCard(set, n, rng.Range(0, total))]++;
            Assert.That(c[3], Is.InRange(440, 560), "the Elite half the time"); Assert.That(c[1], Is.InRange(240, 360)); Assert.That(c[2], Is.InRange(150, 250));
        }

        [Test]
        public void AnEliteNeedsTwoRoom_AndOnlyOneStreamSniperOrEliteAlive()
        {
            var set = new int[4];
            int n = Raid.AffordableSet(100 * 1000000L, false, false, false, true, 1, false, false, set);
            Assert.AreEqual(0, n, "an Elite counts 2");
            n = Raid.AffordableSet(100 * 1000000L, false, false, true, true, 5, true, true, set);
            Assert.AreEqual(0, n, "one stream sniper and one stream Elite alive at most");
        }

        // ---- timing

        [Test]
        public void After_AGroup_TheNextAttemptIs6sLater()
        {
            var r = New();
            int at = -1;
            Run(r, (int)((DirTune.FirstA1 + 1f) * Hz), GodFreeze, false, (q, ev) => { foreach (var e in ev) if (e.Type == HlEv.StreamGroup && at < 0) at = q.Tick; });
            Assert.GreaterOrEqual(at, 0);
            Assert.AreEqual(at + (int)Math.Round(DirTune.AfterGroup * Hz), r.StreamNextTick);
        }

        [Test]
        public void After_AFailedAttempt_TheNextIs10sLater_AtAlert1()
        {
            var r = New();
            Run(r, (int)((DirTune.FirstA1 + DirTune.AfterGroup) * Hz) + 2);   // the opener filled the pilot's 2, so the next attempt finds no room
            Assert.AreEqual(1, r.StreamGroups, "no second group");
            int fail = (int)Math.Round((DirTune.FirstA1 + DirTune.AfterGroup) * Hz) + 1;
            Assert.That(r.StreamNextTick - fail, Is.InRange((int)(10f * Hz) - 1, (int)(10f * Hz) + 1));
        }

        [Test]
        public void TheFailureWait_Is10_8_6ByAlert()
        {
            Assert.AreEqual(10f, DirTune.AfterFail(1)); Assert.AreEqual(8f, DirTune.AfterFail(2)); Assert.AreEqual(6f, DirTune.AfterFail(3)); Assert.AreEqual(6f, DirTune.AfterFail(5));
        }

        // ---- credits

        [Test]
        public void TheBank_NeverPassesItsCap()
        {
            var r = New();
            Run(r, 120 * Hz, GodFreeze, false, (q, ev) => Assert.LessOrEqual(q.StreamCredits, q.StreamBankCap));
            Assert.AreEqual(DirTune.BankA1, r.StreamCredits, "a full pilot banks to the cap and no further");
        }

        [Test]
        public void CreditsSpent_NeverPassTheStartPlusTheCurve()
        {
            var r = New(3, 1, RulesProfile.Default.With(p => p.CrackStart = 900));
            Run(r, 150 * Hz, God, false, (q, ev) => Assert.LessOrEqual(q.StreamSpent, DirTune.StartLater + q.StreamEarned + 1e-6));
            Assert.Greater(r.StreamSpent, 0);
        }

        [Test]
        public void TheRate_GrowsWithCrackdownAlertAndPilots()
        {
            double Earned(Raid r) { Run(r, 10 * Hz); return r.StreamEarned; }
            double a1 = Earned(New()), a3 = Earned(New(3)), p2 = Earned(New(1, 2)), d = Earned(New(1, 1, RulesProfile.Default.With(p => p.CrackStart = 900)));
            Assert.AreEqual(1.0 * 10, a1, 0.3); Assert.AreEqual(1.5 * 10, a3, 0.3); Assert.AreEqual(1.5 * 10, p2, 0.3); Assert.AreEqual(2.0 * 10, d, 0.4);
        }

        // ---- the alive cap

        [Test]
        public void TheAliveCapTable_ByAlertAndSplices()
        {
            Assert.AreEqual(new[] { 2, 3, 4 }, new[] { DirTune.AliveCap(1, 0), DirTune.AliveCap(1, 1), DirTune.AliveCap(1, 2) });
            Assert.AreEqual(new[] { 3, 3, 4 }, new[] { DirTune.AliveCap(2, 0), DirTune.AliveCap(2, 1), DirTune.AliveCap(2, 2) });
            Assert.AreEqual(new[] { 3, 4, 5 }, new[] { DirTune.AliveCap(4, 0), DirTune.AliveCap(4, 1), DirTune.AliveCap(4, 2) });
        }

        [Test]
        public void CrackdownTier3_AddsOne_NeverPast5()
        {
            int tier3 = HlTune.CrackTierAt(3);
            Assert.AreEqual(3, New(1, 1, RulesProfile.Default.With(p => p.CrackStart = tier3)).Let(r => Run(r, 2)).StreamAliveCap);
            Assert.AreEqual(4, New(3, 1, RulesProfile.Default.With(p => p.CrackStart = tier3)).Let(r => Run(r, 2)).StreamAliveCap);
            var late = New(4, 1, RulesProfile.Default.With(p => p.CrackStart = tier3)); late.DevSpliceRelays(); Run(late, 2);
            Assert.AreEqual(5, late.StreamAliveCap, "3 + 2 + 1, capped at 5");
        }

        [Test]
        public void StreamUnitsAlive_NeverPassTheCap_AndAnEliteCountsTwo()
        {
            var r = New(5, 1, RulesProfile.Default.With(p => p.CrackStart = 3000));
            Run(r, 180 * Hz, GodFreeze, false, (q, ev) => Assert.LessOrEqual(q.StreamLoad(q.Mechs[0]), q.StreamAliveCap));
            foreach (var e in r.Enemies) if (e.Stream != 0 && e.Elite) { Assert.AreEqual(2, r.StreamLoad(r.Mechs[0]) - (Stream(r) - 1)); return; }
        }

        // ---- landing

        [Test]
        public void NoStreamUnit_LandsWithin30mOfAMech()
        {
            var r = New(3, 2);
            int n = 0;
            Run(r, 120 * Hz, God, false, (q, ev) =>
            {
                foreach (var g in ev)
                {
                    if (g.Type != HlEv.EnemySpawn) continue;
                    foreach (var e in q.Enemies) if (e.Id == g.A && e.Stream != 0)
                    {
                        n++;
                        foreach (var m in q.Mechs) if (!m.Dead) Assert.GreaterOrEqual(D(e.X, e.Z, m.X, m.Z), DirTune.LandMechClear - 0.6f, "stream unit " + e.Id);
                    }
                }
            });
            Assert.Greater(n, 0);
        }

        [Test]
        public void InCoop_TheTarget_IsTheMostRoom_TiesToTheLowerSlot()
        {
            var r = New(2, 2);
            var ev = Run(r, (int)(DirTune.FirstLater * Hz) + 2);
            var g = ev.Find(e => e.Type == HlEv.StreamGroup);
            Assert.AreEqual(0f, g.X2, "both empty: slot 0");
        }

        // ---- the splice response hold

        [Test]
        public void ASplice_HoldsTheStreamOffItsSplicer_AndNoCreditAccrues()
        {
            var r = New(2); Run(r, 2);
            r.DevSpliceRelay(0, 0);
            Assert.IsTrue(r.StreamHeld(0));
            double before = r.StreamEarned;
            var ev = Run(r, 5 * Hz);
            Assert.AreEqual(before, r.StreamEarned, 1e-9, "every pilot held: no credit");
            Assert.AreEqual(0, Count(ev, HlEv.StreamGroup), "no group targets a held pilot");
        }

        [Test]
        public void TheHold_EndsAtMost45sAfterTheResponseLanded()
        {
            var r = New(2); Run(r, 2);
            r.DevSpliceRelay(0, 0);
            int landed = -1;
            Run(r, 120 * Hz, GodFreeze, false, (q, ev) => { if (landed < 0 && q.ResponsesPending == 0 && q.Unlanded == 0) landed = q.Tick; });
            Assert.IsFalse(r.StreamHeld(0), "a unit kept alive cannot switch the stream off");
            Assert.GreaterOrEqual(landed, 0);
        }

        [Test]
        public void TheThirdSplicesHold_EndsHoldMaxAfterItsFirstGroup_EvenWithItsLaterGroupsHeld()
        {   // review must-fix: wave 4's later groups wait for the first group's kills; one unit kept alive must not hold the stream off for good
            var r = New(); Run(r, 2);
            r.DevSpliceRelay(0, 0); r.DevSpliceRelay(1, 0); Run(r, (int)(RelayTune.RespDelay * Hz) + 2);
            r.Queue.Clear(); r.Held.Clear(); r.ClearEnemies(); Run(r, 2);
            r.DevSpliceRelay(2, 0);
            Assert.IsTrue(r.StreamHeld(0), "the third splice holds the stream off its splicer");
            int down = -1;
            for (int t = 0; t < 30 * Hz && down < 0; t++) { Run(r, 1); if (r.ResponsesPending == 0 && r.Queue.Count == 0) down = r.Tick; }
            Assume.That(down, Is.GreaterThanOrEqualTo(0), "the first group landed");
            Assume.That(r.Held.Count, Is.GreaterThan(0), "its later groups wait behind it");
            var m = r.Mechs[0]; Enemy kept = null;
            foreach (var e in r.Enemies) if (e.Alive && !e.Trickle && e.Kind != EnemyKind.Boss) { kept = e; break; }
            Assume.That(kept, Is.Not.Null);
            kept.X = m.X + 20f; kept.Z = m.Z;   // one response unit stays alive near the pilot (frozen)
            Run(r, 2 * Hz);
            Assert.IsTrue(r.StreamHeld(0), "a response unit near the pilot keeps the hold");
            int left = (int)((DirTune.HoldMax + 1f) * Hz) - (r.Tick - down);
            Run(r, left);
            Assert.IsFalse(r.StreamHeld(0), "HoldMax after the first group landed, the hold ends");
        }

        // ---- the hack

        [Test]
        public void TheHack_LiftsTheStreamOff_AndClearsTheCredits()
        {
            var r = New(3); Run(r, 30 * Hz);
            Assume.That(Stream(r), Is.GreaterThan(0));
            r.DevSpliceRelays(); Run(r, 50 * Hz);
            foreach (var e in r.Enemies) if (e.Alive && !e.Trickle) { e.Alive = false; }
            r.DevTeleport(r.Mechs[0], r.ExtractX, r.ExtractZ);
            Run(r, 4 * Hz, GodFreeze, use: true);
            Assert.GreaterOrEqual(r.Phase, ExtractPhase.Boss);
            Assert.AreEqual(0, Stream(r), "the stream's units lifted off");
            Assert.IsFalse(r.StreamOn); Assert.AreEqual(0, r.StreamCredits);
        }

        [Test]
        public void AFastHack_StillLandsTheBossAndItsAdds_AtStage5_WithNoWave()
        {
            var r = New(); Run(r, 2);
            r.DevSpliceRelays();
            r.DevTeleport(r.Mechs[0], r.ExtractX, r.ExtractZ);
            var ev = Run(r, 30 * Hz, GodFreeze, use: true);
            Assert.AreEqual(5, r.UplinkStage); Assert.AreEqual(0, r.Wave);
            Assert.Greater(Count(ev, HlEv.EnemySpawn), 1, "the boss and its adds");
            Assert.AreEqual(0, Count(ev, HlEv.WaveStart));
        }

        [Test]
        public void FromTheDropToTheExtract_TheWaveStays0_AndNoWaveEventFires()
        {
            var r = New();
            var ev = Run(r, 40 * Hz, God);
            r.DevSpliceRelays(); ev.AddRange(Run(r, 30 * Hz, God));
            r.DevTeleport(r.Mechs[0], r.ExtractX, r.ExtractZ);
            for (int k = 0; k < 120 && r.State == RaidState.Playing; k++)
            {
                ev.AddRange(Run(r, Hz, God, use: true));
                Assert.AreEqual(0, r.Wave);
                r.DevKillAll();
                if (r.Choosing) { var go = RaidFixtures.Idle(r.Mechs[0]); go.Buttons |= PilotInput.Extract; r.Step(new[] { go }); }
            }
            Assert.AreEqual(0, Count(ev, HlEv.WaveStart)); Assert.AreEqual(0, Count(ev, HlEv.WaveCleared));
            Assert.AreEqual(RaidState.Extracted, r.State, "the raid ran to its extract");
        }

        // ---- determinism

        [Test]
        public void TheSameSeed_GivesTheSameStream_AndTheStreamIsHashed()
        {
            var a = New(3, 2); var b = New(3, 2);
            Run(a, 60 * Hz, God); Run(b, 60 * Hz, God);
            Assert.AreEqual(a.StateHash(), b.StateHash());
            Assert.AreEqual(a.StreamGroups, b.StreamGroups);
            Assert.Greater(a.StreamGroups, 0);
        }
    }

    static class RaidLet
    {
        public static Raid Let(this Raid r, Action<Raid> f) { f(r); return r; }
    }
}
