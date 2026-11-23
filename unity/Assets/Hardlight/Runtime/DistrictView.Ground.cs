using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using UnityEngine;
using RInk = Hardlight.Gen.Ink;

namespace Hardlight.Runtime
{
    // The Foundry industrial floor (slice F1, view only; tech-artist look paper 2026-11-22, the zones paper; ASSET-094): GroundPlan says what
    // each 8 m cell draws, packed into a small point-filtered map texture; the street, pave, rail and water ink materials of every band bind it
    // with atlas G (HlGround.hlsl). 0 new materials, 0 draw calls: the materials and the column meshes are the ones the district already draws.
    // The raised pieces (plinths, bollards, pump stubs, trench-end housings, the buffer stop; slice F2: the docks' plate tops and hazard edges) merge into the kit's existing chunk meshes on set
    // F, only in a chunk that already draws F, so no renderer or submesh is added. `look ground on|off` (on by default; off is the floor as
    // before exactly). Foundry only: the Undercity's materials keep _GroundParams.x 0.
    public sealed partial class DistrictView
    {
        public const string GroundAtlasName = "foundry-ground";
        /// The line fade (metres from the eye: lines start to go, gone) on desktop and on the web (look paper s6).
        public const float GroundFade0 = 55f, GroundFade1 = 100f, GroundFade0Web = 40f, GroundFade1Web = 80f, GroundToneFade = 30f;
        /// The water at the dock's quay: the dock's water ink at the deep shade the past-edge water strip uses (FoundryHeroes.WaterShade).
        static readonly byte[] GroundInks = { RInk.Street, RInk.Pave, RInk.Rail, RInk.Indigo };
        static readonly int GroundAtlasId = Shader.PropertyToID("_GroundAtlas"), GroundMapId = Shader.PropertyToID("_GroundMap"), GroundParamsId = Shader.PropertyToID("_GroundParams"),
            GroundTileId = Shader.PropertyToID("_GroundTile");

        GroundPlanResult grPlan; Texture2D grMap; bool grOn, grLow;
        readonly Dictionary<int, List<int>> grByChunk = new Dictionary<int, List<int>>();
        readonly HashSet<int> grDockDown = new HashSet<int>();   // dock pieces whose voxels broke or fell (GroundChunkGone)
        int grMerged0;

        /// <summary>True while this view draws the Foundry floor.</summary>
        public bool GroundMounted => grOn;
        /// <summary>The floor's plan (tests), null when off.</summary>
        public GroundPlanResult GroundPlanNow => grOn ? grPlan : null;
        /// <summary>The cell map texture (tests).</summary>
        public Texture2D GroundMapTexture => grOn ? grMap : null;
        /// <summary>Ground pieces written into the kit's LOD0 chunk meshes by the last full merge (pieces in a chunk with no set F skipped).</summary>
        public int GroundPiecesMerged { get { int n = 0; if (!grOn) return 0; foreach (var ch in fkList) if (ch.HasF && grByChunk.TryGetValue(ch.Key, out var l)) n += l.Count; return n; } }
        /// <summary>The material mode (_GroundParams.x) of a band's ink material (tests: 0 everywhere off the Foundry).</summary>
        public float GroundModeOf(Dressing.Band band, byte ink) => inkMats != null ? inkMats[(int)band][ink].GetVector(GroundParamsId).x : -1f;

        /// <summary>The mode each floor ink takes on the Foundry: 1 the street (every cell), 2 pave and rail (only the cells GroundPlan
        /// recolours: the dock, the depot, the rail band), 3 the water (water cells). Pure: tests read it.</summary>
        public static int GroundModeFor(byte ink) => ink == RInk.Street ? 1 : ink == RInk.Pave || ink == RInk.Rail ? 2 : ink == RInk.Indigo ? 3 : 0;

        bool GroundWanted() => GroundWantedFor(district);

