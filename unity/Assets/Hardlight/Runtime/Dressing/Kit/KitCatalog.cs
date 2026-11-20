using System;

namespace Hardlight.Runtime.Dressing
{
    // The Foundry Belt building kit (design/city-planning.md section 13, design/plans/2026-11-20-foundry-city-kit.md, TDD-D52 proposed).
    // This file is the catalogue: the 34 piece ids of section 13, their sets, whether they are structure (voxels) or dressing (view only),
    // and the budget numbers of the plan's section 2. No UnityEngine here: KitPlan and the tests read it without a scene.
    public enum KitSet : byte { F, H, St, I }                 // Foundry, Housing, State, Infra
    public enum KitZone : byte { Base, Middle, Top, Roof }
    // The section 12 kinds the kit dresses (slice 2): halls, the flank shed, the smelter, the weigh-gate's scale house and the control spire's
    // base. Cooling towers, gantries and the spire top are landmarks (slice 3); the depot is a yard, not a mass.
    public enum KitBuilding : byte { Hall, Shed, Smelter, ScaleHouse, Spire }
    // How KitMeshes builds a piece in code until its .glb exists (slice 2): None = no mesh yet.
    public enum KitShape : byte { None, Panel, Plated, Framed, Pier, Run, Cap, Pipe }

    public sealed class KitPiece
    {
        public string Id; public KitSet[] Sets; public bool Structure;   // S (voxels the generator writes) or D (view only)
        public KitShape Shape; public float Relief, Bevel, Inset;        // metres off the voxel face; the bevel; a framed piece's frame width
        public bool Glow;                                                // its pane (the furnace band) or glazing (the sawtooth's north lights) draws with the glow material (WinWarm), always
        public bool Window;                                              // a window bay: the frame is the wall's mass colour, the pane is dark glass, and an instance with Lit set draws it warm
        public bool Clutter;                                             // a clutter piece (pipes): drawn at LOD0 only, thin, never on a roof (K11, K12)
        public int Tri0, Tri1;                                           // the triangle budget, LOD0 and LOD1
        public bool Built => Shape != KitShape.None;
        public bool In(KitSet s) => Array.IndexOf(Sets, s) >= 0;
    }

    public static class KitCatalog
    {
        // ---- the grid (section 13 "Grid"; every number a tunable)
        public const int Bay = 4, Floor = 4, HallBase = 8, TopBand = 4, CornerMin = 2, CornerMax = 4;
        public const int ClearUnder = 12;                 // K10: nothing hangs lower than this over a street, apron, plaza, lane, rail or pad cell
        public const float Skin = 0.02f, MaxRelief = 0.5f;  // a skin sits this proud of the voxel face; a D piece's relief cap unless its row says more

        // ---- the budget (plan section 2; T)
        public const int ChunkM = 64;                     // a kit chunk: 64 x 64 m, one merged mesh per LOD
        public const int BayTri0 = 80, BayTri1 = 16, PierTri0 = 120, PierTri1 = 24, RoofTri0 = 40, RoofTri1 = 12, ClutterTri0 = 150, ClutterTri1 = 0;
        public const int RingTrisDesktop = 600000, RingTrisWeb = 320000;
        public const int RenderersDesktop = 48, RenderersWeb = 32, DrawCallsDesktop = 200, DrawCallsWeb = 120, Passes = 3;   // lit, depth-normals, ink mask
        public const int InstancesPerChunk = 600, WallInstances = 16000, MaxMaterials = 6;
        public const int MeshBytesMax = 12 * 1024 * 1024;
        // What a merged kit vertex costs: position 12 + normal 12 + colour 4 + uv 8 bytes; a quad is 4 vertices and 6 indices, 2 bytes an index
        // while a chunk's mesh stays at 65,535 vertices or fewer and 4 above (DistrictView.MergeKit switches to UInt32). The plan's 24 bytes
        // counted the position and the colour only.
        public const int VertexBytes = 36, IndexBytes = 2, IndexBytesWide = 4, IndexWideOver = 65535;
        /// Bytes an index costs in a merged mesh of this many vertices.
        public static int IndexBytesFor(long vertices) => vertices > IndexWideOver ? IndexBytesWide : IndexBytes;
        /// Bytes of merged mesh data for a triangle count (a quad is 2 triangles and 4 vertices).
        public static long MeshBytes(long triangles) => triangles * 2 * VertexBytes + triangles * 3 * IndexBytes;
        public const float Lod0Desktop = 64f, Lod1Desktop = 160f, Lod0Web = 48f, Lod1Web = 112f, LodSlack = 4f;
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
        static KitPiece Lights(KitPiece p) { p.Glow = true; return p; }
        static KitPiece St(string id, KitSet[] sets, KitShape shape = KitShape.None, float relief = 0f, float bevel = 0f, int t0 = 0, int t1 = 0) =>
            new KitPiece { Id = id, Sets = sets, Structure = true, Shape = shape, Relief = relief, Bevel = bevel, Tri0 = t0, Tri1 = t1 };

