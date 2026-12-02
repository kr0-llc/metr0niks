using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Runtime.Dressing
{
    // S8 of the Undercity look swarm (kr0 2026-11-23: "the State sits over the district with weight, and it is watching"). The State's dressing,
    // placement only: a dark brutalist fortress on the government podium (splayed plinth legs along the west wall, command masses on legs over
    // free slab), the vault annex clad in State gunmetal (no Krew pink or cyan), camera masts with a slow sight cone at the crossings, along the
    // overpass and on megablock roofs, drone docks on megablock roofs and State screens on megablock faces. View only and dressing only
    // (kr0, question 2): nothing here detects, blocks, collides, hashes or reads the sim's streams; every pick is a pure function of the grid and
    // the position. The cameras are not the sim's vault cameras (VaultFx: red lens, red cone): a pale white lens and a pale warm cone that never
    // change colour. `UndercityState.Plan(district)` is what the view (UndercityState.View.cs) builds and the tests read.
    public enum StKind : byte { Leg, Fortress, Mast, Dock, Screen, Banner }

    public struct StPiece
    {
        public StKind Kind;
        public Vector3 Pos;       // world: the piece's origin (foot centre; a leg's wall plane)
        public float Yaw;         // degrees about +Y: local +Z (out of the wall) points along (sin, cos)
        public float Scale;       // uniform
        public float ScaleZ;      // depth factor (a leg's reach into the street), 1 otherwise
        public int Word;          // a screen's line in StateWords
        public Vector3 Size;      // a screen's width, height (uniform Scale carries it); a dock's pad
    }

    public struct StCam
    {
        public Vector3 Head;      // the pivot of the head, world
        public float Yaw;         // the base heading, degrees
        public float Phase, Period, Sweep;   // the slow sweep: yaw + Sweep sin(2 pi (t / Period + Phase))
        public int Site;          // 0 crossing, 1 overpass, 2 megablock roof
    }

    public struct StQuad { public Vector3 A, B, C, D, N; public byte Tone; }   // a wall panel; Tone 0..2 value steps, 3 slot (glow)

    public sealed class StPlan
    {
        public readonly List<StPiece> Pieces = new List<StPiece>();
        public readonly List<StCam> Cams = new List<StCam>();
        public readonly List<StQuad> Clad = new List<StQuad>();      // the annex's skin: panels, and slot quads (Tone 3)
        public readonly List<Bounds> CladBoxes = new List<Bounds>();  // pilasters and cornices (centre and size; axis aligned)
        public readonly List<Bounds> Rim = new List<Bounds>();        // the red strip along the podium's west rim (glow)
        public int Legs, Fortresses, Banners, Docks, Screens, Annexes, Crossings, Overpass, Roofs, SlabRow, CladFaces;
        public int Count(StKind k) { int n = 0; foreach (var p in Pieces) if (p.Kind == k) n++; return n; }
    }

    public static class UndercityState
    {
        // ---- the look: the State palette (art/bible.md State family: red, gunmetal, white, grey, sodium orange; never pink or cyan)
        public const string Gunmetal = "5b6272", GunmetalLift = "646c7c", GunmetalDeep = "3e4350", Concrete = "9a9ea9", State = "e5301e", Lens = "f4f0e6";
        public static bool Enabled = true;
        /// kr0 dropped the ASSET-104 State kit (Review Desk 2026-11-29, then "Pull them out"): the fortress, legs, masts, camera heads, docks,
        /// banners, screens and the annex skin are no longer built (UndercityStateView). Enabled still gives the podium its State civic paint.
        public static bool KitShown = false;
        /// The podium deck as State concrete (DistrictView.Kit.cs paints the Podium ink material with it on the Undercity; view only, no voxel or map change).
        public const string DeckGrey = "6a7080";

        /// The State civic look for the podium's building inks (round 4): pale concrete, gunmetal and white, small red and sodium accents, no pink and
        /// no cyan. DistrictView.Kit.cs paints the Podium band's ink materials with it on the Undercity (view only: the voxels keep their inks).
        /// null: this ink keeps its colour. The glow inks take it as their emission too.
        public static string PodiumRole(byte ink)
        {
            switch (ink)
            {
                case Hardlight.Gen.Ink.Glass: return "a9adb8";      // pale concrete
                case Hardlight.Gen.Ink.Stone: return "b3b6bf";
                case Hardlight.Gen.Ink.Cream: return "c4c3c6";
                case Hardlight.Gen.Ink.Indigo: return "4b515c";     // gunmetal
                case Hardlight.Gen.Ink.Slate: return "5b6272";
                case Hardlight.Gen.Ink.AwnTeal: return "3e4350";
                case Hardlight.Gen.Ink.AwnRed: return "b8283c";     // State red
                case Hardlight.Gen.Ink.Magenta: return "e5301e";   // round 3: State red (c8283c read pink in the glare)
                case Hardlight.Gen.Ink.NeonPink: return "e5301e";
                case Hardlight.Gen.Ink.NeonCyan: return "ff9a2e";   // sodium
                case Hardlight.Gen.Ink.WinCyan: return "efe9d8";    // a white window
                case Hardlight.Gen.Ink.Holo: return "efe9d8";       // round 3: the hospital sign's cross is white on the State podium, never Krew cyan (its glow takes this as emission)
                case Hardlight.Gen.Ink.Tram: return "d8d8dc";
                default: return null;
            }
        }

        // ---- sizes the plan keeps clear (metres)
        public const int LegEvery = 22, LegReach = 2, Margin = 6;
        public const float LegScaleZ = 0.62f;                       // 2.45 m of foot, 1.5 m of it into the street
        public const int FortressW = 36, FortressD = 32, FortressH = 34;   // st-fortress bounds, rotated to face -x: 32 along x, 36 along z
        public const float FortressScale = 2.0f, FortressDepth = 0.8f;   // megablock scale: 70 m wide, 64 m tall, 48 m deep, a wall of them along the west edge
        public const int MaxFortresses = 7;
        public const float BannerY = 22f, BannerFront = 14.62f, BannerSink = 3f;   // the banner's centre height and the mass's front plane in the piece frame; sunk 3 m
        public const int MaxCrossings = 12, MaxOverpass = 8, MaxRoofMasts = 10, MaxDocks = 10, MaxScreens = 6;   // the district is capped at 146 lit signs: the State screens are few, on street-facing megablock faces only
        public const float MastHeight = 10.4f;                      // st-mast; the head pivot is MastHead above the foot
        public const float MastHead = 10.2f;

        /// The State's screen lines (the existing State board words, SignWords.All): English only until the lore-writer's text arrives
        /// (the font has no simplified Chinese). Placeholders, listed in notes.md.
        public static readonly string[] StateWords = { "UNITY IS MANDATORY", "THE STATE LOVES YOU", "SAFETY IS EVERYONE'S DUTY", "MANY FACES" };

        // ---- pure helpers
        public static int Hash(int a, int b, int c)
        {
            unchecked
            {
                uint h = 0x9E3779B1u ^ (uint)a * 0x85EBCA6Bu; h ^= h >> 15; h *= 0xC2B2AE35u;
                h ^= (uint)b * 0x27D4EB2Fu; h ^= h >> 13; h *= 0x165667B1u;
                h ^= (uint)c * 0x9E3779B9u; h ^= h >> 16;
                return (int)(h & 0x7FFFFFFF);
            }
        }

        /// The highest solid row of a column at or under yMax, or -1.
        public static int Top(VoxelGrid g, int x, int z, int yMax)
        {
            if (x < 0 || z < 0 || x >= g.W || z >= g.D) return -1;
            for (int y = Math.Min(yMax, g.H - 1); y >= 0; y--) if (g.Get(x, y, z) != 0) return y;
            return -1;
        }

        static bool AirBox(VoxelGrid g, int x0, int z0, int x1, int z1, int y0, int y1)
        {
            for (int y = y0; y <= y1; y += 2)
                for (int z = z0; z <= z1; z += 2)
                    for (int x = x0; x <= x1; x += 2) if (g.Get(x, y, z) != 0) return false;
            return true;
        }

        /// World yaw (degrees) that points local +Z along direction d (0 +x, 1 -x, 2 +z, 3 -z).
        public static float YawOf(int d) => d == 0 ? 90f : d == 1 ? 270f : d == 2 ? 0f : 180f;
        public static readonly int[] DX = { 1, -1, 0, 0 }, DZ = { 0, 0, 1, -1 };

        public static StPlan Plan(District d)
        {
            var p = new StPlan();
            if (d == null || d.Level == null || d.Level.Profile != ProfileId.Undercity || d.Level.Under == null || !d.Level.Under.Kit) return p;
            var lv = d.Level; var g = d.Grid;
            p.SlabRow = SlabRow(g, lv);
            Podium(p, g, lv);
            Annex(p, g, lv);
            Crossings(p, g, lv);
            Overpass(p, g, lv);
            Megablocks(p, d, g, lv);
            return p;
        }

        // ---- the podium slab: the row every plain slab column tops out at (the minimum over a sample, so a tower column never raises it)
        public static int SlabRow(VoxelGrid g, RaidLevel lv)
        {
            int best = int.MaxValue;
            for (int z = 8; z < g.D; z += 37)
                for (int x = lv.PodX + 4; x < g.W; x += 29)
                {
                    int t = Top(g, x, z, RaidGen.PodY + 3);
                    if (t >= 1 && t < best) best = t;
                }
            return best == int.MaxValue ? RaidGen.PodY : best;
        }

        // ================================================================================================== the fortress
        static void Podium(StPlan p, VoxelGrid g, RaidLevel lv)
        {
            int slab = p.SlabRow; float surf = slab + 1f;
            // (a) plinth legs on the west wall: a leg every 22 m where the wall is plain (solid under the slab, air for 3 m in front to the
            //     deck height, and not on the grand stair or the skybridge landing)
            int px = lv.PodX;
            for (int z = 14; z < g.D - 14; z += LegEvery)
            {
                int zz = z + (Hash(px, z, 7) % 5) - 2;
                if (zz > lv.StairSt - 6 && zz < lv.StairSt + RaidGen.St + 6) continue;
                bool ok = true;
                for (int dz = -3; dz <= 3 && ok; dz++)
                    for (int y = 1; y <= slab + 1 && ok; y += 1)
                    {
                        if (g.Get(px, y, zz + dz) == 0 && y <= slab) ok = false;                                  // the wall is not whole here
                        for (int dx = 1; dx <= 3 && ok; dx++) if (g.Get(px - dx, y, zz + dz) != 0) ok = false;      // something stands in front
                    }
                if (!ok) continue;
                p.Pieces.Add(new StPiece { Kind = StKind.Leg, Pos = new Vector3(px, 1f, zz + 0.5f), Yaw = YawOf(1), Scale = 1f, ScaleZ = LegScaleZ });
                p.Legs++;
            }
            // (b) command masses on legs over free slab: two, one each side of the plaza, where a whole footprint is bare slab
            var ex = lv.Extract; int pc = lv.PlazaSt + RaidGen.St / 2;
            var tops = new short[g.W - px, g.D];
            for (int x = px; x < g.W; x++) for (int z = 0; z < g.D; z++) tops[x - px, z] = (short)Top(g, x, z, g.H - 1);
            int halfX = Mathf.CeilToInt(15f * FortressScale * FortressDepth) + 2, halfZ = Mathf.CeilToInt(17.4f * FortressScale) + 2;
            // a continuous run along the west edge toward the slums: a target every one mass width, each takes the nearest bare footprint within
            // 36 m of it (so the gaps stay small); the plaza, the stair approach, the extraction disc and the other podium buildings stay clear
            var targets = new List<Vector2>();
            for (int z = halfZ + 4; z < g.D - halfZ - 4; z += 2 * halfZ - 4) targets.Add(new Vector2(px + halfX + 4, z));
            foreach (var tg in targets)
            {
                if (p.Fortresses >= MaxFortresses) break;
                float bestScore = float.MaxValue; int bx = -1, bz = -1;
                for (int cx = (int)tg.x; cx <= (int)tg.x + 36; cx += 2)
                    for (int cz = (int)tg.y - 36; cz <= (int)tg.y + 36; cz += 2)
                    {
                        if (cx < px + halfX + 2 || cx > g.W - halfX - 2 || cz < halfZ + 2 || cz > g.D - halfZ - 2) continue;
                        if (cx - halfX < px + 90 && Math.Abs(cz - pc) < 50 + halfZ) continue;                            // the hologram plaza and the stair approach stay open
                        if (ex != null && Math.Sqrt((cx - ex[0]) * (cx - ex[0]) + (cz - ex[2]) * (cz - ex[2])) < lv.ExtractR + 8 + 26) continue;
                        if (Hits(lv.Hospital, cx, cz, halfX, halfZ, 10) || Hits(lv.Station, cx, cz, halfX, halfZ, 10) || Hits(lv.Vault, cx, cz, halfX, halfZ, 10) || Hits(lv.Forecourt, cx, cz, halfX, halfZ, 10)) continue;
                        if (OverlapsMass(p, cx, cz, halfX, halfZ)) continue;
                        bool bare = true;
                        for (int x = cx - halfX; x <= cx + halfX && bare; x++)
                            for (int z = cz - halfZ; z <= cz + halfZ && bare; z++) if (tops[x - px, z] != slab) bare = false;   // whole footprint is slab: every leg foot and no overhang past the edge
                        if (!bare || !AirBox(g, cx - halfX, cz - halfZ, cx + halfX, cz + halfZ, slab + 1, slab + (int)(FortressH * FortressScale) + 2)) continue;
                        float score = (cx - tg.x) * (cx - tg.x) + 0.5f * (cz - tg.y) * (cz - tg.y);
                        if (score < bestScore) { bestScore = score; bx = cx; bz = cz; }
                    }
                if (bx < 0) continue;
                var pos = new Vector3(bx + 0.5f, surf, bz + 0.5f);
                p.Pieces.Add(new StPiece { Kind = StKind.Fortress, Pos = pos, Yaw = YawOf(1), Scale = FortressScale, ScaleZ = FortressDepth });
                p.Fortresses++;
                // every other mass carries the big flat red and white banner on its slum-facing front
                if ((p.Fortresses & 1) == 1)
                {
                    var at = pos + Quaternion.Euler(0f, YawOf(1), 0f) * new Vector3(0f, BannerY * FortressScale, BannerFront * FortressScale * FortressDepth - BannerSink);
                    p.Pieces.Add(new StPiece { Kind = StKind.Banner, Pos = at, Yaw = YawOf(1), Scale = FortressScale, ScaleZ = 1f });
                    p.Banners++;
                }
            }
            // (c) the red edge strip along the west rim of the slab (glow; where the rim is plain and the stair is not)
            int run0 = -1;
            for (int z = 4; z <= g.D - 4; z++)
            {
                bool rim = (z < lv.StairSt - 2 || z > lv.StairSt + RaidGen.St + 2) && g.Get(px, slab, z) != 0 && g.Get(px, slab + 1, z) == 0 && g.Get(px - 1, slab, z) == 0;
                if (rim && run0 < 0) run0 = z;
                if ((!rim || z == g.D - 4) && run0 >= 0)
                {
                    int len = z - run0; if (len >= 6) p.Rim.Add(new Bounds(new Vector3(px + 0.45f, surf + 0.05f, run0 + len * 0.5f), new Vector3(0.9f, 0.1f, len)));
                    run0 = -1;
                }
            }
        }

        static bool OverlapsMass(StPlan p, int cx, int cz, int hx, int hz)
        {
            foreach (var q in p.Pieces) if (q.Kind == StKind.Fortress && Math.Abs(q.Pos.x - cx) < 2 * hx - 4 && Math.Abs(q.Pos.z - cz) < 2 * hz - 4) return true;
            return false;
        }

        static bool Hits(int[] r, int cx, int cz, int hx, int hz, int pad)
            => r != null && r.Length >= 4 && cx + hx + pad > r[0] && cx - hx - pad < r[0] + r[2] && cz + hz + pad > r[1] && cz - hz - pad < r[1] + r[3];

        // ================================================================================================== the vault annex
        // The building each civic vault door is set in, as a State skin: gunmetal panels with thin red slots, pilasters and a cornice over its
        // street faces, so the Krew's pink and cyan windows no longer show on it. A skin 5 cm off the voxel face (dressing; the voxels keep
        // collision, sight and breaking); the door itself and the posters on it stay clear of it.
        public const float SkinOff = 0.05f, DoorClear = 6f;

        static void Annex(StPlan p, VoxelGrid g, RaidLevel lv)
        {
            foreach (var m in lv.Marks)
            {
                if (m.Kind != MarkKind.Vault || m.X < lv.AvB - 2 || m.X >= lv.PodX) continue;
                var set = Component(g, m);
                if (set == null || set.Count < 200) continue;
                p.Annexes++;
                Skin(p, g, set, m);
            }
        }

        static HashSet<int> Component(VoxelGrid g, Mark m)
        {
            int y0 = 1 + Math.Max(0, m.Y), sx = -1, sy = -1, sz = -1;
            for (int dx = -2; dx <= 3 && sx < 0; dx++) for (int dy = 0; dy <= 3 && sx < 0; dy++)
                    if (g.Get(m.X + dx, y0 + dy, m.Z) != 0 || g.Get(m.X + dx, 1 + dy, m.Z) != 0) { sx = m.X + dx; sy = g.Get(m.X + dx, y0 + dy, m.Z) != 0 ? y0 + dy : 1 + dy; sz = m.Z; }
            if (sx < 0) return null;
            int x0 = m.X - 4, x1 = m.X + 20, z0 = m.Z - 16, z1 = m.Z + 16, yMax = Math.Min(g.H - 1, 44);
            var set = new HashSet<int>(); var q = new Queue<int>();
            int Key(int x, int y, int z) => g.Index(x, y, z);
            set.Add(Key(sx, sy, sz)); q.Enqueue(Key(sx, sy, sz));
            int[] ox = { 1, -1, 0, 0, 0, 0 }, oy = { 0, 0, 1, -1, 0, 0 }, oz = { 0, 0, 0, 0, 1, -1 };
            while (q.Count > 0)
            {
                int k = q.Dequeue(); int x = k % g.W, z = (k / g.W) % g.D, y = k / (g.W * g.D);
                for (int i = 0; i < 6; i++)
                {
                    int nx = x + ox[i], ny = y + oy[i], nz = z + oz[i];
                    if (nx < x0 || nx > x1 || nz < z0 || nz > z1 || ny < 1 || ny > yMax) continue;   // row 0 is the street: a building never grows through it
                    if (g.Get(nx, ny, nz) == 0) continue;
                    int nk = Key(nx, ny, nz); if (set.Add(nk)) q.Enqueue(nk);
                }
            }
            return set;
        }

        // The exposed vertical faces of the set, merged into panels per plane (strips in y, then strips side by side), tiled 4 m for a quiet tone
        // change, with a thin slot every 12 m of height, a pilaster every 8 m and a cornice over the top.
        static void Skin(StPlan p, VoxelGrid g, HashSet<int> set, Mark door)
        {
            // face bitmap per (dir, plane): key = dir, plane coordinate; value: set of (u, y) along the face (u = z for x faces, x for z faces)
            var planes = new Dictionary<long, HashSet<int>>();
            foreach (int k in set)
            {
                int x = k % g.W, z = (k / g.W) % g.D, y = k / (g.W * g.D);
                for (int dir = 0; dir < 4; dir++)
                {
                    int nx = x + DX[dir], nz = z + DZ[dir];
                    if (g.Get(nx, y, nz) != 0) continue;
                    // the door and its poster field stay bare: within DoorClear of the mark on the plan and 8 m of its height
                    float fx = x + 0.5f - door.X, fz = z + 0.5f - door.Z;
                    if (Math.Abs(fx) <= DoorClear && Math.Abs(fz) <= DoorClear && y >= 1 && y <= 1 + door.Y + 8) continue;
                    int plane = dir < 2 ? (dir == 0 ? x + 1 : x) : (dir == 2 ? z + 1 : z);
                    int u = dir < 2 ? z : x;
                    long pk = (long)dir * 100000 + plane;
                    if (!planes.TryGetValue(pk, out var hs)) planes[pk] = hs = new HashSet<int>();
                    hs.Add(y * 4096 + u);
                    p.CladFaces++;
                }
            }
            var keys = new List<long>(planes.Keys); keys.Sort();
            foreach (long pk in keys)
            {
                int dir = (int)(pk / 100000), plane = (int)(pk % 100000); var hs = planes[pk];
                // strips: per u, runs in y
                var strips = new List<int[]>();   // u, y0, y1 (exclusive)
                var us = new SortedDictionary<int, List<int>>();
                foreach (int c in hs) { int y = c / 4096, u = c % 4096; if (!us.TryGetValue(u, out var l)) us[u] = l = new List<int>(); l.Add(y); }
                foreach (var kv in us)
                {
                    kv.Value.Sort(); int s = kv.Value[0], prev = s;
                    for (int i = 1; i <= kv.Value.Count; i++)
                    {
                        if (i < kv.Value.Count && kv.Value[i] == prev + 1) { prev = kv.Value[i]; continue; }
                        strips.Add(new[] { kv.Key, s, prev + 1 });
                        if (i < kv.Value.Count) { s = kv.Value[i]; prev = s; }
                    }
                }
                // merge neighbouring strips of the same y range into rectangles (u0, u1 exclusive, y0, y1)
                strips.Sort((a, b) => a[1] != b[1] ? a[1].CompareTo(b[1]) : a[2] != b[2] ? a[2].CompareTo(b[2]) : a[0].CompareTo(b[0]));
                var rects = new List<int[]>();
                foreach (var s in strips)
                {
                    var last = rects.Count > 0 ? rects[rects.Count - 1] : null;
                    if (last != null && last[2] == s[1] && last[3] == s[2] && last[1] == s[0]) last[1] = s[0] + 1;
                    else rects.Add(new[] { s[0], s[0] + 1, s[1], s[2] });
                }
                foreach (var r in rects) Panel(p, dir, plane, r[0], r[1], r[2], r[3]);
            }
        }

        // One merged rectangle of a plane as State panels. World y of grid row r is r (a row spans [r, r + 1]).
        static void Panel(StPlan p, int dir, float plane, int u0, int u1, int y0, int y1)
        {
            Vector3 n = new Vector3(DX[dir], 0, DZ[dir]);
            Vector3 along = dir < 2 ? Vector3.forward : Vector3.right;      // u runs along z for x faces, along x for z faces
            if (dir == 1 || dir == 2) along = -along;                       // viewer's right on the face
            float off = dir == 0 || dir == 2 ? SkinOff : -SkinOff;
            Func<float, float, Vector3> P = (u, y) =>
            {
                Vector3 b = dir < 2 ? new Vector3(plane + off, y, u) : new Vector3(u, y, plane + off);
                return b;
            };
            int tile = 4;
            for (int ua = u0; ua < u1; ua += tile)
                for (int ya = y0; ya < y1; ya += tile)
                {
                    int ub = Math.Min(u1, ua + tile), yb = Math.Min(y1, ya + tile);
                    byte tone = (byte)((ya / 12) & 1);   // a quiet change every 12 m of height, no checker
                    // the quad's corners in winding order seen from outside (normal n)
                    Vector3 a = P(ua, ya), b = P(ub, ya), c = P(ub, yb), d = P(ua, yb);
                    Vector3 cr = Vector3.Cross(b - a, d - a);
                    if (Vector3.Dot(cr, n) < 0) { var t = b; b = d; d = t; }
                    p.Clad.Add(new StQuad { A = a, B = b, C = c, D = d, N = n, Tone = tone });
                }
            // a thin red slot across every 12 m of height (9 m up the band), a pilaster every 8 m along, a cornice on the top edge
            int width = u1 - u0;
            for (int ys = y0 + 8; ys < y1 - 1; ys += 12)
            {
                if (width < 6) break;
                float so = off * 1.4f;
                Vector3 a = dir < 2 ? new Vector3(plane + so, ys, u0 + 1) : new Vector3(u0 + 1, ys, plane + so);
                Vector3 b = dir < 2 ? new Vector3(plane + so, ys, u1 - 1) : new Vector3(u1 - 1, ys, plane + so);
                Vector3 up = Vector3.up * 0.3f;
                Vector3 d = a + up;
                if (Vector3.Dot(Vector3.Cross(b - a, d - a), n) < 0) { var t = b; b = d; d = t; }
                p.Clad.Add(new StQuad { A = a, B = b, C = b + (d - a), D = d, N = n, Tone = 3 });
            }
            for (int ua = u0 + 3; ua < u1 - 1; ua += 8)
            {
                Vector3 c = dir < 2 ? new Vector3(plane + off * 6f, (y0 + y1) * 0.5f, ua + 0.5f) : new Vector3(ua + 0.5f, (y0 + y1) * 0.5f, plane + off * 6f);
                Vector3 s = dir < 2 ? new Vector3(0.5f, y1 - y0, 0.5f) : new Vector3(0.5f, y1 - y0, 0.5f);
                p.CladBoxes.Add(new Bounds(c, s));
            }
            if (y1 - y0 >= 8)
            {
                Vector3 c = dir < 2 ? new Vector3(plane + off * 12f, y1 + 0.2f, (u0 + u1) * 0.5f) : new Vector3((u0 + u1) * 0.5f, y1 + 0.2f, plane + off * 12f);
                Vector3 s = dir < 2 ? new Vector3(0.9f, 0.9f, u1 - u0 + 0.9f) : new Vector3(u1 - u0 + 0.9f, 0.9f, 0.9f);
                p.CladBoxes.Add(new Bounds(c, s));
            }
        }

        // ================================================================================================== camera masts
        static bool Street(VoxelGrid g, int x, int z)
        {
            if (g.Get(x, 0, z) == 0) return false;
            for (int y = 1; y <= 12; y++) if (g.Get(x, y, z) != 0) return false;
            return true;
        }

        /// The crossings of the Undercity's streets (bounding boxes of the cells whose street runs through in both axes for 34 m or more).
        public static List<int[]> FindCrossings(VoxelGrid g, int xMax)
        {
            int W = Math.Min(xMax, g.W), D = g.D;
            var open = new bool[W * D]; var rx = new short[W * D]; var rz = new short[W * D];
            for (int z = 0; z < D; z++) for (int x = 0; x < W; x++) open[z * W + x] = Street(g, x, z);
            for (int z = 0; z < D; z++)
            {
                int x = 0;
                while (x < W) { if (!open[z * W + x]) { x++; continue; } int s = x; while (x < W && open[z * W + x]) x++; for (int i = s; i < x; i++) rx[z * W + i] = (short)Math.Min(32000, x - s); }
            }
            for (int x = 0; x < W; x++)
            {
                int z = 0;
                while (z < D) { if (!open[z * W + x]) { z++; continue; } int s = z; while (z < D && open[z * W + x]) z++; for (int i = s; i < z; i++) rz[i * W + x] = (short)Math.Min(32000, z - s); }
            }
            var seen = new bool[W * D]; var res = new List<int[]>();
            for (int z0 = 0; z0 < D; z0++)
                for (int x0 = 0; x0 < W; x0++)
                {
                    int i0 = z0 * W + x0;
                    if (seen[i0] || !open[i0] || rx[i0] < 34 || rz[i0] < 34) continue;
                    int minX = x0, maxX = x0, minZ = z0, maxZ = z0, n = 0; var q = new Queue<int>(); q.Enqueue(i0); seen[i0] = true;
                    while (q.Count > 0)
                    {
                        int k = q.Dequeue(); int x = k % W, z = k / W; n++;
                        minX = Math.Min(minX, x); maxX = Math.Max(maxX, x); minZ = Math.Min(minZ, z); maxZ = Math.Max(maxZ, z);
                        for (int dd = 0; dd < 4; dd++)
                        {
                            int nx = x + DX[dd], nz = z + DZ[dd]; if (nx < 0 || nz < 0 || nx >= W || nz >= D) continue;
                            int nk = nz * W + nx; if (seen[nk] || !open[nk] || rx[nk] < 34 || rz[nk] < 34) continue;
                            seen[nk] = true; q.Enqueue(nk);
                        }
                    }
                    if (n >= 100) res.Add(new[] { minX, minZ, maxX + 1, maxZ + 1 });
                }
            return res;
        }

        static void Crossings(StPlan p, VoxelGrid g, RaidLevel lv)
        {
            var xs = FindCrossings(g, lv.PodX);
            xs.Sort((a, b) => Hash(a[0], a[1], 3).CompareTo(Hash(b[0], b[1], 3)));
            var taken = new List<Vector2>();
            foreach (var c in xs)
            {
                if (p.Crossings >= MaxCrossings) break;
                var mid = new Vector2((c[0] + c[2]) * 0.5f, (c[1] + c[3]) * 0.5f);
                bool near = false; foreach (var t in taken) if ((t - mid).sqrMagnitude < 70f * 70f) near = true;
                if (near) continue;
                // the corner with a building diagonally outside it (a convex corner), picked by hash from the four
                int start = Hash(c[0], c[1], 5) & 3;
                for (int k = 0; k < 4; k++)
                {
                    int corner = (start + k) & 3; bool east = (corner & 1) != 0, north = (corner & 2) != 0;
                    int cx = east ? c[2] - 1 : c[0], cz = north ? c[3] - 1 : c[1];
                    int ox = east ? 1 : -1, oz = north ? 1 : -1;
                    if (g.Get(cx + ox * 2, 3, cz + oz * 2) == 0) continue;                  // no building in the corner
                    if (g.Get(cx + ox, 3, cz) != 0 || g.Get(cx, 3, cz + oz) != 0) continue;   // the corner's own cells open (not a wall corner)
                    // the foot sits 1.2 m in from the corner cell's outer edges: in the 3 m margin of the junction, never in the 14 m lane
                    var foot = new Vector3(east ? c[2] - 1.2f : c[0] + 1.2f, 1f, north ? c[3] - 1.2f : c[1] + 1.2f);
                    float yaw = Mathf.Atan2(mid.x - foot.x, mid.y - foot.z) * Mathf.Rad2Deg;
                    AddMast(p, foot, yaw, 0);
                    taken.Add(mid); p.Crossings++;
                    break;
                }
            }
        }

        // ================================================================================================== the overpass
        static void Overpass(StPlan p, VoxelGrid g, RaidLevel lv)
        {
            if (lv.DeckW <= 4) return;
            int n = 0;
            for (int z = 36; z < g.D - 24 && n < MaxOverpass; z += 54)
            {
                int zz = z + (Hash(lv.DeckX, z, 9) % 9) - 4;
                int sx = (n & 1) == 0 ? lv.DeckX + 2 : lv.DeckX + lv.DeckW - 3;
                int top = Top(g, sx, zz, 24);
                if (top < RaidGen.DeckY - 1 || top > RaidGen.DeckY + 2) continue;
                bool ok = AirBox(g, sx - 1, zz - 1, sx + 1, zz + 1, top + 1, top + 14);
                for (int dz = -4; dz <= 4 && ok; dz += 2) if (Math.Abs(Top(g, sx, zz + dz, 24) - top) > 0) ok = false;   // a flat stretch of deck
                if (!ok) continue;
                float yaw = (n & 2) == 0 ? 0f : 180f;                  // along the deck, alternating
                AddMast(p, new Vector3(sx + 0.5f, top + 1f, zz + 0.5f), yaw, 1);
                n++; p.Overpass++;
            }
        }

        // ================================================================================================== megablocks: roof masts, docks, screens
        static void Megablocks(StPlan p, District d, VoxelGrid g, RaidLevel lv)
        {
            var lots = new List<UcLot>();
            foreach (var l in lv.Under.Lots)
                if (l.Kind == UcLotKind.Kit && l.Band == 4 && l.KX >= lv.AvB - 4 && l.KX < lv.PodX) lots.Add(l);
            lots.Sort((a, b) => Hash(a.KX, a.KZ, 11).CompareTo(Hash(b.KX, b.KZ, 11)));
            int masts = 0, docks = 0, screens = 0;
            foreach (var l in lots)
            {
                if (masts < MaxRoofMasts && RoofMast(p, g, l)) { masts++; p.Roofs++; }
                if (docks < MaxDocks && RoofDock(p, g, l)) docks++;
                if (screens < MaxScreens && Screen(p, g, l, screens)) screens++;
            }
        }

        static int RoofTop(VoxelGrid g, int x, int z) => Top(g, x, z, g.H - 1);

        static bool FlatRoof(VoxelGrid g, int cx, int cz, int hx, int hz, out int top, int clearUp)
        {
            top = RoofTop(g, cx, cz);
            if (top < 8) return false;
            for (int z = cz - hz; z <= cz + hz; z++) for (int x = cx - hx; x <= cx + hx; x++) if (RoofTop(g, x, z) != top) return false;
            return AirBox(g, cx - hx, cz - hz, cx + hx, cz + hz, top + 1, top + clearUp);
        }

        // A mast on the roof's edge: a flat 3 x 3 whose roof drops away within 3 m on the side it looks toward.
        static bool RoofMast(StPlan p, VoxelGrid g, UcLot l)
        {
            int start = Hash(l.KX, l.KZ, 21);
            for (int tries = 0; tries < 160; tries++)
            {
                int h = Hash(start, tries, 22);
                int x = l.KX + 2 + h % Math.Max(1, l.KW - 4), z = l.KZ + 2 + (h >> 10) % Math.Max(1, l.KD - 4);
                if (!FlatRoof(g, x, z, 1, 1, out int top, 14)) continue;
                for (int dir = 0; dir < 4; dir++)
                {
                    int ex = x + DX[dir] * 3, ez = z + DZ[dir] * 3;
                    int drop = top - RoofTop(g, ex, ez);
                    if (drop < 6) continue;
                    AddMast(p, new Vector3(x + 0.5f, top + 1f, z + 0.5f), YawOf(dir), 2);
                    return true;
                }
            }
            return false;
        }

        // A drone dock on a flat 11 x 11 of roof with 9 m clear over it, facing the nearest roof edge.
        static bool RoofDock(StPlan p, VoxelGrid g, UcLot l)
        {
            int start = Hash(l.KX, l.KZ, 31);
            for (int tries = 0; tries < 120; tries++)
            {
                int h = Hash(start, tries, 32);
                int x = l.KX + 6 + h % Math.Max(1, l.KW - 12), z = l.KZ + 6 + (h >> 10) % Math.Max(1, l.KD - 12);
                if (!FlatRoof(g, x, z, 5, 5, out int top, 9)) continue;
                int best = 0, bestDrop = -1;
                for (int dir = 0; dir < 4; dir++) { int drop = top - RoofTop(g, x + DX[dir] * 9, z + DZ[dir] * 9); if (drop > bestDrop) { bestDrop = drop; best = dir; } }
                p.Pieces.Add(new StPiece { Kind = StKind.Dock, Pos = new Vector3(x + 0.5f, top + 1.02f, z + 0.5f), Yaw = YawOf(best), Scale = 1f, ScaleZ = 1f });
                p.Docks++;
                return true;
            }
            return false;
        }

        /// A State screen on a street face of the lot: a 10 x 16 m case on 16 m of whole wall, 12 m or more above the street, with air out
        /// to 14 m in front (a street, not a courtyard). One per lot.
        static bool Screen(StPlan p, VoxelGrid g, UcLot l, int index)
        {
            const int Wd = 10, Hg = 16, Y0 = 13;
            int start = Hash(l.KX, l.KZ, 41);
            for (int k = 0; k < 4; k++)
            {
                int dir = (start + k) & 3;
                int along0 = dir < 2 ? l.KZ : l.KX, alongLen = dir < 2 ? l.KD : l.KW;
                for (int t = 0; t < 12; t++)
                {
                    int u = along0 + Wd / 2 + 2 + (Hash(start, k, t) % Math.Max(1, alongLen - Wd - 4));
                    // walk out from inside the lot to the wall's boundary at the screen's centre row: planeW is the boundary's world coordinate
                    int cy = Y0 + Hg / 2;
                    int ix = dir < 2 ? (dir == 0 ? l.KX + l.KW - 1 : l.KX) : u, iz = dir < 2 ? u : (dir == 2 ? l.KZ + l.KD - 1 : l.KZ);
                    bool pos = dir == 0 || dir == 2;
                    int planeW = int.MinValue;
                    for (int s = -8; s <= 8; s++)
                    {
                        int x = ix + (dir < 2 ? DX[dir] * s : 0), z = iz + (dir < 2 ? 0 : DZ[dir] * s);
                        int nx = x + (dir < 2 ? DX[dir] : 0), nz = z + (dir < 2 ? 0 : DZ[dir]);
                        if (g.Get(x, cy, z) != 0 && g.Get(nx, cy, nz) == 0) { planeW = dir < 2 ? (pos ? nx : nx + 1) : (pos ? nz : nz + 1); break; }
                    }
                    if (planeW == int.MinValue) continue;
                    int inside = pos ? planeW - 1 : planeW, outside = pos ? planeW : planeW - 1;
                    bool ok = true;
                    for (int du = -Wd / 2; du < Wd / 2 && ok; du++)
                        for (int y = Y0; y < Y0 + Hg && ok; y += 2)
                        {
                            int ux = dir < 2 ? inside : u + du, uz = dir < 2 ? u + du : inside;       // the wall cell behind
                            if (g.Get(ux, y, uz) == 0) ok = false;
                            for (int f = 0; f < 14 && ok; f += 2)                                    // street in front
                            {
                                int ox = dir < 2 ? outside + DX[dir] * f : u + du, oz = dir < 2 ? u + du : outside + DZ[dir] * f;
                                if (g.Get(ox, y, oz) != 0) ok = false;
                            }
                        }
                    if (!ok) continue;
                    Vector3 pos3 = dir < 2 ? new Vector3(planeW, Y0, u + 0.5f) : new Vector3(u + 0.5f, Y0, planeW);
                    int wi = Hash(l.KX, l.KZ, 43) % StateWords.Length;
                    p.Pieces.Add(new StPiece { Kind = StKind.Screen, Pos = pos3, Yaw = YawOf(dir), Scale = 1f, ScaleZ = 1f, Word = wi, Size = new Vector3(Wd, Hg, 0) });
                    p.Screens++;
                    return true;
                }
            }
            return false;
        }

        static void AddMast(StPlan p, Vector3 foot, float yaw, int site)
        {
            p.Pieces.Add(new StPiece { Kind = StKind.Mast, Pos = foot, Yaw = yaw, Scale = 1f, ScaleZ = 1f });
            int h = Hash((int)(foot.x * 4), (int)(foot.z * 4), 51);
            // the head turns on the pivot at the top of the mast, 0.7 m out along the arm
            var head = foot + Quaternion.Euler(0, yaw, 0) * new Vector3(0f, MastHead, 0.7f);
            p.Cams.Add(new StCam { Head = head, Yaw = yaw, Phase = (h & 1023) / 1024f, Period = 9f + ((h >> 10) & 7), Sweep = 38f, Site = site });
        }
    }
}
