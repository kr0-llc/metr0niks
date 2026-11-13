using Hardlight.Gen;
using UnityEngine;
using RInk = Hardlight.Gen.Ink;

namespace Hardlight.Runtime.Dressing
{
    // Five building kinds, derived in the view from where a building stands and the wall byte Gen already chose, so Gen, the nav and
    // every hash stay as they are (BOARD.md, District ambience and State skins, item 5). Pure: no scene, no sim state, the same grid
    // always gives the same answer. The colour block of a kind lives in BoardPalette.District(byte, raw, band); its trim tone and
    // roof prop here.
    public enum Band : byte { Undercity, Avenue, Civic, Podium }
    public enum BuildingKind : byte { None, Noodle, Clinic, Transit, StateAnnex, Megacorp }
    public enum RoofKind : byte { None, TankPair, AcBank, Dish, Mast, Garden }

    public static class BuildingKinds
    {
        public const int VaultSize = 36, PlazaWidth = 80;

        // The band of a column: undercity below the avenue, the avenue (deck, ramp, lanes), the civic strip, the government podium.
        public static Band BandOf(RaidLevel lv, int x) => x < lv.AvA ? Band.Undercity : x < lv.AvB ? Band.Avenue : x < lv.PodX ? Band.Civic : Band.Podium;

        // The vault tower's footprint (with its ink bands), as RaidGen builds it: PlazaWidth east of the podium wall, centred on the plaza street.
        public static bool IsVault(RaidLevel lv, int x, int z)
        {
            int pc = lv.PlazaSt + RaidGen.St / 2, vx = lv.PodX + PlazaWidth, vz = Mathf.Max(0, Mathf.Min(RaidGen.D - VaultSize, pc - VaultSize / 2));
            return x >= vx - 1 && x <= vx + VaultSize && z >= vz - 1 && z <= vz + VaultSize;
        }

        // The kind of a building from its band and wall byte. Only the civic Indigo wall is State (the annex); the avenue's pillars, deck
        // and ramp, the podium base and the vault are no building (None).
        public static BuildingKind Of(Band band, byte wall)
        {
            switch (band)
            {
                case Band.Undercity:
                    if (wall == RInk.Rust || wall == RInk.Ochre) return BuildingKind.Noodle;
                    if (wall == RInk.Cream) return BuildingKind.Clinic;
                    if (wall == RInk.Slate) return BuildingKind.Transit;
                    return BuildingKind.None;
                case Band.Civic:
                    if (wall == RInk.Indigo) return BuildingKind.StateAnnex;
                    if (wall == RInk.Slate) return BuildingKind.Transit;
                    if (wall == RInk.Stone) return BuildingKind.Clinic;
                    return BuildingKind.None;
                case Band.Podium:
                    if (wall == RInk.Glass || wall == RInk.Stone || wall == RInk.Indigo || wall == RInk.Cream) return BuildingKind.Megacorp;
                    return BuildingKind.None;
                default: return BuildingKind.None;
            }
        }

        // The wall byte of the building face at (x, y, z) with wall metres standing: the first solid byte that is not a window, neon or awning.
        public static byte WallByte(VoxelGrid g, int x, int y, int z, int wall)
        {
            for (int k = 0; k < wall; k++)
            {
                byte b = g.Get(x, y + k, z);
                if (b == 0 || b == RInk.WinWarm || b == RInk.WinCyan || b == RInk.NeonPink || b == RInk.NeonCyan || b == RInk.AwnRed || b == RInk.AwnTeal) continue;
                return b;
            }
            return 0;
        }

        // The kind of the building face at (x, y, z); None for the vault and for anything that is not a building wall.
        public static BuildingKind At(RaidLevel lv, VoxelGrid g, int x, int y, int z, int wall)
        {
            var band = BandOf(lv, x);
            if (band == Band.Podium && IsVault(lv, x, z)) return BuildingKind.None;
            return Of(band, WallByte(g, x, y, z, wall));
        }

        // One trim tone per kind (cornice and band over the shutters); the State annex's red is its stripe, not its trim.
        public static Color TrimOf(BuildingKind k)
        {
            switch (k)
            {
                case BuildingKind.Noodle: return BoardPalette.Hex("a8786f");
                case BuildingKind.Clinic: return BoardPalette.Hex("cfc4ad");
                case BuildingKind.Transit: return BoardPalette.Hex("6f7da0");
                case BuildingKind.StateAnnex: return BoardPalette.Hex("4a4660");
                case BuildingKind.Megacorp: return BoardPalette.Hex("9a8fb0");
                default: return BoardPalette.Hex("9a8fb0");
            }
        }

        // State red, on the annex only (stripe and stencil block).
        public static readonly Color StateRed = BoardPalette.Hex("b8283c"), StateCream = BoardPalette.Hex("e8e2d4");

        public static RoofKind RoofOf(BuildingKind k)
        {
            switch (k)
            {
                case BuildingKind.Noodle: return RoofKind.TankPair;
                case BuildingKind.Clinic: return RoofKind.AcBank;
                case BuildingKind.Transit: return RoofKind.Dish;
                case BuildingKind.StateAnnex: return RoofKind.Mast;
                case BuildingKind.Megacorp: return RoofKind.Garden;
                default: return RoofKind.None;
            }
        }

        // Neon shop signs only on the undercity's shops; the civic strip, the podium, the vault and the deck pillars never carry neon.
        public static bool NeonAllowed(Band band, BuildingKind k) => band == Band.Undercity && k != BuildingKind.None;
    }
}
