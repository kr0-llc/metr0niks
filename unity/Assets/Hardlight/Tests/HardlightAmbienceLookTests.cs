using System.Collections.Generic;
using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using RInk = Hardlight.Gen.Ink;

namespace Hardlight.Tests
{
    // District ambience and State skins (BOARD.md plan, tech-artist items 3, 4 and the colour half of 5). View logic only: the State
    // red ramp behind LookProfile.StateSkin, grey rubble, the Elite apart from the walker, the night and day profiles and their
    // re-apply on a flip, the building kinds' colour blocks (none government red), lamp posts off the walk lane. No rule is read.
    public class HardlightAmbienceLookTests
    {
        [SetUp] public void On() { LookProfile.SetAll(true); TripoKit.ResetGrade(); LookProfile.LoadShader((int)ShaderLook.Cel); }   // the board palette and grade rules are the ink looks'; FLAT has its own (InkLookTests)
        [TearDown] public void Off() { LookProfile.SetAll(true); LookProfile.LoadShader((int)LookProfile.DefaultShader); }

        static Material Mat(string name)
        {
            var sh = HlPalette.Lit != null ? HlPalette.Lit : Shader.Find("Hidden/InternalErrorShader");
            return new Material(sh) { name = name };
        }

        // ---- item 4: the State grade

        [Test]
        public void GovernmentRamp_IsRedDominantAndTheOldRampIsNot()
        {
            Assert.That(HlPalette.IsGovernmentRed(TripoKit.GovGrade[1]), Is.True, "mid");
            Assert.That(HlPalette.IsGovernmentRed(TripoKit.GovGrade[2]), Is.True, "light");
            Assert.That(TripoKit.GovGrade[0].grayscale, Is.LessThan(TripoKit.GovGrade[1].grayscale));
            Assert.That(TripoKit.GovGrade[1].grayscale, Is.LessThan(TripoKit.GovGrade[2].grayscale), "a ramp: the light end is lighter");
            Color.RGBToHSV(TripoKit.GovGrade[2], out _, out float sat, out float val);
            Assert.That(sat, Is.GreaterThanOrEqualTo(0.55f), "the light end is a deep red, not a pastel salmon (round 2: c84a56, was e8808a at 0.45)");
            Assert.That(val, Is.LessThanOrEqualTo(0.85f), "and not near white");
            foreach (var c in TripoKit.GovGradeOld) Assert.That(HlPalette.IsGovernmentRed(c), Is.False, "the day shells were grey");
        }

        [Test]
        public void GradeGov_WritesTheRedBlocksOnlyWhenStateSkinIsOn()
        {
            var hull = Mat("tripo walker-body"); var leg = Mat("tripo walker-leg"); TripoKit.MarkLeg(leg);
            LookProfile.SetStateFleet(1);   // the red ramp these assertions pin (the family is HardlightStateSkinTests'); TearDown's SetAll(true) restores 2
            try
            {
                TripoKit.GradeGov(hull); TripoKit.GradeGov(leg);
                Assert.That(hull.GetVector("_GradeSplitAt").z, Is.EqualTo(1f), "two blocks");
                Assert.That(HlPalette.IsGovernmentRed(hull.GetColor("_GradeBodyLight")), Is.True, "hull body red");
                Assert.That(HlPalette.IsGovernmentRed(hull.GetColor("_GradeAccLight")), Is.False, "hull accent slate");
                Assert.That(HlPalette.IsGovernmentRed(leg.GetColor("_GradeBodyLight")), Is.False, "legs slate");
                Assert.That(HlPalette.IsGovernmentRed(leg.GetColor("_GradeAccLight")), Is.True, "legs' panels red");
                Assert.That(hull.GetFloat("_GradeKeep"), Is.EqualTo(0.22f).Within(1e-4f), "keep is the caller's (EnemyView.Tripo sets it after)");

                LookProfile.Set("stateskin", false);
                TripoKit.RegradeGov();
                Assert.That(hull.GetVector("_GradeSplitAt").z, Is.EqualTo(0f), "one block under the old look");
                Assert.That(HlPalette.IsGovernmentRed(hull.GetColor("_GradeMid")), Is.False, "grey shells under the old look");
                LookProfile.Set("stateskin", true);
                TripoKit.RegradeGov();
                Assert.That(HlPalette.IsGovernmentRed(hull.GetColor("_GradeMid")), Is.True, "and red again");
            }
            finally { Object.DestroyImmediate(hull); Object.DestroyImmediate(leg); }
        }

