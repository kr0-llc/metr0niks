using System.Collections.Generic;
using UnityEngine;

namespace Metr0niks.Micro
{
    // Art boards build every subject from a list of simple parts (box, sphere, cylinder, cone), voxelize the list
    // at a style's voxel size, and greedy-mesh the result with one colour per voxel. The game's Grime Micro rig parts (Metr0niks.Runtime) reuse the same voxelizer and mesher.

    public enum Shape { Box, Sphere, Cylinder, Cone }

    // Add fills cells, Paint recolours cells that are already solid, Carve empties them.
    public enum Mode { Add, Paint, Carve }

    [System.Flags]
    public enum PartFlags
    {
        None = 0,
        Trim = 1,     // its geometric edges glow in the faction colour (Hardlight)
        Holo = 2,     // drawn as a hologram (Hardlight); solid elsewhere
        Tag = 4,      // crew graffiti, only on styles with tags (Grime Micro)
        Accent = 8,   // the whole part glows in the faction colour (Hardlight)
        Wet = 16,     // glossy (puddles)
        Glass = 32,   // glass; kept a little brighter when bodies go dark
    }

    public struct Part
    {
        public Shape Shape;
        public Mode Mode;
        public Vector3 Center;
        public Vector3 Size;          // full extents in the part's local frame (cylinder and cone run along local Y)
        public Quaternion Rot;
        public uint Rgb;              // 0xRRGGBB
        public byte Glow;             // 0 to 127
        public PartFlags Flags;
        public float Tip;             // cone: tip radius as a fraction of the base radius
        public float MinVoxel, MaxVoxel;   // the part is used only when MinVoxel <= voxel size <= MaxVoxel (0 = no limit)

        public bool UsedAt(float voxel) =>
            (MinVoxel <= 0 || voxel >= MinVoxel * .999f) && (MaxVoxel <= 0 || voxel <= MaxVoxel * 1.001f);
    }

    // A dense grid of voxels. A cell is 0 when empty, else (rgb << 8) | 0x80 | glow (glow 0 to 127).
    public sealed class VoxelModel
    {
        public const byte FlagEdge = 1, FlagWet = 2, FlagTag = 4, FlagAccent = 8, FlagGlass = 16, FlagShapeEdge = 32;

        public readonly int W, H, D;
        public readonly float Size;
        public readonly Vector3Int Origin;   // the lattice index of cell (0,0,0); its centre is (Origin + 0.5) * Size
        public readonly uint[] Cells;
        public readonly byte[] Info;

        public VoxelModel(Vector3Int origin, int w, int h, int d, float size)
        {
            Origin = origin; W = w; H = h; D = d; Size = size;
            Cells = new uint[w * h * d]; Info = new byte[w * h * d];
        }

        public int Index(int x, int y, int z) => x + W * (y + H * z);
        public bool In(int x, int y, int z) => x >= 0 && y >= 0 && z >= 0 && x < W && y < H && z < D;
        public uint Get(int x, int y, int z) => In(x, y, z) ? Cells[Index(x, y, z)] : 0;
        public Vector3 CellCenter(int x, int y, int z) => new Vector3(Origin.x + x + .5f, Origin.y + y + .5f, Origin.z + z + .5f) * Size;

        public static uint Pack(uint rgb, byte glow) => (rgb << 8) | 0x80u | (uint)(glow & 127);
        public static uint Rgb(uint cell) => cell >> 8;
        public static byte GlowOf(uint cell) => (byte)(cell & 127);

        public int CountSolid() { int n = 0; foreach (var c in Cells) if (c != 0) n++; return n; }
    }

    public static class Voxelizer
    {
        // Thin parts are widened so they still hit the lattice: boxes to one voxel, round shapes to 1.8 voxels
        // (more than the 0.87-voxel worst-case gap from any point to the nearest voxel centre).
        public static Vector3 Inflated(Part p, float voxel)
        {
            float min = p.Shape == Shape.Box ? voxel * 1.01f : voxel * 1.8f;
            var s = p.Size;
            return new Vector3(Mathf.Max(s.x, min), Mathf.Max(s.y, min), Mathf.Max(s.z, min));
        }

        static Bounds PartBounds(Part p, Vector3 size)
        {
            var b = new Bounds(p.Center, Vector3.zero);
            var h = size * .5f;
            for (int i = 0; i < 8; i++)
            {
                var c = new Vector3((i & 1) == 0 ? -h.x : h.x, (i & 2) == 0 ? -h.y : h.y, (i & 4) == 0 ? -h.z : h.z);
                b.Encapsulate(p.Center + p.Rot * c);
            }
            return b;
        }

