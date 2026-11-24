using System;
using NUnit.Framework;
using Hardlight.Gen.Maps;

namespace Hardlight.Gen.Tests
{
    // Foundry interiors slice e0 (design/plans/2026-11-24-foundry-megafactory.md, TDD-D55): ext.interiors parses into an InteriorSet, the queries
    // answer from it, and the record changes no hash. Engine-free (sim tier). The fixture is inline: foundry.json carries no interior yet. One rule per test.
    public class InteriorTests
    {
        const string Head = "{\"format\": 1, \"map\": \"foundry\", \"bounds\": {\"L\": 200, \"D\": 120, \"H\": 96}, \"bands\": [1,2,3,4], \"insert\": {\"x\": 1, \"z\": 1}, \"ext\": {";

        // hall A: x 20..100, z 10..70, floor 0, ceiling 40, roof 44; one open bay x 40..60 z 30..50; one portal on the west wall.
        // hall B: x 120..160, z 10..40, ceiling 30, roof 32, no bays, no portals.
        const string Two = "\"interiors\": ["
            + "{\"id\": \"casting\", \"rect\": [20,10,100,70], \"floorY\": 0, \"ceilY\": 40, \"roofY\": 44, \"bays\": [40,30,60,50], \"portals\": [18,28,22,40,0,12]},"
            + "{\"id\": \"pump\", \"rect\": [120,10,160,40], \"floorY\": 0, \"ceilY\": 30, \"roofY\": 32}]";

        static MapSpec Spec(string ext) => AuthoredMap.Parse(Head + ext + "}}");
        static InteriorSet Set(string ext) => MapInteriors.Read(Spec(ext));

        [Test] public void AMapWithoutTheList_HasNoInteriors()
        {
            var s = MapInteriors.Read(AuthoredMap.Parse("{\"format\": 1, \"map\": \"foundry\", \"bounds\": {\"L\": 10, \"D\": 10, \"H\": 10}, \"bands\": [1,2,3,4], \"insert\": {\"x\": 1, \"z\": 1}}"));
            Assert.AreSame(InteriorSet.Empty, s); Assert.IsFalse(s.Any); Assert.AreEqual(0, s.Count);
            Assert.AreEqual(-1, s.InteriorAt(5, 5)); Assert.IsFalse(s.UnderRoof(5, 1, 5)); Assert.IsFalse(s.InOpenBay(5, 5));
            Assert.AreEqual(InteriorSet.NoCeiling, s.CeilingAt(5, 5));
            Assert.AreSame(InteriorSet.Empty, MapInteriors.Read(null));
            Assert.AreSame(InteriorSet.Empty, Set("\"interiors\": []"));
        }

        [Test] public void TheRecord_ParsesEveryField_InFileOrder()
        {
            var s = Set(Two);
            Assert.AreEqual(2, s.Count);
            var a = s.Items[0];
            Assert.AreEqual("casting", a.Id); Assert.AreEqual(new IRect(20, 10, 100, 70), a.Rect);
            Assert.AreEqual(0, a.FloorY); Assert.AreEqual(40, a.CeilY); Assert.AreEqual(44, a.RoofY);
            Assert.AreEqual(1, a.Bays.Count); Assert.AreEqual(new IRect(40, 30, 60, 50), a.Bays[0]);
            Assert.AreEqual(1, a.Portals.Count); Assert.AreEqual(new IRect(18, 28, 22, 40), a.Portals[0].Rect);
            Assert.AreEqual(0, a.Portals[0].FloorY); Assert.AreEqual(12, a.Portals[0].H);
            var b = s.Items[1];
            Assert.AreEqual("pump", b.Id); Assert.AreEqual(30, b.CeilY); Assert.AreEqual(0, b.Bays.Count); Assert.AreEqual(0, b.Portals.Count);
        }

