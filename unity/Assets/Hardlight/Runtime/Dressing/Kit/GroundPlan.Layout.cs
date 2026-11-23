using System;
using System.Collections.Generic;
using Hardlight.Gen;

namespace Hardlight.Runtime.Dressing
{
    // GroundPlan's marks (slice F1): the rail track and its curves, the lane and street lines, bay numbers at the hall doors, the wall
    // trenches, hazard edges, stains near their causes, the raised pieces; and the map texture's bytes.
    public static partial class GroundPlan
    {
        static bool Yardish(GroundZone z) => z == GroundZone.WorksYard || z == GroundZone.FurnaceApron || z == GroundZone.PlantEdge || z == GroundZone.Assembly || z == GroundZone.StateApron;

        static void AddStrip(GroundPlanResult res, int cx, int cz, GroundStrip s)
        {
            if (!res.In(cx, cz)) return;
            ref var c = ref res.At(cx, cz);
            if (c.Zone == GroundZone.Water) return;
            if (c.S0.Kind == GroundStripKind.None) c.S0 = s; else if (c.S1.Kind == GroundStripKind.None) c.S1 = s;
        }

        static void AddStraight(GroundPlanResult res, GroundStrip s, float half)
        {
            bool ax = s.Kind == GroundStripKind.AlongX;
            int a0 = (int)Math.Floor(s.Lo / Cell), a1 = (int)Math.Floor((s.Hi - 1e-3f) / Cell);
            int b0 = (int)Math.Floor((s.Line - half) / Cell), b1 = (int)Math.Floor((s.Line + half) / Cell);
            for (int a = a0; a <= a1; a++) for (int b = b0; b <= b1; b++) AddStrip(res, ax ? a : b, ax ? b : a, s);
        }

        // ---- the rail spur (s12): one track on the sim's centreline, a 6 m curve at each corner, ending at the quay buffer
        static void Rails(FoundryLevel f, GroundPlanResult res, int seed)
        {
            var q = f.Profile.Rail; int n = q.Length;
            for (int i = 0; i + 1 < n; i++)
            {
                int[] a = q[i], b = q[i + 1];
                bool ax = a[1] == b[1];
                float lo = ax ? Math.Min(a[0], b[0]) : Math.Min(a[1], b[1]), hi = ax ? Math.Max(a[0], b[0]) : Math.Max(a[1], b[1]);
                // a corner shortens the leg by the curve's radius at that end; the last leg stops at the buffer's face
                int dirA = ax ? Math.Sign(b[0] - a[0]) : Math.Sign(b[1] - a[1]);
                if (i > 0) { if (dirA > 0) lo += RailR; else hi -= RailR; }
                if (i + 2 < n) { if (dirA > 0) hi -= RailR; else lo += RailR; }
                else { if (dirA > 0) hi -= f.Profile.RailBufferH; else lo += f.Profile.RailBufferH; }
                var s = new GroundStrip { Kind = ax ? GroundStripKind.AlongX : GroundStripKind.AlongZ, Line = ax ? a[1] : a[0], Lo = Math.Max(0, lo), Hi = Math.Min(ax ? f.Profile.L : f.Profile.D, hi) };
                res.Rails.Add(s); AddStraight(res, s, RailHalf);
            }
            for (int i = 1; i + 1 < n; i++)
            {
                int[] a = q[i - 1], v = q[i], b = q[i + 1];
                int dix = Math.Sign(v[0] - a[0]), diz = Math.Sign(v[1] - a[1]), dox = Math.Sign(b[0] - v[0]), doz = Math.Sign(b[1] - v[1]);
                float cxw = v[0] - dix * RailR + dox * RailR, czw = v[1] - diz * RailR + doz * RailR;
                int sx = Math.Sign(dix - dox), sz = Math.Sign(diz - doz);
                int quad = sx > 0 ? (sz > 0 ? 0 : 3) : (sz > 0 ? 1 : 2);
                var s = new GroundStrip { Kind = GroundStripKind.Arc, Cx = cxw, Cz = czw, R = RailR, Quad = quad };
                res.Rails.Add(s);
                float ext = RailR + RailHalf;
                float x0 = sx > 0 ? cxw : cxw - ext, x1 = sx > 0 ? cxw + ext : cxw, z0 = sz > 0 ? czw : czw - ext, z1 = sz > 0 ? czw + ext : czw;
                for (int cz = (int)Math.Floor(z0 / Cell); cz <= (int)Math.Floor((z1 - 1e-3f) / Cell); cz++)
                    for (int cx = (int)Math.Floor(x0 / Cell); cx <= (int)Math.Floor((x1 - 1e-3f) / Cell); cx++) AddStrip(res, cx, cz, s);
            }
        }

