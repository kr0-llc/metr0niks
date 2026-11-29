using System;
using System.Collections.Generic;
using NUnit.Framework;
using Hardlight.Gen.Maps;

namespace Hardlight.Gen.Tests
{
    // Slice M1 of design/plans/2026-11-23-foundry-authored-map.md: the Foundry's kit provider and mission reader. FoundryGen.Generate(4242)
    // (slice E's industry off: its pieces return as kitPieces in M6), then a map file of its pieces written with the foundry ids, parsed by
    // AuthoredMap.Parse, each lot stamped through FoundryKitShapes: every id kind must give the generator's voxels in its box, the lots must
    // give back the FoundryLevel facts, and the ext blocks the MissionLayout. One rule per test.
    public class FoundryMapTests
    {
        const int Seed = 4242;
        DistrictProfile p; FoundryLevel F; VoxelGrid G, S; MapSpec spec; FoundryKitShapes shapes;

        // tower, stack, gallery, pipe: set pieces whose boxes border profile fixtures the M2 bake writes as blocks; only the cells they write are checked
        static readonly string[] Loose = { "tower", "stack", "gallery", "pipe" };

        [OneTimeSetUp]
        public void Bake()
        {
            p = DistrictProfile.Foundry; p.Industry = false; p.Works = false;   // slice G returns as kitPieces in M6 too
            F = FoundryGen.Generate(Seed, 1, p);
            G = F.Level.Grid;
            shapes = new FoundryKitShapes(p);
            spec = AuthoredMap.Parse(Spec(F, p));
            S = new VoxelGrid(G.W, G.H, G.D, 1);
            S.FillBox(0, 0, 0, S.W, 1, S.D, Ink.Street);
            foreach (var lot in spec.Lots)
            {
                Assert.IsTrue(shapes.TryGet(lot.Shape, out var s), "unresolved " + lot.Shape);
                FoundryKitShapes.Stamp(S, lot, s);
            }
        }

        [OneTimeTearDown]
        public void Drop() { F = null; G = null; S = null; spec = null; shapes = null; }

        static int Top(VoxelGrid g, int x, int z) { int y = g.H - 1; while (y > 0 && g.Get(x, y, z) == 0) y--; return y; }

