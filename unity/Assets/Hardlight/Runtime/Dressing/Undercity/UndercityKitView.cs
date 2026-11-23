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

        public static Mesh MeshOf(UcKitShape s) => s == null ? null : MeshNamed(s.Mesh);
        /// The far LOD of a shape (shape_bake.py: about 30% of the near mesh), or null.
        public static Mesh FarOf(UcKitShape s) => s == null ? null : MeshNamed(s.Mesh + FarSuffix);
        public const string FarSuffix = "-far";

        public static Mesh MeshNamed(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (meshes.TryGetValue(name, out var m)) return m;
            m = Loader?.Invoke(name);
            if (m != null && !m.isReadable) { Debug.LogWarning("UndercityKitView: '" + m.name + "' is not readable; the voxels stand instead."); m = null; }
            meshes[name] = m;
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

        // ---- instances: a kit mesh placed over Gen's voxels (a whole building on its lot, a deck span or pier skin, a gateway skywalk), and
        // the volumes whose whole chunks DistrictView hides while the meshes stand for them

        public sealed class Inst
        {
            public Mesh Near, Far; public Matrix4x4 M; public Vector3 Axis;
            public int X0, Z0, X1, Z1, Y0, Y1;   // the cells a triangle may take its chunk from (x, z half-open; grid rows y0..y1 half-open)
            public int Lot = -1; public string Name;
        }
        public struct Vol { public int X0, Z0, X1, Z1, Y0, Y1; public int Kinds; }   // Kinds: bit per ChunkKind allowed, 0 any

        public const string DeckMesh = "uc-kit-hw-Straight16", PierMesh = "uc-kit-hw-Pier", GateMesh = "uc-kit-sky-Conduit";
        public const float DeckPieceW = 16.2f, DeckPieceL = 16f, PierW = 19.4f, PierH = 10.22f, PierD = 11.4f, GateL = 28f, GateH = 9.6f, GateBodyH = 5.5f, GateD = 4.4f;   // GateBodyH: the skywalk's body top (its mast reaches GateH)
        /// `look ucbldg` on draws the deck, pier and gateway skins too (push 2); a test may turn them off.
        public static bool DeckSkins = true, GateSkins = true;

        /// A map prim that is a gateway: a box 12 m up over a slum alley, 8 to 20 m across (city-planning s14 gateways, undercity_compose.py).
        public static bool IsGate(int[] b, RaidLevel lv) => b[1] == 12 && b[0] < lv.AvA && b[3] >= 8 && b[3] <= 20;

        /// Every instance of a district's kit view and the hide volumes, in a fixed order.
        public static List<Inst> Instances(District d, List<Vol> vols = null)
        {
            var list = new List<Inst>();
            var lv = d?.Level; var u = lv?.Under; if (u == null) return list;
            for (int i = 0; i < u.Lots.Count; i++)
            {
                var l = u.Lots[i]; var s = ShapeOf(l); var m = MeshOf(s); if (m == null) continue;
                int h = Height(l);
                list.Add(new Inst { Near = m, Far = FarOf(s), M = Matrix4x4.TRS(Origin(l), Yaw(l), Vector3.one * Scale(l)), Axis = Origin(l),
                    X0 = l.KX, Z0 = l.KZ, X1 = l.KX + l.KW, Z1 = l.KZ + l.KD, Y0 = 1 + l.Y, Y1 = 1 + l.Y + h + 1, Lot = i, Name = s.Mesh });
                vols?.Add(new Vol { X0 = l.KX, Z0 = l.KZ, X1 = l.KX + l.KW, Z1 = l.KZ + l.KD, Y0 = 1 + l.Y, Y1 = 1 + l.Y + h });
            }
            // the transit deck (Decks[0], along z): two kit road pieces side by side per span, a straddle pier per pillar pair
            var deckM = DeckSkins ? MeshNamed(DeckMesh) : null; var pierM = DeckSkins ? MeshNamed(PierMesh) : null;
            if (lv.Decks.Count > 0 && !lv.Decks[0].AlongX && (deckM != null || pierM != null))
            {
                var dk = lv.Decks[0]; float top = dk.Top + 1f;   // world y of the deck's road (the slab's top)
                if (deckM != null)
                    foreach (var sp in lv.Spans)
                    {
                        if (sp.Deck != 0 || sp.W != dk.W || sp.X != dk.A0) continue;
                        float len = sp.Z1 - sp.Z0, half = dk.W * 0.5f;
                        for (int k = 0; k < 2; k++)
                        {
                            var at = new Vector3(dk.A0 + half * (k + 0.5f), top, (sp.Z0 + sp.Z1) * 0.5f);
                            list.Add(new Inst { Near = deckM, M = Matrix4x4.TRS(at, Quaternion.Euler(0f, 90f, 0f), new Vector3(len / DeckPieceL, 1f, half / DeckPieceW)),
                                Axis = new Vector3(dk.A0 + half, top, at.z), X0 = dk.A0, Z0 = sp.Z0, X1 = dk.A0 + dk.W, Z1 = sp.Z1, Y0 = dk.Top - 1, Y1 = dk.Top + 1, Name = DeckMesh });
                        }
                    }
                if (pierM != null)
                    foreach (int p in dk.Pairs)
                    {
                        var at = new Vector3(dk.A0 + dk.W * 0.5f, 1f + dk.Floor, p + 1f);
                        list.Add(new Inst { Near = pierM, M = Matrix4x4.TRS(at, Quaternion.identity, new Vector3((dk.W - 4f) / PierW, (dk.Top - 2f - dk.Floor) / PierH, 4f / PierD)),
                            Axis = at, X0 = dk.A0, Z0 = p - 1, X1 = dk.A0 + dk.W, Z1 = p + 3, Y0 = 1 + dk.Floor, Y1 = dk.Top, Name = PierMesh });
                    }
                vols?.Add(new Vol { X0 = dk.A0, Z0 = dk.L0, X1 = dk.A0 + dk.W, Z1 = dk.L1, Y0 = 1 + dk.Floor, Y1 = dk.Top + 1,
                    Kinds = (1 << (int)ChunkKind.Span) | (1 << (int)ChunkKind.Pillar) | (1 << (int)ChunkKind.Cap) });
            }
            // the gateways (map prims at 12 m over a slum alley): kit skywalks side by side, as deep as the box
            var gateM = GateSkins ? MeshNamed(GateMesh) : null;
            if (gateM != null)
                foreach (var b in u.Prims)
                {
                    int x = b[0], y = b[1], z = b[2], w = b[3], h = b[4], dd = b[5];
                    if (!IsGate(b, lv)) continue;
                    int n = Mathf.Max(1, Mathf.RoundToInt(dd / GateD)); float step = dd / (float)n;
                    for (int k = 0; k < n; k++)
                    {
                        var at = new Vector3(x + w * 0.5f, 1f + y, z + step * (k + 0.5f));
                        list.Add(new Inst { Near = gateM, M = Matrix4x4.TRS(at, Quaternion.identity, new Vector3(w / GateL, h / GateBodyH, step / GateD)),   // the body fills the box to its top (05-fade: a box top showed over the skin)
                            Axis = new Vector3(x + w * 0.5f, 1f + y, z + dd * 0.5f), X0 = x, Z0 = z, X1 = x + w, Z1 = z + dd, Y0 = 1 + y, Y1 = 1 + y + h, Name = GateMesh });
                    }
                    vols?.Add(new Vol { X0 = x, Z0 = z, X1 = x + w, Z1 = z + dd, Y0 = 1 + y, Y1 = 1 + y + h });
                }
            return list;
        }

        // ---- buckets: one instance's triangles that ride one chunk, in world space (near; far for the LOD; glow into the neon)

        public sealed class Bucket
        {
            public int Lot, Chunk, Region;
            public Vector3 Centre;
            public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>(), GV = new List<Vector3>(), GN = new List<Vector3>(), FV = new List<Vector3>(), FN = new List<Vector3>();
            public readonly List<Color> C = new List<Color>(), GC = new List<Color>(), FC = new List<Color>();
            public readonly List<int> T = new List<int>(), FT = new List<int>();
            public int Tris => T.Count / 3 + GV.Count / 3;
            public int FarTris => FT.Count / 3 + GV.Count / 3;
        }

        /// Cuts lot l's mesh into chunk buckets (appended to into). Returns the triangle count.
        public static int Buckets(District d, UcLot l, int lotIndex, List<Bucket> into)
        {
            foreach (var it in Instances(d)) if (it.Lot == lotIndex) return Buckets(d, it, into);
            return 0;
        }

        /// Cuts an instance's meshes into chunk buckets (appended to into). Returns the near triangle count.
        public static int Buckets(District d, Inst it, List<Bucket> into)
        {
            if (it.Near == null) return 0;
            int common = Commonest(d, it);
            if (common <= District.GroundId) return 0;
            var byChunk = new Dictionary<int, Bucket>();
            Bucket Of(int ch) { if (!byChunk.TryGetValue(ch, out var bk)) { bk = new Bucket { Lot = it.Lot, Chunk = ch }; byChunk[ch] = bk; } return bk; }
            var nm = it.M.inverse.transpose;
            int tris = Cut(d, it, it.Near, nm, common, Of, false);
            if (it.Far != null) Cut(d, it, it.Far, nm, common, Of, true);
            foreach (var kv in byChunk)
            {
                var bk = kv.Value; var sum = Vector3.zero; int n = 0;
                foreach (var v in bk.V) { sum += v; n++; }
                foreach (var v in bk.GV) { sum += v; n++; }
                if (n == 0) foreach (var v in bk.FV) { sum += v; n++; }
                bk.Centre = n > 0 ? sum / n : it.Axis;
                into.Add(bk);
            }
            return tris;
        }

        // ---- support: the one test for "something stands on voxels or the street" (the no-float test reads it)

        /// True when a solid cell (grid row r, top at r + 1) has its top or its bottom within 0.5 m of world y at (x, z), or y is the street.
        public static bool SolidAt(District d, float x, float y, float z)
        {
            if (y <= 1.5f) return true;
            int cx = Mathf.FloorToInt(x), cz = Mathf.FloorToInt(z);
            for (int r = Mathf.FloorToInt(y - 1.5f); r <= Mathf.FloorToInt(y + 0.5f); r++)
                if (d.Grid.InBounds(cx, r, cz) && d.Grid.Get(cx, r, cz) != 0 && (Mathf.Abs(r + 1f - y) <= 0.5f || Mathf.Abs(r - y) <= 0.5f)) return true;
            return false;
        }

        static int Cut(District d, Inst it, Mesh m, Matrix4x4 nm, int common, System.Func<int, Bucket> of, bool far)
        {
            var k = UndercityHousingView.Data(m);
            var maps = new Dictionary<int, int[]>();
            int tris = 0;
            for (int t = 0; t < k.T.Length / 3; t++)
            {
                int a = k.T[3 * t], b = k.T[3 * t + 1], c = k.T[3 * t + 2];
                if (far && k.Glow[t]) continue;   // the near glow faces stay in the neon mesh at every distance
                var cen = (it.M.MultiplyPoint3x4(k.V[a]) + it.M.MultiplyPoint3x4(k.V[b]) + it.M.MultiplyPoint3x4(k.V[c])) / 3f;
                int ch = ChunkNear(d, it, cen, common);
                var bk = of(ch);
                if (!far && k.Glow[t])
                {
                    foreach (int v in new[] { a, b, c }) { bk.GV.Add(it.M.MultiplyPoint3x4(k.V[v])); bk.GN.Add(nm.MultiplyVector(k.N[v]).normalized); bk.GC.Add(Colour(k.C[v])); }
                }
                else
                {
                    if (!maps.TryGetValue(ch, out var map)) { map = new int[k.V.Length]; for (int i = 0; i < map.Length; i++) map[i] = -1; maps[ch] = map; }
                    var V = far ? bk.FV : bk.V; var N = far ? bk.FN : bk.N; var C = far ? bk.FC : bk.C; var T = far ? bk.FT : bk.T;
                    foreach (int v in new[] { a, b, c })
                    {
                        if (map[v] < 0) { map[v] = V.Count; V.Add(it.M.MultiplyPoint3x4(k.V[v])); N.Add(nm.MultiplyVector(k.N[v]).normalized); C.Add(Colour(k.C[v])); }
                        T.Add(map[v]);
                    }
                }
                tris++;
            }
            return tris;
        }

        /// The colour a kit vertex is drawn in (linear, as MeshB takes it): the kit's own, a red face terracotta.
        public static Color Colour(Color linear)
        {
            var gm = linear.gamma;
            return (UndercityHousingView.IsRed(gm) ? UndercityHousingView.Terracotta : gm).linear;
        }

        static int Commonest(District d, Inst it)
        {
            var g = d.Grid; var count = new Dictionary<int, int>(); int best = 0, bestN = 0;
            for (int z = it.Z0; z < it.Z1; z++)
                for (int x = it.X0; x < it.X1; x++)
                    for (int y = it.Y0; y < it.Y1; y++)
                    {
                        if (!g.InBounds(x, y, z)) continue;
                        int id = d.ChunkOf[g.Index(x, y, z)]; if (id <= District.GroundId) continue;
                        count.TryGetValue(id, out int n); n++; count[id] = n;
                        if (n > bestN || (n == bestN && id < best)) { best = id; bestN = n; }
                    }
            return best;
        }

        // The chunk under a triangle's centroid: the cell nudged in toward the instance's axis; over air, the nearest solid cell straight
        // in (up to 4 m) or below (to the instance's floor); else the instance's commonest chunk.
        static int ChunkNear(District d, Inst it, Vector3 p, int common)
        {
            var g = d.Grid; var o = it.Axis;
            var toAxis = new Vector3(o.x - p.x, 0f, o.z - p.z); float len = toAxis.magnitude;
            var dir = len > 1e-4f ? toAxis / len : Vector3.zero;
            var q = p + dir * Nudge;
            int At(Vector3 w)
            {
                int x = Mathf.FloorToInt(w.x), y = Mathf.FloorToInt(w.y), z = Mathf.FloorToInt(w.z);
                if (x < it.X0 || x >= it.X1 || z < it.Z0 || z >= it.Z1 || y < it.Y0 || y >= it.Y1 || !g.InBounds(x, y, z)) return 0;
                int id = d.ChunkOf[g.Index(x, y, z)];
                return id > District.GroundId ? id : 0;
            }
            q.y = Mathf.Clamp(q.y, it.Y0 + 0.5f, it.Y1 - 0.5f);
            int c = At(q); if (c != 0) return c;
            for (int s = 1; s <= 4; s++) { c = At(q + dir * s); if (c != 0) return c; }
            for (float y = q.y - 1f; y >= it.Y0; y -= 1f) { c = At(new Vector3(q.x, y, q.z)); if (c != 0) return c; }
            for (float y = q.y + 1f; y < it.Y1; y += 1f) { c = At(new Vector3(q.x, y, q.z)); if (c != 0) return c; }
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
            foreach (var it in UndercityKitView.Instances(d))
            {
                int n = UndercityKitView.Buckets(d, it, KitBuckets);
                if (n > 0) { if (it.Lot >= 0) KitBuildings++; KitTriangles += n; }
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
            return OnGate(p);
        }

        /// True when world point p stands on a skinned gateway (its roof or faces, from 1 m under its underside): no old dressing there (a
        /// roof prop stood over the skywalk in 04-push2).
        bool OnGate(Vector3 p)
        {
            if (!builtUcBldg || !UndercityKitView.GateSkins || UndercityKitView.MeshNamed(UndercityKitView.GateMesh) == null || district?.Level?.Under == null) return false;
            foreach (var b in district.Level.Under.Prims)
                if (UndercityKitView.IsGate(b, district.Level) && p.x > b[0] - 1.5f && p.x < b[0] + b[3] + 1.5f && p.z > b[2] - 1.5f && p.z < b[2] + b[5] + 1.5f && p.y > b[1] - 1f) return true;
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

        // Into the region's kit builders (near and far, emitted under one LODGroup by EmitKit) and the neon builder; never into a falling
        // chunk's piece (a chunk that falls shows its voxels first).
        readonly MeshB kitNear = new MeshB(), kitFar = new MeshB();
        /// The far LOD's switch: the near mesh shows down to this screen height of a KitLodSize m region (about 87 m at a 60 degree lens).
        public const float KitLodHeight = 0.4f, KitLodSize = 40f, KitCullHeight = 0.004f;
        public static bool KitLodOn = true;

        void DrawKit(int region, int chunk)
        {
            kitNear.Clear(); kitFar.Clear();
            if (!builtUcBldg || chunk != 0) return;
            foreach (var b in KitBuckets)
            {
                if (!KitDraws(b, region)) continue;
                Copy(kitNear, b.V, b.N, b.C, b.T);
                if (KitLodOn) Copy(kitFar, b.FV.Count > 0 ? b.FV : b.V, b.FV.Count > 0 ? b.FN : b.N, b.FV.Count > 0 ? b.FC : b.C, b.FV.Count > 0 ? b.FT : b.T);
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

        static void Copy(MeshB into, List<Vector3> v, List<Vector3> n, List<Color> c, List<int> t)
        {
            int v0 = into.V.Count;
            into.V.AddRange(v); into.N.AddRange(n); into.C.AddRange(c);
            for (int i = 0; i < v.Count; i++) into.U.Add(Vector2.zero);
            foreach (int k in t) into.T.Add(v0 + k);
        }

        // The kit buildings' own material (Undercity look S5): a copy of litMat with the InkKitShade floats on, so props, signs and decals keep litMat
        // as it was. 0 on a float turns that part off (the A/B, `look`-style tuning from the dev console or a test). Rebuilt when litMat is.
        public static float KitShadePalette = 0.85f, KitShadeGrime = 0.6f, KitShadeStreaks = 0f, KitShadePanels = 0.5f, KitShadeWindows = 0f;   // lead's pick from the S5 captures (FLAT): streaks read as soft wash and window slots land on signs and awnings, so both are off until the night tuning pass
        Material kitMat, kitMatSrc;
        Material KitMat()
        {
            if (kitMat != null && kitMatSrc == litMat) return kitMat;
            if (kitMat != null) Kill(kitMat);
            kitMatSrc = litMat; kitMat = new Material(litMat) { name = "hl kit buildings" };
            kitMat.SetFloat("_KitPalette", KitShadePalette); kitMat.SetFloat("_KitGrime", KitShadeGrime); kitMat.SetFloat("_KitStreaks", KitShadeStreaks);
            kitMat.SetFloat("_KitPanels", KitShadePanels); kitMat.SetFloat("_KitWindows", KitShadeWindows);
            return kitMat;
        }

        /// After the region's own meshes: the kit near and far meshes under a "kit lod" object with a LODGroup (one draw at a time).
        void EmitKit(GameObject root)
        {
            if (kitNear.V.Count == 0) return;
            var lod = new GameObject("kit lod"); lod.transform.SetParent(root.transform, false);
            var near = Emit(lod, "kit near", kitNear, KitMat(), true);
            var far = KitLodOn ? Emit(lod, "kit far", kitFar, KitMat(), false) : null;
            if (far == null) return;
            var lg = lod.AddComponent<LODGroup>();
            lg.SetLODs(new[] { new LOD(KitLodHeight, new Renderer[] { near.GetComponent<Renderer>() }), new LOD(KitCullHeight, new Renderer[] { far.GetComponent<Renderer>() }) });
            lg.RecalculateBounds(); lg.size = KitLodSize;
        }

        // ---- the skyline past the grid (pack_02, view only: no chunk, no collider; one merged mesh, one draw, no shadow)
        public const string SkylinePrefix = "uc-kit-bg-";
        static readonly string[] SkyPieces = { "BG_01", "BG_02", "BG_03", "BG_04", "BG_05", "BG_06", "BG_08" };
        public int SkylinePieces { get; private set; }
        /// The skyline stands this far under the street, so its feet sink in the haze past the grid edge (no tower floats on the pale floor).
        public const float SkylineSink = -12f;

        /// A dark ground past the grid edge, under the skyline (the pale haze floor showed under the towers): the street ink, 3 cm under the street so
        /// it never fights the grid floor, in the skyline's one mesh (no extra draw, no shadow). `SkylineGround = false` shows the old haze (A/B).
        public static bool SkylineGround = true;
        public const float SkylineReach = 330f, SkylineReachEast = 120f, SkylineGroundY = 0.97f;
        static readonly Color SkylineGroundInk = HlPalette.Hex("3d3f5e");   // RInk.Street, the street material's colour

        static void SkylineFloor(MeshB b, int L, int D)
        {
            float R = SkylineReach, E = SkylineReachEast, y = SkylineGroundY;
            // a ring of four quads around the grid rect (none over it, so no overlap with the street): west, east, then south and north between them
            b.Flat(new Vector3(-R * 0.5f, y, D * 0.5f), 0f, R, D + 2f * R, SkylineGroundInk);
            b.Flat(new Vector3(L + E * 0.5f, y, D * 0.5f), 0f, E, D + 2f * R, SkylineGroundInk);
            b.Flat(new Vector3(L * 0.5f, y, -R * 0.5f), 0f, L, R, SkylineGroundInk);
            b.Flat(new Vector3(L * 0.5f, y, D + R * 0.5f), 0f, L, R, SkylineGroundInk);
        }

        void BuildSkyline(District d)
        {
            SkylinePieces = 0;
            if (!builtUcBldg) return;
            int L = d.Grid.W, D = d.Grid.D;
            var b = new MeshB();
            void Put(string name, float x, float z, float yaw, float sc = 1f)
            {
                var m = UndercityKitView.MeshNamed(SkylinePrefix + name); if (m == null) return;
                var k = UndercityHousingView.Data(m); var M = Matrix4x4.TRS(new Vector3(x, SkylineSink, z), Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc);
                int v0 = b.V.Count;
                for (int i = 0; i < k.V.Length; i++) { b.V.Add(M.MultiplyPoint3x4(k.V[i])); b.N.Add(M.MultiplyVector(k.N[i]).normalized); b.C.Add(UndercityKitView.Colour(k.C[i])); b.U.Add(Vector2.zero); }
                foreach (int t in k.T) b.T.Add(v0 + t);
                SkylinePieces++;
            }
            // north and south: a row 60 to 110 m out and a taller row 160 to 220 m out; west: the same behind the insertion. The east (the
            // Uplink's side) stays open, so nothing rises over the beacon from the insertion. Deterministic: the order is the layout.
            int n = 0;
            for (float x = 20f; x < L - 120f; x += 74f, n++)
            {
                Put(SkyPieces[n % SkyPieces.Length], x, -70f - (n % 3) * 18f, 90f * (n % 4));
                Put(SkyPieces[(n + 3) % SkyPieces.Length], x + 30f, D + 70f + (n % 2) * 22f, 90f * ((n + 1) % 4));
            }
            for (float z = 30f; z < D; z += 80f, n++) Put(SkyPieces[(n + 5) % SkyPieces.Length], -80f - (n % 3) * 16f, z, 90f * (n % 4));
            Put("Mega_01", L * 0.3f, -230f, 0f); Put("Mega_02", L * 0.62f, D + 220f, 180f); Put("Mega_01", -240f, D * 0.5f, 90f); Put("Mega_02", L * 0.85f, -260f, 90f);
            if (SkylineGround && b.V.Count > 0) SkylineFloor(b, L, D);
            if (b.V.Count == 0) return;
            var root = new GameObject("kit skyline"); root.transform.SetParent(transform, false); regions[-7] = root;
            Emit(root, "skyline", b, litMat, false);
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
