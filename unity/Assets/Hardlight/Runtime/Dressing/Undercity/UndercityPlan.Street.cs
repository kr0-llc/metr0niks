using System.Collections.Generic;
using UnityEngine;
using RInk = Hardlight.Gen.Ink;

namespace Hardlight.Runtime.Dressing
{
    // The street half: every Undercity wall face over a floor with mech headroom, grouped into runs along one wall line, cut into shop fronts
    // (one wall byte) and 4 m bays. Each bay may open into a lit shop mouth (ground floors facing a street) and carries its signs
    // (UndercityPlan.Signs); a sign-lit puddle lies on the street under each stall and blade sign.
    public static partial class UndercityPlan
    {
        // One wall face cell: the wall cell (x, y, z) faces dir onto an open floor at y with mech headroom.
        struct Face { public int X, Y, Z, Dir, Wall, Free; public bool Ground; public byte Byte; }

        /// The metres a wall piece may stand out from the face here: the street's kerb outside its 16 m lane (free metres across minus the lane,
        /// halved); an alley narrower than the lane has no fight lane, so its pieces only keep their own caps.
        public static float Kerb(int free) => free >= LaneWidth ? (free - LaneWidth) * 0.5f : float.MaxValue;

        static void Street(Ctx c, List<UcPiece> list)
        {
            var g = c.G;
            FindLanes(c);
            var runs = new Dictionary<long, List<Face>>();
            for (int x = 1; x < c.MaxX; x++)
                for (int z = 1; z < g.D - 1; z++)
                    for (int dir = 0; dir < 4; dir++)
                    {
                        if (c.InKit(x, z)) break;   // Undercity pass C: a kit building dresses itself
                        int nx = x + DX[dir], nz = z + DZ[dir];
                        for (int y = 1; y < g.H - 12; y++)
                        {
                            if (g.Get(x, y, z) == 0 || g.Get(nx, y, nz) != 0 || g.Get(nx, y - 1, nz) == 0) continue;
                            if (y > 1 && c.Lv.Under != null) continue;   // Undercity pass B: shop fronts on the street floor only (not the mound's treads, the tower's base roof or a roof ledge)
                            bool clear = true;
                            for (int k = 0; k < (int)HlDressing.Headroom && clear; k++) if (g.Get(nx, y + k, nz) != 0) clear = false;
                            if (!clear) continue;
                            int wall = 0; while (y + wall < g.H && g.Get(x, y + wall, z) != 0) wall++;
                            if (wall < 5) continue;
                            bool ground = true;
                            for (int k = 0; k < y && ground; k++) if (g.Get(nx, k, nz) == 0) ground = false;
                            var f = new Face { X = x, Y = y, Z = z, Dir = dir, Wall = wall, Free = HlDressing.FreeRun(g, x, y, z, dir), Ground = ground, Byte = BuildingKinds.WallByte(g, x, y, z, wall) };
                            long key = ((long)dir << 48) | ((long)(dir < 2 ? x : z) << 24) | (uint)y;
                            if (!runs.TryGetValue(key, out var l)) runs[key] = l = new List<Face>();
                            l.Add(f);
                        }
                    }
            var keys = new List<long>(runs.Keys); keys.Sort();   // a fixed order: the same list every time
            foreach (var key in keys)
            {
                var l = runs[key];
                l.Sort((a, b) => Along(a).CompareTo(Along(b)));
                // fronts: contiguous cells of one wall byte
                int s = 0;
                for (int i = 1; i <= l.Count; i++)
                {
                    if (i < l.Count && Along(l[i]) == Along(l[i - 1]) + 1 && l[i].Byte == l[s].Byte) continue;
                    Front(c, l, s, i, list);
                    s = i;
                }
            }
            Market(c, list);
            Overhead(c, list);
            LaneWalls(c, list);
            GroundMarks(c, list);
        }

        static int Along(in Face f) => f.Dir < 2 ? f.Z : f.X;

        // One shop front (cells s..e-1 of a run, one wall byte): its bays.
        static void Front(Ctx c, List<Face> l, int s, int e, List<UcPiece> list)
        {
            int len = e - s;
            if (len < Bay) return;
            var f0 = l[s];
            var bk = BuildingKinds.Of(Band.Undercity, f0.Byte);
            bool neon = BuildingKinds.NeonAllowed(Band.Undercity, bk);
            bool stateFabric = StateFabric(f0.Byte);   // Slate or Stone (round 3: Indigo is Infra and Stacks, not State)
            uint fh = H(f0.X, f0.Y, f0.Z, 100 + f0.Dir, c.Seed);
            var shop = ShopOf(fh);
            int bays = len / Bay, off = (len % Bay) / 2;
            for (int b = 0; b < bays; b++)
            {
                int i0 = s + off + b * Bay;
                int wall = int.MaxValue, free = int.MaxValue; bool ground = true;
                for (int k = 0; k < Bay; k++) { var f = l[i0 + k]; wall = Mathf.Min(wall, f.Wall); free = Mathf.Min(free, f.Free); ground &= f.Ground; }
                var m = l[i0 + Bay / 2];
                var n = HlDressing.Outward(m.Dir);
                // the bay's centre on the wall face, at its floor
                var face = new Vector3(m.X + 0.5f, m.Y, m.Z + 0.5f) + n * 0.5f;
                if (m.Dir < 2) face.z = Along(l[i0]) + Bay * 0.5f; else face.x = Along(l[i0]) + Bay * 0.5f;
                var bay = new BayAt { Face = face, N = n, X = m.X, Y = m.Y, Z = m.Z, Dir = m.Dir, Wall = wall, Free = free, Kerb = Mathf.Min(Kerb(free), Kerb(m.Free)), Ground = ground, Street = free >= LaneWidth || InLaneZone(m.X, m.Z), Neon = neon, Shop = shop, StateFabric = stateFabric };
                bay.NearVault = Near(c.Vaults, face.x, face.z, VaultKeep) || VaultLot(c, m.X, m.Z);
                bay.NearCamera = Near(c.Cameras, face.x, face.z, CameraKeep);
                uint h = H(m.X, m.Y, m.Z, m.Dir, c.Seed);
                bay.Mouth = Mouth(c, bay, h, list);
                Signs(c, bay, h, list);
                Clutter(c, bay, h, list);
                KerbAwning(c, bay, h, list);
                if (b == 0 || b == bays - 1) CornerStack(c, bay, h, b == 0, list);
            }
        }

        // Undercity pass B (CP-3, EX-6): a wall of the lot a street vault's door is set in stays State (no mouth, no sign) along its whole face.
        static bool VaultLot(Ctx c, int x, int z)
        {
            var u = c.Lv.Under; if (u == null) return false;
            foreach (var l in u.Lots) if (l.VaultFace && x >= l.X - 1 && x <= l.X + l.W && z >= l.Z - 1 && z <= l.Z + l.D) return true;
            return false;
        }

        struct BayAt
        {
            public Vector3 Face, N; public int X, Y, Z, Dir, Wall, Free; public float Kerb;
            public bool Ground, Street, Neon, NearVault, NearCamera, Mouth, StateFabric; public UcShop Shop;
        }

        /// May this bay open into a shop mouth: a ground floor facing a street, a shop the neon allowance covers, never a vault door face or a
        /// camera's wall (the band-2 vault's Slate or Stone kerb face included).
        static bool MouthOk(in BayAt b) => b.Ground && b.Street && b.Kerb >= 0.25f && b.Neon && !b.NearVault && !b.NearCamera && b.Wall >= 5;

        static bool Mouth(Ctx c, in BayAt b, uint h, List<UcPiece> list)
        {
            if (!MouthOk(b) || (h % 100u) >= MouthShare) return false;
            if (InLane(c.G, b.Face + b.N * 1.0f)) return false;   // K2: nothing of a shop mouth (counter, awning) stands within 6 m of a street's middle (junction cells)
            int wallChunk = ChunkAt(c, b.X, b.Y + 1, b.Z), awnChunk = ChunkAt(c, b.X, b.Y + 3, b.Z);
            int floorChunk = ChunkAt(c, b.X + DX[b.Dir], b.Y - 1, b.Z + DZ[b.Dir]);
            // the lit interior: a warm quad just proud of the wall (the builder draws its darker inner band)
            list.Add(new UcPiece { Shape = UcShape.MouthGlow, Band = UcBand.Mouth, Pos = b.Face + b.N * 0.015f + Vector3.up * 1.4f, Size = new Vector3(3.4f, 2.8f, 0.03f), Dir = b.Dir, Proud = 0.03f, Floor = b.Y, Colour = UcColour.Warm, Lit = true, Chunk = wallChunk, Cx = b.X, Cy = b.Y, Cz = b.Z, Shop = b.Shop });
            // an awning over it, its bottom at 3 m
            float awn = Mathf.Min(1.6f, b.Kerb);
            if (awn >= 0.5f)
            {
                awn = Mathf.Min(awn, AwningProud);   // C1: below 8 m a wall piece stands at most 0.3 m proud
                list.Add(new UcPiece { Shape = UcShape.Awning, Band = UcBand.Mouth, Pos = b.Face + b.N * (awn * 0.5f) + Vector3.up * 3.1f, Size = new Vector3(3.8f, 0.2f, awn), Dir = b.Dir, Proud = awn, Floor = b.Y, Colour = ((h >> 9) & 1) == 0 ? UcColour.Canvas : UcColour.Structure, Chunk = awnChunk, Cx = b.X, Cy = b.Y, Cz = b.Z, Shop = b.Shop });
            }
            // the counter and goods at the wall foot (the mech tramples it like a crate)
            float deep = Mathf.Min(2f, b.Kerb, 0.8f + ((h >> 11) & 3) * 0.4f);
            if (deep >= 0.6f)
                list.Add(new UcPiece { Shape = UcShape.Counter, Band = UcBand.Mouth, Pos = b.Face + b.N * (deep * 0.5f) + Vector3.up * 0.55f, Size = new Vector3(3.0f, 1.1f, deep), Dir = b.Dir, Proud = deep, Floor = b.Y, Colour = UcColour.Structure, Chunk = floorChunk, Cx = b.X, Cy = b.Y, Cz = b.Z, Shop = b.Shop });
            return true;
        }

