using System.Collections.Generic;
using UnityEngine;

namespace Hardlight.Runtime.Feel
{
    public enum MusicCue { None, Menu, Garage, Briefing, RaidEarly, RaidMid, Boss, FinalLevel, Overtime, Extract, Victory, Defeat }   // Overtime: unused since GDD-D102, kept so the cues after it do not renumber

    // Which track plays where, as pure functions so the tests can read them. Views only: nothing here touches the sim or StateHash.
    public static class MusicPlan
    {
        public const float Fade = 1.2f, StingFade = 0.15f, NetsightDuck = 0.5f, NetsightLayer = 0.55f;
        public const string Folder = "HlAudio/Music/";

        public static string File(MusicCue c) => c switch
        {
            MusicCue.Menu => "music-menu", MusicCue.Garage => "music-garage", MusicCue.Briefing => "music-briefing",
            MusicCue.RaidEarly => "music-raid-early", MusicCue.RaidMid => "music-raid-mid", MusicCue.Boss => "music-boss",
            MusicCue.FinalLevel => "music-final-level", MusicCue.Overtime => "music-overtime", MusicCue.Extract => "music-extract",
            MusicCue.Victory => "music-victory", MusicCue.Defeat => "music-defeat", _ => null
        };

        public static bool Loops(MusicCue c) => c != MusicCue.Extract && c != MusicCue.Victory && c != MusicCue.Defeat;

        // Levels 1-2 the early raid track, 3-4 the mid one, level 5 (Terminus Yard, the Warden) its own. Bosses on waves 3 and 5 of the lower
        // levels. (GDD-D102: no Overtime layer.)
        public static MusicCue ForRaid(int level, int wave)
        {
            if (level >= 5) return MusicCue.FinalLevel;
            if (wave == 3 || wave == 5) return MusicCue.Boss;
            return level <= 2 ? MusicCue.RaidEarly : MusicCue.RaidMid;
        }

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

        // Netsight (the held breath, 0..1): the raid track ducks and the Netsight track fades in under it.
        public static float DuckGain(float breath) => 1f - NetsightDuck * Mathf.Clamp01(breath);
        public static float LayerGain(float breath) => NetsightLayer * Mathf.Clamp01(breath);

        // Blackout (GF-8): the street goes quiet, so the raid track ducks while any circle is live and recovers over one second after the last one ends.
        public const float BlackoutDuck = 0.45f, BlackoutIn = 0.3f, BlackoutOut = 1f;
        public static float BlackoutGain(float k) => 1f - BlackoutDuck * Mathf.Clamp01(k);
        // A sting (extract, win, defeat) or a screen outside the raid never ducks: the duck snaps to 0 there.
        public static float BlackoutNext(float k, bool live, bool canDuck, float dt) => canDuck ? BlackoutStep(k, live, dt) : 0f;
        public static float BlackoutStep(float k, bool live, float dt) => Mathf.MoveTowards(Mathf.Clamp01(k), live ? 1f : 0f, Mathf.Clamp(dt, 0f, 0.1f) / (live ? BlackoutIn : BlackoutOut));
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
        AudioClip netsightClip;
        bool stingDone; MusicCue sting;
        public MusicCue Current { get; private set; }
        public float MainGain { get; private set; }
        public float BlackoutK { get; private set; }     // 0 street as usual, 1 fully ducked for a live Blackout

        public static HlMusic Create(HlGame g, HlRunner r)
        {
            var m = g.gameObject.AddComponent<HlMusic>(); m.game = g; m.run = r;
            m.a = m.Source("music a", true); m.b = m.Source("music b", true); m.layer = m.Source("music netsight layer", true);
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
            var cue = MusicPlan.For(game.Phase, r != null ? r.LevelNo : 1, r != null ? r.Wave : 0, game.RaidEnded, game.LastWasDeath, game.LastClimbComplete);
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
            float breath = run != null && run.FeelLayer != null && run.FeelLayer.Audio != null ? run.FeelLayer.Audio.Breath : 0f;
            float dt = Time.unscaledDeltaTime;
            float step = dt / (MusicPlan.Loops(Current) ? MusicPlan.Fade : MusicPlan.StingFade);
            MainGain = Mathf.MoveTowards(MainGain, vol * MusicPlan.DuckGain(breath), step * Mathf.Max(vol, 0.05f));
            bool live = run != null && run.Raid != null && run.Raid.Blackouts.Count > 0;
            BlackoutK = MusicPlan.BlackoutNext(BlackoutK, live, game.Phase == Phase.Raid && MusicPlan.Loops(Current), dt);
            main.volume = vol <= 0.001f ? 0f : MainGain * MusicPlan.BlackoutGain(BlackoutK);
            other.volume = Mathf.MoveTowards(other.volume, 0f, dt / MusicPlan.Fade);
            if (other.isPlaying && other.volume <= 0.001f) other.Stop();
            if (!MusicPlan.Loops(Current) && !stingDone && main.clip != null && main.time >= main.clip.length - 0.1f) { stingDone = true; main.Stop(); }
            // Netsight layer
            float lg = vol * MusicPlan.LayerGain(breath);
            if (lg > 0.001f)
            {
                if (netsightClip == null) netsightClip = Resources.Load<AudioClip>("HlAudio/Music/music-netsight");
                if (layer.clip != netsightClip) layer.clip = netsightClip;
                if (!layer.isPlaying && netsightClip != null) layer.Play();
            }
            else if (layer.isPlaying) layer.Stop();
            layer.volume = lg;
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
