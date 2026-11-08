using System;
using System.Collections.Generic;

namespace Metr0niks.MetroLab
{
    // One cut of the ASSET-042 atlas as the placer needs it: size in metres at the 6.5 m mech, and the words flag.
    public sealed class KitCut { public string Id, Code; public float W, H; public bool Words; }

    // The atlas rectangles by kit code. Filled by Runtime (MetroKitLayer reads kit-atlas.json); Gen stays engine-free.
    public sealed class KitCatalog
    {
        readonly Dictionary<string, List<KitCut>> by = new Dictionary<string, List<KitCut>>();
        public readonly List<KitCut> All = new List<KitCut>();
        public void Add(KitCut c)
        {
            All.Add(c);
            if (!by.TryGetValue(c.Code, out var l)) by[c.Code] = l = new List<KitCut>();
            l.Add(c); l.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));   // the pick must not depend on the JSON order
        }
        public List<KitCut> Of(string code) => by.TryGetValue(code, out var l) && l.Count > 0 ? l : null;
        public KitCut Find(string id) { foreach (var c in All) if (c.Id == id) return c; return null; }
    }

    // A wall card: kit cut Id (and its Code), centre x, bottom y, plane z (plan metres, a hair in front of the wall), width and height in metres,
    // and the way it faces along z (-1 toward the south edge of the plan, +1 toward the north). Row is the manifest row it hangs on.
    public struct KitPlacement { public int Row; public string Code, Id; public float X, Y, Z, W, H; public int NZ; }

    // Where the cut cards go on Showcase Street (design/city-planning.md section 4 kit codes, TDD section 7 "Prop and decal layer").
    // Built from the plan and the catalogue, deterministic, and kept out of PlanHash and ShowcaseHash: no city golden moves.
    // Only the street-facing walls of the built ground rows get cards; the six roof codes (tank, dish, ant, vent, pipe) are meshes, not cards.
    public static class KitPlan
    {
        // Card codes by catalogue row: the ASSET-042 spec's "Rows" column.
        public static readonly (string Code, int[] Rows)[] Cards =
        {
            ("E", new[] { 1, 2, 4, 6, 7, 10, 11 }), ("U", new[] { 4 }),
            ("a", new[] { 1, 3, 8, 13, 18, 22, 23, 24, 25, 26 }),
            ("b", new[] { 1, 10, 11, 15, 17, 19, 20, 21, 24 }), ("f", new[] { 2, 7 }),
            ("tag", new[] { 5 }),
            ("esc", new[] { 5, 7, 10 }), ("shut", new[] { 4, 5 }), ("balc", new[] { 7, 10 }),
            ("ac", new[] { 7, 10, 11, 16, 19 }), ("cable", new[] { 1, 2, 4, 5, 6, 7, 16, 21, 24 }),
            ("corn", new[] { 11, 22, 23, 25 }), ("grille", new[] { 3, 8, 12, 18 }),
        };

        public static bool IsCard(string code) { foreach (var c in Cards) if (c.Code == code) return true; return false; }

        // The card codes a row draws: the table above, less what the colour roles forbid. Shop signs (E, U) stay on the shop rows that may wear
        // shop neon (Slum, Krew); State posters (a) only on State and Transit rows, megacorp ads (b) never there: the two sets are never mixed.
        public static IEnumerable<string> CodesOf(ShowcaseRow r)
        {
            foreach (var (code, rows) in Cards)
            {
                if (Array.IndexOf(rows, r.Row) < 0) continue;
                bool state = r.Class == RowClass.State || r.Class == RowClass.Transit;
                if ((code == "E" || code == "U") && r.Class != RowClass.Slum && r.Class != RowClass.Krew) continue;
                if (code == "a" && !state) continue;
                if (code == "b" && state) continue;
                yield return code;
            }
        }

        public static List<KitPlacement> Build(MetroPlan p, KitCatalog cat)
        {
            var list = new List<KitPlacement>();
            if (p == null || p.Gallery == null || cat == null) return list;   // a generated city has no kit
            var scratch = new List<int>();
            foreach (var row in ShowcaseManifest.BuiltRows())
                foreach (var s in row.Slots)
                {
                    if (s.Layer != SlotLayer.Ground || (s.Z0 < 0 && s.Z1 > 0)) continue;   // decks have no wall height here; the street itself has no wall
                    foreach (string code in CodesOf(row))
                    {
                        var cuts = cat.Of(code);
                        if (cuts == null) continue;                                          // no atlas rect, nothing drawn
                        PlaceCode(p, row, s, code, cuts, list, scratch);
                    }
                }
            return list;
        }

        static int Count(string code, int frontage)
        {
            switch (code)
            {
                case "E": case "U": return Math.Max(1, Math.Min(4, frontage / 20));
                case "a": case "b": return Math.Max(1, Math.Min(2, frontage / 60));
                case "f": return 1;
                case "tag": case "balc": case "ac": case "cable": case "corn": case "grille": return 2;
                case "esc": return 1;
                case "shut": return 3;
            }
            return 1;
        }

        static float[] Heights(string code, ShowcaseRow row, int pick)
        {
            switch (code)
            {
                case "E": case "U": return new[] { 3f, 4f };
                case "tag": return new[] { .6f };
                case "a": case "b": case "f": return new[] { 8f, 16f, 28f, 44f, 64f };
                case "esc": return new[] { 0f };
                case "shut": return new[] { 6f, 12f, 20f };
                case "balc": return new[] { 10f, 18f, 26f };
                case "ac": return new[] { 6f, 14f, 24f };
                case "cable": case "grille": return new[] { 2f };
                case "corn":
                    {   // under the roof line: step down from the row's height
                        var h = new List<float>(); for (float y = row.Height - 3; y > 8; y -= 4) h.Add(y); return h.ToArray();
                    }
            }
            return new[] { 4f };
        }

        static void PlaceCode(MetroPlan p, ShowcaseRow row, Slot s, string code, List<KitCut> cuts, List<KitPlacement> list, List<int> scratch)
        {
            bool north = s.Z0 >= 0;                          // the row lies north of the street: its front is its low-z face
            int frontage = s.X1 - s.X0, n = Count(code, frontage), first = list.Count;
            for (int k = 0; k < n; k++)
            {
                uint h = MetroBuildings.Hash(row.Row * 31 + code[0], code.Length, k + 1);
                var cut = cuts[(int)(h % (uint)cuts.Count)];
                float xc = s.X0 + frontage * (k + .5f) / n;
                var ys = Heights(code, row, k);
                bool done = false;
                for (int dx = 0; dx < 6 && !done; dx++)
                {
                    float off = dx == 0 ? 0 : ((dx & 1) == 1 ? 1 : -1) * ((dx + 1) / 2) * (cut.W * .5f + 2);
                    float x = (float)Math.Floor(xc + off) + .5f;
                    if (x - cut.W * .5f < s.X0 || x + cut.W * .5f > s.X1) continue;
                    for (int yi = 0; yi < ys.Length && !done; yi++)
                    {
                        float y = ys[(yi + (int)(h >> 8)) % ys.Length];
                        if (!TryWall(p, s, north, x, y, cut, scratch, out float zPlane)) continue;
                        if (Overlaps(list, first, x, y, cut)) continue;
                        list.Add(new KitPlacement { Row = row.Row, Code = code, Id = cut.Id, X = x, Y = y, Z = zPlane, W = cut.W, H = cut.H, NZ = north ? -1 : 1 });
                        done = true;
                    }
                }
            }
        }

        static bool Overlaps(List<KitPlacement> l, int first, float x, float y, KitCut c)
        {
            for (int i = first; i < l.Count; i++)
            {
                var o = l[i];
                if (Math.Abs(o.X - x) < (o.W + c.W) * .5f + .5f && y < o.Y + o.H + .5f && o.Y < y + c.H + .5f) return true;
            }
            return false;
        }

        // Finds the first solid on the card's centre line walking in from the street, then checks the whole card face is flat wall:
        // solid a metre in, clear a metre out, at the four corners and the centre. zPlane is 0.12 m in front of the wall.
        static bool TryWall(MetroPlan p, Slot s, bool north, float x, float y, KitCut c, List<int> scratch, out float zPlane)
        {
            zPlane = 0;
            float ym = y + c.H * .5f;
            int z0 = ShowcaseManifest.Axis + (north ? s.Z0 - ShowcaseManifest.Apron : s.Z1 + ShowcaseManifest.Apron);
            int step = north ? 1 : -1;
            float wall = float.NaN;
            for (int i = 0; i < 48 + ShowcaseManifest.Apron; i++)
            {
                float z = z0 + step * i + .5f;
                if (SolidAt(p, x, ym, z, scratch)) { wall = north ? z - .5f : z + .5f; break; }
            }
            if (float.IsNaN(wall)) return false;
            float hw = c.W * .5f - .1f;
            float[] xs = { x - hw, x, x + hw }, yy = { y + .1f, ym, y + c.H - .1f };
            foreach (float xx in xs)
                foreach (float y1 in yy)
                {
                    if (!SolidAt(p, xx, y1, wall + step * .5f, scratch)) return false;     // wall behind the whole face
                    if (SolidAt(p, xx, y1, wall - step * .5f, scratch)) return false;      // nothing in front of it
                }
            zPlane = wall - step * .12f;
            return true;
        }

        // The plan's solids at a point (metres, y up): lot columns and boxes. Like ShowcaseInfo.Solid, with the box bucket query instead of a walk of every box.
        static bool SolidAt(MetroPlan p, float x, float y, float z, List<int> scratch)
        {
            int ix = (int)x, iz = (int)z;
            if (!p.InCity(ix, iz)) return false;
            int i = p.CellIndex(ix, iz);
            if (p.Kind[i] == (byte)CellKind.Lot && p.LotId[i] != 0 && y < p.Roof[i]) return true;
            scratch.Clear();
            p.BoxesIn(ix, iz, ix + 1, iz + 1, scratch);
            foreach (int k in scratch)
            {
                var b = p.Boxes[k];
                if (b.Y1 > 0 && x >= b.X0 && x < b.X1 && z >= b.Z0 && z < b.Z1 && y >= b.Y0 && y < b.Y1) return true;
            }
            return false;
        }

        // A hash of the placements, for tests: the kit's own golden, apart from PlanHash and ShowcaseHash.
        public static ulong Hash(List<KitPlacement> l)
        {
            ulong h = 1469598103934665603UL;
            void Mix(ulong v) { h = (h ^ v) * 1099511628211UL; }
            foreach (var k in l)
            {
                Mix((ulong)k.Row); foreach (char ch in k.Id) Mix(ch);
                Mix((ulong)(long)Math.Round(k.X * 10)); Mix((ulong)(long)Math.Round(k.Y * 10)); Mix((ulong)(long)Math.Round(k.Z * 10)); Mix((ulong)(k.NZ + 2));
            }
            return h;
        }
    }
}
