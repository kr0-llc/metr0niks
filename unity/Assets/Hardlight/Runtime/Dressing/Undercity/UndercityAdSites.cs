using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Gen.Maps;

namespace Hardlight.Runtime.Dressing
{
    /// <summary>The ASSET-117 mount families an `ext.ads` site names, plus the wayfinding `sign` (Undercity ads takeover, slice 2, sub-slice 7a).</summary>
    public enum AdMount : byte { WallV, WallW, WallU, WallS, RoofW, RoofU, MastV, MastS, CornerV, CornerW, Sign, WallT, WallP, Neon, Blade, BladeN }

    /// <summary>One authored ad or sign site, read from `ext.ads` of undercity.json (never read by the sim). Metres, voxel axes: x east, y up, z south.
    /// Wall and sign: (X, Z) is the screen's centre along the wall and the wall's plane, Y its bottom, Dir the wall's outward normal (0 +x, 1 -x, 2 +z, 3 -z).
    /// Corner: (X, Z) the building's outer vertical edge, Y the bottom, Dir 4 (+x +z), 5 (+x -z), 6 (-x +z), 7 (-x -z) the way the corner points out.
    /// Mast: (X, Z) the footing cell, Y the floor it stands on, Dir the way the face looks. Roof: (X, Z) the board's footprint centre, Y the roof surface.</summary>
    public struct AdSite
    {
        public string Id; public AdMount Mount; public int X, Y, Z, Dir; public string Street, Fac, Word, Bld, Place, Arrow;
        /// 3b-2: a group (a blade stack, a facade cluster or a mast pole) expands to ordinary boxes that share Group; Gi is the box's index in it (0 the first, the lowest),
        /// Lift the metres a pole's board stands above a mast's usual 6 m, Dp how far a board stands proud of its wall in decimetres (a cluster's depth, 0 to 15).
        public string Group; public int Gi, Lift, Dp;
        public override string ToString() => Id + " " + Mount + " (" + X + "," + Y + "," + Z + ") dir " + Dir + " " + Street;
    }

    /// <summary>A street the sites serve: its axis (the centre line coordinate), its half width (the rect), the half width of its fight lane, and the stretch the
    /// served-every-120-m rule runs over.</summary>
    public struct AdStreet { public string Id; public bool AlongX; public int Axis, Half, LaneHalf, A0, A1; }

    /// <summary>Undercity ads takeover, slice 2 (kr0 2026-12-05: "improve the look of the map and placements of ads"). The map owns where the ads go: the hand-placed
    /// `ads` list of undercity.json (tools/maps/undercity_compose.py, ADS block), placed by street and wall logic and never by camera view (visual plan section 3).
    /// This file is the pure reader and the pure checks (no engine type: the sim tier tests it on the real grid). UndercityAdScreens turns the sites into screens, and
    /// UndercityWayfinding draws the signs under the deck.</summary>
    public static class UndercityAdSites
    {
        public const string ExtName = "ads";