        // Inside test in the part's local frame (l = local position, h = half size). Sets edge when the voxel
        // sits on one of the shape's feature lines: box edges, cylinder rims, the cone's base rim, a sphere's equator.
        static bool Inside(Shape shape, Vector3 l, Vector3 h, float tip, float voxel, out bool edge)
        {
            edge = false;
            switch (shape)
            {
                case Shape.Box:
                {
                    float ax = Mathf.Abs(l.x), ay = Mathf.Abs(l.y), az = Mathf.Abs(l.z);
                    if (ax > h.x || ay > h.y || az > h.z) return false;
                    // an axis under three voxels is thin: a box thin on two axes is a rod (no edges), a box thin on
                    // one is a plate whose rim is its edge, anything else has its twelve edges
                    float thinMax = 1.5f * voxel + 1e-4f;   // tolerance: 0.15 m at 0.1 m voxels is thin
                    bool tx = h.x <= thinMax, ty = h.y <= thinMax, tz = h.z <= thinMax;
                    int thin = (tx ? 1 : 0) + (ty ? 1 : 0) + (tz ? 1 : 0);
                    int near = (tx || ax > h.x - voxel ? 1 : 0) + (ty || ay > h.y - voxel ? 1 : 0) + (tz || az > h.z - voxel ? 1 : 0);
                    edge = thin < 2 && near >= 2;
                    return true;
                }
                case Shape.Sphere:
                {
                    float r = (l.x / h.x) * (l.x / h.x) + (l.y / h.y) * (l.y / h.y) + (l.z / h.z) * (l.z / h.z);
                    if (r > 1) return false;
                    edge = Mathf.Min(h.x, h.z) > 1.5f * voxel && Mathf.Abs(l.y) < voxel * .5f && Mathf.Sqrt(r) > 1 - voxel / Mathf.Min(h.x, h.z);
                    return true;
                }
                case Shape.Cylinder:
                {
                    if (Mathf.Abs(l.y) > h.y) return false;
                    float r = Mathf.Sqrt((l.x / h.x) * (l.x / h.x) + (l.z / h.z) * (l.z / h.z));
                    if (r > 1) return false;
                    edge = Mathf.Min(h.x, h.z) > 1.5f * voxel && r > 1 - voxel / Mathf.Min(h.x, h.z) && Mathf.Abs(l.y) > h.y - voxel;
                    return true;
                }
                default:
                {
                    if (Mathf.Abs(l.y) > h.y) return false;
                    float t = (l.y + h.y) / (2 * h.y);             // 0 at the base, 1 at the tip
                    float k = Mathf.Lerp(1, tip, t);
                    if (k <= 0) return false;
                    float r = Mathf.Sqrt((l.x / (h.x * k)) * (l.x / (h.x * k)) + (l.z / (h.z * k)) * (l.z / (h.z * k)));
                    if (r > 1) return false;
                    edge = Mathf.Min(h.x, h.z) > 1.5f * voxel && l.y < -h.y + voxel && r > 1 - voxel / Mathf.Min(h.x, h.z);
                    return true;
                }
            }
        }

