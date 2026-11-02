using System.Diagnostics;
using Metr0niks.RaidLab;
using NUnit.Framework;

namespace Metr0niks.MetroLab.Tests
{
    // Metro Lab settings, presets and palette (plan step 1), one rule per test.
    public class MetroSettingsTests
    {
        static readonly int[] Seeds = { 1, 2, 3, 4, 5, 6, 7, 8, 42, 1234 };

        [Test]
        public void SettingsString_RoundTrips_ForEveryPreset()
        {
            for (int i = 0; i < MetroSettings.PresetNames.Length; i++)
            {
                var s = MetroSettings.Preset(i, 77);
                Assert.AreEqual(s, MetroSettings.Parse(s.ToString()), MetroSettings.PresetNames[i]);
            }
        }

        [Test]
        public void SettingsString_IsSeedPlusOnlyTheKnobsThatDifferFromDefault()
        {
            Assert.AreEqual("seed=9", MetroSettings.Default(9).ToString());
            var s = MetroSettings.Default(9); s.Trams = 3;
            Assert.AreEqual("seed=9;trams=3", s.ToString());
        }

        [Test]
        public void Parse_ClampsOutOfRangeKnobs_AndSkipsUnknownKeys()
        {
            var s = MetroSettings.Parse("seed=5;length=99999;trams=-4;nonsense=3;lotmin=48;lotmax=16");
            Assert.AreEqual(5, s.Seed);
            Assert.AreEqual(6144, s.Length);
            Assert.AreEqual(0, s.Trams);
            Assert.GreaterOrEqual(s.LotMax, s.LotMin);
        }

        [TestCase(1, 0x024ab7d0025c3dadUL)]
        [TestCase(4, 0x3c4966bbd7d1aa07UL)]
        [TestCase(42, 0xb87ee240437fca31UL)]
        public void Legacy_GivesTodaysPlanHash(int seed, ulong golden) =>
            Assert.AreEqual(golden, MetroPlan.Generate(MetroSettings.Legacy(seed)).PlanHash());

        [Test]
        public void NonLegacySettings_MixIntoThePlanHash()
        {
            var s = MetroSettings.Legacy(4); s.Tags = 51;   // a knob that changes no geometry
            Assert.AreNotEqual(MetroPlan.Generate(MetroSettings.Legacy(4)).PlanHash(), MetroPlan.Generate(s).PlanHash());
        }

        [Test]
        public void EveryPreset_Generates_OnTheTenSeeds()
        {
            for (int i = 0; i < MetroSettings.PresetNames.Length; i++)
                foreach (int seed in Seeds)
                    Assert.DoesNotThrow(() => MetroPlan.Generate(MetroSettings.Preset(i, seed)), $"{MetroSettings.PresetNames[i]} seed {seed}");
        }

        [TestCase(1280, 1280)] [TestCase(2048, 2048)] [TestCase(3072, 2048)] [TestCase(6144, 2304)]
        public void CitySize_SetsTheLengthAndWidth(int l, int w)
        {
            var s = MetroSettings.Legacy(4); s.Length = l; s.Width = w;
            var p = MetroPlan.Generate(s);
            Assert.AreEqual((l, w), (p.SizeX, p.SizeZ));
            Assert.AreEqual(l / 8 * (w / 8), p.Kind.Length);
            Assert.IsTrue(p.Plaza.CX - Plaza.Zone >= 0 && p.Plaza.CX + Plaza.Zone <= l, "the plaza ring fits");
            if (l > 1536) Assert.That(p.Plaza.CX, Is.InRange(l / 3, 2 * l / 3), "one capital, in the middle third");
        }

        [Test]
        public void DistrictSites_Zero_PlacesNone()
        {
            var s = MetroSettings.Legacy(4); s.Districts = 0;
            Assert.AreEqual(0, MetroPlan.Generate(s).Districts.Count);
        }

        [Test]
        public void InterchangeOff_LeavesNoDeckCells()
        {
            var s = MetroSettings.Legacy(4); s.Interchange = 0;
            foreach (var k in MetroPlan.Generate(s).Kind) Assert.AreNotEqual((byte)CellKind.Deck, k);
        }

