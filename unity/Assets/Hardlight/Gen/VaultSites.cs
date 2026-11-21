using System;
using System.Collections.Generic;

namespace Hardlight.Gen
{
    // GDD-D166 (accepted 2026-11-21): the Undercity's State vaults and their cameras, placed after RaidGen has built the district. Three street
    // vaults (bands 2, 3 and 4 of the climb) join the podium vault RaidGen already marks; each vault gets two Camera marks that watch its door.
    // Its own stream (seed ^ 0x7A17): the layout stream, the grid bytes and every RaidGen pin stay as they were. No voxel is written: a street
    // vault's door is a Vault mark on the open street cell in front of a standing building's ground-floor wall, the views draw the door.
    //
    // The bands, by the door's x (no building stands at deck height, so band 3 is the deck's own street, not its top). Each band first looks for
    // its preferred face; with none 20 to 60 m off the Route, any building face in the band will do:
    //   band 2: the avenue's west kerb [AvA - 16, DeckX): a shack's east face (else a shack's street face near the kerb)
    //   band 3: the avenue's east lane [AvB - 20, AvB + 12): a civic office's west face (else an office's street face by the lane, out to AvB + 24)
    //   band 4: the civic strip [AvB + 12, PodX): an office's street face or the podium's foundation wall
    // Band 1 (the Undercity, x < AvA - 16) stays clean for wave 1. Every door is 20 to 60 m off the Route (2D, to the polyline), on a cell a mech
    // walks to from the insertion, 30 m or more from another vault. Cameras: open cells 8 to 12 m above the door's floor, against a wall, 12 to
    // 24 m from the door, with a clear voxel line to it; a camera already there (a civic Camera mark, or another vault's) counts first.
    public static class VaultSites
    {
        public const int Stream = 0x7A17;
        public const int OffLo = 20, OffHi = 60;          // metres off the Route line
        public const int CamLo = 12, CamHi = 24;          // camera distance from the door (3D, metres)
        public const int CamUpLo = 8, CamUpHi = 12;       // camera height above the door's floor (metres)
        public const int Apart = 30;                      // metres between two vaults at least
        public const float DoorMid = 3f;                  // the door's centre above its floor (metres): what cameras look at and heavies must land near
        public const int Watchers = 2;                    // cameras that watch a vault

        static readonly byte[] Walls = { Ink.Cream, Ink.Rust, Ink.Ochre, Ink.Slate, Ink.Indigo, Ink.Stone, Ink.Podium };   // shacks, civic offices, the podium's foundation

        /// <summary>The band of a street door at x (2 to 4), or 0 when x is in no vault band.</summary>
        public static int BandOf(RaidLevel lv, int x)
        {
            if (x >= lv.AvA - 16 && x < lv.DeckX) return 2;
            if (x >= lv.AvB - 20 && x < lv.AvB + 12) return 3;
            if (x >= lv.AvB + 12 && x < lv.PodX) return 4;
            return 0;
        }

