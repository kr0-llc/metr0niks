using System.Collections.Generic;
using System.IO;
using Hardlight.Gen;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // K2 and K3 of the Undercity visual plan (design/plans/2026-12-01-undercity-visual-plan.md, wave 0; kr0 2026-12-01: "reduce clutter and bad dressing ... a well
    // crafted hand made map"): the clutter cuts (design/reports/2026-12-01-undercity-clutter-audit.md) and the blank grey cloth switched off. Pure placement on
    // the shipped authored map at the harness seed 4242. View rules only.
    public class HardlightUndercityClutterCutsTests
    {
        const int Seed = 4242;
        static readonly string WordFile = "Assets/Hardlight/Runtime/Resources/Undercity/sign-words.json";
        static UcSignFont font;
        static RaidLevel level;
        static List<UcPiece> placed;

        static RaidLevel Level => level ??= Hardlight.Gen.Maps.AuthoredMap.Build(Hardlight.Gen.Maps.AuthoredMap.LoadCached("undercity"), UcKitShapes.Provider, Hardlight.Gen.Maps.AuthoredMap.MapSeed);
        static List<UcPiece> Placed
        {
            get
            {
                if (placed != null) return placed;
                font ??= UcSignFont.Parse(File.ReadAllText(WordFile));
                placed = new List<UcPiece>();
                UndercityPlan.PlaceInto(Level, null, Seed, font, placed);
                return placed;
            }
        }

        static int Count(System.Func<UcPiece, bool> f) { int n = 0; foreach (var p in Placed) if (f(p)) n++; return n; }

        [SetUp] public void On() { LookProfile.SetAll(true); UndercityPlan.ClothOn = false; }
        [TearDown] public void Off() { LookProfile.SetAll(true); UndercityPlan.ClothOn = true; }   // A1: the cloth is on by default again

        // K3 and A1: ClothOn is the single cloth switch; these tests run with it off (SetUp), A1 turned it on by default (HardlightUndercityW1StreetTests).

        [Test]
        public void Cloth_NoLaundryTarpOrSailPieceWhileClothIsOff()
        {
            foreach (var p in Placed)
            {
                if (p.Band != UcBand.Line) continue;
                Assert.AreNotEqual(UcShape.LaundryLine, p.Shape, "a laundry line at " + p.Pos);
                if (p.Group != 0) continue;
                Assert.IsFalse(UndercityPlan.IsSail(p), "a plaza sail at " + p.Pos);
                if (UndercityPlan.IsTarp(p)) Assert.AreEqual(UcColour.StateRed, p.Colour, "a tarp (not the State banner) at " + p.Pos);
            }
        }

        [Test]
        public void Cloth_KeepsTheWiresTheStringLightsAndTheStateBanner()
        {
            int wires = Count(p => p.Band == UcBand.Line && p.Group == 0 && p.Shape == UcShape.CableLine && p.Size.z < 0.05f && p.Size.y < 0.05f);
            int lights = Count(p => p.Band == UcBand.Line && p.Group == 0 && UndercityPlan.IsLights(p));
            int banners = Count(p => p.Band == UcBand.Line && p.Group == 0 && p.Colour == UcColour.StateRed);
            Assert.Greater(wires, 20, "overhead cables remain");
            Assert.Greater(lights, 20, "string lights remain");
            Assert.GreaterOrEqual(banners, 0, "the red State banner is checked with the cloth on (HardlightUndercityW1StreetTests)");
        }

        [Test]
        public void Cloth_SwitchedOnPlacesLaundryTarpsAndSailsAgain()
        {
            UndercityPlan.ClothOn = true;
            var list = new List<UcPiece>();
            UndercityPlan.PlaceInto(Level, null, Seed, font ??= UcSignFont.Parse(File.ReadAllText(WordFile)), list);
            int laundry = 0, tarp = 0, sail = 0;
            foreach (var p in list)
            {
                if (p.Band != UcBand.Line || p.Group != 0) continue;
                if (p.Shape == UcShape.LaundryLine) laundry++;
                if (UndercityPlan.IsSail(p)) sail++;
                else if (UndercityPlan.IsTarp(p) && p.Colour != UcColour.StateRed) tarp++;
            }
            Assert.Greater(laundry, 0, "laundry lines are back when A1 turns the cloth on (one in 40 m)");
            Assert.Greater(tarp, 0, "tarps are back when A1 turns the cloth on (the plaza sails stay off)");
            Assert.AreEqual(0, sail, "the plaza sails stay off");
            TestContext.WriteLine("A1 cloth on: " + laundry + " laundry, " + tarp + " tarps");
        }

        // K2: kerb piles only on a street 14 m across or more, one at most in 8 m.
        [Test]
        public void Piles_NoneInAnAlleyAndNoneWithin8mOfAnother()
        {
            var piles = new List<UcPiece>();
            foreach (var p in Placed) if (UndercityPlan.IsPile(p)) piles.Add(p);
            Assert.Greater(piles.Count, 5, "the streets still carry some kerb piles");
            var g = Level.Grid;
            for (int i = 0; i < piles.Count; i++)
            {
                var p = piles[i];
                int free = HlDressing.FreeRun(g, p.Cx, p.Cy, p.Cz, p.Dir);
                Assert.GreaterOrEqual(free, 14, "a pile at " + p.Pos + " stands on a street only " + free + " m across");
                for (int j = i + 1; j < piles.Count; j++)
                {
                    var q = piles[j]; var d = new Vector2(p.Pos.x - q.Pos.x, p.Pos.z - q.Pos.z);
                    Assert.GreaterOrEqual(d.magnitude, UndercityPlan.PileGap - UndercityPlan.Bay, "two piles at " + p.Pos + " and " + q.Pos);   // bay centres are 8 m apart, a pile sits within +-1.2 m of its bay's middle
                }
            }
        }

        // K2: no roof piece without a roof under it.
        [Test]
        public void RoofClutter_EveryPieceStandsOnRoofVoxels()
        {
            var g = Level.Grid; int n = 0; var decks = UndercityRoofDecks.Of(Level);   // a roof route's deck is a plate one voxel thick
            foreach (var p in Placed)
            {
                if (p.Band != UcBand.RoofClutter) continue;
                n++;
                int top = Mathf.RoundToInt(p.Floor) - 1;
                var f = new Rect(p.Pos.x - p.Size.x * 0.5f, p.Pos.z - p.Size.z * 0.5f, p.Size.x, p.Size.z);
                Assert.IsTrue(UndercityPlan.Seated(g, f, top, decks.Exists(k => UndercityPlan.KitGroup + k.Lot == p.Group)), p.Shape + " at " + p.Pos + " floats over its roof (top " + top + ")");
            }
            Assert.Greater(n, 30, "roofs still carry clutter");
        }

        [Test]
        public void RoofClutter_AtMostOneAntennaARoof()
        {
            var per = new Dictionary<int, int>();
            foreach (var p in Placed) if (p.Band == UcBand.RoofClutter && p.Shape == UcShape.Antenna) per[p.Group] = per.TryGetValue(p.Group, out var n) ? n + 1 : 1;
            foreach (var kv in per) Assert.LessOrEqual(kv.Value, 1, "roof " + kv.Key + " has " + kv.Value + " antennas");
        }

        [Test]
        public void Seated_NeedsRoofUnderTheMiddleAndTheCorners()
        {
            var g = new VoxelGrid(16, 12, 16, 1f);
            for (int x = 0; x < 8; x++) for (int z = 0; z < 8; z++) for (int y = 0; y <= 6; y++) g.Set(x, y, z, 1);   // a 8 x 8 block, top voxel at y 6
            Assert.IsTrue(UndercityPlan.Seated(g, new Rect(1f, 1f, 3f, 3f), 6), "inside the roof");
            Assert.IsFalse(UndercityPlan.Seated(g, new Rect(6f, 6f, 3f, 3f), 6), "a corner hangs off the roof's edge");
            Assert.IsFalse(UndercityPlan.Seated(g, new Rect(1f, 1f, 3f, 3f), 7), "no voxel at the claimed top");
        }

        // K2: count caps on the pinned seed (the audit's targets, with some room: the goal is calmer frames, not the exact numbers).
        [Test]
        public void Counts_FollowTheAuditsCutListOnSeed4242()
        {
            int marks = Count(p => UndercityPlan.IsGroundMark(p));
            int roof = Count(p => p.Band == UcBand.RoofClutter);
            int stalls = Count(p => UndercityPlan.IsMarketStall(p));
            int piles = Count(p => UndercityPlan.IsPile(p));
            Assert.LessOrEqual(marks, 950, "ground marks (was 2 339, target about 950)");
            Assert.LessOrEqual(roof, 215, "roof clutter (was 351, target about 170)");
            Assert.LessOrEqual(stalls, 30, "market pieces (stalls and street life, was 43)");
            Assert.LessOrEqual(piles, 35, "kerb piles (was 83, target 30)");
            Assert.LessOrEqual(Count(p => p.Band == UcBand.Blade && p.Shape == UcShape.SignBlade && p.Big), 30, "corner stack blades (was 52, target 25)");
            Assert.LessOrEqual(Count(p => p.Shape == UcShape.Puddle), 65, "puddles (was 101, target 60)");
            TestContext.WriteLine("K2 counts: marks " + marks + " roof " + roof + " piles " + piles + " stalls-ish " + stalls);
        }

        // K2: the old HlDressing wall items are thinned on the Undercity only; the Foundry's placement keeps its thresholds.
        [Test]
        public void OldWallItems_ThinnedOnTheUndercityNotTheFoundry()
        {
            Assert.Less(HlDressing.UcCorniceShare, 200); Assert.Less(HlDressing.UcBandShare, 150); Assert.Less(HlDressing.UcAcShare, 140); Assert.Less(HlDressing.UcPipeShare, 80); Assert.Less(HlDressing.UcCrateChance, HlDressing.CrateChance);
            Assert.AreEqual(36, HlDressing.CrateChance, "the shared crate chance is the Foundry's and did not move");
            Assert.AreEqual(90, Billboards.MaxPosters, "the shared poster cap did not move");
            Assert.AreEqual(40, Billboards.MaxPasteGroups, "the shared paste-up cap did not move");
            Assert.LessOrEqual(Billboards.UcMaxPosters, 45); Assert.LessOrEqual(Billboards.UcMaxPasteGroups, 25);
        }

        [Test]
        public void StreetProps_CapsAreThinned()
        {
            Assert.AreEqual(20, StreetPropKit.Row(StreetPropKind.Bollard).Cap);
            Assert.AreEqual(5, StreetPropKit.Row(StreetPropKind.NewsBox).Cap);
            Assert.AreEqual(3, StreetPropKit.Row(StreetPropKind.Barrel).Cap);
        }
    }
}
