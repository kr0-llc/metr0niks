using Metr0niks.Core;

namespace Hardlight.Sim
{
    // Hardlight's own numbers: its geometry, mech, weapons and enemies. The rule numbers every prototype shares live in
    // Core's RulesProfile (ring, ATB, heat, combo, scrap, waves, levels, pods, garage). Units are visual metres and seconds.
    // Source: the GDD and tests/reference-sim/sim.js (T). Lengths are x6.25 (the GDD's 1.6 m mech is 10 m in that frame; MechScale 0.65 makes it 6.5 m).
    // Speeds use one factor, SpeedK = 8 / 4.4 = 1.82 (game-feel plan review, 2026-11-02), and the time of any
    // distance + speed pair is stretched so the distance still lands (dash, walker charge).
    public static class HlTune
    {
        public const float LenK = 6.25f;           // GDD length -> Hardlight metres
        public const float SpeedK = 1.82f;         // GDD speed -> Hardlight m/s

        // ---- district
        public const int Seed = 4;                 // Raid Lab seed 4
        public const int PropPay = 1, PropCap = 20; // GDD-D135 (Proposed): Dao pays 1 scrap a torn State board, up to 20 a pilot a raid
        public const int PropNewPay = PropPay + Collection.NewPosterBonus;   // GDD-D140 (Proposed): a new poster pays 10 in all; the 9 over PropPay bank on extract (Campaign.BankExtract)
        public const int StreetChunk = 12;         // street-level chunks (the mech fits through its own breach)
        public const int UpperChunk = 8;           // upper building walls
        public const int StreetBand = 12;          // grid rows 1..12 count as street level
        public const float SpanCreakTime = 1.2f, LandMechWindow = 0.75f;   // a span warns for at least this long; landings inside this window hurt a mech once (the largest hit)
        public const float BlocksAtBreak = 0.2f;   // GDD Destruction: a chunk breaks at 20% of its blocks lost (Wrecking crew counts those, sim.js:649)
        public const float CreakTime = 0.9f;       // an unsupported chunk creaks, then falls
        public const float FallGravity = 30f;
        public const float PillarHp = 150f;        // about one Perfect heavy, or 6 to 8 s of minigun
        public const float CapHp = 900f;
        public const float SpanHp = 2400f;
        public const float BlockHpPerVoxel = 1.2f, BlockHpMin = 120f, BlockHpMax = 700f;
        public const float PropHpMax = 200f;       // GDD-D121: an edge-band breakable (RaidLevel.Props) never holds more than one blow of the boss's plow (HlRoster.BossPlow)
        public const float LandEnemyDmg = 400f;    // a landing piece crushes what is under it
        public const float LandMechDmg = 30f;

        // ---- mech (GDD player x SpeedK; top speed 8 m/s from the ink PoC's feel)
        public const float MechSpeed = 8f;         // the default; a sweep (6 / 8 / 10) passes its own to new Raid(mechSpeed: ...), which hashes it
        public const float MechAccelTime = 0.5f;   // 0.4 to 0.6 s to top speed
        // kr0's call (2026-11-02): mechs a little smaller, then smaller again (0.8 -> 0.65, 6.5 m, claustrophobia fix C1). One knob: the player mech is this fraction of the old 10 m frame.
        // Everything that derives from the mech's size scales with it (radius, height, eye and chest height, the pile's reach,
        // the muzzle offsets, the enemy shots' hit box on the chest) and the view's model scale follows MechHeight. Enemies keep their size.
        public const float MechScale = 0.65f;
        public const float MechRadius = 2.4f * MechScale, MechHeight = 10f * MechScale, StepUp = 1.01f;   // StepUp is a voxel step: not size-derived
        public const float ChestY = 5f * MechScale;   // where enemy shots and charges aim, above the mech's feet
        // rad/s. T has legTurn 7 and torsoTurn 11 for a 1.6 m mech; a big mech turns slower, and the slower torso keeps
        // legs and torso visibly apart while strafing (fun criterion) and drives the juicer's torso-lag reticle
        public const float LegTurn = 7f * 0.6f, TorsoTurn = 5f;
        public const float Gravity = 30f;
        public const float DashSpeed = 22f, DashTime = 0.4f, DashHeat = 10f;
        // kr0's call (2026-11-02): Shift also dashes in the air, horizontally, no vertical gain; one air dash per airtime (back on landing);
        // it shares the dash cooldown and adds DashHeat like the ground dash. Jet (Space) stays the vertical boost.
        // GDD-D283 (kr0 2026-12-07, "allow users to run at the cost of accruing heat"): holding Shift after a ground dash keeps the mech running.
        // Run speed tapers with heat, RunTop m/s at heat 0 to RunFloor at 100 (front-loaded: Raid.RunSpeed) (a walk is MechSpeed 8); a run adds RunHeat a second (x the heat rating
        // and the legs' DashHeatMul) and heat does not drain while running, so a long run ends in the usual overheat.
        public const float RunTop = 16f, RunFloor = 10f, RunHeat = 8f;
        public const float JetVy = 20f, JetTime = 0.6f, JetGravity = 6f, JetCooldown = 1.2f, JetHeat = 10f, JetPush = 6f;
        // GDD-D284 (kr0 2026-12-09, research/2026-11-21-mech-map-camera-guide.md 3.5, "hard to run across roofs"): the ledge vault (Raid.tryLedgeVault).
        // A mech pushing into a ledge whose top is at most LedgeUp above its feet on the ground (one 3 m storey: roof tiers, parapets on a higher
        // roof, crates), or LedgeAir in the air (a jet that came up short), hops onto it: Vy to clear the lip by LedgeLift, at most once an airtime,
        // LedgeCd apart, no heat. Never for siege treads, overheated or shoved mechs. An air vault never lands above the last jet's own apex
        // (JetFromY + JetApex), so no roof becomes reachable that the jets could not already reach (roof camping unchanged).
        // kr0 2026-12-09 (round 2): a vault needs a firm push into the ledge (LedgePush 0.7 of the stick: within about 45 degrees of straight in), so a
        // pilot strafing along cover never pops over it; and a ledge must be LedgeDepth deep from its face at the lip's height, so window sills,
        // balconies and 1 m parapets never count (mechs climb roofs by jet; wall walking may come later as a frame's ability).
        public const float LedgeUp = 3.01f, LedgeAir = 1.5f, LedgeLift = 0.4f, LedgeCd = 0.4f, LedgePush = 0.7f, LedgeDepth = 2f;
        public const float EyeHeight = 7f * MechScale;   // torso / muzzle height above the feet

