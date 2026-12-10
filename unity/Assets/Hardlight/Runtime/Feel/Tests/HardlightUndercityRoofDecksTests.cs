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
            Assert.GreaterOrEqual(dressed.Count, decks.Count - 1, "the route roofs carry a piece");
        }

        // A district whose kit props over the decks are emptied (the map's own crates stay), as the map's "clear" boxes leave it.
        static District Emptied()
        {
            var e = new District(4, new List<HlEvent>(), ProfileId.Undercity);
            foreach (var k in UndercityRoofDecks.Of(e.Level))
                for (int z = k.Z; z < k.Z + k.D; z++) for (int x = k.X; x < k.X + k.W; x++)
                    if (UndercityRoofDecks.KitSolidOver(e.Grid, k, x, z)) for (int y = k.Y + 1; y <= k.Y + UndercityRoofDecks.PadAir; y++) e.Grid.Cells[e.Grid.Index(x, y, z)] = 0;
            return e;
        }

        // The near triangles one deck's building draws, by the height share: over the deck's inside, and how much area lies under its plane.
        static void Drawn(District e, UndercityRoofDecks.Deck k, out List<Vector3> over, out float under)
        {
            over = new List<Vector3>(); under = 0f; var list = new List<UndercityKitView.Bucket>();
            foreach (var it in UndercityKitView.Instances(e)) if (it.Lot == k.Lot) UndercityKitView.Buckets(e, it, list);
            foreach (var b in list)
                for (int t = 0; t < b.T.Count; t += 3)
                {
                    Vector3 p = b.V[b.T[t]], q = b.V[b.T[t + 1]], r = b.V[b.T[t + 2]]; var c = (p + q + r) / 3f;
                    if (Mathf.Min(p.y, Mathf.Min(q.y, r.y)) < k.Top - 1f) under += Vector3.Cross(q - p, r - p).magnitude * 0.5f;
                    if (c.y > k.Top + 0.1f && c.x > k.X + 2f && c.x < k.X + k.W - 2f && c.z > k.Z + 2f && c.z < k.Z + k.D - 2f) over.Add(c);
                }
        }

        // The two rules that matter. A prop that stops a mech is always seen (solid stays drawn), and once the map empties the decks nothing is drawn
        // that a mech walks through, while the walls under the deck stay whole.
        [Test]
        public void SolidProps_StayDrawn_AndEmptiedDecks_AreBare_WithTheirWallsWhole()
        {
            var e = Emptied(); var bad = new List<string>();
            foreach (var k in decks)
            {
                string at = $"route {k.Route} step {k.Step}";
                foreach (var it in UndercityKitView.Instances(d))
                {
                    if (it.Lot != k.Lot) continue;
                    var data = UndercityHousingView.Data(it.Near); var cut = UndercityRoofDecks.Loose(d.Grid, k, data.V, data.T, it.M); if (cut == null) continue;
                    for (int t = 0; t < cut.Length; t++)
                        for (int j = 0; j < 3 && cut[t]; j++)
                        {
                            var w = it.M.MultiplyPoint3x4(data.V[data.T[3 * t + j]]);
                            if (w.y > k.Top && UndercityRoofDecks.KitSolidOver(d.Grid, k, Mathf.FloorToInt(w.x), Mathf.FloorToInt(w.z))) { bad.Add(at + ": a solid prop is cut from view at " + w); break; }
                        }
                }
                Drawn(e, k, out var over, out float after);
                if (over.Count > 0) bad.Add($"{at}: {over.Count} triangles still stand over the emptied deck, first {over[0]}");
                UndercityRoofDecks.On = false; float whole; try { Drawn(e, k, out _, out whole); } finally { UndercityRoofDecks.On = true; }
                // a clipped triangle loses only what is over the plane, at most PadAir of its height
                TestContext.WriteLine($"{at}: wall area {whole:F0} to {after:F0} m2");
                if (after < whole * 0.8f) bad.Add($"{at}: the walls under the deck lost {whole - after:F0} of {whole:F0} m2");
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        [Test]
        public void ClipBelow_KeepsTheShareUnderThePlane()
        {
            var f = new List<Vector3>();
            UndercityRoofDecks.ClipBelow(new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(0, 2, 0), 1f, f); Assert.AreEqual(4, f.Count, "a wall poking over keeps a quad");
            foreach (var w in f) { Assert.LessOrEqual(2f * w.z, 1f + 1e-4f); Assert.AreEqual(1f, w.x + w.y + w.z, 1e-4f); }
            UndercityRoofDecks.ClipBelow(new Vector3(0, 2, 0), new Vector3(1, 2, 0), new Vector3(0, 3, 0), 1f, f); Assert.AreEqual(0, f.Count, "all over the deck: gone");
            UndercityRoofDecks.ClipBelow(new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(0, 1, 0), 1f, f); Assert.AreEqual(3, f.Count, "all under: whole");
        }

        [Test]
        public void Loose_CutsAFreePart_KeepsASolidOne_AndOneAtTheEdge()
        {
            var g = new VoxelGrid(20, 20, 20, 1f);
            for (int z = 2; z < 18; z++) for (int x = 2; x < 18; x++) g.Set(x, 5, z, 1);
            g.Set(12, 6, 12, 1);
            var k = new UndercityRoofDecks.Deck { X = 2, Z = 2, W = 16, D = 16, Y = 5 };
            Vector3[] Tri(float x, float z) => new[] { new Vector3(x, 6.1f, z), new Vector3(x + 0.2f, 6.1f, z), new Vector3(x, 7f, z + 0.2f) };
            var v = new List<Vector3>(); v.AddRange(Tri(6f, 6f)); v.AddRange(Tri(12.2f, 12.2f)); v.AddRange(Tri(2.2f, 8f));
            var cut = UndercityRoofDecks.Loose(g, k, v.ToArray(), new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8 }, Matrix4x4.identity);
            CollectionAssert.AreEqual(new[] { true, false, false }, cut);
        }

        // Destruction: no panel or trim over a dead plate cell, the rest of the deck still drawn.
        [Test]
        public void ADeadPlateCell_CarriesNoDeck_TheRestDoes()
        {
            var k = decks[0]; var lit = new List<Vector3>(); var neon = new List<Vector3>();
            bool Alive(int x, int z) => x >= k.X + 5;
            UndercityRoofDecks.Corners(k, d.Grid, Alive, lit, neon);
            Assert.Greater(lit.Count, 0); Assert.Greater(neon.Count, 0);
            foreach (var q in lit) Assert.GreaterOrEqual(q.x, k.X + 5 - UndercityRoofDecks.SeamW);
            foreach (var q in neon) Assert.GreaterOrEqual(q.x, k.X + 5 - 1e-3f);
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
