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
        public const int MinRoof = 24, MaxClusters = 2, MinClusters = 1;   // K2: was 2 to 4 a roof
        public const int FrameShare = 30, LineShare = 100;   // round 3 (city-planner item 6): every pair that clears 12 m gets a line
        public const float FrameLegsMax = 12f, RoofAnchor = 1.25f;   // RoofAnchor: a roof line's end, metres over the top voxel's floor

        sealed class RoofAt
        {
            public int Label, Top, Area, X0, Z0, X1, Z1, Block; public bool Big, StateOrInfra, Kit; public int Chunk;   // Kit (S7): a slum kit building's roof: clutter and lines, no frame sign   // X1, Z1 exclusive
            public readonly List<Rect> Taken = new List<Rect>();
        }

        static void Roofs(Ctx c, List<UcPiece> list)
        {
            var g = c.G; int W = c.MaxX, D = g.D;
            if (W <= 2) return;
            var top = new short[W * D];
            var noRoof = NoRoofKit(c, W, D);
            var slumKit = c.Lv.Under != null ? SlumMask(c, W, D) : new bool[W * D];   // the exact footprints, so a neighbour's corner is not a kit roof
            for (int z = 0; z < D; z++)
                for (int x = 0; x < W; x++)
                {
                    int y = g.H - 1; while (y >= 0 && g.Get(x, y, z) == 0) y--;
                    if (noRoof[z * W + x]) y = -1;   // Undercity pass C: no roof clutter on a megablock, podium or hospital kit building (S7: the slum kit lots, bands 1 and 2, carry roof life)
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
                        if (lab[n] == 0 && top[n] == ty && slumKit[n] == slumKit[i]) { lab[n] = next; stack.Push(n); }   // S7: a kit roof and a plain roof at one height stay two roofs
                    }
                }
                if (r.Area < MinRoof || r.X1 - r.X0 > 90 || r.Z1 - r.Z0 > 90) continue;   // a scrap of ledge, or a plaza or deck
                byte tb = g.Get(i % W, ty, i / W);
                if (tb == RInk.Garden || tb == RInk.Deck || tb == RInk.Podium || tb == RInk.Pave || tb == RInk.Street || tb == RInk.Lane || tb == RInk.Pillar || tb == RInk.Rail) continue;
                int mx = (r.X0 + r.X1) / 2, mz = (r.Z0 + r.Z1) / 2;
                r.Chunk = ChunkAt(c, mx, ty, mz);
                r.StateOrInfra = StateOrInfra(tb) || StateOrInfra(g.Get(i % W, ty - 1, i / W));
                r.Kit = slumKit[i];
                roofs.Add(r);
            }
            // the biggest roof of each block carries the big frame
            var best = new Dictionary<int, RoofAt>();
            foreach (var r in roofs) if (r.Block != 0 && !r.StateOrInfra && !r.Kit && (!best.TryGetValue(r.Block, out var b0) || r.Area > b0.Area)) best[r.Block] = r;   // round 3: the big frame goes on the block's biggest shop roof
            foreach (var r in best.Values) r.Big = true;
            foreach (var r in roofs)
            {
                uint h = H(r.X0, r.Top, r.Z0, 700, c.Seed);
                // no commerce frame on State or Infra fabric (city-planner round 3 item 1; s4: shop neon on shop lots only); clusters stay, unlit
                if (!r.StateOrInfra && !r.Kit && (r.Big || (h % 100u) < FrameShare)) Frame(c, r, lab, W, h, list);
            }
            // The roof band stays on every layout (S9, 2026-11-24: 96 of the look test's 300 seeds had no roof sign once the roofs narrowed): with no frame
            // placed, the biggest eligible roof takes a smaller one, still 2 m back, 2.5 m wide at least, on legs up to 30 m, plain roofs first.
            // It runs before the clusters, so the footprint is free.
            for (int pass = 0; pass < 2 && !list.Exists(q => q.Band == UcBand.Roof); pass++)
            {
                var order = new List<RoofAt>(roofs); order.Sort((a, b) => b.Area != a.Area ? b.Area.CompareTo(a.Area) : a.Label.CompareTo(b.Label));
                foreach (var r in order)
                {
                    if (r.StateOrInfra || (pass == 0 && r.Kit)) continue;
                    Frame(c, r, lab, W, H(r.X0, r.Top, r.Z0, 700, c.Seed), list, SetBack, 2.5f, 30f);
                    if (list.Exists(q => q.Band == UcBand.Roof)) break;
                }
            }
            foreach (var r in roofs)
            {
                uint h = H(r.X0, r.Top, r.Z0, 700, c.Seed);
                if (!r.Kit && !KerbRoof(c, r)) Clusters(c, r, lab, W, h, list);   // S7: a slum kit roof is dressed by KitRoofs
            }
            KitRoofs(c, list);
            Lines(c, roofs, lab, top, W, list);
        }

        /// A plain roof on the avenue's kerb strip: its drawn roof stands 3 to 6 m over its voxels, so nothing is seated on it or strung from it (S1's float lint).
        static bool KerbRoof(Ctx c, RoofAt r) => !r.Kit && c.Lv.Under != null && r.X1 > c.Lv.Under.Kerb - 22;

        public const int KitGroup = 1 << 20;     // Group of a slum kit roof's pieces: KitGroup + the lot's index
        public const float KitSetBack = 0.5f;    // a kit roof's flat is only 3 to 5 m across: its pieces keep half a metre back, not two

        /// S7: roof life on every slum kit lot (bands 1 and 2). Kit voxel roofs are spiky, so the roof is the highest level that holds a flat
        /// 3 x 3 m; one or two small pieces (an AC bank, a mast, a tank, a shack, a dish) hug a corner of that flat, half a metre back, standing
        /// on its voxels. A lot a mech may land on (a perch, a roof edge or a pocket within 6 m of it) keeps only one piece.
        static void KitRoofs(Ctx c, List<UcPiece> list)
        {
            var u = c.Lv.Under; if (u == null) return;
            var g = c.G;
            var decks = UndercityRoofDecks.Of(c.Lv);
            var relays = decks.Count > 0 ? Hardlight.Gen.Maps.AuthoredMap.LoadCached(c.Lv.MapName).Relays : null;
            for (int li = 0; li < u.Lots.Count; li++)
            {
                var l = u.Lots[li];
                var deck = decks.Find(q => q.Lot == li);
                if (deck != null) { RouteRoof(c, deck, relays, list); continue; }   // a roof route's landing: its own rule
                if (l.Kind != Hardlight.Gen.UcLotKind.Kit || (l.Band != 1 && l.Band != 2) || l.KW < 3 || l.KD < 3) continue;
                int w = l.KW, d = l.KD, ox = l.KX, oz = l.KZ;
                if (ox < 1 || oz < 1 || ox + w >= c.MaxX || oz + d >= g.D - 1) continue;
                var top = new int[w * d]; int maxTop = 0;
                // S6's stacked uppers (UcLot.Y above 0) stand on this lot's roof: their columns belong to them, the rest of this roof is ours
                int limit = int.MaxValue; var ups = new List<Hardlight.Gen.UcLot>();
                if (l.Y == 0 && !NoR5)
                    foreach (var q in u.Lots)
                        if (q != l && q.Kind == Hardlight.Gen.UcLotKind.Kit && q.Y > 0 && q.KX < l.KX + l.KW && q.KX + q.KW > l.KX && q.KZ < l.KZ + l.KD && q.KZ + q.KD > l.KZ) { ups.Add(q); limit = Mathf.Min(limit, q.Y); }
                for (int z = 0; z < d; z++)
                    for (int x = 0; x < w; x++)
                    {
                        bool covered = false;
                        foreach (var q in ups) if (g.Get(ox + x, q.Y, oz + z) != 0) covered = true;
                        int y = limit == int.MaxValue ? g.H - 1 : limit - 1; while (y >= 0 && g.Get(ox + x, y, oz + z) == 0) y--;
                        if (covered) y = -1;
                        top[z * w + x] = y; maxTop = Mathf.Max(maxTop, y);
                    }
                int T = -1;
                for (int t = maxTop; t >= 6 && T < 0; t--)
                    for (int z0 = 0; z0 + 3 <= d && T < 0; z0++)
                        for (int x0 = 0; x0 + 3 <= w && T < 0; x0++)
                        {
                            bool ok = true;
                            for (int z = z0; z < z0 + 3 && ok; z++) for (int x = x0; x < x0 + 3 && ok; x++) if (top[z * w + x] != t) ok = false;
                            if (ok) T = t;
                        }
                if (T < 6) continue;
                int bx0 = w, bx1 = -1, bz0 = d, bz1 = -1, area = 0;
                for (int z = 0; z < d; z++) for (int x = 0; x < w; x++) if (top[z * w + x] == T) { area++; bx0 = Mathf.Min(bx0, x); bx1 = Mathf.Max(bx1, x); bz0 = Mathf.Min(bz0, z); bz1 = Mathf.Max(bz1, z); }
                // the kit mesh's roof sits 0 to 1.1 m under the voxel top (the bake rounds up; Izakaya and Ramen by a metre), so the pieces stand sunk by that
                var ks = Hardlight.Runtime.Dressing.UndercityKitView.ShapeOf(l);
                float sink = ks != null && ks.Key != null && (ks.Key.Contains("Izakaya") || ks.Key.Contains("Ramen")) ? 1.1f : 0.6f;
                bool route = Near(c.Perches, ox + w * 0.5f, oz + d * 0.5f, Mathf.Max(w, d) * 0.5f + PerchKeep);
                uint h = H(ox, T, oz, 740, c.Seed);
                int want = route ? 1 : NoR5 ? (area >= 16 ? 2 + (int)(h % 2u) : 1) : area >= 36 ? 1 + (int)(h % 2u) : area >= 16 ? (int)(h % 3u == 0u ? 0u : 1u) : (int)(h % 4u == 0u ? 1u : 0u);   // K2: 1 to 2 on a big roof, one on two mid roofs in three, one on a small roof in four (was 3 to 4, 2 to 3 and 1)
                var taken = new List<Rect>(); bool placedAntenna = false;
                for (int t = 0; t < 20 && taken.Count < want; t++)
                {
                    uint k = H(ox + t, T, oz, 741, c.Seed);
                    uint roll = k % 100u;
                    UcShape shape; Vector3 size;
                    if (!NoR5 && roll >= 28 && roll < 40 && placedAntenna) continue;   // K2: at most one antenna a roof
                    bool flat = false; UcColour flatCol = UcColour.Structure;
                    if (!NoR5 && roll >= 80) { shape = UcShape.RoofShack; size = new Vector3(2.6f, sink + 0.45f, 1.8f); flat = true; flatCol = roll < 90 ? UcColour.Warm : UcColour.Canvas; if (flatCol == UcColour.Canvas) size = new Vector3(3.4f, sink + 0.6f, 2.4f); }
                    else if (roll < 28) { shape = UcShape.Dish; size = new Vector3(2.6f + ((k >> 4) & 3) * 0.3f, 1.5f, 1.7f); }
                    else if (roll < 40 || (NoR5 && roll < 50)) { shape = UcShape.Antenna; size = new Vector3(1.5f, 6f + ((k >> 4) & 3), 1.5f); }
                    else if (roll < 50) continue;   // K2: a gap roll (was an antenna: 22 to 12 percent of the pieces)
                    else if (roll < 66) { shape = UcShape.WaterTank; size = new Vector3(2.4f, 4.4f, 2.4f); }
                    else if (roll < 80) { shape = UcShape.RoofShack; size = ((k >> 6) & 1) == 0 ? new Vector3(3.6f, 2.8f, 2.8f) : new Vector3(2.8f, 2.8f, 3.6f); }
                    else { shape = UcShape.Dish; size = new Vector3(2.2f, 2.6f, 2.2f); }
                    float fx0 = ox + bx0 + KitSetBack, fx1 = ox + bx1 + 1f - KitSetBack - size.x, fz0 = oz + bz0 + KitSetBack, fz1 = oz + bz1 + 1f - KitSetBack - size.z;
                    if (fx1 < fx0 || fz1 < fz0) continue;
                    bool east = (k & 0x1000) != 0, north = (k & 0x2000) != 0, slideX = (k & 0x4000) != 0;
                    float slide = ((k >> 15) & 1023) / 1023f * 0.5f;
                    float x0 = east ? fx1 - (slideX ? slide * (fx1 - fx0) : 0f) : fx0 + (slideX ? slide * (fx1 - fx0) : 0f);
                    float z0 = north ? fz1 - (!slideX ? slide * (fz1 - fz0) : 0f) : fz0 + (!slideX ? slide * (fz1 - fz0) : 0f);
                    var f = new Rect(Mathf.Round(x0 * 2f) / 2f, Mathf.Round(z0 * 2f) / 2f, size.x, size.z);
                    // every cell the piece and its half-metre margin touch is this roof's level, with nothing above it
                    int ax = Mathf.FloorToInt(f.xMin - KitSetBack + 1e-3f), az = Mathf.FloorToInt(f.yMin - KitSetBack + 1e-3f), bx = Mathf.CeilToInt(f.xMax + KitSetBack - 1e-3f), bz = Mathf.CeilToInt(f.yMax + KitSetBack - 1e-3f);
                    bool fits = true;
                    for (int z = az; z < bz && fits; z++)
                        for (int x = ax; x < bx && fits; x++)
                            if (x - ox < 0 || z - oz < 0 || x - ox >= w || z - oz >= d || top[(z - oz) * w + (x - ox)] != T || g.Get(x, T + 1, z) != 0) fits = false;
                    if (!fits) continue;
                    foreach (var q in taken) if (q.Overlaps(new Rect(f.x - 1f, f.y - 1f, f.width + 2f, f.height + 2f))) fits = false;
                    if (!fits || !Seated(g, f, T)) continue;   // K2: nothing over a footprint without roof under it
                    taken.Add(f); if (shape == UcShape.Antenna) placedAntenna = true;
                    int cx = Mathf.FloorToInt(f.center.x), cz = Mathf.FloorToInt(f.center.y);
                    list.Add(new UcPiece
                    {
                        Shape = shape, Band = UcBand.RoofClutter, Pos = new Vector3(f.center.x, T + 1f - sink + size.y * 0.5f, f.center.y), Size = size, Dir = flat ? -2 : -1, Floor = T + 1f, Base = T + 1f - sink,
                        Colour = flat ? flatCol : UcColour.Structure, Lit = false, Chunk = ChunkAt(c, cx, T, cz), Cx = cx, Cy = T, Cz = cz, Group = KitGroup + li
                    });
                }
            }
        }

        public const float RouteInset = 1f;      // a route roof's pieces stand just inside its dark edge band, clear of the lit trim
        public const int RouteRoomy = 14;         // a route roof this wide both ways takes two pieces, a smaller one a single AC bank

        /// A roof route's landing (kr0 2026-12-09: "easy to navigate and well-dressed"): one or two pieces (an AC bank, then a water tank or a mast) in the
        /// corners farthest from the steps before and after it, on the deck itself, never on the clean landing pad, by a relay or over a solid prop.
        static void RouteRoof(Ctx c, UndercityRoofDecks.Deck k, List<Hardlight.Gen.Maps.MapRelay> relays, List<UcPiece> list)
        {
            var g = c.G;
            bool hasPad = UndercityRoofDecks.Pad(g, k, out var pad);
            var keep = new Rect(pad.x - 0.25f, pad.y - 0.25f, pad.width + 0.5f, pad.height + 0.5f);
            uint h = H(k.X, k.Y, k.Z, 745, c.Seed);
            int want = k.W >= RouteRoomy && k.D >= RouteRoomy ? MaxClusters : 1;
            var corners = new List<int> { 0, 1, 2, 3 };
            float Away(int q)
            {
                var p = new Vector2((q & 1) == 0 ? k.X : k.X + k.W, (q & 2) == 0 ? k.Z : k.Z + k.D); float a = float.MaxValue;
                if (k.HasPrev) a = Mathf.Min(a, (p - k.Prev).magnitude); if (k.HasNext) a = Mathf.Min(a, (p - k.Next).magnitude);
                return a;
            }
            corners.Sort((a, b) => { int s = Away(b).CompareTo(Away(a)); return s != 0 ? s : a.CompareTo(b); });
            int put = 0;
            foreach (int q in corners)
            {
                if (put >= want) break;
                UcShape shape; Vector3 size;
                if (put == 0) { shape = UcShape.Dish; size = new Vector3(3.2f, 1.5f, 1.7f); }
                else if ((h & 1u) == 0u) { shape = UcShape.WaterTank; size = new Vector3(2.4f, 4.4f, 2.4f); }
                else { shape = UcShape.Antenna; size = new Vector3(1.5f, 7f, 1.5f); }
                float x = (q & 1) == 0 ? k.X + RouteInset : k.X + k.W - RouteInset - size.x, z = (q & 2) == 0 ? k.Z + RouteInset : k.Z + k.D - RouteInset - size.z;
                var f = new Rect(x, z, size.x, size.z);
                if ((hasPad && f.Overlaps(keep)) || Near(c.Perches, f.center.x, f.center.y, 3f)) continue;
                bool fits = Seated(g, f, k.Y, true);
                foreach (var r in relays) if ((new Vector2(r.X + 0.5f, r.Z + 0.5f) - f.center).magnitude < 5f) fits = false;
                for (int cz = Mathf.FloorToInt(f.yMin - KitSetBack); cz < Mathf.CeilToInt(f.yMax + KitSetBack) && fits; cz++)
                    for (int cx = Mathf.FloorToInt(f.xMin - KitSetBack); cx < Mathf.CeilToInt(f.xMax + KitSetBack) && fits; cx++)
                        if (g.Get(cx, k.Y, cz) == 0 || UndercityRoofDecks.SolidOver(g, k, cx, cz)) fits = false;
                if (!fits) continue;
                int px = Mathf.FloorToInt(f.center.x), pz = Mathf.FloorToInt(f.center.y);
                list.Add(new UcPiece
                {
                    Shape = shape, Band = UcBand.RoofClutter, Pos = new Vector3(f.center.x, k.Top + size.y * 0.5f, f.center.y), Size = size, Dir = -1, Floor = k.Top, Base = k.Top,
                    Colour = UcColour.Structure, Lit = false, Chunk = ChunkAt(c, px, k.Y, pz), Cx = px, Cy = k.Y, Cz = pz, Group = KitGroup + k.Lot
                });
                put++;
            }
        }

        // True when every cell of the footprint (x0..x1, z0..z1 exclusive, metres) grown by the set-back is this roof's, and it keeps clear of
        // perches and of the pieces already on the roof.
        static bool Fits(Ctx c, RoofAt r, int[] lab, int W, Rect f, float setBack = SetBack)
        {
            int ax = Mathf.FloorToInt(f.xMin - setBack), az = Mathf.FloorToInt(f.yMin - setBack), bx = Mathf.CeilToInt(f.xMax + setBack), bz = Mathf.CeilToInt(f.yMax + setBack);
            if (ax < 0 || az < 0 || bx > W || bz > c.G.D) return false;
            for (int z = az; z < bz; z++)
                for (int x = ax; x < bx; x++) if (lab[z * W + x] != r.Label) return false;
            if (Near(c.Perches, f.center.x, f.center.y, PerchKeep + Mathf.Max(f.width, f.height) * 0.5f)) return false;
            foreach (var t in r.Taken) if (t.Overlaps(new Rect(f.x - 1f, f.y - 1f, f.width + 2f, f.height + 2f))) return false;
            return true;
        }

        /// Columns of the kit buildings that stay bare on top: every pass C kit lot outside the slum bands (1 low slum, 2 tall slum), with the
        /// 1 m ring pass A skips round a kit building. The slum kit lots (S7) dress their roofs like any roof.
        static bool[] NoRoofKit(Ctx c, int W, int D)
        {
            var r = new bool[W * D];
            var u = c.Lv.Under; if (u == null) return r;
            foreach (var l in u.Lots)
            {
                if (l.Kind != Hardlight.Gen.UcLotKind.Kit || l.Band == 1 || l.Band == 2) continue;
                for (int z = Mathf.Max(0, l.KZ - 1); z < Mathf.Min(D, l.KZ + l.KD + 1); z++)
                    for (int x = Mathf.Max(0, l.KX - 1); x < Mathf.Min(W, l.KX + l.KW + 1); x++) r[z * W + x] = true;
            }
            return r;
        }

        /// K2: a roof piece's footprint stands on roof: the middle and the four corners each have a solid voxel at the roof's top and one under it.
        /// plate: a roof route's deck, one voxel thick over the kit's own lower roof (a mech stands on it, so a piece does): only the top voxel counts.
        public static bool Seated(Hardlight.Gen.VoxelGrid g, Rect f, int top, bool plate = false)
        {
            const float e = 0.02f;
            foreach (var q in new[] { f.center, new Vector2(f.xMin + e, f.yMin + e), new Vector2(f.xMax - e, f.yMin + e), new Vector2(f.xMin + e, f.yMax - e), new Vector2(f.xMax - e, f.yMax - e) })
            {
                int x = Mathf.FloorToInt(q.x), z = Mathf.FloorToInt(q.y);
                if (g.Get(x, top, z) == 0 || (!plate && g.Get(x, top - 1, z) == 0)) return false;
            }
            return true;
        }

        static void Clusters(Ctx c, RoofAt r, int[] lab, int W, uint h, List<UcPiece> list)
        {
            int want = r.Big ? MaxClusters : ((h >> 8) % 4u == 0u ? 0 : MinClusters);   // K2: one piece on a roof (a quarter of the roofs stay bare), two on a block's biggest roof (was 2 to 4 everywhere)
            if (want == 0) return;
            var mine = new List<UcPiece>();
            for (int t = 0; t < 24 && mine.Count < want; t++)
            {
                uint k = H(r.X0 + t, r.Top, r.Z0, 710, c.Seed);
                var shape = (UcShape)((int)UcShape.WaterTank + (int)(k % 4u));
                if (shape == UcShape.Antenna && (mine.Exists(q => q.Shape == UcShape.Antenna) || ((k >> 14) & 1) == 0)) continue;   // K2: at most one antenna a roof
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
                    default: size = ((k >> 3) & 1) == 0 ? new Vector3(2.6f + ((k >> 4) & 3) * 0.4f, 1.5f, 1.7f) : new Vector3(2.2f, 2.6f, 2.2f); break;   // S7: half the dishes are AC banks (a Dish under 2 m high)
                }
                float sx = r.X1 - r.X0 - 2f * SetBack - size.x, sz = r.Z1 - r.Z0 - 2f * SetBack - size.z;
                if (sx < 0f || sz < 0f) continue;
                float x0 = r.X0 + SetBack + Mathf.Floor(((k >> 12) & 1023) / 1023f * sx), z0 = r.Z0 + SetBack + Mathf.Floor(((k >> 22) & 1023) / 1023f * sz);
                var f = new Rect(x0, z0, size.x, size.z);
                if (!Fits(c, r, lab, W, f) || !Seated(c.G, f, r.Top)) continue;   // K2: no piece over a footprint without roof under it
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

        public const float FrameLegsMin = 8f;

        // A roof frame sign facing the nearest open edge, set back 2 m, on legs that lift its panel 12 m or more over the street below.
        static void Frame(Ctx c, RoofAt r, int[] lab, int W, uint h, List<UcPiece> list, float setBack = SetBack, float minW = 4f, float maxLegs = FrameLegsMax)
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
            w = Mathf.Min(w, edge - 2f * setBack);
            if (w < minW) return;
            float ht = r.Big ? 4.5f + ((h >> 6) & 3) * 0.5f : 2.5f + ((h >> 6) & 3) * 0.5f, depth = 0.5f;
            float baseY = r.Top + 1f;
            float legs = Mathf.Max(FrameLegsMin, lowest + RoofLo - baseY);   // C2: the panel's bottom at least 8 m over the roof it stands on (a mech on that roof walks under it)
            if (legs > maxLegs) return;
            var n = HlDressing.Outward(dir);
            float cx = (r.X0 + r.X1) * 0.5f, cz = (r.Z0 + r.Z1) * 0.5f;
            // the panel's back line: SetBack in from the edge it faces
            float ex = dir == 0 ? r.X1 - setBack - depth * 0.5f : dir == 1 ? r.X0 + setBack + depth * 0.5f : cx;
            float ez = dir == 2 ? r.Z1 - setBack - depth * 0.5f : dir == 3 ? r.Z0 + setBack + depth * 0.5f : cz;
            var foot = dir < 2 ? new Rect(ex - depth * 0.5f, cz - w * 0.5f, depth, w) : new Rect(cx - w * 0.5f, ez - depth * 0.5f, w, depth);   // the panel's plan, its back SetBack in
            if (!Fits(c, r, lab, W, foot, setBack)) return;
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
                    if (other != null && ((KerbRoof(c, r)) || KerbRoof(c, other))) continue;   // a kerb-strip roof ends no wire
                    if (other == null || s < 4 || s > 25 || Mathf.Abs(other.Top - r.Top) > 6) continue;
                    var a = new Vector3(ax + 0.5f, r.Top + RoofAnchor, az + 0.5f);   // S7: the wire starts on the roof's own top (a voxel under it), not in the air
                    var b = new Vector3(bx + 0.5f, other.Top + RoofAnchor, bz + 0.5f);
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
                    if (laundry)
                    {
                        // A1: a roof laundry line only between two slum kit roofs, one in 40 m (1 to 2 a view); otherwise it is dropped (a wire with cloth on it)
                        float lx = (a.x + b.x) * 0.5f, lz = (a.z + b.z) * 0.5f;
                        if (!ClothOn || !r.Kit || !other.Kit || !LaundryFree(lx, lz)) continue;
                        laundrySpots.Add(new Vector2(lx, lz));
                    }
                    list.Add(new UcPiece
                    {
                        Shape = laundry ? UcShape.LaundryLine : UcShape.CableLine, Band = UcBand.Line, Pos = a, End = b, Sag = sag, Size = new Vector3(LineGauge, 0f, 0f), Dir = -1,
                        Floor = under, Colour = laundry ? UcColour.Laundry : UcColour.Structure, Chunk = r.Chunk, Chunk2 = other.Chunk, Cx = ax, Cy = r.Top, Cz = az, Group = r.Label
                    });
                }
        }
    }
}