        // The test's bake: every piece FoundryGen drew that M1 has an id for, in the generator's order, then the layout and mission ext.
        static string Spec(FoundryLevel f, DistrictProfile p)
        {
            var g = f.Level.Grid; var j = new MapJson();
            j.List("lots");
            void Lot(string shape, int x, int z, int y) { j.Item(); j.Str("shape", shape); j.Int("x", x); j.Int("z", z); j.Int("y", y); j.EndItem(); }
            foreach (var c in f.Pits) Lot(FoundryKitShapes.Pit(p.PitSize), c[0] - p.PitSize / 2, c[1] - p.PitSize / 2, -1);
            Lot(FoundryKitShapes.Gallery(p), p.Gallery.X0, p.Gallery.Z0, 0);
            foreach (int vx in p.VatX) Lot(FoundryKitShapes.Vat(p.VatSize, p.VatH), vx, p.VatZ, p.DeckY);
            Lot(FoundryKitShapes.Stack(p.Stack.W, p.Stack.D, p.ChimneyH, 12), p.Stack.X0, p.Stack.Z0, 0);
            foreach (int tx in p.TowerX)
                foreach (int tz in p.TowerZ)
                {
                    int r = 0; while (g.Get(tx - r - 1, 1, tz) != 0) r++;     // the skirt reaches r m west of the centre (FoundryGen.Dd)
                    Lot(FoundryKitShapes.Tower(r, Top(g, tx, tz), p.TowerWaistPct, p.TowerWaistIn), tx - r, tz - r, 0);
                }
            foreach (var pipe in p.Pipes) Lot(FoundryKitShapes.Pipe(pipe.W, pipe.D, p.PipeH), pipe.X0, pipe.Z0, 0);
            foreach (var q in f.Perches) Lot(FoundryKitShapes.Perch(false, p.PerchDeck, q[1], p.PerchDeckT, p.PerchLeg), q[0] - p.PerchDeck / 2, q[2] - p.PerchDeck / 2, 0);
            foreach (var q in f.BranchPerches) Lot(FoundryKitShapes.Perch(true, p.PerchDeck, q[1], p.PerchDeckT, p.PerchLeg), q[0] - p.PerchDeck / 2, q[2] - p.PerchDeck / 2, 0);
            foreach (var h in f.Halls) Lot(FoundryKitShapes.Hall(h.W, h.D, Top(g, h.X0, h.Z0 + p.ToothD)), h.X0, h.Z0, 0);
            if (f.Shed.W > 0) Lot(FoundryKitShapes.Shed(f.Shed.W, f.Shed.D, Top(g, f.Shed.X0, f.Shed.Z0)), f.Shed.X0, f.Shed.Z0, 0);
            int ci = 0;
            foreach (var b in f.ConvoyBoxes)
            {
                byte ink = g.Get(b[0], 1 + b[1], b[2]);
                if (b[6] == ConvoyLevel.CoverParts) Lot(FoundryKitShapes.CoverId(f.Cover[ci++], b[4], ink), b[0], b[2], b[1]);
                else Lot(FoundryKitShapes.ConvoyBoxId(b, ink), b[0], b[2], b[1]);
            }
            foreach (var b in f.Housing) Lot(FoundryKitShapes.HousingId(b), b.Rect.X0, b.Rect.Z0, 0);
            foreach (var fl in f.Fillers) Lot(FoundryKitShapes.FillerId(fl), fl.Rect.X0, fl.Rect.Z0, 0);
            if (f.Bridge.Built)
            {
                Lot(FoundryKitShapes.BridgeId(f.Bridge), f.Bridge.Rect.X0, f.Bridge.Rect.Z0, f.Bridge.Bottom);
                if (f.Bridge.Lip.W > 0) Lot(FoundryKitShapes.BridgeLipId(f.Bridge), f.Bridge.Lip.X0, f.Bridge.Lip.Z0, f.Bridge.Bottom);
            }
            foreach (var r in f.RoofCover) Lot(FoundryKitShapes.RoofId(r), r.Rect.X0, r.Rect.Z0, r.Y);
            foreach (var d in f.Docks) Lot(FoundryKitShapes.DockId(d), d.Rect.X0, d.Rect.Z0, 0);
            foreach (var t in f.Trenches) { if (t.AlongX) Lot(FoundryKitShapes.TrenchId(t), t.A0, t.Line - 1, -1); else Lot(FoundryKitShapes.TrenchId(t), t.Line - 1, t.A0, -1); }
            j.EndList();
            string lots = j.ToString();

            var e = new MapJson();
            FoundryKitShapes.WriteLayoutExt(e, f);
            FoundryMapMissions.Write(e, f.Mission, p, p.FilletR);
            return "{\"format\": 1, \"map\": \"foundry\", \"bounds\": {\"L\": " + p.L + ", \"D\": " + p.D + ", \"H\": " + p.H + "}, \"bands\": ["
                + p.BandX[0] + "," + p.BandX[1] + "," + p.BandX[2] + "," + p.BandX[3] + "], \"insert\": {\"x\": " + p.Insert[0] + ", \"z\": " + p.Insert[1] + "},\n"
                + lots + ",\n\"ext\": {" + e + "}}";
        }

        // ---- voxels: every id kind gives the generator's boxes

        [TestCase("hall"), TestCase("housing"), TestCase("filler"), TestCase("roof"), TestCase("trench"), TestCase("dock"),
         TestCase("convoybay"), TestCase("dockwall"), TestCase("cover"), TestCase("gallery"), TestCase("vat"), TestCase("stack"),
         TestCase("tower"), TestCase("pipe"), TestCase("perch"), TestCase("pit")]
        public void EveryPieceOfTheKind_StampsTheGeneratorsVoxels(string kind) => Check(kind, true);

        [TestCase("bridge"), TestCase("bridgelip"), TestCase("shed")]
        public void TheOptionalPiece_StampsTheGeneratorsVoxels(string kind) => Check(kind, false);

