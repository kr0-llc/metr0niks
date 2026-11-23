using System;
using System.Collections.Generic;

namespace Hardlight.Gen
{
    // What slice G places (design/plans/2026-11-23-foundry-war-works-g.md s2): the war works told in parts. S kinds write voxels, D kinds are
    // view only (no voxel), the cut is the assembly alcove carved out of the first east hall.
    public enum WorksKind : byte
    {
        ThighCradle, ShinCradle, ForearmCradle, PlateRack,                      // W1, W2 parts yards (ASSET-098)
        AlcoveCut, AlcoveFrame, AlcoveSpine, LineTrack,                         // W3 the first east hall's open front
        TestStand, StandBraces, BlastWall, WreckTarget, Fence,                  // W4 the test yard
        TankCar, Flatcar, FlatcarThigh, TorsoCar, BufferStop, SidingTrack, Turnout,   // W5 the siding
        RunwayLeg, Runway, RunwayLoad,                                          // W6 the section gantry
        Transformer, Beacon, GateLamp,                                          // W9 the power link; State lamps (the Ministry's works: GovRed)
    }

    // One placed piece (slice G). Group: the plan's row (W1 .. W6, W9). Id: the kit piece it draws (a works-pieces.json id, or a placeholder
    // id the r2 asks will fill). Rect: its footprint (metres). Yaw: quarter turns (as IndustryPiece). Boxes: the voxels it wrote (S), its view
    // volume (D) or the voxels it removed (Cut), world metres x0, y0, z0, x1, y1, z1 with y 0 the first metre over the street. Holders: the
    // cells a D part hangs from; when one falls, the view hides the part. Tag is what a fixed-map bake writes as a kitPieces entry (M6).
    public sealed class WorksPiece
    {
        public WorksKind Kind; public string Group, Id; public Rect2 Rect; public int Yaw; public bool Solid, Cut, Placeholder;
        public int Yard = -1;   // W1, W2: the index of the yard rect it stands in (its group's list), else -1
        public readonly List<int[]> Boxes = new List<int[]>();
        public readonly List<int[]> Holders = new List<int[]>();
        public string Tag => Cut ? "cut" : Solid ? "solid" : "view";
        public int Top { get { int t = 0; foreach (var b in Boxes) t = Math.Max(t, b[4]); return t; } }
        public int Bottom { get { int t = int.MaxValue; foreach (var b in Boxes) t = Math.Min(t, b[1]); return Boxes.Count == 0 ? 0 : t; } }
    }

    // The voxel shapes of slice G's S pieces, as cells from the shape's lower-left corner (x along the piece, z across, y 0 the first metre over
    // the street). Shape(...) rows are the pieces jsons' own voxel boxes (works-pieces.json, props-pieces.json); tests/hardlight/works-shapes-check.mjs
    // compares them (npm test), so keep the "Shape(" lines one a line. Placeholder(...) rows have no canon json yet (the r2 asks of plan s5:
    // flatcar, torso tarp, test stand r2, stage-1 frame boxes, wreck target, blast wall, runway leg, buffer stop): code-built boxes in role colours.
    public static class WorksShapes
    {
        public struct Def { public string Id; public int W, D; public int[][] Boxes; public bool Solid, Placeholder; }
        static int[] B(int x0, int y0, int z0, int x1, int y1, int z1) => new[] { x0, y0, z0, x1, y1, z1 };
        static Def Shape(string id, int w, int d, params int[][] boxes) => new Def { Id = id, W = w, D = d, Boxes = boxes, Solid = boxes.Length > 0 };
        static Def Placeholder(string id, int w, int d, params int[][] boxes) => new Def { Id = id, W = w, D = d, Boxes = boxes, Solid = boxes.Length > 0, Placeholder = true };

