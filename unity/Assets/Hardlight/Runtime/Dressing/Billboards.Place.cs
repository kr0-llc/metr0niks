using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Sim;
using UnityEngine;
using CityLabGrid = Hardlight.Gen.VoxelGrid;

namespace Hardlight.Runtime.Dressing
{
    public static partial class Billboards
    {
        // A building face with mech headroom in front of it: the wall cell (X, Y, Z) at the street floor Y, facing Dir, Wall metres tall.
        sealed class Cand
        {
            public int X, Y, Z, Dir, Wall; public Band Band; public BuildingKind Bk; public bool Vault; public uint H;
            public Ctx C; long key = -1; public long Fixed = -1;
            // the building's key (HlDressing's flood-filled floor slice at Y + 2), computed only for the candidates a rule reaches
            public long Bkey => Fixed >= 0 ? Fixed : key >= 0 ? key : (key = C.Keys.BuildingKey(C.G, Band, Y + 2, X, Z));
        }

        sealed class Ctx
        {
            public District D; public CityLabGrid G; public RaidLevel Lv; public int Seed;
            public readonly List<Board> Out = new List<Board>();
            public readonly List<Face> Faces = new List<Face>(), Ads = new List<Face>();   // Ads: the dressing's own megacorp faces, in every run
            public readonly Dictionary<long, Faction> Lock = new Dictionary<long, Faction>();
            public readonly List<Cand> Cands = new List<Cand>();
            public readonly Dictionary<long, List<HlDressing.Item>> Signs = new Dictionary<long, List<HlDressing.Item>>();   // shutters, fascias, blades, verticals, ads, State plates, crates, by face plane
            public readonly Dictionary<long, List<Vector4>> Keep = new Dictionary<long, List<Vector4>>();   // w 1: a sniper perch, 0: a spawn or landing mark
            public HlDressing.PlaceCtx Keys;
            public Vector3 Insert;
            public List<float[]> Sites = new List<float[]>();   // the map's ad sites (ext.ads): the room each takes; no board stands in it
        }

        /// The board list of a district (pure; EditMode tests read it). items is the dressing's own list (HlDressing.Items): boards keep
        /// clear of its signs and shutters and give today's State banners and plates a picture, and never change it.
        public static List<Board> Place(District d, int seed, IReadOnlyList<HlDressing.Item> items)
        {
            if (d.Level.Profile != ProfileId.Undercity) return new List<Board>();   // the boards read the Undercity's bands, plaza and vault; the Foundry's own dressing is a later slice (TDD-D37)
            // everything that does not depend on the boards already placed is computed once: the signs index, the keep-out points, the wall
            // candidates, the roof and pole candidates (round 2 review: the second order no longer redoes the scan)
            var c = new Ctx { D = d, G = d.Grid, Lv = d.Level, Seed = seed ^ Salt, Keys = new HlDressing.PlaceCtx() };
            c.Insert = InsertPoint(d.Level);
            if (!string.IsNullOrEmpty(d.Level.MapName) && Hardlight.Gen.Maps.AuthoredMap.Has(d.Level.MapName)) c.Sites = UndercityAdSites.Boxes(UndercityAdSites.Ads(UndercityAdSites.Read(Hardlight.Gen.Maps.AuthoredMap.LoadCached(d.Level.MapName))));   // ads takeover 7a: the State's boards keep out of the hand-placed sites
            foreach (var it in items)
            {
                switch (it.Kind)
                {
                    case HlDressing.Kind.Shutter: case HlDressing.Kind.FasciaSign: case HlDressing.Kind.BladeSign: case HlDressing.Kind.VerticalSign: case HlDressing.Kind.Crate:
                    case HlDressing.Kind.AcUnit: case HlDressing.Kind.Pipe: AddSign(c, it); break;
                    case HlDressing.Kind.Trim: if (it.State && it.Glyph >= 40) AddSign(c, it); break;
                }
                if (it.Ad) c.Ads.Add(new Face { Fac = Faction.Commerce, Pos = it.Pos, Dir = it.Dir, StreetY = it.Cy });
            }
#if UNITY_EDITOR
            var sw = System.Diagnostics.Stopwatch.StartNew(); var prof = new System.Text.StringBuilder();
            void Lap(string what) { prof.Append(what).Append(' ').Append(sw.Elapsed.TotalMilliseconds.ToString("0.0")).Append("  "); sw.Restart(); }
#else
            void Lap(string what) { }
#endif
            KeepOutPoints(c); Lap("keep");
            Scan(c); Lap("scan");
            var roofs = RoofCands(c); Lap("roofs");
            var poles = PoleCands(c); Lap("poles");
            var loose = PoleCands(c, false, true);   // drop-in only: poles that may stand beside a wall's AC unit or pipe when nothing else gives the view its face
            Lap("loose");
            Run(c, items, roofs, poles, loose, false); Lap("run1");
            // when the megacorp drop-in face took the only room the State board had, place again with the State board first
            if (!ConeHas(c, Faction.State) || !ConeHas(c, Faction.Commerce))
            {
                var first = new List<Board>(c.Out); bool s1 = ConeHas(c, Faction.State), c1 = ConeHas(c, Faction.Commerce);
                Run(c, items, roofs, poles, loose, true);
                bool s2 = ConeHas(c, Faction.State), c2 = ConeHas(c, Faction.Commerce);
                // both when the second order finds room for both; when only one fits the view under the 40 m rule, the State board wins (kr0: "more propaganda")
                if (!((s2 && c2) || (!s1 && s2))) { c.Out.Clear(); c.Out.AddRange(first); }
            }
            Lap("run2?");
#if UNITY_EDITOR
            LastProfile = prof.ToString();   // Editor only: where Place spent its time (the tests log it)
#endif
            return c.Out;
        }

#if UNITY_EDITOR
        public static string LastProfile = "";
#endif

        static void Run(Ctx c, IReadOnlyList<HlDressing.Item> items, List<RoofCand> roofs, List<PoleCand> poles, List<PoleCand> loose, bool stateFirst)
        {
            c.Out.Clear(); c.Faces.Clear(); c.Lock.Clear(); c.Faces.AddRange(c.Ads);
            Fields(c, items);
            PlazaScreen(c);
            AdTower(c);
            if (stateFirst) { DropIn(c, Faction.State, roofs, poles, loose, -2); DropIn(c, Faction.State, roofs, poles, loose, -2, true); }
            DropIn(c, Faction.Commerce, roofs, poles, loose, -1);   // first, so the megacorp face of the drop-in view finds room before the State boards fill it
            Walls(c);
            PlaceRoofs(c, roofs);
            PlacePoles(c, poles);
            PasteUps(c);
            DropIn(c, Faction.State, roofs, poles, loose, -2);
            DropIn(c, Faction.State, roofs, poles, loose, -2, true);   // last resort: one poster 1.5 m (not 4) from a shutter or a sign, so the drop-in view always has its State board
        }

