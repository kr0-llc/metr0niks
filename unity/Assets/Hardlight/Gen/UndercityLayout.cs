using System.Collections.Generic;

namespace Hardlight.Gen
{
    // Undercity pass B (BOARD "Undercity pass B: plan", 2026-11-23): what UndercityGen built, for the views (RaidLevel.Under, as RaidLevel.Foundry).
    // NOT hashed. The voxels stay the truth for collision, sight, nav and breaking (TDD-D52); this record only names what the voxels are. A rule
    // that ever reads it must hash what it reads. The one rule that reads it today, Raid.pickSpawn's first wave, reads only the mound and the gate
    // rects, which come from the seed alone (every peer builds the same ones; the seed is in the raid's hash).
    //
    // All values in whole metres: x along the district, z across, y up from the street top (grid row = 1 + y).

    public enum UcLotKind : byte
    {
        Tenement,      // a slum building: base (shop floor, Rust or Ochre), middle (3 m floors), top (roof slab, parapet)
        Kerb,          // the lot on the avenue's 4 m kerb: an 8 m State base (Slate or Stone), 20 m or lower (EX-6: the band-2 vault face)
        WalledHalf,    // one half of the walled block (Walled)
        Tower,         // the corner tower landmark (cyberpunk_tower): an 8 m base over the whole lot, a shaft over its street corner
        Kit,           // Undercity pass C: one whole kit building (UcKitShapes.All[Shape]) stamped from its Runs under Rot; the kit mesh is its view
    }

    public sealed class UcLot
    {
        public UcLotKind Kind;
        public int Row, Half;              // the row (west to east street order), the half: -1 the low-z half, +1 the high-z half, 0 the whole row
        public int X, Z, W, D;             // footprint
        public int Base;                   // the shop floor's height (6 to 8; 8 on kerb lots)
        public int Floors;                 // 3 m floors over the base
        public int Roof;                   // the roof slab's top (stand at y = Roof): Base + 3 x Floors + 1
        public int Top;                    // the parapet's top: Roof + 1 (the building's height)
        public byte BaseInk, WallInk, RoofInk;
        public int Faces;                  // bit d (0 +x, 1 -x, 2 +z, 3 -z): the face fronts open ground at street level (a street, a yard, the gate, an empty lot)
        public int StreetFaces;            // bit d: the face fronts an east-west street (bits 2 and 3 only)
        public bool VaultFace;             // a street vault's door is set in this lot (VaultSites): the views leave it bare (CP-3, EX-6)
        public bool NearMound;             // capped at 24 m so the hill reads (CP-8)
        public bool Corner;                // an x face and a z face both front open ground
        // Tower lots only: the shaft over the base (x, z, w, d) and its top; the rest of the lot is the base's flat roof at Base + 1.
        public int ShaftX, ShaftZ, ShaftW, ShaftD, ShaftTop;
        public int CrownX, CrownZ;         // the roof cell a crown centres on (the view moves it off the sniper perch cells)
        // Kit lots only (pass C): the shape (UcKitShapes.All index), its rot (Unity yaw 90 Rot), the floor it stands on (0 the street, PodY on the
        // podium) and the shape's rotated footprint (X, Z, W, D is the 4 m lot it sits in; the mesh centres on KX + KW / 2, KZ + KD / 2).
        public int Shape = -1, Rot, Y, KX, KZ, KW, KD;
        public int Tint;                   // the map's per-building recolour index (MapLot.Tint, 0 to 255; 0 none): the view and shader offset hue and value by it
        public int ScalePct = 100;         // the mesh and voxels at this scale (100, 150, 200; MapLot.ScalePct): the view scales the mesh by ScalePct / 100
        public int Band;                   // pass C: the zone it stands in (1 low slum, 2 tall slum, 4 the megablock strip, 5 the podium)

