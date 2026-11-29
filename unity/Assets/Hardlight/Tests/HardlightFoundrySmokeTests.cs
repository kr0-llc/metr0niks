using System.Collections.Generic;
using System.Linq;
using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using Hardlight.Runtime.Feel;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Tests
{
    // The Foundry's smoke and plumes (smoke slice, tech-artist 2026-11-23; FoundrySmoke, HlSmoke, Hardlight/Smoke): the sources stand on
    // the right heroes (vapour on the three cooling towers, smoke on the hero stack and the works chimney, fumes on the furnace), every
    // puff's whole path stays past the grid's edge (GDD-D163: nothing at a vent place, nothing over a grid cell), the switch (`look smoke`,
    // off under `look old`), the draw budget (one renderer, one material, two passes drawn, no caster), quality low (fewer puffs, no
    // fumes) and reduced effects (a slower clock, no boil). View only: nothing here touches the sim.
    public class HardlightFoundrySmokeTests
    {
        const int W = 600, D = 480;   // the Foundry Belt's grid (DistrictProfile FoundryBelt)
        /// Every puff keeps at least this far outside the grid's rect, radius included.
        const float PastEdge = 20f;

        [SetUp] public void On() { LookProfile.SetAll(true); FoundrySmoke.On = true; FoundryHeroes.On = true; }
        [TearDown] public void Off() { LookProfile.SetAll(true); FoundrySmoke.On = true; FoundryHeroes.On = true; }

        static HeroMesh Heroes() => FoundryHeroes.Build((ink, tone, x) => new Color32(128, 128, 128, 255), new Color32(255, 160, 40, 255), true, Vector2.zero, Vector2.zero);

        [Test]
        public void Sources_StandOnTheRightHeroes_AtTheirTops()
        {
            var src = FoundrySmoke.Sources(false);
            var want = new Dictionary<HeroPart, SmokeKind>
            {
                { HeroPart.Tower, SmokeKind.Vapour }, { HeroPart.PlantTowerA, SmokeKind.Vapour }, { HeroPart.PlantTowerB, SmokeKind.Vapour },
                { HeroPart.Stack, SmokeKind.Smoke }, { HeroPart.Chimney, SmokeKind.Smoke }, { HeroPart.Furnace, SmokeKind.Fume },
            };
            Assert.That(src.Count, Is.EqualTo(want.Count), "one source a hero, six heroes");
            CollectionAssert.AreEquivalent(want.Keys, src.Select(s => s.Hero), "each hero once");
            var hm = Heroes();
            foreach (var s in src)
            {
                Assert.That(s.Kind, Is.EqualTo(want[s.Hero]), s.Hero.ToString());
                Assert.That(Vector3.Distance(s.Mouth, FoundryHeroes.Top(s.Hero)), Is.LessThan(0.01f), $"{s.Hero}: the mouth is the hero's top");
                var b = hm.PartBounds[(int)s.Hero]; b.Expand(2f);
                Assert.That(b.Contains(s.Mouth), Is.True, $"{s.Hero}: mouth {s.Mouth} inside the hero's own bounds {b}");
                Assert.That(s.Mouth.y, Is.GreaterThan(hm.PartBounds[(int)s.Hero].max.y - (s.Hero == HeroPart.Furnace ? 12f + (FoundryHeroes.FlareStackH + FoundryHeroes.FlareH - 9f) * FoundryHeroes.WorksS : 3f)), $"{s.Hero}: at the top, not on a flank");
                Assert.That(s.MouthR, Is.GreaterThan(0f));
                Assert.That(s.Ember, Is.EqualTo(s.Hero == HeroPart.Chimney ? 1f : s.Hero == HeroPart.Furnace ? 0.5f : 0f), "the ember only over the works' fires");
            }
            // the vapour plume is as wide as its tower's lip; a stack's billows are wider than its mouth
            var tower = src.First(s => s.Hero == HeroPart.Tower);
            Assert.That(tower.MouthR, Is.EqualTo(FoundryHeroes.TowerLipD * 0.5f).Within(0.01f));
            Assert.That(FoundrySmoke.Look(SmokeKind.Smoke, 5f).Size1, Is.GreaterThan(FoundryHeroes.StackTopD), "stack smoke billows wider than the mouth");
        }

        [Test]
        public void EveryPuff_StaysPastTheGridEdge_OverItsWholeLife_AndInsideTheMeshBounds()
        {
            var m = new Mesh();
            try
            {
                foreach (bool low in new[] { false, true })
                {
                    FoundrySmoke.Fill(m, low);
                    var bounds = m.bounds;
                    var src = FoundrySmoke.Sources(low);
                    float closest = float.MaxValue; string at = "";
                    for (int si = 0; si < src.Count; si++)
                    {
                        var s = src[si]; int n = FoundrySmoke.PuffsOf(s.Kind, low);
                        for (int p = 0; p < n; p++)
                        {
                            FoundrySmoke.PuffOf(si, p, n, out _, out float seed);
                            Assert.That(seed, Is.InRange(0f, 1f));
                            for (int k = 0; k <= 64; k++)
                            {
                                float a = k / 64f;
                                var c = FoundrySmoke.CentreAt(s, seed, a); float r = FoundrySmoke.RadiusAt(s, a);
                                float ox = Mathf.Max(Mathf.Max(-c.x, c.x - W), 0f), oz = Mathf.Max(Mathf.Max(-c.z, c.z - D), 0f);
                                float out_ = Mathf.Sqrt(ox * ox + oz * oz) - r;
                                if (out_ < closest) { closest = out_; at = $"{s.Hero} puff {p} age {a:0.00} centre {c} r {r:0.0}"; }
                                var box = new Bounds(c, Vector3.one * (2f * r));
                                Assert.That(bounds.Contains(box.min) && bounds.Contains(box.max), Is.True, $"{s.Hero} puff {p} age {a}: inside the mesh bounds (the GPU moves it; Unity culls by them)");
                                Assert.That(c.y, Is.GreaterThanOrEqualTo(s.Mouth.y - 0.01f), "smoke never sinks under its mouth");
                            }
                        }
                    }
                    Debug.Log($"[smoke] low {low}: closest to the grid {closest:0.0} m ({at})");
                    Assert.That(closest, Is.GreaterThanOrEqualTo(PastEdge), $"low {low}: {at}");
                }
            }
            finally { Object.DestroyImmediate(m); }
        }

        [Test]
        public void Budget_OneQuadAPuff_UInt16_UnderTheCap_TwoDraws()
        {
            var m = new Mesh();
            try
            {
                int hi = FoundrySmoke.Fill(m, false);
                Assert.That(hi, Is.LessThanOrEqualTo(FoundrySmoke.MaxPuffs));
                Assert.That(m.subMeshCount, Is.EqualTo(1), "one submesh: one material");
                Assert.That(m.vertexCount, Is.EqualTo(hi * 4));
                Assert.That(m.GetTriangles(0).Length, Is.EqualTo(hi * 6), "two triangles a puff");
                Assert.That(m.indexFormat, Is.EqualTo(IndexFormat.UInt16));
                Assert.That(FoundrySmoke.Draws, Is.EqualTo(2), "forward and depth-normals; no caster");
                Assert.That(FoundrySmoke.Materials, Is.EqualTo(1), "the one new material the Foundry plans kept for smoke");
                int want = 0; foreach (var s in FoundrySmoke.Sources(false)) want += FoundrySmoke.PuffsOf(s.Kind, false);
                Assert.That(hi, Is.EqualTo(want));
                Debug.Log($"[smoke] {hi} puffs, {m.vertexCount} vertices, {hi * 2} triangles");
            }
            finally { Object.DestroyImmediate(m); }
        }

        [Test]
        public void QualityLow_HalvesThePuffs_AndDropsTheFumes_ButEveryStackAndTowerStillSmokes()
        {
            var m = new Mesh();
            try
            {
                int hi = FoundrySmoke.Fill(m, false), lo = FoundrySmoke.Fill(m, true);
                Assert.That(lo, Is.LessThanOrEqualTo(hi * 0.55f), "quality low: about half");
                var low = FoundrySmoke.Sources(true);
                Assert.That(low.Any(s => s.Kind == SmokeKind.Fume), Is.False, "no furnace fumes on low");
                foreach (var h in new[] { HeroPart.Tower, HeroPart.PlantTowerA, HeroPart.PlantTowerB, HeroPart.Stack, HeroPart.Chimney })
                    Assert.That(low.Any(s => s.Hero == h && FoundrySmoke.PuffsOf(s.Kind, true) > 0), Is.True, $"{h} still smokes on low");
            }
            finally { Object.DestroyImmediate(m); }
        }

        [Test]
        public void ReducedEffects_SlowTheClock_AndStopTheBoil()
        {
            var full = HlSmoke.Clock(false); var red = HlSmoke.Clock(true);
            Assert.That(full.x, Is.EqualTo(1f)); Assert.That(full.y, Is.EqualTo(1f));
            Assert.That(red.x, Is.EqualTo(FoundrySmoke.ReducedRate)); Assert.That(red.x, Is.GreaterThan(0f).And.LessThan(0.5f), "slower, still moving");
            Assert.That(red.y, Is.EqualTo(0f), "no edge boil");
        }

        [Test]
        public void TheSwitch_LookSmoke_OnByDefault_OffUnderLookOld_AndOnlyWithTheHeroesOnTheFoundry()
        {
            Assert.That(LookProfile.Smoke, Is.True, "on by default");
            CollectionAssert.DoesNotContain(LookProfile.Names, "smoke", "kept out of the pinned switch list, like heroes");
            StringAssert.Contains("smoke on", LookProfile.Describe());
            Assert.That(HlSmoke.Wanted(true, true), Is.True);
            Assert.That(HlSmoke.Wanted(false, true), Is.False, "the Foundry only");
            Assert.That(HlSmoke.Wanted(true, false), Is.False, "only while the heroes draw");
            LookProfile.Set("smoke", false); Assert.That(LookProfile.Smoke, Is.False); Assert.That(HlSmoke.Wanted(true, true), Is.False);
            StringAssert.Contains("smoke off", LookProfile.Describe());
            LookProfile.Set("smoke", true); Assert.That(LookProfile.Get("smoke"), Is.True);
            LookProfile.SetAll(false); Assert.That(LookProfile.Smoke, Is.False, "look old: off");
            LookProfile.SetAll(true); Assert.That(LookProfile.Smoke, Is.True, "look new: on");
            FoundrySmoke.On = false; Assert.That(HlSmoke.Wanted(true, true), Is.False, "the code switch");
        }

        [Test]
        public void Mounted_OneRenderer_TheOneNewMaterial_NoCaster_NoCollider_FollowsTheSwitchQualityAndReducedEffects()
        {
            var host = new GameObject("smoke host"); var root = new GameObject("foundry heroes");
            try
            {
                var smoke = host.AddComponent<HlSmoke>();
                int before = Resources.FindObjectsOfTypeAll<Material>().Length;
                smoke.Sync(true, root, false, false);
                Assert.That(smoke.Shown, Is.True);
                Assert.That(Resources.FindObjectsOfTypeAll<Material>().Length - before, Is.EqualTo(1), "one new material");
                var mr = smoke.Renderer;
                Assert.That(mr.transform.parent, Is.EqualTo(root.transform), "goes with the heroes");
                Assert.That(mr.sharedMaterials.Length, Is.EqualTo(1));
                Assert.That(mr.sharedMaterial.shader.name, Is.EqualTo("Hardlight/Smoke"));
                Assert.That(mr.shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off));
                Assert.That(root.GetComponentsInChildren<Collider>(true), Is.Empty, "no collider");
                Assert.That(root.GetComponentsInChildren<Renderer>(true).Length, Is.EqualTo(1), "one renderer");
                var mat = smoke.Material;
                Assert.That(mat.FindPass("ShadowCaster"), Is.EqualTo(-1), "no shadow caster pass");
                Assert.That(mat.FindPass("DepthNormals"), Is.GreaterThanOrEqualTo(0), "in the normals the ink line reads");
                Assert.That(mat.shader.keywordSpace.keywordCount, Is.LessThanOrEqualTo(HlShaderRefs.Find("Hardlight/InkLit").keywordSpace.keywordCount), "no keyword of its own");
                CollectionAssert.Contains(HlShaderRefs.Required, "Hardlight/Smoke");
                Assert.That(HlShaderRefs.Missing(), Is.Empty, "the shader is in the build's refs");
                int hi = smoke.Puffs;
                Assert.That(hi, Is.GreaterThan(0));
                Assert.That((Vector4)mat.GetVector("_SmokeClock"), Is.EqualTo(HlSmoke.Clock(false)));

                smoke.Sync(true, root, false, true);
                Assert.That((Vector4)mat.GetVector("_SmokeClock"), Is.EqualTo(HlSmoke.Clock(true)), "reduced effects: the slow clock, no rebuild");
                Assert.That(smoke.Puffs, Is.EqualTo(hi));

                smoke.Sync(true, root, true, false);
                Assert.That(smoke.Puffs, Is.LessThan(hi), "quality low: fewer puffs");
                Assert.That(Resources.FindObjectsOfTypeAll<Material>().Length - before, Is.EqualTo(1), "a rebuild makes no second material");

                LookProfile.Set("smoke", false); smoke.Sync(true, root, false, false);
                Assert.That(smoke.Shown, Is.False, "look smoke off");
                Assert.That(smoke.Mesh, Is.Null);
                LookProfile.Set("smoke", true); smoke.Sync(true, root, false, false);
                Assert.That(smoke.Shown, Is.True, "back on");

                smoke.Sync(false, root, false, false); Assert.That(smoke.Shown, Is.False, "not on another district");
                smoke.Sync(true, null, false, false); Assert.That(smoke.Shown, Is.False, "no heroes, no smoke");

                // the heroes remount (a new root): the smoke follows it
                smoke.Sync(true, root, false, false);
                Object.DestroyImmediate(root); root = new GameObject("foundry heroes 2");
                smoke.Sync(true, root, false, false);
                Assert.That(smoke.Shown, Is.True); Assert.That(smoke.Renderer.transform.parent, Is.EqualTo(root.transform));
            }
            finally { Object.DestroyImmediate(host); if (root != null) Object.DestroyImmediate(root); }
        }

        // ---------------------------------------------------------------- F4: `look smog` (bigger plumes, roof flues)

        static List<KitBuildingInfo> Roofs()
        {
            var l = new List<KitBuildingInfo>();
            for (int i = 0; i < 9; i++) l.Add(new KitBuildingInfo { Kind = KitBuilding.Hall, Rect = new Hardlight.Gen.Rect2(40 + i * 60, 100 + (i % 3) * 90, 90 + i * 60, 160 + (i % 3) * 90), Height = 22 + i % 3 * 4 });
            l.Add(new KitBuildingInfo { Kind = KitBuilding.ScaleHouse, Rect = new Hardlight.Gen.Rect2(300, 20, 316, 36), Height = 8 });
            l.Add(new KitBuildingInfo { Kind = KitBuilding.Shed, Rect = new Hardlight.Gen.Rect2(10, 10, 40, 40), Height = 12 });
            return l;
        }

        [Test]
        public void SmogOff_IsTodaysSizesAndSources()
        {
            var off = FoundrySmoke.Sources(false, false, Roofs());
            Assert.That(off.Count, Is.EqualTo(6), "no flues, no extra sources with smog off");
            Assert.That(off.All(s => !s.Smog && s.Kind != SmokeKind.Flue));
            var k = FoundrySmoke.Look(SmokeKind.Smoke, 5f, false);
            Assert.That(k.Size0, Is.EqualTo(6f)); Assert.That(k.Size1, Is.EqualTo(21f)); Assert.That(k.Rise, Is.EqualTo(55f)); Assert.That(k.Life, Is.EqualTo(11f));
            Assert.That(FoundrySmoke.PuffsOf(SmokeKind.Smoke, false, false), Is.EqualTo(FoundrySmoke.SmokePuffs));
            var m = new Mesh();
            try
            {
                int plain = FoundrySmoke.Fill(m, false), flat = FoundrySmoke.Fill(m, false, false, Roofs());
                Assert.That(flat, Is.EqualTo(plain), "smog off ignores the roofs: the same mesh as today");
                Assert.That(plain, Is.EqualTo(70));
            }
            finally { Object.DestroyImmediate(m); }
        }

        [Test]
        public void SmogOn_BiggerPlumes_RoofFlues20mUp_UnderMaxPuffs()
        {
            var k = FoundrySmoke.Look(SmokeKind.Smoke, 5f, true);
            Assert.That(k.Size0, Is.EqualTo(12f)); Assert.That(k.Size1, Is.EqualTo(45f)); Assert.That(k.Rise, Is.EqualTo(140f)); Assert.That(k.Life, Is.EqualTo(22f));
            Assert.That(FoundrySmoke.Look(SmokeKind.Vapour, 10f, true).Size1, Is.GreaterThan(FoundrySmoke.Look(SmokeKind.Vapour, 10f, false).Size1 * 1.8f), "vapour to match");
            foreach (bool low in new[] { false, true })
            {
                var src = FoundrySmoke.Sources(low, true, Roofs());
                var flues = src.Where(s => s.Kind == SmokeKind.Flue).ToList();
                Assert.That(flues.Count, Is.InRange(4, 6), "four to six roof flues");
                Assert.That(src.Count(s => s.Kind != SmokeKind.Flue), Is.EqualTo(low ? 5 : 6), "the heroes' sources stay");
                Assert.That(src.All(s => s.Smog));
                foreach (var f in flues)
                {
                    Assert.That(f.Mouth.y, Is.GreaterThanOrEqualTo(FoundrySmoke.FlueMouthMin), "mouth 20 m or more over the street");
                    Assert.That(f.Mouth.x, Is.InRange(0, W)); Assert.That(f.Mouth.z, Is.InRange(0, D));
                    int si = src.IndexOf(f); int n = FoundrySmoke.PuffsOf(f, low);
                    for (int p = 0; p < n; p++)
                    {
                        FoundrySmoke.PuffOf(si, p, n, out _, out float seed);
                        for (int a = 0; a <= 64; a++)
                        {
                            float aa = a / 64f; float bottom = FoundrySmoke.CentreAt(f, seed, aa).y - FoundrySmoke.RadiusAt(f, aa);
                            Assert.That(bottom, Is.GreaterThanOrEqualTo(FoundrySmoke.FlueBottomMin), $"flue puff {p} age {aa}: stays over a unit's sight line");
                        }
                    }
                }
                var m = new Mesh();
                try
                {
                    int n = FoundrySmoke.Fill(m, low, true, Roofs());
                    Assert.That(n, Is.LessThanOrEqualTo(FoundrySmoke.MaxPuffs));
                    Assert.That(m.vertexCount, Is.EqualTo(n * 4));
                    if (!low) Assert.That(n, Is.GreaterThan(70), "more puffs than today, one mesh");
                    Debug.Log($"[smoke] smog low {low}: {n} puffs");
                }
                finally { Object.DestroyImmediate(m); }
            }
            Assert.That(FoundrySmoke.Sources(false, true, null).Count(s => s.Kind == SmokeKind.Flue), Is.EqualTo(0), "no kit plan, no flues");
        }

        [Test]
        public void SmogOn_HeroPlumes_StayPastTheGridEdge_OrHigh()
        {
            var m = new Mesh();
            try
            {
                foreach (bool low in new[] { false, true })
                {
                    var src = FoundrySmoke.Sources(low, true, Roofs());
                    for (int si = 0; si < src.Count; si++)
                    {
                        var s = src[si]; if (s.Kind == SmokeKind.Flue) continue;
                        int n = FoundrySmoke.PuffsOf(s, low);
                        for (int p = 0; p < n; p++)
                        {
                            FoundrySmoke.PuffOf(si, p, n, out _, out float seed);
                            for (int a = 0; a <= 64; a++)
                            {
                                float aa = a / 64f; var c = FoundrySmoke.CentreAt(s, seed, aa); float r = FoundrySmoke.RadiusAt(s, aa);
                                float ox = Mathf.Max(Mathf.Max(-c.x, c.x - W), 0f), oz = Mathf.Max(Mathf.Max(-c.z, c.z - D), 0f);
                                bool past = Mathf.Sqrt(ox * ox + oz * oz) - r >= PastEdge, high = c.y - r >= 60f;
                                Assert.That(past || high, Is.True, $"{s.Hero} puff {p} age {aa:0.00}: centre {c} r {r:0.0} is over the grid and low");
                            }
                        }
                    }
                    FoundrySmoke.Fill(m, low, true, Roofs());
                    var b = m.bounds;
                    foreach (var s in src)
                    {
                        var k = FoundrySmoke.Look(s);
                        for (int a = 0; a <= 16; a++) { float aa = a / 16f; var box = new Bounds(FoundrySmoke.CentreAt(s, 0.5f, aa), Vector3.one * (2f * FoundrySmoke.RadiusAt(s, aa))); Assert.That(b.Contains(box.min) && b.Contains(box.max), Is.True, $"{s.Kind} inside the mesh bounds"); }
                    }
                }
            }
            finally { Object.DestroyImmediate(m); }
        }

        [Test]
        public void Mounted_SmogRebuildsTheMeshWithTheFlues_AndOffRestoresToday()
        {
            var host = new GameObject("smoke host"); var root = new GameObject("foundry heroes");
            try
            {
                var smoke = host.AddComponent<HlSmoke>(); var plan = new KitPlanResult(); plan.Buildings.AddRange(Roofs());
                smoke.Sync(true, root, false, false); int today = smoke.Puffs;
                smoke.Sync(true, root, false, false, true, plan); Assert.That(smoke.Puffs, Is.GreaterThan(today));
                smoke.Sync(true, root, false, false, false, plan); Assert.That(smoke.Puffs, Is.EqualTo(today), "smog off: today's mesh");
            }
            finally { Object.DestroyImmediate(host); if (root != null) Object.DestroyImmediate(root); }
        }

        [Test]
        public void Colours_StayOffTheNeonAndTheStateRed()
        {
            foreach (var c in new[] { FoundrySmoke.VapourAlbedo, FoundrySmoke.SmokeAlbedo, FoundrySmoke.FumeAlbedo })
            {
                Color.RGBToHSV(c, out _, out float s, out float v);
                Assert.That(s, Is.LessThan(0.2f), $"{c}: a grey, no neon pink or cyan, no GovRed (K13)");
                Assert.That(v, Is.GreaterThan(0.2f), $"{c}: never black (the ink line is)");
            }
            Assert.That(FoundrySmoke.VapourAlbedo.grayscale, Is.GreaterThan(FoundrySmoke.SmokeAlbedo.grayscale + 0.3f), "vapour pale, smoke dark (canon ASSET-089 against ASSET-090)");
            Color.RGBToHSV(FoundrySmoke.Ember, out float h, out _, out _);
            Assert.That(h * 360f, Is.InRange(20f, 45f), "the ember is Sodium, not GovRed");
        }
    }
}
