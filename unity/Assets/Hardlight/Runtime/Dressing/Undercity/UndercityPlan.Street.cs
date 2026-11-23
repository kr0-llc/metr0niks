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
                var bay = new BayAt { Face = face, N = n, X = m.X, Y = m.Y, Z = m.Z, Dir = m.Dir, Wall = wall, Free = free, Kerb = Kerb(free), Ground = ground, Street = free >= LaneWidth, Neon = neon, Shop = shop, StateFabric = stateFabric };
                bay.NearVault = Near(c.Vaults, face.x, face.z, VaultKeep) || VaultLot(c, m.X, m.Z);
                bay.NearCamera = Near(c.Cameras, face.x, face.z, CameraKeep);
                uint h = H(m.X, m.Y, m.Z, m.Dir, c.Seed);
                bay.Mouth = Mouth(c, bay, h, list);
                Signs(c, bay, h, list);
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
            int wallChunk = ChunkAt(c, b.X, b.Y + 1, b.Z), awnChunk = ChunkAt(c, b.X, b.Y + 3, b.Z);
            int floorChunk = ChunkAt(c, b.X + DX[b.Dir], b.Y - 1, b.Z + DZ[b.Dir]);
            // the lit interior: a warm quad just proud of the wall (the builder draws its darker inner band)
            list.Add(new UcPiece { Shape = UcShape.MouthGlow, Band = UcBand.Mouth, Pos = b.Face + b.N * 0.015f + Vector3.up * 1.4f, Size = new Vector3(3.4f, 2.8f, 0.03f), Dir = b.Dir, Proud = 0.03f, Floor = b.Y, Colour = UcColour.Warm, Lit = true, Chunk = wallChunk, Cx = b.X, Cy = b.Y, Cz = b.Z, Shop = b.Shop });
            // an awning over it, its bottom at 3 m
            float awn = Mathf.Min(1.6f, b.Kerb);
            if (awn >= 0.5f)
                list.Add(new UcPiece { Shape = UcShape.Awning, Band = UcBand.Mouth, Pos = b.Face + b.N * (awn * 0.5f) + Vector3.up * 3.1f, Size = new Vector3(3.8f, 0.2f, awn), Dir = b.Dir, Proud = awn, Floor = b.Y, Colour = ((h >> 9) & 1) == 0 ? UcColour.Canvas : UcColour.Structure, Chunk = awnChunk, Cx = b.X, Cy = b.Y, Cz = b.Z, Shop = b.Shop });
            // the counter and goods at the wall foot (the mech tramples it like a crate)
            float deep = Mathf.Min(2f, b.Kerb, 0.8f + ((h >> 11) & 3) * 0.4f);
            if (deep >= 0.6f)
                list.Add(new UcPiece { Shape = UcShape.Counter, Band = UcBand.Mouth, Pos = b.Face + b.N * (deep * 0.5f) + Vector3.up * 0.55f, Size = new Vector3(3.0f, 1.1f, deep), Dir = b.Dir, Proud = deep, Floor = b.Y, Colour = UcColour.Structure, Chunk = floorChunk, Cx = b.X, Cy = b.Y, Cz = b.Z, Shop = b.Shop });
            return true;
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
    }
}
