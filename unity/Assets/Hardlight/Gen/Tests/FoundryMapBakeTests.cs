using System.Collections.Generic;
using NUnit.Framework;
using Hardlight.Gen.Maps;

namespace Hardlight.Gen.Tests
{
    // Slice M2 of design/plans/2026-11-23-foundry-authored-map.md: the Foundry is one authored map, Resources/Maps/foundry.json, baked from
    // FoundryGen.Generate(DistrictProfile.FoundrySeed). The committed file must be the bake byte for byte (a stale file shows here), and
    // AuthoredMap.Build of it must give the generator's level: grid, marks, mission, facts and the RaidLevel fields. One rule per test.
    // The nav golden and the District hook are in Tests/HardlightFoundryMapGoldenTests.cs (they need the sim).
    public class FoundryMapBakeTests
    {
        FoundryLevel F; RaidLevel M; MapSpec spec; string file;

        [OneTimeSetUp]
        public void Load()
        {
            file = AuthoredMap.FileSource("foundry");
            Assume.That(file, Is.Not.Null, "Resources/Maps/foundry.json is missing: run Hardlight > Maps > Bake the Foundry map");
            F = FoundryGen.Generate(DistrictProfile.FoundrySeed, 1, DistrictProfile.Foundry);
            spec = AuthoredMap.Parse(file);
            M = AuthoredMap.Build(spec, new FoundryKitShapes(), DistrictProfile.FoundrySeed);
        }

        [OneTimeTearDown]
        public void Drop() { F = null; M = null; spec = null; file = null; }

        [Test]
        public void TheCommittedFoundryMap_IsTheBakeByteForByte()
        {
            string baked = FoundryMapBake.Json(DistrictProfile.FoundrySeed);
            Assert.AreEqual(baked.Length, file.Replace("\r\n", "\n").Length, "length: re-bake with Hardlight > Maps > Bake the Foundry map (or a hand edit is not in the generator: then this test retires, M3)");
            Assert.IsTrue(baked == file.Replace("\r\n", "\n"), "foundry.json differs from FoundryMapBake.Json: re-bake it");
        }

        [Test]
        public void TheMap_IsTheFoundryAndUsesFoundryPiecesOnly()
        {
            Assert.AreEqual("foundry", spec.Map);
            var shapes = new FoundryKitShapes();
            foreach (var l in spec.Lots) Assert.IsTrue(shapes.TryGet(l.Shape, out _), l.Shape);
        }

        [Test]
        public void TheMap_BuildsTheGeneratorsGrid()
        {
            Assert.AreEqual((F.Level.Grid.W, F.Level.Grid.H, F.Level.Grid.D), (M.Grid.W, M.Grid.H, M.Grid.D), "size");
            Assert.AreEqual(F.Level.Grid.Hash(), M.Grid.Hash(), "grid hash");
        }

        [Test]
        public void TheMap_GivesTheGeneratorsMarksInOrder()
        {
            Assert.AreEqual(F.Level.Marks.Count, M.Marks.Count, "count");
            for (int i = 0; i < M.Marks.Count; i++)
            {
                Mark a = F.Level.Marks[i], b = M.Marks[i];
                Assert.AreEqual((a.Kind, a.X, a.Y, a.Z), (b.Kind, b.X, b.Y, b.Z), "mark " + i);
            }
        }

        [Test]
        public void TheMap_GivesTheGeneratorsMissionLayout()
        {
            Assert.AreEqual(Mission(F.Mission), Mission(M.Mission), "convoy, stops, ambush, Strike sites");
            Assert.AreEqual((F.Mission.ConvoyLen, F.Mission.ConvoyLenB), (M.Mission.ConvoyLen, M.Mission.ConvoyLenB), "lengths");
            for (int i = 0; i < F.Mission.Stops.Length; i++) Assert.AreEqual((F.Mission.Stops[i].Arc, F.Mission.Stops[i].ArcB), (M.Mission.Stops[i].Arc, M.Mission.Stops[i].ArcB), "stop " + i + " arcs");
            CollectionAssert.AreEqual(F.Mission.Marks, M.Mission.Marks, "mission marks");
        }

