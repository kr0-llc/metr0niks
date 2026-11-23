using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Runtime.Dressing
{
    // Undercity pass C, the whole-building view (BOARD "Undercity pass C: plan"; tech-artist; ASSET-102 r4). Each Kit lot (UcLot.Kind == Kit)
    // stands one whole kit building: mesh uc-kit-bldg-<piece> (art/hardlight/kit/kitbash/blender/shape_bake.py: the canon pack GLB at 1:1,
    // origin at the footprint centre on the ground) at the lot's kit centre (KX + KW / 2, KZ + KD / 2), on its floor (world y = 1 + Y), with
    // Unity yaw 90 Rot, scale 1. Voxels stay the truth (TDD-D52): nothing here is a collider or a rule.
    //
    // Destruction (cheapest that reads): at build every triangle goes into the bucket of the sim chunk under its centroid (nudged 0.25 m in
    // toward the building's axis; a centroid over air takes the nearest solid cell below or inward, else the building's commonest chunk). A
    // bucket is merged into HlDressing's 32 m region of its own centre (lit and neon meshes, +0 materials). While its chunk is whole the
    // bucket draws and DistrictView keeps the chunk's voxels out of the column meshes (DistrictView.UcKit.cs, the PlazaHide pattern). On the
    // chunk's first damage (Hp under MaxHp, or not Standing) the bucket drops out and the voxels show, in the baked inks; the falling chunk,
    // the rubble and the dust are today's. Both sides read the same test (Whole), so they never disagree.
    //
    // Colour: the kit's own palette (vertex colour, already ours: resign.py), a saturated red face drawn terracotta (red is the State's only).
    // `look ucbldg off` (or a lot whose mesh is not in HlMeshRefs) leaves that building's voxels showing.
    public static class UndercityKitView
    {
        public const string Prefix = "uc-kit-bldg-";
        public const float Nudge = 0.25f;

        /// Where a mesh comes from (HlMeshRefs); a test swaps it. Null for a missing piece.
        public static System.Func<string, Mesh> Loader = name => HlMeshRefs.TryGet(name, out var m, out _) ? m : null;
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        public static void ClearCache() { meshes.Clear(); }

        public static Mesh MeshOf(UcKitShape s)
        {
            if (s == null || string.IsNullOrEmpty(s.Mesh)) return null;
            if (meshes.TryGetValue(s.Mesh, out var m)) return m;
            m = Loader?.Invoke(s.Mesh);
            if (m != null && !m.isReadable) { Debug.LogWarning("UndercityKitView: '" + m.name + "' is not readable; the voxels stand instead."); m = null; }
            meshes[s.Mesh] = m;
            return m;
        }

        public static UcKitShape ShapeOf(UcLot l) => l != null && l.Kind == UcLotKind.Kit && l.Shape >= 0 && l.Shape < UcKitShapes.All.Length ? UcKitShapes.All[l.Shape] : null;

        /// The kit lots of a district that have a mesh (the ones the view draws and DistrictView hides).
        public static List<UcLot> Lots(District d)
        {
            var l = new List<UcLot>();
            var u = d?.Level?.Under; if (u == null) return l;
            foreach (var lot in u.Lots) if (ShapeOf(lot) != null && MeshOf(ShapeOf(lot)) != null) l.Add(lot);
            return l;
        }

        /// The view draws: `look ucbldg` and at least one kit lot.
        public static bool Wanted(District d) => LookProfile.UcBldg && d?.Level?.Under != null && d.Level.Under.Kit;

        /// A chunk the kit mesh stands for: whole (never damaged) and standing. The voxels show from the first hit on.
        public static bool Whole(Chunk c) => c != null && c.State == ChunkState.Standing && c.Hp >= c.MaxHp;

        /// The mesh placement of a lot: the world point the mesh origin sits on and the yaw.
        public static Vector3 Origin(UcLot l) => new Vector3(l.KX + l.KW * 0.5f, 1f + l.Y, l.KZ + l.KD * 0.5f);
        public static Quaternion Yaw(UcLot l) => Quaternion.Euler(0f, 90f * (l.Rot & 3), 0f);
        /// The lot's uniform mesh scale (UcLot.ScalePct / 100, about the footprint centre on the ground) and its stamped height (m, rounded up).
        public static float Scale(UcLot l) => (l.ScalePct > 0 ? l.ScalePct : 100) / 100f;
        public static int Height(UcLot l) { var s = ShapeOf(l); int pct = l.ScalePct > 0 ? l.ScalePct : 100; return s == null ? 0 : (s.H * pct + 99) / 100; }

        // ---- buckets: one lot's triangles that ride one chunk, in world space

        public sealed class Bucket
        {
            public int Lot, Chunk, Region;
            public Vector3 Centre;
            public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>(), GV = new List<Vector3>(), GN = new List<Vector3>();
            public readonly List<Color> C = new List<Color>(), GC = new List<Color>();
            public readonly List<int> T = new List<int>();
            public int Tris => T.Count / 3 + GV.Count / 3;
        }

        /// Cuts lot l's mesh into chunk buckets (appended to into). Returns the triangle count.
        public static int Buckets(District d, UcLot l, int lotIndex, List<Bucket> into)
        {
            var s = ShapeOf(l); var m = MeshOf(s); if (m == null) return 0;
            var k = UndercityHousingView.Data(m);
            var g = d.Grid; var o = Origin(l); var rot = Yaw(l); float sc = Scale(l);
            var byChunk = new Dictionary<int, Bucket>();
            var vmaps = new Dictionary<int, int[]>();
            // the building's commonest chunk: the fallback for a triangle that finds no cell
            int common = Commonest(d, l);
            if (common <= District.GroundId) return 0;
            int tris = 0;
            for (int t = 0; t < k.T.Length / 3; t++)
            {
                int a = k.T[3 * t], b = k.T[3 * t + 1], c = k.T[3 * t + 2];
                Vector3 wa = o + rot * (k.V[a] * sc), wb = o + rot * (k.V[b] * sc), wc = o + rot * (k.V[c] * sc);
                var cen = (wa + wb + wc) / 3f;
                int ch = ChunkNear(d, l, cen, common);
                if (!byChunk.TryGetValue(ch, out var bk)) { bk = new Bucket { Lot = lotIndex, Chunk = ch }; byChunk[ch] = bk; vmaps[ch] = new int[k.V.Length]; for (int i = 0; i < k.V.Length; i++) vmaps[ch][i] = -1; }
                if (k.Glow[t])
                {
                    foreach (int v in new[] { a, b, c }) { bk.GV.Add(o + rot * (k.V[v] * sc)); bk.GN.Add(rot * k.N[v]); bk.GC.Add(Colour(k.C[v])); }
                }
                else
                {
                    var map = vmaps[ch];
                    foreach (int v in new[] { a, b, c })
                    {
                        if (map[v] < 0) { map[v] = bk.V.Count; bk.V.Add(o + rot * (k.V[v] * sc)); bk.N.Add(rot * k.N[v]); bk.C.Add(Colour(k.C[v])); }
                        bk.T.Add(map[v]);
                    }
                }
                tris++;
            }
            foreach (var kv in byChunk)
            {
                var bk = kv.Value; var sum = Vector3.zero; int n = 0;
                foreach (var v in bk.V) { sum += v; n++; }
                foreach (var v in bk.GV) { sum += v; n++; }
                bk.Centre = n > 0 ? sum / n : o;
                into.Add(bk);
            }
            return tris;
        }

        /// The colour a kit vertex is drawn in (linear, as MeshB takes it): the kit's own, a red face terracotta.
        public static Color Colour(Color linear)
        {
            var gm = linear.gamma;
            return (UndercityHousingView.IsRed(gm) ? UndercityHousingView.Terracotta : gm).linear;
        }

        static int Commonest(District d, UcLot l)
        {
            var g = d.Grid; var count = new Dictionary<int, int>(); int best = 0, bestN = 0;
            var s = ShapeOf(l);
            for (int z = l.KZ; z < l.KZ + l.KD; z++)
                for (int x = l.KX; x < l.KX + l.KW; x++)
                    for (int y = 1 + l.Y; y < 1 + l.Y + Height(l) + 1; y++)
                    {
                        if (!g.InBounds(x, y, z)) continue;
                        int id = d.ChunkOf[g.Index(x, y, z)]; if (id <= District.GroundId) continue;
                        count.TryGetValue(id, out int n); n++; count[id] = n;
                        if (n > bestN || (n == bestN && id < best)) { best = id; bestN = n; }
                    }
            return best;
        }

        // The chunk under a triangle's centroid: the cell nudged in toward the building's axis; over air, the nearest solid cell straight
        // in (up to 4 m) or below (to the lot's floor); else the building's commonest chunk.
        static int ChunkNear(District d, UcLot l, Vector3 p, int common)
        {
            var g = d.Grid; var o = Origin(l);
            var toAxis = new Vector3(o.x - p.x, 0f, o.z - p.z); float len = toAxis.magnitude;
            var dir = len > 1e-4f ? toAxis / len : Vector3.zero;
            var q = p + dir * Nudge;
            int At(Vector3 w)
            {
                int x = Mathf.FloorToInt(w.x), y = Mathf.FloorToInt(w.y), z = Mathf.FloorToInt(w.z);
                if (x < l.KX || x >= l.KX + l.KW || z < l.KZ || z >= l.KZ + l.KD || !g.InBounds(x, y, z)) return 0;
                int id = d.ChunkOf[g.Index(x, y, z)];
                return id > District.GroundId ? id : 0;
            }
            int c = At(q); if (c != 0) return c;
            for (int s = 1; s <= 4; s++) { c = At(q + dir * s); if (c != 0) return c; }
            for (float y = q.y - 1f; y >= 1f + l.Y; y -= 1f) { c = At(new Vector3(q.x, y, q.z)); if (c != 0) return c; }
            return common;
        }
    }

    // ---- HlDressing's side: the buckets of this build, their regions, the drop on a chunk's first damage

    public sealed partial class HlDressing
    {
        public readonly List<UndercityKitView.Bucket> KitBuckets = new List<UndercityKitView.Bucket>();
        public int KitBuildings { get; private set; }
        public int KitTriangles { get; private set; }
        public bool KitOn => builtUcBldg;
        bool builtUcBldg;
        readonly HashSet<int> kitDropped = new HashSet<int>();          // chunks whose buckets dropped (their voxels show)
        readonly Dictionary<int, List<int>> kitByChunk = new Dictionary<int, List<int>>();   // chunk to bucket indices

        void PlaceKit(District d)
        {
            KitBuckets.Clear(); kitDropped.Clear(); kitByChunk.Clear(); KitBuildings = 0; KitTriangles = 0;
            builtUcBldg = UndercityKitView.Wanted(d);
            if (!builtUcBldg) return;
            var lots = d.Level.Under.Lots;
            for (int i = 0; i < lots.Count; i++)
            {
                if (UndercityKitView.ShapeOf(lots[i]) == null) continue;
                int n = UndercityKitView.Buckets(d, lots[i], i, KitBuckets);
                if (n > 0) { KitBuildings++; KitTriangles += n; }
            }
            for (int j = 0; j < KitBuckets.Count; j++)
            {
                var b = KitBuckets[j]; b.Region = RegionOf(b.Centre);
                if (!kitByChunk.TryGetValue(b.Chunk, out var l)) kitByChunk[b.Chunk] = l = new List<int>();
                l.Add(j);
            }
            // the old wall dressing (signs, shutters, AC units, trim, tags) and the wall and rooftop boards on a kit building step aside: the
            // kit carries its own signs (ASSET-101 words). Items and Boards stay as placed (the propaganda ids and the seed pins never move).
            KitSteppedAside = 0;
            foreach (var it in Items) if (!it.Hidden && OnKitLot(it.Pos)) { ucHidden.Add((it.Kind, it.Pos)); KitSteppedAside++; }
            for (int i = 0; i < Boards.Count; i++) if (!Boards[i].Standalone && OnKitLot(Boards[i].Pos) && coveredBoards.Add(i)) KitSteppedAside++;
        }

        public int KitSteppedAside { get; private set; }

        /// True when world point p stands on a drawn kit lot (its 4 m lot plus 1.5 m, so a sign on the wall counts).
        bool OnKitLot(Vector3 p)
        {
            var lots = district?.Level?.Under?.Lots; if (lots == null) return false;
            foreach (var l in lots)
                if (l.Kind == UcLotKind.Kit && p.x > l.X - 1.5f && p.x < l.X + l.W + 1.5f && p.z > l.Z - 1.5f && p.z < l.Z + l.D + 1.5f
                    && UndercityKitView.MeshOf(UndercityKitView.ShapeOf(l)) != null) return true;
            return false;
        }

        // After BuildProps: the Scenario AC units, roof props and bridges standing on a kit building go (the kit has its own).
        void KitStepAsideProps()
        {
            if (!builtUcBldg) return;
            for (int i = props.Count - 1; i >= 0; i--)
            {
                var go = props[i].go;
                if (!go || !OnKitLot(go.transform.position)) continue;
                if (go.name == "ac unit") AcCount--;
                Kill(go); props.RemoveAt(i);
            }
        }

        void KitRegionKeys(HashSet<int> keys) { foreach (var b in KitBuckets) keys.Add(b.Region); }

        bool KitDraws(UndercityKitView.Bucket b, int region) => region == b.Region && !kitDropped.Contains(b.Chunk) && !gone.Contains(b.Chunk);

        // Into the region's lit and neon builders (never into a falling chunk's piece: a chunk that falls shows its voxels first).
        void DrawKit(int region, int chunk)
        {
            if (!builtUcBldg || chunk != 0) return;
            foreach (var b in KitBuckets)
            {
                if (!KitDraws(b, region)) continue;
                int v0 = lit.V.Count;
                lit.V.AddRange(b.V); lit.N.AddRange(b.N); lit.C.AddRange(b.C);
                for (int i = 0; i < b.V.Count; i++) lit.U.Add(Vector2.zero);
                foreach (int t in b.T) lit.T.Add(v0 + t);
                if (b.GV.Count > 0)
                {
                    while (neon.U1.Count < neon.V.Count) neon.U1.Add(Vector3.zero);
                    int n0 = neon.V.Count;
                    for (int i = 0; i < b.GV.Count; i++)
                    {
                        neon.V.Add(b.GV[i]); neon.N.Add(b.GN[i]); var c = b.GC[i]; c.a = 2f; neon.C.Add(c); neon.U.Add(Vector2.zero); neon.U1.Add(new Vector3(0f, 0f, SignGlyphs.Solid));
                        neon.T.Add(n0 + i);
                    }
                }
            }
        }

        // Each frame: a whole chunk that took its first hit (or let go) drops its buckets; their regions rebuild without them.
        void KitPoll()
        {
            if (!builtUcBldg || district == null || kitByChunk.Count == 0) return;
            var chunks = district.Chunks;
            foreach (var kv in kitByChunk)
            {
                if (kitDropped.Contains(kv.Key)) continue;
                if (kv.Key < chunks.Count && UndercityKitView.Whole(chunks[kv.Key])) continue;
                kitDropped.Add(kv.Key);
                foreach (int j in kv.Value) dirtyRegions.Add(KitBuckets[j].Region);
            }
        }

        void KitTake(int chunk)
        {
            if (!builtUcBldg || !kitByChunk.TryGetValue(chunk, out var l)) return;
            foreach (int j in l) dirtyRegions.Add(KitBuckets[j].Region);
        }

        /// Tests: the buckets of chunk id still drawn.
        public int KitBucketsShown(int chunk)
        {
            if (!kitByChunk.TryGetValue(chunk, out var l) || kitDropped.Contains(chunk) || gone.Contains(chunk)) return 0;
            return l.Count;
        }
    }
}
