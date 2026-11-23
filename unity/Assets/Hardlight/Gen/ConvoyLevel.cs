using System;
using System.Collections.Generic;

namespace Hardlight.Gen
{
    // One cover block beside the Convoy's lane (GDD-D178 (6)): its footprint, the route metres of its centre (straight legs from the depot), the side
    // (+1 left of travel, -1 right), and whether the scan skipped a window before it (a blocked or excluded stretch, so the gap before it may pass CoverHi).
    public struct ConvoyCover
    {
        public Rect2 Area; public int RouteM, Side; public bool AfterSkip, Plaza;
    }

    // The Convoy level (GDD-D178, plan design/plans/2026-11-23-convoy-fun-rounds.md round 1b): the furnace gate's covered bay, the dock's walled bay with
    // two gates and a crane deck, and cover every 60 to 80 m along the route, as voxels. Fixed geometry from the profile, no draws: it runs after the
    // layout and before the mission layout, so posts and ambush pockets see it. DistrictProfile.ConvoyLevelParts picks the parts (bay 1, dock 2, cover 4).
    public static class ConvoyLevel
    {
        public const int Bay = 1, DockParts = 2, CoverParts = 4;

        public static void Build(FoundryLevel f, DistrictProfile p)
        {
            var g = f.Level.Grid; int v = (int)g.VoxPerM;
            void Box(int x, int y, int z, int w, int h, int d, byte c, int part)
            {
                if (w <= 0 || h <= 0 || d <= 0) return;
                g.FillBox(x * v, 1 + y * v, z * v, (x + w) * v, 1 + (y + h) * v, (z + d) * v, c);
                f.ConvoyBoxes.Add(new[] { x, y, z, w, h, d, part });
            }
            int parts = p.ConvoyLevelParts;
            if ((parts & Bay) != 0) BuildBay(p, Box);
            if ((parts & DockParts) != 0) BuildDock(f, p, Box);
            if ((parts & CoverParts) != 0) BuildCover(f, p, g, v, Box);
        }

        delegate void BoxFn(int x, int y, int z, int w, int h, int d, byte c, int part);

        // The furnace gate's covered bay: a roof deck over the truck spot BayLen along the route, its bottom at Headroom + 1 (the street's air stays
        // clear), on posts outside the lane band; an 8 m shed wall BayWallOff off the centreline on the side away from the console, under the roof.
        static void BuildBay(DistrictProfile p, BoxFn Box)
        {
            int s = Array.IndexOf(p.StopKinds, StopKind.CraneGate); if (s < 0) return;
            int tx = p.TruckAt[s][0], tz = p.TruckAt[s][1], half = p.BayLen / 2, lh = p.ConvoyLaneW / 2;
            bool consoleSouth = p.ControlAt[s].Length > 0 && p.ControlAt[s][0][1] < tz;
            int x0 = tx - half, x1 = tx + half;
            int wallZ = consoleSouth ? tz + p.BayWallOff : tz - p.BayWallOff - p.BayPost;   // the wall's first cell
            int postZ = consoleSouth ? tz - lh - p.BayPost : tz + lh;                          // the open side's posts, just off the lane band
            int z0 = Math.Min(wallZ, postZ), z1 = Math.Max(wallZ, postZ) + p.BayPost;
            int top = p.Headroom;   // Box y is metres above the floor: the roof's underside sits at Headroom + 1, as the tunnel's
            Box(x0, top, z0, x1 - x0, p.BayRoofT, z1 - z0, Ink.Slate, Bay);
            Box(x0, 0, wallZ, x1 - x0, p.BayWallH, p.BayPost, Ink.Rust, Bay);
            foreach (int px in new[] { x0, x1 - p.BayPost })
            {
                Box(px, 0, postZ, p.BayPost, top, p.BayPost, Ink.Rust, Bay);
                Box(px, p.BayWallH, wallZ, p.BayPost, top - p.BayWallH, p.BayPost, Ink.Rust, Bay);
            }
        }

