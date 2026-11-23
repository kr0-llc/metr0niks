using System;
using System.Collections.Generic;

namespace Hardlight.Gen
{
    // What slice E places (design/plans/2026-11-22-foundry-industry-e.md s2). S kinds write voxels; D kinds are view only (no voxel).
    public enum IndustryKind : byte
    {
        GiantPipe, Bellows, Cradle, EndHousing, PipeRack3, BridgeTower, BridgeSpan, HeightGate, ValveCluster,
        Hopper, TransferTower, TransferTower4, Trestle, Gallery,
        SlewingCrane, SlewingJib, PortalCrane, PortalJib, YardGantry, YardGantryBridge,
        Tank12, BundWall, FanUnit, Transformer, BottleRack, YardMast16, YardMast20,
    }

    // One placed piece (slice E). Group: the plan's row (R1, C1, G1, G2, T1, T2, K1 .. K4, F1, P). Rect: its footprint (metres). Yaw: quarter
    // turns (Unity's Euler y = 90 x Yaw: yaw 1 turns local +x to world -z). Boxes: the voxels it wrote (S) or its view volume (D), world metres
    // x0, y0, z0, x1, y1, z1 with y 0 the first metre over the street (FoundryGen.Box's y). Skin: a mesh over voxels Gen already writes (K1:
    // no voxel of its own). Holders: the cells (x, y, z, same y) a D part hangs from; when one falls, the view hides the part.
    public sealed class IndustryPiece
    {
        public IndustryKind Kind; public string Group; public Rect2 Rect; public int Yaw; public bool Solid, Skin;
        public bool OnFence;   // C1's north tower: it may stand beside the cooling towers' fence (the filler keep-out waived for it alone)
        public readonly List<int[]> Boxes = new List<int[]>();
        public readonly List<int[]> Holders = new List<int[]>();
        public int Top { get { int t = 0; foreach (var b in Boxes) t = Math.Max(t, b[4]); return t; } }
        public int Bottom { get { int t = int.MaxValue; foreach (var b in Boxes) t = Math.Min(t, b[1]); return Boxes.Count == 0 ? 0 : t; } }
    }

    // The voxel shapes of slice E's S pieces: the pieces jsons' own voxel boxes (art/hardlight/kit/foundry/blender/<pkg>/<pkg>-pieces.json),
    // as cells from the shape's lower-left corner (x along the piece, z across it, y 0 the first metre over the street). A json box on half
    // metres takes the cells whose centres it holds. tests/hardlight/industry-shapes-check.mjs compares this table with the four jsons
    // (npm test), so keep the "Shape(" lines one a line.
    public static class IndustryShapes
    {
        public struct Def { public string Id; public int W, D; public int[][] Boxes; public bool Solid; }
        static int[] B(int x0, int y0, int z0, int x1, int y1, int z1) => new[] { x0, y0, z0, x1, y1, z1 };
        static Def Shape(string id, int w, int d, params int[][] boxes) => new Def { Id = id, W = w, D = d, Boxes = boxes, Solid = boxes.Length > 0 };

