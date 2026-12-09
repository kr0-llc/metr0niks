using Metr0niks.Core;

namespace Hardlight.Sim
{
    // Everything the views (and the juicer's feel layer) can react to. The raid appends them during Step;
    // the runner drains the list after every tick. Fields: A and B are ids (mech, enemy, chunk, kind), X..Z a point,
    // X2..Z2 a second point (a shot's end), V an amount, G a ring grade.
    public enum HlEv : byte
    {
        Shot,            // A mech; X..Z muzzle, X2..Z2 end; B: 0 nothing, 1 enemy, 2 world
        EnemyHit,        // A enemy, B mech (-1 none, -2 a slag pulse: Raid.SlagHitB, no flash), V damage
        EnemyKilled,     // A enemy, B kind, V scrap dropped
        EnemyShot,       // A enemy; X..Z from; B 1 a riot bolt (GDD-D142), else 0
        EnemySpawn,      // A enemy, B kind; X..Z landing point
        EnemyLanded,     // A enemy (a drop-in touched down)
        WalkerTell,      // A enemy
        WalkerCharge,    // A enemy
        Knock,           // A enemy, B mech; X2..Z2 direction
        KnockImpact,     // A enemy, B chunk; V structural damage
        Stagger,         // A enemy
        MechHit,         // A mech, V damage, B: 0 shot, 1 ram, 2 collapse, 3 drop-in, 4 spear, 5 spear wall slam, 6 Riot surge slam (GDD-D142), 8 a slag pool (one per PoolPulse while it stands in it), 9 a Convoy drop hazard (GDD-D195)
        MechDead,        // A mech
        Heavy,           // A mech, G grade; X..Z strike point
        RingStart,       // A mech
        HeavyDenied,     // A mech (not charged, overheated or retracting)
        Combo,           // A mech, B new combo
        Overheat,        // A mech; B 1 the forced overheat when an Overclock runs out (GDD-D189)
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
        ChooseStart,     // V seconds before the timer extracts
        ChooseEnd,       // A 1 extract (2 was Overtime, retired by GDD-D102)
        Retired,   // was OvertimeStart: unused since GDD-D102 (Overtime removed); kept so the ids after it do not renumber
        PodMarker,       // A pod id, B type (0 repair, 1 overclock); X..Z where it will land; V seconds to landing
        PodLanded,       // A pod id, B type; X..Z
        PodTaken,        // A pod id, B type; V taker (mech index, or -1 - enemy id); X..Z
        PodGone,         // A pod id (despawned at the prompt)
        Retired2,        // was the contract's step (GDD-D236: contracts removed); kept so the ids after it do not renumber
        Retired3,        // was the contract's pay, as Retired2
        Overclock,       // A mech, V seconds (an Overclock pod: attack speed, damage and heat up, GDD-D107; OverclockEnd when it runs out)
        BusterBlast,     // A mech, G grade; X..Z the shell's hit point; V blast radius
        PodsCleared,     // the floor's pods despawned
        // ---- M3
        PowerCast,       // A mech, B power (1 Blackout, 2 retired, 3 Ping, 4 Decoy, 5 Supply); X..Z the map point; V cost
        PowerDenied,     // A mech, B power; V 0 short of Bandwidth, 1 no pillar in range
        BlackoutStart,   // A mech; X..Z centre; V radius
        BlackoutEnd,     // X, Z centre
        // ---- Pack A items
        MortarLaunch,    // A mech, B shell (0, 1); X..Z the pod; X2..Z2 where it will land; V flight seconds
        MortarImpact,    // A mech, B shell; X..Z the point; V splash radius
        AbilityDenied,   // A mech, B why (0 cooling down, 1 overheated, 2 target too close); V seconds left
        AbilityReady,    // A mech (the shoulder active is back)
        VentDump,        // A mech; X..Z; V radius of the cold burst
        WinchHook,       // A mech, B what it latched (GDD-D168: 0 nothing, 1 a light enemy (drone, tick, sniper), 2 a wall, 3 a heavy enemy (walker, Bulwark, boss, part), 4 a pillar torn out, no latch); X..Z hook point; G grade; V cable length. The launch moves nothing
        NaniteRepair,    // A mech, B 1 on the first tick after the delay; V armour restored since the last event
        CrateDropped,    // A crate, B 0 (the item is picked at pickup); X..Z where the Elite fell
        CratePicked,     // A mech, B item code (SalvageRules); X..Z
        // ---- Netsight hand (the powers' other three)
        PingStart,       // A mech, B enemies caught; X..Z centre; V radius
        Pinged,          // A enemy, B mech; X..Z where it stands; V seconds
        DecoyStart,      // A mech; X..Z the hologram; V seconds
        DecoyEnd,        // X..Z
        SupplyDropped,   // A pod id, B type; X..Z where it will land; V seconds to landing (PodMarker also fires)
        // ---- the roster (GDD-D66, HlRoster)
        SniperTell,      // A enemy, B 0 the laser comes on / 1 it lost the mech and cancelled; X..Z its eye; V seconds of wind-up
        SniperLock,      // A enemy; X..Z its eye; X2..Z2 the point the laser locked on
        SniperShot,      // A enemy, B 1 hit a mech / 0 missed or blocked; X..Z its eye; X2..Z2 where the shot ended; V damage
        SniperHop,       // A enemy; X..Z where it leaps from; X2..Z2 the new perch; V seconds in the air
        SniperFell,      // A enemy; X..Z; V fall damage (its perch broke under it)
        TickLatched,     // A enemy, B mech; X..Z
        TickShaken,      // A enemy, B mech, V 0 flung off by a dash, jet or vent / 1 smashed by a heavy or the beam starting / 2 shot point-blank / 3 thrown off B's mech by a partner's mag-winch (GDD-D170 (8); the tick's KnockBy is the winch pilot); X..Z
        ShieldBlock,     // A Bulwark, B mech (-1 none); X..Z
        ShieldBreak,     // A Bulwark; V seconds down
        ShieldUp,        // A Bulwark (the shield is back)
        BulwarkTell,     // A enemy; X..Z
        BulwarkBash,     // A enemy, B 1 hit a mech; X..Z
        BossPhase,       // A boss, B the phase (1 to 3); V health share
        BossTell,        // A boss, B 1 charge / 2 slam (X2..Z2 the pillar it grabs) / 3 swarm call / 4 quake ring (X2 its reach, Y2 its speed m/s, Z2 its damage) / 5 leap crouch (X2..Z2 the fixed landing point) / 6 the drone call's roar (GDD-D147); X..Z; V seconds
        BossSlam,        // A boss, B pillars it tore out; X..Z the target pillar
        BossWeak,        // A boss; V seconds its weak points stay open
        BossCall,        // A boss, B units it called; X..Z; X2 0 ticks (the enraged swarm) / 1 riot drones (GDD-D147's call)
        BossDown,        // A boss; X..Z; V the phase it died in
        // ---- the plasma cutter's beam (heavy arm, held RMB)
        BeamOn,          // A mech; X..Z the mech; V energy seconds left
        BeamOff,         // A mech; B 1 the meter ran dry (lockout), 0 released; V energy seconds left
        BeamReady,       // A mech (the meter is full again and the lockout is over)
        // ---- roster changes after kr0's first play
        TickBeep,        // A enemy, B mech; X..Z; V seconds left on the fuse: the short beeps of the last TickBeepFrom seconds, three or four of them
        TickBoom,        // A enemy, B mech; X..Z; V damage: a tick rode a mech for TickFuse seconds and blew up (it dies, no scrap)
        SniperCrouch,    // A enemy; X..Z; V seconds of crouch before the leap; X2..Z2 where the leap lands
        SniperLand,      // A enemy, B 1 final landing on the perch / 0 a landing between leaps; X..Z
        // ---- refusals (QA fix round 1): a press that did nothing says so
        DashDenied,      // A mech, B why: 1 cooldown, 2 overheated, 3 no air dash left, 4 the legs cannot dash (siege treads); V seconds of cooldown left
        JetDenied,       // A mech, B why: 1 cooldown, 2 overheated, 3 jets spent until landing, 4 the legs cannot jet (siege treads); V seconds of cooldown left
        // ---- Blackout shut-off (GDD-D76); appended at the end, never renumber
        EnemyOff,        // A enemy, B kind; X..Z where it stands; V seconds it will stay shut off
        EnemyOn,         // A enemy, B kind; X..Z (it rebooted)
        DroneDown,       // A enemy; X..Z where the shut-off drone landed
        // ---- the salvage crate item (GDD-D88); appended at the end, never renumber
        CrateOpened,     // A mech, B item code (1..N a part, 100 Supply, 101 third slot: SalvageRules); X..Z
        CrateLost,       // A crate id; X..Z (the raid ended with it unopened)
        // ---- the extraction point (GDD-D101); appended at the end, never renumber
        ExtractOpen,     // wave 4 is clear: the uplink terminal lights (no zone yet, GDD-D103). X..Z the point; V the zone's full radius
        ActivateHold,    // A mech, B 1 holding / 0 let go or left the terminal's reach; V the hold share 0 to 1 (on the first tick, every 0.25 s, and on a let-go)
        Activated,       // A mech: the hold is complete, wave 5 drops on the point and the zone starts to grow; X..Z the point; V the growth seconds
        ChargeStart,     // wave 5's boss (or Elite) is down: the zone starts charging; X..Z the point
        ChargeTick,      // V percent 0 to 100, B mechs inside, A living mechs; once a second and when B changes
        ChargeDone,      // 100%: the Extract prompt opens
        TrickleStep,     // A 1 charge trickle, B the step (one more enemy a drop); A 0 (approach) no longer fires: the approach trickle never grows (GDD-D107)
        Still,           // A mech, B 1 standing still now / 0 moving again (GDD-D97: the combo timer runs x2 while still)
        // ---- co-op revive and Tandem (G: GDD Co-op "Partner down and revive", GDD-D98); appended at the end, never renumber
        Revived,         // A the revived mech, B the payer; X..Z where it stands up; V the price paid (at the clear of waves 1 to 4)
        ReviveShort,     // A the down mech, B the living mech with the most scrap (-1 none); V the price; X the scrap that mech holds (the partner stays down)
        Tandem,          // A enemy, B the chaining mech; X..Z the enemy's centre; V the chained hit's damage; X2 the anchoring mech (the partner whose Perfect came first)
        // ---- the uplink terminal and the growing zone (GDD-D103); appended at the end, never renumber
        ZoneGrown,       // the zone has grown out of the terminal to its full radius (ZoneGrowTime after Activated); X..Z the point; V the radius
        // ---- tick drones climb walls (GDD-D104); appended at the end, never renumber
        TickClimb,       // A enemy, B 1 grabbed a wall to climb up / 2 went over an edge to climb down / 0 off the face (topped out, landed, let go); X..Z; X2, Z2 the face's outward normal
        // ---- the Overclock rework (GDD-D107); appended at the end, never renumber
        OverclockEnd,    // A mech: its Overclock ran out, or a revive cleared what was left at the death (attack speed, damage and heat back to normal); X..Z
        // ---- the Juggernaut's shield block, ricochet and chest core (GDD-D105); appended at the end, never renumber
        BossBlockTell,   // A enemy, B 1 a ricochet block (red plates) / 0 a plain block; X..Z; V the tell seconds (the arm folds, the plates spread)
        BossBlockUp,     // A enemy, B 1 ricochet / 0 plain; X..Z; V the hold seconds (front hits are stopped from now)
        BossBlockDrop,   // A enemy, B the mech whose Perfect knocked it down (-1 it ran out, -2 a stagger or Blackout broke it: no core); X..Z its centre; V the core window seconds (0 when broken)
        Ricochet,        // A enemy, B the shooter it flies back at; X..Z the bolt's start on the shield; X2..Z2 the shooter's chest; V the bolt's damage
        // ---- the Juggernaut grabs a drone and throws it (GDD-D111); appended at the end, never renumber
        BossGrab,        // A boss, B drone id; X..Z the drone; V grab seconds (the super arm reaches and the drone is drawn to the fist)
        BossThrowTell,   // A boss; X..Z the aim point (it tracks the target until the last HlRoster.LobLock seconds, then locks); V seconds to the release
        BossThrow,       // A boss, B drone id; X..Z release point; X2..Z2 aim point; V flight seconds
        LobImpact,       // A boss, B 0 a thrown drone / 1 a rubble slab (GDD-D147); X..Z the burst point; V the outer damage radius
        BossGripBreak,   // A boss, B drone id; V reason: 0 the held drone was shot dead, 1 a Perfect stagger, 2 a Blackout, 3 a heavy hit on the held drone (GDD-D117: it falls)
        // ---- the Juggernaut event, round 2 (GDD-D116, D119, D120); appended at the end, never renumber
        BossIncoming,    // GDD-D116, at the activation: A activator (-1 none), B the landing tick; X..Z the fixed landing spot (Raid.BossLandX/Y/Z); V seconds to the landing (HlTune.BossLandDelay)
        SmashTell,       // GDD-D119: A boss, B the target mech (-1 none); X..Z the impact point (the ring; it tracks until the last SmashLock s, then the boss's state says locked); V tell seconds. Fires at the start and once at the lock with B = -2
        Smash,           // GDD-D119: A boss, B mechs hit by the blow; X..Z the impact point; V the blow radius (SmashR)
        Shockwave,       // GDD-D119: A boss, B 0 a smash's or a leap's wave / 1 the quake ring (kr0 2026-11-18; a dash clears it too) / 2 a police walker's stomp (GDD-D146; a jump or a dash clears it); X..Z its centre (the impact); V the outer radius; X2 the ring's speed m/s; Y2 its damage (grounded mechs only)
        TrickleRecalled, // GDD-D120, at the activation: A enemy, B kind; X..Z where it lifts off (an approach-trickle leftover leaves: no scrap, no Bandwidth)
        // ---- the Juggernaut on the overpass, wave 3 (GDD-D134, with GDD-D133's switch on); appended at the end, never renumber
        DeckSmashTell,   // A boss, B the span chunk; X..Z the span's centre; V the tell seconds (HlRoster.DeckSmashTell). Fires again when a stagger or a Blackout knocked the tell down and it rears up anew
        DeckSmash,       // A boss, B the span chunk; X..Z the fists' impact (HlRoster.SmashAhead in front of it, on its floor); V mechs hit by the blow (HlRoster.SmashR). The span starts its creak this tick (ChunkCreak follows; ChunkFall and ChunkLanded as any span)
        DeckLand,        // A boss, B the span chunk it rode down; X..Z where it lands on the rubble; V the core window seconds (HlRoster.DeckCore). The stomp's MechHit (B 3) and BossWeak (B 3) come the same tick
        // ---- the Warden, the Uplink boss (GDD-D133, with its switch on; RaidWarden); appended at the end, never renumber
        WardenBarrage,   // A warden, B the target mech; X..Z where that mech stood at the call (the line's centre, on its floor); V the ring lead (HlWarden.ShellRing); X2, Z2 the aim (unit, floor plan). A WardenShellRing per shell follows the same tick
        WardenShellRing, // A warden, B the shell's index (0 nearest the Warden); X..Z its impact point (on the floor); V seconds to its impact (2.0, 2.15, 2.3, 2.45)
        WardenShell,     // A warden, B mechs hit; X..Z the impact; V the radius (HlWarden.ShellR); X2 the shell's index
        WardenClawTell,  // A warden, B the target mech; X..Z the arc's middle on the floor; V the tell seconds (0.8); X2, Y2 the arc's inner and outer radius from the centre; Z2 the heading (radians)
        WardenClaw,      // A warden, B mechs hit; X..Z the arc's middle; V the damage (each hit mech is also shoved HlWarden.ClawShove)
        WardenStompTell, // A warden, B the target mech; X..Z its centre; V the tell seconds (1.0); X2 the ring's radius (13)
        WardenStomp,     // A warden, B mechs hit; X..Z its centre; V the radius
        WardenHatch,     // A warden; X..Z the belly hatch. B 0: the tell (V its seconds, 1.0); B n > 0: n ticks dropped (their EnemySpawn the same tick)
        WardenLegBreak,  // A warden, B the leg's slot (0 front_r, 1 rear_r, 2 front_l, 3 rear_l: WardenRigData.LegUpper order); X..Z the leg; V legs broken so far; X2 the breaker (-1 none). A Stagger (A the warden) follows
        WardenCollapse,  // A warden; X..Z its centre; X2, Y2 the hull's half width and depth; Z2 the heading. B 0: the fourth leg broke, the footprint shades red, V the drop seconds (1.2). B 1: the hull is down, V mechs hit
        RiderFall,       // A the rider (a Sniper), B 0 it drops alive (its platform broke, or the Warden died: SniperFell when it lands) / 1 shot dead on its seat; X..Z the seat; V the platform slot (0 the Warden's left)
        WardenPlatformBreak, // A warden, B the platform slot; X..Z the platform; X2 the breaker (-1 none). A RiderFall follows when a rider sat on it
        // ---- the Foundry Belt: garrisons (built, slice 3), then the Convoy (slice 4) and the Strike (slice 5) ids, all reserved here so those slices never share this file; appended at the end, never renumber
        SiteAlert,       // A garrison, B 0 a guard saw a mech / 1 gunfire within GuardHear / 2 a guard was hit; X, Z the site's centre; V the site's alert count (2 on a second alert)
        SiteQuiet,       // A garrison; X, Z the site's centre (QuietAfter seconds with no sight, gunfire or hit: the guards stand down)
        ResponseDrop,    // A the drone's enemy id, B garrison; X..Z where it lands (EnemySpawn fires too)
        // Convoy (slice 4; unused until it lands)
        ConvoyStart,     // A stop count, B branch (0 not chosen); X..Z the truck
        TruckMove,       // A 1 rolling / 0 held, B why held (0 no pilot near, 1 stop work, 2 blocked, 3 contested, 4 spill, 5 waiting at a gate); V the truck's armour share
        TruckHit,        // A enemy or -1, V damage, X..Z the truck
        TruckDown,       // the truck was destroyed: the raid is lost (no truck resumes)
        StopStart,       // A stop index, B StopKind; X..Z the truck
        StopProgress,    // A stop index, B 0 capture / 1 gate / 2 control / 3 lift / 4 valve / 5 refuel / 6 unload; V share 0 to 1
        StopDone,        // A stop index, B scrap paid to each living mech (StopPay); the stop is a checkpoint
        Checkpoint,      // A checkpoint number, B stop index (or -1 a lift or the dock's half)
        ActStart,        // A act 1 to 3
        BranchLocked,    // A 0 branch A / 1 branch B; X..Z the entry ring
        AmbushDrop,      // A ambush recipe 0..5, B leg; X..Z the pocket
        BarricadeDown,   // X..Z
        CraneHookDown,   // A 1 a container fell; X..Z the hook
        TrainShunt,      // V seconds of calm
        LiftStart,       // A lift 1 to 3; V seconds
        ValveBroken,     // A valve 0..2
        CrustStep,       // V metres of crust so far
        DockProgress,    // V share 0 to 1
        LastLoad,        // the final surge starts (LastLoadAt)
        DockLocked,      // the bar holds at DockLockAt until the Elite dies
        ConvoyDelivered, // A scrap paid to each living mech (the delivery bonus); extraction lights beside the dock
        // Strike (slice 5; unused until it lands)
        StrikeStart,     // A site count
        PlantStart,      // A garrison/site, B mech; X..Z the support
        ChargePlanted,   // A site, B mech; X..Z; V fuse seconds
        FuseTick,        // A site; V seconds left
        ChargeBlown,     // A site; X..Z; V damage dealt to mechs in the collapse
        DisarmStart,     // A site, B enemy
        ChargeDisarmed,  // A site
        QuietBonus,      // A site, B scrap paid to each living mech (a site planted with no alert)
        PickupLit,       // X..Z the pickup point (after the last blast)
        FinalResponse,   // A drones dropped
        PickupHold,      // A mech, V share 0 to 1
        // ---- Dao pays for propaganda (GDD-D135); appended at the end, never renumber
        PropagandaDown,  // GDD-D135: A target index (Raid.Propaganda[A].Place is its Billboards.Place index), B pilot credited (-1 nobody); X..Z the board's centre; V scrap Dao paid (0 past the cap)
        // ---- the Juggernaut's dread kit (kr0 2026-11-18: "much more terrifying"); appended at the end, never renumber
        BossLeap,        // A boss: it leaves the ground; X..Z the take-off; X2..Z2 the landing point (the BossTell B 5 ring); V seconds in the air (HlRoster.LeapAir)
        BossLeapLand,    // A boss, B mechs hit; X..Z the landing; V the blow radius (HlRoster.LeapR). A Shockwave (B 0) and a BossWeak (B 4) follow the same tick
        Wreck,           // A boss, B the fire's index; X..Z its centre on the rubble; V its radius; X2 seconds it burns; Y2 seconds before it hurts (the tell)
        // ---- Crackdown (GDD-D137, RaidCrackdown); appended at the end, never renumber
        CrackdownTier,   // A the new tier (1 to 5), B the meter's points
        CrackdownDrop,   // A the patrol unit's enemy id, B the tier; X..Z where it lands (EnemySpawn fires too)
        // ---- the Riot Captain's kit (GDD-D142, RaidEliteKit); appended at the end, never renumber
        EliteGun,        // A enemy, B 1 a burst starts (X..Z the muzzle; V the burst seconds) / 0 it overheats and vents (V the vent seconds). Each bolt is an EnemyShot B 1
        SpearTell,       // A enemy, B the mech it aims at (-2: the aim locks now, led by the mech's velocity); X..Z the hand; X2..Z2 the aim point; V seconds left of the wind-up
        SpearThrow,      // A enemy, B the mech it aimed at; X..Z the release point; X2..Z2 the direction (unit); V the spear's speed
        SpearHit,        // A enemy, B the mech hit (-1 a wall); X..Z where; V damage (a MechHit B 4 fires too)
        SpearSlam,       // A mech, B the enemy that threw the spear; X..Z where; V damage (the shove met a wall; a MechHit B 5 fires too)
        RiotLock,        // A enemy, B 0 the tell starts (V its seconds, HlElite.LockTell) / 1 the lock is up (V seconds) / 2 it ran out / 3 a Blackout ended it / 4 a Perfect heavy cancelled the tell
        SurgeStart,      // A enemy; X..Z its feet; V the pull seconds (HlElite.SurgeTime); X2 the pull radius; Y2 the slam radius (draw the 8 m ring)
        SurgeSlam,       // A enemy, B mechs hit (-1: a Blackout cancelled the surge before its slam); X..Z; V the slam radius (each hit is a MechHit B 6)
        // ---- smarter mobs (GDD-D145..D147, RaidSquad, RaidWalker, RaidBoss); appended at the end, never renumber
        SquadMove,       // GDD-D145: A drone, B 1 ducks to cover / 2 pops out to peek / 3 takes the flank slot behind a camping pilot's aim; X..Z its goal
        Camping,         // GDD-D145: A mech, B 1 camping now / 0 moved on; X..Z the anchor (where it stood when camping began)
        WalkerSprintTell,// GDD-D146: A walker, B the target mech; X..Z the walker; V the tell seconds (it paws the ground, its back strip flares); X2..Z2 the target at the tell
        WalkerSprint,    // GDD-D146: A walker, B the target mech; X..Z where the run starts; V its seconds at most (HlTune.SprintTime). It ends in a WalkerTell, or a Recover
        BossHurlTell,    // GDD-D147: A boss, B the target mech (-2 again at the lock, the last HlRoster.LobLock s); X..Z the aim (the ring; it follows the mech until the lock); V the tell seconds
        BossHurl,        // GDD-D147: A boss, B the target mech; X..Z the release point (its fist); X2..Z2 the aim; V flight seconds. A LobImpact with B 1 follows
        WalkerStompTell, // GDD-D146: A walker, B the target mech; X..Z its centre; V the tell seconds; X2 the ring's radius (HlTune.StompR). The stamp is a Shockwave with B 2
        // ---- the mag-winch reel (GDD-D168, RaidItems); appended at the end, never renumber
        WinchReel,       // GDD-D168: A mech, B 1 an enemy pulled to the mech / 2 the mech pulled to the wall / 3 the mech pulled to a heavy enemy; X..Z the target or anchor; X2 the yank's metres; Y2 its seconds; V pulses left after it
        WinchRelease,    // GDD-D168: A mech, B 0 pulses spent / 1 timeout / 2 target gone (dead, lifted, dropping) / 3 overheat or snap / 4 mech dead, revived or teleported / 5 home: the drum locks, a pulled target is at the 7 m stop (GDD-D170); X..Z the anchor (or the target's last point)
        // ==== the Convoy race (GDD-D161, RaidConvoyRace) and the Relink spike (GDD-D162, Slice B: reserved, unused until it lands); this thread's block, appended at the end, never renumber ====
        RaceClock,       // A 1 the IMPOUND clock starts (the truck leaves the depot); X..Z the truck; V seconds on it
        RaceAdd,         // A seconds added (after the cap), B 0 a stop / 1 the dock arrival / 2 a route marker, X2 the stop or marker index; X..Z the truck; V seconds lost to the cap (> 0: show MAX)
        Overtime,        // A 1 overtime starts (the clock hit 0) / 0 an add ended it; V the budget seconds
        Impounded,       // A 0 the fuse ran out / 1 the budget ran out; X..Z the truck. RaidLost follows the same tick
        ClamperDrop,     // A the clamper's enemy id, B 0 a drop / 1 it lands ahead again after a recall (ClampOff B 3 came first); X..Z where it lands (EnemySpawn fires too)
        ClampTell,       // A the clamper, B 0 the bolt starts (V its seconds) / 1 broken off (it left the reach, was staggered or shut off); X..Z the clamper
        ClampOn,         // A the clamper (a plain walker from now), V the clamp's armour; X..Z the truck. The truck stops (TruckMove B 6)
        ClampOff,        // A the mech that shot it off (-1 none), B 0 shot off / 1 the clamper died before the bolt (A its id) / 2 the cargo was delivered first (A its id) / 3 recalled, too far behind (A its id; it lifts off, no scrap); X..Z the truck
        BailLit,         // retired (GDD-D182, no bail-out): never emitted; kept so no id shifts
        BailDark,        // retired (GDD-D182): never emitted
        BailOut,         // retired (GDD-D182): never emitted
        RaceTimePay,     // A scrap paid to each pilot with the truck at the delivery; V the seconds left on the clock
        Relinked,        // GDD-D162, GDD-D240 (the Relink spike, solo): A the mech, B 0 the reboot starts (V the armour it will stand with) / 1 it stands up (V its armour); X..Z where it stands
        RelinkHold,      // Slice B (reserved): A the partner, B the downed mech; V share 0 to 1
        // ---- Foundry hazards (slice 8, RaidHazards); appended at the end, never renumber. A slag burn on a mech is a MechHit with B 8
        PoolStart,       // A pool, B vat; X..Z the square's centre on its floor; V seconds it burns (PoolTime); X2 its side (PoolSize). Raid.Pools holds the square
        PoolEnd,         // A pool; X..Z the square's centre on its floor (it cooled)
        ChimneyTopple,   // A the base chunk that let go, B 0 the creak starts / 1 the swing starts / 2 it lays down (the crush lands this tick); X..Z the stack's base; X2..Z2 the tip on the ground; V seconds of the step (0 at B 2)
        // ---- Convoy fun round 1 (design/plans/2026-11-23-convoy-fun-rounds.md); appended after the Foundry hazards (protocol 49), never renumber
        ForkSplit,       // A 1 both fork lanes are held (neither fills) / 0 the split ended; B the lane locked by the split's timeout (-1 none); X..Z the truck; V ForkSplitMax at the start, the split's seconds at the end
        PilotAway,       // A the mech, B 1 its pilot's connection dropped (Away: holds nothing, stands still) / 0 it rejoined; X..Z the mech
        PilotLeft,       // A the mech: the rejoin window ran out, the mech is down for good (a MechDead with B 2 comes first); X..Z the mech
        // ---- Convoy fun round 2 (GDD-D195 Proposed, RaidConvoyHazards and RaidConvoyDoors); appended, never renumber. A drop hazard's blow on a mech is a MechHit with B 9 (Raid.HazardHitB); a pour's burn is B 8 as any slag pool
        HazardTripped,   // A hazard id, B the pilot who tripped it; X..Z its trigger's centre; V the tell's seconds; X2 its kind (0 pour, 1 drop), Y2 the tell's ticks
        HazardFire,      // A hazard id, B kind; X..Z the trigger's centre: the ladle tips, the jib or stack falls (a pour's pools follow as PoolStart, B -1)
        HazardEnd,       // A hazard id, B kind; X..Z the trigger's centre: the pour's pools cooled, or the drop landed (same tick as its fire). Spent for good
        DoorOpen,        // A door id, B 0 walkers out of the mouth / 1 drones out of the hatch; X..Z the mouth's centre on its floor (B 1: the hatch); V how many
        DoorShut,        // A door id, B the drop hazard's id that shut it; X..Z the door. Shut for the rest of the mission
        HazardSweep,     // every tick a sweep's arm swings (M4b's H8): A hazard id; X..Z the pivot on its floor; V the arm's angle (degrees, 0 along +x, 90 along +z); X2 the arm's length, Y2 the load's height over the floor, Z2 its band width
        // ---- Liberation (GDD-D208, RaidLiberation); appended, never renumber
        LibIncoming,     // A the wave called, B its sector (0 to 2, counter-clockwise from +x round the zone); X..Z the sector's middle LibTune.CallR out, on the zone's floor; V seconds until it lands (LibTune.CallAhead)
        LibSegment,      // A segments now full (1 to 5; 1 to 3 in the First Light mission), B the wave in play; X..Z the zone's centre; V the fill (0 to 1): the lock tick
        LibWave,         // A the wave that ended (its kill count met and its segment full; WaveCleared fires the same tick), B segments full; X..Z the zone's centre; V the fill
        LibContested,    // A 1 a wave unit on the ground stands in the zone while a mech is in it (the fill holds) / 0 no longer; B units contesting; X..Z the zone's centre
        Liberated,       // A the bounty each living pilot got (scrap), B pilots paid; X..Z the zone's centre. The Extract prompt (ChooseStart) follows the same tick
        // ---- Boss fight clarity (GDD-D221); appended, never renumber
        BossWipe,        // A the unit that dies with its boss (the drones and ticks it called; never a Warden part), B the boss; X..Z the unit's centre; X2..Z2 the boss's centre. Its EnemyKilled follows; BossDown comes after the last one
        // ---- the Uplink raid's splice responses (GDD-D209, RaidRelays); appended, never renumber
        SpliceResponse,  // A the roster called (wave n's: 1 at the drop, 2 to 4 at splices 1 to 3), B the relay spliced (-1: the drop or a dev jump); X..Z the middle of the arc it lands on (80 m from the splicer toward its next goal), Y the splicer's floor; V seconds until its first drop (RelayTune.RespDelay; 0 at the drop)
        ResponseCancelled,   // at the activation: A response units not landed (cancelled), B rosters still pending; the boss's wave follows the same tick
        // ---- Liberation cameras (GDD-D214, RaidLiberation); appended, never renumber
        LibCamBroken,    // A the camera (index in Raid.LibCameras), B the pilot who broke it (by a ray, a pile or a blast); X..Z the lens; V cameras still standing; X2 its sector round the zone (0 to 2, as LibIncoming's B)
        LibCamsWait,     // once: the fill is full and wave 5 has ended but cameras stand (BREAK THE CAMERAS): A cameras standing, B cameras placed (LibTune.Cameras); X..Z the zone's centre; V the fill (1)
        // ---- First Light's training beats (GDD-D213, RaidTutorial); appended, never renumber
        TutBeat,         // a beat starts or its hint ladder steps: A the beat (TutStep: 1 MOVE, 2 JET AND DASH, 3 SHOOT, 4 HEAVY, 5 HOLD E), B the hint step (0 the start, 1 at 15 s: the line again, 2 at 30 s: the plain line, 3 at 45 s: the ease); X..Z the beat's target (the mark, the drones' drop, the walker's, the box); V seconds into the beat
        TutTick,         // a beat's part done or missed: A the beat; B 1 a jet, 2 a dash (JET AND DASH), the drones down (SHOOT), 0 a Miss (HEAVY: Dz33's count, V its seconds), 2 a walker replaced (HEAVY), 1 the hold began, 2 the box spliced (HOLD E: X..Z the box, the lamps turn Krew pink, the cameras show)
        TutDone,         // the beats are over: A 0 done (the box spliced), 1 skipped (SKIP TRAINING); X..Z the zone's centre. The game marks Opening.Trained
        // ---- the Uplink director (GDD-D229, RaidDirector); appended, never renumber
        StreamGroup,     // a stream group lands (its units' EnemySpawn events follow in ring order): A the card's EnemyKind (an Elite walker: Walker with Y2 1), B units; X..Z the spot (Y its floor); V credits left after it; X2 the target pilot; Y2 1 an Elite group; Z2 1 the alert-1 opener (2 drones in sight of the insertion)
        StreamHold,      // a splice response holds the stream off a pilot (A the pilot, B 1 the hold starts at the splice / 0 it ends: the response is down or away, or HoldMax ran out); X..Z the pilot
        // ---- First Light, the onboarding mission (kr0 2026-12-02, RaidFirstLight); appended, never renumber
        FlPhase,         // First Light enters a phase: A the new phase (FlPhase: 0 Training, 1 Scout, 2 Hunt, 3 Waves, 4 Extract), B the one before it (the first Training event has B = A); X..Z the zone's centre; V the cameras placed (FlCamsTotal, 6). Scout: Dz33 says "check Netsight"; Hunt: the patrol drones drop (their EnemySpawn events follow)
        FlHuntCleared,   // once: every State camera is broken and every patrol drone down: A cameras (6), B patrol drones dropped (4); X..Z the zone's centre. FlPhase Waves follows the same tick
        FlSnipers,       // once: two State cameras are left in the hunt and snipers drop in: A snipers landed, B cameras left (2); X..Z the first sniper (kr0 2026-12-02: Spooky J warns)
        FlNetsightOpened, // once: First Light's SCOUT, the first pilot opened Netsight: A the cameras that light up on the map (6); X..Z the zone's centre. Dz33: "There they are! Leave Netsight and get going!" (kr0 2026-12-02); GDD-D267: the first pilot turned Netsight vision on. Dz33: "Use Trace to find the cameras!" and the Trace key shows
        // ---- Netsight redesign (GDD-D267); appended, never renumber
        NetsightOut,     // a pilot's Bandwidth ran dry with a Netsight view open: both views close until the pilot lets go of them. A the pilot; X..Z the mech
        FlTraced,        // once: First Light's SCOUT, a pilot's Trace (in vision) revealed the cameras: A the pilot, B cameras (6); X..Z the mech. Dz33: "Don't hog the bandwidth. Netsight isn't free!"
        // ---- the quiet Uplink ending (GDD-D265); appended, never renumber
        UplinkSecure,    // once: an Uplink raid's boss is down, nothing lands from now on and the terminal re-arms for the extract hold. X..Z the terminal
        ExtractHold,     // the extract hold at the terminal (phase Secure): A the pilot, B 1 holding (every quarter second) or 0 let go; V the kept progress 0..1
        ExtractCountdown,// a pilot finished the extract hold: the shared countdown starts. A the pilot; V seconds (ExtractLinger); X..Z the terminal
        // ---- field repair droids (GDD-D278, RaidDroids); appended, never renumber. The apply itself emits Repaired or Overclock (and Cooled) as a pod does
        DroidFixed,      // a broken droid's fix hold finished: it rises and is working after DroidTune.RiseTime. A the droid (index in Raid.Droids), B the pilot; X..Z its spot on the floor; V its PodType
        DroidUsed,       // a pilot's use hold bound a working droid: it flies to that mech and applies after DroidTune.WorkTime. A the droid, B the pilot, V its PodType; X..Z its spot
        DroidRefused,    // a pilot at full armour held E at a working repair droid in reach: it waits (once per approach). A the droid, B the pilot; X..Z its spot
        DroidStolen,     // an enemy took a working droid (the pod's enemy effect). A the droid, B -1 - the enemy's id, V its PodType; X..Z its spot
        DroidSpent,      // the bound pilot went down before the apply: the droid is spent with no effect. A the droid, B the pilot; X..Z the mech
        LedgeVault,      // GDD-D284: a mech hops onto a ledge (Raid.tryLedgeVault). A mech, B side pushed (1 +x, 2 -x, 3 +z, 4 -z); X..Z the mech's feet; V metres it rises (the ledge's top is Y + V - HlTune.LedgeLift)
    }

    public struct HlEvent
    {
        public HlEv Type;
        public int A, B;
        public float X, Y, Z, X2, Y2, Z2, V;
        public Grade G;
    }
}
