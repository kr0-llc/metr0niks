using Metr0niks.Core;

namespace Hardlight.Sim
{
    // The roster beyond the riot drone and the police walker (GDD-D66, GDD-D71): rooftop sniper, tick drone, Bulwark and the
    // wave-3 boss. Hardlight's numbers for them, in its metres and seconds: the GDD's lengths are x HlTune.LenK, its speeds x
    // HlTune.SpeedK. How many of each a wave holds is the profile's roster table (Core RulesProfile.Roster and Bosses).
    // The district was small (a 12 m street, now 20 m with a 26 m avenue lane) and the mech is 6.5 m, so a boss is 2 to 3 mech heights, not a skyline monster.
    public static class HlRoster
    {
        // ---- rooftop sniper: perches on a chunk top with a line of sight, a long laser tell, one hard shot
        public const float SniperHp = 110f, SniperRadius = 1.82f, SniperHeight = 5.04f;   // 1.4x the first cut: kr0 found it too small
        public const float SniperSight = 120f;                 // 15 GDD metres, cut to the district
        public const float SniperRangeLo = 33f, SniperRangeHi = 102f;   // a perch is picked this far from the mech it hunts
        public const float SniperWind = 1.5f, SniperLockAt = 0.5f;  // the laser tracks the mech's body, then locks this long before the shot (GDD-D118: was 0.35)
        public const float SniperEveryHard = 3.2f; public const int SniperHardFrom = 3;   // GDD-D138: from level 3 a sniper shoots every 3.2 s (levels 1 and 2 and the Warden riders keep SniperEvery)
        public const float SniperEvery = 4.0f, SniperDmg = 20f, SniperHitR = 1.8f;   // a mech whose chest is still within this of the locked point is hit (GDD-D118: was 2.6, so a walking sidestep at the lock dodges)
        public const float SniperHopMin = 7f, SniperHopMax = 10f;  // seconds on a perch before it hops (the GDD: 6 to 9)
        public const float SniperBlindHop = 2f, SniperNearHop = 30f;
        public const float SniperHopTime = 1.1f, SniperHopArc = 5f;     // one leap: a quick parabola, 1.1 s in the air (0.8 s in the 192 m district; 20 m streets need longer leaps)
        public const float SniperCrouch = 0.45f, SniperChain = 0.12f, SniperLeapMax = 38f, SniperLeapRise = 10f;   // crouch tell before the first leap; the squat between chained leaps; the longest leap and the highest climb of one
        public const float SniperFallMin = 3f, SniperFallDmg = 60f, SniperStun = 2f;   // a fall of this many metres hurts and stuns
        public const float SniperRetry = 1f;                   // seconds between perch searches when it has none
        public const float SniperCommitAfter = 15f, SniperRedeployAfter = 30f;   // QA-1: one of the last enemies with no shot this long commits to the street; still blind this long it is dropped in again
        public const int SniperMaxHops = 2;                    // QA-1: a sniper that has relocated this many times without a shot commits to the street
        public const float SniperMarkedGiveUp = 4f, SniperMarkedHi = 60f;   // a marked sniper (one of the last, or a dragged-out wave) comes down after 4 s without sight and only perches within 40 m
        public const float SniperGiveUp = 12f, SniperStreetLo = 36f, SniperStreetHi = 90f;   // no sight and no roof for this long: it comes down to the street, in sight of a mech
        public const int SniperScrapMin = 6, SniperScrapMax = 8;

