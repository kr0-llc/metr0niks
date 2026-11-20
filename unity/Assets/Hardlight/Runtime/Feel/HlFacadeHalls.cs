using System.Collections.Generic;
using Hardlight.Gen;
using UnityEngine;

namespace Hardlight.Runtime.Feel
{
    // The Foundry halls the facade kind 6 is drawn on (tech-artist, reviewer round 1 must-fix 2 on Foundry kit slice 2b; city-planning
    // section 13: the furnace band is "on the long faces" and the flank shed has none). Kind 6 is set on a band's shared Slate material,
    // so the shader asks which hall a face belongs to: HlFacade.hlsl HlHallFace reads the global array this feeds, and FaceAt is its C#
    // twin (the tests read it). A plain global float4 array and a count: no keyword, no variant, no new material. Look only.
    public static class HlFacadeHalls
    {
        /// The most halls the shader reads (HL_HALL_MAX) and how far off a rect's edge a face still counts (HL_HALL_EDGE, metres).
        public const int Max = 16;
        public const float Edge = 0.25f;
        public const int NotAHall = 0, ShortFace = 1, LongFace = 2;

        static readonly int RectsId = Shader.PropertyToID("_HlHallRects"), CountId = Shader.PropertyToID("_HlHallCount");
        static readonly Vector4[] buf = new Vector4[Max];   // the full length every time: Unity fixes a global array's size on first set

        /// The count last fed (tests).
        public static int Count { get; private set; }

        /// Feeds the halls' world rects (x0, z0, x1, z1 in metres; the district's grid is world metres). Null or empty clears them. More than
        /// Max: the first Max are kept and a warning is logged (the rest fall back to the band's own kind, never a strip on the wrong wall).
        public static void Feed(IList<Rect2> halls)
        {
            int n = halls == null ? 0 : Mathf.Min(halls.Count, Max);
            if (halls != null && halls.Count > Max) Debug.LogWarning($"[kit] {halls.Count} halls, the facade reads {Max}");
            for (int i = 0; i < Max; i++) buf[i] = i < n ? new Vector4(halls[i].X0, halls[i].Z0, halls[i].X1, halls[i].Z1) : Vector4.zero;
            Shader.SetGlobalVectorArray(RectsId, buf);
            Shader.SetGlobalFloat(CountId, n);
            Count = n;
        }

        /// HlHallFace's twin: LongFace on a hall's long face, ShortFace on its short face, NotAHall elsewhere (normal n, world point ws).
        public static int FaceAt(Vector3 ws, Vector3 n, IList<Rect2> halls)
        {
            if (halls == null) return NotAHall;
            bool facesZ = Mathf.Abs(n.z) > Mathf.Abs(n.x);
            int cnt = Mathf.Min(halls.Count, Max);
            for (int i = 0; i < cnt; i++)
            {
                var r = halls[i];
                if (ws.x >= r.X0 - Edge && ws.x <= r.X1 + Edge && ws.z >= r.Z0 - Edge && ws.z <= r.Z1 + Edge)
                    return (facesZ ? r.W >= r.D : r.D >= r.W) ? LongFace : ShortFace;
            }
            return NotAHall;
        }

        /// Whether a face draws the furnace strip (kind 6's glow): a hall's long face only.
        public static bool Strip(Vector3 ws, Vector3 n, IList<Rect2> halls) => FaceAt(ws, n, halls) == LongFace;
    }
}
