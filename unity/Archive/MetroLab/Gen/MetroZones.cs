using System.Collections.Generic;
using Metr0niks.MetroLab.GenBase;

namespace Metr0niks.MetroLab
{
    // Zones (design/city-planning.md section 3; names as kr0 kept them, Glass Spine renamed Xenu Spire).
    public enum Zone : byte { None, Core, Xenu, Foundry, Stacks, Medical, Undercity, Infra, Slum }

    // The zone map: one zone per 128 m tile, laid after the networks and streets, before the lots, from its own Rng.
    public static class MetroZones
    {
        public const int Tile = 128, ZoneId = 920001, SlumNear = 600;
        public static int TilesX(MetroPlan p) => (p.SizeX + Tile - 1) / Tile;
        public static int TilesZ(MetroPlan p) => (p.SizeZ + Tile - 1) / Tile;

        // Chebyshev metres from the plaza centre (the city centre without a plaza).
        public static int Dist(MetroPlan p, int x, int z)
        {
            int cx = p.Settings.Plaza != 0 ? p.Plaza.CX : p.SizeX / 2, cz = p.Settings.Plaza != 0 ? p.Plaza.CZ : p.SizeZ / 2;
            return System.Math.Max(System.Math.Abs(x - cx), System.Math.Abs(z - cz));
        }

        public static void Build(MetroPlan p)
        {
            var st = p.Settings; if (st.Types == 0) return;
            int tx = TilesX(p), tz = TilesZ(p);
            var z = p.Zones = new byte[tx * tz];
            var rng = new Rng(unchecked(p.Seed * 1000003 + ZoneId));
            var av = p.Avenue; var net = p.Net;
            var runs = new List<Run>();
            foreach (var l in net.Lines) if (l.Kind == NetKind.Highway || l.Kind == NetKind.El || l.Kind == NetKind.Depot) runs.AddRange(l.Runs);
            for (int j = 0; j < tz; j++)
                for (int i = 0; i < tx; i++)
                {
                    int x = i * Tile + Tile / 2, y = j * Tile + Tile / 2, d = Dist(p, x, y);
                    Zone best;
                    bool onAvenue = st.Avenue != 0 && x >= av.X0 && x < av.X1 && y >= av.Z0 - Avenue.WallDepth && y < av.Z1 + Avenue.WallDepth;
                    bool nearHalf = System.Math.Abs((av.Dir > 0 ? av.X1 : av.X0) - x) < av.Length / 2;
                    if (onAvenue) best = nearHalf ? Zone.Core : Zone.Xenu;   // the avenue's far half is the Xenu Spire
                    else if (d < st.CoreR) best = Zone.Core;                    else if (Near(runs, x, y, 64) && !NearCluster(p, x, y)) best = Zone.Undercity;    // the band under every viaduct
                    else
                    {
                        bool edge = i == 0 || j == 0 || i == tx - 1 || j == tz - 1;
                        bool hw = NearKind(net, NetKind.Highway, x, y, 160), cross = NearCross(net, x, y, 128), stn = NearStation(net, x, y, 256);
                        int sx = st.WCorp * (d >= 300 && d <= 650 || NearCluster(p, x, y) ? 2 : 1) + (cross ? 60 : 0) + (NearCluster(p, x, y) ? 120 : 0) + rng.Range(0, 40);
                        int sf = st.WIndustry * (d > 500 ? 2 : 0) + (hw ? 40 : 0) + rng.Range(0, 40);
                        int ss = st.WStacks + (stn ? 50 : 0) + 20 + rng.Range(0, 40);
                        int si = st.WInfra / 2 + (edge ? 30 : 0) + rng.Range(0, 40);
                        int su = st.WUnder / 2 + (edge ? 30 : 0) + rng.Range(0, 40);
                        best = Zone.Xenu; int top = sx;
                        if (sf > top && !TouchesCoreTile(p, i, j)) { best = Zone.Foundry; top = sf; }   // industry never touches the core: never scored there
                        if (ss > top) { best = Zone.Stacks; top = ss; }
                        if (si > top) { best = Zone.Infra; top = si; }
                        if (su > top) best = Zone.Undercity;
                    }
                    z[j * tx + i] = (byte)best;
                }
            // sites stamp their zone
            foreach (var s in p.Sites)
                for (int j = s.Z0 / Tile; j <= (s.Z1 - 1) / Tile && j < tz; j++)
                    for (int i = s.X0 / Tile; i <= (s.X1 - 1) / Tile && i < tx; i++)
                    {
                        if (z[j * tx + i] == (byte)Zone.Core) continue;
                        z[j * tx + i] = (byte)(s.Kind == SiteKind.Factory ? Zone.Foundry : s.Kind == SiteKind.Base ? Zone.Stacks : Zone.Infra);
                    }
            Slums(p, ref rng);
        }

