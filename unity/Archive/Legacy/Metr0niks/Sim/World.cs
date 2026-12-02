using System;
using System.Collections.Generic;

namespace Metr0niks.Sim
{
    public enum Mat : byte { Air, Concrete, Building, Deck, Rail, Barrier, Window, Roof, Container, Edge, Rubble, Steel, Lamp, Tank, Canvas }

    public enum StructKind : byte { Ground, Building, Pillar, Span, Container, Tank, Barrier, Rubble, Edge }

    public sealed class Structure
    {
        public int Id;
        public StructKind Kind;
        public uint Color;
        public bool Support;
        public bool Span => Kind == StructKind.Span;
    }

    public sealed class Chunk
    {
        public int Id, Structure, Cx, Cy, Cz, Count, Init, Below = -1;
        public bool Alive = true, Support, Pillar;
        public readonly List<int> Voxels = new List<int>();
        public readonly List<int> Out = new List<int>();
        public readonly List<int> Nb = new List<int>();
    }

    public struct ClusterVoxel { public int X, Y, Z; public uint Color; public bool Glow; }

    // A loose piece of the city: it creaks for a moment, then falls as one body and lands as rubble.
    public sealed class Cluster
    {
        public int Id, By;
        public ClusterVoxel[] Voxels;
        public HashSet<int> Foot;
        public float Off, Vz, Creak, T;
    }

    // The voxel city: materials, owners, damage, the 4x4x4 support chunks and the walk grid.
    // Sim space: x east, y south, z up; the cell (x,y,z) spans [x,x+1) x [y,y+1) x [z,z+1).
    public sealed class World
    {
        public static readonly float[] MatHp = { 0, 8, 12, 40, 10, 10, 4, 12, 14, 1e9f, 8, 20, 4, 10, 3 };
        public static bool Glows(Mat m) => m == Mat.Window || m == Mat.Lamp;

        public readonly int W, D, H, N;
        public readonly byte[] Vox;
        public readonly float[] Dmg;
        public readonly int[] Owner;
        public readonly int[] ChunkOf;
        public readonly uint[] Color;
        public readonly bool[] Walk;
        public readonly List<Structure> Structures = new List<Structure>();
        public readonly List<Chunk> Chunks = new List<Chunk>();
        public readonly List<Cluster> Clusters = new List<Cluster>();

        // Render chunks (8 x 8 columns, full height) that changed since the view last looked.
        public const int RC = 8;
        public readonly int RcW, RcD;
        public readonly bool[] RenderDirty;
        public int Rev;

        public bool SupportDirty;
        int cid;

        public World(int w, int d, int h)
        {
            W = w; D = d; H = h; N = w * d * h;
            Vox = new byte[N]; Dmg = new float[N]; Owner = new int[N]; ChunkOf = new int[N]; Color = new uint[N]; Walk = new bool[w * d];
            RcW = (w + RC - 1) / RC; RcD = (d + RC - 1) / RC; RenderDirty = new bool[RcW * RcD];
            for (int i = 0; i < RenderDirty.Length; i++) RenderDirty[i] = true;
        }

        public int Vi(int x, int y, int z) => x + y * W + z * W * D;
        public bool InB(int x, int y, int z) => x >= 0 && y >= 0 && z >= 0 && x < W && y < D && z < H;
        public int Get(int x, int y, int z) => InB(x, y, z) ? Vox[Vi(x, y, z)] : 0;
        public int SolidAt(float x, float y, float z)
        {
            int ix = (int)MathF.Floor(x), iy = (int)MathF.Floor(y), iz = (int)MathF.Floor(z);
            if (iz < 0) return 1;
            return InB(ix, iy, iz) ? Vox[Vi(ix, iy, iz)] : 0;
        }
        public void Coords(int i, out int x, out int y, out int z) { x = i % W; y = (i / W) % D; z = i / (W * D); }
        public bool BlockedCell(int cx, int cy) => cx < 0 || cy < 0 || cx >= W || cy >= D || !Walk[cx + cy * W];

