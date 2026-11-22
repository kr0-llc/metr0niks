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
    // The raised pieces (plinths, bollards, pump stubs, trench-end housings, the buffer stop; slice F2: open trench bottoms and dock skins) merge into the kit's existing chunk meshes on set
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
            grPlan = null; grByChunk.Clear(); grOn = false;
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
        // Plinths draw at both LODs, the clutter-sized pieces at LOD0 only.
        void AppendGroundPieces(FoundryKitChunk ch, int lod)
        {
            if (!grOn || grPlan == null || fkBuf.Sub[KitBuffer.SetF].Count == 0 || !grByChunk.TryGetValue(ch.Key, out var list)) return;
            foreach (int i in list)
            {
                var p = grPlan.Pieces[i];
                if (lod > 0 && p.Kind != GroundPieceKind.Plinth && p.Kind != GroundPieceKind.TrenchOpen) continue;
                GroundPieceColours(p, out var mass, out var trim);
                if (KitMeshes.AppendGround(fkBuf, "kit-g-" + p.Name + "-lod" + lod, p.X, p.Z, p.Quarter, mass, trim) < 0 && p.Kind == GroundPieceKind.TrenchOpen)
                    AppendCutBottom(p, mass);   // slice F2's plain view until ASSET-094's trench-open skin: a dark bottom at y 0 (the cut has nothing under it)
                // a Dock with no skin yet draws as its voxels (the district mesher's ink step)
            }
        }

        // One open trench metre's bottom: a dark quad at the cut's floor (world y 0), facing up, on set F (no new material or draw call).
        void AppendCutBottom(in GroundPiece p, Color32 ink)
        {
            GroundPlan.Footprint(p, out float x0, out float z0, out float x1, out float z1);
            int v0 = fkBuf.V.Count; const float y = 0.02f;
            fkBuf.V.Add(new Vector3(x0, y, z0)); fkBuf.V.Add(new Vector3(x0, y, z1)); fkBuf.V.Add(new Vector3(x1, y, z1)); fkBuf.V.Add(new Vector3(x1, y, z0));
            for (int k = 0; k < 4; k++) { fkBuf.N.Add(Vector3.up); fkBuf.C.Add(ink); fkBuf.Uv.Add(Vector2.zero); }
            var t = fkBuf.Sub[KitBuffer.SetF];
            t.Add(v0); t.Add(v0 + 1); t.Add(v0 + 2); t.Add(v0); t.Add(v0 + 2); t.Add(v0 + 3);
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
                case GroundPieceKind.Dock: mass = KitColour(RInk.Stone, x, 0); trim = KitColour(RInk.Ochre, x, 1); break;
                default: mass = KitColour(RInk.Rail, x, 1); trim = KitColour(RInk.Ochre, x, 0); break;
            }
        }

        void ReleaseGround()
        {
            if (grMap != null) Gone(grMap);
            grMap = null; grPlan = null; grByChunk.Clear(); grOn = false;
            BoardPalette.FoundryGround = false;
        }
    }
}
