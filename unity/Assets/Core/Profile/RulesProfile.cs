using System;

namespace Metr0niks.Core
{
    // Whole-rule switches a prototype can turn on. A flag needs a user and a test on each side; a number comes first.
    [Flags]
    public enum Features : byte
    {
        None = 0,
        AirDash = 1,   // Shift also dashes in the air, once per airtime (Hardlight; kr0 2026-11-02)
    }

    // The numbers and switches of the rules every prototype shares. Hardlight's values are the defaults (kr0, TDD-D26:
    // Hardlight is the reference); a variant starts from Default.With(...) and overrides only what differs. One instance
    // is passed to a sim when it is built and never changes while the sim runs. Lengths are already in the prototype's
    // metres, times in seconds. Prototype geometry (chunks, nav, enemy stats and movement) is not here: it stays with its sim.
    public sealed class RulesProfile
    {
        public static readonly RulesProfile Default = new RulesProfile();

        /// <summary>GDD-D133's switch on (GDD-D134): the Juggernaut on wave 3 at every level (on the overpass deck, in place of the Elite) and the
        /// Warden at the Uplink (wave 5). Default stays switched off until kr0 says the Warden looks good; the dev console's `bosses warden` picks this.</summary>
        public static readonly RulesProfile WardenUplink = Default.With(p => p.Bosses = new[] { new[] { 3, 1, (int)BossKind.Juggernaut }, new[] { 5, 1, (int)BossKind.Warden } });

        public Features Features = Features.AirDash;
        /// <summary>GDD-D142 (Proposed, built behind its defaults): the Riot Captain's kit on every Elite walker (gun, spear, lock, spin, surge).
        /// Off: no kit object, and a raid hashes as it did before the kit.</summary>
        public bool EliteKit = true;

        // ---- timing ring and ATB (GDD T.ring, T.atb)
        public float AtbFill = 6f;
        public float RingTarget = 1.0f;            // the ring meets the crosshair this long after the press
        public float RingPerfect = 0.086f;         // +- s
        public float RingGood = 0.31f;             // +- s
        public float RingAutoMiss => RingTarget + RingGood;   // closed without a release

        // ---- heat and combo
        public float HeatDrain = 20f, HeatLockout = 3f, DashCooldown = 1.3f;
        public int ComboMax = 4;
        public float ComboDecay = 16f, ComboStep = 0.1f, ComboAtbAt4 = 0.25f;

        // ---- scrap (kr0 2026-11-02: a normal kill pays half; a Perfect heavy kill pays what a Perfect kill paid before)
        public float NormalKillScrap = 0.5f, PerfectKillScrap = 2f, CollapseKillBonus = 0.15f;
        public float ScrapMagnet = 18.75f;
        public float ScrapStormMul = 1.3f;   // (OvertimeScrap retired by GDD-D102)