        // ---- minigun (GDD T.minigun): hitscan in M1
        public const float GunRate = 11f, GunDmg = 4f, GunSpread = 0.045f, GunHeat = 3.2f, GunRange = 220f;
        public const float GunStruct = 2f;         // structural share of one bullet

        // ---- heavy: pile-bunker on the GDD timing ring (T.ring, T.atb, T.pile)
        public const float PileDmg = 45f, PileHeat = 28f, PileReach = 1.8f * LenK * MechScale, PileCone = 0.55f, PileRetract = 1.5f;
        public const float PileStructPerfect = 150f, PileStructGood = 75f, PileStructMiss = 35f;
        public static float PileMult(Grade g) => g == Grade.Perfect ? 2f : g == Grade.Good ? 1f : 0.5f;
        public static float PileKnock(Grade g) => g == Grade.Perfect ? 3f * LenK : g == Grade.Good ? 1f * LenK : 0f;
        public const float KnockTime = 0.3f;
        public const float KnockStruct = 90f;      // a knocked body that hits a chunk
        public const float KnockPullDeg = 9f;      // the knock bends up to this many degrees toward a pillar in its cone
        public const float KnockPullRange = 22f, KnockPullCone = 30f;
        public const float StaggerTime = 1f, StaggerTaken = 0.5f;
        public const float GoodStun = 0.5f, GoodPileStun = 0.75f;   // GDD-D264 (kr0 accepted 2026-12-07): a Good heavy that connects staggers this long (a pile-bunker Good 0.75 s); never a boss
        public const float PileStun = 1.5f;   // GDD-D159: a pile-bunker Perfect that connects stuns (staggers) 1.5 s; the Juggernaut keeps StaggerTime

        // ---- enemies (GDD bot / loader roles)
        public const float DroneHp = 60f, DroneSpeed = 2.4f * SpeedK, DroneRadius = 1.6f, DroneHover = 8f;
        // GDD-D226 (Accepted, kr0 2026-11-30): the op 1 Uplink raid survivable for a new pilot who moves (alert 1 only, except FarResponseLift).
        public const float Alert1UplinkDamage = 0.75f;   // (4) every enemy's damage in an Uplink raid at alert 1, the Juggernaut and wave 5 included
        public const float SendHomeRadius = 40f;         // (3) at a splice response's first landing, earlier roster units this far from every mech lift off
        public const float FarResponseLift = 160f;       // (5) at the activation (every alert): splice-response units this far from every mech lift off (QA-3)
        public const float DroneHoverMax = 12f;   // Undercity polish P1 (2026-11-30, DP-1): a drone within its fire reach of its target flies at most this high over the target's floor, and leaves a roof that would hold it higher
        // Drone fire, prototype tuning (coordinator for kr0, 2026-11-02, reversible). Before: fire every 1.25 s (T), orbs at
        // 8.5 x 1.82 = 15.5 m/s, hit box 3.2 m round x 5.2 m half-height, no tell; the autopilot extracted 0 of seeds 4-8,
        // every point of damage from orbs. After: the numbers below; DroneShotDmg stays T's 7. Results on BOARD.md.
        public const float DroneSight = 10f * LenK, DroneRange = 6.5f * LenK, DroneFireEvery = 1.7f;   // GDD-D138: was 2.2
        public const float DroneShotSpeed = 10f,   /* GDD-D138: 12 tried, backed off (level-5 kiters died in 26 to 38 s) */ DroneShotDmg = 7f;
        // kr0 2026-12-01 (543ed50c): a drone orb no longer flies on forever. It leaves at DroneShotSpeed and loses speed and damage with the
        // distance it has flown, on a square curve (falloff = (flown / range)^2): about 92% at 30 m, 78% at the fire reach (DroneRange x 1.2 =
        // 48.75 m), DroneShotEndSpeed / DroneShotEndDmg of launch at DroneShotRange, where it is gone. DroneShotLife is now only a safety cap
        // (the range ends an orb at about 10 s); was 5 s, which at 10 m/s gave 50 m with no falloff.
        public const float DroneShotRange = 80f, DroneShotEndSpeed = 0.4f, DroneShotEndDmg = 0.4f, DroneShotLife = 12f;
        /// The orb's fade view starts this share of DroneShotRange before the end (kr0 2026-12-01 (543ed50c)); views only.
        public const float DroneShotFadeFrom = 0.7f;
        // Opening grace (answers review R2): a wave 1 drone holds fire this many seconds after its own landing, so the first
        // contact of a raid is a look at the street, not damage (an idle mech died in about 18 s at level 1). 0 = off. Wave 1 only.
        public const float OpeningGrace = 4f;     // GDD-D138: was 6
        // GDD-D138 (drone burst): from this level up a drone fires two orbs, DroneBurstGap apart (each with its own DroneTell and wind-up), then the normal cooldown.
        public const int DroneBurstFrom = 3;
        public const float DroneBurstGap = 0.6f;
        public const float CatchUpRange = 40f, CatchUpMul = 2f;   // GDD-D138: a trickle or Crackdown unit farther than this from its target hurries (see Raid.catchUp)
        public const float DroneWindUp = 0.45f;    // the drone holds still and tells before each orb
        public const float OrbHitR = 2.2f * MechScale, OrbHitHalfH = 4.5f * MechScale;   // the orb's hit box round the mech's chest
        public const float MarkedRange = 18f;      // one of the last of a wave closes in to this (pacing)
        public const float WalkerHp = 160f, WalkerSpeed = 1.3f * SpeedK /* GDD-D138: tried 1.6, backed off (the remeasure: level-1 ace died before wave 3 to walker rams) */, WalkerRadius = 2.6f, WalkerHeight = 7f;
        public const float WalkerEngage = 2.2f * LenK, WalkerTell = 0.5f, WalkerCharge = 1.8f, WalkerChargeSpeed = 5f * SpeedK;
        public const float WalkerDmg = 22f, WalkerShove = 1.5f * LenK, WalkerRecover = 0.8f, WalkerCooldown = 1.1f /* GDD-D138: was 1.5 */, WalkerMinigun = 0.5f;
        public const float EliteHp = 2f, EliteDmg = 1.4f /* GDD-D138: was 1.25 */, EliteScrap = 1.5f, EliteSize = 1.4f /* kr0 2026-12-07 (report a7cfcb5d, "slightly bigger"): was 1.3; the Elite rig scales to H, so art and sim stay one height */;
        public const float EliteCooldownMul = 0.5f;   // GDD-D138: an Elite walker's post-ram cooldown is halved (it tells and rams again as soon as it recovers)
        public const float DropHeight = 45f, DropGravity = 40f;
        public const int DroneScrapMin = 3, DroneScrapMax = 5, WalkerScrapMin = 8, WalkerScrapMax = 10;

