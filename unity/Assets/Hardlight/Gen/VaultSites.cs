using System;
using System.Collections.Generic;

namespace Hardlight.Gen
{
    // GDD-D166 (accepted 2026-11-21): the Undercity's State vaults and their cameras, placed after RaidGen has built the district. Three street
    // vaults (bands 2, 3 and 4 of the climb) join the podium vault RaidGen already marks; each vault gets two Camera marks that watch its door.
    // Its own stream (seed ^ 0x7A17): the layout stream, the grid bytes and every RaidGen pin stay as they were. No voxel is written: a street
    // vault's door is a Vault mark on the open street cell in front of a standing building's ground-floor wall, the views draw the door.
    //
    // The bands, by the door's x (no building stands at deck height, so band 3 is the deck's own street, not its top). A door is set in State or
    // civic fabric only (city-planner 1: Slate, Stone, Indigo, the podium's foundation, Cream on a civic lot; never a Rust or Ochre shack). Each band
    // first looks for its preferred face, then any allowed face in the band, then widens east (never the palette):
    //   band 2: the avenue's west kerb [AvA - 16, DeckX): a Slate or Stone shack's east face; widened over the east lane to AvB + 12
    //   band 3: the avenue's east lane [AvB - 20, AvB + 12): a civic office's west face; widened 12 m further into the strip
    //   band 4: the civic strip [AvB + 12, PodX): an office's street face or the podium's foundation wall
    // A band still without a door gives its vault to any band (30 m apart, then 20 m). Over seeds 1 to 300 every district holds 4 vaults; 7 seeds
    // (60, 151, 174, 185, 192, 218, 291) do not have one street vault in each of bands 2, 3 and 4 (Holds[0] says each door's band).
    // Band 1 (the Undercity, x < AvA - 16) stays clean for wave 1, and no door is inside the Uplink's clear disc or edge band (BandR of T). Every
    // door is 20 to 60 m off the Route (2D, to the polyline), on a cell a mech walks to from the insertion, and watchable: two camera spots 8 m
    // apart, one seeing the door's stand-out cell. Cameras: cells 8 to 11 m above the door's floor (the lens mid-cell), flush on a wall (else a
    // mast in the civic strip off the streets' centrelines, MastOk), 12 to 24 m from the door with a clear voxel line; each carries its vault's
    // mark index in Holds[0], and a vault's watchers are its own cameras first (WatchersOf).
    public static class VaultSites
    {
        public const int Stream = 0x7A17;
        public const int OffLo = 20, OffHi = 60;          // metres off the Route line
        public const int CamLo = 12, CamHi = 24;          // camera distance from the door (3D, metres)
        public const int CamUpLo = 8, CamUpHi = 12;       // camera height above the door's floor (metres)
        public const int Apart = 30, ApartLast = 20;      // metres between two vaults at least (ApartLast: the last pass, a rare seed)
        public const float DoorMid = 3f;                  // the door's centre above its floor (metres): what cameras look at and heavies must land near
        public const int Watchers = 2;                    // cameras that watch a vault

