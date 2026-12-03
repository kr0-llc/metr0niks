using System;
using System.Collections.Generic;
using Hardlight.Runtime;
using Hardlight.Runtime.CityMap;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // kr0 2026-12-02 (First Light, op 1's onboarding mission): the views. The objective strip's words and readout per phase, the Netsight camera marks, Dz33's two beats (once a
    // raid, none for the hunt itself), and First Light's names, icon and texts on the city map, the splash, the pause screen and Dao's feed. Reads the sim, writes nothing back.
    public class HardlightFirstLightViewTests
    {
        const int Hz = 60;
        static Raid Hunt(int seed = 77) { var r = new Raid(RaidSpec.FirstLightMission(1), seed, 1); r.Dev.God = true; return r; }
        static Raid Train(int seed = 77) { var r = new Raid(RaidSpec.FirstLightTraining(1), seed, 1); r.Dev.God = true; return r; }

        static List<HlEvent> Run(Raid r, float secs, PilotInput? held = null)
        {
            var seen = new List<HlEvent>(); var inp = new PilotInput[r.Mechs.Count];
            if (held.HasValue) inp[0] = held.Value;
            for (int t = 0, n = (int)Math.Round(secs * Hz); t < n && r.State == RaidState.Playing; t++) { r.Step(inp); seen.AddRange(r.Events); r.Events.Clear(); }
            return seen;
        }

        // ---- the strip

        [Test] public void TheHuntLine_IsDestroyTheCameras_AndFitsTheStrip()
        {
            Assert.AreEqual("DESTROY THE CAMERAS", ObjectiveStrip.DestroyCameras);
            Assert.LessOrEqual(ObjectiveStrip.DestroyCameras.Length, ObjectiveStrip.MaxChars);
        }

        [Test] public void TheZoneMarker_ShowsInTheWavesOutsideTheRing_AndNeverBefore()
        {
            var r = Hunt(); Run(r, 0.2f);
            Assert.IsFalse(Hardlight.Runtime.Mission.LiberationLook.ZoneMarkShown(r, r.LibR + 50f), "the hunt");
            Assert.AreEqual("ZONE \u00b7 120 M", Hardlight.Runtime.Mission.LiberationLook.ZoneText(120));
        }

        [Test] public void TheStrip_Hunting_SaysDestroyTheCamerasAndShowsFourCameraPips()
        {
            var r = Hunt(); Run(r, 0.2f);
            Assert.AreEqual(FlPhase.Hunt, r.FlPhase);
            Assert.AreEqual(ObjectiveStrip.DestroyCameras, ObjectiveStrip.Line(r));
            Assert.AreEqual(ObjectiveStrip.FirstLightText(r), ObjectiveStrip.Line(r));
            var o = ObjectiveStrip.Readout(r);
            Assert.AreEqual(ReadoutKind.Pips, o.Kind); Assert.AreEqual(FlTune.Cams, o.Count); Assert.AreEqual(0, o.Lit);
            r.DevLibCamBreak(0); r.DevLibCamBreak(1);
            o = ObjectiveStrip.Readout(r);
            Assert.AreEqual(2, o.Lit, "a lit pip per camera down"); Assert.AreEqual(ObjectiveStrip.DestroyCameras, ObjectiveStrip.Line(r));
            Assert.IsTrue(ObjectiveStrip.Shown(r, true, false));
        }

        [Test] public void TheStrip_InScout_SaysCheckNetsight_WithNoReadout_AndNoKeyName()
        {
            var r = Train(); Run(r, 0.2f); r.SkipTutorial(); Run(r, 0.1f);
            Assert.AreEqual(FlPhase.Scout, r.FlPhase);
            Assert.AreEqual(ObjectiveStrip.CheckNetsight, ObjectiveStrip.Line(r));
            Assert.AreEqual(ReadoutKind.None, ObjectiveStrip.Readout(r).Kind);
            StringAssert.DoesNotContain("TAB", ObjectiveStrip.Line(r));
        }

        [Test] public void TheStrip_InTraining_StaysOnTheQuestCards()
        {
            var r = Train(); Run(r, 0.2f);
            Assert.AreEqual(FlPhase.Training, r.FlPhase);
            Assert.IsNull(ObjectiveStrip.FirstLightText(r), "the beats' own cards speak");
            Assert.AreEqual(ObjectiveStrip.TutLine(r), ObjectiveStrip.Line(r));
        }

        [Test] public void TheStrip_InTheWaves_SaysSecureTheArea_WithThreeSegments_AndNoCameraPips()
        {
            var r = Hunt(); Run(r, 0.1f); r.DevFlClearHunt();
            Assert.AreEqual(FlPhase.Waves, r.FlPhase);
            Assert.AreEqual("SECURE THE AREA", ObjectiveStrip.Line(r));
            var o = ObjectiveStrip.Readout(r);
            Assert.AreEqual(ReadoutKind.Segments, o.Kind); Assert.AreEqual(3, o.Count); Assert.AreEqual(-1, o.Cams, "all are down: no camera pips");
        }

        [Test] public void TheStrip_ForAPlainLiberation_IsUntouched()
        {
            var r = new Raid(RaidSpec.Liberation(1), 77, 1); r.Dev.God = true; Run(r, 0.1f);
            Assert.IsNull(ObjectiveStrip.FirstLightText(r));
            Assert.AreEqual(ObjectiveStrip.GetIn, ObjectiveStrip.Line(r));
            Assert.AreEqual(5, ObjectiveStrip.Readout(r).Count, "five segments");
        }

        // ---- Netsight

        [Test] public void Netsight_ShowsTheSixCameras_FromScoutThroughTheHunt_AndOffForAPlainLiberation()
        {
            var r = Train(); Run(r, 0.2f);
            Assert.IsFalse(NetsightVaults.FirstLightCams(r), "not during the training");
            r.SkipTutorial(); Run(r, 0.1f);
            Assert.IsFalse(NetsightVaults.FirstLightCams(r), "kr0 2026-12-02: not in Scout until Netsight has been opened"); Assert.IsFalse(r.FlFirstLook);
            var m = r.Mechs[0]; var vis = PilotInput.Make(0, 0, m.X + 40, m.Y + 4, m.Z, 0).WithVision(true);
            Run(r, 0.1f, vis); Assert.IsFalse(r.FlFirstLook, "GDD-D267: vision alone does not light them");
            Run(r, 0.05f, vis.WithSlot(HlTune.PingSlot, m.X, m.Y, m.Z)); Run(r, 0.05f, vis);
            Assert.IsTrue(r.FlFirstLook); Assert.IsTrue(NetsightVaults.FirstLightCams(r), "the Trace lights them"); Assert.AreEqual(FlTune.Cams, r.LibCameras.Count);
            Assert.IsTrue(NetsightVaults.FirstLightCams(r));
            Assert.AreEqual(NetsightVaults.FirstLightCameraWords, NetsightVaults.CameraWords(r));
            Assert.AreNotEqual(0, (int)(NetsightVaults.LegendFor(r) & NetsightScreen.LegendRow.Camera), "the legend names the camera mark");
            r.DevFlClearHunt();
            Assert.IsFalse(NetsightVaults.FirstLightCams(r), "the waves: the map is done with the cameras");
            var lib = new Raid(RaidSpec.Liberation(1), 77, 1);
            Assert.IsFalse(NetsightVaults.FirstLightCams(lib)); Assert.AreEqual(NetsightVaults.CameraLegendWords, NetsightVaults.CameraWords(lib));
        }

        // ---- Dz33's beats

        [Test] public void FlScout_IsSaidOncePerRaid_AndTheHuntItselfIsSilent()
        {
            var r = Train(); Run(r, 0.2f); r.SkipTutorial();
            var ev = Run(r, 0.1f);
            var p = new CommsPicker { Raid = r, LocalIdx = 0 };
            int scout = 0, other = 0;
            foreach (var e in ev) { var b = p.Note(e); if (b == CommsBeat.FlScout) scout++; else if (b != CommsBeat.None) other++; }
            Assert.AreEqual(1, scout, "SCOUT opens Netsight");
            ev = Run(r, 0.5f);   // a second SCOUT event in the same raid (a rejoin) says nothing more
            foreach (var e in ev) if (p.Note(e) == CommsBeat.FlScout) scout++;
            Assert.AreEqual(1, scout, "never twice");
            Assert.AreEqual(CommsBeat.None, p.Note(new HlEvent { Type = HlEv.FlPhase, A = (int)FlPhase.Scout, B = 0 }));
            Assert.AreEqual(CommsBeat.None, p.Note(new HlEvent { Type = HlEv.FlPhase, A = (int)FlPhase.Hunt, B = (int)FlPhase.Scout }), "the hunt says nothing");
            Assert.AreEqual(CommsBeat.None, p.Note(new HlEvent { Type = HlEv.FlPhase, A = (int)FlPhase.Waves, B = (int)FlPhase.Hunt }));
        }

        [Test] public void FlCams_IsSaidOnce_OnTheFirstNetsightLook_WithKr0sWords()
        {
            var r = Train(); Run(r, 0.2f); r.SkipTutorial(); Run(r, 0.1f);
            var m = r.Mechs[0]; var net = PilotInput.Make(0, 0, m.X + 40, m.Y + 4, m.Z, 0).WithVision(true);
            var ev = Run(r, 0.2f, net);
            var p = new CommsPicker { Raid = r, LocalIdx = 0 };
            int n = 0; foreach (var e in ev) if (p.Note(e) == CommsBeat.FlCams) n++;
            Assert.AreEqual(1, n); foreach (var e in ev) if (p.Note(e) == CommsBeat.FlCams) n++;
            Assert.AreEqual(1, n, "never twice");
            var k = KrewLines.Load();
            Assert.AreEqual(KrewSpeaker.Dz33, k.Speaker(CommsBeat.FlCams)); Assert.AreEqual(1, k.VariantCount(CommsBeat.FlCams));
            Assert.AreEqual("Use Trace to find the cameras!", k.Variant(CommsBeat.FlCams, 0));
            ev = Run(r, 0.05f, net.WithSlot(HlTune.PingSlot, m.X, m.Y, m.Z));
            int bw = 0; foreach (var e in ev) if (p.Note(e) == CommsBeat.FlBandwidth) bw++;
            Assert.AreEqual(1, bw, "the Trace: the Bandwidth warning");
            Assert.AreEqual("Don't hog the bandwidth. Netsight isn't free!", k.Variant(CommsBeat.FlBandwidth, 0));
        }

        [Test] public void FlHuntCleared_IsSaidOnce()
        {
            var r = Hunt(); Run(r, 0.1f);
            var p = new CommsPicker { Raid = r, LocalIdx = 0 };
            var e = new HlEvent { Type = HlEv.FlHuntCleared, A = 6, B = 4 };
            Assert.AreEqual(CommsBeat.FlHuntCleared, p.Note(e));
            Assert.AreEqual(CommsBeat.None, p.Note(e), "once a raid");
        }

        [Test] public void TheCameraBeats_AreQuietInFirstLight_ButNotInAPlainLiberation()
        {
            var fl = Hunt(); Run(fl, 0.1f);
            var lib = new Raid(RaidSpec.Liberation(1), 77, 1);
            foreach (var b in new[] { CommsBeat.LibCamFirst, CommsBeat.LibCamNext, CommsBeat.LibCamsBlind, CommsBeat.LibCamsNudge, CommsBeat.TutDone })
                Assert.IsTrue(CommsCard.Quiet(b, fl), b + " is silent in First Light: the strip carries the counts");
            Assert.IsFalse(CommsCard.Quiet(CommsBeat.LibCamsBlind, lib));
            Assert.IsFalse(CommsCard.Quiet(CommsBeat.FlScout, fl)); Assert.IsFalse(CommsCard.Quiet(CommsBeat.FlHuntCleared, fl));
        }

        [Test] public void TheTwoBeats_HaveDz33Words_NoKeyNames_AndAreShort()
        {
            var k = KrewLines.Load();
            foreach (var b in new[] { CommsBeat.FlScout, CommsBeat.FlHuntCleared })
            {
                Assert.IsTrue(k.Has(b), b + " has words in the lines file"); Assert.AreEqual(KrewSpeaker.Dz33, k.Speaker(b));
                for (int i = 0; i < k.VariantCount(b); i++)
                {
                    var t = k.Variant(b, i);
                    Assert.LessOrEqual(t.Length, 90, t); foreach (var key in new[] { "TAB", "Tab", "press ", "key" }) StringAssert.DoesNotContain(key, t);
                }
            }
            StringAssert.Contains("garage", k.Variant(CommsBeat.FlHuntCleared, 0));
            StringAssert.Contains("Netsight", k.Variant(CommsBeat.FlScout, 0));
        }

        // ---- the names, the icon and the texts

        [Test] public void TheCityMap_NamesTheFirstLightStep_AndGivesItsOwnIconAndText()
        {
            Assert.AreEqual("FIRST LIGHT", CityMapScreen.KindWord(StepKind.FirstLight)); Assert.AreEqual("FIRST LIGHT", CityMapScreen.StepTitle(StepKind.FirstLight));
            Assert.AreEqual("FIRST LIGHT", StepIcons.Caption(StepKind.FirstLight)); Assert.AreEqual("LIBERATE", StepIcons.Caption(StepKind.Liberation));
            Assert.AreEqual("LIBERATION", CityMapScreen.KindWord(StepKind.Liberation));
            var w = CityMapScreen.WaitsLine(StepKind.FirstLight, OpBoss.Juggernaut);
            StringAssert.Contains("Netsight", w); StringAssert.DoesNotContain("five", w.ToLowerInvariant());
            Assert.AreNotEqual(CityMapScreen.WaitsLine(StepKind.Liberation, OpBoss.Juggernaut), w);
            StringAssert.Contains("three waves", CityMapScreen.JobLine(StepKind.FirstLight, OpBoss.Juggernaut));
            Assert.AreEqual("BREAK THE CAMERAS · THEN HOLD THE ZONE", StepHolo.CaptionFor(StepKind.FirstLight));
            Assert.IsNotNull(HoloLoops.For(StepKind.FirstLight));
        }

        [Test] public void TheFirstLightIcon_IsACameraGlyph_NotTheLiberationRing()
        {
            var a = StepIcons.Of(StepKind.FirstLight); var b = StepIcons.Of(StepKind.Liberation);
            Assert.IsNotNull(a); Assert.AreNotSame(a, b);
            var pa = a.texture.GetPixels32(); var pb = b.texture.GetPixels32(); int diff = 0;
            for (int i = 0; i < pa.Length; i++) if (Mathf.Abs(pa[i].a - pb[i].a) > 40) diff++;
            Assert.Greater(diff, 100, "the glyphs differ in many pixels");
        }

        [Test] public void TheSplashAndThePauseScreen_NameTheMissionFirstLight()
        {
            var s = new OpStamp { OpId = Ops.FirstLight, Step = 0, Kind = StepKind.FirstLight, Alert = 1 };
            Assert.AreEqual("OP 1 · FIRST LIGHT", DropSplash.OpLine(s));
            Assert.AreEqual("First Light", SplashWords.MissionName(s));
            Assert.AreEqual("DROP IN · FIRST LIGHT", SplashWords.DropButton(s));
            Assert.AreEqual(StepKind.FirstLight, PauseScreen.KindOf(Hunt()));
            Assert.AreEqual(StepKind.Liberation, PauseScreen.KindOf(new Raid(RaidSpec.Liberation(1), 77, 1)));
        }

        [Test] public void DaosBriefing_ForFirstLight_HasItsOwnLines_ThatSayThreeWaves()
        {
            var m = new CityMapState { Phase = MapPhase.District, District = Ops.FirstLight, Viewed = 0, Progress = new Campaign(CampaignSave.NewCampaign(7)).Progress };
            CollectionAssert.AreEqual(new[] { "firstlight" }, DaoBriefing.KeysFor(m));
            var lines = DaoMapLines.Load();
            Assert.IsNotNull(lines.Get("firstlight"));
            var all = string.Join(" ", lines.Get("firstlight")).ToLowerInvariant();
            StringAssert.Contains("three waves", all); StringAssert.DoesNotContain("five", all);
        }
    }
}