        /// <summary>Places the street vaults and every vault's cameras on an Undercity level (RaidGen.Generate's last step).</summary>
        public static void Place(RaidLevel lv)
        {
            if (lv.Profile != ProfileId.Undercity || lv.Route == null || lv.Grid == null || lv.VoxPerM != 1) return;   // the raid's district is 1 voxel a metre; a finer grid (a look test) gets none
            var R = new Rng(lv.Seed ^ Stream);
            var g = lv.Grid;
            var reach = Reach(lv);
            var taken = new List<int[]>();
            foreach (var m in lv.Marks) if (m.Kind == MarkKind.Vault) taken.Add(new[] { m.X, m.Z });
            var cands = new List<int[]>();
            int street = 0;
            // band 0 (last): a band that found no door leaves its vault to any building face 20 to 60 m off the Route in bands 2 to 4 (a rare seed,
            // about 1 in 150: the lane or the kerb has no building in reach), so the district still holds four vaults; Holds[0] is then the door's own band.
            for (int band = 2; band <= 5 && street < 3; band++)
                for (int pass = 0; pass < 3; pass++)   // the preferred face first, then any building face in the band, then (band 3) 12 m further into the strip
                {
                    if (band == 5 && pass > 0) break;
                    cands.Clear();
                    for (int z = 2; z < g.D - 2; z++)
                        for (int x = Math.Max(2, lv.AvA - 18); x < Math.Min(g.W - 2, lv.PodX); x++)
                        {
                            int bx = BandOf(lv, x);
                            bool inBand = band == 5 ? bx >= 2 : pass < 2 || band != 3 ? bx == band : x >= lv.AvB - 20 && x < lv.AvB + 24;
                            if (!inBand || !reach[z * g.W + x]) continue;
                            int dir = WallDir(g, x, z);
                            if (dir < 0 || dir == 0 && g.Get(x + 1, 1, z) == Ink.Podium && bx != 4) continue;
                            if (pass == 0 && band < 5 && !Preferred(band, dir, g.Get(x + (dir == 0 ? 1 : dir == 1 ? -1 : 0), 1, z + (dir == 2 ? 1 : dir == 3 ? -1 : 0)))) continue;
                            float off = OffRoute(lv, x + 0.5f, z + 0.5f);
                            if (off < OffLo || off > OffHi || !StandOut(g, reach, x, z, dir)) continue;
                            bool far = true;
                            foreach (var t in taken) if ((t[0] - x) * (t[0] - x) + (t[1] - z) * (t[1] - z) < Apart * Apart) { far = false; break; }
                            if (far) cands.Add(new[] { x, z });
                        }
                    if (cands.Count == 0) continue;
                    var c = cands[R.Range(0, cands.Count)];
                    lv.Marks.Add(new Mark(MarkKind.Vault, c[0], 0, c[1], new[] { band == 5 ? Math.Max(2, BandOf(lv, c[0])) : band }));   // Holds[0]: the band (a street vault's only use of Holds)
                    taken.Add(c); street++;
                    if (band == 5) band--;   // the any-band pass runs until three street vaults stand
                    break;
                }
            // cameras: each vault (the podium's too) is watched by two
            for (int i = 0; i < lv.Marks.Count; i++)
            {
                var v = lv.Marks[i];
                if (v.Kind != MarkKind.Vault) continue;
                int have = WatchersOf(lv, v).Count;
                if (have >= Watchers) continue;
                var spots = CameraSpots(g, v, true);
                if (spots.Count < Watchers - have) spots.AddRange(CameraSpots(g, v, false));   // no wall in reach: a camera mast (the views draw its pole)
                for (int k = have; k < Watchers && spots.Count > 0; k++)
                {
                    var s = spots[R.Range(0, spots.Count)];
                    lv.Marks.Add(new Mark(MarkKind.Camera, s[0], s[1], s[2]));
                    var spread = spots.FindAll(o => (o[0] - s[0]) * (o[0] - s[0]) + (o[2] - s[2]) * (o[2] - s[2]) >= 64);   // the second camera 8 m or more from the first
                    spots.RemoveAll(o => o[0] == s[0] && o[1] == s[1] && o[2] == s[2]);
                    if (spread.Count > 0) spots = spread;
                }
            }
        }

        // ---- shared with the sim (RaidVaults): where a door and a camera are, and which cameras watch which vault

        /// <summary>The door's floor in sim units (grid y; a mark's Y is metres above the street top, which is grid y 1).</summary>
        public static float DoorFloor(Mark v) => v.Y + 1;
        public static void DoorPoint(Mark v, out float x, out float y, out float z) { x = v.X + 0.5f; y = v.Y + 1 + DoorMid; z = v.Z + 0.5f; }
        public static void CameraPoint(Mark c, out float x, out float y, out float z) { x = c.X + 0.5f; y = c.Y + 1.5f; z = c.Z + 0.5f; }

