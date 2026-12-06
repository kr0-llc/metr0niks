using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Dressing
{
    public enum StreetPropKind : byte { Bollard, StencilPlate, Vending, Kiosk, NewsBox, Barrel, Mast, Wreck }
    /// Where a prop's mesh comes from: procedural ink boxes now; a Tripo GLB through HlMeshRefs (Art/Meshes, Ref = its name) or a free pack
    /// prefab (BoardRefs.propPrefabs, Ref = the kind) later. Changing a row's source never moves a prop: placement reads only the row's size.
    public enum PropSource : byte { Procedural, TripoGlb, PackPrefab }

    public struct PropRow { public StreetPropKind Kind; public PropSource Source; public string Ref; public Vector3 Size; public int Cap; public string Where; }

    /// The ASSET-032 street-dressing table (BOARD.md, Propaganda, billboards and street props, item 7). One row per kind.
    public static class StreetPropKit
    {
        public static readonly PropRow[] Rows =
        {
            new PropRow { Kind = StreetPropKind.Bollard, Source = PropSource.Procedural, Ref = "", Size = new Vector3(0.4f, 1.1f, 0.4f), Cap = 20, Where = "rows of 3 to 5 at avenue kerbs and plaza edges; trampled like crates" },
            new PropRow { Kind = StreetPropKind.StencilPlate, Source = PropSource.Procedural, Ref = "", Size = new Vector3(0.9f, 0.32f, 0.03f), Cap = HlWeather.MaxBarricades, Where = "on HlWeather's grey concrete barricades" },
            new PropRow { Kind = StreetPropKind.Vending, Source = PropSource.TripoGlb, Ref = "street-vending", Size = new Vector3(1.7f, 2.5f, 1.4f), Cap = 8, Where = "undercity and plaza; gunmetal, a Commerce picture panel" },
            new PropRow { Kind = StreetPropKind.Kiosk, Source = PropSource.TripoGlb, Ref = "street-kiosk", Size = new Vector3(3.4f, 4.0f, 3.7f), Cap = 6, Where = "undercity and plaza" },
            new PropRow { Kind = StreetPropKind.NewsBox, Source = PropSource.Procedural, Ref = "", Size = new Vector3(0.6f, 1.1f, 0.5f), Cap = 5, Where = "civic band; State red and gunmetal" },
            new PropRow { Kind = StreetPropKind.Mast, Source = PropSource.TripoGlb, Ref = "street-mast", Size = new Vector3(2.8f, 14f, 5.9f), Cap = 128, Where = "the light rhythm (UndercityLightPlan): a 14 m sodium mast every 30 m on both kerbs of the avenue, x440 and the podium approach, its arm over the street above the 11 m headroom; placed by the plan, never at random" },
            new PropRow { Kind = StreetPropKind.Barrel, Source = PropSource.Procedural, Ref = "", Size = new Vector3(0.7f, 1.0f, 0.7f), Cap = 3, Where = "undercity; an emissive flicker, no light" },
            // The size is the hulk laid along the wall (x along, z out): 10 m long, 5 m deep, the taller hulk's 4.4 m. Ref is the first variant; Wrecks lists both.
            new PropRow { Kind = StreetPropKind.Wreck, Source = PropSource.TripoGlb, Ref = "street-patrol-car-derelict", Size = new Vector3(10f, 4.4f, 5f), Cap = 3, Where = "undercity and under the avenue deck, against a back wall off the walk lane, never on the podium or in the uplink's clear disc; a rusted hulk, background only (not a breakable, not trampled)" },
        };

        /// The derelict hulks (art/hardlight/meshes/street-kit/derelict, kr0 keep 2026-11-18): rusted r2 vehicles, natural size in their own axes
        /// (x across, y up, z along; front +Z, base-centre pivot). A wreck takes one by its placement hash (StreetProp.Variant).
        public static readonly (string Ref, Vector3 Nat)[] Wrecks =
        {
            ("street-patrol-car-derelict", new Vector3(4.9f, 3.5f, 10f)),
            ("street-ambulance-derelict", new Vector3(4.1f, 4.4f, 10f)),
        };

        /// The GLB a prop draws: the row's, or for a wreck its variant's.
        public static string RefOf(in StreetProp p) => p.Kind == StreetPropKind.Wreck ? Wrecks[p.Variant % Wrecks.Length].Ref : Row(p.Kind).Ref;

        /// VC3, VC4: the mast's base colour on the GLB's texture: the State gunmetal of the deck columns (UndercityState.Gunmetal), no new material.
        public static Color MastTint => HlPalette.Hex(UndercityState.Gunmetal);

        public static PropRow Row(StreetPropKind k) { foreach (var r in Rows) if (r.Kind == k) return r; return default; }
    }

    public struct StreetProp { public StreetPropKind Kind; public Vector3 Pos; public float Yaw; public int Dir, Chunk; public uint Hash; public Band Band; public int Cx, Cy, Cz; public byte Variant; }   // Cx, Cy, Cz: the wall cell it stands against (wall-foot props); Variant: which hulk a wreck is

    // Placement (pure; the same district and seed always give the same props; HlDressing.Hash under its own salt). Every wall-foot prop
    // stands where the street across is open for LaneWidth + 2 metres (the walk lane stays clear), off shutters and crates, apart from
    // the insertion and the extraction zone, one per 10 m cell, capped per kind. Vending machines (a megacorp panel) keep 12 m from
    // State newspaper boxes (narrative-consistency NC-9). Wrecks go down in a second pass over the same wall feet once the rest stand, so
    // they never move another prop: undercity and avenue only, below the podium, outside the uplink's clear disc, apart from each other
    // and from every prop already placed.
    public static class StreetProps
    {
        public const int Salt = 0x5A12E7;
        public const float VendingNewsGap = 12f;
        /// The uplink's clear disc is ExtractR + ClearDiscPad (design/city-planning.md section 11: R + 8 = 63 m); a wreck keeps its whole hull outside it.
        public const float ClearDiscPad = 8f;
        /// Centre to centre: between two wrecks, and from a wreck to any other prop.
        public const float WreckGap = 40f, WreckPropGap = 8f;
        static readonly int[] DX = { 1, -1, 0, 0 }, DZ = { 0, 0, 1, -1 };

        public static List<StreetProp> Place(District d, int seed, IReadOnlyList<HlDressing.Item> items)
        {
            var list = new List<StreetProp>(); var g = d.Grid; var lv = d.Level; seed ^= Salt;
            if (lv.Profile != ProfileId.Undercity) return list;   // the props read the Undercity's bands and plaza; the Foundry's own dressing is a later slice (TDD-D37)
            var count = new int[System.Enum.GetValues(typeof(StreetPropKind)).Length]; var cells = new HashSet<long>();
            var blockers = new List<HlDressing.Item>();
            foreach (var it in items) if (it.Kind == HlDressing.Kind.Crate || it.Kind == HlDressing.Kind.Shutter) blockers.Add(it);
            var ins = Billboards.InsertPoint(lv);
            Vector3 ext = lv.Extract != null ? new Vector3(lv.Extract[0] + 0.5f, lv.Extract[1], lv.Extract[2] + 0.5f) : new Vector3(-999, 0, -999);
            float extR = lv.ExtractR + 3f;
            // stencil plates: one on each barricade (positions read from HlWeather, which is not changed)
            var bars = new List<HlWeather.Barricade>(); HlWeather.PlaceBarricades(d, bars);
            foreach (var b in bars)
                if (count[(int)StreetPropKind.StencilPlate] < StreetPropKit.Row(StreetPropKind.StencilPlate).Cap)
                {
                    list.Add(new StreetProp { Kind = StreetPropKind.StencilPlate, Pos = b.Pos + Vector3.up * 0.75f + Quaternion.Euler(0, b.Yaw, 0) * new Vector3(0, 0, 0.08f), Yaw = b.Yaw, Chunk = 0, Band = BuildingKinds.BandOf(lv, Mathf.FloorToInt(b.Pos.x)) });
                    count[(int)StreetPropKind.StencilPlate]++;
                }
            var cands = new List<(uint h, int x, int y, int z, int dir)>();
            for (int dir = 0; dir < 4; dir++)
            {
                bool xn = dir < 2;
                for (int a = 3; a < (xn ? g.D : g.W) - 3; a += 3)
                    for (int bb = 1; bb < (xn ? g.W : g.D) - 1; bb++)
                    {
                        int x = xn ? bb : a, z = xn ? a : bb, nx = x + DX[dir], nz = z + DZ[dir];
                        for (int y = 1; y < Mathf.Min(g.H - 12, RaidGen.PodY + 2); y++)
                        {
                            if (g.Get(x, y, z) == 0 || g.Get(x, y + 2, z) == 0 || g.Get(nx, y, nz) != 0 || g.Get(nx, y - 1, nz) == 0) continue;
                            cands.Add((HlDressing.Hash(x, y, z, dir, seed), x, y, z, dir));
                        }
                    }
            }
            cands.Sort((p, q) => p.h != q.h ? p.h.CompareTo(q.h) : (p.x * 100000 + p.z * 10 + p.dir).CompareTo(q.x * 100000 + q.z * 10 + q.dir));
            var news = new List<Vector3>(); var vend = new List<Vector3>();
            foreach (var (h, x, y, z, dir) in cands)
            {
                var band = BuildingKinds.BandOf(lv, x);
                bool plaza = y >= RaidGen.PodY && band == Band.Podium;
                StreetPropKind kind;
                uint r = (h >> 8) % 8;
                if (band == Band.Undercity) kind = r < 3 ? StreetPropKind.Vending : r < 5 ? StreetPropKind.Kiosk : r < 7 ? StreetPropKind.Barrel : StreetPropKind.Bollard;
                else if (band == Band.Avenue) kind = StreetPropKind.Bollard;   // the avenue's masts are the light plan's (L1)
                else if (band == Band.Civic) kind = r < 6 ? StreetPropKind.NewsBox : StreetPropKind.Bollard;
                else if (plaza) kind = r < 3 ? StreetPropKind.Vending : r < 5 ? StreetPropKind.Kiosk : StreetPropKind.Bollard;
                else continue;
                var row = StreetPropKit.Row(kind);
                int rowN = kind == StreetPropKind.Bollard ? 3 + (int)((h >> 4) % 3) : 1;
                if (count[(int)kind] + rowN > row.Cap) continue;
                long cell = Cell(x, y, z);
                if (cells.Contains(cell)) continue;
                float outM = kind == StreetPropKind.Bollard ? 1.6f : row.Size.z * 0.5f + 0.1f;
                float span = kind == StreetPropKind.Bollard ? (rowN - 1) * 1.6f + 1f : row.Size.x + 1f;
                if (!Spot(g, blockers, ins, ext, extR, x, y, z, dir, row.Size.z, outM, span, 2f, out var at)) continue;
                var n = new Vector3(DX[dir], 0, DZ[dir]); var t = Billboards.Tangent(dir);
                if (kind == StreetPropKind.Vending && Near(news, at, VendingNewsGap)) continue;
                if (kind == StreetPropKind.NewsBox && Near(vend, at, VendingNewsGap)) continue;
                float yaw = Quaternion.LookRotation(n, Vector3.up).eulerAngles.y;
                int chunk = FloorChunk(d, Mathf.FloorToInt(at.x), y - 1, Mathf.FloorToInt(at.z));
                for (int i = 0; i < rowN; i++)
                {
                    var p = at + t * ((i - (rowN - 1) * 0.5f) * 1.6f);
                    list.Add(new StreetProp { Kind = kind, Pos = new Vector3(p.x, y, p.z), Yaw = yaw, Dir = dir, Chunk = chunk, Hash = h >> i, Band = band, Cx = x, Cy = y, Cz = z });
                }
                if (kind == StreetPropKind.NewsBox) news.Add(at);
                if (kind == StreetPropKind.Vending) vend.Add(at);
                count[(int)kind] += rowN; cells.Add(cell);
            }
            AddMasts(d, cells, list);
            PlaceWrecks(d, cands, blockers, ins, ext, cells, list);
            return list;
        }

        // L1: the light plan's masts, after every other prop and before the wrecks. A mast within MastPropGap of a placed prop is left out (the plan keeps the next station).
        public const float MastPropGap = 3f;
        static void AddMasts(District d, HashSet<long> cells, List<StreetProp> list)
        {
            foreach (var m in UndercityLightPlan.Masts(d))
            {
                bool near = false;
                foreach (var q in list) { var v = q.Pos - m.Pos; v.y = 0; if (v.sqrMagnitude < MastPropGap * MastPropGap) { near = true; break; } }
                if (near) continue;
                list.Add(new StreetProp { Kind = StreetPropKind.Mast, Pos = m.Pos, Yaw = m.Yaw, Dir = m.Dir, Chunk = m.Chunk, Hash = (uint)(m.Line * 977 + (int)m.Pos.x * 31 + (int)m.Pos.z), Band = BuildingKinds.BandOf(d.Level, Mathf.FloorToInt(m.Pos.x)), Cx = m.Cx, Cy = m.Cy, Cz = m.Cz });
                cells.Add(Cell(Mathf.FloorToInt(m.Pos.x), Mathf.FloorToInt(m.Pos.y), Mathf.FloorToInt(m.Pos.z)));
            }
        }

        // The second pass: the same candidates in the same hash order, so the wrecks are as deterministic as the rest and leave them where they stood.
        static void PlaceWrecks(District d, List<(uint h, int x, int y, int z, int dir)> cands, List<HlDressing.Item> blockers,
            Vector3 ins, Vector3 ext, HashSet<long> cells, List<StreetProp> list)
        {
            var g = d.Grid; var lv = d.Level; var row = StreetPropKit.Row(StreetPropKind.Wreck);
            float clear = lv.ExtractR + ClearDiscPad + HullHalfDiagonal;   // the whole hull, corners too, outside the clear disc
            int others = list.Count, placed = 0;
            foreach (var (h, x, y, z, dir) in cands)
            {
                if (placed >= row.Cap) break;
                if (y >= RaidGen.PodY) continue;
                var band = BuildingKinds.BandOf(lv, x);
                if (band != Band.Undercity && band != Band.Avenue) continue;
                long cell = Cell(x, y, z);
                if (cells.Contains(cell)) continue;
                if (!Spot(g, blockers, ins, ext, clear, x, y, z, dir, row.Size.z, row.Size.z * 0.5f + 0.1f, row.Size.x + 1f, row.Size.y, out var at)) continue;
                bool near = false;
                for (int i = 0; i < list.Count && !near; i++)
                {
                    var q = list[i].Pos - at; q.y = 0;
                    float gap = i < others ? WreckPropGap : WreckGap;
                    if (q.sqrMagnitude < gap * gap) near = true;
                }
                if (near) continue;
                var n = new Vector3(DX[dir], 0, DZ[dir]);
                list.Add(new StreetProp
                {
                    Kind = StreetPropKind.Wreck, Pos = new Vector3(at.x, y, at.z), Yaw = Quaternion.LookRotation(n, Vector3.up).eulerAngles.y, Dir = dir,
                    Chunk = FloorChunk(d, Mathf.FloorToInt(at.x), y - 1, Mathf.FloorToInt(at.z)), Hash = h, Band = band, Cx = x, Cy = y, Cz = z,
                    Variant = (byte)((h >> 16) % (uint)StreetPropKit.Wrecks.Length),
                });
                cells.Add(cell); placed++;
            }
        }

        /// Half the wreck footprint's diagonal (10 x 5 m: about 5.59 m): how far a hull corner reaches from its centre.
        public static float HullHalfDiagonal { get { var s = StreetPropKit.Row(StreetPropKind.Wreck).Size; return 0.5f * Mathf.Sqrt(s.x * s.x + s.z * s.z); } }

        static long Cell(int x, int y, int z) => ((long)(x / 10) << 32) ^ ((long)(z / 10) << 8) ^ y;

        // A wall foot a prop of this depth and span can stand at: the street across open for the walk lane plus the prop, away from the
        // insertion and outside the given radius of the extraction point, off shutters and crates, the wall behind the whole prop and the
        // floor flat under it. at: the prop's base centre. height: 2 for every prop but the wreck (the old check: cells y and y + 2 on the
        // prop's line); a taller prop also needs every cell from y to its top free over its whole footprint (span by depth), so a 4.4 m
        // hulk never stands into a deck slab, awning or overhang.
        static bool Spot(VoxelGrid g, List<HlDressing.Item> blockers, Vector3 ins, Vector3 ext, float extR, int x, int y, int z, int dir,
            float depth, float outM, float span, float height, out Vector3 at)
        {
            at = default;
            if (HlDressing.FreeRun(g, x, y, z, dir) < HlDressing.LaneWidth + 2 + depth) return false;
            var n = new Vector3(DX[dir], 0, DZ[dir]); var t = Billboards.Tangent(dir);
            var face = new Vector3(x + 0.5f, y, z + 0.5f) + n * 0.5f;
            at = face + n * outM;
            if ((at - ins).sqrMagnitude < 12f * 12f) return false;
            var e = at - ext; e.y = 0; if (e.magnitude < extR) return false;
            foreach (var it in blockers)
            {
                if (it.Dir != dir || Mathf.Abs(Billboards.Plane(dir, it.Pos) - Billboards.Plane(dir, face)) > 3f || Mathf.Abs(it.Pos.y - (y + 1f)) > 4f) continue;
                float half = it.Size.x * 0.5f + span * 0.5f + 1.5f;
                if (Mathf.Abs(Billboards.Along(dir, it.Pos) - Billboards.Along(dir, face)) < half) return false;
            }
            for (float s = -span * 0.5f; s <= span * 0.5f + 0.01f; s += 0.5f)
            {
                var p = face + t * s;
                int px = Mathf.FloorToInt(p.x - n.x * 0.6f), pz = Mathf.FloorToInt(p.z - n.z * 0.6f);
                var q = at + t * s; int qx = Mathf.FloorToInt(q.x), qz = Mathf.FloorToInt(q.z);
                if (g.Get(px, y + 1, pz) == 0 || g.Get(qx, y - 1, qz) == 0 || g.Get(qx, y, qz) != 0 || g.Get(qx, y + 2, qz) != 0) return false;
            }
            if (height <= 2f) return true;
            int top = Mathf.CeilToInt(height);
            for (float s = -span * 0.5f; s <= span * 0.5f + 0.01f; s += 0.5f)
                for (float o = 0.1f; o <= depth + 0.11f; o += 0.5f)
                {
                    var q = face + t * s + n * o; int qx = Mathf.FloorToInt(q.x), qz = Mathf.FloorToInt(q.z);
                    for (int k = 0; k < top; k++) if (g.Get(qx, y + k, qz) != 0) return false;
                }
            return true;
        }

        static bool Near(List<Vector3> l, Vector3 p, float r) { foreach (var q in l) { var d = q - p; d.y = 0; if (d.sqrMagnitude < r * r) return true; } return false; }
        internal static int FloorChunk(District d, int x, int y, int z) => d.Grid.InBounds(x, y, z) ? d.ChunkOf[d.Grid.Index(x, y, z)] : 0;
    }

    // The props' view: one object per prop (the mech tramples it, like a crate), one shared lit material; a vending machine's panel is a
    // Commerce picture on the lit board material (it glows on the sign schedule), a barrel's flame a small emissive block whose flicker is
    // one material write a frame. Stencil plates are one mesh. Each prop rides or leaves with its floor chunk through the props list.
    public sealed partial class HlDressing
    {
        public readonly List<StreetProp> StreetPropList = new List<StreetProp>();
        readonly List<(Transform t, Item it)> streetProps = new List<(Transform, Item)>();
        Material fireMat;
        /// GLB cache slots: one per StreetPropKind, and the wreck's further variants after it (Wreck + Variant).
        public const int GlbSlots = 10;
        /// Tests only: false makes every street-kit GLB miss, so each prop draws its procedural box (the fallback).
        public static bool StreetGlbOn = true;
        readonly Material[] glbMats = new Material[GlbSlots];
        readonly TripoAsset[] glbAssets = new TripoAsset[GlbSlots];
        public int StreetPropObjects => streetProps.Count;
        /// L1: the merged mast meshes drawn (a square of MastCell metres each; 0 when the GLB is missing or not readable and each mast is its own object).
        public const float MastCell = 128f;
        public int MastMeshes { get; private set; }
        public int StreetPropsDropped { get; private set; }

        /// True when a street prop stands on the floor under its footprint (HlDressing.StandsOn); a mast, a wreck and a stencil plate always.
        public static bool StreetPropStands(Hardlight.Gen.VoxelGrid g, in StreetProp p)
        {
            if (p.Kind == StreetPropKind.Mast || p.Kind == StreetPropKind.Wreck || p.Kind == StreetPropKind.StencilPlate) return true;
            var s = StreetPropKit.Row(p.Kind).Size;
            return StandsOn(g, p.Pos, new Vector2(s.x * 0.5f, s.z * 0.5f), p.Yaw, p.Pos.y);
        }

        void BuildStreetProps(District d, int seed)
        {
            StreetPropList.Clear(); streetProps.Clear();
            if (!LookProfile.Props) return;
            StreetPropList.AddRange(StreetProps.Place(d, seed, Items));
            // V3 round 2: a box prop (kiosk, vending machine, news box, barrel, bollard) that hangs a corner over a step or stands into a
            // jutting wall is not drawn (Place is unchanged); masts and wrecks keep their own rules
            StreetPropsDropped = GroundPass ? StreetPropList.RemoveAll(p => !StreetPropStands(d.Grid, p)) : 0;
            var root = new GameObject("street props").transform; root.SetParent(transform, false); regions[-6] = root.gameObject;
            if (fireMat == null)
            {
                fireMat = new Material(HlPalette.Lit) { name = "hl barrel fire" };
                fireMat.SetColor("_BaseColor", BoardPalette.Hex("ff9a3c")); fireMat.SetFloat("_UseVertexColor", 1f); fireMat.SetColor("_EmissionColor", new Color(0.9f, 0.45f, 0.12f));
            }
            var body = new MeshB(); var extra = new MeshB(); var plates = new MeshB();
            var mastCells = new Dictionary<int, List<CombineInstance>>(); Material mastMat = null; MastMeshes = 0;
            bool ucCover = UndercityDressing.On(d);
            int vendCut = 0; foreach (int i in BoardRefs.Of(Faction.Commerce)) { if (BoardRefs.Cuts[i].Id == "b-pill-pack") vendCut = i; }
            foreach (var p in StreetPropList)
            {
                var row = StreetPropKit.Row(p.Kind);
                var rot = Quaternion.Euler(0, p.Yaw, 0);
                if (p.Kind == StreetPropKind.StencilPlate)
                {
                    plates.Box(p.Pos, rot, row.Size, Gunmetal);
                    for (int k = 0; k < 3; k++) plates.Box(p.Pos + rot * new Vector3(-0.25f + 0.25f * k, 0, 0.02f), rot, new Vector3(0.14f, 0.18f, 0.02f), BuildingKinds.StateCream);
                    continue;
                }
                if (row.Source == PropSource.PackPrefab && boardRefs != null && boardRefs.PrefabFor(p.Kind, out var prefab))
                {
                    var inst = Instantiate(prefab, p.Pos, rot, root);
                    streetProps.Add((inst.transform, new Item { Kind = Kind.Crate, Pos = p.Pos + Vector3.up * row.Size.y * 0.5f, Size = row.Size, Chunk = p.Chunk }));
                    props.Add((inst, p.Chunk, 0));
                    continue;
                }
                if (row.Source == PropSource.TripoGlb && TryGlb(p, out var ga, out var gm))
                {
                    bool wreck = p.Kind == StreetPropKind.Wreck;
                    if (p.Kind == StreetPropKind.Mast && ga.Mesh.isReadable)
                    {   // L1: the masts are merged, one mesh per MastCell square and material (no object each, no collider, never trampled)
                        int key = Mathf.FloorToInt(p.Pos.x / MastCell) * 1000 + Mathf.FloorToInt(p.Pos.z / MastCell);
                        if (!mastCells.TryGetValue(key, out var ml)) mastCells[key] = ml = new List<CombineInstance>();
                        ml.Add(new CombineInstance { mesh = ga.Mesh, transform = Matrix4x4.TRS(p.Pos, rot, Vector3.one) });
                        mastMat = gm; continue;
                    }
                    var g = new GameObject(wreck ? StreetPropKit.RefOf(p) : p.Kind.ToString().ToLowerInvariant());
                    g.transform.SetParent(root, false); g.transform.SetPositionAndRotation(p.Pos, wreck ? rot * Quaternion.Euler(0, 90f, 0) : rot);   // a hulk's long axis (its +Z) along the wall
                    g.AddComponent<MeshFilter>().sharedMesh = ga.Mesh;
                    var gr = g.AddComponent<MeshRenderer>(); gr.sharedMaterial = gm; gr.renderingLayerMask |= Feel.HlLook.SpillLayer;
                    if (p.Kind != StreetPropKind.Mast && !wreck) streetProps.Add((g.transform, new Item { Kind = Kind.Crate, Pos = p.Pos + Vector3.up * (row.Size.y * 0.5f), Size = new Vector3(row.Size.x, row.Size.y, row.Size.z), Chunk = p.Chunk }));   // a mast is steel 14 m high, a wreck a background hulk: the mech tramples neither
                    props.Add((g, p.Chunk, 0));
                    continue;
                }
                body.Clear(); extra.Clear();
                Material second = null;
                var n = Vector3.forward; var id = Quaternion.identity; var s = row.Size;
                switch (p.Kind)
                {
                    case StreetPropKind.Bollard:
                        body.Box(Vector3.up * (s.y * 0.5f), id, s, Gunmetal);
                        body.Box(Vector3.up * (s.y * 0.75f), id, new Vector3(s.x + 0.04f, 0.12f, s.z + 0.04f), BoardPalette.Hex("cfcabd"));
                        break;
                    case StreetPropKind.Vending:
                        body.Box(Vector3.up * (s.y * 0.5f), id, s, Gunmetal);
                        body.Box(new Vector3(0.38f, 0.75f, s.z * 0.5f + 0.02f), id, new Vector3(0.25f, 0.5f, 0.05f), FrameDark);   // the slot
                        extra.Sheet(new Vector3(-0.12f, 1.25f, s.z * 0.5f + 0.03f), n, 0.8f, 1.1f, Color.white, PanelUv(vendCut, 0.8f / 1.1f));
                        second = commerceLitMat;
                        break;
                    case StreetPropKind.Kiosk:
                        body.Box(Vector3.up * 1.1f, id, new Vector3(s.x, 2.2f, s.z), BoardPalette.Hex("8a7a92"));
                        body.Box(new Vector3(0, 1.4f, s.z * 0.5f + 0.02f), id, new Vector3(s.x * 0.8f, 0.9f, 0.05f), FrameDark);   // the hatch
                        body.Box(new Vector3(0, 2.45f, 0.35f), Quaternion.Euler(-12f, 0, 0), new Vector3(s.x + 0.4f, 0.12f, s.z + 0.7f), BuildingKinds.StateRed);   // the awning
                        break;
                    case StreetPropKind.NewsBox:
                        body.Box(Vector3.up * 0.45f, id, new Vector3(s.x, 0.9f, s.z), BuildingKinds.StateRed);
                        body.Box(Vector3.up * 0.98f, id, new Vector3(s.x + 0.04f, 0.16f, s.z + 0.04f), Gunmetal);
                        body.Box(new Vector3(0, 0.6f, s.z * 0.5f + 0.02f), id, new Vector3(s.x * 0.7f, 0.3f, 0.03f), BuildingKinds.StateCream);   // the window
                        break;
                    case StreetPropKind.Wreck:
                        // the fallback hulk: a rust-brown hull on dark wheel blocks with a lower cab at one end, laid along the wall (x)
                        body.Box(new Vector3(0, 0.35f, 0), id, new Vector3(s.x - 1f, 0.7f, s.z - 0.6f), FrameDark);
                        body.Box(new Vector3(0, 1.6f, 0), id, new Vector3(s.x, 1.8f, s.z - 0.4f), BoardPalette.Hex("6b4a36"));
                        body.Box(new Vector3(-s.x * 0.2f, 3.1f, 0), id, new Vector3(s.x * 0.5f, 1.2f, s.z - 0.8f), BoardPalette.Hex("57412f"));
                        break;
                    case StreetPropKind.Barrel:
                        body.Box(Vector3.up * (s.y * 0.5f), id, s, BoardPalette.Hex("5a463e"));
                        body.Box(Vector3.up * (s.y * 0.3f), id, new Vector3(s.x + 0.04f, 0.08f, s.z + 0.04f), FrameDark);
                        extra.Box(Vector3.up * (s.y + 0.25f), Quaternion.Euler(0, 45f, 0), new Vector3(0.45f, 0.5f, 0.45f), Color.white);
                        second = fireMat;
                        break;
                }
                // District 1 item 6 (`look covertone`, the Undercity only): a box prop over a solid voxel lifts its top, the rest (trampled) steps back
                if (ucCover) CoverTone.Apply(body, 0, CoverTone.Blocks(d.Grid, p.Pos, new Vector2(s.x * 0.5f, s.z * 0.5f), p.Yaw, Mathf.FloorToInt(p.Pos.y) - 1));
                var go = new GameObject(p.Kind.ToString().ToLowerInvariant());
                go.transform.SetParent(root, false); go.transform.SetPositionAndRotation(p.Pos, rot);
                var mesh = new Mesh { name = "hl street prop" };
                var all = body; int split = body.T.Count;
                if (second != null) Append(body, extra);
                mesh.SetVertices(all.V); mesh.SetNormals(all.N); mesh.SetColors(all.C); mesh.SetUVs(0, all.U);
                if (second != null)
                {
                    mesh.subMeshCount = 2;
                    mesh.SetTriangles(all.T.GetRange(0, split), 0); mesh.SetTriangles(all.T.GetRange(split, all.T.Count - split), 1);
                }
                else mesh.SetTriangles(all.T, 0);
                mesh.RecalculateBounds(); ownMeshes.Add(mesh);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterials = second != null ? new[] { litMat, second } : new[] { litMat };
                mr.renderingLayerMask |= Feel.HlLook.SpillLayer;
                if (p.Kind != StreetPropKind.Wreck) streetProps.Add((go.transform, new Item { Kind = Kind.Crate, Pos = p.Pos + Vector3.up * (s.y * 0.5f), Size = s, Chunk = p.Chunk }));
                props.Add((go, p.Chunk, 0));
            }
            if (plates.V.Count > 0) Emit(root.gameObject, "stencil plates", plates, litMat, false);
            var mk = new List<int>(mastCells.Keys); mk.Sort();
            foreach (int k in mk)
            {
                var mm = new Mesh { name = "hl street masts " + k, indexFormat = IndexFormat.UInt32 }; mm.CombineMeshes(mastCells[k].ToArray(), true, true); mm.RecalculateBounds(); ownMeshes.Add(mm);
                var mg = new GameObject("masts " + k); mg.transform.SetParent(root, false);
                mg.AddComponent<MeshFilter>().sharedMesh = mm; var mr2 = mg.AddComponent<MeshRenderer>(); mr2.sharedMaterial = mastMat; mr2.renderingLayerMask |= Feel.HlLook.SpillLayer;
                props.Add((mg, 0, 0)); MastMeshes++;
            }
            BuildDebris(d, seed, root);
        }

        /// R4: the Undercity's street debris (UndercityDebris), merged into one lit mesh per 256 m cell (kept under the renderer budget) (a few draws, no objects). Not a Foundry or `undercity off` piece.
        public readonly List<DebrisPiece> DebrisList = new List<DebrisPiece>();
        public int DebrisMeshes { get; private set; }

        void BuildDebris(District d, int seed, Transform root)
        {
            DebrisList.Clear(); DebrisMeshes = 0;
            if (!UndercityDressing.On(d) || !LookProfile.UcFloor || !UndercityDebris.Enabled) return;
            DebrisList.AddRange(UndercityDebris.Plan(d, seed, Uc, StreetPropList, Items));
            var cells = new Dictionary<int, MeshB>();
            foreach (var p in DebrisList)
            {
                int key = Mathf.Clamp((int)p.Pos.x / 256, 0, 99) * 100 + Mathf.Clamp((int)p.Pos.z / 256, 0, 99);
                if (!cells.TryGetValue(key, out var b)) cells[key] = b = new MeshB();
                DebrisShape(b, p);
            }
            var keys = new List<int>(cells.Keys); keys.Sort();
            foreach (int k in keys) { if (Emit(root.gameObject, "debris " + k, cells[k], litMat, false) != null) DebrisMeshes++; }
        }

        static readonly string[] BinBody = { "5f6e66", "6a665c", "506172" }, BagCol = { "4a4d52", "5a564e", "3f4a44", "2f3a36" }, CrateCol = { "7a5a3a", "6b4a36", "8a6a46" }, BoardCol = { "9a8460", "b09a72", "86714f" };

        // A piece in its own frame (x along the wall, z out from it) on the mesh. Boxes only, the ink look's own vocabulary; every part rests on the floor or another part.
        static void DebrisShape(MeshB b, in DebrisPiece p)
        {
            var rot = Quaternion.Euler(0, p.Yaw, 0); var o = p.Pos; uint h = p.Hash;
            float K = p.Kind == DebrisKind.Litter ? 1.5f : UndercityDebris.Scale;
            float J(int i, float s) => ((((h >> (i * 3)) & 7u) / 7f) - 0.5f) * 2f * s;
            void Bx(Vector3 local, Vector3 size, Color c, float yaw = 0f) => b.Box(o + rot * (local * K + Vector3.up * (size.y * 0.5f * K)), rot * Quaternion.Euler(0, yaw, 0), size * K, c);
            switch (p.Kind)
            {
                case DebrisKind.Bin:
                {
                    var body = BoardPalette.Hex(BinBody[p.Variant % BinBody.Length]); var lid = BoardPalette.Hex("2f3438");
                    for (int i = 0; i < 2; i++)
                    {
                        float x = (i - 0.5f) * 0.95f;
                        if (i == 1 && (p.Variant & 1) == 1) { Bx(new Vector3(x, 0, 0.05f), new Vector3(0.8f, 0.45f, 0.7f), BoardPalette.Hex(BagCol[p.Variant % BagCol.Length]), 10f); continue; }   // a bag heap by the bin, not a second bin
                        Bx(new Vector3(x, 0, 0), new Vector3(0.78f, 1.0f, 0.66f), body);
                        Bx(new Vector3(x, 1.0f, 0), new Vector3(0.84f, 0.1f, 0.72f), lid);
                    }
                    break;
                }
                case DebrisKind.Bags:
                {
                    for (int i = 0; i < 4; i++)
                    {
                        bool top = i == 3;
                        float x = top ? J(0, 0.12f) : (i - 1) * 0.45f + J(i + 1, 0.06f), z = top ? 0f : (i % 2 == 0 ? 0.05f : -0.1f);
                        Bx(new Vector3(x, top ? 0.38f : 0, z), new Vector3(0.52f, 0.4f, 0.46f), BoardPalette.Hex(BagCol[(p.Variant + i) % BagCol.Length]), J(i, 25f));
                    }
                    break;
                }
                case DebrisKind.Crates:
                {
                    var c0 = BoardPalette.Hex(CrateCol[p.Variant % CrateCol.Length]); var c1 = BoardPalette.Hex(CrateCol[(p.Variant + 1) % CrateCol.Length]);
                    Bx(new Vector3(-0.5f, 0, -0.02f), new Vector3(0.9f, 0.9f, 0.9f), c0, J(0, 4f));
                    Bx(new Vector3(0.5f, 0, 0.02f), new Vector3(0.9f, 0.9f, 0.9f), c1, J(1, 4f));
                    if ((p.Variant & 3) != 0) Bx(new Vector3(-0.35f + J(2, 0.1f), 0.9f, 0), new Vector3(0.8f, 0.8f, 0.8f), c1, J(3, 14f));
                    break;
                }
                case DebrisKind.Cardboard:
                {
                    for (int i = 0; i < 3; i++) Bx(new Vector3(J(i, 0.08f), i * 0.1f, 0.05f), new Vector3(1.3f - i * 0.15f, 0.1f, 0.85f), BoardPalette.Hex(BoardCol[(p.Variant + i) % BoardCol.Length]), J(i + 3, 8f));
                    Bx(new Vector3(0.45f, 0.3f, -0.05f), new Vector3(0.55f, 0.4f, 0.5f), BoardPalette.Hex(BoardCol[p.Variant % BoardCol.Length]), 18f);
                    break;
                }
                case DebrisKind.Pallet:
                {
                    var w = BoardPalette.Hex("8a6a46"); var w2 = BoardPalette.Hex("6b4a36");
                    Bx(new Vector3(0, 0, 0.05f), new Vector3(1.2f, 0.14f, 0.8f), w, J(0, 6f));
                    Bx(new Vector3(0, 0.14f, 0.05f), new Vector3(1.2f, 0.06f, 0.1f), w2, J(0, 6f));
                    // a second one leaned on the wall behind it, edge up
                    b.Box(o + rot * (new Vector3(0.1f, 0.62f, -0.34f) * K), rot * Quaternion.Euler(-72f, 0, 0), new Vector3(1.2f, 0.14f, 0.8f) * K, w2);
                    break;
                }
                case DebrisKind.Barrel:
                {
                    var burnt = BoardPalette.Hex("2e2824"); var band = BoardPalette.Hex("55453b"); var soot = BoardPalette.Hex("1a1715");
                    int n = (p.Variant & 1) == 0 ? 2 : 1;
                    for (int i = 0; i < n; i++)
                    {
                        float x = n == 1 ? 0f : (i - 0.5f) * 0.9f;
                        Bx(new Vector3(x, 0, 0), new Vector3(0.62f, 0.9f, 0.62f), burnt, 45f * i);
                        Bx(new Vector3(x, 0.4f, 0), new Vector3(0.68f, 0.07f, 0.68f), band, 45f * i);
                        Bx(new Vector3(x, 0.9f, 0), new Vector3(0.5f, 0.05f, 0.5f), soot, 45f * i);
                    }
                    break;
                }
                default:   // litter: a flat spill of paper and cans on the paver
                {
                    Bx(new Vector3(-0.2f, 0, 0), new Vector3(0.42f, 0.04f, 0.3f), BoardPalette.Hex("c8c0a8"), J(0, 40f));
                    Bx(new Vector3(0.15f, 0, 0.1f), new Vector3(0.3f, 0.04f, 0.38f), BoardPalette.Hex("8a8478"), J(1, 40f));
                    Bx(new Vector3(0.05f, 0, -0.12f), new Vector3(0.1f, 0.14f, 0.1f), BoardPalette.Hex("5f6265"), 0f);
                    Bx(new Vector3(0.32f, 0, -0.1f), new Vector3(0.1f, 0.12f, 0.1f), BoardPalette.Hex("6a5a44"), 20f);
                    break;
                }
            }
        }

        // The row's GLB through HlMeshRefs (Art/Meshes, the street kit of ASSET-050), one shared mesh and one instanced ink material per kind;
        // false (the procedural box draws instead) when the mesh is not in the refs. The m3 meshes bake their megacorp violet 40+ degrees
        // off crew pink; the vending machine's and kiosk's materials also take PlazaKitTable.MegacorpTint (crew pink lands about 41 degrees away,
        // toward violet; hue tests in HardlightStreetPropsTests and HardlightPlazaKitTests). Everything else is untinted. A wreck caches each hulk in its own slot (Wreck + Variant).
        bool TryGlb(in StreetProp p, out TripoAsset a, out Material m)
        {
            var k = p.Kind; string name = StreetPropKit.RefOf(p);
            int i = (int)k + (k == StreetPropKind.Wreck ? p.Variant % StreetPropKit.Wrecks.Length : 0);
            a = null; m = null;
            if (!StreetGlbOn) return false;
            a = glbAssets[i]; m = glbMats[i];
            if (a != null && m != null && a.Mesh != null) return true;
            a = null; m = null;
            if (!HlMeshRefs.TryGet(name, out var mesh, out var tex) || mesh == null) return false;
            a = glbAssets[i] = new TripoAsset { Name = name, Mesh = mesh, Tex = tex, HadTexture = tex != null };
            m = glbMats[i] = TripoKit.MakeMaterial(a, Hardlight.InkKit.Ink.Orange);
            var tint = k == StreetPropKind.Vending || k == StreetPropKind.Kiosk ? PlazaKitTable.MegacorpTint : Color.white;
            m.SetColor("_BaseColor", k == StreetPropKind.Mast ? StreetPropKit.MastTint : new Color(1.2f * tint.r, 1.2f * tint.g, 1.2f * tint.b, 1f));   // VC4: the mast wears the deck columns' gunmetal, not near-white
            m.SetFloat("_HatchDensity", 0.7f);
            return true;
        }

        Rect PanelUv(int cut, float aspect)
        {
            if (boardRefs == null || !boardRefs.TryUv(BoardRefs.Cuts[cut].Id, out var atlas)) return new Rect(0, 0, 0.001f, 0.001f);
            return BoardRefs.Into(atlas, BoardRefs.Fit(BoardRefs.Cuts[cut], aspect), 0.5f / 2048f);
        }

        static void Append(MeshB a, MeshB b)
        {
            int off = a.V.Count;
            a.V.AddRange(b.V); a.N.AddRange(b.N); a.C.AddRange(b.C); a.U.AddRange(b.U);
            foreach (var t in b.T) a.T.Add(t + off);
        }

        void TickStreetProps(Vector3 mechFeet)
        {
            for (int i = 0; i < streetProps.Count; i++)
            {
                var (t, it) = streetProps[i];
                if (!Tramples(mechFeet, it) || t == null || !t.gameObject.activeSelf || gone.Contains(it.Chunk)) continue;   // the pure test first
                t.gameObject.SetActive(false);
                Trampled?.Invoke(it.Pos);
            }
            if (fireMat != null)
            {
                float k = 0.75f + 0.25f * Mathf.Sin(Time.time * 13f) * Mathf.Sin(Time.time * 7.3f + 1.1f);
                fireMat.SetColor("_EmissionColor", new Color(0.9f * k, 0.45f * k, 0.12f * k, 1f));
            }
        }
    }
}
