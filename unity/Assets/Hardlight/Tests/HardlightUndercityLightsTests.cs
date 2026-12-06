using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Dressing;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Map look wave 3 (L1 masts, L2 zone keys): the light rhythm's placement and the plan UndercityGround takes from UndercityLights. View rules only. One rule per test.
    public class HardlightUndercityLightsTests
    {
        static District dist; static GdPlan plan;
        static District D() => dist ?? (dist = new District(HlTune.Seed, new List<HlEvent>()));
        static GdPlan P() => plan ?? (plan = UndercityGround.Plan(D()));

        [SetUp] public void On() => LookProfile.SetAll(true);
        [TearDown] public void Off() => LookProfile.SetAll(true);

        static Dictionary<(int line, int kerb), List<LightMast>> ByKerb()
        {
            var m = new Dictionary<(int, int), List<LightMast>>();
            foreach (var k in UndercityLightPlan.Masts(D()))
            {
                if (!m.TryGetValue((k.Line, k.Kerb), out var l)) m[(k.Line, k.Kerb)] = l = new List<LightMast>();
                l.Add(k);
            }
            return m;
        }

        [Test] public void Masts_AreDeterministicAndEveryServedStreetHasBothKerbs()
        {
            var a = UndercityLightPlan.Masts(D()); var b = UndercityLightPlan.Masts(new District(HlTune.Seed, new List<HlEvent>()));
            Assert.AreEqual(a.Count, b.Count); for (int i = 0; i < a.Count; i++) Assert.AreEqual(a[i].Pos, b[i].Pos);
            var by = ByKerb();
            for (int line = 0; line < 3; line++) for (int k = 0; k < 2; k++) Assert.IsTrue(by.ContainsKey((line, k)) && by[(line, k)].Count >= 3, $"{UndercityLightPlan.LineNames[line]} kerb {k} has a rhythm of masts");
        }

        [Test] public void Masts_StandThirtyMetresApartAlongEachKerb()
        {
            int near = 0, gaps = 0;
            foreach (var kv in ByKerb())
            {
                var l = kv.Value; bool z = kv.Key.line < 2; l.Sort((p, q) => (z ? p.Pos.z : p.Pos.x).CompareTo(z ? q.Pos.z : q.Pos.x));
                for (int i = 1; i < l.Count; i++)
                {
                    float gap = (z ? l[i].Pos.z - l[i - 1].Pos.z : l[i].Pos.x - l[i - 1].Pos.x);
                    Assert.GreaterOrEqual(gap, UndercityLightPlan.Spacing - 2f * UndercityLightPlan.Window - 1f, $"{kv.Key} masts never crowd (gap {gap:0.0})");
                    gaps++; if (gap <= UndercityLightPlan.Spacing + 2f * UndercityLightPlan.Window + 1f) near++;
                }
            }
            Assert.Greater(gaps, 30);
            Assert.GreaterOrEqual(near / (float)gaps, 0.75f, $"{near} of {gaps} gaps are one station (30 m, 3 m slack); the rest skip a mouth or a crossing");
        }

        [Test] public void Masts_FootOnTheFloorAndArmClearOfTheStreetOver11m()
        {
            var g = D().Grid; var lv = D().Level;
            Assert.GreaterOrEqual(UndercityLightPlan.HeadY - 2f, UndercityLightPlan.ArmLow, "the lamp head and the arm under it are over the 11 m headroom");
            foreach (var m in UndercityLightPlan.Masts(D()))
            {
                int x = Mathf.FloorToInt(m.Pos.x), y = Mathf.FloorToInt(m.Pos.y), z = Mathf.FloorToInt(m.Pos.z);
                Assert.AreNotEqual(0, g.Get(m.Cx, y - 1, m.Cz), $"foot at {m.Pos} on a floor");
                Assert.AreEqual(0, g.Get(m.Cx, y, m.Cz), $"foot at {m.Pos} in open air");
                int lx = Mathf.FloorToInt(m.Lamp.x), lz = Mathf.FloorToInt(m.Lamp.z);
                for (int k = 0; k <= (int)UndercityLightPlan.Height; k++) Assert.AreEqual(0, g.Get(lx, y + k, lz), $"the arm over {m.Lamp} has open sky to {UndercityLightPlan.Height} m");
                Assert.AreEqual(1f, m.Pos.y, "the ground floor, never a deck");
            }
        }

        [Test] public void Masts_PoleOnTheKerbAndTheArmOverTheStreetItServes()
        {
            var g = D().Grid; var lv = D().Level; int hc = ((lv.AvB + lv.PodX) / 2 - RaidGen.St / 2) & ~3, St = RaidGen.St;
            foreach (var m in UndercityLightPlan.Masts(D()))
            {
                Assert.AreNotEqual(0, g.Get(m.Cx, 0, m.Cz), $"the pole at {m.Pos} stands on floor");
                bool z = m.Line < 2; float lo = m.Line == 0 ? lv.AvA : m.Line == 1 ? hc : lv.StairSt, hi = m.Line == 0 ? lv.AvB : m.Line == 1 ? hc + St : lv.StairSt + St;
                float pole = z ? m.Cx + 0.5f : m.Cz + 0.5f, lamp = z ? m.Lamp.x : m.Lamp.z;
                Assert.That(Mathf.Min(pole - lo, hi - pole), Is.InRange(1f, UndercityLightPlan.KerbIn + 0.6f), $"pole {m.Pos} is on its street's kerb");
                Assert.That(lamp, Is.InRange(lo, hi), $"the lamp head of {m.Pos} hangs over the street it serves");
                Assert.Greater(Mathf.Min(lamp - lo, hi - lamp), 3f, "the arm reaches in from the kerb");
            }
        }

        [Test] public void Masts_NeverStandInTheExtractionRingOrAtTheInsertion()
        {
            var lv = D().Level; var ins = Billboards.InsertPoint(lv);
            foreach (var m in UndercityLightPlan.Masts(D()))
            {
                if (lv.Extract != null) { var e = new Vector2(m.Pos.x - lv.Extract[0], m.Pos.z - lv.Extract[2]); Assert.Greater(e.magnitude, lv.ExtractR, $"mast {m.Pos} outside the ring"); }
                var q = m.Pos - ins; q.y = 0; Assert.Greater(q.magnitude, 12f);
            }
        }

        [Test] public void StreetProps_TakesTheMastsFromThePlanNotFromChance()
        {
            var props = StreetProps.Place(D(), HlTune.Seed, HlDressing.Place(D(), HlTune.Seed));
            var plan = UndercityLightPlan.Masts(D()); int masts = 0;
            foreach (var p in props) if (p.Kind == StreetPropKind.Mast) { masts++; bool found = false; foreach (var m in plan) if ((m.Pos - p.Pos).sqrMagnitude < 0.01f) found = true; Assert.IsTrue(found, $"mast {p.Pos} is the plan's"); }
            Assert.Greater(masts, 6, "the cap of 6 is gone");
            Assert.GreaterOrEqual(masts, plan.Count - 4, "a prop in the way costs a station, not the rhythm");
        }

        [Test] public void Pools_OneSodiumPoolAndOneSourcePerMast()
        {
            var lp = P().Lights; Assert.IsNotNull(lp);
            Assert.AreEqual(UndercityLightPlan.Masts(D()).Count, lp.Masts);
            Assert.AreEqual(lp.Masts, lp.MastPools);
            int srcs = 0; foreach (var s in P().Sources) if (s.C.r > s.C.b * 2f && Mathf.Abs(s.C.g - s.C.r * 0.55f) < 0.05f) srcs++;
            Assert.GreaterOrEqual(srcs, lp.Masts, "each mast adds a sodium wet-street source through Plan.Sources");
            Assert.Less(P().Sources.Count + lp.Masts, HlNightPools.MaxPools, "the pool budget holds");
        }

        [Test] public void DeckStrips_OnlyUnderTheSlabWithHeadroom()
        {
            var lp = P().Lights; Assert.Greater(lp.DeckStrips, 20, "the deck has its cold white strips");
            var g = D().Grid; var lv = D().Level; int checkedN = 0;
            foreach (var kv in P().FixGlow) for (int i = 0; i + 3 < kv.Value.V.Count; i += 1)
            {
                if (kv.Value.N[i] != Vector3.down) continue;
                var v = kv.Value.V[i]; var c = kv.Value.C[i]; if (c.b <= c.r || c.r < 0.6f * c.b) continue;   // the cold white quads face down
                int x = Mathf.FloorToInt(v.x), z = Mathf.FloorToInt(Mathf.Min(v.z, g.D - 1)); if (x < lv.DeckX || x >= lv.DeckX + lv.DeckW) continue;
                int u = UndercityLights.Underside(g, x, z); if (u < 0) continue;
                Assert.AreEqual(u - 0.05f, v.y, 0.01f, $"strip vertex {v} hangs under the slab"); checkedN++;
            }
            Assert.Greater(checkedN, 20);
        }

        [Test] public void Floods_OnlyOnPodiumCellsAndOnlyTheStatesRedAndWhite()
        {
            var lp = P().Lights; Assert.Greater(lp.Floods, 4, "the podium has its floods");
            var g = D().Grid; var lv = D().Level; int slab = UndercityState.SlabRow(g, lv); int posts = 0;
            foreach (var kv in P().Pool) foreach (var c in kv.Value.C)
            {   // no pink and no cyan in any flood, strip or mast pool colour: the pool colours are red, white and sodium only
                if (c.r + c.g + c.b < 0.05f) continue; Color.RGBToHSV(new Color(c.r, c.g, c.b) / Mathf.Max(c.r, c.g, c.b), out float h, out float s, out _);
                bool cyan = s > 0.35f && h > 0.46f && h < 0.56f, pink = s > 0.3f && h > 0.8f && h < 0.96f;
                Assert.IsFalse(cyan || pink, $"pool colour {c} is neither cyan nor pink");
            }
            foreach (var s in P().Sources) { if (s.Foot.x < lv.PodX) continue; Assert.GreaterOrEqual(s.Foot.y, slab + 1f - 0.5f, "podium sources lie on the slab"); posts++; }
            Assert.Greater(posts, 4);
        }

        [Test] public void Palette_NoPinkOrCyanInTheFixtures()
        {
            foreach (var c in new[] { UndercityLights.Sodium, UndercityLights.Cold, UndercityLights.FloodRed, UndercityLights.FloodWhite })
            {
                Color.RGBToHSV(c, out float h, out float s, out _);
                Assert.IsFalse(s > 0.35f && ((h > 0.46f && h < 0.56f) || (h > 0.8f && h < 0.96f)), $"{c} is not cyan or pink");
            }
        }

        [Test] public void Mount_AddsNoRealTimeLight()
        {
            int before = Object.FindObjectsByType<Light>(FindObjectsInactive.Include).Length;
            var v = UndercityGroundView.Sync(D());
            try
            {
                Assert.IsNotNull(v, "the ground view mounted");
                Assert.AreEqual(before, Object.FindObjectsByType<Light>(FindObjectsInactive.Include).Length, "no new Light component after the mount");
                Assert.AreEqual(0, v.GetComponentsInChildren<Light>(true).Length);
            }
            finally { UndercityGroundView.Clear(); }
        }
    }
}