        /// <summary>The one gate for the floor: `look ground` and GroundPlan.On, a Foundry district, atlas G in HlMeshRefs and a layout whose grid matches.
        /// MountGround and HlDressing.FoundryFloor both read it, so the road marks go only where the floor really draws.</summary>
        public static bool GroundWantedFor(District d)
        {
            if (!LookProfile.Ground || !GroundPlan.On || d == null || d.Level == null || d.Level.Profile != ProfileId.FoundryBelt) return false;
            if (HlMeshRefs.Texture(GroundAtlasName) == null) return false;
            var layout = d.Level.Foundry ?? FoundryLayout?.Invoke(d.Level.Seed);
            var g = d.Grid;
            return layout != null && layout.Level != null && layout.Level.Grid != null && g != null && layout.Level.Grid.W == g.W && layout.Level.Grid.D == g.D;
        }

        // Init: before the materials are built, so the street ink takes the Foundry concrete (or drops it) from the start.
        void GroundFlag() => BoardPalette.FoundryGround = GroundWanted();

        void MountGround()
        {
            bool want = GroundWanted();
            BoardPalette.FoundryGround = want;
            grPlan = null; grByChunk.Clear(); grDockDown.Clear(); grOn = false;
            if (want)
            {
                var layout = district.Level.Foundry ?? FoundryLayout?.Invoke(district.Level.Seed);
                var g = district.Grid;
                if (layout != null && layout.Level != null && layout.Level.Grid != null && layout.Level.Grid.W == g.W && layout.Level.Grid.D == g.D)
                {
                    var kit = KitCover.PlanFor(district, out _);
                    grPlan = GroundPlan.Build(layout, district.Level.Seed, kit);
                    var bytes = GroundPlan.Pack(grPlan);
                    int w = grPlan.W * GroundPlan.Texels, d = grPlan.D;
                    if (grMap == null || grMap.width != w || grMap.height != d)
                    {
                        if (grMap != null) Gone(grMap);
                        grMap = new Texture2D(w, d, TextureFormat.RGBA32, false, true) { name = "foundry ground map", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                    }
                    grMap.SetPixelData(bytes, 0); grMap.Apply(false, false);
                    for (int i = 0; i < grPlan.Pieces.Count; i++)
                    {
                        var p = grPlan.Pieces[i];
                        int key = KitPlan.ChunkKey((int)p.X, (int)p.Z);
                        if (!grByChunk.TryGetValue(key, out var l)) grByChunk[key] = l = new List<int>();
                        l.Add(i);
                    }
                    grOn = true;
                }
                else BoardPalette.FoundryGround = false;
            }
            GroundMaterials();
            Recolour();
        }

        void GroundMaterials()
        {
            if (inkMats == null) return;
            var atlas = grOn ? HlMeshRefs.Texture(GroundAtlasName) : null;
            bool web = KitWeb; grLow = LookProfile.LowQuality;
            for (int b = 0; b < Bands; b++)
                foreach (byte ink in GroundInks)
                {
                    var m = inkMats[b][ink]; if (m == null) continue;
                    if (!grOn || atlas == null) { m.SetVector(GroundParamsId, new Vector4(0f, 1f, GroundFade0, GroundFade1)); m.SetTexture(GroundMapId, null); m.SetTexture(GroundAtlasId, null); continue; }
                    m.SetTexture(GroundAtlasId, atlas); m.SetTexture(GroundMapId, grMap);
                    m.SetVector(GroundParamsId, new Vector4(GroundModeFor(ink), 1f, web ? GroundFade0Web : GroundFade0, web ? GroundFade1Web : GroundFade1));
                    m.SetVector(GroundTileId, new Vector4(grPlan.W, grPlan.D, grLow ? 0f : 1f, GroundToneFade));
                    m.SetColor("_GroundStreet", BoardPalette.FoundryStreet);
                    m.SetColor("_GroundPaint", BoardPalette.Hex("e2d8bc"));
                    m.SetColor("_GroundHazard", BoardPalette.Hex("d6a75c"));
                    m.SetColor("_GroundGov", BoardPalette.Hex("e0283c"));
                    m.SetColor("_GroundInk", BoardPalette.Hex("141425"));
                    m.SetColor("_GroundSteel", BoardPalette.Hex("9ea4ac"));
                    m.SetColor("_GroundWater", GroundWater((Band)b));
                }
        }

        /// The dock's water: the district's water ink at the past-edge strip's deep shade (FoundryHeroes.Water: KitColour tone 0, then
        /// Shade in linear), returned in sRGB for SetColor.
        public static Color GroundWater(Band band)
        {
            var c = BoardPalette.District(RInk.Indigo, new Color(0x5a / 255f, 0x5f / 255f, 0x8a / 255f), band) * 0.88f; c.a = 1f;
            var lin = c.linear * FoundryHeroes.WaterShade; lin.a = 1f;
            return lin.gamma;
        }

        // `look ground` (and `look quality`, the overlays): LookProfile.Changed through OnKitLook.
        void GroundLook()
        {
            if (district == null) return;
            if (GroundWanted() != grOn)
            {
                MountGround();
                foreach (var ch in fkList) ch.Dirty = true;   // the kit's chunks merge again with or without the pieces
                KitTick(true);
            }
            else if (grOn && grLow != LookProfile.LowQuality) GroundMaterials();
        }

        /// <summary>The `look ground` hook for EditMode tests (no OnEnable there).</summary>
        public void GroundLookChanged() => GroundLook();

        // MergeKit: the ground pieces of this kit chunk, on set F, only when the chunk already draws F (so no submesh and no draw call is added).
        // Plinths draw at both LODs, the clutter-sized pieces at LOD0 only. A dock whose voxels broke or fell draws nothing (EX-1: no hazard
        // edge floating over the bare street); GroundChunkGone merges its chunk again when that happens.
        void AppendGroundPieces(FoundryKitChunk ch, int lod)
        {
            if (!grOn || grPlan == null || fkBuf.Sub[KitBuffer.SetF].Count == 0 || !grByChunk.TryGetValue(ch.Key, out var list)) return;
            foreach (int i in list)
            {
                var p = grPlan.Pieces[i];
                if (lod > 0 && p.Kind != GroundPieceKind.Plinth) continue;
                if (p.Kind == GroundPieceKind.Dock && !DockStands(district, p)) continue;
                GroundPieceColours(p, out var mass, out var trim);
                string glb = "kit-g-" + p.Name + "-lod" + lod;
                if (p.Kind == GroundPieceKind.TrenchOpen)
                {
                    // the 2 x 8 skin stretched to its span, laid in the cut (its floor at y 0); none yet: the bottom is in the column (AppendCutFloors)
                    KitMeshes.AppendGround(fkBuf, glb, p.X, p.Z, p.Quarter, mass, trim, p.Len / GroundPlan.TrenchOpenLen, 0f);
                    continue;
                }
                if (KitMeshes.AppendGround(fkBuf, glb, p.X, p.Z, p.Quarter, mass, trim) >= 0) continue;
                // no skin yet: a dock gets its plate top and its hazard edge
                if (p.Kind == GroundPieceKind.Dock) AppendDockEdge(p, trim, mass);
            }
        }

        /// <summary>True while every voxel of a dock piece's box stands in this district (its cells solid, their chunk neither falling nor
        /// gone): the dock is part of its hall's wall chunk (FoundryGround's EX-1 rule), so a breach there takes the dock with it.</summary>
        public static bool DockStands(District d, in GroundPiece p)
        {
            if (d == null || d.Grid == null) return false;
            var g = d.Grid; GroundPlan.Footprint(p, out float fx0, out float fz0, out float fx1, out float fz1);
            int x0 = Mathf.RoundToInt(fx0), z0 = Mathf.RoundToInt(fz0), x1 = Mathf.RoundToInt(fx1), z1 = Mathf.RoundToInt(fz1);
            for (int z = z0; z < z1; z++)
                for (int x = x0; x < x1; x++)
                {
                    if (!g.InBounds(x, 1, z)) return false;
                    int i = g.Index(x, 1, z);
                    if (g.Cells[i] == 0) return false;
                    int id = i < d.ChunkOf.Length ? d.ChunkOf[i] : 0;
                    if (id == 0) return false;
                    var st = d.Chunks[id].State;
                    if (st == ChunkState.Falling || st == ChunkState.Gone) return false;
                }
            return true;
        }

        // KitChunkGone: a district chunk broke or fell (its cells are already cleared, so the event's id no longer names them): every dock
        // that stood and no longer does merges its kit chunk again, which then drops its plate and hazard edge (DockStands). A few docks.
        void GroundChunkGone(int id)
        {
            if (!grOn || grPlan == null || district == null) return;
            for (int i = 0; i < grPlan.Pieces.Count; i++)
            {
                var p = grPlan.Pieces[i];
                if (p.Kind != GroundPieceKind.Dock || grDockDown.Contains(i) || DockStands(district, p)) continue;
                grDockDown.Add(i);
                if (fkChunks.TryGetValue(KitPlan.ChunkKey((int)p.X, (int)p.Z), out var ch)) ch.Dirty = true;
            }
        }

        /// <summary>Slice F2: the bottom of every cut in the floor layer (an air cell at y 0, which only Gen's open trench lengths make): an
        /// up-facing 1 x 1 quad at y 0 in street ink, appended to the column's own buffers, so it lands in the street submesh the chunk already
        /// draws (+0 materials, +0 draws, in every chunk, kit or not). HlInkLit shades it, and the cut's walls, as the trench pit
        /// (HlGround.hlsl HlGroundPit). Static: tests mesh a grid with it.</summary>
        public static int AppendCutFloors(VoxelGrid g, int cx, int cz, MeshBuffers o)
        {
            if (g.VoxPerM != 1f) return 0;   // the sim's 1 m grid only (a finer view grid has its own floor)
            uint col = (RInk.Rgb[RInk.Street] << 8) | 0xffu; int n = 0;
            int x0 = cx * VoxelGrid.Chunk, z0 = cz * VoxelGrid.Chunk, x1 = System.Math.Min(g.W, x0 + VoxelGrid.Chunk), z1 = System.Math.Min(g.D, z0 + VoxelGrid.Chunk);
            for (int z = z0; z < z1; z++)
                for (int x = x0; x < x1; x++)
                {
                    if (g.Get(x, 0, z) != 0) continue;
                    int b = o.Vertices;
                    o.Pos.Add(x); o.Pos.Add(0f); o.Pos.Add(z);
                    o.Pos.Add(x); o.Pos.Add(0f); o.Pos.Add(z + 1);
                    o.Pos.Add(x + 1); o.Pos.Add(0f); o.Pos.Add(z + 1);
                    o.Pos.Add(x + 1); o.Pos.Add(0f); o.Pos.Add(z);
                    for (int k = 0; k < 4; k++) { o.Nrm.Add(0f); o.Nrm.Add(1f); o.Nrm.Add(0f); o.Col.Add(col); }
                    o.Uv.Add(0); o.Uv.Add(0); o.Uv.Add(0); o.Uv.Add(1); o.Uv.Add(1); o.Uv.Add(1); o.Uv.Add(1); o.Uv.Add(0);
                    o.Idx.Add(b); o.Idx.Add(b + 1); o.Idx.Add(b + 2); o.Idx.Add(b); o.Idx.Add(b + 2); o.Idx.Add(b + 3);
                    n++;
                }
            return n;
        }

        public const float DockStripe = 0.5f, DockNosing = 0.4f, DockSkinOff = 0.02f, DockPlateCell = 1f;

        /// <summary>A dock's skin until ASSET-094 has a 1 m dock (its `loading-ramp` is an 8 x 8 slope rising 1.5 m, which the 1 m grid
        /// cannot hold): DockStripe bands alternating hazard and ink on the dock's front and both open sides, a DockNosing plate of the same
        /// bands along the front of its top, and behind the nosing a chequer plate (DockPlateCell squares in two steel tones, atlas G's
        /// chequer-plate tile in vertex colour) over the rest of the top, a hair off the voxel faces, on set F (LOD0 only; +0 materials, +0 draws).</summary>
        void AppendDockEdge(in GroundPiece p, Color32 hazard, Color32 plate) => AppendDockEdge(fkBuf, p, hazard, new Color32(0x14, 0x14, 0x25, 255), plate);

        public static int AppendDockEdge(KitBuffer buf, in GroundPiece p, Color32 hazard, Color32 ink) => AppendDockEdge(buf, p, hazard, ink, default);

        /// plate: the chequer's light steel (alpha 0: no plate, the edge alone); the dark squares are it at DockPlateDark.
        public static int AppendDockEdge(KitBuffer buf, in GroundPiece p, Color32 hazard, Color32 ink, Color32 plate)
        {
            GroundPlan.Footprint(p, out float x0, out float z0, out float x1, out float z1);
            int f = p.Quarter, ox = KitPlan.OutX[f], oz = KitPlan.OutZ[f];
            const float y0 = 1f, y1 = 2f; float e = DockSkinOff; int q = 0;
            // the front face (out of the hall) and the two sides, each as vertical bands along its length
            float fx = ox > 0 ? x1 : x0, fz = oz > 0 ? z1 : z0;
            if (ox != 0)
            {
                q += DockBands(buf, fx + ox * e, z0, fx + ox * e, z1, y0, y1, new Vector3(ox, 0, 0), hazard, ink);
                q += DockBands(buf, x0, z0 - e, x1, z0 - e, y0, y1, Vector3.back, hazard, ink);
                q += DockBands(buf, x0, z1 + e, x1, z1 + e, y0, y1, Vector3.forward, hazard, ink);
            }
            else
            {
                q += DockBands(buf, x0, fz + oz * e, x1, fz + oz * e, y0, y1, new Vector3(0, 0, oz), hazard, ink);
                q += DockBands(buf, x0 - e, z0, x0 - e, z1, y0, y1, Vector3.left, hazard, ink);
                q += DockBands(buf, x1 + e, z0, x1 + e, z1, y0, y1, Vector3.right, hazard, ink);
            }
            // the nosing plate on top, DockNosing deep along the front edge
            float nx0 = ox > 0 ? x1 - DockNosing : ox < 0 ? x0 : x0, nx1 = ox > 0 ? x1 : ox < 0 ? x0 + DockNosing : x1;
            float nz0 = oz > 0 ? z1 - DockNosing : oz < 0 ? z0 : z0, nz1 = oz > 0 ? z1 : oz < 0 ? z0 + DockNosing : z1;
            q += DockPlate(buf, nx0, nz0, nx1, nz1, y1 + e, ox == 0, hazard, ink);
            if (plate.a == 0) return q;
            // the chequer plate over the rest of the top (from the hall side up to the nosing), squares on the world metre lattice
            float px0 = ox > 0 ? x0 : ox < 0 ? x0 + DockNosing : x0, px1 = ox > 0 ? x1 - DockNosing : x1;
            float pz0 = oz > 0 ? z0 : oz < 0 ? z0 + DockNosing : z0, pz1 = oz > 0 ? z1 - DockNosing : z1;
            var dark = new Color32((byte)(plate.r * DockPlateDark), (byte)(plate.g * DockPlateDark), (byte)(plate.b * DockPlateDark), 255);
            for (int iz = Mathf.FloorToInt(pz0 + 1e-3f); iz < Mathf.CeilToInt(pz1 - 1e-3f); iz++)
                for (int ix = Mathf.FloorToInt(px0 + 1e-3f); ix < Mathf.CeilToInt(px1 - 1e-3f); ix++)
                {
                    float qx0 = Mathf.Max(px0, ix * DockPlateCell), qx1 = Mathf.Min(px1, (ix + 1) * DockPlateCell);
                    float qz0 = Mathf.Max(pz0, iz * DockPlateCell), qz1 = Mathf.Min(pz1, (iz + 1) * DockPlateCell);
                    DockQuad(buf, new Vector3(qx0, y1 + e, qz0), new Vector3(qx0, y1 + e, qz1), new Vector3(qx1, y1 + e, qz1), new Vector3(qx1, y1 + e, qz0), Vector3.up, ((ix + iz) & 1) != 0 ? dark : plate);
                    q++;
                }
            return q;
        }
        /// The chequer plate's dark squares: its light steel at this value.
        public const float DockPlateDark = 0.72f;

        // vertical DockStripe bands on the face from (ax, az) to (bx, bz), y0 to y1, facing nrm
        static int DockBands(KitBuffer buf, float ax, float az, float bx, float bz, float y0, float y1, Vector3 nrm, Color32 a, Color32 b)
        {
            float len = Mathf.Abs(bx - ax) + Mathf.Abs(bz - az); int n = Mathf.Max(1, Mathf.RoundToInt(len / DockStripe));
            for (int i = 0; i < n; i++)
            {
                float t0 = (float)i / n, t1 = (float)(i + 1) / n;
                var p0 = new Vector3(Mathf.Lerp(ax, bx, t0), y0, Mathf.Lerp(az, bz, t0)); var p1 = new Vector3(Mathf.Lerp(ax, bx, t1), y0, Mathf.Lerp(az, bz, t1));
                DockQuad(buf, p0, p1, p1 + Vector3.up * (y1 - y0), p0 + Vector3.up * (y1 - y0), nrm, (i & 1) == 0 ? a : b);
            }
            return n;
        }

        // a flat plate at height y split into DockStripe bands along x (alongX) or z, facing up
        static int DockPlate(KitBuffer buf, float x0, float z0, float x1, float z1, float y, bool alongX, Color32 a, Color32 b)
        {
            float len = alongX ? x1 - x0 : z1 - z0; int n = Mathf.Max(1, Mathf.RoundToInt(len / DockStripe));
            for (int i = 0; i < n; i++)
            {
                float t0 = (float)i / n, t1 = (float)(i + 1) / n;
                Vector3 p0, p1, p2, p3;
                if (alongX) { float u0 = Mathf.Lerp(x0, x1, t0), u1 = Mathf.Lerp(x0, x1, t1); p0 = new Vector3(u0, y, z0); p1 = new Vector3(u0, y, z1); p2 = new Vector3(u1, y, z1); p3 = new Vector3(u1, y, z0); }
                else { float u0 = Mathf.Lerp(z0, z1, t0), u1 = Mathf.Lerp(z0, z1, t1); p0 = new Vector3(x0, y, u0); p1 = new Vector3(x0, y, u1); p2 = new Vector3(x1, y, u1); p3 = new Vector3(x1, y, u0); }
                DockQuad(buf, p0, p1, p2, p3, Vector3.up, (i & 1) == 0 ? a : b);
            }
            return n;
        }

        // one quad on set F, wound to face nrm
        static void DockQuad(KitBuffer buf, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 nrm, Color32 c)
        {
            int v0 = buf.V.Count;
            buf.V.Add(p0); buf.V.Add(p1); buf.V.Add(p2); buf.V.Add(p3);
            for (int k = 0; k < 4; k++) { buf.N.Add(nrm); buf.C.Add(c); buf.Uv.Add(Vector2.zero); }
            var t = buf.Sub[KitBuffer.SetF];
            bool along = Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), nrm) > 0f;
            if (along) { t.Add(v0); t.Add(v0 + 1); t.Add(v0 + 2); t.Add(v0); t.Add(v0 + 2); t.Add(v0 + 3); }
            else { t.Add(v0); t.Add(v0 + 2); t.Add(v0 + 1); t.Add(v0); t.Add(v0 + 3); t.Add(v0 + 2); }
        }

