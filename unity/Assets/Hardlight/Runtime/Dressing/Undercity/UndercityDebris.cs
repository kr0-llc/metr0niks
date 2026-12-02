using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Sim;
using UnityEngine;
using Cell = Hardlight.Runtime.Dressing.UndercityFloor.Cell;

namespace Hardlight.Runtime.Dressing
{
    public enum DebrisKind : byte { Bin, Bags, Crates, Cardboard, Pallet, Barrel, Litter }

    /// One piece of street debris. Pos is the base centre on the floor; Size x runs along the wall, y is the height, z stands out from the wall;
    /// Dir is the wall's outward facing (HlDressing's 0 +x, 1 -x, 2 +z, 3 -z; the kerb litter has the way to the road); Variant picks the composition.
    public struct DebrisPiece { public DebrisKind Kind; public Vector3 Pos; public float Yaw; public Vector3 Size; public int Dir; public byte Variant; public uint Hash; public int Free; public float Reach; }

    // R4 (kr0 report 38faf25a, 2026-12-02: "the slums needs more debris and trash placed in logical places"). Wave 0 cut the scattered clutter on purpose, so
    // this is not scatter: every piece has a reason, taken from the street. Pure plan (same district and seed, same list; its own hash stream), view only,
    // nothing collides, nothing is read by the sim.
    //   mouths   a bin (and often a bag heap on the other side) at the wall foot a doorway's width from each open shop mouth: that is where a shop's rubbish goes
    //   alleys   a broken pallet or a crate stack just inside each alley's mouth, against the wall
    //   plazas   a burnt barrel (sometimes two) in the corner of each plaza, against a wall
    //   walls    crates, flattened cardboard, bag heaps and bins against the wall along the paved footway, now and then
    //   kerbs    a handful of litter on the paver next to a drain grate on the kerb line (the grates UndercityFloor lays)
    // Rules: against a wall whose floor is paved (a footway) or at the foot of a street at least 12 m across, the piece's far edge at most half the free
    // width minus 3.5 m from the wall (a 7 m band down the middle stays clear), the whole footprint on open floor with a wall behind its whole span,
    // 5 m between pieces, 5 pieces per 100 m of one side of one street at most, clear of the insertion, the extraction disc, the street props, the
    // crates and the shop counters.
    public static class UndercityDebris
    {
        public static bool Enabled = true;
        public const int Salt = 0x3D8B;
        public const int CapPer100 = 5;            // pieces on one side of one street per 100 m, outside the slum
        public const int CapSlum = 8;              // the slum (west of SlumX) is heavier
        public const float SlumX = 306f;           // kr0 2026-12-02: more debris in the slums, tidier elsewhere (bins by doors only, litter sparse)
        public static bool InSlum(float x) => x < SlumX;
        public const float Gap = 5f, ClearBand = 3.5f, MinFree = 12f, WallGap = 0.08f;
        public const int WallChance = 115, MouthChance = 90, AlleyChance = 65, DrainChance = 50, TidyMouthChance = 100, TidyDrainChance = 40, LitterCapSlum = 6, LitterCapTidy = 4;   // per mille / percent (see each use)

        static readonly int[] DX = { 1, -1, 0, 0 }, DZ = { 0, 0, 1, -1 };

        /// Heaps are drawn a third larger than a bin-and-crate yard's real sizes: the 8 m mech and the play camera read a 0.8 m heap as nothing.
        public const float Scale = 1.3f;

        public static Vector3 SizeOf(DebrisKind k) => k == DebrisKind.Litter ? new Vector3(1.2f, 0.15f, 0.75f) : Scale * BaseSize(k);

