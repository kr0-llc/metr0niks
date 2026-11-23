using System;
using System.Collections.Generic;
using System.Text;

namespace Hardlight.Gen.Maps
{
    // The Foundry bake (design/plans/2026-11-23-foundry-authored-map.md, slice M2): FoundryGen.Generate(DistrictProfile.FoundrySeed) written
    // once as Resources/Maps/foundry.json, the one Foundry map. Engine-free so a test can re-bake and compare bytes (FoundryMapBakeTests) and
    // the Editor menu (Web/Editor/FoundryBake.cs) only writes the text.
    //
    // What it writes, in order: every piece M1 has an id for as a lot (pits, the gallery and its vats, the stack, towers, pipes, perches,
    // halls, the shed, the Convoy boxes and cover, housing, fillers, the bridge, roof cover, docks, trenches); the extract and the spire's
    // turrets as landmarks; ext "level" (route, streets, the stair spot), the layout marks and ext "layout" (WriteLayoutExt), the mission
    // (FoundryMapMissions.Write) with the dock gates and crane deck in "convoy", and slice E's and G's pieces as "kitPieces" (solid: voxels, at
    // or under 14 m or off the street; view: never hashed; cut: G's alcove, cleared; as FoundryIndustry and FoundryWorks tagged them). Last, the prims: every cell the lots and pieces
    // do not give the generator's value (the floor paint, rail, walls and set pieces with no id yet) as merged boxes, "Air" where a cell
    // is cleared. So AuthoredMap.Build of the file gives FoundryGen's grid exactly (the golden), and M4 edits replace prims with pieces.
    public static class FoundryMapBake
    {
        public static string Json(int seed = DistrictProfile.FoundrySeed)
        {
            var p = DistrictProfile.Foundry;
            var f = FoundryGen.Generate(seed, 1, p);
            string body = Body(f, p, out string ext);
            // pass 1: the file with no prims, built as AuthoredMap.Build builds it; pass 2: the prims are what still differs from the generator
            var built = AuthoredMap.Build(AuthoredMap.Parse(Wrap(p, body, "", ext)), new FoundryKitShapes(p), seed);
            return Wrap(p, body, Prims(f.Level.Grid, built.Grid), ext);
        }

        static string Wrap(DistrictProfile p, string body, string prims, string ext)
        {
            var sb = new StringBuilder();
            sb.Append("{\n\"_doc\": \"The Foundry Belt (op 2), one authored map. Baked once from FoundryGen.Generate(DistrictProfile.FoundrySeed) by Web/Editor/FoundryBake.cs (slice M2, design/plans/2026-11-23-foundry-authored-map.md); edit it by hand from here. Lots are foundry/... kit ids (Gen/Maps/FoundryKitShapes.cs); prims are what has no id yet (floor paint, rail, walls, set pieces), Air clears a cell.\",\n");
            sb.Append("\"format\": 1, \"map\": \"foundry\",\n");
            sb.Append("\"bounds\": {\"L\": ").Append(p.L).Append(", \"D\": ").Append(p.D).Append(", \"H\": ").Append(p.H).Append("},\n");
            sb.Append("\"bands\": [").Append(p.BandX[0]).Append(',').Append(p.BandX[1]).Append(',').Append(p.BandX[2]).Append(',').Append(p.BandX[3]).Append("],\n");
            sb.Append("\"insert\": {\"x\": ").Append(p.Insert[0]).Append(", \"z\": ").Append(p.Insert[1]).Append("},\n");
            sb.Append(body);
            if (prims.Length > 0) sb.Append(",\n").Append(prims);
            sb.Append(",\n\"ext\": {\n").Append(ext).Append("\n}\n}\n");
            return sb.ToString();
        }

        static int TopDown(VoxelGrid g, int x, int z) { int y = g.H - 1; while (y > 0 && g.Get(x, y, z) == 0) y--; return y; }
        static int TopUp(VoxelGrid g, int x, int z) { int y = 1; while (y < g.H && g.Get(x, y, z) != 0) y++; return y - 1; }

