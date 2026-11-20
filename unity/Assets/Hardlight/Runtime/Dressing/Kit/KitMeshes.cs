using System.Collections.Generic;
using UnityEngine;

namespace Hardlight.Runtime.Dressing
{
    // The merge target of one kit chunk at one LOD: one vertex stream, a triangle list per material (the set material, then the glow).
    public sealed class KitBuffer
    {
        public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>();
        public readonly List<Color32> C = new List<Color32>();
        public readonly List<Vector2> Uv = new List<Vector2>();
        public readonly List<int> Tri = new List<int>(), Glow = new List<int>();
        public int Triangles => (Tri.Count + Glow.Count) / 3;
        public void Clear() { V.Clear(); N.Clear(); C.Clear(); Uv.Clear(); Tri.Clear(); Glow.Clear(); }
    }

    // The kit pieces as code-built meshes (kit plan section 3: until a piece's .glb exists it is a bevelled box mapped to the atlas), written
    // straight into a chunk's buffer in district space, so a chunk is one mesh and no per-instance renderer exists. Piece space: origin on the
    // wall plane, +x along the face, +y up, +z out of the wall; nothing behind the wall plane, nothing past the piece's relief.
    // LOD0 has the bevels (hard normals, 0.1 m or more, so the screen-space ink pass draws their line); LOD1 is the flat panel, same UVs.
    // Colour rides on vertex colour (mass and trim roles); the atlas is value and ink line only (BuildAtlas, a placeholder until ASSET-081).
    public static class KitMeshes
    {
        public const int AtlasSize = 256, Strips = 4, StripPanel = 0, StripTrim = 1, StripPane = 2, StripDoor = 3;
        const int L = 1, R = 2, Bo = 4, T = 8, AllEdges = 15;
        const float PaneBack = 0.08f, PlateRise = 0.13f;

        static KitBuffer buf; static Vector3 org, ax, ou;
        static readonly KitBuffer scratch = new KitBuffer();
        static readonly Color32 White = new Color32(255, 255, 255, 255);

        /// The placeholder trim atlas: four horizontal strips (panel, trim, pane, door), value and dark ink lines only; U tiles every 4 m.
        public static Texture2D BuildAtlas()
        {
            int n = AtlasSize, sh = n / Strips;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "foundry kit placeholder atlas", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int strip = y / sh, r = y % sh; byte v;
                    bool edgeLine = (r >= 6 && r <= 8) || (r >= sh - 9 && r <= sh - 7);
                    switch (strip)
                    {
                        case StripPanel: v = (byte)(edgeLine || x < 3 ? 40 : 255); break;   // 255: a plain panel keeps the vertex colour's value
                        case StripTrim: v = (byte)(edgeLine ? 40 : 214); break;
                        case StripPane: v = (byte)(x % 32 < 3 || (r >= sh / 2 - 1 && r <= sh / 2) ? 56 : 255); break;
                        default: v = (byte)(r % 8 < 2 || x < 3 ? 70 : 200); break;
                    }
                    px[y * n + x] = new Color32(v, v, v, 255);
                }
            tex.SetPixels32(px); tex.Apply(true, true);
            return tex;
        }

        /// The triangles one instance adds at a LOD (the counting tests and the budget).
        public static int Triangles(in KitInstance it, int lod)
        {
            scratch.Clear();
            Append(scratch, it, lod, White, White);
            return scratch.Triangles;
        }