        // ---- tick drone: a fast swarm that latches onto the mech and adds heat until shaken off
        public const float TickHp = 18f, TickRadius = 1.0f, TickHeight = 1.3f;
        public const float TickSpeed = 6f * HlTune.SpeedK, TickSight = 12f * HlTune.LenK;
        public const float TickLatchRange = 4.0f;   /* GDD-D138: was 3.2 */             // centre distance to the mech at which it latches
        public const float TickHeat = 5f;                      // heat per second, each latched tick (a mech drains 20)
        public const float TickShakeDist = 7f, TickShakeStun = 0.9f;   // a dash flings a latched tick this far and stuns it
        public const float TickFuse = 3f, TickBlastDmg = 10f /* GDD-D138: was 6 */, TickBeepFrom = 1.2f, TickPointBlank = 4f, TickBeepEvery = 0.3f;   // latched this long and it detonates (modest damage, no scrap); it beeps for the last TickBeepFrom seconds
        public const float TickImpactMul = 3f;                 // Cryo vent and mortar splash (Impact hits) hurt it three times over
        public const float TickPackSpread = 2.4f, TickPackGap = 0.1f;   // metres between the ticks of a landing pack; seconds between their drops
        public const float TickDropHeight = 14f;
        // GDD-D104 (kr0, 2026-11-12): ticks climb walls, slower than they run. Starting values.
        public const float TickClimbMul = 0.5f, TickClimbSpeed = TickSpeed * TickClimbMul;   // m/s up or down a face: half the ground speed
        public const float TickClimbDrop = 3f;                 // an edge higher than this is climbed down; a lower one it just drops off
        public const float TickChaseNear = 30f;                // as before GDD-D104: straight at a mech it sees within this, the flow field otherwise (climbing only when that way is blocked)
        public const float TickClimbInto = 0.5f;               // it grabs a wall only when its goal lies at least this cosine into it (not when it grazes a corner)
        public const float TickClimbFlip = 0.25f;              // on a face it turns between up and down only when the goal lies at least this cosine the other way
        public const float TickClimbStuck = 2f;                // unstick: a climber that has not gained or lost this much height in 6 s is stuck (held under an overhang, or dithering)
        public const int TickScrapMin = 2, TickScrapMax = 3;

        // GDD-D190 (kr0, 2026-11-23): Bulwarks are off in every mission (waves, Strike garrisons, Convoy gates and drops, the Defector draw, the bestiary). The code, the dev spawn and the Lab keep it.
        public static bool BulwarksOn { get => Metr0niks.Core.Collection.BulwarksOn; set => Metr0niks.Core.Collection.BulwarksOn = value; }
        // ---- Bulwark: a slow walker behind a frontal shield, with a shoving bash
        public const float BulwarkHp = 220f, BulwarkRadius = 2.7f, BulwarkHeight = 7.2f;
        public const float BulwarkSpeed = 1.4f * HlTune.SpeedK /* GDD-D138: was 1.1 */, BulwarkTurn = 0.35f, BulwarkTellTurn = 0.15f;   // m/s and rad/s: slow to turn (half the first cut, slower still in a bash wind-up), so getting behind it works
        public const float BulwarkBackMul = 1.5f, BulwarkKeepWalk = 0.3f;   // hits from behind (outside its front half) do x1.5; it keeps this share of its speed while it is still turning
        public const float ShieldHalfAngle = 60f;              // degrees either side of its heading: the shield blocks inside it
        public const float ShieldBreak = 5f;                   // seconds the shield stays down after a Perfect or a collapse
        public const float BashRange = 6.5f, BashTell = 0.55f, BashHitR = 7.0f, BashDmg = 15f, BashShove = 9f, BashRecover = 0.5f, BashCooldown = 0.9f, BashStruct = 100f;
        public const int BulwarkScrapMin = 10, BulwarkScrapMax = 12;
        public const float BulwarkCrackEvery = 8f;            // QA-1: a marked Bulwark (one of the last) cracks its own shield for ShieldBreak seconds every 8 s, so a kiter cannot stall the wave behind it

