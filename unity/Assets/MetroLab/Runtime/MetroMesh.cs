using System.Collections.Generic;
using Metr0niks.CityLab;
using Metr0niks.RaidLab;
using UnityEngine;
using UnityEngine.Rendering;

namespace Metr0niks.MetroLab
{
    // Mesh data built off the main thread: one submesh per Ink colour, so each draws with its InkLit material.
    public sealed class MeshData
    {
        public int CX, CZ;
        public Vector3[] V, N; public Color32[] C; public Vector2[] Uv;
        public readonly List<int[]> Tris = new List<int[]>();
        public readonly List<int> Colours = new List<int>();
        public double Ms; public int Triangles;

        public void Upload(Mesh m)
        {
            m.Clear();
            m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(V); m.SetNormals(N); m.SetColors(C); m.SetUVs(0, Uv);
            m.subMeshCount = Tris.Count;
            for (int i = 0; i < Tris.Count; i++) m.SetTriangles(Tris[i], i, false);
            m.RecalculateBounds();
        }
    }

    public static class MetroMesh
    {
        static Dictionary<uint, int> colourIndex;

        // The mesher's vertex colour (0xRRGGBBAA, alpha 0 = glow) back to an Ink index.
        static int ColourOf(uint k)
        {
            if (colourIndex == null)
            {
                var d = new Dictionary<uint, int>();
                for (byte i = 1; i < Ink.Rgb.Length; i++) d[(Ink.Rgb[i] << 8) | (Ink.Glows(i) ? 0u : 0xffu)] = i;
                colourIndex = d;
            }
            return colourIndex.TryGetValue(k, out int c) ? c : Ink.Stone;
        }

        // Greedy-meshes a whole grid (every 16 x 16 mesher chunk) into one MeshData. Not thread-safe across callers:
        // GreedyMesher keeps static scratch, so only the one streaming worker calls this.
        public static MeshData Build(VoxelGrid g, MeshBuffers b)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color32>(); var uv = new List<Vector2>();
            var groups = new SortedDictionary<int, List<int>>();
            for (int cz = 0; cz < g.ChunksZ; cz++)
                for (int cx = 0; cx < g.ChunksX; cx++)
                {
                    GreedyMesher.MeshChunk(g, cx, cz, b, Ink.Rgb, Ink.Glows);
                    int baseV = v.Count;
                    for (int i = 0; i < b.Vertices; i++)
                    {
                        v.Add(new Vector3(b.Pos[i * 3], b.Pos[i * 3 + 1], b.Pos[i * 3 + 2]));
                        n.Add(new Vector3(b.Nrm[i * 3], b.Nrm[i * 3 + 1], b.Nrm[i * 3 + 2]));
                        uint k = b.Col[i];
                        c.Add(new Color32((byte)(k >> 24), (byte)(k >> 16), (byte)(k >> 8), (byte)k));
                        uv.Add(new Vector2(b.Uv[i * 2], b.Uv[i * 2 + 1]));
                    }
                    for (int q = 0; q < b.Idx.Count; q += 6)
                    {
                        int ci = ColourOf(b.Col[b.Idx[q]]);
                        if (!groups.TryGetValue(ci, out var list)) groups[ci] = list = new List<int>();
                        for (int k = 0; k < 6; k++) list.Add(baseV + b.Idx[q + k]);
                    }
                }
            var d = new MeshData { V = v.ToArray(), N = n.ToArray(), C = c.ToArray(), Uv = uv.ToArray() };
            foreach (var gr in groups) { d.Tris.Add(gr.Value.ToArray()); d.Colours.Add(gr.Key); d.Triangles += gr.Value.Count / 3; }
            return d;
        }

        // Skyline boxes for one chunk footprint: a box per run of lot cells (roof height), per deck slab, plus the ground.
        public static MeshData Skyline(MetroPlan p, int chx, int chz)
        {
            var bld = new BoxBuilder();
            int x0 = chx * MetroPlan.ChunkM, z0 = chz * MetroPlan.ChunkM, cells = MetroPlan.ChunkM / MetroPlan.Cell;
            bld.Add(x0, -1, z0, x0 + MetroPlan.ChunkM, 0, z0 + MetroPlan.ChunkM, Ink.Street);
            var spans = new List<Span>();
            for (int cz = 0; cz < cells; cz++)
            {
                int z = z0 + cz * 8;
                for (int cx = 0; cx < cells;)
                {
                    int x = x0 + cx * 8, i = p.CellIndex(x, z), id = p.LotId[i];
                    if (p.Kind[i] == (byte)CellKind.Lot && id != 0)
                    {
                        int run = 1;
                        while (cx + run < cells && p.LotId[i + run] == id) run++;
                        var lot = p.Lots[id];
                        int h = lot.Kind == LotKind.Dome ? lot.Roof * 3 / 4 : lot.Roof;
                        bld.Add(x, 0, z, x + run * 8, h, z + 8, lot.Kind == LotKind.Dome ? Ink.Cream : lot.Facade);
                        cx += run; continue;
                    }
                    if (p.Kind[i] == (byte)CellKind.Deck)
                    {
                        spans.Clear();
                        p.Interchange.Spans(2 * x + 8, 2 * z + 8, spans);
                        foreach (var s in spans) bld.Add(x, s.Bottom, z, x + 8, s.Top, z + 8, Ink.Deck);
                    }
                    cx++;
                }
            }
            var d = bld.Data();
            d.CX = chx; d.CZ = chz;
            return d;
        }

        sealed class BoxBuilder
        {
            readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly SortedDictionary<int, List<int>> groups = new SortedDictionary<int, List<int>>();

            public void Add(float x0, float y0, float z0, float x1, float y1, float z1, int colour)
            {
                if (!groups.TryGetValue(colour, out var t)) groups[colour] = t = new List<int>();
                Quad(t, new Vector3(x0, y1, z0), new Vector3(x0, y1, z1), new Vector3(x1, y1, z1), new Vector3(x1, y1, z0), Vector3.up);
                if (y1 - y0 < .01f) return;
                Quad(t, new Vector3(x0, y0, z0), new Vector3(x0, y1, z0), new Vector3(x1, y1, z0), new Vector3(x1, y0, z0), Vector3.back);
                Quad(t, new Vector3(x1, y0, z1), new Vector3(x1, y1, z1), new Vector3(x0, y1, z1), new Vector3(x0, y0, z1), Vector3.forward);
                Quad(t, new Vector3(x0, y0, z1), new Vector3(x0, y1, z1), new Vector3(x0, y1, z0), new Vector3(x0, y0, z0), Vector3.left);
                Quad(t, new Vector3(x1, y0, z0), new Vector3(x1, y1, z0), new Vector3(x1, y1, z1), new Vector3(x1, y0, z1), Vector3.right);
            }

            void Quad(List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 nrm)
            {
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                for (int k = 0; k < 4; k++) n.Add(nrm);
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(0, 1)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(1, 0));
                t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
            }

            public MeshData Data()
            {
                var c = new Color32[v.Count];
                for (int i = 0; i < c.Length; i++) c[i] = new Color32(255, 255, 255, 255);
                var d = new MeshData { V = v.ToArray(), N = n.ToArray(), C = c, Uv = uv.ToArray() };
                foreach (var g in groups) { d.Tris.Add(g.Value.ToArray()); d.Colours.Add(g.Key); d.Triangles += g.Value.Count / 3; }
                return d;
            }
        }
    }
}