        // The dock's walled bay: DockWallH walls round Dock with a DockGateW gate in the west and east walls on the route's line (z of the truck spot),
        // and a crane deck over the truck spot, its top at DeckTop, on four GantryLeg legs outside the lane band.
        static void BuildDock(FoundryLevel f, DistrictProfile p, BoxFn Box)
        {
            var d = p.Dock; int t = p.DockWallT, h = p.DockWallH;
            int last = p.TruckAt.Length - 1, tx = p.TruckAt[last][0], tz = p.TruckAt[last][1];
            int g0 = tz - p.DockGateW / 2, g1 = g0 + p.DockGateW;
            Box(d.X0, 0, d.Z0, d.W, h, t, Ink.Rust, DockParts);
            Box(d.X0, 0, d.Z1 - t, d.W, h, t, Ink.Rust, DockParts);
            foreach (int wx in new[] { d.X0, d.X1 - t })
            {
                Box(wx, 0, d.Z0 + t, t, h, g0 - d.Z0 - t, Ink.Rust, DockParts);
                Box(wx, 0, g1, t, h, d.Z1 - t - g1, Ink.Rust, DockParts);
            }
            f.DockGates = new[] { new Rect2(d.X0, g0, d.X0 + t, g1), new Rect2(d.X1 - t, g0, d.X1, g1) };
            int lg = p.GantryLeg, dt = p.GantryDeckT, dx0 = tx - p.DeckHalfX, dx1 = tx + p.DeckHalfX, dz0 = tz - p.DeckHalfZ, dz1 = tz + p.DeckHalfZ;
            Box(dx0, p.DeckTop - dt, dz0, dx1 - dx0, dt, dz1 - dz0, Ink.Deck, DockParts);
            foreach (int lx in new[] { dx0, dx1 - lg })
                foreach (int lz in new[] { dz0, dz1 - lg })
                    Box(lx, 0, lz, lg, p.DeckTop - dt, lg, Ink.Ochre, DockParts);
            f.DeckSpot = new[] { tx, p.DeckTop, tz };
        }

