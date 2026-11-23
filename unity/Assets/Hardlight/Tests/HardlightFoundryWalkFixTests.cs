using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using Hardlight.Runtime.Mission;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using RInk = Hardlight.Gen.Ink;

namespace Hardlight.Tests
{
    // Foundry fix round W (BOARD plan 2026-11-21; art/hardlight/playtest/2026-11-21-foundry-walkthrough): views only. One rule per test:
    // (a) no glazed skybridge on a kit Foundry, none within 8 m of the conveyor bridge with the kit off; (b) no dressing on a landmark's
    // columns, every cooling tower drum cell hidden under its shell and the shell scaled from the radius the generator drew; (c) photo mode
    // hides each world guide and restores it.
    public sealed class HardlightFoundryWalkFixTests
    {
        const int ViewSeed = 4242;
        bool kitWas, lmWas, photoWas;

        [SetUp] public void Before() { kitWas = LookProfile.Kit; lmWas = DistrictView.LandmarksOn; photoWas = HlPhoto.On; HlPhoto.On = false; KitCover.Forget(); }
        [TearDown] public void After() { LookProfile.Kit = kitWas; DistrictView.LandmarksOn = lmWas; HlPhoto.On = photoWas; KitCover.Forget(); }

        static HlDressing Dress(District d, bool kit)
        {
            LookProfile.Kit = kit;
            var dr = new GameObject("dressing").AddComponent<HlDressing>();
            dr.Build(d, ViewSeed);
            return dr;
        }

        static void Drop(HlDressing dr) { if (dr != null) UnityEngine.Object.DestroyImmediate(dr.gameObject); }

        // ---- (a) the old skybridge

        [Test]
        public void ThereIsNoGlazedSkybridge_OnAFoundryWithTheKitOn()
        {
            var d = new District(ViewSeed, new List<HlEvent>(), ProfileId.FoundryBelt);
            var dr = Dress(d, true);
            try { Assert.AreEqual(0, dr.BridgeCount, "section 13 K15: the tube is not one of the kit's ids"); Assert.AreEqual(0, dr.BridgeSpans.Count); }
            finally { Drop(dr); }
        }

        [Test]
        public void WithTheKitOff_NoGlazedSkybridgeStandsWithin8mOfTheConveyorBridge()
        {
            int checkedSeeds = 0, tubes = 0;
            foreach (int seed in new[] { ViewSeed, 1, 2, 3, 5, 8 })
            {
                var d = new District(seed, new List<HlEvent>(), ProfileId.FoundryBelt);
                var b = d.Level.Foundry.Bridge;
                var dr = Dress(d, false);
                try
                {
                    tubes += dr.BridgeCount;
                    if (!b.Built) continue;
                    checkedSeeds++;
                    var keep = b.Rect.Grow(HlDressing.SkybridgeClear);
                    foreach (var sp in dr.BridgeSpans) Assert.IsFalse(keep.Overlaps(sp), $"seed {seed}: a skybridge {sp} within {HlDressing.SkybridgeClear} m of the conveyor bridge {b.Rect}");
                }
                finally { Drop(dr); }
            }
            if (checkedSeeds == 0) Assert.Inconclusive("no conveyor bridge on these seeds");
            TestContext.WriteLine($"{checkedSeeds} bridge seeds checked, {tubes} glazed tubes placed elsewhere");
        }

        // ---- (b) the landmarks' columns

        [Test]
        public void WithTheKitOn_NoDressingItemBoardOrRoofPropStandsOnALandmarksColumns()
        {
            var d = new District(ViewSeed, new List<HlEvent>(), ProfileId.FoundryBelt);
            DistrictView.LandmarksOn = true;
            var dr = Dress(d, true);
            try
            {
                var cols = new List<Rect2>(dr.LandmarkColumns);
                Assert.Greater(cols.Count, 0, "the stack, the towers, the gantry and the spire");
                Assert.Greater(dr.DroppedOnLandmarks, 0, "control: the voxel drums under the towers carried dressing before the fix");
                foreach (var it in dr.Items) Assert.IsFalse(KitCover.OnLandmark(cols, it), $"{it.Kind} at {it.Pos} on a landmark's columns");
                foreach (var it in dr.SpillItems) if (!it.Ad) Assert.IsFalse(KitCover.OnLandmark(cols, it), $"spill {it.Kind} at {it.Pos}");
                for (int i = 0; i < dr.Boards.Count; i++) if (KitCover.OnLandmark(cols, dr.Boards[i])) Assert.IsTrue(dr.BoardCovered(i), $"board {i} at {dr.Boards[i].Pos} drawn on a landmark");
                foreach (var r in dr.Roofs) foreach (var c in cols) Assert.IsFalse(c.Contains(Mathf.FloorToInt(r.Pos.x), Mathf.FloorToInt(r.Pos.z)), $"roof {r.Prop} at {r.Pos}");
                TestContext.WriteLine($"seed {ViewSeed}: {dr.DroppedOnLandmarks} items, boards and roof props left off {cols.Count} landmark footprints");
            }
            finally { Drop(dr); }
        }

