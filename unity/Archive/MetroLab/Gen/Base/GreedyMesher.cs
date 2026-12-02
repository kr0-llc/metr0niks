using System.Collections.Generic;

namespace Metr0niks.MetroLab.GenBase
{
    // Engine-free mesh buffers for one chunk. Positions are in metres. Each quad's UVs run 0..1,
    // so the Voxel shader's edge lines outline the merged quads (the "show quads" view).
    public sealed class MeshBuffers
    {
        public readonly List<float> Pos = new List<float>();     // x, y, z
        public readonly List<float> Nrm = new List<float>();
        public readonly List<uint> Col = new List<uint>();       // 0xRRGGBBAA, alpha 0 = glow
        public readonly List<float> Uv = new List<float>();
        public readonly List<int> Idx = new List<int>();
        public int Quads => Idx.Count / 6;
        public int Vertices => Pos.Count / 3;
        public void Clear() { Pos.Clear(); Nrm.Clear(); Col.Clear(); Uv.Clear(); Idx.Clear(); }
    }

    // Greedy meshing (after Mikola Lysenko's sweep): for each axis and each slice, build a mask of the faces
    // between a solid and an empty cell, then merge equal neighbours into the largest rectangles.
    // A face belongs to the chunk of its solid cell, and neighbours are read from the whole grid,
    // so faces between two chunks are culled and never drawn twice.
    public static class GreedyMesher
    {
        [System.ThreadStatic] static int[] mask;   // scratch, reused so meshing a chunk barely allocates
        static readonly float[] c0 = new float[3], c1 = new float[3], c2 = new float[3], c3 = new float[3];

        public static void MeshChunk(VoxelGrid g, int chunkX, int chunkZ, MeshBuffers o, bool greedy = true) =>
            MeshChunk(g, chunkX, chunkZ, o, Palette.Rgb, Palette.Glows, greedy);

        // The same with another palette (Raid Lab's ink palette): rgb[cell] is 0xRRGGBB, glows(cell) meshes it with alpha 0.
        public static void MeshChunk(VoxelGrid g, int chunkX, int chunkZ, MeshBuffers o, uint[] rgb, System.Func<byte, bool> glows, bool greedy = true)
        {
            o.Clear();
            int[] org = { chunkX * VoxelGrid.Chunk, 0, chunkZ * VoxelGrid.Chunk };
            int[] dims = { System.Math.Min(VoxelGrid.Chunk, g.W - org[0]), g.H, System.Math.Min(VoxelGrid.Chunk, g.D - org[2]) };
            int need = VoxelGrid.Chunk * System.Math.Max(VoxelGrid.Chunk, g.H);
            if (mask == null || mask.Length < need) mask = new int[need];
            int[] q = new int[3], p = new int[3], du3 = new int[3], dv3 = new int[3];
            float s = 1f / g.VoxPerM;

            for (int d = 0; d < 3; d++)
            {
                int u = (d + 1) % 3, v = (d + 2) % 3;
                q[0] = q[1] = q[2] = 0; q[d] = 1;
                int du = dims[u], dv = dims[v];
                for (int sl = 0; sl <= dims[d]; sl++)
                {
                    // mask: +(colour) for a face looking +d (solid behind), -(colour) for one looking -d
                    int n = 0;
                    for (int j = 0; j < dv; j++)
                        for (int i = 0; i < du; i++, n++)
                        {
                            p[d] = sl; p[u] = i; p[v] = j;
                            int gx = org[0] + p[0], gy = org[1] + p[1], gz = org[2] + p[2];
                            byte a = g.Get(gx - q[0], gy - q[1], gz - q[2]);   // cell before the plane
                            byte b = g.Get(gx, gy, gz);                         // cell after it
                            int m = 0;
                            if (a != 0 && b == 0 && sl > 0) m = a;                           // owned if 'a' is in this chunk
                            else if (b != 0 && a == 0 && sl < dims[d] && !(d == 1 && sl == 0)) m = -b;  // skip the street's underside
                            mask[n] = m;
                        }
                    // merge
                    n = 0;
                    for (int j = 0; j < dv; j++)
                        for (int i = 0; i < du;)
                        {
                            int m = mask[n];
                            if (m == 0) { i++; n++; continue; }
                            int w = 1, h = 1;
                            if (greedy)
                            {
                                while (i + w < du && mask[n + w] == m) w++;
                                bool grow = true;
                                while (j + h < dv && grow)
                                {
                                    for (int k = 0; k < w; k++) if (mask[n + k + h * du] != m) { grow = false; break; }
                                    if (grow) h++;
                                }
                            }
                            p[d] = sl; p[u] = i; p[v] = j;
                            du3[0] = du3[1] = du3[2] = dv3[0] = dv3[1] = dv3[2] = 0;
                            du3[u] = w; dv3[v] = h;
                            Quad(o, org, p, du3, dv3, d, m > 0, (byte)(m > 0 ? m : -m), s, rgb, glows);
                            for (int l = 0; l < h; l++)
                                for (int k = 0; k < w; k++) mask[n + k + l * du] = 0;
                            i += w; n += w;
                        }
                }
            }
        }

