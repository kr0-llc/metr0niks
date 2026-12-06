using System.Collections.Generic;
using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // The ASSET-032 street props (BOARD.md, Propaganda, billboards and street props, item 7): the kit table, placement off the walk lane,
    // caps, bands, and the vending-to-newsbox gap (narrative-consistency NC-9). View rules only. One rule per test.
    public class HardlightStreetPropsTests
    {
        const float LaneSlack = 0.1f;   // float slack on the wall-foot distance test (a prop's centre sits Size.z / 2 + 0.1 m out, plus the test's 0.5 m)
        static readonly int[] Seeds = { 1, 2, 3, 4, 5, 6, 7, 8 };
        static readonly Dictionary<int, District> districts = new Dictionary<int, District>();
        static readonly Dictionary<int, List<StreetProp>> placed = new Dictionary<int, List<StreetProp>>();
        static readonly int Kinds = System.Enum.GetValues(typeof(StreetPropKind)).Length;

        [SetUp] public void On() => LookProfile.SetAll(true);
        [TearDown] public void Off() => LookProfile.SetAll(true);

        static District D(int seed)
        {
            if (!districts.TryGetValue(seed, out var d)) districts[seed] = d = new District(seed, new List<HlEvent>());
            return d;
        }
        static List<StreetProp> P(int seed)
        {
            if (!placed.TryGetValue(seed, out var l)) placed[seed] = l = StreetProps.Place(D(seed), seed, HlDressing.Place(D(seed), seed));
            return l;
        }

        [Test]
        public void Kit_OneRowPerKindWithASourceAndACap()
        {
            var kinds = new HashSet<StreetPropKind>();
            foreach (var r in StreetPropKit.Rows) { Assert.IsTrue(kinds.Add(r.Kind), r.Kind + " once"); Assert.Greater(r.Cap, 0); Assert.Greater(r.Size.y, 0f); Assert.IsTrue(r.Source == PropSource.Procedural || (r.Source == PropSource.TripoGlb && r.Ref.StartsWith("street-")), "procedural boxes, or a street-kit GLB with the box as fallback"); }
            Assert.AreEqual(System.Enum.GetValues(typeof(StreetPropKind)).Length, kinds.Count);
        }

        [Test]
        public void Kit_ASourceSwapNeverMovesAProp()
        {
            var before = StreetProps.Place(D(4), 4, HlDressing.Place(D(4), 4));
            var rows = StreetPropKit.Rows; var keep = (PropRow[])rows.Clone();
            try
            {
                for (int i = 0; i < rows.Length; i++) { rows[i].Source = PropSource.PackPrefab; rows[i].Ref = "pack"; }
                var after = StreetProps.Place(D(4), 4, HlDressing.Place(D(4), 4));
                Assert.AreEqual(before.Count, after.Count);
                for (int i = 0; i < before.Count; i++) Assert.AreEqual(before[i].Pos, after[i].Pos);
            }
            finally { System.Array.Copy(keep, rows, rows.Length); }
        }

        [Test]
        public void Place_SameSeedSameProps()
        {
            var a = StreetProps.Place(D(3), 3, HlDressing.Place(D(3), 3)); var b = StreetProps.Place(D(3), 3, HlDressing.Place(D(3), 3));
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++) { Assert.AreEqual(a[i].Pos, b[i].Pos); Assert.AreEqual(a[i].Kind, b[i].Kind); }
        }

        [Test]
        public void Caps_HoldPerKind()
        {
            foreach (int s in Seeds)
            {
                var n = new int[Kinds]; foreach (var p in P(s)) n[(int)p.Kind]++;
                foreach (var r in StreetPropKit.Rows) Assert.LessOrEqual(n[(int)r.Kind], r.Cap, "seed " + s + " " + r.Kind);
            }
        }

        [Test]
        public void Place_EveryKindShowsUpOverEightSeeds()
        {
            var n = new int[Kinds]; foreach (int s in Seeds) foreach (var p in P(s)) n[(int)p.Kind]++;
            foreach (var r in StreetPropKit.Rows) Debug.Log("HLPROPS " + r.Kind + " " + n[(int)r.Kind] + " over 8 seeds");
            foreach (var k in new[] { StreetPropKind.Bollard, StreetPropKind.Vending, StreetPropKind.Kiosk, StreetPropKind.NewsBox, StreetPropKind.Barrel, StreetPropKind.Mast }) Assert.Greater(n[(int)k], 0, k.ToString());
        }

        [Test]
        public void Lane_EveryWallFootPropLeavesTheWalkLaneOpen()
        {
            foreach (int s in Seeds)
                foreach (var p in P(s))
                {
                    if (p.Kind == StreetPropKind.StencilPlate || p.Kind == StreetPropKind.Mast) continue;   // masts stand on a kerb line, not at a wall foot (UndercityLightsTests)
                    Assert.GreaterOrEqual(HlDressing.FreeRun(D(s).Grid, p.Cx, p.Cy, p.Cz, p.Dir), HlDressing.LaneWidth + 2, "seed " + s + " " + p.Kind);
                    var face = new Vector3(p.Cx + 0.5f, p.Cy, p.Cz + 0.5f); var d = p.Pos - face; d.y = 0;
                    Assert.LessOrEqual(Mathf.Abs(Vector3.Dot(d, Billboards.Outward(p.Dir))), Mathf.Max(2.5f, StreetPropKit.Row(p.Kind).Size.z * 0.5f + 0.6f + LaneSlack), "at the wall foot");
                }
        }

        [Test]
        public void Gap_VendingMachinesKeepTwelveMetresFromNewsBoxes()
        {
            foreach (int s in Seeds)
                foreach (var a in P(s))
                {
                    if (a.Kind != StreetPropKind.Vending) continue;
                    foreach (var b in P(s)) if (b.Kind == StreetPropKind.NewsBox) { var d = a.Pos - b.Pos; d.y = 0; Assert.GreaterOrEqual(d.magnitude, StreetProps.VendingNewsGap - 1f, "seed " + s); }
                }
        }

        [Test]
        public void Bands_BarrelsInTheUndercityNewsBoxesOnTheCivicStrip()
        {
            foreach (int s in Seeds)
                foreach (var p in P(s))
                {
                    if (p.Kind == StreetPropKind.Barrel) Assert.AreEqual(Band.Undercity, p.Band);
                    if (p.Kind == StreetPropKind.NewsBox) Assert.AreEqual(Band.Civic, p.Band);
                }
        }

        [Test]
        public void Stencils_OnePlatePerBarricade()
        {
            var bars = new List<HlWeather.Barricade>(); HlWeather.PlaceBarricades(D(4), bars);
            int n = 0; foreach (var p in P(4)) if (p.Kind == StreetPropKind.StencilPlate) n++;
            Assert.AreEqual(Mathf.Min(bars.Count, StreetPropKit.Row(StreetPropKind.StencilPlate).Cap), n);
        }

        [Test]
        public void Glb_StreetKitMeshesAreInTheRefsWithTheirTextures()
        {
            foreach (var r in StreetPropKit.Rows)
                if (r.Source == PropSource.TripoGlb && r.Kind != StreetPropKind.Wreck)
                {
                    Assert.IsTrue(HlMeshRefs.TryGet(r.Ref, out var mesh, out var tex), r.Ref + " in HlMeshRefs");
                    Assert.IsNotNull(mesh); Assert.IsNotNull(tex);
                    var b = mesh.bounds.size; Assert.That(b.y, Is.EqualTo(r.Size.y).Within(r.Size.y * 0.1f), r.Ref + " height matches its row (metres)");
                    Assert.That(b.x, Is.EqualTo(r.Size.x).Within(r.Size.x * 0.1f), r.Ref + " width matches its row (metres)");
                }
            foreach (var (name, nat) in StreetPropKit.Wrecks)
            {
                Assert.IsTrue(HlMeshRefs.TryGet(name, out var mesh, out var tex), name + " in HlMeshRefs (Hardlight > Build > Rebuild Mesh Refs)");
                Assert.IsNotNull(mesh); Assert.IsNotNull(tex);
                var b = mesh.bounds.size;
                Assert.That(b.y, Is.EqualTo(nat.y).Within(nat.y * 0.1f), name + " height"); Assert.That(b.z, Is.EqualTo(nat.z).Within(nat.z * 0.1f), name + " length");
            }
        }

        [Test]
        public void Glb_BuiltPropsUseTheMeshAndOneMaterialPerKind()
        {
            var go = new GameObject("dressing"); var dr = go.AddComponent<HlDressing>();
            try
            {
                dr.Build(D(4), 4);
                var mats = new Dictionary<string, HashSet<Material>>(); int glb = 0;
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
                    if (mf.sharedMesh != null && (mf.name == "vending" || mf.name == "kiosk" || mf.name == "mast" || mf.name.EndsWith("-derelict"))) { glb++; var n = mf.name; if (!mats.ContainsKey(n)) mats[n] = new HashSet<Material>(); mats[n].Add(mf.GetComponent<MeshRenderer>().sharedMaterial); }
                Assert.Greater(glb, 0, "some street-kit props stand in the district");
                foreach (var kv in mats) Assert.AreEqual(1, kv.Value.Count, kv.Key + ": one shared material");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Glb_VendingMaterialIsTintedOffCrewPink()
        {
            // the baked panel is megacorp magenta; the material multiplies it by the Commerce tint, which the boards test pins 20 degrees off crew pink
            Assert.That(BoardRefs.CommerceTint.r, Is.LessThan(BoardRefs.CommerceTint.b));
            var go = new GameObject("dressing"); var dr = go.AddComponent<HlDressing>();
            try
            {
                dr.Build(D(4), 4);
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
                    if (mf.sharedMesh != null && mf.name == "vending") { var c = mf.GetComponent<MeshRenderer>().sharedMaterial.GetColor("_BaseColor"); Assert.Less(c.r, c.b, "red is pulled back"); return; }
                Assert.Inconclusive("no vending machine on seed 4");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Place_LogsTheCaptureSeedProps()
        {
            // the probe and capture seed: where the street-kit props stand, to stage the captures with `tp` (one of each kind, then the rest)
            var d = new District(4242, new List<HlEvent>());
            var list = StreetProps.Place(d, 4242, HlDressing.Place(d, 4242)); var seen = new HashSet<StreetPropKind>();
            var sb = new System.Text.StringBuilder("HLPROPPOS 4242");
            foreach (var p in list) if (p.Kind != StreetPropKind.StencilPlate && p.Kind != StreetPropKind.Bollard && seen.Add(p.Kind)) sb.Append($" {p.Kind} {p.Pos.x:0} {p.Pos.y:0} {p.Pos.z:0} dir {p.Dir};");
            foreach (var p in list) if (p.Kind == StreetPropKind.Vending || p.Kind == StreetPropKind.Kiosk || p.Kind == StreetPropKind.Mast) sb.Append($"\n  {p.Kind} {p.Pos.x:0} {p.Pos.y:0} {p.Pos.z:0} dir {p.Dir}");
            Debug.Log(sb.ToString());
            Assert.Pass();
        }

        // ---- the wrecks (rusted hulks, background only)

        static IEnumerable<(int seed, StreetProp p)> Wrecks()
        {
            foreach (int s in Seeds) foreach (var p in P(s)) if (p.Kind == StreetPropKind.Wreck) yield return (s, p);
        }

        [Test]
        public void Wreck_TwoHulksBothUnderTheCapOfTwoToFour()
        {
            var row = StreetPropKit.Row(StreetPropKind.Wreck);
            Assert.That(row.Cap, Is.InRange(2, 4));
            Assert.AreEqual(2, StreetPropKit.Wrecks.Length);
            foreach (var (name, nat) in StreetPropKit.Wrecks)
            {
                Assert.IsTrue(name.StartsWith("street-") && name.EndsWith("-derelict"), name);
                Assert.LessOrEqual(nat.x, row.Size.z + 0.01f, name + ": its width fits the row's depth (laid along the wall)");
                Assert.LessOrEqual(nat.z, row.Size.x + 0.01f, name + ": its length fits the row's length");
                Assert.LessOrEqual(nat.y, row.Size.y + 0.01f, name + ": its height under the row's");
            }
        }

        [Test]
        public void Wreck_OnlyUndercityOrAvenueBelowThePodium_OutsideTheClearDisc()
        {
            foreach (var (s, p) in Wrecks())
            {
                Assert.IsTrue(p.Band == Band.Undercity || p.Band == Band.Avenue, "seed " + s + " " + p.Band);
                Assert.Less(p.Pos.y, Hardlight.Gen.RaidGen.PodY, "seed " + s + ": never on the podium");
                var lv = D(s).Level; var e = p.Pos - new Vector3(lv.Extract[0] + 0.5f, p.Pos.y, lv.Extract[2] + 0.5f); e.y = 0;
                Assert.GreaterOrEqual(e.magnitude, lv.ExtractR + StreetProps.ClearDiscPad + StreetProps.HullHalfDiagonal - 0.01f, "seed " + s + ": the hull outside the uplink's clear disc");
            }
        }

        [Test]
        public void Wreck_KeepsItsGapToOtherWrecksAndProps()
        {
            foreach (int s in Seeds)
            {
                var l = P(s);
                for (int i = 0; i < l.Count; i++)
                {
                    if (l[i].Kind != StreetPropKind.Wreck) continue;
                    for (int j = 0; j < l.Count; j++)
                    {
                        if (j == i) continue;
                        var d = l[i].Pos - l[j].Pos; d.y = 0;
                        float gap = l[j].Kind == StreetPropKind.Wreck ? StreetProps.WreckGap : StreetProps.WreckPropGap;
                        Assert.GreaterOrEqual(d.magnitude, gap - 0.01f, "seed " + s + " wreck to " + l[j].Kind);
                    }
                }
            }
        }

        // The hulk's whole box (10 m along the wall, 5 m out, 4.4 m up, read 0.5 m inside its faces) holds no solid voxel: no deck slab,
        // awning or overhang cuts through it.
        [Test]
        public void Wreck_NoVoxelInsideTheHull()
        {
            var size = StreetPropKit.Row(StreetPropKind.Wreck).Size;
            foreach (var (s, p) in Wrecks())
            {
                var g = D(s).Grid; var n = Billboards.Outward(p.Dir); var t = Billboards.Tangent(p.Dir);
                for (float a = -size.x * 0.5f + 0.5f; a <= size.x * 0.5f - 0.5f + 1e-3f; a += 0.5f)
                    for (float o = -size.z * 0.5f + 0.5f; o <= size.z * 0.5f - 0.5f + 1e-3f; o += 0.5f)
                        for (float h = 0.5f; h <= size.y - 0.5f + 1e-3f; h += 0.5f)
                        {
                            var q = p.Pos + t * a + n * o + Vector3.up * h;
                            Assert.AreEqual(0, g.Get(Mathf.FloorToInt(q.x), Mathf.FloorToInt(q.y), Mathf.FloorToInt(q.z)), $"seed {s} wreck at {p.Pos}: solid at {q}");
                        }
            }
        }

        // Wrecks need an 11 m flat wall run on a wide street, so not every seed has one: over forty seeds at least one stands.
        [Test]
        public void Wreck_ShowsUpOverFortySeeds()
        {
            int n = 0;
            for (int s = 1; s <= 40; s++)
            {
                var d = s <= Seeds.Length ? D(s) : new District(s, new List<HlEvent>());   // only the eight test seeds stay cached (a district is a large grid)
                foreach (var p in StreetProps.Place(d, s, HlDressing.Place(d, s))) if (p.Kind == StreetPropKind.Wreck) n++;
            }
            Debug.Log("HLPROPS Wreck " + n + " over 40 seeds");
            Assert.Greater(n, 0);
        }

        // The wrecks go down after the rest: with them taken out, every other prop stands exactly where it did.
        [Test]
        public void Wreck_NeverMovesAnotherProp()
        {
            var rows = StreetPropKit.Rows; int w = System.Array.FindIndex(rows, r => r.Kind == StreetPropKind.Wreck); int cap = rows[w].Cap;
            var withWrecks = StreetProps.Place(D(5), 5, HlDressing.Place(D(5), 5));
            List<StreetProp> without;
            try { rows[w].Cap = 0; without = StreetProps.Place(D(5), 5, HlDressing.Place(D(5), 5)); }
            finally { rows[w].Cap = cap; }
            var rest = withWrecks.FindAll(p => p.Kind != StreetPropKind.Wreck);
            Assert.AreEqual(without.Count, rest.Count);
            for (int i = 0; i < rest.Count; i++) { Assert.AreEqual(without[i].Pos, rest[i].Pos); Assert.AreEqual(without[i].Kind, rest[i].Kind); }
        }

        [Test]
        public void Wreck_SameSeedSameHulks()
        {
            var a = StreetProps.Place(D(6), 6, HlDressing.Place(D(6), 6)).FindAll(p => p.Kind == StreetPropKind.Wreck);
            var b = StreetProps.Place(D(6), 6, HlDressing.Place(D(6), 6)).FindAll(p => p.Kind == StreetPropKind.Wreck);
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++) { Assert.AreEqual(a[i].Pos, b[i].Pos); Assert.AreEqual(a[i].Variant, b[i].Variant); Assert.Less(a[i].Variant, StreetPropKit.Wrecks.Length); }
        }

        [Test]
        public void Wreck_WithNoMeshDrawsTheBox_AndIsNeverTrampled()
        {
            var go = new GameObject("dressing"); var dr = go.AddComponent<HlDressing>(); var old = HlDressing.StreetGlbOn;
            try
            {
                HlDressing.StreetGlbOn = false;
                int seed = -1; foreach (int s in Seeds) foreach (var p in P(s)) if (seed < 0 && p.Kind == StreetPropKind.Wreck) seed = s;
                Assume.That(seed >= 0, "a wreck on one of the eight seeds");
                dr.Build(D(seed), seed);
                int boxes = 0, glbs = 0, trampleable = 0;
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true)) { if (mf.name == "wreck") boxes++; if (mf.name.EndsWith("-derelict")) glbs++; }
                Assert.Greater(boxes, 0, "the procedural hulk stands in"); Assert.AreEqual(0, glbs);
                foreach (var p in dr.StreetPropList) if (p.Kind != StreetPropKind.StencilPlate && p.Kind != StreetPropKind.Wreck) trampleable++;
                Assert.AreEqual(trampleable, dr.StreetPropObjects, "every box prop but the hulks is on the trample list: a hulk is background, not a breakable");
            }
            finally { HlDressing.StreetGlbOn = old; Object.DestroyImmediate(go); }
        }

        [Test]
        public void Glb_EnoughCacheSlotsForEveryKindAndHulk()
        {
            Assert.LessOrEqual(Kinds + StreetPropKit.Wrecks.Length - 1, HlDressing.GlbSlots);
        }

        [Test]
        public void Switch_PropsOffBuildsNone()
        {
            LookProfile.Props = false;
            var go = new GameObject("dressing"); var dr = go.AddComponent<HlDressing>();
            try { dr.Build(D(4), 4); Assert.AreEqual(0, dr.StreetPropList.Count); Assert.AreEqual(0, dr.StreetPropObjects); }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Trample_APropGoesUnderTheMechsFoot()
        {
            var go = new GameObject("dressing"); var dr = go.AddComponent<HlDressing>();
            try
            {
                dr.Build(D(4), 4);
                StreetProp first = default; bool any = false; foreach (var p in dr.StreetPropList) if (p.Kind != StreetPropKind.StencilPlate && p.Kind != StreetPropKind.Mast && p.Kind != StreetPropKind.Wreck) { first = p; any = true; break; }
                Assume.That(any);
                int hit = 0; dr.Trampled += _ => hit++;
                dr.Tick(first.Pos);
                Assert.GreaterOrEqual(hit, 1);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Mast_IsPlacedByTheLightPlanAndNeverAtRandom()
        {
            Assert.Greater(StreetPropKit.Row(StreetPropKind.Mast).Cap, 6, "L1: the old cap of 6 is gone, the rhythm sets the count");
            var plan = UndercityLightPlan.Masts(D(4)); var list = P(4); int n = 0;
            foreach (var p in list) if (p.Kind == StreetPropKind.Mast) { n++; Assert.IsTrue(plan.Exists(m => (m.Pos - p.Pos).sqrMagnitude < 0.01f), $"mast {p.Pos} is a plan station"); }
            Assert.Greater(n, 10);
        }

        [Test]
        public void Mast_ViewMergesThemIntoFewMeshesAndAddsNoLight()
        {
            var go = new GameObject("dressing"); var dr = go.AddComponent<HlDressing>();
            try
            {
                dr.Build(D(4), 4);
                int masts = 0; foreach (var p in dr.StreetPropList) if (p.Kind == StreetPropKind.Mast) masts++;
                Assume.That(masts > 10);
                Assert.Greater(dr.MastMeshes, 0, "the masts merged (the GLB mesh is readable)");
                var sp = go.transform.Find("street props"); foreach (Transform c in sp) Assert.AreNotEqual("mast", c.name, "no per-mast object");
                bool tinted = false; foreach (Transform c in sp) if (c.name.StartsWith("masts ")) { var mat = c.GetComponent<MeshRenderer>().sharedMaterial; Assert.AreEqual(StreetPropKit.MastTint.r, mat.GetColor("_BaseColor").r, 1e-3f, "the merged masts wear the gunmetal tint"); tinted = true; }
                Assert.IsTrue(tinted);
                Assert.LessOrEqual(dr.MastMeshes, 12, "one merged mesh per 128 m square, never one object per mast");
                var root = go.transform.Find("street props"); Assert.IsNotNull(root); Assert.AreEqual(0, root.GetComponentsInChildren<Light>(true).Length, "the street props add no real-time Light");
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
