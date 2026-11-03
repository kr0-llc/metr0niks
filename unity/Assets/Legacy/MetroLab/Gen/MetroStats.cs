using System.Text;

namespace Metr0niks.MetroLab
{
    // Ground coverage by buildings per zone, for the density tests and the tuning notes. Site yards (factory, power,
    // data, base) are left out: their buildings are boxes, not lots.
    public static class MetroStats
    {
        public struct Cov
        {
            public int Cells, Built, Ground;   // cells in the zone (no site yards), built lot cells, open (non-street, unbuilt) cells
            public double Gross => Cells == 0 ? 0 : 100.0 * Built / Cells;                  // of everything in the zone, streets included
            public double Net => Built + Ground == 0 ? 0 : 100.0 * Built / (Built + Ground); // of the blocks only
        }

        public static Cov[] Coverage(MetroPlan p)
        {
            var c = new Cov[9];
            for (int cz = 0; cz < p.NZ; cz++)
                for (int cx = 0; cx < p.NX; cx++)
                {
                    int i = cz * p.NX + cx;
                    if (p.Reserve[i] == MetroPlan.RSite) continue;
                    int z = (int)p.ZoneAt(cx * 8 + 4, cz * 8 + 4);
                    c[z].Cells++;
                    var kind = (CellKind)p.Kind[i];
                    if (kind == CellKind.Lot && p.LotId[i] != 0)
                    {
                        var lot = p.Lots[p.LotId[i]];
                        if (lot.Kind != LotKind.Dome && lot.Kind != LotKind.District) c[z].Built++;
                    }
                    else if (kind == CellKind.Open || kind == CellKind.Park || kind == CellKind.Lot) c[z].Ground++;
                }
            return c;
        }

        // Core and corporate (Core, Xenu Spire), residential (Stacks, Undercity), industrial (Foundry, Infra), slum.
        public static Cov Group(Cov[] c, params Zone[] zones)
        {
            var g = new Cov();
            foreach (var z in zones) { g.Cells += c[(int)z].Cells; g.Built += c[(int)z].Built; g.Ground += c[(int)z].Ground; }
            return g;
        }

        public static string Report(MetroPlan p)
        {
            var c = Coverage(p); var sb = new StringBuilder();
            void Line(string name, Cov g) => sb.Append($"{name} {g.Gross:0}% gross {g.Net:0}% blocks; ");
            Line("core+corporate", Group(c, Zone.Core, Zone.Xenu));
            Line("residential", Group(c, Zone.Stacks, Zone.Undercity));
            Line("industrial", Group(c, Zone.Foundry, Zone.Infra));
            Line("slum", Group(c, Zone.Slum));
            return sb.ToString();
        }
    }
}
