using Hardlight.Sim;

namespace Hardlight.Runtime.Feel
{
    // The race's sounds (Convoy fun round 1, plan Views 9): a bright tick on a time add, a dull thud for time lost to the cap, a ratchet as a
    // clamper starts its bolt, a two-tone alarm when the clock hits overtime, a soft tick at 0:30. Existing HlSynth recipes through UiSfx (2D, the
    // Settings effects volume; muted in automated runs), never a new clip. Proportional: the add is a quiet tick, overtime is the loud one.
    // View only: reads events and the clock, never writes a rule. Round 2 (GDD-D195): the hazard and door sounds are positional, at the event point
    // with distance falloff, so they live in ConvoyHazardFeel.For/Second and ConvoyHazardTells plays them (a siren sting on a trip, a roar on a pour,
    // a boom and crumble on a drop, a creak for a shutter, a clank for a hatch, a heavy clang for a sealed door).
    public sealed class RaceCues
    {
        public static readonly Cue AddTick = new Cue { Sound = Sfx.HoldTick, Volume = 0.55f, Pitch = 1.35f };
        public static readonly Cue MaxThud = new Cue { Sound = Sfx.Clang, Volume = 0.35f, Pitch = 0.6f };
        public static readonly Cue BoltRatchet = new Cue { Sound = Sfx.Creak, Volume = 0.6f, Pitch = 1.7f };
        public static readonly Cue OvertimeAlarm = new Cue { Sound = Sfx.FarSiren, Volume = 0.8f, Pitch = 1.1f };
        public static readonly Cue Left30 = new Cue { Sound = Sfx.HoldTick, Volume = 0.4f, Pitch = 0.9f };

        /// The cue for a race event (Sfx.None: none). A RaceAdd that lost time to the cap gets the thud; the add's tick comes first (Second).
        public static Cue For(in HlEvent e)
        {
            switch (e.Type)
            {
                case HlEv.RaceAdd: return e.A > 0 ? AddTick : e.V >= 0.5f ? MaxThud : default;
                case HlEv.ClampTell: return e.B == 0 ? BoltRatchet : default;
                case HlEv.Overtime: return e.A == 1 ? OvertimeAlarm : default;
                default: return default;
            }
        }

        /// A second cue on the same event: the cap's thud under an add that also lost time.
        public static Cue Second(in HlEvent e) => e.Type == HlEv.RaceAdd && e.A > 0 && e.V >= 0.5f ? MaxThud : default;

        float prevRace = -1f;
        public int Played { get; private set; }

        public void Reset() { prevRace = -1f; Played = 0; }

        public void OnSim(in HlEvent e)
        {
            var c = For(e); if (c.Sound != Sfx.None) { UiSfx.Play(c); Played++; }
            var s = Second(e); if (s.Sound != Sfx.None) { UiSfx.Play(s); Played++; }
        }

        /// The 0:30 tick, once each time the clock falls through 0:30.
        public void Tick(Raid r)
        {
            if (r == null) return;
            float t = r.RaceOn && !r.Overtime ? r.RaceT : -1f;
            if (prevRace > 30f && t <= 30f && t > 0f) { UiSfx.Play(Left30); Played++; }
            prevRace = t;
        }
    }
}