        // kr0 2026-11-22 (playtest): mobs keep a margin past touching so they don't travel as one pile (RaidWorld.Spread). Inside the margin a pair
        // closes SpaceK of the gap a tick (soft, so a group spreads over about half a second instead of snapping).
        public const float SpaceGapBody = 3.5f, SpaceGapTick = 2.2f, SpaceGapDrone = 2.5f, SpaceK = 0.15f;

        // ---- waves (GDD T.waves; the boss slot holds an Elite walker until M4)
        public const float SpawnFar = 70f, SpawnNear = 46f, SpawnMaxPath = 115f;   // 60 to 100 m along the nav path when the band allows (was 90 to 150: on the 400 x 336 m district a moving player met the first walker after ~60 s, QA run 3 QA-3; target 25 to 35 s)
        public const float FirstWaveMin = 40f, FirstWaveMax = 90f;                 // wave 1 drops in sight of the insertion (first contact under 10 s)
        public const float CloseInAfter = 20f;      // seconds after the last drop that every enemy still alive is marked and closes in (dead air, QA pass 2026-11-03)
        public const float StragRange = 55f, StragAfter = 15f;   // a marked walker, Bulwark, sniper or boss this far from every mech for this long is dropped in again near them
        public const float StragNear = 35f, StragStall = 18f;   // QA-1: a marked walker, Bulwark or sniper that has not come within StragNear of any mech for StragStall seconds is dropped in again near them, even inside StragRange (smarter mobs round 3: 18, was 25)
        public const float StragNearDy = 10f;   // smarter mobs round 3: near also means within this much height (a hunter on a 16 m deck over the mech is not near)
        public const float StragDropLo = 42f, StragDropHi = 72f;   // a straggler is dropped in again this far from a mech (was 28 to 48 in the 192 m district)
        public const int MarkLast = 2;             // the last enemies of a wave get marked

        // ---- scrap
        // kr0's call (2026-11-02): a normal kill pays half its scrap; a Perfect heavy kill pays what a Perfect kill paid before (x2 on the base).
        public const float ScrapPick = 3f, ScrapPull = 30f;   // T scrapMagnet 3 x 6.25

        // ---- nav
        // Nav (Nav.cs, NavRules.cs): sized for the walker and Bulwark, which follow the flow field (5 x 5, 7 to 8 cells), not for the mech.
        // NavFoot = HalfFoot(walker r 2.6) = 2; NavMaxUp = NavStep x floor(StepUp); NavClear 11 holds the Bulwark's 8 cells with 3 spare (8 added 0.13 % nodes, kept 11).
        public const int NavStep = 2;
        public const int NavClear = 11, NavFoot = 2, NavMaxUp = 2, NavMaxDrop = 6;
        public const float FlowEvery = 0.5f;
        // Undercity pass C (the 768 x 512 map, coordinator's call 2026-11-23, not kr0's): a refresh costs about 12 ms there, so a broken chunk's nav
        // rebake and flow wait for the next multiple of FlowDirtyTicks (at most 0.1 s) instead of running on every tick with damage: on average
        // under 2 ms a tick even under steady destruction (about 0.4 ms a tick with none). Stateless (Tick only), so every peer agrees.
        public const int FlowDirtyTicks = 6;
        // ==== M2, the loop (BOARD.md "Hardlight M2, the loop: plan") ====

        // ---- garage and economy

        // ---- levels, by role (GF-2), per level above 1

        // ---- pods (replace M1's wave-clear repair)
        public const float PodMarker = 3f;
        public const float PodPathLo = 40f, PodPathHi = 85f, PodTake = 4.4f;   // x1.5 with the bigger district
        public const float EnemyPodHeal = 0.4f;    // an enemy taking a Repair pod heals this share (the Gardener vow raises only the pilot's PodHeal)
        public const float PodSeekHp = 0.5f;       // a drone goes for a pod below half health
        public const float PodGrabNear = 0f;       // a healthy drone also grabs a pod nearer to it than to any mech within this; 0 = off (tuned: at 20 m enemies stole about 55%)

        // ---- conditions and collapse scrap
        public const float ReinforcedHp = 1.5f, ReinforcedPillar = 1.15f, ReinforcedCollapseScrap = 2f;
        public const int CollapseScrapVoxels = 150, CollapseScrapMin = 2, CollapseScrapMax = 4;

