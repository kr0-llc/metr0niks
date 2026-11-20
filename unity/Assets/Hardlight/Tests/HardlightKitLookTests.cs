using System.IO;
using Hardlight.Runtime.Feel;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Foundry kit slice 2b, look half (tech-artist review feedback/synthetic/tech-artist/2026-11-20-foundry-kit-slice-2-look.md, items 2, 4c, 6):
    // the world line hierarchy behind _HlWorldLineWeight, the kit glow's night window schedule behind _KitWin, and the Foundry hall facade kind 6.
    // The shader halves are pinned by source scans against their C# twins in HlLook; the shaders are checked to compile.
    public class HardlightKitLookTests
    {
        const string Outline = "Assets/Hardlight/Shaders/HlInkOutline.shader", Lit = "Assets/Hardlight/Shaders/HlInkLit.shader", Facade = "Assets/Hardlight/Shaders/HlFacade.hlsl";

        [Test]
        public void WorldLineWeight_DefaultsOff_AndClamps()
        {
            float keep = HlLook.WorldLineWeight;
            try
            {
                Assert.That(keep, Is.EqualTo(0f), "0 = the ink v2 world lines as they were, until kr0 turns it on");
                HlLook.WorldLineWeight = 3f; Assert.That(HlLook.WorldLineWeightClamped, Is.EqualTo(1f));
                HlLook.WorldLineWeight = -1f; Assert.That(HlLook.WorldLineWeightClamped, Is.EqualTo(0f));
                HlLook.WorldLineWeight = float.NaN; Assert.That(HlLook.WorldLineWeightClamped, Is.EqualTo(0f));
                HlLook.WorldLineWeight = 0.5f; Assert.That(HlLook.WorldLineWeightClamped, Is.EqualTo(0.5f));
            }
            finally { HlLook.WorldLineWeight = keep; }
        }

        [Test]
        public void Outline_LineHierarchy_IsAGlobalFloat_NoKeyword_AndOffIsToday()
        {
            var s = File.ReadAllText(Outline);
            StringAssert.Contains("float _HlWorldLineWeight;", s);
            Assert.That(s, Does.Not.Contain("multi_compile"), "no keyword, no variant");
            Assert.That(s, Does.Not.Contain("shader_feature"));
            // off = today: the floor collapses to 1 px, the outer threshold ratio to 1, the seam fade to 30..90 m, the ink fade to 40 m
            StringAssert.Contains("float wl = v2 ? saturate(_HlWorldLineWeight) * (1.0 - actorNear) : 0.0;", s, "ink v2 only, never on actor pixels");
            StringAssert.Contains("lerp(1.0, " + HlLook.WorldSilPx.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " * max(0.6, _ScreenParams.y / 1080.0), wl)", s);
            StringAssert.Contains("smoothstep(30.0, lerp(90.0, " + HlLook.WorldSeamFade.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + ", wl), cd)", s);
            StringAssert.Contains("lerp(40.0, " + HlLook.WorldSilInkTo.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + ", wl * step(inner, sil))", s);
            StringAssert.Contains("DepthEdgeNear(suv, rSil * 0.5, cd, thr)", s, "the inner ring keeps today's threshold: no line that fired before is lost");
            // two rings, as before: the hierarchy adds no depth taps
            int taps = 0, at = 0;
            while ((at = s.IndexOf("DepthEdgeNear(suv", at, System.StringComparison.Ordinal)) >= 0) { taps++; at++; }
            Assert.That(taps, Is.EqualTo(2));
            // the actor block now runs before the world lines (they read actorNear); it still reads only cd0
            Assert.That(s.IndexOf("float actorIn = 0.0", System.StringComparison.Ordinal), Is.LessThan(s.IndexOf("float wl = v2", System.StringComparison.Ordinal)));
        }

        [Test]
        public void KitWindow_DayMatchesLitPct_NightLightsMore_AlwaysLitStays()
        {
            // day: the panes lit are exactly KitPlan's LitPct (rolls 0..15), as the merge picked them before
            for (int r = 0; r < 100; r++)
                Assert.That(HlLook.KitWindowOn(HlLook.KitRollAlpha(r), 0f), Is.EqualTo(r < 16 ? 1f : 0f), "roll " + r);
            int day = 0, night = 0;
            for (int r = 0; r < 100; r++) { day += HlLook.KitWindowOn(HlLook.KitRollAlpha(r), 0f) > 0.5f ? 1 : 0; night += HlLook.KitWindowOn(HlLook.KitRollAlpha(r), 1f) > 0.5f ? 1 : 0; }
            Assert.That(day, Is.EqualTo(16));
            Assert.That(night, Is.InRange(44, 46), "about 45 % lit at night");
            // furnace band and north lights: alpha 255, always lit; the night gain brightens them
            Assert.That(HlLook.KitWindowOn(HlLook.KitAlwaysLit, 0f), Is.EqualTo(1f));
            Assert.That(HlLook.KitWindowOn(HlLook.KitAlwaysLit, 1f), Is.EqualTo(1f));
            Assert.That(HlLook.KitGlowGain(0f), Is.EqualTo(1f)); Assert.That(HlLook.KitGlowGain(1f), Is.EqualTo(HlLook.KitWinNightGain));
            Assert.That(HlLook.KitRollAlpha(-5), Is.EqualTo(0)); Assert.That(HlLook.KitRollAlpha(500), Is.LessThan(HlLook.KitAlwaysLit), "a roll never reads as always lit");
        }

        [Test]
        public void KitWindow_IsMonotoneInTheSchedule_NoPaneSwitchesOff()
        {
            // flicker-free: as the window schedule rises no pane ever goes darker, and no step is bigger than one pane's switch over a small wt step
            for (int r = 0; r < 100; r++)
            {
                byte a = HlLook.KitRollAlpha(r); float prev = HlLook.KitWindowOn(a, 0f);
                for (int k = 1; k <= 200; k++)
                {
                    float on = HlLook.KitWindowOn(a, k / 200f);
                    Assert.That(on, Is.GreaterThanOrEqualTo(prev - 1e-6f), "roll " + r);
                    prev = on;
                }
            }
        }

        [Test]
        public void InkLit_KitWin_IsAMaterialFloat_PinnedToItsTwin()
        {
            var s = File.ReadAllText(Lit);
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            StringAssert.Contains("float _KitWin;", s.Substring(s.IndexOf("CBUFFER_START(UnityPerMaterial)", System.StringComparison.Ordinal)), "in UnityPerMaterial: SRP batcher safe");
            int cb = s.IndexOf("CBUFFER_START(UnityPerMaterial)", System.StringComparison.Ordinal), ce = s.IndexOf("CBUFFER_END", cb, System.StringComparison.Ordinal);
            Assert.That(s.IndexOf("float _KitWin;", cb, System.StringComparison.Ordinal), Is.InRange(cb, ce));
            StringAssert.Contains("_KitWin (\"Kit glow", s);
            StringAssert.Contains("lerp(" + HlLook.KitWinDayShare.ToString("0.00", inv) + ", " + HlLook.KitWinNightShare.ToString("0.00", inv) + ", saturate(_HlNeon.x))", s);
            StringAssert.Contains("/ " + HlLook.KitWinSwitch.ToString("0.00", inv) + ")", s);
            StringAssert.Contains("lerp(1.0, " + HlLook.KitWinNightGain.ToString("0.0", inv) + ", saturate(_HlNeon.x))", s);
            StringAssert.Contains("i.color.a * (255.0 / 254.0)", s);
            StringAssert.Contains("_EmissionColor.rgb * kitE * (_KitWin > 0.5 ? fogKeep : 1.0)", s, "off: the emission exactly as before");
            int kb = s.IndexOf("if (_KitWin > 0.5)", System.StringComparison.Ordinal), ke = s.IndexOf("Light L = GetMainLight", kb, System.StringComparison.Ordinal);
            Assert.That(kb, Is.GreaterThan(0)); Assert.That(ke, Is.GreaterThan(kb));
            Assert.That(s.Substring(kb, ke - kb), Does.Not.Contain("_Time"), "hash only: both co-op machines light the same panes");
        }

        [Test]
        public void Facade_FoundryHallKind6_HasTheKitRhythm_AndNoClock()
        {
            var f = File.ReadAllText(Facade);
            StringAssert.Contains("else if (kind == 6)", f);
            StringAssert.Contains("float bu = u / 4.0", f, "the kit's 4 m bay");
            StringAssert.Contains("1.0 - step(8.0, y)", f, "the 8 m base (KitCatalog.HallBase)");
            StringAssert.Contains("lerp(1.0, 0.72, base)", f);
            StringAssert.Contains("o.glow = strip;", f);
            StringAssert.Contains("o.tint *= lerp(", f, "the grime seep multiplies the kind's own tint");
            Assert.That(f, Does.Not.Contain("_Time"));
            var s = File.ReadAllText(Lit);
            StringAssert.Contains("float kfade = _FacadeKind > 5.5 ? 1.0 : fade;", s, "kind 6 bands are not faded: they reach past the kit ring");
            Assert.That(Hardlight.Runtime.Dressing.KitCatalog.HallBase, Is.EqualTo(8), "kind 6 draws the base top at 8 m");
            Assert.That(Hardlight.Runtime.Dressing.KitCatalog.Bay, Is.EqualTo(4), "kind 6 draws bay lines every 4 m");
        }

        [Test]
        public void Shaders_Compile()
        {
            foreach (var n in new[] { "Hardlight/InkOutline", "Hardlight/InkLit" })
            {
                var sh = Shader.Find(n);
                Assert.That(sh, Is.Not.Null, n);
                Assert.IsFalse(UnityEditor.ShaderUtil.ShaderHasError(sh), n + " compiles on this graphics API (Metal and DX11 still need a player build)");
            }
        }

        [Test]
        public void HlLook_FeedsTheGlobal()
        {
            var s = File.ReadAllText("Assets/Hardlight/Runtime/Feel/HlLook.cs");
            StringAssert.Contains("Shader.SetGlobalFloat(WorldLineId, WorldLineWeightClamped);", s);
            StringAssert.Contains("Shader.SetGlobalFloat(WorldLineId, 0f);", s, "reset on destroy");
        }
    }
}
