using System;
using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // QA fix round 1 (feedback/synthetic/qa/2026-11-03-summary.md): refusal cues, stragglers closing in, the HUD strip, the first-raid tip.
    public class HardlightQAFixTests
    {
        static Raid Quiet() => new Raid(HlTune.Seed, 1, waves: false);
        static PilotInput In(Mech m, byte b = 0)
        {
            Raid.Forward(m.Aim, out float fx, out float fz);
            return PilotInput.Make(0, 0, m.X + fx * 40, m.Y + HlTune.EyeHeight, m.Z + fz * 40, b);
        }
        static void Run(Raid r, int ticks, byte b = 0) { for (int t = 0; t < ticks; t++) r.Step(new[] { In(r.Mechs[0], b) }); }
        static int Count(Raid r, HlEv type, Predicate<HlEvent> also = null) { int n = 0; foreach (var e in r.Events) if (e.Type == type && (also == null || also(e))) n++; return n; }

        [Test]
        public void ADashPressedDuringTheCooldown_EmitsDashDenied_AndIsRateLimited()
        {
            var r = Quiet(); var m = r.Mechs[0];
            Run(r, 30); r.Events.Clear();
            Run(r, 1, PilotInput.Dash); Assert.AreEqual(1, Count(r, HlEv.Dash)); Assert.AreEqual(0, Count(r, HlEv.DashDenied));
            r.Events.Clear(); Run(r, 1); Run(r, 1, PilotInput.Dash); Run(r, 1); Run(r, 1, PilotInput.Dash);
            Assert.AreEqual(1, Count(r, HlEv.DashDenied, e => e.B == 1), "one denial, not one per press");
        }

        [Test]
        public void ADashPressedWhileOverheated_SaysOverheated()
        {
            var r = Quiet(); var m = r.Mechs[0]; Run(r, 30); r.Events.Clear();
            m.Over = 2f; Run(r, 1, PilotInput.Dash);
            Assert.AreEqual(1, Count(r, HlEv.DashDenied, e => e.B == 2));
        }

        [Test]
        public void AJetPressedInTheAirOrOnCooldown_EmitsJetDenied()
        {
            var r = Quiet(); Run(r, 30); r.Events.Clear();
            Run(r, 1, PilotInput.Jet); Assert.AreEqual(1, Count(r, HlEv.Jet)); Assert.AreEqual(0, Count(r, HlEv.JetDenied));
            r.Events.Clear(); Run(r, 2); Run(r, 1, PilotInput.Jet);
            Assert.AreEqual(1, Count(r, HlEv.JetDenied), "the second press is refused (cooldown, jets spent)");
        }

        [Test]
        public void TheDeniedEvents_HaveACue()
        {
            Assert.AreEqual(Sfx.Denied, FeelCues.For(new HlEvent { Type = HlEv.DashDenied, B = 1 }).Sound);
            Assert.AreEqual(Sfx.Denied, FeelCues.For(new HlEvent { Type = HlEv.JetDenied, B = 1 }).Sound);
        }

        [Test]
        public void AStragglerLeftAfterTheQueueEmpties_IsMarkedOnceTheTailPassesCloseInAfter()
        {
            var r = new Raid(HlTune.Seed, 1, true); var m = r.Mechs[0];
            m.Armor = m.MaxArmor = 100000f; r.Wave = 1; r.Breather = 0; r.Queue.Clear();
            for (int i = 0; i < 4; i++)
                r.Enemies.Add(new Enemy { Id = i + 1, Kind = EnemyKind.Drone, X = m.X + 200, Y = m.Y + 30, Z = m.Z + 200, Hp = 60, MaxHp = 60, R = HlTune.DroneRadius, H = 2, Cd = 99, Stag = 1000 });
            Run(r, (int)((HlTune.CloseInAfter - 2f) * FixedClock.Hz));
            foreach (var e in r.Enemies) Assert.IsFalse(e.Marked, "not yet: more than two are left and the tail is young");
            Run(r, (int)(4f * FixedClock.Hz));
            foreach (var e in r.Enemies) Assert.IsTrue(e.Marked, "every straggler is marked so it closes in");
        }

        [Test]
        public void APodArrow_StaysAboveTheHandStrip_AndBelowTheP1Panel()
        {
            Assert.IsTrue(PodWatch.EdgeArrow(new Vector3(960, -400, 30), 1920, 1080, 190, out var low, out _));
            Assert.GreaterOrEqual(low.y, PodWatch.HudBottom + 39f, "a pod below the screen: its arrow sits above the hand cards");
            Assert.IsTrue(PodWatch.EdgeArrow(new Vector3(-400, 1500, 30), 1920, 1080, 190, out var corner, out _));
            Assert.LessOrEqual(corner.y, 1080 - PodWatch.HudTopLeftH + 0.01f, "a pod up and left: its arrow sits under the P1 panel");
        }

        [Test]
        public void TheFirstRaidTip_ShowsUntilTheFirstExtract_ThenNever()
        {
            FirstRaidTip.Reset();
            try
            {
                Assert.IsTrue(FirstRaidTip.ShouldShow(false, 5f));
                Assert.IsFalse(FirstRaidTip.ShouldShow(true, 5f), "dismissed with H");
                Assert.IsFalse(FirstRaidTip.ShouldShow(false, FirstRaidTip.ShowSeconds + 1f), "fades after a while");
                Assert.IsFalse(FirstRaidTip.ShouldShow(false, 5f, true), "the first kill hides it");
                Assert.AreEqual(12f, FirstRaidTip.ShowSeconds);
                FirstRaidTip.MarkDone();
                Assert.IsFalse(FirstRaidTip.ShouldShow(false, 5f), "an extract ends it for good");
            }
            finally { FirstRaidTip.Reset(); }
        }

        [Test]
        public void ThePlasmaMeter_IsFullWhenUnfilled_AndEmptiesAsTheBeamBurns()
        {
            var r = Quiet(); var m = r.Mechs[0];
            m.BeamE = -1; Assert.AreEqual(1f, Raid.BeamFrac(m), 1e-5f);
            m.BeamE = HlTune.PlasmaCap * 0.25f; Assert.AreEqual(0.25f, Raid.BeamFrac(m), 1e-5f);
        }

        [Test]
        public void TheNetsightCamera_PansAndZoomsOutFurther_WithoutTouchingTheSim()
        {
            var go = new GameObject("net cam test"); var camGo = new GameObject("cam test cam");
            try
            {
                var cam = camGo.AddComponent<Camera>(); var cc = go.AddComponent<ChaseCamera>(); cc.Cam = cam; cc.Netsight = 1f;
                var feet = new Vector3(100, 0, 100);
                cc.Follow(feet, null, 0.016f); var home = cam.transform.position;
                cc.NetPan = new Vector2(30, -20); cc.Follow(feet, null, 0.016f);
                Assert.AreEqual(30f, cam.transform.position.x - home.x, 0.01f); Assert.AreEqual(-20f, cam.transform.position.z - home.z, 0.01f);
                cc.NetPan = Vector2.zero; cc.NetZoom = 2f; cc.Follow(feet, null, 0.016f);
                Assert.Greater(Vector3.Distance(cam.transform.position, feet + Vector3.up * 6), Vector3.Distance(home, feet + Vector3.up * 6) * 1.9f, "zoomed out to twice the overview distance");
                Assert.GreaterOrEqual(ChaseCamera.NetZoomMax, 2f);
            }
            finally { UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(camGo); }
        }
    }
}
