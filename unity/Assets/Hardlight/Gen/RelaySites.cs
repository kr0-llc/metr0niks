using System;
using System.Collections.Generic;

namespace Hardlight.Gen
{
    /// <summary>GDD-D167: a relay's kind. Street is a spot a mech walks to (GDD-D180 places them) and what a relay becomes when the fail-safe re-seats it on a fallback cell (the sim's Relay.HomeKind tells the two apart).</summary>
    public enum RelayKind : byte { Pocket, Under, Roof, Street }

    // GDD-D167 (accepted 2026-11-21) and GDD-D180 (accepted 2026-11-23): the Undercity's Uplink relays, placed after VaultSites on their own stream
    // (seed ^ 0x2E1A): the layout stream, the grid bytes and every RaidGen and VaultSites pin stay as they were. No voxel is written: a relay is a
    // Relay mark on a cell, the views draw the mast. The district is the same at every alert, so the marks carry the alert tiers they belong to
    // (Holds[0]): tier 1 (alert 1) and tier 2 (alert 2) place 2 relays, both required; tier 4 (alert 3 on) places 3, any 2 required.
    //
    // Where (D180): any cell a mech reaches on foot (a perch: by one jet from such a cell), in any band; 90 m or more from the terminal (so never in
    // the Uplink's 63 m clear disc), 25 m or more off the Route, 8 m inside the district's edges, 60 m or more from the insertion, 70 m or more from
    // the podium vault's door and 12 m or more from any vault door. Tiers 1 and 2: one relay in the insertion's (west) quarter seen from the terminal,
    // the other 120 degrees or more round the terminal from it and 160 m or more from it. Tier 4: every two 90 degrees or more round the terminal
    // and 120 m or more apart. Kinds: Pocket (a reachable cell in a spawn pocket), Under (a reachable cell with a deck or canopy over it), Roof (a
    // perch the feet cannot walk to but a single jet reaches from a reachable cell beside it; never at tier 1) at most one of each; Street (any
    // other reachable cell with a wall within 8 m) may repeat. Loop cap, the far bound: the walk from the podium's top (where the climb reaches
    // wave 4's band) through the needed relays to the terminal is at most the direct walk + 350 m (tier 4: the best pair). Reachability uses the
    // runtime nav's rules (2 m columns, NavClear 11, NavFoot 2, up 2 and down 6 a step), walked forward from the terminal.
    //
    // Shortfall (EX-12): a tier that cannot place its relays relaxes, in order: the loop cap to + 450 m, spacing (160 m and 120 degrees to 130 m and
    // 90 degrees; tier 4: 120 m and 90 degrees to 100 m and 70), off-route 25 to 15 m, the terminal minimum 90 to 75 m, and last the insertion-side
    // rule; never the Roof ban at tier 1, the clear disc, the insertion distance or reachability. Each relay records the level it took (Holds[2]).
    // A tier with fewer relays than asked places what it found; the lock asks for min(placed, 2).
    //
    // Each relay carries a chain of 3 fallback street cells (within 30, 45 and 60 m), each reachable on foot from the terminal, open to the sky,
    // 75 m or more from the terminal (outside the wave-5 drop ring), 12 m or more from any vault door and 15 m or more off the Route (AH-9).
    // Everything is stored in metres (AH-2): the sim looks cells up on every check.
    //
    // Holds: [0] tier mask, [1] kind, [2] relax level, [3..5] the jet cell's x, feet y, z (Roof; else -1), then 3 fallbacks as x, feet y, z
    // (-1 when missing). A relay's own feet y is Mark.Y + 1 (a mark's Y is metres above the street top, as a vault's).
    public static class RelaySites
    {
        public const int Stream = 0x2E1A;
        public const int Tier1 = 1, Tier2 = 2, Tier3 = 4;
        public const int NearT = 90, NearTRelaxed = 75;     // metres from the terminal (plan); the clear disc (RaidGen.ClearR, 63 m) is never entered
        public const int OffLo = 25, OffRelaxed = 15;       // metres off the Route
        public const int InsertApart = 60;                  // metres from the insertion (its guards never take their posts at the drop): never relaxed
        public const int EdgeIn = 8;                        // metres inside the district's edges
        public const int Apart = 160, ApartRelaxed = 130;   // alerts 1 and 2: metres between the two relays ...
        public const int Angle = 120, AngleRelaxed = 90;    // ... and degrees round the terminal
        public const int Apart3 = 120, Apart3Relaxed = 100; // alert 3: every pair (Apart3 = 2 x RelayTune.PostR: splicing one never posts another's guards)
        public const int Angle3 = 90, Angle3Relaxed = 70;
        public const int PodVaultApart = 70, VaultApart = 12;
        public const int LoopCap = 350, LoopCapRelaxed = 450;
        public const int FallbackFromT = 75;                // = HlTune.AroundLo (the wave-5 drop ring): no fallback inside it
        public const int FallbackOffRoute = 15;
        public static readonly int[] FallbackR = { 30, 45, 60 };
        public const int Fallbacks = 3;
        public const float RelayMid = 3f;                    // the splice box above the relay's floor (what the chest line looks at)
        public const int RiseLo = 5;                         // a Roof perch is at least this far above its jet cell
        public const float GenMargin = 3f;                   // Gen keeps this far under the default jet peak (AH-3)
        public const int JetReach = 8;                       // metres in plan from the jet cell to the relay
        public const int UnderLo = 8, UnderHi = 24;          // a cover this far over the feet makes a cell Under
        public const int WallWithin = 8;                     // a Street relay has a wall this close (the mast stands against something)
        public const int Relaxes = 5;                        // relax levels after the strict one
        const int Tries = 120;                               // random draws a tier takes at each relax level

