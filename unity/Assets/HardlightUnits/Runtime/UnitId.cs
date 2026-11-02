namespace Hardlight.Units
{
    /// Every Hardlight unit with an in-game model (ASSET-017). Each member has a part tree at
    /// Resources/HardlightUnits/<file id>.json, where the file id is the name in kebab case (TimO -> tim-o).
    /// Runner and Warden wait for kr0's sheet fixes.
    public enum UnitId
    {
        TimO,
        RooftopSniper,
        Scuttler,
        Bulwark,
        Enforcer,
        PoliceWalker,
        RiotDrone,
    }

    /// Elite swaps the parts in the trim slot to amber; nothing else changes.
    public enum UnitVariant
    {
        Normal,
        Elite,
    }
}
