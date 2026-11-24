using System;

namespace Hardlight.Runtime.Dressing
{
    // The Foundry Belt building kit (design/city-planning.md section 13, design/plans/2026-11-20-foundry-city-kit.md, TDD-D52 proposed).
    // This file is the catalogue: the 40 piece ids of section 13 (34, kr0's four, 2026-11-20, Review Desk, and the two pack clutter ids
    // wall-ac and pipe-stack) in its table's order, then the pack meshes section 13 does not list (never placed), their sets, whether they are structure (voxels) or dressing (view only), and the budget numbers of the plan's section 2.
    // No UnityEngine here: KitPlan and the tests read it without a scene.
    public enum KitSet : byte { F, H, St, I }                 // Foundry, Housing, State, Infra
    public enum KitZone : byte { Base, Middle, Top, Roof }
    // The section 12 kinds the kit dresses (slice 2): halls, the flank shed, the smelter, the weigh-gate's scale house and the control spire's
    // base. Cooling towers, gantries and the spire top are landmarks (slice 3); the depot is a yard, not a mass.
    // Slice 4b adds the housing blocks FoundryStructure builds (H1 to H6, design/city-planning.md section 13 Housing): tenements and
    // workshop blocks, set H, on the H material and the H atlas (ASSET-086).
    // Frontage: the view-only H1 street front (KitPlan.Frontage; coordinator's decision 2026-11-21, pending kr0).
    public enum KitBuilding : byte { Hall, Shed, Smelter, ScaleHouse, Spire, Tenement, Workshop, Frontage }
    // How KitMeshes builds a piece in code until its .glb exists (slice 2): None = no mesh yet.
    public enum KitShape : byte { None, Panel, Plated, Framed, Pier, Run, Cap, Pipe, Post }

    public sealed class KitPiece
    {
        public string Id; public KitSet[] Sets; public bool Structure;   // S (voxels the generator writes) or D (view only)
        public KitShape Shape; public float Relief, Bevel, Inset;        // metres off the voxel face; the bevel; a framed piece's frame width
        public bool Glow;                                                // its pane draws with the glow material (WinWarm), always
        public bool Window;                                              // a window bay: the frame is the wall's mass colour, the pane is dark glass, and an instance with Lit set draws it warm
        public bool Clutter;                                             // a clutter piece (pipes, AC units, the canopy): drawn at LOD0 only, never on a roof, left out where it would cross a sight line (K11, K12)
        public bool WallClutter;                                         // wall clutter (AC units, pipe stacks, downpipes, pipe-run-h): a kit bay stands behind it (section 13 Recipes, K4)
        public bool NorthLight;                                          // its glazing is the sawtooth north light: WinWarm at night, dark glass by day (the kit glow's night schedule)
        public bool Pack;                                                // pack, CC0: a Quaternius Downtown City MegaKit piece retextured to our roles (ASSET-081 round 3); kr0 accepted pack clutter (q-foundry-kit-spend)
        public int Tri0, Tri1;                                           // the triangle budget, LOD0 and LOD1
        public bool Built => Shape != KitShape.None;
        public bool In(KitSet s) => Array.IndexOf(Sets, s) >= 0;
    }

    public static partial class KitCatalog
    {
        // ---- the grid (section 13 "Grid"; every number a tunable)
        public const int Bay = 4, Floor = 4, HallBase = 8, TopBand = 4, CornerMin = 2, CornerMax = 4;
        public const int HouseFloor = 3, HouseBase = 4;   // housing: 3 m floors over a 4 m base (section 13 Grid), the top band takes the rest
        public const int ClearUnder = 12;                 // K10: nothing hangs lower than this over a street, apron, plaza, lane, rail or pad cell
        public const float Skin = 0.02f, MaxRelief = 0.5f;  // a skin sits this proud of the voxel face; a D piece's relief cap unless its row says more

