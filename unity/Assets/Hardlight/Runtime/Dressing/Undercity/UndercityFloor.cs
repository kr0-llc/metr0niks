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
        public const int DashOn = 4, DashPeriod = 10;     // centre line: 4 m dash, 6 m gap (one rhythm along a whole street)
        public const int StopAt = 5;                       // the stop line sits on the cell this far from the junction (the crossing is cells 2 to 4 from it)
        public const int ArrowAt = 9;                      // a lane arrow sits this far from the junction, on an arterial's approach lane
        public const float StopThick = 0.5f, LineW = 0.16f, DoubleGap = 0.3f, StopInner = 0.6f;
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
        public static bool Owns(District d, int x) => d != null && d.Level != null;   // R1: the whole map, not only the slum (the street layer runs east along every street)

        public enum Cell : byte { None, Building, Open, Sidewalk, Lane, Junction }

        /// The ground plan of the band: per column, what the street floor at ground level is (pure; tests read it).
        public sealed class Plan
        {
            public int W, D;
            public Cell[] Kind;
            public byte[] Axis;         // a corridor's direction: 0 runs along x, 1 along z (junctions and sidewalks keep their street's)
            public short[] Width;       // a corridor's width between building feet (metres)
            public float[] Centre;      // a corridor's centre line, across its axis (world x for a z street, world z for an x street)
            public byte[] ToJunction;   // cells to the nearest junction along the street's axis (255 none within 12)
            public sbyte[] JDir;        // which way along the axis that junction lies (+1 toward +x or +z, -1 the other way, 0 if both ends are as near)
            public RaidLevel Level;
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
            int W = g.W, D = g.D;
            var p = new Plan { W = W, D = D, Kind = new Cell[W * D], Axis = new byte[W * D], Width = new short[W * D], Centre = new float[W * D], ToJunction = new byte[W * D], JDir = new sbyte[W * D], Level = lv };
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
            // R1: the authored map's street rectangles are the street network (the grid runs above see an alley or a gap in the building feet as a junction,
            // which left the spine and the east streets without lanes). A cell inside a 16 to 24 m street rect that is open floor is a lane (a sidewalk
            // within SidewalkWidth of the rect's long edges); the square where two streets meet, and any plaza on a street, is a junction.
            var rects = StreetRects(lv?.MapName);
            var ruled = new bool[W * D];
            if (rects.Count > 0)
            {
                foreach (var sr in rects)
                    for (int z = Mathf.Max(0, sr.Z0); z < Mathf.Min(D, sr.Z1); z++)
                        for (int x = Mathf.Max(0, sr.X0); x < Mathf.Min(W, sr.X1); x++)
                        {
                            int i = z * W + x;
                            if (bld[i] || !Floor(g, x, z)) continue;
                            int across = sr.Axis == 1 ? x : z, lo = sr.Axis == 1 ? sr.X0 : sr.Z0, hi = sr.Axis == 1 ? sr.X1 : sr.Z1;
                            p.Axis[i] = (byte)sr.Axis; p.Width[i] = (short)sr.Width; p.Centre[i] = (lo + hi) * 0.5f;
                            p.Kind[i] = Mathf.Min(across - lo, hi - 1 - across) < SidewalkWidth(sr.Width) ? Cell.Sidewalk : Cell.Lane;
                            ruled[i] = true;
                        }
                foreach (var a in rects)
                    foreach (var b in rects)
                    {
                        if (a.Axis != 1 || b.Axis != 0) continue;   // a z street (a) meeting an x street (b): the square they share
                        if (a.Z0 > b.Z1 || a.Z1 < b.Z0 || a.X0 < b.X0 || a.X1 > b.X1) continue;
                        for (int z = Mathf.Max(0, b.Z0); z < Mathf.Min(D, b.Z1); z++)
                            for (int x = Mathf.Max(0, a.X0); x < Mathf.Min(W, a.X1); x++)
                            {
                                int i = z * W + x;
                                if (bld[i] || !Floor(g, x, z)) continue;
                                p.Kind[i] = Cell.Junction; p.Width[i] = 0; ruled[i] = true;
                            }
                    }
                foreach (var pl in Plazas(lv?.MapName))   // a plaza on a street takes the street's floor
                    for (int z = Mathf.Max(0, pl.Z0); z < Mathf.Min(D, pl.Z1); z++)
                        for (int x = Mathf.Max(0, pl.X0); x < Mathf.Min(W, pl.X1); x++)
                        {
                            int i = z * W + x;
                            if (!ruled[i] || bld[i] || p.Kind[i] == Cell.Junction) continue;
                            p.Kind[i] = Cell.Junction; p.Width[i] = 0;
                        }
                // lane cells the rects do not own (alley asphalt, yards) keep their patches and covers but take no street marking
                for (int i = 0; i < W * D; i++) if (!ruled[i] && p.Kind[i] == Cell.Lane) p.Width[i] = 0;
            }
            // R4 (kr0 report 38faf25a, "the slums ... right now it looks really bare"): the authored map's other floor rects had no paving at all, so an alley
            // through an open lot, a square off the streets and the 5 m kerb strips beside an arterial were plain asphalt. Alleys take a 2 m paver band
            // each side (a kerb stone along its inner edge), a plaza off the streets is paved square (a kerb all round), a kerb strip is paved across its 5 m.
            // Width stays 0 on these (no street marking, no joints along x, and the fight-lane rule does not apply: they are not fight lanes).
            foreach (var pr in PavedRects(lv?.MapName))
                for (int z = Mathf.Max(0, pr.Z0); z < Mathf.Min(D, pr.Z1); z++)
                    for (int x = Mathf.Max(0, pr.X0); x < Mathf.Min(W, pr.X1); x++)
                    {
                        int i = z * W + x;
                        if (bld[i] || ruled[i] || !Floor(g, x, z)) continue;
                        bool paved = pr.Axis < 0 || pr.Axis == 2;   // a plaza or a kerb strip: the whole rect
                        if (!paved)
                        {
                            int across = pr.Axis == 1 ? x : z, lo = pr.Axis == 1 ? pr.X0 : pr.Z0, hi = pr.Axis == 1 ? pr.X1 : pr.Z1;
                            int dLo = across - lo, dHi = hi - 1 - across;
                            paved = Mathf.Min(dLo, dHi) < AlleyBand;
                            if (paved)   // R4 fix (critic F3): a band belongs to a wall; an open lot beside the alley stays asphalt
                            {
                                int sgn = dLo <= dHi ? -1 : 1, reach = Mathf.Min(dLo, dHi) + AlleyBand + 1; bool wall = false;
                                for (int k = 1; k <= reach && !wall; k++)
                                {
                                    int qx = pr.Axis == 1 ? x + sgn * k : x, qz = pr.Axis == 1 ? z : z + sgn * k;
                                    wall = qx >= 0 && qz >= 0 && qx < W && qz < D && bld[qz * W + qx];
                                }
                                paved = wall;
                            }
                        }
                        if (!paved) continue;
                        p.Kind[i] = Cell.Sidewalk; p.Width[i] = 0; p.Axis[i] = (byte)(pr.Axis == 1 ? 1 : 0); p.Centre[i] = 0f;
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
                    for (int k = 1; k <= 12; k++)
                    {
                        bool hn = JHit(p, x - ax * k, z - az * k, p.Axis[i]), hp = JHit(p, x + ax * k, z + az * k, p.Axis[i]);
                        if (hn || hp) { p.ToJunction[i] = (byte)k; p.JDir[i] = (sbyte)(hn && hp ? 0 : hp ? 1 : -1); break; }
                    }
                }
            return p;
        }


        /// A street of the authored map as a rectangle (cells [X0, X1) x [Z0, Z1)); Axis 0 runs along x, 1 along z.
        public struct StreetRect { public int Axis, X0, Z0, X1, Z1, Width; }

        /// <param name="map">The authored map (RaidLevel.MapName; null: "undercity"). GDD-D256: First Light's walled slum is "firstlight".</param>
        public static List<StreetRect> StreetRects(string map = null)
        {
            var l = new List<StreetRect>();
            var spec = Spec(map); if (spec == null) return l;
            foreach (var r in spec.Streets)
            {
                if (r.Kind != "street") continue;
                int mn = Mathf.Min(r.W, r.D), mx = Mathf.Max(r.W, r.D);
                if (mn < 16 || mn > 24 || mx < 60) continue;   // the diagonal stair treads and the 5 m kerb strips are not streets
                l.Add(new StreetRect { Axis = r.W > r.D ? 0 : 1, X0 = r.X, Z0 = r.Z, X1 = r.X + r.W, Z1 = r.Z + r.D, Width = mn });
            }
            return l;
        }

        public const int AlleyBand = 2;   // R4: metres of paver each side of an alley

        /// R4: the floor rects the street layer did not pave: alleys (Axis of their long side), plazas (Axis -1: paved whole) and the 5 m kerb strips beside
        /// the arterials (Axis 2: paved whole; the long side is in the rect).
        public static List<StreetRect> PavedRects(string map = null)
        {
            var l = new List<StreetRect>();
            var spec = Spec(map); if (spec == null) return l;
            foreach (var r in spec.Streets)
            {
                int mn = Mathf.Min(r.W, r.D), mx = Mathf.Max(r.W, r.D);
                if (r.Kind == "alley" && mx >= 30) l.Add(new StreetRect { Axis = r.W > r.D ? 0 : 1, X0 = r.X, Z0 = r.Z, X1 = r.X + r.W, Z1 = r.Z + r.D, Width = mn });
                else if (r.Kind == "plaza") l.Add(new StreetRect { Axis = -1, X0 = r.X, Z0 = r.Z, X1 = r.X + r.W, Z1 = r.Z + r.D, Width = mn });
                else if (r.Kind == "street" && mn <= 6 && mx >= 60 && mn >= 4) l.Add(new StreetRect { Axis = 2, X0 = r.X, Z0 = r.Z, X1 = r.X + r.W, Z1 = r.Z + r.D, Width = mn });
            }
            return l;
        }

        static List<StreetRect> Plazas(string map)
        {
            var l = new List<StreetRect>();
            var spec = Spec(map); if (spec == null) return l;
            foreach (var r in spec.Streets) if (r.Kind == "plaza") l.Add(new StreetRect { Axis = 0, X0 = r.X, Z0 = r.Z, X1 = r.X + r.W, Z1 = r.Z + r.D });
            return l;
        }

        static Hardlight.Gen.Maps.MapSpec Spec(string map)
        {
            map = map ?? "undercity";
            try { return Hardlight.Gen.Maps.AuthoredMap.Has(map) ? Hardlight.Gen.Maps.AuthoredMap.LoadCached(map) : null; } catch { return null; }
        }

        static bool JHit(Plan p, int qx, int qz, int axis)
        {
            if (qx < 0 || qz < 0 || qx >= p.W || qz >= p.D) return false;
            var q = p.Kind[qz * p.W + qx];
            return q == Cell.Junction || (q == Cell.Lane && p.Axis[qz * p.W + qx] != axis);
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

            // lane paint, by rule (R2): one set of markings drawn from the street plan, not scattered (see Mark)
            var mk = Mark(p, d.Level, Chunk);
            var crossDone = mk.CrossCells;
            foreach (var m in mk.Items) Add(m.X, m.Z, LiftMark, m.W, m.D, paint, HlDressing.DecalKind.Paint, m.Chunk);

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


        // ---- the marking set (R2). Pure: same plan, same list. Every street of 16 m or more gets, from the plan alone:
        //   crossings   zebra stripes on cells 2 to 4 from each junction (the full lane, every other metre across), one metre off the junction
        //   stop lines  a 0.5 m bar across the approach lane (the right-hand half) on cell 5, only where a crossing lies right after it
        //   centre line streets of 18 m or more: a 4 m dash every 10 m (one rhythm along the whole street, whole dashes only), off from 6 cells before a junction;
        //               the spine and the insertion street (lv.PlazaSt, lv.InsertSt): a continuous double line instead
        //   arrows      arterials only (a whole-map street): one straight arrow in the approach lane, 9 cells before the junction, pointing at it
        public enum PaintKind : byte { Stripe, Stop, Dash, Double, ArrowShaft, ArrowHead }
        public struct PaintRect { public PaintKind Kind; public float X, Z, W, D; public int Chunk; }
        public sealed class Marking
        {
            public readonly List<PaintRect> Items = new List<PaintRect>();
            public readonly List<Rect> Zones = new List<Rect>();        // each crossing's footprint (x, z, width, depth): nothing else is painted in it
            public readonly List<Rect> Stops = new List<Rect>();        // each stop line's rect
            public readonly HashSet<int> CrossCells = new HashSet<int>();
            public int Count(PaintKind k) { int n = 0; foreach (var r in Items) if (r.Kind == k) n++; return n; }
        }

        static bool Cross(Plan p, int x, int z)
        {
            if (x < 0 || z < 0 || x >= p.W || z >= p.D) return false;
            int i = z * p.W + x;
            if (p.Kind[i] != Cell.Lane || p.Width[i] < Lane) return false;
            int tj = p.ToJunction[i], dir = p.JDir[i];
            if (tj < CrossFrom || tj > CrossTo || dir == 0) return false;
            int ax = p.Axis[i] == 0 ? 1 : 0, az = 1 - ax, back = StopAt - tj;   // the cell on the stop line's row, on this approach
            int qx = x - ax * dir * back, qz = z - az * dir * back;
            if (qx < 0 || qz < 0 || qx >= p.W || qz >= p.D) return false;
            int q = qz * p.W + qx;
            return p.Kind[q] == Cell.Lane && p.Axis[q] == p.Axis[i] && p.Width[q] == p.Width[i] && p.Centre[q] == p.Centre[i] && p.ToJunction[q] == StopAt && p.JDir[q] == dir;
        }

        static bool IsStop(Plan p, int x, int z)
        {
            if (x < 0 || z < 0 || x >= p.W || z >= p.D) return false;
            int i = z * p.W + x;
            if (p.Kind[i] != Cell.Lane || p.Width[i] < Lane || p.ToJunction[i] != StopAt || p.JDir[i] == 0) return false;
            int axis = p.Axis[i], across = axis == 1 ? x : z;
            if (Mathf.FloorToInt(p.Centre[i]) != across) return false;   // one line a street approach, from the cell on its centre
            return axis == 1 ? Cross(p, x, z + p.JDir[i]) : Cross(p, x + p.JDir[i], z);
        }

        public static Marking Mark(Plan p, RaidLevel lv, System.Func<int, int, int> chunk = null)
        {
            var m = new Marking(); int W = p.W, D = p.D;
            int Ch(int x, int z) => chunk == null ? 0 : chunk(x, z);
            var colLane = new int[W];   // lane cells of z streets per column: an arterial z street is the one that runs most of the map's depth
            bool Arterial(int axis, int i, int x)
            {
                if (axis == 0) { if (lv == null) return false; foreach (int st in lv.Streets) if (Mathf.FloorToInt(p.Centre[i]) == st + RaidGen.St / 2) return true; return false; }
                return colLane[x] * 10 >= D * 6;   // a z street that runs most of the map's depth
            }
            for (int z = 0; z < D; z++) for (int x = 0; x < W; x++) { int i = z * W + x; if (p.Kind[i] == Cell.Lane && p.Axis[i] == 1) colLane[x]++; }
            bool Special(int axis, int i) => lv != null && axis == 0 && (Mathf.FloorToInt(p.Centre[i]) == lv.PlazaSt + RaidGen.St / 2 || Mathf.FloorToInt(p.Centre[i]) == lv.InsertSt + RaidGen.St / 2);

            // crossings and stop lines, arrows
            for (int z = 0; z < D; z++)
                for (int x = 0; x < W; x++)
                {
                    int i = z * W + x;
                    if (p.Kind[i] != Cell.Lane) continue;
                    int axis = p.Axis[i], width = p.Width[i], tj = p.ToJunction[i], dir = p.JDir[i];
                    float across = axis == 1 ? x : z;
                    if (Cross(p, x, z))
                    {
                        m.CrossCells.Add(i);
                        int ax = axis == 0 ? 1 : 0, az = 1 - ax;
                        if (tj == CrossFrom)
                        {
                            float cx = x + 0.5f - ax * dir * 1f, cz = z + 0.5f - az * dir * 1f;   // the middle of cells 2 to 4
                            if (((int)across & 1) == 0)
                                m.Items.Add(new PaintRect { Kind = PaintKind.Stripe, X = cx, Z = cz, W = axis == 1 ? 0.6f : 3f, D = axis == 1 ? 3f : 0.6f, Chunk = Ch(x, z) });
                        }
                        if (tj == CrossFrom && Mathf.FloorToInt(p.Centre[i]) == (int)across)
                        {
                            float edge = width * 0.5f - SidewalkWidth(width);
                            m.Zones.Add(axis == 1 ? new Rect(p.Centre[i] - edge, z + 0.5f - dir * 1f - 1.5f, edge * 2f, 3f) : new Rect(x + 0.5f - dir * 1f - 1.5f, p.Centre[i] - edge, 3f, edge * 2f));
                        }
                    }
                    if (IsStop(p, x, z))
                    {
                        float edge = width * 0.5f - SidewalkWidth(width), a0 = StopInner, a1 = edge;
                        int side = axis == 1 ? dir : -dir;   // the approach's right-hand side, heading at the junction (the traffic drives on the right)
                        float mid = p.Centre[i] + side * (a0 + a1) * 0.5f, len = a1 - a0;
                        var r = axis == 1 ? new PaintRect { Kind = PaintKind.Stop, X = mid, Z = z + 0.5f, W = len, D = StopThick, Chunk = Ch(x, z) } : new PaintRect { Kind = PaintKind.Stop, X = x + 0.5f, Z = mid, W = StopThick, D = len, Chunk = Ch(x, z) };
                        m.Items.Add(r); m.Stops.Add(new Rect(r.X - r.W * 0.5f, r.Z - r.D * 0.5f, r.W, r.D));
                    }
                    // an arrow on the approach lane of an arterial, pointing at the junction it runs to
                    if (tj == ArrowAt && dir != 0 && width >= 18 && Mathf.FloorToInt(p.Centre[i]) == (int)across && Arterial(axis, i, x))
                    {
                        int ax = axis == 0 ? 1 : 0, az = 1 - ax;
                        if (IsStop(p, x + ax * dir * (ArrowAt - StopAt), z + az * dir * (ArrowAt - StopAt)))
                        {
                            float edge = width * 0.5f - SidewalkWidth(width), side = axis == 1 ? dir : -dir, off = side * (StopInner + edge) * 0.5f;
                            float c0 = p.Centre[i] + off, al = axis == 1 ? z + 0.5f : x + 0.5f;
                            void Part(PaintKind k, float along, float w, float len)   // w across the street, len along it
                            {
                                float px = axis == 1 ? c0 : al + along * dir, pz = axis == 1 ? al + along * dir : c0;
                                m.Items.Add(new PaintRect { Kind = k, X = px, Z = pz, W = axis == 1 ? w : len, D = axis == 1 ? len : w, Chunk = Ch(x, z) });
                            }
                            Part(PaintKind.ArrowShaft, 0f, 0.3f, 2.4f);
                            Part(PaintKind.ArrowHead, 1.35f, 1.2f, 0.3f); Part(PaintKind.ArrowHead, 1.65f, 0.8f, 0.3f); Part(PaintKind.ArrowHead, 1.95f, 0.4f, 0.3f);
                        }
                    }
                }

            // centre lines: along each street's centre cells (floor of the centre), runs of cells that are lane, 18 m or wider, 7+ cells from a junction
            for (int axis = 0; axis < 2; axis++)
                for (int o = 0, no = axis == 0 ? D : W; o < no; o++)
                {
                    int ni = axis == 0 ? W : D;
                    for (int i0 = 0; i0 < ni;)
                    {
                        if (!CentreCell(p, axis, o, i0)) { i0++; continue; }
                        int cx0 = axis == 0 ? i0 : o, cz0 = axis == 0 ? o : i0, ch = Ch(cx0, cz0), ci = cz0 * W + cx0;
                        float c = p.Centre[ci];
                        int i1 = i0;
                        while (i1 < ni && CentreCell(p, axis, o, i1) && Ch(axis == 0 ? i1 : o, axis == 0 ? o : i1) == ch && p.Centre[axis == 0 ? o * W + i1 : i1 * W + o] == c) i1++;
                        if (Special(axis, ci))
                        {
                            float len = i1 - i0, mid = (i0 + i1) * 0.5f;
                            foreach (int sg in new[] { -1, 1 })
                                m.Items.Add(axis == 0 ? new PaintRect { Kind = PaintKind.Double, X = mid, Z = c + sg * DoubleGap, W = len, D = LineW, Chunk = ch } : new PaintRect { Kind = PaintKind.Double, X = c + sg * DoubleGap, Z = mid, W = LineW, D = len, Chunk = ch });
                        }
                        else
                        {
                            int off = (int)(H(axis, Mathf.RoundToInt(c), 0, 0) % (uint)DashPeriod);
                            for (int a = i0; a < i1; a++)
                            {
                                if (Mod(a + off, DashPeriod) != 0 || a + DashOn > i1) continue;   // whole dashes only
                                float mid = a + DashOn * 0.5f;
                                m.Items.Add(axis == 0 ? new PaintRect { Kind = PaintKind.Dash, X = mid, Z = c, W = DashOn, D = 0.22f, Chunk = ch } : new PaintRect { Kind = PaintKind.Dash, X = c, Z = mid, W = 0.22f, D = DashOn, Chunk = ch });
                            }
                        }
                        i0 = i1;
                    }
                }
            return m;
        }

        // is the cell at (line o, index i along the axis) on a street's centre line and eligible for paint
        static bool CentreCell(Plan p, int axis, int o, int i)
        {
            int x = axis == 0 ? i : o, z = axis == 0 ? o : i, k = z * p.W + x;
            if (p.Kind[k] != Cell.Lane || p.Axis[k] != axis || p.Width[k] < 18) return false;
            if (Mathf.FloorToInt(p.Centre[k]) != o) return false;
            return p.ToJunction[k] > CrossTo + 2;
        }

        static int Mod(int a, int m) { int r = a % m; return r < 0 ? r + m : r; }
    }
}
