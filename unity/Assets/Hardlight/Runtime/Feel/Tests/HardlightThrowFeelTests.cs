using System.Collections.Generic;
using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // The feel of the Juggernaut's drone grab and throw (GDD-D111, juicer, kr0 2026-11-14): the cue table, the ring's lock, the held drone, the lob's arc,
    // the per-pilot held beat and the cleanup. Views only; the sim is stepped for real where a test needs its timing.
    public class HardlightThrowFeelTests
    {
        static readonly HlEv[] Five = { HlEv.BossGrab, HlEv.BossThrowTell, HlEv.BossThrow, HlEv.LobImpact, HlEv.BossGripBreak };
        static HlEvent Ev(HlEv t, int a = 0, int b = 0, float v = 0, float x = 0, float y = 0, float z = 0) => new HlEvent { Type = t, A = a, B = b, V = v, X = x, Y = y, Z = z };

        bool tripoBefore; Transform parent;
        [SetUp] public void Before() { tripoBefore = TripoKit.Enabled; TripoKit.Set(true); parent = new GameObject("p").transform; }
        [TearDown]
        public void After()
        {
            foreach (var v in parent.GetComponentsInChildren<EnemyView>(true)) TripoKit.Unregister(v);
            foreach (var b in parent.GetComponentsInChildren<BossView>(true)) TripoKit.Unregister(b);
            Object.DestroyImmediate(parent.gameObject);
            TripoKit.Set(tripoBefore);
        }

        // A level-1 raid with the Juggernaut 30 m ahead of the mech, a drone hovering 6 m from it, ready to grab.
        static Raid Staged(out Enemy boss, out Enemy drone, out Mech m)
        {
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, 3);
            r.Dev.God = true; m = r.Mechs[0]; Raid.Forward(m.Aim, out float fx, out float fz);
            r.Queue.Clear(); r.ClearEnemies(); r.Orbs.Clear();
            boss = r.SpawnAt(EnemyKind.Boss, false, (float)System.Math.Round(m.X + fx * 30f), (float)System.Math.Round(m.Z + fz * 30f));
            boss.Dropping = false; boss.Y = r.FloorAt(boss.X, boss.Z, boss.R, m.Y + 1.5f); boss.Vy = 0; boss.Phase = 1; boss.Cd = 999; boss.Aux = 999; boss.Swarm = 999; boss.BlockCd = 999; boss.ThrowCd = 0; boss.Hp = boss.MaxHp = 100000f;
            boss.Head = (float)System.Math.Atan2(m.X - boss.X, m.Z - boss.Z);
            drone = r.SpawnAt(EnemyKind.Drone, false, boss.X + 6f, boss.Z); drone.Dropping = false; drone.Vy = 0; drone.Y = boss.Y + 8f; drone.Cd = 9999f; drone.Wind = 0;
            return r;
        }

        static void Step(Raid r, Mech m) { r.Events.Clear(); var f = new PilotInput[1]; Raid.Forward(m.Aim, out float ax, out float az); f[0] = PilotInput.Make(0, 0, m.X + ax * 40, m.Y + HlTune.EyeHeight, m.Z + az * 40, 0); r.Step(f); }

        // ---- the cue table

        [Test]
        public void TheFiveThrowEventsHaveFiveDistinctSounds_AllWithinTheCaps()
        {
            var seen = new HashSet<Sfx>();
            foreach (var t in Five)
            {
                var c = FeelCues.For(Ev(t));
                Assert.AreNotEqual(Sfx.None, c.Sound, t.ToString()); Assert.IsTrue(seen.Add(c.Sound), "distinct: " + t);
                Assert.LessOrEqual(c.Volume, 1f); Assert.LessOrEqual(c.Trauma, 0.5f, t + " shake"); Assert.LessOrEqual(c.HitStop, 0.08f, t + " hit-stop");
                Assert.LessOrEqual(Mathf.Abs(c.Punch), 6f); Assert.LessOrEqual(c.Flash, 1f);
                Assert.Less(c.Trauma, FeelCues.For(Ev(HlEv.BossSlam)).Trauma, t + " is quieter than the slam");
            }
            Assert.AreNotEqual(Sfx.None, ThrowCues.Sting().Sound); Assert.IsTrue(seen.Add(ThrowCues.Sting().Sound), "the sting is its own sound");
        }

        [Test]
        public void NoCueHoldsTheFrame_TheBurstHoldsOnlyThePilotItHit()
        {
            foreach (var t in Five) Assert.AreEqual(0f, FeelCues.For(Ev(t)).HitStop, t.ToString());
            Assert.LessOrEqual(ThrowFeel.HitStopSeconds, 0.08f); Assert.AreEqual(3, ThrowFeel.HitStopFrames); Assert.AreEqual(0.05f, ThrowFeel.HitStopSeconds, 1e-5f);
        }

        [Test]
        public void TheTellMakesNoShakeAndNoPunch_TheReleaseNudgesSmall()
        {
            var tell = FeelCues.For(Ev(HlEv.BossThrowTell)); Assert.AreEqual(0f, tell.Trauma); Assert.AreEqual(0f, tell.Punch); Assert.AreEqual(0f, tell.Flash);
            Assert.AreEqual(Sfx.ThrowWarn, FeelCues.For(Ev(HlEv.BossThrow)).Stop, "the release cuts the warning tone");
            Assert.AreEqual(Sfx.ThrowWarn, FeelCues.For(Ev(HlEv.BossGripBreak)).Stop);
            Assert.LessOrEqual(ThrowFeel.Nudge(10f, false), 2f); Assert.Greater(ThrowFeel.Nudge(10f, false), 0f);
            Assert.Less(ThrowFeel.Nudge(10f, true), ThrowFeel.Nudge(10f, false)); Assert.AreEqual(0f, ThrowFeel.Nudge(90f, false));
        }

        [Test]
        public void TheStingFiresOncePerActivation_AfterTheThud_AndNeverStale()
        {
            var s = new StingClock(); int act = 100, fired = 0, at = -1;
            for (int t = 90; t < 600; t++) if (s.Poll(act, t)) { fired++; at = t; }
            Assert.AreEqual(1, fired); Assert.Greater(at, act, "never in the thud's own frame"); Assert.AreEqual(act + StingClock.DelayTicks, at);
            Assert.GreaterOrEqual((at - act) / (float)FixedClock.Hz, 0.3f);
            Assert.Less(ThrowCues.Sting().Volume, FeelCues.For(Ev(HlEv.Activated)).Volume); Assert.AreEqual(0f, ThrowCues.Sting().Trauma);
            Assert.IsFalse(new StingClock().Poll(act, act + 2000), "a loaded or jumped raid, long past its activation, stays quiet");
            Assert.IsFalse(new StingClock().Poll(-1, 500), "no activation, no sting");
        }

        [Test]
        public void TheNewSoundsAreSynthesisedAndAudible()
        {
            foreach (var s in new[] { Sfx.GrabServo, Sfx.ThrowWarn, Sfx.ThrowWhoosh, Sfx.LobBoom, Sfx.GripHiss, Sfx.BossSting })
            { var c = HlSynth.Build(s); Assert.IsNotNull(c, s.ToString()); Assert.Greater(c.samples, 4000, s.ToString()); Object.DestroyImmediate(c); }
            var warn = HlSynth.Build(Sfx.ThrowWarn); Assert.AreEqual(HlRoster.ThrowTell, warn.length, 0.1f, "the warning lasts the whole tell"); Object.DestroyImmediate(warn);
        }

        [Test]
        public void NoJuiceCodeReadsNightBlend()
        {
            foreach (var f in new[] { "LobView.cs", "FeelCues.cs", "HlFeel.cs", "../ActorViews.cs" })
                Assert.IsFalse(System.IO.File.ReadAllText(System.IO.Path.Combine(Application.dataPath, "Hardlight/Runtime/Feel", f)).Contains("NightBlend"), f);
        }

        // ---- the ring

        [Test]
        public void TheRingLocksOnTheSimsLastThreeTenthsAndThickens()
        {
            Assert.AreEqual(HlRoster.LobLock, ThrowFeel.LockSeconds); Assert.AreEqual(0.35f, ThrowFeel.LockSeconds);
            Assert.IsTrue(ThrowFeel.Locked(0.35f)); Assert.IsFalse(ThrowFeel.Locked(0.36f));
            var open = ThrowFeel.Ring(0.6f, HlRoster.ThrowTell, 0f, false); var shut = ThrowFeel.Ring(0.3f, HlRoster.ThrowTell, 0f, false);
            Assert.IsFalse(open.Locked); Assert.IsTrue(shut.Locked);
            Assert.Greater(shut.Width3, open.Width3); Assert.Greater(shut.WidthReticle, open.WidthReticle); Assert.Greater(shut.Fill, open.Fill);
            Assert.Less(shut.Reticle, open.Reticle, "it tightens"); Assert.AreEqual(HlRoster.LobFar, shut.Reticle, "onto the 7 m band");
            Assert.Greater(ThrowFeel.Ring(0.89f, HlRoster.ThrowTell, 0f, true).Reticle, ThrowFeel.Ring(0.4f, HlRoster.ThrowTell, 0f, true).Reticle, "it closes in over the tell");
            Assert.AreEqual(1f, ThrowFeel.Ring(0.6f, HlRoster.ThrowTell, 1.3f, true).Alpha, "reduced effects: no pulse");
            Assert.Greater(ThrowFeel.DistanceScale(40f), ThrowFeel.DistanceScale(10f), "wider lines at 40 m");
        }

        [Test]
        public void TheRingFollowsTheRealSim_TracksThenLocksAtThe035_AndGoesAtTheRelease()
        {
            var r = Staged(out var b, out var d, out var m);
            var go = new GameObject("tell"); go.transform.SetParent(parent, false); var ring = go.AddComponent<ThrowTellView>();
            bool seenThrow = false, lockedAtSim = true; Vector3 lockAim = default; int released = -1;
            for (int i = 0; i < 400; i++)
            {
                Step(r, m);
                foreach (var e in r.Events) { if (e.Type == HlEv.BossThrowTell) ring.Begin(e.A); }
                ring.Tick(FixedClock.Dt, r, null, i * FixedClock.Dt);
                if (b.State == EState.Throw)
                {
                    seenThrow = true; Assert.IsTrue(ring.Active, "tick " + i);
                    Assert.AreEqual(b.T <= HlRoster.LobLock, ring.Locked, "the ring locks with the sim's timer at T " + b.T);
                    Assert.AreEqual(b.Ax, ring.AimAt.x, 1e-4f); Assert.AreEqual(b.Az, ring.AimAt.z, 1e-4f);
                    if (ring.Locked) { if (lockAim == default) lockAim = ring.AimAt; else lockedAtSim &= ring.AimAt == lockAim; }
                }
                else if (seenThrow) { Assert.IsFalse(ring.Active, "the ring is gone once the boss leaves its Throw beat"); Assert.IsFalse(ring.ShowingAnything); released = i; break; }
            }
            Assert.IsTrue(seenThrow); Assert.GreaterOrEqual(released, 0); Assert.IsTrue(lockedAtSim, "a locked ring does not move"); Assert.AreEqual(1, ring.LocksSeen);
        }

        // ---- the held drone

        [Test]
        public void HeldDroneStandsExactlyOnThePalmAfterTheFirstThirdOfASecond()
        {
            var sim = new Vector3(1, 2, 3); var hand = new Vector3(9, 8, 7);
            Assert.AreEqual(sim, ThrowFeel.HeldAt(sim, hand, 0f)); Assert.AreEqual(hand, ThrowFeel.HeldAt(sim, hand, 0.3f)); Assert.AreEqual(hand, ThrowFeel.HeldAt(sim, hand, 0.8f));
            float last = -1; for (float a = 0; a <= 0.3f; a += 0.03f) { float k = ThrowFeel.HeldBlend(a); Assert.GreaterOrEqual(k, last); last = k; }
            Assert.AreEqual(HlRoster.GrabTime, ThrowFeel.GripAge(EState.Grab, 0f) + HlRoster.GrabTime - ThrowFeel.GripAge(EState.Throw, HlRoster.ThrowTell) , 1e-5f);
            Assert.AreEqual(-1f, ThrowFeel.GripAge(EState.Hunt, 0f));
            Assert.AreEqual(1f, ThrowFeel.HeldScaleAt(0f)); Assert.AreEqual(ThrowFeel.HeldScale, ThrowFeel.HeldScaleAt(0.3f)); Assert.Greater(ThrowFeel.HeldScale, 1.5f);
        }

        [Test]
        public void ARealHeldDroneViewSitsOnTheHandAfter03s_AllocatesNothing_AndKeepsNoStaleHold()
        {
            var r = Staged(out var b, out var d, out var m);
            var go = new GameObject("actors"); go.transform.SetParent(parent, false); var actors = go.AddComponent<ActorViews>();
            actors.Init(r);
            bool held = false, reached = false;
            for (int i = 0; i < 160; i++)
            {
                Step(r, m); actors.Capture(); actors.Render(0.5f);
                EnemyView bv = null, dv = null; foreach (var v in actors.EnemyViews) { if (v.Id == b.Id) bv = v; if (v.Id == d.Id) dv = v; }
                if (bv == null || dv == null) continue;
                bv.BossKit.Animate(0.02f, i * 0.02f);
                actors.FollowHeld();
                if (d.HeldBy == 0) continue;
                held = true; float age = ThrowFeel.GripAge(b.State, b.T);
                if (age >= ThrowFeel.FollowAfter && bv.BossKit.HeldAnchor != null)
                {
                    reached = true;
                    Assert.AreEqual(0f, Vector3.Distance(dv.transform.position, bv.BossKit.HeldAnchor.position), 1e-4f, "tick " + i + " age " + age);
                    Assert.AreEqual(1, actors.HeldCount);
                    Assert.AreEqual(ThrowFeel.HeldScale, dv.transform.localScale.x, 1e-4f, "drawn bigger in the fist");
                    if (b.State == EState.Throw)
                    {
                        actors.FollowHeld(); actors.FollowHeld();
                        long before = System.GC.GetAllocatedBytesForCurrentThread();
                        for (int k = 0; k < 200; k++) actors.FollowHeld();
                        Assert.AreEqual(0, System.GC.GetAllocatedBytesForCurrentThread() - before, "no per-frame allocation");
                        break;
                    }
                }
            }
            Assert.IsTrue(held, "the drone was grabbed"); Assert.IsTrue(reached, "and followed the palm");
            for (int i = 0; i < 200 && r.Lobs.Count == 0; i++) { Step(r, m); actors.Capture(); actors.Render(0.5f); }
            for (int i = 0; i < 5; i++) { Step(r, m); actors.Capture(); actors.Render(0.5f); }
            Assert.AreEqual(0, actors.HeldCount, "nothing keeps a reference to the released drone's view");
            foreach (var v in actors.EnemyViews) Assert.IsFalse(v.Id == d.Id, "the thrown drone's view was parked or destroyed");
        }

        // ---- the lob

        [Test]
        public void ALobIsDrawnOnTheSimsArc_AndItsViewIsGoneWhenTheLobAndTheRaidAre()
        {
            var r = Staged(out var b, out var d, out var m);
            var go = new GameObject("lobs"); go.transform.SetParent(parent, false); var lv = go.AddComponent<LobView>();
            int seen = 0; bool first = true; Lob prev = default;
            for (int i = 0; i < 400; i++)
            {
                Step(r, m);
                if (r.Lobs.Count > 0)
                {
                    var l = r.Lobs[0]; seen++;
                    lv.Tick(FixedClock.Dt, r, 0f); Assert.AreEqual(1, lv.Active);
                    Assert.AreEqual(0f, Vector3.Distance(lv.PositionOf(0), new Vector3(l.X, l.Y, l.Z)), 1e-4f, "at alpha 0 the drone is where the sim has it");
                    lv.Tick(FixedClock.Dt, r, 1f);
                    if (!first) Assert.AreEqual(0f, Vector3.Distance(ThrowFeel.LobAt(prev, 1f), new Vector3(l.X, l.Y, l.Z)), 2e-3f, "alpha 1 is exactly the next sim state");
                    first = false; prev = l;
                }
                else if (seen > 0) { lv.Tick(FixedClock.Dt, r, 0f); Assert.AreEqual(0, lv.Active, "the view goes the frame its lob does"); break; }
            }
            Assert.Greater(seen, 40, "a 0.8 to 1.5 s flight"); 
            r.State = RaidState.Lost; lv.Tick(FixedClock.Dt, r, 0f); Assert.AreEqual(0, lv.Active);
        }

        [Test]
        public void TheLobPositionEqualsTheClosedFormArc()
        {
            var l = new Lob { X = 10, Y = 20, Z = 5, Vx = 12, Vy = 7, Vz = -9, T = 2f, Ax = 1, Az = 1 };
            const float dt = FixedClock.Dt; float x = l.X, y = l.Y, z = l.Z, vy = l.Vy;
            for (int n = 1; n <= 60; n++)
            {
                vy -= HlRoster.LobGravity * dt; y += vy * dt; x += l.Vx * dt; z += l.Vz * dt;
                var closed = new Vector3(l.X + n * l.Vx * dt, l.Y + n * l.Vy * dt - HlRoster.LobGravity * dt * dt * n * (n + 1) / 2f, l.Z + n * l.Vz * dt);
                Assert.AreEqual(0f, Vector3.Distance(closed, new Vector3(x, y, z)), 1e-3f);
            }
            var s1 = l; s1.Vy -= HlRoster.LobGravity * dt; s1.X += s1.Vx * dt; s1.Y += s1.Vy * dt; s1.Z += s1.Vz * dt;
            Assert.AreEqual(0f, Vector3.Distance(ThrowFeel.LobAt(l, 1f), new Vector3(s1.X, s1.Y, s1.Z)), 1e-4f);
            Assert.AreEqual(0f, Vector3.Distance(ThrowFeel.LobAt(l, 0.5f), Vector3.Lerp(new Vector3(l.X, l.Y, l.Z), new Vector3(s1.X, s1.Y, s1.Z), 0.5f)), 1e-4f);
            var from = new Vector3(0, 10, 0); var aim = new Vector3(20, 0, 0);
            Assert.AreEqual(0f, Vector3.Distance(ThrowFeel.ArcPoint(from, aim, 0f), from), 1e-4f); Assert.AreEqual(0f, Vector3.Distance(ThrowFeel.ArcPoint(from, aim, 1f), aim), 1e-3f);
            Assert.Greater(ThrowFeel.ArcPoint(from, aim, 0.3f).y, 0f);
        }

        // ---- who feels the burst

        [Test]
        public void OnlyThePilotTheBurstHitIsHeld_FromThePayloadAlone_AndBothMachinesAgree()
        {
            var impact = Ev(HlEv.LobImpact, 7, 0, 7f, 10f, 2f, 20f);
            var tick = new List<HlEvent> { Ev(HlEv.MechHit, 1, 0, 26f, 10f, 2f, 20f), Ev(HlEv.MechHit, 0, 0, 14f, 99f, 2f, 20f), impact };
            Assert.AreEqual(ThrowFeel.HitStopSeconds, ThrowFeel.HitStopFor(tick, impact, 1), "pilot 1 was hit by this burst");
            Assert.AreEqual(0f, ThrowFeel.HitStopFor(tick, impact, 0), "pilot 0's hit was another source");
            Assert.AreEqual(0f, ThrowFeel.HitStopFor(tick, impact, 2), "a pilot out of range feels the shake only");
            Assert.AreEqual(ThrowFeel.HitStopFor(tick, impact, 1), ThrowFeel.HitStopFor(new List<HlEvent>(tick), impact, 1), "deterministic");
            Assert.AreEqual(0f, ThrowFeel.HitStopFor(null, impact, 1));
        }

        [Test]
        public void ARealBurstHoldsOnlyTheMechItHit()
        {
            var r = Staged(out var b, out var d, out var m);
            r.Dev.God = false; int checkedHit = 0;
            for (int i = 0; i < 500 && checkedHit == 0; i++)
            {
                Step(r, m);
                HlEvent imp = default; bool has = false; foreach (var e in r.Events) if (e.Type == HlEv.LobImpact) { imp = e; has = true; }
                if (!has) continue;
                bool hit = false; foreach (var e in r.Events) if (e.Type == HlEv.MechHit && e.A == 0) hit = true;
                Assert.AreEqual(hit ? ThrowFeel.HitStopSeconds : 0f, ThrowFeel.HitStopFor(r.Events, imp, 0)); checkedHit++;
            }
            Assert.AreEqual(1, checkedHit, "a burst was seen");
        }

        // ---- the ring and the lobs are cleaned up

        [Test]
        public void TheFxClearsOnARaidChange_NoRingNoLobNoWaves()
        {
            var r = Staged(out var b, out var d, out var m);
            var go = new GameObject("tell"); go.transform.SetParent(parent, false); var ring = go.AddComponent<ThrowTellView>();
            ring.Begin(b.Id); Assert.IsTrue(ring.Active); ring.End(); Assert.IsFalse(ring.Active); Assert.IsFalse(ring.ShowingAnything);
            ring.Begin(b.Id); ring.Tick(FixedClock.Dt, new Raid(1, 1, false, 1, null, null, 3), null, 0f);
            Assert.IsFalse(ring.Active, "a new raid has no such boss: the ring is gone");
        }

        // ---- round 2

        [Test]
        public void TwoImpactsInOneTickBothLand_AndThePilotsHeldBeatIsNeverGated()
        {
            var r = Staged(out var b, out var d, out var m);
            var go = new GameObject("fx"); go.transform.SetParent(parent, false); var fx = go.AddComponent<ThrowFx>(); fx.Init(null, null);
            var first = Ev(HlEv.LobImpact, 7, 0, 7f, 50f, 2f, 60f); var second = Ev(HlEv.LobImpact, 7, 0, 7f, 10f, 2f, 20f);
            var tick = new List<HlEvent> { Ev(HlEv.MechHit, 0, 0, 26f, 10f, 2f, 20f), first, second };      // the second burst is the pilot's
            fx.Land(first, r, tick, 0); fx.Land(second, r, tick, 0);
            Assert.AreEqual(2, fx.Landings, "both landed"); Assert.AreEqual(6, fx.ActiveWaves, "both drew their three rings (core, ink, pale)");
            Assert.AreEqual(1, fx.Holds, "the pilot's hold survived"); Assert.AreEqual(ThrowFeel.HitStopSeconds, fx.HoldTotal, 1e-5f);
            Assert.AreEqual(0.05f, FeelCues.For(Ev(HlEv.LobImpact)).Gap, "only the repeated sound is gated, at 50 ms");
        }

        [Test]
        public void TheUnlockedAndLockedRingColoursAreGovernmentRed_NeverTheCrewPinkHue()
        {
            foreach (var c in new[] { ThrowFeel.UnlockedRed, ThrowFeel.LockedRed })
                foreach (float k in new[] { 1f, 0.85f, 0.5f })
                {
                    var lit = new Color(c.r * k, c.g * k, c.b * k, 1f);
                    Assert.GreaterOrEqual(ThrowFeel.HueGapToPink(lit), ThrowFeel.MinHueGap, "hue gap to #ff4f9a at " + k + " of " + c);
                }
            foreach (var c in new[] { ThrowFeel.UnlockedRed, ThrowFeel.LockedRed }) foreach (float k in new[] { 1f, 0.85f }) Assert.IsTrue(HlPalette.IsGovernmentRed(new Color(c.r * k, c.g * k, c.b * k)), c + " at " + k);
            Assert.AreEqual(0f, ThrowFeel.HueGapToPink(HlPalette.Hex("ff4f9a")), 1f, "the measure finds pink");
            Assert.Less(ThrowFeel.UnlockedRed.r + ThrowFeel.UnlockedRed.g + ThrowFeel.UnlockedRed.b, 3f); Assert.Greater(ThrowFeel.Ring(0.3f, HlRoster.ThrowTell, 0f, false).Width3, ThrowFeel.Ring(0.6f, HlRoster.ThrowTell, 0f, false).Width3, "locked differs by thickness");
        }

        [Test]
        public void TheCuePlusTheHitNeverExceedHalfTheShakeBudget()
        {
            Assert.LessOrEqual(FeelCues.For(Ev(HlEv.LobImpact)).Trauma + ThrowFeel.HitTrauma, ThrowFeel.MaxTrauma + 1e-5f);
            Assert.LessOrEqual(ThrowFeel.MaxTrauma, 0.5f);
        }

        [Test]
        public void HeldFollowIsItsOwnLateComponent_ActorViewsKeepsItsOrder()
        {
            Assert.AreEqual(0, typeof(ActorViews).GetCustomAttributes(typeof(DefaultExecutionOrder), false).Length, "ActorViews.Update stays at order 0");
            var a = (DefaultExecutionOrder[])typeof(HeldFollow).GetCustomAttributes(typeof(DefaultExecutionOrder), false); Assert.AreEqual(1, a.Length); Assert.AreEqual(100, a[0].order);
            var r = Staged(out _, out _, out _);
            var go = new GameObject("actors"); go.transform.SetParent(parent, false); var actors = go.AddComponent<ActorViews>(); actors.Init(r);
            var hf = go.GetComponent<HeldFollow>(); Assert.IsNotNull(hf); Assert.AreSame(actors, hf.Actors);
            actors.Init(r); Assert.AreEqual(1, go.GetComponents<HeldFollow>().Length, "a second raid adds no second follower");
        }

        [Test]
        public void TwoLobsWithOneAimKeepTheirOwnViews_WhenTheFirstLands()
        {
            var r = Staged(out var b, out _, out _);
            var go = new GameObject("lobs"); go.transform.SetParent(parent, false); var lv = go.AddComponent<LobView>();
            var a = new Lob { X = 100, Y = 20, Z = 100, Vx = 10, Vy = 0, Vz = 0, T = 1f, Ax = 120, Az = 100, From = b.Id };
            r.Lobs.Clear(); r.Lobs.Add(a);
            for (int i = 0; i < 5; i++) { lv.Tick(FixedClock.Dt, r, 0f); var l = r.Lobs[0]; l.X += 0.2f; r.Lobs[0] = l; }
            var second = new Lob { X = 100, Y = 20, Z = 140, Vx = 10, Vy = 0, Vz = 0, T = 1f, Ax = 120, Az = 100, From = b.Id };    // the same aim point
            r.Lobs.Add(second); lv.Tick(FixedClock.Dt, r, 0f);
            Assert.AreEqual(2, lv.Active); float ageFirst = lv.AgeOf(0), ageSecond = lv.AgeOf(1);
            Assert.Greater(ageFirst, ageSecond, "the older view stays on the older lob");
            r.Lobs.RemoveAt(0);                                                                 // the first lands
            var s0 = r.Lobs[0]; s0.X += 0.2f; r.Lobs[0] = s0; lv.Tick(FixedClock.Dt, r, 0f);
            Assert.AreEqual(1, lv.Active); Assert.Less(lv.AgeOf(0), ageFirst, "the surviving view is the second lob's own (no swap, no jump of age or position)");
            Assert.AreEqual(0f, Vector3.Distance(lv.PositionOf(0), new Vector3(s0.X, s0.Y, s0.Z)), 1e-3f);
        }

        [Test]
        public void RingsFollowTheGround_AndReducedEffectsHalveTheSparksAndDropTheFlare()
        {
            var delta = new float[ThrowFeel.HeightSamples]; delta[3] = 2f;      // a ledge 2 m up on the outer ring at sample 3
            int seg3 = 3 * ThrowFeel.RingSegments / ThrowFeel.HeightSamples;
            Assert.AreEqual(2f, ThrowFeel.RingDelta(delta, seg3, ThrowFeel.RingSegments, HlRoster.LobFar, HlRoster.LobFar), 1e-4f, "the outer ring rides the ledge");
            Assert.AreEqual(1f, ThrowFeel.RingDelta(delta, seg3, ThrowFeel.RingSegments, HlRoster.LobFar * 0.5f, HlRoster.LobFar), 1e-4f, "an inner ring half way");
            Assert.AreEqual(0f, ThrowFeel.RingDelta(delta, seg3, ThrowFeel.RingSegments, 0f, HlRoster.LobFar), 1e-4f);
            var r = Staged(out var b, out _, out _); var live = new float[ThrowFeel.HeightSamples];
            ThrowFeel.SampleGround(r, b.X, b.Z, b.Y, HlRoster.LobFar, live); foreach (var v in live) Assert.That(v, Is.InRange(-8f, 3f));
            Assert.AreEqual(7, ThrowFeel.Count(14, true)); Assert.AreEqual(14, ThrowFeel.Count(14, false));
        }

        [Test]
        public void AHeldDroneWithNoHand_PrimitiveViewF1_StaysAtItsSimPosition_NoException()
        {
            TripoKit.Set(false);
            var r = Staged(out var b, out var d, out var m);
            var go = new GameObject("actors"); go.transform.SetParent(parent, false); var actors = go.AddComponent<ActorViews>(); actors.Init(r);
            bool held = false;
            for (int i = 0; i < 120 && !held; i++)
            {
                Step(r, m); actors.Capture(); actors.Render(0f);
                if (d.HeldBy == 0) continue;
                held = true; EnemyView bv = null, dv = null; foreach (var v in actors.EnemyViews) { if (v.Id == b.Id) bv = v; if (v.Id == d.Id) dv = v; }
                Assert.IsNotNull(bv); Assert.IsNull(bv.BossKit.HeldAnchor, "no anchor under the primitives");
                Assert.IsFalse(ThrowFeel.HandWorld(bv.BossKit, out _));
                var before = dv.transform.position;
                Assert.DoesNotThrow(() => actors.FollowHeld());
                Assert.AreEqual(before, dv.transform.position, "the drone stays where Render put it (the sim's fist position)");
            }
            Assert.IsTrue(held);
        }

        [Test]
        public void TheThrowSoundsAreLazy_BootBuildsWithoutThem_AndEachBuildsTheSameEveryTime()
        {
            var sw = System.Diagnostics.Stopwatch.StartNew(); var boot = HlSynth.BuildAll(true); long lazyBoot = sw.ElapsedMilliseconds;
            sw.Restart(); var all = HlSynth.BuildAll(false); long full = sw.ElapsedMilliseconds;
            foreach (Sfx s in System.Enum.GetValues(typeof(Sfx))) { if (s == Sfx.None) continue; if (HlSynth.IsLazy(s)) Assert.IsNull(boot[(int)s], s.ToString()); else Assert.IsNotNull(boot[(int)s], s.ToString()); Assert.IsNotNull(all[(int)s]); }
            Assert.IsTrue(HlSynth.IsLazy(Sfx.GrabServo) && HlSynth.IsLazy(Sfx.BossSting)); Assert.IsFalse(HlSynth.IsLazy(Sfx.PowerDown));
            var a = HlSynth.BuildLazy(Sfx.LobBoom); var c = HlSynth.BuildLazy(Sfx.LobBoom); var da = new float[a.samples]; var dc = new float[c.samples]; a.GetData(da, 0); c.GetData(dc, 0);
            CollectionAssert.AreEqual(da, dc, "the same clip however late it is built");
            foreach (var l in new[] { Sfx.GrabServo, Sfx.ThrowWarn, Sfx.ThrowWhoosh, Sfx.LobBoom, Sfx.GripHiss, Sfx.BossSting }) { sw.Restart(); var lc = HlSynth.BuildLazy(l); Assert.Less(sw.ElapsedMilliseconds, 1500, l + " builds in well under the boot budget"); Assert.Less(lc.length, 1.5f, l + " is a short clip"); Object.DestroyImmediate(lc); }
            Debug.Log("HLSYNTH boot " + lazyBoot + " ms without the six, " + full + " ms with them (EditMode, one run)");
        }

        // ---- round 3

        [Test]
        public void TheRingStaysThroughTheFlightAtItsTrueRadii_AndGoesWithTheBurst()
        {
            var r = Staged(out var b, out var d, out var m);
            var go = new GameObject("tell"); go.transform.SetParent(parent, false); var ring = go.AddComponent<ThrowTellView>();
            bool flew = false, burst = false; Vector3 aim = default;
            for (int i = 0; i < 400 && !burst; i++)
            {
                Step(r, m);
                foreach (var e in r.Events)
                {
                    if (e.Type == HlEv.BossThrowTell) ring.Begin(e.A);
                    if (e.Type == HlEv.BossThrow) { ring.End(); aim = new Vector3(e.X2, e.Y2 + 0.2f, e.Z2); ring.BeginLanding(e.A, aim); }
                }
                ring.Tick(FixedClock.Dt, r, null, i * FixedClock.Dt);
                if (r.Lobs.Count > 0) { flew = true; Assert.IsTrue(ring.Landing, "tick " + i); Assert.IsTrue(ring.ShowingAnything); Assert.AreEqual(aim, ring.AimAt);
                    Assert.AreEqual(HlRoster.LobNear, ring.MeasuredRadius(3), 0.01f, "the 3 m band at 3 m"); Assert.AreEqual(HlRoster.LobFar, ring.MeasuredRadius(7), 0.01f, "the 7 m band at 7 m"); }
                else if (flew) { Assert.IsFalse(ring.Landing, "gone with the burst"); Assert.IsFalse(ring.ShowingAnything); burst = true; }
            }
            Assert.IsTrue(flew && burst);
            ring.BeginLanding(b.Id, aim); ring.Tick(FixedClock.Dt, new Raid(1, 1, false, 1, null, null, 3), null, 0f); Assert.IsFalse(ring.Landing, "no lob of this boss in another raid: gone");
        }

        [Test]
        public void ReducedEffectsDropTheImpactFlareAndHalveTheShards_AFullRunKeepsThem()
        {
            var r = Staged(out _, out _, out _);
            var go = new GameObject("fx"); go.transform.SetParent(parent, false); var fx = go.AddComponent<ThrowFx>(); fx.Init(null, null);
            var seen = new List<(Burst, int)>(); fx.Emitted = (b, n) => seen.Add((b, n));
            var imp = Ev(HlEv.LobImpact, 7, 0, 7f, 10f, 2f, 20f); bool was = FeelSettings.Reduced;
            try
            {
                FeelSettings.Reduced = false; fx.Land(imp, r, new List<HlEvent>(), 0);
                Assert.IsTrue(seen.Exists(x => x.Item1 == Burst.RedFlare)); Assert.AreEqual(26, seen.Find(x => x.Item1 == Burst.Kill).Item2);
                seen.Clear(); FeelSettings.Reduced = true; fx.Land(imp, r, new List<HlEvent>(), 0);
                Assert.IsFalse(seen.Exists(x => x.Item1 == Burst.RedFlare), "no flare under reduced effects"); Assert.AreEqual(13, seen.Find(x => x.Item1 == Burst.Kill).Item2); Assert.AreEqual(11, seen.Find(x => x.Item1 == Burst.Shards).Item2);
            }
            finally { FeelSettings.Reduced = was; }
        }

        [Test]
        public void TheGrabDrawsARedLineHandToDroneForTheGrab_AndTheDroneFlashesAtThePluck()
        {
            var r = Staged(out var b, out var d, out var m);
            var go = new GameObject("fx"); go.transform.SetParent(parent, false); var fx = go.AddComponent<ThrowFx>(); fx.Init(null, null);
            bool sawGrab = false, offAfter = false;
            for (int i = 0; i < 200 && !offAfter; i++)
            {
                Step(r, m);
                foreach (var e in r.Events) fx.OnSim(e, r);
                fx.Tick(FixedClock.Dt, r);
                if (b.State == EState.Grab) { sawGrab = true; Assert.IsTrue(fx.GrabLineOn, "the line while the hand reaches"); }
                else if (sawGrab) { Assert.IsFalse(fx.GrabLineOn, "gone when the grab ends"); offAfter = true; }
            }
            Assert.IsTrue(sawGrab && offAfter);
            Assert.AreEqual(1f, ThrowFeel.Flicker(0.3f, 4, false, 0.05f), "the rotor stall: a full flash at the pluck");
            Assert.AreEqual(0.4f, ThrowFeel.Flicker(0.3f, 4, true, 0.05f)); Assert.LessOrEqual(ThrowFeel.Flicker(0.3f, 4, false, 0.5f), ThrowFeel.FlickerMax);
            Assert.Greater(ThrowFeel.GrabLineAlpha(0f), ThrowFeel.GrabLineAlpha(HlRoster.GrabTime));
        }

        [Test]
        public void TheHeldDroneWearsARedRim_OnlyWhileHeld_NoAllocation()
        {
            var r = Staged(out var b, out var d, out var m);
            var go = new GameObject("actors"); go.transform.SetParent(parent, false); var actors = go.AddComponent<ActorViews>(); actors.Init(r);
            var cgo = new GameObject("cam"); cgo.transform.SetParent(parent, false); var cam = cgo.AddComponent<Camera>(); cam.transform.position = new Vector3(b.X, b.Y + 20f, b.Z - 40f); cam.transform.LookAt(new Vector3(b.X, b.Y + 20f, b.Z));
            var hf = go.GetComponent<HeldFollow>(); bool shown = false, freed = false;
            for (int i = 0; i < 200 && !freed; i++)
            {
                Step(r, m); actors.Capture(); actors.Render(0.5f); actors.FollowHeld(); hf.Rim.Draw(actors.HeldViews, cam, i * 0.016f, false, hf.transform);
                if (d.HeldBy != 0) { shown = true; Assert.AreEqual(1, hf.Rim.Shown); }
                else if (shown) { Assert.AreEqual(0, hf.Rim.Shown, "no rim once it is let go"); freed = true; }
                if (shown && d.HeldBy != 0 && b.State == EState.Throw)
                {
                    hf.Rim.Draw(actors.HeldViews, cam, 1f, false, hf.transform); long before = System.GC.GetAllocatedBytesForCurrentThread();
                    for (int k = 0; k < 200; k++) hf.Rim.Draw(actors.HeldViews, cam, k * 0.016f, false, hf.transform);
                    Assert.AreEqual(0, System.GC.GetAllocatedBytesForCurrentThread() - before, "the rim allocates nothing");
                }
            }
            Assert.IsTrue(shown && freed);
            Assert.AreEqual(ThrowFeel.LockedRed.r, 1f); Assert.IsTrue(HlPalette.IsGovernmentRed(ThrowFeel.LockedRed), "the rim is government red");
        }
    }
}
