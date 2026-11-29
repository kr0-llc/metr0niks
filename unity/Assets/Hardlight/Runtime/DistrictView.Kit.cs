using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using RInk = Hardlight.Gen.Ink;

namespace Hardlight.Runtime
{
    // The Foundry Belt building kit as a view layer (kit plan slices 1 and 2, TDD-D52 proposed; design/city-planning.md section 13): skins on the
    // halls, flank shed, smelter, scale house and spire base, behind `look kit` (Dressing.LookProfile.Kit, on by default; `look old` is today's district exactly).
    // The sim's voxels stay the truth: nothing here writes a cell, a collider or a rule. KitPlan says which piece goes where (from the same
    // seed, on its own stream); KitMeshes writes the pieces; this file merges them into one mesh per 64 m kit chunk, per LOD, with a submesh
    // per material (the set material and the glow), and picks the LOD from the camera SetLens hands over: LOD1 is merged for every chunk at
    // load, LOD0 on demand inside its ring (one merge a frame) and freed outside it, and past the LOD1 ring the voxel face is the impostor.
    // A chunk that falls or breaks drops the instances it owns and their kit chunk is merged again; the falling piece and the rubble are
    // voxels, as ever. The skins hide while the columns draw the Netsight hologram (Override, or NetsightView's ColumnSwap).
    public sealed partial class DistrictView
    {
        sealed class FoundryKitChunk
        {
            public int Key; public readonly List<int> Items = new List<int>();
            public GameObject Go0, Go1; public Mesh Mesh0, Mesh1; public int Tris0, Tris1, Verts0, Verts1;
            public bool Dirty; public int Lod = 1; public float X0, Z0;
            public bool HasF;   // the last merge drew set F (the ground pieces may join it: DistrictView.Ground)
        }

        /// <summary>Where the Foundry's layout comes from when the district's level carries none (slice 2: the level's own unhashed
        /// `RaidLevel.Foundry` reference, so no second FoundryGen.Generate; a test may set this to supply one). Null by default.</summary>
        public static System.Func<int, FoundryLevel> FoundryLayout;
        /// <summary>The WebGL rings and budget (a test sets it; null follows the platform).</summary>
        public static bool? FoundryKitWeb;

        Transform fkRoot; KitPlanResult fkPlan; bool[] fkAlive; int fkLive;
        readonly Dictionary<int, FoundryKitChunk> fkChunks = new Dictionary<int, FoundryKitChunk>();
        readonly List<FoundryKitChunk> fkList = new List<FoundryKitChunk>();
        readonly Dictionary<int, List<int>> fkByOwner = new Dictionary<int, List<int>>();
        readonly HashSet<Material> fkStreet = new HashSet<Material>();
        readonly KitBuffer fkBuf = new KitBuffer();
        bool fkWorks;   // the works palette as the kit was last merged (FoundryPalette.Active)
        readonly Color32[] fkColour = new Color32[Bands * 64 * 3]; readonly bool[] fkColourSet = new bool[Bands * 64 * 3];
        Material[] fkMats; Texture2D fkAtlas, fkAtlasH; bool fkAtlasOwned; MeshRenderer fkProbe;
        readonly Dictionary<int, Material[]> fkMatsBy = new Dictionary<int, Material[]>();   // a chunk's materials by the mask of its non-empty slots
        readonly List<int> fkSlots = new List<int>();
        bool fkHidden, fkKinds, fkWarm, fkEyeSet; Vector3 fkEye;

        /// <summary>The kit's glow (furnace band, lit windows, north lights): the furnace amber (ASSET-081 round 4, proposed working hex, moved from #ffa940 to #ffb82a so its hue is 8+ degrees off Sodium #ff9a2e, lamps only;
        /// tech-artist slice 2b change 1), in sRGB; the material converts it to linear, as the columns' _BaseColor.</summary>
        public static readonly Color KitAmber = BoardPalette.Hex("ffb82a");
        /// <summary>`look kitwalls warm` (coordinator's interim, kr0 to pick): a hall's wall mass and trim, warm (concept A's rust-brown
        /// greige) instead of Slate and Rust; roofs stay the Rust texture. sRGB; the vertex colour is converted to linear (KitWarm).</summary>
        public static readonly Color KitWarmMass = BoardPalette.Hex("94775f"), KitWarmTrim = BoardPalette.Hex("5e4536");