        static Vector3 BaseSize(DebrisKind k)
        {
            switch (k)
            {
                case DebrisKind.Bin: return new Vector3(1.9f, 1.2f, 0.85f);
                case DebrisKind.Bags: return new Vector3(1.3f, 0.85f, 0.95f);
                case DebrisKind.Crates: return new Vector3(1.9f, 1.8f, 1.05f);
                case DebrisKind.Cardboard: return new Vector3(1.5f, 0.7f, 1.05f);
                case DebrisKind.Pallet: return new Vector3(1.4f, 1.3f, 1.0f);
                case DebrisKind.Barrel: return new Vector3(1.7f, 1.0f, 0.85f);
                default: return new Vector3(0.9f, 0.15f, 0.55f);
            }
        }

        static uint H(int a, int b, int c, int d, int seed) => HlDressing.Hash(a, b, c, d + Salt, seed ^ 0x7C1D);

        /// The key a piece counts against: one side of one street, per 100 m of it.
        public static long CapKey(in DebrisPiece p)
        {
            bool alongX = p.Dir >= 2;   // a wall facing z runs along x
            int plane = Mathf.FloorToInt(alongX ? p.Pos.z : p.Pos.x), along = Mathf.FloorToInt(alongX ? p.Pos.x : p.Pos.z) / 100;
            return ((long)p.Dir << 40) ^ ((long)(plane & 0xFFFF) << 20) ^ (long)along;
        }

        sealed class Ctx
        {
            public District D; public VoxelGrid G; public UndercityFloor.Plan Fp; public int Seed, W, Dp;
            public readonly List<DebrisPiece> Out = new List<DebrisPiece>();
            public readonly Dictionary<long, int> Count = new Dictionary<long, int>();
            public readonly List<Vector3> Hard = new List<Vector3>();   // x, z in (x, z), radius in y
            public Vector3 Ins; public Vector2 Ext; public float ExtR; public bool MouthPass;
            public Cell At(int x, int z) => x < 0 || z < 0 || x >= W || z >= Dp ? Cell.None : Fp.Kind[z * W + x];
        }

