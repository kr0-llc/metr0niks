using NUnit.Framework;

namespace Hardlight.Gen.Tests
{
    // The Sandbox's Open Arena (kr0 2026-12-02): ArenaGen's flat 300 m variant. Engine-free checks of what it draws; the Arena's own are in ArenaGenTests.
    public class OpenArenaGenTests
    {
        static ArenaLevel Open(int seed, bool cover = true) => ArenaGen.Generate(seed, 1, true, cover);

        [Test]
        public void OpenArena_IsA300MetreSquare()
        {
            var g = Open(4).Level.Grid;
            Assert.That(g.W, Is.EqualTo(300)); Assert.That(g.D, Is.EqualTo(300));
            Assert.That(Open(4).Level.Profile, Is.EqualTo(ProfileId.Arena));
        }

        [Test]
        public void OpenArena_HasNoBuildingsOrDeck()
        {
            var a = Open(4); var g = a.Level.Grid;
            Assert.That(a.Buildings.Count, Is.EqualTo(0));
            Assert.That(a.Level.Decks.Count, Is.EqualTo(0));
            Assert.That(a.Level.Mission, Is.Null);
            foreach (var p in a.Level.Props) Assert.That(p.H, Is.LessThanOrEqualTo(4), "cover stays low: nothing to perch on");
            for (int z = 0; z < g.D; z += 7) for (int x = 0; x < g.W; x += 7) Assert.That(g.Get(x, 6, z), Is.EqualTo(0), $"open air at {x},{z}");
        }

        [Test]
        public void OpenArena_CoverToggleRemovesTheProps()
        {
            Assert.That(Open(4, true).Level.Props.Count, Is.GreaterThan(10));
            Assert.That(Open(4, false).Level.Props.Count, Is.EqualTo(0));
        }

        [Test]
        public void OpenArena_RouteAndExtractAreValid()
        {
            foreach (int seed in new[] { 1, 4, 7, 42 })
            {
                var lv = Open(seed).Level; var g = lv.Grid;
                Assert.That(lv.Route.Length, Is.EqualTo(3));
                Assert.That(g.InBounds(lv.Extract[0], 1, lv.Extract[2]), Is.True);
                var seen = FoundryGen.Walk(g, lv.Route[0], RaidGen.Clear, RaidGen.Foot, RaidGen.MaxDrop);
                Assert.That(seen[g.Index(lv.Extract[0], 1, lv.Extract[2])], Is.True, "the mech walks to the extract");
                foreach (var p in lv.Pockets) Assert.That(seen[g.Index(p.X, 1, p.Z)], Is.True, $"pocket {p.X},{p.Z}");
                for (int k = 0; k + 1 < lv.Route.Length; k++)
                {
                    var a = lv.Route[k]; var b = lv.Route[k + 1];
                    float dx = b[0] - a[0], dz = b[2] - a[2], len = (float)System.Math.Sqrt(dx * dx + dz * dz);
                    for (float t = 0; t <= len; t += 0.5f)
                    {
                        int x = (int)System.Math.Floor(a[0] + dx * t / len), z = (int)System.Math.Floor(a[2] + dz * t / len);
                        for (int oz = -2; oz <= 2; oz++) for (int ox = -2; ox <= 2; ox++) for (int y = 1; y <= 7; y++)
                            Assert.That(g.Get(x + ox, y, z + oz), Is.EqualTo(0), $"seed {seed} leg {k} blocked near {x},{z}");
                    }
                }
            }
        }

        [Test]
        public void OpenArena_IsDeterministicPerSeedAndNotTheClassicArena()
        {
            Assert.That(Open(7).Level.Grid.Hash(), Is.EqualTo(Open(7).Level.Grid.Hash()));
            Assert.That(Open(7).Level.Grid.Hash(), Is.Not.EqualTo(Open(8).Level.Grid.Hash()), "the seed scatters the cover");
            Assert.That(ArenaGen.Generate(7, 1, false, true).Level.Grid.W, Is.EqualTo(ArenaGen.L), "the Arena is untouched");
        }

        [Test]
        public void OpenFlag_MakesTheDefaultGenerateOpen_AndTheClassicStaysDefault()
        {
            Assert.That(ArenaGen.Open, Is.False);
            try { ArenaGen.Open = true; Assert.That(ArenaGen.Generate(3).Level.Grid.W, Is.EqualTo(ArenaGen.OpenSize)); }
            finally { ArenaGen.Open = false; }
            Assert.That(ArenaGen.Generate(3).Level.Grid.W, Is.EqualTo(ArenaGen.L));
        }
    }
}