        // ---- waves and levels (GDD T.waves; drones, walkers, elites per wave)
        public int[][] Waves = { new[] { 2, 1, 0 }, new[] { 2, 1, 0 }, new[] { 2, 0, 1 }, new[] { 3, 1, 0 }, new[] { 3, 1, 1 } };   // GDD-D179 (kr0 2026-11-23: "the boss fight ... a lot of mobs"): wave 5 one drone fewer (was {4,1,1}). GDD-D171 (kr0 2026-11-22: "gets hard really fast"): waves 1 to 4 one or two drones fewer (were {3,1,0} {4,1,0} {3,0,1} {4,1,0}). GDD-D71: one drone fewer a wave from 2 on, so the roster below fits level 1; GDD-D138: waves 1 and 2 were {3,0,0} and {3,1,0}
        public float WaveStagger = 1.5f, WaveBreather = 8f,   // GDD-D171: were 0.8 and 3 (a wave landed in a heap and the next came 3 s after the clear)
         ChooseTime = 6f;
        public int DroneCap = 6;
        public int Wave1WalkerMaxLevel = 2;        // GDD-D138: wave 1's walkers (Waves[0][1]) drop in only up to this level; from the next level wave 1 is drones only, as before D138 (game-feel 2026-11-18: level 5 opened too spiky)
        // ---- the roster beyond drones, walkers and Elites (GDD-D66 one roster, GDD-D71 build order). Per wave at level 1:
        // { rooftop snipers, tick drones (one pack), Bulwarks }. Snipers and Bulwarks follow the walker count, ticks the drone
        // count (capped by TickCap). A boss takes an Elite's slot: from a Bosses row's first level on, that wave holds a boss in place
        // of one Elite (lower levels keep the Elite).
        public int[][] Roster = { new[] { 0, 0, 0 }, new[] { 0, 3, 0 }, new[] { 0, 2, 0 }, new[] { 0, 3, 1 }, new[] { 1, 3, 1 } };   // GDD-D179: wave 5 one tick fewer (was {1,4,1}). GDD-D171: wave 2 opens with its tick pack and no sniper (was {1,3,0}), waves 3 and 4 one tick fewer
        // Bosses rows are { wave, first level, kind } (GDD-D133: kind is a BossKind, 0 Juggernaut, 1 Warden; a row without it is a Juggernaut).
        public int[][] Bosses = { new[] { 5, 1, (int)BossKind.Juggernaut } };   // GDD-D108: the Juggernaut is wave 5's boss at every level (the wave-3 slot is an Elite on every level; the sniper bosses and the Warden are unbuilt)
        public int TickCap = 6;
        public int MaxLevel = 5, DeathResetLevel = 1;   // a death returns the climb to DeathResetLevel (NC-4 / GF-7)
        public float LvWalkerCount = 0.35f, LvWalkerHp = 0.2f, LvDroneCount = 0.15f, LvDroneHp = 0.1f, LvDmg = 0.08f;   // per level above 1; LvDmg tuned down from the plan's 0.15 (BOARD.md sweep)
        public float LvScrap = 0.2f;               // EX-2 default (the GDD says +10%)

        // ---- the extraction point (GDD-D101): the approach after wave 4, the activation (E held in the zone), the charge and its trickle
        // GDD-D107: the approach is "Get to Uplink", not a wave: no drop for ApproachGrace after the wave-4 clear, then one drone every
        // ApproachEvery, never more than ApproachCap alive, and no growth however long the team waits (was every 8 s, cap 3, +1 per 30 s)
        public float ApproachGrace = 10f, ApproachEvery = 12f;
        public int ApproachCap = 2;                             // living approach-trickle enemies at most
        public float ActivateHold = 2f;                         // seconds of Use held inside the zone to start wave 5
        public float ChargeTime = 90f;                          // seconds to 100% with every living mech inside (the inside share otherwise); GDD-D112: from the activation, alongside the boss
        public float TrickleEvery = 8f, TrickleStepEvery = 20f, TrickleWalkerAt = 30f;   // charge trickle: a drop every 8 s (6 until GDD-D102), one more a drop every 20 s, a walker joins from 30 s
        public int TrickleCap = 4;                              // living charge-trickle enemies at most (6 until GDD-D102)
        public float TrickleScrap = 0.5f;                       // a trickle kill pays half (a ScrapPayout multiplier, rounded once)
        // ---- standing still drains the combo (GDD-D97 as changed): the combo timer runs x2 while the mech moved under StillDist in StillWindow
        public float StillWindow = 3f, StillDist = 6f, StillComboRate = 2f;

