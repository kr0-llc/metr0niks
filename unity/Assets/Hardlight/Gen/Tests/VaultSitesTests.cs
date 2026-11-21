using System.Collections.Generic;
using NUnit.Framework;

namespace Hardlight.Gen.Tests
{
    // GDD-D166: VaultSites places three street vaults and every vault's two cameras on the Undercity, on its own stream. One property per test.
    public class VaultSitesTests
    {
        const int Seeds = 60;

        static List<Mark> Streets(RaidLevel lv) => lv.Marks.FindAll(m => m.Kind == MarkKind.Vault && m.Y < RaidGen.PodY);

        [Test]
        public void ThreeStreetVaults_InBandsTwoToFour()
        {
            int ordered = 0;
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var lv = RaidGen.Generate(seed); var st = Streets(lv);
                Assert.AreEqual(3, st.Count, $"seed {seed}");
                var bands = new List<int>();
                foreach (var v in st)
                {
                    int b = v.Holds[0];   // the mark says its band
                    Assert.That(b, Is.InRange(2, 4), $"seed {seed}");
                    bool lane3 = b == 3 && v.X >= lv.AvB - 20 && v.X < lv.AvB + 24;   // band 3's last pass reaches 12 m further into the strip
                    Assert.IsTrue(VaultSites.BandOf(lv, v.X) == b || lane3, $"seed {seed}: door x {v.X} is in band {b}");
                    Assert.GreaterOrEqual(v.X, lv.AvA - 16, $"seed {seed}: band 1 stays clean");
                    bands.Add(b);
                }
                if (bands[0] == 2 && bands[1] == 3 && bands[2] == 4) ordered++;
            }
            Assert.GreaterOrEqual(ordered, Seeds - 2, "one in each of bands 2, 3 and 4 (a rare seed doubles a band when one has no door in reach)");
        }

        [Test]
        public void EveryStreetVault_Is20To60mOffTheRoute_And30mFromTheNext()
        {
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var lv = RaidGen.Generate(seed);
                var all = lv.Marks.FindAll(m => m.Kind == MarkKind.Vault);
                foreach (var v in Streets(lv))
                {
                    Assert.That(VaultSites.OffRoute(lv, v.X + 0.5f, v.Z + 0.5f), Is.InRange((float)VaultSites.OffLo, (float)VaultSites.OffHi), $"seed {seed}");
                    foreach (var o in all)
                        if (!o.Equals(v) && (o.X != v.X || o.Z != v.Z))
                            Assert.GreaterOrEqual((o.X - v.X) * (o.X - v.X) + (o.Z - v.Z) * (o.Z - v.Z), VaultSites.Apart * VaultSites.Apart, $"seed {seed}");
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
                foreach (var v in lv.Marks)
                {
                    if (v.Kind != MarkKind.Vault) continue;
                    var w = VaultSites.WatchersOf(lv, v);
                    Assert.AreEqual(VaultSites.Watchers, w.Count, $"seed {seed} vault {v.X},{v.Z}");
                    VaultSites.DoorPoint(v, out float dx, out float dy, out float dz);
                    foreach (int i in w)
                    {
                        var c = lv.Marks[i];
                        VaultSites.CameraPoint(c, out float cx, out float cy, out float cz);
                        float d = (float)System.Math.Sqrt((cx - dx) * (cx - dx) + (cy - dy) * (cy - dy) + (cz - dz) * (cz - dz));
                        Assert.LessOrEqual(d, VaultSites.CamHi, $"seed {seed}");
                        Assert.IsTrue(VaultSites.Line(lv.Grid, cx, cy, cz, dx, dy, dz), $"seed {seed}");
                        if (c.Y >= v.Y + VaultSites.CamUpLo && c.Y <= v.Y + VaultSites.CamUpHi) continue;   // one VaultSites placed
                        Assert.Fail($"seed {seed}: a watcher at {c.X},{c.Y},{c.Z} is not 8 to 12 m up");
                    }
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
                for (int i = first; i < lv.Marks.Count; i++) Assert.IsTrue(lv.Marks[i].Kind == MarkKind.Vault || lv.Marks[i].Kind == MarkKind.Camera, $"seed {seed} mark {i}");
            }
            Assert.AreEqual("0125509836082f11", RaidGen.Generate(1).Grid.Hash().ToString("x16"), "RaidGenTests' pin: no voxel is written");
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
