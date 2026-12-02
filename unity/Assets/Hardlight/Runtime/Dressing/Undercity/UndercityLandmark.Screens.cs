using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Runtime.Dressing
{
    // Changes 3, 4, 6 and 7 of the holograms and ads pass (feedback/synthetic/tech-artist/2026-11-30-undercity-holograms-ads.md). The screens show the
    // canon ASSET-042 megacorp pictures (the commerce atlas the boards already ship) through Hardlight/Screen: a picture box at the top, a scrolling word
    // band at the bottom, the vertical word between when there is room, an ink edge round the frame. Each screen cycles three pictures (Cycle, the shader's
    // CPU twin). Only the parts of a cut clear of every drawn-word band show (ScreenPics, a test checks), so no image-model text and no slogan cut through a
    // word. Ad masts along the crew routes (RouteMasts, `look adface`) give the TopDown camera an ad in its frame on the way in, clear of the Liberation
    // ring, the market's own masts and the podium. WetSources: the street projectors' red feet and the screens' spill for HlNightPools (`look washsrc`).
    public static partial class UndercityLandmark
    {
        /// A screen picture: a cut of the commerce atlas and the part of it shown (cut fractions, v up), clear of every band of drawn words.
        public struct ScreenPic { public string Id; public Rect Pic; }
        static Rect TopDown(float x0, float top, float x1, float bottom) => new Rect(x0, 1f - bottom, x1 - x0, bottom - top);
        public static readonly ScreenPic[] ScreenPics =
        {
            new ScreenPic { Id = "b-holo-doctor", Pic = TopDown(.08f, .03f, .92f, .72f) },
            new ScreenPic { Id = "b-exec-smile", Pic = TopDown(.05f, .07f, .70f, .72f) },
            new ScreenPic { Id = "b-pill-pack", Pic = TopDown(.06f, .04f, .94f, .96f) },
            new ScreenPic { Id = "b-umbrella-family", Pic = TopDown(.10f, .06f, .90f, .78f) },
            new ScreenPic { Id = "b-grin", Pic = TopDown(.10f, .12f, .90f, .56f) },
        };
        public const int PicsPerScreen = 3;
        /// P3 (`look adread`): the picture's linear peak (a pale cut stops at 1, under most of the bloom) and the ink frame's width (m).
        public const float ScreenPeak = 1f, ScreenInkRead = 0.32f;
        /// The picture box is never narrower than MinPicAspect (width over height): a tall screen keeps its lower part for the words.
        public const float MinPicAspect = 0.55f, SpillGain = 0.9f;

        /// The ScreenPics indices a screen cycles through (three in a row from its look).
        public static int[] PicsOf(int look) { var r = new int[PicsPerScreen]; for (int j = 0; j < PicsPerScreen; j++) r[j] = (look * 2 + j) % ScreenPics.Length; return r; }
        /// A screen's cycle: 6 to 10 s a picture, its phase staggered by look.
        public static float Period(int look) => 6f + (look * 3) % 5;
        public static float Phase(int look) => look * 2.3f;

        /// The picture a screen shows at time t (0..PicsPerScreen-1), and the seconds since its last cut (the Hardlight/Screen shader's twin). Still: 0.
        public static int Cycle(int look, float t, bool motion, out float since)
        {
            since = 99f; if (!motion) return 0;
            float tt = t + Phase(look), p = Period(look), cyc = Mathf.Floor(tt / p); since = tt - cyc * p;
            return (int)(cyc % PicsPerScreen);
        }

        /// Change 7: the light a screen throws on the wet street at time t: its picture's glow colour, flaring on each cut; the frame's warm colour when
        /// the pictures are off (`look adpics off`).
        public static Color AdSpill(int look, float t, bool pics, bool motion)
        {
            if (!pics) return ((look & 1) == 0 ? AdAmber : AdOrange) * SpillGain;
            int i = Cycle(look, t, motion, out float since);
            var c = BoardPalette.CommerceSafe(BoardRefs.GlowOf(ScreenPics[(look * 2 + i) % ScreenPics.Length].Id)) * BoardRefs.CommerceTint;   // PicsOf without the array (HlNightPools calls this every frame)
            float pulse = motion ? 1f + 0.8f * Mathf.Exp(-5f * since) : 1f;
            c *= SpillGain * pulse; c.a = 1f; return c;
        }

        /// The atlas rect (x, y, w, h) of a screen picture cropped, centred, to a box of the given aspect. Zero when the atlas lacks the cut.
        public static Vector4 AtlasRect(BoardRefs refs, in ScreenPic p, float aspect)
        {
            if (refs == null || !refs.TryUv(p.Id, out var atlas)) return Vector4.zero;
            string id = p.Id; int ci = System.Array.FindIndex(BoardRefs.Cuts, c => c.Id == id); if (ci < 0) return Vector4.zero;
            var cut = BoardRefs.Cuts[ci]; var r = p.Pic; float pa = r.width * cut.W / (r.height * cut.H);
            if (pa > aspect) { float nw = r.width * aspect / pa; r = new Rect(r.x + (r.width - nw) * 0.5f, r.y, nw, r.height); }
            else { float nh = r.height * pa / aspect; r = new Rect(r.x, r.y + (r.height - nh) * 0.5f, r.width, nh); }
            var a = BoardRefs.Into(atlas, r, 0.5f / 2048f);
            return new Vector4(a.x, a.y, a.width, a.height);
        }

        /// The screens' render queue: inside the prepass range (at most 2500) and after the opaque queue.
        public const int ScreenQueue = 2450;

        public static Material ScreenMaterial(BoardRefs refs)
        {
            var m = HlShaderRefs.NewMaterial("Hardlight/Screen", "uc screens"); if (m == null) return null;
            refs.commerce.wrapMode = TextureWrapMode.Clamp;
            m.SetTexture("_BaseMap", BoardPalette.UndercityLevel && LookProfile.Undercity ? BoardRefs.UndercityCommerce(refs.commerce) : refs.commerce); m.SetColor("_BaseColor", BoardRefs.CommerceTint); m.SetFloat("_Mode", 0f);   // round 3: no cyan or Krew pink on commerce
            m.SetFloat("_Day", 0.95f); m.SetFloat("_Glow", 1.35f);
            m.SetFloat("_Motion", LookProfile.AdMotion ? 1f : 0f); m.SetFloat("_Pirate", LookProfile.AdPirate ? 1f : 0f); m.SetColor("_PirateCol", HlPalette.Hex("ff4f9a"));
            bool read = LookProfile.AdRead;   // P3 (DP-21, `look adread`): punch, a peak cap and a still word band
            m.SetFloat("_Punch", read ? 1f : 0f); m.SetFloat("_PeakCap", ScreenPeak); if (read) m.SetFloat("_Scroll", 0f);
            m.SetFloat("_StripDim", LookProfile.HoloCap ? HoloStripDim : 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0f);
            // Round 4 (ads, kr0 report ee21e71c): AlphaTest-end queue, not Transparent. URP's depth and depth-normals prepasses draw only queues up to 2500, so a
            // 3000 screen was missing from them and the ink outline saw the walls, cables and poles behind it and drew their lines across the picture. After every
            // queue 2000 opaque (so a farther wall never paints over it), its main pass still blends and does not write depth.
            m.renderQueue = ScreenQueue;
            return m;
        }

        // ---- the mesh (Hardlight/Screen's vertex contract: uv0, uv1 = (kind, phase, period, count), uv2..uv4 the cut rects, uv5 = (right.x, right.z, band or aspect, mast))

        sealed class Sb
        {
            public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>(); public readonly List<Color> C = new List<Color>();
            public readonly List<Vector2> U0 = new List<Vector2>(); public readonly List<Vector4> U1 = new List<Vector4>(), U2 = new List<Vector4>(), U3 = new List<Vector4>(), U4 = new List<Vector4>(), U5 = new List<Vector4>();
            public readonly List<int> T = new List<int>();
            public Vector3 Nrm = Vector3.back; public Vector4 K, R0, R1, R2, X;
            public int Raw(Vector3 p, Color linear, Vector2 uv)
            {
                V.Add(p); N.Add(Nrm); C.Add(linear); U0.Add(uv); U1.Add(K); U2.Add(R0); U3.Add(R1); U4.Add(R2); U5.Add(X); return V.Count - 1;
            }
            public int Add(Vector3 p, Color c, float a, Vector2 uv = default) { var l = c.linear; l.a = a; return Raw(p, l, uv); }
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col, float al, bool uv = false)
            {
                int i = Add(a, col, al, uv ? new Vector2(0, 0) : default); Add(b, col, al, uv ? new Vector2(1, 0) : default); Add(c, col, al, uv ? new Vector2(1, 1) : default); Add(d, col, al, uv ? new Vector2(0, 1) : default);
                T.Add(i); T.Add(i + 1); T.Add(i + 2); T.Add(i); T.Add(i + 2); T.Add(i + 3);
            }
            public Mesh ToMesh(string name)
            {
                var m = new Mesh { name = name };
                if (V.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                m.SetVertices(V); m.SetNormals(N); m.SetColors(C); m.SetUVs(0, U0); m.SetUVs(1, U1); m.SetUVs(2, U2); m.SetUVs(3, U3); m.SetUVs(4, U4); m.SetUVs(5, U5); m.SetTriangles(T, 0);
                m.RecalculateBounds(); return m;
            }
        }

        // Words through the sign font into the screen builder; band (> 0): glyphs of the scrolling band, uv0.x their place along it from bandLeft.
        static void SayScreen(Sb b, UcSignFont font, string s, Vector3 centre, Vector3 right, Vector3 up, Vector3 n, float w, float h, bool vertical, Color col, Vector3 bandLeft, float band)
        {
            if (font == null || string.IsNullOrEmpty(s)) return;
            var m = new HlDressing.MeshB();
            SignGlyphs.Text(m, font, s, false, centre, right, up, n, w, h, vertical, col, 1f);
            int i0 = b.V.Count; var save = b.Nrm; b.Nrm = n;
            for (int i = 0; i < m.V.Count; i++) b.Raw(m.V[i], m.C[i], band > 0f ? new Vector2(Vector3.Dot(m.V[i] - bandLeft, right), 0f) : default);
            b.Nrm = save;
            foreach (int t in m.T) b.T.Add(i0 + t);
        }

        /// The screens' mesh in world metres for Hardlight/Screen (`look adpics`): an ink edge, the glass and frame, the picture box, the vertical word,
        /// the word band, and the plaza rims, each screen on its canted face (Basis).
        public static Mesh ScreenPicsMesh(List<Screen> screens, UcSignFont font, BoardRefs refs, System.Func<int, bool> shown = null, List<Rim> rims = null)
        {
            var b = new Sb();
            if (rims != null)
                foreach (var r in rims)
                {
                    b.K = Vector4.zero; b.X = Vector4.zero; b.Nrm = Vector3.right; float z0 = r.Pos.z - r.Len * 0.5f, z1 = r.Pos.z + r.Len * 0.5f, x0 = r.Pos.x - 0.1f, x1 = r.Pos.x + 0.45f, y0 = r.Pos.y, y1 = r.Pos.y + 0.5f;
                    b.Quad(new Vector3(x1, y0, z0), new Vector3(x1, y0, z1), new Vector3(x1, y1, z1), new Vector3(x1, y1, z0), StateRed, 0.6f);
                    b.Nrm = Vector3.up; b.Quad(new Vector3(x0, y1, z0), new Vector3(x1, y1, z0), new Vector3(x1, y1, z1), new Vector3(x0, y1, z1), StateRed, 0.6f);
                }
            for (int k = 0; k < screens.Count; k++)
            {
                if (shown != null && !shown(k)) continue;
                var s = screens[k];
                Basis(s, out var right, out var up, out var nf, out var ctr); b.Nrm = nf;
                var first = (s.Look & 1) == 0; var col = first ? AdAmber : AdOrange; var alt = first ? AdOrange : AdAmber;
                float hw = s.W * 0.5f, hh = s.H * 0.5f, fw = Mathf.Max(0.18f, s.W * 0.05f), mast = s.Mast ? 1f : 0f;
                Vector3 C(float x, float y, float lift = 0f) => ctr + right * x + up * y + nf * lift;
                b.K = Vector4.zero; b.X = new Vector4(0f, 0f, 0f, mast); b.R0 = b.R1 = b.R2 = Vector4.zero;
                if (s.Mast)   // the mast: a thin dark post behind the panel, ground to its middle
                {
                    var mc = new Color(0.16f, 0.12f, 0.1f); float x = 0.22f;
                    var back = ctr - nf * 0.35f; var foot = new Vector3(back.x, s.MastFoot, back.z);
                    b.Nrm = s.N; b.Quad(foot - right * x, foot + right * x, back + right * x, back - right * x, mc, 0.95f);
                    b.Nrm = right; b.Quad(foot - s.N * x, foot + s.N * x, back + s.N * x, back - s.N * x, mc, 0.95f);
                    b.Nrm = nf;
                }
                float ink = LookProfile.AdRead ? ScreenInkRead : 0.14f;   // P3: a heavier ink frame round the screen
                b.Quad(C(-hw - ink, -hh - ink, -0.03f), C(hw + ink, -hh - ink, -0.03f), C(hw + ink, hh + ink, -0.03f), C(-hw - ink, hh + ink, -0.03f), new Color(0.05f, 0.04f, 0.035f), 0.95f);   // the ink edge
                b.Quad(C(-hw, -hh), C(hw, -hh), C(hw, hh), C(-hw, hh), new Color(0.09f, 0.06f, 0.04f), 0.92f);                                                                                  // the glass
                b.Quad(C(-hw, -hh, 0.04f), C(hw, -hh, 0.04f), C(hw, -hh + fw, 0.04f), C(-hw, -hh + fw, 0.04f), col, 0.95f);                                                                    // the frame
                b.Quad(C(-hw, hh - fw, 0.04f), C(hw, hh - fw, 0.04f), C(hw, hh, 0.04f), C(-hw, hh, 0.04f), col, 0.95f);
                b.Quad(C(-hw, -hh, 0.04f), C(-hw + fw, -hh, 0.04f), C(-hw + fw, hh, 0.04f), C(-hw, hh, 0.04f), col, 0.95f);
                b.Quad(C(hw - fw, -hh, 0.04f), C(hw, -hh, 0.04f), C(hw, hh, 0.04f), C(hw - fw, hh, 0.04f), col, 0.95f);
                // the layout, bottom up (the TopDown lens sees a tall screen's lower metres only): the word band, the picture over it, the vertical word in
                // what is left when that is 1.5 m or more (else the picture takes it)
                float iw = s.W - fw * 3f, top = hh - fw * 1.5f, bottom = -hh + fw * 1.5f, bandH = Mathf.Clamp(s.H * 0.12f, 1.2f, 2.4f);
                float room = top - bottom - bandH - fw, picH = Mathf.Min(room, iw / MinPicAspect);
                if (room - picH < 1.5f + fw) picH = room;
                float picY = bottom + bandH + fw, aspect = iw / Mathf.Max(picH, 0.1f);
                var pics = PicsOf(s.Look);
                b.K = new Vector4(1f, Phase(s.Look), Period(s.Look), PicsPerScreen);
                b.R0 = AtlasRect(refs, ScreenPics[pics[0]], aspect); b.R1 = AtlasRect(refs, ScreenPics[pics[1]], aspect); b.R2 = AtlasRect(refs, ScreenPics[pics[2]], aspect);
                b.X = new Vector4(0f, 0f, aspect, mast);
                b.Quad(C(-iw * 0.5f, picY, 0.03f), C(iw * 0.5f, picY, 0.03f), C(iw * 0.5f, picY + picH, 0.03f), C(-iw * 0.5f, picY + picH, 0.03f), Color.white, 1f, true);
                b.K = Vector4.zero; b.R0 = b.R1 = b.R2 = Vector4.zero; b.X = new Vector4(0f, 0f, 0f, mast);
                b.Quad(C(-iw * 0.5f, bottom, 0.02f), C(iw * 0.5f, bottom, 0.02f), C(iw * 0.5f, bottom + bandH, 0.02f), C(-iw * 0.5f, bottom + bandH, 0.02f), alt, 0.55f);   // the band's field
                int wi = WordOf(font, s.Look);
                if (wi >= 0 && font != null)
                {
                    var w = font.Words[wi];
                    float midY = picY + picH + fw, midH = top - midY;
                    if (midH >= 1.5f) SayScreen(b, font, w.Zh, C(0f, midY + midH * 0.5f, 0.06f), right, up, nf, iw * 0.8f, midH, true, Color.Lerp(col, AdWhite, 0.6f), Vector3.zero, 0f);
                    // the band word, twice one band apart: the shader slides it along `right` and clips it to the band (uv5 = right, band width)
                    var bandLeft = C(-iw * 0.5f, bottom + bandH * 0.5f, 0.06f);
                    b.K = new Vector4(2f, 0f, 0f, 0f); b.X = new Vector4(right.x, right.z, iw, mast);
                    for (int copy = 0; copy < 2; copy++)
                        SayScreen(b, font, w.En, C(-iw * 0.5f + iw * 0.5f + copy * iw, bottom + bandH * 0.5f, 0.06f), right, up, nf, iw * 0.86f, bandH * 0.6f, false, AdWhite, bandLeft, iw);
                    b.K = Vector4.zero; b.X = Vector4.zero;
                }
            }
            return b.ToMesh("uc landmark screens");
        }

        // ---- change 6: ad masts along the crew routes

        /// The crew streets (x, z), drop point to objective, each an axis-aligned run along a street's centre line (A2, street logic): the Liberation spine (z 205, the deck's street),
        /// the Uplink drop street (z 418) and the avenue (x 450, x440's centre) north to the plaza.
        public static readonly Vector2[][] Routes =
        {
            new[] { new Vector2(60f, 205f), new Vector2(430f, 205f) },
            new[] { new Vector2(14f, 418f), new Vector2(430f, 418f) },
            new[] { new Vector2(450f, 408f), new Vector2(450f, 150f) },
        };
        /// At most this many masts a route (A2: a cap per route, not one for the map).
        public const int MaxRouteMasts = 3;
        /// A route mast: RouteMastW by RouteMastH, its bottom RouteMastLow (the 11 m clearance) over the street, RouteMastGap from any other mast and RouteWallGap from a wall screen, its footing on a kerb
        /// (KerbOff m off the street's centre line, a 20 m street's edge), facing back along the street toward the crew coming in.
        public const float RouteMastW = 3.6f, RouteMastH = 5f, RouteMastLow = 11f, RouteMastGap = 70f, RouteWallGap = 30f, RouteStep = 12f;
        /// Metres off each route's centre line to the footing (fix pass: outside the 16 m fight lane): the spine's and the insertion street's 5 m kerb strips (12.5), the avenue's plaza edge (13).
        public static readonly float[] KerbOff = { 12.5f, 12.5f, 13f };

        static void RouteMasts(District d, List<Screen> list)
        {
            var g = d.Grid; bool lib = LiberationRing(d.Level, out var lc, out float lr), term = TerminalZone(d.Level, out var tc, out float tr);
            int look0 = MaxStreetScreens + MaxMarketScreens, n = 0;
            for (int ri = 0; ri < Routes.Length; ri++)
            {
                var route = Routes[ri]; var a = route[0]; var dir = route[route.Length - 1] - a; float len = dir.magnitude; dir /= len; var perp = new Vector2(-dir.y, dir.x);
                for (int k = 0; k < MaxRouteMasts; k++)
                {
                    float centre = len * (2 * k + 1) / (2f * MaxRouteMasts); bool placed = false;
                    for (int j = 0; j < 13 && !placed; j++)   // the target first, then 6 m steps either way
                    {
                        float t = centre + ((j + 1) / 2) * 6f * (j % 2 == 1 ? 1 : -1);
                        if (t < 8f || t > len - 8f) continue;
                        for (int sd = 0; sd < 2 && !placed; sd++)
                        {
                            int side = ((k + sd) & 1) == 0 ? 1 : -1;
                            var q = a + dir * t + perp * (side * KerbOff[ri]); int x = Mathf.FloorToInt(q.x), z = Mathf.FloorToInt(q.y);
                            var at = new Vector2(x + 0.5f, z + 0.5f);
                            if (lib && Vector2.Distance(at, lc) < lr + RingMargin) continue;
                            if (term && Vector2.Distance(at, tc) < tr + ZoneMargin + 5f) continue;
                            bool far = true; foreach (var o in list) if (Vector2.Distance(at, new Vector2(o.Pos.x, o.Pos.z)) < (o.Mast ? RouteMastGap : RouteWallGap)) { far = false; break; }
                            if (!far || !MastSpot(g, x, z, out int gy, MastAir)) continue;
                            var face = new Vector3(-dir.x, 0f, -dir.y);   // back along the street, toward the crew coming in
                            list.Add(new Screen { Pos = new Vector3(at.x, gy + RouteMastLow + RouteMastH * 0.5f, at.y), N = face, W = RouteMastW, H = RouteMastH, Chunk = 0, Mast = true, MastFoot = gy, Route = true, RouteIx = ri, Look = look0 + n, Cant = MastCant });
                            n++; placed = true;
                        }
                    }
                }
            }
        }

        // ---- change 7: wet-street sources (HlNightPools reads them under `look washsrc`)

        /// The street projectors' red feet and the screens' spill, rebuilt with each mount; WetVersion moves when they change.
        public static readonly List<HlNightPools.Src> WetSources = new List<HlNightPools.Src>();
        public static int WetVersion;

        static void ClearWet() { if (WetSources.Count > 0) { WetSources.Clear(); WetVersion++; } }

        static void FillWet(District d, List<Holo> holos, List<Screen> screens)
        {
            WetSources.Clear();
            foreach (var h in holos) WetSources.Add(new HlNightPools.Src { Foot = h.Foot + Vector3.up * 0.05f, H = WashH, W = WashW, C = WashRed, Wt = WashWt });
            var g = d.Grid;
            foreach (var s in screens)
            {
                var p = (s.Mast ? new Vector3(s.Pos.x, s.MastFoot, s.Pos.z) : s.Pos) + s.N * 2.5f;
                int x = Mathf.FloorToInt(p.x), z = Mathf.FloorToInt(p.z), y = Mathf.Clamp(Mathf.FloorToInt(s.Pos.y - s.H * 0.5f), 1, g.H - 1);
                if (!g.InBounds(x, 0, z)) continue;
                while (y > 0 && g.Get(x, y - 1, z) == 0) y--;
                float bottom = s.Pos.y - s.H * 0.5f;
                WetSources.Add(new HlNightPools.Src { Foot = new Vector3(p.x, y + 0.05f, p.z), H = Mathf.Clamp(bottom - y + s.H * 0.3f, 3f, 9f), W = Mathf.Clamp(s.W * 0.12f, 0.4f, 0.8f), C = AdSpill(s.Look, 0f, false, false), Wt = s.W * s.H * 0.6f, Ad = s.Look + 1 });
            }
            WetVersion++;
        }
    }
}