        // ---- the lit quad of each mount in metres (ASSET-117 table): width, height; a corner wrap has two of them, one a wing.
        public static float W(AdMount m)
        {
            switch (m)
            {
                case AdMount.WallV: return 4f; case AdMount.WallW: return 8f; case AdMount.WallU: return 12f; case AdMount.WallS: return 5f;
                case AdMount.RoofW: return 10f; case AdMount.RoofU: return 16f; case AdMount.MastV: return 3f; case AdMount.MastS: return 4f;
                case AdMount.CornerV: return 3f; case AdMount.CornerW: return 6f; case AdMount.WallT: return 8f; case AdMount.WallP: return 3f; case AdMount.Neon: return 4f; case AdMount.Blade: return 3f; case AdMount.BladeN: return 1.5f; default: return SignW;
            }
        }
        public static float H(AdMount m)
        {
            switch (m)
            {
                case AdMount.WallV: return 8f; case AdMount.WallW: return 4f; case AdMount.WallU: return 3f; case AdMount.WallS: return 5f;
                case AdMount.RoofW: return 5f; case AdMount.RoofU: return 4f; case AdMount.MastV: return 6f; case AdMount.MastS: return 4f;
                case AdMount.CornerV: return 6f; case AdMount.CornerW: return 3f; case AdMount.WallT: return 16f; case AdMount.WallP: return 3f; case AdMount.Neon: return 1.5f; case AdMount.Blade: return 8f; case AdMount.BladeN: return 4f; default: return SignH;
            }
        }
        /// A wayfinding plate on a 2 m pillar shaft: 1.8 by 2.6 m (English over Chinese).
        public const float SignW = 1.8f, SignH = 3.2f;
        /// A large site is one of the big wall and roof boards (the 60 m rule counts these): the quad is 24 square metres or more. Masts, corner wraps and signs are small.
        public static bool IsLarge(AdMount m) => (m <= AdMount.RoofU || m == AdMount.WallT) && W(m) * H(m) >= 24f;
        public static bool IsWall(AdMount m) => m <= AdMount.WallS || m == AdMount.WallT || m == AdMount.WallP || m == AdMount.Neon;
        /// 3b-2: a tower board (wall_t, 8 by 16 m: a group's anchor), a poster (wall_p, 3 by 3 m: the small pieces of a cluster) and the shopfront neon band (neon, 4 by 1.5 m: flush, glow only, 3 to 7 m up).
        public static bool IsNeon(AdMount m) => m == AdMount.Neon || m == AdMount.BladeN;
        /// 3b-2 visibility pass: a blade stands perpendicular to its facade, W() metres out over the pavement, facing along the street with a picture on both sides (blade) or glow bars on both (blade_n).
        /// Its site is the point on the wall (X, Z) and the wall's outward Dir; its footprint on the wall is one cell. A blade that reaches over a lane stands 11 m up, one whose whole reach is over the kerb strip 8 m.
        public static bool IsBlade(AdMount m) => m == AdMount.Blade || m == AdMount.BladeN;
        public const float BladeThick = 0.6f;
        /// How many screens a site draws with the kit: a corner wrap two wings, a blade two faces, a mast two sides (front and back), any other one.
        public static int Faces(AdMount m) => IsCorner(m) || IsBlade(m) || IsMast(m) ? 2 : 1;
        /// A site's width along its wall: a blade's footprint is one cell (its W is the reach out over the street).
        public static float AlongW(AdMount m) => IsBlade(m) ? 1f : W(m);
        public static bool IsSmall(AdMount m) => W(m) * H(m) < 16f;
        public static bool IsRoof(AdMount m) => m == AdMount.RoofW || m == AdMount.RoofU;
        public static bool IsMast(AdMount m) => m == AdMount.MastV || m == AdMount.MastS;
        public static bool IsCorner(AdMount m) => m == AdMount.CornerV || m == AdMount.CornerW;

        public static readonly string[] MountNames = { "wall_v", "wall_w", "wall_u", "wall_s", "roof_w", "roof_u", "mast_v", "mast_s", "corner_v", "corner_w", "sign", "wall_t", "wall_p", "neon", "blade", "blade_n" };
        public static bool TryMount(string s, out AdMount m)
        {
            for (int i = 0; i < MountNames.Length; i++) if (MountNames[i] == s) { m = (AdMount)i; return true; }
            m = default; return false;
        }
        public static string NameOf(AdMount m) => MountNames[(int)m];

        // ---- the rules (visual plan section 3 and the ASSET-117 anchor rules)
        public const int LaneHalfSlum = 8;             // the 16 m fight lane of a 20 m street
        public const float WallFill = 0.7f;            // a board is at most 70 percent of its wall run
        public const int BottomLo = 8, BottomHi = 14, NeonLo = 3, NeonHi = 7, LaneClear = 11;  // a wall board's bottom edge over the street: above the shopfront band
        public const int EdgeMargin = 1;               // whole cells of wall kept free past each end of the board (the spec's 1.5 m, to whole cells)
        public const float TopKeep = 1.5f;             // metres of wall kept above the board
        public const int MastBodyAir = 13;             // a mast's box of air: 5 cells along, 3 deep, this tall
        public const float MastOutLo = 5f, MastOutHi = 5.5f;   // a mast's footing stands on the 13 m line: 5 m outside the 8 m lane half width, 3 m past the kerb (a cell's middle is 13.5)
        public const float MastGap = 24f;              // at most one mast per kerb run per 24 m
        public const float LargeSpan = 60f;            // at most one large site per 60 m of street
        public const float FaceFactionGap = 40f;   // two different factions on one wall face stand 40 m or more apart (slice 3a)
        public const float FaceGap = 40f;              // no two sites with opposite normals within 40 m across a street
        public const float ServedGap = 120f;           // every arterial has a site at least every 120 m
        public const float StandOff = 0.6f;            // a wall board's face off its wall: Proud * 0.5 + 0.05 + KitStand
        public const float KitStand = 0.3f;            // a kit frame stands this much farther off its wall (UndercityAdScreens.KitStand): in the keep-out boxes
        public const float SignGap = 48f;              // a wayfinding sign at least every 48 m under the deck
        public const float RelayRing = 8f, VaultRing = 12f;   // a relay's (its 7 m splice reach and a metre) and a vault's clear radius (the plan: no site inside a relay ring or on a vault spot)

