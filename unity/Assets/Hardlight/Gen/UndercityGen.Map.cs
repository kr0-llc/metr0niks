using System;
using System.Collections.Generic;
using Hardlight.Gen.Maps;

namespace Hardlight.Gen
{
    // Undercity pass C, the authored map (kr0 2026-11-23: "a few solid well designed maps that use the kr0 kit"; design/plans/2026-11-23-authored-maps.md):
    // the slum and the megablock strip read from Resources/Maps/undercity.json instead of drawn. RaidGen calls FromMap in place of Build when it
    // has a map; the layout never moves with the seed.
    public static partial class UndercityGen
    {
        // Gen/Ink.cs names by id (a prim's "ink").
        static readonly string[] InkNames =
        {
            "", "Street", "Pave", "Cream", "Stone", "Indigo", "Slate", "Rust", "Ochre", "AwnRed", "AwnTeal", "Glass", "Pillar", "Deck", "Rail", "Garden",
            "Tree", "NeonPink", "NeonCyan", "WinWarm", "WinCyan", "PadPaint", "Holo", "Vault", "Lane", "Podium", "Tram", "Magenta",
        };
        public static string InkName(byte c) => c < InkNames.Length ? InkNames[c] : c.ToString();
        public static byte InkOf(string name)
        {
            int i = Array.IndexOf(InkNames, name);
            if (i <= 0) throw new FormatException("unknown ink '" + name + "' (a name in Gen/Ink.cs)");
            return (byte)i;
        }

        /// <summary>Stamps one authored kit lot and records it (Kind Kit) on u.</summary>
        public static UcLot StampMapLot(UndercityLayout u, VoxelGrid g, int v, IKitShapes kits, MapLot m, int band)
        {
            if (!kits.TryGet(m.Shape, out var s)) throw new FormatException("map lot shape '" + m.Shape + "' is in no kit");
            int pct = m.ScalePct > 0 ? m.ScalePct : 100, top = KitStamp.Top(s, pct);
            if (m.Y + top > g.H / v - 1) throw new FormatException($"map lot {m.Shape} at {m.X},{m.Z}: {top} m at {pct}% stands over the grid");
            KitStamp.Stamp(g, v, s, m.X, m.Y, m.Z, m.Rot, pct);
            int w = KitStamp.WX(s, m.Rot, pct), d = KitStamp.WZ(s, m.Rot, pct);
            var us = UcKitShapes.Find(UcKitShapes.Piece(m.Shape));
            var l = new UcLot
            {
                Kind = UcLotKind.Kit, X = m.X, Z = m.Z, W = w, D = d, Shape = us != null ? us.Id : -1, Rot = m.Rot, Y = m.Y,
                KX = m.X, KZ = m.Z, KW = w, KD = d, Band = band, ScalePct = pct, Tint = m.Tint, Roof = m.Y + top, Top = m.Y + top, CrownX = m.X + w / 2, CrownZ = m.Z + d / 2,
                Faces = 1 << UcKitShape.TurnFace(s.Front, m.Rot),
            };
            u.Lots.Add(l);
            return l;
        }

        /// <summary>The slum from an authored map: the lots west of the kerb, the prims, the cross streets and the market square.</summary>
        public static UndercityLayout FromMap(VoxelGrid g, int v, MapSpec map, IKitShapes kits, int[] streets, List<int[]> rows, int insertSt, int avA, int slumMid)
        {
            var u = new UndercityLayout { Stream = Stream, AvA = avA, Kerb = avA - KerbW, InsertSt = insertSt, Streets = streets, Kit = true };
            foreach (var r in rows) u.Rows.Add(new[] { r[0], r[1] });
            foreach (var m in map.Lots)
                if (m.X < avA) StampMapLot(u, g, v, kits, m, m.X + 4 < slumMid ? 1 : 2);
            // the prims after the lots, in file order: roof plates, their rims and the cover on them keep their own inks (they sit on kit roofs)
            foreach (var p in map.Prims)
            {
                // kr0 2026-12-09 ("rooftops should be easy to navigate"): a clear box empties its cells (a roof route deck's middle, where the
                // kit building's roof props stood); it is never a prim the view draws
                if (p.Kind == "clear") { g.FillBox(p.X * v, 1 + p.Y * v, p.Z * v, (p.X + p.W) * v, 1 + (p.Y + p.H) * v, (p.Z + p.D) * v, 0); continue; }
                if (p.Kind != "box") throw new FormatException("map prim kind '" + p.Kind + "' (box or clear)");
                byte c = InkOf(p.Ink);
                g.FillBox(p.X * v, 1 + p.Y * v, p.Z * v, (p.X + p.W) * v, 1 + (p.Y + p.H) * v, (p.Z + p.D) * v, c);
                u.Prims.Add(new[] { p.X, p.Y, p.Z, p.W, p.H, p.D, c });
            }
            foreach (var s in map.Streets)
            {
                if (s.Kind == "street" && s.Z == 0 && s.D == map.D) u.Cross.Add(new[] { s.X, s.W });
                if (s.Kind == "plaza" && u.Market == null) { u.Market = new[] { s.X, s.Z, s.W, s.D }; u.Yards.Add(u.Market); }
                if (s.Kind == "yard") u.Yards.Add(new[] { s.X, s.Z, s.W, s.D });
            }
            return u;
        }

