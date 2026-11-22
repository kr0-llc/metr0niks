using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Hardlight.Gen.Tests
{
    // GDD-D167: RelaySites places the Uplink relays of every alert tier on the Undercity, on its own stream. One rule per test, seeds 1 to 60 (the
    // 1,000-seed sweep with the runtime nav is HardlightRelaySitesNavTests, in Hardlight.Tests: Gen cannot see the sim). A rule a relax level lifts
    // is checked only on relays placed below that level; the counts of each level are logged.
    public class RelaySitesTests
    {
        const int Seeds = 60;
        static readonly int[] Alerts = { 1, 2, 3 };
        static readonly Dictionary<int, RaidLevel> cache = new Dictionary<int, RaidLevel>();
        static RaidLevel Lv(int seed) { if (!cache.TryGetValue(seed, out var lv)) { lv = RaidGen.Generate(seed); cache[seed] = lv; } return lv; }

        static int Relax(List<Mark> rs) { int r = 0; foreach (var m in rs) r = Math.Max(r, RelaySites.RelaxOf(m)); return r; }
        static float D(int ax, int az, int bx, int bz) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));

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

        [Test]
        public void Alert1_NeverHasARoof()
        {
            for (int seed = 1; seed <= Seeds; seed++)
                foreach (var m in RelaySites.At(Lv(seed), 1)) Assert.AreNotEqual(RelayKind.Roof, RelaySites.KindOf(m), $"seed {seed}");
        }

        [Test]
        public void Alerts1And2_OneOnTheInsertionQuarter_TheOtherANeighbour()
        {
            int held = 0, total = 0;
            for (int seed = 1; seed <= Seeds; seed++)
                foreach (int a in new[] { 1, 2 })
                {
                    var lv = Lv(seed); var rs = RelaySites.At(lv, a);
                    if (rs.Count < 2) continue;
                    total++;
                    if (Relax(rs) >= 6) continue;   // the last relax drops the quarters
                    int q0 = RelaySites.Quarter(lv, rs[0].X, rs[0].Z), q1 = RelaySites.Quarter(lv, rs[1].X, rs[1].Z);
                    Assert.IsTrue(q0 == 0 || q1 == 0, $"seed {seed} alert {a}: one on the insertion's quarter");
                    Assert.IsTrue(RelaySites.Neighbours(q0, q1), $"seed {seed} alert {a}: neighbouring quarters");
                    held++;
                }
            Assert.GreaterOrEqual(held, total * 9 / 10, "nine in ten keep the quarter rule");
        }

        [Test]
        public void DistanceAndOffRoute_HoldBelowTheirRelax()
        {
            for (int seed = 1; seed <= Seeds; seed++)
                foreach (int a in Alerts)
                {
                    var lv = Lv(seed);
                    foreach (var m in RelaySites.At(lv, a))
                    {
                        float dT = D(m.X, m.Z, lv.Extract[0], lv.Extract[2]), off = VaultSites.OffRoute(lv, m.X + 0.5f, m.Z + 0.5f);
                        int rx = Relax(RelaySites.At(lv, a));
                        Assert.That(dT, Is.InRange(rx >= 5 ? 60f : RelaySites.NearT, rx >= 5 ? 150f : RelaySites.FarT), $"seed {seed} alert {a}");
                        Assert.That(off, Is.InRange(rx >= 4 ? (float)RelaySites.FallbackOffRoute : RelaySites.OffLo, RelaySites.OffHi), $"seed {seed} alert {a}");
                    }
                }
        }

        [Test]
        public void RelaysStandApart_AndOfDistinctKinds()
        {
            for (int seed = 1; seed <= Seeds; seed++)
                foreach (int a in Alerts)
                {
                    var rs = RelaySites.At(Lv(seed), a);
                    for (int i = 0; i < rs.Count; i++)
                        for (int j = i + 1; j < rs.Count; j++)
                        {
                            int rx = Relax(rs);
                            Assert.GreaterOrEqual(D(rs[i].X, rs[i].Z, rs[j].X, rs[j].Z), rx >= 3 ? 45f : RelaySites.Apart, $"seed {seed} alert {a}");
                            if (rx < 2) Assert.AreNotEqual(RelaySites.KindOf(rs[i]), RelaySites.KindOf(rs[j]), $"seed {seed} alert {a}: one of each kind");
                        }
                }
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