        [Test]
        public void WithTheKitOff_TheLandmarkColumnsKeepTheirDressing()
        {
            var d = new District(ViewSeed, new List<HlEvent>(), ProfileId.FoundryBelt);
            var dr = Dress(d, false);
            try { Assert.AreEqual(0, dr.DroppedOnLandmarks); Assert.IsTrue(dr.LandmarkColumns == null || dr.LandmarkColumns.Count == 0); }
            finally { Drop(dr); }
        }

        // ---- (b) the cooling towers' outline

        // The old radius: the shortest of the four axis runs at the measuring row (kept here to show what the fix changed).
        static int AxisRadius(VoxelGrid g, int cx, int cz)
        {
            int my = FoundryLandmarks.MeasureY, e = 0, w = 0, n = 0, s = 0;
            while (g.Get(cx + e, my, cz) == RInk.Stone) e++;
            while (g.Get(cx - 1 - w, my, cz) == RInk.Stone) w++;
            while (g.Get(cx, my, cz + n) == RInk.Stone) n++;
            while (g.Get(cx, my, cz - 1 - s) == RInk.Stone) s++;
            return Math.Min(Math.Min(e, w), Math.Min(n, s));
        }

        // Every Stone cell of both drums (the disc of the drawn radius, street to top: FoundryGen's own disc test) is in the landmark's cells,
        // so no stepped voxel rim shows outside the curved shell, and the shell is scaled from that radius. The ring one metre further out is
        // logged (only the compound's walls and pipes may stand there; they are not the drum). Seeds 1-60.
        [Test, Timeout(900000)]
        public void EveryCoolingTowerDrumCell_IsHiddenUnderItsShell_ScaledFromTheDrawnRadius_Seeds1To60()
        {
            var log = new System.Text.StringBuilder(); int shortRead = 0, ring = 0;
            for (int seed = 1; seed <= 60; seed++)
            {
                var f = FoundryGen.Generate(seed); var g = f.Level.Grid;
                foreach (var lp in FoundryLandmarks.Place(f, g))
                {
                    if (lp.Kind != LandmarkKind.CoolingTower) continue;
                    string at = $"seed {seed} tower ({lp.Cx},{lp.Cz}) r {lp.Rx}";
                    int old = AxisRadius(g, lp.Cx, lp.Cz);
                    if (old != lp.Rx) { shortRead++; log.AppendLine($"{at}: the axis runs read {old}"); }
                    Assert.AreEqual(2f * lp.Rx / FoundryLandmarks.TowerRefD, lp.Scale.x, 1e-5f, at + ": scaled from the drawn radius");
                    var hidden = new HashSet<int>(FoundryLandmarks.Cells(lp, g));
                    int R = lp.Rx + 1;
                    for (int y = FoundryLandmarks.G; y < lp.Y1; y++)
                        for (int z = lp.Cz - R; z <= lp.Cz + R; z++)
                            for (int x = lp.Cx - R; x <= lp.Cx + R; x++)
                            {
                                long dd = FoundryGen.Dd(x, z, lp.Cx, lp.Cz);
                                if (dd > 4L * R * R || g.Get(x, y, z) != RInk.Stone) continue;
                                if (dd > 4L * lp.Rx * lp.Rx) { ring++; continue; }
                                Assert.IsTrue(hidden.Contains(g.Index(x, y, z)), $"{at}: drum cell ({x},{y},{z}) shows outside the shell");
                            }
                }
            }
            TestContext.WriteLine($"towers whose axis runs read a different radius: {shortRead}; Stone cells in the metre past a drum (walls, not drum): {ring}\n" + log);
        }

        // ---- the final captures' lane paint: the Foundry's dashes only on its streets and the Convoy lane, never on a lot

