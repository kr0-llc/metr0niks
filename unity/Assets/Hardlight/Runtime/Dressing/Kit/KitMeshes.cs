using System.Collections.Generic;
using UnityEngine;

namespace Hardlight.Runtime.Dressing
{
    // The merge target of one kit chunk at one LOD: one vertex stream, a triangle list per material slot: set F, the one glow material
    // (furnace band, lit windows, north lights and both shop-neon hues, the hue in the vertex colour: Foundry kit budget ruling, architect
    // 2026-11-21, item 3) and set H (the housing, slice 4b). DistrictView.Kit binds a material to each slot.
    public sealed class KitBuffer
    {
        /// The kit's three materials (plan s2's makeup: one per set built, F and H, and one glow; St, I and the tag decal keep the other three).
        public const int Slots = 3, SetF = 0, GlowF = 1, SetH = 2;
        public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>();
        public readonly List<Color32> C = new List<Color32>();
        public readonly List<Vector2> Uv = new List<Vector2>();
        public readonly List<int>[] Sub = { new List<int>(), new List<int>(), new List<int>() };
        /// The set F material's and the glow material's triangle lists (slots 0 and 1; the glow serves every set).
        public List<int> Tri => Sub[SetF];
        public List<int> Glow => Sub[GlowF];
        /// Indices on the glow material that are shop neon (always lit, pink or cyan by vertex colour).
        public int NeonIndices;
        /// Indices on the glow material the night schedule lights (furnace band, windows, north lights): the glow less the neon.
        public int Scheduled => Sub[GlowF].Count - NeonIndices;
        /// Indices of shop neon on the glow material.
        public int Neon => NeonIndices;
        public int Triangles { get { int n = 0; foreach (var l in Sub) n += l.Count; return n / 3; } }
        public void Clear() { V.Clear(); N.Clear(); C.Clear(); Uv.Clear(); foreach (var l in Sub) l.Clear(); NeonIndices = 0; }
    }

    // The kit pieces, written straight into a chunk's buffer in district space, so a chunk is one mesh and no per-instance renderer exists.
    // Piece space: origin on the wall plane, +x along the face, +y up, +z out of the wall; nothing behind the wall plane, nothing past the
    // piece's relief. Two sources (kit plan section 3):
    //  - the Blender pieces (art/hardlight/kit/foundry, `kit-f-<piece-id>[-<variant>]-lod<n>.glb` in Art/Meshes/FoundryKit), reached through
    //    HlMeshRefs and kept readable. Their COLOR_0 is a role (mass 1,0,0; trim 0,1,0; glow 0,0,1; glass 0,0,0), replaced here by the district's
    //    colours: mass and trim from the instance, glow on the glow material (WinWarm) when the piece glows or the window is lit (else dark
    //    glass), glass a dark tone of the mass. A wall piece is stretched to its slot (Y by hgt / authored height, X by width / authored width);
    //    its relief is kept inside the catalogue's. Their UVs are the trim atlas's.
    //  - the code-built pieces (slice 1, plus slice 2's variants) when a piece's .glb is missing: bevelled panels mapped to the atlas strips.
    // LOD0 has the bevels (hard normals, so the screen-space ink pass draws their line); LOD1 is the flat panel, same UVs; clutter is LOD0 only.
    public static class KitMeshes
    {
        public const int AtlasSize = 256, Strips = 4, StripPanel = 0, StripTrim = 1, StripPane = 2, StripDoor = 3, StripRoof = 4;   // the placeholder draws 4; roof reads its panel
        public const string Prefix = "kit-f-", AtlasName = "foundry-kit-f-trim";
        public const string PrefixH = "kit-h-", AtlasNameH = "foundry-kit-h-trim";   // the housing set (ASSET-086, slice 4b)
        /// The GLB name prefix of a set: H draws the housing pieces, every other set the Foundry pieces (St and I borrow them until their own sets).
        public static string PrefixOf(KitSet s) => s == KitSet.H ? PrefixH : Prefix;
        const int L = 1, R = 2, Bo = 4, T = 8, AllEdges = 15;
        const float PaneBack = 0.08f, PlateRise = 0.13f, PipeW = 0.3f;
        /// How far a code-built pipe stands off the wall (its back half, seen from nowhere, is the only face that may look into the wall).
        public const float PipeZ0 = 0.2f;

        static KitBuffer buf; static Vector3 org, ax, ou; static float uShift; static int[] remap = new int[256];
        static List<int> setL, glowL; static float[] sv;   // the instance's set: its material slot and strip table; the one glow slot
        static bool neon; static Color32 neonCol;          // a neon shopfront: its glow faces carry the neon hue (always lit)
        static readonly KitBuffer scratch = new KitBuffer();
        static readonly Color32 White = new Color32(255, 255, 255, 255);

        // The V range (low, high) of each strip in the atlas: the placeholder's quarters, or the real atlas's (HlMeshRefs, from trim_layout.json).
        static readonly float[] placeholderV = { 0.02f, 0.23f, 0.27f, 0.48f, 0.52f, 0.73f, 0.77f, 0.98f, 0.02f, 0.23f };
        static readonly float[] stripV = (float[])placeholderV.Clone(), stripH = (float[])placeholderV.Clone();

        /// Sets the strips the set F code-built pieces map to (10 values: panel, trim, pane, door, roof, each low and high V; an older 8-value
        /// table reads its panel for the roof); null restores the placeholder's, for both sets.
        public static void SetStrips(float[] v)
        {
            Fill(stripV, v);
            if (v == null) Fill(stripH, null);
        }

        /// Sets one set's strip table (H: the housing atlas, trim_layout_h.json); every set but H shares set F's.
        public static void SetStrips(KitSet set, float[] v) => Fill(set == KitSet.H ? stripH : stripV, v);

        static void Fill(float[] dst, float[] v)
        {
            var src = v != null && v.Length >= 8 ? v : placeholderV;
            for (int i = 0; i < 8; i++) dst[i] = Mathf.Clamp01(src[i]);
            dst[8] = Mathf.Clamp01(src.Length >= 10 ? src[8] : src[0]); dst[9] = Mathf.Clamp01(src.Length >= 10 ? src[9] : src[1]);
        }

        /// The V range (low, high) of a strip as the code-built pieces map it now (tests).
        public static Vector2 StripRange(int strip) => new Vector2(stripV[strip * 2], stripV[strip * 2 + 1]);
        public static Vector2 StripRange(KitSet set, int strip) { var t = set == KitSet.H ? stripH : stripV; return new Vector2(t[strip * 2], t[strip * 2 + 1]); }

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

        // ---------------------------------------------------------------- the Blender pieces

        /// False: every piece is code-built (tests compare the two).
        public static bool UseGlb = true;

        // One GLB piece at one LOD, read once: positions moved so the piece's low corner is the origin (and un-mirrored if the importer
        // mirrored x or z), normals, atlas UVs, a role per vertex, triangles wound to face their normals.
        sealed class Src
        {
            public string Name; public Vector3[] V, N; public Vector2[] Uv; public byte[] Role; public int[] Tri; public Vector3 Size, Lo; public bool RidgeLow;
            public List<Vector2> Belts;   // the trim bands that run the piece's whole width on its front (authored y, low and high), read once for LOD1
            public int Tris => Tri.Length / 3;
        }
        const byte RMass = 0, RTrim = 1, RGlow = 2, RGlass = 3;
        static readonly Dictionary<string, Src> srcs = new Dictionary<string, Src>();
        static Dictionary<string, List<string>> byPiece, byPieceH;   // piece id -> the names (without prefix and LOD) of its GLBs, sorted (set F, set H)
        static readonly List<string> pick = new List<string>();
        // Names the art may use for a piece section 13 has one id for (the art README lists them as gaps): the id they stand for.
        static readonly string[][] Alias = { new[] { "downpipe", "pipe-run" }, new[] { "furnace-window-strip", "bay-furnace-band" }, new[] { "furnace-strip", "bay-furnace-band" },
            new[] { "roller-door", "bay-loading-door" }, new[] { "personnel-door", "bay-loading-door" }, new[] { "bay-personnel-door", "bay-loading-door" } };

