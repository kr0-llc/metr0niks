using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Dressing
{
    /// <summary>Undercity ads takeover, slice 2, sub-slice 7a: the wayfinding signs under the transit deck (kr0 2026-12-05: "the megablocks and the deck finally talk ... signs under the deck
    /// that tell you where the metro and the podium are"). One plate on a pillar's face every 48 m or less (the map's `sign` sites, ext.ads), the State's own: a gunmetal plate, a
    /// State red edge, the word in State white, Chinese over English, drawn with the sign font (UndercityPlan.Font, kind way). No pink, no cyan: this is the State's. One merged mesh in two
    /// draws (the plate and the lit words), no collider, no sim read, no rule; a plate hides when the pillar it hangs on falls. Mounted from UndercityStateView.Sync.</summary>
    public sealed class UndercityWayfinding : MonoBehaviour
    {
        public const string RootName = "uc-wayfinding";
        public static bool Enabled = true;
        public static UndercityWayfinding Instance { get; private set; }

        // the plate: State gunmetal with a State red edge, the words State white (art/bible.md State family; the palette of UndercityState)
        /// The route cue's chevrons: State street paint, the plates' off-white, lit (never crew cyan or pink: it is the street's, not a Netsight guide; review 2026-12-07).
        public static readonly Color Cue = HlPalette.Hex(UndercityState.Lens);
        public static readonly Color Plate = HlPalette.Hex(UndercityState.GunmetalLift), Deep = HlPalette.Hex(UndercityState.GunmetalDeep), Edge = HlPalette.Hex(UndercityState.State), Words = HlPalette.Hex(UndercityState.Lens);
        /// How far the plate stands off the pillar (m; under 8 m up a wall piece stays at 0.3 m or less proud, visual plan section 3), the red edge's width, the inner margin.
        public const float PierOut = 1f, WallOut = 0.05f;
        public const float Off = 0.02f, EdgeW = 0.1f, Pad = 0.12f;
        /// The plate's body, top down: the Chinese line takes 40 percent, the English line 26, the arrow 34 (slice 3a: every plate carries an arrow).
        public const float ZhShare = 0.40f, EnShare = 0.26f, ArrowShare = 0.34f;
        /// The route cue's chevrons: one every CueStep metres, CueDepth long, CueHalf wide each side, CueThick thick, a hair over the floor.
        public const float CueStep = 7f, CueDepth = 2.6f, CueHalf = 2.6f, CueThick = 0.9f, CueLift = 0.05f;

        public District Built { get; private set; }
        public int Draws { get; private set; }
        public int Triangles { get; private set; }
        public int SignCount => signs.Count;
        readonly List<AdSite> signs = new List<AdSite>();
        readonly List<WayCue> cues = new List<WayCue>();
        readonly List<int> chunks = new List<int>();
        readonly List<Mesh> meshes = new List<Mesh>();
        readonly List<Material> mats = new List<Material>();
        MeshFilter plateFilter, wordFilter; ulong shown = ~0UL; float next;
        UcSignFont font;

        sealed class Acc
        {
            public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>(); public readonly List<Color> C = new List<Color>(); public readonly List<int> T = new List<int>();
            public void Quad(Vector3 bl, Vector3 tl, Vector3 tr, Vector3 br, Vector3 n, Color c)
            {
                int i = V.Count; V.Add(bl); V.Add(tl); V.Add(tr); V.Add(br);
                for (int k = 0; k < 4; k++) { N.Add(n); C.Add(c); }
                T.Add(i); T.Add(i + 1); T.Add(i + 2); T.Add(i); T.Add(i + 2); T.Add(i + 3);   // clockwise from the front (n toward the viewer)
            }
            public Mesh ToMesh(string name)
            {
                var m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
                m.SetVertices(V); m.SetNormals(N); m.SetColors(C); m.SetTriangles(T, 0); m.RecalculateBounds(); return m;
            }
        }

        /// A plate's centre and its face frame: the viewer's right, up and the outward normal.
        public static void Frame(in AdSite s, out Vector3 centre, out Vector3 right, out Vector3 up, out Vector3 n)
        {
            n = new Vector3(UndercityAdSites.DX[s.Dir], 0f, UndercityAdSites.DZ[s.Dir]); right = SignGlyphs.RightOf(n); up = Vector3.up;
            centre = new Vector3(s.X, s.Y + UndercityAdSites.SignH * 0.5f, s.Z) + n * (s.Street == "avenue" ? PierOut : WallOut);   // a street plate hangs flush on its wall   // on the drawn pier's face: the kit pier is 4 m deep, the voxel pillar 2 (UndercityKitView, a straddle pier per pillar pair)
        }

        /// The meshes of a list of signs: the plates (lit) and the words (glow). A sign whose word the font lacks is left out; shown (null: all) hides plates by index.
        public static void Build(IList<AdSite> signs, UcSignFont f, System.Func<int, bool> shown, out Mesh plates, out Mesh words, out int drawn) => Build(signs, null, f, shown, out plates, out words, out drawn);

        /// As above, with the route cues' chevrons on the floor in the words' mesh (the lit draw).
        public static void Build(IList<AdSite> signs, IList<WayCue> cues, UcSignFont f, System.Func<int, bool> shown, out Mesh plates, out Mesh words, out int drawn)
        {
            var p = new Acc(); var w = new Acc(); drawn = 0;
            for (int k = 0; k < signs.Count; k++)
            {
                if (shown != null && !shown(k)) continue;
                var s = signs[k];
                if (!Find(f, s.Word, out var word)) continue;
                Frame(s, out var c, out var r, out var u, out var n);
                float hw = UndercityAdSites.SignW * 0.5f, hh = UndercityAdSites.SignH * 0.5f;
                Vector3 P(float x, float y, float lift) => c + r * x + u * y + n * lift;
                p.Quad(P(-hw, -hh, Off), P(-hw, hh, Off), P(hw, hh, Off), P(hw, -hh, Off), n, Lin(Deep));                                       // the back slab
                p.Quad(P(-hw + EdgeW, -hh + EdgeW, Off + 0.03f), P(-hw + EdgeW, hh - EdgeW, Off + 0.03f), P(hw - EdgeW, hh - EdgeW, Off + 0.03f), P(hw - EdgeW, -hh + EdgeW, Off + 0.03f), n, Lin(Plate));   // the plate
                p.Quad(P(-hw, hh - EdgeW, Off + 0.04f), P(-hw, hh, Off + 0.04f), P(hw, hh, Off + 0.04f), P(hw, hh - EdgeW, Off + 0.04f), n, Lin(Edge));               // the State red edge, along the top
                float inner = UndercityAdSites.SignW - 2f * (EdgeW + Pad), body = UndercityAdSites.SignH - 2f * (EdgeW + Pad);
                float avail = body - 2f * Pad, zh = avail * ZhShare, en = avail * EnShare, ar = avail * ArrowShare;
                float top = hh - EdgeW - Pad;   // the body's top edge, in plate metres up from the centre
                Glyphs(w, f, word.Zh, c + u * (top - zh * 0.5f) + n * (Off + 0.07f), r, u, n, inner, zh, Lin(Words));
                Glyphs(w, f, word.En, c + u * (top - zh - Pad - en * 0.5f) + n * (Off + 0.07f), r, u, n, inner, en, Lin(Words));
                ArrowGlyph(w, s.Arrow, c + u * (top - zh - Pad - en - Pad - ar * 0.5f) + n * (Off + 0.07f), r, u, n, inner, ar, Lin(Words));
                drawn++;
            }
            if (cues != null) foreach (var cue in cues) Chevrons(w, cue, Lin(Cue));
            plates = p.ToMesh("uc wayfinding plates"); words = w.ToMesh("uc wayfinding words");
        }

        /// The arrow of a plate (L, R or U as the viewer reads it) in a w by h field centred at centre: a shaft and a head, flat, as lit as the words.
        static void ArrowGlyph(Acc b, string arrow, Vector3 centre, Vector3 right, Vector3 up, Vector3 n, float w, float h, Color col)
        {
            // drawn as an arrow to the right in a box of 2 by 1 units (shaft x -1..0.1, head to x 1), turned to the arrow's angle: R 0, UR 45, U 90, UL 135, L 180, DL 225, DR 315 degrees
            float deg = arrow == "U" ? 90f : arrow == "UR" ? 45f : arrow == "UL" ? 135f : arrow == "L" ? 180f : arrow == "DL" ? 225f : arrow == "DR" ? 315f : 0f, ca = Mathf.Cos(deg * Mathf.Deg2Rad), sa = Mathf.Sin(deg * Mathf.Deg2Rad);
            bool horizontal = arrow == "L" || arrow == "R"; float k = horizontal ? Mathf.Min(w * 0.5f, h) : Mathf.Min(h * 0.5f, w);
            Vector3 P(float x, float y) => centre + right * ((x * ca - y * sa) * k) + up * ((x * sa + y * ca) * k);
            const float sh = 0.17f;
            Tri2(b, P(-1f, -sh), P(0.1f, -sh), P(0.1f, sh), n, col); Tri2(b, P(-1f, -sh), P(0.1f, sh), P(-1f, sh), n, col);   // the shaft
            Tri2(b, P(0.1f, -0.5f), P(1f, 0f), P(0.1f, 0.5f), n, col);                                                        // the head
        }

        // One flat triangle in both windings (the lit shader culls back faces, and the face frame decides the winding).
        static void Tri2(Acc b, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 n, Color c)
        {
            int i = b.V.Count; b.V.Add(p0); b.V.Add(p1); b.V.Add(p2);
            for (int k = 0; k < 3; k++) { b.N.Add(n); b.C.Add(c); }
            b.T.Add(i); b.T.Add(i + 1); b.T.Add(i + 2); b.T.Add(i); b.T.Add(i + 2); b.T.Add(i + 1);
        }

        /// A route cue: chevrons on the floor from its start along its direction, each a V of two thick strips pointing the way (view only, no rule).
        static void Chevrons(Acc b, WayCue c, Color col)
        {
            Vector3 d = new Vector3(UndercityAdSites.DX[c.Dir], 0f, UndercityAdSites.DZ[c.Dir]), p = new Vector3(-d.z, 0f, d.x), up = Vector3.up;
            for (float t = CueDepth; t <= c.Len + 1e-3f; t += CueStep)
            {
                var tip = new Vector3(c.X + 0.5f, c.Y + CueLift, c.Z + 0.5f) + d * t;
                foreach (float side in new[] { -1f, 1f })
                {
                    var back = tip - d * CueDepth + p * (CueHalf * side); var off = d * (CueThick * 0.5f);
                    Tri2(b, tip - off, tip + off, back + off, up, col); Tri2(b, tip - off, back + off, back - off, up, col);
                }
            }
        }

        /// The word with this English in the font: the wayfinding list first, then the shop list (the signs reuse MARKET and CLINIC).
        public static bool Find(UcSignFont f, string en, out UcSignFont.Word w)
        {
            w = default; if (f == null) return false;
            foreach (var x in f.Way) if (x.En == en) { w = x; return true; }
            foreach (var x in f.Words) if (x.En == en) { w = x; return true; }
            return false;
        }
        static Color Lin(Color c) { var l = c.linear; l.a = 1f; return l; }

        // A line of the word in a w by h field centred at centre, as large as fits, left to right for the viewer (right).
        static void Glyphs(Acc b, UcSignFont f, string s, Vector3 centre, Vector3 right, Vector3 up, Vector3 n, float w, float h, Color col)
        {
            float pen = 0f, x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
            foreach (char ch in s)
            {
                if (!f.TryGlyph(ch, out var g)) continue;
                if (g.Ink) { x0 = Mathf.Min(x0, pen + g.Box.xMin); x1 = Mathf.Max(x1, pen + g.Box.xMax); y0 = Mathf.Min(y0, g.Box.yMin); y1 = Mathf.Max(y1, g.Box.yMax); }
                pen += g.Adv;
            }
            if (x1 <= x0 || y1 <= y0) return;
            float sc = Mathf.Min(w / (x1 - x0), h / (y1 - y0));
            var start = centre - right * ((x0 + x1) * 0.5f * sc) - up * ((y0 + y1) * 0.5f * sc);
            pen = 0f;
            foreach (char ch in s)
            {
                if (!f.TryGlyph(ch, out var g)) continue;
                if (g.Ink)
                {
                    int i0 = b.V.Count; var o = start + right * (pen * sc);
                    foreach (var v in g.V) { b.V.Add(o + right * (v.x * sc) + up * (v.y * sc)); b.N.Add(n); b.C.Add(col); }
                    for (int k = 0; k + 2 < g.T.Length; k += 3) { b.T.Add(i0 + g.T[k]); b.T.Add(i0 + g.T[k + 2]); b.T.Add(i0 + g.T[k + 1]); b.T.Add(i0 + g.T[k]); b.T.Add(i0 + g.T[k + 1]); b.T.Add(i0 + g.T[k + 2]); }   // both windings: the lit shader culls back faces, and the baked outline's winding depends on the face frame
                }
                pen += g.Adv;
            }
        }

        // ---- entry points
        /// Builds (or rebuilds) the wayfinding for a district; null or a non-Undercity district clears it. Same district, same result.
        public static UndercityWayfinding Sync(District d, Transform parent = null)
        {
            if (Instance != null) { if (Instance.Built == d && d != null) return Instance; Instance.Dispose(); }
            if (!Enabled || d == null || d.Level == null || d.Level.Profile != ProfileId.Undercity || d.Grid == null) return null;
            var spec = !string.IsNullOrEmpty(d.Level.MapName) && Hardlight.Gen.Maps.AuthoredMap.Has(d.Level.MapName) ? Hardlight.Gen.Maps.AuthoredMap.LoadCached(d.Level.MapName) : null;   // the map the district was built from (First Light has no signs)
            var signs = UndercityAdSites.Signs(UndercityAdSites.Read(spec));
            if (signs.Count == 0) return null;
            var go = new GameObject(RootName);
            if (parent != null) go.transform.SetParent(parent, false);
            var v = go.AddComponent<UndercityWayfinding>(); v.cues.AddRange(UndercityWayPlan.Cues(spec)); v.Make(d, signs, UndercityPlan.Font);
            return v;
        }

        public static void Clear() { if (Instance != null) Instance.Dispose(); }

        void Make(District d, List<AdSite> list, UcSignFont f)
        {
            Instance = this; Built = d; font = f; signs.AddRange(list);
            var g = d.Grid;
            foreach (var s in signs)   // the pillar shaft's cell a metre behind the plate's middle: the chunk that carries it
            {
                bool toX = UndercityAdSites.DX[s.Dir] != 0; bool pos = UndercityAdSites.DX[s.Dir] > 0 || UndercityAdSites.DZ[s.Dir] > 0;
                int cx = toX ? (pos ? s.X - 1 : s.X) : s.X, cz = toX ? s.Z : (pos ? s.Z - 1 : s.Z), cy = s.Y + 1;   // the cell of the wall behind the plate's middle
                chunks.Add(g.InBounds(cx, cy, cz) && d.ChunkOf != null ? d.ChunkOf[g.Index(cx, cy, cz)] : 0);
            }
            var plateMat = new Material(HlPalette.Lit) { name = "uc wayfinding plate" };
            plateMat.SetColor("_BaseColor", Color.white); plateMat.SetFloat("_UseVertexColor", 1f); plateMat.SetFloat("_WashScale", 0.6f);
            var wordMat = new Material(HlPalette.Lit) { name = "uc wayfinding words" };
            wordMat.SetColor("_BaseColor", Color.white); wordMat.SetFloat("_UseVertexColor", 1f); wordMat.SetFloat("_EmissionFromVertex", 1f); wordMat.SetColor("_EmissionColor", new Color(1.5f, 1.5f, 1.5f, 1f));
            mats.Add(plateMat); mats.Add(wordMat);
            shown = Mask();
            Rebuild(plateMat, wordMat);
        }

        void Rebuild(Material plateMat, Material wordMat)
        {
            ulong m = shown; Build(signs, cues, font, k => (m & (1UL << k)) != 0, out var plates, out var words, out int drawn);
            meshes.Add(plates); meshes.Add(words);
            plateFilter = Part("plates", plates, plateMat, true); wordFilter = Part("words", words, wordMat, false);
            Draws = 2; Triangles = (plates.triangles.Length + words.triangles.Length) / 3;
        }

        MeshFilter Part(string name, Mesh mesh, Material mat, bool shadows)
        {
            var t = transform.Find(name); GameObject go = t != null ? t.gameObject : null;
            if (go == null) { go = new GameObject(name); go.transform.SetParent(transform, false); }
            if (!go.TryGetComponent(out MeshFilter mf)) mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            if (!go.TryGetComponent(out MeshRenderer r)) r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat; r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.renderingLayerMask |= HlLook.SpillLayer;
            return mf;
        }

        ulong Mask()
        {
            ulong m = 0;
            for (int k = 0; k < signs.Count && k < 64; k++)
            {
                int id = chunks[k];
                bool up = id <= 0 || id >= Built.Chunks.Count || Built.Chunks[id].State == ChunkState.Standing || Built.Chunks[id].State == ChunkState.Creaking;
                if (up) m |= 1UL << k;
            }
            return m;
        }

        void Update()
        {
            if (Time.time < next) return; next = Time.time + 0.5f;
            var m = Mask(); if (m == shown) return;
            shown = m;
            Build(signs, cues, font, k => (m & (1UL << k)) != 0, out var plates, out var words, out _);
            Swap(plateFilter, plates); Swap(wordFilter, words); Triangles = (plates.triangles.Length + words.triangles.Length) / 3;
        }

        void Swap(MeshFilter mf, Mesh m) { var old = mf.sharedMesh; mf.sharedMesh = m; meshes.Add(m); if (old) { meshes.Remove(old); Kill(old); } }

        void Dispose()
        {
            foreach (var m in meshes) if (m) Kill(m);
            foreach (var m in mats) if (m) Kill(m);
            meshes.Clear(); mats.Clear();
            if (Instance == this) Instance = null;
            Kill(gameObject);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }
        static void Kill(Object o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }
    }
}