        public bool FoundryKitMounted => fkRoot != null;
        /// <summary>Instances the plan placed, and those still standing (a fallen or broken chunk drops its own).</summary>
        public int FoundryKitPlaced => fkPlan != null && fkRoot != null ? fkPlan.Instances.Count : 0;
        public int FoundryKitLive => fkRoot != null ? fkLive : 0;
        public int FoundryKitChunks => fkList.Count;
        /// <summary>Materials the kit draws with: set F, the one glow (furnace, windows, north lights, both shop-neon hues by vertex colour)
        /// and set H (housing, slice 4b): KitBuffer's slots; a chunk's renderer carries only the slots it uses.</summary>
        public int FoundryKitMaterials => fkRoot != null && fkMats != null ? fkMats.Length : 0;
        /// <summary>Triangles of the merged LOD1 meshes (every chunk) and of the LOD0 meshes built now.</summary>
        public int FoundryKitTriangles1 { get { int n = 0; foreach (var c in fkList) n += c.Tris1; return n; } }
        public int FoundryKitTriangles0 { get { int n = 0; foreach (var c in fkList) if (c.Mesh0 != null) n += c.Tris0; return n; } }
        /// <summary>Kit renderers drawing now (one a chunk at most: its LOD0 or its LOD1).</summary>
        public int FoundryKitRenderers { get { int n = 0; if (fkHidden) return 0; foreach (var c in fkList) { if (c.Go0 != null && c.Go0.activeSelf) n++; if (c.Go1 != null && c.Go1.activeSelf) n++; } return n; } }
        public bool FoundryKitHidden => fkHidden;
        /// <summary>The plan the kit was mounted from (tests).</summary>
        public KitPlanResult FoundryKitPlan => fkRoot != null ? fkPlan : null;
        /// <summary>Milliseconds the last mount spent on the layout and plan, and on the LOD1 merge of every chunk (the load budget rows).</summary>
        public double FoundryKitPlanMs { get; private set; }
        public double FoundryKitMergeMs { get; private set; }
        /// <summary>True when the kit draws with the trim atlas asset (ASSET-081), false with the placeholder it made (and owns).</summary>
        public bool FoundryKitAtlasAsset => fkAtlas != null && !fkAtlasOwned;
        /// <summary>True when the housing set draws with its own atlas asset (ASSET-086, `foundry-kit-h-trim`).</summary>
        public bool FoundryKitAtlasHAsset => fkAtlasH != null && fkAtlasH != fkAtlas;
        /// <summary>A material slot's material (KitBuffer.SetF, GlowF, SetH; tests).</summary>
        public Material FoundryKitMaterial(int slot) => fkMats != null && slot >= 0 && slot < fkMats.Length ? fkMats[slot] : null;
        /// <summary>The kit's set and glow materials (tests: _KitWin on the glow only).</summary>
        public Material FoundryKitSetMaterial => fkMats != null ? fkMats[0] : null;
        public Material FoundryKitGlowMaterial => fkMats != null && fkMats.Length > 1 ? fkMats[1] : null;
        /// <summary>The facade kind a column material draws now (tests: kind 6 on the Foundry hall walls while the kit is mounted).</summary>
        public int FacadeKindNow(Dressing.Band band, byte ink) => inkMats != null ? Mathf.RoundToInt(inkMats[(int)band][ink].GetFloat(FacadeKindId)) : -1;
        /// The facade kind a column material falls back to off the Foundry halls (_FacadeParams.w; tests: the band's own kind under kind 6).
        public int FacadeFallbackNow(Dressing.Band band, byte ink) => inkMats != null ? Mathf.RoundToInt(inkMats[(int)band][ink].GetVector(FacadeParamsId).w) : -1;
        static readonly int KitWinId = Shader.PropertyToID("_KitWin");
        /// <summary>HlFacade's Foundry hall kind (tech-artist slice 2b): the kit's far match on the hall walls' voxel face past the kit ring.</summary>
        public const int FacadeKindFoundryHall = 6;

        static bool KitWeb => FoundryKitWeb ?? Application.platform == RuntimePlatform.WebGLPlayer;

        void OnEnable() { LookProfile.Changed -= OnKitLook; LookProfile.Changed += OnKitLook; if (district != null && district.Level != null) Dressing.FoundryPalette.Level = district.Level.Profile == ProfileId.FoundryBelt; }
        void OnDisable() { LookProfile.Changed -= OnKitLook; Dressing.FoundryPalette.Level = false; }   // no stale Foundry flag once the view is gone

