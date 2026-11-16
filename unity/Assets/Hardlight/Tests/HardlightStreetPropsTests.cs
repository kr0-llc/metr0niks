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
                var n = new int[7]; foreach (var p in P(s)) n[(int)p.Kind]++;
                foreach (var r in StreetPropKit.Rows) Assert.LessOrEqual(n[(int)r.Kind], r.Cap, "seed " + s + " " + r.Kind);
            }
        }

        [Test]
        public void Place_EveryKindShowsUpOverEightSeeds()
        {
            var n = new int[7]; foreach (int s in Seeds) foreach (var p in P(s)) n[(int)p.Kind]++;
            foreach (var r in StreetPropKit.Rows) Debug.Log("HLPROPS " + r.Kind + " " + n[(int)r.Kind] + " over 8 seeds");
            foreach (var k in new[] { StreetPropKind.Bollard, StreetPropKind.Vending, StreetPropKind.Kiosk, StreetPropKind.NewsBox, StreetPropKind.Barrel, StreetPropKind.Mast }) Assert.Greater(n[(int)k], 0, k.ToString());
        }

        [Test]
        public void Lane_EveryWallFootPropLeavesTheWalkLaneOpen()
        {
            foreach (int s in Seeds)
                foreach (var p in P(s))
                {
                    if (p.Kind == StreetPropKind.StencilPlate) continue;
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
                if (r.Source == PropSource.TripoGlb)
                {
                    Assert.IsTrue(HlMeshRefs.TryGet(r.Ref, out var mesh, out var tex), r.Ref + " in HlMeshRefs");
                    Assert.IsNotNull(mesh); Assert.IsNotNull(tex);
                    var b = mesh.bounds.size; Assert.That(b.y, Is.EqualTo(r.Size.y).Within(r.Size.y * 0.1f), r.Ref + " height matches its row (metres)");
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
                    if (mf.sharedMesh != null && (mf.name == "vending" || mf.name == "kiosk" || mf.name == "mast")) { glb++; var n = mf.name; if (!mats.ContainsKey(n)) mats[n] = new HashSet<Material>(); mats[n].Add(mf.GetComponent<MeshRenderer>().sharedMaterial); }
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
                StreetProp first = default; bool any = false; foreach (var p in dr.StreetPropList) if (p.Kind != StreetPropKind.StencilPlate) { first = p; any = true; break; }
                Assume.That(any);
                int hit = 0; dr.Trampled += _ => hit++;
                dr.Tick(first.Pos);
                Assert.GreaterOrEqual(hit, 1);
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