        [Test]
        public void FoundryLaneDashes_LieOnlyOnStreetsAndTheConvoyLane()
        {
            // Since slice F1 the Foundry floor draws its own lane lines and the dressing's dashes are off while it draws
            // (HlDressing.FoundryFloor). The dash rule below is the floor-off fallback, so test it with the floor off.
            var d = new District(ViewSeed, new List<HlEvent>(), ProfileId.FoundryBelt);
            var decals = new List<HlDressing.Decal>(); var piles = new List<HlDressing.Pile>();
            bool was = GroundPlan.On;
            try { GroundPlan.On = false; HlDressing.PlaceGround(d, ViewSeed, decals, piles); }
            finally { GroundPlan.On = was; }
            var p = d.Level.Foundry.Profile; var on = FoundryStructure.LaneBand(p); foreach (var st in p.Streets) on.Add(st.Area);
            int dashes = 0;
            foreach (var dc in decals)
            {
                if (dc.Kind != HlDressing.DecalKind.Paint) continue;
                dashes++;
                int x = Mathf.FloorToInt(dc.Pos.x), z = Mathf.FloorToInt(dc.Pos.z); bool ok = false;
                for (int dx = -1; dx <= 1 && !ok; dx++) for (int dz = -1; dz <= 1 && !ok; dz++) foreach (var q in on) if (q.Contains(x + dx, z + dz)) { ok = true; break; }   // a dash is jittered half a metre
                Assert.IsTrue(ok, $"a lane dash at {dc.Pos} off every street and the lane");
            }
            Assert.Greater(dashes, 0, "control: with the floor off the streets keep their dashes");
            // with the floor drawing, no dressing dash at all (the floor's lane lines replace them)
            if (HlDressing.FoundryFloor(d))
            {
                HlDressing.PlaceGround(d, ViewSeed, decals, piles);
                int on2 = 0; foreach (var dc in decals) if (dc.Kind == HlDressing.DecalKind.Paint) on2++;
                Assert.AreEqual(0, on2, "with the Foundry floor drawing, the dressing lays no lane dashes");
            }
        }

        // ---- the final captures' rain report: with no `look rain` typed, `look` says the district decides, not "rain off"

        [Test]
        public void LookDescribe_ReportsRainAuto_WhenNoRainWasTyped()
        {
            bool set = LookProfile.RainSet, rain = LookProfile.Rain;
            try
            {
                LookProfile.RainSet = false; LookProfile.Rain = false;
                StringAssert.Contains("rain auto (", LookProfile.Describe());
                StringAssert.DoesNotContain("rain off", LookProfile.Describe());
                LookProfile.Set("rain", false);
                StringAssert.Contains("rain off", LookProfile.Describe(), "a typed `look rain off` reports itself");
            }
            finally { LookProfile.RainSet = set; LookProfile.Rain = rain; }
        }

        // ---- (c) photo mode

        static Raid Strike(int seed)
        {
            var spec = RaidSpec.Uplink(2).With(s => { s.Kind = RaidKind.Strike; s.Profile = ProfileId.FoundryBelt; s.Rule = RaidRule.FurnaceDraft; });
            var r = new Raid(spec, 77, 1, true, seed);
            r.Step(null);
            return r;
        }

        [Test]
        public void Photo_HidesTheStrikeBeaconsOutlinesAndZones_AndOffRestoresThem()
        {
            var host = new GameObject("strike photo");
            try
            {
                var v = host.AddComponent<StrikeView>(); v.Init(null, null);
                var r = Strike(ViewSeed); v.Tick(1f / 60f, r, 0);
                Assert.IsTrue(v.GuidesShown && v.BeaconShown(0) && v.OutlineShown(0));
                int zones = v.ZonesShown(0);
                HlPhoto.On = true; v.Tick(1f / 60f, r, 0);
                Assert.IsFalse(v.GuidesShown, "photo: beacons, ghosts, outlines, zones, charge and pickup column all under one root, off");
                Assert.IsFalse(v.Hud.Shown, "and the Strike's own HUD");
                HlPhoto.On = false; v.Tick(1f / 60f, r, 0);
                Assert.IsTrue(v.GuidesShown && v.BeaconShown(0) && v.OutlineShown(0), "off: back as before");
                Assert.AreEqual(zones, v.ZonesShown(0));
            }
            finally { UnityEngine.Object.DestroyImmediate(host); }
        }

        [Test]
        public void Photo_HidesTheConvoyRouteRingsAndBeams_KeepsTheTruck_AndOffRestoresThem()
        {
            var host = new GameObject("convoy photo");
            try
            {
                var v = host.AddComponent<ConvoyView>(); v.Init(null, null);
                var r = new Raid(RaidSpec.Convoy(), 77, 1, true, ViewSeed); r.Step(null);
                v.Tick(1f / 60f, r, 0);
                Assert.IsTrue(v.Built && v.GuidesShown);
                HlPhoto.On = true; v.Tick(1f / 60f, r, 0);
                Assert.IsFalse(v.GuidesShown, "photo: the route, rings, beams and pips off");
                Assert.IsTrue(v.TruckBuilt && v.World.gameObject.activeSelf, "the truck stays: it is in the world, not a guide");
                HlPhoto.On = false; v.Tick(1f / 60f, r, 0);
                Assert.IsTrue(v.GuidesShown, "off: back");
            }
            finally { UnityEngine.Object.DestroyImmediate(host); }
        }

