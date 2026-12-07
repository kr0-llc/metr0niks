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
    // kr0 2026-11-18: Krew comms with portraits (each line said by Dz33, Dao or Spooky J, their portrait on the card's left, lines from
    // Resources/Text/krew-comms.json, else today's text) and no wave readout once the last wave is done. Views only; one rule per test.
    public class HardlightKrewCommsTests
    {
        // GDD-D265: these tests pin the charge and the Extract prompt; the quiet Uplink ending has its own class (HardlightUplinkEndTests).
        [SetUp] public void OldUplinkEnd() => Raid.QuietUplinkEnd = false;
        [TearDown] public void QuietUplinkEndBack() => Raid.QuietUplinkEnd = true;

        static HlEvent Ev(HlEv t, int a = 0, int b = 0, float v = 0f) => new HlEvent { Type = t, A = a, B = b, V = v };

        sealed class Hud : System.IDisposable
        {
            public readonly HlHud H; public readonly Camera Cam;
            public Hud() { H = HlHud.Create(); H.TipDt = 0.016f; Cam = new GameObject("krew cam").AddComponent<Camera>(); }
            public void Tick(Raid r, int frames = 1) { for (int i = 0; i < frames; i++) H.Tick(r, 0, Cam, Vector3.zero, false); }
            public void Dispose() { Object.DestroyImmediate(H.gameObject); Object.DestroyImmediate(Cam.gameObject); }
        }

        // ---- the lines

        [Test]
        public void TheLinesFile_Loads_EveryEventIsABeat_AndEverySpeakerHasAPortrait()
        {
            var t = Resources.Load<TextAsset>(KrewLines.ResourcePath);
            if (t == null) Assert.Inconclusive("Resources/Text/krew-comms.json is not in this checkout yet (the fallback test covers the game without it)");
            var k = KrewLines.Parse(t.text);
            Assert.IsTrue(k.FromFile, "the file's words are used");
            Assert.IsEmpty(k.Unknown, "every event in the file is a comms beat: " + string.Join(", ", k.Unknown));
            int beats = 0;
            foreach (CommsBeat b in System.Enum.GetValues(typeof(CommsBeat)))
            {
                if (!k.Has(b)) continue;
                beats++;
                var who = k.Speaker(b);
                Assert.AreNotEqual(KrewSpeaker.None, who, b + " has a Krew speaker");
                Assert.IsNotNull(Krew.Portrait(who), who + " has a portrait in Resources/" + Krew.PortraitFolder);
                for (int i = 0; i < k.VariantCount(b); i++)
                {
                    var s = k.Variant(b, i);
                    // lore/style.md caps a bark at 8 words; kr0 wrote three longer comms lines (Review Desk 2026-11-20) and the boss line (2026-12-02, 17 words), so the card allows up to 17
                    Assert.LessOrEqual(s.Split(' ').Length, 17, "a comms line is at most 17 words (8 for barks, kr0's own lines up to 17): " + s);
                }
            }
            Assert.GreaterOrEqual(beats, 5, "at least the five Uplink beats");
        }

        [Test]
        public void EveryKrewMember_HasASquarePortrait_SmallEnoughForResources()
        {
            foreach (var s in Krew.All)
            {
                var tex = Krew.Portrait(s);
                Assert.IsNotNull(tex, s.ToString());
                Assert.AreEqual(tex.width, tex.height, s + " is square");
                Assert.AreEqual(Krew.PortraitFile(s), tex.name);
            }
        }

        [Test]
        public void WithNoLinesFile_TheFallbackSaysTodaysText()
        {
            foreach (var k in new[] { KrewLines.Parse(null), KrewLines.Parse(""), KrewLines.Parse("{ not json") })
            {
                Assert.IsFalse(k.FromFile);
                Assert.AreEqual(CommsLines.GetToUplink, k.Line(CommsBeat.GetToUplink, 12345));
                Assert.AreEqual(CommsLines.ChargeDone, k.Line(CommsBeat.ChargeDone, 7));
                Assert.IsNull(k.Line(CommsBeat.Overheat, 7), "a side beat has no fallback words: it is not said");
            }
            var q = new CommsQueue(); var fb = KrewLines.Fallback(); q.Lines = b => fb.Line(b, 1);
            q.Push(CommsBeat.Overheat, false);
            Assert.AreEqual(CommsBeat.None, q.Current, "a beat with no words is never queued");
        }

        [Test]
        public void TheFallbackSpeaker_IsByRole()
        {
            var k = KrewLines.Fallback();
            Assert.AreEqual(KrewSpeaker.Dz33, k.Speaker(CommsBeat.GetToUplink), "Uplink hack");
            Assert.AreEqual(KrewSpeaker.Dz33, k.Speaker(CommsBeat.InReach));
            Assert.AreEqual(KrewSpeaker.Dz33, k.Speaker(CommsBeat.Activated));
            Assert.AreEqual(KrewSpeaker.Dao, k.Speaker(CommsBeat.Grown), "extract");
            Assert.AreEqual(KrewSpeaker.Dao, k.Speaker(CommsBeat.ChargeDone));
            Assert.AreEqual(KrewSpeaker.SpookyJ, CommsLines.SpeakerFor(CommsBeat.Overheat), "the frame");
            Assert.AreEqual(KrewSpeaker.Dz33, CommsLines.SpeakerFor(CommsBeat.NetsightReady), "Netsight");
        }

        [Test]
        public void TheFilesSpeaker_OverridesTheRole()
        {
            var k = KrewLines.Parse("{\"proposed\":true,\"lines\":[{\"event\":\"GetToUplink\",\"speaker\":\"dao-mandela\",\"variants\":[\"Go.\"],\"lore\":[\"char.dao-mandela\"]}]}");
            Assert.AreEqual(KrewSpeaker.Dao, k.Speaker(CommsBeat.GetToUplink));
            Assert.AreEqual("Go.", k.Line(CommsBeat.GetToUplink, 3));
            Assert.AreEqual(KrewSpeaker.Dz33, k.Speaker(CommsBeat.InReach), "a beat the file leaves out keeps the fallback");
            Assert.IsTrue(k.Proposed);
        }

        [Test]
        public void TheVariant_IsPickedBySeedAndBeat_TheSameOnEveryRun()
        {
            var json = "{\"lines\":[{\"event\":\"Grown\",\"speaker\":\"spooky-j\",\"variants\":[\"A.\",\"B.\",\"C.\"]}]}";
            var a = KrewLines.Parse(json); var b = KrewLines.Parse(json);
            var seen = new HashSet<string>();
            for (int seed = 0; seed < 200; seed++)
            {
                Assert.AreEqual(a.Line(CommsBeat.Grown, seed), b.Line(CommsBeat.Grown, seed));
                seen.Add(a.Line(CommsBeat.Grown, seed));
            }
            Assert.AreEqual(3, seen.Count, "every variant comes up across raids");
            Assert.AreEqual(KrewLines.Pick(42, CommsBeat.Grown, 3), KrewLines.Pick(42, CommsBeat.Grown, 3));
        }

        // ---- which beat a moment is

        [Test]
        public void TheSideBeats_ComeFromTheirEvents_OncePerRaid()
        {
            var p = new CommsPicker { LocalIdx = 0 }.FreshDevice();
            Assert.AreEqual(CommsBeat.None, p.Note(Ev(HlEv.Overheat, 1)), "the partner's overheat is not mine");
            Assert.AreEqual(CommsBeat.Overheat, p.Note(Ev(HlEv.Overheat, 0)));
            Assert.AreEqual(CommsBeat.None, p.Note(Ev(HlEv.Overheat, 0)), "once");
            Assert.AreEqual(CommsBeat.None, p.Note(Ev(HlEv.EnemySpawn, 5, (int)EnemyKind.Walker, 0f)), "a plain walker");
            Assert.AreEqual(CommsBeat.None, p.Note(Ev(HlEv.EnemySpawn, 6, (int)EnemyKind.Walker, 1f)), "kr0 2026-12-03: no Elite line");
            Assert.AreEqual(CommsBeat.CrateOpened, p.Note(Ev(HlEv.CratePicked)));
            Assert.AreEqual(CommsBeat.None, p.Note(Ev(HlEv.EnemySpawn, 9, (int)EnemyKind.Boss)), "no raid to look the boss up in: say nothing");
        }

        // kr0 reports fa251ad2 and 8adc17c1 (2026-12-07): Spooky J's tick and overheat lines are onboarding: the first time on the device,
        // then only now and then (about one raid in RareOdds, from the raid seed), never twice a raid
        [Test]
        public void SpookysTickAndOverheatLines_AreOnboarding_ThenRare()
        {
            var device = new HashSet<string>(); var raid = new Raid(5, 1, false);
            foreach (var b in new[] { CommsBeat.Overheat, CommsBeat.TicksInbound, CommsBeat.TickLatched })
            {
                HlEvent e = b == CommsBeat.Overheat ? Ev(HlEv.Overheat, 0) : b == CommsBeat.TicksInbound ? Ev(HlEv.EnemySpawn, 7, (int)EnemyKind.Tick) : Ev(HlEv.TickLatched, 3, 0);
                var first = new CommsPicker { LocalIdx = 0, SeenOnDevice = device.Contains, MarkOnDevice = id => device.Add(id) };
                Assert.AreEqual(b, first.Note(e), b + ": the first time on this device");
                Assert.AreEqual(CommsBeat.None, first.Note(e), b + ": once a raid");
                int said = 0, raids = 200;
                for (int seed = 0; seed < raids; seed++)
                {
                    raid.Seed = seed;
                    var p = new CommsPicker { LocalIdx = 0, Raid = raid, SeenOnDevice = device.Contains, MarkOnDevice = id => device.Add(id) };
                    var got = p.Note(e);
                    Assert.AreEqual(CommsPicker.Rare(seed, b) ? b : CommsBeat.None, got, b + " seed " + seed);
                    if (got != CommsBeat.None) said++;
                    Assert.AreEqual(CommsBeat.None, p.Note(e), b + ": never twice a raid");
                }
                Assert.Greater(said, raids / CommsPicker.RareOdds / 2, b + ": it still comes back now and then");
                Assert.Less(said, raids / 2, b + ": but not every raid");
            }
        }

        // kr0 report 315d3307 (2026-12-07): no transmission over the boss's name banner; Spooky J's boss hint about 20 s after the banner goes
        [Test]
        public void TheBossHint_Waits20sPastTheBanner()
        {
            Assert.AreEqual(BossBanner.Seconds + 20f, CommsCard.BossFocusDelay, 0.01f);
        }

        [Test]
        public void TheCard_IsHidden_AndItsLineWaits_WhileHushed()
        {
            using (var hud = WithLines(SideLines))
            {
                var r = new Raid(5, 1, false);
                var c = hud.H.Comms;
                c.Tick(r, r.Mechs[0], 0.016f, true);
                c.Queue.Push(CommsBeat.Overheat, true);
                c.Hush = true;
                for (int i = 0; i < 300; i++) Assert.IsFalse(c.Tick(r, r.Mechs[0], 0.016f, true), "nothing starts under the banner");
                Assert.IsFalse(c.Visible, "the card is hidden");
                Assert.AreEqual(CommsBeat.Overheat, c.Queue.Current, "its line waits, not dropped");
                c.Hush = false;
                for (int i = 0; i < 30; i++) c.Tick(r, r.Mechs[0], 0.016f, true);
                Assert.IsTrue(c.Visible, "it comes back once the banner is gone");
            }
        }

        // playtest 2026-11-21: Convoy and Sabotage had no Krew line; each now says its job once, in the Krew's words or the fallback
        [Test]
        public void TheConvoyAndSabotageBeats_ComeFromTheirEvents_OncePerRaid()
        {
            var p = new CommsPicker { LocalIdx = 0 };
            Assert.AreEqual(CommsBeat.ConvoyStart, p.Note(Ev(HlEv.ConvoyStart)));
            Assert.AreEqual(CommsBeat.None, p.Note(Ev(HlEv.ConvoyStart)), "once");
            Assert.AreEqual(CommsBeat.None, p.Note(Ev(HlEv.StopStart, 0, (int)Hardlight.Gen.StopKind.Capture)), "a plain stop says nothing");
            Assert.AreEqual(CommsBeat.ForkAhead, p.Note(Ev(HlEv.StopStart, 3, (int)Hardlight.Gen.StopKind.Fork)));
            Assert.AreEqual(CommsBeat.ConvoyDelivered, p.Note(Ev(HlEv.ConvoyDelivered)));
            Assert.AreEqual(CommsBeat.SabotageStart, p.Note(Ev(HlEv.StrikeStart)));
            Assert.AreEqual(CommsBeat.ChargeSet, p.Note(Ev(HlEv.ChargePlanted)));
            Assert.AreEqual(CommsBeat.None, p.Note(Ev(HlEv.ChargePlanted)), "only the first charge");
            Assert.AreEqual(CommsBeat.PickupLit, p.Note(Ev(HlEv.PickupLit)));
            foreach (var b in new[] { CommsBeat.ConvoyStart, CommsBeat.TruckStalled, CommsBeat.ForkAhead, CommsBeat.ConvoyDelivered, CommsBeat.SabotageStart, CommsBeat.ChargeSet, CommsBeat.PickupLit })
            {
                Assert.IsTrue(CommsQueue.Side(b), b + " is a side beat: it waits its turn, never drops an Uplink beat");
                Assert.IsNotNull(KrewLines.Load().Line(b, 4), b + " has words");
                Assert.AreNotEqual(KrewSpeaker.None, KrewLines.Load().Speaker(b), b + " has a speaker");
                Assert.LessOrEqual(CommsLines.For(b).Split(' ').Length, b == CommsBeat.ConvoyDelivered ? 16 : 8, "a fallback bark is at most 8 words (the convoy radio's revised Delivered sentence, kr0 2026-11-30: at most the card's 16): " + b);
            }
        }

        [Test]
        public void AStalledTruck_WithEveryPilotFar_IsSaidOnce()
        {
            var r = ConvoyFixtures.Make(); var m = r.Mechs[0];
            var p = new CommsPicker { LocalIdx = 0 };
            r.Truck.Arc = 0f; r.Truck.Rolling = false; r.Truck.Why = 0; m.X = r.Truck.X + 80f; m.Z = r.Truck.Z;
            Assert.AreEqual(CommsBeat.ConvoyStart, p.Watch(r, m), "the opening line is watched: the first-tick event comes before the card meets the raid");
            Assert.AreEqual(CommsBeat.None, p.Watch(r, m), "the truck has not rolled yet: the start line covers it");
            r.Truck.Arc = 40f; m.X = r.Truck.X + 5f;
            Assert.AreEqual(CommsBeat.None, p.Watch(r, m), "a pilot is with it");
            m.X = r.Truck.X + 80f; r.Truck.Why = 1;
            Assert.AreEqual(CommsBeat.None, p.Watch(r, m), "held by stop work, not by nobody");
            r.Truck.Why = 0;
            Assert.AreEqual(CommsBeat.TruckStalled, p.Watch(r, m));
            Assert.AreEqual(CommsBeat.None, p.Watch(r, m), "once");
        }

        [Test]
        public void TheBossLanding_IsTheOneBossLine_SpookyJ_OncePerRaid()
        {
            var r = BossStage.AtApproach(); var ev = new List<HlEvent>();
            BossStage.Activate(r, ev);
            for (int t = 0; t < 30 * BossStage.Hz && !ev.Exists(e => e.Type == HlEv.EnemyLanded && e.B == (int)EnemyKind.Boss); t++) { r.Step(BossStage.Frame(r)); ev.AddRange(r.Events); r.Events.Clear(); }
            Assume.That(BossStage.Boss(r) != null, "a boss landed");
            var p = new CommsPicker { Raid = r };
            int n = 0;
            foreach (var e in ev) if (p.Note(e) == CommsBeat.BossFocus) n++;
            Assert.AreEqual(1, n, "once");
            Assert.AreEqual(KrewSpeaker.SpookyJ, CommsLines.SpeakerFor(CommsBeat.BossFocus));
            var landed = ev.Find(e => e.Type == HlEv.EnemyLanded && e.B == (int)EnemyKind.Boss);
            Assert.AreEqual(CommsBeat.None, p.Note(landed), "never twice");
            var krew = KrewLines.Parse(Resources.Load<TextAsset>(KrewLines.ResourcePath).text);
            Assert.AreEqual("Focus the Juggernaut! Crack its weak point and the rest drop with it.", krew.Variant(CommsBeat.BossFocus, 0));   // kr0 2026-12-07 (GDD-D272): reworded, no "boss" in player text
            Assert.AreEqual(1, krew.VariantCount(CommsBeat.BossFocus), "the one line, no others");
            var said = krew.Variant(CommsBeat.BossFocus, 0);
            Assert.IsFalse(System.Text.RegularExpressions.Regex.IsMatch(said, @"(?i)\bboss\b"), "no boss word, any case: " + said);
            Assert.IsFalse(System.Text.RegularExpressions.Regex.IsMatch(said, @"\b(E|ENTER|TAB|RMB|LMB|SHIFT|SPACE)\b|HOLD E|▸"), "no key name: " + said);
        }

        [Test]
        public void TheBossLine_IsSilent_InFirstLight()
        {
            var r = new Raid(RaidSpec.Liberation(1), 77, 1);
            var p = new CommsPicker { Raid = r };
            var boss = r.SpawnAt(EnemyKind.Boss, false, r.Mechs[0].X + 30, r.Mechs[0].Z);
            boss.Boss = BossKind.Juggernaut;
            var e = new HlEvent { Type = HlEv.EnemyLanded, A = boss.Id, B = (int)EnemyKind.Boss };
            Assert.AreEqual(CommsBeat.None, p.Note(e), "a non-Uplink raid has no boss fight to warn of");
        }

        [Test]
        public void ThePausedCharge_AndTheFirstAffordablePower_AreWatched()
        {
            var r = BossStage.AtApproach(); var m = r.Mechs[0];
            var p = new CommsPicker().FreshDevice();
            Assert.AreEqual(CommsBeat.NetsightReady, p.Watch(r, m, canCast: true));
            Assert.AreEqual(CommsBeat.None, p.Watch(r, m, canCast: true), "once");
            r.Phase = ExtractPhase.Charge; r.Charge = 0.4f;
            r.DevTeleport(m, r.ExtractX + 400f, r.ExtractZ);
            Assume.That(ExtractHud.Paused(r), "nobody in the zone");
            Assert.AreEqual(CommsBeat.ZonePaused, p.Watch(r, m));
        }

        // ---- the card

        [Test]
        public void TheCard_ShowsThePortrait_WithTheSpeaker()
        {
            var r = BossStage.AtApproach();
            using (var hud = new Hud())
            {
                hud.Tick(r);
                hud.H.OnEvent(Ev(HlEv.ExtractOpen));
                hud.Tick(r, 90);
                var c = hud.H.Comms;
                Assert.IsTrue(c.Visible); Assert.AreEqual(CommsBeat.GetToUplink, c.Showing);
                var who = c.Lines.Speaker(CommsBeat.GetToUplink);
                Assert.AreEqual(Krew.Name(who), c.NameShown);
                Assert.IsNotNull(c.PortraitShown, "the portrait is on the card");
                Assert.AreEqual(Krew.PortraitFile(who), c.PortraitShown.name, "the speaker's own portrait");
                Assert.IsFalse(c.InitialsShown, "no placeholder when the crop is there");
                Assert.AreEqual(Krew.Colour(who), c.NameColour);
                var rt = c.Root; var slot = rt.Find("PortraitSlot") as RectTransform;
                Assert.IsNotNull(slot);
                Assert.AreEqual(slot.sizeDelta.x, slot.sizeDelta.y, "a square slot");
                Assert.Less(slot.anchoredPosition.x + slot.sizeDelta.x, CommsCard.TextX, "the portrait is left of the words");
            }
        }

        [Test]
        public void TheSpeakersName_IsCrewPinkOrCyan_NeverStateRed()
        {
            foreach (var s in Krew.All)
            {
                var c = Krew.Colour(s);
                Assert.IsTrue(c == Krew.Pink || c == Krew.Cyan, s.ToString());
                Assert.AreNotEqual(HlPalette.GovRed, c);
                Assert.AreNotEqual(HlPalette.GovRedDeep, c);
            }
            Assert.AreEqual("DZ33", Krew.Name(KrewSpeaker.Dz33)); Assert.AreEqual("DAO", Krew.Name(KrewSpeaker.Dao)); Assert.AreEqual("SPOOKY J", Krew.Name(KrewSpeaker.SpookyJ));
        }

        [Test]
        public void TheSlideIn_IsSmall_AndNoneUnderReducedEffects()
        {
            Assert.AreEqual(0f, CommsCard.Slide(0f, true));
            Assert.AreEqual(0f, CommsCard.Slide(1f, false));
            Assert.Greater(CommsCard.Slide(0f, false), 0f);
            Assert.LessOrEqual(CommsCard.Slide(0f, false), 40f, "a small slide");
        }

        [Test]
        public void TheCard_ClearsTheHudKeepOuts_At1920x1080()
        {
            var canvas = new Vector2(1920f, 1080f);
            var keep = new List<(string, Rect)>
            {
                ("vitals", HlHud.VitalsRect(canvas)),
                ("cast strip", HlHud.CastRect()),
                ("minimap radar", MinimapRadar.RectIn(canvas)),
                ("calls band", HlHud.BeatBandFor(canvas, -1f)),                                   // GDD-D272: no partner card, no top line, no Uplink strip
                ("scrap plate", HlHud.ScrapRect(canvas)),
                ("right column", HlHud.AlertRect(canvas)), ("objectives box", ObjectivesBox.RectIn(canvas, ObjectivesBox.MaxH)),
            };
            var bossBar = BossBarPlace.BarAt(BossBarPlace.TopY(canvas, true), canvas);   // QA U2: the card shrinks to BossScale while a boss is up
            var small = new Rect(CommsCard.At.x, canvas.y + CommsCard.At.y - CommsCard.Height * CommsCard.BossScale, CommsCard.Width * CommsCard.BossScale, CommsCard.Height * CommsCard.BossScale);
            Assert.IsFalse(small.Overlaps(bossBar), "the boss-up card clears the docked boss bar");
            for (int ef = 0; ef <= EffectChips.Capacity; ef++)
            {
                var card = new Rect(CommsCard.At.x - CommsCard.SlideIn, canvas.y + CommsCard.TopFor(ef) - CommsCard.Height, CommsCard.Width + CommsCard.SlideIn, CommsCard.Height);
                Assert.GreaterOrEqual(card.xMin, 0f, "on screen");
                foreach (var (n, k) in keep) Assert.IsFalse(card.Overlaps(k), $"{ef} effects: the comms card overlaps the {n}");
                for (int i = 0; i < ef; i++) Assert.IsFalse(card.Overlaps(EffectChips.RectOf(i)), $"{ef} effects: chip {i}");   // GDD-D272: the chips bottom left (bottom-left origin)
            }
            Assert.GreaterOrEqual(PodWatch.HudTopLeftH, -CommsCard.At.y + CommsCard.Height, "the pod arrows keep out of the taller card");
        }

        // ---- the wave readout after the last wave

        [Test]
        public void TheWaveReadout_IsGone_OnceTheLastWaveIsCleared()
        {
            var r = BossStage.AtApproach();   // wave 4 cleared in a real raid: the point is lit
            using (var hud = new Hud())
            {
                hud.Tick(r);
                { var w0 = hud.H.WaveText; Assert.IsTrue(w0 == null || !w0.StartsWith("WAVE"), "no WAVE 4/4 once the point is lit: " + w0); }
                StringAssert.DoesNotContain("WAVE", NetsightView.Title(r));
                for (int t = 0; t < 10 * BossStage.Hz; t++) { r.Step(BossStage.Frame(r)); r.Events.Clear(); if (t % 30 == 0) { hud.Tick(r); var w = hud.H.WaveText; Assert.IsTrue(w == null || !w.Contains("LEFT"), "approach: " + w); } }
                BossStage.Activate(r);
                for (int t = 0; t < 20 * BossStage.Hz; t++)
                {
                    r.Step(BossStage.Frame(r)); r.Events.Clear();
                    if (t % 30 != 0) continue;
                    hud.Tick(r);
                    var w = hud.H.WaveText;
                    Assert.IsTrue(w == null || (!w.Contains("LEFT") && !w.StartsWith("WAVE")), "the Uplink phase owns the top: " + w);
                    var title = NetsightView.Title(r);
                    Assert.IsFalse(title.Contains("LEFT"), title);
                }
            }
        }

        [Test]
        public void TheWaveReadout_SaysNothingOnTheLastWavesClearTick()
        {
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed, null, null, 1);   // GDD-D228: a raid that counts waves (an Uplink raid has none)
            r.Wave = 4; r.Phase = ExtractPhase.Waves; r.Queue.Clear();
            Assert.AreEqual("WAVE 4/4 · 2 LEFT", HudText.WaveLine(r, 2), "still counts while some are left");
            Assert.IsNull(HudText.WaveLine(r, 0), "no WAVE 4/4 · 0 LEFT");
            r.Wave = 3; Assert.AreEqual("WAVE 3/4 · 0 LEFT", HudText.WaveLine(r, 0), "an earlier wave's clear is unchanged");
        }

        // ---- the Krew card takes over the old toasts and tips (UI follow-ups, 2026-11-21): one message per moment, the toast the fallback

        const string SideLines = "{\"lines\":[{\"event\":\"Overheat\",\"speaker\":\"spooky-j\",\"variants\":[\"Heat lock. Ease off.\"]}," +
            "{\"event\":\"EliteInbound\",\"speaker\":\"dao\",\"variants\":[\"Elite walker. Strip it.\"]}," +
            "{\"event\":\"CrateOpened\",\"speaker\":\"dao\",\"variants\":[\"I will buy that.\"]}]}";

        static Hud WithLines(string json) { var h = new Hud(); h.H.Comms.Lines = KrewLines.Parse(json); h.H.Comms.Picker.FreshDevice(); return h; }

        [Test]
        public void WhenTheKrewSaysOverheat_TheOverheatToastStaysQuiet()
        {
            using (var hud = WithLines(SideLines))
            {
                hud.H.OnEvent(Ev(HlEv.Overheat, 0));
                Assert.AreEqual(CommsBeat.Overheat, hud.H.Comms.Queue.Current, "the card says it");
                Assert.AreNotEqual("Overheated: guns locked", hud.H.ToastText);
            }
        }

        [Test]
        public void WithNoKrewWordsForOverheat_TheOldToastIsTheFallback()
        {
            using (var hud = WithLines(null))
            {
                hud.H.OnEvent(Ev(HlEv.Overheat, 0));
                Assert.AreEqual("Overheated: guns locked", hud.H.ToastText);
            }
        }

        [Test]
        public void AnElite_GetsNoKrewLine()   // kr0 2026-12-03: Dao's Elite line is gone from every mission
        {
            using (var hud = WithLines(SideLines))
            {
                hud.H.OnEvent(Ev(HlEv.EnemySpawn, 6, (int)EnemyKind.Walker, 1f));
                Assert.AreNotEqual(CommsBeat.EliteInbound, hud.H.Comms.Queue.Current);
            }
        }

        [Test]
        public void WhenTheKrewSaysCrateOpened_TheCrateToastStaysQuiet()
        {
            using (var hud = WithLines(SideLines))
            {
                hud.H.OnEvent(Ev(HlEv.CratePicked, 0, 3)); hud.H.OnEvent(Ev(HlEv.CrateOpened, 0, 3));
                Assert.AreEqual(CommsBeat.CrateOpened, hud.H.Comms.Queue.Current);
                StringAssert.DoesNotContain("Salvage crate", hud.H.ToastText);
            }
        }

        [Test]
        public void ThePartnersCratePick_NeverQuietsMyOwnCrateToast()
        {
            var t = new CommsTakeover();
            t.Quiet(Ev(HlEv.CratePicked, 1, 3), CommsBeat.CrateOpened);
            Assert.IsTrue(t.Quiet(Ev(HlEv.CrateOpened, 1, 3), CommsBeat.None), "the partner's own opened event is the one the card said");
            Assert.IsFalse(t.Quiet(Ev(HlEv.CrateOpened, 0, 3), CommsBeat.None), "a later crate of mine toasts");
        }

        [Test]
        public void TheSideBeats_NameTheTipsTheyTakeOver()
        {
            Assert.AreEqual(TipId.Netsight, CommsTakeover.TipFor(CommsBeat.NetsightReady));
            Assert.AreEqual(TipId.Overheat, CommsTakeover.TipFor(CommsBeat.Overheat));
            Assert.AreEqual(TipId.Elite, CommsTakeover.TipFor(CommsBeat.EliteInbound));
            Assert.IsNull(CommsTakeover.TipFor(CommsBeat.GetToUplink), "the Uplink beats have no tip of their own");
        }
    }
}