        /// A rail strip's two end points on its centreline (world x, z): a straight's Lo and Hi, a curve's tangent points.
        public static void Ends(in GroundStrip s, out float ax, out float az, out float bx, out float bz)
        {
            if (s.Kind == GroundStripKind.AlongX) { ax = s.Lo; az = s.Line; bx = s.Hi; bz = s.Line; return; }
            if (s.Kind == GroundStripKind.AlongZ) { ax = s.Line; az = s.Lo; bx = s.Line; bz = s.Hi; return; }
            float sx = s.Quad == 0 || s.Quad == 3 ? 1 : -1, sz = s.Quad <= 1 ? 1 : -1;
            ax = s.Cx + sx * s.R; az = s.Cz; bx = s.Cx; bz = s.Cz + sz * s.R;
        }

        // ---- lane lines: the Convoy truck lane's two edge lines (the only road paint), then a line inside each kerb of the other streets.
        // The bay-line overlay draws its walk line 1 m in from a cell edge, so a line lands on 8k + 1 or 8k + 7, the one nearest the target.
        static void LineAt(float t, out int cellAcross, out byte rotSide, bool alongX)
        {
            int k = (int)Math.Round((t - 1f) / Cell); float lowPos = k * Cell + 1f;           // line 1 m above an edge: in the cell above it
            int k2 = (int)Math.Round((t + 1f) / Cell); float highPos = k2 * Cell - 1f;      // line 1 m below an edge: in the cell below it
            if (Math.Abs(lowPos - t) <= Math.Abs(highPos - t)) { cellAcross = k; rotSide = alongX ? RotFacing(South) : RotFacing(West); }
            else { cellAcross = k2 - 1; rotSide = alongX ? RotFacing(North) : RotFacing(East); }
        }

        static void PaintLine(GroundPlanResult res, bool alongX, float t, float lo, float hi, Func<GroundCell, bool> ok)
        {
            LineAt(t, out int b, out byte rot, alongX);
            for (int a = (int)Math.Ceiling(lo / Cell); a < (int)Math.Floor(hi / Cell); a++)
            {
                int cx = alongX ? a : b, cz = alongX ? b : a;
                if (!res.In(cx, cz)) continue;
                ref var c = ref res.At(cx, cz);
                if (!Paintable(c) || c.Overlay != GroundOverlay.None || !ok(c)) continue;
                Overlay(ref c, GroundOverlay.BayLine, rot, 0);
            }
        }

        static void Lines(FoundryLevel f, GroundPlanResult res, List<Rect2> lane)
        {
            var p = f.Profile; float hw = p.TruckLaneW / 2f;
            foreach (var route in new[] { p.ConvoyRoute, FoundryGen.BranchB(p) })
                for (int k = 0; k + 1 < route.Length; k++)
                {
                    int[] a = route[k], b = route[k + 1];
                    bool ax = a[1] == b[1];
                    float c = ax ? a[1] : a[0], lo = Math.Min(ax ? a[0] : a[1], ax ? b[0] : b[1]) + p.FilletR, hi = Math.Max(ax ? a[0] : a[1], ax ? b[0] : b[1]) - p.FilletR;
                    PaintLine(res, ax, c - hw, lo, hi, cell => cell.Zone == GroundZone.Convoy);
                    PaintLine(res, ax, c + hw, lo, hi, cell => cell.Zone == GroundZone.Convoy);
                }
            foreach (var s in p.Streets)
            {
                if (s.Width < 24) continue;
                var r = s.Area;
                float lo = s.AlongX ? r.X0 : r.Z0, hi = s.AlongX ? r.X1 : r.Z1;
                foreach (float t in new[] { (s.AlongX ? r.Z0 : r.X0) + 1f, (s.AlongX ? r.Z1 : r.X1) - 1f })
                    PaintLine(res, s.AlongX, t, lo, hi, cell => cell.Zone == GroundZone.Street);
            }
            // a line never runs through a junction: drop the line in a cell another street crosses
            for (int cz = 0; cz < res.D; cz++)
                for (int cx = 0; cx < res.W; cx++)
                {
                    ref var c = ref res.At(cx, cz);
                    if (c.Overlay != GroundOverlay.BayLine || c.Zone != GroundZone.Street) continue;
                    int n = 0; var cr = new Rect2(cx * Cell, cz * Cell, cx * Cell + Cell, cz * Cell + Cell);
                    foreach (var s in p.Streets) if (s.Area.Overlaps(cr)) n++;
                    if (n > 1) c.Overlay = GroundOverlay.None;
                }
        }

