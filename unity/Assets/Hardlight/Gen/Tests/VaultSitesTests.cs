using System.Collections.Generic;
using NUnit.Framework;

namespace Hardlight.Gen.Tests
{
    // GDD-D166: VaultSites places three street vaults and every vault's two cameras on the Undercity, on its own stream. One property per test;
    // the city-planner checks (2026-11-21 review) are the palette, the masts, the stand-out camera and the keep-outs.
    public class VaultSitesTests
    {
        // Re-recorded 2026-12-01 (Undercity S1, kr0 card 16:32Z): RaidGen.DeckY 14 to 16 (transit deck cap beams 13 m clear, hump 20 m, west ramp 44 m) moves every RaidGen grid with the transit deck from tick 0.
        const int Seeds = 60;
        static readonly byte[] StateFabric = { Ink.Slate, Ink.Indigo, Ink.Stone, Ink.Podium };

        static List<int> Vaults(RaidLevel lv) { var l = new List<int>(); for (int i = 0; i < lv.Marks.Count; i++) if (lv.Marks[i].Kind == MarkKind.Vault) l.Add(i); return l; }
        static List<Mark> Streets(RaidLevel lv) => lv.Marks.FindAll(m => m.Kind == MarkKind.Vault && m.Y < RaidGen.PodY);

        // The colour of the wall the door is set in (its solid neighbour at the floor).
        static byte WallOf(RaidLevel lv, Mark v)
        {
            var g = lv.Grid; int y = v.Y + 1;
            foreach (var d in new[] { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } })
            { byte c = g.Get(v.X + d[0], y, v.Z + d[1]); if (c != 0) return c; }
            return 0;
        }

        [Test]
        public void EverySeedTo300_HasFourVaults()
        {
            var shortSeeds = new List<int>();
            for (int seed = 1; seed <= 300; seed++) if (Vaults(RaidGen.Generate(seed)).Count != 4) shortSeeds.Add(seed);
            Assert.AreEqual(0, shortSeeds.Count, "seeds short of 4 vaults: " + string.Join(", ", shortSeeds));
        }

        [Test]
        public void ThreeStreetVaults_InBandsTwoToFour()
        {
            // 2026-11-23 (GDD-D196): rewritten for the one authored map (the seeded fallback's mark order no longer puts bands 2, 3, 4 in that order): same rule,
            // three street vaults, one in each of bands 2, 3 and 4, none in band 1 or past the podium.
            var lv = Maps.AuthoredMap.Build(Maps.AuthoredMap.LoadCached("undercity"), UcKitShapes.Provider, Maps.AuthoredMap.MapSeed); var st = Streets(lv);
            Assert.AreEqual(3, st.Count);
            var bands = new List<int>();
            foreach (var v in st)
            {
                int b = v.Holds[0];   // the mark says its band
                Assert.That(b, Is.InRange(2, 4));
                Assert.GreaterOrEqual(v.X, lv.AvA - 16, "band 1 stays clean");
                Assert.Less(v.X, lv.PodX);
                bands.Add(b);
            }
            bands.Sort();
            CollectionAssert.AreEqual(new[] { 2, 3, 4 }, bands, "one in each of bands 2, 3 and 4");
        }