        // Is tile (i, j) core: the plaza's core radius, or the near half of the avenue band? (Before the map exists.)
        public static bool IsCoreTile(MetroPlan p, int i, int j)
        {
            var st = p.Settings; var av = p.Avenue;
            int x = i * Tile + Tile / 2, y = j * Tile + Tile / 2;
            bool onAvenue = st.Avenue != 0 && x >= av.X0 && x < av.X1 && y >= av.Z0 - Avenue.WallDepth && y < av.Z1 + Avenue.WallDepth;
            if (onAvenue) return System.Math.Abs((av.Dir > 0 ? av.X1 : av.X0) - x) < av.Length / 2;
            return Dist(p, x, y) < st.CoreR;
        }

        // Does tile (i, j) have a core tile among its 8 neighbours?
        static bool TouchesCoreTile(MetroPlan p, int i, int j)
        {
            int tx = TilesX(p), tz = TilesZ(p);
            for (int dj = -1; dj <= 1; dj++)
                for (int di = -1; di <= 1; di++)
                {
                    int a = i + di, b = j + dj;
                    if ((di == 0 && dj == 0) || a < 0 || b < 0 || a >= tx || b >= tz) continue;
                    if (IsCoreTile(p, a, b)) return true;
                }
            return false;
        }

        // One Xenu Spire cluster per 2 km of length, spread along the city between the avenue band and the
        // interchanges' band (clear of both corridors).
        static bool NearCluster(MetroPlan p, int x, int z)
        {
            if (p.SizeX < 2048) return false;
            int n = (p.SizeX + 2047) / 2048, cz = (p.Avenue.CentreZ + (p.Interchange.ZB + p.Interchange.ZT) / 2) / 2;
            for (int k = 0; k < n; k++)
            {
                int cx = (2 * k + 1) * p.SizeX / (2 * n);
                if (System.Math.Abs(cx - x) < 384 && System.Math.Abs(cz - z) < 384 && Dist(p, x, z) >= p.Settings.CoreR) return true;
            }
            return false;
        }

        static bool Near(List<Run> runs, int x, int z, int m)
        {
            foreach (var r in runs) if (x >= r.X0 - m && x < r.X1 + m && z >= r.Z0 - m && z < r.Z1 + m) return true;
            return false;
        }

        static bool NearKind(Networks net, NetKind k, int x, int z, int m)
        {
            foreach (var l in net.Lines) if (l.Kind == k && Near(l.Runs, x, z, m)) return true;
            return false;
        }

        static bool NearCross(Networks net, int x, int z, int m)
        {
            foreach (var l in net.Lines) if (l.Kind == NetKind.El && !l.AlongX && Near(l.Runs, x, z, m)) return true;
            foreach (var n in net.Nodes) if (n.Kind == NodeKind.Landing && System.Math.Abs(n.X - x) < m && System.Math.Abs(n.Z - z) < m) return true;
            return false;
        }

        static bool NearStation(Networks net, int x, int z, int m)
        {
            foreach (var n in net.Nodes)
                if ((n.Kind == NodeKind.Station || n.Kind == NodeKind.Terminal) && System.Math.Abs(n.X - x) < m && System.Math.Abs(n.Z - z) < m) return true;
            return false;
        }

        // Is tile k next to a tile of zone `what` (8 neighbours when diag, else 4)?
        public static bool Touches(byte[] z, int tx, int tz, int k, Zone what, bool diag)
        {
            int i = k % tx, j = k / tx;
            for (int dj = -1; dj <= 1; dj++)
                for (int di = -1; di <= 1; di++)
                {
                    if ((di == 0 && dj == 0) || (!diag && di != 0 && dj != 0)) continue;
                    int a = i + di, b = j + dj;
                    if (a < 0 || b < 0 || a >= tx || b >= tz) continue;
                    if (z[b * tx + a] == (byte)what) return true;
                }
            return false;
        }