        [Test]
        public void TheMap_GivesTheGeneratorsLevelFields()
        {
            RaidLevel a = F.Level, b = M;
            Assert.AreEqual((a.Seed, a.VoxPerM, a.Profile), (b.Seed, b.VoxPerM, b.Profile));
            Assert.AreEqual(a.Route.Length, b.Route.Length, "route");
            for (int i = 0; i < a.Route.Length; i++) CollectionAssert.AreEqual(a.Route[i], b.Route[i], "route " + i);
            CollectionAssert.AreEqual(a.Extract, b.Extract); Assert.AreEqual(a.ExtractR, b.ExtractR);
            Assert.AreEqual((a.AvA, a.DeckX, a.DeckW, a.AvB, a.PodX), (b.AvA, b.DeckX, b.DeckW, b.AvB, b.PodX), "bands");
            CollectionAssert.AreEqual(a.Streets, b.Streets);
            Assert.AreEqual((a.InsertSt, a.PlazaSt, a.StairSt, a.RampX, a.RampZ), (b.InsertSt, b.PlazaSt, b.StairSt, b.RampX, b.RampZ));
            CollectionAssert.AreEqual(a.StairTop, b.StairTop); CollectionAssert.AreEqual(a.StairFoot, b.StairFoot);
        }

        [Test]
        public void TheMap_GivesTheGeneratorsBuildingFacts()
        {
            FoundryLevel a = F, b = M.Foundry;
            CollectionAssert.AreEqual(a.Halls, b.Halls, "halls"); Assert.AreEqual(a.Shed, b.Shed, "shed");
            CollectionAssert.AreEqual(a.Housing, b.Housing, "housing"); CollectionAssert.AreEqual(a.Fillers, b.Fillers, "fillers");
            CollectionAssert.AreEqual(a.RoofCover, b.RoofCover, "roof cover"); Assert.AreEqual(a.Bridge, b.Bridge, "bridge");
            CollectionAssert.AreEqual(a.Docks, b.Docks, "docks"); Assert.AreEqual(a.Trenches.Count, b.Trenches.Count, "trench runs");
            Assert.AreEqual(Layout(a), Layout(b), "layout marks, State rects, tunnel, terminal");
            Assert.AreEqual(a.ChimneyFall, b.ChimneyFall, "chimney fall");
        }

        [Test]
        public void TheMap_GivesTheConvoyLevelWithItsDockGatesAndDeck()
        {
            FoundryLevel a = F, b = M.Foundry;
            Assert.AreEqual(a.ConvoyBoxes.Count, b.ConvoyBoxes.Count, "boxes");
            for (int i = 0; i < a.ConvoyBoxes.Count; i++) CollectionAssert.AreEqual(a.ConvoyBoxes[i], b.ConvoyBoxes[i], "box " + i);
            CollectionAssert.AreEqual(a.Cover, b.Cover, "cover");
            Assert.IsNotNull(b.DockGates, "the bake writes the dock gates"); CollectionAssert.AreEqual(a.DockGates, b.DockGates);
            Assert.IsNotNull(b.DeckSpot, "the bake writes the crane deck"); CollectionAssert.AreEqual(a.DeckSpot, b.DeckSpot);
        }

