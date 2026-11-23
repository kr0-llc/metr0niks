using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Hardlight.Gen.Tests
{
    // GDD-D167 and GDD-D180: RelaySites places the Uplink relays of every alert tier on the Undercity, on its own stream. One rule per test, seeds 1
    // to 60 (the 1,000-seed sweep with the runtime nav is HardlightRelaySitesNavTests, in Hardlight.Tests: Gen cannot see the sim); the spread
    // tests read seeds 1 to 300 through light records (the grids are not kept). A rule a relax level lifts is checked at that level's numbers.
    public class RelaySitesTests
    {
        const int Seeds = 60, Wide = 300;
        static readonly int[] Alerts = { 1, 2, 3 };
        static readonly Dictionary<int, RaidLevel> cache = new Dictionary<int, RaidLevel>();
        static RaidLevel Lv(int seed) { if (!cache.TryGetValue(seed, out var lv)) { lv = RaidGen.Generate(seed); cache[seed] = lv; } return lv; }

        // What the spread tests need of a district, without its grid.
        sealed class Rec { public int Seed, PodX; public int[] Extract; public List<Mark> Marks; public bool PodiumOk; }
        static List<Rec> wide;
        static List<Rec> Wide300()
        {
            if (wide != null) return wide;
            var l = new List<Rec>();
            for (int seed = 1; seed <= Wide; seed++)
            {
                var lv = RaidGen.Generate(seed);
                l.Add(new Rec { Seed = seed, PodX = lv.PodX, Extract = lv.Extract, Marks = new List<Mark>(lv.Marks), PodiumOk = RelaySites.PodiumReachesTerminal(lv) });
            }
            return wide = l;
        }

        static List<Mark> At(Rec r, int alert) { var l = new List<Mark>(); foreach (var m in r.Marks) if (RelaySites.InTier(m, alert)) l.Add(m); return l; }
        static int Relax(List<Mark> rs) { int r = 0; foreach (var m in rs) r = Math.Max(r, RelaySites.RelaxOf(m)); return r; }
        static float D(int ax, int az, int bx, int bz) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));
        static float Around(int[] t, Mark a, Mark b)
        {
            double d = Math.Abs(Math.Atan2(a.Z - t[2], a.X - t[0]) - Math.Atan2(b.Z - t[2], b.X - t[0]));
            if (d > Math.PI) d = 2 * Math.PI - d;
            return (float)(d * 180 / Math.PI);
        }
        static int QuarterOf(int[] t, Mark m)
        {
            float dx = m.X - t[0], dz = m.Z - t[2];
            if (-dx >= Math.Abs(dz)) return 0;
            if (dx >= Math.Abs(dz)) return 2;
            return dz > 0 ? 1 : 3;
        }
        // The tier's numbers at a relax level (GDD-D180 (6)).
        static (float apart, float angle) Spread(int alert, int relax) =>
            alert >= 3 ? (relax >= 2 ? RelaySites.Apart3Relaxed : RelaySites.Apart3, relax >= 2 ? RelaySites.Angle3Relaxed : RelaySites.Angle3)
                       : (relax >= 2 ? RelaySites.ApartRelaxed : RelaySites.Apart, relax >= 2 ? RelaySites.AngleRelaxed : RelaySites.Angle);

        [Test]
        public void EveryTier_PlacesItsCount()
        {
            var shortOnes = new List<string>(); var relax = new int[RelaySites.Relaxes + 1];
            for (int seed = 1; seed <= Seeds; seed++)
                foreach (int a in Alerts)
                {
                    var rs = RelaySites.At(Lv(seed), a);
                    if (rs.Count != RelaySites.CountOf(RelaySites.TierOf(a))) shortOnes.Add($"{seed}@{a}:{rs.Count}");
                    if (rs.Count > 0) relax[Relax(rs)]++;
                }
            TestContext.WriteLine("relax levels (tier placements): " + string.Join(", ", relax));
            Assert.IsEmpty(shortOnes, "short tiers");
        }

        // GDD-D180 (6): nine in ten tiers place without relaxing anything (relax level 0), on seeds 1 to 300.
        [Test, Timeout(1800000)]
        public void NineInTenTiers_PlaceWithoutRelaxing()
        {
            foreach (int a in Alerts)
            {
                int strict = 0, total = 0; var shortOnes = new List<string>(); var relax = new int[RelaySites.Relaxes + 1];
                foreach (var r in Wide300())
                {
                    var rs = At(r, a); total++;
                    if (rs.Count != RelaySites.CountOf(RelaySites.TierOf(a))) { shortOnes.Add($"{r.Seed}:{rs.Count}"); continue; }
                    relax[Relax(rs)]++;
                    if (Relax(rs) == 0) strict++;
                }
                TestContext.WriteLine($"alert {a}: relax levels {string.Join(", ", relax)}; strict {strict} of {total}; short: {string.Join(" ", shortOnes)}");
                Assert.GreaterOrEqual(strict, total * 9 / 10, $"alert {a}: at least 90% of seeds place without relaxing");
            }
        }

        [Test]
        public void Alert1_NeverHasARoof()
        {
            for (int seed = 1; seed <= Seeds; seed++)
                foreach (var m in RelaySites.At(Lv(seed), 1)) Assert.AreNotEqual(RelayKind.Roof, RelaySites.KindOf(m), $"seed {seed}");
        }

        [Test]
        public void Alerts1And2_OneOnTheInsertionQuarter_TheOtherAcrossTheTerminal()
        {
            int held = 0, total = 0;
            for (int seed = 1; seed <= Seeds; seed++)
                foreach (int a in new[] { 1, 2 })
                {
                    var lv = Lv(seed); var rs = RelaySites.At(lv, a);
                    if (rs.Count < 2) continue;
                    total++;
                    int rx = Relax(rs);
                    var (apart, angle) = Spread(a, rx);
                    Assert.GreaterOrEqual(Around(lv.Extract, rs[0], rs[1]), angle - 0.01f, $"seed {seed} alert {a}: round the terminal");
                    Assert.GreaterOrEqual(D(rs[0].X, rs[0].Z, rs[1].X, rs[1].Z), apart, $"seed {seed} alert {a}: apart");
                    if (rx >= 5) continue;   // the last relax drops the insertion-side rule
                    Assert.IsTrue(QuarterOf(lv.Extract, rs[0]) == 0 || QuarterOf(lv.Extract, rs[1]) == 0, $"seed {seed} alert {a}: one on the insertion's quarter");
                    held++;
                }
            Assert.GreaterOrEqual(held, total * 9 / 10, "nine in ten keep the insertion-side rule");
        }

        [Test]
        public void Alert3_EveryPairIs90DegreesAnd120mApart()
        {
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var lv = Lv(seed); var rs = RelaySites.At(lv, 3);
                var (apart, angle) = Spread(3, Relax(rs));
                for (int i = 0; i < rs.Count; i++)
                    for (int j = i + 1; j < rs.Count; j++)
                    {
                        Assert.GreaterOrEqual(D(rs[i].X, rs[i].Z, rs[j].X, rs[j].Z), apart, $"seed {seed}: apart");
                        Assert.GreaterOrEqual(Around(lv.Extract, rs[i], rs[j]), angle - 0.01f, $"seed {seed}: round the terminal");
                    }
            }
            Assert.AreEqual(120, RelaySites.Apart3, "twice the 60 m at which a relay's guards take their posts (HardlightRelayTests pins it to RelayTune.PostR)");
        }

        [Test]
        public void NoRelayInTheUplinkArea_NorByTheInsertion()
        {
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var lv = Lv(seed);
                foreach (var m in lv.Marks)
                {
                    if (m.Kind != MarkKind.Relay) continue;
                    float dT = D(m.X, m.Z, lv.Extract[0], lv.Extract[2]);
                    int rx = RelaySites.RelaxOf(m);
                    Assert.GreaterOrEqual(dT, rx >= 4 ? RelaySites.NearTRelaxed : RelaySites.NearT, $"seed {seed}: 90 m from the terminal (75 relaxed)");
                    Assert.Greater(dT, RaidGen.ClearR, $"seed {seed}: never inside the clear disc");
                    Assert.GreaterOrEqual(D(m.X, m.Z, lv.Route[0][0], lv.Route[0][2]), RelaySites.InsertApart, $"seed {seed}: 60 m from the insertion");
                    Assert.GreaterOrEqual(m.X, RelaySites.EdgeIn, $"seed {seed}: inside the west edge");
                    Assert.GreaterOrEqual(m.Z, RelaySites.EdgeIn, $"seed {seed}: inside the south edge");
                    Assert.LessOrEqual(m.X, lv.Grid.W - 1 - RelaySites.EdgeIn, $"seed {seed}: inside the east edge");
                    Assert.LessOrEqual(m.Z, lv.Grid.D - 1 - RelaySites.EdgeIn, $"seed {seed}: inside the north edge");
                }
            }
        }

        // GDD-D180 (1): the wider pool is used: over seeds 1 to 300 relays stand west of the podium (D167's ring never left it).
        [Test, Timeout(1800000)]
        public void RelaysReachBeyondThePodium()
        {
            int west = 0, relays = 0, far = 0;
            foreach (var r in Wide300())
                foreach (var m in r.Marks)
                {
                    if (m.Kind != MarkKind.Relay) continue;
                    relays++;
                    if (m.X < r.PodX) west++;
                    if (D(m.X, m.Z, r.Extract[0], r.Extract[2]) > 130f) far++;
                }
            TestContext.WriteLine($"{west} of {relays} relay marks west of PodX, {far} more than 130 m from the terminal (seeds 1 to {Wide})");
            Assert.Greater(west, 0, "some relays stand west of the podium");
            Assert.Greater(far, 0, "some relays stand beyond D167's 130 m ring");
        }

        [Test]
        public void DistanceAndOffRoute_HoldBelowTheirRelax()
        {
            for (int seed = 1; seed <= Seeds; seed++)
                foreach (int a in Alerts)
                {
                    var lv = Lv(seed);
                    int rx = Relax(RelaySites.At(lv, a));
                    foreach (var m in RelaySites.At(lv, a))
                    {
                        float dT = D(m.X, m.Z, lv.Extract[0], lv.Extract[2]), off = VaultSites.OffRoute(lv, m.X + 0.5f, m.Z + 0.5f);
                        Assert.GreaterOrEqual(dT, rx >= 4 ? RelaySites.NearTRelaxed : RelaySites.NearT, $"seed {seed} alert {a}");
                        Assert.GreaterOrEqual(off, rx >= 3 ? RelaySites.OffRelaxed : RelaySites.OffLo, $"seed {seed} alert {a}");
                    }
                }
        }

        [Test]
        public void RelaysStandOfDistinctKinds_StreetMayRepeat()
        {
            int streets = 0;
            for (int seed = 1; seed <= Seeds; seed++)
                foreach (int a in Alerts)
                {
                    var rs = RelaySites.At(Lv(seed), a);
                    for (int i = 0; i < rs.Count; i++)
                    {
                        if (RelaySites.KindOf(rs[i]) == RelayKind.Street) streets++;
                        for (int j = i + 1; j < rs.Count; j++)
                            if (RelaySites.KindOf(rs[i]) != RelayKind.Street) Assert.AreNotEqual(RelaySites.KindOf(rs[i]), RelaySites.KindOf(rs[j]), $"seed {seed} alert {a}: one pocket, one under, one perch at most");
                    }
                }
            TestContext.WriteLine($"{streets} street relay placements on seeds 1 to {Seeds}");
            Assert.Greater(streets, 0, "street spots are placed");
        }

        [Test]
        public void TheAngleTest_IsExactInIntegers_AndAgreesWithTheCosine()
        {
            var lv = new RaidLevel { Extract = new[] { 0, 0, 0 } };
            // exact limits: 90 degrees (dot 0), 120 degrees ((-1,0) vs (-1, sqrt3) has no integer form, so a 3-4-5 style pair near the edge) and 70
            Assert.IsTrue(RelaySites.AroundAtLeast(lv, 10, 0, 0, 10, 90), "exactly 90 passes 90");
            Assert.IsFalse(RelaySites.AroundAtLeast(lv, 10, 0, 1, 10, 90), "a hair under 90 fails");
            Assert.IsTrue(RelaySites.AroundAtLeast(lv, 10, 0, -10, 0, 120), "180 passes 120");
            Assert.IsFalse(RelaySites.AroundAtLeast(lv, 10, 0, -4, 10, 120), "under 120 fails");
            Assert.IsTrue(RelaySites.AroundAtLeast(lv, 100, 0, -50, 87, 120), "about 120 passes (cos -0.4998 would fail; -0.5006 passes)");
            Assert.IsFalse(RelaySites.AroundAtLeast(lv, 0, 0, 5, 5, 90), "the terminal itself never counts");
            var rng = new System.Random(7);
            for (int i = 0; i < 2000; i++)
            {
                int ax = rng.Next(-300, 300), az = rng.Next(-300, 300), bx = rng.Next(-300, 300), bz = rng.Next(-300, 300);
                if (ax == 0 && az == 0 || bx == 0 && bz == 0) continue;
                double d = Math.Abs(Math.Atan2(az, ax) - Math.Atan2(bz, bx)); if (d > Math.PI) d = 2 * Math.PI - d; d *= 180 / Math.PI;
                foreach (int deg in new[] { 70, 90, 120 })
                    if (Math.Abs(d - deg) > 0.01) Assert.AreEqual(d >= deg, RelaySites.AroundAtLeast(lv, ax, az, bx, bz, deg), $"{deg}: {ax},{az} {bx},{bz} at {d}");
            }
        }

        [Test]
        public void ThePodiumWalk_ReachesTheTerminal_OnSeeds1To300()
        {
            foreach (var r in Wide300())   // read with the spread tests' light records: one generation per seed
                Assert.IsTrue(r.PodiumOk, $"seed {r.Seed}: the loop cap would pass everything");
        }

        [Test]
        public void ARelayCellTwoTiersShare_KeepsTheLooserRelax_AndEveryTierStillHoldsItsSpread()
        {
            int shared = 0;
            foreach (var r in Wide300())
            {
                foreach (var m in r.Marks)
                {
                    if (m.Kind != MarkKind.Relay) continue;
                    if ((m.Holds[0] & (m.Holds[0] - 1)) != 0) shared++;
                    Assert.LessOrEqual(RelaySites.RelaxOf(m), RelaySites.Relaxes, $"seed {r.Seed}");
                }
                foreach (int a in Alerts)
                {
                    var rs = At(r, a); if (rs.Count < 2) continue;
                    var (apart, angle) = Spread(a, Relax(rs));   // Relax(rs) is the max over the tier: the looser level a shared cell carries
                    for (int i = 0; i < rs.Count; i++)
                        for (int j = i + 1; j < rs.Count; j++)
                        {
                            Assert.GreaterOrEqual(D(rs[i].X, rs[i].Z, rs[j].X, rs[j].Z), apart - 0.5f, $"seed {r.Seed} alert {a}");
                            Assert.GreaterOrEqual(Around(r.Extract, rs[i], rs[j]), angle - 0.01f, $"seed {r.Seed} alert {a}");
                        }
                }
            }
            TestContext.WriteLine($"{shared} relay marks shared by two tiers on seeds 1 to {Wide}");
        }

        [Test]
        public void RelaysKeepAwayFromVaultDoors()
        {
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var lv = Lv(seed);
                foreach (var m in lv.Marks)
                {
                    if (m.Kind != MarkKind.Relay) continue;
                    foreach (var v in lv.Marks)
                    {
                        if (v.Kind != MarkKind.Vault) continue;
                        float d = D(m.X, m.Z, v.X, v.Z);
                        Assert.GreaterOrEqual(d, RelaySites.VaultApart, $"seed {seed}: 12 m from any vault door");
                        if (v.Y >= RaidGen.PodY) Assert.GreaterOrEqual(d, RelaySites.PodVaultApart, $"seed {seed}: 70 m from the podium vault's door");
                    }
                }
            }
        }

        [Test]
        public void TheLoop_StaysUnderItsCap()
        {
            for (int seed = 1; seed <= 20; seed++)
                foreach (int a in Alerts)
                {
                    var lv = Lv(seed); var rs = RelaySites.At(lv, a);
                    if (rs.Count < 2) continue;
                    long loop = RelaySites.LoopMetres(lv, rs);
                    Assert.LessOrEqual(loop, Relax(rs) >= 1 ? RelaySites.LoopCapRelaxed : RelaySites.LoopCap, $"seed {seed} alert {a}");
                }
        }

        [Test]
        public void EveryRelay_HasAChainOfThreeFallbacks()
        {
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var lv = Lv(seed);
                foreach (var m in lv.Marks)
                {
                    if (m.Kind != MarkKind.Relay) continue;
                    for (int k = 0; k < RelaySites.Fallbacks; k++)
                    {
                        Assert.IsTrue(RelaySites.Fallback(m, k, out int x, out int y, out int z), $"seed {seed}: fallback {k}");
                        Assert.LessOrEqual(D(x, z, m.X, m.Z), RelaySites.FallbackR[k], $"seed {seed}: fallback {k} within its ring");
                        Assert.GreaterOrEqual(D(x, z, lv.Extract[0], lv.Extract[2]), RelaySites.FallbackFromT, $"seed {seed}: outside the wave-5 drop ring");
                        Assert.GreaterOrEqual(VaultSites.OffRoute(lv, x + 0.5f, z + 0.5f), RelaySites.FallbackOffRoute, $"seed {seed}: off the Route");
                        foreach (var v in lv.Marks) if (v.Kind == MarkKind.Vault) Assert.GreaterOrEqual(D(x, z, v.X, v.Z), RelaySites.VaultApart, $"seed {seed}: clear of vault doors");
                        Assert.AreNotEqual(0, lv.Grid.Get(x, y - 1, z), $"seed {seed}: a floor under fallback {k}");
                    }
                }
            }
        }

        [Test]
        public void ARoofRelay_IsReachedByOneJetFromItsCell()
        {
            int roofs = 0; float peak = RelaySites.JetPeak() - RelaySites.GenMargin;
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var lv = Lv(seed);
                foreach (var m in lv.Marks)
                {
                    if (m.Kind != MarkKind.Relay || RelaySites.KindOf(m) != RelayKind.Roof) continue;
                    roofs++;
                    Assert.IsTrue(RelaySites.HasJet(m, out int jx, out int jy, out int jz), $"seed {seed}");
                    int rise = RelaySites.Floor(m) - jy;
                    Assert.That(rise, Is.InRange(RelaySites.RiseLo, (int)peak), $"seed {seed}: one jet up");
                    Assert.LessOrEqual(D(jx, jz, m.X, m.Z), RelaySites.JetReach, $"seed {seed}");
                    Assert.IsTrue(RelaySites.JetClear(lv.Grid, jx, jy, jz, m.X, RelaySites.Floor(m), m.Z), $"seed {seed}: a clear column and line");
                }
            }
            TestContext.WriteLine($"{roofs} roof relays on seeds 1 to {Seeds}");
            Assert.Greater(roofs, 0, "the uplink area has jet-only perches");
        }

        [Test]
        public void Placement_WritesNoVoxel_AndIsTheSameEveryTime()
        {
            for (int seed = 1; seed <= 5; seed++)
            {
                var a = RaidGen.Generate(seed); ulong before = a.Grid.Hash();
                RelaySites.Place(a);
                Assert.AreEqual(before, a.Grid.Hash(), $"seed {seed}: no voxel written");
                var b = RaidGen.Generate(seed);
                var ra = RelaySites.At(Lv(seed), 3); var rb = RelaySites.At(b, 3);
                Assert.AreEqual(ra.Count, rb.Count);
                for (int i = 0; i < ra.Count; i++) Assert.AreEqual((ra[i].X, ra[i].Y, ra[i].Z), (rb[i].X, rb[i].Y, rb[i].Z), $"seed {seed}");
            }
        }

        // AH-12 and relays build audit EX-5: with every deck span and prop down, how many relays lose their spot and all three fallbacks (the chain
        // would count them spliced). Fallbacks prefer the street (Ground) and then a building or the podium, so this stays near zero.
        [Test, Category("Slow"), Timeout(1200000)]
        public void EverySpanDown_CutsAlmostNoChain()
        {
            int relays = 0, cut = 0; var cutAt = new List<string>();
            for (int seed = 1; seed <= 1000; seed++)
            {
                var lv = RaidGen.Generate(seed);
                foreach (var m in lv.Marks)
                {
                    if (m.Kind != MarkKind.Relay) continue;
                    relays++;
                    bool gone = RelaySites.FloorClass(lv, m.X, RelaySites.Floor(m), m.Z) == 2;
                    for (int k = 0; k < RelaySites.Fallbacks && gone; k++)
                        if (RelaySites.Fallback(m, k, out int x, out int y, out int z) && RelaySites.FloorClass(lv, x, y, z) != 2) gone = false;
                    if (gone) { cut++; cutAt.Add($"{seed}:{m.X},{m.Z}"); }
                }
            }
            TestContext.WriteLine($"{cut} of {relays} relays fully cut with every span and prop down: " + string.Join(" ", cutAt));
            Assert.LessOrEqual(cut, relays / 200, "at most 1 in 200");
        }

        [Test]
        public void TheFoundry_HasNoRelays()
        {
            foreach (int seed in new[] { 4242, 7, 19 })
                Assert.IsFalse(FoundryGen.Generate(seed).Level.Marks.Exists(m => m.Kind == MarkKind.Relay), $"seed {seed}");
        }
    }
}
