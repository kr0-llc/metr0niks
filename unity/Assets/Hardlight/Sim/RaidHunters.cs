using System;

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
    }

    public sealed partial class Raid
    {
        /// <summary>The cap on a pilot's non-wave hunters now: 5 in waves 1 to 4, 6 on the walk, none from the activation on (or outside an Uplink raid).</summary>
        public int HunterCap => Spec.Kind != RaidKind.Uplink ? int.MaxValue : Phase == ExtractPhase.Waves && !Choosing ? HunterTune.CapEarly : Phase == ExtractPhase.Approach ? HunterTune.CapWalk : int.MaxValue;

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

        /// <summary>Room under a pilot's hunter cap (int.MaxValue when no cap holds; 0 or less: full). A dead pilot has none.</summary>
        public int HunterRoom(Mech m)
        {
            int cap = HunterCap;
            if (cap == int.MaxValue) return int.MaxValue;
            if (m == null || m.Dead) return 0;
            return cap - Hunters(m);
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
