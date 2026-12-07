using System;
using System.Collections.Generic;
using Hardlight.Gen.Maps;
using NUnit.Framework;

namespace Hardlight.Gen.Tests
{
    // GDD-D213 (S6 First Light tutorial): the Undercity's training spots (the map's `tut-move`, `tut-drones`, `tut-walker` and `tut-box` landmarks, read into
    // MarkKind.Tutorial marks after the cameras). Laid in beat order along the street from the Liberation insertion to the zone, on the open street,
    // the move mark about 25 m out, the box by the zone's near edge (3 to 12 m outside its ring), the whole beat path 90 m or less (GF-6).
    // One rule per test.
    public class TutorialMarkLintTests
    {
        static RaidLevel lv;
        static RaidLevel Level => lv ?? (lv = AuthoredMap.Build(AuthoredMap.LoadCached("undercity"), UcKitShapes.Provider, AuthoredMap.MapSeed));
        static Mark Zone() { foreach (var m in Level.Marks) if (m.Kind == MarkKind.Liberation) return m; Assert.Fail("no Liberation mark"); return default; }
        static List<Mark> Spots() { var l = new List<Mark>(); foreach (var m in Level.Marks) if (m.Kind == MarkKind.Tutorial) l.Add(m); return l; }
        static float Plan(float ax, float az, float bx, float bz) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));
        static float Ix => Zone().Holds[1] + 0.5f;
        static float Iz => Zone().Holds[2] + 0.5f;
        static float Cx => Zone().X + 0.5f;
        static float Cz => Zone().Z + 0.5f;
        static float X(Mark m) => m.X + 0.5f;
        static float Z(Mark m) => m.Z + 0.5f;

        [Test] public void TheUndercity_HasTheFourSpots_InRoleOrder_AsTheLastMarks()
        {
            var s = Spots(); Assert.AreEqual(4, s.Count);
            for (int i = 0; i < 4; i++) Assert.AreEqual(i, s[i].Holds[0]);
            int droids = 0; foreach (var m in Level.Marks) if (m.Kind == MarkKind.Droid) droids++;   // GDD-D278: the droids are appended after them
            Assert.AreEqual(MarkKind.Tutorial, Level.Marks[Level.Marks.Count - 1 - droids].Kind);
            Assert.AreEqual(MarkKind.Tutorial, Level.Marks[Level.Marks.Count - 4 - droids].Kind, "appended last before the droids, so no older mark index moves");
        }

        [Test] public void TheMoveMark_IsAbout25Metres_FromTheInsertion()
        {
            var m = Spots()[0]; Assert.That(Plan(X(m), Z(m), Ix, Iz), Is.InRange(20f, 30f));
        }

        [Test] public void TheSpots_GoAwayFromTheInsertion_InBeatOrder()
        {
            var s = Spots(); float last = -1f;
            foreach (var m in s) { float d = Plan(X(m), Z(m), Ix, Iz); Assert.Greater(d, last, "role " + m.Holds[0]); last = d; }
        }

        [Test] public void TheBox_IsByTheZonesNearEdge_3To12MetresOutsideIt()   // review minor 3: a splice never stands the pilot in the zone
        {
            var b = Spots()[3]; int r = Zone().Holds[0];
            float d = Plan(X(b), Z(b), Cx, Cz);
            Assert.That(d - r, Is.InRange(3f, 12f), "outside the ring, by its near edge");
            Assert.Less(Plan(X(b), Z(b), Ix, Iz), Plan(Cx, Cz, Ix, Iz), "on the insertion's side");
        }

        [Test] public void TheWholeBeatPath_Is90MetresOrLess()
        {
            float x = Ix, z = Iz, len = 0f;
            foreach (var m in Spots()) { len += Plan(x, z, X(m), Z(m)); x = X(m); z = Z(m); }
            Assert.LessOrEqual(len, 90f);
        }

        [Test] public void EachSpot_IsOnOpenStreet()
        {
            var g = Level.Grid;
            foreach (var m in Spots())
                for (int dz = -2; dz <= 2; dz++)
                    for (int dx = -2; dx <= 2; dx++)
                    {
                        Assert.AreNotEqual(0, g.Get(m.X + dx, m.Y, m.Z + dz), "a floor under role " + m.Holds[0]);
                        for (int y = m.Y + 1; y <= m.Y + 8; y++) Assert.AreEqual(0, g.Get(m.X + dx, y, m.Z + dz), "open over role " + m.Holds[0]);
                    }
        }

        [Test] public void TutorialMarks_NeedAllFour_AndTheZone()
        {
            var s = new MapSpec(); Assert.AreEqual(0, AuthoredMap.TutorialMarks(s).Count);
            s.Landmarks.Add(new MapMark { Kind = "tut-move", X = 1, Y = 0, Z = 2 });
            Assert.Throws<FormatException>(() => AuthoredMap.TutorialMarks(s), "one of four");
            s.Landmarks.Add(new MapMark { Kind = "tut-drones", X = 3, Y = 0, Z = 2 }); s.Landmarks.Add(new MapMark { Kind = "tut-walker", X = 4, Y = 0, Z = 2 }); s.Landmarks.Add(new MapMark { Kind = "tut-box", X = 5, Y = 0, Z = 2 });
            Assert.Throws<FormatException>(() => AuthoredMap.TutorialMarks(s), "no zone");
            s.Landmarks.Add(new MapMark { Kind = "liberation", X = 10, Z = 20, R = 25 }); s.Landmarks.Add(new MapMark { Kind = "liberation-insert", X = 1, Z = 2 });
            var l = AuthoredMap.TutorialMarks(s); Assert.AreEqual(4, l.Count); Assert.AreEqual(3, l[3].Holds[0]);
        }
    }
}
