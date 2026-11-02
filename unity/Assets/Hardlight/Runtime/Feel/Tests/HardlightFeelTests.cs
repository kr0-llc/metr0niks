using System;
using System.Collections.Generic;
using Hardlight.Runtime.Dressing;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // The feel layer's rules (juicer, M1): the event-to-cue map is proportional, effects are capped, reduced effects
    // soften, the dressing is view-only and seeded from the district. One rule per test.
    public class HardlightFeelTests
    {
        static HlEvent Heavy(Grade g) => new HlEvent { Type = HlEv.Heavy, G = g };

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
            Assert.Greater(Hardlight.Runtime.NetsightView.RevealTime, 0.1f);
            Assert.LessOrEqual(Hardlight.Runtime.NetsightView.RevealTime, 0.3f);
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
        public void AMarkedPillarMakesASoundAndSparks()
        {
            var c = FeelCues.For(new HlEvent { Type = HlEv.ChunkMarked });
            Assert.AreNotEqual(Sfx.None, c.Sound);
            Assert.AreEqual(Burst.Sparks, c.Burst);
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
            Assert.LessOrEqual(Enum.GetValues(typeof(Sfx)).Length, 64);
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
    }
}