        // `look kit on|off` mounts or unmounts; a `look kinds` flip changes the district's colour blocks, so the skins are merged again.
        void OnKitLook()
        {
            if (district == null) return;
            GroundLook();   // `look ground` and `look quality` (DistrictView.Ground.cs)
            bool wk = FoundryPalette.Active; bool worksFlip = wk != fkWorks; fkWorks = wk;
            if (worksFlip) { Recolour(); Feel.HlFacadeHalls.SyncWarm(); }
            if (worksFlip || LookProfile.Kit != FoundryKitMounted || (FoundryKitMounted && (fkKinds != LookProfile.Kinds || fkWarm != LookProfile.KitWarm))) MountFoundryKit();
            else if (FoundryKitMounted && HeroesWanted != FoundryHeroesMounted) MountHeroes();   // `look heroes on|off` (DistrictView.Heroes.cs)
        }

        /// <summary>The `look` switch hook (OnEnable subscribes it to LookProfile.Changed; EditMode tests, which run no OnEnable, call it).</summary>
        public void FoundryKitLookChanged() => OnKitLook();

        void UnmountFoundryKit()
        {
            UnmountLandmarks();   // slice 3: the landmarks in replace mode (DistrictView.Landmarks.cs)
            UnmountHeroes();      // industrial scale slice A: the heroes past the north edge (DistrictView.Heroes.cs)
            foreach (var c in fkList) { if (c.Mesh0 != null) Gone(c.Mesh0); if (c.Mesh1 != null) Gone(c.Mesh1); }
            if (fkRoot != null) Gone(fkRoot.gameObject);
            if (fkOverlayMat != null) { Gone(fkOverlayMat); fkOverlayMat = null; }
            fkRoot = null; fkList.Clear(); fkChunks.Clear(); fkByOwner.Clear(); fkAlive = null; fkLive = 0; fkHidden = false; fkProbe = null;
            KitFacade();
        }

        // The hall walls' facade (HlFacade kind 6) while the kit stands, the kind's own facade otherwise. Column materials are one per band and
        // wall byte, so kind 6 goes on the Slate material of every band a hall stands in; the shader then draws it only on the hall rects fed
        // here (Feel.HlFacadeHalls: the strip on long faces only) and the band's own kind (_FacadeParams.w) on the shed and other Slate walls.
        readonly List<Rect2> fkHallRects = new List<Rect2>();
        void KitFacade()
        {
            if (inkMats == null) return;
            var on = new bool[Bands];
            fkHallRects.Clear();
            if (fkRoot != null && fkPlan != null && LookProfile.Facade)
                foreach (var b in fkPlan.Buildings)
                    if (b.Kind == KitBuilding.Hall) { fkHallRects.Add(b.Rect); for (int x = b.Rect.X0; x < b.Rect.X1; x++) on[(int)BandAt(x)] = true; }
            Feel.HlFacadeHalls.Feed(fkHallRects);
            FoundryDiscTone();
            for (int b = 0; b < Bands; b++)
            {
                var m = inkMats[b] != null ? inkMats[b][RInk.Slate] : null;
                if (m == null) continue;
                int own = FacadeKindOf((Dressing.Band)b, RInk.Slate);
                m.SetFloat(FacadeKindId, on[b] ? FacadeKindFoundryHall : own);
                var fp = m.GetVector(FacadeParamsId); fp.w = own; m.SetVector(FacadeParamsId, fp);
            }
        }

        // ---- the terminal disc (look pass 2026-11-21): FoundryGen paints the uplink terminal's plaza Podium, which on the Foundry is that disc
        // only; under FLAT its block is #ddd4c0, the brightest ground on the map, so from height it read as a blown-out pale hole next to
        // #4a4656 asphalt. On the Foundry the Podium material takes DiscTone of the way to the street's colour (a concrete pad a value step
        // over the asphalt); the PadPaint ring keeps its glow. Elsewhere (op 1's podium band) the Podium colour is BoardPalette's, untouched.

        /// <summary>How far the Foundry's terminal disc moves from its Podium colour to the street's (0 = today's disc; the A/B).</summary>
        public static float DiscTone = 0.55f;

        /// <summary>The disc's colour: the Podium colour DiscTone (clamped 0..1) of the way to the street colour. Pure: tests read it.</summary>
        public static Color FoundryDiscColour(Color podium, Color street, float tone) { var c = Color.Lerp(podium, street, Mathf.Clamp01(tone)); c.a = podium.a; return c; }

