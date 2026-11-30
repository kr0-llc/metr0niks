using System;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    // GDD-D167 (5), accepted 2026-11-21 (amends GDD-D166's team cap in co-op): one cap on the units hunting a pilot that are not the wave. A unit
    // hunts the living mech nearest it (in plan; a tie goes to the lower index). The units: Crackdown patrols and vault squads (Crack), relay
    // guards once awake and every relay response drone (Relay), and the approach or charge trickle (Trickle, not Crack, not Relay, no site).
    // Called units (a boss's) are not counted. The cap is 5 a pilot before wave 4 is clear, 6 from the clear until the Uplink is activated; after
    // that wave 5's room rules as before (no cap here). Only an Uplink raid holds it (Strike and Convoy keep their own caps). What does not fit
    // does not land: a patrol, a response drone, a trickle drone; a vault squad unit waits in its queue (GDD-D166). No draw, no state: a pure
    // read of the enemies and the mechs, so it moves no hash until it refuses a landing.
    public static class HunterTune
    {
        public const int CapEarly = 5;   // a pilot's non-wave hunters before wave 4 is clear (GDD-D166's 5, now a pilot)
        public const int CapWalk = 6;    // ... from the wave-4 clear until the activation (the walk to the Uplink)
        public const float GuardsNear = 60f;   // EX-1: posted guards this close (plan) take a pilot's room for landings
    }

    public sealed partial class Enemy
    {
        /// <summary>Relays build audit EX-2: the pilot a patrol, relay response or trickle unit was charged to when it landed (-1 none). Hashed once a shed happened.</summary>
        public int ChargedTo = -1;
    }

    public sealed partial class Raid
    {
        /// <summary>The cap on a pilot's non-wave hunters now: 5 in waves 1 to 4, 6 on the walk, none from the activation on (or outside an Uplink raid).</summary>
        /// GDD-D209 (3): with splice responses the terminal is lit from the drop, so the walk's 6 holds from the third splice (UplinkLate), 5 before it.
        public int HunterCap => Spec.Kind != RaidKind.Uplink ? int.MaxValue : Phase == ExtractPhase.Waves && !Choosing ? HunterTune.CapEarly
            : Phase == ExtractPhase.Approach ? (Responses && !UplinkLate ? HunterTune.CapEarly : HunterTune.CapWalk) : int.MaxValue;

        /// <summary>A unit that counts against a pilot's hunter cap (see the header).</summary>
        public static bool NonWaveHunter(Enemy e)
        {
            if (!e.Alive || e.Called) return false;
            if (e.Crack) return true;
            if (e.Relay) return e.RespOf >= 0 || e.Alerted;
            return e.Trickle && e.Site < 0 && e.RespOf < 0;
        }

        /// <summary>The living mech a unit at (x, z) hunts: the nearest in plan (ties: the lower index); null when none lives.</summary>
        public Mech HuntedAt(float x, float z)
        {
            Mech best = null; float bd = float.MaxValue;
            foreach (var q in Mechs)
            {
                if (q.Dead) continue;
                float d = Dist2(q.X, q.Z, x, z);
                if (d < bd) { bd = d; best = q; }
            }
            return best;
        }

        /// <summary>The non-wave units hunting this pilot now.</summary>
        public int Hunters(Mech m)
        {
            if (m == null || m.Dead) return 0;
            int n = 0;
            foreach (var e in Enemies) if (NonWaveHunter(e) && HuntedAt(e.X, e.Z) == m) n++;
            return n;
        }

        /// <summary>Relays build audit EX-1 (coordinator 2026-11-22): the guards still on their posts within GuardsNear of a pilot. They are the site's
        /// fixed price and may stand over the cap, but a landing counts them, so waking a site leaves no room for patrols, responses or trickle.</summary>
        public int PostedGuardsNear(Mech m)
        {
            if (m == null || m.Dead) return 0;
            int n = 0;
            foreach (var e in Enemies) if (e.Alive && e.Relay && e.Site >= 0 && e.RespOf < 0 && !e.Alerted && Dist2(e.X, e.Z, m.X, m.Z) <= HunterTune.GuardsNear * HunterTune.GuardsNear) n++;
            return n;
        }

        /// <summary>Room under a pilot's hunter cap for a landing (int.MaxValue when no cap holds; 0 or less: full): its hunters and the posted guards near it. A dead pilot has none.</summary>
        public int HunterRoom(Mech m)
        {
            int cap = HunterCap;
            if (cap == int.MaxValue) return int.MaxValue;
            if (m == null || m.Dead) return 0;
            return cap - Hunters(m) - PostedGuardsNear(m);
        }

        /// <summary>Relays build audit EX-2: charges a patrol, relay response or trickle unit to the pilot it hunts as it lands.</summary>
        internal void chargeHunter(Enemy e) { var m = HuntedAt(e.X, e.Z); e.ChargedTo = m != null ? m.Idx : -1; }

        // Relays build audit EX-2 (coordinator 2026-11-22): once a second, a living pilot over its cap sheds the patrol, relay response and trickle units
        // charged to a downed pilot (they lift off as a patrol's leash does: no scrap, no credit). Vault squads and relay guards stay.
        void hunterShed()
        {
            int cap = HunterCap;
            if (cap == int.MaxValue || Mechs.Count < 2 || Tick % FixedClock.Hz != 0) return;
            bool anyDown = false; foreach (var q in Mechs) if (q.Dead) anyDown = true;
            if (!anyDown) return;
            foreach (var m in Mechs)
            {
                if (m.Dead) continue;
                int over = Hunters(m) - cap;
                foreach (var e in Enemies)
                {
                    if (over <= 0) break;
                    if (!NonWaveHunter(e) || e.ChargedTo < 0 || e.ChargedTo >= Mechs.Count || !Mechs[e.ChargedTo].Dead || e.Vault >= 0 || e.Site >= 0) continue;
                    if (HuntedAt(e.X, e.Z) != m) continue;
                    e.Alive = false; e.Hp = 0; over--; huntersShed++;
                    Emit(HlEv.TrickleRecalled, e.Id, (int)e.Kind, e.X, e.Y, e.Z);
                }
            }
        }
        int huntersShed;   // lift-offs so far (hashed from the first, with every unit's charge)

        void HashHunters(ref StateHasher h)
        {
            if (huntersShed == 0) return;   // no shed yet: hashes as before (the charges only matter to a shed)
            h.U(0x4C7UL); h.U((ulong)huntersShed);
            foreach (var e in Enemies) if (e.ChargedTo >= 0) { h.U((ulong)e.Id); h.U((ulong)e.ChargedTo); }
        }

        /// <summary>Room under the cap of the pilot a unit landing at (x, z) would hunt.</summary>
        public int HunterRoomAt(float x, float z) => HunterCap == int.MaxValue ? int.MaxValue : HunterRoom(HuntedAt(x, z));

        /// <summary>The most room any living pilot has (a patrol's group is cut to it before it picks its nodes).</summary>
        internal int hunterRoomMax()
        {
            if (HunterCap == int.MaxValue) return int.MaxValue;
            int best = 0;
            foreach (var q in Mechs) if (!q.Dead) best = Math.Max(best, HunterRoom(q));
            return best;
        }

        /// <summary>EX-11: the pilot the approach trickle aims at: the living mech with the most room under its cap (ties: the one farther from the terminal, then the lower index).</summary>
        internal Mech trickleTarget()
        {
            Mech best = null; int br = int.MinValue; float bd = -1f;
            foreach (var q in Mechs)
            {
                if (q.Dead) continue;
                int room = HunterRoom(q); float d = Dist2(q.X, q.Z, ExtractX, ExtractZ);
                if (room > br || (room == br && d > bd)) { br = room; bd = d; best = q; }
            }
            return best;
        }
    }
}
