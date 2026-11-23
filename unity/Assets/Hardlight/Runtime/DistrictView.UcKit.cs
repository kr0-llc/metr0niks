using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Sim;
using Hardlight.Runtime.Dressing;
using UnityEngine;

namespace Hardlight.Runtime
{
    // Undercity pass C, the voxel side of the kit view (UndercityKitView; BOARD "Undercity pass C: plan"). While a chunk under a kit mesh is
    // whole (UndercityKitView.Whole), its voxels are left out of the column meshes: put out of the grid for the moment a column is meshed and
    // put back at once (PlazaHide's lists, so PlazaRestore puts them back; the sim never sees a change). On the chunk's first damage (or a
    // fall) its columns remesh with the voxels in, in the baked inks, as HlDressing drops the chunk's kit triangles.
    // The chunks: every chunk with cells in a hide volume (a kit lot, the deck's spans, pillars and caps, a gateway). A chunk with at least
    // WholeShare of its cells inside the volumes hides all its cells (so no plain voxel stub of a whole chunk shows past a lot's edge); one
    // with less hides only its cells inside (counted in UcKitPartial: a chunk shared with a voxel-only neighbour).
    // Built lazily at the first remesh after a new district or a `look ucbldg` flip (Init remeshes every column, so it is ready then).
    public sealed partial class DistrictView
    {
        public const float WholeShare = 0.9f;
        District ucKitFor; bool ucKitOn;
        readonly Dictionary<int, List<int>> ucKitCols = new Dictionary<int, List<int>>();   // column key to the kit chunks with cells over it
        readonly HashSet<int> ucKitChunks = new HashSet<int>();                               // chunks under a kit mesh
        readonly HashSet<int> ucKitAll = new HashSet<int>();                                  // of those, the ones hidden whole
        readonly HashSet<int> ucKitIn = new HashSet<int>();                                   // grid cells inside a hide volume (the partial chunks' share)
        readonly HashSet<int> ucKitShown = new HashSet<int>();                                // the kit chunks whose voxels show now
        /// Tests: the kit chunks whose voxels are hidden now, and the ones shared with voxel-only cells (hidden inside the volumes only).
        public int UcKitHiddenChunks => ucKitChunks.Count - ucKitShown.Count;
        public int UcKitPartial => ucKitChunks.Count - ucKitAll.Count;

        void UcKitBuild()
        {
            ucKitFor = district; ucKitOn = UndercityKitView.Wanted(district);
            ucKitCols.Clear(); ucKitChunks.Clear(); ucKitAll.Clear(); ucKitIn.Clear(); ucKitShown.Clear();
            if (!ucKitOn) return;
            var g = district.Grid; int C = VoxelGrid.Chunk;
            var vols = new List<UndercityKitView.Vol>();
            UndercityKitView.Instances(district, vols);
            var inside = new Dictionary<int, int>();
            // pass 1 counts each chunk's cells inside the volumes (volumes do not overlap, so no cell counts twice); pass 2 keeps the inside
            // cells of the partial chunks only (a whole-hidden chunk needs none)
            for (int pass = 0; pass < 2; pass++)
            {
                foreach (var v in vols)
                    for (int z = Mathf.Max(0, v.Z0); z < Mathf.Min(g.D, v.Z1); z++)
                        for (int x = Mathf.Max(0, v.X0); x < Mathf.Min(g.W, v.X1); x++)
                            for (int y = Mathf.Max(0, v.Y0); y < Mathf.Min(g.H, v.Y1); y++)
                            {
                                int i = g.Index(x, y, z);
                                int id = district.ChunkOf[i];
                                if (id <= District.GroundId || g.Cells[i] == 0) continue;
                                if (v.Kinds != 0 && (v.Kinds & (1 << (int)district.Chunks[id].Kind)) == 0) continue;
                                if (pass == 0) { inside.TryGetValue(id, out int n); inside[id] = n + 1; }
                                else if (!ucKitAll.Contains(id)) ucKitIn.Add(i);
                            }
                if (pass == 0)
                    foreach (var kv in inside)
                        if (kv.Value >= WholeShare * Mathf.Max(1, district.Chunks[kv.Key].Cells.Count)) ucKitAll.Add(kv.Key);
            }
            foreach (var kv in inside)
            {
                var c = district.Chunks[kv.Key]; ucKitChunks.Add(kv.Key);
                if (c.MaxX < 0) continue;
                for (int cz = Mathf.Max(0, c.MinZ / C); cz <= Mathf.Min(g.ChunksZ - 1, c.MaxZ / C); cz++)
                    for (int cx = Mathf.Max(0, c.MinX / C); cx <= Mathf.Min(g.ChunksX - 1, c.MaxX / C); cx++)
                    {
                        int key = cz * g.ChunksX + cx;
                        if (!ucKitCols.TryGetValue(key, out var list)) ucKitCols[key] = list = new List<int>();
                        list.Add(kv.Key);
                    }
            }
            foreach (int id in ucKitChunks) if (!UndercityKitView.Whole(district.Chunks[id])) ucKitShown.Add(id);
        }

        // In Remesh, after PlazaHide: the whole kit chunks' cells over column (cx, cz) go out of the grid (PlazaRestore puts them back).
        void UcKitHide(int cx, int cz)
        {
            if (!ReferenceEquals(ucKitFor, district) || ucKitOn != UndercityKitView.Wanted(district)) UcKitBuild();
            if (!ucKitOn || !ucKitCols.TryGetValue(cz * district.Grid.ChunksX + cx, out var ids)) return;
            var g = district.Grid; var cells = g.Cells; int C = VoxelGrid.Chunk;
            int bx0 = cx * C, bx1 = bx0 + C, bz0 = cz * C, bz1 = bz0 + C;
            foreach (int id in ids)
            {
                if (ucKitShown.Contains(id)) continue;
                bool all = ucKitAll.Contains(id);
                foreach (int i in district.Chunks[id].Cells)
                {
                    int x = i % g.W, z = (i / g.W) % g.D;
                    if (x < bx0 || x >= bx1 || z < bz0 || z >= bz1 || cells[i] == 0 || district.ChunkOf[i] != id) continue;
                    if (!all && !ucKitIn.Contains(i)) continue;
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
