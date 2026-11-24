using System;
using Hardlight.Gen;

namespace Hardlight.Sim
{
    // Foundry casting hall, slice f (design/plans/2026-11-24-foundry-casting-hall.md, GDD-D202 to D204 Proposed): the sim rules that read the interior
    // record (Gen/Interiors.cs, RaidLevel.Interiors). Every rule is gated on Level.Interiors.Any, so a map with no interior (the Undercity, the Foundry
    // today) plays and hashes exactly as before. Nothing here is hashed: the record comes from the map file, and the handshake already hashes every map
    // file (District.MapsHash), so two peers read the same record. Frames: the record's y is the map's y (up from the street top); the grid row of
    // record y is y + 1 (FoundryMapLevel stamps prim y at row 1 + y). The drop caps compare in the record's y, one metre under the true slab
    // underside, which is the safe side.
    public static class RaidInteriors
    {
        /// <summary>See Raid.IsShellCell; the static form District.Carve uses so shell cells carve into chunks of their own.</summary>
        public static bool ShellCell(VoxelGrid g, InteriorSet set, int x, int row, int z)
        {
            int i = set.InteriorAt(x + 0.5f, z + 0.5f);
            if (i < 0) return false;
            var it = set.Items[i];
            if (row < it.FloorY + 1 || row >= g.H || g.Cells[g.Index(x, row, z)] == 0) return false;
            if (x < it.Rect.X0 + Raid.HallWallM || x >= it.Rect.X1 - Raid.HallWallM || z < it.Rect.Z0 + Raid.HallWallM || z >= it.Rect.Z1 - Raid.HallWallM) return true;
            if (row >= it.CeilY) return !it.InOpenBay(x + 0.5f, z + 0.5f);
            for (int r = it.FloorY + 1; r <= it.CeilY && r < g.H; r++) if (g.Cells[g.Index(x, r, z)] == 0) return false;
            return true;
        }
    }

    public sealed partial class Raid
    {
        /// <summary>The 2 m wall ring of a hall's rect (the plan's shell walls): the outer WallM metres on every side, floor to roof, are shell.</summary>
        public const int HallWallM = 2;
        /// <summary>A body that starts under a roof starts this far under the ceiling, on top of its own height.</summary>
        public const float DropMargin = 1f;

        // ---- the one drop rule

        /// <summary>
        /// The one drop rule (GDD-D202). A body of height h that would start at y over (x, z): inside a hall's rect and not over an open bay, it starts
        /// at most CeilY - h - DropMargin (under the ceiling, never above or in the slab); anywhere else, and over a bay, y is returned unchanged
        /// (a bay drop falls from the sky through the bay as before). The caller keeps y at or over the floor it lands on.
        /// </summary>
        public float CapDropY(float x, float z, float y, float h, float r = 0f)
        {
            var I = Level.Interiors;
            if (!I.Any) return y;
            int i = I.InteriorAt(x, z);
            if (i < 0 || InBay(I.Items[i], x, z, r)) return y;
            return Math.Min(y, I.Items[i].CeilY - h - DropMargin);
        }

        /// <summary>
        /// A floor that would put a body on a hall's roof (feet at or over CeilY, inside the rect, not over a bay) is the floor under the roof instead:
        /// the highest floor below the ceiling at (x, z). Any other floor is returned unchanged.
        /// </summary>
        public float UnderRoofFloor(float x, float z, float floorY, float r)
        {
            var I = Level.Interiors;
            if (!I.Any) return floorY;
            int i = I.InteriorAt(x, z);
            if (i < 0 || InBay(I.Items[i], x, z, r) || floorY < I.Items[i].CeilY) return floorY;
            return FloorAt(x, z, r, I.Items[i].CeilY - 1f - HlTune.StepUp);
        }

        /// <summary>True when the whole footprint of radius r round (x, z) is over one open bay (so a body there falls through it; one that overlaps the slab lip is capped under the ceiling).</summary>
        static bool InBay(Interior it, float x, float z, float r) { foreach (var b in it.Bays) if (x - r >= b.X0 && x + r <= b.X1 && z - r >= b.Z0 && z + r <= b.Z1) return true; return false; }

