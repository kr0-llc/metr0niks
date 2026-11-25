using System;
using System.Collections.Generic;

namespace Hardlight.Gen.Maps
{
    // The Foundry half of AuthoredMap.Build (design/plans/2026-11-23-foundry-authored-map.md, slice M2): the parts of a file-built Foundry
    // that are not lots. Ground: the grid with its street floor and the RaidLevel fields the sim reads (route, bands, extract, the header
    // marks), from the file's insert, bands, landmarks and ext "level". StampSolids: ext "kitPieces" tagged solid (slices E's and G's voxel
    // pieces, their own world boxes and ink) or cut (G's alcove, cleared), then the prims (box, ink, "Air" clears). Finish: the facts and the mission onto the level, the marks
    // in FoundryGen.Generate's order. Engine-free, integers only, file order throughout.
    public static class FoundryMapLevel
    {
        public static RaidLevel Ground(MapSpec s, int seed)
        {
            var lv = new RaidLevel { Seed = seed, VoxPerM = 1 };
            var g = new VoxelGrid(s.L, s.H + 1, s.D, 1);
            g.FillBox(0, 0, 0, g.W, 1, g.D, Ink.Street);
            lv.Grid = g;
            var l = One(s, "level");
            var route = l.Arr("route") ?? throw new FormatException("ext.level: route missing");
            lv.Route = new int[route.Length / 3][];
            for (int i = 0; i < lv.Route.Length; i++) lv.Route[i] = new[] { route[3 * i], route[3 * i + 1], route[3 * i + 2] };
            lv.AvA = s.Bands[0]; lv.DeckX = s.Bands[1]; lv.AvB = s.Bands[2]; lv.PodX = s.Bands[3]; lv.DeckW = l.Int("deckW", 0);
            lv.Streets = l.Arr("streets"); lv.InsertSt = l.Int("insertSt"); lv.PlazaSt = l.Int("plazaSt"); lv.StairSt = l.Int("stairSt", 0);
            lv.RampX = l.Int("rampX", 0); lv.RampZ = l.Int("rampZ", 0);
            lv.StairTop = l.Arr("stairTop"); lv.StairFoot = l.Arr("stairFoot") ?? lv.StairTop;
            MapMark? ex = null; var turrets = new List<MapMark>();
            foreach (var m in s.Landmarks) { if (m.Kind == "extract") ex = m; else if (m.Kind == "turret") turrets.Add(m); }
            if (ex == null) throw new FormatException("foundry map: no extract landmark");
            lv.Extract = new[] { ex.Value.X, ex.Value.Y, ex.Value.Z }; lv.ExtractR = ex.Value.R;
            // the header marks, as FoundryGen's builder adds them: insertion, the uplink and extraction at the terminal, the route's patrol points, the spire's turrets
            lv.Marks.Add(new Mark(MarkKind.Insert, s.Insert.X, s.Insert.Y, s.Insert.Z));
            lv.Marks.Add(new Mark(MarkKind.Uplink, lv.Extract[0], lv.Extract[1], lv.Extract[2]));
            lv.Marks.Add(new Mark(MarkKind.Extract, lv.Extract[0], lv.Extract[1], lv.Extract[2]));
            for (int i = 1; i + 1 < lv.Route.Length; i++) lv.Marks.Add(new Mark(MarkKind.Patrol, lv.Route[i][0], 0, lv.Route[i][2]));
            foreach (var t in turrets) lv.Marks.Add(new Mark(MarkKind.Turret, t.X, t.Y, t.Z));
            return lv;
        }

        /// <summary>The solid kit pieces of slices E and G (their boxes in their ink) and G's cut (cleared), in file order, then the prims, over the stamped lots: the file's last word on every cell.</summary>
        public static void StampSolids(MapSpec s, VoxelGrid g)
        {
            if (s.Ext.TryGetValue("kitPieces", out var pieces))
                foreach (var e in pieces)
                {
                    string tag = e.Str("tag", "solid");
                    if (tag == "cut")   // slice G's alcove: its boxes cleared, in file order (the frame after it stands in the air it leaves)
                    {
                        var cb = e.Arr("boxes"); if (cb == null) continue;
                        for (int i = 0; i + 5 < cb.Length; i += 6) g.FillBox(cb[i], 1 + cb[i + 1], cb[i + 2], cb[i + 3], 1 + cb[i + 4], cb[i + 5], 0);
                        continue;
                    }
                    if (tag != "solid" || e.Int("skin", 0) != 0) continue;
                    var b = e.Arr("boxes"); if (b == null) continue;
                    byte ink = InkOf(e.Str("ink") ?? throw new FormatException("kitPieces '" + e.Str("shape") + "': a solid piece needs its ink"));
                    for (int i = 0; i + 5 < b.Length; i += 6) g.FillBox(b[i], 1 + b[i + 1], b[i + 2], b[i + 3], 1 + b[i + 4], b[i + 5], ink);
                }
            foreach (var p in s.Prims)
            {
                if (p.Kind != "box") throw new FormatException("foundry prim kind '" + p.Kind + "' (box only)");
                g.FillBox(p.X, 1 + p.Y, p.Z, p.X + p.W, 1 + p.Y + p.H, p.Z + p.D, InkOf(p.Ink));
            }
        }