        // ---- the doors (from the kit's plan; F1b): a two-digit bay number painted before each loading door of a hall, the shed or the
        // smelter, 2.4 x 6 m glyphs (4 m where the apron is too shallow) on a soot-dark panel, its bottom toward the approach; numbers count up
        // from 01 within a zone. The number is placed in world metres (not on the 8 m lattice, which cut F1's numbers in half at the wall) and
        // drawn as a strip of every cell it covers. Bay corners either side come after the trenches (BayCorners), on cells a trench left free.
        public struct Door { public int Building, Face; public float Cx, Cz; public int Ox, Oz, Ax, Az, W; }

        /// The kit buildings a floor dresses like a works hall: wall trenches along their faces, numbers at their loading doors.
        public static bool HallLike(KitBuilding k) => k == KitBuilding.Hall || k == KitBuilding.Shed || k == KitBuilding.Smelter;

        public static List<Door> DoorsOf(KitPlanResult kit)
        {
            var o = new List<Door>();
            if (kit == null) return o;
            foreach (var it in kit.Instances)
            {
                if (it.Piece != KitCatalog.BayLoadingDoor && it.Piece != KitCatalog.BayLoadingDoor4) continue;
                if (it.Zone != KitZone.Base || it.Face < 0 || it.Face >= KitPlan.Roof || !HallLike(it.Kind)) continue;
                int fa = it.Face;
                o.Add(new Door { Building = it.Building, Face = fa, W = it.W, Ax = KitPlan.AlongX[fa], Az = KitPlan.AlongZ[fa], Ox = KitPlan.OutX[fa], Oz = KitPlan.OutZ[fa],
                    Cx = it.X + KitPlan.AlongX[fa] * it.W * 0.5f, Cz = it.Z + KitPlan.AlongZ[fa] * it.W * 0.5f });
            }
            return o;
        }

        static int SideOf(int ox, int oz) => ox > 0 ? East : ox < 0 ? West : oz > 0 ? North : South;

        /// A numeral's glyph box before a door at glyph height h: two 0.4 h glyphs side by side along the wall, NumeralIn off the wall face.
        public static void NumeralRect(in Door d, float h, out float x0, out float z0, out float x1, out float z1, out float cx, out float cz)
        {
            float w = 0.8f * h, mid = NumeralIn + h * 0.5f;
            cx = d.Cx + d.Ox * mid; cz = d.Cz + d.Oz * mid;
            float hx = d.Ox != 0 ? h * 0.5f : w * 0.5f, hz = d.Ox != 0 ? w * 0.5f : h * 0.5f;
            x0 = cx - hx; x1 = cx + hx; z0 = cz - hz; z1 = cz + hz;
        }

        // the panel (glyph box plus the pad) lies on open street floor in yard cells only, clear of gameplay marks, overlays and other strips
        static bool NumeralFits(FoundryLevel f, GroundPlanResult res, float x0, float z0, float x1, float z1)
        {
            var g = f.Level.Grid; float m = NumeralPad;
            for (float z = z0 - m + 0.25f; z < z1 + m; z += 0.5f)
                for (float x = x0 - m + 0.25f; x < x1 + m; x += 0.5f)
                {
                    int ix = (int)Math.Floor(x), iz = (int)Math.Floor(z);
                    if (ix < 0 || iz < 0 || ix >= g.W || iz >= g.D) return false;
                    if (g.Get(ix, 1, iz) != 0 || g.Get(ix, 0, iz) != Hardlight.Gen.Ink.Street) return false;
                    var c = res.At(ix / Cell, iz / Cell);
                    if (!Yardish(c.Zone) || c.Clear || c.Overlay != GroundOverlay.None || c.S1.Kind != GroundStripKind.None) return false;
                    if (c.S0.Kind != GroundStripKind.None && c.S0.Kind != GroundStripKind.Numeral) return false;
                }
            foreach (var n in res.Numerals)   // two doors close together: the second number never overlaps the first
                if (x0 - m < n.X1 + m && n.X0 - m < x1 + m && z0 - m < n.Z1 + m && n.Z0 - m < z1 + m) return false;
            return true;
        }

