using System;

namespace Hardlight.Web
{
    // Cumulative enemy-seconds per 4 m cell over a district (TDD-D44: not a time series, so a raid stays near 100 KB).
    // x and z are metres from the district's corner; a point outside the district lands in the nearest edge cell.
    public sealed class HeatGrid
    {
        public const float CellM = 4f;
        public readonly int Cols, Rows;
        readonly float[] cells;

        public HeatGrid(float widthM, float depthM)
        {
            Cols = Math.Max(1, (int)Math.Ceiling(widthM / CellM)); Rows = Math.Max(1, (int)Math.Ceiling(depthM / CellM));
            cells = new float[Cols * Rows];
        }

        public int ColOf(float x) => Clamp((int)Math.Floor(x / CellM), Cols);
        public int RowOf(float z) => Clamp((int)Math.Floor(z / CellM), Rows);
        static int Clamp(int v, int n) => v < 0 ? 0 : v >= n ? n - 1 : v;

        public void Add(float x, float z, float seconds)
        {
            if (float.IsNaN(x) || float.IsNaN(z)) return;
            cells[RowOf(z) * Cols + ColOf(x)] += seconds;
        }

        public float At(int col, int row) => cells[row * Cols + col];
        public float Total { get { float t = 0; foreach (var c in cells) t += c; return t; } }
        public int Filled { get { int n = 0; foreach (var c in cells) if (c > 0) n++; return n; } }

        /// Sparse form: [[col,row,seconds],...] for the cells that were ever occupied, seconds to one place.
        public void Write(HlJson j)
        {
            j.Arr();
            for (int r = 0; r < Rows; r++)
                for (int c = 0; c < Cols; c++)
                {
                    float v = cells[r * Cols + c];
                    if (v > 0) j.Arr().Int(c).Int(r).Num(v, 1).EndArr();
                }
            j.EndArr();
        }
    }
}