        /// <summary>The facts and the mission onto the level, and the layout and mission marks after the header marks (FoundryGen.Generate's order).</summary>
        public static void Finish(MapSpec s, RaidLevel lv, FoundryLevel f)
        {
            f.Level = lv;
            f.Industry.AddRange(Industry(s));
            f.Works.AddRange(Works(s));
            lv.Interiors = MapInteriors.Read(s);   // TDD-D55: the roofed halls' record, read and never hashed
            lv.Mission = f.Mission; lv.Profile = ProfileId.FoundryBelt; lv.Foundry = f;
            foreach (var m in f.Marks) lv.Marks.Add(new Mark(FoundryGen.ToMark(m.Kind), m.X, m.Y, m.Z));
            foreach (var m in f.Mission.Marks) lv.Marks.Add(new Mark(FoundryGen.ToMark(m.Kind), m.X, m.Y, m.Z));
            lv.Grid.MarkAllDirty();
        }

        /// <summary>Slice E's pieces back from ext "kitPieces" as FoundryLevel.Industry (the view's records; solid ones also wrote voxels).</summary>
        public static List<IndustryPiece> Industry(MapSpec s)
        {
            var o = new List<IndustryPiece>();
            if (!s.Ext.TryGetValue("kitPieces", out var items)) return o;
            foreach (var e in items)
            {
                var kind = e.Str("kind"); if (kind == null) continue;   // a kit piece that is not slice E's (M6's own placements)
                var r = e.Arr("rect");
                var pc = new IndustryPiece
                {
                    Kind = (IndustryKind)Enum.Parse(typeof(IndustryKind), kind), Group = e.Str("group"), Rect = new Rect2(r[0], r[1], r[2], r[3]),
                    Yaw = e.Int("rot", 0), Solid = e.Str("tag", "solid") == "solid", Skin = e.Int("skin", 0) != 0, OnFence = e.Int("onFence", 0) != 0,
                };
                var b = e.Arr("boxes"); if (b != null) for (int i = 0; i + 5 < b.Length; i += 6) pc.Boxes.Add(new[] { b[i], b[i + 1], b[i + 2], b[i + 3], b[i + 4], b[i + 5] });
                var h = e.Arr("holders"); if (h != null) for (int i = 0; i + 2 < h.Length; i += 3) pc.Holders.Add(new[] { h[i], h[i + 1], h[i + 2] });
                o.Add(pc);
            }
            return o;
        }

        /// <summary>Slice G's pieces back from ext "kitPieces" (items with a "works" kind) as FoundryLevel.Works: the view's records; solid ones
        /// also wrote voxels and the cut cleared its boxes.</summary>
        public static List<WorksPiece> Works(MapSpec s)
        {
            var o = new List<WorksPiece>();
            if (!s.Ext.TryGetValue("kitPieces", out var items)) return o;
            foreach (var e in items)
            {
                var kind = e.Str("works"); if (kind == null) continue;
                var r = e.Arr("rect"); string tag = e.Str("tag", "solid");
                var pc = new WorksPiece
                {
                    Kind = (WorksKind)Enum.Parse(typeof(WorksKind), kind), Group = e.Str("group"), Id = e.Str("id"), Rect = new Rect2(r[0], r[1], r[2], r[3]),
                    Yaw = e.Int("rot", 0), Solid = tag == "solid", Cut = tag == "cut", Placeholder = e.Int("placeholder", 0) != 0, Yard = e.Int("yard", -1),
                };
                var b = e.Arr("boxes"); if (b != null) for (int i = 0; i + 5 < b.Length; i += 6) pc.Boxes.Add(new[] { b[i], b[i + 1], b[i + 2], b[i + 3], b[i + 4], b[i + 5] });
                var h = e.Arr("holders"); if (h != null) for (int i = 0; i + 2 < h.Length; i += 3) pc.Holders.Add(new[] { h[i], h[i + 1], h[i + 2] });
                o.Add(pc);
            }
            return o;
        }

        /// <summary>A prim or kit piece ink: a Gen/Ink.cs name, or "Air" (a cleared cell).</summary>
        public static byte InkOf(string name) => name == "Air" ? (byte)0 : UndercityGen.InkOf(name);
        public static string InkName(byte c) => c == 0 ? "Air" : UndercityGen.InkName(c);

        static MapExt One(MapSpec s, string name)
        {
            if (!s.Ext.TryGetValue(name, out var l) || l.Count != 1) throw new FormatException("ext." + name + ": exactly one item expected");
            return l[0];
        }
    }
}