        static long SignKey(int dir, float plane) => ((long)dir << 32) ^ (uint)Mathf.FloorToInt(plane / 4f);
        static void AddSign(Ctx c, in HlDressing.Item it)
        {
            long k = SignKey(it.Dir, Plane(it.Dir, it.Pos));
            if (!c.Signs.TryGetValue(k, out var l)) c.Signs[k] = l = new List<HlDressing.Item>();
            l.Add(it);
        }

        public static Vector3 InsertPoint(RaidLevel lv)
        {
            foreach (var m in lv.Marks) if (m.Kind == MarkKind.Insert) return new Vector3(m.X + 0.5f, m.Y + 1f, m.Z + 0.5f);
            return new Vector3(3.5f, 1f, lv.InsertSt + RaidGen.St * 0.5f);
        }

        // ---- the points boards keep KeepOut metres from (plan item 4): every sniper perch (RaidSniper.gatherPerches's candidate cells: the
        // centre and the eight 3 m offsets on the top of each standing Block or Span chunk whose top is 6 m or more up), the static spawns and
        // landings in RaidLevel.Marks (Insert, Uplink, Patrol, Turret) and the extraction point, where the wave 5 Elite and the boss land.

        static long Cell(float x, float z) => ((long)Mathf.FloorToInt(x / 8f) << 32) ^ (uint)Mathf.FloorToInt(z / 8f);

        static void KeepOutPoints(Ctx c)
        {
            void Add(Vector4 p) { long k = Cell(p.x, p.z); if (!c.Keep.TryGetValue(k, out var l)) c.Keep[k] = l = new List<Vector4>(); l.Add(p); }
            foreach (var p in KeepOutList(c.D)) Add(p);
        }

        /// The keep-out points of a district, w 1 for a sniper perch and 0 for a spawn or landing mark (tests read the same list).
        public static List<Vector4> KeepOutList(District d)
        {
            var list = new List<Vector4>(); var g = d.Grid;
            int[] ox = { 0, 3, -3, 0, 0, 3, 3, -3, -3 }, oz = { 0, 0, 0, 3, -3, 3, -3, 3, -3 };
            foreach (var ch in d.Chunks)
            {
                if (ch.Kind != ChunkKind.Block && ch.Kind != ChunkKind.Span) continue;
                int top = ch.MaxY + 1; if (top < 6) continue;
                for (int k = 0; k < ox.Length; k++)
                {
                    int px = (int)Mathf.Floor(ch.CentreX) + ox[k], pz = (int)Mathf.Floor(ch.CentreZ) + oz[k];
                    if (!g.InBounds(px, ch.MaxY, pz) || d.ChunkOf[g.Index(px, ch.MaxY, pz)] != ch.Id) continue;
                    bool open = true;
                    for (int dy = 0; dy < 4 && open; dy++) for (int ddx = -1; ddx <= 1 && open; ddx++) for (int ddz = -1; ddz <= 1 && open; ddz++) if (g.Get(px + ddx, top + dy, pz + ddz) != 0) open = false;
                    if (!open) continue;   // inside a taller building: no sniper stands there
                    list.Add(new Vector4(px + 0.5f, top, pz + 0.5f, 1f));
                }
            }
            foreach (var m in d.Level.Marks)
                if (m.Kind == MarkKind.Insert || m.Kind == MarkKind.Uplink || m.Kind == MarkKind.Patrol || m.Kind == MarkKind.Turret)
                    list.Add(new Vector4(m.X + 0.5f, m.Y + 1f, m.Z + 0.5f, 0f));
            if (d.Level.Extract != null) list.Add(new Vector4(d.Level.Extract[0] + 0.5f, d.Level.Extract[1] + 1f, d.Level.Extract[2] + 0.5f, 0f));
            return list;
        }

        static bool NearKeepOut(Ctx c, in Board b)
        {
            foreach (var s in c.Sites)   // ads takeover 7a: a board never stands in the room of an ad site (the pole at the kerb in front of a wall board was the case)
                if (b.Lo.x < s[3] && b.Hi.x > s[0] && b.Lo.y < s[4] && b.Hi.y > s[1] && b.Lo.z < s[5] && b.Hi.z > s[2]) return true;
            int x0 = Mathf.FloorToInt((b.Lo.x - KeepOut) / 8f), x1 = Mathf.FloorToInt((b.Hi.x + KeepOut) / 8f);
            int z0 = Mathf.FloorToInt((b.Lo.z - KeepOut) / 8f), z1 = Mathf.FloorToInt((b.Hi.z + KeepOut) / 8f);
            for (int x = x0; x <= x1; x++)
                for (int z = z0; z <= z1; z++)
                {
                    if (!c.Keep.TryGetValue(((long)x << 32) ^ (uint)z, out var l)) continue;
                    foreach (var p in l)
                    {
                        KeepBox(b, p.w > 0.5f, out var lo, out var hi);
                        if (DistToBox(p, lo, hi) < KeepOut) return true;
                    }
                }
            return false;
        }

        // ---- building faces: every wall cell, each 4 m along a face, at each floor with the mech's headroom in front of it

        static void Scan(Ctx c)
        {
            var g = c.G; var cells = g.Cells; int ys = g.W * g.D, top = g.H - 12;
            for (int dir = 0; dir < 4; dir++)
            {
                bool xn = dir < 2;   // the face looks along x: step along z
                for (int a = 2; a < (xn ? g.D : g.W) - 2; a += 4)
                    for (int b = 1; b < (xn ? g.W : g.D) - 1; b++)
                    {
                        int x = xn ? b : a, z = xn ? a : b, nx = x + DX[dir], nz = z + DZ[dir];
                        int i0 = z * g.W + x, n0 = nz * g.W + nx;
                        for (int y = 1; y < top; y++)
                        {
                            if (cells[y * ys + i0] == 0 || cells[y * ys + n0] != 0 || cells[(y - 1) * ys + n0] == 0) continue;
                            bool clear = true;
                            for (int k = 0; k < (int)HlDressing.Headroom && clear; k++) if (cells[(y + k) * ys + n0] != 0) clear = false;
                            if (!clear) continue;
                            int wall = 0; while (y + wall < g.H && cells[(y + wall) * ys + i0] != 0) wall++;
                            if (wall < 5) continue;
                            var band = BuildingKinds.BandOf(c.Lv, x);
                            bool vault = band == Band.Podium && BuildingKinds.IsVault(c.Lv, x, z);
                            var bk = vault ? BuildingKind.None : BuildingKinds.Of(band, BuildingKinds.WallByte(g, x, y, z, wall));
                            c.Cands.Add(new Cand { X = x, Y = y, Z = z, Dir = dir, Wall = wall, Band = band, Bk = bk, Vault = vault, C = c, H = HlDressing.Hash(x, y, z, dir, c.Seed) });
                        }
                    }
            }
            c.Cands.Sort((p, q) => p.H != q.H ? p.H.CompareTo(q.H) : (p.X * 100000 + p.Z * 100 + p.Dir).CompareTo(q.X * 100000 + q.Z * 100 + q.Dir));
        }