        // ==== M3, Netsight (BOARD.md "Hardlight M3, Netsight: plan") ====
        // Bandwidth pacing (netsight redesign, GDD-D63 reworked): no passive fill; a raid earns about 200 to 280 in all after the x1.5 gains (GDD-D99), so 4 to 6 casts.
        public const float BandwidthMax = 100f;
        // Bandwidth gains x1.5 (GDD-D99): the Bw constants of every source live here. BwTandem: a Tandem chain (GDD-D98) pays each living pilot of the pair.
        public const float BwPerfect = 15f, BwWalker = 8f, BwDrone = 3f, BwChunk = 3f, BwSniper = 9f, BwBulwark = 9f, BwTick = 2f, BwBoss = 40f, BwTandem = 5f;
        // Co-op revive (G): the revived mech stands on the nav node nearest a point ReviveSide to the payer's right, no further than ReviveNear from the
        // payer and within ReviveFloor of its floor; with none, on the payer's own spot (the mechs push apart).
        public const float ReviveSide = 3f, ReviveNear = 3f, ReviveFloor = 2f;
        public const float BlackoutCost = 40f, BlackoutRadius = 24f, BlackoutTime = 10f;
        // GDD-D76/D77: a shut-off enemy cannot act. Bosses shut off for a fraction of the circle, once per circle; a late entrant for the circle's remaining time (at least BlackoutMinOff); an enemy that lands inside for at most BlackoutLandCap; all reboot with BlackoutGrace before they may fire.
        public const float BossBlackoutFrac = 0.3f, BlackoutMinOff = 0.5f, BlackoutLandCap = 3f, BlackoutGrace = 0.6f;
        // The hand's other three powers. Ping: enemies in the radius are revealed and marked, and take PingDmg times damage while it lasts.
        // Decoy: a hologram that drones and walkers inside DecoyRange walk toward (and do not shoot or charge at the mechs) for DecoyTime.
        // Supply: a pod lands at the point (nearest nav node); enemies race for it like any pod.
        public const float PingCost = 20f, PingTime = 8f, PingDmg = 1.25f;
        // Ping moved to the R key (kr0, QA fix round 1): it marks every enemy within PingRange (a km: the whole district) and has a short cooldown. PingSlot is the PilotInput.Power code for R.
        public const float PingRange = TraceRadius, PingCooldown = 3f, PingWaveRadius = 170f, PingWaveTime = 1.5f;   // the last two are the view's: how far and how long the ring wave runs
        public const byte PingSlot = 4;
        public const float DecoyCost = 25f, DecoyTime = 8f, DecoyRange = 60f, DecoyStop = 4f;
        public const float SupplyCost = 50f;
        public const float SupplyMechClear = 4f;   // a Supply (and any pod) lands at least this far, horizontally, from every living mech
        // GDD-D267 (kr0 2026-12-03, Netsight redesign): no brace. Bandwidth starts each mission at BwStart and refills BwRegen a second after BwRegenDelay
        // with neither Netsight view open; Netsight vision (X) drains VisionDrain a second and the map (M) MapDrain; at 0 both close (NetOut) until the
        // pilot lets go of both. Trace reveals mobs, cameras, vaults and pods within TraceRadius; their marks hold TraceHold s, then fade over TraceFade s (views).
        public const float BwStart = 50f, BwRegen = 2f, BwRegenDelay = 1f, VisionDrain = 2.5f, MapDrain = 1f;
        public const float TraceRadius = 80f, TraceHold = 12f, TraceFade = 8f;
        public const float VisionGrid = 2f, VisionNear = 6f, VisionFar = 90f;   // the vision cursor: snapped to a VisionGrid m grid, VisionNear to VisionFar m from the mech (view)

        // ---- new weapons
        public const int ShotgunPellets = 6; public const float ShotgunEvery = 0.55f, ShotgunDmg = 5f, ShotgunSpread = 0.42f, ShotgunRange = 30f, ShotgunHeat = 16f, ShotgunStruct = 1.5f;
        public const float BusterDmg = 70f, BusterRange = 160f, BusterBlast = 6f, BusterRecoil = 12f;
        public static float BusterStruct(Grade g) => g == Grade.Perfect ? 200f : g == Grade.Good ? 100f : 50f;

        // ---- Pack A items (plan A2). GDD lengths x Len (LenK x MechScale: the mech is 1.6 m in the GDD and MechHeight here, so Len follows the mech's size). Structure numbers are
        // chunk health (a pillar is 150): one plasma second is 112, a rail slug at most 60 a chunk, a mortar volley 160.
        public const float Len = LenK * MechScale;
        public const float PlasmaRate = 14f, PlasmaDmg = 3.2f, PlasmaRange = 5f * Len, PlasmaSpread = 0.03f, PlasmaHeat = 1f, PlasmaStruct = 8f;   // 4x the minigun's 2 a hit
        // The cutter is a held beam on the heavy arm: PlasmaCap seconds of beam from full, then a lockout until the meter has refilled at PlasmaRecharge seconds of beam a second (~2.7 s from empty).
        public const float PlasmaCap = 4f, PlasmaRecharge = 1.5f;
        public const float RailEvery = 1.1f, RailDmg = 34f, RailRange = 31f * Len, RailHeat = 24f, RailVoxels = 3, RailStructVoxel = 30f, RailStructCap = 60f;
        public const float WinchDmg = 20f, WinchRange = 8f * Len, WinchRangePerfect = 10f * Len, WinchStandoff = 7f;
        // GDD-D168, the reel: the launch latches for WinchLatch s; each RMB release is one pulse that yanks WinchPulseDist m at WinchPulseSpeed m/s
        // (a light enemy toward the mech, the mech toward a wall or a heavy enemy), WinchPulses a latch. The cable snaps past WinchSnap m (a Perfect's
        // reach plus one pulse: a build fact, hardlight.md). WinchGrace: RMB presses swallowed after the cable lets go (GF-4).
        public const float WinchLatch = 3f, WinchPulseDist = 8f, WinchPulseSpeed = 30f, WinchSnap = 49f, WinchGrace = 0.5f;
        public const int WinchPulses = 3, WinchMissPulses = 1;   // GDD-D170 (6): a Miss launch latches with one pulse
        public const float WinchLedgeDrop = 2.5f, WinchLedgeNear = 6f;   // GF-1 (build): the launch ray skips a perched sniper's own ledge (cells this close under and beside its feet)
        public const float WinchStunLock = 1.5f;                 // GDD-D170 (5): no winch stun again for this long after one ends
        public const float WinchStruct = 20f, WinchStructPerfect = 120f;   // a Perfect on a pillar tears it out whatever its health
        public const float MortarCd = 7f, MortarMin = 4f * Len, MortarMax = 14f * Len, MortarSplash = 1.7f * Len, MortarCentre = 30f, MortarEdge = 15f, MortarFlight = 0.8f, MortarGap = 0.3f, MortarHeat = 18f, MortarStruct = 80f;
        public const float VentCd = 10f, VentRadius = 4f * Len, VentSlow = 0.4f, VentTime = 3f, VentDmg = 8f;
        public const float NaniteDelay = 3f, NaniteRate = 2f, NaniteCue = 1f;   // NaniteCue: seconds of repair per NaniteRepair event