        static readonly Dictionary<IndustryKind, Def> table = new Dictionary<IndustryKind, Def>
        {
            [IndustryKind.GiantPipe] = Shape("giant-pipe", 8, 4, B(0, 2, 0, 8, 6, 4)),
            [IndustryKind.Bellows] = Shape("giant-pipe-bellows", 8, 4, B(0, 2, 0, 8, 6, 4)),
            [IndustryKind.Cradle] = Shape("pipe-cradle", 3, 6, B(0, 0, 0, 3, 2, 6), B(0, 2, 0, 3, 3, 1), B(0, 2, 5, 3, 3, 6)),
            [IndustryKind.EndHousing] = Shape("pipe-end-housing", 8, 8, B(0, 0, 0, 8, 8, 8), B(1, 8, 1, 7, 9, 7), B(3, 9, 2, 5, 10, 4)),
            [IndustryKind.PipeRack3] = Shape("pipe-rack-3", 8, 6, B(3, 0, 0, 5, 12, 1), B(3, 0, 5, 5, 12, 6), B(0, 11, 0, 3, 12, 6), B(5, 11, 0, 8, 12, 6), B(3, 11, 1, 5, 12, 5)),
            [IndustryKind.BridgeTower] = Shape("pipe-bridge-tower", 4, 6, B(0, 0, 0, 1, 15, 1), B(3, 0, 0, 4, 15, 1), B(0, 0, 5, 1, 15, 6), B(3, 0, 5, 4, 15, 6), B(1, 14, 0, 3, 15, 6), B(0, 14, 1, 1, 15, 5), B(3, 14, 1, 4, 15, 5)),
            [IndustryKind.Hopper] = Shape("hopper", 6, 6, B(0, 0, 0, 1, 8, 1), B(5, 0, 0, 6, 8, 1), B(0, 0, 5, 1, 8, 6), B(5, 0, 5, 6, 8, 6), B(1, 4, 0, 5, 8, 6), B(0, 4, 1, 1, 8, 5), B(5, 4, 1, 6, 8, 5)),
            [IndustryKind.TransferTower] = Shape("transfer-tower", 10, 10, B(1, 0, 1, 2, 14, 2), B(8, 0, 1, 9, 14, 2), B(1, 0, 8, 2, 14, 9), B(8, 0, 8, 9, 14, 9), B(0, 14, 0, 10, 24, 10)),
            [IndustryKind.TransferTower4] = Shape("transfer-tower-4way", 10, 10, B(1, 0, 1, 2, 14, 2), B(8, 0, 1, 9, 14, 2), B(1, 0, 8, 2, 14, 9), B(8, 0, 8, 9, 14, 9), B(0, 14, 0, 10, 24, 10)),
            [IndustryKind.Trestle] = Shape("conveyor-trestle", 2, 6, B(0, 0, 0, 2, 16, 2), B(0, 0, 4, 2, 16, 6), B(0, 15, 2, 2, 16, 4)),
            [IndustryKind.SlewingCrane] = Shape("slewing-crane", 10, 10, B(0, 0, 0, 10, 2, 10), B(1, 2, 1, 9, 4, 9), B(2, 4, 2, 8, 12, 8)),
            [IndustryKind.PortalCrane] = Shape("portal-crane", 18, 14, B(0, 0, 0, 2, 12, 4), B(16, 0, 0, 18, 12, 4), B(0, 0, 10, 2, 12, 14), B(16, 0, 10, 18, 12, 14), B(0, 12, 1, 18, 14, 13), B(6, 14, 4, 12, 16, 10)),
            [IndustryKind.YardGantry] = Shape("yard-gantry-parked", 30, 40, B(0, 0, 0, 2, 12, 2), B(28, 0, 0, 30, 12, 2), B(0, 0, 38, 2, 12, 40), B(28, 0, 38, 30, 12, 40), B(0, 12, 0, 30, 14, 40)),
            [IndustryKind.Tank12] = Shape("tank-farm-tank-12", 12, 12, B(0, 0, 0, 12, 13, 12)),
            [IndustryKind.BundWall] = Shape("bund-wall", 8, 1, B(0, 0, 0, 8, 2, 1)),
            [IndustryKind.FanUnit] = Shape("fan-unit", 3, 3, B(0, 0, 0, 3, 3, 3)),
            [IndustryKind.Transformer] = Shape("transformer", 4, 3, B(0, 0, 0, 4, 3, 3)),
            // D: view only, no voxel (the size is the view footprint)
            [IndustryKind.BridgeSpan] = Shape("pipe-bridge-truss-8", 8, 6),
            [IndustryKind.HeightGate] = Shape("height-gate-24", 26, 1),
            [IndustryKind.ValveCluster] = Shape("valve-cluster", 3, 2),
            [IndustryKind.Gallery] = Shape("conveyor-gallery", 4, 4),
            [IndustryKind.SlewingJib] = Shape("slewing-crane-jib", 9, 45),
            [IndustryKind.PortalJib] = Shape("portal-crane-jib", 7, 40),
            [IndustryKind.YardGantryBridge] = Shape("yard-gantry-bridge-parked", 30, 5),
            [IndustryKind.BottleRack] = Shape("bottle-rack", 2, 1),
            [IndustryKind.YardMast16] = Shape("yard-mast-16", 4, 2),
            [IndustryKind.YardMast20] = Shape("yard-mast-20", 4, 2),
        };

        public static Def Of(IndustryKind k) => table[k];
        public static IEnumerable<KeyValuePair<IndustryKind, Def>> All => table;

        /// <summary>A local box (x0, y0, z0, x1, y1, z1) of a W x D shape turned yaw quarter turns and set at (x, z) (the turned footprint's
        /// lower-left corner): Unity's Euler y 90 x yaw (yaw 1: local +x to world -z, local +z to world +x).</summary>
        public static int[] Turn(int[] b, int w, int d, int yaw, int x, int z)
        {
            int ax0 = b[0], ax1 = b[3], az0 = b[2], az1 = b[5], wx0, wx1, wz0, wz1;
            switch (yaw & 3)
            {
                case 0: wx0 = ax0; wx1 = ax1; wz0 = az0; wz1 = az1; break;
                case 1: wx0 = az0; wx1 = az1; wz0 = w - ax1; wz1 = w - ax0; break;
                case 2: wx0 = w - ax1; wx1 = w - ax0; wz0 = d - az1; wz1 = d - az0; break;
                default: wx0 = d - az1; wx1 = d - az0; wz0 = ax0; wz1 = ax1; break;
            }
            return new[] { x + wx0, b[1], z + wz0, x + wx1, b[4], z + wz1 };
        }
    }

