using System.Collections.Generic;
using UnityEngine;

namespace Hardlight.Runtime.Feel
{
    public enum MusicCue { None, Menu, Garage, Briefing, RaidEarly, RaidMid, Boss, FinalLevel, Overtime, Extract, Victory, Defeat, Intro }   // Overtime: unused since GDD-D102, kept so the cues after it do not renumber

    // Which track plays where, as pure functions so the tests can read them. Views only: nothing here touches the sim or StateHash.
    public static class MusicPlan
    {
        public const float Fade = 1.2f, StingFade = 0.15f, NetsightDuck = 0.2f, NetsightLayer = 0.15f;
        public const float OpenCutoff = 22000f, ClosedCutoff = 850f, ClosedPitch = 0.94f, EaseRate = 6f;
        public const string Folder = "HlAudio/Music/";

        public static string File(MusicCue c) => c switch
        {
            MusicCue.Menu => "music-menu", MusicCue.Garage => "music-garage", MusicCue.Briefing => "music-briefing",
            MusicCue.RaidEarly => "music-raid-early", MusicCue.RaidMid => "music-raid-mid", MusicCue.Boss => "music-boss",
            MusicCue.FinalLevel => "music-final-level", MusicCue.Overtime => "music-overtime", MusicCue.Extract => "music-extract",
            MusicCue.Victory => "music-victory", MusicCue.Defeat => "music-defeat", MusicCue.Intro => "music-intro", _ => null
        };

        public static bool Loops(MusicCue c) => c != MusicCue.Extract && c != MusicCue.Victory && c != MusicCue.Defeat;

        // Levels 1-2 the early raid track, 3-4 the mid one, level 5 (Terminus Yard, the Warden) its own. Bosses on waves 3 and 5 of the lower
        // levels. (GDD-D102: no Overtime layer.) An Uplink raid has no waves (GDD-D228): HlMusic passes UplinkStageFeel.MusicWave, 5 from the hack.
        public static MusicCue ForRaid(int level, int wave)
        {
            if (level >= 5) return MusicCue.FinalLevel;
            if (wave == 3 || wave == 5) return MusicCue.Boss;
            return level <= 2 ? MusicCue.RaidEarly : MusicCue.RaidMid;
        }

        /// kr0 2026-12-02: a new campaign's opening has its own track (My Love MHz, Finder Keeps, from 1:25): it fades in as NEW CAMPAIGN
        /// kicks off, runs under the intro, the city map cinematic and the first garage visit, and goes when the pilot first opens the city map
        /// after the garage beats; the music is back to the screens' own tracks then. Only the opening's two screens take it.
        public const float IntroFade = 5f;
        public static MusicCue WithIntro(MusicCue cue, bool introMusic, Phase phase) =>
            introMusic && (phase == Phase.CityMap || phase == Phase.Garage || phase == Phase.Collection) ? MusicCue.Intro : cue;

        public static MusicCue ForEnd(bool died, bool climbComplete) => died ? MusicCue.Defeat : climbComplete ? MusicCue.Victory : MusicCue.Extract;

        public static MusicCue For(Phase phase, int level, int wave, bool ended, bool died, bool climbComplete)
        {
            switch (phase)
            {
                case Phase.Title: case Phase.Lobby: return MusicCue.Menu;
                case Phase.Garage: case Phase.CityMap: case Phase.RestStop: case Phase.Collection: return MusicCue.Garage;   // the op flow's map and rest stop (slice 6a)
                case Phase.Splash: return MusicCue.Briefing;
                case Phase.Report: return ForEnd(died, climbComplete);
                default: return ended ? ForEnd(died, climbComplete) : ForRaid(level, wave);
            }
        }

        // Netsight (the held breath, 0..1), kr0 2026-11-20: no track of its own. The playing music is muffled (low-pass, log-spaced cutoff,
        // smoothstepped so the first and last of the ramp are gentle) and drops a little in pitch, ducks only slightly, and a quiet synth layer
        // of beeps and modem chirps (NetsightBlips) rides on top.
        static float Smooth(float b) { b = Mathf.Clamp01(b); return b * b * (3f - 2f * b); }
        public static float CutoffHz(float breath) => OpenCutoff * Mathf.Pow(ClosedCutoff / OpenCutoff, Smooth(breath));
        public static float PitchAt(float breath) => Mathf.Lerp(1f, ClosedPitch, Smooth(breath));
        public static float DuckGain(float breath) => 1f - NetsightDuck * Mathf.Clamp01(breath);
        public static float LayerGain(float breath) => NetsightLayer * Mathf.Clamp01(breath);
        // One frame of easing toward the held breath (frame-rate independent), so a jump in the input never jumps the sound.
        public static float EaseBreath(float cur, float target, float dt) => Mathf.Lerp(cur, Mathf.Clamp01(target), 1f - Mathf.Exp(-EaseRate * Mathf.Clamp(dt, 0f, 0.1f)));