        [Test]
        public void GradeRubble_StaysGreyUnderTheStateSkin()
        {
            var m = Mat("tripo rubble-pile");
            try
            {
                TripoKit.GradeRubble(m);
                foreach (var p in new[] { "_GradeDark", "_GradeMid", "_GradeLight" }) Assert.That(HlPalette.IsGovernmentRed(m.GetColor(p)), Is.False, p);
                Assert.That(m.GetVector("_GradeSplitAt").z, Is.EqualTo(0f));
                foreach (var c in TripoKit.RubbleGrade) Assert.That(HlPalette.IsGovernmentRed(c), Is.False);
            }
            finally { Object.DestroyImmediate(m); }
        }

        [Test]
        public void ElitePlateAndRamp_AreDarkerThanTheWalkerHull()
        {
            Assert.That(EliteSkin.Plate.grayscale, Is.LessThan(TripoKit.GovGrade[1].grayscale), "plate under the hull mid");
            Assert.That(EliteSkin.Grade[1].grayscale, Is.LessThan(TripoKit.GovGrade[1].grayscale), "ramp mid under the hull mid");
            Assert.That(HlPalette.IsGovernmentRed(EliteSkin.Plate), Is.True);
            var m = Mat("tripo walker-body");
            LookProfile.SetStateFleet(1);
            try
            {
                TripoKit.GradeGov(m); EliteSkin.ApplyGrade(m);
                Assert.That(m.GetVector("_GradeSplitAt").z, Is.EqualTo(0f), "the Elite is one block of plates");
                TripoKit.RegradeGov();
                var mid = m.GetColor("_GradeMid");
                Assert.That(mid.r, Is.EqualTo(EliteSkin.Grade[1].r).Within(1e-3f), "a regrade keeps the Elite Elite");
                Assert.That(mid.g, Is.EqualTo(EliteSkin.Grade[1].g).Within(1e-3f)); Assert.That(mid.b, Is.EqualTo(EliteSkin.Grade[1].b).Within(1e-3f));
            }
            finally { Object.DestroyImmediate(m); }
        }

        [Test]
        public void CrewPalettes_StillHaveNoGovernmentRed()
        {
            foreach (var p in TripoKit.CrewPalettes)
                foreach (var c in new[] { p.BodyDark, p.BodyLight, p.AccentDark, p.AccentLight })
                    Assert.That(HlPalette.IsGovernmentRed(c), Is.False, p.Frame);
        }

        // ---- item 3: the profiles