        // Reliefs are the Blender pieces' (art/hardlight/kit/foundry/pieces.json, ASSET-081). The art also carries four names that are not
        // section 13 ids; the kit reads them as variants of an id, pending kr0's yes for section 13 (city-planning.md is not edited here):
        //   bay-window-pair     a bay-window variant (two narrow windows; KitPlan.VSmall)
        //   bay-blank-base      bay-blank at base height (the 8 m base bay with its plinth)
        //   bay-loading-door-4  bay-loading-door 4 m wide: the personnel door (KitPlan.PersonnelDoor)
        //   pipe-run-h          pipe-run laid horizontally (KitPlan.VRun)
        // Section 13's table, in its order. Slice 1 builds the hall and shed skins (the pieces with a shape); the rest land in slices 2 to 4.
        public static readonly KitPiece[] Pieces =
        {
            D("bay-blank", All, KitShape.Panel, 0.3f, 0.12f, 0f, false, BayTri0, BayTri1),
            Win(D("bay-window", All, KitShape.Framed, 0.3f, 0.08f, 0.7f, false, BayTri0, BayTri1)),
            D("bay-furnace-band", S(KitSet.F), KitShape.Framed, 0.4f, 0.1f, 0.5f, true, BayTri0, BayTri1),
            D("bay-shutter", S(KitSet.H)),
            D("bay-loading-door", S(KitSet.F), KitShape.Framed, 0.5f, 0.1f, 0.75f, false, BayTri0, BayTri1),
            D("bay-workshop-front", S(KitSet.H)),
            D("bay-plated", S(KitSet.F, KitSet.H), KitShape.Plated, 0.3f, 0.1f, 0.5f, false, BayTri0, BayTri1),
            D("corner-pier", All, KitShape.Pier, 0.5f, 0.15f, 0f, false, PierTri0, PierTri1),
            D("pier-buttress", S(KitSet.F, KitSet.I)),
            D("canopy", S(KitSet.F, KitSet.H)),
            D("parapet", All, KitShape.Run, 0.45f, 0.1f, 0f, false, RoofTri0, RoofTri1),
            D("cornice", All, KitShape.Run, 0.5f, 0.15f, 0f, false, RoofTri0, RoofTri1),
            Lights(St("sawtooth-roof-segment", S(KitSet.F), KitShape.Cap, 0.3f, 0.2f, RoofTri0, RoofTri1)),   // the teeth are FoundryGen's voxels; the kit skins them; the glazing glows (round 2)
            St("flat-roof-plant", S(KitSet.H, KitSet.I, KitSet.St)),
            St("roof-tank", S(KitSet.H, KitSet.I)),
            D("roof-ac-cluster", All),
            St("roof-shack", S(KitSet.H)),
            D("roof-antenna", All),
            St("roof-flue-stack", S(KitSet.F)),
            Clut(D("pipe-run", S(KitSet.F, KitSet.I, KitSet.H), KitShape.Pipe, 0.5f, 0.05f, 0f, false, ClutterTri0, ClutterTri1)),   // a downpipe on a bay line (Variant 0) or a run along a floor line (Variant 1)
            D("cable-bundle", S(KitSet.H, KitSet.F)),
            D("sign-arm", S(KitSet.H)),
            D("fire-escape", S(KitSet.H)),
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
        };

        public static readonly int BayBlank = IndexOf("bay-blank"), BayWindow = IndexOf("bay-window"), BayFurnaceBand = IndexOf("bay-furnace-band"), BayLoadingDoor = IndexOf("bay-loading-door"),
            BayPlated = IndexOf("bay-plated"), CornerPier = IndexOf("corner-pier"), Parapet = IndexOf("parapet"), Cornice = IndexOf("cornice"),
            SawtoothRoofSegment = IndexOf("sawtooth-roof-segment"), PipeRun = IndexOf("pipe-run");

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