        /// Writes an instance into a buffer at a LOD (0 or 1), in district space (the voxel grid's metres; the street top is y = 1).
        public static void Append(KitBuffer b, in KitInstance it, int lod, Color32 mass, Color32 trim)
        {
            if (!KitCatalog.TryGet(it.Piece, out var p) || !p.Built) return;
            buf = b;
            int f = it.Face < 0 || it.Face > KitPlan.Roof ? 0 : it.Face;
            org = new Vector3(it.X, 1 + it.Y, it.Z);
            ax = new Vector3(KitPlan.AlongX[f], 0, KitPlan.AlongZ[f]); ou = new Vector3(KitPlan.OutX[f], 0, KitPlan.OutZ[f]);
            float w = it.W, h = it.Hgt;
            bool flat = lod > 0 || it.Flat;
            if (p.Shape == KitShape.Cap) { Cap(it, p, lod > 0, trim); buf = null; return; }
            if (flat)
            {
                Color32 face = p.Shape == KitShape.Panel || p.Shape == KitShape.Plated || p.Window ? mass : trim;
                Face(0, w, 0, h, KitCatalog.Skin, face, p.Shape == KitShape.Panel || p.Shape == KitShape.Plated || p.Window ? StripPanel : StripTrim, h, false);
                if (p.Shape == KitShape.Plated) Face(p.Inset, w - p.Inset, p.Inset, h - p.Inset, KitCatalog.Skin + 0.01f, trim, StripTrim, h, false);
                if (p.Shape == KitShape.Framed) Face(p.Inset, w - p.Inset, p.Inset, h - p.Inset, KitCatalog.Skin + 0.01f, PaneColour(p, it, mass), p.Glow || p.Window ? StripPane : StripDoor, h, p.Glow || it.Lit);
                buf = null; return;
            }
            switch (p.Shape)
            {
                case KitShape.Panel:
                    Panel(0, w, 0, h, 0, p.Relief, p.Bevel, AllEdges, true, mass, trim, StripPanel, h);
                    break;
                case KitShape.Plated:
                    Panel(0, w, 0, h, 0, 0.12f, 0.12f, AllEdges, true, mass, trim, StripPanel, h);
                    Panel(p.Inset, w - p.Inset, p.Inset, h - p.Inset, 0.12f, 0.12f + PlateRise, p.Bevel, AllEdges, true, trim, trim, StripTrim, h);
                    break;
                case KitShape.Framed:
                {
                    float r = p.Relief, m = Mathf.Min(p.Inset, Mathf.Min(w, h) * 0.25f), pz = Mathf.Max(KitCatalog.Skin, r - PaneBack - 0.1f), i = p.Bevel;
                    Color32 ring = p.Window ? mass : trim; int ringStrip = p.Window ? StripPanel : StripTrim;   // a window's frame is the wall's own colour, its bevel and reveal the trim
                    Panel(0, w, 0, h, 0, r, p.Bevel, AllEdges, false, trim, trim, StripTrim, h);
                    // the frame's face: a ring from the bevel's inner edge to the opening
                    Quad(P(i, i, r), P(w - i, i, r), P(w - m, m, r), P(m, m, r), Vector3.forward, ring, ringStrip, 0, false);
                    Quad(P(m, h - m, r), P(w - m, h - m, r), P(w - i, h - i, r), P(i, h - i, r), Vector3.forward, ring, ringStrip, 0, false);
                    Quad(P(i, i, r), P(m, m, r), P(m, h - m, r), P(i, h - i, r), Vector3.forward, ring, ringStrip, 0, false);
                    Quad(P(w - m, m, r), P(w - i, i, r), P(w - i, h - i, r), P(w - m, h - m, r), Vector3.forward, ring, ringStrip, 0, false);
                    // the reveal, then the pane (the furnace glow, or the door leaf)
                    Quad(P(m, m, r), P(m, m, pz), P(m, h - m, pz), P(m, h - m, r), Vector3.right, trim, StripTrim, 0, false);
                    Quad(P(w - m, m, r), P(w - m, m, pz), P(w - m, h - m, pz), P(w - m, h - m, r), Vector3.left, trim, StripTrim, 0, false);
                    Quad(P(m, m, r), P(w - m, m, r), P(w - m, m, pz), P(m, m, pz), Vector3.up, trim, StripTrim, 0, false);
                    Quad(P(m, h - m, r), P(w - m, h - m, r), P(w - m, h - m, pz), P(m, h - m, pz), Vector3.down, trim, StripTrim, 0, false);
                    Face(m, w - m, m, h - m, pz, PaneColour(p, it, mass), p.Glow || p.Window ? StripPane : StripDoor, h, p.Glow || it.Lit);
                    break;
                }
                case KitShape.Pier:
                {
                    // a chunky column: profiled on its two sides only (the segments above and below continue it); a wrapped end runs its relief past the corner
                    float x0 = (it.Wrap & 1) != 0 ? -p.Relief : 0f, x1 = (it.Wrap & 2) != 0 ? w + p.Relief : w;
                    Panel(x0, x1, 0, h, 0, p.Relief, p.Bevel, L | R, true, trim, trim, StripTrim, h);
                    break;
                }
                case KitShape.Run:
                {
                    // a cornice or parapet: profiled above and below, continuous along the face; a wrapped end is closed
                    float x0 = (it.Wrap & 1) != 0 ? -p.Relief : 0f, x1 = (it.Wrap & 2) != 0 ? w + p.Relief : w;
                    int e = Bo | T | ((it.Wrap & 1) != 0 ? L : 0) | ((it.Wrap & 2) != 0 ? R : 0);
                    Panel(x0, x1, 0, h, 0, p.Relief, p.Bevel, e, true, trim, trim, StripTrim, h);
                    break;
                }
            }
            buf = null;
        }

