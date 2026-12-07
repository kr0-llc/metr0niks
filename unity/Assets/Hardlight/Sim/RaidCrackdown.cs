using System;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    public sealed partial class Enemy
    {
        /// <summary>GDD-D137: a Crackdown patrol unit. It is also Trickle (not the wave, never marked, half scrap), but the activation's
        /// recallTrickle leaves it be, and the approach trickle's cap does not count it. Hashed only when set.</summary>
        public bool Crack;
        /// <summary>GDD-D153 (8): this mob carries the Stolen plans' weak-point marker: every hit does x Stops.PlansDamage (a boss only while its
        /// weak point is open). Rolled at its drop-in; hashed only when set.</summary>
        public bool Exposed;
    }

    // GDD-D137 Crackdown (kr0 2026-11-18: "always just in the background, regardless of wave or event"). The State's pressure on the raid: an
    // integer meter that climbs with raid time (x CrackLateMul once wave 4 is clear, so there is pressure to leave) and with noise (kills, broken
    // chunks, dropped spans, alerted sites; boards via CrackdownNoise). It never falls inside a raid. GDD-D158 (kr0 2026-11-21, "like risk of rain
    // 2"): the meter is the op's; a raid starts at RulesProfile.CrackStart (its tier set silently on the first tick, the first patrol no sooner
    // than HlTune.CrackFirstMin), and the game keeps the end meter for the op's next mission (HlGame.BankCrackdown). Tiers have no top
    // (HlTune.CrackTierOf). Each tier sends patrols near the mechs, more often and stronger: a budget (HlTune.CrackGroupPlan) buys at most 3
    // units, strongest first, and from tier 5 upgrades them instead of adding any. From tier 5 every enemy but the boss lands with more health and
    // damage (dropIn, HlTune.CrackHpMul) and waves field a few extra mobs (beginWave, HlTune.CrackWaveExtra).
    // Patrols land out of the mechs' sight, are not part of any wave (a wave clears without them) and pay half scrap like the trickle, so the
    // meter is a clock and never a farm. During wave 5 they only fill wave 5's room under its cap (GDD-D120), so wave 5 never piles up.
    // Integer points and whole ticks; every draw from the raid Rng in tick order, so co-op machines and replays agree. Hashed from tier 1 on
    // (a raid below tier 1 hashes as before Crackdown).
    public sealed partial class Raid
    {
        /// <summary>The meter, in points (0 to HlTune.CrackMax).</summary>
        public int CrackdownPts { get; private set; }
        /// <summary>The tier now (HlTune.CrackTierOf the meter), 0 and up: no top.</summary>
        public int CrackdownTier { get; private set; }
        int crackNext = -1;   // the tick of the next patrol drop (-1 none planned: tier 0)
        bool crackPrimed;     // GDD-D158: the start tier has been set (silently, on the first tick)

        /// <summary>GDD-D158: the meter this raid started at (the op's, RulesProfile.CrackStart, clamped; 0 with Crackdown off).</summary>
        public int CrackdownStart => HlTune.CrackdownOn && Rules.CrackStart > 0 ? Math.Min(HlTune.CrackMax, Rules.CrackStart) : 0;
        /// <summary>What this raid has added to the meter so far (the meter now less the start, never below 0): the report's +N.</summary>
        public int CrackdownGained => Math.Max(0, CrackdownPts - CrackdownStart);
        /// <summary>The meter's share of the way from its tier's threshold to the next, 0..1 (the HUD bar to the next tier).</summary>
        public float CrackdownTierShare => HlTune.CrackTierShare(CrackdownPts);
        /// <summary>GDD-D158 (3): the tier enemies land at (the stat scale and the extra wave mobs): the tier now, or the start's before the first
        /// tick has set it, so a guard site placed with the raid lands at the op's tier.</summary>
        public int CrackdownScaleTier => bossOpening ? 0 : Math.Max(CrackdownTier, HlTune.CrackTierOf(CrackdownStart));

        /// <summary>kr0 2026-12-02: an Uplink raid's boss fight (the hack is done, the boss is not down: ExtractPhase.Boss) holds only the boss and the mobs it
        /// summons. The Crackdown adds nothing to it: no patrol lands (crackPatrol) and the boss stage's roster carries no extra wave mobs (bossOpening
        /// reads the scale tier as 0 while RaidExtract.activate builds it). The meter keeps counting and the Alert Level still pays out.</summary>
        public bool BossFightUp => Responses && (Phase == ExtractPhase.Boss || Phase == ExtractPhase.Secure);   // GDD-D265: and after the boss falls, nothing lands
        bool bossOpening;   // set only inside RaidExtract.activate's beginWave: the boss stage's roster is built without the tier's extra mobs

        /// <summary>Seconds to the next patrol drop (0 when none is planned).</summary>
        public float CrackdownNextT => crackNext < 0 ? 0f : Math.Max(0, crackNext - Tick) * FixedClock.Dt;

        /// <summary>Adds noise to the meter (the rule's other sources call this, as a torn propaganda board will with HlTune.CrackBoard). Never lowers it.</summary>
        public void CrackdownNoise(int pts)
        {
            if (!HlTune.CrackdownOn || pts <= 0) return;
            CrackdownPts = (int)Math.Min(HlTune.CrackMax, (long)CrackdownPts + pts);
        }

        /// <summary>The raid is past wave 4: the Uplink terminal is lit (or the raid has no wave before its last). Time weighs CrackLateMul here.</summary>
        public bool CrackdownLate => Spec.Kind == RaidKind.Liberation ? LibWavesEnded >= (LibFirstLight ? LibTune.FirstLightLateFromWave : LibTune.LateFromWave)
            : Responses ? UplinkLate                              // GDD-D209 (3): an Uplink raid's from its third splice (it was from wave 4's clear)
            : Phase != ExtractPhase.Waves || FinalClear;   // GDD-D208: Liberation's from wave 4's end

        /// <summary>Before the climax: the patrol cap holds at HlTune.CrackWaveCap. GDD-D208, Liberation: until wave 5 lands. GDD-D209 (3, kr0 2026-11-29: "we should
        /// still have the crackdown enemies coming constantly over time"): never in an Uplink raid with splice responses, whose full tier table runs from the drop.
        /// A raid with counted waves (one-wave rules): until its terminal lights.</summary>
        public bool PreClimax => Spec.Kind == RaidKind.Liberation ? Wave < Rules.Waves.Length : !Responses && Phase == ExtractPhase.Waves && !FinalClear;

        // Once a tick, after the enemies and the scrap moved and before the dead are swept (so this tick's kills are still listed).
        void updateCrackdown()
        {
            if (!HlTune.CrackdownOn) return;
            if (!crackPrimed)   // GDD-D158: the op's start tier is where the raid begins, not a climb: no event, no siren, no comms
            {
                crackPrimed = true;
                CrackdownTier = HlTune.CrackTierOf(CrackdownStart);   // noise added before the first tick is a climb, and says so below
                crackNext = -1; planCrack();
            }
            if (Tick % FixedClock.Hz == 0 && !CrackdownHeld) CrackdownNoise(HlTune.CrackPerSecond * (CrackdownLate ? HlTune.CrackLateMul : 1));   // GDD-D213 (EX-3): the clock stands still during First Light's beats; noise still counts
            for (int i = garrEv; i < Events.Count; i++) CrackdownNoise(noiseOf(Events[i]));
            int tier = HlTune.CrackTierOf(CrackdownPts);
            if (tier > CrackdownTier)
            {
                CrackdownTier = tier;
                planCrack();
                Emit(HlEv.CrackdownTier, tier, CrackdownPts);
            }
            if (Tick % FixedClock.Hz == 0) crackLeash();
            if (crackNext >= 0 && Tick >= crackNext)
            {
                int row = HlTune.CrackRow(CrackdownTier);
                crackNext = row == 0 ? -1 : Tick + Ticks(HlTune.CrackEvery[row]);
                crackPatrol();
            }
        }

        // Plans the next patrol for the tier now: never later than one already planned (a higher tier never waits longer than its own gap) and
        // never inside the raid's first CrackFirstMin seconds (GF-5). Tier 0 plans none.
        void planCrack()
        {
            int row = HlTune.CrackRow(CrackdownTier);
            if (row == 0) return;
            int next = Math.Max(Tick + Ticks(HlTune.CrackEvery[row]), Ticks(HlTune.CrackFirstMin));
            if (crackNext < 0 || next < crackNext) crackNext = next;
        }

        internal int noiseOf(in HlEvent e)
        {
            switch (e.Type)
            {
                case HlEv.EnemyKilled:
                    switch ((EnemyKind)e.B)
                    {
                        case EnemyKind.Drone: case EnemyKind.Tick: return HlTune.CrackKillDrone;
                        case EnemyKind.Walker: return isElite(e.A) ? HlTune.CrackKillElite : HlTune.CrackKillWalker;
                        case EnemyKind.Sniper: case EnemyKind.Bulwark: return HlTune.CrackKillHeavy;
                        default: return 0;   // the boss and a Warden's parts: the boss fight is its own pressure
                    }
                case HlEv.ChunkBroken: return HlTune.CrackChunk;
                case HlEv.ChunkFall: return e.B == (int)ChunkKind.Span ? HlTune.CrackSpan : 0;
                case HlEv.SiteAlert: return HlTune.CrackAlert;
                case HlEv.PropagandaDown: return HlTune.CrackBoard;   // GDD-D135: a torn State board
                default: return 0;
            }
        }

        bool isElite(int id) { foreach (var e in Enemies) if (e.Id == id) return e.Elite; return false; }

        // A patrol: HlTune.CrackGroupPlan's units for the tier, never past CrackCap patrol units or CrackElites patrol Elites alive (and inside
        // wave 5's room once it is down). Nothing lands while the Extract prompt is up, or while the dev freeze holds the enemies.
        readonly byte[] crackKinds = new byte[HlTune.CrackMaxGroup];
        void crackPatrol()
        {
            if (BossFightUp) return;   // kr0 2026-12-02: no patrol joins an Uplink boss fight (only the boss and its adds)
            if (Choosing || Phase == ExtractPhase.Choose || Dev.Freeze || Liberated || CrackdownHeld) return;   // GDD-D213: nor while First Light's beats run   // GDD-D208: no patrol lands once the block is LIBERATED
            int tier = CrackdownTier, living = 0, elites = 0;
            if (tier == 0) return;
            foreach (var e in Enemies) if (e.Alive && e.Crack) { living++; if (e.Elite) elites++; }
            int cap = HlTune.CrackCap[HlTune.CrackRow(tier)]; if (PreClimax) cap = Math.Min(cap, HlTune.CrackWaveCap) + VaultCapBonus;   // GDD-D155: before the Uplink lights (GDD-D166: +1 for 60 s after a vault breach, at any tier)
            int room = cap - living;
            if (Phase == ExtractPhase.Boss || Phase == ExtractPhase.Charge) room = Math.Min(room, Wave5Room);
            if (SoloWarden && (Phase == ExtractPhase.Boss || Phase == ExtractPhase.Charge)) return;   // GDD-D200: no patrol joins a solo Warden fight
            int n = HlTune.CrackGroupPlan(tier, Math.Min(room, hunterRoomMax()), elites, crackKinds);   // GDD-D167 (5): never past a pilot's hunter cap
            for (int k = 0; k < n; k++)
            {
                byte code = crackKinds[k];
                bool el = code == 2, walks = code != 0;
                int node = el ? pickEliteNear() : pickNear(walks);
                if (node < 0 || HunterRoomAt(Nav.NX[node], Nav.NZ[node]) <= 0) break;   // GDD-D167 (5): the pilot it would hunt is full: it does not land
                var kind = code == 0 ? EnemyKind.Drone : code == 5 ? EnemyKind.Bulwark : EnemyKind.Walker;
                var e = dropIn(kind, el, Nav.NX[node], Nav.NZ[node], Nav.NY[node]);
                e.Trickle = true; e.Crack = true; chargeHunter(e);   // relays build audit EX-2
                Emit(HlEv.CrackdownDrop, e.Id, tier, e.X, Nav.NY[node], e.Z);
            }
        }

        // A patrol unit left CrackLeash behind every living mech (stuck, or out-run) lifts off, paying nothing, so the cap never fills with strays.
        void crackLeash()
        {
            float l2 = HlTune.CrackLeash * HlTune.CrackLeash;
            foreach (var e in Enemies)
            {
                if (!e.Alive || !e.Crack || e.Dropping || squadFresh(e)) continue;   // GDD-D166: a vault's squad unit is never leashed in its first 30 s
                bool near = false;
                foreach (var q in Mechs) if (!q.Dead && Dist2(q.X, q.Z, e.X, e.Z) <= l2) { near = true; break; }
                if (near) continue;
                e.Alive = false; e.Hp = 0;
                Emit(HlEv.TrickleRecalled, e.Id, (int)e.Kind, e.X, e.Y, e.Z);
            }
        }

        /// <summary>Dev (the console's crackdown N, solo between ticks or a co-op host op inside Step): sets the meter to pts, up or down. The tier
        /// follows; a raised tier says so and plans its patrol as a climb would.</summary>
        public void DevCrackdown(int pts)
        {
            CrackdownPts = Math.Max(0, Math.Min(HlTune.CrackMax, pts));
            int tier = HlTune.CrackTierOf(CrackdownPts);
            bool up = tier > CrackdownTier;
            CrackdownTier = tier; crackPrimed = true;
            int row = HlTune.CrackRow(tier);
            crackNext = row == 0 ? -1 : Tick + Ticks(HlTune.CrackEvery[row]);
            if (up) Emit(HlEv.CrackdownTier, tier, CrackdownPts);
        }

        void HashCrackdown(ref StateHasher h)
        {
            // GDD-D153 (8), GDD-D158: a raid with exposed types or a start meter hashes them; the defaults hash nothing (every golden stays)
            if (Rules.WeakPoints != 0 || Rules.CrackStart != 0) { h.U(0xD153UL); h.U((ulong)(uint)Rules.WeakPoints); h.U((ulong)(uint)Rules.CrackStart); }
            if (CrackdownTier == 0) return;   // below tier 1 a raid hashes as before Crackdown (no patrol yet)
            h.U(0xC2AC); h.U((ulong)CrackdownPts); h.U((ulong)CrackdownTier); h.U((ulong)(crackNext + 1));
        }
    }
}