        // ---- the extraction point (GDD-D101): distances; the rule values (times, caps) are in RulesProfile
        public const float ZoneRadius = 70f;       // the zone at full size: a ring of 70 m around the terminal (= RaidGen.ExtractR; GDD-D282, kr0 2026-12-07 "even bigger"; 55 from 2026-11-16 (GDD-D122), 45, 30, 16 and 12 before). A district whose pad is smaller keeps its own (Raid.ZoneFull: the Foundry 55)
        public const float ZoneGrowTime = 8f;      // GDD-D103, D122, D173: the zone grows out of the terminal from 0 to ZoneRadius over 8 s after the activation (8.75 m/s at the rim for 70 m; 11 s before), full the tick the Juggernaut lands (BossLandDelay)
        public const float NightTime = 45f;        // GDD-D111 look: the district dims from day to night over this many seconds from the activation (Raid.NightBlend); a view value, no rule reads it
        public const float ZoneHeight = 12f;       // a standing mech counts as inside up to this far above or below the point's floor
        public const float ZoneAirCeiling = 24f;   // an airborne mech over the ring counts up to this far above its floor: a full jump-jet arc peaks about 15.5 m up (kr0 2026-11-11: "when i jump the timer stops")
        public const float TerminalReach = 7f;     // GDD-D103, D207: the uplink terminal stands on the point; a mech within 7 m of it in plan (was 4) can hold E to activate it
        public const float ExtractHold = 3f, ExtractLinger = 5f;   // GDD-D265: after an Uplink boss falls, HOLD E TO EXTRACT 3 s at the terminal, then a shared 5 s countdown (EXTRACTING 5) for everyone
        public const float TerminalLineY = 2f;     // GDD-D207: the console's point above the terminal's floor; the holder needs a clear line from its chest or head to it
        public const float TerminalReachUp = 8f;   // ... standing within 8 m above or below the terminal's floor, or in the air over it up to ZoneAirCeiling (a jump keeps the hold going)
        public const float ApproachLo = 40f, ApproachHi = 80f, ApproachLateral = 24f;   // the approach trickle lands 40 to 80 m ahead along the Route, within 24 m of it
        public const float TrickleLo = ZoneRadius + 25f, TrickleHi = 135f;  // the charge trickle lands 95 to 135 m from the terminal, 25 m outside the zone (GDD-D103, D280; 80 to 120 for the 55 m zone, 70 to 110 for 45, 30 to 60 before)
        public const float AroundLo = ZoneRadius + 20f, AroundHi = 125f;   // the rest of wave 5 lands 90 to 125 m around the terminal, 20 m past the full zone (GDD-D103, D280; 75 to 110 for the 55 m zone, 60 to 105 for 45, 45 to 90 for 30)
        public const float OutsideWiden = 2f;      // no node in a band: the band's far edge widens x2 once (never its near edge, so a drop never lands in the zone)
        public const float AroundFloor = 8f;                   // ... on nodes within 8 m of the point's floor height (the podium, not a roof)
        public const int TrailLo = 3, TrailHi = 5;             // scrap cubes per Route waypoint on the trail to the point
        public const float StillSample = 0.25f;                // GDD-D97: a mech's position is sampled every 0.25 s over the StillWindow
        public const float ChargeTickEvery = 1f;               // ChargeTick: once a second, and when the count inside changes
        // GDD-D116 (Proposed, kr0 2026-11-16: "like risk of rain 2"): the Juggernaut lands BossLandDelay after the activation on the spot fixed then (Raid.BossLandX/Z);
        // the charge counts from the landing, the zone still grows from the activation.
        public const float BossLandDelay = 8f;
        // GDD-D120 (Proposed, kr0: "the minor mobs accumulate too much"): at most Wave5Cap of wave 5's minors (all but its boss and the enraged tick swarm, the charge
        // trickle included) alive at once. Groups: the first Wave5First after the landing, the next when Wave5Refill or fewer are left or Wave5GroupGap after the last.
        public const int Wave5Cap = 6, Wave5Refill = 2;
        // GDD-D186 (kr0 2026-11-23, the First Light boss fight: "still ... too many mobs"): at level 1 (First Light) at most Wave5CapLow minors alive at once
        public const int Wave5CapLow = 4, Wave5LowLevels = 1;
        public const float Wave5GroupGap = 20f, Wave5First = 3f;
        // GDD-D200 (kr0 2026-11-24, decision card "Fewer adds in a solo boss fight"): solo only, round the Warden, fewer minors join the fight: at most
        // WardenSoloCap alive, the first WardenSoloFirst after the landing (not Wave5First), the next only once the last is down or WardenSoloGap after it (no early refill), and no Crackdown patrol lands in the fight (RaidCrackdown); the charge trickle (inside the same cap) waits WardenSoloFirst and drops every WardenSoloGap. The Warden and co-op are unchanged.
        public const int WardenSoloCap = 1; public const float WardenSoloGap = 45f, WardenSoloFirst = 100f;
        /// <summary>GDD-D120 and exploit note EX-1: true (the default) the charge trickle starts once wave 5's list is spent, alongside the boss, inside the same cap;
        /// false it waits for the boss's death (GDD-D112 as accepted). A switch for kr0's A/B; tests flip it and restore it.</summary>
        public static bool TrickleDuringCharge = true;