        // Blackout (GF-8): the street goes quiet, so the raid track ducks while any circle is live and recovers over one second after the last one ends.
        public const float BlackoutDuck = 0.45f, BlackoutIn = 0.3f, BlackoutOut = 1f;
        public static float BlackoutGain(float k) => 1f - BlackoutDuck * Mathf.Clamp01(k);
        // A sting (extract, win, defeat) or a screen outside the raid never ducks: the duck snaps to 0 there.
        public static float BlackoutNext(float k, bool live, bool canDuck, float dt) => canDuck ? BlackoutStep(k, live, dt) : 0f;
        public static float BlackoutStep(float k, bool live, float dt) => Mathf.MoveTowards(Mathf.Clamp01(k), live ? 1f : 0f, Mathf.Clamp(dt, 0f, 0.1f) / (live ? BlackoutIn : BlackoutOut));
    }

    // The Netsight sci-fi layer: one looping clip, generated once, no asset. Sparse pentatonic blips (sine or softened square, fast envelopes)
    // and a few modem warbles (two tones alternating fast, low-passed, soft). Deterministic (seeded System.Random), silence between, quiet.
    public static class NetsightBlips
    {
        public const int Rate = 22050, Seconds = 10;
        static readonly float[] Scale = { 880f, 1046.5f, 1318.5f, 1568f, 1760f, 2093f };

        public static float[] Samples(int seed = 20261120)
        {
            var d = new float[Rate * Seconds]; var rng = new System.Random(seed);
            const int slots = 8; float slot = (Seconds - 0.6f) / slots;
            for (int k = 0; k < slots; k++)
            {
                float t = 0.2f + k * slot + (float)rng.NextDouble() * slot * 0.5f;
                if (k % 3 == 2) Warble(d, t, 0.3f + (float)rng.NextDouble() * 0.2f, rng);
                else
                {
                    int n = 1 + rng.Next(3); bool sq = rng.Next(3) == 0;
                    for (int j = 0; j < n; j++) Blip(d, t + j * 0.11f, Scale[rng.Next(Scale.Length)], 0.04f + (float)rng.NextDouble() * 0.04f, sq);
                }
            }
            return d;
        }

        static void Blip(float[] d, float start, float f, float len, bool square)
        {
            int i0 = (int)(start * Rate), n = (int)(len * Rate);
            for (int i = 0; i < n && i0 + i < d.Length; i++)
            {
                float u = i / (float)Rate, ph = 2f * Mathf.PI * f * u;
                float v = Mathf.Sin(ph) + (square ? 0.33f * Mathf.Sin(3f * ph) + 0.2f * Mathf.Sin(5f * ph) : 0f);
                float env = Mathf.Clamp01(u * 600f) * Mathf.Exp(-u * (3f / len)) * Mathf.Clamp01((len - u) * 300f);
                d[i0 + i] += 0.45f * v * env;
            }
        }

        // FSK-like: two tones swapped every 22 ms, one-pole low-passed so it is a soft chirp not a buzz.
        static void Warble(float[] d, float start, float len, System.Random rng)
        {
            int i0 = (int)(start * Rate), n = (int)(len * Rate), step = (int)(0.022f * Rate);
            float f1 = 1300f + rng.Next(3) * 100f, f2 = 2100f + rng.Next(3) * 100f, lp = 0f, ph = 0f;
            for (int i = 0; i < n && i0 + i < d.Length; i++)
            {
                float f = ((i / step) & 1) == 0 ? f1 : f2;
                ph += 2f * Mathf.PI * f / Rate;
                lp += 0.35f * (Mathf.Sin(ph) - lp);
                float u = i / (float)n, env = Mathf.Clamp01(u * 12f) * Mathf.Clamp01((1f - u) * 12f);
                d[i0 + i] += 0.3f * lp * env;
            }
        }

        public static AudioClip Build()
        {
            var d = Samples(); var c = AudioClip.Create("hl netsight blips", d.Length, 1, Rate, false); c.SetData(d, 0); return c;
        }
    }

    // The music player: two sources that crossfade as the game state changes, a stinger for extract, win and defeat, and a Netsight layer.
    // The volume is the hl.music setting (0 = off); the master volume already rides AudioListener.volume. Reads public state only.
    public sealed class HlMusic : MonoBehaviour
    {
        public const string Key = "hl.music";
        public const float DefaultVolume = 0.7f;
        HlGame game; HlRunner run;
        AudioSource a, b, layer; bool aIsMain = true;
        readonly Dictionary<MusicCue, AudioClip> clips = new Dictionary<MusicCue, AudioClip>();
        AudioClip netsightClip;                     // the generated blip loop (NetsightBlips), built on first use
        AudioLowPassFilter lpA, lpB; float breathNow;
        bool stingDone; MusicCue sting;
        public MusicCue Current { get; private set; }
        public float MainGain { get; private set; }
        public float BlackoutK { get; private set; }     // 0 street as usual, 1 fully ducked for a live Blackout

