using System.Collections.Generic;
using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Tech-artist slice K (BOARD.md, Juggernaut extraction boss plan item 9; kr0 2026-11-14 "too mono tone", 2026-11-16 "red, gun metal, white,
    // grey, sodium orange"): the State colour family behind LookProfile.StateFleet (0 old one-red grey, 1 the red ramp, 2 the family).
    // View logic only; no rule is read and no Sim file is touched.
    public class HardlightStateSkinTests
    {
        static readonly StateRole[] Roles = { StateRole.Walker, StateRole.WalkerLeg, StateRole.Drone, StateRole.Tick, StateRole.TickLeg };

        [SetUp] public void On() { LookProfile.SetAll(true); TripoKit.ResetGrade(); }
        [TearDown] public void Off() { LookProfile.SetAll(true); TripoKit.ResetGrade(); }

        static Material Mat(string name)
        {
            var sh = HlPalette.Lit != null ? HlPalette.Lit : Shader.Find("Hidden/InternalErrorShader");
            return new Material(sh) { name = name };
        }

        // material colours round-trip through half precision, so compare with a tolerance
        static readonly System.Func<Color, Color, bool> Same = (a, b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) + Mathf.Abs(a.a - b.a) < 0.004f;
        static NUnit.Framework.Constraints.EqualConstraint Is_(Color c) => Is.EqualTo(c).Using<Color>((a, b) => Same(a, b) ? 0 : 1);
        static float Hue(Color c) { Color.RGBToHSV(c, out float h, out _, out _); return h * 360f; }
        static bool IsRedHue(Color c) { float h = Hue(c); return h >= 348f || h <= 12f; }
        // the crew's pink and cyan (InkLookTests.IsCrewNeon, the same ranges)
        static bool IsCrewNeon(Color c)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            float deg = h * 360f;
            return ((deg >= 315f && deg <= 350f) || (deg >= 180f && deg <= 200f)) && s > 0.45f && v > 0.5f;
        }
        static bool Distinct(Color a, Color b)
        {
            Color.RGBToHSV(a, out float ha, out float sa, out float va); Color.RGBToHSV(b, out float hb, out float sb, out float vb);
            float dh = Mathf.Abs(Mathf.DeltaAngle(ha * 360f, hb * 360f));
            return (dh > 20f && sa > 0.15f && sb > 0.15f) || Mathf.Abs(va - vb) > 0.15f || Mathf.Abs(sa - sb) > 0.3f;
        }
        static IEnumerable<Color> AllColours()
        {
            foreach (var r in Roles) { var b = StatePalette.Of(r); yield return b.RedDark; yield return b.RedMid; yield return b.RedLight; yield return b.MetalDark; yield return b.MetalMid; yield return b.MetalLight; }
            yield return StatePalette.Bone; yield return StatePalette.BoneDark; yield return StatePalette.HazardLight; yield return StatePalette.HazardDark; yield return StatePalette.Ink;
            yield return StatePalette.Gunmetal; yield return StatePalette.GunmetalLight; yield return StatePalette.GunmetalDark; yield return StatePalette.Grey;
            yield return StatePalette.SodiumAmber; yield return StatePalette.EliteWhiteGold;
            foreach (var c in EliteSkin.GradeFamily) yield return c;
        }

        [Test]
        public void EachUnitHasARedBlockThatPassesIsGovernmentRedAndItsHueIsTheRoleColour()
        {
            foreach (var r in Roles)
            {
                var b = StatePalette.Of(r);
                Assert.That(HlPalette.IsGovernmentRed(b.RedMid), Is.True, r + " mid");
                Assert.That(HlPalette.IsGovernmentRed(b.RedLight), Is.True, r + " light");
                Assert.That(IsRedHue(b.RedMid), Is.True, r + " mid hue " + Hue(b.RedMid));
                Assert.That(IsRedHue(b.RedLight), Is.True, r + " light hue " + Hue(b.RedLight));
            }
            Assert.That(HlPalette.IsGovernmentRed(EliteSkin.GradeFamily[1]), Is.True, "the Elite's deep red");
            Assert.That(IsRedHue(EliteSkin.GradeFamily[1]), Is.True);
        }

        [Test]
        public void NoStateColourIsCrewPinkOrCyan()
        {
            foreach (var c in AllColours()) Assert.That(IsCrewNeon(c), Is.False, ColorUtility.ToHtmlStringRGB(c));
            Assert.That(IsCrewNeon(HlPalette.Hex("ff4f9a")) && IsCrewNeon(HlPalette.Hex("38e1ff")), Is.True, "the check sees the crew's colours");
            foreach (var r in Roles) Assert.That(Mathf.Abs(Mathf.DeltaAngle(Hue(StatePalette.Of(r).RedLight), Hue(HlPalette.Hex("ff4f9a")))), Is.GreaterThan(25f), r + " is not within 25 degrees of crew pink");
        }

        [Test]
        public void EachUnitHasAtLeastThreeDistinctBlocks()
        {
            foreach (var r in Roles)
            {
                var b = StatePalette.Of(r);
                var blocks = new List<Color> { b.RedMid, b.MetalMid, StatePalette.SodiumAmber };
                if (b.Hazard) blocks.Add(StatePalette.HazardLight);
                if (b.Bone > 0f) blocks.Add(StatePalette.Bone);
                int distinctFromAll = 0;
                for (int i = 0; i < blocks.Count; i++)
                {
                    bool ok = true;
                    for (int j = 0; j < blocks.Count; j++) if (i != j && !Distinct(blocks[i], blocks[j])) ok = false;
                    if (ok) distinctFromAll++;
                }
                Assert.That(blocks.Count, Is.GreaterThanOrEqualTo(3), r.ToString());
                Assert.That(distinctFromAll, Is.GreaterThanOrEqualTo(3), r + ": blocks differ in hue or value");
            }
        }

        [Test]
        public void RoleRedAndGunmetalMidsDifferByAtLeastAnEighthOfGrayscale()
        {
            foreach (var r in Roles)
            {
                var b = StatePalette.Of(r);
                Assert.That(Mathf.Abs(b.RedMid.grayscale - b.MetalMid.grayscale), Is.GreaterThanOrEqualTo(0.08f), r.ToString());
            }
        }

        [Test]
        public void HazardAndOrangeAreNotRed()
        {
            foreach (var c in new[] { StatePalette.HazardLight, StatePalette.HazardDark, StatePalette.SodiumAmber })
            {
                Assert.That(IsRedHue(c), Is.False, ColorUtility.ToHtmlStringRGB(c));
                Assert.That(Hue(c), Is.InRange(25f, 55f));
            }
            Assert.That(Hue(StatePalette.SodiumAmber), Is.LessThan(Hue(StatePalette.HazardLight)), "orange sits between red and hazard yellow");
            Assert.That(Hue(StatePalette.Bone), Is.InRange(25f, 55f)); Assert.That(StatePalette.Bone.grayscale, Is.GreaterThan(0.8f), "bone is near white");
        }

        [Test]
        public void TheRedTellsKeepTheirColours()
        {
            Assert.That(HlPalette.GovGlow, Is.EqualTo(HlPalette.Hex("ff2a3c")));
            Assert.That(RosterLook.LineColour, Is.EqualTo(new Color(1f, 0.1f, 0.14f)));
            Assert.That(RosterLook.Laser, Is.EqualTo(new Color(1f, 0.16f, 0.2f)));
            Assert.That(StatePalette.LensColour(true), Is.EqualTo(HlPalette.GovGlow), "the hunting lens is the tell red");
            Assert.That(HlPalette.IsGovernmentRed(StatePalette.LensColour(true)), Is.True);
            Assert.That(HlPalette.IsGovernmentRed(HlPalette.GovGlow), Is.True);
        }

        [Test]
        public void TheLensIsAmberUntilTheUnitCommits()
        {
            Assert.That(StatePalette.LensIsRed(EState.Hunt), Is.False); Assert.That(StatePalette.LensIsRed(EState.Recover), Is.False); Assert.That(StatePalette.LensIsRed(EState.Block), Is.False);
            foreach (var s in new[] { EState.Tell, EState.Charge, EState.Jump, EState.Slam, EState.Roar, EState.Grab, EState.Throw }) Assert.That(StatePalette.LensIsRed(s), Is.True, s.ToString());
            Assert.That(StatePalette.LensColour(false), Is.EqualTo(StatePalette.SodiumAmber));
        }

        // ---- the A/B: the old fleets give exactly their old values

        static readonly string[] Colours = { "_GradeDark", "_GradeMid", "_GradeLight", "_GradeBodyDark", "_GradeBodyLight", "_GradeAccDark", "_GradeAccLight" };

        [Test]
        public void FleetZeroAndOneGiveTheirOldResults()
        {
            var hull = Mat("tripo walker-body"); var leg = Mat("tripo walker-leg"); TripoKit.MarkLeg(leg);
            try
            {
                LookProfile.SetStateFleet(1);
                TripoKit.GradeGov(hull, StateRole.Walker); TripoKit.GradeGov(leg, StateRole.WalkerLeg);
                Assert.That(hull.GetVector("_GradeSplitAt"), Is.EqualTo(new Vector4(0.04f, 0.14f, 1f, 0f)), "the crew's blue-minus-red split");
                Assert.That(hull.GetColor("_GradeDark"), Is_(TripoKit.GovGrade[0])); Assert.That(hull.GetColor("_GradeMid"), Is_(TripoKit.GovGrade[1]));
                Assert.That(hull.GetColor("_GradeBodyLight"), Is_(TripoKit.GovGrade[2])); Assert.That(hull.GetColor("_GradeAccLight"), Is_(TripoKit.GovLegLight));
                Assert.That(leg.GetColor("_GradeBodyLight"), Is_(TripoKit.GovLegLight)); Assert.That(leg.GetColor("_GradeAccLight"), Is_(TripoKit.GovGrade[1]));
                Assert.That(hull.GetFloat("_GradeKeep"), Is.EqualTo(0.08f).Within(1e-5f), "EnemyView.Tripo's old 0.08"); Assert.That(leg.GetFloat("_GradeKeep"), Is.EqualTo(0.05f).Within(1e-5f));
                Assert.That(hull.GetVector("_GradeTrimAt").z, Is.EqualTo(0f), "no third block"); Assert.That(hull.GetColor("_SkinLight").a, Is.EqualTo(0f), "no lamp repaint");
                Assert.That(hull.GetColor("_GradeBone").a, Is.EqualTo(0f));

                LookProfile.SetStateFleet(0);
                TripoKit.RegradeGov();
                Assert.That(hull.GetVector("_GradeSplitAt").z, Is.EqualTo(0f), "one block, as look old"); Assert.That(hull.GetColor("_GradeMid"), Is_(TripoKit.GovGradeOld[1]));
                Assert.That(hull.GetVector("_GradeTrimAt").z, Is.EqualTo(0f)); Assert.That(hull.GetColor("_SkinLight").a, Is.EqualTo(0f));
                Assert.That(hull.GetFloat("_GradeKeep"), Is.EqualTo(0.08f).Within(1e-5f));
                // look old (StateSkin off) is the same one block whatever StateFleet says
                LookProfile.SetStateFleet(2); LookProfile.Set("stateskin", false); TripoKit.RegradeGov();
                Assert.That(LookProfile.Fleet, Is.EqualTo(0)); Assert.That(hull.GetColor("_GradeMid"), Is_(TripoKit.GovGradeOld[1]));
            }
            finally { Object.DestroyImmediate(hull); Object.DestroyImmediate(leg); }
        }

        [Test]
        public void FlippingBackFromTheFamilyRestoresTheOldMaterialExactly()
        {
            var fresh = Mat("tripo walker-body"); var flipped = Mat("tripo walker-body");
            try
            {
                LookProfile.SetStateFleet(1);
                TripoKit.GradeGov(fresh, StateRole.Walker);
                LookProfile.SetStateFleet(2); TripoKit.GradeGov(flipped, StateRole.Walker);
                Assert.That(flipped.GetVector("_GradeTrimAt").z, Is.EqualTo(1f), "the family is on");
                LookProfile.SetStateFleet(1); TripoKit.RegradeGov();
                foreach (var p in Colours) Assert.That(flipped.GetColor(p), Is_(fresh.GetColor(p)), p);
                Assert.That(flipped.GetVector("_GradeSplitAt"), Is.EqualTo(fresh.GetVector("_GradeSplitAt")));
                Assert.That(flipped.GetFloat("_GradeKeep"), Is.EqualTo(fresh.GetFloat("_GradeKeep")).Within(1e-6f));
                Assert.That(flipped.GetVector("_GradeTrimAt").z, Is.EqualTo(0f)); Assert.That(flipped.GetColor("_SkinLight").a, Is.EqualTo(0f));
            }
            finally { Object.DestroyImmediate(fresh); Object.DestroyImmediate(flipped); }
        }

        [Test]
        public void FleetTwoWritesTheFamilyOnTheGradedMaterials()
        {
            var hull = Mat("tripo walker-body"); var drone = Mat("tripo riot-drone");
            try
            {
                Assert.That(LookProfile.Fleet, Is.EqualTo(2), "the default is the family");
                TripoKit.GradeGov(hull, StateRole.Walker); TripoKit.GradeGov(drone, StateRole.Drone);
                var wb = StatePalette.Of(StateRole.Walker);
                Assert.That(hull.GetVector("_GradeSplitAt"), Is.EqualTo(new Vector4(wb.RedLo, wb.RedHi, 1f, 1f)), "accent by redness, at the walker's own threshold");
                Assert.That(drone.GetVector("_GradeSplitAt").x, Is.EqualTo(StatePalette.Of(StateRole.Drone).RedLo).Within(1e-6f), "the drone's own threshold");
                Assert.That(hull.GetVector("_GradeTrimAt").z, Is.EqualTo(1f), "hazard on");
                Assert.That(hull.GetColor("_GradeBone").a, Is.GreaterThan(0f), "bone on");
                Assert.That(hull.GetColor("_SkinLight").a, Is.EqualTo(1f), "the bake's lamps are repainted");
                Assert.That(hull.GetColor("_SkinLight").r, Is.EqualTo(StatePalette.SodiumAmber.r).Within(1e-4f));
                Assert.That(HlPalette.IsGovernmentRed(hull.GetColor("_GradeBodyLight")), Is.True); Assert.That(HlPalette.IsGovernmentRed(hull.GetColor("_GradeAccLight")), Is.False, "the accent block is gunmetal");
                Assert.That(drone.GetColor("_GradeAccLight"), Is.Not.EqualTo(hull.GetColor("_GradeAccLight")), "the drone's slate is its own");
                Assert.That(drone.GetColor("_GradeBodyLight"), Is.Not.EqualTo(hull.GetColor("_GradeBodyLight")), "and its role red");
                Assert.That(hull.GetFloat("_GradeKeep"), Is.EqualTo(0f).Within(1e-6f), "the bake's own red does not leak pink");
            }
            finally { Object.DestroyImmediate(hull); Object.DestroyImmediate(drone); }
        }

        [Test]
        public void TheTickIsTheBakeStraightUntilTheFamily()
        {
            var hull = Mat("tripo tick-hull");
            try
            {
                LookProfile.SetStateFleet(1);
                TripoKit.GradeTick(hull, StateRole.Tick);
                Assert.That(hull.GetFloat("_GradeAmount"), Is.EqualTo(0f), "no grade under the old fleets");
                LookProfile.SetStateFleet(2); TripoKit.RegradeGov();
                Assert.That(hull.GetFloat("_GradeAmount"), Is.GreaterThan(0f)); Assert.That(hull.GetVector("_GradeTrimAt").z, Is.EqualTo(1f));
                LookProfile.SetStateFleet(0); TripoKit.RegradeGov();
                Assert.That(hull.GetFloat("_GradeAmount"), Is.EqualTo(0f)); Assert.That(hull.GetColor("_SkinLight").a, Is.EqualTo(0f));
            }
            finally { Object.DestroyImmediate(hull); }
        }

        [Test]
        public void RubbleStaysGreyAtEveryFleet()
        {
            var m = Mat("tripo rubble-pile");
            try
            {
                foreach (int f in new[] { 0, 1, 2 })
                {
                    LookProfile.SetStateFleet(f); TripoKit.GradeRubble(m); TripoKit.RegradeGov();
                    foreach (var p in new[] { "_GradeDark", "_GradeMid", "_GradeLight" }) Assert.That(HlPalette.IsGovernmentRed(m.GetColor(p)), Is.False, f + " " + p);
                    Assert.That(m.GetVector("_GradeTrimAt").z, Is.EqualTo(0f));
                }
            }
            finally { Object.DestroyImmediate(m); }
        }

        [Test]
        public void TheEliteStaysEliteAfterARegradeAndItsGildIsWhiteGold()
        {
            var m = Mat("tripo walker-body");
            try
            {
                TripoKit.GradeGov(m, StateRole.Walker); EliteSkin.ApplyGrade(m);
                Assert.That(m.GetVector("_GradeSplitAt").z, Is.EqualTo(0f), "one block of plates");
                TripoKit.RegradeGov();
                Assert.That(m.GetColor("_GradeMid").r, Is.EqualTo(EliteSkin.GradeFamily[1].r).Within(1e-3f), "still Elite after a regrade");
                Assert.That(m.GetColor("_GradeLight").g, Is.EqualTo(StatePalette.EliteWhiteGold.g).Within(1e-3f), "the gilt end is white-gold");
                Assert.That(m.GetColor("_GradeDark").r, Is.EqualTo(EliteSkin.Grade[0].r).Within(1e-3f));
                Assert.That(EliteSkin.Trim, Is.EqualTo(StatePalette.EliteWhiteGold));
                LookProfile.SetStateFleet(1); TripoKit.RegradeGov();
                Assert.That(m.GetColor("_GradeLight").g, Is.EqualTo(EliteSkin.Grade[2].g).Within(1e-3f), "fleet 1 keeps the old gilt");
                Assert.That(EliteSkin.Trim, Is.EqualTo(EliteSkin.PlateEdge));
            }
            finally { Object.DestroyImmediate(m); }
        }

        [Test]
        public void StateFleetParsesClampsAndRaisesChangedOnce()
        {
            int n = 0; System.Action on = () => n++; LookProfile.Changed += on;
            try
            {
                LookProfile.SetStateFleet("1"); Assert.That(LookProfile.StateFleet, Is.EqualTo(1)); Assert.That(n, Is.EqualTo(1));
                LookProfile.SetStateFleet("1"); Assert.That(n, Is.EqualTo(1), "a repeat changes nothing");
                Assert.Throws<System.ArgumentException>(() => LookProfile.SetStateFleet("3")); Assert.Throws<System.ArgumentException>(() => LookProfile.SetStateFleet("red"));
                LookProfile.SetStateFleet(7); Assert.That(LookProfile.StateFleet, Is.EqualTo(2), "clamped");
                StringAssert.Contains("statefleet 2", LookProfile.Describe());
                LookProfile.Set("stateskin", false); Assert.That(LookProfile.Fleet, Is.EqualTo(0));
                LookProfile.SetAll(true); Assert.That(LookProfile.StateFleet, Is.EqualTo(2), "look new is the family");
            }
            finally { LookProfile.Changed -= on; }
        }

        // ---- the lens: amber until the unit commits; the block is written on a state change only

        [Test]
        public void TheLensSwapIsAWriteOnStateChangeOnly()
        {
            Assume.That(TripoKit.Available(TripoPart.WalkerBody));
            var root = new GameObject("t").transform;
            try
            {
                TripoKit.ResetGrade(); EnemyView.ResetShared();
                var e = new Enemy { Id = 7, Kind = EnemyKind.Walker, R = 2.7f, H = 7.2f, State = EState.Hunt };
                var v = EnemyView.Make(root, e); v.Capture(e);
                Assert.That(v.LensRendererCount, Is.GreaterThan(0), "the walker has a lens");
                v.Render(0f); v.Render(0f);
                Assert.That(v.LensIsRed, Is.False, "amber while it hunts");
                int writes = EnemyView.BlockAppliesForTests;
                for (int i = 0; i < 50; i++) v.Render(0f);
                Assert.That(EnemyView.BlockAppliesForTests, Is.EqualTo(writes), "no property-block write while the state holds");
                long before = System.GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 50; i++) v.Render(0f);
                Assert.That(System.GC.GetAllocatedBytesForCurrentThread() - before, Is.LessThan(2048), "no per-frame allocation in the lens path");
                e.State = EState.Tell; v.Render(0f);
                Assert.That(v.LensIsRed, Is.True, "red once it commits");
                Assert.That(EnemyView.BlockAppliesForTests, Is.EqualTo(writes + 1), "one block write for the change");
                for (int i = 0; i < 20; i++) v.Render(0f);
                Assert.That(EnemyView.BlockAppliesForTests, Is.EqualTo(writes + 1), "and none while it holds");
                e.State = EState.Recover; v.Render(0f);
                Assert.That(v.LensIsRed, Is.False);
                LookProfile.SetStateFleet(1); e.State = EState.Tell; v.Render(0f);
                Assert.That(v.LensIsRed, Is.False, "the old fleets never swap");
            }
            finally { Object.DestroyImmediate(root.gameObject); TripoKit.ResetGrade(); EnemyView.ResetShared(); }
        }
        // ---- round 2 (coordinator, 2026-11-16): per-role redness threshold, lighter gunmetal, a lit floor on metal

        [Test]
        public void EachRoleHasItsOwnRednessThreshold()
        {
            foreach (var r in Roles) { var b = StatePalette.Of(r); Assert.That(b.RedHi, Is.GreaterThan(b.RedLo), r.ToString()); Assert.That(b.RedLo, Is.GreaterThan(0f)); }
            var w = StatePalette.Of(StateRole.Walker); var d = StatePalette.Of(StateRole.Drone); var t = StatePalette.Of(StateRole.Tick);
            Assert.That(d.RedLo, Is.GreaterThan(w.RedLo), "the drone is slate-lean: it needs a redder bake pixel to go red");
            Assert.That(t.RedLo, Is.LessThanOrEqualTo(w.RedLo), "the tick is the red ball");
        }

        [Test]
        public void RedMaskMatchesTheShadersBlocks()
        {
            var w = StatePalette.Of(StateRole.Walker);
            Assert.That(StatePalette.RedMask(new Color(0.69f, 0.07f, 0.07f), w.RedLo, w.RedHi), Is.EqualTo(1f).Within(1e-4f), "a baked red panel");
            Assert.That(StatePalette.RedMask(new Color(0.2f, 0.22f, 0.3f), w.RedLo, w.RedHi), Is.EqualTo(0f).Within(1e-4f), "baked gunmetal");
            Assert.That(StatePalette.RedMask(new Color(0.79f, 0.45f, 0.01f), w.RedLo, w.RedHi), Is.LessThan(0.05f), "baked hazard yellow is not red");
            var src = System.IO.File.ReadAllText("Assets/Hardlight/Shaders/HlInkLit.shader");
            StringAssert.Contains("1.0 - smoothstep(_GradeSplitAt.x, _GradeSplitAt.y, tex.r - max(tex.g, tex.b))", src, "the shader reads the role's threshold");
            StringAssert.Contains("smoothstep(_GradeTrimAt.x, _GradeTrimAt.y, min(tex.r, tex.g) - tex.b)", src);
            StringAssert.Contains("c = max(c, litCol * (0.5 * famMetal));", src, "the lit floor on gunmetal");
            Assert.That(StatePalette.MetalFloor, Is.EqualTo(0.5f));
        }

        [Test]
        public void GunmetalIsTheLighterBlockOnTheWalkerAndDrone()
        {
            foreach (var r in new[] { StateRole.Walker, StateRole.WalkerLeg, StateRole.Drone })
            {
                var b = StatePalette.Of(r);
                Assert.That(b.MetalMid.grayscale, Is.GreaterThan(b.RedMid.grayscale + 0.15f), r + ": grey metal reads apart from the red, never ink-black");
                Assert.That(b.MetalDark.grayscale, Is.GreaterThan(0.06f), r + ": the dark step is still grey");
            }
        }

        // The texture-level proxy for "how red the unit reads": the share of a bake's non-black texels the red block takes (the shader's mask on
        // the linear bake, read back through a blit). Calibrated against staged renders (art/hardlight/playtest/2026-11-16-state-skins/measure-*,
        // walker alone vs the same frame without it, ink pixels excluded): thresholds giving a hull share of 0.20 here (0.25 by a
        // PIL resample) put red at 37 to 62 percent of the walker's lit red-plus-gunmetal pixels (behind and front, day and night); a share of 0.39
        // put it at 60 to 71 percent. So the hull share sits in 0.15 to 0.30.
        static Color[] Texels(TripoPart p)
        {
            var a = TripoKit.Get(p); if (a == null || a.Tex == null) return null;
            var rt = RenderTexture.GetTemporary(160, 160, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            var prev = RenderTexture.active;
            try
            {
                Graphics.Blit(a.Tex, rt); RenderTexture.active = rt;
                var t = new Texture2D(160, 160, TextureFormat.RGBAFloat, false, true);
                t.ReadPixels(new Rect(0, 0, 160, 160), 0, 0); t.Apply();
                var px = t.GetPixels(); Object.DestroyImmediate(t);
                return px;
            }
            finally { RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt); }
        }

        [Test]
        public void TheWalkerReadsAsMixedRedAndGunmetal()
        {
            Assume.That(TripoKit.Available(TripoPart.WalkerBody) && TripoKit.Available(TripoPart.WalkerLeg));
            float hull = StatePalette.RedShare(Texels(TripoPart.WalkerBody), StateRole.Walker);
            float legs = StatePalette.RedShare(Texels(TripoPart.WalkerLeg), StateRole.WalkerLeg);
            TestContext.WriteLine($"walker hull red share {hull:0.000}, legs {legs:0.000}");
            Assert.That(hull, Is.InRange(0.15f, 0.30f), "the hull is mixed red and gunmetal (about 35 to 60 percent of its lit pixels on screen)");
            Assert.That(legs, Is.LessThan(hull), "the legs lean gunmetal");
            if (TripoKit.Available(TripoPart.Drone))
            {
                float drone = StatePalette.RedShare(Texels(TripoPart.Drone), StateRole.Drone);
                TestContext.WriteLine($"drone red share {drone:0.000}");
                Assert.That(drone, Is.LessThan(hull), "the drone is slate-lean");
            }
            if (TripoKit.Available(TripoPart.TickHull))
            {
                float tick = StatePalette.RedShare(Texels(TripoPart.TickHull), StateRole.Tick);
                TestContext.WriteLine($"tick red share {tick:0.000}");
                Assert.That(tick, Is.GreaterThan(hull), "the tick is the red ball");
            }
        }

        // ---- review fixes (2026-11-16-state-skins-review.md)

        [Test]
        public void EveryEStateIsClassifiedForTheLensExactlyOnce()
        {
            foreach (EState s in System.Enum.GetValues(typeof(EState)))
            {
                int n = System.Array.IndexOf(StatePalette.LensRedStates, s) >= 0 ? 1 : 0;
                n += System.Array.IndexOf(StatePalette.LensAmberStates, s) >= 0 ? 1 : 0;
                Assert.That(n, Is.EqualTo(1), s + " must be in exactly one of LensRedStates and LensAmberStates (a new state is classified on purpose)");
                Assert.That(StatePalette.LensIsRed(s), Is.EqualTo(System.Array.IndexOf(StatePalette.LensRedStates, s) >= 0), s.ToString());
            }
        }

        static float HueDeg(Color c) { Color.RGBToHSV(c, out float h, out _, out _); return h * 360f; }

        [Test]
        public void TheBloomedLensHuesStayAmberAndStateRed()
        {
            float amber = HueDeg(StatePalette.LensAmberSeen), red = HueDeg(StatePalette.LensRedSeen), hazard = HueDeg(StatePalette.HazardLight), pink = HueDeg(HlPalette.Hex("ff4f9a"));
            Assert.That(amber, Is.InRange(30f, 38f), "amber as seen is near 35 degrees");
            Assert.That(hazard - amber, Is.GreaterThanOrEqualTo(5f), "and below hazard yellow");
            Assert.That(red >= 348f || red <= 8f, Is.True, "red as seen is near 353 degrees: " + red);
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(red, pink)), Is.GreaterThanOrEqualTo(15f), "and not crew pink");
            Assert.That(IsCrewNeon(StatePalette.LensRedSeen), Is.False); Assert.That(IsCrewNeon(StatePalette.LensAmberSeen), Is.False);
            // the committed captures, when present: the pixel at the walker's lens (1580, 1000 from the top) is still that colour
            string dir = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "..", "art", "hardlight", "playtest", "2026-11-16-state-skins"));
            foreach (var (file, want) in new[] { ("lens-front-day.png", amber), ("lens-front-tell-day.png", red) })
            {
                string f = System.IO.Path.Combine(dir, file);
                if (!System.IO.File.Exists(f)) continue;
                var t = new Texture2D(2, 2);
                try
                {
                    Assert.That(t.LoadImage(System.IO.File.ReadAllBytes(f)), Is.True);
                    float seen = HueDeg(t.GetPixel(1580, t.height - 1 - 1000));
                    Assert.That(Mathf.Abs(Mathf.DeltaAngle(seen, want)), Is.LessThan(6f), file + " hue " + seen);
                }
                finally { Object.DestroyImmediate(t); }
            }
        }

        [Test]
        public void AGenericGradeNeverFlipsAUnitsRole()
        {
            var m = Mat("tripo riot-drone");
            try
            {
                TripoKit.RegisterShared(m);
                Assert.That(TripoKit.RoleFor(m), Is.EqualTo(StateRole.Drone));
                TripoKit.GradeGov(m);   // the showroom's call
                Assert.That(TripoKit.RoleFor(m), Is.EqualTo(StateRole.Drone), "first wins over a Generic grade");
                Assert.That(m.GetColor("_GradeAccLight"), Is_(StatePalette.Of(StateRole.Drone).MetalLight));
            }
            finally { Object.DestroyImmediate(m); }
        }

        [Test]
        public void TheLensAnchorCacheKeysOnYaw()
        {
            Assume.That(TripoKit.Available(TripoPart.WalkerBody));
            var a = TripoKit.Get(TripoPart.WalkerBody);
            var p0 = EnemyView.FrontOf(a, 0f, 0.5f, 0.6f); var p90 = EnemyView.FrontOf(a, 90f, 0.5f, 0.6f);
            Assert.That(Vector3.Distance(p0, p90), Is.GreaterThan(1e-4f), "a different yaw is a different anchor, not the first caller's");
            Assert.That(EnemyView.FrontOf(a, 0f, 0.5f, 0.6f), Is.EqualTo(p0), "and the same yaw is cached");
        }

        [Test]
        public void ATickTurnsItsLensRedWhileLatchedAndATickAfterAResetRegrades()
        {
            Assume.That(TripoKit.Available(TripoPart.TickHull));
            var root = new GameObject("t").transform;
            try
            {
                TripoKit.ResetGrade(); EnemyView.ResetShared();
                var e = new Enemy { Id = 3, Kind = EnemyKind.Tick, R = HlRoster.TickRadius, H = HlRoster.TickHeight, State = EState.Hunt };
                var v = EnemyView.Make(root, e); v.Capture(e);
                v.Render(0f);
                Assert.That(v.LensIsRed, Is.False, "amber on the hunt");
                e.Latch = 0; v.Render(0f);
                Assert.That(v.LensIsRed, Is.True, "red while it rides a mech: its tell");
                e.Latch = -1; v.Render(0f);
                Assert.That(v.LensIsRed, Is.False);
                // a ResetGrade without a ResetShared (not the raid-start path, which resets both): the next tick re-registers the shared canon
                Material hull = null; foreach (var m in v.OwnedMaterials) if (m != null && m.name == "tripo tick-hull") hull = m;
                Assume.That(hull != null);
                TripoKit.ResetGrade();
                Assert.That(TripoKit.IsTickGraded(hull), Is.False);
                EnemyView.Make(root, new Enemy { Id = 4, Kind = EnemyKind.Tick, R = HlRoster.TickRadius, H = HlRoster.TickHeight });
                Assert.That(TripoKit.IsTickGraded(hull), Is.True, "the canon is back on the regrade set");
                LookProfile.SetStateFleet(1); TripoKit.RegradeGov();
                Assert.That(hull.GetFloat("_GradeAmount"), Is.EqualTo(0f), "and a fleet switch reaches it");
            }
            finally { Object.DestroyImmediate(root.gameObject); TripoKit.ResetGrade(); EnemyView.ResetShared(); LookProfile.SetAll(true); }
        }
    }
}