        // Inner-city slum: patches of 2 to PatchMax tiles grown from a tile that touches the core or the Xenu Spire,
        // until SlumShare percent of the tiles within 600 m of the plaza are slum; at least one patch per 1.5 km2.
        static void Slums(MetroPlan p, ref Rng rng)
        {
            var st = p.Settings; var z = p.Zones; int tx = TilesX(p), tz = TilesZ(p);
            if (st.SlumShare == 0) return;
            int near = 0;
            for (int k = 0; k < z.Length; k++) if (Dist(p, (k % tx) * Tile + Tile / 2, (k / tx) * Tile + Tile / 2) < SlumNear) near++;
            int target = near * st.SlumShare / 100;
            int minPatches = MinPatches(p);
            int total = 0;
            bool innerDone = false; var bad = new HashSet<int>();   // seeds that could not grow a patch

            // Grows one patch of up to `size` tiles from tile s0 (4-neighbours, no contact with another patch); it must still
            // touch the core or a Xenu Spire tile, else it is undone.
            bool Grow(int s0, bool inner, int size)
            {
                var orig = new Dictionary<int, byte> { [s0] = z[s0] };
                var patch = new List<int> { s0 }; var q = new Queue<int>(); q.Enqueue(s0);
                z[s0] = (byte)Zone.Slum;
                while (q.Count > 0 && patch.Count < size)
                {
                    int k = q.Dequeue(), i = k % tx, j = k / tx;
                    foreach (var (di, dj) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    {
                        int a = i + di, b = j + dj;
                        if (a < 0 || b < 0 || a >= tx || b >= tz || patch.Count >= size) continue;
                        int n = b * tx + a;
                        if (!Eligible(p, n, inner) || TouchesOther(z, tx, tz, n, patch)) continue;
                        orig[n] = z[n]; z[n] = (byte)Zone.Slum; patch.Add(n); q.Enqueue(n);
                    }
                }
                if (patch.Count < 2) { z[s0] = orig[s0]; bad.Add(s0); return false; }
                if (!patch.Exists(k => Touches(z, tx, tz, k, Zone.Core, false) || Touches(z, tx, tz, k, Zone.Xenu, false)))
                {
                    foreach (int k in patch) z[k] = orig[k];
                    bad.Add(s0);
                    return false;
                }
                p.Patches.Add(patch); total += patch.Count;
                return true;
            }

            // The second base stands one tile off the core: seed a patch in the gap, so a security base faces the slums.
            int nb = 0;
            foreach (var s in p.Sites)
            {
                if (s.Kind != SiteKind.Base || nb++ != 1) continue;
                var gap = new List<int>();
                for (int j = (s.Z0 - 1) / Tile - 1; j <= (s.Z1 - 1) / Tile + 1; j++)
                    for (int i = s.X0 / Tile - 1; i <= (s.X1 - 1) / Tile + 1; i++)
                    {
                        if (i < 0 || j < 0 || i >= tx || j >= tz) continue;
                        int k = j * tx + i;
                        bool inside = i >= s.X0 / Tile && i <= (s.X1 - 1) / Tile && j >= s.Z0 / Tile && j <= (s.Z1 - 1) / Tile;
                        if (inside || !Touches(z, tx, tz, k, Zone.Core, false)) continue;
                        // beside the base (4-neighbour of a base tile)
                        bool beside = false;
                        for (int jj = s.Z0 / Tile; jj <= (s.Z1 - 1) / Tile && !beside; jj++)
                            for (int ii = s.X0 / Tile; ii <= (s.X1 - 1) / Tile; ii++)
                                if (System.Math.Abs(ii - i) + System.Math.Abs(jj - j) == 1) { beside = true; break; }
                        if (beside && Eligible(p, k, Dist(p, i * Tile + Tile / 2, j * Tile + Tile / 2) < SlumNear)) gap.Add(k);
                    }
                for (int tries = 0; tries < gap.Count && !p.Patches.Exists(pt => gap.Exists(g => pt.Contains(g))); tries++)
                {
                    int k = gap[tries];
                    Grow(k, Dist(p, (k % tx) * Tile + Tile / 2, (k / tx) * Tile + Tile / 2) < SlumNear, 2 + rng.Range(0, st.PatchMax - 1));
                }
            }
            for (int tries = 0; tries < 400 && ((total < target && !innerDone) || p.Patches.Count < minPatches); tries++)
            {
                // within 600 m until the share is met; then anywhere, for the per-area minimum of patches
                bool inner = total < target && !innerDone;
                var seeds = new List<int>();
                for (int k = 0; k < z.Length; k++)
                    if (!bad.Contains(k) && Eligible(p, k, inner) && !Touches(z, tx, tz, k, Zone.Slum, false)
                        && (Touches(z, tx, tz, k, Zone.Core, false) || Touches(z, tx, tz, k, Zone.Xenu, false))) seeds.Add(k);
                if (seeds.Count == 0)
                {
                    if (!inner) break;
                    innerDone = true; p.SlumShort = true;   // no room left within 600 m (sites, avenue, plaza): noted
                    continue;
                }
                int s0 = seeds[rng.Range(0, seeds.Count)];
                int size = total >= target ? 2 : System.Math.Max(2, System.Math.Min(2 + rng.Range(0, st.PatchMax - 1), target - total));
                Grow(s0, inner, size);
            }
            if (total < target) p.SlumShort = true;   // the core, sites and the avenue left too few tiles within 600 m
        }

        // One patch per 1.5 km2, and at least two per 2.4 km2 (the minimum counts).
        public static int MinPatches(MetroPlan p) =>
            System.Math.Max((int)(((long)p.SizeX * p.SizeZ + 1499999) / 1500000), 2 * MetroBuildings.Units(p));

        // Does tile n touch a slum tile of another patch?
        static bool TouchesOther(byte[] z, int tx, int tz, int n, List<int> patch)
        {
            int i = n % tx, j = n / tx;
            foreach (var (di, dj) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int a = i + di, b = j + dj;
                if (a < 0 || b < 0 || a >= tx || b >= tz) continue;
                int k = b * tx + a;
                if (z[k] == (byte)Zone.Slum && !patch.Contains(k)) return true;
            }
            return false;
        }

        // A tile may turn slum: within 600 m (when inner), not core, medical or slum already, clear of the plaza disc,
        // the avenue band and the sites. Slums take the backs of the Xenu Spire too.
        static bool Eligible(MetroPlan p, int k, bool inner)
        {
            int tx = TilesX(p), x0 = (k % tx) * Tile, z0 = (k / tx) * Tile;
            var zone = (Zone)p.Zones[k];
            if (zone == Zone.Core || zone == Zone.Medical || zone == Zone.Slum) return false;
            if (inner != (Dist(p, x0 + Tile / 2, z0 + Tile / 2) < SlumNear)) return false;
            var av = p.Avenue; var pz = p.Plaza;
            if (p.Settings.Avenue != 0 && x0 < av.X1 && av.X0 < x0 + Tile && z0 < av.Z1 + Avenue.WallDepth && av.Z0 - Avenue.WallDepth < z0 + Tile) return false;   // the avenue and its walls
            if (p.Settings.Plaza != 0)
            {
                long dx = System.Math.Max(0, System.Math.Max(x0 - pz.CX, pz.CX - (x0 + Tile))), dz = System.Math.Max(0, System.Math.Max(z0 - pz.CZ, pz.CZ - (z0 + Tile)));
                if (dx * dx + dz * dz < (long)(Plaza.FloorR + 8) * (Plaza.FloorR + 8)) return false;
            }
            foreach (var s in p.Sites) if (x0 < s.X1 && s.X0 < x0 + Tile && z0 < s.Z1 && s.Z0 < z0 + Tile) return false;
            foreach (var d in p.Districts) if (x0 < d.X1 && d.X0 < x0 + Tile && z0 < d.Z1 && d.Z0 < z0 + Tile) return false;
            foreach (var ic in p.Interchanges) if (x0 < ic.X1 && ic.X0 < x0 + Tile && z0 < ic.Z1 && ic.Z0 < z0 + Tile) return false;
            return true;
        }
    }
}
