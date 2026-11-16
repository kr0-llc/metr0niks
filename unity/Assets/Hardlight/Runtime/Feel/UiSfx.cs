using UnityEngine;

namespace Hardlight.Runtime.Feel
{
    // Menu and HUD sounds (click, confirm, hover, the splash thud, the report count, the Bandwidth chime: UiCues). Own small voice pool
    // and clips (the existing HlSynth recipes, built on first use), so the menus sound without the raid's HlAudio. 2D and quiet;
    // a free voice first, else the oldest is stolen; every level is Volume x the Settings Effects volume (HlGame.EffectsVolume); a hover never plays twice inside 60 ms.
    public static class UiSfx
    {
        public const int Voices = 4;
        static readonly AudioSource[] pool = new AudioSource[Voices];
        static readonly AudioClip[] clips = new AudioClip[256];
        static readonly float[] started = new float[Voices];
        static float lastHover = -9;
        public static float Volume = 0.5f;

        /// The per-sound trim: the hover is a whisper, the tip chime and the comms click sit under a click.
        public static float Gain(Sfx s) => s == Sfx.UiHover ? 0.4f : s == Sfx.TipChime || s == Sfx.CommsClick ? 0.55f : 1f;

        /// Pure: the level one UI sound plays at (0..1): the cue's own volume, the trim, the UI level and the effects volume.
        public static float Level(Sfx s, float cueVolume, float uiVolume, float effects) =>
            Mathf.Clamp01(cueVolume * Gain(s) * uiVolume * Mathf.Clamp01(effects));

        static readonly bool[] busyNow = new bool[Voices];

        /// Pure: the voice to use: the first free one, else the one started longest ago.
        public static int Pick(bool[] busy, float[] startedAt)
        {
            int oldest = 0;
            for (int i = 0; i < busy.Length; i++)
            {
                if (!busy[i]) return i;
                if (startedAt[i] < startedAt[oldest]) oldest = i;
            }
            return oldest;
        }

        public static void Play(Sfx s) => Play(s, 1f, 1f);
        public static void Play(in Cue c) => Play(c.Sound, c.Volume, c.Pitch);

        public static void Play(Sfx s, float volume, float pitch)
        {
            if (s == Sfx.None || !Application.isPlaying || AudioGate.Muted) return;
            if (s == Sfx.UiHover) { if (Time.unscaledTime - lastHover < 0.06f) return; lastHover = Time.unscaledTime; }
            float level = Level(s, volume, Volume, HlGame.EffectsVolume);
            if (level <= 0.001f) return;
            if (pool[0] == null)
            {
                var go = new GameObject("ui sfx") { hideFlags = HideFlags.HideAndDontSave };
                Object.DontDestroyOnLoad(go);
                for (int i = 0; i < Voices; i++) { var a = go.AddComponent<AudioSource>(); a.playOnAwake = false; a.spatialBlend = 0f; pool[i] = a; }
            }
            for (int i = 0; i < Voices; i++) busyNow[i] = pool[i].isPlaying;
            var clip = clips[(int)s];
            if (clip == null) clip = clips[(int)s] = HlSynth.Build(s);
            // a free voice, else the oldest; a stolen voice is stopped first, so a new pitch never bends a tail still ringing on it (review S4)
            int v = Pick(busyNow, started); var src = pool[v];
            if (src.isPlaying) src.Stop();
            started[v] = Time.unscaledTime;
            src.pitch = pitch; src.PlayOneShot(clip, level);
        }
    }
}
