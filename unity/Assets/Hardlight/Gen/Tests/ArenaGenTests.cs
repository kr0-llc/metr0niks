using NUnit.Framework;

namespace Hardlight.Gen.Tests
{
    // The Lab's Arena district (TDD-D46, Lab redesign L1): engine-free checks of what ArenaGen draws. The checks that need the sim
    // (a raid runs on it, a sniper perches, the deck falls, RaidSpec refuses it) are in Tests/Lab/LabArenaTests.cs: this assembly sees Gen only.
    public class ArenaGenTests
    {
        [Test]
        public void Arena_IsDeterministic()
        {
            Assert.That(ArenaGen.Generate(7).Level.Grid.Hash(), Is.EqualTo(ArenaGen.Generate(7).Level.Grid.Hash()));
            Assert.That(ArenaGen.Generate(7).Roofs, Is.EqualTo(ArenaGen.Generate(7).Roofs));
        }

        [Test]
        public void Arena_FillsWhatTheSimReads()
        {
            var a = ArenaGen.Generate(4); var lv = a.Level; var g = lv.Grid;
            Assert.That(lv.Profile, Is.EqualTo(ProfileId.Arena));
            Assert.That(lv.Mission, Is.Null);
            Assert.That(lv.Route.Length, Is.EqualTo(3), "insertion, the turn, the end");
            Assert.That(g.InBounds(lv.Extract[0], 1, lv.Extract[2]), Is.True, "the Extract is inside the map");
            Assert.That(lv.ExtractR, Is.GreaterThan(0));
            Assert.That(lv.Pockets.Count, Is.EqualTo(2));
            Assert.That(lv.Decks.Count, Is.EqualTo(1));
            Assert.That(lv.Spans.Count, Is.EqualTo(lv.Decks[0].SpanN));
            Assert.That(lv.Props.Count, Is.GreaterThanOrEqualTo(12));
            Assert.That(a.Buildings.Count, Is.EqualTo(4));
            foreach (int h in a.Roofs) Assert.That(h, Is.InRange(10, 24));
        }

        [Test]
        public void Arena_RoofsAreFlatAndSolid()
        {
            var a = ArenaGen.Generate(4); var g = a.Level.Grid;
            for (int i = 0; i < a.Buildings.Count; i++)
            {
                var b = a.Buildings[i]; int top = a.Roofs[i];   // metres over the floor: the top cell is grid row top (row 0 is the floor)
                for (int z = b.Z0; z < b.Z1; z++)
                    for (int x = b.X0; x < b.X1; x++)
                    {
                        Assert.That(g.Get(x, top, z), Is.Not.EqualTo(0), $"building {i} roof at {x},{z}");
                        Assert.That(g.Get(x, top + 1, z), Is.EqualTo(0), $"building {i} has something on its roof at {x},{z}");
                    }
            }
        }

        [Test]
        public void Arena_PropsAreSolidAndOffTheBuildings()
        {
            var a = ArenaGen.Generate(4); var lv = a.Level;
            foreach (var p in lv.Props)
            {
                Assert.That(lv.Grid.Get(p.X, 1, p.Z), Is.Not.EqualTo(0), p.Kind.ToString());
                Assert.That(p.Kind, Is.Not.EqualTo(PropKind.Board), "no poster boards: propaganda is the Undercity's");
                var r = new Rect2(p.X, p.Z, p.X + p.W, p.Z + p.D);
                foreach (var b in a.Buildings) Assert.That(r.Overlaps(b), Is.False);
            }
        }

        [Test]
        public void Arena_MechWalksFromTheInsertionToTheEndAndThePockets()
        {
            var lv = ArenaGen.Generate(4).Level; var g = lv.Grid;
            var seen = FoundryGen.Walk(g, lv.Route[0], RaidGen.Clear, RaidGen.Foot, RaidGen.MaxDrop);
            Assert.That(seen[g.Index(lv.Extract[0], 1, lv.Extract[2])], Is.True, "the end");
            foreach (var p in lv.Pockets) Assert.That(seen[g.Index(p.X, 1, p.Z)], Is.True, $"pocket {p.X},{p.Z}");
            Assert.That(seen[g.Index(77, 1, 80)], Is.True, "under the deck");
        }

        [Test]
        public void Arena_RouteLegsRunClear()
        {
            // the autopilot walks the Route leg by leg: every leg is open floor a mech's width either side (the first cut ran into a building)
            foreach (int seed in new[] { 1, 4, 7, 42 })
            {
                var lv = ArenaGen.Generate(seed).Level; var g = lv.Grid;
                for (int k = 0; k + 1 < lv.Route.Length; k++)
                {
                    var a = lv.Route[k]; var b = lv.Route[k + 1];
                    float dx = b[0] - a[0], dz = b[2] - a[2], len = (float)System.Math.Sqrt(dx * dx + dz * dz);
                    for (float t = 0; t <= len; t += 0.5f)
                    {
                        float x = a[0] + dx * t / len, z = a[2] + dz * t / len;
                        for (int oz = -2; oz <= 2; oz++)
                            for (int ox = -2; ox <= 2; ox++)
                                for (int y = 1; y <= 7; y++)
                                    Assert.That(g.Get((int)System.Math.Floor(x) + ox, y, (int)System.Math.Floor(z) + oz), Is.EqualTo(0), $"seed {seed} leg {k} blocked near {x:0},{z:0}");
                    }
                }
            }
        }
    }
}