        // ---- the boss (Juggernaut-style, 2.5 mech heights): charge, pillar-grab slam, enraged tick swarm
        public const float BossHp = 1500f, BossRadius = 3.7f, BossHeight = 2.5f * HlTune.MechHeight;
        // GDD-D110 (kr0, 2026-11-14: "make juggernaut run faster and be more formidable"): walk 3.0 GDD = 5.46 m/s (was 1.2 = 2.18), a gallop in the open, a faster charge.
        public const float BossSpeed = 3.3f * HlTune.SpeedK /* GDD-D147 (6): 6.0 m/s, was 3.0 = 5.46 */, BossTurn = 3.0f;   // kr0 2026-11-18 ("more terrifying"): turn 3.0 rad/s (was 2.2), so a strafe round it no longer buys a free back
        public const float BossGallop = 1.35f, BossGallopFrom = 30f;   // x1.35 when the nearest mech is farther than 30 m: 7.4 m/s
        public const float BossMaxSpeed = 8.4f;                        // whatever the multipliers, never faster than this, and never faster than the nearest mech's own top speed (a mech on foot is caught by its mistakes)
        public const float BossPhase2 = 2f / 3f, BossPhase3 = 0.5f;         // health shares at which phases 2 and 3 begin (kr0 2026-11-18: it enrages at half health, was a third)
        public const float BossTell = 0.9f, BossCharge = 1.8f, BossChargeSpeed = 7.6f * HlTune.SpeedK /* GDD-D147 (6): 13.8 m/s, was 7 = 12.7 */, BossRecover = 0.7f /* GDD-D147: was 1.0 */, BossCooldown = 1.6f;   // kr0 2026-11-18: cooldown 1.6 s (was 2.2): no idle window between attacks   // GDD-D110: charge 12.7 m/s (was 10.9), cooldown 2.2 s (was 2.5; the first cut was 1.8), ram 28 (the first cut 32)
        public const float BossDmg = 38f, BossShove = 11f, BossPlow = 200f;   // kr0 2026-11-18: ram 38 (was 28), shove 11 m (was 9)   // a ram plows chunks (a pillar holds 150)
        public const float BossTellRange = 34f;             // it starts a charge inside this range, in sight
        public const float BossSlamTell = 1.3f, BossSlamEvery = 6f, BossSlamReach = 30f, BossSlamMechRange = 28f, BossStompR = 10f, BossStompDmg = 26f;   // kr0 2026-11-18: slam every 6 s (was 8), stomp 26 within 10 m (was 18 within 9)
        public const float BossWeakTime = 3.0f /* GDD-D147: was 4.5 */, BossWeakMul = 2f, BossOutsideMul = 0.6f;   // outside the windows the boss takes x0.6: the weak points are the main route           // after a slam: weak points open, hits count double and ignore armour
        public const float BossRoar = 1.0f, BossSwarmEvery = 12f;   // kr0 2026-11-18: a swarm every 12 s (was 15), 6 ticks (was 5)
        public const int BossSwarmSize = 4, BossSwarmMax = 5;   // kr0 report 6948eb75 (2026-12-03: "the juggernaut spawns too many ticks"): 4 ticks a swarm and at most 5 alive (was 6 and 8)
        public const float BossEnrageSpeed = 1.25f, BossEnrageCooldown = 0.5f;   // multipliers in phase 3 (kr0 2026-11-18: cooldown x0.5, was x0.6; the speed stays, so a careful pilot is still never run down)
        public const int BossScrapMin = 18, BossScrapMax = 22;
        public const float BossScrapMul = 2f;
        /// <summary>GDD-D108: the Juggernaut is wave 5's boss at every level; levels 1 and 2 are eased on its health and its scrap (level 1: 1500 x 0.5 = 750; kr0 2026-11-18 raised 900 to 1500).</summary>
        public static float BossEase(int level) => level <= 1 ? 0.5f : level == 2 ? 0.75f : 0.85f;

        // ---- the drone grab and throw (GDD-D111, kr0 2026-11-14: "picks up drones right from the air and throws them at players")
        public const float GrabTime = 0.9f, ThrowTell = 1.3f, LobLock = 0.35f;      // the grab, the held overhead tell with the red ring, and the last seconds of it the ring stays locked (GDD-D117: 0.6 and 0.9 before, a 2.2 s window now)
        public const float HeldDmgMul = 2f, HeldHitMul = 1.9f;                      // GDD-D117: a held drone takes x2 damage and is hit as big as it is drawn (its hit sphere x1.9)
        public const float GrabReach = 16f, GrabLo = 3f, GrabHi = 14f;              // a drone within 16 m on the floor plan and 3 to 14 m above the boss's feet
        public const float GrabWalkerLo = -3f, GrabWalkerHi = 3f;                   // GDD-D174: a plain walker within GrabReach and 3 m below to 3 m above the boss's feet (on its floor)
        public const int GripFloorScan = 24;                                        // GDD-D174 (EX-5): how far (cells) a walker dropped onto a roof looks for a floor near the boss's feet
        public const float ThrowMin = 12f, ThrowMax = 48f;                          // the target mech: 12 to 48 m away
        public const float LobSpeed = 32f, LobFlightMin = 0.8f, LobFlightMax = 1.5f, LobGravity = 25f, LobLead = 0.6f;
        public const float LobNear = 3f, LobFar = 7f, LobDmgNear = 30f, LobDmgFar = 16f;   // burst radii and damage (x the level's DmgMul); kr0 2026-11-18: 30 and 16 (were 26 and 14)
        public const float ThrowFirst = 3f, ThrowEvery = 6f, ThrowEveryEnraged = 4f, ThrowLevel1Mul = 1.4f;   // kr0 2026-11-18: first 3 s, every 6 s, 4 s enraged (were 4, 7, 5)
        public const float GripRecover = 0.8f, ThrowRecover = 0.4f;                  // after a held drone is shot dead (or takes a heavy hit, GDD-D117); after the release