        static string Body(FoundryLevel f, DistrictProfile p, out string ext)
        {
            var g = f.Level.Grid; var lv = f.Level; var j = new MapJson();
            j.List("lots");
            void Lot(string shape, int x, int z, int y) { j.Item(); j.Str("shape", shape); j.Int("x", x); j.Int("z", z); j.Int("y", y); j.EndItem(); }
            foreach (var c in f.Pits) Lot(FoundryKitShapes.Pit(p.PitSize), c[0] - p.PitSize / 2, c[1] - p.PitSize / 2, -1);
            Lot(FoundryKitShapes.Gallery(p), p.Gallery.X0, p.Gallery.Z0, 0);
            foreach (int vx in p.VatX) Lot(FoundryKitShapes.Vat(p.VatSize, p.VatH), vx, p.VatZ, p.DeckY);
            Lot(FoundryKitShapes.Stack(p.Stack.W, p.Stack.D, p.ChimneyH, 12), p.Stack.X0, p.Stack.Z0, 0);
            foreach (int tx in p.TowerX)
                foreach (int tz in p.TowerZ)
                {
                    int r = 0; while (g.Get(tx - r - 1, 1, tz) != 0) r++;     // the skirt reaches r m west of the centre (FoundryGen.Dd)
                    Lot(FoundryKitShapes.Tower(r, TopDown(g, tx, tz), p.TowerWaistPct, p.TowerWaistIn), tx - r, tz - r, 0);
                }
            foreach (var pipe in p.Pipes) Lot(FoundryKitShapes.Pipe(pipe.W, pipe.D, p.PipeH), pipe.X0, pipe.Z0, 0);
            foreach (var q in f.Perches) Lot(FoundryKitShapes.Perch(false, p.PerchDeck, q[1], p.PerchDeckT, p.PerchLeg), q[0] - p.PerchDeck / 2, q[2] - p.PerchDeck / 2, 0);
            foreach (var q in f.BranchPerches) Lot(FoundryKitShapes.Perch(true, p.PerchDeck, q[1], p.PerchDeckT, p.PerchLeg), q[0] - p.PerchDeck / 2, q[2] - p.PerchDeck / 2, 0);
            foreach (var h in f.Halls) Lot(FoundryKitShapes.Hall(h.W, h.D, TopUp(g, h.X0, h.Z0 + p.ToothD)), h.X0, h.Z0, 0);
            if (f.Shed.W > 0) Lot(FoundryKitShapes.Shed(f.Shed.W, f.Shed.D, TopUp(g, f.Shed.X0, f.Shed.Z0)), f.Shed.X0, f.Shed.Z0, 0);
            int ci = 0;
            foreach (var b in f.ConvoyBoxes)
            {
                byte ink = g.Get(b[0], 1 + b[1], b[2]);
                if (ink == 0) ink = Ink.Slate;   // a box a later pass cut at its corner: the prims give the cells back
                if (b[6] == ConvoyLevel.CoverParts) Lot(FoundryKitShapes.CoverId(f.Cover[ci++], b[4], ink), b[0], b[2], b[1]);
                else Lot(FoundryKitShapes.ConvoyBoxId(b, ink), b[0], b[2], b[1]);
            }
            foreach (var b in f.Housing) Lot(FoundryKitShapes.HousingId(b), b.Rect.X0, b.Rect.Z0, 0);
            foreach (var fl in f.Fillers) Lot(FoundryKitShapes.FillerId(fl), fl.Rect.X0, fl.Rect.Z0, 0);
            if (f.Bridge.Built)
            {
                Lot(FoundryKitShapes.BridgeId(f.Bridge), f.Bridge.Rect.X0, f.Bridge.Rect.Z0, f.Bridge.Bottom);
                if (f.Bridge.Lip.W > 0) Lot(FoundryKitShapes.BridgeLipId(f.Bridge), f.Bridge.Lip.X0, f.Bridge.Lip.Z0, f.Bridge.Bottom);
            }
            foreach (var r in f.RoofCover) Lot(FoundryKitShapes.RoofId(r), r.Rect.X0, r.Rect.Z0, r.Y);
            foreach (var d in f.Docks) Lot(FoundryKitShapes.DockId(d), d.Rect.X0, d.Rect.Z0, 0);
            foreach (var t in f.Trenches) { if (t.AlongX) Lot(FoundryKitShapes.TrenchId(t), t.A0, t.Line - 1, -1); else Lot(FoundryKitShapes.TrenchId(t), t.Line - 1, t.A0, -1); }
            j.EndList();

            j.List("landmarks");
            j.Item(); j.Str("kind", "extract"); j.Int("x", lv.Extract[0]); j.Int("y", lv.Extract[1]); j.Int("z", lv.Extract[2]); j.Int("r", lv.ExtractR); j.EndItem();
            foreach (var m in lv.Marks) if (m.Kind == MarkKind.Turret) { j.Item(); j.Str("kind", "turret"); j.Int("x", m.X); j.Int("y", m.Y); j.Int("z", m.Z); j.EndItem(); }
            j.EndList();

            var e = new MapJson();
            e.List("level"); e.Item();
            var route = new List<int>(); foreach (var w in lv.Route) route.AddRange(w);
            e.Arr("route", route.ToArray()); e.Arr("streets", lv.Streets); e.Int("insertSt", lv.InsertSt); e.Int("plazaSt", lv.PlazaSt); e.Int("stairSt", lv.StairSt);
            e.Int("rampX", lv.RampX); e.Int("rampZ", lv.RampZ); e.Int("deckW", lv.DeckW); e.Arr("stairTop", lv.StairTop); e.Arr("stairFoot", lv.StairFoot);
            e.EndItem(); e.EndList();
            FoundryKitShapes.WriteLayoutExt(e, f);
            var me = new MapJson();
            FoundryMapMissions.Write(me, f.Mission, p, p.FilletR);
            var k = new MapJson();
            WriteKitPieces(k, f);
            ext = e + ",\n" + ConvoyExtras(me.ToString(), f) + ",\n" + k;
            return j.ToString();
        }

