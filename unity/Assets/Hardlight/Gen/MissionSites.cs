using System;
using System.Collections.Generic;

namespace Hardlight.Gen
{
    // One Strike site: its compound (X, Z, W, D in metres), what holds it up, where its guards stand, a sniper's perch, and its two
    // ways in: Entry by street, AltEntry by roof (site 3's street way in is the service tunnel; its roof way needs the fallen chimney).
    public struct Site
    {
        public int X, Z, W, D;
        public int SupportChunk;            // the District chunk id of Support, filled when District builds its chunks (-1 until then)
        public int[] Support;               // x, y, z: the gallery leg, the chimney stack's base, the pump house
        public int[][] Posts;               // guard posts (x, y, z), free floor for a mech's footprint
        public int[] Perch;                 // x, y, z of the site's sniper roof, or null (site 1 has none: plan section 16.5)
        public int[] Entry, AltEntry;       // x, y, z
        public bool Anchored;               // true when every redraw failed and the compound fell back to the profile's anchor
        public Rect2 Area => new Rect2(X, Z, X + W, Z + D);
    }

    // What a Convoy stop asks of the crew (GDD-D132 proposed; build plan slice 4 has one handler per kind).
    public enum StopKind : byte { Depot, Capture, CraneGate, RailCrossing, Fork, PlateStore, Refuel, SlagSpill, QuayGate, Dock, Checkpoint }   // Checkpoint (10, GDD-D178): a held ring, no train; Fork is retired (1b), kept so values never shift

    // One Convoy stop (design/city-planning.md section 12 "Stops"): the truck spot (X, Z: the truck's centre on the route), its
    // control spots (x, y, z) with a ring radius each (0: a console or cache), its plaza, its filleted route arc from the depot on
    // branch A and on branch B (the same before the fork), and guard posts on free floor off the lane.
    public struct Stop
    {
        public StopKind Kind; public string Name;
        public int X, Z;
        public int[][] Controls; public int[] ControlR;
        public Rect2 Plaza;
        public int Arc, ArcB;
        public int[][] Posts;
    }

    // Where every raid of a district happens (TDD-D39). Points are x, y, z in metres.
    public sealed class MissionLayout
    {
        public Site[] Strike;
        public int SitesWanted;             // StrikeSitesAt(alert): 4 at alert 4 and 5, but section 12 draws three compounds (a 4th is open for kr0)
        public int[][] ConvoyRoute;         // branch A, depot truck spot to dock
        public int[][] ConvoyBranchB;       // branch B, the whole way (A's ends, the west road between fork and rejoin)
        public int[] Fork, Rejoin;
        public int ConvoyLen, ConvoyLenB;   // filleted metres, A and B (FoundryGenTests F3 checks them against a float measure)
        public Stop[] Stops;                // depot, the eight stops, dock, in route order
        public int[] Barricade; public int BarricadeArc;   // the lane barricade (x, y, z) and its arc on A
        public int[] Train;                 // the train's centre at the rail crossing (x, y, z); TrainLen long along the spur
        public int[][] Valves;              // the slag spill's three valve posts
        public int[] CraneHook;             // the furnace gate's ladle crane hook (x, deck y, z)
        public int[][] LiftPockets;         // the plate store's lift spawn pockets (x, y, z): two on the ground, one on a hall roof
        public int[][] Ambush;              // ambush pockets: leg, side (+1 left of travel, -1 right), x, y, z, cover (1: a wall or hall beside it); legs 0..8 on A, 9 is B's old fork leg (marks only since GDD-D178)
        public int[] Depot, Dock, Pickup;   // Pickup: the Strike's way out off the run's east end
        public Rect2[] Reserve;             // the uplink raid's key spots no mission spot may take: insertion pad, slag yard disc, yard apron
        public int Tries;                   // site redraws taken in all
        public readonly List<FoundryMark> Marks = new List<FoundryMark>();
    }