        // ---- the ground fist smash (GDD-D119, Proposed, kr0 2026-11-16: "I didn't see the boss use smash fist"): from phase 1, when no pillar is in slam reach
        public const float SmashLo = 8f, SmashHi = 22f;                              // a grounded mech this far away on the floor plan
        public const float SmashEvery = 7f, SmashEveryP2 = 5.5f, SmashFirst = 4f;    // cooldown (phase 1; phase 2 on), and the first no sooner than this after it lands (kr0 2026-11-18: were 10, 8, 6; SmashFirst must stay above DeckStreetSmashFirst)
        public const float SmashTell = 1.1f, SmashLock = 0.35f, SmashAhead = 8f;     // the tell; the ring 8 m ahead toward the mech tracks it, then locks for the last 0.35 s
        public const float SmashDmg = 32f, SmashR = 5f;                              // the blow: 32 (x the level's DmgMul) within 5 m of the impact (kr0 2026-11-18: was 24)
        public const float QuakeR = 18f, QuakeSpeed = 30f, QuakeDmg = 16f;           // then a ground shockwave out to 18 m at 30 m/s: 16 to mechs on the ground (a jump dodges it); kr0 2026-11-18: were 14 m and 12
        public const float SmashBreakR = 6f, SmashStruct = 200f;                     // chunks within 6 m of the impact take 200 structure (a pillar holds 150)
        public const float SmashCore = 1.8f;                                         // the chest core opens this long after a smash (GDD-D147: was 2.5)

        // ---- the Juggernaut's shield block, ricochet and chest core window, and where it lands on wave 5 (GDD-D105, kr0 2026-11-13).
        // Every number is a starting value for the sweep ("pick some reasonable numbers. we can sweep later.").
        public const float BlockTell = 0.5f;                   // the super-arm folds into a shield, plates spreading: nothing is stopped yet
        public const float BlockHold = 3f;                     // then it holds the shield up this long
        public const float BlockFirst = 6f;                    // the first block comes this long after it lands
        public const float BlockEvery = 12f, BlockEveryEnraged = 9f;   // then one every 12 s (9 s in the enraged phase), counted from each block's start
        public const float BlockHalfAngle = 60f;               // degrees either side of its heading: the shield covers its front 120 degrees
        public const float BlockTurn = 0.6f;                   // rad/s it turns toward the nearest mech behind the shield: slow, so a flank works
        public const int RicochetEvery = 2;                    // every second block is a ricochet block
        public const float RicochetCut = 0.5f;                 // a ricochet bolt deals the stopped shot's damage minus 50%
        public const float RicochetSpeed = 24f, RicochetLife = 4f;   // m/s and seconds: a red bolt you can dodge (a drone orb flies 10 m/s)
        public const float RicochetOut = 1.5f;                 // the bolt leaves the shield this far in front of the body
        // GDD-D128 (kr0 on the Review Desk: "the ricochet bullets look weird they should spray back"): a stopped shot returns as up to RicochetSpray bolts round the
        // shooter direction, the cut damage split into whole numbers (same total), at most RicochetMax alive per boss.
        public static int RicochetSpray = 3;                   // 1 = the single bolt of GDD-D105; a static so tests and kr0's A/B can flip it
        // GDD-D263 (kr0 2026-12-07, "it's like two streams now"): the bolts share a cone of RicochetConeDeg, one even slot each, shifted inside the slot by a hashed
        // jitter of up to RicochetJitter of the slot per volley, so a stream of stopped shots reads as one spread. A light shot's 2 damage makes 2 bolts, evenly placed.
        public const float RicochetConeDeg = 30f, RicochetJitter = 0.8f;
        public const float RicochetMobMul = 1f;               // GDD-D263: a red bolt hits a mob in its line for its own damage x this
        public const int RicochetMobCap = 2;                   // GDD-D263: mob kills a block's bolts can make; past it they fly through mobs
        public const int RicochetMax = 24;                     // red bolts alive per boss; a shot gets only the bolts that fit, at the cap the stopped shot is absorbed
        public const float CoreTime = 1.5f;                    // GDD-D147: was 2. When the block drops the vents open: core hits count double (BossWeakMul), armour ignored
        public const float LandFromNode = 18f;                 // wave 5: it lands this far from the uplink terminal, on the side away from the activating mech
        public const float LandMechClear = 12f;                // ... at least this far from every living mech
        public const float LandNodeClear = 8f;                 // ... and never on the terminal: no closer than this to it