        // ---- Crackdown (GDD-D137, kr0 2026-11-18; RaidCrackdown): the State's pressure, always on, never cleared. Integer points.
        /// <summary>The switch: true in the game. Characterization pins recorded before Crackdown turn it off for their run and restore it.</summary>
        public static bool CrackdownOn = true;
        public const int CrackPerSecond = 1;        // raid time: points a second
        public const int CrackLateMul = 2;          // ... x2 once wave 4 is clear (the Uplink lit and on): the pressure to leave
        public const int CrackKillDrone = 1, CrackKillWalker = 3, CrackKillHeavy = 4, CrackKillElite = 6;   // noise per kill (drone and tick drone; walker; sniper and Bulwark; Elite). The boss: none
        public const int CrackChunk = 1, CrackSpan = 15, CrackAlert = 10, CrackBoard = 2;   // a broken chunk, a dropped span, a guarded site alerted, a torn propaganda board (GDD-D135)
        // GDD-D158 (Accepted, kr0 2026-11-21): one meter per op (OpProgress.Crack; the climb's own, CampaignSave.ClimbCrack); a raid starts at it
        // (RulesProfile.CrackStart). It never stops: tier 1 at CrackFirst, then a tier every CrackStep, with no top. The tables below are by tier
        // row 0..CrackTableTop; past the top row only the stat scale grows (CrackRow clamps).
        public const int CrackMax = int.MaxValue / 2;   // a guard, not a top (= CampaignSave.MaxCrack, test-pinned)
        public const int CrackFirst = 300, CrackStep = 750;
        public const int CrackTableTop = 12;
        public static readonly float[] CrackEvery = { 0f, 40f, 30f, 24f, 18f, 12f, 10f, 10f, 10f, 10f, 10f, 10f, 10f };   // seconds between patrols, by tier row (0: none)
        public static readonly int[] CrackCredits = { 0, 1, 4, 6, 10, 12, 15, 18, 21, 24, 27, 30, 33 };   // a patrol's budget, by tier row (CrackGroupPlan)
        public static readonly int[] CrackCap = { 0, 2, 3, 4, 5, 6, 6, 7, 7, 8, 8, 8, 8 };                // patrol units alive at most, by tier row
        public static readonly int[] CrackElites = { 0, 0, 0, 0, 1, 1, 1, 2, 2, 2, 3, 3, 3 };             // patrol Elites alive at most, by tier row
        public const int CrackMaxGroup = 3;                                   // never more than 3 units a patrol (GDD-D158 (3))
        public const int CrackCostDrone = 1, CrackCostWalker = 3, CrackCostBulwark = 4, CrackCostElite = 6;
        public const int CrackUpgradeFrom = 5;                                // from tier 5 spare credits upgrade units, never add one
        public const int CrackScaleFrom = 5;                                  // from tier 5 every enemy but the boss lands tougher
        public const float CrackHpStep = 0.08f, CrackDmgStep = 0.06f;         // x (1 + step x (tier - 4)) on health and damage, from CrackScaleFrom
        public const int CrackWaveExtraFrom = 6, CrackWaveExtraMax = 3, CrackWaveWalkerFrom = 8;   // extra wave mobs: +1 every 2 tiers from 6, at most 3; walkers from 8
        public const float CrackFirstMin = 30f;     // game-feel GF-5: no patrol lands in a raid's first 30 s, whatever the start tier
        /// <summary>The tier of a meter at pts: 0 below CrackFirst, then 1 + one a CrackStep, with no top. Pure; the HUD, the report and the stop
        /// cards read it too.</summary>
        public static int CrackTierOf(int pts) => pts < CrackFirst ? 0 : 1 + (pts - CrackFirst) / CrackStep;
        /// <summary>The meter's points at the start of a tier (0 for tier 0).</summary>
        public static int CrackTierAt(int tier) => tier <= 0 ? 0 : CrackFirst + (tier - 1) * CrackStep;
        /// <summary>How far a meter at pts is from its tier's threshold to the next one, 0..1 (the HUD bar).</summary>
        public static float CrackTierShare(int pts)
        {
            int tier = CrackTierOf(pts);
            int lo = CrackTierAt(tier), span = tier == 0 ? CrackFirst : CrackStep;
            return System.Math.Max(0f, System.Math.Min(1f, (pts - lo) / (float)span));
        }
        /// <summary>The table row of a tier: the tier, at most CrackTableTop.</summary>
        public static int CrackRow(int tier) => tier <= 0 ? 0 : tier >= CrackTableTop ? CrackTableTop : tier;
        // GDD-D179 (kr0 2026-11-23: "mobs should have less health in lower crackdown levels"): every mob but a boss lands with this share of its
        // health at tiers 0, 1 and 2; full health at tiers 3 and 4; D158's growth from tier 5 (CrackHpMul).
        public static readonly float[] CrackLowHp = { 0.7f, 0.8f, 0.9f };
        // kr0 2026-12-01 (report 879b0221: "first light ... should be easier. liberation should have shorter waves. mobs less health too"): every
        // mob but a boss lands in a Liberation with this share of its health, and waves 3 to 5 field this share of their drones, walkers, snipers,
        // ticks and Bulwarks (rounded up, one at least; Elites and the First Light lessons, waves 1 and 2, stay as they are: the hint says "4 drones").
        public const float LibHpMul = 0.75f, LibCountMul = 0.75f;
        public const int LibCountFromWave = 3;
        public static int LibCount(int n) => n > 0 ? System.Math.Max(1, (int)System.Math.Ceiling(n * LibCountMul - 1e-4f)) : 0;
        /// <summary>The health factor every enemy but the boss lands with at this tier: GDD-D179's share below tier 3 (CrackLowHp), 1 at tiers 3
        /// and 4, and GDD-D158's growth from tier 5. The damage factor: 1 below tier 5, then D158's growth.</summary>
        public static float CrackHpMul(int tier) => tier < 0 ? CrackLowHp[0] : tier < CrackLowHp.Length ? CrackLowHp[tier] : tier < CrackScaleFrom ? 1f : 1f + CrackHpStep * (tier - (CrackScaleFrom - 1));
        public static float CrackDmgMul(int tier) => tier < CrackScaleFrom ? 1f : 1f + CrackDmgStep * (tier - (CrackScaleFrom - 1));
        /// <summary>The extra mobs a wave fields at this tier: +1 every 2 tiers from tier 6, at most 3.</summary>
        public static int CrackWaveExtra(int tier) => tier < CrackWaveExtraFrom ? 0 : System.Math.Min(CrackWaveExtraMax, (tier - (CrackWaveExtraFrom - 2)) / 2);

