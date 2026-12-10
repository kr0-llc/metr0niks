using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Gen.Maps;
using Hardlight.Runtime.Feel;
using UnityEngine;

namespace Hardlight.Runtime.Dressing
{
    // The roof routes' decks (kr0 2026-12-09: "the rooftops should be easy to navigate and well-dressed"; reference: the Neon City demo's clean flat
    // roofs with a lit edge). A deck is one `roofstep` landmark of the authored map, which is exactly one kit lot with a Stone plate as its roof. View
    // only: a panelled surface over the plate, a dark edge band, a lit trim on the open rim, and the kit mesh's loose roof bits cut away.
    // The kit's bigger roof props (tanks, stair heads, signs) are SOLID voxels, 1 to 7 m over the deck: those stay drawn, always. A prop that stops
    // the mech and is not seen is worse than clutter, so Loose only clips parts with no solid cell behind them.
    public static class UndercityRoofDecks
    {
        public static bool On = true;                  // the A/B
        public const float Lift = 0.05f, SeamLift = 0.065f, SeamW = 0.1f, PanelSize = 4f;
        public const float TrimW = 0.32f, TrimH = 0.3f, TrimInset = 0.04f, TrimGain = 0.62f;
        public const int Band = 1;                     // the dark edge band, the plate's own Rail rim
        public const float EdgeKeep = 0.6f;            // a kit part that rises over the deck only this close to its edge (a facade sign, a pipe, the cornice) stays
        public const int TrimMin = 3;                  // a shorter lit run reads as a scrap
        public const int PadHalf = 2, PadAir = 8;      // the clean landing square (5 m) and the air over it, as HardlightAuthoredMapTests.CleanPad

        // The trim is the street's route light, the colour of UndercityWayfinding.Cue's family: warm white. Never the Krew's cyan or pink (kr0 2026-11-23).
        public static readonly Color Trim = HlPalette.Hex("fff0d0");
        static readonly Color PanelA = HlPalette.Hex("7c848e"), PanelB = HlPalette.Hex("737b85"), Seam = HlPalette.Hex("4a5059"), Edge = HlPalette.Hex("3a3f47");

        public sealed class Deck
        {
            public int X, Z, W, D, Y, Route, Step, Lot;   // Y: the plate's grid row; a mech stands at world y Y + 1
            public readonly List<RectInt> Crates = new List<RectInt>();   // the map's cover boxes standing on the deck (x, z cells)
            public bool HasPrev, HasNext; public Vector2 Prev, Next;   // the neighbouring steps' centres (x, z)
            public float Top => Y + 1f;
            public Vector2 Mid => new Vector2(X + W * 0.5f, Z + D * 0.5f);
        }

        /// The route decks of a level, in route and step order; empty off an authored map or where a step is not a kit lot's whole roof.
        public static List<Deck> Of(RaidLevel lv)
        {
            var list = new List<Deck>();
            if (!On || lv?.Under == null || string.IsNullOrEmpty(lv.MapName) || !AuthoredMap.Has(lv.MapName)) return list;
            var last = new Dictionary<int, (Vector2 mid, int n, Deck deck)>();
            foreach (var m in AuthoredMap.LoadCached(lv.MapName).Landmarks)
            {
                if (m.Kind != "roofstep") continue;
                var mid = new Vector2(m.X + m.W * 0.5f, m.Z + m.D * 0.5f);
                bool had = last.TryGetValue(m.R, out var p);
                if (had && p.deck != null) { p.deck.HasNext = true; p.deck.Next = mid; }
                int lot = lv.Under.Lots.FindIndex(l => l.Kind == UcLotKind.Kit && l.Y == 0 && l.KX == m.X && l.KZ == m.Z && l.KW == m.W && l.KD == m.D);
                var dk = lot < 0 ? null : new Deck { X = m.X, Z = m.Z, W = m.W, D = m.D, Y = m.Y, Route = m.R, Step = had ? p.n + 1 : 0, Lot = lot, HasPrev = had, Prev = had ? p.mid : default };
                if (dk != null)
                {
                    foreach (var b in lv.Under.Prims)   // x, y, z, w, h, d: grid row 1 + y up
                        if (b[1] >= dk.Y && b[1] < dk.Y + PadAir && b[0] < dk.X + dk.W && b[0] + b[3] > dk.X && b[2] < dk.Z + dk.D && b[2] + b[5] > dk.Z) dk.Crates.Add(new RectInt(b[0], b[2], b[3], b[5]));
                    list.Add(dk);
                }
                last[m.R] = (mid, had ? p.n + 1 : 0, dk);
            }
            return list;
        }

