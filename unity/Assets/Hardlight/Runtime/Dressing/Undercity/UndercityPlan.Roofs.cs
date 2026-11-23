using System.Collections.Generic;
using UnityEngine;
using RInk = Hardlight.Gen.Ink;

namespace Hardlight.Runtime.Dressing
{
    // The roof half: every Undercity roof (the connected cells whose top sits at one height) gets 2 to 4 one-mesh clusters 2 m back from its
    // edge (a water tank on legs, a roof shack with a lit door, an antenna mast, a dish), a roof frame sign on legs on about one roof in three
    // and a big one on the biggest roof of each block, and laundry or cable lines to a neighbouring roof only above 12 m over what lies below.
    // No colliders: jets pass through and the roof-lurk rule is unchanged. Nothing within 6 m of a sniper perch, a turret, a spawn pocket or the drop.
    public static partial class UndercityPlan
    {
        public const int MinRoof = 24, MaxClusters = 4, MinClusters = 2;
        public const int FrameShare = 30, LineShare = 100;   // round 3 (city-planner item 6): every pair that clears 12 m gets a line
        public const float FrameLegsMax = 12f;

        sealed class RoofAt
        {
            public int Label, Top, Area, X0, Z0, X1, Z1, Block; public bool Big, StateOrInfra; public int Chunk;   // X1, Z1 exclusive
            public readonly List<Rect> Taken = new List<Rect>();
        }

        static void Roofs(Ctx c, List<UcPiece> list)
        {
            var g = c.G; int W = c.MaxX, D = g.D;
            if (W <= 2) return;
            var top = new short[W * D];
            for (int z = 0; z < D; z++)
                for (int x = 0; x < W; x++)
                {
                    int y = g.H - 1; while (y >= 0 && g.Get(x, y, z) == 0) y--;
                    if (c.InKit(x, z)) y = -1;   // Undercity pass C: no roof clutter on a kit building
                    top[z * W + x] = (short)y;
                }
            // blocks: the connected ground-floor footprint (solid at 2 m), so each block's biggest roof can carry the big frame
            var block = new int[W * D]; int blocks = 0; var stack = new Stack<int>();
            for (int i = 0; i < block.Length; i++)
            {
                if (block[i] != 0 || g.Get(i % W, 2, i / W) == 0) continue;
                block[i] = ++blocks; stack.Push(i);
                while (stack.Count > 0)
                {
                    int q = stack.Pop(), qx = q % W, qz = q / W;
                    for (int k = 0; k < 4; k++)
                    {
                        int px = qx + DX[k], pz = qz + DZ[k];
                        if (px < 0 || pz < 0 || px >= W || pz >= D) continue;
                        int n = pz * W + px;
                        if (block[n] == 0 && g.Get(px, 2, pz) != 0) { block[n] = blocks; stack.Push(n); }
                    }
                }
            }
            var lab = new int[W * D]; int next = 0;
            var roofs = new List<RoofAt>();
            for (int i = 0; i < lab.Length; i++)
            {
                int ty = top[i];
                if (lab[i] != 0 || ty < 6) continue;
                lab[i] = ++next; stack.Push(i);
                var r = new RoofAt { Label = next, Top = ty, X0 = W, Z0 = D, X1 = 0, Z1 = 0, Block = block[i] };
                while (stack.Count > 0)
                {
                    int q = stack.Pop(), qx = q % W, qz = q / W;
                    r.Area++;
                    r.X0 = Mathf.Min(r.X0, qx); r.Z0 = Mathf.Min(r.Z0, qz); r.X1 = Mathf.Max(r.X1, qx + 1); r.Z1 = Mathf.Max(r.Z1, qz + 1);
                    for (int k = 0; k < 4; k++)
                    {
                        int px = qx + DX[k], pz = qz + DZ[k];
                        if (px < 0 || pz < 0 || px >= W || pz >= D) continue;
                        int n = pz * W + px;
                        if (lab[n] == 0 && top[n] == ty) { lab[n] = next; stack.Push(n); }
                    }
                }
                if (r.Area < MinRoof || r.X1 - r.X0 > 90 || r.Z1 - r.Z0 > 90) continue;   // a scrap of ledge, or a plaza or deck
                byte tb = g.Get(i % W, ty, i / W);
                if (tb == RInk.Garden || tb == RInk.Deck || tb == RInk.Podium || tb == RInk.Pave || tb == RInk.Street || tb == RInk.Lane || tb == RInk.Pillar || tb == RInk.Rail) continue;
                int mx = (r.X0 + r.X1) / 2, mz = (r.Z0 + r.Z1) / 2;
                r.Chunk = ChunkAt(c, mx, ty, mz);
                r.StateOrInfra = StateOrInfra(tb) || StateOrInfra(g.Get(i % W, ty - 1, i / W));
                roofs.Add(r);
            }
            // the biggest roof of each block carries the big frame
            var best = new Dictionary<int, RoofAt>();
            foreach (var r in roofs) if (r.Block != 0 && !r.StateOrInfra && (!best.TryGetValue(r.Block, out var b0) || r.Area > b0.Area)) best[r.Block] = r;   // round 3: the big frame goes on the block's biggest shop roof
            foreach (var r in best.Values) r.Big = true;
            foreach (var r in roofs)
            {
                uint h = H(r.X0, r.Top, r.Z0, 700, c.Seed);
                // no commerce frame on State or Infra fabric (city-planner round 3 item 1; s4: shop neon on shop lots only); clusters stay, unlit
                if (!r.StateOrInfra && (r.Big || (h % 100u) < FrameShare)) Frame(c, r, lab, W, h, list);
                Clusters(c, r, lab, W, h, list);
            }
            Lines(c, roofs, lab, top, W, list);
        }