        static void Doors(FoundryLevel f, GroundPlanResult res, KitPlanResult kit, int seed)
        {
            var count = new Dictionary<GroundZone, int>();
            foreach (var d in DoorsOf(kit))
            {
                res.Doors++;
                float x0 = 0, z0 = 0, x1 = 0, z1 = 0, cx = 0, cz = 0, h = 0;
                foreach (float hh in new[] { NumeralH, NumeralHSmall })
                {
                    NumeralRect(d, hh, out x0, out z0, out x1, out z1, out cx, out cz);
                    if (NumeralFits(f, res, x0, z0, x1, z1)) { h = hh; break; }
                }
                if (h == 0) continue;
                var zone = res.At((int)Math.Floor(cx) / Cell, (int)Math.Floor(cz) / Cell).Zone;
                count.TryGetValue(zone, out int k); k++; if (k > 99) continue; count[zone] = k;
                byte rot = RotFacing(SideOf(d.Ox, d.Oz));
                res.Numerals.Add(new GroundNumeral { X0 = x0, Z0 = z0, X1 = x1, Z1 = z1, Cx = cx, Cz = cz, H = h, Rot = rot, Num = (byte)k, Building = d.Building, Zone = zone });
                res.Numbers++;
                var s = new GroundStrip { Kind = GroundStripKind.Numeral, Cx = cx, Cz = cz, R = h, Quad = rot, Num = (byte)k };
                float m = NumeralPad;
                for (int bz = (int)Math.Floor((z0 - m) / Cell); bz <= (int)Math.Floor((z1 + m - 1e-3f) / Cell); bz++)
                    for (int bx = (int)Math.Floor((x0 - m) / Cell); bx <= (int)Math.Floor((x1 + m - 1e-3f) / Cell); bx++)
                        AddStrip(res, bx, bz, s);
            }
        }

        // bay corners (the ramp box's two L marks) along the wall either side of each number, on a free yard cell only (a trench wins)
        static void BayCorners(GroundPlanResult res, int seed)
        {
            foreach (var n in res.Numerals)
            {
                bool alongX = n.Rot == RotFacing(North) || n.Rot == RotFacing(South);
                foreach (int s in new[] { -1, 1 })
                {
                    float px = n.Cx + (alongX ? s * (n.X1 - n.X0) * 0.5f + s * 4.5f : 0f), pz = n.Cz + (alongX ? 0f : s * (n.Z1 - n.Z0) * 0.5f + s * 4.5f);
                    int nx = (int)Math.Floor(px / Cell), nz = (int)Math.Floor(pz / Cell);
                    if (!res.In(nx, nz)) continue;
                    ref var o = ref res.At(nx, nz);
                    if (!Paintable(o) || !Yardish(o.Zone) || o.Overlay != GroundOverlay.None) continue;
                    Overlay(ref o, GroundOverlay.BayLine, (byte)(H(nx, nz, 7, seed) & 3), 1);
                }
            }
        }

        // ---- wall trenches: a 2 m grated trench 4 m off each face of a hall, the shed and the smelter (F1b: the works-yard and apron buildings
        // the poses look along), broken before each numbered door and at anything in the way; every run is closed by a trench-end housing at
        // both ends (never an open end), with a pump stub beside one of them on a long run
        static bool NearNumeral(GroundPlanResult res, float x, float z)
        {
            float m = NumeralPad + NumeralClear;
            foreach (var n in res.Numerals) if (x > n.X0 - m && x < n.X1 + m && z > n.Z0 - m && z < n.Z1 + m) return true;
            return false;
        }

        static bool TrenchOk(FoundryLevel f, GroundPlanResult res, float x, float z)
        {
            var g = f.Level.Grid; int ix = (int)Math.Floor(x), iz = (int)Math.Floor(z);
            if (ix < 0 || iz < 0 || ix >= g.W || iz >= g.D) return false;
            if (g.Get(ix, 1, iz) != 0 || g.Get(ix, 0, iz) != Hardlight.Gen.Ink.Street) return false;
            int cx = ix / Cell, cz = iz / Cell; var c = res.At(cx, cz);
            if (!Yardish(c.Zone) || c.Clear || c.Overlay != GroundOverlay.None || c.S1.Kind != GroundStripKind.None) return false;
            if (c.S0.Kind == GroundStripKind.Numeral) return !NearNumeral(res, x, z);
            return c.S0.Kind == GroundStripKind.None || c.S0.Trench;
        }

        /// The building rects that take wall trenches: the kit's halls, shed and smelter (or FoundryLevel.Halls with no kit plan).
        public static List<Rect2> TrenchFaces(FoundryLevel f, KitPlanResult kit)
        {
            var o = new List<Rect2>();
            if (kit == null) { o.AddRange(f.Halls); return o; }
            foreach (var b in kit.Buildings) if (HallLike(b.Kind)) o.Add(b.Rect);
            return o;
        }

        static void Trenches(FoundryLevel f, GroundPlanResult res, KitPlanResult kit, int seed)
        {
            var rects = TrenchFaces(f, kit);
            for (int hi = 0; hi < rects.Count; hi++)
            {
                var r = rects[hi];
                for (int face = 0; face < 4; face++)
                {
                    bool ax = face == KitPlan.North || face == KitPlan.South;
                    float line = face == KitPlan.North ? r.Z1 + TrenchOff : face == KitPlan.South ? r.Z0 - TrenchOff : face == KitPlan.East ? r.X1 + TrenchOff : r.X0 - TrenchOff;
                    int a0 = (ax ? r.X0 : r.Z0) + 2, a1 = (ax ? r.X1 : r.Z1) - 2;
                    int run0 = -1;
                    for (int a = a0; a <= a1; a++)
                    {
                        bool ok = a < a1;
                        for (int k = -2; k <= 2 && ok; k++)
                        {
                            float across = line + k * 0.65f;
                            ok = TrenchOk(f, res, ax ? a + 0.5f : across, ax ? across : a + 0.5f);
                        }
                        if (ok) { if (run0 < 0) run0 = a; continue; }
                        if (run0 >= 0 && a - run0 >= TrenchMin) AddTrench(res, ax, line, run0, a, hi);
                        run0 = -1;
                    }
                }
            }
        }