        static Vector3 FaceAt(in Cand k) => new Vector3(k.X + 0.5f, k.Y, k.Z + 0.5f) + Outward(k.Dir) * 0.5f;

        // The faction a building takes: megacorp on Megacorp-kind towers, State on every other kind; no board on None (pillars, podium base, vault).
        static bool FactionOf(in Cand k, out Faction f)
        {
            f = CommerceBld(k) ? Faction.Commerce : Faction.State;
            return k.Bk != BuildingKind.None;
        }

        /// A megacorp-kind building takes commerce boards; in the Undercity look the podium band is State ground, so a tower standing on it takes State boards (kr0 2026-12-01).
        static bool CommerceBld(in Cand k) => k.Bk == BuildingKind.Megacorp && !(k.Band == Band.Podium && k.C != null && UcLook(k.C));

        static bool LockOk(Ctx c, long bkey, Faction f) => !c.Lock.TryGetValue(bkey, out var have) || have == f;

        static bool ConflictsAny(Ctx c, in Face f)
        {
            foreach (var o in c.Faces) if (Conflicts(f, o)) return true;
            return false;
        }

        // True when a solid wall stands behind the face from y0 to y1 across along a0..a1 (sampled each 2 m) with open air in front.
        static bool WallBehind(Ctx c, in Cand k, float a0, float a1, float y0, float y1)
        {
            var g = c.G; int px = k.X, pz = k.Z;
            for (float a = a0; a <= a1 + 0.01f; a += Mathf.Max(0.5f, Mathf.Min(2f, a1 - a0)))
                for (float y = y0; y <= y1 + 0.01f; y += Mathf.Max(0.5f, Mathf.Min(2f, y1 - y0)))
                {
                    int ax = k.Dir < 2 ? px : Mathf.FloorToInt(a), az = k.Dir < 2 ? Mathf.FloorToInt(a) : pz, yy = Mathf.FloorToInt(y);
                    if (g.Get(ax, yy, az) == 0 || g.Get(ax + DX[k.Dir], yy, az + DZ[k.Dir]) != 0) return false;
                }
            return true;
        }

        // Nothing standable within the mech's headroom under a board's bottom, just in front of the wall (a lower roof or a ledge).
        static bool OpenBelow(Ctx c, in Cand k, float a0, float a1, float bottom)
        {
            var g = c.G;
            for (float a = a0; a <= a1 + 0.01f; a += Mathf.Max(0.5f, (a1 - a0) * 0.5f))
            {
                int ax = k.Dir < 2 ? k.X + DX[k.Dir] : Mathf.FloorToInt(a), az = k.Dir < 2 ? Mathf.FloorToInt(a) : k.Z + DZ[k.Dir];
                int yb = Mathf.FloorToInt(bottom);
                for (int s = 1; s <= (int)HlDressing.Headroom; s++) if (yb - s > k.Y && g.Get(ax, yb - s, az) != 0) return false;
            }
            return true;
        }

        // True when a sign, shutter, plate or crate of the dressing on this face comes within gap metres (edge to edge) of along a0..a1, y0..y1.
        static bool NearSigns(Ctx c, int dir, float plane, float a0, float a1, float y0, float y1, float gap, bool crates, bool hardware = true)
        {
            for (int pb = Mathf.FloorToInt((plane - 3.5f) / 4f); pb <= Mathf.FloorToInt((plane + 3.5f) / 4f); pb++)
            {
                if (!c.Signs.TryGetValue(((long)dir << 32) ^ (uint)pb, out var l)) continue;
                foreach (var it in l) if (Near(it, dir, plane, a0, a1, y0, y1, gap, crates, hardware)) return true;
            }
            return false;
        }

        static bool Near(in HlDressing.Item it, int dir, float plane, float a0, float a1, float y0, float y1, float gap, bool crates, bool hardware)
        {
            {
                if (it.Kind == HlDressing.Kind.Crate && !crates) return false;
                if (!hardware && (it.Kind == HlDressing.Kind.AcUnit || it.Kind == HlDressing.Kind.Pipe)) return false;   // the ad tower (the landmark) may overlap the walls' hardware
                if (it.Dir != dir || Mathf.Abs(Plane(dir, it.Pos) - plane) > 3.5f) return false;
                float half = it.Kind == HlDressing.Kind.BladeSign ? it.Size.z * 0.5f : it.Size.x * 0.5f, al = Along(dir, it.Pos);
                if (al + half + gap <= a0 || al - half - gap >= a1) return false;
                if (it.Pos.y + it.Size.y * 0.5f + gap <= y0 || it.Pos.y - it.Size.y * 0.5f - gap >= y1) return false;
                return true;
            }
        }

        // True when a board already placed on this face plane overlaps along a0..a1, y0..y1 (half a metre round it).
        static bool OverBoards(Ctx c, int dir, float plane, float a0, float a1, float y0, float y1)
        {
            foreach (var b in c.Out)
            {
                if (b.Dir != dir || Mathf.Abs(Plane(dir, b.Pos) - plane) > 3.5f) continue;
                float al = Along(dir, b.Pos), half = b.W * 0.5f + 0.5f;
                if (al + half <= a0 || al - half >= a1 || b.Top + 0.5f <= y0 || b.Bottom - 0.5f >= y1) continue;
                return true;
            }
            return false;
        }

        static Board Make(BoardKind kind, Faction f, int cut, in Cand k, Vector3 pos, float w, float h, float slot, float outM)
        {
            var b = new Board { Kind = kind, Fac = f, Cut = cut, Pos = pos, W = w, H = h, Slot = slot, Dir = k.Dir, StreetY = k.Y, Bkey = k.Bkey, Band = k.Band, Bld = k.Bk, Hash = k.H, Out = outM };
            Bound(ref b);
            return b;
        }

        // The face box: W along the wall, picture plus slot tall, Out deep from the wall plane (plus a 0.35 m frame on framed kinds).
        static void Bound(ref Board b, float frame = 0f)
        {
            var t = Tangent(b.Dir); var n = Outward(b.Dir);
            var a = b.Pos - t * (b.W * 0.5f + frame) + Vector3.up * (b.Top + frame - b.Pos.y);
            var e = b.Pos + t * (b.W * 0.5f + frame) + Vector3.up * (b.Bottom - frame - b.Pos.y) - n * Mathf.Max(0.05f, b.Out);
            b.Lo = Vector3.Min(a, e); b.Hi = Vector3.Max(a, e);
        }

        static int PickCut(Faction f, uint h) { var idx = BoardRefs.Of(f); return idx[(int)(h % (uint)idx.Length)]; }

