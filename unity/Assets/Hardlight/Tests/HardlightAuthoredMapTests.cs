using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Gen.Maps;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // The authored map's validity (design/plans/2026-11-23-authored-maps.md, Validation; Undercity pass C push 1): the one Undercity map
    // parses, its shapes resolve, its lots sit in bounds without overlaps, its slum streets stay clear, and the walk reaches the terminal,
    // every vault and every relay from the insertion. One map, so no seed sweeps.
    public class HardlightAuthoredMapTests
    {
        static MapSpec Spec => AuthoredMap.LoadCached("undercity");

        [Test]
        public void TheUndercityMapParsesAndItsShapesResolve()
        {
            Assert.IsTrue(AuthoredMap.Has("undercity"));
            var s = Spec;
            Assert.AreEqual("undercity", s.Map);
            Assert.AreEqual((RaidGen.L, RaidGen.D, RaidGen.H), (s.L, s.D, s.H));
            Assert.AreEqual(4, s.Bands.Length);
            for (int i = 1; i < 4; i++) Assert.Greater(s.Bands[i], s.Bands[i - 1], "bands rise");
            foreach (var l in s.Lots)
            {
                Assert.IsTrue(UcKitShapes.Provider.TryGet(l.Shape, out var k), l.Shape);
                Assert.AreEqual(k.Hash, KitStamp.Hash(k), l.Shape);
            }
        }

        [Test]
        public void LotsSitInBoundsWithoutOverlaps()
        {
            var s = Spec; var rects = new List<int[]>();
            foreach (var l in s.Lots)
            {
                UcKitShapes.Provider.TryGet(l.Shape, out var k);
                int w = KitStamp.WX(k, l.Rot, l.ScalePct), d = KitStamp.WZ(k, l.Rot, l.ScalePct);
                Assert.That(l.X >= 0 && l.Z >= 0 && l.X + w <= s.L && l.Z + d <= s.D && l.Y + KitStamp.Top(k, l.ScalePct) <= s.H, $"{l.Shape} at {l.X},{l.Z}");
                foreach (var r in rects) Assert.IsFalse(l.X < r[0] + r[2] && r[0] < l.X + w && l.Z < r[1] + r[3] && r[1] < l.Z + d, $"{l.Shape} at {l.X},{l.Z} overlaps a lot at {r[0]},{r[1]}");
                rects.Add(new[] { l.X, l.Z, w, d });
            }
            foreach (var p in s.Prims) Assert.That(p.X >= 0 && p.Z >= 0 && p.X + p.W <= s.L && p.Z + p.D <= s.D && p.Y + p.H <= s.H, $"prim at {p.X},{p.Z}");
        }

        // Streets west of the avenue's kerb: nothing at street level and 12 m of headroom over every cell.
        [Test]
        public void SlumStreetsStayClear()
        {
            var s = Spec; var lv = AuthoredMap.Build(s, UcKitShapes.Provider, 1); var g = lv.Grid;
            int kerb = lv.AvA - 4;
            foreach (var r in s.Streets)
            {
                if (r.Kind != "street" && r.Kind != "plaza") continue;
                for (int z = r.Z; z < r.Z + r.D; z++)
                    for (int x = r.X; x < System.Math.Min(r.X + r.W, kerb); x++)
                    {
                        if (x >= lv.AvA - 4 && x < lv.AvA + 14 && lv.WestRampZ >= 0) continue;
                        for (int y = 1; y <= 12; y++) Assert.AreEqual(0, g.Get(x, y, z), $"{r.Kind} at {x},{z} is built over at y {y}");
                    }
            }
        }

        // The walk (the nav a walker uses) reaches the terminal, every vault door and every relay from the insertion.
        [Test]
        public void TheInsertionReachesTheTerminalTheVaultsAndTheRelays()
        {
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed); var lv = r.Level;
            var goals = new List<int> { r.Nav.NodeAt(r.Mechs[0].X, r.Mechs[0].Y, r.Mechs[0].Z) };
            Assert.GreaterOrEqual(goals[0], 0, "a node at the insertion");
            r.Nav.Flow(r.Flow, goals);
            int t = r.Nav.NodeAt(lv.Extract[0] + 0.5f, lv.Extract[1] + 1, lv.Extract[2] + 0.5f);
            Assert.That(t >= 0 && r.Flow.Dist[t] != int.MaxValue, "the terminal");
            int vaults = 0;
            foreach (var m in lv.Marks)
            {
                if (m.Kind != MarkKind.Vault && m.Kind != MarkKind.Relay) continue;
                if (m.Kind == MarkKind.Vault) vaults++;
                bool ok = false;
                for (int dz = -6; dz <= 6 && !ok; dz += 2)
                    for (int dx = -6; dx <= 6 && !ok; dx += 2)
                    {
                        int n = r.Nav.NodeAt(m.X + dx + 0.5f, m.Y + 1, m.Z + dz + 0.5f);
                        ok = n >= 0 && r.Flow.Dist[n] != int.MaxValue;
                    }
                Assert.IsTrue(ok, $"{m.Kind} at {m.X},{m.Y},{m.Z} is off the walk");
            }
            Assert.AreEqual(4, vaults, "four vaults");
        }

        // The map's own relays are the level's (RelaySites.PlaceAuthored, not the placer), ids are unique, and GDD-D180 holds for every tier.
        [Test]
        public void TheRelaysAreTheMapsAndKeepD180()
        {
            var s = Spec; var lv = AuthoredMap.Build(s, UcKitShapes.Provider, 1);
            Assert.Greater(s.Relays.Count, 0);
            var ids = new HashSet<string>();
            foreach (var r in s.Relays) Assert.IsTrue(r.Id == null || ids.Add(r.Id), $"relay id {r.Id} twice");
            int marks = 0;
            foreach (var m in lv.Marks) if (m.Kind == MarkKind.Relay) marks++;
            Assert.AreEqual(s.Relays.Count, marks);
            foreach (var r in s.Relays) Assert.IsTrue(lv.Marks.Exists(m => m.Kind == MarkKind.Relay && m.X == r.X && m.Z == r.Z), $"relay {r.Id}");
            var bad = RelaySites.Violations(lv);
            Assert.IsEmpty(bad, string.Join("; ", bad));
        }

        [Test]
        public void TheSameMapBuildsTheSameGridForAnySeed()
        {
            var a = AuthoredMap.Build(Spec, UcKitShapes.Provider, 1).Grid.Hash();
            var b = AuthoredMap.Build(Spec, UcKitShapes.Provider, 99).Grid.Hash();
            Assert.AreEqual(a, b);
        }
    }
}
