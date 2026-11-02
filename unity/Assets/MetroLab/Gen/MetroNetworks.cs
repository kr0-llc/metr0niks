using System.Collections.Generic;
using Metr0niks.CityLab;
using Metr0niks.RaidLab;

namespace Metr0niks.MetroLab
{
    public enum NetKind : byte { Highway, Ramp, El, Depot, Stair }
    public enum NodeKind : byte { Edge, Junction, Interchange, Terminal, Depot, Landing, Station, Ground }

    // One straight elevated run: footprint [X0, X1) x [Z0, Z1) in metres (8 m multiples), deck top YA at the
    // low-coordinate end and YB at the high end of its axis, stepped per 8 m cell (2 m a cell = 1:4).
    // Solid runs (ramps, stair towers) fill down to the street.
    public sealed class Run
    {
        public int X0, Z0, X1, Z1, YA, YB, Line;
        public int Step = 8;          // metres per tread along the axis (4 for stairs: 2 m up per 4 m)
        public bool AlongX, Solid, Station;
        public int Cells => (AlongX ? X1 - X0 : Z1 - Z0) / Step;
        public bool Flat => YA == YB;
        public int TopAt(int k) => YA == YB ? YA : YA + Geo.FloorDiv((YB - YA) * (2 * k + 1), 2 * Cells);
        public int Top(int x, int z) => TopAt((AlongX ? x - X0 : z - Z0) / Step);
        public bool Contains(int x, int z) => x >= X0 && x < X1 && z >= Z0 && z < Z1;
        public bool Overlaps(int x0, int z0, int x1, int z1) => x0 < X1 && X0 < x1 && z0 < Z1 && Z0 < z1;
    }

    public sealed class NetLine
    {
        public string Name; public NetKind Kind; public int Id;
        public readonly List<Run> Runs = new List<Run>();
        public readonly List<int> Nodes = new List<int>();   // ordered along the line; the first and last are its ends
        public int OriginA;                                  // axis coordinate the line's node order counts from
        public bool AlongX;
    }

    public struct NetNode
    {
        public NodeKind Kind; public int X, Y, Z;
        public NetNode(NodeKind k, int x, int y, int z) { Kind = k; X = x; Y = y; Z = z; }
    }

    public struct Area
    {
        public int X0, Z0, X1, Z1;
        public Area(int x0, int z0, int x1, int z1) { X0 = x0; Z0 = z0; X1 = x1; Z1 = z1; }
        public bool Contains(int x, int z) => x >= X0 && x < X1 && z >= Z0 && z < Z1;
    }

    // The plan's elevated networks (design/city-planning.md section 2): highway legs and ramps, El lines, stations,
    // the depot. A graph of nodes (ends, junctions, stations, the street as one Ground node) joined along each line.
    public sealed class Networks
    {
        public readonly List<NetLine> Lines = new List<NetLine>();
        public readonly List<NetNode> Nodes = new List<NetNode>();
        public readonly List<(int a, int b)> Links = new List<(int, int)>();
        public readonly List<Area> Junctions = new List<Area>();
        public int Ground = -1, Hub = -1;   // the street; the interchange (or the T junction)
        public bool CanyonBlocked;          // 40 redraws failed: the canyon leg is left out

        public int Node(NodeKind k, int x, int y, int z) { Nodes.Add(new NetNode(k, x, y, z)); return Nodes.Count - 1; }

        public NetLine Line(string name, NetKind kind, bool alongX, int origin)
        {
            var l = new NetLine { Name = name, Kind = kind, Id = Lines.Count, AlongX = alongX, OriginA = origin };
            Lines.Add(l); return l;
        }

        public IEnumerable<Run> Runs() { foreach (var l in Lines) foreach (var r in l.Runs) yield return r; }

