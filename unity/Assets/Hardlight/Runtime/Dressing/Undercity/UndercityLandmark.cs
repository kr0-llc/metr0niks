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
    //   The screens: tall vertical megacorp ad screens (warm frames, never State red) on megablock faces along the x 440 street, and a small
    //   cluster of shorter ones round the market square (140, 205). One mesh, one draw. A screen hides when the chunk it hangs on falls or is gone.
    //
    // The text is placeholder: the State slogan is SignWords' own "UNITY IS MANDATORY"; the screens take words of the sign font by kind
    // (ScreenWords). The lore-writer's lines replace them in HoloSlogan and ScreenWords.
    //
    // Holograms and ads pass (tech-artist build 2026-11-30, feedback/synthetic/tech-artist/2026-11-30-undercity-holograms-ads.md; kr0 approved changes
    // 1 to 4 and 6 to 8, each behind its LookProfile switch): street projectors the TopDown camera sees (UndercityLandmark.Holos.cs, `look ucholos`), the
    // canon hologram look (`look holocanon`), the megacorp pictures on the screens with cycling and a scrolling word band (UndercityLandmark.Screens.cs,
    // shader Hardlight/Screen; `look adpics`, `look admotion`, `look adpirate` off by default), screens canted toward the street and ad masts along the
    // crew routes (`look adface`), the wet-street sources of both (WetSources, `look washsrc`) and the near-lens wire fade (`look linenear`). The frames
    // keep the warm pair until kr0 rules on change 5 (the megacorp colour pair).
    public static partial class UndercityLandmark
    {
        /// Look switch (a test or the tuning console may turn it off): the hologram and the screens.
        public static bool On = true;

        // ---- the hologram
        /// The figure's base centre (world metres: x, y up, z). Wave 1 leftovers (kr0 2026-12-01: ads and signs belong to a wall or a footing, none floats): the plinth stands on the
        /// podium slab (HoloFootY, PodY + 1) at the plaza's west edge, 100 m west of the Uplink ring's centre (672, 262) and outside its 55 m disc, and the figure faces east, toward the plaza
        /// it serves (HoloFace; the old figure turned to every camera, hung 32 m over the terminal and read as a free-floating sign). Nothing reads the Uplink node, the terminal, the mission
        /// or its state; it is built whenever the district is the Undercity and HoloSiteOk finds the slab under it and air round its plane.
        public const float HoloFootY = 21f, HoloPlinthY0 = 2f;
        public static readonly Vector3 HoloAt = new Vector3(572f, HoloFootY - HoloPlinthY0 * HoloScale, 262f);
        /// The way the figure's front looks (world, flat): west, down the approach street it serves (kr0 2026-12-01 round 3). It does not turn.
        public static readonly Vector3 HoloFace = Vector3.left;
        /// The mesh is built 80 m tall and drawn HoloScale times larger: 160 m tall, 112 m across, so it stands over the skyline.
        public const float HoloHeight = 80f, HoloWidth = 66f, HoloScale = 2f;
        /// The dim: full strength past 60 m from the camera, DimMin of it inside 24 m (the shader's _DimFar, _DimNear, _DimMin).
        public const float DimNear = 24f, DimFar = 60f, DimMin = 0.07f;
        /// Placeholder slogan, SignWords "unity-mandatory" (State plates only).
        public const string HoloSlogan = "UNITY IS MANDATORY";

        /// The head's two layers (HlHolo, uv2.x): the State's eye and the Krew's slashed 0, which the takeover swaps (GDD-D269). KrewPink is the canon #ff4f9a.
        public const float FigRoleEye = 1f, FigRoleZero = 2f;
        public static readonly Color KrewPink = HlPalette.Hex("ff4f9a");
        public static readonly Color StateRed = HlPalette.Hex("d4283c"), StateRedDeep = HlPalette.Hex("8e1830"), StateWhite = HlPalette.Hex("f4eeea");

        // ---- the screens
        /// The screens' warm palette (no pink, magenta or cyan: those are the Krew's): sodium amber, sodium orange, warm white.
        public static readonly Color AdAmber = HlPalette.Hex("ffc35a"), AdOrange = HlPalette.Hex("e8862a"), AdWhite = HlPalette.Hex("fff0d4");
        /// How far a wall screen stands off its wall (m).
        public const float Proud = 0.5f;
        /// The market square's centre: the Liberation ring's centre (160, 205) and the middle of its 48 m plaza.
        public static readonly Vector2 MarketAt = new Vector2(160f, 205f);

        /// One screen: its centre, the outward normal of the wall it hangs on, its size and the chunk it rides.
        public struct Screen
        {
            public Vector3 Pos, N; public float W, H; public int Chunk; public bool Market; public int Look; public bool Mast; public float MastFoot;
            /// Change 6 (`look adface`): degrees the face turns about its bottom edge, positive toward the street (a wall screen looks down at it), negative back
            /// (a mast's face looks up at the high camera). Route: an ad mast along a crew route (not the market's).
            public float Cant; public bool Route; public int RouteIx;
            /// The site's faction (ext.ads `fac`): State sites show State faces, corp sites megacorp ones.
            public bool State;
            /// The Neon ad kit piece (NeonAdKit ids) this screen's steel frame is, or null for the plain painted frame (a test's hand-made screen).
            public string Piece;
            /// A corner wrap in kit mode (3b-2): wing A carries the rigid kit corner piece and the wrap's Dir 4..7; wing B is Shared (its picture is drawn, its frame is wing A's).
            public int Corner; public bool Shared;
            /// 3b-2: the box's index in its group (0 for a single board or a group's first, whose 8 to 14 m bottom rule holds) and how far (m) it stands off the wall beyond the usual (a cluster's depth).
            public int Gi; public float Depth;
            /// 3b-2: a shopfront neon band piece: a flush lit frame in the faction colour, no picture, no steel frame, no takeover face.
            public bool Neon;
            /// 3b-2 visibility pass: the second face of a two-sided board (a blade or a mast board): the same look and takeover as its front, no frame of its own, no word band.
            public bool Back;
            /// A face of a blade (perpendicular to its wall, facing along the street): no wall stands directly behind it.
            public bool Blade;
        }

        /// Change 6: a wall screen's top juts at most MaxJut metres into the street (WallCant at most); masts lean back MastCant degrees.
        public const float MaxJut = 4f, WallCant = 12f, MastCant = -18f;

        /// The cant of a wall screen of height h (the jut rule).
        public static float WallCantFor(float h) => Mathf.Min(WallCant, Mathf.Asin(Mathf.Clamp01(MaxJut / Mathf.Max(h, 0.1f))) * Mathf.Rad2Deg);

        /// A screen's face frame: right along it, up its tilted height, n out of the face, and the centre of the face (it turns about its bottom edge).
        public static void Basis(in Screen s, out Vector3 right, out Vector3 up, out Vector3 n, out Vector3 centre)
        {
            right = SignGlyphs.RightOf(s.N);
            float a = s.Cant * Mathf.Deg2Rad, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
            up = Vector3.up * ca + s.N * sa; n = s.N * ca - Vector3.up * sa;
            centre = s.Pos - Vector3.up * (s.H * 0.5f) + up * (s.H * 0.5f);
        }

        /// The ad copy a screen's word band may carry (kr0 2026-12-07: a screen is an ad, not a shop's name; BEER on a megacorp face was wrong): offers and pitches of the sign font, never
        /// the name of a shop or a business (BEER, MECH FIX, GUESTHOUSE, NOODLE BAR and the rest stay on shop signs). CHEAP is flagged and used only when no other word is left.
        public static readonly string[] AdWords = { "BIG SALE", "EVERYTHING", "ALL NIGHT", "CHEERS", "CASH", "LOANS", "CHEAP" };

        /// The word index (into the font) a screen shows: the k-th screen takes the (k mod n)-th word of AdWords the font has, skipping flagged words.
        public static int WordOf(UcSignFont f, int k)
        {
            if (f == null || f.Count == 0) return -1;
            for (int pass = 0; pass < 2; pass++)
            {
                var ok = new List<int>();
                foreach (string en in AdWords)
                    for (int i = 0; i < f.Words.Count; i++)
                        if (f.Words[i].En == en && (pass == 1 || !f.Words[i].Flagged)) { ok.Add(i); break; }
                if (ok.Count > 0) return ok[k % ok.Count];
            }
            return -1;
        }

        // ---- the plan: where the screens go (pure, from the grid)

        /// The screens of a district, in the file's order (7b of the ads takeover, slice 2): the map's hand-placed sites (`ext.ads` of the map the district was built from, UndercityAdSites),
        /// as UndercityAdScreens gives them. There is no search of the grid any more: placement is the map's. Empty off the Undercity and for a map with no sites (First Light's
        /// crop carries its own). face (null: LookProfile.AdFace) cants the wall screens toward the street and leans the masts back; false leaves every face flat.
        public static List<Screen> PlanScreens(District d, bool? face = null)
        {
            if (d == null || d.Level == null || d.Level.Profile != ProfileId.Undercity || d.Grid == null) return new List<Screen>();
            string map = d.Level.MapName;
            if (string.IsNullOrEmpty(map) || !Hardlight.Gen.Maps.AuthoredMap.Has(map)) return new List<Screen>();
            bool cant = face ?? LookProfile.AdFace;
            var list = UndercityAdScreens.Plan(d, UndercityAdSites.Ads(UndercityAdSites.Read(Hardlight.Gen.Maps.AuthoredMap.LoadCached(map))));
            if (!cant) for (int i = 0; i < list.Count; i++) { var s = list[i]; s.Cant = 0f; list[i] = s; }
            return list;
        }


        // ---- the rim: a faint red edge on the roofs that face the plaza (the chase camera looks down 40 degrees and never sees the figure, so
        // the roofs it can see carry its colour): a thin bar along the east edge of a tall roof, where the roof drops away to the east.
        public struct Rim { public Vector3 Pos; public float Len; }
        public const int MaxRims = 90; public const float RimMinTop = 26f, RimDrop = 8f, RimMaxX = 520f, RimLen = 8f;

        public static List<Rim> PlanRims(District d)
        {
            var list = new List<Rim>();
            if (d == null || d.Level == null || d.Level.Profile != ProfileId.Undercity || d.Grid == null) return list;
            var g = d.Grid; int xMax = Mathf.Min(g.W - 2, (int)RimMaxX);
            var cand = new List<Rim>();
            for (int z = 12; z < g.D - 12; z += 8)
            {
                int prev = Top(g, 8, z);
                for (int x = 9; x < xMax; x++)
                {
                    int t = Top(g, x, z);
                    if (prev >= RimMinTop && prev - t >= RimDrop && Top(g, x - 1, z + 4) >= RimMinTop - 2)
                        cand.Add(new Rim { Pos = new Vector3(x, prev, z + RimLen * 0.5f), Len = RimLen });
                    prev = t;
                }
            }
            int step = Mathf.Max(1, cand.Count / MaxRims);
            for (int i = 0; i < cand.Count && list.Count < MaxRims; i += step) list.Add(cand[i]);
            return list;
        }

        // The y of the first empty cell over the highest solid one in column (x, z).
        static int Top(VoxelGrid g, int x, int z) { for (int y = g.H - 1; y > 0; y--) if (g.Get(x, y, z) != 0) return y + 1; return 0; }

        // ---- the meshes

        // A mesh builder with the Holo shader's vertex contract: colour (linear, alpha = how solid), uv1 = (opacity, scanline strength, rim, height up the
        // figure 0..1), uv2 = (pivot xyz, 1 for a street projector, which the shader turns to the camera; 0 for the rest). A street figure is built in
        // local metres round its pivot: S scales the figure's own units, Y0 is the figure height that sits at Lift metres over the pivot.
        sealed class Mb
        {
            public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>(); public readonly List<Color> C = new List<Color>();
            public readonly List<Vector4> U1 = new List<Vector4>(), U2 = new List<Vector4>(); public readonly List<int> T = new List<int>();
            public Vector3 Nrm = Vector3.back; public float Op = 1f, Scan = 1f, Rim;   // Rim 1: the outer rays and outline, which flicker slowly (the core stays opaque); 2: a projector's light
            public float S = 1f, Y0, Lift, H0 = 2f, H1 = 82f; public bool Fig, Plaza; public Vector4 Piv;   // Fig: the height share comes from the figure's own y (H0 to H1)
            static Color Lin(Color c, float a) { var l = c.linear; l.a = a; return l; }
            public int Add(Vector3 p, Color c, float a)
            {
                float hf = Fig ? Mathf.Clamp01((p.y - H0) / (H1 - H0)) : 1f;
                if (S != 1f || Y0 != 0f || Lift != 0f) p = new Vector3(p.x * S, (p.y - Y0) * S + Lift, p.z * S);
                V.Add(p); N.Add(Nrm); C.Add(Lin(c, a)); U1.Add(new Vector4(Op, Scan, Rim, hf)); U2.Add(Piv); return V.Count - 1;
            }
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
            // the band between a grown outline and the bare one (the same point count, in the same order)
            public void Band(IList<Vector3> outer, IList<Vector3> inner, Color col, float al)
            {
                for (int i = 0; i < outer.Count; i++) { int j = (i + 1) % outer.Count; Quad(outer[i], outer[j], inner[j], inner[i], col, al); }
            }
            public Mesh ToMesh(string name)
            {
                var m = new Mesh { name = name };
                if (V.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                m.SetVertices(V); m.SetNormals(N); m.SetColors(C); m.SetUVs(1, U1); m.SetUVs(2, U2); m.SetTriangles(T, 0);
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
        // A thick stroke from a to b (width w), as its four corners.
        static List<Vector3> StrokePoly(Vector3 a, Vector3 c, float w)
        {
            var d = (c - a).normalized; var p = new Vector3(-d.y, d.x, 0f) * (w * 0.5f);
            return new List<Vector3> { a - p, a + p, c + p, c - p };
        }
        static Vector3 Mid(IList<Vector3> l) { var s = Vector3.zero; foreach (var p in l) s += p; return s / l.Count; }

        /// The State figure, local metres: x across (centre 0), y up from 0 to HoloHeight, viewed from -z (right is +x). Red and white only.
        /// ring (the canon look, `look holocanon`): the white outline is a band round each shape over a see-through fill, not a solid white shape under it.
        public static Mesh HologramMesh(UcSignFont font, bool ring = false)
        {
            var b = new Mb { Nrm = Vector3.back, Op = 1f, Scan = 0.35f, Fig = true, H0 = 2f, H1 = 82f, Plaza = true };   // Plaza: the head's two takeover layers (the street projectors stay State only)
            // flat graphic shapes, hard edges: a white outline pass (every shape grown by Edge) under the red and white fill, so the
            // silhouette reads at 300 m and the edge is the brightest line (the shader lifts it past the bloom threshold at night)
            if (!ring) Figure(b, Edge, true, false);
            Figure(b, 0f, false, false);
            // the plinth under the figure and the slogan on it
            b.Rim = 0f;
            b.Quad(P(-24f, 14f), P(24f, 14f), P(24f, 2f), P(-24f, 2f), StateRedDeep, 1f);
            b.Quad(P(-24f, 15.4f), P(24f, 15.4f), P(24f, 14.2f), P(-24f, 14.2f), StateWhite, 1f);
            if (font != null) SayInto(b, font, HoloSlogan, P(0f, 8f), Vector3.right, Vector3.up, Vector3.back, 44f, 7.2f, false, StateWhite);
            if (ring) Figure(b, Edge, true, true);
            return b.ToMesh("uc landmark hologram");
        }

        /// True when the figure stands whole: the plinth on the podium slab (solid under every 2 m of its width, level at HoloFootY) and air over the slab across the figure's plane (its full width, a
        /// 4 m thick slab of cells, from the foot up to the top of the grid), so no tower cuts it and nothing hides under it. Pure, on the grid.
        public static bool HoloSiteOk(District d)
        {
            if (d == null || d.Level == null || d.Level.Profile != ProfileId.Undercity || d.Grid == null) return false;
            var g = d.Grid; var side = new Vector3(-HoloFace.z, 0f, HoloFace.x);   // along the plane
            int foot = Mathf.RoundToInt(HoloFootY);
            float plinthHalf = 24f * HoloScale, wide = (HoloWidth + 6f) * HoloScale * 0.5f;
            for (float u = -wide; u <= wide + 0.01f; u += 2f)
                for (float t = -2f; t <= 2f; t += 1f)
                {
                    var p = HoloAt + side * u + HoloFace * t; int x = Mathf.FloorToInt(p.x), z = Mathf.FloorToInt(p.z);
                    if (!g.InBounds(x, 0, z)) return false;
                    if (Mathf.Abs(u) <= plinthHalf && (g.Get(x, foot - 1, z) == 0 || ColTop(g, x, z) != foot)) return false;   // the plinth rests on the slab
                    for (int y = foot; y < g.H; y++) if (g.Get(x, y, z) != 0) return false;                                   // the plane is clear to the sky
                }
            return true;
        }

        /// The landmark's light, for the reflection system (S3: a red wash on walls and wet streets toward the plaza, a faint red sky glow): its
        /// centre, reach and colour, set when the figure is mounted and cleared when it is not. View only; nothing in the sim reads it.
        public static bool Enabled; public static Vector3 LightPos = HoloAt + Vector3.up * (HoloHeight * HoloScale * 0.5f); public static Color LightColor = StateRed; public const float LightRange = 160f;

        /// The outline pass grows every shape by this many local metres (the figure is drawn at HoloScale times its local size).
        public const float Edge = 1.0f;

        // One pass of the figure. Fill (outline false): the shapes in red and white. Outline: every shape grown by g in white, as a solid shape (ring
        // false, drawn under the fill) or as the band between the grown and the bare shape (ring true, drawn over a see-through fill).
        static void Figure(Mb b, float g, bool outline, bool ring)
        {
            void Put(System.Func<float, List<Vector3>> shape, Color c, float rim)
            {
                b.Rim = rim;
                if (!outline) { var bare = shape(0f); b.Fan(Mid(bare), bare, c, 1f); return; }
                var grown = shape(g);
                if (ring) b.Band(grown, shape(0f), StateWhite, 1f); else b.Fan(Mid(grown), grown, StateWhite, 1f);
            }
            float edgeRim = outline ? 1f : 0f;
            const float cx = 0f, headY = 57f, shY = 47f;
            // the sunburst behind: 12 hard wedges, red and deep red; its tips flicker with the outline (Rim)
            for (int i = 0; i < 24; i += 2)
            {
                float a0 = i * Mathf.PI * 2f / 24f, a1 = (i + 1) * Mathf.PI * 2f / 24f, r0 = 12f;
                Put(e => new List<Vector3> { P(cx + Mathf.Cos(a0) * r0, headY + Mathf.Sin(a0) * r0), P(cx + Mathf.Cos(a1) * r0, headY + Mathf.Sin(a1) * r0),
                                             P(cx + Mathf.Cos(a1) * (30f + e), headY + Mathf.Sin(a1) * (30f + e)), P(cx + Mathf.Cos(a0) * (30f + e), headY + Mathf.Sin(a0) * (30f + e)) },
                    (i & 2) == 0 ? StateRedDeep : StateRed, 1f);
            }
            // the body: a broad red tunic, a white sash across it
            Put(e => new List<Vector3> { P(-12f - e, shY + e), P(12f + e, shY + e), P(7.5f + e, 15f - e), P(-7.5f - e, 15f - e) }, StateRed, edgeRim);
            b.Rim = 0f;
            if (!outline) b.Quad(P(-12f, shY), P(-5f, shY), P(9f, 15f), P(2f, 15f), StateWhite, 1f);
            // a neck, then a blank white head with one eye (the State's eye banner: a red almond, a white iris, a red pupil); no face
            Put(e => new List<Vector3> { P(-3f - e, shY), P(3f + e, shY), P(3f + e, headY - 4f), P(-3f - e, headY - 4f) }, StateWhite, edgeRim);
            Put(e => Circle(cx, headY, 7f + e, 32), StateWhite, edgeRim);
            if (!outline)
            {
                b.Rim = 0f; if (b.Plaza) b.Piv = new Vector4(FigRoleEye, HoloAt.x, HoloAt.z, 0f);   // the eye is the takeover's first layer (HlHolo: it tears and gives way to the slashed 0)
                var eye = new List<Vector3>();
                for (int i = 0; i < 24; i++) { float t = i * Mathf.PI * 2f / 24f, x = Mathf.Cos(t) * 5.2f, y = Mathf.Sin(t) * 2.4f * (1f - Mathf.Abs(Mathf.Cos(t)) * 0.35f); eye.Add(P(cx + x, headY + y)); }
                b.Fan(P(cx, headY), eye, StateRed, 1f);
                b.Fan(P(cx, headY), Circle(cx, headY, 1.7f, 16), StateWhite, 1f);
                b.Fan(P(cx, headY), Circle(cx, headY, 0.8f, 12), StateRed, 1f);
                // the second layer: the Krew's slashed 0 in pink, hidden (alpha 0) until the takeover's front reaches the figure
                if (b.Plaza)
                {
                b.Piv = new Vector4(FigRoleZero, HoloAt.x, HoloAt.z, 0f); b.Rim = 1f;
                var outer = new List<Vector3>(); var inner = new List<Vector3>();
                for (int i = 0; i < 24; i++) { float t = i * Mathf.PI * 2f / 24f; outer.Add(P(cx + Mathf.Cos(t) * 4.4f, headY + Mathf.Sin(t) * 5.6f)); inner.Add(P(cx + Mathf.Cos(t) * 2.9f, headY + Mathf.Sin(t) * 4.1f)); }
                b.Band(outer, inner, KrewPink, 1f);
                b.Quad(P(cx - 4.2f, headY - 4.6f), P(cx - 2.9f, headY - 5.2f), P(cx + 4.2f, headY + 4.6f), P(cx + 2.9f, headY + 5.2f), KrewPink, 1f);
                b.Piv = Vector4.zero; b.Rim = 0f;
                }
            }
            // both arms up in a wide V, hands open: a thick red sleeve, a white hand
            for (int s = -1; s <= 1; s += 2)
            {
                int side = s;
                Put(e => StrokePoly(P(side * 10f, shY - 2f), P(side * 22f, 72f), 7f + 2f * e), StateRed, edgeRim);
                Put(e => Circle(side * 23f, 74.5f, 4.4f + e, 16), StateWhite, edgeRim);
            }
            // the star between the hands: five points, white, a red core
            Put(e => { var star = new List<Vector3>(); for (int i = 0; i < 10; i++) { float a = Mathf.PI * 0.5f + i * Mathf.PI / 5f, r = (i % 2 == 0 ? 9.5f : 4f) + e; star.Add(P(cx + Mathf.Cos(a) * r, 72.5f + Mathf.Sin(a) * r)); } return star; }, StateWhite, edgeRim);
            b.Rim = 0f;
            if (!outline) b.Fan(P(cx, 72.5f), Circle(cx, 72.5f, 2.6f, 12), StateRed, 1f);
        }

        // Text through the sign font's glyphs into the builder (the dressing's own glyph code, so the lettering matches every other sign).
        static int SayInto(Mb b, UcSignFont font, string s, Vector3 centre, Vector3 right, Vector3 up, Vector3 n, float w, float h, bool vertical, Color col)
        {
            var m = new HlDressing.MeshB();
            int k = SignGlyphs.Text(m, font, s, false, centre, right, up, n, w, h, vertical, col, 1f);
            for (int i = 0; i < m.V.Count; i++) { var save = b.Nrm; b.Nrm = n; int at = b.Add(m.V[i], Color.white, 1f); b.C[at] = m.C[i]; b.Nrm = save; }
            int i0 = b.V.Count - m.V.Count;
            foreach (int t in m.T) b.T.Add(i0 + t);
            return k;
        }

        /// The screens' mesh in world metres for Hardlight/Holo (`look adpics off`): a dark glass panel, a bright frame, a colour field and the ad's word
        /// in the screen's colour, each screen on its canted face (Basis).
        public static Mesh ScreensMesh(List<Screen> screens, UcSignFont font, System.Func<int, bool> shown = null, List<Rim> rims = null)
        {
            var b = new Mb { Scan = 0.7f };
            if (rims != null)
                foreach (var r in rims)
                {
                    b.Op = 1f; b.Scan = 0f; b.Nrm = Vector3.right; float z0 = r.Pos.z - r.Len * 0.5f, z1 = r.Pos.z + r.Len * 0.5f, x0 = r.Pos.x - 0.1f, x1 = r.Pos.x + 0.45f, y0 = r.Pos.y, y1 = r.Pos.y + 0.5f;
                    b.Quad(new Vector3(x1, y0, z0), new Vector3(x1, y0, z1), new Vector3(x1, y1, z1), new Vector3(x1, y1, z0), StateRed, 0.6f);   // the east face
                    b.Nrm = Vector3.up; b.Quad(new Vector3(x0, y1, z0), new Vector3(x1, y1, z0), new Vector3(x1, y1, z1), new Vector3(x0, y1, z1), StateRed, 0.6f);   // the top
                }
            for (int k = 0; k < screens.Count; k++)
            {
                if (shown != null && !shown(k)) continue;
                var s = screens[k];
                Basis(s, out var right, out var up, out var nf, out var ctr); b.Nrm = nf;
                var first = (s.Look & 1) == 0; var col = first ? AdAmber : AdOrange; var alt = first ? AdOrange : AdAmber;
                float hw = s.W * 0.5f, hh = s.H * 0.5f, fw = Mathf.Max(0.18f, s.W * 0.05f);
                Vector3 C(float x, float y, float lift = 0f) => ctr + right * x + up * y + nf * lift;
                if (s.Mast)   // the mast: a thin dark post behind the panel, ground to its middle
                {
                    b.Op = 1f; b.Scan = 0f; var mc = new Color(0.16f, 0.12f, 0.1f); float x = 0.22f;
                    var back = ctr - nf * 0.35f; var foot = new Vector3(back.x, s.MastFoot, back.z); var topP = back;
                    b.Nrm = s.N; b.Quad(foot - right * x, foot + right * x, topP + right * x, topP - right * x, mc, 0.95f);
                    var r2 = s.N; b.Nrm = right; b.Quad(foot - r2 * x, foot + r2 * x, topP + r2 * x, topP - r2 * x, mc, 0.95f);
                    b.Nrm = nf;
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
                    SayInto(b, font, w.Zh, C(0f, -hh + fw * 2f + fieldH + (s.H - fw * 5f - fieldH - dr * 2f - fw * 3f) * 0.5f, 0.06f), right, up, nf, s.W - fw * 6f, s.H - fw * 5f - fieldH - dr * 2f - fw * 3f, true, Color.Lerp(col, AdWhite, 0.6f));
                    SayInto(b, font, w.En, C(0f, -hh + fw * 2f + fieldH * 0.5f, 0.06f), right, up, nf, s.W - fw * 5f, fieldH * 0.55f, false, AdWhite);
                }
            }
            return b.ToMesh("uc landmark screens");
        }

        // ---- mounting

        public const string RootName = "uc landmark";
        static readonly int LineNearId = Shader.PropertyToID("_HlLineNear");

        /// Builds the hologram, the street projectors and the screens under parent (replacing any it built before); returns the root, or null when it is off or this is not the Undercity.
        public static GameObject Mount(Transform parent, District d)
        {
            Enabled = false;
            // every root built before goes (renamed first: a deferred Destroy leaves it findable this frame, and two look flips in one frame re-mount twice)
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var old = parent.GetChild(i); if (old.name != RootName) continue;
                old.name = RootName + " (gone)"; var w = old.GetComponent<LookWatch>(); if (w != null) w.enabled = false;
                if (Application.isPlaying) Object.Destroy(old.gameObject); else Object.DestroyImmediate(old.gameObject);
            }
            ClearWet(); Shader.SetGlobalFloat(LineNearId, 0f);
            if (!On || !LookProfile.Undercity || d == null || d.Level == null || d.Level.Profile != ProfileId.Undercity) return null;
            var sh = HlShaderRefs.Find("Hardlight/Holo");
            if (sh == null) { Debug.LogWarning("[Hardlight] shader 'Hardlight/Holo' is missing: the Undercity landmark is not drawn"); return null; }
            var font = UndercityPlan.Font;
            var root = new GameObject(RootName); root.transform.SetParent(parent, false);
            UndercityWayfinding.Clear(); UndercityWayfinding.Sync(d, parent);   // 7a/7b: the State's plates under the deck mount with the landmark, beside its root (the State view's own boot may never run in a scene)
            bool canon = LookProfile.HoloCanon;

            var holoMat = new Material(sh) { name = "uc holo landmark" }; holoMat.SetFloat("_Dim", 1f); holoMat.SetFloat("_DimNear", DimNear); holoMat.SetFloat("_DimFar", DimFar); holoMat.SetFloat("_DimMin", DimMin); holoMat.renderQueue = 2010; holoMat.SetFloat("_Rate", 0.3f); holoMat.SetFloat("_Base", 1.8f); holoMat.SetFloat("_WhiteBoost", 1.2f); holoMat.SetFloat("_Glow", 1.2f);
            Canon(holoMat, canon, LandmarkFine, LandmarkBaseFade, LandmarkGlitch); Cap(holoMat);
            Enabled = false;
            if (HoloSiteOk(d)) {
            var holo = new GameObject("hologram"); holo.transform.SetParent(root.transform, false); holo.transform.position = HoloAt; holo.transform.localScale = Vector3.one * HoloScale;
            holo.AddComponent<MeshFilter>().sharedMesh = HologramMesh(font, canon);
            Setup(holo.AddComponent<MeshRenderer>(), holoMat);
            holo.AddComponent<UndercityHologram>(); Enabled = true;
            }

            var holos = LookProfile.UcHolos ? PlanHolos(d) : new List<Holo>();
            if (holos.Count > 0)
            {
                var stMat = new Material(sh) { name = "uc holo street" }; stMat.renderQueue = 3005;
                stMat.SetFloat("_Dim", 1f); stMat.SetFloat("_DimNear", StreetDimNear); stMat.SetFloat("_DimFar", StreetDimFar); stMat.SetFloat("_DimMin", StreetDimMin); stMat.SetFloat("_MechDim", 1f);
                stMat.SetFloat("_Rate", 1.1f); stMat.SetFloat("_Base", 1.6f); stMat.SetFloat("_WhiteBoost", 1.0f); stMat.SetFloat("_Glow", 1.4f); stMat.SetFloat("_LeanMax", StreetLean); stMat.SetFloat("_LeanH", StreetLeanH);
                Canon(stMat, canon, StreetFine, StreetBaseFade, StreetGlitch); Cap(stMat);
                stMat.SetShaderPassEnabled("DepthOnly", false); stMat.SetShaderPassEnabled("DepthNormals", false);   // a see-through figure in front of a wall draws no ink edge
                var st = new GameObject("street holograms"); st.transform.SetParent(root.transform, false);
                st.AddComponent<MeshFilter>().sharedMesh = StreetHolosMesh(holos, canon);
                Setup(st.AddComponent<MeshRenderer>(), stMat);
            }

            var plan = PlanScreens(d); var rims = PlanRims(d);
            if (plan.Count > 0 || rims.Count > 0)
            {
                var scr = new GameObject("screens"); scr.transform.SetParent(root.transform, false);
                var mf = scr.AddComponent<MeshFilter>(); var refs = BoardRefs.Load(); var faces = LookProfile.AdPics ? ScreenFaces.Load() : null;
                var pics = faces != null ? ScreenMaterial(refs) : null;
                if (pics != null)
                {
                    mf.sharedMesh = ScreenPicsMesh(plan, font, faces, null, rims);
                    Setup(scr.AddComponent<MeshRenderer>(), pics);
                    var frames = MountFrames(root.transform, plan);   // 3b-1: the Neon kit's steel frames, one opaque draw (asserts the kit: no fallback)
                    scr.AddComponent<UndercityScreens>().Init(d, plan, font, mf, rims, faces, frames);
                    scr.AddComponent<KrewTakeoverView>().Init(plan);   // the Krew's hack on the screens, the plaza figure and the lamps (view only)
                }
                else
                {
                    var adMat = new Material(sh) { name = "uc holo screens" }; adMat.renderQueue = ScreenQueue; adMat.SetFloat("_Dim", 0f); adMat.SetFloat("_Rate", 0.3f); adMat.SetFloat("_Glow", 1.6f);
                    mf.sharedMesh = ScreensMesh(plan, font, null, rims);
                    Setup(scr.AddComponent<MeshRenderer>(), adMat);
                    scr.AddComponent<UndercityScreens>().Init(d, plan, font, mf, rims, null);
                }
            }
            FillWet(d, holos, plan);
            root.AddComponent<LookWatch>().Init(parent, d);
            Shader.SetGlobalFloat(LineNearId, LookProfile.LineNear ? 1f : 0f);
            return root;
        }

        /// The screens' steel frames (Neon ads slice 3b-1): the kit's pieces merged into one vertex-coloured mesh on a child of the root, lit as the Undercity's other vertex-colour meshes.
        /// NeonAdKit.Require throws NeonAdKit.MissingMessage when the kit is not baked: no null fallback.
        static NeonAdFrames MountFrames(Transform root, List<Screen> plan)
        {
            bool any = false; foreach (var s in plan) if (s.Piece != null) { any = true; break; }
            if (!any) return null;   // the A/B off switch (UndercityAdScreens.UseKit): the plain frames of before
            var frames = NeonAdFrames.Build(plan, NeonAdKit.Require());   // a plan with pieces means UseKit saw the kit
            var mat = new Material(HlPalette.Lit) { name = "uc neon ad frames" };
            mat.SetColor("_BaseColor", Color.white); mat.SetFloat("_UseVertexColor", 1f); mat.SetFloat("_WashScale", 0.6f);
            var go = new GameObject("neon ad frames"); go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = frames.Mesh;
            Setup(go.AddComponent<MeshRenderer>(), mat);
            return frames;
        }

        // The canon hologram floats (change 2): off is the old look exactly.
        static void Canon(Material m, bool on, float fine, float baseFade, float glitch)
        {
            m.SetFloat("_Canon", on ? 1f : 0f); m.SetFloat("_Glitch", on ? 1f : 0f); m.SetFloat("_CoreAlpha", CoreAlpha);
            m.SetFloat("_FineRate", fine); m.SetFloat("_FineDepth", 0.45f); m.SetFloat("_BaseFade", baseFade); m.SetFloat("_GlitchAmt", glitch);
        }

        /// P3 (`look holocap`, DP-20, TA-8): the core's peak (linear) under the night bloom's knee, and the strength inside the HUD strip box.
        public const float HoloCoreCap = 0.7f, HoloStripDim = 0.4f;
        static void Cap(Material m)
        {
            bool on = LookProfile.HoloCap;
            m.SetFloat("_CoreCap", on ? HoloCoreCap : 0f); m.SetFloat("_StripDim", on ? HoloStripDim : 0f);
        }

        /// Change 2: the canon core opacity; the landmark's fine lines (per metre), base fade and glitch jump (local metres, drawn HoloScale larger).
        public const float CoreAlpha = 0.62f, LandmarkFine = 0.6f, LandmarkBaseFade = 0.03f, LandmarkGlitch = 0.75f;

        static void Setup(MeshRenderer r, Material m)
        {
            r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }

        /// Re-mounts the landmark when a switch it builds from flips (LookProfile.HoloAdStamp, `look undercity`), and keeps the near-lens wire global
        /// (`look linenear`, HlNeon's _HlLineNear) in step. One per root; it unhooks itself when the root goes.
        public sealed class LookWatch : MonoBehaviour
        {
            Transform parent; District d; int stamp; bool undercity;
            public void Init(Transform p, District district) { parent = p; d = district; stamp = LookProfile.HoloAdStamp; undercity = LookProfile.Undercity; LookProfile.Changed += OnLook; }
            void OnLook()
            {
                if (this == null || !enabled || parent == null) { LookProfile.Changed -= OnLook; return; }
                Shader.SetGlobalFloat(LineNearId, LookProfile.LineNear ? 1f : 0f);
                if (LookProfile.HoloAdStamp == stamp && LookProfile.Undercity == undercity) return;
                LookProfile.Changed -= OnLook;
                Mount(parent, d);
            }
            void OnDestroy() { LookProfile.Changed -= OnLook; }
        }
    }

    /// Keeps the figure facing the plaza it serves (HoloFace; it no longer turns to the camera). No collider, no rule.
    public sealed class UndercityHologram : MonoBehaviour
    {
        void LateUpdate()
        {
            transform.rotation = Quaternion.LookRotation(-UndercityLandmark.HoloFace, Vector3.up);   // the mesh's front is -z: it looks along HoloFace
        }
    }

    /// Hides a screen when the chunk it hangs on falls or is gone (checked twice a second): its steel frame collapses in place (NeonAdFrames: no new mesh, no allocation) and the
    /// screen mesh is rebuilt without it. The mask is a bool a screen, sized once (the old 64-bit mask never hid a screen past index 63).
    public sealed class UndercityScreens : MonoBehaviour
    {
        District d; List<UndercityLandmark.Screen> plan; List<UndercityLandmark.Rim> rims; UcSignFont font; MeshFilter mf; ScreenFaces refs; bool[] up; NeonAdFrames frames; float next;

        public void Init(District district, List<UndercityLandmark.Screen> screens, UcSignFont f, MeshFilter filter, List<UndercityLandmark.Rim> rimList, ScreenFaces pictures, NeonAdFrames frameSet = null)
        { d = district; plan = screens; font = f; mf = filter; rims = rimList; refs = pictures; frames = frameSet; up = new bool[plan.Count]; for (int k = 0; k < up.Length; k++) up[k] = IsUp(k); }

        /// Whether screen k is shown now (its chunk stands or creaks, or it is on no chunk).
        public bool IsShown(int k) => up[k];

        bool IsUp(int k)
        {
            int id = plan[k].Chunk;
            return id <= 0 || id >= d.Chunks.Count || d.Chunks[id].State == ChunkState.Standing || d.Chunks[id].State == ChunkState.Creaking;
        }

        /// One check: moves the mask to the chunks' state; on a change, collapses or restores the frames and rebuilds the screen mesh. Returns whether anything changed
        /// (no change allocates nothing).
        public bool Tick()
        {
            bool any = false;
            for (int k = 0; k < up.Length; k++)
            {
                bool u = IsUp(k); if (u == up[k]) continue;
                up[k] = u; any = true; if (frames != null) frames.Set(k, u);
            }
            if (!any) return false;
            if (frames != null) frames.Apply();
            var old = mf.sharedMesh;
            System.Func<int, bool> keep = k => up[k];
            mf.sharedMesh = refs != null ? UndercityLandmark.ScreenPicsMesh(plan, font, refs, keep, rims) : UndercityLandmark.ScreensMesh(plan, font, keep, rims);
            if (old) { if (Application.isPlaying) Destroy(old); else DestroyImmediate(old); }
            return true;
        }

        void Update()
        {
            if (Time.time < next) return; next = Time.time + 0.5f;
            Tick();
        }
    }
}
