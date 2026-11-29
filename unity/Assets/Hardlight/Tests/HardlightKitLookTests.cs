using System.Collections.Generic;
using System.IO;
using Hardlight.Gen;
using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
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
        public void WorldLineWeight_DefaultsToOne_AndClamps()
        {
            float keep = HlLook.WorldLineWeight;
            try
            {
                // 1 since the slice 2b look review ("1 is better. Make it the default"); look new restores it, look old is the even line
                Assert.That(LookProfile.DefaultLineWeight, Is.EqualTo(1f));
                LookProfile.SetAll(true); Assert.That(HlLook.WorldLineWeight, Is.EqualTo(1f), "look new: the default");
                LookProfile.SetAll(false); Assert.That(HlLook.WorldLineWeight, Is.EqualTo(0f), "look old: the even line");
                LookProfile.SetAll(true);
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
            Assert.That(night, Is.InRange(59, 61), "about 60 % lit at night (was 45; tech-artist s2c issue 4)");
            // furnace band and north lights: alpha 255, always lit; the night gain brightens them
            Assert.That(HlLook.KitWindowOn(HlLook.KitAlwaysLit, 0f), Is.EqualTo(1f));
            Assert.That(HlLook.KitWindowOn(HlLook.KitAlwaysLit, 1f), Is.EqualTo(1f));
            // fix round W (e): by day a lit window glows at KitWinDayGain, the amber band at KitBandDayGain, shop neon whole; all reach the night gain
            Assert.That(HlLook.KitGlowGain(0f, HlLook.KitRollAlpha(3)), Is.EqualTo(HlLook.KitWinDayGain));
            Assert.That(HlLook.KitGlowGain(0f, HlLook.KitAlwaysLit, true), Is.EqualTo(HlLook.KitBandDayGain));
            Assert.That(HlLook.KitGlowGain(0f, HlLook.KitAlwaysLit, false), Is.EqualTo(1f), "shop neon keeps its day glow");
            foreach (var (a, am) in new[] { (HlLook.KitRollAlpha(3), true), (HlLook.KitAlwaysLit, true), (HlLook.KitAlwaysLit, false) })
                Assert.That(HlLook.KitGlowGain(1f, a, am), Is.EqualTo(HlLook.KitWinNightGain), "night: the gain as before");
            Assert.That(HlLook.KitWinDayGain, Is.LessThanOrEqualTo(0.35f), "a lit window by day glows far less than at night");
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
            StringAssert.Contains("lerp(kDay, " + HlLook.KitWinNightGain.ToString("0.0", inv) + ", saturate(_HlNeon.x))", s);
            StringAssert.Contains("float kDay = kr >= 0.0 ? " + HlLook.KitWinDayGain.ToString("0.0", inv) + " : lerp(1.0, " + HlLook.KitBandDayGain.ToString("0.0", inv) + ", kAmber);", s);
            StringAssert.Contains("float kAmber = step(i.color.b * " + HlLook.KitAmberBlue.ToString("0.0", inv) + ", i.color.r);", s);
            StringAssert.Contains("float kUp = step(" + HlLook.KitUpNy.ToString("0.0", inv) + ", n.y) * kAmber;", s);
            StringAssert.Contains("* lerp(1.0, " + HlLook.KitNorthGain.ToString("0.0", inv) + ", kUp));", s);
            StringAssert.Contains("albedo * kWarm * lerp(1.0, " + HlLook.KitNorthAlbedo.ToString("0.0", inv) + ", kUp)", s);
            StringAssert.Contains("i.color.a * (255.0 / 254.0)", s);
            StringAssert.Contains("float3 emis = _EmissionFromVertex > 0.5 ? i.color.rgb * _EmissionColor.rgb : _EmissionColor.rgb;", s, "off: the emission exactly as before");
            StringAssert.Contains("c += emis * kitE * (_KitWin > 0.5 ? fogKeep : 1.0)", s);
            int kb = s.IndexOf("if (_KitWin > 0.5)", System.StringComparison.Ordinal), ke = s.IndexOf("Light L = GetMainLight", kb, System.StringComparison.Ordinal);
            Assert.That(kb, Is.GreaterThan(0)); Assert.That(ke, Is.GreaterThan(kb));
            Assert.That(s.Substring(kb, ke - kb), Does.Not.Contain("_Time"), "hash only: both co-op machines light the same panes");
        }

        // ---- one glow material (Foundry kit budget ruling, architect 2026-11-21, item 3): furnace amber, lit windows and both shop-neon
        // hues share one HlInkLit material; _EmissionFromVertex 1 reads the HDR emission from the vertex rgb times the material's grey gain.
        /// The glow material's gain (its _EmissionColor, set raw with SetVector so it is not gamma-converted): the brightest channel of
        /// today's neon emission is GammaToLinear(1.7) = 3.39 (KitNeon: SetColor of c x BoardPalette.Glow 1.7 in a linear project).
        const float GlowGain = 3.4f;
        /// The C# twin the implementer writes per glow vertex: the linear HDR emission over the gain, alpha the pane's roll (255 always lit).
        static Color32 GlowVertex(Color hdrLinear, byte alpha) =>
            new Color32(B(hdrLinear.r), B(hdrLinear.g), B(hdrLinear.b), alpha);
        static byte B(float v) => (byte)Mathf.Clamp(Mathf.RoundToInt(v / GlowGain * 255f), 0, 255);
        /// The shader half: emission = vertex rgb x _EmissionColor.rgb; albedo hue = vertex rgb over its largest channel.
        static Vector3 Emis(Color32 v) => new Vector3(v.r, v.g, v.b) / 255f * GlowGain;
        static Vector3 Hue(Color32 v) { var c = new Vector3(v.r, v.g, v.b) / 255f; return c / Mathf.Max(Mathf.Max(c.x, c.y), Mathf.Max(c.z, 1f / 255f)); }
        static Color Raw(uint k) => new Color(((k >> 16) & 255) / 255f, ((k >> 8) & 255) / 255f, (k & 255) / 255f);

        [Test]
        public void InkLit_EmissionFromVertex_IsAMaterialFloat_NoKeyword_OffIsToday()
        {
            var s = File.ReadAllText(Lit);
            int cb = s.IndexOf("CBUFFER_START(UnityPerMaterial)", System.StringComparison.Ordinal), ce = s.IndexOf("CBUFFER_END", cb, System.StringComparison.Ordinal);
            Assert.That(s.IndexOf("float _EmissionFromVertex;", cb, System.StringComparison.Ordinal), Is.InRange(cb, ce), "in UnityPerMaterial: SRP batcher safe");
            StringAssert.Contains("_EmissionFromVertex (\"Glow hue from vertex colour", s);
            StringAssert.Contains("\", Float) = 0", s.Substring(s.IndexOf("_EmissionFromVertex (", System.StringComparison.Ordinal)), "off by default");
            // off: the albedo multiplies the raw vertex colour and the emission is _EmissionColor, exactly as before
            StringAssert.Contains("float3 vtx = i.color.rgb;", s);
            StringAssert.Contains("if (_EmissionFromVertex > 0.5) vtx = vtx / max(max(vtx.r, vtx.g), max(vtx.b, 1.0 / 255.0));", s);
            StringAssert.Contains("float3 albedo = _BaseColor.rgb * tex * lerp(float3(1, 1, 1), vtx, _UseVertexColor);", s);
            StringAssert.Contains("float3 emis = _EmissionFromVertex > 0.5 ? i.color.rgb * _EmissionColor.rgb : _EmissionColor.rgb;", s);
            // no keyword, no variant: the same eight keyword pragmas as before (ForwardLit 7, DepthNormals 1), none for emission
            int pragmas = 0, at = 0;
            while ((at = s.IndexOf("#pragma multi_compile", at, System.StringComparison.Ordinal)) >= 0) { pragmas++; at++; }
            Assert.That(pragmas, Is.EqualTo(8));
            Assert.That(s, Does.Not.Contain("shader_feature"));
            Assert.That(s, Does.Not.Contain("_EMISSION"));
            var m = new Material(Shader.Find("Hardlight/InkLit"));
            try { Assert.IsTrue(m.HasProperty("_EmissionFromVertex")); Assert.AreEqual(0f, m.GetFloat("_EmissionFromVertex"), "a new material is off: today's look"); }
            finally { Object.DestroyImmediate(m); }
        }

        [Test]
        public void GlowVertex_CarriesAmberPinkAndCyan_AtTodaysEmission()
        {
            // today: the amber glow is _EmissionColor = KitAmber (gain 1, linear); the neons are SetColor(c x 1.7), stored as (c x 1.7).linear
            var amber = DistrictView.KitAmber.linear;
            var pink = (Raw(Ink.Rgb[Ink.NeonPink]) * BoardPalette.Glow(Ink.NeonPink)).linear;
            var cyan = (Raw(Ink.Rgb[Ink.NeonCyan]) * BoardPalette.Glow(Ink.NeonCyan)).linear;
            Assert.That(Mathf.Max(pink.r, Mathf.Max(pink.g, pink.b)), Is.LessThanOrEqualTo(GlowGain), "the gain holds the brightest neon channel");
            Assert.That(Mathf.Max(cyan.r, Mathf.Max(cyan.g, cyan.b)), Is.LessThanOrEqualTo(GlowGain));
            foreach (var (name, hdr, albedoToday) in new[] { ("amber", amber, DistrictView.KitAmber.linear), ("pink", pink, Raw(Ink.Rgb[Ink.NeonPink]).linear), ("cyan", cyan, Raw(Ink.Rgb[Ink.NeonCyan]).linear) })
            {
                var v = GlowVertex(hdr, HlLook.KitAlwaysLit);
                var e = Emis(v);
                // 8-bit steps of 3.4 / 255 = 0.013: every channel within one step of today's emission
                Assert.That(e.x, Is.EqualTo(hdr.r).Within(0.014f), name + " r"); Assert.That(e.y, Is.EqualTo(hdr.g).Within(0.014f), name + " g"); Assert.That(e.z, Is.EqualTo(hdr.b).Within(0.014f), name + " b");
                // the lit albedo takes the emission's own hue at full brightness (under a glow of 1 to 3.4 the albedo hardly shows); today's
                // neon albedo was c.linear, a little off its HDR emission's hue (cyan's g most: gamma on c x 1.7 is not hue-preserving), logged
                var h = Hue(v); var eh = new Vector3(hdr.r, hdr.g, hdr.b) / Mathf.Max(hdr.r, Mathf.Max(hdr.g, hdr.b));
                Assert.That((h - eh).magnitude, Is.LessThan(0.03f), name + " hue");
                var t = new Vector3(albedoToday.r, albedoToday.g, albedoToday.b); t /= Mathf.Max(t.x, Mathf.Max(t.y, t.z));
                Debug.Log($"glow {name}: vertex {v}, albedo hue drift from today {(h - t).magnitude:0.000}");
                Assert.That((h - t).magnitude, Is.LessThan(0.2f), name + ": same hue family as today's albedo");
                Assert.AreEqual(1f, HlLook.KitWindowOn(v.a, 0f), name + ": always lit by day"); Assert.AreEqual(1f, HlLook.KitWindowOn(v.a, 1f), name + ": and by night");
            }
            // side by side the three stay three: crew pink and cyan never read as the furnace amber
            var hp = Hue(GlowVertex(pink, 255)); var hc = Hue(GlowVertex(cyan, 255)); var ha = Hue(GlowVertex(amber, 255));
            Assert.Greater((hp - ha).magnitude, 0.4f); Assert.Greater((hc - ha).magnitude, 0.8f); Assert.Greater((hp - hc).magnitude, 0.8f);
            // fix round W: the shader tells the amber (dimmed by day, north-light heads dimmed) from shop neon by the vertex hue alone
            Assert.That(HlLook.KitAmber(GlowVertex(amber, 255)), Is.True, "furnace amber");
            Assert.That(HlLook.KitAmber(GlowVertex(pink, 255)), Is.False, "crew pink is neon"); Assert.That(HlLook.KitAmber(GlowVertex(cyan, 255)), Is.False, "crew cyan is neon");
            Assert.That(HlLook.KitAmber(new Color32(255, 255, 255, 255)), Is.False, "a landmark's white glow vertex keeps its gain");
            // a scheduled window keeps its roll in alpha and the amber in rgb: rgb and alpha are independent
            var w = GlowVertex(amber, HlLook.KitRollAlpha(30));
            Assert.AreEqual(HlLook.KitRollAlpha(30), w.a); Assert.AreEqual(GlowVertex(amber, 255).r, w.r);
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
            StringAssert.Contains("float kfade = fkind > 5.5 ? 1.0 : fade;", s, "kind 6 bands are not faded: they reach past the kit ring");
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
        public void Facade_Kind6_OnlyOnHalls_StripOnlyOnLongFaces_ShaderMatchesTheTwin()
        {
            // reviewer round 1 must-fix 2 (section 13: the band "on the long faces"; the flank shed has none): the shader asks HlHallFace,
            // a global array of hall rects (no keyword), before it draws kind 6; HlFacadeHalls.FaceAt is its twin
            var f = File.ReadAllText(Facade);
            StringAssert.Contains("#define HL_HALL_MAX " + HlFacadeHalls.Max, f);
            StringAssert.Contains("#define HL_HALL_EDGE " + HlFacadeHalls.Edge.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture), f);
            StringAssert.Contains("float4 _HlHallRects[HL_HALL_MAX];", f);
            StringAssert.Contains("return (facesZ ? w >= d : d >= w) ? 2 : 1;", f, "long face 2, short face 1 (as FaceAt)");
            var s = File.ReadAllText(Lit);
            StringAssert.Contains("if (fkind > 5.5) { int hf = HlHallFace(ws, n); hallStrip = hf == 2 ? 1.0 : 0.0; if (hf == 0) fkind = _FacadeParams.w; }", s);
            StringAssert.Contains("fo.glow *= hallStrip;", s, "the furnace strip on long faces only");
            Assert.That(f + s, Does.Not.Contain("shader_feature"));

            // the twin, on a rect 40 x 16 (long along x) and a square 20 x 20
            var halls = new List<Rect2> { new Rect2(100, 200, 140, 216), new Rect2(300, 300, 320, 320) };
            Assert.AreEqual(HlFacadeHalls.LongFace, HlFacadeHalls.FaceAt(new Vector3(120, 10, 216), Vector3.forward, halls), "north face of a long-x hall");
            Assert.AreEqual(HlFacadeHalls.LongFace, HlFacadeHalls.FaceAt(new Vector3(120, 10, 200), Vector3.back, halls));
            Assert.AreEqual(HlFacadeHalls.ShortFace, HlFacadeHalls.FaceAt(new Vector3(140, 10, 208), Vector3.right, halls), "east (short) face: kind 6, no strip");
            Assert.IsFalse(HlFacadeHalls.Strip(new Vector3(100, 10, 208), Vector3.left, halls));
            Assert.AreEqual(HlFacadeHalls.LongFace, HlFacadeHalls.FaceAt(new Vector3(320, 10, 310), Vector3.right, halls), "a square hall: every face is long");
            Assert.AreEqual(HlFacadeHalls.NotAHall, HlFacadeHalls.FaceAt(new Vector3(141, 10, 208), Vector3.right, halls), "a metre off: not a hall");
            Assert.AreEqual(HlFacadeHalls.NotAHall, HlFacadeHalls.FaceAt(new Vector3(120, 10, 216), Vector3.forward, null));

            // a real Foundry district with the kit on: every hall fed, the shed and short faces get no strip, the fallback is the band's kind
            var d = new District(4242, new List<HlEvent>(), ProfileId.FoundryBelt);
            bool oldKit = LookProfile.Kit; LookProfile.Kit = true;
            var dv = new GameObject("district").AddComponent<DistrictView>();
            try
            {
                dv.Init(d);
                var plan = dv.FoundryKitPlan;
                Assert.IsNotNull(plan, "the kit mounts on seed 4242");
                var hr = new List<Rect2>(); Rect2? shed = null;
                foreach (var b in plan.Buildings) { if (b.Kind == KitBuilding.Hall) hr.Add(b.Rect); else if (b.Kind == KitBuilding.Shed && b.Rect.W > 0) shed = b.Rect; }
                Assert.Greater(hr.Count, 0);
                Assert.LessOrEqual(hr.Count, HlFacadeHalls.Max, "every hall fits the shader's array");
                Assert.AreEqual(hr.Count, HlFacadeHalls.Count, "every hall fed");
                Assert.AreEqual(hr.Count, Shader.GetGlobalFloat("_HlHallCount"));
                var g = Shader.GetGlobalVectorArray("_HlHallRects");
                for (int i = 0; i < hr.Count; i++) Assert.AreEqual(new Vector4(hr[i].X0, hr[i].Z0, hr[i].X1, hr[i].Z1), g[i], "hall " + i);
                foreach (var r in hr)
                {
                    bool longX = r.W >= r.D, longZ = r.D >= r.W;
                    Assert.AreEqual(longX ? HlFacadeHalls.LongFace : HlFacadeHalls.ShortFace, HlFacadeHalls.FaceAt(new Vector3(r.CX, 10f, r.Z1), Vector3.forward, hr), r + " north");
                    Assert.AreEqual(longX ? HlFacadeHalls.LongFace : HlFacadeHalls.ShortFace, HlFacadeHalls.FaceAt(new Vector3(r.CX, 10f, r.Z0), Vector3.back, hr), r + " south");
                    Assert.AreEqual(longZ ? HlFacadeHalls.LongFace : HlFacadeHalls.ShortFace, HlFacadeHalls.FaceAt(new Vector3(r.X1, 10f, r.CZ), Vector3.right, hr), r + " east");
                    Assert.AreEqual(longZ ? HlFacadeHalls.LongFace : HlFacadeHalls.ShortFace, HlFacadeHalls.FaceAt(new Vector3(r.X0, 10f, r.CZ), Vector3.left, hr), r + " west");
                    var band = BuildingKinds.BandOf(d.Level, r.CX);
                    Assert.AreEqual(DistrictView.FacadeKindFoundryHall, dv.FacadeKindNow(band, Ink.Slate));
                }
                Assert.IsTrue(shed.HasValue, "seed 4242 has a flank shed");
                var sr = shed.Value;
                foreach (var (p, n) in new[] { (new Vector3(sr.CX, 10f, sr.Z1), Vector3.forward), (new Vector3(sr.CX, 10f, sr.Z0), Vector3.back), (new Vector3(sr.X1, 10f, sr.CZ), Vector3.right), (new Vector3(sr.X0, 10f, sr.CZ), Vector3.left) })
                    Assert.AreEqual(HlFacadeHalls.NotAHall, HlFacadeHalls.FaceAt(p, n, hr), "the flank shed is no hall: no furnace strip, its band's own kind");
                // the fallback kind on every band's Slate material is that band's own kind
                for (int b = 0; b < 4; b++)
                {
                    var band = (Band)b;
                    if (dv.FacadeKindNow(band, Ink.Slate) != DistrictView.FacadeKindFoundryHall) continue;
                    Assert.AreEqual(DistrictView.FacadeKindOf(band, Ink.Slate), dv.FacadeFallbackNow(band, Ink.Slate), band + ": the fallback is the band's kind");
                }
                dv.ReleaseFoundryKit();
                Assert.AreEqual(0, HlFacadeHalls.Count, "unmounting clears the halls");
                Assert.AreEqual(0f, Shader.GetGlobalFloat("_HlHallCount"));
            }
            finally { LookProfile.Kit = oldKit; Object.DestroyImmediate(dv.gameObject); HlFacadeHalls.Feed(null); }
        }

        [Test]
        public void Facade_Kind6_TakesTheWarmWalls_UnderKitWallsWarm_SoFarHallsDoNotPopAtTheRing()
        {
            // reviewer round 2 should-fix 2 (Foundry kit slice 2b): under `look kitwalls warm` the far voxel face of a hall (kind 6, past the
            // kit ring) takes the kit's warm mass and trim; slate leaves it untouched. Two globals fed by HlFacadeHalls, no keyword.
            FoundryPalette.Level = false;   // the twin of the slate Foundry-agnostic path: no stale works flag
            var f = File.ReadAllText(Facade); var s = File.ReadAllText(Lit);
            StringAssert.Contains("float4 _HlHallWarm;", f); StringAssert.Contains("float4 _HlHallWarmTrim;", f);
            StringAssert.Contains("float belt = step(8.0, y) * step(y, 8.8);", f, "the belt band, as kind 6's");
            StringAssert.Contains("float3 c = lerp(_HlHallWarm.rgb, _HlHallWarmTrim.rgb / float3(1.12, 0.8, 0.74), belt);", f);
            StringAssert.Contains("o.tint = lerp(float3(1, 1, 1), float3(" + V(HlFacadeHalls.BeltTint) + "), belt);", f, "BeltTint is kind 6's belt tint");
            StringAssert.Contains("if (fkind > 5.5 && _HlHallWarm.a > 0.5) albedo = HlHallWarm(albedo, _BaseColor.rgb, ws.y);", s, "only on a hall's kind 6 face");
            Assert.Less(s.IndexOf("if (fkind > 5.5) { int hf = HlHallFace(ws, n);", System.StringComparison.Ordinal), s.IndexOf("albedo = HlHallWarm(", System.StringComparison.Ordinal), "after the hall test, so a shed falls back first");
            Assert.That(f + s, Does.Not.Contain("shader_feature"));

            // the twin: the Slate wall's texture, wash and grime kept, its base colour swapped for the warm mass; the belt lands on the trim
            var slate = new Vector3(0.2f, 0.25f, 0.4f); var lit = slate * 0.8f;   // a wall at 0.8 of its base (wash, grime)
            var mass = HlFacadeHalls.WarmMass(true); var trim = HlFacadeHalls.WarmTrim();
            var wall = HlFacadeHalls.WarmAlbedo(lit, slate, 4f);
            Assert.That(wall.x, Is.EqualTo(mass.x * 0.8f).Within(1e-5f)); Assert.That(wall.y, Is.EqualTo(mass.y * 0.8f).Within(1e-5f)); Assert.That(wall.z, Is.EqualTo(mass.z * 0.8f).Within(1e-5f));
            Assert.Greater(wall.x, wall.z, "warm: red over blue");
            var belt = HlFacadeHalls.WarmAlbedo(lit, slate, 8.4f);
            var tinted = Vector3.Scale(belt, HlFacadeHalls.BeltTint);
            Assert.That(tinted.x, Is.EqualTo(trim.x * 0.8f).Within(1e-5f)); Assert.That(tinted.y, Is.EqualTo(trim.y * 0.8f).Within(1e-5f)); Assert.That(tinted.z, Is.EqualTo(trim.z * 0.8f).Within(1e-5f));
            var lin = DistrictView.KitWarmMass.linear; Assert.That(mass.x, Is.EqualTo(lin.r).Within(1e-6f), "the kit's own mass, tone 1, linear");
            var linT = DistrictView.KitWarmTrim.linear; Assert.That(trim.z, Is.EqualTo(linT.b).Within(1e-6f));
            // same colour as the kit draws a hall's mass at tone 1 (DistrictView.KitWallColours: c * 1.0, linear, as a vertex colour)
            Color32 kitMass = (Color)DistrictView.KitWarmMass.linear;
            Assert.That(mass.x * 255f, Is.EqualTo(kitMass.r).Within(1f)); Assert.That(mass.y * 255f, Is.EqualTo(kitMass.g).Within(1f)); Assert.That(mass.z * 255f, Is.EqualTo(kitMass.b).Within(1f));

            // the feed follows LookProfile.KitWarm: on every Feed and on LookProfile.Changed
            bool oldWarm = LookProfile.KitWarm;
            try
            {
                LookProfile.KitWarm = false; HlFacadeHalls.Feed(null);
                Assert.IsFalse(HlFacadeHalls.WarmOn); Assert.AreEqual(0f, Shader.GetGlobalVector("_HlHallWarm").w, "slate: off");
                LookProfile.SetKitWalls("warm");
                Assert.IsTrue(HlFacadeHalls.WarmOn, "LookProfile.Changed pushes it"); Assert.AreEqual(1f, Shader.GetGlobalVector("_HlHallWarm").w);
                var g = Shader.GetGlobalVector("_HlHallWarm"); Assert.That(g.x, Is.EqualTo(mass.x).Within(1e-5f));
                var gt = Shader.GetGlobalVector("_HlHallWarmTrim"); Assert.That(gt.y, Is.EqualTo(trim.y).Within(1e-5f));
                LookProfile.SetKitWalls("slate");
                Assert.IsFalse(HlFacadeHalls.WarmOn); Assert.AreEqual(0f, Shader.GetGlobalVector("_HlHallWarm").w, "back to slate: untouched");
            }
            finally { LookProfile.KitWarm = oldWarm; HlFacadeHalls.SyncWarm(); }
        }

        static string V(Vector3 v) => string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0}, {1}, {2}", v.x, v.y, v.z);

        [Test]
        public void HlLook_FeedsTheGlobal()
        {
            var s = File.ReadAllText("Assets/Hardlight/Runtime/Feel/HlLook.cs");
            StringAssert.Contains("Shader.SetGlobalFloat(WorldLineId, WorldLineWeightClamped);", s);
            StringAssert.Contains("Shader.SetGlobalFloat(WorldLineId, 0f);", s, "reset on destroy");
        }
    }
}