        // Inserts node n into the line's order by its distance along the axis from the line's origin.
        public void Insert(NetLine l, int n)
        {
            var nd = Nodes[n]; int d = System.Math.Abs((l.AlongX ? nd.X : nd.Z) - l.OriginA);
            int at = 1;
            while (at < l.Nodes.Count - 1 && System.Math.Abs((l.AlongX ? Nodes[l.Nodes[at]].X : Nodes[l.Nodes[at]].Z) - l.OriginA) < d) at++;
            l.Nodes.Insert(System.Math.Min(at, l.Nodes.Count), n);
        }

        // Every edge of the graph: consecutive nodes along each line, plus the extra links.
        public List<(int a, int b)> Edges()
        {
            var e = new List<(int, int)>(Links);
            foreach (var l in Lines) for (int i = 1; i < l.Nodes.Count; i++) e.Add((l.Nodes[i - 1], l.Nodes[i]));
            return e;
        }

        // The number of connected components over all nodes.
        public int Components()
        {
            var parent = new int[Nodes.Count];
            for (int i = 0; i < parent.Length; i++) parent[i] = i;
            int Find(int x) { while (parent[x] != x) x = parent[x] = parent[parent[x]]; return x; }
            int n = Nodes.Count;
            foreach (var (a, b) in Edges()) { int ra = Find(a), rb = Find(b); if (ra != rb) { parent[ra] = rb; n--; } }
            return n;
        }
    }

    public static class MetroNetworks
    {
        public const int HighwayId = 910001, RailId = 910002, MetroId = 910003, TramId = 910004, CanyonId = 910005;
        public const int LegW = 32, RampW = 16, Cruise = 24;

        // ---- step 3: highway legs (before the districts; reserves the corridors and forces the frontage arterials) ----