    // The Foundry Belt's mid-scale industry pass (slice E, design/plans/2026-11-22-foundry-industry-e.md): the gas main R1, the pipe bridge
    // C1 and its height gates, the ore line (hopper, transfer towers T1 and T2, galleries, trestles), the scrap-yard and quay slewing cranes
    // K2 and K3, the quay portal crane K4, the tank farm F1 and the yard dressing P, plus a record of the Stop 5 gantry skin K1 (no voxel of
    // its own: Gen's legs and closed deck already are the parked gantry's voxels). Written after the ground pass (F2) on its own stream, so
    // every rect, mark, mission spot, structure piece, trench, dock and draw before it stays as it was (K2).
    // The truth rule: S (voxels) for everything at or under IndSolidMax and every top off a street; D (view only, no voxel) for galleries,
    // jibs, the bridge span, height gates and thin dressing. Nothing a body can stand on lies over the Convoy lane: every S piece keeps out of
    // the lane band plus IndLaneM, so the lane's columns are the same with E on and off. A piece that fails a keep-out is dropped (Dropped
    // says why), never moved into another zone. Integer maths and SplitMix64 draws only; every number is a DistrictProfile field.
    public static class FoundryIndustry
    {
        // The stream: the seed folded with its own constants (layout seed * 31 + 7, mission seed * 0x2545F491 + 0x5173, structure
        // seed * 0x3C6EF35F + 0x1B873593, ground seed * 0x2C1B3C6D + 0x297A2D39).
        public static Rng StreamFor(int seed) => new Rng(unchecked(seed * 0x5851F42D + 0x14057B7E));

        /// <summary>Diagnostics (tests): each dropped piece's group and the first keep-out it failed. Null in play.</summary>
        public static Action<string> Trace;

        public static void Build(FoundryLevel f, int seed)
        {
            var s = new S(f, seed);
            s.PlaceR1();
            s.PlaceC1();
            s.PlaceOreLine();
            s.PlaceK1();
            s.PlaceK2();
            s.PlaceK3();
            s.PlaceK4();
            s.PlaceTankFarm();
            f.IndustryDraws = s.Draws;
        }

        /// <summary>Every keep-out a slice E footprint stays off (plan s3), as rects: HousingKeep, the lane band + IndLaneM, the slag yard's
        /// disc, housing + IndHousingM, fillers + IndFillerM, F2's trench runs and docks + IndGroundM, the conveyor bridge and lip + IndBridgeM.
        /// The band (InBand), the mark rings and the perch rings are tested apart (KeptOff).</summary>
        public static List<Rect2> Keep(FoundryLevel f)
        {
            var p = f.Profile; var o = FoundryStructure.HousingKeep(f);
            foreach (var r in FoundryStructure.LaneBand(p)) o.Add(r.Grow(p.IndLaneM));
            foreach (var r in p.StopPlaza) o.Add(r.Grow(p.IndLaneM));   // a mech walks round every plaza's corners (K14)
            o.Add(FoundryGen.DiscSquare(p));
            foreach (var h in f.Housing) o.Add(h.Rect.Grow(p.IndHousingM));
            foreach (var x in f.Fillers) o.Add(x.Rect.Grow(p.IndFillerM));
            foreach (var t in f.Trenches) o.Add(TrenchRect(t).Grow(p.IndGroundM));
            foreach (var d in f.Docks) { o.Add(d.Rect.Grow(p.IndGroundM)); o.Add(d.Apron.Grow(p.IndGroundM)); }
            if (f.Bridge.Built) { o.Add(f.Bridge.Rect.Grow(p.IndBridgeM)); if (f.Bridge.Lip.W > 0) o.Add(f.Bridge.Lip.Grow(p.IndBridgeM)); }
            return o;
        }

        /// <summary>A trench run's two cut rows over its whole length (grates included).</summary>
        public static Rect2 TrenchRect(GroundTrenchRun t) => t.AlongX ? new Rect2(t.A0, t.Line - 1, t.A1, t.Line + 1) : new Rect2(t.Line - 1, t.A0, t.Line + 1, t.A1);

        /// <summary>Every point a piece keeps off, with its ring (x, z, ring metres, cell to cell): the Level marks and the mission spots on
        /// the ground or a roof (lift pockets, valves, Strike posts and ways in, stop posts and controls) IndMarkM; an ambush pocket its own
        /// cover ring, AmbushCoverR (its cover may stand that close; the leg 5 pocket in front of the north-row halls would otherwise leave
        /// the pipe bridge no corridor on a third of the seeds).</summary>
        public static List<int[]> Points(FoundryLevel f)
        {
            var p = f.Profile; int m = p.IndMarkM, am = p.AmbushCoverR; var o = new List<int[]>();
            foreach (var k in f.Level.Marks) o.Add(new[] { k.X, k.Z, k.Kind == MarkKind.Ambush ? am : m });
            var ms = f.Mission; if (ms == null) return o;
            if (ms.Ambush != null) foreach (var a in ms.Ambush) o.Add(new[] { a[2], a[4], am });
            if (ms.LiftPockets != null) foreach (var q in ms.LiftPockets) o.Add(new[] { q[0], q[2], m });
            if (ms.Valves != null) foreach (var q in ms.Valves) o.Add(new[] { q[0], q[2], m });
            if (ms.Strike != null)
                foreach (var st in ms.Strike)
                {
                    if (st.Posts != null) foreach (var q in st.Posts) o.Add(new[] { q[0], q[2], m });
                    if (st.Entry != null) o.Add(new[] { st.Entry[0], st.Entry[2], m });
                    if (st.AltEntry != null) o.Add(new[] { st.AltEntry[0], st.AltEntry[2], m });
                    if (st.Support != null) o.Add(new[] { st.Support[0], st.Support[2], m });
                }
            if (ms.Stops != null)
                foreach (var st in ms.Stops)
                {
                    if (st.Posts != null) foreach (var q in st.Posts) o.Add(new[] { q[0], q[2], m });
                    if (st.Controls != null) foreach (var q in st.Controls) o.Add(new[] { q[0], q[q.Length - 1], m });
                }
            return o;
        }

