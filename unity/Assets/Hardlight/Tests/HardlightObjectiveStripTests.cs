using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using Hardlight.Runtime;
using Hardlight.Runtime.Mission;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Hardlight.Tests
{
    // GDD-D211 (S4, option A): the top of the screen is one line and one readout per mission kind; no WAVE, no LEFT, no metres in the strip.
    // Also the S4 fixes: LIBERATED wording (no UPLINK READY in a Liberation), one line at the top in Liberation (no breather strip, no stamp in
    // the toast band), the Crackdown x2 tag (GF-2), no Uplink wave counter. Views only; one rule per test.
    public class HardlightObjectiveStripTests
    {
        // GDD-D265: these tests pin the charge and the Extract prompt; the quiet Uplink ending has its own class (HardlightUplinkEndTests).
        [SetUp] public void OldUplinkEnd() => Raid.QuietUplinkEnd = false;
        [TearDown] public void QuietUplinkEndBack() => Raid.QuietUplinkEnd = true;

        static Raid Lib() { var r = new Raid(RaidSpec.Liberation(1), 77, 1); r.Dev.God = true; r.Dev.Freeze = true; return r; }
        static Raid Uplink() => new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1);
        static void Run(Raid r, float s) { var inp = new PilotInput[r.Mechs.Count]; for (int t = 0; t < (int)(s * 60); t++) { r.Step(inp); r.Events.Clear(); } }
        static void InZone(Raid r) => r.DevTeleport(r.Mechs[0], r.LibX, r.LibZ, r.LibY);
        static Raid Liberated()
        {
            var r = Lib(); r.DevLibCamBreak(); r.DevLibJump(5); r.DevLibFill(1f);
            var inp = new PilotInput[1];
            for (int t = 0; t < 120 * 60 && !r.Liberated; t++) { r.Step(inp); r.Events.Clear(); if (t % 60 == 0) r.DevKillAll(); }
            Assert.IsTrue(r.Liberated, "self-test: LIBERATED");
            return r;
        }

        // GDD-D214 (4): the fill full and wave 5 ended with two cameras standing.
        static Raid CamsWait()
        {
            var r = Lib(); r.DevLibCamBreak(0); r.DevLibJump(5); r.DevLibFill(1f);
            var inp = new PilotInput[1];
            for (int t = 0; t < 120 * 60 && r.LibWavesEnded < 5; t++) { r.Step(inp); r.Events.Clear(); if (t % 60 == 0) r.DevKillAll(); }
            Assert.IsTrue(r.LibCamsWait, "self-test: waiting on the cameras");
            return r;
        }

        [Test]
        public void BreakTheCameras_IsTheLine_OnceFullWithACameraStanding()   // GDD-D214 (4)
        {
            var r = CamsWait();
            Assert.AreEqual(ObjectiveStrip.BreakCams, ObjectiveStrip.Line(r));
            Assert.AreEqual(2, ObjectiveStrip.Readout(r).Cams, "the count is the pips");
            r.DevLibCamBreak(1); Assert.AreEqual(1, ObjectiveStrip.Readout(r).Cams);
        }

        // Every state the strip can be in, both kinds, as (name, raid).
        static IEnumerable<(string, Raid)> States()
        {
            yield return ("lib: before wave 1", Lib());
            { var r = Lib(); InZone(r); Run(r, 0.5f); yield return ("lib: wave 1 called", r); }
            { var r = Lib(); r.DevLibJump(2); InZone(r); Run(r, 0.5f); yield return ("lib: filling", r); }
            { var r = Lib(); r.DevLibJump(1); Run(r, 0.5f); yield return ("lib: nobody inside", r); }
            { var r = Lib(); r.DevLibJump(1); InZone(r); r.DevLibFill(0.2f); Run(r, 0.5f); yield return ("lib: capped", r); }
            { var r = Lib(); r.DevLibJump(1); InZone(r); r.SpawnAt(EnemyKind.Walker, false, r.LibX + 5f, r.LibZ); Run(r, 2f); yield return ("lib: contested", r); }
            { var r = Lib(); r.DevLibJump(1); Run(r, 6f); r.DevLibFill(0.2f); r.DevKillAll(); Run(r, 0.5f); yield return ("lib: breather", r); }
            yield return ("lib: liberated", Liberated());
            yield return ("lib: break the cameras", CamsWait());
            { var r = Uplink(); yield return ("uplink: drop", r); }
            { var r = Uplink(); Run(r, 1f); yield return ("uplink: first second", r); }
            { var r = Uplink(); Run(r, 1f); r.Phase = ExtractPhase.Approach; yield return ("uplink: approach", r); }
            { var r = Uplink(); r.Phase = ExtractPhase.Charge; yield return ("uplink: charge", r); }
            { var r = Uplink(); r.Choosing = true; yield return ("uplink: extract", r); }
        }

        static readonly Regex Metres = new Regex(@"\d+\s*M\b"), WaveCount = new Regex(@"WAVE\s*\d");

        [Test]
        public void EveryState_IsOneLineOf28OrFewer_WithNoWaveLeftOrMetres_AndOneReadout()
        {
            foreach (var (name, r) in States())
            {
                var line = ObjectiveStrip.Line(r);
                Assert.IsNotNull(line, name + ": a line");
                Assert.LessOrEqual(line.Length, ObjectiveStrip.MaxChars, name + ": " + line);
                StringAssert.DoesNotContain("\n", line, name);
                Assert.IsFalse(WaveCount.IsMatch(line.ToUpperInvariant()), name + ": no wave counter (WAVE n) in the strip: " + line);   // CLEAR THE WAVE is a plan word
                StringAssert.DoesNotContain("LEFT", line.ToUpperInvariant(), name + ": no kill count in the strip");
                Assert.IsFalse(Metres.IsMatch(line), name + ": no metres in the strip: " + line);
                var o = ObjectiveStrip.Readout(r);
                if (r.Spec.Kind == RaidKind.Liberation) Assert.AreEqual(r.Choosing ? ReadoutKind.Bar : ReadoutKind.Segments, o.Kind, name + ": the five segments (the run-out at the Extract prompt)");
                Assert.LessOrEqual(ObjectiveStrip.ReadoutW(o), ObjectiveStrip.MaxW, name + ": the readout fits the strip");
            }
        }

        [Test]
        public void EveryWord_TheStripCanSay_Is28OrFewer_AndFitsTheStripInItsFont()
        {
            var go = new GameObject("strip width", typeof(RectTransform), typeof(Text));
            try
            {
                var t = go.GetComponent<Text>(); t.font = HlUi.Shout; t.fontSize = ObjectiveStrip.LineMinSize; t.horizontalOverflow = HorizontalWrapMode.Overflow;
                foreach (var f in typeof(ObjectiveStrip).GetFields(BindingFlags.Public | BindingFlags.Static))
                {
                    if (f.FieldType != typeof(string) || !f.IsLiteral) continue;
                    var s = (string)f.GetRawConstantValue();
                    Assert.LessOrEqual(s.Length, ObjectiveStrip.MaxChars, f.Name);
                    t.text = ExtractHud.Printable(s);
                    Assert.LessOrEqual(t.preferredWidth + 6f, ObjectiveStrip.MaxW, f.Name + " fits " + ObjectiveStrip.MaxW + " px at the best-fit floor");
                }
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void ALiberation_AtLiberated_SaysLiberatedExtract_NeverUplinkReady()
        {
            var r = Liberated();
            Assert.AreEqual(ObjectiveStrip.Liberated, ObjectiveStrip.Line(r));
            Assert.AreEqual("LIBERATED · EXTRACT", ObjectiveStrip.Liberated, "GDD-D272: no key name in the line (the key pill shows it)");
            using (var rig = new Rig(r))
            {
                rig.Tick();
                Assert.AreEqual(ObjectiveRows.Extract, rig.Hud.ObjectiveLine, "GDD-D272: the box's Extract row says EXTRACT");
                Assert.IsNull(rig.Hud.StripText, "the old Uplink card (UPLINK READY / EXTRACT) stays down");
                foreach (var t in rig.Hud.GetComponentsInChildren<Text>(false)) StringAssert.DoesNotContain("UPLINK", t.text.ToUpperInvariant(), "no Uplink words in a Liberation");
            }
        }

        [Test]
        public void ALiberation_ShowsNoUplinkWaveCounterOrCard_AtAnyWave()
        {
            var r = Lib(); r.DevLibJump(2); InZone(r); Run(r, 0.5f);
            using (var rig = new Rig(r))
            {
                rig.Tick();
                Assert.AreEqual(ObjectiveRows.LibHoldLine(r), rig.Hud.ObjectiveLine);   // GDD-D272: the cameras have their own row
                Assert.IsNull(rig.Hud.StripText, "no Uplink card");
                Assert.AreEqual(ReadoutKind.Segments, rig.Hud.ReadoutShown);
            }
        }

        [Test]
        public void TheBreatherStrip_IsOff_InALiberationAndAnUplinkRaidWithResponses()
        {
            var lib = Lib(); lib.DevLibJump(1); Run(lib, 6f); lib.DevLibFill(0.2f); lib.DevKillAll(); Run(lib, 0.5f);
            Assert.Greater(lib.Breather, 0f, "self-test: the Liberation is in its breather");
            Assert.IsFalse(LoopHud.BreatherShows(lib, false), "one line at the top in a Liberation (GF-5)");
            var up = Uplink(); Assert.IsTrue(up.Responses, "self-test: splice responses");
            for (int t = 0; t < 60; t++) { up.Step(new PilotInput[1]); up.Events.Clear(); Assert.IsFalse(LoopHud.BreatherShows(up, false), "no WAVE 1 IN 1 in the first second"); }
        }

        [Test]
        public void TheLockTick_ShowsOnTheFullSegment_WhileItsKillsAreLeft()
        {
            var r = Lib(); r.DevLibJump(1); InZone(r); r.DevLibFill(0.2f); Run(r, 0.5f);
            Assert.AreEqual(ObjectiveStrip.ClearWave, ObjectiveStrip.Line(r));
            var o = ObjectiveStrip.Readout(r);
            Assert.IsTrue(o.Capped); Assert.AreEqual(1, o.Lit);
            using (var rig = new Rig(r)) { rig.Tick(); Assert.IsTrue(rig.Hud.LockTickShown); }
        }

        [Test]
        public void TheEliteWaves_AreMarked_OnTheirSegments()
        {
            var o = ObjectiveStrip.Readout(Lib());
            Assert.AreNotEqual(0, o.EliteMask & (1 << 2), "wave 3 holds an Elite");
            Assert.AreNotEqual(0, o.EliteMask & (1 << 4), "wave 5 holds an Elite");
        }

        [Test]
        public void TheCameraPips_ShowWhileACameraStands_ThenHide()   // GDD-D214 (5), S7
        {
            var r = Lib(); r.DevLibJump(2); InZone(r); Run(r, 0.5f);
            Assert.AreEqual(3, ObjectiveStrip.Readout(r).Cams, "three State cameras stand");
            using (var rig = new Rig(r)) { rig.Tick(); Assert.AreEqual(3, rig.Hud.CamPipsShown); }
            r.DevLibCamBreak(0); Assert.AreEqual(2, ObjectiveStrip.Readout(r).Cams);
            r.DevLibCamBreak(); Assert.AreEqual(-1, ObjectiveStrip.Readout(r).Cams, "none standing: the pips go");
            using (var rig = new Rig(r)) { rig.Tick(); Assert.AreEqual(0, rig.Hud.CamPipsShown); }
            var was = ObjectiveStrip.CamsLeft;
            try
            {
                ObjectiveStrip.CamsLeft = _ => 2;
                Assert.AreEqual(2, ObjectiveStrip.Readout(r).Cams);
                using (var rig = new Rig(r)) { rig.Tick(); Assert.AreEqual(3, rig.Hud.CamPipsShown, "three pips, two lit"); }
            }
            finally { ObjectiveStrip.CamsLeft = was; }
        }

        [Test]
        public void WaveArrivals_AreToasts_WithTheElite_AndAWaveHeld()
        {
            var r = Lib();
            Assert.AreEqual("Wave 3 · Elite incoming", ObjectiveStrip.Toast(r, new HlEvent { Type = HlEv.LibIncoming, A = 3 }, out bool own)); Assert.IsTrue(own);
            Assert.AreEqual("Wave 2 incoming", ObjectiveStrip.Toast(r, new HlEvent { Type = HlEv.LibIncoming, A = 2 }, out _));
            Assert.AreEqual("Wave 1 held", ObjectiveStrip.Toast(r, new HlEvent { Type = HlEv.WaveCleared, A = 1 }, out _));
            Assert.IsNull(ObjectiveStrip.Toast(r, new HlEvent { Type = HlEv.WaveStart, A = 1 }, out own)); Assert.IsTrue(own, "the call said it");
            Assert.IsNull(ObjectiveStrip.Toast(Uplink(), new HlEvent { Type = HlEv.WaveStart, A = 2 }, out own)); Assert.IsTrue(own, "an Uplink raid counts no waves");
        }

        [Test]
        public void TheLiberatedStamp_SaysTheBounty() => Assert.AreEqual("LIBERATED · +30 SCRAP", LiberationZoneView.StampWords(30));

        // ---- the x2 tag (GF-2)

        [Test]
        public void TheCrackdownX2Tag_ShowsAfterLiberationsWave4_AndFromAnUplinkRaidsLateClock()
        {
            var r = Lib(); Assert.IsFalse(CrackdownStrip.LateShown(r), "wave 1: single time");
            r.DevLibJump(5); Assert.IsTrue(r.CrackdownLate, "self-test"); Assert.IsTrue(CrackdownStrip.LateShown(r), "after wave 4: x2");
            var u = Uplink(); Assert.IsFalse(CrackdownStrip.LateShown(u));
            u.Phase = ExtractPhase.Boss; Assert.IsTrue(CrackdownStrip.LateShown(u), "past the third splice: x2");
            Assert.AreEqual("x2", CrackdownStrip.LateTag);
            if (!HlTune.CrackdownOn) return;
            using (var rig = new Rig(r)) { rig.Tick(); Assert.IsTrue(rig.Hud.AlertLevel.LateTagShown); }
            using (var rig = new Rig(Lib())) { rig.Tick(); Assert.IsFalse(rig.Hud.AlertLevel.LateTagShown); }
        }

        // ---- layout at 16:9, 16:10 and 21:9 (1280 x 720 is the 1920 x 1080 canvas: the scaler expands)

        static readonly Vector2[] Canvases = { new Vector2(1920f, 1080f), new Vector2(1920f, 1200f), new Vector2(2520f, 1080f) };

        [Test]
        public void TheCallsBand_ClearsTheColumns_AndTheStampSitsUnderTheToast()   // GDD-D272 (the strip's band is the calls band now)
        {
            foreach (var c in Canvases)
            {
                var band = HlHud.BeatBandFor(c, -1f); string at = c.ToString();
                Assert.IsFalse(band.Overlaps(HlHud.ScrapRect(c)) || band.Overlaps(HlHud.CommsRect(c)), at + ": clear of the top-left column");
                Assert.IsFalse(band.Overlaps(HlHud.AlertRect(c)) || band.Overlaps(ObjectivesBox.RectIn(c, ObjectivesBox.MaxH)), at + ": clear of the right column");
                Assert.IsFalse(band.Overlaps(HlHud.VitalsRect(c)) || band.Overlaps(HlHud.CastRect()), at + ": clear of the vitals and the tiles");
                float toastTop = HlHud.ToastY(false) - HlHud.ToastH * 0.5f;
                Assert.GreaterOrEqual(c.y - band.yMin, toastTop + HlHud.ToastH, at + ": the toast inside the band");
                Assert.GreaterOrEqual(LiberationZoneView.StampTop, toastTop + HlHud.ToastH, at + ": the LIBERATED stamp sits under the toast");
            }
        }

        [Test]
        public void TheReadout_WithItsCameraPips_FitsTheStripWidth()
        {
            var o = new StripReadout { Kind = ReadoutKind.Segments, Count = 5, Cams = 3 };
            Assert.LessOrEqual(ObjectiveStrip.CamX(2) + ObjectiveStrip.CamD * 0.5f, ObjectiveStrip.MaxW * 0.5f, "the last camera pip inside the strip");
            Assert.LessOrEqual(ObjectiveStrip.ReadoutW(o), ObjectiveStrip.MaxW);
        }

        [Test]
        public void TheStrip_YieldsToTheBossBar() => Assert.IsFalse(ObjectiveStrip.Shown(Uplink(), true, true));

        // ---- review round (2026-11-30): M1 to M3 and the cheap minors

        [Test]
        public void TheNetsightTitle_IsTheStripsLine_NeverAWaveCountOrUplinkReady()   // M1
        {
            var lib2 = Lib(); lib2.DevLibJump(2); InZone(lib2); Run(lib2, 0.5f);
            var up = Uplink(); Run(up, 1f); up.Phase = ExtractPhase.Approach;
            foreach (var (name, r) in new[] { ("lib wave 2", lib2), ("liberated", Liberated()), ("uplink approach", up) })
            {
                var t = NetsightView.Title(r);
                Assert.IsFalse(WaveCount.IsMatch(t), name + ": " + t); StringAssert.DoesNotContain("LEFT", t, name); StringAssert.DoesNotContain("UPLINK READY", t, name);
                StringAssert.Contains(ExtractHud.Printable(ObjectiveStrip.Line(r)), t, name + ": the strip's line");
            }
        }

        [Test]
        public void ALiberationsExtractPrompt_ShowsThePinkRunOut_AndItFalls()   // M2
        {
            var r = Liberated(); Assert.IsTrue(r.Choosing, "self-test: the Extract prompt");
            var o = ObjectiveStrip.Readout(r);
            Assert.AreEqual(ReadoutKind.Bar, o.Kind); Assert.IsTrue(o.Pink);
            float before = o.Part; Run(r, 1f);
            if (r.State == RaidState.Playing) Assert.Less(ObjectiveStrip.Readout(r).Part, before, "the run-out drains");
            var u = Uplink(); u.Choosing = true; u.ChooseT = u.Rules.ChooseTime * 0.5f;
            Assert.AreEqual(0.5f, ObjectiveStrip.Readout(u).Part, 1e-4f, "the Uplink raid's too");
        }

        [Test]
        public void UnderTheBossBar_TheBoxHoldsTheZoneBar()   // M3; GDD-D272: the zone bar moved into the OBJECTIVES box
        {
            Raid.QuietUplinkEnd = false;   // review M1: the zone row lives only without GDD-D265's quiet ending
            try { UnderTheBossBar_ZoneBar(); } finally { Raid.QuietUplinkEnd = true; }
        }
        void UnderTheBossBar_ZoneBar()
        {
            var r = Uplink(); r.Phase = ExtractPhase.Boss; r.Charge = 0.4f;
            var m = r.Mechs[0];
            r.Enemies.Add(new Enemy { Id = 900, Kind = EnemyKind.Boss, Hp = 100, MaxHp = 100, X = m.X, Z = m.Z + 40, R = 4, H = 12 });
            using (var rig = new Rig(r))
            {
                rig.Tick();
                Assert.IsNull(ObjectiveStrip.Line(r), "no strip line under the bar");
                var box = rig.Hud.Objectives; int zone = -1, state = -1;
                for (int i = 0; i < box.RowCount; i++) { if (box.RowReadout(i).Kind == ReadoutKind.Bar) zone = i; if (box.Kind(i) == RowKind.State) state = i; }
                Assert.GreaterOrEqual(state, 0, "a State row names the Juggernaut");
                StringAssert.Contains("JUGGERNAUT", box.RowText(state));
                Assert.GreaterOrEqual(zone, 0, "the zone row carries the bar");
                Assert.AreEqual(0.4f, box.RowReadout(zone).Part, 1e-4f, "the zone bar in the box");
            }
        }

        [Test]
        public void TheBusyRects_HoldTheBox_AndBeatBandIsTheCallsBand()
        {
            var c = new Vector2(1920f, 1080f); var busy = new List<Rect>();
            HlHud.BusyFor(c, new HlHud.HudUp { Box = 120f }, busy);
            CollectionAssert.Contains(busy, ObjectivesBox.RectIn(c, 120f));
            var r = Lib(); r.DevLibJump(2); InZone(r); Run(r, 0.5f);
            using (var rig = new Rig(r))
            {
                rig.Tick();
                var size = ((RectTransform)rig.Hud.transform).rect.size;
                Assert.AreEqual(HlHud.BeatBandFor(size, -1f), rig.Hud.BeatBand, "pod tags keep out of the calls band");
            }
        }

        [Test]
        public void TheHudsToasts_ReadTheRaidTheyArePassed_AndAnEliteWaveGetsOneToast()   // minors 2 and 4
        {
            var r = Lib();
            using (var rig = new Rig(r))
            {
                rig.Hud.OnEvent(new HlEvent { Type = HlEv.LibIncoming, A = 3 }, false, r);
                Assert.AreEqual("Wave 3 · Elite incoming", rig.Hud.ToastText);
                rig.Hud.OnEvent(new HlEvent { Type = HlEv.EnemySpawn, A = 1, V = 1 }, false, r);
                Assert.AreEqual("Wave 3 · Elite incoming", rig.Hud.ToastText, "no second Elite toast");
            }
            var u = Uplink();
            using (var rig = new Rig(u))
            {
                rig.Hud.OnEvent(new HlEvent { Type = HlEv.WaveStart, A = 2 }, false, u);
                Assert.IsFalse(rig.Hud.ToastUp, "an Uplink raid with responses toasts no wave");
            }
        }

        [Test]
        public void TheEliteMask_IsWorkedOutOncePerRaid() { var r = Lib(); Assert.AreEqual(ObjectiveStrip.EliteMask(r), ObjectiveStrip.EliteMask(r)); Assert.AreNotEqual(0, ObjectiveStrip.EliteMask(r)); }

        sealed class Rig : System.IDisposable
        {
            public HlHud Hud; Camera cam; readonly Raid raid;
            public Rig(Raid r)
            {
                raid = r; Hud = HlHud.Create(); Hud.TipDt = 0.016f;
                var go = new GameObject("strip cam"); cam = go.AddComponent<Camera>();
                var m = r.Mechs[0]; go.transform.position = new Vector3(m.X, m.Y + 12f, m.Z - 20f); go.transform.LookAt(new Vector3(m.X, m.Y, m.Z));
            }
            public void Tick() => Hud.Tick(raid, 0, cam, Vector3.zero, false);
            public void Dispose() { Object.DestroyImmediate(Hud.gameObject); Object.DestroyImmediate(cam.gameObject); }
        }

        // ---- GDD-D213 (S6 First Light tutorial): the beats' lines and readouts

        static Raid Training(TutStep s = TutStep.Move)
        {
            var r = new Raid(RaidSpec.FirstLightTraining(1), 77, 1); r.Dev.God = true; r.Dev.Freeze = true;
            r.Step(new PilotInput[1]); r.Events.Clear();
            if (s != TutStep.Move) { r.DevTutorialBeat((int)s); r.Events.Clear(); }
            return r;
        }

        // GDD-D250: the HUD reveals itself beat by beat, then shows everything
        [Test] public void Training_TheHudRevealsOnePieceAPhase()
        {
            Assert.AreEqual(0, TrainingReveal.Mask(Training(TutStep.Move)), "MOVE: armour and the crosshair only");
            Assert.AreEqual(TrainingReveal.Heat, TrainingReveal.Mask(Training(TutStep.JetDash)));
            Assert.AreEqual(TrainingReveal.Heat | TrainingReveal.Scrap, TrainingReveal.Mask(Training(TutStep.Shoot)));
            Assert.AreEqual(TrainingReveal.Heat | TrainingReveal.Scrap | TrainingReveal.Heavy, TrainingReveal.Mask(Training(TutStep.Heavy)));
            Assert.AreEqual(TrainingReveal.Heat | TrainingReveal.Scrap | TrainingReveal.Heavy, TrainingReveal.Mask(Training(TutStep.Box)), "no Bandwidth or powers before the beats end");
        }

        [Test] public void Training_AfterTheBeats_AndOnAnyOtherRaid_TheHudShowsEverything()
        {
            var r = Training(TutStep.Move); r.SkipTutorial();
            Assert.AreEqual(TrainingReveal.All, TrainingReveal.Mask(r));
            Assert.AreEqual(TrainingReveal.All, TrainingReveal.Mask(null));
            Assert.AreEqual(TrainingReveal.All, TrainingReveal.Mask(new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, 1, null)));
        }

        // GDD-D245: the icon hints show a beat's verb only after a stall, and never for a verb already done
        [Test] public void Training_NoIconBeforeTheStall_ThenTheBeatsVerb()
        {
            var r = Training(TutStep.Move);
            Assert.IsNull(ControlHint.TrainingTip(r), "a pilot who just arrived is not stalled");
            Run(r, ControlHint.TrainingStall + 0.5f);
            Assert.AreEqual(TipId.Move, ControlHint.TrainingTip(r));
            CollectionAssert.AreEqual(new[] { ControlHint.Cap.W, ControlHint.Cap.A, ControlHint.Cap.S, ControlHint.Cap.D }, ControlHint.CapsFor(TipId.Move, false, false, true));
            Assert.AreEqual(TipId.Fire, ControlHint.TrainingTip(Stalled(TutStep.Shoot)));
            Assert.AreEqual(TipId.Heavy, ControlHint.TrainingTip(Stalled(TutStep.Heavy)));
            Assert.AreEqual(TipId.JumpDash, ControlHint.TrainingTip(Stalled(TutStep.JetDash)));
            Assert.IsNull(ControlHint.TrainingTip(Stalled(TutStep.Box)), "HOLD E has its own ring");
        }

        // GDD-D276 (kr0 2026-12-07): the camera pill teaches T, then Y for the look, then gives way to the MOVE pill
        [Test] public void Training_TheCameraPill_ThenTheLookPill_ThenMove()
        {
            var r = Training(TutStep.Move);
            Assert.IsTrue(ControlHint.CameraHint(r)); Assert.IsFalse(ControlHint.LookHint(r), "T first");
            Run(r, ControlHint.LookHintFrom + 0.5f);
            Assert.IsTrue(ControlHint.LookHint(r)); CollectionAssert.AreEqual(new[] { ControlHint.Cap.Y }, ControlHint.Look);
            Run(r, ControlHint.CameraHintSecs - ControlHint.LookHintFrom);
            Assert.IsFalse(ControlHint.CameraHint(r) || ControlHint.LookHint(r), "both gone by the MOVE stall");
            Assert.AreEqual(TipId.Move, ControlHint.TrainingTip(r));
        }

        static Raid Stalled(TutStep s) { var r = Training(s); Run(r, ControlHint.TrainingStall + 0.5f); return r; }

        [Test] public void TheJumpDashIcon_NamesOnlyWhatIsLeft_AndLegsWithNoDashShowTheJetsAlone()
        {
            CollectionAssert.AreEqual(new[] { ControlHint.Cap.Space, ControlHint.Cap.Shift }, ControlHint.CapsFor(TipId.JumpDash, false, false, true));
            CollectionAssert.AreEqual(new[] { ControlHint.Cap.Shift }, ControlHint.CapsFor(TipId.JumpDash, true, false, true));
            CollectionAssert.AreEqual(new[] { ControlHint.Cap.Space }, ControlHint.CapsFor(TipId.JumpDash, false, true, true));
            CollectionAssert.AreEqual(new[] { ControlHint.Cap.Space }, ControlHint.CapsFor(TipId.JumpDash, false, false, false));
            Assert.IsNull(ControlHint.CapsFor(TipId.Trace, false, false, true), "only the four basic controls get icons");
            StringAssert.DoesNotContain("SHIFT", ControlHint.Words(TipId.JumpDash, false, false, true), "the words never name a key");
        }

        [Test] public void Training_EachBeat_HasItsLine_NamingItsKey()
        {
            Assert.IsNull(ObjectiveStrip.Line(Training(TutStep.Move)), "kr0 2026-12-03: no MOVE quest card");
            Assert.IsNull(ObjectiveStrip.Line(Training(TutStep.JetDash)), "kr0 2026-12-03: no JETS AND DASH quest card");
            Assert.AreEqual(ObjectiveStrip.TutShoot, ObjectiveStrip.Line(Training(TutStep.Shoot)));
            Assert.AreEqual(ObjectiveStrip.TutHeavy, ObjectiveStrip.Line(Landed(Training(TutStep.Heavy))));
            var box = Training(TutStep.Box); Run(box, ObjectiveStrip.BoxDelay + 0.05f);
            Assert.AreEqual(ObjectiveStrip.TutBox, ObjectiveStrip.Line(box));
        }

        // HEAVY's walker drops in: run until it stands (the line waits for it, P2)
        static Raid Landed(Raid r) { for (int i = 0; i < 600 && ObjectiveStrip.WalkerDropping(r); i++) { r.Step(new PilotInput[1]); r.Events.Clear(); } return r; }

        // ---- P2 HUD and onboarding (polish round 2026-11-30)

        [Test] public void Training_TheHeavyLine_WaitsForTheWalkersLanding()
        {
            var r = Training(TutStep.Heavy);
            Assert.IsTrue(ObjectiveStrip.WalkerDropping(r));
            Assert.AreEqual(ObjectiveStrip.WalkerIncoming, ObjectiveStrip.Line(r));
            Assert.IsFalse(ObjectiveStrip.RingCue(r), "no timing ring cue before the walker stands");
        }

        [Test] public void Training_TheHeavyLine_CuesTheTimingRing()
        {
            Assert.IsTrue(ObjectiveStrip.RingCue(Landed(Training(TutStep.Heavy))));
        }

        [Test] public void Liberation_DzSpeaksOnlyForNewInformation()
        {
            var r = Liberated();
            foreach (var b in new[] { CommsBeat.LibCamFirst, CommsBeat.LibCamNext, CommsBeat.VaultNearby, CommsBeat.VaultCameras, CommsBeat.VaultCracked, CommsBeat.VaultSealed, CommsBeat.VaultRemind })
                Assert.IsTrue(CommsCard.Quiet(b, r), b.ToString());
            foreach (var b in new[] { CommsBeat.LibCamsNudge, CommsBeat.LibCamsBlind, CommsBeat.LibWave1Hint }) Assert.IsFalse(CommsCard.Quiet(b, r), b.ToString());
            Assert.IsFalse(CommsCard.Quiet(CommsBeat.VaultNearby, new Raid(HlTune.Seed, 1)), "other raids keep their lines");
        }

        [Test] public void Training_TheHelpLines_AreNotSaid_AndTheMarkerNamesNoObject()
        {
            Assert.AreEqual(CommsBeat.None, TutorialLook.Line(new HlEvent { Type = HlEv.TutBeat, A = (int)TutStep.Move, B = 2 }));
            Assert.AreEqual(CommsBeat.TutMove, TutorialLook.Line(new HlEvent { Type = HlEv.TutBeat, A = (int)TutStep.Move, B = 0 }));
            Assert.AreEqual("32 M", TutorialLook.Text(TutStep.Shoot, 32));
            Assert.IsNull(TutorialLook.Text(TutStep.Done, 3));
        }

        [Test] public void Training_TheCards_AreQuestLines_NamingNoKey()
        {
            foreach (var l in new[] { ObjectiveStrip.TutMove, ObjectiveStrip.TutJetDash, ObjectiveStrip.TutJet, ObjectiveStrip.TutDash, ObjectiveStrip.TutShoot, ObjectiveStrip.TutHeavy, ObjectiveStrip.TutCut, ObjectiveStrip.TutBox })
            {
                Assert.LessOrEqual(l.Length, ObjectiveStrip.MaxChars, l);
                foreach (var k in new[] { "WASD", "SPACE", "SHIFT", "LMB", "RMB", "HOLD E" }) StringAssert.DoesNotContain(k, l);
            }
            Assert.AreEqual("MOVE TO POINT", ObjectiveStrip.TutMove); Assert.AreEqual("JUMP AND DASH", ObjectiveStrip.TutJetDash);
        }

        [Test] public void Training_TheBoxLine_Waits12SecondsAfterThePass()
        {
            var r = Training(TutStep.Box);
            Assert.IsNull(ObjectiveStrip.Line(r), "PERFECT's beat: the strip is quiet");
            Run(r, ObjectiveStrip.BoxDelay + 0.05f);
            Assert.AreEqual(ObjectiveStrip.TutBox, ObjectiveStrip.Line(r));
        }

        [Test] public void Training_DzsHeavyLine_WaitsForTheLanding()
        {
            var r = Training(TutStep.Heavy);
            var go = new GameObject("tutorial view"); var v = go.AddComponent<TutorialView>();
            try
            {
                v.OnSim(new HlEvent { Type = HlEv.TutBeat, A = (int)TutStep.Heavy, B = 0 }, r);
                Assert.AreEqual(Hardlight.Runtime.Ui.CommsBeat.TutHeavy, v.Pending, "held while the walker drops");
                Landed(r); v.TickPending(r);
                Assert.AreEqual(Hardlight.Runtime.Ui.CommsBeat.None, v.Pending, "said once it stands");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test] public void Liberation_HoldTheBlock_NamesTheCamerasStanding()
        {
            Assert.AreEqual("HOLD THE BLOCK · 3 CAMERAS", ObjectiveStrip.HoldLine(3));
            Assert.AreEqual("HOLD THE BLOCK · 1 CAMERA", ObjectiveStrip.HoldLine(1));
            Assert.AreEqual(ObjectiveStrip.HoldBlock, ObjectiveStrip.HoldLine(-1));
            foreach (var l in new[] { ObjectiveStrip.HoldBlock3, ObjectiveStrip.HoldBlock2, ObjectiveStrip.HoldBlock1, ObjectiveStrip.WalkerIncoming }) Assert.LessOrEqual(l.Length, ObjectiveStrip.MaxChars, l);
        }

        [Test] public void Liberation_TheExtractPrompt_NeverReadsUplinkReady()
        {
            var r = Liberated();
            Assert.AreNotEqual(ExtractHud.Ready, ExtractHud.Strip(r, r.Mechs[0]));
        }

        [Test] public void Training_JetAndDash_DropsEachVerbOnceDone()
        {
            var r = Training(TutStep.JetDash); var p = r.Mechs[0];
            r.Step(new[] { PilotInput.Make(0, 0, p.X + 40, p.Y + 4, p.Z, PilotInput.Jet) }); r.Events.Clear();
            Assert.IsNull(ObjectiveStrip.Line(r), "kr0 2026-12-03: no quest card for the beat");
            var o = ObjectiveStrip.Readout(r); Assert.AreEqual(ReadoutKind.Pips, o.Kind); Assert.AreEqual(3, o.Count, "GDD-D280: jump, dash, air dash"); Assert.AreEqual(1, o.Lit);
        }

        [Test] public void Training_At30Seconds_TheCardStaysTheSame()
        {
            var r = Training(TutStep.Move); Run(r, TutTune.Hint2 + 0.1f);
            Assert.IsNull(ObjectiveStrip.Line(r), "kr0 2026-12-03: no MOVE quest card, then or later");
        }

        [Test] public void Training_TheBoxsHold_IsTheBar()
        {
            var o = ObjectiveStrip.Readout(Training(TutStep.Box));
            Assert.AreEqual(ReadoutKind.Bar, o.Kind); Assert.AreEqual(0f, o.Part);
        }

        [Test] public void Training_TheCameraPips_HideUntilTheBeatsEnd()
        {
            var r = Training(TutStep.Move);
            Assert.AreEqual(-1, ObjectiveStrip.Readout(r).Cams);
            r.SkipTutorial(); Run(r, 0.1f);
            Assert.AreEqual(FlPhase.Scout, r.FlPhase);
            Assert.AreEqual(ReadoutKind.None, ObjectiveStrip.Readout(r).Kind, "kr0 2026-12-02: SCOUT counts nothing; the hunt's pips are the six cameras");
            Assert.AreEqual(ObjectiveStrip.CheckNetsight, ObjectiveStrip.Line(r), "First Light's next line after the beats: check Netsight");
            var m = r.Mechs[0]; var net = new PilotInput[1]; net[0] = PilotInput.Make(0, 0, m.X + 40, m.Y + 4, m.Z, 0).WithVision(true);
            for (int t = 0; t < 6; t++) r.Step(net);
            Assert.AreEqual(ObjectiveStrip.TraceCameras, ObjectiveStrip.Line(r), "GDD-D267: vision on: trace the cameras");
            var tr = new PilotInput[1]; tr[0] = net[0].WithSlot(HlTune.PingSlot, m.X, m.Y, m.Z); r.Step(tr);
            for (int t = 0; t < 6; t++) r.Step(net);
            Assert.AreEqual(ObjectiveStrip.LeaveNetsight, ObjectiveStrip.Line(r), "traced: leave it");
        }
    }
}