        /// K2: true when the ground point is within 6 m of the middle of its street and that street is 14 m or more across (the audit's lane test).
        static bool InLane(Hardlight.Gen.VoxelGrid g, Vector3 at)
        {
            int x = Mathf.FloorToInt(at.x), z = Mathf.FloorToInt(at.z); const int Max = 60;
            int fe = HlDressing.FreeRun(g, x, 1, z, 0, Max), fw = HlDressing.FreeRun(g, x, 1, z, 1, Max), fn = HlDressing.FreeRun(g, x, 1, z, 2, Max), fs = HlDressing.FreeRun(g, x, 1, z, 3, Max);
            int wx = fe + fw + 1, wz = fn + fs + 1;
            float off = wx <= wz ? Mathf.Abs(fe - fw) * 0.5f : Mathf.Abs(fn - fs) * 0.5f, width = Mathf.Min(wx, wz);
            return width >= 14f && off <= 6f;
        }

        // A sign-lit puddle on the street floor in front of a stall or blade sign: a flat quad in the sign's colour (one value step, halo material).
        static void Puddle(Ctx c, in BayAt b, in UcPiece sign, uint h, List<UcPiece> list)
        {
            if (!b.Ground || !sign.Lit) return;
            float depth = 1.6f + ((h >> 3) & 3) * 0.3f, out0 = 0.8f + ((h >> 5) & 3) * 0.3f;
            depth = Mathf.Min(depth, b.Free - out0 - 0.5f);   // stays on this street's floor
            if (depth < 0.8f) return;
            var at = b.Face + b.N * (out0 + depth * 0.5f);
            if (b.Dir < 2) at.z = sign.Pos.z; else at.x = sign.Pos.x;
            at.y = b.Y + 0.02f;
            list.Add(new UcPiece { Shape = UcShape.Puddle, Band = UcBand.Ground, Pos = at, Size = new Vector3(2.2f + ((h >> 7) & 3) * 0.3f, 0f, depth), Dir = b.Dir, Floor = b.Y, Colour = sign.Colour, Lit = true, Chunk = ChunkAt(c, b.X + DX[b.Dir], b.Y - 1, b.Z + DZ[b.Dir]), Cx = b.X, Cy = b.Y, Cz = b.Z, Shop = sign.Shop });
        }
    
        // ---- S7, Undercity look swarm (BOARD "Undercity look swarm"; critique "Slums read as favela or cyberpunk"): the favela's layers.

        /// Nothing hangs lower than this over a street (a mech and the chase camera pass under; lead steering 2026-11-23: 11 m); spans are lanes of 7 to 23 m.
        public const float HangLow = 12f;   // C2: an absolute 12 m (11 m clear over the 1 m floor)
        public const int SpanMin = 7, SpanMax = 23;
        public const int ClutterShare = 30, AwningShare = 80, PlazaClutterShare = 40, StackShare = 40;   // K2: kerb piles 60 / 88 and corner stacks 75 before
        public const float PileGap = 8f, PileMinFree = 14f;   // K2: a kerb pile only on a street 14 m across, and never within 8 m of another
        public const float OverheadGauge = 0.09f, WallInset = 0.45f;   // OverheadGauge: the wire of an overhead piece (roof lines keep LineGauge)   // a cable's end sits this far inside the wall voxel, so a kit face set back up to a metre still reads tied

        /// A cable web, laundry line, tarp or string of lights between two wall faces, or a swag along one wall, is told apart by its fields:
        /// Shape CableLine or LaundryLine, Size = (gauge, tarp drop in m, bulb spacing in m), Colour Canvas for a tarp and Warm for lights.
        public static bool IsTarp(in UcPiece p) => p.Band == UcBand.Line && p.Size.y > 0.05f;
        public static bool IsLights(in UcPiece p) => p.Band == UcBand.Line && p.Size.z > 0.05f;
        /// An overhead piece (not a roof line): Group 0.
        public static bool IsOverhead(in UcPiece p) => p.Band == UcBand.Line && p.Group == 0;

        // The columns of the slum kit lots (bands 1 and 2): where the overhead layer hangs and which roofs the kit roof pass dresses.
        static bool[] SlumMask(Ctx c, int W, int D)
        {
            var m = new bool[W * D];
            foreach (var l in c.Lv.Under.Lots)
            {
                if (l.Kind != Hardlight.Gen.UcLotKind.Kit || (l.Band != 1 && l.Band != 2)) continue;
                for (int z = Mathf.Max(0, l.KZ); z < Mathf.Min(D, l.KZ + l.KD); z++)
                    for (int x = Mathf.Max(0, l.KX); x < Mathf.Min(W, l.KX + l.KW); x++) m[z * W + x] = true;
            }
            foreach (var r in lanes)   // the walled lanes: their wall columns carry the overhead layer too
                for (int z = Mathf.Max(0, (int)r.y); z < Mathf.Min(D, (int)(r.y + r.w)); z++)
                    for (int x = Mathf.Max(0, (int)r.x - 3); x < Mathf.Min(W, (int)(r.x + r.z) + 3); x++) m[z * W + x] = true;
            return m;
        }

        /// The level the overhead layer finds a span's two faces at; a kit's walls set back above its shop base, so the faces are read here.
        public const int RefY = 11;

        static int SolidUp(Hardlight.Gen.VoxelGrid g, int x, int z, int y0) { int h = 0; while (y0 + h < g.H && g.Get(x, y0 + h, z) != 0) h++; return h; }

        // Overhead layer: over each street run (read at RefY) of 7 to 23 m between two slum walls, a cable web, laundry line, tarp or string of
        // lights every few metres (more on a busy street, almost none on a quiet one), always 9.5 m or more over the floor, tied to a wall voxel
        // at each end and never through a solid. A run wider than 23 m (a fight street, a plaza) gets only swags along its walls, never across.
        static void Overhead(Ctx c, List<UcPiece> list)
        {
            if (c.Lv.Under == null) return;
            var g = c.G; int W = c.MaxX, D = g.D;
            if (W < 8) return;
            var slum = SlumMask(c, W, D);
            var last = new Dictionary<long, int>();
            for (int axis = 0; axis < 2; axis++)
            {
                int nu = axis == 0 ? W : D, nv = axis == 0 ? D : W;
                for (int v = 2; v < nv - 2; v++)
                {
                    int u0 = 2;
                    while (u0 < nu - 3)
                    {
                        int x = axis == 0 ? u0 : v, z = axis == 0 ? v : u0;
                        if (g.Get(x, RefY, z) != 0) { u0++; continue; }
                        int u1 = u0, street = g.Get(x, 1, z) == 0 ? 1 : 0;
                        while (u1 + 1 < nu - 2)
                        {
                            int xx = axis == 0 ? u1 + 1 : v, zz = axis == 0 ? v : u1 + 1;
                            if (g.Get(xx, RefY, zz) != 0) break;
                            u1++; if (g.Get(xx, 1, zz) == 0) street++;
                        }
                        int F = u1 - u0 + 1;
                        int ua = u0 - 1, ub = u1 + 1;
                        int ax = axis == 0 ? ua : v, az = axis == 0 ? v : ua, bx = axis == 0 ? ub : v, bz = axis == 0 ? v : ub;
                        if (street * 2 >= F && ua >= 1 && ub < nu - 1 && (slum[az * W + ax] || slum[bz * W + bx]))
                        {
                            if (F >= SpanMin && F <= SpanMax) { Span(c, axis, v, u0, u1, last, list); if (axis == 0 && InLaneZone(u0, v)) { laneSwag = true; Swag(c, axis, v, u0, 0, ua, slum, last, list); Swag(c, axis, v, u1, 1, ub, slum, last, list); laneSwag = false; } }
                            else if (F > SpanMax && F <= 64 && (InMarket(axis, v, u0, u1) || (!NoR8 && F <= 40))) Span(c, axis, v, u0, u1, last, list);   // round 8: every wide fight street is strung, not only the market
                            else if (F > SpanMax) { Swag(c, axis, v, u0, 0, ua, slum, last, list); Swag(c, axis, v, u1, 1, ub, slum, last, list); Sail(c, axis, v, u0, 0, ua, F, slum, last, list); Sail(c, axis, v, u1, 1, ub, F, slum, last, list); }
                        }
                        u0 = u1 + 2;
                    }
                }
            }
        }

        /// A1 fix: cloth hangs over a slum side lane up to this many metres across (the 16 m fight lane and the wider arterials carry none).
        public const int ClothMaxF = 15, ClothShare = 100;
        public const float ClothLow = 10.5f;   // R3 (kr0 2026-12-01): side-lane cloth hangs 9.5 m clear (absolute 10.5 on the 1 m floor), the market standard; its lowest point counts
        public const float LaundryHang = 1.1f;   // the tallest garment under its wire (UndercityDressing.Garment)
        public const uint ClothRows = 1u;   // R3: every row (was one in three; the gap rule thins them) of a cloth lane's runs hangs the cloth

        // A lane people walk through: the floor under the whole span is open to 4 m up (no plug box, no stub end), and the lane goes on open at least 5 m
        // before and after the span's line (so a closed alley stub, which the top-down camera only sees, takes no cloth).
        static bool WalkLane(Hardlight.Gen.VoxelGrid g, int axis, int v, int u0, int u1)
        {
            for (int u = u0; u <= u1; u++)
                for (int y = 1; y <= 4; y++)
                    if (g.Get(axis == 0 ? u : v, y, axis == 0 ? v : u) != 0) return false;
            int um = (u0 + u1) / 2;
            foreach (int dv in new[] { -5, 5 })
            {
                int vv = v + dv;
                for (int y = 1; y <= 4; y++)
                    if (g.Get(axis == 0 ? um : vv, y, axis == 0 ? vv : um) != 0) return false;
            }
            return true;
        }

        static float a0x(int axis, int v, int u) => axis == 0 ? u : v + 0.5f;
        static float a0z(int axis, int v, int u) => axis == 0 ? v + 0.5f : u;

        static float Rand01(uint h, int salt) { uint x = (h + (uint)salt * 0x9E3779B1u) * 2654435761u; x ^= x >> 15; x *= 2246822519u; x ^= x >> 13; return (x & 1023u) / 1023f; }