        /// <summary>The lines slice E keeps off (rule 3, K8): every skyline line, and every sight line from a Perch, SniperSpot or Turret
        /// mark whose sniper can reach its end: no longer (on the ground plane) than SightLaneR + ExtractR + DiscMargin. A branch B gantry's
        /// 400 m line to the terminal is out of every sniper's range and is not held open across the north street.</summary>
        public static List<long[]> HeldLines(FoundryLevel f)
        {
            var p = f.Profile; var o = FoundryStructure.SkyLines(f); long cap = (long)(p.SightLaneR + p.ExtractR + p.DiscMargin) * FoundryStructure.Fx;
            foreach (var ln in FoundryStructure.SightLines(f))
            {
                long dx = ln[3] - ln[0], dz = ln[5] - ln[2];
                if (dx * dx + dz * dz <= cap * cap) o.Add(ln);
            }
            return o;
        }

        /// <summary>The cells over a street, plaza, lane, rail or pad (K10: no D part under IndOverMin over them; no S cell at all).</summary>
        public static List<Rect2> Open(DistrictProfile p)
        {
            var o = new List<Rect2>();
            foreach (var st in p.Streets) o.Add(st.Area);
            o.AddRange(p.StopPlaza); o.AddRange(FoundryStructure.LaneBand(p)); o.AddRange(FoundryGen.RailBand(p));
            o.Add(p.InsertPad); o.Add(p.Depot); o.Add(p.Dock); o.Add(p.Pickup); o.Add(p.PodPad); o.Add(p.PodPadB);
            return o;
        }

        sealed class S
        {
            readonly FoundryLevel f; readonly DistrictProfile p; readonly VoxelGrid g; readonly int v;
            Rng R;   // never readonly: Rng is a mutable struct
            public int Draws;
            readonly List<Rect2> keep, open, fenceKeep = new List<Rect2>();
            readonly List<int[]> points, perches = new List<int[]>();
            readonly List<long[]> lines;

            public S(FoundryLevel f, int seed)
            {
                this.f = f; p = f.Profile; g = f.Level.Grid; v = (int)g.VoxPerM; R = StreamFor(seed);
                keep = Keep(f); open = Open(p); points = Points(f); lines = HeldLines(f);
                foreach (var x in f.Fillers) if (x.Kind == FillerKind.Fence) fenceKeep.Add(x.Rect.Grow(p.IndFillerM));
                foreach (var m in f.Level.Marks) if (m.Kind == MarkKind.Perch || m.Kind == MarkKind.SniperSpot) perches.Add(new[] { m.X, m.Z });
            }

            int Range(int lo, int hiIncl) { Draws++; return R.Range(lo, hiIncl + 1); }

            IndustryPiece Piece(IndustryKind k, string group, int x, int z, int yaw, int y = 0)
            {
                var sh = IndustryShapes.Of(k); bool turn = (yaw & 1) == 1;
                var pc = new IndustryPiece { Kind = k, Group = group, Yaw = yaw & 3, Solid = sh.Solid, Rect = new Rect2(x, z, x + (turn ? sh.D : sh.W), z + (turn ? sh.W : sh.D)) };
                foreach (var b in sh.Boxes) { var w = IndustryShapes.Turn(b, sh.W, sh.D, yaw, x, z); w[1] += y; w[4] += y; pc.Boxes.Add(w); }
                return pc;
            }

            // A D part's view volume (no voxel): its footprint from y0 to y1.
            static IndustryPiece View(IndustryKind k, string group, Rect2 r, int y0, int y1, int yaw = 0)
            {
                var pc = new IndustryPiece { Kind = k, Group = group, Rect = r, Yaw = yaw & 3 };
                pc.Boxes.Add(new[] { r.X0, y0, r.Z0, r.X1, y1, r.Z1 });
                return pc;
            }

            // The first keep-out a footprint fails, or null. S pieces also keep IndPerchM off every Perch and SniperSpot mark and off every
            // sight and skyline line; D parts only off the lines (rule 3) and, low over open ground, K10.
            string Why(IndustryPiece pc)
            {
                var r = pc.Rect;
                if (!r.Inside(p.L, p.D)) return "the map edge";
                if (!pc.Solid) return Lines(pc);
                foreach (var k in keep) if (k.Overlaps(r) && !(pc.OnFence && fenceKeep.Contains(k))) return "keep-out " + k;
                if (FoundryStructure.InBand(p, r)) return "the 63-90 m band";
                foreach (var q in points) if (r.Grow(q[2] - 1).Contains(q[0], q[1])) return $"a mark or spot at {q[0]},{q[1]}";   // its ring, cell to cell
                foreach (var q in perches) if (r.Grow(p.IndPerchM - 1).Contains(q[0], q[1])) return $"a perch at {q[0]},{q[1]}";
                foreach (var b in pc.Boxes)
                    for (int z = b[2]; z < b[5]; z++)
                        for (int x = b[0]; x < b[3]; x++)
                            for (int y = b[1]; y < b[4]; y++)
                                if (g.Get(x * v, 1 + y * v, z * v) != 0) return $"a solid cell at {x},{y},{z}";
                return Lines(pc);
            }