        // True when every cell of the footprint (x0..x1, z0..z1 exclusive, metres) grown by the set-back is this roof's, and it keeps clear of
        // perches and of the pieces already on the roof.
        static bool Fits(Ctx c, RoofAt r, int[] lab, int W, Rect f)
        {
            int ax = Mathf.FloorToInt(f.xMin - SetBack), az = Mathf.FloorToInt(f.yMin - SetBack), bx = Mathf.CeilToInt(f.xMax + SetBack), bz = Mathf.CeilToInt(f.yMax + SetBack);
            if (ax < 0 || az < 0 || bx > W || bz > c.G.D) return false;
            for (int z = az; z < bz; z++)
                for (int x = ax; x < bx; x++) if (lab[z * W + x] != r.Label) return false;
            if (Near(c.Perches, f.center.x, f.center.y, PerchKeep + Mathf.Max(f.width, f.height) * 0.5f)) return false;
            foreach (var t in r.Taken) if (t.Overlaps(new Rect(f.x - 1f, f.y - 1f, f.width + 2f, f.height + 2f))) return false;
            return true;
        }

        static void Clusters(Ctx c, RoofAt r, int[] lab, int W, uint h, List<UcPiece> list)
        {
            int want = MinClusters + (int)((h >> 8) % (uint)(MaxClusters - MinClusters + 1));
            var mine = new List<UcPiece>();
            for (int t = 0; t < 24 && mine.Count < want; t++)
            {
                uint k = H(r.X0 + t, r.Top, r.Z0, 710, c.Seed);
                var shape = (UcShape)((int)UcShape.WaterTank + (int)(k % 4u));
                Vector3 size;   // footprint x, z; height y
                switch (shape)
                {
                    case UcShape.WaterTank: size = new Vector3(2.6f, 5f, 2.6f); break;
                    case UcShape.RoofShack:
                        {
                            float a = 6f + ((k >> 4) & 3) * 4f / 3f, b = 4f + ((k >> 6) & 3) * 2f / 3f, ht = 4f + ((k >> 8) & 3) * 2f / 3f;
                            size = ((k >> 10) & 1) == 0 ? new Vector3(a, ht, b) : new Vector3(b, ht, a);
                            break;
                        }
                    case UcShape.Antenna: size = new Vector3(1.6f, 6f + ((k >> 4) & 3), 1.6f); break;
                    default: size = new Vector3(2.2f, 2.6f, 2.2f); break;
                }
                float sx = r.X1 - r.X0 - 2f * SetBack - size.x, sz = r.Z1 - r.Z0 - 2f * SetBack - size.z;
                if (sx < 0f || sz < 0f) continue;
                float x0 = r.X0 + SetBack + Mathf.Floor(((k >> 12) & 1023) / 1023f * sx), z0 = r.Z0 + SetBack + Mathf.Floor(((k >> 22) & 1023) / 1023f * sz);
                var f = new Rect(x0, z0, size.x, size.z);
                if (!Fits(c, r, lab, W, f)) continue;
                r.Taken.Add(f);
                int cx = Mathf.FloorToInt(f.center.x), cz = Mathf.FloorToInt(f.center.y);
                mine.Add(new UcPiece
                {
                    Shape = shape, Band = UcBand.RoofClutter, Pos = new Vector3(f.center.x, r.Top + 1f + size.y * 0.5f, f.center.y), Size = size, Dir = -1, Floor = r.Top + 1f, Base = r.Top + 1f,
                    Colour = UcColour.Structure, Lit = false, Chunk = ChunkAt(c, cx, r.Top, cz), Cx = cx, Cy = r.Top, Cz = cz, Big = r.Big, Group = r.Label
                });
            }
            if (mine.Count >= MinClusters) list.AddRange(mine);   // a roof too small for two keeps none (it stays a plain ledge)
            else foreach (var m in mine) r.Taken.RemoveAt(r.Taken.Count - 1);
        }

