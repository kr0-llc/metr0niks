namespace Hardlight.Sim
{
    // Lab-only hooks (TDD-D47, Hardlight Lab redesign L2). Only the Lab assembly calls them, between ticks; like SpawnAt, a raid that used
    // them is not replayable from its InputLog. Nothing here is hashed, logged or sent.
    public sealed partial class Raid
    {
        /// <summary>Drops a Warden in at x, z exactly as wave 5's drop does (the same drop-in, then wardenBody); it lands on the highest
        /// floor under x, z and its legs, platforms and riders come at touch-down (landWarden). Not the charge's boss: Extract never waits on it.</summary>
        public Enemy SpawnWardenAt(float x, float z)
        {
            var w = dropIn(EnemyKind.Boss, false, x, z, FloorAt(x, z, HlWarden.HitR, District.Grid.H));
            wardenBody(w);
            return w;
        }
    }
}