        public static void Highways(MetroPlan p)
        {
            var st = p.Settings; if (st.Highways == 0) return;
            var net = p.Net; var ic0 = p.Interchange; int SX = p.SizeX, SZ = p.SizeZ;
            net.Ground = net.Node(NodeKind.Ground, 0, 0, 0);
            bool south = p.Avenue.CentreZ < ic0.Z0;   // the avenue lies south of the interchanges: canyon legs head -z
            int R = Interchange.ROut;
            if (st.Interchange == 0)
            {
                // the T fallback: one level, 24 m: a cross highway edge to edge, a spur away from the avenue
                int zc = ic0.ZB, xm = ic0.XM;
                net.Hub = net.Node(NodeKind.Junction, xm, Cruise, zc);
                net.Junctions.Add(new Area(xm - 16, zc - 16, xm + 16, zc + 16));
                var cross = net.Line("Highway cross", NetKind.Highway, true, xm);
                Flat(cross, 0, zc - 16, SX, zc + 16, Cruise, true);
                cross.Nodes.Add(net.Node(NodeKind.Edge, 0, Cruise, zc)); cross.Nodes.Add(net.Hub); cross.Nodes.Add(net.Node(NodeKind.Edge, SX, Cruise, zc));
                var spur = net.Line("Highway spur", NetKind.Highway, false, zc);
                if (south) Flat(spur, xm - 16, zc + 16, xm + 16, SZ, Cruise, false); else Flat(spur, xm - 16, 0, xm + 16, zc - 16, Cruise, false);
                spur.Nodes.Add(net.Hub); spur.Nodes.Add(net.Node(NodeKind.Edge, xm, Cruise, south ? SZ : 0));
                p.WideZ.Add(zc - 16); p.WideX.Add(xm - 16);
            }
            else
            {
                // interchanges west to east; each one's west leg runs to the edge (the first) or is the trunk to the
                // previous one (24 m, onto its right lane where that meets deck 1); only the last keeps an east leg
                var ics = new List<Interchange>(p.Interchanges);
                ics.Sort((a, b) => a.X0.CompareTo(b.X0));
                var hubs = new int[ics.Count];
                for (int k = 0; k < ics.Count; k++)
                {
                    hubs[k] = net.Node(NodeKind.Interchange, ics[k].XM, Cruise, (ics[k].ZB + ics[k].ZT) / 2);
                    net.Links.Add((hubs[k], net.Ground));   // the helix lanes run down to the street
                    if (ics[k] == ic0) net.Hub = hubs[k];
                }
                p.WideZ.Add(ic0.ZB - 16);
                for (int k = 0; k < ics.Count; k++)
                {
                    var ic = ics[k]; int xm = ic.XM;
                    var w = net.Line(k == 0 ? "Highway west" : "Trunk", NetKind.Highway, true, ic.X0);
                    Flat(w, k == 0 ? 0 : ics[k - 1].XM + R - 8, ic.ZB - 16, xm - R + 8, ic.ZB + 16, Cruise, true);
                    w.Nodes.Add(hubs[k]);
                    w.Nodes.Add(k == 0 ? net.Node(NodeKind.Edge, 0, Cruise, ic.ZB) : hubs[k - 1]);
                    if (k == ics.Count - 1)
                    {
                        // east: deck 2 (48) at the top arc's east end, down to 24 over 96 m
                        var e = net.Line("Highway east", NetKind.Highway, true, ic.X1);
                        int ex = xm + R - 8;
                        Graded(e, ex, ic.ZT - 16, ex + 96, ic.ZT + 16, 48, Cruise, true);
                        Flat(e, ex + 96, ic.ZT - 16, SX, ic.ZT + 16, Cruise, true);
                        Ends(net, e, hubs[k], NodeKind.Edge, SX, Cruise, ic.ZT);
                        p.WideZ.Add(ic.ZT - 16);
                    }
                    bool canyon = st.Legs >= 3 && (ic == ic0 ? !net.CanyonBlocked : CanyonClear(xm, p.Settings.Plaza != 0 ? p.Plaza : new Plaza { CX = -10000 }, p.Domes, p.Avenue));
                    if (canyon) { Canyon(p, ic, hubs[k], south); p.WideX.Add(xm - 16); }
                    if (st.Legs >= 4)
                    {
                        // the far leg takes its arc's upper deck (96 north, 72 south): the lower one already carries
                        // the east or west leg, so the legs sit on different decks; it drops 2 m a cell to 24
                        var f = net.Line("Highway far", NetKind.Highway, false, south ? ic.Z1 : ic.Z0);
                        int yf = south ? 96 : 72, len = (yf - Cruise) * 4;
                        if (south)
                        {
                            int z0 = ic.ZT + R - 8, g1 = System.Math.Min(SZ, z0 + len);
                            Graded(f, xm - 16, z0, xm + 16, g1, yf, yf - (g1 - z0) / 4, false);
                            if (g1 < SZ) Flat(f, xm - 16, g1, xm + 16, SZ, Cruise, false);
                            Ends(net, f, hubs[k], NodeKind.Edge, xm, g1 < SZ ? Cruise : yf - (g1 - z0) / 4, SZ);
                        }
                        else
                        {
                            int z1 = ic.ZB - R + 8, g0 = System.Math.Max(0, z1 - len);
                            Graded(f, xm - 16, g0, xm + 16, z1, yf - (z1 - g0) / 4, yf, false);
                            if (g0 > 0) Flat(f, xm - 16, 0, xm + 16, g0, Cruise, false);
                            Ends(net, f, hubs[k], NodeKind.Edge, xm, g0 > 0 ? Cruise : yf - (z1 - g0) / 4, 0);
                        }
                        if (!p.WideX.Contains(xm - 16)) p.WideX.Add(xm - 16);
                    }
                }
            }
            // corridors: free cells under every leg are reserved (the frontage arterial paints them)
            foreach (var l in net.Lines)
                foreach (var r in l.Runs)
                    for (int cz = r.Z0 / 8; cz < r.Z1 / 8; cz++)
                        for (int cx = r.X0 / 8; cx < r.X1 / 8; cx++)
                        {
                            if (cx < 0 || cz < 0 || cx >= p.NX || cz >= p.NZ) continue;
                            int i = cz * p.NX + cx;
                            if (p.Reserve[i] == 0) p.Reserve[i] = MetroPlan.RHighway;
                        }
        }