        // city-planner 1: a State vault stands in State or civic fabric (Slate, Stone, Indigo, the podium; Cream only on a civic lot, x >= AvB), never a
        // slum face (Rust, Ochre). A fallback widens the band, never the palette.
        static readonly byte[] Walls = { Ink.Slate, Ink.Indigo, Ink.Stone, Ink.Podium };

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
                for (int pass = 0; pass < 3; pass++)   // the preferred face first, then any State or civic face in the band, then the band widened east (InBand)
                {
                    if (band == 5 && pass > 1) break;   // band 5: any band at 30 m apart, then at ApartLast
                    cands.Clear();
                    for (int z = 2; z < g.D - 2; z++)
                        for (int x = Math.Max(2, lv.AvA - 18); x < Math.Min(g.W - 2, lv.PodX); x++)
                        {
                            if (!InBand(lv, band, pass, x) || !reach[z * g.W + x]) continue;
                            if (Dist2(x, z, lv.Extract[0], lv.Extract[2]) < RaidGen.BandR * RaidGen.BandR) continue;   // city-planner 4: never in the Uplink's clear disc or edge band
                            int dir = WallDir(lv, x, z);
                            if (dir < 0 || dir == 0 && g.Get(x + 1, 1, z) == Ink.Podium && BandOf(lv, x) != 4) continue;
                            if (pass == 0 && band < 5 && !Preferred(band, dir, g.Get(x + (dir == 0 ? 1 : dir == 1 ? -1 : 0), 1, z + (dir == 2 ? 1 : dir == 3 ? -1 : 0)))) continue;
                            float off = OffRoute(lv, x + 0.5f, z + 0.5f);
                            if (off < OffLo || off > OffHi || !StandOut(g, reach, x, z, dir)) continue;
                            bool far = true;
                            foreach (var t in taken) if ((t[0] - x) * (t[0] - x) + (t[1] - z) * (t[1] - z) < (band == 5 && pass == 1 ? ApartLast * ApartLast : Apart * Apart)) { far = false; break; }
                            if (far) cands.Add(new[] { x, z });
                        }
                    int[] c = null;
                    while (cands.Count > 0 && c == null)   // a door its two cameras can watch (one of them seeing the stand-out cell); else the next draw
                    {
                        int k = R.Range(0, cands.Count);
                        if (Watchable(lv, new Mark(MarkKind.Vault, cands[k][0], 0, cands[k][1]))) c = cands[k]; else cands.RemoveAt(k);
                    }
                    if (c == null) continue;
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
                int have = WatchersOf(lv, i).Count;
                if (have >= Watchers) continue;
                var spots = CameraSpots(lv, v, true);
                if (spots.Count < Watchers - have) spots.AddRange(CameraSpots(lv, v, false));   // no wall in reach: a camera mast (the views draw its pole)
                StandPoint(g, v, out float sx, out float sy, out float sz);
                for (int k = have; k < Watchers && spots.Count > 0; k++)
                {
                    // city-planner 4: the first camera sees the door's stand-out cell (the street the pilot comes from) when any spot can
                    var pool = k == have ? spots.FindAll(o => Line(g, o[0] + 0.5f, o[1] + 1.5f, o[2] + 0.5f, sx, sy, sz)) : spots;
                    if (pool.Count == 0) pool = spots;
                    var s = pool[R.Range(0, pool.Count)];
                    lv.Marks.Add(new Mark(MarkKind.Camera, s[0], s[1], s[2], new[] { i }));   // Holds[0]: the vault mark it was placed for (review R10)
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

        /// <summary>The door's stand-out point: 3 m out from its wall, at the door's centre height (where a pilot holding E stands).</summary>
        public static void StandPoint(VoxelGrid g, Mark v, out float x, out float y, out float z)
        {
            int dir = OutDir(g, v.X, v.Y + 1, v.Z);
            int ox = dir == 0 ? -1 : dir == 1 ? 1 : 0, oz = dir == 2 ? -1 : dir == 3 ? 1 : 0;
            DoorPoint(v, out x, out y, out z); x += ox * 3; z += oz * 3;
        }

        // The direction (0 +x, 1 -x, 2 +z, 3 -z) of the solid neighbour of an open door cell at grid height gy (any colour; 3 when none).
        static int OutDir(VoxelGrid g, int x, int gy, int z)
        {
            if (g.Get(x + 1, gy, z) != 0) return 0;
            if (g.Get(x - 1, gy, z) != 0) return 1;
            if (g.Get(x, gy, z + 1) != 0) return 2;
            return 3;
        }

        /// <summary>The indices (into lv.Marks) of the cameras that watch the vault at lv.Marks[vault]: the cameras placed for it first (Holds[0], review R10),
        /// then the nearest other Camera marks, up to Watchers, each within CamHi with a clear line to the door.</summary>
        public static List<int> WatchersOf(RaidLevel lv, int vault)
        {
            var v = lv.Marks[vault];
            var near = new List<int>(); var dist = new List<float>();
            DoorPoint(v, out float dx, out float dy, out float dz);
            for (int i = 0; i < lv.Marks.Count; i++)
            {
                var c = lv.Marks[i];
                if (c.Kind != MarkKind.Camera) continue;
                CameraPoint(c, out float cx, out float cy, out float cz);
                float d2 = (cx - dx) * (cx - dx) + (cy - dy) * (cy - dy) + (cz - dz) * (cz - dz);
                if (d2 > CamHi * CamHi || !Line(lv.Grid, cx, cy, cz, dx, dy, dz)) continue;
                if (c.Holds != null && c.Holds.Length > 0 && c.Holds[0] == vault) d2 -= 1e6f;   // its own cameras first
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

        // kr0 2026-12-02 (First Light: "we need a vault near a camera too so the players learn what a vault is"): an authored slum map has no State face the generator
        // looks for, so its one band-2 street vault goes on any solid face (a slum lot): the door cell a mech walks to from the insertion, DoorFrom to DoorTo metres
        // from it and DoorFromZone or more from the Liberation zone, with the stand-out cell clear; the one nearest DoorPrefer m from the insertion (ties by z then x), so the
        // same file always gives the same door. No cameras of its own (First Light's camera 0 is put beside it, RaidFirstLight). False when no cell qualifies.
        public const int DoorFrom = 90, DoorTo = 170, DoorFromZone = 70, DoorPrefer = 130;
        public static bool PlaceAuthored(RaidLevel lv, int band)
        {
            if (lv.Route == null || lv.Grid == null || lv.VoxPerM != 1 || lv.Extract == null) return false;
            var g = lv.Grid; var reach = Reach(lv);
            int ix = lv.Route[0][0], iz = lv.Route[0][2], bx = -1, bz = -1; float best = float.MaxValue;
            for (int z = 2; z < g.D - 2; z++)
                for (int x = 2; x < g.W - 2; x++)
                {
                    if (!reach[z * g.W + x]) continue;
                    float di = (float)Math.Sqrt(Dist2(x, z, ix, iz));
                    if (di < DoorFrom || di > DoorTo || Dist2(x, z, lv.Extract[0], lv.Extract[2]) < DoorFromZone * DoorFromZone) continue;
                    int dir = SolidDir(g, x, z);
                    if (dir < 0 || !StandOut(g, reach, x, z, dir)) continue;
                    float d = Math.Abs(di - DoorPrefer);
                    if (d < best) { best = d; bx = x; bz = z; }
                }
            if (bx < 0) return false;
            lv.Marks.Add(new Mark(MarkKind.Vault, bx, 0, bz, new[] { band }));
            return true;
        }

        // WallDir for any solid face (five wide, seven high), not only a State palette's.
        static int SolidDir(VoxelGrid g, int x, int z)
        {
            for (int k = 0; k < 4; k++)
            {
                int ox = k == 0 ? 1 : k == 1 ? -1 : 0, oz = k == 2 ? 1 : k == 3 ? -1 : 0, wx = x + ox, wz = z + oz;
                bool ok = true;
                for (int s = -2; s <= 2 && ok; s++)
                {
                    int px = wx + (oz != 0 ? s : 0), pz = wz + (ox != 0 ? s : 0);
                    for (int y = 1; y <= 7 && ok; y++) if (px < 0 || pz < 0 || px >= g.W || pz >= g.D || g.Get(px, y, pz) == 0) ok = false;
                }
                if (ok) return k;
            }
            return -1;
        }

        static bool IsWall(RaidLevel lv, int x, int y, int z) { byte c = lv.Grid.Get(x, y, z); return Array.IndexOf(Walls, c) >= 0 || c == Ink.Cream && x >= lv.AvB; }

        static int Dist2(int ax, int az, int bx, int bz) => (ax - bx) * (ax - bx) + (az - bz) * (az - bz);

        // A door at x in band's search area: pass 0 and 1 the band itself; pass 2 widens east (band 2 over band 3's lane, band 3 12 m further into the
        // strip); band 5 is any band.
        static bool InBand(RaidLevel lv, int band, int pass, int x)
        {
            int bx = BandOf(lv, x);
            if (band == 5) return bx >= 2;
            if (pass < 2 || band == 4) return bx == band;
            return band == 2 ? x >= lv.AvA - 16 && x < lv.AvB + 12 : x >= lv.AvB - 20 && x < lv.AvB + 24;
        }

        // The direction (0 +x, 1 -x, 2 +z, 3 -z) of a standing building's ground-floor wall beside the open cell (x, z): 7 m or more of a building's
        // wall colour, 5 m wide along the face. -1 when none.
        static int WallDir(RaidLevel lv, int x, int z)
        {
            for (int k = 0; k < 4; k++)
            {
                int ox = k == 0 ? 1 : k == 1 ? -1 : 0, oz = k == 2 ? 1 : k == 3 ? -1 : 0;
                int wx = x + ox, wz = z + oz;
                bool ok = true;
                for (int s = -2; s <= 2 && ok; s++)
                {
                    int px = wx + (oz != 0 ? s : 0), pz = wz + (ox != 0 ? s : 0);
                    for (int y = 1; y <= 7 && ok; y++) if (!IsWall(lv, px, y, pz)) ok = false;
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

        // Cells whose lens is 8.5 to 11.5 m above the door's floor (review R12: the lens sits mid-cell, so the cell runs 8 to 11 m up), 12 to 24 m from
        // the door with a clear line to it. wall: flush on a wall, a solid horizontal neighbour (city-planner 3: within 1 m of the face; an alley is
        // wider than 2 m, so a flush camera is never over its centre). !wall, a mast (city-planner 2): on open street, 3 or more cells from every
        // face, never in the Undercity's yards and alleys (x < AvA) or the avenue and east lane (AvA to AvB, the fight streets), and on an east-west
        // street only on its kerb strip, 8 m or more off the centreline.
        static List<int[]> CameraSpots(RaidLevel lv, Mark v, bool wall)
        {
            var g = lv.Grid;
            var spots = new List<int[]>();
            DoorPoint(v, out float dx, out float dy, out float dz);
            for (int up = CamUpLo; up < CamUpHi; up++)
            {
                int my = v.Y + up, gy = my + 1;
                for (int z = v.Z - CamHi; z <= v.Z + CamHi; z++)
                    for (int x = v.X - CamHi; x <= v.X + CamHi; x++)
                    {
                        if (!g.InBounds(x, gy, z) || g.Get(x, gy, z) != 0) continue;
                        bool onWall = g.Get(x + 1, gy, z) != 0 || g.Get(x - 1, gy, z) != 0 || g.Get(x, gy, z + 1) != 0 || g.Get(x, gy, z - 1) != 0;
                        if (onWall != wall) continue;
                        if (!wall && !MastOk(lv, x, z)) continue;
                        float cx = x + 0.5f, cy = my + 1.5f, cz = z + 0.5f;
                        float d2 = (cx - dx) * (cx - dx) + (cy - dy) * (cy - dy) + (cz - dz) * (cz - dz);
                        if (d2 < CamLo * CamLo || d2 > CamHi * CamHi) continue;
                        if (!Line(g, cx, cy, cz, dx, dy, dz)) continue;
                        spots.Add(new[] { x, my, z });
                    }
            }
            return spots;
        }

        // Two camera spots 8 m apart (wall or mast), one with a line to the stand-out cell.
        static bool Watchable(RaidLevel lv, Mark v)
        {
            var spots = CameraSpots(lv, v, true); spots.AddRange(CameraSpots(lv, v, false));
            StandPoint(lv.Grid, v, out float sx, out float sy, out float sz);
            foreach (var a in spots)
            {
                if (!Line(lv.Grid, a[0] + 0.5f, a[1] + 1.5f, a[2] + 0.5f, sx, sy, sz)) continue;
                foreach (var b in spots) if ((a[0] - b[0]) * (a[0] - b[0]) + (a[2] - b[2]) * (a[2] - b[2]) >= 64) return true;
            }
            return false;
        }

        /// <summary>City-planner 2: where a camera mast may stand (see CameraSpots).</summary>
        public static bool MastOk(RaidLevel lv, int x, int z)
        {
            var g = lv.Grid;
            if (x < lv.AvB || x >= lv.PodX) return false;   // the yards and alleys, the avenue and the lane are out; the strip only
            for (int dz = -2; dz <= 2; dz++)
                for (int dx = -2; dx <= 2; dx++)
                    if (!Open(g, x + dx, z + dz)) return false;   // 3 or more cells from every face, clear to the top
            foreach (int s0 in lv.Streets)
                if (z >= s0 && z < s0 + RaidGen.St && Math.Abs(2 * z + 1 - (2 * s0 + RaidGen.St)) < 16) return false;   // within 8 m of the centreline
            return true;
        }
    }
}