        // FoundryMapMissions.Write's "convoy" item, with ConvoyLevel's dock gates (west, east: x0, z0, x1, z1 each) and crane deck (x, top y, z) added
        static string ConvoyExtras(string mission, FoundryLevel f)
        {
            var add = new StringBuilder();
            if (f.DockGates != null && f.DockGates.Length == 2)
            {
                add.Append(", \"dockGates\": [");
                for (int i = 0; i < 2; i++) { var r = f.DockGates[i]; if (i > 0) add.Append(','); add.Append(r.X0).Append(',').Append(r.Z0).Append(',').Append(r.X1).Append(',').Append(r.Z1); }
                add.Append(']');
            }
            if (f.DeckSpot != null) add.Append(", \"deckSpot\": [").Append(string.Join(",", f.DeckSpot)).Append(']');
            const string head = "\"convoy\": [\n  {";
            int at = mission.IndexOf(head, StringComparison.Ordinal);
            if (at < 0) throw new InvalidOperationException("the mission writer's convoy item moved");
            int close = mission.IndexOf('}', at);   // the convoy item holds integers and arrays only: its first '}' ends it
            return mission.Substring(0, close) + add + mission.Substring(close);
        }

        // Slice E's pieces, then slice G's: shape e/<kind>, the lower-left corner, the turn, solid or view, and everything IndustryPlan reads (group, rect, skin,
        // the fence waiver, boxes as x0, y0, z0, x1, y1, z1 world metres, holders); a solid piece that writes voxels carries its ink.
        static void WriteKitPieces(MapJson e, FoundryLevel f)
        {
            e.List("kitPieces");
            var g = f.Level.Grid;
            foreach (var pc in f.Industry)
            {
                e.Item();
                e.Str("shape", "e/" + pc.Kind); e.Str("kind", pc.Kind.ToString()); e.Str("group", pc.Group ?? "");
                e.Int("x", pc.Rect.X0); e.Int("z", pc.Rect.Z0); e.Int("y", pc.Boxes.Count > 0 ? pc.Bottom : 0); e.Int("rot", pc.Yaw);
                e.Str("tag", pc.Solid ? "solid" : "view");
                e.Arr("rect", new[] { pc.Rect.X0, pc.Rect.Z0, pc.Rect.X1, pc.Rect.Z1 });
                if (pc.Skin) e.Int("skin", 1);
                if (pc.OnFence) e.Int("onFence", 1);
                var b = new List<int>(); foreach (var x in pc.Boxes) b.AddRange(x); e.Arr("boxes", b.ToArray());
                var h = new List<int>(); foreach (var x in pc.Holders) h.AddRange(x); if (h.Count > 0) e.Arr("holders", h.ToArray());
                if (pc.Solid && !pc.Skin && pc.Boxes.Count > 0) e.Str("ink", FoundryMapLevel.InkName(g.Get(pc.Boxes[0][0], 1 + pc.Boxes[0][1], pc.Boxes[0][2])));
                e.EndItem();
            }
            // Slice G's pieces: shape g/<kind>, the works kind and kit id, the lower-left corner, the turn, solid, view or cut, and everything
            // WorksPlan reads (group, rect, yard, placeholder, boxes, holders); a solid piece carries its ink. File order is the pass's order,
            // so the cut comes before the frame that stands in it.
            foreach (var pc in f.Works)
            {
                e.Item();
                e.Str("shape", "g/" + pc.Kind); e.Str("works", pc.Kind.ToString()); e.Str("id", pc.Id ?? ""); e.Str("group", pc.Group ?? "");
                e.Int("x", pc.Rect.X0); e.Int("z", pc.Rect.Z0); e.Int("y", pc.Boxes.Count > 0 ? pc.Bottom : 0); e.Int("rot", pc.Yaw);
                e.Str("tag", pc.Tag);
                e.Arr("rect", new[] { pc.Rect.X0, pc.Rect.Z0, pc.Rect.X1, pc.Rect.Z1 });
                if (pc.Yard >= 0) e.Int("yard", pc.Yard);
                if (pc.Placeholder) e.Int("placeholder", 1);
                var b = new List<int>(); foreach (var x in pc.Boxes) b.AddRange(x); e.Arr("boxes", b.ToArray());
                var h = new List<int>(); foreach (var x in pc.Holders) h.AddRange(x); if (h.Count > 0) e.Arr("holders", h.ToArray());
                if (pc.Solid && pc.Boxes.Count > 0) e.Str("ink", FoundryMapLevel.InkName(g.Get(pc.Boxes[0][0], 1 + pc.Boxes[0][1], pc.Boxes[0][2])));
                e.EndItem();
            }
            e.EndList();
        }