        /// <summary>The default jet's peak over the take-off floor (HlTune JetVy 20, JetTime 0.6, JetGravity 6, Gravity 30): about 15.4 m.</summary>
        public static float JetPeak(float vy = 20f, float t = 0.6f, float gj = 6f, float g = 30f)
        {
            float rise = vy * t - 0.5f * gj * t * t, v1 = vy - gj * t;
            return rise + (v1 > 0 ? v1 * v1 / (2f * g) : 0f);
        }

        /// <summary>The tier an alert places: 1 at alert 1, 2 at alert 2, 4 from alert 3.</summary>
        public static int TierOf(int alert) => alert <= 1 ? Tier1 : alert == 2 ? Tier2 : Tier3;
        /// <summary>Relays a tier places when nothing runs short.</summary>
        public static int CountOf(int tier) => tier == Tier3 ? 3 : 2;

        public static bool InTier(Mark m, int alert) => m.Kind == MarkKind.Relay && m.Holds != null && m.Holds.Length > 0 && (m.Holds[0] & TierOf(alert)) != 0;
        public static RelayKind KindOf(Mark m) => (RelayKind)m.Holds[1];
        public static int RelaxOf(Mark m) => m.Holds[2];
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

        /// <summary>The relays a level places at an alert (in mark order).</summary>
        public static List<Mark> At(RaidLevel lv, int alert)
        {
            var l = new List<Mark>();
            foreach (var m in lv.Marks) if (InTier(m, alert)) l.Add(m);
            return l;
        }

        /// <summary>The quarter a point stands in, seen from the terminal: 0 west (the insertion's), 1 +z, 2 east, 3 -z.</summary>
        public static int Quarter(RaidLevel lv, float x, float z)
        {
            float dx = x - lv.Extract[0], dz = z - lv.Extract[2];
            if (-dx >= Math.Abs(dz)) return 0;
            if (dx >= Math.Abs(dz)) return 2;
            return dz > 0 ? 1 : 3;
        }

        /// <summary>The cosine of the angle between two points as seen from the terminal (1 at 0 degrees, -1 at 180); sqrt only, no trig (TDD-D36).</summary>
        public static float CosAround(RaidLevel lv, float ax, float az, float bx, float bz)
        {
            float tx = lv.Extract[0], tz = lv.Extract[2];
            float ux = ax - tx, uz = az - tz, vx = bx - tx, vz = bz - tz;
            float l = (float)Math.Sqrt((ux * ux + uz * uz) * (vx * vx + vz * vz));
            return l < 1e-3f ? 1f : (ux * vx + uz * vz) / l;
        }

        // The cosines of the angle limits the rules use (120, 90 and 70 degrees), as constants so Gen needs no trig.
        static float CosOf(int deg) => deg >= 120 ? -0.5f : deg >= 90 ? 0f : 0.34202014f;

        // ================= placement

        sealed class Cand { public int Node, X, Y, Z, Q; public RelayKind Kind; public float DT, Off; public int Jet = -1, JetRise; public long Share; }

