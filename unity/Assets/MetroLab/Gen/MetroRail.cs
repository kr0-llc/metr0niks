using System.Collections.Generic;
using Metr0niks.CityLab;
using Metr0niks.RaidLab;

namespace Metr0niks.MetroLab
{
    // An underground metro line (seen only as kiosks and vents) and its stations, for the x-ray view.
    public sealed class MetroTube
    {
        public string Name; public int X0, Z0, X1, Z1;
        public readonly List<(int x, int z)> Stations = new List<(int, int)>();
    }

    // Rail (design/city-planning.md section 2): the El at 40 m (Line 1 on the avenue viaduct to the Plaza terminal,
    // Line 2 across it at the Junction station, the depot, Line 3 freight), stations with stairs to the street,
    // the metro at -24 and tram loops. Every system draws from its own Rng(seed * 1000003 + systemId).
    public static class MetroRail
    {
        public const int Top = 40, ElW = 12, StairLen = 80;

        // ---- before the districts: line paths, the depot, corridors, the forced El arterial ----

        public static void Plan(MetroPlan p)
        {
            var st = p.Settings; if (st.Rail == 0) return;
            var net = p.Net; var av = p.Avenue; int SX = p.SizeX, SZ = p.SizeZ;
            if (net.Ground < 0) net.Ground = net.Node(NodeKind.Ground, 0, 0, 0);
            var rng = new Rng(unchecked(p.Seed * 1000003 + MetroNetworks.RailId));
            // the viaduct's side, as the avenue detail will draw it (its own Rng's first draw)
            int side = new Rng(unchecked(p.Seed * 1000003 + MetroAreas.AvenueId)).Range(0, 2);
            av.ViaductZ0 = side == 0 ? av.Z0 + 4 : av.Z1 - 16; av.ViaductZ1 = av.ViaductZ0 + ElW;
            int vz0 = av.ViaductZ0, vz1 = av.ViaductZ1;
            int in0 = side == 0 ? vz0 : vz1 - 24, in1 = in0 + 24;   // a station widens the deck toward the avenue's middle

            // Line 1: from the far edge along the avenue to the Plaza terminal at its near end
            NetLine l1 = null; int termX = -100000;
            if (st.Avenue != 0)
            {
                l1 = net.Line("Line 1", NetKind.El, true, av.Dir > 0 ? 0 : SX);
                int t0, t1;
                if (av.Dir > 0) { MetroNetworks.Flat(l1, 0, vz0, av.X1 - 8, vz1, Top, true); t0 = av.X1 - 104; t1 = av.X1 - 8; }
                else { MetroNetworks.Flat(l1, av.X0 + 8, vz0, SX, vz1, Top, true); t0 = av.X0 + 8; t1 = av.X0 + 104; }
                MetroNetworks.Flat(l1, t0, in0, t1, in1, Top, true).Station = true;
                l1.Nodes.Add(net.Node(NodeKind.Edge, av.Dir > 0 ? 0 : SX, Top, (vz0 + vz1) / 2));
                l1.Nodes.Add(net.Node(NodeKind.Terminal, (t0 + t1) / 2, Top, (in0 + in1) / 2));
                termX = (t0 + t1) / 2;
            }

            // cross lines, perpendicular to Line 1, edge to edge on their own forced arterials. Line 2 crosses the avenue
            // and meets Line 1 at the Junction station; one more per 1536 m of length (Lines 4, 5, ...)
            int lines = st.CrossLines > 0 ? st.CrossLines : System.Math.Max(1, SX / 1536);
            NetLine l2 = null; int x2 = -1, jz = -1;
            var xs = new List<int>();
            var crosses = new List<(NetLine line, int x, bool hall)>();   // every cross line, and whether it met Line 1
            for (int c = 0; c < lines; c++)
            {
                int x = -1;
                for (int t = 0; t < 40 && x < 0; t++)
                {
                    int lo, hi;
                    if (c == 0)
                    {
                        // 64 m from the far end, 256 m (one station spacing) from the Plaza terminal at the near end
                        lo = av.Dir > 0 ? av.X0 + 64 : av.X0 + 320; hi = av.Dir > 0 ? av.X1 - 328 : av.X1 - 88;
                    }
                    else { lo = 64; hi = SX - 88; }
                    int cand = lo + 8 * rng.Range(0, System.Math.Max(1, (hi - lo) / 8 + 1));
                    if (!Line2Clear(p, cand) || xs.Exists(o => System.Math.Abs(o - cand) < 384)) continue;
                    if (c > 0 && (System.Math.Abs(cand + 6 - termX) < 256 || !MetroNetworks.CanyonClear(cand + 6, st.Plaza != 0 ? p.Plaza : new Plaza { CX = -10000 }, p.Domes, av))) continue;
                    x = cand;
                }
                if (x < 0) continue;
                xs.Add(x);
                var l = net.Line(c == 0 ? "Line 2" : "Line " + (c + 4), NetKind.El, false, 0);   // Line 3 is freight, Line 4 the loop
                MetroNetworks.Flat(l, x, 0, x + ElW, SZ, Top, false);
                l.Nodes.Add(net.Node(NodeKind.Edge, x + 6, Top, 0)); l.Nodes.Add(net.Node(NodeKind.Edge, x + 6, Top, SZ));
                p.ElX.Add(x);
                if (c == 0) { l2 = l; x2 = x; }
                var main = l1?.Runs[0];
                bool met = main != null && x - 16 >= main.X0 && x + 40 <= main.X1;
                crosses.Add((l, x, met));
                if (met)
                {
                    int j0 = side == 0 ? vz0 : vz1 - 96, j1 = j0 + 96;
                    var hall = MetroNetworks.Flat(l1, x - 12, j0, x + 36, j1, Top, true);
                    hall.Station = true;
                    net.Junctions.Add(new Area(x - 16, j0 / 8 * 8, x + 40, (j1 + 7) / 8 * 8));   // whole cells
                    int j = net.Node(NodeKind.Junction, x + 6, Top, (vz0 + vz1) / 2);
                    net.Insert(l1, j); net.Insert(l, j);
                    p.Halls.Add((j, hall, x));
                    if (c == 0) { p.JunctionStation = j; jz = (vz0 + vz1) / 2; }
                }
            }

            // the Loop line (Line 4): a cross line that falls outside Line 1's span would reach the El only by its stairs, so
            // a line at 40 m runs edge to edge across the city beyond the core ring, parallel to the avenue, and meets every
            // cross line at a junction station. Skipped when there is one El line only.
            if (crosses.Exists(c => !c.hall) && crosses.Count + (l1 != null ? 1 : 0) >= 2) Loop(p, crosses, l1 != null);

            // the depot: an elevated yard beside Line 2, 384 m or more along it from the Junction station
            int depotNode = -1, dx0 = 0, dx1 = 0, dzc = 0;
            if (l2 != null && st.Depot != 0)
            {
                for (int t = 0; t < 40 && depotNode < 0; t++)
                {
                    int sx = rng.Range(0, 2), z0 = 8 * rng.Range(4, (SZ - 192 - 32) / 8);
                    int x0 = sx == 0 ? x2 + ElW : x2 - 128, x1 = x0 + 128;
                    if (!DepotClear(p, x0, z0, x1, z0 + 192, x2) || (jz >= 0 && System.Math.Abs(z0 + 96 - jz) < 384)) continue;
                    var d = net.Line("Depot", NetKind.Depot, false, z0);
                    MetroNetworks.Flat(d, x0, z0, x1, z0 + 192, Top, false);
                    dzc = z0 + 96; dx0 = x0; dx1 = x1;
                    int j = net.Node(NodeKind.Junction, x2 + 6, Top, dzc);
                    depotNode = net.Node(NodeKind.Depot, (x0 + x1) / 2, Top, dzc);
                    net.Insert(l2, j);
                    d.Nodes.Add(j); d.Nodes.Add(depotNode);
                    net.Junctions.Add(new Area(System.Math.Min(x0, x2), z0, System.Math.Max(x1, x2 + ElW), z0 + 192));
                    p.Depot = new Area(x0, z0, x1, z0 + 192);
                }
            }

            // Line 3, freight: from the depot's far side along x to the edge, if it crosses nothing too close
            if (depotNode >= 0 && st.Freight != 0)
            {
                bool east = dx0 > x2;
                int a0 = east ? dx1 : 0, a1 = east ? SX : dx0, z0 = dzc - 8;
                if (a1 - a0 >= 16 && Line3Clear(p, a0, z0, a1, z0 + ElW))
                {
                    var l3 = net.Line("Line 3", NetKind.El, true, east ? dx1 : dx0);
                    MetroNetworks.Flat(l3, a0, z0, a1, z0 + ElW, Top, true);
                    l3.Nodes.Add(depotNode); l3.Nodes.Add(net.Node(NodeKind.Edge, east ? SX : 0, Top, z0 + 6));
                }
            }

            // corridors: free ground under the El is reserved (lots may still build under it, capped)
            foreach (var l in net.Lines)
                if (l.Kind == NetKind.El || l.Kind == NetKind.Depot)
                    foreach (var r in l.Runs) Reserve(p, r, MetroPlan.RRail);
        }

