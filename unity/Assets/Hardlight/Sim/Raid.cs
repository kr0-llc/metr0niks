using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    public enum RaidState : byte { Playing, Extracted, Lost }
    // Drone and Walker are the riot drone and the police walker; the rest of the roster (GDD-D66) is appended so the earlier numbers never move.
    public enum EnemyKind : byte { Drone, Walker, Sniper, Tick, Bulwark, Boss, Part }   // Part (GDD-D133): a Warden's leg or rider platform, moved by its host (RaidWarden)
    public enum EState : byte { Hunt, Tell, Charge, Recover, Jump, Slam, Roar, Block, Grab, Throw, Smash, Spear, Lock, Surge, Sprint, Stomp, Hurl }   // Block appended (GDD-D105), Grab and Throw (GDD-D111, the Juggernaut lifts a drone and lobs it), Smash = 10 (GDD-D119, the ground fist smash); Spear = 11 (the throw's wind-up), Lock = 12 (the riot lock's tell), Surge = 13 (the Riot surge's pull, then the slam), GDD-D142; Sprint = 14 and Stomp = 15 (GDD-D146, the walker), Hurl = 16 (GDD-D147, the Juggernaut's rubble hurl): never renumber
    public enum HitKind : byte { Light, Heavy, Collapse, Impact }

    public sealed partial class Mech   // partial: the camping window lives in RaidSquad.cs (GDD-D145)
    {
        public int Idx;
        public float X, Y, Z, Vx, Vz, Vy;
        public bool Grounded = true, Dead;
        public float Leg, Aim, AimPitch;                  // yaw radians (0 = +z, pi/2 = +x); pitch radians, up positive
        public float AimX, AimY, AimZ;
        public float Armor = RulesProfile.Default.MechArmor, MaxArmor = RulesProfile.Default.MechArmor;
        public float Heat, Over, Cool;
        public float PingCd, DashT, DashCd, JetT, JetCd, ShoveT, ShoveX, ShoveZ, DashCue, JetCue;   // DashCue, JetCue: view-only timers that rate-limit the denied events (not hashed)
        public float Atb, Ring = -1, Retract, PileT, Cue;
        public Grade LastGrade;
        public int Combo = 1; public float ComboT;
        public int Scrap, Kills;
        public bool Firing;
        public bool InMap, InVision, NetOut;              // GDD-D267: the Netsight map (M) and vision (X) are open; NetOut: Bandwidth ran dry, both stay shut until the pilot lets go of both
        public float BwWait;                              // GDD-D267: seconds before Bandwidth refills again (after a Netsight view closes)
        public bool InNet => InMap || InVision;           // weapons are off
        public byte PrevPower;
        public bool JetReady = true;                      // one jet per airtime: spent by a jet, back on landing
        public bool AirDashReady = true;                  // one air dash per airtime: spent by a dash in the air, back on landing
        // GDD-D284 (kr0 2026-12-09), the ledge vault (RaidLedge): one vault per airtime (spent by a vault, back on landing); LedgeCd seconds before
        // another; JetFromY the feet's height at the last jet press (an air vault never lands above what that jet could reach). Hashed once a vault fires.
        public bool LedgeReady = true, LedgeUsed; public float LedgeCd, JetFromY;
        public bool Running, RunOn;                       // GDD-D283: Running = this Shift hold began with a dash (cleared on release, overheat, a shove); RunOn = running this tick (grounded, moving, out of the burst): adds heat, stops the drain
        public byte Prev;                                 // last tick's buttons, for presses
        public MechStats Stats = MechStats.Of(Loadout.Starter(), RulesProfile.Default);   // what its loadout gives (M2)
        public Loadout Loadout = Loadout.Starter();
        public readonly Bandwidth Bw = new Bandwidth();   // this pilot's own Netsight meter (GDD-D79)
        public float BeamE = -1, BeamCool; public bool BeamLock, Beaming;   // plasma cutter (heavy arm): energy seconds left (-1 = not yet filled), time to the next hit, locked out until full, beam on
        public float AbilCd, UnhitT, NaniteAcc;           // Pack A: shoulder active cooldown; seconds since damage and the repair not yet reported (Nanite core)
        public int CrateItem;                             // the salvage crate's item this pilot picked up (a SalvageRules item code, 0 none); saved at extract, lost with a death (GDD-D88)
        public float LandCd;                              // seconds left in which a further landing does not hurt (the largest hit of a pair counts)
        public float Taken, Overclock;                    // damage taken this raid (wear); Overclock pod time left (GDD-D107: faster attacks, more damage, more heat)
        public float ActivateT;                           // GDD-D101: seconds Use has been held without a break inside the extraction zone (Approach only)
        public bool Still;                                // GDD-D97: moved under StillDist in the last StillWindow (the combo timer runs x2); hashed, the HUD reads it
        public float[] HistX, HistZ; public int HistAt;   // GDD-D97: positions sampled every StillSample over the StillWindow (a ring; HistAt the newest)
        public float SlamDmg; public int SlamBy;          // GDD-D142: a spear shove's pending wall slam (0 none) and the Elite that threw it; hashed only when set
        public float SpearImmT;                           // GDD-D142 (review): seconds a spear does not shove this mech (after a wall slam); hashed only when set
        public int RelinkLeft; public float RelinkT, RelinkGuardT; public bool RelinkUsed;   // GDD-D240: Relink charges left (solo, from Rules.Relinks), reboot and no-damage seconds left, and whether one fired this raid; hashed only when set
        // GDD-D168 (RaidItems, the mag-winch reel): WinchOn 0 none / 1 a light enemy (drone, tick, sniper) / 2 a wall anchor / 3 a heavy enemy;
        // WinchId the latched enemy; WinchAx..Az the wall anchor; WinchT seconds left on the latch; WinchLeft pulses left; WinchYankT the running
        // yank's seconds; WinchQueued one release buffered behind it; WinchHeld a press began after the latch (the clutch, what a release needs);
        // WinchGrace seconds after a release in which RMB presses are swallowed (GF-4); WinchNo pulses fired this latch (GDD-D170: the third reels home).
        // Hashed only while latched or in the grace.
        public int WinchOn, WinchId, WinchLeft, WinchNo, WinchCx, WinchCy, WinchCz;   // WinchCx..Cz: a wall latch's hooked cell (review 7)
        public float WinchAx, WinchAy, WinchAz, WinchT, WinchYankT, WinchGrace; public bool WinchQueued, WinchHeld;
        public float Speed => (float)Math.Sqrt(Vx * Vx + Vz * Vz);
    }

    public sealed partial class Enemy
    {
        public int Id; public EnemyKind Kind; public bool Elite, Alive = true, Dropping, Marked;
        public float Ping;                                // Netsight Ping: seconds left revealed and marked (takes PingDmg times damage)
        public float X, Y, Z, Vx, Vz, Vy, Head;
        public float Hp, MaxHp, R, H;
        public EState State; public float T, Cd, Stag, Flash, StrafeT, Strafe = 1;
        public float KnockT, KVx, KVz, KStruct; public int KnockBy = -1;
        public float Cx, Cz; public bool HitDone;
        public float StuckT, StuckX, StuckZ;
        public float Iso;                                 // seconds a boss has stood where no route it fits leads to a mech (QA run 3)
        public float Strag;                               // seconds marked and far from every mech (the straggler recall)
        public float Wind;                                // a drone's wind-up before an orb (s left)
        public int Burst;                                 // GDD-D138: 1 while a drone's burst has its second orb to come (level DroneBurstFrom up); hashed only when set
        public float Off;                                 // Blackout (GDD-D76): seconds shut off (cannot move, fire, charge, plant or take a pod); hashed only when > 0
        public bool OffFall;                              // a shut-off drone still falling to the floor
        public float SlowT;                               // Pack A: Cryo flash-vent slow, seconds left (enemy time runs at VentSlow)
        public float DmgMul = 1;                          // level scaling and Elite
        public bool Spill;                                // GDD-D171: left up when its wave's kill count was met: hunts on, holds no wave, pays as a wave unit
        public bool Trickle;                              // GDD-D101: dropped by the approach or charge trickle: never marked (so no straggler recall), pays TrickleScrap
        public bool Overclocked;                          // took an Overclock pod: a drone fires EnemyOverclockMul as often (a walker gains nothing)
        public int PodId = -1;                            // the pod a drone is going for
        public int LastBy = -1; public HitKind LastKind; public Grade LastGrade;
        // Tandem (GDD-D98, co-op only): the mech whose Perfect heavy last anchored a chain here (-1 none), the tick it landed on, and
        // whether that anchor has been chained already. Hashed only once PerfBy >= 0, so solo hashes never move.
        public int PerfBy = -1, PerfTick; public bool Chained;
        // ---- the rest of the roster (HlRoster); all zero for drones and walkers, so their hashes do not move
        public int Perch = -1;                            // sniper: the chunk it stands on (-1 none)
        public float Ax, Ay, Az;                          // sniper: the laser's aim point while winding, the hop's start while jumping; boss: the slam's target
        public float JumpIn, FallFrom, Aux, Retry;             // sniper: seconds to its next hop, the height it began falling from, the hop's destination height; boss: slam timer
        public int Hops; public float Idle, Away; public bool Street;   // sniper: leaps since its last shot, seconds as one of the last enemies since its last shot, committed to the street (QA-1)
        public int Latch = -1;                            // tick: the mech it rides (-1 free); its T counts the seconds latched toward the fuse
        // GDD-D170 (5), the mag-winch: WinchStun while its current stagger is a winch Perfect's stun; WinchLock the seconds after that stun ended in
        // which no winch Perfect stuns it again; YankBy the winch pilot + 1 whose pulse may have yanked it off a perch (its fall credit, GDD-D170 (4)).
        // All hashed only when set.
        public bool WinchStun; public float WinchLock; public int YankBy;
        public bool Climbing; public int Nx, Nz;          // tick (GDD-D104): on a wall face; Nx, Nz the face's outward normal (a grid axis). Hashed only while climbing
        public bool ClimbUp; public float StuckY;         // tick (GDD-D104): going up the face (else down); the height unstick measures a climber from. Hashed only while climbing
        public float Crouch, FinX, FinY, FinZ;            // sniper: seconds left in the crouch before a leap; where the whole relocation ends (a long one is several leaps)
        public float Shield;                              // Bulwark: seconds the shield stays broken (0 = up)
        public int Phase, Owner;                          // boss: 1..3; tick: the boss that called it (0 none)
        public float Weak, Swarm;                         // boss: seconds its weak points stay open; seconds to the next tick swarm
        // boss (GDD-D105): seconds to its next shield block; blocks started; the shield is up (past the tell); this block reflects shots.
        // Hashed only for the boss, so other roster hashes do not move. State Block with T the tell or hold seconds left.
        public float BlockCd; public int Blocks, Sprays, BoltKills; public bool Guard, Ricochet;   // Sprays (GDD-D263): ricochet volleys so far, the spray jitter's key
        /// <summary>GDD-D105 view hook: the Juggernaut holds its shield up (past the tell): front hits are stopped.</summary>
        public bool Blocking => Kind == EnemyKind.Boss && State == EState.Block && Guard && Off <= 0 && Stag <= 0;   // shut off or staggered, nothing is stopped
        /// <summary>GDD-D105 view hook: the plates are spreading (the block's tell).</summary>
        public bool BlockTelling => Kind == EnemyKind.Boss && State == EState.Block && !Guard;
        /// <summary>GDD-D105 view hook: the chest core is open (after a block drops, or after a slam): hits count double, armour ignored.</summary>
        public bool CoreOpen => Kind == EnemyKind.Boss && Weak > 0;
        // GDD-D111 (the Juggernaut's drone grab and throw). Grip: the drone id the boss holds (0 none); HeldBy: on the drone, the boss id holding it (0 free);
        // ThrowCd: seconds to the boss's next grab; Thrown: the drone was released as ammo (it left the wave: no scrap, Bandwidth or kill credit).
        // Hashed only when set, so every hash before the first grab is as it was.
        public int Grip, HeldBy; public float ThrowCd; public bool Thrown;
        public float SmashCd;                             // GDD-D119: the boss's ground smash cooldown (SmashFirst after it lands; hashed for the boss only)
        // GDD-D134 (RaidDeckBoss): the wave-3 Juggernaut (eased, two phases); the span it holds (-1 none, and after the ride); DeckStep 1 holding, 2 the tell, 3 riding the span down, 4 the no-deck fallback before its opening ground smash, 5 the 3 s after the ride's landing (no charge or grab), 0 on the street; seconds since it landed (deck or fallback). Hashed only when Deck3.
        public bool Deck3; public int Span = -1; public byte DeckStep; public float DeckT;
        // The dread kit (kr0 2026-11-18, HlRoster): Dread is set when a Juggernaut lands (landRoster), so a boss a test builds by hand fights as before;
        // QuakeCd and LeapCd: seconds to its next quake ring and leap slam; Quaking: its Roar is the quake ring's tell (not a swarm call);
        // Volley: drones thrown so far in this enraged volley. A leap is State Jump: T above LeapAir the crouch, then the flight from FinX/FinY/FinZ
        // to Ax/Ay/Az. Hashed only when Dread.
        public bool Dread, Quaking; public float QuakeCd, LeapCd; public int Volley;
        // GDD-D133 (RaidWarden): the boss slot's kind; a part's or seated rider's Warden (0 none) and its slot; the Warden's own state (null on every other enemy). Hashed only when set.
        public BossKind Boss; public int Host, Slot = -1; public WardenState W;
        /// <summary>GDD-D133: a Warden or one of its parts: never pushed, never pushes (mechs walk under the hull).</summary>
        public bool Fixed => W != null || Kind == EnemyKind.Part;
        public bool Armored => Kind == EnemyKind.Walker || Kind == EnemyKind.Bulwark || Kind == EnemyKind.Boss;
        public float CentreY => Kind == EnemyKind.Drone ? Y : Y + H * 0.5f;
        public bool Roster => Kind >= EnemyKind.Sniper;
    }

    // A mortar shell in flight (Pack A): lands at X, Y, Z when T runs out.
    public struct Shell { public float X, Y, Z, T; public int By, Idx; }
    // The Elite's salvage crate: sits where it fell until a mech that lacks an item takes it; the item is picked then, for the taker (RaidItems.updateCrates).
    public sealed class Crate { public int Id; public float X, Y, Z; }

    // A drone the Juggernaut threw (GDD-D111): flies a ballistic arc from (X, Y, Z) with (Vx, Vy, Vz) until T runs out, then bursts at the aim point (Ax, Az).
    /// <summary>GDD-D119: a ground shockwave from a smash: a ring at (X, Y, Z) whose radius R grows at QuakeSpeed to QuakeR; Hit is a bit per mech index already hit.</summary>
    /// <summary>kr0 2026-11-18: Max and Speed are the ring's reach and speed (0: the smash's QuakeR and QuakeSpeed); Dash: a dashing mech is passed over (the quake ring).</summary>
    public struct Quake { public float X, Y, Z, R, Dmg; public int From, Hit; public float Max, Speed; public bool Dash; }
    /// <summary>kr0 2026-11-18: a burning wreck of the wave-3 Juggernaut's fallen span: hurts mechs standing in it every WreckEvery once Arm runs out, until T does.</summary>
    public struct Wreck { public float X, Y, Z, R, T, Arm, Pulse, Dmg; public int From; }
    public struct Lob { public float X, Y, Z, Vx, Vy, Vz, T, Dmg; public int From; public float Ax, Az; public bool Slab; }   // Slab: GDD-D147, a rubble hurl (else a thrown drone)

    public struct Orb { public float X, Y, Z, Vx, Vy, Vz, Life, Dmg, Flown; public int From, Shooter; public bool Red; }   // Shooter (GDD-D263): a ricochet bolt's pilot + 1 (0: not a ricochet; it also hits mobs); Red: a Juggernaut ricochet bolt (GDD-D105), else a drone orb; Flown: metres flown (a drone orb's falloff, kr0 2026-12-01 (543ed50c)); Dmg is the launch damage
    // A scrap cube. Worth: what it banks. Source: a RaidStats.Src.
    public struct ScrapCube { public float X, Y, Z, Vx, Vy, Vz; public bool Settled; public int Worth; public byte Source; }

    // The Hardlight raid: one district, one or more mechs each driven by its own PilotInput, enemies in five waves,
    // scrap, and the end (extract after wave 5, or every mech dead). A fixed 60 Hz tick, one seeded RNG, no engine
    // calls: the same seed and inputs always give the same StateHash. Ported from tests/reference-sim/sim.js;
    // functions keep its names (moveMech, updatePlayer, fireMinigun, updatePile, firePile, hitEnemy, knockBot,
    // killBot, updateBot, loaderAI, beginWave, updateWave, pickSpawn, extract, lossCheck).
    public sealed partial class Raid
    {
        public readonly RulesProfile Rules;
        public readonly RaidSpec Spec;                    // kind, district profile, alert, rule, boss and mission tune (TDD-D37); the old constructor builds the Uplink / Undercity spec
        public readonly District District;
        public readonly Nav Nav;
        public readonly List<Mech> Mechs = new List<Mech>();
        public readonly List<Enemy> Enemies = new List<Enemy>();
        public readonly List<Orb> Orbs = new List<Orb>();
        public readonly List<Lob> Lobs = new List<Lob>();   // GDD-D111: thrown drones in flight
        public readonly List<Quake> Quakes = new List<Quake>();   // GDD-D119: the smash's shockwave rings running out
        public readonly List<Wreck> Wrecks = new List<Wreck>();   // kr0 2026-11-18: the deck Juggernaut's burning span
        public readonly List<Shell> Shells = new List<Shell>();
        public readonly List<Crate> Crates = new List<Crate>();
        public readonly List<ScrapCube> Scraps = new List<ScrapCube>();
        public readonly List<HlEvent> Events = new List<HlEvent>();
        public SplitMix Rng;
        public int Tick, Seed;
        public RaidState State;
        public bool WavesOn = true;

        // waves
        public int Wave;                                       // the wave in play (Liberation, a one-wave raid); GDD-D228: always 0 in an Uplink raid with splice responses
        /// <summary>GDD-D228: how far an Uplink raid with splice responses has got, in place of a wave: 0 before the drop, 1 the drop to the first
        /// splice, 2 and 3 after the first and second splices (k + 1 after splice k), 4 after the third (the road and the hack), 5 the boss (from
        /// the activation). It indexes the stats and the roster tables as the wave did; no counter shows it. Always 0 in any other raid.</summary>
        public int UplinkStage { get; private set; }
        /// <summary>Dev and test hook: puts an Uplink raid at stage n (as a scenario or a test sets the wave); no roster, no event.</summary>
        public void DevSetStage(int n) { UplinkStage = Math.Max(0, Math.Min(Rules.Waves.Length, n)); }
        /// <summary>The row the stats and the roster tables read: the Uplink stage in an Uplink raid with splice responses, else the wave.</summary>
        public int Row => Responses ? UplinkStage : Wave;
        /// <summary>The boss stage of an Uplink raid (from the activation), or the last wave of any other.</summary>
        public bool LastRow => Row == Rules.Waves.Length;
        public readonly List<byte> Queue = new List<byte>();   // 0 drone, 1 walker, 2 elite walker
        public readonly List<byte> Held = new List<byte>();    // GDD-D155: wave 4's later groups, behind the live one (groups split by 255)
        public float LullT;                                    // GDD-D155: seconds to the next held group (0 none running)
        /// GDD-D155: a unit of the wave itself (not the trickle, a Crackdown patrol, a called drone or a garrison response): only these hold a wave open.
        public static bool isWaveUnit(Enemy e) => e.Alive && !e.Trickle && !e.Called && e.RespOf < 0 && !e.Crack && !e.Spill && e.Tut == 0;   // GDD-D213: nor a training unit
        /// GDD-D171 (kr0 2026-11-22: "the wave counter should count kills"): waves 1 to 4 end on a kill count, not on their own units. WaveQuota is
        /// the wave's roster size at its start; WaveKills counts every mob killed since (any kind, any source: a patrol, a called drone, a wave unit).
        public int WaveQuota, WaveKills;
        /// GDD-D171: true while the wave in play ends on kills (waves 1 to 4 of the Waves phase).
        public bool KillWave => WavesOn && Phase == ExtractPhase.Waves && Wave >= 1 && (Wave < Rules.Waves.Length || Spec.Kind == RaidKind.Liberation) && WaveQuota > 0;   // GDD-D208: Liberation's wave 5 ends on its kill count too
        /// GDD-D171: the HUD's "k LEFT" in a kill wave: kills still needed (never below 0).
        public int KillsLeft => Math.Max(0, WaveQuota - WaveKills);
        /// GDD-D155: units still to land (held groups) plus the live queue.
        public int Unlanded => Queue.Count + HeldCount + FlPacksLeft * FlPackSize;   // GDD-D281: First Light wave 3's packs still to come
        public int HeldCount { get { int n = 0; foreach (var k in Held) if (k != 255) n++; return n; } }
        public float SpawnT, Breather = 1f, WaveT, ExitT, TailT;   // TailT: seconds the queue has been empty with enemies still alive   // wave 1 drops 1 s after insertion
        public bool Done;
        public int Banked, EnemyIds, Spawned;
        public int CratesLeft;                            // crates still on the street at the extract (view only, not hashed: the report says so)
        public int CarrierId, CrateIds;                   // Pack A: the Elite that carries the salvage crate (0 none yet); crate ids
        public readonly HlMoveTune Move;                  // movement and combat numbers (defaults = HlTune); hashed when changed
        public readonly float MechSpeed;                  // per raid (a 6 / 8 / 10 m/s sweep passes its own), hashed
        public readonly int LevelNo;                      // 1..5 (M2)
        public readonly LevelPlan Plan;                   // condition, twist; null in M1-style raids
        public bool Choosing;                             // the Extract prompt at 100% (GDD-D102: no Overtime)
        public float ChooseT;
        public readonly RaidStats Stats;
        int supplyCasts;                                  // Supply casts so far: seeds the Supply type roll's own stream (EX-7), hashed once above 0
        public readonly List<Blackout> Blackouts = new List<Blackout>();
        int blackoutIds;
        public readonly List<Decoy> Decoys = new List<Decoy>();
        public bool Has(Condition c) => Plan != null && Plan.Condition == c;
        public bool Has(Twist t) => Plan != null && Plan.Twist == t;

        public RaidLevel Level => District.Level;
        public float Clock => Tick * FixedClock.Dt;

        public Raid(int seed = HlTune.Seed, int players = 1, bool waves = true, int districtSeed = HlTune.Seed, float? mechSpeed = null,
            Loadout[] loadouts = null, int level = 1, LevelPlan plan = null, RulesProfile rules = null, HlMoveTune move = null)
            : this(RaidSpec.Uplink(level), seed, players, waves, districtSeed, mechSpeed, loadouts, plan, rules, move) { }

        // A raid of any kind on any district profile (TDD-D37): the spec's Alert is the level. The Uplink / Undercity spec is the old constructor and hashes as it always did.
        public Raid(RaidSpec spec, int seed = HlTune.Seed, int players = 1, bool waves = true, int districtSeed = HlTune.Seed, float? mechSpeed = null,
            Loadout[] loadouts = null, LevelPlan plan = null, RulesProfile rules = null, HlMoveTune move = null)
        {
            Spec = spec ?? RaidSpec.Uplink();
            Rules = rules ?? RulesProfile.Default;
            if (Spec.Boss == BossKind.Warden && !WaveTable.WardenSwitch(Rules)) Rules = Rules.With(p => p.Bosses = new[] { new[] { 5, 1, (int)BossKind.Warden } });   // GDD-D187 (D133's switch, asked for by the spec): the Warden is wave 5's boss and wave 3 keeps its Elite (no Juggernaut); only the boss table changes, a custom profile keeps the rest
            if (Spec.Kind == RaidKind.Liberation) { Rules = Rules.ForLiberation(); if (Spec.FirstLight) Rules = Rules.ForFirstLight(); }   // GDD-D208: five waves, wave 5 = wave 4 + an Elite and a sniper, no boss; GDD-D251: the First Light mission is rows 1 to 3 only
            Move = move ?? new HlMoveTune();
            Seed = seed; MechSpeed = mechSpeed ?? Move.MechSpeed; LevelNo = Math.Max(1, Math.Min(Rules.MaxLevel, Spec.Alert)); Plan = plan;
            Rng = new SplitMix(seed * 7919 + 13);
            District = new District(districtSeed, Events, Spec.Profile, LevelNo, Spec.FirstLight && Spec.Profile == ProfileId.Undercity ? Gen.Maps.SlumMapLevel.Name : null);   // GDD-D256: First Light builds its own walled slum map (the flag is on the wire, so a guest builds the same)
            if (Has(Condition.Reinforced)) District.Reinforce(HlTune.ReinforcedHp, HlTune.ReinforcedPillar);
            Nav = new Nav(District.Grid, HlTune.NavClear, roofBar()) { BossHeight = Move.BossHeight };   // roofBar: null unless the map has an interior (RaidInteriors)
            WavesOn = waves && (Spec.Kind == RaidKind.Uplink || Spec.Kind == RaidKind.Liberation);   // Strike and Convoy raids run no waves: their objectives drop their own enemies; Liberation runs its own (RaidLiberation)
            Stats = new RaidStats(Math.Max(1, players));
            if (HlTune.CrackdownOn && Rules.CrackStart > 0) CrackdownPts = Math.Min(HlTune.CrackMax, Rules.CrackStart);   // GDD-D158: the op's meter; the first tick sets its tier silently (updateCrackdown)
            var ins = Level.Route[Has(Twist.DeeperInsertion) ? 1 : 0];
            float ix = Has(Twist.DeeperInsertion) ? ins[0] : ins[0] + 6, iz = ins[2];
            if (Spec.Kind == RaidKind.Liberation) initLiberation(ref ix, ref iz);   // GDD-D208: the zone, and the map's Liberation insertion
            int hist = Math.Max(1, (int)Math.Round(Rules.StillWindow / HlTune.StillSample));
            for (int i = 0; i < Math.Max(1, players); i++)
            {
                var m = new Mech { Idx = i, X = ix, Z = iz + i * 7 - (players - 1) * 3.5f, Leg = (float)Math.PI / 2, Aim = (float)Math.PI / 2 };
                if (loadouts != null && i < loadouts.Length && loadouts[i] != null) m.Loadout = loadouts[i];
                m.Stats = m.Loadout.Derive(Rules, Move.Parts); m.Armor = m.MaxArmor = m.Stats.MaxArmor; m.Bw.Gain = m.Stats.Uplink ? NetsightRules.UplinkGain : 1f; m.Bw.Value = Move.BwStart >= 0f ? Math.Min(HlTune.BandwidthMax, Move.BwStart) : 0f;   // GDD-D267; clamped to 0 to 100, NaN to 0 (EX-2)
                m.RelinkLeft = players <= 1 ? Math.Max(0, Rules.Relinks) : 0;   // GDD-D240: the Relink spike is solo only for now (the co-op jack is backlog)
                m.Y = FloorAt(m.X, m.Z, Move.MechRadius, 40);
                m.AimX = m.X + 40; m.AimY = m.Y + Move.EyeHeight; m.AimZ = m.Z;
                m.HistX = new float[hist]; m.HistZ = new float[hist];
                for (int k = 0; k < hist; k++) { m.HistX[k] = m.X; m.HistZ[k] = m.Z; }
                Mechs.Add(m);
            }
            District.OnBreak = c => { if (c.LastBy >= 0) { var bs = Stats.At(c.LastBy, Row); bs.Chunks++; if (c.LastBy < Mechs.Count) Mechs[c.LastBy].Bw.Add(HlTune.BwChunk); } };
            District.OnBlocks = (by, n) => { if (by < Mechs.Count) Stats.At(by, Row).Blocks += n; };
            District.OnBreak += c => propChunk(c.Id, c.LastBy);   // GDD-D135: a chunk's boards fall with it
            District.OnFall = c => { if (c.Kind == ChunkKind.Span && c.LastBy >= 0) Stats.At(c.LastBy, Row).Spans++; };
            District.OnFall += c => propChunk(c.Id, c.LastBy);    // GDD-D135: and with a chunk that falls (LastBy: whoever brought it down)
            RefreshFlow();
            if (Spec.Kind == RaidKind.Convoy) initConvoy();   // the truck, the route, the depot (RaidConvoy)
            initVaults();   // GDD-D166 (review R4): the watchers' lines are read off the grid before any damage
            initHazards();   // slice 8 (RaidHazards): the Foundry's vats, chimney and immune supports; nothing on a district without their marks
            initInteriors();   // slice f (RaidInteriors): a hall's immune shell; nothing on a map without an interior record
            if (Spec.Kind != RaidKind.Convoy) initCrewHazards();   // GDD-D206: the map's crew hazards armed for an Uplink or a Sabotage (the Convoy loads in initConvoy)
            initTutorial();   // GDD-D213 (RaidTutorial): First Light's training spots; nothing unless the spec trains a solo Liberation
        }

        // One fixed tick. inputs[i] drives Mechs[i]; missing entries are an idle pilot.
        public void Step(PilotInput[] inputs)
        {
            if (State != RaidState.Playing) return;
            Tick++; garrEv = Events.Count;
            float dt = FixedClock.Dt;
            if (inputs != null && inputs.Length > 0 && (inputs[0].DevFlags & DevOps.Set) != 0) ApplyDevInput(inputs[0]);   // co-op dev: the host's console, same tick everywhere
            if (Dev.Any) devPre();
            for (int i = 0; i < Mechs.Count; i++)
                updatePlayer(Mechs[i], dt, awayInput(i, inputs != null && i < inputs.Length ? inputs[i] : default));   // Convoy fun round 1: an Away partner stands still
            District.Step(dt);
            ApplyLandings();
            if (District.NavDirty.Count > 0 && Tick % HlTune.FlowDirtyTicks == 0 || Tick % (int)(HlTune.FlowEvery * FixedClock.Hz) == 0) RefreshFlow();   // pass C: damage refreshes on the FlowDirtyTicks beat
            updateObjective(dt, inputs);   // the kind's own rules: the Uplink's waves and extraction, the Strike's charges, the Convoy's truck
            if (Garrisons.Count > 0) updateGarrisons(dt);
            updateRelays(inputs);   // GDD-D167 (RaidRelays): the guards' posts and sites, the fail-safe, the splices
            if (Choosing) updateChoose(dt, inputs);
            updateBlackouts(dt); updateDecoys(dt);
            squadTick();   // GDD-D145 (RaidSquad): the camping window and the squads' fire turns, before the enemies think
            packTick(dt);  // GDD-D149 (RaidPack): a lurking pack calls drones onto its mech
            updatePods(dt);
            updateDroids(inputs);   // GDD-D278 (RaidDroids): the fix and use holds, the work and apply, the steals
            updateShells(dt); updateWardenShells(dt);   // GDD-D133: the Warden's barrage lands even after it dies
            updateCrates(dt);
            updateVaults(inputs);   // GDD-D166 (RaidVaults): this tick's heavies on a door, the holds, the response squad's queue
            for (int i = 0; i < Enemies.Count; i++)
            {
                if (!Enemies[i].Alive) continue;
                if (Dev.Freeze && !Enemies[i].Dropping) Enemies[i].Flash -= dt;   // frozen, but a hit flash still clears (view only, not hashed)
                else { if (Truck != null) truckFace(Enemies[i]); updateBot(Enemies[i], dt); }   // the Convoy truck is ranged to its box's side (RaidConvoy.truckFace)
                winchLockTick(Enemies[i], dt);   // GDD-D170 (5)
            }
            if (Truck != null) truckCentre();
            Separate(); SeparateMechs();
            if (Truck != null) truckSolid();   // the Convoy truck's footprint (web feedback 2026-11-23): mechs and ground enemies are pushed out of its box
            updateOrbs(dt); if (Spears.Count > 0) updateSpears(dt); updateLobs(dt); updateQuakes(dt); updateWrecks(dt);
            updateScrap(dt);
            updateCrackdown();       // GDD-D137: the State's pressure (RaidCrackdown), before the dead are swept so this tick's kills count
            Enemies.RemoveAll(e => !e.Alive);
            if (Dev.Any) devPre();   // a spend or a heat spike this tick is topped up before anyone reads it
            lossCheck();
        }

        // ---- the mech (sim.js updatePlayer / moveMech)

        void updatePlayer(Mech p, float dt, PilotInput inp)
        {
            if (p.Dead) { p.InMap = p.InVision = false; p.Running = p.RunOn = false; return; }   // GDD-D267: a dead or rebooting pilot has no Netsight view open (GDD-D283: nor a run)
            if ((p.RelinkT > 0 || p.RelinkGuardT > 0) && relinkTick(p, dt)) { p.Prev = inp.Buttons; p.InMap = p.InVision = false; p.Running = p.RunOn = false; return; }   // GDD-D240: rebooting
            byte pressed = (byte)(inp.Buttons & ~p.Prev);
            p.Prev = inp.Buttons;
            if (p.Overclock > 0)
            {
                p.Overclock = Math.Max(0, p.Overclock - dt);
                if (p.Overclock <= 0)
                {   // GDD-D107: back to normal speed and damage. GDD-D189: the taker overheats now (heat 100, the usual lockout, x OverclockEndLockMul); B 1 marks it forced
                    Emit(HlEv.OverclockEnd, p.Idx, 0, p.X, p.Y, p.Z);
                    p.Heat = 100; p.Over = Rules.HeatLockout * Rules.OverclockEndLockMul; Stats.At(p.Idx, Row).Overheats++;
                    Emit(HlEv.Overheat, p.Idx, 1, p.X, p.Y, p.Z);
                }
            }
            updateStill(p);   // GDD-D97: standing still runs the combo timer at StillComboRate
            if (p.Combo > 1 && Combo.Expired(Rules, p.ComboT += dt * (p.Still ? Rules.StillComboRate : 1f))) setCombo(p, 1);
            // GDD-D267: M opens the map, X Netsight vision; the mech moves, dashes and jets but cannot fire, and both drain Bandwidth
            bool wantMap = inp.Has(PilotInput.Netsight), wantVis = inp.InVision;
            if (p.NetOut && !wantMap && !wantVis) p.NetOut = false;
            if (!p.NetOut && !p.InNet && (wantMap || wantVis) && p.Bw.Value <= 0f && !Dev.InfBandwidth && !BwFlat)
            { p.NetOut = true; Emit(HlEv.NetsightOut, p.Idx, 1, p.X, p.Y, p.Z); }   // review: an empty meter never opens a view (B 1: refused at the press)
            p.InMap = wantMap && !p.NetOut; p.InVision = wantVis && !p.NetOut;
            bwTick(p, dt);
            if (p.InNet || p.NetOut) { inp.Buttons &= unchecked((byte)~(PilotInput.Fire | PilotInput.Heavy | PilotInput.Ability)); pressed &= unchecked((byte)~(PilotInput.Ability | PilotInput.Heavy)); }   // EX-1 (mag-winch build): a click in Netsight fires no heavy and no pulse
            p.PingCd = Math.Max(0, p.PingCd - dt);
            if (p.LandCd > 0) p.LandCd = Math.Max(0, p.LandCd - dt);
            if (inp.Power != 0 && p.PrevPower == 0) castSlot(p, inp.Power, inp.Pxf, inp.Pyf, inp.Pzf);
            p.PrevPower = inp.Power;
            moveMech(p, inp, pressed, dt);
            p.AimX = inp.AimXf; p.AimY = inp.AimYf; p.AimZ = inp.AimZf;
            float ex = p.AimX - p.X, ez = p.AimZ - p.Z;
            if (ex * ex + ez * ez > 1f) p.Aim = AngTo(p.Aim, DetMath.Atan2(ex, ez), Move.TorsoTurn * p.Stats.TorsoTurnMul * (p.Retract > 0 ? 0.5f : 1f), dt);
            float hy = p.AimY - (p.Y + Move.EyeHeight);
            p.AimPitch = DetMath.Atan2(hy, Math.Max(1f, (float)Math.Sqrt(ex * ex + ez * ez)));
            // heat
            if (p.Over > 0)
            {
                p.Over -= dt; p.Heat = Heat.DrainedWhileLocked(Rules, p.Heat, dt);
                if (p.Over <= 0) { p.Over = 0; Emit(HlEv.Cooled, p.Idx); }
            }
            else if (!p.RunOn) p.Heat = Heat.Drained(Rules, p.Heat, p.Stats.Drain, HeatWaveOn, dt);   // GDD-D283: no drain while running
            updateItems(p, dt, (pressed & PilotInput.Ability) != 0);
            p.Cool -= dt;
            p.Firing = inp.Has(PilotInput.Fire) && p.Over <= 0;
            if (p.Firing && p.Cool <= 0)
            {
                float rate = p.Overclock > 0 ? Rules.OverclockMul : 1f;   // GDD-D107: an Overclock fires the light gun faster
                if (p.Stats.Gun == GunKind.Shotgun) { fireShotgun(p); p.Cool = Math.Max(p.Cool, -dt) + Move.ShotgunEvery / rate; }
                else if (p.Stats.Gun == GunKind.Rail) { fireRail(p); p.Cool = Math.Max(p.Cool, -dt) + Move.RailEvery / rate; }
                else { fireMinigun(p); p.Cool = Math.Max(p.Cool, -dt) + 1f / (Move.GunRate * rate); }
            }
            if (p.Stats.Heavy == HeavyKind.Plasma) updateBeam(p, dt, (pressed & PilotInput.Heavy) != 0, inp.Has(PilotInput.Heavy));   // the cutter has no ATB ring
            else updatePile(p, dt, (pressed & PilotInput.Heavy) != 0, inp.Has(PilotInput.Heavy));
        }

        void moveMech(Mech p, PilotInput inp, byte pressed, float dt)
        {
            float ix = inp.MoveXf, iz = inp.MoveZf, il = (float)Math.Sqrt(ix * ix + iz * iz);
            if (il > 1) { ix /= il; iz /= il; il = 1; }
            float top = MechSpeed * p.Stats.TopSpeedMul * Rules.OverclockMove(p.Overclock, Rules.OverclockTime);   // kr0 2026-12-02: Overclock move bonus
            if (!inp.Has(PilotInput.Dash) || p.Over > 0 || p.ShoveT > 0 || p.Stats.NoDash) p.Running = false;   // GDD-D283: let go, overheat or a shove ends the run
            p.RunOn = p.Running && p.Grounded && p.DashT <= 0 && il > 0.01f;
            bool shoving = p.ShoveT > 0;   // GDD-D142: a spear shove that meets a wall this tick slams (spearWallSlam)
            if (p.ShoveT > 0) { p.ShoveT -= dt; p.Vx = p.ShoveX; p.Vz = p.ShoveZ; }
            else if (p.DashT > 0)
            {
                p.DashT -= dt;
                if (p.DashT <= 0 && !p.Grounded && p.Speed > top) { float k = top / p.Speed; p.Vx *= k; p.Vz *= k; }   // an air dash ends back at top speed (the ground does it next tick)
            }
            else
            {
                if (p.RunOn) top = RunSpeed(p);   // GDD-D283: fast at low heat, slower as it climbs
                float sp0 = p.Speed;   // out of a dash or a shove: back to top speed at once (sim.js moveMech)
                if (sp0 > top && p.Grounded) { p.Vx *= top / sp0; p.Vz *= top / sp0; }
                float acc = top / Move.MechAccelTime * (il > 0.01f ? 1f : 1.6f) * (p.Grounded ? 1f : 0.35f);
                float tx = ix * top, tz = iz * top, dx = tx - p.Vx, dz = tz - p.Vz, d = (float)Math.Sqrt(dx * dx + dz * dz);
                if (d <= acc * dt) { p.Vx = tx; p.Vz = tz; } else { p.Vx += dx / d * acc * dt; p.Vz += dz / d * acc * dt; }
            }
            p.DashCd = Math.Max(0, p.DashCd - dt);
            if (p.Grounded) p.AirDashReady = true;
            bool airDash = !p.Grounded;
            if ((pressed & PilotInput.Dash) != 0 && !p.Stats.NoDash && p.DashCd <= 0 && p.Over <= 0 && p.ShoveT <= 0 && (p.Grounded || (p.AirDashReady && Rules.Has(Features.AirDash))))
            {
                if (airDash) p.AirDashReady = false;
                float dx = il > 0.01f ? ix / il : DetMath.Sin(p.Leg), dz = il > 0.01f ? iz / il : DetMath.Cos(p.Leg);
                p.Vx = dx * Move.DashSpeed; p.Vz = dz * Move.DashSpeed; p.DashT = Move.DashTime; p.DashCd = p.Stats.DashCooldown;
                p.Running = true; p.RunOn = false;   // GDD-D283: keep holding to run once the burst ends (on the ground; an air dash runs on landing)
                addHeat(p, Move.DashHeat * p.Stats.DashHeatMul);
                Emit(HlEv.Dash, p.Idx, airDash ? 1 : 0, p.X, p.Y, p.Z);
                shakeTicks(p, 0, Grade.None);   // a dash flings the ticks off
            }
            else if ((pressed & PilotInput.Dash) != 0 && !p.Stats.NoDash && p.ShoveT <= 0 && p.DashCue <= 0)
            {
                p.DashCue = 0.5f;
                Emit(HlEv.DashDenied, p.Idx, p.Over > 0 ? 2 : p.DashCd > 0 ? 1 : 3, p.X, p.Y, p.Z, p.DashCd);
            }
            else if ((pressed & PilotInput.Dash) != 0 && p.Stats.NoDash && p.DashCue <= 0) { p.DashCue = 0.5f; Emit(HlEv.DashDenied, p.Idx, 4, p.X, p.Y, p.Z); }   // siege treads: no dash at all (says so)
            p.DashCue -= dt;
            if (p.RunOn) addHeat(p, Move.RunHeat * p.Stats.DashHeatMul * dt);   // GDD-D283: the run's cost (an overheat ends it next tick)
            p.JetCd = Math.Max(0, p.JetCd - dt);
            if (p.Grounded) p.JetReady = true;
            if ((pressed & PilotInput.Jet) != 0 && !p.Stats.NoDash && p.JetCd <= 0 && p.Over <= 0 && p.JetReady)
            {
                p.Vy = Move.JetVy; p.JetT = Move.JetTime; p.JetCd = Move.JetCooldown; p.Grounded = false; p.JetReady = false; p.JetFromY = p.Y;
                if (il > 0.01f) { p.Vx += ix * Move.JetPush; p.Vz += iz * Move.JetPush; }
                addHeat(p, Move.JetHeat);
                Emit(HlEv.Jet, p.Idx, 0, p.X, p.Y, p.Z);
                shakeTicks(p, 0, Grade.None);   // a jump-jet burst shakes the ticks off, like a dash
            }
            else if ((pressed & PilotInput.Jet) != 0 && !p.Stats.NoDash && p.JetCue <= 0)
            {
                p.JetCue = 0.5f;
                Emit(HlEv.JetDenied, p.Idx, p.Over > 0 ? 2 : p.JetCd > 0 ? 1 : 3, p.X, p.Y, p.Z, p.JetCd);
            }
            else if ((pressed & PilotInput.Jet) != 0 && p.Stats.NoDash && p.JetCue <= 0) { p.JetCue = 0.5f; Emit(HlEv.JetDenied, p.Idx, 4, p.X, p.Y, p.Z); }   // siege treads: no jets
            p.JetCue -= dt;
            if (p.JetT > 0) p.JetT -= dt;
            bool wasAir = !p.Grounded; float vyWas = p.Vy;
            surgePull(p, dt, out float pullX, out float pullZ);   // GDD-D142: the Riot surge draws it in (a displacement, not velocity)
            int blocked = Dev.NoClip ? devFly(p, dt) : MoveBody(ref p.X, ref p.Y, ref p.Z, ref p.Vy, ref p.Grounded, p.Vx * dt + pullX, p.Vz * dt + pullZ, Move.MechRadius, Move.MechHeight,
                p.JetT > 0 ? Move.JetGravity : Move.Gravity, dt);
            spearWallSlam(p, shoving, blocked);
            if ((blocked & 1) != 0) p.Vx = 0;
            if ((blocked & 2) != 0) p.Vz = 0;
            if (wasAir && p.Grounded) { p.JetReady = true; p.AirDashReady = true; p.LedgeReady = true; }
            if (!Dev.NoClip) tryLedgeVault(p, blocked, ix, iz, il, dt);   // GDD-D284: a ledge in reach lifts the mech onto it
            if (wasAir && p.Grounded) Emit(HlEv.Landed, p.Idx, 0, p.X, p.Y, p.Z, -vyWas);
            float sp = p.Speed;
            if (sp > 0.3f) p.Leg = AngTo(p.Leg, DetMath.Atan2(p.Vx, p.Vz), Move.LegTurn * p.Stats.LegTurnMul * (p.DashT > 0 ? 3f : 1f), dt);
        }

        // GDD-D283: the run's top speed, RunTop at heat 0 falling to RunFloor at 100, times the legs' speed and the Overclock move bonus.
        // Front-loaded (game-feel 2026-12-07): the first heat costs the most speed, so the slowdown reads early. c = (1 - heat/100)^1.5.
        internal float RunSpeed(Mech p)
        {
            float c = 1f - Math.Min(1f, Math.Max(0f, p.Heat / 100f)); c *= (float)Math.Sqrt(c);
            return (Move.RunFloor + (Move.RunTop - Move.RunFloor) * c) * p.Stats.TopSpeedMul * Rules.OverclockMove(p.Overclock, Rules.OverclockTime);
        }

        void addHeat(Mech p, float h)
        {
            if (p.Overclock > 0) return;   // GDD-D189: an Overclock builds no heat at all (the gun, heavy, dash, jet, items, ticks, the Heat wave)
            p.Heat = Math.Min(100, p.Heat + h * p.Stats.HeatMul);
            if (p.Heat >= 100 && p.Over <= 0) { p.Over = Rules.HeatLockout; Stats.At(p.Idx, Row).Overheats++; Emit(HlEv.Overheat, p.Idx, 0, p.X, p.Y, p.Z); }
        }

        void setCombo(Mech p, int n)
        {
            if (p.Combo == n) return;
            p.Combo = n;
            var st = Stats.At(p.Idx, Row); if (n > st.BestCombo) st.BestCombo = n;
            Emit(HlEv.Combo, p.Idx, n);
        }

        internal void hitMech(Mech q, float dmg, int how, float x, float y, float z, int by = -1)
        {
            if (q == TruckMech) { hitTruck(dmg, by, x, y, z); return; }   // the Convoy truck as a hunt target; `by` the attacker's id (TruckHit's A, stats only)
            if (q.Dead || dmg <= 0 || Dev.God) return;
            if (q.RelinkT > 0 || q.RelinkGuardT > 0) return;   // GDD-D240: rebooting, then the stand-up's no-damage window
            q.UnhitT = 0;
            if (TutOn && TutStage > TutStep.Off && TutStage < TutStep.Done)   // QA 2026-12-06: training never takes a pilot down (TutTune.ArmorFloor)
                dmg = Math.Min(dmg, Math.Max(0f, q.Armor - q.MaxArmor * TutTune.ArmorFloor));
            if (dmg <= 0) return;
            float took = Math.Min(dmg, q.Armor);
            q.Armor -= dmg; q.Taken += took; Stats.At(q.Idx, Row).Taken += took;
            Emit(HlEv.MechHit, q.Idx, how, x, y, z, dmg);
            if (q.Armor <= 0 && q.RelinkLeft > 0) { relinkFire(q); return; }   // GDD-D240: a carried Relink spike catches the fall
            if (q.Armor <= 0) { q.Armor = 0; q.Dead = true; q.Ring = -1; winchDrop(q, 4); Emit(HlEv.MechDead, q.Idx, 0, q.X, q.Y, q.Z); }   // GDD-D168 (EX-3): the cable lets go
        }

        // GDD-D162, GDD-D240 (the Relink spike, solo): instead of going down the mech reboots where it stands for RelinkReboot s (no input,
        // no damage), then stands up with RelinkArmorFrac of max armour and RelinkGuard s of no damage. Relinked fires now: B 0 the reboot starts, V the
        // armour it will stand with; B 1 at the stand-up. Not down at any time, so the loss check never sees it.
        void relinkFire(Mech q)
        {
            q.RelinkLeft--; q.RelinkUsed = true;
            q.Armor = 0; q.Ring = -1; q.Firing = false; q.Vx = q.Vz = 0; q.DashT = 0; q.Overclock = 0; q.Heat = 0; q.Over = 0;
            winchDrop(q, 4);
            q.RelinkT = Math.Max(0.01f, Rules.RelinkReboot);
            Emit(HlEv.Relinked, q.Idx, 0, q.X, q.Y, q.Z, q.MaxArmor * Rules.RelinkArmorFrac);
        }

        // One tick of a reboot or the no-damage window after it; true while rebooting (the mech takes no input this tick).
        bool relinkTick(Mech p, float dt)
        {
            if (p.RelinkT > 0)
            {
                p.RelinkT -= dt;
                if (p.RelinkT > 0) return true;
                p.RelinkT = 0; p.Armor = Math.Max(1f, p.MaxArmor * Rules.RelinkArmorFrac); p.RelinkGuardT = Rules.RelinkGuard;
                Emit(HlEv.Relinked, p.Idx, 1, p.X, p.Y, p.Z, p.Armor);
                return false;
            }
            if (p.RelinkGuardT > 0) p.RelinkGuardT = Math.Max(0, p.RelinkGuardT - dt);
            return false;
        }

        // ---- M3 powers: a press spends the shared meter, else PowerDenied; Blackout shuts a circle of enemies off

        // A slot key (1 to 3) cast at the map point. It counts only while the overlay is open (the Netsight bit); the power is whatever the
        // pilot's hand holds in that slot.
        // GDD-D267: an open Netsight view drains Bandwidth (vision and map add up); with both shut it refills after BwRegenDelay. Dry: both close (NetsightOut).
        /// <summary>Tests only (not hashed, never set by a game): Bandwidth neither drains nor refills over time, so a test can count exact costs and gains.</summary>
        internal bool BwFlat;
        void bwTick(Mech p, float dt)
        {
            if (BwFlat) { if (p.InNet) p.BwWait = Move.BwRegenDelay; return; }
            if (p.InNet)
            {
                p.BwWait = Move.BwRegenDelay;
                if (Dev.InfBandwidth) return;
                float drain = (p.InVision ? Move.VisionDrain : 0f) + (p.InMap ? Move.MapDrain : 0f);
                p.Bw.Value = Math.Max(0f, p.Bw.Value - drain * dt);
                if (p.Bw.Value <= 0f) { p.NetOut = true; p.InMap = p.InVision = false; Emit(HlEv.NetsightOut, p.Idx, 0, p.X, p.Y, p.Z); }
            }
            else if (p.BwWait > 0) p.BwWait = Math.Max(0f, p.BwWait - dt);
            else p.Bw.Value = Math.Min(HlTune.BandwidthMax, p.Bw.Value + Move.BwRegen * p.Bw.Gain * dt);
        }

        void castSlot(Mech p, int slot, float x, float y, float z)
        {
            if (slot == HlTune.PingSlot) { castPing(p); return; }   // R: the always-available Ping, in the map or out of it
            if (!p.InVision || slot < 1 || slot > Loadout.HandSize) return;   // GDD-D267: powers cast from Netsight vision, at its cursor
            var hand = p.Loadout.Hand;
            if (!Loadout.HandValid(hand)) hand = Loadout.MigrateHand(hand);
            // GDD-D267 (review): the vision cursor's range lives in the sim too, so no input casts past VisionFar from the mech
            float dx = x - p.X, dz = z - p.Z, d2 = dx * dx + dz * dz;
            if (d2 > HlTune.VisionFar * HlTune.VisionFar) { float k = HlTune.VisionFar / (float)Math.Sqrt(d2); x = p.X + dx * k; z = p.Z + dz * k; y = FloorAt(x, z, 1, 40); }
            castPower(p, (Power)hand[slot - 1], x, y, z);
        }

        /// <summary>Dev console only: cast a power at a point without opening the map (spends Bandwidth like a real cast).</summary>
        public void DevCast(Mech p, Power power, float x, float y, float z) => castPower(p, power, x, y, z);

        void castPower(Mech p, Power power, float x, float y, float z)
        {
            float cost = Bandwidth.Cost(power, p.Loadout.NetMkOf((int)power), p.Stats.Uplink, Move);   // the caster's own level (GDD-D79)
            if (cost <= 0) return;
            int supplyAt = -1;
            if (power == Power.Supply) { supplyAt = supplyNode(x, y, z); if (supplyAt < 0) return; }   // no clear node: nothing is spent
            if (!p.Bw.Spend(cost)) { Emit(HlEv.PowerDenied, p.Idx, (int)power, x, y, z, 0); return; }
            Emit(HlEv.PowerCast, p.Idx, (int)power, x, y, z, cost);
            if (power == Power.Blackout)
            {
                Blackouts.Add(new Blackout { Id = ++blackoutIds, X = x, Z = z, T = Move.BlackoutTime, Hit = new List<int>() });
                Emit(HlEv.BlackoutStart, p.Idx, 0, x, y, z, Move.BlackoutRadius);
            }
            else if (power == Power.Decoy)
            {
                Decoys.Add(new Decoy { X = x, Y = y, Z = z, T = Move.DecoyTime, By = p.Idx });
                Emit(HlEv.DecoyStart, p.Idx, 0, x, y, z, Move.DecoyTime);
            }
            else if (power == Power.Supply) supplyDrop(supplyAt);
        }

        // Ping (R): marks and reveals every living enemy within PingRange of the mech (the whole district) for PingTime; a marked enemy takes
        // PingDmg times damage. Costs PingCost Bandwidth and has a PingCooldown. The view sends a ring wave out and reveals each enemy as it reaches it.
        void castPing(Mech p)
        {
            if (p.Dead || FlTraceHidden) return;
            if (p.PingCd > 0) { Emit(HlEv.PowerDenied, p.Idx, (int)Power.Trace, p.X, p.Y, p.Z, 2); return; }
            float pingCost = Bandwidth.Cost(Power.Trace, p.Loadout.NetMkOf((int)Power.Trace), p.Stats.Uplink, Move);
            if (!(pingCost > 0f)) return;   // EX-2: as castPower, a free (or negative) Trace is never cast
            if (!p.Bw.Spend(pingCost)) { Emit(HlEv.PowerDenied, p.Idx, (int)Power.Trace, p.X, p.Y, p.Z, 0); return; }
            p.PingCd = HlTune.PingCooldown;
            Emit(HlEv.PowerCast, p.Idx, (int)Power.Trace, p.X, p.Y, p.Z, pingCost);
            int n = 0;
            foreach (var e in Enemies)
                if (e.Alive && Dist2(e.X, e.Z, p.X, p.Z) <= Move.TraceRadius * Move.TraceRadius) { e.Ping = Move.PingTime; n++; Emit(HlEv.Pinged, e.Id, p.Idx, e.X, e.CentreY, e.Z, Move.PingTime); }
            Emit(HlEv.PingStart, p.Idx, n, p.X, p.Y, p.Z, Move.TraceRadius);   // GDD-D267: the views reveal mobs, cameras, vaults and pods within V, fading (TraceIntel)
            flOnTrace(p);
        }

        // Supply: a pod lands on the nav node nearest the point that is at least SupplyMechClear from every living mech, with the usual marker,
        // so the race is on. Its repair or overclock roll comes from its own stream (seeded by the raid seed and the cast count), so the main
        // Rng and the next normal pod's roll do not move (exploit-hunter EX-7).
        internal int supplyNode(float x, float y, float z)
        {
            int n = Nav.NodeAt(x, y, z);
            if (n < 0 || !Nav.Alive[n] || !nodeClearOfMechs(n)) n = nearestNode(x, z, true);
            return n;
        }

        internal void supplyDrop(int n)
        {
            supplyCasts++;
            var rs = new SplitMix(Seed * 7919 + 13 + supplyCasts * 104729);
            var o = new Pod { Id = ++podIds, Type = PodRules.RollType(Rules, ref rs), X = Nav.NX[n], Y = Nav.NY[n], Z = Nav.NZ[n], T = HlTune.PodMarker };
            Pods.Add(o); PodsDropped++;
            Emit(HlEv.PodMarker, o.Id, (int)o.Type, o.X, o.Y, o.Z, o.T);
            Emit(HlEv.SupplyDropped, o.Id, (int)o.Type, o.X, o.Y, o.Z, o.T);
        }

        // True when the nav node is at least SupplyMechClear (horizontal) from every living mech. Supply and the normal pod node both pass through it.
        internal bool nodeClearOfMechs(int n)
        {
            float c2 = HlTune.SupplyMechClear * HlTune.SupplyMechClear;
            foreach (var q in Mechs) if (!q.Dead && Dist2(Nav.NX[n], Nav.NZ[n], q.X, q.Z) < c2) return false;
            return true;
        }

        int nearestNode(float x, float z, bool clearOfMechs = false)
        {
            int best = -1; float bd = float.MaxValue;
            for (int n = 0; n < Nav.Count; n++)
            {
                if (!Nav.Alive[n]) continue;
                if (clearOfMechs && !nodeClearOfMechs(n)) continue;
                float d = Dist2(Nav.NX[n], Nav.NZ[n], x, z);
                if (d < bd) { bd = d; best = n; }
            }
            return best;
        }

        void updateDecoys(float dt)
        {
            for (int i = Decoys.Count - 1; i >= 0; i--)
            {
                var d = Decoys[i]; d.T -= dt;
                if (d.T <= 0) { Decoys.RemoveAt(i); Emit(HlEv.DecoyEnd, 0, 0, d.X, d.Y, d.Z); } else Decoys[i] = d;
            }
        }

        // The decoy an enemy at (x, z) walks toward: the nearest one inside DecoyRange.
        public bool DecoyFor(float x, float z, out Decoy found)
        {
            found = default; float bd = Move.DecoyRange * Move.DecoyRange; bool any = false;
            foreach (var d in Decoys) { float q = Dist2(x, z, d.X, d.Z); if (q <= bd) { bd = q; found = d; any = true; } }
            return any;
        }

        void updateBlackouts(float dt)
        {
            for (int i = Blackouts.Count - 1; i >= 0; i--)
            {
                var b = Blackouts[i]; b.T -= dt;
                if (b.T <= 0) { Blackouts.RemoveAt(i); Emit(HlEv.BlackoutEnd, 0, 0, b.X, 0, b.Z); continue; }
                Blackouts[i] = b;
                // every living, landed enemy inside that this circle has not shut off yet; a sniper mid-hop is caught when it lands
                foreach (var e in Enemies)
                    if (e.Alive && !e.Dropping && e.State != EState.Jump && !b.Hit.Contains(e.Id) && Dist2(e.X, e.Z, b.X, b.Z) <= Move.BlackoutRadius * Move.BlackoutRadius)
                        shutOff(e, b, false);
            }
        }

        // The circle shuts `e` off, once per circle. Ordinary: the circle's remaining time (a late entrant), at least BlackoutMinOff. Boss: BossBlackoutFrac of
        // the circle, clamped to the time it has left (same minimum). An enemy that lands inside (landing) is off for at most BlackoutLandCap.
        // Overlapping circles do not stack: the longest remaining time wins.
        void shutOff(Enemy e, Blackout b, bool landing)
        {
            b.Hit.Add(e.Id);
            float d = b.T;
            if (e.Kind == EnemyKind.Boss) d = Math.Min(d, HlTune.BossBlackoutFrac * Move.BlackoutTime);
            if (landing) d = Math.Min(d, HlTune.BlackoutLandCap);
            d = Math.Max(HlTune.BlackoutMinOff, d);
            if (e.Off >= d) return;
            bool fresh = e.Off <= 0;
            e.Off = d;
            if (!fresh) return;
            e.Vx = e.Vz = 0;   // it stops where it stands; a wind-up is cut at reboot
            if (e.Latch >= 0) { e.Latch = -1; e.T = 0; }   // a latched tick lets go (and is disabled where it sits)
            if (e.Kind == EnemyKind.Drone) e.OffFall = true;
            if (e.K != null) eliteOff(e);   // GDD-D142: the lock ends, a surge is cancelled (it re-arms later)
            Emit(HlEv.EnemyOff, e.Id, (int)e.Kind, e.X, e.CentreY, e.Z, d);
        }

        // A drop-in touched down: any circle it lands in shuts it off (for at most BlackoutLandCap).
        void blackoutOnLand(Enemy e)
        {
            for (int i = 0; i < Blackouts.Count; i++)
            {
                var b = Blackouts[i];
                if (!b.Hit.Contains(e.Id) && Dist2(e.X, e.Z, b.X, b.Z) <= Move.BlackoutRadius * Move.BlackoutRadius) shutOff(e, b, true);
            }
        }

        // One tick of a shut-off enemy: it does nothing but obey gravity. Stagger still ticks; damage works as usual (hitEnemy).
        void stepOff(Enemy b, float dt)
        {
            if (b.Stag > 0) b.Stag = Math.Max(0, b.Stag - dt);
            if (b.Kind == EnemyKind.Drone)
            {
                if (!b.OffFall) return;
                b.Vy -= HlTune.DropGravity * dt; b.Vy = Math.Max(b.Vy, -25f);
                b.Y += b.Vy * dt;
                float land = FloorAt(b.X, b.Z, 1f, b.Y) + b.R;
                if (b.Y > land) return;
                b.Y = land; b.Vy = 0; b.OffFall = false;
                Emit(HlEv.DroneDown, b.Id, 0, b.X, b.Y, b.Z);
            }
            else if (b.Kind == EnemyKind.Sniper) sniperBody(b, dt);   // it stays on its perch; if the perch breaks it falls as usual
            else Fall(b, dt);
        }

        // The circle is over: the enemy wakes with any charge or wind-up reset and a short grace before it may act.
        void reboot(Enemy b)
        {
            b.Off = 0; b.OffFall = false;
            b.Wind = 0; b.Cd = Math.Max(b.Cd, HlTune.BlackoutGrace);
            if (b.K != null) { b.K.GunT = 0; b.K.Shots = 0; b.K.Locked = false; }   // GDD-D142: a burst or a spear's aim does not survive the circle
            if (b.State == EState.Tell || b.State == EState.Charge || b.State == EState.Slam || b.State == EState.Spear || b.State == EState.Lock || b.State == EState.Surge || b.State == EState.Roar || b.State == EState.Block || b.State == EState.Grab || b.State == EState.Throw || b.State == EState.Smash || b.State == EState.Sprint || b.State == EState.Stomp || b.State == EState.Hurl || LeapCrouch(b)) { b.State = EState.Hunt; b.T = 0; b.HitDone = false; b.Guard = false; b.HurlAt = -1; }   // Block: GDD-D105 (bossClock breaks it first)
            Emit(HlEv.EnemyOn, b.Id, (int)b.Kind, b.X, b.CentreY, b.Z);
        }

        // True when (x, z) is inside any live circle (views draw the enemies in it; the rules shut them off in updateBlackouts).
        public bool InBlackout(float x, float z)
        {
            foreach (var b in Blackouts) if (Dist2(x, z, b.X, b.Z) <= Move.BlackoutRadius * Move.BlackoutRadius) return true;
            return false;
        }

        Mech nearestPlayer(float x, float z)
        {
            Mech best = null; float bd = float.MaxValue;
            foreach (var q in Mechs)
            {
                if (q.Dead) continue;
                float d = (q.X - x) * (q.X - x) + (q.Z - z) * (q.Z - z);
                if (d < bd) { bd = d; best = q; }
            }
            return best;
        }

        // ---- waves (sim.js beginWave / updateWave): a queue released one stagger apart, cleared when empty and nobody is alive

        // The wave's drop queue at this level: see WaveTable.Counts (M2 GF-2).
        void beginWave(int n)
        {
            if (Responses) { if (n < Rules.Waves.Length) beginResponse(n, false); else beginBossStage(); return; }   // GDD-D209, D228: an Uplink raid's rosters are splice responses (RaidRelays) and the boss's adds, never a wave
            Wave = n; Breather = 0; SpawnT = 0; WaveT = 0; TailT = 0; Queue.Clear(); Held.Clear(); LullT = 0; FinalClear = false; WaveKills = 0; WaveQuota = 0; foreach (var m in Mechs) m.PackCalls = 0;
            FlPacksLeft = 0;
            w5Anchor = -1; w5Group = -1; w5Left = 0;   // GDD-D120: wave 5's groups (RaidExtract)
            rosterInto(n);
            WaveQuota = Unlanded;   // GDD-D171: the quota counts the Crackdown extras too
            planPods(n);
            Emit(HlEv.WaveStart, n);
        }

        // GDD-D228 (2): the boss stage starts at the hack (RaidExtract.activate): the boss and its adds (the last row of the table) join the drop list,
        // released by wave5Release in groups under the adds' cap. No wave index, no WaveStart.
        void beginBossStage()
        {
            int n = Rules.Waves.Length;
            UplinkStage = n; Breather = 0; SpawnT = 0; WaveT = 0; TailT = 0; Queue.Clear(); Held.Clear(); LullT = 0; FinalClear = false; WaveKills = 0; WaveQuota = 0; foreach (var m in Mechs) m.PackCalls = 0;
            w5Anchor = -1; w5Group = -1; w5Left = 0;
            rosterInto(n);
            planPods(n);
        }

        // Wave n's drop list joins the queue (wave 4's later groups, behind the live one, join Held).
        void rosterInto(int n)
        {
            // GDD-D244: a Liberation wave or a splice response under the Swarm vow doubles its drones and ticks (never the boss stage's adds)
            bool swarm = Rules.Swarming && (Spec.Kind == RaidKind.Liberation || Responses && n < Rules.Waves.Length);
            WaveTable.Counts(Rules, n, LevelNo, Plan, swarm, out int drones, out int walkers, out int elites);
            WaveTable.Roster(Rules, n, LevelNo, swarm, out int snipers, out int ticks, out int bulwarks);
            byte dc = swarm ? (byte)(0 | SwarmBit) : (byte)0, tc = swarm ? (byte)(4 | SwarmBit) : (byte)4;
            if (!HlRoster.BulwarksOn) bulwarks = 0;   // GDD-D190: Bulwarks are off in every mission
            if (LibFirstLight && n >= HlTune.LibCountFromWave)   // kr0 2026-12-01 (879b0221): shorter waves 3 to 5
            { drones = HlTune.LibCount(drones); walkers = HlTune.LibCount(walkers); snipers = HlTune.LibCount(snipers); ticks = HlTune.LibCount(ticks); bulwarks = HlTune.LibCount(bulwarks); }
            if (LibFirstLight && n == Rules.Waves.Length && ticks > 0)   // GDD-D281: First Light's wave 3: half the drones, its tick pack again and again, spaced out (libWaveStep)
            { drones /= 2; FlPacksLeft = FlTune.Wave3TickPacks - 1; FlPackSize = ticks; FlPackCode = tc; FlPackAt = FlTune.Wave3PackGap; }
            if (n == Rules.Waves.Length && Spec.Kind == RaidKind.Uplink) snipers += Tune.UplinkSnipers;
            bool boss = WaveTable.HasBoss(Rules, n, LevelNo);   // a boss takes the place of one Elite (GDD-D71)
            // GDD-D158 (3): from tier 6 a wave fields extra mobs, +1 every 2 tiers, at most 3: drones, walkers from tier 8
            int crackTier = HlTune.CrackdownOn ? CrackdownScaleTier : 0;
            int extra = HlTune.CrackWaveExtra(crackTier); byte extraCode = crackTier >= HlTune.CrackWaveWalkerFrom ? (byte)1 : (byte)0;
            if (boss && elites > 0) elites--;
            // drop order (GDD Wave pacing): the boss slot, then Bulwarks and walkers, snipers, drones, and last the tick pack (it lands together)
            if ((n == 4 || n == 5 && Spec.Kind == RaidKind.Liberation) && HlTune.Wave4Groups >= 3)   // GDD-D208: Liberation's wave 5 lands in three groups too (the First Light mission has no wave 4 or 5: its wave 3 stays one group, it opens with its ticks)
            {
                // GDD-D155: three groups, a lull between: Elites, walkers and half the drones; Bulwarks, snipers and the rest; the tick pack.
                int d1 = (drones + 1) / 2;
                if (boss) Queue.Add(6);
                for (int k = 0; k < elites; k++) Queue.Add(2);
                for (int k = 0; k < walkers; k++) Queue.Add(1);
                for (int k = 0; k < d1; k++) Queue.Add(dc);
                for (int k = 0; k < bulwarks; k++) Held.Add(5);
                for (int k = 0; k < snipers; k++) Held.Add(3);
                for (int k = 0; k < drones - d1; k++) Held.Add(dc);
                if (ticks > 0) { Held.Add(255); for (int k = 0; k < ticks; k++) Held.Add(tc); }
                for (int k = 0; k < extra; k++) Held.Add(extraCode);   // GDD-D158 (3): wave 4's Crackdown extras join its last group
                return;
            }
            bool ticksFirst = n == WaveTable.FirstTickWave(Rules);   // GDD-D171 (kr0 2026-11-22): the first wave with ticks opens with its pack (the Krew's first dash tip rides on it); GDD-D242: wave 2 on the shared table, wave 3 in a Liberation
            if (ticksFirst) for (int k = 0; k < ticks; k++) Queue.Add(tc);
            if (boss) Queue.Add(6);
            for (int k = 0; k < elites; k++) Queue.Add(2);
            for (int k = 0; k < bulwarks; k++) Queue.Add(5);
            for (int k = 0; k < walkers; k++) Queue.Add(1);
            for (int k = 0; k < snipers; k++) Queue.Add(3);
            for (int k = 0; k < drones; k++) Queue.Add(dc);
            for (int k = 0; k < extra; k++) Queue.Add(extraCode);   // GDD-D158 (3): the Crackdown extras, before the tick pack (it lands together)
            if (!ticksFirst) for (int k = 0; k < ticks; k++) Queue.Add(tc);
        }

        // The band a wave lands in: wave N in band N. The Wave5Elsewhere twist (the saved id stays) now puts wave 4 on the deck:
        // wave 5 always lands at the extraction point (GDD-D101).
        public int BandOf(int wave) => wave == 4 && Has(Twist.Wave5Elsewhere) ? 3 : Math.Min(5, Math.Max(1, wave));

        void updateWave(float dt)
        {
            if (Done) { if ((ExitT -= dt) <= 0) extract(); return; }
            if (Responses && Phase == ExtractPhase.Waves && Row < Rules.Waves.Length) openUplink();   // GDD-D209: the terminal lights (locked) at the drop (RaidExtract)
            if (Breather > 0 && !Responses) { if ((Breather -= dt) <= 0) beginWave(Wave + 1); return; }   // GDD-D228: an Uplink raid lands no roster at the drop (the stream starts at openUplink)
            if (Choosing || Phase == ExtractPhase.Approach) { if (Responses && !Choosing) updateResponses(dt); return; }   // GDD-D101: wave 5 waits for the activation; GDD-D209: the splice responses land meanwhile
            WaveT += dt; Stats.At(0, Row).Time += dt;
            int alive = 0; foreach (var e in Enemies) if (isWaveUnit(e)) alive++;   // the trickle, patrols, called and response drones are not the wave (GDD-D155)
            int row = Row;
            if (KillWave && WaveKills >= WaveQuota && (alive > 0 || Unlanded > 0))
            {
                // GDD-D171: the count is met. Nothing more of this wave lands; its units still up spill over and keep hunting (they no longer hold a wave).
                Queue.Clear(); Held.Clear(); LullT = 0;
                foreach (var e in Enemies) if (isWaveUnit(e)) e.Spill = true;
                alive = 0;
            }
            if (Queue.Count > 0 && row == Rules.Waves.Length && Phase >= ExtractPhase.Boss)
            {
                wave5Release(dt);   // GDD-D116, D120: staged lander, then groups under the cap
                // GDD-D120: the cap makes the queue wait for kills, and the old straggler rule only ran once the queue was empty. A minor that stays out of reach of every mech would hold the
                // whole wave (and so the raid) for ever: once the cap has held the queue CloseInAfter seconds, every living minor is marked and closes in (stragglerRecall), as at a wave's tail.
                if (w5Anchor >= 0 && Minors5Full() && (TailT += dt) >= HlTune.CloseInAfter)
                    foreach (var e in Enemies) if (e.Alive && !e.Marked && !e.Trickle && e.Id != ChargeBossId && e.Kind != EnemyKind.Boss) { e.Marked = true; Emit(HlEv.Marked, e.Id, 0, e.X, e.Y, e.Z); }
                if (!Minors5Full()) TailT = 0;
            }
            else if (Queue.Count > 0)
            {
                if ((SpawnT -= dt) <= 0)
                {
                    SpawnT = Rules.WaveStagger; byte k = Queue[0]; Queue.RemoveAt(0); Spawn(k);
                    if (CodeOf(k) == 4 && Queue.Count > 0 && CodeOf(Queue[0]) == 4) SpawnT = HlRoster.TickPackGap;   // a tick pack lands together
                }
            }
            else if (alive == 0 && Held.Count > 0)
            {
                // GDD-D155: the group is down: a lull, then the next lands
                if (LullT <= 0) LullT = HlTune.Wave4Lull;
                else if ((LullT -= dt) <= 0)
                {
                    LullT = 0; SpawnT = 0; TailT = 0;   // review m1: the new group's straggler clock starts fresh
                    while (Held.Count > 0) { byte k = Held[0]; Held.RemoveAt(0); if (k == 255) { if (Queue.Count > 0) break; continue; } Queue.Add(k); }
                }
            }
            else if (alive == 0)
            {
                if (FinalClear) return;                                                          // wave 5 is clear and the zone is charging: nothing more to drop
                if (!Responses) Emit(HlEv.WaveCleared, Wave);                                   // GDD-D228: an Uplink raid clears no wave (its boss stage ends quietly)
                if (row == Rules.Waves.Length && Phase == ExtractPhase.Waves) beginChoose();   // a raid with no wave before its last (one-wave rules): no point to reach
                else if (row == Rules.Waves.Length) { FinalClear = true; if (Phase == ExtractPhase.Boss) bossDown(); }   // GDD-D101: no boss or Elite fell this wave: the charge starts on the clear
                else if (Responses) return;                                                      // GDD-D228: nothing between the boss stage's rows to clear
                else if (row == Rules.Waves.Length - 1) openExtract();                           // GDD-D101: wave 4 is clear, the point lights (the revive check runs first)
                else { reviveCheck(); Breather = Rules.WaveBreather; }                             // G: a down partner comes back at the clear of waves 1 to 3
            }
            else if ((KillWave ? Math.Min(alive, KillsLeft) : alive) <= HlTune.MarkLast || (TailT += dt) >= HlTune.CloseInAfter)   // the last few, or any straggler once the wave has dragged on: mark them so they close in
                foreach (var e in Enemies) if (isWaveUnit(e) && !e.Marked) { e.Marked = true; Emit(HlEv.Marked, e.Id, 0, e.X, e.Y, e.Z); }
        }

        // ---- Extract (GDD-D37, GDD-D102): at 100% the prompt opens for 6 s; Enter extracts, the timer extracts. No Overtime.

        void beginChoose()
        {
            Choosing = true; ChooseT = Rules.ChooseTime;
            if (Phase != ExtractPhase.Waves) Phase = ExtractPhase.Choose;
            clearPods();                                  // pods on the floor despawn when the prompt opens (EX-6 default)
            Emit(HlEv.ChooseStart, 0, 0, 0, 0, 0, Rules.ChooseTime);
        }

        void updateChoose(float dt, PilotInput[] inputs)
        {
            // Any living pilot's press extracts everyone (GDD-D102: Overtime is gone, so there is nothing to vote on).
            bool extractNow = false;
            for (int i = 0; i < Mechs.Count; i++)
            {
                var inp = inputs != null && i < inputs.Length ? inputs[i] : default;
                if (!Mechs[i].Dead && inp.Has(PilotInput.Extract)) extractNow = true;
            }
            if (extractNow || (ChooseT -= dt) <= 0) { Choosing = false; Emit(HlEv.ChooseEnd, 1); extract(); }
        }

        // Every living mech goes with what it carries; scrap still on the floor is lost (GDD-D101: no sweep).
        void extract()
        {
            CubesLost = 0; foreach (var s in Scraps) CubesLost += s.Worth;
            Scraps.Clear();
            Banked = 0; foreach (var q in Mechs) if (!q.Dead) Banked += q.Scrap;   // a pilot down at the extract banks nothing (GDD-D136)
            CratesLeft = Crates.Count;
            foreach (var c in Crates) Emit(HlEv.CrateLost, c.Id, 0, c.X, c.Y, c.Z);   // a crate nobody opened is left behind
            Crates.Clear();
            State = RaidState.Extracted;
            Emit(HlEv.Extracted, Banked, CubesLost);   // B: the floor cubes left behind (the report's "floor cubes lost")
        }

        void lossCheck()
        {
            if (State != RaidState.Playing) return;
            foreach (var q in Mechs) if (!q.Dead) return;
            if (Spec.Kind == RaidKind.Convoy && convoyResume()) return;   // a crew wipe resumes at the last checkpoint
            State = RaidState.Lost; Banked = 0;
            Emit(HlEv.RaidLost, Row);   // GDD-D228: the Uplink stage in an Uplink raid
        }

        // ---- spawns: wave N lands in band N of the climb (Undercity, avenue, deck, civic strip, podium), on a standable
        // node at least SpawnFar from every mech when one is in reach, else at least SpawnNear (game-feel review, items 5, 8)

        public bool InBand(int band, int n)
        {
            var lv = Level; int x = Nav.NX[n], y = Nav.NY[n];
            switch (band)
            {
                case 0: return true;                     // anywhere (a redeploy)
                case 1: return x < (lv.SlumMid > 0 ? lv.SlumMid : lv.AvA);   // Undercity pass C: the slum holds bands 1 and 2 (GDD-D196)
                case 2: return x >= (lv.SlumMid > 0 ? lv.SlumMid : lv.AvA) && x < lv.AvB && y < RaidGen.DeckY;
                case 3: return x >= lv.DeckX - 2 && x < lv.AvB + 10 && y >= RaidGen.DeckY;
                case 4: return x >= lv.AvB && x < lv.PodX && y < RaidGen.PodY;
                default: return x >= lv.PodX - 4;
            }
        }

        readonly List<int> cands = new List<int>();

        public int pickSpawn(int band, bool walks)
        {
            if (Spec.Kind == RaidKind.Liberation && band > 0) { int lr = pickLibRing(walks); if (lr >= 0) return lr; }   // GDD-D208: a Liberation wave lands 60 to 100 m round the zone, in the called sector
            if (RespOn && band > 0 && Phase == ExtractPhase.Approach) { int rr = pickResponse(walks); if (rr >= 0) return rr; }   // GDD-D209: a splice response lands 60 to 100 m from the splicer, toward its next goal
            // GDD-D101, D103: from the activation on, every band drop and redeploy (band 0 too) lands around the terminal, past the full zone
            if (Phase >= ExtractPhase.Boss) { int a = pickOutside(HlTune.AroundLo, HlTune.AroundHi, walks); if (a >= 0) return a; }
            // first choice: a drop a mech can see (review M1, pacing). Wave 1 lands 40 to 90 m out in sight of the
            // insertion; later waves 60 to 100 m out (and along the path) inside their band, when the band is in sight.
            if (band >= 0)   // band 0: a redeploy, anywhere in sight
            {
                bool first = band == 1 && Row <= 1 && !Responses;   // GDD-D228: no wave 1 in an Uplink raid
                float lo = first ? HlTune.FirstWaveMin : HlTune.SpawnFar, hi = first ? HlTune.FirstWaveMax : HlTune.SpawnMaxPath;
                cands.Clear();
                for (int n = 0; n < Nav.Count; n++)
                {
                    if (!Nav.Alive[n] || !InBand(band, n) || nearZone(n)) continue;
                    if (first && !firstWaveOk(n)) continue;
                    if (!first && Nav.PathMetres(Flow, n) > HlTune.SpawnMaxPath) continue;
                    if (walks && Nav.PathMetres(Flow, n) == float.MaxValue) continue;   // a walker must be able to reach a mech (N6)
                    bool near = false, seen = false;
                    foreach (var q in Mechs)
                    {
                        if (q.Dead) continue;
                        float d = (float)Math.Sqrt(Dist2(Nav.NX[n], Nav.NZ[n], q.X, q.Z));
                        if (d < lo) { near = true; break; }
                        if (d > hi || seen) continue;
                        if (Los(q.X, q.Y + Move.EyeHeight, q.Z, Nav.NX[n] + 0.5f, Nav.NY[n] + 5f, Nav.NZ[n] + 0.5f)) seen = true;
                    }
                    if (seen && !near) cands.Add(n);
                }
                if (cands.Count > 0) return cands[Rng.Range(0, cands.Count)];
            }
            bool firstWave = band == 1 && Row <= 1 && !Responses;
            for (int pass = 0; pass < 4; pass++)
            {
                cands.Clear();
                for (int n = 0; n < Nav.Count; n++)
                {
                    if (!Nav.Alive[n] || nearZone(n)) continue;
                    if (pass < 3 && !InBand(band, n)) continue;
                    if (firstWave && !firstWaveOk(n)) continue;
                    float near = float.MaxValue;
                    foreach (var q in Mechs) if (!q.Dead) near = Math.Min(near, Dist2(Nav.NX[n], Nav.NZ[n], q.X, q.Z));
                    near = (float)Math.Sqrt(near);
                    if (near < (pass == 0 ? HlTune.SpawnFar : HlTune.SpawnNear)) continue;
                    if (pass < 2 && Nav.PathMetres(Flow, n) > HlTune.SpawnMaxPath + (pass == 0 ? 0 : 40)) continue;
                    if (walks && Nav.PathMetres(Flow, n) == float.MaxValue && pass < 3) continue;
                    if (pass == 3 && near > HlTune.SpawnFar + 40) continue;
                    cands.Add(n);
                }
                if (cands.Count > 0) return pass >= 2 ? nearestShare(cands) : cands[Rng.Range(0, cands.Count)];
            }
            if (Phase >= ExtractPhase.Boss) { int a = pickOutside(HlTune.AroundLo, 1000f, walks); if (a >= 0) return a; }
            return Nav.NodeAt(Mechs[0].X + 40, 1, Mechs[0].Z);
        }

        // Undercity pass B (CP-7, EX-2; BOARD "Undercity pass B: plan" Round 2): wave 1 lands, in the Undercity only, on the street floor under open
        // sky: never on the terrace mound, never under the walled block's gate mass and never within 8 m of its gate. The mound and gate rects come
        // from the seed (RaidLevel.Under, UndercityGen), so every peer builds the same ones. InBand stays as it was (pods, the Elite pick, the Foundry).
        public const int FirstWaveGatePad = 8;
        bool firstWaveOk(int n)
        {
            var u = Level.Under;
            if (u == null || Level.Profile != ProfileId.Undercity) return true;
            int x = Nav.NX[n], y = Nav.NY[n], z = Nav.NZ[n];
            if (y != 1 || u.InMound(x, z) || u.NearGate(x, z, FirstWaveGatePad)) return false;
            var g = Level.Grid;
            for (int k = y; k < g.H; k++) if (g.Get(x, k, z) != 0) return false;
            return true;
        }

        // The band is far from the mechs (the district is 400 x 336 m, QA run 3: first walker contact after ~100 s): inside it, drop on the nearest quarter of the
        // candidates to a mech, so a wave comes in at the band's near edge and not from the far corner. The band still decides where.
        struct NearKey { public float D; public int N; }
        sealed class NearOrder : IComparer<NearKey>
        {
            public int Compare(NearKey a, NearKey b) { int c = a.D.CompareTo(b.D); return c != 0 ? c : a.N.CompareTo(b.N); }   // distance, then node id: a tie never depends on the sort's internals
        }
        static readonly NearOrder nearOrder = new NearOrder();
        NearKey[] nearBuf = new NearKey[64];   // reused: every slot below c.Count is written before the sort

        int nearestShare(List<int> c)
        {
            int keep = Math.Max(1, c.Count / 4);
            if (nearBuf.Length < c.Count) nearBuf = new NearKey[Math.Max(c.Count, nearBuf.Length * 2)];
            for (int i = 0; i < c.Count; i++)
            {
                float d = float.MaxValue; int n = c[i];
                foreach (var q in Mechs) if (!q.Dead) d = Math.Min(d, Dist2(Nav.NX[n], Nav.NZ[n], q.X, q.Z));
                nearBuf[i] = new NearKey { D = d, N = n };
            }
            Array.Sort(nearBuf, 0, c.Count, nearOrder);
            return nearBuf[Rng.Range(0, keep)].N;
        }

        // Queue codes: 0 riot drone, 1 police walker, 2 Elite walker, 3 rooftop sniper, 4 tick drone, 5 Bulwark, 6 boss.
        // GDD-D244: a queue code with SwarmBit lands a swarm unit (a drone or a tick of a swarm roster); the bit is set only under the Swarm vow,
        // so every other raid's queue hashes as before.
        internal const byte SwarmBit = 0x40;
        internal static byte CodeOf(byte k) => k == 255 ? k : (byte)(k & ~SwarmBit);
        bool swarmNext;   // the next dropIn is a swarm unit (Spawn of a SwarmBit code, the stream's swarm drone card)

        internal void Spawn(byte k)
        {
            if (k != 255 && (k & SwarmBit) != 0) { swarmNext = true; Spawn(CodeOf(k)); swarmNext = false; return; }
            if (k == 3) { spawnSniper(); return; }
            if (k == 4) { spawnTick(); return; }
            if (k == 6 && WardenWave) { spawnWarden(); return; }   // GDD-D133 (RaidWarden): the switch is on and this is the Uplink Warden
            if (k == 6 && WaveTable.DeckJuggernaut(Rules, Row, LevelNo)) { spawnDeckBoss(); return; }   // GDD-D134 (RaidDeckBoss): the switch is on and this is the overpass Juggernaut
            var kind = k == 0 ? EnemyKind.Drone : k == 5 ? EnemyKind.Bulwark : k == 6 ? EnemyKind.Boss : EnemyKind.Walker;
            int n = kind == EnemyKind.Boss ? pickBossSpawn() : k == 2 ? pickEliteSpawn(BandOf(Row)) : pickSpawn(BandOf(Row), kind != EnemyKind.Drone);
            if (n < 0) return;
            var e = dropIn(kind, k == 2, Nav.NX[n], Nav.NZ[n], Nav.NY[n]);
            if ((k == 6 || k == 2) && atPoint() && ChargeBossId == 0) ChargeBossId = e.Id;   // GDD-D101: its death starts the charge
        }

        // The size of a body, in the sim's metres.
        public void BodyOf(EnemyKind kind, bool elite, out float r, out float h)
        {
            switch (kind)
            {
                case EnemyKind.Drone: r = HlTune.DroneRadius; h = 2f; break;
                case EnemyKind.Sniper: r = HlRoster.SniperRadius; h = HlRoster.SniperHeight; break;
                case EnemyKind.Tick: r = HlRoster.TickRadius; h = HlRoster.TickHeight; break;
                case EnemyKind.Bulwark: r = HlRoster.BulwarkRadius; h = HlRoster.BulwarkHeight; break;
                case EnemyKind.Boss: r = HlRoster.BossRadius; h = Move.BossHeight; break;
                default: r = HlTune.WalkerRadius * (elite ? HlTune.EliteSize : 1f); h = HlTune.WalkerHeight * (elite ? HlTune.EliteSize : 1f); break;
            }
        }

        // Lab hook: drops one enemy in at x, z exactly like a wave spawn (same drop-in, same EnemySpawn and EnemyLanded events,
        // the next id from EnemyIds, the raid RNG used only for the opening cooldown a normal spawn also rolls). It lands on
        // the highest floor under x, z. Only walkers come elite (as in the wave queue). Returns the enemy. Only the Lab calls
        // it: an InputLog replay cannot reproduce it.
        public Enemy SpawnAt(EnemyKind kind, bool elite, float x, float z)
        {
            elite = elite && kind == EnemyKind.Walker;
            BodyOf(kind, elite, out float r, out _);
            return dropIn(kind, elite, x, z, FloorAt(x, z, r, District.Grid.H));
        }

        // Lab hook: removes every living enemy at once with no scrap, no kill credit, no stats and no event (there is no
        // despawn event; views follow the Enemies list). Orbs already in flight keep flying. A replay cannot reproduce it.
        public void ClearEnemies() { Enemies.Clear(); relaysDevReset(); }   // GDD-D167 (AH-10): the relays post their guards again

        Enemy dropIn(EnemyKind kind, bool elite, float x, float z, float floorY)
        {
            if (Level.Interiors.Any) { BodyOf(kind, elite, out float hr, out _); floorY = UnderRoofFloor(x, z, floorY, kind == EnemyKind.Drone ? 1f : hr); }   // RaidInteriors (GDD-D202): never a floor on a hall's roof
            var e = new Enemy { Id = ++EnemyIds, Kind = kind, Elite = elite, X = x, Z = z, Dropping = true, Head = (float)Math.PI * 1.5f };
            e.DmgMul = LevelScale.Dmg(Rules, LevelNo) * (e.Elite ? HlTune.EliteDmg : 1f) * (UplinkEase ? HlTune.Alert1UplinkDamage : 1f);   // GDD-D226 (4)
            if ((e.Elite || kind == EnemyKind.Boss) && CarrierId == 0 && !dirNoCrate && crateWanted()) CarrierId = e.Id;   // GDD-D229: a stream Elite carries none   // the first Elite or boss carries the salvage crate, if any living pilot lacks an item (GDD-D88)
            if (kind == EnemyKind.Drone) { e.Hp = Move.DroneHp * LevelScale.DroneHp(Rules, LevelNo); e.R = HlTune.DroneRadius; e.H = 2f; e.Y = floorY + HlTune.DroneHover + HlTune.DropHeight * 0.6f; }
            else if (kind >= EnemyKind.Sniper)
            {
                BodyOf(kind, false, out e.R, out e.H);
                switch (kind)
                {
                    case EnemyKind.Sniper: e.Hp = HlRoster.SniperHp * LevelScale.WalkerHp(Rules, LevelNo); e.Y = floorY + HlTune.DropHeight * 0.6f; e.Head = 0; break;
                    case EnemyKind.Tick: e.Hp = HlRoster.TickHp * LevelScale.DroneHp(Rules, LevelNo); e.Y = floorY + HlRoster.TickDropHeight; break;
                    case EnemyKind.Bulwark: e.Hp = HlRoster.BulwarkHp * LevelScale.WalkerHp(Rules, LevelNo); e.Y = floorY + HlTune.DropHeight; break;
                    default: e.Hp = HlRoster.BossHp * LevelScale.WalkerHp(Rules, LevelNo) * HlRoster.BossEase(LevelNo); e.Y = floorY + HlTune.DropHeight; break;
                }
                e.Cd = 1f;
            }
            else
            {
                float s = e.Elite ? HlTune.EliteSize : 1f;
                e.Hp = Move.WalkerHp * (e.Elite ? HlTune.EliteHp : 1f) * LevelScale.WalkerHp(Rules, LevelNo); e.R = HlTune.WalkerRadius * s; e.H = HlTune.WalkerHeight * s;
                e.Y = floorY + HlTune.DropHeight; e.Cd = 1f;
            }
            if (Level.Interiors.Any) e.Y = Math.Max(floorY, CapDropY(x, z, e.Y, e.H, e.Kind == EnemyKind.Drone ? 1f : e.R));   // RaidInteriors (GDD-D202): under a hall's roof a drop starts under the ceiling; over a bay or outside, as before
            if (HlTune.CrackdownOn && kind != EnemyKind.Boss && kind != EnemyKind.Part)   // GDD-D179: lighter below tier 3; GDD-D158 (3): tougher from tier 5
            {
                int ct = CrackdownScaleTier;
                e.Hp *= HlTune.CrackHpMul(ct);
                if (ct >= HlTune.CrackScaleFrom) e.DmgMul *= HlTune.CrackDmgMul(ct);
            }
            if (LibFirstLight && kind != EnemyKind.Boss && kind != EnemyKind.Part && !e.Elite) e.Hp *= HlTune.LibHpMul;   // kr0 2026-12-01 (GDD-D251): the Elite is full strength;   // kr0 2026-12-01 (879b0221): lighter mobs in a Liberation (First Light is one)
            if (swarmNext && (kind == EnemyKind.Drone || kind == EnemyKind.Tick)) { e.SwarmUnit = true; e.Hp *= Rules.SwarmHp; }   // GDD-D244: half max health
            e.MaxHp = e.Hp; e.Cd = Math.Max(e.Cd, 0.6f + Rng.Float());
            armElite(e);   // GDD-D142: the Riot Captain's kit (switch RulesProfile.EliteKit)
            rollExposed(e);   // GDD-D153 (8): the St0len OEM Plans' weak-point marker (RaidCombat); a Warden's own marker is set in wardenBody
            Enemies.Add(e); Spawned++; if (e.Elite) EliteSpawned++;
            Emit(HlEv.EnemySpawn, e.Id, (int)kind, e.X, floorY, e.Z, e.Elite ? 1 : 0);
            return e;
        }

        // ---- flow toward the mechs, rebaked where the district changed

        public readonly Nav.Field Flow = new Nav.Field();
        // Diagnostics for QA and tuning runs (not in StateHash, never read by a rule): enemies put back by unstick (StuckT 6 s), by the near-stall rule (StragStall) and by the far rule (StragAfter).
        public int RedeployUnstuck, RedeployStall, RedeployFar;
        public int EliteSpawned, EliteUnstuck, EliteStall, EliteFar;   // the same, for Elite walkers only (and how many dropped in), for the FitElite before/after
        readonly List<int> goals = new List<int>();

        void RefreshFlow()
        {
            foreach (var b in District.NavDirty) Nav.Rebake(b[0], b[1], b[2], b[3]);
            District.NavDirty.Clear();
            goals.Clear();
            foreach (var q in Mechs) if (!q.Dead) goals.Add(Nav.NodeAt(q.X, q.Y, q.Z));
            if (Truck != null) convoyGoals(goals);
            Nav.Flow(Flow, goals);
            bool bs = false;
            foreach (var e in Enemies) if (e.Alive && e.Kind == EnemyKind.Boss) { bs = true; break; }
            if (bs) { Nav.Flow(FlowBoss, goals, Nav.FitBoss); bossFlowTick = Tick; }
            bool el = false;
            foreach (var e in Enemies) if (e.Alive && e.Elite) { el = true; break; }
            if (el) { Nav.Flow(FlowElite, goals, Nav.FitElite); eliteFlowTick = Tick; }
        }

        // An Elite walker (7 x 7 cells, 10 tall) follows a field over nodes it fits, like the boss (TDD-D28 part 2, FitElite); where that field has no answer it falls back
        // to the walker field. Walkers, Bulwarks and drones keep the plain field, so only a raid with an Elite pays for it or changes.
        public readonly Nav.Field FlowElite = new Nav.Field();
        int eliteFlowTick = -1;
        internal bool EliteRouteOk(int n)
        {
            if (n < 0) return false;
            if (eliteFlowTick < 0 || Tick - eliteFlowTick >= (int)(HlTune.FlowEvery * FixedClock.Hz)) { Nav.Flow(FlowElite, goals, Nav.FitElite); eliteFlowTick = Tick; }   // the walker field's cadence (RefreshFlow), not once a tick
            return Nav.Fits(n, Nav.FitElite) && n < FlowElite.Dist.Length && FlowElite.Dist[n] != int.MaxValue;
        }

        // The boss follows a field over nodes it fits (QA run 3: it is 7.4 m wide and 16 m tall, the walker nodes are baked for a 5 x 5 m foot and 11 m of air); where that field has no
        // answer it falls back to the walker field. The Bulwark's body is the walker's footprint and height, so it keeps the walker field.
        public readonly Nav.Field FlowBoss = new Nav.Field();
        // True when the boss's node has no route to a mech over nodes the boss fits (an overhang, a deck or a gap in the way).
        int bossFlowTick = -1;
        internal bool BossIsolated(Enemy b)
        {
            int n = Nav.NodeAt(b.X, b.Y, b.Z);
            return n >= 0 && n < FlowBoss.Dist.Length && FlowBoss.Dist[n] == int.MaxValue;
        }
        // A drop-in node the boss fits and can walk to a mech from (the field is refreshed so a drop before the first boss still has one).
        internal bool BossRouteOk(int n)
        {
            if (n < 0) return false;
            if (bossFlowTick != Tick) { Nav.Flow(FlowBoss, goals, Nav.FitBoss); bossFlowTick = Tick; }
            return n < FlowBoss.Dist.Length && FlowBoss.Dist[n] != int.MaxValue;
        }
        internal int NextNode(Enemy b)
        {
            int n = Nav.NodeAt(b.X, b.Y, b.Z);
            var wide = b.Kind == EnemyKind.Boss ? FlowBoss : b.Elite ? FlowElite : null;
            if (wide == null) return Nav.Downhill(Flow, n);
            if (n >= 0 && n < wide.Dist.Length && wide.Dist[n] == int.MaxValue)
            {   // standing on a node it does not fit (dropped in a tight spot, or nudged there): walk to the nearest node it does fit
                int best = -1; float bd = float.MaxValue; int cx = (int)Math.Floor(b.X / Nav.S), cz = (int)Math.Floor(b.Z / Nav.S);
                for (int dz = -3; dz <= 3; dz++)
                    for (int dx = -3; dx <= 3; dx++)
                    {
                        int ax = cx + dx, az = cz + dz; if (ax < 0 || az < 0 || ax >= Nav.NW || az >= Nav.ND) continue;
                        foreach (int m in Nav.Cols[az * Nav.NW + ax])
                        {
                            if (m >= wide.Dist.Length || wide.Dist[m] == int.MaxValue || Math.Abs(Nav.NY[m] - b.Y) > 3) continue;
                            float d = Dist2(Nav.NX[m], Nav.NZ[m], b.X, b.Z); if (d < bd) { bd = d; best = m; }
                        }
                    }
                if (best >= 0) return best;
            }
            int nx = Nav.Downhill(wide, n);
            return nx >= 0 ? nx : Nav.Downhill(Flow, n);
        }

        // ---- helpers

        internal void Emit(HlEv t, int a, int b = 0, float x = 0, float y = 0, float z = 0, float v = 0, Grade g = Grade.None,
            float x2 = 0, float y2 = 0, float z2 = 0) =>
            Events.Add(new HlEvent { Type = t, A = a, B = b, X = x, Y = y, Z = z, V = v, G = g, X2 = x2, Y2 = y2, Z2 = z2 });

        public static float AngTo(float a, float target, float rate, float dt)
        {
            float d = target - a;
            while (d > Math.PI) d -= (float)(2 * Math.PI);
            while (d < -Math.PI) d += (float)(2 * Math.PI);
            float m = rate * dt;
            a += Math.Abs(d) <= m ? d : Math.Sign(d) * m;
            if (a > Math.PI) a -= (float)(2 * Math.PI); else if (a < -Math.PI) a += (float)(2 * Math.PI);
            return a;
        }

        static float Dist2(float ax, float az, float bx, float bz) => (ax - bx) * (ax - bx) + (az - bz) * (az - bz);

        // FNV-1a over every field a rule reads (reviewer D2): two raids with the same hash are in the same state.
        // Not hashed, because no rule reads them: Mech.Firing, LastGrade, Kills, Cue (a HUD cue timer), AimPitch (view);
        // Enemy.Flash (view), Orb.From, Raid.Spawned, Banked (counters). It is a same-build guarantee
        // (System.Math is not bit-identical across runtimes; TDD-D26 is host-authoritative).
        public ulong StateHash()
        {
            var h = StateHasher.Start();
            h.U((ulong)Tick); h.U(Rng.S); h.U((ulong)State); h.U((ulong)Wave); if (UplinkStage != 0) { h.U(0x57A6); h.U((ulong)UplinkStage); } h.F(SpawnT); h.F(Breather); h.F(WaveT); h.F(ExitT); if (TailT > 0) { h.U(0x7A1); h.F(TailT); } h.B(Done); h.B(WavesOn);
            if (supplyCasts > 0) { h.U(0x5C1); h.U((ulong)supplyCasts); } h.U((ulong)Blackouts.Count); foreach (var bo in Blackouts) { h.U((ulong)bo.Id); h.F(bo.X); h.F(bo.Z); h.F(bo.T); h.U((ulong)bo.Hit.Count); foreach (var id in bo.Hit) h.U((ulong)id); }
            if (Decoys.Count > 0) { h.U(0xDEC0); h.U((ulong)Decoys.Count); foreach (var d in Decoys) { h.F(d.X); h.F(d.Y); h.F(d.Z); h.F(d.T); } }
            h.U((ulong)EnemyIds); h.F(MechSpeed); h.U((ulong)LevelNo); h.B(Choosing); h.F(ChooseT);
            if (Plan != null) { h.U((ulong)Plan.Condition); h.U((ulong)Plan.Twist); }
            HashPods(ref h);
            HashExtract(ref h);
            HashGarrisons(ref h);
            HashConvoy(ref h);
            HashStrike(ref h);
            HashFirstLight(ref h);
            HashLiberation(ref h);   // GDD-D208: nothing outside a Liberation
            HashTutorial(ref h);     // GDD-D213: nothing unless the raid trains
            if (Truck == null) HashConvoyHazards(ref h);   // GDD-D206: an Uplink's or a Sabotage's crew hazards, only once one is tripped (a Convoy hashes them in HashConvoy)
            HashHazards(ref h);   // slice 8: nothing until a vat spills or a dev pool (the topple rides District.Hash)
            if (Tune.UplinkSniperRefill > 0f) h.F(refillT);   // the Foundry Uplink's refill clock; off (and unhashed) by default
            HashCrackdown(ref h);   // GDD-D137: nothing below tier 1
            h.U((ulong)Queue.Count); foreach (var k in Queue) h.U(k);
            if (WaveKills != 0 || WaveQuota != 0) { h.U(0xD171); h.U((ulong)WaveKills); h.U((ulong)WaveQuota); }   // GDD-D171
            if (Held.Count > 0 || LullT > 0) { h.U(0x4E1D); h.U((ulong)Held.Count); foreach (var k in Held) h.U(k); h.F(LullT); }   // GDD-D155: wave 4's groups
            foreach (var p in Mechs)
            {
                h.F(p.X); h.F(p.Y); h.F(p.Z); h.F(p.Vx); h.F(p.Vz); h.F(p.Vy); h.B(p.Grounded); h.B(p.Dead); h.F(p.Leg); h.F(p.Aim);
                h.F(p.AimX); h.F(p.AimY); h.F(p.AimZ); h.F(p.Armor); h.F(p.MaxArmor); h.F(p.Heat); h.F(p.Over); h.F(p.Cool);
                h.F(p.DashT); h.F(p.DashCd); h.F(p.JetT); h.F(p.JetCd); h.B(p.JetReady); h.B(p.AirDashReady); if (p.LedgeUsed) { h.U(0x7A17); h.B(p.LedgeReady); h.F(p.LedgeCd); h.F(p.JetFromY); }   /* GDD-D284: hashed once a vault fires */ if (p.Running || p.RunOn) { h.U(0x2A79); h.B(p.Running); h.B(p.RunOn); }   /* GDD-D283: hashed only while set */ h.F(p.ShoveT); h.F(p.ShoveX); h.F(p.ShoveZ);
                h.F(p.Atb); h.F(p.Ring); h.F(p.Retract); h.F(p.PileT); h.U((ulong)p.Combo); h.F(p.ComboT); h.U((ulong)p.Scrap); h.U(p.Prev);
                h.F(p.Bw.Value); h.F(p.Taken); h.F(p.Overclock); h.U(p.Loadout.Hash()); h.B(p.InMap); h.B(p.InVision); h.B(p.NetOut); h.F(p.BwWait); h.U(p.PrevPower);
                if (p.Stats.Active != ActiveKind.None) h.F(p.AbilCd);
                if (p.PingCd > 0) { h.U(0x91C); h.F(p.PingCd); } if (p.LandCd > 0) { h.U(0x1A4D); h.F(p.LandCd); }
                if (p.Stats.Nanite) { h.F(p.UnhitT); h.F(p.NaniteAcc); }
                if (p.Stats.Heavy == HeavyKind.Plasma) { h.U(0xBEA); h.F(p.BeamE); h.F(p.BeamCool); h.B(p.BeamLock); h.B(p.Beaming); }
                if (p.CrateItem != 0) h.U((ulong)p.CrateItem);
                h.B(p.Still); h.U((ulong)p.HistAt); for (int k = 0; k < p.HistX.Length; k++) { h.F(p.HistX[k]); h.F(p.HistZ[k]); }
                if (p.ActivateT > 0) { h.U(0xAC7); h.F(p.ActivateT); }
                if (p.SlamDmg > 0) { h.U(0x51A3); h.F(p.SlamDmg); h.U((ulong)p.SlamBy); } if (p.SpearImmT > 0) { h.U(0x5B1); h.F(p.SpearImmT); }   // GDD-D142
                if (p.RelinkLeft > 0 || p.RelinkT > 0 || p.RelinkGuardT > 0 || p.RelinkUsed) { h.U(0x9E11); h.U((ulong)p.RelinkLeft); h.F(p.RelinkT); h.F(p.RelinkGuardT); h.U(p.RelinkUsed ? 1UL : 0UL); }   // GDD-D240
                if (p.WinchOn != 0) { h.U(0x3C4); h.U((ulong)p.WinchOn); h.U((ulong)p.WinchId); h.U((ulong)p.WinchLeft); h.F(p.WinchAx); h.F(p.WinchAy); h.F(p.WinchAz); h.F(p.WinchT); h.F(p.WinchYankT); h.B(p.WinchQueued); h.B(p.WinchHeld); h.U((ulong)p.WinchNo); h.U((ulong)p.WinchCx); h.U((ulong)p.WinchCy); h.U((ulong)p.WinchCz); }   // GDD-D168
                if (p.WinchGrace > 0) { h.U(0x3C5); h.F(p.WinchGrace); }
                HashSquadMech(ref h, p);   // GDD-D145: the camping window and the fire turn
                HashPackMech(ref h, p);    // GDD-D149: the ram beat and the pack's call clock
            }
            foreach (var e in Enemies)
            {
                h.U((ulong)e.Id); h.U((ulong)e.Kind); h.B(e.Elite); h.B(e.Alive); h.B(e.Dropping); h.B(e.Marked); if (e.Iso > 0) { h.U(0x150); h.F(e.Iso); } if (e.Ping > 0) { h.U(0x91); h.F(e.Ping); } if (e.Strag > 0) { h.U(0x5C3); h.F(e.Strag); }
                h.F(e.X); h.F(e.Y); h.F(e.Z); h.F(e.Vx); h.F(e.Vy); h.F(e.Vz); h.F(e.Head); h.F(e.Hp); h.F(e.MaxHp); h.F(e.R); h.F(e.H);
                h.U((ulong)e.State); h.F(e.T); h.F(e.Cd); h.F(e.Stag); h.F(e.StrafeT); h.F(e.Strafe);
                h.F(e.KnockT); h.F(e.KVx); h.F(e.KVz); h.F(e.KStruct); h.U((ulong)(e.KnockBy + 1)); h.F(e.Cx); h.F(e.Cz); h.B(e.HitDone);
                h.F(e.StuckT); h.F(e.StuckX); h.F(e.StuckZ); h.F(e.Wind); h.F(e.DmgMul); h.U((ulong)(e.PodId + 1)); h.B(e.Overclocked); h.U((ulong)(e.LastBy + 1)); h.U((ulong)e.LastKind); h.U((ulong)e.LastGrade);   // killBot reads LastGrade (a Perfect kill doubles scrap)
                if (e.SlowT > 0) h.F(e.SlowT);
                if (e.WinchStun || e.WinchLock > 0 || e.YankBy != 0) { h.U(0x3C6); h.B(e.WinchStun); h.F(e.WinchLock); h.U((ulong)e.YankBy); }   // GDD-D170
                if (e.Burst != 0) { h.U(0xB0257); h.U((ulong)e.Burst); }
                if (e.Trickle) h.U(0x7C1);
                if (e.Stream != 0) { h.U(0x57E); h.U(e.Stream); }   // GDD-D229
                if (e.SwarmUnit) h.U(0x5A7A);   // GDD-D244: a swarm unit (only a raid under the Swarm vow sets it)
                if (e.Spill) h.U(0x5B11);   // GDD-D171: a wave unit left up after its wave's kill count was met
                if (e.Crack) h.U(0xC2A);   // GDD-D137: a Crackdown patrol unit
                if (e.Patrol != 0) { h.U(0xF1D); h.U(e.Patrol); h.U((ulong)e.PatrolWp); h.B(e.PatrolHot); }   // kr0 2026-12-02: a First Light patrol drone
                if (e.Tut != 0) { h.U(0x7E7C); h.U(e.Tut); }   // GDD-D213: a First Light training unit
                if (e.Exposed) h.U(0xE805);   // GDD-D153 (8): a marked weak-point mob (only a raid under the Plans sets it)
                if (e.Climbing) { h.U(0xC11B); h.U((ulong)(e.Nx + 1)); h.U((ulong)(e.Nz + 1)); h.B(e.ClimbUp); h.F(e.StuckY); }
                if (e.PerfBy >= 0) { h.U(0x7A4D); h.U((ulong)e.PerfBy); h.U((ulong)e.PerfTick); h.B(e.Chained); }
                if (e.Off > 0 || e.OffFall) { h.U(0x0FF); h.F(e.Off); h.B(e.OffFall); }
                if (e.Roster) { h.U(0x4A5); h.U((ulong)(e.Perch + 1)); h.F(e.Ax); h.F(e.Ay); h.F(e.Az); h.F(e.JumpIn); h.F(e.FallFrom); h.F(e.Aux); h.F(e.Retry); h.U((ulong)(e.Latch + 1)); h.F(e.Shield); h.U((ulong)e.Phase); h.U((ulong)e.Owner); h.F(e.Weak); h.F(e.Swarm); h.F(e.Crouch); h.F(e.FinX); h.F(e.FinY); h.F(e.FinZ); }
                if (e.Kind == EnemyKind.Boss) { h.U(0xB10C); h.F(e.BlockCd); h.U((ulong)e.Blocks); h.B(e.Guard); h.B(e.Ricochet); h.F(e.SmashCd); if (e.Sprays != 0 || e.BoltKills != 0) { h.U(0x5B4A7); h.U((ulong)e.Sprays); h.U((ulong)e.BoltKills); } }
                if (e.Dread) { h.U(0xD7EAD); h.F(e.QuakeCd); h.F(e.LeapCd); h.B(e.Quaking); h.U((ulong)e.Volley); }   // kr0 2026-11-18: hand-built bosses never set it
                if (e.W != null || e.Host != 0) HashWarden(ref h, e);   // GDD-D133: switch-off raids never set it
                if (e.Deck3) { h.U(0xDEC3); h.U((ulong)(e.Span + 1)); h.U(e.DeckStep); h.F(e.DeckT); }   // GDD-D134: switch-off raids never set it
                if (e.Site >= 0 || e.RespOf >= 0) { h.U(0x6A23); h.U((ulong)(e.Site + 1)); h.U((ulong)e.Post); h.B(e.Alerted); h.F(e.GuardHp); h.U((ulong)(e.RespOf + 1)); }   // RaidGarrison: guards and response drones only
                if (e.K != null) HashEliteKit(ref h, e);   // GDD-D142: switch-off raids never set it
                HashSquad(ref h, e);   // GDD-D145..D147: the drone squad brain, the walker's sprint and stomp, a called unit
                HashShoulder(ref h, e); HashPack(ref h, e);   // GDD-D147 (7) the shoulder bash; GDD-D149 the walker pack
                if (e.Grip != 0 || e.HeldBy != 0 || e.ThrowCd > 0 || e.Thrown) { h.U(0x6819); h.U((ulong)e.Grip); h.U((ulong)e.HeldBy); h.F(e.ThrowCd); h.B(e.Thrown); }
            }
            if (packLeft > 0) { h.U(0x7AC); h.U((ulong)packLeft); h.F(packX); h.F(packZ); }
            foreach (var o in Orbs) { h.F(o.X); h.F(o.Y); h.F(o.Z); h.F(o.Vx); h.F(o.Vy); h.F(o.Vz); h.F(o.Life); h.F(o.Dmg); h.F(o.Flown); if (o.Red) h.U(0x8ED); if (o.Shooter != 0) h.U((ulong)(uint)o.Shooter); }
            if (Quakes.Count > 0) { h.U(0x9AE); h.U((ulong)Quakes.Count); foreach (var q in Quakes) { h.F(q.X); h.F(q.Y); h.F(q.Z); h.F(q.R); h.F(q.Dmg); h.U((ulong)q.Hit); h.F(q.Max); h.F(q.Speed); h.B(q.Dash); } }
            HashSpears(ref h);   // GDD-D142: nothing unless a spear flies
            if (Wrecks.Count > 0) { h.U(0x3EC); h.U((ulong)Wrecks.Count); foreach (var w in Wrecks) { h.F(w.X); h.F(w.Y); h.F(w.Z); h.F(w.R); h.F(w.T); h.F(w.Arm); h.F(w.Pulse); h.F(w.Dmg); } }
            if (Lobs.Count > 0) { h.U(0x10B5); h.U((ulong)Lobs.Count); foreach (var l in Lobs) { h.F(l.X); h.F(l.Y); h.F(l.Z); h.F(l.Vx); h.F(l.Vy); h.F(l.Vz); h.F(l.T); h.F(l.Dmg); h.F(l.Ax); h.F(l.Az); if (l.Slab) h.U(0x51AB); } }
            foreach (var s in Scraps) { h.F(s.X); h.F(s.Y); h.F(s.Z); h.F(s.Vx); h.F(s.Vy); h.F(s.Vz); h.B(s.Settled); h.U((ulong)s.Worth); h.U((ulong)s.Source); }
            HashWardenShells(ref h);
            if (Shells.Count > 0) { h.U((ulong)Shells.Count); foreach (var sh in Shells) { h.F(sh.X); h.F(sh.Y); h.F(sh.Z); h.F(sh.T); h.U((ulong)sh.By); h.U((ulong)sh.Idx); } }
            if (Crates.Count > 0) { h.U((ulong)Crates.Count); foreach (var cr in Crates) { h.U((ulong)cr.Id); h.F(cr.X); h.F(cr.Y); h.F(cr.Z); } }
            if (!Move.IsDefault) Move.Hash(ref h);
            Spec.Hash(ref h);   // the spec and a changed MissionTune; nothing for the Uplink / Undercity spec with the default tune
            if (Dev.Any || Dev.Used) Dev.Hash(ref h);   // dev switches or a co-op dev input only: a normal raid hashes as it always did
            HashPropaganda(ref h);   // GDD-D135: nothing unless the raid has a target list
            HashVaults(ref h);       // GDD-D166: nothing until a hold begins, a vault opens or a camera falls
            HashRelays(ref h);       // GDD-D167: nothing until a relay is posted, held, moved or found unreachable
            HashDroids(ref h);       // GDD-D278: nothing until a droid is held, fixed, used, sought or stolen
            HashHunters(ref h);      // GDD-D167 (relays build audit EX-2): nothing until a downed pilot's hunters lift off
            HashDirector(ref h);     // GDD-D229: nothing outside an Uplink raid's stream
            h.U(District.Hash());
            return h.Value;
        }
    }
}