        static int ChunkAt(Ctx c, int x, int y, int z)
        {
            var g = c.G; if (!g.InBounds(x, y, z)) return 0;
            for (int k = 0; k < 4 && y - k >= 0; k++) { int id = c.D.ChunkOf[g.Index(x, y - k, z)]; if (id != 0) return id; }
            return 0;
        }

        static void Commit(Ctx c, Board b, bool lockBuilding = true)
        {
            c.Out.Add(b); c.Faces.Add(FaceOf(b));
            if (lockBuilding && b.Bkey != 0 && !c.Lock.ContainsKey(b.Bkey)) c.Lock[b.Bkey] = b.Fac;
        }

        // ---- State banners and podium plates of the dressing: a State picture in the upper part of the inset field

        static void Fields(Ctx c, IReadOnlyList<HlDressing.Item> items)
        {
            foreach (var it in items)
            {
                if (it.Kind != HlDressing.Kind.Trim || !it.State || it.Glyph < 40 || it.Size.x < 1.4f) continue;
                var n = Outward(it.Dir);
                float iw = it.Size.x * 0.72f, ih = it.Size.y * 0.56f, ph = ih * 0.7f;
                var pos = it.Pos + n * (0.05f + it.Size.z * 0.5f + 0.02f) + Vector3.up * (ih * 0.5f - ph * 0.5f);
                var b = new Board { Kind = BoardKind.Field, Fac = Faction.State, Cut = PickCut(Faction.State, it.Bkey == 0 ? (uint)it.Glyph : (uint)(it.Glyph * 7919 + (int)it.Pos.x)),
                    Pos = pos, W = iw, H = ph, Dir = it.Dir, Chunk = it.Chunk, StreetY = it.Cy, Bkey = it.Bkey, Band = BuildingKinds.BandOf(c.Lv, it.Cx), Bld = it.Bld,
                    PodiumPlate = BuildingKinds.BandOf(c.Lv, it.Cx) == Band.Podium };
                Bound(ref b);
                bool inRoom = false; foreach (var s in c.Sites) if (b.Lo.x < s[3] && b.Hi.x > s[0] && b.Lo.y < s[4] && b.Hi.y > s[1] && b.Lo.z < s[5] && b.Hi.z > s[2]) { inRoom = true; break; }
                if (inRoom) continue;   // 3b-2: the groups' rooms are many: a State plate never stands in one
                if (ConflictsAny(c, FaceOf(b))) continue;   // a plate that shares the podium face with a megacorp ad stays a plain plate
                Commit(c, b, it.Bkey != 0);
            }
        }

        // ---- the plaza screen: exactly one, 16 x 9 m on the vault's face over the plaza, two 4 x 14 m red banners either side

        /// Framed boards (wall, screen, tower) stand this far off the wall, clear of the facades' 1 m ink bands and cornices.
        public const float StandOff = 1.2f;
        public const float ScreenW = 16f, ScreenH = 9f, BannerW = 4f, BannerH = 14f;

        static void PlazaScreen(Ctx c)
        {
            var g = c.G; var lv = c.Lv;
            int pc = lv.PlazaSt + RaidGen.St / 2, y0 = RaidGen.PodY;
            if (lv.Vault != null) pc = lv.Vault[1] + lv.Vault[3] / 2;   // GDD-D121: the vault stands where RaidGen put it, not on the plaza street
            int cut = -1; for (int i = 0; i < BoardRefs.Cuts.Length; i++) if (BoardRefs.Cuts[i].Id == "f-eye-truss") cut = i;
            // candidates in order: the vault's west face over the plaza (its centre line first, then 4 m steps either side), then every
            // west-facing civic or podium face 26 m or taller, nearest the plaza first; the first that fits, keeps the faction rule and
            // keeps clear of the signs takes the screen. The last resort ignores the rest: there is exactly one screen whatever the seed.
            var tries = new List<Cand>();
            int vx = lv.Vault != null ? lv.Vault[0] : lv.PodX + BuildingKinds.PlazaWidth;
            for (int dz = 0; dz <= 16; dz += 4)
                foreach (int s in dz == 0 ? new[] { 1 } : new[] { 1, -1 })
                {
                    int z = pc + s * dz, bottom = y0 + 12;
                    for (int x = vx - 6; x < Mathf.Min(g.W - 1, vx + 8); x++)
                        if (g.Get(x, bottom + 4, z) != 0 && g.Get(x - 1, bottom + 4, z) == 0)
                        {
                            var band = BuildingKinds.BandOf(lv, x);
                            tries.Add(new Cand { X = x, Y = y0, Z = z, Dir = 1, Wall = 40, Band = band, Bk = BuildingKind.None, Vault = true, C = c, Fixed = c.Keys.BuildingKey(g, band, bottom + 4, x, z), H = HlDressing.Hash(x, y0, z, 1, c.Seed) });
                            break;
                        }
                }
            var plaza = new Vector3(lv.PodX + BuildingKinds.PlazaWidth * 0.5f, y0, pc);
            var rest = new List<Cand>();
            foreach (var k in c.Cands) if (k.Dir == 1 && k.Band >= Band.Civic && k.Wall >= 26 && k.Bk != BuildingKind.Megacorp) rest.Add(k);
            rest.Sort((p, q) => (FaceAt(p) - plaza).sqrMagnitude.CompareTo((FaceAt(q) - plaza).sqrMagnitude));
            tries.AddRange(rest);
            Board pick = default; bool found = false;
            foreach (var k in tries)
            {
                if (!LockOk(c, k.Bkey, Faction.State)) continue;
                var b = Screen(c, k, cut);
                float a = Along(1, b.Pos), bottom = b.Bottom;
                if (k.Y + k.Wall < bottom + ScreenH + 1f && !k.Vault) continue;
                if (!WallBehind(c, k, a - ScreenW * 0.5f - BannerW - 1f, a + ScreenW * 0.5f + BannerW + 1f, bottom - 0.5f, bottom + BannerH)) continue;
                if (!OpenBelow(c, k, a - ScreenW * 0.5f, a + ScreenW * 0.5f, bottom - 0.5f)) continue;
                if (NearSigns(c, 1, Plane(1, FaceAt(k)), a - ScreenW * 0.5f - BannerW - 1f, a + ScreenW * 0.5f + BannerW + 1f, bottom - 1f, bottom + BannerH, 1f, false)) continue;
                if (ConflictsAny(c, FaceOf(b))) continue;
                pick = b; found = true; break;
            }
            if (!found)
            {
                Cand last = tries.Count > 0 ? tries[0] : null;
                if (last == null) foreach (var k in c.Cands) if (last == null || k.Wall > last.Wall) last = k;
                pick = Screen(c, last, cut);
            }
            Commit(c, pick);
        }