        static readonly Dictionary<WorksKind, Def> table = new Dictionary<WorksKind, Def>
        {
            [WorksKind.ThighCradle] = Shape("limb-cradle-thigh", 14, 8, B(0, 1, 0, 14, 7, 8), B(5, 0, 0, 7, 4, 8), B(9, 0, 0, 11, 4, 8)),
            [WorksKind.ShinCradle] = Shape("limb-cradle-shin", 12, 8, B(0, 1, 0, 12, 7, 8), B(3, 0, 0, 5, 4, 8), B(7, 0, 0, 9, 4, 8)),
            [WorksKind.ForearmCradle] = Shape("limb-cradle-forearm", 9, 7, B(0, 1, 0, 9, 6, 7), B(2, 0, 0, 4, 3, 7), B(6, 0, 0, 8, 3, 7)),
            [WorksKind.PlateRack] = Shape("plate-rack", 8, 4, B(0, 0, 0, 8, 4, 4), B(0, 4, 1, 8, 6, 3)),
            [WorksKind.Transformer] = Shape("transformer", 4, 3, B(0, 0, 0, 4, 3, 3)),
            [WorksKind.TankCar] = Shape("tank-car", 16, 3, B(0, 0, 0, 16, 4, 3)),
            // placeholders (r2 asks): feet, shins, knees, thighs and pelvis to 14 (the frame faces -z out of the alcove at yaw 2)
            [WorksKind.AlcoveFrame] = Placeholder("war-machine-stage-1-play", 14, 8, B(0, 0, 0, 4, 2, 8), B(10, 0, 0, 14, 2, 8), B(1, 2, 3, 3, 9, 5), B(11, 2, 3, 13, 9, 5), B(0, 9, 2, 4, 11, 6), B(10, 9, 2, 14, 11, 6), B(1, 11, 3, 3, 12, 5), B(11, 11, 3, 13, 12, 5), B(0, 12, 2, 14, 14, 6)),
            [WorksKind.TestStand] = Placeholder("test-stand-r2", 20, 20, B(0, 0, 0, 2, 15, 2), B(18, 0, 0, 20, 15, 2), B(0, 0, 18, 2, 15, 20), B(18, 0, 18, 20, 15, 20), B(0, 7, 0, 20, 8, 20), B(0, 15, 0, 20, 16, 20)),
            [WorksKind.BlastWall] = Placeholder("blast-wall", 8, 1, B(0, 0, 0, 8, 4, 1)),
            [WorksKind.WreckTarget] = Placeholder("wreck-target", 5, 4, B(0, 0, 0, 5, 4, 4), B(1, 4, 1, 4, 6, 3)),
            [WorksKind.Flatcar] = Placeholder("flatcar", 16, 4, B(0, 0, 0, 16, 3, 4)),
            [WorksKind.FlatcarThigh] = Placeholder("flatcar-thigh", 16, 4, B(0, 0, 0, 16, 3, 4), B(1, 3, 0, 15, 7, 4)),
            [WorksKind.TorsoCar] = Placeholder("flatcar-torso-tarp", 16, 8, B(0, 0, 2, 16, 3, 6), B(3, 3, 0, 13, 11, 8)),
            [WorksKind.BufferStop] = Placeholder("buffer-stop", 1, 4, B(0, 0, 0, 1, 2, 4)),
            [WorksKind.RunwayLeg] = Placeholder("section-runway-leg", 2, 2, B(0, 0, 0, 2, 30, 2)),
            // D: view only, no voxel (the size is the view footprint)
            [WorksKind.AlcoveSpine] = Placeholder("war-machine-stage-1-spine", 6, 4),
            [WorksKind.LineTrack] = Placeholder("line-track", 4, 20),
            [WorksKind.StandBraces] = Placeholder("test-stand-r2-braces", 20, 20),
            [WorksKind.Fence] = Placeholder("yard-fence", 8, 1),
            [WorksKind.SidingTrack] = Placeholder("siding-track", 16, 3),
            [WorksKind.Turnout] = Placeholder("siding-turnout", 16, 3),
            [WorksKind.Runway] = Placeholder("section-runway", 8, 20),
            [WorksKind.RunwayLoad] = Placeholder("section-runway-bridge-hook", 20, 6),
            [WorksKind.Beacon] = Placeholder("beacon", 1, 1),
            [WorksKind.GateLamp] = Placeholder("gate-lamp", 1, 1),
        };

        public static Def Of(WorksKind k) => table[k];
        public static IEnumerable<KeyValuePair<WorksKind, Def>> All => table;
    }