        void FoundryDiscTone()
        {
            bool foundry = district != null && district.Level != null && district.Level.Profile == ProfileId.FoundryBelt;
            for (int b = 0; b < Bands; b++)
            {
                var m = inkMats[b] != null ? inkMats[b][RInk.Podium] : null;
                if (m == null) continue;
                var col = BoardPalette.District(RInk.Podium, Raw(RInk.Rgb[RInk.Podium]), (Band)b);
                if (foundry) col = FoundryDiscColour(col, BoardPalette.District(RInk.Street, Raw(RInk.Rgb[RInk.Street]), (Band)b), DiscTone);
                // the Undercity's podium deck as State concrete (S8, kr0 2026-11-23: the cream slab is the worst thing on the map): the Podium ink material only, view only
                if (district != null && district.Level != null && district.Level.Profile == ProfileId.Undercity && Dressing.UndercityState.Enabled && LookProfile.Undercity) col = Dressing.BoardPalette.Hex(Dressing.UndercityState.DeckGrey);
                m.SetColor("_BaseColor", col);
            }
            // the State civic look on the podium's buildings (round 4, view only): pale concrete, gunmetal, white, small red and sodium accents
            if (district != null && district.Level != null && district.Level.Profile == ProfileId.Undercity && Dressing.UndercityState.Enabled && LookProfile.Undercity && inkMats[(int)Dressing.Band.Podium] != null)
                for (byte i = 1; i < RInk.Rgb.Length; i++)
                {
                    var hex = Dressing.UndercityState.PodiumRole(i); var m = inkMats[(int)Dressing.Band.Podium][i];
                    if (hex == null || m == null) continue;
                    var c = Dressing.BoardPalette.Hex(hex); m.SetColor("_BaseColor", c);
                    if (RInk.Glows(i)) m.SetColor("_EmissionColor", c * Dressing.BoardPalette.Glow(i));
                }
        }

        void MountFoundryKit()
        {
            UnmountFoundryKit();
            if (!LookProfile.Kit || district == null || district.Level == null || district.Level.Profile != ProfileId.FoundryBelt) return;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            int seed = district.Level.Seed; var g = district.Grid;
            // one plan per RaidLevel (KitCover's cache, shared with the dressing), built only from an undamaged grid: a first mount after
            // a break or a fall keeps the voxel look, a restart (a new level, its own alert and mission) builds its own
            fkPlan = KitCover.PlanFor(district, out string why);
            FoundryKitPlanMs = sw.Elapsed.TotalMilliseconds;
            if (fkPlan == null) { if (why != null) Debug.Log($"[kit] foundry kit seed {seed}: {why}, the voxel look stays"); return; }
            if (fkPlan.Instances.Count == 0) return;
            if (fkMats == null) BuildKitMaterials();
            fkKinds = LookProfile.Kinds; fkWarm = LookProfile.KitWarm;
            for (int i = 0; i < fkColourSet.Length; i++) fkColourSet[i] = false;
            fkStreet.Clear();
            if (inkMats != null) foreach (var set in inkMats) foreach (var m in set) if (m != null) fkStreet.Add(m);
            foreach (var c in columns.Values) { fkProbe = c.go.GetComponent<MeshRenderer>(); break; }

            fkRoot = new GameObject("foundry kit").transform;
            fkRoot.SetParent(transform, false);
            int n = fkPlan.Instances.Count;
            fkAlive = new bool[n]; fkLive = 0;
            for (int i = 0; i < n; i++)
            {
                var it = fkPlan.Instances[i];
                // an instance stands only while every chunk behind it stands, in this district as it is now (a view rebuilt mid-raid, or
                // a mission layout that differs from the plan's, leaves a bare voxel face rather than a skin over a hole)
                if (it.DesktopOnly && KitWeb) continue;
                bool ok = it.Free || (it.Cells != null && it.Cells.Length > 0);
                if (ok && !it.Free)
                    foreach (int cell in it.Cells)
                    {
                        int id = cell >= 0 && cell < district.ChunkOf.Length ? district.ChunkOf[cell] : 0;
                        if (id == 0 || g.Cells[cell] == 0) { ok = false; break; }
                        var st = district.Chunks[id].State;
                        if (st == ChunkState.Falling || st == ChunkState.Gone) { ok = false; break; }
                    }
                if (!ok) continue;
                fkAlive[i] = true; fkLive++;
                foreach (int cell in it.Cells)
                {
                    int id = district.ChunkOf[cell];
                    if (!fkByOwner.TryGetValue(id, out var list)) fkByOwner[id] = list = new List<int>();
                    if (list.Count == 0 || list[list.Count - 1] != i) list.Add(i);
                }
                int key = KitPlan.ChunkKey(it);
                if (!fkChunks.TryGetValue(key, out var ch))
                {
                    ch = new FoundryKitChunk { Key = key, X0 = (key % 1024) * KitCatalog.ChunkM, Z0 = (key / 1024) * KitCatalog.ChunkM };
                    fkChunks[key] = ch; fkList.Add(ch);
                }
                ch.Items.Add(i);
            }
            var sw2 = System.Diagnostics.Stopwatch.StartNew();
            foreach (var ch in fkList) MergeKit(ch, 1);       // LOD1 for every chunk at load
            FoundryKitMergeMs = sw2.Elapsed.TotalMilliseconds;
            KitFacade();
            MountLandmarks();     // slice 3: the landmarks in replace mode (DistrictView.Landmarks.cs)
            MountHeroes();        // industrial scale slice A: the heroes past the north edge, view only (DistrictView.Heroes.cs)
            MountFrontageOverlay();
            Debug.Log($"[kit] foundry kit seed {seed}: {fkLive} of {n} instances in {fkList.Count} chunks, layout and plan {FoundryKitPlanMs:0} ms, LOD1 merge {FoundryKitMergeMs:0} ms, {FoundryKitTriangles1} triangles at LOD1");
            KitTick(false);
        }