        /// <summary>An authored map (format 1) of a generated Undercity: the draft the hand-made map started from (pass C).</summary>
        public static string ExportMap(RaidLevel lv)
        {
            var u = lv.Under;
            var sb = new System.Text.StringBuilder();
            sb.Append("{\n  \"_doc\": \"The Undercity, pass C (kr0 2026-11-23): one authored map, 768 x 512. Format: design/plans/2026-11-23-authored-maps.md. First drafted from the kit generator (seed 4), then edited by hand. The avenue, deck, podium, uplink area, vaults and relays are still RaidGen's code on AuthoredMap.MapSeed.\",\n");
            sb.Append("  \"format\": 1,\n  \"map\": \"undercity\",\n");
            sb.Append($"  \"bounds\": {{ \"L\": {RaidGen.L}, \"D\": {RaidGen.D}, \"H\": {RaidGen.H} }},\n");
            sb.Append($"  \"_bands\": \"band 2 (SlumMid), band 3 (AvA, the avenue), band 4 (AvB), band 5 (PodX)\",\n");
            sb.Append($"  \"bands\": [{lv.SlumMid}, {lv.AvA}, {lv.AvB}, {lv.PodX}],\n");
            var ins = lv.Marks.Find(mk => mk.Kind == MarkKind.Insert);
            sb.Append($"  \"insert\": {{ \"x\": {ins.X}, \"z\": {ins.Z} }},\n");
            sb.Append("  \"streets\": [\n");
            var rows = new List<string>();
            foreach (int z in lv.Streets) rows.Add($"    {{ \"kind\": \"street\", \"x\": 0, \"z\": {z}, \"w\": {RaidGen.L}, \"d\": {RaidGen.St} }}");
            foreach (var c in u.Cross) rows.Add($"    {{ \"kind\": \"street\", \"x\": {c[0]}, \"z\": 0, \"w\": {c[1]}, \"d\": {RaidGen.D} }}");
            if (u.Market != null) rows.Add($"    {{ \"kind\": \"plaza\", \"x\": {u.Market[0]}, \"z\": {u.Market[1]}, \"w\": {u.Market[2]}, \"d\": {u.Market[3]} }}");
            sb.Append(string.Join(",\n", rows)).Append("\n  ],\n");
            sb.Append("  \"landmarks\": [\n");
            sb.Append($"    {{ \"kind\": \"spine\", \"x\": 0, \"z\": {lv.PlazaSt} }},\n    {{ \"kind\": \"stair\", \"x\": 0, \"z\": {lv.StairSt} }},\n    {{ \"kind\": \"terminal\", \"x\": {lv.Extract[0]}, \"z\": {lv.Extract[2]} }}\n  ],\n");
            int rampLen = 2 * RaidGen.DeckY + 12;
            sb.Append($"  \"ramps\": [\n    {{ \"x\": {lv.AvA}, \"z\": {lv.WestRampZ}, \"w\": {RaidGen.RampW}, \"l\": {rampLen}, \"y0\": 0, \"y1\": {RaidGen.DeckY}, \"dir\": 2 }}\n  ],\n");
            sb.Append("  \"lots\": [\n"); rows.Clear();
            foreach (var l in u.Lots)
                if (l.Kind == UcLotKind.Kit && l.Y == 0)
                    rows.Add($"    {{ \"shape\": \"{UcKitShapes.MapKey(UcKitShapes.All[l.Shape])}\", \"x\": {l.KX}, \"z\": {l.KZ}, \"rot\": {l.Rot}{(l.ScalePct != 100 ? $", \"scalePct\": {l.ScalePct}" : "")} }}");
            sb.Append(string.Join(",\n", rows)).Append("\n  ],\n");
            sb.Append("  \"prims\": [\n"); rows.Clear();
            foreach (var p in u.Prims)
                rows.Add($"    {{ \"kind\": \"box\", \"ink\": \"{UndercityGen.InkName((byte)p[6])}\", \"x\": {p[0]}, \"y\": {p[1]}, \"z\": {p[2]}, \"w\": {p[3]}, \"h\": {p[4]}, \"d\": {p[5]} }}");
            sb.Append(string.Join(",\n", rows)).Append("\n  ]\n}\n");
            return sb.ToString();
        }
    }
}
