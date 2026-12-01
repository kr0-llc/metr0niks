using UnityEngine;
using Metr0niks.Core;

namespace Hardlight.Runtime.Feel
{
    // Plays the synthesised clips: a pool of voices (oldest stolen when all are busy), world sounds partly 3D so
    // direction reads, interface sounds 2D. Small pitch jitter so repeats don't machine-gun (except the grades,
    // which must sound the same every time to teach the timing). The ring hum has its own voice so a release cuts it.
    public sealed class HlAudio : MonoBehaviour
    {
        public const int Voices = 20;
        float master = 0.8f;
        /// The voice level every world cue uses: the base level times the Settings Effects volume (HlGame.EffectsVolume, 1 with no game).
        /// Loops and beds that read Master each frame (ambience, the charge drone, the hold tone, flags) follow the slider live.
        public float Master { get => Mixed(master, HlGame.EffectsVolume); set => master = value; }
        /// Pure: a base level scaled by the effects volume (0..1).
        public static float Mixed(float baseLevel, float effects) => baseLevel * Mathf.Clamp01(effects);
        AudioClip[] clips;
        readonly AudioSource[] pool = new AudioSource[Voices];
        readonly float[] started = new float[Voices];
        readonly Sfx[] playing = new Sfx[Voices];
        readonly float[] basePitch = new float[Voices];
        AudioSource hum, markHum;
        AudioLowPassFilter lowPass;
        float breath, breathTarget;      // 0 street, 1 Netsight: the held breath
        public float Breath => breath;
        uint rng = 12345u;
        static IClipBank bank;

        // A real clip bank replaces the synthesised clip for any Sfx it has; null clears it and the synth plays as before.
        public static void SetClipBank(IClipBank b) { bank = b; }
        AudioClip ClipFor(Sfx sfx)
        {
            if (bank != null && bank.TryGet(sfx, out var c) && c != null) return c;
            return clips[(int)sfx] != null ? clips[(int)sfx] : (clips[(int)sfx] = HlSynth.BuildLazy(sfx));   // a lazy clip needed before its turn is built now
        }
        int lazyNext = 1;
        /// How many clips are still to be built (the lazy ones), for the boot test.
        public int LazyPending { get { int n = 0; for (int i = 1; i < clips.Length; i++) if (clips[i] == null) n++; return n; } }

        public void Init()
        {
            clips = HlSynth.BuildAll(true);
            for (int i = 0; i < Voices; i++) pool[i] = Voice("voice " + i);
            hum = Voice("ring hum");
            markHum = Voice("mark hum"); markHum.loop = true; markHum.clip = clips[(int)Sfx.MarkHum];
            var listener = FindAnyObjectByType<AudioListener>();
            if (listener != null) { if (!listener.TryGetComponent(out lowPass)) lowPass = listener.gameObject.AddComponent<AudioLowPassFilter>(); lowPass.cutoffFrequency = PowerFx.BreathCutoff(0); }
        }

        AudioSource Voice(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false; s.dopplerLevel = 0; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 15; s.maxDistance = 260;
            return s;
        }

        float Jitter() { rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5; return (rng & 1023) / 1023f * 2f - 1f; }

        public void Play(Sfx sfx, float volume, float pitch, Vector3? at)
        {
            if (sfx == Sfx.None || clips == null) return;
            float gate = AudioGate.Muted ? 0f : 1f;   // automated runs: the voice plays silent (the clip routing stays testable)
            if (sfx == Sfx.RingHum) { hum.clip = ClipFor(sfx); hum.volume = volume * Master * gate; hum.pitch = 1; hum.spatialBlend = 0; hum.Play(); return; }
            bool fixedPitch = sfx == Sfx.Perfect || sfx == Sfx.Good || sfx == Sfx.Miss || sfx == Sfx.Combo;
            int pick = 0; float oldest = float.MaxValue;
            for (int i = 0; i < Voices; i++)
            {
                if (!pool[i].isPlaying) { pick = i; oldest = -1; break; }
                if (started[i] < oldest) { oldest = started[i]; pick = i; }
            }
            var s = pool[pick]; started[pick] = Time.unscaledTime;
            s.clip = ClipFor(sfx); playing[pick] = sfx;
            s.volume = Mathf.Clamp01(volume) * Master * gate;
            basePitch[pick] = pitch * (fixedPitch ? 1f : 1f + Jitter() * 0.06f);
            s.pitch = basePitch[pick] * PowerFx.BreathPitch(breath);
            if (at.HasValue) { s.transform.position = at.Value; s.spatialBlend = 0.55f; }
            else { s.transform.localPosition = Vector3.zero; s.spatialBlend = 0f; }
            s.Play();
        }

        // Cuts every running voice of one sound (a cancelled sniper tell cuts its laser tone).
        public void Stop(Sfx sfx)
        {
            for (int i = 0; i < Voices; i++) if (playing[i] == sfx && pool[i].isPlaying) pool[i].Stop();
            Cut(playing, sfx);
        }
        public void StopAll(Sfx sfx) { if (pool[0] != null) Stop(sfx); }

        // Pure part of Stop: forget the voices holding sfx. Returns how many were cleared.
        public static int Cut(Sfx[] voices, Sfx sfx)
        {
            int n = 0;
            for (int i = 0; i < voices.Length; i++) if (voices[i] == sfx) { voices[i] = Sfx.None; n++; }
            return n;
        }

        // Netsight open: the world sounds slow and muffle, as if holding a breath. Eases over a quarter second.
        public void SetBreath(bool held) { breathTarget = held ? 1f : 0f; }

        // The creak of a marked pillar: loops at the pillar until it breaks (null stops it).
        public void SetMarkHum(Vector3? at, float volume)
        {
            if (markHum == null) return;
            if (!at.HasValue || volume <= 0.001f || AudioGate.Muted) { if (markHum.isPlaying) markHum.Stop(); return; }
            markHum.transform.position = at.Value; markHum.spatialBlend = 0.6f; markHum.volume = Mathf.Clamp01(volume) * Master;
            if (!markHum.isPlaying) markHum.Play();
        }

        void Update()
        {
            for (; lazyNext < clips.Length; lazyNext++) if (clips[lazyNext] == null) { clips[lazyNext] = HlSynth.BuildLazy((Sfx)lazyNext); lazyNext++; break; }   // one lazy clip a frame
            breath = PowerFx.Ease(breath, breathTarget, Time.unscaledDeltaTime);
            float pk = PowerFx.BreathPitch(breath);
            if (pool != null) for (int i = 0; i < Voices; i++) if (pool[i] != null && pool[i].isPlaying) pool[i].pitch = basePitch[i] * pk;   // the pool is built in Init: a scene that ticks before it (FoundryLab) must not throw
            if (lowPass != null) lowPass.cutoffFrequency = PowerFx.BreathCutoff(breath);
        }

        public void StopHum() { if (hum != null && hum.isPlaying) hum.Stop(); }
    }
}
