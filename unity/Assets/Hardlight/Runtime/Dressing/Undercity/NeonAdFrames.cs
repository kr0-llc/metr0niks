using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hardlight.Runtime.Dressing
{
    /// <summary>The steel frames of the Undercity's ad screens (Undercity ads slice 3b-1): every screen's NeonAdKit piece, scaled to its quad and set on its canted face (UndercityLandmark.Basis),
    /// merged into ONE opaque vertex-coloured mesh (one draw). A screen's vertices are a range tagged with the screen, so a falling chunk hides its frame in place: the range collapses to a point
    /// (degenerate triangles) in a preallocated array and SetVertices re-uploads it. No new mesh, no allocation. The picture, the strip and the Krew takeover stay in the existing screen mesh.
    /// A mast also gets a kit beam from its footing up behind the frame. View only; asserts the kit on build (NeonAdKit.Require), no null fallback.</summary>
    public sealed class NeonAdFrames
    {
        /// How far a mast's beam is thickened from the kit's 0.26 m, how far the picture plane stands off the frame's lip, and how much of the kit's 0.94 m depth is drawn (the box behind the lit plane; UndercityAdScreens.KitStand moves the face out to show it).
        public const float PostThick = 1.8f, Lift = 0.03f, Depth = 0.6f;

        public Mesh Mesh { get; private set; }
        public int Screens => first.Length;
        public int Vertices => live.Length;
        /// The vertex range of screen k in the merged mesh (count 0: a screen with no frame).
        public int First(int k) => first[k];
        public int Count(int k) => count[k];
        public bool Shown(int k) => !hidden[k];
        /// The vertex positions now (live ones, or collapsed to the screen's pivot).
        public Vector3[] Current => cur;

        int[] first, count; Vector3[] live, cur, pivot; bool[] hidden; bool dirty;

        /// Builds the frames of the plan's screens from the kit. Throws NeonAdKit.MissingMessage when the kit is not there.
        public static NeonAdFrames Build(IList<UndercityLandmark.Screen> plan, NeonAdKit kit)
        {
            if (kit == null) throw new InvalidOperationException(NeonAdKit.MissingMessage);
            int n = plan.Count;
            var o = new NeonAdFrames { first = new int[n], count = new int[n], pivot = new Vector3[n], hidden = new bool[n] };
            var V = new List<Vector3>(); var N = new List<Vector3>(); var C = new List<Color>(); var T = new List<int>();
            var cache = new Dictionary<string, Cut>();
            var topOf = new Dictionary<(float, float), float>();   // one post a shaft: the highest board of each footing carries it
            for (int k = 0; k < n; k++) if (plan[k].Mast) { var key = (plan[k].Pos.x, plan[k].Pos.z); topOf[key] = topOf.TryGetValue(key, out var t) ? Mathf.Max(t, plan[k].Pos.y) : plan[k].Pos.y; }
            for (int k = 0; k < n; k++)
            {
                var s = plan[k]; o.first[k] = V.Count;
                UndercityLandmark.Basis(s, out var right, out var up, out var nf, out var ctr); o.pivot[k] = ctr;
                if (s.Piece == null) continue;
                var p = kit.Get(s.Piece); if (p == null || p.mesh == null) throw new InvalidOperationException(NeonAdKit.MissingMessage + " (piece " + s.Piece + ")");
                var M = s.Corner >= 4 ? Corner(p, s) : Fit(p, s.W, s.H, -right, up, nf, ctr + nf * Lift);
                Append(V, N, C, T, Cut.Of(cache, p), M);
                if (s.Mast && Mathf.Approximately(topOf[(s.Pos.x, s.Pos.z)], s.Pos.y))
                {
                    var post = kit.Get(NeonAdKit.Post); if (post == null || post.mesh == null) throw new InvalidOperationException(NeonAdKit.MissingMessage + " (piece " + NeonAdKit.Post + ")");
                    var back = ctr - nf * 0.35f; var foot = new Vector3(back.x, s.MastFoot, back.z);
                    float h = Mathf.Max(ctr.y - s.MastFoot, 0.5f);
                    Append(V, N, C, T, Cut.Of(cache, post), Matrix4x4.TRS(foot, Quaternion.identity, new Vector3(PostThick, h / Mathf.Max(post.size.y, 0.01f), PostThick)));
                }
                o.count[k] = V.Count - o.first[k];
            }
            o.live = V.ToArray(); o.cur = (Vector3[])o.live.Clone();
            var m = new Mesh { name = "uc neon ad frames" };
            if (V.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(o.live); m.SetNormals(N); m.SetColors(C); m.SetTriangles(T, 0);
            m.RecalculateBounds(); o.Mesh = m;
            return o;
        }

        /// The matrix that seats a rigid kit corner (canonical: vertex at the origin, wings toward -x and -z) on wing A of a corner wrap: its vertex is where the two flat wings meet,
        /// turned a quarter for each way the building's corner points (Dir 4 +x+z, 5 +x-z, 7 -x-z, 6 -x+z).
        public static Matrix4x4 Corner(NeonAdKit.Piece p, in UndercityLandmark.Screen a)
        {
            int dir = a.Corner; float sx = (dir == 4 || dir == 5) ? 1f : -1f, sz = (dir == 4 || dir == 6) ? 1f : -1f;
            var vertex = new Vector3(a.Pos.x + sx * (a.W * 0.5f + Lift), a.Pos.y, a.Pos.z + sz * Lift);
            float turn = dir == 4 ? 0f : dir == 5 ? 90f : dir == 7 ? 180f : 270f;
            float sxz = a.W / Mathf.Max(p.quad.width, 0.01f), sy = a.H / Mathf.Max(p.quad.height, 0.01f);
            return Matrix4x4.TRS(vertex, Quaternion.Euler(0f, turn, 0f), new Vector3(sxz, sy, sxz));
        }

        /// The matrix that seats a piece (origin on its quad's middle, z out of the face) on a screen: the quad scaled to the screen's W by H, the depth at Depth of the kit's own.
        public static Matrix4x4 Fit(NeonAdKit.Piece p, float w, float h, Vector3 xAxis, Vector3 up, Vector3 nf, Vector3 origin)
        {
            float sx = w / Mathf.Max(p.quad.width, 0.01f), sy = h / Mathf.Max(p.quad.height, 0.01f);
            var M = Matrix4x4.identity;
            M.SetColumn(0, new Vector4(xAxis.x * sx, xAxis.y * sx, xAxis.z * sx, 0f));
            M.SetColumn(1, new Vector4(up.x * sy, up.y * sy, up.z * sy, 0f));
            M.SetColumn(2, new Vector4(nf.x * Depth, nf.y * Depth, nf.z * Depth, 0f));
            M.SetColumn(3, new Vector4(origin.x, origin.y, origin.z, 1f));
            return M;
        }

        /// A piece's arrays, read from the mesh once per build.
        sealed class Cut
        {
            public Vector3[] V, N; public Color[] C; public int[] T;
            public static Cut Of(Dictionary<string, Cut> cache, NeonAdKit.Piece p)
            {
                if (cache.TryGetValue(p.id, out var c)) return c;
                return cache[p.id] = new Cut { V = p.mesh.vertices, N = p.mesh.normals, C = p.mesh.colors, T = p.mesh.triangles };
            }
        }

        static void Append(List<Vector3> V, List<Vector3> N, List<Color> C, List<int> T, Cut c, Matrix4x4 M)
        {
            int b = V.Count; var nm = M.inverse.transpose;
            for (int i = 0; i < c.V.Length; i++)
            {
                V.Add(M.MultiplyPoint3x4(c.V[i]));
                N.Add(c.N.Length == c.V.Length ? nm.MultiplyVector(c.N[i]).normalized : Vector3.up);
                C.Add(c.C.Length == c.V.Length ? c.C[i] : Color.gray);
            }
            bool flip = M.determinant < 0f;   // a mirrored seat turns the winding inside out: put it back
            for (int i = 0; i < c.T.Length; i += 3)
            {
                T.Add(b + c.T[i]); T.Add(b + c.T[i + (flip ? 2 : 1)]); T.Add(b + c.T[i + (flip ? 1 : 2)]);
            }
        }

        /// Shows or hides screen k's frame in place; returns whether it changed. Call Apply once after a batch.
        public bool Set(int k, bool shown)
        {
            if (hidden[k] == !shown) return false;
            hidden[k] = !shown; int a = first[k], c = count[k];
            if (shown) Array.Copy(live, a, cur, a, c);
            else { var p = pivot[k]; for (int i = 0; i < c; i++) cur[a + i] = p; }
            if (c > 0) dirty = true;
            return true;
        }

        /// Uploads the changed positions (SetVertices of the preallocated array: no managed allocation).
        public void Apply()
        {
            if (!dirty || Mesh == null) return;
            Mesh.SetVertices(cur); dirty = false;
        }
    }
}