        [Test] public void InteriorAt_IsHalfOpen_AndMinusOneOutside()
        {
            var s = Set(Two);
            Assert.AreEqual(0, s.InteriorAt(20, 10)); Assert.AreEqual(0, s.InteriorAt(99.9f, 69.9f));
            Assert.AreEqual(-1, s.InteriorAt(100, 30)); Assert.AreEqual(-1, s.InteriorAt(50, 70)); Assert.AreEqual(-1, s.InteriorAt(19.9f, 30));
            Assert.AreEqual(1, s.InteriorAt(130, 20)); Assert.AreEqual(-1, s.InteriorAt(110, 20));
        }

        [Test] public void UnderRoof_NeedsTheRect_BelowTheCeiling_AndNoBay()
        {
            var s = Set(Two);
            Assert.IsTrue(s.UnderRoof(30, 0, 20));            // inside, on the floor
            Assert.IsTrue(s.UnderRoof(30, 39.9f, 20));        // just under the trusses
            Assert.IsFalse(s.UnderRoof(30, 40, 20));          // at the ceiling: on the roof side
            Assert.IsFalse(s.UnderRoof(30, 60, 20));          // above the roof
            Assert.IsFalse(s.UnderRoof(50, 10, 40));          // in the open bay
            Assert.IsTrue(s.UnderRoof(39.9f, 10, 40));        // one step out of the bay
            Assert.IsFalse(s.UnderRoof(110, 10, 20));         // outside every hall
            Assert.IsTrue(s.UnderRoof(130, 29.9f, 20)); Assert.IsFalse(s.UnderRoof(130, 30, 20));   // the second hall has its own ceiling
        }

        [Test] public void CeilingAt_IsCeilY_InsideAHall_AndInfinityUnderOpenSky()
        {
            var s = Set(Two);
            Assert.AreEqual(40f, s.CeilingAt(30, 20)); Assert.AreEqual(30f, s.CeilingAt(130, 20));
            Assert.AreEqual(InteriorSet.NoCeiling, s.CeilingAt(50, 40));    // open bay
            Assert.AreEqual(InteriorSet.NoCeiling, s.CeilingAt(110, 20));   // between the halls
            Assert.IsTrue(float.IsPositiveInfinity(s.CeilingAt(0, 0)));
        }

        [Test] public void InOpenBay_IsHalfOpen_AndOnlyInsideTheBay()
        {
            var s = Set(Two);
            Assert.IsTrue(s.InOpenBay(40, 30)); Assert.IsTrue(s.InOpenBay(59.9f, 49.9f));
            Assert.IsFalse(s.InOpenBay(60, 40)); Assert.IsFalse(s.InOpenBay(50, 50)); Assert.IsFalse(s.InOpenBay(30, 20));
            Assert.IsFalse(s.InOpenBay(130, 20)); Assert.IsFalse(s.InOpenBay(0, 0));
        }

        [Test] public void Parsing_IsTheSame_EveryTime()
        {
            var a = Set(Two); var b = Set(Two);
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++)
            {
                Assert.AreEqual(a.Items[i].Id, b.Items[i].Id); Assert.AreEqual(a.Items[i].Rect, b.Items[i].Rect);
                Assert.AreEqual(a.Items[i].Bays.Count, b.Items[i].Bays.Count); Assert.AreEqual(a.Items[i].Portals.Count, b.Items[i].Portals.Count);
            }
        }

