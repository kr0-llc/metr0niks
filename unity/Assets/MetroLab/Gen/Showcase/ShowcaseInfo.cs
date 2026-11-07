using System.Collections.Generic;

namespace Metr0niks.MetroLab
{
    public enum EndKind : byte { Terminal, Junction, StairFoot, RunOut, Tunnel, Gantry }

    // What the Showcase plan knows about itself beyond the cells: who built which boxes, where the stops are, how the lines end.
    // Gen only: no engine type. Kept out of PlanHash; the Showcase has its own hash (ShowcaseHash).
    public sealed class ShowcaseInfo
    {
        // The boxes and discs a row's builders added, as index ranges [Box0, Box1) and [Disc0, Disc1) into the plan's lists.
        public struct Owner { public int Row, Box0, Box1, Disc0, Disc1; }

        // A stop: the street spot to stand on (a mech's eye is 5.8 m up) and the face it looks at. Positions are plan metres.
        public struct Stop
        {
            public int Row, Slot;           // manifest row and slot
            public string Name, Label;      // Label: "4  Night Bazaar  ASSET-028  canon name"
            public int StandX, StandZ;      // on the street
            public int FaceX, FaceZ;        // the point on the row's front it looks at (plan metres)
            public int Height;              // the row's top, for the hero shot
            public int Width, Depth;        // the slot's size
            public int Out;                 // +1 the row lies north of the street, -1 south, 0 along it
        }

        public struct End { public int Node; public EndKind Kind; public int X, Z; }

        public readonly List<Owner> Owners = new List<Owner>();
        public readonly List<Stop> Stops = new List<Stop>();
        public readonly List<End> Ends = new List<End>();
        public readonly List<(int x, int z, int row)> Plinths = new List<(int, int, int)>();   // plinth centres, plan metres
        public int Roles;   // 1 when the colour-role fixes are applied (always, on this plan)

        // Crew tags climb walls only on slum and market lots (the Chop Shop is boxes, with its own tag); colour roles, city-planning.md section 4.
        public bool Tags(Lot lot) => lot.Use == Use.Slum || lot.Use == Use.Market;

        // Is the point (metres, y up) inside a lot column, a box or a disc? For the cameras: a shot never starts inside a solid.
        public static bool Solid(MetroPlan p, float x, float y, float z)
        {
            if (!p.InCity((int)x, (int)z)) return false;
            int i = p.CellIndex((int)x, (int)z);
            if (p.Kind[i] == (byte)CellKind.Lot && p.LotId[i] != 0 && y < p.Roof[i]) return true;
            foreach (var b in p.Boxes) if (b.Y1 > 0 && x >= b.X0 && x < b.X1 && z >= b.Z0 && z < b.Z1 && y >= b.Y0 && y < b.Y1) return true;
            foreach (var d in p.Discs)
            {
                if (d.Y1 <= 0 || y < d.Y0 || y >= d.Y1) continue;
                float dx = x - d.CX, dz = z - d.CZ, r2 = dx * dx + dz * dz;
                if (r2 >= d.R0 * d.R0 && r2 < d.R1 * d.R1) return true;
            }
            return false;
        }

        // The plan's own hash: everything a row added, the lots, the networks and the stops. Not mixed into PlanHash.
        public ulong Hash(MetroPlan p)
        {
            ulong h = 1469598103934665603UL;
            void Mix(int v) { unchecked { h ^= (uint)v; h *= 1099511628211UL; } }
            ulong ph = p.PlanHash(); Mix((int)(ph >> 32)); Mix((int)ph);
            foreach (var o in Owners) { Mix(o.Row); Mix(o.Box0); Mix(o.Box1); Mix(o.Disc0); Mix(o.Disc1); }
            foreach (var s in Stops) { Mix(s.Row); Mix(s.StandX); Mix(s.StandZ); Mix(s.FaceX); Mix(s.FaceZ); Mix(s.Height); }
            foreach (var e in Ends) { Mix(e.Node); Mix((int)e.Kind); Mix(e.X); Mix(e.Z); }
            foreach (var (x, z, r) in Plinths) { Mix(x); Mix(z); Mix(r); }
            return h;
        }
    }
}