        static void AddTrench(GroundPlanResult res, bool ax, float line, float a0, float a1, int hall)
        {
            res.Trenches.Add(new GroundTrench { AlongX = ax, Line = line, A0 = a0, A1 = a1, Hall = hall });
            var s = new GroundStrip { Kind = ax ? GroundStripKind.AlongX : GroundStripKind.AlongZ, Trench = true, Line = line, Lo = a0 + TrenchEndLen, Hi = a1 - TrenchEndLen };
            AddStraight(res, s, TrenchHalf);
            // the housings close both ends, their +x face (where the trench leaves) toward the run; a pump stub beside the low end
            if (ax)
            {
                res.Pieces.Add(new GroundPiece { Kind = GroundPieceKind.TrenchEnd, Name = PieceName(GroundPieceKind.TrenchEnd), X = a0, Z = line - 1.2f, Quarter = 0 });
                res.Pieces.Add(new GroundPiece { Kind = GroundPieceKind.TrenchEnd, Name = PieceName(GroundPieceKind.TrenchEnd), X = a1, Z = line + 1.2f, Quarter = 2 });
                if (a1 - a0 >= PumpRunMin) res.Pieces.Add(new GroundPiece { Kind = GroundPieceKind.PumpStub, Name = PieceName(GroundPieceKind.PumpStub), X = a0 + 0.2f, Z = line + TrenchHalf + 0.25f, Quarter = 0 });
            }
            else
            {
                res.Pieces.Add(new GroundPiece { Kind = GroundPieceKind.TrenchEnd, Name = PieceName(GroundPieceKind.TrenchEnd), X = line + 1.2f, Z = a0, Quarter = 3 });
                res.Pieces.Add(new GroundPiece { Kind = GroundPieceKind.TrenchEnd, Name = PieceName(GroundPieceKind.TrenchEnd), X = line - 1.2f, Z = a1, Quarter = 1 });
                if (a1 - a0 >= PumpRunMin) res.Pieces.Add(new GroundPiece { Kind = GroundPieceKind.PumpStub, Name = PieceName(GroundPieceKind.PumpStub), X = line + TrenchHalf + 0.25f, Z = a0 + 0.2f, Quarter = 0 });
            }
        }
        public const int PumpRunMin = 20;          // F1b: a pump stub only on a run this long (more, shorter runs; the pieces stay sparing)
        public const float TrenchEndLen = 1.2f;   // the trench-end housing's length along the run (ASSET-094 trench-end, 1.2 x 0.95 x 2.4)

        // ---- hazard edges: the street either side of a rail crossing (facing the track) and the State's own ground round its rects (GovRed)
        static void Hazards(FoundryLevel f, GroundPlanResult res)
        {
            for (int cz = 0; cz < res.D; cz++)
                for (int cx = 0; cx < res.W; cx++)
                {
                    var c = res.At(cx, cz);
                    if (c.S0.Kind == GroundStripKind.None || c.S0.Trench || (c.Zone != GroundZone.Street && c.Zone != GroundZone.Convoy)) continue;
                    bool alongZ = c.S0.Kind == GroundStripKind.AlongZ;
                    foreach (int s in new[] { -1, 1 })
                    {
                        int nx = alongZ ? cx + s : cx, nz = alongZ ? cz : cz + s;
                        if (!res.In(nx, nz)) continue;
                        ref var o = ref res.At(nx, nz);
                        if (!Paintable(o) || o.Overlay != GroundOverlay.None || (o.Zone != GroundZone.Street && o.Zone != GroundZone.Convoy)) continue;
                        int side = alongZ ? (s > 0 ? West : East) : (s > 0 ? South : North);
                        Overlay(ref o, GroundOverlay.Hazard, RotFacing(side), 0);
                    }
                }
            foreach (var sr in f.StateRects)
            {
                var r = sr.Grow(2);
                for (int cz = Math.Max(0, r.Z0 / Cell - 1); cz <= Math.Min(res.D - 1, r.Z1 / Cell + 1); cz++)
                    for (int cx = Math.Max(0, r.X0 / Cell - 1); cx <= Math.Min(res.W - 1, r.X1 / Cell + 1); cx++)
                    {
                        ref var o = ref res.At(cx, cz);
                        var cr = new Rect2(cx * Cell, cz * Cell, cx * Cell + Cell, cz * Cell + Cell);
                        if (cr.Overlaps(sr) || !cr.Overlaps(r)) continue;   // the cell beside the State rect, not under it
                        if (!Paintable(o) || !Yardish(o.Zone) || o.Overlay != GroundOverlay.None) continue;
                        int side = cr.X1 <= sr.X0 ? East : cr.X0 >= sr.X1 ? West : cr.Z1 <= sr.Z0 ? North : South;
                        Overlay(ref o, GroundOverlay.Hazard, RotFacing(side), 0); o.Gov = true;
                    }
            }
        }