        public static HlMusic Create(HlGame g, HlRunner r)
        {
            var m = g.gameObject.AddComponent<HlMusic>(); m.game = g; m.run = r;
            m.a = m.Source("music a", true); m.b = m.Source("music b", true); m.layer = m.Source("music netsight layer", true);
            m.lpA = m.a.gameObject.AddComponent<AudioLowPassFilter>(); m.lpB = m.b.gameObject.AddComponent<AudioLowPassFilter>();
            m.lpA.enabled = false; m.lpB.enabled = false;
            return m;
        }

        AudioSource Source(string name, bool loop)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>(); s.playOnAwake = false; s.loop = loop; s.spatialBlend = 0f; s.volume = 0f; s.ignoreListenerPause = true;
            return s;
        }

        AudioClip Clip(MusicCue c)
        {
            if (c == MusicCue.None) return null;
            if (!clips.TryGetValue(c, out var clip)) clips[c] = clip = Resources.Load<AudioClip>(MusicPlan.Folder + MusicPlan.File(c));
            return clip;
        }

        MusicCue Wanted()
        {
            var r = run != null ? run.Raid : null;
            var cue = MusicPlan.WithIntro(MusicPlan.For(game.Phase, r != null ? r.LevelNo : 1, r != null ? UplinkStageFeel.MusicWave(r) : 0, game.RaidEnded, game.LastWasDeath, game.LastClimbComplete), game.IntroMusic, game.Phase);
            if (MusicPlan.Loops(cue)) { sting = MusicCue.None; stingDone = false; }
            else
            {
                if (cue != sting) { sting = cue; stingDone = false; }
                if (stingDone) return game.Phase == Phase.Report ? MusicCue.Garage : MusicCue.None;   // played out: the report goes on under the garage track, the raid screen goes quiet
            }
            return cue;
        }

        void Update()
        {
            var want = Wanted();
            if (want != Current) Switch(want);
            var main = aIsMain ? a : b; var other = aIsMain ? b : a;
            float vol = AudioGate.Muted ? 0f : Mathf.Clamp01(game.Music);   // automated runs: no music
            float rawBreath = run != null && run.FeelLayer != null && run.FeelLayer.Audio != null ? run.FeelLayer.Audio.Breath : 0f;
            float dt = Time.unscaledDeltaTime;
            float breath = breathNow = MusicPlan.EaseBreath(breathNow, rawBreath, dt);   // extra ease on top of the breath ramp: no jump in or out
            if (breath < 0.001f) breath = breathNow = 0f;
            ApplyMuffle(breath);
            float step = dt / (Current == MusicCue.Intro ? MusicPlan.IntroFade : MusicPlan.Loops(Current) ? MusicPlan.Fade : MusicPlan.StingFade);
            MainGain = Mathf.MoveTowards(MainGain, vol * MusicPlan.DuckGain(breath), step * Mathf.Max(vol, 0.05f));
            bool live = run != null && run.Raid != null && run.Raid.Blackouts.Count > 0;
            BlackoutK = MusicPlan.BlackoutNext(BlackoutK, live, game.Phase == Phase.Raid && MusicPlan.Loops(Current), dt);
            main.volume = vol <= 0.001f ? 0f : MainGain * MusicPlan.BlackoutGain(BlackoutK);
            other.volume = Mathf.MoveTowards(other.volume, 0f, dt / MusicPlan.Fade);
            if (other.isPlaying && other.volume <= 0.001f) other.Stop();
            if (!MusicPlan.Loops(Current) && !stingDone && main.clip != null && main.time >= main.clip.length - 0.1f) { stingDone = true; main.Stop(); }
            // Netsight layer: the generated beeps and modem chirps, quiet, scaled by the breath
            float lg = vol * MusicPlan.LayerGain(breath);
            if (lg > 0.001f)
            {
                if (netsightClip == null) netsightClip = NetsightBlips.Build();
                if (layer.clip != netsightClip) layer.clip = netsightClip;
                if (!layer.isPlaying) layer.Play();
            }
            else if (layer.isPlaying) layer.Stop();
            layer.volume = lg;
        }

        // The playing music (both sources, so a crossfade keeps the same muffle) gets the low-pass and the pitch drop. Filters are off at rest.
        void ApplyMuffle(float breath)
        {
            bool on = breath > 0f;
            float cut = MusicPlan.CutoffHz(breath), pitch = MusicPlan.PitchAt(breath);
            lpA.enabled = on; lpB.enabled = on;
            if (on) { lpA.cutoffFrequency = cut; lpB.cutoffFrequency = cut; }
            a.pitch = pitch; b.pitch = pitch;
        }

        void Switch(MusicCue want)
        {
            var old = aIsMain ? a : b;
            Current = want;
            aIsMain = !aIsMain;
            var main = aIsMain ? a : b;
            var clip = Clip(want);
            if (clip == null) { main.Stop(); MainGain = 0f; return; }
            main.clip = clip; main.loop = MusicPlan.Loops(want); main.time = 0f; main.volume = 0f; MainGain = 0f; main.Play();
            if (!MusicPlan.Loops(want)) { MainGain = Mathf.Clamp01(game.Music); }   // a sting comes in at once; the old track fades under it
        }
    }
}
