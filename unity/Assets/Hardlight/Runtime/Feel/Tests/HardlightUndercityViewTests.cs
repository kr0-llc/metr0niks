using System.Collections.Generic;
using System.IO;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // The Undercity visible pass, sub-slice A, the view half (tech-artist; BOARD.md "Undercity visible pass: plan", 2026-11-22): the budget
    // (+0 materials, no new renderer outside a new 32 m region), the step-aside of today's shop neon and roof props, the chunk ride and the
    // trampled counter, the kit swap table, the flicker encoding the neon shader reads, quality low, and the `look undercity` rebuild.
    // View rules only: nothing here reads or writes the sim.
    public class HardlightUndercityViewTests
    {
        const int Seed = 4;
        static District district;
        static District D => district ??= new District(Seed, new List<HlEvent>());

        [SetUp] public void Up() { LookProfile.SetAll(true); UndercityDressing.Kit.Clear(); }
        [TearDown] public void Down() { LookProfile.SetAll(true); UndercityDressing.Kit.Clear(); }

        static HlDressing Built(bool undercity, out GameObject go)
        {
            LookProfile.Set("undercity", undercity);
            go = new GameObject("dressing");
            var dr = go.AddComponent<HlDressing>();
            dr.Build(D, Seed);
            return dr;
        }

        struct Counts { public int Renderers, Materials, Regions, SolidVerts, LitVerts; public HashSet<string> RegionNames; }

        static Counts Count(GameObject go)
        {
            var c = new Counts { RegionNames = new HashSet<string>() };
            var mats = new HashSet<Material>();
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.gameObject.activeInHierarchy) continue;
                c.Renderers++;
                foreach (var m in r.sharedMaterials) if (m != null) mats.Add(m);
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                if (r.transform.parent != null && r.transform.parent.name.StartsWith("dressing ")) c.RegionNames.Add(r.transform.parent.name);
                if (r.name == "neon") c.SolidVerts += SolidVerts(mf.sharedMesh);
                if (r.name == "lit") c.LitVerts += mf.sharedMesh.vertexCount;
            }
            c.Materials = mats.Count; c.Regions = c.RegionNames.Count;
            return c;
        }

        static int SolidVerts(Mesh m)
        {
            var uv1 = new List<Vector3>(); m.GetUVs(1, uv1);
            int n = 0; foreach (var u in uv1) if (u.z < -0.5f) n++;
            return n;
        }

        // ---- the budget

        [Test]
        public void Budget_NoNewMaterial_NoNewRendererOutsideNewRegions()
        {
            var off = Count(Built(false, out var a).gameObject); Object.DestroyImmediate(a);
            var dr = Built(true, out var b);
            try
            {
                var on = Count(b);
                Assert.Greater(dr.Uc.Count, 0, "the Undercity dresses");
                Assert.LessOrEqual(on.Materials, off.Materials, "+0 materials (glyphs, glow and lines share the neon material)");
                var fresh = new HashSet<string>(on.RegionNames); fresh.ExceptWith(off.RegionNames);
                Assert.LessOrEqual(on.Renderers, off.Renderers + 3 * fresh.Count, "a new renderer only in a region that had none (lit, neon, halo)");
                Assert.Greater(on.SolidVerts, 0, "glyphs and glow on the neon material with the solid flag");
                TestContext.WriteLine($"renderers off {off.Renderers} on {on.Renderers}; materials off {off.Materials} on {on.Materials}; regions off {off.Regions} on {on.Regions} (new {fresh.Count}); pieces {dr.Uc.Count}; stepped aside signs {dr.SteppedAsideSigns} roofs {dr.SteppedAsideRoofs} shutters {dr.SteppedAsideShutters}");
            }
            finally { Object.DestroyImmediate(b); }
        }

        // ---- what steps aside

        [Test]
        public void StepAside_OldShopNeonAndRoofPropsGoWhenOn_StayWhenOff()
        {
            var off = Built(false, out var a);
            try
            {
                Assert.AreEqual(0, off.Uc.Count); Assert.IsFalse(off.UndercityOn);
                Assert.AreEqual(0, off.SteppedAsideSigns); Assert.AreEqual(0, off.SteppedAsideRoofs); Assert.AreEqual(0, off.SteppedAsideShutters);
            }
            finally { Object.DestroyImmediate(a); }
            var on = Built(true, out var b);
            try
            {
                Assert.IsTrue(on.UndercityOn);
                Assert.AreEqual(0, on.SteppedAsideSigns, "tuning round 1: today's big Undercity neon stays (KeepOldNeon)");
                Assert.Greater(on.SteppedAsideRoofs, 0, "today's Undercity roof props step aside");
                // Items and the boards stay as placed (the seed pins and the propaganda ids never move); Roofs drops the stepped-aside roofs (it is what this dressing draws)
                Assert.AreEqual(HlDressing.Place(D, Seed).Count, on.Items.Count);
                foreach (var it in on.Items)
                    if (UndercityDressing.StepsAside(it, D.Level)) Assert.AreEqual(Band.Undercity, BuildingKinds.BandOf(D.Level, it.Cx), "only the Undercity band");
            }
            finally { Object.DestroyImmediate(b); }
        }

        [Test]
        public void StepAside_KeepsMegacorpFacesStatePlatesAndOtherBands()
        {
            var lv = D.Level;
            var ad = new HlDressing.Item { Kind = HlDressing.Kind.VerticalSign, Ad = true, Cx = 2 };
            var plate = new HlDressing.Item { Kind = HlDressing.Kind.Trim, State = true, Cx = 2 };
            var blade = new HlDressing.Item { Kind = HlDressing.Kind.BladeSign, Cx = 2 };
            var civic = new HlDressing.Item { Kind = HlDressing.Kind.BladeSign, Cx = lv.AvB + 1 };
            Assert.IsFalse(UndercityDressing.StepsAside(ad, lv));
            Assert.IsFalse(UndercityDressing.StepsAside(plate, lv));
            Assert.AreEqual(!UndercityDressing.KeepOldNeon, UndercityDressing.StepsAside(blade, lv), "kept while KeepOldNeon");
            Assert.IsFalse(UndercityDressing.StepsAside(civic, lv), "the civic band keeps its signs");
        }

        // ---- the chunk ride and the counters

        [Test]
        public void Chunk_PiecesRideTheirChunkDownAndLeaveTheRegion()
        {
            var dr = Built(true, out var go);
            try
            {
                int chunk = 0;
                foreach (var p in dr.Uc) if (p.IsSign && p.Lit && p.Chunk > District.GroundId) { chunk = p.Chunk; break; }
                Assume.That(chunk, Is.GreaterThan(0), "a lit sign on a wall chunk");
                int before = Count(go).SolidVerts;
                dr.OnChunkFall(chunk);
                var root = dr.FallingRoot(chunk);
                Assert.IsNotNull(root);
                int riding = 0;
                foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true)) if (mf.name == "neon") riding += SolidVerts(mf.sharedMesh);
                Assert.Greater(riding, 0, "the sign's glyphs ride the falling chunk");
                Call(dr, "LateUpdate");   // the dirty regions rebuild without them
                int still = 0;
                foreach (var r in go.GetComponentsInChildren<MeshFilter>(true))
                    if (r.name == "neon" && !r.transform.IsChildOf(root)) still += SolidVerts(r.sharedMesh);
                Assert.Less(still, before, "the region no longer draws them");
                dr.OnChunkLanded(chunk);
                Assert.IsNull(dr.FallingRoot(chunk), "gone once it lands");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Counter_TrampledLikeACrate_RegionRebuildsWithoutIt()
        {
            var dr = Built(true, out var go);
            try
            {
                int i = dr.Uc.FindIndex(p => p.Shape == UcShape.Counter);
                Assume.That(i, Is.GreaterThanOrEqualTo(0));
                int lit0 = Count(go).LitVerts;
                Assert.IsTrue(dr.TrampleCounter(i));
                Assert.IsFalse(dr.TrampleCounter(i), "once");
                Call(dr, "LateUpdate");
                Assert.Less(Count(go).LitVerts, lit0, "the counter's boxes are gone");
                Assert.AreEqual(1, dr.TrampledCounters);
            }
            finally { Object.DestroyImmediate(go); }
        }

        // ---- the kit swap point

        [Test]
        public void Kit_AMeshInTheTableReplacesThePlaceholder_NoNewRenderer()
        {
            var plain = Built(true, out var a); var c0 = Count(a); int tanks = plain.Uc.FindAll(p => p.Shape == UcShape.WaterTank).Count; Object.DestroyImmediate(a);
            Assume.That(tanks, Is.GreaterThan(0));
            var cube = new Mesh { name = "kit test cube" };
            cube.SetVertices(new List<Vector3> { new Vector3(-1, -1, -1), new Vector3(1, -1, -1), new Vector3(1, 1, -1), new Vector3(-1, 1, -1) });
            cube.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0); cube.RecalculateNormals(); cube.RecalculateBounds();
            UndercityDressing.Kit[UcShape.WaterTank] = new[] { cube };
            var kitted = Built(true, out var b);
            try
            {
                var c1 = Count(b);
                Assert.AreEqual(c0.Renderers, c1.Renderers, "merged into the region's lit mesh: no draw added");
                Assert.Less(c1.LitVerts, c0.LitVerts, "a 4-vertex kit mesh stands in for each placeholder tank");
                var p = kitted.Uc.Find(q => q.Shape == UcShape.WaterTank);
                Assert.AreSame(cube, UndercityDressing.KitMesh(p));
                Assert.IsNull(UndercityDressing.KitMesh(kitted.Uc.Find(q => q.Shape == UcShape.Puddle)), "puddles stay procedural");
            }
            finally { Object.DestroyImmediate(b); Object.DestroyImmediate(cube); }
        }

        [Test]
        public void Tuning_BladesDrawnTallerInsideTheirBand_StallGlowValues()
        {
            var dr = Built(true, out var go);
            try
            {
                var placed = UndercityPlan.Place(D, Seed);
                int taller = 0, n = 0;
                for (int i = 0; i < dr.Uc.Count; i++)
                {
                    var p = dr.Uc[i];
                    if (p.Shape != UcShape.SignBlade && p.Shape != UcShape.SignBladeStack) continue;
                    n++;
                    Assert.AreEqual(placed[i].Bottom, p.Bottom, 1e-3f, "bottom kept");
                    Assert.LessOrEqual(p.Top, p.Floor + UndercityPlan.BladeHi + 1e-3f, "inside the blade band");
                    Assert.LessOrEqual(p.Size.y, UndercityDressing.BladeMax + 1e-3f);
                    Assert.AreEqual(placed[i].Proud, p.Proud, "never further into the lane");
                    if (p.Size.y > placed[i].Size.y + 0.5f) taller++;
                }
                Assert.Greater(n, 0); Assert.Greater(taller, n / 3, "most blades grow toward 5 to 8 m");
                Assert.That(UndercityDressing.AwningDepth, Is.InRange(0.5f, 0.7f));
                foreach (var p in dr.Uc)
                {
                    if (p.Shape != UcShape.MouthGlow) continue;
                    float free = HlDressing.FreeRun(D.Grid, p.Cx, p.Cy, p.Cz, p.Dir);
                    Assert.LessOrEqual(UndercityDressing.SpillDepth(p), UndercityPlan.Kerb((int)free) + 1e-3f, "the pool never reaches into the lane");
                    Assert.LessOrEqual(UndercityDressing.SpillDepth(p), UndercityDressing.SpillDeep);
                }
                Assert.That(UndercityDressing.DaySignFloor, Is.InRange(0.4f, 1f));
            }
            finally { Object.DestroyImmediate(go); }
        }

        // ---- flicker, quality low

        [Test]
        public void Flicker_EncodedAboveTheOldHumPhase_LowIsSteady()
        {
            for (int v = 0; v < 256; v += 17)
            {
                byte b = (byte)v;
                Assert.That(SignGlyphs.FlickerAlpha(UcFlicker.Steady, b, false), Is.InRange(2f, 2.999f));
                Assert.That(SignGlyphs.FlickerAlpha(UcFlicker.Hum, b, false), Is.InRange(3f, 3.999f));
                Assert.That(SignGlyphs.FlickerAlpha(UcFlicker.Stutter, b, false), Is.InRange(4f, 4.999f));
                Assert.That(SignGlyphs.FlickerAlpha(UcFlicker.DeadSegment, b, false), Is.InRange(2f, 2.999f), "a dead-segment sign is steady but one glyph");
                Assert.That(SignGlyphs.DeadAlpha(b), Is.InRange(5f, 5.999f));
                foreach (var f in new[] { UcFlicker.Hum, UcFlicker.Stutter, UcFlicker.DeadSegment }) Assert.That(SignGlyphs.FlickerAlpha(f, b, true), Is.InRange(2f, 2.999f), "quality low: steady");
            }
            var p = new UcPiece { Flicker = UcFlicker.DeadSegment, Glyphs = new[] { 1, 2, 3 }, Variant = 7 };
            Assert.AreEqual(7 % 3, SignGlyphs.DeadIndex(p, false)); Assert.AreEqual(-1, SignGlyphs.DeadIndex(p, true));
        }

        [Test]
        public void Low_DropsPuddlesAndLines_KeepsSignsAndClutter()
        {
            Assert.IsFalse(UndercityDressing.Drawn(new UcPiece { Shape = UcShape.Puddle, Band = UcBand.Ground }, true));
            Assert.IsFalse(UndercityDressing.Drawn(new UcPiece { Shape = UcShape.CableLine, Band = UcBand.Line }, true));
            Assert.IsTrue(UndercityDressing.Drawn(new UcPiece { Shape = UcShape.Puddle, Band = UcBand.Ground }, false));
            Assert.IsTrue(UndercityDressing.Drawn(new UcPiece { Shape = UcShape.SignBox, Band = UcBand.Stall }, true));
            Assert.IsTrue(UndercityDressing.Drawn(new UcPiece { Shape = UcShape.WaterTank, Band = UcBand.RoofClutter }, true));
        }

        [Test]
        public void Lines_GaugeAtLeast15cm_SagMatchesThePlan()
        {
            var p = new UcPiece { Shape = UcShape.CableLine, Band = UcBand.Line, Pos = new Vector3(0, 30, 0), End = new Vector3(10, 30, 0), Sag = 1.2f, Size = new Vector3(0.05f, 0, 0) };
            Assert.AreEqual(30f - 1.2f, UndercityDressing.LineAt(p, 0.5f).y, 1e-4f, "drops Sag at the middle (the plan's clearance check)");
            Assert.AreEqual(p.Pos, UndercityDressing.LineAt(p, 0f)); Assert.AreEqual(p.End, UndercityDressing.LineAt(p, 1f));
            Assert.GreaterOrEqual(UndercityPlan.LineGauge, 0.15f);
            Assert.AreEqual(60f, SignGlyphs.LineFar); Assert.Less(SignGlyphs.LineFadeFrom, SignGlyphs.LineFar);
        }

        // ---- the switch

        [Test]
        public void Look_SwitchRebuildsOnChange()
        {
            var dr = Built(true, out var go);
            try
            {
                Assert.Greater(dr.Uc.Count, 0);
                LookProfile.Set("undercity", false); Call(dr, "OnLook");
                Assert.AreEqual(0, dr.Uc.Count, "off: rebuilt as today");
                LookProfile.Set("undercity", true); Call(dr, "OnLook");
                Assert.Greater(dr.Uc.Count, 0, "on again");
            }
            finally { Object.DestroyImmediate(go); }
        }

        // ---- the shader: no keyword, no property, the old hum untouched under alpha 2

        [Test]
        public void NeonShader_FlickerAndSolidWithoutAKeywordOrProperty()
        {
            var src = File.ReadAllText("Assets/Hardlight/Shaders/HlNeon.shader");
            StringAssert.Contains("HlUcFlicker", src);
            StringAssert.Contains("i.color.a < 1.99 ? 1.0 - _Hum * (0.5 + 0.5 * sin(_Time.y * 1.7 + i.color.a * 40.0))", src, "the old hum below alpha 2");
            StringAssert.Contains("smoothstep(45.0, 60.0", src, "the line depth fade matches SignGlyphs");
            Assert.AreEqual(1, Count(src, "#pragma multi_compile_fog"));
            Assert.AreEqual(1, Count(src, "#pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT"));
            Assert.AreEqual(0, Count(src, "shader_feature"));
            int props = src.IndexOf("Properties"), end = src.IndexOf("SubShader", props);
            Assert.AreEqual(4, Count(src.Substring(props, end - props), "(\""), "four properties, as before");
        }

        // LateUpdate and OnLook are private Unity messages; EditMode does not send them
        static void Call(HlDressing dr, string name) => typeof(HlDressing).GetMethod(name, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(dr, null);

        static int Count(string s, string what) { int n = 0, i = 0; while ((i = s.IndexOf(what, i, System.StringComparison.Ordinal)) >= 0) { n++; i += what.Length; } return n; }
    }
}
