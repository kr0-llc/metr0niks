using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Runtime.Feel
{
    // Pure numbers behind the city bed, so the tests can read them. Everything is quiet by design: the bed sits under the fight.
    public static class AmbientMix
    {
        public const float CityVolume = 0.10f, WindVolume = 0.08f, PulseMax = 0.075f, SirenVolume = 0.16f;
        public const float CombatDuck = 0.6f, NetsightDuck = 0.65f;       // share of the bed taken away at full combat / full Netsight
        public const float SirenGapMin = 18f, SirenGapMax = 40f;
        public const float CombatRange = 90f;                              // an enemy this close (horizontally) means combat

        // The bed's gain: ducked by combat (0..1) and by the Netsight breath (0..1).
        public static float Duck(float combat, float breath) => (1f - CombatDuck * Mathf.Clamp01(combat)) * (1f - NetsightDuck * Mathf.Clamp01(breath));

        // How tense the fight is, 0..1, from the wave number and the enemies alive. Wave 1 is a murmur, wave 5 a drive.
        public static float Intensity(int wave, int alive)
        {
            if (wave <= 0) return 0f;
            float w = Mathf.Clamp01(0.15f + 0.17f * (wave - 1));
            return alive > 0 ? w : w * 0.3f;
        }

        // The low synth pulse: absent with no wave, rising with the intensity, nearly gone in Netsight.
        public static float PulseGain(float intensity, float breath) => PulseMax * Mathf.Clamp01(intensity) * (1f - 0.85f * Mathf.Clamp01(breath));

        // Its tempo (the clip's pitch): 120 bpm at rest, up to 156 at full intensity.
        public static float PulsePitch(float intensity) => 1f + 0.3f * Mathf.Clamp01(intensity);

        // A bed's final volume: its level, the combat/Netsight duck, the master, and the music's AmbienceDuck.
        public static float Bed(float volume, float duck, float master) => volume * duck * master * Mathf.Clamp01(HlAmbience.AmbienceDuck);

        public static float SirenGap(float u) => Mathf.Lerp(SirenGapMin, SirenGapMax, Mathf.Clamp01(u));

        // Smoothing: quick to rise, slow to fall (combat lingers a moment after the last enemy dies).
        public static float Ease(float cur, float target, float dt, float up, float down) =>
            target > cur ? Mathf.Min(target, cur + dt / up) : Mathf.Max(target, cur - dt / down);
    }

    // The quiet procedural ambient bed (juice pass 2): a distant traffic hum, wind, a far siren now and then, and an optional low synth pulse
    // that rises with the wave. No asset files; the loops come from HlSynth. It ducks under combat (any enemy within 90 m, or the gun firing)
    // and under Netsight (the same held breath as the rest of the audio), and rides the global master. Views only.
    public sealed class HlAmbience : MonoBehaviour
    {
        HlRunner runner; HlFeel feel;
        AudioSource city, wind, pulse;
        AudioClip cityClip, windClip, pulseClip;
        float combat, nextSiren = 12f;
        uint rng = 99173u;
        public bool PulseOn = true;
        // Multiplies the three beds' volume (1 = untouched); the music lowers it to sit over the city.
        public static float AmbienceDuck { get; set; } = 1f;

        public float Combat => combat;
        public float CityGain { get; private set; }
        public float PulseGainNow { get; private set; }

        public void Init(HlRunner r, HlFeel f)
        {
            runner = r; feel = f;
            cityClip = HlSynth.BuildBed(HlSynth.Bed.City); windClip = HlSynth.BuildBed(HlSynth.Bed.Wind); pulseClip = HlSynth.BuildBed(HlSynth.Bed.Pulse);
            city = Source("city bed", cityClip); wind = Source("wind bed", windClip); pulse = Source("combat pulse", pulseClip);
            city.Play(); wind.Play(); pulse.Play();
        }

        AudioSource Source(string name, AudioClip clip)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.clip = clip; s.loop = true; s.playOnAwake = false; s.spatialBlend = 0f; s.volume = 0f; s.dopplerLevel = 0f;
            return s;
        }

        float R() { rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5; return (rng & 0xffff) / 65535f; }

        void OnDestroy() { if (cityClip != null) Destroy(cityClip); if (windClip != null) Destroy(windClip); if (pulseClip != null) Destroy(pulseClip); }

        void Update()
        {
            if (feel == null || feel.Audio == null || city == null) return;
            float dt = Time.unscaledDeltaTime, breath = feel.Audio.Breath, master = feel.Audio.Master;
            var raid = runner.Raid;
            int me = raid != null ? Mathf.Clamp(runner.LocalIdx, 0, raid.Mechs.Count - 1) : 0;           // the mix follows my mech
            bool live = raid != null && raid.State == RaidState.Playing && !runner.Paused && !raid.Mechs[me].Dead;
            float target = 0f; int wave = 0, alive = 0;
            if (live)
            {
                var m = raid.Mechs[me]; wave = UplinkStageFeel.PulseWave(raid);   // GDD-D228: an Uplink raid's stage stands in for the wave it no longer has
                float r2 = AmbientMix.CombatRange * AmbientMix.CombatRange;
                foreach (var en in raid.Enemies)
                {
                    if (!en.Alive) continue;
                    alive++;
                    float dx = en.X - m.X, dz = en.Z - m.Z;
                    if (dx * dx + dz * dz < r2) target = 1f;
                }
                if (m.Firing) target = 1f;
            }
            combat = AmbientMix.Ease(combat, target, dt, 0.4f, 3f);
            float duck = AmbientMix.Duck(combat, breath);
            float pk = PowerFx.BreathPitch(breath);
            CityGain = AmbientMix.Bed(AmbientMix.CityVolume, duck, master); city.volume = CityGain; city.pitch = pk;
            wind.volume = AmbientMix.Bed(AmbientMix.WindVolume, duck, master); wind.pitch = pk;
            float inten = live ? AmbientMix.Intensity(wave, alive) : 0f;
            PulseGainNow = PulseOn ? AmbientMix.PulseGain(inten, breath) * master * Mathf.Clamp01(AmbienceDuck) : 0f;
            pulse.volume = Mathf.MoveTowards(pulse.volume, PulseGainNow, dt * 0.08f);                 // never a sudden thump
            pulse.pitch = AmbientMix.PulsePitch(inten) * pk;
            // a far siren, now and then, from a random bearing, only while the street is calm enough to hear it
            if (live && combat < 0.5f && (nextSiren -= dt) <= 0f)
            {
                nextSiren = AmbientMix.SirenGap(R());
                float ang = R() * Mathf.PI * 2f; var cam = runner.Cam != null ? runner.Cam.transform.position : Vector3.zero;
                feel.Audio.Play(Sfx.FarSiren, AmbientMix.SirenVolume, 0.9f + 0.2f * R(), cam + new Vector3(Mathf.Cos(ang), 0.2f, Mathf.Sin(ang)) * 170f);
            }
        }
    }
}