        // One run's span at v: its street style (quiet, mid, busy) sets the spacing, the placement hash the chance and the kind.
        static void Span(Ctx c, int axis, int v, int u0, int u1, Dictionary<long, int> last, List<UcPiece> list)
        {
            var g = c.G; int F = u1 - u0 + 1;
            long key = ((long)axis << 50) | ((long)u0 << 25) | (uint)u1;
            uint sh = H(axis, u0, u1, 8000, c.Seed);
            int style = (int)(sh % 100u);   // < 30 quiet, < 65 mid, else busy
            bool mkt = F > SpanMax;   // the market square: strings of lights and cables across it
            bool inMk = !NoR8 && InMarket(axis, v, u0, u1);
            bool lane = !NoR5 && F >= 12 && F <= 18;   // round 5: lanes of 14 to 16 m nearly close the sky seen from the chase camera
            if (lane) style = Mathf.Max(style, 66);
            if (mkt) style = 70;
            bool thin = (lane || mkt) && !inMk && LookProfile.UcLaneWires;   // District 1 item 1: a fight lane (12 to 18 m) or a round 8 fight street (24 to 40 m) is framed by its lights, never roofed by them; the market keeps its strings
            int spacing = inMk ? 4 : thin ? LaneWireSpacing : mkt ? (NoR6b ? 12 : 10) : lane ? 10 : style < 30 ? 22 : style < 65 ? 16 : 12;   // C2: a string a 10 to 22 m of street (was 3 to 16)
            // A1 fix: a walkable slum side lane takes cloth by its own roll (ClothShare in 100 of the runs), not by the string's keep roll
            uint h = H(v, u0, u1, 8100 + axis, c.Seed);
            bool wantCloth = ClothOn && !inMk && !mkt && F >= 7 && F <= ClothMaxF && ((sh >> 12) % 100u) < ClothShare && ((h >> 5) % ClothRows) == 0
                && g.Get(axis == 0 ? u0 - 1 : v, RefY, axis == 0 ? v : u0 - 1) != 0 && g.Get(axis == 0 ? u1 + 1 : v, RefY, axis == 0 ? v : u1 + 1) != 0   // a wall at both ends (not the map edge)
                && LaundryFree((a0x(axis, v, u0) + a0x(axis, v, u1)) * 0.5f, (a0z(axis, v, u0) + a0z(axis, v, u1)) * 0.5f) && WalkLane(g, axis, v, u0, u1);
            if (!wantCloth && last.TryGetValue(key, out int lastV) && v - lastV < spacing) return;
            if (!wantCloth && (h % 100u) >= (thin ? LaneWireKeep : lane ? 60u : style < 30 ? 35u : 55u)) return;
            int ua = u0 - 1, ub = u1 + 1;
            int ax = axis == 0 ? ua : v, az = axis == 0 ? v : ua, bx = axis == 0 ? ub : v, bz = axis == 0 ? v : ub;
            int upA = SolidUp(g, ax, az, RefY), upB = SolidUp(g, bx, bz, RefY);
            // each street has a character (its dominant kind takes half its spans): cables, laundry, lights, tarps or a mix
            int dom = (int)((sh >> 8) % 5u);   // 0 cables, 1 laundry, 2 lights, 3 tarps, 4 mixed
            uint roll = (h >> 10) % 100u;
            uint kind = mkt && !NoR7 ? (uint)((h >> 17) % 3u == 0 ? 10 : (h >> 17) % 3u == 1 ? 45 : 70) : lane ? (uint)(((h >> 17) % 100u) < 32u ? 90 : ((h >> 17) % 100u) < 56u ? 10 : ((h >> 17) % 100u) < 76u ? 45 : 70) : mkt ? ((h >> 17) % 3u == 0 ? 10u : 70u) : dom == 4 || roll >= 50 ? (uint)((h >> 17) % 100u) : (uint)(dom == 0 ? 10 : dom == 1 ? 45 : dom == 2 ? 70 : 90);
            if (wantCloth) kind = (h >> 17) % 100u < 55u || F < 8 ? 45u : 90u;   // A1 fix: a cloth lane hangs laundry (55%) or a tarp (45%)
            bool tarp = kind >= 84 && F >= 8 && F <= 18 && (style >= 30 || wantCloth);
            bool banner = inMk && (h >> 21) % 100u < 14u;   // a hanging State banner (red), 3 m of cloth under a string
            bool laundry = !tarp && !banner && kind >= 38 && kind < 64, lights = !tarp && !banner && kind >= 64 && kind < 84;
            if ((tarp || laundry) && !wantCloth) { if (!ClothOn) last[key] = v; return; }   // cloth only where wantCloth said so (a walkable slum side lane, one in 40 m)
            float drop = banner ? 3.0f : tarp ? 1.2f + Rand01(h, 4) * 0.9f : 0f;
            float sag = wantCloth ? 0.3f : 0.35f + F * 0.03f;   // a cloth line is hauled taut
            float hang = laundry ? LaundryHang : 0f;   // the garments hang this far under a laundry wire: the clearance counts them
            float low = inMk ? MarketLow : HangLow;
            float lo = inMk ? low + sag + drop + 0.3f : (wantCloth ? ClothLow + sag + drop * 1.1f + hang + 0.05f : Mathf.Max(HangLow + sag + drop + hang + 0.2f, RefY + 0.5f)), hi = Mathf.Min(Mathf.Min(RefY + upA, RefY + upB) - (wantCloth ? 0.5f : 1.2f), lo + (inMk ? 6f : 5f));
            if (hi < lo) return;
            float yA = lo + Rand01(h, 14) * (hi - lo), yB = Mathf.Clamp(yA + (Rand01(h, 20) - 0.5f) * 3f, lo, hi);
            if (!Clear(g, axis, v, u0, u1, yA, yB, sag + drop)) return;
            last[key] = v;
            if (laundry || tarp) laundrySpots.Add(new Vector2((a0x(axis, v, u0) + a0x(axis, v, u1)) * 0.5f, (a0z(axis, v, u0) + a0z(axis, v, u1)) * 0.5f));
            bool web = !laundry && !lights && !tarp;   // a loose bundle: the first cable, a second crossing it and a third at another height
            Wire(c, axis, v, u0, u1, yA, yB, sag, drop, laundry ? UcShape.LaundryLine : UcShape.CableLine, banner ? UcColour.StateRed : tarp ? UcColour.Canvas : lights ? UcColour.Warm : laundry ? UcColour.Laundry : UcColour.Structure,
                lights ? 1.1f + Rand01(h, 22) * 0.5f : 0f, h, list, thin);
            if (inMk)
            {
                // round 8: two more strings under it at other heights, a metre or two on
                for (int e = 1; e <= 1; e++)   // K2: one extra string (was two)
                {
                    int ve = v + e; float yeA = Mathf.Clamp(yA + 1.5f * e, lo, hi + 3f), yeB = Mathf.Clamp(yB + 1.5f * e, lo, hi + 3f);
                    int axe = axis == 0 ? ua : ve, aze = axis == 0 ? ve : ua, bxe = axis == 0 ? ub : ve, bze = axis == 0 ? ve : ub;
                    if (ve < (axis == 0 ? g.D : c.MaxX) - 2 && InMarket(axis, ve, u0, u1) && Tied(g, axe, aze, yeA) && Tied(g, bxe, bze, yeB) && Clear(g, axis, ve, u0, u1, yeA, yeB, sag))
                        Wire(c, axis, ve, u0, u1, yeA, yeB, sag, 0f, UcShape.CableLine, UcColour.Warm, 1.2f, h >> (3 + e), list);
                }
            }
            if (web)
            {
                // the web (K2: one cable, a second half the time, no third): a second cable crossing the first, a metre or two on, tied a little lower
                int v2 = v + 1 + (int)((h >> 24) % 2u);
                int ax2 = axis == 0 ? ua : v2, az2 = axis == 0 ? v2 : ua, bx2 = axis == 0 ? ub : v2, bz2 = axis == 0 ? v2 : ub;
                float y2A = Mathf.Clamp(yB - 0.6f, lo, hi), y2B = Mathf.Clamp(yA - 0.4f, lo, hi);
                if (((h >> 26) & 3) == 0 && v2 < (axis == 0 ? g.D : c.MaxX) - 2 && Tied(g, ax2, az2, y2A) && Tied(g, bx2, bz2, y2B) && Clear(g, axis, v2, u0, u1, y2A, y2B, sag))
                {
                    Wire(c, axis, v2, u0, u1, y2A, y2B, sag * 0.9f, 0f, UcShape.CableLine, UcColour.Structure, 0f, h >> 3, list);
                }
            }
        }

        // The cell an end sits in, and half a metre above and below it, is solid.
        static bool Tied(Hardlight.Gen.VoxelGrid g, int x, int z, float y) => g.Get(x, Mathf.FloorToInt(y - 0.45f), z) != 0 && g.Get(x, Mathf.FloorToInt(y + 0.45f), z) != 0;

        // The span's cells from the lower of the two ends minus the sag to a metre over the higher are all empty (no deck, skywalk or bridge),
        // and both ends are tied to a solid.
        static bool Clear(Hardlight.Gen.VoxelGrid g, int axis, int v, int u0, int u1, float yA, float yB, float below)
        {
            int ylo = Mathf.FloorToInt(Mathf.Min(yA, yB) - below - 0.6f), yhi = Mathf.CeilToInt(Mathf.Max(yA, yB) + 0.6f);
            for (int u = u0; u <= u1; u++)
                for (int y = ylo; y <= yhi; y++)
                    if (g.Get(axis == 0 ? u : v, y, axis == 0 ? v : u) != 0) return false;
            int ua = u0 - 1, ub = u1 + 1;
            return Tied(g, axis == 0 ? ua : v, axis == 0 ? v : ua, yA) && Tied(g, axis == 0 ? ub : v, axis == 0 ? v : ub, yB);
        }