        static Board Screen(Ctx c, Cand k, int cut)
        {
            float bottom = k.Y + 12f;
            var n = Outward(k.Dir);
            var pos = FaceAt(k) + n * StandOff + Vector3.up * (bottom - k.Y + ScreenH * 0.5f);
            var b = Make(BoardKind.PlazaScreen, Faction.State, cut, k, pos, ScreenW, ScreenH, 0f, StandOff + 0.15f);
            b.Lit = true; b.Chunk = ChunkAt(c, k.X, Mathf.FloorToInt(pos.y), k.Z);
            // the banners widen the board's box
            var t = Tangent(k.Dir); float reach = ScreenW * 0.5f + 1f + BannerW;
            var a0 = pos - t * reach + Vector3.up * (BannerH - ScreenH * 0.5f - 0.5f); var a1 = pos + t * reach + Vector3.up * (-ScreenH * 0.5f - 0.5f) - n * 0.5f;
            b.Lo = Vector3.Min(Vector3.Min(a0, a1), b.Lo); b.Hi = Vector3.Max(Vector3.Max(a0, a1), b.Hi);
            return b;
        }

        // ---- the megacorp ad tower: the tallest Megacorp-kind tower's avenue (west) face, three 12 x 9 m faces stacked

        public const float TowerW = 12f, TowerH = 9f, TowerGap = 0.8f, TowerBottom = 14f;

        static void AdTower(Ctx c)
        {
            var order = new List<Cand>();
            foreach (var k in c.Cands) if (CommerceBld(k) && k.Dir == 1 && k.Wall >= (int)(TowerBottom + TowerH + 2)) order.Add(k);
            order.Sort((p, q) => (q.Y + q.Wall) != (p.Y + p.Wall) ? (q.Y + q.Wall).CompareTo(p.Y + p.Wall) : p.H.CompareTo(q.H));
            foreach (var k in order)
            {
                if (!LockOk(c, k.Bkey, Faction.Commerce)) continue;
                int faces = Mathf.Clamp((int)((k.Wall - 1 - TowerBottom) / (TowerH + TowerGap)), 1, 3);
                float a = Along(k.Dir, FaceAt(k));
                var made = new List<Board>();
                for (int i = 0; i < faces; i++)
                {
                    float bottom = k.Y + TowerBottom + i * (TowerH + TowerGap);
                    if (!WallBehind(c, k, a - TowerW * 0.5f, a + TowerW * 0.5f, bottom, bottom + TowerH) || NearSigns(c, k.Dir, Plane(k.Dir, FaceAt(k)), a - TowerW * 0.5f, a + TowerW * 0.5f, bottom, bottom + TowerH, 0.5f, false, false)) break;
                    var pos = FaceAt(k) + Outward(k.Dir) * StandOff + Vector3.up * (bottom - k.Y + TowerH * 0.5f);
                    var b = Make(BoardKind.AdTower, Faction.Commerce, PickCut(Faction.Commerce, k.H >> (i * 5)), k, pos, TowerW, TowerH, 0f, StandOff + 0.15f);
                    b.Lit = true; b.Group = i; b.Chunk = ChunkAt(c, k.X, Mathf.FloorToInt(pos.y), k.Z);
                    if (NearKeepOut(c, b) || ConflictsAny(c, FaceOf(b))) break;
                    made.Add(b);
                }
                if (made.Count == 0 || !OpenBelow(c, k, a - TowerW * 0.5f, a + TowerW * 0.5f, k.Y + TowerBottom)) continue;
                // three faces of one tower: distinct pictures
                for (int i = 1; i < made.Count; i++) { var b = made[i]; var idx = BoardRefs.Of(Faction.Commerce); b.Cut = idx[(System.Array.IndexOf(idx, made[0].Cut) + i) % idx.Length]; made[i] = b; }
                foreach (var b in made) Commit(c, b);
                return;
            }
        }

        // ---- wall billboards: 8 to 12 m framed, 12 to 24 m up, on blank faces 26 m or taller over a street 20 m wide or more, one per face

        static void Walls(Ctx c)
        {
            var used = new HashSet<long>(); int n = 0;
            foreach (var k in c.Cands)
            {
                if (n >= MaxWall) break;
                if (k.Wall < 26 || k.Vault || !FactionOf(k, out var f) || !LockOk(c, k.Bkey, f)) continue;
                long face = k.Bkey * 4 + k.Dir;
                if (used.Contains(face)) continue;
                if (TryWall(c, k, f, false, out var b)) { Commit(c, b); used.Add(face); n++; }
            }
        }

        /// The Undercity look: the profile and the look switch (the Foundry and `undercity off` keep their old rules).
        static bool UcLook(Ctx c) => c.Lv != null && c.Lv.Profile == ProfileId.Undercity && LookProfile.Undercity;

        static bool TryWall(Ctx c, in Cand k, Faction f, bool upgraded, out Board b)
        {
            b = default;
            if (f == Faction.Commerce && UcLook(c)) return false;   // K2 critic: a Commerce wall board read as a blank cream slab at night (no picture or words is a bug): the Undercity's megacorp ads are the screens, tower, roof boards and poles
            if (HlDressing.FreeRun(c.G, k.X, k.Y, k.Z, k.Dir) < 20) return false;
            int cut = PickCut(f, k.H >> 3);
            float w = 8f + (k.H >> 11) % 5, h = w * 0.75f, slot = BoardRefs.Cuts[cut].Words ? h * 0.18f : 0f;
            float bottom = k.Y + 12f + (k.H >> 15) % 3;
            if (bottom + slot + h > k.Y + k.Wall - 1 || bottom + slot + h > k.Y + 26f) return false;
            float a = Along(k.Dir, FaceAt(k));
            if (!WallBehind(c, k, a - w * 0.5f - 0.4f, a + w * 0.5f + 0.4f, bottom - 0.4f, bottom + slot + h + 0.4f)) return false;
            if (!OpenBelow(c, k, a - w * 0.5f, a + w * 0.5f, bottom - 0.4f)) return false;
            if (NearSigns(c, k.Dir, Plane(k.Dir, FaceAt(k)), a - w * 0.5f, a + w * 0.5f, bottom, bottom + slot + h, 0.6f, false)) return false;
            if (OverBoards(c, k.Dir, Plane(k.Dir, FaceAt(k)), a - w * 0.5f, a + w * 0.5f, bottom, bottom + slot + h)) return false;
            var pos = FaceAt(k) + Outward(k.Dir) * StandOff + Vector3.up * (bottom - k.Y + slot + h * 0.5f);
            b = Make(BoardKind.Wall, f, cut, k, pos, w, h, slot, StandOff + 0.15f);
            Bound(ref b, 0.35f);
            b.Chunk = ChunkAt(c, k.X, Mathf.FloorToInt(pos.y), k.Z); b.Upgraded = upgraded;
            return !NearKeepOut(c, b) && !ConflictsAny(c, FaceOf(b));
        }

