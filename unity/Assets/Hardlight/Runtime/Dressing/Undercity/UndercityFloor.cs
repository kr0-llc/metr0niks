using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Sim;
using UnityEngine;
using RInk = Hardlight.Gen.Ink;

namespace Hardlight.Runtime.Dressing
{
    // V3 floor (kr0's web playtest 20261118202128-ef6d39ef: "the floor is monotone and messy"). The Undercity street was one dark asphalt
    // value with hash-scattered grime blots, tone patches, crack strokes and lane dashes over every cell. This layer gives the Undercity band
    // (x < AvA) a street that is laid out instead: a paver sidewalk band along the building feet with a light kerb stone at its edge, the
    // asphalt in one value with squared repair patches, lane paint only on a street's centre line, zebra crossings where a street meets a
    // junction, manhole covers in the lane and drain grates at the kerb. Flat colour value bands on the dressing's lit material, merged into
    // HlDressing's ground decal mesh (+0 materials, +0 textures, +0 draws). The wall-foot puddles, the sign puddles, the kerb ink, litter and
    // rubble stay. The 16 m fight lane is kept: a sidewalk only takes what a street has beyond the lane (none on a street of 16 m or less).
    // `look ucfloor on|off` (on by default; off is the floor as before, the A/B). Pure placement: same district and seed, same list.
    public static class UndercityFloor
    {
        public const float Lane = HlDressing.LaneWidth;
        public const int SidewalkMax = 3;            // metres of paver band at most, each side
        public const int StreetMin = 12, StreetMax = 44;   // a corridor's width between building feet; wider (or as long as wide) is a junction or a square
        public const int DashOn = 4, DashPeriod = 10;     // centre line: 4 m dash, 6 m gap
        public const int CrossFrom = 2, CrossTo = 4;      // a crossing spans these cells back from the junction's edge
        public const int CoverCell = 22, DrainEvery = 14, PatchCell = 16;
        public const int PatchShare = 40;                  // percent of 16 m cells with a repair patch
        public const int Salt = 0x7F10;

        // value steps off the street colour (1 step = 0.01 HSV value): flat bands, not textures
        public const float SidewalkSteps = 0.14f, JointSteps = 0.05f, KerbSteps = 0.3f, PatchSteps = -0.055f, CoverSteps = -0.15f, CoverInnerSteps = -0.07f, DrainSteps = -0.18f;   // round 2: the first values (8, 20, -3.5) read flat under the day grade
        // decal lifts over the base decal height (HlDressing.PlaceGround puts decals 0.03 m over the floor): under the puddles (+0.01)
        public const float LiftBand = 0f, LiftJoint = 0.004f, LiftMark = 0.007f, LiftCover = 0.006f, LiftCoverInner = 0.009f;

        public static bool On(District d) => LookProfile.UcFloor && UndercityDressing.On(d);

        /// True for a cell of the Undercity band this layer lays out (PlaceGround leaves its scattered road marks off there).
        public static bool Owns(District d, int x) => d != null && d.Level != null && BuildingKinds.BandOf(d.Level, x) == Band.Undercity;

        public enum Cell : byte { None, Building, Open, Sidewalk, Lane, Junction }

        /// The ground plan of the band: per column, what the street floor at ground level is (pure; tests read it).
        public sealed class Plan
        {
            public int W, D;
            public Cell[] Kind;
            public byte[] Axis;         // a corridor's direction: 0 runs along x, 1 along z (junctions and sidewalks keep their street's)
            public short[] Width;       // a corridor's width between building feet (metres)
            public float[] Centre;      // a corridor's centre line, across its axis (world x for a z street, world z for an x street)
            public byte[] ToJunction;   // cells to the nearest junction along the street's axis (255 none within 8)
            public int I(int x, int z) => z * W + x;
        }

        static bool Building(VoxelGrid g, int x, int z) => g.Get(x, 1, z) != 0 && g.Get(x, 5, z) != 0;

        // A street-floor column: ground voxel at y 0 with street ink and 12 m of headroom.
        static bool Floor(VoxelGrid g, int x, int z)
        {
            if (g.Get(x, 0, z) != RInk.Street) return false;
            for (int y = 1; y <= 12; y++) if (g.Get(x, y, z) != 0) return false;
            return true;
        }

