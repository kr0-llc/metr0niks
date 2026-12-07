using Hardlight.Sim;

namespace Hardlight.Runtime.Feel
{
    // Event-coverage audit, second pass, 2026-12-07: four events a player notices that reached the views with no cue. Pure, so EditMode tests read them directly.
    // The Riot Captain's surge slam and thrown spear, the Juggernaut's block knocked down by a Perfect, the Liberation zone's segment locking.
    public static class AuditCues
    {
        // The Elite's surge slams (B mechs hit; -1 a Blackout cancelled it before the slam: silent, nothing landed). Each hit is a MechHit B 6 of its own.
        public static Cue SurgeSlam(in HlEvent e) =>
            e.B < 0 ? default : new Cue { Sound = Sfx.SmashBlow, Volume = 0.9f, Pitch = 0.85f, Burst = Burst.DustRing, Count = 36, Trauma = 0.3f, World = true };

        // The spear leaves the Elite's hand: a short whoosh at the release point (the tell before it is EliteView's; the hit is a MechHit B 4).
        public static Cue SpearThrow => new Cue { Sound = Sfx.ThrowWhoosh, Volume = 0.6f, Pitch = 1.2f, World = true, Gap = 0.15f };

        // The Juggernaut's block drops. A pilot's Perfect knocked it down (B >= 0): a shield-break payoff. It ran out (-1) or was broken (-2): a quiet hiss, no shake.
        public static Cue BlockDrop(in HlEvent e) =>
            e.B >= 0 ? new Cue { Sound = Sfx.ShieldBreak, Volume = 0.9f, Pitch = 0.75f, Burst = Burst.Sparks, Count = 20, Trauma = 0.2f, Punch = -3f, World = true }
                     : new Cue { Sound = Sfx.GripHiss, Volume = 0.45f, Pitch = 0.9f, World = true, Gap = 0.2f };

        // A Liberation segment locks (A segments full, 1..5): the lock-in chime, climbing a little per segment, rare (Gap) and quiet; the HUD strip has its own pulse.
        public static Cue LibSegment(in HlEvent e) =>
            new Cue { Sound = Sfx.UplinkLock, Volume = 0.45f, Pitch = 0.9f + 0.08f * (e.A < 1 ? 1 : e.A > 5 ? 5 : e.A), Gap = 0.3f };
    }
}