    // Places the Convoy and Strike spots on a drawn district, after its layout, on their own stream, in a fixed order: the uplink
    // raid's reserve, the Convoy (both branches, the stops and their posts, then the scripted marks and pockets, which read the grid
    // and draw nothing), depot and dock, the Strike sites in zone order, then the pickup (TDD-D39).
    // A site's compound may move by up to its SiteJitter (0 for the walled sites, whose walls never move); a draw that breaks a rule is redrawn up to MissionTries times, then the
    // compound falls back to the profile's anchor. It edits no voxel, so a mission change never moves a building.
    public static class MissionSites
    {
        // alert: the op's alert (D129: StrikeSitesHigh at StrikeHighAlert and up). FoundryGen.Generate places the alert-2 layout;
        // a raid at another alert calls Place itself (hookup: District has no alert yet).
        public static MissionLayout Place(RaidLevel lv, DistrictProfile p, int seed, int alert = 2)
        {
            var R = new Rng(unchecked(seed * 0x2545F491 + 0x5173));
            var g = lv.Grid;
            var m = new MissionLayout();

            // 1. the uplink raid's reserve
            m.Reserve = new[] { p.InsertPad, FoundryGen.DiscSquare(p), p.YardApron };

            // 2. the Convoy: both branches, the stops, posts, the barricade, train, valves, crane and pockets
            PlaceConvoy(g, p, m, ref R);

            // 3. depot and dock
            m.Depot = new[] { p.Depot.CX, 0, p.Depot.CZ };
            m.Dock = new[] { p.Dock.CX, 0, p.Dock.CZ };
            m.Marks.Add(new FoundryMark(FoundryMarkKind.Depot, m.Depot[0], 0, m.Depot[2]));
            m.Marks.Add(new FoundryMark(FoundryMarkKind.Dock, m.Dock[0], 0, m.Dock[2]));

            // 4. the Strike sites, in zone order
            m.SitesWanted = p.StrikeSitesAt(alert);
            int n = Math.Min(m.SitesWanted, p.SiteAnchors.Length);
            m.Strike = new Site[n];
            var keys = new[] { p.InsertPad, p.Depot, p.Dock, p.Pickup, FoundryGen.DiscSquare(p) };
            for (int i = 0; i < n; i++)
            {
                var a = p.SiteAnchors[i]; int[] sup = SupportOf(p, i);
                Rect2 pick = a; bool anchored = true;
                for (int t = 0; t < p.MissionTries; t++)
                {
                    m.Tries++;
                    int jt = p.SiteJitter[i];
                    var c = a.Shift(R.Range(-jt, jt + 1), R.Range(-jt, jt + 1));
                    if (SiteOk(p, m, i, c, sup, keys)) { pick = c; anchored = false; break; }
                }
                var s = new Site { X = pick.X0, Z = pick.Z0, W = pick.W, D = pick.D, SupportChunk = -1, Support = sup, Anchored = anchored };
                s.Posts = Posts(g, p, pick, ref R);
                s.Perch = i == 0 ? null : i == 1 ? new[] { p.Smelter.CX, p.SmelterH + 1, p.Smelter.CZ } : new[] { p.PumpHouse.CX, p.PumpH, p.PumpHouse.CZ };
                if (i == 0)
                {
                    var plaza = p.StopPlaza[p.SharedGate]; var st = p.Site1Steps[p.Site1Steps.Length - 1];
                    s.Entry = new[] { plaza.CX, 0, plaza.CZ };
                    s.AltEntry = new[] { (p.Site1Steps[0][0] + p.Site1Steps[0][2]) / 2, p.DeckY, (st[1] + st[3]) / 2 };
                }
                else if (i == 1)
                {
                    var yard = p.Zones[3].Area; var st = p.Site2Steps[0];
                    s.Entry = new[] { yard.X1, 0, p.YardGateZ + p.YardGateW / 2 };
                    s.AltEntry = new[] { (st[0] + st[2]) / 2, p.WallH, yard.Z0 + p.WallT / 2 };
                }
                else
                {
                    s.Entry = new[] { p.TunnelPortal[0], 0, p.TunnelPortal[1] };
                    s.AltEntry = new[] { p.PipeRack.X0, p.RackTop, p.PipeRack.CZ };    // the rack, reached over the fallen chimney (it bridges the 44 m the stack falls short)
                }
                m.Strike[i] = s;
                m.Marks.Add(new FoundryMark(FoundryMarkKind.Site, pick.CX, 0, pick.CZ, i));
                // MissionSites owns every Support mark (FoundryGen adds none): the gallery's every leg, else the one support
                if (i == 0) foreach (int lx in p.GalleryLegX) m.Marks.Add(new FoundryMark(FoundryMarkKind.Support, lx + p.LegSize / 2, 0, p.GalleryLegZ + p.LegSize / 2, i));
                else m.Marks.Add(new FoundryMark(FoundryMarkKind.Support, sup[0], sup[1], sup[2], i));
            }

            // 5. the pickup
            m.Pickup = new[] { p.Pickup.CX, 0, p.Pickup.CZ };
            m.Marks.Add(new FoundryMark(FoundryMarkKind.Pickup, m.Pickup[0], 0, m.Pickup[2]));
            return m;
        }

