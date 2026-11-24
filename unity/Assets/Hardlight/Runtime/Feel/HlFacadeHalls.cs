using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Dressing;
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

        static readonly int RectsId = Shader.PropertyToID("_HlHallRects"), CountId = Shader.PropertyToID("_HlHallCount"),
            WarmId = Shader.PropertyToID("_HlHallWarm"), WarmTrimId = Shader.PropertyToID("_HlHallWarmTrim");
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
            if (!hooked) { LookProfile.Changed += SyncWarm; hooked = true; }
            SyncWarm();
        }

        // Warm far halls (reviewer round 2 should-fix 2 on Foundry kit slice 2b): under `look kitwalls warm` the kit's halls are brown
        // (DistrictView.KitWarmMass, KitWarmTrim) out to the kit ring, and past it the voxel face (kind 6) was the band's Slate, so the
        // halls popped from brown to blue at 160 m (96 m on the web since the 2026-11-21 budget ruling). The shader now tints kind 6 inside the hall rects toward the same
        // pair: the mass on the walls (the 8 m base keeps kind 6's 0.72 shade, as KitBaseShade), the trim on the 8 to 8.8 m belt (the
        // hall recipe's Rust trim). Fed here from LookProfile.KitWarm on every Feed and every LookProfile.Changed: two global vectors, no
        // keyword, no variant, no material. Off (slate): alpha 0 and the face is exactly as before.
        static bool hooked;
        /// Whether the warm tint is on (tests): the last value pushed to _HlHallWarm.a.
        public static bool WarmOn { get; private set; }

        /// The warm pair as the shader reads it (linear, tone 1 as DistrictView.KitWallColours draws a hall's mass and trim), alpha 1 on, 0 off.
        public static Vector4 WarmMass(bool on) { var c = (Dressing.FoundryPalette.Active ? Dressing.FoundryPalette.HallMass : DistrictView.KitWarmMass).linear; return new Vector4(c.r, c.g, c.b, on ? 1f : 0f); }
        public static Vector4 WarmTrim() { var c = (Dressing.FoundryPalette.Active ? Dressing.FoundryPalette.HallTrim : DistrictView.KitWarmTrim).linear; return new Vector4(c.r, c.g, c.b, 1f); }

        /// Pushes LookProfile.KitWarm to the shader (idempotent; LookProfile.Changed calls it).
        public static void SyncWarm()
        {
            bool on = LookProfile.KitWarm;
            Shader.SetGlobalVector(WarmId, WarmMass(on));
            Shader.SetGlobalVector(WarmTrimId, WarmTrim());
            WarmOn = on;
        }

        /// The C# twin of HlHallWarm (HlFacade.hlsl): the albedo a kind 6 hall face draws under the warm tint, from the albedo the
        /// Slate material gave (base colour times its texture, wash and grime), that base colour, and the height. The belt's trim is
        /// divided by kind 6's belt tint, so after the tint it lands on the trim itself.
        public static Vector3 WarmAlbedo(Vector3 albedo, Vector3 baseCol, float y)
        {
            Vector4 m = WarmMass(true), t = WarmTrim();
            bool belt = y >= 8f && y <= 8.8f;
            Vector3 c = belt ? new Vector3(t.x / BeltTint.x, t.y / BeltTint.y, t.z / BeltTint.z) : new Vector3(m.x, m.y, m.z);
            return new Vector3(albedo.x / Mathf.Max(baseCol.x, 1e-3f) * c.x, albedo.y / Mathf.Max(baseCol.y, 1e-3f) * c.y, albedo.z / Mathf.Max(baseCol.z, 1e-3f) * c.z);
        }
        /// Kind 6's belt tint (HlFacade.hlsl, o.tint on 8 to 8.8 m).
        public static readonly Vector3 BeltTint = new Vector3(1.12f, 0.8f, 0.74f);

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