        /// <summary>Places the relays of every tier on an Undercity level (RaidGen.Generate's last step, after VaultSites).</summary>
        public static void Place(RaidLevel lv)
        {
            if (lv.Profile != ProfileId.Undercity || lv.Route == null || lv.Grid == null || lv.VoxPerM != 1 || lv.Extract == null) return;
            var w = new Walk(lv.Grid, 0);   // D180: the whole district (a relay may stand anywhere a mech walks)
            int tNode = w.NodeNear(lv.Extract[0], lv.Extract[1] + 1, lv.Extract[2]);
            if (tNode < 0) return;
            var fromT = w.Dijkstra(tNode);
            var pod = lv.Route[Math.Min(7, lv.Route.Length - 1)];   // the podium's top (podX + 2, PodY, pc): where the climb reaches wave 4's band
            int sNode = w.NodeNear(pod[0], pod[1] + 1, pod[2]);
            var fromS = sNode >= 0 ? w.Dijkstra(sNode) : null;

            var doors = new List<int[]>(); int[] podDoor = null;
            foreach (var m in lv.Marks)
                if (m.Kind == MarkKind.Vault) { doors.Add(new[] { m.X, m.Z }); if (m.Y >= RaidGen.PodY) podDoor = new[] { m.X, m.Z }; }

            var all = Candidates(lv, w, fromT, fromS, sNode, tNode, doors, podDoor);
            var placed = new List<Mark>();
            foreach (int tier in new[] { Tier1, Tier2, Tier3 })
            {
                var R = new Rng(unchecked((lv.Seed ^ Stream) * 31 + tier));
                var pick = Choose(lv, w, all, fromS, fromT, tNode, sNode, tier, ref R, out int relax);
                foreach (var c in pick)
                {
                    int at = placed.FindIndex(o => o.X == c.X && o.Z == c.Z && o.Y == c.Y - 1);
                    if (at >= 0) { placed[at].Holds[0] |= tier; placed[at].Holds[2] = Math.Max(placed[at].Holds[2], relax); continue; }   // a cell two tiers share keeps the looser relax
                    var holds = new int[6 + 3 * Fallbacks];
                    holds[0] = tier; holds[1] = (int)c.Kind; holds[2] = relax;
                    holds[3] = holds[4] = holds[5] = -1;
                    if (c.Jet >= 0) { holds[3] = w.X[c.Jet]; holds[4] = w.Y[c.Jet]; holds[5] = w.Z[c.Jet]; }
                    for (int k = 6; k < holds.Length; k++) holds[k] = -1;
                    var fb = Chain(lv, w, fromT, doors, c, ref R);
                    for (int k = 0; k < fb.Count; k++) { holds[6 + 3 * k] = w.X[fb[k]]; holds[7 + 3 * k] = w.Y[fb[k]]; holds[8 + 3 * k] = w.Z[fb[k]]; }
                    placed.Add(new Mark(MarkKind.Relay, c.X, c.Y - 1, c.Z, holds));
                }
            }
            lv.Marks.AddRange(placed);
        }