        /// A solid cell stands over the deck at column (x, z), up to PadAir above it.
        public static bool SolidOver(VoxelGrid g, Deck k, int x, int z)
        {
            for (int y = k.Y + 1; y <= k.Y + PadAir; y++) if (g.InBounds(x, y, z) && g.Get(x, y, z) != 0) return true;
            return false;
        }

        /// The clean 5 m landing square nearest the deck's middle (cells, as x, z, size), or false.
        public static bool Pad(VoxelGrid g, Deck k, out RectInt pad)
        {
            pad = default; float best = float.MaxValue;
            for (int cz = k.Z + PadHalf; cz < k.Z + k.D - PadHalf; cz++)
                for (int cx = k.X + PadHalf; cx < k.X + k.W - PadHalf; cx++)
                {
                    float q = (new Vector2(cx + 0.5f, cz + 0.5f) - k.Mid).sqrMagnitude; if (q >= best) continue;
                    bool ok = true;
                    for (int dz = -PadHalf; dz <= PadHalf && ok; dz++) for (int dx = -PadHalf; dx <= PadHalf && ok; dx++)
                        if (g.Get(cx + dx, k.Y, cz + dz) == 0 || SolidOver(g, k, cx + dx, cz + dz)) ok = false;
                    if (ok) { best = q; pad = new RectInt(cx - PadHalf, cz - PadHalf, 2 * PadHalf + 1, 2 * PadHalf + 1); }
                }
            return best < float.MaxValue;
        }

        /// A solid cell of the KIT stands over the deck at (x, z): the map's own cover crates do not count (their voxels are drawn as they are).
        public static bool KitSolidOver(VoxelGrid g, Deck k, int x, int z)
        {
            if (!SolidOver(g, k, x, z)) return false;
            foreach (var c in k.Crates) if (x >= c.xMin && x < c.xMax && z >= c.yMin && z < c.yMax) return false;
            return true;
        }

        /// Which triangles of a placed kit mesh are clipped off at the deck's plane (ClipBelow keeps what is under it, so a wall that runs up past the
        /// deck stays a wall). Per connected part: one that stands over the deck's inside (EdgeKeep in from its edge) with no solid kit voxel in or beside
        /// its columns. A part with a solid voxel stays whole; a sign, pipe or cornice on the facade stays. Pure: tests read it. Null when there are none.
        public static bool[] Loose(VoxelGrid g, Deck k, Vector3[] v, int[] t, Matrix4x4 m)
        {
            int nt = t.Length / 3; float top = k.Top + 0.02f;
            var w = new Vector3[v.Length]; for (int i = 0; i < v.Length; i++) w[i] = m.MultiplyPoint3x4(v[i]);
            var parent = new int[nt]; var over = new bool[nt];
            int Find(int a) { while (parent[a] != a) { parent[a] = parent[parent[a]]; a = parent[a]; } return a; }
            var at = new Dictionary<Vector3Int, int>();   // a vertex welded at 2 cm to the first triangle over the deck that touched it
            for (int i = 0; i < nt; i++)
            {
                parent[i] = i;
                over[i] = Mathf.Max(w[t[3 * i]].y, Mathf.Max(w[t[3 * i + 1]].y, w[t[3 * i + 2]].y)) > top;
                if (!over[i]) continue;
                for (int j = 0; j < 3; j++)
                {
                    var p = w[t[3 * i + j]]; var key = new Vector3Int(Mathf.RoundToInt(p.x * 50f), Mathf.RoundToInt(p.y * 50f), Mathf.RoundToInt(p.z * 50f));
                    if (at.TryGetValue(key, out int o)) parent[Find(i)] = Find(o); else at[key] = i;
                }
            }
            // the box of each part's share OVER the deck (a triangle cut at the plane), never of the wall under it
            var lo = new Dictionary<int, Vector3>(); var hi = new Dictionary<int, Vector3>();
            for (int i = 0; i < nt; i++)
            {
                if (!over[i]) continue; int r = Find(i);
                if (!lo.ContainsKey(r)) { lo[r] = Vector3.positiveInfinity; hi[r] = Vector3.negativeInfinity; }
                for (int j = 0; j < 3; j++)
                {
                    var p = w[t[3 * i + j]]; var q = w[t[3 * i + (j + 1) % 3]];
                    if (p.y > k.Top) { lo[r] = Vector3.Min(lo[r], p); hi[r] = Vector3.Max(hi[r], p); }
                    if (p.y > k.Top != q.y > k.Top) { var x = Vector3.Lerp(p, q, (k.Top - p.y) / (q.y - p.y)); lo[r] = Vector3.Min(lo[r], x); hi[r] = Vector3.Max(hi[r], x); }
                }
            }
            var drop = new HashSet<int>();
            foreach (var kv in lo)
            {
                var a = kv.Value; var b = hi[kv.Key];
                if (b.x < k.X + EdgeKeep || a.x > k.X + k.W - EdgeKeep || b.z < k.Z + EdgeKeep || a.z > k.Z + k.D - EdgeKeep) continue;   // on the facade or the rim
                bool solid = false;   // the voxels are a metre coarse: a solid cell beside the part's box counts as the part's own
                for (int z = Mathf.Max(k.Z, Mathf.FloorToInt(a.z - 0.5f)); z <= Mathf.Min(k.Z + k.D - 1, Mathf.FloorToInt(b.z + 0.5f)) && !solid; z++)
                    for (int x = Mathf.Max(k.X, Mathf.FloorToInt(a.x - 0.5f)); x <= Mathf.Min(k.X + k.W - 1, Mathf.FloorToInt(b.x + 0.5f)) && !solid; x++) solid = KitSolidOver(g, k, x, z);
                if (!solid) drop.Add(kv.Key);
            }
            if (drop.Count == 0) return null;
            var cut = new bool[nt];
            for (int i = 0; i < nt; i++) cut[i] = over[i] && drop.Contains(Find(i));
            return cut;
        }