        // ---- the budget (plan section 2; T)
        public const int ChunkM = 64;                     // a kit chunk: 64 x 64 m, one merged mesh per LOD
        public const int BayTri0 = 80, BayTri1 = 16, PierTri0 = 120, PierTri1 = 24, RoofTri0 = 40, RoofTri1 = 12, ClutterTri0 = 150, ClutterTri1 = 0;
        public const int RingTrisDesktop = 600000, RingTrisWeb = 320000;
        public const int RenderersDesktop = 48, RenderersWeb = 32, DrawCallsDesktop = 200, DrawCallsWeb = 120, Passes = 3;   // lit, depth-normals, ink mask
        // the budget ruling (architect 2026-11-21): slices 1, 2 and 4 hold at most these draw calls, leaving 12 / 24 for slice 3's landmarks
        // and 18 / 26 for slice 5 under the 120 / 200 rows
        public const int DrawCallsWebTarget = 90, DrawCallsDesktopTarget = 150;
        // MaxMaterials: the row's makeup, one per set (F, H, St, I), one glow, one tag decal; KitMaterials: what slices 1, 2 and 4 use (F, H, glow)
        public const int InstancesPerChunk = 600, WallInstances = 16000, MaxMaterials = 6, KitMaterials = 3;
        // the mesh memory row: the resident peak (every chunk's LOD1 + the LOD0 inside the LOD0 ring and slack + the GLB sources), both builds
        // 13 MiB since 2026-11-23 (Foundry thread): the rebuilt HlMeshRefs count slice E's 30 set pieces (conveyor, cranes, pipes, props, works)
        // as GLB sources (peak 12.83 MB on seed 1); the web build stays within its 750 MB budget. Was 12 MiB.
        public const int MeshBytesMax = 13 * 1024 * 1024;
        // the texture memory row (plan s2): the kit's trim atlases, desktop and WebGL
        public const int TextureBytesDesktop = 24 * 1024 * 1024, TextureBytesWeb = 6 * 1024 * 1024;
        // What a merged kit vertex costs: position 12 + normal 12 + colour 4 + uv 8 bytes; a quad is 4 vertices and 6 indices, 2 bytes an index
        // while a chunk's mesh stays at 65,535 vertices or fewer and 4 above (DistrictView.MergeKit switches to UInt32). The plan's 24 bytes
        // counted the position and the colour only.
        public const int VertexBytes = 36, IndexBytes = 2, IndexBytesWide = 4, IndexWideOver = 65535;
        /// Bytes an index costs in a merged mesh of this many vertices.
        public static int IndexBytesFor(long vertices) => vertices > IndexWideOver ? IndexBytesWide : IndexBytes;
        /// Bytes of merged mesh data for a triangle count (a quad is 2 triangles and 4 vertices).
        public static long MeshBytes(long triangles) => triangles * 2 * VertexBytes + triangles * 3 * IndexBytes;
        // Lod1Web 96 (was 112): the budget ruling's fallback (c), applied 2026-11-21 when the 8 m lattice with slack counted 93 web draw calls
        // (seed 1) over the 90 target; past 96 m the voxel face is the impostor on the web
        public const float Lod0Desktop = 64f, Lod1Desktop = 160f, Lod0Web = 48f, Lod1Web = 96f, LodSlack = 4f;
        public const int LodNone = 2;

        /// The LOD a kit chunk draws at a distance (metres, eye to the chunk's box on the ground plane): 0, 1 or LodNone (the voxel face
        /// is the impostor). A chunk keeps the LOD it has for LodSlack metres past a ring so it does not flicker on the line.
        public static int LodFor(float dist, bool web, int current = LodNone)
        {
            float r0 = web ? Lod0Web : Lod0Desktop, r1 = web ? Lod1Web : Lod1Desktop;
            if (dist <= r0 || (current == 0 && dist <= r0 + LodSlack)) return 0;
            if (dist <= r1 || (current == 1 && dist <= r1 + LodSlack)) return 1;
            return LodNone;
        }

        static readonly KitSet[] All = { KitSet.F, KitSet.H, KitSet.St, KitSet.I };
        static KitSet[] S(params KitSet[] s) => s;

        static KitPiece D(string id, KitSet[] sets, KitShape shape = KitShape.None, float relief = 0f, float bevel = 0f, float inset = 0f, bool glow = false, int t0 = 0, int t1 = 0) =>
            new KitPiece { Id = id, Sets = sets, Structure = false, Shape = shape, Relief = relief, Bevel = bevel, Inset = inset, Glow = glow, Tri0 = t0, Tri1 = t1 };
        static KitPiece Win(KitPiece p) { p.Window = true; return p; }
        static KitPiece Clut(KitPiece p) { p.Clutter = true; return p; }
        static KitPiece WallClut(KitPiece p) { p.Clutter = true; p.WallClutter = true; return p; }
        static KitPiece North(KitPiece p) { p.NorthLight = true; return p; }
        static KitPiece Pk(KitPiece p) { p.Pack = true; return p; }
        static KitPiece St(string id, KitSet[] sets, KitShape shape = KitShape.None, float relief = 0f, float bevel = 0f, int t0 = 0, int t1 = 0) =>
            new KitPiece { Id = id, Sets = sets, Structure = true, Shape = shape, Relief = relief, Bevel = bevel, Tri0 = t0, Tri1 = t1 };

