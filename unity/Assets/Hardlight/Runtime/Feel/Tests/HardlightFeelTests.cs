using System;
using System.Collections.Generic;
using Hardlight.Runtime.Dressing;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // The feel layer's rules (juicer, M1): the event-to-cue map is proportional, effects are capped, reduced effects
    // soften, the dressing is view-only and seeded from the district. One rule per test.
    public class HardlightFeelTests
    {
        static HlEvent Heavy(Grade g) => new HlEvent { Type = HlEv.Heavy, G = g };

        [Test]
        public void DebrisOnTheLineFromTheLensToTheMech_IsDropped_AndDebrisAsideStays()
        {
            Vector3 cam = new Vector3(0, 8, -19), mech = new Vector3(0, 2, 0);
            Assert.IsTrue(HlBursts.InLensPath(Vector3.Lerp(cam, mech, 0.3f), 1f, cam, mech), "a shard in front of the lens");
            Assert.IsFalse(HlBursts.InLensPath(Vector3.Lerp(cam, mech, 0.5f) + Vector3.right * 6f, 1f, cam, mech), "debris off to the side stays");
            Assert.IsFalse(HlBursts.InLensPath(mech + (mech - cam).normalized * 5f, 1f, cam, mech), "debris beyond the mech stays");
            var go = new GameObject("lens test");
            try
            {
                var b = go.AddComponent<HlBursts>(); b.Init();
                b.Emit(Burst.Shards, Vector3.Lerp(cam, mech, 0.4f), 20, Vector3.zero, 0.1f);
                Assert.Greater(b.ClearLens(cam, mech), 0, "the cloud on the lens path goes");
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        [Test]
        public void PerfectHoldsLongerThanGood()
        {
            Assert.Greater(FeelCues.For(Heavy(Grade.Perfect)).HitStop, FeelCues.For(Heavy(Grade.Good)).HitStop);
        }

        [Test]
        public void MissHasNoHitStop()
        {
            Assert.AreEqual(0f, FeelCues.For(Heavy(Grade.Miss)).HitStop);
        }

        [Test]
        public void HitStopStaysUnderFiveFrames()
        {
            foreach (HlEv t in Enum.GetValues(typeof(HlEv)))
                foreach (Grade g in Enum.GetValues(typeof(Grade)))
                    Assert.LessOrEqual(FeelCues.For(new HlEvent { Type = t, G = g, V = 100 }).HitStop, 5f / 60f + 1e-4f, t + " " + g);
        }

        [Test]
        public void PerfectShakesHarderThanAMinigunShot()
        {
            Assert.Greater(FeelCues.For(Heavy(Grade.Perfect)).Trauma, 20f * FeelCues.For(new HlEvent { Type = HlEv.Shot, B = 2 }).Trauma);
        }

        [Test]
        public void EveryGradeHasItsOwnSound()
        {
            var s = new HashSet<Sfx> { FeelCues.For(Heavy(Grade.Perfect)).Sound, FeelCues.For(Heavy(Grade.Good)).Sound, FeelCues.For(Heavy(Grade.Miss)).Sound };
            Assert.AreEqual(3, s.Count);
        }

        [Test]
        public void ChunkEventsAllMakeASound()
        {
            foreach (var t in new[] { HlEv.ChunkDamaged, HlEv.ChunkStage, HlEv.ChunkBroken, HlEv.ChunkCreak, HlEv.ChunkFall, HlEv.ChunkLanded })
                Assert.AreNotEqual(Sfx.None, FeelCues.For(new HlEvent { Type = t }).Sound, t.ToString());
        }

        [Test]
        public void MinigunSoundIsRateLimited()
        {
            var gap = FeelCues.For(new HlEvent { Type = HlEv.Shot }).Gap;
            var gate = new RateGate();
            Assert.IsTrue(gate.Pass((int)Sfx.Minigun, 1f, gap));
            Assert.IsFalse(gate.Pass((int)Sfx.Minigun, 1f + gap * 0.5f, gap));
        }

        [Test]
        public void ShakeIsCapped()
        {
            var s = new ShakeBudget();
            for (int i = 0; i < 50; i++) s.Add(0.9f);
            Assert.LessOrEqual(Mathf.Abs(s.Offset(5f)), ShakeBudget.MaxOffset + 1e-5f);
            Assert.LessOrEqual(Mathf.Abs(s.Roll(-5f)), ShakeBudget.MaxRoll + 1e-5f);
        }

        [Test]
        public void ShakeDrainsToNothingInUnderASecond()
        {
            var s = new ShakeBudget(); s.Add(1f);
            for (int i = 0; i < 60; i++) s.Tick(1f / 60f);
            Assert.AreEqual(0f, s.Trauma, 1e-4f);
        }

        [Test]
        public void ReducedEffectsDropHitStopAndSoftenShake()
        {
            bool was = FeelSettings.Reduced;
            try
            {
                FeelSettings.Reduced = true;
                Assert.AreEqual(0f, FeelSettings.HitStop(0.08f));
                Assert.Less(FeelSettings.ShakeScale, 0.5f);
                Assert.IsFalse(FeelSettings.ImpactFrame);
            }
            finally { FeelSettings.Reduced = was; }
        }

        [Test]
        public void ImpactFrameNeverStrobes()
        {
            // one frame at most every 0.4 s, and shorter than the gap: under 3 flashes a second
            Assert.Less(HlFeelHud.ImpactTime, HlFeelHud.ImpactGap);
            Assert.Less(1f / HlFeelHud.ImpactGap, 3f);
        }

        [Test]
        public void FarEventsShakeLess()
        {
            Assert.Less(FeelCues.Falloff(100f), FeelCues.Falloff(10f) * 0.5f);
        }

        [Test]
        public void GovernmentColoursAreRed()
        {
            foreach (var c in new[] { HlPalette.GovRed, HlPalette.GovRedDeep, HlPalette.GovGlow })
                Assert.IsTrue(HlPalette.IsGovernmentRed(c), c.ToString());
        }

        static District district;
        static District D() => district ??= new District(HlTune.Seed, new List<HlEvent>());

        [Test]
        public void DressingIsTheSameForTheSameDistrictAndSeed()
        {
            var a = HlDressing.Place(D(), HlTune.Seed); var b = HlDressing.Place(D(), HlTune.Seed);
            Assert.Greater(a.Count, 100);
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++) Assert.AreEqual(a[i].Pos, b[i].Pos);
        }

        [Test]
        public void DressingDoesNotTouchTheSim()
        {
            var d = new District(HlTune.Seed, new List<HlEvent>());
            ulong before = d.Hash();
            HlDressing.Place(d, HlTune.Seed);
            Assert.AreEqual(before, d.Hash());
        }

        [Test]
        public void EveryDressingKindIsPlaced()
        {
            var kinds = new HashSet<HlDressing.Kind>();
            foreach (var it in HlDressing.Place(D(), HlTune.Seed)) kinds.Add(it.Kind);
            foreach (HlDressing.Kind k in Enum.GetValues(typeof(HlDressing.Kind))) Assert.IsTrue(kinds.Contains(k), k.ToString());
        }

        [Test]
        public void TheMechsFootTramplesACrateItReaches()
        {
            var crate = new HlDressing.Item { Kind = HlDressing.Kind.Crate, Pos = new Vector3(10, 1.65f, 10), Size = new Vector3(1.3f, 1.3f, 1.3f) };
            Assert.IsTrue(HlDressing.Tramples(new Vector3(12.5f, 1f, 10f), crate));
            Assert.IsFalse(HlDressing.Tramples(new Vector3(16f, 1f, 10f), crate));
            Assert.IsFalse(HlDressing.Tramples(new Vector3(10f, 14f, 10f), crate));   // the mech on the deck above
        }

        [Test]
        public void HitStopEasesOutWithinTwoFrames()
        {
            Assert.Greater(HlFeel.HoldEaseOut, 0f);
            Assert.LessOrEqual(HlFeel.HoldEaseOut, 2f / 60f + 1e-4f);
        }

        [Test]
        public void DroneTellHasARedChargeAndASound()
        {
            var c = FeelCues.For(new HlEvent { Type = HlEv.DroneTell, V = 0.45f });
            Assert.AreEqual(Burst.RedCharge, c.Burst);
            Assert.AreNotEqual(Sfx.None, c.Sound);
        }

        [Test]
        public void RepairPulsesAndSounds()
        {
            var c = FeelCues.For(new HlEvent { Type = HlEv.Repaired, V = 40 });
            Assert.Greater(c.Flash, 0f);
            Assert.AreNotEqual(Sfx.None, c.Sound);
        }

        [Test]
        public void SignsHangAboveTheMechsHeadroom()
        {
            var g = D().Grid;
            foreach (var it in HlDressing.Place(D(), HlTune.Seed))
            {
                if (it.Kind != HlDressing.Kind.BladeSign) continue;
                float bottom = it.Pos.y - it.Size.y * 0.5f;
                // the floor in front of the wall: the first standable cell below the sign
                int x = Mathf.FloorToInt(it.Pos.x), z = Mathf.FloorToInt(it.Pos.z), y = Mathf.FloorToInt(bottom);
                while (y > 0 && g.Get(x, y - 1, z) == 0) y--;
                Assert.GreaterOrEqual(bottom - y, HlDressing.Headroom, $"sign at {it.Pos}");
            }
        }

        // ---- M3 juice (Brownout cue, mark glow, Bandwidth tick, Netsight breath, menu sounds, report line)

        [Test]
        public void BrownoutCueLastsTheCirclesWholeTime()
        {
            float T = HlTune.BlackoutTime;
            for (float left = T - 0.05f; left > 0.02f; left -= 0.25f) Assert.Greater(PowerFx.BrownoutAlpha(left, T), 0f, "left " + left);
            Assert.AreEqual(0f, PowerFx.BrownoutAlpha(0f, T));
        }

        [Test]
        public void BrownoutCueFadesInFastAndOutSlowly()
        {
            float T = HlTune.BlackoutTime;
            Assert.AreEqual(1f, PowerFx.BrownoutAlpha(T - PowerFx.BrownoutFadeIn, T), 1e-4f);
            Assert.AreEqual(1f, PowerFx.BrownoutAlpha(T * 0.5f, T), 1e-4f);
            Assert.Less(PowerFx.BrownoutAlpha(1f, T), PowerFx.BrownoutAlpha(1.9f, T));
            Assert.Less(PowerFx.BrownoutAlpha(0.2f, T), 0.2f);
        }

        [Test]
        public void BrownoutTicksOnlyInTheLastThreeSeconds()
        {
            Assert.IsFalse(PowerFx.TickDue(6.1f, 5.9f));
            Assert.IsTrue(PowerFx.TickDue(3.05f, 2.95f));
            Assert.IsTrue(PowerFx.TickDue(1.02f, 0.98f));
            Assert.IsFalse(PowerFx.TickDue(2.5f, 2.4f));
        }

        [Test]
        public void BandwidthTicksOnGainOnly()
        {
            Assert.IsTrue(PowerFx.Gained(10f, 14f));
            Assert.IsFalse(PowerFx.Gained(14f, 14f));
            Assert.IsFalse(PowerFx.Gained(60f, 20f));     // a spend is not a gain
        }

        [Test]
        public void NetsightBreathSlowsAndMuffles()
        {
            Assert.AreEqual(1f, PowerFx.BreathPitch(0f), 1e-4f);
            Assert.Less(PowerFx.BreathPitch(1f), 0.9f);
            Assert.Greater(PowerFx.BreathPitch(1f), 0.7f);
            Assert.Greater(PowerFx.BreathCutoff(0f), 20000f);
            Assert.Less(PowerFx.BreathCutoff(1f), 1500f);
            Assert.Less(PowerFx.BreathCutoff(0.5f), PowerFx.BreathCutoff(0.2f));
        }

        [Test]
        public void NetsightBreathEasesInUnderHalfASecond()
        {
            float k = 0; int frames = 0;
            while (k < 1f && frames < 120) { k = PowerFx.Ease(k, 1f, 1f / 60f); frames++; }
            Assert.LessOrEqual(frames, 30);
            Assert.Greater(frames, 3);      // not a pop
        }

        [Test]
        public void NetsightHologramEasesIn()
        {
            Assert.Greater(Hardlight.Runtime.NetsightView.RevealTime, 0.05f);
            Assert.LessOrEqual(Hardlight.Runtime.NetsightView.RevealTime, Hardlight.Runtime.NetsightBlend.OpenTime);   // done by the time the camera is (kr0 2026-11-07: fast)
        }

        [Test]
        public void BothCastsHaveTheirOwnStingAndAMildNudge()
        {
            var b = FeelCues.For(new HlEvent { Type = HlEv.PowerCast, B = 1 });
            var m = FeelCues.For(new HlEvent { Type = HlEv.PowerCast, B = 2 });
            Assert.AreNotEqual(Sfx.None, b.Sound); Assert.AreNotEqual(Sfx.None, m.Sound);
            Assert.AreNotEqual(b.Sound, m.Sound);
            Assert.LessOrEqual(b.Trauma, 0.2f); Assert.LessOrEqual(b.HitStop, 0f);
        }

        [Test]
        public void ADeniedPowerBuzzsAndIsRateLimited()
        {
            var c = FeelCues.For(new HlEvent { Type = HlEv.PowerDenied });
            Assert.AreEqual(Sfx.PowerBuzz, c.Sound);
            Assert.Greater(c.Gap, 0f);
        }

        [Test]
        public void MarkGlowPulsesButNeverGoesDark()
        {
            for (float t = 0; t < 4f; t += 0.05f)
            {
                Assert.GreaterOrEqual(PowerFx.MarkPulse(t, false), 0.3f - 1e-4f);
                Assert.GreaterOrEqual(PowerFx.MarkPulse(t, true), 0.6f);
            }
        }

        [Test]
        public void EverySoundHasAClip()
        {
            var clips = HlSynth.BuildAll();
            foreach (Sfx s in Enum.GetValues(typeof(Sfx)))
                if (s != Sfx.None) { Assert.IsNotNull(clips[(int)s], s.ToString()); Assert.Greater(clips[(int)s].samples, 64, s.ToString()); }
        }

        [Test]
        public void SfxFitTheRateGate()
        {
            Assert.LessOrEqual(Enum.GetValues(typeof(Sfx)).Length, 128);   // RateGate has 128 slots
        }

        [Test]
        public void ReadyChipIsBoldAndGreyChipIsNot()
        {
            StringAssert.Contains("READY", Hardlight.Runtime.HlHud.ChipText(1, "BROWNOUT", 40f, true));
            StringAssert.Contains("<b>", Hardlight.Runtime.HlHud.ChipText(1, "BROWNOUT", 40f, true));
            StringAssert.DoesNotContain("READY", Hardlight.Runtime.HlHud.ChipText(1, "BROWNOUT", 40f, false));
        }

        [Test]
        public void TheAffordLineIsCappedSoItCannotRunUnderTheButton()
        {
            var many = new List<string> { "a", "b", "c", "d", "e", "f", "g" };
            var line = Hardlight.Runtime.Ui.ReportScreen.AffordLine(many);
            StringAssert.Contains("and 3 more", line);
            Assert.Less(line.Length, 70);
            Assert.AreEqual("", Hardlight.Runtime.Ui.ReportScreen.AffordLine(new List<string>()));
        }

        // ---- drop-pod markers (kr0, 2026-11-02): beacon, ring, edge arrow, expiry warning

        static Raid FinalWave(int enemiesAlive, int queued, int pods, bool liberation = false)
        {
            var r = liberation ? new Raid(RaidSpec.Liberation(1), HlTune.Seed, 1) : new Raid(HlTune.Seed, 1); r.Wave = RulesProfile.Default.Waves.Length; if (r.Responses) { r.Wave = 0; r.DevSetStage(RulesProfile.Default.Waves.Length); } r.Breather = 0; r.Queue.Clear();   // GDD-D228: an Uplink raid's boss stage
            r.Enemies.Clear(); r.Pods.Clear();
            for (int i = 0; i < enemiesAlive; i++) r.Enemies.Add(new Enemy { Id = i + 1, Alive = true });
            for (int i = 0; i < queued; i++) r.Queue.Add(0);
            for (int i = 0; i < pods; i++) r.Pods.Add(new Pod { Id = i + 1, Landed = true });
            return r;
        }

        [Test]
        public void PodWarningStartsAtTwoEnemiesLeft()
        {
            Assert.IsFalse(PodWatch.Warning(FinalWave(3, 0, 1)));
            Assert.IsTrue(PodWatch.Warning(FinalWave(2, 0, 1)));
            Assert.IsTrue(PodWatch.Warning(FinalWave(1, 0, 1)));
        }

        [Test]
        public void EnemiesStillQueuedCountAsLeft()
        {
            Assert.AreEqual(3, PodWatch.EnemiesLeft(FinalWave(1, 2, 1)));
            Assert.IsFalse(PodWatch.Warning(FinalWave(1, 2, 1)));
        }

        [Test]
        public void NoPodsOnTheFloorMeansNoWarningAndNoLine()
        {
            var r = FinalWave(1, 0, 0);
            Assert.IsFalse(PodWatch.Warning(r));
            Assert.AreEqual("", PodWatch.Line(r));
        }

        [Test]
        public void PodsOnlyExpireAtTheFinalWaveClear()
        {
            var r = FinalWave(1, 0, 1); r.DevSetStage(3);
            Assert.IsFalse(PodWatch.Expiring(r), "pods stay through the breather after waves 1 to 4");
            Assert.IsFalse(PodWatch.Warning(r));
            StringAssert.DoesNotContain("expire", PodWatch.Line(r));
        }

        [Test]
        public void TheStatusLineNamesTheCountAndTheEnemiesLeft()
        {
            var line = PodWatch.Line(FinalWave(3, 1, 2, true));
            StringAssert.Contains("PODS 2", line);
            StringAssert.Contains("expire at wave clear", line);
            StringAssert.Contains("4 enemies left", line);
            StringAssert.Contains("1 enemy left", PodWatch.Line(FinalWave(1, 0, 1, true)));
        }

        [Test]
        public void TheStatusLine_InTheUplinksBossPhase_HasNoEnemyCount()
        {
            var r = FinalWave(3, 1, 2);
            Assert.IsTrue(r.Responses, "an Uplink raid");
            var line = PodWatch.Line(r);
            StringAssert.Contains("PODS 2", line); StringAssert.Contains("expire when the Uplink charges", line);   // GDD-D228: no wave
            StringAssert.DoesNotContain("wave", line); StringAssert.DoesNotContain("left", line); StringAssert.DoesNotContain("enem", line);
        }

        [Test]
        public void TheLostLineCountsThePods()
        {
            Assert.AreEqual("2 pods lost", PodWatch.LostLine(2));
            Assert.AreEqual("1 pod lost", PodWatch.LostLine(1));
        }

        [Test]
        public void TheWarningFlashesFasterButNeverPastThreeHertz()
        {
            Assert.Greater(PodWatch.Rate(true, false), PodWatch.Rate(false, false));
            Assert.LessOrEqual(PodWatch.WarnRate, 3f, "no strobe");
        }

        [Test]
        public void ReducedEffectsKeepTheCalmRateAndHoldTheWarningSteady()
        {
            Assert.AreEqual(PodWatch.CalmRate, PodWatch.Rate(true, true));
            for (float p = 0; p < 1f; p += 0.05f) Assert.AreEqual(0.9f, PodWatch.Pulse(p, true, true), 1e-4f);
        }

        [Test]
        public void TheWarningPulseSwingsHarderThanTheCalmBreath()
        {
            float lo = 9, hi = -9, clo = 9, chi = -9;
            for (float p = 0; p < 1f; p += 0.01f)
            {
                float w = PodWatch.Pulse(p, true, false), c = PodWatch.Pulse(p, false, false);
                lo = Mathf.Min(lo, w); hi = Mathf.Max(hi, w); clo = Mathf.Min(clo, c); chi = Mathf.Max(chi, c);
            }
            Assert.Greater(hi - lo, (chi - clo) * 2f);
            Assert.LessOrEqual(hi, 1f + 1e-4f); Assert.GreaterOrEqual(lo, 0f);
        }

        [Test]
        public void TheBeaconWidensWithDistanceButIsCapped()
        {
            Assert.Greater(PodWatch.ColumnWidth(120f), PodWatch.ColumnWidth(10f));
            Assert.AreEqual(2f, PodWatch.ColumnWidth(5000f), "quiet beacons rec 4: capped at 2 m");
        }

        [Test]
        public void AnOffScreenPodGetsAnArrowOnTheEdgePointingAtIt()
        {
            Assert.IsTrue(PodWatch.EdgeArrow(new Vector3(2400, 540, 30), 1920, 1080, 70, out var pos, out float ang));
            Assert.AreEqual(1920 - 70, pos.x, 0.01f); Assert.AreEqual(540, pos.y, 0.01f); Assert.AreEqual(0f, ang, 0.01f);
        }

        [Test]
        public void APodNearTheEdgeButInViewGetsNoArrow()
        {
            // inside the arrow margin but inside the screen: the beacon is visible, so no arrow
            Assert.IsFalse(PodWatch.EdgeArrow(new Vector3(100, 540, 30), 1920, 1080, 190, out _, out _));
        }

        [Test]
        public void AnOnScreenPodGetsNoArrow()
        {
            Assert.IsFalse(PodWatch.EdgeArrow(new Vector3(900, 500, 30), 1920, 1080, 70, out _, out _));
        }

        [Test]
        public void ABehindThePodPointsTheWayToTurn()
        {
            // a pod behind the camera projects mirrored; the arrow must still sit on the edge, on the far side from the mirror image
            Assert.IsTrue(PodWatch.EdgeArrow(new Vector3(1500, 540, -10), 1920, 1080, 70, out var pos, out _));
            Assert.Less(pos.x, 960f);
            Assert.AreEqual(70f, pos.x, 0.01f);
        }

        [Test]
        public void EveryArrowStaysInsideTheMargin()
        {
            for (int i = 0; i < 360; i += 15)
            {
                var d = new Vector2(Mathf.Cos(i * Mathf.Deg2Rad), Mathf.Sin(i * Mathf.Deg2Rad)) * 5000f;
                PodWatch.EdgeArrow(new Vector3(960 + d.x, 540 + d.y, 10), 1920, 1080, 70, out var pos, out _);
                Assert.That(pos.x, Is.InRange(69.9f, 1850.1f)); Assert.That(pos.y, Is.InRange(69.9f, 1010.1f));
            }
        }

        [Test]
        public void ALostPodHasItsOwnSoundAndTheWarningTickIsDistinct()
        {
            var lost = FeelCues.For(new HlEvent { Type = HlEv.PodGone, A = 1 });
            Assert.AreEqual(Sfx.PodLost, lost.Sound);
            Assert.Greater(lost.Gap, 0f, "several pods lost together must not stack into noise");
            Assert.AreNotEqual(Sfx.PodWarn, Sfx.PodLost);
            Assert.AreNotEqual(Sfx.PodWarn, Sfx.PodTake);
        }

        [Test]
        public void PodTintsAreSailOutsColours()
        {
            // GDD-D270 (kr0 2026-12-07): SailOut's pod colours, green Field repair and orange Overclock
            var green = HlPodFx.Tint(PodType.Repair); var orange = HlPodFx.Tint(PodType.Overclock);
            Assert.Greater(green.g, green.r, "Field repair is green"); Assert.Greater(green.g, green.b);
            Assert.Greater(orange.r, orange.g, "Overclock is orange"); Assert.Greater(orange.g, orange.b);
        }

        [Test]
        public void ThePodHudShowsTheLineAndTheLostWordThenClearsIt()
        {
            var go = new GameObject("pod hud test");
            try
            {
                var hud = HlPodHud.Create(go.transform);
                hud.SetLine("PODS 2 - test", 1f, true);
                Assert.AreEqual("PODS 2 - test", hud.LineText);
                hud.SetLine("", 1f, false);
                Assert.AreEqual("", hud.LineText);
                hud.ShowLost("2 pods lost");
                Assert.IsTrue(hud.LostShown);
                hud.Tick(PodWatch.LostLineTime + 0.1f);
                Assert.IsFalse(hud.LostShown);
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        [Test]
        public void ThePodBeaconShaderLoads()
        {
            Assert.IsNotNull(HlPalette.PodBeacon);
            Assert.IsTrue(HlPalette.PodBeacon.isSupported);
            Assert.AreEqual(0, UnityEditor.ShaderUtil.GetShaderMessageCount(HlPalette.PodBeacon), "the shader compiles with no errors");
        }

        // ---- juice pass 2: Blackout read, air-dash flare, the city bed, extract and pod reads

        [Test]
        public void TheAirDashHasItsOwnHigherSoundAndAPlume()
        {
            var ground = FeelCues.For(new HlEvent { Type = HlEv.Dash, B = 0 }); var air = FeelCues.For(new HlEvent { Type = HlEv.Dash, B = 1 });
            Assert.AreNotEqual(ground.Sound, air.Sound); Assert.Greater(air.Pitch, ground.Pitch); Assert.AreEqual(Burst.Jet, air.Burst);
            Assert.Greater(air.Punch, ground.Punch, "a bigger lens kick");
            var clips = HlSynth.BuildAll();
            Assert.Greater(clips[(int)Sfx.AirDash].samples, 64);
        }

        [Test]
        public void TheFlareLivesAFewTenthsAndThinsOutAfterTheDash()
        {
            Assert.AreEqual(1f, DashFlare.Width(0f)); Assert.AreEqual(1f, DashFlare.Width(HlTune.DashTime));
            Assert.AreEqual(0f, DashFlare.Width(DashFlare.Life), 1e-4f);
            Assert.Greater(DashFlare.Width(HlTune.DashTime + 0.1f), DashFlare.Width(HlTune.DashTime + 0.25f));
            Assert.AreEqual(0f, DashFlare.TailCatchUp(HlTune.DashTime)); Assert.AreEqual(1f, DashFlare.TailCatchUp(DashFlare.Life), 1e-4f);
            Assert.Greater(DashFlare.Life, HlTune.DashTime); Assert.LessOrEqual(DashFlare.Life, 1f);
        }

        [Test]
        public void TheBlackoutVignetteGrowsTowardTheCircleAndIsContinuousAtTheEdge()
        {
            Assert.AreEqual(0f, BlackoutLook.Vignette(BlackoutLook.NearBand + 5f, 1f, false));
            float near = BlackoutLook.Vignette(BlackoutLook.NearBand * 0.5f, 1f, false), edgeOut = BlackoutLook.Vignette(0.001f, 1f, false), edgeIn = BlackoutLook.Vignette(-0.001f, 1f, false);
            Assert.Greater(near, 0f); Assert.Greater(edgeOut, near); Assert.AreEqual(edgeOut, edgeIn, 0.01f, "no jump at the edge");
            Assert.Greater(BlackoutLook.Vignette(-HlTune.BlackoutRadius * 0.5f, 1f, false), edgeIn, "deeper inside is darker");
            Assert.LessOrEqual(BlackoutLook.Vignette(-100f, 1f, false), BlackoutLook.MaxVignette + 1e-4f);
            Assert.Less(BlackoutLook.MaxVignette, 1f, "never opaque");
        }

        [Test]
        public void TheBlackoutVignetteFollowsTheCuesFadeAndSoftensWithReducedEffects()
        {
            Assert.AreEqual(0f, BlackoutLook.Vignette(-5f, 0f, false));
            Assert.Less(BlackoutLook.Vignette(-5f, 0.5f, false), BlackoutLook.Vignette(-5f, 1f, false));
            Assert.Less(BlackoutLook.Vignette(-5f, 1f, true), BlackoutLook.Vignette(-5f, 1f, false));
            Assert.GreaterOrEqual(BlackoutLook.ScribbleSize(0.1f), 1f);
            Assert.Greater(BlackoutLook.ScribbleSize(3f, 1.3f), BlackoutLook.ScribbleSize(3f));
        }

        [Test]
        public void TheCityBedDucksUnderCombatAndNetsightAndStaysQuiet()
        {
            Assert.AreEqual(1f, AmbientMix.Duck(0f, 0f));
            Assert.Less(AmbientMix.Duck(1f, 0f), 0.5f); Assert.Less(AmbientMix.Duck(0f, 1f), 0.5f);
            Assert.Less(AmbientMix.Duck(1f, 1f), AmbientMix.Duck(1f, 0f));
            Assert.Greater(AmbientMix.Duck(1f, 1f), 0f, "ducked, not cut");
            Assert.LessOrEqual(AmbientMix.CityVolume + AmbientMix.WindVolume, 0.2f);
            Assert.LessOrEqual(AmbientMix.PulseMax, 0.1f);
        }

        [Test]
        public void ThePulseRisesWithTheWaveAndFadesInNetsight()
        {
            Assert.AreEqual(0f, AmbientMix.PulseGain(AmbientMix.Intensity(0, 5), 0f));
            for (int w = 1; w < 6; w++) Assert.Greater(AmbientMix.Intensity(w + 1, 3), AmbientMix.Intensity(w, 3), "wave " + w);
            Assert.Less(AmbientMix.Intensity(3, 0), AmbientMix.Intensity(3, 4), "quieter with nothing alive");
            Assert.Greater(AmbientMix.PulseGain(0.8f, 0f), AmbientMix.PulseGain(0.2f, 0f));
            Assert.Less(AmbientMix.PulseGain(0.8f, 1f), AmbientMix.PulseGain(0.8f, 0f) * 0.25f);
            Assert.Greater(AmbientMix.PulsePitch(1f), AmbientMix.PulsePitch(0f));
            Assert.LessOrEqual(AmbientMix.Intensity(10, 9), 1f);
        }

        [Test]
        public void SirensComeEveryHalfMinuteOrSoAndTheEasingLingers()
        {
            Assert.AreEqual(AmbientMix.SirenGapMin, AmbientMix.SirenGap(0f)); Assert.AreEqual(AmbientMix.SirenGapMax, AmbientMix.SirenGap(1f));
            Assert.GreaterOrEqual(AmbientMix.SirenGapMin, 15f);
            float up = AmbientMix.Ease(0f, 1f, 0.1f, 0.4f, 3f), down = AmbientMix.Ease(1f, 0f, 0.1f, 0.4f, 3f);
            Assert.Greater(up, 1f - down, "rises faster than it falls");
        }

        [Test]
        public void TheBedClipsLoopWithoutAClickAndStayInRange()
        {
            foreach (HlSynth.Bed b in Enum.GetValues(typeof(HlSynth.Bed)))
            {
                var clip = HlSynth.BuildBed(b);
                try
                {
                    var d = new float[clip.samples]; clip.GetData(d, 0);
                    float peak = 0; bool bad = false; foreach (var v in d) { peak = Mathf.Max(peak, Mathf.Abs(v)); if (float.IsNaN(v)) bad = true; }
                    Assert.IsFalse(bad, b.ToString()); Assert.LessOrEqual(peak, 1f); Assert.Greater(peak, 0.3f, b + " is audible");
                    Assert.Less(Mathf.Abs(d[0] - d[d.Length - 1]), 0.25f, b + " seam");
                    Assert.GreaterOrEqual(clip.length, 1.9f);
                }
                finally { UnityEngine.Object.DestroyImmediate(clip); }
            }
        }

        [Test]
        public void ExtractAndAPodPickupLandWithASparkAndANudge()
        {
            var ex = FeelCues.For(new HlEvent { Type = HlEv.Extracted });
            Assert.Less(ex.Punch, 0f); Assert.Greater(ex.Trauma, 0f); Assert.AreEqual(Burst.Sparks, ex.Burst);
            var mine = FeelCues.For(new HlEvent { Type = HlEv.PodTaken, V = 0 }); var theirs = FeelCues.For(new HlEvent { Type = HlEv.PodTaken, V = -3 });
            Assert.AreEqual(Burst.Sparks, mine.Burst); Assert.AreEqual(Burst.None, theirs.Burst);
            Assert.Greater(mine.Pitch, theirs.Pitch);
        }

        sealed class FakeBank : IClipBank
        {
            public Sfx Only; public AudioClip Clip;
            public bool TryGet(Sfx sfx, out AudioClip clip) { clip = Clip; return sfx == Only; }
        }

        // A fresh player each time, so the voice pool has no history: the one voice that got a clip is the one that played.
        static AudioClip PlayedClip(Sfx sfx)
        {
            var go = new GameObject("audio");
            try
            {
                var a = go.AddComponent<HlAudio>(); a.Init();
                a.Play(sfx, 0.5f, 1f, null);
                foreach (var src in a.GetComponentsInChildren<AudioSource>()) if (src.name.StartsWith("voice ") && src.clip != null) return src.clip;
                return null;
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        [Test]
        public void ClipBankReplacesOnlyItsSfxAndClearingRestoresSynth()
        {
            var real = AudioClip.Create("real", 800, 1, 8000, false);
            try
            {
                HlAudio.SetClipBank(new FakeBank { Only = Sfx.Perfect, Clip = real });
                Assert.AreSame(real, PlayedClip(Sfx.Perfect));
                Assert.AreNotSame(real, PlayedClip(Sfx.Miss));
                HlAudio.SetClipBank(null);
                Assert.AreNotSame(real, PlayedClip(Sfx.Perfect));
            }
            finally { HlAudio.SetClipBank(null); UnityEngine.Object.DestroyImmediate(real); }
        }

        [Test]
        public void AmbienceDuckScalesTheBedVolume()
        {
            try
            {
                HlAmbience.AmbienceDuck = 1f; float full = AmbientMix.Bed(AmbientMix.CityVolume, 1f, 1f);
                HlAmbience.AmbienceDuck = 0.5f; float half = AmbientMix.Bed(AmbientMix.CityVolume, 1f, 1f);
                Assert.AreEqual(full * 0.5f, half, 1e-5f);
            }
            finally { HlAmbience.AmbienceDuck = 1f; }
        }

        // ---- quiet beacons (game-feel 2026-11-17, recs 2 and 4): one pointer per pod, short quiet columns

        [Test]
        public void PodPointer_IsAnArrowOffScreen_AndATagOnScreen_NeverBoth()
        {
            foreach (var w in new[] { new Vector2(1920, 1080), new Vector2(1280, 720) })
                for (float x = -400; x <= w.x + 400; x += 37)
                    for (float y = -300; y <= w.y + 300; y += 41)
                        foreach (float z in new[] { 30f, -10f })
                        {
                            var sp = new Vector3(x, y, z);
                            bool arrow = PodWatch.EdgeArrow(sp, w.x, w.y, 190 * w.y / 1080f, out _, out _);
                            Assert.AreNotEqual(arrow, PodWatch.OnScreen(sp, w.x, w.y), $"{sp} at {w}: exactly one pointer");
                        }
        }

        [Test]
        public void PodPointer_TwoWithin80px_MergeInto2Pods_WithTheNearerMetres()
        {
            var g = new int[2];
            Assert.AreEqual(1, PodWatch.Group(new List<Vector2> { new Vector2(500, 500), new Vector2(560, 520) }, 1080, g)); Assert.AreEqual(0, g[1]);
            Assert.AreEqual(2, PodWatch.Group(new List<Vector2> { new Vector2(500, 500), new Vector2(590, 500) }, 1080, g), "90 px apart: two");
            Assert.AreEqual(2, PodWatch.Group(new List<Vector2> { new Vector2(500, 500), new Vector2(560, 500) }, 720, g), "80 px scales with the height");
            Assert.AreEqual("2 PODS · 70 M", PodWatch.ArrowText(PodType.Repair, 2, 70.4f));
            Assert.AreEqual(HlPodFx.Tint(PodType.Overclock), PodWatch.GroupColour(false, PodType.Overclock), "same type: its colour");
            Assert.AreEqual(PodWatch.Paper, PodWatch.GroupColour(true, PodType.Repair), "mixed: paper white");
        }

        [Test]
        public void PodArrow_ReadsKindAndMetres()
        {
            Assert.AreEqual("REPAIR 70 M", PodWatch.ArrowText(PodType.Repair, 1, 70f));
            Assert.AreEqual("OVERCLOCK 12 M", PodWatch.ArrowText(PodType.Overclock, 1, 12.2f));
            Assert.AreEqual("REPAIR", PodWatch.ArrowText(PodType.Repair, 1, 1500f), "kind only past 999 m");
            Assert.AreEqual(300f, HlPodHud.LabelW, "the label box fits OVERCLOCK 999 M");
        }

        [Test]
        public void PodTag_Landed_SaysWhatItGives()   // GDD-D270, ported from SailOut
        {
            Assert.AreEqual("FIELD REPAIR +40%", PodWatch.Landed(PodType.Repair, 0.4f, 15f));
            Assert.IsTrue(float.IsInfinity(PodWatch.DropHeight(2f)), "hidden until the last 0.8 s of the marker");
            Assert.AreEqual(30f, PodWatch.DropHeight(0.8f), 1e-4f); Assert.AreEqual(0f, PodWatch.DropHeight(0f), 1e-4f);
            Assert.AreEqual("OVERCLOCK 15 S", PodWatch.Landed(PodType.Overclock, 0.4f, 15f));
            var c = FeelCues.For(new HlEvent { Type = HlEv.PodLanded });
            Assert.AreEqual(Burst.DustRing, c.Burst, "a landing kicks up a dust ring");
            Assert.Greater(c.Trauma, 0f);
        }

        [Test]
        public void PodColumn_Is24mTall_AndAtMost2mWide()
        {
            Assert.AreEqual(24f, PodWatch.BeaconHeight);
            Assert.AreEqual(2f, PodWatch.ColumnWidth(5000f)); Assert.AreEqual(0.9f, PodWatch.ColumnWidth(0f), 1e-5f);
        }

        [Test]
        public void PodColumn_FadesInPast22To28m_GhostAlwaysOn()
        {
            Assert.AreEqual(0f, PodWatch.NearFade(10f)); Assert.AreEqual(0f, PodWatch.NearFade(22f));
            Assert.AreEqual(0.5f, PodWatch.NearFade(25f), 1e-5f); Assert.AreEqual(1f, PodWatch.NearFade(28f)); Assert.AreEqual(1f, PodWatch.NearFade(200f));
        }
    }
}