        public static Plan Lay(District d)
        {
            var g = d.Grid; var lv = d.Level;
            int W = Mathf.Min(lv.AvA, g.W), D = g.D;
            var p = new Plan { W = W, D = D, Kind = new Cell[W * D], Axis = new byte[W * D], Width = new short[W * D], Centre = new float[W * D], ToJunction = new byte[W * D] };
            if (W <= 2) return p;
            var bld = new bool[W * D];
            for (int z = 0; z < D; z++) for (int x = 0; x < W; x++) bld[z * W + x] = Building(g, x, z);
            // runs to the building feet along each axis (capped at 64): l/r along x, s/n along z
            const int Cap = 64;
            var l = new short[W * D]; var r = new short[W * D]; var s = new short[W * D]; var n = new short[W * D];
            for (int z = 0; z < D; z++)
            {
                int run = Cap; for (int x = 0; x < W; x++) { int i = z * W + x; run = bld[i] ? 0 : Mathf.Min(Cap, run + 1); l[i] = (short)run; }
                run = Cap; for (int x = W - 1; x >= 0; x--) { int i = z * W + x; run = bld[i] ? 0 : Mathf.Min(Cap, run + 1); r[i] = (short)run; }
            }
            for (int x = 0; x < W; x++)
            {
                int run = Cap; for (int z = 0; z < D; z++) { int i = z * W + x; run = bld[i] ? 0 : Mathf.Min(Cap, run + 1); s[i] = (short)run; }
                run = Cap; for (int z = D - 1; z >= 0; z--) { int i = z * W + x; run = bld[i] ? 0 : Mathf.Min(Cap, run + 1); n[i] = (short)run; }
            }
            // classify: a corridor has a width in range and is longer than it is wide; the rest of the open floor is a junction or a square
            for (int z = 0; z < D; z++)
                for (int x = 0; x < W; x++)
                {
                    int i = z * W + x;
                    if (bld[i]) { p.Kind[i] = Cell.Building; continue; }
                    if (!Floor(g, x, z)) { p.Kind[i] = Cell.None; continue; }
                    int wx = l[i] + r[i] - 1, wz = s[i] + n[i] - 1;   // open metres wall to wall through this cell
                    int axis = -1, width = 0; float centre = 0f;
                    if (wx >= StreetMin && wx <= StreetMax && l[i] < Cap && r[i] < Cap && wz >= wx + 8) { axis = 1; width = wx; centre = x - (l[i] - 1) + wx * 0.5f; }        // a z street: walls across x
                    else if (wz >= StreetMin && wz <= StreetMax && s[i] < Cap && n[i] < Cap && wx >= wz + 8) { axis = 0; width = wz; centre = z - (s[i] - 1) + wz * 0.5f; }   // an x street
                    if (axis < 0) { p.Kind[i] = Mathf.Min(wx, wz) < StreetMin ? Cell.Open : Cell.Junction; continue; }   // an alley stays plain asphalt
                    p.Axis[i] = (byte)axis; p.Width[i] = (short)width; p.Centre[i] = centre;
                    int fromWall = axis == 1 ? Mathf.Min(l[i], r[i]) - 1 : Mathf.Min(s[i], n[i]) - 1;   // cells between this one and the nearer foot
                    p.Kind[i] = fromWall < SidewalkWidth(width) ? Cell.Sidewalk : Cell.Lane;
                }
            // a junction's sidewalk: a 2 m band along any building foot (8-neighbour), so the paving turns the corner
            for (int z = 0; z < D; z++)
                for (int x = 0; x < W; x++)
                {
                    int i = z * W + x;
                    if (p.Kind[i] != Cell.Junction) continue;
                    bool near = false;
                    for (int dz = -2; dz <= 2 && !near; dz++)
                        for (int dx = -2; dx <= 2 && !near; dx++)
                        {
                            int qx = x + dx, qz = z + dz;
                            if (qx < 0 || qz < 0 || qx >= W || qz >= D) continue;
                            near = bld[qz * W + qx];
                        }
                    if (near) p.Kind[i] = Cell.Sidewalk;
                }
            // the cells to a junction along a corridor's axis
            for (int z = 0; z < D; z++)
                for (int x = 0; x < W; x++)
                {
                    int i = z * W + x; p.ToJunction[i] = 255;
                    if (p.Kind[i] != Cell.Lane) continue;
                    int ax = p.Axis[i] == 0 ? 1 : 0, az = 1 - ax;
                    for (int k = 1; k <= 8; k++)
                    {
                        bool hit = false;
                        foreach (int sg in new[] { -1, 1 })
                        {
                            int qx = x + ax * k * sg, qz = z + az * k * sg;
                            if (qx < 0 || qz < 0 || qx >= W || qz >= D) continue;
                            var q = p.Kind[qz * W + qx];
                            if (q == Cell.Junction || (q == Cell.Lane && p.Axis[qz * W + qx] != p.Axis[i])) hit = true;
                        }
                        if (hit) { p.ToJunction[i] = (byte)k; break; }
                    }
                }
            return p;
        }

