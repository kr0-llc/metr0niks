using System;
using System.Collections.Generic;
using System.Reflection;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // Workstream D: activate the boss, then hold the extraction zone (GDD-D101; GDD-D103: the uplink terminal is held with E, the zone grows out
    // of it to 30 m, and the charge trickle and wave 5 land outside it), and standing still drains the combo (GDD-D97). One rule per test.
    // The plan's "no revive after wave 5" is not tested here: revive does not exist yet; workstream G builds it and tests that rule.
    public class HardlightExtractTests
    {
        internal const int Hz = 60;

        static PilotInput Idle(Mech m, byte buttons = 0, bool use = false)
        {
            Raid.Forward(m.Aim, out float fx, out float fz);
            var p = PilotInput.Make(0, 0, m.X + fx * 40, m.Y + HlTune.EyeHeight, m.Z + fz * 40, buttons);
            return use ? p.WithUse(true) : p;
        }

        static PilotInput[] Frame(Raid r, bool use = false, byte buttons = 0)
        {
            var f = new PilotInput[r.Mechs.Count];
            for (int i = 0; i < f.Length; i++) f[i] = Idle(r.Mechs[i], buttons, use);
            return f;
        }

        // Steps n ticks with every pilot idle (holding Use when asked); returns the events of those ticks with the tick each came on.
        internal static List<(int tick, HlEvent ev)> Run(Raid r, int ticks, bool use = false, bool clearEnemies = false)
        {
            var got = new List<(int, HlEvent)>();
            for (int t = 0; t < ticks; t++)
            {
                r.Step(Frame(r, use));
                foreach (var e in r.Events) got.Add((r.Tick, e));
                r.Events.Clear();
                if (clearEnemies) r.ClearEnemies();
            }
            return got;
        }

        // A raid whose wave 4 just cleared: god and freeze on, so the trickle lands and stands still and nothing hurts.
        static Raid AtApproach(int players = 1, int level = 1, int seed = HlTune.Seed, RulesProfile rules = null)
        {
            var r = new Raid(seed, players, true, seed, null, null, level, null, rules);
            r.DevSpliceRelays();   // GDD-D167: these tests are about the terminal, the zone and wave 5; the relays have their own (HardlightRelayTests)
            r.Dev.God = true; r.Dev.Freeze = true;
            r.DevJumpWave(4); r.Queue.Clear(); r.Held.Clear(); r.ClearEnemies(); r.Events.Clear();
            r.Step(Frame(r));
            Assert.AreEqual(ExtractPhase.Approach, r.Phase, "wave 4 is clear");
            return r;
        }

        static void ToPoint(Raid r, int i, float dx = 0) => r.DevTeleport(r.Mechs[i], r.ExtractX + dx, r.ExtractZ);

        // Far from the point, on the plaza side of the Route.
        static void Away(Raid r, int i) { var w = r.Level.Route[r.Level.Route.Length - 4]; r.DevTeleport(r.Mechs[i], w[0], w[2]); Assert.IsFalse(r.InZone(r.Mechs[i])); }

        internal static int Staged => (int)Math.Round(HlTune.BossLandDelay * Hz);   // GDD-D116: the boss lands this many ticks after the activation

        internal static Raid Activated(int players = 1, int level = 1, int seed = HlTune.Seed)
        {
            var r = AtApproach(players, level, seed);
            for (int i = 0; i < players; i++) ToPoint(r, i, i * 2);
            Run(r, 2 * Hz, use: true);
            Assert.AreEqual(ExtractPhase.Boss, r.Phase);
            return r;
        }

        // The charge running: wave 5 cleared by hand (no boss fell, so the clear starts it), every enemy gone.
        static Raid AtCharge(int players = 1, int seed = HlTune.Seed)
        {
            var r = Activated(players, 1, seed);
            r.Queue.Clear(); r.ClearEnemies();
            Run(r, 1);
            Assert.AreEqual(ExtractPhase.Charge, r.Phase);
            return r;
        }

        static void Kill(Raid r, Enemy e) => typeof(Raid).GetMethod("killBot", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(r, new object[] { e });

        static int TicksTo(Raid r, Func<bool> done, int max)
        {
            for (int t = 1; t <= max; t++) { r.Step(Frame(r)); r.Events.Clear(); if (done()) return t; }
            return -1;
        }

        // ---- the approach

        [Test]
        public void TheWave4Clear_LightsThePoint()
        {
            var r = new Raid(HlTune.Seed, 1); r.Dev.God = true;
            r.DevJumpWave(4); r.Queue.Clear(); r.Held.Clear(); r.ClearEnemies();
            var ev = Run(r, 1);
            var open = ev.Find(e => e.ev.Type == HlEv.ExtractOpen).ev;
            Assert.AreEqual(HlEv.ExtractOpen, open.Type);
            Assert.AreEqual(r.ExtractX, open.X); Assert.AreEqual(r.ExtractZ, open.Z); Assert.AreEqual(HlTune.ZoneRadius, open.V);
        }

        [Test]
        public void NoWave5Starts_WithoutTheActivation()
        {
            var r = AtApproach();
            var ev = Run(r, 600 * Hz, clearEnemies: true);
            Assert.AreEqual(4, r.Wave);
            Assert.AreEqual(ExtractPhase.Approach, r.Phase);
            Assert.IsFalse(ev.Exists(e => e.ev.Type == HlEv.WaveStart));
        }

        // GDD-D209 (1): the point lights at the drop (it lit at the wave-4 clear, GDD-D107): ExtractOpen on the first tick, no wave cleared, once.
        [Test]
        public void TheDrop_OpensTheApproach_OnTheFirstTick_Once()
        {
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1);
            r.Dev.God = true; r.Dev.Freeze = true;
            r.Step(Frame(r));
            Assert.AreEqual(1, r.Events.FindAll(e => e.Type == HlEv.ExtractOpen).Count, "ExtractOpen at the drop");
            Assert.AreEqual(-1, r.Events.FindIndex(e => e.Type == HlEv.WaveCleared), "no wave cleared");
            Assert.AreEqual(ExtractPhase.Approach, r.Phase);
            r.Events.Clear(); r.DevJumpWave(3); r.Step(Frame(r));
            Assert.AreEqual(-1, r.Events.FindIndex(e => e.Type == HlEv.ExtractOpen), "a dev jump keeps it lit, with no second trail");
            Assert.AreEqual(ExtractPhase.Approach, r.Phase);
        }

        [Test]
        public void TheApproach_DropsNothingDuringTheGrace()
        {
            var r = AtApproach(); int t0 = r.Tick;
            Assert.AreEqual(RulesProfile.Default.ApproachGrace, r.ApproachGraceLeft, 0.02f);
            var ev = Run(r, (int)(RulesProfile.Default.ApproachGrace * Hz) - 1);
            Assert.IsFalse(ev.Exists(e => e.ev.Type == HlEv.EnemySpawn), "no trickle in the grace");
            foreach (var e in r.Enemies) Assert.IsFalse(e.Alive, "no enemy left over from wave 4");
            Assert.That(r.ApproachGraceLeft, Is.GreaterThan(0f));
        }

        [Test]
        public void TheApproachTrickle_DropsOneEvery12SecondsAfterTheGrace()
        {
            var r = AtApproach(); int t0 = r.Tick;
            var ev = Run(r, 35 * Hz, clearEnemies: true);
            var at = ev.FindAll(e => e.ev.Type == HlEv.EnemySpawn).ConvertAll(e => e.tick - t0);
            CollectionAssert.AreEqual(new[] { 10 * Hz, 22 * Hz, 34 * Hz }, at);
        }

        [Test]
        public void TheApproachTrickle_LandsAheadAlongTheRoute()
        {
            var r = AtApproach(); var m = r.Mechs[0];
            r.routeProject(m.X, m.Z, out float sm, out _, out _);
            var ev = Run(r, 35 * Hz, clearEnemies: true);
            var spawns = ev.FindAll(e => e.ev.Type == HlEv.EnemySpawn);
            Assert.AreEqual(3, spawns.Count);
            foreach (var s in spawns)
            {
                r.routeProject(s.ev.X, s.ev.Z, out float sn, out float lat, out _);
                Assert.That(sn - sm, Is.InRange(HlTune.ApproachLo, HlTune.ApproachHi + 1f));
                Assert.That(lat, Is.LessThanOrEqualTo(HlTune.ApproachLateral + 1f));
            }
        }

        [Test]
        public void TheApproachTrickle_KeepsAtMostTwoAlive()
        {
            var r = AtApproach();
            Run(r, 120 * Hz);
            int trickle = 0; foreach (var e in r.Enemies) if (e.Alive && e.Trickle) trickle++;
            Assert.AreEqual(2, RulesProfile.Default.ApproachCap);
            Assert.AreEqual(RulesProfile.Default.ApproachCap, trickle);
        }

        [Test]
        public void TheApproachTrickle_NeverGrowsWithTheWait()
        {
            var r = AtApproach(); int t0 = r.Tick;
            var ev = Run(r, 130 * Hz, clearEnemies: true);
            var spawns = ev.FindAll(e => e.ev.Type == HlEv.EnemySpawn);
            Assert.AreEqual(11, spawns.Count, "one drop at 10 s, then every 12 s to 130 s");
            foreach (var s in spawns) Assert.AreEqual(0, (s.tick - t0 - 10 * Hz) % (12 * Hz), "one drone a drop, on the 12 s beat");
            Assert.IsFalse(ev.Exists(e => e.ev.Type == HlEv.TrickleStep && e.ev.A == 0), "no approach step");
        }

        [Test]
        public void TheApproachTrickle_StopsOnTheActivation()
        {
            var r = Activated();
            Run(r, 30 * Hz);   // wave 5 frozen on the point: the Boss phase holds
            Assert.AreEqual(ExtractPhase.Boss, r.Phase);
            Assert.IsFalse(r.Enemies.Exists(e => e.Trickle), "no trickle drop after the activation");
        }

        [Test]
        public void TheScrapTrail_LiesOnTheRoute()
        {
            var r = AtApproach(); var route = r.Level.Route;
            Assert.That(r.Scraps.Count, Is.InRange(HlTune.TrailLo * 2, HlTune.TrailHi * (route.Length - 1)));
            foreach (var s in r.Scraps)
            {
                float best = float.MaxValue;
                foreach (var w in route) best = Math.Min(best, (s.X - w[0]) * (s.X - w[0]) + (s.Z - w[2]) * (s.Z - w[2]));
                Assert.That((float)Math.Sqrt(best), Is.LessThanOrEqualTo(4.3f), "within 3 m on each axis of a waypoint");
            }
        }

        // ---- the activation

        [Test]
        public void TwoSecondsOfUse_AtTheTerminal_StartsWave5()
        {
            var r = AtApproach(); ToPoint(r, 0);
            var ev = Run(r, 2 * Hz, use: true);
            Assert.IsTrue(ev.Exists(e => e.ev.Type == HlEv.Activated && e.ev.A == 0));
            Assert.AreEqual(5, r.Wave); Assert.AreEqual(ExtractPhase.Boss, r.Phase);
        }

        [Test]
        public void OnePointNineSeconds_DoesNotStartIt()
        {
            var r = AtApproach(); ToPoint(r, 0);
            Run(r, 114, use: true);
            Assert.AreEqual(ExtractPhase.Approach, r.Phase); Assert.AreEqual(4, r.Wave);
        }

        // GDD-D207 (2): a step out of reach keeps the hack's progress on the terminal.
        [Test]
        public void AStepOutOfReach_KeepsTheHold()
        {
            var r = AtApproach(); ToPoint(r, 0);
            Run(r, 90, use: true);
            r.DevTeleport(r.Mechs[0], r.ExtractX + HlTune.TerminalReach + 2, r.ExtractZ); Run(r, 1, use: true);
            Assert.AreEqual(0f, r.Mechs[0].ActivateT, "out of reach: the pilot holds nothing");
            Assert.AreEqual(1.5f, r.TerminalHoldT, 1e-3f, "the terminal keeps 1.5 s");
            ToPoint(r, 0); Run(r, 29, use: true);
            Assert.AreEqual(ExtractPhase.Approach, r.Phase);
            Run(r, 1, use: true);
            Assert.AreEqual(ExtractPhase.Boss, r.Phase, "1.5 s + 0.5 s is 2 s");
        }

        // GDD-D207 (2): a let-go keeps it too.
        [Test]
        public void ALetGo_KeepsTheHold()
        {
            var r = AtApproach(); ToPoint(r, 0);
            Run(r, 90, use: true); Run(r, 30);
            Assert.AreEqual(ExtractPhase.Approach, r.Phase);
            Assert.AreEqual(-1, r.TerminalHoldBy);
            Run(r, 30, use: true);
            Assert.AreEqual(ExtractPhase.Boss, r.Phase);
        }

        [Test]
        public void UseOutOfTheTerminalsReach_DoesNothing()
        {
            var r = AtApproach(); r.DevTeleport(r.Mechs[0], r.ExtractX + HlTune.ZoneRadius + 2, r.ExtractZ);
            Run(r, 5 * Hz, use: true);
            Assert.AreEqual(ExtractPhase.Approach, r.Phase);
        }

        // GDD-D103: the hold is at the terminal, not anywhere in the zone's footprint: 10 m from it (well inside the 30 m it will grow to) does nothing.
        [Test]
        public void UseInsideTheZonesFootprint_ButAwayFromTheTerminal_DoesNothing()
        {
            var r = AtApproach(); ToPoint(r, 0, 10f); var m = r.Mechs[0];
            Assert.IsFalse(r.InReach(m));
            Run(r, 5 * Hz, use: true);
            Assert.AreEqual(ExtractPhase.Approach, r.Phase); Assert.AreEqual(0f, m.ActivateT);
        }

        [Test]
        public void TheTerminalsReach_Is7Metres()
        {
            var r = AtApproach(); var m = r.Mechs[0];
            Assert.AreEqual(7f, HlTune.TerminalReach);
            ToPoint(r, 0, 6.5f); Assert.IsTrue(r.InReach(m), "6.5 m from the terminal is in reach");
            ToPoint(r, 0, 7.5f); Assert.IsFalse(r.InReach(m), "7.5 m is out of reach");
            ToPoint(r, 0); m.Grounded = true; m.Y = r.ExtractY + HlTune.TerminalReachUp + 2; Assert.IsFalse(r.InReach(m), "standing 10 m up is out of reach");
            m.Grounded = false; Assert.IsTrue(r.InReach(m), "a jump 10 m up keeps it");
            m.Dead = true; Assert.IsFalse(r.InReach(m), "a dead mech reaches nothing");
        }

        // GDD-D105: wave 5's boss slot (the boss, or the Elite below level 5) never lands on the terminal: LandFromNode out on the side away from
        // the activating mech, inside the full zone, LandMechClear from every living mech (seeds 1 to 5, the activator 3 m off the terminal).
        static void AssertPointLanding(Raid r, HlEvent drop, float ax, float az, int seed)
        {
            float dx = drop.X - r.ExtractX, dz = drop.Z - r.ExtractZ, d = (float)Math.Sqrt(dx * dx + dz * dz);
            Assert.That(d, Is.InRange(HlRoster.LandNodeClear, HlTune.ZoneRadius), $"seed {seed}: {d:0.0} m from the terminal, inside the zone, never on it");
            Assert.AreEqual(HlRoster.LandFromNode, d, 6f, $"seed {seed}: about LandFromNode out (the nearest clear floor to that spot)");
            Assert.Greater(dx * (r.ExtractX - ax) + dz * (r.ExtractZ - az), 0f, $"seed {seed}: on the side away from the activator");
            foreach (var q in r.Mechs)
                if (!q.Dead) Assert.GreaterOrEqual(Math.Sqrt((q.X - drop.X) * (q.X - drop.X) + (q.Z - drop.Z) * (q.Z - drop.Z)), HlRoster.LandMechClear - 0.01f, $"seed {seed}: clear of every mech");
        }

        [Test]
        public void Wave5sElite_LandsByTheTerminal_AwayFromTheActivator([Values(1, 2, 3, 4, 5)] int seed)
        {
            // GDD-D108: the profile's Bosses row puts the Juggernaut in wave 5 at every level; with that row removed the Elite keeps the slot and lands the same way (GDD-D105).
            var r = AtApproach(1, 1, seed, RulesProfile.Default.With(p => p.Bosses = new int[0][])); ToPoint(r, 0, -3f);
            float ax = r.Mechs[0].X, az = r.Mechs[0].Z;
            var ev = Run(r, 2 * Hz + Staged + 30, use: true);   // GDD-D116: it drops BossLandDelay after the activation
            var elite = ev.Find(e => e.ev.Type == HlEv.EnemySpawn && e.ev.V == 1).ev;
            Assert.AreEqual(HlEv.EnemySpawn, elite.Type, "an Elite dropped");
            AssertPointLanding(r, elite, ax, az, seed);
        }

        [Test]
        public void Wave5sBoss_LandsByTheTerminal_AwayFromTheActivator([Values(1, 2, 3, 4, 5)] int seed)
        {
            var r = AtApproach(1, 5, seed); ToPoint(r, 0, -3f);
            float ax = r.Mechs[0].X, az = r.Mechs[0].Z;
            var ev = Run(r, 2 * Hz + Staged + 30, use: true);   // GDD-D116: it drops BossLandDelay after the activation
            var boss = ev.Find(e => e.ev.Type == HlEv.EnemySpawn && e.ev.B == (int)EnemyKind.Boss).ev;
            Assert.AreEqual(HlEv.EnemySpawn, boss.Type, "the boss dropped");
            AssertPointLanding(r, boss, ax, az, seed);
        }

        // Co-op: the landing keeps LandMechClear from the partner too, even one standing where the boss would land.
        [Test]
        public void Wave5sBoss_LandsClearOfThePartnerToo()
        {
            var r = AtApproach(2, 5); ToPoint(r, 0, -3f);
            r.DevTeleport(r.Mechs[1], r.ExtractX + HlRoster.LandFromNode, r.ExtractZ);   // where the boss would land
            var ev = Run(r, 2 * Hz + Staged + 30, use: true);   // GDD-D116: it drops BossLandDelay after the activation
            var boss = ev.Find(e => e.ev.Type == HlEv.EnemySpawn && e.ev.B == (int)EnemyKind.Boss).ev;
            Assert.AreEqual(HlEv.EnemySpawn, boss.Type, "the boss dropped");
            foreach (var q in r.Mechs)
                Assert.GreaterOrEqual(Math.Sqrt((q.X - boss.X) * (q.X - boss.X) + (q.Z - boss.Z) * (q.Z - boss.Z)), HlRoster.LandMechClear - 0.01f);
        }

        // GDD-D103, D122: the rest of wave 5 lands 75 to 110 m around the terminal: 20 m past the full 55 m zone, never in it (seeds 1 to 5).
        [Test]
        public void TheRestOfWave5_LandsOutsideTheFullZone([Values(1, 2, 3, 4, 5)] int seed)
        {
            Assert.AreEqual(HlTune.ZoneRadius + 20f, HlTune.AroundLo);
            var r = Activated(1, 1, seed);
            var ev = Run(r, 20 * Hz);   // GDD-D116, D120: the boss lands at 8 s, the first group from 11 s
            var spawns = ev.FindAll(e => e.ev.Type == HlEv.EnemySpawn && e.ev.V == 0 && e.ev.B != (int)EnemyKind.Tick && e.ev.B != (int)EnemyKind.Sniper && e.ev.B != (int)EnemyKind.Boss);   // the boss lands 18 m from the terminal (D105)
            Assert.Greater(spawns.Count, 2);
            foreach (var s in spawns)
            {
                float d = (float)Math.Sqrt((s.ev.X - r.ExtractX) * (s.ev.X - r.ExtractX) + (s.ev.Z - r.ExtractZ) * (s.ev.Z - r.ExtractZ));
                Assert.That(d, Is.InRange(HlTune.AroundLo - 0.01f, HlTune.AroundHi * HlTune.OutsideWiden + 0.01f), $"seed {seed}");
            }
        }

        // ---- GDD-D103 review round 1: nothing lands by the zone from the activation on (kr0: "the enemies during extraction spawn too close")

        static float FromTerminal(Raid r, int n) => (float)Math.Sqrt((r.Nav.NX[n] - r.ExtractX) * (r.Nav.NX[n] - r.ExtractX) + (r.Nav.NZ[n] - r.ExtractZ) * (r.Nav.NZ[n] - r.ExtractZ));
        static int Pick(Raid r, string name, params object[] a) => (int)typeof(Raid).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(r, a);

        // Every redeploy picker (the straggler's pickNear, the Elite's and the boss's, Unstuck's band-0 pickSpawn, the Elite's band-0 drop-in) keeps
        // AroundLo from the terminal in the boss phase and the charge, with the mech at the zone's edge 28 m out (seeds 1 to 5).
        [Test]
        public void Redeploys_FromTheActivationOn_NeverLandByTheZone([Values(1, 2, 3, 4, 5)] int seed, [Values(false, true)] bool charge)
        {
            var r = charge ? AtCharge(1, seed) : Activated(1, 1, seed);
            ToPoint(r, 0, 28f);
            for (int k = 0; k < 8; k++)
            {
                foreach (var n in new[] { Pick(r, "pickNear", true), Pick(r, "pickNear", false), Pick(r, "pickEliteNear"), Pick(r, "pickBossNear"), Pick(r, "pickEliteSpawn", 0), r.pickSpawn(0, true), r.pickSpawn(0, false) })
                {
                    Assert.GreaterOrEqual(n, 0, $"seed {seed}: a node");
                    Assert.GreaterOrEqual(FromTerminal(r, n), HlTune.AroundLo - 0.01f, $"seed {seed}: {FromTerminal(r, n):0} m from the terminal");
                }
            }
        }

        // The same through the sim: an Unstuck redeploy of a walker in the charge lands AroundLo or more from the terminal.
        [Test]
        public void AnUnstuckRedeploy_InTheCharge_LandsOutsideTheZone([Values(1, 2, 3, 4, 5)] int seed)
        {
            var r = AtCharge(1, seed); ToPoint(r, 0, 28f);
            var e = r.SpawnAt(EnemyKind.Walker, false, r.ExtractX + 60f, r.ExtractZ);
            e.Dropping = false; e.State = EState.Hunt; e.StuckX = e.X; e.StuckZ = e.Z; e.StuckT = 0; r.Events.Clear();
            var unstick = typeof(Raid).GetMethod("unstick", BindingFlags.NonPublic | BindingFlags.Instance);
            for (int t = 0; t < 7 * Hz && !r.Events.Exists(v => v.Type == HlEv.EnemySpawn && v.A == e.Id); t++) unstick.Invoke(r, new object[] { e, 1f / Hz });
            var drop = r.Events.Find(v => v.Type == HlEv.EnemySpawn && v.A == e.Id);
            Assert.AreEqual(HlEv.EnemySpawn, drop.Type, $"seed {seed}: it redeployed");
            float d = (float)Math.Sqrt((drop.X - r.ExtractX) * (drop.X - r.ExtractX) + (drop.Z - r.ExtractZ) * (drop.Z - r.ExtractZ));
            Assert.GreaterOrEqual(d, HlTune.AroundLo - 0.01f, $"seed {seed}");
        }

        // The approach trickle never lands within AroundLo of the terminal, wherever the mech walks on the last leg (seeds 1 to 5).
        [Test]
        public void TheApproachTrickle_NeverLandsByTheTerminal([Values(1, 2, 3, 4, 5)] int seed)
        {
            var r = AtApproach(1, 1, seed); var route = r.Level.Route;
            foreach (var w in new[] { route[route.Length - 3], route[route.Length - 2] })
            {
                r.DevTeleport(r.Mechs[0], w[0], w[2]);
                for (int k = 0; k < 6; k++)
                {
                    int n = r.pickTrickle();
                    Assert.GreaterOrEqual(n, 0);
                    Assert.GreaterOrEqual(FromTerminal(r, n), HlTune.AroundLo - 0.01f, $"seed {seed}");
                }
            }
            ToPoint(r, 0);
            int at = r.pickTrickle(); Assert.GreaterOrEqual(FromTerminal(r, at), HlTune.AroundLo - 0.01f, "a mech on the terminal: around it, outside the zone");
        }

        // Wave 5's boss (or Elite) lands by the terminal (GDD-D105; on it before), clear of the activator: no landing hit (review round 1, item 4).
        [Test]
        public void Wave5sBossDrop_DoesNotHitTheActivator([Values(1, 5)] int level)
        {
            var r = Activated(1, level); var m = r.Mechs[0];
            r.Dev.God = false; float armour = m.Armor; bool landed = false;
            for (int t = 0; t < 5 * Hz + Staged && !landed; t++)
            {
                r.Step(Frame(r));
                foreach (var e in r.Events) if (e.Type == HlEv.EnemyLanded && e.A == r.ChargeBossId) landed = true;
                r.Events.Clear();
            }
            Assert.IsTrue(landed, "the boss slot landed");
            var b = r.Enemies.Find(e => e.Id == r.ChargeBossId);
            Assert.IsTrue(b.Armored);
            Assert.GreaterOrEqual(Math.Sqrt((m.X - b.X) * (m.X - b.X) + (m.Z - b.Z) * (m.Z - b.Z)), HlRoster.LandMechClear - 0.01f, "GDD-D105: it came down clear of the pilot");
            Assert.AreEqual(armour, m.Armor, "no landing hit");
        }

        // GDD-D116 replaces the GDD-D105 exemption: the boss's first drop comes down on the marked spot BossLandDelay after the activation, and a pilot
        // who walks under it takes the stomp (BossStompDmg x the level's damage), not the plain landing hit and not nothing.
        [Test]
        public void Wave5sBossFirstDrop_OnAPilotUnderIt_IsTheStomp([Values(1, 5)] int level)
        {
            var r = Activated(1, level); var m = r.Mechs[0];
            Enemy b = null;
            for (int t = 0; t < 5 * Hz + Staged && b == null; t++) { r.Step(Frame(r)); r.Events.Clear(); b = r.Enemies.Find(e => e.Id == r.ChargeBossId && e.Dropping); }
            Assert.IsNotNull(b, "the boss slot is dropping");
            r.DevTeleport(m, b.X, b.Z);
            r.Dev.God = false; float armour = m.Armor; bool landed = false;
            for (int t = 0; t < 5 * Hz && !landed; t++)
            {
                r.Step(Frame(r));
                foreach (var e in r.Events) if (e.Type == HlEv.EnemyLanded && e.A == b.Id) landed = true;
                r.Events.Clear();
            }
            Assert.IsTrue(landed);
            Assert.Less(Math.Sqrt((m.X - b.X) * (m.X - b.X) + (m.Z - b.Z) * (m.Z - b.Z)), b.R + r.Move.MechRadius, "it came down on the pilot");
            Assert.AreEqual(armour - HlRoster.BossStompDmg * b.DmgMul, m.Armor, 0.01f, "the stomp, once");
        }

        // Only the first drop on the terminal is spared: a later redeploy of the same boss lands with its usual hit (review round 2).
        [Test]
        public void ALaterRedeployOfThatBoss_StillHits()
        {
            var r = Activated(1, 5); var m = r.Mechs[0];
            for (int t = 0; t < 5 * Hz + Staged && r.Enemies.Find(e => e.Id == r.ChargeBossId)?.Dropping != false; t++) { r.Step(Frame(r)); r.Events.Clear(); }
            var b = r.Enemies.Find(e => e.Id == r.ChargeBossId);
            Assert.IsFalse(b.Dropping, "the first drop landed");
            int n = -1;
            for (int tries = 0; tries < 40 && n < 0; tries++)   // a node whose floor the boss's wider body finds at the same height as the mech's (else the landing hit is rightly missed)
            {
                int c = r.pickSpawn(0, true);
                if (Math.Abs(r.FloorAt(r.Nav.NX[c], r.Nav.NZ[c], b.R, r.Nav.NY[c] + 1f) - r.Nav.NY[c]) < 1f) n = c;
            }
            Assert.GreaterOrEqual(n, 0, "a clean node");
            Assert.GreaterOrEqual(FromTerminal(r, n), HlTune.AroundLo - 0.01f);
            r.DevTeleport(m, r.Nav.NX[n], r.Nav.NZ[n]);
            r.Dev.God = false; float armour = m.Armor; bool landed = false;
            typeof(Raid).GetMethod("redeploy", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(r, new object[] { b, n });
            for (int t = 0; t < 5 * Hz && !landed; t++)
            {
                r.Step(Frame(r));
                foreach (var e in r.Events) if (e.Type == HlEv.EnemyLanded && e.A == b.Id) landed = true;
                r.Events.Clear();
            }
            Assert.IsTrue(landed, "the redeploy landed");
            Assert.Less(m.Armor, armour, "the redeploy's landing hit lands");
        }

        // ---- the charge

        [Test]
        public void TheCharge_StartsOnTheBossesDeath_NotBefore()
        {
            var r = Activated();
            Run(r, 3 * Hz + Staged);
            Assert.AreNotEqual(0, r.ChargeBossId);
            var other = r.Enemies.Find(e => e.Alive && e.Id != r.ChargeBossId && !e.Dropping);
            if (other != null) { Kill(r, other); Run(r, 1); }
            Assert.AreEqual(ExtractPhase.Boss, r.Phase, "another wave-5 death does not start it");
            Kill(r, r.Enemies.Find(e => e.Id == r.ChargeBossId));
            Assert.AreEqual(ExtractPhase.Charge, r.Phase);
        }

        [Test]
        public void EveryLivingMechInside_ChargesIn90Seconds()   // GDD-D112: 90 s (was 60)
        {
            Assert.AreEqual(90f, RulesProfile.Default.ChargeTime);
            var r = AtCharge();
            Assert.That(TicksTo(r, () => r.Phase == ExtractPhase.Choose, 100 * Hz), Is.InRange(90 * Hz - 4, 90 * Hz + 2));
        }

        [Test]
        public void OneOfTwoInside_ChargesIn180Seconds()
        {
            var r = AtCharge(2); Away(r, 1);
            Assert.That(TicksTo(r, () => r.Phase == ExtractPhase.Choose, 190 * Hz), Is.InRange(180 * Hz - 60, 180 * Hz + 4));
        }

        // GDD-D112, D116: the zone charges from the boss's landing, alongside the boss fight; the boss's death no longer resets it.
        [Test]
        public void TheCharge_RunsFromTheLanding_AlongsideTheBoss()
        {
            var r = Activated();
            Assert.AreEqual(0f, r.Charge, "nothing on the activation tick");
            Assert.IsFalse(r.Charging, "not before the boss is down");
            Run(r, Staged);
            Assert.IsTrue(r.Charging); Assert.AreEqual(0f, r.Charge);
            Run(r, 30 * Hz);
            Assert.AreEqual(ExtractPhase.Boss, r.Phase, "the boss still lives");
            Assert.AreNotEqual(0, r.ChargeBossId);
            Assert.That(r.Charge, Is.InRange(0.30f, 0.34f), "about a third after 30 s of a 90 s charge");
            float before = r.Charge;
            Kill(r, r.Enemies.Find(e => e.Id == r.ChargeBossId));
            Assert.AreEqual(ExtractPhase.Charge, r.Phase);
            Assert.AreEqual(before, r.Charge, 1e-6f, "the boss's death keeps the charge");
        }

        // GDD-D112: at 100% with the boss alive the charge holds (CHARGED · DROP IT on the UI build) and no prompt opens; the boss's death opens it next tick.
        [Test]
        public void AtFull_WithTheBossAlive_ItHolds_UntilTheBossDies()
        {
            var r = Activated();
            var ev = Run(r, 95 * Hz + Staged);
            Assert.AreEqual(1f, r.Charge);
            Assert.AreEqual(ExtractPhase.Boss, r.Phase, "no prompt while the boss lives");
            Assert.IsTrue(r.ChargedHold);
            // The card's CHARGED line is a view rule: HardlightExtractViewTests.AtFull_WithTheBossAlive_TheCardSaysCharged (this class runs in the sim tier).
            Assert.IsFalse(ev.Exists(e => e.ev.Type == HlEv.ChargeDone));
            Assert.Less(ev.FindAll(e => e.ev.Type == HlEv.ChargeTick && e.ev.V >= 100f).Count, 10, "the held 100% ticks once a second, not once a frame");
            Kill(r, r.Enemies.Find(e => e.Id == r.ChargeBossId));
            ev = Run(r, 2);
            Assert.IsTrue(ev.Exists(e => e.ev.Type == HlEv.ChargeDone));
            Assert.AreEqual(ExtractPhase.Choose, r.Phase);
        }

        [Test]
        public void NobodyInside_PausesTheCharge_AndNeverDrainsIt()
        {
            var r = AtCharge();
            Run(r, 10 * Hz); float held = r.Charge;
            Assert.Greater(held, 0.1f);
            Away(r, 0);
            var ev = Run(r, 20 * Hz);
            Assert.AreEqual(held, r.Charge, 1e-6f);
            Assert.IsTrue(ev.Exists(e => e.ev.Type == HlEv.ChargeTick && e.ev.B == 0));
        }

        // ---- the zone's size and height (kr0 2026-11-11 after playing: "the area to hold is too small", "when i jump the timer stops";
        // 2026-11-12: "much wider", the zone grows out of the terminal)

        [Test]
        public void TheZone_Is55Metres_WhenGrown()
        {
            var r = AtCharge();
            Assert.AreEqual(55f, HlTune.ZoneRadius); Assert.AreEqual(55f, r.ZoneR);
            ToPoint(r, 0, 54f); Assert.IsTrue(r.InZone(r.Mechs[0]), "54 m from the point is inside");
            ToPoint(r, 0, 56f); Assert.IsFalse(r.InZone(r.Mechs[0]), "56 m is outside");
        }

        // GDD-D122: the sim's zone equals the generator's radius (the one test the two constants stay equal), and the clear disc is R + 8 = 63 m.
        [Test]
        public void TheZoneRadius_EqualsTheGeneratorsExtractRadius()
        {
            Assert.AreEqual((float)Hardlight.Gen.RaidGen.ExtractR, HlTune.ZoneRadius);
            Assert.AreEqual(63, Hardlight.Gen.RaidGen.ClearR);
            Assert.AreEqual(HlTune.ZoneRadius, new Raid(HlTune.Seed, 1).ZoneFull, "the district keeps the full zone");
            Assert.AreEqual(75f, HlTune.AroundLo); Assert.AreEqual(110f, HlTune.AroundHi);
        }

        [Test]
        public void NoZone_BeforeTheActivation()
        {
            var r = AtApproach(); ToPoint(r, 0);
            Assert.AreEqual(0f, r.ZoneR);
            Assert.IsFalse(r.InZone(r.Mechs[0]), "standing on the terminal is not a zone yet");
            Assert.IsTrue(r.InReach(r.Mechs[0]));
        }

        // GDD-D103, D122, D173: the zone grows from 0 at the activation tick to ZoneRadius ZoneGrowTime (8 s) later, linearly; ZoneGrown fires once, then.
        [Test]
        public void TheZone_GrowsFrom0ToFull_OverTheGrowTime()
        {
            var r = Activated(); int t0 = r.Tick;
            Assert.AreEqual(8f, HlTune.ZoneGrowTime);
            Assert.AreEqual(0f, r.ZoneR, "the activation tick: nothing yet");
            var ev = Run(r, 4 * Hz);
            Assert.AreEqual(HlTune.ZoneRadius * 0.5f, r.ZoneR, 1e-3f, "half way at 4 s");
            Assert.IsFalse(ev.Exists(e => e.ev.Type == HlEv.ZoneGrown));
            ev = Run(r, 4 * Hz);
            Assert.AreEqual(HlTune.ZoneRadius, r.ZoneR, 1e-4f, "full at 8 s");
            var grown = ev.FindAll(e => e.ev.Type == HlEv.ZoneGrown);
            Assert.AreEqual(1, grown.Count); Assert.AreEqual(t0 + 8 * Hz, grown[0].tick); Assert.AreEqual(HlTune.ZoneRadius, grown[0].ev.V);
            Run(r, 2 * Hz);
            Assert.AreEqual(HlTune.ZoneRadius, r.ZoneR, "it stays full");
        }

        // GDD-D173: the zone is full on the tick the Juggernaut lands (ZoneGrowTime = BossLandDelay), so the charge starts on a full zone; solo and pair alike.
        [TestCase(1)]
        [TestCase(2)]
        public void ZoneIsFullWhenTheJuggernautLands_SoloAndPair(int players)
        {
            Assert.AreEqual(HlTune.BossLandDelay, HlTune.ZoneGrowTime, "the bubble is timed to the landing");
            var r = BossStage.Activate(BossStage.AtApproach(players));
            int grownAt = -1;
            Assert.Greater(r.BossLandAt, r.Tick, "the landing is staged");
            for (int guard = 0; r.Tick < r.BossLandAt && guard < 20 * Hz; guard++)
            {
                Assert.AreEqual(RaidState.Playing, r.State, "still playing");
                r.Step(BossStage.Frame(r));
                foreach (var e in r.Events) if (e.Type == HlEv.ZoneGrown) grownAt = r.Tick;
                r.Events.Clear();
                if (r.Tick < r.BossLandAt) Assert.Less(r.ZoneR, HlTune.ZoneRadius, $"still growing before the landing (tick {r.Tick})");
            }
            Assert.AreEqual(r.BossLandAt, r.Tick);
            Assert.AreEqual(HlTune.ZoneRadius, r.ZoneR, 1e-4f, "full at the landing tick");
            Assert.AreEqual(r.BossLandAt, grownAt, "ZoneGrown fires on the landing tick");
        }

        // InZone reads the radius now: 20 m from the terminal is out while the zone is 13.75 m (2 s), in once it is 34 m (5 s).
        [Test]
        public void InZone_UsesTheGrowingRadius()
        {
            var r = Activated(); ToPoint(r, 0, 20f); var m = r.Mechs[0];
            Run(r, 2 * Hz);
            Assert.IsFalse(r.InZone(m), "20 m out of a 13.75 m zone");
            Run(r, 3 * Hz);
            Assert.IsTrue(r.InZone(m), "20 m in the grown 34 m zone");
        }

        // The charge starts with the zone full, even when the boss falls before it has grown.
        [Test]
        public void TheCharge_StartsWithTheZoneFull()
        {
            var r = Activated(); Run(r, Hz);
            Assert.Less(r.ZoneR, HlTune.ZoneRadius);
            r.Queue.Clear(); r.ClearEnemies(); Run(r, 1);
            Assert.AreEqual(ExtractPhase.Charge, r.Phase); Assert.AreEqual(HlTune.ZoneRadius, r.ZoneR);
        }

        // One jump-jet press at the point, then idle: the arc peaks above ZoneHeight, and the charge rises on every airborne tick.
        [Test]
        public void AMechMidJump_InsideTheRing_KeepsTheChargeRising()
        {
            var r = AtCharge(); var m = r.Mechs[0];
            Run(r, 30);
            r.Step(Frame(r, buttons: PilotInput.Jet)); r.Events.Clear();
            Assert.IsFalse(m.Grounded, "the jet lifts it");
            float peak = 0; int airTicks = 0;
            while (!m.Grounded && airTicks < 5 * Hz)
            {
                float before = r.Charge;
                r.Step(Frame(r)); r.Events.Clear(); airTicks++;
                if (m.Grounded) break;
                peak = Math.Max(peak, m.Y - r.ExtractY);
                Assert.IsTrue(r.InZone(m), $"in the zone {m.Y - r.ExtractY:0.0} m up");
                Assert.Greater(r.Charge, before, $"the charge rises {m.Y - r.ExtractY:0.0} m up");
            }
            Assert.Greater(peak, HlTune.ZoneHeight, "the arc goes higher than a standing mech's limit (the case kr0 hit)");
        }

        // E held through a jump still counts: two seconds of Use at the terminal with a jet in the middle starts wave 5.
        [Test]
        public void AJumpDuringTheEHold_DoesNotStartItOver()
        {
            var r = AtApproach(); ToPoint(r, 0);
            Run(r, 10, use: true);
            r.Step(Frame(r, use: true, buttons: PilotInput.Jet)); r.Events.Clear();
            Run(r, 2 * Hz - 11, use: true);
            Assert.AreEqual(ExtractPhase.Boss, r.Phase);
        }

        // Review round 1: a real mech on a real deck 14 m over the ring (a solid slab in the grid, the mech standing on it by the sim's own
        // floor probe and collision, 30 ticks of play) is not in the zone, and the charge does not rise.
        [Test]
        public void AMechStandingOnADeck14MetresUp_DoesNotCount()
        {
            var r = AtCharge(); var m = r.Mechs[0]; var g = r.District.Grid;
            int cx = (int)r.ExtractX + 6, cz = (int)r.ExtractZ, top = (int)r.ExtractY + 13;   // a mech on the floor stands at ExtractY: the floor's top cell is ExtractY - 1
            for (int x = cx - 5; x <= cx + 5; x++) for (int z = cz - 5; z <= cz + 5; z++) for (int y = top - 1; y <= top; y++) g.Set(x, y, z, Hardlight.Gen.Ink.Stone);
            r.DevTeleport(m, cx + 0.5f, cz + 0.5f);
            Assert.AreEqual(14f, m.Y - r.ExtractY, 0.01f, "standing on the deck's top");
            float held = r.Charge;
            for (int t = 0; t < 30; t++)
            {
                r.Step(Frame(r)); r.Events.Clear();
                Assert.IsTrue(m.Grounded, $"tick {t}: standing"); Assert.IsFalse(r.InZone(m), $"tick {t}: 14 m up on a deck is out");
            }
            Assert.AreEqual(14f, m.Y - r.ExtractY, 0.01f, "still on the deck");
            Assert.AreEqual(held, r.Charge, 1e-6f, "nobody inside: the charge holds");
        }

        // The ceiling: standing on something more than ZoneHeight over the floor does not count; in the air it counts up to ZoneAirCeiling.
        [Test]
        public void AboveTheRing_StandingCountsTo12Metres_AirborneTo24()
        {
            var r = AtCharge(); ToPoint(r, 0); var m = r.Mechs[0];
            m.Grounded = true; m.Y = r.ExtractY + HlTune.ZoneHeight + 2; Assert.IsFalse(r.InZone(m), "a deck 14 m up");
            m.Grounded = false; Assert.IsTrue(r.InZone(m), "a jump 14 m up");
            m.Y = r.ExtractY + HlTune.ZoneAirCeiling + 1; Assert.IsFalse(r.InZone(m), "25 m up is out");
        }

        [Test]
        public void ALoneSurvivor_ChargesAtFullSpeed()
        {
            var r = AtCharge(2); r.Mechs[1].Dead = true;
            Assert.That(TicksTo(r, () => r.Phase == ExtractPhase.Choose, 100 * Hz), Is.InRange(90 * Hz - 60, 90 * Hz + 2));
        }

        [Test]
        public void TheChargeTrickle_DropsEvery8Seconds()   // GDD-D102: every 8 s (was 6)
        {
            Assert.AreEqual(8f, RulesProfile.Default.TrickleEvery);
            var r = AtCharge(); int t0 = r.Tick;
            var ev = Run(r, 17 * Hz);
            var spawns = ev.FindAll(e => e.ev.Type == HlEv.EnemySpawn);
            CollectionAssert.AreEqual(new[] { 8 * Hz, 16 * Hz }, spawns.ConvertAll(e => e.tick - t0));
        }

        // GDD-D103, D122: the charge trickle lands 80 to 120 m from the terminal (70 to 110 for the 45 m zone, 30 to 60 before), never inside the full zone, seeds 1 to 5.
        [Test]
        public void TheChargeTrickle_Lands80To120MetresOut_NeverInTheZone([Values(1, 2, 3, 4, 5)] int seed)
        {
            Assert.AreEqual(80f, HlTune.TrickleLo); Assert.AreEqual(120f, HlTune.TrickleHi);
            var r = AtCharge(1, seed); r.Charge = -10f;   // keep it charging
            var ev = Run(r, 60 * Hz, clearEnemies: true);
            var spawns = ev.FindAll(e => e.ev.Type == HlEv.EnemySpawn);
            Assert.GreaterOrEqual(spawns.Count, 7, $"seed {seed}: the trickle dropped");
            foreach (var s in spawns)
            {
                float d = (float)Math.Sqrt((s.ev.X - r.ExtractX) * (s.ev.X - r.ExtractX) + (s.ev.Z - r.ExtractZ) * (s.ev.Z - r.ExtractZ));
                Assert.That(d, Is.InRange(HlTune.TrickleLo - 0.01f, HlTune.TrickleHi * HlTune.OutsideWiden + 0.01f), $"seed {seed}");
                Assert.Greater(d, HlTune.ZoneRadius, $"seed {seed}: outside the zone");
            }
        }

        [Test]
        public void TheChargeTrickle_KeepsAtMostFourAlive()   // GDD-D102: cap 4 (was 6)
        {
            Assert.AreEqual(4, RulesProfile.Default.TrickleCap);
            var r = AtCharge(); r.Charge = -10f;   // keep it charging long enough
            Run(r, 50 * Hz);
            int trickle = 0; foreach (var e in r.Enemies) if (e.Alive && e.Trickle) trickle++;
            Assert.AreEqual(RulesProfile.Default.TrickleCap, trickle);
        }

        [Test]
        public void TheChargeTrickle_GrowsAt20Seconds_AndAWalkerJoinsAt30()
        {
            var r = AtCharge(); int t0 = r.Tick;
            var ev = Run(r, 33 * Hz, clearEnemies: true);
            List<int> At(int s) => ev.FindAll(e => e.ev.Type == HlEv.EnemySpawn && e.tick - t0 == s * Hz).ConvertAll(e => e.ev.B);
            CollectionAssert.AreEqual(new[] { (int)EnemyKind.Drone }, At(16));
            CollectionAssert.AreEqual(new[] { (int)EnemyKind.Drone, (int)EnemyKind.Drone }, At(24));
            CollectionAssert.AreEqual(new[] { (int)EnemyKind.Walker, (int)EnemyKind.Drone, (int)EnemyKind.Drone }, At(32));
            Assert.IsTrue(ev.Exists(e => e.ev.Type == HlEv.TrickleStep && e.ev.A == 1 && e.ev.B == 1));
        }

        [Test]
        public void TheTrickle_NeverGetsTheUnstuckDropIn([Values(false, true)] bool trickle)
        {
            // GDD Raid rules: trickle enemies are never recalled as stragglers (no Unstuck drop-in near the mechs). The plain walker is the control.
            var r = AtCharge(); Away(r, 0);
            var e = r.SpawnAt(EnemyKind.Walker, false, r.ExtractX, r.ExtractZ);
            e.Dropping = false; e.Trickle = trickle; e.State = EState.Hunt; e.StuckX = e.X; e.StuckZ = e.Z; e.StuckT = 0;
            var m = r.Mechs[0]; Assert.Greater((m.X - e.X) * (m.X - e.X) + (m.Z - e.Z) * (m.Z - e.Z), 30f * 30f, "out of the 30 m hold");
            float x = e.X, z = e.Z; r.Events.Clear();
            var unstick = typeof(Raid).GetMethod("unstick", BindingFlags.NonPublic | BindingFlags.Instance);
            for (int t = 0; t < 7 * Hz; t++) unstick.Invoke(r, new object[] { e, 1f / Hz });
            bool redeployed = r.Events.Exists(v => v.Type == HlEv.EnemySpawn && v.A == e.Id);
            Assert.AreEqual(!trickle, redeployed);
            if (trickle) { Assert.AreEqual(x, e.X); Assert.AreEqual(z, e.Z); Assert.AreEqual(0, r.RedeployUnstuck); }
        }

        [Test]
        public void TheTrickle_IsNeverMarked()
        {
            var r = AtApproach();
            ToPoint(r, 0); Run(r, 2 * Hz, use: true);
            for (int t = 0; t < 120 * Hz; t++)   // GDD-D120: the team mows the wave's minors as they land, so its list is spent and the charge trickle runs alongside the boss
            {
                r.Step(Frame(r)); r.Events.Clear();
                foreach (var e in r.Enemies) if (e.Alive && !e.Dropping && !e.Trickle && e.Id != r.ChargeBossId) e.Alive = false;
            }
            Assert.IsTrue(r.Enemies.Exists(e => e.Trickle), "the charge trickle is down");
            Assert.IsTrue(r.Enemies.Exists(e => !e.Trickle && e.Marked), "the wave (its boss) was marked");
            Assert.IsFalse(r.Enemies.Exists(e => e.Trickle && e.Marked));
        }

        [Test]
        public void ATrickleKill_PaysHalf_RoundedOnceWithTheOtherMultipliers()
        {
            // GDD Economy, "How kill bonuses combine": every multiplier multiplies, rounded once at the end. A walker (8 to 10 cubes) killed
            // normally pays rolled x 0.5 (normal) x 0.5 (trickle) x the level scale; the old double rounding paid 3 for a rolled 10.
            var P = RulesProfile.Default;
            var r = AtCharge(); r.Mechs[0].Combo = 1;
            var e = r.SpawnAt(EnemyKind.Walker, false, r.ExtractX + 20, r.ExtractZ);
            e.Trickle = true; e.LastBy = 0; e.LastKind = HitKind.Light; e.LastGrade = Grade.Good;
            var rng = r.Rng; int rolled = HlTune.WalkerScrapMin + rng.Range(0, HlTune.WalkerScrapMax - HlTune.WalkerScrapMin + 1);
            Kill(r, e);
            var ev = r.Events.FindLast(v => v.Type == HlEv.EnemyKilled);
            int expected = (int)Math.Round(rolled * P.NormalKillScrap * P.TrickleScrap * LevelScale.Scrap(P, r.LevelNo));
            Assert.AreEqual(expected, (int)ev.V);
        }

        // ---- the end

        [Test]
        public void AFullCharge_OpensTheChoice()
        {
            var r = AtCharge(); r.Charge = 0.9999f;
            var ev = Run(r, 1);
            Assert.IsTrue(ev.Exists(e => e.ev.Type == HlEv.ChargeDone));
            Assert.IsTrue(ev.Exists(e => e.ev.Type == HlEv.ChooseStart));
            Assert.IsTrue(r.Choosing); Assert.AreEqual(ExtractPhase.Choose, r.Phase);
        }

        [Test]
        public void Enter_ExtractsEveryLivingMech_WhereverItStands()
        {
            var r = AtCharge(2); r.Charge = 0.9999f; Run(r, 1);
            Away(r, 1); r.Mechs[0].Scrap = 7; r.Mechs[1].Scrap = 11;
            var f = Frame(r); f[1] = Idle(r.Mechs[1], PilotInput.Extract);
            r.Step(f);
            Assert.AreEqual(RaidState.Extracted, r.State);
            Assert.AreEqual(18, r.Banked);
        }

        [Test]
        public void FloorCubes_AreLostAtTheExtract()
        {
            var r = AtCharge(); r.Charge = 0.9999f; Run(r, 1);
            r.Scraps.Add(new ScrapCube { X = r.ExtractX + 60, Y = r.ExtractY + 1, Z = r.ExtractZ, Settled = true, Worth = 5 });
            int floor = 0; foreach (var s in r.Scraps) floor += s.Worth;
            int had = r.Mechs[0].Scrap;
            r.Step(new[] { Idle(r.Mechs[0], PilotInput.Extract) });
            Assert.AreEqual(RaidState.Extracted, r.State);
            Assert.AreEqual(had, r.Mechs[0].Scrap); Assert.AreEqual(had, r.Banked);
            Assert.AreEqual(floor, r.CubesLost);
            Assert.AreEqual(floor, r.Events.Find(e => e.Type == HlEv.Extracted).B);
        }

        [Test]
        public void TheWaveTwist_MovesWave4sBand()
        {
            var plan = LevelPlan.For(1, 2); plan.Twist = Twist.Wave5Elsewhere;
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed, null, null, 2, plan);
            Assert.AreEqual(3, r.BandOf(4)); Assert.AreEqual(5, r.BandOf(5));
            Assert.AreEqual("Wave 4 lands in another band", LevelPlan.Desc(Twist.Wave5Elsewhere));
        }

        // ---- D97: standing still

        static PilotInput Walk(Mech m, float dir) => PilotInput.Make(dir, 0, m.X + 40 * dir, m.Y + HlTune.EyeHeight, m.Z, 0);

        [Test]
        public void AStillMech_LosesItsComboAfter8Seconds()
        {
            var r = new Raid(HlTune.Seed, 1, false); var m = r.Mechs[0];
            m.Combo = 2; m.ComboT = 0;
            for (int t = 0; t < 8 * Hz - 10; t++) r.Step(new[] { Idle(m) });
            Assert.IsTrue(m.Still); Assert.AreEqual(2, m.Combo);
            for (int t = 0; t < 12; t++) r.Step(new[] { Idle(m) });
            Assert.AreEqual(1, m.Combo);
        }

        [Test]
        public void AMovingMech_KeepsItsComboFor16Seconds()
        {
            var r = new Raid(HlTune.Seed, 1, false); var m = r.Mechs[0];
            int t = 0;
            float Dir() => (t / (4 * Hz)) % 2 == 0 ? 1f : -1f;
            for (; t < 3 * Hz; t++) r.Step(new[] { Walk(m, Dir()) });
            Assert.IsFalse(m.Still);
            m.Combo = 2; m.ComboT = 0;
            for (int k = 0; k < 16 * Hz - 10; k++, t++) { r.Step(new[] { Walk(m, Dir()) }); Assert.IsFalse(m.Still, $"tick {k}"); }
            Assert.AreEqual(2, m.Combo);
            for (int k = 0; k < 12; k++, t++) r.Step(new[] { Walk(m, Dir()) });
            Assert.AreEqual(1, m.Combo);
        }

        [Test]
        public void Bandwidth_GainsTheSame_StillOrMoving()
        {
            float Gain(bool moving)
            {
                var r = new Raid(HlTune.Seed, 1, false); var m = r.Mechs[0];
                for (int t = 0; t < 3 * Hz; t++) r.Step(new[] { moving ? Walk(m, 1) : Idle(m) });
                Assert.AreEqual(!moving, m.Still);
                float before = m.Bw.Value;
                r.SpawnAt(EnemyKind.Drone, false, m.X + 20, m.Z); r.SpawnAt(EnemyKind.Walker, false, m.X + 30, m.Z);
                r.DevKillAll();
                return m.Bw.Value - before;
            }
            float still = Gain(false), moving = Gain(true);
            Assert.Greater(still, 0f);
            Assert.AreEqual(moving, still, 1e-5f);
        }

        // ---- the whole loop, determinism and the input

        static (Raid raid, InputLog log, bool activated, bool charged) Autopilot(int seed)
        {
            var r = new Raid(seed, 1); var ap = new HlAutopilot(0); var log = new InputLog(seed, 1); var inp = new PilotInput[1];
            bool act = false, chg = false;
            for (int t = 0; t < 40 * 60 * Hz && r.State == RaidState.Playing; t++)
            {
                inp[0] = ap.Next(r); log.Record(inp); r.Step(inp);
                foreach (var e in r.Events) { if (e.Type == HlEv.Activated) act = true; if (e.Type == HlEv.ChargeDone) chg = true; }
                r.Events.Clear();
            }
            return (r, log, act, chg);
        }

        [Test]
        // The plain autopilot walks the whole loop to the charge: it reaches the terminal, holds E, kills or outlasts the boss and holds the zone
        // past half. Since review round 2 (trickle pay rounded once, no Unstuck drop-in for the trickle) it extracts level 1 solo on 0 of 20
        // seeds (best: seed 2 at 93%, seed 7 at 92%, seed 20 at 90%; see TheAutopilot_ExtractRate_Seeds1To20). Round 1 extracted on seeds 2
        // and 4 of 1 to 5 by the luck of the draw. With the 16 m zone (kr0 2026-11-11) the district and the run move: it extracts on 1 of 20
        // (seed 2) and holds past half on seeds 2, 6, 9, 10, 16 and 18; seed 4 now dies to the boss. A difficulty watch item for game-feel and
        // the sweep, not a rule; the extract itself is tested by Enter_ExtractsEveryLivingMech_WhereverItStands. GDD-D103 (2026-11-12: the
        // terminal, the 30 m zone, every drop and redeploy 45 m or more from the terminal after the activation, no landing hit from the boss's
        // drop on it): it activates on 18 of 20 and extracts on 6 (3, 9, 15, 16, 19, 20); past half also on 2, 4, 5 and 10. GDD-D107 (2026-11-13:
        // the light approach trickle, the Overclock rework): it activates on 20 of 20 and extracts on 12 (1, 2, 5, 7, 8, 10, 13, 14, 15, 16, 19, 20);
        // seed 3 now dies in the charge at 39%, so the pair is 5 and 10. GDD-D105 (2026-11-13: wave 5's Elite lands 18 m from the terminal, away
        // from the activator, not on it): it activates on 20 of 20 and extracts on 7 (1, 2, 5, 7, 12, 13, 14); 10 dies to the Elite, so the pair is
        // 5 and 7. The drop is a difficulty watch item for the sweep: the Elite now walks in on the pilot holding the terminal. GDD-D108 to D111 (2026-11-14: the 45 m zone,
        // the Juggernaut at wave 5 eased to 450 health at level 1, faster, with its drone throw): it extracts on 11 of 20 (7, 8, 9, 11, 12, 13, 15, 16, 17, 18, 20); seed 5 now dies to the
        // boss at 47 health left. (The test is now a property check over seeds 1 to 8, not a fixed pair.) The level 3 pair extracts 4 of 20 after the retune (tuning-runs/2026-11-14-juggernaut-extract-rate.md).
        public void TheAutopilot_ReachesWaveFive_AndMeetsTheJuggernaut_OnSomeSeed_Level1Solo()
        {
            // The rule: wave 5's boss is the Juggernaut, and the plain autopilot gets the level 1 solo raid through waves 1 to 4 and the activation to it on at least one of
            // seeds 1 to 32. Until 2026-11-20 this also asked for the Extract prompt on one seed (the floor had already fallen to 1 of 32 after GDD-D138 and D142). With GDD-D147's
            // faster chase and shoulder bash and GDD-D149's walker pack (kr0 2026-11-20: "make it chase and run faster", "pack of wolves") no seed of 1 to 32 extracts on kr0-linux;
            // beating the boss is now a skill check the scripted autopilot is not built for, so the extract rate is a sweep watch item (Sweep, tuning-runs/), not a unit test.
            int met = 0; string last = "";
            for (int seed = 1; seed <= 32 && met == 0; seed++)
            {
                var r = new Raid(seed, 1); var ap = new HlAutopilot(0); var inp = new PilotInput[1];
                for (int t = 0; t < 40 * 60 * Hz && r.State == RaidState.Playing && met == 0; t++)
                {
                    inp[0] = ap.Next(r); r.Step(inp);
                    foreach (var e in r.Events) if (e.Type == HlEv.EnemySpawn && e.B == (int)EnemyKind.Boss && r.Wave == 5) met++;
                    r.Events.Clear();
                }
                last = $"seed {seed}: state {r.State} phase {r.Phase} wave {r.Wave} charge {r.Charge:0.00}";
            }
            Assert.Greater(met, 0, "a seed of 1 to 32 met the Juggernaut at wave 5; last: " + last);
        }

        // One sweep row set: seeds 1 to `seeds`, the plain autopilot(s), `players` mechs at `level`, the zone cut to `zone` metres when it is under the generator's (EX-3), the mech's top
        // speed `speed` (EX-2: 8 / (1 + 0.004 x (W - 100))). Per raid: the outcome, the boss's life (activation to its death), throws (BossThrow), mech hits by the burst, rams and orbs,
        // armour lost in the charge (EX-3: is the hold a timer?), Bandwidth gained from boss and drone kills at the end (EX-4).
        static string Sweep(int level, int players, int seeds, float zone = 45f, float? speed = null)
        {
            var sb = new System.Text.StringBuilder(); int ok = 0, throws = 0, hits = 0, extracted = 0; float charge = 0, bossLife = 0; int bossN = 0, lost = 0;
            for (int seed = 1; seed <= seeds; seed++)
            {
                var r = new Raid(seed, players, true, HlTune.Seed, speed, null, level);
                if (zone < r.Level.ExtractR) r.Level.ExtractR = (int)zone;
                var ap = new HlAutopilot[players]; for (int i = 0; i < players; i++) ap[i] = new HlAutopilot(i);
                var inp = new PilotInput[players];
                int th = 0, lobHit = 0, ram = 0, actTick = -1, downTick = -1; float inCharge = 0;
                for (int t = 0; t < 40 * 60 * Hz && r.State == RaidState.Playing; t++)
                {
                    for (int i = 0; i < players; i++) inp[i] = ap[i].Next(r);
                    var ph = r.Phase; r.Step(inp);
                    bool lob = false; foreach (var e in r.Events) if (e.Type == HlEv.LobImpact) lob = true;
                    foreach (var e in r.Events)
                    {
                        if (e.Type == HlEv.BossThrow) th++;
                        if (e.Type == HlEv.Activated) actTick = r.Tick;
                        if (e.Type == HlEv.BossDown) downTick = r.Tick;
                        if (e.Type == HlEv.MechHit) { if (lob && e.B == 0) lobHit++; else if (e.B == 1) ram++; if (ph == ExtractPhase.Charge) inCharge += e.V; }
                    }
                    r.Events.Clear();
                }
                bool win = r.State == RaidState.Extracted; if (win) ok++; else lost++;
                throws += th; hits += lobHit; charge += inCharge;
                float life = actTick >= 0 && downTick >= 0 ? (downTick - actTick) / (float)Hz : -1f; if (life >= 0) { bossLife += life; bossN++; }
                sb.Append($"seed {seed}: {r.State} phase {r.Phase} charge {r.Charge:0.00} {r.Tick / Hz} s | boss life {life:0} s throws {th} lob hits {lobHit} rams {ram} charge damage {inCharge:0} bw {r.Mechs[0].Bw.Value:0}\n");
            }
            return $"level {level} players {players} zone {zone} speed {(speed.HasValue ? speed.Value.ToString("0.00") : "default")}: extracted {ok}/{seeds}, boss life avg {(bossN > 0 ? bossLife / bossN : -1):0} s, throws/raid {(float)throws / seeds:0.0}, lob hits/raid {(float)hits / seeds:0.0}, charge damage/raid {charge / seeds:0}\n" + sb;
        }

        [Test, Explicit("a sweep report, not a rule: run by name")]
        // The plain autopilot's level 1 solo extract rate over seeds 1 to 20, for the sweep (reviewer round 1, open item 4). Always passes; read the message.
        public void TheAutopilot_ExtractRate_Seeds1To20() => Assert.Pass(Sweep(1, 1, 20));

        [Test, Explicit("a sweep report, not a rule: run by name")]
        // The plain autopilots' level 3 co-op extract rate over seeds 1 to 20 (two pilots, starter loadouts), the pair half of the Juggernaut plan's criterion (e).
        public void TheAutopilot_ExtractRate_Level3Pair_Seeds1To20() => Assert.Pass(Sweep(3, 2, 20));

        [Test, Explicit("a sweep report, not a rule: run by name")]
        // EX-3: the same sweeps with the zone cut to 30 m (the generator keeps its 94 m pad).
        public void TheAutopilot_ExtractRate_Zone30_Level1Solo_And_Level3Pair() => Assert.Pass(Sweep(1, 1, 20, 30f) + "\n" + Sweep(3, 2, 20, 30f));

        [Test, Explicit("a sweep report, not a rule: run by name")]
        // EX-3 fallback: a 40 m zone.
        public void TheAutopilot_ExtractRate_Zone40_Level1Solo_And_Level3Pair() => Assert.Pass(Sweep(1, 1, 20, 40f) + "\n" + Sweep(3, 2, 20, 40f));

        [Test, Explicit("a sweep report, not a rule: run by name")]
        // EX-2: level 1 solo at mech weights 60, 100, 130 and 160 (top speed 8 / (1 + 0.004 x (W - 100)): 9.5, 8, 7.2, 6.45 m/s), seeds 1 to 10.
        public void TheAutopilot_ExtractRate_ByMechWeight()
        {
            var sb = new System.Text.StringBuilder();
            foreach (int w in new[] { 60, 100, 130, 160 }) sb.Append($"W {w}: " + Sweep(1, 1, 10, 45f, 8f / (1f + 0.004f * (w - 100))) + "\n");
            Assert.Pass(sb.ToString());
        }

        [Test]
        public void AReplayThroughTheExtraction_GivesTheSameHash()
        {
            var (r, log, act, _) = Autopilot(2);
            Assert.IsTrue(act);
            Assert.AreEqual(r.StateHash(), log.Replay().StateHash());
        }

        // Workstream A's note: a dash press on siege treads says why it did nothing (B 4).
        [Test]
        public void SiegeTreads_DenyADashPressWithAReason()
        {
            var l = Loadout.Starter(); l.Fitted[(int)Parts.Get("treads").Slot] = "treads";
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed, null, new[] { l }); var m = r.Mechs[0];
            Assert.IsTrue(m.Stats.NoDash);
            r.Step(new[] { Idle(m, PilotInput.Dash) });
            Assert.IsTrue(r.Events.Exists(e => e.Type == HlEv.DashDenied && e.B == 4));
        }

        [Test]
        public void TheUseBit_IsInTheInputAndItsEquality()
        {
            var a = PilotInput.Make(0, 0, 1, 2, 3, 0); var b = a.WithUse(true);
            Assert.IsFalse(a.Using); Assert.IsTrue(b.Using); Assert.AreNotEqual(a, b);
            Assert.IsFalse(b.WithUse(false).Using);
        }
    }
}