        /// Forgets the read pieces (after Rebuild Mesh Refs, or a test that swaps them).
        public static void ResetSources() { srcs.Clear(); byPiece = null; byPieceH = null; }

        /// The names of the kit GLBs that reached the runtime (without the prefix and the LOD suffix), by piece id: set F, or a set's.
        public static IReadOnlyDictionary<string, List<string>> GlbNames { get { Index(); return byPiece; } }
        public static IReadOnlyDictionary<string, List<string>> GlbNamesOf(KitSet set) { Index(); return set == KitSet.H ? byPieceH : byPiece; }

        /// Triangles of a GLB piece at a LOD (name without the prefix and LOD suffix), or -1 if it is not there.
        public static int GlbTriangles(string name, int lod) => GlbTriangles(KitSet.F, name, lod);
        public static int GlbTriangles(KitSet set, string name, int lod) { var s = Load(PrefixOf(set) + name + "-lod" + lod); return s != null ? s.Tris : -1; }
        /// The authored size of a GLB piece (metres), or zero.
        public static Vector3 GlbSize(string name, int lod) => GlbSize(KitSet.F, name, lod);
        public static Vector3 GlbSize(KitSet set, string name, int lod) { var s = Load(PrefixOf(set) + name + "-lod" + lod); return s != null ? s.Size : Vector3.zero; }
        /// The low corner of a GLB piece after the import fold (metres from its pivot), or zero.
        public static Vector3 GlbLow(string name, int lod) => GlbLow(KitSet.F, name, lod);
        public static Vector3 GlbLow(KitSet set, string name, int lod) { var s = Load(PrefixOf(set) + name + "-lod" + lod); return s != null ? s.Lo : Vector3.zero; }

        static void Index()
        {
            if (byPiece != null) return;
            byPiece = new Dictionary<string, List<string>>(); byPieceH = new Dictionary<string, List<string>>();
            var refs = HlMeshRefs.Instance;
            if (refs == null || refs.entries == null) return;
            foreach (var e in refs.entries)
            {
                if (e == null || e.mesh == null || e.name == null || !e.name.EndsWith("-lod0")) continue;
                bool h = e.name.StartsWith(PrefixH);
                if (!h && !e.name.StartsWith(Prefix)) continue;
                var into = h ? byPieceH : byPiece; int pre = h ? PrefixH.Length : Prefix.Length;
                string core = e.name.Substring(pre, e.name.Length - pre - 5);
                string best = null;
                foreach (var p in KitCatalog.Pieces)
                    if ((core == p.Id || core.StartsWith(p.Id + "-")) && (best == null || p.Id.Length > best.Length)) best = p.Id;
                if (best == null) foreach (var a in Alias) if (core == a[0] || core.StartsWith(a[0] + "-")) { best = a[1]; break; }
                if (best == null) continue;
                if (!into.TryGetValue(best, out var list)) into[best] = list = new List<string>();
                list.Add(core);
            }
            foreach (var l in byPiece.Values) l.Sort(string.CompareOrdinal);
            foreach (var l in byPieceH.Values) l.Sort(string.CompareOrdinal);
        }

        static Src Load(string name)
        {
            if (srcs.TryGetValue(name, out var s)) return s;
            s = null;
            if (HlMeshRefs.TryGet(name, out var mesh, out _)) s = Read(mesh, name);
            srcs[name] = s;
            return s;
        }

        static Src Read(Mesh mesh, string name)
        {
            if (!mesh.isReadable) { Debug.LogWarning($"[kit] {name} is not readable: the code-built piece stands in (tick Read/Write on its importer)"); return null; }
            var v = mesh.vertices; var n = mesh.normals; var uv = mesh.uv; var col = mesh.colors;
            if (v.Length == 0) return null;
            var tris = new List<int>();
            for (int sm = 0; sm < mesh.subMeshCount; sm++) tris.AddRange(mesh.GetTriangles(sm));
            // glTFast always negates x (glTF is right-handed, Unity left-handed) and leaves z: fold x back, every piece, whatever its bounds
            // (a piece that straddles its pivot folds the same way; EveryBlenderPieceReachesTheRuntime checks each lod0 lands on +x and +z).
            bool hasN = n != null && n.Length == v.Length;
            if (!hasN) n = new Vector3[v.Length];
            for (int i = 0; i < v.Length; i++) { v[i].x = -v[i].x; n[i].x = -n[i].x; }
            // the pivot is the authored one (a downpipe stands 0.5 m off its pivot): no shift, only the fold
            Vector3 hi = v[0], lo = v[0];
            foreach (var p in v) { hi = Vector3.Max(hi, p); lo = Vector3.Min(lo, p); }
            var s = new Src { Name = name, V = v, N = n, Size = hi, Lo = lo, Tri = tris.ToArray(), Uv = uv != null && uv.Length == v.Length ? uv : new Vector2[v.Length], Role = new byte[v.Length] };
            for (int i = 0; i < v.Length; i++)
            {
                if (col == null || col.Length != v.Length) { s.Role[i] = RMass; continue; }
                var c = col[i];
                s.Role[i] = c.r > 0.5f && c.g < 0.5f && c.b < 0.5f ? RMass : c.g > 0.5f && c.r < 0.5f && c.b < 0.5f ? RTrim : c.b > 0.5f && c.r < 0.5f && c.g < 0.5f ? RGlow : c.r < 0.5f && c.g < 0.5f && c.b < 0.5f ? RGlass : RMass;
            }
            // wind every triangle to face its normals (or, with no normals, flip all of them: the fold mirrored the piece once)
            bool flipAll = !hasN;
            for (int t = 0; t + 2 < s.Tri.Length; t += 3)
            {
                int a = s.Tri[t], b = s.Tri[t + 1], c = s.Tri[t + 2];
                var gn = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
                bool swap = hasN ? Vector3.Dot(gn, n[a] + n[b] + n[c]) < 0f : flipAll;
                if (swap) { s.Tri[t + 1] = c; s.Tri[t + 2] = b; gn = -gn; }
                if (!hasN) { var f = gn.normalized; n[a] = f; n[b] = f; n[c] = f; }
            }
            // a roof piece's ridge: the side its top vertices lean to
            float zs = 0f; int k = 0;
            for (int i = 0; i < v.Length; i++) if (v[i].y >= s.Size.y * 0.95f) { zs += v[i].z; k++; }
            s.RidgeLow = k > 0 && zs / k < s.Size.z * 0.5f;
            return s;
        }

        static bool Has(string w, string a) => w.IndexOf(a, System.StringComparison.Ordinal) >= 0;

        // A style variant's name: variant 1 carries word a or b, variant 2 word c or d, variant 0 none of them.
        static bool Style(string nm, int variant, string a, string b, string c, string d)
        {
            bool v1 = Has(nm, a) || Has(nm, b), v2 = Has(nm, c) || Has(nm, d);
            return variant == 1 ? v1 : variant == 2 ? v2 : !v1 && !v2;
        }

