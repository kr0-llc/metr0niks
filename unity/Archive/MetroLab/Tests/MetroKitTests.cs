using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Metr0niks.MetroLab.Tests
{
    // Slice 3, the kit layer (metrolab-tdd.md section 7, "Prop and decal layer"): ASSET-042 canon cards on Showcase rows. One rule per test.
    public class MetroKitTests
    {
        static MetroKitLayer.AtlasJson atlas;
        static KitCatalog cat;
        static MetroPlan show;
        static List<KitPlacement> cards;

        [OneTimeSetUp]
        public void Setup()
        {
            atlas = MetroKitLayer.Parse(MetroKitLayer.ReadRects());
            cat = MetroKitLayer.CatalogOf(atlas);
            show = MetroShowcase.Build();
            cards = KitPlan.Build(show, cat);
        }

        [Test] public void Atlas_HasEightyFiveMinusRoofGuides_AsSeventyCards_AndTheTextureIsImported()
        {
            Assert.AreEqual(70, atlas.rects.Length, "ASSET-042 r2: 70 atlas cards");
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(MetroKitLayer.AtlasPath);
            Assert.IsNotNull(tex); Assert.AreEqual(atlas.width, tex.width); Assert.AreEqual(atlas.height, tex.height);
            Assert.IsNotNull(Shader.Find("MetroLab/InkCard"), "the card shader compiles and is found");
        }

        [Test] public void EveryKitCodeARowUses_ResolvesToAnAtlasRect()
        {
            foreach (var row in ShowcaseManifest.BuiltRows())
            {
                foreach (string code in row.Kit ?? new string[0])
                    if (KitPlan.IsCard(code)) Assert.IsNotNull(cat.Of(code), $"row {row.Row} {row.Name}: kit code '{code}' has no atlas rect");
                foreach (string code in KitPlan.CodesOf(row)) Assert.IsNotNull(cat.Of(code), $"row {row.Row}: card code '{code}' has no atlas rect");
            }
            foreach (var c in cards)
            {
                var r = System.Array.Find(atlas.rects, x => x.id == c.Id);
                Assert.IsNotNull(r, c.Id);
                Assert.That(r.u0, Is.InRange(0f, 1f)); Assert.That(r.u1, Is.InRange(0f, 1f)); Assert.That(r.v0, Is.InRange(0f, 1f)); Assert.That(r.v1, Is.InRange(0f, 1f));
                Assert.AreEqual(r.size_m[0], c.W, 1e-4f, "sized in metres from the rect JSON"); Assert.AreEqual(r.size_m[1], c.H, 1e-4f);
            }
        }

        [Test] public void ShopSigns_E_AndU_HaveNoWords()
        {
            int n = 0;
            foreach (var r in atlas.rects) if (r.code == "E" || r.code == "U") { n++; Assert.IsFalse(r.words, r.id + " is a shop sign: picture only"); }
            Assert.AreEqual(15, n, "six E and nine U cuts");
            foreach (var c in cards) if (c.Code == "E" || c.Code == "U") Assert.IsFalse(cat.Find(c.Id).Words, c.Id);
        }

        [Test] public void Cards_AreOnShowcaseRowsOnly_AndTheCityHasNone()
        {
            Assert.Greater(cards.Count, 40, "the street is dressed");
            foreach (var c in cards)
            {
                var row = ShowcaseManifest.Find(c.Row);
                Assert.IsNotNull(row, c.Id);
                Assert.IsTrue(row.Built);
                bool inSlot = false;
                foreach (var s in row.Slots)
                    if (s.Layer == SlotLayer.Ground && s.Contains((int)c.X, (int)c.Z - ShowcaseManifest.Axis, ShowcaseManifest.Apron)) inSlot = true;
                Assert.IsTrue(inSlot, $"{c.Id} at {c.X},{c.Z} is outside the slots of row {c.Row}");
            }
            var city = MetroPlan.Generate(MetroSettings.Default());
            Assert.IsNull(city.Gallery);
            Assert.AreEqual(0, KitPlan.Build(city, cat).Count, "a generated city has no kit");
        }

        [Test] public void Cards_StandOnAWall_FacingTheStreet()
        {
            foreach (var c in cards)
            {
                Assert.AreEqual(c.Z > ShowcaseManifest.Axis ? -1 : 1, c.NZ, "faces the axis: a row north of it faces -z");
                Assert.IsTrue(ShowcaseInfo.Solid(show, c.X, c.Y + c.H * .5f, c.Z - c.NZ * .5f), $"{c.Id} has a wall behind it");
                Assert.IsFalse(ShowcaseInfo.Solid(show, c.X, c.Y + c.H * .5f, c.Z + c.NZ * .5f), $"{c.Id} has air in front of it");
            }
        }

        [Test] public void StateAndMegacorpSets_AreNeverMixed_AndShopSignsStayOnShopRows()
        {
            foreach (var c in cards)
            {
                var row = ShowcaseManifest.Find(c.Row);
                bool state = row.Class == RowClass.State || row.Class == RowClass.Transit;
                if (c.Code == "a") Assert.IsTrue(state, $"State poster on row {row.Row}");
                if (c.Code == "b") Assert.IsFalse(state, $"megacorp ad on row {row.Row}");
                if (c.Code == "E" || c.Code == "U") Assert.IsTrue(row.Class == RowClass.Slum || row.Class == RowClass.Krew, $"shop sign on row {row.Row}");
            }
        }

        [Test] public void Placements_AreDeterministic_AndOutsideThePlanAndShowcaseHashes()
        {
            ulong a = KitPlan.Hash(cards), b = KitPlan.Hash(KitPlan.Build(MetroShowcase.Build(), cat));
            Assert.AreEqual(a, b);
            ulong planHash = show.PlanHash(), showHash = show.Gallery.Hash(show);
            KitPlan.Build(show, cat);
            Assert.AreEqual(planHash, show.PlanHash(), "building the kit does not touch the plan");
            Assert.AreEqual(showHash, show.Gallery.Hash(show));
        }

        [Test] public void ACodeWithNoRect_DrawsNothing()
        {
            var empty = new KitCatalog();
            Assert.AreEqual(0, KitPlan.Build(show, empty).Count);
        }

        [Test] public void TheLayer_BuildsOneQuadPerCard_OnShowcaseAndNoneOnTheCity()
        {
            var go = new GameObject("kit test");
            try
            {
                var layer = go.AddComponent<MetroKitLayer>();
                layer.Build(show);
                Assert.AreEqual(cards.Count, layer.Cards);
                Assert.AreEqual(cards.Count * 2, layer.Triangles);
                Assert.IsNotNull(go.transform.Find("kit cards"));
                layer.Build(MetroPlan.Generate(MetroSettings.Default()));
                Assert.AreEqual(0, layer.Cards);
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