        static void Wire(Ctx c, int axis, int v, int u0, int u1, float yA, float yB, float sag, float drop, UcShape shape, UcColour colour, float bulbs, uint h, List<UcPiece> list, bool laneWire = false)
        {
            int ua = u0 - 1, ub = u1 + 1;
            var a = axis == 0 ? new Vector3(u0 - WallInset, yA, v + 0.5f) : new Vector3(v + 0.5f, yA, u0 - WallInset);
            var b = axis == 0 ? new Vector3(u1 + 1f + WallInset, yB, v + 0.5f) : new Vector3(v + 0.5f, yB, u1 + 1f + WallInset);
            int ax = axis == 0 ? ua : v, az = axis == 0 ? v : ua, bx = axis == 0 ? ub : v, bz = axis == 0 ? v : ub;
            list.Add(new UcPiece
            {
                Shape = shape, Band = UcBand.Line, Pos = a, End = b, Sag = sag, Size = new Vector3(OverheadGauge, drop, bulbs), Dir = -1, Floor = 1f, Colour = colour, Lit = bulbs > 0f,
                Chunk = ChunkAt(c, ax, Mathf.FloorToInt(yA), az), Chunk2 = ChunkAt(c, bx, Mathf.FloorToInt(yB), bz), Cx = ax, Cy = 1, Cz = az, Group = 0, Big = laneWire
            });
        }

        /// District 1 item 1 (`look uclanewires`): a fight lane's string every LaneWireSpacing cells, LaneWireKeep in 100 kept (was 3 and 100).
        public const int LaneWireSpacing = 14; public const uint LaneWireKeep = 25u;   // C2: was 12 and 40 (K2: 7 and 60)
        /// An overhead wire strung over a fight lane under `look uclanewires` (its bulbs glow at UndercityDressing.LaneBulbGain).
        public static bool IsLaneWire(in UcPiece p) => p.Band == UcBand.Line && p.Big && p.Group == 0;

        // A swag along one wall of a wide run (side 0: the wall at the low end, facing +u; side 1: the high end, facing -u): bunting, a string of
        // lights or a laundry line tied to the face at both ends, bowing out from it, so a plaza's middle and a fight street's lane stay open.
        static void Swag(Ctx c, int axis, int v, int uFace, int side, int uWall, bool[] slum, Dictionary<long, int> last, List<UcPiece> list)
        {
            var g = c.G;
            long key = ((long)(8 + axis) << 50) | ((long)side << 45) | ((long)uFace << 20) | 1L;
            uint sh = H(axis, uFace, side, 8300, c.Seed);
            int style = (int)(sh % 100u);
            int spacing = laneSwag ? 7 : style < 40 ? 28 : 15;
            if (last.TryGetValue(key, out int lastV) && v - lastV < spacing) return;
            uint h = H(v, uFace, side, 8400 + axis, c.Seed);
            if ((h % 100u) >= (laneSwag ? 85u : 50u)) return;
            int len = 7 + (int)((h >> 8) % 7u);
            int nv = axis == 0 ? g.D : c.MaxX;
            if (v + len >= nv - 2) return;
            int dir = axis == 0 ? (side == 0 ? 0 : 1) : (side == 0 ? 2 : 3);
            // the wall holds from RefY up, with open air in front of it, along the whole swag
            int up = int.MaxValue;
            int uOut = side == 0 ? uWall + 1 : uWall - 1;   // the open cell in front
            for (int k = 0; k <= len; k++)
            {
                int wx = axis == 0 ? uWall : v + k, wz = axis == 0 ? v + k : uWall, ox = axis == 0 ? uOut : v + k, oz = axis == 0 ? v + k : uOut;
                if (!slum[wz * c.MaxX + wx] || g.Get(wx, RefY, wz) == 0 || g.Get(ox, RefY, oz) != 0) return;
                up = Mathf.Min(up, SolidUp(g, wx, wz, RefY));
            }
            float sag = 0.5f + Rand01(h, 12) * 0.5f, bow = 0.6f + Rand01(h, 22) * 0.5f;
            uint kind = (h >> 16) % 100u;
            bool lights = kind < 50, tarp = kind >= 50 && kind < 75;
            if (!lights) { last[key] = v; return; }   // A1: a swag runs along a plaza or fight-street wall, where no cloth hangs (cloth: residential side lanes only); a skipped swag still takes its slot (C2: the swag lights stay under their cap)
            float drop = tarp ? 1.0f + Rand01(h, 3) * 0.6f : 0f;
            float lo = Mathf.Max(HangLow + sag + drop + 0.8f, RefY + 0.5f), hi = Mathf.Min(RefY + up - 1.2f, lo + 3.5f);
            if (hi < lo) return;
            float y = lo + Rand01(h, 26) * (hi - lo);
            float y2 = Mathf.Clamp(y + (Rand01(h, 6) - 0.5f) * 1.2f, lo, hi);
            for (int k = 0; k <= len; k++)   // the bow and the cloth stand in open air along the whole swag
            {
                int ox = axis == 0 ? uOut : v + k, oz = axis == 0 ? v + k : uOut;
                for (int d = 0; d < 2; d++)
                    for (int yy = Mathf.FloorToInt(Mathf.Min(y, y2) - sag - drop - 0.5f); yy <= Mathf.CeilToInt(Mathf.Max(y, y2) + 0.5f); yy++)
                        if (g.Get(ox + (axis == 0 ? d * (side == 0 ? 1 : -1) : 0), yy, oz + (axis == 1 ? d * (side == 0 ? 1 : -1) : 0)) != 0) return;
            }
            int wxa = axis == 0 ? uWall : v, wza = axis == 0 ? v : uWall, wxb = axis == 0 ? uWall : v + len, wzb = axis == 0 ? v + len : uWall;
            if (!Tied(g, wxa, wza, y) || !Tied(g, wxb, wzb, y2)) return;
            last[key] = v;
            float face = side == 0 ? uFace : uFace + 1f;   // the wall's face plane (uFace is the open run end: u0 or u1)
            float uEnd = side == 0 ? face - 0.15f : face + 0.15f;   // the end points stand 0.15 m inside the wall face
            var a = axis == 0 ? new Vector3(uEnd, y, v + 0.5f) : new Vector3(v + 0.5f, y, uEnd);
            var b = axis == 0 ? new Vector3(uEnd, y2, v + len + 0.5f) : new Vector3(v + len + 0.5f, y2, uEnd);
            list.Add(new UcPiece
            {
                Shape = !lights && !tarp ? UcShape.LaundryLine : UcShape.CableLine, Band = UcBand.Line, Pos = a, End = b, Sag = sag, Size = new Vector3(OverheadGauge, drop, lights ? 1.2f : 0f),
                Dir = dir, Proud = bow, Floor = 1f, Colour = tarp ? UcColour.Canvas : lights ? UcColour.Warm : UcColour.Laundry, Lit = lights,
                Chunk = ChunkAt(c, wxa, Mathf.FloorToInt(y), wza), Chunk2 = ChunkAt(c, wxb, Mathf.FloorToInt(y2), wzb), Cx = wxa, Cy = 1, Cz = wza, Group = 0
            });
        }

        /// A sail is a plaza-edge awning: tied to the wall along its top edge, reaching Proud metres out and Size.y down to its outer edge, held on two
        /// poles that stand on the floor, with a string of lights along the outer edge. Told from a swag by Proud of 3 m or more.
        public static bool IsSail(in UcPiece p) => p.Band == UcBand.Line && p.Dir >= 0 && p.Proud >= 3f;
        public const float SailDrop = 1.8f;
        /// A1: plaza sails stay off (the plaza has no side lane; fewer, better pieces).
        public static bool SailsOn;

        // The plaza's walls get a sail now and then (a run of 28 m or more across), reaching 5 to 7 m, never into the 16 m lane's middle.
        static void Sail(Ctx c, int axis, int v, int uFace, int side, int uWall, int F, bool[] slum, Dictionary<long, int> last, List<UcPiece> list)
        {
            if (F < 26 || !ClothOn || !SailsOn) return;   // the plaza sails are cloth: off with ClothOn false
            var g = c.G;
            long key = ((long)(12 + axis) << 50) | ((long)side << 45) | ((long)uFace << 20) | 2L;
            uint sh = H(axis, uFace, side, 8500, c.Seed);
            int spacing = (int)(sh % 100u) < 40 ? 22 : 12;
            if (last.TryGetValue(key, out int lastV) && v - lastV < spacing) return;
            uint h = H(v, uFace, side, 8600 + axis, c.Seed);
            if ((h % 100u) >= 80u) return;
            int len = 9 + (int)((h >> 8) % 5u);
            int nv = axis == 0 ? g.D : c.MaxX;
            if (v + len >= nv - 2) return;
            int reach = Mathf.Min(7, (F - 16) / 2); if (reach < 5) return;
            reach = 5 + (int)((h >> 12) % (uint)(reach - 4));
            int dir = axis == 0 ? (side == 0 ? 0 : 1) : (side == 0 ? 2 : 3);
            int step = side == 0 ? 1 : -1;
            int up = int.MaxValue;
            for (int k = 0; k <= len; k++)
            {
                int wx = axis == 0 ? uWall : v + k, wz = axis == 0 ? v + k : uWall;
                if (!slum[wz * c.MaxX + wx] || g.Get(wx, RefY, wz) == 0) return;
                up = Mathf.Min(up, SolidUp(g, wx, wz, RefY));
            }
            float lo = Mathf.Max(HangLow + SailDrop * 1.1f + 0.5f, RefY + 0.5f), hi = Mathf.Min(RefY + up - 1.2f, lo + 2.5f);
            if (hi < lo) return;
            float y = lo + Rand01(h, 5) * (hi - lo);
            int u1c = uWall + step;   // the first open cell in front
            for (int k = 0; k <= len; k++)
                for (int d = 0; d <= reach + 1; d++)
                {
                    int ox = axis == 0 ? uWall + step * (1 + d) : v + k, oz = axis == 0 ? v + k : uWall + step * (1 + d);
                    if (g.Get(ox, 1, oz) != 0) return;   // the poles and the sail stand over open street floor
                    for (int yy = Mathf.FloorToInt(y - SailDrop - 0.5f); yy <= Mathf.CeilToInt(y + 0.5f); yy++) if (g.Get(ox, yy, oz) != 0) return;
                }
            int wxa = axis == 0 ? uWall : v, wza = axis == 0 ? v : uWall, wxb = axis == 0 ? uWall : v + len, wzb = axis == 0 ? v + len : uWall;
            if (!Tied(g, wxa, wza, y) || !Tied(g, wxb, wzb, y)) return;
            last[key] = v;
            float face = side == 0 ? uFace : uFace + 1f, uEnd = side == 0 ? face + 0.05f : face - 0.05f;   // just proud of the wall face (no bow), within 0.35 m of its voxel
            var a = axis == 0 ? new Vector3(uEnd, y, v + 0.5f) : new Vector3(v + 0.5f, y, uEnd);
            var b = axis == 0 ? new Vector3(uEnd, y, v + len + 0.5f) : new Vector3(v + len + 0.5f, y, uEnd);
            list.Add(new UcPiece
            {
                Shape = UcShape.CableLine, Band = UcBand.Line, Pos = a, End = b, Sag = 0.15f, Size = new Vector3(OverheadGauge, SailDrop, 1.3f), Dir = dir, Proud = reach, Floor = 1f,
                Colour = UcColour.Canvas, Lit = true, Chunk = ChunkAt(c, wxa, Mathf.FloorToInt(y), wza), Chunk2 = ChunkAt(c, wxb, Mathf.FloorToInt(y), wzb), Cx = wxa, Cy = 1, Cz = wza, Group = 0
            });
        }