        // Reliefs are the Blender pieces' (art/hardlight/kit/foundry/pieces.json, ASSET-081). bay-window carries the deep window's 0.45 (its
        // variant VDeep, `bay-window-deep`, ASSET-081 round 3) so the deep reveal is not squashed; the others are as measured.
        // Section 13's table, in its order (Section13 ids, 40 since the city-planner's K15 edit of 2026-11-20), then the pending pack meshes.
        public const int Section13 = 40;
        public static readonly KitPiece[] Pieces =
        {
            D("bay-blank", All, KitShape.Panel, 0.3f, 0.12f, 0f, false, BayTri0, BayTri1),
            Win(D("bay-window", All, KitShape.Framed, 0.45f, 0.08f, 0.7f, false, BayTri0, BayTri1)),
            Win(D("bay-window-pair", S(KitSet.F), KitShape.Framed, 0.3f, 0.08f, 0.7f, false, BayTri0, BayTri1)),   // two narrow windows on one sill (kr0's id)
            D("bay-furnace-band", S(KitSet.F), KitShape.Framed, 0.4f, 0.1f, 0.5f, true, BayTri0, BayTri1),
            D("bay-blank-base", S(KitSet.F), KitShape.Panel, 0.45f, 0.12f, 0f, false, BayTri0, BayTri1),             // bay-blank at the 8 m base, with its plinth (kr0's id)
            D("bay-shutter", S(KitSet.H), KitShape.Framed, 0.4f, 0.1f, 0.6f, false, BayTri0, BayTri1),                     // a roller shutter on a housing base (ASSET-086; its curtain AwnTeal)
            D("bay-loading-door", S(KitSet.F), KitShape.Framed, 0.5f, 0.1f, 0.75f, false, BayTri0, BayTri1),
            D("bay-loading-door-4", S(KitSet.F), KitShape.Framed, 0.5f, 0.1f, 0.75f, false, BayTri0, BayTri1),       // the 4 m personnel door bay (kr0's id)
            Win(D("bay-workshop-front", S(KitSet.H), KitShape.Framed, 0.3f, 0.08f, 0.6f, false, BayTri0, BayTri1)),        // a shopfront: its display is a lit window (WinWarm on the schedule, or shop neon)
            D("bay-plated", S(KitSet.F, KitSet.H), KitShape.Plated, 0.3f, 0.1f, 0.5f, false, BayTri0, BayTri1),
            D("corner-pier", All, KitShape.Pier, 0.5f, 0.15f, 0f, false, PierTri0, PierTri1),
            D("pier-buttress", S(KitSet.F, KitSet.I)),
            Clut(D("canopy", S(KitSet.F, KitSet.H), KitShape.Panel, CanopyOut, 0.1f, 0f, false, ClutterTri0, ClutterTri1)),   // 2 m out over margin cells only (its section 13 row)
            D("parapet", All, KitShape.Run, 0.45f, 0.1f, 0f, false, RoofTri0, RoofTri1),
            D("cornice", All, KitShape.Run, 0.5f, 0.15f, 0f, false, RoofTri0, RoofTri1),
            North(St("sawtooth-roof-segment", S(KitSet.F), KitShape.Cap, 0.3f, 0.2f, RoofTri0, RoofTri1)),   // the teeth are FoundryGen's voxels; the kit skins them; north lights WinWarm at night (kr0, 2026-11-20)
            St("flat-roof-plant", S(KitSet.H, KitSet.I, KitSet.St)),
            St("roof-tank", S(KitSet.H, KitSet.I)),
            D("roof-ac-cluster", All),
            St("roof-shack", S(KitSet.H)),
            D("roof-antenna", All),
            St("roof-flue-stack", S(KitSet.F)),
            WallClut(D("pipe-run", S(KitSet.F, KitSet.I, KitSet.H), KitShape.Pipe, 0.5f, 0.05f, 0f, false, ClutterTri0, ClutterTri1)),   // a downpipe on a bay line
            WallClut(D("pipe-run-h", S(KitSet.F, KitSet.I, KitSet.H), KitShape.Pipe, 0.5f, 0.05f, 0f, false, ClutterTri0, ClutterTri1)), // a run along a floor line, one bay (kr0's id)
            Pk(WallClut(D("wall-ac", S(KitSet.F, KitSet.H), KitShape.Panel, 0.35f, 0.05f, 0f, false, ClutterTri0, ClutterTri1))),   // an AC unit on a middle bay (section 13 row; pack, CC0)
            Pk(WallClut(D("pipe-stack", S(KitSet.F, KitSet.I), KitShape.Pipe, 0.3f, 0.05f, 0f, false, ClutterTri0, ClutterTri1))),   // a riser one floor tall on a bay line (section 13 row; pack, CC0)
            D("cable-bundle", S(KitSet.H, KitSet.F)),
            D("sign-arm", S(KitSet.H)),
            Clut(D("fire-escape", S(KitSet.H), KitShape.Panel, FireEscapeOut, 0.05f, 0f, false, ClutterTri0, ClutterTri1)),   // one floor of a fire escape, 1.5 m out (its section 13 row); tenements, one a face
            D("balcony-cage", S(KitSet.H)),
            St("ladle-gantry", S(KitSet.F)),
            St("smelter-stack", S(KitSet.F)),
            St("cooling-tower", S(KitSet.I)),
            St("conveyor-bridge", S(KitSet.F)),
            St("control-spire", S(KitSet.St)),
            St("state-booth", S(KitSet.St)),
            St("state-barrier", S(KitSet.St)),
            St("fence", S(KitSet.I)),
            St("yard-gate", S(KitSet.F, KitSet.I)),
            St("yard-wall", S(KitSet.F, KitSet.St)),
            // ---- pending, never placed (KitPlan places only ids under Section13; K15): pack, CC0 meshes without a section 13 row. canopy-post and
            // door-metal-side wait on kr0 (slice 2b review, question 1); drain and manhole have no ground rule. Their GLBs stay in HlMeshRefs.
            Pk(Clut(D("canopy-post", S(KitSet.F, KitSet.H), KitShape.Post, CanopyOut, 0f, 0f, false, ClutterTri0, ClutterTri1))),   // a canopy's outer post, ground to the canopy (pending kr0; not placed)
            Pk(D("door-metal-side", S(KitSet.F), KitShape.Framed, 0.45f, 0.1f, 0.75f, false, BayTri0, BayTri1)),                     // a side door bay, 4 x 8 at the base (pending kr0; not placed)
            Pk(D("drain", S(KitSet.F, KitSet.H))),     // ground pieces: not placed (K10: no piece over a street cell under 12 m)
            Pk(D("manhole", S(KitSet.F, KitSet.H))),
        };

