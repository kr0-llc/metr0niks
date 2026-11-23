using System;
using System.Collections.Generic;

namespace Hardlight.Gen
{
    // Undercity pass C (BOARD "Undercity pass C: plan"; city-planning s14): the slum (x < AvA - 4) as whole kit buildings on the Undercity's own
    // stream. Each lot is one UcKitShape stamped from its Runs under a rot that turns its Front to its street (or alley); the kit mesh is its view.
    //
    //   Cross    two 20 m north-south cross streets (about x 84 to 92 and 184 to 196), so the blocks are 70 to 100 m by a row.
    //   Strips   each half-row holds a front strip (flush to its street, or 8 m off a map edge) and, where the half is deep enough, a back strip
    //            flush to the row's middle facing an east-west alley of 8 m or more. Along a strip: clusters of 2 to 5 buildings flush (party
    //            walls), then an 8 m alley, a 12 to 16 m yard or a 16 to 24 m empty lot. A remainder under 8 m at a strip's end is a low filler
    //            block, never a slot.
    //   Variety  never the same piece twice within 32 m along a strip nor beside itself; the least used piece first.
    //   Heights  band 1 (x < SlumMid) 24 m or lower; band 2 up to 40 m; within 32 m of the kerb 16 m or lower, so the overpass reads.
    //   Kerb     the avenue's kerb lots stay pass B's 8 m State lots (EX-6: the band-2 vault faces).
    //   Market   a 48 x 48 m square on the spine at the second cross street; the market hall (Hero_Stack_Megablock) faces it.
    //   Walled   the walled block: two Kowloon_Hero_Walled_Block back to back in one band-2 row (if the table has the shape).
    // Integer maths only.
    public static partial class UndercityGen
    {
        public const int EdgeMargin = 8, WestMargin = 16, Alley = 8, MinYard = 12, MarketW = 48;

        /// <summary>The band 1 / band 2 split (RaidLevel.SlumMid) for an avenue at avA.</summary>
        public static int SlumMidOf(int avA) => avA / 2;

        /// <summary>Stamps a kit shape with its rotated footprint's low corner at (x, z), standing at y, and records it as a Kit lot (u may be null).</summary>
        public static UcLot StampKit(UndercityLayout u, VoxelGrid g, int v, UcKitShape s, int x, int y, int z, int rot, int band, int row = -1, int half = 0, int face = -1)
        {
            s.Stamp(g, v, x, y, z, rot);
            int w = s.WX(rot), d = s.WZ(rot);
            var l = new UcLot
            {
                Kind = UcLotKind.Kit, Row = row, Half = half, X = x, Z = z, W = w, D = d, Shape = s.Id, Rot = rot, Y = y,
                KX = x, KZ = z, KW = w, KD = d, Band = band, Roof = y + s.H, Top = y + s.H, CrownX = x + w / 2, CrownZ = z + d / 2,
                Faces = face >= 0 ? 1 << face : 0,
            };
            u?.Lots.Add(l);
            return l;
        }

        sealed class KitBuilder
        {
            readonly VoxelGrid G; readonly int v; readonly Tune T; Rng R;
            UndercityLayout U; int E, Dm, mid1;
            readonly Dictionary<int, int> used = new Dictionary<int, int>();
            readonly List<UcKitShape> pool = new List<UcKitShape>();
            UcKitShape tower; int towers;
            readonly List<int[]> blocked = new List<int[]>();   // x, z, w, d: no strip building may overlap (the market, the walled block)

            public KitBuilder(VoxelGrid g, int v, int seed, Tune t) { G = g; this.v = v; T = t; R = new Rng(seed ^ Stream); }

            int Range(int lo, int hiEx) => R.Range(lo, hiEx);
            bool Pct(int p) => R.Range(0, 100) < p;
            int Lat(int lo, int hi) => Lattice * Range(lo / Lattice, hi / Lattice + 1);
            void Box(int x, int y, int z, int w, int h, int d, byte c)
            {
                if (w <= 0 || h <= 0 || d <= 0) return;
                G.FillBox(x * v, 1 + y * v, z * v, (x + w) * v, 1 + (y + h) * v, (z + d) * v, c);
                U.Prims.Add(new[] { x, y, z, w, h, d, c });
            }