        public static List<DebrisPiece> Plan(District d, int seed, IReadOnlyList<UcPiece> uc, IReadOnlyList<StreetProp> props, IReadOnlyList<HlDressing.Item> items)
        {
            var c = new Ctx { D = d, G = d.Grid, Seed = seed };
            if (!Enabled || d == null || d.Level == null || d.Level.Profile != ProfileId.Undercity || c.G == null) return c.Out;
            var lv = d.Level;
            c.Fp = UndercityFloor.Lay(d); c.W = c.Fp.W; c.Dp = c.Fp.D;
            c.Ins = Billboards.InsertPoint(lv);
            c.ExtR = lv.ExtractR + 3f; c.Ext = lv.Extract != null ? new Vector2(lv.Extract[0] + 0.5f, lv.Extract[2] + 0.5f) : new Vector2(-999, -999);
            if (props != null) foreach (var p in props) c.Hard.Add(new Vector3(p.Pos.x, p.Pos.z, 3.5f));
            if (items != null) foreach (var it in items) if (it.Kind == HlDressing.Kind.Crate) c.Hard.Add(new Vector3(it.Pos.x, it.Pos.z, 2.5f));
            var mouths = new List<UcPiece>();
            if (uc != null)
                foreach (var p in uc)
                {
                    if (p.Band != UcBand.Mouth) continue;
                    if (p.Shape == UcShape.MouthGlow) mouths.Add(p);
                    else if (p.Shape == UcShape.Counter) c.Hard.Add(new Vector3(p.Pos.x, p.Pos.z, 2.2f + Mathf.Max(p.Size.x, p.Size.z) * 0.5f));
                }
            mouths.Sort((a, b) => a.Pos.x != b.Pos.x ? a.Pos.x.CompareTo(b.Pos.x) : a.Pos.z != b.Pos.z ? a.Pos.z.CompareTo(b.Pos.z) : a.Dir.CompareTo(b.Dir));
            // 1. mouths
            c.MouthPass = true;
            foreach (var m in mouths)
            {
                if (m.Dir < 0 || m.Cy != 1) continue;
                uint h = H(Mathf.FloorToInt(m.Pos.x), Mathf.FloorToInt(m.Pos.z), m.Dir, 1, seed);
                bool slumM = InSlum(m.Pos.x);
                if (h % 100u >= (slumM ? MouthChance : TidyMouthChance)) continue;
                int side = ((h >> 8) & 1) == 0 ? -1 : 1;
                float reach = m.Size.x * 0.5f + 1.5f;
                TryWall(c, DebrisKind.Bin, m.Cx, m.Cz, m.Dir, side * reach, h);
                if (slumM && ((h >> 12) & 3) != 0) TryWall(c, DebrisKind.Bags, m.Cx, m.Cz, m.Dir, -side * reach, h >> 3);
            }
            c.MouthPass = false;
            // 2. alley mouths and 3. plazas
            foreach (var r in UndercityFloor.PavedRects(d.Level?.MapName))
            {
                if (r.Axis == 2 || !InSlum(r.X0)) continue;   // alley and plaza heaps and barrels are the slum's
                if (r.Axis < 0) Plaza(c, r);
                else Alley(c, r);
            }
            // 4. along the footway
            for (int z = 0; z < c.Dp; z++)
                for (int x = 0; x < c.W; x++)
                {
                    if (c.At(x, z) != Cell.Sidewalk || !InSlum(x + 0.5f)) continue;   // footway heaps only in the slum
                    for (int dir = 0; dir < 4; dir++)
                    {
                        // the wall is the building on the side opposite to dir: the wall cell sits at (x - DX, z - DZ) and faces dir
                        int wx = x - DX[dir], wz = z - DZ[dir];
                        if (c.At(wx, wz) != Cell.Building) continue;
                        uint h = H(x, z, dir, 4, seed);
                        if (h % 1000u >= WallChance) continue;
                        uint k = (h >> 10) % 100u;
                        var kind = k < 26u ? DebrisKind.Crates : k < 50u ? DebrisKind.Cardboard : k < 74u ? DebrisKind.Bags : k < 92u ? DebrisKind.Bin : DebrisKind.Pallet;
                        TryWall(c, kind, wx, wz, dir, 0f, h);
                    }
                }
            // 5. the kerb line next to the drain grates
            Kerb(c);
            return c.Out;
        }

        // A wall cell (a building column) and the facing dir of the open floor in front: where along it and how deep a piece of this kind stands.
        static bool TryWall(Ctx c, DebrisKind kind, int wx, int wz, int dir, float along, uint h)
        {
            var g = c.G; var size = SizeOf(kind);
            var n = new Vector3(DX[dir], 0, DZ[dir]); var t = Billboards.Tangent(dir);
            var face = new Vector3(wx + 0.5f, 1f, wz + 0.5f) + n * 0.5f;
            var pos = face + n * (size.z * 0.5f + WallGap) + t * along;
            int free = HlDressing.FreeRun(g, wx, 1, wz, dir, 64);
            float reach = size.z + WallGap;
            if (!Fits(c, pos, dir, size, free, reach, true)) return false;
            Add(c, new DebrisPiece { Kind = kind, Pos = pos, Yaw = Quaternion.LookRotation(n, Vector3.up).eulerAngles.y, Size = size, Dir = dir, Variant = (byte)(h >> 20), Hash = h, Free = free, Reach = reach });
            return true;
        }

