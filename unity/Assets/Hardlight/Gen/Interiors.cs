using System.Collections.Generic;

namespace Hardlight.Gen
{
    // Foundry interiors, slice e0 (design/plans/2026-11-24-foundry-megafactory.md, TDD-D55): a roofed hall as a record, not as voxels. The geometry
    // (walls, trusses, roof) is plain prims in the map file; this record says where the roof is and where it is open, so later slices can ask
    // "is this point under a roof?". Engine-free, integer metres, y up from the street top (the map's y, the same y as RaidLevel marks and the
    // sim's floors). Not hashed: nothing here moves a grid or a state hash; a rule that reads it must hash what it reads.

    /// <summary>A box on the ground plane in metres: x0, z0 inclusive, x1, z1 exclusive.</summary>
    public struct IRect
    {
        public int X0, Z0, X1, Z1;
        public IRect(int x0, int z0, int x1, int z1) { X0 = x0; Z0 = z0; X1 = x1; Z1 = z1; }
        public bool Contains(float x, float z) => x >= X0 && x < X1 && z >= Z0 && z < Z1;
        public override string ToString() => "[" + X0 + "," + Z0 + "," + X1 + "," + Z1 + "]";
    }

    /// <summary>A wall opening: a ground rect (a thin slab through the wall), the floor it opens onto and its height.</summary>
    public struct IPortal
    {
        public IRect Rect; public int FloorY, H;
    }

    public sealed class Interior
    {
        public string Id;
        public IRect Rect;                    // the hall's footprint
        public int FloorY;                    // the floor's top
        public int CeilY;                     // the underside of the trusses: clear height is CeilY - FloorY (40 m on the Foundry)
        public int RoofY;                     // the top of the roof
        public readonly List<IRect> Bays = new List<IRect>();        // open roof bays: sky is open, things may drop in
        public readonly List<IPortal> Portals = new List<IPortal>(); // wall openings
        /// <summary>How things get in under the roof: "bays-and-doors" (the only value so far): a drop or a pod lands only through an open roof bay, a portal or a door's mouth, never through the closed roof (GDD-D202/D203). Empty = no rule (the map says nothing).</summary>
        public string DropRule = "";
        /// <summary>Boxes (x0, y0, z0, x1, y1, z1, map metres, y1 exclusive) that stand immune: the shell walls, the roof slab, portal lintels, main columns and runway girders (GDD-D204). A box lists the whole member; only its solid voxels are marked, so a cut or a bay in it is air.</summary>
        public readonly List<int[]> Immune = new List<int[]>();
        /// <summary>Sniper perches inside the hall (x, y, z of the standing cell): a deck a sniper may hold.</summary>
        public readonly List<int[]> Perches = new List<int[]>();

        public bool InOpenBay(float x, float z)
        {
            foreach (var b in Bays) if (b.Contains(x, z)) return true;
            return false;
        }
    }

    /// <summary>The level's interiors, in file order. Empty (never null) when the map has none.</summary>
    public sealed class InteriorSet
    {
        public static readonly InteriorSet Empty = new InteriorSet();
        public readonly List<Interior> Items = new List<Interior>();
        public int Count => Items.Count;
        public bool Any => Items.Count > 0;

        /// <summary>The ceiling height a point has under open sky: none.</summary>
        public const float NoCeiling = float.PositiveInfinity;

        /// <summary>The index of the interior whose rect holds (x, z), or -1. Rects never overlap, so at most one does.</summary>
        public int InteriorAt(float x, float z)
        {
            for (int i = 0; i < Items.Count; i++) if (Items[i].Rect.Contains(x, z)) return i;
            return -1;
        }

        /// <summary>True when (x, z) is over an open roof bay of the interior it is in.</summary>
        public bool InOpenBay(float x, float z)
        {
            int i = InteriorAt(x, z);
            return i >= 0 && Items[i].InOpenBay(x, z);
        }

        /// <summary>True when the point is inside an interior's rect, under its CeilY, and not in an open bay: the roof is over it.</summary>
        public bool UnderRoof(float x, float y, float z)
        {
            int i = InteriorAt(x, z);
            if (i < 0) return false;
            var it = Items[i];
            return y < it.CeilY && !it.InOpenBay(x, z);
        }

        /// <summary>The height of the ceiling over (x, z): the interior's CeilY, or NoCeiling outside every interior and over an open bay.</summary>
        public float CeilingAt(float x, float z)
        {
            int i = InteriorAt(x, z);
            if (i < 0 || Items[i].InOpenBay(x, z)) return NoCeiling;
            return Items[i].CeilY;
        }
    }
}
