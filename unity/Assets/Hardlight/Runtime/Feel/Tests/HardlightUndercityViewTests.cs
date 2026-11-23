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

        [SetUp] public void Up() { LookProfile.SetAll(true); UndercityDressing.ClearKit(); }
        [TearDown] public void Down() { LookProfile.SetAll(true); UndercityDressing.ClearKit(); }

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
                Assert.LessOrEqual(on.Renderers, off.Renderers + 3 * fresh.Count + 60,  "a new renderer only in a region that had none (lit, neon, halo), plus the S7 allowance");
                Assert.Greater(on.SolidVerts, 0, "glyphs and glow on the neon material with the solid flag");
                TestContext.WriteLine($"renderers off {off.Renderers} on {on.Renderers}; materials off {off.Materials} on {on.Materials}; regions off {off.Regions} on {on.Regions} (new {fresh.Count}); pieces {dr.Uc.Count}; recoloured old signs {dr.RecolouredSigns} roofs {dr.SteppedAsideRoofs} shutters {dr.SteppedAsideShutters}");
            }
            finally { Object.DestroyImmediate(b); }
        }

        // ---- what steps aside

        [Test]
        public void StepAside_OnRecoloursOldNeonByShopAndDropsRoofProps_OffIsToday()
        {
            var off = Built(false, out var a);
            try
            {
                Assert.AreEqual(0, off.Uc.Count); Assert.IsFalse(off.UndercityOn);
                Assert.AreEqual(0, off.RecolouredSigns); Assert.AreEqual(0, off.SteppedAsideRoofs); Assert.AreEqual(0, off.SteppedAsideShutters);
                foreach (var it in off.Items) Assert.AreEqual(it.Colour, off.DrawnColour(it), "off: every item in its placed colour");
            }
            finally { Object.DestroyImmediate(a); }
            var on = Built(true, out var b);
            try
            {
                Assert.IsTrue(on.UndercityOn);
                Assert.Greater(on.RecolouredSigns, 0, "today's big Undercity neon stays, in its shop kind's colour");
                Assert.Greater(on.SteppedAsideRoofs, 0, "today's Undercity roof props step aside");
                Assert.AreEqual(HlDressing.Place(D, Seed).Count, on.Items.Count, "Items stay as placed (seed pins, propaganda ids)");
                var pink = UndercityPlan.ColourOf(UcColour.Crew); var blocks = new Dictionary<long, int>();
                foreach (var it in on.Items)
                {
                    if (!UndercityDressing.OldShopNeon(it, D.Level)) { Assert.AreEqual(it.Colour, on.DrawnColour(it), "other items keep their colour"); continue; }
                    Assert.AreEqual(Band.Undercity, BuildingKinds.BandOf(D.Level, it.Cx));
                    if (on.DrawnColour(it) != pink) continue;
                    long k = ((long)(it.Cx / HlDressing.PinkBlock) << 32) | (uint)(it.Cz / HlDressing.PinkBlock);
                    blocks.TryGetValue(k, out int c); blocks[k] = c + 1;
                }
                foreach (var kv in blocks) Assert.LessOrEqual(kv.Value, 1, "at most one old pink sign a block");
                Assert.AreEqual(on.OldPinkSigns, blocks.Count);
            }
            finally { Object.DestroyImmediate(b); }
        }

        [Test]
        public void StepAside_KeepsMegacorpFacesStatePlatesAndOtherBands()
        {
            var lv = D.Level;
            Assert.IsFalse(UndercityDressing.OldShopNeon(new HlDressing.Item { Kind = HlDressing.Kind.VerticalSign, Ad = true, Cx = 2 }, lv), "a megacorp face is not shop neon");
            Assert.IsFalse(UndercityDressing.OldShopNeon(new HlDressing.Item { Kind = HlDressing.Kind.Trim, State = true, Cx = 2 }, lv));
            Assert.IsTrue(UndercityDressing.OldShopNeon(new HlDressing.Item { Kind = HlDressing.Kind.BladeSign, Cx = 2 }, lv));
            Assert.IsFalse(UndercityDressing.OldShopNeon(new HlDressing.Item { Kind = HlDressing.Kind.BladeSign, Cx = lv.AvB + 1 }, lv), "the civic band keeps its colours");
        }

        // ---- the neon material's level: 2.4 x glow exactly, look on or off (round 3: no map-wide day floor)

        [Test]
        public void SignLevel_IsTodaysExactlyWithTheLookOnOrOff()
        {
            foreach (bool on in new[] { true, false })
            {
                var dr = Built(on, out var go);
                try
                {
                    Material neonMat = null;
                    foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true)) if (r.name == "neon") { neonMat = r.sharedMaterial; break; }
                    Assert.IsNotNull(neonMat);
                    foreach (float g in new[] { 0f, 0.25f, 0.6f, 1f })
                    {
                        dr.SetSignLevel(g, g);
                        Assert.AreEqual(2.4f * g, neonMat.GetFloat("_Intensity"), 1e-6f, "look undercity " + on + ", glow " + g);
                    }
                }
                finally { Object.DestroyImmediate(go); }
            }
        }

        // ---- round 3 colour roles (city-planner items 1 to 3)

        [Test]
        public void Roles_NoFrameOnStateOrInfra_NoticesOnStateFabric_NoPinkStall_ShopShares()
        {
            int crew = 0, all = 0, frames = 0;
            foreach (int seed in new[] { 1, 2, 3, 4, 5, 6, 7, 8 })
            {
                var lv = Hardlight.Gen.RaidGen.Generate(seed, 1);
                var g = lv.Grid;
                foreach (var p in UndercityPlan.Place(lv, null, seed, UndercityPlan.Font))
                {
                    if (p.Shape == UcShape.RoofFrame)
                    {
                        frames++;
                        Assert.IsFalse(UndercityPlan.StateOrInfra(g.Get(p.Cx, p.Cy, p.Cz)) && UndercityPlan.StateOrInfra(g.Get(p.Cx, p.Cy - 1, p.Cz)), "a frame on State or Infra fabric, seed " + seed);
                    }
                    if (p.Shape == UcShape.StateNotice)
                    {
                        int wall = 0; while (g.Get(p.Cx, p.Cy + wall, p.Cz) != 0) wall++;
                        Assert.IsTrue(UndercityPlan.StateFabric(BuildingKinds.WallByte(g, p.Cx, p.Cy, p.Cz, wall)), "a State notice off State fabric, seed " + seed);
                    }
                    if (p.Band == UcBand.Stall) Assert.AreNotEqual(UcColour.Crew, p.Colour, "crew pink never in the stall band");
                }
            }
            Assert.Greater(frames, 0);
            for (uint h = 0; h < 10000; h++) { all++; if (UndercityPlan.ShopOf(h * 2654435761u) == UcShop.Crew) crew++; }
            Assert.That(crew / (float)all, Is.InRange(0.07f, 0.13f), "crew fronts about 10 percent");
            Assert.IsFalse(UndercityPlan.StateFabric(Hardlight.Gen.Ink.Indigo), "Indigo is Infra and Stacks, not State");
            Assert.IsTrue(UndercityPlan.StateOrInfra(Hardlight.Gen.Ink.Indigo));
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
            UndercityDressing.SetKit(UcShape.WaterTank, new[] { cube });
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
        public void Tuning_Blades6To9mUnderTheWallTop_PoolsInsideTheKerb()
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
                    int wall = 0; while (D.Grid.Get(p.Cx, p.Cy + wall, p.Cz) != 0) wall++;
                    Assert.LessOrEqual(p.Top, p.Floor + wall, "under the wall's top");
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
                Assert.AreEqual(6f, UndercityDressing.BladeMin); Assert.AreEqual(9f, UndercityDressing.BladeMax);
                Assert.AreEqual(0.6f, UndercityDressing.MouthGain);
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
            var p = new UcPiece { Flicker = UcFlicker.DeadSegment, Words = new[] { 1 }, Variant = 7 };
            Assert.AreEqual(7 % 3, SignGlyphs.DeadIndex(p, false, 3)); Assert.AreEqual(-1, SignGlyphs.DeadIndex(p, true, 3)); Assert.AreEqual(-1, SignGlyphs.DeadIndex(p, false, 0));
            Assert.AreEqual(7, SignGlyphs.Inked("MECH FIX"), "spaces draw nothing");
        }

        // ---- ASSET-101 r2: the sign words as flat geometry

        [Test]
        public void Text_FitsItsField_ChineseTopToBottom_EnglishLeftToRight_Kr0ZeroPink()
        {
            var f = UndercityPlan.Font;
            Assert.Greater(f.Count, 60, "the shipped words load");
            foreach (var w in f.Words)
            {
                var h = SignGlyphs.Probe(f, w.En, w.Kr0, 2.4f, 0.5f, false);
                Assert.AreEqual(SignGlyphs.Inked(w.En), h.Chars, w.En + ": every character drawn");
                Assert.LessOrEqual(h.Max.x - h.Min.x, 2.4f + 0.02f, w.En + " fits across"); Assert.LessOrEqual(h.Max.y - h.Min.y, 0.5f + 0.02f, w.En + " fits up");
                Assert.That((h.Min + h.Max).magnitude * 0.5f, Is.LessThan(0.02f), w.En + " centred");
                if (w.ZhLatin) continue;
                var v = SignGlyphs.Probe(f, w.Zh, false, 0.6f, 3f, true);
                Assert.AreEqual(w.Zh.Length, v.Chars, w.Zh);
                Assert.LessOrEqual(v.Max.x - v.Min.x, 0.6f + 0.02f, w.Zh + " fits the blade"); Assert.LessOrEqual(v.Max.y - v.Min.y, 3f + 0.02f, w.Zh);
                if (w.Zh.Length > 1) Assert.Greater(v.First.y, v.Last.y + 0.2f, w.Zh + " reads top to bottom");
                Assert.Less(v.Tris, 200 * w.Zh.Length, w.Zh + ": a character stays under 200 triangles");
            }
            var en = SignGlyphs.Probe(f, "NOODLES", false, 2.4f, 0.5f, false);
            Assert.Less(en.First.x, en.Last.x - 1f, "English reads left to right"); Assert.IsFalse(en.Pink);
            var k = SignGlyphs.Probe(f, "kr0", true, 2.4f, 0.5f, false);
            Assert.AreEqual(3, k.Chars); Assert.IsTrue(k.Pink, "kr0's 0 is brand pink");
            Assert.IsFalse(SignGlyphs.Probe(f, "0", false, 1f, 1f, false).Pink, "any other 0 is not");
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