        // The loop's z: the first band, scanning outward from the core ring on the roomier side of the avenue, whose
        // whole length (and the 96 m junction halls at every cross line) is free ground and clear of highway decks.
        static void Loop(MetroPlan p, List<(NetLine line, int x, bool hall)> crosses, bool hasL1)
        {
            var net = p.Net; var av = p.Avenue; int SX = p.SizeX, SZ = p.SizeZ, ring = p.Settings.CoreR + 64;
            int sgn0 = av.CentreZ < SZ / 2 ? 1 : -1;
            foreach (int sgn in new[] { sgn0, -sgn0 })
                for (int k = 0; k < 160; k++)
                {
                    int z = (av.CentreZ + sgn * (ring + 8 * k)) / 8 * 8 - 6;
                    z = z / 8 * 8;
                    bool plus = sgn > 0;   // the junction halls reach away from the avenue
                    int hz0 = plus ? z : z + 16 - 104, hz1 = hz0 + 104;   // whole cells, covering the deck's 12 m
                    if (z < 64 || z + ElW > SZ - 64 || hz0 < 32 || hz1 > SZ - 32) continue;
                    if (!BandClear(p, 0, z, SX, z + ElW)) continue;
                    bool ok = true;
                    foreach (var c in crosses) if (!BandClear(p, c.x - 16, hz0, c.x + 40, hz1)) { ok = false; break; }
                    if (!ok) continue;
                    var l = net.Line("Line 4", NetKind.El, true, 0);
                    MetroNetworks.Flat(l, 0, z, SX, z + ElW, Top, true);
                    l.Nodes.Add(net.Node(NodeKind.Edge, 0, Top, z + ElW / 2));
                    l.Nodes.Add(net.Node(NodeKind.Edge, SX, Top, z + ElW / 2));
                    foreach (var c in crosses)
                    {
                        var hall = MetroNetworks.Flat(l, c.x - 12, hz0, c.x + 36, hz1, Top, true);
                        hall.Station = true;
                        net.Junctions.Add(new Area(c.x - 16, hz0, c.x + 40, hz1));
                        int j = net.Node(NodeKind.Junction, c.x + 6, Top, z + ElW / 2);
                        net.Insert(l, j); net.Insert(c.line, j);
                        p.LoopHalls.Add((j, hall, c.x, plus));
                    }
                    return;
                }
        }