            string Lines(IndustryPiece pc)
            {
                foreach (var b in pc.Boxes)
                {
                    var br = new Rect2(b[0], b[2], b[3], b[5]);
                    if (!pc.Solid && b[1] < p.IndOverMin) foreach (var o in open) if (o.Overlaps(br)) return "a low D part over open ground (K10)";
                    foreach (var ln in lines) if (FoundryStructure.Crosses(ln, br, b[1], b[4])) return $"a sight or skyline line ({ln[0] / FoundryStructure.Fx},{ln[1] / FoundryStructure.Fx},{ln[2] / FoundryStructure.Fx} to {ln[3] / FoundryStructure.Fx},{ln[4] / FoundryStructure.Fx},{ln[5] / FoundryStructure.Fx})";
                }
                return null;
            }

            bool Drop(string group, string why) { Trace?.Invoke($"{group}: {why}"); f.IndustryDropped.Add($"{group}: {why}"); return false; }

            // Places every piece of a group or none: S boxes written in Ink, D parts recorded.
            bool Commit(string group, List<IndustryPiece> pieces, Func<IndustryKind, byte> ink)
            {
                foreach (var pc in pieces) { string why = Why(pc); if (why != null) return Drop(group, why); }
                foreach (var pc in pieces)
                {
                    if (pc.Solid && !pc.Skin)
                        foreach (var b in pc.Boxes) g.FillBox(b[0] * v, 1 + b[1] * v, b[2] * v, b[3] * v, 1 + b[4] * v, b[5] * v, ink(pc.Kind));
                    f.Industry.Add(pc);
                }
                return true;
            }

            static byte InkOf(IndustryKind k)
            {
                switch (k)
                {
                    case IndustryKind.Cradle: case IndustryKind.SlewingCrane: return Ink.Stone;
                    case IndustryKind.EndHousing: case IndustryKind.Transformer: case IndustryKind.FanUnit: return Ink.Slate;
                    case IndustryKind.PortalCrane: case IndustryKind.YardGantry: return Ink.Ochre;
                    case IndustryKind.BundWall: return Ink.Stone;
                    default: return Ink.Rust;
                }
            }

            static int[] Cell(int x, int y, int z) => new[] { x, y, z };

            // ---- R1: the gas main along the north edge, an end housing at each end, a cradle under every module, a bellows every 64 m
            public void PlaceR1()
            {
                var l = new List<IndustryPiece>(); int z = p.R1Z, mod = p.R1Module;
                var hw = IndustryShapes.Of(IndustryKind.EndHousing); int hz = Math.Min(z - hw.D / 2, p.D - hw.D);   // the housing stays on the map
                l.Add(Piece(IndustryKind.EndHousing, "R1", p.R1X0, hz, 0));
                int x0 = p.R1X0 + hw.W, x1 = p.R1X1 - hw.W, n = (x1 - x0) / mod;
                var pipe = IndustryShapes.Of(IndustryKind.GiantPipe); var cr = IndustryShapes.Of(IndustryKind.Cradle);
                for (int i = 0; i < n; i++)
                {
                    int mx = x0 + i * mod;
                    l.Add(Piece(i % p.R1BellowsEvery == p.R1BellowsEvery - 1 ? IndustryKind.Bellows : IndustryKind.GiantPipe, "R1", mx, z - pipe.D / 2, 0));
                    l.Add(Piece(IndustryKind.Cradle, "R1", mx + (mod - cr.W) / 2, z - cr.D / 2, 0));
                }
                l.Add(Piece(IndustryKind.EndHousing, "R1", x0 + n * mod, hz, 0));
                foreach (var e in new[] { l[0], l[l.Count - 1] })   // P: a valve cluster on the street side of each housing
                    l.Add(View(IndustryKind.ValveCluster, "P", new Rect2(e.Rect.X0 + 2, e.Rect.Z0 - 2, e.Rect.X0 + 5, e.Rect.Z0), 0, 3));
                Commit("R1", l, InkOf);
            }