        // Kerb clutter along a wall foot (crates, barrels, sacks, a bin): on bays with no shop mouth, at most 1.1 m deep and never past the
        // street's kerb, so the lane keeps its full width and an alley its mech passage. A Counter piece in Canvas, trampled like a stall.
        static void Clutter(Ctx c, in BayAt b, uint h, List<UcPiece> list)
        {
            if (!b.Ground || b.Mouth || b.NearVault || b.NearCamera || b.Wall < 3 || b.Free < PileMinFree) return;   // K2: no pile in an alley (a street under 14 m across)
            if (((h >> 8) % 100u) >= (b.Free >= 24 ? PlazaClutterShare : ClutterShare)) return;
            foreach (var q in c.Piles) if ((q.x - b.Face.x) * (q.x - b.Face.x) + (q.y - b.Face.z) * (q.y - b.Face.z) < PileGap * PileGap) return;   // K2: one pile a 8 m
            float deep = Mathf.Min(1.1f, b.Kerb, Kerb(HlDressing.FreeRun(c.G, b.X, b.Y, b.Z, b.Dir)), b.Free * 0.12f);   // the kerb at the bay's middle cell too (the lane rule measures there)
            if (deep < 0.6f) return;
            uint k = H(b.X, b.Y, b.Z, 640 + b.Dir, c.Seed);
            float w = 1.3f + ((k >> 4) & 3) * 0.45f, ht = 0.9f + ((k >> 6) & 3) * 0.3f;
            var side = new Vector3(-b.N.z, 0f, b.N.x);
            float along = Mathf.Clamp(((k >> 8) & 7) / 7f * 2.4f - 1.2f, -(Bay * 0.5f - w * 0.5f), Bay * 0.5f - w * 0.5f);
            var pos = b.Face + side * along + b.N * (deep * 0.5f) + Vector3.up * (ht * 0.5f);
            c.Piles.Add(new Vector2(b.Face.x, b.Face.z));
            list.Add(new UcPiece
            {
                Shape = UcShape.Counter, Band = UcBand.Mouth, Pos = pos, Size = new Vector3(w, ht, deep), Dir = b.Dir, Proud = deep, Floor = b.Y, Colour = UcColour.Canvas, Lit = false,
                Chunk = ChunkAt(c, b.X + DX[b.Dir], b.Y - 1, b.Z + DZ[b.Dir]), Cx = b.X, Cy = b.Y, Cz = b.Z, Shop = b.Shop
            });
        }

        /// A kerb awning (S7, lead round 3): a faded canvas run over the kerb, 4 to 6 m up, one per bay without a shop mouth, never past the kerb (the lane
        /// middle stays open). UcShape.Awning flagged Big; its colour comes from the faded palette by Variant.
        public static bool IsKerbAwning(in UcPiece p) => p.Shape == UcShape.Awning && p.Big;

        static void KerbAwning(Ctx c, in BayAt b, uint h, List<UcPiece> list)
        {
            if (!b.Ground || b.Mouth || b.NearVault || b.NearCamera || b.StateFabric || b.Wall < 8 || b.Free < 8) return;
            if (((h >> 14) % 100u) >= AwningShare) return;
            float deep = Mathf.Min(1.9f, b.Kerb, Kerb(HlDressing.FreeRun(c.G, b.X, b.Y, b.Z, b.Dir)), b.Free * 0.2f);
            if (deep < 0.8f) return;
            deep = Mathf.Min(deep, AwningProud);   // C1
            uint k = H(b.X, b.Y, b.Z, 680 + b.Dir, c.Seed);
            float y = 4.2f + ((k >> 4) & 7) / 7f * 1.4f;
            if (y + 0.5f > b.Wall) return;
            list.Add(new UcPiece
            {
                Shape = UcShape.Awning, Band = UcBand.Mouth, Pos = b.Face + b.N * (deep * 0.5f) + Vector3.up * y, Size = new Vector3(3.9f, 0.15f, deep), Dir = b.Dir, Proud = deep, Floor = b.Y,
                Colour = UcColour.Canvas, Lit = false, Big = true, Chunk = ChunkAt(c, b.X, Mathf.Min(b.Y + Mathf.FloorToInt(y), b.Y + b.Wall - 1), b.Z), Cx = b.X, Cy = b.Y, Cz = b.Z, Shop = b.Shop
            });
        }

        /// A pile (UcShape.Counter in Canvas) is kerb clutter, not a stall's counter.
        public static bool IsPile(in UcPiece p) => p.Shape == UcShape.Counter && p.Colour == UcColour.Canvas;

        // Blade signs stacked 2 to 4 high on a tenement corner (the end bay of a front), out over the street, one word each from the shop's kind.
        // Unlit (painted) boards, flagged Big, so the lit-sign density and the sign-per-frontage rules leave them out of their counts.
        static void CornerStack(Ctx c, in BayAt b, uint h, bool lowEnd, List<UcPiece> list)
        {
            if (!b.Neon || b.NearVault || !b.Street || b.Wall < 12) return;
            uint k = H(b.X, b.Y, b.Z, 660 + b.Dir, c.Seed);
            if ((k % 100u) >= StackShare) return;
            float cap = Mathf.Min(BladeProud, b.Kerb, b.Free * 0.4f);
            if (cap < 0.8f) return;
            var colour = ShopColour(b.Shop, k >> 8);
            var side = new Vector3(-b.N.z, 0f, b.N.x);
            float sgn = Vector3.Dot(side, b.Dir < 2 ? Vector3.forward : Vector3.right) >= 0f ? 1f : -1f;   // side's direction along the run (+z or +x)
            float along = (lowEnd ? -sgn : sgn) * (Bay * 0.5f - 0.4f);
            int want = 2 + (int)((k >> 12) % 2u);   // K2: 2 to 3 high (was 2 to 4)
            float y = BladeLo, top = Mathf.Min(b.Wall - 0.8f, 21f);   // C1: a stack starts at 8 m
            int placed = 0;
            for (int i = 0; i < want; i++)
            {
                float ht = 2.2f + ((k >> (16 + 2 * i)) & 3) * 0.3f;
                if (y + ht > top) break;
                var p = new UcPiece { Shape = UcShape.SignBlade, Band = UcBand.Blade, Size = new Vector3(0.3f, ht, cap), Colour = colour, Lit = false, Flicker = UcFlicker.Steady, Big = true };   // painted boards (unlit): the lit-sign density cap counts only lit signs
                p.Pos = b.Face + side * along + b.N * (cap * 0.5f) + Vector3.up * (y + ht * 0.5f);
                p.Dir = b.Dir; p.Proud = cap; p.Floor = b.Y; p.Cx = b.X; p.Cy = b.Y; p.Cz = b.Z; p.Shop = b.Shop;
                p.Chunk = ChunkAt(c, b.X, Mathf.Min(b.Y + Mathf.FloorToInt(y + ht * 0.5f), b.Y + b.Wall - 1), b.Z);
                PickWords(c, ref p, colour, (k >> 5) + (uint)i * 7919u);
                list.Add(p);
                y += ht + 0.35f; placed++;
            }
        }
    
        // ---- S7 round 4: the market square (lead 2026-11-23). Read from the grid, so it follows whichever map is loaded: the open floor round
        // (140, 205), the largest rectangle with nothing on it, grown from that cell. Two rows of stalls hug its two long edges, each stall a counter,
        // goods and a canvas awning on poles, lit warm from under; 8.4 m aisles cut every third stall; a 14 m lane stays open down the middle;
        // strings of lights and cables run across the square between its facing walls (Overhead, F up to 64 m). View only, no collision.

        public const int MarketGroup = 1 << 22;
        public const float MarketLane = 14f, MarketPitch = 5.0f, MarketAisle = 8.4f, StallDepth = 2.4f, StallKerb = 0.6f;
        public static bool NoMarket;   // tests and captures: leave the market out (the before frame)
        static int mx0 = -1, mz0, mx1, mz1;   // the market rectangle, cells (inclusive); mx0 -1: none
        static readonly List<int[]> mRects = new List<int[]>();   // every market-like street (the market and, round 7, the low slum street at station 02): x0, z0, x1, z1

        /// The market rectangle in cells: x0, z0, x1, z1 inclusive; false when the map has no open square there.
        public static bool MarketRect(Hardlight.Gen.VoxelGrid g, int seedX, int seedZ, out int x0, out int z0, out int x1, out int z1)
        {
            x0 = z0 = x1 = z1 = 0;
            bool Open(int x, int z) { for (int y = 1; y <= 8; y++) if (g.Get(x, y, z) != 0) return false; return g.Get(x, 0, z) != 0; }
            if (!Open(seedX, seedZ)) return false;
            long best = 0;
            for (int order = 0; order < 2; order++)
            {
                int ax0 = seedX, az0 = seedZ, ax1 = seedX, az1 = seedZ; bool grew = true;
                while (grew)
                {
                    grew = false;
                    for (int pass = 0; pass < 4; pass++)
                    {
                        int side = (pass + order * 2) % 4;
                        if (side == 0 && ax1 - ax0 < 80) { bool ok = true; for (int z = az0; z <= az1 && ok; z++) ok = Open(ax1 + 1, z); if (ok) { ax1++; grew = true; } }
                        else if (side == 1 && ax1 - ax0 < 80) { bool ok = true; for (int z = az0; z <= az1 && ok; z++) ok = Open(ax0 - 1, z); if (ok) { ax0--; grew = true; } }
                        else if (side == 2 && az1 - az0 < 80) { bool ok = true; for (int x = ax0; x <= ax1 && ok; x++) ok = Open(x, az1 + 1); if (ok) { az1++; grew = true; } }
                        else if (side == 3 && az1 - az0 < 80) { bool ok = true; for (int x = ax0; x <= ax1 && ok; x++) ok = Open(x, az0 - 1); if (ok) { az0--; grew = true; } }
                    }
                }
                long area = (long)(ax1 - ax0 + 1) * (az1 - az0 + 1);
                if (area > best) { best = area; x0 = ax0; z0 = az0; x1 = ax1; z1 = az1; }
            }
            return true;
        }