        [Test]
        public void NightProfile_IsDarkerWithLobesAndDayIsTodaysValues()
        {
            var n = HlLook.Night; var d = HlLook.Day;
            Assert.That(n.SkyTop.grayscale, Is.LessThan(d.SkyTop.grayscale));
            Assert.That(n.FogColor.grayscale, Is.LessThan(d.FogColor.grayscale));
            Assert.That(n.Lobes, Is.GreaterThan(1f)); Assert.That(d.Lobes, Is.EqualTo(0f), "day: the one haze of today");
            // round 2: night darkens the facades through the knobs HlInkLit reads (shadow tint, key, grade gain); day writes InkGrade's own values
            // (day to night: the blend writes them every frame, so there is no step at t = 0)
            Assert.That(n.Facade, Is.True); Assert.That(d.Facade, Is.True);
            Assert.That(d.ShadowTint, Is.EqualTo(new Color(0.78f, 0.82f, 0.92f))); Assert.That(d.PaperTint, Is.EqualTo(0.2f)); Assert.That(d.Grade, Is.EqualTo(new Vector4(0.36f, 1.34f, 0.95f, 0.075f)));
            Assert.That(n.ShadowTint.grayscale, Is.LessThan(new Color(0.78f, 0.82f, 0.92f).grayscale), "a darker shadow band than InkGrade's");
            Assert.That(n.Grade.z, Is.LessThan(0.95f), "a lower gain than InkGrade's");
            Assert.That(n.Key.grayscale * n.KeyIntensity, Is.LessThan(d.Key.grayscale * d.KeyIntensity));
            Assert.That(n.Saturation, Is.EqualTo(-18f)); Assert.That(d.Saturation, Is.EqualTo(0f));
            Assert.That(n.Haze.a, Is.EqualTo(0.35f).Within(1e-4f));
            Assert.That(d.FogColor, Is.EqualTo(new Color(0.43f, 0.47f, 0.63f)), "InkGrade's fog");
            Assert.That(d.FogStart, Is.EqualTo(160f)); Assert.That(d.FogEnd, Is.EqualTo(680f));
            Assert.That(d.Key, Is.EqualTo(HlPalette.Hex("f4ecdc")));
            Assert.That(HlLook.Values(true).Lobes, Is.EqualTo(n.Lobes)); Assert.That(HlLook.Values(false).Lobes, Is.EqualTo(d.Lobes));
            // neon is the only saturated light: the key, fog and ambient are not neon-saturated
            foreach (var c in new[] { n.Key, n.FogColor, n.Ambient })
            {
                Color.RGBToHSV(c, out _, out float s, out _);
                Assert.That(s, Is.LessThan(0.5f), ColorUtility.ToHtmlStringRGB(c));
            }
        }

        [Test]
        public void ApplyProfile_FollowsTheNightSwitchLive()
        {
            var go = new GameObject("look");
            var look = go.AddComponent<HlLook>();
            try
            {
                Assert.That(look.Applied, Is.EqualTo(-1));
                look.ApplyProfile();
                Assert.That(look.Applied, Is.EqualTo(0), "a raid starts in day (night auto, no raid blend yet)");
                look.Subscribe();
                LookProfile.SetNight(NightMode.On);
                Assert.That(look.Applied, Is.EqualTo(1), "the Changed event re-applies the night profile");
                LookProfile.Set("night", false);
                Assert.That(look.Applied, Is.EqualTo(0), "and the day profile");
                LookProfile.SetAll(true);
                Assert.That(look.Applied, Is.EqualTo(0), "look new is night auto: day until the blend moves");
            }
            finally { look.Unsubscribe(); Object.DestroyImmediate(go); }
        }

        // ---- item 5: the colour blocks

        static readonly (Band band, byte wall)[] KindWalls =
        {
            (Band.Undercity, RInk.Rust), (Band.Undercity, RInk.Ochre), (Band.Undercity, RInk.Cream), (Band.Undercity, RInk.Slate),
            (Band.Civic, RInk.Indigo), (Band.Civic, RInk.Slate), (Band.Civic, RInk.Stone),
            (Band.Podium, RInk.Glass), (Band.Podium, RInk.Stone), (Band.Podium, RInk.Indigo), (Band.Podium, RInk.Cream),
        };

        [Test]
        public void BoardPalette_GivesEveryKindOneBlockAndNoneIsGovernmentRed()
        {
            var seen = new Dictionary<BuildingKind, int>();
            foreach (var (band, wall) in KindWalls)
            {
                var kind = BuildingKinds.Of(band, wall);
                Assert.That(kind, Is.Not.EqualTo(BuildingKind.None), band + " " + wall);
                Assert.That(BoardPalette.Block(kind, wall, out var block), Is.True);
                Assert.That(BoardPalette.District(wall, Color.magenta, band), Is.EqualTo(block), "District reads the kind's block");
                Assert.That(HlPalette.IsGovernmentRed(block), Is.False, kind + " block is not State red");
                Assert.That(HlPalette.IsGovernmentRed(BuildingKinds.TrimOf(kind)), Is.False, kind + " trim");
                seen[kind] = seen.TryGetValue(kind, out var k) ? k + 1 : 1;
            }
            Assert.That(seen.Count, Is.EqualTo(5), "all five kinds have a block");
            Assert.That(HlPalette.IsGovernmentRed(BuildingKinds.StateRed), Is.True, "the annex's stripe is the only State red");
            Assert.That(BoardPalette.Block(BuildingKind.None, RInk.Pillar, out _), Is.False);
        }