        void BuildKitMaterials()
        {
            // the trim atlas (ASSET-081) through HlMeshRefs, with its strip table for the code-built stand-ins; the placeholder made in code without it
            fkAtlas = HlMeshRefs.Texture(KitMeshes.AtlasName); fkAtlasOwned = fkAtlas == null;
            var refs = HlMeshRefs.Instance;
            KitMeshes.SetStrips(!fkAtlasOwned && refs != null ? refs.foundryKitStrips : null);
            if (fkAtlasOwned) fkAtlas = KitMeshes.BuildAtlas();
            // the housing atlas (ASSET-086) and its strip table (trim_layout_h.json); without it the housing draws on set F's atlas and strips
            fkAtlasH = HlMeshRefs.Texture(KitMeshes.AtlasNameH);
            bool hOwn = fkAtlasH != null && refs != null && refs.foundryKitStripsH != null && refs.foundryKitStripsH.Length >= 8;
            if (!hOwn) fkAtlasH = fkAtlas;
            KitMeshes.SetStrips(KitSet.H, hOwn ? refs.foundryKitStripsH : !fkAtlasOwned && refs != null ? refs.foundryKitStrips : null);
            var lit = Feel.HlPalette.Lit;
            var set = new Material(lit) { name = "foundry kit f", enableInstancing = true };
            set.SetColor("_BaseColor", Color.white); set.SetFloat("_UseVertexColor", 1f); set.SetTexture("_BaseMap", fkAtlas);
            set.SetColor("_NetColor", new Color(0.27f, 0.88f, 1f, 0f));
            // the one glow material (budget ruling 2026-11-21, item 3; tech-artist 2b19bb38): the furnace band, lit windows, north lights and
            // both shop-neon hues. HlInkLit _EmissionFromVertex 1: the emission is the vertex rgb (KitMeshes.GlowVertex: the linear HDR glow
            // over the gain) times _EmissionColor, a grey gain set raw with SetVector (SetColor would convert it); the albedo the vertex hue.
            // It binds set F's atlas: a housing piece's glow faces read F's glazing and glow rows (KitMeshes.GlowV), so no H copy.
            var glow = new Material(lit) { name = "foundry kit glow", enableInstancing = true };
            glow.SetColor("_BaseColor", Color.white); glow.SetFloat("_UseVertexColor", 1f); glow.SetTexture("_BaseMap", fkAtlas);
            glow.SetFloat(EmissionFromVertexId, 1f);
            glow.SetVector("_EmissionColor", new Vector4(KitMeshes.GlowGain, KitMeshes.GlowGain, KitMeshes.GlowGain, 1f));
            glow.SetColor("_NetColor", new Color(0.27f, 0.88f, 1f, 0f));
            // the night window schedule (tech-artist slice 2b, HlInkLit _KitWin): every glow vertex carries its roll in alpha (KitMeshes.PaneGlow),
            // 255 on the always-lit furnace band and the shop neon, so windows and north lights switch on room by room as the night comes in
            glow.SetFloat(KitWinId, 1f);
            // set H: the set material on the housing atlas (the warm walls switch does not reach it: KitWallColours)
            var setH = new Material(set) { name = "foundry kit h" }; setH.SetTexture("_BaseMap", fkAtlasH);
            fkMats = new[] { set, glow, setH };   // KitBuffer.SetF, GlowF, SetH
            fkMatsBy.Clear();
        }
        static readonly int EmissionFromVertexId = Shader.PropertyToID("_EmissionFromVertex");

