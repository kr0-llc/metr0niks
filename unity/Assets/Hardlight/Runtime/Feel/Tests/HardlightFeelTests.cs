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
    }
}
