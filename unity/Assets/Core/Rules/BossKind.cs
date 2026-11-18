namespace Metr0niks.Core
{
    /// <summary>GDD-D133's switch: which boss a wave's boss slot holds (the third column of RulesProfile.Bosses). Appended only, never renumber:
    /// a row without the column is a Juggernaut. A Warden row turns the switch on and its wave drops the Warden (Hardlight.Sim.RaidWarden).</summary>
    public enum BossKind : byte { Juggernaut = 0, Warden = 1 }
}