        /// How far the canopy stands out of the wall: section 13's 2 m, over margin cells only.
        public const float CanopyOut = 2f;
        /// How far a fire escape stands out of the wall (its section 13 row: 1.5 m), over a housing lot's own pavement only.
        public const float FireEscapeOut = 1.5f;

        public static readonly int BayBlank = IndexOf("bay-blank"), BayWindow = IndexOf("bay-window"), BayFurnaceBand = IndexOf("bay-furnace-band"), BayLoadingDoor = IndexOf("bay-loading-door"),
            BayPlated = IndexOf("bay-plated"), CornerPier = IndexOf("corner-pier"), Parapet = IndexOf("parapet"), Cornice = IndexOf("cornice"),
            SawtoothRoofSegment = IndexOf("sawtooth-roof-segment"), PipeRun = IndexOf("pipe-run"),
            BayWindowPair = IndexOf("bay-window-pair"), BayBlankBase = IndexOf("bay-blank-base"), BayLoadingDoor4 = IndexOf("bay-loading-door-4"), PipeRunH = IndexOf("pipe-run-h"),
            Canopy = IndexOf("canopy"), BayShutter = IndexOf("bay-shutter"), BayWorkshopFront = IndexOf("bay-workshop-front"), FireEscape = IndexOf("fire-escape"), WallAc = IndexOf("wall-ac"), PipeStack = IndexOf("pipe-stack"), CanopyPost = IndexOf("canopy-post"), DoorMetalSide = IndexOf("door-metal-side");

        /// True for an id section 13 lists (K15): the kit places no other piece.
        public static bool InSection13(int index) => index >= 0 && index < Section13;

        /// The catalogue index of a piece id, or -1.
        public static int IndexOf(string id)
        {
            for (int i = 0; i < Pieces.Length; i++) if (Pieces[i].Id == id) return i;
            return -1;
        }

        public static bool TryGet(int index, out KitPiece piece)
        {
            piece = index >= 0 && index < Pieces.Length ? Pieces[index] : null;
            return piece != null;
        }
    }
}