            // ---- C1: the pipe bridge over the north street between the Stop 5 and Stop 6 plazas (towers S, span D), feeder racks south
            // to a north-row hall where they fit, two height gates on the street (D)
            public void PlaceC1()
            {
                var st = p.Streets[2].Area; var tw = IndustryShapes.Of(IndustryKind.BridgeTower);   // tower: 4 along the bridge (z), 6 across (x)
                var legal = new List<List<IndustryPiece>>(); string first = null;
                foreach (int sz1 in p.C1SouthZ1)
                    for (int x = p.C1Corridor[0]; x <= p.C1Corridor[1]; x += p.C1Corridor[2])
                    {
                        var l = Bridge(x, sz1, st, tw);
                        string why = null; foreach (var pc in l) { why = Why(pc); if (why != null) break; }
                        if (why == null) legal.Add(l); else { if (first == null) first = $"x {x}, south tower to z {sz1}: {why}"; Trace?.Invoke($"C1 try: x {x}, south tower to z {sz1}: {why}"); }
                    }
                if (legal.Count == 0) { Drop("C1", first ?? "no corridor"); return; }
                var pick = legal[Range(0, legal.Count - 1)];
                Commit("C1", pick, InkOf);
                // feeder racks: pipe-rack-3 bays south from the south tower while they fit (off every keep-out, onto a hall's north wall)
                var south = pick[0]; int fz = south.Rect.Z0;
                var rk = IndustryShapes.Of(IndustryKind.PipeRack3);
                for (int k = 0; k < 4; k++)
                {
                    var rack = Piece(IndustryKind.PipeRack3, "C1", south.Rect.X0, fz - rk.W, 1);
                    if (Why(rack) != null) break;
                    Commit("C1", new List<IndustryPiece> { rack }, InkOf);
                    fz -= rk.W;
                }
                // the height gates, 16-32 m off the bridge on the street (D: posts thin, beam underside 14)
                int cx = (south.Rect.X0 + south.Rect.X1) / 2, d = p.C1Truss * Range(p.C1GateLo / p.C1Truss, p.C1GateHi / p.C1Truss);
                var gw = IndustryShapes.Of(IndustryKind.HeightGate);
                foreach (var (gx, name) in new[] { (cx - d, "G1"), (cx + d, "G2") })
                {
                    var gate = View(IndustryKind.HeightGate, name, new Rect2(gx, st.CZ - gw.W / 2, gx + 1, st.CZ - gw.W / 2 + gw.W), p.IndSolidMax, p.IndSolidMax + 2, 1);
                    Commit(name, new List<IndustryPiece> { gate }, InkOf);
                }
            }

            List<IndustryPiece> Bridge(int x, int southZ1, Rect2 st, IndustryShapes.Def tw)
            {
                var a = Piece(IndustryKind.BridgeTower, "C1", x, southZ1 - tw.W, 1);
                var b = Piece(IndustryKind.BridgeTower, "C1", x, p.C1NorthZ0, 1); b.OnFence = true;   // it lands beside the cooling towers' fence and pipe (plan s2)
                var span = View(IndustryKind.BridgeSpan, "C1", new Rect2(x, southZ1, x + tw.D, p.C1NorthZ0), p.IndSolidMax, p.IndSolidMax + 5, 1);
                int top = a.Top - 1, cx = x + tw.D / 2;
                span.Holders.Add(Cell(cx, top, southZ1 - 1)); span.Holders.Add(Cell(cx, top, p.C1NorthZ0));
                // a transformer under each tower, so no mech fits between its legs and a hall, the fence or the street (K14: no walker-proof pocket)
                var ta = Piece(IndustryKind.Transformer, "C1", x + 1, southZ1 - tw.W, 0);
                var tb = Piece(IndustryKind.Transformer, "C1", x + 1, p.C1NorthZ0 + 1, 0); tb.OnFence = true;
                return new List<IndustryPiece> { a, b, span, ta, tb };
            }

            // ---- T1, T2: the ore line in the smelter yard (hopper, two transfer towers, two trestles S; two galleries D)
            public void PlaceOreLine()
            {
                int gy = p.OreGalleryY, gw = p.OreGalleryW, gh = 4;
                var l = new List<IndustryPiece>
                {
                    Piece(IndustryKind.Hopper, "T1", p.OreHopper.X0, p.OreHopper.Z0, 0),
                    Piece(IndustryKind.TransferTower, "T1", p.OreT1.X0, p.OreT1.Z0, 0),
                    Piece(IndustryKind.Trestle, "T1", p.OreTrestle1X, p.OreT1.CZ - 3, 0),
                    Piece(IndustryKind.TransferTower4, "T2", p.OreT2.X0, p.OreT2.Z0, 0),
                    Piece(IndustryKind.Trestle, "T2", p.OreT2.CX - 3, p.OreTrestle2Z, 1),
                };
                // P: a transformer row of 3 at T1's foot (south), two bottle racks and a 16 m yard mast (D)
                for (int i = 0; i < 3; i++) l.Add(Piece(IndustryKind.Transformer, "P", p.OreT1.X0 + 4 * i, p.OreT1.Z0 - 4, 0));   // one 12 m row, 1 m off T1's legs (no pocket behind it)
                l.Add(View(IndustryKind.BottleRack, "P", new Rect2(p.OreHopper.X0, p.OreT1.Z0 - 6, p.OreHopper.X0 + 2, p.OreT1.Z0 - 5), 0, 2));
                l.Add(View(IndustryKind.BottleRack, "P", new Rect2(p.OreHopper.X0 + 3, p.OreT1.Z0 - 6, p.OreHopper.X0 + 5, p.OreT1.Z0 - 5), 0, 2));
                l.Add(View(IndustryKind.YardMast16, "P", new Rect2(p.OreT2.X1 + 8, p.OreT2.Z0, p.OreT2.X1 + 12, p.OreT2.Z0 + 2), 0, 16));
                if (!Commit("T1", l, InkOf)) return;
                // the galleries: T1 east to T2 on its trestle; T2 south into the smelter's north wall (over site 2's compound above 16 m)
                var g1 = View(IndustryKind.Gallery, "T1", new Rect2(p.OreT1.X1, p.OreT1.CZ - gw / 2, p.OreT2.X0, p.OreT1.CZ - gw / 2 + gw), gy, gy + gh, 0);
                g1.Holders.Add(Cell(p.OreT1.X1 - 1, gy, p.OreT1.CZ)); g1.Holders.Add(Cell(p.OreT2.X0, gy, p.OreT2.CZ));
                var g2 = View(IndustryKind.Gallery, "T2", new Rect2(p.OreT2.CX - gw / 2, p.Smelter.Z1, p.OreT2.CX - gw / 2 + gw, p.OreT2.Z0), gy, gy + gh, 1);
                g2.Holders.Add(Cell(p.OreT2.CX, gy, p.OreT2.Z0)); g2.Holders.Add(Cell(p.OreT2.CX, gy, p.Smelter.Z1 - 1));
                Commit("T1", new List<IndustryPiece> { g1 }, InkOf);
                Commit("T2", new List<IndustryPiece> { g2 }, InkOf);
            }