        static int[][] Xyz(int[][] q) { var o = new int[q.Length][]; for (int i = 0; i < q.Length; i++) o[i] = new[] { q[i][0], 0, q[i][1] }; return o; }
        static int Round(long mm) => (int)((mm + 500) / 1000);

        static void PlaceConvoy(VoxelGrid g, DistrictProfile p, MissionLayout m, ref Rng R)
        {
            int[][] A = p.ConvoyRoute, B = FoundryGen.BranchB(p); int fr = p.FilletR;
            m.ConvoyRoute = Xyz(A); m.ConvoyBranchB = Xyz(B);
            m.Fork = new[] { A[p.ForkAt][0], 0, A[p.ForkAt][1] }; m.Rejoin = new[] { A[p.RejoinAt][0], 0, A[p.RejoinAt][1] };
            m.ConvoyLen = Round(FoundryGen.LengthMm(A, fr)); m.ConvoyLenB = Round(FoundryGen.LengthMm(B, fr));

            // the lane band, both branches: posts and ambush pockets stand off it (GDD-D178: the truck takes A only, but B's road stays clear of pockets as before, so the housing fronts on it hold)
            var lane = new bool[p.L * p.D]; int lh = p.ConvoyLaneW / 2 + p.WalkFoot;
            foreach (var q in new[] { A, B })
                for (int k = 0; k + 1 < q.Length; k++)
                {
                    int x0 = Math.Min(q[k][0], q[k + 1][0]) - lh, x1 = Math.Max(q[k][0], q[k + 1][0]) + lh, z0 = Math.Min(q[k][1], q[k + 1][1]) - lh, z1 = Math.Max(q[k][1], q[k + 1][1]) + lh;
                    for (int z = Math.Max(0, z0); z <= Math.Min(p.D - 1, z1); z++) for (int x = Math.Max(0, x0); x <= Math.Min(p.L - 1, x1); x++) lane[z * p.L + x] = true;
                }
            bool OffLane(int x, int z) => x >= 0 && z >= 0 && x < p.L && z < p.D && !lane[z * p.L + x];
            bool InPlaza(int x, int z) { foreach (var pl in p.StopPlaza) if (pl.Contains(x, z)) return true; return false; }

            int n = p.StopKinds.Length, last = n - 1;
            m.Stops = new Stop[n];
            for (int i = 0; i < n; i++)
            {
                int[] t = p.TruckAt[i]; var ctl = p.ControlAt[i];
                var st = new Stop { Kind = p.StopKinds[i], Name = p.StopNames[i], X = t[0], Z = t[1], Plaza = p.StopPlaza[i] };
                st.Arc = Round(FoundryGen.ArcMm(A, t[0], t[1], fr)); st.ArcB = Round(FoundryGen.ArcMm(B, t[0], t[1], fr));
                st.Controls = new int[ctl.Length][]; st.ControlR = new int[ctl.Length];
                for (int c = 0; c < ctl.Length; c++) { st.Controls[c] = new[] { ctl[c][0], 0, ctl[c][1] }; st.ControlR[c] = ctl[c][2]; }
                // guard posts: drawn in the plaza on free floor off the lane, then a fixed scan; none at the depot and dock
                var posts = new List<int[]>(); var pl = st.Plaza; int f = p.WalkFoot;
                bool Ok(int x, int z)
                {
                    if (!OffLane(x, z) || !FoundryGen.FreeSquare(g, x, z, f, p.PostClear)) return false;
                    foreach (var q in posts) { int dx = q[0] - x, dz = q[2] - z; if (dx * dx + dz * dz < p.PostGap * p.PostGap) return false; }
                    return true;
                }
                if (i > 0 && i < last)
                {
                    for (int k = 0; k < p.PostTriesPer * p.StopPosts && posts.Count < p.StopPosts; k++)
                    {
                        int x = R.Range(pl.X0 + f, pl.X1 - f), z = R.Range(pl.Z0 + f, pl.Z1 - f);
                        if (Ok(x, z)) posts.Add(new[] { x, 0, z });
                    }
                    for (int z = pl.Z0 + f; z < pl.Z1 - f && posts.Count < p.StopPosts; z += p.PostScanStep)
                        for (int x = pl.X0 + f; x < pl.X1 - f && posts.Count < p.StopPosts; x += p.PostScanStep)
                            if (Ok(x, z)) posts.Add(new[] { x, 0, z });
                    m.Marks.Add(new FoundryMark(FoundryMarkKind.Gate, t[0], 0, t[1], i));
                }
                st.Posts = posts.ToArray();
                m.Stops[i] = st;
            }

            // the barricade, the train, the valves, the crane hooks
            long bArc = FoundryGen.ArcMm(A, p.TruckAt[p.BarricadeStop][0], p.TruckAt[p.BarricadeStop][1], fr) + 1000L * p.BarricadeAt;
            var bp = FoundryGen.PointAt(A, bArc, fr);
            m.Barricade = new[] { bp[0], 0, bp[1] }; m.BarricadeArc = Round(bArc);
            m.Marks.Add(new FoundryMark(FoundryMarkKind.Barricade, bp[0], 0, bp[1], p.BarricadeStop));
            int ts = Array.IndexOf(p.StopKinds, StopKind.RailCrossing), ss = Array.IndexOf(p.StopKinds, StopKind.SlagSpill);
            int cs = Array.IndexOf(p.StopKinds, StopKind.CraneGate), ps = Array.IndexOf(p.StopKinds, StopKind.PlateStore);
            m.Train = new[] { p.TrainAt[0], 0, p.TrainAt[1] };
            m.Marks.Add(new FoundryMark(FoundryMarkKind.Train, p.TrainAt[0], 0, p.TrainAt[1], ts));
            m.Valves = new int[p.ValveAt.Length][];
            for (int i = 0; i < p.ValveAt.Length; i++) { m.Valves[i] = new[] { p.ValveAt[i][0], 0, p.ValveAt[i][1] }; m.Marks.Add(new FoundryMark(FoundryMarkKind.Valve, p.ValveAt[i][0], 0, p.ValveAt[i][1], ss)); }
            m.CraneHook = new[] { p.CraneHook[0], p.DeckY, p.CraneHook[1] };
            m.Marks.Add(new FoundryMark(FoundryMarkKind.Crane, p.CraneHook[0], p.DeckY, p.CraneHook[1], cs));
            m.Marks.Add(new FoundryMark(FoundryMarkKind.Crane, (p.GantryLegs[0][0] + p.GantryLegs[3][0] + p.GantryLeg) / 2, p.DeckY, (p.GantryLegs[0][1] + p.GantryLegs[3][1] + p.GantryLeg) / 2, ps));
            int rs = Array.IndexOf(p.StopKinds, StopKind.Refuel), cp = Array.IndexOf(p.StopKinds, StopKind.Checkpoint);
            m.Marks.Add(new FoundryMark(FoundryMarkKind.PodPad, p.PodPad.CX, 0, p.PodPad.CZ, rs));
            m.Marks.Add(new FoundryMark(FoundryMarkKind.PodPad, p.PodPadB.CX, 0, p.PodPadB.CZ, cp));   // GDD-D178: B's pad stays a mark on the west road (the housing there keeps its held strip); the sim no longer lays a pod on it

            // the plate store's lift pockets: the ground ones as given, then a hall roof found by a scan south from LiftRoofFrom
            var lp = new List<int[]>();
            foreach (var a in p.LiftPocketAt) lp.Add(new[] { a[0], 0, a[1] });
            int[] roof = RoofSouth(g, p, p.LiftRoofFrom[0], p.LiftRoofFrom[1]);
            if (roof != null) lp.Add(roof);
            m.LiftPockets = lp.ToArray();
            foreach (var q in m.LiftPockets) m.Marks.Add(new FoundryMark(FoundryMarkKind.Pocket, q[0], q[1], q[2], ps));

            // ambush pockets: two a leg, one each side of the lane, on free floor off the lane and out of the plazas, found by a
            // fixed scan from the leg's middle (no draws: the stream stays the posts')
            var amb = new List<int[]>(); int v = (int)g.VoxPerM;
            int fs = Array.IndexOf(p.StopKinds, StopKind.Checkpoint);   // GDD-D178: B's leg (9) is still marked from checkpoint 2's spot (the housing on the west road keeps its held strips); the sim never reads it
            for (int leg = 0; leg <= last; leg++)
            {
                int[][] q; long a0, a1;
                if (leg < last) { q = A; a0 = FoundryGen.ArcMm(A, p.TruckAt[leg][0], p.TruckAt[leg][1], fr); a1 = FoundryGen.ArcMm(A, p.TruckAt[leg + 1][0], p.TruckAt[leg + 1][1], fr); }
                else { q = B; a0 = FoundryGen.ArcMm(B, p.TruckAt[fs][0], p.TruckAt[fs][1], fr); a1 = FoundryGen.ArcMm(B, p.TruckAt[fs + 1][0], p.TruckAt[fs + 1][1], fr); }
                var mid = FoundryGen.PointAt(q, (a0 + a1) / 2, fr);
                int lx = -mid[3], lz = mid[2];                                   // left of travel
                foreach (int side in new[] { 1, -1 })
                {
                    // the first free cell in scan order, unless a later one has cover (a wall or hall beside it): then the first covered
                    int[] hit = null, open = null;
                    for (int s = 0; s <= p.AmbushShift && hit == null; s += p.AmbushShiftStep)
                        foreach (int sh in s == 0 ? new[] { 0 } : new[] { s, -s })
                        {
                            for (int o = p.AmbushOffLo; o <= p.AmbushOffHi && hit == null; o += p.AmbushOffStep)
                            {
                                int x = mid[0] + mid[2] * sh + side * lx * o, z = mid[1] + mid[3] * sh + side * lz * o;
                                if (!OffLane(x, z) || InPlaza(x, z) || !FoundryGen.FreeSquare(g, x, z, p.WalkFoot, p.WalkClear)) continue;
                                if (Covered(g, p, x, z)) hit = new[] { leg, side, x, 0, z, 1 };
                                else if (open == null) open = new[] { leg, side, x, 0, z, 0 };
                            }
                            if (hit != null) break;
                        }
                    hit = hit ?? open;
                    if (hit == null) continue;
                    amb.Add(hit);
                    m.Marks.Add(new FoundryMark(FoundryMarkKind.Ambush, hit[2], 0, hit[4], leg));
                }
            }
            m.Ambush = amb.ToArray();
        }

