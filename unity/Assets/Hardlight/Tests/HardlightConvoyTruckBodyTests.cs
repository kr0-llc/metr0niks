using Hardlight.Gen;
using Hardlight.Netplay;
using Hardlight.Runtime.Mission;
using Hardlight.Sim;
using NUnit.Framework;
using static Hardlight.Tests.ConvoyFixtures;

namespace Hardlight.Tests
{
    // Web feedback 2026-11-23 (308a8877, da200013, 53156027): the Convoy truck is a solid box, the depot's E reaches from its side, the E spot and the
    // clamp read from the chase camera. One rule per test.
    public class HardlightConvoyTruckBodyTests
    {
        const float Eps = 0.05f;

        [Test]
        public void TruckGapIsZeroInsideTheBoxAndThePlanDistanceOutside()
        {
            var r = Stage(1); var t = r.Truck;
            Assert.AreEqual(0f, r.TruckGap(t.X, t.Z));
            Assert.AreEqual(2f, r.TruckGap(t.X + t.Dx * (ConvoyTruck.HalfL + 2f), t.Z + t.Dz * (ConvoyTruck.HalfL + 2f)), 1e-3f, "2 m past the nose");
            Assert.AreEqual(3f, r.TruckGap(t.X + t.Dz * (ConvoyTruck.HalfW + 3f), t.Z - t.Dx * (ConvoyTruck.HalfW + 3f)), 1e-3f, "3 m off the side");
        }

        [Test]
        public void AMechInsideTheTruckIsPushedOutOfItsBox()
        {
            var r = Stage(1); var t = r.Truck;
            Put(r, 0, t.X + t.Dz * 1f, t.Z - t.Dx * 1f);   // a metre off the centreline, inside
            Run(r, 1f / 60f);
            Assert.GreaterOrEqual(r.TruckGap(r.Mechs[0].X, r.Mechs[0].Z), r.Move.MechRadius - Eps);
        }

        [Test]
        public void AWalkerInsideTheTruckIsPushedOutOfItsBox()
        {
            var r = Stage(1); var t = r.Truck;
            Put(r, 0, t.X + t.Dz * 30f, t.Z - t.Dx * 30f);
            var e = r.SpawnAt(EnemyKind.Walker, false, t.X, t.Z); e.Dropping = false; e.Y = t.Y;
            Run(r, 1f / 60f);
            Assert.GreaterOrEqual(r.TruckGap(e.X, e.Z), e.R - Eps);
        }

        [Test]
        public void ADroneOverTheTruckIsNotPushed()
        {
            var r = Stage(1); var t = r.Truck;
            var d = Dummy(r, t.X, t.Z); float x = d.X, z = d.Z;
            Run(r, 1f / 60f);
            Assert.AreEqual(x, d.X, 1e-4f); Assert.AreEqual(z, d.Z, 1e-4f);
        }

        [Test]
        public void TheDepotTakesEFromTheTrucksSide()
        {
            var r = Make(); var t = r.Truck; r.Events.Clear();
            float off = ConvoyTruck.HalfW + r.Move.MechRadius + 0.5f;
            Put(r, 0, t.X + t.Dz * off, t.Z - t.Dx * off);
            Run(r, 2.5f, use: true);
            Assert.AreEqual(-1, r.CurStop, "E at the cab's side loads up and rolls out");
        }

        [Test]
        public void TheDepotIgnoresEFarFromTheTruck()
        {
            var r = Make(); var t = r.Truck; r.Events.Clear();
            float off = ConvoyTruck.HalfW + ConvoyTruck.UseGap + 3f;
            Put(r, 0, t.X + t.Dz * off, t.Z - t.Dx * off);
            Run(r, 2.5f, use: true);
            Assert.AreEqual(0, r.CurStop, "out of the cab's reach");
        }

        [Test]
        public void TheProtocolIsBumpedForTheTruckFootprint() { Assert.GreaterOrEqual(HlBuild.Protocol, 54); }   // 54: the truck footprint; 55: GDD-D158 the op Crackdown

        // ---- the views' rules (pure)

        [Test]
        public void TheUseSpotAtTheDepotIsTheCabAndInReachBesideTheTruck()
        {
            var r = Make(); var t = r.Truck; var m = r.Mechs[0];
            float off = ConvoyTruck.HalfW + 2f; m.X = t.X + t.Dz * off; m.Z = t.Z - t.Dx * off;
            Assert.IsTrue(ConvoyRaceText.UseSpot(r, m, out var at, out bool reach, out var kind));
            Assert.AreEqual(StopKind.Depot, kind); Assert.IsTrue(reach);
            Assert.Greater(at.y, t.Y + 5f, "the keycap stands over the cab");
        }

        [Test]
        public void TheUseSpotAtAGateIsItsConsoleWithinConsoleR()
        {
            var r = Stage(2); var c = r.Level.Mission.Stops[2].Controls[0]; var m = r.Mechs[0];
            m.X = c[0] + r.Tune.ConsoleR + 2f; m.Z = c[2];
            Assert.IsTrue(ConvoyRaceText.UseSpot(r, m, out var at, out bool reach, out _));
            Assert.IsFalse(reach, "outside ConsoleR"); Assert.AreEqual(c[0], at.x, 1e-3f); Assert.AreEqual(c[2], at.z, 1e-3f);
            m.X = c[0] + 1f;
            ConvoyRaceText.UseSpot(r, m, out _, out reach, out _); Assert.IsTrue(reach, "inside ConsoleR");
        }

        [Test]
        public void TheUsePromptNamesTheKeyAndTheJob()
        {
            Assert.AreEqual("HOLD E · OPEN GATE", ConvoyRaceText.UsePrompt("E", StopKind.CraneGate));
            Assert.AreEqual("HOLD F · LOAD UP", ConvoyRaceText.UsePrompt("F", StopKind.Depot));
        }

        [Test]
        public void APilotWalkingStraightAtTheTrucksTail_RoundsItAndGetsPast()   // playtest C2: behind the truck at stop 1, walking at the ring, it stood there
        {
            var r = ConvoyFixtures.Make(1); r.DevConvoyTo(1); r.Enemies.Clear(); r.Garrisons.Clear();
            var t = r.Truck; var m = r.Mechs[0];
            m.X = t.X - t.Dx * 12f; m.Z = t.Z - t.Dz * 12f; m.Y = r.FloorAt(m.X, m.Z, 3f, t.Y + 4f);
            for (int k = 0; k < 60 * 8; k++)
            {
                r.Step(new[] { RaidFixtures.Idle(m, 0, t.Dx, t.Dz) }); r.Events.Clear(); r.Enemies.Clear();
            }
            float ahead = (m.X - t.X) * t.Dx + (m.Z - t.Z) * t.Dz;
            Assert.Greater(ahead, ConvoyTruck.HalfL, $"the pilot is past the truck's nose ({ahead:0.0} m along it)");
        }
    }
}