        static void Quad(MeshBuffers o, int[] org, int[] p, int[] du, int[] dv, int axis, bool positive, byte colour, float s, uint[] palette, System.Func<byte, bool> glows)
        {
            int baseIdx = o.Vertices;
            float x = (org[0] + p[0]) * s, y = (org[1] + p[1]) * s, z = (org[2] + p[2]) * s;
            for (int k = 0; k < 3; k++)
            {
                float o0 = k == 0 ? x : k == 1 ? y : z;
                c0[k] = o0; c1[k] = o0 + du[k] * s; c2[k] = o0 + (du[k] + dv[k]) * s; c3[k] = o0 + dv[k] * s;
            }
            float nx = axis == 0 ? (positive ? 1 : -1) : 0, ny = axis == 1 ? (positive ? 1 : -1) : 0, nz = axis == 2 ? (positive ? 1 : -1) : 0;
            uint rgb = palette[colour];
            uint col = (rgb << 8) | (glows(colour) ? 0u : 0xffu);
            for (int vi = 0; vi < 4; vi++)
            {
                var c = vi == 0 ? c0 : vi == 1 ? c1 : vi == 2 ? c2 : c3;
                o.Pos.Add(c[0]); o.Pos.Add(c[1]); o.Pos.Add(c[2]);
                o.Nrm.Add(nx); o.Nrm.Add(ny); o.Nrm.Add(nz);
                o.Col.Add(col);
            }
            o.Uv.Add(0); o.Uv.Add(0); o.Uv.Add(1); o.Uv.Add(0); o.Uv.Add(1); o.Uv.Add(1); o.Uv.Add(0); o.Uv.Add(1);
            // Unity treats a triangle as front-facing when cross(b - a, c - a) points along its normal.
            float ex = c1[0] - c0[0], ey = c1[1] - c0[1], ez = c1[2] - c0[2];
            float fx = c2[0] - c0[0], fy = c2[1] - c0[1], fz = c2[2] - c0[2];
            float cx = ey * fz - ez * fy, cy = ez * fx - ex * fz, cz = ex * fy - ey * fx;
            bool along = cx * nx + cy * ny + cz * nz > 0;
            if (along) { o.Idx.Add(baseIdx); o.Idx.Add(baseIdx + 1); o.Idx.Add(baseIdx + 2); o.Idx.Add(baseIdx); o.Idx.Add(baseIdx + 2); o.Idx.Add(baseIdx + 3); }
            else { o.Idx.Add(baseIdx); o.Idx.Add(baseIdx + 2); o.Idx.Add(baseIdx + 1); o.Idx.Add(baseIdx); o.Idx.Add(baseIdx + 3); o.Idx.Add(baseIdx + 2); }
        }
    }
}
