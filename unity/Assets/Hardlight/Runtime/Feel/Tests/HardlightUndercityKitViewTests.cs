using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Undercity pass C, the whole-building view (tech-artist; BOARD "Undercity pass C: plan"): every baked shape has its mesh, the mesh sits
    // in its lot's rect within 1 m for every rot (the data contract), no face is drawn red, damage drops exactly that chunk's buckets, and
    // the layer adds no material. View only.
    public class HardlightUndercityKitViewTests
    {
        [SetUp] public void Up() { LookProfile.SetAll(true); UndercityKitView.ClearCache(); }
        [TearDown] public void Down() { LookProfile.SetAll(true); }

        static UcLot LotFor(UcKitShape s, int rot)
        {
            int w = (rot & 1) == 0 ? s.W : s.D, d = (rot & 1) == 0 ? s.D : s.W;
            return new UcLot { Kind = UcLotKind.Kit, Shape = s.Id, Rot = rot, X = 96, Z = 96, W = w, D = d, KX = 100, KZ = 100, KW = w, KD = d, Y = 0 };
        }

        [Test]
        public void EveryShape_HasItsMesh_Readable()
        {
            foreach (var s in UcKitShapes.All)
            {
                var m = UndercityKitView.MeshOf(s);
                Assert.That(m, Is.Not.Null, s.Mesh + " is not in HlMeshRefs (Rebuild Mesh Refs)");
                Assert.That(m.isReadable, s.Mesh);
            }
        }

        [Test]
        public void MeshBounds_SitInTheLotRect_WithinOneMetre_ForEveryRot()
        {
            foreach (var s in UcKitShapes.All)
            {
                var m = UndercityKitView.MeshOf(s); if (m == null) continue;
                var b = m.bounds;
                for (int r = 0; r < 4; r++)
                {
                    var l = LotFor(s, r); var o = UndercityKitView.Origin(l); var q = UndercityKitView.Yaw(l);
                    Vector3 lo = Vector3.positiveInfinity, hi = Vector3.negativeInfinity;
                    for (int c = 0; c < 8; c++)
                    {
                        var p = o + q * new Vector3((c & 1) == 0 ? b.min.x : b.max.x, (c & 2) == 0 ? b.min.y : b.max.y, (c & 4) == 0 ? b.min.z : b.max.z);
                        lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p);
                    }
                    string at = s.Mesh + " rot " + r;
                    Assert.That(lo.x, Is.GreaterThanOrEqualTo(l.KX - 1f), at); Assert.That(hi.x, Is.LessThanOrEqualTo(l.KX + l.KW + 1f), at);
                    Assert.That(lo.z, Is.GreaterThanOrEqualTo(l.KZ - 1f), at); Assert.That(hi.z, Is.LessThanOrEqualTo(l.KZ + l.KD + 1f), at);
                    Assert.That(lo.y, Is.EqualTo(1f + l.Y).Within(1f), at); Assert.That(hi.y, Is.LessThanOrEqualTo(1f + l.Y + s.H + 1f), at);
                }
            }
        }

        [Test]
        public void NoFace_IsDrawnRed()
        {
            foreach (var s in UcKitShapes.All)
            {
                var m = UndercityKitView.MeshOf(s); if (m == null) continue;
                foreach (var c in m.colors) Assert.That(UndercityHousingView.IsRed(UndercityKitView.Colour(c).gamma), Is.False, s.Mesh);
            }
        }

        // S5 night pass: only a big flat vertical face is a wall (window slots land there and nowhere else)
        [Test]
        public void FindWalls_BigFlatFace_IsAWall_SignAwningAndRoofAreNot()
        {
            var v = new List<Vector3>(); var t = new List<int>();
            void Quad(Vector3 o, Vector3 du, Vector3 dv) { int b = v.Count; v.Add(o); v.Add(o + du); v.Add(o + du + dv); v.Add(o + dv); t.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 }); }
            Quad(Vector3.zero, new Vector3(9.6f, 0, 0), new Vector3(0, 10.8f, 0));                  // 9.6 x 10.8 wall: yes
            Quad(new Vector3(0, 0, 3), new Vector3(2, 0, 0), new Vector3(0, 1, 0));                // 2 x 1 sign board: no
            Quad(new Vector3(0, 4, 0), new Vector3(8, 0, 0), new Vector3(0, 0, 2));                // awning, horizontal: no
            Quad(new Vector3(20, 0, 0), new Vector3(0.3f, 0, 0), new Vector3(0, 9, 0));            // pipe, 9 x 0.3: no
            var w = UndercityKitView.FindWalls(v.ToArray(), t.ToArray());
            Assert.That(w.Count, Is.EqualTo(1));
            Assert.That(w.Comp[0] + w.Comp[1], Is.EqualTo(2), "the wall's two triangles");
            Assert.That(w.Comp[2] + w.Comp[3] + w.Comp[4] + w.Comp[5] + w.Comp[6] + w.Comp[7], Is.EqualTo(0));
            Assert.That(w.Bays[1], Is.EqualTo(5)); Assert.That(w.Floors[1], Is.EqualTo(3));
            Assert.That(w.Alpha(1) * UndercityKitView.FloorsEnc, Is.EqualTo(3f).Within(1e-3f), "the alpha is floors over 128");
            var far = w.Bay(1, new Vector3(9.6f, 10.8f, 0)); var near = w.Bay(1, Vector3.zero);
            Assert.That(near.y, Is.EqualTo(0f).Within(1e-4f)); Assert.That(Mathf.Abs(far.x - near.x), Is.EqualTo(5f).Within(1e-4f), "the face spans 5 bays whichever end the tangent starts at"); Assert.That(far.y, Is.EqualTo(10.8f / 3.5f).Within(1e-4f), "rows are exactly 3.5 m");
        }

        [Test]
        public void CivicGlow_CyanAndPinkBecomeWhiteAndRed_AmberStays()
        {
            var cyan = UndercityKitView.CivicGlow(new Color(0.05f, 0.75f, 1f, 1f)); var pink = UndercityKitView.CivicGlow(new Color(1f, 0.08f, 0.32f, 1f));
            var lilac = UndercityKitView.CivicGlow(new Color(0.58f, 0.07f, 1f, 1f)); var amber = new Color(1f, 0.45f, 0.06f, 1f);
            Assert.That(cyan.r, Is.GreaterThan(0.9f)); Assert.That(cyan.g, Is.GreaterThan(0.9f)); Assert.That(cyan.b, Is.GreaterThan(0.85f));
            Assert.That(pink.r, Is.EqualTo(1f).Within(1e-4f)); Assert.That(pink.g, Is.LessThan(0.1f)); Assert.That(pink.b, Is.LessThan(0.1f));
            Assert.That(lilac.g, Is.GreaterThan(0.9f), "lilac goes white");
            Assert.That(UndercityKitView.CivicGlow(amber), Is.EqualTo(amber));
            var lime = UndercityKitView.CivicGlow(new Color(0.47f, 0.89f, 0.04f, 1f)); Assert.That(lime.r, Is.GreaterThan(0.85f)); Assert.That(lime.b, Is.GreaterThan(0.8f), "lime goes white");
        }

        // S5: the Undercity's baked columns and glow cells carry no teal, cyan, blue, magenta or lilac (pink and cyan are the Krew's only)
        [Test]
        public void UndercityRole_HasNoTealCyanBlueMagentaOrLilac()
        {
            int n = 0;
            for (byte i = 1; i < Hardlight.Gen.Ink.Rgb.Length; i++)
                foreach (BuildingKind k in System.Enum.GetValues(typeof(BuildingKind)))
                {
                    if (!BoardPalette.UndercityRole(i, k, out var c)) continue;
                    n++; Color.RGBToHSV(c, out float h, out float sat, out _);
                    bool off = sat > 0.3f && h * 360f > 150f && h * 360f < 335f;
                    Assert.That(off, Is.False, "role " + i + " kind " + k + " is " + ColorUtility.ToHtmlStringRGB(c));
                }
            Assert.That(n, Is.GreaterThan(10));
            Assert.That(BoardPalette.UndercityRole(Hardlight.Gen.Ink.PadPaint, BuildingKind.None, out _), Is.False, "the Krew's pad ring keeps its pink");
        }

        [Test]
        public void UndercityStreet_IsNeutralGrey_NotViolet_AndOtherDistrictsKeepTheirs()
        {
            Assert.That(BoardPalette.UndercityRole(Hardlight.Gen.Ink.Street, BuildingKind.None, out var c), Is.True);
            Assert.That(Mathf.Abs(c.b - c.r), Is.LessThan(0.06f), "no violet cast: blue stays within 6% of red");
            Assert.That(c.g, Is.GreaterThanOrEqualTo(Mathf.Min(c.r, c.b) - 0.001f), "green is not the lowest channel (that is the violet)");
            Assert.That(c.r, Is.LessThan(0.35f), "still a dark asphalt");
            BoardPalette.UndercityLevel = false;
            try { Assert.That(BoardPalette.District(Hardlight.Gen.Ink.Street, Color.black, Band.Undercity), Is.EqualTo(BoardPalette.FlatBase(Hardlight.Gen.Ink.Street, Color.black)), "off the Undercity the street keeps its colour"); }
            finally { BoardPalette.UndercityLevel = false; }
        }

        [Test]
        public void CivicLit_TealBlueVioletGoGreyWhite_GreysAndWarmsStay_PinkIsRed()
        {
            foreach (var teal in new[] { new Color(0.03f, 0.35f, 0.38f, 1f), new Color(0.05f, 0.1f, 0.6f, 1f), new Color(0.3f, 0.12f, 0.7f, 1f) })
            {
                var o = UndercityKitView.CivicLit1(teal); Color.RGBToHSV(o, out _, out float sat, out _);
                Assert.That(sat, Is.LessThan(0.2f), "grey-white, not tinted: " + teal);
                Assert.That(o.a, Is.EqualTo(1f));
            }
            var amber = new Color(1f, 0.45f, 0.06f, 0.4f); Assert.That(UndercityKitView.CivicLit1(amber), Is.EqualTo(amber));
            var grey = new Color(0.3f, 0.31f, 0.33f, 1f); Assert.That(UndercityKitView.CivicLit1(grey), Is.EqualTo(grey));
            var red = UndercityKitView.CivicLit1(new Color(0.9f, 0.1f, 0.4f, 0.5f)); Assert.That(red.r, Is.GreaterThan(0.85f)); Assert.That(red.g, Is.LessThan(0.1f)); Assert.That(red.a, Is.EqualTo(0.5f), "the wall flag in alpha is kept");
        }

        [Test]
        public void Whole_IsFalse_FromTheFirstDamageStage()
        {
            var c = new Chunk { Id = 2, Hp = 100f, MaxHp = 100f, State = ChunkState.Standing };
            Assert.That(UndercityKitView.Whole(c), Is.True);
            c.Hp = 99.9f; Assert.That(UndercityKitView.Whole(c), Is.True, "a scratch keeps the building whole (kr0 c12b6bbe)");
            c.Hp = 60f; Assert.That(UndercityKitView.Whole(c), Is.False, "once a third is gone the voxels show");
            c.Hp = 100f; c.State = ChunkState.Falling; Assert.That(UndercityKitView.Whole(c), Is.False);
        }

        [Test]
        public void Whole_NeverChanges_ForAChunkNothingCanBreak_AndSwapsAtStageOne_ForTheRest()
        {
            var d = new District(4, new List<HlEvent>());
            var ids = new List<int>(); foreach (var c in d.Chunks) if (c.Kind == ChunkKind.Block && ids.Count < 3) ids.Add(c.Id);
            Assume.That(ids.Count == 3, "no block chunks");
            var plain = d.Chunks[ids[0]]; var spot = d.Chunks[ids[1]]; var shell = d.Chunks[ids[2]];
            d.RelaySpots.Add(spot.Id); d.Shell.Add(shell.Id);
            Assert.That(UndercityKitView.Destroyable(d, plain), Is.True);
            Assert.That(UndercityKitView.Destroyable(d, spot), Is.False, "a relay's spot cannot be shot (GDD-D199)");
            Assert.That(UndercityKitView.Destroyable(d, shell), Is.False, "a hall's shell cannot be shot");
            Assert.That(UndercityKitView.Destroyable(d, d.Chunks[District.GroundId]), Is.False);
            foreach (var c in new[] { plain, spot, shell }) { c.Hp = c.MaxHp; Assert.That(UndercityKitView.Whole(d, c), Is.True); }
            foreach (var c in new[] { plain, spot, shell }) c.Hp = c.MaxHp * 0.95f;
            Assert.That(UndercityKitView.Whole(d, plain), Is.True, "a scratch");
            foreach (var c in new[] { plain, spot, shell }) c.Hp = c.MaxHp * 0.5f;
            Assert.That(UndercityKitView.Whole(d, plain), Is.False, "a destroyable one swaps to voxels at its first damage stage");
            Assert.That(UndercityKitView.Whole(d, spot), Is.True, "an unbreakable one never changes, whatever its counters say");
            Assert.That(UndercityKitView.Whole(d, shell), Is.True);
            spot.State = ChunkState.Gone; Assert.That(UndercityKitView.Whole(d, spot), Is.False);
        }

        static void Call(HlDressing dr, string name) => typeof(HlDressing).GetMethod(name, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(dr, null);

        static int Materials(GameObject go)
        {
            var set = new HashSet<Material>();
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) foreach (var m in r.sharedMaterials) if (m) set.Add(m);
            return set.Count;
        }

        [Test]
        public void Damage_DropsExactlyThatChunksBuckets_AndAddsNoMaterial()
        {
            var d = new District(4, new List<HlEvent>());
            Assume.That(d.Level.Under != null && d.Level.Under.Kit, "no kit lots in this build's Undercity");
            LookProfile.Set("ucbldg", false);
            var off = new GameObject("dressing off"); var dOff = off.AddComponent<HlDressing>(); dOff.Build(d, 4);
            LookProfile.Set("ucbldg", true);
            var on = new GameObject("dressing on"); var dr = on.AddComponent<HlDressing>(); dr.Build(d, 4);
            try
            {
                Assert.That(dr.KitBuildings, Is.GreaterThan(0));
                Assert.That(Materials(on), Is.LessThanOrEqualTo(Materials(off) + 2), "at most +2 materials: the kit buildings' own (S5 kitMat) and the ring's");
                var b0 = dr.KitBuckets[0]; int other = -1;
                foreach (var b in dr.KitBuckets) if (b.Chunk != b0.Chunk) { other = b.Chunk; break; }
                Assert.That(dr.KitBucketsShown(b0.Chunk), Is.GreaterThan(0));
                var ch = d.Chunks[b0.Chunk]; float hp = ch.Hp;
                ch.Hp = ch.MaxHp * 0.5f;   // past the first damage stage (kr0 c12b6bbe)
                Call(dr, "KitPoll");
                Assert.That(dr.KitBucketsShown(b0.Chunk), Is.EqualTo(0));
                if (other > 0) Assert.That(dr.KitBucketsShown(other), Is.GreaterThan(0));
                ch.Hp = hp;
            }
            finally { Object.DestroyImmediate(on); Object.DestroyImmediate(off); }
        }

        // Nothing floats (kr0 2026-11-23, the green box over a gateway): every kit instance's lowest vertices stand on a solid cell or the street
        // within 0.5 m, and every roof piece over a hidden skin volume sits on that skin's top, not on voxels the skin hides.
        static bool Solid(District d, float x, float y, float z) => UndercityKitView.SolidAt(d, x, y, z);

        [Test]
        public void NoKitPiece_OrSkin_OrRoofProp_FloatsOverEmptySpace()
        {
            var d = new District(4, new List<HlEvent>());
            Assume.That(d.Level.Under != null && d.Level.Under.Kit, "no kit lots in this build's Undercity");
            var vols = new List<UndercityKitView.Vol>();
            var insts = UndercityKitView.Instances(d, vols);
            var bad = new List<string>();
            foreach (var it in insts)
            {
                if (it.Name == UndercityKitView.DeckMesh) continue;   // a deck span is carried by its pillars and piers, over air by design; the piers are checked
                var k = UndercityHousingView.Data(it.Near);
                float lo = float.MaxValue;
                for (int i = 0; i < k.V.Length; i++) lo = Mathf.Min(lo, it.M.MultiplyPoint3x4(k.V[i]).y);
                int n = 0, ok = 0;
                for (int i = 0; i < k.V.Length; i++)
                {
                    var w = it.M.MultiplyPoint3x4(k.V[i]); if (w.y > lo + 0.3f) continue;
                    n++; if (Solid(d, w.x, lo, w.z)) ok++;
                }
                if (n > 0 && ok * 2 < n) bad.Add(it.Name + " at " + it.Axis + ": " + ok + "/" + n + " base vertices on solid");
            }
            foreach (int seed in new[] { 4, 7, 16, 21, 42, 99 })
            foreach (var p in UndercityPlan.Place(d, seed))
            {
                if (p.Band != UcBand.RoofClutter && p.Band != UcBand.Roof) continue;
                if (!Solid(d, p.Cx + 0.5f, p.Base, p.Cz + 0.5f)) { bad.Add("seed " + seed + " " + p.Shape + " at " + p.Pos + ": no voxel under its base " + p.Base); continue; }
                float top = float.NegativeInfinity; bool hidden = false;
                foreach (var v in vols)
                    if (p.Cx >= v.X0 && p.Cx < v.X1 && p.Cz >= v.Z0 && p.Cz < v.Z1 && p.Cy >= v.Y0 - 1 && p.Cy < v.Y1) hidden = true;
                if (!hidden) continue;
                foreach (var it in insts)
                    if (p.Cx >= it.X0 && p.Cx < it.X1 && p.Cz >= it.Z0 && p.Cz < it.Z1)
                    {
                        var b = it.Near.bounds; float y = float.NegativeInfinity;
                        for (int c = 0; c < 8; c++) y = Mathf.Max(y, it.M.MultiplyPoint3x4(new Vector3(b.center.x, (c & 1) == 0 ? b.min.y : b.max.y, b.center.z)).y);
                        top = Mathf.Max(top, y);
                    }
                if (top < p.Base - 0.5f) bad.Add("seed " + seed + " " + p.Shape + " at " + p.Pos + ": base " + p.Base + " over a skin that ends at " + top);
            }
            Assert.That(bad, Is.Empty, string.Join("\n", bad));
        }

        [Test]
        public void PassBHouseMeshes_AreRetiredFromTheBuild_AndHousingOnDrawsNothingWithoutThrowing()
        {
            Assert.That(HlMeshRefs.TryGet("uc-kit-house-KitA_Rooftop_Parapet_U", out _, out _), Is.False, "the pass B house meshes ship no more (ASSET-102 r3)");
            UndercityHousingView.ClearCache();
            var d = new District(4, new List<HlEvent>());
            LookProfile.Set("uchousing", true);
            var go = new GameObject("dressing"); var dr = go.AddComponent<HlDressing>();
            try { dr.Build(d, 4); Assert.That(dr.HousingInst.Count, Is.EqualTo(0)); }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