        // The canyon leg: from the upper deck of the arc facing the avenue (72 south, 96 north), it holds that height
        // over the avenue band and both walls plus 64 m, then drops 2 m per cell to 24 and runs on to the edge.
        static void Canyon(MetroPlan p, Interchange ic, int hub, bool south)
        {
            var net = p.Net; var av = p.Avenue; int S = p.SizeZ, xm = ic.XM, R = Interchange.ROut;
            int yc = south ? 72 : 96, cells = (yc - Cruise) / 2;
            var c = net.Line("Highway canyon", NetKind.Highway, false, south ? ic.Z0 : ic.Z1);
            if (south)
            {
                int z1 = ic.ZB - R + 8, hold = System.Math.Max(0, (av.Z0 - Avenue.WallDepth - 64) / 8 * 8);
                int n = System.Math.Min(cells, hold / 8), g0 = hold - 8 * n;
                Flat(c, xm - 16, hold, xm + 16, z1, yc, false);
                if (n > 0) Graded(c, xm - 16, g0, xm + 16, hold, yc - 2 * n, yc, false);
                if (g0 > 0) Flat(c, xm - 16, 0, xm + 16, g0, Cruise, false);
                Ends(net, c, hub, NodeKind.Edge, xm, g0 > 0 ? Cruise : yc - 2 * n, 0);
            }
            else
            {
                int z0 = ic.ZT + R - 8, hold = System.Math.Min(S, (av.Z1 + Avenue.WallDepth + 64 + 7) / 8 * 8);
                int n = System.Math.Min(cells, (S - hold) / 8), g1 = hold + 8 * n;
                Flat(c, xm - 16, z0, xm + 16, hold, yc, false);
                if (n > 0) Graded(c, xm - 16, hold, xm + 16, g1, yc, yc - 2 * n, false);
                if (g1 < S) Flat(c, xm - 16, g1, xm + 16, S, Cruise, false);
                Ends(net, c, hub, NodeKind.Edge, xm, g1 < S ? Cruise : yc - 2 * n, S);
            }
        }

        // Can the canyon leg run at x = xm without touching the plaza disc, a dome or the avenue's holo ring?
        public static bool CanyonClear(int xm, Plaza pz, List<Dome> domes, Avenue av)
        {
            if (System.Math.Abs(xm - pz.CX) < Plaza.R + 64) return false;
            foreach (var d in domes) if (System.Math.Abs(xm - d.CX) < d.R + 24) return false;
            return System.Math.Abs(xm - (av.X0 + av.Length / 2)) >= 40;
        }

        static void Ends(Networks net, NetLine l, int hub, NodeKind far, int x, int y, int z) { l.Nodes.Add(hub); l.Nodes.Add(net.Node(far, x, y, z)); }

        public static Run Flat(NetLine l, int x0, int z0, int x1, int z1, int y, bool alongX)
        {
            var r = new Run { X0 = x0, Z0 = z0, X1 = x1, Z1 = z1, YA = y, YB = y, AlongX = alongX, Line = l.Id };
            l.Runs.Add(r); return r;
        }

        public static Run Graded(NetLine l, int x0, int z0, int x1, int z1, int ya, int yb, bool alongX, bool solid = false)
        {
            var r = new Run { X0 = x0, Z0 = z0, X1 = x1, Z1 = z1, YA = ya, YB = yb, AlongX = alongX, Solid = solid, Line = l.Id };
            l.Runs.Add(r); return r;
        }

        // ---- ramps (after the streets): pairs onto crossing arterials, the first 192 m out, then every RampSpacing +- 64 ----

