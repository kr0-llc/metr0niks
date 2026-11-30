using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.CityMap
{
    // The city map's hologram geometry (GDD-D230 (1), ported from the Ops Orbit lab, 2026-11-23): quads with their own 0..1 UVs so the
    // Netsight shader draws every quad's edge, boxes for blocks, and flat NetMark pieces (drawn over the blocks) for markers, nodes and the
    // route. View only. The palette is the Netsight look: cyan lines on dark teal, cream ink cards, pink for the Krew, amber for what is next,
    // red for the State.
    public static class NetsightMesh
    {
        public static readonly Color Cyan = PInk.Hex("7fe6f5"), Teal = PInk.Hex("072630"), Cream = PInk.Hex("fbf6ea"), Ink = PInk.Hex("1b1b24"),
            Amber = PInk.Hex("f5b83d"), StateRed = PInk.Hex("e5332a"), Pink = PInk.Pink, InkSoft = PInk.Hex("3a3a46"), Blue = PInk.Hex("0e6f82"),
            HoloBack = PInk.Hex("0e3a46"), Magenta = PInk.Hex("b0256a"), Dim = PInk.Hex("6f8f96");

        /// A Netsight material (Hardlight/Netsight); planet: no ground grid and thinner lines. Null when the shader is not in this build.
        public static Material Net(bool planet)
        {
            var m = HlShaderRefs.NewMaterial("Hardlight/Netsight", planet ? "MapPlanet" : "MapDistrict");
            if (m == null) return null;
            if (planet) { m.SetFloat("_GridTop", -1e6f); m.SetFloat("_LinePx", 1.0f); } else m.SetFloat("_Scan", 0.25f);
            return m;
        }

        static readonly Dictionary<Color, Material> flat = new Dictionary<Color, Material>();
        /// A flat colour (Hardlight/NetMark: drawn over the district, so a node is never hidden by a block). One material per colour.
        public static Material Flat(Color c)
        {
            if (flat.TryGetValue(c, out var m) && m != null) return m;
            m = HlShaderRefs.NewMaterial("Hardlight/NetMark", "MapMark");
            if (m != null) { m.SetColor("_BaseColor", c); m.color = c; }
            flat[c] = m;
            return m;
        }

        /// A primitive without its collider, in one flat colour.
        public static GameObject Prim(PrimitiveType t, Transform parent, string name, Vector3 pos, Quaternion rot, Vector3 scale, Color c)
        {
            var go = GameObject.CreatePrimitive(t); go.name = name;
            var col = go.GetComponent<Collider>(); if (col != null) Kill(col);
            go.transform.SetParent(parent, true); go.transform.SetPositionAndRotation(pos, rot); go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>(); var m = Flat(c);
            if (HlShaderRefs.Drawable(m)) r.sharedMaterial = m; else r.enabled = false;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            return go;
        }

        public static void Recolour(GameObject go, Color c) { var r = go.GetComponent<Renderer>(); var m = Flat(c); if (r != null && HlShaderRefs.Drawable(m)) r.sharedMaterial = m; }

        public static GameObject Mesh(Transform parent, string name, Builder b, Material mat)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = b.Build();
            var r = go.AddComponent<MeshRenderer>(); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            if (HlShaderRefs.Drawable(mat)) r.sharedMaterial = mat; else r.enabled = false;
            return go;
        }

        public static void Kill(Object o) { if (o == null) return; if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o); }

        // Quads with their own 0..1 UVs; winding is fixed from the outward normal.
        public sealed class Builder
        {
            readonly List<Vector3> v = new List<Vector3>(); readonly List<Vector3> n = new List<Vector3>(); readonly List<Vector2> uv = new List<Vector2>(); readonly List<int> t = new List<int>();
            public int Quads => v.Count / 4;
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
            {
                int i = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                for (int k = 0; k < 4; k++) n.Add(normal);
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(0, 1));
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), normal) >= 0) { t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3); }
                else { t.Add(i); t.Add(i + 2); t.Add(i + 1); t.Add(i); t.Add(i + 3); t.Add(i + 2); }
            }
            public void Box(Vector3 c, Vector3 r, Vector3 u, Vector3 f, Vector3 size)
            {
                Vector3 hx = r * size.x * 0.5f, hy = u * size.y * 0.5f, hz = f * size.z * 0.5f;
                Quad(c + hy - hx - hz, c + hy + hx - hz, c + hy + hx + hz, c + hy - hx + hz, u);
                Quad(c - hy + hx - hz, c - hy + hx + hz, c + hy + hx + hz, c + hy + hx - hz, r);
                Quad(c - hy - hx - hz, c + hy - hx - hz, c + hy - hx + hz, c - hy - hx + hz, -r);
                Quad(c - hy - hx + hz, c + hy - hx + hz, c + hy + hx + hz, c - hy + hx + hz, f);
                Quad(c - hy - hx - hz, c - hy + hx - hz, c + hy + hx - hz, c + hy - hx - hz, -f);
            }
            public Mesh Build()
            {
                var m = new Mesh { indexFormat = IndexFormat.UInt32 };
                m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds();
                return m;
            }
        }
    }
}
