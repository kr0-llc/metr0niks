using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Sim;
using Hardlight.Runtime.Dressing;
using UnityEngine;

namespace Hardlight.Runtime
{
    // Undercity pass C, the voxel side of the whole kit buildings (UndercityKitView; BOARD "Undercity pass C: plan"). While a kit building's
    // chunk is whole (UndercityKitView.Whole), its voxels are left out of the column meshes: put out of the grid for the moment a column is
    // meshed and put back at once (PlazaHide's lists, so PlazaRestore puts them back; the sim never sees a change). On the chunk's first
    // damage (or a fall) its columns remesh with the voxels in, in the baked inks, as HlDressing drops the chunk's kit triangles.
    // Built lazily at the first remesh after a new district or a `look ucbldg` flip (Init remeshes every column, so it is ready then).
    public sealed partial class DistrictView
    {
        District ucKitFor; bool ucKitOn;
        readonly Dictionary<int, List<UcLot>> ucKitCols = new Dictionary<int, List<UcLot>>();   // column key to the drawn kit lots over it
        readonly HashSet<int> ucKitChunks = new HashSet<int>();                                   // chunks under a drawn kit mesh
        readonly HashSet<int> ucKitShown = new HashSet<int>();                                    // of those, the ones whose voxels show now
        /// Tests: the kit chunks whose voxels are hidden now.
        public int UcKitHiddenChunks => ucKitChunks.Count - ucKitShown.Count;

        void UcKitBuild()
        {
            ucKitFor = district; ucKitOn = UndercityKitView.Wanted(district);
            ucKitCols.Clear(); ucKitChunks.Clear(); ucKitShown.Clear();
            if (!ucKitOn) return;
            var g = district.Grid; int C = VoxelGrid.Chunk;
            foreach (var l in UndercityKitView.Lots(district))
            {
                var s = UndercityKitView.ShapeOf(l);
                for (int cz = Mathf.Max(0, l.KZ / C); cz <= Mathf.Min(g.ChunksZ - 1, (l.KZ + l.KD - 1) / C); cz++)
                    for (int cx = Mathf.Max(0, l.KX / C); cx <= Mathf.Min(g.ChunksX - 1, (l.KX + l.KW - 1) / C); cx++)
                    {
                        int key = cz * g.ChunksX + cx;
                        if (!ucKitCols.TryGetValue(key, out var list)) ucKitCols[key] = list = new List<UcLot>();
                        list.Add(l);
                    }
                for (int z = l.KZ; z < l.KZ + l.KD; z++)
                    for (int x = l.KX; x < l.KX + l.KW; x++)
                        for (int y = 1 + l.Y; y < 1 + l.Y + s.H; y++)
                        {
                            if (!g.InBounds(x, y, z)) continue;
                            int id = district.ChunkOf[g.Index(x, y, z)];
                            if (id > District.GroundId) ucKitChunks.Add(id);
                        }
            }
            foreach (int id in ucKitChunks) if (!UndercityKitView.Whole(district.Chunks[id])) ucKitShown.Add(id);
        }

        // In Remesh, after PlazaHide: the whole kit chunks' cells over column (cx, cz) go out of the grid (PlazaRestore puts them back).
        void UcKitHide(int cx, int cz)
        {
            if (!ReferenceEquals(ucKitFor, district) || ucKitOn != UndercityKitView.Wanted(district)) UcKitBuild();
            if (!ucKitOn || !ucKitCols.TryGetValue(cz * district.Grid.ChunksX + cx, out var lots)) return;
            var g = district.Grid; var cells = g.Cells; int C = VoxelGrid.Chunk;
            int bx0 = cx * C, bx1 = bx0 + C, bz0 = cz * C, bz1 = bz0 + C;
            foreach (var l in lots)
            {
                int h = UndercityKitView.ShapeOf(l).H;
                for (int z = Mathf.Max(bz0, l.KZ); z < Mathf.Min(bz1, l.KZ + l.KD); z++)
                    for (int x = Mathf.Max(bx0, l.KX); x < Mathf.Min(bx1, l.KX + l.KW); x++)
                        for (int y = 1 + l.Y; y < 1 + l.Y + h; y++)
                        {
                            if (y >= g.H) break;
                            int i = g.Index(x, y, z);
                            if (cells[i] == 0) continue;
                            int id = district.ChunkOf[i];
                            if (id <= District.GroundId || ucKitShown.Contains(id) || !ucKitChunks.Contains(id)) continue;
                            hiddenAt.Add(i); hiddenVal.Add(cells[i]); cells[i] = 0;
                        }
            }
        }

        // In Update: a whole kit chunk that took its first hit (or let go) shows its voxels; its columns remesh. A `look ucbldg` flip remeshes
        // every kit column.
        void UcKitPoll()
        {
            if (district == null) return;
            var g = district.Grid;
            if (!ReferenceEquals(ucKitFor, district) || ucKitOn != UndercityKitView.Wanted(district))
            {
                var before = new List<int>(ucKitCols.Keys);
                UcKitBuild();
                foreach (int k in before) g.Dirty[k] = true;
                foreach (int k in ucKitCols.Keys) g.Dirty[k] = true;
                return;
            }
            if (!ucKitOn || ucKitShown.Count == ucKitChunks.Count) return;
            int C = VoxelGrid.Chunk;
            foreach (int id in ucKitChunks)
            {
                if (ucKitShown.Contains(id)) continue;
                var c = district.Chunks[id];
                if (UndercityKitView.Whole(c)) continue;
                ucKitShown.Add(id);
                if (c.MaxX < 0) continue;
                for (int cz = Mathf.Max(0, (c.MinZ - 1) / C); cz <= Mathf.Min(g.ChunksZ - 1, (c.MaxZ + 1) / C); cz++)
                    for (int cx = Mathf.Max(0, (c.MinX - 1) / C); cx <= Mathf.Min(g.ChunksX - 1, (c.MaxX + 1) / C); cx++) g.Dirty[cz * g.ChunksX + cx] = true;
            }
        }
    }
}