        /// The streets the sites serve. The avenue's lane is the whole rect (its walls are far off).
        public static readonly AdStreet[] Streets =
        {
            new AdStreet { Id = "z87", AlongX = true, Axis = 97, Half = 10, LaneHalf = LaneHalfSlum, A0 = 0, A1 = 515 },
            new AdStreet { Id = "z195", AlongX = true, Axis = 205, Half = 10, LaneHalf = LaneHalfSlum, A0 = 0, A1 = 515 },
            new AdStreet { Id = "z301", AlongX = true, Axis = 311, Half = 10, LaneHalf = LaneHalfSlum, A0 = 0, A1 = 515 },
            new AdStreet { Id = "z408", AlongX = true, Axis = 418, Half = 10, LaneHalf = LaneHalfSlum, A0 = 0, A1 = 515 },
            new AdStreet { Id = "x440", AlongX = false, Axis = 450, Half = 10, LaneHalf = LaneHalfSlum, A0 = 0, A1 = 512 },
            new AdStreet { Id = "avenue", AlongX = false, Axis = 347, Half = 41, LaneHalf = 41, A0 = 0, A1 = 512 },
        };
        /// The arterials the 120 m rule runs over (the Market Cut and the plazas need one site each, not a spacing).
        public static readonly string[] Arterials = { "z87", "z195", "z301", "z408", "x440", "avenue" };
        public static readonly string[] Plazas = { "market", "podium", "cut" };
        /// The 8 X junctions: each EW street's centre line crossing x 440 and the avenue.
        public static readonly int[] JunctionZ = { 97, 205, 311, 418 };

        public static bool TryStreet(string id, out AdStreet s)
        {
            foreach (var a in Streets) if (a.Id == id) { s = a; return true; }
            s = default; return false;
        }

        // ---- reading
        public static List<AdSite> Read(MapSpec spec)
        {
            var list = new List<AdSite>();
            if (spec == null || !spec.Ext.TryGetValue(ExtName, out var items)) return list;
            var ids = new HashSet<string>();
            foreach (var it in items)
            {
                string ms = it.Str("mount"); if (!TryMount(ms, out var m)) throw new FormatException("ext.ads: unknown mount '" + ms + "'");
                var s = new AdSite { Id = it.Str("id"), Mount = m, X = it.Int("x"), Y = it.Int("y"), Z = it.Int("z"), Dir = it.Int("dir"), Street = it.Str("street"), Fac = it.Str("fac"), Word = it.Str("word", null), Bld = it.Str("bld", null), Place = it.Str("place", null), Arrow = it.Str("arrow", null), Group = it.Str("group", null), Gi = it.Int("gi", 0), Lift = it.Int("lift", 0), Dp = it.Int("dp", 0) };
                if (!ids.Add(s.Id)) throw new FormatException("ext.ads: duplicate id " + s.Id);
                if (s.Fac != "state" && s.Fac != "corp") throw new FormatException("ext.ads " + s.Id + ": fac is state or corp");
                if (IsCorner(m) ? (s.Dir < 4 || s.Dir > 7) : (s.Dir < 0 || s.Dir > 3)) throw new FormatException("ext.ads " + s.Id + ": dir " + s.Dir + " does not fit the mount");
                if (m == AdMount.Sign && string.IsNullOrEmpty(s.Word)) throw new FormatException("ext.ads " + s.Id + ": a sign names its word");
                if (m == AdMount.Sign && (string.IsNullOrEmpty(s.Place) || s.Arrow != "L" && s.Arrow != "R" && s.Arrow != "U" && s.Arrow != "UL" && s.Arrow != "UR" && s.Arrow != "DL" && s.Arrow != "DR")) throw new FormatException("ext.ads " + s.Id + ": a sign names its place and an arrow L, R, U, UL, UR, DL or DR");
                list.Add(s);
            }
            return list;
        }