        /// <summary>True when a standing place at (x, z) with its feet at top is on a hall's roof: inside the rect, not over a bay, at or over the ceiling. A sniper never perches there.</summary>
        internal bool OnHallRoof(float x, float z, float top)
        {
            var I = Level.Interiors;
            if (!I.Any) return false;
            int i = I.InteriorAt(x, z);
            return i >= 0 && !I.Items[i].InOpenBay(x, z) && top >= I.Items[i].CeilY;
        }

        /// <summary>
        /// Door hatches (GDD-D202, Convoy hook 1): a hatch at (x, z) with its drones' feet at hatchY is open when it is not in a solid cell, and, in a hall
        /// away from the bays, is under the ceiling with nothing solid (a deck) between it and the ceiling over the drone's 2 m body.
        /// </summary>
        public bool HatchOpen(float x, float z, float hatchY)
        {
            var g = District.Grid; int cx = (int)Math.Floor(x), cz = (int)Math.Floor(z);
            var I = Level.Interiors;
            int i = I.Any ? I.InteriorAt(x, z) : -1;
            bool roofed = i >= 0 && !I.Items[i].InOpenBay(x, z);
            if (roofed && hatchY + 2f > I.Items[i].CeilY) return false;
            int top = roofed ? I.Items[i].CeilY : (int)Math.Ceiling(hatchY + 2f) - 1;
            for (int row = (int)Math.Floor(hatchY); row <= top; row++)
                if (g.InBounds(cx, row, cz) && g.Cells[g.Index(cx, row, cz)] != 0) return false;
            return true;
        }

        // ---- the roof carries no node (pods, spawns, perches and walkers all come off the nav)

        /// <summary>The nav's bar: null with no interior; else true for a standing cell on a hall's roof, wall tops and portal lintels (feet row over the slab underside, inside the rect, outside the bays).</summary>
        Func<int, int, int, bool> roofBar()
        {
            var I = Level.Interiors;
            if (!I.Any) return null;
            return (x, y, z) =>
            {
                int i = I.InteriorAt(x + 0.5f, z + 0.5f);
                return i >= 0 && !I.Items[i].InOpenBay(x + 0.5f, z + 0.5f) && y >= I.Items[i].CeilY + 1;
            };
        }

        // ---- the immune shell (GDD-D204)

        /// <summary>
        /// Shell cells of interior it, at grid cell (x, row, z) (row = record y + 1). A cell is shell when it is inside the rect, above the floor, and
        /// (a) in the wall ring, the outer HallWallM metres of the rect on any side, at any height (so jambs and lintels are in it, and the rect's
        /// portal cuts are empty cells), or (b) at or over the row of the clear height (record CeilY, one row under the slab's underside) outside the
        /// open bays: the roof slab and whatever stands on it, or (c) in a full-height column: every row from the floor row to the ceiling row at this
        /// (x, z) is solid. Decks, legs, ramps and props that stand clear of the walls, roof and columns are not shell.
        /// </summary>
        public bool IsShellCell(Interior it, int x, int row, int z) => RaidInteriors.ShellCell(District.Grid, Level.Interiors, x, row, z);

        void initInteriors()
        {
            var I = Level.Interiors;
            if (!I.Any) return;
            var g = District.Grid;
            foreach (var it in I.Items)
            {
                int top = Math.Min(g.H - 1, it.RoofY + 8);   // what stands on the slab, a little way up, is shell too
                for (int z = it.Rect.Z0; z < it.Rect.Z1; z++)
                    for (int x = it.Rect.X0; x < it.Rect.X1; x++)
                    {
                        if (!g.InBounds(x, 1, z)) continue;
                        for (int row = it.FloorY + 1; row <= top; row++)
                        {
                            int c = District.ChunkOf[g.Index(x, row, z)];
                            if (c <= District.GroundId || District.Shell.Contains(c)) continue;
                            if (IsShellCell(it, x, row, z)) District.Shell.Add(c);
                        }
                    }
            }
        }
    }
}
