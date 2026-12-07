using Hardlight.Sim;

namespace Hardlight.Runtime.Feel
{
    // Juice run 2026-12-07: the Uplink ending (GDD-D265) had no cues. Pure, so EditMode tests read them directly.
    // The boss falls (UplinkSecure, once), the extract hold (ExtractHold, a quarter-second tick while it counts), the shared countdown
    // (ExtractCountdown fires once with V = 5; the 4..1 beats come from HlFeel's per-frame read of raid.ExtractLingerLeft, via Beat).
    // Tension builds: a payoff boom, a tick that climbs with the hold, then heavier beats that pitch up to the extract.
    public static class ExtractCues
    {
        public const float HoldBaseVolume = 0.25f, HoldVolumeGain = 0.3f, HoldGap = 0.2f;
        public const int CountdownSeconds = 5;

        // The boss is down and the zone is secured: a low boom, a ring of dust and a short flash at the terminal. A payoff, so no hit-stop.
        public static Cue Secure => new Cue { Sound = Sfx.Boom, Volume = 0.85f, Pitch = 0.65f, Burst = Burst.DustRing, Count = 40, Trauma = 0.25f, Flash = 0.35f, World = true };

        // The hold tick climbs with the kept progress V (0..1) in pitch and in volume; a let-go (B = 0) is the existing down-blip.
        // Gap-limited as the sim sends a tick every quarter second plus one on the first frame. FeelCues.For(e, local) mutes a partner's.
        public static Cue Hold(in HlEvent e) =>
            e.B == 1 ? new Cue { Sound = Sfx.HoldTick, Volume = HoldBaseVolume + HoldVolumeGain * Clamp01(e.V), Pitch = ExtractFeel.HoldPitch(e.V), Gap = HoldGap }
                     : new Cue { Sound = Sfx.HoldLost, Volume = 0.3f, Pitch = 1f, Gap = 0.2f };

        // One whole second of the countdown (5, 4 ... 1 left): a heavier beat each time, the last two pitched up, mild trauma that grows.
        // Screen-space (not World): everyone hears it, as everyone is extracting.
        public static Cue Beat(int secondsLeft)
        {
            int n = secondsLeft < 1 ? 1 : secondsLeft > CountdownSeconds ? CountdownSeconds : secondsLeft;
            float k = (CountdownSeconds - n) / (float)(CountdownSeconds - 1);   // 0 at 5, 1 at 1
            return new Cue
            {
                Sound = Sfx.Boom, Volume = 0.45f + 0.4f * k, Pitch = n <= 2 ? 1.1f + 0.3f * (2 - n) : 0.8f + 0.05f * (CountdownSeconds - n),
                Burst = Burst.None, Trauma = 0.06f + 0.1f * k, Punch = n == 1 ? -2f : 0f,
            };
        }

        // The event that starts the countdown is the first beat (5).
        public static Cue CountdownStart => Beat(CountdownSeconds);

        // The whole seconds left that the per-frame ticker plays now, or 0 for none: it fires once as the count drops below the last one it played
        // (4..1; 5 is the event's own beat). `last` is the previous count (CountdownSeconds when the countdown starts, 0 when there is none).
        public static int TickerBeat(float secondsLeft, int last)
        {
            if (secondsLeft <= 0f) return 0;
            int n = (int)System.Math.Ceiling(secondsLeft - 1e-3f);
            return n >= 1 && n < CountdownSeconds && n < last ? n : 0;
        }

        static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
