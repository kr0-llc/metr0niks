using Hardlight.Gen;
using UnityEngine;

namespace Hardlight.Runtime.Dressing
{
    /// District 1 item 6 (`look covertone`, tech-artist 2026-11-30): what stops a mech reads at a glance from the chase camera. A prop that stands over
    /// a solid voxel (the mech's real collision) lifts its up-facing faces by Lift of HSV value; clutter that never blocks (trampled props, crates,
    /// cones) drops by Drop toward the asphalt. Vertex colour only: no draw, no pass. Pure, view only; it reads the grid, never writes the sim.
    public static class CoverTone
    {
        public const float Lift = 0.12f, Drop = -0.08f, UpFacing = 0.5f;
        /// The cells over the floor a solid voxel blocks a mech in (the knee to the hip of a mech; a kerb under it does not count).
        public const int BlockLo = 1, BlockHi = 3;

        /// The colour of one vertex (sRGB colour c, normal n): solid lifts only faces that look up; non-solid steps every face down.
        public static Color Of(bool solid, Color c, Vector3 n)
        {
            if (solid && n.y < UpFacing) return c;
            Color.RGBToHSV(c, out float h, out float s, out float v);
            var o = Color.HSVToRGB(h, s, Mathf.Clamp01(v + (solid ? Lift : Drop))); o.a = c.a; return o;
        }

        /// True when a solid voxel stands in the footprint (centre at, half sizes half.x along yaw's right, half.y along its forward) between
        /// BlockLo and BlockHi cells over the floor cell floorY: the prop marks something a mech cannot walk through.
        public static bool Blocks(VoxelGrid g, Vector3 at, Vector2 half, float yaw, int floorY)
        {
            if (g == null) return false;
            var q = Quaternion.Euler(0f, yaw, 0f); var r = q * Vector3.right; var f = q * Vector3.forward;
            for (float a = -half.x; a <= half.x + 1e-3f; a += 0.5f)
                for (float b = -half.y; b <= half.y + 1e-3f; b += 0.5f)
                {
                    var p = at + r * a + f * b; int x = Mathf.FloorToInt(p.x), z = Mathf.FloorToInt(p.z);
                    for (int y = floorY + BlockLo; y <= floorY + BlockHi; y++) if (g.InBounds(x, y, z) && g.Get(x, y, z) != 0) return true;
                }
            return false;
        }

        /// Recolours the vertices from 'from' on of b (linear colours, as MeshB stores them) under CoverTone. No-op when the switch is off.
        internal static void Apply(HlDressing.MeshB b, int from, bool solid)
        {
            if (!LookProfile.CoverTone) return;
            for (int i = from; i < b.C.Count; i++)
            {
                var lin = b.C[i]; float a = lin.a; var g = lin.gamma; g.a = a;
                var o = Of(solid, g, i < b.N.Count ? b.N[i] : Vector3.up).linear; o.a = a; b.C[i] = o;
            }
        }
    }
}