        // ---- the dread kit (kr0 2026-11-18: "the juggernaut is way too easy. he should be much more terrifying"). Agent tuning (kr0 2026-11-15: tuning is
        // the crew's judgement); every number a tunable, every new hit has a tell of at least 0.8 s and a red ground mark. Live once it lands (Enemy.Dread).
        // The quake ring: from phase 2 it rears up and pounds the ground; a red ring the size of the wave shows the reach for the whole tell, then a shockwave
        // runs out to QuakeRingR. A jump or a dash clears it (mechs on the ground and not dashing are hit, once).
        public const int QuakeRingPhase = 2;
        public const float QuakeRingFirst = 10f, QuakeRingEvery = 13f, QuakeRingEveryRage = 8f;   // the first no sooner than this after it lands; then every 13 s (8 s enraged)
        public const float QuakeRingTell = 1.2f, QuakeRingR = 34f, QuakeRingSpeed = 22f, QuakeRingDmg = 20f;   // tell; reach 34 m at 22 m/s (1.5 s out); 20 (x DmgMul)
        // The leap slam: a mech LeapLo to LeapHi away (and within LeapRise of its floor) is leapt at. It crouches LeapTell with a red ring where it will land
        // (the mech's spot at the tell, fixed: moving out of it dodges), flies LeapAir (committed: a stagger no longer stops it once it is up), and lands
        // with LeapDmg within LeapR and the smash's shockwave (QuakeR, QuakeDmg); props within SmashBreakR break. Its core opens LeapCore after.
        public const float LeapLo = 16f, LeapHi = 42f, LeapRise = 10f;
        public const float LeapFirst = 8f, LeapEvery = 11f, LeapEveryRage = 7f;
        public const float LeapTell = 1.0f, LeapAir = 0.9f, LeapArc = 9f, LeapR = 7f, LeapDmg = 30f, LeapCore = 1.5f, LeapRecover = 0.8f, LeapRetry = 1f;
        // Enraged (phase 3): a charge that ends with a mech in the ground smash's 8 to 22 m goes straight into the smash's tell (chained), and a throw is a
        // volley of ThrowVolley drones, the next grab ThrowVolleyGap after a release.
        public const bool EnrageChain = true;
        public const int ThrowVolley = 2;
        public const float ThrowVolleyGap = 0.6f;
        // The wave-3 Juggernaut after the road smash: it leaps DeckLeapFirst after its landing on the rubble (the end of the 3 s guard), and the fallen span
        // burns: WreckCount fires along it, WreckR each, for WreckTime; after WreckArm (the tell: flames, an orange ring) a mech whose feet are in one (on
        // the ground or up to WreckHigh over it) takes WreckDmg (x DmgMul) every WreckEvery.
        public const float DeckLeapFirst = 3f;
        public const int WreckCount = 3;
        public const float WreckR = 5f, WreckTime = 18f, WreckArm = 0.8f, WreckEvery = 0.5f, WreckDmg = 4f, WreckHigh = 2.5f;

        // ---- GDD-D134 (Accepted 2026-11-18; with GDD-D133's switch on): the Juggernaut lands on the overpass deck on wave 3 and smashes the road.
        // Every number is the architect's; a test reads each one.
        public const float DeckMechClear = 12f;                // the span it lands on: its landing point at least this far from every living mech
        public const float DeckSmashFirst = 3f;                // the road smash comes no sooner than this after it lands
        public const float DeckSmashNear = 50f;                // ... and when a living mech comes this close (floor plan)
        public const float DeckSmashBy = 10f;                  // ... or this long after it lands, whichever is first
        public const float DeckSmashTell = 1.6f;               // the rear-up: both fists overhead, the whole span shaded red (then the span creaks HlTune.SpanCreakTime)
        public const float DeckCore = 2.5f;                    // it lands on the street with the stomp (BossStompDmg within BossStompR) and its chest core opens this long
        public const float DeckStreetSmashFirst = 3f;          // no deck (GDD-D134 fallback): it lands on the street and opens with a ground smash no sooner than this
        public const float DeckStreetOpenWindow = 5f;          // ... and holds its charge and grab for it this long after that (no mech in the smash's 8 to 22 m by then: it fights as usual)
        public const float DeckEase = 0.6f;                    // wave-3 ease: health and scrap x0.6 of the Uplink Juggernaut at that level (450, 810, 1071, 1224, 1377 since kr0 2026-11-18)
        public const float DeckBw = 25f;                       // Bandwidth on the kill (the Uplink Juggernaut pays HlTune.BwBoss)
        public const float DeckPhase2 = 0.5f;                  // two phases only: the second (pillar slam) at half health; no phase 3 (no enrage, no tick swarm)