        void Check(string kind, bool always)
        {
            bool strict = Array.IndexOf(Loose, kind) < 0;
            int n = 0, bad = 0; var msgs = new List<string>();
            void Cmp(MapLot lot, int x, int y, int z)
            {
                byte want = G.Get(x, y, z), got = S.Get(x, y, z);
                if (want == got) return;
                if (bad++ < 5) msgs.Add($"{lot.Shape} at ({lot.X},{lot.Y},{lot.Z}): cell ({x},{y},{z}) generator {want}, map {got}");
            }
            foreach (var lot in spec.Lots)
            {
                var k = FoundryKitShapes.Parse(lot.Shape);
                if (k == null || k.Kind != kind) continue;
                n++;
                Assert.IsTrue(shapes.TryGet(lot.Shape, out var s));
                FoundryKitShapes.Footprint(s, lot.Rot, out int w, out int d);
                for (int lz = 0; lz < s.D; lz++)
                    for (int lx = 0; lx < s.W; lx++)
                    {
                        FoundryKitShapes.Turn(lot.Rot, s.W, s.D, lx, lz, out int ox, out int oz);
                        var col = s.Runs[lz * s.W + lx];
                        for (int i = 0; i + 2 < col.Length; i += 3)
                            for (int y = col[i]; y < col[i + 1]; y++) Cmp(lot, lot.X + ox, 1 + lot.Y + y, lot.Z + oz);
                    }
                if (!strict) continue;
                for (int y = Math.Max(0, 1 + lot.Y); y < 1 + lot.Y + s.H; y++)
                    for (int z = lot.Z; z < lot.Z + d; z++)
                        for (int x = lot.X; x < lot.X + w; x++) Cmp(lot, x, y, z);
            }
            if (n == 0)
            {
                if (always) Assert.Fail("seed " + Seed + " has no '" + kind + "' piece");
                Assert.Inconclusive("seed " + Seed + " built no '" + kind + "'");
            }
            Assert.AreEqual(0, bad, bad + " cells differ over " + n + " '" + kind + "' pieces:\n" + string.Join("\n", msgs));
        }

        // ---- the FoundryLevel facts, back from the lots

        [Test]
        public void TheLots_GiveBackTheBuildings()
        {
            var f = shapes.Facts(spec);
            CollectionAssert.AreEqual(F.Halls, f.Halls, "halls");
            Assert.AreEqual(F.Shed, f.Shed, "shed");
            CollectionAssert.AreEqual(F.Housing, f.Housing, "housing");
            CollectionAssert.AreEqual(F.Fillers, f.Fillers, "fillers");
            CollectionAssert.AreEqual(F.RoofCover, f.RoofCover, "roof cover");
            Assert.AreEqual(F.Bridge, f.Bridge, "bridge");
        }

        [Test]
        public void TheLots_GiveBackTheGroundPass()
        {
            var f = shapes.Facts(spec);
            CollectionAssert.AreEqual(F.Docks, f.Docks, "docks");
            Assert.AreEqual(F.Trenches.Count, f.Trenches.Count, "trench runs");
            for (int i = 0; i < F.Trenches.Count; i++)
            {
                GroundTrenchRun a = F.Trenches[i], b = f.Trenches[i];
                Assert.AreEqual((a.AlongX, a.Line, a.A0, a.A1, a.Hall, a.Face), (b.AlongX, b.Line, b.A0, b.A1, b.Hall, b.Face), "trench " + i);
                Same("trench " + i + " open", a.Open.ToArray(), b.Open.ToArray());
            }
        }

        [Test]
        public void TheLots_GiveBackTheConvoyLevel()
        {
            var f = shapes.Facts(spec);
            Same("convoy boxes", F.ConvoyBoxes.ToArray(), f.ConvoyBoxes.ToArray());
            CollectionAssert.AreEqual(F.Cover, f.Cover, "cover");
        }

        [Test]
        public void TheLotsAndExt_GiveBackTheLayoutMarksAndSpots()
        {
            var f = shapes.Facts(spec);
            Same("perches", F.Perches.ToArray(), f.Perches.ToArray());
            Same("branch perches", F.BranchPerches.ToArray(), f.BranchPerches.ToArray());
            Same("pits", F.Pits.ToArray(), f.Pits.ToArray());
            Assert.AreEqual(F.ChimneyFall, f.ChimneyFall, "chimney fall");
            CollectionAssert.AreEqual(F.Marks, f.Marks, "layout marks");
            CollectionAssert.AreEqual(F.StateRects, f.StateRects, "State rects");
            Assert.AreEqual(F.Tunnel, f.Tunnel, "tunnel");
            CollectionAssert.AreEqual(F.T, f.T, "terminal");
        }

        // ---- the MissionLayout, back from the ext blocks