        /// <summary>The indices (into lv.Marks) of the cameras that watch vault v: its Watchers nearest Camera marks within CamHi with a clear line to the door.</summary>
        public static List<int> WatchersOf(RaidLevel lv, Mark v)
        {
            var near = new List<int>(); var dist = new List<float>();
            DoorPoint(v, out float dx, out float dy, out float dz);
            for (int i = 0; i < lv.Marks.Count; i++)
            {
                var c = lv.Marks[i];
                if (c.Kind != MarkKind.Camera) continue;
                CameraPoint(c, out float cx, out float cy, out float cz);
                float d2 = (cx - dx) * (cx - dx) + (cy - dy) * (cy - dy) + (cz - dz) * (cz - dz);
                if (d2 > CamHi * CamHi || !Line(lv.Grid, cx, cy, cz, dx, dy, dz)) continue;
                int at = 0; while (at < dist.Count && dist[at] <= d2) at++;
                near.Insert(at, i); dist.Insert(at, d2);
            }
            if (near.Count > Watchers) near.RemoveRange(Watchers, near.Count - Watchers);
            return near;
        }

        /// <summary>A clear voxel line between two points (grid units = metres at 1 voxel a metre).</summary>
        public static bool Line(VoxelGrid g, float ax, float ay, float az, float bx, float by, float bz)
        {
            float dx = bx - ax, dy = by - ay, dz = bz - az, d = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (d < 0.5f) return true;
            return !g.Raycast(ax, ay, az, dx, dy, dz, d - 0.5f, out _, out _, out _);
        }

        /// <summary>Metres from (x, z) to the Route's polyline, in plan.</summary>
        public static float OffRoute(RaidLevel lv, float x, float z)
        {
            float best = float.MaxValue;
            for (int i = 0; i + 1 < lv.Route.Length; i++)
            {
                float ax = lv.Route[i][0], az = lv.Route[i][2], bx = lv.Route[i + 1][0], bz = lv.Route[i + 1][2];
                float ux = bx - ax, uz = bz - az, l2 = ux * ux + uz * uz;
                float t = l2 > 0 ? Math.Max(0, Math.Min(1, ((x - ax) * ux + (z - az) * uz) / l2)) : 0;
                float px = ax + ux * t - x, pz = az + uz * t - z;
                best = Math.Min(best, px * px + pz * pz);
            }
            return (float)Math.Sqrt(best);
        }

        // ---- placement helpers

        // A band's own face: the kerb a wall to the west (a shack's east face), the lane a wall to the east (an office's west face), the strip a
        // street face (north or south) or the podium's foundation to the east.
        static bool Preferred(int band, int dir, byte wall)
        {
            switch (band)
            {
                case 2: return dir == 1;
                case 3: return dir == 0 && wall != Ink.Podium;
                default: return dir == 2 || dir == 3 || dir == 0 && wall == Ink.Podium;
            }
        }

        const int Head = 10;   // metres of clear headroom a walkable street cell needs (a standing mech)

        static bool Open(VoxelGrid g, int x, int z)
        {
            if (x < 0 || z < 0 || x >= g.W || z >= g.D) return false;
            for (int y = 1; y <= Head; y++) if (g.Get(x, y, z) != 0) return false;
            return true;
        }

        // Street cells a mech walks to from the insertion: 4-neighbour flood over open columns at street level.
        static bool[] Reach(RaidLevel lv)
        {
            var g = lv.Grid; var seen = new bool[g.W * g.D];
            int sx = lv.Route[0][0], sz = lv.Route[0][2];
            if (!Open(g, sx, sz)) return seen;
            var q = new Queue<int>(); q.Enqueue(sz * g.W + sx); seen[sz * g.W + sx] = true;
            while (q.Count > 0)
            {
                int i = q.Dequeue(), x = i % g.W, z = i / g.W;
                for (int k = 0; k < 4; k++)
                {
                    int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), nz = z + (k == 2 ? 1 : k == 3 ? -1 : 0);
                    if (nx < 0 || nz < 0 || nx >= g.W || nz >= g.D) continue;
                    int j = nz * g.W + nx;
                    if (seen[j] || !Open(g, nx, nz)) continue;
                    seen[j] = true; q.Enqueue(j);
                }
            }
            return seen;
        }

