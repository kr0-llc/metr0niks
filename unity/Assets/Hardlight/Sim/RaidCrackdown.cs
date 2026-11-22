using System;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    public sealed partial class Enemy
    {
        /// <summary>GDD-D137: a Crackdown patrol unit. It is also Trickle (not the wave, never marked, half scrap), but the activation's
        /// recallTrickle leaves it be, and the approach trickle's cap does not count it. Hashed only when set.</summary>
        public bool Crack;
        /// <summary>GDD-D153 (8): this mob carries the St0len OEM Plans' weak-point marker: every hit does x Stops.PlansDamage (a boss only while its
        /// weak point is open). Rolled at its drop-in; hashed only when set.</summary>
        public bool Exposed;
    }

    // GDD-D137 Crackdown (kr0 2026-11-18: "always just in the background, regardless of wave or event"). The State's pressure on the raid: an
    // integer meter that climbs with raid time (x CrackLateMul once wave 4 is clear, so there is pressure to leave) and with noise (kills, broken
    // chunks, dropped spans, alerted sites; boards via CrackdownNoise). It is never cleared and never falls. Its tier (0 to 5, HlTune.CrackTiers)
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
        int crackNext = -1;   // the tick of the next patrol drop (-1 none planned: tier 0)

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
            int every = Math.Max(1, Rules.CrackTimeEvery);
            if (every == 1) { if (Tick % FixedClock.Hz == 0) CrackdownNoise(HlTune.CrackPerSecond * (CrackdownLate ? HlTune.CrackLateMul : 1)); }
            else   // GDD-D153 (8), Wipe the file: a point every `every` s, CrackLateMul times as often once wave 4 is clear (every 2 s, then every 1 s)
            {
                int gap = CrackdownLate ? Math.Max(1, FixedClock.Hz * every / HlTune.CrackLateMul) : FixedClock.Hz * every;
                if (Tick % gap == 0) CrackdownNoise(HlTune.CrackPerSecond);
            }
            for (int i = garrEv; i < Events.Count; i++) CrackdownNoise(noiseOf(Events[i]));
            int tier = 0;
            while (tier < HlTune.CrackTiers.Length && CrackdownPts >= HlTune.CrackTiers[tier]) tier++;
            if (tier > CrackdownTier)
            {
                CrackdownTier = tier;
                int next = Tick + Ticks(HlTune.CrackEvery[tier]);
                if (crackNext < 0 || next < crackNext) crackNext = next;   // a higher tier never waits longer than its own gap
                Emit(HlEv.CrackdownTier, tier, CrackdownPts);
            }
            if (Tick % FixedClock.Hz == 0) crackLeash();
            if (crackNext >= 0 && Tick >= crackNext)
            {
                crackNext = Tick + Ticks(HlTune.CrackEvery[CrackdownTier]);
                crackPatrol();
            }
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
            int tier = CrackdownTier, living = 0; bool elite = false;
            foreach (var e in Enemies) if (e.Alive && e.Crack) { living++; if (e.Elite) elite = true; }
            int cap = HlTune.CrackCap[tier]; if (Phase == ExtractPhase.Waves && !FinalClear) cap = Math.Min(cap, HlTune.CrackWaveCap) + VaultCapBonus;   // GDD-D155: before the Uplink lights (GDD-D166: +1 for 60 s after a vault breach, at any tier)
            int room = cap - living;
            if (Phase == ExtractPhase.Boss || Phase == ExtractPhase.Charge) room = Math.Min(room, Wave5Room);
            int n = Math.Min(Math.Min(room, HlTune.CrackGroup[tier]), hunterRoomMax());   // GDD-D167 (5): never past a pilot's hunter cap
            for (int k = 0; k < n; k++)
            {
                bool el = k == 0 && tier >= HlTune.CrackEliteTier && !elite;
                bool walker = el || (k == 0 && tier >= HlTune.CrackWalkerTier);
                int node = el ? pickEliteNear() : pickNear(walker);
                if (node < 0 || HunterRoomAt(Nav.NX[node], Nav.NZ[node]) <= 0) break;   // GDD-D167 (5): the pilot it would hunt is full: it does not land
                var e = dropIn(walker ? EnemyKind.Walker : EnemyKind.Drone, el, Nav.NX[node], Nav.NZ[node], Nav.NY[node]);
                e.Trickle = true; e.Crack = true; chargeHunter(e);   // relays build audit EX-2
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
            int tier = 0;
            while (tier < HlTune.CrackTiers.Length && CrackdownPts >= HlTune.CrackTiers[tier]) tier++;
            bool up = tier > CrackdownTier;
            CrackdownTier = tier;
            crackNext = tier == 0 ? -1 : Tick + Ticks(HlTune.CrackEvery[tier]);
            if (up) Emit(HlEv.CrackdownTier, tier, CrackdownPts);
        }

        void HashCrackdown(ref StateHasher h)
        {
            // GDD-D153 (8): a raid under the Defector's deals hashes them; the defaults hash nothing (every golden stays)
            if (Rules.CrackTimeEvery != 1 || Rules.WeakPoints != 0 || Rules.CrackStart != 0) { h.U(0xD153UL); h.U((ulong)(uint)Rules.CrackTimeEvery); h.U((ulong)(uint)Rules.WeakPoints); h.U((ulong)(uint)Rules.CrackStart); }
            if (CrackdownTier == 0) return;   // below tier 1 a raid hashes as before Crackdown (no patrol yet)
            h.U(0xC2AC); h.U((ulong)CrackdownPts); h.U((ulong)CrackdownTier); h.U((ulong)(crackNext + 1));
        }
    }
}