        [Test]
        public void BoardPalette_BlocksStayUnderTheNeonAndKindsOffIsTheBase()
        {
            Color.RGBToHSV(HlPalette.Hex("ff4f9a"), out _, out float neonS, out _);
            foreach (var (band, wall) in KindWalls)
            {
                Color.RGBToHSV(BoardPalette.District(wall, Color.magenta, band), out _, out float sb, out _);
                Assert.That(sb, Is.LessThan(0.55f), band + " " + wall + " under 0.55 saturation");
                Assert.That(sb, Is.LessThan(neonS), band + " " + wall + " less saturated than the crew neon");
            }
            Assert.That(BoardPalette.District(RInk.Rust, Color.magenta, Band.Avenue), Is.EqualTo(BoardPalette.Base(RInk.Rust, Color.magenta)), "the avenue keeps the base");
            LookProfile.Set("kinds", false);
            foreach (var (band, wall) in KindWalls)
                Assert.That(BoardPalette.District(wall, Color.magenta, band), Is.EqualTo(BoardPalette.Base(wall, Color.magenta)), "kinds off");
        }

        // A viewer names three kinds in one frame: the five main blocks sit 25 degrees of hue or 0.15 of value apart, pairwise.
        [Test]
        public void BoardPalette_TheFiveKindsAreApartInHueOrValue()
        {
            var main = new[] { (BuildingKind.Noodle, RInk.Rust), (BuildingKind.Clinic, RInk.Cream), (BuildingKind.Transit, RInk.Slate), (BuildingKind.StateAnnex, RInk.Indigo), (BuildingKind.Megacorp, RInk.Glass) };
            for (int a = 0; a < main.Length; a++)
                for (int b = a + 1; b < main.Length; b++)
                {
                    BoardPalette.Block(main[a].Item1, main[a].Item2, out var ca); BoardPalette.Block(main[b].Item1, main[b].Item2, out var cb);
                    Color.RGBToHSV(ca, out float ha, out _, out float va); Color.RGBToHSV(cb, out float hb, out _, out float vb);
                    float dh = Mathf.Abs(ha - hb) * 360f; dh = Mathf.Min(dh, 360f - dh);
                    Assert.That(dh >= 25f || Mathf.Abs(va - vb) >= 0.15f, Is.True, main[a].Item1 + " vs " + main[b].Item1 + ": dh " + dh + ", dv " + Mathf.Abs(va - vb));
                }
        }

        // ---- item 3: lamps and barricades off the walk lane

        [Test]
        public void Lamps_StandAtKerbsOffTheWalkLaneOnePerCell()
        {
            var d = new District(4, new List<HlEvent>());
            var lamps = new List<HlWeather.Lamp>();
            HlWeather.PlaceLamps(d, lamps);
            Assert.That(lamps.Count, Is.GreaterThan(10), "a district has lamp posts");
            var cells = new HashSet<(int, int)>();
            var g = d.Grid;
            foreach (var l in lamps)
            {
                int x = Mathf.FloorToInt(l.Foot.x), y = Mathf.FloorToInt(l.Foot.y) - 1, z = Mathf.FloorToInt(l.Foot.z);
                Assert.That(g.Get(x, y, z), Is.EqualTo(RInk.Street), "on the street");
                Assert.That(g.Get(x + (l.Dir == 0 ? 1 : l.Dir == 1 ? -1 : 0), y + 1, z + (l.Dir == 2 ? 1 : l.Dir == 3 ? -1 : 0)), Is.Not.EqualTo(0), "a wall beside it");
                int back = l.Dir ^ 1;
                Assert.That(HlDressing.FreeRun(g, x, y + 1, z, back), Is.GreaterThanOrEqualTo(HlDressing.LaneWidth + 2), "the lane across is clear");
                Assert.That(cells.Add((x / (int)HlWeather.LampSpacing, z / (int)HlWeather.LampSpacing)), Is.True, "one per 32 m cell");
                Assert.That(l.Head.y - l.Foot.y, Is.EqualTo(HlWeather.LampHeight).Within(1e-3f));
            }
            var bars = new List<HlWeather.Barricade>();
            HlWeather.PlaceBarricades(d, bars);
            Assert.That(bars.Count, Is.InRange(1, HlWeather.MaxBarricades));
            foreach (var b in bars) Assert.That(b.Pos.x, Is.EqualTo(d.Level.AvB + 2.5f).Within(1e-3f), "at the civic end");
            Assert.That(HlWeather.MaxLights, Is.LessThanOrEqualTo(4));
        }

