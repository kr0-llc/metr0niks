using System.Linq;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using static Hardlight.Tests.ConvoyFixtures;

namespace Hardlight.Tests
{
    // GDD-D195 (8), Proposed: the deep playtest's Convoy round 1 findings (agent runs). Scripted frames; one rule per test.
    public class HardlightConvoyDeepPlaytestTests
    {
        // The furnace gate (stop 2): a pilot on its console holding E for `seconds`; true when the stop was cleared.
        static bool HoldConsole(Raid r, float seconds, System.Action<Raid> each = null)
        {
            var c = r.Level.Mission.Stops[2].Controls[0];
            var ev = Run(r, seconds, use: true, each: d => { Put(d, 0, c[0], c[2]); each?.Invoke(d); });
            return ev.Any(e => e.Type == HlEv.StopDone && e.A == 2);
        }

        static Enemy Captain(Raid r)
        {
            var p = r.Level.Mission.Stops[2].Plaza;
            var e = new Enemy { Id = ++r.EnemyIds, Kind = EnemyKind.Walker, Elite = true, X = p.CX, Z = p.CZ, Y = r.FloorAt(p.CX, p.CZ, 3f, 40f), Hp = 1e6f, MaxHp = 1e6f, R = 2.7f, H = 7.2f, Cd = 99 };
            r.Enemies.Add(e); return e;
        }

        [Test]
        public void ACaptainOnTheGatePlaza_HoldsTheConsole_EvenWhenItIsNotTheGarrisons()
        {
            var r = Stage(2); var cap = Captain(r); Assert.AreEqual(-1, cap.Site);
            var p = r.Level.Mission.Stops[2].Plaza;
            Assert.IsFalse(HoldConsole(r, r.Tune.GateHold + 2f, d => { cap.X = p.CX; cap.Z = p.CZ; }));
            Assert.AreEqual(2, r.CurStop);
        }

        [Test]
        public void ACaptainWithin15mOfTheConsole_HoldsIt_EvenOffThePlaza()
        {
            var r = Stage(2); var c = r.Level.Mission.Stops[2].Controls[0]; var p = r.Level.Mission.Stops[2].Plaza; float pad = r.Tune.StopAreaPad;
            float cx = float.NaN, cz = 0;   // a spot 12 m from the console, off the padded plaza (eight bearings, first that fits)
            float[] ux = { 1, 0, -1, 0, 0.7071f, -0.7071f, 0.7071f, -0.7071f }, uz = { 0, 1, 0, -1, 0.7071f, 0.7071f, -0.7071f, -0.7071f };
            for (int k = 0; k < 8 && float.IsNaN(cx); k++)
            {
                float x = c[0] + ux[k] * 12f, z = c[2] + uz[k] * 12f;
                if (x >= p.X0 - pad && x < p.X1 + pad && z >= p.Z0 - pad && z < p.Z1 + pad) continue;
                cx = x; cz = z;
            }
            if (float.IsNaN(cx)) Assert.Inconclusive("every spot 12 m from the console is on the padded plaza");
            var cap = Captain(r); cap.X = cx; cap.Z = cz;
            Assert.IsTrue(r.strayInStop(2), "within StopEliteHold of the console");
            Assert.IsFalse(HoldConsole(r, r.Tune.GateHold + 2f, d => { cap.X = cx; cap.Z = cz; }));
            Assert.AreEqual(15f, r.Tune.StopEliteHold);
        }

        [Test]
        public void WithThePlazaClear_TheConsoleClearsTheGate()
        {
            var r = Stage(2);
            Assert.IsTrue(HoldConsole(r, r.Tune.GateHold + 1f));
        }

        [Test]
        public void ACapturedStopMendsTheTruckAThirdOfWhatItDid()
        {
            var r = Stage(2); r.Truck.Armor = 100f; r.Truck.Shield = 0;
            Assert.AreEqual(0.25f / 3f, r.Tune.RaceStopRepair, 1e-6f);
            Assert.IsTrue(HoldConsole(r, r.Tune.GateHold + 1f));
            Assert.AreEqual(100f + r.Truck.MaxArmor * 0.25f / 3f, r.Truck.Armor, 2f);
        }

        [Test]
        public void AClearedStopLaysOneFieldRepairPodBesideTheTruck_ForThePilots()
        {
            var r = Stage(2); int before = r.Pods.Count;
            Assert.IsTrue(HoldConsole(r, r.Tune.GateHold + 1f));
            var pods = r.Pods.Skip(before).ToList();
            Assert.AreEqual(1, pods.Count);
            Assert.AreEqual(PodType.Repair, pods[0].Type); Assert.AreEqual(0f, pods[0].TruckShare, "mends pilots, not the truck");
            float dx = pods[0].X - r.Truck.X, dz = pods[0].Z - r.Truck.Z;
            Assert.Less(dx * dx + dz * dz, 16f * 16f, "beside the truck");
        }
    }
}
