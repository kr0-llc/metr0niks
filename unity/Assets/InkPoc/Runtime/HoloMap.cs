using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace InkPoc
{
    /// The small holographic minimap: building footprints as cyan line boxes, the street grid, orange enemy
    /// signatures and the pink player arrow, centred on the player and turned so the camera's forward is up.
    public class HoloMap : MaskableGraphic
    {
        public List<Rect> Footprints;
        public Transform Player;
        public float Yaw;
        public float MetresAcross = 90f;

        void Update() => SetVerticesDirty();

        Vector2 Map(Vector3 world, Rect r, float scale)
        {
            var d = new Vector2(world.x - Player.position.x, world.z - Player.position.z);
            float a = Yaw * Mathf.Deg2Rad;
            var rd = new Vector2(d.x * Mathf.Cos(a) - d.y * Mathf.Sin(a), d.x * Mathf.Sin(a) + d.y * Mathf.Cos(a));
            return r.center + rd * scale;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (Player == null || Footprints == null) return;
            var r = GetPixelAdjustedRect();
            float scale = r.width / MetresAcross;
            var cyan = new Color(0.25f, 1f, 0.95f, 0.95f);
            var cyanDim = new Color(0.25f, 1f, 0.95f, 0.25f);

            for (float g = -60; g <= 80; g += 8) // street grid
            {
                Line(vh, Map(new Vector3(-40, 0, g), r, scale), Map(new Vector3(40, 0, g), r, scale), 1f, cyanDim, r);
                Line(vh, Map(new Vector3(g * 0.5f, 0, -60), r, scale), Map(new Vector3(g * 0.5f, 0, 80), r, scale), 1f, cyanDim, r);
            }
            foreach (var f in Footprints)
            {
                var a = Map(new Vector3(f.xMin, 0, f.yMin), r, scale);
                var b = Map(new Vector3(f.xMax, 0, f.yMin), r, scale);
                var c = Map(new Vector3(f.xMax, 0, f.yMax), r, scale);
                var d = Map(new Vector3(f.xMin, 0, f.yMax), r, scale);
                Line(vh, a, b, 2f, cyan, r); Line(vh, b, c, 2f, cyan, r); Line(vh, c, d, 2f, cyan, r); Line(vh, d, a, 2f, cyan, r);
            }
            foreach (var e in Dummy.All)
                Dot(vh, Map(e.transform.position, r, scale), 5f, new Color(1f, 0.55f, 0.18f, 1f), r);
            // player arrow, pointing where the torso aims
            var p = Map(Player.position, r, scale);
            Dot(vh, p, 7f, new Color(1f, 0.31f, 0.6f, 1f), r);
            Line(vh, p, p + Vector2.up * 16f, 3f, new Color(1f, 0.31f, 0.6f, 1f), r);
        }

        static void Line(VertexHelper vh, Vector2 a, Vector2 b, float w, Color c, Rect clip)
        {
            if (!clip.Contains(a) && !clip.Contains(b)) return;
            a = new Vector2(Mathf.Clamp(a.x, clip.xMin, clip.xMax), Mathf.Clamp(a.y, clip.yMin, clip.yMax));
            b = new Vector2(Mathf.Clamp(b.x, clip.xMin, clip.xMax), Mathf.Clamp(b.y, clip.yMin, clip.yMax));
            var n = (b - a).normalized;
            n = new Vector2(-n.y, n.x) * w * 0.5f;
            int i = vh.currentVertCount;
            vh.AddVert(a - n, c, Vector2.zero); vh.AddVert(a + n, c, Vector2.zero);
            vh.AddVert(b + n, c, Vector2.zero); vh.AddVert(b - n, c, Vector2.zero);
            vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i, i + 2, i + 3);
        }

        static void Dot(VertexHelper vh, Vector2 p, float rad, Color c, Rect clip)
        {
            if (!clip.Contains(p)) return;
            int i = vh.currentVertCount;
            vh.AddVert(p, c, Vector2.zero);
            for (int k = 0; k <= 10; k++)
            {
                float a = k * Mathf.PI * 2f / 10f;
                vh.AddVert(p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rad, c, Vector2.zero);
                if (k > 0) vh.AddTriangle(i, i + k, i + k + 1);
            }
        }
    }
}
