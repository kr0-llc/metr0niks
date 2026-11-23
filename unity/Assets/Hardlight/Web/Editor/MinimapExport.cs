using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Hardlight.Gen;
using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Web.Editor
{
    // The dashboard's minimap exporter (kr0 2026-11-18: the heat map sits on the map it was recorded on). It generates the same RaidLevel the
    // game builds (RaidGen for the Undercity uplink raid; FoundryGen at the raid's alert for Strike and Convoy, as District does), reads the
    // voxel grid top-down and writes tools/web/minimaps/<kind>-L<level>-S<seed>.json. Nothing here changes a rule or the grid.
    //
    //   unity -batchmode -nographics -quit -projectPath unity -executeMethod Hardlight.Web.Editor.MinimapExport.Run \
    //         -dataDir ~/.local/share/metr0niks-web -outDir ../tools/web/minimaps
    //
    // Which maps: every (kind, level, districtSeed) in the raid files of -dataDir, plus the uplink raid at levels 1 to 5 of HlTune.Seed.
    // File shape (all in metres, x east, z north, origin at the south-west corner, so the dashboard draws z up):
    //   w, d, cell (the raster's cell, 2 m), h[] and g[] (one string per z row from z = 0 up, one char per x cell: the tallest top in the
    //   cell above the street, in metres, and the street-level colour; t is the colour of that top voxel; all as index into the 64-char Alphabet; ink = Ink.Rgb palette),
    //   route, spawn, extract {x,z,r}, marks [kind,x,z], strike sites, convoy route and stops when the district has a mission.
    public static class MinimapExport
    {
        public const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/";
        public const int Cell = 2;

        public static void Run()
        {
            string data = Arg("-dataDir") ?? "", outDir = Arg("-outDir") ?? "tools/web/minimaps";
            Directory.CreateDirectory(outDir);
            var want = new SortedSet<string>();
            for (int l = 1; l <= 5; l++) want.Add($"uplink|{l}|{HlTune.Seed}");
            if (Directory.Exists(data))
                foreach (var f in Directory.GetFiles(data, "*.json", SearchOption.AllDirectories))
                {
                    string head; using (var r = new StreamReader(f)) { var buf = new char[600]; int n = r.Read(buf, 0, buf.Length); head = new string(buf, 0, n); }
                    var k = Regex.Match(head, "\"kind\":\"(\\w+)\""); var lv = Regex.Match(head, "\"level\":(\\d+)"); var sd = Regex.Match(head, "\"districtSeed\":(-?\\d+)");
                    if (k.Success && lv.Success && sd.Success) want.Add($"{k.Groups[1].Value}|{lv.Groups[1].Value}|{sd.Groups[1].Value}");
                }
            foreach (var key in want)
            {
                var p = key.Split('|'); string kind = p[0]; int level = int.Parse(p[1]), seed = int.Parse(p[2]);
                try
                {
                    string json = Build(kind, level, seed);
                    File.WriteAllText(Path.Combine(outDir, $"{kind}-L{level}-S{seed}.json"), json, new UTF8Encoding(false));
                    Debug.Log($"minimap {kind} L{level} S{seed}: {json.Length} bytes");
                }
                catch (Exception e) { Debug.LogError($"minimap {key} failed: {e}"); }
            }
            Debug.Log($"minimap export done: {want.Count} maps -> {outDir}");
            if (Application.isBatchMode) UnityEditor.EditorApplication.Exit(0);
        }

        static string Arg(string name)
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
            return null;
        }

        public static RaidLevel Level(string kind, int level, int seed)
            => kind == "uplink" ? RaidGen.Generate(seed, 1) : FoundryGen.Generate(DistrictProfile.FoundrySeed, 1, DistrictProfile.Foundry, level).Level;

        public static string Build(string kind, int level, int seed)
        {
            var lv = Level(kind, level, seed); var g = lv.Grid;
            float vpm = g.VoxPerM > 0 ? g.VoxPerM : 1f;
            int wm = Mathf.RoundToInt(g.W / vpm), dm = Mathf.RoundToInt(g.D / vpm);
            int cw = (wm + Cell - 1) / Cell, cd = (dm + Cell - 1) / Cell;
            var h = new StringBuilder[cd]; var gr = new StringBuilder[cd]; var tp = new StringBuilder[cd];
            for (int cz = 0; cz < cd; cz++)
            {
                h[cz] = new StringBuilder(cw); gr[cz] = new StringBuilder(cw); tp[cz] = new StringBuilder(cw);
                for (int cx = 0; cx < cw; cx++)
                {
                    int top = 0, ground = 0, topC = 0;
                    for (int dz = 0; dz < Cell; dz++)
                        for (int dx = 0; dx < Cell; dx++)
                        {
                            int x = Mathf.Min(g.W - 1, (cx * Cell + dx)), z = Mathf.Min(g.D - 1, (cz * Cell + dz));
                            if (dx == 0 && dz == 0) ground = g.Get(x, 0, z);
                            for (int y = g.H - 1; y > top; y--) if (g.Get(x, y, z) != 0) { top = y; topC = g.Get(x, y, z); break; }
                        }
                    h[cz].Append(Alphabet[Mathf.Clamp(Mathf.RoundToInt(top / vpm), 0, 63)]);
                    gr[cz].Append(Alphabet[Mathf.Clamp(ground, 0, 63)]); tp[cz].Append(Alphabet[Mathf.Clamp(topC, 0, 63)]);
                }
            }
            var inv = CultureInfo.InvariantCulture; var sb = new StringBuilder(cw * cd * 2 + 4096);
            sb.Append("{\"kind\":\"").Append(kind).Append("\",\"level\":").Append(level).Append(",\"seed\":").Append(seed)
              .Append(",\"profile\":\"").Append(lv.Profile.ToString().ToLowerInvariant()).Append("\",\"w\":").Append(wm).Append(",\"d\":").Append(dm).Append(",\"cell\":").Append(Cell);
            sb.Append(",\"palette\":["); for (int i = 0; i < Ink.Rgb.Length; i++) sb.Append(i > 0 ? "," : "").Append(Ink.Rgb[i]); sb.Append(']');
            sb.Append(",\"h\":["); for (int i = 0; i < cd; i++) sb.Append(i > 0 ? "," : "").Append('"').Append(h[i]).Append('"'); sb.Append(']');
            sb.Append(",\"g\":["); for (int i = 0; i < cd; i++) sb.Append(i > 0 ? "," : "").Append('"').Append(gr[i]).Append('"'); sb.Append(']');
            sb.Append(",\"t\":["); for (int i = 0; i < cd; i++) sb.Append(i > 0 ? "," : "").Append('"').Append(tp[i]).Append('"'); sb.Append(']');
            sb.Append(",\"route\":"); Pts(sb, lv.Route);
            if (lv.Route != null && lv.Route.Length > 0) sb.Append(",\"spawn\":[").Append(lv.Route[0][0] + 6).Append(',').Append(lv.Route[0][2]).Append(']');
            if (lv.Extract != null) sb.Append(",\"extract\":{\"x\":").Append(lv.Extract[0]).Append(",\"z\":").Append(lv.Extract[2]).Append(",\"r\":").Append(lv.ExtractR).Append('}');
            sb.Append(",\"marks\":["); bool first = true;
            foreach (var m in lv.Marks)
            {
                if (m.Kind == MarkKind.Pillar || m.Kind == MarkKind.Glass || m.Kind == MarkKind.Vent || m.Kind == MarkKind.RoofEdge) continue;   // too many and no use on a map
                sb.Append(first ? "" : ",").Append("[\"").Append(m.Kind).Append("\",").Append(m.X).Append(',').Append(m.Z).Append(']'); first = false;
            }
            sb.Append(']');
            var ms = lv.Mission;
            if (ms != null)
            {
                if (ms.Strike != null)
                {
                    sb.Append(",\"sites\":[");
                    for (int i = 0; i < ms.Strike.Length; i++) { var s = ms.Strike[i]; sb.Append(i > 0 ? "," : "").Append("{\"x\":").Append(s.X).Append(",\"z\":").Append(s.Z).Append(",\"w\":").Append(s.W).Append(",\"d\":").Append(s.D).Append('}'); }
                    sb.Append(']');
                }
                if (ms.ConvoyRoute != null) { sb.Append(",\"convoy\":"); Pts(sb, ms.ConvoyRoute); }
                if (ms.Stops != null)
                {
                    sb.Append(",\"stops\":[");
                    for (int i = 0; i < ms.Stops.Length; i++) sb.Append(i > 0 ? "," : "").Append("[\"").Append(ms.Stops[i].Kind).Append("\",").Append(ms.Stops[i].X).Append(',').Append(ms.Stops[i].Z).Append(']');
                    sb.Append(']');
                }
            }
            return sb.Append('}').ToString();
        }

        // [[x,z],...] from points of x, y, z
        static void Pts(StringBuilder sb, int[][] pts)
        {
            sb.Append('[');
            if (pts != null) for (int i = 0; i < pts.Length; i++) sb.Append(i > 0 ? "," : "").Append('[').Append(pts[i][0]).Append(',').Append(pts[i][2]).Append(']');
            sb.Append(']');
        }
    }
}
