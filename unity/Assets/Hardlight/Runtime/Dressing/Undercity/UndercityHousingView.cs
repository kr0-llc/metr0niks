using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Runtime.Dressing
{
    // Undercity pass B, the housing view (BOARD "Undercity pass B: plan"; tech-artist build; ASSET-102 canon kit, kr0: the kit is the main
    // source of building meshes). UndercityHousing.Place says which kit piece goes where over the voxel massing; this turns each piece into
    // kit mesh instances fitted to its box and merges them into HlDressing's 32 m regions (the lit mesh, and the kit's neon faces into the
    // neon mesh), so the layer adds no material and a draw only where a region had no dressing. Voxels stay the truth (TDD-D52): nothing
    // here is a collider or a rule, and `look uchousing off` (or a piece with no mesh in HlMeshRefs) leaves the voxel massing as it is.
    //
    // Meshes: uc-kit-house-<Piece> (art/hardlight/kit/kitbash/blender/house_kit.py, from the canon pack GLBs, so every sign keeps our words),
    // centred, +z out of the wall, palette in vertex colour. A piece whose own kit piece is missing takes another of its shape's list
    // (UndercityHousing.Kit.Of); with none at all it falls back to the voxels (counted, never an error).
    //
    // Fitting: a facade, walled or tower skin is tiled over its box (one to a few kit buildings scaled about 1.5x, the mech city's scale,
    // the piece picked from its list for the least stretch), each copy's main walls 0.15 m proud of the voxel face; copies with no open
    // face are skipped. Wall pieces sit on their face, signs and props keep their aspect, the gate arch is stretched so its opening is 16.5 m
    // wide and 14.5 m clear (the gate stays 16 m wide and 14 m clear). Layout metres are y up from the street top: world y = y + 1.
    // A copy rides every chunk its open faces cover (it hides when one breaks); a one-chunk piece also falls with its chunk.
    // Colour: the kit's own palette, a light pull toward the lot's tone, never red (red is the State's only: a red face is drawn terracotta).
    public static class UndercityHousingView
    {
        public const string Prefix = "uc-kit-house-";
        /// The mech city's scale for a kit building (its 4.5 m shop floor reads as our 6 to 8 m base).
        public const float CityScale = 1.5f, Margin = 0.15f, Overhang = 1.2f, GateOpen = 16.5f, GateClear = 14.5f, StoreShare = 0.8f;
        public static string MeshName(string piece) => Prefix + piece;

        /// Where a mesh comes from (HlMeshRefs); a test swaps it. Null for a missing piece.
        public static System.Func<string, Mesh> Loader = name => HlMeshRefs.TryGet(name, out var m, out _) ? m : null;
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        public static void ClearCache() { meshes.Clear(); data.Clear(); }

        public static Mesh MeshOf(string piece)
        {
            if (piece == null) return null;
            if (meshes.TryGetValue(piece, out var m)) return m;
            m = Loader?.Invoke(MeshName(piece));
            if (m != null && !m.isReadable) { Debug.LogWarning("UndercityHousingView: '" + m.name + "' is not readable; the voxels stand instead."); m = null; }
            meshes[piece] = m;
            return m;
        }

        // ---- the mesh data, read once: vertices, normals, colours (linear), triangles, bounds, the core box (the main wall planes) and
        // which triangles glow (a neon colour: signs, our words, lit windows)
        public sealed class KitData
        {
            public Vector3[] V, N; public Color[] C; public int[] T; public bool[] Glow;
            public Bounds B, Core; public int GlowTris;
            public float Lintel;   // the gate arch: the lintel's underside above the mesh's foot
        }
        static readonly Dictionary<Mesh, KitData> data = new Dictionary<Mesh, KitData>();

        /// The neon roles a kit face may carry (ASSET-102 Look): food, repair, salvage, bar, bar white, warm windows, crew pink.
        static readonly Color[] NeonHex = { HlPalette.Hex("ffb03a"), HlPalette.Hex("38e1ff"), HlPalette.Hex("b6f23a"), HlPalette.Hex("a46bff"),
            HlPalette.Hex("f2eeff"), HlPalette.Hex("ffd08a"), HlPalette.Hex("ff4f9a") };
        public static readonly Color Terracotta = HlPalette.Hex("a8786f");

        public static KitData Data(Mesh m)
        {
            if (data.TryGetValue(m, out var k)) return k;
            k = new KitData { V = m.vertices, N = m.normals, C = m.colors, T = m.triangles, B = m.bounds };
            if (k.C == null || k.C.Length != k.V.Length) { k.C = new Color[k.V.Length]; for (int i = 0; i < k.C.Length; i++) k.C[i] = new Color(0.25f, 0.25f, 0.3f, 1f); }
            if (k.N == null || k.N.Length != k.V.Length) { m.RecalculateNormals(); k.N = m.normals; }
            int nt = k.T.Length / 3; k.Glow = new bool[nt];
            for (int t = 0; t < nt; t++)
            {
                var c = (k.C[k.T[3 * t]] + k.C[k.T[3 * t + 1]] + k.C[k.T[3 * t + 2]]) / 3f;
                if (IsNeon(c.gamma)) { k.Glow[t] = true; k.GlowTris++; }
            }
            k.Core = CoreOf(k);
            ArchOf(k);
            data[m] = k;
            return k;
        }

        public static bool IsNeon(Color g)
        {
            foreach (var h in NeonHex) { float d = Mathf.Abs(g.r - h.r) + Mathf.Abs(g.g - h.g) + Mathf.Abs(g.b - h.b); if (d < 0.16f) return true; }
            return false;
        }

        /// Red is the State's only: a saturated red face (hue within 18 degrees of red) is drawn terracotta.
        public static bool IsRed(Color g)
        {
            Color.RGBToHSV(g, out float h, out float s, out float v);
            return s > 0.45f && v > 0.3f && (h < 0.05f || h > 0.95f);
        }

        // The core box: on each side (x and z), the wall plane with the most area (the building's main wall: shack fronts, balconies,
        // signs and stairs stand out past it, so none of the kit hides behind the voxel face); y is the bounds.
        static Bounds CoreOf(KitData k)
        {
            var b = k.B; float[] lo = { b.min.x, b.min.z }, hi = { b.max.x, b.max.z };
            for (int ax = 0; ax < 2; ax++)
            {
                var neg = new Dictionary<int, float>(); var pos = new Dictionary<int, float>();
                for (int t = 0; t < k.T.Length; t += 3)
                {
                    Vector3 a = k.V[k.T[t]], bb = k.V[k.T[t + 1]], c = k.V[k.T[t + 2]];
                    var cr = Vector3.Cross(bb - a, c - a); float area = cr.magnitude * 0.5f; if (area < 1e-5f) continue;
                    var n = cr / (2f * area); float comp = ax == 0 ? n.x : n.z, at = ax == 0 ? (a.x + bb.x + c.x) / 3f : (a.z + bb.z + c.z) / 3f;
                    if (Mathf.Abs(comp) < 0.9f) continue;
                    int key = Mathf.RoundToInt(at * 4f);
                    var d = comp < 0 ? neg : pos; d.TryGetValue(key, out var acc); d[key] = acc + area;
                }
                if (neg.Count > 0) { float best = -1f; int k0 = 0; foreach (var kv in neg) if (kv.Value > best || (kv.Value == best && kv.Key < k0)) { best = kv.Value; k0 = kv.Key; } lo[ax] = k0 / 4f; }
                if (pos.Count > 0) { float best = -1f; int k1 = 0; foreach (var kv in pos) if (kv.Value > best || (kv.Value == best && kv.Key > k1)) { best = kv.Value; k1 = kv.Key; } hi[ax] = k1 / 4f; }
                if (hi[ax] - lo[ax] < 0.5f * (ax == 0 ? b.size.x : b.size.z)) { lo[ax] = ax == 0 ? b.min.x : b.min.z; hi[ax] = ax == 0 ? b.max.x : b.max.z; }
            }
            var core = new Bounds(); core.SetMinMax(new Vector3(lo[0], b.min.y, lo[1]), new Vector3(hi[0], b.max.y, hi[1]));
            return core;
        }

        // The gate arch: the lowest geometry over its middle (the lintel, a hanging sign or lamp included) above the foot.
        static void ArchOf(KitData k)
        {
            var b = k.B; float cx = b.center.x, lintel = b.max.y;
            foreach (var v in k.V) if (Mathf.Abs(v.x - cx) < 0.15f * b.size.x && v.y > b.min.y + 0.2f * b.size.y) lintel = Mathf.Min(lintel, v.y);
            k.Lintel = Mathf.Max(0.5f, lintel - b.min.y);
        }

        /// The arch's scale: y so the lintel is GateClear up, x so every vertex under GateClear stands GateOpen / 2 or more off the middle
        /// (at most 30 m across).
        public static Vector2 ArchScale(KitData k, float open = GateOpen)
        {
            var b = k.B; float cx = b.center.x, sy = GateClear / k.Lintel, sx = open / b.size.x;
            foreach (var v in k.V)
            {
                float dx = Mathf.Abs(v.x - cx);
                if ((v.y - b.min.y) * sy < GateClear + 0.1f && dx > 1e-3f) sx = Mathf.Max(sx, (open * 0.5f) / dx);
            }
            return new Vector2(Mathf.Min(sx, (open + 12f) / b.size.x), sy);
        }

        // ---- instances

        public struct Inst
        {
            public string Piece; public Mesh Mesh;
            public Vector3 Centre, Anchor, Scale; public Quaternion Rot;   // world = Centre + Rot * Scale (v - Anchor)
            public int Index;              // the plan piece it came from
            public int[] Chunks; public bool Rides;
            public bool Clip; public Vector4 ClipXZ; public float ClipTop;   // a skin keeps only the triangles whose centre lies in x0..x1 (x, y), z0..z1 (z, w), under ClipTop
            public Color Tone; public float ToneK;
            public Vector3 World(Vector3 v) => Centre + Rot * Vector3.Scale(v - Anchor, Scale);
        }

        static readonly Vector3 Up1 = Vector3.up;   // layout metres to world (y + 1)

        /// Kept to the voxels on purpose: the vault-face lot keeps its State look (CP-3), and the voxel parapet is every cornice.
        public static bool KeptBare(in UcHousePiece p, RaidLevel lv) => p.Shape == UcHouse.Cornice   // the voxel parapet is the cornice: the kit's U parapet stretched over a roof read as bars across it
            || p.Course == UcCourse.Middle && Skin(p.Shape) && p.Lot >= 0 && lv?.Under != null && lv.Under.Lots[p.Lot].VaultFace;

        static bool Skin(UcHouse s) => s == UcHouse.Facade || s == UcHouse.WalledSkin || s == UcHouse.TowerSkin;

        /// The candidates for a piece: its own first, then its list (the facades by the lot's kind), only those with a mesh.
        static List<string> Candidates(in UcHousePiece p, UndercityLayout u)
        {
            var list = new List<string>();
            void Add(string[] l) { foreach (var e in l) { var piece = e.Substring(e.IndexOf('|') + 1); if (!list.Contains(piece) && MeshOf(piece) != null) list.Add(piece); } }
            if (p.Piece != null && MeshOf(p.Piece) != null) list.Add(p.Piece);
            if (p.Shape == UcHouse.Facade)
            {
                var l = p.Lot >= 0 && u != null && p.Lot < u.Lots.Count ? u.Lots[p.Lot] : null;
                if (l != null && l.Kind == UcLotKind.Kerb) Add(UndercityHousing.Kit.FacadeKerb);
                else { Add(UndercityHousing.Kit.FacadeMid); Add(UndercityHousing.Kit.FacadeTall); Add(UndercityHousing.Kit.FacadeLow); }
            }
            else if (p.Shape == UcHouse.Cornice) { list.Clear(); if (MeshOf("KitA_Rooftop_Parapet_U") != null) list.Add("KitA_Rooftop_Parapet_U"); }   // the bullnose bar would lid the roof
            else if (p.Shape == UcHouse.Backdrop) { foreach (var e in UndercityHousing.Kit.Backdrop) { var pc = e.Substring(e.IndexOf('|') + 1); if (pc.StartsWith("BG_") && !list.Contains(pc) && MeshOf(pc) != null) list.Add(pc); } list.RemoveAll(x => !x.StartsWith("BG_")); }
            else Add(UndercityHousing.Kit.Of(p.Shape));
            return list;
        }

        /// The instances of piece index i (empty: it falls back to the voxels). d may be null (no chunks).
        public static void Expand(in UcHousePiece p, int i, RaidLevel lv, District d, List<Inst> into)
        {
            var u = lv?.Under;
            if (KeptBare(p, lv)) return;
            var cands = Candidates(p, u);
            if (cands.Count == 0) return;
            int n0 = into.Count;
            if (Skin(p.Shape)) Tile(p, i, lv, d, cands, into);
            else
            {
                var piece = cands[0]; var m = MeshOf(piece); var k = Data(m);
                switch (p.Shape)
                {
                    case UcHouse.GateArch: Arch(p, i, piece, m, k, into); break;
                    case UcHouse.CableWeb: Web(p, i, piece, m, k, into); break;
                    case UcHouse.MassSkin: Pods(p, i, lv, piece, m, k, into); break;
                    case UcHouse.Storefront: case UcHouse.AcUnit: case UcHouse.Skywalk: case UcHouse.Cornice:
                        Stretch(p, i, piece, m, k, into); break;
                    case UcHouse.Conduit: Conduit(p, i, piece, m, k, into); break;
                    default: Keep(p, i, piece, m, k, into); break;
                }
            }
            for (int j = n0; j < into.Count; j++)
            {
                var it = into[j];
                if (it.Chunks == null) { it.Chunks = p.Chunk != 0 ? new[] { p.Chunk } : new int[0]; it.Rides = p.Chunk != 0; }
                it.Tone = ToneColour(p); it.ToneK = Skin(p.Shape) ? 0.18f : p.Shape == UcHouse.TerraceShack ? 0.35f : p.Shape == UcHouse.GateArch || p.Shape == UcHouse.WaterTower ? 0.6f : 0f;   // review: the gate reads terracotta, not dark
                into[j] = it;
            }
        }

        static readonly string[] Favela = { "cfc4ad", "c8a878", "a8786f", "5f8c76", "9a8fb0", "6f7da0" };
        public static Color ToneColour(in UcHousePiece p)
        {
            if (p.Shape == UcHouse.TerraceShack) return HlPalette.Hex(Favela[p.Variant % Favela.Length]);
            switch (p.Tone)
            {
                case UcTone.Terracotta: return Terracotta; case UcTone.Ochre: return HlPalette.Hex("c8a878"); case UcTone.Rust: return HlPalette.Hex("7a5a48");
                case UcTone.Cream: return HlPalette.Hex("cfc4ad"); case UcTone.Teal: return HlPalette.Hex("4f6a64"); case UcTone.Plaster: return HlPalette.Hex("9a8fb0");
                case UcTone.Steel: return HlPalette.Hex("6f7da0"); default: return HlPalette.Hex("6a6a80");
            }
        }

        static Quaternion Face(int dir) => Quaternion.LookRotation(HlDressing.Outward(dir), Vector3.up);

        // A box fit: the mesh's bounds onto the piece's box (a wall piece's back on the face).
        static void Stretch(in UcHousePiece p, int i, string piece, Mesh m, KitData k, List<Inst> into)
        {
            var size = p.Size; var b = k.B;
            if (p.Shape == UcHouse.Cornice) size += new Vector3(2f * 0.3f, 0f, 2f * 0.3f);
            if (p.Shape == UcHouse.Storefront) { StoreRun(p, i, piece, m, k, into); return; }
            var rot = p.IsWall ? Face(p.Dir) : Quaternion.identity;
            into.Add(new Inst { Piece = piece, Mesh = m, Index = i, Rot = rot, Anchor = b.center, Centre = p.Pos + Up1,
                Scale = new Vector3(size.x / Mathf.Max(b.size.x, 1e-3f), size.y / Mathf.Max(b.size.y, 1e-3f), size.z / Mathf.Max(b.size.z, 1e-3f)) });
        }

        // A storefront bay: the kit bay at StoreShare of the base's height from the street, its width the 4 m bay, flattened to the bay's proud.
        static void StoreRun(in UcHousePiece p, int i, string piece, Mesh m, KitData k, List<Inst> into)
        {
            var b = k.B; float h = p.Size.y * StoreShare;
            var n = HlDressing.Outward(p.Dir); var back = p.Pos - n * (p.Size.z * 0.5f);
            into.Add(new Inst { Piece = piece, Mesh = m, Index = i, Rot = Face(p.Dir), Anchor = new Vector3(b.center.x, b.min.y, b.min.z),
                Centre = new Vector3(back.x, p.Pos.y - p.Size.y * 0.5f, back.z) + n * 0.02f + Up1,
                Scale = new Vector3(p.Size.x / b.size.x, h / b.size.y, p.Size.z / b.size.z) });
        }

        // A conduit riser: the kit run at its own scale, stacked up the floors, flat on the face.
        static void Conduit(in UcHousePiece p, int i, string piece, Mesh m, KitData k, List<Inst> into)
        {
            var b = k.B; int ny = Mathf.Max(1, Mathf.RoundToInt(p.Size.y / b.size.y)); float hy = p.Size.y / ny;
            var n = HlDressing.Outward(p.Dir); var back = p.Pos - n * (p.Size.z * 0.5f); float y0 = p.Pos.y - p.Size.y * 0.5f;
            for (int j = 0; j < ny; j++)
                into.Add(new Inst { Piece = piece, Mesh = m, Index = i, Rot = Face(p.Dir), Anchor = new Vector3(b.center.x, b.min.y, b.min.z),
                    Centre = new Vector3(back.x, y0 + j * hy, back.z) + n * 0.02f + Up1, Scale = new Vector3(1f, hy / b.size.y, p.Size.z / b.size.z) });
        }

        // Aspect kept, inside the box: a wall piece centred on its box with its back on the face (depth at most the box's); a free piece
        // standing on the box's floor, turned 180 degrees by Variant or a quarter where that fits better.
        static void Keep(in UcHousePiece p, int i, string piece, Mesh m, KitData k, List<Inst> into)
        {
            var b = k.B; var s = p.Size;
            if (p.IsWall)
            {
                float sc = Mathf.Min(s.x / b.size.x, s.y / b.size.y); float sz = Mathf.Min(sc, s.z / b.size.z);
                var n = HlDressing.Outward(p.Dir); var back = p.Pos - n * (s.z * 0.5f);
                bool floor = p.Shape == UcHouse.Garbage || p.Shape == UcHouse.TarpStall || p.Shape == UcHouse.StreetCart;
                var anchor = new Vector3(b.center.x, floor ? b.min.y : b.center.y, b.min.z);
                var c = new Vector3(back.x, floor ? p.Pos.y - s.y * 0.5f : p.Pos.y, back.z) + n * 0.02f + Up1;
                if (p.Course == UcCourse.Terrace && floor) { anchor.z = b.center.z; c = new Vector3(p.Pos.x, p.Pos.y - s.y * 0.5f, p.Pos.z) + Up1; }
                into.Add(new Inst { Piece = piece, Mesh = m, Index = i, Rot = Face(p.Dir), Anchor = anchor, Centre = c, Scale = new Vector3(sc, sc, sz) });
                return;
            }
            var yaw = Quaternion.Euler(0f, (p.Variant & 1) * 180f, 0f);
            var bs = b.size;
            if (UndercityKitbash.QuarterTurn(new Bounds(Vector3.zero, bs), s)) { yaw *= Quaternion.Euler(0f, 90f, 0f); bs = new Vector3(bs.z, bs.y, bs.x); }
            float u = Mathf.Min(s.x / bs.x, Mathf.Min(s.y / bs.y, s.z / bs.z));
            into.Add(new Inst { Piece = piece, Mesh = m, Index = i, Rot = yaw, Anchor = new Vector3(b.center.x, b.min.y, b.center.z),
                Centre = new Vector3(p.Pos.x, p.Pos.y - s.y * 0.5f, p.Pos.z) + Up1, Scale = Vector3.one * u });
        }

        // The gate arch at a mouth: stretched so its opening is GateOpen wide and its lintel GateClear up (the legs go into the halves).
        static void Arch(in UcHousePiece p, int i, string piece, Mesh m, KitData k, List<Inst> into)
        {
            var b = k.B; var sc = ArchScale(k, Mathf.Max(GateOpen, p.Size.x + 0.5f)); float sx = sc.x, sy = sc.y, sz = p.Size.z / b.size.z;   // review: the legs stand in the halves, outside the 20 m gate street
            into.Add(new Inst { Piece = piece, Mesh = m, Index = i, Rot = Quaternion.identity, Anchor = new Vector3(b.center.x, b.min.y, b.center.z),
                Centre = new Vector3(p.Pos.x, 0f, p.Pos.z) + Up1, Scale = new Vector3(sx, sy, sz) });
        }

        // The cable web over the gate: copies across the gate every 8 m along it, from 14 m up to the mass.
        static void Web(in UcHousePiece p, int i, string piece, Mesh m, KitData k, List<Inst> into)
        {
            var b = k.B; float y0 = p.Pos.y - p.Size.y * 0.5f, h = Mathf.Max(1.5f, p.Size.y);
            float z0 = p.Pos.z - p.Size.z * 0.5f;
            for (float z = z0 + 4f; z <= z0 + p.Size.z - 4f + 0.01f; z += 8f)
                into.Add(new Inst { Piece = piece, Mesh = m, Index = i, Rot = Quaternion.identity, Anchor = new Vector3(b.center.x, b.min.y, b.center.z),
                    Centre = new Vector3(p.Pos.x, y0 + 0.1f, z) + Up1, Scale = new Vector3(p.Size.x / b.size.x, h / b.size.y, 1f) });
        }

        // Shack pods on the fused mass's two faces over the gate, standing on its underside line, their backs set into the mass.
        static void Pods(in UcHousePiece p, int i, RaidLevel lv, string piece, Mesh m, KitData k, List<Inst> into)
        {
            var b = k.B; float s = Mathf.Clamp(p.Size.y / b.size.y, 1f, 1.6f);
            int nx = Mathf.Max(1, Mathf.RoundToInt(p.Size.x / (b.size.x * s))); float w = p.Size.x / nx;
            float y0 = p.Pos.y - p.Size.y * 0.5f;
            for (int side = 0; side < 2; side++)
            {
                int dir = side == 0 ? 2 : 3; var n = HlDressing.Outward(dir);
                float face = side == 0 ? p.Pos.z + p.Size.z * 0.5f : p.Pos.z - p.Size.z * 0.5f;
                for (int j = 0; j < nx; j++)
                {
                    float x = p.Pos.x - p.Size.x * 0.5f + (j + 0.5f) * w;
                    into.Add(new Inst { Piece = piece, Mesh = m, Index = i, Rot = Face(dir), Anchor = new Vector3(b.center.x, b.min.y, b.min.z),
                        Centre = new Vector3(x, y0, face) - n * 0.5f + Up1, Scale = new Vector3(w / b.size.x, s, s) });
                }
            }
        }

        // ---- the skins: kit buildings tiled over the box
        // The tiling's cost: stretch between the axes (twice), the scale's distance from CityScale, a stacked copy, and too many copies.
        static float Cost(Vector3 core, float W, float H, float D, int nx, int ny, int nz)
        {
            float sx = W / (nx * core.x), sy = H / (ny * core.y), sz = D / (nz * core.z);
            float mx = Mathf.Max(sx, Mathf.Max(sy, sz)), mn = Mathf.Min(sx, Mathf.Min(sy, sz)), geo = Mathf.Pow(sx * sy * sz, 1f / 3f);
            // depth is mostly hidden in the block: it weighs half in the stretch
            float mxf = Mathf.Max(sx, sy), mnf = Mathf.Min(sx, sy);
            return 2f * Mathf.Log(mxf / mnf) + Mathf.Log(mx / mn) + Mathf.Abs(Mathf.Log(geo / CityScale)) + (ny - 1) * 0.2f + (nx * ny * nz > 24 ? 99f : 0f);
        }

        static float Score(Vector3 core, float W, float H, float D, bool twoDeep, out int nx, out int ny, out int nz)
        {
            int rx = Mathf.Max(1, Mathf.RoundToInt(W / (core.x * CityScale))), ry = Mathf.Max(1, Mathf.RoundToInt(H / (core.y * CityScale))), rz = Mathf.Max(1, Mathf.RoundToInt(D / (core.z * CityScale)));
            float best = float.MaxValue; nx = rx; ny = ry; nz = rz;
            for (int a = Mathf.Max(1, rx - 1); a <= rx + 1; a++)
                for (int b = Mathf.Max(1, ry - 1); b <= ry + 1; b++)
                    for (int c = Mathf.Max(twoDeep ? 2 : 1, rz - 1); c <= Mathf.Max(rz + 1, twoDeep ? 2 : 1); c++)
                    {
                        float s = Cost(core, W, H, D, a, b, c);
                        if (s < best) { best = s; nx = a; ny = b; nz = c; }
                    }
            return best;
        }

        // The skin's copies face their street: each copy turns to one of its open sides (an east-west street first), so a block open on both
        // sides is two copies deep (a kit building's back is its plain side).
        static int FrontOf(int open, int streets)
        {
            if ((open & streets & 4) != 0) return 2; if ((open & streets & 8) != 0) return 3;
            if ((open & 4) != 0) return 2; if ((open & 8) != 0) return 3; if ((open & 1) != 0) return 0; return 1;
        }

        static void Tile(in UcHousePiece p, int i, RaidLevel lv, District d, List<string> cands, List<Inst> into)
        {
            var u = lv.Under; var lot = p.Lot >= 0 && p.Lot < u.Lots.Count ? u.Lots[p.Lot] : null;
            float x0 = p.Pos.x - p.Size.x * 0.5f, x1 = p.Pos.x + p.Size.x * 0.5f, z0 = p.Pos.z - p.Size.z * 0.5f, z1 = p.Pos.z + p.Size.z * 0.5f;
            float y0 = p.Pos.y - p.Size.y * 0.5f, y1 = p.Pos.y + p.Size.y * 0.5f + (p.Shape == UcHouse.TowerSkin ? 0f : 1f);   // up to the roof slab's top
            int faces = lot != null ? lot.Faces : 15, streets = lot != null ? lot.StreetFaces : 0;
            if (p.Shape == UcHouse.TowerSkin) { faces = 15; streets = 0; }
            int front = FrontOf(faces, streets);
            bool alongX = front >= 2;
            bool twoDeep = alongX ? (faces & 12) == 12 : (faces & 3) == 3;
            float Wl = alongX ? x1 - x0 : z1 - z0, Dl = alongX ? z1 - z0 : x1 - x0, H = y1 - y0;
            string best = null; float bestS = float.MaxValue; int bx = 1, by = 1, bz = 1;
            for (int c = 0; c < cands.Count; c++)
            {
                var k = Data(MeshOf(cands[c]));
                float s = Score(k.Core.size, Wl, H, Dl, twoDeep, out int nx, out int ny, out int nz) - (c == 0 && cands[c] == p.Piece ? 0.2f : 0f) + ((HlDressing.Hash(c, p.Lot, p.Variant, 3, 77) & 255) / 255f) * 0.1f;
                if (s < bestS) { bestS = s; best = cands[c]; bx = nx; by = ny; bz = nz; }
            }
            if (best == null) return;
            var m = MeshOf(best); var kd = Data(m); var core = kd.Core;
            float ch = H / by;
            int nWx = alongX ? bx : bz, nWz = alongX ? bz : bx;
            float wx = (x1 - x0) / nWx, wz = (z1 - z0) / nWz;
            for (int ix = 0; ix < nWx; ix++)
                for (int iz = 0; iz < nWz; iz++)
                {
                    float cx0 = x0 + ix * wx, cx1 = cx0 + wx, cz0 = z0 + iz * wz, cz1 = cz0 + wz;
                    int open = 0;
                    if (ix == nWx - 1 && (faces & 1) != 0) open |= 1;
                    if (ix == 0 && (faces & 2) != 0) open |= 2;
                    if (iz == nWz - 1 && (faces & 4) != 0) open |= 4;
                    if (iz == 0 && (faces & 8) != 0) open |= 8;
                    if (open == 0) continue;
                    int dir = FrontOf(open, streets); var rot = Face(dir);
                    float cw = dir >= 2 ? wx : wz, cd = dir >= 2 ? wz : wx;   // the copy's width along its face and its depth
                    float Al(int bit) => (open & bit) != 0 ? Overhang : Margin + 0.05f;   // a closed side (a neighbour's wall) gets nothing past the margin
                    var clip = new Vector4(cx0 - Al(2), cx1 + Al(1), cz0 - Al(8), cz1 + Al(4));
                    for (int iy = 0; iy < by; iy++)
                    {
                        float cy0 = y0 + iy * ch;
                        var scale = new Vector3((cw + 2f * Margin) / core.size.x, ch / core.size.y, (cd + 2f * Margin) / core.size.z);
                        into.Add(new Inst { Piece = best, Mesh = m, Index = i, Rot = rot, Anchor = new Vector3(core.center.x, core.min.y, core.center.z), Clip = true, ClipXZ = clip, ClipTop = y1 + 1f - 0.3f,
                            Centre = new Vector3((cx0 + cx1) * 0.5f, cy0, (cz0 + cz1) * 0.5f) + Up1, Scale = scale,
                            Chunks = ChunksOf(d, lv, cx0, cx1, cy0, cy0 + ch, cz0, cz1, open), Rides = false });
                    }
                }
        }


        /// The chunks behind a cell's open faces (every 6 m along and up, 0.5 m inside the wall; layout metres).
        public static int[] ChunksOf(District d, RaidLevel lv, float x0, float x1, float y0, float y1, float z0, float z1, int open)
        {
            if (d == null) return new int[0];
            var g = lv.Grid; var set = new List<int>();
            void At(float x, float y, float z)
            {
                int gx = Mathf.FloorToInt(x), gy = Mathf.FloorToInt(y) + 1, gz = Mathf.FloorToInt(z);
                if (!g.InBounds(gx, gy, gz)) return;
                int id = d.ChunkOf[g.Index(gx, gy, gz)];
                if (id > District.GroundId && !set.Contains(id)) set.Add(id);
            }
            for (int dir = 0; dir < 4; dir++)
            {
                if ((open & (1 << dir)) == 0) continue;
                bool xs = dir < 2; float a0 = xs ? z0 : x0, a1 = xs ? z1 : x0 + (x1 - x0);
                if (!xs) a1 = x1;
                float plane = dir == 0 ? x1 - 0.5f : dir == 1 ? x0 + 0.5f : dir == 2 ? z1 - 0.5f : z0 + 0.5f;
                for (float y = y0 + 1f; y < y1 - 0.5f; y += 6f)
                    for (float a = a0 + 1f; a < a1 - 0.5f; a += 6f)
                        if (xs) At(plane, y, a); else At(a, y, plane);
            }
            return set.ToArray();
        }

        static bool Clipped(in Inst it, KitData k, int t)
        {
            if (!it.Clip) return false;
            var c = (it.World(k.V[k.T[3 * t]]) + it.World(k.V[k.T[3 * t + 1]]) + it.World(k.V[k.T[3 * t + 2]])) / 3f;
            return c.x < it.ClipXZ.x || c.x > it.ClipXZ.y || c.z < it.ClipXZ.z || c.z > it.ClipXZ.w || c.y > it.ClipTop;   // past the box, or the kit's own roof (the voxel roof and parapet show)
        }

        /// The colour a kit vertex is drawn in (sRGB): never red, a light pull toward the piece's tone off the neon faces.
        public static Color Drawn(Color linear, in Inst it, bool glow)
        {
            var g = linear.gamma;
            if (IsRed(g)) return Terracotta;
            return !glow && it.ToneK > 0f ? Color.Lerp(g, it.Tone, it.ToneK) : g;
        }

        /// An instance's vertices in world space and the colours they are drawn in (sRGB), for tests and tools.
        public static void Sample(in Inst it, List<Vector3> verts, List<Color> colours)
        {
            var k = Data(it.Mesh);
            for (int t = 0; t < k.T.Length / 3; t++)
                for (int c = 0; c < 3; c++)
                {
                    if (Clipped(it, k, t)) break;
                    int v = k.T[3 * t + c];
                    verts?.Add(it.World(k.V[v])); colours?.Add(Drawn(k.C[v], it, k.Glow[t]));
                }
        }

        // ---- meshing an instance into the region's builders

        internal static int Append(in Inst it, HlDressing.MeshB lit, HlDressing.MeshB neon)
        {
            var k = Data(it.Mesh);
            int tris = 0, i0 = lit.V.Count;
            var vmap = new int[k.V.Length]; for (int v = 0; v < vmap.Length; v++) vmap[v] = -1;
            var inv = new Vector3(1f / it.Scale.x, 1f / it.Scale.y, 1f / it.Scale.z);
            var inst = it;
            Color ColourOf(int v, bool glow) => Drawn(k.C[v], inst, glow).linear;
            for (int t = 0; t < k.T.Length / 3; t++)
            {
                if (Clipped(it, k, t)) continue;
                if (k.Glow[t])
                {
                    // neon: three solid vertices of its own on the neon material (vertex colour alone, steady)
                    while (neon.U1.Count < neon.V.Count) neon.U1.Add(Vector3.zero);
                    int n0 = neon.V.Count;
                    for (int c = 0; c < 3; c++)
                    {
                        int v = k.T[3 * t + c];
                        neon.V.Add(it.World(k.V[v])); neon.N.Add((it.Rot * Vector3.Scale(k.N[v], inv)).normalized);
                        var lc = ColourOf(v, true); lc.a = 2f; neon.C.Add(lc); neon.U.Add(Vector2.zero); neon.U1.Add(new Vector3(0f, 0f, SignGlyphs.Solid));
                    }
                    neon.T.Add(n0); neon.T.Add(n0 + 1); neon.T.Add(n0 + 2); tris++;
                    continue;
                }
                for (int c = 0; c < 3; c++)
                {
                    int v = k.T[3 * t + c];
                    if (vmap[v] < 0)
                    {
                        vmap[v] = lit.V.Count;
                        lit.V.Add(it.World(k.V[v])); lit.N.Add((it.Rot * Vector3.Scale(k.N[v], inv)).normalized); lit.C.Add(ColourOf(v, false)); lit.U.Add(Vector2.zero);
                    }
                    lit.T.Add(vmap[v]);
                }
                tris++;
            }
            return tris;
        }
    }

    // ---- HlDressing's side: the instances of this build, their regions, the chunk ride, and HlDressing's Undercity AC and trim stepping aside

    public sealed partial class HlDressing
    {
        /// The housing plan of this build (empty when `look uchousing` is off, the new layer is off or the district is not the Undercity).
        public readonly List<UcHousePiece> Housing = new List<UcHousePiece>();
        /// The kit instances drawn for it (a skin is several), and the plan pieces that fell back to the voxels (no kit mesh).
        public readonly List<UndercityHousingView.Inst> HousingInst = new List<UndercityHousingView.Inst>();
        public int HousingFellBack { get; private set; }
        /// Storefront bays left to pass A's shop mouths, and skins kept off the vault-face lot (on purpose, not a fallback).
        public int HousingSkipped { get; private set; }
        public int HousingTriangles { get; private set; }
        public int SteppedAsideAc { get; private set; }
        public int SteppedAsideTrim { get; private set; }
        public bool HousingOn => builtUcHousing;
        bool builtUcHousing;
        static bool retiredNoted;
        readonly Dictionary<int, int> housingRegion = new Dictionary<int, int>();   // instance index to its region

        /// The pass B housing draws in this build: `look uchousing` and the Undercity's new layer.
        public static bool HousingWanted(District d) => LookProfile.UcHousing && UndercityDressing.On(d) && d.Level.Under != null;

        // At PlaceUndercity: the plan, its instances and HlDressing's own Undercity AC units and trim bands stepping aside (no doubles).
        void PlaceHousing(District d)
        {
            Housing.Clear(); HousingInst.Clear(); housingRegion.Clear(); housingTris.Clear(); HousingFellBack = 0; HousingSkipped = 0; HousingTriangles = 0; SteppedAsideAc = SteppedAsideTrim = 0;
            PlaceKit(d);   // pass C: the whole kit buildings (UndercityKitView), whatever the housing switch says
            builtUcHousing = HousingWanted(d);
            if (!builtUcHousing) return;
            Housing.AddRange(UndercityHousing.Place(d));
            var lv = d.Level;
            for (int i = 0; i < Housing.Count; i++)
            {
                int n0 = HousingInst.Count;
                var p = Housing[i];
                if (p.Shape == UcHouse.Storefront && UcFrontsBay(p)) { HousingSkipped++; continue; }   // pass A's shop mouth owns that bay
                if (UndercityHousingView.KeptBare(p, lv)) { HousingSkipped++; continue; }
                UndercityHousingView.Expand(p, i, lv, d, HousingInst);
                if (HousingInst.Count == n0) HousingFellBack++;
            }
            if (Housing.Count > 0 && HousingInst.Count == 0 && !retiredNoted) { retiredNoted = true; Debug.Log("UndercityHousingView: the pass B house meshes are retired from the build (ASSET-102 r3, _retired/house); `look uchousing` draws nothing and the voxels stand."); }
            for (int j = 0; j < HousingInst.Count; j++) housingRegion[j] = RegionOf(HousingInst[j].Centre);
            foreach (var it in Items)
            {
                if (it.Hidden || BuildingKinds.BandOf(lv, it.Cx) != Band.Undercity) continue;
                if (it.Kind == Kind.AcUnit) { ucHidden.Add((it.Kind, it.Pos)); SteppedAsideAc++; }
                else if (it.Kind == Kind.Trim && !it.State) { ucHidden.Add((it.Kind, it.Pos)); SteppedAsideTrim++; }
            }
        }

        // A storefront bay that pass A's shop mouth, shutter or stall sign already dresses on the same face (within the bay, under the base).
        bool UcFrontsBay(in UcHousePiece s)
        {
            var n = HlDressing.Outward(s.Dir);
            float plane = s.Dir < 2 ? s.Pos.x - n.x * s.Size.z * 0.5f : s.Pos.z - n.z * s.Size.z * 0.5f, along = s.Dir < 2 ? s.Pos.z : s.Pos.x;
            foreach (var p in Uc)
            {
                if (p.Dir != s.Dir || (p.Band != UcBand.Mouth && p.Band != UcBand.Stall)) continue;
                float pp = s.Dir < 2 ? p.Pos.x : p.Pos.z, pa = s.Dir < 2 ? p.Pos.z : p.Pos.x;
                if (Mathf.Abs(pp - plane) < 3f && Mathf.Abs(pa - along) < s.Size.x * 0.5f + p.Size.x * 0.5f && p.Pos.y < s.Size.y + 1.5f) return true;
            }
            return false;
        }

        // After BuildProps: the Scenario AC meshes HlDressing mounted for the items that stepped aside go too.
        void HousingStepAsideProps()
        {
            if (!builtUcHousing || SteppedAsideAc == 0) return;
            var at = new HashSet<Vector3>();
            foreach (var it in Items) if (it.Kind == Kind.AcUnit && UcHides(it)) at.Add(it.Pos - new Vector3(DX[it.Dir], 0, DZ[it.Dir]) * 0.55f);
            for (int i = props.Count - 1; i >= 0; i--)
            {
                var go = props[i].go;
                if (!go || go.name != "ac unit" || !at.Contains(go.transform.position)) continue;
                Kill(go); props.RemoveAt(i); AcCount--;
            }
        }

        void HousingRegionKeys(HashSet<int> keys) { foreach (var kv in housingRegion) keys.Add(kv.Value); KitRegionKeys(keys); }

        bool HousingDraws(int j, int region, int chunk)
        {
            var it = HousingInst[j];
            foreach (var c in it.Chunks) if (gone.Contains(c)) return false;
            if (chunk == 0) return housingRegion[j] == region;
            return it.Rides && it.Chunks.Length == 1 && it.Chunks[0] == chunk;
        }

        void DrawHousing(int region, int chunk)
        {
            DrawKit(region, chunk);   // pass C
            if (!builtUcHousing) return;
            int tris = 0;
            for (int j = 0; j < HousingInst.Count; j++)
                if (HousingDraws(j, region, chunk)) tris += UndercityHousingView.Append(HousingInst[j], lit, neon);
            if (chunk == 0) housingTris[region] = tris;
            HousingTriangles = 0; foreach (var v in housingTris.Values) HousingTriangles += v;
        }
        readonly Dictionary<int, int> housingTris = new Dictionary<int, int>();

        void HousingTake(int chunk)
        {
            KitTake(chunk);   // pass C
            if (!builtUcHousing) return;
            for (int j = 0; j < HousingInst.Count; j++)
                if (System.Array.IndexOf(HousingInst[j].Chunks, chunk) >= 0) dirtyRegions.Add(housingRegion[j]);
        }
    }
}
