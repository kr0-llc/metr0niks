using System;
using System.Collections.Generic;
using Hardlight.Gen.Maps;
using NUnit.Framework;

namespace Hardlight.Gen.Tests
{
    // GDD-D214 (S7 Liberation cameras): the Undercity's three State cameras by the Liberation zone (the map's `lib-camera` landmarks, read into
    // MarkKind.LibCamera marks after the zone's). 30 to 55 m from the zone's centre (outside its 25 m edge, inside the 60 m wave ring), the lens 6
    // to 12 m over the street on a wall facing the zone, one in each of the three wave sectors, each in clear sight of the zone's edge at a mech's
    // eye on the street, and in sight of the street from the insertion to the zone or of the zone's near edge. One rule per test.
    public class LiberationCameraLintTests
    {
        const float Eye = 1f + 7f * 0.65f;   // a mech's eye over the street top (the floor voxel's top at 1 m; HlTune.EyeHeight = 7 x MechScale 0.65)
        const float Street = 1f;             // the street's top in grid metres
        static RaidLevel lv;
        static RaidLevel Level => lv ?? (lv = AuthoredMap.Build(AuthoredMap.LoadCached("undercity"), UcKitShapes.Provider, AuthoredMap.MapSeed));
        static Mark Zone() { foreach (var m in Level.Marks) if (m.Kind == MarkKind.Liberation) return m; Assert.Fail("no Liberation mark"); return default; }
        static List<Mark> Cams() { var l = new List<Mark>(); foreach (var m in Level.Marks) if (m.Kind == MarkKind.LibCamera) l.Add(m); return l; }
        static float Plan(float ax, float az, float bx, float bz) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));
        static void Lens(Mark c, out float x, out float y, out float z) => VaultSites.CameraPoint(c, out x, out y, out z);
        static float Cx => Zone().X + 0.5f;
        static float Cz => Zone().Z + 0.5f;
        static string Name(Mark c) => $"camera at {c.X},{c.Y},{c.Z}";

        // The Raid's sectors (RaidLiberation.SectorOf): 120 degrees each, counter-clockwise from +x in the x-z plane.
        static int Sector(float x, float z)
        {
            double a = Math.Atan2(z - Cz, x - Cx); if (a < 0) a += 2 * Math.PI;
            return Math.Min(2, (int)(a / (2 * Math.PI / 3)));
        }

        // Points of the zone's edge at a mech's eye on the street that the lens sees (of 36 round the ring).
        static int EdgeSeen(Mark c)
        {
            Lens(c, out float x, out float y, out float z); int r = Zone().Holds[0], n = 0;
            for (int k = 0; k < 36; k++)
            {
                double a = k * Math.PI * 2 / 36;
                if (VaultSites.Line(Level.Grid, x, y, z, Cx + (float)Math.Cos(a) * r, Eye, Cz + (float)Math.Sin(a) * r)) n++;
            }
            return n;
        }

        [Test] public void TheUndercity_HasThreeCameras_AfterTheZonesMark()
        {
            var cams = Cams(); Assert.AreEqual(3, cams.Count);
            int zone = -1, first = -1;
            for (int i = 0; i < Level.Marks.Count; i++) { if (Level.Marks[i].Kind == MarkKind.Liberation) zone = i; if (Level.Marks[i].Kind == MarkKind.LibCamera && first < 0) first = i; }
            Assert.Greater(first, zone, "appended after the zone, so no older mark index moves");
            int tut = 0; foreach (var m in Level.Marks) if (m.Kind == MarkKind.Tutorial || m.Kind == MarkKind.Droid) tut++;   // GDD-D213: First Light's training spots come after them, then the droids (GDD-D276)
            Assert.AreEqual(Level.Marks.Count - 3 - tut, first, "the last three marks before the training spots and the droids");
        }

        [Test] public void EachCamera_Is30To55Metres_FromTheZonesCentre()
        {
            foreach (var c in Cams()) { Lens(c, out float x, out _, out float z); Assert.That(Plan(x, z, Cx, Cz), Is.InRange(30f, 55f), Name(c)); }
        }

        [Test] public void EachCamera_IsOutsideTheZonesEdge_AndInsideTheWaveRing()
        {
            int r = Zone().Holds[0];
            foreach (var c in Cams()) { Lens(c, out float x, out _, out float z); float d = Plan(x, z, Cx, Cz); Assert.Greater(d, r, Name(c)); Assert.Less(d, 60f, Name(c)); }
        }

        [Test] public void EachLens_Is6To12Metres_OverTheStreet()
        {
            foreach (var c in Cams()) { Lens(c, out _, out float y, out _); Assert.That(y - Street, Is.InRange(6f, 12f), Name(c)); }
        }

        [Test] public void EachCamera_HangsOnAWall_OnTheSideAwayFromTheZone()
        {
            var g = Level.Grid;
            foreach (var c in Cams())
            {
                int gy = c.Y + 1;
                Assert.AreEqual(0, g.Get(c.X, gy, c.Z), Name(c) + ": its own cell is open");
                float ax = c.X + 0.5f - Cx, az = c.Z + 0.5f - Cz;
                int wx = Math.Abs(ax) >= Math.Abs(az) ? Math.Sign(ax) : 0, wz = wx == 0 ? Math.Sign(az) : 0;
                Assert.AreNotEqual(0, g.Get(c.X + wx, gy, c.Z + wz), Name(c) + ": a wall behind it, so it faces the zone");
            }
        }

        [Test] public void TheCameras_StandOneInEachWaveSector()
        {
            var seen = new bool[3];
            foreach (var c in Cams()) { Lens(c, out float x, out _, out float z); int s = Sector(x, z); Assert.IsFalse(seen[s], Name(c) + ": sector " + s + " twice"); seen[s] = true; }
            CollectionAssert.AreEqual(new[] { true, true, true }, seen);
        }

        [Test] public void EachCamera_SeesTheZonesEdge_FromAMechsEyeOnTheStreet()   // so it is breakable from the zone's edge on the ground
        {
            foreach (var c in Cams()) Assert.GreaterOrEqual(EdgeSeen(c), 12, Name(c) + ": at least a third of the edge in sight");
        }

        [Test] public void EachCamera_IsInSight_OfTheInsertionStreet_OrTheZonesNearEdge()
        {
            var z = Zone(); float ix = z.Holds[1] + 0.5f, iz = z.Holds[2] + 0.5f;
            float near = Plan(ix, iz, Cx, Cz) - z.Holds[0];
            foreach (var c in Cams())
            {
                Lens(c, out float x, out float y, out float cz);
                int seen = 0;
                for (float t = 0; t <= near; t += 4f)   // the street from the insertion to the zone's near edge, at a mech's eye
                {
                    float f = t / Plan(ix, iz, Cx, Cz), px = ix + (Cx - ix) * f, pz = iz + (Cz - iz) * f;
                    if (VaultSites.Line(Level.Grid, x, y, cz, px, Eye, pz)) seen++;
                }
                Assert.GreaterOrEqual(seen, 3, Name(c) + ": in sight of the approach street");
            }
        }

        [Test] public void LibCameras_WithoutAZone_AreRefused_AndNoneGiveAnEmptyList()
        {
            var s = new MapSpec(); Assert.AreEqual(0, AuthoredMap.LibCameraMarks(s).Count);
            s.Landmarks.Add(new MapMark { Kind = "lib-camera", X = 1, Y = 6, Z = 2 });
            Assert.Throws<FormatException>(() => AuthoredMap.LibCameraMarks(s));
            s.Landmarks.Add(new MapMark { Kind = "liberation", X = 10, Z = 20, R = 25 }); s.Landmarks.Add(new MapMark { Kind = "liberation-insert", X = 1, Z = 2 });
            var l = AuthoredMap.LibCameraMarks(s); Assert.AreEqual(1, l.Count); Assert.AreEqual(MarkKind.LibCamera, l[0].Kind); Assert.AreEqual(6, l[0].Y);
        }
    }
}
