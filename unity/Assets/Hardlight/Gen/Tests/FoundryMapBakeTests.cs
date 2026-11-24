using System.Collections.Generic;
using NUnit.Framework;
using Hardlight.Gen.Maps;

namespace Hardlight.Gen.Tests
{
    // Slice M2 of design/plans/2026-11-23-foundry-authored-map.md baked Resources/Maps/foundry.json from FoundryGen.Generate(FoundrySeed);
    // slice M4 (design/plans/2026-11-23-foundry-m4-lane-edits.md, the Convoy lane) edits it by hand. Retired by M4: the file is hand-authored;
    // the bake is archived (the byte-for-byte bake test and the generator parity tests: grid, marks, mission, level fields, building facts,
    // Convoy level). Kept, on the file alone: the map is the Foundry's, its kit pieces keep their tags, the run seed moves nothing, and the
    // grid's own hash is pinned (re-record it only with a cause line). The rules the file keeps are FoundryMapLintTests. One rule per test.
    public class FoundryMapBakeTests
    {
        RaidLevel M; MapSpec spec;

        // The grid hash of AuthoredMap.Build(foundry.json). Cause lines, newest first:
        // 2026-11-24 kr0 "Move it near the route": the roof relay moves to a new 8 x 8 m Deck by the route's first leg (96,8,92); the catwalk relay's pad goes; was 12099671870508324903.
        // 2026-11-23 the city-planner's edit 5: a 2 m Ochre step at the plate gantry's north hop (262,12,359); was 3173950810595103783.
        // 2026-11-23 the city-planner's map edits: H1 narrowed to 28 m, the H2 lot at 8,252 to 22 m, a roof plank between them, a plank from the bay roof to the catwalk relay, a 12 m gate with a lintel in the smelter yard's north wall; was 15006618792196287047.
        // 2026-11-23 game-feel GF-6: an 8 x 8 m Deck landing pad by the furnace catwalk's Roof relay (x 206-214, z 36-44, y 8); was 8437849932365106503.
        // 2026-11-23 the furnace read (Foundry thread): two tenements lowered to open the works' sight lines (64,200 h22 to 19; 8,156 h25 to 19) and their roof pieces with them; was 14408648338874616855.
        // M4b: the Convoy thread's playtest asks: the 10 m pinch on the avenue (two toothed blocks), cover at m310, m436, m516 (was m490) and m766 with their niches, the furnace bay's flank catwalk and slag spout, H8's crane mast in the A1 pocket; was 4135874058978322051.
        // M4 fix round (coordinator's Unity check): three wall trenches by the lane walls grated shut (no open spans); was 17728065397935742257.
        // M4: the Convoy lane: 24 m walled streets, 16 m chokes, pockets, the bund wall, the toothed bay roof, the H1 to H6 props, the spur's buffer and the quay yard track (GDD-D194).
        // Casting hall, slice e (2026-11-24, protocol 106): the hall over the Convoy lane as voxels (shell, roof slab with two bays, W/E/N portals, ten columns, runway girders, DS8 with its ramp, DN8, DN16, the alcove opened); was 16539290046390421255.
        const ulong GridHash = 7013238361017917015UL;

        [OneTimeSetUp]
        public void Load()
        {
            var file = AuthoredMap.FileSource("foundry");
            Assume.That(file, Is.Not.Null, "Resources/Maps/foundry.json is missing (run from unity/)");
            spec = AuthoredMap.Parse(file);
            M = AuthoredMap.Build(spec, new FoundryKitShapes(), DistrictProfile.FoundrySeed);
        }

        [OneTimeTearDown]
        public void Drop() { M = null; spec = null; }

        [Test]
        public void TheMap_IsTheFoundryAndUsesFoundryPiecesOnly()
        {
            Assert.AreEqual("foundry", spec.Map);
            var shapes = new FoundryKitShapes();
            foreach (var l in spec.Lots) Assert.IsTrue(shapes.TryGet(l.Shape, out _), l.Shape);
        }

        [Test]
        public void TheMapsGridHash_IsPinned()
        {
            Assert.AreEqual(GridHash, M.Grid.Hash(), "foundry.json's grid moved: re-record GridHash with a cause line");
        }

        // Slice E's pieces come back as FoundryLevel.Industry, each tagged solid or view as its ext "kitPieces" record says, in file order.
        [Test]
        public void TheMap_GivesSliceEsPiecesTaggedSolidOrView()
        {
            List<IndustryPiece> b = M.Foundry.Industry; var tags = FoundryKitShapes.KitPieces(spec);
            Assert.Greater(b.Count, 0, "slice E's pieces");
            for (int i = 0; i < b.Count; i++)
            {
                Assert.AreEqual(b[i].Solid ? FoundryKitShapes.KitTag.Solid : FoundryKitShapes.KitTag.View, tags[i].Tag, "piece " + i + " tag");
                Assert.Greater(b[i].Boxes.Count, 0, "piece " + i + " boxes");
            }
        }

        // Slice G's war works come back from ext "kitPieces" as FoundryLevel.Works, each tagged solid, view or cut (the alcove), after slice
        // E's; the cut comes before the frame that stands in it.
        [Test]
        public void TheMap_GivesSliceGsPiecesTaggedSolidViewOrCut()
        {
            List<WorksPiece> a = M.Foundry.Works; var tags = FoundryKitShapes.KitPieces(spec); int e = M.Foundry.Industry.Count;
            Assert.Greater(a.Count, 0, "the works");
            Assert.AreEqual(e + a.Count, tags.Count, "slice E's pieces, then slice G's");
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
    }
}