        [Test]
        public void TowerChanceZero_PlacesNoOrdinaryTowers()
        {
            var s = MetroSettings.Legacy(4); s.TowerChance = 0;
            Assert.IsFalse(MetroPlan.Generate(s).Lots.Exists(l => l != null && l.Kind == LotKind.Tower));
        }

        [Test]
        public void FillerHeights_StayUnderTheCoreCap()
        {
            var s = MetroSettings.Legacy(4); s.CoreCap = 240; s.EdgeCap = 32;
            foreach (var l in MetroPlan.Generate(s).Lots)
                if (l != null && l.Kind == LotKind.Filler) Assert.LessOrEqual(l.Roof, 240);
        }

        [Test]
        public void MetroInk_AppendsGovRedAndSodium_AsGlows_AndKeepsInk()
        {
            Assert.AreEqual(0xe0283cU, MetroInk.Rgb[MetroInk.GovRed]);
            Assert.AreEqual(0xff9a2eU, MetroInk.Rgb[MetroInk.Sodium]);
            Assert.IsTrue(MetroInk.Glows(MetroInk.GovRed) && MetroInk.Glows(MetroInk.Sodium));
            for (byte c = 1; c < Ink.Rgb.Length; c++)
            {
                Assert.AreEqual(Ink.Rgb[c], MetroInk.Rgb[c]);
                Assert.AreEqual(Ink.Glows(c), MetroInk.Glows(c));
            }
        }

        // ---- Default goldens, recorded on the first green run of step 4 (2026-11-02) ----

        [TestCase(1, 0xdf6c1980095cf755UL)]
        [TestCase(4, 0xbae6b5ee499dc174UL)]
        [TestCase(42, 0xe0fe347afd4f9768UL)]
        public void Default_PlanHash_MatchesGolden(int seed, ulong golden)
        {
            ulong h = MetroPlan.Generate(MetroSettings.Default(seed)).PlanHash();
            Assert.AreEqual(golden, h, $"got 0x{h:x16}UL");
        }

        [Test]
        public void Default_ChunkHash_JunctionStation_Vm2_MatchesGolden()
        {
            var p = MetroNetworkTests.Plan(4); var j = p.Net.Nodes[p.JunctionStation];
            ulong h = MetroChunks.Chunk(p, j.X / MetroPlan.ChunkM, j.Z / MetroPlan.ChunkM, 2).Hash();
            Assert.AreEqual(0x17d4abfc6ef2bb17UL, h, $"got 0x{h:x16}UL");
        }

        [Test]
        public void Default_ChunkHash_HighwayRamp_Vm2_MatchesGolden()
        {
            var p = MetroNetworkTests.Plan(4); var r = p.Net.Lines.Find(l => l.Kind == NetKind.Ramp).Runs[0];
            ulong h = MetroChunks.Chunk(p, (r.X0 + r.X1) / 2 / MetroPlan.ChunkM, (r.Z0 + r.Z1) / 2 / MetroPlan.ChunkM, 2).Hash();
            Assert.AreEqual(0x45ffef998b49733cUL, h, $"got 0x{h:x16}UL");
        }

        // ---- budget (plan check 9) ----

        static double PlanMs(MetroSettings s)
        {
            MetroPlan.Generate(s);   // warm up
            var sw = Stopwatch.StartNew();
            MetroPlan.Generate(s);
            return sw.Elapsed.TotalMilliseconds;
        }

        [Test]
        public void Plan_Default1536_Within200ms() => Assert.LessOrEqual(PlanMs(MetroSettings.Default(4)), 200);

        [Test]
        public void Plan_Default2560_Within600ms()
        {
            var s = MetroSettings.Default(4); s.Length = 2560; s.Width = 2560;
            Assert.LessOrEqual(PlanMs(s), 600);
        }

        [Test]
        public void Plan_Manhattan_Within1000ms() => Assert.LessOrEqual(PlanMs(MetroSettings.Manhattan(4)), 1000);
    }
}