        [Test]
        public void TheExt_GivesBackTheConvoy()
        {
            MissionLayout a = F.Mission, b = FoundryMapMissions.Read(spec);
            Same("route", a.ConvoyRoute, b.ConvoyRoute); Same("branch B", a.ConvoyBranchB, b.ConvoyBranchB);
            CollectionAssert.AreEqual(a.Fork, b.Fork); CollectionAssert.AreEqual(a.Rejoin, b.Rejoin);
            Assert.AreEqual((a.ConvoyLen, a.ConvoyLenB), (b.ConvoyLen, b.ConvoyLenB), "lengths");
            Assert.AreEqual(a.Stops.Length, b.Stops.Length, "stops");
            for (int i = 0; i < a.Stops.Length; i++)
            {
                Stop x = a.Stops[i], y = b.Stops[i]; string w = "stop " + i;
                Assert.AreEqual((x.Kind, x.Name, x.X, x.Z, x.Plaza, x.Arc, x.ArcB), (y.Kind, y.Name, y.X, y.Z, y.Plaza, y.Arc, y.ArcB), w);
                Same(w + " controls", x.Controls, y.Controls); CollectionAssert.AreEqual(x.ControlR, y.ControlR, w + " rings"); Same(w + " posts", x.Posts, y.Posts);
            }
            CollectionAssert.AreEqual(a.Barricade, b.Barricade); Assert.AreEqual(a.BarricadeArc, b.BarricadeArc);
            CollectionAssert.AreEqual(a.Train, b.Train); Same("valves", a.Valves, b.Valves); CollectionAssert.AreEqual(a.CraneHook, b.CraneHook);
            Same("lift pockets", a.LiftPockets, b.LiftPockets); Same("ambush", a.Ambush, b.Ambush);
            CollectionAssert.AreEqual(a.Depot, b.Depot); CollectionAssert.AreEqual(a.Dock, b.Dock); CollectionAssert.AreEqual(a.Pickup, b.Pickup);
            CollectionAssert.AreEqual(a.Reserve, b.Reserve, "reserve");
        }

        [Test]
        public void TheExt_GivesBackTheStrikeSites()
        {
            MissionLayout a = F.Mission, b = FoundryMapMissions.Read(spec);
            Assert.AreEqual((a.SitesWanted, a.Tries), (b.SitesWanted, b.Tries));
            Assert.AreEqual(a.Strike.Length, b.Strike.Length, "sites");
            for (int i = 0; i < a.Strike.Length; i++)
            {
                Site x = a.Strike[i], y = b.Strike[i]; string w = "site " + i;
                Assert.AreEqual((x.X, x.Z, x.W, x.D, x.SupportChunk, x.Anchored), (y.X, y.Z, y.W, y.D, y.SupportChunk, y.Anchored), w);
                CollectionAssert.AreEqual(x.Support, y.Support, w + " support"); Same(w + " posts", x.Posts, y.Posts);
                CollectionAssert.AreEqual(x.Perch, y.Perch, w + " perch"); CollectionAssert.AreEqual(x.Entry, y.Entry, w + " entry"); CollectionAssert.AreEqual(x.AltEntry, y.AltEntry, w + " roof entry");
            }
        }

        [Test]
        public void TheExt_GivesBackTheMissionMarksInOrder()
        {
            var b = FoundryMapMissions.Read(spec);
            CollectionAssert.AreEqual(F.Mission.Marks, b.Marks);
        }

        [Test]
        public void TheConvoyExt_GivesBackTheDockGatesAndDeck()
        {
            // ext "convoy" may carry dockGates and deckSpot; the test's bake leaves them out, so Facts gives none and the M2 bake must write them
            var f = shapes.Facts(spec);
            Assert.IsNull(f.DockGates); Assert.IsNull(f.DeckSpot);
            var t = AuthoredMap.Parse("{\"format\": 1, \"map\": \"foundry\", \"bounds\": {\"L\": 10, \"D\": 10, \"H\": 10}, \"bands\": [1,2,3,4], \"insert\": {\"x\": 1, \"z\": 1}, "
                + "\"ext\": {\"convoy\": [{\"dockGates\": [1,2,3,4,5,6,7,8], \"deckSpot\": [9,11,9]}]}}");
            var g = shapes.Facts(t);
            CollectionAssert.AreEqual(new[] { new Rect2(1, 2, 3, 4), new Rect2(5, 6, 7, 8) }, g.DockGates);
            CollectionAssert.AreEqual(new[] { 9, 11, 9 }, g.DeckSpot);
        }

        // ---- a hand-written map: rotation, cuts, hazards, doors, kit pieces, vaults and relays