        // ---- rooftop billboards: 12 to 14 m on a scaffold at the roof edge, roofs 16 to 48 m high, one per building; returns every
        // geometric candidate (any edge) for the drop-in pass

        public static float ScaffoldH = 9f; public const float RoofSetback = 0.4f;   // the panel hangs 9 m over the roof edge, clear of the 6 m keep-out of the roof's own sniper perches (round 2 sweep over seeds 1 to 12: 0 boards at 3 m, 29 at 6 m, 96 at 9 m and 12 m)

        struct RoofCand { public Cand K; public Board B; public bool Avenue; }

        static List<RoofCand> RoofCands(Ctx c)
        {
            var all = new List<RoofCand>(); var seen = new HashSet<long>();
            var plaza = new Vector3(c.Lv.PodX + BuildingKinds.PlazaWidth * 0.5f, RaidGen.PodY, c.Lv.PlazaSt + RaidGen.St * 0.5f);
            foreach (var k in c.Cands)
            {
                int top = k.Y + k.Wall;
                if (top < 16 || top > 48 || k.Vault || k.Bk == BuildingKind.None) continue;
                // Undercity pass B: the terrace mound's treads are walked ground, not roofs (two treads a step apart put two boards on one patch)
                if (c.Lv.Under?.Terrace != null && c.Lv.Under.Terrace.Contains(k.X, k.Z, 2)) continue;
                var face0 = FaceAt(k); var toPlaza0 = plaza - face0; toPlaza0.y = 0;
                bool avenue = (k.Dir == 0 && k.Band == Band.Undercity && c.Lv.AvA - k.X <= 120)
                           || (k.Dir == 1 && k.Band == Band.Civic && k.X - c.Lv.AvB <= 120)
                           || (toPlaza0.magnitude <= 120f && Vector3.Dot(Outward(k.Dir), toPlaza0.normalized) > 0.7f);
                if (!avenue && !InCone(c.Insert, face0 - Outward(k.Dir) * RoofSetback, k.Dir)) continue;
                long edge = ((long)k.Dir << 50) ^ ((long)(k.Dir < 2 ? k.X : k.Z) << 36) ^ ((long)(k.Y + k.Wall) << 24) ^ ((k.Dir < 2 ? k.Z : k.X) / 48);   // one try per wall edge and roof height (no flood fill until one fits)
                if (seen.Contains(edge) || !RoofGeometry(c, k, out var b)) continue;
                seen.Add(edge);   // one candidate per building edge: the first that fits, in hash order
                all.Add(new RoofCand { K = k, B = b, Avenue = avenue });
            }
            return all;
        }

        static void PlaceRoofs(Ctx c, List<RoofCand> all)
        {
            var used = new HashSet<long>(); int n = 0;
            foreach (var r in all)
            {
                var k = r.K; var b = r.B;
                if (!r.Avenue) continue;
                if (n >= MaxRoof || used.Contains(k.Bkey) || !FactionOf(k, out var f) || !LockOk(c, k.Bkey, f)) continue;
                b.Fac = f; b.Cut = PickCut(f, k.H >> 7); b.Bkey = k.Bkey;
                if (NearKeepOut(c, b)) continue;
                if (ConflictsAny(c, FaceOf(b))) continue;
                Commit(c, b); used.Add(k.Bkey); n++;
            }
        }

        static bool RoofGeometry(Ctx c, in Cand k, out Board b)
        {
            b = default; var g = c.G;
            int top = k.Y + k.Wall;
            float w = 12f + (k.H >> 9) % 3, h = w * 0.5f;
            var n = Outward(k.Dir); var t = Tangent(k.Dir);
            var face = FaceAt(k);
            var foot = new Vector3(face.x, top, face.z) - n * RoofSetback;
            // flat roof under the three legs (1 to 3 m in from the edge); open air for the panel and its lamps (it may overhang the roof's ends)
            for (int leg = -1; leg <= 1; leg++)
                for (int dpt = 1; dpt <= 3; dpt++)
                {
                    var p = new Vector3(face.x, 0, face.z) - n * dpt + t * (leg * (w * 0.5f - 2f));
                    int px = Mathf.FloorToInt(p.x), pz = Mathf.FloorToInt(p.z);
                    if (g.Get(px, top - 1, pz) == 0) return false;
                    for (int yy = top; yy < top + ScaffoldH; yy++) if (g.Get(px, yy, pz) != 0) return false;
                }
            for (float s = -w * 0.5f; s <= w * 0.5f + 0.01f; s += 1f)
                for (int dpt = 1; dpt <= 4; dpt++)
                {
                    var p = new Vector3(face.x, 0, face.z) - n * dpt + t * s;
                    int px = Mathf.FloorToInt(p.x), pz = Mathf.FloorToInt(p.z);
                    for (int yy = top + (int)ScaffoldH; yy < top + ScaffoldH + h + 2 && yy < g.H; yy++) if (g.Get(px, yy, pz) != 0) return false;
                }
            var pos = foot + Vector3.up * (ScaffoldH + h * 0.5f);
            b = new Board { Kind = BoardKind.Rooftop, Pos = pos, W = w, H = h, Dir = k.Dir, StreetY = k.Y, Bkey = 0, Band = k.Band, Bld = k.Bk, Hash = k.H, Foot = foot };   // Bkey is set when a board is committed (no flood fill for a candidate that never places)
            Bound(ref b, 0.35f);
            b.PanelLo = b.Lo; b.PanelHi = b.Hi;
            b.Lo = Vector3.Min(b.Lo, foot - t * (w * 0.5f) - n * 1.2f); b.Hi = Vector3.Max(b.Hi, foot + t * (w * 0.5f) + Vector3.up * (ScaffoldH + h + 1.4f));
            b.Chunk = ChunkAt(c, Mathf.FloorToInt(foot.x - n.x), top - 1, Mathf.FloorToInt(foot.z - n.z));
            return true;
        }

        // ---- pole billboards: a 7 x 3.5 m panel on a pole at the kerb, its bottom 14 m up, facing across a street wide enough to keep
        // the walk lane (FreeRun >= LaneWidth + 2); megacorp on the avenue and the podium, State elsewhere (a pole belongs to no building)

        public const float PoleW = 7f, PoleH = 3.5f, PoleOut = 1f;

        struct PoleCand { public Cand K; public Board B; }

        static List<PoleCand> PoleCands(Ctx c, bool hardware = true, bool coneOnly = false)
        {
            var all = new List<PoleCand>();
            foreach (var k in c.Cands)
                if (!k.Vault && PoleGeometry(c, k, out var b, PoleBottom, hardware) && (!coneOnly || InCone(c.Insert, b.Pos, b.Dir))) all.Add(new PoleCand { K = k, B = b });
            return all;
        }