        /// True when a flat mark of this size and yaw lies wholly over open street floor: its four corners and four edge middles are ground with no wall in the first 3 m (uclook fix1:
        /// only the centre was tested, so a 5 m patch or a 6 m gutter hung over a kerb, a wall foot or a building).
        public static bool MarkFits(Hardlight.Gen.VoxelGrid g, Vector3 pos, float w, float d, float yaw)
        {
            var f = Quaternion.Euler(0f, yaw, 0f); var fwd = f * Vector3.forward * (d * 0.5f); var rt = f * Vector3.right * (w * 0.5f);
            for (int i = -1; i <= 1; i++)
                for (int k = -1; k <= 1; k++)
                {
                    if (i == 0 && k == 0) continue;
                    var q = pos + rt * i + fwd * k; int qx = Mathf.FloorToInt(q.x), qz = Mathf.FloorToInt(q.z);
                    if (g.Get(qx, 0, qz) == 0) return false;
                    for (int y = 1; y <= 3; y++) if (g.Get(qx, y, qz) != 0) return false;
                }
            return true;
        }

        static void AddMark(Ctx c, List<UcPiece> list, Mark kind, Vector3 pos, float w, float d, float yaw, Color col)
        {
            if (!MarkFits(c.G, pos, w, d, yaw)) return;
            int px = Mathf.FloorToInt(pos.x), pz = Mathf.FloorToInt(pos.z);
            list.Add(new UcPiece
            {
                Shape = UcShape.CableLine, Band = UcBand.Line, Pos = pos, End = new Vector3(col.r, col.g, col.b), Size = new Vector3(w, 0f, d), Dir = -1, Proud = yaw, Floor = 1f, Colour = UcColour.Structure,
                Chunk = ChunkAt(c, px, 0, pz), Cx = px, Cy = 1, Cz = pz, Group = GroundGroup + (int)kind
            });
        }

        // The market street's floor (round 6): the middle was bare under the chase camera. Along the street, every 5 m: lane arrows in pairs, hatched
        // boxes with cones, drain grates at the stall edges, manholes, tyre-dark lines, low crates (all flat or under 0.5 m, no collider). Stall bay
        // outlines come with each stall. Gunmetal, grey, dirty white, sodium orange; rare red.
        static void MarketFloor(Ctx c, List<UcPiece> list, int x0, int z0, bool alongX, int L, int Wd)
        {
            var g = c.G; float yawA = alongX ? 90f : 0f;
            Vector3 Pt(float u, float t) => alongX ? new Vector3(x0 + u, 1.03f, z0 + t) : new Vector3(x0 + t, 1.03f, z0 + u);
            bool Free(Vector3 q) { int qx = Mathf.FloorToInt(q.x), qz = Mathf.FloorToInt(q.z); for (int y = 1; y <= 3; y++) if (g.Get(qx, y, qz) != 0) return false; return g.Get(qx, 0, qz) != 0; }
            var paint = new Color(0.62f, 0.59f, 0.50f); var sodium = new Color(0.62f, 0.40f, 0.16f); var dark = new Color(0.09f, 0.09f, 0.13f); var grey = new Color(0.30f, 0.30f, 0.38f);
            float mid = Wd * 0.5f; int step = 0;
            for (float u = 3f; u < L - 3f; u += NoR6b ? 5f : 3.5f, step++)
            {
                uint h = H(x0 + (int)u, z0, step, 790, c.Seed); uint k = h % 100u;
                float jt = (((h >> 8) & 255) / 255f - 0.5f) * 8f;
                // R2: lane arrows and centre dashes are drawn by rule in UndercityFloor; the planner keeps only random wear (patch, oil, manhole, hatch, grate, tyre, crates)
                if (k < 20)
                {
                    var q = Pt(u, mid + jt * 0.3f); if (Free(q)) { AddMark(c, list, Mark.Hatch, q, 3.8f, 5.6f, yawA, paint);
                        foreach (var o in new[] { new Vector2(-2.0f, -2.6f), new Vector2(2.0f, -2.6f), new Vector2(-2.0f, 2.6f), new Vector2(2.0f, 2.6f) }) { var cq = Pt(u + o.y, mid + jt * 0.3f + o.x); if (Free(cq)) AddMark(c, list, Mark.Cones, cq, 0.4f, 0.4f, 0f, sodium); } }
                }
                else if (k < 40) { var q = Pt(u, ((h >> 4) & 1) == 0 ? 3.6f : Wd - 3.6f); if (Free(q)) AddMark(c, list, Mark.Grate, q, 2.2f, 1.1f, yawA + 90f, dark); }
                else if (k < 50) { var q = Pt(u, mid + jt * 0.45f); if (Free(q)) AddMark(c, list, Mark.Manhole, q, 1.1f, 1.1f, 0f, new Color(0.12f, 0.12f, 0.17f)); }
                else if (k < 70) { var q = Pt(u + 2f, mid + jt); if (Free(q)) AddMark(c, list, Mark.Tyre, q, 0.9f, 9f, yawA + (((h >> 12) & 3) - 1.5f) * 2f, dark); }
                else if (k < 80) { var q = Pt(u, ((h >> 4) & 1) == 0 ? 4.4f : Wd - 4.4f); if (Free(q)) AddMark(c, list, Mark.Crates, q, 1.4f, 1.0f, yawA + ((h >> 14) & 3) * 11f, new Color(0.40f, 0.30f, 0.22f)); }
                if (!NoR8 && step % 4 == 0) { var q = Pt(u, mid + jt * 0.7f); if (Free(q)) AddMark(c, list, Mark.Oil, q, 6.5f, 2.4f, yawA + 90f * ((h >> 9) & 1), new Color(0.15f, 0.17f, 0.26f)); }   // sheen: long glossy puddles under the strings
                if (k >= 90) { var q = Pt(u, mid - 4f + jt * 0.2f); if (Free(q)) AddMark(c, list, Mark.Patch, q, 4.0f, 3.0f, yawA, ((h >> 6) & 1) == 0 ? grey : new Color(0.15f, 0.14f, 0.22f)); }
            }
        }

        static bool InMarket(int axis, int v, int u0, int u1)
        {
            foreach (var r in mRects)
                if (axis == 0 ? (u0 >= r[0] - 2 && u1 <= r[2] + 2 && v >= r[1] && v <= r[3]) : (u0 >= r[1] - 2 && u1 <= r[3] + 2 && v >= r[0] && v <= r[2])) return true;
            return false;
        }
        public static bool NoR8;   // captures: the round 7 look
        public const float MarketLow = 10.5f;   // C2: the market streets' strings hang from 10.5 m (9.5 m clear); everywhere else HangLow
        public static bool MarketNear(int x, int z) { foreach (var r in mRects) if (x >= r[0] - 2 && x <= r[2] + 2 && z >= r[1] - 2 && z <= r[3] + 2) return true; return false; }   // the strings' own tolerance (InMarket reads a run within 2 cells of the rectangle)
        public static bool MarketCell(int x, int z) { foreach (var r in mRects) if (x >= r[0] && x <= r[2] && z >= r[1] && z <= r[3]) return true; return false; }

        public static bool IsMarketStall(in UcPiece p) => p.Band == UcBand.Line && p.Group >= MarketGroup && p.Group < GroundGroup;

        static void Market(Ctx c, List<UcPiece> list)
        {
            mx0 = -1; mRects.Clear();
            var u = c.Lv.Under; if (u == null || NoMarket) return;
            MarketAt(c, list, 140, 205, true);
            if (!NoR7) MarketAt(c, list, 30, 97, false);   // round 7: station 02's street has the same set
        }

        public static bool NoR7;   // captures: the round 6b look (no street life, no second market street)

