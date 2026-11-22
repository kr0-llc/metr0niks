using UnityEngine;

namespace Hardlight.Runtime.Dressing
{
    // The Undercity sign script on a sign face (ASSET-101 r1 glyphs, read once from Resources/Undercity/sign-glyphs.json by
    // UndercityPlan.Glyphs; swap the script by replacing the file). Each glyph is drawn as geometry, not a texture: one thin quad per
    // stroke leg and a small diamond per dot, on HlDressing's neon material with the solid flag (uv1.z = Solid, HlNeon.shader), so the
    // glyphs share the neon material and its day-to-night level (+0 materials, +0 textures) and stay crisp at any distance.
    //
    // Vertex alpha carries the flicker (HlNeon.shader): under 2 is the old hum phase; 2 + phase steady, 3 + phase hum, 4 + phase stutter,
    // 5 + phase a dead segment (a tube that has gone dark and catches now and then). Quality low draws every sign steady.
    public static class SignGlyphs
    {
        /// uv1.z flags read by HlNeon.shader: Solid lights the vertex colour with no mask texture; Line is solid too, fogged like a backing,
        /// and drops out of the depth prepass past LineFar metres (dithered from LineFadeFrom), so the ink pass draws no outline on a thin line far off.
        public const float Solid = -1f, Line = -2f;
        public const float LineFadeFrom = 45f, LineFar = 60f;
        /// Stroke width over the glyph's box (glyphs.py draws 13 px on a 76 px glyph, 0.17; thicker here so a stall sign reads at the play camera), dot size over the stroke width.
        public const float StrokeShare = 0.22f, DotShare = 1.3f;

        public static float FlickerAlpha(UcFlicker f, byte variant, bool low)
        {
            float ph = (variant & 127) / 128f;
            if (low) return 2f + ph;
            switch (f)
            {
                case UcFlicker.Hum: return 3f + ph;
                case UcFlicker.Stutter: return 4f + ph;
                default: return 2f + ph;   // DeadSegment: the sign is steady, one glyph is dead (DeadAlpha)
            }
        }
        public static float DeadAlpha(byte variant) => 5f + (variant & 127) / 128f;

        /// Which glyph of a run is dead on a DeadSegment sign (-1: none).
        public static int DeadIndex(in UcPiece p, bool low) => low || p.Flicker != UcFlicker.DeadSegment || p.Glyphs == null || p.Glyphs.Length == 0 ? -1 : p.Variant % p.Glyphs.Length;

        static Color Lin(Color c, float a) { var l = c.linear; l.a = a; return l; }

        static void Pad(HlDressing.MeshB b) { while (b.U1.Count < b.V.Count) b.U1.Add(Vector3.zero); }

        /// A flat quad (w along right, h along up) facing n, lit by the vertex colour alone (no mask), alpha = flicker, uv1.z = flag.
        internal static void SolidQuad(HlDressing.MeshB b, Vector3 centre, Vector3 right, Vector3 up, Vector3 n, float w, float h, Color c, float alpha, float flag = Solid)
        {
            Pad(b);
            var du = right * (w * 0.5f); var dv = up * (h * 0.5f);
            int i0 = b.V.Count; var lc = Lin(c, alpha); var u1 = new Vector3(0f, 0f, flag);
            b.V.Add(centre - du - dv); b.V.Add(centre + du - dv); b.V.Add(centre + du + dv); b.V.Add(centre - du + dv);
            for (int i = 0; i < 4; i++) { b.N.Add(n); b.C.Add(lc); b.U1.Add(u1); }
            b.U.Add(new Vector2(0, 0)); b.U.Add(new Vector2(1, 0)); b.U.Add(new Vector2(1, 1)); b.U.Add(new Vector2(0, 1));
            b.T.Add(i0); b.T.Add(i0 + 1); b.T.Add(i0 + 2); b.T.Add(i0); b.T.Add(i0 + 2); b.T.Add(i0 + 3);
        }

        /// A solid box (six faces) on the neon material: a cable or line segment (flag Line) or a lit door.
        internal static void SolidBox(HlDressing.MeshB b, Vector3 centre, Quaternion rot, Vector3 size, Color c, float alpha, float flag)
        {
            var r = rot * Vector3.right; var u = rot * Vector3.up; var f = rot * Vector3.forward; var h = size * 0.5f;
            SolidQuad(b, centre + f * h.z, r, u, f, size.x, size.y, c, alpha, flag);
            SolidQuad(b, centre - f * h.z, -r, u, -f, size.x, size.y, c, alpha, flag);
            SolidQuad(b, centre + r * h.x, -f, u, r, size.z, size.y, c, alpha, flag);
            SolidQuad(b, centre - r * h.x, f, u, -r, size.z, size.y, c, alpha, flag);
            SolidQuad(b, centre + u * h.y, r, -f, u, size.x, size.z, c, alpha, flag);
            SolidQuad(b, centre - u * h.y, r, f, -u, size.x, size.z, c, alpha, flag);
        }

