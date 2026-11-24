using System.Collections.Generic;
using Hardlight.Gen;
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
        [SetUp] public void On() { LookProfile.SetAll(true); LookProfile.Set("smog", false); HlFogRules.WebOverride = null; }   // today's Foundry fog; smog is on by default since 2026-11-24 and has its own test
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
        public void Glow_StaysOnWithFogOff_OnlyLowQualityOrAnotherDistrictDropsIt()
        {
            // tech-artist slice 2b change 4: the sodium light is the street's warmth; `look fog off` drops only the haze
            Assert.That(HlFogRules.GlowShown(false, true), Is.True, "op 2, high");
            Assert.That(HlFogRules.GlowShown(true, true), Is.False, "quality low: no glow");
            Assert.That(HlFogRules.GlowShown(false, false), Is.False, "other districts: no glow");
            Assert.That(HlFogRules.GlowBuilt(ProfileId.FoundryBelt), Is.True);
            Assert.That(HlFogRules.GlowBuilt(ProfileId.Undercity), Is.False, "no glow mesh in the Undercity");
            Assert.That(HlFogRules.GlowBuilt(null), Is.False);
            var go = new GameObject("fog"); var f = go.AddComponent<HlLookFog>();
            try
            {
                f.Init(null, null);
                f.Apply(1f, HlFogRules.FogShown(false, false, true), HlFogRules.GlowShown(false, true), 1f, false);
                Assert.That(f.Shown, Is.False, "look fog off: no haze");
                Assert.That(f.GlowShown, Is.True, "look fog off: the lamps still glow");
                f.Apply(1f, HlFogRules.FogShown(true, true, true), HlFogRules.GlowShown(true, true), 1f, false);
                Assert.That(f.Shown, Is.False); Assert.That(f.GlowShown, Is.False); Assert.That(f.Drawn, Is.False, "quality low: nothing enqueued");
                f.Apply(0f, true, true, 0f, false);
                Assert.That(f.GlowShown, Is.False, "lamps dark by day: no glow");
                f.Apply(1f, false, true, 1f, false);
                Assert.That(f.Drawn, Is.False, "no weather, no glow mesh: nothing enqueued with the fog off");
            }
            finally { if (f.Material != null) Object.DestroyImmediate(f.Material); Object.DestroyImmediate(go); }
        }

        [Test]
        public void Fog_WarmLowCoolHigh_AndUnitsStayReadableAtFightRange()
        {
            Assert.That(HlFogRules.Density, Is.EqualTo(0.009f).Within(1e-6f));
            Assert.That(HlFogRules.Start, Is.EqualTo(14f), "the clear zone in front of the lens stays");
            var night = HlFogRules.At(1f, 0f); var day = HlFogRules.At(0f, 0f);
            // warm low: redder and less blue than the horizon at night; by day (lamps dark) the same colour
            Assert.That(night.ColourLow.r - night.ColourLow.b, Is.GreaterThan(night.Colour.r - night.Colour.b + 0.05f), "sodium dusk under the cool horizon");
            Assert.That(day.ColourLow.r, Is.EqualTo(day.Colour.r).Within(1e-4f)); Assert.That(day.ColourLow.b, Is.EqualTo(day.Colour.b).Within(1e-4f));
            Assert.That(HlFogRules.WarmAt(night, 0f), Is.EqualTo(1f)); Assert.That(HlFogRules.WarmAt(night, HlFogRules.WarmBelow), Is.EqualTo(1f).Within(1e-5f));
            Assert.That(HlFogRules.WarmAt(night, HlFogRules.CoolAbove), Is.EqualTo(0f).Within(1e-5f)); Assert.That(HlFogRules.WarmAt(night, 60f), Is.EqualTo(0f));
            Assert.That(HlFogRules.WarmAt(night, 15f), Is.InRange(0.1f, 0.9f));
            // s2c issue 3: the low layer is warmer and reaches past the lamp heads; the street-level fog colour sits at least half way
            // from the horizon toward the sodium dusk at full night, and stays a mix (never pure Sodium, the lamps keep their own colour)
            Assert.That(HlFogRules.WarmMix, Is.InRange(0.45f, 0.6f)); Assert.That(HlFogRules.WarmBelow, Is.GreaterThan(HlWeather.LampHeight));
            Assert.That(HlFogRules.WarmAt(night, HlWeather.LampHeight), Is.EqualTo(1f).Within(1e-5f), "full warmth at the lamp heads");
            Assert.That(night.ColourLow.r - night.ColourLow.b, Is.GreaterThan((night.Colour.r - night.Colour.b) + 0.45f * ((HlFogRules.WarmHex.r - HlFogRules.WarmHex.b) * HlFogRules.FogValue - (night.Colour.r - night.Colour.b))), "at least WarmMix toward the dusk");
            // readability: from the chase camera (about 6 m over the street) a unit 1 to 8 m up is clear inside 14 m and covered by at most
            // NearCap out to 100 m, about what 0.0065 per m gave; only the street end beyond sinks
            foreach (float uy in new[] { 1f, 4f, 8f })
            {
                Assert.That(HlFogRules.CoverAt(night, 6f, uy, 12f), Is.EqualTo(0f), "the clear zone");
                foreach (float dist in new[] { 60f, 80f, 100f })
                    Assert.That(HlFogRules.CoverAt(night, 6f, uy, dist), Is.LessThanOrEqualTo(HlFogRules.NearCap + 1e-5f), $"unit at {dist} m, {uy} m up");
            }
            var old = night; old.Density = 0.0065f; old.NearCap = old.MaxOpacity;
            Assert.That(HlFogRules.CoverAt(night, 6f, 2f, 100f), Is.LessThanOrEqualTo(HlFogRules.CoverAt(old, 6f, 2f, 100f) + 0.02f), "no more cover on a unit at 100 m than before");
            Assert.That(HlFogRules.CoverAt(night, 6f, 2f, 40f), Is.GreaterThan(HlFogRules.CoverAt(old, 6f, 2f, 40f)), "thicker inside the street");
            Assert.That(HlFogRules.CoverAt(night, 6f, 2f, 250f), Is.GreaterThan(0.5f), "the street end sinks");
            Assert.That(HlFogRules.CoverAt(night, 6f, 60f, 250f), Is.LessThan(HlFogRules.CoverAt(night, 6f, 2f, 250f)), "rooftops stay clearer");
            // clamps keep the near cap under the max and the ranges ordered
            var bad = HlFogRules.Clamp(new HlFogRules.FogParams { Density = 0.01f, Falloff = 0.1f, Start = 14f, MaxOpacity = 0.5f, NearCap = 0.9f, NearTo = 5f, FarFrom = 2f, WarmBelow = 30f, CoolAbove = 10f });
            Assert.That(bad.NearCap, Is.LessThanOrEqualTo(bad.MaxOpacity)); Assert.That(bad.NearTo, Is.GreaterThanOrEqualTo(bad.Start));
            Assert.That(bad.FarFrom, Is.GreaterThan(bad.NearTo)); Assert.That(bad.CoolAbove, Is.GreaterThan(bad.WarmBelow));
        }

        [Test]
        public void Cones_FanToALane_PoolsUnderEachLamp_HaloCoreAmber()
        {
            Assert.That(HlFogRules.ConeGain, Is.EqualTo(0.55f).Within(1e-6f));
            Assert.That(HlFogRules.ConeBottomR, Is.EqualTo(4.5f).Within(1e-6f));
            // s2c issue 3: lane-wide pools along the kerb (concept A), brighter, still under the halo's gain; the larger quad stays inside
            // the glow mesh bounds HlWeather sets (corners at half x 1.15 within ConeBottomR + HaloSize of the head)
            Assert.That(HlFogRules.PoolLong, Is.EqualTo(11f)); Assert.That(HlFogRules.PoolShort, Is.EqualTo(7f));
            Assert.That(HlFogRules.PoolLong, Is.GreaterThan(HlFogRules.PoolShort), "long along the kerb");
            Assert.That(HlFogRules.PoolGain, Is.InRange(0.5f, 0.7f)); Assert.That(HlFogRules.PoolGain, Is.LessThan(HlFogRules.HaloGain));
            Assert.That(HlFogRules.PoolCover, Is.InRange(0.3f, 0.6f), "covers a share: amber over the indigo, never a black hole");
            Assert.That(HlFogRules.PoolLong * 0.5f * 1.15f, Is.LessThanOrEqualTo(HlFogRules.ConeBottomR + HlFogRules.HaloSize), "inside the glow mesh bounds");
            Assert.That(HlFogRules.PoolLong, Is.LessThan(HlWeather.LampSpacing * 0.5f), "pools of neighbouring lamps never merge");
            Assert.That(HlFogRules.HaloWhite, Is.InRange(0.2f, 0.7f), "the core goes toward warm white");
            Assert.That(HlFogRules.VertsPerLamp, Is.EqualTo(12)); Assert.That(HlFogRules.TrisPerLamp, Is.EqualTo(6));
            var src = System.IO.File.ReadAllText("Assets/Hardlight/Shaders/HlStreetFog.shader");
            StringAssert.Contains("Blend One OneMinusSrcAlpha", src);
            StringAssert.Contains("return half4(_HlGlowColor.rgb * pa, saturate(pa * _HlGlowE.w));", src, "the pool covers its own share (PoolCover), as the halo");
            StringAssert.Contains("float outer = 1.0 - smoothstep(0.86, 1.0, r), core = 1.0 - smoothstep(0.48, 0.56, r);", src, "still two flat bands");
            StringAssert.Contains("col = lerp(col, float3(1.0, 0.78, 0.45), _HlGlowC.w * core);", src);
            StringAssert.Contains("1.0 - smoothstep(_HlFogB.z, _HlFogB.w, y1)", src, "warm low, cool high (WarmAt's twin)");
            StringAssert.Contains("float cap = lerp(_HlFogC.x, _HlFogA.w, saturate((d - _HlFogC.y) / max(_HlFogC.z - _HlFogC.y, 1.0)));", src, "CoverAt's cap");
        }

        [Test]
        public void FogPass_RunsBeforeTheExtractField_OnItsOwnEvent()
        {
            Assert.That(HlFogRules.FogEvent, Is.EqualTo(1), "after the ink pass (BeforeRenderingPostProcessing)");
            Assert.That(HlFogRules.FieldEvent, Is.GreaterThan(HlFogRules.FogEvent), "after the fog: the objective is never fogged");
            Assert.That(HlFogRules.FieldEvent, Is.LessThan(50), "before AfterRenderingPostProcessing (550 + 50): the bloom still catches both");
            var fog = System.IO.File.ReadAllText("Assets/Hardlight/Runtime/Feel/HlLookFogPass.cs");
            var field = System.IO.File.ReadAllText("Assets/Hardlight/Runtime/Feel/ZoneFieldPass.cs");
            StringAssert.Contains("BeforeRenderingPostProcessing + HlFogRules.FogEvent;", fog);
            StringAssert.Contains("BeforeRenderingPostProcessing + HlFogRules.FieldEvent;", field);
            StringAssert.Contains("renderPassEvent = Event;", fog); StringAssert.Contains("renderPassEvent = Event;", field);
        }

        // ---- per district (the Undercity visible pass, sub-slice A; kr0 2026-11-22 look Q4 "yes": rain at Undercity night, its own warm low band)

        [Test]
        public void Rain_UndercityAtNightWithTheNewLayer_TypedOverride_NeverOnLow()
        {
            Assert.That(HlFogRules.RainShown(1f, false, false, true, false, false), Is.True, "the Undercity at night rains by default (look undercity on)");
            Assert.That(HlFogRules.RainShown(1f, false, false, false, false, false), Is.False, "look undercity off: today, dry");
            Assert.That(HlFogRules.RainShown(0.2f, false, false, true, false, false), Is.False, "never by day");
            Assert.That(HlFogRules.RainShown(1f, false, false, true, true, false), Is.False, "a typed look rain off wins");
            Assert.That(HlFogRules.RainShown(1f, false, false, false, true, true), Is.True, "a typed look rain on rains anywhere");
            Assert.That(HlFogRules.RainShown(1f, true, false, true, false, false), Is.False, "quality low: dry");
            Assert.That(HlFogRules.RainShown(1f, true, false, true, true, true), Is.False, "quality low beats the override");
            // the per-district rule with undercity false is the old one exactly
            foreach (float t in new[] { 0f, 0.2f, 0.31f, 0.7f, 1f })
                foreach (bool low in new[] { false, true }) foreach (bool fo in new[] { false, true }) foreach (bool set in new[] { false, true }) foreach (bool sw in new[] { false, true })
                    Assert.AreEqual(HlFogRules.RainShown(t, low, fo, set, sw), HlFogRules.RainShown(t, low, fo, false, set, sw));
        }

        [Test]
        public void Fog_UndercityWithTheNewLayer_SwitchAndLowQuality()
        {
            Assert.IsTrue(HlFogRules.FogShown(true, false, false, true));
            Assert.IsFalse(HlFogRules.FogShown(true, false, false, false), "look undercity off: no street fog, as today");
            Assert.IsFalse(HlFogRules.FogShown(false, false, false, true), "look fog off");
            Assert.IsFalse(HlFogRules.FogShown(true, true, false, true), "quality low");
            foreach (bool fs in new[] { false, true }) foreach (bool low in new[] { false, true }) foreach (bool fo in new[] { false, true })
                Assert.AreEqual(HlFogRules.FogShown(fs, low, fo), HlFogRules.FogShown(fs, low, fo, false));
            Assert.IsFalse(HlFogRules.GlowShown(false, false), "the lamp glow stays op 2 only");
        }

        [Test]
        public void UndercityLook_FollowsTheSwitchAndTheDistrict()
        {
            var raid = new Raid(HlTune.Seed, 1, false, HlTune.Seed);
            Assume.That(HlFogRules.IsUndercity(raid), "level 1 is the Undercity");
            Assert.IsTrue(HlFogRules.UndercityLook(raid));
            LookProfile.Set("undercity", false); Assert.IsFalse(HlFogRules.UndercityLook(raid));
            LookProfile.Set("undercity", true); Assert.IsFalse(HlFogRules.UndercityLook(null));
            Assert.IsFalse(HlFogRules.IsFoundry(raid));
        }

        [Test]
        public void Fog_UndercityWarmBandIsTheStallLight_LowerThanOp2_SameCover()
        {
            var uc = HlFogRules.At(1f, 2f, true); var op2 = HlFogRules.At(1f, 2f);
            Assert.AreEqual(op2.Density, uc.Density); Assert.Greater(uc.MaxOpacity, op2.MaxOpacity, "S4: the far city may sink deeper"); Assert.AreEqual(op2.NearCap, uc.NearCap);
            Assert.AreEqual(op2.NearTo, uc.NearTo); Assert.AreEqual(op2.FarFrom, uc.FarFrom); Assert.AreEqual(op2.Start, uc.Start);
            Assert.AreEqual(HlFogRules.UcWarmBelow, uc.WarmBelow); Assert.AreEqual(HlFogRules.UcCoolAbove, uc.CoolAbove);
            Assert.Less(uc.WarmBelow, op2.WarmBelow, "a lower band, under the signs");
            // at night the low colour leans to the stall warm (ffd08a): more green than the sodium band, still warm (red over blue)
            Assert.Greater(uc.ColourLow.g, op2.ColourLow.g - 1e-4f); Assert.Greater(uc.ColourLow.r, uc.ColourLow.b);
            // by day no warmth: the low colour is the high one
            var day = HlFogRules.At(0f, 2f, true);
            Assert.AreEqual(day.Colour.r, day.ColourLow.r, 1e-4f); Assert.AreEqual(day.Colour.b, day.ColourLow.b, 1e-4f);
            // undercity false is At(t, baseY) exactly
            var same = HlFogRules.At(0.6f, 3f, false); var old = HlFogRules.At(0.6f, 3f);
            Assert.AreEqual(old.ColourLow, same.ColourLow); Assert.AreEqual(old.WarmBelow, same.WarmBelow); Assert.AreEqual(old.Density, same.Density);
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
        public void Smog_FogIsOnByDefault_OnAddsDarkFogAndTheDistanceHaze_NearCapKept()
        {
            LookProfile.SetAll(true); Assert.That(LookProfile.Smog, Is.True, "default on (kr0 option A, 2026-11-24)"); LookProfile.Set("smog", false);
            var off = HlFogRules.At(0f, 0f); Assert.That(off.HazeMax, Is.EqualTo(0f));
            Assert.That(off.Density, Is.EqualTo(HlFogRules.Density * HlFogRules.DayShare).Within(1e-7f));
            var offNight = HlFogRules.At(1f, 0f);
            LookProfile.Set("smog", true);
            var on = HlFogRules.At(0f, 0f);
            Assert.That(on.Density, Is.EqualTo(HlFogRules.Density * HlFogRules.SmogDayShare).Within(1e-7f)); Assert.That(on.Density, Is.GreaterThan(off.Density));
            Assert.That(on.HazeMax, Is.EqualTo(0.65f).Within(1e-5f)); Assert.That(on.HazeStart, Is.EqualTo(50f)); Assert.That(on.HazeDensity, Is.GreaterThan(0f));
            Assert.That(on.Colour.r + on.Colour.g + on.Colour.b, Is.LessThan(off.Colour.r + off.Colour.g + off.Colour.b), "a darker, ochre fog colour"); Assert.That(on.Colour.r, Is.GreaterThan(on.Colour.b), "in the horizon colour");
            Assert.That(on.NearCap, Is.EqualTo(off.NearCap), "NearCap kept so units stay readable");
            Assert.That(HlFogRules.HazeAt(on, 30f), Is.EqualTo(0f), "clear to 50 m"); Assert.That(HlFogRules.HazeAt(on, 100f), Is.LessThan(0.18f), "a unit at 100 m keeps its read");
            Assert.That(HlFogRules.HazeAt(on, 1000f), Is.LessThanOrEqualTo(on.HazeMax));
            Assert.That(HlFogRules.CoverAt(on, 6f, 2f, 100f), Is.LessThanOrEqualTo(1f - (1f - on.NearCap) * (1f - HlFogRules.HazeAt(on, 100f)) + 1e-5f), "the street fog still holds NearCap, the haze stacks");
            Assert.That(HlFogRules.At(1f, 0f).HazeMax, Is.EqualTo(0.65f).Within(1e-5f), "the smog night keeps its haze");
            LookProfile.Set("smog", false);
            Assert.That(HlFogRules.At(0f, 0f).Colour, Is.EqualTo(off.Colour)); Assert.That(HlFogRules.At(1f, 0f).Colour, Is.EqualTo(offNight.Colour));
            // the Undercity's own fog is never the smog's
            LookProfile.Set("smog", true);
            var uc = HlFogRules.At(0f, 0f, true); LookProfile.Set("smog", false); var uc0 = HlFogRules.At(0f, 0f, true);
            Assert.That(uc.HazeMax, Is.EqualTo(uc0.HazeMax)); Assert.That(uc.Colour, Is.EqualTo(uc0.Colour)); Assert.That(uc.Density, Is.EqualTo(uc0.Density));
        }

        [Test]
        public void Weather_BuildsOneGlowMesh_UnderTheCap_InOp2Only()
        {
            var d = new District(4, new List<HlEvent>(), ProfileId.FoundryBelt);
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
                    Assert.That(w.GlowMesh.indexFormat, Is.EqualTo(UnityEngine.Rendering.IndexFormat.UInt16), "at most 1,920 vertices");
                    // a pool per lamp, its long axis along the kerb (uv1.x 2: along x, 3: along z)
                    var uv1 = new List<Vector2>(); w.GlowMesh.GetUVs(1, uv1);
                    int pools = 0; foreach (var u in uv1) if (u.x > 1.5f) pools++;
                    Assert.That(pools, Is.EqualTo(n * 4), "four corners of one pool a lamp");
                    w.BuildFor(null); Assert.That(w.GlowMesh, Is.Null); Assert.That(w.GlowCount, Is.EqualTo(0));
                }
                finally { w.FreeMeshes(); Object.DestroyImmediate(go); }
            }
            // the Undercity: lamps and the fog's street height, no glow mesh
            HlFogRules.WebOverride = null;
            var u4 = new District(4, new List<HlEvent>());
            var go2 = new GameObject("weather"); var w2 = go2.AddComponent<HlWeather>();
            try
            {
                w2.Init(null); w2.BuildFor(u4);
                Assert.That(w2.LampCount, Is.GreaterThan(0));
                Assert.That(w2.GlowMesh, Is.Null, "the glow mesh is built in op 2 only"); Assert.That(w2.GlowCount, Is.EqualTo(0));
                float minFoot = float.MaxValue; foreach (var lp in w2.Lamps) minFoot = Mathf.Min(minFoot, lp.Foot.y);
                Assert.That(w2.StreetY, Is.EqualTo(minFoot));
            }
            finally { w2.FreeMeshes(); Object.DestroyImmediate(go2); }
        }

        [Test]
        public void LookFog_AppliesClampedValues_AndHidesWhenNotShown()
        {
            var go = new GameObject("fog"); var f = go.AddComponent<HlLookFog>();
            try
            {
                f.Init(null, null);
                Assert.That(f.Material, Is.Not.Null, "Hardlight/StreetFog resolves");
                f.Apply(1f, true, true, 1f, true);
                Assert.That(f.Shown, Is.True);
                var a = f.Material.GetVector("_HlFogA");
                Assert.That(a.x, Is.EqualTo(HlFogRules.Density).Within(1e-6f)); Assert.That(a.w, Is.EqualTo(HlFogRules.MaxOpacity).Within(1e-6f));
                Assert.That(f.Material.GetVector("_HlGlowB").w, Is.EqualTo(1f), "rain flecks in the cones");
                Assert.That(f.Material.GetVector("_HlGlowA").x, Is.EqualTo(1f));
                HlFogRules.WebOverride = true; f.Apply(1f, true, true, 1f, false);
                Assert.That(f.Material.GetVector("_HlGlowA").y, Is.EqualTo(HlFogRules.HaloRangeWeb)); Assert.That(f.Material.GetVector("_HlGlowB").w, Is.EqualTo(0f));
                Assert.That(f.Material.GetVector("_HlGlowC").z, Is.EqualTo(HlFogRules.ConeGain)); Assert.That(f.Material.GetVector("_HlGlowB").z, Is.EqualTo(HlFogRules.ConeBottomR));
                Assert.That(f.Material.GetVector("_HlGlowD"), Is.EqualTo(new Vector4(HlFogRules.PoolLong * 0.5f, HlFogRules.PoolShort * 0.5f, HlFogRules.PoolGain, HlFogRules.PoolDepth)));
                Assert.That(f.Material.GetVector("_HlGlowE").w, Is.EqualTo(HlFogRules.PoolCover).Within(1e-6f), "the pool's cover share");
                Assert.That(f.Material.GetVector("_HlFogC").x, Is.EqualTo(HlFogRules.NearCap).Within(1e-6f));
                Assert.That(f.Material.GetVector("_HlFogB").z, Is.EqualTo(HlFogRules.WarmBelow)); Assert.That(f.Material.GetVector("_HlFogB").w, Is.EqualTo(HlFogRules.CoolAbove));
                f.Apply(1f, false, true, 1f, false); Assert.That(f.Shown, Is.False);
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

        // ---- fix round W, item d: fog from above (walkthrough 2026-11-21: high views washed pink and lavender, roofs lost their edges)

        [Test]
        public void HighEase_EyeHeightStreet_IsPinned_ExactlyToday()
        {
            // 6 to 12 m over the street (the chase camera, a mech's eye): no ease at all, so the rainy night street keeps its mood
            foreach (float camH in new[] { 0f, 6f, 9f, 12f, HlFogRules.HighFrom })
            {
                Assert.That(HlFogRules.HighEase(camH), Is.EqualTo(0f), "camera " + camH);
                Assert.That(HlFogRules.HighGlobal(HlFogRules.HighEase(camH)), Is.EqualTo(Vector4.zero));
                Assert.That(HlFogRules.FogStretch(HlFogRules.HighEase(camH)), Is.EqualTo(1f));
                foreach (float t in new[] { 0f, 0.5f, 1f })
                {
                    var p = HlFogRules.At(t, 0f); var q = HlFogRules.AtHeight(p, t, camH);
                    Assert.That(q.MaxOpacity, Is.EqualTo(p.MaxOpacity)); Assert.That(q.NearCap, Is.EqualTo(p.NearCap)); Assert.That(q.Colour, Is.EqualTo(p.Colour));
                }
                // the whole night cover (street fog, linear fog, neon haze) within 2 % of today at every sample
                foreach (float sy in new[] { 0f, 2f, 8f, 16f, 30f })
                    foreach (float dist in new[] { 20f, 60f, 100f, 180f, 260f, 400f })
                        Assert.That(HlFogRules.TotalCoverNight(camH, sy, dist), Is.EqualTo(HlFogRules.TotalCoverNight(camH, sy, dist, false)).Within(0.02f), $"cam {camH} sample {sy} m at {dist} m");
            }
            Assert.That(HlFogRules.HighEase(float.NaN), Is.EqualTo(0f));
            Assert.That(HlFogRules.HighFrom, Is.GreaterThan(12f), "eye height is never eased");
        }

        [Test]
        public void HighCamera_RoofsKeepContrast_AndTheHighColourGoesIndigo()
        {
            // a 30 m roof 150 m away seen from 60 m up: covered by at most about 0.35 (plan item 6), and less than before
            float roof = HlFogRules.TotalCoverNight(60f, 30f, 153f), roofOld = HlFogRules.TotalCoverNight(60f, 30f, 153f, false);
            Assert.That(roof, Is.LessThanOrEqualTo(0.35f)); Assert.That(roof, Is.LessThan(roofOld));
            // the walkthrough's high orbit (175 m up, the street 370 m away): today about 0.7 of the pixel is haze, eased at most 0.35
            float orbit = HlFogRules.TotalCoverNight(175f, 0f, 370f), orbitOld = HlFogRules.TotalCoverNight(175f, 0f, 370f, false);
            Debug.Log($"fog from above: roof {roofOld:0.00} -> {roof:0.00}, orbit {orbitOld:0.00} -> {orbit:0.00}");
            Assert.That(orbitOld, Is.GreaterThan(0.6f), "the wash the walkthrough showed");
            Assert.That(orbit, Is.LessThanOrEqualTo(0.35f));
            // never more cover as the camera rises
            float prev = 2f;
            for (float h = 0f; h <= 200f; h += 5f) { float c = HlFogRules.TotalCoverNight(h, 0f, 300f); Assert.That(c, Is.LessThanOrEqualTo(prev + 1e-4f), "camera " + h); prev = c; }
            // the high colour moves off the lavender horizon toward the night sky's indigo (night only: the day keeps its colour)
            var night = HlFogRules.At(1f, 0f); var hi = HlFogRules.AtHeight(night, 1f, 175f);
            var top = HlDayNight.Blend(1f, true).SkyTop; var indigo = new Color(top.r * HlFogRules.FogValue, top.g * HlFogRules.FogValue, top.b * HlFogRules.FogValue);
            float D(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b);
            Assert.That(D(hi.Colour, indigo), Is.LessThan(D(night.Colour, indigo) * 0.5f), "most of the way to indigo");
            Assert.That(hi.Colour.r - hi.Colour.b, Is.LessThan(night.Colour.r - night.Colour.b), "less red over blue: not lavender");
            var day = HlFogRules.At(0f, 0f); Assert.That(HlFogRules.AtHeight(day, 0f, 175f).Colour, Is.EqualTo(day.Colour), "by day the colour stays");
            Assert.That(hi.MaxOpacity, Is.EqualTo(night.MaxOpacity * HlFogRules.HighFogKeep).Within(1e-5f));
            // the A/B: off is today at every height
            HlFogRules.HighEaseOn = false;
            try { Assert.That(HlFogRules.AtHeight(night, 1f, 175f).MaxOpacity, Is.EqualTo(night.MaxOpacity)); }
            finally { HlFogRules.HighEaseOn = true; }
        }

        [Test]
        public void HighEase_Shaders_ReadOneGlobal_NoKeyword()
        {
            var outline = System.IO.File.ReadAllText("Assets/Hardlight/Shaders/HlInkOutline.shader");
            StringAssert.Contains("float4 _HlHighFog;", outline);
            StringAssert.Contains("HlNeonHaze(cd0, wsH.y) * (1.0 - actorNear) * (1.0 - _InkNetsight) * _HlNeon.z * (1.0 - _HlHighFog.x);", outline, "the haze cut");
            StringAssert.Contains("lerp(_InkSkyBottom.rgb + HlNeonLobes(uv) * 0.45, _InkSkyTop.rgb, _HlHighFog.y)", outline, "lavender lobes toward the indigo");
            StringAssert.Contains("* (1.0 - _HlHighFog.z));", outline, "far world lines keep their ink");
            Assert.That(outline, Does.Not.Contain("multi_compile _HL"), "no new keyword");
            var look = System.IO.File.ReadAllText("Assets/Hardlight/Runtime/Feel/HlLook.cs");
            // industrial scale fix pass (2026-11-21): w carries the sky skyline's drop (HlFogRules.SkyDrop), xyz still HighGlobal(e)
            StringAssert.Contains("var hg = HlFogRules.HighGlobal(e); hg.w = drop;", look);
            StringAssert.Contains("Shader.SetGlobalVector(HighFogId, hg);", look);
            var hg = HlFogRules.HighGlobal(1f);
            Assert.That(hg.x, Is.EqualTo(HlFogRules.HighHazeCut)); Assert.That(hg.y, Is.EqualTo(HlFogRules.HighIndigo)); Assert.That(hg.z, Is.EqualTo(HlFogRules.HighLineCut));
            Assert.That(HlFogRules.HighGlobal(float.NaN), Is.EqualTo(Vector4.zero));
        }

        // ---- fix round W, item f: the fog thickens past the map edge

        [Test]
        public void EdgeFog_ZeroInside_RisesPastTheEdge_InTheShaderToo()
        {
            Assert.That(HlFogRules.EdgeCover(300f, 240f, 600f, 480f, 1f), Is.EqualTo(0f), "inside the grid: none");
            Assert.That(HlFogRules.EdgeCover(0f, 0f, 600f, 480f, 1f), Is.EqualTo(0f), "on the edge: none");
            float a = HlFogRules.EdgeCover(-60f, 200f, 600f, 480f, 1f), b = HlFogRules.EdgeCover(-200f, 200f, 600f, 480f, 1f), c = HlFogRules.EdgeCover(-HlFogRules.EdgeSpan, 200f, 600f, 480f, 1f);
            Assert.That(a, Is.GreaterThan(0f)); Assert.That(b, Is.GreaterThan(a)); Assert.That(c, Is.EqualTo(HlFogRules.EdgeMax).Within(1e-5f));
            Assert.That(HlFogRules.EdgeCover(900f, 900f, 600f, 480f, 1f), Is.EqualTo(HlFogRules.EdgeMax).Within(1e-5f), "corner, far out");
            Assert.That(HlFogRules.EdgeCover(-300f, 200f, 600f, 480f, 0f), Is.EqualTo(HlFogRules.EdgeMax * HlFogRules.EdgeDayShare).Within(1e-5f), "lighter by day");
            Assert.That(HlFogRules.EdgeMax, Is.LessThan(HlFogRules.MaxOpacity + 0.01f), "never a wall of fog");
            var src = System.IO.File.ReadAllText("Assets/Hardlight/Shaders/HlStreetFog.shader");
            StringAssert.Contains("float2 ex = max(max(_HlFogD.xy - wp.xz, wp.xz - _HlFogD.zw), 0.0);", src);
            StringAssert.Contains("a = max(a, _HlFogE.y * eu * eu * (3.0 - 2.0 * eu));", src);
            // slice C fix pass: the warm low layer is the grid's (its lamps); past the edge it fades with the edge distance, so the ground in
            // front of the furnace works is the cool horizon, not maroon
            Assert.That(HlFogRules.WarmPastEdge(1f, 300f, 240f, 600f, 480f), Is.EqualTo(1f), "inside the grid: as before");
            Assert.That(HlFogRules.WarmPastEdge(1f, -150f, 400f, 600f, 480f), Is.EqualTo(0.5f).Within(1e-5f), "half way out");
            Assert.That(HlFogRules.WarmPastEdge(1f, -HlFogRules.EdgeSpan - 50f, 400f, 600f, 480f), Is.EqualTo(0f), "the works' far side: cool");
            StringAssert.Contains("(1.0 - smoothstep(_HlFogB.z, _HlFogB.w, y1)) * (1.0 - eu)", src, "the shader's twin");
            Assert.That(src.IndexOf("float eu = "), Is.LessThan(src.IndexOf("* (1.0 - eu)")), "eu is computed before the colour reads it");
            // with no raid (a test, a menu) the edge term is off
            var go = new GameObject("fog"); var f = go.AddComponent<HlLookFog>();
            try
            {
                f.Init(null, null); f.Apply(1f, true, true, 1f, false);
                Assert.That(f.Material.GetVector("_HlFogE").y, Is.EqualTo(0f));
                Assert.That(f.Outskirts, Is.Not.Null, "the outskirts are mounted with the fog");
            }
            finally { if (f.Material != null) Object.DestroyImmediate(f.Material); Object.DestroyImmediate(go); }
        }
    }
}