    // The Foundry Belt's war works (slice G, design/plans/2026-11-23-foundry-war-works-g.md): parts yards of limbs on cradles and plate racks
    // (W1 by the plate store, W2 up to three on the east quarter), the first east hall's open front with a stage-1 frame (W3, a cut), the test
    // yard and stand (W4), a siding of 2 tank cars and 2 flatcars (W5), the section gantry from the second east hall (or two north legs) over the
    // Convoy dock at 30 m (W6, D), and the power link's transformer rows (W9). Written after the industry pass (E) on its own stream, so every
    // rect, mark, spot, piece and draw before it stays as it was. Sites come from the Step 0 free-cell scan (seeds 1-60 and 4242 against every
    // keep-out): the test yard and siding the plan put on the rail spur's band moved to the quay corner and the strip south of the spur.
    // The truth rule (E's): S for everything at or under IndSolidMax and every top off a street; D for the runway, its load, the stand's braces,
    // the fence, tracks and lamps. Nothing walkable lies over the Convoy lane: every S piece keeps out of the lane band + IndLaneM and Convoy 1b's
    // keep-outs, so ConvoyLevel's columns are the same with G on and off. A piece that fails a keep-out is dropped (WorksDropped says why), never
    // moved into another zone. Integer maths and SplitMix64 draws only; every number is a DistrictProfile field.
    public static class FoundryWorks
    {
        // The stream: the seed folded with its own constants (layout seed * 31 + 7, mission seed * 0x2545F491 + 0x5173, structure
        // seed * 0x3C6EF35F + 0x1B873593, ground seed * 0x2C1B3C6D + 0x297A2D39, industry seed * 0x5851F42D + 0x14057B7E).
        public static Rng StreamFor(int seed) => new Rng(unchecked(seed * 0x27D4EB2F + 0x165667B1));

        /// <summary>Diagnostics (tests): each dropped piece's group and the first keep-out it failed. Null in play.</summary>
        public static Action<string> Trace;

        public static void Build(FoundryLevel f, int seed)
        {
            var s = new S(f, seed);
            s.PlaceSiding();
            s.PlaceRunway();
            s.PlaceTestYard();
            s.PlaceAlcove();
            s.PlacePowerRow();
            s.PlaceYards("W1", f.Profile.WorksYardA, f.Profile.WorksYardA.Length);
            s.PlaceYardB();
            f.WorksDraws = s.Draws;
        }

        /// <summary>Every keep-out a slice G S footprint stays off (plan s3): slice E's list (FoundryIndustry.Keep), E's footprints +
        /// WorksIndM, and Convoy 1b's: the walled Dock + WorksConvoyM, both gates' approach (WorksGateM either side of the truck's z), the
        /// crane deck + WorksDeckM, the quay gate plaza + WorksConvoyM, every Convoy control spot + WorksConvoyM (the quay gate console,
        /// checkpoint 2's ring, the furnace console), the quay berth and the dock's quay mouth, the furnace bay and the dock walls + WorksConvoyM,
        /// every cover block + WorksIndM.</summary>
        public static List<Rect2> Keep(FoundryLevel f)
        {
            var p = f.Profile; var o = FoundryIndustry.Keep(f);
            foreach (var pc in f.Industry) o.Add(pc.Rect.Grow(p.WorksIndM));
            o.Add(p.Dock.Grow(p.WorksConvoyM));
            int last = p.TruckAt.Length - 1, gz = p.TruckAt[last][1];
            foreach (int gx in new[] { p.Dock.X0, p.Dock.X1 }) o.Add(new Rect2(gx - p.WorksGateM, gz - p.WorksGateM, gx + p.WorksGateM, gz + p.WorksGateM));
            if (f.DeckSpot != null) o.Add(new Rect2(f.DeckSpot[0] - p.DeckHalfX, f.DeckSpot[2] - p.DeckHalfZ, f.DeckSpot[0] + p.DeckHalfX, f.DeckSpot[2] + p.DeckHalfZ).Grow(p.WorksDeckM));
            for (int i = 0; i < p.StopKinds.Length; i++)
            {
                if (p.StopKinds[i] == StopKind.QuayGate) o.Add(p.StopPlaza[i].Grow(p.WorksConvoyM));
                foreach (var c in p.ControlAt[i]) o.Add(new Rect2(c[0], c[1], c[0] + 1, c[1] + 1).Grow(p.WorksConvoyM + (c.Length > 2 ? c[2] : 0)));
            }
            o.Add(p.QuayBerth); o.Add(p.DockQuayMouth);
            foreach (var b in f.ConvoyBoxes) o.Add(new Rect2(b[0], b[2], b[0] + b[3], b[2] + b[5]).Grow(b[6] == ConvoyLevel.CoverParts ? p.WorksIndM : p.WorksConvoyM));
            return o;
        }

