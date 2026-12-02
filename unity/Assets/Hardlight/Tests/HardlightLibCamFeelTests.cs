using System.Collections.Generic;
using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Mission;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // GDD-D214 (S7 juice and review fixes): a Liberation camera's break in the views. The event-to-cue map (a Krew beat per break, the last
    // "they're blind"), the pop's caps, the marker's collapse, the broken sector's dim arc on the zone ring (M1), the ring not red in the
    // camera wait (minor 4), the strip's line from the sim's wait (minor 5), Netsight's dot-only cameras (minor 8). Views only; one rule a test.
    public class HardlightLibCamFeelTests
    {
        static Raid Lib() { var r = new Raid(RaidSpec.Liberation(1), 77, 1); r.Dev.God = true; r.Dev.Freeze = true; return r; }
        static Raid Uplink() => new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1);
        static void Run(Raid r, float s) { var inp = new PilotInput[r.Mechs.Count]; for (int t = 0; t < (int)(s * 60); t++) { r.Step(inp); r.Events.Clear(); } }
        static HlEvent Broke(int standing) => new HlEvent { Type = HlEv.LibCamBroken, A = 0, B = 0, V = standing };

        static Raid CamsWait()
        {
            var r = Lib(); r.DevLibCamBreak(0); r.DevLibJump(5); r.DevLibFill(1f);
            var inp = new PilotInput[1];
            for (int t = 0; t < 120 * 60 && r.LibWavesEnded < 5; t++) { r.Step(inp); r.Events.Clear(); if (t % 60 == 0) r.DevKillAll(); }
            Assert.IsTrue(r.LibCamsWait, "self-test: waiting on the cameras");
            return r;
        }

        // ---- the event-to-cue map

        [Test] public void TheFirstBreakOfThree_IsLibCamFirst() => Assert.AreEqual(CommsBeat.LibCamFirst, LibCamFeel.Beat(2, 3));
        [Test] public void AMiddleBreak_IsLibCamNext() => Assert.AreEqual(CommsBeat.LibCamNext, LibCamFeel.Beat(1, 3));
        [Test] public void TheLastBreak_IsLibCamsBlind() => Assert.AreEqual(CommsBeat.LibCamsBlind, LibCamFeel.Beat(0, 3));

        [Test]
        public void ThePicker_SaysALineOnEachOfThreeBreaks()
        {
            var p = new CommsPicker();
            Assert.AreEqual(CommsBeat.LibCamFirst, p.Note(Broke(2)));
            Assert.AreEqual(CommsBeat.LibCamNext, p.Note(Broke(1)));
            Assert.AreEqual(CommsBeat.LibCamsBlind, p.Note(Broke(0)));
        }

        [Test]
        public void ThePicker_SaysTheLastLineOnce()
        {
            var p = new CommsPicker();
            Assert.AreEqual(CommsBeat.LibCamsBlind, p.Note(Broke(0)));
            Assert.AreEqual(CommsBeat.None, p.Note(Broke(0)));
        }

        [Test]
        public void EveryCameraBeat_HasDz33Words_InTheLinesFile_MarkedProposed()
        {
            var t = Resources.Load<TextAsset>(KrewLines.ResourcePath);
            Assert.IsNotNull(t);
            var k = KrewLines.Parse(t.text);
            foreach (var b in new[] { CommsBeat.LibCamFirst, CommsBeat.LibCamNext, CommsBeat.LibCamsBlind })
            {
                Assert.IsTrue(k.Has(b), b + " has words");
                Assert.AreEqual(KrewSpeaker.Dz33, k.Speaker(b), b.ToString());
                for (int i = 0; i < k.VariantCount(b); i++) Assert.LessOrEqual(k.Variant(b, i).Split(' ').Length, 8, "a bark: " + k.Variant(b, i));
            }
            StringAssert.Contains("\"event\": \"LibCamsBlind\",\n      \"speaker\": \"dz33\",\n      \"proposed\": true", t.text.Replace("\r\n", "\n"), "placeholders stay proposed until the lore-writer's lines land");
        }

        // ---- the pop

        [Test]
        public void ThePop_StaysUnderItsParticleCap()
        {
            Assert.LessOrEqual(LibCamFeel.Total(true, false), LibCamFeel.MaxBurst);
            Assert.Less(LibCamFeel.Total(true, true), LibCamFeel.Total(true, false), "reduced effects halve it");
        }

        [Test]
        public void TheLastLens_IsLouderThanAnother_ButNeverABreach()
        {
            Assert.Greater(LibCamFeel.Trauma(true, true, 0f), LibCamFeel.Trauma(true, false, 0f));
            Assert.Less(LibCamFeel.Trauma(true, true, 0f), VaultFeel.BreachTrauma, "a camera is not a vault breach");
            Assert.Greater(LibCamFeel.Total(true, false), LibCamFeel.Total(false, false));
        }

        [Test]
        public void APartnersBreak_ShakesLessThanYourOwn_AndNothingFarAway()
        {
            Assert.Less(LibCamFeel.Trauma(false, false, 0f), LibCamFeel.Trauma(true, false, 0f));
            Assert.AreEqual(0f, LibCamFeel.Trauma(false, true, LibCamFeel.FarR + 1f));
        }

        [Test]
        public void OnlyTheBreakerOfTheLastLens_GetsTheHold()
        {
            Assert.Greater(LibCamFeel.Hold(true, true), 0f);
            Assert.AreEqual(0f, LibCamFeel.Hold(true, false)); Assert.AreEqual(0f, LibCamFeel.Hold(false, true));
        }

        [Test]
        public void TheMarkerCollapse_UnderReducedEffects_OnlyFades()
        {
            Assert.AreEqual(Vector2.one, LibCamFeel.CollapseScale(0.05f, true));
            Assert.AreEqual(0f, LibCamFeel.CollapseAlpha(LibCamFeel.CollapseTime(true), true));
        }

        [Test]
        public void TheBrokenArc_NeverPulses_OnceFadedIn()
        {
            Assert.AreEqual(1f, LibCamFeel.ArcAlpha(LibCamFeel.ArcFadeIn, false));
            Assert.AreEqual(1f, LibCamFeel.ArcAlpha(60f, false));
            Assert.AreEqual(1f, LibCamFeel.ArcAlpha(0f, true), "reduced effects: at once");
        }

        // ---- M1: the broken sector on the zone ring

        [Test]
        public void BrokenSectors_AreOnePerBrokenCamera_AtItsSector()
        {
            var r = Lib(); var s = new List<int>();
            Assert.AreEqual(0, LibCamFeel.BrokenSectors(r, s));
            r.DevLibCamBreak(1);
            Assert.AreEqual(1, LibCamFeel.BrokenSectors(r, s));
            var c = r.LibCameras[1];
            Assert.AreEqual(r.SectorOf(c.X, c.Z), s[0]);
        }

        [Test]
        public void AnUplinkRaid_HasNoBrokenSectors()
        {
            var s = new List<int> { 4 };
            Assert.AreEqual(0, LibCamFeel.BrokenSectors(Uplink(), s));
            Assert.IsEmpty(s);
        }

        [Test]
        public void TheZoneRing_DrawsOneDimArcPerBrokenCamera()
        {
            var r = Lib(); Run(r, 0.1f);
            var go = new GameObject("lib view test");
            try
            {
                var v = go.AddComponent<LiberationZoneView>();
                v.Tick(0.016f, r); Assert.AreEqual(0, v.BrokenArcsShown);
                r.DevLibCamBreak(0); v.Tick(0.016f, r); Assert.AreEqual(1, v.BrokenArcsShown);
                r.DevLibCamBreak(); v.Tick(0.016f, r); Assert.AreEqual(r.LibCameras.Count, v.BrokenArcsShown);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void ABrokenArc_IsDimmerAndThinnerThanTheIncomingArc()
        {
            var r = Lib(); Run(r, 0.1f);
            var go = new GameObject("lib view test");
            try
            {
                var v = go.AddComponent<LiberationZoneView>();
                r.DevLibCamBreak(0); v.Tick(1f, r);
                Assert.AreNotEqual(v.IncomingColour, v.BrokenColour(0));
                Assert.Less(v.BrokenColour(0).a, v.IncomingColour.a);
                Assert.Less(v.BrokenWidth(0), v.IncomingWidth);
            }
            finally { Object.DestroyImmediate(go); }
        }

        // QA-4 (2026-11-30): an abandoned raid (State still Playing) or a co-op HostLeft goes to the garage with the HUD off: no camera markers there
        [Test]
        public void TheScreenLayer_HidesWithTheHud_EvenWhileTheRaidStillPlays()
        {
            var r = Lib(); Run(r, 0.1f);
            var go = new GameObject("lib view test");
            try
            {
                bool hud = true;
                var v = go.AddComponent<LiberationZoneView>(); v.HudShown = () => hud;
                v.Tick(0.016f, r); Assert.IsTrue(v.CanvasShown, "in the raid");
                hud = false; v.Tick(0.016f, r);
                Assert.AreEqual(RaidState.Playing, r.State); Assert.IsFalse(v.CanvasShown, "the garage after an abandon: no markers");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void AnUplinkRaid_DrawsNoBrokenArc()
        {
            var go = new GameObject("lib view test");
            try { var v = go.AddComponent<LiberationZoneView>(); var u = Uplink(); Run(u, 0.1f); v.Tick(0.016f, u); Assert.AreEqual(0, v.BrokenArcsShown); }
            finally { Object.DestroyImmediate(go); }
        }

        // ---- review minors 4, 5, 8

        [Test]
        public void InTheCameraWait_APatrolInTheZone_DoesNotTurnTheRingRed()
        {
            var r = CamsWait();
            r.DevTeleport(r.Mechs[0], r.LibX, r.LibZ, r.LibY);
            r.SpawnAt(EnemyKind.Walker, false, r.LibX + 5f, r.LibZ); Run(r, 2f);
            Assume.That(r.LibHeld, "self-test: a unit contests the zone");
            Assert.AreNotEqual(LiberationLook.Held, LiberationLook.Ring(r));
        }

        [Test]
        public void TheStripLine_FollowsTheSimsWait_NotItsOwnCount()
        {
            var r = CamsWait();
            var was = ObjectiveStrip.CamsLeft;
            try { ObjectiveStrip.CamsLeft = _ => -1; Assert.AreEqual(ObjectiveStrip.BreakCams, ObjectiveStrip.Line(r)); }
            finally { ObjectiveStrip.CamsLeft = was; }
        }

        [Test]
        public void NetsightLibCameras_AreDotsAlone_WithNoWatchLine()
        {
            var r = Lib();
            var host = new GameObject("net screen test"); var camGo = new GameObject("net cam");
            try
            {
                var s = NetsightScreen.Create(host.transform, null, null);
                var cam = camGo.AddComponent<Camera>();
                s.Begin(cam, "test");
                int lines = Lines(host);
                s.Vaults.Draw(r, 0, 0f);
                Assert.AreEqual(r.LibCameras.Count, s.Vaults.LibCamObjects);
                Assert.AreEqual(lines + r.Cameras.Count, Lines(host), "watch lines only for vault cameras");
            }
            finally { Object.DestroyImmediate(host); Object.DestroyImmediate(camGo); }
        }

        static int Lines(GameObject host) { int n = 0; foreach (var t in host.GetComponentsInChildren<Transform>(true)) if (t.name == "watch line") n++; return n; }

        // ---- kr0 2026-12-02: bigger cameras with a slow sweeping beam (decoration only)

        [Test] public void TheCamera_IsAboutOnePointSixTimesTheVaultCamera() => Assert.AreEqual(1.6f, VaultFeel.LibCamScale, 1e-6f);

        [Test]
        public void TheSweep_StaysInsidePlusMinus35Degrees_OverASevenSecondPeriod()
        {
            float max = 0f;
            for (int i = 0; i < 700; i++) max = Mathf.Max(max, Mathf.Abs(VaultFeel.LibSweep(i * 0.01f, 0, false)));
            Assert.AreEqual(35f, max, 0.1f);
            Assert.AreEqual(VaultFeel.LibSweep(1.3f, 1, false), VaultFeel.LibSweep(1.3f + 7f, 1, false), 1e-3f);
        }

        [Test] public void TheSweep_IsPhaseOffsetPerCamera() => Assert.AreNotEqual(VaultFeel.LibSweep(2f, 0, false), VaultFeel.LibSweep(2f, 1, false));

        [Test] public void TheSweep_IsSteadyWithReducedEffects() { for (int i = 0; i < 20; i++) Assert.AreEqual(0f, VaultFeel.LibSweep(i * 0.7f, i % 3, true)); }
    }
}