        /// A neon tube from a to b on a face with normal n (square caps half a width past each end).
        internal static void Tube(HlDressing.MeshB b, Vector3 a, Vector3 bb, Vector3 n, float width, Color c, float alpha)
        {
            var d = bb - a; float len = d.magnitude;
            if (len < 1e-4f) { Dot(b, a, n, width, c, alpha); return; }
            d /= len;
            SolidQuad(b, (a + bb) * 0.5f, d, Vector3.Cross(n, d), n, len + width, width, c, alpha);
        }

        /// A dot: a small diamond facing n.
        internal static void Dot(HlDressing.MeshB b, Vector3 at, Vector3 n, float size, Color c, float alpha)
        {
            var r = Vector3.Cross(n, Vector3.up); if (r.sqrMagnitude < 1e-4f) r = Vector3.right; r.Normalize();
            var u = Vector3.Cross(r, n);
            SolidQuad(b, at, (r + u).normalized, (u - r).normalized, n, size, size, c, alpha);
        }

        /// The viewer's right on a face with outward normal n (a viewer in front, looking along -n).
        public static Vector3 RightOf(Vector3 n) { var r = Vector3.Cross(n, Vector3.up); return r.sqrMagnitude < 1e-4f ? Vector3.right : r.normalized; }

        /// One glyph (ASSET-101: a 3 x 3 node grid, y down) centred at c in a box of side s on a face (right, up, normal n). False when the id is not in the set.
        internal static bool Glyph(HlDressing.MeshB b, UndercityPlan.UcGlyphSet set, int id, Vector3 c, Vector3 right, Vector3 up, Vector3 n, float s, Color col, float alpha)
        {
            if (set == null || id < 0 || id >= set.Count) return false;
            float u = s * 0.5f, w = s * StrokeShare;
            Vector3 P(int gx, int gy) => c + right * ((gx - 1) * u) + up * ((1 - gy) * u);
            foreach (var st in set.Strokes(id))
            {
                if (st == null || st.Length < 2) continue;
                if (st.Length < 4) { Dot(b, P(st[0], st[1]), n, w * DotShare, col, alpha); continue; }
                for (int k = 0; k + 3 < st.Length; k += 2) Tube(b, P(st[k], st[k + 1]), P(st[k + 2], st[k + 3]), n, w, col, alpha);
            }
            return true;
        }

        /// A run of glyphs across a w by h field (left to right, or top to bottom when vertical); dead is the index drawn dim with DeadAlpha.
        /// Returns how many glyphs it drew.
        internal static int Run(HlDressing.MeshB b, UndercityPlan.UcGlyphSet set, int[] ids, Vector3 centre, Vector3 right, Vector3 up, Vector3 n,
                              float w, float h, bool vertical, Color col, float alpha, int dead = -1, float deadAlpha = 5f)
        {
            if (ids == null || ids.Length == 0 || set == null || set.Count == 0) return 0;
            int k = ids.Length, drawn = 0;
            float cell = vertical ? Mathf.Min(w, h / k) : Mathf.Min(h, w / k);
            float s = cell * 0.74f;
            for (int i = 0; i < k; i++)
            {
                float t = (i - (k - 1) * 0.5f) * cell;
                var at = vertical ? centre - up * t : centre + right * t;
                if (Glyph(b, set, ids[i], at, right, up, n, s, col, i == dead ? deadAlpha : alpha)) drawn++;
            }
            return drawn;
        }

        /// A tube ring just inside a w by h panel (a chamfer on each corner when cut > 0: the pill and the round plate).
        static readonly Vector3[] ring = new Vector3[8];   // no allocation on a region rebuild (round 3)
        internal static void Ring(HlDressing.MeshB b, Vector3 centre, Vector3 right, Vector3 up, Vector3 n, float w, float h, float width, float cut, Color col, float alpha)
        {
            float x = w * 0.5f - width, y = h * 0.5f - width; cut = Mathf.Clamp(cut, 0f, Mathf.Min(x, y));
            Vector3 P(float px, float py) => centre + right * px + up * py;
            if (cut <= 1e-3f)
            {
                Tube(b, P(-x, -y), P(x, -y), n, width, col, alpha); Tube(b, P(x, -y), P(x, y), n, width, col, alpha);
                Tube(b, P(x, y), P(-x, y), n, width, col, alpha); Tube(b, P(-x, y), P(-x, -y), n, width, col, alpha);
                return;
            }
            ring[0] = P(-x + cut, -y); ring[1] = P(x - cut, -y); ring[2] = P(x, -y + cut); ring[3] = P(x, y - cut); ring[4] = P(x - cut, y); ring[5] = P(-x + cut, y); ring[6] = P(-x, y - cut); ring[7] = P(-x, -y + cut);
            for (int i = 0; i < 8; i++) Tube(b, ring[i], ring[(i + 1) % 8], n, width, col, alpha);
        }
    }
}