        public static void Ramps(MetroPlan p)
        {
            if (p.Settings.Highways == 0) return;
            var net = p.Net; var rng = new Rng(unchecked(p.Seed * 1000003 + HighwayId));
            int legs = net.Lines.Count;
            for (int li = 0; li < legs; li++)
            {
                var leg = net.Lines[li];
                if (leg.Kind != NetKind.Highway) continue;
                var cross = leg.AlongX ? p.ArtX : p.ArtZ;   // perpendicular lines: x-lines cross an E-W leg
                var wide = leg.AlongX ? p.WideX : p.WideZ;
                var order = new List<int>(cross);
                order.Sort((a, b) => System.Math.Abs(a + 12 - leg.OriginA) != System.Math.Abs(b + 12 - leg.OriginA) ? System.Math.Abs(a + 12 - leg.OriginA).CompareTo(System.Math.Abs(b + 12 - leg.OriginA)) : a.CompareTo(b));
                int last = int.MinValue, need = 0;
                foreach (int a in order)
                {
                    if (wide.Contains(a) || (leg.AlongX && p.ElX.Contains(a))) continue;
                    int d = System.Math.Abs(a + 12 - leg.OriginA);
                    if (d < 192) continue;
                    if (last != int.MinValue && System.Math.Abs(a - last) < need) continue;
                    var host = FlatAt(leg, a, a + RampW);
                    if (host == null) continue;
                    bool any = false;
                    foreach (int side in new[] { -1, 1 }) any |= TryRamp(p, leg, host, a, side);
                    if (any) { last = a; need = p.Settings.RampSpacing - 64 + 8 * rng.Range(0, 17); }   // 384 to 512 m at the default 448
                }
            }
        }

        // The leg's flat cruise run covering axis span [a0, a1), or null.
        static Run FlatAt(NetLine leg, int a0, int a1)
        {
            foreach (var r in leg.Runs)
            {
                if (!r.Flat || r.YA != Cruise) continue;
                int lo = leg.AlongX ? r.X0 : r.Z0, hi = leg.AlongX ? r.X1 : r.Z1;
                if (a0 >= lo && a1 <= hi) return r;
            }
            return null;
        }

        static bool TryRamp(MetroPlan p, NetLine leg, Run host, int a, int side)
        {
            const int L = 96;   // 24 m over 96 m
            int c0 = leg.AlongX ? host.Z0 : host.X0, c1 = leg.AlongX ? host.Z1 : host.X1;
            int r0 = side < 0 ? c0 - L : c1, r1 = side < 0 ? c0 : c1 + L;
            int land = side < 0 ? r0 - 8 : r1;   // the landing cell, on the same arterial
            int x0, z0, x1, z1;
            if (leg.AlongX) { x0 = a; x1 = a + RampW; z0 = r0; z1 = r1; } else { z0 = a; z1 = a + RampW; x0 = r0; x1 = r1; }
            if (x0 < 0 || z0 < 0 || x1 > p.SizeX || z1 > p.SizeZ) return false;
            for (int z = z0; z < z1; z += 8)
                for (int x = x0; x < x1; x += 8)
                    if (!RampCell(p, x, z)) return false;
            for (int k = 0; k < RampW; k += 8)
                if (!RampCell(p, leg.AlongX ? a + k : land, leg.AlongX ? land : a + k)) return false;   // lands on the arterial
            foreach (var r in p.Net.Runs()) if (r.Overlaps(x0 - 8, z0 - 8, x1 + 8, z1 + 8) && r.Line != leg.Id) return false;
            var net = p.Net;
            var ramp = net.Line(leg.Name + " ramp", NetKind.Ramp, !leg.AlongX, side < 0 ? r1 : r0);
            Graded(ramp, x0, z0, x1, z1, side < 0 ? 0 : Cruise, side < 0 ? Cruise : 0, !leg.AlongX, true);
            int mid = a + RampW / 2;
            int j = leg.AlongX ? net.Node(NodeKind.Junction, mid, Cruise, side < 0 ? c0 : c1) : net.Node(NodeKind.Junction, side < 0 ? c0 : c1, Cruise, mid);
            int g = leg.AlongX ? net.Node(NodeKind.Landing, mid, 0, side < 0 ? r0 : r1) : net.Node(NodeKind.Landing, side < 0 ? r0 : r1, 0, mid);
            net.Insert(leg, j);
            ramp.Nodes.Add(j); ramp.Nodes.Add(g);
            net.Links.Add((g, net.Ground));
            return true;
        }