        // The street floor y outside the roof's edge in direction dir: the first solid under the roof top past the edge (0 off the grid).
        static int FloorOutside(Ctx c, RoofAt r, int dir)
        {
            int mx = (r.X0 + r.X1) / 2, mz = (r.Z0 + r.Z1) / 2;
            int x = dir == 0 ? r.X1 : dir == 1 ? r.X0 - 1 : mx, z = dir == 2 ? r.Z1 : dir == 3 ? r.Z0 - 1 : mz;
            int y = r.Top; while (y > 0 && c.G.Get(x, y, z) == 0) y--;
            return y + 1;
        }

        // A roof frame sign facing the nearest open edge, set back 2 m, on legs that lift its panel 12 m or more over the street below.
        static void Frame(Ctx c, RoofAt r, int[] lab, int W, uint h, List<UcPiece> list)
        {
            // face the side whose street is lowest (the open view), ties by hash
            int dir = -1, lowest = int.MaxValue;
            for (int k = 0; k < 4; k++)
            {
                int d = (k + (int)(h % 4u)) % 4;
                int fl = FloorOutside(c, r, d);
                if (fl < lowest) { lowest = fl; dir = d; }
            }
            int edge = dir < 2 ? r.Z1 - r.Z0 : r.X1 - r.X0;
            float w = r.Big ? Mathf.Min(14f, 10f + ((h >> 4) & 3) * 1.3f) : 5f + ((h >> 4) & 3) * 1.3f;
            w = Mathf.Min(w, edge - 2f * SetBack);
            if (w < 4f) return;
            float ht = r.Big ? 4.5f + ((h >> 6) & 3) * 0.5f : 2.5f + ((h >> 6) & 3) * 0.5f, depth = 0.5f;
            float baseY = r.Top + 1f;
            float legs = Mathf.Max(1.5f, lowest + RoofLo - baseY);
            if (legs > FrameLegsMax) return;
            var n = HlDressing.Outward(dir);
            float cx = (r.X0 + r.X1) * 0.5f, cz = (r.Z0 + r.Z1) * 0.5f;
            // the panel's back line: SetBack in from the edge it faces
            float ex = dir == 0 ? r.X1 - SetBack - depth * 0.5f : dir == 1 ? r.X0 + SetBack + depth * 0.5f : cx;
            float ez = dir == 2 ? r.Z1 - SetBack - depth * 0.5f : dir == 3 ? r.Z0 + SetBack + depth * 0.5f : cz;
            var foot = dir < 2 ? new Rect(ex - depth * 0.5f, cz - w * 0.5f, depth, w) : new Rect(cx - w * 0.5f, ez - depth * 0.5f, w, depth);   // the panel's plan, its back SetBack in
            if (!Fits(c, r, lab, W, foot)) return;
            r.Taken.Add(foot);
            var shop = ShopOf(h >> 10);
            var colour = ShopColour(shop, h >> 12);
            var p = new UcPiece
            {
                Shape = UcShape.RoofFrame, Band = UcBand.Roof, Pos = new Vector3(ex, baseY + legs + ht * 0.5f, ez), Size = new Vector3(w, ht, depth), Dir = dir, Proud = 0f,
                Floor = lowest, Base = baseY, Colour = colour, Lit = true, Big = r.Big, Flicker = FlickerOf(h >> 14), Chunk = r.Chunk,
                Cx = Mathf.FloorToInt(ex), Cy = r.Top, Cz = Mathf.FloorToInt(ez), Group = r.Label, Shop = shop
            };
            PickWords(c, ref p, colour, h >> 16);
            list.Add(p);
        }

