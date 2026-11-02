namespace Hardlight.Sim
{
    // Every Hardlight Raid number, in one place for game-feel and kr0. Units are visual metres and seconds.
    // Source: the GDD and tests/reference-sim/sim.js (T). Lengths are x6.25 (the GDD's 1.6 m mech is a 10 m mech here).
    // Speeds use one factor, SpeedK = 8 / 4.4 = 1.82 (game-feel plan review, 2026-11-02), and the time of any
    // distance + speed pair is stretched so the distance still lands (dash, walker charge).
    public static class HlTune
    {
        public const int Hz = 60;
        public const float Dt = 1f / Hz;
        public const float LenK = 6.25f;           // GDD length -> Hardlight metres
        public const float SpeedK = 1.82f;         // GDD speed -> Hardlight m/s

        // ---- district
        public const int Seed = 4;                 // Raid Lab seed 4
        public const int StreetChunk = 12;         // street-level chunks (the mech fits through its own breach)
        public const int UpperChunk = 8;           // upper building walls
        public const int StreetBand = 12;          // grid rows 1..12 count as street level
        public const float CreakTime = 0.9f;       // an unsupported chunk creaks, then falls
        public const float FallGravity = 30f;
        public const float PillarHp = 150f;        // about one Perfect heavy, or 6 to 8 s of minigun
        public const float CapHp = 900f;
        public const float SpanHp = 2400f;
        public const float BlockHpPerVoxel = 1.2f, BlockHpMin = 120f, BlockHpMax = 700f;
        public const float LandEnemyDmg = 400f;    // a landing piece crushes what is under it
        public const float LandMechDmg = 30f;

        // ---- mech (GDD player x SpeedK; top speed 8 m/s from the ink PoC's feel)
        public const float MechSpeed = 8f;         // the default; a sweep (6 / 8 / 10) passes its own to new Raid(mechSpeed: ...), which hashes it
        public const float MechAccelTime = 0.5f;   // 0.4 to 0.6 s to top speed
        // kr0's call (2026-11-02): mechs a little smaller. One knob: the player mech is this fraction of the old 10 m frame (8 m).
        // Everything that derives from the mech's size scales with it (radius, height, eye and chest height, the pile's reach,
        // the muzzle offsets, the enemy shots' hit box on the chest) and the view's model scale follows MechHeight. Enemies keep their size.
        public const float MechScale = 0.8f;
        public const float MechRadius = 2.4f * MechScale, MechHeight = 10f * MechScale, StepUp = 1.01f;   // StepUp is a voxel step: not size-derived
        public const float ChestY = 5f * MechScale;   // where enemy shots and charges aim, above the mech's feet
        public const float MechArmor = 100f;
        public const float WaveRepair = 0.4f;      // M1 stand-in UNTIL M2 PODS: a wave clear restores 40% of max armour (T: one Field repair pod a wave, 40%)
        // rad/s. T has legTurn 7 and torsoTurn 11 for a 1.6 m mech; a 10 m mech turns slower, and the slower torso keeps
        // legs and torso visibly apart while strafing (fun criterion) and drives the juicer's torso-lag reticle
        public const float LegTurn = 7f * 0.6f, TorsoTurn = 5f;
        public const float Gravity = 30f;
        public const float DashSpeed = 22f, DashTime = 0.4f, DashCooldown = 1.3f, DashHeat = 10f;
        // kr0's call (2026-11-02): Shift also dashes in the air, horizontally, no vertical gain; one air dash per airtime (back on landing);
        // it shares the dash cooldown and adds DashHeat like the ground dash. Jet (Space) stays the vertical boost.
        public const float JetVy = 20f, JetTime = 0.6f, JetGravity = 6f, JetCooldown = 1.2f, JetHeat = 10f, JetPush = 6f;
        public const float EyeHeight = 7f * MechScale;   // torso / muzzle height above the feet

        // ---- minigun (GDD T.minigun): hitscan in M1
        public const float GunRate = 11f, GunDmg = 4f, GunSpread = 0.045f, GunHeat = 3.2f, GunRange = 220f;
        public const float GunStruct = 2f;         // structural share of one bullet
        public const float HeatDrain = 20f, HeatLockout = 3f;

        // ---- heavy: pile-bunker on the GDD timing ring (T.ring, T.atb, T.pile)
        public const float AtbFill = 6f;
        public const float RingTarget = 1.0f;      // the ring meets the crosshair 1.0 s after the press
        public const float RingPerfect = 0.086f;   // +- s (0.05 x 72 px / 42 px)
        public const float RingGood = 0.31f;       // +- s (0.18 x 72 / 42)
        public const float RingAutoMiss = RingTarget + RingGood;   // 1.31 s: closed without a release
        public const float PileDmg = 45f, PileHeat = 28f, PileReach = 1.4f * LenK * MechScale, PileCone = 0.55f, PileRetract = 1.5f;
        public const float PileStructPerfect = 150f, PileStructGood = 75f, PileStructMiss = 35f;
        public static float PileMult(Grade g) => g == Grade.Perfect ? 2f : g == Grade.Good ? 1f : 0.5f;
        public static float PileKnock(Grade g) => g == Grade.Perfect ? 3f * LenK : g == Grade.Good ? 1f * LenK : 0f;
        public const float KnockTime = 0.3f;
        public const float KnockStruct = 90f;      // a knocked body that hits a chunk
        public const float KnockPullDeg = 9f;      // the knock bends up to this many degrees toward a pillar in its cone
        public const float KnockPullRange = 22f, KnockPullCone = 30f;
        public const float StaggerTime = 1f, StaggerTaken = 0.5f;
        public const int ComboMax = 4; public const float ComboDecay = 16f, ComboStep = 0.1f, ComboAtbAt4 = 0.25f;

        // ---- enemies (GDD bot / loader roles)
        public const float DroneHp = 60f, DroneSpeed = 2.4f * SpeedK, DroneRadius = 1.6f, DroneHover = 8f;
        // Drone fire, prototype tuning (coordinator for kr0, 2026-11-02, reversible). Before: fire every 1.25 s (T), orbs at
        // 8.5 x 1.82 = 15.5 m/s, hit box 3.2 m round x 5.2 m half-height, no tell; the autopilot extracted 0 of seeds 4-8,
        // every point of damage from orbs. After: the numbers below; DroneShotDmg stays T's 7. Results on BOARD.md.
        public const float DroneSight = 10f * LenK, DroneRange = 6.5f * LenK, DroneFireEvery = 2.2f;
        public const float DroneShotSpeed = 10f, DroneShotDmg = 7f, DroneShotLife = 5f;
        // Opening grace (answers review R2): a wave 1 drone holds fire this many seconds after its own landing, so the first
        // contact of a raid is a look at the street, not damage (an idle mech died in about 18 s at level 1). 0 = off. Wave 1 only.
        public const float OpeningGrace = 6f;
        public const float DroneWindUp = 0.45f;    // the drone holds still and tells before each orb
        public const float OrbHitR = 2.2f * MechScale, OrbHitHalfH = 4.5f * MechScale;   // the orb's hit box round the mech's chest
        public const float MarkedRange = 18f;      // one of the last of a wave closes in to this (pacing)
        public const float WalkerHp = 160f, WalkerSpeed = 1.3f * SpeedK, WalkerRadius = 2.6f, WalkerHeight = 7f;
        public const float WalkerEngage = 2.2f * LenK, WalkerTell = 0.5f, WalkerCharge = 1.8f, WalkerChargeSpeed = 5f * SpeedK;
        public const float WalkerDmg = 22f, WalkerShove = 1.5f * LenK, WalkerRecover = 0.8f, WalkerCooldown = 1.5f, WalkerMinigun = 0.5f;
        public const float EliteHp = 2f, EliteDmg = 1.25f, EliteScrap = 1.5f, EliteSize = 1.3f;
        public const float DropHeight = 45f, DropGravity = 40f;
        public const int DroneScrapMin = 3, DroneScrapMax = 5, WalkerScrapMin = 8, WalkerScrapMax = 10;

        // ---- waves (GDD T.waves; the boss slot holds an Elite walker until M4)
        public static readonly int[][] Waves = { new[] { 3, 0, 0 }, new[] { 4, 1, 0 }, new[] { 4, 0, 1 }, new[] { 6, 2, 0 }, new[] { 5, 1, 1 } };   // drones, walkers, elites
        public const float WaveStagger = 0.8f, WaveBreather = 3f, ExtractDelay = 1.4f;
        public const float SpawnFar = 60f, SpawnNear = 36f, SpawnMaxPath = 100f;   // 60 to 100 m along the nav path when the band allows
        public const float FirstWaveMin = 40f, FirstWaveMax = 90f;                 // wave 1 drops in sight of the insertion (first contact under 10 s)
        public const int MarkLast = 2;             // the last enemies of a wave get marked

        // ---- scrap
        // kr0's call (2026-11-02): a normal kill pays half its scrap; a Perfect heavy kill pays what a Perfect kill paid before (x2 on the base).
        public const float NormalKillScrap = 0.5f;
        public const float ScrapMagnet = 3f * LenK, ScrapPick = 3f, ScrapPull = 30f;   // T scrapMagnet 3 x 6.25

        // ---- nav
        public const int NavStep = 2;
        public const int NavClear = 11, NavFoot = 2, NavMaxUp = 2, NavMaxDrop = 6;
        public const float FlowEvery = 0.5f;
        // ==== M2, the loop (BOARD.md "Hardlight M2, the loop: plan") ====

        // ---- garage and economy
        public const float PriceScale = 1.75f;     // GDD prices, upgrades and repairs x this (a Common after the first extract, a Rare after 2 or 3)
        public const float UpgradeDmg = 0.1f;      // +10% damage per Mk above I (GDD-D23)
        public const float WearShare = 0.1f;       // wear per extract = this x damage taken / max armour (GDD-D18)
        public const float MagnetPartRange = 44f;  // the Salvage magnet's pull
        public const int DeathResetLevel = 1;      // NC-4 / GF-7: a death returns the climb here (kr0 may playtest level - 1)
        public const int MaxLevel = 5, MaxBank = 1000000;

        // ---- levels, by role (GF-2), per level above 1
        public const float LvWalkerCount = 0.35f, LvWalkerHp = 0.2f, LvDroneCount = 0.15f, LvDroneHp = 0.1f, LvDmg = 0.08f;   // plan LvDmg 0.15; tuned (BOARD.md sweep)
        public const float LvScrap = 0.2f;         // EX-2 default (the GDD says +10%)
        public const int DroneCap = 6;             // drones a wave, whatever the level

        // ---- pods (replace M1's wave-clear repair)
        public const float PodExtra = 0.4f;        // chance of a second pod a wave (from level 3: always)
        public const int PodTwoFrom = 1;           // plan: 3 (a 40% second pod before it); tuned to 1 so level 1 is survivable (see BOARD.md)
        public const float PodWindowLo = 1.5f, PodWindowHi = 6f, PodMarker = 3f, PodFall = 30f;
        public const float PodPathLo = 25f, PodPathHi = 55f, PodTake = 4.4f;
        public const float PodRepairOdds = 0.7f, PodHeal = 0.5f, OverclockMul = 2f, OverclockTime = 15f;
        public const float PodSeekHp = 0.5f;       // a drone goes for a pod below half health
        public const float PodGrabNear = 0f;       // a healthy drone also grabs a pod nearer to it than to any mech within this; 0 = off (tuned: at 20 m enemies stole about 55%)

        // ---- contracts and conditions
        public const int ContractSpans = 2, ContractChunks = 12;
        public const float ContractPay = 35f;      // x the level's scrap scale, to every living mech
        public const float ReinforcedHp = 1.5f, ReinforcedPillar = 1.15f, ReinforcedCollapseScrap = 2f;
        public const float HeatWaveDrain = 0.7f, HeatWaveAtb = 1.15f;
        public const float ScrapStormMul = 1.3f;
        public const int CollapseScrapVoxels = 150, CollapseScrapMin = 2, CollapseScrapMax = 4;

        // ---- Extract or Overtime
        public const float ChooseTime = 6f, OvertimeScrap = 1.5f;

        // ==== M3, Netsight (BOARD.md "Hardlight M3, Netsight: plan") ====
        public const float BandwidthMax = 100f, BwKill = 4f, BwPerfect = 10f, BwChunk = 3f;
        public const float BlackoutCost = 40f, BlackoutRadius = 24f, BlackoutTime = 10f, BlackoutSight = 15f;
        public const float MarkCost = 30f, MarkRange = 12f, MarkHp = PileStructMiss;   // a marked pillar (35, the plan said "at most 40"): one heavy of any grade or 1.6 s of minigun
        public const float BraceDamage = 0.5f;     // co-op: the mech in the map takes half damage and does not move

        // ---- new weapons
        public const int ShotgunPellets = 6; public const float ShotgunEvery = 0.55f, ShotgunDmg = 5f, ShotgunSpread = 0.42f, ShotgunRange = 30f, ShotgunHeat = 16f, ShotgunStruct = 1.5f;
        public const float BusterDmg = 70f, BusterRange = 160f, BusterBlast = 6f, BusterRecoil = 12f;
        public static float BusterStruct(Grade g) => g == Grade.Perfect ? 200f : g == Grade.Good ? 100f : 50f;
    }

    public enum Grade : byte { None, Perfect, Good, Miss }
}