        static bool RampCell(MetroPlan p, int x, int z)
        {
            if (!p.InCity(x, z)) return false;
            int i = p.CellIndex(x, z);
            return p.Kind[i] == (byte)CellKind.Street && p.Reserve[i] != MetroPlan.RHighway;
        }

        // ---- boxes (after the lots and details): decks, rails, lamps, pillars ----

        public static void Build(MetroPlan p)
        {
            var net = p.Net; if (net.Lines.Count == 0) return;
            var rng = new Rng(unchecked(p.Seed * 1000003 + HighwayId + 17));
            var B = p.Boxes;
            foreach (var l in net.Lines)
                foreach (var r in l.Runs)
                {
                    bool el = l.Kind == NetKind.El || l.Kind == NetKind.Depot;
                    byte body = el ? Ink.Deck : Ink.Slate, deckTop = el ? Ink.Deck : Ink.Pave;
                    for (int k = 0, n = r.Flat ? 1 : r.Cells; k < n; k++)
                    {
                        Slice(r, k, r.Flat, out int x0, out int z0, out int x1, out int z1);
                        int top = r.TopAt(k);
                        if (top <= 0) continue;
                        int bottom = r.Solid ? 0 : top - 4;
                        if (top - 1 > bottom) B.Add(new Box(x0, bottom, z0, x1, top - 1, z1, body, true));
                        B.Add(new Box(x0, top - 1, z0, x1, top, z1, deckTop, true) { Nav = true });
                    }
                    if (l.Kind == NetKind.El && r.Flat && !r.Station) MetroRail.Tracks(p, r);
                    if (l.Kind == NetKind.Highway && r.Flat)
                    {
                        // a dashed centre stripe and GovRed lamps on one rail every 48 m: the government's empty road
                        int a0 = r.AlongX ? r.X0 : r.Z0, a1 = r.AlongX ? r.X1 : r.Z1, cm = r.AlongX ? (r.Z0 + r.Z1) / 2 : (r.X0 + r.X1) / 2, y = r.YA;
                        for (int a = a0 + 4; a + 8 <= a1; a += 16)
                            B.Add(r.AlongX ? new Box(a, y - 1, cm - 1, a + 8, y, cm + 1, Ink.Lane) : new Box(cm - 1, y - 1, a, cm + 1, y, a + 8, Ink.Lane));
                        int side = r.AlongX ? r.Z0 : r.X0;
                        for (int a = a0 + 24; a + 2 <= a1; a += 48)
                        {
                            B.Add(r.AlongX ? new Box(a, y, side, a + 2, y + 6, side + 2, Ink.Slate) : new Box(side, y, a, side + 2, y + 6, a + 2, Ink.Slate));
                            B.Add(r.AlongX ? new Box(a, y + 6, side, a + 2, y + 8, side + 2, MetroInk.GovRed) : new Box(side, y + 6, a, side + 2, y + 8, a + 2, MetroInk.GovRed));
                        }
                    }
                    Rails(p, l, r);
                    if (!r.Solid && !(l.Kind == NetKind.El && r.Station)) Pillars(p, l, r, ref rng);
                }
        }

        // Footprint of cell k of a run (or the whole run when whole).
        static void Slice(Run r, int k, bool whole, out int x0, out int z0, out int x1, out int z1)
        {
            x0 = r.X0; z0 = r.Z0; x1 = r.X1; z1 = r.Z1;
            if (whole) return;
            if (r.AlongX) { x0 = r.X0 + r.Step * k; x1 = x0 + r.Step; } else { z0 = r.Z0 + r.Step * k; z1 = z0 + r.Step; }
        }