        // Voxelizes the parts that are used at this voxel size, in order. counts[i] is how many cells part i
        // wrote when it ran (-1 for a part skipped at this size). colourOverride, when not null, paints every
        // Add part one colour and skips Paint parts (the scale silhouette).
        public static VoxelModel Build(IList<Part> parts, float voxel, int[] counts = null, uint? colourOverride = null, System.Func<Part, bool> filter = null)
        {
            bool any = false;
            var b = new Bounds();
            for (int i = 0; i < parts.Count; i++)
            {
                var p = parts[i];
                if (p.Mode != Mode.Add || !p.UsedAt(voxel) || (filter != null && !filter(p))) continue;
                var pb = PartBounds(p, Inflated(p, voxel));
                if (!any) { b = pb; any = true; } else b.Encapsulate(pb);
            }
            if (!any) return new VoxelModel(Vector3Int.zero, 1, 1, 1, voxel);
            var lo = new Vector3Int(Mathf.FloorToInt(b.min.x / voxel) - 1, Mathf.FloorToInt(b.min.y / voxel) - 1, Mathf.FloorToInt(b.min.z / voxel) - 1);
            var hi = new Vector3Int(Mathf.CeilToInt(b.max.x / voxel) + 1, Mathf.CeilToInt(b.max.y / voxel) + 1, Mathf.CeilToInt(b.max.z / voxel) + 1);
            var m = new VoxelModel(lo, hi.x - lo.x, hi.y - lo.y, hi.z - lo.z, voxel);

            for (int i = 0; i < parts.Count; i++)
            {
                var p = parts[i];
                if (counts != null) counts[i] = -1;
                if (!p.UsedAt(voxel) || (filter != null && !filter(p))) continue;
                if (colourOverride.HasValue && p.Mode == Mode.Paint) continue;
                var size = Inflated(p, voxel);
                var h = size * .5f;
                var pb = PartBounds(p, size);
                var inv = Quaternion.Inverse(p.Rot);
                int x0 = Mathf.Max(0, Mathf.FloorToInt(pb.min.x / voxel) - lo.x), x1 = Mathf.Min(m.W - 1, Mathf.CeilToInt(pb.max.x / voxel) - lo.x);
                int y0 = Mathf.Max(0, Mathf.FloorToInt(pb.min.y / voxel) - lo.y), y1 = Mathf.Min(m.H - 1, Mathf.CeilToInt(pb.max.y / voxel) - lo.y);
                int z0 = Mathf.Max(0, Mathf.FloorToInt(pb.min.z / voxel) - lo.z), z1 = Mathf.Min(m.D - 1, Mathf.CeilToInt(pb.max.z / voxel) - lo.z);
                uint cell = colourOverride.HasValue ? VoxelModel.Pack(colourOverride.Value, 0) : VoxelModel.Pack(p.Rgb, p.Glow);
                byte info = 0;
                if (!colourOverride.HasValue)
                {
                    if ((p.Flags & PartFlags.Wet) != 0) info |= VoxelModel.FlagWet;
                    if ((p.Flags & PartFlags.Tag) != 0) info |= VoxelModel.FlagTag;
                    if ((p.Flags & PartFlags.Accent) != 0) info |= VoxelModel.FlagAccent;
                    if ((p.Flags & PartFlags.Glass) != 0) info |= VoxelModel.FlagGlass;
                }
                bool trim = !colourOverride.HasValue && (p.Flags & PartFlags.Trim) != 0;
                int n = 0;
                for (int z = z0; z <= z1; z++)
                    for (int y = y0; y <= y1; y++)
                        for (int x = x0; x <= x1; x++)
                        {
                            var l = inv * (m.CellCenter(x, y, z) - p.Center);
                            if (!Inside(p.Shape, l, h, p.Tip, voxel, out bool edge)) continue;
                            int k = m.Index(x, y, z);
                            if (p.Mode == Mode.Add)
                            {
                                m.Cells[k] = cell;
                                m.Info[k] = (byte)(info | (trim && edge ? VoxelModel.FlagEdge : 0) | (edge ? VoxelModel.FlagShapeEdge : 0));
                                n++;
                            }
                            else if (m.Cells[k] != 0)
                            {
                                if (p.Mode == Mode.Carve) { m.Cells[k] = 0; m.Info[k] = 0; }
                                else { m.Cells[k] = cell; m.Info[k] = (byte)(info | (trim && edge ? VoxelModel.FlagEdge : 0) | (m.Info[k] & (VoxelModel.FlagEdge | VoxelModel.FlagShapeEdge))); }
                                n++;
                            }
                        }
                if (counts != null) counts[i] = n;
            }
            return m;
        }
    }

    // Engine-free mesh buffers (the runner uploads them to a Mesh).
    public sealed class MeshData
    {
        public readonly List<Vector3> Pos = new List<Vector3>();
        public readonly List<Vector3> Nrm = new List<Vector3>();
        public readonly List<Color32> Col = new List<Color32>();   // rgb, a = glow (0 to 255)
        public readonly List<Vector2> Uv = new List<Vector2>();    // x = ambient occlusion (1 = open), y = wet
        public readonly List<int> Idx = new List<int>();
        public int Quads => Idx.Count / 6;
    }