            // ---- K1: the Stop 5 gantry skin over Gen's own legs and closed deck (no voxel), the bridge parked at the north end girder (D)
            public void PlaceK1()
            {
                int gl = p.GantryLeg, x0 = int.MaxValue, z0 = int.MaxValue;
                foreach (var leg in p.GantryLegs) { x0 = Math.Min(x0, leg[0]); z0 = Math.Min(z0, leg[1]); }
                var sk = Piece(IndustryKind.YardGantry, "K1", x0, z0, 0); sk.Skin = true;
                var bw = IndustryShapes.Of(IndustryKind.YardGantryBridge);
                var br = View(IndustryKind.YardGantryBridge, "K1", new Rect2(x0, sk.Rect.Z1 - gl - bw.D, x0 + bw.W, sk.Rect.Z1 - gl), p.DeckY, p.DeckY + 5, 0);
                br.Holders.Add(Cell(x0, p.DeckY - 1, sk.Rect.Z1 - 1)); br.Holders.Add(Cell(sk.Rect.X1 - 1, p.DeckY - 1, sk.Rect.Z1 - 1));
                f.Industry.Add(sk); f.Industry.Add(br);   // over voxels Gen wrote: nothing to keep off
            }

            // ---- K2: the scrap-yard slewing crane on the first free candidate the stream starts from; the jib parked on a legal heading
            public void PlaceK2()
            {
                int n = p.K2At.Length, start = Range(0, n - 1); string first = null;
                for (int k = 0; k < n; k++)
                {
                    var at = p.K2At[(start + k) % n];
                    var pl = Piece(IndustryKind.SlewingCrane, "K2", at[0], at[1], 0);
                    string why = Why(pl) ?? YardOff(pl.Rect);
                    if (why != null) { first = first ?? $"{at[0]},{at[1]}: {why}"; continue; }
                    var heads = new List<IndustryPiece>();
                    for (int h = 0; h < 4; h++) { var jib = Jib(IndustryKind.SlewingJib, "K2", pl, h, p.K2Jib, 9, 12, 20); if (JibOk(jib)) heads.Add(jib); }
                    if (heads.Count == 0) { first = first ?? $"{at[0]},{at[1]}: no jib heading"; continue; }
                    var j = heads[Range(0, heads.Count - 1)];
                    Commit("K2", new List<IndustryPiece> { pl, j }, InkOf);
                    return;
                }
                Drop("K2", first);
            }

            // K2's own keep-offs: the container stacks, the insertion pad and depot, the rail band.
            string YardOff(Rect2 r)
            {
                foreach (int[] zs in new[] { p.StackZ, p.FillerZ })
                    foreach (int sz in zs) foreach (int sx in p.StackX) if (new Rect2(sx, sz, sx + p.StackW, sz + p.StackD).Overlaps(r.Grow(p.K2StackM))) return "a container stack";
                if (p.InsertPad.Overlaps(r.Grow(p.K2PadM)) || p.Depot.Overlaps(r.Grow(p.K2PadM))) return "the insertion pad or depot";
                foreach (var rb in FoundryGen.RailBand(p)) if (rb.Overlaps(r.Grow(p.K2RailM))) return "the rail band";
                return null;
            }

            // A jib parked on heading h (0 east, 1 south, 2 west, 3 north), its sweep `reach` metres from the plinth's centre, `wide` across,
            // y0 to y1, held by the plinth's top cell.
            IndustryPiece Jib(IndustryKind k, string group, IndustryPiece plinth, int h, int reach, int wide, int y0, int y1)
            {
                var c = plinth.Rect; int cx = c.CX, cz = c.CZ, hw = wide / 2;
                Rect2 r;
                switch (h)
                {
                    case 0: r = new Rect2(cx, cz - hw, cx + reach, cz - hw + wide); break;
                    case 1: r = new Rect2(cx - hw, cz - reach, cx - hw + wide, cz); break;
                    case 2: r = new Rect2(cx - reach, cz - hw, cx, cz - hw + wide); break;
                    default: r = new Rect2(cx - hw, cz, cx - hw + wide, cz + reach); break;
                }
                r = new Rect2(Math.Max(0, r.X0), Math.Max(0, r.Z0), Math.Min(p.L, r.X1), Math.Min(p.D, r.Z1));   // the sweep past the map edge is over the water or the void: no keep-out there
                var j = View(k, group, r, y0, y1, h);
                j.Holders.Add(Cell(cx, plinth.Top - 1, cz));
                return j;
            }

