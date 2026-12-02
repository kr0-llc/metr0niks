using System;

namespace Metr0niks.MetroLab
{
    // The walk (V): a pure step on the plan's macro nav, so a mech-height eye follows the street without physics.
    // Cells are 8 m; a node is a standing layer (metres). A step may climb at most MetroPlan.MaxStep per cell and
    // never enters a cell with no node near the current height, so walls, lots and pillars stop it and ramps carry it.
    public static class ShowcaseWalk
    {
        public const float Speed = 8f, Eye = 5.8f;   // m/s on foot; the 6.5 m marker's head

        // The layer of the cell under (x, z) within MaxStep of y, nearest first; -1 when the cell cannot be entered.
        public static int Layer(MetroPlan p, float x, float z, int y)
        {
            if (x < 0 || z < 0 || x >= p.SizeX || z >= p.SizeZ) return -1;
            int i = p.CellIndex((int)x, (int)z), best = -1, bd = int.MaxValue;
            for (int k = p.NodeStart[i]; k < p.NodeStart[i + 1]; k++)
            {
                int d = Math.Abs(p.NodeY[k] - y);
                if (d <= MetroPlan.MaxStep && d < bd) { bd = d; best = p.NodeY[k]; }
            }
            return best;
        }

        // Moves from (x, z) at layer y by (dx, dz) metres; if the full step is blocked it slides along one axis.
        public static (float x, float z, int y) Step(MetroPlan p, float x, float z, int y, float dx, float dz)
        {
            int l = Layer(p, x + dx, z + dz, y);
            if (l >= 0) return (x + dx, z + dz, l);
            l = Layer(p, x + dx, z, y);
            if (l >= 0) return (x + dx, z, l);
            l = Layer(p, x, z + dz, y);
            if (l >= 0) return (x, z + dz, l);
            return (x, z, y);
        }
    }
}