        /// The sites of each group, in file order (the first, Gi 0, is the lowest). A site with no group is not in the table.
        public static Dictionary<string, List<AdSite>> Groups(List<AdSite> all)
        {
            var r = new Dictionary<string, List<AdSite>>();
            foreach (var s in all) if (!string.IsNullOrEmpty(s.Group)) { if (!r.TryGetValue(s.Group, out var l)) r[s.Group] = l = new List<AdSite>(); l.Add(s); }
            return r;
        }

        public static List<AdSite> Signs(List<AdSite> all) { var r = new List<AdSite>(); foreach (var s in all) if (s.Mount == AdMount.Sign) r.Add(s); return r; }
        public static List<AdSite> Ads(List<AdSite> all) { var r = new List<AdSite>(); foreach (var s in all) if (s.Mount != AdMount.Sign) r.Add(s); return r; }

        // ---- geometry helpers
        public static readonly int[] DX = { 1, -1, 0, 0 }, DZ = { 0, 0, 1, -1 };

        static bool Solid(VoxelGrid g, int x, int y, int z) => g.Get(x, y, z) != 0;

        /// A wall cell of normal (nx, nz) at (x, y, z): solid, with the two cells out of it open.
        static bool Face(VoxelGrid g, int x, int y, int z, int nx, int nz) => Solid(g, x, y, z) && !Solid(g, x + nx, y, z + nz) && !Solid(g, x + 2 * nx, y, z + 2 * nz);

        /// The whole cells a width w centred on c covers: [lo, hi] (a 5 m board on 100 covers 97..102 with its edge cells half full).
        public static void Cells(float c, float w, out int lo, out int hi)
        {
            lo = (int)Math.Floor(c - w * 0.5f + 1e-3f); hi = (int)Math.Ceiling(c + w * 0.5f - 1e-3f) - 1;
        }

        /// The metres from the street's centre line to a point (x, z), across the street, and along it.
        public static float Across(in AdStreet st, float x, float z) => Math.Abs((st.AlongX ? z : x) - st.Axis);
        public static float Along(in AdStreet st, float x, float z) => st.AlongX ? x : z;

        /// A wall of cells [a0, a1] along its axis at the rows y0..y1-1 on the plane: the normal dir (0..3), the plane coordinate. True when every cell is a face cell.
        static bool WallRows(VoxelGrid g, int dir, int plane, int a0, int a1, int y0, int y1)
        {
            int nx = DX[dir], nz = DZ[dir]; bool alongZ = nx != 0;
            int behind = (nx > 0 || nz > 0) ? plane - 1 : plane;
            for (int a = a0; a <= a1; a++)
                for (int y = y0; y < y1; y++)
                {
                    int x = alongZ ? behind : a, z = alongZ ? a : behind;
                    if (!Face(g, x, y, z, nx, nz)) return false;
                }
            return true;
        }

        /// The cells of unbroken wall along its axis at the board's rows, grown from the board's middle both ways.
        static int RunAt(VoxelGrid g, int dir, int plane, int centre, int y0, int y1)
        {
            int lo = centre, hi = centre;
            if (!WallRows(g, dir, plane, centre, centre, y0, y1)) return 0;
            while (hi - lo < 80 && WallRows(g, dir, plane, lo - 1, lo - 1, y0, y1)) lo--;
            while (hi - lo < 80 && WallRows(g, dir, plane, hi + 1, hi + 1, y0, y1)) hi++;
            return hi - lo + 1;
        }

        static int WallTop(VoxelGrid g, int dir, int plane, int a0, int a1, int y0)
        {
            int y = y0;
            while (y < g.H - 1 && WallRows(g, dir, plane, a0, a1, y, y + 1)) y++;
            return y;
        }