        // Cover beside a pocket: a column solid at AmbushCoverH within AmbushCoverR of the mech's footprint round (x, z).
        public static bool Covered(VoxelGrid g, DistrictProfile p, int x, int z)
        {
            int r = p.WalkFoot + p.AmbushCoverR, y = p.AmbushCoverH, v = (int)g.VoxPerM;
            for (int zz = z - r; zz <= z + r; zz++)
                for (int xx = x - r; xx <= x + r; xx++)
                    if (g.InBounds(xx * v, y * v, zz * v) && g.Get(xx * v, y * v, zz * v) != 0) return true;
            return false;
        }

        // A standable roof south of (x, zFrom): the first column at or over RoofMinY, then the first cell within RoofScan whose level square
        // tops are level (a sawtooth roof has level bands); (x, top, z), or null.
        static int[] RoofSouth(VoxelGrid g, DistrictProfile p, int x, int zFrom)
        {
            int Top(int xx, int zz) { int y = g.H - 1; while (y > 0 && g.Get(xx, y, zz) == 0) y--; return y; }
            int z = zFrom;
            while (z > 0 && Top(x, z) < p.RoofMinY) z--;
            for (int k = 0; k < p.RoofScan && z - k > 1; k++)
            {
                int zz = z - k, t = Top(x, zz); bool level = t >= p.RoofMinY;
                int lh = p.RoofLevelHalf;
                for (int dz = -lh; dz <= lh && level; dz++) for (int dx = -lh; dx <= lh && level; dx++) level = Top(x + dx, zz + dz) == t;
                if (level) return new[] { x, t, zz };
            }
            return null;
        }