        // ---- co-op revive (GDD Co-op "Partner down and revive", GDD-D24): at a wave's end a down mech comes back beside the living pilot with the
        // most raid scrap, who pays Revive.Price: RevivePrice x (1 + RevivePriceStep x (level - 1)), rounded half up (40, 44, 48, 52, 56).
        // RevivePriceStep is kr0's open question 1 (G plan): 0.10 as the GDD writes it; 0.2 (LvScrap) would follow the scrap drops instead.
        public float RevivePrice = 40f, RevivePriceStep = 0.10f;
        public bool ReviveAtClear = false;                      // GDD-D152: off, a down mech stays down for the mission; a rare item may turn it on later
        public float ReviveArmor = 0.3f;                        // the revived mech's armour share of its max, rounded, at least 1
        // ---- Tandem (GDD-D98): a Perfect heavy on an enemy within TandemWindow of the partner's Perfect on it chains: x TandemDamage after the
        // timing grade, the stagger holds TandemStagger longer, both pilots gain HlTune.BwTandem. Co-op only.
        public float TandemWindow = 1.5f, TandemDamage = 1.5f, TandemStagger = 1f;

        // ---- pods
        public float PodExtra = 0.4f, PodWindowLo = 1.5f, PodWindowHi = 6f, PodRepairOdds = 0.7f, PodHeal = 0.4f;   // Field repair heals 40% of max armour (QA, plan A)
        public int PodTwoFrom = 1;                // plan: 3; tuned to 1 so level 1 is survivable (BOARD.md)
        // Overclock (GDD-D107): for OverclockTime the pilot who takes it attacks OverclockMul faster (light gun fire rate and the heavy's
        // ATB fill), deals OverclockDmg damage and builds no heat, then overheats at the end (heat 100, HeatLockout x OverclockEndLockMul, GDD-D189). A drone that takes one fires EnemyOverclockMul as often.
        public float OverclockMul = 1.5f, OverclockDmg = 1.25f, OverclockEndLockMul = 1f, OverclockTime = 15f;
        public float EnemyOverclockMul = 2f;
        // kr0 2026-12-02: an Overclock also moves the frame OverclockMoveMul faster for its first OverclockMoveFull s, then the bonus fades linearly to x1 across the rest of the buff (a buff under 2 x OverclockMoveFull holds the full bonus for half its length)
        public float OverclockMoveMul = 1.2f, OverclockMoveFull = 2f;
        public float OverclockMove(float left, float total)
        {
            if (left <= 0f || total <= 0f) return 1f;
            float full = Math.Min(OverclockMoveFull, total * 0.5f), rest = total - full;
            if (total - left <= full) return OverclockMoveMul;
            return 1f + (OverclockMoveMul - 1f) * Math.Max(0f, Math.Min(1f, left / rest));
        }

        // ---- conditions
        public float HeatWaveDrain = 0.7f, HeatWaveAtb = 1.15f;

        // ---- garage and economy
        public float PriceScale = 1.75f, UpgradeDmg = 0.1f, WearShare = 0.1f;
        public int MaxBank = 1000000;
        public int NetUpgrade2 = 35, NetUpgrade3 = 70;   // scrap to take a Netsight ability to Mk II and Mk III (GDD-D79)
        public float MechArmor = 100f;

        // ---- campaign: the op economy (TDD-D41 Campaign block; Foundry Belt build plan section 13). All placeholders until kr0 marks
        // them. Read outside a raid only, so not hashed or sent (hardlight-tdd section 12). The op table (alerts, routes) is in Ops.All.
        public int RepairPerScrap = 4;           // Safehouse repair: armour restored per scrap (1 scrap per 4 armour; a part of 4 still costs 1)
        public float SweepPay = 0.60f;           // a Sweep, a step replayed after a resume, or a raid outside the pilot's own op step banks this share of the scrap, rounded half up, with no crate
        public bool CratePerOp = true;           // one salvage crate per op (kept per op in OpProgress.CrateOps); false: op raids carry no crate
        public int MaxAlert = 5;                 // the alert cap (a Salvage yard's next raid runs one higher, never above this)
        public float MinStartArmorFrac = 0f;  // a tunable floor: an op raid never starts below this share of max armour, rounded up. kr0 2026-11-18: no floor (0)
        public int SalvageAlertUp = 1;           // how much higher the raid after a Salvage yard runs
        public int ConvoyDelivery = 80;          // Convoy: scrap on delivery, x the alert's scrap scale (GDD-D132, was 40; the Convoy reads it in a raid)
        public int ChargePay = 25;               // Strike: scrap per charge planted (slice 5 reads it)
        public int QuietPay = 15;                // Strike: quiet bonus for a charge planted with no alert at its site (slice 5 reads it)

