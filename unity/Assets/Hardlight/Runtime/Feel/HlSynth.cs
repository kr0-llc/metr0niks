using System;
using UnityEngine;
using Metr0niks.Core;

namespace Hardlight.Runtime.Feel
{
    // Every Hardlight sound, synthesised once at start (no asset files, no packages): noise bursts, filtered
    // thumps, metal partials, a creak from a slowly bent saw tone. Mono 44.1 kHz. Deterministic (fixed seed).
    public static class HlSynth
    {
        public const int Rate = 44100;
        static uint seed = 0x9E3779B9u;
        static float Noise() { seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5; return (seed & 0xffffff) / 8388608f - 1f; }

        /// Every clip. skipLazy leaves the Lazy ones null (HlAudio builds them one a frame after boot, or on first use): the boot path stays as it was.
        public static AudioClip[] BuildAll(bool skipLazy = false)
        {
            seed = 0x9E3779B9u;
            var n = Enum.GetValues(typeof(Sfx)).Length;
            var clips = new AudioClip[n];
            for (int i = 1; i < n; i++) { if (skipLazy && IsLazy((Sfx)i)) continue; clips[i] = Make((Sfx)i); }
            return clips;
        }

        /// The Juggernaut throw sounds (GDD-D111) are built after boot: six clips, about 4 s of samples, kept out of the boot-to-title time.
        public static bool IsLazy(Sfx s) => s >= Sfx.GrabServo;

        /// One lazy clip from its own seed (the order of building never changes a sound).
        public static AudioClip BuildLazy(Sfx s)
        {
            uint keep = seed; seed = 0x7A5C0DE0u ^ ((uint)s * 2654435761u);
            var c = Make(s); seed = keep; return c;
        }

        public static AudioClip Build(Sfx s) => Make(s);

        // The crew Flag (GDD-D91, FlagView plays it; not an Sfx so the cue table stays as it is). A radio call, nothing like Ping's
        // sonar (PingCast rings 0.5 s at 1320/1980 Hz, a rising fifth, and sweeps up): two short hollow blips falling a minor third,
        // F#5 then D#5, each with a squelch click, and a breath of radio hiss after; 0.19 s in all. FlagOff, my own flag taken back:
        // one lower blip.
        public const float FlagNoteA = 740f, FlagNoteB = 622f;
        public static AudioClip FlagChirp()
        {
            uint keep = seed; seed = 0xF1A6C0DEu;
            var d = Mix(Blip(0f, FlagNoteA), Blip(0.065f, FlagNoteB), Squelch(0.12f, 0.07f));
            seed = keep;
            Normalise(d, 0.9f);
            var clip = AudioClip.Create("hl flag chirp", d.Length, 1, Rate, false); clip.SetData(d, 0);
            return clip;
        }

        // P2 (DP-2): the low-armour heartbeat, not an Sfx (HlHud plays it on its own voice, so the cue table stays as it is). A low lub and a
        // softer dub 0.22 s later, both under 70 Hz with a dull click: felt more than heard, under the fight; 0.5 s in all.
        public const float HeartGap = 0.22f;
        public static AudioClip Heartbeat()
        {
            uint keep = seed; seed = 0x4EA27B3Au;
            var lub = Thump(0.16f, 52f, 1f, 0.25f, 400f); var dub = Thump(0.14f, 46f, 0.7f, 0.2f, 400f);
            seed = keep;
            int off = (int)(HeartGap * Rate);
            var d = new float[Mathf.Max(lub.Length, off + dub.Length) + Rate / 10];
            for (int i = 0; i < lub.Length; i++) d[i] += lub[i];
            for (int i = 0; i < dub.Length; i++) d[off + i] += dub[i];
            Normalise(d, 0.9f);
            var clip = AudioClip.Create("hl heartbeat", d.Length, 1, Rate, false); clip.SetData(d, 0);
            return clip;
        }

        public static AudioClip FlagOff()
        {
            uint keep = seed; seed = 0xF1A60FFu;
            var d = Blip(0f, FlagNoteB * 0.75f);
            seed = keep;
            Normalise(d, 0.8f);
            var clip = AudioClip.Create("hl flag off", d.Length, 1, Rate, false); clip.SetData(d, 0);
            return clip;
        }

        // The stun crackle (GDD-D159; StunFx plays it on HlEv.Stagger; not an Sfx: the cue table holds 127 of the RateGate's 128 slots).
        // A State machine shorting out: a bright zap onset (a falling sweep), a sputtering arc (a thin, chopped 118 Hz buzz) and sparse high
        // spark ticks thinning out; StunLen in all. Nothing like the Blackout's static (BlackoutZap) or a sniper crack.
        public const float StunLen = 0.42f;
        public static AudioClip StunCrackle()
        {
            uint keep = seed; seed = 0x57A11EDu;
            var d = Mix(Sweep(0.07f, 2600f, 700f, 0.45f, true), Arc(StunLen, 118f, 0.6f), SparkTicks(StunLen, 0.7f));
            seed = keep;
            Normalise(d, 0.9f);
            var clip = AudioClip.Create("hl stun crackle", d.Length, 1, Rate, false); clip.SetData(d, 0);
            return clip;
        }

        // The mag-winch reel's voices (GDD-D168, D170; ItemFx plays them; not Sfx: the cue table holds 127 of the RateGate's 128 slots).
        // Clutch: a dry pawl tick on the press. Reel: a steel clank, a body thump and a ratchet run (a pulse); ReelFinal: heavier and longer,
        // and its lock clack (LockClack) lands when the yank ends. Arrive: the dull thump of a pulled enemy landing. The six release reasons each sound different (GF-10):
        // Spent winds the slack in and clicks, Timeout is a slack sag and a dying magnet hum, Gone whips free, Snap twangs, Off is a soft
        // magnet click, DrumLock a heavy clunk. Seeded, so the same voice is the same clip every build.
        public static AudioClip Winch(WinchCues.Voice v)
        {
            uint keep = seed; seed = 0x3C4A11u + (uint)v * 7919u;
            float[] d;
            switch (v)
            {
                case WinchCues.Voice.Clutch: d = Mix(Metal(0.05f, 1700f, 0.35f), Thump(0.05f, 320f, 0.25f, 0.7f, 6000f)); break;
                case WinchCues.Voice.Reel: d = Mix(Metal(0.22f, 430f, 0.6f), Thump(0.18f, 95f, 0.8f, 0.8f, 3000f), Ratchet(0.24f, 34f, 60f, 0.45f)); break;
                case WinchCues.Voice.ReelFinal: d = Mix(Metal(0.36f, 300f, 0.7f), Thump(0.34f, 62f, 1f, 0.9f, 2500f), Ratchet(0.34f, 30f, 72f, 0.5f)); break;   // its lock clack is LockClack, timed to the yank's end (ItemFx, R-7)
                case WinchCues.Voice.Arrive: d = Mix(Thump(0.22f, 72f, 0.9f, 0.6f, 1500f), NoiseBurst(0.2f, 0.25f, 1200f, 6f)); break;
                case WinchCues.Voice.Spent: d = Mix(Ratchet(0.3f, 70f, 22f, 0.45f), Late(Metal(0.08f, 1100f, 0.45f), 0.28f)); break;
                case WinchCues.Voice.Timeout: d = Mix(Sweep(0.5f, 220f, 70f, 0.35f, true), NoiseBurst(0.5f, 0.2f, 900f, 3f)); break;
                case WinchCues.Voice.Gone: d = Mix(NoiseBurst(0.2f, 0.6f, 5000f, 7f), Late(Thump(0.05f, 900f, 0.3f, 1f, 8000f), 0.12f)); break;
                case WinchCues.Voice.Snap: d = Mix(Twang(0.7f, 190f, 0.6f), Metal(0.3f, 520f, 0.45f), NoiseBurst(0.08f, 0.5f, 7000f, 10f)); break;
                case WinchCues.Voice.Off: d = Tone(0.12f, 140f, 0.5f, 30f); break;
                case WinchCues.Voice.LockClack: d = Mix(Metal(0.1f, 950f, 0.5f), Thump(0.06f, 180f, 0.3f, 0.8f, 6000f)); break;
                case WinchCues.Voice.DrumLock: d = Mix(Thump(0.32f, 55f, 1f, 1f, 1800f), Metal(0.26f, 260f, 0.75f), Late(Metal(0.06f, 1500f, 0.3f), 0.02f)); break;
                default: d = Buf(0.05f); break;
            }
            seed = keep;
            Normalise(d, 0.9f);
            var clip = AudioClip.Create("hl winch " + v, d.Length, 1, Rate, false); clip.SetData(d, 0);
            return clip;
        }