        // A framed piece's pane: the furnace band and a lit window are the glow material (white vertex colour, the warm comes from the material),
        // an unlit window is dark glass (the wall's colour at a third of its value), a door leaf is the wall's colour.
        static Color32 PaneColour(KitPiece p, in KitInstance it, Color32 mass)
        {
            if (p.Glow || it.Lit) return White;
            return p.Window ? new Color32((byte)(mass.r * 0.33f), (byte)(mass.g * 0.33f), (byte)(mass.b * 0.33f), 255) : mass;
        }

        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);

        // A flat face at depth z over a rectangle of the piece.
        static void Face(float xa, float xb, float ya, float yb, float z, Color32 col, int strip, float vh, bool glow) =>
            Quad(P(xa, ya, z), P(xb, ya, z), P(xb, yb, z), P(xa, yb, z), Vector3.forward, col, strip, vh, glow);

        // A raised panel over (xa..xb, ya..yb): its face at depth r; on each profiled edge a bevel down to r - bev and, if that is still off
        // the base plane z0, a side wall. An edge that is not profiled runs flush to the piece's edge (its neighbour continues it).
        static void Panel(float xa, float xb, float ya, float yb, float z0, float r, float bev, int edges, bool face, Color32 faceCol, Color32 edgeCol, int strip, float vh)
        {
            float zs = Mathf.Max(Mathf.Max(z0, KitCatalog.Skin), r - bev);
            float xi0 = xa + ((edges & L) != 0 ? bev : 0f), xi1 = xb - ((edges & R) != 0 ? bev : 0f), yi0 = ya + ((edges & Bo) != 0 ? bev : 0f), yi1 = yb - ((edges & T) != 0 ? bev : 0f);
            bool wall = zs - Mathf.Max(z0, KitCatalog.Skin) > 1e-4f;
            if (face) Quad(P(xi0, yi0, r), P(xi1, yi0, r), P(xi1, yi1, r), P(xi0, yi1, r), Vector3.forward, faceCol, strip, vh, false);
            if ((edges & L) != 0)
            {
                Quad(P(xa, ya, zs), P(xi0, yi0, r), P(xi0, yi1, r), P(xa, yb, zs), new Vector3(-1, 0, 1), edgeCol, StripTrim, 0, false);
                if (wall) Quad(P(xa, ya, z0), P(xa, ya, zs), P(xa, yb, zs), P(xa, yb, z0), Vector3.left, edgeCol, StripTrim, 0, false);
            }
            if ((edges & R) != 0)
            {
                Quad(P(xb, ya, zs), P(xi1, yi0, r), P(xi1, yi1, r), P(xb, yb, zs), new Vector3(1, 0, 1), edgeCol, StripTrim, 0, false);
                if (wall) Quad(P(xb, ya, z0), P(xb, ya, zs), P(xb, yb, zs), P(xb, yb, z0), Vector3.right, edgeCol, StripTrim, 0, false);
            }
            if ((edges & Bo) != 0)
            {
                Quad(P(xa, ya, zs), P(xb, ya, zs), P(xi1, yi0, r), P(xi0, yi0, r), new Vector3(0, -1, 1), edgeCol, StripTrim, 0, false);
                if (wall) Quad(P(xa, ya, z0), P(xb, ya, z0), P(xb, ya, zs), P(xa, ya, zs), Vector3.down, edgeCol, StripTrim, 0, false);
            }
            if ((edges & T) != 0)
            {
                Quad(P(xa, yb, zs), P(xb, yb, zs), P(xi1, yi1, r), P(xi0, yi1, r), new Vector3(0, 1, 1), edgeCol, StripTrim, 0, false);
                if (wall) Quad(P(xa, yb, z0), P(xb, yb, z0), P(xb, yb, zs), P(xa, yb, zs), Vector3.up, edgeCol, StripTrim, 0, false);
            }
        }

        // A tooth cap: a shell over the tooth's box (x along the hall, z across the tooth), chamfered along its top edges at LOD0; an end at
        // the hall's wall (Wrap) is closed flush with it.
        static void Cap(in KitInstance it, KitPiece p, bool low, Color32 col)
        {
            float w = it.W, d = it.Depth, r = low ? KitCatalog.Skin : p.Relief, b = low ? 0f : p.Bevel;
            float x0 = (it.Wrap & 1) != 0 ? -KitCatalog.Skin : 0f, x1 = (it.Wrap & 2) != 0 ? w + KitCatalog.Skin : w;
            float zl = -r, zh = d + r, yt = it.Hgt + r;
            Quad(P(x0, yt, zl + b), P(x1, yt, zl + b), P(x1, yt, zh - b), P(x0, yt, zh - b), Vector3.up, col, StripTrim, 0, false);
            if (b > 0f)
            {
                Quad(P(x0, yt - b, zl), P(x1, yt - b, zl), P(x1, yt, zl + b), P(x0, yt, zl + b), new Vector3(0, 1, -1), col, StripTrim, 0, false);
                Quad(P(x0, yt - b, zh), P(x1, yt - b, zh), P(x1, yt, zh - b), P(x0, yt, zh - b), new Vector3(0, 1, 1), col, StripTrim, 0, false);
            }
            Quad(P(x0, 0, zl), P(x1, 0, zl), P(x1, yt - b, zl), P(x0, yt - b, zl), Vector3.back, col, StripTrim, yt, false);
            Quad(P(x0, 0, zh), P(x1, 0, zh), P(x1, yt - b, zh), P(x0, yt - b, zh), Vector3.forward, col, StripTrim, yt, false);
            for (int end = 0; end < 2; end++)
            {
                if ((it.Wrap & (1 << end)) == 0) continue;
                float x = end == 0 ? x0 : x1; var hint = end == 0 ? Vector3.left : Vector3.right;
                Quad(P(x, 0, zl), P(x, yt - b, zl), P(x, yt - b, zh), P(x, 0, zh), hint, col, StripTrim, 0, false);
                if (b > 0f) Quad(P(x, yt - b, zl), P(x, yt, zl + b), P(x, yt, zh - b), P(x, yt - b, zh), hint, col, StripTrim, 0, false);
            }
        }

        // One quad in piece space, turned to face hint, with its own four vertices (hard normals). vh > 0 maps the strip over the piece
        // (u = metres / 4, v = height / vh inside the strip); vh = 0 takes the strip's flat middle.
        static void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 hint, Color32 col, int strip, float vh, bool glow)
        {
            var n = Vector3.Cross(b - a, d - a);
            if (Vector3.Dot(n, hint) < 0f) { var t = b; b = d; d = t; n = -n; }
            var wn = (ax * n.x + Vector3.up * n.y + ou * n.z).normalized;
            int i0 = buf.V.Count;
            Vert(a, wn, col, strip, vh); Vert(b, wn, col, strip, vh); Vert(c, wn, col, strip, vh); Vert(d, wn, col, strip, vh);
            var list = glow ? buf.Glow : buf.Tri;
            list.Add(i0); list.Add(i0 + 1); list.Add(i0 + 2); list.Add(i0); list.Add(i0 + 2); list.Add(i0 + 3);
        }

        static void Vert(Vector3 p, Vector3 wn, Color32 col, int strip, float vh)
        {
            buf.V.Add(org + ax * p.x + Vector3.up * p.y + ou * p.z);
            buf.N.Add(wn); buf.C.Add(col);
            buf.Uv.Add(vh > 0f ? new Vector2(p.x / KitCatalog.Bay, (strip + 0.08f + 0.84f * Mathf.Clamp01(p.y / vh)) / Strips) : new Vector2(0.5f, (strip + 0.5f) / Strips));
        }
    }
}
