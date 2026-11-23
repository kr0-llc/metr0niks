using System.Linq;
using Hardlight.Sim;
using NUnit.Framework;
using static Hardlight.Tests.ConvoyFixtures;

namespace Hardlight.Tests
{
    // Anomaly-hunter F10 (feedback/synthetic/qa/plans/2026-11-23-foundry-op2-break-plan.md): a Convoy resume after a crew wipe clears the field and replays
    // the leg, so its hazards, pools and shut doors go back to the leg's start; and the crew stands on open lane floor, even in the 10 m pinch. One rule per test.
    // The shipped rules never resume (MaxResumes 0, kr0 2026-11-21: a wipe loses); these tests switch it on to pin the path.
    public class HardlightConvoyResumeTests
    {
        static Raid AtStop(int stop, int players = 1)
        {
            var r = Make(players); r.DevConvoyTo(stop); return r;
        }

        [Test]
        public void AResume_ClearsPools_RearmsTheLegsHazards_AndOpensTheirDoors()
        {
            int was = Raid.MaxResumes; Raid.MaxResumes = 1;
            try
            {
                var r = Make(1); r.DevConvoyTo(3);
                Assert.IsNotNull(r.Cp, "a checkpoint to resume at");
                int next = r.Cp.Next;
                for (int i = 0; i < r.Hazards.Count; i++) r.DevTripHazard(i);
                for (int t = 0; t < 60 * 3; t++) r.Step(r.Mechs.Select(m => RaidFixtures.Idle(m)).ToArray());
                foreach (var d in r.Doors) if (!d.Shut) { d.Shut = true; d.ShutBy = r.Hazards.First(h => h.Rec.Stop >= next).Rec.Id; break; }
                Assert.IsTrue(r.convoyResume(), "it resumes");
                Assert.AreEqual(0, r.Pools.Count, "no slag pool survives the resume");
                foreach (var h in r.Hazards)
                {
                    if (h.Rec.Stop >= next) Assert.AreEqual(HazardState.Armed, h.State, h.Rec.Name + ": ahead, armed again");
                    else Assert.IsTrue(h.State == HazardState.Armed || h.State == HazardState.Spent, h.Rec.Name + ": behind, never still telling or live");
                }
                Assert.IsFalse(r.Doors.Any(d => d.Shut && r.Hazards.Any(h => h.Rec.Id == d.ShutBy && h.Rec.Stop >= next)), "a door a re-armed drop shut is open");
            }
            finally { Raid.MaxResumes = was; }
        }

        [Test]
        public void TheCrew_StandsOnOpenLaneFloor_InTheTenMetrePinch()
        {
            var r = Make(4);
            float arc = -1f;
            for (float a = 300f; a < 700f; a += 1f) { r.placeTruck(a); if (r.Truck.X >= 300f && r.Truck.X <= 340f && System.Math.Abs(r.Truck.Z - 116f) < 3f) { arc = a; break; } }
            Assert.Greater(arc, 0f, "the truck reaches the pinch at x 300 to 340, z 116");
            for (int i = 0; i < r.Mechs.Count; i++) r.standNearTruck(r.Mechs[i], i);
            for (int i = 0; i < r.Mechs.Count; i++)
            {
                var m = r.Mechs[i];
                Assert.IsFalse(r.Blocked(m.X, m.Z, m.Y, HlTune.MechRadius, HlTune.MechHeight), $"mech {i} at ({m.X:0.0},{m.Y:0.0},{m.Z:0.0}) is in a wall");
                Assert.LessOrEqual(System.Math.Abs(m.Y - r.Truck.Y), 3f, $"mech {i} on the lane's floor");
                Assert.GreaterOrEqual(r.TruckGap(m.X, m.Z), HlTune.MechRadius, $"mech {i} off the truck's box");
            }
        }
    }
}
