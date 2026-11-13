using UnityEngine;

namespace Hardlight.Runtime.Feel
{
    // Menu sounds (click, confirm, hover) for the garage, title and report. Own voice and clips, built on first use,
    // so the menus sound without the raid's HlAudio. 2D, quiet, and a hover never plays twice inside 60 ms.
    public static class UiSfx
    {
        static AudioSource src; static AudioClip click, confirm, hover, tip, comms;
        static float lastHover = -9;
        public static float Volume = 0.5f;

        public static void Play(Sfx s)
        {
            if (!Application.isPlaying || AudioGate.Muted) return;
            if (s == Sfx.UiHover) { if (Time.unscaledTime - lastHover < 0.06f) return; lastHover = Time.unscaledTime; }
            if (src == null)
            {
                var go = new GameObject("ui sfx") { hideFlags = HideFlags.HideAndDontSave };
                Object.DontDestroyOnLoad(go);
                src = go.AddComponent<AudioSource>(); src.playOnAwake = false; src.spatialBlend = 0f;
            }
            AudioClip c = s == Sfx.CommsClick ? (comms ??= HlSynth.Build(s)) : s == Sfx.TipChime ? (tip ??= HlSynth.Build(s)) : s == Sfx.UiConfirm ? (confirm ??= HlSynth.Build(s)) : s == Sfx.UiHover ? (hover ??= HlSynth.Build(s)) : (click ??= HlSynth.Build(Sfx.UiClick));
            src.PlayOneShot(c, s == Sfx.UiHover ? Volume * 0.4f : s == Sfx.TipChime || s == Sfx.CommsClick ? Volume * 0.55f : Volume);
        }
    }
}
