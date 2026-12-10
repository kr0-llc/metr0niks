using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // The roof routes' decks (UndercityRoofDecks; kr0 2026-12-09: "easy to navigate and well-dressed"): every roofstep is a dressed deck, its pieces keep
    // off the landing pad, nothing solid is ever left undrawn, and the trim is not the Krew's colour. View only.
    public class HardlightUndercityRoofDecksTests
    {
        static District d; static List<UndercityRoofDecks.Deck> decks;
        [OneTimeSetUp] public void Load() { LookProfile.SetAll(true); d = new District(4, new List<HlEvent>(), ProfileId.Undercity); decks = UndercityRoofDecks.Of(d.Level); }
        [OneTimeTearDown] public void Drop() { d = null; decks = null; }

        [Test]
        public void EveryRoofstepOfTheMap_IsADeck_WithAPad()
        {
            int steps = 0; foreach (var m in Hardlight.Gen.Maps.AuthoredMap.LoadCached(d.Level.MapName).Landmarks) if (m.Kind == "roofstep") steps++;
            Assert.Greater(steps, 0); Assert.AreEqual(steps, decks.Count, "each roofstep is one kit lot's whole roof");
            foreach (var k in decks) Assert.IsTrue(UndercityRoofDecks.Pad(d.Grid, k, out _), $"route {k.Route} step {k.Step} has no clean pad");
        }

        [Test]
        public void RoutePieces_StandOnTheDeck_OffTheLandingPad_AtTheEdge()
        {
            int n = 0; var dressed = new HashSet<int>();
            foreach (int seed in new[] { 4, 7, 4242 })
                foreach (var p in UndercityPlan.Place(d, seed))
                {
                    var k = p.Band == UcBand.RoofClutter ? decks.Find(q => UndercityPlan.KitGroup + q.Lot == p.Group) : null; if (k == null) continue;
                    n++; dressed.Add(k.Lot); string at = $"seed {seed} {p.Shape} on route {k.Route} step {k.Step}";
                    TestContext.WriteLine($"{at}: {p.Pos} on {k.X},{k.Z} {k.W}x{k.D}");
                    Assert.AreEqual(k.Top, p.Base, 1e-3f, at + " stands on the deck");
                    Assert.IsTrue(UndercityRoofDecks.Pad(d.Grid, k, out var pad));
                    var f = new Rect(p.Pos.x - p.Size.x * 0.5f, p.Pos.z - p.Size.z * 0.5f, p.Size.x, p.Size.z);
                    Assert.IsFalse(f.Overlaps(new Rect(pad.x, pad.y, pad.width, pad.height)), at + " is on the pad");
                    bool atX = f.xMin <= k.X + 1.01f || f.xMax >= k.X + k.W - 1.01f, atZ = f.yMin <= k.Z + 1.01f || f.yMax >= k.Z + k.D - 1.01f;
                    Assert.IsTrue(atX && atZ, at + " hugs a corner");
                }
            Assert.Greater(dressed.Count, decks.Count / 2, "most route roofs carry a piece");
        }

        // The rule that matters: a prop that stops a mech is always seen. No cut triangle stands in a column with a solid cell over the deck.
        [Test]
        public void Loose_NeverCutsAPartWithASolidVoxelBehindIt()
        {
            int cutAll = 0;
            foreach (var it in UndercityKitView.Instances(d))
            {
                var k = it.Lot < 0 ? null : decks.Find(q => q.Lot == it.Lot); if (k == null) continue;
                foreach (var mesh in new[] { it.Near, it.Far })
                {
                    if (mesh == null) continue;
                    var data = UndercityHousingView.Data(mesh); var cut = UndercityRoofDecks.Loose(d.Grid, k, data.V, data.T, it.M); if (cut == null) continue;
                    for (int t = 0; t < cut.Length; t++)
                    {
                        if (!cut[t]) continue; cutAll++;
                        for (int j = 0; j < 3; j++)
                        {
                            var w = it.M.MultiplyPoint3x4(data.V[data.T[3 * t + j]]);
                            Assert.IsFalse(UndercityRoofDecks.SolidOver(d.Grid, k, Mathf.FloorToInt(w.x), Mathf.FloorToInt(w.z)), $"{it.Name} route {k.Route} step {k.Step}: a solid prop at {w} is cut from view");
                        }
                    }
                }
            }
            TestContext.WriteLine("loose triangles cut: " + cutAll);
        }

        [Test]
        public void Loose_CutsAFreePart_KeepsASolidOne_AndOneAtTheEdge()
        {
            var g = new VoxelGrid(20, 20, 20, 1f);
            for (int z = 2; z < 18; z++) for (int x = 2; x < 18; x++) g.Set(x, 5, z, 1);
            g.Set(12, 6, 12, 1);
            var k = new UndercityRoofDecks.Deck { X = 2, Z = 2, W = 16, D = 16, Y = 5 };
            Vector3[] Tri(float x, float z) => new[] { new Vector3(x, 6.1f, z), new Vector3(x + 0.5f, 6.1f, z), new Vector3(x, 7f, z + 0.5f) };
            var v = new List<Vector3>(); v.AddRange(Tri(6f, 6f)); v.AddRange(Tri(12.2f, 12.2f)); v.AddRange(Tri(2.2f, 8f));
            var cut = UndercityRoofDecks.Loose(g, k, v.ToArray(), new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8 }, Matrix4x4.identity);
            CollectionAssert.AreEqual(new[] { true, false, false }, cut);
        }

        [Test]
        public void TheTrim_IsNeverAKrewColour() => Assert.IsFalse(BoardPalette.IsKrewTone(UndercityRoofDecks.Trim));

        [Test]
        public void TheBuild_DressesEveryDeck()
        {
            var go = new GameObject("dressing");
            try { var dr = go.AddComponent<HlDressing>(); dr.Build(d, 4); Assert.AreEqual(decks.Count, dr.RoofDeckCount); }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