        [Test] public void ABadRecord_ThrowsWithItsId()
        {
            string Rec(string rest) => "\"interiors\": [{\"id\": \"h\", \"rect\": [20,10,100,70], \"floorY\": 0, \"ceilY\": 40, \"roofY\": 44" + rest + "}]";
            Assert.DoesNotThrow(() => Set(Rec("")));
            Assert.Throws<FormatException>(() => Set("\"interiors\": [{\"rect\": [0,0,1,1], \"floorY\": 0, \"ceilY\": 2, \"roofY\": 3}]"));   // no id
            Assert.Throws<FormatException>(() => Set("\"interiors\": [{\"id\": \"h\", \"floorY\": 0, \"ceilY\": 2, \"roofY\": 3}]"));          // no rect
            Assert.Throws<FormatException>(() => Set("\"interiors\": [{\"id\": \"h\", \"rect\": [0,0,1,1], \"ceilY\": 2, \"roofY\": 3}]"));   // no floorY
            Assert.Throws<FormatException>(() => Set(Rec(", \"bays\": [40,30,60]")));              // bay of 3
            Assert.Throws<FormatException>(() => Set(Rec(", \"portals\": [18,28,22,40,0]")));      // portal of 5
            Assert.Throws<FormatException>(() => Set(Rec(", \"portals\": [18,28,22,40,0,0]")));    // portal 0 high
            Assert.Throws<FormatException>(() => Set(Rec(", \"bays\": [10,30,60,50]")));           // bay outside the hall
            Assert.Throws<FormatException>(() => Set(Rec(", \"bays\": [60,30,40,50]")));           // bay reversed
            Assert.Throws<FormatException>(() => Set("\"interiors\": [{\"id\": \"h\", \"rect\": [20,10,100,70], \"floorY\": 0, \"ceilY\": 50, \"roofY\": 44}]"));   // roof under the ceiling
            Assert.Throws<FormatException>(() => Set("\"interiors\": [{\"id\": \"h\", \"rect\": [20,10,100,70], \"floorY\": 40, \"ceilY\": 40, \"roofY\": 44}]"));  // no clear height
            Assert.Throws<FormatException>(() => Set("\"interiors\": [{\"id\": \"h\", \"rect\": [20,10,100,70], \"floorY\": 0, \"ceilY\": 40, \"roofY\": 97}]"));   // over the map's H
            Assert.Throws<FormatException>(() => Set("\"interiors\": [{\"id\": \"h\", \"rect\": [150,10,250,70], \"floorY\": 0, \"ceilY\": 40, \"roofY\": 44}]")); // outside L
            Assert.Throws<FormatException>(() => Set(Rec("}, {\"id\": \"h\", \"rect\": [110,10,120,20], \"floorY\": 0, \"ceilY\": 4, \"roofY\": 5")));            // id twice
            Assert.Throws<FormatException>(() => Set(Rec("}, {\"id\": \"g\", \"rect\": [90,60,130,100], \"floorY\": 0, \"ceilY\": 4, \"roofY\": 5")));            // overlap
            var ex = Assert.Throws<FormatException>(() => Set(Rec(", \"bays\": [40,30,60]")));
            StringAssert.Contains("'h'", ex.Message);
        }

        [Test] public void TheRecord_MovesNoHash_OnTheRealFoundry()
        {
            var json = AuthoredMap.FileSource("foundry");
            Assert.IsNotNull(json, "foundry.json not found from the working folder");
            var plain = AuthoredMap.Parse(json);
            Assert.IsTrue(plain.Ext.ContainsKey("interiors"), "slice e: the casting hall's record is in foundry.json");
            plain.Ext.Remove("interiors");
            var a = AuthoredMap.Build(plain, null, 7);
            Assert.AreSame(InteriorSet.Empty, a.Interiors);

            var withHall = AuthoredMap.Parse(json);
            withHall.Ext["interiors"] = Spec(Two).Ext["interiors"];
            var b = AuthoredMap.Build(withHall, null, 7);
            Assert.AreEqual(2, b.Interiors.Count); Assert.AreEqual("casting", b.Interiors.Items[0].Id);
            Assert.AreEqual(a.Grid.Hash(), b.Grid.Hash(), "the interior record must not touch the grid");
            Assert.AreEqual(a.Extract[0], b.Extract[0]); Assert.AreEqual(a.Marks.Count, b.Marks.Count); Assert.AreEqual(a.Spans.Count, b.Spans.Count);
        }