            public UndercityLayout Run(List<int[]> rows, int[] streets, int insertSt, int avA, int spine)
            {
                E = avA - KerbW; Dm = G.D / v; mid1 = SlumMidOf(avA);
                U = new UndercityLayout { Stream = Stream, AvA = avA, Kerb = E, InsertSt = insertSt, Streets = streets, Kit = true };
                foreach (var r in rows) U.Rows.Add(new[] { r[0], r[1] });
                foreach (var s in UcKitShapes.All)
                {
                    if (s.Key.IndexOf("Hospital", StringComparison.Ordinal) >= 0 || s.Key.IndexOf("Hero_Stack", StringComparison.Ordinal) >= 0) continue;
                    if (s.Role == UcKitRole.Tower) { tower = tower ?? s; continue; }
                    if ((s.Role == UcKitRole.Shanty || s.Role == UcKitRole.Tenement) && Math.Min(s.W, s.D) <= 18 && Math.Max(s.W, s.D) <= 28) pool.Add(s);
                }
                if (tower != null) pool.Add(tower);

                // the cross streets and the segments between them
                int c1 = Lat(84, 92), c2 = Lat(184, 196), kw = Lat(16, 24), ke = E - kw;
                var segs = new List<int[]> { new[] { WestMargin, c1 } };
                U.Cross.Add(new[] { c1, RaidGen.St });
                if (c2 + RaidGen.St + 40 <= ke) { U.Cross.Add(new[] { c2, RaidGen.St }); segs.Add(new[] { c1 + RaidGen.St, c2 }); segs.Add(new[] { c2 + RaidGen.St, ke }); }
                else segs.Add(new[] { c1 + RaidGen.St, ke });

                // the market square on the spine at the second cross street, and its hall
                if (spine >= 0 && U.Cross.Count > 1)
                {
                    int mx = c2 + RaidGen.St / 2 - MarketW / 2, mz = spine + RaidGen.St / 2 - MarketW / 2;
                    U.Market = new[] { mx, mz, MarketW, MarketW };
                    blocked.Add(U.Market);
                    U.Yards.Add(new[] { mx, mz, MarketW, MarketW });
                    var hall = UcKitShapes.Find("Hero_Stack_Megablock");
                    if (hall != null)
                    {
                        // east of the square across its edge, facing west into it, on the spine's near half
                        int rot = hall.RotFacing(1), w = hall.WX(rot), d = hall.WZ(rot), hx = mx + MarketW, hz = spine + RaidGen.St + 2;
                        if (hx + w <= ke && hz + d <= Dm - EdgeMargin)
                        {
                            StampKit(U, G, v, hall, hx, 0, hz, rot, 2, RowOf(rows, hz), 0, 1);
                            blocked.Add(new[] { hx, hz, w, d });
                            Use(hall);
                        }
                    }
                }

                // the walled block: two pieces back to back in a band-2 row not beside the insertion street
                var walled = UcKitShapes.OfRole(UcKitRole.Walled);
                if (walled.Count > 0)
                {
                    int si = Array.IndexOf(streets, insertSt);
                    var cand = new List<int>();
                    for (int r = 1; r < rows.Count - 1; r++) if (r != si && r != si + 1) cand.Add(r);
                    if (cand.Count > 0)
                    {
                        int wr = cand[Range(0, cand.Count)], z0 = rows[wr][0], z1 = rows[wr][1], mid = (z0 + z1) >> 1;
                        var s = walled[0]; int seg = segs.Count - 1, x = segs[seg][0];
                        int rl = s.RotFacing(3), rh = s.RotFacing(2);
                        if (s.WX(rl) + MinYard <= segs[seg][1] - x && s.WZ(rl) <= mid - z0 && s.WZ(rh) <= z1 - mid)
                        {
                            StampKit(U, G, v, s, x, 0, z0, rl, 2, wr, -1, 3);
                            StampKit(U, G, v, s, x, 0, z1 - s.WZ(rh), rh, 2, wr, 1, 2);
                            blocked.Add(new[] { x, z0, Math.Max(s.WX(rl), s.WX(rh)), z1 - z0 });
                            Use(s); Use(s);
                        }
                    }
                }

                for (int r = 0; r < rows.Count; r++)
                {
                    int z0 = rows[r][0], z1 = rows[r][1], mid = (z0 + z1) >> 1;
                    bool edgeLo = z0 == 0, edgeHi = z1 >= Dm;
                    // low half: its street (or the map edge) at z0, fronts face -z; high half: at z1, fronts face +z
                    HalfRow(r, -1, edgeLo ? z0 + EdgeMargin : z0, mid, !edgeLo, segs);
                    HalfRow(r, 1, edgeHi ? z1 - EdgeMargin : z1, mid, !edgeHi, segs);
                    KerbLot(r, -1, ke, z0, mid - z0, kw);
                    KerbLot(r, 1, ke, mid, z1 - mid, kw);
                }
                return U;
            }

