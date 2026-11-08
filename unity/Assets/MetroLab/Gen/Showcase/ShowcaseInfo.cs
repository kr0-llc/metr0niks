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
            public int EyeX, EyeZ;          // a tall row's eye shot (plan metres): picked at build for a clear line of sight (ShowcaseShots.PickEye)
            public int EyeDX;               // how far along the street the eye shot stands off the row's middle (metres), so no pillar stands in its frame
        }

        public struct End { public int Node; public EndKind Kind; public int X, Z; }

        public readonly List<Owner> Owners = new List<Owner>();
        public readonly List<Stop> Stops = new List<Stop>();
        public readonly List<End> Ends = new List<End>();
        public readonly HashSet<int> Backdrop = new HashSet<int>();   // lot ids of the low-detail city behind the rows: not a row, outside the manifest check (city-planning.md section 8)
        public readonly List<(int x, int z, int row)> Plinths = new List<(int, int, int)>();   // plinth centres, plan metres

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

        // Is the straight line from (x0, y0, z0) to (x1, y1, z1) blocked by a lot column or a solid (Macro) box before it comes within 'stop' metres of the end?
        // For labels: one hidden behind a building is not drawn. Metres, y up. Cheap enough for a dozen calls a quarter second.
        public static bool Occluded(MetroPlan p, float x0, float y0, float z0, float x1, float y1, float z1, float stop = 8f)
        {
            float dx = x1 - x0, dy = y1 - y0, dz = z1 - z0, len = (float)System.Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (len < 1e-3f) return false;
            float tEnd = System.Math.Max(0f, (len - stop) / len);
            for (float t = 0; t < tEnd; t += 4f / len)   // lot columns: a march every 4 m
            {
                float x = x0 + dx * t, y = y0 + dy * t, z = z0 + dz * t;
                if (!p.InCity((int)x, (int)z)) continue;
                int i = p.CellIndex((int)x, (int)z);
                if (p.Kind[i] == (byte)CellKind.Lot && p.LotId[i] != 0 && y < p.Roof[i]) return true;
            }
            var near = Near; near.Clear();
            int bx0 = (int)System.Math.Min(x0, x1) - 2, bx1 = (int)System.Math.Max(x0, x1) + 2, bz0 = (int)System.Math.Min(z0, z1) - 2, bz1 = (int)System.Math.Max(z0, z1) + 2;
            p.BoxesIn(System.Math.Max(0, bx0), System.Math.Max(0, bz0), System.Math.Min(p.SizeX, bx1), System.Math.Min(p.SizeZ, bz1), near);
            foreach (int k in near)
            {
                var b = p.Boxes[k];
                if (!b.Macro || b.Y1 <= 0 || (b.X1 - b.X0 < 4 && b.Z1 - b.Z0 < 4)) continue;   // solids only, and not a post
                float lo = 0, hi = tEnd;   // slab test along t
                if (!Slab(x0, dx, b.X0, b.X1, ref lo, ref hi) || !Slab(y0, dy, b.Y0, b.Y1, ref lo, ref hi) || !Slab(z0, dz, b.Z0, b.Z1, ref lo, ref hi)) continue;
                if (lo < hi) return true;
            }
            return false;
        }

        static readonly List<int> Near = new List<int>();   // reused: the labels call Occluded a few times a second

        static bool Slab(float o, float d, float a, float b, ref float lo, ref float hi)
        {
            if (System.Math.Abs(d) < 1e-6f) return o >= a && o < b;
            float t0 = (a - o) / d, t1 = (b - o) / d;
            if (t0 > t1) { float t = t0; t0 = t1; t1 = t; }
            lo = System.Math.Max(lo, t0); hi = System.Math.Min(hi, t1);
            return lo <= hi;
        }

        // Integer sine and cosine, scaled by 1024, for whole degrees (a table: no platform trig, so the Showcase plan and its golden are the same everywhere).
        static readonly short[] SinTab = { 0,18,36,54,71,89,107,125,143,160,178,195,213,230,248,265,282,299,316,333,350,367,384,400,416,433,449,465,481,496,512,527,543,558,573,587,602,616,630,644,658,672,685,698,711,724,737,749,761,773,784,796,807,818,828,839,849,859,868,878,887,896,904,912,920,928,935,943,949,956,962,968,974,979,984,989,994,998,1002,1005,1008,1011,1014,1016,1018,1020,1022,1023,1023,1024,1024 };
        public static int Sin1024(int deg)
        {
            deg = ((deg % 360) + 360) % 360;
            int q = deg / 90, r = deg % 90;
            switch (q) { case 0: return SinTab[r]; case 1: return SinTab[90 - r]; case 2: return -SinTab[r]; default: return -SinTab[90 - r]; }
        }
        public static int Cos1024(int deg) => Sin1024(deg + 90);

        // Is the direction (bx, by, bz) within 'deg' whole degrees of (ax, ay, az)? Dot products and a squared-cosine table: no trig, no sqrt.
        public static bool InCone(double ax, double ay, double az, double bx, double by, double bz, int deg)
        {
            double dot = ax * bx + ay * by + az * bz;
            if (dot <= 0) return false;
            double c = Cos1024(deg) / 1024.0;
            return dot * dot >= c * c * (ax * ax + ay * ay + az * az) * (bx * bx + by * by + bz * bz);
        }

        // Does a pillar (a Pillar-coloured Macro box) stand in the frame of a camera at (x, z) looking at (lx, lz)? Within 'range' metres and the half angle (whole degrees) of the view.
        public static bool PillarInView(MetroPlan p, float x, float z, float lx, float lz, float halfAngle = 38f, float range = 120f)
        {
            int deg = (int)halfAngle;
            double lookX = lx - x, lookZ = lz - z, r2 = (double)range * range;
            foreach (var b in p.Boxes)
            {
                if (b.Colour != Metr0niks.MetroLab.GenBase.Ink.Pillar || b.Y0 != 0 || !b.Macro) continue;
                double cx = (b.X0 + b.X1) * .5 - x, cz = (b.Z0 + b.Z1) * .5 - z, d2 = cx * cx + cz * cz;
                if (d2 > r2 || d2 < 1) continue;
                if (InCone(lookX, 0, lookZ, cx, 0, cz, deg)) return true;
            }
            return false;
        }

        // Is something solid overhead (a deck, a bridge, a canopy wider than a post) above the point (metres, y up)?
        public static bool Covered(MetroPlan p, float x, float y, float z)
        {
            foreach (var b in p.Boxes)
                if (b.Y1 > 0 && b.Y0 >= y && x >= b.X0 && x < b.X1 && z >= b.Z0 && z < b.Z1 && (b.X1 - b.X0 >= 4 || b.Z1 - b.Z0 >= 4)) return true;
            return false;
        }

        // The plan's own hash: everything a row added, the lots, the networks and the stops. Not mixed into PlanHash.
        public ulong Hash(MetroPlan p)
        {
            ulong h = 1469598103934665603UL;
            void Mix(int v) { unchecked { h ^= (uint)v; h *= 1099511628211UL; } }
            ulong ph = p.PlanHash(); Mix((int)(ph >> 32)); Mix((int)ph);
            foreach (var o in Owners) { Mix(o.Row); Mix(o.Box0); Mix(o.Box1); Mix(o.Disc0); Mix(o.Disc1); }
            foreach (var s in Stops) { Mix(s.EyeX); Mix(s.EyeZ); Mix(s.Row); Mix(s.StandX); Mix(s.StandZ); Mix(s.FaceX); Mix(s.FaceZ); Mix(s.Height); Mix(s.EyeDX); }
            Mix(Backdrop.Count);
            foreach (var e in Ends) { Mix(e.Node); Mix((int)e.Kind); Mix(e.X); Mix(e.Z); }
            foreach (var (x, z, r) in Plinths) { Mix(x); Mix(z); Mix(r); }
            return h;
        }
    }
}