        // Slice e (casting hall, design/plans/2026-11-24-foundry-casting-hall.md): the record the Foundry file carries.
        [Test] public void TheFoundryHall_IsTheCastingHall_WithItsBaysPortalsAndOpenBayRule()
        {
            var lv = AuthoredMap.Build(AuthoredMap.Parse(AuthoredMap.FileSource("foundry")), new FoundryKitShapes(), DistrictProfile.FoundrySeed);
            Assert.AreEqual(1, lv.Interiors.Count);
            var h = lv.Interiors.Items[0];
            Assert.AreEqual("casting-hall", h.Id);
            Assert.AreEqual(new IRect(244, 40, 316, 104).ToString(), h.Rect.ToString());
            Assert.AreEqual(0, h.FloorY); Assert.AreEqual(40, h.CeilY); Assert.AreEqual(42, h.RoofY);
            Assert.AreEqual("[250,54,266,78] [282,54,298,78]", h.Bays[0] + " " + h.Bays[1]);
            Assert.AreEqual(3, h.Portals.Count);
            Assert.AreEqual("[244,54,246,78]", h.Portals[0].Rect.ToString()); Assert.AreEqual(16, h.Portals[0].H);
            Assert.AreEqual("[314,54,316,78]", h.Portals[1].Rect.ToString()); Assert.AreEqual(16, h.Portals[1].H);
            Assert.AreEqual("[258,102,266,104]", h.Portals[2].Rect.ToString()); Assert.AreEqual(12, h.Portals[2].H);
            Assert.AreEqual("bays-and-doors", h.DropRule, "the open-bay rule: drops come only through a bay, a portal or a door");
            Assert.AreEqual(1, h.Perches.Count);
            // under a bay the sky is open, anywhere else under the roof it is not: the truck under a bay is the dangerous spot
            Assert.IsTrue(lv.Interiors.InOpenBay(258, 66)); Assert.IsFalse(lv.Interiors.InOpenBay(274, 66));
            Assert.IsTrue(lv.Interiors.UnderRoof(274, 10, 66)); Assert.IsFalse(lv.Interiors.UnderRoof(258, 10, 66));
            Assert.IsFalse(lv.Interiors.UnderRoof(243, 10, 66), "x 243 is outside the hall");
        }

        // The immune list names the shell, the slab, the columns and the runway girders, each a box inside the hall and solid where it says so.
        [Test] public void TheFoundryHall_ImmuneBoxesAreSolidInTheGrid_AndAreOnlyTheShellColumnsAndGirders()
        {
            var lv = AuthoredMap.Build(AuthoredMap.Parse(AuthoredMap.FileSource("foundry")), new FoundryKitShapes(), DistrictProfile.FoundrySeed);
            var h = lv.Interiors.Items[0]; var g = lv.Grid;
            Assert.AreEqual(4 + 1 + 10 + 8 + 10, h.Immune.Count);
            int solid = 0, air = 0;
            foreach (var b in h.Immune)
            {
                Assert.GreaterOrEqual(b[0], h.Rect.X0); Assert.LessOrEqual(b[3], h.Rect.X1); Assert.GreaterOrEqual(b[2], h.Rect.Z0); Assert.LessOrEqual(b[5], h.Rect.Z1);
                Assert.GreaterOrEqual(b[1], 0); Assert.LessOrEqual(b[4], h.RoofY);
                for (int z = b[2]; z < b[5]; z++) for (int y = b[1]; y < b[4]; y++) for (int x = b[0]; x < b[3]; x++) { if (g.Get(x, 1 + y, z) != 0) solid++; else air++; }
            }
            Assert.Greater(solid, 0);
            // the only air in the immune boxes is the portal cuts and the open bays
            int cut = 0;
            foreach (var p in h.Portals) cut += (p.Rect.X1 - p.Rect.X0) * (p.Rect.Z1 - p.Rect.Z0) * p.H;
            foreach (var bay in h.Bays) cut += (bay.X1 - bay.X0) * (bay.Z1 - bay.Z0) * (h.RoofY - h.CeilY);
            Assert.AreEqual(cut, air, "air inside an immune box: the three portals and the two bays, nothing else");
        }
    }
}
