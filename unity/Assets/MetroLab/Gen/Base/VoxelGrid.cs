using System;

namespace Metr0niks.MetroLab.GenBase
{
    // A dense voxel grid: x along the map, y up, z across. A cell is 0 (empty) or a Palette index.
    // Meshing works on 16 x 16 columns (Chunk), each running the full height, and Dirty marks the ones to remesh.
    public sealed class VoxelGrid
    {
        public const int Chunk = 16;
        public readonly int W, H, D;
        public readonly float VoxPerM;
        public readonly byte[] Cells;
        public readonly bool[] Dirty;
        public int ChunksX => (W + Chunk - 1) / Chunk;
        public int ChunksZ => (D + Chunk - 1) / Chunk;

        public VoxelGrid(int w, int h, int d, float voxPerM)
        {
            if (w <= 0 || h <= 0 || d <= 0) throw new ArgumentException("grid size must be positive");
            W = w; H = h; D = d; VoxPerM = voxPerM;
            Cells = new byte[w * h * d];
            Dirty = new bool[ChunksX * ChunksZ];
        }

        public int Index(int x, int y, int z) => (y * D + z) * W + x;
        public bool InBounds(int x, int y, int z) => x >= 0 && y >= 0 && z >= 0 && x < W && y < H && z < D;
        public byte Get(int x, int y, int z) => InBounds(x, y, z) ? Cells[Index(x, y, z)] : (byte)0;

        public void Set(int x, int y, int z, byte c)
        {
            if (!InBounds(x, y, z)) return;
            Cells[Index(x, y, z)] = c;
        }

        // Fills the half-open box [x0, x1) x [y0, y1) x [z0, z1), clipped to the grid.
        public void FillBox(int x0, int y0, int z0, int x1, int y1, int z1, byte c)
        {
            x0 = Math.Max(0, x0); y0 = Math.Max(0, y0); z0 = Math.Max(0, z0);
            x1 = Math.Min(W, x1); y1 = Math.Min(H, y1); z1 = Math.Min(D, z1);
            for (int y = y0; y < y1; y++)
                for (int z = z0; z < z1; z++)
                {
                    int i = Index(x0, y, z);
                    for (int x = x0; x < x1; x++) Cells[i++] = c;
                }
        }

        public int ChunkOf(int x, int z) => (z / Chunk) * ChunksX + x / Chunk;
        public void MarkAllDirty() { for (int i = 0; i < Dirty.Length; i++) Dirty[i] = true; }

        public int CountSolid()
        {
            int n = 0;
            foreach (var c in Cells) if (c != 0) n++;
            return n;
        }

        // FNV-1a over the size and every cell: two grids with the same hash are the same city.
        public ulong Hash()
        {
            ulong h = 1469598103934665603UL;
            foreach (int v in new[] { W, H, D }) { h ^= (uint)v; h *= 1099511628211UL; }
            foreach (var c in Cells) { h ^= c; h *= 1099511628211UL; }
            return h;
        }

        // Empties every cell within r voxels of (cx, cy, cz), except the bottom layer (the street stays),
        // and marks the touched chunks dirty. Returns how many cells it removed.
        public int Blast(float cx, float cy, float cz, float r)
        {
            int removed = 0;
            int x0 = (int)Math.Floor(cx - r), x1 = (int)Math.Ceiling(cx + r);
            int y0 = Math.Max(1, (int)Math.Floor(cy - r)), y1 = (int)Math.Ceiling(cy + r);
            int z0 = (int)Math.Floor(cz - r), z1 = (int)Math.Ceiling(cz + r);
            float r2 = r * r;
            for (int y = y0; y <= y1; y++)
                for (int z = z0; z <= z1; z++)
                    for (int x = x0; x <= x1; x++)
                    {
                        if (!InBounds(x, y, z)) continue;
                        float dx = x + .5f - cx, dy = y + .5f - cy, dz = z + .5f - cz;
                        if (dx * dx + dy * dy + dz * dz > r2) continue;
                        int i = Index(x, y, z);
                        if (Cells[i] == 0) continue;
                        Cells[i] = 0; removed++;
                        MarkAround(x, z);
                    }
            return removed;
        }

        // A changed cell dirties its chunk, and the neighbour chunk too when it sits on the border (culled faces change).
        void MarkAround(int x, int z)
        {
            Dirty[ChunkOf(x, z)] = true;
            if (x % Chunk == 0 && x > 0) Dirty[ChunkOf(x - 1, z)] = true;
            if (x % Chunk == Chunk - 1 && x < W - 1) Dirty[ChunkOf(x + 1, z)] = true;
            if (z % Chunk == 0 && z > 0) Dirty[ChunkOf(x, z - 1)] = true;
            if (z % Chunk == Chunk - 1 && z < D - 1) Dirty[ChunkOf(x, z + 1)] = true;
        }

        // Voxel DDA (Amanatides and Woo) from an origin along a direction, both in voxel units.
        // Returns true and the first solid cell hit within maxDist.
        public bool Raycast(float ox, float oy, float oz, float dx, float dy, float dz, float maxDist,
            out int hx, out int hy, out int hz)
        {
            hx = hy = hz = -1;
            float len = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (len < 1e-6f) return false;
            dx /= len; dy /= len; dz /= len;
            int x = (int)Math.Floor(ox), y = (int)Math.Floor(oy), z = (int)Math.Floor(oz);
            int sx = Math.Sign(dx), sy = Math.Sign(dy), sz = Math.Sign(dz);
            float tdx = sx != 0 ? Math.Abs(1 / dx) : float.MaxValue;
            float tdy = sy != 0 ? Math.Abs(1 / dy) : float.MaxValue;
            float tdz = sz != 0 ? Math.Abs(1 / dz) : float.MaxValue;
            float tmx = sx > 0 ? (x + 1 - ox) * tdx : sx < 0 ? (ox - x) * tdx : float.MaxValue;
            float tmy = sy > 0 ? (y + 1 - oy) * tdy : sy < 0 ? (oy - y) * tdy : float.MaxValue;
            float tmz = sz > 0 ? (z + 1 - oz) * tdz : sz < 0 ? (oz - z) * tdz : float.MaxValue;
            float t = 0;
            while (t <= maxDist)
            {
                if (Get(x, y, z) != 0) { hx = x; hy = y; hz = z; return true; }
                if (tmx < tmy && tmx < tmz) { x += sx; t = tmx; tmx += tdx; }
                else if (tmy < tmz) { y += sy; t = tmy; tmy += tdy; }
                else { z += sz; t = tmz; tmz += tdz; }
            }
            return false;
        }
    }
}