        /// <summary>The 8 m and 12 m chunk cells District cuts a set of voxels into (HlTune.StreetBand, StreetChunk, UpperChunk mirrored in
        /// the profile; Gen cannot see Sim): what a yard can feed Bandwidth with when it breaks.</summary>
        public static HashSet<long> Chunks(DistrictProfile p, IEnumerable<WorksPiece> pieces)
        {
            var o = new HashSet<long>();
            foreach (var pc in pieces)
            {
                if (!pc.Solid) continue;
                foreach (var b in pc.Boxes)
                    for (int y = b[1]; y < b[4]; y++)
                        for (int z = b[2]; z < b[5]; z++)
                            for (int x = b[0]; x < b[3]; x++)
                            {
                                int gy = 1 + y; bool street = gy <= p.WorksStreetBand; int s = street ? p.WorksStreetChunk : p.WorksUpperChunk;
                                int by = street ? 0 : 1 + (gy - p.WorksStreetBand - 1) / s;
                                o.Add(((long)(x / s) * 1000 + by) * 1000 + z / s + (street ? 0 : 1L << 40));
                            }
            }
            return o;
        }

        /// <summary>D kinds that lie flush on the ground (tracks): paint in the view, so K10's low-overhead rule does not apply to them.</summary>
        public static bool Flush(WorksKind k) => k == WorksKind.LineTrack || k == WorksKind.SidingTrack || k == WorksKind.Turnout;

        sealed class S
        {
            readonly FoundryLevel f; readonly DistrictProfile p; readonly VoxelGrid g; readonly int v;
            Rng R;   // never readonly: Rng is a mutable struct
            public int Draws;
            readonly List<Rect2> keep, open;
            readonly List<int[]> points, perches = new List<int[]>();
            readonly List<long[]> lines;

            public S(FoundryLevel f, int seed)
            {
                this.f = f; p = f.Profile; g = f.Level.Grid; v = (int)g.VoxPerM; R = StreamFor(seed);
                keep = Keep(f); open = FoundryIndustry.Open(p); points = FoundryIndustry.Points(f); lines = FoundryIndustry.HeldLines(f);
                foreach (var m in f.Level.Marks) if (m.Kind == MarkKind.Perch || m.Kind == MarkKind.SniperSpot) perches.Add(new[] { m.X, m.Z });
            }

            int Range(int lo, int hiIncl) { Draws++; return R.Range(lo, hiIncl + 1); }

            WorksPiece Piece(WorksKind k, string group, int x, int z, int yaw, int y = 0)
            {
                var sh = WorksShapes.Of(k); bool turn = (yaw & 1) == 1;
                var pc = new WorksPiece { Kind = k, Group = group, Id = sh.Id, Yaw = yaw & 3, Solid = sh.Solid, Placeholder = sh.Placeholder, Rect = new Rect2(x, z, x + (turn ? sh.D : sh.W), z + (turn ? sh.W : sh.D)) };
                foreach (var b in sh.Boxes) { var w = IndustryShapes.Turn(b, sh.W, sh.D, yaw, x, z); w[1] += y; w[4] += y; pc.Boxes.Add(w); }
                return pc;
            }

            // A D part's view volume (no voxel): its footprint from y0 to y1.
            static WorksPiece View(WorksKind k, string group, Rect2 r, int y0, int y1, int yaw = 0)
            {
                var sh = WorksShapes.Of(k);
                var pc = new WorksPiece { Kind = k, Group = group, Id = sh.Id, Rect = r, Yaw = yaw & 3, Placeholder = sh.Placeholder };
                pc.Boxes.Add(new[] { r.X0, y0, r.Z0, r.X1, y1, r.Z1 });
                return pc;
            }

            // The first keep-out a footprint fails, or null (slice E's Why with G's keep-outs). S pieces keep off every keep-out, the band,
            // the mark rings, IndPerchM off every Perch and SniperSpot mark, every solid cell, and every held line; D parts only off the
            // lines (rule 3) and, low over open ground, K10 (flush tracks apart).
            string Why(WorksPiece pc)
            {
                var r = pc.Rect;
                if (!r.Inside(p.L, p.D)) return "the map edge";
                if (!pc.Solid) return Lines(pc);
                foreach (var k in keep) if (k.Overlaps(r)) return "keep-out " + k;
                if (FoundryStructure.InBand(p, r)) return "the 63-90 m band";
                foreach (var q in points) if (r.Grow(q[2] - 1).Contains(q[0], q[1])) return $"a mark or spot at {q[0]},{q[1]}";
                foreach (var q in perches) if (r.Grow(p.IndPerchM - 1).Contains(q[0], q[1])) return $"a perch at {q[0]},{q[1]}";
                foreach (var b in pc.Boxes)
                    for (int z = b[2]; z < b[5]; z++)
                        for (int x = b[0]; x < b[3]; x++)
                            for (int y = b[1]; y < b[4]; y++)
                                if (g.Get(x * v, 1 + y * v, z * v) != 0) return $"a solid cell at {x},{y},{z}";
                return Lines(pc);
            }