        static void PlacePoles(Ctx c, List<PoleCand> all)
        {
            if (!PolesOn) return;
            var placed = new List<Vector3>(); int n = 0;
            foreach (var o in c.Out) if (o.Kind == BoardKind.Pole) placed.Add(o.Foot);
            foreach (var p in all)
            {
                if (n >= MaxPole) break;
                var b = p.B; bool spaced = true;
                foreach (var q in placed) if ((q - b.Foot).sqrMagnitude < 60f * 60f) { spaced = false; break; }
                if (!spaced) continue;
                // the podium is State ground: its poles carry State boards in the Undercity (kr0 2026-12-01: no Krew pink and cyan on State pieces); the Foundry keeps its megacorp podium poles
                b.Fac = p.K.Band == Band.Avenue || (p.K.Band == Band.Podium && !UcLook(c)) ? Faction.Commerce : Faction.State; b.Cut = PickCut(b.Fac, p.K.H >> 5);
                if (OverBoards(c, b.Dir, Plane(b.Dir, b.Pos), Along(b.Dir, b.Pos) - b.W * 0.5f, Along(b.Dir, b.Pos) + b.W * 0.5f, b.Bottom, b.Top)) continue;
                if (NearKeepOut(c, b) || ConflictsAny(c, FaceOf(b))) continue;
                Commit(c, b, false); placed.Add(b.Foot); n++;
            }
        }

        static bool PoleGeometry(Ctx c, in Cand k, out Board b, float up = PoleBottom, bool hardware = true)
        {
            b = default; var g = c.G;
            if (k.Y > RaidGen.PodY + 1) return false;   // poles stand on streets, decks and the plaza, not on tower terraces
            if (HlDressing.FreeRun(g, k.X, k.Y, k.Z, k.Dir) < HlDressing.LaneWidth + 2) return false;
            var n = Outward(k.Dir); var t = Tangent(k.Dir);
            var foot = FaceAt(k) + n * PoleOut; foot.y = k.Y;
            float bottom = k.Y + up, a = Along(k.Dir, foot);
            for (float s = -PoleW * 0.5f - 0.5f; s <= PoleW * 0.5f + 0.51f; s += 1f)
                for (int yy = (int)(bottom - 2); yy <= bottom + PoleH + 1 && yy < g.H; yy++)
                {
                    var p = foot + t * s; if (g.Get(Mathf.FloorToInt(p.x), yy, Mathf.FloorToInt(p.z)) != 0) return false;
                    var q = p + n; if (g.Get(Mathf.FloorToInt(q.x), yy, Mathf.FloorToInt(q.z)) != 0) return false;
                }
            if (NearSigns(c, k.Dir, Plane(k.Dir, FaceAt(k)), a - PoleW * 0.5f - 1f, a + PoleW * 0.5f + 1f, bottom - 1f, bottom + PoleH + 1f, 0.5f, false, hardware)) return false;
            if (NearSigns(c, k.Dir, Plane(k.Dir, FaceAt(k)), a - 1f, a + 1f, k.Y, k.Y + 3f, 1.5f, true)) return false;   // not on a crate or a shutter
            var pos = foot + n * 0.25f + Vector3.up * (up + PoleH * 0.5f);
            b = new Board { Kind = BoardKind.Pole, Pos = pos, W = PoleW, H = PoleH, Dir = k.Dir, StreetY = k.Y, Bkey = 0, Band = k.Band, Bld = BuildingKind.None, Hash = k.H, Foot = foot };
            Bound(ref b, 0.3f);
            b.PanelLo = b.Lo; b.PanelHi = b.Hi;
            b.Lo = Vector3.Min(b.Lo, foot - new Vector3(0.3f, 0, 0.3f)); b.Hi = Vector3.Max(b.Hi, foot + new Vector3(0.3f, 0, 0.3f));
            b.Chunk = ChunkAt(c, Mathf.FloorToInt(foot.x), k.Y - 1, Mathf.FloorToInt(foot.z));
            return true;
        }

        // ---- paste-up groups: 1 to 3 State posters, 3 to 4 m tall, from 2.5 m up, clear of shutters, fascias and corner signs;
        // undercity ones torn (50 percent) and tagged over in crew pink or cyan (60 percent), civic ones clean

        public const float PosterFrom = 2.5f;
        static readonly Color TagPink = BoardPalette.Hex("ff4f9a"), TagCyan = BoardPalette.Hex("44e0ff");

        static void PasteUps(Ctx c)
        {
            var cells = new HashSet<long>(); int groups = 0, posters = 0;
            bool uc = c.Lv != null && c.Lv.Profile == ProfileId.Undercity && LookProfile.Undercity;   // K2: the Undercity's paste-ups are thinned (kr0 2026-12-01); the Foundry keeps its caps
            int maxPosters = uc ? UcMaxPosters : MaxPosters, maxGroups = uc ? Mathf.Min(PasteCap, UcMaxPasteGroups) : PasteCap;
            foreach (var k in c.Cands)
            {
                if (groups >= maxGroups || posters >= maxPosters) break;
                long cell = ((long)k.Dir << 48) ^ ((long)(k.X / 16) << 32) ^ ((long)(k.Z / 16) << 16) ^ (k.Y / 4);
                if (cells.Contains(cell)) continue;
                var made = TryGroup(c, k, Mathf.Min(1 + (int)((k.H >> 4) % 3), maxPosters - posters), groups, false);
                if (made == null) continue;
                cells.Add(cell);
                foreach (var b in made) Commit(c, b);
                groups++; posters += made.Count;
            }
        }