    // Greedy meshing (after Mikola Lysenko): per axis and slice, a mask of faces between a solid and an empty cell,
    // merged into the largest rectangles of equal colour, flags and corner occlusion.
    public static class VoxelMesher
    {
        public static MeshData Mesh(VoxelModel m, bool ao, MeshData o = null)
        {
            o = o ?? new MeshData();
            int[] dims = { m.W, m.H, m.D };
            int[] p = new int[3], q = new int[3];
            for (int d = 0; d < 3; d++)
            {
                int u = (d + 1) % 3, v = (d + 2) % 3;
                q[0] = q[1] = q[2] = 0; q[d] = 1;
                int du = dims[u], dv = dims[v];
                var mask = new long[du * dv];
                for (int sl = 0; sl <= dims[d]; sl++)
                {
                    int n = 0;
                    for (int j = 0; j < dv; j++)
                        for (int i = 0; i < du; i++, n++)
                        {
                            p[d] = sl; p[u] = i; p[v] = j;
                            uint a = m.Get(p[0] - q[0], p[1] - q[1], p[2] - q[2]);
                            uint b = m.Get(p[0], p[1], p[2]);
                            long key = 0;
                            if (a != 0 && b == 0) key = Key(m, p[0] - q[0], p[1] - q[1], p[2] - q[2], a, d, u, v, +1, ao);
                            else if (b != 0 && a == 0) key = -Key(m, p[0], p[1], p[2], b, d, u, v, -1, ao);
                            mask[n] = key;
                        }
                    n = 0;
                    for (int j = 0; j < dv; j++)
                        for (int i = 0; i < du;)
                        {
                            long k = mask[n];
                            if (k == 0) { i++; n++; continue; }
                            int w = 1, h = 1;
                            while (i + w < du && mask[n + w] == k) w++;
                            bool grow = true;
                            while (j + h < dv && grow)
                            {
                                for (int e = 0; e < w; e++) if (mask[n + e + h * du] != k) { grow = false; break; }
                                if (grow) h++;
                            }
                            Emit(o, m, d, u, v, sl, i, j, w, h, k);
                            for (int l = 0; l < h; l++)
                                for (int e = 0; e < w; e++) mask[n + e + l * du] = 0;
                            i += w; n += w;
                        }
                }
            }
            return o;
        }

        // key layout (positive, 1 bit spare for the sign): bits 0-31 cell, 32-39 corner AO (4 x 2 bits), bit 40 wet
        static long Key(VoxelModel m, int x, int y, int z, uint cell, int d, int u, int v, int dir, bool ao)
        {
            int k = m.Index(x, y, z);
            long info = (m.Info[k] & VoxelModel.FlagWet) != 0 ? 1 : 0;
            long occ = 0;
            if (ao && (cell & 127) == 0)
            {
                // the layer in front of the face
                int fx = x + (d == 0 ? dir : 0), fy = y + (d == 1 ? dir : 0), fz = z + (d == 2 ? dir : 0);
                int ux = u == 0 ? 1 : 0, uy = u == 1 ? 1 : 0, uz = u == 2 ? 1 : 0;
                int vx = v == 0 ? 1 : 0, vy = v == 1 ? 1 : 0, vz = v == 2 ? 1 : 0;
                for (int c = 0; c < 4; c++)
                {
                    int su = (c == 1 || c == 2) ? 1 : -1, sv = c >= 2 ? 1 : -1;
                    int a1 = m.Get(fx + ux * su, fy + uy * su, fz + uz * su) != 0 ? 1 : 0;
                    int a2 = m.Get(fx + vx * sv, fy + vy * sv, fz + vz * sv) != 0 ? 1 : 0;
                    int a3 = m.Get(fx + ux * su + vx * sv, fy + uy * su + vy * sv, fz + uz * su + vz * sv) != 0 ? 1 : 0;
                    int lvl = a1 == 1 && a2 == 1 ? 0 : 3 - (a1 + a2 + a3);
                    occ |= (long)(3 - lvl) << (c * 2);
                }
            }
            return (long)cell | (occ << 32) | (info << 40);
        }

        static readonly float[] AoCurve = { 1f, .78f, .6f, .45f };

