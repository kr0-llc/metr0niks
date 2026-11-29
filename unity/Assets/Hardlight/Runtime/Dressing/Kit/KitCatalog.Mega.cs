namespace Hardlight.Runtime.Dressing
{
    // The Foundry mega-factory kit drafts (ASSET-106, slice d of the mega-factory plan, kr0 2026-11-24): the hall shell and ladle crane, the megaworks
    // exterior and the ducts, imported as GLBs under Art/Meshes/FoundryKit/{Hall,Megaworks,Ducts}/ named kit-f-<Id>-lod<n>. They stay DRAFTS under review: no
    // map places one yet (foundry.json is untouched), no KitPlan or IndustryPlan reads them, and none is canon. This table is the id list the
    // hall slice will place from; it is separate from `Pieces` (the building kit's 40 section 13 ids), which a test pins.
    public static partial class KitCatalog
    {
        public sealed class MegaPiece
        {
            public string Id, Dir, Frame;       // id without the kit-f- prefix; the FoundryKit sub-folder; "wall" (origin at the lower-left on the wall plane) or "free" (footprint centre on y 0)
            public int Lods;                    // GLB LODs on disk: kit-f-<Id>-lod0 .. lod<Lods-1>
            public int[] Tris;                  // triangles per LOD
            public float W, H, D;               // metres: along x, up, and depth (relief for a wall piece)
            public bool Placed;                 // a map places it: only then does the mesh-refs rebuild keep it (false for every draft today; the hall slice sets it)
            public string Truth;                // S = voxel truth, D = view only, - = none (the plan's column)
            public string MeshName(int lod) => "kit-f-" + Id + "-lod" + lod;
        }

        public const string MegaStatus = "draft";   // under review on the Review Desk; never canon from here

        public static readonly MegaPiece[] MegaPieces =
        {
            new MegaPiece { Id = "ladle-crane-beam", Dir = "Hall", Frame = "free", Lods = 3, Tris = new[] { 216, 158, 30 }, W = 10.4f, H = 3.0f, D = 2.0f, Truth = "D" },
            new MegaPiece { Id = "ladle-crane-bridge-s32", Dir = "Hall", Frame = "free", Lods = 3, Tris = new[] { 998, 230, 56 }, W = 27.8f, H = 6.3f, D = 12.0f, Truth = "D" },
            new MegaPiece { Id = "ladle-crane-bridge-s40", Dir = "Hall", Frame = "free", Lods = 3, Tris = new[] { 1076, 230, 56 }, W = 35.8f, H = 6.3f, D = 12.0f, Truth = "D" },
            new MegaPiece { Id = "ladle-crane-bridge-s48", Dir = "Hall", Frame = "free", Lods = 3, Tris = new[] { 1150, 230, 56 }, W = 43.8f, H = 6.3f, D = 12.0f, Truth = "D" },
            new MegaPiece { Id = "ladle-crane-crab", Dir = "Hall", Frame = "free", Lods = 3, Tris = new[] { 614, 270, 94 }, W = 12.4f, H = 6.1f, D = 8.8f, Truth = "D" },
            new MegaPiece { Id = "ladle-crane-ropes", Dir = "Hall", Frame = "free", Lods = 2, Tris = new[] { 48, 20 }, W = 4.4f, H = 1.0f, D = 1.8f, Truth = "D" },
            new MegaPiece { Id = "ladle-hung", Dir = "Hall", Frame = "free", Lods = 3, Tris = new[] { 336, 122, 56 }, W = 9.2f, H = 8.0f, D = 8.6f, Truth = "-" },
            new MegaPiece { Id = "m-column-40", Dir = "Hall", Frame = "free", Lods = 3, Tris = new[] { 202, 78, 26 }, W = 5.6f, H = 40.0f, D = 3.6f, Truth = "S" },
            new MegaPiece { Id = "m-monitor-16", Dir = "Hall", Frame = "free", Lods = 3, Tris = new[] { 159, 72, 24 }, W = 12.4f, H = 6.4f, D = 16.4f, Truth = "-" },
            new MegaPiece { Id = "m-portal-16x16", Dir = "Hall", Frame = "wall", Lods = 2, Tris = new[] { 250, 47 }, W = 16.0f, H = 16.0f, D = 1.2f, Truth = "S" },
            new MegaPiece { Id = "m-roof-deck-4x8", Dir = "Hall", Frame = "free", Lods = 2, Tris = new[] { 32, 10 }, W = 8.0f, H = 0.45f, D = 4.0f, Truth = "-" },
            new MegaPiece { Id = "m-runway-16", Dir = "Hall", Frame = "free", Lods = 3, Tris = new[] { 188, 40, 14 }, W = 2.6f, H = 2.6f, D = 16.0f, Truth = "S" },
            new MegaPiece { Id = "m-runway-stop", Dir = "Hall", Frame = "free", Lods = 1, Tris = new[] { 30 }, W = 2.0f, H = 2.0f, D = 3.0f, Truth = "D" },
            new MegaPiece { Id = "m-truss-s32", Dir = "Hall", Frame = "free", Lods = 3, Tris = new[] { 276, 110, 42 }, W = 34.0f, H = 5.0f, D = 1.0f, Truth = "-" },
            new MegaPiece { Id = "m-truss-s40", Dir = "Hall", Frame = "free", Lods = 3, Tris = new[] { 324, 134, 42 }, W = 42.0f, H = 5.88f, D = 1.0f, Truth = "-" },
            new MegaPiece { Id = "m-truss-s48", Dir = "Hall", Frame = "free", Lods = 3, Tris = new[] { 372, 132, 42 }, W = 50.0f, H = 6.76f, D = 1.0f, Truth = "-" },
            new MegaPiece { Id = "mezz-deck-8", Dir = "Hall", Frame = "free", Lods = 2, Tris = new[] { 118, 10 }, W = 8.0f, H = 1.0f, D = 8.0f, Truth = "S" },
            new MegaPiece { Id = "mezz-ladder-8", Dir = "Hall", Frame = "free", Lods = 2, Tris = new[] { 168, 48 }, W = 1.4f, H = 8.0f, D = 1.2f, Truth = "-" },
            new MegaPiece { Id = "mezz-leg-8", Dir = "Hall", Frame = "free", Lods = 2, Tris = new[] { 214, 54 }, W = 2.0f, H = 8.0f, D = 2.0f, Truth = "S" },
            new MegaPiece { Id = "mezz-rail-8", Dir = "Hall", Frame = "free", Lods = 2, Tris = new[] { 82, 22 }, W = 8.0f, H = 1.2f, D = 0.3f, Truth = "-" },
            new MegaPiece { Id = "mezz-stair-8", Dir = "Hall", Frame = "free", Lods = 2, Tris = new[] { 476, 66 }, W = 3.4f, H = 9.1f, D = 7.8f, Truth = "-" },
            new MegaPiece { Id = "pipe-sea-16", Dir = "Megaworks", Frame = "free", Lods = 3, Tris = new[] { 1054, 218, 70 }, W = 16.0f, H = 6.0f, D = 16.0f, Truth = "S" },
            new MegaPiece { Id = "pipe-sea-16-turn", Dir = "Megaworks", Frame = "free", Lods = 3, Tris = new[] { 904, 286, 78 }, W = 16.0f, H = 6.0f, D = 16.0f, Truth = "S" },
            new MegaPiece { Id = "pipe-sea-16-riser", Dir = "Megaworks", Frame = "free", Lods = 3, Tris = new[] { 902, 252, 20 }, W = 16.0f, H = 14.0f, D = 16.0f, Truth = "S" },
            new MegaPiece { Id = "giant-pipe-16", Dir = "Megaworks", Frame = "free", Lods = 3, Tris = new[] { 412, 116, 28 }, W = 16.0f, H = 7.0f, D = 7.0f, Truth = "D" },
            new MegaPiece { Id = "giant-pipe-tee", Dir = "Megaworks", Frame = "free", Lods = 3, Tris = new[] { 396, 120, 29 }, W = 8.0f, H = 7.0f, D = 8.0f, Truth = "D" },
            new MegaPiece { Id = "giant-pipe-riser-16", Dir = "Megaworks", Frame = "free", Lods = 3, Tris = new[] { 384, 116, 22 }, W = 7.0f, H = 16.0f, D = 7.0f, Truth = "D" },
            new MegaPiece { Id = "pipe-pier-12", Dir = "Megaworks", Frame = "free", Lods = 2, Tris = new[] { 102, 38 }, W = 3.0f, H = 12.0f, D = 6.0f, Truth = "S" },
            new MegaPiece { Id = "pipe-bridge-40", Dir = "Megaworks", Frame = "free", Lods = 3, Tris = new[] { 854, 294, 36 }, W = 40.0f, H = 20.0f, D = 6.0f, Truth = "S" },
            new MegaPiece { Id = "stove-unit", Dir = "Megaworks", Frame = "free", Lods = 3, Tris = new[] { 1374, 558, 96 }, W = 12.0f, H = 44.0f, D = 12.0f, Truth = "S" },
            new MegaPiece { Id = "stove-flue-arch", Dir = "Megaworks", Frame = "free", Lods = 3, Tris = new[] { 420, 68, 28 }, W = 12.0f, H = 8.0f, D = 3.5f, Truth = "D" },
            new MegaPiece { Id = "chimney-thin-90", Dir = "Megaworks", Frame = "free", Lods = 3, Tris = new[] { 310, 84, 26 }, W = 4.0f, H = 90.0f, D = 4.0f, Truth = "S" },
            new MegaPiece { Id = "duct-wall-8", Dir = "Ducts", Frame = "wall", Lods = 3, Tris = new[] { 499, 168, 32 }, W = 8.0f, H = 16.0f, D = 3.0f, Truth = "S" },
            new MegaPiece { Id = "wall-duct-stack", Dir = "Ducts", Frame = "wall", Lods = 3, Tris = new[] { 368, 104, 18 }, W = 4.0f, H = 24.0f, D = 3.0f, Truth = "D" },
            new MegaPiece { Id = "wall-duct-header-8", Dir = "Ducts", Frame = "wall", Lods = 2, Tris = new[] { 138, 22 }, W = 8.0f, H = 2.5f, D = 2.5f, Truth = "S" },
            new MegaPiece { Id = "pipe-bundle-8", Dir = "Ducts", Frame = "wall", Lods = 3, Tris = new[] { 290, 68, 22 }, W = 8.0f, H = 2.0f, D = 2.0f, Truth = "-" },
            new MegaPiece { Id = "fume-duct-8", Dir = "Ducts", Frame = "free", Lods = 3, Tris = new[] { 212, 60, 10 }, W = 8.0f, H = 3.2f, D = 3.2f, Truth = "-" },
            new MegaPiece { Id = "fume-duct-elbow", Dir = "Ducts", Frame = "free", Lods = 3, Tris = new[] { 212, 60, 16 }, W = 4.0f, H = 3.2f, D = 4.0f, Truth = "-" },
            new MegaPiece { Id = "fume-duct-riser-16", Dir = "Ducts", Frame = "free", Lods = 3, Tris = new[] { 188, 60, 10 }, W = 3.2f, H = 16.0f, D = 3.2f, Truth = "-" },
            new MegaPiece { Id = "fume-hood-12", Dir = "Ducts", Frame = "free", Lods = 3, Tris = new[] { 184, 58, 30 }, W = 12.0f, H = 6.0f, D = 12.0f, Truth = "-" },
        };

        /// True for the mesh of a Mega piece nobody places yet (kit-f-<id>-lod<n>): HlMeshRefsBuilder leaves it out of HlMeshRefs, so a draft is not
        /// resident (the kit's 13 MiB mesh row, a web budget, counts every kit-f mesh in the refs).
        public static bool IsUnplacedMegaMesh(string meshName)
        {
            foreach (var p in MegaPieces)
            {
                if (p.Placed) continue;
                for (int l = 0; l < p.Lods; l++) if (p.MeshName(l) == meshName) return true;
            }
            return false;
        }

        /// The mega-factory draft piece with this id (no kit-f- prefix), or null.
        public static MegaPiece FindMega(string id)
        {
            foreach (var p in MegaPieces) if (p.Id == id) return p;
            return null;
        }
    }
}
