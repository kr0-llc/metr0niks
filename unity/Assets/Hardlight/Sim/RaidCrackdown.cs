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
    // chunks, dropped spans, alerted sites; boards via CrackdownNoise). It is never cleared and never falls. GDD-D154 (kr0 2026-11-21, "like risk
    // of rain 2"): the meter is the campaign's; a raid starts at RulesProfile.CrackStart (its tier set silently on the first tick, the first patrol
    // no sooner than HlTune.CrackFirstMin), and the campaign banks CrackdownGained at the end (HlGame.BankCrackdown). A retry of an op step plays its
    // patrols at no more than RulesProfile.CrackHold's tier (CrackdownPatrolTier). Its tier (0 to 8, HlTune.CrackTiers)
    // sends patrols near the mechs: more often, more at once and tougher as it climbs (walkers from CrackWalkerTier, an Elite from CrackEliteTier).
    // Patrols land out of the mechs' sight, are not part of any wave (a wave clears without them) and pay half scrap like the trickle, so the
    // meter is a clock and never a farm. During wave 5 they only fill wave 5's room under its cap (GDD-D120), so wave 5 never piles up.
    // Integer points and whole ticks; every draw from the raid Rng in tick order, so co-op machines and replays agree. Hashed from tier 1 on
    // (a raid below tier 1 hashes as before Crackdown).
    public sealed partial class Raid
    {
        /// <summary>The meter, in points (0 to HlTune.CrackMax).</summary>
        public int CrackdownPts { get; private set; }
        /// <summary>The tier now, 0 to HlTune.CrackTiers.Length: the number of thresholds the meter has reached.</summary>
        public int CrackdownTier { get; private set; }
        int crackNext = -1;   // the tick of the next patrol drop (-1 none planned: tier 0, or a hold below tier 1)
        bool crackPrimed;     // GDD-D154: the start tier has been set (silently, on the first tick)

        /// <summary>GDD-D154: the meter this raid started at (the campaign's, RulesProfile.CrackStart, clamped; 0 with Crackdown off).</summary>
        public int CrackdownStart => HlTune.CrackdownOn && Rules.CrackStart > 0 ? Math.Min(HlTune.CrackMax, Rules.CrackStart) : 0;
        /// <summary>GDD-D154: what this raid has added to the campaign meter so far (the meter now less the start, never below 0). Banked at the end.</summary>
        public int CrackdownGained => Math.Max(0, CrackdownPts - CrackdownStart);
        /// <summary>GDD-D154: the meter's share of the way from its tier's threshold to the next, 0..1 (the HUD bar to the next tier).</summary>
        public float CrackdownTierShare => HlTune.CrackTierShare(CrackdownPts);
        /// <summary>GDD-D154 retry hold: the tier patrols play at, the tier now capped at RulesProfile.CrackHold's tier (no hold: the tier now).</summary>
        public int CrackdownPatrolTier => Rules.CrackHold >= 0 ? Math.Min(CrackdownTier, HlTune.CrackTierOf(Rules.CrackHold)) : CrackdownTier;

        /// <summary>The meter as a 0..1 share of its last tier's threshold (the HUD bar).</summary>
        public float CrackdownShare => Math.Min(1f, CrackdownPts / (float)HlTune.CrackTiers[HlTune.CrackTiers.Length - 1]);

        /// <summary>Seconds to the next patrol drop (0 when none is planned).</summary>
        public float CrackdownNextT => crackNext < 0 ? 0f : Math.Max(0, crackNext - Tick) * FixedClock.Dt;

        /// <summary>Adds noise to the meter (the rule's other sources call this, as a torn propaganda board will with HlTune.CrackBoard). Never lowers it.</summary>
        public void CrackdownNoise(int pts)
        {
            if (!HlTune.CrackdownOn || pts <= 0) return;
            CrackdownPts = Math.Min(HlTune.CrackMax, CrackdownPts + pts);
        }

        /// <summary>The raid is past wave 4: the Uplink terminal is lit (or the raid has no wave before its last). Time weighs CrackLateMul here.</summary>
        public bool CrackdownLate => Phase != ExtractPhase.Waves || FinalClear;

        // Once a tick, after the enemies and the scrap moved and before the dead are swept (so this tick's kills are still listed).
        void updateCrackdown()
        {
            if (!HlTune.CrackdownOn) return;
            if (!crackPrimed)   // GDD-D154: the campaign's start tier is where the raid begins, not a climb: no event, no siren, no comms
            {
                crackPrimed = true;
                CrackdownTier = HlTune.CrackTierOf(CrackdownStart);   // noise added before the first tick is a climb, and says so below
                crackNext = -1; planCrack();
            }
            if (Tick % FixedClock.Hz == 0) CrackdownNoise(HlTune.CrackPerSecond * (CrackdownLate ? HlTune.CrackLateMul : 1));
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
                int pt = CrackdownPatrolTier;
                crackNext = pt == 0 ? -1 : Tick + Ticks(HlTune.CrackEvery[pt]);
                crackPatrol();
            }
        }

        // Plans the next patrol for the patrol tier now: never later than one already planned (a higher tier never waits longer than its own
        // gap) and never inside the raid's first CrackFirstMin seconds (GF-5). A patrol tier of 0 (tier 0, or a hold below tier 1) plans none.
        void planCrack()
        {
            int pt = CrackdownPatrolTier;
            if (pt == 0) return;
            int next = Math.Max(Tick + Ticks(HlTune.CrackEvery[pt]), Ticks(HlTune.CrackFirstMin));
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

        // A patrol: up to CrackGroup[tier] units, never past CrackCap[tier] patrol units alive (and inside wave 5's room once it is down).
        // Nothing lands while the Extract prompt is up, or while the dev freeze holds the enemies.
        void crackPatrol()
        {
            if (Choosing || Phase == ExtractPhase.Choose || Dev.Freeze) return;
            int tier = CrackdownPatrolTier, living = 0; bool elite = false;   // GDD-D154: a retry hold caps the patrols, not the meter
            if (tier == 0) return;
            foreach (var e in Enemies) if (e.Alive && e.Crack) { living++; if (e.Elite) elite = true; }
            int cap = HlTune.CrackCap[tier]; if (Phase == ExtractPhase.Waves && !FinalClear) cap = Math.Min(cap, HlTune.CrackWaveCap);   // GDD-D155: before the Uplink lights
            int room = cap - living;
            if (Phase == ExtractPhase.Boss || Phase == ExtractPhase.Charge) room = Math.Min(room, Wave5Room);
            int n = Math.Min(room, HlTune.CrackGroup[tier]);
            for (int k = 0; k < n; k++)
            {
                bool el = k == 0 && tier >= HlTune.CrackEliteTier && !elite;
                bool walker = el || (k == 0 && tier >= HlTune.CrackWalkerTier);
                int node = el ? pickEliteNear() : pickNear(walker);
                if (node < 0) break;
                var e = dropIn(walker ? EnemyKind.Walker : EnemyKind.Drone, el, Nav.NX[node], Nav.NZ[node], Nav.NY[node]);
                e.Trickle = true; e.Crack = true;
                if (el) elite = true;
                Emit(HlEv.CrackdownDrop, e.Id, tier, e.X, Nav.NY[node], e.Z);
            }
        }

        // A patrol unit left CrackLeash behind every living mech (stuck, or out-run) lifts off, paying nothing, so the cap never fills with strays.
        void crackLeash()
        {
            float l2 = HlTune.CrackLeash * HlTune.CrackLeash;
            foreach (var e in Enemies)
            {
                if (!e.Alive || !e.Crack || e.Dropping) continue;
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
            int pt = CrackdownPatrolTier;
            crackNext = pt == 0 ? -1 : Tick + Ticks(HlTune.CrackEvery[pt]);
            if (up) Emit(HlEv.CrackdownTier, tier, CrackdownPts);
        }

        void HashCrackdown(ref StateHasher h)
        {
            // GDD-D153 (8), GDD-D154: a raid with exposed types, a campaign start meter or a retry hold hashes them; the defaults hash nothing (every golden stays)
            if (Rules.WeakPoints != 0 || Rules.CrackStart != 0 || Rules.CrackHold != -1) { h.U(0xD153UL); h.U((ulong)(uint)Rules.WeakPoints); h.U((ulong)(uint)Rules.CrackStart); h.U((ulong)(uint)Rules.CrackHold); }
            if (CrackdownTier == 0) return;   // below tier 1 a raid hashes as before Crackdown (no patrol yet)
            h.U(0xC2AC); h.U((ulong)CrackdownPts); h.U((ulong)CrackdownTier); h.U((ulong)(crackNext + 1));
        }
    }
}
