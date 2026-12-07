using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Ui
{
    // A dashed outline lying on the ground (an ink dash ring, square or line), rebuilt each frame as one small mesh.
    // The Netsight footprints use it: a Blackout circle, a Ping radius, a Decoy stop ring, the cast range line.
    // Drawn with the NetMark material, so it shows over walls like the rest of the overlay.
    public sealed class NetsightDash
    {
        public readonly GameObject Go;
        readonly Mesh mesh; readonly List<Vector3> verts = new List<Vector3>(256); readonly List<int> tris = new List<int>(384);
        public const int MaxDashes = 96;
        static readonly Vector3[] pts = new Vector3[72];
        static readonly float[] cum = new float[73];

        public NetsightDash(Transform parent, Material mat, string name)
        {
            Go = new GameObject(name);
            Go.transform.SetParent(parent, false);
            mesh = new Mesh { name = "netsight dash" }; mesh.MarkDynamic();
            Go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = Go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
        }

        public void Hide() { if (Go.activeSelf) Go.SetActive(false); }
        public void Destroy() { if (mesh != null) Object.Destroy(mesh); if (Go != null) Object.Destroy(Go); }

        /// A dash count for a loop of this length: dashes of about `dash` metres with `gap` between, capped.
        public static int DashCount(float length, float dash, float gap) => Mathf.Clamp(Mathf.RoundToInt(length / (dash + gap)), 4, MaxDashes);

        public void Ring(Vector3 c, float r, float width, float dash, float gap, float phase)
        {
            int n = 64;
            for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2f / n; pts[i] = c + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); }
            Walk(n, true, c, width, dash, gap, phase);
        }

        public void Square(Vector3 c, float h, float width, float dash, float gap, float phase)
        {
            pts[0] = c + new Vector3(-h, 0, -h); pts[1] = c + new Vector3(-h, 0, h); pts[2] = c + new Vector3(h, 0, h); pts[3] = c + new Vector3(h, 0, -h);
            Walk(4, true, c, width, dash, gap, phase);
        }

        /// An axis-aligned rectangle on the ground at height y (a crew hazard's rect, GDD-D206).
        public void Rect(float x0, float z0, float x1, float z1, float y, float width, float dash, float gap, float phase)
        {
            pts[0] = new Vector3(x0, y, z0); pts[1] = new Vector3(x0, y, z1); pts[2] = new Vector3(x1, y, z1); pts[3] = new Vector3(x1, y, z0);
            Walk(4, true, new Vector3((x0 + x1) * 0.5f, y, (z0 + z1) * 0.5f), width, dash, gap, phase);
        }

        public void Line(Vector3 a, Vector3 b, float width, float dash, float gap, float phase)
        {
            pts[0] = a; pts[1] = b;
            Walk(2, false, (a + b) * 0.5f, width, dash, gap, phase);
        }

        // Walk the polyline in dash-and-gap steps and write one quad per dash.
        void Walk(int n, bool closed, Vector3 centre, float width, float dash, float gap, float phase)
        {
            int segs = closed ? n : n - 1;
            cum[0] = 0;
            for (int i = 0; i < segs; i++) cum[i + 1] = cum[i] + Vector3.Distance(pts[i], pts[(i + 1) % n]);
            float total = cum[segs];
            verts.Clear(); tris.Clear();
            if (total < 0.01f) { Hide(); return; }
            float period = dash + gap; if (period < 0.2f) period = 0.2f;
            int count = Mathf.Min(MaxDashes, Mathf.CeilToInt(total / period));
            float off = Mathf.Repeat(phase, period);
            for (int k = 0; k < count; k++)
            {
                float s0 = k * period + off - period, s1 = s0 + dash;
                if (s1 <= 0 || s0 >= total) continue;
                s0 = Mathf.Max(0, s0); s1 = Mathf.Min(total, s1);
                Vector3 a = At(s0, segs, n), b = At(s1, segs, n);
                var dir = b - a; if (dir.sqrMagnitude < 1e-6f) continue; dir.Normalize();
                var side = new Vector3(-dir.z, 0, dir.x);
                if (side.sqrMagnitude < 0.01f) side = Upright();   // a vertical dash (a Trace beacon): face the camera, or it has no width
                side *= width * 0.5f;
                int v = verts.Count;
                verts.Add(a - side); verts.Add(a + side); verts.Add(b + side); verts.Add(b - side);
                tris.Add(v); tris.Add(v + 1); tris.Add(v + 2); tris.Add(v); tris.Add(v + 2); tris.Add(v + 3);
            }
            mesh.Clear();
            mesh.SetVertices(verts); mesh.SetTriangles(tris, 0, false);
            mesh.bounds = new Bounds(centre, new Vector3(400, 200, 400));
            if (!Go.activeSelf) Go.SetActive(true);
        }

        /// The sideways axis for a vertical dash: the game camera's right, flat (Vector3.right with no camera).
        static Vector3 Upright()
        {
            var cam = Camera.main;
            if (cam == null) return Vector3.right;
            var r = cam.transform.right; r.y = 0f;
            return r.sqrMagnitude > 1e-4f ? r.normalized : Vector3.right;
        }

        static Vector3 At(float s, int segs, int n)
        {
            int i = 0; while (i < segs - 1 && cum[i + 1] < s) i++;
            float t = (s - cum[i]) / Mathf.Max(1e-5f, cum[i + 1] - cum[i]);
            return Vector3.Lerp(pts[i], pts[(i + 1) % n], Mathf.Clamp01(t));
        }
    }
}
