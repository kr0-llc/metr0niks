using System.Collections.Generic;
using System.IO;
using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Tests
{
    // Cyberpunk lighting round 1 (BOARD.md plan item 13): the neon view layer. Spill lights (cap, range, colour, nearest, fallen skipped,
    // no new Light after warm-up, SpillLayer only), the layer split (district and dressing carry SpillLayer, enemies and mechs never),
    // HlInkLit's light-layer check, and the post stack under neon on and off. Look only; nothing here touches a rule.
    public class HardlightNeonLookTests
    {
        [SetUp] public void On() { LookProfile.SetAll(true); LookProfile.LoadShader((int)ShaderLook.Cel); }   // the neon grade is the ink looks'; FLAT drops the desaturation
        [TearDown] public void Off() { LookProfile.SetAll(true); LookProfile.LoadShader((int)LookProfile.DefaultShader); }

        static HlDressing.Item Sign(HlDressing.Kind k, Vector3 p, Color c, int chunk = 1, int dir = 0)
            => new HlDressing.Item { Kind = k, Pos = p, Colour = c, Chunk = chunk, Dir = dir, Size = new Vector3(1.7f, 6f, 0.4f) };

        [Test]
        public void Spill_IsAPoolOf12OnTheSpillLayerOnly()
        {
            var go = new GameObject("spill"); var s = go.AddComponent<HlNeonSpill>();
            try
            {
                s.Init(() => null, () => null);
                Assert.That(s.Lights.Count, Is.EqualTo(HlNeonSpill.MaxLights)); Assert.That(HlNeonSpill.MaxLights, Is.LessThanOrEqualTo(12));
                foreach (var l in s.Lights)
                {
                    Assert.That(l.range, Is.InRange(HlNeonSpill.RangeMin, HlNeonSpill.RangeMax));
                    Assert.That(l.shadows, Is.EqualTo(LightShadows.None));
                    Assert.That(HlNeonSpill.LayersOf(l), Is.EqualTo(HlLook.SpillLayer), "SpillLayer exactly");
                }
                Assert.That(HlNeonSpill.ClampRange(3f), Is.EqualTo(6f)); Assert.That(HlNeonSpill.ClampRange(30f), Is.EqualTo(10f));
                s.Init(() => null, () => null);
                Assert.That(s.LightsMade, Is.EqualTo(HlNeonSpill.MaxLights), "made once");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Spill_PicksTheNearestLitSignsSkipsFallenAndTakesTheirColour()
        {
            var go = new GameObject("spill"); var s = go.AddComponent<HlNeonSpill>();
            try
            {
                s.Init(() => null, () => null); s.SetOn(true);
                var items = new List<HlDressing.Item>();
                for (int i = 0; i < 40; i++)
                {
                    var c = Color.HSVToRGB(i / 40f, 0.8f, 1f);
                    items.Add(Sign(i % 3 == 0 ? HlDressing.Kind.BladeSign : i % 3 == 1 ? HlDressing.Kind.FasciaSign : HlDressing.Kind.VerticalSign, new Vector3(i * 5f, 8f, 0f), c, chunk: 100 + i));
                    items.Add(new HlDressing.Item { Kind = HlDressing.Kind.Crate, Pos = new Vector3(i * 5f + 1f, 0f, 0f), Chunk = 100 + i });   // not a sign
                }
                int n = s.Pick(items, ch => ch == 101, Vector3.zero);   // the second sign's chunk fell
                Assert.That(n, Is.EqualTo(12)); Assert.That(s.LightsLit, Is.EqualTo(12));
                var want = new List<int>(); for (int i = 0; i < 40 && want.Count < 12; i++) if (i != 1) want.Add(i);   // nearest 12 standing signs
                for (int k = 0; k < 12; k++)
                {
                    var it = items[want[k] * 2];
                    Assert.That(s.Lights[k].color, Is.EqualTo(HlNeonMath.SpillColour(it.Colour)), "sign colour (crew pink tinted magenta)");
                    Assert.That(Vector3.Distance(s.Lights[k].transform.position, HlNeonSpill.SpillPos(it)), Is.LessThan(1e-3f));
                }
                Assert.That(Vector3.Distance(HlNeonSpill.SpillPos(items[2]), items[2].Pos), Is.EqualTo(HlNeonSpill.OutFromFace + 0.2f).Within(1e-3f), "1 m out from the face");
                n = s.Pick(items.GetRange(0, 6), null, Vector3.zero);
                Assert.That(n, Is.EqualTo(3)); Assert.That(s.LightsLit, Is.EqualTo(3), "the rest switch off");
                s.Pick(items, null, new Vector3(500f, 0f, 0f));
                Assert.That(s.LightsMade, Is.EqualTo(HlNeonSpill.MaxLights), "no new Light after warm-up");
                s.SetOn(false);
                Assert.That(s.LightsLit, Is.EqualTo(0), "neon off: zero spill lights");
                s.Pick(items, null, Vector3.zero);
                Assert.That(s.LightsLit, Is.EqualTo(0), "and a pick while off lights none");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Spill_PickAllocatesNothingAfterWarmUp()
        {
            var go = new GameObject("spill"); var s = go.AddComponent<HlNeonSpill>();
            try
            {
                s.Init(() => null, () => null); s.SetOn(true);
                var items = new List<HlDressing.Item>();
                for (int i = 0; i < 200; i++) items.Add(Sign(HlDressing.Kind.FasciaSign, new Vector3(i * 3f, 7f, i % 7), Color.magenta, 1 + i));
                System.Func<int, bool> gone = ch => ch == 5;
                s.Pick(items, gone, Vector3.zero);
                long before = System.GC.GetAllocatedBytesForCurrentThread();
                for (int k = 0; k < 10; k++) s.Pick(items, gone, new Vector3(k * 20f, 0f, 0f));
                Assert.That(System.GC.GetAllocatedBytesForCurrentThread() - before, Is.EqualTo(0));
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void DistrictAndDressingCarryTheSpillLayer()
        {
            var d = new District(4, new List<HlEvent>());
            var go = new GameObject("dressing"); var dr = go.AddComponent<HlDressing>();
            var dvGo = new GameObject("district"); var dv = dvGo.AddComponent<DistrictView>();
            try
            {
                dr.Build(d, 4);
                int n = 0;
                foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true)) { n++; Assert.That(r.renderingLayerMask & HlLook.SpillLayer, Is.EqualTo(HlLook.SpillLayer), "dressing " + r.name); Assert.That(r.renderingLayerMask & 1u, Is.EqualTo(1u), "keeps Default"); }
                Assert.That(n, Is.GreaterThan(0));
                dv.Init(d);
                n = 0;
                foreach (var r in dvGo.GetComponentsInChildren<MeshRenderer>(true)) { n++; Assert.That(r.renderingLayerMask & HlLook.SpillLayer, Is.EqualTo(HlLook.SpillLayer), "district " + r.name); Assert.That(r.renderingLayerMask & 1u, Is.EqualTo(1u)); }
                Assert.That(n, Is.GreaterThan(0));
                Assert.That(dr.PoolLights.Count, Is.GreaterThan(0), "the dressing's own neon pools exist");
            }
            finally { Object.DestroyImmediate(go); Object.DestroyImmediate(dvGo); }
        }

        // Plan item 6: the dressing's own neon-pool lights stay on Default and untouched, so neon on is a pure add (review round 1, must-fix 1).
        [Test]
        public void Spill_LeavesTheDressingPoolsExactlyAsTheyAre()
        {
            var d = new District(4, new List<HlEvent>());
            var go = new GameObject("dressing"); var dr = go.AddComponent<HlDressing>();
            var sgo = new GameObject("spill"); var s = sgo.AddComponent<HlNeonSpill>();
            try
            {
                dr.Build(d, 4);
                string Snap()
                {
                    var sb = new System.Text.StringBuilder();
                    foreach (var l in dr.PoolLights) sb.Append(HlNeonSpill.LayersOf(l)).Append(l.color).Append(l.range).Append(l.intensity).Append(l.enabled).Append(l.transform.position).Append('|');
                    return sb.ToString();
                }
                Assert.That(dr.PoolLights.Count, Is.GreaterThan(0));
                string before = Snap();
                foreach (var l in dr.PoolLights) Assert.That(HlNeonSpill.LayersOf(l), Is.EqualTo(1u), "Default");
                s.Init(() => dr, () => null);
                s.SetOn(true); s.Pick(dr.Items, dr.IsGone, Vector3.zero);
                Assert.That(Snap(), Is.EqualTo(before), "neon on");
                s.SetOn(false); s.Pick(dr.Items, dr.IsGone, Vector3.zero);
                Assert.That(Snap(), Is.EqualTo(before), "neon off");
            }
            finally { Object.DestroyImmediate(go); Object.DestroyImmediate(sgo); }
        }

        [Test]
        public void NoEnemyOrMechRendererCarriesTheSpillLayer()
        {
            bool tripo = TripoKit.Enabled; TripoKit.Set(true);
            var parent = new GameObject("p").transform;
            try
            {
                foreach (EnemyKind kind in System.Enum.GetValues(typeof(EnemyKind)))
                {
                    var e = new Enemy { Id = 1 + (int)kind, Kind = kind, R = 2f, H = 6f, Hp = 900, MaxHp = 900, Phase = 1, Elite = kind == EnemyKind.Walker };
                    var v = EnemyView.Make(parent, e); v.Capture(e);
                    if (kind == EnemyKind.Walker) v.SetCarrier(v.Last, true);   // the carrier crate
                }
                var m = new Mesh { vertices = new[] { Vector3.zero, Vector3.one, Vector3.right } };
                TripoKit.Mount(parent, new TripoAsset { Name = "breaker-leg", Mesh = m }, 0f, 1f, Vector3.zero, Vector3.zero, new Material(Shader.Find("Hidden/InternalErrorShader")), "mech");
                int n = 0;
                foreach (var r in parent.GetComponentsInChildren<Renderer>(true)) { n++; Assert.That(r.renderingLayerMask & HlLook.SpillLayer, Is.EqualTo(0u), r.name); }
                Assert.That(n, Is.GreaterThan(20));
            }
            finally
            {
                foreach (var v in parent.GetComponentsInChildren<EnemyView>(true)) TripoKit.Unregister(v);
                foreach (var t in parent.GetComponentsInChildren<TickView>(true)) TripoKit.Unregister(t);
                foreach (var b in parent.GetComponentsInChildren<BossView>(true)) TripoKit.Unregister(b);
                Object.DestroyImmediate(parent.gameObject); TripoKit.Set(tripo);
            }
        }

        [Test]
        public void Spill_SmallSignsThrowAWiderBrighterPool()
        {
            var small = Sign(HlDressing.Kind.FasciaSign, Vector3.zero, Color.cyan); small.Size = new Vector3(2f, 1.2f, 0.5f);       // 2.4 m2, a shutter plate
            var big = Sign(HlDressing.Kind.FasciaSign, Vector3.zero, Color.cyan); big.Size = new Vector3(9f, 1.9f, 0.5f);           // 17 m2
            Assert.That(HlNeonSpill.RangeFor(small), Is.EqualTo(10f)); Assert.That(HlNeonSpill.IntensityFor(small), Is.EqualTo(3f));
            Assert.That(HlNeonSpill.RangeFor(big), Is.EqualTo(8f)); Assert.That(HlNeonSpill.IntensityFor(big), Is.EqualTo(2f));
            var mid = big; mid.Size = new Vector3(5f, 2f, 0.5f);
            Assert.That(HlNeonSpill.RangeFor(mid), Is.InRange(8f, 10f)); Assert.That(HlNeonSpill.IntensityFor(mid), Is.InRange(2f, 3f));

            var go = new GameObject("spill"); var s = go.AddComponent<HlNeonSpill>();
            try
            {
                s.Init(() => null, () => null); s.SetOn(true);
                var items = new List<HlDressing.Item> { small, big };
                items[1] = new HlDressing.Item { Kind = big.Kind, Pos = new Vector3(3f, 0f, 0f), Size = big.Size, Colour = big.Colour, Chunk = 2 };
                s.Pick(items, null, Vector3.zero);
                Assert.That(s.Lights[0].range, Is.EqualTo(10f)); Assert.That(s.Lights[0].intensity, Is.EqualTo(3f));
                Assert.That(s.Lights[1].range, Is.EqualTo(8f)); Assert.That(s.Lights[1].intensity, Is.EqualTo(2f));
                foreach (var l in s.Lights) Assert.That(l.range, Is.InRange(HlNeonSpill.RangeMin, HlNeonSpill.RangeMax));
                Assert.That(s.Lights.Count, Is.EqualTo(12), "the 12-light cap holds");
            }
            finally { Object.DestroyImmediate(go); }
        }

        // Co-op: the windows come from what the Raid was built with, so two machines whose views first see the raid on different frames
        // (one after chunks took damage) light the same rooms.
        [Test]
        public void Windows_SameRaidSameWindowsWhicheverFrameTheViewIsBuiltOn()
        {
            var raid = new Raid(4242, 2, false);
            var a = new GameObject("look a").AddComponent<HlLook>();
            var b = new GameObject("look b").AddComponent<HlLook>();
            try
            {
                a.SeedWindows(raid);
                ulong before = raid.District.Hash();
                foreach (var c in raid.District.Chunks) if (c.Id > 0) { c.Hp -= 5f; break; }   // a later frame: something took damage
                for (int i = 0; i < 30; i++) raid.Step(new PilotInput[2]);
                Assert.That(raid.District.Hash(), Is.Not.EqualTo(before), "the district hash moved on, so it cannot be the seed");
                b.SeedWindows(raid);
                Assert.That(b.WinSeed, Is.EqualTo(a.WinSeed));
                Assert.That(a.WinSeed, Is.EqualTo(HlLook.WinSeedFor(new Raid(4242, 2, false))), "a second machine building the same raid");
                for (int row = 0; row < 12; row++)
                    for (int x = -20; x < 20; x++)
                        Assert.That(HlNeonMath.WindowGlow(b.WinSeed, row, x), Is.EqualTo(HlNeonMath.WindowGlow(a.WinSeed, row, x)));
                Assert.That(HlLook.WinSeedFor(new Raid(4243, 2, false)), Is.Not.EqualTo(a.WinSeed), "another raid seed, other windows");
                Assert.That(a.WinSeed, Is.LessThan(1u << 24));
            }
            finally { Object.DestroyImmediate(a.gameObject); Object.DestroyImmediate(b.gameObject); }
        }

        [Test]
        public void InkLit_ChecksLightLayers()
        {
            var src = File.ReadAllText("Assets/Hardlight/Shaders/HlInkLit.shader");
            StringAssert.Contains("#pragma multi_compile_fragment _ _LIGHT_LAYERS", src);
            StringAssert.Contains("IsMatchingLightLayer(l.layerMask, meshLayers)", src);
            Assert.That(HlLook.SpillLayer, Is.EqualTo(1u << 1), "Light Layer 1, unused before");
            Assert.That(HlLook.SpillLayer & (HlLook.ActorLayer | HlLook.EnemyLayer | 1u), Is.EqualTo(0u));
        }

        [Test]
        public void NeonOnAndOff_PostStack()
        {
            var inkTint = new Color(1f, 0.82f, 0.95f);
            var vol = HlNeonPost.VolumeForTests(1.0f, 0.7f, 0.55f, inkTint);   // InkGrade's bloom
            var go = new GameObject("look"); var look = go.AddComponent<HlLook>();
            try
            {
                LookProfile.SetNight(NightMode.On);   // t = 1
                look.ApplyProfile();
                var st = HlNeonPost.ReadForTests(vol);
                Assert.That(st.Neon, Is.True, "neon bloom");
                Assert.That(st.Threshold, Is.EqualTo(1.1f)); Assert.That(st.Intensity, Is.EqualTo(1.25f)); Assert.That(st.Scatter, Is.EqualTo(0.68f)); Assert.That(st.Hq, Is.False);
                Assert.That(st.Tint, Is.EqualTo(HlPalette.Hex("d8d0ff")));
                Assert.That(st.Saturation, Is.EqualTo(0f), "the base desaturation is in the ink pass");
                Assert.That(st.HasLut, Is.True); Assert.That(st.LutContribution, Is.EqualTo(0.5f));
                Assert.That(st.LutWidth, Is.EqualTo(1024)); Assert.That(st.LutHeight, Is.EqualTo(32));
                var nv = Shader.GetGlobalVector("_HlNeon");
                Assert.That(nv.x, Is.EqualTo(1f)); Assert.That(nv.y, Is.EqualTo(HlNeonMath.NeonBaseSat).Within(1e-6f)); Assert.That(nv.z, Is.EqualTo(1f));

                look.InkGradeHook = () => { };
                look.Subscribe();
                LookProfile.Set("neon", false);
                st = HlNeonPost.ReadForTests(vol);
                Assert.That(st.Threshold, Is.EqualTo(1.0f)); Assert.That(st.Intensity, Is.EqualTo(0.7f)); Assert.That(st.Scatter, Is.EqualTo(0.55f));
                Assert.That(st.Tint, Is.EqualTo(inkTint), "neon off: InkGrade's bloom back");
                Assert.That(st.Saturation, Is.EqualTo(HlLook.Night.Saturation), "the Volume's -18 back");
                Assert.That(st.HasLut, Is.False, "the LUT is inactive");
                nv = Shader.GetGlobalVector("_HlNeon");
                Assert.That(nv.x, Is.EqualTo(0f)); Assert.That(nv.y, Is.EqualTo(1f)); Assert.That(nv.z, Is.EqualTo(0f));

                LookProfile.Set("neon", true);
                Assert.That(HlNeonPost.ReadForTests(vol).HasLut, Is.True);
                LookProfile.SetNight(NightMode.Off);
                st = HlNeonPost.ReadForTests(vol);
                Assert.That(st.HasLut, Is.False, "day: no LUT");
                Assert.That(st.Threshold, Is.EqualTo(1.0f)); Assert.That(st.Intensity, Is.EqualTo(0.7f)); Assert.That(st.Scatter, Is.EqualTo(0.55f)); Assert.That(st.Tint, Is.EqualTo(inkTint), "no bloom residue from the night");
                Assert.That(st.Saturation, Is.EqualTo(0f), "no saturation residue");
                Assert.That(Shader.GetGlobalVector("_HlNeon"), Is.EqualTo(new Vector4(0f, 1f, 0f, 0f)));
                LookProfile.SetNight(NightMode.On);

                // what OnDestroy does (it does not run in EditMode): the shared profile is clean
                look.NeonPost.ReleaseForTests(vol);
                st = HlNeonPost.ReadForTests(vol);
                Assert.That(st.HasLut, Is.False); Assert.That(st.Neon, Is.False); Assert.That(st.Intensity, Is.EqualTo(0.7f));
                Assert.That(look.NeonPost.Lut, Is.Null, "LUT freed");
            }
            finally { look.Unsubscribe(); Object.DestroyImmediate(go); HlNeonPost.FreeVolumeForTests(vol); Shader.SetGlobalVector("_HlNeon", Vector4.zero); }
        }
    }
}