        const string Hand = "{\"format\": 1, \"map\": \"foundry\", \"bounds\": {\"L\": 40, \"D\": 30, \"H\": 20}, \"bands\": [10,20,30,35], \"insert\": {\"x\": 2, \"z\": 2},"
            + "\"lots\": [{\"shape\": \"foundry/block/rust-w4-d2-h3\", \"x\": 10, \"z\": 10, \"rot\": 1},"
            + "          {\"shape\": \"foundry/trench/x-l6-c1-e3-b0-f0\", \"x\": 20, \"z\": 5, \"y\": -1}],"
            + "\"vaults\": [{\"x\": 5, \"y\": 0, \"z\": 5, \"dir\": 0, \"band\": 2, \"cams\": [{\"x\": 5, \"y\": 9, \"z\": 20}, {\"x\": 20, \"y\": 9, \"z\": 5}]}],"
            + "\"relays\": [{\"x\": 30, \"z\": 20, \"alert\": 2}],"
            + "\"ext\": {\"hazards\": [{\"id\": \"H3\", \"kind\": \"drop\", \"stop\": 4, \"trigger\": [160,0,116], \"armour\": 300, \"rects\": [140,104,188,128], \"door\": \"d1\", \"blocks\": [140,0,104,48,3,8]}],"
            + "        \"doors\": [{\"id\": \"d1\", \"pos\": [250,0,130], \"facing\": 3, \"mouth\": [246,124,254,128], \"hatchY\": 0, \"routeM\": 410}],"
            + "        \"kitPieces\": [{\"shape\": \"e/crane/gantry_a\", \"x\": 1, \"z\": 2, \"y\": 0, \"rot\": 2, \"tag\": \"view\"}]}}";

        VoxelGrid StampHand(out MapSpec h)
        {
            h = AuthoredMap.Parse(Hand);
            var g = new VoxelGrid(h.L, h.H + 1, h.D, 1);
            g.FillBox(0, 0, 0, g.W, 1, g.D, Ink.Street);
            foreach (var lot in h.Lots) { Assert.IsTrue(shapes.TryGet(lot.Shape, out var s), lot.Shape); FoundryKitShapes.Stamp(g, lot, s); }
            return g;
        }

        [Test]
        public void ARotatedLot_TakesTheTurnedFootprint()
        {
            var g = StampHand(out _);   // a 4 x 2 block at rot 1 stands 2 along x, 4 along z
            for (int z = 8; z < 16; z++)
                for (int x = 8; x < 14; x++)
                {
                    bool inside = x >= 10 && x < 12 && z >= 10 && z < 14;
                    Assert.AreEqual(inside ? Ink.Rust : (byte)0, g.Get(x, 1, z), $"({x},{z})");
                }
            FoundryKitShapes.Turn(1, 4, 2, 0, 0, out int ox, out int oz); Assert.AreEqual((0, 3), (ox, oz), "rot 1: local +x runs to world -z");
            FoundryKitShapes.Turn(2, 4, 2, 0, 0, out ox, out oz); Assert.AreEqual((3, 1), (ox, oz), "rot 2");
            FoundryKitShapes.Turn(3, 4, 2, 0, 0, out ox, out oz); Assert.AreEqual((1, 0), (ox, oz), "rot 3: local +x runs to world +z");
        }

        [Test]
        public void ATrenchLot_CutsOnlyItsOpenSpans()
        {
            var g = StampHand(out _);
            for (int x = 20; x < 26; x++)
                for (int z = 5; z < 7; z++)
                    Assert.AreEqual(x >= 21 && x < 23 ? (byte)0 : Ink.Street, g.Get(x, 0, z), $"floor ({x},{z})");
        }

        [Test]
        public void HazardsAndDoors_ReadAsData()
        {
            var h = AuthoredMap.Parse(Hand);
            var hz = FoundryMapMissions.Hazards(h); var dr = FoundryMapMissions.Doors(h);
            Assert.AreEqual(1, hz.Count); Assert.AreEqual(1, dr.Count);
            Assert.AreEqual(("H3", "drop", 4, 300, "d1", "convoy"), (hz[0].Id, hz[0].Kind, hz[0].Stop, hz[0].Armour, hz[0].Door, hz[0].Missions));
            CollectionAssert.AreEqual(new[] { 160, 0, 116 }, hz[0].Trigger); CollectionAssert.AreEqual(new[] { 140, 104, 188, 128 }, hz[0].Rects);
            CollectionAssert.AreEqual(new[] { 140, 0, 104, 48, 3, 8 }, hz[0].Blocks); Assert.IsNull(hz[0].Disc);
            Assert.AreEqual(("d1", 3, 0, 410), (dr[0].Id, dr[0].Facing, dr[0].HatchY, dr[0].RouteM));
            CollectionAssert.AreEqual(new[] { 246, 124, 254, 128 }, dr[0].Mouth);
        }

        // Slice M4 (coordinator ruling 2026-11-23): a hazard's optional seconds (a pour's life; 0 the sim's own) and clears (boxes x, y, z, w,
        // h, d a drop clears when it falls: H3's standing stack). Absent: 0 and null.
        [Test]
        public void AHazardsSecondsAndClears_ReadAsData_AbsentIsNone()
        {
            var none = FoundryMapMissions.Hazards(AuthoredMap.Parse(Hand))[0];
            Assert.AreEqual(0, none.Seconds); Assert.IsNull(none.Clears);
            var h = FoundryMapMissions.Hazards(AuthoredMap.Parse(Hand.Replace("\"blocks\": [140,0,104,48,3,8]", "\"blocks\": [140,0,104,48,3,8], \"seconds\": 12, \"clears\": [164,0,130,8,40,8]")))[0];
            Assert.AreEqual(12, h.Seconds);
            CollectionAssert.AreEqual(new[] { 164, 0, 130, 8, 40, 8 }, h.Clears);
        }