        // ---- stains: most next to a cause (a door, the track, a trench, a drain, a kerb, the truck's spot), a few in the open; per zone coverage
        static bool Roadish(GroundZone z) => z == GroundZone.Street || z == GroundZone.Convoy;

        public static bool NearCause(GroundPlanResult res, FoundryLevel f, int cx, int cz)
        {
            // a kerb (F1b, the zones paper's list): a street or lane cell beside a yard, or any cell at a wall foot
            var self = res.At(cx, cz);
            if (self.DropJoints != 0) return true;
            if (Roadish(self.Zone))
                for (int s = 0; s < 4; s++)
                {
                    int nx = cx + (s == 0 ? 1 : s == 1 ? -1 : 0), nz = cz + (s == 2 ? 1 : s == 3 ? -1 : 0);
                    if (res.In(nx, nz) && !Roadish(res.At(nx, nz).Zone) && res.At(nx, nz).Zone != GroundZone.Water) return true;
                }
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = cx + dx, nz = cz + dz;
                    if (!res.In(nx, nz)) continue;
                    var o = res.At(nx, nz);
                    if (o.S0.Kind != GroundStripKind.None || o.Base == Drain || o.Base == Hatch) return true;
                    if (o.Overlay == GroundOverlay.Hazard && !o.Gov) return true;
                }
            foreach (var t in f.Profile.TruckAt)
            {
                float x = cx * Cell + 4f - t[0], z = cz * Cell + 4f - t[1];
                if (x * x + z * z < 20f * 20f) return true;
            }
            return false;
        }

        static void Stains(FoundryLevel f, GroundPlanResult res, int seed)
        {
            for (int cz = 0; cz < res.D; cz++)
                for (int cx = 0; cx < res.W; cx++)
                {
                    ref var c = ref res.At(cx, cz);
                    if (c.Clear || c.Overlay != GroundOverlay.None || c.Zone == GroundZone.Water || c.Zone == GroundZone.None) continue;
                    int pct = StainPct(c.Zone);
                    bool near = NearCause(res, f, cx, cz);
                    uint h = H(cx, cz, 11, seed);
                    int roll = (int)(h % 1000);
                    if (roll >= (near ? pct * 16 : pct * 2)) continue;   // per mille: near a cause 1.6 x the zone's share, in the open a fifth
                    byte kind = c.Zone switch
                    {
                        GroundZone.Street or GroundZone.Convoy or GroundZone.Housing => (byte)(((h >> 12) & 1) == 0 ? 2 : 0),   // tyre or oil
                        GroundZone.PlantEdge or GroundZone.FurnaceApron => (byte)1,                                               // rust
                        GroundZone.Quay => (byte)(((h >> 12) & 1) == 0 ? 3 : 1),                                                  // puddle or rust
                        _ => (byte)0,                                                                                              // oil
                    };
                    Overlay(ref c, GroundOverlay.Stain, (byte)((h >> 14) & 3), (byte)(kind | (((h >> 16) & 3) << 2)));
                }
        }