            string Lines(WorksPiece pc)
            {
                if (Flush(pc.Kind)) return null;   // paint on the ground: under every line
                foreach (var b in pc.Boxes)
                {
                    var br = new Rect2(b[0], b[2], b[3], b[5]);
                    if (!pc.Solid && b[1] < p.IndOverMin) foreach (var o in open) if (o.Overlaps(br)) return $"{pc.Kind} box {br} y {b[1]}: a low D part over open ground {o} (K10)";
                    foreach (var ln in lines) if (FoundryStructure.Crosses(ln, br, b[1], b[4])) return $"{pc.Kind} box {br} y {b[1]}-{b[4]}: a sight or skyline line ({ln[0] / FoundryStructure.Fx},{ln[1] / FoundryStructure.Fx},{ln[2] / FoundryStructure.Fx} to {ln[3] / FoundryStructure.Fx},{ln[4] / FoundryStructure.Fx},{ln[5] / FoundryStructure.Fx})";
                }
                return null;
            }

            bool Drop(string group, string why) { Trace?.Invoke($"{group}: {why}"); f.WorksDropped.Add($"{group}: {why}"); return false; }

            // Places every piece of a group or none: S boxes written in their ink, cuts cleared, D parts recorded.
            bool Commit(string group, List<WorksPiece> pieces)
            {
                foreach (var pc in pieces) { if (pc.Cut) continue; string why = Why(pc); if (why != null) return Drop(group, why); }
                foreach (var pc in pieces) Write(pc);
                return true;
            }

            void Write(WorksPiece pc)
            {
                if (pc.Solid || pc.Cut)
                    foreach (var b in pc.Boxes) g.FillBox(b[0] * v, 1 + b[1] * v, b[2] * v, b[3] * v, 1 + b[4] * v, b[5] * v, pc.Cut ? (byte)0 : InkOf(pc.Kind));
                f.Works.Add(pc);
            }

            static byte InkOf(WorksKind k)
            {
                switch (k)
                {
                    case WorksKind.ThighCradle: case WorksKind.ShinCradle: case WorksKind.ForearmCradle: case WorksKind.AlcoveFrame: return Ink.Slate;   // machine parts: Gunmetal-light (Slate)
                    case WorksKind.PlateRack: case WorksKind.Transformer: return Ink.Slate;
                    case WorksKind.TestStand: return Ink.Slate;
                    case WorksKind.BlastWall: case WorksKind.BufferStop: return Ink.Stone;
                    case WorksKind.RunwayLeg: return Ink.Ochre;
                    default: return Ink.Rust;   // cars, wrecks
                }
            }

            static int[] Cell(int x, int y, int z) => new[] { x, y, z };

            // ---- W5: the siding south of the spur (2 tank cars, a flatcar with a thigh, a flatcar with a tarped torso) between buffer stops,
            // joined to the spur by a turnout at its west end (flush D). All or none.
            public void PlaceSiding()
            {
                int x = p.SidingX0, zc = p.SidingZ, gap = p.SidingGap; var l = new List<WorksPiece>();
                int x0 = x;
                WorksPiece Car(WorksKind k) { var sh = WorksShapes.Of(k); var pc = Piece(k, "W5", x, zc - sh.D / 2, 0); x += sh.W + gap; return pc; }
                var bs = WorksShapes.Of(WorksKind.BufferStop);
                l.Add(Piece(WorksKind.BufferStop, "W5", x, zc - bs.D / 2, 0)); x += bs.W + gap;
                l.Add(Car(WorksKind.TankCar)); l.Add(Car(WorksKind.TankCar)); l.Add(Car(WorksKind.FlatcarThigh)); l.Add(Car(WorksKind.TorsoCar));
                l.Add(Piece(WorksKind.BufferStop, "W5", x, zc - bs.D / 2, 0)); x += bs.W;
                l.Add(View(WorksKind.SidingTrack, "W5", new Rect2(x0, zc - 2, x, zc + 2), 0, 0));
                l.Add(View(WorksKind.Turnout, "W5", new Rect2(p.TurnoutAt[0], zc - 2, x0, p.TurnoutAt[1]), 0, 0));
                Commit("W5", l);
            }