        [Test]
        public void AHazardsClearsNotInSixes_IsRefused()
        {
            var h = AuthoredMap.Parse(Hand.Replace("\"blocks\": [140,0,104,48,3,8]", "\"blocks\": [140,0,104,48,3,8], \"clears\": [164,0,130,8,40]"));
            Assert.Throws<FormatException>(() => FoundryMapMissions.Hazards(h));
        }

        // Slice M4b: kind "sweep", a crane arm swung round a pivot: pivot (x, y, z), arm, from and to (degrees, 0 along +x, counter-clockwise),
        // height; the other kinds carry no pivot.
        const string Sweep = "\"blocks\": [140,0,104,48,3,8]}, {\"id\": \"H8\", \"kind\": \"sweep\", \"stop\": 5, \"trigger\": [270,11,326], \"pivot\": [268,0,340], \"arm\": 16, \"from\": 200, \"to\": 340, \"height\": 6, \"missions\": \"convoy\"";

        [Test]
        public void ASweep_ReadsItsPivotArmArcAndHeight()
        {
            var h = FoundryMapMissions.Hazards(AuthoredMap.Parse(Hand.Replace("\"blocks\": [140,0,104,48,3,8]", Sweep)))[1];
            Assert.AreEqual(("H8", "sweep", 5, 16, 200, 340, 6), (h.Id, h.Kind, h.Stop, h.Arm, h.From, h.To, h.Height));
            CollectionAssert.AreEqual(new[] { 268, 0, 340 }, h.Pivot); CollectionAssert.AreEqual(new[] { 270, 11, 326 }, h.Trigger);
            Assert.AreEqual((4, 4), (h.Seconds, h.Width), "a sweep's defaults: 4 s, a 4 m band");
            Assert.AreEqual(new Rect2(250, 322, 287, 359), FoundryMapMissions.SweepBox(h), "the circle grown by half the band");
            var w = FoundryMapMissions.Hazards(AuthoredMap.Parse(Hand.Replace("\"blocks\": [140,0,104,48,3,8]", Sweep.Replace("\"height\": 6", "\"height\": 6, \"seconds\": 3, \"width\": 6"))))[1];
            Assert.AreEqual((3, 6), (w.Seconds, w.Width));
        }

        [TestCase("\"from\": 200, \"to\": 340", "\"from\": 340, \"to\": 200")]
        [TestCase("\"arm\": 16", "\"arm\": 0")]
        [TestCase("\"pivot\": [268,0,340]", "\"pivot\": [268,340]")]
        [TestCase("\"height\": 6", "\"height\": 6, \"seconds\": 0")]
        [TestCase("\"height\": 6", "\"height\": 6, \"width\": 0")]
        public void ASweepWithABadField_IsRefused(string from, string to)
        {
            var h = AuthoredMap.Parse(Hand.Replace("\"blocks\": [140,0,104,48,3,8]", Sweep.Replace(from, to)));
            Assert.Throws<FormatException>(() => FoundryMapMissions.Hazards(h));
        }

        [Test]
        public void AWidthOnAPour_IsRefused()
        {
            var h = AuthoredMap.Parse(Hand.Replace("\"blocks\": [140,0,104,48,3,8]", "\"blocks\": [140,0,104,48,3,8], \"width\": 4"));
            Assert.Throws<FormatException>(() => FoundryMapMissions.Hazards(h));
        }

        // GDD-D206 slice A: kinds "burst" (a disc x, z, r 1 to 20 m) and "live" (its rects), any missions list.
        const string Burst = "\"blocks\": [140,0,104,48,3,8]}, {\"id\": \"H9\", \"kind\": \"burst\", \"trigger\": [118,1,112], \"disc\": [124,104,10], \"missions\": \"uplink\"";
        const string Live = "\"blocks\": [140,0,104,48,3,8]}, {\"id\": \"U3\", \"kind\": \"live\", \"trigger\": [323,4,488], \"rects\": [324,476,350,498], \"seconds\": 5, \"missions\": \"uplink,sabotage\"";

