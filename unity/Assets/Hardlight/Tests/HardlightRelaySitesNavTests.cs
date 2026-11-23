using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D167, D197, AH-11: the map's relays checked with the runtime nav (Sim/Nav, the walk the fail-safe uses), not Gen's copy.
    public class HardlightRelaySitesNavTests
    {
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

        // GDD-D197 (was review R5): the raid asks for every relay the map lists, at every alert and whatever the seed; a district with no Relay marks
        // leaves the terminal open.
        [Test]
        public void TheRaid_AsksForEveryMapRelay_AndOpensWithNone()
        {
            foreach (int seed in new[] { 1, 7, 26 })
                foreach (int alert in new[] { 1, 2, 3 })
                {
                    int n = Hardlight.Gen.Maps.AuthoredMap.LoadCached("undercity").Relays.Count;
                    var r = new Raid(seed, 1, false, seed, null, null, alert);
                    Assert.AreEqual(n, r.RelaysPlaced, $"seed {seed} alert {alert}");
                    Assert.AreEqual(n, r.RelaysRequired, $"seed {seed} alert {alert}");
                }
            var none = new Raid(5, 1, false, 5, null, null, 3);
            none.Level.Marks.RemoveAll(m => m.Kind == MarkKind.Relay);   // before the lazy init reads them
            Assert.AreEqual(0, none.RelaysPlaced); Assert.AreEqual(0, none.RelaysRequired); Assert.IsFalse(none.RelaysLocked, "N = 0: the terminal is open");
        }

        // GDD-D197: every relay the map lists is reached from the terminal on the runtime nav by the splice predicate (a Roof: by one jet from its
        // standing jet cell under the default peak less RelayTune.JetMargin).
        [Test]
        public void EveryMapRelay_IsReachedOnTheRuntimeNav()
        {
            var lv = Hardlight.Gen.Maps.AuthoredMap.Build(Hardlight.Gen.Maps.AuthoredMap.LoadCached("undercity"), UcKitShapes.Provider, 1); var g = lv.Grid;
            var nav = new Nav(g); var f = new Nav.Field();
            nav.Flow(f, new List<int> { nav.NodeAt(lv.Extract[0], lv.Extract[1] + 1, lv.Extract[2]) });
            float peak = RelaySites.JetPeak() - RelayTune.JetMargin; int n = 0;
            foreach (var m in lv.Marks)
            {
                if (m.Kind != MarkKind.Relay) continue; n++;
                if (RelaySites.HasJet(m, out int jx, out int jy, out int jz))
                {
                    Assert.IsTrue(Reaches(nav, f, g, jx + 0.5f, jy, jz + 0.5f), $"relay {m.X},{m.Z}: its jet cell");
                    Assert.LessOrEqual(RelaySites.Floor(m) - jy, peak, $"relay {m.X},{m.Z}: one jet");
                }
                else Assert.IsTrue(Reaches(nav, f, g, m.X + 0.5f, RelaySites.Floor(m), m.Z + 0.5f), $"relay {m.X},{m.Z}");
            }
            Assert.Greater(n, 0);
        }
    }
}