        // Free ground for a deck at 40 m over [x0, x1) x [z0, z1): nothing reserved but El corridors and highway corridors,
        // and no highway or ramp deck within 16 m of this height (other El decks are the crossings the junctions serve).
        static bool BandClear(MetroPlan p, int x0, int z0, int x1, int z1)
        {
            for (int cz = z0 / 8; cz < (z1 + 7) / 8; cz++)
                for (int cx = System.Math.Max(0, x0 / 8); cx < System.Math.Min(p.NX, x1 / 8); cx++)
                {
                    byte r = p.Reserve[cz * p.NX + cx];
                    if (r != 0 && r != MetroPlan.RRail && r != MetroPlan.RHighway) return false;
                }
            foreach (var r in p.Net.Runs())
            {
                if (!r.Overlaps(x0, z0, x1, z1) || p.Net.Lines[r.Line].Kind == NetKind.El) continue;
                for (int x = System.Math.Max(r.X0, x0); x < System.Math.Min(r.X1, x1); x += 8)
                    for (int z = System.Math.Max(r.Z0, z0); z < System.Math.Min(r.Z1, z1); z += 8)
                        if (System.Math.Abs(r.Top(x, z) - Top) < 16) return false;
            }
            return true;
        }

        static void Reserve(MetroPlan p, Run r, byte what)
        {
            for (int cz = System.Math.Max(0, r.Z0 / 8); cz < System.Math.Min(p.NZ, (r.Z1 + 7) / 8); cz++)
                for (int cx = System.Math.Max(0, r.X0 / 8); cx < System.Math.Min(p.NX, (r.X1 + 7) / 8); cx++)
                {
                    int i = cz * p.NX + cx;
                    if (p.Reserve[i] == 0) p.Reserve[i] = what;
                }
        }

        // Line 2 at x: 64 m or more from the interchange square, 80 m from any N-S highway, never across a graded highway.
        static bool Line2Clear(MetroPlan p, int x)
        {
            if (p.Settings.Interchange != 0)
                foreach (var ic in p.Interchanges) if (x + 24 > ic.X0 - 64 && x < ic.X1 + 64) return false;
            foreach (var r in p.Net.Runs())
            {
                if (r.X1 <= x - 64 || r.X0 >= x + 24 + 64) continue;
                if (!r.AlongX) return false;                        // a parallel highway too close
                if (r.X0 < x + 24 && x < r.X1 && !r.Flat) return false;   // a highway ramping 48 to 24 under it
            }
            return true;
        }

        static bool DepotClear(MetroPlan p, int x0, int z0, int x1, int z1, int x2)
        {
            if (x0 < 32 || x1 > p.SizeX - 32) return false;
            for (int cz = (z0 - 16) / 8; cz < (z1 + 16) / 8; cz++)
                for (int cx = (x0 - 16) / 8; cx < (x1 + 16) / 8; cx++)
                {
                    if (cx < 0 || cz < 0 || cx >= p.NX || cz >= p.NZ) return false;
                    if (cx * 8 >= x2 && cx * 8 < x2 + 24) continue;   // Line 2's own corridor
                    if (p.Reserve[cz * p.NX + cx] != 0) return false;
                }
            foreach (var r in p.Net.Runs()) if (r.Overlaps(x0 - 16, z0 - 16, x1 + 16, z1 + 16) && !(r.X0 == x2 && !r.AlongX)) return false;
            return true;
        }

