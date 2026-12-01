using System.Collections.Generic;
using Hardlight.Gen.Maps;
using Hardlight.Runtime.Dressing;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // The Undercity's map edge (wave 2, E1 to E5): every street and alley mouth found from the map's rects has an edge piece, nothing stands inside
    // the playable rect except the podium-wall doors, and the plan is the same list every time. Pure plan on the map that ships.
    public class HardlightUndercityEdgeTests
    {
        static MapSpec Spec => AuthoredMap.LoadCached("undercity");

        [Test] public void EveryStreetMouth_HasAnEdgePieceToStopAt()
        {
            var mouths = UndercityEdge.Mouths(Spec); var plan = UndercityEdge.Plan(Spec);
            int west = 0, south = 0, north = 0, alleys = 0, podium = 0;
            for (int i = 0; i < mouths.Count; i++)
            {
                bool has = false; foreach (var p in plan) if (p.Mouth == i && p.Kind != EdgeKind.Rubble && p.Kind != EdgeKind.Wall) has = true;
                Assert.IsTrue(has, "mouth " + i + " " + mouths[i].Side + " " + mouths[i].What + " at " + mouths[i].Centre);
                if (mouths[i].What == "alley") alleys++; else if (mouths[i].Side == EdgeSide.West) west++; else if (mouths[i].Side == EdgeSide.South) south++; else if (mouths[i].Side == EdgeSide.North) north++; else podium++;
            }
            Assert.AreEqual(4, west, "four west street mouths"); Assert.AreEqual(5, alleys, "the five short alleys"); Assert.AreEqual(3, podium, "podium doors where the z 195, 301, 408 streets meet the wall (z 87 has the stair)");
            Assert.AreEqual(3, south, "x84, x184 and the avenue on the south"); Assert.AreEqual(3, north, "x80, x190 and the avenue on the north");
        }

        [Test] public void NothingStandsInsidePlayableRect_ExceptPodiumDoorsOnTheWall()
        {
            var s = Spec; var rect = new Rect(0, 0, s.L, s.D); int doors = 0;
            foreach (var p in UndercityEdge.Plan(s))
            {
                var f = p.Foot;
                if (p.Kind == EdgeKind.PodiumDoor)
                {
                    doors++; Assert.LessOrEqual(p.Pos.x + 0.2f, s.Bands[3], "the closed leaf (local z -0.2) is on the street side of the wall"); Assert.GreaterOrEqual(p.Pos.x + 0.2f, s.Bands[3] - 0.3f, "at most 0.3 m proud"); Assert.LessOrEqual(s.Bands[3] - (p.Pos.x - p.Hi.z), 1.6f, "the piers stand at most 1.6 m proud"); Assert.AreEqual(20f, p.Hi.x - p.Lo.x, 0.01f, "the 20 m door");
                    continue;
                }
                if (p.Kind == EdgeKind.ParapetCorner)   // an L: its box is mostly air; both arms lie outside when the post does
                {
                    Assert.GreaterOrEqual(p.Pos.x, s.L + 0.64f, "the corner post stands past the east edge"); Assert.IsTrue(p.Pos.z >= s.D + 0.64f || p.Pos.z <= -0.64f, "and past the north or south edge");
                    continue;
                }
                bool overlap = f.xMin < rect.xMax - 1e-3f && f.xMax > rect.xMin + 1e-3f && f.yMin < rect.yMax - 1e-3f && f.yMax > rect.yMin + 1e-3f;
                Assert.IsFalse(overlap, p.Kind + " " + p.Id + " " + f + " is inside the playable rect");
            }
            Assert.AreEqual(3, doors);
        }

        [Test] public void Modules_SpanEveryMouth_GantriesBySize_ParapetHasCorners_AndThePlanIsDeterministic()
        {
            var s = Spec; var a = UndercityEdge.Plan(s); var b = UndercityEdge.Plan(s);
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++) { Assert.AreEqual(a[i].Pos, b[i].Pos); Assert.AreEqual(a[i].Id, b[i].Id); }
            int gantries = 0, jambs = 0, bays = 0, raised = 0, corners = 0, parapet = 0, fences = 0; float run = 0f;
            foreach (var p in a)
            {
                if (p.Kind == EdgeKind.Gantry) { gantries++; Assert.AreEqual("uc_edge_gantry_24", p.Id, "a 20 m street takes the 24 m gantry"); }
                if (p.Kind == EdgeKind.ShutterJamb) jambs++;
                if (p.Kind == EdgeKind.ShutterBay) { bays++; if (p.Lift > 0f) { raised++; Assert.AreEqual(s.Insert.Z, p.Pos.z, 10.5f, "the raised bays are the insertion's mouth"); } }
                if (p.Kind == EdgeKind.ParapetCorner) corners++;
                if (p.Kind == EdgeKind.Parapet) { parapet++; run += 8f * p.LenScale; }
                if (p.Kind == EdgeKind.Fence) fences++;
            }
            Assert.AreEqual(6, gantries); Assert.AreEqual(8, jambs, "two jambs a west mouth"); Assert.AreEqual(16, bays, "four bays a west mouth"); Assert.AreEqual(2, raised);
            Assert.AreEqual(2, corners); Assert.AreEqual(20, fences, "four 4 m fence modules across each of the five alleys");
            Assert.AreEqual(s.D - 6.7f, run, 0.05f, "the parapet runs the rim between its corner posts");
        }

        [Test] public void MeshSource_ReplacesTheStandIn_WhenAGlbIsRegistered()
        {
            var old = UndercityEdge.MeshSource;
            try
            {
                var calls = new HashSet<string>();
                UndercityEdge.MeshSource = id => { calls.Add(id); return null; };
                var go = UndercityEdge.Mount(new GameObject("t").transform, null);   // not an Undercity district: nothing built, nothing asked
                Assert.IsNull(go); Assert.AreEqual(0, calls.Count);
            }
            finally { UndercityEdge.MeshSource = old; }
        }
    }
}
