using System.Linq;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using static Hardlight.Tests.ConvoyFixtures;

namespace Hardlight.Tests
{
    // GDD-D195 (10), accepted by kr0 (2026-11-24, "More repair pods"): each route marker the truck passes lays a field-repair pod beside it for a solo
    // pilot, so they heal between fights by detouring; a team gets none from markers (their stop pods stand). One rule per test.
    public class HardlightConvoyMarkerPodTests
    {
        static int Marker(Raid r) { for (int k = r.Tune.Act3After + 1; k < r.LastStopIdx; k++) if (r.IsRaceMark(k)) return k; return -1; }

        static int PodsAfterTheMarker(int players)
        {
            var r = Make(players); r.Branch = 1; int k = Marker(r);
            Assert.GreaterOrEqual(k, 0, "the route has a marker");
            r.Pods.Clear(); r.placeTruck(r.Level.Mission.Stops[k].Arc + 1f); r.raceMarkers();
            return r.Pods.Count(p => p.Type == PodType.Repair && p.TruckShare == 0f);
        }

        [Test] public void ASoloPilot_GetsARepairPodAtEachRouteMarker() { Assert.AreEqual(1, PodsAfterTheMarker(1)); }

        [Test] public void ATeam_GetsNoMarkerPod() { Assert.AreEqual(0, PodsAfterTheMarker(2)); }

        [Test] public void TheMarkerPod_IsOnByDefault_AndNoArmourBonus() { Assert.AreEqual(1, MissionTune.Default.MarkerPilotPod); Assert.AreEqual(1f, MissionTune.Default.SoloPilotArmor); }
    }
}
