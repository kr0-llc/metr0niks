using System.Collections.Generic;
using UnityEngine;

namespace Hardlight.Runtime.CityMap
{
    // The one generic block layout every district uses on the city map for now (GDD-D230 (3), kr0: "we can use the same generic block layout
    // for now"), from the Ops Orbit lab: a 10 x 10 lattice of 24 m street blocks, towers off the route, the route a polyline from the insertion
    // to the Uplink. An op's steps sit on the route at even shares of its length, the last at its end (the Uplink). Local metres, view only.
    public static class DistrictLayout
    {
        public const int Cells = 10;
        public const float Cell = 24f, Size = Cells * Cell, RouteClear = 20f, UplinkHeight = 48f;
        /// The route on the ground (x, z), from the insertion (first point) to the Uplink (last).
        public static readonly Vector2[] Route = { new Vector2(223, 223), new Vector2(206, 168), new Vector2(154, 154), new Vector2(144, 101), new Vector2(91, 86), new Vector2(43, 36) };
        public static Vector2 Insertion => Route[0];
        public static readonly Vector3 Centre = new Vector3(132f, 18f, 128f);   // where the district camera looks: the route between the insertion and the Uplink

        public static float Length()
        {
            float l = 0f; for (int i = 1; i < Route.Length; i++) l += Vector2.Distance(Route[i - 1], Route[i]);
            return l;
        }

        /// The point at share u (0 the insertion, 1 the Uplink) along the route.
        public static Vector2 At(float u)
        {
            float want = Mathf.Clamp01(u) * Length();
            for (int i = 1; i < Route.Length; i++)
            {
                float seg = Vector2.Distance(Route[i - 1], Route[i]);
                if (want <= seg || i == Route.Length - 1) return Vector2.Lerp(Route[i - 1], Route[i], seg > 0f ? Mathf.Clamp01(want / seg) : 1f);
                want -= seg;
            }
            return Route[Route.Length - 1];
        }

        /// Where each of n steps stands on the route: step i at share (i + 1) / n, so the last is the Uplink at the route's end.
        public static Vector2[] Steps(int n)
        {
            var p = new Vector2[Mathf.Max(0, n)];
            for (int i = 0; i < p.Length; i++) p[i] = At((i + 1) / (float)n);
            return p;
        }

        /// The ground distance from a point to the route.
        public static float RouteDistance(Vector2 p)
        {
            float best = 1e9f;
            for (int i = 0; i < Route.Length - 1; i++)
            {
                Vector2 a = Route[i], b = Route[i + 1], ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
            }
            return best;
        }

        public struct Block { public Vector3 Centre, Size; }

        /// The towers: one per block off the route (a few lots empty), seeded so every visit draws the same city.
        public static List<Block> Blocks(int seed = 11)
        {
            var list = new List<Block>(); var rnd = new System.Random(seed);
            for (int cx = 0; cx < Cells; cx++) for (int cz = 0; cz < Cells; cz++)
                {
                    var c = new Vector2(cx * Cell + Cell * 0.5f, cz * Cell + Cell * 0.5f);
                    double v = rnd.NextDouble(); float w = 12f + (float)rnd.NextDouble() * 6f, d = 12f + (float)rnd.NextDouble() * 6f;
                    if (RouteDistance(c) < RouteClear || v < 0.12) continue;
                    float h = 5f + (float)(v * v) * 36f + (cx + cz < 6 ? 10f : 0f);
                    list.Add(new Block { Centre = new Vector3(c.x, h * 0.5f, c.y), Size = new Vector3(w, h, d) });
                }
            return list;
        }
    }
}