        [Test]
        public void Photo_HidesTheTerminalsPinkGroundRing_AndOffAndClearRestoreIt()
        {
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1);
            var dv = new GameObject("district pad").AddComponent<DistrictView>();
            try
            {
                dv.Init(r.District);
                var band = Hardlight.Runtime.Dressing.Band.Avenue;
                var pink = dv.PadPaintColour(band);
                dv.TickExtract(r, null, 0f);
                Assert.IsFalse(dv.PadPaintHidden);
                HlPhoto.On = true; dv.TickExtract(r, null, 0.1f);
                Assert.IsTrue(dv.PadPaintHidden, "photo on: the ring is hidden");
                Assert.AreNotEqual(pink, dv.PadPaintColour(band), "its material is the street's, not pink");
                HlPhoto.On = false; dv.TickExtract(r, null, 0.2f);
                Assert.IsFalse(dv.PadPaintHidden); Assert.AreEqual(pink, dv.PadPaintColour(band), "photo off: pink again");
                HlPhoto.On = true; dv.TickExtract(r, null, 0.3f); Assert.IsTrue(dv.PadPaintHidden);
                HlPhoto.Clear(); dv.TickExtract(r, null, 0.4f);
                Assert.AreEqual(pink, dv.PadPaintColour(band), "HlPhoto.Clear: pink again");
            }
            finally { UnityEngine.Object.DestroyImmediate(dv.gameObject); }
        }

        [Test]
        public void Photo_HidesTheExtractColumn_AndTheBuildStamp_AndOffRestoresThem()
        {
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1);
            r.Dev.God = true; r.Dev.Freeze = true; r.DevJumpWave(4); r.Queue.Clear(); r.Held.Clear(); r.ClearEnemies(); r.Events.Clear();
            r.Step(null);
            Assume.That(DistrictView.BeaconOn(r), "the extraction point lit");
            var dv = new GameObject("district").AddComponent<DistrictView>();
            var stamp = new GameObject("stamp").AddComponent<Canvas>();
            try
            {
                dv.TickExtract(r, null, 0f); BuildStamp.ApplyPhoto(stamp);
                Assert.IsTrue(dv.BeaconDrawn && stamp.enabled);
                HlPhoto.On = true; dv.TickExtract(r, null, 0.1f); BuildStamp.ApplyPhoto(stamp);
                Assert.IsTrue(dv.BeaconShown, "the column keeps its state");
                Assert.IsFalse(dv.BeaconDrawn, "but does not draw");
                Assert.IsFalse(stamp.enabled, "the build stamp off");
                HlPhoto.On = false; dv.TickExtract(r, null, 0.2f); BuildStamp.ApplyPhoto(stamp);
                Assert.IsTrue(dv.BeaconDrawn && stamp.enabled, "off: both back");
            }
            finally { UnityEngine.Object.DestroyImmediate(dv.gameObject); UnityEngine.Object.DestroyImmediate(stamp.gameObject); }
        }

        // Review item 1: photo mode never outlives a play session (domain reload may be off): the SubsystemRegistration hook sets it off.
        [Test]
        public void PhotoMode_IsResetByTheRuntimeInitHook()
        {
            var m = typeof(HlPhoto).GetMethod("ResetOnLoad", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            Assert.NotNull(m, "HlPhoto.ResetOnLoad");
            var a = m.GetCustomAttributes(typeof(RuntimeInitializeOnLoadMethodAttribute), false);
            Assert.AreEqual(1, a.Length);
            Assert.AreEqual(RuntimeInitializeLoadType.SubsystemRegistration, ((RuntimeInitializeOnLoadMethodAttribute)a[0]).loadType);
            HlPhoto.On = true; m.Invoke(null, null);
            Assert.IsFalse(HlPhoto.On);
        }

        // Review item 1: a raid (re)start ends photo mode (HlRunner.Restart calls Clear) and tells the console to put the HUD back.
        [Test]
        public void ClearingPhotoMode_EndsIt_AndRaisesCleared_OnlyWhenItWasOn()
        {
            int n = 0; System.Action h = () => n++; HlPhoto.Cleared += h;
            try
            {
                Assert.IsFalse(HlPhoto.Clear()); Assert.AreEqual(0, n, "off: nothing to clear");
                HlPhoto.On = true;
                Assert.IsTrue(HlPhoto.Clear()); Assert.IsFalse(HlPhoto.On); Assert.AreEqual(1, n);
            }
            finally { HlPhoto.Cleared -= h; }
        }
    }
}
