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
    // chunk's first damage stage (a third of its Hp gone, or not Standing) the bucket drops out and the voxels show, in the baked inks; the falling chunk,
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
        public static void ClearCache() { meshes.Clear(); walls.Clear(); }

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

        /// A chunk the kit mesh stands for: standing and not yet at its first damage stage (a third of its Hp gone). The voxels show from that stage on.
        public static bool Whole(Chunk c) => c != null && c.State == ChunkState.Standing && c.Stage == 0;   // kr0 c12b6bbe: a first scratch no longer swaps the whole building to voxels

        /// Can a shot ever break this chunk (the sim's own test, District.Damage)? Not a ground chunk, a relay's spot or a hall's shell (District.Standing), nor an immune support.
        public static bool Destroyable(District d, Chunk c) =>
            c != null && c.Kind != ChunkKind.Ground && (d == null || (!d.Standing(c.Id) && !(d.Immune.Count > 0 && d.Immune.Contains(c.Id))));

        /// Whole for a district's chunk: one that cannot be destroyed never changes its look whatever its damage counters say (kr0 c12b6bbe: "shooting a building shouldn't change its appearance").
        public static bool Whole(District d, Chunk c) => c != null && (Destroyable(d, c) ? Whole(c) : c.State == ChunkState.Standing);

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
            public int Lot, Chunk, Region; public string Name;
            public Vector3 Centre;
            public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>(), GV = new List<Vector3>(), GN = new List<Vector3>(), FV = new List<Vector3>(), FN = new List<Vector3>();
            public readonly List<Color> C = new List<Color>(), GC = new List<Color>(), FC = new List<Color>();
            public readonly List<Vector2> UV = new List<Vector2>(), FUV = new List<Vector2>();   // S5: the face-local bay and floor coordinates of a wall panel (WallInfo), zero elsewhere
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
        /// decks: the level's roof route decks when the caller has them (UndercityRoofDecks.Of reads the map file: once a build, not once a lot).
        public static int Buckets(District d, Inst it, List<Bucket> into, List<UndercityRoofDecks.Deck> decks = null)
        {
            if (it.Near == null) return 0;
            int common = Commonest(d, it);
            if (common <= District.GroundId) return 0;
            var byChunk = new Dictionary<int, Bucket>();
            Bucket Of(int ch) { if (!byChunk.TryGetValue(ch, out var bk)) { bk = new Bucket { Lot = it.Lot, Name = it.Name, Chunk = ch }; byChunk[ch] = bk; } return bk; }
            var nm = it.M.inverse.transpose;
            var deck = it.Lot >= 0 ? (decks ?? UndercityRoofDecks.Of(d.Level)).Find(q => q.Lot == it.Lot) : null;   // a roof route's deck: the mesh's loose roof bits are clipped off
            int tris = Cut(d, it, it.Near, nm, common, Of, false, deck);
            if (it.Far != null) Cut(d, it, it.Far, nm, common, Of, true, deck);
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

        static int Cut(District d, Inst it, Mesh m, Matrix4x4 nm, int common, System.Func<int, Bucket> of, bool far, UndercityRoofDecks.Deck deck = null)
        {
            var k = UndercityHousingView.Data(m);
            var loose = deck != null ? UndercityRoofDecks.Loose(d.Grid, deck, k.V, k.T, it.M) : null;
            var wi = WallOf(m, k);
            // a lot's mesh may be scaled (ScalePct 150 or 200): bays and floors are in world metres, so the pane stays 1.2 x 1.6 m and a floor 3.5 m
            float sxz = it.M.lossyScale.x, syy = it.M.lossyScale.y;
            var maps = new Dictionary<int, Dictionary<long, int>>();
            int tris = 0;
            // a roof route's loose roof part: the share of the triangle under the deck's plane, with its own corners (no sharing with its neighbours)
            List<Vector3> fan = loose != null ? new List<Vector3>(4) : null;
            bool Clipped(int t)
            {
                int a = k.T[3 * t], b = k.T[3 * t + 1], c = k.T[3 * t + 2];
                UndercityRoofDecks.ClipBelow(it.M.MultiplyPoint3x4(k.V[a]), it.M.MultiplyPoint3x4(k.V[b]), it.M.MultiplyPoint3x4(k.V[c]), deck.Top, fan);
                if (fan.Count == 0) return false;
                var P = new Vector3[fan.Count]; var cen = Vector3.zero;
                for (int i = 0; i < fan.Count; i++) { P[i] = k.V[a] * fan[i].x + k.V[b] * fan[i].y + k.V[c] * fan[i].z; cen += it.M.MultiplyPoint3x4(P[i]) / fan.Count; }
                var bk = of(ChunkNear(d, it, cen, common)); bool glow = !far && k.Glow[t]; int comp = wi.Comp[t];
                Vector3 Nrm(int i) => nm.MultiplyVector(k.N[a] * fan[i].x + k.N[b] * fan[i].y + k.N[c] * fan[i].z).normalized;
                Color Col(int i) => Colour(k.C[a] * fan[i].x + k.C[b] * fan[i].y + k.C[c] * fan[i].z);
                if (glow)
                {
                    for (int i = 1; i + 1 < fan.Count; i++) foreach (int q in new[] { 0, i, i + 1 }) { bk.GV.Add(it.M.MultiplyPoint3x4(P[q])); bk.GN.Add(Nrm(q)); bk.GC.Add(Col(q)); }
                    return true;
                }
                var V = far ? bk.FV : bk.V; var N = far ? bk.FN : bk.N; var C = far ? bk.FC : bk.C; var T = far ? bk.FT : bk.T; var UV = far ? bk.FUV : bk.UV;
                int v0 = V.Count;
                for (int i = 0; i < fan.Count; i++)
                {
                    V.Add(it.M.MultiplyPoint3x4(P[i])); N.Add(Nrm(i)); var col = Col(i); col.a = comp > 0 ? wi.Alpha(comp, syy) : 0f; C.Add(col);
                    UV.Add(comp > 0 ? wi.Bay(comp, P[i], sxz, syy) : Vector2.zero);
                }
                for (int i = 1; i + 1 < fan.Count; i++) { T.Add(v0); T.Add(v0 + i); T.Add(v0 + i + 1); }
                return true;
            }
            for (int t = 0; t < k.T.Length / 3; t++)
            {
                int a = k.T[3 * t], b = k.T[3 * t + 1], c = k.T[3 * t + 2];
                if (far && k.Glow[t]) continue;   // the near glow faces stay in the neon mesh at every distance
                if (loose != null && loose[t]) { if (Clipped(t)) tris++; continue; }
                var cen = (it.M.MultiplyPoint3x4(k.V[a]) + it.M.MultiplyPoint3x4(k.V[b]) + it.M.MultiplyPoint3x4(k.V[c])) / 3f;
                int ch = ChunkNear(d, it, cen, common);
                var bk = of(ch);
                if (!far && k.Glow[t])
                {
                    for (int vi = 0; vi < 3; vi++) { int v = vi == 0 ? a : vi == 1 ? b : c; bk.GV.Add(it.M.MultiplyPoint3x4(k.V[v])); bk.GN.Add(nm.MultiplyVector(k.N[v]).normalized); bk.GC.Add(Colour(k.C[v])); }
                }
                else
                {
                    if (!maps.TryGetValue(ch, out var map)) { map = new Dictionary<long, int>(); maps[ch] = map; }
                    var V = far ? bk.FV : bk.V; var N = far ? bk.FN : bk.N; var C = far ? bk.FC : bk.C; var T = far ? bk.FT : bk.T; var UV = far ? bk.FUV : bk.UV;
                    int comp = wi.Comp[t];
                    for (int vi = 0; vi < 3; vi++)
                    {
                        int v = vi == 0 ? a : vi == 1 ? b : c;
                        // a vertex shared by two faces (or a wall and a sign) is split per face, so each keeps its own bay coordinates and flag
                        long key = (long)v * (wi.Count + 1) + comp;
                        if (!map.TryGetValue(key, out int at))
                        {
                            at = V.Count; map[key] = at; V.Add(it.M.MultiplyPoint3x4(k.V[v])); N.Add(nm.MultiplyVector(k.N[v]).normalized);
                            var col = Colour(k.C[v]); col.a = comp > 0 ? wi.Alpha(comp, syy) : 0f; C.Add(col);   // alpha is the wall's floor count over 128 (0 = not a wall): HlInkLit reads it only on the kit window glow
                            UV.Add(comp > 0 ? wi.Bay(comp, k.V[v], sxz, syy) : Vector2.zero);
                        }
                        T.Add(at);
                    }
                }
                tris++;
            }
            return tris;
        }

        // ---- wall panels (Undercity look S5): which triangles are a real wall, for the night window slots. A wall is a connected set of vertical,
        // coplanar triangles (shared vertices, normals within 12 degrees, planes within 0.3 m) of at least 8 m2, 2.5 m tall and wide, at least
        // half the area of its bounding rectangle. Signs, awnings, pipes, lamp arms, railings and roof props never reach that. Pure: tests read it.
        public const float WallMinArea = 8f, WallMinSize = 2.5f, WallFill = 0.3f, BayWidth = 2.0f, FloorHeight = 3.5f, FloorsEnc = 128f;

        public sealed class WallInfo
        {
            public int[] Comp;                       // per triangle: 0 not a wall, else the wall's index (1..Count)
            public int Count;
            public Vector3[] Tan; public float[] MinT, MinY, W, H; public int[] Bays, Floors;
            /// The vertex alpha of wall c: floors / 128, so the shader knows how many 3.5 m rows the face holds (0 is not a wall).
            public float Alpha(int c, float sy = 1f) => Mathf.Min(FloorsAt(c, sy), 127) / FloorsEnc;
            public int FloorsAt(int c, float sy) => Mathf.Max(1, Mathf.FloorToInt(H[c] * sy / FloorHeight));
            /// The face-local coordinate of a local-space point on wall c: x in bays, y in floors, whole numbers at the cell edges, so a slot
            /// inside a cell is never cut by a corner and the cells are as close to 3.2 m x 3.6 m as the face allows.
            public Vector2 Bay(int c, Vector3 p) => Bay(c, p, 1f, 1f);
            /// Scaled (the far ring stretches its pieces): bays of about 2 m of scaled width, rows of exactly 3.5 m of scaled height.
            public Vector2 Bay(int c, Vector3 p, float sxz, float sy) => new Vector2((Vector3.Dot(p, Tan[c]) - MinT[c]) / W[c] * Mathf.Max(1, Mathf.RoundToInt(W[c] * sxz / BayWidth)), (p.y - MinY[c]) * sy / FloorHeight);
        }

        static readonly Dictionary<Mesh, WallInfo> walls = new Dictionary<Mesh, WallInfo>();

        public static WallInfo WallOf(Mesh m, UndercityHousingView.KitData k)
        {
            if (walls.TryGetValue(m, out var w)) return w;
            return walls[m] = FindWalls(k.V, k.T);
        }

        public static WallInfo FindWalls(Vector3[] V, int[] T)
        {
            int nt = T.Length / 3;
            var comp = new int[nt]; var nrm = new Vector3[nt]; var area = new float[nt]; var d = new float[nt]; var vert = new bool[nt];
            var parent = new int[nt];
            for (int t = 0; t < nt; t++)
            {
                parent[t] = t;
                var a = V[T[3 * t]]; var cr = Vector3.Cross(V[T[3 * t + 1]] - a, V[T[3 * t + 2]] - a);
                float len = cr.magnitude; area[t] = len * 0.5f;
                if (len < 1e-6f) continue;
                nrm[t] = cr / len; d[t] = Vector3.Dot(nrm[t], a); vert[t] = Mathf.Abs(nrm[t].y) < 0.1f;
            }
            int Find(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
            var byPos = new Dictionary<Vector3Int, int>();   // a welded vertex (2 cm) to the first triangle that touched it
            for (int t = 0; t < nt; t++)
            {
                if (!vert[t]) continue;
                for (int j = 0; j < 3; j++)
                {
                    var p = V[T[3 * t + j]]; var key = new Vector3Int(Mathf.RoundToInt(p.x * 50f), Mathf.RoundToInt(p.y * 50f), Mathf.RoundToInt(p.z * 50f));
                    if (byPos.TryGetValue(key, out int o))
                    {
                        if (Vector3.Dot(nrm[o], nrm[t]) > 0.98f && Mathf.Abs(d[o] - d[t]) < 0.3f) parent[Find(t)] = Find(o);
                    }
                    else byPos[key] = t;
                }
            }
            var info = new WallInfo { Comp = comp };
            var roots = new Dictionary<int, int>(); var list = new List<int>();
            for (int t = 0; t < nt; t++) if (vert[t]) { int r = Find(t); if (!roots.ContainsKey(r)) { roots[r] = list.Count; list.Add(r); } }
            int n = list.Count;
            var sum = new float[n]; var lo = new Vector3[n]; var hi = new Vector3[n]; var tan = new Vector3[n]; var tlo = new float[n]; var thi = new float[n];
            for (int i = 0; i < n; i++) { lo[i] = Vector3.positiveInfinity; hi[i] = Vector3.negativeInfinity; tlo[i] = float.MaxValue; thi[i] = float.MinValue; var nn = nrm[list[i]]; tan[i] = new Vector3(-nn.z, 0f, nn.x).normalized; }
            for (int t = 0; t < nt; t++)
            {
                if (!vert[t]) continue; int i = roots[Find(t)]; sum[i] += area[t];
                for (int j = 0; j < 3; j++) { var p = V[T[3 * t + j]]; float s = Vector3.Dot(p, tan[i]); tlo[i] = Mathf.Min(tlo[i], s); thi[i] = Mathf.Max(thi[i], s); lo[i].y = Mathf.Min(lo[i].y, p.y); hi[i].y = Mathf.Max(hi[i].y, p.y); }
            }
            var good = new int[n]; int count = 0;
            for (int i = 0; i < n; i++)
            {
                float w = thi[i] - tlo[i], h = hi[i].y - lo[i].y;
                if (sum[i] >= WallMinArea && w >= WallMinSize && h >= WallMinSize && sum[i] >= WallFill * w * h) good[i] = ++count;
            }
            info.Count = count;
            info.Tan = new Vector3[count + 1]; info.MinT = new float[count + 1]; info.MinY = new float[count + 1]; info.W = new float[count + 1]; info.H = new float[count + 1];
            info.Bays = new int[count + 1]; info.Floors = new int[count + 1];
            for (int i = 0; i < n; i++)
            {
                int c = good[i]; if (c == 0) continue;
                float w = thi[i] - tlo[i], h = hi[i].y - lo[i].y;
                info.Tan[c] = tan[i]; info.MinT[c] = tlo[i]; info.MinY[c] = lo[i].y; info.W[c] = w; info.H[c] = h;
                info.Bays[c] = Mathf.Max(1, Mathf.RoundToInt(w / BayWidth)); info.Floors[c] = Mathf.Max(1, Mathf.FloorToInt(h / FloorHeight));
            }
            for (int t = 0; t < nt; t++) if (vert[t]) comp[t] = good[roots[Find(t)]];
            return info;
        }

        /// A State or civic lot's glow faces are white and red, never pink, cyan or lime (the hospital's cross is a red cross on white): lime, cyan, blue and lilac go
        /// white, pink and magenta go State red, amber and the rest stay. Brightness (the peak channel) is kept. Pure: tests read it.
        /// The cyan and teal band (degrees, linear-space hue) and the lowest saturation the civic recolour turns white.
        public const float CyanLo = 150f, CyanHi = 205f, CyanSat = 0.08f;
        public static Color CivicGlow(Color c)
        {
            float m = Mathf.Max(c.r, Mathf.Max(c.g, c.b)); if (m < 1e-4f) return c;
            Color Out(float r, float g, float b) { return new Color(r * m, g * m, b * m, c.a); }
            Color.RGBToHSV(new Color(c.r / m, c.g / m, c.b / m), out float h, out float sat, out _);
            float deg = h * 360f;
            if (deg >= CyanLo && deg < CyanHi && sat >= CyanSat) return Out(1f, 0.95f, 0.9f);   // w1 fix: a pale cyan or teal (from 0.08 saturation) goes white too
            if (sat < 0.25f) return c;                                   // whites and greys
            if (deg >= 65f && deg < 260f) return Out(1f, 0.95f, 0.9f);   // lime, green, teal, cyan and blue go white (the kit's lime strips too)
            if (deg >= 260f) return c.r >= 0.8f * c.b ? Out(1f, 0.04f, 0.07f) : Out(1f, 0.95f, 0.9f);   // magenta, pink and the pink-reds up to 360 degrees go State red, lilac white (w1 fix: a 346 degree pink-red slipped past a 345 cap)
            return c;                                                    // amber, orange and red stay
        }

        /// S1 (kr0 2026-11-23): pink and cyan are the Krew's only, and a shop's glow is sodium amber, orange, warm white or (one in eight) red; no lime,
        /// no violet. A shop lot's kit glow faces: cyan, lilac, pink and lime go to one of those by the triangle's cell (no list of places); amber, red
        /// and white stay. Brightness (the peak channel) is kept. Pure: tests read it.
        public static Color ShopGlow(Color c, Vector3 at)
        {
            float m = Mathf.Max(c.r, Mathf.Max(c.g, c.b)); if (m < 1e-4f) return c;
            // off palette: any saturated hue from lime through green, cyan, blue and violet to pink (65 to 345 degrees)
            // by hue in display (gamma) space: in linear space a hot pink's hue slides toward red and slipped past the upper edge
            var gc = c.gamma; float gm = Mathf.Max(gc.r, Mathf.Max(gc.g, gc.b));
            Color.RGBToHSV(new Color(gc.r / gm, gc.g / gm, gc.b / gm), out float hue, out float sat, out _);
            if (sat < 0.25f || hue * 360f < 65f || hue * 360f >= 348f) return c;
            uint h = HlDressing.Hash(Mathf.FloorToInt(at.x / 3f), Mathf.FloorToInt(at.y / 2f), Mathf.FloorToInt(at.z / 3f), 4141, 7) >> 8;
            int k = (int)(h % 8u);
            Color Out(float r, float g, float b) { return new Color(r * m, g * m, b * m, c.a); }
            if (k == 7) return Out(1f, 0.16f, 0.1f);          // red, sparingly
            if (k < 3) return Out(1f, 0.69f, 0.23f);          // sodium amber
            if (k < 6) return Out(1f, 0.48f, 0.12f);          // orange
            return Out(1f, 0.94f, 0.82f);                     // warm white
        }

        /// What a kit glow vertex is drawn in: a civic lot's white and red, a shop lot's sodium palette. The one place DrawKit and the tests recolour.
        public static Color GlowOf(bool civic, Color gc, Vector3 at) => civic ? CivicGlow(gc) : ShopGlow(gc, at);

        /// The Hospital_Cross_Tower_Main (and other State, civic and megablock kit pieces) carry lit vertex colours that are teal, blue and violet (kr0 2026-11-23: pink and
        /// cyan are the Krew's only, no lilac). On those lots the lit colours go to a grey-white at half their peak, pink and magenta to State red (the rare red cross); greys,
        /// warm whites and amber stay. Alpha (the wall flag) is kept. `CivicLitTint = false` is the A/B.
        public static bool CivicLitTint = true;
        public static Color CivicLit1(Color c)
        {
            float m = Mathf.Max(c.r, Mathf.Max(c.g, c.b)); if (m < 1e-4f) return c;
            Color.RGBToHSV(new Color(c.r / m, c.g / m, c.b / m), out float h, out float sat, out _);
            float deg = h * 360f;
            if (deg >= CyanLo && deg < CyanHi && sat >= CyanSat)   // w1 fix: a pale cyan or teal goes grey-white too
            {
                float l0 = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b, g0 = l0 + (m - l0) * 0.5f;
                return new Color(g0, g0 * 0.97f, g0 * 0.92f, c.a);
            }
            if (sat < 0.3f || deg < 65f) return c;
            if (deg >= 290f && c.r >= 0.8f * c.b) return new Color(m, m * 0.04f, m * 0.07f, c.a);   // pink and magenta: State red
            float lum = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b, g = lum + (m - lum) * 0.5f;
            return new Color(g * 1.0f, g * 0.97f, g * 0.92f, c.a);
        }
        public static List<Color> CivicLit(List<Color> src) { var o = new List<Color>(src.Count); foreach (var c in src) o.Add(CivicLit1(c)); return o; }

        /// True for a State, megacorp or civic kit lot: the State annex, megablock strip and podium bands (3, 4 and 5), any megablock shape, and the hospital.
        /// A kit mesh that is State or civic by its name (the hospital), for an instance that has no lot.
        public static bool IsCivicMesh(string name) => !string.IsNullOrEmpty(name) && name.Contains("Hospital");

        public static bool IsCivic(UcLot l) => l != null && (l.Band >= 3 || (ShapeOf(l) != null && (ShapeOf(l).Role == UcKitRole.Megablock || (ShapeOf(l).Mesh != null && ShapeOf(l).Mesh.Contains("Hospital")))));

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
            KitBuckets.Clear(); kitDropped.Clear(); kitByChunk.Clear(); roofDecks.Clear(); roofDeckChunks.Clear(); KitBuildings = 0; KitTriangles = 0;
            builtUcBldg = UndercityKitView.Wanted(d);
            if (!builtUcBldg) return;
            PlaceRoofDecks(d);   // the roof routes' surfaces and lit trims (UndercityRoofDecks)
            foreach (var it in UndercityKitView.Instances(d))
            {
                int n = UndercityKitView.Buckets(d, it, KitBuckets, roofDecks);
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

        void KitRegionKeys(HashSet<int> keys) { foreach (var b in KitBuckets) keys.Add(b.Region); foreach (var k in roofDecks) keys.Add(RoofDeckRegion(k)); }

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
            DrawRoofDecks(region);
            foreach (var b in KitBuckets)
            {
                if (!KitDraws(b, region)) continue;
                var lots = district?.Level?.Under?.Lots; bool civic = (lots != null && b.Lot >= 0 && b.Lot < lots.Count && UndercityKitView.IsCivic(lots[b.Lot])) || UndercityKitView.IsCivicMesh(b.Name);   // w1 fix: the authored map's hospital is a kit instance with no lot (the a6 pink sign)
                // a State, civic or megablock lot's lit colours (the hospital's teal, blue and violet) go grey-white (S5, UndercityKitView.CivicLit); the wall flag in alpha stays
                var nearC = civic && UndercityKitView.CivicLitTint ? UndercityKitView.CivicLit(b.C) : b.C;
                var farC = civic && UndercityKitView.CivicLitTint && b.FV.Count > 0 ? UndercityKitView.CivicLit(b.FC) : b.FC;
                Copy(kitNear, b.V, b.N, nearC, b.T, b.UV);
                if (KitLodOn) Copy(kitFar, b.FV.Count > 0 ? b.FV : b.V, b.FV.Count > 0 ? b.FN : b.N, b.FV.Count > 0 ? farC : nearC, b.FV.Count > 0 ? b.FT : b.T, b.FV.Count > 0 ? b.FUV : b.UV);
                if (b.GV.Count > 0)
                {
                    while (neon.U1.Count < neon.V.Count) neon.U1.Add(Vector3.zero);
                    int n0 = neon.V.Count;
                    for (int i = 0; i < b.GV.Count; i++)
                    {
                        neon.V.Add(b.GV[i]); neon.N.Add(b.GN[i]); var c = UndercityKitView.GlowOf(civic, b.GC[i], b.GV[i - i % 3]); c.a = 2f; neon.C.Add(c); neon.U.Add(Vector2.zero); neon.U1.Add(new Vector3(0f, 0f, SignGlyphs.Solid));
                        neon.T.Add(n0 + i);
                    }
                }
            }
        }

        static void Copy(MeshB into, List<Vector3> v, List<Vector3> n, List<Color> c, List<int> t, List<Vector2> uv = null)
        {
            int v0 = into.V.Count;
            into.V.AddRange(v); into.N.AddRange(n); into.C.AddRange(c);
            for (int i = 0; i < v.Count; i++) into.U.Add(uv != null && i < uv.Count ? uv[i] : Vector2.zero);
            foreach (int k in t) into.T.Add(v0 + k);
        }

        // The kit buildings' own material (Undercity look S5): a copy of litMat with the InkKitShade floats on, so props, signs and decals keep litMat
        // as it was. 0 on a float turns that part off (the A/B, `look`-style tuning from the dev console or a test). Rebuilt when litMat is.
        public static float KitShadePalette = 0.95f, KitShadeGrime = 0.6f, KitShadeStreaks = 0f, KitShadePanels = 0.5f, KitShadeWindows = 1f;   // lead's pick from the S5 captures (FLAT): streaks read as soft wash so they stay off; windows are back on with the wall mask (S5 night pass), lit only by the night blend
        Material kitMat, kitMatSrc, ringMat, ringMatSrc;
        /// The far ring's material: litMat with only the sparse window rows on (style 1), no palette, grime or panels (RingColour already greys it).
        Material RingMat()
        {
            if (ringMat != null && ringMatSrc == litMat) return ringMat;
            if (ringMat != null) Kill(ringMat);
            ringMatSrc = litMat; ringMat = new Material(litMat) { name = "hl kit ring" };
            ringMat.SetFloat("_KitWindows", RingWindows); ringMat.SetFloat("_KitWindowStyle", 1f);
            return ringMat;
        }
        public static float RingWindows = 1f;
        /// Street-level breakup on kit walls (plinth, dark panes, door slots, lit ground-floor windows); 0 is the A/B.
        public static float KitShadeGround = 1f;
        Material KitMat()
        {
            if (kitMat != null && kitMatSrc == litMat) return kitMat;
            if (kitMat != null) Kill(kitMat);
            kitMatSrc = litMat; kitMat = new Material(litMat) { name = "hl kit buildings" };
            kitMat.SetFloat("_KitPalette", KitShadePalette); kitMat.SetFloat("_KitGrime", KitShadeGrime); kitMat.SetFloat("_KitStreaks", KitShadeStreaks);
            kitMat.SetFloat("_KitGround", KitShadeGround); kitMat.SetFloat("_KitPanels", KitShadePanels); kitMat.SetFloat("_KitWindows", KitShadeWindows);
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


        // Each frame: a whole chunk that took its first hit (or let go) drops its buckets; their regions rebuild without them.
        void KitPoll()
        {
            if (!builtUcBldg || district == null || kitByChunk.Count == 0) return;
            var chunks = district.Chunks;
            foreach (var kv in kitByChunk)
            {
                if (kitDropped.Contains(kv.Key)) continue;
                if (kv.Key < chunks.Count && UndercityKitView.Whole(district, chunks[kv.Key])) continue;
                kitDropped.Add(kv.Key);
                foreach (int j in kv.Value) dirtyRegions.Add(KitBuckets[j].Region);
            }
        }

        void KitTake(int chunk)
        {
            if (!builtUcBldg) return;
            RoofDeckTake(chunk);
            if (!kitByChunk.TryGetValue(chunk, out var l)) return;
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
