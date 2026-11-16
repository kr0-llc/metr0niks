using System;

namespace Hardlight.Runtime.Diag
{
    // Frame times for the monitor overlay: a 240-frame ring of (time, ms). Compute() reads the frames of the last Window seconds
    // (at most 240) and gives the average, the 99th percentile and the worst. Pure (no UnityEngine) and allocation-free after construction.
    public sealed class FrameStats
    {
        public const int Capacity = 240;
        public const float Window = 2f;

        readonly float[] ms = new float[Capacity], at = new float[Capacity], scratch = new float[Capacity];
        int head, count;

        public float AvgMs { get; private set; }
        public float P99Ms { get; private set; }
        public float WorstMs { get; private set; }
        public int Frames { get; private set; }
        public float Fps => AvgMs > 0f ? 1000f / AvgMs : 0f;

        /// One frame: when it ended (seconds, any clock) and how long it took (seconds).
        public void Add(float now, float dt)
        {
            ms[head] = dt * 1000f; at[head] = now;
            head = (head + 1) % Capacity; if (count < Capacity) count++;
        }

        public void Clear() { head = count = 0; AvgMs = P99Ms = WorstMs = 0f; Frames = 0; }

        /// Fills AvgMs, P99Ms, WorstMs and Frames from the frames no older than Window seconds before now.
        public void Compute(float now)
        {
            int n = 0; float sum = 0f, worst = 0f;
            for (int i = 0; i < count; i++)
            {
                int k = (head - 1 - i + Capacity) % Capacity;
                if (now - at[k] > Window) break;
                float v = ms[k]; scratch[n++] = v; sum += v; if (v > worst) worst = v;
            }
            Frames = n;
            if (n == 0) { AvgMs = P99Ms = WorstMs = 0f; return; }
            Array.Sort(scratch, 0, n);
            AvgMs = sum / n; WorstMs = worst;
            P99Ms = scratch[Percentile(n, 0.99f)];
        }

        /// The index of the p-th percentile in a sorted run of n values (nearest rank).
        public static int Percentile(int n, float p)
        {
            int r = (int)Math.Ceiling(p * n) - 1;
            return r < 0 ? 0 : r >= n ? n - 1 : r;
        }
    }
}