        // ---- state that must not leak

        [Test]
        public void GradedMaterials_AreASetPrunedOfDestroyedOnesAndResetAtRaidStart()
        {
            var a = Mat("a"); var b = Mat("b"); var c = Mat("c");
            TripoKit.GradeGov(a); TripoKit.GradeGov(b); TripoKit.GradeGov(c); TripoKit.GradeGov(a);
            Assert.That(TripoKit.GradedCount, Is.EqualTo(3), "a set: a graded twice counts once");
            Object.DestroyImmediate(b);
            Assert.That(TripoKit.RegradeGov(), Is.EqualTo(2), "the destroyed one is pruned");
            TripoKit.ResetGrade();
            Assert.That(TripoKit.GradedCount, Is.EqualTo(0));
            Object.DestroyImmediate(a); Object.DestroyImmediate(c);
        }

        [Test]
        public void LegMaterials_AreFlaggedNotMatchedByName()
        {
            var named = Mat("tripo walker-leg"); var flagged = Mat("whatever");
            TripoKit.MarkLeg(flagged);
            try { Assert.That(TripoKit.IsLegMaterial(named), Is.False); Assert.That(TripoKit.IsLegMaterial(flagged), Is.True); Assert.That(TripoKit.WalkerLegPart, Is.EqualTo("walker-leg")); }
            finally { Object.DestroyImmediate(named); Object.DestroyImmediate(flagged); }
        }

        [Test]
        public void Weather_RebuildAndDestroyFreeItsMeshes()
        {
            int Count() { int n = 0; foreach (var m in Resources.FindObjectsOfTypeAll<Mesh>()) if (m.name.StartsWith("hl lamp")) n++; return n; }
            int before = Count();
            var d = new District(4, new List<HlEvent>());
            var go = new GameObject("weather"); var w = go.AddComponent<HlWeather>();
            w.Init(null);
            w.BuildFor(d); Assert.That(w.MeshCount, Is.EqualTo(2));   // the Undercity: posts and heads (the sodium glow is op 2 only)
            var foundry = new District(4, new List<HlEvent>(), Hardlight.Gen.ProfileId.FoundryBelt);
            w.BuildFor(foundry); int first = w.MeshCount; Assert.That(first, Is.EqualTo(3));   // posts, heads and the sodium glow (Foundry kit step C)
            w.BuildFor(foundry); Assert.That(w.MeshCount, Is.EqualTo(first), "a rebuild frees the last build's meshes");
            Assert.That(Count(), Is.EqualTo(before + first));
            w.BuildFor(d); first = w.MeshCount;
            w.BuildFor(d); Assert.That(w.MeshCount, Is.EqualTo(first), "a rebuild frees the last build's meshes");
            Assert.That(Count(), Is.EqualTo(before + first));
            w.FreeMeshes();   // what OnDestroy runs (OnDestroy itself does not run in EditMode)
            Assert.That(Count(), Is.EqualTo(before), "destroy frees them"); Assert.That(w.MeshCount, Is.EqualTo(0));
            Object.DestroyImmediate(go);
        }