        static float Dist(float ax, float az, float bx, float bz) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));

        static bool Covered(VoxelGrid g, int x, int y, int z)
        {
            for (int k = UnderLo; k <= UnderHi; k++) if (g.Get(x, y + k, z) != 0) return true;
            return false;
        }

        static bool OpenSky(VoxelGrid g, int x, int y, int z)
        {
            for (int k = RaidGen.Clear; k < g.H - y; k++) if (g.Get(x, y + k, z) != 0) return false;
            return true;
        }

        // A wall within WallWithin metres along one of the four axes, at chest-to-roof height (the mast stands against something).
        static bool WallNear(VoxelGrid g, int x, int y, int z)
        {
            for (int d = 2; d <= WallWithin; d += 2)
                for (int h = 3; h <= 6; h += 3)
                    if (g.Get(x + d, y + h, z) != 0 || g.Get(x - d, y + h, z) != 0 || g.Get(x, y + h, z + d) != 0 || g.Get(x, y + h, z - d) != 0) return true;
            return false;
        }

        static bool VaultOk(int x, int z, List<int[]> doors, int[] podDoor, int apart)
        {
            foreach (var d in doors) if ((d[0] - x) * (d[0] - x) + (d[1] - z) * (d[1] - z) < VaultApart * VaultApart) return false;
            if (podDoor != null && (podDoor[0] - x) * (podDoor[0] - x) + (podDoor[1] - z) * (podDoor[1] - z) < apart * apart) return false;
            return true;
        }

        // The loop share of one spot: the walk from the podium's top to it and on to the terminal, less the direct walk (metres). A pair's loop is never
        // below the share of either spot, so a spot over the loosest cap is out. long.MaxValue when the podium's walk does not reach it.
        static long ShareOf(int[] fromS, int[] fromT, int sNode, int tNode, int node, int rise)
        {
            if (fromS == null) return 0;
            long direct = fromS[tNode];
            if (direct == int.MaxValue) return 0;
            if (fromS[node] == int.MaxValue || fromT[node] == int.MaxValue) return long.MaxValue;
            return ((long)fromS[node] + fromT[node] + 10L * rise - direct) * Walk.S / 10;
        }

        // Every spot a mech reaches, on a lattice, that any relax level admits (90 m or 75 m from the terminal, 15 m off the Route, inside the edges, 60 m
        // from the insertion, clear of vault doors, a loop share under the loosest cap); Choose filters them by relax level. Pocket and Under cells are
        // every 4 m, Street cells every 8 m, Roof perches every 2 m.
        static List<Cand> Candidates(RaidLevel lv, Walk w, int[] fromT, int[] fromS, int sNode, int tNode, List<int[]> doors, int[] podDoor)
        {
            var g = lv.Grid; var list = new List<Cand>();
            int tx = lv.Extract[0], tz = lv.Extract[2];
            int ix = lv.Route[0][0], iz = lv.Route[0][2];
            int cap = LoopCapRelaxed;
            for (int n = 0; n < w.Count; n++)
            {
                if (fromT[n] == int.MaxValue) continue;
                int x = w.X[n], y = w.Y[n], z = w.Z[n];
                int cx = x / Walk.S, cz = z / Walk.S;
                if ((cx & 1) != 0 || (cz & 1) != 0) continue;
                if (x < EdgeIn || z < EdgeIn || x > g.W - 1 - EdgeIn || z > g.D - 1 - EdgeIn) continue;
                float dT = Dist(x, z, tx, tz);
                if (dT < NearTRelaxed || Dist(x, z, ix, iz) < InsertApart) continue;
                float off = VaultSites.OffRoute(lv, x + 0.5f, z + 0.5f);
                if (off < OffRelaxed) continue;
                if (!VaultOk(x, z, doors, podDoor, PodVaultApart)) continue;
                RelayKind k;
                if (lv.PocketAt(x + 0.5f, z + 0.5f) >= 0) k = RelayKind.Pocket;
                else if (Covered(g, x, y, z)) k = RelayKind.Under;
                else if (((cx >> 1) & 1) == 0 && ((cz >> 1) & 1) == 0 && WallNear(g, x, y, z)) k = RelayKind.Street;
                else continue;
                long share = ShareOf(fromS, fromT, sNode, tNode, n, 0);
                if (share > cap) continue;
                list.Add(new Cand { Node = n, X = x, Y = y, Z = z, Kind = k, DT = dT, Off = off, Q = Quarter(lv, x, z), Share = share });
            }
            // Roof perches: a lattice cell with a 3 x 3 floor and 8 m of air over it that no reachable node stands on, a single jet up from a
            // reachable node within JetReach (rise RiseLo to the peak less GenMargin), a clear column over the jet cell and a clear line across.
            float maxRise = JetPeak() - GenMargin;
            for (int cz = 1; cz < w.ND - 1; cz++)
                for (int cx = 1; cx < w.NW - 1; cx++)
                {
                    int x = cx * Walk.S + 1, z = cz * Walk.S + 1;
                    if (x < EdgeIn || z < EdgeIn || x > g.W - 1 - EdgeIn || z > g.D - 1 - EdgeIn) continue;
                    float dT = Dist(x, z, tx, tz);
                    if (dT < NearTRelaxed || Dist(x, z, ix, iz) < InsertApart) continue;
                    for (int y = 2; y < g.H - 10; y++)
                    {
                        if (g.Get(x, y - 1, z) == 0 || g.Get(x, y, z) != 0) continue;
                        if (!Perch(g, x, y, z)) continue;
                        if (w.ReachedNear(fromT, x, y, z)) continue;   // the feet walk there: not a roof
                        float off = VaultSites.OffRoute(lv, x + 0.5f, z + 0.5f);
                        if (off < OffRelaxed || !VaultOk(x, z, doors, podDoor, PodVaultApart)) continue;
                        int best = -1, bestRise = 0; float bd = float.MaxValue;
                        foreach (int j in w.Around(x, z, JetReach))
                        {
                            if (fromT[j] == int.MaxValue) continue;
                            int rise = y - w.Y[j];
                            if (rise < RiseLo || rise > maxRise) continue;
                            float d = Dist(w.X[j], w.Z[j], x, z);
                            if (d >= bd || !JetClear(g, w.X[j], w.Y[j], w.Z[j], x, y, z)) continue;
                            bd = d; best = j; bestRise = rise;
                        }
                        if (best < 0) continue;
                        long share = ShareOf(fromS, fromT, sNode, tNode, best, bestRise);
                        if (share > cap) continue;
                        list.Add(new Cand { Node = best, X = x, Y = y, Z = z, Kind = RelayKind.Roof, DT = dT, Off = off, Q = Quarter(lv, x, z), Jet = best, JetRise = bestRise, Share = share });
                    }
                }
            return list;
        }

                // A mech stands here: the floor under a 3 x 3 cell patch and 8 m of air over it.
        static bool Perch(VoxelGrid g, int x, int y, int z)
        {
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (g.Get(x + dx, y - 1, z + dz) == 0) return false;
                    for (int k = 0; k < 8; k++) if (g.Get(x + dx, y + k, z + dz) != 0) return false;
                }
            return true;
        }

        /// <summary>A jet from the cell (jx, jy, jz) reaches the perch (x, y, z): the column over the jet cell is clear to the perch's floor + 8 m, and a
        /// line at the perch's chest height runs clear from over the jet cell to the relay's splice box.</summary>
        public static bool JetClear(VoxelGrid g, int jx, int jy, int jz, int x, int y, int z)
        {
            for (int k = jy; k <= y + 8; k++) if (g.Get(jx, k, jz) != 0) return false;
            return VaultSites.Line(g, jx + 0.5f, y + 4f, jz + 0.5f, x + 0.5f, y + RelayMid, z + 0.5f);
        }

        // One draw: a kind chosen uniformly among those the list holds, then a cell of that kind (so the few Pocket, Under and Roof spots are not
        // drowned by the many street cells).
        static Cand Draw(List<Cand> list, ref Rng R)
        {
            int mask = 0;
            foreach (var c in list) mask |= 1 << (int)c.Kind;
            int n = 0; for (int k = 0; k < 4; k++) if ((mask >> k & 1) != 0) n++;
            int pickK = R.Range(0, n), kind = 0;
            for (int k = 0; k < 4; k++) if ((mask >> k & 1) != 0) { if (pickK-- == 0) { kind = k; break; } }
            int count = 0; foreach (var c in list) if ((int)c.Kind == kind) count++;
            int at = R.Range(0, count);
            foreach (var c in list) if ((int)c.Kind == kind && at-- == 0) return c;
            return list[0];
        }

        static bool PairOk(RaidLevel lv, Cand a, Cand b, float apart, float angle)
        {
            if (a.Kind == b.Kind && a.Kind != RelayKind.Street) return false;   // at most one Pocket, one Under and one Roof
            if (Dist(a.X, a.Z, b.X, b.Z) < apart) return false;
            return CosAround(lv, a.X, a.Z, b.X, b.Z) <= CosOf((int)angle);
        }

        // The walk from the podium's top through a and b (either order) to the terminal, less the direct walk (metres; long.MaxValue when a leg breaks).
        static long Loop(Walk w, int[] fromS, int[] fromT, int sNode, int tNode, Cand a, Cand b, Dictionary<int, int[]> fields)
        {
            if (fromS == null) return 0;
            long direct = fromS[tNode];
            if (direct == int.MaxValue) return 0;
            long best = long.MaxValue;
            foreach (var pair in new[] { new[] { a, b }, new[] { b, a } })
            {
                var p = pair[0]; var q = pair[1];
                long s = fromS[p.Node]; if (s == int.MaxValue) continue;
                if (!fields.TryGetValue(p.Node, out var fp)) { fp = w.Dijkstra(p.Node); fields[p.Node] = fp; }
                long pq = fp[q.Node]; if (pq == int.MaxValue) continue;
                long qt = fromT[q.Node]; if (qt == int.MaxValue) continue;   // the terminal's field read backwards: the street is near symmetric
                long total = s + pq + qt + 10L * (p.JetRise + q.JetRise);
                best = Math.Min(best, total);
            }
            if (best == long.MaxValue) return long.MaxValue;
            return (best - direct) * Walk.S / 10;   // field units (10 a 2 m step) to metres
        }

        static List<Cand> Choose(RaidLevel lv, Walk w, List<Cand> all, int[] fromS, int[] fromT, int tNode, int sNode, int tier, ref Rng R, out int relaxUsed)
        {
            int want = CountOf(tier); bool three = tier == Tier3;
            var fields = new Dictionary<int, int[]>();
            var bestPartial = new List<Cand>(); relaxUsed = Relaxes;
            for (int relax = 0; relax <= Relaxes; relax++)
            {
                int cap = relax >= 1 ? LoopCapRelaxed : LoopCap;
                float apart = three ? (relax >= 2 ? Apart3Relaxed : Apart3) : (relax >= 2 ? ApartRelaxed : Apart);
                float angle = three ? (relax >= 2 ? Angle3Relaxed : Angle3) : (relax >= 2 ? AngleRelaxed : Angle);
                float nearT = relax >= 4 ? NearTRelaxed : NearT, offLo = relax >= 3 ? OffRelaxed : OffLo;
                bool west = !three && relax < 5;
                var pool = all.FindAll(c => c.DT >= nearT && c.Off >= offLo && c.Share <= cap && !(c.Kind == RelayKind.Roof && tier == Tier1));   // GF-5: no Roof at tier 1, never relaxed
                if (pool.Count == 0) continue;
                var firsts = west ? pool.FindAll(c => c.Q == 0) : pool;
                if (firsts.Count == 0) continue;
                for (int tries = 0; tries < Tries; tries++)
                {
                    var have = new List<Cand> { Draw(firsts, ref R) };
                    bool ok = true;
                    while (have.Count < want && ok)
                    {
                        var next = pool.FindAll(c => { foreach (var o in have) if (!PairOk(lv, o, c, apart, angle)) return false; return true; });
                        if (next.Count == 0) { ok = false; break; }
                        have.Add(Draw(next, ref R));
                    }
                    if (have.Count > bestPartial.Count) bestPartial = new List<Cand>(have);
                    if (!ok) continue;
                    // the loop cap: the pair (tier 4: the best pair of the three)
                    long loop = long.MaxValue;
                    for (int i = 0; i < have.Count; i++)
                        for (int j = i + 1; j < have.Count; j++)
                            loop = Math.Min(loop, Loop(w, fromS, fromT, sNode, tNode, have[i], have[j], fields));
                    if (loop > cap) continue;
                    relaxUsed = relax;
                    return have;
                }
            }
            return bestPartial;   // a short tier: the lock asks for what stands
        }

        // ================= authored relays (Undercity pass C: an authored map's `relays`; design/plans/2026-11-23-authored-maps.md)

        /// <summary>GDD-D197 (kr0 2026-11-23: "the map has n number of relays placed around the map. They all have to be activated"): places the relays
        /// an authored map names, x, y (metres above the street, as Mark.Y), z each. No tiers, spacing, loop cap or fallback chain: every relay
        /// stands at every alert (Holds[0] has every tier bit) and the lock asks for all of them (RaidLevel.RelaysAuthored). Kind from the cell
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
            lv.RelaysAuthored = true;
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

        /// <summary>What GDD-D180 says of a generated level's relays (RelaySites.Place, the fallback for maps without an authored list): one line per broken clause, empty when every relay and tier keeps
        /// the strict rules. Loop: the strict cap (350 m) is reported, and the relaxed cap (450 m, EX-12) is named when the loop is under it.</summary>
        public static List<string> Violations(RaidLevel lv)
        {
            var bad = new List<string>();
            var g = lv.Grid; int tx = lv.Extract[0], tz = lv.Extract[2], ix = lv.Route[0][0], iz = lv.Route[0][2];
            var doors = new List<int[]>(); int[] podDoor = null;
            foreach (var m in lv.Marks) if (m.Kind == MarkKind.Vault) { doors.Add(new[] { m.X, m.Z }); if (m.Y >= RaidGen.PodY) podDoor = new[] { m.X, m.Z }; }
            var w = new Walk(g, 0);
            int tNode = w.NodeNear(tx, lv.Extract[1] + 1, tz);
            var fromT = w.Dijkstra(tNode);
            foreach (var m in lv.Marks)
            {
                if (m.Kind != MarkKind.Relay) continue;
                string at = $"relay {m.X},{m.Y},{m.Z}";
                if (Dist(m.X, m.Z, tx, tz) < NearT) bad.Add($"{at}: under {NearT} m from the terminal");
                if (Dist(m.X, m.Z, ix, iz) < InsertApart) bad.Add($"{at}: under {InsertApart} m from the insertion");
                if (m.X < EdgeIn || m.Z < EdgeIn || m.X > g.W - 1 - EdgeIn || m.Z > g.D - 1 - EdgeIn) bad.Add($"{at}: within {EdgeIn} m of an edge");
                if (VaultSites.OffRoute(lv, m.X + 0.5f, m.Z + 0.5f) < OffLo) bad.Add($"{at}: under {OffLo} m off the Route");
                if (!VaultOk(m.X, m.Z, doors, podDoor, PodVaultApart)) bad.Add($"{at}: too near a vault door");
                int n = w.NodeNear(m.X, Floor(m), m.Z);
                if ((n < 0 || fromT[n] == int.MaxValue) && !HasJet(m, out _, out _, out _)) bad.Add($"{at}: not reached on foot (or by one jet) from the terminal");
            }
            foreach (int tier in new[] { Tier1, Tier2, Tier3 })
            {
                var l = new List<Mark>();
                foreach (var m in lv.Marks) if (m.Kind == MarkKind.Relay && m.Holds != null && (m.Holds[0] & tier) != 0) l.Add(m);
                if (l.Count < CountOf(tier)) bad.Add($"tier {tier}: {l.Count} relays, {CountOf(tier)} asked");
                if (tier != Tier3 && l.Count >= 2)
                {
                    if (Quarter(lv, l[0].X, l[0].Z) != 0 && Quarter(lv, l[1].X, l[1].Z) != 0) bad.Add($"tier {tier}: no relay in the insertion's quarter");
                    if (Dist(l[0].X, l[0].Z, l[1].X, l[1].Z) < Apart) bad.Add($"tier {tier}: the two are under {Apart} m apart");
                    if (CosAround(lv, l[0].X, l[0].Z, l[1].X, l[1].Z) > CosOf(Angle)) bad.Add($"tier {tier}: the two are under {Angle} degrees round the terminal");
                }
                if (tier == Tier3)
                    for (int i = 0; i < l.Count; i++) for (int j = i + 1; j < l.Count; j++)
                    {
                        if (Dist(l[i].X, l[i].Z, l[j].X, l[j].Z) < Apart3) bad.Add($"tier 4: {l[i].X},{l[i].Z} and {l[j].X},{l[j].Z} under {Apart3} m apart");
                        if (CosAround(lv, l[i].X, l[i].Z, l[j].X, l[j].Z) > CosOf(Angle3)) bad.Add($"tier 4: {l[i].X},{l[i].Z} and {l[j].X},{l[j].Z} under {Angle3} degrees round the terminal");
                    }
                if (l.Count >= 2)
                {
                    long loop = LoopMetres(lv, l);
                    if (loop > LoopCap) bad.Add($"tier {tier}: loop {loop} m over the {LoopCap} m cap{(loop <= LoopCapRelaxed ? $" (inside the relaxed {LoopCapRelaxed} m)" : "")}");
                }
            }
            return bad;
        }

        /// <summary>For authoring: a spot's loop share (the walk from the podium's top to it and on to the terminal, less the direct walk, metres), or -1.</summary>
        public sealed class Probe
        {
            readonly RaidLevel lv; readonly Walk w; readonly int[] fromT, fromS; readonly int sNode, tNode;
            public Probe(RaidLevel lv)
            {
                this.lv = lv; w = new Walk(lv.Grid, 0);
                tNode = w.NodeNear(lv.Extract[0], lv.Extract[1] + 1, lv.Extract[2]); fromT = w.Dijkstra(tNode);
                var pod = lv.Route[Math.Min(7, lv.Route.Length - 1)];
                sNode = w.NodeNear(pod[0], pod[1] + 1, pod[2]); fromS = w.Dijkstra(sNode);
            }
            public long Share(int x, int y, int z)
            {
                int n = w.NodeNear(x, y + 1, z);
                if (n < 0) return -1;
                long s = ShareOf(fromS, fromT, sNode, tNode, n, 0);
                return s == long.MaxValue ? -1 : s;
            }
            public float OffRoute(int x, int z) => VaultSites.OffRoute(lv, x + 0.5f, z + 0.5f);
        }

        /// <summary>For tests and tuning: the shortest walk from the podium's top through the best pair of these relays to the terminal, less the
        /// direct walk (metres; long.MaxValue when a leg breaks). A Roof relay counts its jet cell plus the rise.</summary>
        public static long LoopMetres(RaidLevel lv, IList<Mark> relays)
        {
            var w = new Walk(lv.Grid, 0);
            int tNode = w.NodeNear(lv.Extract[0], lv.Extract[1] + 1, lv.Extract[2]);
            var pod = lv.Route[Math.Min(7, lv.Route.Length - 1)];
            int sNode = w.NodeNear(pod[0], pod[1] + 1, pod[2]);
            var fromT = w.Dijkstra(tNode); var fromS = w.Dijkstra(sNode);
            var cs = new List<Cand>();
            foreach (var m in relays)
            {
                var c = new Cand { X = m.X, Y = Floor(m), Z = m.Z, Kind = KindOf(m) };
                if (HasJet(m, out int jx, out int jy, out int jz)) { c.Node = w.NodeNear(jx, jy, jz); c.Jet = c.Node; c.JetRise = c.Y - jy; }
                else c.Node = w.NodeNear(m.X, c.Y, m.Z);
                cs.Add(c);
            }
            var fields = new Dictionary<int, int[]>(); long best = long.MaxValue;
            if (cs.Count == 1) return ShareOf(fromS, fromT, sNode, tNode, cs[0].Node, cs[0].JetRise);   // one relay (GDD-D197: the other is far)
            for (int i = 0; i < cs.Count; i++) for (int j = i + 1; j < cs.Count; j++) best = Math.Min(best, Loop(w, fromS, fromT, sNode, tNode, cs[i], cs[j], fields));
            return best;
        }

        // Three fallback street cells round a relay: ring k within FallbackR[k] (beyond the last ring), each reachable, open to the sky, outside the
        // wave-5 drop ring, clear of vault doors and the Route, 8 m or more from the relay and from one another.
        static List<int> Chain(RaidLevel lv, Walk w, int[] fromT, List<int[]> doors, Cand c, ref Rng R)
        {
            var got = new List<int>(); var g = lv.Grid;
            int tx = lv.Extract[0], tz = lv.Extract[2];
            float lo = 8f;
            for (int k = 0; k < Fallbacks; k++)
            {
                var ring = new List<int>(); var any = new List<int>();
                foreach (int n in w.Around(c.X, c.Z, FallbackR[k]))
                {
                    if (fromT[n] == int.MaxValue) continue;
                    int x = w.X[n], y = w.Y[n], z = w.Z[n];
                    float d = Dist(x, z, c.X, c.Z);
                    if (d < 8f || Dist(x, z, tx, tz) < FallbackFromT || !OpenSky(g, x, y, z)) continue;
                    if (!VaultOk(x, z, doors, null, 0) || VaultSites.OffRoute(lv, x + 0.5f, z + 0.5f) < FallbackOffRoute) continue;
                    bool far = true;
                    foreach (int o in got) if (Dist(x, z, w.X[o], w.Z[o]) < 8f) { far = false; break; }
                    if (!far) continue;
                    any.Add(n);
                    if (d > lo) ring.Add(n);
                }
                var pool = ring.Count > 0 ? ring : any;
                if (pool.Count == 0) continue;
                // relays build audit EX-5: Ground first (the street, which takes no damage), then a floor on no deck span or prop, then any
                for (int cls = 0; cls < 2; cls++)
                {
                    var best = pool.FindAll(n => FloorClass(lv, w.X[n], w.Y[n], w.Z[n]) == cls);
                    if (best.Count > 0) { pool = best; break; }
                }
                got.Add(pool[R.Range(0, pool.Count)]);
                lo = FallbackR[k];
            }
            return got;
        }

        /// <summary>What a feet cell stands on: 0 Ground (the street, grid y 0, never damaged), 1 a block (a building or the podium), 2 a deck (span, cap or
        /// pillar) or a breakable prop of the uplink area: the floors a collapse or a few shots can take away.</summary>
        public static int FloorClass(RaidLevel lv, int x, int feetY, int z)
        {
            int fy = feetY - 1;
            if (fy <= 0) return 0;
            foreach (var dk in lv.Decks)
            {
                int u = dk.AlongX ? x : z, a = dk.AlongX ? z : x;
                if (a >= dk.A0 && a < dk.A0 + dk.W && u >= dk.L0 && u < dk.L1 && fy >= 1 + dk.Top - 2 && fy <= dk.Top + 1) return 2;
            }
            foreach (var p in lv.Props)
                if (x >= p.X && x < p.X + p.W && z >= p.Z && z < p.Z + p.D && fy >= 1 + p.Y && fy < 1 + p.Y + p.H) return 2;
            return 1;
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
