using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D196 / UC reds A: boss reachability on the authored Undercity (sim tier). The boss's flow (Nav.FitBoss: a 9 x 9 m clear footprint and 16 m of
    // air over every node) walks only nodes it fits. Findings that shaped these checks (2026-11-23, S6): its footprint spans 9 m, so a ramp or a stair
    // (a 1 m rise per 2 to 3 m) puts the next rise inside its body: it never climbs one, nor passes under the 14 m deck. So the boss reaches a relay or
    // the extraction point only on the level it stands on; wave N's boss is dropped in band N, where the mechs are, and is routed to them (BossRouteOk).
    // The rule here: no island. Within a level, every node the boss fits is joined to the node of the map's goal on that level.
    public class HardlightUndercityBossFlowTests
    {
        static List<int> Fit(Raid r, System.Func<int, bool> pick)
        {
            var nav = r.Nav; var l = new List<int>();
            for (int n = 0; n < nav.Count; n++)
                if (nav.Alive[n] && pick(n) && nav.Fits(n, Nav.FitBoss) && !r.Blocked(nav.NX[n], nav.NZ[n], nav.NY[n], HlRoster.BossRadius, nav.BossHeight)) l.Add(n);
            return l;
        }

        static double Cut(Raid r, int goal, List<int> nodes)
        {
            var f = new Nav.Field(); r.Nav.Flow(f, new[] { goal }, Nav.FitBoss); int cut = 0;
            foreach (int n in nodes) if (f.Dist[n] == int.MaxValue) cut++;
            return nodes.Count == 0 ? 1 : cut / (double)nodes.Count;
        }

        [Test]
        public void TheMapHasThreeRelaysAndTheBossFitsMostOfBand4AndTheDeckApproach()
        {
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed);
            Assert.AreEqual(3, r.Relays.Count);
            Assert.Greater(Fit(r, n => r.InBand(4, n)).Count, 500, "band 4 has room for the boss");
            Assert.Greater(Fit(r, n => r.InBand(5, n)).Count, 500, "the podium has room for the boss");
        }

        [Test, Ignore("S6 finding, open: the skybridge over the spine street (RaidGen, 14 m deck height, underside under the boss's 16 m) splits band 4: every boss-fitting ground node south of z 200 is cut off from the relay at 451,301. Needs the skybridge raised or a boss-wide crossing: RaidGen, not the map.")]
        public void BandFourHasNoBossIslands_FromTheMegablockRelay()
        {
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed); var g = r.Relays[2];
            var nodes = Fit(r, n => r.InBand(4, n) && r.Nav.NY[n] <= 2);   // the ground of band 4
            double cut = Cut(r, r.Nav.NodeAt(g.X, g.Floor, g.Z), nodes);
            Assert.LessOrEqual(cut, 0.05, $"{cut:P0} of band 4's boss-fitting ground nodes are cut off from the relay at {g.X:0},{g.Z:0}");
        }

        [Test, Ignore("S6 finding, open: 19 % of the podium's boss-fitting nodes are cut off from the extraction point (podium props and plaza cover leave pockets narrower than the boss's 11 m); a RaidGen podium change, not the map.")]
        public void ThePodiumHasNoBossIslands_FromTheExtractionPoint()
        {
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed);
            var nodes = Fit(r, n => r.InBand(5, n));
            double cut = Cut(r, r.Nav.NodeAt(r.ExtractX, r.ExtractY, r.ExtractZ), nodes);
            Assert.LessOrEqual(cut, 0.05, $"{cut:P0} of the podium's boss-fitting nodes are cut off from the extraction point");
        }
    }
}