        /// <summary>A ground piece's role colours: concrete plinths with gunmetal plates, hazard bollards and buffers, rust pumps, gunmetal housings.</summary>
        public void GroundPieceColours(in GroundPiece p, out Color32 mass, out Color32 trim)
        {
            int x = (int)p.X;
            switch (p.Kind)
            {
                case GroundPieceKind.Plinth: mass = KitColour(RInk.Stone, x, 0); trim = KitColour(RInk.Rail, x, 1); break;
                case GroundPieceKind.Bollard: case GroundPieceKind.BufferStop: mass = KitColour(RInk.Ochre, x, 1); trim = KitColour(RInk.Rail, x, 0); break;
                case GroundPieceKind.PumpStub: mass = KitColour(RInk.Rust, x, 1); trim = KitColour(RInk.Rail, x, 1); break;
                case GroundPieceKind.TrenchOpen: { var k = KitColour(RInk.Street, x, 0); mass = new Color32((byte)(k.r / 3), (byte)(k.g / 3), (byte)(k.b / 3), 255); trim = KitColour(RInk.Rail, x, 0); break; }   // the cut's dark bottom
                case GroundPieceKind.Dock: mass = KitColour(RInk.Rail, x, 1); trim = KitColour(RInk.Ochre, x, 1); break;   // mass: the top's steel chequer plate
                default: mass = KitColour(RInk.Rail, x, 1); trim = KitColour(RInk.Ochre, x, 0); break;
            }
        }

        void ReleaseGround()
        {
            if (grMap != null) Gone(grMap);
            grMap = null; grPlan = null; grByChunk.Clear(); grDockDown.Clear(); grOn = false;
            BoardPalette.FoundryGround = false;
        }
    }
}
