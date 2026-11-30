using System;
using Hardlight.Gen.Maps;
using NUnit.Framework;

namespace Hardlight.Gen.Tests
{
    // GDD-D208 (S1 Liberation): the Undercity's hand-placed Liberation zone (the map's `liberation` and `liberation-insert` landmarks, read into a
    // MarkKind.Liberation mark by AuthoredMap). A band-2 slum plaza, open to walk on, at least 120 m from the Uplink terminal and 40 m from every
    // relay and vault door, with its insertion 60 to 90 m from its edge. One rule per test.
    public class LiberationZoneLintTests
    {
        static RaidLevel lv;
        static RaidLevel Level => lv ?? (lv = AuthoredMap.Build(AuthoredMap.LoadCached("undercity"), UcKitShapes.Provider, AuthoredMap.MapSeed));
        static Mark Zone() { foreach (var m in Level.Marks) if (m.Kind == MarkKind.Liberation) return m; Assert.Fail("no Liberation mark on the Undercity"); return default; }
        static float D(float ax, float az, float bx, float bz) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));

        [Test] public void TheUndercity_HasOneLiberationZone_Of25Metres()
        {
            int n = 0; foreach (var m in Level.Marks) if (m.Kind == MarkKind.Liberation) n++;
            Assert.AreEqual(1, n);
            Assert.AreEqual(25, Zone().Holds[0], "radius");
        }

        [Test] public void TheZone_IsInBandTwo_OnTheStreetFloor()
        {
            var z = Zone();
            Assert.GreaterOrEqual(z.X, Level.SlumMid, "band 2 starts at SlumMid"); Assert.Less(z.X, Level.AvB, "band 2 ends at AvB");
            Assert.AreEqual(0, z.Y, "on the street floor");
        }

        [Test] public void TheZone_IsOpenToWalk_AtItsCentreAndMostOfItsArea()
        {
            var z = Zone(); var g = Level.Grid; int v = Level.VoxPerM, r = z.Holds[0];
            for (int y = 0; y < 10; y++) Assert.AreEqual(0, g.Get(z.X * v, 1 + y * v, z.Z * v), $"the centre is clear at {y} m");
            int open = 0, all = 0;
            for (int dx = -r; dx <= r; dx += 2)
                for (int dz = -r; dz <= r; dz += 2)
                {
                    if (dx * dx + dz * dz > r * r) continue;
                    all++;
                    bool clear = true;
                    for (int y = 0; y < 8 && clear; y++) if (g.Get((z.X + dx) * v, 1 + y * v, (z.Z + dz) * v) != 0) clear = false;
                    if (clear) open++;
                }
            Assert.GreaterOrEqual(open, all * 7 / 10, $"open ground in the zone: {open} of {all} samples");
        }

        [Test] public void TheZone_IsAtLeast120Metres_FromTheTerminal()
        {
            var z = Zone(); var e = Level.Extract;
            Assert.GreaterOrEqual(D(z.X, z.Z, e[0], e[2]), 120f);
        }

        [Test] public void TheZone_IsAtLeast40Metres_FromEveryRelayAndVaultDoor()
        {
            var z = Zone();
            foreach (var m in Level.Marks)
                if (m.Kind == MarkKind.Relay || m.Kind == MarkKind.Vault)
                    Assert.GreaterOrEqual(D(z.X, z.Z, m.X, m.Z), 40f, $"{m.Kind} at {m.X},{m.Y},{m.Z}");
        }

        [Test] public void TheInsertion_Is60To90Metres_FromTheZonesEdge()
        {
            var z = Zone(); float edge = D(z.X, z.Z, z.Holds[1], z.Holds[2]) - z.Holds[0];
            Assert.That(edge, Is.InRange(60f, 90f));
            var g = Level.Grid; int v = Level.VoxPerM;
            for (int y = 0; y < 10; y++) Assert.AreEqual(0, g.Get(z.Holds[1] * v, 1 + y * v, z.Holds[2] * v), $"the insertion is clear at {y} m");
        }

        [Test] public void AMapWithoutTheZone_HasNoMark_AndAnInsertionAloneIsRefused()
        {
            var s = new MapSpec(); Assert.IsNull(AuthoredMap.LiberationMark(s));
            s.Landmarks.Add(new MapMark { Kind = "liberation-insert", X = 1, Z = 2 });
            Assert.Throws<FormatException>(() => AuthoredMap.LiberationMark(s));
            s.Landmarks.Add(new MapMark { Kind = "liberation", X = 10, Z = 20, R = 25 });
            var m = AuthoredMap.LiberationMark(s).Value;
            Assert.AreEqual(MarkKind.Liberation, m.Kind); CollectionAssert.AreEqual(new[] { 25, 1, 2 }, m.Holds);
        }
    }
}