        // One paste-up group of count posters centred on the face of k, or null when it does not fit or breaks a rule.
        static List<Board> TryGroup(Ctx c, Cand k, int count, int group, bool upgraded, float gap = ShutterGap)
        {
            bool under = k.Band == Band.Undercity && k.Bk != BuildingKind.None;
            bool civic = k.Band == Band.Civic && (k.Bk == BuildingKind.StateAnnex || k.Bk == BuildingKind.Transit || k.Bk == BuildingKind.Clinic);
            if ((!under && !civic) || k.Wall < 7 || !LockOk(c, k.Bkey, Faction.State)) return null;
            var made = new List<Board>(3); float total = 0f;
            for (int i = 0; i < count; i++)
            {
                uint h = HlDressing.Hash(k.X, k.Y, k.Z, 40 + i, c.Seed);
                int cut = PickCut(Faction.State, h);
                var bc = BoardRefs.Cuts[cut];
                float ph = 3f + ((h >> 8) & 3) * 0.33f, slot = bc.Words ? 0.6f : 0f;
                float pw = Mathf.Clamp(ph * bc.PicAspect, 1.8f, 4.2f);
                made.Add(new Board { Kind = BoardKind.PasteUp, Fac = Faction.State, Cut = cut, W = pw, H = ph, Slot = slot, Hash = h });
                total += pw + (i > 0 ? 0.3f : 0f);
            }
            float a = Along(k.Dir, FaceAt(k)), a0 = a - total * 0.5f, plane = Plane(k.Dir, FaceAt(k));
            float topMax = 0f; foreach (var m in made) topMax = Mathf.Max(topMax, m.Slot + m.H);
            if (!WallBehind(c, k, a0, a0 + total, k.Y + PosterFrom, k.Y + PosterFrom + topMax)) return null;
            if (NearSigns(c, k.Dir, plane, a0, a0 + total, k.Y + PosterFrom, k.Y + PosterFrom + topMax, gap, false)) return null;
            if (OverBoards(c, k.Dir, plane, a0, a0 + total, k.Y + PosterFrom, k.Y + PosterFrom + topMax)) return null;
            var n = Outward(k.Dir); var face = FaceAt(k);
            float cur = a0;
            for (int i = 0; i < made.Count; i++)
            {
                var b = made[i];
                float mid = cur + b.W * 0.5f; cur += b.W + 0.3f;
                b.Pos = face + n * 0.04f + (k.Dir < 2 ? Vector3.forward : Vector3.right) * (mid - a) + Vector3.up * (PosterFrom + b.Slot + b.H * 0.5f);
                b.Dir = k.Dir; b.StreetY = k.Y; b.Bkey = k.Bkey; b.Band = k.Band; b.Bld = k.Bk; b.Group = group; b.Upgraded = upgraded;
                b.Chunk = ChunkAt(c, k.X, k.Y + 3, k.Z);
                if (under) { uint th = HlDressing.Hash(k.Z, k.X, k.Y, 90 + i, c.Seed); b.Torn = (th & 1) == 0; b.Tagged = (th >> 8) % 10 < 6; b.Tag = ((b.Hash >> 16) & 1) == 0 ? TagPink : TagCyan; b.TagGlyph = (int)(b.Hash >> 20) & 63; }
                Bound(ref b);
                if (NearKeepOut(c, b) || ConflictsAny(c, FaceOf(b))) return null;
                made[i] = b;
            }
            return made;
        }

        // ---- the drop-in guarantee (plan item 5): the insertion's 60 degree forward cone within 150 m holds at least one State board and
        // one megacorp face; when it does not, the best candidate in the cone (nearest the view's axis) becomes one, obeying the faction
        // rule, the locks and the keep-out: a roof edge first, then a pole, then a wall face

        static bool ConeHas(Ctx c, Faction f)
        {
            foreach (var fc in c.Faces) if (fc.Fac == f && InCone(c.Insert, fc.Pos, fc.Dir)) return true;
            return false;
        }

        static float Axis(Ctx c, Vector3 p) { var d = p - c.Insert; d.y = 0; return Vector3.Angle(Vector3.right, d) + d.magnitude * 0.02f; }

        static void DropIn(Ctx c, Faction f, List<RoofCand> roofs, List<PoleCand> poles, List<PoleCand> loose, int group, bool relaxed = false)
        {
            if (ConeHas(c, f)) return;
            var picks = new List<(float score, int tier, Board b)>();
            foreach (var r in roofs)
                if (InCone(c.Insert, r.B.Pos, r.B.Dir) && LockOk(c, r.K.Bkey, f) && (f == Faction.State) == !CommerceBld(r.K)) { var rb = r.B; rb.Bkey = r.K.Bkey; picks.Add((Axis(c, rb.Pos), 0, rb)); }
            for (int i = 0; i < poles.Count; i++)
                if (InCone(c.Insert, poles[i].B.Pos, poles[i].B.Dir)) { var pb = poles[i].B; pb.Group = i; picks.Add((Axis(c, pb.Pos), 1, pb)); }
            for (int i = 0; i < loose.Count; i++)
                { var pb = loose[i].B; pb.Group = i; picks.Add((Axis(c, pb.Pos), 4, pb)); }
            for (int i = 0; i < c.Cands.Count; i++)
            {
                var k = c.Cands[i];
                if (!InCone(c.Insert, FaceAt(k), k.Dir)) continue;
                if (k.Wall >= 20 && !k.Vault && k.Bk != BuildingKind.None && (f == Faction.State) == !CommerceBld(k) && LockOk(c, k.Bkey, f))
                    picks.Add((Axis(c, FaceAt(k)), 2, new Board { Kind = BoardKind.Wall, Pos = FaceAt(k), Dir = k.Dir, Bkey = k.Bkey, Hash = k.H, StreetY = k.Y, Group = i }));
                if (f == Faction.State && k.Wall >= 7)
                    picks.Add((Axis(c, FaceAt(k)), 3, new Board { Kind = BoardKind.PasteUp, Group = i }));
            }
            // the megacorp face goes deep in the view (far first), so the near part of the cone keeps room for the State board after it
            if (f == Faction.Commerce) for (int i = 0; i < picks.Count; i++) { var pk = picks[i]; var d = pk.b.Pos - c.Insert; d.y = 0; pk.score = Vector3.Angle(Vector3.right, d) * 0.2f - d.magnitude * 0.05f; picks[i] = pk; }
            picks.Sort((p, q) => p.tier != q.tier ? p.tier.CompareTo(q.tier) : p.score.CompareTo(q.score));
            foreach (var (_, tier, cand) in picks)
            {
                var b = cand;
                if (tier == 3)
                {
                    var made = TryGroup(c, c.Cands[b.Group], 1, group, true, relaxed ? 1.5f : ShutterGap);
                    if (made == null) continue;
                    Commit(c, made[0]); return;
                }
                if (tier == 2)
                {
                    var k = c.Cands[b.Group];
                    if (!TryWall(c, k, f, true, out b)) continue;
                    Commit(c, b); return;
                }
                b.Fac = f; b.Cut = PickCut(f, b.Hash >> 13); b.Upgraded = true;
                if ((tier == 1 || tier == 4) && NearKeepOut(c, b))
                {
                    // a taller mast lifts the panel clear of the roofs' sniper perches (the drop-in board reads over the roofs)
                    var k = (tier == 4 ? loose : poles)[b.Group].K;
                    for (float up = PoleBottom + 4f; up <= PoleBottom + 16f; up += 4f)
                    {
                        if (!PoleGeometry(c, k, out var tall, up, tier != 4)) break;
                        tall.Fac = f; tall.Cut = b.Cut; tall.Upgraded = true;
                        if (!NearKeepOut(c, tall)) { b = tall; break; }
                    }
                }
                if (NearKeepOut(c, b)) continue;
                if (OverBoards(c, b.Dir, Plane(b.Dir, b.Pos), Along(b.Dir, b.Pos) - b.W * 0.5f, Along(b.Dir, b.Pos) + b.W * 0.5f, b.Bottom, b.Top)) continue;
                if (ConflictsAny(c, FaceOf(b))) continue;
                Commit(c, b, b.Kind != BoardKind.Pole); return;
            }
        }
    }
}
