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

        /// The same with a ceiling: the mid joint never goes above ceilingY (y up). Too high, it swings round the root-to-end axis to the
        /// nearest height that is allowed, on the side toward away (a struct that must not rise into a body above it); if no point of the
        /// circle is that low, the lowest one.
        public static void Solve(Vector3 root, float l1, float l2, Vector3 target, Vector3 pole, float ceilingY, Vector3 away, out Vector3 mid, out Vector3 end)
        {
            Solve(root, l1, l2, target, pole, out mid, out end);
            if (mid.y <= ceilingY) return;
            Vector3 dir = end - root; float c = dir.magnitude; if (c < 1e-6f) return; dir /= c;
            float x = (l1 * l1 - l2 * l2 + c * c) / (2f * c), h = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - x * x));
            if (h < 1e-6f) return;
            Vector3 centre = root + dir * x;
            Vector3 e1 = mid - centre; e1 /= h;
            Vector3 e2 = Vector3.Cross(dir, e1);
            // height on the circle: centre.y + h (cos f e1.y + sin f e2.y) = centre.y + h A cos(f - f0)
            float A = Mathf.Sqrt(e1.y * e1.y + e2.y * e2.y);
            if (A < 1e-6f) return;
            float f0 = Mathf.Atan2(e2.y, e1.y);
            float q = (ceilingY - centre.y) / (h * A);
            float best = f0 + Mathf.PI;   // the lowest point
            if (q > -1f)
            {
                float d = Mathf.Acos(Mathf.Clamp(q, -1f, 1f));
                float fa = f0 + d, fb = f0 - d;
                Vector3 ka = Mathf.Cos(fa) * e1 + Mathf.Sin(fa) * e2, kb = Mathf.Cos(fb) * e1 + Mathf.Sin(fb) * e2;
                best = Vector3.Dot(ka, away) >= Vector3.Dot(kb, away) ? fa : fb;
            }
            mid = centre + h * (Mathf.Cos(best) * e1 + Mathf.Sin(best) * e2);
        }

        /// The mid joint where the upper bone points as near prefer as the circle of solutions allows (prefer: the upper bone's rest direction keeps
        /// the joint as close to its rest as it can be), under the ceiling as above. At the rest target it gives the rest mid joint exactly.
        public static void SolvePrefer(Vector3 root, float l1, float l2, Vector3 target, Vector3 prefer, float ceilingY, Vector3 away, out Vector3 mid, out Vector3 end)
        {
            // any pole on the preferred side, then turn round the circle to the nearest direction
            Solve(root, l1, l2, target, root + prefer, out mid, out end);
            Vector3 dir = end - root; float c = dir.magnitude; if (c < 1e-6f) return; dir /= c;
            float x = (l1 * l1 - l2 * l2 + c * c) / (2f * c), h = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - x * x));
            if (h < 1e-6f) return;
            Vector3 centre = root + dir * x;
            Vector3 e1 = (mid - centre) / h, e2 = Vector3.Cross(dir, e1);
            float f = Mathf.Atan2(Vector3.Dot(e2, prefer), Vector3.Dot(e1, prefer));
            mid = centre + h * (Mathf.Cos(f) * e1 + Mathf.Sin(f) * e2);
            if (mid.y > ceilingY) Solve(root, l1, l2, target, mid, ceilingY, away, out mid, out end);
        }

        /// Rotations with SolvePrefer's mid joint.
        public static void RotationsPrefer(Vector3 a0, Vector3 b0, Vector3 c0, Vector3 target, float ceilingY, Vector3 away,
            out Quaternion upper, out Quaternion lower, out Vector3 mid, out Vector3 end)
        {
            Vector3 u0 = b0 - a0, l0 = c0 - b0;
            SolvePrefer(a0, u0.magnitude, l0.magnitude, target, u0.normalized, ceilingY, away, out mid, out end);
            Frames(a0, u0, l0, mid, end, b0, out upper, out lower);
        }

        static void Frames(Vector3 a0, Vector3 u0, Vector3 l0, Vector3 mid, Vector3 end, Vector3 pole, out Quaternion upper, out Quaternion lower)
        {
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

        /// The rotation that carries the frame (fromDir, fromSide) onto (toDir, toSide): side is any vector off the dir.
        public static Quaternion Carry(Vector3 fromDir, Vector3 fromSide, Vector3 toDir, Vector3 toSide)
            => Quaternion.LookRotation(toDir, toSide) * Quaternion.Inverse(Quaternion.LookRotation(fromDir, fromSide));

        /// The full solve on a rest chain a0 -> b0 -> c0 (root, mid, end at rest) with the root at a0: the world-frame rotation deltas for the
        /// upper bone (about a0) and the lower bone (about the new mid), so posed rotation = delta * rest rotation. The bend follows the pole; it
        /// matches the rest's bend side only if the pole sits on that side (the caller's job). A rest chain that is straight uses the pole for its plane.
        public static void Rotations(Vector3 a0, Vector3 b0, Vector3 c0, Vector3 target, Vector3 pole,
            out Quaternion upper, out Quaternion lower, out Vector3 mid, out Vector3 end)
            => Rotations(a0, b0, c0, target, pole, float.PositiveInfinity, Vector3.zero, out upper, out lower, out mid, out end);

        /// Rotations with the mid joint's ceiling (see Solve).
        public static void Rotations(Vector3 a0, Vector3 b0, Vector3 c0, Vector3 target, Vector3 pole, float ceilingY, Vector3 away,
            out Quaternion upper, out Quaternion lower, out Vector3 mid, out Vector3 end)
        {
            Vector3 u0 = b0 - a0, l0 = c0 - b0;
            Solve(a0, u0.magnitude, l0.magnitude, target, pole, ceilingY, away, out mid, out end);
            Frames(a0, u0, l0, mid, end, pole, out upper, out lower);
        }

        // a unit vector perpendicular to v
        static Vector3 Any(Vector3 v)
        {
            var p = Vector3.Cross(v, Mathf.Abs(v.y) < 0.9f * v.magnitude ? Vector3.up : Vector3.right);
            return p.sqrMagnitude > 1e-12f ? p.normalized : Vector3.forward;
        }
    }
}
