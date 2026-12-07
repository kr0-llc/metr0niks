using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Ink look v2 (tech-artist build 2026-11-05, feedback/synthetic/tech-artist/2026-11-04-ink-look-review.md): the logic
    // around the shaders. Palettes keep the faction rule (crew never government red; government never crew pink or cyan),
    // the jump flood reaches the line width, the line width clamps, the paper grain tiles, only actors get the actor layer.
    // View logic only; nothing here touches a rule.
    public class InkLookTests
    {
        // crew pink #ff4f9a (hue ~335) and cyan #38e1ff (hue ~191), saturated
        static bool IsCrewNeon(Color c)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            float deg = h * 360f;
            bool pink = deg >= 315f && deg <= 350f, cyan = deg >= 180f && deg <= 200f;
            return (pink || cyan) && s > 0.45f && v > 0.5f;
        }

        [Test]
        public void JumpFloodSeedsKeepTheirFractionAtEveryWidth()
        {
            // seeds carry .5 and .75 fractions; RG16F rounds them past x 1024 (the garage's arm cut at 21:9), so wide fields use R32G32F
            Assert.AreEqual(UnityEngine.Experimental.Rendering.GraphicsFormat.R32G32_SFloat, Hardlight.InkKit.InkJumpFlood.FieldFormat(1890, 810));
            Assert.AreEqual(UnityEngine.Experimental.Rendering.GraphicsFormat.R32G32_SFloat, Hardlight.InkKit.InkJumpFlood.FieldFormat(1440, 810));
            Assert.AreEqual(UnityEngine.Experimental.Rendering.GraphicsFormat.R16G16_SFloat, Hardlight.InkKit.InkJumpFlood.FieldFormat(512, 288));
        }

        [Test]
        public void LookProfile_EverySwitchDefaultsToTheNewLook()
        {
            Assert.That(Hardlight.Runtime.Dressing.LookProfile.Names.Length, Is.EqualTo(16));   // night decals signrule stateskin kinds neon rain boards props boardwords cel facade signwords roofs (buildings pass 2026-11-18) kit (Foundry kit slice 1) fog (Foundry kit step C)
            foreach (var n in Hardlight.Runtime.Dressing.LookProfile.Names) Assert.That(Hardlight.Runtime.Dressing.LookProfile.Get(n), Is.EqualTo(n != "rain" && n != "boardwords"), n);   // rain (kr0 2026-11-14), boardwords (the words-drawn compare) are off by default (kit is on since 2026-11-20)
        }

        [Test]
        public void FlatKit_ParsesIsTheFlatFamilyAndTheSettingsDropdownOffersEveryLook()
        {
            var was = Hardlight.Runtime.Dressing.LookProfile.Shader; var wasSt = Hardlight.Runtime.Dressing.LookProfile.Style;
            bool had = PlayerPrefs.HasKey(Hardlight.Runtime.Dressing.LookProfile.ShaderKey); int old = PlayerPrefs.GetInt(Hardlight.Runtime.Dressing.LookProfile.ShaderKey, -1);
            bool hadSt = PlayerPrefs.HasKey(Hardlight.Runtime.Dressing.LookProfile.StyleKey); int oldSt = PlayerPrefs.GetInt(Hardlight.Runtime.Dressing.LookProfile.StyleKey, -1);
            try
            {
                Hardlight.Runtime.Dressing.LookProfile.SetShader("flat");
                Hardlight.Runtime.Dressing.LookProfile.SetShader("flatkit");
                Assert.That(Hardlight.Runtime.Dressing.LookProfile.Shader, Is.EqualTo(Hardlight.Runtime.Dressing.ShaderLook.FlatKit));
                Assert.That(Hardlight.Runtime.Dressing.LookProfile.Flat, Is.True, "flat kit drives the flat globals too");
                Assert.That(Hardlight.Runtime.Dressing.LookProfile.SoftCel, Is.EqualTo(!Hardlight.Runtime.Dressing.HlFlatKitSwap.Available), "without the pack the look falls back to soft cel");
                Hardlight.Runtime.Dressing.LookProfile.SetShader("softcel");
                Assert.That(Hardlight.Runtime.Dressing.LookProfile.Shader, Is.EqualTo(Hardlight.Runtime.Dressing.ShaderLook.SoftCel));
                Assert.That(Hardlight.Runtime.Dressing.LookProfile.SoftCel && Hardlight.Runtime.Dressing.LookProfile.Flat, Is.True, "soft cel drives the flat globals too");
                Assert.That(HlLook.FlatGlobal(Hardlight.Runtime.Dressing.LookProfile.Flat, 2f, 0.55f, 0f).x, Is.EqualTo(1f));
                var seen = new System.Collections.Generic.List<Hardlight.Runtime.Dressing.ShaderLook>();
                var l = Hardlight.Runtime.Dressing.LookProfile.MenuLooks[0];
                for (int i = 0; i < 7; i++) { seen.Add(l); l = Hardlight.Runtime.Dressing.LookProfile.NextMenuLook(l); }
                Assert.That(l, Is.EqualTo(Hardlight.Runtime.Dressing.LookProfile.MenuLooks[0]), "seven steps come back round");
                CollectionAssert.AreEqual(new[] { "Flat", "Flat Kit", "Soft cel", "Ink", "Cel", "Cel all", "Plain" }, Hardlight.Runtime.Dressing.LookProfile.MenuNames);
                Hardlight.Runtime.Dressing.LookProfile.Saved = Hardlight.Runtime.Dressing.ShaderLook.FlatKit;
                Assert.That(Hardlight.Runtime.Dressing.LookProfile.Saved, Is.EqualTo(Hardlight.Runtime.Dressing.ShaderLook.FlatKit)); Assert.That(Hardlight.Runtime.Dressing.LookProfile.Shader, Is.EqualTo(Hardlight.Runtime.Dressing.ShaderLook.FlatKit));
                Assert.That(Hardlight.Runtime.Dressing.LookProfile.Menu.Length, Is.EqualTo(10)); Assert.That(Hardlight.Runtime.Dressing.LookProfile.Menu[0].Look, Is.EqualTo(Hardlight.Runtime.Dressing.ShaderLook.Flat), "FLAT heads the dropdown");
                foreach (var m in Hardlight.Runtime.Dressing.LookProfile.Menu) Assert.That(System.Array.IndexOf(Hardlight.Runtime.Dressing.LookProfile.MenuLooks, m.Look), Is.GreaterThanOrEqualTo(0), m.Look.ToString());
                PlayerPrefs.SetInt(Hardlight.Runtime.Dressing.LookProfile.ShaderKey, 99);
                Assert.That(Hardlight.Runtime.Dressing.LookProfile.Saved, Is.EqualTo(Hardlight.Runtime.Dressing.ShaderLook.FlatKit), "an odd saved value is the default, Flat Kit (GDD-D278)");
                Hardlight.Runtime.Dressing.LookProfile.LoadShader((int)Hardlight.Runtime.Dressing.ShaderLook.FlatKit); Hardlight.Runtime.Dressing.LookProfile.LoadStyle((int)Hardlight.Runtime.Dressing.FlatKitStyle.Bold);
                Assert.That(Hardlight.Runtime.Dressing.LookProfile.MenuIndex, Is.EqualTo(Hardlight.Runtime.Dressing.LookProfile.DefaultMenuIndex)); Assert.That(Hardlight.Runtime.Dressing.LookProfile.DefaultMenuIndex, Is.EqualTo(2), "Flat Kit: Bold");
                for (int i = 1; i <= Hardlight.Runtime.Dressing.LookProfile.Menu.Length; i++) Assert.That(Hardlight.Runtime.Dressing.LookProfile.CycleMenu(), Is.EqualTo((2 + i) % Hardlight.Runtime.Dressing.LookProfile.Menu.Length), "Shift+T steps the list round");
                Assert.That(Hardlight.Runtime.Dressing.LookProfile.Shader, Is.EqualTo(Hardlight.Runtime.Dressing.ShaderLook.FlatKit)); Assert.That(Hardlight.Runtime.Dressing.LookProfile.Style, Is.EqualTo(Hardlight.Runtime.Dressing.FlatKitStyle.Bold), "and back to Bold");
                Assert.That(PlayerPrefs.GetInt(Hardlight.Runtime.Dressing.LookProfile.ShaderKey, -1), Is.EqualTo((int)Hardlight.Runtime.Dressing.ShaderLook.FlatKit), "a Shift+T pick is saved like a Settings pick");
            }
            finally { if (had) PlayerPrefs.SetInt(Hardlight.Runtime.Dressing.LookProfile.ShaderKey, old); else PlayerPrefs.DeleteKey(Hardlight.Runtime.Dressing.LookProfile.ShaderKey); if (hadSt) PlayerPrefs.SetInt(Hardlight.Runtime.Dressing.LookProfile.StyleKey, oldSt); else PlayerPrefs.DeleteKey(Hardlight.Runtime.Dressing.LookProfile.StyleKey); Hardlight.Runtime.Dressing.LookProfile.LoadShader((int)was); Hardlight.Runtime.Dressing.LookProfile.LoadStyle((int)wasSt); }
        }

        [Test]
        public void FlatKitStyle_DefaultsToCleanInkCyclesFourAndSavesApart()
        {
            var K = Hardlight.Runtime.Dressing.LookProfile.StyleKey;
            var was = Hardlight.Runtime.Dressing.LookProfile.Style;
            bool had = PlayerPrefs.HasKey(K); int old = PlayerPrefs.GetInt(K, -1);
            try
            {
                PlayerPrefs.DeleteKey(K);
                Assert.That(Hardlight.Runtime.Dressing.LookProfile.DefaultStyle, Is.EqualTo(Hardlight.Runtime.Dressing.FlatKitStyle.Bold), "B is the default (GDD-D278)");
                Assert.That(Hardlight.Runtime.Dressing.LookProfile.SavedStyle, Is.EqualTo(Hardlight.Runtime.Dressing.FlatKitStyle.Bold));
                CollectionAssert.AreEqual(new[] { "Clean ink", "Bold", "Two band", "Comic" }, Hardlight.Runtime.Dressing.LookProfile.StyleNames);
                var s = Hardlight.Runtime.Dressing.FlatKitStyle.CleanInk;
                for (int i = 0; i < 4; i++) s = Hardlight.Runtime.Dressing.LookProfile.NextStyle(s);
                Assert.That(s, Is.EqualTo(Hardlight.Runtime.Dressing.FlatKitStyle.CleanInk), "four steps come back round");
                Hardlight.Runtime.Dressing.LookProfile.SavedStyle = Hardlight.Runtime.Dressing.FlatKitStyle.Comic;
                Assert.That(Hardlight.Runtime.Dressing.LookProfile.Style, Is.EqualTo(Hardlight.Runtime.Dressing.FlatKitStyle.Comic));
                Assert.That(PlayerPrefs.GetInt(K), Is.EqualTo(3));
                PlayerPrefs.SetInt(K, 9);
                Assert.That(Hardlight.Runtime.Dressing.LookProfile.SavedStyle, Is.EqualTo(Hardlight.Runtime.Dressing.FlatKitStyle.Bold), "an odd saved value is the default");
                Hardlight.Runtime.Dressing.LookProfile.LoadStyle(-2); Assert.That(Hardlight.Runtime.Dressing.LookProfile.Style, Is.EqualTo(Hardlight.Runtime.Dressing.FlatKitStyle.Bold));
                var b = Hardlight.Runtime.Dressing.HlFlatKitOutline.Preset(Hardlight.Runtime.Dressing.FlatKitStyle.Bold); var a = Hardlight.Runtime.Dressing.HlFlatKitOutline.Preset(Hardlight.Runtime.Dressing.FlatKitStyle.CleanInk);
                Assert.That(b.Thickness, Is.GreaterThan(a.Thickness)); Assert.That(b.Color && !a.Color, Is.True, "Bold adds colour edges");
                Assert.That(Hardlight.Runtime.Dressing.HlFlatKitOutline.Preset(Hardlight.Runtime.Dressing.FlatKitStyle.Comic).Edge.b, Is.GreaterThan(0.2f), "Comic outlines blue-violet");
                Hardlight.Runtime.Dressing.HlFlatKitOutline.Sync(false);   // no pack or no renderer: a no-op, never an exception
            }
            finally { if (had) PlayerPrefs.SetInt(K, old); else PlayerPrefs.DeleteKey(K); Hardlight.Runtime.Dressing.LookProfile.LoadStyle((int)was); }
        }

        [Test]
        public void ShaderLook_PicksOneOfFiveAndFlatKeepsModelColours()
        {
            var was = Hardlight.Runtime.Dressing.LookProfile.Shader; bool v2 = HlLook.InkV2;
            float steps = Hardlight.Runtime.Dressing.LookProfile.FlatSteps, shadow = Hardlight.Runtime.Dressing.LookProfile.FlatShadow, grade = Hardlight.Runtime.Dressing.LookProfile.FlatGrade;
            int raised = 0; System.Action on = () => raised++;
            Hardlight.Runtime.Dressing.LookProfile.Changed += on;
            try
            {
                HlLook.InkV2 = true;
                Assert.That(Hardlight.Runtime.Dressing.LookProfile.ShaderNames.Length, Is.EqualTo(7), "one Settings button per look");
                Hardlight.Runtime.Dressing.LookProfile.SetShader("cel"); raised = 0;
                Assert.That(HlLook.CelActive, Is.True, "CEL is today's look");
                Assert.That(HlLook.CelGlobal(true, 0.4f, true).x, Is.EqualTo(2f), "CEL ALL marks the world");
                Hardlight.Runtime.Dressing.LookProfile.SetShader("ink"); Assert.That(HlLook.CelActive, Is.False); Assert.That(raised, Is.EqualTo(1));
                Hardlight.Runtime.Dressing.LookProfile.SetShader("ink"); Assert.That(raised, Is.EqualTo(1), "no change, no Changed");
                Hardlight.Runtime.Dressing.LookProfile.SetShader("celall"); Assert.That(HlLook.CelActive, Is.True);
                Hardlight.Runtime.Dressing.LookProfile.SetShader("flat"); Assert.That(Hardlight.Runtime.Dressing.LookProfile.Flat, Is.True); Assert.That(HlLook.CelActive, Is.False);
                StringAssert.Contains("shader flat", Hardlight.Runtime.Dressing.LookProfile.Describe());
                Assert.Throws<System.ArgumentException>(() => Hardlight.Runtime.Dressing.LookProfile.SetShader("oil"));
                Hardlight.Runtime.Dressing.LookProfile.LoadShader(99); Assert.That(Hardlight.Runtime.Dressing.LookProfile.Shader, Is.EqualTo(Hardlight.Runtime.Dressing.ShaderLook.FlatKit), "a bad saved value is the default, Flat Kit (GDD-D278)");
                Hardlight.Runtime.Dressing.LookProfile.SetFlatValue("flatsteps", "9"); Assert.That(Hardlight.Runtime.Dressing.LookProfile.FlatSteps, Is.EqualTo(4f));
                Hardlight.Runtime.Dressing.LookProfile.SetFlatValue("flatshadow", "0"); Assert.That(Hardlight.Runtime.Dressing.LookProfile.FlatShadow, Is.EqualTo(0.2f));
                Hardlight.Runtime.Dressing.LookProfile.SetFlatValue("flatgrade", "2"); Assert.That(Hardlight.Runtime.Dressing.LookProfile.FlatGrade, Is.EqualTo(1f));
                Assert.That(HlLook.FlatGlobal(false, 2f, 0.55f, 0f), Is.EqualTo(Vector4.zero));
                var g = HlLook.FlatGlobal(true, 2f, 0.55f, 0f);
                Assert.That(g.x, Is.EqualTo(1f)); Assert.That(g.y, Is.EqualTo(2f)); Assert.That(g.w, Is.EqualTo(0f), "grade 0: the model's own colours");
                var t = HlLook.FlatShadowTint(0.55f);
                Assert.That(t.z, Is.GreaterThan(t.x), "the shadow leans cool"); Assert.That(t.x, Is.GreaterThan(0.3f), "never black");
            }
            finally
            {
                Hardlight.Runtime.Dressing.LookProfile.Changed -= on;
                Hardlight.Runtime.Dressing.LookProfile.FlatSteps = steps; Hardlight.Runtime.Dressing.LookProfile.FlatShadow = shadow; Hardlight.Runtime.Dressing.LookProfile.FlatGrade = grade;
                Hardlight.Runtime.Dressing.LookProfile.LoadShader((int)was); HlLook.InkV2 = v2;
            }
        }

        [Test]
        public void FlatLook_GivesTheWorldItsOwnCleanerPaletteAndKeepsStateColours()
        {
            var was = Hardlight.Runtime.Dressing.LookProfile.Shader;
            bool uc = Hardlight.Runtime.Dressing.BoardPalette.UndercityLevel, fg = Hardlight.Runtime.Dressing.BoardPalette.FoundryGround;
            try
            {
                Hardlight.Runtime.Dressing.BoardPalette.UndercityLevel = false; Hardlight.Runtime.Dressing.BoardPalette.FoundryGround = false;
                Hardlight.Runtime.Dressing.LookProfile.LoadShader((int)Hardlight.Runtime.Dressing.ShaderLook.Cel);
                var inkStreet = Hardlight.Runtime.Dressing.BoardPalette.District(Hardlight.Gen.Ink.Street, Color.black, Hardlight.Runtime.Dressing.Band.Avenue);
                var inkSlate = Hardlight.Runtime.Dressing.BoardPalette.District(Hardlight.Gen.Ink.Slate, Color.black, Hardlight.Runtime.Dressing.Band.Avenue);
                Hardlight.Runtime.Dressing.LookProfile.LoadShader((int)Hardlight.Runtime.Dressing.ShaderLook.Flat);
                var flatStreet = Hardlight.Runtime.Dressing.BoardPalette.District(Hardlight.Gen.Ink.Street, Color.black, Hardlight.Runtime.Dressing.Band.Avenue);
                var flatSlate = Hardlight.Runtime.Dressing.BoardPalette.District(Hardlight.Gen.Ink.Slate, Color.black, Hardlight.Runtime.Dressing.Band.Avenue);
                Assert.That(flatStreet, Is.Not.EqualTo(inkStreet), "FLAT has its own street colour");
                Color.RGBToHSV(inkStreet, out _, out _, out _);
                Assert.That(flatStreet.b - flatStreet.r, Is.LessThan(inkStreet.b - inkStreet.r), "the street is less blue-grey");
                Color.RGBToHSV(inkSlate, out _, out float s0, out _); Color.RGBToHSV(flatSlate, out _, out float s1, out _);
                Assert.That(s1, Is.GreaterThan(s0 + 0.15f), "the colour blocks are more saturated");
                Assert.That(Hardlight.Runtime.Dressing.BoardPalette.FlatBase(Hardlight.Gen.Ink.Stone, Color.black), Is.EqualTo(Hardlight.Runtime.StatePalette.Grey), "State grey stays canon");
                Assert.That(Hardlight.Runtime.Dressing.BoardPalette.FlatBase(Hardlight.Gen.Ink.Rail, Color.black), Is.EqualTo(Hardlight.Runtime.StatePalette.Gunmetal), "State gunmetal stays canon");
            }
            finally { Hardlight.Runtime.Dressing.LookProfile.LoadShader((int)was); Hardlight.Runtime.Dressing.BoardPalette.UndercityLevel = uc; Hardlight.Runtime.Dressing.BoardPalette.FoundryGround = fg; }
        }

        [Test]
        public void CelLook_DefaultsOnAndTunablesClampAndOnlyShowsOverInkV2()
        {
            bool v2 = Hardlight.Runtime.Feel.HlLook.InkV2;
            float band = Hardlight.Runtime.Dressing.LookProfile.CelBand, line = Hardlight.Runtime.Dressing.LookProfile.CelLine, enemy = Hardlight.Runtime.Dressing.LookProfile.CelEnemyLine;
            var shader = Hardlight.Runtime.Dressing.LookProfile.Shader;
            try
            {
                Assert.That(Hardlight.Runtime.Dressing.LookProfile.DefaultShader, Is.EqualTo(Hardlight.Runtime.Dressing.ShaderLook.FlatKit), "Flat Kit: Bold is the default look (kr0 2026-12-07, GDD-D278)");
                Hardlight.Runtime.Dressing.LookProfile.LoadShader((int)Hardlight.Runtime.Dressing.ShaderLook.Cel);   // the cel switch below is the CEL look's
                Assert.That(Hardlight.Runtime.Dressing.LookProfile.Get("cel"), Is.True, "cel defaults on (kr0 2026-11-18)");
                Hardlight.Runtime.Dressing.LookProfile.Set("cel", false); Assert.That(Hardlight.Runtime.Dressing.LookProfile.Cel, Is.False);
                StringAssert.Contains("cel off", Hardlight.Runtime.Dressing.LookProfile.Describe());
                Hardlight.Runtime.Dressing.LookProfile.SetAll(true); Assert.That(Hardlight.Runtime.Dressing.LookProfile.Cel, Is.True, "look new turns cel back on");
                Hardlight.Runtime.Dressing.LookProfile.SetCelValue("celband", "2"); Assert.That(Hardlight.Runtime.Dressing.LookProfile.CelBand, Is.EqualTo(0.95f));
                Hardlight.Runtime.Dressing.LookProfile.SetCelValue("celline", "12"); Assert.That(Hardlight.Runtime.Dressing.LookProfile.CelLine, Is.EqualTo(12f));
                Hardlight.Runtime.Dressing.LookProfile.SetCelValue("celenemy", "0"); Assert.That(Hardlight.Runtime.Dressing.LookProfile.CelEnemyLine, Is.EqualTo(1f));
                Assert.Throws<System.ArgumentException>(() => Hardlight.Runtime.Dressing.LookProfile.SetCelValue("celband", "x"));
                Hardlight.Runtime.Feel.HlLook.InkV2 = false; Assert.That(Hardlight.Runtime.Feel.HlLook.CelActive, Is.False, "cel rides on ink v2");
                Hardlight.Runtime.Feel.HlLook.InkV2 = true; Assert.That(Hardlight.Runtime.Feel.HlLook.CelActive, Is.True);
                Assert.That(Hardlight.Runtime.Feel.HlLook.CelGlobal(false, 0.4f), Is.EqualTo(Vector4.zero));
                Assert.That(Hardlight.Runtime.Feel.HlLook.CelGlobal(true, 0.4f).x, Is.EqualTo(1f));
                // web report 780fed51: the FLAT/CEL lines are half what they were (mech 4.5, enemies 2.5 px at 1080p), enemies under the mech
                Assert.That(Hardlight.Runtime.Dressing.LookProfile.DefaultCelLine, Is.EqualTo(4.5f));
                Assert.That(Hardlight.Runtime.Dressing.LookProfile.DefaultCelEnemyLine, Is.EqualTo(2.5f));
                // the mech line still fits the flood at 1080p, 1440p and 2160p
                foreach (int h in new[] { 1080, 1440, 2160 })
                {
                    float px = Hardlight.Runtime.Feel.HlLook.ActorLinePx(Hardlight.Runtime.Dressing.LookProfile.DefaultCelLine, h);
                    int first = Hardlight.Runtime.Feel.HlLook.JfaFirstStep(px + 2f);
                    Assert.That(first * 2 - 1, Is.GreaterThanOrEqualTo(Mathf.CeilToInt(px + 2f)), "flood reach at " + h);
                }
            }
            finally
            {
                Hardlight.Runtime.Dressing.LookProfile.LoadShader((int)shader);
                Hardlight.Runtime.Feel.HlLook.InkV2 = v2;
                Hardlight.Runtime.Dressing.LookProfile.CelBand = band; Hardlight.Runtime.Dressing.LookProfile.CelLine = line; Hardlight.Runtime.Dressing.LookProfile.CelEnemyLine = enemy;
                Hardlight.Runtime.Dressing.LookProfile.SetAll(true);
            }
        }

        [Test]
        public void JfaShader_HasMaskInitAndStepPasses()
        {
            var s = HlShaderRefs.Find("Hardlight/InkJfa");
            Assert.That(s, Is.Not.Null);
            Assert.That(s.passCount, Is.EqualTo(4));   // InkJumpFlood.MaskPass 0, InitPass 1, StepPass 2, EnemyMaskPass 3
        }

        [Test]
        public void CrewPalettes_HaveNoGovernmentRed()
        {
            Assert.That(TripoKit.CrewPalettes.Length, Is.GreaterThanOrEqualTo(5));
            foreach (var p in TripoKit.CrewPalettes)
                foreach (var c in new[] { p.BodyDark, p.BodyLight, p.AccentDark, p.AccentLight })
                    Assert.That(HlPalette.IsGovernmentRed(c), Is.False, p.Frame + " " + ColorUtility.ToHtmlStringRGB(c));
        }

        [Test]
        public void CrewPalettes_DarkIsDarkerThanLight()
        {
            foreach (var p in TripoKit.CrewPalettes)
            {
                Assert.That(p.BodyDark.grayscale, Is.LessThan(p.BodyLight.grayscale), p.Frame + " body");
                Assert.That(p.AccentDark.grayscale, Is.LessThan(p.AccentLight.grayscale), p.Frame + " accent");
            }
        }

        [Test]
        public void GovernmentGrade_HasNoCrewPinkOrCyan()
        {
            foreach (var c in TripoKit.GovGrade) Assert.That(IsCrewNeon(c), Is.False, ColorUtility.ToHtmlStringRGB(c));
            Assert.That(IsCrewNeon(HlPalette.Hex("ff4f9a")), Is.True, "the check itself sees crew pink");
            Assert.That(IsCrewNeon(HlPalette.Hex("38e1ff")), Is.True, "the check itself sees crew cyan");
        }

        [Test]
        public void CrewPalette_UnknownFrameFallsBackToTheFirst()
        {
            Assert.That(TripoKit.CrewPalette("nobody").Frame, Is.EqualTo(TripoKit.CrewPalettes[0].Frame));
            Assert.That(TripoKit.CrewPalette("tim-o").Frame, Is.EqualTo("tim-o"));
        }

        [Test]
        public void JfaFirstStep_IsAPowerOfTwoWhoseStepsCoverTheReach()
        {
            for (float px = 0.5f; px <= 40f; px += 0.5f)
            {
                int first = HlLook.JfaFirstStep(px);
                Assert.That(Mathf.IsPowerOfTwo(first), Is.True, "px " + px);
                Assert.That(2 * first - 1, Is.GreaterThanOrEqualTo(Mathf.CeilToInt(px)), "px " + px);   // N + N/2 + ... + 1
                Assert.That(first, Is.LessThanOrEqualTo(Mathf.Max(1, Mathf.CeilToInt(px))), "no wasted pass, px " + px);
            }
            Assert.That(HlLook.JfaFirstStep(8f), Is.EqualTo(8));
            Assert.That(HlLook.JfaFirstStep(7f), Is.EqualTo(4));
        }

        [Test]
        public void ActorLinePx_ScalesWithHeightAndClamps()
        {
            Assert.That(HlLook.ActorLinePx(6f, 1080), Is.EqualTo(6f).Within(1e-4f));
            Assert.That(HlLook.ActorLinePx(6f, 2160), Is.EqualTo(12f).Within(1e-4f));
            Assert.That(HlLook.ActorLinePx(6f, 540), Is.EqualTo(3f).Within(1e-4f));   // render scale 0.5 of 1080p: the same share of the screen, no 0.6 floor
            Assert.That(HlLook.ActorLinePx(6f, 300), Is.EqualTo(1.6667f).Within(1e-3f));
            Assert.That(HlLook.ActorLinePx(3f, 300), Is.EqualTo(1.5f), "a 1.5 px floor keeps a far-scaled line drawable");
            Assert.That(HlLook.ActorLinePx(100f, 1080), Is.EqualTo(24f));
            Assert.That(HlLook.ActorLinePx(0f, 1080), Is.EqualTo(1.5f));
        }

        [Test]
        public void PaperGrain_TilesAndCentresOnHalf()
        {
            var t = HlLook.MakePaper(128, true);
            try
            {
                Assert.That(t.wrapMode, Is.EqualTo(TextureWrapMode.Repeat));
                var px = t.GetPixelData<byte>(0);
                int n = 128;
                double sum = 0, seamX = 0, inner = 0;
                for (int i = 0; i < px.Length; i++) sum += px[i];
                for (int y = 0; y < n; y++)
                {
                    seamX += Mathf.Abs(px[y * n + n - 1] - px[y * n]);          // across the wrap
                    inner += Mathf.Abs(px[y * n + n / 2] - px[y * n + n / 2 - 1]); // an ordinary neighbour pair
                }
                double mean = sum / px.Length / 255.0;
                Assert.That(mean, Is.InRange(0.4, 0.6));
                Assert.That(seamX / n, Is.LessThanOrEqualTo(inner / n * 2.0 + 2.0), "the wrap is no rougher than the inside");
            }
            finally { Object.DestroyImmediate(t); }
        }

        [Test]
        public void IsActor_OnlyMechAndEnemyParts()
        {
            Assert.That(TripoKit.IsActor(new TripoAsset { Name = "breaker-torso" }), Is.True);
            Assert.That(TripoKit.IsActor(new TripoAsset { Name = "police-walker" }), Is.True);
            Assert.That(TripoKit.IsActor(new TripoAsset { Name = "riot-drone" }), Is.True);
            Assert.That(TripoKit.IsActor(new TripoAsset { Name = "rubble-pile" }), Is.False);
            Assert.That(TripoKit.IsActor(new TripoAsset { Name = "ac-unit" }), Is.False);
            Assert.That(TripoKit.IsActor(new TripoAsset { Name = "skybridge" }), Is.False);
            Assert.That(TripoKit.IsActor(new TripoAsset { Name = "box" }), Is.False);
            Assert.That(TripoKit.IsActor(null), Is.False);
        }

        [Test]
        public void Mount_SetsTheActorLayerOnlyOnActors()
        {
            var m = new Mesh { vertices = new[] { Vector3.zero, Vector3.one, Vector3.right } };
            m.RecalculateBounds();
            var parent = new GameObject("p").transform;
            try
            {
                var mat = new Material(Shader.Find("Hidden/InternalErrorShader"));
                var actor = TripoKit.Mount(parent, new TripoAsset { Name = "breaker-leg", Mesh = m }, 0f, 1f, Vector3.zero, Vector3.zero, mat, "a");
                var prop = TripoKit.Mount(parent, new TripoAsset { Name = "dumpster-crates", Mesh = m }, 0f, 1f, Vector3.zero, Vector3.zero, mat, "b");
                Assert.That(actor.GetComponent<MeshRenderer>().renderingLayerMask & HlLook.ActorLayer, Is.EqualTo(HlLook.ActorLayer));
                Assert.That(prop.GetComponent<MeshRenderer>().renderingLayerMask & HlLook.ActorLayer, Is.EqualTo(0u));
            }
            finally { Object.DestroyImmediate(parent.gameObject); Object.DestroyImmediate(m); }
        }

        // ---- enemy primitives: real views through EnemyView.Make

        // in the mask: enemy parts carry EnemyLayer alone now (the mask pass drew a part on both layers twice), mech parts ActorLayer
        static bool OnActorLayer(Renderer r) => (r.renderingLayerMask & (HlLook.ActorLayer | HlLook.EnemyLayer)) != 0u;
        static bool Glows(Renderer r) => r.sharedMaterial.GetColor("_EmissionColor").maxColorComponent > 0f;
        static bool GlowsAny(Renderer r) { foreach (var m in r.sharedMaterials) if (m.GetColor("_EmissionColor").maxColorComponent > 0f) return true; return false; }
        static EnemyView Make(Transform parent, EnemyKind kind) =>
            EnemyView.Make(parent, new Enemy { Id = 1, Kind = kind, R = 2.7f, H = 7.2f });

        [Test]
        public void Bulwark_BodyAndShieldGetTheActorLayer()
        {
            var parent = new GameObject("p").transform;
            try
            {
                var v = Make(parent, EnemyKind.Bulwark).transform;
                Assert.That(OnActorLayer(v.Find("scale/Body/Sphere").GetComponent<Renderer>()), Is.True, "the walker shell");
                Assert.That(OnActorLayer(v.Find("shield/Cube").GetComponent<Renderer>()), Is.True, "the shield slab");
            }
            finally { Object.DestroyImmediate(parent.gameObject); }
        }

        [Test]
        public void Bulwark_TellAndMarkStayOffTheActorLayer()
        {
            var parent = new GameObject("p").transform;
            try
            {
                var v = Make(parent, EnemyKind.Bulwark).transform;
                var tell = v.Find("scale/Body/tell").GetComponentsInChildren<Renderer>(true);
                var mark = v.Find("mark").GetComponentsInChildren<Renderer>(true);
                Assert.That(tell, Is.Not.Empty); Assert.That(mark, Is.Not.Empty);
                foreach (var r in tell) Assert.That(OnActorLayer(r), Is.False, "tell " + r.name);
                foreach (var r in mark) Assert.That(OnActorLayer(r), Is.False, "mark " + r.name);
            }
            finally { Object.DestroyImmediate(parent.gameObject); }
        }

        [TestCase(EnemyKind.Sniper)]
        [TestCase(EnemyKind.Tick)]
        [TestCase(EnemyKind.Bulwark)]
        [TestCase(EnemyKind.Boss)]
        public void RosterView_MarksMeshesAndGlowsButNoTellOrLine(EnemyKind kind)
        {
            var parent = new GameObject("p").transform;
            try
            {
                int solid = 0, glow = 0;
                foreach (var r in Make(parent, kind).GetComponentsInChildren<Renderer>(true))
                {
                    if (r is SkinnedMeshRenderer) { solid++; if (GlowsAny(r)) glow++; Assert.That(OnActorLayer(r), Is.True, "skinned " + r.name); }   // the baked sniper: one renderer, a submesh per material
                    else if (!(r is MeshRenderer)) Assert.That(OnActorLayer(r), Is.False, "line " + r.name);
                    else if (r.transform.parent.name == "tell") Assert.That(OnActorLayer(r), Is.False, "tell " + r.name);
                    else if (Glows(r)) { glow++; Assert.That(OnActorLayer(r), Is.True, "glow " + r.name); }
                    else { solid++; Assert.That(OnActorLayer(r), Is.True, "solid " + r.name); }
                }
                Assert.That(solid, Is.GreaterThan(0)); Assert.That(glow, Is.GreaterThan(0));
            }
            finally { Object.DestroyImmediate(parent.gameObject); }
        }

        // With Tripo on, the primitive twin is not built at Make (mob performance): the first F1 builds it, marked and hidden/shown with the rest.
        [TestCase(EnemyKind.Walker)]
        [TestCase(EnemyKind.Drone)]
        public void PrimitiveFallback_IsBuiltAndMarkedOnTheFirstF1(EnemyKind kind)
        {
            bool before = TripoKit.Enabled;
            TripoKit.Set(true);
            var parent = new GameObject("p").transform;
            EnemyView v = null;
            try
            {
                v = Make(parent, kind);
                Assert.That(v.transform.Find("scale"), Is.Null, "no twin while Tripo shows");
                TripoKit.Set(false);                                  // F1: the primitives are built now, marked and shown
                var prim = v.transform.Find("scale");
                Assert.That(prim.gameObject.activeSelf, Is.True, "the primitives show");
                TripoKit.Set(true);
                Assert.That(prim.gameObject.activeSelf, Is.False, "Tripo hides the primitives");
                int marked = 0;
                foreach (var r in prim.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (r.transform.parent.name == "tell") { Assert.That(OnActorLayer(r), Is.False, "tell " + r.name); continue; }
                    marked++; Assert.That(OnActorLayer(r), Is.True, "part " + r.name);
                }
                Assert.That(marked, Is.GreaterThan(0));
            }
            finally
            {
                if (v != null) TripoKit.Unregister(v);   // OnDestroy does not run in EditMode
                Object.DestroyImmediate(parent.gameObject);
                TripoKit.Set(before);
            }
        }
    }
}
