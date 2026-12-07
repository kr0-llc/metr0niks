using Hardlight.Sim;
using Metr0niks.Core;

namespace Hardlight.Runtime.Feel
{
    // Event-coverage audit 2026-12-07: events that reached the views with no cue. Pure, so EditMode tests read them directly.
    // The Bunker-buster's blast, the Juggernaut's block, the grown zone and the extraction trickle.
    public static class BlastCues
    {
        public const float BlockTellVolume = 0.6f, BlockTellRicochetVolume = 0.85f;
        public const float TrickleVolume = 0.14f, TrickleGap = 0.6f;

        // The buster shell (GDD heavy, Rare): a 6 m blast at X..Z, graded like the Heavy but a ground blast (dust ring, not the hit's shards).
        // A Miss is still a shell going off: a real bang with a little shake. One point only (X..Z): the muzzle (X2..Z2) gets no second cue.
        public static Cue Buster(in HlEvent e)
        {
            switch (e.G)
            {
                case Grade.Perfect: return new Cue { Sound = Sfx.Boom, Volume = 1f, Pitch = 0.8f, Burst = Burst.DustRing, Count = 60, Trauma = 0.55f, HitStop = 0.08f, Punch = -7f, Flash = 0.8f, World = true };
                case Grade.Good: return new Cue { Sound = Sfx.Boom, Volume = 0.9f, Pitch = 0.9f, Burst = Burst.DustRing, Count = 44, Trauma = 0.38f, HitStop = 0.04f, Punch = -4f, Flash = 0.3f, World = true };
                default: return new Cue { Sound = Sfx.Boom, Volume = 0.75f, Pitch = 1.05f, Burst = Burst.DustRing, Count = 30, Trauma = 0.2f, Punch = -2f, World = true };
            }
        }

        // The buster's own report at the muzzle (X2..Z2), played by HlFeel beside the blast's boom: a short heavy shot.
        public static Cue Muzzle => new Cue { Sound = Sfx.RailShot, Volume = 0.8f, Pitch = 0.55f, World = true };

        // The Juggernaut folds its super-arm into a shield: a servo whine, lower and louder when the plates are red (a ricochet block); the lock is a hard clang.
        public static Cue BlockTell(in HlEvent e) =>
            e.B == 1 ? new Cue { Sound = Sfx.GrabServo, Volume = BlockTellRicochetVolume, Pitch = 0.75f, Trauma = 0.05f, World = true, Gap = 0.2f }
                     : new Cue { Sound = Sfx.GrabServo, Volume = BlockTellVolume, Pitch = 1f, World = true, Gap = 0.2f };

        public static Cue BlockUp(in HlEvent e) =>
            e.B == 1 ? new Cue { Sound = Sfx.Clang, Volume = 0.95f, Pitch = 0.6f, Burst = Burst.Sparks, Count = 14, Trauma = 0.12f, World = true, Gap = 0.2f }
                     : new Cue { Sound = Sfx.Clang, Volume = 0.8f, Pitch = 0.7f, Burst = Burst.Sparks, Count = 8, Trauma = 0.08f, World = true, Gap = 0.2f };

        // Liberation: the zone reached full radius: a low thump and a ring of dust at the point.
        public static Cue ZoneGrown => new Cue { Sound = Sfx.Boom, Volume = 0.7f, Pitch = 0.6f, Burst = Burst.DustRing, Count = 36, Trauma = 0.15f, World = true };

        // One more enemy a drop during the charge: a quiet tick, rare (Gap), no shake.
        public static Cue TrickleStep => new Cue { Sound = Sfx.HoldTick, Volume = TrickleVolume, Pitch = 0.7f, Gap = TrickleGap };
    }
}