        // Which GLB stands for an instance at a LOD, by the names the art carries (section 13 ids, size variants such as corner-pier-3, and
        // style words): null when there is none, so the code-built piece stands in.
        static Src Resolve(KitPiece p, in KitInstance it, int lod)
        {
            if (!UseGlb) return null;
            Index();
            int k = KitCatalog.IndexOf(p.Id);
            // a base-zone bay-blank on the smelter or the spire borrows the bay-blank-base piece (the 8 m base bay with its plinth)
            string id = k == KitCatalog.BayBlank && it.Zone == KitZone.Base ? "bay-blank-base" : p.Id;
            string pre = PrefixOf(it.Set);
            if (!(it.Set == KitSet.H ? byPieceH : byPiece).TryGetValue(id, out var all) || all.Count == 0) return null;
            pick.Clear();
            if (it.Face == KitPlan.Roof && p.Shape == KitShape.Run) return null;   // a roof deck: code-built (no flat roof GLB)
            if (k == KitCatalog.PipeRun)
            {
                bool down = it.Variant == KitPlan.VDown;   // pipe-run stands (a downpipe, 1 x 4), pipe-run-h lies (4 x 1): told apart by their shape
                foreach (var nm in all) { var s = Load(pre + nm + "-lod0"); if (s != null && (s.Size.y > s.Size.x) == down) pick.Add(nm); }
            }
            else if (k == KitCatalog.CornerPier)
            {
                if (it.Variant == KitPlan.VSegment) return null;   // a one-band segment: the code-built column (the GLB's plinth, belt and cap would squeeze into one floor)
                foreach (var nm in all) if (nm == p.Id + "-" + it.W) pick.Add(nm);
                if (pick.Count == 0) foreach (var nm in all) if (nm == p.Id) pick.Add(nm);
                if (pick.Count == 0) pick.AddRange(all);
            }
            else if (k == KitCatalog.BayBlank || k == KitCatalog.BayBlankBase)
            {
                // plan section 5's memory fallback: past the LOD0 ring a blank bay is one flat quad (the code-built LOD1), not the GLB's 8 triangles
                if (lod > 0) return null;
                foreach (var nm in all) if (Style(nm, it.Variant, "pilaster", "pipe", "rail", "band")) pick.Add(nm);
                if (pick.Count == 0) pick.AddRange(all);
            }
            else if (k == KitCatalog.BayWindow)
            {
                // VWindow the plain window, VDeep `bay-window-deep`; no small or slit GLB: the code-built ones stand in
                if (it.Variant == KitPlan.VWindow || it.Variant == KitPlan.VDeep)
                    foreach (var nm in all) if (Has(nm, "deep") == (it.Variant == KitPlan.VDeep) && !Has(nm, "small") && !Has(nm, "slit")) pick.Add(nm);
            }
            else if (k == KitCatalog.SawtoothRoofSegment)
            {
                if (it.Variant != KitPlan.VSlope) return null;   // the cap over the voxel tooth stays code-built: it must wrap the tooth's box
                pick.AddRange(all);
            }
            else if (k == KitCatalog.Parapet) { foreach (var nm in all) if (nm == p.Id) pick.Add(nm); }   // not the H roof deck tile (`parapet-deck`): the deck is code-built
            else pick.AddRange(all);
            if (pick.Count == 0) return null;
            string name = k == KitCatalog.BayBlank || k == KitCatalog.BayBlankBase || k == KitCatalog.BayWindow ? pick[(it.Variant + it.U / KitCatalog.Bay) % pick.Count] : pick[0];
            return Load(pre + name + "-lod" + lod);
        }

        // Writes a GLB piece over [x0, x1] along, [0, h] up, out from the wall by Skin (a roof piece: over the instance's depth, from Skin up).
        static void Emit(Src s, KitPiece p, in KitInstance it, float x0, float x1, float h, Color32 mass, Color32 trim)
        {
            bool roof = it.Face == KitPlan.Roof, glowOn = p.Glow || p.Window || p.NorthLight, flipZ = roof && s.RidgeLow;
            bool litGlass = p.Window;   // a window's glass role is its pane: on the glow material, lit by the night schedule from its roll (vertex alpha)
            var paneCol = PaneGlow(p, it);
            // a shopfront in neon (KitPlan.VNeonPink / VNeonCyan, housing bases only): its display and transom (the glow role) on the glow
            // material in the neon hue (neonCol), always lit
            bool hs = it.Set == KitSet.H;
            var dark = new Color32((byte)(mass.r * 0.33f), (byte)(mass.g * 0.33f), (byte)(mass.b * 0.33f), 255);
            // the authored slot: whole metres along and up (a bay 4, a base 8, a pier 16; a pipe's 0.69 m is a 1 m slot), the roof's own depth and rise
            float nw = Nominal(s.Size.x), nh = roof ? s.Size.y : Nominal(s.Size.y);
            float sx = (x1 - x0) / nw;
            float sy = roof ? (it.Hgt + RoofRise(p) - KitCatalog.Skin) / Mathf.Max(nh, 1e-3f) : h / nh;
            float room = p.Relief - KitCatalog.Skin;
            float sz = roof ? it.Depth / Mathf.Max(s.Size.z, 1e-3f) : s.Size.z > room ? room / s.Size.z : 1f;
            // a corner pier keeps its foot as authored (plinth and the belt at the 8 m base top) and stretches only above it
            bool pier = p.Shape == KitShape.Pier && h > KitCatalog.HallBase + 1 && nh > KitCatalog.HallBase;
            float above = pier ? (h - KitCatalog.HallBase) / (nh - KitCatalog.HallBase) : 1f;
            // free variety: every atlas strip repeats under a 4 m U shift, so a shift by variant and tone picks another window pattern,
            // plate and streak set (two neighbouring bays differ in variant, two neighbouring buildings in tone)
            // (set H adds the bay index, so a housing face's windows, boards and brick patches change bay to bay: ASSET-086 "Variety")
            float du = roof ? uShift : ((it.Variant + it.Tone + (it.Set == KitSet.H ? it.U / KitCatalog.Bay : 0)) % 4) * 0.25f;
            float yo = roof ? KitCatalog.Skin : 0f, zo = roof ? 0f : KitCatalog.Skin;
            // a pack wall piece's back plate lies on the wall facing into it, never seen: its vertices and triangles are left out
            bool cull = p.WallClutter && p.Pack;
            if (remap.Length < s.V.Length) remap = new int[s.V.Length * 2];
            for (int i = 0; i < s.V.Length; i++)
            {
                var v = s.V[i]; var n = s.N[i];
                if (cull && n.z < -0.9f) { remap[i] = -1; continue; }
                remap[i] = buf.V.Count;
                float z = flipZ ? s.Size.z - v.z : v.z, nz = flipZ ? -n.z : n.z;
                float y = pier ? (v.y <= KitCatalog.HallBase ? v.y : KitCatalog.HallBase + (v.y - KitCatalog.HallBase) * above) : v.y * sy;
                float ny = pier ? (v.y <= KitCatalog.HallBase ? 1f : above) : sy;
                var pp = new Vector3(x0 + v.x * sx, yo + y, zo + z * sz);
                var pn = new Vector3(n.x / sx, n.y / ny, nz / Mathf.Max(sz, 1e-3f)).normalized;
                buf.V.Add(org + ax * pp.x + Vector3.up * pp.y + ou * pp.z);
                buf.N.Add((ax * pn.x + Vector3.up * pn.y + ou * pn.z).normalized);
                byte role = s.Role[i];
                bool gv = (role == RGlow && (neon || glowOn)) || (role == RGlass && litGlass);   // on the glow material
                buf.C.Add(role == RMass ? mass : role == RTrim ? trim : role == RGlow && neon ? neonCol : gv ? paneCol : dark);
                // the glow material binds set F's atlas: a housing piece's glazing and display rows map onto F's (GlowV)
                buf.Uv.Add(new Vector2(s.Uv[i].x + du, gv && hs ? GlowV(s.Uv[i].y) : s.Uv[i].y));
            }
            for (int t = 0; t + 2 < s.Tri.Length; t += 3)
            {
                int a = s.Tri[t], b = s.Tri[t + 1], c = s.Tri[t + 2];
                if (remap[a] < 0 || remap[b] < 0 || remap[c] < 0) continue;
                bool ga = (s.Role[a] == RGlow && (neon || glowOn)) || (s.Role[a] == RGlass && litGlass);
                var list = ga ? glowL : setL;
                if (ga && neon && s.Role[a] == RGlow) buf.NeonIndices += 3;
                list.Add(remap[a]);
                if (flipZ) { list.Add(remap[c]); list.Add(remap[b]); } else { list.Add(remap[b]); list.Add(remap[c]); }
            }
        }

