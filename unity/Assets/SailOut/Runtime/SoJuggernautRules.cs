using UnityEngine;

namespace SailOut
{
    // U-1: the Juggernaut's numbers and pure rules (design/gdd.md, The Juggernaut, the Uplink boss; tuning 1, solo), ported from Hardlight's
    // HlRoster boss rows where the GDD gives no number (the charge's range and cooldown, the ricochet bolts, the call's first roar).
    // No engine state here: SoJuggernaut runs the clock, the tests call these.
    public static class SoJuggernautRules
    {
        // health 900 x the op tuning's growth x its ease: 450 at tuning 1
        public const float Health = 450f;
        public const float Phase2 = 2f / 3f, Phase3 = 1f / 3f;               // phases change at two thirds and one third of its health
        public const float Armour = 0.6f, LightMul = 0.5f, CoreMul = 2f;      // outside its windows it takes 60%; light guns half against armour; the open core double, armour ignored
        public const float Land = 8f, LandFrom = 18f, LandMechClear = 12f, LandNodeClear = 8f, StompR = 9f, StompDmg = 18f;
        public const float Walk = 6f, Gallop = 8.1f, GallopFrom = 30f, MaxSpeed = 8.4f, EnrageSpeed = 1.25f, Turn = 3f;
        public const float ChargeRange = 30f, ChargeTell = 0.9f, ChargeTime = 1.8f, ChargeSpeed = 13.8f, ChargeDmg = 28f, ChargeShove = 11f, ChargeRecover = 0.7f;
        public const float ChargeEvery = 5f, ChargeEveryRage = 2.5f;          // SailOut pacing: the GDD gives no charge cadence (Hardlight: 1.6 s after any move)
        public const float BlockTell = 0.5f, BlockHold = 3f, BlockFirst = 6f, BlockEvery = 12f, BlockEveryRage = 9f, BlockHalfAngle = 60f, BlockTurn = 0.6f;
        public const int RicochetEvery = 2, RicochetSpray = 3, RicochetMax = 24;
        public const float RicochetCut = 0.5f, RicochetSpread = 12.5f, RicochetSpeed = 24f, RicochetLife = 4f, RicochetOut = 1.5f;   // the GDD's 25 degree fan: -12.5, 0, +12.5
        public const float CoreAfterBlock = 1.5f, CoreAfterSmash = 1.8f;
        public const float SmashLo = 8f, SmashHi = 22f, SmashFirst = 6f, SmashEvery = 10f, SmashEveryP2 = 8f, SmashTell = 1.1f, SmashLock = 0.35f;
        public const float SmashAhead = 8f, SmashR = 5f, SmashDmg = 24f, WaveR = 14f, WaveDmg = 12f, WaveSpeed = 22f;
        public const float GrabFirst = 4f, GrabEvery = 7f, GrabReach = 16f, GrabTell = 0.9f, HoldTime = 1.3f, ThrowLo = 12f, ThrowHi = 48f;
        public const float LobNear = 3f, LobFar = 7f, LobDmgNear = 26f, LobDmgFar = 14f, LobFlight = 0.9f;
        public const float HurlLo = 30f, HurlHi = 70f, HurlTell = 1.2f, HurlFirst = 5f, HurlEvery = 7f, HurlEveryRage = 5f, HurlLock = 0.35f;
        public const float CallTell = 1f, CallFirst = 8f, CallEvery = 16f, CallEveryRage = 11f, CallLo = 20f, CallHi = 30f;
        public const int CallSize = 2, CallMax = 4;
        public const float ShoulderNear = 9f, ShoulderRise = 12f, ShoulderDwell = 2f, ShoulderDrain = 2f, ShoulderTell = 0.7f, ShoulderR = 9.5f, ShoulderUp = 8f;
        public const float ShoulderDmg = 16f, ShoulderPush = 16f, ShoulderPushTime = 0.35f, ShoulderCd = 6f, ShoulderCdRage = 4f;
        public const float Stagger = 1f;                                       // a Perfect stagger: the move it was in stops, the block drops, the grip breaks

        /// Phase 0 above two thirds of its health, 1 above a third, 2 (enraged) at or below a third.
        public static int Phase(float hp, float max) => max <= 0f ? 2 : hp > max * Phase2 ? 0 : hp > max * Phase3 ? 1 : 2;

        /// The damage a hit deals. Blocked (a hit into its front 120 degrees while the shield is up): none. Into the open chest core: double, armour ignored.
        /// Anywhere else: 60% (the armour), and a light gun's shot half of that.
        public static float Damage(float raw, bool light, bool core, bool coreOpen, bool blocked)
        {
            if (raw <= 0f || blocked) return 0f;
            if (core && coreOpen) return raw * CoreMul;
            return raw * Armour * (light ? LightMul : 1f);
        }

        /// Is a hit at this bearing (degrees off its heading) inside the shield's front 120 degrees?
        public static bool InShield(float bearingDeg) => Mathf.Abs(Mathf.DeltaAngle(0f, bearingDeg)) <= BlockHalfAngle;

        /// Every second block is a ricochet block (blocks counted from 1).
        public static bool Ricochet(int blockNumber) => blockNumber > 0 && blockNumber % RicochetEvery == 0;

        /// The ricochet bolts a stopped shot sprays back: how many fit under the cap, and each one's share of half the shot's damage.
        public static int Bolts(int alive) => Mathf.Clamp(RicochetMax - alive, 0, RicochetSpray);
        public static float BoltDamage(float shot) => shot * RicochetCut / RicochetSpray;

        /// Its top speed: walk, or gallop when every mech is over 30 m away; 25% more enraged; never over 8.4 m/s nor the nearest mech's own top speed.
        public static float Speed(bool enraged, float nearestMech, float mechTop)
        {
            float s = nearestMech > GallopFrom ? Gallop : Walk;
            if (enraged) s *= EnrageSpeed;
            return Mathf.Min(s, MaxSpeed, mechTop);
        }

        /// The shoulder bash's closeness count after dt: it climbs while a living mech is within 9 m (and 12 m in height), falls twice as fast farther off
        /// (never below 0), and holds while its chest core is open.
        public static float Closeness(float count, float dt, bool near, bool coreOpen)
        {
            if (coreOpen) return count;
            return near ? count + dt : Mathf.Max(0f, count - dt * ShoulderDrain);
        }

        /// The thrown drone's and the slab's burst: 26 within 3 m, 14 within 7 m.
        public static float Lob(float dist) => dist <= LobNear ? LobDmgNear : dist <= LobFar ? LobDmgFar : 0f;

        /// The ground smash: 24 within 5 m of the fists; the shockwave 12 to a mech on the ground out to 14 m (a jump clears it).
        public static float Smash(float dist, bool grounded) => dist <= SmashR ? SmashDmg : dist <= WaveR && grounded ? WaveDmg : 0f;

        public static float BlockGap(bool enraged) => enraged ? BlockEveryRage : BlockEvery;
        public static float SmashGap(int phase) => phase >= 1 ? SmashEveryP2 : SmashEvery;
        public static float HurlGap(bool enraged) => enraged ? HurlEveryRage : HurlEvery;
        public static float CallGap(bool enraged) => enraged ? CallEveryRage : CallEvery;
        public static float ShoulderGap(bool enraged) => enraged ? ShoulderCdRage : ShoulderCd;
        public static float ChargeGap(bool enraged) => enraged ? ChargeEveryRage : ChargeEvery;
    }
}
