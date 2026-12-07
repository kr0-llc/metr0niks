using System;
using System.Collections.Generic;

namespace Hardlight.Gen.Maps
{
    // GDD-D278: reads ext "droids" into MarkKind.Droid marks. One item per field repair droid: x, y, z (its floor cell in whole metres, as a
    // relay's: y the top cell of the floor it stands on, 0 the street; the feet stand at y + 1), kind ("repair" or "overclock") and broken (0 working, 1 broken on the floor). Read in file order, so a
    // droid's index in Raid.Droids is its row. A map without the list has none. Throws FormatException on a bad record.
    public static class MapDroids
    {
        public const string ExtName = "droids";
        public const int Repair = 0, Overclock = 1;

        public static List<Mark> Read(MapSpec s)
        {
            var list = new List<Mark>();
            if (s == null || !s.Ext.TryGetValue(ExtName, out var items)) return list;
            for (int n = 0; n < items.Count; n++)
            {
                var e = items[n]; string at = "ext.droids[" + n + "]";
                int x = e.Int("x"), y = e.Int("y"), z = e.Int("z"), broken = e.Int("broken", 0);
                string k = e.Str("kind") ?? throw new FormatException(at + ": kind missing");
                int kind = k == "repair" ? Repair : k == "overclock" ? Overclock : throw new FormatException(at + ": kind '" + k + "' is not repair or overclock");
                if (broken != 0 && broken != 1) throw new FormatException(at + ": broken is 0 or 1");
                if (y < 0) throw new FormatException(at + ": below the street");
                if (x < 0 || z < 0 || (s.L > 0 && x >= s.L) || (s.D > 0 && z >= s.D)) throw new FormatException(at + ": outside the map");
                if (s.H > 0 && y >= s.H) throw new FormatException(at + ": over the map's height " + s.H);
                list.Add(new Mark(MarkKind.Droid, x, y, z, new[] { kind, broken }));
            }
            return list;
        }
    }
}