        static bool Fits(Ctx c, Vector3 pos, int dir, Vector3 size, int free, float reach, bool wall)
        {
            if (free < MinFree || reach > free * 0.5f - ClearBand) return false;
            var d2 = new Vector2(pos.x, pos.z);
            if ((d2 - new Vector2(c.Ins.x, c.Ins.z)).sqrMagnitude < 14f * 14f) return false;
            if ((d2 - c.Ext).sqrMagnitude < c.ExtR * c.ExtR) return false;
            foreach (var hp in c.Hard) if ((d2 - new Vector2(hp.x, hp.y)).sqrMagnitude < hp.z * hp.z) return false;
            foreach (var q in c.Out) { var dq = new Vector2(q.Pos.x - pos.x, q.Pos.z - pos.z); if (dq.sqrMagnitude < Gap * Gap) return false; }
            // the footprint on open floor (paved, lane or open ground), a wall behind the whole span
            var n = new Vector3(DX[dir], 0, DZ[dir]); var t = Billboards.Tangent(dir);
            for (float s = -size.x * 0.5f; s <= size.x * 0.5f + 0.01f; s += 0.5f)
                for (float o = -size.z * 0.5f; o <= size.z * 0.5f + 0.01f; o += size.z * 0.5f)
                {
                    var q = pos + t * s + n * o; int qx = Mathf.FloorToInt(q.x), qz = Mathf.FloorToInt(q.z);
                    var k = c.At(qx, qz);
                    if (k == Cell.None || k == Cell.Building) return false;
                    if (c.G.Get(qx, 1, qz) != 0 || c.G.Get(qx, 0, qz) == 0) return false;
                }
            if (wall)
                for (float s = -size.x * 0.5f; s <= size.x * 0.5f + 0.01f; s += 0.5f)
                {
                    var q = pos + t * s - n * (size.z * 0.5f + WallGap + 0.3f); int qx = Mathf.FloorToInt(q.x), qz = Mathf.FloorToInt(q.z);
                    if (c.At(qx, qz) != Cell.Building) return false;
                }
            return true;
        }

        static void Add(Ctx c, DebrisPiece p)
        {
            if (!InSlum(p.Pos.x) && !(c.MouthPass && p.Kind == DebrisKind.Bin)) return;   // outside the slum only an upright bin by a door
            long key = CapKey(p); c.Count.TryGetValue(key, out int n);
            if (n >= (InSlum(p.Pos.x) ? CapSlum : CapPer100)) return;
            c.Count[key] = n + 1; c.Out.Add(p);
        }

        static void Alley(Ctx c, UndercityFloor.StreetRect r)
        {
            for (int end = 0; end < 2; end++)
            {
                uint h = H(r.X0, r.Z0, end, 2, c.Seed);
                if (h % 100u >= AlleyChance) continue;
                int side = (int)((h >> 8) & 1u);   // which edge of the alley
                for (int step = 2; step <= 8; step++)
                {
                    int wx, wz, dir;
                    if (r.Axis == 1) { int z = end == 0 ? r.Z0 + step : r.Z1 - 1 - step; wx = side == 0 ? r.X0 - 1 : r.X1; wz = z; dir = side == 0 ? 0 : 1; }
                    else { int x = end == 0 ? r.X0 + step : r.X1 - 1 - step; wx = x; wz = side == 0 ? r.Z0 - 1 : r.Z1; dir = side == 0 ? 2 : 3; }
                    if (c.At(wx, wz) != Cell.Building) continue;
                    var kind = ((h >> 12) & 3) == 0 ? DebrisKind.Crates : DebrisKind.Pallet;
                    if (TryWall(c, kind, wx, wz, dir, 0f, h)) break;
                }
            }
        }

        static void Plaza(Ctx c, UndercityFloor.StreetRect r)
        {
            uint h = H(r.X0, r.Z0, 0, 3, c.Seed);
            int corner = (int)((h >> 4) & 3);
            // the walls round the plaza, from the chosen corner on: a wall cell on its rim with open floor in front
            for (int k = 0; k < 4; k++)
            {
                int cn = (corner + k) & 3; bool right = (cn & 1) != 0, top = (cn & 2) != 0;
                for (int s = 1; s <= 6; s++)
                {
                    // along the x rim at the corner's z, then along the z rim at the corner's x
                    int wx, wz, dir;
                    if (k % 2 == 0) { wx = right ? r.X1 - 1 - s : r.X0 + s; wz = top ? r.Z1 : r.Z0 - 1; dir = top ? 3 : 2; }
                    else { wx = right ? r.X1 : r.X0 - 1; wz = top ? r.Z1 - 1 - s : r.Z0 + s; dir = right ? 1 : 0; }
                    if (c.At(wx, wz) != Cell.Building) continue;
                    if (TryWall(c, DebrisKind.Barrel, wx, wz, dir, 0f, h)) { goto next; }
                }
            }
        next:;
        }