            static int RowOf(List<int[]> rows, int z) { for (int i = 0; i < rows.Count; i++) if (z >= rows[i][0] && z < rows[i][1]) return i; return -1; }

            void Use(UcKitShape s) { used.TryGetValue(s.Id, out int n); used[s.Id] = n + 1; }
            int Uses(UcKitShape s) { used.TryGetValue(s.Id, out int n); return n; }

            // One half-row: the front strip flush to its street line zf, then the back strip flush to the row's middle where there is room.
            void HalfRow(int row, int half, int zf, int mid, bool street, List<int[]> segs)
            {
                int dh = Math.Abs(mid - zf), face = half < 0 ? 3 : 2;
                var front = new List<int[]>();   // x0, x1, depth of the front strip's buildings
                foreach (var sg in segs) Strip(row, half, face, zf, dh, sg[0], sg[1], true, street, null, front);
                foreach (var sg in segs) Strip(row, half, face, mid, dh, sg[0], sg[1], false, false, front, null);
            }

            // The free x intervals of [xs, xe) at the z range a strip's buildings could take (the blocked rects cut them).
            List<int[]> Free(int xs, int xe, int za, int zb)
            {
                var cuts = new List<int[]>();
                foreach (var b in blocked) if (b[1] < zb && za < b[1] + b[3] && b[0] < xe && xs < b[0] + b[2]) cuts.Add(new[] { b[0], b[0] + b[2] });
                cuts.Sort((a, b) => a[0].CompareTo(b[0]));
                var free = new List<int[]>(); int x = xs;
                foreach (var c in cuts)
                {
                    int e = Math.Min(c[0] - MinYard, xe);   // a yard's room beside a blocked rect
                    if (e > x) free.Add(new[] { x, e });
                    x = Math.Max(x, c[1] + MinYard);
                }
                if (xe > x) free.Add(new[] { x, xe });
                return free;
            }

            int MaxH(int x, int w) => x + w > E - 32 ? 16 : x + w / 2 < mid1 ? 24 : 40;

            void Strip(int row, int half, int face, int line, int dh, int xs, int xe, bool isFront, bool street, List<int[]> front, List<int[]> outFront)
            {
                int za = half < 0 ? line : line - dh, zb = half < 0 ? line + dh : line;   // the half's z range
                if (!isFront) { za = half < 0 ? line - dh : line; zb = half < 0 ? line : line + dh; }
                foreach (var iv in Free(xs, xe, Math.Min(za, zb), Math.Max(za, zb)))
                    Pack(row, half, face, line, dh, iv[0], iv[1], isFront, street, front, outFront);
            }

            int FrontDepth(List<int[]> front, int x0, int x1)
            {
                int d = 0;
                foreach (var f in front) if (f[0] < x1 && x0 < f[1]) d = Math.Max(d, f[2]);
                return d;
            }