        static bool Line3Clear(MetroPlan p, int x0, int z0, int x1, int z1)
        {
            for (int cz = z0 / 8; cz < (z1 + 7) / 8; cz++)
                for (int cx = x0 / 8; cx < x1 / 8; cx++)
                {
                    byte r = p.Reserve[cz * p.NX + cx];
                    if (r != 0 && r != MetroPlan.RRail && r != MetroPlan.RHighway) return false;
                }
            foreach (var r in p.Net.Runs())
            {
                if (!r.Overlaps(x0, z0, x1, z1)) continue;
                for (int x = System.Math.Max(r.X0, x0); x < System.Math.Min(r.X1, x1); x += 8)
                    for (int z = System.Math.Max(r.Z0, z0); z < System.Math.Min(r.Z1, z1); z += 8)
                        if (System.Math.Abs(r.Top(x, z) - Top) < 16) return false;
            }
            return true;
        }

        // ---- after the streets: stations with stairs to the street ----

        public static void Stations(MetroPlan p)
        {
            var st = p.Settings; if (st.Rail == 0) return;
            var net = p.Net; var av = p.Avenue; var rng = new Rng(unchecked(p.Seed * 1000003 + MetroNetworks.RailId + 1));
            int side = av.ViaductZ0 == av.Z0 + 4 ? 0 : 1, vz0 = av.ViaductZ0, vz1 = av.ViaductZ1;
            var l1 = net.Lines.Find(l => l.Name == "Line 1");
            if (l1 != null)
            {
                // the Plaza terminal's stair runs into the avenue floor, past a red checkpoint
                var term = l1.Runs[1]; int tn = l1.Nodes[l1.Nodes.Count - 1];
                int sx = av.Dir > 0 ? term.X0 : term.X1 - 8;
                if (side == 0) Stair(p, tn, sx, term.Z1, sx + 8, term.Z1 + StairLen, false, true);
                else Stair(p, tn, sx, term.Z0 - StairLen, sx + 8, term.Z0, false, false);
                // each junction hall's stair runs down its cross line's arterial, beside the deck
                foreach (var (j, hall, x) in p.Halls)
                {
                    if (side == 0) Stair(p, j, x + 16, hall.Z1, x + 24, hall.Z1 + StairLen, false, true);
                    else Stair(p, j, x + 16, hall.Z0 - StairLen, x + 24, hall.Z0, false, false);
                }
                foreach (var (j, hall, x, plus) in p.LoopHalls)
                {
                    if (plus) Stair(p, j, x + 16, hall.Z1, x + 24, hall.Z1 + StairLen, false, true);
                    else Stair(p, j, x + 16, hall.Z0 - StairLen, x + 24, hall.Z0, false, false);
                }
                // stations where Line 1 crosses an arterial, spaced from the terminal outward
                var main = l1.Runs[0];
                var stations = new List<int> { (term.X0 + term.X1) / 2 };
                foreach (var h in p.Halls) stations.Add(h.x + 6);
                var cand = new List<int>(p.ArtX);
                int tx = stations[0];
                cand.Sort((a, b) => System.Math.Abs(a - tx) != System.Math.Abs(b - tx) ? System.Math.Abs(a - tx).CompareTo(System.Math.Abs(b - tx)) : a.CompareTo(b));
                int need = Spacing(st, ref rng);
                foreach (int a in cand)
                {
                    if (p.ElX.Contains(a)) continue;
                    int w = p.ArtW(a, true), c = (a + w / 2) / 8 * 8;
                    if (c - 48 < main.X0 || c + 48 > main.X1) continue;
                    if (stations.Exists(s => System.Math.Abs(s - c) < need)) continue;
                    if (!FreeOfRuns(p, c - 48, side == 0 ? vz0 : vz1 - 24, c + 48, side == 0 ? vz0 + 24 : vz1, Top)) continue;
                    int n = net.Node(NodeKind.Station, c, Top, (vz0 + vz1) / 2);
                    bool ok = side == 0 ? Stair(p, n, a, vz0 - StairLen, a + 8, vz0, false, false) : Stair(p, n, a, vz1, a + 8, vz1 + StairLen, false, true);
                    if (!ok) { net.Nodes.RemoveAt(net.Nodes.Count - 1); continue; }
                    MetroNetworks.Flat(l1, c - 48, side == 0 ? vz0 : vz1 - 24, c + 48, side == 0 ? vz0 + 24 : vz1, Top, true).Station = true;
                    net.Insert(l1, n); stations.Add(c); need = Spacing(st, ref rng);
                }
            }
            // cross line stations over their own arterial, outward from the junction (or from the middle)
            int SZ = p.SizeZ;
            foreach (var l2 in net.Lines.ToArray())
            {
                if (l2.Kind != NetKind.El || l2.AlongX) continue;
                int x2 = l2.Runs[0].X0;
                var zs = new List<int>(); int origin = SZ / 2;
                foreach (int n in l2.Nodes)
                    if (net.Nodes[n].Kind == NodeKind.Junction) { zs.Add(net.Nodes[n].Z); if (p.Halls.Exists(h => h.node == n)) origin = net.Nodes[n].Z; }
                foreach (int dir in new[] { -1, 1 })
                {
                    int need = Spacing(st, ref rng);
                    for (int c = origin + dir * need; c >= 112 && c <= SZ - 112;)
                    {
                        bool placed = false;
                        for (int k = 0; k <= 8 && !placed; k++)
                        {
                            int z = (c + dir * 8 * k) / 8 * 8;
                            if (z < 112 || z > SZ - 112 || zs.Exists(o => System.Math.Abs(o - z) < 256)) continue;
                            if (p.Kind[p.CellIndex(x2 + 4, z)] != (byte)CellKind.Street) continue;
                            if (!FreeOfRuns(p, x2, z - 48, x2 + 24, z + 48, Top)) continue;
                            int n = net.Node(NodeKind.Station, x2 + 6, Top, z);
                            bool ok = dir > 0 ? Stair(p, n, x2 + 16, z + 48, x2 + 24, z + 48 + StairLen, false, true)
                                              : Stair(p, n, x2 + 16, z - 48 - StairLen, x2 + 24, z - 48, false, false);
                            if (!ok) { net.Nodes.RemoveAt(net.Nodes.Count - 1); continue; }
                            MetroNetworks.Flat(l2, x2, z - 48, x2 + 24, z + 48, Top, false).Station = true;
                            net.Insert(l2, n); zs.Add(z); placed = true; c = z;
                        }
                        need = Spacing(st, ref rng);
                        c += dir * (placed ? need : 64);
                    }
                }
            }
        }