        // The materials of a chunk whose non-empty slots are this mask, in slot order (cached: one array per mask).
        Material[] KitMatsFor(int mask)
        {
            if (fkMatsBy.TryGetValue(mask, out var a)) return a;
            var l = new List<Material>();
            for (int k = 0; k < KitBuffer.Slots; k++) if ((mask & (1 << k)) != 0) l.Add(fkMats[k]);
            return fkMatsBy[mask] = l.ToArray();
        }

        // An ink role's colour as the district draws it in that band, in three tone steps, as a vertex colour. Colour-space rule (hardlight-tdd
        // section 9): the columns' _BaseColor is converted to linear by Material.SetColor, a vertex colour reaches HlInkLit raw, so the sRGB
        // palette colour gets its tone step first and is converted to linear last. Tone 1 is exactly the column material's colour.
        Color32 KitColour(byte ink, int x, int tone)
        {
            int band = (int)BandAt(x), t = tone < 0 ? 0 : tone > 2 ? 2 : tone, k = (band * 64 + (ink & 63)) * 3 + t;
            if (!fkColourSet[k])
            {
                var c = BoardPalette.District(ink, Raw(RInk.Rgb[ink < RInk.Rgb.Length ? ink : 0]), (Band)band) * (0.88f + 0.12f * t);
                c.a = 1f; c = c.linear; c.a = 1f; fkColour[k] = c; fkColourSet[k] = true;
            }
            return fkColour[k];
        }

        // A warm wall colour (`look kitwalls warm`) at a tone step, as a vertex colour: the tone in sRGB, linear last, as KitColour.
        static Color32 KitWarm(Color c, int tone)
        {
            int t = tone < 0 ? 0 : tone > 2 ? 2 : tone;
            c *= 0.88f + 0.12f * t; c.a = 1f; c = c.linear; c.a = 1f;
            return c;
        }

        /// <summary>The wall mass and trim a kit wall piece draws with (tests): the recipe's roles, a hall's warm pair under `look kitwalls
        /// warm`; a plated bay's sheets are the mass one tone darker (tech-artist change 6), the base band shaded under the floors.</summary>
        public void KitWallColours(in KitInstance it, out Color32 mass, out Color32 trim)
        {
            if (KitPlan.IsHousing(it.Kind))
            {
                // housing (slice 4b): the block's own mass and the recipe's trim (AwnTeal on shutters and awnings), no warm switch, no base shade
                mass = KitColour(it.Mass, it.X, 1); trim = KitColour(it.Trim, it.X, it.Tone);
                return;
            }
            bool warm = LookProfile.KitWarm && it.Kind == KitBuilding.Hall;
            var wMass = FoundryPalette.Active ? FoundryPalette.HallMass : KitWarmMass; var wTrim = FoundryPalette.Active ? FoundryPalette.HallTrim : KitWarmTrim;
            int massTone = it.Piece == KitCatalog.BayPlated ? 0 : 1;
            mass = warm ? KitWarm(wMass, massTone) : KitColour(it.Mass, it.X, massTone);
            trim = warm ? KitWarm(wTrim, it.Tone) : KitColour(it.Trim, it.X, it.Tone);
            if (it.Zone == KitZone.Base) mass = KitShade(mass, KitBaseShade);
        }

        /// <summary>The vertex colour the kit gives an ink role at world x with a tone step 0..2 (tests compare it with the column material's colour).</summary>
        public Color32 KitColourOf(byte ink, int x, int tone) => KitColour(ink, x, tone);

        // The base band of a hall is darker than the floors above it.
        static Color32 KitShade(Color32 c, float f) => new Color32((byte)(c.r * f), (byte)(c.g * f), (byte)(c.b * f), 255);
        public const float KitBaseShade = 0.72f;

