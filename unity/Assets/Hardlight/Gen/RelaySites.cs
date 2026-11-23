using System;
using System.Collections.Generic;

namespace Hardlight.Gen
{
    /// <summary>GDD-D167: a relay's kind: Street (a spot a mech walks to, and what the fail-safe calls a relay it gives up on), Under (a deck or
    /// canopy over it), Roof (one jet up from a walkable cell, its jet cell in the mark), Pocket (in a spawn pocket).</summary>
    public enum RelayKind : byte { Pocket, Under, Roof, Street }

    // GDD-D197 (Accepted, kr0 2026-11-23: "the map has n number of relays placed around the map. They all have to be activated"): a map's Uplink
    // relays are the ones its authored file lists, every one needed, at every alert. A map with no list has no relay and an open terminal. This
    // replaces D167/D180's generated placement (tiers, spacing, loop cap, fallback chains), which is gone. No voxel is written: a relay is a Relay
    // mark on a cell, the views draw the mast.
    //
    // Holds: [0] tier mask (every tier on an authored relay; read by no rule since D197, kept for the Foundry's own spot marks), [1] kind, [2] 0,
    // [3..5] a Roof relay's jet cell x, feet y, z (else -1), then 3 fallback cells (x, feet y, z; -1: an authored relay has none, so the sim's
    // fail-safe counts a relay it cannot reach as spliced). A relay's own feet y is Mark.Y + 1 (a mark's Y is metres above the street top).
    public static class RelaySites
    {
        public const int Stream = 0x2E1A;
        public const int Tier1 = 1, Tier2 = 2, Tier3 = 4;
        public const int EdgeIn = 8;                         // metres inside the district's edges
        public const int Fallbacks = 3;                      // fallback slots in a mark's Holds (empty on authored relays)
        public const float RelayMid = 3f;                    // the splice box above the relay's floor (what the chest line looks at)
        public const int RiseLo = 5;                         // a Roof relay is at least this far above its jet cell
        public const float GenMargin = 3f;                   // Gen keeps this far under the default jet peak (AH-3)
        public const int JetReach = 8;                       // metres in plan from the jet cell to the relay
        public const int UnderLo = 8, UnderHi = 24;          // a cover this far over the feet makes a cell Under

        /// <summary>The default jet's peak over the take-off floor (HlTune JetVy 20, JetTime 0.6, JetGravity 6, Gravity 30): about 15.4 m.</summary>
        public static float JetPeak(float vy = 20f, float t = 0.6f, float gj = 6f, float g = 30f)
        {
            float rise = vy * t - 0.5f * gj * t * t, v1 = vy - gj * t;
            return rise + (v1 > 0 ? v1 * v1 / (2f * g) : 0f);
        }

        /// <summary>The tier bit an alert reads (the Foundry's spot marks still carry tiers; no rule reads them since GDD-D197).</summary>
        public static int TierOf(int alert) => alert <= 1 ? Tier1 : alert == 2 ? Tier2 : Tier3;
        public static bool InTier(Mark m, int alert) => m.Kind == MarkKind.Relay && m.Holds != null && m.Holds.Length > 0 && (m.Holds[0] & TierOf(alert)) != 0;
        public static RelayKind KindOf(Mark m) => (RelayKind)m.Holds[1];
        public static int Floor(Mark m) => m.Y + 1;
        public static bool HasJet(Mark m, out int x, out int y, out int z) { x = m.Holds[3]; y = m.Holds[4]; z = m.Holds[5]; return x >= 0; }
        /// <summary>Fallback k (0 to 2) of a relay mark: false when the chain is shorter.</summary>
        public static bool Fallback(Mark m, int k, out int x, out int y, out int z)
        {
            int at = 6 + 3 * k;
            x = y = z = -1;
            if (k < 0 || k >= Fallbacks || m.Holds.Length < at + 3 || m.Holds[at] < 0) return false;
            x = m.Holds[at]; y = m.Holds[at + 1]; z = m.Holds[at + 2];
            return true;
        }