        public int FloorLine(int f) => Base + 3 * f;   // f = 0 is the top of the base; f = Floors the roof slab's underside
        public bool Contains(int x, int z) => x >= X && x < X + W && z >= Z && z < Z + D;
    }

    // The walled block (one per district): two halves, a 20 m north-south gate street through it, and a fused mass over the gate at the top.
    public sealed class UcWalled
    {
        public int Row, X, Z, W, D;
        public int GateX, GateW;                       // the gate street (x range; it runs the row's full depth, street to street)
        public int MassZ, MassD, MassY0, MassY1;       // the fused mass over the gate (voxels in the halves' chunks): z range, underside, top (the roof)
        public int Roof, Top;
        public UcLot West, East;
        public bool InGate(int x, int z, int pad = 0) => x >= GateX - pad && x < GateX + GateW + pad && z >= Z - pad && z < Z + D + pad;
    }

    // A ramp flight of the terrace mound: an 8 m lane along z, 1 m up for every 2 m along (the deck ramp's slope), from Y0 to Y1.
    public struct UcRamp { public int X, W, Z, L, Y0, Y1, Dir; }   // Z..Z+L its along range, Dir +1 rising toward +z, -1 toward -z

    // A tread of the mound (x, z, w, d at floor y) and its 8 m strip kept clear of ramps and shacks.
    public struct UcTread { public int X, Z, W, D, Y; public int SX, SZ, SW, SD; }

    // The terrace mound (one per district): against the west edge, beside the insertion street, its front over that street. Four lanes of ramps
    // climb it in a zigzag on the front face (CP-1), each lane's tread behind its flight; the top is a plateau with shacks and the water tower.
    public sealed class UcTerrace
    {
        public int Row, X, Z, W, D, Front;           // Front: +1 the street is on +z (the front face at z = Z + D), -1 on -z (at z = Z)
        public int Steps, Rise, TopY;                // terraces, metres between them, the top's floor
        public int PlateauW;                         // the top plateau: x 0..PlateauW over the row's full depth
        public readonly List<UcRamp> Ramps = new List<UcRamp>();
        public readonly List<UcTread> Treads = new List<UcTread>();
        public readonly List<int[]> Shacks = new List<int[]>();   // x, z, w, d, h (voxels standing on the top)
        public int TowerX, TowerZ;                   // the water tower (view only)
        public bool Contains(int x, int z, int pad = 0) => x >= X - pad && x < X + W + pad && z >= Z - pad && z < Z + D + pad;
    }

    public sealed class UndercityLayout
    {
        public int Stream, AvA, Kerb, InsertSt;      // Kerb: the avenue's 4 m kerb starts here (AvA - 4); every lot ends at or before it
        public int[] Streets;
        public readonly List<int[]> Rows = new List<int[]>();       // z0, z1 per row
        public readonly List<UcLot> Lots = new List<UcLot>();
        public readonly List<int[]> Yards = new List<int[]>();      // x, z, w, d: the yards and empty lots between buildings (open ground)
        public UcWalled Walled;
        public UcTerrace Terrace;
        // Undercity pass C (city-planning s14): the north-south cross streets (x, w), the market square (x, z, w, d) and the zone edge
        public readonly List<int[]> Cross = new List<int[]>();
        public int[] Market;
        public bool Kit;                   // pass C kit lots (whole buildings); false: pass B tenements
        public readonly List<int[]> Prims = new List<int[]>();     // pass C: voxel-only boxes (x, y, z, w, h, d, ink): the kerb lots and fillers (an authored map's prims)

        /// <summary>The lot at (x, z) or null.</summary>
        public UcLot LotAt(int x, int z) { foreach (var l in Lots) if (l.Contains(x, z)) return l; return null; }
        public bool InMound(int x, int z) => Terrace != null && Terrace.Contains(x, z);
        /// <summary>Within pad metres of the gate street (its mass included).</summary>
        public bool NearGate(int x, int z, int pad) => Walled != null && Walled.InGate(x, z, pad);
    }
}
