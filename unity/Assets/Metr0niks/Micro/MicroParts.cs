using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Metr0niks.Micro
{
    // Builds the Grime Micro mesh of one rig part: the shape voxelized at 0.05 m, painted per voxel (MicroPaint),
    // greedy-meshed with corner AO, cached by shape, size, colour and height. The mesh is centred on the part's
    // own origin, so the rig's animated transform tree is unchanged.
    public static class MicroParts
    {
        public const float GrimeHeight = 1.4f;   // sim metres: 8.75 m at the 10 m scale of the boards
        static Dictionary<(Shape, Vector3Int, uint, bool, int), Mesh> cache = new Dictionary<(Shape, Vector3Int, uint, bool, int), Mesh>();
        public static int Built { get; private set; }
        public static double BakeMs { get; private set; }

        static uint Key(Color c) => (uint)(Mathf.RoundToInt(c.r * 255) << 16 | Mathf.RoundToInt(c.g * 255) << 8 | Mathf.RoundToInt(c.b * 255));

        // A scratch cache for a measurement: meshes built inside it are destroyed on Dispose and the live cache is
        // put back untouched, so a bake report never frees the meshes of rigs that are on screen.
        public readonly struct Scope : System.IDisposable
        {
            readonly Dictionary<(Shape, Vector3Int, uint, bool, int), Mesh> saved; readonly int built; readonly double ms;
            public Scope(Dictionary<(Shape, Vector3Int, uint, bool, int), Mesh> s, int b, double m) { saved = s; built = b; ms = m; }
            public void Dispose()
            {
                foreach (var m in cache.Values) if (m != null) Object.DestroyImmediate(m);
                cache = saved; Built = built; BakeMs = ms;
            }
        }
        public static Scope Isolate()
        {
            var s = new Scope(cache, Built, BakeMs);
            cache = new Dictionary<(Shape, Vector3Int, uint, bool, int), Mesh>(); Built = 0; BakeMs = 0;
            return s;
        }

        public static void Clear() { foreach (var m in cache.Values) if (m != null) Object.DestroyImmediate(m); cache.Clear(); Built = 0; BakeMs = 0; }

        // size = full extents of the part; emissive parts skip noise, chips and grime (the glow is the point).
        public static Mesh Get(Shape shape, Vector3 size, Color col, bool emissive, float heightOffset)
        {
            var sz = new Vector3Int(Mathf.RoundToInt(size.x * 1000), Mathf.RoundToInt(size.y * 1000), Mathf.RoundToInt(size.z * 1000));
            int hk = Mathf.RoundToInt(heightOffset * 20);
            var key = (shape, sz, Key(col), emissive, hk);
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            // the project is in linear colour space and vertex colours are read raw, so the sRGB palette goes in as linear
            var part = new Part { Shape = shape, Mode = Mode.Add, Center = Vector3.zero, Size = size, Rot = Quaternion.identity, Rgb = Key(QualitySettings.activeColorSpace == ColorSpace.Linear ? col.linear : col), Glow = (byte)(emissive ? 127 : 0), Tip = 1 };
            var model = Voxelizer.Build(new[] { part }, MicroGrid.Voxel);
            MicroPaint.Apply(model, GrimeHeight, hk / 20f, false, true);
            var data = VoxelMesher.Mesh(model, true);
            m = new Mesh { name = "micro " + shape + " " + size, indexFormat = IndexFormat.UInt32 };
            var cols = new List<Color32>(data.Col.Count);
            foreach (var c in data.Col) cols.Add(new Color32(c.r, c.g, c.b, 255));
            m.SetVertices(data.Pos); m.SetNormals(data.Nrm); m.SetColors(cols); m.SetUVs(0, data.Uv); m.SetIndices(data.Idx, MeshTopology.Triangles, 0);
            m.RecalculateBounds();
            cache[key] = m;
            Built++; BakeMs += sw.Elapsed.TotalMilliseconds;
            return m;
        }
    }
}