        // ---- the solo raid's campaign inputs, built by Campaign.StopRules (a co-op raid takes CrackStart from RaidSetup instead).
        // The defaults change nothing and hash nothing (Raid.HashCrackdown hashes them only when set), so every golden and replay stays as it was.
        public int WeakPoints;                   // GDD-D153 (8): State unit types the Stolen plans exposed (Stops.Unit bits): about 1 in Stops.PlansOneIn mobs of one carry a marker (Enemy.Exposed) and take x Stops.PlansDamage, after Trace
        /// <summary>GDD-D162, GDD-D240 (kr0 2026-12-01): the Relink spike's charges for a solo raid (Campaign.StopRules sets 1 while the pilot carries one):
        /// when the mech would go down it reboots for RelinkReboot s instead, then stands up where it fell with RelinkArmorFrac of max armour and
        /// RelinkGuard s of no damage (GDD-D162's solo numbers). 0 (the default) changes nothing and hashes nothing. A co-op raid never reads it
        /// (Raid gives charges to a lone mech only; the partner jack is backlog).</summary>
        public int Relinks;
        public float RelinkReboot = 1.5f, RelinkArmorFrac = 0.5f, RelinkGuard = 3f;
        /// <summary>GDD-D233 (3), GDD-D240: the Night Bazaar's flat price for a Relink spike, every alert ("keep it cheap"; was 200 in GDD-D162).</summary>
        public int RelinkPrice = 50;
        public int CrackStart;                   // GDD-D158: the op's (or the climb's) Crackdown meter at the start of the raid (Campaign.CrackNow); its tier is set silently on the first tick
        // GDD-D244 (Accepted kr0 2026-12-01; numbers architect defaults, the pay and Bandwidth halves are build defaults kr0 settles in play): the Swarm
        // vow, Risk of Rain 2's Artifact of Swarms. SwarmMul 1 is off; the vow sets 2: every drone and tick count of a Liberation wave, a splice
        // response and the Uplink director's stream is multiplied by it (the riot-drone card lands SwarmMul drones for its one cost, the opener
        // SwarmMul x its two), and each such unit (Enemy.SwarmUnit) lands at SwarmHp of its max health and counts 1 / SwarmMul toward every alive and
        // roster cap on drones and ticks (the wave caps, the director's alive cap, the Stolen plans small cap); the hunter cap counts bodies. A swarm
        // unit pays SwarmBandwidth of its kill Bandwidth, and one from the Uplink stream SwarmStreamScrap of its cubes, rounded up; wave and response units pay
        // full scrap. Not doubled: the boss stage's adds, the enraged tick call, Alert Level patrols, vault squads, relay guards and the tier-6 extras.
        // Default 1 changes nothing and hashes nothing.
        public int SwarmMul = 1;
        public float SwarmHp = 0.5f, SwarmStreamScrap = 0.5f, SwarmBandwidth = 0.5f;
        public bool Swarming => SwarmMul > 1;
        public int OpTicksStart;                 // GDD-D234 (kr0 2026-12-01): the op time banked before this mission (OpProgress.OpTicks, sim ticks): a view input only, so the
                                                 // Alert Level panel's timer runs across the whole op (AlertWords.OpClock). Never read by a rule, never hashed; a co-op raid takes it from RaidSetup.OpTicks

        public bool Has(Features f) => (Features & f) == f;

