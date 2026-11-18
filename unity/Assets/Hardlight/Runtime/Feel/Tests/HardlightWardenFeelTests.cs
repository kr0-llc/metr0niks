using System;
using System.Collections.Generic;
using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // The Warden's feel layer (GDD-D133, plan W3; juicer): the cue table, the new sounds, the ground tells' shapes against the sim's own reach, the
    // hit-stop gate, the lurch, the pools and caps, the State palette, and the Netsight map's one marker. Views only; one rule per test.
    public class HardlightWardenFeelTests
    {
        static HlEvent Ev(HlEv t, int a = 0, int b = 0, float v = 0) => new HlEvent { Type = t, A = a, B = b, V = v };
        bool reducedBefore; GameObject host;
        [SetUp] public void Before() { reducedBefore = FeelSettings.Reduced; FeelSettings.Reduced = false; host = new GameObject("warden feel"); }
        [TearDown] public void After() { FeelSettings.Reduced = reducedBefore; UnityEngine.Object.DestroyImmediate(host); }

        static readonly HlEv[] All =
        {
            HlEv.WardenBarrage, HlEv.WardenShellRing, HlEv.WardenShell, HlEv.WardenClawTell, HlEv.WardenClaw, HlEv.WardenStompTell, HlEv.WardenStomp,
            HlEv.WardenHatch, HlEv.WardenLegBreak, HlEv.WardenCollapse, HlEv.RiderFall, HlEv.WardenPlatformBreak,
        };

        // A raid with one stand-in Warden (an Enemy carrying a WardenState) and nothing else: the views read it, the test sets its action.
        static Raid WithWarden(out Enemy w)
        {
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, 1);
            r.ClearEnemies();
            w = new Enemy { Id = 77, Kind = EnemyKind.Boss, Boss = BossKind.Warden, W = new WardenState(), X = 10f, Y = 0f, Z = 20f, H = 25f };
            r.Enemies.Add(w);
            return r;
        }

        WardenFx Fx() { var fx = host.AddComponent<WardenFx>(); fx.Init(null, null); return fx; }

        // ---- the cue table

        [Test]
        public void EveryWardenEvent_HasASound()
        {
            foreach (var t in All)
            {
                Assert.AreNotEqual(Sfx.None, FeelCues.For(Ev(t, 1, 0)).Sound, t + " B 0");
                Assert.AreNotEqual(Sfx.None, FeelCues.For(Ev(t, 1, 1)).Sound, t + " B 1");
            }
        }

        [Test]
        public void WardenCues_StayInsideTheCaps_AndHoldNoFrame()
        {
            foreach (var t in All)
                for (int b = 0; b < 2; b++)
                {
                    var c = FeelCues.For(Ev(t, 1, b));
                    Assert.LessOrEqual(c.Volume, 1f, t.ToString()); Assert.LessOrEqual(c.Trauma, 0.5f, t.ToString());
                    Assert.LessOrEqual(Mathf.Abs(c.Punch), 6f, t.ToString()); Assert.AreEqual(0f, c.HitStop, t + ": only the pilot a strike hit is held (WardenFx)");
                    Assert.IsTrue(c.World, t + " plays where it happens");
                }
        }

        [Test]
        public void EveryTell_IsAsLoudAsItsStrike_AndTheStrikeCutsTheTellTone()
        {
            var pairs = new[] { (HlEv.WardenClawTell, HlEv.WardenClaw), (HlEv.WardenStompTell, HlEv.WardenStomp) };
            foreach (var (tell, hit) in pairs)
            {
                var a = FeelCues.For(Ev(tell)); var b = FeelCues.For(Ev(hit));
                Assert.GreaterOrEqual(a.Volume, 0.9f * b.Volume, tell.ToString());
                Assert.AreEqual(a.Sound, b.Stop, hit + " cuts " + tell);
            }
        }

        [Test]
        public void TheTellSounds_AreDistinct()
        {
            var s = new HashSet<Sfx> { FeelCues.For(Ev(HlEv.WardenShellRing)).Sound, FeelCues.For(Ev(HlEv.WardenClawTell)).Sound, FeelCues.For(Ev(HlEv.WardenStompTell)).Sound, FeelCues.For(Ev(HlEv.WardenHatch, 1, 0)).Sound };
            Assert.AreEqual(4, s.Count);
        }

        [Test]
        public void TheLegBreakAndTheHullLanding_AreTheLoudestHits()
        {
            float leg = FeelCues.For(Ev(HlEv.WardenLegBreak)).Trauma, down = FeelCues.For(Ev(HlEv.WardenCollapse, 1, 1)).Trauma;
            foreach (var t in new[] { HlEv.WardenShell, HlEv.WardenClaw, HlEv.WardenStomp, HlEv.WardenPlatformBreak })
            {
                Assert.Greater(leg, FeelCues.For(Ev(t)).Trauma, t.ToString());
                Assert.Greater(down, FeelCues.For(Ev(t)).Trauma, t.ToString());
            }
        }

        // ---- the sounds

        [Test]
        public void TheNewSounds_AreLazy_AndBuildTheSameEveryTime()
        {
            Assert.Less(Enum.GetValues(typeof(Sfx)).Length, 128, "the rate gate has 128 slots");
            foreach (var s in new[] { Sfx.ShellWhistle, Sfx.ClawWind, Sfx.ClawSnap, Sfx.StompWarn, Sfx.LegSnap, Sfx.HullGroan, Sfx.DeckWarn, Sfx.WardenStep })
            {
                Assert.IsTrue(HlSynth.IsLazy(s), s.ToString());
                var a = HlSynth.BuildLazy(s); var b = HlSynth.BuildLazy(s); Assert.Greater(a.samples, 100, s.ToString());
                var da = new float[a.samples]; var db = new float[b.samples]; a.GetData(da, 0); b.GetData(db, 0); CollectionAssert.AreEqual(da, db, s.ToString());
            }
        }

        [Test]
        public void EachWarningSound_LastsItsTell()
        {
            Assert.AreEqual(HlWarden.ClawTell, HlSynth.BuildLazy(Sfx.ClawWind).length, 0.05f);
            Assert.AreEqual(HlWarden.StompTell, HlSynth.BuildLazy(Sfx.StompWarn).length, 0.05f);
            Assert.AreEqual(HlWarden.ShellRing, HlSynth.BuildLazy(Sfx.ShellWhistle).length, 0.05f);
            Assert.AreEqual(HlWarden.CollapseTime, HlSynth.BuildLazy(Sfx.HullGroan).length, 0.05f);
        }

        // ---- the shapes against the sim's reach

        [Test]
        public void TheClawWedge_IsTheSimsReach()
        {
            var c = new Vector3[4]; float head = 0.7f, x = 5f, z = -3f;
            WardenFeel.ClawCorners(x, 0f, z, head, c);
            float fx = Mathf.Sin(head), fz = Mathf.Cos(head), near = HlWarden.HullHalfD + HlWarden.ClawLo, far = HlWarden.HullHalfD + HlWarden.ClawHi;
            for (int i = 0; i < 4; i++)
            {
                float dx = c[i].x - x, dz = c[i].z - z, lx = dx * fz - dz * fx, lz = dx * fx + dz * fz;   // RaidWarden.ToLocal
                Assert.AreEqual(i == 0 || i == 3 ? near : far, lz, 1e-3f, "corner " + i);
                Assert.AreEqual(HlWarden.ClawTan2 * lz * lz, lx * lx, 1e-2f, "on the 50 degree edge, corner " + i);
            }
        }

        [Test]
        public void TheCollapseShade_IsTheHullsFootprint()
        {
            var c = new Vector3[4];
            WardenFeel.HullCorners(0f, 0f, 0f, 1.1f, HlWarden.HullHalfW, HlWarden.HullHalfD, c);
            float diag = Mathf.Sqrt(HlWarden.HullHalfW * HlWarden.HullHalfW + HlWarden.HullHalfD * HlWarden.HullHalfD);
            foreach (var p in c) Assert.AreEqual(diag, new Vector2(p.x, p.z).magnitude, 1e-3f);
            Assert.AreEqual(2f * HlWarden.HullHalfD, Vector3.Distance(c[0], c[1]), 1e-3f);
            Assert.AreEqual(2f * HlWarden.HullHalfW, Vector3.Distance(c[1], c[2]), 1e-3f);
        }

        [Test]
        public void AShellDisc_IsFilledFromTheCall_AndFullAtTheHit()
        {
            Assert.Greater(WardenFeel.ShellFill(0f), 0.25f, "the barrage tell is a filled disc from the call, never a thin ring");
            Assert.AreEqual(1f, WardenFeel.ShellFill(1f), 1e-5f);
            Assert.Less(WardenFeel.ShellFill(0.2f), WardenFeel.ShellFill(0.8f));
        }

        [Test]
        public void ATellFills_FromEmptyAtTheCall_ToFullAtTheHit()
        {
            Assert.AreEqual(0f, WardenFeel.Fill(0f, 2f)); Assert.AreEqual(0.5f, WardenFeel.Fill(1f, 2f), 1e-5f); Assert.AreEqual(1f, WardenFeel.Fill(3f, 2f));
        }

        [Test]
        public void ATellNeverStrobes_AndIsSteadyWithReducedEffects()
        {
            for (float t = 0f; t < 3f; t += 0.01f)
            {
                float p = WardenFeel.Pulse(t, 1f, false);
                Assert.GreaterOrEqual(p, 0.4f, "never goes dark"); Assert.LessOrEqual(p, 1f);
                Assert.AreEqual(1f, WardenFeel.Pulse(t, 1f, true));
            }
        }

        [Test]
        public void AShellStreak_FallsOnlyInItsLastMoment()
        {
            Assert.IsFalse(WardenFeel.Streak(1f, out _));
            Assert.IsTrue(WardenFeel.Streak(WardenFeel.StreakSeconds * 0.5f, out float k)); Assert.AreEqual(0.5f, k, 1e-4f);
            Assert.IsTrue(WardenFeel.Streak(0f, out k)); Assert.AreEqual(1f, k, 1e-4f);
        }

        // ---- the hit-stop gate

        [Test]
        public void OnlyTheLocalPilotTheStrikeHit_IsHeld()
        {
            var tick = new List<HlEvent> { new HlEvent { Type = HlEv.MechHit, A = 1, X = 2f, Y = 0f, Z = 0f } };
            Assert.AreEqual(0.05f, WardenFeel.HitStopFor(tick, 1, 0f, 0f, 0f, 4f, 0.05f), "hit, within the radius");
            Assert.AreEqual(0f, WardenFeel.HitStopFor(tick, 0, 0f, 0f, 0f, 4f, 0.05f), "a partner's hit holds nothing here");
            Assert.AreEqual(0f, WardenFeel.HitStopFor(tick, 1, 10f, 0f, 0f, 4f, 0.05f), "outside the radius");
            Assert.AreEqual(0f, WardenFeel.HitStopFor(tick, 1, 0f, 9f, 0f, 4f, 0.05f), "far above it");
            Assert.AreEqual(0f, WardenFeel.HitStopFor(null, 1, 0f, 0f, 0f, 4f, 0.05f));
            Assert.LessOrEqual(WardenFeel.BigHitStop, 5f / 60f + 1e-4f, "under the five-frame cap");
        }

        // ---- the lurch

        [Test]
        public void TheLegBreakLurch_DecaysToATremble_AndIsOffWithReducedEffects()
        {
            Assert.Greater(WardenFeel.Shudder(0.05f, false, false).magnitude, 0f);
            for (float t = 0f; t < 2f; t += 0.013f) Assert.LessOrEqual(WardenFeel.Shudder(t, true, false).magnitude, WardenFeel.ShudderMetres * 1.5f + 1e-4f);
            Assert.AreEqual(Vector3.zero, WardenFeel.Shudder(WardenFeel.ShudderSeconds + 0.1f, false, false), "settled once the lurch is over");
            Assert.LessOrEqual(WardenFeel.Shudder(WardenFeel.ShudderSeconds + 0.1f, true, false).magnitude, WardenFeel.TrembleMetres * 1.5f + 1e-4f, "a tremble while staggered");
            Assert.AreEqual(Vector3.zero, WardenFeel.Shudder(0.05f, true, true));
        }

        [Test]
        public void AFootfall_ShakesALittle_AndNothingFarAway()
        {
            Assert.AreEqual(WardenFeel.StepTrauma, WardenFeel.StepShake(5f), 1e-5f);
            Assert.Less(WardenFeel.StepShake(40f), WardenFeel.StepTrauma);
            Assert.AreEqual(0f, WardenFeel.StepShake(61f));
        }

        // ---- the pool

        [Test]
        public void FourShellRings_DrawFour_AndEachLandingTakesItsOwn()
        {
            var r = WithWarden(out var w); var fx = Fx();
            for (int i = 0; i < HlWarden.Shells; i++) fx.OnSim(new HlEvent { Type = HlEv.WardenShellRing, A = w.Id, B = i, X = i * 6f, V = 2f + i * 0.15f }, r);
            fx.OnSim(new HlEvent { Type = HlEv.WardenShellRing, A = w.Id, B = 2, X = 12f, V = 2.3f }, r);   // a tell delivered twice draws one
            Assert.AreEqual(4, fx.Count(WardenFx.KShell));
            fx.OnSim(new HlEvent { Type = HlEv.WardenShell, A = w.Id, X2 = 2f }, r);
            Assert.AreEqual(3, fx.Count(WardenFx.KShell));
            Assert.IsTrue(fx.TryShape(WardenFx.KShell, out var s)); Assert.AreEqual(HlWarden.ShellR, s.Radius);
            fx.Tick(3f, r);
            Assert.AreEqual(0, fx.Count(WardenFx.KShell), "a ring never outlives its shell");
        }

        [Test]
        public void TheClawWedge_StaysWhileTheWardenWindsUp_AndGoesWhenItStops()
        {
            var r = WithWarden(out var w); var fx = Fx();
            w.W.Act = WardenAct.Claw;
            fx.OnSim(new HlEvent { Type = HlEv.WardenClawTell, A = w.Id, V = HlWarden.ClawTell }, r);
            fx.Tick(0.1f, r); Assert.AreEqual(1, fx.Count(WardenFx.KClaw));
            w.W.Act = WardenAct.None;                 // knocked out of it (or struck: the strike event ends it too)
            fx.Tick(0.1f, r); Assert.AreEqual(0, fx.Count(WardenFx.KClaw));
        }

        [Test]
        public void TheStompRing_EndsOnTheStomp()
        {
            var r = WithWarden(out var w); var fx = Fx();
            w.W.Act = WardenAct.Stomp;
            fx.OnSim(new HlEvent { Type = HlEv.WardenStompTell, A = w.Id, V = HlWarden.StompTell, X2 = HlWarden.StompR }, r);
            Assert.IsTrue(fx.TryShape(WardenFx.KStomp, out var s)); Assert.AreEqual(HlWarden.StompR, s.Radius);
            fx.OnSim(new HlEvent { Type = HlEv.WardenStomp, A = w.Id, V = HlWarden.StompR }, r);
            Assert.AreEqual(0, fx.Count(WardenFx.KStomp));
        }

        [Test]
        public void TheShapes_AreCapped()
        {
            var r = WithWarden(out var w); var fx = Fx();
            for (int i = 0; i < 25; i++) fx.OnSim(new HlEvent { Type = HlEv.WardenShellRing, A = w.Id, B = i, V = 2f }, r);
            Assert.LessOrEqual(fx.Shapes, WardenFeel.MaxShapes);
        }

        [Test]
        public void TheBarrage_RipplesAlongTheFourStacks()
        {
            var r = WithWarden(out var w); var fx = Fx();
            fx.OnSim(new HlEvent { Type = HlEv.WardenBarrage, A = w.Id }, r);
            fx.Tick(0.01f, r); Assert.AreEqual(1, fx.Flashes, "the first stack fires at the call");
            fx.Tick(HlWarden.ShellStagger * 3f, r); Assert.AreEqual(WardenFeel.StackCount, fx.Flashes);
            fx.Tick(1f, r); Assert.AreEqual(WardenFeel.StackCount, fx.Flashes, "once each");
        }

        [Test]
        public void Clear_DropsEveryTell()
        {
            var r = WithWarden(out var w); var fx = Fx();
            w.W.Act = WardenAct.Hatch;
            fx.OnSim(new HlEvent { Type = HlEv.WardenHatch, A = w.Id, B = 0, V = 1f, Y = HlWarden.BellyY }, r);
            fx.OnSim(new HlEvent { Type = HlEv.WardenCollapse, A = w.Id, B = 0, V = 1.2f }, r);
            Assert.AreEqual(2, fx.Shapes);
            fx.Clear(); Assert.AreEqual(0, fx.Shapes);
        }

        // ---- the palette and the map

        [Test]
        public void TheTells_AreGovernmentRed_NeverCrewPink()
        {
            Assert.IsTrue(HlPalette.IsGovernmentRed(WardenFeel.Red));
            Assert.GreaterOrEqual(ThrowFeel.HueGapToPink(WardenFeel.Red), ThrowFeel.MinHueGap);
            Assert.GreaterOrEqual(ThrowFeel.HueGapToPink(HlPalette.GovFlash), ThrowFeel.MinHueGap, "the shell streak");
        }

        [Test]
        public void TheNetsightMap_ShowsTheWardenOnce_NotItsLegsAndPlatforms()
        {
            Assert.IsFalse(NetsightScreen.OnTheMap(new Enemy { Kind = EnemyKind.Part }));
            Assert.IsTrue(NetsightScreen.OnTheMap(new Enemy { Kind = EnemyKind.Boss, W = new WardenState() }));
            Assert.IsTrue(NetsightScreen.OnTheMap(new Enemy { Kind = EnemyKind.Sniper, Host = 77 }), "its riders keep their own markers");
        }
    }
}