        static int Spacing(MetroSettings st, ref Rng rng) => System.Math.Max(256, st.StationSpacing - 64 + 8 * rng.Range(0, 17));

        // No other deck within 12 m of this height over the rect.
        static bool FreeOfRuns(MetroPlan p, int x0, int z0, int x1, int z1, int top)
        {
            foreach (var r in p.Net.Runs())
            {
                if (!r.Overlaps(x0, z0, x1, z1) || r.Station) continue;
                var line = p.Net.Lines[r.Line];
                if (line.Kind == NetKind.El || line.Kind == NetKind.Depot) continue;   // its own deck, or the junction
                for (int x = System.Math.Max(r.X0, x0); x < System.Math.Min(r.X1, x1); x += 8)
                    for (int z = System.Math.Max(r.Z0, z0); z < System.Math.Min(r.Z1, z1); z += 8)
                        if (System.Math.Abs(r.Top(x, z) - top) < 16) return false;
            }
            return true;
        }

        // A solid stair, 8 m wide, 40 m up over 80 m (2 m per 4 m tread), on open street with nothing overhead.
        // topAtLow: the station end is the rect's low-coordinate end.
        static bool Stair(MetroPlan p, int station, int x0, int z0, int x1, int z1, bool alongX, bool topAtLow)
        {
            if (x0 < 0 || z0 < 0 || x1 > p.SizeX || z1 > p.SizeZ) return false;
            for (int z = z0; z < z1; z += 8)
                for (int x = x0; x < x1; x += 8)
                {
                    int i = p.CellIndex(x, z); var k = (CellKind)p.Kind[i];
                    if (k != CellKind.Street && k != CellKind.Avenue) return false;
                }
            foreach (var r in p.Net.Runs()) if (r.Overlaps(x0, z0, x1, z1)) return false;
            var net = p.Net;
            var s = net.Line("Stair", NetKind.Stair, alongX, topAtLow ? (alongX ? x0 : z0) : (alongX ? x1 : z1));
            var run = MetroNetworks.Graded(s, x0, z0, x1, z1, topAtLow ? Top : 0, topAtLow ? 0 : Top, alongX, true);
            run.Step = 4;
            int lx = alongX ? (topAtLow ? x1 : x0) : (x0 + x1) / 2, lz = alongX ? (z0 + z1) / 2 : (topAtLow ? z1 : z0);
            int g = net.Node(NodeKind.Landing, lx, 0, lz);
            s.Nodes.Add(station); s.Nodes.Add(g);
            net.Links.Add((g, net.Ground));
            return true;
        }

        // ---- metro: underground lines, seen as street kiosks and vent stacks ----