        [Test]
        public void ApplyProfile_RunsAfterInkGradeAndWinsOverIt()
        {
            var fogC = RenderSettings.fogColor; var fogS = RenderSettings.fogStartDistance;
            var go = new GameObject("look"); var look = go.AddComponent<HlLook>();
            try
            {
                LookProfile.SetNight(NightMode.On);
                look.ApplyProfile();
                look.InkGradeHook = () => { RenderSettings.fogColor = Color.red; RenderSettings.fogStartDistance = 1f; };   // what InkGrade's day block would write
                look.Subscribe();
                LookProfile.SetNight(NightMode.Off); LookProfile.SetNight(NightMode.On);
                Assert.That(RenderSettings.fogColor, Is.EqualTo(HlLook.Night.FogColor), "the profile re-applied after the hook clobbered it");
                Assert.That(RenderSettings.fogStartDistance, Is.EqualTo(HlLook.Night.FogStart));
            }
            finally { look.Unsubscribe(); Object.DestroyImmediate(go); RenderSettings.fogColor = fogC; RenderSettings.fogStartDistance = fogS; }
        }

        // Round 3 nit: the night facade knobs (shadow tint, paper tint, _HlGrade) are night-only in HlLook; a `look night off` flip
        // re-runs InkGrade (here its stand-in hook) and ApplyProfile must then leave InkGrade's day values in place.
        [Test]
        public void NightOff_RestoresTheDayShadowTintPaperTintAndGrade()
        {
            var gradeId = Shader.PropertyToID("_HlGrade");
            var oldGrade = Shader.GetGlobalVector(gradeId);
            var inkGo = new GameObject("ink"); var ink = inkGo.AddComponent<Hardlight.InkKit.InkLook>();
            var go = new GameObject("look"); var look = go.AddComponent<HlLook>();
            var dayTint = new Color(0.78f, 0.82f, 0.92f).linear; const float dayPaper = 0.2f; var dayGrade = new Vector4(0.36f, 1.34f, 0.95f, 0.075f);   // InkGrade's v2 values
            try
            {
                look.InkGradeHook = () => { ink.shadowTint = dayTint; ink.paperTint = dayPaper; Shader.SetGlobalVector(gradeId, dayGrade); };
                look.Subscribe();
                LookProfile.SetNight(NightMode.Off); LookProfile.SetNight(NightMode.On);
                Assert.That(ink.shadowTint, Is.EqualTo(HlLook.Night.ShadowTint.linear), "night writes its shadow tint");
                Assert.That(ink.paperTint, Is.EqualTo(HlLook.Night.PaperTint));
                Assert.That((Vector4)Shader.GetGlobalVector(gradeId), Is.EqualTo(HlLook.Night.Grade));

                LookProfile.SetNight(NightMode.Off);
                Assert.That(ink.shadowTint, Is.EqualTo(dayTint), "night off: the day shadow tint is back");
                Assert.That(ink.paperTint, Is.EqualTo(dayPaper), "and the day paper tint");
                Assert.That((Vector4)Shader.GetGlobalVector(gradeId), Is.EqualTo(dayGrade), "and the day grade");
            }
            finally
            {
                look.Unsubscribe(); Object.DestroyImmediate(go); Object.DestroyImmediate(inkGo);
                Shader.SetGlobalVector(gradeId, oldGrade); LookProfile.SetAll(true);
            }
        }

        // Round 3: near the lens the rain thins to nothing (no bars across the mech and the HUD), full width from 15 m.
        [Test]
        public void Rain_ThinsToNothingNearTheLens()
        {
            Assert.That(HlWeather.RainWidthAt(0f), Is.EqualTo(0f));
            Assert.That(HlWeather.RainWidthAt(HlWeather.RainNear), Is.EqualTo(0f), "none within 6 m");
            Assert.That(HlWeather.RainWidthAt(HlWeather.RainFull), Is.EqualTo(HlWeather.RainWidth).Within(1e-6f), "full by 15 m");
            Assert.That(HlWeather.RainWidthAt(60f), Is.EqualTo(HlWeather.RainWidth).Within(1e-6f));
            float prev = 0f;
            for (float d = 0f; d <= 20f; d += 0.5f) { float w = HlWeather.RainWidthAt(d); Assert.That(w, Is.GreaterThanOrEqualTo(prev)); prev = w; }
            Assert.That(HlWeather.RainNear, Is.GreaterThanOrEqualTo(6f)); Assert.That(HlWeather.RainFull, Is.LessThanOrEqualTo(15f));
        }

