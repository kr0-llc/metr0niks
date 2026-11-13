using Hardlight.Sim;
using Metr0niks.Core;

namespace Hardlight.Runtime.Feel
{
    // The uplink terminal's hold (GDD-D103, kr0's 2026-11-13 play: "it should be hold E. this needs juice"). Pure numbers and a small event
    // ledger, so the tests read them; HlFeel plays the tone and the lock-in, HlHud draws the ring. Views only: reads Mech.ActivateT and the
    // ActivateHold / Activated events, never writes the sim.
    //  - the hold tone: a loop that runs while the local pilot holds E in reach, its pitch climbing with the fill (an octave and a bit over 2 s);
    //  - the lock-in: one bright click and rising chime per Activated, on top of FeelCues' thud, flash and lens punch;
    //  - the let-go: the ring's fill drops from where it was to empty over DropTime with a short down-blip (FeelCues' HoldLost).
    public static class UplinkFeel
    {
        public const float ToneLo = 0.75f, ToneHi = 1.85f;     // the hold tone's pitch at an empty and a full hold
        public const float ToneVolume = 0.22f;
        public const float DropTime = 0.18f;                    // seconds the dropped fill takes to drain on screen
        public const float LockVolume = 0.85f;

        /// The hold tone's pitch for a hold fill 0..1: climbs with it, so the last half second sounds like it is about to land.
        public static float TonePitch(float fill) => ToneLo + (ToneHi - ToneLo) * Clamp01(fill);

        /// The tone runs while this mech holds E in the terminal's reach during the approach (its own ActivateT is counting).
        public static bool ToneOn(Raid r, Mech m) => r != null && m != null && r.State == RaidState.Playing && r.Phase == ExtractPhase.Approach && !m.Dead && m.ActivateT > 0f;

        /// The dropped fill shown t seconds after a let-go from `from`: a quick ease to empty (never a snap that reads as a glitch).
        public static float DropFill(float from, float t)
        {
            if (t >= DropTime) return 0f;
            float k = 1f - Clamp01(t / DropTime);
            return Clamp01(from) * k * k;
        }

        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
    }

    public enum UplinkBeat : byte { None, Lock, Drop }

    // What the hold's events mean for this machine: Lock once per activation (whoever held it: the whole crew hears the node go), Drop when
    // the local pilot lets go or steps out with some hold counted. A second Activated in the same raid (a replayed or duplicated event) stays
    // silent; Clear() for a new raid.
    public sealed class UplinkVoice
    {
        bool locked;
        public float DropFrom { get; private set; }

        public UplinkBeat Note(in HlEvent e, int local)
        {
            switch (e.Type)
            {
                case HlEv.Activated:
                    if (locked) return UplinkBeat.None;
                    locked = true; return UplinkBeat.Lock;
                case HlEv.ActivateHold:
                    if (e.A != local || e.B != 0 || locked) return UplinkBeat.None;
                    DropFrom = e.V; return UplinkBeat.Drop;
                case HlEv.ExtractOpen: locked = false; return UplinkBeat.None;   // a new point lit: a new activation to come
                default: return UplinkBeat.None;
            }
        }

        public void Clear() { locked = false; DropFrom = 0f; }
    }
}