        [Test]
        public void TheMap_GivesSliceEsPiecesTaggedSolidOrView()
        {
            List<IndustryPiece> a = F.Industry, b = M.Foundry.Industry;
            Assert.AreEqual(a.Count, b.Count, "pieces");
            for (int i = 0; i < a.Count; i++)
            {
                Assert.AreEqual((a[i].Kind, a[i].Group, a[i].Rect, a[i].Yaw, a[i].Solid, a[i].Skin, a[i].OnFence), (b[i].Kind, b[i].Group, b[i].Rect, b[i].Yaw, b[i].Solid, b[i].Skin, b[i].OnFence), "piece " + i);
                Assert.AreEqual(a[i].Boxes.Count, b[i].Boxes.Count, "piece " + i + " boxes");
                for (int k = 0; k < a[i].Boxes.Count; k++) CollectionAssert.AreEqual(a[i].Boxes[k], b[i].Boxes[k], "piece " + i + " box " + k);
                Assert.AreEqual(a[i].Holders.Count, b[i].Holders.Count, "piece " + i + " holders");
            }
            var tags = FoundryKitShapes.KitPieces(spec);
            Assert.AreEqual(a.Count + F.Works.Count, tags.Count, "slice E's pieces, then slice G's");
            for (int i = 0; i < a.Count; i++) Assert.AreEqual(a[i].Solid ? FoundryKitShapes.KitTag.Solid : FoundryKitShapes.KitTag.View, tags[i].Tag, "piece " + i + " tag");
        }

        // Slice G's war works come back from ext "kitPieces" as FoundryLevel.Works, each tagged solid, view or cut (the alcove), with its
        // kind, kit id, group, rect, turn, yard, boxes and holders; the cut comes before the frame that stands in it.
        [Test]
        public void TheMap_GivesSliceGsPiecesTaggedSolidViewOrCut()
        {
            List<WorksPiece> a = F.Works, b = M.Foundry.Works;
            Assert.Greater(a.Count, 0, "the bake's seed builds the works");
            Assert.AreEqual(a.Count, b.Count, "pieces");
            for (int i = 0; i < a.Count; i++)
            {
                Assert.AreEqual((a[i].Kind, a[i].Id, a[i].Group, a[i].Rect, a[i].Yaw, a[i].Tag, a[i].Yard, a[i].Placeholder), (b[i].Kind, b[i].Id, b[i].Group, b[i].Rect, b[i].Yaw, b[i].Tag, b[i].Yard, b[i].Placeholder), "piece " + i);
                Assert.AreEqual(a[i].Boxes.Count, b[i].Boxes.Count, "piece " + i + " boxes");
                for (int k = 0; k < a[i].Boxes.Count; k++) CollectionAssert.AreEqual(a[i].Boxes[k], b[i].Boxes[k], "piece " + i + " box " + k);
                Assert.AreEqual(a[i].Holders.Count, b[i].Holders.Count, "piece " + i + " holders");
            }
            var tags = FoundryKitShapes.KitPieces(spec); int e = F.Industry.Count;
            for (int i = 0; i < a.Count; i++)
                Assert.AreEqual(a[i].Cut ? FoundryKitShapes.KitTag.Cut : a[i].Solid ? FoundryKitShapes.KitTag.Solid : FoundryKitShapes.KitTag.View, tags[e + i].Tag, "works piece " + i + " tag");
            int cut = a.FindIndex(q => q.Cut), frame = a.FindIndex(q => q.Kind == WorksKind.AlcoveFrame);
            Assert.IsTrue(cut >= 0 && frame > cut, "the alcove's cut, then its frame");
        }

        [Test]
        public void TheRunSeed_MovesNothingInTheMap()
        {
            var other = AuthoredMap.Build(spec, new FoundryKitShapes(), 7);
            Assert.AreEqual(M.Grid.Hash(), other.Grid.Hash());
            Assert.AreEqual(Mission(M.Mission), Mission(other.Mission));
        }

        static string Mission(MissionLayout m) { var j = new MapJson(); FoundryMapMissions.Write(j, m, DistrictProfile.Foundry, DistrictProfile.Foundry.FilletR); return j.ToString(); }
        static string Layout(FoundryLevel f) { var j = new MapJson(); FoundryKitShapes.WriteLayoutExt(j, f); return j.ToString(); }
    }
}