        // ---- raised pieces (ASSET-094, view only, no collider; DistrictView merges them into the kit's chunk meshes on set F)
        public static string PieceName(GroundPieceKind k) => k switch
        {
            GroundPieceKind.Plinth => "plinth-4x4", GroundPieceKind.Bollard => "bollard", GroundPieceKind.PumpStub => "pump-stub",
            GroundPieceKind.TrenchEnd => "trench-end", _ => "buffer-stop",
        };
        /// Each piece's footprint (x along, z across, in its own frame) and height (ground-pieces.json).
        public static void PieceSize(GroundPieceKind k, out float w, out float d, out float h)
        {
            switch (k)
            {
                case GroundPieceKind.Plinth: w = 4f; d = 4f; h = 0.3f; break;
                case GroundPieceKind.Bollard: w = 0.6f; d = 0.6f; h = 1.05f; break;
                case GroundPieceKind.PumpStub: w = 0.8f; d = 1.2f; h = 1.1f; break;
                case GroundPieceKind.TrenchEnd: w = 1.2f; d = 2.4f; h = 0.95f; break;
                default: w = 2.6f; d = 1.2f; h = 0.95f; break;
            }
        }
        public static readonly int[] QAx = { 1, 0, -1, 0 }, QAz = { 0, -1, 0, 1 }, QZx = { 0, 1, 0, -1 }, QZz = { 1, 0, -1, 0 };
        /// A piece's world footprint (min x, min z, max x, max z).
        public static void Footprint(in GroundPiece p, out float x0, out float z0, out float x1, out float z1)
        {
            PieceSize(p.Kind, out float w, out float d, out _);
            int q = p.Quarter & 3;
            float ax = p.X + QAx[q] * w + QZx[q] * d, az = p.Z + QAz[q] * w + QZz[q] * d;
            x0 = Math.Min(p.X, ax); x1 = Math.Max(p.X, ax); z0 = Math.Min(p.Z, az); z1 = Math.Max(p.Z, az);
        }

        static bool FloorFree(FoundryLevel f, float x0, float z0, float x1, float z1)
        {
            var g = f.Level.Grid;
            for (int z = (int)Math.Floor(z0); z < (int)Math.Ceiling(z1); z++)
                for (int x = (int)Math.Floor(x0); x < (int)Math.Ceiling(x1); x++)
                {
                    if (x < 0 || z < 0 || x >= g.W || z >= g.D) return false;
                    if (g.Get(x, 1, z) != 0) return false;
                    byte b = g.Get(x, 0, z);
                    if (b != Hardlight.Gen.Ink.Street && b != Hardlight.Gen.Ink.Pave) return false;
                }
            return true;
        }

        static void Pieces(FoundryLevel f, GroundPlanResult res, int seed)
        {
            var p = f.Profile; var lane = FoundryStructure.LaneBand(p); var reach = Reach(f);
            // the trench pieces stand only where their floor is free; a housing that cannot stand ends the trench at a wall instead
            for (int i = res.Pieces.Count - 1; i >= 0; i--)
            {
                Footprint(res.Pieces[i], out float x0, out float z0, out float x1, out float z1);
                if (!FloorFree(f, x0, z0, x1, z1)) res.Pieces.RemoveAt(i);
            }
            // one empty machine plinth per hall, 4.5 m off the middle of a face with no trench and no door mark (the State's story: what was moved out)
            for (int hi = 0; hi < f.Halls.Count; hi++)
            {
                var r = f.Halls[hi];
                for (int k = 0; k < 4; k++)
                {
                    int face = (int)((H(hi, k, 21, seed) + (uint)k) & 3);
                    bool ax = face == KitPlan.North || face == KitPlan.South;
                    float mid = ax ? (r.X0 + r.X1) * 0.5f : (r.Z0 + r.Z1) * 0.5f;
                    float out0 = face == KitPlan.North ? r.Z1 + 2.5f : face == KitPlan.South ? r.Z0 - 6.5f : face == KitPlan.East ? r.X1 + 2.5f : r.X0 - 6.5f;
                    float a = (float)Math.Round((mid - 2f) / 4f) * 4f;
                    float x0 = ax ? a : out0, z0 = ax ? out0 : a;
                    if (!FloorFree(f, x0 - 1, z0 - 1, x0 + 5, z0 + 5)) continue;
                    bool ok = true;
                    for (int cz = (int)Math.Floor(z0 / Cell); cz <= (int)Math.Floor((z0 + 4f) / Cell) && ok; cz++)
                        for (int cx = (int)Math.Floor(x0 / Cell); cx <= (int)Math.Floor((x0 + 4f) / Cell) && ok; cx++)
                        {
                            if (!res.In(cx, cz)) { ok = false; break; }
                            var c = res.At(cx, cz);
                            ok = Yardish(c.Zone) && !c.Clear && c.S0.Kind == GroundStripKind.None && (c.Overlay == GroundOverlay.None || c.Overlay == GroundOverlay.Stain);
                        }
                    if (!ok) continue;
                    res.Pieces.Add(new GroundPiece { Kind = GroundPieceKind.Plinth, Name = PieceName(GroundPieceKind.Plinth), X = x0, Z = z0, Quarter = 0 });
                    break;
                }
            }
            // bollards: a pair at the corners of each Convoy stop's plaza (off the lane), a row along the dock's water edge
            for (int s = 1; s < p.StopPlaza.Length - 1; s++)
            {
                var pl = p.StopPlaza[s];
                foreach (var c in new[] { (pl.X0 + 1.5f, pl.Z0 + 1.5f), (pl.X1 - 2.1f, pl.Z0 + 1.5f), (pl.X0 + 1.5f, pl.Z1 - 2.1f), (pl.X1 - 2.1f, pl.Z1 - 2.1f) })
                {
                    if (InAny(lane, (int)c.Item1, (int)c.Item2) || Near(reach, (int)c.Item1 - 4, (int)c.Item2 - 4)) continue;
                    if (!FloorFree(f, c.Item1 - 0.5f, c.Item2 - 0.5f, c.Item1 + 1.1f, c.Item2 + 1.1f)) continue;
                    res.Pieces.Add(new GroundPiece { Kind = GroundPieceKind.Bollard, Name = PieceName(GroundPieceKind.Bollard), X = c.Item1, Z = c.Item2, Quarter = 0 });
                }
            }
            var dock = p.Dock;
            for (float z = dock.Z0 + 4; z < dock.Z1 - 2; z += 8)
            {
                float x = dock.X1 - 1.4f;
                if (FloorFree(f, x - 0.2f, z - 0.2f, x + 0.8f, z + 0.8f)) res.Pieces.Add(new GroundPiece { Kind = GroundPieceKind.Bollard, Name = PieceName(GroundPieceKind.Bollard), X = x, Z = z, Quarter = 0 });
            }
            // the buffer stop where the track ends at the quay buffer (the voxel block), the track leaving its +z face
            var last = p.Rail[p.Rail.Length - 1]; var prev = p.Rail[p.Rail.Length - 2];
            if (last[1] == prev[1] && last[0] > prev[0])
            {
                var bp = new GroundPiece { Kind = GroundPieceKind.BufferStop, Name = PieceName(GroundPieceKind.BufferStop), X = last[0] - p.RailBufferH, Z = last[1] - 1.3f, Quarter = 3 };
                Footprint(bp, out float x0, out float z0, out float x1, out float z1);
                if (FloorFree(f, x0, z0, x1, z1)) res.Pieces.Add(bp);
            }
        }