            // ---- W6: the section gantry: two S legs south of the dock, the runway (D) at RunwayY north over the Convoy dock to the second east
            // hall's south wall (no gantry when that hall is not built: legs north of the dock stood in the perches' sight lines), a bridge with a hung section parked over the south
            // end (D, its underside RunwayLoadY or more). The runway over the dock is the plan's one named exception.
            public void PlaceRunway()
            {
                int x0 = p.RunwayX[0], x1 = p.RunwayX[1], sz = p.RunwaySouthZ, y = p.RunwayY;
                var lw = WorksShapes.Of(WorksKind.RunwayLeg); var l = new List<WorksPiece>();
                var la = Piece(WorksKind.RunwayLeg, "W6", x0, sz, 0); var lb = Piece(WorksKind.RunwayLeg, "W6", x1 - lw.W, sz, 0);
                l.Add(la); l.Add(lb);
                int top = la.Top - 1; var holders = new List<int[]> { Cell(x0, top, sz), Cell(x1 - 1, top, sz) };
                int hall = f.Halls.FindIndex(h => h.Equals(p.EastHalls[1]));
                if (hall < 0) { Drop("W6", "no second east hall (its runway hangs from that hall's south wall)"); return; }
                var h = f.Halls[hall]; int nz = h.Z0, hy = Math.Min(y, TopOf(h.CX, h.CZ)) - 1;
                holders.Add(Cell(Math.Max(x0, h.X0), hy, h.Z0)); holders.Add(Cell(Math.Min(x1, h.X1) - 1, hy, h.Z0));
                var rw = View(WorksKind.Runway, "W6", new Rect2(x0, sz, x1, nz), y, y + 2, 1);
                rw.Holders.AddRange(holders);
                var load = View(WorksKind.RunwayLoad, "W6", new Rect2(x0, sz + lw.D, x1, sz + lw.D + WorksShapes.Of(WorksKind.RunwayLoad).D), p.RunwayLoadY, y, 0);
                load.Holders.Add(holders[0]); load.Holders.Add(holders[1]);
                l.Add(rw); l.Add(load);
                Commit("W6", l);
            }

            // The highest solid cell's Box y + 1 in a column (a hall's roof).
            int TopOf(int x, int z) { for (int yy = g.H - 1; yy >= 1; yy--) if (g.Get(x * v, yy, z * v) != 0) return (yy - 1) / v + 1; return 0; }

            // ---- W4: the test yard on the quay corner: the stand (legs and decks at 8 and 16 S, braces D above), blast walls (S), 3 to 5
            // wreck targets (S) from a fixed list, a 1.2 m fence (D) with a west gate and its two State lamps, a transformer row (W9) and beacon.
            public void PlaceTestYard()
            {
                var ty = p.TestYard; var l = new List<WorksPiece>();
                var st = Piece(WorksKind.TestStand, "W4", p.StandAt[0], p.StandAt[1], 0); l.Add(st);
                var sw = WorksShapes.Of(WorksKind.TestStand);
                var br = View(WorksKind.StandBraces, "W4", st.Rect, 16, p.StandBraceTop, 0);
                foreach (var (dx, dz) in new[] { (0, 0), (sw.W - 1, 0), (0, sw.D - 1), (sw.W - 1, sw.D - 1) }) br.Holders.Add(Cell(st.Rect.X0 + dx, 15, st.Rect.Z0 + dz));
                l.Add(br);
                foreach (var w in p.BlastWallAt) l.Add(Piece(WorksKind.BlastWall, "W4", w[0], w[1], w[2]));
                if (!Commit("W4", l)) return;
                // wrecks: n of the candidates from a drawn start, each on its own (a candidate that fails is dropped and logged)
                int n = Range(p.WreckLo, p.WreckHi), c = p.WreckAt.Length, s0 = Range(0, c - 1);
                for (int k = 0; k < n && k < c; k++) { var w = p.WreckAt[(s0 + k) % c]; Commit("W4", new List<WorksPiece> { Piece(WorksKind.WreckTarget, "W4", w[0], w[1], 0) }); }
                // the fence: south, east-free (the water), north, and the west side with a gate between GateZ0 and GateZ1
                var fl = new List<WorksPiece>
                {
                    View(WorksKind.Fence, "W4", new Rect2(ty.X0, ty.Z0, ty.X1, ty.Z0 + 1), 0, 2),
                    View(WorksKind.Fence, "W4", new Rect2(ty.X0, ty.Z1 - 1, ty.X1, ty.Z1), 0, 2, 0),
                    View(WorksKind.Fence, "W4", new Rect2(ty.X0, ty.Z0, ty.X0 + 1, p.TestGate[0]), 0, 2, 1),
                    View(WorksKind.Fence, "W4", new Rect2(ty.X0, p.TestGate[1], ty.X0 + 1, ty.Z1), 0, 2, 1),
                    View(WorksKind.GateLamp, "W4", new Rect2(ty.X0, p.TestGate[0] - 1, ty.X0 + 1, p.TestGate[0]), 0, 4),
                    View(WorksKind.GateLamp, "W4", new Rect2(ty.X0, p.TestGate[1], ty.X0 + 1, p.TestGate[1] + 1), 0, 4),
                };
                Commit("W4", fl);
                Row("W9", p.TestYardRow);
            }

