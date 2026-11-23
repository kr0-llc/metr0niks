using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Runtime.Dressing
{
    // The Undercity's landmark and its tall screens (undercity look swarm S9; kr0 2026-11-23: one giant State hologram over the plaza, part of the plaza and not of any Uplink node).
    // View only: nothing here is a rule, a collider or a sim read that changes anything; the plan reads the grid and the chunk table, and
    // its placement is a pure function of the district (no random stream at all).
    //
    //   The hologram: an original State propaganda figure, 80 m tall, drawn flat as one mesh in State red and white (no pink, no cyan): a
    //   cheerful worker with both arms up, a five-point star between the hands, a sunburst behind, and the State's slogan on the plinth. It
    //   floats over the plaza at (672, 20, 262), a fixed position with no Uplink logic, turns to face the camera about the vertical axis, has no collider and dims inside
    //   60 m of the camera (shader Hardlight/Holo) so it never hides a fight on the podium. It is built in code from polygons: no texture,
    //   no image, no kit mesh.
    //   The screens: tall vertical megacorp ad screens (cyan and magenta, the megacorps' own colours, never State red) on megablock
    //   faces along the x 440 street, and a small cluster of shorter ones round the market square (140, 205). One mesh, one draw. A screen
    //   hides when the chunk it hangs on falls or is gone.
    //
    // The text is placeholder: the State slogan is SignWords' own "UNITY IS MANDATORY"; the screens take words of the sign font by kind
    // (ScreenWords). The lore-writer's lines replace them in HoloSlogan and ScreenWords.
    public static class UndercityLandmark
    {
        /// Look switch (a test or the tuning console may turn it off): the hologram and the screens.
        public static bool On = true;

        // ---- the hologram
        /// The figure's base centre (world metres: x, y up, z): a fixed spot over the Undercity's plaza, authored here (kr0 2026-11-23: it is part of the
        /// plaza, not of any Uplink). Nothing reads the Uplink node, the terminal, the mission or its state; it is built whenever the district is the Undercity.
        public static readonly Vector3 HoloAt = new Vector3(672f, 34f, 262f);
        public const float HoloHeight = 80f, HoloWidth = 56f;
        /// The dim: full strength past 60 m from the camera, DimMin of it inside 24 m (the shader's _DimFar, _DimNear, _DimMin).
        public const float DimNear = 24f, DimFar = 60f, DimMin = 0.07f;
        /// Placeholder slogan, SignWords "unity-mandatory" (State plates only).
        public const string HoloSlogan = "UNITY IS MANDATORY";

        public static readonly Color StateRed = HlPalette.Hex("d4283c"), StateRedDeep = HlPalette.Hex("8e1830"), StateWhite = HlPalette.Hex("f4eeea");

        // ---- the screens
        /// The screens' warm palette (no pink, magenta or cyan: those are the Krew's): sodium amber, sodium orange, warm white.
        public static readonly Color AdAmber = HlPalette.Hex("ffc35a"), AdOrange = HlPalette.Hex("e8862a"), AdWhite = HlPalette.Hex("fff0d4");
        public const int MaxStreetScreens = 6, MaxMarketScreens = 3;
        public const float StreetX = 440f, StreetZ0 = 96f, StreetZ1 = 430f, StreetScreenW = 5.5f, StreetScreenHMax = 28f, StreetScreenHMin = 14f, ScreenLow = 9f, Proud = 0.5f;
        public static readonly Vector2 MarketAt = new Vector2(140f, 205f);
        public const float MarketRadius = 30f, MarketScreenW = 3.2f, MarketScreenHMax = 12f, MarketScreenHMin = 7f;

        /// One screen: its centre, the outward normal of the wall it hangs on, its size and the chunk it rides.
        public struct Screen
        {
            public Vector3 Pos, N; public float W, H; public int Chunk; public bool Market; public int Look; public bool Mast; public float MastFoot;
        }

        /// The megacorp ad words, by the sign font's kinds (placeholder: the font's own words; picked by screen index).
        public static readonly UcWordKind[] ScreenKinds = { UcWordKind.Market, UcWordKind.Clinic, UcWordKind.Hotel, UcWordKind.Bar, UcWordKind.Food, UcWordKind.Repair };

        /// The word index (into the font) a screen shows: the k-th screen takes the (k / kinds)-th word of kind k % kinds, skipping flagged words.
        public static int WordOf(UcSignFont f, int k)
        {
            if (f == null || f.Count == 0) return -1;
            for (int pass = 0; pass < 2; pass++)
            {
                var list = f.Of(ScreenKinds[k % ScreenKinds.Length]);
                var ok = new List<int>();
                foreach (int i in list) if (pass == 1 || !f.Words[i].Flagged) ok.Add(i);
                if (ok.Count > 0) return ok[(k / ScreenKinds.Length) % ok.Count];
            }
            return -1;
        }

        // ---- the plan: where the screens go (pure, from the grid)

        /// The screens of a district, in a fixed order. Empty off the Undercity.
        public static List<Screen> PlanScreens(District d)
        {
            var list = new List<Screen>();
            if (d == null || d.Level == null || d.Level.Profile != ProfileId.Undercity || d.Grid == null) return list;
            var g = d.Grid;
            // the x 440 street: tall faces on both sides, one a side every 44 m, the sides alternating
            int street = 0;
            float[] nextZ = { StreetZ0, StreetZ0 + 22f };
            for (float z = StreetZ0; z < StreetZ1 && street < MaxStreetScreens; z += 6f)
                for (int s = 0; s < 2 && street < MaxStreetScreens; s++)
                {
                    if (z < nextZ[s]) continue;
                    int side = s == 0 ? -1 : 1;   // the wall's side of the street: west (-1) or east (+1)
                    if (!Face(g, d, StreetX, z, side, StreetScreenW, StreetScreenHMin, StreetScreenHMax, ScreenLow, false, out var sc)) continue;
                    sc.Look = street; list.Add(sc); street++; nextZ[s] = z + 44f;
                }
            // the market square: short screens on the walls round (140, 205), one a compass side
            int market = 0;
            int[,] dirs = { { -1, 0 }, { 1, 0 }, { 0, -1 }, { 0, 1 } };
            for (int k = 0; k < 4 && market < MaxMarketScreens; k++)
            {
                if (FaceFrom(g, d, MarketAt.x, MarketAt.y, dirs[k, 0], dirs[k, 1], MarketRadius, MarketScreenW, MarketScreenHMin, MarketScreenHMax, 7f + k, out var sc))
                { sc.Look = MaxStreetScreens + market; sc.Market = true; list.Add(sc); market++; }
            }
            // no wall face round the square: short masts stand on the ground at its edge (view only, no collision, clear of the middle)
            for (int k = 0; k < 4 && market < MaxMarketScreens; k++)
            {
                float a = (45f + 90f * k) * Mathf.Deg2Rad; var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                int mx = Mathf.RoundToInt(MarketAt.x + dir.x * MastRadius), mz = Mathf.RoundToInt(MarketAt.y + dir.y * MastRadius);
                if (!MastSpot(g, mx, mz, out int gy)) continue;
                var toMid = new Vector3(-dir.x, 0f, -dir.y);
                float h = MastScreenH, bottom = MastScreenLow;
                list.Add(new Screen { Pos = new Vector3(mx + 0.5f, gy + bottom + h * 0.5f, mz + 0.5f), N = toMid, W = MarketScreenW, H = h, Chunk = 0, Market = true, Look = MaxStreetScreens + market, Mast = true, MastFoot = gy });
                market++;
            }
            return list;
        }

        public const float MastRadius = 22f, MastScreenH = 9f, MastScreenLow = 3.5f;

        // Open ground at (x, z): a solid floor cell with 14 m of air above it over the 5 x 5 round it (nothing to push a mast into a wall or a stall).
        static bool MastSpot(VoxelGrid g, int x, int z, out int groundTop)
        {
            groundTop = 1;
            if (g.Get(x, 0, z) == 0) return false;
            for (int dx = -2; dx <= 2; dx++)
                for (int dz = -2; dz <= 2; dz++)
                    for (int y = 1; y <= 15; y++) if (g.Get(x + dx, y, z + dz) != 0) return false;
            return true;
        }

        // A face on the wall west or east of the street line x = line, at z .. z + w: scan outward from the line at the screen's low edge.
        static bool Face(VoxelGrid g, District d, float line, float z, int side, float w, float hMin, float hMax, float low, bool market, out Screen sc)
        {
            sc = default;
            int zc = Mathf.RoundToInt(z + w * 0.5f);
            int y = 1 + Mathf.RoundToInt(low) + 1;
            for (int dx = 0; dx < 36; dx++)
            {
                int x = Mathf.RoundToInt(line) + side * dx;
                if (g.Get(x, y, zc) != 0) return TryScreen(g, d, x, y, zc, -side, 0, w, hMin, hMax, low, out sc);
            }
            return false;
        }

        // The same, from a point along one compass step (sx, sz) until a wall.
        static bool FaceFrom(VoxelGrid g, District d, float px, float pz, int sx, int sz, float reach, float w, float hMin, float hMax, float low, out Screen sc)
        {
            sc = default;
            int y = 1 + Mathf.RoundToInt(low) + 1;
            for (int s = 2; s < reach; s++)
            {
                int x = Mathf.RoundToInt(px) + sx * s, z = Mathf.RoundToInt(pz) + sz * s;
                if (g.Get(x, y, z) != 0) return TryScreen(g, d, x, y, z, -sx, -sz, w, hMin, hMax, low, out sc);
            }
            return false;
        }

        // The wall cell (x, y, z) faces (nx, nz) outward (one of the four compass steps): a flat run w wide and hMin to hMax tall from low up
        // whose open side stays empty; centre it on the run.
        static bool TryScreen(VoxelGrid g, District d, int x, int y, int z, int nx, int nz, float w, float hMin, float hMax, float low, out Screen sc)
        {
            sc = default;
            // across the wall: along z when the normal is on x, along x when it is on z
            int ax = nx != 0 ? 0 : 1, az = nx != 0 ? 1 : 0;
            int half = Mathf.CeilToInt(w * 0.5f);
            int y0 = 1 + Mathf.RoundToInt(low), top = y0;
            for (int yy = y0; yy < y0 + Mathf.RoundToInt(hMax); yy++)
            {
                bool ok = true;
                for (int a = -half; a <= half && ok; a++)
                {
                    int cx = x + ax * a, cz = z + az * a;
                    ok = g.Get(cx, yy, cz) != 0 && g.Get(cx + nx, yy, cz + nz) == 0 && g.Get(cx + nx * 2, yy, cz + nz * 2) == 0;
                }
                if (!ok) break;
                top = yy + 1;
            }
            float h = top - y0 - 1.5f;   // keep clear of the roof line
            if (h < hMin) return false;
            h = Mathf.Min(h, hMax);
            float fx = nx > 0 ? x + 1f : nx < 0 ? x : x + 0.5f, fz = nz > 0 ? z + 1f : nz < 0 ? z : z + 0.5f;   // the face plane
            var n = new Vector3(nx, 0f, nz);
            var pos = new Vector3(fx, y0 + 0.75f + h * 0.5f, fz) + n * (Proud * 0.5f + 0.05f);
            int ym = Mathf.Clamp(y0 + Mathf.RoundToInt(h * 0.5f), 0, g.H - 1);
            int chunk = d.ChunkOf != null ? d.ChunkOf[g.Index(x, ym, z)] : 0;
            sc = new Screen { Pos = pos, N = n, W = w, H = h, Chunk = chunk };
            return true;
        }

        // ---- the meshes

        // A mesh builder with the Holo shader's vertex contract: colour (linear, alpha = how solid), uv1 = (opacity, scanline strength, 0).
        sealed class Mb
        {
            public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>(); public readonly List<Color> C = new List<Color>();
            public readonly List<Vector3> U1 = new List<Vector3>(); public readonly List<int> T = new List<int>();
            public Vector3 Nrm = Vector3.back; public float Op = 1f, Scan = 1f;
            static Color Lin(Color c, float a) { var l = c.linear; l.a = a; return l; }
            public int Add(Vector3 p, Color c, float a) { V.Add(p); N.Add(Nrm); C.Add(Lin(c, a)); U1.Add(new Vector3(Op, Scan, 0f)); return V.Count - 1; }
            public void Tri(int a, int b, int c) { T.Add(a); T.Add(b); T.Add(c); }
            public void Fan(Vector3 centre, IList<Vector3> ring, Color c, float a)
            {
                int i0 = Add(centre, c, a);
                for (int i = 0; i < ring.Count; i++) Add(ring[i], c, a);
                for (int i = 0; i < ring.Count; i++) Tri(i0, i0 + 1 + i, i0 + 1 + (i + 1) % ring.Count);
            }
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col, float al)
            {
                int i = Add(a, col, al); Add(b, col, al); Add(c, col, al); Add(d, col, al);
                Tri(i, i + 1, i + 2); Tri(i, i + 2, i + 3);
            }
            public Mesh ToMesh(string name)
            {
                var m = new Mesh { name = name };
                if (V.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                m.SetVertices(V); m.SetNormals(N); m.SetColors(C); m.SetUVs(1, U1); m.SetTriangles(T, 0);
                m.RecalculateBounds(); return m;
            }
        }

        static Vector3 P(float x, float y) => new Vector3(x, y, 0f);
        static List<Vector3> Circle(float cx, float cy, float r, int n, float a0 = 0f)
        {
            var l = new List<Vector3>(n);
            for (int i = 0; i < n; i++) { float a = a0 + i * Mathf.PI * 2f / n; l.Add(P(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r)); }
            return l;
        }
        // A thick stroke from a to b (width w), as a quad.
        static void Stroke(Mb b, Vector3 a, Vector3 c, float w, Color col, float al)
        {
            var d = (c - a).normalized; var p = new Vector3(-d.y, d.x, 0f) * (w * 0.5f);
            b.Quad(a - p, a + p, c + p, c - p, col, al);
        }

        /// The State figure, local metres: x across (centre 0), y up from 0 to HoloHeight, viewed from -z (right is +x). Red and white only.
        public static Mesh HologramMesh(UcSignFont font)
        {
            var b = new Mb { Nrm = Vector3.back, Op = 1f, Scan = 1f };
            const float cx = 0f, headY = 57f, shY = 47f;
            // the sunburst behind: 20 rays, alternate ones lit, faint
            for (int i = 0; i < 20; i += 2)
            {
                float a0 = i * Mathf.PI * 2f / 20f, a1 = (i + 1) * Mathf.PI * 2f / 20f, r0 = 13f, r1 = 26f;
                b.Quad(P(cx + Mathf.Cos(a0) * r0, headY + Mathf.Sin(a0) * r0), P(cx + Mathf.Cos(a1) * r0, headY + Mathf.Sin(a1) * r0),
                       P(cx + Mathf.Cos(a1) * r1, headY + Mathf.Sin(a1) * r1), P(cx + Mathf.Cos(a0) * r1, headY + Mathf.Sin(a0) * r1), StateWhite, 0.32f);
            }
            // the body: a red tunic from the shoulders to a narrower waist, a white sash across it
            b.Quad(P(-11f, shY), P(11f, shY), P(7f, 17f), P(-7f, 17f), StateRed, 0.85f);
            b.Quad(P(-11f, shY), P(-5.5f, shY), P(8.5f, 17f), P(7f, 17f), StateWhite, 0.78f);   // sash, upper left to lower right
            // a neck, then the head: a white disc with a red smile and two small eyes
            b.Quad(P(-2.4f, shY), P(2.4f, shY), P(2.4f, headY - 4f), P(-2.4f, headY - 4f), StateWhite, 0.8f);
            b.Fan(P(cx, headY), Circle(cx, headY, 6.2f, 28), StateWhite, 0.9f);
            for (int i = 0; i < 8; i++)   // the smile: an arc of strokes
            {
                float t0 = Mathf.Lerp(-0.85f, 0.85f, i / 8f), t1 = Mathf.Lerp(-0.85f, 0.85f, (i + 1) / 8f);
                Stroke(b, P(cx + Mathf.Sin(t0) * 3.6f, headY - 1.2f - Mathf.Cos(t0) * 2.2f), P(cx + Mathf.Sin(t1) * 3.6f, headY - 1.2f - Mathf.Cos(t1) * 2.2f), 0.9f, StateRed, 1f);
            }
            b.Fan(P(-2.2f, headY + 1.9f), Circle(-2.2f, headY + 1.9f, 0.7f, 8), StateRed, 1f);
            b.Fan(P(2.2f, headY + 1.9f), Circle(2.2f, headY + 1.9f, 0.7f, 8), StateRed, 1f);
            // both arms up in a wide V, hands open: a red sleeve, a white hand
            for (int s = -1; s <= 1; s += 2)
            {
                Stroke(b, P(s * 10f, shY - 1.5f), P(s * 21f, 71f), 5f, StateRed, 0.88f);
                b.Fan(P(s * 21.8f, 73f), Circle(s * 21.8f, 73f, 3.4f, 14), StateWhite, 0.92f);
            }
            // the star between the hands: five points, white, a red core
            var star = new List<Vector3>();
            for (int i = 0; i < 10; i++) { float a = Mathf.PI * 0.5f + i * Mathf.PI / 5f, r = i % 2 == 0 ? 8f : 3.4f; star.Add(P(cx + Mathf.Cos(a) * r, 71.5f + Mathf.Sin(a) * r)); }
            b.Fan(P(cx, 71.5f), star, StateWhite, 0.95f);
            b.Fan(P(cx, 71.5f), Circle(cx, 71.5f, 2.2f, 12), StateRed, 1f);
            // the plinth under the figure and the slogan on it
            b.Quad(P(-24f, 14f), P(24f, 14f), P(24f, 2f), P(-24f, 2f), StateRedDeep, 0.9f);
            b.Quad(P(-24f, 15.2f), P(24f, 15.2f), P(24f, 14.2f), P(-24f, 14.2f), StateWhite, 0.95f);
            if (font != null) SayInto(b, font, HoloSlogan, P(0f, 8f), Vector3.right, Vector3.up, Vector3.back, 44f, 7.2f, false, StateWhite);
            return b.ToMesh("uc landmark hologram");
        }

        // Text through the sign font's glyphs into the builder (the dressing's own glyph code, so the lettering matches every other sign).
        static int SayInto(Mb b, UcSignFont font, string s, Vector3 centre, Vector3 right, Vector3 up, Vector3 n, float w, float h, bool vertical, Color col)
        {
            var m = new HlDressing.MeshB();
            int k = SignGlyphs.Text(m, font, s, false, centre, right, up, n, w, h, vertical, col, 1f);
            int i0 = b.V.Count;
            for (int i = 0; i < m.V.Count; i++) { b.V.Add(m.V[i]); b.N.Add(n); b.C.Add(m.C[i]); b.U1.Add(new Vector3(b.Op, b.Scan, 0f)); }
            foreach (int t in m.T) b.T.Add(i0 + t);
            return k;
        }

        /// The screens' mesh in world metres: a dark glass panel, a bright frame, a colour field and the ad's word in the screen's colour.
        public static Mesh ScreensMesh(List<Screen> screens, UcSignFont font, System.Func<int, bool> shown = null)
        {
            var b = new Mb { Scan = 0.7f };
            for (int k = 0; k < screens.Count; k++)
            {
                if (shown != null && !shown(k)) continue;
                var s = screens[k];
                var right = SignGlyphs.RightOf(s.N); var up = Vector3.up; b.Nrm = s.N;
                var first = (s.Look & 1) == 0; var col = first ? AdAmber : AdOrange; var alt = first ? AdOrange : AdAmber;
                float hw = s.W * 0.5f, hh = s.H * 0.5f, fw = Mathf.Max(0.18f, s.W * 0.05f);
                Vector3 C(float x, float y, float lift = 0f) => s.Pos + right * x + up * y + s.N * lift;
                if (s.Mast)   // the mast: a thin dark post behind the panel, ground to its foot
                {
                    b.Op = 1f; b.Scan = 0f; var mc = new Color(0.12f, 0.12f, 0.15f); float x = 0.22f;
                    var foot = new Vector3(s.Pos.x, s.MastFoot, s.Pos.z) - s.N * 0.35f; var topP = new Vector3(foot.x, s.Pos.y, foot.z);
                    b.Nrm = s.N; b.Quad(foot - right * x, foot + right * x, topP + right * x, topP - right * x, mc, 0.95f);
                    var r2 = s.N; b.Nrm = right; b.Quad(foot - r2 * x, foot + r2 * x, topP + r2 * x, topP - r2 * x, mc, 0.95f);
                    b.Nrm = s.N;
                }
                b.Op = 1f; b.Scan = 0.45f;
                b.Quad(C(-hw, -hh), C(hw, -hh), C(hw, hh), C(-hw, hh), new Color(0.09f, 0.06f, 0.04f), 0.82f);                                  // the glass
                b.Scan = 0.9f;
                b.Quad(C(-hw, -hh, 0.04f), C(hw, -hh, 0.04f), C(hw, -hh + fw, 0.04f), C(-hw, -hh + fw, 0.04f), col, 0.95f);                        // the frame
                b.Quad(C(-hw, hh - fw, 0.04f), C(hw, hh - fw, 0.04f), C(hw, hh, 0.04f), C(-hw, hh, 0.04f), col, 0.95f);
                b.Quad(C(-hw, -hh, 0.04f), C(-hw + fw, -hh, 0.04f), C(-hw + fw, hh, 0.04f), C(-hw, hh, 0.04f), col, 0.95f);
                b.Quad(C(hw - fw, -hh, 0.04f), C(hw, -hh, 0.04f), C(hw, hh, 0.04f), C(hw - fw, hh, 0.04f), col, 0.95f);
                // the colour field: a tall bar in the alternate colour behind the lettering, lower third, and a sun disc above it
                b.Scan = 0.7f;
                float fieldH = s.H * 0.28f;
                b.Quad(C(-hw + fw * 2f, -hh + fw * 2f, 0.02f), C(hw - fw * 2f, -hh + fw * 2f, 0.02f), C(hw - fw * 2f, -hh + fw * 2f + fieldH, 0.02f), C(-hw + fw * 2f, -hh + fw * 2f + fieldH, 0.02f), alt, 0.55f);
                var disc = new List<Vector3>(); float dr = Mathf.Min(hw * 0.62f, s.H * 0.12f), dy = hh - fw * 3f - dr;
                for (int i = 0; i < 20; i++) { float a = i * Mathf.PI * 2f / 20f; disc.Add(C(Mathf.Cos(a) * dr, dy + Mathf.Sin(a) * dr, 0.02f)); }
                b.Fan(C(0f, dy, 0.02f), disc, col, 0.7f);
                // the ad's word, top to bottom (Chinese) in the white-hot colour, in the middle of the glass
                int wi = WordOf(font, s.Look);
                if (wi >= 0 && font != null)
                {
                    b.Scan = 1f;
                    var w = font.Words[wi];
                    SayInto(b, font, w.Zh, C(0f, -hh + fw * 2f + fieldH + (s.H - fw * 5f - fieldH - dr * 2f - fw * 3f) * 0.5f, 0.06f), right, up, s.N, s.W - fw * 6f, s.H - fw * 5f - fieldH - dr * 2f - fw * 3f, true, Color.Lerp(col, AdWhite, 0.6f));
                    SayInto(b, font, w.En, C(0f, -hh + fw * 2f + fieldH * 0.5f, 0.06f), right, up, s.N, s.W - fw * 5f, fieldH * 0.55f, false, AdWhite);
                }
            }
            return b.ToMesh("uc landmark screens");
        }

        // ---- mounting

        public const string RootName = "uc landmark";

        /// Builds the hologram and the screens under parent (replacing any it built before); returns the root, or null when it is off or this is not the Undercity.
        public static GameObject Mount(Transform parent, District d)
        {
            var old = parent.Find(RootName); if (old) { if (Application.isPlaying) Object.Destroy(old.gameObject); else Object.DestroyImmediate(old.gameObject); }
            if (!On || !LookProfile.Undercity || d == null || d.Level == null || d.Level.Profile != ProfileId.Undercity) return null;
            var sh = HlShaderRefs.Find("Hardlight/Holo");
            if (sh == null) { Debug.LogWarning("[Hardlight] shader 'Hardlight/Holo' is missing: the Undercity landmark is not drawn"); return null; }
            var font = UndercityPlan.Font;
            var root = new GameObject(RootName); root.transform.SetParent(parent, false);

            var holoMat = new Material(sh) { name = "uc holo landmark" }; holoMat.SetFloat("_Dim", 1f); holoMat.SetFloat("_DimNear", DimNear); holoMat.SetFloat("_DimFar", DimFar); holoMat.SetFloat("_DimMin", DimMin); holoMat.SetFloat("_Rate", 0.45f);
            var holo = new GameObject("hologram"); holo.transform.SetParent(root.transform, false); holo.transform.position = HoloAt - new Vector3(0f, 0f, 0f);
            holo.AddComponent<MeshFilter>().sharedMesh = HologramMesh(font);
            Setup(holo.AddComponent<MeshRenderer>(), holoMat);
            holo.AddComponent<UndercityHologram>();

            var plan = PlanScreens(d);
            if (plan.Count > 0)
            {
                var adMat = new Material(sh) { name = "uc holo screens" }; adMat.SetFloat("_Dim", 0f); adMat.SetFloat("_Rate", 0.3f); adMat.SetFloat("_Glow", 1.6f);
                var scr = new GameObject("screens"); scr.transform.SetParent(root.transform, false);
                var mf = scr.AddComponent<MeshFilter>(); mf.sharedMesh = ScreensMesh(plan, font);
                Setup(scr.AddComponent<MeshRenderer>(), adMat);
                scr.AddComponent<UndercityScreens>().Init(d, plan, font, mf);
            }
            return root;
        }

        static void Setup(MeshRenderer r, Material m)
        {
            r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }
    }

    /// Turns the figure about the vertical axis to face the camera (a flat figure that reads from every street). No collider, no rule.
    public sealed class UndercityHologram : MonoBehaviour
    {
        void LateUpdate()
        {
            var cam = Camera.main; if (cam == null) return;
            var away = transform.position - cam.transform.position; away.y = 0f;
            if (away.sqrMagnitude > 1e-3f) transform.rotation = Quaternion.LookRotation(away.normalized, Vector3.up);
        }
    }

    /// Hides a screen when the chunk it hangs on falls or is gone: the mesh is rebuilt without it (checked twice a second).
    public sealed class UndercityScreens : MonoBehaviour
    {
        District d; List<UndercityLandmark.Screen> plan; UcSignFont font; MeshFilter mf; ulong shown = ~0UL; float next;

        public void Init(District district, List<UndercityLandmark.Screen> screens, UcSignFont f, MeshFilter filter) { d = district; plan = screens; font = f; mf = filter; shown = Mask(); }

        ulong Mask()
        {
            ulong m = 0;
            for (int k = 0; k < plan.Count && k < 64; k++)
            {
                int id = plan[k].Chunk;
                bool up = id <= 0 || id >= d.Chunks.Count || d.Chunks[id].State == ChunkState.Standing || d.Chunks[id].State == ChunkState.Creaking;
                if (up) m |= 1UL << k;
            }
            return m;
        }

        void Update()
        {
            if (Time.time < next) return; next = Time.time + 0.5f;
            var m = Mask(); if (m == shown) return;
            shown = m;
            var old = mf.sharedMesh;
            mf.sharedMesh = UndercityLandmark.ScreensMesh(plan, font, k => (m & (1UL << k)) != 0);
            if (old) Destroy(old);
        }
    }
}
