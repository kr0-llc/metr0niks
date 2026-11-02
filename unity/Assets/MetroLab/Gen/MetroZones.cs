namespace Metr0niks.MetroLab
{
    // Zones (design/city-planning.md section 4; names as kr0 kept them, Glass Spine renamed Xenu Spire).
    public enum Zone : byte { None, Core, Xenu, Foundry, Stacks, Medical, Undercity, Infra }

    public static class MetroZones
    {
        public const int Tile = 128;
        public static int TilesX(MetroPlan p) => (p.SizeX + Tile - 1) / Tile;
        public static int TilesZ(MetroPlan p) => (p.SizeZ + Tile - 1) / Tile;
    }
}