        /// <summary>A patrol's units at this tier (queue codes, strongest first: 2 Elite walker, 5 Bulwark, 1 walker, 0 drone), at most n
        /// (the room left under the caps) and CrackMaxGroup. The tier's credits buy strongest first, Elites only while fewer than the row's
        /// CrackElites live (elitesAlive); from CrackUpgradeFrom the spare credits upgrade the weakest unit (drone to walker to Bulwark to
        /// Elite) and never add one. Pure; returns the count written to kinds (length 3 or more).</summary>
        public static int CrackGroupPlan(int tier, int n, int elitesAlive, byte[] kinds)
        {
            int row = CrackRow(tier);
            n = System.Math.Min(n, CrackMaxGroup);
            if (row == 0 || n <= 0) return 0;
            int credits = CrackCredits[row], eliteRoom = CrackElites[row] - elitesAlive, k = 0;
            while (k < n)
            {
                if (eliteRoom > 0 && credits >= CrackCostElite) { kinds[k++] = 2; credits -= CrackCostElite; eliteRoom--; }
                else if (credits >= CrackCostWalker) { kinds[k++] = 1; credits -= CrackCostWalker; }
                else if (credits >= CrackCostDrone) { kinds[k++] = 0; credits -= CrackCostDrone; }
                else break;
            }
            if (tier >= CrackUpgradeFrom)
                for (bool up = true; up;)
                {
                    up = false;
                    for (int rank = 0; rank < 3 && !up; rank++)   // the weakest first: drones, then walkers, then Bulwarks
                    {
                        byte from = rank == 0 ? (byte)0 : rank == 1 ? (byte)1 : (byte)5;
                        byte to = rank == 0 ? (byte)1 : rank == 1 ? (byte)5 : (byte)2;
                        int cost = CrackCost(to) - CrackCost(from);
                        if (credits < cost || (to == 2 && eliteRoom <= 0)) continue;
                        for (int i = 0; i < k; i++) if (kinds[i] == from) { kinds[i] = to; credits -= cost; if (to == 2) eliteRoom--; up = true; break; }
                    }
                }
            // strongest first (insertion sort on a group of at most 3)
            for (int i = 1; i < k; i++) for (int j = i; j > 0 && CrackCost(kinds[j]) > CrackCost(kinds[j - 1]); j--) { byte s = kinds[j]; kinds[j] = kinds[j - 1]; kinds[j - 1] = s; }
            return k;
        }
        /// <summary>A queue code's patrol cost (CrackGroupPlan).</summary>
        public static int CrackCost(byte code) => code == 2 ? CrackCostElite : code == 5 ? CrackCostBulwark : code == 1 ? CrackCostWalker : CrackCostDrone;
        public const float CrackLeash = 160f;       // a patrol unit this far from every living mech lifts off (no scrap)

        // ---- GDD-D145 (Proposed, built under ship-first 2026-11-19): riot drones fight as a squad and punish a pilot who stands still (RaidSquad).
        // The architect's numbers, amended by the exploit-hunter's plan findings (EX-1, EX-4, EX-5, EX-6; orchestrator 2026-11-19). Every one a tunable.
        public const float SquadThink = 0.5f;       // each drone re-plans this often (offset by its Id), never per frame
        public const int SquadRays = 4;             // at most this many sight rays in one drone's decision (cover search, peek search)
        public const float SquadArc = 200f;         // degrees: a squad's slots spread across this arc round its mech, centred on the squad's mean bearing
        public const float SquadSlotK = 0.8f;       // the slots sit at this share of DroneRange from the mech
        public const float SquadFireGap = 0.2f;     // the starts of wind-ups at one mech are at least this far apart (reviewer F1: nobody holds a turn)
        public const float CoverStep = 10f;         // cover candidates: this far to the drone's sides and back, at its height
        public const float CoverHoldLo = 1.0f, CoverHoldHi = 1.6f;   // held in cover this long (raid Rng), then it peeks
        public const float CoverCd = 4f;            // EX-4: counted from the end of the peek: at most one hide per CoverCd
        public const float CoverMax = 3f;           // EX-6: cover and peek together never last longer than this; then the ordinary hunt
        public const int CoverShare = 3;            // EX-4: at most floor(n / CoverShare) of a squad of n hidden at once (a squad of 1 or 2 never hides)
        public const float CoverSpeed = 12f;        // m/s: a drone darting to cover or popping out (a mech walks at 8, dashes at 22)
        public const float SlotRush = 6f, SlotSpeedMul = 1.5f;   // a drone farther than this from its slot flies there at SlotSpeedMul x its speed (6.6 m/s, under a mech's 8); nearer, it strafes round the slot
        // Camping (EX-1: a trailing window, the GDD-D97 ring pattern, so a dash-hop does not reset it): positions sampled every StillSample over
        // CampWindow; a mech whose samples have stayed within CampBox of where it stands now for CampAfter is camping (CampAfterZone inside the
        // charging extraction zone, EX-5). A Decoy does not pause it (EX-8).
        public const float CampWindow = 12f, CampBox = 9f, CampAfter = 5f, CampAfterZone = 10f;   // CampBox: GDD-D157 (1), 9 m (was 14; Proposed, built 2026-11-21)

        // ---- GDD-D146 (Proposed, ship-first): the police walker sprints and stomps (RaidWalker). Its walk is unchanged (WalkerSpeed).
        public const float SprintLo = 20f, SprintHi = 40f;   // in sight this far away (a camping mech: any range in sight beyond WalkerEngage); reviewer F5: 40 (was 55), so every sprint can land
        public const float SprintTell = 0.7f, SprintSpeed = 3.2f * SpeedK, SprintTime = 4.6f, SprintTurn = 1.0f;   // 5.82 m/s, under the mech's 8; 4.6 s (was 3) covers 26.8 m + WalkerEngage 13.75 = 40.5 m, past SprintHi
        public const float SprintRecover = 0.6f, SprintCd = 7f, SprintCdElite = 4.5f;
        public const float StompR = 7.5f, StompFront = 45f, StompTell = 0.6f, StompSpeed = 25f, StompDmg = 14f, StompRecover = 0.8f, StompCd = 5f;   // outside its front +-StompFront degrees; the ring runs out at StompSpeed; a jump or a dash clears it; the 4 m ledge rule of every quake applies (EX-7)

