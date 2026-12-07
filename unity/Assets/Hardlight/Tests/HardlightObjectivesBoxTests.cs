using System.Collections.Generic;
using System.Text.RegularExpressions;
using Hardlight.Gen;
using Hardlight.Runtime;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // GDD-D272 (HUD layout A, kr0 2026-12-07): the OBJECTIVES box under the Alert Level panel at the top right. The rows per mission kind and
    // phase (ObjectiveRows, pure), the words (28 characters, no key names, no BOSS), the fold, the REVIVE row, the box's place in the HUD,
    // the juicer's hooks and the key pill that carries EXTRACT's key. kr0 report db45382b: First Light's JUMP and DASH beats are rows.
    // Views only; one rule per test.
    public class HardlightObjectivesBoxTests
    {
        static Raid Uplink() => new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1);
        static Raid Lib() { var r = new Raid(RaidSpec.Liberation(1), 77, 1); r.Dev.God = true; r.Dev.Freeze = true; return r; }
        static Raid Training(TutStep s)
        {
            var r = new Raid(RaidSpec.FirstLightTraining(1), 77, 1); r.Dev.God = true; r.Dev.Freeze = true;
            r.Step(new PilotInput[1]); r.Events.Clear();
            if (s != TutStep.Move) { r.DevTutorialBeat((int)s); r.Events.Clear(); }
            return r;
        }
        static Raid FirstLightWaves() { var r = new Raid(RaidSpec.FirstLightMission(1), 77, 1); r.Dev.God = true; r.Step(new PilotInput[1]); r.Events.Clear(); r.DevFlClearHunt(); r.Events.Clear(); return r; }
        static Raid Convoy() { var r = new Raid(RaidSpec.Convoy(2), 4, 1, true, 4); foreach (var m in r.Mechs) m.Armor = m.MaxArmor = 1e6f; r.Step(null); r.Events.Clear(); return r; }
        static Raid ConvoyAtStop() { var r = Convoy(); r.DevConvoyTo(2); r.Events.Clear(); return r; }
        static Raid Strike()
        {
            var spec = RaidSpec.Uplink(2).With(x => { x.Kind = RaidKind.Strike; x.Profile = ProfileId.FoundryBelt; x.Rule = RaidRule.FurnaceDraft; });
            var r = new Raid(spec, 77, 1, true, 4); foreach (var m in r.Mechs) m.Armor = m.MaxArmor = 1e6f; r.Step(null); r.Events.Clear(); return r;
        }
        static void Run(Raid r, float s) { var inp = new PilotInput[r.Mechs.Count]; for (int t = 0; t < (int)(s * 60); t++) { r.Step(inp); r.Events.Clear(); } }

        static List<ObjectiveRow> Rows(Raid r, string[] names = null) { var l = new List<ObjectiveRow>(); ObjectiveRows.Build(r, r.Mechs[0], l, -1f, names); return l; }
        static string Show(List<ObjectiveRow> rows) { var s = new List<string>(); foreach (var x in rows) s.Add(x.Kind + ":" + x.Text); return string.Join(" | ", s); }

        sealed class Rig : System.IDisposable
        {
            public HlHud Hud; readonly Camera cam; readonly Raid raid;
            public Rig(Raid r)
            {
                raid = r; Hud = HlHud.Create(); Hud.TipDt = 0.016f;
                var go = new GameObject("objectives box cam"); cam = go.AddComponent<Camera>();
                var m = r.Mechs[0]; go.transform.position = new Vector3(m.X, m.Y + 12f, m.Z - 20f); go.transform.LookAt(new Vector3(m.X, m.Y, m.Z));
            }
            public void Tick() => Hud.Tick(raid, 0, cam, Vector3.zero, false);
            public void Dispose() { Object.DestroyImmediate(Hud.gameObject); Object.DestroyImmediate(cam.gameObject); }
        }

        // ---- the rows (item 1)

        [Test]
        public void AnUplink_InTheCharge_StrikesTheHack_AndHoldsTheZoneWithItsBar()
        {
            Raid.QuietUplinkEnd = false;   // the A/B static: the charge rows live only without GDD-D265's quiet ending (review M1)
            try
            {
                var r = Uplink(); r.Phase = ExtractPhase.Charge; r.Charge = 0.3f;
                var rows = Rows(r);
                Assert.IsTrue(rows.Exists(x => x.Kind == RowKind.Done && ReferenceEquals(x.Text, ObjectiveStrip.Hack)), Show(rows));
                var cur = rows.Find(x => x.Kind == RowKind.Current);
                Assert.IsTrue(cur.Text == ObjectiveStrip.HoldZone || cur.Text == ObjectiveStrip.GetIn, Show(rows));
                Assert.AreEqual(ReadoutKind.Bar, cur.Readout.Kind, "the zone bar"); Assert.AreEqual(0.3f, cur.Readout.Part, 1e-4f);
            }
            finally { Raid.QuietUplinkEnd = true; }
        }

        [Test]
        public void AnUplink_InTheBossFight_FoldsTheDoneSteps_AndNamesTheJuggernautInRed()
        {
            var r = Uplink(); r.Phase = ExtractPhase.Boss; r.Charge = 0.5f;
            var rows = Rows(r);
            Assert.AreEqual(RowKind.Fold, rows[0].Kind, Show(rows)); StringAssert.EndsWith(" DONE", rows[0].Text);
            var state = rows.Find(x => x.Kind == RowKind.State);
            StringAssert.Contains("JUGGERNAUT", state.Text, "the State row says what to kill");
            Assert.AreEqual(HlPaletteRed(), ObjectivesBox.TextColour(RowKind.State), "State red");
            Assert.IsFalse(rows.Exists(x => x.Kind == RowKind.Done), "no loose done rows once folded");
            Assert.IsTrue(r.QuietEnd, "the fixture plays GDD-D265's quiet ending");
            Assert.IsFalse(rows.Exists(x => x.Text == ObjectiveStrip.HoldZone || x.Text == ObjectiveStrip.GetIn), "no zone to stand in (review M1): " + Show(rows));
        }
        static Color HlPaletteRed() => Hardlight.Runtime.Feel.HlPalette.GovRed;

        [Test]
        public void AfterTheBossFalls_TheBoxSaysEXTRACT_OverThePinkHoldBar_ThenEXTRACTINGn()   // GDD-D265 (review M1): HOLD E stays on the terminal prompt
        {
            var r = Uplink(); r.Phase = ExtractPhase.Secure; r.ExtractLingerAt = -1;
            Assert.AreEqual(ExtractHud.ExtractAt, ObjectiveStrip.Line(r), "the strip line (the Netsight title) names no key either");
            var rows = Rows(r);
            Assert.AreEqual(RowKind.Fold, rows[0].Kind, "the done rows fold: " + Show(rows));
            var ex = rows.Find(x => x.Kind == RowKind.Extract);
            Assert.AreEqual("EXTRACT", ex.Text, Show(rows)); Assert.AreEqual(ReadoutKind.Bar, ex.Readout.Kind); Assert.IsTrue(ex.Readout.Pink, "the pink hold bar");
            Assert.AreNotEqual(ObjectiveStrip.GetReady, ex.Text);
            r.ExtractLingerAt = r.Tick + 4 * FixedClock.Hz;
            var a = Rows(r).Find(x => x.Kind == RowKind.Extract).Text; var b = Rows(r).Find(x => x.Kind == RowKind.Extract).Text;
            Assert.AreEqual("EXTRACTING 4", a); Assert.AreSame(a, b, "the countdown line is cached, not built a frame");
        }

        [Test]
        public void TheConvoyRow_IsTheSameStringTwoFramesRunning_DuringAStop()   // review M3
        {
            var r = ConvoyAtStop();
            Assert.GreaterOrEqual(r.CurStop, 0, "the fixture stands at a stop");
            var a = Rows(r); var b = Rows(r);
            Assert.AreSame(a[0].Text, b[0].Text, "no new string a frame: " + Show(a));
        }

        [Test]
        public void ConvoyAndStrike_HaveTheirRows()   // review S6
        {
            var c = Convoy(); var rows = Rows(c);
            Assert.IsTrue(rows.Exists(x => x.Text == ObjectiveRows.Truck), "a TRUCK row: " + Show(rows));
            c.Truck.Armor = c.Truck.MaxArmor * 0.2f; rows = Rows(c);
            Assert.AreEqual(RowKind.State, rows.Find(x => x.Text == ObjectiveRows.Truck).Kind, "under 30% the truck row is red");
            c.Delivered = true; rows = Rows(c);
            Assert.AreEqual(RowKind.Extract, rows[0].Kind, Show(rows));
            var s = Strike(); rows = Rows(s);
            Assert.AreEqual(RowKind.Current, rows[0].Kind, Show(rows)); Assert.AreEqual(ReadoutKind.Pips, rows[0].Readout.Kind, "the sites as pips");
            s.Strikes[0].State = StrikeSite.Planted; s.Strikes[0].Disarm = 1f; rows = Rows(s);
            Assert.AreEqual(ObjectiveRows.StopDisarm, rows[0].Text, "a disarm is a State row (review S1): " + Show(rows));
            s.Strikes[0].Disarm = 0f; s.PickupOn = true; rows = Rows(s);
            Assert.IsTrue(rows.Exists(x => x.Kind == RowKind.Extract), "the pickup row: " + Show(rows));
        }

        [Test]
        public void ShortRows_CarryNoReadout()   // review M4: a Done, Next or Fold row is too short for pips or a bar
        {
            foreach (var (name, r) in States())
                foreach (var row in Rows(r))
                    if (row.Kind == RowKind.Done || row.Kind == RowKind.Next || row.Kind == RowKind.Fold)
                        Assert.AreEqual(ReadoutKind.None, row.Readout.Kind, name + ": " + row.Kind + " " + row.Text);
        }

        [Test]
        public void ADownPartner_KeepsTheBoxToThreeLiveRows()   // review M6
        {
            foreach (var r in new[] { new Raid(RaidSpec.Convoy(2), 4, 2, true, 4), new Raid(HlTune.Seed, 2, true, HlTune.Seed, null, null, 1) })
            {
                if (r.Spec.Kind == RaidKind.Convoy) { foreach (var m in r.Mechs) m.Armor = m.MaxArmor = 1e6f; r.Step(null); r.Events.Clear(); r.DevConvoyTo(2); }
                r.Mechs[1].Dead = true;
                var rows = new List<ObjectiveRow>(); ObjectiveRows.Build(r, r.Mechs[0], rows, -1f, new[] { "kr0", "Spooky" });
                int live = 0; foreach (var x in rows) if (x.Kind != RowKind.Fold) live++;
                Assert.LessOrEqual(live, ObjectiveRows.MaxRows, r.Spec.Kind + ": " + Show(rows));
                int rv = rows.FindIndex(x => x.Text == "REVIVE SPOOKY");
                Assert.IsTrue(rv == 0 || (rv == 1 && rows[0].Kind == RowKind.Fold), r.Spec.Kind + ": REVIVE heads the rows: " + Show(rows));
            }
        }

        [Test]
        public void TheExtractPrompt_IsOneRow_ExactlyEXTRACT_WithThePinkRunOut()   // item 15
        {
            var r = Uplink(); r.Phase = ExtractPhase.Choose; r.Choosing = true; r.ChooseT = r.Rules.ChooseTime * 0.5f;
            var rows = Rows(r);
            Assert.AreEqual(1, rows.Count, Show(rows));
            Assert.AreEqual(RowKind.Extract, rows[0].Kind); Assert.AreEqual("EXTRACT", rows[0].Text);
            Assert.AreEqual(ReadoutKind.Bar, rows[0].Readout.Kind); Assert.IsTrue(rows[0].Readout.Pink);
        }

        [Test]
        public void ALiberation_HoldsTheBlock_AndTheCamerasHaveTheirOwnRow()
        {
            var r = Lib(); r.DevLibJump(2); r.DevTeleport(r.Mechs[0], r.LibX, r.LibZ, r.LibY); Run(r, 0.5f);
            var rows = Rows(r);
            Assert.AreEqual(ObjectiveRows.LibHoldLine(r), rows[0].Text, Show(rows));
            Assert.AreEqual(ReadoutKind.Segments, rows[0].Readout.Kind, "the wave segments");
            Assert.AreEqual(-1, rows[0].Readout.Cams, "no camera pips on the hold row");
            var cams = rows.Find(x => ReferenceEquals(x.Text, ObjectiveStrip.BreakCams));
            Assert.AreEqual(ReadoutKind.Pips, cams.Readout.Kind, "the cameras as pips on their own row");
        }

        [Test]
        public void FirstLight_JumpDashAndAirDash_AreThreeRows_EachStruckOnceDone()   // kr0 report db45382b; GDD-D279 adds AIR DASH
        {
            var r = Training(TutStep.JetDash);
            var rows = Rows(r);
            Assert.AreEqual(3, rows.Count, Show(rows));
            Assert.AreEqual(ObjectiveStrip.TutJet, rows[0].Text); Assert.AreEqual(ObjectiveStrip.TutDash, rows[1].Text); Assert.AreEqual(ObjectiveStrip.TutAirDash, rows[2].Text);
            Assert.AreEqual(RowKind.Current, rows[0].Kind); Assert.AreEqual(RowKind.Current, rows[1].Kind); Assert.AreEqual(RowKind.Current, rows[2].Kind);
            var p = r.Mechs[0];
            r.Step(new[] { PilotInput.Make(0, 0, p.X + 40, p.Y + 4, p.Z, PilotInput.Jet) }); r.Events.Clear();
            Assume.That(r.TutJetDone, "self-test: the jump counted");
            rows = Rows(r);
            Assert.AreEqual(RowKind.Done, rows[0].Kind, "JUMP struck"); Assert.AreEqual(RowKind.Current, rows[1].Kind, "DASH still to do");
            foreach (var x in rows) Assert.IsFalse(Regex.IsMatch(x.Text, @"\b(SPACE|SHIFT)\b"), "the key stays on the key pill: " + x.Text);
            CollectionAssert.AreEqual(new[] { ControlHint.Cap.Shift }, ControlHint.CapsFor(TipId.JumpDash, true, false, true), "the pill shows what is left");
        }

        [Test]
        public void FirstLight_SecureTheArea_KeepsItsThreeSegments()   // QA F10 (moved from the strip)
        {
            var r = FirstLightWaves();
            Assume.That(r.FlPhase, Is.EqualTo(FlPhase.Waves), "self-test: the waves");
            var rows = Rows(r);
            var cur = rows.Find(x => x.Kind == RowKind.Current);
            Assert.AreEqual(ReadoutKind.Segments, cur.Readout.Kind, Show(rows));
            Assert.AreEqual(3, cur.Readout.Count, "three segments in First Light");
            Assert.IsTrue(rows.Exists(x => x.Kind == RowKind.Done && ReferenceEquals(x.Text, ObjectiveStrip.DestroyCameras)), "the hunt struck");
        }

        // ---- the words (item 14)

        static readonly Regex KeyName = new Regex(@"\b(HOLD E|PRESS|ENTER|RMB|LMB|TAB|SHIFT|SPACE|MOUSE)\b");

        static IEnumerable<(string, Raid)> States()
        {
            foreach (ExtractPhase ph in System.Enum.GetValues(typeof(ExtractPhase))) { var u = Uplink(); u.Phase = ph; yield return ("uplink " + ph, u); }
            { var u = Uplink(); u.Phase = ExtractPhase.Choose; u.Choosing = true; yield return ("uplink choosing", u); }
            yield return ("lib before wave 1", Lib());
            { var r = Lib(); r.DevLibJump(2); r.DevTeleport(r.Mechs[0], r.LibX, r.LibZ, r.LibY); Run(r, 0.5f); yield return ("lib filling", r); }
            foreach (TutStep s in new[] { TutStep.Move, TutStep.JetDash, TutStep.Shoot, TutStep.Heavy, TutStep.Box }) yield return ("training " + s, Training(s));
            yield return ("first light waves", FirstLightWaves());
            yield return ("convoy rolling", Convoy()); yield return ("convoy at a stop", ConvoyAtStop());
            { var c = Convoy(); c.Truck.Armor = c.Truck.MaxArmor * 0.2f; yield return ("convoy truck low", c); }
            { var c = Convoy(); c.Delivered = true; yield return ("convoy delivered", c); }
            yield return ("strike plant", Strike());
            { var s = Strike(); s.PickupOn = true; yield return ("strike pickup", s); }
        }

        [Test]
        public void EveryRow_Is28CharactersAtMost_NamesNoKey_AndNeverSaysBOSS()
        {
            var bad = new List<string>();
            foreach (var (name, r) in States())
                foreach (var row in Rows(r, new[] { "kr0", "A pilot with a very long name indeed" }))
                {
                    if (row.Text.Length > ObjectiveStrip.MaxChars) bad.Add(name + ": too long: " + row.Text);
                    if (KeyName.IsMatch(row.Text)) bad.Add(name + ": a key name: " + row.Text);
                    if (HardlightHudLayoutTests.IsBadBoss(row.Text)) bad.Add(name + ": BOSS: " + row.Text);
                    if (row.Sub != null && KeyName.IsMatch(row.Sub)) bad.Add(name + ": a key name in the sub line: " + row.Sub);
                    if (name == "uplink " + ExtractPhase.Secure && ReferenceEquals(row.Text, ObjectiveStrip.GetReady)) bad.Add(name + ": GET READY in the quiet ending (review M1)");
                }
            Assert.AreEqual(28, ObjectiveStrip.MaxChars);
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        // ---- the fold and the revive row (items 1, 8)

        [Test]
        public void TheFold_SaysNDone_CachedPerCount()
        {
            Assert.AreEqual("2 DONE", ObjectiveRows.FoldText(2));
            Assert.AreSame(ObjectiveRows.FoldText(3), ObjectiveRows.FoldText(3), "no string per frame");
        }

        [Test]
        public void ADownPartner_IsTheTopRow_REVIVEAndTheirName_InAtMost28()
        {
            Assert.AreEqual("REVIVE KR0", ObjectiveRows.ReviveLine("kr0"));
            var lng = ObjectiveRows.ReviveLine("A pilot with a very long name indeed");
            StringAssert.StartsWith("REVIVE ", lng); Assert.LessOrEqual(lng.Length, ObjectiveStrip.MaxChars);
            var r = new Raid(HlTune.Seed, 2, true, HlTune.Seed, null, null, 1);
            r.Mechs[1].Dead = true;
            var rows = new List<ObjectiveRow>(); ObjectiveRows.Build(r, r.Mechs[0], rows, -1f, new[] { "kr0", "Spooky" });
            Assert.AreEqual(RowKind.State, rows[0].Kind); Assert.AreEqual("REVIVE SPOOKY", rows[0].Text);
            rows.Clear(); ObjectiveRows.Build(r, r.Mechs[1], rows, -1f, null);
            Assert.IsFalse(rows.Exists(x => x.Text.StartsWith("REVIVE")), "the down pilot's own box has no REVIVE row for themselves");
        }

        // ---- the box in the HUD (items 1, 2, 4)

        [Test]
        public void TheBox_SitsUnderTheAlertLevel_AsWideAsIt_AndHidesWithNoRows()
        {
            Assert.AreEqual(190f, ObjectivesBox.Top, 0.01f, "top 190"); Assert.AreEqual(400f, ObjectivesBox.W, 0.01f); Assert.AreEqual(40f, ObjectivesBox.Right, 0.01f);
            Assert.AreEqual(490f, ObjectivesBox.MaxBottom, 0.01f, "never past 490");
            var r = Uplink();
            using (var rig = new Rig(r))
            {
                rig.Tick();
                var box = rig.Hud.Objectives;
                Assert.IsTrue(box.Visible); Assert.AreEqual("OBJECTIVES", box.HeadText);
                Assert.AreEqual(new Vector2(1f, 1f), box.Root.anchorMin); Assert.AreEqual(new Vector2(-40f, -190f), box.Root.anchoredPosition);
                Assert.LessOrEqual(box.BottomNow, ObjectivesBox.MaxBottom); Assert.Greater(box.HeightNow, ObjectivesBox.HeadH);
                Assert.AreEqual(ObjectivesBox.Top + box.HeightNow, box.BottomNow, 0.01f);
                r.State = RaidState.Lost; rig.Tick();
                Assert.IsFalse(box.Visible, "no rows: no box"); Assert.AreEqual(ObjectivesBox.Top, box.BottomNow, "the foot falls back to the top");
            }
        }

        [Test]
        public void TheRows_Colour_ByKind()
        {
            Assert.AreEqual(ObjectivesBox.ExtractPink, ObjectivesBox.TextColour(RowKind.Extract));
            Assert.AreEqual((Color)Hardlight.InkKit.Ink.Ink0, ObjectivesBox.TextColour(RowKind.Current));
            Assert.AreEqual(ObjectivesBox.NextAlpha, ObjectivesBox.AlphaOf(RowKind.Next)); Assert.AreEqual(ObjectivesBox.DoneAlpha, ObjectivesBox.AlphaOf(RowKind.Done));
            Assert.AreEqual(1f, ObjectivesBox.AlphaOf(RowKind.Current));
        }

        // ---- the juicer's hooks (HudDealFeel, ObjectivesBoxFeel)

        [Test]
        public void TheHooks_CountADoneRow_AndKeyTheRows()
        {
            var r = Training(TutStep.JetDash);
            using (var rig = new Rig(r))
            {
                rig.Tick();
                var box = rig.Hud.Objectives;
                Assert.AreEqual(3, box.RowCount); Assert.AreEqual(ObjectiveStrip.TutJet + "|" + ObjectiveStrip.TutDash + "|" + ObjectiveStrip.TutAirDash, box.RowsKey);   // GDD-D279
                int serial = box.DoneSerial;
                var p = r.Mechs[0];
                r.Step(new[] { PilotInput.Make(0, 0, p.X + 40, p.Y + 4, p.Z, PilotInput.Jet) }); r.Events.Clear();
                Assume.That(r.TutJetDone, "self-test: the jump counted");
                rig.Tick();
                Assert.AreEqual(serial + 1, box.DoneSerial, "one row turned Done");
                Assert.AreEqual(RowKind.Done, box.Kind(0)); Assert.AreEqual(ObjectiveRows.DoneWord, box.StampWord(0), "its mini stamp's word");
                for (int i = 0; i < box.RowCount; i++) { Assert.IsNotNull(box.RowBody(i)); Assert.IsNotNull(box.RowGroup(i)); Assert.IsNotNull(box.MiniStamp(i)); Assert.IsNotNull(box.Check(i)); }
                Assert.IsNotNull(box.EdgeRed); Assert.AreEqual(0f, box.EdgeRed.color.a, "the red edge waits for the juicer");
            }
        }

        // ---- the key pill carries EXTRACT's key (item 15)

        [Test]
        public void InTheExtractPrompt_ThePillShowsTheExtractKey_AndTheBoxSaysEXTRACT()
        {
            var r = Uplink(); r.Phase = ExtractPhase.Choose; r.Choosing = true; r.ChooseT = r.Rules.ChooseTime;
            Assert.IsTrue(ControlHint.ExtractHint(r, r.Mechs[0]));
            using (var rig = new Rig(r))
            {
                rig.Tick();
                Assert.AreEqual("EXTRACT", rig.Hud.ObjectiveLine, "the row says EXTRACT, no key");
                Assume.That(rig.Hud.Lane.Free, "the pill waits for a free lane (QA F7)");
                Assert.AreEqual(KeyMap.KeyLabel(KeyMap.Current.Get(Act.Extract)).ToUpperInvariant(), rig.Hud.HintCapsShown, "the pill carries the key");
                Assert.AreEqual(ControlHint.ExtractWords, rig.Hud.HintWordsShown);
            }
            r.Choosing = false; Assert.IsFalse(ControlHint.ExtractHint(r, r.Mechs[0]), "no prompt: no pill");
        }

        // ---- calls and toasts (item 10)

        [Test]
        public void TheCallsLane_SitsAt60_Or212UnderTheBossBar_AndACallPrintsOrange()
        {
            Assert.AreEqual(60f, HlHud.ToastY(false)); Assert.AreEqual(212f, HlHud.ToastY(false, true));
            Assert.GreaterOrEqual(HlHud.ToastY(false, true) - HlHud.ToastH * 0.5f, BossBarPlace.DockTop + BossBarPlace.BarH - 0.01f, "under the docked boss bar");
            var r = Uplink();
            using (var rig = new Rig(r))
            {
                rig.Tick();
                rig.Hud.ClearToast(); rig.Hud.Call_ForTest("WAVE INBOUND");   // review S6: a call through the lane, asserted unconditionally
                Assert.IsTrue(rig.Hud.ToastIsCall, "the lane printed the call");
                Assert.AreEqual(HlHud.CallColour, rig.Hud.ToastColour, "a call in orange");
                Assert.IsNotNull(rig.Hud.ToastFont); StringAssert.StartsWith("Bangers", rig.Hud.ToastFont.name, "in the shout font");
                Assert.AreEqual(HlHud.CallSize, rig.Hud.ToastFontSize);
            }
        }
    }
}