        public static void Metro(MetroPlan p)
        {
            var st = p.Settings; if (st.Metro == 0) return;
            var av = p.Avenue; var pz = p.Plaza; int S = p.SizeX, SZ = p.SizeZ;
            int tubes = st.MetroLines > 0 ? st.MetroLines : System.Math.Min(4, System.Math.Max(1, System.Math.Max(S, SZ) / 1536));
            var rng = new Rng(unchecked(p.Seed * 1000003 + MetroNetworks.MetroId));
            // M1 under the avenue's axis from the far edge to Central under the plaza
            var m1 = new MetroTube { Name = "M1" };
            int cz = av.CentreZ, central = st.Plaza != 0 ? pz.CX : (av.Dir > 0 ? av.X1 : av.X0);
            if (av.Dir > 0) { m1.X0 = 0; m1.X1 = central; } else { m1.X0 = central; m1.X1 = S; }
            m1.Z0 = cz - 4; m1.Z1 = cz + 4;
            p.Tubes.Add(m1);
            m1.Stations.Add((central, cz));
            if (st.Plaza != 0)   // Central's two kiosks on the plaza rim, as cover
                foreach (int a in new[] { 90, 270 })
                    Kiosk(p, pz.CX + 128 * Geo.Cos(a) / 4096, pz.CZ + 128 * Geo.Sin(a) / 4096, true);
            int sp = st.MetroSpacing;
            for (int x = central - av.Dir * sp; x > 32 && x < S - 32; x -= av.Dir * (sp + 8 * rng.Range(-4, 5)))
            {
                m1.Stations.Add((x, cz));
                Entrances(p, x, cz);
            }
            for (int k = 1; k < tubes && 2 * k < m1.Stations.Count; k++)
            {
                var (tx, _) = m1.Stations[2 * k];   // transfers every second stop out from Central
                var m2 = new MetroTube { Name = "M" + (k + 1), X0 = tx - 4, X1 = tx + 4, Z0 = 0, Z1 = SZ };
                p.Tubes.Add(m2);
                m2.Stations.Add((tx, cz));
                foreach (int d in new[] { -1, 1 })
                    for (int z = cz + d * sp; z > 32 && z < SZ - 32; z += d * (sp + 8 * rng.Range(-4, 5)))
                    {
                        m2.Stations.Add((tx, z));
                        Entrances(p, tx, z);
                    }
            }
            // a vent stack every 192 m along each tube, on open ground beside it
            foreach (var t in p.Tubes)
            {
                bool alongX = t.X1 - t.X0 > t.Z1 - t.Z0;
                for (int a = (alongX ? t.X0 : t.Z0) + 96; a < (alongX ? t.X1 : t.Z1); a += 192)
                {
                    var c = NearStreet(p, alongX ? a : t.X0 + 4, alongX ? t.Z0 + 4 : a, 24);
                    if (c.x < 0) continue;
                    p.Props.Add(new Box(c.x + 2, 0, c.z + 2, c.x + 6, 10, c.z + 6, Ink.Slate));
                    p.Props.Add(new Box(c.x + 2, 10, c.z + 2, c.x + 6, 12, c.z + 6, MetroInk.GovRed));
                }
            }
        }

        static void Entrances(MetroPlan p, int x, int z)
        {
            var a = NearStreet(p, x, z, 96);   // under the avenue the nearest street is a wall cross street
            if (a.x < 0) return;
            Kiosk(p, a.x, a.z, false);
            var b = NearStreet(p, x + (a.x < x ? 24 : -24), z + (a.z < z ? 24 : -24), 96);
            if (b.x >= 0 && (System.Math.Abs(b.x - a.x) >= 16 || System.Math.Abs(b.z - a.z) >= 16)) Kiosk(p, b.x, b.z, false);
        }

        // An 8 x 8 m stair kiosk with a cyan sign panel on its roof.
        static void Kiosk(MetroPlan p, int x, int z, bool centred)
        {
            if (centred) { x = x / 8 * 8; z = z / 8 * 8; }
            p.Props.Add(new Box(x + 1, 0, z + 1, x + 7, 4, z + 7, Ink.Slate));
            p.Props.Add(new Box(x + 1, 4, z + 3, x + 7, 6, z + 5, Ink.NeonCyan));
            p.Kiosks.Add((x + 4, z + 4));
        }

        // The nearest street cell (its corner) within r metres that no deck covers and no kiosk took, or (-1, -1).
        static (int x, int z) NearStreet(MetroPlan p, int x, int z, int r)
        {
            for (int d = 0; d <= r; d += 8)
                for (int dz = -d; dz <= d; dz += 8)
                    for (int dx = -d; dx <= d; dx += 8)
                    {
                        if (System.Math.Max(System.Math.Abs(dx), System.Math.Abs(dz)) != d) continue;
                        int cx = (x + dx) / 8 * 8, cz = (z + dz) / 8 * 8;
                        if (!p.InCity(cx, cz) || p.Kind[p.CellIndex(cx, cz)] != (byte)CellKind.Street) continue;
                        if (p.Kiosks.Exists(k => System.Math.Abs(k.x - cx - 4) < 16 && System.Math.Abs(k.z - cz - 4) < 16)) continue;
                        bool covered = false;
                        foreach (var run in p.Net.Runs()) if (run.Overlaps(cx, cz, cx + 8, cz + 8)) { covered = true; break; }
                        if (!covered) return (cx, cz);
                    }
            return (-1, -1);
        }

        // ---- trams: closed loops on the ring of arterials around a 2 x 2 group of arterial blocks ----