        static void Emit(MeshData o, VoxelModel m, int d, int u, int v, int sl, int i, int j, int w, int h, long key)
        {
            bool positive = key > 0;
            long k = positive ? key : -key;
            uint cell = (uint)(k & 0xffffffffL);
            int occ = (int)((k >> 32) & 0xff);
            bool wet = ((k >> 40) & 1) != 0;
            float s = m.Size;
            var org = new Vector3(m.Origin.x, m.Origin.y, m.Origin.z);
            Vector3 P(int a, int b)
            {
                var r = Vector3.zero;
                r[d] = sl; r[u] = i + a; r[v] = j + b;
                return (r + org) * s;
            }
            var c0 = P(0, 0); var c1 = P(w, 0); var c2 = P(w, h); var c3 = P(0, h);
            var nrm = Vector3.zero; nrm[d] = positive ? 1 : -1;
            uint rgb = cell >> 8;
            byte glow = (byte)Mathf.Min(255, (cell & 127) * 2);
            var col = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, glow);
            int baseIdx = o.Pos.Count;
            // corner order in the mask: 0 (-u,-v), 1 (+u,-v), 2 (+u,+v), 3 (-u,+v)
            float a0 = AoCurve[(occ >> 0) & 3], a1 = AoCurve[(occ >> 2) & 3], a2 = AoCurve[(occ >> 4) & 3], a3 = AoCurve[(occ >> 6) & 3];
            o.Pos.Add(c0); o.Pos.Add(c1); o.Pos.Add(c2); o.Pos.Add(c3);
            for (int e = 0; e < 4; e++) { o.Nrm.Add(nrm); o.Col.Add(col); }
            float wv = wet ? 1 : 0;
            o.Uv.Add(new Vector2(a0, wv)); o.Uv.Add(new Vector2(a1, wv)); o.Uv.Add(new Vector2(a2, wv)); o.Uv.Add(new Vector2(a3, wv));
            var cr = Vector3.Cross(c1 - c0, c2 - c0);
            bool along = Vector3.Dot(cr, nrm) > 0;
            bool flip = a0 + a2 < a1 + a3;   // split along the brighter diagonal so AO doesn't crease
            if (!flip)
            {
                if (along) Tri(o, baseIdx, 0, 1, 2, 0, 2, 3); else Tri(o, baseIdx, 0, 2, 1, 0, 3, 2);
            }
            else
            {
                if (along) Tri(o, baseIdx, 1, 2, 3, 1, 3, 0); else Tri(o, baseIdx, 1, 3, 2, 1, 0, 3);
            }
        }

        static void Tri(MeshData o, int b, int a0, int a1, int a2, int b0, int b1, int b2)
        {
            o.Idx.Add(b + a0); o.Idx.Add(b + a1); o.Idx.Add(b + a2);
            o.Idx.Add(b + b0); o.Idx.Add(b + b1); o.Idx.Add(b + b2);
        }
    }

    // A 3 x 5 pixel font for voxel signage. Each glyph is five rows of three bits, top row first.
    public static class VoxelFont
    {
        static readonly Dictionary<char, string> Glyphs = new Dictionary<char, string>
        {
            ['A'] = "010101111101101", ['C'] = "111100100100111", ['D'] = "110101101101110", ['E'] = "111100110100111",
            ['I'] = "111010010010111", ['K'] = "101101110101101", ['L'] = "100100100100111", ['O'] = "111101101101111",
            ['P'] = "111101111100100", ['R'] = "110101110101101", ['S'] = "111100111001111", ['T'] = "111010010010010",
            ['0'] = "111101101101111", ['N'] = "101111111111101", ['G'] = "111100101101111", ['V'] = "101101101101010",
            ['k'] = "100101110101101", ['r'] = "000110101100100",
        };

        // Adds one Paint (or Add) box per lit pixel. origin is the top-left of the first glyph; right and down are unit vectors.
        public static void Write(List<Part> parts, string text, Vector3 origin, Vector3 right, Vector3 down, Vector3 normal, float px, float depth,
                                 uint rgb, byte glow, Mode mode, PartFlags flags = PartFlags.None)
        {
            var rot = Quaternion.LookRotation(normal, -down);
            for (int ci = 0; ci < text.Length; ci++)
            {
                if (!Glyphs.TryGetValue(text[ci], out var g)) continue;
                for (int r = 0; r < 5; r++)
                    for (int c = 0; c < 3; c++)
                    {
                        if (g[r * 3 + c] != '1') continue;
                        var center = origin + right * ((ci * 4 + c + .5f) * px) + down * ((r + .5f) * px);
                        parts.Add(new Part
                        {
                            Shape = Shape.Box, Mode = mode, Center = center, Size = new Vector3(px * .98f, px * .98f, depth), Rot = rot,
                            Rgb = rgb, Glow = glow, Flags = flags, MinVoxel = 0, MaxVoxel = px,
                        });
                    }
            }
        }

        public static float Width(string text, float px) => (text.Length * 4 - 1) * px;
    }
}
