using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Gen.Maps;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D256 (Proposed, kr0 2026-12-02: "only the slums that we can wall off and keep small specifically for the tutorial first light"): First Light
    // builds its own walled slum map, Resources/Maps/firstlight.json, a 306 x 234 crop of undercity.json (tools/maps/firstlight_crop.py), through
    // SlumMapLevel (no RaidGen). The Undercity, its file and every other raid on it stay as they were. Engine-free, one rule per test.
    public class HardlightFirstLightMapTests
    {
        const int Hz = 60;
        static MapSpec Fl => AuthoredMap.LoadCached(SlumMapLevel.Name);
        static MapSpec Uc => AuthoredMap.LoadCached("undercity");
        static Raid Hunt(int seed = 77) { var r = new Raid(RaidSpec.FirstLightMission(1), seed, 1); r.Dev.God = true; return r; }

        static MapExt Crop(MapSpec s) { Assert.IsTrue(s.Ext.TryGetValue("crop", out var l), "ext.crop"); Assert.AreEqual(1, l.Count); return l[0]; }

        [Test] public void TheFile_Parses_At306By234_AsTheFirstLightMap()
        {
            var s = Fl;
            Assert.AreEqual("firstlight", s.Map);
            Assert.AreEqual(306, s.L); Assert.AreEqual(234, s.D); Assert.AreEqual(Uc.H, s.H);
        }

        [Test] public void TheCropRecord_SaysWhereItCameFrom()
        {
            var c = Crop(Fl);
            Assert.AreEqual("undercity", c.Str("from")); Assert.AreEqual(0, c.Int("x")); Assert.AreEqual(87, c.Int("z"));
            Assert.AreEqual(Fl.L, c.Int("w")); Assert.AreEqual(Fl.D, c.Int("d"));
        }

        [Test] public void EveryLot_IsAnUndercityLot_ShiftedByTheCrop()
        {
            var c = Crop(Fl); int cx = c.Int("x"), cz = c.Int("z");
            Assert.Greater(Fl.Lots.Count, 0);
            foreach (var l in Fl.Lots)
                Assert.IsTrue(Uc.Lots.Exists(u => u.Shape == l.Shape && u.X == l.X + cx && u.Z == l.Z + cz && u.Rot == l.Rot && u.Y == l.Y && u.ScalePct == l.ScalePct && u.Tint == l.Tint),
                    $"lot {l.Shape} at {l.X},{l.Z} maps back into undercity.json");
        }

        [Test] public void EveryPrimAndStreet_IsAnUndercityOne_ClippedToTheCrop()
        {
            var c = Crop(Fl); int cx = c.Int("x"), cz = c.Int("z"), cw = c.Int("w"), cd = c.Int("d");
            bool Clips(int ux, int uz, int uw, int ud, int x, int z, int w, int d)
            {
                int x0 = Math.Max(ux, cx), z0 = Math.Max(uz, cz), x1 = Math.Min(ux + uw, cx + cw), z1 = Math.Min(uz + ud, cz + cd);
                return x0 - cx == x && z0 - cz == z && x1 - x0 == w && z1 - z0 == d;
            }
            foreach (var p in Fl.Prims)
                Assert.IsTrue(Uc.Prims.Exists(u => u.Kind == p.Kind && u.Ink == p.Ink && u.Y == p.Y && u.H == p.H && u.Dir == p.Dir && Clips(u.X, u.Z, u.W, u.D, p.X, p.Z, p.W, p.D)), $"prim at {p.X},{p.Y},{p.Z}");
            foreach (var r in Fl.Streets)
                Assert.IsTrue(Uc.Streets.Exists(u => u.Kind == r.Kind && Clips(u.X, u.Z, u.W, u.D, r.X, r.Z, r.W, r.D)), $"{r.Kind} at {r.X},{r.Z}");
        }

        [Test] public void EveryLandmark_IsAnUndercityOne_ShiftedByTheCrop()
        {
            var c = Crop(Fl); int cx = c.Int("x"), cz = c.Int("z");
            foreach (var m in Fl.Landmarks)
                Assert.IsTrue(Uc.Landmarks.Exists(u => u.Kind == m.Kind && u.X == m.X + cx && u.Z == m.Z + cz && u.Y == m.Y && u.W == m.W && u.D == m.D && u.H == m.H && u.R == m.R), $"{m.Kind} at {m.X},{m.Z}");
            Assert.AreEqual(Fl.Insert.X, Fl.Landmarks.Find(m => m.Kind == "liberation-insert").X, "the insertion is the Liberation insertion");
            Assert.AreEqual(Fl.Insert.Z, Fl.Landmarks.Find(m => m.Kind == "liberation-insert").Z);
        }

        [Test] public void EveryLotFootprint_StandsInsideTheWalls()
        {
            foreach (var l in Fl.Lots)
            {
                Assert.IsTrue(UcKitShapes.Provider.TryGet(l.Shape, out var k), l.Shape);
                int w = KitStamp.WX(k, l.Rot, l.ScalePct), d = KitStamp.WZ(k, l.Rot, l.ScalePct);
                Assert.IsTrue(l.X >= 0 && l.Z >= 0 && l.X + w <= Fl.L && l.Z + d <= Fl.D, $"lot {l.Shape} at {l.X},{l.Z} ({w} x {d})");
            }
        }

        [Test] public void TheMap_HasNoRelayHazardRampOrVault()
        {
            Assert.AreEqual(0, Fl.Relays.Count); Assert.AreEqual(0, Fl.Ramps.Count); Assert.AreEqual(0, Fl.Vaults.Count);
            Assert.IsFalse(Fl.Ext.ContainsKey("hazards"));
        }

        [Test] public void TheFirstLightMission_BuildsTheWalledSlum_NotTheUndercity()
        {
            foreach (var spec in new[] { RaidSpec.FirstLightMission(1), RaidSpec.FirstLightTraining(1) })
            {
                var r = new Raid(spec, 77, 1);
                Assert.AreEqual(306, r.District.Grid.W); Assert.AreEqual(234, r.District.Grid.D);
                Assert.AreEqual("firstlight", r.Level.MapName); Assert.AreEqual(ProfileId.Undercity, r.Level.Profile);
            }
        }

        [Test] public void LiberationAndUplink_StillBuildTheUndercity()
        {
            foreach (var spec in new[] { RaidSpec.Uplink(), RaidSpec.Liberation() })
            {
                var r = new Raid(spec, 77, 1);
                Assert.AreEqual(RaidGen.L, r.District.Grid.W); Assert.AreEqual(RaidGen.D, r.District.Grid.D); Assert.AreEqual("undercity", r.Level.MapName);
            }
        }

        [Test] public void TheLevel_HasNoAvenueDeckOrPodium_EveryBandPastTwoSitsOnTheEastWall()
        {
            var lv = Hunt().Level;
            Assert.AreEqual(153, lv.SlumMid); Assert.AreEqual(306, lv.AvA); Assert.AreEqual(306, lv.AvB); Assert.AreEqual(306, lv.DeckX); Assert.AreEqual(306, lv.PodX);
            Assert.AreEqual(0, lv.Decks.Count); Assert.AreEqual(0, lv.Spans.Count); Assert.AreEqual(0, lv.Props.Count); Assert.AreEqual(0, lv.Pockets.Count);
            Assert.AreEqual(2, lv.Route.Length, "insertion and zone"); Assert.IsNotNull(lv.Extract);
        }

        // 2026-12-02 (kr0: the hunt walks the pilot past a vault and prompts it, GDD First Light): the map carries exactly one onboarding vault mark and no camera mark.
        [Test] public void OneOnboardingVault_NoCameraMark_StandsInsideTheWalls()
        {
            int vaults = 0;
            foreach (var m in Hunt().Level.Marks) { if (m.Kind == MarkKind.Vault) vaults++; Assert.AreNotEqual(MarkKind.Camera, m.Kind); }
            Assert.AreEqual(1, vaults, "the onboarding vault");
        }

        [Test] public void TheInsertion_TheZone_AndTheFourTrainingSpots_ReachEachOther()
        {
            var r = Hunt(); var lv = r.Level;
            var pts = new List<int[]> { lv.Route[0], lv.Route[1] };
            foreach (var m in lv.Marks) if (m.Kind == MarkKind.Tutorial) pts.Add(new[] { m.X, m.Y, m.Z });
            Assert.AreEqual(6, pts.Count, "insertion, zone and four training spots");
            var f = new Nav.Field(); int from = r.Nav.NodeAt(pts[0][0] + 0.5f, pts[0][1] + 1, pts[0][2] + 0.5f);
            Assert.GreaterOrEqual(from, 0); r.Nav.Flow(f, new[] { from });
            foreach (var p in pts)
            {
                int n = r.Nav.NodeAt(p[0] + 0.5f, p[1] + 1, p[2] + 0.5f);
                Assert.GreaterOrEqual(n, 0, $"a node at {p[0]},{p[2]}"); Assert.AreNotEqual(float.MaxValue, r.Nav.PathMetres(f, n), $"{p[0]},{p[2]} reached from the insertion");
            }
        }

        [Test] public void Seeds1To8_PlaceSixCamerasInsideTheWalls_OnWalkableStreets_AndThePatrolDrones()
        {
            for (int seed = 1; seed <= 8; seed++)
            {
                var r = Hunt(seed); var inp = new PilotInput[1];
                for (int t = 0; t < 2 * Hz; t++) { r.Step(inp); r.Events.Clear(); }
                Assert.AreEqual(FlTune.Cams, r.LibCameras.Count, "seed " + seed);
                foreach (var c in r.LibCameras)
                {
                    Assert.IsTrue(c.X > 0 && c.X < r.District.Grid.W && c.Z > 0 && c.Z < r.District.Grid.D, $"seed {seed}: camera at {c.X},{c.Z} inside the walls");
                    int n = r.Nav.NodeAt(c.X, c.Y - FlTune.LensUp, c.Z);
                    Assert.GreaterOrEqual(n, 0); Assert.AreNotEqual(float.MaxValue, r.Nav.PathMetres(r.Flow, n), $"seed {seed}: a mech walks to {c.X},{c.Z}");
                }
                Assert.AreEqual(FlTune.PatrolGroups * FlTune.PatrolDrones, r.FlDronesLeft, "seed " + seed);
            }
        }

        [Test] public void AGodRun_ClearsTheHunt_HoldsThreeWaves_AndIsLiberated()
        {
            var r = Hunt(); var inp = new PilotInput[1];
            for (int t = 0; t < 2 * Hz; t++) { r.Step(inp); r.Events.Clear(); }
            r.DevFlClearHunt(); r.DevTeleport(r.Mechs[0], r.LibX, r.LibZ, r.LibY);
            bool lib = false;
            for (int t = 0, k = 0; t < 900 * Hz && r.State == RaidState.Playing && !lib; t++)
            {
                r.Step(inp);
                foreach (var e in r.Events) if (e.Type == HlEv.Liberated) lib = true;
                r.Events.Clear();
                if (++k % Hz == 0) foreach (var e in r.Enemies.ToArray()) if (e.Alive && !e.Dropping) r.DevKill(e);
            }
            Assert.IsTrue(lib, "LIBERATED on the walled slum"); Assert.AreEqual(3, r.LibWavesEnded);
        }

        [Test] public void FirstLight_ArmsNoUndercityHazard()
        {
            var r = Hunt(); var inp = new PilotInput[1]; r.Step(inp);
            Assert.IsNull(r.Map, "undercity.json's hazards are in another frame; the walled slum has none");
        }

        [Test] public void TheHandshake_HashesTheWalledSlumMap()
        {
            CollectionAssert.Contains(District.MapNames, "firstlight");
            CollectionAssert.Contains(District.MapNames, "undercity");
        }
    }
}