        public static void Trams(MetroPlan p)
        {
            var st = p.Settings; if (st.Trams == 0) return;
            var rng = new Rng(unchecked(p.Seed * 1000003 + MetroNetworks.TramId));
            var cand = new List<Area>();
            for (int i = 0; i + 2 < p.ArtX.Count; i++)
                for (int j = 0; j + 2 < p.ArtZ.Count; j++)
                {
                    int x0 = p.ArtX[i] + p.ArtW(p.ArtX[i], true) / 2, x1 = p.ArtX[i + 2] + p.ArtW(p.ArtX[i + 2], true) / 2;
                    int z0 = p.ArtZ[j] + p.ArtW(p.ArtZ[j], false) / 2, z1 = p.ArtZ[j + 2] + p.ArtW(p.ArtZ[j + 2], false) / 2;
                    cand.Add(new Area(x0 / 8 * 8, z0 / 8 * 8, x1 / 8 * 8, z1 / 8 * 8));
                }
            for (int i = cand.Count - 1; i > 0; i--) { int k = rng.Range(0, i + 1); var t = cand[i]; cand[i] = cand[k]; cand[k] = t; }
            for (int pass = 0; pass < 2; pass++)   // residential zones first, then anywhere outside the core
            foreach (var a in cand)
            {
                if (p.TramLoops.Count >= st.Trams) break;
                int mx = (a.X0 + a.X1) / 2 - p.Plaza.CX, mz = (a.Z0 + a.Z1) / 2 - p.Plaza.CZ;
                if (st.Plaza != 0 && System.Math.Max(System.Math.Abs(mx), System.Math.Abs(mz)) < st.CoreR) continue;   // never in the core
                if (p.TramLoops.Exists(o => o.X0 - 192 < a.X1 && a.X0 - 192 < o.X1 && o.Z0 - 192 < a.Z1 && a.Z0 - 192 < o.Z1)) continue;
                if (p.Zones != null && pass == 0 && !LoopInZone(p, a)) continue;
                if (p.TramLoops.Contains(a)) continue;
                if (!LoopIsStreet(p, a)) continue;
                p.TramLoops.Add(a);
            }
            foreach (var a in p.TramLoops)
            {
                // a rail strip in the street and a wire mast every 24 m, 4 m off the centre line
                foreach (var (x0, z0, x1, z1) in new[] { (a.X0, a.Z0, a.X1 + 2, a.Z0 + 2), (a.X0, a.Z1, a.X1 + 2, a.Z1 + 2), (a.X0, a.Z0, a.X0 + 2, a.Z1 + 2), (a.X1, a.Z0, a.X1 + 2, a.Z1 + 2) })
                {
                    p.Props.Add(new Box(x0, 0, z0, x1, 0, z1, Ink.Rail));
                    bool alongX = x1 - x0 > z1 - z0;
                    for (int m = alongX ? x0 + 12 : z0 + 12; m < (alongX ? x1 : z1) - 4; m += 24)
                        p.Props.Add(alongX ? new Box(m, 0, z0 + 4, m + 2, 10, z0 + 6, Ink.Slate) : new Box(x0 + 4, 0, m, x0 + 6, 10, m + 2, Ink.Slate));
                }
            }
        }

        static bool LoopIsStreet(MetroPlan p, Area a)
        {
            for (int x = a.X0; x <= a.X1; x += 8)
                foreach (int z in new[] { a.Z0, a.Z1 }) if (!p.InCity(x, z) || p.Kind[p.CellIndex(x, z)] != (byte)CellKind.Street) return false;
            for (int z = a.Z0; z <= a.Z1; z += 8)
                foreach (int x in new[] { a.X0, a.X1 }) if (!p.InCity(x, z) || p.Kind[p.CellIndex(x, z)] != (byte)CellKind.Street) return false;
            return true;
        }

        // Residential loops: the loop's middle lies in The Stacks or The Undercity.
        static bool LoopInZone(MetroPlan p, Area a)
        {
            var z = p.ZoneAt((a.X0 + a.X1) / 2, (a.Z0 + a.Z1) / 2);
            return z == Zone.Stacks || z == Zone.Undercity;
        }

        // ---- after the lots: buildings under the El stop 16 m below the deck ----

        public static void CapRoofs(MetroPlan p)
        {
            foreach (var l in p.Net.Lines)
            {
                if (l.Kind != NetKind.El && l.Kind != NetKind.Depot) continue;
                foreach (var r in l.Runs)
                    for (int cz = System.Math.Max(0, r.Z0 / 8); cz < System.Math.Min(p.NZ, (r.Z1 + 7) / 8); cz++)
                        for (int cx = System.Math.Max(0, r.X0 / 8); cx < System.Math.Min(p.NX, (r.X1 + 7) / 8); cx++)
                        {
                            int i = cz * p.NX + cx;
                            if (p.Kind[i] == (byte)CellKind.Lot && p.Roof[i] > Top - 16) p.Roof[i] = Top - 16;
                        }
            }
        }

        // ---- boxes: tracks, station halls, the depot yard ----

        public static void Tracks(MetroPlan p, Run r)
        {
            int y = r.YA;
            if (r.AlongX)
            {
                foreach (int z in new[] { r.Z0 + 2, r.Z1 - 4 })
                    p.Boxes.Add(new Box(r.X0, y - 1, z, r.X1, y, z + 2, Ink.Rail));
            }
            else
                foreach (int x in new[] { r.X0 + 2, r.X1 - 4 })
                    p.Boxes.Add(new Box(x, y - 1, r.Z0, x + 2, y, r.Z1, Ink.Rail));
        }