        /// <summary>GDD-D208: Liberation's five waves from these rules. Rows 1 to 4 as these rules' own; row 5 is row 4 plus LibWave5Elites Elite and
        /// LibWave5Snipers sniper, and no wave holds a boss, so an Elite comes on waves 3 and 5. Counts still grow with the alert (WaveTable).
        /// Apply it once to a raid's rules (Raid does, for a Liberation spec); a profile with fewer than four rows repeats its last row.</summary>
        public RulesProfile ForLiberation() => With(p =>
        {
            var w = new int[LibWaves][]; var r = new int[LibWaves][];
            for (int i = 0; i < LibWaves - 1; i++)
            {
                w[i] = (int[])Waves[Math.Min(i, Waves.Length - 1)].Clone();
                r[i] = Roster.Length > 0 ? (int[])Roster[Math.Min(i, Roster.Length - 1)].Clone() : new[] { 0, 0, 0 };
            }
            w[LibWaves - 1] = new[] { w[3][0], w[3][1], w[3][2] + LibWave5Elites };
            r[LibWaves - 1] = new[] { r[3][0] + LibWave5Snipers, r[3][1], r[3][2] };
            // GDD-D242: waves 1 and 2 are a Liberation's own, one lesson each (the shared table stays the Uplink's responses)
            w[0] = (int[])LibWave1.Clone(); r[0] = (int[])LibRoster1.Clone();
            w[1] = (int[])LibWave2.Clone(); r[1] = (int[])LibRoster2.Clone();
            p.Waves = w; p.Roster = r; p.Bosses = new int[0][];
        });
        /// <summary>GDD-D251 (kr0 2026-12-01, only the First Light mission): the first FirstLightWaves rows of a Liberation's rules (apply after ForLiberation): rows 1 and 2 its own, row 3 the table's row 3 with its Elite; no wave 4 or 5.</summary>
        public RulesProfile ForFirstLight() => With(p =>
        {
            var w = new int[FirstLightWaves][]; var r = new int[FirstLightWaves][];
            for (int i = 0; i < FirstLightWaves; i++) { w[i] = (int[])Waves[i].Clone(); r[i] = (int[])Roster[i].Clone(); }
            p.Waves = w; p.Roster = r;
        });
        public const int FirstLightWaves = 3;
        public const int LibWaves = 5, LibWave5Elites = 1, LibWave5Snipers = 1;   // GDD-D208: five waves; wave 5 = wave 4 + 1 Elite + 1 sniper
        /// <summary>GDD-D242 (architect defaults, kr0 settles in play): Liberation wave 1, dash and shoot: 4 riot drones (holding fire HlTune.OpeningGrace
        /// after landing), no walker; wave 2, the heavy: 4 drones and 2 Police walkers, no tick pack (the ticks first come on wave 3). { drones,
        /// walkers, Elites } and { snipers, ticks, Bulwarks }, as Waves and Roster. Read only by ForLiberation.</summary>
        public static readonly int[] LibWave1 = { 4, 0, 0 }, LibRoster1 = { 0, 0, 0 }, LibWave2 = { 4, 2, 0 }, LibRoster2 = { 0, 0, 0 };

        // A copy with edits: RulesProfile.Default.With(p => p.RingGood = 0.4f). Default itself is never edited.
        public RulesProfile With(Action<RulesProfile> edit)
        {
            var copy = (RulesProfile)MemberwiseClone();
            copy.Waves = new int[Waves.Length][];
            for (int i = 0; i < Waves.Length; i++) copy.Waves[i] = (int[])Waves[i].Clone();
            copy.Roster = new int[Roster.Length][];
            for (int i = 0; i < Roster.Length; i++) copy.Roster[i] = (int[])Roster[i].Clone();
            copy.Bosses = new int[Bosses.Length][];
            for (int i = 0; i < Bosses.Length; i++) copy.Bosses[i] = (int[])Bosses[i].Clone();
            edit(copy);
            return copy;
        }
    }
}