        // 2 m parapets on both long sides, broken where another deck joins at about the same height.
        static void Rails(MetroPlan p, NetLine l, Run r)
        {
            var spans = new List<Span>();
            for (int s = 0; s < 2; s++)
            {
                int start = -1, startTop = 0;
                for (int k = 0; k <= r.Cells; k++)
                {
                    bool on = false; int top = 0, a = 0;
                    if (k < r.Cells)
                    {
                        top = r.TopAt(k); a = (r.AlongX ? r.X0 : r.Z0) + r.Step * k + r.Step / 2;
                        int c = s == 0 ? (r.AlongX ? r.Z0 : r.X0) - 4 : (r.AlongX ? r.Z1 : r.X1) + 4;
                        int ox = r.AlongX ? a : c, oz = r.AlongX ? c : a;
                        on = top > 4 && !Joined(p, l, ox, oz, top, spans);
                    }
                    if (on && start >= 0 && (r.Flat || top == startTop)) continue;
                    if (start >= 0)
                    {
                        int e = (r.AlongX ? r.X0 : r.Z0) + r.Step * k, c0 = s == 0 ? (r.AlongX ? r.Z0 : r.X0) : (r.AlongX ? r.Z1 : r.X1) - 2;
                        p.Boxes.Add(r.AlongX ? new Box(start, startTop, c0, e, startTop + 2, c0 + 2, Ink.Rail) : new Box(c0, startTop, start, c0 + 2, startTop + 2, e, Ink.Rail));
                        start = -1;
                    }
                    if (on) { start = (r.AlongX ? r.X0 : r.Z0) + r.Step * k; startTop = top; }
                }
            }
        }

        static bool Joined(MetroPlan p, NetLine l, int x, int z, int top, List<Span> spans)
        {
            foreach (var o in p.Net.Runs())
                if (o.Line != l.Id && o.Contains(x, z) && System.Math.Abs(o.Top(x, z) - top) <= 4) return true;
            var ic = p.InterchangeAt(x, z);
            if (ic != null)
            {
                spans.Clear(); ic.Spans(2 * x, 2 * z, spans);
                foreach (var s in spans) if (System.Math.Abs(s.Top - top) <= 4) return true;
            }
            return false;
        }

        // 8 x 8 m pillars on the centre line every 48 to 64 m, only over open street (never on the avenue floor,
        // the plaza, the interchange ground or a lot).
        static void Pillars(MetroPlan p, NetLine l, Run r, ref Rng rng)
        {
            int w = l.Kind == NetKind.El || l.Kind == NetKind.Depot ? 4 : 8;
            int a0 = r.AlongX ? r.X0 : r.Z0, a1 = r.AlongX ? r.X1 : r.Z1, cm = r.AlongX ? (r.Z0 + r.Z1) / 2 : (r.X0 + r.X1) / 2;
            for (int a = a0 + 24; a + 8 <= a1; a += w == 4 ? 48 : 48 + 8 * rng.Range(0, 3))
            {
                int x = r.AlongX ? a + 4 : cm, z = r.AlongX ? cm : a + 4;
                if (!p.InCity(x, z)) continue;
                var kind = (CellKind)p.Kind[p.CellIndex(x, z)];
                if (p.Alleys.Contains(p.CellIndex(x, z))) continue;   // alleys keep their mech headroom
                bool rail = l.Kind == NetKind.El || l.Kind == NetKind.Depot;
                if (kind != CellKind.Street && kind != CellKind.Park && !(rail && (kind == CellKind.Lot || kind == CellKind.Avenue))) continue;
                int top = r.Top(x, z) - 4;
                if (top < 4) continue;
                p.Boxes.Add(new Box(x - w / 2, 0, z - w / 2, x + w / 2, top, z + w / 2, Ink.Pillar, true));
                if (w == 4)   // a cross beam under the El deck
                    p.Boxes.Add(r.AlongX ? new Box(x - 2, top - 2, r.Z0, x + 2, top, r.Z1, Ink.Pillar, true) : new Box(r.X0, top - 2, z - 2, r.X1, top, z + 2, Ink.Pillar, true));
            }
        }
    }
}
