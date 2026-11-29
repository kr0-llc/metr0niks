using System;
using System.Collections.Generic;

namespace Hardlight.Gen.Maps
{
    // Reads ext "interiors" (TDD-D55) into an InteriorSet. One item per interior: id (string), rect [x0, z0, x1, z1], floorY, ceilY, roofY,
    // bays (flat, 4 ints each: x0, z0, x1, z1), portals (flat, 6 ints each: x0, z0, x1, z1, floorY, h), dropRule (string), immune (flat boxes, 6 ints each), perches (flat, 3 ints each). Every list is flat because an ext item
    // holds integers, strings and flat integer arrays only. A map without the list has no interiors. Throws FormatException on a bad record.
    public static class MapInteriors
    {
        public const string ExtName = "interiors";

        public static InteriorSet Read(MapSpec s)
        {
            if (s == null || !s.Ext.TryGetValue(ExtName, out var items) || items.Count == 0) return InteriorSet.Empty;
            var set = new InteriorSet();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int n = 0; n < items.Count; n++)
            {
                var e = items[n]; string at = "ext.interiors[" + n + "]";
                var it = new Interior { Id = e.Str("id") };
                if (string.IsNullOrEmpty(it.Id)) throw new FormatException(at + ": id missing");
                if (!ids.Add(it.Id)) throw new FormatException(at + ": id '" + it.Id + "' twice");
                at = "ext.interiors '" + it.Id + "'";
                it.Rect = Rect(e.Arr("rect") ?? throw new FormatException(at + ": rect missing"), at + ".rect");
                it.FloorY = e.Int("floorY"); it.CeilY = e.Int("ceilY"); it.RoofY = e.Int("roofY");
                if (!(it.FloorY < it.CeilY && it.CeilY <= it.RoofY)) throw new FormatException(at + ": needs floorY < ceilY <= roofY");
                if (s.H > 0 && it.RoofY > s.H) throw new FormatException(at + ": roofY " + it.RoofY + " is over the map's height " + s.H);
                if (it.Rect.X0 < 0 || it.Rect.Z0 < 0 || (s.L > 0 && it.Rect.X1 > s.L) || (s.D > 0 && it.Rect.Z1 > s.D)) throw new FormatException(at + ": rect outside the map");
                var bays = e.Arr("bays");
                if (bays != null)
                {
                    if (bays.Length % 4 != 0) throw new FormatException(at + ".bays: 4 ints a bay");
                    for (int i = 0; i < bays.Length; i += 4)
                    {
                        var b = Rect(bays, i, at + ".bays[" + i / 4 + "]");
                        if (b.X0 < it.Rect.X0 || b.Z0 < it.Rect.Z0 || b.X1 > it.Rect.X1 || b.Z1 > it.Rect.Z1) throw new FormatException(at + ".bays[" + i / 4 + "]: outside the hall's rect");
                        it.Bays.Add(b);
                    }
                }
                var portals = e.Arr("portals");
                if (portals != null)
                {
                    if (portals.Length % 6 != 0) throw new FormatException(at + ".portals: 6 ints a portal");
                    for (int i = 0; i < portals.Length; i += 6)
                    {
                        var p = new IPortal { Rect = Rect(portals, i, at + ".portals[" + i / 6 + "]"), FloorY = portals[i + 4], H = portals[i + 5] };
                        if (p.H <= 0) throw new FormatException(at + ".portals[" + i / 6 + "]: h must be over 0");
                        it.Portals.Add(p);
                    }
                }
                it.DropRule = e.Str("dropRule", "");
                var imm = e.Arr("immune");
                if (imm != null)
                {
                    if (imm.Length % 6 != 0) throw new FormatException(at + ".immune: 6 ints a box");
                    for (int i = 0; i < imm.Length; i += 6) it.Immune.Add(new[] { imm[i], imm[i + 1], imm[i + 2], imm[i + 3], imm[i + 4], imm[i + 5] });
                }
                var pch = e.Arr("perches");
                if (pch != null)
                {
                    if (pch.Length % 3 != 0) throw new FormatException(at + ".perches: 3 ints a perch");
                    for (int i = 0; i < pch.Length; i += 3) it.Perches.Add(new[] { pch[i], pch[i + 1], pch[i + 2] });
                }
                foreach (var o in set.Items)
                    if (it.Rect.X0 < o.Rect.X1 && o.Rect.X0 < it.Rect.X1 && it.Rect.Z0 < o.Rect.Z1 && o.Rect.Z0 < it.Rect.Z1)
                        throw new FormatException(at + ": rect overlaps '" + o.Id + "'");
                set.Items.Add(it);
            }
            return set;
        }

        static IRect Rect(int[] a, string at) { if (a.Length != 4) throw new FormatException(at + ": 4 ints expected"); return Rect(a, 0, at); }
        static IRect Rect(int[] a, int i, string at)
        {
            var r = new IRect(a[i], a[i + 1], a[i + 2], a[i + 3]);
            if (r.X0 >= r.X1 || r.Z0 >= r.Z1) throw new FormatException(at + ": needs x0 < x1 and z0 < z1");
            return r;
        }
    }
}
