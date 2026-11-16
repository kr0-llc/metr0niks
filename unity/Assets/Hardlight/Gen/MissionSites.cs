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

    // One Convoy gate: its point on the route (X, Z), the route segment it closes (Seg: the ConvoyRoute index), its plaza,
    // the control box the crew cracks, guard posts, and whether a train crosses (the rail crossing).
    public struct Gate
    {
        public int X, Z, Seg;
        public Rect2 Plaza;
        public int[] Control;
        public int[][] Posts;
        public bool Train;
    }

    // Where every raid of a district happens (TDD-D39). Points are x, y, z in metres.
    public sealed class MissionLayout
    {
        public Site[] Strike;
        public int SitesWanted;             // StrikeSitesAt(alert): 4 at alert 4 and 5, but section 12 draws three compounds (a 4th is open for kr0)
        public int[][] ConvoyRoute;
        public int ConvoyLen;               // the unfilleted polyline in whole metres (the fillets take about 20 m off: FoundryGenTests F3)
        public Gate[] Gates;
        public int[] Depot, Dock, Pickup;   // Pickup: the Strike's way out off the run's east end
        public Rect2[] Reserve;             // the uplink raid's key spots no mission spot may take: insertion pad, slag yard disc, yard apron
        public int Tries;                   // site redraws taken in all
        public readonly List<FoundryMark> Marks = new List<FoundryMark>();
    }

    // Places the Convoy and Strike spots on a drawn district, after its layout, on their own stream, in a fixed order: the uplink
    // raid's reserve, the Convoy route and its gates, depot and dock, the Strike sites in zone order, then the pickup (TDD-D39).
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

            // 2. the Convoy route and its gates
            m.ConvoyRoute = new int[p.ConvoyRoute.Length][];
            long len = 0;
            for (int i = 0; i < p.ConvoyRoute.Length; i++)
            {
                m.ConvoyRoute[i] = new[] { p.ConvoyRoute[i][0], 0, p.ConvoyRoute[i][1] };
                if (i > 0)
                {
                    long dx = p.ConvoyRoute[i][0] - p.ConvoyRoute[i - 1][0], dz = p.ConvoyRoute[i][1] - p.ConvoyRoute[i - 1][1];
                    len += FoundryGen.ISqrt(dx * dx + dz * dz);
                }
            }
            m.ConvoyLen = (int)len;
            m.Gates = new Gate[p.GateAt.Length];
            for (int i = 0; i < m.Gates.Length; i++)
            {
                int[] c = p.ConvoyRoute[p.GateAt[i]];
                var pl = FoundryGen.Plaza(p, i); int o = p.GatePostOff;
                var gt = new Gate { X = c[0], Z = c[1], Seg = p.GateAt[i], Plaza = pl, Train = i == p.TrainGate };
                gt.Control = new[] { pl.X1 - o, 0, pl.Z0 + o };                                  // the scale house / control box: south-east corner
                gt.Posts = new[]
                {
                    new[] { pl.X0 + o + R.Range(0, o + 1), 0, pl.Z1 - o - R.Range(0, o + 1) },  // north-west
                    new[] { pl.X0 + o + R.Range(0, o + 1), 0, pl.Z0 + o + R.Range(0, o + 1) },  // south-west
                };
                m.Gates[i] = gt;
                m.Marks.Add(new FoundryMark(FoundryMarkKind.Gate, c[0], 0, c[1], i));
            }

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
                    var plaza = FoundryGen.Plaza(p, p.SharedGate); var st = p.Site1Steps[p.Site1Steps.Length - 1];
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

        // What holds site i up: a gallery leg, the chimney stack's base, the pump house.
        public static int[] SupportOf(DistrictProfile p, int i) =>
            i == 0 ? new[] { p.GalleryLegX[0] + p.LegSize / 2, 0, p.GalleryLegZ + p.LegSize / 2 }
            : i == 1 ? new[] { p.Stack.CX, 0, p.Stack.CZ }
            : new[] { p.PumpHouse.CX, 0, p.PumpHouse.CZ };

        // A compound draw keeps its support inside, stays on the map, takes no key spot or other gate's plaza (site 1 may share G2's),
        // keeps SiteKeyGap from the key spots and SiteGap (edge) and SiteMinSpacing (centre) from the sites already placed.
        static bool SiteOk(DistrictProfile p, MissionLayout m, int i, Rect2 c, int[] sup, Rect2[] keys)
        {
            if (!c.Inside(p.L, p.D) || !c.Contains(sup[0], sup[2])) return false;
            long kg = (long)p.SiteKeyGap * p.SiteKeyGap, sg = (long)p.SiteGap * p.SiteGap, sm = (long)p.SiteMinSpacing * p.SiteMinSpacing;
            foreach (var k in keys) if (c.GapSq(k) < kg) return false;
            for (int gi = 0; gi < m.Gates.Length; gi++)
                if (c.Overlaps(m.Gates[gi].Plaza) && !(i == p.SharedGateSite && gi == p.SharedGate)) return false;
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
