using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Runtime.Feel
{
    // The event-to-cue map for the roster (GDD-D66): rooftop sniper, tick drone, Bulwark and the boss. Pure, like FeelCues, which reaches
    // it through ItemCues for the events it does not know. Proportional by design: a tick latching is a small clamp, a sniper's shot is a
    // loud crack with a flash, a shield block is a clang, a boss's slam is the loudest thing in the raid.
    /// The Crackdown tier-up sting's numbers (the Sfx table is full: it reuses FarSiren, sped up so the 2.8 s wail is a short sting).
    public static class CrackSting
    {
        public const float Volume = 0.5f, Gap = 1.5f;   // a dev jump over several tiers sounds once
        public static float Pitch(int tier) => 1.5f + 0.05f * Mathf.Clamp(tier, 1, 5);
    }

    /// The Juggernaut's shoulder bash (GDD-D147 (7)): its tell, its blow and the shove a bashed pilot feels. The Sfx table is full: the tell reuses the
    /// Bulwark's bash wind-up stretched to the 0.7 s tell, the blow the Bulwark's bash pitched down under a low boom, the cancel the grip hiss.
    public static class ShoulderCue
    {
        public const float TellPitch = HlRoster.BashTell / HlRoster.ShoulderTell;   // BashWind is the Bulwark's 0.55 s wind-up: stretched over the 0.7 s drop
        public const float ShovePunch = 5f, ShoveTrauma = 0.15f, ShoveFlash = 0.1f;   // on top of the MechHit cue for a bashed pilot (B 7): the lens kicks wide as it is thrown
        /// The bash's BulwarkBash carries the ring radius in X2; the Bulwark's own bash leaves it 0.
        public static bool IsShoulder(in HlEvent e) => e.Type == HlEv.BulwarkBash && e.X2 >= 1f;
    }

    public static class RosterCues
    {
        // True for the bodies that die heavy (walker-sized): the kill thud and burst are bigger.
        public static bool Big(int kind) => kind == (int)EnemyKind.Walker || kind == (int)EnemyKind.Bulwark || kind == (int)EnemyKind.Boss;

        public static Cue For(in HlEvent e)
        {
            switch (e.Type)
            {
                case HlEv.SniperTell:
                    return e.B == 0 ? new Cue { Sound = Sfx.SniperLaser, Volume = 0.6f, Pitch = 1f, Burst = Burst.RedCharge, Count = 1, World = true }
                         : new Cue { Sound = Sfx.SniperDrop, Volume = 0.35f, Pitch = 1f, World = true, Stop = Sfx.SniperLaser };   // the laser goes dark: cut its tone, one short falling blip
                case HlEv.SniperLock:
                    return new Cue { Sound = Sfx.SniperLock, Volume = TellLoud.Lock, Pitch = 1f, Flash = 0.12f, World = true };
                case HlEv.SniperShot:
                    return new Cue { Sound = Sfx.SniperCrack, Volume = 1f, Pitch = 1f, Burst = e.B == 1 ? Burst.RedFlare : Burst.Sparks, Count = e.B == 1 ? 6 : 10, Trauma = e.B == 1 ? 0.3f : 0.06f, Flash = e.B == 1 ? 0.3f : 0f, World = true };
                case HlEv.SniperHop:
                    return new Cue { Sound = Sfx.SniperLeap, Volume = 0.6f, Pitch = 1f, Burst = Burst.Dust, Count = 10, World = true };
                case HlEv.SniperCrouch:
                    return new Cue { Burst = Burst.Dust, Count = 3, World = true };
                case HlEv.SniperLand:
                    return new Cue { Sound = Sfx.SniperLand, Volume = e.B == 1 ? 0.7f : 0.5f, Pitch = 1f, Burst = Burst.DustRing, Count = e.B == 1 ? 12 : 8, Trauma = e.B == 1 ? 0.06f : 0.03f, World = true };
                case HlEv.TickBeep:
                    return new Cue { Sound = Sfx.TickBeep, Volume = 0.5f, Pitch = 1f + 0.5f * (1f - Mathf.Clamp01(e.V / HlRoster.TickBeepFrom)), Gap = 0.05f, World = true };
                case HlEv.TickBoom:
                    return new Cue { Sound = Sfx.TickBoom, Volume = 0.85f, Pitch = 1f, Burst = Burst.RedFlare, Count = 14, Trauma = 0.2f, Flash = 0.15f, World = true };
                case HlEv.SniperFell:
                    return new Cue { Sound = Sfx.Land, Volume = 0.8f, Pitch = 0.8f, Burst = Burst.DustRing, Count = 20, Trauma = 0.2f, World = true };
                case HlEv.TickLatched:
                    return new Cue { Sound = Sfx.TickLatch, Volume = 0.6f, Pitch = 1f, Burst = Burst.Sparks, Count = 5, Trauma = 0.04f, Gap = 0.05f };
                case HlEv.TickShaken:
                    if (WinchCues.TickThrown(e.V)) return new Cue { Sound = Sfx.TickShake, Volume = WinchCues.ThrownVolume, Pitch = WinchCues.ThrownPitch, Gap = 0.05f, World = true };   // GDD-D170 (8): a light knock-off; RosterFx draws the cyan spray
                    return new Cue { Sound = Sfx.TickShake, Volume = 0.5f, Pitch = e.V >= 1f ? 0.8f : 1.2f, Burst = Burst.Sparks, Count = 6, Gap = 0.05f, World = true };
                case HlEv.ShieldBlock:
                    return new Cue { Sound = Sfx.ShieldBlock, Volume = 0.5f, Pitch = 1f, Burst = Burst.Sparks, Count = 3, Gap = 0.06f, World = true };
                case HlEv.ShieldBreak:
                    return new Cue { Sound = Sfx.ShieldBreak, Volume = 0.95f, Pitch = 1f, Burst = Burst.Shards, Count = 28, Trauma = 0.4f, HitStop = 0.06f, Punch = -4f, Flash = 0.4f, World = true };
                case HlEv.ShieldUp:
                    return new Cue { Sound = Sfx.ShieldUp, Volume = 0.55f, Pitch = 1f, World = true };
                case HlEv.BulwarkTell:
                    return new Cue { Sound = Sfx.BashWind, Volume = TellLoud.Bash, Pitch = 1f, Trauma = 0.04f, World = true };
                case HlEv.BulwarkBash:
                    if (ShoulderCue.IsShoulder(e))   // GDD-D147 (7): the Juggernaut's bash, heavier and lower than a Bulwark's, still under the slam
                        return new Cue { Sound = Sfx.BulwarkBash, Volume = 1f, Pitch = 0.7f, Burst = Burst.DustRing, Count = 30, Trauma = e.B == 1 ? 0.45f : 0.2f, Punch = e.B == 1 ? -2f : 0f, World = true, Stop = Sfx.BashWind };
                    return new Cue { Sound = Sfx.BulwarkBash, Volume = 0.9f, Pitch = 1f, Burst = Burst.DustRing, Count = 14, Trauma = e.B == 1 ? 0.35f : 0.15f, World = true };
                case HlEv.BossPhase:
                    return e.B >= 2 ? new Cue { Sound = Sfx.BossPhase, Volume = 1f, Pitch = 1f, Burst = Burst.Steam, Count = 24, Trauma = 0.45f, Flash = 0.35f, Punch = 4f, World = true } : default;
                case HlEv.BossTell:
                    if (e.B == 7)   // GDD-D147 (7): the shoulder drop's growl over its 0.7 s tell, steam off the shoulder, no shake (the ring is the read); V 0 is the cancel: it only cuts the growl
                        return e.V > 0f ? new Cue { Sound = Sfx.BashWind, Volume = TellLoud.Bash, Pitch = ShoulderCue.TellPitch, Burst = Burst.Steam, Count = 6, World = true }
                                        : new Cue { Stop = Sfx.BashWind };
                    return e.B == 1 ? new Cue { Sound = Sfx.Charge, Volume = 0.8f, Pitch = 0.6f, World = true }
                         : e.B == 2 ? new Cue { Sound = Sfx.BossSlamTell, Volume = 0.9f, Pitch = 1f, Trauma = 0.12f, World = true }
                         : e.B == 4 ? new Cue { Sound = Sfx.BossRoar, Volume = 1f, Pitch = 0.75f, Burst = Burst.RedFlare, Count = 4, Trauma = 0.3f, Punch = 3f, World = true }   // kr0 2026-11-18: the quake ring's rear-up, lower than the swarm roar
                         : e.B == 5 ? new Cue { Sound = Sfx.BossSlamTell, Volume = 0.95f, Pitch = 0.8f, Burst = Burst.DustRing, Count = 14, Trauma = 0.1f, World = true }   // kr0 2026-11-18: the leap's crouch
                         : new Cue { Sound = Sfx.BossRoar, Volume = 1f, Pitch = 1f, Burst = Burst.RedFlare, Count = 3, Trauma = 0.35f, Punch = 3f, World = true };
                case HlEv.BossSlam:
                    return new Cue { Sound = Sfx.BossSlam, Volume = 1f, Pitch = 1f, Burst = Burst.DustRing, Count = 60, Trauma = 0.7f, HitStop = 0.08f, Punch = -6f, Flash = 0.5f, World = true };
                case HlEv.BossWeak:
                    return new Cue { Sound = Sfx.BossWeak, Volume = 0.8f, Pitch = 1f, Burst = Burst.Sparks, Count = 20, World = true };
                case HlEv.BossCall:
                    return new Cue { Sound = Sfx.BossRoar, Volume = 0.7f, Pitch = 1.3f, Burst = Burst.DustRing, Count = 16, Trauma = 0.2f, World = true };
                case HlEv.BossDown:   // Count 60 (was 120, GDD-D221 review 2026-11-30): so the called units' pops read past the collapse
                    return new Cue { Sound = Sfx.BossDown, Volume = 1f, Pitch = 1f, Burst = Burst.Kill, Count = 60, Trauma = 0.9f, HitStop = 0.08f, Punch = -8f, Flash = 0.8f, World = true };
                // co-op revive (workstream G): the down mech reboots beside its payer, a moment on both screens (a rising reboot into a
                // chord, a column of sparks, a small shake); a short wallet is one quiet falling blip, a note, never an alarm
                case HlEv.Revived:
                    return new Cue { Sound = Sfx.ReviveUp, Volume = 0.95f, Pitch = 1f, Burst = Burst.Sparks, Count = 36, Trauma = 0.15f, World = true };
                case HlEv.ReviveShort:
                    return new Cue { Sound = Sfx.ReviveShort, Volume = 0.45f, Pitch = 1f, Gap = 0.5f };
                // GDD-D137 Crackdown tier up (kr0 2026-11-20, "a little juice"): a short siren sting, close and 2D, the city bed's far siren pitched up so it
                // is the State answering, not traffic; higher tiers a touch higher. No shake or flash here: the HUD strip pulses and the top edge glows.
                case HlEv.CrackdownTier:
                    return new Cue { Sound = Sfx.FarSiren, Volume = CrackSting.Volume, Pitch = CrackSting.Pitch(e.A), Gap = CrackSting.Gap };
                default: return default;
            }
        }
    }
}
