using Hardlight.Gen;
using UnityEngine;

namespace Hardlight.Runtime
{
    /// <summary>
    /// kr0 2026-11-29: "I don't want to see the enemies through cover" (reports 1c84208c, 2b0c7b48). The camera cutaway (the stipple cone that
    /// fades the walls between the lens and my mech) also let the enemies behind those walls show through its holes. The rule: an enemy is not
    /// drawn while the line from the camera to it is blocked by a solid cell of the district, at its centre AND its top (a body half out from
    /// behind a pillar still shows). The cutaway still opens for my mech and the co-op mechs (mechs are never asked here). The exception is
    /// Trace (<c>traced</c>, the enemy's Ping timer above 0): its 8 s through-wall reveal draws the marks (HlPowerFx) and the body is not forced off.
    /// View only; the sim never reads it. Pure so a test can feed a hand-made grid.
    /// </summary>
    public static class EnemyCover
    {
        /// <summary>Metres shaved off the camera-to-enemy line at the enemy's end, so the enemy's own cell and the floor it stands on never cover it.</summary>
        public const float EndPad = 0.5f;

        /// <summary>True when the enemy at (x, centreY, z) with the given radius and half height (top = centreY + halfH) is hidden from the lens at cam.</summary>
        public static bool Hidden(VoxelGrid grid, Vector3 cam, float x, float centreY, float z, float radius, float halfH, bool traced)
        {
            if (grid == null || traced) return false;
            if (!Blocked(grid, cam, x, centreY, z, radius)) return false;
            if (!Blocked(grid, cam, x, centreY + Mathf.Max(0.5f, halfH), z, radius)) return false;
            // kr0 2026-12-01 (cae739d3, "the elite sometimes becomes invisible while fighting it"): a wide body (the Elite, the Juggernaut) round a
            // corner had its centre and top behind the wall while a shoulder stood in plain view. Its two sides, SideShare of the radius out across
            // the line of sight, must be covered too.
            float vx = x - cam.x, vz = z - cam.z, l = Mathf.Sqrt(vx * vx + vz * vz);
            if (l < 1e-3f || radius < SideMinRadius) return true;
            float sx = -vz / l * radius * SideShare, sz = vx / l * radius * SideShare;
            return Blocked(grid, cam, x + sx, centreY, z + sz, radius) && Blocked(grid, cam, x - sx, centreY, z - sz, radius);
        }

        /// <summary>How far out the side checks sit (a share of the radius), and the smallest radius that gets them (a drone's centre is enough).</summary>
        public const float SideShare = 0.85f, SideMinRadius = 1f;

        static bool Blocked(VoxelGrid grid, Vector3 cam, float x, float y, float z, float radius)
        {
            float dx = x - cam.x, dy = y - cam.y, dz = z - cam.z, d = Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
            float reach = d - EndPad - Mathf.Min(radius, 2f);
            if (reach <= 0.5f) return false;
            if (grid.Get(Mathf.FloorToInt(cam.x), Mathf.FloorToInt(cam.y), Mathf.FloorToInt(cam.z)) != 0) return false;   // a lens inside a block shows what it shows: never hide on a bad ray
            return grid.Raycast(cam.x, cam.y, cam.z, dx, dy, dz, reach, out _, out _, out _);
        }
    }
}