        [Test]
        public void ABurst_ReadsItsDiscAndMissions()
        {
            var h = FoundryMapMissions.Hazards(AuthoredMap.Parse(Hand.Replace("\"blocks\": [140,0,104,48,3,8]", Burst)))[1];
            Assert.AreEqual(("H9", "burst", "uplink", -1), (h.Id, h.Kind, h.Missions, h.Stop));
            CollectionAssert.AreEqual(new[] { 124, 104, 10 }, h.Disc); Assert.AreEqual(0, h.Rects.Length);
        }

        [Test]
        public void ALiveFloor_ReadsItsRectsAndSeconds()
        {
            var h = FoundryMapMissions.Hazards(AuthoredMap.Parse(Hand.Replace("\"blocks\": [140,0,104,48,3,8]", Live)))[1];
            Assert.AreEqual(("U3", "live", "uplink,sabotage", 5), (h.Id, h.Kind, h.Missions, h.Seconds));
            CollectionAssert.AreEqual(new[] { 324, 476, 350, 498 }, h.Rects);
        }

        [TestCase("\"disc\": [124,104,10], ", "")]
        [TestCase("\"disc\": [124,104,10]", "\"disc\": [124,104,0]")]
        [TestCase("\"disc\": [124,104,10]", "\"disc\": [124,104,21]")]
        public void ABurstWithoutAGoodDisc_IsRefused(string from, string to)
        {
            var h = AuthoredMap.Parse(Hand.Replace("\"blocks\": [140,0,104,48,3,8]", Burst.Replace(from, to)));
            Assert.Throws<FormatException>(() => FoundryMapMissions.Hazards(h));
        }

        [Test]
        public void ALiveFloorWithoutRects_IsRefused()
        {
            var h = AuthoredMap.Parse(Hand.Replace("\"blocks\": [140,0,104,48,3,8]", Live.Replace("\"rects\": [324,476,350,498], ", "")));
            Assert.Throws<FormatException>(() => FoundryMapMissions.Hazards(h));
        }

        [Test]
        public void BurstAndLive_RoundTripThroughWriteHazards()
        {
            var a = FoundryMapMissions.Hazards(AuthoredMap.Parse(Hand.Replace("\"blocks\": [140,0,104,48,3,8]", Burst + "}, {" + Live.Substring(Live.IndexOf("\"id\"")))));
            Assert.AreEqual(3, a.Count);
            var j = new MapJson(); FoundryMapMissions.WriteHazards(j, a);
            var b = FoundryMapMissions.Hazards(AuthoredMap.Parse("{\"format\": 1, \"map\": \"foundry\", \"bounds\": {\"L\": 600, \"D\": 480, \"H\": 96}, \"bands\": [1,2,3,4], \"insert\": {\"x\": 1, \"z\": 1}, \"ext\": {" + j + "}}"));
            for (int i = 1; i < 3; i++)
            {
                Assert.AreEqual((a[i].Id, a[i].Kind, a[i].Missions, a[i].Seconds, a[i].Stop), (b[i].Id, b[i].Kind, b[i].Missions, b[i].Seconds, b[i].Stop), a[i].Id);
                CollectionAssert.AreEqual(a[i].Disc, b[i].Disc, a[i].Id); CollectionAssert.AreEqual(a[i].Rects, b[i].Rects, a[i].Id); CollectionAssert.AreEqual(a[i].Trigger, b[i].Trigger, a[i].Id);
            }
        }

        // Every hazard record of foundry.json, written by WriteHazards and read back, is the same record field for field.
        [Test]
        public void TheFilesHazards_RoundTripThroughWriteHazards()
        {
            var file = AuthoredMap.FileSource("foundry"); Assume.That(file, Is.Not.Null, "run from unity/");
            var a = FoundryMapMissions.Hazards(AuthoredMap.Parse(file));
            var j = new MapJson(); FoundryMapMissions.WriteHazards(j, a);
            var b = FoundryMapMissions.Hazards(AuthoredMap.Parse("{\"format\": 1, \"map\": \"foundry\", \"bounds\": {\"L\": 600, \"D\": 480, \"H\": 96}, \"bands\": [1,2,3,4], \"insert\": {\"x\": 1, \"z\": 1}, \"ext\": {" + j + "}}"));
            Assert.AreEqual(a.Count, b.Count);
            Assert.IsTrue(a.Exists(h => h.Kind == "sweep"), "the file's sweep");
            for (int i = 0; i < a.Count; i++)
            {
                Assert.AreEqual((a[i].Id, a[i].Kind, a[i].Stop, a[i].Armour, a[i].Door, a[i].Missions, a[i].Seconds), (b[i].Id, b[i].Kind, b[i].Stop, b[i].Armour, b[i].Door, b[i].Missions, b[i].Seconds), a[i].Id);
                Assert.AreEqual((a[i].Arm, a[i].From, a[i].To, a[i].Height, a[i].Width), (b[i].Arm, b[i].From, b[i].To, b[i].Height, b[i].Width), a[i].Id);
                foreach (var (x, y) in new[] { (a[i].Trigger, b[i].Trigger), (a[i].Rects, b[i].Rects), (a[i].Disc, b[i].Disc), (a[i].Blocks, b[i].Blocks), (a[i].Clears, b[i].Clears), (a[i].Pivot, b[i].Pivot) })
                    CollectionAssert.AreEqual(x, y, a[i].Id);
            }
        }