        /// The first reason a board of w by h metres, its bottom at y, centred at c along a wall of normal dir on the plane, does not stand on that wall, or null (the same rules the sites keep,
        /// for any board: the audit of the boards already in the game uses it). run is the wall's unbroken run at the board's rows, top the top row of the wall over it; plate: a pillar shaft, no run rule.
        public static string WallBoard(VoxelGrid g, int dir, int plane, float c, float w, int y, float h, bool plate, out int run, out int top)
        {
            run = 0; top = 0;
            Cells(c, w, out int a0, out int a1); int y0 = y, y1 = y + (int)Math.Ceiling(h - 1e-3f);
            if (!WallRows(g, dir, plane, a0, a1, y0, y1)) return "the wall behind is not solid (or its front not open) over the board";
            if (plate) return null;
            run = RunAt(g, dir, plane, (a0 + a1) / 2, y0, y1);
            if (w > run * WallFill + 1e-3f) return "the board is " + w + " m on a wall run of " + run + " m (over 70 percent)";
            if (!WallRows(g, dir, plane, a0 - EdgeMargin, a0 - 1, y0, y1) || !WallRows(g, dir, plane, a1 + 1, a1 + EdgeMargin, y0, y1)) return "the board is within 1 m of the wall's end";
            top = y1; while (top < g.H - 1 && WallRows(g, dir, plane, a0, a1, top, top + 1)) top++;
            if (top < y1 + TopKeep) return "less than 1.5 m of wall over the board (wall top " + top + ")";
            if (h > 0.7f * top + 1e-3f) return "the board is over 70 percent of the wall's height";
            return null;
        }

        /// The unbroken wall run (m) a wall site stands on, at its own rows (0 for any other mount or a site not on a wall).
        public static int WallRun(VoxelGrid g, in AdSite s)
        {
            if (!IsWall(s.Mount) && !IsBlade(s.Mount)) return 0;
            bool alongZ = DX[s.Dir] != 0; float c = alongZ ? s.Z : s.X; int plane = alongZ ? s.X : s.Z;
            Cells(c, AlongW(s.Mount), out int a0, out int a1);
            return RunAt(g, s.Dir, plane, (a0 + a1) / 2, s.Y, s.Y + (int)Math.Ceiling(H(s.Mount) - 1e-3f));
        }

        /// The floor top (m) in front of a board: the rows of solid from the grid's row 0 up in the column just out of the wall at the board's middle (a street is 1, the podium 21).
        /// A mast stands on its own footing (its Y). Board heights are counted from this, never from row 0.
        public static int FloorOf(VoxelGrid g, in AdSite s)
        {
            if (IsMast(s.Mount)) return s.Y;
            int x, z;
            if (IsCorner(s.Mount))
            {
                int sx = (s.Dir == 4 || s.Dir == 5) ? 1 : -1, sz = (s.Dir == 4 || s.Dir == 6) ? 1 : -1;
                int bx = sx > 0 ? s.X - 1 : s.X, bz = sz > 0 ? s.Z - 1 : s.Z;
                int fa = ColumnTop(g, bx, bz + sz), fb = ColumnTop(g, bx + sx, bz);   // in front of wing A and of wing B: the higher floor counts
                return Math.Max(fa, fb);
            }
            else
            {
                int nx = DX[s.Dir], nz = DZ[s.Dir]; bool alongZ = nx != 0; int front = (nx > 0 || nz > 0) ? (alongZ ? s.X : s.Z) : (alongZ ? s.X : s.Z) - 1;
                int along = alongZ ? s.Z : s.X;
                x = alongZ ? front : along; z = alongZ ? along : front;
            }
            return ColumnTop(g, x, z);
        }

        static int ColumnTop(VoxelGrid g, int x, int z) { int top = 0; while (top < g.H - 1 && Solid(g, x, top, z)) top++; return top; }

        /// A wall or corner board's bottom over the floor in front of it (the 8 to 14 m rule).
        public static int HeightOver(VoxelGrid g, in AdSite s) => s.Y - FloorOf(g, s);

