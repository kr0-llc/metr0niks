using System.Collections.Generic;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Runtime.Dressing
{
    // The sound of the Krew's takeover (GDD-D269, slice 1). View only: it listens to the sim's events (Activated, SpliceResponse, ChargeDone) and reads the same
    // KrewTakeover timeline the screens run, and changes nothing in the raid. Its own four pooled voices; every clip is synthesised once at Init (no asset, no
    // per-frame allocation). Muted in automated runs (AudioGate) and quiet for reduced effects (FeelSettings.Reduced, read only).
    //   Activated: a static-crackle broadcast sting (2D).   SpliceResponse at a relay: a short tear blip at the relay (3D).
    //   The front passing a screen near the camera: a distant glitch (3D, at most 3 a second, none 7 to 10 s after the activation: the boss lands at 8 s).
    //   ChargeDone (UPLINK TAKEN): a satisfied two-note lock (2D).
    public sealed class KrewTakeoverFeel : MonoBehaviour
    {
        public enum Cue : byte { Sting, Blip, Glitch, Lock }

        // ---- the rules, in plain numbers (HardlightKrewTakeoverFeelTests pins them)
        public const float GlitchGap = 0.3f, GlitchRange = 120f, ReducedGain = 0.5f;
        public const int Voices = 4;

        /// No front glitch between QuietFrom and QuietTo s after the activation: the boss lands at 8 s and its landing owns the mix.
        public static bool InQuiet(float now, float activated) => activated >= 0f && now >= activated + KrewTakeover.QuietFrom && now < activated + KrewTakeover.QuietTo;
        /// The takeover's sting, lock, blip and glitches play in the Uplink raid only (the one whose extract takes the node), and not on a Krew-held revisit where every screen is already Krew.
        public static bool Plays(Raid raid, bool held) => raid != null && raid.Spec.Kind == RaidKind.Uplink && !held;
        /// A front glitch may play when the last one was at least GlitchGap ago (3 a second at most).
        public static bool GapOk(float now, float last) => now - last >= GlitchGap;
        /// Gain of a distant glitch d metres from the camera: 0 past GlitchRange, a quiet 0.3 at the foot.
        public static float GlitchGain(float d) => d >= GlitchRange ? 0f : 0.3f * (1f - d / GlitchRange);
        /// Reduced effects: the sting and the lock stay (softer), the blip and the glitch go.
        public static float Gain(Cue c, bool reduced) => reduced ? (c == Cue.Blip || c == Cue.Glitch ? 0f : ReducedGain) : 1f;

        const int Rate = 22050;
        AudioClip[] clips; AudioSource[] pool; int next;
        HlRunner hooked; Raid lastRaid;
        readonly KrewTakeover.Frame frame = new KrewTakeover.Frame();
        bool ready, held;
        float lastGlitch = -10f;
        uint[] seeds; float[] cx, cz; float[] prevMosh;
        List<UndercityLandmark.Screen> plan;

        public void Init(List<UndercityLandmark.Screen> screens)
        {
            plan = screens; int n = Mathf.Min(screens.Count, KrewTakeover.MaxScreens);
            seeds = new uint[n]; cx = new float[n]; cz = new float[n]; prevMosh = new float[n];
            for (int k = 0; k < n; k++)
            {
                var s = screens[k]; UndercityLandmark.Basis(s, out _, out _, out _, out var ctr);
                seeds[k] = KrewTakeover.Seed(s.Look); cx[k] = ctr.x; cz[k] = ctr.z; prevMosh[k] = -1f;
            }
            clips = new[] { Sting(), Blip(), Glitch(), Lock() };
            pool = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++)
            {
                var go = new GameObject("krew voice " + i); go.transform.SetParent(transform, false);
                var s = go.AddComponent<AudioSource>();
                s.playOnAwake = false; s.dopplerLevel = 0f; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 12f; s.maxDistance = 200f;
                pool[i] = s;
            }
            ready = true;
        }

        void OnDisable() { Unhook(); }
        void OnDestroy() { if (clips != null) foreach (var c in clips) if (c != null) { if (Application.isPlaying) Destroy(c); else DestroyImmediate(c); } clips = null; }
        void Unhook() { if (hooked != null) hooked.SimEvent -= OnEvent; hooked = null; }

        void LateUpdate()
        {
            if (!ready) return;
            var runner = HlRunner.Instance; var raid = runner != null ? runner.Raid : null;
            if (runner != hooked) { Unhook(); if (runner != null) { runner.SimEvent += OnEvent; hooked = runner; } }
            if (raid == null) return;
            if (!ReferenceEquals(raid, lastRaid)) { lastRaid = raid; lastGlitch = -10f; for (int k = 0; k < prevMosh.Length; k++) prevMosh[k] = -1f; }
            held = KrewTakeoverView.Held(runner);
            KrewTakeoverView.Fill(frame, raid, held, FeelSettings.Reduced);
            Cascade();
        }

        // The front reaching a screen near the camera: its datamosh starts (Mosh goes from -1 to 0..1).
        void Cascade()
        {
            var f = frame; bool live = f.Activated >= 0f && !f.Held && !f.Reduced;
            var cam = Camera.main; Vector3 at = cam != null ? cam.transform.position : Vector3.zero;
            for (int k = 0; k < seeds.Length; k++)
            {
                float m = live ? KrewTakeover.Eval(f, cx[k], cz[k], seeds[k]).Mosh : -1f;
                bool start = m >= 0f && prevMosh[k] < 0f; prevMosh[k] = m;
                if (!start || cam == null || InQuiet(f.Now, f.Activated) || !GapOk(f.Now, lastGlitch)) continue;
                float dx = cx[k] - at.x, dz = cz[k] - at.z, g = GlitchGain(Mathf.Sqrt(dx * dx + dz * dz));
                if (g <= 0f) continue;
                lastGlitch = f.Now;   // the raid clock, so a pause or a catch-up never clusters glitches
                Play(Cue.Glitch, g, 0.9f + 0.2f * KrewTakeover.H(seeds[k], 0, 7), new Vector3(cx[k], at.y, cz[k]), true);
            }
        }

        void OnEvent(HlEvent e)
        {
            if (!ready || !Plays(lastRaid, held)) return;   // the Uplink raid alone, and never on a Krew-held revisit
            switch (e.Type)
            {
                case HlEv.Activated: Play(Cue.Sting, 0.55f, 1f, default, false); break;
                case HlEv.SpliceResponse: if (e.B >= 0) Play(Cue.Blip, 0.35f, 1f, new Vector3(e.X, e.Y, e.Z), true); break;
                case HlEv.ChargeDone: Play(Cue.Lock, 0.5f, 1f, default, false); break;
            }
        }

        void Play(Cue c, float volume, float pitch, Vector3 at, bool world)
        {
            float gain = Gain(c, FeelSettings.Reduced); if (gain <= 0f) return;
            var s = pool[next]; next = (next + 1) % Voices;
            s.clip = clips[(int)c]; s.pitch = pitch; s.spatialBlend = world ? 1f : 0f;
            if (world) s.transform.position = at;
            s.volume = Mathf.Clamp01(volume * gain) * HlGame.EffectsVolume * (AudioGate.Muted ? 0f : 1f);
            s.Play();
        }

        // ---- synthesis: a seeded noise and a few tones, once at Init
        static uint rng = 0x6b72657u;
        static float Noise() { rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5; return (rng & 0xFFFF) / 32768f - 1f; }
        static AudioClip Make(string name, float seconds, System.Func<float, float> f)
        {
            int n = (int)(seconds * Rate); var d = new float[n];
            for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(f(i / (float)Rate), -1f, 1f);
            var c = AudioClip.Create(name, n, 1, Rate, false); c.SetData(d, 0); return c;
        }
        static float Sq(float ph) => ph - Mathf.Floor(ph) < 0.5f ? 1f : -1f;

        static AudioClip Sting()   // a stuttering static burst under a falling square: the broadcast cutting in
        {
            float ph = 0f; float hold = 0f;
            return Make("krew sting", 0.6f, t =>
            {
                float gate = Mathf.Floor(t * 26f) % 3f == 2f ? 0.25f : 1f, env = Mathf.Exp(-t * 4.2f);
                if (Mathf.Floor(t * 4000f) != Mathf.Floor((t - 1f / Rate) * 4000f)) hold = Noise();
                ph += Mathf.Lerp(220f, 90f, Mathf.Clamp01(t / 0.5f)) / Rate;
                return (0.45f * Sq(ph) + 0.55f * hold + 0.15f * Noise()) * gate * env * Mathf.Min(1f, t * 200f) * 0.8f;
            });
        }
        static AudioClip Blip()    // a short bit-crushed tear: a rising chirp in grit
        {
            float ph = 0f;
            return Make("krew blip", 0.18f, t =>
            {
                ph += Mathf.Lerp(700f, 1900f, t / 0.18f) / Rate; float env = Mathf.Exp(-t * 18f);
                float v = Mathf.Round((0.6f * Sq(ph) + 0.4f * Noise()) * 4f) / 4f;
                return v * env * 0.7f;
            });
        }
        static AudioClip Glitch()  // distant: sample-and-hold stutter, low-passed by the ear and the distance
        {
            float hold = 0f, lp = 0f;
            return Make("krew glitch", 0.28f, t =>
            {
                if (Mathf.Floor(t * 1500f) != Mathf.Floor((t - 1f / Rate) * 1500f)) hold = Noise();
                lp += (hold - lp) * 0.35f;
                float gate = Mathf.Floor(t * 38f) % 2f == 0f ? 1f : 0.2f;
                return lp * gate * Mathf.Exp(-t * 7f) * Mathf.Min(1f, t * 300f);
            });
        }
        static AudioClip Lock()    // UPLINK TAKEN: a low thunk, then two clean notes a fifth apart
        {
            return Make("krew lock", 0.55f, t =>
            {
                float thunk = Mathf.Sin(6.2832f * 70f * t) * Mathf.Exp(-t * 20f);
                float a = Mathf.Sin(6.2832f * 392f * t) * Mathf.Exp(-t * 9f);
                float u = t - 0.09f, b = u > 0f ? Mathf.Sin(6.2832f * 587f * u) * Mathf.Exp(-u * 7f) : 0f;
                return (0.6f * thunk + 0.35f * a + 0.35f * b) * Mathf.Min(1f, t * 400f);
            });
        }
    }
}