        // ---- GDD-D147 (Proposed, built under ship-first 2026-11-19; kr0: "The juggernaut is still way too easy"): it reaches every pilot and gives
        // shorter openings (the windows above: BossWeakTime 3.0, SmashCore 1.8, CoreTime 1.5, BossRecover 0.7). Live once it lands (Dread); the wave-3
        // overpass Juggernaut (Deck3) takes only the windows. Every number the architect's, a tunable.
        // The rubble hurl: a mech HurlLo to HurlHi away in sight (a camping mech, GDD-D145, from HurlCampLo; the camping mech first, else the farthest,
        // ties by the lower Idx). HurlTell with a red ring on that mech that follows it until the last LobLock, then locks; then a slab flies as a Lob
        // and bursts like a thrown drone (LobDmgNear within LobNear, LobDmgFar within LobFar, x DmgMul). It needs no drone and ignores a Decoy (EX-8).
        public const float HurlLo = 30f, HurlHi = 70f, HurlCampLo = 12f;
        public const float HurlTell = 1.2f, HurlFirst = 5f, HurlEvery = 7f, HurlEveryRage = 5f, HurlRetry = 0.5f, HurlRecover = 0.4f;
        public const float HurlLead = 0f;   // reviewer F10: the slab's ring sits on the mech (no lead, unlike the drone throw's LobLead): the hurl punishes standing, not walking
        // The drone call: from phase 1 it roars CallTell (BossTell B 6), then CallSize riot drones land CallLo to CallHi round it, every CallEvery
        // (CallEveryRage enraged), at most CallMax of its drones alive. Called (EX-2, EX-3): no scrap, no Bandwidth, no kill stats, no Perfect or
        // Tandem pay; they fall with it, and it may grab and throw them.
        public const float CallTell = 1.0f, CallFirst = 8f, CallEvery = 16f, CallEveryRage = 11f, CallLo = 20f, CallHi = 30f;
        public const int CallSize = 2, CallMax = 3;   // kr0 report 6948eb75 ("reduce the number of drones also"): at most 3 called drones alive (was 4)
        public const int ChainPhase = 2;                       // the charge chains into the ground smash from this phase (was enraged only)
        public const float CampWaitMul = 2f;                   // against a camping mech its hurl, leap and smash waits run this many times as fast

        // ---- GDD-D147 (7), kr0 2026-11-20 ("If I'm next it for too long it should bash me and push me fast back"): the shoulder bash (RaidShoulder).
        // While a living mech stands within ShoulderNear of its centre on the floor plan (and within ShoulderRise of its height) a closeness count
        // climbs; out of range it falls ShoulderDrain times as fast; it is frozen while its weak points or chest core are open. At ShoulderDwell, from
        // its walk only, it drops its shoulder for ShoulderTell with a ShoulderR ring round its feet, then bashes: ShoulderDmg (x DmgMul) to every mech
        // inside ShoulderR, each pushed straight out ShoulderPush m in ShoulderPushTime s (siege treads: the damage, no push). A stagger or a Blackout
        // cancels the tell. Then ShoulderCd (ShoulderCdRage enraged), counted from the tell; the count starts again from 0. Live once it lands (Dread):
        // the Uplink and the wave-3 overpass Juggernaut, never the Warden. Every number the architect's, a tunable.
        public const float ShoulderNear = 9f, ShoulderRise = 12f /* exploit audit EX-5: was 8 (round 1: 4); every jet hop is hit (a jet peaks near 11 m), only a 14 m roof is out of reach */, ShoulderDwell = 2.0f, ShoulderDrain = 2f;
        public const float ShoulderTell = 0.7f, ShoulderR = 9.5f, ShoulderDmg = 16f, ShoulderPush = 16f, ShoulderPushTime = 0.35f;
        public const float ShoulderCd = 6f, ShoulderCdRage = 4f;
    }
}