        static void MarketAt(Ctx c, List<UcPiece> list, int sx, int sz, bool primary)
        {
            var g = c.G;
            if (!MarketRect(g, sx, sz, out int x0, out int z0, out int x1, out int z1)) return;
            int w = x1 - x0 + 1, d = z1 - z0 + 1;
            if (Mathf.Min(w, d) < 20 || Mathf.Max(w, d) < 30) return;   // no square here: a street crossing is not a market
            if (primary) { mx0 = x0; mz0 = z0; mx1 = x1; mz1 = z1; }
            mRects.Add(new[] { x0, z0, x1, z1 });
            bool alongX = w >= d; int L = alongX ? w : d, Wd = alongX ? d : w;
            if (!NoR6) MarketFloor(c, list, x0, z0, alongX, L, Wd);
            for (int side = 0; side < 2; side++)
            {
                int dir = alongX ? (side == 0 ? 2 : 3) : (side == 0 ? 0 : 1);
                float t = StallKerb + StallDepth * 0.5f;   // the stall centre, from its edge
                float phase = side == 0 ? 3f : 3f + MarketPitch * 1.5f;
                float pitchBlock = MarketPitch * 3f + MarketAisle;
                for (int k = 0; ; k++)
                {
                    int inBlock = k % 3, block = k / 3;
                    float uc = 2f + phase + block * pitchBlock + inBlock * MarketPitch + MarketPitch * 0.5f;
                    if (uc + MarketPitch * 0.5f > L - 2f) break;
                    uint h = H(x0 + k, z0 + side, 0, 760, c.Seed);
                    if (h % 100u < 35u) continue;   // a gap: not every pitch is let (K2: 35 percent, was 14, with the pitch 5 m, was 4.2)
                    float tt = side == 0 ? t : Wd - t;
                    float px = x0 + (alongX ? uc : tt), pz = z0 + (alongX ? tt : uc);
                    // the awning's footprint (4.4 by 3.2) and its poles stand on open street floor
                    var n = HlDressing.Outward(dir);
                    bool ok = true;
                    for (float a = -2.3f; a <= 2.3f && ok; a += 1.15f)
                        for (float b = -1.3f; b <= 1.4f && ok; b += 0.7f)
                        {
                            var q = new Vector3(px, 0f, pz) + new Vector3(-n.z, 0f, n.x) * a + n * b;
                            int qx = Mathf.FloorToInt(q.x), qz = Mathf.FloorToInt(q.z);
                            for (int y = 1; y <= 5 && ok; y++) if (g.Get(qx, y, qz) != 0) ok = false;
                            if (ok && g.Get(qx, 0, qz) == 0) ok = false;
                        }
                    if (!ok) continue;
                    int cx = Mathf.FloorToInt(px), cz = Mathf.FloorToInt(pz);
                    if (!NoR6) AddMark(c, list, Mark.BayBox, new Vector3(px, 1.03f, pz), 4.5f, 2.5f, alongX ? 90f : 0f, new Color(0.60f, 0.57f, 0.48f));
                    list.Add(new UcPiece
                    {
                        Shape = UcShape.CableLine, Band = UcBand.Line, Pos = new Vector3(px, 1f, pz), End = new Vector3(px, 1f, pz), Size = new Vector3(4.4f, 3.8f, 2.6f), Dir = dir, Proud = 1.3f, Floor = 1f,
                        Colour = UcColour.Canvas, Lit = false, Chunk = ChunkAt(c, cx, 0, cz), Cx = cx, Cy = 1, Cz = cz, Group = MarketGroup + k, Shop = UcShop.Food
                    });
                }
                if (!NoR7)
                {
                    // street life in the aisles between the stall blocks, on the kerb (the middle 14 m stays clear; nothing here collides)
                    for (int block = 0; ; block++)
                    {
                        float gc = 2f + phase + block * pitchBlock + MarketPitch * 3f + MarketAisle * 0.5f;
                        if (gc + 2.2f > L - 2f) break;
                        uint h = H(x0 + block, z0 + side, 1, 770, c.Seed);
                        int sub = 1 + (int)(h % 4u);   // 1 cart, 2 kiosk, 3 parked vehicle, 4 barrels and crates
                        if (sub == 3 && (h >> 8) % 3u == 0) sub = 1;
                        float depth = sub == 3 ? 1.9f : sub == 2 ? 2.4f : 1.8f;
                        float tt = side == 0 ? StallKerb + depth * 0.5f : Wd - StallKerb - depth * 0.5f;
                        var n = HlDressing.Outward(dir);
                        float px = x0 + (alongX ? gc : tt), pz = z0 + (alongX ? tt : gc);
                        bool ok = true;
                        for (float a = -2.1f; a <= 2.1f && ok; a += 1.05f)
                            for (float b = -depth * 0.5f; b <= depth * 0.5f && ok; b += 0.6f)
                            {
                                var q = new Vector3(px, 0f, pz) + new Vector3(-n.z, 0f, n.x) * a + n * b;
                                int qx = Mathf.FloorToInt(q.x), qz = Mathf.FloorToInt(q.z);
                                for (int y = 1; y <= 4 && ok; y++) if (g.Get(qx, y, qz) != 0) ok = false;
                                if (ok && g.Get(qx, 0, qz) == 0) ok = false;
                            }
                        if (!primary && side == 0 && !NoR8)
                        {
                            // round 8: a street whose walls cannot hold a string (station 02's north side is open) gets pole pairs: two 10 m poles, one on each kerb, three strings between their tops
                            float uP = gc + 3.4f; float len = Wd - 1.0f;
                            var np = HlDressing.Outward(dir);
                            float ppx = x0 + (alongX ? uP : 0.5f), ppz = z0 + (alongX ? 0.5f : uP);
                            var far = new Vector3(ppx, 1f, ppz) + np * len;
                            bool pk = uP + 0.5f < L - 2f;
                            for (float tq = 0f; tq <= len && pk; tq += 1f)
                            {
                                var q = new Vector3(ppx, 0f, ppz) + np * tq; int qx = Mathf.FloorToInt(q.x), qz = Mathf.FloorToInt(q.z);
                                for (int y = 1; y <= 13 && pk; y++) if (g.Get(qx, y, qz) != 0) pk = false;
                                if (pk && g.Get(qx, 0, qz) == 0) pk = false;
                            }
                            if (pk)
                            {
                                int pcx = Mathf.FloorToInt(ppx), pcz = Mathf.FloorToInt(ppz);
                                list.Add(new UcPiece
                                {
                                    Shape = UcShape.CableLine, Band = UcBand.Line, Pos = new Vector3(ppx, 1f, ppz), End = far, Size = new Vector3(len, 0f, 0f), Dir = dir, Proud = len, Floor = 1f,
                                    Colour = UcColour.Canvas, Lit = false, Chunk = ChunkAt(c, pcx, 0, pcz), Cx = pcx, Cy = 1, Cz = pcz, Group = MarketGroup + (5 << 16) + block, Shop = UcShop.Food
                                });
                            }
                        }
                        if (!ok) continue;
                        int cx = Mathf.FloorToInt(px), cz = Mathf.FloorToInt(pz);
                        // a vehicle lies along the kerb (its long side along the street); the rest face the lane
                        list.Add(new UcPiece
                        {
                            Shape = UcShape.CableLine, Band = UcBand.Line, Pos = new Vector3(px, 1f, pz), End = new Vector3(px, 1f, pz), Size = new Vector3(4.2f, 3.0f, depth), Dir = dir, Proud = depth * 0.5f, Floor = 1f,
                            Colour = UcColour.Canvas, Lit = false, Chunk = ChunkAt(c, cx, 0, cz), Cx = cx, Cy = 1, Cz = cz, Group = MarketGroup + (sub << 16) + block, Shop = UcShop.Food
                        });
                    }
                }
            }
        }
    
        // ---- S7 round 5 (lead 2026-11-23): the ground. The play camera sees mostly asphalt, so every street gets flat marks laid on its floor: patched
        // asphalt, oil stains, manholes, painted bays, arrows, lane dashes, worn stencils, gutters with litter. All flat (a few centimetres), no
        // collision, merged into the region's lit mesh (no new draw). Wear varies by 48 m cell; lanes get the most; the middle of a street of 24 m or more
        // (a fight street) gets flat paint only, never litter.

        public const int GroundGroup = 1 << 23;
        public static bool NoR5;   // tests and captures: the round 4 look (no ground marks, no lane densify, no new roof pieces)
        public enum Mark : byte { Patch, Oil, Manhole, Bays, Arrow, Stencil, Gutter, Dashes, Hatch, Grate, Tyre, Cones, BayBox, Crates }
        public static bool NoR6;   // captures: round 5 look (no market floor dressing)
        public static bool IsGroundMark(in UcPiece p) => p.Band == UcBand.Line && p.Group >= GroundGroup && p.Group < LaneGroup;
        public const int LaneGroup = 1 << 24;
        public static bool IsLaneWall(in UcPiece p) => p.Band == UcBand.Line && p.Group >= LaneGroup;
        static bool laneSwag;
        public static bool NoR6b;   // captures: the round 6a look (no lanes, no extra ground wear, market strings at 9 m)
        public static Mark MarkOf(in UcPiece p) => (Mark)(p.Group - GroundGroup);

        /// K2: the share of ground-mark cells kept (the audit: 2 339 marks to about 950, at most 25 in one frame).
        public const float GroundShare = 0.5f;

        static void GroundMarks(Ctx c, List<UcPiece> list)
        {
            if (NoR5 || c.Lv.Under == null) return;
            var g = c.G; int W = c.MaxX, D = g.D;
            bool Street(int x, int z) { for (int y = 1; y <= 6; y++) if (g.Get(x, y, z) != 0) return false; return g.Get(x, 0, z) != 0; }
            for (int bz = 2; bz < D - 6; bz += 4)
                for (int bx = 2; bx < W - 6; bx += 4)
                {
                    int cx = bx + 2, cz = bz + 2;
                    if (!Street(bx, bz) || !Street(bx + 3, bz) || !Street(bx, bz + 3) || !Street(bx + 3, bz + 3) || !Street(cx, cz)) continue;
                    if (MarketCell(cx, cz)) continue;   // the market has its own floor
                    uint h = H(bx, bz, 0, 780, c.Seed);
                    float wear = 0.45f + (H(bx / 48, bz / 48, 0, 781, c.Seed) % 100u) / 100f * 1.0f;   // 0.45 .. 1.45 by 48 m cell
                    int fe = HlDressing.FreeRun(g, cx, 1, cz, 0, 40), fw = HlDressing.FreeRun(g, cx, 1, cz, 1, 40), fn = HlDressing.FreeRun(g, cx, 1, cz, 2, 40), fs = HlDressing.FreeRun(g, cx, 1, cz, 3, 40);
                    int fx = fe + fw + 1, fz = fn + fs + 1;
                    bool alongX = fx >= fz; int width = alongX ? fz : fx; bool lane = width <= 23;
                    float any = (lane ? 0.62f : 0.30f) * wear * (NoR6b ? 1f : 1.3f) * GroundShare;
                    if ((h & 1023u) / 1023f >= any) continue;
                    // the nearest wall and its distance
                    int wd = 0, best = fe; if (fw < best) { best = fw; wd = 1; } if (fn < best) { best = fn; wd = 2; } if (fs < best) { best = fs; wd = 3; }
                    var wn = -HlDressing.Outward(wd);   // toward the wall
                    float wallDist = best + 0.5f;
                    float jx = ((h >> 10) & 3) - 1.5f, jz = ((h >> 12) & 3) - 1.5f;
                    var at = new Vector3(cx + jx * 0.5f, 1.03f, cz + jz * 0.5f);
                    var axis = alongX ? Vector3.right : Vector3.forward; float yawAxis = alongX ? 90f : 0f;
                    uint roll = (h >> 14) % 100u;
                    Mark kind; float w = 0, dd = 0, yaw = yawAxis; Color col; Vector3 pos = at;
                    // K2: the branches are exclusive (a failed gate drops the mark; it no longer falls through to an arrow), arrows and dashes only on a street with a lane pair (14 m or more across)
                    bool axisStreet = width >= 14;
                    if (roll < 12) { kind = Mark.Patch; w = 2.6f + ((h >> 20) & 3) * 1.1f; dd = 2.0f + ((h >> 22) & 3) * 1.0f; col = ((h >> 24) & 1) == 0 ? new Color(0.17f, 0.16f, 0.25f) : new Color(0.38f, 0.37f, 0.48f); }
                    else if (roll < 20) { kind = Mark.Oil; w = 1.4f + ((h >> 20) & 3) * 0.5f; dd = w * 0.7f; yaw = ((h >> 22) & 255) * 1.4f; col = new Color(0.07f, 0.07f, 0.12f); }
                    else if (roll < 23) { kind = Mark.Manhole; w = 1.1f; dd = 1.1f; col = new Color(0.12f, 0.12f, 0.17f); }
                    else if (roll < 37) { if (wallDist > 4f) continue; kind = Mark.Bays; w = 2.4f; dd = 4.4f; yaw = Mathf.Atan2(wn.x, wn.z) * Mathf.Rad2Deg; pos = new Vector3(cx, 1.03f, cz) + wn * Mathf.Max(0.5f, wallDist - 3.0f); col = new Color(0.62f, 0.60f, 0.52f); }
                    else if (roll < 42) continue;   // R2: arrows are drawn by rule
                    else if (roll < 48) { kind = Mark.Stencil; w = 3.0f; dd = 1.2f; yaw = yawAxis + 90f * ((h >> 20) & 1); col = new Color(0.60f, 0.56f, 0.46f); }
                    else if (roll < 66) { if (wallDist > 4f || (!lane && wallDist > 3.5f)) continue; kind = Mark.Gutter; w = 6f; dd = 0.7f; yaw = Mathf.Atan2(wn.x, wn.z) * Mathf.Rad2Deg + 90f; pos = new Vector3(cx, 1.03f, cz) + wn * (wallDist - 0.4f); col = new Color(0.10f, 0.10f, 0.15f); }
                    else continue;   // R2: centre dashes are drawn by rule
                    if (!Street((int)pos.x, (int)pos.z)) continue;
                    if (!MarkFits(g, pos, w, dd, yaw)) continue;   // the whole mark on open street, not only its middle
                    int px = Mathf.FloorToInt(pos.x), pz = Mathf.FloorToInt(pos.z);
                    list.Add(new UcPiece
                    {
                        Shape = UcShape.CableLine, Band = UcBand.Line, Pos = pos, End = new Vector3(col.r, col.g, col.b), Size = new Vector3(w, 0f, dd), Dir = -1, Proud = yaw, Floor = 1f, Colour = UcColour.Structure,
                        Chunk = ChunkAt(c, px, 0, pz), Cx = px, Cy = 1, Cz = pz, Group = GroundGroup + (int)kind
                    });
                }
        }
    