        // ---- the map texture: Texels RGBA8 per cell, row-major from the south-west cell (HlGround.hlsl reads it with LOAD)
        public static byte[] Pack(GroundPlanResult res)
        {
            var o = new byte[res.W * res.D * Texels * 4];
            for (int cz = 0; cz < res.D; cz++)
                for (int cx = 0; cx < res.W; cx++)
                {
                    var c = res.At(cx, cz); int i = (cz * res.W + cx) * Texels * 4;
                    o[i + 0] = (byte)((c.Base & 15) | ((c.Rot & 3) << 4) | (c.Mirror ? 64 : 0) | (c.Recolour ? 128 : 0));
                    o[i + 1] = (byte)(((int)c.Overlay & 7) | ((c.OvRot & 3) << 3) | (c.Gov ? 32 : 0));
                    o[i + 2] = c.Sub;
                    o[i + 3] = (byte)Math.Max(0, Math.Min(255, 128 + c.Tone * 8));
                    o[i + 4] = (byte)(c.DropJoints & 15); o[i + 5] = c.Wear; o[i + 6] = (byte)(c.Land & 15); o[i + 7] = 0;
                    PackStrip(c.S0, cx, cz, o, i + 8); PackStrip(c.S1, cx, cz, o, i + 12);
                }
            return o;
        }

        static byte B10(float v) => (byte)Math.Max(0, Math.Min(255, (int)Math.Round((v + 8f) * 10f)));
        static byte B16(float v) => (byte)Math.Max(0, Math.Min(255, (int)Math.Round(v * 16f)));

        static void PackStrip(in GroundStrip s, int cx, int cz, byte[] o, int i)
        {
            if (s.Kind == GroundStripKind.None) return;
            o[i] = (byte)((int)s.Kind | (s.Trench ? 8 : 0) | ((s.Quad & 3) << 4));
            float x0 = cx * Cell, z0 = cz * Cell;
            // a bay number: its centre (cell metres, 0.1 m), the bay; bit 6 the small (4 m) glyphs
            if (s.Kind == GroundStripKind.Numeral) { o[i] |= (byte)(s.R < NumeralH - 0.5f ? 64 : 0); o[i + 1] = B10(s.Cx - x0); o[i + 2] = B10(s.Cz - z0); o[i + 3] = s.Num; return; }
            if (s.Kind == GroundStripKind.Arc) { o[i + 1] = B10(s.Cx - x0); o[i + 2] = B10(s.Cz - z0); o[i + 3] = B16(s.R); return; }
            bool ax = s.Kind == GroundStripKind.AlongX; float a0 = ax ? x0 : z0;
            o[i + 1] = B10(s.Line - (ax ? z0 : x0));
            o[i + 2] = B16(Math.Max(0f, Math.Min(Cell, s.Lo - a0))); o[i + 3] = B16(Math.Max(0f, Math.Min(Cell, s.Hi - a0)));
        }
    }
}