        public static float Hash(int x, int y, int z)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + z * 2147483647;
                h = (int)(((uint)h ^ ((uint)h >> 13)) * 1274126177u);
                return (((uint)h ^ ((uint)h >> 16))) / 4294967295f;
            }
        }

        public static uint Rgb(int r, int g, int b) => (uint)((Math.Clamp(r, 0, 255) << 16) | (Math.Clamp(g, 0, 255) << 8) | Math.Clamp(b, 0, 255));
        public static uint Shade(uint c, float f) => Rgb((int)(((c >> 16) & 255) * f), (int)(((c >> 8) & 255) * f), (int)((c & 255) * f));

        public void Touch(int i)
        {
            Coords(i, out int x, out int y, out _);
            RenderDirty[x / RC + y / RC * RcW] = true;
            Rev++;
        }

        public Structure AddStructure(StructKind kind, uint color, bool support)
        {
            var s = new Structure { Id = Structures.Count, Kind = kind, Color = color, Support = support };
            Structures.Add(s);
            return s;
        }

        public void Set(int x, int y, int z, Mat m, Structure s, uint? color = null)
        {
            if (!InB(x, y, z)) return;
            int i = Vi(x, y, z);
            Vox[i] = (byte)m; Owner[i] = s.Id; Dmg[i] = 0;
            uint c = color ?? BaseColor(m, s);
            float j = .9f + .2f * Hash(x, y, z);
            Color[i] = m == Mat.Window || m == Mat.Lamp ? c : Shade(c, j);
            Touch(i);
        }

        public void Fill(int x0, int y0, int z0, int w, int d, int h, Mat m, Structure s)
        {
            for (int z = z0; z < z0 + h; z++)
                for (int y = y0; y < y0 + d; y++)
                    for (int x = x0; x < x0 + w; x++) Set(x, y, z, m, s);
        }

        static uint BaseColor(Mat m, Structure s)
        {
            switch (m)
            {
                case Mat.Concrete: return Rgb(128, 126, 120);
                case Mat.Deck: return Rgb(70, 72, 78);
                case Mat.Rail: return Rgb(214, 170, 52);
                case Mat.Barrier: return Rgb(168, 160, 146);
                case Mat.Window: return Rgb(63, 214, 232);
                case Mat.Edge: return Rgb(118, 116, 110);
                case Mat.Rubble: return Rgb(104, 100, 94);
                case Mat.Steel: return Rgb(214, 170, 52);
                case Mat.Lamp: return Rgb(240, 190, 90);
                case Mat.Roof: return Shade(s.Color, .78f);
                default: return s.Color;
            }
        }

        public void RebuildWalk()
        {
            for (int y = 0; y < D; y++)
                for (int x = 0; x < W; x++) Walk[x + y * W] = Get(x, y, 0) == 0 && Get(x, y, 1) == 0;
        }
        public void RebuildWalkAt(int x, int y) { if (x >= 0 && y >= 0 && x < W && y < D) Walk[x + y * W] = Get(x, y, 0) == 0 && Get(x, y, 1) == 0; }

        // ----- chunks and supports -----

        static readonly int[,] NB6 = { { 1, 0, 0 }, { -1, 0, 0 }, { 0, 1, 0 }, { 0, -1, 0 }, { 0, 0, 1 }, { 0, 0, -1 } };

        bool Linked(int a, int b)
        {
            var sa = Structures[Owner[a]]; var sb = Structures[Owner[b]];
            return !(sa.Span && sb.Span && sa != sb);   // two deck spans never hold each other up: the expansion joint
        }
        bool Carries(int a, int b, int dz) => dz > 0 || Owner[a] == Owner[b] || (dz == 0 && Linked(a, b));

        public void BuildChunks()
        {
            int cs = 4, cxn = (W + cs - 1) / cs, cyn = (D + cs - 1) / cs;
            var key = new Dictionary<long, Chunk>();
            Chunks.Clear();
            for (int i = 0; i < N; i++) ChunkOf[i] = -1;
            long Ck(int cx, int cy, int cz, int s) => ((long)(cx + cy * cxn + cz * cxn * cyn) << 20) + s;
            for (int z = 0; z < H; z++)
                for (int y = 0; y < D; y++)
                    for (int x = 0; x < W; x++)
                    {
                        int i = Vi(x, y, z);
                        if (Vox[i] == 0) continue;
                        int cx = x / cs, cy = y / cs, cz = z / cs;
                        long k = Ck(cx, cy, cz, Owner[i]);
                        if (!key.TryGetValue(k, out var c))
                        {
                            var st = Structures[Owner[i]];
                            c = new Chunk { Id = Chunks.Count, Structure = Owner[i], Cx = cx, Cy = cy, Cz = cz, Pillar = st.Kind == StructKind.Pillar };
                            key[k] = c; Chunks.Add(c);
                        }
                        ChunkOf[i] = c.Id; c.Voxels.Add(i); c.Count++;
                        if (z == 0) c.Support = true;
                    }
            foreach (var c in Chunks)
            {
                c.Init = c.Count;
                if (c.Pillar) c.Support = true;
                if (c.Pillar && c.Cz > 0 && key.TryGetValue(Ck(c.Cx, c.Cy, c.Cz - 1, c.Structure), out var b)) c.Below = b.Id;
            }
            foreach (var c in Chunks)
                foreach (int i in c.Voxels)
                {
                    Coords(i, out int x, out int y, out int z);
                    for (int k = 0; k < 6; k++)
                    {
                        int nx = x + NB6[k, 0], ny = y + NB6[k, 1], nz = z + NB6[k, 2];
                        if (!InB(nx, ny, nz)) continue;
                        int j = Vi(nx, ny, nz), b = ChunkOf[j];
                        if (b < 0 || b == c.Id) continue;
                        if (Linked(i, j) && Carries(i, j, NB6[k, 2]) && !c.Out.Contains(b)) c.Out.Add(b);
                    }
                }
            foreach (var c in Chunks)
                foreach (int b in c.Out)
                {
                    if (!c.Nb.Contains(b)) c.Nb.Add(b);
                    if (!Chunks[b].Nb.Contains(c.Id)) Chunks[b].Nb.Add(c.Id);
                }
        }

        bool IsAnchor(Chunk c) => c.Alive && c.Support && (!c.Pillar || c.Cz == 0 || (c.Below >= 0 && Chunks[c.Below].Alive));

        // Flood the chunk graph from the anchors; loose chunks that touch fall together as one cluster.
        public List<Cluster> CheckSupports(int by)
        {
            SupportDirty = false;
            var made = new List<Cluster>();
            var reach = new byte[Chunks.Count];
            var q = new List<int>();
            for (int i = 0; i < Chunks.Count; i++) if (IsAnchor(Chunks[i])) { reach[i] = 1; q.Add(i); }
            for (int h = 0; h < q.Count; h++)
                foreach (int b in Chunks[q[h]].Out)
                    if (reach[b] == 0 && Chunks[b].Alive) { reach[b] = 1; q.Add(b); }
            for (int i = 0; i < Chunks.Count; i++)
            {
                if (!Chunks[i].Alive || reach[i] != 0) continue;
                var g = new List<int> { i }; var idx = new List<int>(); reach[i] = 2;
                for (int h = 0; h < g.Count; h++)
                {
                    var c = Chunks[g[h]]; c.Alive = false;
                    foreach (int j in c.Voxels) if (Vox[j] != 0 && ChunkOf[j] == c.Id) idx.Add(j);
                    foreach (int b in c.Nb) if (Chunks[b].Alive && reach[b] == 0) { reach[b] = 2; g.Add(b); }
                }
                if (idx.Count > 0) made.Add(MakeCluster(idx, by));
            }
            return made;
        }

        Cluster MakeCluster(List<int> idx, int by)
        {
            var vs = new ClusterVoxel[idx.Count];
            var foot = new HashSet<int>();
            for (int k = 0; k < idx.Count; k++)
            {
                int i = idx[k]; Coords(i, out int x, out int y, out int z);
                vs[k] = new ClusterVoxel { X = x, Y = y, Z = z, Color = Color[i], Glow = Glows((Mat)Vox[i]) };
                foot.Add(x + y * W);
            }
            foreach (int i in idx)
            {
                Coords(i, out int x, out int y, out int z);
                Vox[i] = 0; Owner[i] = 0; Dmg[i] = 0; ChunkOf[i] = -1; Touch(i);
                if (z <= 1) RebuildWalkAt(x, y);
            }
            var c = new Cluster { Id = ++cid, By = by, Voxels = vs, Foot = foot, Creak = 0 };
            Clusters.Add(c);
            return c;
        }

        // Ray through the grid (sim space); returns the first solid cell's entry point, or false.
        public bool Raycast(float ox, float oy, float oz, float dx, float dy, float dz, float maxT, out float hx, out float hy, out float hz)
        {
            float len = MathF.Sqrt(dx * dx + dy * dy + dz * dz); dx /= len; dy /= len; dz /= len;
            for (float t = 0; t < maxT; t += .1f)
            {
                float x = ox + dx * t, y = oy + dy * t, z = oz + dz * t;
                if (z < 0 || SolidAt(x, y, z) != 0) { hx = x; hy = y; hz = MathF.Max(0, z); return true; }
            }
            hx = hy = hz = 0; return false;
        }
    }
}