        /// The first reason a site's own geometry is wrong against the grid, or null: its wall solid over the whole board with air in front, the bottom 8 to 14 m, the board at most
        /// 70 percent of the wall run and clear of the run's ends, 1.5 m of wall kept over it, a mast on open floor with its box of air, a corner with both wings on solid walls.
        public static string Geometry(VoxelGrid g, in AdSite s)
        {
            float w = W(s.Mount), h = H(s.Mount);
            if (IsWall(s.Mount) || s.Mount == AdMount.Sign)
            {
                bool sign = s.Mount == AdMount.Sign;
                bool alongZ = DX[s.Dir] != 0; float c = alongZ ? s.Z : s.X; int plane = alongZ ? s.X : s.Z;
                if (s.Mount == AdMount.Neon) { int over = s.Y - FloorOf(g, s); if (over < NeonLo || over > NeonHi) return "a shopfront neon starts " + over + " m over the floor, outside 3 to 7"; }
                else if (!sign && s.Gi == 0) { int over = s.Y - FloorOf(g, s); if (over < BottomLo || over > BottomHi) return "bottom " + over + " m over the floor in front is outside 8 to 14"; }
                return WallBoard(g, s.Dir, plane, c, w, s.Y, h, sign, out _, out _);
            }
            if (IsBlade(s.Mount))
            {
                bool alongZ = DX[s.Dir] != 0; float c = alongZ ? s.Z : s.X; int plane = alongZ ? s.X : s.Z; int over = s.Y - FloorOf(g, s);
                if (s.Gi == 0 && (over < BottomLo || over > BottomHi)) return "blade bottom " + over + " m over the floor in front is outside 8 to 14";
                if (TryStreet(s.Street, out var st))
                {
                    float off = Math.Abs(plane - st.Axis);
                    if (off - W(s.Mount) < st.LaneHalf - 1e-3f && over < LaneClear) return "a blade reaching over the lane hangs " + over + " m up (11 m or more)";
                }
                return WallBoard(g, s.Dir, plane, c, 1f, s.Y, H(s.Mount), false, out _, out _);
            }
            if (IsCorner(s.Mount))
            {
                int sx = (s.Dir == 4 || s.Dir == 5) ? 1 : -1, sz = (s.Dir == 4 || s.Dir == 6) ? 1 : -1;
                int bx = sx > 0 ? s.X - 1 : s.X, bz = sz > 0 ? s.Z - 1 : s.Z;   // the building's corner cell
                { int sx0 = (s.Dir == 4 || s.Dir == 5) ? 1 : -1, sz0 = (s.Dir == 4 || s.Dir == 6) ? 1 : -1, bx0 = sx0 > 0 ? s.X - 1 : s.X, bz0 = sz0 > 0 ? s.Z - 1 : s.Z;
                  foreach (int fl in new[] { ColumnTop(g, bx0, bz0 + sz0), ColumnTop(g, bx0 + sx0, bz0) })   // both wings: each 8 to 14 m over the floor in front of it
                  { int over = s.Y - fl; if (over < BottomLo || over > BottomHi) return "bottom " + over + " m over the floor in front of a wing is outside 8 to 14"; } }
                int y0 = s.Y, y1 = s.Y + (int)Math.Ceiling(h - 1e-3f); int wing = (int)Math.Ceiling(w - 1e-3f);
                for (int y = y0; y < y1; y++)
                {
                    if (!Solid(g, bx, y, bz)) return "no building corner at the mount";
                    if (Solid(g, bx + sx, y, bz) || Solid(g, bx, y, bz + sz) || Solid(g, bx + sx, y, bz + sz)) return "the corner is not an outer corner";
                    // wing A: normal along z, cells running back along x from the corner; wing B: normal along x, cells running back along z
                    for (int i = 0; i < wing; i++)
                    {
                        if (!Face(g, bx - sx * i, y, bz, 0, sz)) return "wing A is not a solid face";
                        if (!Face(g, bx, y, bz - sz * i, sx, 0)) return "wing B is not a solid face";
                    }
                }
                // each wing at most 70 percent of its wall run (the run past the wing)
                int runA = 0, runB = 0;
                for (int i = 0; i < 80 && Face(g, bx - sx * i, y0, bz, 0, sz); i++) runA++;
                for (int i = 0; i < 80 && Face(g, bx, y0, bz - sz * i, sx, 0); i++) runB++;
                if (w > runA * WallFill + 1e-3f || w > runB * WallFill + 1e-3f) return "a wing is over 70 percent of its wall (runs " + runA + " and " + runB + ")";
                return null;
            }
            if (IsMast(s.Mount))
            {
                int nx = DX[s.Dir], nz = DZ[s.Dir];
                if (s.Y < 1 || !Solid(g, s.X, s.Y - 1, s.Z) || Solid(g, s.X, s.Y, s.Z)) return "the footing is not on open floor";
                for (int al = -2; al <= 2; al++)
                    for (int dp = -1; dp <= 1; dp++)
                    {
                        int x = s.X + (nx != 0 ? dp * nx : al), z = s.Z + (nz != 0 ? dp * nz : al);
                        if (!Solid(g, x, s.Y - 1, z)) return "no floor under the mast's box";
                        for (int y = s.Y; y < s.Y + MastBodyAir + s.Lift; y++) if (Solid(g, x, y, z)) return "the mast's box of air is blocked at " + x + "," + y + "," + z;
                    }
                return null;
            }
            if (IsRoof(s.Mount)) return "roof boards are not placed on the Undercity yet";
            return "unknown mount";
        }

