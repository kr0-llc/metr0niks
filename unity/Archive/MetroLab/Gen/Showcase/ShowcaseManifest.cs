using System.Collections.Generic;

namespace Metr0niks.MetroLab
{
    // Showcase Street (design/city-planning.md sections 4 and 8): one table, one row per catalogue row, written by hand.
    // Coordinates are metres: x along the street, z from the street's axis (N is +z, S is -z). Plan z = Axis + z.
    // tests/metrolab/metrolab-check.mjs parses section 4's table and fails on a row, spec id or canon file this table lacks.
    public enum RowClass : byte { Street, Transit, State, Corp, Foundry, Infra, Stacks, Slum, Krew, Medical }
    public enum SlotLayer : byte { Ground, Deck }

    // One rectangle a row stands in: x0..x1 along the street, z0..z1 across it (axis-relative), on the ground or on a deck.
    public struct Slot
    {
        public int X0, Z0, X1, Z1; public SlotLayer Layer;
        public Slot(int x0, int z0, int x1, int z1, SlotLayer layer = SlotLayer.Ground) { X0 = x0; Z0 = z0; X1 = x1; Z1 = z1; Layer = layer; }
        public bool Contains(int x, int z, int apron = 0) => x >= X0 - apron && x < X1 + apron && z >= Z0 - apron && z < Z1 + apron;
        public bool Overlaps(Slot o) => X0 < o.X1 && o.X0 < X1 && Z0 < o.Z1 && o.Z0 < Z1;
    }

    public sealed class ShowcaseRow
    {
        public int Row, Stage, Height;
        public string Name, Status;          // Status: "canon name" (a lore id) or "proposed"
        public string[] Spec, Canon, Kit;    // spec ids ("028"), canon images in art/levels/megacity/canon, kit codes (section 4)
        public RowClass Class;
        public Slot[] Slots;
        public bool Built => Stage == 1;
        public string SpecText => Spec.Length == 0 ? "no art" : "ASSET-" + string.Join("/", Spec);
    }

    // A stretch of the plinth strip (section 8, "Objects on plinths"): the zone its 8 x 8 m plinths belong to.
    public struct Stretch
    {
        public string Name; public int X0, X1; public bool North; public RowClass Class;
        public Stretch(string name, int x0, int x1, bool north, RowClass c) { Name = name; X0 = x0; X1 = x1; North = north; Class = c; }
    }

    public static class ShowcaseManifest
    {
        public const int Axis = 508, PlotX = 2816, PlotZ = 1024;   // the axis is plan z 508: a cell centre, so every edge below is on the 8 m grid
        public const int Apron = 8;                                // awnings, queues and signs stand on the 8 m of pavement edge in front of a lot
        public const int Stage1X0 = 400, Stage1X1 = 1904;
        public const int LaneHalf = 20, PavementHalf = 28, StripHalf = 36, ElZ0 = -60, ElZ1 = -48, CrossX = 832, ElW = 12;

        static readonly string[] None = new string[0];
        static string[] A(params string[] s) => s;
        static Slot[] S(params Slot[] s) => s;
        static Slot G(int x0, int z0, int x1, int z1) => new Slot(x0, z0, x1, z1);
        static Slot D(int x0, int z0, int x1, int z1) => new Slot(x0, z0, x1, z1, SlotLayer.Deck);

        // R(row, name, status, stage, height, class, specs, canon, kit, slots): one line a row, so the repo check can read it.
        static ShowcaseRow R(int row, string name, string status, int stage, int height, RowClass c, string[] spec, string[] canon, string[] kit, Slot[] slots) =>
            new ShowcaseRow { Row = row, Name = name, Status = status, Stage = stage, Height = height, Class = c, Spec = spec, Canon = canon, Kit = kit, Slots = slots };

