using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D167, AH-11: RelaySites on 1,000 Undercity seeds at alerts 1, 2 and 3, checked with the runtime nav (Sim/Nav, the walk the fail-safe
    // uses), not Gen's copy: every tier places its count (or a short tier is logged and the lock asks for what stands), the lock asks for
    // min(N, 2), no Roof at alert 1 even after relaxing, and every relay and every fallback is reached from the terminal by the splice predicate
    // (a Roof: by one jet from its standing jet cell under the default peak less RelayTune.JetMargin).
    public class HardlightRelaySitesNavTests
    {
        const int Seeds = 1000;

        static bool Reaches(Nav nav, Nav.Field f, VoxelGrid g, float x, float floor, float z)
        {
            int c0 = (int)Math.Floor((x - RelayTune.Reach) / Nav.S), c1 = (int)Math.Floor((x + RelayTune.Reach) / Nav.S);
            int r0 = (int)Math.Floor((z - RelayTune.Reach) / Nav.S), r1 = (int)Math.Floor((z + RelayTune.Reach) / Nav.S);
            for (int cz = Math.Max(0, r0); cz <= Math.Min(nav.ND - 1, r1); cz++)
                for (int cx = Math.Max(0, c0); cx <= Math.Min(nav.NW - 1, c1); cx++)
                    foreach (int n in nav.Cols[cz * nav.NW + cx])
                    {
                        if (f.Dist[n] == int.MaxValue) continue;
                        float nx = nav.NX[n] + 0.5f, nz = nav.NZ[n] + 0.5f, ny = nav.NY[n];
                        if ((nx - x) * (nx - x) + (nz - z) * (nz - z) > RelayTune.Reach * RelayTune.Reach || Math.Abs(ny - floor) > RelayTune.ReachDy) continue;
                        if (VaultSites.Line(g, nx, ny + HlTune.ChestY, nz, x, floor + RelaySites.RelayMid, z)) return true;
                    }
            return false;
        }

        // Review R5: the raid built for a seed and an alert asks for min(N, 2) splices; a district with no Relay marks leaves the terminal open.
        [Test]
        public void TheRaid_AsksForMinOfPlacedAndTwo_AndOpensWithNone()
        {
            foreach (int seed in new[] { 1, 7, 26 })
                foreach (int alert in new[] { 1, 2, 3 })
                {
                    int n = RelaySites.At(RaidGen.Generate(seed), alert).Count;
                    var r = new Raid(seed, 1, false, seed, null, null, alert);
                    Assert.AreEqual(n, r.RelaysPlaced, $"seed {seed} alert {alert}");
                    Assert.AreEqual(Math.Min(n, 2), r.RelaysRequired, $"seed {seed} alert {alert}");
                }
            var none = new Raid(5, 1, false, 5, null, null, 3);
            none.Level.Marks.RemoveAll(m => m.Kind == MarkKind.Relay);   // before the lazy init reads them
            Assert.AreEqual(0, none.RelaysPlaced); Assert.AreEqual(0, none.RelaysRequired); Assert.IsFalse(none.RelaysLocked, "N = 0: the terminal is open");
        }

        [Test, Category("Slow"), Timeout(1800000)]
        public void ThousandSeeds_EveryRelayAndFallback_IsReachedOnTheRuntimeNav()
        {
            var bad = new List<string>(); var shortTiers = new List<string>(); var relax = new int[RelaySites.Relaxes + 1];
            int cutRisk = 0, streets = 0;
            float peak = RelaySites.JetPeak() - RelayTune.JetMargin;
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var lv = RaidGen.Generate(seed); var g = lv.Grid;
                var nav = new Nav(g); var f = new Nav.Field();
                nav.Flow(f, new List<int> { nav.NodeAt(lv.Extract[0], lv.Extract[1] + 1, lv.Extract[2]) });
                foreach (int alert in new[] { 1, 2, 3 })
                {
                    var rs = RelaySites.At(lv, alert);
                    int want = RelaySites.CountOf(RelaySites.TierOf(alert));
                    if (rs.Count != want) shortTiers.Add($"{seed}@{alert}:{rs.Count}");
                    if (rs.Count > 0) relax[RelaySites.RelaxOf(rs[0])]++;
                    foreach (var m in rs)
                    {
                        var kind = RelaySites.KindOf(m); if (kind == RelayKind.Street) streets++;
                        if (alert == 1 && kind == RelayKind.Roof) bad.Add($"{seed}@1: a Roof");
                        float x = m.X + 0.5f, z = m.Z + 0.5f, floor = RelaySites.Floor(m);
                        bool ok = Reaches(nav, f, g, x, floor, z);
                        if (!ok && kind == RelayKind.Roof && RelaySites.HasJet(m, out int jx, out int jy, out int jz))
                        {
                            int j = nav.NodeAt(jx + 0.5f, jy, jz + 0.5f);
                            ok = j >= 0 && f.Dist[j] != int.MaxValue && Math.Abs(nav.NY[j] - jy) <= 1 && floor - nav.NY[j] <= peak && RelaySites.JetClear(g, nav.NX[j], nav.NY[j], nav.NZ[j], m.X, (int)floor, m.Z);
                        }
                        if (!ok) bad.Add($"{seed}@{alert}: {kind} relay at {m.X},{m.Z}");
                        int fb = 0;
                        for (int k = 0; k < RelaySites.Fallbacks; k++)
                        {
                            if (!RelaySites.Fallback(m, k, out int fx, out int fy, out int fz)) continue;
                            fb++;
                            if (!Reaches(nav, f, g, fx + 0.5f, fy, fz + 0.5f)) bad.Add($"{seed}@{alert}: fallback {k} at {fx},{fz}");
                        }
                        if (fb == 0) cutRisk++;
                    }
                }
            }
            TestContext.WriteLine("relax levels (tier placements): " + string.Join(", ", relax));
            TestContext.WriteLine($"short tiers ({shortTiers.Count}): " + string.Join(" ", shortTiers));
            TestContext.WriteLine($"relays with no fallback: {cutRisk}");
            TestContext.WriteLine($"street placements: {streets}");
            Assert.Greater(streets, 0, "street spots are placed (a lattice change that drops Street must fail)");
            Assert.IsEmpty(bad, string.Join("; ", bad.GetRange(0, Math.Min(20, bad.Count))));
            Assert.LessOrEqual(shortTiers.Count, Seeds * 3 / 100, "short tiers stay rare (the lock asks for what stands)");
        }
    }
}
