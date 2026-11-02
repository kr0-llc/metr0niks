using UnityEngine;

namespace Hardlight.Runtime.Feel
{
    // Plays the synthesised clips: a pool of voices (oldest stolen when all are busy), world sounds partly 3D so
    // direction reads, interface sounds 2D. Small pitch jitter so repeats don't machine-gun (except the grades,
    // which must sound the same every time to teach the timing). The ring hum has its own voice so a release cuts it.
    public sealed class HlAudio : MonoBehaviour
    {
        public const int Voices = 20;
        public float Master = 0.8f;
        AudioClip[] clips;
        readonly AudioSource[] pool = new AudioSource[Voices];
        readonly float[] started = new float[Voices];
        AudioSource hum;
        uint rng = 12345u;

        public void Init()
        {
            clips = HlSynth.BuildAll();
            for (int i = 0; i < Voices; i++) pool[i] = Voice("voice " + i);
            hum = Voice("ring hum");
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
            if (sfx == Sfx.RingHum) { hum.clip = clips[(int)sfx]; hum.volume = volume * Master; hum.pitch = 1; hum.spatialBlend = 0; hum.Play(); return; }
            bool fixedPitch = sfx == Sfx.Perfect || sfx == Sfx.Good || sfx == Sfx.Miss || sfx == Sfx.Combo;
            int pick = 0; float oldest = float.MaxValue;
            for (int i = 0; i < Voices; i++)
            {
                if (!pool[i].isPlaying) { pick = i; oldest = -1; break; }
                if (started[i] < oldest) { oldest = started[i]; pick = i; }
            }
            var s = pool[pick]; started[pick] = Time.unscaledTime;
            s.clip = clips[(int)sfx];
            s.volume = Mathf.Clamp01(volume) * Master;
            s.pitch = pitch * (fixedPitch ? 1f : 1f + Jitter() * 0.06f);
            if (at.HasValue) { s.transform.position = at.Value; s.spatialBlend = 0.55f; }
            else { s.transform.localPosition = Vector3.zero; s.spatialBlend = 0f; }
            s.Play();
        }

        public void StopHum() { if (hum != null && hum.isPlaying) hum.Stop(); }
    }
}