        /// The part of triangle (a, b, c) at or under height y, as a fan of corners given by their weights on a, b and c; empty when all of it is over.
        public static void ClipBelow(Vector3 a, Vector3 b, Vector3 c, float y, List<Vector3> into)
        {
            into.Clear();
            var p = new[] { a, b, c }; var one = new[] { Vector3.right, Vector3.up, Vector3.forward };
            for (int i = 0; i < 3; i++)
            {
                int j = (i + 1) % 3; bool pi = p[i].y <= y, pj = p[j].y <= y;
                if (pi) into.Add(one[i]);
                if (pi != pj) into.Add(Vector3.Lerp(one[i], one[j], (y - p[i].y) / (p[j].y - p[i].y)));
            }
            if (into.Count < 3) into.Clear();
        }

        /// The open rim cells of side dir (0 +x, 1 -x, 2 +z, 3 -z) that carry the lit trim: nothing solid on the cell, no wall of a neighbour beside it.
        public static bool TrimAt(VoxelGrid g, Deck k, int dir, int x, int z)
        {
            if (g.Get(x, k.Y, z) == 0 || g.Get(x, k.Y + 1, z) != 0) return false;
            int ox = x + (dir == 0 ? 1 : dir == 1 ? -1 : 0), oz = z + (dir == 2 ? 1 : dir == 3 ? -1 : 0);
            return !g.InBounds(ox, k.Y + 1, oz) || g.Get(ox, k.Y + 1, oz) == 0;
        }

        /// Tests: the corners Draw would emit for the surface and the trim.
        public static void Corners(Deck k, VoxelGrid g, System.Func<int, int, bool> alive, List<Vector3> surface, List<Vector3> trim)
        {
            var lit = new HlDressing.MeshB(); var neon = new HlDressing.MeshB();
            Draw(k, g, alive, lit, neon); surface.AddRange(lit.V); trim.AddRange(neon.V);
        }

