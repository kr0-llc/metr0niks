using System.Collections.Generic;
using System.IO;
using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Day to night, the look half (BOARD.md, Juggernaut plan items 7, 8 and 10; tech-artist lights review 2026-11-14): HlDayNight.Blend and its
    // schedules, the driver (a raid starts in day, the menus show day), the light budget (none in day, at most 12 spill, 6 pool and 4 lamps at night),
    // the fade-swap, the rain switch, and that `look night off` leaves no residue. Look only. The sim half (Raid.NightBlend) is HardlightDayNightTests.
    public class HardlightDayNightLookTests
    {
        [SetUp] public void On() => LookProfile.SetAll(true);
        [TearDown] public void Off() => LookProfile.SetAll(true);

        // ---- Blend

        [Test]
        public void Blend_EndsAreTheDayAndNightSetsExactly()
        {
            Assert.That(HlDayNight.Blend(0f), Is.EqualTo(HlLook.Day));
            Assert.That(HlDayNight.Blend(1f), Is.EqualTo(HlLook.Night));
            Assert.That(HlDayNight.Blend(-3f), Is.EqualTo(HlLook.Day), "clamped");
            Assert.That(HlDayNight.Blend(7f), Is.EqualTo(HlLook.Night), "clamped");
            Assert.That(HlDayNight.Blend(float.NaN), Is.EqualTo(HlLook.Day), "NaN is day");
            var d = HlLook.Day;   // today's `look night off` values, InkGrade's v2 grade
            Assert.That(d.FogColor, Is.EqualTo(new Color(0.43f, 0.47f, 0.63f))); Assert.That(d.KeyIntensity, Is.EqualTo(1.2f)); Assert.That(d.Lobes, Is.EqualTo(0f));
            Assert.That(d.LutWeight, Is.EqualTo(0f)); Assert.That(d.Saturation, Is.EqualTo(0f));
            Assert.That(d.BloomThreshold, Is.EqualTo(1.0f)); Assert.That(d.BloomIntensity, Is.EqualTo(0.7f)); Assert.That(d.BloomTint, Is.EqualTo(new Color(1f, 0.82f, 0.95f)));
            Assert.That(HlLook.Night.LutWeight, Is.EqualTo(0.5f)); Assert.That(HlLook.Night.BloomThreshold, Is.EqualTo(1.1f));
        }

        // ---- fix round W, item e: the Foundry's day (walkthrough and final captures: the day pass read as night blue, many windows lit)

        static float Luma(Color c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;

        [Test]
        public void FoundryDay_IsItsOwnDayKey_TheUndercityKeepsDay()
        {
            LookProfile.Set("smog", false);   // the Foundry day key as before; smog is the default since 2026-11-24
            Assert.That(HlDayNight.Blend(0f, true), Is.EqualTo(HlDayNight.FoundryDay));
            Assert.That(HlDayNight.Blend(0f, false), Is.EqualTo(HlLook.Day), "the Undercity's day unchanged");
            Assert.That(HlDayNight.Blend(1f, true), Is.EqualTo(HlLook.Night), "night is shared");
            Assert.That(HlDayNight.Blend(0.5f, true), Is.EqualTo(HlDayNight.Blend(0.5f, false)), "dusk is shared");
            HlDayNight.FoundryDayOn = false;
            try { Assert.That(HlDayNight.Blend(0f, true), Is.EqualTo(HlLook.Day), "the A/B: off is the day before fix round W"); }
            finally { HlDayNight.FoundryDayOn = true; }
            // continuous from the Foundry day into the dusk: no step between 0 and a hair over it
            var a = HlDayNight.Blend(0f, true); var b = HlDayNight.Blend(0.002f, true);
            Assert.That(Mathf.Abs(a.KeyIntensity - b.KeyIntensity), Is.LessThan(0.01f)); Assert.That(Mathf.Abs(Luma(a.SkyBottom) - Luma(b.SkyBottom)), Is.LessThan(0.01f));
            StringAssert.Contains("HlDayNight.Blend(t, foundryNow, ucNow)", File.ReadAllText("Assets/Hardlight/Runtime/Feel/HlLook.cs"), "the look asks for the district's day key");
        }

        // ---- the Foundry smog day (S1/F1, `look smog`, default OFF)

        [Test]
        public void Smog_IsOnByDefault_AndOffIsTodaysFoundryExactly()
        {
            Assert.That(LookProfile.Smog, Is.True, "default on (kr0 option A, 2026-11-24)");
            Assert.That(LookProfile.Get("smog"), Is.True);
            Assert.That(HlDayNight.SmogFor(true, false), Is.True, "the Foundry defaults to the smog day");
            Assert.That(HlDayNight.SmogFor(false, false), Is.False, "other districts never");
            LookProfile.Set("smog", false);
            Assert.That(LookProfile.Smog, Is.False, "look smog off restores the old look");
            foreach (float t in new[] { 0f, 0.2f, 0.5f, 0.8f, 1f })
            {
                Assert.That(HlDayNight.Blend(t, true), Is.EqualTo(HlDayNight.Blend(t, true, false)));
                Assert.That(HlDayNight.SmogFor(true, false), Is.False);
            }
            Assert.That(HlDayNight.Blend(0f, true), Is.EqualTo(HlDayNight.FoundryDay), "the Foundry day key as before");
            Assert.That(HlDayNight.Blend(1f, true), Is.EqualTo(HlLook.Night), "the shared night as before");
            Assert.That(HlDayNight.Blend(0.5f, true), Is.EqualTo(HlDayNight.Blend(0.5f, false)), "dusk shared as before");
            Assert.That(HlDayNight.DaySkyWeight(0f, false), Is.EqualTo(1f), "cumulus and sun on");
            Assert.That(HlFogRules.At(0f, 0f).HazeMax, Is.EqualTo(0f), "no distance haze on the Foundry today");
            Assert.That(HlFogRules.At(0f, 0f).Density, Is.EqualTo(HlFogRules.Density * HlFogRules.DayShare).Within(1e-7f));
        }

        [Test]
        public void Smog_On_InTheFoundry_IsDarkerAndWarmHorizon_NoCloudsNoLobes()
        {
            LookProfile.Set("smog", true);
            Assert.That(LookProfile.Smog, Is.True);
            var s = HlDayNight.Blend(0f, true); var f = HlDayNight.FoundryDay;
            Assert.That(s, Is.EqualTo(HlDayNight.SmogDay));
            Assert.That(s.KeyIntensity, Is.EqualTo(0.7f).Within(1e-4f)); Assert.That(s.KeyIntensity, Is.LessThan(f.KeyIntensity));
            Assert.That(Luma(s.SkyTop), Is.LessThan(Luma(f.SkyTop) * 0.5f)); Assert.That(Luma(s.SkyBottom), Is.LessThan(Luma(f.SkyBottom) * 0.6f));
            Assert.That(s.SkyBottom.r, Is.GreaterThan(s.SkyBottom.b), "a sodium-brown horizon"); Assert.That(s.SkyTop.b, Is.GreaterThanOrEqualTo(s.SkyTop.r), "a steel-teal top");
            Assert.That(s.Ambient.r, Is.LessThan(f.Ambient.r)); Assert.That(s.Grade.z, Is.EqualTo(0.85f)); Assert.That(s.Grade.w, Is.EqualTo(0.03f));
            Assert.That(Luma(s.FogColor), Is.LessThan(Luma(f.FogColor)), "a dark fog");
            Assert.That(s.PostExposure, Is.LessThan(0f), "the flat look has no grade: the Volume carries the gain");
            Assert.That(HlDayNight.DaySkyWeight(0f, true), Is.EqualTo(0f), "no cumulus, no sun disc");
            var n = HlDayNight.Blend(1f, true);
            Assert.That(n, Is.EqualTo(HlDayNight.SmogNight)); Assert.That(n.Lobes, Is.EqualTo(0f), "no crew pink or cyan in the State's sky");
            Assert.That(Luma(n.SkyTop), Is.LessThan(0.06f)); Assert.That(n.SkyBottom.r, Is.GreaterThan(n.SkyBottom.b), "sodium-brown horizon at night");
            Assert.That(Luma(n.Background), Is.LessThan(Luma(HlLook.Night.Background)), "near black");
            var m = HlDayNight.Blend(0.5f, true); Assert.That(m.Lobes, Is.EqualTo(0f)); Assert.That(m.SkyBottom.r, Is.GreaterThan(m.SkyBottom.b), "no pink dusk under the smog");
            // continuous: no step at either end
            var a = HlDayNight.Blend(0f, true); var b = HlDayNight.Blend(0.002f, true);
            Assert.That(Mathf.Abs(a.KeyIntensity - b.KeyIntensity), Is.LessThan(0.01f)); Assert.That(Mathf.Abs(Luma(a.SkyBottom) - Luma(b.SkyBottom)), Is.LessThan(0.01f));
        }

        [Test]
        public void Smog_Volume_NeutralSplitToningAndLowerSaturation_OffLeavesBothAsToday()
        {
            var vol = HlNeonPost.VolumeForTests(1.0f, 0.7f, 0.55f, Color.white);
            var post = new HlNeonPost();
            try
            {
                var before = HlNeonPost.ReadForTests(vol);   // InkVolumeFactory's own: violet shadows
                post.ApplyForTests(vol, HlDayNight.FoundryDay, 0f, false);
                var off = HlNeonPost.ReadForTests(vol);
                Assert.That(off.Saturation, Is.EqualTo(0f), "smog off: the saturation the caller gave");
                Assert.That(off.SplitShadows, Is.EqualTo(before.SplitShadows), "smog off: the Volume's split toning as today");
                Assert.That(off.SplitBalance, Is.EqualTo(before.SplitBalance));
                post.ApplyForTests(vol, HlDayNight.SmogDay, 0f, true);
                var on = HlNeonPost.ReadForTests(vol);
                Assert.That(on.Saturation, Is.InRange(-30f, -20f)); Assert.That(on.Saturation, Is.EqualTo(HlDayNight.SmogSaturation));
                Assert.That(on.SplitShadows, Is.EqualTo(HlDayNight.SmogShadows)); Assert.That(on.SplitBalance, Is.EqualTo(0f));
                Assert.That(Mathf.Abs(on.SplitShadows.b - on.SplitShadows.r), Is.LessThan(0.05f), "neutral, not violet");
                Assert.That(Mathf.Abs(on.SplitHighlights.b - on.SplitHighlights.r), Is.LessThan(0.08f));
                Assert.That(Mathf.Abs(before.SplitShadows.b - before.SplitShadows.r), Is.GreaterThan(0.1f), "the Volume's own is violet (so the test means something)");
                post.ApplyForTests(vol, HlDayNight.FoundryDay, 0f, false);   // back off: both as today
                var back = HlNeonPost.ReadForTests(vol);
                Assert.That(back.Saturation, Is.EqualTo(0f)); Assert.That(back.SplitShadows, Is.EqualTo(before.SplitShadows));
            }
            finally { post.ReleaseForTests(vol); HlNeonPost.FreeVolumeForTests(vol); }
            Assert.That(HlDayNight.VolumeSaturation(false, -18f), Is.EqualTo(-18f)); Assert.That(HlDayNight.VolumeSaturation(true, -18f), Is.EqualTo(-25f));
        }

        [Test]
        public void Smog_OtherDistricts_AreNeverTouched()
        {
            var uc = new[] { HlDayNight.Blend(0f, false), HlDayNight.Blend(0.5f, false), HlDayNight.Blend(1f, false), HlDayNight.Blend(0f, false, true), HlDayNight.Blend(1f, false, true), HlDayNight.Blend(0.3f, false, true) };
            LookProfile.Set("smog", true);
            var uc2 = new[] { HlDayNight.Blend(0f, false), HlDayNight.Blend(0.5f, false), HlDayNight.Blend(1f, false), HlDayNight.Blend(0f, false, true), HlDayNight.Blend(1f, false, true), HlDayNight.Blend(0.3f, false, true) };
            for (int i = 0; i < uc.Length; i++) Assert.That(uc2[i], Is.EqualTo(uc[i]), "key " + i);
            Assert.That(HlDayNight.SmogFor(false, false), Is.False); Assert.That(HlDayNight.SmogFor(true, true), Is.False, "the Undercity look wins");
            Assert.That(HlDayNight.Blend(0f, false), Is.EqualTo(HlLook.Day)); Assert.That(HlDayNight.Blend(1f, false), Is.EqualTo(HlLook.Night));
            Assert.That(HlDayNight.DaySkyWeight(0f, HlDayNight.SmogFor(false, false)), Is.EqualTo(1f));
            LookProfile.SetAll(false); Assert.That(LookProfile.Smog, Is.False, "look old turns it off");
            LookProfile.Set("smog", false); LookProfile.SetAll(true); Assert.That(LookProfile.Smog, Is.True, "look new restores the default (on)");
            StringAssert.Contains(" smog on", LookProfile.Describe());
        }

        [Test]
        public void FoundryDay_ReadsAsAnOvercastDay_NotNightBlue()
        {
            var f = HlDayNight.FoundryDay; var d = HlLook.Day; var n = HlLook.Night;
            // overcast: a pale grey horizon and a sky top with only a little blue
            Assert.That(Luma(f.SkyBottom), Is.GreaterThan(0.8f)); Assert.That(f.SkyBottom.b - f.SkyBottom.r, Is.LessThan(0.05f), "a grey horizon, not blue");
            Assert.That(f.SkyTop.b - f.SkyTop.r, Is.LessThan(d.SkyTop.b - d.SkyTop.r), "a greyer sky top than the clear day");
            // light, not night blue: shadows neutral (less blue lean than Day's), ambient and background lighter than Day's, a warm-white key
            Assert.That(f.ShadowTint.b - f.ShadowTint.r, Is.LessThan(d.ShadowTint.b - d.ShadowTint.r)); Assert.That(f.ShadowTint.b - f.ShadowTint.r, Is.LessThanOrEqualTo(0.05f));
            Assert.That(Luma(f.ShadowTint), Is.GreaterThanOrEqualTo(Luma(d.ShadowTint)));
            Assert.That(Luma(f.Ambient), Is.GreaterThan(Luma(d.Ambient))); Assert.That(Luma(f.Background), Is.GreaterThan(Luma(d.Background)));
            Assert.That(f.FogColor.b - f.FogColor.r, Is.LessThan(d.FogColor.b - d.FogColor.r), "a grey haze, not a blue one");
            Assert.That(f.Key.r, Is.GreaterThanOrEqualTo(f.Key.b), "warm-white key"); Assert.That(f.KeyIntensity, Is.GreaterThanOrEqualTo(1f));
            Assert.That(f.Grade.z, Is.GreaterThanOrEqualTo(d.Grade.z)); Assert.That(f.Grade.w, Is.GreaterThanOrEqualTo(d.Grade.w)); Assert.That(f.Grade.y, Is.LessThanOrEqualTo(d.Grade.y), "a touch less saturated: overcast");
            Assert.That(Luma(f.Background) - Luma(n.Background), Is.GreaterThan(0.4f), "day and night read apart at a glance");
            // the post is the day's (no LUT, no neon bloom by day); no neon lobes
            Assert.That(f.LutWeight, Is.EqualTo(0f)); Assert.That(f.Lobes, Is.EqualTo(0f)); Assert.That(f.BloomThreshold, Is.EqualTo(d.BloomThreshold));
            // the street fog's day colour follows the Foundry key: grey, not blue
            var fog = HlFogRules.At(0f, 0f); Assert.That(fog.Colour.b - fog.Colour.r, Is.LessThan(0.05f));
        }

        [Test]
        public void KitPanes_ByDay_LightTheDayShare_AndGlowFarLess()
        {
            // the day share is KitPlan's 16 % of rolls; by day a lit pane glows at KitWinDayGain, so a facade's mean window glow by day is
            // under a tenth of the night's (the walkthrough's day pass read as lit windows)
            float day = 0f, night = 0f;
            for (int r = 0; r < 100; r++)
            {
                byte a = HlLook.KitRollAlpha(r);
                day += HlLook.KitWindowOn(a, HlDayNight.Windows(0f)) * HlLook.KitGlowGain(HlDayNight.Windows(0f), a);
                night += HlLook.KitWindowOn(a, HlDayNight.Windows(1f)) * HlLook.KitGlowGain(HlDayNight.Windows(1f), a);
            }
            Assert.That(HlDayNight.Windows(0f), Is.EqualTo(0f), "look night 0 writes no window schedule (_HlNeon.x 0)");
            Assert.That(day / 100f, Is.EqualTo(0.16f * HlLook.KitWinDayGain).Within(1e-4f));
            Assert.That(day / night, Is.LessThan(0.1f));
            // the furnace band (always lit, amber) by day at KitBandDayGain; the north-light heads at KitNorthGain of the night's glow
            Assert.That(HlLook.KitGlowGain(0f, HlLook.KitAlwaysLit, true), Is.LessThan(HlLook.KitGlowGain(1f, HlLook.KitAlwaysLit, true) * 0.5f));
            Assert.That(HlLook.KitGlowGain(1f, HlLook.KitRollAlpha(20), true, true), Is.EqualTo(HlLook.KitWinNightGain * HlLook.KitNorthGain).Within(1e-5f));
        }

        [Test]
        public void Blend_DuskIsARealKeyBetweenThem()
        {
            var m = HlDayNight.Blend(0.5f);
            Assert.That(m.Key, Is.EqualTo(HlDayNight.Dusk.Key)); Assert.That(m.KeyIntensity, Is.EqualTo(HlDayNight.Dusk.KeyIntensity));
            Assert.That(m.SkyBottom, Is.EqualTo(HlDayNight.Dusk.SkyBottom)); Assert.That(m.FogColor, Is.EqualTo(HlDayNight.Dusk.FogColor));
            Assert.That(m.Key.r, Is.GreaterThan(m.Key.b + 0.2f), "a warm key at dusk, not grey");
            Assert.That(m.SkyBottom.r, Is.GreaterThan(m.SkyBottom.g), "a pink horizon");
            Assert.That(HlDayNight.Dusk.KeyIntensity, Is.InRange(HlLook.Night.KeyIntensity, HlLook.Day.KeyIntensity));
        }

        [Test]
        public void Blend_IsMonotoneOnTheChannelsThatHaveADirection()
        {
            var prev = HlDayNight.Blend(0f);
            for (int i = 1; i <= 1000; i++)
            {
                var v = HlDayNight.Blend(i / 1000f);
                Assert.That(v.KeyIntensity, Is.LessThanOrEqualTo(prev.KeyIntensity + 1e-6f), "key dims at " + i);
                Assert.That(v.Lobes, Is.GreaterThanOrEqualTo(prev.Lobes - 1e-6f));
                Assert.That(v.Saturation, Is.LessThanOrEqualTo(prev.Saturation + 1e-6f));
                Assert.That(v.LutWeight, Is.GreaterThanOrEqualTo(prev.LutWeight - 1e-6f));
                Assert.That(v.BloomThreshold, Is.GreaterThanOrEqualTo(prev.BloomThreshold - 1e-6f));
                Assert.That(v.FogStart, Is.LessThanOrEqualTo(prev.FogStart + 1e-4f)); Assert.That(v.FogEnd, Is.LessThanOrEqualTo(prev.FogEnd + 1e-4f));
                Assert.That(v.PaperTint, Is.LessThanOrEqualTo(prev.PaperTint + 1e-6f));
                Assert.That(v.SkyTop.grayscale, Is.LessThanOrEqualTo(prev.SkyTop.grayscale + 1e-5f));
                prev = v;
            }
        }

        // The schedule in seconds against the sim's ease-out blend: lamps come on at 4 to 8 s, signs after them, the windows are all lit by 30 s.
        [Test]
        public void Schedules_FollowTheEaseOut_LampsFirst_WindowsBy30s()
        {
            static float At(float sec) { float u = 1f - sec / HlTune.NightTime; return 1f - u * u; }
            Assert.That(HlDayNight.Lamps(At(2f)), Is.EqualTo(0f), "the landing is still day for the lamps");
            Assert.That(HlDayNight.Lamps(At(4f)), Is.GreaterThan(0f)); Assert.That(HlDayNight.Lamps(At(8f)), Is.GreaterThan(0.5f)); Assert.That(HlDayNight.Lamps(At(13f)), Is.EqualTo(1f));
            Assert.That(HlDayNight.Signs(At(4f)), Is.EqualTo(0f)); Assert.That(HlDayNight.Signs(At(8f)), Is.GreaterThan(0f)); Assert.That(HlDayNight.Signs(At(20f)), Is.EqualTo(1f));
            Assert.That(HlDayNight.Windows(At(8f)), Is.EqualTo(0f)); Assert.That(HlDayNight.Windows(At(30f)), Is.EqualTo(1f).Within(1e-4f), "every window is lit by 30 s");
            Assert.That(HlDayNight.Lamps(At(8f)), Is.GreaterThan(HlDayNight.Signs(At(8f))).And.GreaterThan(HlDayNight.Windows(At(8f))), "lamps, then signs, then windows");
        }

        // The sim's blend moves by at most 1.5 / 2700 per tick (an ease-out over 45 s at 60 Hz: 2 / 2700 at most); no channel may jump by more than a hair in one tick.
        [Test]
        public void Blend_HasNoJumpBetweenConsecutiveTicks()
        {
            const float Jump = 0.004f;
            var prev = HlDayNight.Blend(0f);
            float worst = 0f;
            for (int tick = 1; tick <= 2700; tick++)
            {
                float x = tick / 2700f, t = 1f - (1f - x) * (1f - x);   // Raid.NightBlend
                var v = HlDayNight.Blend(t);
                float[] diffs =
                {
                    Mathf.Abs(v.KeyIntensity - prev.KeyIntensity), Mathf.Abs(v.Lobes - prev.Lobes), Mathf.Abs(v.FogStart - prev.FogStart) / 100f, Mathf.Abs(v.FogEnd - prev.FogEnd) / 100f,
                    Mathf.Abs(v.Saturation - prev.Saturation) / 20f, Mathf.Abs(v.LutWeight - prev.LutWeight), Mathf.Abs(v.BloomIntensity - prev.BloomIntensity),
                    Mathf.Abs(v.SkyTop.r - prev.SkyTop.r), Mathf.Abs(v.SkyBottom.g - prev.SkyBottom.g), Mathf.Abs(v.Key.b - prev.Key.b), Mathf.Abs(v.FogColor.b - prev.FogColor.b),
                    Mathf.Abs(v.Ambient.b - prev.Ambient.b), Mathf.Abs(v.Grade.z - prev.Grade.z), Mathf.Abs(v.ShadowTint.g - prev.ShadowTint.g), Mathf.Abs(v.Background.b - prev.Background.b),
                };
                foreach (var df in diffs) worst = Mathf.Max(worst, df);
                prev = v;
            }
            Assert.That(worst, Is.LessThan(Jump), "the largest one-tick step of any channel");
            Assert.That(prev, Is.EqualTo(HlLook.Night), "and it ends on the night set");
        }

        // ---- schedules

        static float FirstAbove(System.Func<float, float> f, float level) { for (int i = 0; i <= 1000; i++) if (f(i / 1000f) > level) return i / 1000f; return 2f; }
        static float FirstFull(System.Func<float, float> f) { for (int i = 0; i <= 1000; i++) if (f(i / 1000f) >= 0.999f) return i / 1000f; return 2f; }

        [Test]
        public void Schedules_LampsThenSignsThenWindowsThenSpill()
        {
            float lamp = FirstAbove(HlDayNight.Lamps, 0.02f), sign = FirstAbove(HlDayNight.Signs, 0.02f), win = FirstAbove(HlDayNight.Windows, 0.02f), spill = FirstAbove(HlDayNight.Spill, 0.02f);
            Assert.That(lamp, Is.LessThan(sign)); Assert.That(sign, Is.LessThan(win)); Assert.That(win, Is.LessThan(spill));
            Assert.That(FirstFull(HlDayNight.Lamps), Is.LessThan(FirstFull(HlDayNight.Signs)));
            Assert.That(FirstFull(HlDayNight.Signs), Is.LessThan(FirstFull(HlDayNight.Windows)));
            Assert.That(HlDayNight.LampOn, Is.EqualTo(0.15f)); Assert.That(HlDayNight.LampFull, Is.EqualTo(0.45f));
            Assert.That(HlDayNight.SignOn, Is.EqualTo(0.25f)); Assert.That(HlDayNight.SignFull, Is.EqualTo(0.65f));
            Assert.That(HlDayNight.WindowOn, Is.EqualTo(0.40f)); Assert.That(HlDayNight.WindowFull, Is.EqualTo(0.85f));
            Assert.That(HlDayNight.SpillOn, Is.EqualTo(0.5f)); Assert.That(HlDayNight.SpillFull, Is.EqualTo(1f));
            foreach (var f in new System.Func<float, float>[] { HlDayNight.Lamps, HlDayNight.Signs, HlDayNight.Windows, HlDayNight.Spill, HlDayNight.Post })
            {
                Assert.That(f(0f), Is.EqualTo(0f)); Assert.That(f(1f), Is.EqualTo(1f));
                float prev = 0f; for (int i = 0; i <= 200; i++) { float v = f(i / 200f); Assert.That(v, Is.GreaterThanOrEqualTo(prev)); prev = v; }
            }
            Assert.That(HlDayNight.CullBelow, Is.EqualTo(0.15f));
            Assert.That(HlDayNight.Lamps(HlDayNight.CullBelow), Is.EqualTo(0f), "no light under 0.15");
        }

        [Test]
        public void Rooms_LightOneByOne_ByTheSeedHash_AndTwoMachinesAgree()
        {
            var a = new Raid(4242, 2, false); var b = new Raid(4242, 2, false);
            uint sa = HlLook.WinSeedFor(a), sb = HlLook.WinSeedFor(b);
            Assert.That(sb, Is.EqualTo(sa));
            // the same Tick on both machines, the same blend
            a.ActivatedAt = a.Tick; b.ActivatedAt = b.Tick;
            for (int i = 0; i < 700; i++) { a.Step(new PilotInput[2]); b.Step(new PilotInput[2]); }   // 11.7 s: blend 0.45 on the ease-out, windows part-way
            Assert.That(a.NightBlend, Is.EqualTo(b.NightBlend)); Assert.That(a.NightBlend, Is.InRange(0.3f, 0.7f), "mid-blend");
            float wa = HlDayNight.Windows(a.NightBlend), wb = HlDayNight.Windows(b.NightBlend);
            int lit = 0, dark = 0, total = 0;
            for (int row = 0; row < 12; row++)
                for (int x = -30; x < 30; x++)
                {
                    var ga = HlNeonMath.WindowGlowAt(sa, row, x, wa); var gb = HlNeonMath.WindowGlowAt(sb, row, x, wb);
                    Assert.That(ga, Is.EqualTo(gb), "same room, same glow");
                    if (!HlNeonMath.WindowLit(sa, row, x)) continue;
                    total++; if (ga.r + ga.g + ga.b > 0.01f) lit++; else dark++;
                }
            Assert.That(lit, Is.GreaterThan(0)); Assert.That(dark, Is.GreaterThan(0), "mid-blend only some rooms are lit");
            // as the schedule runs 0 to 1 the lit count grows one room at a time, from none to every room of the seed
            int prevLit = 0, maxStep = 0;
            for (int i = 0; i <= 200; i++)
            {
                float w = i / 200f; int n = 0;
                for (int row = 0; row < 12; row++) for (int x = -30; x < 30; x++) { var g = HlNeonMath.WindowGlowAt(sa, row, x, w); if (g.r + g.g + g.b > 0.01f) n++; }
                Assert.That(n, Is.GreaterThanOrEqualTo(prevLit), "never a room going dark as the night comes");
                maxStep = Mathf.Max(maxStep, n - prevLit); prevLit = n;
                if (i == 0) Assert.That(n, Is.EqualTo(0), "no window at t = 0");
            }
            Assert.That(prevLit, Is.EqualTo(total), "all rooms by the end");
            Assert.That(maxStep, Is.LessThan(total / 6), "no pop: at most a sixth of the rooms switch in one 1/200 step of the schedule");
            Assert.That(HlNeonMath.WindowGlowAt(sa, 0, 0, 1f), Is.EqualTo(HlNeonMath.WindowGlow(sa, 0, 0)), "full schedule = the round 1 glow");
        }

        [Test]
        public void Shaders_MirrorTheRoomSchedule()
        {
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            var lit = File.ReadAllText("Assets/Hardlight/Shaders/HlInkLit.shader");
            StringAssert.Contains("(float)((hr >> 16u) & 255u) / 255.0", lit);
            StringAssert.Contains("smoothstep(rs * " + HlDayNight.RoomSpread.ToString("0.00", inv) + ", rs * " + HlDayNight.RoomSpread.ToString("0.00", inv) + " + " + HlDayNight.RoomRamp.ToString("0.00", inv) + ", wt)", lit);
            StringAssert.Contains("(1.0 - smoothstep(0.0, " + HlDayNight.DayCellsGoneAt.ToString("0.0", inv) + ", _HlNeon.x))", lit);
            Assert.That(lit, Does.Not.Contain("_HlNeon.x > 0.5"), "no step on the window flag");
            var outline = File.ReadAllText("Assets/Hardlight/Shaders/HlInkOutline.shader");
            Assert.That(outline, Does.Not.Contain("_HlNeon.x > 0.5"), "no step on the grade or the haze");
            StringAssert.Contains("_HlNeon.z", outline); StringAssert.Contains("_HlNeon.y < 0.999", outline);
        }

        // ---- the driver

        [Test]
        public void Driver_ARaidStartsInDay_MenusShowDay_SwitchesOverride()
        {
            var old = new Raid(4242, 2, false); old.ActivatedAt = old.Tick;
            for (int i = 0; i < 2800; i++) old.Step(new PilotInput[2]);
            Assert.That(old.NightBlend, Is.EqualTo(1f), "the last raid ended in night");
            var next = new Raid(4242, 2, false);
            Assert.That(next.NightBlend, Is.EqualTo(0f), "a new raid starts in day");
            Assert.That(HlDayNight.Target(NightMode.Auto, 0f, next.NightBlend, false), Is.EqualTo(0f));
            Assert.That(HlDayNight.Target(NightMode.Auto, 0f, old.NightBlend, false), Is.EqualTo(1f));
            Assert.That(HlDayNight.Target(NightMode.Auto, 0f, 1f, true), Is.EqualTo(0f), "title, garage, briefing: day whatever the last raid reached");
            Assert.That(HlDayNight.Target(NightMode.On, 0f, 0f, true), Is.EqualTo(1f)); Assert.That(HlDayNight.Target(NightMode.Off, 0f, 1f, false), Is.EqualTo(0f));
            Assert.That(HlDayNight.Target(NightMode.Fixed, 0.25f, 1f, false), Is.EqualTo(0.25f));
            var go = new GameObject("look"); var look = go.AddComponent<HlLook>();
            try
            {
                Assert.That(look.DriverT(), Is.EqualTo(0f), "no runner, no raid: day");
                LookProfile.SetNight(NightMode.On); Assert.That(look.DriverT(), Is.EqualTo(1f));
                LookProfile.SetNight("0.25"); Assert.That(look.DriverT(), Is.EqualTo(0.25f)); StringAssert.Contains("night 0.25", LookProfile.Describe());
                LookProfile.SetNight("auto"); Assert.That(LookProfile.NightSwitch, Is.EqualTo(NightMode.Auto)); StringAssert.Contains("night auto", LookProfile.Describe());
                Assert.Throws<System.ArgumentException>(() => LookProfile.SetNight("dusk"));
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void NightOff_LeavesNoResidueFromANightBlend()
        {
            var inkTint = new Color(1f, 0.82f, 0.95f);
            var vol = HlNeonPost.VolumeForTests(1.0f, 0.7f, 0.55f, inkTint);
            var lg = new GameObject("key"); var key = lg.AddComponent<Light>(); key.type = LightType.Directional;
            var go = new GameObject("look"); var look = go.AddComponent<HlLook>();
            var fog = RenderSettings.fogColor; var amb = RenderSettings.ambientLight;
            try
            {
                look.ApplyAt(0f, true);
                var day = HlNeonPost.ReadForTests(vol); var dayKey = key.intensity; var dayFog = RenderSettings.fogColor; var dayAmb = RenderSettings.ambientLight;
                foreach (float t in new[] { 0.2f, 0.6f, 1f, 0.45f }) look.ApplyAt(t, false);   // the whole night, in both directions
                look.ApplyAt(1f, false);
                Assert.That(HlNeonPost.ReadForTests(vol).HasLut, Is.True, "night: the LUT runs");
                look.ApplyAt(0f, false);
                var after = HlNeonPost.ReadForTests(vol);
                Assert.That(after.Threshold, Is.EqualTo(day.Threshold)); Assert.That(after.Intensity, Is.EqualTo(day.Intensity)); Assert.That(after.Scatter, Is.EqualTo(day.Scatter));
                Assert.That(after.Tint, Is.EqualTo(day.Tint)); Assert.That(after.Hq, Is.EqualTo(day.Hq)); Assert.That(after.Saturation, Is.EqualTo(day.Saturation));
                Assert.That(after.HasLut, Is.False, "no LUT"); Assert.That(after.LutContribution, Is.EqualTo(0f));
                Assert.That(key.intensity, Is.EqualTo(dayKey)); Assert.That(key.color, Is.EqualTo(HlLook.Day.Key));
                Assert.That(RenderSettings.fogColor, Is.EqualTo(dayFog)); Assert.That(RenderSettings.ambientLight, Is.EqualTo(dayAmb));
                Assert.That(Shader.GetGlobalVector("_HlNeon"), Is.EqualTo(new Vector4(0f, 1f, 0f, 0f)));
                Assert.That(Shader.GetGlobalVector("_HlGrade"), Is.EqualTo(HlLook.Day.Grade));
                // a mid-blend bloom is never read as the original: write mid, write day, the day endpoint is exact
                look.ApplyAt(0.55f, false); look.ApplyAt(0f, false);
                Assert.That(HlNeonPost.ReadForTests(vol).Threshold, Is.EqualTo(1.0f));
                Assert.That(HlNeonPost.ReadForTests(vol).Tint, Is.EqualTo(inkTint));
            }
            finally
            {
                look.NeonPost.ReleaseForTests(vol); Object.DestroyImmediate(go); Object.DestroyImmediate(lg); HlNeonPost.FreeVolumeForTests(vol);
                Shader.SetGlobalVector("_HlNeon", Vector4.zero); RenderSettings.fogColor = fog; RenderSettings.ambientLight = amb;
            }
        }

        // ---- rain

        [Test]
        public void Rain_IsOffByDefault_AndShowsOnlyWithTheSwitchAboveBlend03()
        {
            LookProfile.SetAll(true);
            Assert.That(LookProfile.Rain, Is.False, "default off (kr0 2026-11-14); look new keeps it off");
            LookProfile.Set("rain", true); Assert.That(LookProfile.Rain, Is.True); StringAssert.Contains("rain on", LookProfile.Describe());
            LookProfile.SetAll(false); Assert.That(LookProfile.Rain, Is.False, "look old: off");
            LookProfile.SetAll(true);
            Assert.That(HlDayNight.BudgetFor(1f, false, false).Rain, Is.False, "the switch is off");
            Assert.That(HlDayNight.BudgetFor(0.2f, false, true).Rain, Is.False, "too early in the blend");
            Assert.That(HlDayNight.BudgetFor(0.31f, false, true).Rain, Is.True);
            Assert.That(HlDayNight.BudgetFor(1f, true, true).Rain, Is.False, "quality low: none");
            var d = new District(4, new List<HlEvent>());
            var go = new GameObject("weather"); var w = go.AddComponent<HlWeather>();
            try
            {
                w.Init(null); w.BuildFor(d);
                Assert.That(w.RainShown, Is.False, "the rain system is inactive at default"); Assert.That(w.RainSystem.gameObject.activeInHierarchy, Is.False);
                w.SetBlend(1f, false, 4); Assert.That(w.RainShown, Is.False, "night, switch off: no rain");
                w.SetBlend(1f, true, 4); Assert.That(w.RainShown, Is.True, "night, switch on");
                w.SetBlend(0.1f, false, 0); Assert.That(w.RainShown, Is.False);
            }
            finally { w.FreeMeshes(); Object.DestroyImmediate(go); }
        }

        // ---- lamps: posts and barricades are always there, only the heads and the lights follow the blend

        [Test]
        public void Weather_PostsAndBarricadesAlwaysShown_LampsFollowTheBlend()
        {
            var d = new District(4, new List<HlEvent>());
            var go = new GameObject("weather"); var w = go.AddComponent<HlWeather>();
            try
            {
                w.Init(null); w.BuildFor(d);
                w.SetBlend(0f, false, 0);
                Assert.That(w.PostsShown, Is.True, "a day street still has its posts and red barricades"); Assert.That(w.LampLevel, Is.EqualTo(0f)); Assert.That(w.LightsLit, Is.EqualTo(0));
                Assert.That(w.BarricadeCount, Is.GreaterThan(0));
                w.SetBlend(0.1f, false, 0); Assert.That(w.LampLevel, Is.EqualTo(0f), "no lamp under 0.15");
                w.SetBlend(0.3f, false, 4); Assert.That(w.LampLevel, Is.InRange(0.01f, 0.99f));
                w.SetBlend(1f, false, 4); Assert.That(w.LampLevel, Is.EqualTo(1f)); Assert.That(w.PostsShown, Is.True);
                Assert.That(HlWeather.MaxLights, Is.LessThanOrEqualTo(4));
            }
            finally { w.FreeMeshes(); Object.DestroyImmediate(go); }
        }

        // ---- the light budget

        static (GameObject, HlDressing, HlNeonSpill, GameObject) Rig()
        {
            var d = new District(4, new List<HlEvent>());
            var go = new GameObject("dressing"); var dr = go.AddComponent<HlDressing>(); dr.Build(d, 4);
            var sgo = new GameObject("spill"); var s = sgo.AddComponent<HlNeonSpill>();
            s.Init(() => dr, () => null);
            return (go, dr, s, sgo);
        }

        static int PoolLit(HlDressing dr) { int n = 0; foreach (var l in dr.PoolLights) if (l != null && l.enabled) n++; return n; }

        [Test]
        public void Budget_DayHasNoSpillAndNoPoolLights_NightAtMost12And6()
        {
            var (go, dr, s, sgo) = Rig();
            var camGo = new GameObject("cam"); var cam = camGo.transform; cam.position = dr.PoolLights.Count > 0 ? dr.PoolLights[0].transform.position + Vector3.up * 10f : Vector3.zero;
            try
            {
                Assert.That(dr.PoolLights.Count, Is.GreaterThan(6), "the dressing has its pool lights");
                var b0 = HlDayNight.BudgetFor(0f, false, false);
                Assert.That(b0.Spill, Is.EqualTo(0)); Assert.That(b0.Pool, Is.EqualTo(0)); Assert.That(b0.Lamps, Is.EqualTo(0));
                s.SetBlend(0f, b0.Spill, b0.Pool);
                for (int i = 0; i < 20; i++) s.Step(dr, cam, 0.1f, i % 5 == 0);
                Assert.That(s.LightsLit, Is.EqualTo(0), "day: zero spill"); Assert.That(PoolLit(dr), Is.EqualTo(0), "day: zero pool lights");
                // midway to night: lamps are on, the spill and the pool are not yet (schedule from 0.5)
                var bm = HlDayNight.BudgetFor(0.4f, false, false);
                Assert.That(bm.Lamps, Is.EqualTo(4)); Assert.That(bm.Spill, Is.EqualTo(0)); Assert.That(bm.Pool, Is.EqualTo(0));
                var b1 = HlDayNight.BudgetFor(1f, false, false);
                Assert.That(b1.Spill, Is.EqualTo(12)); Assert.That(b1.Pool, Is.EqualTo(6)); Assert.That(b1.Lamps, Is.EqualTo(4));
                s.SetBlend(1f, b1.Spill, b1.Pool);
                for (int i = 0; i < 20; i++) { s.Step(dr, cam, 0.1f, i % 5 == 0); Assert.That(s.LightsLit, Is.LessThanOrEqualTo(12)); Assert.That(PoolLit(dr), Is.LessThanOrEqualTo(6)); }
                Assert.That(s.LightsLit, Is.GreaterThan(0), "night: spill lights"); Assert.That(PoolLit(dr), Is.EqualTo(6), "night: the 6 nearest pool lights");
                // quality low: no spill, 4 pool
                var bl = HlDayNight.BudgetFor(1f, true, true);
                Assert.That(bl.Spill, Is.EqualTo(0)); Assert.That(bl.Pool, Is.EqualTo(4)); Assert.That(bl.Lut, Is.False); Assert.That(bl.Bloom, Is.False); Assert.That(bl.Rain, Is.False);
                s.SetBlend(1f, bl.Spill, bl.Pool);
                for (int i = 0; i < 20; i++) s.Step(dr, cam, 0.1f, i % 5 == 0);
                Assert.That(s.LightsLit, Is.EqualTo(0)); Assert.That(PoolLit(dr), Is.EqualTo(4));
                // back to day: everything fades out
                s.SetBlend(0f, 0, 0);
                for (int i = 0; i < 20; i++) s.Step(dr, cam, 0.1f, i % 5 == 0);
                Assert.That(PoolLit(dr), Is.EqualTo(0)); Assert.That(s.LightsLit, Is.EqualTo(0));
            }
            finally { Object.DestroyImmediate(go); Object.DestroyImmediate(sgo); Object.DestroyImmediate(camGo); }
        }

        [Test]
        public void SignGlow_FollowsTheSignSchedule()
        {
            Assert.That(HlDayNight.SignGlow(0f), Is.EqualTo(HlDayNight.DaySignGlow)); Assert.That(HlDayNight.SignGlow(1f), Is.EqualTo(1f));
            Assert.That(HlDayNight.SignGlow(0.1f), Is.EqualTo(HlDayNight.DaySignGlow), "signs start at 0.25");
            Assert.That(HlDayNight.SignGlow(0.45f), Is.InRange(0.3f, 0.99f));
        }

        // ---- fade-swap

        [Test]
        public void Fade_ALightNeverTeleports_AndKeepsItsSlotWhileItsTargetStays()
        {
            var f = new HlDayNight.Fade(4);
            var want = new[] { 10, 11, 12, 13 };
            f.Retarget(want, 4);
            for (int i = 0; i < 20; i++) f.Step(0.1f);
            for (int i = 0; i < 4; i++) { Assert.That(f.Cur[i], Is.EqualTo(want[i])); Assert.That(f.Level[i], Is.EqualTo(1f)); }
            // the nearest set changes: 11 and 13 stay, 10 and 12 give way to 20 and 21 (and the order of the new set is shuffled)
            var next = new[] { 13, 20, 11, 21 };
            f.Retarget(next, 4);
            Assert.That(f.Tgt[1], Is.EqualTo(11)); Assert.That(f.Tgt[3], Is.EqualTo(13), "kept slots keep their light");
            Assert.That(new HashSet<int> { f.Tgt[0], f.Tgt[2] }, Is.EquivalentTo(new[] { 20, 21 }));
            var before = (int[])f.Cur.Clone();
            for (int step = 0; step < 40; step++)
            {
                var lvl = (float[])f.Level.Clone(); var cur = (int[])f.Cur.Clone();
                int moved = f.Step(1f / 60f);
                for (int i = 0; i < 4; i++)
                {
                    if (((moved >> i) & 1) != 0) { Assert.That(f.Level[i], Is.EqualTo(0f), "it moved only once dark"); }
                    else Assert.That(f.Cur[i], Is.EqualTo(cur[i]));
                    Assert.That(Mathf.Abs(f.Level[i] - lvl[i]), Is.LessThanOrEqualTo(1f / 60f / HlDayNight.SwapTime + 1e-4f), "no jump in level");
                }
            }
            Assert.That(f.Cur[1], Is.EqualTo(before[1])); Assert.That(f.Cur[3], Is.EqualTo(before[3])); Assert.That(f.Level[1], Is.EqualTo(1f), "the kept lights never dimmed");
            Assert.That(new HashSet<int>(f.Cur), Is.EquivalentTo(next));
            Assert.That(f.Level[0], Is.EqualTo(1f)); Assert.That(f.Level[2], Is.EqualTo(1f));
        }

        [Test]
        public void LookProfile_NightWordsAndSevenSwitches()
        {
            Assert.That(LookProfile.Names, Is.EqualTo(new[] { "night", "decals", "signrule", "stateskin", "kinds", "neon", "rain", "boards", "props", "boardwords", "cel", "facade", "signwords", "roofs", "kit", "fog" }));
            LookProfile.SetNight("off"); Assert.That(LookProfile.Night, Is.False); StringAssert.Contains("night off", LookProfile.Describe());
            LookProfile.SetNight("on"); Assert.That(LookProfile.Night, Is.True); Assert.That(LookProfile.NightSwitch, Is.EqualTo(NightMode.On));
            LookProfile.SetAll(false); Assert.That(LookProfile.NightSwitch, Is.EqualTo(NightMode.Off)); Assert.That(LookProfile.Neon, Is.False);
            LookProfile.SetAll(true); Assert.That(LookProfile.NightSwitch, Is.EqualTo(NightMode.Auto)); Assert.That(LookProfile.Neon, Is.True);
            LookProfile.SetQuality(true); StringAssert.Contains("quality low", LookProfile.Describe()); LookProfile.SetQuality(false);
        }

        // ---- round 2 (reviewer 2026-11-14)

        [Test]
        public void FogKeep_EasesInWithTheWindowSchedule_NoJumpAtItsStart()
        {
            foreach (float fog in new[] { 0.3f, 0.5f, 0.8f, 1f })
            {
                Assert.That(HlNeonMath.FogKeepAt(fog, 0f), Is.EqualTo(1f), "day: no compensation");
                Assert.That(HlNeonMath.FogKeepAt(fog, 1f), Is.EqualTo(HlNeonMath.FogKeep(fog)));
                float prev = 1f, worst = 0f;
                for (int i = 1; i <= 800; i++) { float v = HlNeonMath.FogKeepAt(fog, i / 800f); worst = Mathf.Max(worst, Mathf.Abs(v - prev)); prev = v; }
                Assert.That(worst, Is.LessThan(0.02f), "the compensation never steps (old line: 1 to 2 in one tick)");
            }
            // the old step: at x = 0.001 it was already the full compensation
            Assert.That(HlNeonMath.FogKeepAt(0.3f, 0.001f), Is.LessThan(1.02f));
            var lit = File.ReadAllText("Assets/Hardlight/Shaders/HlInkLit.shader");
            Assert.That(lit, Does.Not.Contain("_HlNeon.x > 0.001 ?"), "the step toggle on the fog compensation is gone");
            StringAssert.Contains("saturate(_HlNeon.x * 8.0)", lit);
        }

        [Test]
        public void Clouds_DriftFromTheSimTick_NotTheClock()
        {
            var outline = File.ReadAllText("Assets/Hardlight/Shaders/HlInkOutline.shader");
            Assert.That(outline, Does.Not.Contain("_Time.y * 0.01"));
            StringAssert.Contains("_HlSkyT * 0.01", outline);
            StringAssert.Contains("_HlSkyT", File.ReadAllText("Assets/Hardlight/Runtime/Feel/HlLook.cs"));
        }

        // A moving camera re-picks the nearest lights every 0.5 s: at no frame may more than 12 spill, 6 pool lights be on, nor the sum exceed 12 + 6.
        [Test]
        public void Budget_MovingCameraNeverExceedsTheCapsDuringARepick()
        {
            var (go, dr, s, sgo) = Rig();
            var camGo = new GameObject("cam"); var cam = camGo.transform;
            try
            {
                var b = HlDayNight.BudgetFor(1f, false, false);
                s.SetBlend(1f, b.Spill, b.Pool);
                var lights = new List<Vector3>(); foreach (var l in dr.PoolLights) lights.Add(l.transform.position);
                int worstPool = 0, worstSpill = 0, worstTotal = 0, swaps = 0; int[] last = null;
                for (int frame = 0; frame < 600; frame++)
                {
                    // a camera sweeping along the pool lights, then back
                    float u = Mathf.PingPong(frame / 100f, 1f) * (lights.Count - 1); int a = Mathf.FloorToInt(u), c = Mathf.Min(a + 1, lights.Count - 1);
                    cam.position = Vector3.Lerp(lights[a], lights[c], u - a) + Vector3.up * 8f; cam.rotation = Quaternion.Euler(10f, frame * 1.5f, 0f);
                    s.Step(dr, cam, 1f / 60f, frame % 30 == 0);   // a re-pick every 0.5 s
                    int pool = PoolLit(dr), spill = s.LightsLit;
                    worstPool = Mathf.Max(worstPool, pool); worstSpill = Mathf.Max(worstSpill, spill); worstTotal = Mathf.Max(worstTotal, pool + spill);
                    var cur = (int[])s.PoolFader.Cur.Clone(); if (last != null) for (int i = 0; i < cur.Length; i++) if (cur[i] != last[i]) swaps++; last = cur;
                }
                Assert.That(swaps, Is.GreaterThan(0), "the sweep changed the nearest set, so the test bites");
                Assert.That(worstPool, Is.LessThanOrEqualTo(6)); Assert.That(worstSpill, Is.LessThanOrEqualTo(12)); Assert.That(worstTotal, Is.LessThanOrEqualTo(18));
            }
            finally { Object.DestroyImmediate(go); Object.DestroyImmediate(sgo); Object.DestroyImmediate(camGo); }
        }
    }
}