        // Round 4 (kr0 2026-11-21): the rain falls in the camera's image plane, so the streaks are parallel on screen at any pitch, down and leaning right;
        // the ripples ring where the view meets the street; both ride the one rain root, so the switch hides both; the shader is in the build.
        [Test]
        public void Rain_FallsParallelOnScreen_AndRipplesWhereTheViewMeetsTheStreet()
        {
            foreach (float pitch in new[] { 10f, 35f, 55f, 80f })
            {
                var cam = Quaternion.Euler(pitch, 30f, 0f);
                Vector3 up = cam * Vector3.up, right = cam * Vector3.right, fwd = cam * Vector3.forward;
                var fall = HlWeather.RainFall(up, right);
                Assert.That(Mathf.Abs(Vector3.Dot(fall, fwd)), Is.LessThan(1e-4f), $"pitch {pitch}: in the image plane");
                Assert.That(Vector3.Dot(fall, up), Is.LessThan(-0.9f), "down the screen");
                Assert.That(Vector3.Dot(fall, right), Is.GreaterThan(0.1f), "leaning right");
            }
            var eye = new Vector3(5f, 25f, 0f); var f = Quaternion.Euler(50f, 0f, 0f) * Vector3.forward;
            Assert.That(HlWeather.GroundAhead(eye, f, 1f).y, Is.EqualTo(1f).Within(1e-3f), "on the street");
            Assert.That(Vector3.Distance(HlWeather.GroundAhead(eye, Vector3.forward, 1f), eye), Is.EqualTo(24f).Within(1e-3f), "a level view: 24 m ahead");
            // slice C fix pass: from a high photo camera (70 m, looking 18 degrees down) the box stays within RainReach, not 220 m out over the edge
            var high = new Vector3(-125f, 70f, 392f); var shallow = Quaternion.Euler(18f, 270f, 0f) * Vector3.forward;
            Assert.That(Vector3.Distance(HlWeather.GroundAhead(high, shallow, 1f), high), Is.EqualTo(HlWeather.RainReach).Within(1e-3f), "a high camera: capped");
            var rest = Quaternion.Euler(12f, 270f, 0f) * Vector3.forward; var chase = new Vector3(149f, 12.45f, 267f);
            Assert.That(Vector3.Distance(HlWeather.GroundAhead(chase, rest, 1f), chase), Is.LessThan(HlWeather.RainReach), "the chase camera at rest: unchanged");
            Assert.That(Hardlight.Runtime.HlShaderRefs.Required, Does.Contain("Hardlight/Rain"));

            var go = new GameObject("weather test");
            try
            {
                var w = go.AddComponent<HlWeather>(); w.Init(null);
                Assert.That(w.SplashSystem, Is.Not.Null);
                Assert.That(w.SplashSystem.transform.IsChildOf(w.RainSystem.transform), "the ripples hide with the rain");
                Assert.That(w.RainSystem.main.maxParticles + w.SplashSystem.main.maxParticles, Is.LessThanOrEqualTo(700), "web: the particle budget");
                Assert.That(w.RainSystem.GetComponent<ParticleSystemRenderer>().sharedMaterial.shader.name, Is.EqualTo("Hardlight/Rain"));
                w.SetBlend(1f, true, 4); Assert.That(w.SplashSystem.gameObject.activeInHierarchy, Is.True);
                w.SetBlend(1f, false, 4); Assert.That(w.SplashSystem.gameObject.activeInHierarchy, Is.False);
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