        /// The deck's surface and trim into a region's builders. alive: the plate cell at (x, z) still stands.
        internal static void Draw(Deck k, VoxelGrid g, System.Func<int, int, bool> alive, HlDressing.MeshB lit, HlDressing.MeshB neon)
        {
            float y = k.Top + Lift;
            void Flat(float x0, float z0, float x1, float z1, float h, Color c) => lit.Flat(new Vector3((x0 + x1) * 0.5f, h, (z0 + z1) * 0.5f), 0f, x1 - x0, z1 - z0, c);
            // a patch is one quad while every cell of it stands, else a quad a cell
            bool Patch(int x0, int z0, int x1, int z1, Color c)
            {
                bool all = true;
                for (int z = z0; z < z1 && all; z++) for (int x = x0; x < x1 && all; x++) all = alive(x, z);
                if (all) { Flat(x0, z0, x1, z1, y, c); return true; }
                for (int z = z0; z < z1; z++) for (int x = x0; x < x1; x++) if (alive(x, z)) Flat(x, z, x + 1, z + 1, y, c);
                return false;
            }
            int ix0 = k.X + Band, iz0 = k.Z + Band, ix1 = k.X + k.W - Band, iz1 = k.Z + k.D - Band;
            Patch(k.X, k.Z, k.X + k.W, iz0, Edge); Patch(k.X, iz1, k.X + k.W, k.Z + k.D, Edge);
            Patch(k.X, iz0, ix0, iz1, Edge); Patch(ix1, iz0, k.X + k.W, iz1, Edge);
            int nx = Mathf.Max(1, Mathf.RoundToInt((ix1 - ix0) / PanelSize)), nz = Mathf.Max(1, Mathf.RoundToInt((iz1 - iz0) / PanelSize));
            int Bx(int i) => ix0 + Mathf.RoundToInt(i * (ix1 - ix0) / (float)nx);
            int Bz(int i) => iz0 + Mathf.RoundToInt(i * (iz1 - iz0) / (float)nz);
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    int x0 = Bx(i), x1 = Bx(i + 1), z0 = Bz(j), z1 = Bz(j + 1);
                    if (!Patch(x0, z0, x1, z1, ((i + j) & 1) == 0 ? PanelA : PanelB)) continue;   // a broken panel loses its seams
                    if (i > 0) Flat(x0 - SeamW * 0.5f, z0, x0 + SeamW * 0.5f, z1, k.Top + SeamLift, Seam);
                    if (j > 0) Flat(x0, z0 - SeamW * 0.5f, x1, z0 + SeamW * 0.5f, k.Top + SeamLift, Seam);
                }
            // the lit trim: a low kerb light along every open run of the rim
            for (int dir = 0; dir < 4; dir++)
            {
                bool alongZ = dir < 2; int len = alongZ ? k.D : k.W, from = -1;
                float line = dir == 0 ? k.X + k.W - TrimInset - TrimW * 0.5f : dir == 1 ? k.X + TrimInset + TrimW * 0.5f : dir == 2 ? k.Z + k.D - TrimInset - TrimW * 0.5f : k.Z + TrimInset + TrimW * 0.5f;
                for (int s = 0; s <= len; s++)
                {
                    int x = dir == 0 ? k.X + k.W - 1 : dir == 1 ? k.X : k.X + s, z = dir == 2 ? k.Z + k.D - 1 : dir == 3 ? k.Z : k.Z + s;
                    bool lits = s < len && alive(x, z) && TrimAt(g, k, dir, x, z);
                    if (lits) { if (from < 0) from = s; continue; }
                    if (from < 0) continue;
                    if (s - from < TrimMin) { from = -1; continue; }
                    float a = (alongZ ? k.Z : k.X) + from + TrimInset, b = (alongZ ? k.Z : k.X) + s - TrimInset; from = -1;
                    var c = alongZ ? new Vector3(line, k.Top + TrimH * 0.5f, (a + b) * 0.5f) : new Vector3((a + b) * 0.5f, k.Top + TrimH * 0.5f, line);
                    SignGlyphs.SolidBox(neon, c, Quaternion.identity, alongZ ? new Vector3(TrimW, TrimH, b - a) : new Vector3(b - a, TrimH, TrimW), Trim * TrimGain, 2f, SignGlyphs.Solid);
                }
            }
        }
    }

    public sealed partial class HlDressing
    {
        readonly List<UndercityRoofDecks.Deck> roofDecks = new List<UndercityRoofDecks.Deck>();
        readonly List<HashSet<int>> roofDeckChunks = new List<HashSet<int>>();   // per deck, the chunks its plate belongs to
        /// Tests: the route decks this build dresses.
        public int RoofDeckCount => roofDecks.Count;

        static int RoofDeckRegion(UndercityRoofDecks.Deck k) => RegionOf(new Vector3(k.Mid.x, k.Top, k.Mid.y));

        void PlaceRoofDecks(Sim.District d)
        {
            roofDecks.Clear(); roofDeckChunks.Clear();
            roofDecks.AddRange(UndercityRoofDecks.Of(d.Level));
            foreach (var k in roofDecks)
            {
                var set = new HashSet<int>();
                for (int z = k.Z; z < k.Z + k.D; z++) for (int x = k.X; x < k.X + k.W; x++) set.Add(d.ChunkOf[d.Grid.Index(x, k.Y, z)]);
                // what darkens the rim (a neighbour's wall, a prop on it): when that falls the trim there lights
                for (int z = k.Z - 1; z <= k.Z + k.D; z++)
                    for (int x = k.X - 1; x <= k.X + k.W; x++)
                        if ((x <= k.X || z <= k.Z || x >= k.X + k.W - 1 || z >= k.Z + k.D - 1) && d.Grid.InBounds(x, k.Y + 1, z)) set.Add(d.ChunkOf[d.Grid.Index(x, k.Y + 1, z)]);
                set.Remove(0);
                roofDeckChunks.Add(set);
            }
        }

        void DrawRoofDecks(int region)
        {
            var g = district.Grid;
            foreach (var k in roofDecks)
                if (RoofDeckRegion(k) == region)
                    UndercityRoofDecks.Draw(k, g, (x, z) => { int i = g.Index(x, k.Y, z); return g.Cells[i] != 0 && !gone.Contains(district.ChunkOf[i]); }, lit, neon);
        }

        void RoofDeckTake(int chunk)
        {
            for (int i = 0; i < roofDecks.Count; i++) if (roofDeckChunks[i].Contains(chunk)) dirtyRegions.Add(RoofDeckRegion(roofDecks[i]));
        }
    }
}