        // Route cover: from the depot along the route (straight legs), a block every CoverEvery m (CoverLo to CoverHi when that spot is blocked or
        // excluded), alternating sides, CoverIn m from the centreline's lane edge, never within FilletR of a corner, on a worked stop's plaza, the rail band or
        // the barricade's clear band. Then the profile's fixed plaza blocks (the furnace bay's mouth, checkpoint 2's plaza).
        static void BuildCover(FoundryLevel f, DistrictProfile p, VoxelGrid g, int v, BoxFn Box)
        {
            var A = p.ConvoyRoute; var rail = FoundryGen.RailBand(p);
            var bp = FoundryGen.PointAt(A, FoundryGen.ArcMm(A, p.TruckAt[p.BarricadeStop][0], p.TruckAt[p.BarricadeStop][1], p.FilletR) + 1000L * p.BarricadeAt, p.FilletR);
            var barClear = new Rect2(bp[0], bp[1], bp[0] + 1, bp[1] + 1).Grow(p.BarricadeClear);
            int half = p.CoverLen / 2;
            bool Free(Rect2 r)
            {
                if (!r.Inside(p.L, p.D) || r.Overlaps(barClear)) return false;
                for (int i = 0; i < p.StopPlaza.Length; i++)   // a worked stop's plaza (the skipped stops' spots are road: GDD-D161)
                {
                    var k = p.StopKinds[i];
                    if (k == StopKind.PlateStore || k == StopKind.Refuel || k == StopKind.SlagSpill || k == StopKind.QuayGate) continue;
                    if (p.StopPlaza[i].Overlaps(r)) return false;
                }
                foreach (var rb in rail) if (rb.Overlaps(r)) return false;
                for (int z = r.Z0; z < r.Z1; z++)
                    for (int x = r.X0; x < r.X1; x++)
                    {
                        if (g.Get(x * v, 0, z * v) == 0) return false;
                        for (int y = 1; y <= p.CoverH * v + 1; y++) if (g.Get(x * v, y, z * v) != 0) return false;
                    }
                return true;
            }
            // the block at straight route metre m (null when m is off every usable stretch)
            Rect2? At(int m, int side)
            {
                int run = 0;
                for (int k = 0; k + 1 < A.Length; k++)
                {
                    int ax = A[k][0], az = A[k][1], bx = A[k + 1][0], bz = A[k + 1][1];
                    int len = Math.Abs(bx - ax) + Math.Abs(bz - az);
                    if (m < run + len)
                    {
                        int u = m - run, lo = k > 0 ? p.FilletR : 0, hi = k + 2 < A.Length ? len - p.FilletR : len;
                        if (u - half < lo || u + half > hi) return null;
                        int sx = Math.Sign(bx - ax), sz = Math.Sign(bz - az);
                        int lx = -sz, lz = sx;   // left of travel
                        int s = side * (lx != 0 ? lx : lz);   // +1: the block on the axis's + side
                        int off0 = s > 0 ? p.CoverIn : -p.CoverIn - p.CoverT;
                        if (sx != 0) { int cx = ax + sx * u; return new Rect2(cx - half, az + off0, cx + half, az + off0 + p.CoverT); }
                        int cz = az + sz * u; return new Rect2(ax + off0, cz - half, ax + off0 + p.CoverT, cz + half);
                    }
                    run += len;
                }
                return null;
            }
            int total = 0; for (int k = 0; k + 1 < A.Length; k++) total += Math.Abs(A[k + 1][0] - A[k][0]) + Math.Abs(A[k + 1][1] - A[k][1]);
            int prev = 0, sideN = 1; bool skipped = false;
            int[] tries = { 0, -2, 2, -4, 4, -6, 6, -8, 8, -10, 10 };
            while (prev + p.CoverLo < total)
            {
                int want = prev + p.CoverEvery; bool placed = false;
                foreach (int dm in tries)
                {
                    int m = want + dm; if (m - prev < p.CoverLo || m - prev > p.CoverHi) continue;
                    foreach (int sd in new[] { sideN, -sideN })
                    {
                        var r = At(m, sd);
                        if (r == null || !Free(r.Value)) continue;
                        Box(r.Value.X0, 0, r.Value.Z0, r.Value.W, p.CoverH, r.Value.D, Ink.Rust, CoverParts);
                        f.Cover.Add(new ConvoyCover { Area = r.Value, RouteM = m, Side = sd, AfterSkip = skipped });
                        prev = m; sideN = -sd; skipped = false; placed = true; break;
                    }
                    if (placed) break;
                }
                if (!placed) { prev = want; skipped = true; }
            }
            foreach (var r in p.ConvoyPlazaCover)
            {
                bool clear = true;
                for (int z = r.Z0; z < r.Z1 && clear; z++) for (int x = r.X0; x < r.X1 && clear; x++) for (int y = 1; y <= p.CoverH * v + 1; y++) if (g.Get(x * v, y, z * v) != 0) { clear = false; break; }
                if (!clear) continue;
                Box(r.X0, 0, r.Z0, r.W, p.CoverH, r.D, Ink.Ochre, CoverParts);
                f.Cover.Add(new ConvoyCover { Area = r, RouteM = -1, Side = 0, Plaza = true });
            }
        }

        /// <summary>True when (x, z) lies under any box the Convoy level built (the gen tests' street and plaza rules leave these columns out).</summary>
        public static bool Covers(FoundryLevel f, int x, int z)
        {
            foreach (var b in f.ConvoyBoxes) if (x >= b[0] && x < b[0] + b[3] && z >= b[2] && z < b[2] + b[5]) return true;
            return false;
        }
    }
}