        [Test]
        public void AHazardOfAnUnknownKind_IsRefused()
        {
            var h = AuthoredMap.Parse(Hand.Replace("\"kind\": \"drop\"", "\"kind\": \"boom\""));
            Assert.Throws<FormatException>(() => FoundryMapMissions.Hazards(h));
        }

        [Test]
        public void KitPieces_KeepTheirSolidOrViewTag()
        {
            var k = FoundryKitShapes.KitPieces(AuthoredMap.Parse(Hand));
            Assert.AreEqual(1, k.Count);
            Assert.AreEqual(("e/crane/gantry_a", 1, 2, 0, 2, FoundryKitShapes.KitTag.View), (k[0].Lot.Shape, k[0].Lot.X, k[0].Lot.Z, k[0].Lot.Y, k[0].Lot.Rot, k[0].Tag));
        }

        [Test]
        public void VaultsAndRelays_BecomeMarksWithTheirHolds()
        {
            var marks = new List<Mark>();
            FoundryMapMissions.SpotMarks(AuthoredMap.Parse(Hand), marks);
            Assert.AreEqual(4, marks.Count);
            Assert.AreEqual((MarkKind.Vault, 5, 0, 5, 2), (marks[0].Kind, marks[0].X, marks[0].Y, marks[0].Z, marks[0].Holds[0]));
            Assert.AreEqual((MarkKind.Camera, 0), (marks[1].Kind, marks[1].Holds[0])); Assert.AreEqual((MarkKind.Camera, 0), (marks[2].Kind, marks[2].Holds[0]));
            Assert.AreEqual(MarkKind.Relay, marks[3].Kind);
            Assert.IsTrue(RelaySites.InTier(marks[3], 2) && RelaySites.InTier(marks[3], 3) && !RelaySites.InTier(marks[3], 1), "alert 2 and up");
            Assert.AreEqual(RelayKind.Street, RelaySites.KindOf(marks[3]));
            Assert.IsFalse(RelaySites.HasJet(marks[3], out _, out _, out _));
        }

        // ---- ids

        [Test]
        public void AnId_GivesTheSameShapeAndHashEveryTime()
        {
            string key = FoundryKitShapes.Hall(44, 56, 26);
            Assert.IsTrue(shapes.TryGet(key, out var a)); Assert.IsTrue(new FoundryKitShapes(DistrictProfile.Foundry).TryGet(key, out var b));
            Assert.AreEqual(a.Hash, b.Hash); Assert.AreEqual(FoundryKitShapes.RunsHash(a), a.Hash);
            Assert.AreEqual((44, 56, 26 + p.ToothH), (a.W, a.D, a.H));
        }

        [Test]
        public void AnotherKitsIdOrAnUnknownKind_DoesNotResolve()
        {
            Assert.IsFalse(shapes.TryGet("uc/pack_08/Retro_Night_Neon_Block_B", out _));
            Assert.IsFalse(shapes.TryGet("foundry/zeppelin/w4-d4-h4", out _));
        }

        [Test]
        public void AMalformedFoundryId_IsRefusedByName()
        {
            Assert.Throws<FormatException>(() => shapes.TryGet("foundry/hall/w44-d5x6-h20", out _));
            Assert.Throws<FormatException>(() => shapes.TryGet("foundry/hall/w44-h20", out _));            // d missing
            Assert.Throws<FormatException>(() => shapes.TryGet("foundry/block/plaid-w2-d2-h2", out _));    // unknown ink
        }

        // ---- helpers

        static void Same(string what, int[][] a, int[][] b)
        {
            Assert.AreEqual(a == null, b == null, what + ": null");
            if (a == null) return;
            Assert.AreEqual(a.Length, b.Length, what + ": count");
            for (int i = 0; i < a.Length; i++) CollectionAssert.AreEqual(a[i], b[i], what + " [" + i + "]");
        }
    }
}