            // ---- W9: a transformer row of 3 (S) with a State beacon (D) on its first unit
            void Row(string group, int[] at)
            {
                var l = new List<WorksPiece>(); var tw = WorksShapes.Of(WorksKind.Transformer); int yaw = at[2], step = tw.W;
                for (int i = 0; i < 3; i++) l.Add(Piece(WorksKind.Transformer, group, at[0] + ((yaw & 1) == 0 ? step * i : 0), at[1] + ((yaw & 1) == 1 ? step * i : 0), yaw));
                var r0 = l[0].Rect; var bc = View(WorksKind.Beacon, group, new Rect2(r0.X0, r0.Z0, r0.X0 + 1, r0.Z0 + 1), 3, 4);
                bc.Holders.Add(Cell(r0.X0, 2, r0.Z0)); l.Add(bc);
                Commit(group, l);
            }

            public void PlacePowerRow() => Row("W9", p.HallRow);

            // ---- W3: the first east hall's open front: an AlcoveW x AlcoveD x AlcoveH alcove cut in its south face (the mouth open its whole
            // width), a line track on its floor (flush D), the stage-1 frame AlcoveFrameIn back from the mouth (S to 14, out of the quay gate
            // plaza's keep-out), its spine above (D, hung from the alcove's ceiling) and two State lamps at the mouth.
            public void PlaceAlcove()
            {
                int hall = f.Halls.FindIndex(h => h.Equals(p.EastHalls[0]));
                if (hall < 0) { Drop("W3", "no first east hall"); return; }
                var h = f.Halls[hall]; int cx = h.CX, w = p.AlcoveW, d = p.AlcoveD, ah = p.AlcoveH;
                if (TopOf(cx, h.Z0 + d / 2) < ah + p.AlcoveRoofMin) { Drop("W3", "the hall is too low for the alcove"); return; }
                var cut = new WorksPiece { Kind = WorksKind.AlcoveCut, Group = "W3", Id = "alcove-cut", Rect = new Rect2(cx - w / 2, h.Z0, cx - w / 2 + w, h.Z0 + d), Cut = true };
                cut.Boxes.Add(new[] { cut.Rect.X0, 0, cut.Rect.Z0, cut.Rect.X1, ah, cut.Rect.Z1 });
                Write(cut);   // the cut first: the frame stands in the air it leaves
                var fw = WorksShapes.Of(WorksKind.AlcoveFrame); int fz = h.Z0 + p.AlcoveFrameIn;
                var fr = Piece(WorksKind.AlcoveFrame, "W3", cx - fw.W / 2, fz, 2);
                var sp = View(WorksKind.AlcoveSpine, "W3", new Rect2(cx - 3, fz + 2, cx + 3, fz + 6), fr.Top, p.AlcoveSpineTop, 2);   // under the cut's ceiling: the perch lines the cut opens pass over it
                sp.Holders.Add(Cell(cx, ah, fz + 4));
                var tr = View(WorksKind.LineTrack, "W3", new Rect2(cx - 2, h.Z0, cx + 2, h.Z0 + d), 0, 0, 1);
                var la = View(WorksKind.GateLamp, "W3", new Rect2(cut.Rect.X0 - 1, h.Z0, cut.Rect.X0, h.Z0 + 1), ah - 2, ah);
                var lb = View(WorksKind.GateLamp, "W3", new Rect2(cut.Rect.X1, h.Z0, cut.Rect.X1 + 1, h.Z0 + 1), ah - 2, ah);
                la.Holders.Add(Cell(cut.Rect.X0 - 1, ah - 1, h.Z0)); lb.Holders.Add(Cell(cut.Rect.X1, ah - 1, h.Z0));
                if (!Commit("W3", new List<WorksPiece> { fr, tr, la, lb })) return;   // the alcove stays open when the frame is dropped
                Commit("W3 spine", new List<WorksPiece> { sp });   // on its own: where the cut opens a perch's line to the lane, the spine is left out
            }

