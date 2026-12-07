using System;
using System.Linq;
using System.Reflection;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    // Every number a Strike, Convoy, garrison, sniper team or hazard steps (build plan section 13, TDD-D41), as one instance passed in
    // through the RaidSpec, the way HlMoveTune is. Defaults are the plan's placeholders, in the field initialisers: a change is one
    // line here plus one line in MissionTuneTests.Defaults_MatchThePlan. A raid with a changed tune hashes differently (Raid.StateHash
    // hashes it only when it is not the default), and RaidSetup carries a changed one on the wire (Setup flag bit 1) so co-op machines agree.
    // Every field is a float or an int; the wire sends both as floats, by name order.
    public sealed class MissionTune
    {
        // ---- the Convoy (slice 4)
        public float ConvoyNearR = 12f;                  // the stay-near radius (kr0, 2026-11-18: "closer like in overwatch escort"; the brief said 15, GDD-D129 20)
        public float TruckSpeed = 3f, TruckArmor = 800f; // m/s; armour x the alert scale (800: round 1 of the fixes, was 600)
        public float GateHold = 3f;                      // hold E at a gate
        public int AmbushesPerLeg = 2, AmbushRecipes = 6;   // six named recipes, none repeated in a leg
        public int ActStart0 = 0, ActStart1 = 3, ActStart2 = 7;   // the stop each act starts at (0 = the depot, 3 = leaving the rail crossing, 7 = the slag spill)
        public float SegmentDrop0 = 40f, SegmentDrop1 = 35f, SegmentDrop2 = 30f;   // seconds between segment drops, per act
        public float StopLull = 20f;                     // the rest after a cleared stop
        public float Stop1GarrisonShare = 0.7f;          // of wave 1
        public float BarricadeAt = 211f, BarricadeHp = 700f;   // metres into the stop 3 to 4 leg (M4b: 211, the 10 m pinch at x 320; unread: the map places it, DistrictProfile.BarricadeAt and ext convoy barricadeArc); BarricadeHp is about 8 s of two mechs' minigun fire (2 x GunDmg x GunRate = 88 a second; measured in slice 4: the first draft's 1600 took 18 s)
        public float LoadOutWait = 30f;                  // the truck starts on E held 2 s, or after this
        public float CaptureR = 12f, CaptureTime = 15f;
        public float ControlR = 8f, ControlHold = 30f, ShuntCalm = 25f;
        public float RingHeightCap = 6f, RingTraceAt = 45f, RingCreditAt = 90f, RingCredit = 5f;
        public float SoloHoldScale = 0.67f, StopWaveStagger = 8f, TruckShield = 20f;   // TruckShield: solo only, seconds of no damage when a stop's timer starts
        public float BranchHold = 2f, ForkCalm = 20f;   // BranchHold retired 1b (no fork; unread); ForkCalm is checkpoint 2's calm
        public float BranchAPay = 30f, BranchALull = 25f, BranchBDropEvery = 40f, BranchBPodRepair = 0.25f;
        public int BranchBSniperPings = 2;
        public int LoadLifts = 3; public float LoadLiftTime = 25f;
        public float RefuelTime = 40f, RefuelRepair = 0.30f, StopRepair = 0.15f;
        public int SpillValves = 3; public float ValveHp = 120f, CrustSpeed = 1f, SpillLen = 24f;
        public float DockUnload = 80f, DockContestR = 10f, DockContestFill = 0.5f, DockCheckpointAt = 0.5f;
        public float LastLoadAt = 0.6f, LastLoadDropEvery = 20f, DockLockAt = 0.95f;
        public int TruckResumes = 0; public float ResumeArmorFloor = 0f;   // kr0 2026-11-16: a destroyed truck loses at once; the floor is unused
        public float StopPay = 10f;                       // scrap a cleared stop, x the alert scale
        // ---- the shared garrison AI (this slice)
        public float GuardSight = 25f, GuardHear = 40f;  // a guard sees a mech within GuardSight; gunfire within GuardHear alerts the site
        public float ResponseEvery = 15f; public int ResponseCap = 4;   // one response drone every 15 s, at most 4 alive per site
        public float ResponseLo = 40f, ResponseHi = 70f; // the drone lands this far from the site's centre
        public float QuietAfter = 20f;                   // seconds with no sight and no gunfire: the site is quiet again
        // ---- the Strike (slice 5)
        public float PlantHold = 4f, PlantR = 4f, FuseTime = 25f, DisarmHold = 3f, ChargeMechDmg = 40f, PickupHold = 2f;
        public float GarrisonShare = 0.5f; public int Site3Bulwarks = 2;
        // ---- the sniper team (slice 7)
        public int TeamSize = 3, TeamCubes = 9;
        public float TeamHpShare = 2f / 3f, TeamMinGap = 8f, TeamHopLo = 6f, TeamHopHi = 9f;
        // ---- hazards (slice 8)
        public float PoolSize = 6f, PoolTime = 8f, PoolEnemyDps = 25f, PoolMechDps = 10f, PoolHeat = 8f;
        public float VentCue = 1f, VentJet = 4f, VentCalm = 6f, VentCool = 10f;   // unused, GDD-D163 (steam dropped)
        // ---- the Strike's later additions (slice 5; new numbers go here, at the end)
        public float CollapseR = 2f;                     // base chunks within this of a support's footprint go with it (a chimney stands on two street blocks), and so does every chunk stacked over them
        public float PickupR = 4f;                       // a mech within this of the lit pickup can hold E to extract

        // ---- slice 4 build additions (fields added in the slice; the wire and the hash read every numeric field in name order, so a new field is not special: it just differs from the default once changed)
        public float TruckAggro = 1.25f;                    // an enemy hunts the truck while it is no more than this many times farther than the nearest living mech
        public float TruckR = 4f, TruckH = 6f;           // the truck's hit cylinder (orbs and bashes), and the standoff the barricade and the crust keep from its centre
        public float DepotHold = 2f;                     // E held this long at the cab starts the truck (or LoadOutWait runs out)
        public float ConsoleR = 6f;                      // a gate console's, a crane console's and the cab's use radius (a control spot with ring radius 0)
        public float SegDropLo = 55f, SegDropHi = 85f;   // a segment drop lands this far from the truck
        public int SegDropSize = 3, ActBulwarkEvery = 2; // enemies in a segment drop (one more a pilot beyond the first); in act 3 every Nth drop holds a Bulwark
        public float AmbushAt1 = 0.45f, AmbushAt2 = 0.85f;   // the set ambushes fire this far into a leg
        public float HalfWaveShare = 0.5f;               // a half-wave of the rail crossing: this share of the act's wave
        public float ExitR = 6f, ExitHold = 2f, ExitDx = -30f, ExitDz = 0f;   // 1b: outside the walled dock's west gate (was -22, 16)   // the extraction ring that lights beside the dock (offset from it); E held ExitHold s inside it
        public float HookTime = 1f, CraneDropDmg = 200f; // seconds of fire on the ladle crane's hook, and what its container does to enemies under it
        public float AimHitR = 2.5f;                     // how near a firing mech's aim line must pass a hook, valve or barricade to hit it
        public float BarricadeHitR = 6f, ValveHitR = 2f, HookHitR = 3f;
        public float LastLoadSize = 1f;                  // the final surge: this share of a wave-3 group (plus its Elite)
        // ---- slice 4 fixes round 1 (game-feel and exploit-hunter, 2026-11-18)
        public float SoloTruckArmor = 1.5f, SoloGarrisonScale = 0.7f;   // a solo pilot's truck has this much more armour; a solo pilot's garrisons are this share of the size
        public float NearGrace = 0.3f;                   // the stay-near leash: a rolling truck keeps rolling this long after the last mech leaves the radius (no flicker at the edge)
        public float RestClearAfter = 15f, RestClearR = 90f;   // the refuel and the shunt calm start when no enemy is within RestClearR of the truck, or after this many seconds
        public float PayR = 50f, PayDy = 12f;            // a pilot is paid a stop, the branch or the delivery only within this of the truck (and this far up or down)
        public int ResponseMax = 8;                      // response drones one alert of one site may call in all (a garrison is not a farm)
        public int SpillDropsCap = 3, LastLoadDropsCap = 4, MaxResumes = 3;   // spill drops before a valve breaks; last-load drops; crew-wipe resumes a Convoy allows
        public float LockBreak = 60f;                    // the dock's 95% lock lets go after this long with no damage to the Elite
        public float PodLandAfter = 3f;                  // a repair pod laid for the truck lands this many seconds after its marker

        public int UplinkSnipers = 0;                    // GDD-D143: extra rooftop snipers in an Uplink raid's boss wave
        public float UplinkSniperRefill = 0f;            // GDD-D143 (kr0, 2026-11-20): while the boss lives, a sniper below the cap is replaced this many seconds after the count dropped; 0 = off
        public int UplinkSniperCap = 4;                  // the most snipers alive at once that the refill keeps up
        // ---- the furnace gate, solo (GDD-D169 Proposed, BOARD plan 2026-11-21): solo-only levers, Mechs.Count == 1 at the raid start; co-op never reads them
        public float SoloStopRespMul = 0.5f;             // R1 (shipped 2026-11-21, sweep tuning-runs/2026-11-21-convoy-gate-solo.md): a solo Convoy stop garrison's response scale (Garrison.Mul: 0.5 = one drone every 30 s, at most 2 alive)
        public float SoloGateRespEnd = 1f;               // R3 (built, off: R1 met the target): 1 = solo, once a crane gate's guards are all dead, that site calls no more response drones (RespCount pinned at ResponseMax)
        // ---- the hazards' build additions (slice 8, 2026-11-21; placeholders, pinned in MissionTuneTests)
        public float PoolPulse = 0.2f;                   // a pool burns in pulses this far apart: 5 to an enemy, 2 and 1.6 heat to a mech a pulse (exact, no rounding)
        public float PoolReachY = 2f;                    // a body burns while its feet are within this of the pool's floor (a drone at 8 m is clear)
        public float PoolPourR = 8f;                     // the slag pours off the rubble onto street floor at most this far from the vat; none in reach: it pools on the rubble top
        public float ChimneyCreak = 1.5f, ChimneySwing = 0.8f;   // the stack creaks, then swings, then lays down along its fall rect (the crush lands on the swing's last tick)

        public static readonly MissionTune Default = new MissionTune();   // never edit; use With

        public MissionTune With(Action<MissionTune> edit) { var c = (MissionTune)MemberwiseClone(); edit(c); return c; }

        // The wire form (RaidSetup flag bit 1, InputLog): every public numeric field, by name order, ints as floats. FromArray refuses
        // another build's field count, and WireHash covers the names.
        static readonly FieldInfo[] WireFields = typeof(MissionTune).GetFields(BindingFlags.Public | BindingFlags.Instance)
            .Where(f => f.FieldType == typeof(float) || f.FieldType == typeof(int)).OrderBy(f => f.Name, StringComparer.Ordinal).ToArray();
        public static int WireCount => WireFields.Length;
        public float[] ToArray()
        {
            var v = new float[WireFields.Length];
            for (int i = 0; i < v.Length; i++) { var o = WireFields[i].GetValue(this); v[i] = o is int n ? n : (float)o; }
            return v;
        }
        /// <summary>True when every value is finite and not negative, bar the Dx/Dz offsets (every other tunable is a time, a length, a count or a share): the check a tune off the wire passes.</summary>
        public static bool Valid(float[] v)
        {
            for (int i = 0; i < v.Length; i++)
            {
                float f = v[i];
                bool offset = i < WireFields.Length && (WireFields[i].Name.EndsWith("Dx") || WireFields[i].Name.EndsWith("Dz"));   // an offset may be negative
                if (float.IsNaN(f) || float.IsInfinity(f) || (f < 0f && !offset) || Math.Abs(f) > 16777216f) return false;
            }   // 2^24: the ints travel as floats
            return true;
        }
        public static MissionTune FromArray(float[] v)
        {
            if (v == null || v.Length != WireFields.Length || !Valid(v)) return null;
            var t = new MissionTune();
            for (int i = 0; i < v.Length; i++) Set(WireFields[i], t, v[i]);
            return t;
        }
        static void Set(FieldInfo f, MissionTune t, float v) { if (f.FieldType == typeof(int)) f.SetValue(t, (int)Math.Round(v)); else f.SetValue(t, v); }
        // Set one field by name (a dev `tune`-style command); false if there is no such numeric field.
        public bool TrySet(string name, float value)
        {
            foreach (var f in WireFields) if (string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase)) { Set(f, this, value); return true; }
            return false;
        }

        // Hashed by Raid.StateHash only when the tune is not the default, so a default raid keeps its old hash.
        public void Hash(ref StateHasher h) { foreach (float f in ToArray()) h.F(f); }

        static float[] defaultWire;
        public bool IsDefault
        {
            get
            {
                var a = ToArray(); var b = defaultWire ?? (defaultWire = Default.ToArray());
                for (int i = 0; i < a.Length; i++) if (BitConverter.SingleToInt32Bits(a[i]) != BitConverter.SingleToInt32Bits(b[i])) return false;
                return true;
            }
        }

        // FNV-1a over the sorted field names: both ends of a Setup message must agree on the field set, not just its size.
        public static uint WireHash
        {
            get { uint h = 2166136261; foreach (var f in WireFields) { foreach (char c in f.Name) { h ^= c; h *= 16777619; } h ^= 0xFF; h *= 16777619; } return h; }
        }

        // ==== The Convoy race (GDD-D161, plan 2026-11-21-convoy-race.md section 3; Slice A). This thread's block: the hazards thread owns the rest of the file. ====
        // The wire and the hash read these like every other field (by name order), so the block's place in the file does not matter.
        public float RaceStart = 180f;                   // seconds on the IMPOUND clock when the truck first leaves the depot
        public float RaceCap = 300f;                     // the most the clock holds (GF-5, EX-9): an add past it is lost (fun round 1: 240 to 300, bank acts 1 and 2 for act 3)
        public float RaceStopAdd = 90f, RaceStopAddSolo = 90f;   // a cleared stop adds RaceStopAdd for any team (fun round 1, EX-2: one value; RaceStopAddSolo is unread, kept so kr0 can split them again)
        public float RaceMarkAdd = 50f, RaceMarkAddSolo = 60f;     // a route marker adds this, two pilots alive / one alive (GF-6: read at the moment; GDD-D161 keeps the living count)
        public int RaceMarkStops = (1 << 5) | (1 << 7);  // the old stop spots used as route markers on the fork-to-dock leg (the plate store and the slag spill)
        public float RaceTimePay = 1f;                   // scrap per 10 s left at the delivery, x the alert scrap scale (GF-1)
        public int ConvoySkip = (1 << 5) | (1 << 6) | (1 << 7) | (1 << 8);   // stops the truck rolls past with no work (plate store, refuel, slag spill, quay gate); a dev jump still begins one
        public float OvertimeFuse = 3f, OvertimeFuseSolo = 5f;     // seconds with nobody holding before the impound, by pilots in the mission (GF-3)
        public float OvertimeBudget = 60f;               // the longest one overtime lasts, held or not (EX-2)
        public int ClampEvery = 3;                       // from act 2 on, every Nth segment drop leads with a clamper
        public float ClampBolt = 2f, ClampReach = 5f;    // a clamper this long within this many metres of the truck's box bolts its clamp on
        public float ClampHp = 150f, ClampSoloScale = 0.7f, ClampHitR = 2f;   // the clamp's armour (x the alert's walker health scale; x the solo share), and how near an aim line must pass it
        // the bail-out's fields (BailAfterStop, BailWindow, BailPayShare, BailR, BailHold, BailOff) are gone with the bail (GDD-D182)
        public int Act3After = 4;                        // act 3 starts when this stop is cleared (the fork; ActStart2 still starts it at the slag spill if that stop runs)
        public int SoloLeg3Bulwark = 0;                  // 1: the first Bulwark stands on the stop 3 to 4 leg solo too (GF-2: off)
        public float SoloBarricadeScale = 0.5f;          // the barricade's armour x this for a solo pilot (700 to 350; was a Raid static at 0.6)
        public float ClampAhead = 40f;                   // a segment drop's clamper lands this far ahead of the truck on the route, in the lane (the truck drives into it)
        public float RaceForkPod = 0.3f;                 // R3: the fork's clear lays a repair pod on its plaza that mends this share of the truck's armour when a pilot takes it (0: none)
        public float RaceStopRepair = 0.25f / 3f;        // the truck's armour share a cleared stop mends in the race (GDD-D195 (8): a third of R3's 0.25, the deep playtest's truck never fell under 987/1200; replaces StopRepair 0.15 for the Convoy)
        public float ClampLeash = 45f, ClampLeashT = 4f; // a carrying clamper farther than this from the truck for this long is recalled and lands ahead again
        // ---- Convoy fun round 1 (design/plans/2026-11-23-convoy-fun-rounds.md, GDD-D176 Proposed): every size key reads Mechs.Count (pilots in the mission, EX-2)
        public float DuoTruckArmor = 1.15f;              // a two-pilot truck has this much more armour (SoloTruckArmor for one; D169's shield replaces it later)
        public float SoloTruckAggro = 1f;                // TruckAggro for a solo pilot: an enemy hunts the truck only when it is no farther than the mech (GF-4)
        public float ClampAheadSolo = 60f, ClampBoltSolo = 3f, ClampLeashSolo = 70f;   // ClampAhead, ClampBolt and ClampLeash for a solo pilot
        public float ClampCarryMax = 40f;                // a carrying clamper alive this long without bolting is recalled and lands ahead again (EX-8: no stagger lock)
        public float RaceDockAdd = 150f;                 // reaching the dock adds this, any team (it used the stop add)
        public float DockUnloadSolo = 70f;               // DockUnload for a solo pilot
        public int LastLoadDropsCapSolo = 2;             // LastLoadDropsCap for a solo pilot
        public float ForkSplitMax = 10f;                 // retired 1b (GDD-D183: no fork); unread, kept in place for the wire's field set
        // ---- Convoy fun round 2 (GDD-D195 Proposed): spawn doors and the one-shot hazards (RaidConvoyDoors, RaidConvoyHazards)
        public float DoorAheadLo = 30f, DoorAheadHi = 120f;   // a leg's spawns come out of the doors this many route metres ahead of the truck
        public float HazTripHits = 3f;                   // kr0 2026-12-07 (09508d2a, "easier to blow up"): 3 (was 4); kr0 2026-12-01 (09508d2a, "a few hits, easy but require intent"): weighted pilot hits on a trigger that trip it (HazHitWeight: a minigun round 1, a shotgun or rail shot, a heavy or a mortar 2, a bunker-buster 4); was 40 damage
        public float HazTell = 1.2f;                     // seconds from the trip to the first damage
        public float HazPourTime = 8f;                   // a pour's pools burn this long unless the record says (H6: 12 s); damage as a slag pool (PoolEnemyDps, PoolMechDps, PoolHeat)
        public float HazDropEnemy = 600f, HazDropMech = 60f, HazDropShove = 8f;   // a drop: to each ground enemy, to a mech, and the metres a mech is shoved out
        public float HazDropDroneY = 20f;                // a drone flying lower than this over a drop's rect is crushed outright (D194, "hazards crush drones")
        public float HazDropReachY = 6f;                 // a ground body is hit when its feet are within this over the rect's floor (a sniper on a roof over it is not)
        // ---- GDD-D195 (8), the deep playtest round 1 findings
        public int StopPilotPod = 1;                     // 1: a cleared stop also lays one field-repair pod for the pilots beside the truck (mech armour comes back); 0 off
        public float StopPodSide = 7f;                   // metres off the truck's left side, level with its centre, where that pod lands
        public float StopAreaPad = 4f;                   // a gate's console waits while a ground enemy stands within this of the stop's plaza (Captains and strays, not only its garrison)
        public float StopEliteHold = 15f;                // ... and while any living Riot Captain (Elite) is within this many metres of the console (deep playtest: no hold progress near a Captain)
        // ---- GDD-D195 (9), Convoy round 2 step 4: the truck is at risk (deep playtest: the pilot was the weak point, the truck never fell under 987/1200)
        public float TruckRunShare = 0.5f;               // the share of a leg's door walkers that run for the truck (0.5: every other one); they hunt it until a pilot hurts them or comes near
        public float TruckRunPeel = 10f;                 // GDD-D195 (9)/(9b), accepted: a runner also gives up the truck when a pilot on its level comes within this many metres (or has hit it); 0 is (9c), Proposed: only a pilot's hit peels (the round 2 sweep: the 10 m peel left the runners 0% of truck damage)
        // ---- Convoy round 2 sweep (2026-11-23): the solo ace died on the leg fights (rams 24-48 against about 100 armour)
        public float SoloPilotArmor = 1f;                // not chosen (kr0 2026-11-24 picked the marker pods): a solo Convoy pilot's armour x this at the start; stays 1 (off)
        public int MarkerPilotPod = 1;                   // GDD-D195 (10), accepted (kr0 2026-11-24, "More repair pods"): 1, each route marker the truck passes lays a field-repair pod for a solo pilot (0 off)
        // measurement only (Convoy solo lever sweep, 2026-11-24; kr0 has not chosen one): all off by default
        public float SoloEarlyRamTell = 1f;              // a walker's ram wind-up x this for a solo pilot on legs 1 and 2 (before stop 2 is cleared); 1 off
        public float SoloEarlyLegWalkers = 1f;           // a solo pilot's leg-drop walkers x this on legs 1 and 2; 1 off
        public float SoloEarlyPodArc = 0f;               // a solo pilot gets one field-repair pod when the truck passes this route metre; 0 off
        public float SoloNearR = 0f;
        public float SoloAct3Drops = 1f;                 // act 3 (and later) leg drops for a solo pilot: their walkers x this and their interval / this; 1 off
        public float SoloRamTell = 1f;                   // a walker's ram wind-up x this for a solo pilot, all mission; 1 off
        public int SoloAct3LiveCap = 0;
        public float HazPourEnemyMul = 2f;               // GDD-D195 (12), Accepted (kr0 2026-11-24 13:16Z, "Yes, double it"): a Convoy hazard's pour burns State enemies at PoolEnemyDps x this (Sabotage vats and pilots unchanged); 1 off
        public float SoloAct3Stagger = 30f;              // GDD-D195 (11), Accepted (kr0 2026-11-24, "Yes, spread it for solo"): from checkpoint 2 on, a solo pilot's leg set pieces (set ambushes, branch A's heavy ambush, segment drops with their clamper) land at least this many seconds apart; 0 off; teams are never staggered                  // act 3: a solo pilot's leg drop waits while this many leg walkers (not garrisons) are alive; 0 off                     // the truck's roll ring for a solo pilot (GDD rule: ConvoyNearR 12); 0 off
        public float SoloLegWalkerScale = 1f;            // a solo pilot's leg drops (segment drops, out of a door or round the truck) keep this share of their walkers, rounded, at least one if any; 1 off
        // ---- GDD-D206, Proposed (shootable hazards in every mission, slice A): Burst and Live at GDD-D195 (2)'s numbers, and game-feel's GF-5
        public float HazBurstR = 10f;                    // a burst's radius when its disc gives none (m)
        public float HazBurstCentre = 300f, HazBurstEdge = 150f;   // a burst's blow to an enemy at its centre and at its edge (by squared distance between)
        public float HazBurstMech = 40f;                 // a burst's blow to a mech at its centre (half at the edge); no shove
        public float HazLiveTime = 6f;                   // a live floor's seconds unless the record says
        public float HazLiveEnemyDps = 40f, HazLiveMechDps = 15f, HazLiveHeat = 10f;   // a live floor, every PoolPulse: to a ground enemy, to a grounded mech, and heat to it (per second)
        public float HazLiveReachY = 0.5f;               // a body's feet within this of a live rect's floor are on it
        public float HazBossMul = 0.25f;                 // EX-1: a boss takes this share of any crew-hazard blow or pour (never its weak-point or outside multipliers)
        public float HazTripWindow = 3f;                 // kr0 2026-12-07 (09508d2a): 3 s (was 2); GF-5: HazTripHits must land within this many seconds; older trigger hits fall out (0: no window)
        // ==== end of the Convoy race block ====
    }
}
