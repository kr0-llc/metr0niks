using System.Collections.Generic;
using Hardlight.Runtime.CityMap;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Hardlight.Tests
{
    // The step card's per-mission hologram loops (GDD-D230 (4), plan slice C; juicer 2026-11-30). View rules only, one rule per test.
    public class HardlightStepHoloTests
    {
        static readonly StepKind[] Looped = { StepKind.Uplink, StepKind.Liberation, StepKind.FirstLight, StepKind.Strike, StepKind.Convoy, StepKind.Unknown };
        const float Dt = 0.04f;

        static IEnumerable<StepKind> RoutedKinds()
        {
            var seen = new HashSet<StepKind>();
            foreach (var op in Ops.All) foreach (var k in op.Route) if (seen.Add(k)) yield return k;
        }

        static void WithHolo(System.Action<StepHolo> body)
        {
            var go = new GameObject("t", typeof(RectTransform));
            try { body(StepHolo.Build(go.transform, Vector2.zero)); }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void EveryKindOnARoute_HasItsOwnLoop_ExceptHold()
        {
            var types = new HashSet<System.Type>();
            foreach (var k in RoutedKinds())
            {
                var l = HoloLoops.For(k);
                if (k == StepKind.Hold) { Assert.IsNull(l, "Hold keeps the generic scan"); continue; }
                Assert.IsNotNull(l, k + " has no loop");
                Assert.AreEqual(k, l.Kind);
                Assert.IsTrue(types.Add(l.GetType()), k + " shares a loop");
            }
        }

        [Test]
        public void EachMissionAndTheStop_MapToTheirLoop()
        {
            Assert.IsInstanceOf<UplinkLoop>(HoloLoops.For(StepKind.Uplink));
            Assert.IsInstanceOf<LiberationLoop>(HoloLoops.For(StepKind.Liberation));
            Assert.IsInstanceOf<FirstLightLoop>(HoloLoops.For(StepKind.FirstLight));
            Assert.AreEqual(StepKind.FirstLight, HoloLoops.For(StepKind.FirstLight).Kind);
            Assert.IsNotInstanceOf<LiberationLoop>(HoloLoops.For(StepKind.FirstLight));
            Assert.IsInstanceOf<SabotageLoop>(HoloLoops.For(StepKind.Strike));
            Assert.IsInstanceOf<ConvoyLoop>(HoloLoops.For(StepKind.Convoy));
            Assert.IsInstanceOf<UnknownLoop>(HoloLoops.For(StepKind.Unknown));
        }

        [Test]
        public void TheUplinkLoop_NeverSaysWave()
        {
            Assert.That(StepHolo.CaptionFor(StepKind.Uplink).ToUpperInvariant(), Does.Not.Contain("WAVE"));
            var l = HoloLoops.For(StepKind.Uplink);
            for (float t = 0f; t < l.Length; t += Dt) Assert.That(l.BeatAt(t).ToUpperInvariant(), Does.Not.Contain("WAVE"), "at " + t);
        }

        [Test]
        public void TheUplinkLoop_SplicesThreeRelays_WithAResponseEach_BeforeTheHack()
        {
            var seen = new List<string>();
            var l = HoloLoops.For(StepKind.Uplink);
            for (float t = 0f; t < l.Length; t += Dt) { var b = l.BeatAt(t); if (seen.Count == 0 || seen[seen.Count - 1] != b) seen.Add(b); }
            CollectionAssert.IsSubsetOf(new[] { "RELAY 1 OF 3", "RELAY 2 OF 3", "RELAY 3 OF 3", UplinkLoop.Hacked, UplinkLoop.Taken }, seen);
            Assert.AreEqual(3, seen.FindAll(b => b == UplinkLoop.Response).Count, "one response a splice");
            Assert.Less(seen.IndexOf("RELAY 3 OF 3"), seen.IndexOf(UplinkLoop.Hacked));
            foreach (var s in UplinkLoop.StreamAt) Assert.Less(s, UplinkLoop.HackAt, "the stream stops at the hack");
        }

        [Test]
        public void TheLiberationLoop_CountsFiveWaves_ThenLiberated()
        {
            var l = HoloLoops.For(StepKind.Liberation);
            for (int w = 1; w <= 5; w++)
            {
                bool found = false;
                for (float t = 0f; t < l.Length; t += Dt) if (l.BeatAt(t).StartsWith("WAVE " + w + "/5")) found = true;
                Assert.IsTrue(found, "wave " + w);
            }
            Assert.AreEqual(LiberationLoop.Liberated, l.BeatAt(l.Length - 0.5f));
        }

        [Test]
        public void TheFirstLightLoop_BreaksFourCameras_ThenHoldsThreeWaves_ThenLiberated()
        {
            var l = HoloLoops.For(StepKind.FirstLight);
            Assert.AreEqual("BREAK THE CAMERAS · 0/4", l.BeatAt(0.1f));
            Assert.AreEqual("BREAK THE CAMERAS · 4/4", l.BeatAt(FirstLightLoop.BreakAt(3) + 0.01f));
            for (int i = 1; i < FirstLightLoop.Cameras; i++) Assert.Less(FirstLightLoop.BreakAt(i - 1), FirstLightLoop.BreakAt(i));
            Assert.Less(FirstLightLoop.BreakAt(FirstLightLoop.Cameras - 1), FirstLightLoop.ZoneOn, "the zone lights after the last camera");
            for (int w = 1; w <= 3; w++) Assert.AreEqual("HOLD THE ZONE · WAVE " + w + "/3", l.BeatAt(FirstLightLoop.WaveStart(w - 1) + 0.01f));
            Assert.AreEqual(FirstLightLoop.Liberated, l.BeatAt(l.Length - 0.5f));
            Assert.That(l.Length, Is.InRange(10f, 12f));
        }

        [Test]
        public void TheFirstLightLoop_ReducedEffects_ShowsThreeSegmentsAndFourCameras()
        {
            WithHolo(h =>
            {
                h.Show(StepKind.FirstLight);
                int segs = 0, cams = 0;
                foreach (var img in h.Loop.Parts) { if (img.name == "Segment") segs++; if (img.name == "Camera") cams++; }
                Assert.AreEqual(3, segs); Assert.AreEqual(FirstLightLoop.Cameras, cams); Assert.AreEqual(4, cams);
                h.Loop.Pose(h.Loop.Length - 0.5f, true);
                foreach (var img in h.Loop.Parts) if (img.name == "Ring") Assert.AreEqual(NetsightMesh.Pink, img.color, "the ring ends pink");
            });
        }

        [Test]
        public void TheSabotageLoop_PlantsThreeCharges_ThenGetClear()
        {
            var l = HoloLoops.For(StepKind.Strike);
            Assert.AreEqual("PLANT THE CHARGES · 0/3", l.BeatAt(0.1f));
            Assert.AreEqual("PLANT THE CHARGES · 2/3", l.BeatAt(SabotageLoop.PlantedAt(1) + 0.01f));
            Assert.AreEqual(SabotageLoop.GetClear, l.BeatAt(SabotageLoop.BlowAt));
            Assert.Greater(SabotageLoop.PlantBlows, SabotageLoop.BlowAt + 2 * SabotageLoop.BlowGap, "the plant goes after the last charge");
        }

        [Test]
        public void TheConvoyClock_StartsAtThree_GainsTwoMinutesACheckpoint_AndFreezesAtTheDock()
        {
            Assert.AreEqual(180f, ConvoyLoop.ClockAt(0f));
            float before = ConvoyLoop.ClockAt(ConvoyLoop.ClearAt[0] - 0.001f), after = ConvoyLoop.ClockAt(ConvoyLoop.ClearAt[0]);
            Assert.AreEqual(ConvoyLoop.Bonus, after - before, 0.2f);
            Assert.AreEqual(ConvoyLoop.ClockAt(ConvoyLoop.DockAt), ConvoyLoop.ClockAt(ConvoyLoop.DockAt + 1f));
            Assert.Greater(ConvoyLoop.ClockAt(ConvoyLoop.DockAt), 0f, "the diagram delivers in time");
            bool red = false; for (float t = 0f; t < ConvoyLoop.DockAt; t += Dt) if (ConvoyLoop.ClockAt(t) < 30f) red = true;
            Assert.IsTrue(red, "the clock dips under 0:30 once, so the red reads");
            Assert.AreEqual(ConvoyLoop.Delivered, HoloLoops.For(StepKind.Convoy).BeatAt(ConvoyLoop.DockAt + 0.1f));
        }

        [Test]
        public void TheStopCard_TurnsToEachOfTheThreeStops_AndBack()
        {
            Turned(0.2f, false); Turned(1.9f, true); Turned(2.95f, false);
            CollectionAssert.AreEqual(new[] { "CHAPEL", "NIGHT BAZAAR", "THE DEFECTOR" }, UnknownLoop.Stops);
            Assert.AreEqual(9f, HoloLoops.For(StepKind.Unknown).Length, 1e-4f, "one turn a stop");
        }
        static void Turned(float u, bool back) { UnknownLoop.Turn(u, out bool b); Assert.AreEqual(back, b, "at " + u); }

        [Test]
        public void EveryLoop_LastsAFewSeconds()
        {
            foreach (var k in Looped) { float len = HoloLoops.For(k).Length; Assert.That(len, Is.InRange(3f, 12f), k.ToString()); }
        }

        [Test]
        public void EveryLoop_KeepsItsPartsInsideTheHoloRect()
        {
            foreach (var k in Looped) foreach (bool reduced in new[] { false, true })
                WithHolo(h =>
                {
                    h.Show(k);
                    var box = new Rect(-StepHolo.Size * 0.5f, StepHolo.Size);
                    var corners = new Vector3[4];
                    for (float t = 0f; t < h.Loop.Length; t += Dt)
                    {
                        h.Loop.Pose(t, reduced);
                        foreach (var img in h.Loop.Parts)
                        {
                            if (!img.enabled || img.color.a < 0.05f) continue;
                            img.rectTransform.GetWorldCorners(corners);
                            foreach (var c in corners)
                            {
                                var p = (Vector2)h.Rect.InverseTransformPoint(c);
                                Assert.IsTrue(box.Contains(p), $"{k} {img.name} at {t:0.00}s leaves the holo: {p}");
                            }
                        }
                    }
                });
        }

        [Test]
        public void EveryLoop_ShowsAtMostFortyImages()
        {
            foreach (var k in Looped)
                WithHolo(h =>
                {
                    h.Show(k);
                    int n = 0; foreach (var img in h.GetComponentsInChildren<Image>(false)) n++;
                    Assert.LessOrEqual(n, 40, k.ToString());
                });
        }

        [Test]
        public void ReducedEffects_NoPartGrowsPastItsSize()
        {
            foreach (var k in Looped)
                WithHolo(h =>
                {
                    h.Show(k);
                    for (float t = 0f; t < h.Loop.Length; t += Dt)
                    {
                        h.Loop.Pose(t, true);
                        foreach (var img in h.Loop.Parts)
                            if (img.enabled) Assert.LessOrEqual(Mathf.Max(img.rectTransform.localScale.x, img.rectTransform.localScale.y), 1.0001f, $"{k} {img.name} at {t:0.00}s");
                    }
                });
        }

        [Test]
        public void NoPart_BlinksFasterThanThreeTimesASecond()
        {
            foreach (var k in Looped)
                WithHolo(h =>
                {
                    h.Show(k);
                    var last = new Dictionary<Image, bool>(); var flips = new Dictionary<Image, int>();
                    for (float t = 0f; t < h.Loop.Length; t += 0.01f)
                    {
                        h.Loop.Pose(t, false);
                        foreach (var img in h.Loop.Parts)
                        {
                            if (last.TryGetValue(img, out bool was) && was != img.enabled) flips[img] = (flips.TryGetValue(img, out int f) ? f : 0) + 1;
                            last[img] = img.enabled;
                        }
                    }
                    foreach (var kv in flips) Assert.LessOrEqual(kv.Value / 2f / h.Loop.Length, 3f, $"{k} {kv.Key.name} strobes");
                });
        }

        [Test]
        public void ShowingAKind_StartsItsLoopAndBeatLine_AndHoldShowsNoLoop()
        {
            WithHolo(h =>
            {
                h.Show(StepKind.Uplink);
                Assert.IsTrue(h.Loop.Root.gameObject.activeSelf);
                Assert.AreEqual(UplinkLoop.Splice, h.Beat);
                var up = h.Loop;
                h.Show(StepKind.Hold);
                Assert.IsNull(h.Loop);
                Assert.IsFalse(up.Root.gameObject.activeSelf, "the last loop hides");
                Assert.AreEqual("", h.Beat);
                h.Show(StepKind.Uplink);
                Assert.AreSame(up, h.Loop, "a loop is built once and kept");
            });
        }
    }
}