            void Pack(int row, int half, int face, int line, int dh, int xs, int xe, bool isFront, bool street, List<int[]> front, List<int[]> outFront)
            {
                int x = xs, left = Range(T.KitClusterLo, T.KitClusterHi + 1), minW = int.MaxValue, prevId = -1, prevH = 0, prevD = 0;
                foreach (var s in pool) minW = Math.Min(minW, Math.Min(s.W, s.D));
                var recent = new List<int[]>();   // x1, id
                var cands = new List<UcKitShape>();
                while (true)
                {
                    int rem = xe - x;
                    if (rem < minW) { Filler(x, rem < Alley ? rem : 0, line, half, isFront, prevH, prevD); break; }
                    if (left == 0)
                    {
                        int gap = Pct(T.KitEmptyPct) ? Lat(16, 24) : Pct(T.KitAlleyPct) ? Alley : Lat(MinYard, 16);
                        if (rem - gap < minW) { Filler(x, rem < Alley ? rem : 0, line, half, isFront, prevH, prevD); break; }
                        if (gap >= 16) U.Yards.Add(new[] { x, Math.Min(line, line + half * -dh), gap, dh });
                        x += gap; left = Range(T.KitClusterLo, T.KitClusterHi + 1); prevId = -1; continue;
                    }
                    for (int pass = 0; pass < 2; pass++)
                    {
                        cands.Clear();
                        foreach (var s in pool)
                        {
                            int rot = s.RotFacing(face), w = s.WX(rot), d = s.WZ(rot);
                            if (w > rem || s.Id == prevId || s.H > MaxH(x, w)) continue;
                            int room = isFront ? dh : dh - Alley - FrontDepth(front, x, x + w);
                            if (d > room) continue;
                            if (s == tower && (towers >= 2 || !isFront || x + w / 2 < mid1)) continue;
                            bool near = false;
                            foreach (var q in recent) if (q[1] == s.Id && x - q[0] < 32) near = true;
                            if (near) continue;
                            int after = rem - w;
                            if (pass == 0 && after > 0 && after < minW && after < Alley) continue;   // would leave a slot: try another piece first
                            cands.Add(s);
                        }
                        if (cands.Count > 0) break;
                    }
                    if (cands.Count == 0)
                    {
                        // nothing fits here: step past one lattice cell (a yard grows) or end the strip
                        if (rem >= Alley + minW) { x += Lattice; left = Math.Max(left, 1); continue; }
                        Filler(x, rem < Alley ? rem : 0, line, half, isFront, prevH, prevD); break;
                    }
                    int lo = int.MaxValue;
                    foreach (var s in cands) lo = Math.Min(lo, Uses(s));
                    int k = 0;
                    for (int q = 0; q < cands.Count; q++) if (Uses(cands[q]) <= lo + 1) cands[k++] = cands[q];
                    cands.RemoveRange(k, cands.Count - k);
                    var pick = cands[Range(0, cands.Count)];
                    int pr = pick.RotFacing(face), pw = pick.WX(pr), pd = pick.WZ(pr);
                    int z = isFront ? (half < 0 ? line : line - pd) : (half < 0 ? line - pd : line);
                    var l = StampKit(U, G, v, pick, x, 0, z, pr, x + pw / 2 < mid1 ? 1 : 2, row, half, face);
                    if (isFront && street) l.StreetFaces = 1 << face;
                    if (pick == tower) towers++;
                    Use(pick);
                    outFront?.Add(new[] { x, x + pw, pd });
                    recent.Add(new[] { x + pw, pick.Id });
                    prevId = pick.Id; prevH = pick.H; prevD = pd;
                    x += pw; left--;
                }
            }

            // A remainder under 8 m at a strip's end: a low shed as deep as the last building, so no mech-sized slot is left.
            void Filler(int x, int w, int line, int half, bool isFront, int h, int d)
            {
                if (w <= 0 || d <= 0 || h <= 0) return;
                int z = isFront ? (half < 0 ? line : line - d) : (half < 0 ? line - d : line);
                Box(x, 0, z, w, Math.Min(h, 8), d, Ink.Ochre);
            }

            // The avenue kerb's lot (EX-6): an 8 m State base and at most 20 m, as pass B.
            void KerbLot(int row, int half, int x, int z, int d, int w)
            {
                var l = new UcLot { Kind = UcLotKind.Kerb, Row = row, Half = half, X = x, Z = z, W = w, D = d, Base = 8, Band = 2 };
                l.BaseInk = Pct(50) ? Ink.Slate : Ink.Stone;
                l.WallInk = Pct(50) ? Ink.Cream : Ink.Slate; if (l.WallInk == l.BaseInk) l.WallInk = Ink.Cream;
                l.RoofInk = Ink.Slate;
                l.Floors = Math.Max(1, (T.HKerb - l.Base - 2) / 3 - Range(0, 2));
                l.Roof = l.Base + 3 * l.Floors + 1; l.Top = l.Roof + 1;
                Box(l.X, 0, l.Z, l.W, l.Base, l.D, l.BaseInk);
                Box(l.X, l.Base, l.Z, l.W, 3 * l.Floors, l.D, l.WallInk);
                Box(l.X, l.Roof - 1, l.Z, l.W, 1, l.D, l.RoofInk);
                Box(l.X, l.Roof, l.Z, l.W, 1, 1, l.WallInk); Box(l.X, l.Roof, l.Z + l.D - 1, l.W, 1, 1, l.WallInk);
                Box(l.X, l.Roof, l.Z, 1, 1, l.D, l.WallInk); Box(l.X + l.W - 1, l.Roof, l.Z, 1, 1, l.D, l.WallInk);
                l.Faces = 1;   // +x, the avenue
                l.CrownX = l.X + l.W / 2; l.CrownZ = l.Z + l.D / 2;
                U.Lots.Add(l);
            }
        }
    }
}