        // a ratchet run: pawl clicks (a bright tick and a little ring) at a rate sliding from hz0 to hz1 clicks a second
        static float[] Ratchet(float len, float hz0, float hz1, float amp)
        {
            var d = Buf(len); float ph = 1f, ring = 0f, rp = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float k = i / (float)d.Length;
                ph += Mathf.Lerp(hz0, hz1, k) / Rate;
                if (ph >= 1f) { ph -= 1f; ring = 1f; }
                ring *= 0.9965f; rp += 2 * Mathf.PI * 2300f / Rate;
                d[i] = amp * ring * (Mathf.Sin(rp) * 0.7f + Noise() * 0.3f) * (1f - 0.5f * k);
            }
            return d;
        }

        // a plucked steel cable: a falling, wobbling tone with a bright second partial, fading
        static float[] Twang(float len, float f, float amp)
        {
            var d = Buf(len); double ph = 0, ph2 = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate, k = t / len;
                float fr = f * (1.25f - 0.25f * k) * (1f + 0.02f * Mathf.Sin(t * 38f));
                ph += 2 * Math.PI * fr / Rate; ph2 += 2 * Math.PI * fr * 2.01f / Rate;
                d[i] = amp * ((float)Math.Sin(ph) + 0.45f * (float)Math.Sin(ph2)) * Mathf.Exp(-k * 4f) * Mathf.Clamp01(t * 3000f);
            }
            return d;
        }

        // an electric arc: a square buzz plus noise, differenced (a thin, crackly high-pass), gated on and off every ~6 ms so it sputters, fading out
        static float[] Arc(float len, float f, float amp)
        {
            var d = Buf(len); float gate = 1f, prev = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate, k = t / len;
                if ((i & 255) == 0) gate = Noise() > -0.3f ? 1f : 0.12f;
                float v = (Mathf.Sin(2 * Mathf.PI * f * t) >= 0f ? 1f : -1f) * 0.6f + 0.5f * Noise();
                float hp = v - prev; prev = v;
                d[i] = amp * hp * gate * Mathf.Exp(-k * 3f) * Mathf.Clamp01(t * 600f);
            }
            return d;
        }

        // spark ticks: sub-millisecond clicks, dense at the onset and thinning out
        static float[] SparkTicks(float len, float amp)
        {
            var d = Buf(len); float v = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float k = i / (float)d.Length;
                if (Noise() > 0.9985f - 0.004f * (1 - k) * (1 - k)) v = Noise();
                v *= 0.96f;
                d[i] = amp * v * (1 - k);
            }
            return d;
        }

        // one 60 ms blip from start: sine with a third harmonic (a hollow, whistled tone), a fast attack and decay, a 5 ms click on the onset
        static float[] Blip(float start, float f)
        {
            var d = Buf(start + 0.07f); float lp = 0, a = Lp(3500f);
            for (int i = (int)(start * Rate); i < d.Length; i++)
            {
                float u = i / (float)Rate - start;
                float v = Mathf.Sin(2 * Mathf.PI * f * u) + 0.32f * Mathf.Sin(6 * Mathf.PI * f * u);
                float env = Mathf.Clamp01(u * 900f) * Mathf.Exp(-u * 38f) * Mathf.Clamp01((0.068f - u) * 200f);
                lp += a * (Noise() - lp);
                d[i] = 0.5f * v * env + 0.35f * lp * Mathf.Exp(-u * 600f);
            }
            return d;
        }

        // a short band of radio hiss (noise between two lowpasses), the "over" after the call
        static float[] Squelch(float start, float len)
        {
            var d = Buf(start + len); float lo = 0, hi = 0, al = Lp(1400f), ah = Lp(4200f);
            for (int i = (int)(start * Rate); i < d.Length; i++)
            {
                float u = (i / (float)Rate - start) / len, n = Noise();
                lo += al * (n - lo); hi += ah * (n - hi);
                d[i] = 0.16f * (hi - lo) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(u));
            }
            return d;
        }

        static AudioClip Make(Sfx s)
        {
            float[] d;
            switch (s)
            {
                case Sfx.Minigun: d = Thump(0.07f, 140f, 0.9f, 0.55f, 9000f); break;
                case Sfx.Impact: d = Mix(Thump(0.09f, 220f, 0.5f, 0.6f, 5000f), Metal(0.08f, 1800f, 0.25f)); break;
                case Sfx.Ping: d = Tone(0.15f, 1600f, 0.4f, 30f); break;
                case Sfx.Kill: d = Mix(Thump(0.45f, 70f, 1f, 0.8f, 2500f), Metal(0.35f, 900f, 0.4f), NoiseBurst(0.5f, 0.6f, 1800f, 6f)); break;
                case Sfx.DroneZap: d = Sweep(0.18f, 1900f, 380f, 0.5f, true); break;
                case Sfx.Land: d = Mix(Thump(0.35f, 55f, 1f, 0.4f, 900f), NoiseBurst(0.4f, 0.4f, 700f, 7f)); break;
                case Sfx.Tell: d = Sweep(0.5f, 300f, 900f, 0.45f, true); break;
                case Sfx.Charge: d = Mix(Sweep(0.8f, 60f, 110f, 0.7f, true), NoiseBurst(0.8f, 0.3f, 500f, 2f)); break;
                case Sfx.Whoosh: d = NoiseBurst(0.45f, 0.7f, 1400f, 3f, true); break;
                case Sfx.Crunch: d = Mix(Thump(0.5f, 60f, 1f, 0.9f, 1500f), NoiseBurst(0.55f, 0.8f, 3000f, 5f), Metal(0.3f, 500f, 0.3f)); break;
                case Sfx.Clang: d = Mix(Metal(0.4f, 700f, 0.7f), Thump(0.15f, 120f, 0.6f, 0.5f, 2500f)); break;
                case Sfx.MechDown: d = Mix(Thump(1.6f, 38f, 1f, 0.6f, 600f), NoiseBurst(1.8f, 0.8f, 1200f, 1.6f), Metal(1.2f, 300f, 0.4f)); break;
                case Sfx.Perfect: d = Mix(Thump(0.55f, 48f, 1f, 1f, 1800f), NoiseBurst(0.3f, 0.6f, 4000f, 12f), Chord(0.7f, new[] { 784f, 988f, 1175f, 1568f }, 0.38f)); break;
                case Sfx.Good: d = Mix(Thump(0.4f, 60f, 0.9f, 0.8f, 1600f), Chord(0.4f, new[] { 659f, 988f }, 0.3f)); break;
                case Sfx.Miss: d = Thump(0.3f, 90f, 0.6f, 0.3f, 700f); break;
                case Sfx.RingHum: d = Sweep(1.0f, 180f, 520f, 0.35f, false); break;
                case Sfx.Denied: d = Mix(Tone(0.09f, 140f, 0.5f, 18f, true), Tone(0.18f, 110f, 0.4f, 12f, true)); break;
                case Sfx.Combo: d = Chord(0.25f, new[] { 1046f, 1568f }, 0.45f); break;
                case Sfx.Overheat: d = Mix(NoiseBurst(0.9f, 0.6f, 6000f, 2f), Sweep(0.4f, 900f, 300f, 0.3f, true)); break;
                case Sfx.Cooled: d = Tone(0.08f, 1200f, 0.3f, 40f); break;
                case Sfx.Dash: d = Mix(NoiseBurst(0.35f, 0.7f, 2400f, 5f, true), Thump(0.2f, 80f, 0.5f, 0.5f, 900f)); break;
                case Sfx.Jet: d = NoiseBurst(0.7f, 0.65f, 3200f, 2.5f, true); break;
                case Sfx.Crack: d = Mix(NoiseBurst(0.12f, 0.9f, 7000f, 26f), Thump(0.12f, 160f, 0.4f, 0.4f, 3000f)); break;
                case Sfx.Crumble: d = Mix(NoiseBurst(1.1f, 0.8f, 1600f, 2.6f), Grains(1.1f, 0.5f), Thump(0.5f, 50f, 0.9f, 0.6f, 900f)); break;
                case Sfx.Creak: d = Creak(0.9f); break;
                case Sfx.Boom: d = Mix(Thump(1.8f, 32f, 1f, 0.5f, 500f), NoiseBurst(1.9f, 0.85f, 900f, 1.4f), Grains(1.6f, 0.4f)); break;
                case Sfx.Scrap: d = Chord(0.12f, new[] { 1760f, 2637f }, 0.35f); break;
                case Sfx.WaveHorn: d = Mix(Horn(0.45f, 392f, 0f), Horn(0.6f, 311f, 0.45f)); break;
                case Sfx.WaveClear: d = Chord(0.9f, new[] { 523f, 659f, 784f, 1046f }, 0.3f); break;
                case Sfx.Mark: d = Mix(Tone(0.1f, 1400f, 0.35f, 25f), Tone(0.22f, 1050f, 0.3f, 18f)); break;
                case Sfx.Extract: d = Chord(1.8f, new[] { 392f, 523f, 659f, 784f, 1046f }, 0.28f); break;
                case Sfx.Lost: d = Mix(Sweep(1.8f, 220f, 70f, 0.5f, true), NoiseBurst(1.8f, 0.3f, 600f, 1.5f)); break;
                case Sfx.DroneCharge: d = Mix(Sweep(0.45f, 420f, 1500f, 0.45f, false), Tone(0.06f, 1900f, 0.25f, 30f)); break;
                case Sfx.Repair: d = Mix(Chord(0.6f, new[] { 523f, 784f, 1046f }, 0.32f), NoiseBurst(0.3f, 0.15f, 5000f, 6f)); break;
                case Sfx.BrownoutCast: d = Mix(Sweep(0.8f, 520f, 60f, 0.6f, true), NoiseBurst(0.8f, 0.45f, 2200f, 2.5f), Thump(0.6f, 42f, 1f, 0.3f, 600f)); break;
                case Sfx.MarkCast: d = Mix(Metal(0.55f, 430f, 0.6f), NoiseBurst(0.12f, 0.9f, 7000f, 25f), Thump(0.35f, 70f, 0.9f, 0.4f, 1200f), Tone(0.1f, 1900f, 0.3f, 30f)); break;
                case Sfx.MarkHum: d = LoopHum(1.2f); break;
                case Sfx.BwTick: d = Tone(0.05f, 2200f, 0.4f, 60f); break;
                case Sfx.PowerBuzz: d = Mix(Tone(0.14f, 95f, 0.6f, 6f, true), Tone(0.14f, 101f, 0.4f, 6f, true)); break;
                case Sfx.NetIn: d = Mix(NoiseBurst(0.35f, 0.6f, 900f, 3f, true), Sweep(0.35f, 150f, 700f, 0.3f, false)); break;
                case Sfx.NetOut: d = Mix(NoiseBurst(0.3f, 0.6f, 1800f, 5f), Sweep(0.3f, 700f, 160f, 0.3f, true)); break;
                case Sfx.UiClick: d = Mix(Tone(0.05f, 1200f, 0.4f, 70f), Thump(0.06f, 200f, 0.5f, 0.3f, 3000f)); break;
                case Sfx.TipChime: d = Mix(Tone(0.28f, 880f, 0.22f, 9f), Tone(0.34f, 1319f, 0.16f, 8f)); break;
                case Sfx.UiConfirm: d = Chord(0.22f, new[] { 784f, 1175f }, 0.4f); break;
                case Sfx.UiHover: d = Tone(0.03f, 1800f, 0.2f, 120f); break;
                case Sfx.PodTake: d = Mix(Chord(0.4f, new[] { 659f, 880f, 1319f }, 0.35f), Thump(0.12f, 120f, 0.5f, 0.2f, 2500f)); break;
                case Sfx.PodWarn: d = Mix(Tone(0.07f, 1480f, 0.45f, 38f), Thump(0.05f, 180f, 0.4f, 0.25f, 2500f)); break;
                case Sfx.PodLost: d = Mix(Sweep(0.5f, 900f, 120f, 0.4f, true), NoiseBurst(0.5f, 0.35f, 4500f, 7f)); break;
                // juice pass 2. Air dash: a thin rising jet hiss and a bright sweep (the ground dash is a low thud). Blinded enemy:
                // crackle falling to a dead tone. Far siren: a two-tone wail through a lowpass with a slap echo.
                case Sfx.AirDash: d = Mix(NoiseBurst(0.42f, 0.8f, 7500f, 3f, true), Sweep(0.34f, 520f, 2300f, 0.35f, true), Tone(0.08f, 3100f, 0.2f, 40f)); break;
                case Sfx.BlackoutZap: d = Mix(Grains(0.35f, 0.9f), NoiseBurst(0.18f, 0.5f, 6000f, 14f), Sweep(0.3f, 900f, 90f, 0.3f, true)); break;
                case Sfx.FarSiren: d = Siren(2.8f); break;
                // Netsight hand. Ping: a sonar chirp that rings out. Decoy: a rising hologram shimmer. Supply: a low call-in thump with a bright chord.
                case Sfx.PingCast: d = Mix(Tone(0.5f, 1320f, 0.5f, 5f), Tone(0.5f, 1980f, 0.25f, 6f), Sweep(0.35f, 700f, 1900f, 0.3f, false)); break;
                case Sfx.DecoyCast: d = Mix(Sweep(0.5f, 300f, 1200f, 0.4f, false), Grains(0.45f, 0.5f), Tone(0.12f, 2400f, 0.2f, 30f)); break;
                case Sfx.SupplyCast: d = Mix(Thump(0.5f, 55f, 1f, 0.35f, 500f), Chord(0.5f, new[] { 523f, 784f, 1046f }, 0.28f), NoiseBurst(0.2f, 0.3f, 3500f, 8f)); break;
                // Pack A (plan A2). Rail: a hard crack and a falling whine. Plasma: a short buzz (14 a second, so keep it small).
                // Mortar: a thump and a hiss going up; the landing is a deep boom. Vent: a long cold hiss. Winch: a metal clank and a
                // rising whirr; the tear is a low groan and a crack. Nanite: two soft chimes. Crate pick-up: a bright chord. The crate landing, the ready ping and the denial reuse Land, Ping and Denied.
                case Sfx.RailShot: d = Mix(Thump(0.35f, 60f, 1f, 0.9f, 7000f), Sweep(0.25f, 3400f, 300f, 0.55f, true), NoiseBurst(0.12f, 0.5f, 9000f, 18f)); break;
                case Sfx.PlasmaBeam: d = Mix(Tone(0.06f, 520f, 0.35f, 28f, true), NoiseBurst(0.06f, 0.4f, 8000f, 20f)); break;
                case Sfx.MortarLaunch: d = Mix(Thump(0.5f, 70f, 1f, 0.7f, 1500f), NoiseBurst(0.4f, 0.55f, 2200f, 6f), Sweep(0.35f, 180f, 640f, 0.25f, true)); break;
                case Sfx.MortarBoom: d = Mix(Thump(1.2f, 38f, 1f, 0.7f, 800f), NoiseBurst(1.1f, 0.8f, 1400f, 3f), Grains(0.9f, 0.4f)); break;
                case Sfx.VentBlast: d = Mix(NoiseBurst(0.7f, 0.9f, 9000f, 3.5f), Sweep(0.5f, 2600f, 600f, 0.3f, true), Tone(0.1f, 1800f, 0.2f, 20f)); break;
                case Sfx.WinchFire: d = Mix(Metal(0.18f, 700f, 0.5f), Sweep(0.25f, 300f, 1200f, 0.3f, false), Thump(0.12f, 120f, 0.6f, 0.7f, 3000f)); break;
                case Sfx.WinchTear: d = Mix(Thump(0.9f, 45f, 1f, 0.8f, 1200f), Creak(0.7f), NoiseBurst(0.7f, 0.7f, 2500f, 4f)); break;
                case Sfx.NaniteTick: d = Mix(Tone(0.12f, 1900f, 0.3f, 25f), Tone(0.1f, 2400f, 0.2f, 30f)); break;
                case Sfx.CratePick: d = Mix(Chord(0.5f, new[] { 659f, 988f, 1318f }, 0.35f), Sweep(0.2f, 600f, 1800f, 0.2f, false)); break;
                // The roster. Sniper: a rising whine for the laser, a sharp ping at the lock, a cracking shot. Tick: a metal clamp on, a clatter off.
                // Bulwark: a clang on the shield, a shattering break, a rising clank when it returns, a heavy thud for the bash. Boss: an alarm drop at
                // a new phase, a low roar, a groan rising for the slam tell, a huge boom for the slam, a shimmering chord for the weak point, a long fall.
                // the laser tone ends where the lock begins: SniperWind - SniperLockAt = 1.0 s (1.15 s before GDD-D118's 0.5 s lock; the length now reads the constants) (cut early by a cancelled tell)
                case Sfx.SniperLaser: d = Mix(Sweep(Hardlight.Sim.HlRoster.SniperWind - Hardlight.Sim.HlRoster.SniperLockAt, 700f, 2300f, 0.26f, false), Tone(Hardlight.Sim.HlRoster.SniperWind - Hardlight.Sim.HlRoster.SniperLockAt, 90f, 0.2f, 1.5f)); break;
                // the lock: a held, flat double tone (2600 + 3300 Hz, square edge) with a hard click, 0.35 s = the lock window; nothing else in the game sustains this high and flat
                // GDD-D118: the lock is a short rising tone (a chirp up the last 0.22 s, then a held top note), not two flat beeps
                case Sfx.SniperLock: d = Mix(Sweep(0.22f, 1500f, 3400f, 0.5f, false), Late(Mix(Tone(0.2f, 3400f, 0.45f, 3f, true), Tone(0.2f, 4300f, 0.25f, 3f)), 0.22f), NoiseBurst(0.03f, 0.5f, 8000f, 40f)); break;
                // the ram wind-up: a low growl swelling in pitch over the 0.5 s tell with a metal scrape; the Bulwark's: a slow grinding clank rising over 0.55 s; the dark laser: a short fall
                case Sfx.RamWindup: d = Mix(Sweep(0.5f, 55f, 170f, 0.85f, false), NoiseBurst(0.5f, 0.55f, 900f, 1f, true), Metal(0.35f, 260f, 0.4f)); break;
                case Sfx.BashWind: d = Mix(Sweep(0.55f, 90f, 220f, 0.7f, false), Metal(0.5f, 210f, 0.55f), Thump(0.12f, 70f, 0.6f, 0.7f, 1200f)); break;
                case Sfx.SniperDrop: d = Sweep(0.18f, 1900f, 400f, 0.45f, true); break;
                case Sfx.SniperCrack: d = Mix(NoiseBurst(0.25f, 1f, 9000f, 14f), Thump(0.5f, 50f, 1f, 1f, 6000f), Sweep(0.18f, 5000f, 300f, 0.5f, true)); break;
                case Sfx.TickLatch: d = Mix(Metal(0.12f, 1900f, 0.5f), Tone(0.05f, 900f, 0.4f, 40f, true)); break;
                case Sfx.TickShake: d = Mix(Metal(0.2f, 1100f, 0.4f), NoiseBurst(0.18f, 0.4f, 4000f, 8f)); break;
                case Sfx.ShieldBlock: d = Mix(Metal(0.35f, 520f, 0.7f), Thump(0.1f, 160f, 0.5f, 0.5f, 3000f)); break;
                case Sfx.ShieldBreak: d = Mix(NoiseBurst(0.7f, 0.9f, 6000f, 5f), Metal(0.6f, 340f, 0.8f), Thump(0.5f, 70f, 1f, 0.8f, 2500f)); break;
                case Sfx.ShieldUp: d = Mix(Sweep(0.3f, 200f, 700f, 0.3f, false), Metal(0.25f, 800f, 0.4f)); break;
                case Sfx.BulwarkBash: d = Mix(Thump(0.5f, 55f, 1f, 0.9f, 1800f), NoiseBurst(0.3f, 0.6f, 2200f, 6f), Metal(0.2f, 300f, 0.3f)); break;
                case Sfx.BossPhase: d = Mix(Sweep(0.8f, 140f, 60f, 0.7f, true), Chord(0.7f, new[] { 220f, 233f, 330f }, 0.3f), NoiseBurst(0.6f, 0.4f, 1500f, 3f)); break;
                case Sfx.BossRoar: d = Mix(Sweep(1.2f, 90f, 45f, 0.8f, true), NoiseBurst(1.2f, 0.7f, 900f, 2f, true)); break;
                case Sfx.BossSlamTell: d = Mix(Sweep(1.2f, 70f, 190f, 0.6f, true), Creak(1.0f)); break;
                case Sfx.BossSlam: d = Mix(Thump(1.4f, 36f, 1f, 1f, 1000f), NoiseBurst(1.2f, 0.9f, 1400f, 3f), Grains(1.0f, 0.5f), Metal(0.6f, 200f, 0.4f)); break;
                case Sfx.BossWeak: d = Mix(Chord(0.8f, new[] { 880f, 1318f, 1760f }, 0.35f), Sweep(0.4f, 400f, 2000f, 0.25f, false)); break;
                case Sfx.TickBeep: d = Mix(Tone(0.07f, 2200f, 0.5f, 30f), Tone(0.07f, 1100f, 0.25f, 30f)); break;
                case Sfx.TickBoom: d = Mix(Thump(0.35f, 80f, 0.9f, 0.8f, 2500f), NoiseBurst(0.22f, 0.7f, 5000f, 9f), Metal(0.25f, 900f, 0.3f)); break;
                case Sfx.SniperLeap: d = Mix(Sweep(0.35f, 180f, 700f, 0.4f, false), NoiseBurst(0.3f, 0.35f, 2500f, 8f), Thump(0.1f, 90f, 0.5f, 0.6f, 1500f)); break;
                case Sfx.SniperLand: d = Mix(Thump(0.3f, 60f, 0.9f, 0.8f, 1400f), NoiseBurst(0.18f, 0.5f, 1800f, 12f), Metal(0.15f, 420f, 0.3f)); break;
                case Sfx.BossDown: d = Mix(Thump(2.2f, 32f, 1f, 1f, 800f), NoiseBurst(2.0f, 0.8f, 1200f, 1.5f), Grains(1.6f, 0.6f), Chord(1.0f, new[] { 196f, 147f }, 0.3f)); break;
                // Blackout: a descending groan with a click; a whine falling from 1900 to 220 Hz (the view plays it at the pitch that fits the fall); a rising two-note blip; a low two-tone drone that does not resolve
                case Sfx.OffDown: d = Mix(Sweep(0.35f, 700f, 120f, 0.45f, true), Tone(0.04f, 1500f, 0.3f, 60f, true)); break;
                case Sfx.FallWhine: d = Sweep(1.4f, 1900f, 220f, 0.4f, false); break;
                case Sfx.Reboot: d = Mix(Tone(0.06f, 1200f, 0.4f, 40f), Tone(0.1f, 1800f, 0.4f, 30f), NoiseBurst(0.05f, 0.25f, 6000f, 20f)); break;
                case Sfx.BossResist: d = Mix(Tone(0.8f, 82f, 0.7f, 2.2f, true), Tone(0.8f, 87f, 0.5f, 2.2f, true), Thump(0.35f, 60f, 0.8f, 0.4f, 900f)); break;
                // the extraction point (GDD-D101). Beacon: a rising swell into an open fifth with a high glint, a call across the district.
                // Hold tick: a small click-blip (HoldPitch climbs it). Let go: a short falling note. Activation: a deep thud and a dust hiss that
                // run into the boss sting, a brass stab a semitone apart (alarm, not reward) 0.18 s after the hit. Charge up: a rising sweep.
                // Drone: a seamless 2 s loop (110 Hz with a 0.5 Hz beat, a fifth above, a 2 Hz throb) that HlFeel pitches with the percent.
                // Stutter: three hollow blips falling, a record skipping. 100%: a wide major chord over a lift and a soft thump.
                case Sfx.BeaconUp: d = Mix(Sweep(0.9f, 180f, 360f, 0.35f, false), Chord(1.3f, new[] { 392f, 587f, 784f }, 0.3f), Tone(0.5f, 1568f, 0.15f, 5f)); break;
                case Sfx.HoldTick: d = Mix(Tone(0.06f, 880f, 0.4f, 45f), Thump(0.05f, 200f, 0.3f, 0.2f, 3000f)); break;
                case Sfx.HoldLost: d = Sweep(0.18f, 660f, 330f, 0.35f, true); break;
                case Sfx.ActivateThud: d = Mix(Thump(1.0f, 34f, 1f, 0.9f, 900f), NoiseBurst(0.6f, 0.6f, 1200f, 4f), Horn(0.9f, 233f, 0.18f), Horn(0.9f, 247f, 0.18f), Horn(0.9f, 349f, 0.18f)); break;
                case Sfx.ChargeUp: d = Mix(Sweep(0.7f, 110f, 330f, 0.45f, false), NoiseBurst(0.5f, 0.35f, 2500f, 4f, true)); break;
                case Sfx.ChargeDrone: d = DroneLoop(2f); break;
                case Sfx.ChargeStutter: d = Mix(Blip(0f, 330f), Blip(0.09f, 277f), Blip(0.18f, 220f)); break;
                case Sfx.ChargeChord: d = Mix(Chord(1.6f, new[] { 262f, 392f, 523f, 659f, 784f }, 0.32f), Sweep(0.5f, 400f, 1600f, 0.2f, false), Thump(0.4f, 50f, 0.8f, 0.4f, 1200f)); break;
                // co-op (workstream G). Tandem: the partner's Perfect note (TandemCues.NoteA, the root of the Perfect chord) answered a fifth up
                // (NoteB) TandemCues.NoteGap later, a bright struck note each over a deep thump, with a brass edge on the answer so it cuts through
                // the fight like a warning does. Revive: a stand-up thud, three rising blips (a machine booting) and a major chord.
                // Short wallet: two quiet falling blips.
                case Sfx.Tandem: d = Mix(Thump(0.6f, 44f, 1f, 1f, 2000f), NoiseBurst(0.3f, 0.55f, 4500f, 12f), Note(0f, TandemCues.NoteA, 0.5f, 0.5f),
                                         Note(TandemCues.NoteGap, TandemCues.NoteB, 0.8f, 0.6f), Horn(0.4f, TandemCues.NoteB * 0.5f, TandemCues.NoteGap)); break;
                case Sfx.ReviveUp: d = Mix(Thump(0.4f, 52f, 0.9f, 0.5f, 1500f), Sweep(0.35f, 220f, 880f, 0.25f, true), Blip(0f, 523f), Blip(0.07f, 659f), Blip(0.14f, 784f),
                                           Late(Chord(0.9f, new[] { 523f, 659f, 784f, 1046f }, 0.34f), 0.2f)); break;
                case Sfx.ReviveShort: d = Mix(Blip(0f, 440f), Blip(0.11f, 330f)); break;
                // the uplink hold (kr0 2026-11-13). Hold tone: a seamless 1 s loop, a soft square-ish hum at 220 Hz with a fifth and a quick 8 Hz
                // shimmer, that HlFeel pitches with the fill. Lock-in: a hard click, a short noise snap and two bright struck notes a fourth apart
                // (crisp, not the thud: FeelCues' ActivateThud carries the weight). Comms click: a radio key-up, a squelch and a short blip.
                case Sfx.HoldTone: d = HoldLoop(1f); break;
                case Sfx.UplinkLock: d = Mix(Thump(0.12f, 140f, 0.5f, 1f, 6000f), NoiseBurst(0.08f, 0.5f, 7000f, 40f), Note(0f, 1175f, 0.35f, 0.55f), Note(0.06f, 1568f, 0.5f, 0.6f)); break;
                // Overclock (GDD-D107): a punchy rising power-up (a sweep up through a bright stacked fifth and a thump); the power-down is the same sweep falling, soft
                case Sfx.PowerUp: d = Mix(Sweep(0.42f, 180f, 1500f, 0.5f, false), Chord(0.5f, new[] { 523f, 784f, 1568f }, 0.3f), Thump(0.14f, 110f, 0.55f, 0.25f, 2500f), NoiseBurst(0.2f, 0.2f, 7000f, 8f)); break;
                case Sfx.PowerDown: d = Mix(Sweep(0.3f, 900f, 160f, 0.35f, true), Tone(0.16f, 330f, 0.2f, 14f)); break;
                case Sfx.CommsClick: d = Mix(Squelch(0f, 0.05f), Blip(0.03f, 1320f)); break;
                // the Juggernaut's throw (GDD-D111). Grab: a servo whine climbing for 0.5 s, then the hand closing as a metal thud (the grab lasts 0.6 s).
                // Warn: a rising tone for the 0.55 s the ring tracks, then a hard two-tone lock (the ring's lock is the last 0.35 s of the 0.9 s tell).
                // Whoosh: a swelling air rush and a snap. Lob boom: low boom over rubble. Hiss: hydraulic pressure let go. Sting: a low two-note drop.
                case Sfx.GrabServo: d = Mix(Sweep(0.5f, 380f, 1250f, 0.35f, false), Tone(0.5f, 95f, 0.25f, 1.5f, true), Late(Mix(Thump(0.25f, 70f, 0.9f, 0.8f, 2200f), Metal(0.2f, 420f, 0.5f)), 0.5f)); break;
                case Sfx.ThrowWarn: d = Mix(Sweep(Hardlight.Sim.HlRoster.ThrowTell - 0.35f, 420f, 1300f, 0.45f, false), Late(Mix(Tone(0.35f, 1500f, 0.5f, 1.2f, true), Tone(0.35f, 1900f, 0.3f, 1.2f), Blip(0f, 2400f)), Hardlight.Sim.HlRoster.ThrowTell - 0.35f)); break;   // GDD-D117: the warning lasts the whole tell (a sweep then a 0.35 s chirp; the sweep stretches with ThrowTell)
                case Sfx.ThrowWhoosh: d = Mix(NoiseBurst(0.5f, 0.8f, 2200f, 3f, true), Sweep(0.3f, 300f, 900f, 0.25f, true), Thump(0.12f, 110f, 0.7f, 0.9f, 2500f)); break;
                case Sfx.LobBoom: d = Mix(Thump(1.3f, 36f, 1f, 0.9f, 900f), NoiseBurst(1.0f, 0.8f, 1500f, 3f), Grains(0.9f, 0.55f), Metal(0.4f, 260f, 0.35f)); break;
                case Sfx.GripHiss: d = Mix(NoiseBurst(0.45f, 0.7f, 7000f, 3.5f), Thump(0.1f, 90f, 0.5f, 0.6f, 1500f), Sweep(0.25f, 700f, 200f, 0.2f, true)); break;
                case Sfx.BossSting: d = Mix(Thump(0.9f, 44f, 1f, 0.5f, 700f), Horn(0.8f, 98f, 0f), Horn(0.8f, 92f, 0.18f), NoiseBurst(0.5f, 0.25f, 900f, 3f)); break;
                // the Juggernaut event, round 2. Incoming: an 8 s drone (HlTune.BossLandDelay) that swells with the countdown, a low fifth sliding up with a rumble of
                // lowpassed noise; its end is the loudest part, then the landing's own stomp takes over. Smash warn: a rising tone for the 0.75 s the ring tracks, then a
                // hard two-tone lock for the last 0.35 s (SmashTell 1.1 s, SmashLock 0.35 s). Blow: a deep boom with a crack and falling rubble. Wave: a low roll that
                // sweeps down as it runs out to 14 m. Spray: three quick zings, a falling fan.
                case Sfx.IncomingDrone: d = Drone(Hardlight.Sim.HlTune.BossLandDelay, 38f, 74f, 0.9f); break;
                case Sfx.SmashWarn: d = Mix(Sweep(Hardlight.Sim.HlRoster.SmashTell - Hardlight.Sim.HlRoster.SmashLock, 160f, 620f, 0.5f, false), Late(Mix(Tone(Hardlight.Sim.HlRoster.SmashLock, 900f, 0.5f, 1.2f, true), Tone(Hardlight.Sim.HlRoster.SmashLock, 1250f, 0.3f, 1.2f), Blip(0f, 1800f)), Hardlight.Sim.HlRoster.SmashTell - Hardlight.Sim.HlRoster.SmashLock)); break;
                case Sfx.SmashBlow: d = Mix(Thump(1.1f, 40f, 1f, 1f, 1200f), NoiseBurst(0.7f, 0.7f, 2400f, 4f), Grains(0.8f, 0.5f), Metal(0.3f, 190f, 0.4f)); break;
                case Sfx.WaveRoll: d = Mix(NoiseBurst(Hardlight.Sim.HlRoster.QuakeR / Hardlight.Sim.HlRoster.QuakeSpeed + 0.2f, 0.7f, 600f, 2f, true), Sweep(0.6f, 120f, 45f, 0.5f, true)); break;
                case Sfx.SprayZing: d = Mix(Sweep(0.12f, 2600f, 1500f, 0.35f, true), Late(Sweep(0.12f, 2300f, 1300f, 0.3f, true), 0.05f), Late(Sweep(0.12f, 2000f, 1100f, 0.25f, true), 0.1f), NoiseBurst(0.05f, 0.35f, 7000f, 20f)); break;
                // the Warden (GDD-D133) and the deck smash (GDD-D134). Whistle: a falling whistle as long as a shell's ring lead (2 s), so it lands with the first shell.
                // Claw wind: a low hydraulic rise over the 0.8 s tell, ending on the pincers' clack. Claw snap: a metal slash and a thump. Stomp warn: a groaning rise
                // over the 1.0 s tell. Leg snap: a sharp crack into a ringing metal groan. Hull groan: a falling groan over the 1.2 s drop. Deck warn: a rising concrete
                // groan over the 1.6 s rear-up with a hard warning tone in its last 0.35 s. Step: a deep, soft footfall.
                case Sfx.ShellWhistle: d = Mix(Sweep(Hardlight.Sim.HlWarden.ShellRing, 2100f, 650f, 0.3f, false), NoiseBurst(Hardlight.Sim.HlWarden.ShellRing, 0.1f, 2500f, 0.5f, true)); break;
                case Sfx.ClawWind: d = Mix(Sweep(Hardlight.Sim.HlWarden.ClawTell, 70f, 240f, 0.7f, false), Metal(Hardlight.Sim.HlWarden.ClawTell, 320f, 0.35f), Late(Mix(Metal(0.12f, 950f, 0.5f), Tone(0.06f, 1400f, 0.3f, 40f, true)), Hardlight.Sim.HlWarden.ClawTell - 0.12f)); break;
                case Sfx.ClawSnap: d = Mix(NoiseBurst(0.35f, 0.8f, 3800f, 6f, true), Metal(0.45f, 260f, 0.7f), Thump(0.4f, 50f, 1f, 0.9f, 1800f)); break;
                case Sfx.StompWarn: d = Mix(Sweep(Hardlight.Sim.HlWarden.StompTell, 45f, 120f, 0.8f, false), Creak(Hardlight.Sim.HlWarden.StompTell), NoiseBurst(Hardlight.Sim.HlWarden.StompTell, 0.3f, 600f, 0.8f, true)); break;
                case Sfx.LegSnap: d = Mix(NoiseBurst(0.18f, 1f, 8000f, 18f), Metal(0.9f, 180f, 0.8f), Thump(0.8f, 34f, 1f, 1f, 1500f), Late(Creak(0.7f), 0.15f)); break;
                case Sfx.HullGroan: d = Mix(Sweep(Hardlight.Sim.HlWarden.CollapseTime, 120f, 38f, 0.8f, true), Creak(Hardlight.Sim.HlWarden.CollapseTime), Metal(Hardlight.Sim.HlWarden.CollapseTime, 140f, 0.4f)); break;
                case Sfx.DeckWarn: d = Mix(Sweep(Hardlight.Sim.HlRoster.DeckSmashTell, 60f, 200f, 0.6f, false), Creak(Hardlight.Sim.HlRoster.DeckSmashTell), Late(Mix(Tone(0.35f, 900f, 0.45f, 1.2f, true), Blip(0f, 1500f)), Hardlight.Sim.HlRoster.DeckSmashTell - 0.35f)); break;
                case Sfx.WardenStep: d = Mix(Thump(0.6f, 30f, 1f, 0.5f, 600f), Metal(0.3f, 120f, 0.3f), NoiseBurst(0.4f, 0.3f, 700f, 6f)); break;
                // Dao pays for propaganda: a paper rip, a dry tearing hiss over a short falling scrape, then a soft flap
                case Sfx.PropRip: d = Mix(NoiseBurst(0.22f, 0.8f, 5200f, 7f), Sweep(0.16f, 1900f, 650f, 0.25f, true), Late(Thump(0.08f, 150f, 0.35f, 0.3f, 900f), 0.12f)); break;
                // The police walker's sprint (GDD-D146): one clip for the 0.7 s tell and the 3 s run. The engine winds up under the tell (a sweep and a swell of lowpassed noise,
                // 60 to 180 Hz), a hard thud as it launches, then climbs on from 180 to 300 Hz under a gallop of footfalls every 0.28 s; the run's end is a short fade.
                case Sfx.SprintRev: d = SprintRev(); break;
                default: d = new float[64]; break;
            }
            Normalise(d, 0.92f);
            var clip = AudioClip.Create("hl " + s, d.Length, 1, Rate, false);
            clip.SetData(d, 0);
            return clip;
        }

        // ---- generators (all return a buffer of len seconds)

        static float[] Buf(float len) => new float[Mathf.Max(64, (int)(len * Rate))];

        // a pitched-down sine kick plus a short lowpassed noise click
        static float[] Thump(float len, float f0, float amp, float click, float clickCut)
        {
            var d = Buf(len); double ph = 0; float lp = 0, a = Lp(clickCut);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate, k = t / len;
                float f = f0 * (1f + 2.5f * Mathf.Exp(-t * 40f));
                ph += 2 * Math.PI * f / Rate;
                float env = Mathf.Exp(-k * 5f) * Mathf.Clamp01(t * 800f);
                lp += a * (Noise() - lp);
                d[i] = amp * (float)Math.Sin(ph) * env + click * lp * Mathf.Exp(-t * 60f);
            }
            return d;
        }

        // inharmonic partials with a fast decay: struck steel
        static float[] Metal(float len, float f0, float amp)
        {
            var d = Buf(len); float[] r = { 1f, 2.76f, 5.4f, 8.93f };
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate, v = 0;
                for (int p = 0; p < r.Length; p++) v += Mathf.Sin(2 * Mathf.PI * f0 * r[p] * t) * Mathf.Exp(-t * (6f + p * 5f) / len * 0.4f) / (p + 1);
                d[i] = amp * v * Mathf.Clamp01(t * 2000f);
            }
            return d;
        }

        static float[] NoiseBurst(float len, float amp, float cut, float decay, bool swell = false)
        {
            var d = Buf(len); float lp = 0, lp2 = 0, a = Lp(cut);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate, k = t / len;
                lp += a * (Noise() - lp); lp2 += a * (lp - lp2);
                float env = swell ? Mathf.Sin(Mathf.PI * Mathf.Pow(k, 0.6f)) : Mathf.Exp(-k * decay) * Mathf.Clamp01(t * 400f);
                d[i] = amp * lp2 * 2f * env;
            }
            return d;
        }

        // falling rubble: random small clicks thinning out
        static float[] Grains(float len, float amp)
        {
            var d = Buf(len); float lp = 0, a = Lp(2500f);
            for (int i = 0; i < d.Length; i++)
            {
                float k = i / (float)d.Length;
                if (Noise() > 0.9993f - 0.0015f * (1 - k)) lp = Noise();
                lp *= 0.993f;
                d[i] = amp * lp * (1 - k);
            }
            float s = 0; for (int i = 0; i < d.Length; i++) { s += a * (d[i] - s); d[i] = s * 2f; }
            return d;
        }

        static float[] Tone(float len, float f, float amp, float decay, bool square = false)
        {
            var d = Buf(len);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate, v = Mathf.Sin(2 * Mathf.PI * f * t);
                if (square) v = Mathf.Sign(v) * 0.6f;
                d[i] = amp * v * Mathf.Exp(-t * decay) * Mathf.Clamp01(t * 1500f);
            }
            return d;
        }

        static float[] Chord(float len, float[] fs, float amp)
        {
            var d = Buf(len);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate, v = 0;
                for (int p = 0; p < fs.Length; p++)
                {
                    float on = p * 0.035f;                 // a quick strum
                    if (t < on) continue;
                    float u = t - on;
                    v += (Mathf.Sin(2 * Mathf.PI * fs[p] * u) + 0.3f * Mathf.Sin(4 * Mathf.PI * fs[p] * u)) * Mathf.Exp(-u * 3.2f / len) * Mathf.Clamp01(u * 900f);
                }
                d[i] = amp * v / Mathf.Sqrt(fs.Length);
            }
            return d;
        }

        static float[] Sweep(float len, float f0, float f1, float amp, bool fade)
        {
            var d = Buf(len); double ph = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float k = i / (float)d.Length;
                float f = Mathf.Lerp(f0, f1, k);
                ph += 2 * Math.PI * f / Rate;
                float saw = (float)((ph / (2 * Math.PI)) % 1.0) * 2f - 1f;
                float v = 0.6f * (float)Math.Sin(ph) + 0.25f * saw;
                float env = fade ? (1 - k) * Mathf.Clamp01(k * 40f) : Mathf.Clamp01(k * 6f) * Mathf.Clamp01((1 - k) * 12f);
                d[i] = amp * v * env;
            }
            return d;
        }

        static float[] Horn(float len, float f, float start)
        {
            var d = Buf(start + len); double ph = 0;
            for (int i = (int)(start * Rate); i < d.Length; i++)
            {
                float u = i / (float)Rate - start;
                ph += 2 * Math.PI * f / Rate;
                float saw = (float)((ph / (2 * Math.PI)) % 1.0) * 2f - 1f;
                d[i] = 0.35f * saw * Mathf.Clamp01(u * 30f) * Mathf.Clamp01((len - u) * 8f);
            }
            float s = 0, a = Lp(1400f); for (int i = 0; i < d.Length; i++) { s += a * (d[i] - s); d[i] = s * 1.6f; }
            return d;
        }

        // a stressed beam: a low saw whose pitch wanders and catches (stick-slip), through a resonant-ish lowpass
        static float[] Creak(float len)
        {
            var d = Buf(len); double ph = 0; float lp = 0, bp = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate, k = t / len;
                float f = 55f + 22f * Mathf.Sin(t * 7.3f) + 14f * Mathf.Sin(t * 23f) + (Mathf.Sin(t * 61f) > 0.6f ? 30f : 0f);
                ph += 2 * Math.PI * f / Rate;
                float saw = (float)((ph / (2 * Math.PI)) % 1.0) * 2f - 1f;
                float a = Lp(600f + 500f * k);
                lp += a * (saw - lp); bp += a * (lp - bp);
                d[i] = (lp - bp * 0.5f) * 1.4f * Mathf.Clamp01(t * 20f) * Mathf.Clamp01((len - t) * 6f);
            }
            return d;
        }

        // A seamless loop (every partial completes whole cycles): a low stressed hum, two close tones beating at 1.7 Hz
        // and a slow-wobbling grind above. The creak a marked pillar makes until it goes.
        static float[] LoopHum(float len)
        {
            var d = Buf(len); int n = d.Length;
            for (int i = 0; i < n; i++)
            {
                float k = i / (float)n, w = 2 * Mathf.PI * k;
                float v = 0.5f * Mathf.Sin(w * 60f) + 0.4f * Mathf.Sin(w * 62f) + 0.18f * Mathf.Sin(w * 120f + 1f)
                        + 0.12f * Mathf.Sin(w * 240f) * (0.5f + 0.5f * Mathf.Sin(w * 3f));
                d[i] = v;
            }
            return d;
        }

        // The charge drone: a seamless loop (every partial completes whole cycles over len). 110 Hz and 110.5 Hz beating, the fifth above,
        // a soft octave, all under a 2 Hz throb, so it reads as a machine working, not a held note.
        static float[] DroneLoop(float len)
        {
            var d = Buf(len); int n = d.Length; float c = len;   // cycles per clip = Hz x len
            for (int i = 0; i < n; i++)
            {
                float k = i / (float)n, w = 2 * Mathf.PI * k;
                float throb = 0.7f + 0.3f * Mathf.Sin(w * 2f * c);
                d[i] = throb * (0.5f * Mathf.Sin(w * 110f * c) + 0.35f * Mathf.Sin(w * 110.5f * c) + 0.25f * Mathf.Sin(w * 165f * c) + 0.12f * Mathf.Sin(w * 220f * c + 1f));
            }
            return d;
        }

        // The uplink hold tone: a seamless loop (whole cycles over len). 220 Hz with soft odd harmonics, a fifth above, an 8 Hz shimmer.
        static float[] HoldLoop(float len)
        {
            var d = Buf(len); int n = d.Length; float c = len;
            for (int i = 0; i < n; i++)
            {
                float k = i / (float)n, w = 2 * Mathf.PI * k;
                float shimmer = 0.8f + 0.2f * Mathf.Sin(w * 8f * c);
                d[i] = shimmer * (0.5f * Mathf.Sin(w * 220f * c) + 0.16f * Mathf.Sin(w * 660f * c) + 0.08f * Mathf.Sin(w * 1100f * c) + 0.28f * Mathf.Sin(w * 330f * c));
            }
            return d;
        }

        // A distant two-tone wail: alternating 740 and 980 Hz, softened, swelling in and out as a car passes blocks away, with a slap echo.
        static float[] Siren(float len)
        {
            var d = Buf(len); double ph = 0; float lp = 0, a = Lp(1100f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate, k = t / len;
                float f = ((int)(t / 0.62f) & 1) == 0 ? 740f : 980f;
                ph += 2 * Math.PI * f / Rate;
                float saw = (float)((ph / (2 * Math.PI)) % 1.0) * 2f - 1f;
                lp += a * (0.55f * saw + 0.45f * (float)Math.Sin(ph) - lp);
                d[i] = lp * Mathf.Sin(Mathf.PI * k) * Mathf.Clamp01(k * 30f);
            }
            int dl = (int)(0.19f * Rate);
            for (int i = d.Length - 1; i >= dl; i--) d[i] += d[i - dl] * 0.38f;
            for (int i = d.Length - 1; i >= dl * 2; i--) d[i] += d[i - dl * 2] * 0.16f;
            return d;
        }

        // ---- the quiet city bed (juice pass 2): seamless loops built once, played by HlAmbience

        public enum Bed { Wind, City, Pulse, Garage, Crane }   // Garage, Crane: the garage bay (GarageFx); appended
        public const float WindLen = 8f, CityLen = 8f, PulseLen = 2f, GarageLen = 8f, CraneLen = 2f;

        public static AudioClip BuildBed(Bed b)
        {
            uint keep = seed; seed = 0xC0FFEE11u;
            float[] d;
            switch (b)
            {
                case Bed.Wind: d = WindBed(WindLen); break;
                case Bed.City: d = CityBed(CityLen); break;
                case Bed.Garage: d = GarageBed(GarageLen); break;
                case Bed.Crane: d = CraneLoop(CraneLen); break;
                default: d = PulseBed(PulseLen); break;
            }
            seed = keep;
            Normalise(d, b == Bed.Pulse ? 0.9f : 0.8f);
            var clip = AudioClip.Create("hl bed " + b, d.Length, 1, Rate, false);
            clip.SetData(d, 0);
            return clip;
        }

        // Crossfades the last 0.4 s into the first and drops them, so the clip end runs straight into its start.
        public static float[] MakeLoop(float[] d)
        {
            int f = Mathf.Min(d.Length / 4, (int)(0.4f * Rate)), n = d.Length - f;
            var o = new float[n];
            Array.Copy(d, o, n);
            for (int i = 0; i < f; i++) { float w = i / (float)f; o[i] = d[i] * w + d[n + i] * (1f - w); }
            return o;
        }

        // gusts: noise through two lowpasses, its loudness swelling on two slow cycles
        static float[] WindBed(float len)
        {
            var raw = Buf(len + 0.4f); float lp = 0, lp2 = 0, a = Lp(520f);
            for (int i = 0; i < raw.Length; i++)
            {
                float t = i / (float)Rate;
                lp += a * (Noise() - lp); lp2 += a * (lp - lp2);
                float gust = 0.5f + 0.3f * Mathf.Sin(2 * Mathf.PI * t / len * 2f + 0.7f) + 0.2f * Mathf.Sin(2 * Mathf.PI * t / len * 3f + 2.1f);
                raw[i] = lp2 * 3.2f * gust;
            }
            return MakeLoop(raw);
        }

        // traffic: a low engine drone plus tyre-hiss swells where cars pass
        static float[] CityBed(float len)
        {
            var raw = Buf(len + 0.4f); float lp = 0, a = Lp(380f);
            float[] passes = { 0.14f, 0.43f, 0.71f, 0.9f };
            for (int i = 0; i < raw.Length; i++)
            {
                float t = i / (float)Rate, k = t / len;
                lp += a * (Noise() - lp);
                float swell = 0f;
                for (int p = 0; p < passes.Length; p++) { float x = (k - passes[p]) / 0.05f; swell += Mathf.Exp(-x * x); }
                float drone = 0.5f * Mathf.Sin(2 * Mathf.PI * 55f * t) + 0.3f * Mathf.Sin(2 * Mathf.PI * 82.5f * t) * (0.7f + 0.3f * Mathf.Sin(2 * Mathf.PI * k * 3f)) + 0.12f * Mathf.Sin(2 * Mathf.PI * 165f * t);
                raw[i] = drone * 0.55f + lp * (1.4f + 3.5f * swell);
            }
            return MakeLoop(raw);
        }

        // the combat pulse: a sub thump on each of four beats (first and third heavier) over a slow low pad. 120 bpm at pitch 1.
        static float[] PulseBed(float len)
        {
            var d = Buf(len); int n = d.Length;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, k = t / len, beat = Mathf.Repeat(t, 0.5f); int bi = (int)(t / 0.5f);
                float f = 52f * (1f + 1.6f * Mathf.Exp(-beat * 38f));
                float thump = Mathf.Sin(2 * Mathf.PI * f * beat) * Mathf.Exp(-beat * 9f) * ((bi & 1) == 0 ? 1f : 0.6f) * Mathf.Clamp01(beat * 600f);
                float pad = (Mathf.Sin(2 * Mathf.PI * 110f * t) + 0.7f * Mathf.Sin(2 * Mathf.PI * 165f * t)) * (0.5f + 0.5f * Mathf.Cos(2 * Mathf.PI * k)) * 0.16f;
                d[i] = thump * 0.9f + pad;
            }
            return d;
        }

        // a struck bright note from start: fundamental with a second and third partial, a fast attack and a decay over len
        static float[] Note(float start, float f, float len, float amp)
        {
            var d = Buf(start + len);
            for (int i = (int)(start * Rate); i < d.Length; i++)
            {
                float u = i / (float)Rate - start;
                float v = Mathf.Sin(2 * Mathf.PI * f * u) + 0.45f * Mathf.Sin(4 * Mathf.PI * f * u) + 0.2f * Mathf.Sin(6 * Mathf.PI * f * u);
                d[i] = amp * v * Mathf.Exp(-u * 4f / len) * Mathf.Clamp01(u * 1200f);
            }
            return d;
        }

        // a swelling drone: a low pair of sines (a fifth apart) sliding from f0 to f1 under lowpassed noise, the whole thing rising in level to the end
        static float[] Drone(float len, float f0, float f1, float amp)
        {
            var d = Buf(len); double ph = 0, ph2 = 0; float lp = 0, a = Lp(240f);
            for (int i = 0; i < d.Length; i++)
            {
                float u = i / (float)d.Length, f = Mathf.Lerp(f0, f1, u * u);
                ph += 2 * Math.PI * f / Rate; ph2 += 2 * Math.PI * f * 1.5f / Rate;
                lp += a * (Noise() - lp);
                float env = Mathf.Pow(u, 2.2f) * Mathf.Clamp01((1f - u) * 60f) * (0.35f + 0.65f * u) + 0.04f * u;
                float wob = 0.75f + 0.25f * Mathf.Sin(2 * Mathf.PI * (2f + 5f * u) * i / Rate);       // a slow throb that quickens
                d[i] = amp * env * wob * (0.7f * (float)Math.Sin(ph) + 0.3f * (float)Math.Sin(ph2) + 1.6f * lp);
            }
            return d;
        }

        // ---- the garage (Garage finish slice b): one-shots for GarageFx, built on first use from their own seed

        /// One garage sound. Register: a drawer thunk, a two-note bell and a rattle of coins. Clamp: a heavy clunk with a hydraulic hiss.
        /// Ratchet: six quick metal clicks. Preview hum: a soft rising holo hum. Weld crackle: an arc's crackle with a low buzz.
        public static AudioClip Garage(GarageSound s)
        {
            uint keep = seed; seed = 0x6A7A6E00u ^ ((uint)s * 2654435761u);
            float[] d;
            switch (s)
            {
                case GarageSound.Register: d = Mix(Thump(0.2f, 95f, 0.8f, 0.9f, 3500f), Metal(0.12f, 1500f, 0.3f), Note(0.05f, 2093f, 0.8f, 0.45f), Note(0.05f, 2637f, 0.8f, 0.3f), Late(Grains(0.35f, 0.6f), 0.06f)); break;
                case GarageSound.Clamp: d = Mix(Thump(0.35f, 68f, 1f, 0.9f, 2500f), Metal(0.3f, 380f, 0.6f), Late(NoiseBurst(0.3f, 0.45f, 6000f, 5f), 0.04f)); break;
                case GarageSound.Ratchet:
                    {
                        var parts = new float[6][];
                        for (int i = 0; i < 6; i++) parts[i] = Late(Mix(Metal(0.03f, 2300f + 90f * (i & 1), 0.5f), Thump(0.03f, 380f, 0.3f, 0.6f, 6000f)), i * 0.045f);
                        d = Mix(parts);
                    }
                    break;
                case GarageSound.PreviewHum: d = Mix(Sweep(0.4f, 180f, 360f, 0.35f, true), Tone(0.4f, 720f, 0.12f, 6f)); break;
                case GarageSound.WeldCrackle: d = Mix(Grains(0.8f, 0.9f), NoiseBurst(0.8f, 0.3f, 7500f, 1.2f, true), Tone(0.8f, 120f, 0.08f, 0.5f, true)); break;
                default: d = new float[64]; break;
            }
            seed = keep;
            Normalise(d, 0.9f);
            var clip = AudioClip.Create("hl garage " + s, d.Length, 1, Rate, false); clip.SetData(d, 0);
            return clip;
        }

        // the bay's room tone: a 50 Hz mains hum with a soft ballast buzz, the viaduct's low rumble, rain on the roof and a drip now and then
        static float[] GarageBed(float len)
        {
            var raw = Buf(len + 0.4f); float lo = 0, hi = 0, rain = 0, al = Lp(180f), ah = Lp(1600f), ar = Lp(6500f), drip = 0f; float dripF = 1800f, dripT = 9f;
            for (int i = 0; i < raw.Length; i++)
            {
                float t = i / (float)Rate, n = Noise();
                lo += al * (n - lo); hi += ah * (n - hi); rain += ar * (n - hi - rain);
                if (Noise() > 0.99996f) { dripT = 0f; dripF = 1500f + 900f * (Noise() * 0.5f + 0.5f); }
                dripT += 1f / Rate; drip = dripT < 0.06f ? Mathf.Sin(2 * Mathf.PI * dripF * dripT * (1f + dripT * 6f)) * Mathf.Exp(-dripT * 70f) : 0f;
                float hum = 0.30f * Mathf.Sin(2 * Mathf.PI * 50f * t) + 0.12f * Mathf.Sin(2 * Mathf.PI * 100f * t) + 0.05f * Mathf.Sin(2 * Mathf.PI * 150f * t);
                raw[i] = hum + lo * 2.6f + rain * 0.9f + drip * 0.35f;
            }
            return MakeLoop(raw);
        }

        // the crane's motor: a seamless loop (whole cycles over len): 120 Hz and its octave, a gear whine, a 3 Hz wobble
        static float[] CraneLoop(float len)
        {
            var d = Buf(len); int n = d.Length; float c = len;
            for (int i = 0; i < n; i++)
            {
                float k = i / (float)n, w = 2 * Mathf.PI * k;
                float wob = 0.8f + 0.2f * Mathf.Sin(w * 3f * c);
                d[i] = wob * (0.5f * Mathf.Sin(w * 120f * c) + 0.3f * Mathf.Sin(w * 240f * c) + 0.1f * Mathf.Sin(w * 880f * c));
            }
            return d;
        }

        // The walker's sprint (Sfx.SprintRev): wind-up, launch thud, then the run's rising engine over a gallop of footfalls.
        static float[] SprintRev()
        {
            float tell = Hardlight.Sim.HlTune.SprintTell, run = Hardlight.Sim.HlTune.SprintTime;
            const float every = 0.28f;
            int steps = Mathf.Max(1, Mathf.FloorToInt((run - 0.1f) / every));
            var parts = new float[4 + steps][];
            parts[0] = Sweep(tell, 60f, 180f, 0.5f, false);
            parts[1] = NoiseBurst(tell + run, 0.22f, 650f, 0.5f, true);
            parts[2] = Late(Sweep(run, 180f, 300f, 0.34f, false), tell);
            parts[3] = Late(Thump(0.16f, 85f, 0.9f, 0.7f, 1600f), tell);
            for (int k = 0; k < steps; k++) parts[4 + k] = Late(Thump(0.1f, 70f + 6f * (k & 1), 0.42f, 0.3f, 800f), tell + 0.2f + k * every);
            return Mix(parts);
        }

        // the same buffer starting start seconds later
        static float[] Late(float[] src, float start)
        {
            int o = (int)(start * Rate); var d = new float[src.Length + o];
            Array.Copy(src, 0, d, o, src.Length);
            return d;
        }

        static float Lp(float cut) => 1f - Mathf.Exp(-2f * Mathf.PI * cut / Rate);

        static float[] Mix(params float[][] parts)
        {
            int n = 0; foreach (var p in parts) n = Mathf.Max(n, p.Length);
            var d = new float[n];
            foreach (var p in parts) for (int i = 0; i < p.Length; i++) d[i] += p[i];
            return d;
        }

        static void Normalise(float[] d, float peak)
        {
            float m = 1e-4f; foreach (var v in d) m = Mathf.Max(m, Mathf.Abs(v));
            float k = peak / m;
            for (int i = 0; i < d.Length; i++) d[i] *= k;
        }
    }
}