        // ---- GDD-D149 (Proposed, built under ship-first 2026-11-20; kr0: "They should work like packs of wolves and try to avoid getting camped"):
        // police walkers hunting one mech are its pack (RaidPack). Built on the drone squad's pattern: a think every PackThink offset by Id, at most
        // LurkRays sight rays a think. The walker's own speeds, ram, sprint and stomp numbers are unchanged.
        public const float PackThink = 0.5f;           // each walker re-plans this often (offset by its Id)
        public const float PackRingR = 16f;            // a flanker's place: this far from the mech ...
        public const float PackFlankDeg = 75f;         // ... the first this many degrees to one side of the lead's bearing, the second to the other, the third straight behind
        public const float PackFlankCos = 0.25881905f, PackFlankSin = 0.96592583f;   // cos and sin of PackFlankDeg, as constants (no trig in the rule)
        public const float PackSlotMax = 4f;           // a flanker that has tried for its place this long fights as the lead does
        public const float PackSlotNear = 3f;          // within this of its place it has reached it
        public const float PackFlankFrom = 40f;        // the architect's: a flanker takes its place only within this of the mech (farther, it follows the flow like the lead)
        public const float PackRamGap = 0.8f;          // no two ram tells at one mech start closer than this
        public const float RoofRise = 4f;              // a mech this far or more above a walker's floor is out of ram reach ...
        public const float RoofAfter = 1.0f;           // ... and once it has stood there this long, the walker lurks
        public const float RoofClear = 0.5f;           // back within RoofRise of its floor this long: the lurker rushes (in sight) or hunts again
        public const float LurkStep = 12f;             // a lurk spot: on its own floor, this far off, out of the mech's sight
        public const int LurkRays = 4;                 // at most this many sight rays in one walker's think
        public const float LurkFar = 28f;              // no spot: it backs off straight away from the mech until this far off or out of sight
        public const float LurkMax = 8f, LurkRest = 6f;   // review round 1 (5): a lurker seen this long in all gives up and hunts, and does not lurk again for LurkRest
        public const float LurkReplan = 6f;            // review round 1 (6): a lurker re-plans (or ends at LurkHold) only once the mech has moved this far from where it stood
        public const float LurkSwitchR = 30f;          // exploit audit EX-4: a lurker that sees a grounded mech this near hunts it instead
        public const float LurkHold = 40f;             // the architect's: a lurker whose mech is farther than this follows the flow again (the mech walked off over the roofs)
        public const float PackCallAfter = 10f, PackCallEvery = 15f;   // a mech up out of reach this long with a lurking pack has its pack call drones; again every PackCallEvery while it stays up
        public const int PackCallSize = 2, PackCallMax = 2;            // two riot drones a call, at most two called by one pack alive (Called: they pay nothing)
        public const int PackCallsPerWave = 2;                          // GDD-D155: calls a pack makes in one wave
        public const float Wave4Lull = 6f; public const int Wave4Groups = 3, CrackWaveCap = 2;   // GDD-D155: wave 4's lull between groups; patrols alive at most before the Uplink lights
        public const float PackCallLo = 20f, PackCallHi = 30f;         // they land this far from the mech
    }
    // GDD-D229 (Accepted, kr0 2026-11-30): the Uplink director's numbers (RaidDirector). Architect defaults, tuned on QaUplinkDamageProbe.
    public static class DirTune
    {
        // (1) credits a second = base x D x N, in thousandths: base 1.0 at alert 1 + 0.25 an alert; D = 1 + P / DPts capped at DCap; N = 1 + 0.5 a pilot past the first
        public const int BaseMilli = 1000, BasePerAlertMilli = 250, DPts = 900, DCapMilli = 3000, NPerPilotMilli = 500;
        public const int BankA1 = 60, BankPerAlert = 20;     // the bank cap (x N; or the dearest unlocked card's cost if higher)
        public const int StartA1 = 5, StartLater = 20;       // credits at the drop: alert 1, alert 2 and up
        // (2) the cards: riot drone, Police walker, rooftop sniper, Elite walker (cost, weight)
        public const int DroneCost = 10, DroneWeight = 4, WalkerCost = 30, WalkerWeight = 2, SniperCost = 40, SniperWeight = 1, EliteCost = 100, EliteWeight = 1;
        public const int WalkersMax = 3;                     // walkers in one group
        public const int SniperFromTier = 2, SniperFromAlert = 3, EliteFromTier = 4, EliteFromAlert = 4;
        public const int TooCheap = 6;                       // (3) a card whose cost x 6 is below the credits leaves the set (unless that empties it)
        public static int GroupCap(int alert) => alert <= 1 ? 3 : alert <= 3 ? 4 : 5;   // (4)
        // (5) timing
        public const float FirstA1 = 15f, FirstLater = 8f, AfterGroup = 6f;
        public static float AfterFail(int alert) => alert <= 1 ? 10f : alert == 2 ? 8f : 6f;
        // (6) stream units alive a pilot: before the first splice, until the third, from it; + 1 from Crackdown tier 3, never past AliveMax
        public static int AliveCap(int alert, int col) => alert <= 1 ? (col == 0 ? 2 : col == 1 ? 3 : 4) : alert == 2 ? (col < 2 ? 3 : 4) : 3 + col;
        public const int AliveCrackTier = 3, AliveMax = 5;
        // (7) landing
        public const float LandLo = 35f, LandHi = 60f, LandCos = 0.5f, LandMechClear = 30f, Ring = 4f, Widen = 1.5f;   // Widen: the last pass's far edge when the ring has no spot (by the terminal, whose full zone takes no landing)
        public const float OpenerLo = 40f, OpenerHi = 60f; public const int OpenerDrones = 2, OpenerCost = 20;
        // (8) the splice-response hold
        public const float HoldNear = 80f, HoldMax = 45f;
    }
}
