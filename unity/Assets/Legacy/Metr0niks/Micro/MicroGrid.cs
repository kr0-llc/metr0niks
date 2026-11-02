using UnityEngine;

namespace Metr0niks.Micro
{
    // The micro-voxel lattice of Grime Micro. The sim keeps 1 m destructible cells; the look divides every cell
    // into 20 x 20 x 20 micro voxels of 0.05 m. Nothing here stores anything: a micro voxel is only a hash of its
    // integer coordinates, so the C# side (tests, debris) and Voxel.shader (the lattice in object space) agree
    // without a texture. Hash() is mirrored line for line by MHash() in Voxel.shader.
    public static class MicroGrid
    {
        public const int PerCell = 20;
        public const float Voxel = 1f / PerCell;          // 0.05 sim metres
        public const int FaceCells = PerCell * PerCell;   // micro cells on one cell face: 400
        public const int CubeCells = 6 * FaceCells;       // on a whole 1 m cube: 2400

        public static uint Hash(int x, int y, int z)
        {
            unchecked
            {
                uint h = (uint)(x * 73856093) ^ (uint)(y * 19349663) ^ (uint)(z * 83492791);
                h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
                return h;
            }
        }

        // Grime: 1 at the ground, 0 at and above grimeHeight (sim metres), strength 0.38 in the paint.
        public static float Grime(float height, float grimeHeight) => 1 - Mathf.Clamp01(height / grimeHeight);

        // Windows. A glowing 1 m cell is two floors of 10 micro voxels, each floor with two panes, so a lit
        // face always shows four panes (3.1 m floors at the 10 m scale). Returns the pane index 0 to 3 at a micro
        // cell of the face (mu along the face's u, mv along its v, both 0 to 19), or -1 for frame and wall.
        // The ranges are mirrored by MPane() in Voxel.shader (a test reads the shader and compares them).
        public const int PaneCount = 4;
        public static readonly int[] PaneCols = { 2, 8, 11, 17 };   // across: first and last micro voxel of the two panes
        public static readonly int[] PaneRows = { 2, 7, 12, 17 };   // up: the same for the two floors
        // mu runs across the face (horizontal), mv runs up
        public static int Pane(int mu, int mv)
        {
            int col = (mu >= PaneCols[0] && mu <= PaneCols[1]) ? 0 : (mu >= PaneCols[2] && mu <= PaneCols[3]) ? 1 : -1;
            int row = (mv >= PaneRows[0] && mv <= PaneRows[1]) ? 0 : (mv >= PaneRows[2] && mv <= PaneRows[3]) ? 1 : -1;
            return col < 0 || row < 0 ? -1 : row * 2 + col;
        }

        // The cell faces are numbered as WorldView.Dir: 0 +x, 1 -x, 2 up, 3 down, 4 -sim y (unity forward), 5 +sim y (back).
        // On faces 0 and 5 the face's u axis is up and v is across; on 1 and 4 it is the other way round.
        public static bool UIsUp(int face) => face == 0 || face == 5;
        // The pane at a face's (u, v) micro cell, whatever the face's orientation
        public static int PaneOnFace(int face, int u, int v) => UIsUp(face) ? Pane(v, u) : Pane(u, v);

        // Tag patches: a street wall cell below TagHeight carries a patch on about 3 percent of its faces.
        public const float TagHeight = 3f;
        public static bool HasTag(int cx, int cy, int cz) => cz < (int)TagHeight && (Hash(cx * 7 + 3, cy * 5 + 1, cz * 11 + 9) >> 3) % 33 == 0;

        // Debris of a destroyed cell: 24 micro cubes, stateless. Positions are inside the cell (unity axes, y up),
        // each snapped to the lattice; velocity is outward and up; shade is a colour multiplier.
        public const int DebrisPerCell = 24;
        public struct Chip { public Vector3 Local, Velocity; public float Shade; }

        // One piece, no allocation: the game asks for pieces one at a time; the array form is for tests.
        public static Chip DebrisPiece(int cx, int cy, int cz, int k)
        {
            uint h = Hash(cx * 31 + k, cy * 17 + k * 3, cz * 13 - k);
            float a = (h & 255) / 256f, b = ((h >> 8) & 255) / 256f, c = ((h >> 16) & 255) / 256f;
            uint g = Hash(k + 5, cx - cy, cz + 77 * k);
            float d = (g & 255) / 255f, e = ((g >> 8) & 255) / 255f;
            var l = new Vector3(Snap(a), Snap(b), Snap(c));
            return new Chip
            {
                Local = l,
                Velocity = new Vector3((l.x - .5f) * 5 + (d - .5f) * 1.2f, 1.2f + e * 3.2f, (l.z - .5f) * 5 + (e - .5f) * 1.2f),
                Shade = .8f + ((g >> 16) & 3) * .1f,
            };
        }

        public static Chip[] Debris(int cx, int cy, int cz)
        {
            var o = new Chip[DebrisPerCell];
            for (int k = 0; k < o.Length; k++) o[k] = DebrisPiece(cx, cy, cz, k);
            return o;
        }

        static float Snap(float t) => (Mathf.Min(PerCell - 1, Mathf.FloorToInt(t * PerCell)) + .5f) * Voxel;

        public const float Gravity = 9.8f;

        // Position t seconds after the break, relative to the cell's minimum corner; ground is y = -cellBase.
        // One closed form, no state: a ballistic arc that stops where it first meets the ground.
        public static Vector3 ChipAt(Chip c, float t, float groundY)
        {
            var p = c.Local + c.Velocity * t; p.y -= .5f * Gravity * t * t;
            if (p.y < groundY + Voxel * .5f)
            {
                // landing time: solve local.y + vy t - g t^2 / 2 = ground
                float a = .5f * Gravity, bq = -c.Velocity.y, cq = groundY + Voxel * .5f - c.Local.y;
                float disc = bq * bq - 4 * a * cq;
                float tl = disc > 0 ? (-bq + Mathf.Sqrt(disc)) / (2 * a) : 0;
                tl = Mathf.Max(0, tl);
                p = c.Local + c.Velocity * tl; p.y = groundY + Voxel * .5f;
            }
            return p;
        }
    }
}