        static void Kerb(Ctx c)
        {
            int W = c.W, D = c.Dp;
            for (int z = 0; z < D; z++)
                for (int x = 0; x < W; x++)
                {
                    if (c.Fp.Kind[z * W + x] != Cell.Lane) continue;
                    int axis = c.Fp.Axis[z * W + x], along = axis == 1 ? z : x;
                    uint h0 = HlDressing.Hash(x / 64, z / 64, 3, UndercityFloor.Salt, c.Seed);
                    int m = (along + (int)(h0 % (uint)UndercityFloor.DrainEvery)) % UndercityFloor.DrainEvery; if (m < 0) m += UndercityFloor.DrainEvery;
                    if (m != 0) continue;
                    for (int k = 0; k < 4; k++)
                    {
                        int dx = k == 0 ? 1 : k == 1 ? -1 : 0, dz = k == 2 ? 1 : k == 3 ? -1 : 0;
                        if ((axis == 1) != (dx != 0)) continue;
                        if (c.At(x + dx, z + dz) != Cell.Sidewalk) continue;
                        uint h = H(x, z, k, 5, c.Seed);
                        if (h % 100u >= (InSlum(x + 0.5f) ? DrainChance : TidyDrainChance)) continue;
                        // on the paver, a hand from the kerb stone, beside the grate (half a metre along)
                        var pos = new Vector3(x + 0.5f + dx * 1.0f + (dz != 0 ? 0.8f : 0f), 1f, z + 0.5f + dz * 1.0f + (dx != 0 ? 0.8f : 0f));
                        // the cell must be paved sidewalk and the street's wall must stand behind the footway (an alley's footway band is the same)
                        int px = Mathf.FloorToInt(pos.x), pz = Mathf.FloorToInt(pos.z);
                        if (c.At(px, pz) != Cell.Sidewalk) continue;
                        int dir = k;   // toward the road is -d: the piece faces the way the drain faces
                        var size = SizeOf(DebrisKind.Litter);
                        // the street's width around it keeps the walkway: litter is flat, so only the exclusions apply
                        var d2 = new Vector2(pos.x, pos.z);
                        if ((d2 - new Vector2(c.Ins.x, c.Ins.z)).sqrMagnitude < 14f * 14f || (d2 - c.Ext).sqrMagnitude < c.ExtR * c.ExtR) continue;
                        bool bad = false;
                        foreach (var hp in c.Hard) if ((d2 - new Vector2(hp.x, hp.y)).sqrMagnitude < hp.z * hp.z) { bad = true; break; }
                        if (bad) continue;
                        foreach (var q in c.Out) { var dq = new Vector2(q.Pos.x - pos.x, q.Pos.z - pos.z); if (dq.sqrMagnitude < (q.Kind == DebrisKind.Litter ? 9f : Gap * 0.5f) * (q.Kind == DebrisKind.Litter ? 9f : Gap * 0.5f)) { bad = true; break; } }
                        if (bad) continue;
                        var piece = new DebrisPiece { Kind = DebrisKind.Litter, Pos = pos, Yaw = (float)((h >> 8) % 360u), Size = size, Dir = dir, Variant = (byte)(h >> 20), Hash = h, Free = 99, Reach = 0f };
                        // the litter flat on the footway counts against its own side of the street, a cap of its own so it never crowds out a heap
                        long key = CapKey(piece) ^ 0x5000000000000000L; c.Count.TryGetValue(key, out int n);
                        if (n >= (InSlum(pos.x) ? LitterCapSlum : LitterCapTidy)) continue;
                        c.Count[key] = n + 1; c.Out.Add(piece);
                    }
                }
        }
    }
}