        // Every cell where want and got differ, as boxes of want's value: rows bottom up, then z, then x; each box grows along x, then z, then up.
        static string Prims(VoxelGrid want, VoxelGrid got)
        {
            if (want.W != got.W || want.H != got.H || want.D != got.D) throw new InvalidOperationException("the built grid is another size");
            int W = want.W, H = want.H, D = want.D;
            byte[] a = want.Cells, b = got.Cells; var used = new bool[a.Length];
            bool Open(int i, byte t) => !used[i] && a[i] != b[i] && a[i] == t;
            var j = new MapJson(); j.List("prims");
            for (int y = 0; y < H; y++)
                for (int z = 0; z < D; z++)
                    for (int x = 0; x < W; x++)
                    {
                        int i0 = want.Index(x, y, z); if (used[i0] || a[i0] == b[i0]) continue;
                        byte t = a[i0];
                        int x1 = x + 1; while (x1 < W && Open(want.Index(x1, y, z), t)) x1++;
                        int z1 = z + 1;
                        for (; z1 < D; z1++) { bool ok = true; for (int xx = x; xx < x1 && ok; xx++) ok = Open(want.Index(xx, y, z1), t); if (!ok) break; }
                        int y1 = y + 1;
                        for (; y1 < H; y1++)
                        {
                            bool ok = true;
                            for (int zz = z; zz < z1 && ok; zz++) for (int xx = x; xx < x1 && ok; xx++) ok = Open(want.Index(xx, y1, zz), t);
                            if (!ok) break;
                        }
                        for (int yy = y; yy < y1; yy++) for (int zz = z; zz < z1; zz++) for (int xx = x; xx < x1; xx++) used[want.Index(xx, yy, zz)] = true;
                        j.Item(); j.Str("kind", "box"); j.Str("ink", FoundryMapLevel.InkName(t));
                        j.Int("x", x); j.Int("y", y - 1); j.Int("z", z); j.Int("w", x1 - x); j.Int("h", y1 - y); j.Int("d", z1 - z); j.EndItem();
                    }
            j.EndList();
            return j.ToString();
        }
    }
}