            // A jib's sweep never over a pad, the depot, the lane band or a street (on the map), nor across a sight line.
            bool JibOk(IndustryPiece j)
            {
                var r = j.Rect;
                foreach (var o in new[] { p.InsertPad, p.Depot, p.PodPad, p.PodPadB, p.Pickup, p.Dock }) if (o.Overlaps(r)) return false;
                foreach (var o in FoundryStructure.LaneBand(p)) if (o.Overlaps(r)) return false;
                foreach (var st in p.Streets) if (st.Area.Overlaps(r)) return false;
                return Lines(j) == null;
            }

            // ---- K3: the quay slewing crane, jib parked east over the water
            public void PlaceK3()
            {
                var pl = Piece(IndustryKind.SlewingCrane, "K3", p.K3Plinth.X0, p.K3Plinth.Z0, 0);
                var j = Jib(IndustryKind.SlewingJib, "K3", pl, 0, p.K2Jib, 9, 12, 20);
                if (!JibOk(j)) { Drop("K3", "the jib's heading"); return; }
                Commit("K3", new List<IndustryPiece> { pl, j }, InkOf);
            }

            // ---- K4: the quay portal crane on its rails, the 12 m lane under the portal open; the jib (D) parked east
            public void PlaceK4()
            {
                var sh = IndustryShapes.Of(IndustryKind.PortalCrane);
                var pc = Piece(IndustryKind.PortalCrane, "K4", p.K4At[0] - sh.W / 2, p.K4At[1] - sh.D / 2, 0);
                var j = Jib(IndustryKind.PortalJib, "K4", pc, 0, 31, 7, 16, 30);
                if (!JibOk(j)) { Drop("K4", "the jib's heading"); return; }
                Commit("K4", new List<IndustryPiece> { pc, j }, InkOf);
            }

            // ---- F1: the quay tank farm: two 12 m tanks, a transformer pair and a fan unit in a ring of bund walls with an 8 m opening west,
            // every gap inside under a mech's 3 m (no walker-proof pocket, K14); the third transformer north of the ring; four bottle racks
            // and a 20 m yard mast (D)
            public void PlaceTankFarm()
            {
                var t = p.TankFarm; var l = new List<IndustryPiece>(); var bw = IndustryShapes.Of(IndustryKind.BundWall).W;
                for (int x = t.X0; x < t.X1; x += bw) { l.Add(Piece(IndustryKind.BundWall, "F1", Math.Min(x, t.X1 - bw), t.Z0, 0)); l.Add(Piece(IndustryKind.BundWall, "F1", Math.Min(x, t.X1 - bw), t.Z1 - 1, 0)); }
                int open0 = t.Z0 + 1 + bw, open1 = open0 + bw;   // the west opening: the second module
                for (int z = t.Z0 + 1; z < t.Z1 - 1; z += bw)
                {
                    int zz = Math.Min(z, t.Z1 - 1 - bw);
                    l.Add(Piece(IndustryKind.BundWall, "F1", t.X1 - 1, zz, 3));
                    if (zz + bw <= open0 || zz >= open1) l.Add(Piece(IndustryKind.BundWall, "F1", t.X0, zz, 3));
                }
                l.Add(Piece(IndustryKind.Tank12, "F1", t.X0 + 2, t.Z0 + 2, 0));            // a 1 m moat west, east and south, 2 m between the tanks
                l.Add(Piece(IndustryKind.Tank12, "F1", t.X0 + 2, t.Z0 + 16, 0));
                l.Add(Piece(IndustryKind.Transformer, "F1", t.X0 + 2, t.Z0 + 30, 0));       // 2 m on, then a 2 m strip to the north bund
                l.Add(Piece(IndustryKind.Transformer, "F1", t.X0 + 6, t.Z0 + 30, 0));
                l.Add(Piece(IndustryKind.FanUnit, "F1", t.X0 + 11, t.Z0 + 30, 0));
                l.Add(Piece(IndustryKind.Transformer, "F1", t.X0 + 2, t.Z1 + 1, 0));       // the row's third, outside the north bund
                for (int i = 0; i < 4; i++) l.Add(View(IndustryKind.BottleRack, "F1", new Rect2(t.X0 + 7 + 2 * i, t.Z1 + 1, t.X0 + 8 + 2 * i, t.Z1 + 3), 0, 2));
                l.Add(View(IndustryKind.YardMast20, "F1", new Rect2(t.X0 + 1, t.Z1 - 3, t.X0 + 5, t.Z1 - 1), 0, 20));
                Commit("F1", l, InkOf);
            }
        }
    }
}