        /// <summary>How far a damage crack on chunk id lifts off its face so a skin does not bury it: the deepest relief of the skins the chunk owns, at most 0.3 m (a corner pier's 0.5 m still covers its cracks: slice 2).</summary>
        float KitLift(int id)
        {
            if (fkRoot == null || !fkByOwner.TryGetValue(id, out var list)) return 0f;
            float r = 0f;
            foreach (int i in list) if (fkAlive[i] && KitCatalog.TryGet(fkPlan.Instances[i].Piece, out var p) && p.Relief > r) r = p.Relief;
            return Mathf.Min(r, 0.3f);
        }

        /// <summary>Frees the kit: its meshes, root, materials and atlas (OnDestroy calls it; EditMode tests call it, as Unity runs no OnDestroy there).</summary>
        public void ReleaseFoundryKit()
        {
            UnmountFoundryKit();
            ReleaseLandmarks();
            ReleaseGround();   // the floor's map texture (DistrictView.Ground.cs)
            if (fkMats != null) foreach (var m in fkMats) if (m != null) Gone(m);
            fkMats = null; fkMatsBy.Clear();
            if (fkAtlas != null && fkAtlasOwned) Gone(fkAtlas);   // the asset atlas is not ours to destroy (nor the H one, an asset or set F's)
            fkAtlas = null; fkAtlasH = null;
            KitMeshes.ResetSources(); KitMeshes.SetStrips(null);   // the static piece cache and strip table do not outlive the kit (domain reload off)
        }

