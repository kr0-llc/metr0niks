using System.Collections.Generic;
using Metr0niks.MetroLab.GenBase;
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
        public int Gen; public bool Failed;   // the plan generation it was made for; Failed: the worker threw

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
                for (byte i = 1; i < MetroInk.Rgb.Length; i++) d[(MetroInk.Rgb[i] << 8) | (MetroInk.Glows(i) ? 0u : 0xffu)] = i;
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
                    GreedyMesher.MeshChunk(g, cx, cz, b, MetroInk.Rgb, MetroInk.Glows);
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
        public static MeshData Skyline(MetroPlan p, int chx, int chz) =>
            Skyline(p, chx * MetroPlan.ChunkM, chz * MetroPlan.ChunkM, MetroPlan.ChunkM, MetroPlan.ChunkM, true, chx, chz);

        // Skyline for any rect (a 512 m far tile: no window lights, roofs quantised to 8 m by the plan already).
        public static MeshData Skyline(MetroPlan p, int x0, int z0, int w, int d0, bool lights, int chx = 0, int chz = 0)
        {
            var bld = new BoxBuilder();
            w = System.Math.Min(w, p.SizeX - x0); d0 = System.Math.Min(d0, p.SizeZ - z0);
            int cells = w / MetroPlan.Cell, rows = d0 / MetroPlan.Cell;
            bld.Add(x0, -1, z0, x0 + w, 0, z0 + d0, Ink.Street);
            var spans = new List<Span>();
            for (int cz = 0; cz < rows; cz++)
            {
                int z = z0 + cz * 8;
                for (int cx = 0; cx < cells;)
                {
                    int x = x0 + cx * 8, i = p.CellIndex(x, z), id = p.LotId[i];
                    if (p.Kind[i] == (byte)CellKind.Lot && id != 0)
                    {
                        int run = 1;
                        while (cx + run < cells && p.LotId[i + run] == id && p.Roof[i + run] == p.Roof[i]) run++;
                        var lot = p.Lots[id];
                        if (lot.Kind == LotKind.District)
                        {
                            foreach (var ds in p.Districts)
                                if (ds.LotId == id) { int t = MetroDistricts.CellTop(ds, x, z); if (t > 1) bld.Add(x, 0, z, x + 8, t - 1, z + 8, ds.Kind == DistrictKind.Raid ? Ink.Stone : Ink.Glass); }
                            cx++; continue;
                        }
                        int h = lot.Kind == LotKind.Dome ? lot.Roof * 3 / 4 : lot.Use == Use.Slum || lot.Use == Use.Market ? p.Roof[i] : System.Math.Min(lot.Roof, p.Roof[i]);
                        bld.Add(x, 0, z, x + run * 8, h, z + 8, lot.Kind == LotKind.Dome ? Ink.Cream : lot.Facade);
                        if (lot.Kind != LotKind.Dome && lights) Lights(bld, p, lot, x, z, run, h);
                        cx += run; continue;
                    }
                    if (p.Kind[i] == (byte)CellKind.Deck)
                    {
                        spans.Clear();
                        p.InterchangeAt(x + 4, z + 4)?.Spans(2 * x + 8, 2 * z + 8, spans);
                        foreach (var s in spans) { bld.Add(x, s.Bottom, z, x + 8, s.Top, z + 8, Ink.Slate, false); bld.Add(x, s.Top, z, x + 8, s.Top, z + 8, s.Colour == Ink.Deck ? Ink.Pave : s.Colour); }   // pale tops like the chunks
                    }
                    cx++;
                }
            }
            // the canyon's landmarks reach past the load radius: bridges, viaduct, pillars, neon and the holo ring
            int cx1 = x0 + w, cz1 = z0 + d0;
            var idx = new List<int>();
            p.BoxesIn(x0, z0, cx1, cz1, idx);
            foreach (int bk in idx)
            {
                var b = p.Boxes[bk];
                bool glow = b.Colour == Ink.NeonPink || b.Colour == Ink.NeonCyan || b.Colour == Ink.Holo;
                bool tallDetail = p.Gallery != null && b.Y0 >= 64;   // Showcase: a landmark's dishes, beacons and cables must read from beyond the live radius (GF-7)
                if ((!b.Macro && !glow && !tallDetail) || b.Y1 <= 0) continue;
                int bx0 = System.Math.Max(b.X0, x0), bx1 = System.Math.Min(b.X1, cx1), bz0 = System.Math.Max(b.Z0, z0), bz1 = System.Math.Min(b.Z1, cz1);
                if (bx0 >= bx1 || bz0 >= bz1) continue;
                bld.Add(bx0, b.Y0, bz0, bx1, b.Y1, bz1, b.Colour);
            }
            // tall round things (chimneys, cooling towers, stacks) as their bounding boxes
            p.DiscsIn(x0, z0, cx1, cz1, idx);
            foreach (int dk in idx)
            {
                var c = p.Discs[dk];
                if (p.Gallery != null && !c.Macro && c.Y0 >= 64 && c.Y1 > c.Y0)   // Showcase: a high ring (the Crown's signal rings, the HQ crown, the helipad) as a chain of squares along it
                {
                    float rm = (c.R0 + c.R1) / 2f, wd = System.Math.Max(2, c.R1 - c.R0);
                    int n = System.Math.Max(8, (int)(2 * System.Math.PI * rm / (wd * .9)));
                    for (int k = 0; k < n; k++)
                    {
                        double a = 2 * System.Math.PI * k / n; float px = c.CX + rm * (float)System.Math.Cos(a), pz = c.CZ + rm * (float)System.Math.Sin(a);
                        float rx0 = System.Math.Max(px - wd / 2, x0), rx1 = System.Math.Min(px + wd / 2, cx1), rz0 = System.Math.Max(pz - wd / 2, z0), rz1 = System.Math.Min(pz + wd / 2, cz1);
                        if (rx0 < rx1 && rz0 < rz1) bld.Add(rx0, c.Y0, rz0, rx1, c.Y1, rz1, c.Colour);
                    }
                    continue;
                }
                if (!c.Macro || c.Y1 <= 0 || c.R1 < 4) continue;
                int bx0 = System.Math.Max(c.CX - c.R1, x0), bx1 = System.Math.Min(c.CX + c.R1, cx1), bz0 = System.Math.Max(c.CZ - c.R1, z0), bz1 = System.Math.Min(c.CZ + c.R1, cz1);
                if (bx0 >= bx1 || bz0 >= bz1) continue;
                bld.Add(bx0, c.Y0, bz0, bx1, c.Y1, bz1, c.Colour);
            }
            var d = bld.Data();
            d.CX = chx; d.CZ = chz;
            return d;
        }

        // An overlay mesh of plain boxes (zone tint, network colours, graph lines, metro x-ray).
        public static MeshData Boxes(List<(float x0, float y0, float z0, float x1, float y1, float z1, int colour)> boxes)
        {
            var bld = new BoxBuilder();
            foreach (var b in boxes) bld.Add(b.x0, b.y0, b.z0, b.x1, b.y1, b.z1, b.colour);
            return bld.Data();
        }

        // Far windows and neon: lit window strips on the run's outer faces (where the next cell is another lot),
        // one 4 m pane every 6 m on each 8 m floor, lit by a fixed hash; a neon blade climbs neon lots.
        static void Lights(BoxBuilder b, MetroPlan p, Lot lot, int x, int z, int run, int h)
        {
            const float o = .15f;
            int x1 = x + run * 8;
            bool south = Other(p, x, z - 8, lot.Id), north = Other(p, x, z + 8, lot.Id);
            bool west = Other(p, x - 8, z, lot.Id), east = Other(p, x1, z, lot.Id);
            for (int y = 8; y + 3 < h - 4; y += 8)
            {
                for (int u = x + 1; u + 4 <= x1; u += 6)
                {
                    if (south && Lit(lot, u, y, 0)) b.Add(u, y, z - o, u + 4, y + 3, z - o, lot.Window, 2);
                    if (north && Lit(lot, u, y, 1)) b.Add(u, y, z + 8 + o, u + 4, y + 3, z + 8 + o, lot.Window, 3);
                }
                if (west && Lit(lot, z + 2, y, 2)) b.Add(x - o, y, z + 2, x - o, y + 3, z + 6, lot.Window, 4);
                if (east && Lit(lot, z + 2, y, 3)) b.Add(x1 + o, y, z + 2, x1 + o, y + 3, z + 6, lot.Window, 5);
            }
            if (lot.Neon && west && x == lot.X0 && h > 30)
                b.Add(x - .3f, 10, z + 2, x - .3f, h - 10, z + 6, (lot.Id & 1) == 0 ? Ink.NeonPink : Ink.NeonCyan, 4);
        }

        static bool Other(MetroPlan p, int x, int z, int id) => !p.InCity(x, z) || p.LotId[p.CellIndex(x, z)] != id;

        static bool Lit(Lot lot, int u, int y, int side)
        {
            unchecked
            {
                uint hsh = (uint)(lot.Id * 73856093) ^ (uint)(u * 19349663) ^ (uint)(y * 83492791) ^ (uint)(side * 2654435761u);
                hsh ^= hsh >> 13; hsh *= 0x5bd1e995; hsh ^= hsh >> 15;
                return hsh % 100 < (uint)lot.Lit;
            }
        }

        sealed class BoxBuilder
        {
            readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly SortedDictionary<int, List<int>> groups = new SortedDictionary<int, List<int>>();

            // A single flat quad facing one way: 2 = -z, 3 = +z, 4 = -x, 5 = +x.
            public void Add(float x0, float y0, float z0, float x1, float y1, float z1, int colour, int face)
            {
                if (!groups.TryGetValue(colour, out var t)) groups[colour] = t = new List<int>();
                switch (face)
                {
                    case 2: Quad(t, new Vector3(x0, y0, z0), new Vector3(x0, y1, z0), new Vector3(x1, y1, z0), new Vector3(x1, y0, z0), Vector3.back); break;
                    case 3: Quad(t, new Vector3(x1, y0, z1), new Vector3(x1, y1, z1), new Vector3(x0, y1, z1), new Vector3(x0, y0, z1), Vector3.forward); break;
                    case 4: Quad(t, new Vector3(x0, y0, z1), new Vector3(x0, y1, z1), new Vector3(x0, y1, z0), new Vector3(x0, y0, z0), Vector3.left); break;
                    default: Quad(t, new Vector3(x1, y0, z0), new Vector3(x1, y1, z0), new Vector3(x1, y1, z1), new Vector3(x1, y0, z1), Vector3.right); break;
                }
            }

            public void Add(float x0, float y0, float z0, float x1, float y1, float z1, int colour, bool top = true)
            {
                if (!groups.TryGetValue(colour, out var t)) groups[colour] = t = new List<int>();
                if (top) Quad(t, new Vector3(x0, y1, z0), new Vector3(x0, y1, z1), new Vector3(x1, y1, z1), new Vector3(x1, y1, z0), Vector3.up);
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