        // What holds site i up: a gallery leg, the chimney stack's base, the pump house.
        public static int[] SupportOf(DistrictProfile p, int i) =>
            i == 0 ? new[] { p.GalleryLegX[0] + p.LegSize / 2, 0, p.GalleryLegZ + p.LegSize / 2 }
            : i == 1 ? new[] { p.Stack.CX, 0, p.Stack.CZ }
            : new[] { p.PumpHouse.CX, 0, p.PumpHouse.CZ };

        // A compound draw keeps its support inside, stays on the map, takes no key spot and no stop plaza holds its support (section 12:
        // the route and its plazas may share streets with compounds, never a support),
        // keeps SiteKeyGap from the key spots and SiteGap (edge) and SiteMinSpacing (centre) from the sites already placed.
        static bool SiteOk(DistrictProfile p, MissionLayout m, int i, Rect2 c, int[] sup, Rect2[] keys)
        {
            if (!c.Inside(p.L, p.D) || !c.Contains(sup[0], sup[2])) return false;
            long kg = (long)p.SiteKeyGap * p.SiteKeyGap, sg = (long)p.SiteGap * p.SiteGap, sm = (long)p.SiteMinSpacing * p.SiteMinSpacing;
            foreach (var k in keys) if (c.GapSq(k) < kg) return false;
            foreach (var st in m.Stops) if (st.Plaza.Contains(sup[0], sup[2])) return false;
            for (int j = 0; j < i; j++)
            {
                var o = m.Strike[j].Area;
                long dx = c.CX - o.CX, dz = c.CZ - o.CZ;
                if (c.GapSq(o) < sg || dx * dx + dz * dz < sm) return false;
            }
            return true;
        }