        // Merges a chunk's standing instances into its mesh for one LOD (a fresh mesh each time: the old one was uploaded non-readable).
        void MergeKit(FoundryKitChunk ch, int lod)
        {
            fkBuf.Clear();
            foreach (int i in ch.Items)
            {
                if (!fkAlive[i]) continue;
                var it = fkPlan.Instances[i];
                if (it.Zone == KitZone.Roof)
                {
                    // the roof: Rust drawn as a texture (section 13 Roofs, kr0 2026-11-20), the building's tone; the walk ring in the hall's mass or the shed's trim
                    KitMeshes.Append(fkBuf, it, lod, KitColour(RInk.Rust, it.X, it.Tone), KitColour(it.Kind == KitBuilding.Shed ? it.Trim : it.Mass, it.X, 1));
                    continue;
                }
                KitWallColours(it, out var mass, out var trim);
                KitMeshes.Append(fkBuf, it, lod, mass, trim);
            }
            ch.HasF = fkBuf.Sub[KitBuffer.SetF].Count > 0;
            AppendGroundPieces(ch, lod);   // the Foundry floor's raised pieces join set F where the chunk draws it (DistrictView.Ground.cs)
            var old = lod == 0 ? ch.Mesh0 : ch.Mesh1; if (old != null) Gone(old);
            var go = lod == 0 ? ch.Go0 : ch.Go1;
            Mesh mesh = null;
            if (fkBuf.V.Count > 0)
            {
                if (go == null)
                {
                    go = new GameObject($"kit chunk {ch.Key % 1024},{ch.Key / 1024} lod{lod}");
                    go.transform.SetParent(fkRoot, false);
                    go.AddComponent<MeshFilter>();
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = true;   // the voxel columns behind already cast
                    mr.renderingLayerMask |= Feel.HlLook.SpillLayer;
                }
                mesh = new Mesh { name = go.name, indexFormat = fkBuf.V.Count > KitCatalog.IndexWideOver ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(fkBuf.V); mesh.SetNormals(fkBuf.N); mesh.SetColors(fkBuf.C); mesh.SetUVs(0, fkBuf.Uv);
                // one submesh a material slot the chunk uses (set F, the glow, set H), in slot order
                int mask = 0; fkSlots.Clear();
                for (int k = 0; k < KitBuffer.Slots; k++) if (fkBuf.Sub[k].Count > 0) { mask |= 1 << k; fkSlots.Add(k); }
                mesh.subMeshCount = Mathf.Max(1, fkSlots.Count);
                for (int s = 0; s < fkSlots.Count; s++) mesh.SetTriangles(fkBuf.Sub[fkSlots[s]], s, false);
                mesh.RecalculateBounds();
                mesh.UploadMeshData(true);
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                go.GetComponent<MeshRenderer>().sharedMaterials = KitMatsFor(mask);
            }
            else if (go != null) { Gone(go); go = null; }
            if (lod == 0) { ch.Go0 = go; ch.Mesh0 = mesh; ch.Tris0 = fkBuf.Triangles; ch.Verts0 = fkBuf.V.Count; }
            else { ch.Go1 = go; ch.Mesh1 = mesh; ch.Tris1 = fkBuf.Triangles; ch.Verts1 = fkBuf.V.Count; }
        }

        /// <summary>A chunk fell or broke: the kit instances it owns are dropped and their kit chunks are merged again (KitTick, one a frame).</summary>
        void KitChunkGone(int id)
        {
            LandmarkChunkGone(id);   // slice 3: a landmark on that chunk hides and its voxels show
            GroundChunkGone(id);     // slice F2 fix pass (EX-1): a dock on that chunk stops drawing its plate and hazard edge
            if (fkRoot == null || !fkByOwner.TryGetValue(id, out var list)) return;
            foreach (int i in list)
            {
                if (!fkAlive[i]) continue;
                fkAlive[i] = false; fkLive--;
                if (fkChunks.TryGetValue(KitPlan.ChunkKey(fkPlan.Instances[i]), out var ch)) ch.Dirty = true;
            }
            fkByOwner.Remove(id);
        }

        // True while the columns draw something other than their street materials (NetsightView's ColumnSwap put the hologram on them).
        bool ColumnsSwapped()
        {
            if (fkProbe == null) return false;
            var m = fkProbe.sharedMaterial;
            return m != null && !fkStreet.Contains(m);
        }

        /// <summary>The kit's frame step (Update): hide under the hologram, merge again what a fall dirtied, pick each chunk's LOD. all: no
        /// one-merge-a-frame cap (tests, which have no frames).</summary>
        public void FoundryKitTick(bool all = true) => KitTick(all);

        void KitTick(bool all)
        {
            if (fkRoot == null) return;
            bool hide = Override != null || ColumnsSwapped();
            LandmarkTick(hide);   // slice 3: the landmarks hide with the kit and pick their LOD
            if (hide != fkHidden) { fkHidden = hide; fkRoot.gameObject.SetActive(!hide); }
            if (hide && !all) return;
            int merges = 0; bool web = KitWeb;
            foreach (var ch in fkList)
            {
                if (!ch.Dirty || (merges > 0 && !all)) continue;
                ch.Dirty = false; merges++;
                MergeKit(ch, 1);
                if (ch.Mesh0 != null || ch.Go0 != null) MergeKit(ch, 0);
            }
            foreach (var ch in fkList)
            {
                // no camera yet (a test, the first frame): every chunk at LOD1
                float d = fkEyeSet ? KitDistance(ch, fkEye) : (web ? KitCatalog.Lod0Web : KitCatalog.Lod0Desktop) + KitCatalog.LodSlack + 1f;
                int want = KitCatalog.LodFor(d, web, ch.Lod);
                if (want == 0 && ch.Mesh0 == null && ch.Tris1 > 0 && (merges == 0 || all)) { MergeKit(ch, 0); merges++; }
                if (want != 0 && (ch.Mesh0 != null || ch.Go0 != null))
                {
                    if (ch.Mesh0 != null) Gone(ch.Mesh0);
                    if (ch.Go0 != null) Gone(ch.Go0);
                    ch.Mesh0 = null; ch.Go0 = null; ch.Tris0 = 0; ch.Verts0 = 0;
                }
                bool show0 = want == 0 && ch.Mesh0 != null, show1 = want == 1 || (want == 0 && !show0);   // LOD1 stands in until LOD0 is merged
                if (ch.Go0 != null && ch.Go0.activeSelf != show0) ch.Go0.SetActive(show0);
                if (ch.Go1 != null && ch.Go1.activeSelf != show1) ch.Go1.SetActive(show1);
                ch.Lod = want;
            }
        }

        // Metres on the ground plane from a point to a kit chunk's 64 m box (0 inside it).
        static float KitDistance(FoundryKitChunk ch, Vector3 eye)
        {
            float dx = Mathf.Max(Mathf.Max(ch.X0 - eye.x, 0f), eye.x - (ch.X0 + KitCatalog.ChunkM));
            float dz = Mathf.Max(Mathf.Max(ch.Z0 - eye.z, 0f), eye.z - (ch.Z0 + KitCatalog.ChunkM));
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>The camera the LOD rings are measured from (SetLens hands it over each frame; a test may set it).</summary>
        public void SetKitEye(Vector3 eye) { fkEye = eye; fkEyeSet = true; }
    }
}
