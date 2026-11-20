using System.Collections.Generic;
using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Foundry kit step C (tech-artist; plan design/plans/2026-11-20-foundry-city-kit.md section 4 row 5; kr0 q-foundry-kit-rain "On for op 2 at
    // night"): the rain rule (op 2 at night unless `look rain` was typed; never on quality low), the fog and glow rule (op 2, `look fog`, never
    // low), the glow cap (desktop and web), the fog value clamps, the fog switch, the glow mesh HlWeather builds, and the shader (two passes,
    // no keyword). Look only; nothing here is read by the sim.
    public class HardlightStreetFogTests
    {
        [SetUp] public void On() { LookProfile.SetAll(true); HlFogRules.WebOverride = null; }
        [TearDown] public void Off() { LookProfile.SetAll(true); HlFogRules.WebOverride = null; }

        [Test]
        public void Rain_Op2AtNightOnly_UnlessOverridden_NeverOnLow()
        {
            // op 2, no override: by the blend
            Assert.That(HlFogRules.RainShown(1f, false, true, false, false), Is.True, "op 2 at night rains");
            Assert.That(HlFogRules.RainShown(0.31f, false, true, false, false), Is.True, "past RainFrom");
            Assert.That(HlFogRules.RainShown(HlDayNight.RainFrom, false, true, false, false), Is.False, "not at RainFrom itself");
            Assert.That(HlFogRules.RainShown(0f, false, true, false, false), Is.False, "op 2 by day: dry");
            Assert.That(HlFogRules.RainShown(float.NaN, false, true, false, false), Is.False, "NaN blend: dry");
            // other districts keep the old rule: off unless `look rain on`
            Assert.That(HlFogRules.RainShown(1f, false, false, false, false), Is.False, "the Undercity at night: dry by default");
            Assert.That(HlFogRules.RainShown(1f, false, false, true, true), Is.True, "look rain on: rain anywhere at night");
            Assert.That(HlFogRules.RainShown(0.2f, false, false, true, true), Is.False, "still never by day");
            // the override off wins in op 2
            Assert.That(HlFogRules.RainShown(1f, false, true, true, false), Is.False, "look rain off in op 2");
            // quality low: none, whatever the override
            Assert.That(HlFogRules.RainShown(1f, true, true, false, false), Is.False);
            Assert.That(HlFogRules.RainShown(1f, true, true, true, true), Is.False);
            // the old rule is exactly HlDayNight.BudgetFor's for a district that is not op 2
            foreach (float t in new[] { 0f, 0.2f, 0.31f, 0.7f, 1f })
                foreach (bool low in new[] { false, true })
                    foreach (bool sw in new[] { false, true })
                        Assert.That(HlFogRules.RainShown(t, low, false, sw, sw), Is.EqualTo(HlDayNight.BudgetFor(t, low, sw).Rain), $"t {t} low {low} rain {sw}");
        }

        [Test]
        public void LookRain_TypedOffIsAnOverride_LookNewClearsIt()
        {
            Assert.That(LookProfile.Rain, Is.False); Assert.That(LookProfile.RainSet, Is.False, "default: op 2 decides");
            int n = 0; System.Action c = () => n++;
            LookProfile.Changed += c;
            try
            {
                LookProfile.Set("rain", false);
                Assert.That(LookProfile.RainSet, Is.True, "a typed `look rain off` is an override even though rain was already off");
                Assert.That(n, Is.EqualTo(1), "and re-applies the look");
                LookProfile.Set("rain", false); Assert.That(n, Is.EqualTo(1), "a repeat changes nothing");
                LookProfile.Set("rain", true); Assert.That(LookProfile.Rain, Is.True); Assert.That(n, Is.EqualTo(2));
                LookProfile.SetAll(true); Assert.That(LookProfile.RainSet, Is.False, "look new: back to op 2's rule"); Assert.That(LookProfile.Rain, Is.False);
            }
            finally { LookProfile.Changed -= c; }
        }

        [Test]
        public void Fog_Op2Only_SwitchAndLowQuality()
        {
            Assert.That(HlFogRules.FogShown(true, false, true), Is.True);
            Assert.That(HlFogRules.FogShown(false, false, true), Is.False, "look fog off");
            Assert.That(HlFogRules.FogShown(true, true, true), Is.False, "quality low keeps the plain fog of today");
            Assert.That(HlFogRules.FogShown(true, false, false), Is.False, "other districts unchanged");
            Assert.That(HlFogRules.IsFoundry(null), Is.False, "no raid (menus): no fog");
        }

        [Test]
        public void LookFog_IsASwitch_DefaultOn_LookOldOff()
        {
            CollectionAssert.Contains(LookProfile.Names, "fog");
            Assert.That(LookProfile.Fog, Is.True); Assert.That(LookProfile.Get("fog"), Is.True);
            LookProfile.Set("fog", false); Assert.That(LookProfile.Fog, Is.False); StringAssert.Contains("fog off", LookProfile.Describe());
            LookProfile.SetAll(true); Assert.That(LookProfile.Fog, Is.True, "look new");
            LookProfile.SetAll(false); Assert.That(LookProfile.Fog, Is.False, "look old");
        }

        [Test]
        public void Glow_CountIsCapped_AndSpreadEvenly()
        {
            Assert.That(HlFogRules.MaxHalosWeb, Is.LessThan(HlFogRules.MaxHalos));
            Assert.That(HlFogRules.HaloCount(1000, false, false), Is.EqualTo(HlFogRules.MaxHalos));
            Assert.That(HlFogRules.HaloCount(1000, true, false), Is.EqualTo(HlFogRules.MaxHalosWeb));
            Assert.That(HlFogRules.HaloCount(12, false, false), Is.EqualTo(12));
            Assert.That(HlFogRules.HaloCount(1000, false, true), Is.EqualTo(0), "quality low: no glow");
            Assert.That(HlFogRules.HaloCount(-3, false, false), Is.EqualTo(0));
            Assert.That(HlFogRules.HaloRangeWeb, Is.LessThan(HlFogRules.HaloRange)); Assert.That(HlFogRules.ConeRangeWeb, Is.LessThan(HlFogRules.ConeRange));
            var pick = new List<int>();
            HlFogRules.PickHalos(500, 64, pick);
            Assert.That(pick.Count, Is.EqualTo(64));
            Assert.That(new HashSet<int>(pick).Count, Is.EqualTo(64), "no lamp twice");
            for (int i = 1; i < pick.Count; i++) Assert.That(pick[i] - pick[i - 1], Is.InRange(7, 8), "an even stride: no region goes dark");
            Assert.That(pick[pick.Count - 1], Is.LessThan(500));
            HlFogRules.PickHalos(10, 64, pick); Assert.That(pick, Is.EqualTo(new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 }));
            HlFogRules.PickHalos(10, 0, pick); Assert.That(pick, Is.Empty);
        }

        [Test]
        public void FogParams_Clamp_AndFollowTheBlend()
        {
            var bad = HlFogRules.Clamp(new HlFogRules.FogParams { Density = 9f, Falloff = -1f, Start = 1000f, MaxOpacity = 4f, Base = -900f, Extinction = 3f });
            Assert.That(bad.Density, Is.EqualTo(0.05f)); Assert.That(bad.Falloff, Is.EqualTo(0.01f)); Assert.That(bad.Start, Is.EqualTo(80f));
            Assert.That(bad.MaxOpacity, Is.EqualTo(0.95f)); Assert.That(bad.Base, Is.EqualTo(-50f)); Assert.That(bad.Extinction, Is.EqualTo(1f));
            var nan = HlFogRules.Clamp(new HlFogRules.FogParams { Density = float.NaN, Falloff = float.NaN, Start = float.NaN, MaxOpacity = float.NaN, Base = float.NaN, Extinction = float.NaN });
            Assert.That(nan.Density, Is.EqualTo(HlFogRules.Density)); Assert.That(nan.Falloff, Is.EqualTo(HlFogRules.Falloff)); Assert.That(nan.Start, Is.EqualTo(HlFogRules.Start));
            Assert.That(nan.MaxOpacity, Is.EqualTo(HlFogRules.MaxOpacity)); Assert.That(nan.Base, Is.EqualTo(0f)); Assert.That(nan.Extinction, Is.EqualTo(HlFogRules.Extinction));
            var day = HlFogRules.At(0f, 2f); var night = HlFogRules.At(1f, 2f); var mid = HlFogRules.At(0.5f, 2f);
            Assert.That(day.Density, Is.EqualTo(HlFogRules.Density * HlFogRules.DayShare).Within(1e-6f));
            Assert.That(night.Density, Is.EqualTo(HlFogRules.Density).Within(1e-6f));
            Assert.That(mid.Density, Is.InRange(day.Density, night.Density));
            Assert.That(night.Base, Is.EqualTo(2f));
            Assert.That(night.Colour.b, Is.GreaterThan(night.Colour.g), "the night fog is the indigo-mauve horizon, not grey");
            Assert.That(HlFogRules.At(float.NaN, 0f).Density, Is.EqualTo(day.Density), "NaN is day");
            Assert.That(HlFogRules.MaxOpacity, Is.LessThan(1f), "the fog never hides a street completely");
            Assert.That(HlFogRules.Extinction, Is.LessThan(1f), "neon cuts through");
        }

        [Test]
        public void Weather_BuildsOneGlowMesh_UnderTheCap()
        {
            var d = new District(4, new List<HlEvent>());
            foreach (bool web in new[] { false, true })
            {
                HlFogRules.WebOverride = web;
                var go = new GameObject("weather"); var w = go.AddComponent<HlWeather>();
                try
                {
                    w.Init(null); w.BuildFor(d);
                    Assert.That(w.LampCount, Is.GreaterThan(0));
                    int n = HlFogRules.HaloCount(w.LampCount, web, false);
                    Assert.That(w.GlowCount, Is.EqualTo(n), web ? "web" : "desktop");
                    Assert.That(w.GlowMesh, Is.Not.Null);
                    Assert.That(w.GlowMesh.vertexCount, Is.EqualTo(n * HlFogRules.VertsPerLamp));
                    Assert.That(w.GlowMesh.triangles.Length, Is.EqualTo(n * HlFogRules.TrisPerLamp * 3));
                    Assert.That(w.GlowCount, Is.LessThanOrEqualTo(HlFogRules.HaloCap(web)));
                    float minFoot = float.MaxValue; foreach (var lp in w.Lamps) minFoot = Mathf.Min(minFoot, lp.Foot.y);
                    Assert.That(w.StreetY, Is.EqualTo(minFoot), "the fog sits on the street");
                    w.BuildFor(null); Assert.That(w.GlowMesh, Is.Null); Assert.That(w.GlowCount, Is.EqualTo(0));
                }
                finally { w.FreeMeshes(); Object.DestroyImmediate(go); }
            }
        }

        [Test]
        public void LookFog_AppliesClampedValues_AndHidesWhenNotShown()
        {
            var go = new GameObject("fog"); var f = go.AddComponent<HlLookFog>();
            try
            {
                f.Init(null, null);
                Assert.That(f.Material, Is.Not.Null, "Hardlight/StreetFog resolves");
                f.Apply(1f, true, 1f, true);
                Assert.That(f.Shown, Is.True);
                var a = f.Material.GetVector("_HlFogA");
                Assert.That(a.x, Is.EqualTo(HlFogRules.Density).Within(1e-6f)); Assert.That(a.w, Is.EqualTo(HlFogRules.MaxOpacity).Within(1e-6f));
                Assert.That(f.Material.GetVector("_HlGlowB").w, Is.EqualTo(1f), "rain flecks in the cones");
                Assert.That(f.Material.GetVector("_HlGlowA").x, Is.EqualTo(1f));
                HlFogRules.WebOverride = true; f.Apply(1f, true, 1f, false);
                Assert.That(f.Material.GetVector("_HlGlowA").y, Is.EqualTo(HlFogRules.HaloRangeWeb)); Assert.That(f.Material.GetVector("_HlGlowB").w, Is.EqualTo(0f));
                f.Apply(1f, false, 1f, false); Assert.That(f.Shown, Is.False);
            }
            finally { if (f.Material != null) Object.DestroyImmediate(f.Material); Object.DestroyImmediate(go); }
        }

        [Test]
        public void StreetFogShader_TwoPasses_NoKeyword()
        {
            var sh = HlShaderRefs.Find("Hardlight/StreetFog");
            Assert.That(sh, Is.Not.Null);
            Assert.That(sh.passCount, Is.EqualTo(2), "fog and glow");
            // no keyword of its own: no more than a plain URP shader with no multi_compile (NeonHalo) inherits from the includes,
            // and no multi_compile or shader_feature in the source
            Assert.That(sh.keywordSpace.keywordCount, Is.LessThanOrEqualTo(HlShaderRefs.Find("Hardlight/NeonHalo").keywordSpace.keywordCount), "no keyword, no variant");
            var src = System.IO.File.ReadAllText("Assets/Hardlight/Shaders/HlStreetFog.shader");
            StringAssert.DoesNotContain("multi_compile", src); StringAssert.DoesNotContain("shader_feature", src);
            CollectionAssert.Contains(HlShaderRefs.Required, "Hardlight/StreetFog");
            Assert.IsFalse(UnityEditor.ShaderUtil.ShaderHasError(sh), "compiles on this graphics API");
            // a real compile of both passes for the web (GLES3) and Vulkan, vertex and fragment, with no graphics device needed
            var sub = UnityEditor.ShaderUtil.GetShaderData(sh).GetSerializedSubshader(0);
            foreach (var (plat, target) in new[] { (UnityEditor.Rendering.ShaderCompilerPlatform.GLES3x, UnityEditor.BuildTarget.WebGL), (UnityEditor.Rendering.ShaderCompilerPlatform.Vulkan, UnityEditor.BuildTarget.StandaloneLinux64) })
                for (int i = 0; i < sub.PassCount; i++)
                    foreach (var st in new[] { UnityEditor.Rendering.ShaderType.Vertex, UnityEditor.Rendering.ShaderType.Fragment })
                    {
                        var r = sub.GetPass(i).CompileVariant(st, new string[0], plat, target);
                        var msg = new System.Text.StringBuilder(); foreach (var m in r.Messages) msg.Append(m.message).Append(" (line ").Append(m.line).Append(") ");
                        Assert.That(r.Success, Is.True, $"{plat} pass {i} {st}: {msg}");
                    }
        }
    }
}
