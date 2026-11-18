using UnityEngine;

namespace Hardlight.Runtime
{
    // A two-bone IK solve (root -> mid -> end) with a pole hint, as pure functions: no transforms, no state. Code review "Animation"
    // Phase 0 helper; the Warden's legs use it (WardenGait), any two-bone limb can.
    public static class TwoBone
    {
        /// Where the mid joint and the end go so the end reaches target from root, with bone lengths l1 and l2, the mid bending toward pole.
        /// A target out of reach (or too close) is clamped along the root-to-target line; end is the clamped point.
        public static void Solve(Vector3 root, float l1, float l2, Vector3 target, Vector3 pole, out Vector3 mid, out Vector3 end)
        {
            Vector3 d = target - root;
            float dist = d.magnitude;
            Vector3 bend = pole - root;
            Vector3 dir;
            if (dist < 1e-6f) { dir = bend.sqrMagnitude > 1e-12f ? Any(bend) : Vector3.down; dist = 0f; }
            else dir = d / dist;
            float lo = Mathf.Abs(l1 - l2) + 1e-4f, hi = l1 + l2 - 1e-4f;
            float c = Mathf.Clamp(dist, lo, hi);
            end = root + dir * c;
            // law of cosines: the mid's foot along dir, and its height off the line
            float x = (l1 * l1 - l2 * l2 + c * c) / (2f * c);
            float h = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - x * x));
            bend -= dir * Vector3.Dot(bend, dir);
            if (bend.sqrMagnitude < 1e-12f) bend = Any(dir);
            bend.Normalize();
            mid = root + dir * x + bend * h;
        }

        /// The rotation that carries the frame (fromDir, fromSide) onto (toDir, toSide): side is any vector off the dir.
        public static Quaternion Carry(Vector3 fromDir, Vector3 fromSide, Vector3 toDir, Vector3 toSide)
            => Quaternion.LookRotation(toDir, toSide) * Quaternion.Inverse(Quaternion.LookRotation(fromDir, fromSide));

        /// The full solve on a rest chain a0 -> b0 -> c0 (root, mid, end at rest) with the root at a0: the world-frame rotation deltas for the
        /// upper bone (about a0) and the lower bone (about the new mid), so posed rotation = delta * rest rotation. The bend plane's normal is kept
        /// on the same side as the rest's, so the limb never flips through itself; a rest chain that is straight uses the pole for its plane.
        public static void Rotations(Vector3 a0, Vector3 b0, Vector3 c0, Vector3 target, Vector3 pole,
            out Quaternion upper, out Quaternion lower, out Vector3 mid, out Vector3 end)
        {
            Vector3 u0 = b0 - a0, l0 = c0 - b0;
            Solve(a0, u0.magnitude, l0.magnitude, target, pole, out mid, out end);
            Vector3 n0 = Vector3.Cross(u0, l0);
            if (n0.sqrMagnitude < 1e-12f) n0 = Vector3.Cross(u0, pole - a0);
            if (n0.sqrMagnitude < 1e-12f) n0 = Any(u0);
            Vector3 u1 = mid - a0, l1 = end - mid;
            Vector3 n1 = Vector3.Cross(u1, l1);
            if (n1.sqrMagnitude < 1e-12f) n1 = Vector3.Cross(u1, pole - a0);
            if (n1.sqrMagnitude < 1e-12f) n1 = n0;
            upper = Carry(u0, n0, u1, n1);
            lower = Carry(l0, n0, l1, n1);
        }

        // a unit vector perpendicular to v
        static Vector3 Any(Vector3 v)
        {
            var p = Vector3.Cross(v, Mathf.Abs(v.y) < 0.9f * v.magnitude ? Vector3.up : Vector3.right);
            return p.sqrMagnitude > 1e-12f ? p.normalized : Vector3.forward;
        }
    }
}