        // SitePosts guard posts on free floor inside the compound (a mech's footprint clear PostClear m up), PostGap apart: drawn,
        // then a fixed scan in 4 m steps if the draws found too few.
        static int[][] Posts(VoxelGrid g, DistrictProfile p, Rect2 a, ref Rng R)
        {
            var o = new List<int[]>(); int f = p.WalkFoot;
            bool Apart(int x, int z) { foreach (var q in o) { int dx = q[0] - x, dz = q[2] - z; if (dx * dx + dz * dz < p.PostGap * p.PostGap) return false; } return true; }
            for (int t = 0; t < p.PostTriesPer * p.SitePosts && o.Count < p.SitePosts; t++)
            {
                int x = R.Range(a.X0 + f, a.X1 - f), z = R.Range(a.Z0 + f, a.Z1 - f);
                if (Apart(x, z) && FoundryGen.FreeSquare(g, x, z, f, p.PostClear)) o.Add(new[] { x, 0, z });
            }
            for (int z = a.Z0 + f; z < a.Z1 - f && o.Count < p.SitePosts; z += p.PostScanStep)
                for (int x = a.X0 + f; x < a.X1 - f && o.Count < p.SitePosts; x += p.PostScanStep)
                    if (Apart(x, z) && FoundryGen.FreeSquare(g, x, z, f, p.PostClear)) o.Add(new[] { x, 0, z });
            return o.ToArray();
        }
    }
}