        // ---- S7 round 6 part two: the three walled lanes (x 140 z 8..87, x 40 z 107..195, x 120 z 107..195; 14 m wide), the dense favela lanes.
        // Found from the grid (a lane exists where the rectangle is open floor between walls), so a map without them gets none. Shop fronts open in
        // them (MouthOk reads the zone as a street), the overhead layer runs at its densest (cables, laundry, lights, tarps, bowed swags along both
        // walls), and the walls carry AC units, balconies, pipes and painted sign boards flush to the face (under 1 m proud, none lit: no sign count).
        // The sky strip above the lane middle is not kept clear: the spans are thin wires and tarps are 1 to 2 m cloth, so the chase camera sees the mech
        // through them; the wire layer is 11 m and up.

        static readonly List<Vector4> lanes = new List<Vector4>();   // x, z, w (across), d (along)
        static readonly int[][] laneRects = { new[] { 140, 8, 14, 79 }, new[] { 40, 107, 14, 88 }, new[] { 120, 107, 14, 88 } };
        public const int LaneWallKinds = 4;

        static void FindLanes(Ctx c)
        {
            lanes.Clear();
            var g = c.G; if (c.Lv.Under == null || NoR6b) return;
            foreach (var r in laneRects)
            {
                int cx = r[0] + r[2] / 2, cz = r[1] + r[3] / 2;
                if (g.Get(cx, 1, cz) == 0 && g.Get(cx, 0, cz) != 0 && g.Get(r[0] - 1, RefY, cz) != 0 && g.Get(r[0] + r[2], RefY, cz) != 0) lanes.Add(new Vector4(r[0], r[1], r[2], r[3]));
            }
        }

        public static bool InLaneZone(int x, int z)
        {
            foreach (var r in lanes) if (x >= r.x - 2 && x <= r.x + r.z + 1 && z >= r.y && z < r.y + r.w) return true;
            return false;
        }

        static void LaneWalls(Ctx c, List<UcPiece> list)
        {
            var g = c.G;
            foreach (var r in lanes)
            {
                int x0 = (int)r.x, z0 = (int)r.y, w = (int)r.z, d = (int)r.w;
                for (int side = 0; side < 2; side++)
                {
                    int wallX = side == 0 ? x0 - 1 : x0 + w; float face = side == 0 ? x0 : x0 + w; int dir = side == 0 ? 0 : 1;
                    var n = HlDressing.Outward(dir);
                    for (float u = 2f; u < d - 2f; u += 3.2f)
                    {
                        int z = z0 + (int)u;
                        uint h = H(wallX, z, side, 800, c.Seed);
                        int up = SolidUp(g, wallX, z, 3);
                        uint k = (h >> 3) % 100u;
                        int kind; float y, ww, hh, proud; Color col;
                        if (k < 28) { kind = 0; ww = 1.2f; hh = 0.8f; proud = 0.65f; y = 3.6f + ((h >> 9) & 7) * 0.7f; col = ((h >> 12) & 1) == 0 ? new Color(0.45f, 0.46f, 0.55f) : new Color(0.66f, 0.64f, 0.58f); }
                        else if (k < 50) { kind = 1; ww = 2.6f; hh = 1.1f; proud = 1.0f; y = 5.2f + ((h >> 9) & 7) * 0.8f; col = new Color(0.20f, 0.20f, 0.28f); }
                        else if (k < 70) { kind = 2; ww = 0.25f; hh = Mathf.Min(up + 2f, 12f); proud = 0.3f; y = 1f + hh * 0.5f; col = ((h >> 12) & 1) == 0 ? new Color(0.30f, 0.30f, 0.38f) : new Color(0.34f, 0.22f, 0.16f); }
                        else { kind = 3; ww = 1.7f; hh = 0.65f; proud = 0.2f; y = 4.6f + ((h >> 9) & 3) * 0.5f; uint cr = (h >> 14) % 100u; col = cr < 40 ? new Color(0.70f, 0.46f, 0.14f) : cr < 72 ? new Color(0.72f, 0.36f, 0.10f) : cr < 92 ? new Color(0.80f, 0.74f, 0.58f) : new Color(0.62f, 0.12f, 0.16f); }
                        if (kind != 2 && (y + hh * 0.5f > up + 2.5f)) continue;
                        if (y - hh * 0.5f - 1f < WallLow) proud = Mathf.Min(proud, LowProud);   // C1: below 8 m at most 0.3 m proud
                        // wall solid from the piece's bottom to its top, open air in front of it
                        bool ok = true;
                        for (float yy = y - hh * 0.5f; yy <= y + hh * 0.5f && ok; yy += 0.5f) if (g.Get(wallX, Mathf.FloorToInt(yy), z) == 0 || g.Get(wallX + (side == 0 ? 1 : -1), Mathf.FloorToInt(yy), z) != 0) ok = false;
                        if (!ok) continue;
                        const float embed = 0.3f;
                        var pos = new Vector3(face + n.x * ((proud - embed) * 0.5f), y, z + 0.5f);
                        int px = Mathf.FloorToInt(pos.x), pz = Mathf.FloorToInt(pos.z);
                        list.Add(new UcPiece
                        {
                            Shape = UcShape.CableLine, Band = UcBand.Line, Pos = pos, End = new Vector3(col.r, col.g, col.b), Size = new Vector3(ww, hh, proud + embed), Dir = dir, Proud = proud, Floor = 1f, Colour = UcColour.Structure,
                            Chunk = ChunkAt(c, wallX, Mathf.FloorToInt(y), z), Cx = wallX, Cy = 1, Cz = z, Group = LaneGroup + kind
                        });
                    }
                    // the wall foot: low clutter and wear along it (flat marks and 0.4 m crates, no collider)
                    for (float u = 1.5f; u < d - 1.5f; u += 4.2f)   // K2: was 2.6 m
                    {
                        int z = z0 + (int)u; uint h = H(wallX, z, side, 801, c.Seed); uint k = h % 100u;
                        float tx = face + n.x * (0.5f + ((h >> 8) & 3) * 0.35f); var at = new Vector3(tx, 1.03f, z + 0.5f);
                        if (g.Get(Mathf.FloorToInt(at.x), 1, z) != 0) continue;
                        if (k < 30) AddMark(c, list, Mark.Crates, at, 1.3f, 0.9f, 90f + ((h >> 12) & 3) * 8f, new Color(0.40f, 0.30f, 0.22f));
                        else if (k < 48) AddMark(c, list, Mark.Gutter, at, 5f, 0.7f, 90f, new Color(0.08f, 0.08f, 0.13f));
                        else if (k < 62) AddMark(c, list, Mark.Grate, at, 1.8f, 0.9f, 0f, new Color(0.08f, 0.08f, 0.12f));
                        else if (k < 78) AddMark(c, list, Mark.Oil, at + n * 0.8f, 2.0f, 1.4f, ((h >> 16) & 255) * 1.4f, new Color(0.06f, 0.06f, 0.10f));
                        else AddMark(c, list, Mark.Patch, at + n * 1.5f, 3.2f, 2.4f, 90f, new Color(0.16f, 0.15f, 0.24f));
                    }
                }
                // the lane's middle: worn paint down it and a manhole or two (flat; a mech passes over)
                for (float u = 4f; u < d - 4f; u += 14f)   // K2: was 9 m
                {
                    uint h = H(x0, z0 + (int)u, 0, 802, c.Seed);
                    if (((h >> 3) & 3) == 0) AddMark(c, list, Mark.Manhole, new Vector3(x0 + w * 0.5f + 2f, 1.03f, z0 + u + 3f), 1.1f, 1.1f, 0f, new Color(0.12f, 0.12f, 0.17f));
                }
            }
        }
    }
}
