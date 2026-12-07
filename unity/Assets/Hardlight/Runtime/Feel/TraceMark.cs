using UnityEngine;

namespace Hardlight.Runtime.Feel
{
    /// kr0 report e6da3e19 (2026-12-07): "the glowing yellow blob of trace is ugly. improve the look and feel." The old mark was a spinning amber
    /// sphere stretched to 5 by 10 m over each traced enemy. Now a traced enemy wears a lock-on: four thin corner brackets that frame its body,
    /// facing the camera and drawn over walls (NetMark), with a small hollow diamond tag above. It snaps in from wide when the sweep reaches the
    /// enemy, closes in slowly as the reveal runs down, and blinks in its last 2 s. Its colour is the Trace signal colour (ColorVision.ScanPath),
    /// so it stays apart from State red under every colour-vision mode. Views only; the numbers here are pure so EditMode can test them.
    public static class TraceMark
    {
        public const float Arm = 0.2f;          // bracket arm, as a share of the frame's side
        public const float Thick = 0.035f;      // line thickness, as a share of the frame's side
        public const float SnapTime = 0.22f;    // s the brackets take to close from wide onto the enemy
        public const float SnapFrom = 1.7f;     // how wide they start
        public const float BlinkTime = 2f;      // s left when the mark starts to blink
        public const float MinSide = 2.4f, MaxSide = 14f;   // m, the frame's side

        /// The frame's side in metres for an enemy of radius r and height h: its body with a margin, square.
        public static float Side(float r, float h) => Mathf.Clamp(Mathf.Max(2f * r, h) * 1.25f + 0.8f, MinSide, MaxSide);

        /// The scale over the side: snaps in over SnapTime from SnapFrom, then closes from 1 to 0.85 as life (1 to 0) runs down. Reduced: no snap.
        public static float Scale(float age, float life, bool reduced)
        {
            float close = 0.85f + 0.15f * Mathf.Clamp01(life);
            if (reduced || age >= SnapTime) return close;
            float u = Mathf.Clamp01(age / SnapTime); u = 1f - (1f - u) * (1f - u);   // ease out
            return Mathf.Lerp(SnapFrom, close, u);
        }

        /// False on the off beats of the last BlinkTime seconds (6 a second). Reduced effects hold it steady.
        public static bool Shown(float secondsLeft, float t, bool reduced)
        {
            if (reduced || secondsLeft > BlinkTime) return true;
            return Mathf.Repeat(t * 6f, 1f) < 0.6f;
        }

        static Mesh mesh;
        /// The unit mark in the XY plane: brackets on a 1 by 1 square centred on the origin, the tag above it. Shared, built once.
        public static Mesh Shape
        {
            get
            {
                if (mesh != null) return mesh;
                var v = new System.Collections.Generic.List<Vector3>(); var tri = new System.Collections.Generic.List<int>();
                void Quad(float x0, float y0, float x1, float y1)
                {
                    int b = v.Count;
                    v.Add(new Vector3(x0, y0)); v.Add(new Vector3(x1, y0)); v.Add(new Vector3(x1, y1)); v.Add(new Vector3(x0, y1));
                    tri.Add(b); tri.Add(b + 1); tri.Add(b + 2); tri.Add(b); tri.Add(b + 2); tri.Add(b + 3);
                }
                const float h = 0.5f;
                for (int sx = -1; sx <= 1; sx += 2)
                    for (int sy = -1; sy <= 1; sy += 2)
                    {
                        float cx = sx * h, cy = sy * h;
                        Quad(Mathf.Min(cx, cx - sx * Arm), Mathf.Min(cy, cy - sy * Thick), Mathf.Max(cx, cx - sx * Arm), Mathf.Max(cy, cy - sy * Thick));   // along x
                        Quad(Mathf.Min(cx, cx - sx * Thick), Mathf.Min(cy, cy - sy * Arm), Mathf.Max(cx, cx - sx * Thick), Mathf.Max(cy, cy - sy * Arm));   // along y
                    }
                // the tag: a hollow diamond above the frame
                float ty = h + 0.2f, w = 0.1f, ht = 0.13f, k = 0.45f;
                var outer = new[] { new Vector3(0, ty + ht), new Vector3(w, ty), new Vector3(0, ty - ht), new Vector3(-w, ty) };
                int o = v.Count;
                for (int i = 0; i < 4; i++) v.Add(outer[i]);
                for (int i = 0; i < 4; i++) v.Add(new Vector3(outer[i].x * k, ty + (outer[i].y - ty) * k));
                for (int i = 0; i < 4; i++)
                {
                    int a = o + i, b = o + (i + 1) % 4, ai = a + 4, bi = b + 4;
                    tri.Add(a); tri.Add(b); tri.Add(bi); tri.Add(a); tri.Add(bi); tri.Add(ai);
                }
                mesh = new Mesh { name = "hl trace mark" };
                mesh.SetVertices(v); mesh.SetTriangles(tri, 0);
                var n = new Vector3[v.Count]; for (int i = 0; i < n.Length; i++) n[i] = Vector3.back; mesh.normals = n;
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