        /// The paver band each side of a corridor this wide: what it has beyond the 16 m lane, halved, at most SidewalkMax (none at 16 m or less).
        public static int SidewalkWidth(int width) => Mathf.Clamp((width - (int)Lane) / 2, 0, SidewalkMax);

        static uint H(int a, int b, int c, int seed) => HlDressing.Hash(a, b, c, Salt, seed);

        /// The layer's decals over the band (appended to list; the caller merges them with the ground decals).
        public static void Place(District d, int seed, List<HlDressing.Decal> list) => Place(d, seed, Lay(d), list);

        public static void Place(District d, int seed, Plan p, List<HlDressing.Decal> list)
        {
            var g = d.Grid;
            int W = p.W, D = p.D;
            var street = BoardPalette.District(RInk.Street, Color.magenta, Band.Undercity);
            Color side = HlDressing.Shift(street, SidewalkSteps), joint = HlDressing.Shift(street, SidewalkSteps + JointSteps), kerb = HlDressing.Shift(street, KerbSteps);
            Color patch = HlDressing.Shift(street, PatchSteps), cover = HlDressing.Shift(street, CoverSteps), coverIn = HlDressing.Shift(street, CoverInnerSteps), drain = HlDressing.Shift(street, DrainSteps);
            var paint = Color.Lerp(Feel.HlPalette.Hex("e2d8bc"), street, 0.2f);
            const float Y = 1.03f;
            void Add(float x, float z, float lift, float w, float dd, Color c, HlDressing.DecalKind k, int chunk)
                => list.Add(new HlDressing.Decal { Pos = new Vector3(x, Y + lift, z), Yaw = 0f, W = w, D = dd, Colour = c, Chunk = chunk, Kind = k });
            int Chunk(int x, int z) => d.ChunkOf != null && g.InBounds(x, 0, z) ? d.ChunkOf[g.Index(x, 0, z)] : 0;
            Cell K(int x, int z) => x < 0 || z < 0 || x >= W || z >= D ? Cell.None : p.Kind[z * W + x];
            bool Road(Cell c) => c == Cell.Lane || c == Cell.Junction || c == Cell.Open;

            // sidewalk runs: merged along x per row (one quad per run of paver cells), the kerb stone on every edge it shares with the road
            for (int z = 0; z < D; z++)
                for (int x = 0; x < W;)
                {
                    if (p.Kind[z * W + x] != Cell.Sidewalk) { x++; continue; }
                    int x0 = x, ch = Chunk(x, z);
                    while (x < W && p.Kind[z * W + x] == Cell.Sidewalk && Chunk(x, z) == ch) x++;
                    Add((x0 + x) * 0.5f, z + 0.5f, LiftBand, x - x0, 1f, side, HlDressing.DecalKind.Sidewalk, ch);
                }
            const float KerbW = 0.3f;
            for (int z = 0; z < D; z++)
                for (int x = 0; x < W; x++)
                {
                    if (p.Kind[z * W + x] != Cell.Sidewalk) continue;
                    int ch = Chunk(x, z);
                    if (Road(K(x + 1, z))) Add(x + 1f - KerbW * 0.5f, z + 0.5f, LiftMark, KerbW, 1f, kerb, HlDressing.DecalKind.Kerb, ch);
                    if (Road(K(x - 1, z))) Add(x + KerbW * 0.5f, z + 0.5f, LiftMark, KerbW, 1f, kerb, HlDressing.DecalKind.Kerb, ch);
                    if (Road(K(x, z + 1))) Add(x + 0.5f, z + 1f - KerbW * 0.5f, LiftMark, 1f, KerbW, kerb, HlDressing.DecalKind.Kerb, ch);
                    if (Road(K(x, z - 1))) Add(x + 0.5f, z + KerbW * 0.5f, LiftMark, 1f, KerbW, kerb, HlDressing.DecalKind.Kerb, ch);
                    // slab joints every 3 m along the street, across the band
                    int axis = p.Axis[z * W + x];
                    if (axis == 1 && z % 3 == 0) Add(x + 0.5f, z + 0.05f, LiftJoint, 1f, 0.1f, joint, HlDressing.DecalKind.Sidewalk, ch);
                    else if (axis == 0 && x % 3 == 0 && p.Width[z * W + x] > 0) Add(x + 0.05f, z + 0.5f, LiftJoint, 0.1f, 1f, joint, HlDressing.DecalKind.Sidewalk, ch);
                }

            // lane paint: the centre line of streets wide enough for two lanes, dashed, off near a junction; zebra crossings at junctions
            var crossDone = new HashSet<long>();
            for (int z = 0; z < D; z++)
                for (int x = 0; x < W; x++)
                {
                    int i = z * W + x;
                    if (p.Kind[i] != Cell.Lane) continue;
                    int axis = p.Axis[i], width = p.Width[i], tj = p.ToJunction[i], ch = Chunk(x, z);
                    float across = axis == 1 ? x : z, along = axis == 1 ? z : x;
                    if (tj >= CrossFrom && tj <= CrossTo && width >= Lane)
                    {
                        // a stripe on every other metre across the street (0.6 m of paint), the full cell along it
                        if (((int)across & 1) == 0)
                        {
                            if (axis == 1) Add(x + 0.5f, z + 0.5f, LiftMark, 0.6f, 1f, paint, HlDressing.DecalKind.Paint, ch);
                            else Add(x + 0.5f, z + 0.5f, LiftMark, 1f, 0.6f, paint, HlDressing.DecalKind.Paint, ch);
                        }
                        crossDone.Add(i);
                        continue;
                    }
                    if (width >= 18 && tj > CrossTo + 2 && Mathf.FloorToInt(p.Centre[i]) == (int)across && Mod((int)along + (int)H(axis, Mathf.RoundToInt(p.Centre[i]), 0, 0), DashPeriod) < DashOn)
                    {
                        float c = p.Centre[i];
                        if (axis == 1) Add(c, z + 0.5f, LiftMark, 0.22f, 1.02f, paint, HlDressing.DecalKind.Paint, ch);
                        else Add(x + 0.5f, c, LiftMark, 1.02f, 0.22f, paint, HlDressing.DecalKind.Paint, ch);
                    }
                }

            // repair patches: squared to the street, in the lane, off the crossings, one value step darker than the asphalt
            for (int bz = 0; bz < D; bz += PatchCell)
                for (int bx = 0; bx < W; bx += PatchCell)
                {
                    uint h = H(bx / PatchCell, bz / PatchCell, 1, seed);
                    if (h % 100u >= PatchShare) continue;
                    int cx = bx + (int)((h >> 8) % (uint)PatchCell), cz = bz + (int)((h >> 14) % (uint)PatchCell);
                    if (K(cx, cz) != Cell.Lane) continue;
                    int axis = p.Axis[cz * W + cx];
                    float len = 2f + ((h >> 20) & 3), wid = 1.5f + ((h >> 22) & 3) * 0.4f;
                    float sx = axis == 0 ? len : wid, sz = axis == 0 ? wid : len;
                    bool fits = true;
                    for (int qz = Mathf.FloorToInt(cz + 0.5f - sz * 0.5f); qz <= Mathf.FloorToInt(cz + 0.5f + sz * 0.5f) && fits; qz++)
                        for (int qx = Mathf.FloorToInt(cx + 0.5f - sx * 0.5f); qx <= Mathf.FloorToInt(cx + 0.5f + sx * 0.5f) && fits; qx++)
                            fits = K(qx, qz) == Cell.Lane && !crossDone.Contains(qz * W + qx) && Chunk(qx, qz) == Chunk(cx, cz);
                    if (!fits) continue;
                    Add(cx + 0.5f, cz + 0.5f, LiftBand, sx, sz, patch, HlDressing.DecalKind.Patch, Chunk(cx, cz));
                }

            // manhole covers: one in about half the 22 m cells, in the lane 3 to 5 m off the centre line; a dark plate and a lighter lid
            for (int bz = 0; bz < D; bz += CoverCell)
                for (int bx = 0; bx < W; bx += CoverCell)
                {
                    uint h = H(bx / CoverCell, bz / CoverCell, 2, seed);
                    if ((h & 1) == 0) continue;
                    int cx = bx + (int)((h >> 4) % (uint)CoverCell), cz = bz + (int)((h >> 12) % (uint)CoverCell);
                    if (K(cx, cz) != Cell.Lane || crossDone.Contains(cz * W + cx)) continue;
                    int i = cz * W + cx, axis = p.Axis[i];
                    float off = (3f + ((h >> 20) & 3) * 0.6f) * (((h >> 24) & 1) == 0 ? -1f : 1f);
                    float px = axis == 1 ? p.Centre[i] + off : cx + 0.5f, pz = axis == 1 ? cz + 0.5f : p.Centre[i] + off;
                    int qx = Mathf.FloorToInt(px), qz = Mathf.FloorToInt(pz);
                    if (K(qx, qz) != Cell.Lane || crossDone.Contains(qz * W + qx)) continue;
                    Add(px, pz, LiftCover, 1.2f, 1.2f, cover, HlDressing.DecalKind.Cover, Chunk(qx, qz));
                    Add(px, pz, LiftCoverInner, 0.85f, 0.85f, coverIn, HlDressing.DecalKind.Cover, Chunk(qx, qz));
                }

            // drain grates at the kerb on the road side, every 14 m or so along it: a dark slot with two lighter bars
            for (int z = 0; z < D; z++)
                for (int x = 0; x < W; x++)
                {
                    if (p.Kind[z * W + x] != Cell.Lane || crossDone.Contains(z * W + x)) continue;
                    int axis = p.Axis[z * W + x]; int along = axis == 1 ? z : x;
                    if (Mod(along + (int)(H(x / 64, z / 64, 3, seed) % DrainEvery), DrainEvery) != 0) continue;
                    for (int k = 0; k < 4; k++)
                    {
                        int dx = k == 0 ? 1 : k == 1 ? -1 : 0, dz = k == 2 ? 1 : k == 3 ? -1 : 0;
                        if ((axis == 1) != (dx != 0)) continue;   // the kerb runs along the street: a grate faces across it
                        if (K(x + dx, z + dz) != Cell.Sidewalk) continue;
                        float gx = x + 0.5f + dx * 0.25f, gz = z + 0.5f + dz * 0.25f;
                        float w = dx != 0 ? 0.45f : 1f, dd = dx != 0 ? 1f : 0.45f;
                        int ch = Chunk(x, z);
                        Add(gx, gz, LiftCover, w, dd, drain, HlDressing.DecalKind.Cover, ch);
                        for (int b = -1; b <= 1; b += 2)
                            if (dx != 0) Add(gx, gz + b * 0.22f, LiftCoverInner, 0.36f, 0.08f, coverIn, HlDressing.DecalKind.Cover, ch);
                            else Add(gx + b * 0.22f, gz, LiftCoverInner, 0.08f, 0.36f, coverIn, HlDressing.DecalKind.Cover, ch);
                    }
                }
        }

        static int Mod(int a, int m) { int r = a % m; return r < 0 ? r + m : r; }
    }
}