        public static void Detail(MetroPlan p)
        {
            var B = p.Boxes; var net = p.Net;
            foreach (var l in net.Lines)
                foreach (var r in l.Runs)
                {
                    if (l.Kind == NetKind.El && r.Station)
                    {
                        // a glass canopy on posts, sodium platform lamps, a cyan line sign
                        int y = r.YA;
                        foreach (var (x, z) in new[] { (r.X0 + 2, r.Z0 + 2), (r.X1 - 4, r.Z0 + 2), (r.X0 + 2, r.Z1 - 4), (r.X1 - 4, r.Z1 - 4) })
                            B.Add(new Box(x, y, z, x + 2, y + 14, z + 2, Ink.Slate));
                        B.Add(new Box(r.X0 + 2, y + 14, r.Z0 + 2, r.X1 - 2, y + 16, r.Z1 - 2, Ink.Glass));
                        bool ax = r.AlongX;
                        int len = ax ? r.X1 - r.X0 : r.Z1 - r.Z0;
                        for (int a = 8; a + 2 < len; a += 16)
                            B.Add(ax ? new Box(r.X0 + a, y + 12, r.Z0 + 2, r.X0 + a + 2, y + 14, r.Z1 - 2, MetroInk.Sodium)
                                     : new Box(r.X0 + 2, y + 12, r.Z0 + a, r.X1 - 2, y + 14, r.Z0 + a + 2, MetroInk.Sodium));
                        B.Add(ax ? new Box(r.X0 + len / 2 - 4, y + 16, r.Z0 + 4, r.X0 + len / 2 + 4, y + 20, r.Z0 + 6, Ink.NeonCyan)
                                 : new Box(r.X0 + 4, y + 16, r.Z0 + len / 2 - 4, r.X0 + 6, y + 20, r.Z0 + len / 2 + 4, Ink.NeonCyan));
                    }
                    if (l.Kind == NetKind.Stair && l.Nodes.Count > 0 && net.Nodes[l.Nodes[0]].Kind == NodeKind.Terminal)
                    {
                        // the Plaza terminal's government checkpoint: a red-lit gate where the stair meets the floor
                        bool lowIsTop = r.YA > r.YB;
                        int gz = lowIsTop ? r.Z1 : r.Z0 - 4;
                        B.Add(new Box(r.X0 - 4, 0, gz, r.X0 - 2, 6, gz + 4, Ink.Slate));
                        B.Add(new Box(r.X1 + 2, 0, gz, r.X1 + 4, 6, gz + 4, Ink.Slate));
                        B.Add(new Box(r.X0 - 4, 6, gz, r.X1 + 4, 8, gz + 4, MetroInk.GovRed));
                    }
                    if (l.Kind == NetKind.Depot) Yard(p, r);
                }
            B.AddRange(p.Props);
        }

        // The depot: six sidings with parked trams, a long shed, a gantry crane, sodium yard lamps, a pillar grid.
        static void Yard(MetroPlan p, Run r)
        {
            var B = p.Boxes; int y = r.YA, w = r.X1 - r.X0, len = r.Z1 - r.Z0;
            for (int s = 0; s < 6; s++)
            {
                int x = r.X0 + 8 + s * (w - 16) / 6;
                B.Add(new Box(x, y - 1, r.Z0, x + 2, y, r.Z1, Ink.Rail));
                B.Add(new Box(x + 6, y - 1, r.Z0, x + 8, y, r.Z1, Ink.Rail));
                if ((s & 1) == 0)
                {
                    int z = r.Z0 + 16 + 8 * (s % 3) * 4;
                    B.Add(new Box(x + 1, y, z, x + 7, y + 6, z + 24, Ink.Tram));
                    B.Add(new Box(x, y + 2, z + 1, x + 8, y + 4, z + 23, Ink.WinCyan));
                }
            }
            int sz = r.Z1 - len / 3;   // the shed over the far third
            B.Add(new Box(r.X0 + 4, y, sz, r.X1 - 4, y + 22, r.Z1 - 4, Ink.Slate));
            B.Add(new Box(r.X0 + 4, y + 22, sz, r.X1 - 4, y + 24, r.Z1 - 4, Ink.Rust));
            for (int z = sz + 4; z < r.Z1 - 8; z += 12) B.Add(new Box(r.X0 + 2, y + 6, z, r.X0 + 4, y + 10, z + 6, Ink.WinWarm));
            int gz = r.Z0 + len / 3;   // gantry crane across the yard
            B.Add(new Box(r.X0 + 2, y, gz, r.X0 + 4, y + 18, gz + 2, Ink.Rust));
            B.Add(new Box(r.X1 - 4, y, gz, r.X1 - 2, y + 18, gz + 2, Ink.Rust));
            B.Add(new Box(r.X0 + 2, y + 18, gz, r.X1 - 2, y + 20, gz + 2, Ink.Ochre));
            for (int z = r.Z0 + 8; z < sz; z += 32)
            {
                B.Add(new Box(r.X0, y, z, r.X0 + 2, y + 10, z + 2, Ink.Slate));
                B.Add(new Box(r.X0, y + 10, z, r.X0 + 2, y + 12, z + 2, MetroInk.Sodium));
            }
            for (int z = r.Z0 + 16; z < r.Z1; z += 32)
                for (int x = r.X0 + 16; x < r.X1; x += 32)
                    B.Add(new Box(x - 2, 0, z - 2, x + 2, y - 4, z + 2, Ink.Pillar, true));
        }
    }
}