        // Laundry and cable lines between neighbouring roofs, across a 4 to 24 m gap along +x or +z, only where the sagging line stays 12 m
        // or more over everything under it. At most one a roof a direction; about half the pairs.
        static void Lines(Ctx c, List<RoofAt> roofs, int[] lab, short[] top, int W, List<UcPiece> list)
        {
            var g = c.G;
            var byLabel = new Dictionary<int, RoofAt>();
            foreach (var r in roofs) byLabel[r.Label] = r;
            foreach (var r in roofs)
                for (int dir = 0; dir < 4; dir += 2)
                {
                    uint h = H(r.X0, r.Top, r.Z0, 720 + dir, c.Seed);
                    if ((h % 100u) >= LineShare) continue;
                    // the anchor on this roof: the middle of its +x or +z edge, set back half a metre
                    int ax = dir == 0 ? r.X1 - 1 : (r.X0 + r.X1) / 2, az = dir == 0 ? (r.Z0 + r.Z1) / 2 : r.Z1 - 1;
                    if (lab[az * W + ax] != r.Label) continue;
                    int bx = ax, bz = az; RoofAt other = null; int s = 1;
                    for (; s <= 26; s++)
                    {
                        bx = ax + DX[dir] * s; bz = az + DZ[dir] * s;
                        if (bx >= W || bz >= g.D) break;
                        int l = lab[bz * W + bx];
                        if (l == r.Label) continue;
                        if (l != 0 && byLabel.TryGetValue(l, out var o)) { other = o; break; }
                        if (top[bz * W + bx] >= r.Top - 1) break;   // a higher wall in the way
                    }
                    if (other == null || s < 4 || s > 25 || Mathf.Abs(other.Top - r.Top) > 6) continue;
                    var a = new Vector3(ax + 0.5f, r.Top + 2.5f, az + 0.5f);
                    var b = new Vector3(bx + 0.5f, other.Top + 2.5f, bz + 0.5f);
                    float sag = 0.4f + s * 0.04f;
                    // the highest solid under the span, from the first gap cell to the last
                    int under = 0;
                    for (int k = 1; k < s; k++)
                    {
                        int px = ax + DX[dir] * k, pz = az + DZ[dir] * k;
                        if (lab[pz * W + px] == r.Label) continue;
                        under = Mathf.Max(under, top[pz * W + px] + 1);
                    }
                    if (Mathf.Min(a.y, b.y) - sag - under < LineClear) continue;
                    bool laundry = ((h >> 8) & 1) == 0;
                    list.Add(new UcPiece
                    {
                        Shape = laundry ? UcShape.LaundryLine : UcShape.CableLine, Band = UcBand.Line, Pos = a, End = b, Sag = sag, Size = new Vector3(LineGauge, 0f, 0f), Dir = -1,
                        Floor = under, Colour = laundry ? UcColour.Laundry : UcColour.Structure, Chunk = r.Chunk, Chunk2 = other.Chunk, Cx = ax, Cy = r.Top, Cz = az, Group = r.Label
                    });
                }
        }
    }
}