        static bool IsWall(VoxelGrid g, int x, int y, int z) { byte c = g.Get(x, y, z); return Array.IndexOf(Walls, c) >= 0; }

        // The direction (0 +x, 1 -x, 2 +z, 3 -z) of a standing building's ground-floor wall beside the open cell (x, z): 7 m or more of a building's
        // wall colour, 5 m wide along the face. -1 when none.
        static int WallDir(VoxelGrid g, int x, int z)
        {
            for (int k = 0; k < 4; k++)
            {
                int ox = k == 0 ? 1 : k == 1 ? -1 : 0, oz = k == 2 ? 1 : k == 3 ? -1 : 0;
                int wx = x + ox, wz = z + oz;
                bool ok = true;
                for (int s = -2; s <= 2 && ok; s++)
                {
                    int px = wx + (oz != 0 ? s : 0), pz = wz + (ox != 0 ? s : 0);
                    for (int y = 1; y <= 7 && ok; y++) if (!IsWall(g, px, y, pz)) ok = false;
                }
                if (ok) return k;
            }
            return -1;
        }

        // A mech has room in front of the door: a 5 x 5 block of walkable cells 3 m out from the wall, reached from the insertion.
        static bool StandOut(VoxelGrid g, bool[] reach, int x, int z, int dir)
        {
            int ox = dir == 0 ? -1 : dir == 1 ? 1 : 0, oz = dir == 2 ? -1 : dir == 3 ? 1 : 0;   // away from the wall
            int cx = x + ox * 3, cz = z + oz * 3;
            for (int dz = -2; dz <= 2; dz++)
                for (int dx = -2; dx <= 2; dx++)
                {
                    int px = cx + dx, pz = cz + dz;
                    if (px < 0 || pz < 0 || px >= g.W || pz >= g.D || !reach[pz * g.W + px]) return false;
                }
            return true;
        }

        // Open cells 8 to 12 m above the door's floor, against a wall (a solid horizontal neighbour; wall false: a mast on open street instead), 12 to
        // 24 m from the door, with a clear line to it.
        static List<int[]> CameraSpots(VoxelGrid g, Mark v, bool wall)
        {
            var spots = new List<int[]>();
            DoorPoint(v, out float dx, out float dy, out float dz);
            for (int up = CamUpLo; up <= CamUpHi; up++)
            {
                int my = v.Y + up, gy = my + 1;
                for (int z = v.Z - CamHi; z <= v.Z + CamHi; z++)
                    for (int x = v.X - CamHi; x <= v.X + CamHi; x++)
                    {
                        if (!g.InBounds(x, gy, z) || g.Get(x, gy, z) != 0) continue;
                        bool onWall = g.Get(x + 1, gy, z) != 0 || g.Get(x - 1, gy, z) != 0 || g.Get(x, gy, z + 1) != 0 || g.Get(x, gy, z - 1) != 0;
                        if (onWall != wall) continue;
                        if (!wall && (g.Get(x, 1, z) != 0 || !Open(g, x, z))) continue;   // a mast stands on open street, clear to its top
                        float cx = x + 0.5f, cy = my + 1.5f, cz = z + 0.5f;
                        float d2 = (cx - dx) * (cx - dx) + (cy - dy) * (cy - dy) + (cz - dz) * (cz - dz);
                        if (d2 < CamLo * CamLo || d2 > CamHi * CamHi) continue;
                        if (!Line(g, cx, cy, cz, dx, dy, dz)) continue;
                        spots.Add(new[] { x, my, z });
                    }
            }
            return spots;
        }
    }
}