        /// A ground piece (ASSET-094, the GLB `kit-g-<id>-lod<n>` in Art/Meshes/FoundryKit; slice F1, GroundPlan.Pieces) standing on the street
        /// top at world (x, z), turned q quarters (GroundPlan.QAx/QAz/QZx/QZz: its +x and +z in the world), written on set F: mass and trim by
        /// role, glow and glass as a dark of the mass (no ground piece lights). Its own frame is the roof frame (+x along, +z across, on y = 0).
        /// Returns the triangles written, or -1 when the GLB did not reach the runtime.
        public static int AppendGround(KitBuffer b, string glb, float x, float z, int q, Color32 mass, Color32 trim) => AppendGround(b, glb, x, z, q, mass, trim, 1f, 1f);

        /// The same, stretched sx along its frame's x and laid with its origin at height y (a trench-open skin: stretched to its span, in the cut at y 0).
        public static int AppendGround(KitBuffer b, string glb, float x, float z, int q, Color32 mass, Color32 trim, float sx, float y)
        {
            var s = Load(glb);
            if (s == null) return -1;
            q &= 3;
            var axv = new Vector3(GroundPlan.QAx[q], 0f, GroundPlan.QAz[q]) * sx; var azv = new Vector3(GroundPlan.QZx[q], 0f, GroundPlan.QZz[q]);
            var o = new Vector3(x, y, z);
            var dark = new Color32((byte)(mass.r * 0.33f), (byte)(mass.g * 0.33f), (byte)(mass.b * 0.33f), 255);
            int v0 = b.V.Count; var list = b.Sub[KitBuffer.SetF];
            for (int i = 0; i < s.V.Length; i++)
            {
                var v = s.V[i]; var n = s.N[i];
                b.V.Add(o + axv * v.x + Vector3.up * v.y + azv * v.z);
                b.N.Add((axv * (n.x / (sx * sx)) + Vector3.up * n.y + azv * n.z).normalized);   // the inverse-transpose of the stretch
                byte role = s.Role[i];
                b.C.Add(role == RMass ? mass : role == RTrim ? trim : dark);
                b.Uv.Add(s.Uv[i]);
            }
            for (int t = 0; t < s.Tri.Length; t++) list.Add(v0 + s.Tri[t]);
            return s.Tris;
        }

        /// The authored size of a ground piece GLB (metres; the low corner is GlbLow's), or zero when it is missing.
        public static Vector3 GroundSize(string glb) { var s = Load(glb); return s != null ? s.Size : Vector3.zero; }
        public static Vector3 GroundLow(string glb) { var s = Load(glb); return s != null ? s.Lo : Vector3.zero; }

        // A wall piece's authored size in whole metres (its bounds rounded up, 5 cm of slack).
        static float Nominal(float m) => Mathf.Max(1f, Mathf.Ceil(m - 0.05f));
        // How far a roof piece rises over its tooth (the code-built cap's crest).
        static float RoofRise(KitPiece p) => p.Relief;

        /// True when an instance draws from a Blender piece at this LOD (tests, the budget).
        public static bool FromGlb(in KitInstance it, int lod)
        {
            if (!KitCatalog.TryGet(it.Piece, out var p) || !p.Built || it.Flat) return false;
            if (p.Clutter && lod > 0) return false;
            return Resolve(p, it, lod) != null;
        }

        // ---------------------------------------------------------------- writing an instance

        /// The triangles one instance adds at a LOD (the counting tests and the budget).
        public static int Triangles(in KitInstance it, int lod)
        {
            scratch.Clear();
            Append(scratch, it, lod, White, White);
            return scratch.Triangles;
        }

        /// The triangles and vertices one instance adds at a LOD (the memory row: KitCatalog.VertexBytes a vertex, IndexBytes an index).
        public static void Count(in KitInstance it, int lod, out int triangles, out int vertices)
        {
            scratch.Clear();
            Append(scratch, it, lod, White, White);
            triangles = scratch.Triangles; vertices = scratch.V.Count;
        }

        /// The material slots (KitBuffer.SetF, GlowF, SetH, a bit each) one instance draws on at a LOD (the draw call count).
        public static int SlotMask(in KitInstance it, int lod)
        {
            scratch.Clear();
            Append(scratch, it, lod, White, White);
            int m = 0;
            for (int k = 0; k < KitBuffer.Slots; k++) if (scratch.Sub[k].Count > 0) m |= 1 << k;
            return m;
        }