        static float Dist(float ax, float az, float bx, float bz) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));

        static bool Covered(VoxelGrid g, int x, int y, int z)
        {
            for (int k = UnderLo; k <= UnderHi; k++) if (g.Get(x, y + k, z) != 0) return true;
            return false;
        }

        /// <summary>A jet from the cell (jx, jy, jz) reaches the perch (x, y, z): the column over the jet cell is clear to the perch's floor + 8 m, and a
        /// line at the perch's chest height runs clear from over the jet cell to the relay's splice box.</summary>
        public static bool JetClear(VoxelGrid g, int jx, int jy, int jz, int x, int y, int z)
        {
            for (int k = jy; k <= y + 8; k++) if (g.Get(jx, k, jz) != 0) return false;
            return VaultSites.Line(g, jx + 0.5f, y + 4f, jz + 0.5f, x + 0.5f, y + RelayMid, z + 0.5f);
        }

        // ================= authored relays (Undercity pass C: an authored map's `relays`; design/plans/2026-11-23-authored-maps.md)

        /// <summary>GDD-D197 (kr0 2026-11-23: "the map has n number of relays placed around the map. They all have to be activated"): places the relays
        /// an authored map names, x, y (metres above the street, as Mark.Y), z each. No tiers, spacing, loop cap or fallback chain: every relay
        /// stands at every alert (Holds[0] has every tier bit), and the lock asks for all of them. Kind from the cell
        /// (Pocket, Under, Street; Roof with its jet cell when the feet cannot walk there but one jet reaches it).</summary>
        public static void PlaceAuthored(RaidLevel lv, IList<int[]> spots)
        {
            if (lv.Grid == null || lv.Extract == null) return;
            var w = new Walk(lv.Grid, 0);
            int tNode = w.NodeNear(lv.Extract[0], lv.Extract[1] + 1, lv.Extract[2]);
            var fromT = tNode >= 0 ? w.Dijkstra(tNode) : null;
            foreach (var sp in spots)
            {
                int x = sp[0], y = sp[1], z = sp[2];
                var holds = new int[6 + 3 * Fallbacks];
                for (int k = 0; k < holds.Length; k++) holds[k] = -1;
                var kind = lv.PocketAt(x + 0.5f, z + 0.5f) >= 0 ? RelayKind.Pocket : Covered(lv.Grid, x, y + 1, z) ? RelayKind.Under : RelayKind.Street;
                holds[0] = Tier1 | Tier2 | Tier3; holds[1] = (int)kind; holds[2] = 0;
                if (fromT != null)
                {
                    int n0 = w.NodeNear(x, y + 1, z);
                    if (n0 < 0 || fromT[n0] == int.MaxValue)   // not walked to: a roof, if one jet from a reachable cell reaches it
                    {
                        int j = JetCell(lv.Grid, w, fromT, x, y + 1, z);
                        if (j >= 0) { holds[1] = (int)RelayKind.Roof; holds[3] = w.X[j]; holds[4] = w.Y[j]; holds[5] = w.Z[j]; }
                    }
                }
                lv.Marks.Add(new Mark(MarkKind.Relay, x, y, z, holds));
            }
        }

        /// <summary>GDD-D197: what is wrong with an authored map's relays: one line per relay no walk or single jet reaches from the terminal, one
        /// inside the Uplink's clear disc, within EdgeIn of an edge, or on another's spot. Empty when all is well.</summary>
        public static List<string> AuthoredViolations(RaidLevel lv)
        {
            var bad = new List<string>(); var g = lv.Grid;
            int tx = lv.Extract[0], tz = lv.Extract[2];
            var w = new Walk(g, 0);
            var fromT = w.Dijkstra(w.NodeNear(tx, lv.Extract[1] + 1, tz));
            var seen = new HashSet<long>();
            foreach (var m in lv.Marks)
            {
                if (m.Kind != MarkKind.Relay) continue;
                string at = $"relay {m.X},{m.Y},{m.Z}";
                if (!seen.Add(((long)m.X << 40) | ((long)m.Y << 20) | (uint)m.Z)) bad.Add($"{at}: two relays on one spot");
                if (Dist(m.X, m.Z, tx, tz) < RaidGen.ClearR) bad.Add($"{at}: inside the Uplink's clear disc");
                if (m.X < EdgeIn || m.Z < EdgeIn || m.X > g.W - 1 - EdgeIn || m.Z > g.D - 1 - EdgeIn) bad.Add($"{at}: within {EdgeIn} m of an edge");
                int n = w.NodeNear(m.X, Floor(m), m.Z);
                if ((n < 0 || fromT[n] == int.MaxValue) && !HasJet(m, out _, out _, out _)) bad.Add($"{at}: no walk or single jet from the terminal reaches it");
            }
            return bad;
        }

        // The reachable cell a single jet from which reaches a roof spot (feet y), or -1 (RelaySites' Roof rule: within JetReach, rise RiseLo up to
        // the jet peak less GenMargin, a clear column and line).
        static int JetCell(VoxelGrid g, Walk w, int[] fromT, int x, int y, int z)
        {
            float maxRise = JetPeak() - GenMargin; int best = -1; float bd = float.MaxValue;
            foreach (int j in w.Around(x, z, JetReach))
            {
                if (fromT[j] == int.MaxValue) continue;
                int rise = y - w.Y[j];
                if (rise < RiseLo || rise > maxRise) continue;
                float d = Dist(w.X[j], w.Z[j], x, z);
                if (d >= bd || !JetClear(g, w.X[j], w.Y[j], w.Z[j], x, y, z)) continue;
                bd = d; best = j;
            }
            return best;
        }

        // ================= the walk graph: the runtime nav's rules (Sim/Nav.cs: 2 m columns, a node needs NavClear 11 of air and a 5 x 5 foot,
        // a step goes up 2 or down 6, no corner cutting) on the columns east of x0. Gen cannot see the sim; RelaySitesNav tests check it agrees.

        /// <summary>A walk graph over the grid's columns from x0 east, with the runtime nav's stand and step rules.</summary>
        public sealed class Walk
        {
            public const int S = 2, Clear = RaidGen.Clear, Foot = RaidGen.Foot, MaxUp = 2, MaxDrop = RaidGen.MaxDrop;
            public readonly int NW, ND, C0;
            readonly VoxelGrid g;
            public readonly List<int>[] Cols;
            public readonly List<int> X = new List<int>(), Y = new List<int>(), Z = new List<int>();
            public int Count => X.Count;
            int[] nb;

            public Walk(VoxelGrid grid, int x0)
            {
                g = grid; NW = g.W / S; ND = g.D / S; C0 = Math.Max(0, x0 / S);
                Cols = new List<int>[NW * ND];
                for (int cz = 0; cz < ND; cz++)
                    for (int cx = 0; cx < NW; cx++)
                    {
                        var col = Cols[cz * NW + cx] = new List<int>(2);
                        if (cx < C0) continue;
                        int x = cx * S + 1, z = cz * S + 1;
                        for (int y = 1; y < g.H - 1; y++)
                        {
                            if (g.Get(x, y - 1, z) == 0 || g.Get(x, y, z) != 0 || !Stand(x, y, z)) continue;
                            col.Add(X.Count); X.Add(x); Y.Add(y); Z.Add(z);
                        }
                    }
                nb = new int[Count * 8];
                for (int n = 0; n < Count; n++) for (int k = 0; k < 4; k++) nb[n * 8 + k] = Find(n, k);
                for (int n = 0; n < Count; n++)
                    for (int k = 4; k < 8; k++)
                    {
                        int m = Find(n, k);
                        if (m >= 0 && (nb[n * 8 + (DX[k] > 0 ? 0 : 1)] < 0 || nb[n * 8 + (DZ[k] > 0 ? 2 : 3)] < 0)) m = -1;
                        nb[n * 8 + k] = m;
                    }
            }

            bool Stand(int x, int y, int z)
            {
                if (y < 1 || g.Get(x, y - 1, z) == 0) return false;
                for (int k = 0; k < Clear; k++) if (g.Get(x, y + k, z) != 0) return false;
                for (int dz = -Foot; dz <= Foot; dz++)
                    for (int dx = -Foot; dx <= Foot; dx++)
                    {
                        int cx = x + dx, cz = z + dz;
                        if (cx < 0 || cz < 0 || cx >= g.W || cz >= g.D) return false;
                        for (int k = 1; k < Clear; k++) if (g.Get(cx, y + k, cz) != 0) return false;
                    }
                return true;
            }

            static readonly int[] DX = { 1, -1, 0, 0, 1, 1, -1, -1 }, DZ = { 0, 0, 1, -1, 1, -1, 1, -1 }, Cost = { 10, 10, 10, 10, 14, 14, 14, 14 };

            int Find(int n, int dir)
            {
                int cx = X[n] / S + DX[dir], cz = Z[n] / S + DZ[dir];
                if (cx < C0 || cz < 0 || cx >= NW || cz >= ND) return -1;
                int best = -1, bd = int.MaxValue, y = Y[n];
                foreach (int m in Cols[cz * NW + cx])
                {
                    int dy = Y[m] - y;
                    if (dy > MaxUp || dy < -MaxDrop) continue;
                    if (Math.Abs(dy) < bd) { bd = Math.Abs(dy); best = m; }
                }
                return best;
            }

            /// <summary>The node in the point's column (or a neighbour's) closest in height, at or below y + 2 first.</summary>
            public int NodeNear(float x, float y, float z)
            {
                int best = -1; float bd = float.MaxValue;
                int cx = (int)Math.Floor(x / S), cz = (int)Math.Floor(z / S);
                for (int r = 0; r <= 2 && best < 0; r++)
                    for (int dz = -r; dz <= r; dz++)
                        for (int dx = -r; dx <= r; dx++)
                        {
                            if (Math.Max(Math.Abs(dx), Math.Abs(dz)) != r) continue;
                            int ax = cx + dx, az = cz + dz;
                            if (ax < 0 || az < 0 || ax >= NW || az >= ND) continue;
                            foreach (int n in Cols[az * NW + ax])
                            {
                                float dy = y - Y[n], d = Math.Abs(dy) + (dy < -2 ? 20 : 0) + r * 2;
                                if (d < bd) { bd = d; best = n; }
                            }
                        }
                return best;
            }

            /// <summary>A reached node stands within 2 cells and 2 m of height of (x, y, z).</summary>
            public bool ReachedNear(int[] field, int x, int y, int z)
            {
                int cx = x / S, cz = z / S;
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int ax = cx + dx, az = cz + dz;
                        if (ax < 0 || az < 0 || ax >= NW || az >= ND) continue;
                        foreach (int n in Cols[az * NW + ax]) if (field[n] != int.MaxValue && Math.Abs(Y[n] - y) <= 2) return true;
                    }
                return false;
            }

            /// <summary>Nodes whose column centre is within r metres (plan) of (x, z), in column order.</summary>
            public IEnumerable<int> Around(int x, int z, int r)
            {
                int c0 = Math.Max(C0, (x - r) / S), c1 = Math.Min(NW - 1, (x + r) / S), r0 = Math.Max(0, (z - r) / S), r1 = Math.Min(ND - 1, (z + r) / S);
                for (int cz = r0; cz <= r1; cz++)
                    for (int cx = c0; cx <= c1; cx++)
                    {
                        int px = cx * S + 1, pz = cz * S + 1;
                        if ((px - x) * (px - x) + (pz - z) * (pz - z) > r * r) continue;
                        foreach (int n in Cols[cz * NW + cx]) yield return n;
                    }
            }

            /// <summary>Walk costs from one node outward (10 a straight 2 m step, 14 a diagonal): int.MaxValue where the feet never get.</summary>
            public int[] Dijkstra(int from)
            {
                var dist = new int[Count];
                for (int i = 0; i < dist.Length; i++) dist[i] = int.MaxValue;
                if (from < 0) return dist;
                var buckets = new List<int>[15]; for (int i = 0; i < 15; i++) buckets[i] = new List<int>();
                dist[from] = 0; buckets[0].Add(from); int pending = 1;
                for (int d = 0; pending > 0; d++)
                {
                    var b = buckets[d % 15];
                    for (int i = 0; i < b.Count; i++)
                    {
                        int n = b[i]; pending--;
                        if (dist[n] != d) continue;
                        for (int k = 0; k < 8; k++)
                        {
                            int m = nb[n * 8 + k];
                            if (m < 0) continue;
                            int nd = d + Cost[k];
                            if (nd < dist[m]) { dist[m] = nd; buckets[nd % 15].Add(m); pending++; }
                        }
                    }
                    b.Clear();
                }
                return dist;
            }
        }
    }
}
