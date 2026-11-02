namespace Hardlight.Sim
{
    // Everything the views (and the juicer's feel layer) can react to. The raid appends them during Step;
    // the runner drains the list after every tick. Fields: A and B are ids (mech, enemy, chunk, kind), X..Z a point,
    // X2..Z2 a second point (a shot's end), V an amount, G a ring grade.
    public enum HlEv : byte
    {
        Shot,            // A mech; X..Z muzzle, X2..Z2 end; B: 0 nothing, 1 enemy, 2 world
        EnemyHit,        // A enemy, B mech (-1 none), V damage
        EnemyKilled,     // A enemy, B kind, V scrap dropped
        EnemyShot,       // A enemy; X..Z from
        EnemySpawn,      // A enemy, B kind; X..Z landing point
        EnemyLanded,     // A enemy (a drop-in touched down)
        WalkerTell,      // A enemy
        WalkerCharge,    // A enemy
        Knock,           // A enemy, B mech; X2..Z2 direction
        KnockImpact,     // A enemy, B chunk; V structural damage
        Stagger,         // A enemy
        MechHit,         // A mech, V damage, B: 0 shot, 1 ram, 2 collapse, 3 drop-in
        MechDead,        // A mech
        Heavy,           // A mech, G grade; X..Z strike point
        RingStart,       // A mech
        HeavyDenied,     // A mech (not charged, overheated or retracting)
        Combo,           // A mech, B new combo
        Overheat,        // A mech
        Cooled,          // A mech
        Dash,            // A mech
        Jet,             // A mech
        Landed,          // A mech (touched ground after a jet or a drop), V fall speed
        ChunkDamaged,    // A chunk, B kind, V damage
        ChunkStage,      // A chunk, B the new damage stage (1 at 66% health, 2 at 33%)
        ChunkBroken,     // A chunk, B kind
        ChunkCreak,      // A chunk, B kind
        ChunkFall,       // A chunk, B kind
        ChunkLanded,     // A chunk, B kind, V metres dropped
        ScrapDropped,    // A count; X..Z where
        ScrapCollected,  // A mech, B total
        WaveStart,       // A wave
        WaveCleared,     // A wave
        Marked,          // A enemy (one of the last of a wave)
        Extracted,       // A banked scrap
        RaidLost,        // A wave
        Repaired,        // A mech, V armour restored (the M1 wave-clear stand-in for M2's repair pods)
        DroneTell,       // A enemy; X..Z where; V wind-up seconds before its orb leaves
    }

    public struct HlEvent
    {
        public HlEv Type;
        public int A, B;
        public float X, Y, Z, X2, Y2, Z2, V;
        public Grade G;
    }
}