        /// Writes an instance into a buffer at a LOD (0 or 1), in district space (the voxel grid's metres; the street top is y = 1).
        public static void Append(KitBuffer b, in KitInstance it, int lod, Color32 mass, Color32 trim)
        {
            if (!KitCatalog.TryGet(it.Piece, out var p) || !p.Built) return;
            if (p.Clutter && lod > 0) return;                   // clutter ends with the LOD0 ring
            buf = b;
            bool hs = it.Set == KitSet.H; int ni = NeonInk(it);
            setL = b.Sub[hs ? KitBuffer.SetH : KitBuffer.SetF]; glowL = b.Sub[KitBuffer.GlowF]; sv = hs ? stripH : stripV;
            neon = ni >= 0; neonCol = neon ? NeonGlow((byte)ni) : default;   // a neon shopfront: every glow face of it in the neon hue
            int f = it.Face < 0 || it.Face > KitPlan.Roof ? 0 : it.Face;
            org = new Vector3(it.X, 1 + it.Y, it.Z);
            ax = new Vector3(KitPlan.AlongX[f], 0, KitPlan.AlongZ[f]); ou = new Vector3(KitPlan.OutX[f], 0, KitPlan.OutZ[f]);
            float w = it.W, h = it.Hgt;
            bool flat = lod > 0 || it.Flat;
            // a roof piece's Rust texture: one 4 m U segment per roof bay, shifted by the bay and the building's tone, so panel to panel the
            // sheet layout differs (section 13 Roofs: a texture, never one flat fill)
            uShift = f == KitPlan.Roof ? ((it.U / KitCatalog.Bay + it.Tone) % 4) * 0.25f : 0f;
            if (f == KitPlan.Roof && p.Shape == KitShape.Run) { Deck(it, lod > 0, mass, trim); buf = null; return; }
            // a Blender piece when there is one (a flat K10 skin stays the code-built flat panel: it must carry no relief)
            if (!it.Flat)
            {
                var src = Resolve(p, it, lod);
                if (src != null)
                {
                    float x0 = 0f, x1 = w;
                    if (p.Shape == KitShape.Pier || p.Shape == KitShape.Run) { if ((it.Wrap & 1) != 0) x0 = -p.Relief; if ((it.Wrap & 2) != 0) x1 = w + p.Relief; }
                    if (p.Shape == KitShape.Pipe && it.Variant == KitPlan.VDown) { x0 = -0.5f; x1 = 0.5f; }   // its 1 m slot centred on the bay line (the pipe 0.5 m off the pivot)
                    if (p.Shape == KitShape.Cap && (it.Wrap & 1) != 0) x0 = -KitCatalog.Skin;
                    if (p.Shape == KitShape.Cap && (it.Wrap & 2) != 0) x1 = w + KitCatalog.Skin;
                    Emit(src, p, it, x0, x1, h, mass, f == KitPlan.Roof ? mass : trim);   // a roof's trim role (the slope's sheets) is the Rust roof too
                    buf = null; return;
                }
            }
            if (p.Shape == KitShape.Cap) { if (it.Variant == KitPlan.VSlope) Slope(it, p, lod > 0, mass); else Cap(it, p, lod > 0, mass); buf = null; return; }
            if (p.Shape == KitShape.Pipe) { Pipe(it, p, trim); buf = null; return; }
            if (p.Shape == KitShape.Post) { Post(it, p, trim); buf = null; return; }
            if (KitCatalog.IndexOf(p.Id) == KitCatalog.Canopy) { Panel(0, w, h * 0.5f, h, 0, p.Relief, p.Bevel, AllEdges, true, trim, trim, StripTrim, 0); buf = null; return; }   // code-built stand-in: a slab
            if (KitCatalog.IndexOf(p.Id) == KitCatalog.FireEscape) { Escape(it, p, trim); buf = null; return; }
            Opening(p, it, w, h, out float oxa, out float oxb, out float oya, out float oyb);
            if (flat)
            {
                bool massFace = p.Shape == KitShape.Panel || p.Shape == KitShape.Plated || p.Window;
                Face(0, w, 0, h, KitCatalog.Skin, massFace ? mass : trim, massFace ? StripPanel : StripTrim, h, false);
                if (p.Shape == KitShape.Plated) Face(p.Inset, w - p.Inset, p.Inset, h - p.Inset, KitCatalog.Skin + 0.01f, trim, StripTrim, h, false);
                if (p.Shape == KitShape.Framed) Face(oxa, oxb, oya, oyb, KitCatalog.Skin + 0.01f, PaneColour(p, it, mass), p.Glow || p.Window ? StripPane : StripDoor, h, p.Glow || p.Window);
                if (p.Shape == KitShape.Panel && lod > 0 && !it.Flat) Belts1(p, it, w, h, trim);
                buf = null; return;
            }
            switch (p.Shape)
            {
                case KitShape.Panel:
                {
                    float rb = p.Relief - 0.15f;                 // the panel; the plinth, pilaster and rail stand out to the piece's relief
                    Panel(0, w, 0, h, 0, rb, p.Bevel, AllEdges, true, mass, trim, StripPanel, h);
                    float plinth = it.Zone == KitZone.Base ? Mathf.Min(1.2f, h * 0.25f) : 0f;
                    if (plinth > 0f) Panel(0, w, 0, plinth, rb, p.Relief, 0.1f, T, true, trim, trim, StripTrim, 0);     // the plinth
                    if (it.Variant == KitPlan.VPilaster) Panel(w * 0.5f - 0.35f, w * 0.5f + 0.35f, plinth, h, rb, p.Relief, 0.08f, L | R, true, trim, trim, StripTrim, 0);
                    else if (it.Variant == KitPlan.VRail) Panel(0, w, h * 0.5f - 0.25f, h * 0.5f + 0.25f, rb, p.Relief, 0.08f, Bo | T, true, trim, trim, StripTrim, 0);
                    break;
                }
                case KitShape.Plated:
                    Panel(0, w, 0, h, 0, 0.12f, 0.12f, AllEdges, true, mass, trim, StripPanel, h);
                    Panel(p.Inset, w - p.Inset, p.Inset, h - p.Inset, 0.12f, 0.12f + PlateRise, p.Bevel, AllEdges, true, trim, trim, StripTrim, h);
                    break;
                case KitShape.Framed:
                {
                    float r = p.Relief, pz = Mathf.Max(KitCatalog.Skin, r - PaneBack - 0.1f), i = p.Bevel;
                    Color32 ring = p.Window ? mass : trim; int ringStrip = p.Window ? StripPanel : StripTrim;   // a window's frame is the wall's own colour, its bevel and reveal the trim
                    // a furnace band joined to its neighbours runs its opening to the bay's edge on that side, with no bevel there (one strip)
                    bool jl = (it.Join & 1) != 0, jr = (it.Join & 2) != 0;
                    float bl = jl ? 0f : i, br = jr ? 0f : i;
                    Panel(0, w, 0, h, 0, r, p.Bevel, (jl ? 0 : L) | (jr ? 0 : R) | Bo | T, false, trim, trim, StripTrim, h);
                    // the frame's face: a ring from the bevel's inner edge to the opening
                    Quad(P(bl, i, r), P(w - br, i, r), P(oxb, oya, r), P(oxa, oya, r), Vector3.forward, ring, ringStrip, 0, false);
                    Quad(P(oxa, oyb, r), P(oxb, oyb, r), P(w - br, h - i, r), P(bl, h - i, r), Vector3.forward, ring, ringStrip, 0, false);
                    if (oxa > bl + 1e-4f) Quad(P(bl, i, r), P(oxa, oya, r), P(oxa, oyb, r), P(bl, h - i, r), Vector3.forward, ring, ringStrip, 0, false);
                    if (w - br > oxb + 1e-4f) Quad(P(oxb, oya, r), P(w - br, i, r), P(w - br, h - i, r), P(oxb, oyb, r), Vector3.forward, ring, ringStrip, 0, false);
                    // the reveal, then the pane (the furnace glow, a window's glass, or the door leaf)
                    if (!jl) Quad(P(oxa, oya, r), P(oxa, oya, pz), P(oxa, oyb, pz), P(oxa, oyb, r), Vector3.right, trim, StripTrim, 0, false);
                    if (!jr) Quad(P(oxb, oya, r), P(oxb, oya, pz), P(oxb, oyb, pz), P(oxb, oyb, r), Vector3.left, trim, StripTrim, 0, false);
                    Quad(P(oxa, oya, r), P(oxb, oya, r), P(oxb, oya, pz), P(oxa, oya, pz), Vector3.up, trim, StripTrim, 0, false);
                    Quad(P(oxa, oyb, r), P(oxb, oyb, r), P(oxb, oyb, pz), P(oxa, oyb, pz), Vector3.down, trim, StripTrim, 0, false);
                    Face(oxa, oxb, oya, oyb, pz, PaneColour(p, it, mass), p.Glow || p.Window ? StripPane : StripDoor, h, p.Glow || p.Window);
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

        // A blank bay at LOD1 keeps the trim bands LOD0 draws across its whole width, flat on its face, so a belt or plinth line does not
        // break into dashes at the LOD0 ring where window and door bays (GLB LOD1s) keep theirs: the bands the bay's LOD0 GLB carries, or
        // the code-built panel's plinth (base) and rail (VRail). A pilaster is not a band: LOD1 drops it, as before.
        static void Belts1(KitPiece p, in KitInstance it, float w, float h, Color32 trim)
        {
            float z = KitCatalog.Skin + 0.01f;
            var src = Resolve(p, it, 0);
            if (src != null)
            {
                float k = h / Nominal(src.Size.y);
                foreach (var b in BeltsOf(src)) Face(0, w, Mathf.Max(0f, b.x * k), Mathf.Min(h, b.y * k), z, trim, StripTrim, 0, false);
                return;
            }
            float plinth = it.Zone == KitZone.Base ? Mathf.Min(1.2f, h * 0.25f) : 0f;
            if (plinth > 0f) Face(0, w, 0, plinth, z, trim, StripTrim, 0, false);
            if (it.Variant == KitPlan.VRail) Face(0, w, h * 0.5f - 0.25f, h * 0.5f + 0.25f, z, trim, StripTrim, 0, false);
        }

        /// The authored trim bands of a GLB piece: front-facing trim triangles grouped by their height range, kept where they cover 90 % of
        /// the piece's width, merged (low and high y). Tests compare them with the LOD1 bay.
        public static List<Vector2> GlbBelts(string name) { var s = Load(Prefix + name + "-lod0"); return s != null ? BeltsOf(s) : new List<Vector2>(); }

        static List<Vector2> BeltsOf(Src s)
        {
            if (s.Belts != null) return s.Belts;
            var rows = new Dictionary<long, List<Vector2>>();
            for (int t = 0; t + 2 < s.Tri.Length; t += 3)
            {
                int a = s.Tri[t], b = s.Tri[t + 1], c = s.Tri[t + 2];
                if (s.Role[a] != RTrim || s.Role[b] != RTrim || s.Role[c] != RTrim) continue;
                if ((s.N[a] + s.N[b] + s.N[c]).normalized.z < 0.9f) continue;   // the face, not its 45 degree bevels
                float y0 = Mathf.Min(s.V[a].y, Mathf.Min(s.V[b].y, s.V[c].y)), y1 = Mathf.Max(s.V[a].y, Mathf.Max(s.V[b].y, s.V[c].y));
                float x0 = Mathf.Min(s.V[a].x, Mathf.Min(s.V[b].x, s.V[c].x)), x1 = Mathf.Max(s.V[a].x, Mathf.Max(s.V[b].x, s.V[c].x));
                if (y1 - y0 < 0.02f) continue;
                long key = (long)Mathf.Round(y0 * 100f) * 100000L + (long)Mathf.Round(y1 * 100f);
                if (!rows.TryGetValue(key, out var xs)) rows[key] = xs = new List<Vector2>();
                xs.Add(new Vector2(x0, x1));
            }
            var bands = new List<Vector2>();
            float width = s.Size.x - Mathf.Min(0f, s.Lo.x);
            foreach (var kv in rows)
            {
                var xs = kv.Value; xs.Sort((m, n) => m.x.CompareTo(n.x));
                float cover = 0f, lo = xs[0].x, hi = xs[0].y;
                for (int i = 1; i < xs.Count; i++)
                {
                    if (xs[i].x > hi) { cover += hi - lo; lo = xs[i].x; hi = xs[i].y; } else hi = Mathf.Max(hi, xs[i].y);
                }
                cover += hi - lo;
                if (cover >= 0.9f * width) bands.Add(new Vector2((kv.Key / 100000L) / 100f, (kv.Key % 100000L) / 100f));
            }
            bands.Sort((m, n) => m.x.CompareTo(n.x));
            var merged = new List<Vector2>();
            foreach (var b in bands)
            {
                if (merged.Count > 0 && b.x <= merged[merged.Count - 1].y + 1e-3f) merged[merged.Count - 1] = new Vector2(merged[merged.Count - 1].x, Mathf.Max(merged[merged.Count - 1].y, b.y));
                else merged.Add(b);
            }
            s.Belts = merged;
            return merged;
        }

        // A framed piece's opening (piece metres): a window by its variant (standard, small, slit), the furnace band (to the bay's edge on a
        // joined side), the roller door (most of its 8 x 8 m) or the personnel door (a narrow leaf from just above the street).
        static void Opening(KitPiece p, in KitInstance it, float w, float h, out float xa, out float xb, out float ya, out float yb)
        {
            float m = Mathf.Min(p.Inset, Mathf.Min(w, h) * 0.25f), mx = m, my = m;
            if (p.Window && it.Variant == KitPlan.VSmall) { mx = Mathf.Min(1.1f, w * 0.3f); my = Mathf.Min(1.0f, h * 0.3f); }
            else if (p.Window && it.Variant == KitPlan.VSlit) { mx = Mathf.Min(1.55f, w * 0.4f); my = Mathf.Min(0.45f, h * 0.2f); }
            xa = mx; xb = w - mx; ya = my; yb = h - my;
            if (p.Glow) { if ((it.Join & 1) != 0) xa = 0f; if ((it.Join & 2) != 0) xb = w; }
            int k = KitCatalog.IndexOf(p.Id);
            if (k == KitCatalog.BayLoadingDoor4 || k == KitCatalog.DoorMetalSide) { xa = w * 0.5f - 0.9f; xb = w * 0.5f + 0.9f; ya = 0.3f; yb = Mathf.Min(h - 1f, 3.4f); }
        }

        // A framed piece's pane: the furnace band and every window are the glow material (the amber in the vertex colour, the alpha the
        // pane's roll, PaneGlow); a neon shopfront's display the neon hue, always lit; a door leaf is the wall's colour.
        static Color32 PaneColour(KitPiece p, in KitInstance it, Color32 mass) =>
            NeonInk(it) >= 0 ? NeonGlow((byte)NeonInk(it)) : p.Glow || p.Window ? PaneGlow(p, it) : mass;

        /// The neon ink a shopfront's display draws in (Ink.NeonPink for KitPlan.VNeonPink, Ink.NeonCyan for VNeonCyan on a
        /// bay-workshop-front), or -1: shop neon is a housing base's only (section 13 rule 5).
        public static int NeonInk(in KitInstance it) =>
            it.Piece != KitCatalog.BayWorkshopFront || it.Zone != KitZone.Base ? -1 : it.Variant == KitPlan.VNeonPink ? Hardlight.Gen.Ink.NeonPink : it.Variant == KitPlan.VNeonCyan ? Hardlight.Gen.Ink.NeonCyan : -1;

        // ---- the one glow material (budget ruling 2026-11-21, item 3; tech-artist 2b19bb38, HlInkLit _EmissionFromVertex): its emission
        // is the vertex rgb times its grey gain (GlowGain, the material's _EmissionColor), so a glow vertex carries the linear HDR glow over
        // the gain, rounded to a byte; the alpha stays the night schedule's roll (255 always lit).
        /// The glow material's gain: _EmissionColor (GlowGain, GlowGain, GlowGain), set raw with SetVector.
        public const float GlowGain = 3.4f;
        /// A glow vertex: the linear HDR glow over GlowGain in rgb, the roll in alpha.
        public static Color32 GlowVertex(Color hdrLinear, byte a) => new Color32(GlowByte(hdrLinear.r), GlowByte(hdrLinear.g), GlowByte(hdrLinear.b), a);
        static byte GlowByte(float v) => (byte)Mathf.Clamp(Mathf.RoundToInt(v / GlowGain * 255f), 0, 255);
        static bool glowSet; static Color32 amberGlow, pinkGlow, cyanGlow;
        static void GlowInit()
        {
            if (glowSet) return;
            amberGlow = GlowVertex(DistrictView.KitAmber.linear, 255);   // the furnace amber at gain 1, as the old glow material's _EmissionColor
            pinkGlow = GlowVertex((RawRgb(Hardlight.Gen.Ink.Rgb[Hardlight.Gen.Ink.NeonPink]) * BoardPalette.Glow(Hardlight.Gen.Ink.NeonPink)).linear, Feel.HlLook.KitAlwaysLit);
            cyanGlow = GlowVertex((RawRgb(Hardlight.Gen.Ink.Rgb[Hardlight.Gen.Ink.NeonCyan]) * BoardPalette.Glow(Hardlight.Gen.Ink.NeonCyan)).linear, Feel.HlLook.KitAlwaysLit);
            glowSet = true;
        }
        static Color RawRgb(uint k) => new Color(((k >> 16) & 255) / 255f, ((k >> 8) & 255) / 255f, (k & 255) / 255f);
        /// The amber glow vertex (rgb; alpha 255): the furnace band, windows and north lights.
        public static Color32 AmberGlow { get { GlowInit(); return amberGlow; } }
        /// A shop neon's glow vertex (always lit): pink or cyan, today's neon material emission (c x 1.7, linear) over the gain.
        public static Color32 NeonGlow(byte ink) { if (FoundryPalette.Active) return GlowVertex((FoundryPalette.Neon(ink) * BoardPalette.Glow(ink)).linear, Feel.HlLook.KitAlwaysLit); GlowInit(); return ink == Hardlight.Gen.Ink.NeonCyan ? cyanGlow : pinkGlow; }

        /// A glow-submesh vertex of a pane: the amber, its alpha the night schedule's roll (HlInkLit _KitWin; HlLook.KitWindowOn is the twin):
        /// 255 always lit (the furnace band), a window's or north light's roll otherwise (HlLook.KitRollAlpha of KitInstance.Roll, 0..251), so
        /// never every pane at once.
        public static Color32 PaneGlow(KitPiece p, in KitInstance it)
        {
            var c = p.NorthLight ? NorthGlow : AmberGlow; c.a = p.Glow ? Feel.HlLook.KitAlwaysLit : Feel.HlLook.KitRollAlpha(it.Roll); return c;
        }

        /// Look pass 2026-11-21 (sawtooth glare): every north light lights at night, and its vertical pane runs the tooth's full height, so at
        /// the window gain a hall roof read as one yellow sheet from any raised camera. A north light's glow vertex is the amber at NorthGlowScale
        /// (the emission scales, the albedo keeps the hue): a warm line per tooth in the grade, under the walls' windows. 1 = as before.
        public const float NorthGlowScale = 0.35f;
        public static Color32 NorthGlow { get { var a = AmberGlow; return new Color32((byte)Mathf.RoundToInt(a.r * NorthGlowScale), (byte)Mathf.RoundToInt(a.g * NorthGlowScale), (byte)Mathf.RoundToInt(a.b * NorthGlowScale), 255); } }

        // ---- the glow binds set F's atlas: a housing piece's glow faces read F's rows (budget ruling item 3: "H glazing and neon map to F's
        // glazing and flat rows"; no H-atlas glow copy). Rows from trim_layout.json and trim_layout_h.json (2048 px, y down; pinned by
        // HardlightFoundryKitTests against both files): H glazing (y 384-640) onto F glazing (y 512-768), the H display glow (y 1408-1536)
        // onto F's glow row (y 768-896); a glow face on any other H row takes F's glow row's middle.
        public const float HGlazingV0 = 1f - 640f / 2048f, HGlazingV1 = 1f - 384f / 2048f, FGlazingV0 = 1f - 768f / 2048f, FGlazingV1 = 1f - 512f / 2048f;
        public const float HGlowV0 = 1f - 1536f / 2048f, HGlowV1 = 1f - 1408f / 2048f, FGlowV0 = 1f - 896f / 2048f, FGlowV1 = 1f - 768f / 2048f;
        /// The V on set F's atlas a housing glow vertex at H atlas V v reads.
        public static float GlowV(float v) =>
            v >= HGlazingV0 && v <= HGlazingV1 ? v - HGlazingV0 + FGlazingV0 : v >= HGlowV0 && v <= HGlowV1 ? v - HGlowV0 + FGlowV0 : (FGlowV0 + FGlowV1) * 0.5f;

        // A fire escape floor (code-built stand-in): its deck at the floor line, 1.5 m out, and the outer rail, a metre high.
        static void Escape(in KitInstance it, KitPiece p, Color32 col)
        {
            float w = it.W, d = p.Relief, y = 0.05f;
            QuadV(P(0, y, KitCatalog.Skin), P(w, y, KitCatalog.Skin), P(w, y, d), P(0, y, d), Vector3.up, col, StripTrim, 0.5f, 0.5f, 0.5f, 0.5f, false);
            Quad(P(0, y, d), P(w, y, d), P(w, 1f, d), P(0, 1f, d), Vector3.forward, col, StripTrim, 0, false);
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

        // A pipe: a square section PipeW wide standing PipeZ0 off the wall, out to the piece's relief; a downpipe straddles its bay line
        // (x = 0) from the instance's foot to its top, a run lies along the floor line across its bay. Its back is never seen.
        static void Pipe(in KitInstance it, KitPiece p, Color32 col)
        {
            float z0 = PipeZ0, z1 = p.Relief, hw = PipeW * 0.5f;
            if (it.Variant == KitPlan.VDown)
            {
                float x0 = -hw, x1 = hw, y0 = 0f, y1 = it.Hgt;
                Quad(P(x0, y0, z1), P(x1, y0, z1), P(x1, y1, z1), P(x0, y1, z1), Vector3.forward, col, StripTrim, 0, false);
                Quad(P(x0, y0, z0), P(x0, y0, z1), P(x0, y1, z1), P(x0, y1, z0), Vector3.left, col, StripTrim, 0, false);
                Quad(P(x1, y0, z0), P(x1, y0, z1), P(x1, y1, z1), P(x1, y1, z0), Vector3.right, col, StripTrim, 0, false);
            }
            else
            {
                float x0 = 0f, x1 = it.W, y0 = 0.5f - hw, y1 = 0.5f + hw;
                Quad(P(x0, y0, z1), P(x1, y0, z1), P(x1, y1, z1), P(x0, y1, z1), Vector3.forward, col, StripTrim, 0, false);
                Quad(P(x0, y1, z0), P(x1, y1, z0), P(x1, y1, z1), P(x0, y1, z1), Vector3.up, col, StripTrim, 0, false);
                Quad(P(x0, y0, z0), P(x1, y0, z0), P(x1, y0, z1), P(x0, y0, z1), Vector3.down, col, StripTrim, 0, false);
            }
        }

        // A tooth cap: a shell over the tooth's box (x along the hall, z across the tooth), chamfered along its top edges at LOD0. Its top and
        // back are the Rust roof (the roof strip, V across the top and up the back, section 13 Roofs); its north face is the north light, on
        // the glow material with the tooth's roll (dark glass by day, WinWarm at night: kr0, 2026-11-20); an end at the hall's wall (Wrap) is
        // closed flush with it.
        /// How deep the north light's glazed head runs along the top of a tooth cap (metres from its north edge).
        public const float NorthHead = 1.4f;
        static void Cap(in KitInstance it, KitPiece p, bool low, Color32 rust)
        {
            float w = it.W, d = it.Depth, r = low ? KitCatalog.Skin : p.Relief, b = low ? 0f : p.Bevel;
            float x0 = (it.Wrap & 1) != 0 ? -KitCatalog.Skin : 0f, x1 = (it.Wrap & 2) != 0 ? w + KitCatalog.Skin : w;
            float zl = -r, zh = d + r, yt = it.Hgt + r, zg = zh - b - NorthHead;
            // the top: the Rust roof, then the glazed head along the north edge (NorthHead deep, the same roll as the north face), so the north
            // light reads from above at any camera yaw: the vertical pane faces north only, so from the south (the s2b high capture) every pane
            // was a back face, and from the north under 37 degrees the next slope hides it
            var pane = PaneGlow(p, it);
            QuadV(P(x0, yt, zl + b), P(x1, yt, zl + b), P(x1, yt, zg), P(x0, yt, zg), Vector3.up, rust, StripRoof, 0f, 0f, 1f, 1f, false);
            Quad(P(x0, yt, zg), P(x1, yt, zg), P(x1, yt, zh - b), P(x0, yt, zh - b), Vector3.up, pane, StripPane, 0, true);
            if (b > 0f)
            {
                Quad(P(x0, yt - b, zl), P(x1, yt - b, zl), P(x1, yt, zl + b), P(x0, yt, zl + b), new Vector3(0, 1, -1), rust, StripTrim, 0, false);
                Quad(P(x0, yt - b, zh), P(x1, yt - b, zh), P(x1, yt, zh - b), P(x0, yt, zh - b), new Vector3(0, 1, 1), pane, StripPane, 0, true);   // the glazing runs over the north chamfer
            }
            Quad(P(x0, 0, zl), P(x1, 0, zl), P(x1, yt - b, zl), P(x0, yt - b, zl), Vector3.back, rust, StripRoof, yt, false);
            Quad(P(x0, 0, zh), P(x1, 0, zh), P(x1, yt - b, zh), P(x0, yt - b, zh), Vector3.forward, pane, StripPane, yt, true);
            for (int end = 0; end < 2; end++)
            {
                if ((it.Wrap & (1 << end)) == 0) continue;
                float x = end == 0 ? x0 : x1; var hint = end == 0 ? Vector3.left : Vector3.right;
                Quad(P(x, 0, zl), P(x, yt - b, zl), P(x, yt - b, zh), P(x, 0, zh), hint, rust, StripTrim, 0, false);
                if (b > 0f) Quad(P(x, yt - b, zl), P(x, yt, zl + b), P(x, yt, zh - b), P(x, yt - b, zh), hint, rust, StripTrim, 0, false);
            }
        }

        // The slope over a roof gap: from the roof (just off the last tooth's glazing) up to the next tooth's top (its cap's crest), so the
        // roof reads as slope, crest, glazed drop; the Rust roof strip, its head at the ridge; an end at the hall's wall is a closed triangle.
        static void Slope(in KitInstance it, KitPiece p, bool low, Color32 col)
        {
            float w = it.W, r = low ? KitCatalog.Skin : p.Relief;
            float x0 = (it.Wrap & 1) != 0 ? -KitCatalog.Skin : 0f, x1 = (it.Wrap & 2) != 0 ? w + KitCatalog.Skin : w;
            float za = r, zb = it.Depth - r, yb = it.Hgt + r, ya = KitCatalog.Skin;
            Quad(P(x0, ya, za), P(x1, ya, za), P(x1, yb, zb), P(x0, yb, zb), new Vector3(0, 1, -1), col, StripRoof, yb, false);
            for (int end = 0; end < 2; end++)
            {
                if ((it.Wrap & (1 << end)) == 0) continue;
                float x = end == 0 ? x0 : x1; var hint = end == 0 ? Vector3.left : Vector3.right;
                Tri(P(x, ya, za), P(x, yb, zb), P(x, ya, zb), hint, col);
            }
        }

        // A roof deck (a cornice or parapet laid on the roof, KitPlan.VDeck or VWalk): flat, a skin over the roof cells. The deck is the Rust
        // roof strip, V fitted across 2 m sheets (LOD0 one quad a 2 m row, LOD1 one quad); the walk ring is the walk colour on the panel strip.
        static void Deck(in KitInstance it, bool low, Color32 rust, Color32 walk)
        {
            float w = it.W, d = it.Depth, y = KitCatalog.Skin;
            if (it.Variant == KitPlan.VWalk) { QuadV(P(0, y, 0), P(w, y, 0), P(w, y, d), P(0, y, d), Vector3.up, walk, StripPanel, 0f, 0f, 1f, 1f, false); return; }
            if (low) { QuadV(P(0, y, 0), P(w, y, 0), P(w, y, d), P(0, y, d), Vector3.up, rust, StripRoof, 0f, 0f, 1f, 1f, false); return; }
            for (float z = 0f; z < d - 1e-3f; z += DeckSheet)
            {
                float z1 = Mathf.Min(d, z + DeckSheet);
                QuadV(P(0, y, z), P(w, y, z), P(w, y, z1), P(0, y, z1), Vector3.up, rust, StripRoof, 0f, 0f, (z1 - z) / DeckSheet, (z1 - z) / DeckSheet, false);
            }
        }
        public const float DeckSheet = 2f;   // the roof strip's height in metres (trim_layout.json `roof`, 256 px at 128 px/m)

        // A canopy post (code-built stand-in): a square column near the canopy's outer edge, from the street to the canopy.
        static void Post(in KitInstance it, KitPiece p, Color32 col)
        {
            float z1 = p.Relief - 0.08f, z0 = z1 - 0.32f, x0 = 0.34f, x1 = 0.66f, y1 = it.Hgt;
            Quad(P(x0, 0, z1), P(x1, 0, z1), P(x1, y1, z1), P(x0, y1, z1), Vector3.forward, col, StripTrim, 0, false);
            Quad(P(x0, 0, z0), P(x1, 0, z0), P(x1, y1, z0), P(x0, y1, z0), Vector3.back, col, StripTrim, 0, false);
            Quad(P(x0, 0, z0), P(x0, 0, z1), P(x0, y1, z1), P(x0, y1, z0), Vector3.left, col, StripTrim, 0, false);
            Quad(P(x1, 0, z0), P(x1, 0, z1), P(x1, y1, z1), P(x1, y1, z0), Vector3.right, col, StripTrim, 0, false);
        }

        // One triangle in piece space, turned to face hint, with its own three vertices (hard normals).
        static void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 hint, Color32 col)
        {
            var n = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(n, hint) < 0f) { var t = b; b = c; c = t; n = -n; }
            var wn = (ax * n.x + Vector3.up * n.y + ou * n.z).normalized;
            int i0 = buf.V.Count;
            Vert(a, wn, col, StripTrim, 0); Vert(b, wn, col, StripTrim, 0); Vert(c, wn, col, StripTrim, 0);
            setL.Add(i0); setL.Add(i0 + 1); setL.Add(i0 + 2);
        }

        // One quad in piece space, turned to face hint, with its own four vertices (hard normals). vh > 0 maps the strip over the piece
        // (u = metres / 4, v = height / vh inside the strip); vh = 0 takes the strip's flat middle.
        static void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 hint, Color32 col, int strip, float vh, bool glow)
        {
            var n = Vector3.Cross(b - a, d - a);
            if (Vector3.Dot(n, hint) < 0f) { var t = b; b = d; d = t; n = -n; }
            var wn = (ax * n.x + Vector3.up * n.y + ou * n.z).normalized;
            int i0 = buf.V.Count;
            var tab = glow ? stripV : sv;   // the glow material binds set F's atlas: a glow face reads F's strips
            Vert(a, wn, col, strip, vh, tab); Vert(b, wn, col, strip, vh, tab); Vert(c, wn, col, strip, vh, tab); Vert(d, wn, col, strip, vh, tab);
            var list = glow ? glowL : setL;
            if (glow && neon) buf.NeonIndices += 6;
            list.Add(i0); list.Add(i0 + 1); list.Add(i0 + 2); list.Add(i0); list.Add(i0 + 2); list.Add(i0 + 3);
        }

        static void Vert(Vector3 p, Vector3 wn, Color32 col, int strip, float vh) => Vert(p, wn, col, strip, vh, sv);
        static void Vert(Vector3 p, Vector3 wn, Color32 col, int strip, float vh, float[] t)
        {
            buf.V.Add(org + ax * p.x + Vector3.up * p.y + ou * p.z);
            buf.N.Add(wn); buf.C.Add(col);
            float lo = t[strip * 2], hi = t[strip * 2 + 1];
            buf.Uv.Add(vh > 0f ? new Vector2(p.x / KitCatalog.Bay + uShift, lo + (hi - lo) * Mathf.Clamp01(p.y / vh)) : new Vector2(0.5f, (lo + hi) * 0.5f));
        }

        // One quad with its V given per corner (0..1 inside the strip) and U along x (4 m a tile, plus the roof's shift): a horizontal face.
        static void QuadV(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 hint, Color32 col, int strip, float va, float vb, float vc, float vd, bool glow)
        {
            var n = Vector3.Cross(b - a, d - a);
            if (Vector3.Dot(n, hint) < 0f) { var t = b; b = d; d = t; n = -n; float tv = vb; vb = vd; vd = tv; }
            var wn = (ax * n.x + Vector3.up * n.y + ou * n.z).normalized;
            var tab = glow ? stripV : sv;   // a glow face reads set F's strips (the glow binds F's atlas)
            float lo = tab[strip * 2], hi = tab[strip * 2 + 1];
            int i0 = buf.V.Count;
            void V(Vector3 p, float v) { buf.V.Add(org + ax * p.x + Vector3.up * p.y + ou * p.z); buf.N.Add(wn); buf.C.Add(col); buf.Uv.Add(new Vector2(p.x / KitCatalog.Bay + uShift, lo + (hi - lo) * Mathf.Clamp01(v))); }
            V(a, va); V(b, vb); V(c, vc); V(d, vd);
            var list = glow ? glowL : setL;
            if (glow && neon) buf.NeonIndices += 6;
            list.Add(i0); list.Add(i0 + 1); list.Add(i0 + 2); list.Add(i0); list.Add(i0 + 2); list.Add(i0 + 3);
        }
    }
}
