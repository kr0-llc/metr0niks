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
        Repaired,        // A mech, V armour restored (a Field repair pod)
        DroneTell,       // A enemy; X..Z where; V wind-up seconds before its orb leaves
        // ---- M2
        ChooseStart,     // V seconds to choose (Extract or Overtime)
        ChooseEnd,       // A 1 extract, 2 Overtime
        OvertimeStart,   // the Overtime wave begins
        PodMarker,       // A pod id, B type (0 repair, 1 overclock); X..Z where it will land; V seconds to landing
        PodLanded,       // A pod id, B type; X..Z
        PodTaken,        // A pod id, B type; V taker (mech index, or -1 - enemy id); X..Z
        PodGone,         // A pod id (despawned at the prompt)
        ContractStep,    // A progress, B goal
        ContractDone,    // A scrap paid to each living mech
        Overclock,       // A mech, V seconds (an Overclock pod)
        BusterBlast,     // A mech, G grade; X..Z the shell's hit point; V blast radius
        PodsCleared,     // the floor's pods despawned
        // ---- M3
        PowerCast,       // A mech, B power (1 Brownout, 2 Structural mark); X..Z the map point; V cost
        PowerDenied,     // A mech, B power; V 0 short of Bandwidth, 1 no pillar in range
        BlackoutStart,   // A mech; X..Z centre; V radius (the screen says Brownout)
        BlackoutEnd,     // X, Z centre
        ChunkMarked,     // A chunk, B mech; X..Z; V health after the mark
    }

    public struct HlEvent
    {
        public HlEv Type;
        public int A, B;
        public float X, Y, Z, X2, Y2, Z2, V;
        public Grade G;
    }
}