        /// The room each ad site takes in the world, as boxes (x0, y0, z0, x1, y1, z1 in metres): a wall board's frame and a metre round it, a corner wrap's two wings, a mast's footing
        /// and body. Other dressing (the State's pole and roof boards of Billboards.Place) keeps out of them. Signs are left out (they hang on the pillars).
        public static List<float[]> Boxes(List<AdSite> sites)
        {
            var list = new List<float[]>(); const float Frame = 2.4f, Pad = 1.5f;
            foreach (var s in sites)
            {
                float w = W(s.Mount), h = H(s.Mount);
                if (s.Mount == AdMount.Sign) continue;
                if (IsBlade(s.Mount)) list.Add(WallBox(s.Dir, s.X, s.Z, 1f, s.Y, H(s.Mount), W(s.Mount) + 1.2f, 1.5f));
                else if (IsWall(s.Mount)) list.Add(WallBox(s.Dir, s.X, s.Z, w, s.Y, h, s.Mount == AdMount.Neon ? 0.5f : Frame + KitStand + s.Dp * 0.1f, s.Mount == AdMount.Neon ? 0.5f : Pad));
                else if (IsCorner(s.Mount))
                {
                    int sx = (s.Dir == 4 || s.Dir == 5) ? 1 : -1, sz = (s.Dir == 4 || s.Dir == 6) ? 1 : -1;
                    list.Add(WallBox(sz > 0 ? 2 : 3, s.X - sx * w * 0.5f, s.Z, w, s.Y, h, Frame, Pad));   // wing A: normal along z, running back along x
                    list.Add(WallBox(sx > 0 ? 0 : 1, s.X, s.Z - sz * w * 0.5f, w, s.Y, h, Frame, Pad));   // wing B: normal along x, running back along z
                }
                else if (IsMast(s.Mount)) list.Add(new[] { s.X + 0.5f - 2.5f, (float)s.Y, s.Z + 0.5f - 2.5f, s.X + 0.5f + 2.5f, s.Y + MastBodyAir + s.Lift, s.Z + 0.5f + 2.5f });
            }
            return list;
        }

        static float[] WallBox(int dir, float x, float z, float w, int y, float h, float depth, float pad)
        {
            float nx = DX[dir], nz = DZ[dir], hw = w * 0.5f + pad;
            float x0 = nx != 0 ? Math.Min(x, x + nx * depth) : x - hw, x1 = nx != 0 ? Math.Max(x, x + nx * depth) : x + hw;
            float z0 = nz != 0 ? Math.Min(z, z + nz * depth) : z - hw, z1 = nz != 0 ? Math.Max(z, z + nz * depth) : z + hw;
            return new[] { x0, y - 1f, z0, x1, y + h + 1f, z1 };
        }

        /// The point of a site on the flat (metres x z) used for spacing and facing checks: the board's centre on its wall, the corner's edge, the mast's footing centre.
        public static void Centre(in AdSite s, out float x, out float z)
        {
            x = s.X; z = s.Z;
            if (IsMast(s.Mount)) { x += 0.5f; z += 0.5f; }
            else if (s.Mount == AdMount.Sign) { x -= DX[s.Dir]; z -= DZ[s.Dir]; }   // a sign sits on its pillar's face: the pillar's core is a metre behind
        }
    }
}