        public static readonly ShowcaseRow[] Rows =
        {
            R(1, "Stacked interchange", "proposed", 2, 96, RowClass.State, A("003"), A("stacked-interchange-v6.jpg"), A("cable", "pipe"), S(G(0, -188, 384, 196))),
            R(2, "Street under highway and El", "proposed", 1, 40, RowClass.Street, A("019"), A("undercity-valley-v1.jpg"), A("cable"), S(G(400, -36, 640, 36))),
            R(3, "El terminal station", "proposed", 1, 56, RowClass.Transit, A("025"), A("junction-station-v1.jpg"), A("grille"), S(D(416, -72, 512, -48))),
            R(4, "Night Bazaar", "canon name", 1, 24, RowClass.Slum, A("028"), A("black-market-street-v1.jpg", "black-market-stall-v1.jpg"), A("cable", "vent", "shut"), S(G(400, -100, 560, -36))),
            R(5, "Chop Shop", "canon name", 1, 24, RowClass.Krew, A("026"), A("crew-garage-v1.jpg"), A("esc", "shut", "dish", "cable"), S(G(576, -100, 640, -36))),
            R(6, "Market and shacks", "proposed", 1, 32, RowClass.Slum, A("019"), A("undercity-market-v1.jpg"), A("cable", "vent"), S(G(656, -100, 720, -36))),
            R(7, "Slum tenement and stalls", "proposed", 1, 64, RowClass.Slum, A("019"), A("undercity-stacks-v1.jpg"), A("esc", "balc", "dish", "cable", "ac"), S(G(400, 36, 560, 100))),
            R(8, "Junction station", "proposed", 1, 56, RowClass.Transit, A("025"), A("junction-station-v1.jpg"), A("grille"), S(D(808, -72, 856, 24))),
            R(9, "Metro kiosk", "proposed", 1, 6, RowClass.Transit, A(), None, A("vent"), S(G(768, 28, 784, 36))),
            R(10, "Residential megablock", "proposed", 1, 200, RowClass.Stacks, A("025", "019"), A("undercity-stacks-v1.jpg"), A("balc", "ac", "tank", "esc"), S(G(896, 36, 992, 132))),
            R(11, "Ordinary block", "proposed", 1, 160, RowClass.Stacks, A("021"), A("tech-hq-v1.jpg"), A("tank", "ac", "vent", "corn"), S(G(1008, 36, 1056, 84), G(1744, 36, 1792, 84))),
            R(12, "Depot", "proposed", 2, 64, RowClass.Transit, A(), None, A("grille", "pipe"), S(G(896, -228, 1024, -36))),
            R(13, "Police post", "proposed", 1, 32, RowClass.State, A("024"), A("security-base-v1.jpg"), A("ant", "vent"), S(G(1040, -84, 1072, -36))),
            R(14, "Surveillance spire", "proposed", 1, 128, RowClass.State, A("024"), A("security-base-v1.jpg"), A("ant"), S(G(1088, -44, 1096, -36))),
            R(15, "Cybernetic factory", "proposed", 1, 200, RowClass.Foundry, A("022"), A("cyber-factory-v1.jpg"), A("pipe", "vent", "tank"), S(G(1152, 36, 1344, 292))),
            R(16, "Data centre campus", "proposed", 1, 96, RowClass.Infra, A("023"), A("power-data-v1.jpg"), A("ac", "pipe", "cable"), S(G(1360, 36, 1552, 228))),
            R(17, "Power plant", "proposed", 1, 200, RowClass.Infra, A("023"), A("power-data-v1.jpg"), A("pipe", "tank"), S(G(1152, -420, 1536, -36))),
            R(18, "Security base", "proposed", 1, 192, RowClass.State, A("024"), A("security-base-v1.jpg", "drone-port-v1.jpg", "mech-hangar-v1.jpg"), A("ant", "grille"), S(G(1552, -228, 1744, -36))),
            R(19, "Hospital", "proposed", 1, 120, RowClass.Medical, A("020"), A("hospital-v1.jpg"), A("ac", "vent"), S(G(1808, -132, 1904, -36))),
            R(20, "Tech conglomerate HQ", "proposed", 1, 352, RowClass.Corp, A("021"), A("tech-hq-v1.jpg"), A("ant", "vent"), S(G(1568, 36, 1664, 132))),
            R(21, "Uplink Crown, megacorp", "canon name", 1, 600, RowClass.Corp, A("027"), A("uplink-tower-v1.jpg"), A("dish", "ant", "cable"), S(G(1680, 36, 1728, 84), G(1664, 84, 1776, 188))),   // the second slot is the guy-cable fan and its anchors, north of the tower
            R(22, "Avenue canyon", "proposed", 2, 400, RowClass.State, A("002"), A("avenue-canyon-v4.jpg"), A("corn"), S(G(1936, -60, 2192, 60))),
            R(23, "Plaza", "proposed", 2, 64, RowClass.State, A("004"), A("plaza-siege-v3.jpg"), A("corn"), S(G(2192, -156, 2504, 156))),
            R(24, "Uplink Crown, State", "proposed", 2, 600, RowClass.State, A("027"), A("uplink-tower-v1.jpg"), A("dish", "ant", "cable"), S(G(2320, 308, 2368, 356))),
            R(25, "Ministry tower", "proposed", 2, 416, RowClass.State, A(), None, A("corn"), S(G(2520, -44, 2616, 52))),
            R(26, "Line ends", "proposed", 1, 64, RowClass.Transit, A(), None, None, S(D(826, -508, 850, -444), D(826, 452, 850, 516), G(800, -508, 872, -444), G(800, 452, 872, 516))),
        };

        // The plinth strip's zones (section 8). Undercity, Stacks, Foundry and Base stand on the south strip; Corp on the north one.
        public static readonly Stretch[] Stretches =
        {
            new Stretch("Undercity", 400, 880, false, RowClass.Slum),
            new Stretch("Stacks", 896, 1136, false, RowClass.Stacks),
            new Stretch("Foundry", 1152, 1552, false, RowClass.Foundry),
            new Stretch("Base", 1552, 1744, false, RowClass.State),
            new Stretch("Corp", 1568, 1800, true, RowClass.Corp),
        };

        public static ShowcaseRow Find(int row) { foreach (var r in Rows) if (r.Row == row) return r; return null; }

        public static IEnumerable<ShowcaseRow> BuiltRows() { foreach (var r in Rows) if (r.Built) yield return r; }

        // The row whose slot (grown by the apron) holds metres (x, z) on the ground, or null.
        public static ShowcaseRow RowAt(int x, int z, bool deck = false)
        {
            foreach (var r in BuiltRows())
                foreach (var s in r.Slots)
                    if ((s.Layer == SlotLayer.Deck) == deck && s.Contains(x, z, Apron)) return r;
            return null;
        }
    }
}