            // ---- W1, W2: parts yards. Rows along the rect's long side, WorksRowD deep, WorksAisle apart; along a row pieces drawn from the
            // limb and rack list, WorksGap apart (too narrow for a mech: no pocket); each piece on its own (one that fails leaves its slot
            // empty, a walker's width); a yard stops at WorksYardChunkMax chunk cells (Bandwidth: a yard is a farm candidate).
            public void PlaceYardB()
            {
                var legal = new List<Rect2>();
                foreach (var r in p.WorksYardB) { string why = Free(r); if (why == null) legal.Add(r); else Trace?.Invoke($"W2 yard {r}: {why}"); }
                var pick = new List<Rect2>();
                while (legal.Count > 0 && pick.Count < p.WorksYardBMax) { int i = Range(0, legal.Count - 1); pick.Add(legal[i]); legal.RemoveAt(i); }
                PlaceYards("W2", pick.ToArray(), pick.Count);
            }

            // A yard rect is usable when no solid stands in it from 1 m up (the ground's own paint apart).
            string Free(Rect2 r)
            {
                if (!r.Inside(p.L, p.D)) return "the map edge";
                for (int z = r.Z0; z < r.Z1; z++) for (int x = r.X0; x < r.X1; x++) for (int y = 1; y <= p.IndSolidMax; y++) if (g.Get(x * v, 1 + y * v, z * v) != 0) return $"a solid cell at {x},{y},{z}";
                return null;
            }

            static readonly WorksKind[] YardKinds = { WorksKind.ThighCradle, WorksKind.ShinCradle, WorksKind.ForearmCradle, WorksKind.PlateRack };

            public void PlaceYards(string group, Rect2[] yards, int n)
            {
                for (int yi = 0; yi < n; yi++)
                {
                    var r = yards[yi]; bool alongX = r.W >= r.D; int len0 = alongX ? r.X0 : r.Z0, len1 = alongX ? r.X1 : r.Z1, a0 = alongX ? r.Z0 : r.X0, a1 = alongX ? r.Z1 : r.X1;
                    var mine = new List<WorksPiece>();
                    for (int row = a0; row + p.WorksRowD <= a1; row += p.WorksRowD + p.WorksAisle)
                        for (int u = len0; u < len1;)
                        {
                            var k = YardKinds[Range(0, YardKinds.Length - 1)]; var sh = WorksShapes.Of(k);
                            if (u + sh.W > len1) break;
                            // a row on the yard's far side keeps a shallow piece (rack, forearm) against that side, so the strip it leaves
                            // opens on the aisle a walker uses, never against the edge or whatever stands past it (K14)
                            int across = row + (row + p.WorksRowD + p.WorksAisle + p.WorksRowD > a1 && row > a0 ? p.WorksRowD - sh.D : 0);
                            var pc = alongX ? Piece(k, group, u, across, 0) : Piece(k, group, across, u, 1); pc.Yard = yi;
                            mine.Add(pc);
                            string why = Why(pc);
                            if (why == null && Chunks(p, mine).Count > p.WorksYardChunkMax) why = $"the yard's {p.WorksYardChunkMax} chunk cells";
                            mine.Remove(pc);
                            if (why != null) { Trace?.Invoke($"{group} {k} at {pc.Rect}: {why}"); u += sh.W + p.WorksGap; continue; }   // a yard slot skipped (not a group dropped): the gap it leaves is a walker's width or more, never a mech-only pocket
                            Write(pc); mine.Add(pc); u += sh.W + p.WorksGap;
                        }
                }
            }
        }
    }
}