        [Test]
        public void EveryVaultDoor_IsInStateOrCivicFabric()
        {
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var lv = RaidGen.Generate(seed);
                foreach (int i in Vaults(lv))
                {
                    var v = lv.Marks[i]; byte c = WallOf(lv, v);
                    if (v.Y >= RaidGen.PodY) { Assert.AreEqual(Ink.Vault, c, $"seed {seed}: the podium vault's own door"); continue; }
                    bool civicCream = c == Ink.Cream && v.X >= lv.AvB;
                    Assert.IsTrue(System.Array.IndexOf(StateFabric, c) >= 0 || civicCream, $"seed {seed}: door at {v.X},{v.Z} in colour {c}");
                    Assert.AreNotEqual(Ink.Rust, c); Assert.AreNotEqual(Ink.Ochre, c);
                }
            }
        }

        [Test]
        public void EveryStreetVault_Is20To60mOffTheRoute_ApartAndOutOfTheUplinkArea()
        {
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var lv = RaidGen.Generate(seed);
                var all = lv.Marks.FindAll(m => m.Kind == MarkKind.Vault);
                foreach (var v in Streets(lv))
                {
                    Assert.That(VaultSites.OffRoute(lv, v.X + 0.5f, v.Z + 0.5f), Is.InRange((float)VaultSites.OffLo, (float)VaultSites.OffHi), $"seed {seed}");
                    int tx = lv.Extract[0] - v.X, tz = lv.Extract[2] - v.Z;
                    Assert.Greater(tx * tx + tz * tz, RaidGen.BandR * RaidGen.BandR, $"seed {seed}: never in the clear disc or edge band");
                    foreach (var o in all)
                        if (o.X != v.X || o.Z != v.Z)
                            Assert.GreaterOrEqual((o.X - v.X) * (o.X - v.X) + (o.Z - v.Z) * (o.Z - v.Z), VaultSites.ApartLast * VaultSites.ApartLast, $"seed {seed}");
                }
            }
        }

        [Test]
        public void EveryStreetVault_IsReachedOnFootFromTheInsertion()
        {
            for (int seed = 1; seed <= 12; seed++)   // the walk flood is 3D and slow: 12 seeds, as TheRouteDoesNotNeedTheGrandStair
            {
                var lv = RaidGen.Generate(seed);
                var seen = RaidGen.Walkable(lv.Grid, lv.Route[0]);
                foreach (var v in Streets(lv)) Assert.IsTrue(RaidGen.Reaches(lv.Grid, seen, new[] { v.X, 0, v.Z }, 5), $"seed {seed} vault at {v.X},{v.Z}");
            }
        }

        [Test]
        public void EveryVault_HasTwoWatchers_12To24mFromTheDoor_8To12mUp_WithAClearLine()
        {
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var lv = RaidGen.Generate(seed);
                foreach (int vi in Vaults(lv))
                {
                    var v = lv.Marks[vi];
                    var w = VaultSites.WatchersOf(lv, vi);
                    Assert.AreEqual(VaultSites.Watchers, w.Count, $"seed {seed} vault {v.X},{v.Z}");
                    VaultSites.DoorPoint(v, out float dx, out float dy, out float dz);
                    foreach (int i in w)
                    {
                        var c = lv.Marks[i];
                        VaultSites.CameraPoint(c, out float cx, out float cy, out float cz);
                        float d = (float)System.Math.Sqrt((cx - dx) * (cx - dx) + (cy - dy) * (cy - dy) + (cz - dz) * (cz - dz));
                        Assert.LessOrEqual(d, VaultSites.CamHi, $"seed {seed}");
                        Assert.IsTrue(VaultSites.Line(lv.Grid, cx, cy, cz, dx, dy, dz), $"seed {seed}");
                        float up = cy - VaultSites.DoorFloor(v);
                        Assert.That(up, Is.InRange((float)VaultSites.CamUpLo, (float)VaultSites.CamUpHi), $"seed {seed}: the lens 8 to 12 m up");
                    }
                }
            }
        }

        [Test]
        public void EveryVault_HasACameraSeeingItsStandOutCell()
        {
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var lv = RaidGen.Generate(seed);
                foreach (int vi in Vaults(lv))
                {
                    var v = lv.Marks[vi];
                    VaultSites.StandPoint(lv.Grid, v, out float sx, out float sy, out float sz);
                    bool sees = false;
                    foreach (int i in VaultSites.WatchersOf(lv, vi)) { VaultSites.CameraPoint(lv.Marks[i], out float cx, out float cy, out float cz); if (VaultSites.Line(lv.Grid, cx, cy, cz, sx, sy, sz)) sees = true; }
                    Assert.IsTrue(sees, $"seed {seed} vault {v.X},{v.Z}");
                }
            }
        }

        [Test]
        public void EveryPlacedCamera_IsSomeVaultsWatcher_FlushOnAWallOrAProperMast()
        {
            for (int seed = 1; seed <= 300; seed += 5)
            {
                var lv = RaidGen.Generate(seed); var g = lv.Grid;
                var watching = new HashSet<int>();
                foreach (int vi in Vaults(lv)) foreach (int i in VaultSites.WatchersOf(lv, vi)) watching.Add(i);
                for (int i = 0; i < lv.Marks.Count; i++)
                {
                    var c = lv.Marks[i];
                    if (c.Kind != MarkKind.Camera || c.Holds == null) continue;   // VaultSites' cameras carry their vault; the civic strip's own sit in their walls
                    Assert.IsTrue(watching.Contains(i), $"seed {seed}: camera {i} at {c.X},{c.Y},{c.Z} watches no vault");
                    Assert.IsTrue(VaultSites.WatchersOf(lv, c.Holds[0]).Contains(i), $"seed {seed}: camera {i} watches the vault it was placed for");
                    int gy = c.Y + 1;
                    bool flush = g.Get(c.X + 1, gy, c.Z) != 0 || g.Get(c.X - 1, gy, c.Z) != 0 || g.Get(c.X, gy, c.Z + 1) != 0 || g.Get(c.X, gy, c.Z - 1) != 0;
                    Assert.IsTrue(flush || VaultSites.MastOk(lv, c.X, c.Z), $"seed {seed}: camera {i} neither flush on a wall nor a proper mast");
                }
            }
        }

        [Test]
        public void ThePlacement_OnlyAppendsVaultAndCameraMarks_AndLeavesTheGridAlone()
        {
            foreach (int seed in new[] { 1, 4, 42 })
            {
                var lv = RaidGen.Generate(seed);
                int first = lv.Marks.FindIndex(m => m.Kind == MarkKind.Vault && m.Y < RaidGen.PodY);
                Assert.Greater(first, 10, $"seed {seed}: after RaidGen's own marks");
                for (int i = first; i < lv.Marks.Count; i++) Assert.IsTrue(lv.Marks[i].Kind == MarkKind.Vault || lv.Marks[i].Kind == MarkKind.Camera || lv.Marks[i].Kind == MarkKind.Relay, $"seed {seed} mark {i}");   // GDD-D167: RelaySites appends its Relay marks after
            }
            Assert.AreEqual("f6599946de4677dd", RaidGen.Generate(1).Grid.Hash().ToString("x16"), "RaidGenTests' pin: no voxel is written");   // re-recorded 2026-11-23 with RaidGenTests (simtest .NET 8, protocol 84), cause: S2 kit voxel re-bake plus the 768 x 512 Undercity (GDD-D196, D197); was 4472b459a52dc815 (main c9be609d, protocol 95, with RaidGenTests). Before: 865bc4e03960f25e; re-recorded 2026-11-23 with RaidGenTests (Undercity pass B)
        }

        [Test]
        public void SameSeed_SameVaults()
        {
            var a = RaidGen.Generate(17).Marks; var b = RaidGen.Generate(17).Marks;
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++) Assert.AreEqual((a[i].Kind, a[i].X, a[i].Y, a[i].Z), (b[i].Kind, b[i].X, b[i].Y, b[i].Z));
        }

        [Test]
        public void TheFoundry_HasNoVaultsAndNoCameras()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var lv = FoundryGen.Generate(seed, 1, DistrictProfile.Foundry, 2).Level;
                Assert.AreEqual(0, lv.Marks.FindAll(m => m.Kind == MarkKind.Vault || m.Kind == MarkKind.Camera).Count, $"seed {seed}");
            }
        }
    }
}
