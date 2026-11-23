using System.Collections.Generic;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Feel
{
    // Smarter mobs, feel layer (GDD-D145, D146, D147; kr0 2026-11-19: "I can just stand in a single spot and shoot", "the walker is running too slow",
    // "the juggernaut is still way too easy"). Views only: everything here reads sim events and sim state (Enemy.State/T/Sq/Head, Mech.Camping/CampX/CampZ,
    // Raid.SprintTelling/Sprinting) and writes nothing back; the sim never waits for an effect. Government red (and hazard amber for a walker's run)
    // for every threat; crew pink and cyan are never used here (art/style/hardlight-ink.md).
    //   Camping (Camping B 1/0): (ring hidden by default, kr0 2026-11-21, MobFeel.CampRingVisible) a dashed red ring at the anchor for every camping mech, brighter on my own, fading in and out; my own onset is one low "marked" tone.
    //   Flanker (Enemy.Sq 4, a drone that took the slot behind a camping pilot's aim): a red chevron at my feet pointing at it, pulsing while it winds up.
    //   Cover and peek (SquadMove B 1 / 2): a duck is a faint whoosh; a peek is a faint whoosh and a short lamp flicker (two blinks, under 6 Hz, never past 0.4).
    //   Walker sprint (WalkerSprintTell, WalkerSprint): the rising engine (Sfx.SprintRev) over the 0.7 s tell and the run, dust kicked at the paws while it
    //                 stands, a launch ring of dust and a dust trail while it runs. The amber lane on the ground and the pose are GroundTells' and EnemyView's.
    //   Walker stomp (WalkerStompTell): the groan (Sfx.StompWarn, pitched to the 0.6 s tell) and a gather of dust; the ring is GroundTells', the wave EventViewsFx's.
    //   Juggernaut hurl (BossHurlTell, BossHurl): the warning tone (Sfx.ThrowWarn pitched to the 1.2 s tell, locking with the ring), rubble ripped up at the
    //                 boss's feet, the heavy whoosh at the release. The ring, the arc and the slab in flight are ThrowFx's.
    //   Drone call (BossTell B 6): the roar at the boss; the two bands the drones land in are GroundTells'.
    //   Walker pack (GDD-D149): a walker going to lurk (SquadMove B 5) settles out of sight with a low hydraulic exhale and a little dust, once per lurk, so a
    //                 roof camper hears the pack slink off without seeing it; its rush (B 6) is the sprint's own tell and lane (WalkerSprintTell, same tick);
    //                 the pack's call (BossCall X2 2) is a radio squelch pitched down and a red flare over the calling walker. No new sounds (the table is full).
    //   Weak point (GDD-D153 (8) reworked, kr0 2026-11-20 19:31 ET: "pulsing yellow diamond on the mob ... scaled so small mobs like ticks stay readable ...
    //                 juiced so it is not spammy"): one persistent diamond per marked mob (Enemy.Exposed, a boss shows none: its core and WEAK POINT! stay), in the
    //                 weak-point yellow (HlHud.Hazard, the boss's own colour; no crew pink), a pool of the sim's cap (6), never one per hit. It breathes at 1 Hz,
    //                 fades in over 0.4 s once the mob has landed, shrinks out over 0.15 s when it dies; a hit by a mech brightens the same diamond for 0.12 s and
    //                 the pilot's own hit voices one quiet Sfx.Mark (0.25 s apart, 0.6 s per mob). Reduced effects: steady, no brighten, quieter.
    // Every sound goes through HlAudio.Play (so AudioGate.Muted silences an automated run) and is placed at the machine that makes it; nothing loops except the
    // clip itself, and no music is touched.

    /// Pure numbers behind the smarter mobs' looks and their caps; the EditMode tests read them.
    public static class MobFeel
    {
        public static bool CampRingVisible = false;                    // kr0 2026-11-21: the camping ring is hidden from the player (the sim rule and its tone stay); tests and dev can turn it on
        public const float CampRingR = HlTune.CampBox;                 // the ring is the box the sim reads a camper in
        public const int MaxCampRings = 4, MaxChevrons = 2, RingSegments = 48, MaxPeekers = 6;
        public const float PeekSeconds = 0.35f, PeekHz = 5f, PeekMax = 0.4f, PeekFloor = 0.05f;   // two blinks, never above 0.4, never past 5 Hz
        public const float PawEvery = 0.2f, TrailEvery = 0.12f, CullMetres = 140f;
        public const float ChevronRangeK = 3.2f;                        // drones within this many DroneRange of my mech get a chevron
        public const float ChevronReach = 1.3f, ChevronHalf = 0.9f, ChevronDepth = 0.9f;
        public const float CallBandLo = HlRoster.CallLo, CallBandHi = HlRoster.CallHi;
        public const float HurlPitch = HlRoster.ThrowTell / HlRoster.HurlTell;   // ThrowWarn is as long as a thrown drone's tell: stretched to the hurl's 1.2 s, its lock chirp lands on the ring's lock
        public const float StompPitch = HlWarden.StompTell / HlTune.StompTell;   // StompWarn is the Warden's 1 s groan: squeezed into the walker's 0.6 s tell

        /// The blink of a drone's lamp that has just popped out, at age seconds since the peek began (a one-shot ExtraFlash for its view).
        public static float PeekFlash(float age, bool reduced)
        {
            if (age < 0f || age >= PeekSeconds) return 0f;
            if (reduced) return 0.15f;
            return Mathf.Sin(age * PeekHz * 2f * Mathf.PI) >= 0f ? PeekMax : PeekFloor;
        }

        /// The camp ring's alpha over time: a slow breath, flat under reduced effects.
        public static float CampAlpha(float time, bool reduced) => reduced ? 0.4f : 0.3f + 0.15f * (0.5f + 0.5f * Mathf.Sin(time * 2.2f));

        /// The chevron's three points (base left, tip, base right) round centre c, pointing outward along bearing (a yaw; forward is (sin, cos)) at radius.
        public static void ChevronPoints(Vector3 c, float bearing, float radius, Vector3[] p)
        {
            var dir = new Vector3(Mathf.Sin(bearing), 0f, Mathf.Cos(bearing)); var side = new Vector3(dir.z, 0f, -dir.x);
            var b = c + dir * radius;
            p[0] = b - dir * ChevronDepth * 0.5f - side * ChevronHalf; p[1] = b + dir * ChevronDepth * 0.5f; p[2] = b - dir * ChevronDepth * 0.5f + side * ChevronHalf;
        }

        // ---- the weak-point diamond (GDD-D153 (8) reworked): one persistent, pulsing, weak-point yellow diamond over each marked mob
        /// The diamond's colour: the boss weak point's hazard yellow, a little lightened (kr0: a Plans weak point looks like every other weak point).
        public static Color WeakTickColour => Color.Lerp(HlHud.Hazard, Color.white, 0.35f);
        public const int MaxWeakMarks = Metr0niks.Core.Stops.PlansCap;   // the pool is the sim's cap: at most this many marked mobs live, so never an object per hit
        public const float WeakHalfMin = 0.9f, WeakHalfMax = 2.4f, WeakWidth = 0.28f, WeakHeightAt = 0.75f;   // half size metres (clamp(R x 0.5)), outline width (0.16 read thin over a dark hull in the 2026-11-21 play check), the diamond hangs at 0.75 H
        public const float WeakMinPx = 12f, WeakRefHeight = 1080f;       // at least 12 px of half size at 1080p, scaled by the screen's height
        public const float WeakPull = 0.4f;   // play check 2026-11-21: at 0.75 H the diamond sat inside the mob's body and the hull hid it; it is drawn this far past the mob's radius toward the camera
        public const float WeakHz = 1f, WeakAlphaLo = 0.55f, WeakSizePulse = 0.08f, WeakSteadyAlpha = 0.8f;
        public const float WeakFadeIn = 0.4f, WeakFadeOut = 0.15f, WeakHitTime = 0.12f, WeakHitWhite = 0.35f;
        public const float WeakGlobalGap = 0.5f, WeakMobGap = 0.6f, WeakVolume = 0.25f, WeakVolumeReduced = 0.15f;

        /// True when this mob shows a diamond: marked (Enemy.Exposed) and not a boss (a boss keeps its core and its WEAK POINT! banner).
        public static bool Marked(Enemy e) => e != null && e.Exposed && e.Kind != EnemyKind.Boss;

        /// Where the diamond is drawn: the point at 0.75 H pulled toward the camera by the mob's radius plus WeakPull, so the body never covers it
        /// (the screen position barely moves; the size is still taken at this point).
        public static Vector3 WeakAnchor(Vector3 body, Vector3 camPos, float r)
        {
            var d = camPos - body; float len = d.magnitude;
            return len < 1e-3f ? body : body + d * (Mathf.Min(r + WeakPull, 0.5f * len) / len);
        }

        /// The diamond's base half size (metres) for a mob of radius r: half the radius, clamped so a Tick's still reads and the Warden's stays a mark.
        public static float WeakTickBase(float r) => Mathf.Clamp(r * 0.5f, WeakHalfMin, WeakHalfMax);

        /// The half size with the screen floor: never under WeakMinPx (at 1080p, scaled by screenHeight/1080) at this distance and field of view (degrees).
        public static float WeakHalf(float r, float distance, float fovDeg, float screenHeight)
        {
            float h = WeakTickBase(r);
            if (distance <= 0f || fovDeg <= 0f || screenHeight <= 0f) return h;
            float pxPerMetre = screenHeight / (2f * distance * Mathf.Tan(fovDeg * 0.5f * Mathf.Deg2Rad));
            float floor = WeakMinPx * (screenHeight / WeakRefHeight) / pxPerMetre;
            return Mathf.Max(h, floor);
        }

        /// The 1 Hz breath at clock t: 0..1 (a sine); the alpha and the size follow it.
        public static float WeakBreath(float t) => 0.5f - 0.5f * Mathf.Cos(t * 2f * Mathf.PI * WeakHz);

        /// The diamond's alpha: the fade-in since it landed (0.4 s) times the breath (0.55 to 1); steady 0.8 under reduced effects.
        public static float WeakAlpha(float landedAge, float t, bool reduced)
        {
            float fade = Mathf.Clamp01(landedAge / WeakFadeIn);
            return fade * (reduced ? WeakSteadyAlpha : Mathf.Lerp(WeakAlphaLo, 1f, WeakBreath(t)));
        }

        /// The half size at clock t: plus or minus 8% with the breath; no pulse under reduced effects.
        public static float WeakSize(float half, float t, bool reduced) => reduced ? half : half * (1f + WeakSizePulse * (2f * WeakBreath(t) - 1f));

        /// The hit's brighten at `since` seconds after a mech's hit: 1 fading to 0 over 0.12 s; none under reduced effects.
        public static float WeakHit(float since, bool reduced) => reduced || since < 0f || since >= WeakHitTime ? 0f : 1f - since / WeakHitTime;

        /// The shrink-out scale `since` seconds after the mob died: 1 down to 0 over 0.15 s.
        public static float WeakOut(float since) => since <= 0f ? 1f : since >= WeakFadeOut ? 0f : 1f - since / WeakFadeOut;

        /// The diamond's colour: the weak-point yellow, 0.35 toward white while a hit lights it, at this alpha.
        public static Color WeakColour(float hit, float alpha) { var c = Color.Lerp(WeakTickColour, Color.white, WeakHitWhite * Mathf.Clamp01(hit)); c.a = alpha; return c; }

        /// True when the pilot's hit may voice the mark: this mob's last one was WeakMobGap ago or more (the global gap is the RateGate's).
        public static bool WeakMayVoice(float sinceLastForMob) => sinceLastForMob >= WeakMobGap;

        /// Chevron alpha: steady while the flanker waits for its turn, a 4 Hz beat while it winds up its shot.
        public static float ChevronAlpha(bool winding, float time, bool reduced) => winding && !reduced ? 0.55f + 0.4f * (Mathf.Sin(time * 4f * 2f * Mathf.PI) >= 0f ? 1f : 0f) : 0.6f;
    }

    /// Event to cue for the smarter mobs. The generic cue table is silent for these events (FeelCues.For returns default when Owns is true): MobAiFx plays these
    /// cues itself, at the machine that makes them. Proportional: a tell is as loud as the hit it warns of, a duck or a peek barely a breath.
    public static class MobCues
    {
        /// True for the events MobAiFx (and the views that listen beside it) own: the generic table says nothing for them.
        public static bool Owns(in HlEvent e)
        {
            switch (e.Type)
            {
                case HlEv.SquadMove: case HlEv.Camping: case HlEv.WalkerSprintTell: case HlEv.WalkerSprint: case HlEv.WalkerStompTell: case HlEv.BossHurlTell: case HlEv.BossHurl: return true;
                case HlEv.BossTell: return e.B == 6;                  // the drone call's roar (the quake and the leap keep the roster's cues)
                case HlEv.BossCall: return e.X2 >= 0.5f;               // the call's drones: they land with their own EnemyLanded; the boss does not roar twice
                default: return false;
            }
        }

        public static Cue SprintTell => new Cue { Sound = Sfx.SprintRev, Volume = 0.85f, Pitch = 1f, Trauma = 0.04f, World = true, Gap = 0.1f };
        public static Cue StompTell => new Cue { Sound = Sfx.StompWarn, Volume = TellLoud.Bash, Pitch = MobFeel.StompPitch, Trauma = 0.03f, World = true, Gap = 0.1f };
        public static Cue HurlTell => new Cue { Sound = Sfx.ThrowWarn, Volume = TellLoud.Lock * 0.95f, Pitch = MobFeel.HurlPitch, Trauma = 0.1f, World = true };
        public static Cue HurlRelease => new Cue { Sound = Sfx.ThrowWhoosh, Volume = 0.95f, Pitch = 0.55f, Burst = Burst.Steam, Count = 8, Trauma = 0.1f, World = true };
        public static Cue CallRoar => new Cue { Sound = Sfx.BossRoar, Volume = 0.95f, Pitch = 0.85f, Burst = Burst.RedFlare, Count = 3, Trauma = 0.18f, World = true };
        public static Cue CampOnset => new Cue { Sound = Sfx.Mark, Volume = 0.5f, Pitch = 0.55f, Gap = 1f };
        public static Cue Duck => new Cue { Sound = Sfx.Whoosh, Volume = 0.12f, Pitch = 2.1f, World = true, Gap = 0.15f };
        public static Cue Peek => new Cue { Sound = Sfx.Whoosh, Volume = 0.16f, Pitch = 1.8f, World = true, Gap = 0.15f };
        public static Cue Lurk => new Cue { Sound = Sfx.GripHiss, Volume = 0.14f, Pitch = 0.55f, Burst = Burst.Dust, Count = 3, World = true, Gap = 0.4f };   // GDD-D149: a breath, not a threat
        public static Cue PackCall => new Cue { Sound = Sfx.CommsClick, Volume = 0.6f, Pitch = 0.7f, Burst = Burst.RedFlare, Count = 2, Trauma = 0.03f, World = true, Gap = 1f };   // GDD-D149: the pack radios it in
        public static Cue WeakHit(bool reduced) => new Cue { Sound = Sfx.Mark, Volume = reduced ? MobFeel.WeakVolumeReduced : MobFeel.WeakVolume, Pitch = 1.8f, World = true, Gap = MobFeel.WeakGlobalGap };   // GDD-D153 (8): a quiet tick under a hit's own impact, 0.5 s apart (and 0.6 s per mob, MobAiFx)
        public static Cue StompBlow => new Cue { Sound = Sfx.Boom, Volume = 0.8f, Pitch = 1.35f, Burst = Burst.DustRing, Count = 8, Trauma = 0.22f, World = true, Gap = 0.08f };
    }

    /// The smarter mobs' feel piece. Created by GroundTells (which every sim event already reaches) so the feel layer needs no new hook; feel may be null in tests.
    public sealed class MobAiFx : MonoBehaviour
    {
        HlRunner runner; HlFeel feel; Raid seenRaid;
        readonly RateGate gate = new RateGate();
        sealed class CampRing { public LineRenderer Lr; public float A; public Vector2 At; public bool Has; }
        readonly CampRing[] camp = new CampRing[MobFeel.MaxCampRings];
        readonly List<LineRenderer> chevrons = new List<LineRenderer>();
        struct Peek { public int Id; public float Age; }
        readonly List<Peek> peeks = new List<Peek>();
        readonly Dictionary<int, int> beats = new Dictionary<int, int>();
        readonly Vector3[] ringBuf = new Vector3[MobFeel.RingSegments], chevBuf = new Vector3[3];
        static Vector3[] unit;
        Material dashMat, lineMat; Texture2D dots;
        int prevSprinters;

        public int CampWarnings { get; private set; }
        public int Peeks { get; private set; }
        public int Ducks { get; private set; }
        public int SprintTells { get; private set; }
        public int SprintStarts { get; private set; }
        public int StompTells { get; private set; }
        public int HurlTells { get; private set; }
        public int Hurls { get; private set; }
        public int Calls { get; private set; }
        public int Lurks { get; private set; }
        public int Rushes { get; private set; }
        public int PackCalls { get; private set; }
        public int WeakHits { get; private set; }    // a mech's hit on a marked mob (it brightens that mob's diamond)
        public int WeakVoiced { get; private set; }   // ... of which voiced the mark
        // One diamond per marked mob, keyed by the mob's id (0: free): Landed counts seconds since it touched down, Dead seconds since it died (-1 alive).
        sealed class WeakMark { public LineRenderer Lr; public int Id; public float Landed, Dead = -1f, Hit = 99f, LastVoice = -99f, Half; public Vector3 At; public bool Seen; }
        readonly WeakMark[] weak = new WeakMark[MobFeel.MaxWeakMarks];
        readonly Vector3[] diaBuf = new Vector3[4];
        float weakClock;
        public int ActiveWeakMarks { get { int n = 0; foreach (var w in weak) if (w != null && w.Id != 0 && w.Lr != null && w.Lr.gameObject.activeSelf) n++; return n; } }
        /// <summary>The diamond's current half size (metres) and alpha for a mob id, for the tests; 0 when it has none.</summary>
        public float WeakHalfOf(int id) { foreach (var w in weak) if (w != null && w.Id == id) return w.Half; return 0f; }
        public float WeakAlphaOf(int id) { foreach (var w in weak) if (w != null && w.Id == id && w.Lr != null) return w.Lr.startColor.a; return 0f; }
        public float WeakHitOf(int id) { foreach (var w in weak) if (w != null && w.Id == id) return w.Hit; return 99f; }
        readonly HashSet<int> lurkers = new HashSet<int>();   // walkers whose lurk was voiced; a fresh spot in the same lurk is silent
        public int ActiveCampRings { get { int n = 0; foreach (var c in camp) if (c != null && c.Lr != null && c.Lr.gameObject.activeSelf) n++; return n; } }
        public int ActiveChevrons { get { int n = 0; foreach (var c in chevrons) if (c != null && c.gameObject.activeSelf) n++; return n; } }
        public int Peeking => peeks.Count;

        public void Init(HlRunner r, HlFeel f) { runner = r; feel = f; }

        int LocalIdx => runner != null ? runner.LocalIdx : 0;

        public void Clear()
        {
            foreach (var c in camp) if (c != null) { c.A = 0f; c.Has = false; if (c.Lr != null) c.Lr.gameObject.SetActive(false); }
            foreach (var c in chevrons) if (c != null) c.gameObject.SetActive(false);
            peeks.Clear(); beats.Clear(); lurkers.Clear(); prevSprinters = 0;
            foreach (var w in weak) if (w != null) Free(w);
            if (feel != null && feel.Audio != null) feel.Audio.Stop(Sfx.SprintRev);
        }

        // ---- the events

        public void OnSim(in HlEvent e, Raid raid)
        {
            if (raid == null) return;
            switch (e.Type)
            {
                case HlEv.Camping:
                    if (e.B == 1 && e.A == LocalIdx) { CampWarnings++; PlayFlat(MobCues.CampOnset); }
                    break;
                case HlEv.SquadMove:
                    if (e.B == 1) { Ducks++; Play(MobCues.Duck, DroneAt(raid, e.A, e)); }
                    else if (e.B == 2)
                    {
                        Peeks++; Play(MobCues.Peek, DroneAt(raid, e.A, e));
                        if (peeks.Count < MobFeel.MaxPeekers) peeks.Add(new Peek { Id = e.A, Age = 0f });
                    }
                    else if (e.B == 5)
                    {   // GDD-D149: once per lurk (a new spot or the back-off inside one lurk is the same slink), at the walker
                        var w = Find(raid, e.A);
                        if (w != null && w.Kind == EnemyKind.Walker && lurkers.Add(e.A)) { Lurks++; Play(MobCues.Lurk, new Vector3(w.X, w.Y + 0.3f, w.Z)); }
                    }
                    else if (e.B == 6) { Rushes++; lurkers.Remove(e.A); }   // the rush is voiced by its WalkerSprintTell
                    break;
                case HlEv.EnemyHit:
                    if (e.B >= 0)
                    {   // GDD-D153 (8): a mech's hit on a marked mob brightens its own diamond; a killing hit is the death's (the diamond shrinks out)
                        var hit = Find(raid, e.A);
                        if (MobFeel.Marked(hit)) WeakHit(hit, e.B == LocalIdx);
                    }
                    break;
                case HlEv.WalkerSprintTell:
                    SprintTells++; Play(MobCues.SprintTell, new Vector3(e.X, e.Y, e.Z));
                    break;
                case HlEv.WalkerSprint:
                    SprintStarts++;
                    if (feel != null && feel.Bursts != null)
                    {
                        var at = new Vector3(e.X, e.Y, e.Z);
                        feel.Bursts.Floor(at.y - 0.5f); feel.Bursts.Emit(Burst.DustRing, at + Vector3.up * 0.2f, 10, Vector3.zero, 1.6f);   // the launch
                    }
                    break;
                case HlEv.WalkerStompTell:
                    StompTells++; Play(MobCues.StompTell, new Vector3(e.X, e.Y, e.Z));
                    if (feel != null && feel.Bursts != null) { feel.Bursts.Floor(e.Y - 0.5f); feel.Bursts.Emit(Burst.Dust, new Vector3(e.X, e.Y + 0.3f, e.Z), 4, Vector3.zero, 2f); }   // it gathers itself
                    break;
                case HlEv.BossHurlTell:
                    if (e.B >= 0)
                    {
                        HurlTells++; var boss = Find(raid, e.A);
                        var at = boss != null ? new Vector3(boss.X, boss.Y, boss.Z) : new Vector3(e.X, e.Y, e.Z);
                        var c = MobCues.HurlTell; if (e.B != LocalIdx) c.Volume *= 0.8f;    // a partner's ring is a warning to them first
                        Play(c, at);
                        if (feel != null && feel.Bursts != null && boss != null)
                        {   // the slab is ripped out of the road in front of it: chips and a cloud
                            var rip = at + new Vector3(Mathf.Sin(boss.Head), 0f, Mathf.Cos(boss.Head)) * (boss.R + 2f);
                            feel.Bursts.Floor(rip.y - 0.5f); feel.Bursts.Emit(Burst.Chips, rip + Vector3.up * 0.5f, 10, Vector3.down, 1.2f); feel.Bursts.Emit(Burst.Dust, rip, 8, Vector3.zero, 3f);
                        }
                    }
                    break;
                case HlEv.BossHurl:
                    Hurls++;
                    if (feel != null && feel.Audio != null) feel.Audio.Stop(Sfx.ThrowWarn);
                    Play(MobCues.HurlRelease, new Vector3(e.X, e.Y, e.Z));
                    break;
                case HlEv.BossCall:
                    if (e.X2 >= 1.5f)
                    {   // GDD-D149: the pack's call, over the lowest-Id lurker
                        PackCalls++; var w = Find(raid, e.A);
                        Play(MobCues.PackCall, w != null ? new Vector3(w.X, w.Y + w.H, w.Z) : new Vector3(e.X, e.Y + 4f, e.Z));
                    }
                    break;
                case HlEv.BossTell:
                    if (e.B == 6)
                    {
                        Calls++; var boss = Find(raid, e.A);
                        Play(MobCues.CallRoar, boss != null ? new Vector3(boss.X, boss.Y + boss.H * 0.6f, boss.Z) : new Vector3(e.X, e.Y, e.Z));
                    }
                    break;
            }
        }

        // ---- the weak-point diamonds (one per marked mob, never one per hit)

        WeakMark SlotFor(int id, bool make)
        {
            int free = -1;
            for (int i = 0; i < weak.Length; i++)
            {
                if (weak[i] != null && weak[i].Id == id) return weak[i];
                if (free < 0 && (weak[i] == null || weak[i].Id == 0)) free = i;
            }
            if (!make || free < 0) return null;
            var w = weak[free];
            if (w == null)
            {
                EnsureMats();
                var lr = new GameObject("weak point").AddComponent<LineRenderer>(); lr.transform.SetParent(transform, false);
                lr.sharedMaterial = lineMat; lr.useWorldSpace = true; lr.loop = true; lr.positionCount = 4; lr.shadowCastingMode = ShadowCastingMode.Off; lr.numCornerVertices = 1;
                lr.widthMultiplier = MobFeel.WeakWidth; lr.gameObject.SetActive(false);
                w = weak[free] = new WeakMark { Lr = lr };
            }
            w.Id = id; w.Landed = 0f; w.Dead = -1f; w.Hit = 99f; w.LastVoice = -99f; w.Half = 0f; w.Seen = true;
            return w;
        }

        static void Free(WeakMark w) { w.Id = 0; w.Dead = -1f; w.Landed = 0f; w.Hit = 99f; w.Seen = false; if (w.Lr != null) w.Lr.gameObject.SetActive(false); }

        // A mech's hit on a marked mob: its diamond brightens for 0.12 s; the pilot's own hit voices one quiet mark (0.25 s apart overall, 0.6 s per mob).
        void WeakHit(Enemy mob, bool mine)
        {
            var w = SlotFor(mob.Id, false); WeakHits++;
            if (w == null) return;
            if (!FeelSettings.Reduced) w.Hit = 0f;
            if (!mine || feel == null || feel.Audio == null) return;
            float now = Time.unscaledTime;
            if (!MobFeel.WeakMayVoice(now - w.LastVoice) || !gate.Pass((int)Sfx.Mark, now, MobFeel.WeakGlobalGap)) return;
            w.LastVoice = now; WeakVoiced++;
            var c = MobCues.WeakHit(FeelSettings.Reduced);
            feel.Audio.Play(c.Sound, c.Volume, c.Pitch, new Vector3(mob.X, mob.CentreY, mob.Z));
        }

        // Once a frame: every living marked mob has its diamond (hidden while it drops in, fading in once it has landed); a diamond whose mob is gone
        // shrinks out over 0.15 s and frees its slot.
        void TickWeak(float dt, Raid raid)
        {
            bool reduced = FeelSettings.Reduced; weakClock += dt;
            foreach (var w in weak) if (w != null) w.Seen = false;
            var cam = runner != null ? runner.Cam : null;
            float fov = cam != null ? cam.fieldOfView : 60f, sh = Screen.height > 0 ? Screen.height : MobFeel.WeakRefHeight;
            for (int i = 0; i < raid.Enemies.Count; i++)
            {
                var e = raid.Enemies[i];
                if (!e.Alive || !MobFeel.Marked(e)) continue;
                var w = SlotFor(e.Id, true);
                if (w == null) continue;
                w.Seen = true; w.Dead = -1f;
                if (e.Dropping) { w.Landed = 0f; if (w.Lr.gameObject.activeSelf) w.Lr.gameObject.SetActive(false); continue; }
                w.Landed += dt; if (w.Hit < 99f) w.Hit += dt;
                w.At = new Vector3(e.X, e.Y + MobFeel.WeakHeightAt * e.H, e.Z);
                if (cam != null) w.At = MobFeel.WeakAnchor(w.At, cam.transform.position, e.R);
                float dist = cam != null ? Vector3.Distance(cam.transform.position, w.At) : 0f;
                w.Half = MobFeel.WeakHalf(e.R, dist, fov, sh);
                float t = weakClock + e.Id * 0.37f;   // a little apart, so a group does not blink as one
                PlaceWeak(w, cam, MobFeel.WeakSize(w.Half, t, reduced), MobFeel.WeakAlpha(w.Landed, t, reduced), 1f);
            }
            foreach (var w in weak)
            {
                if (w == null || w.Id == 0 || w.Seen) continue;
                if (w.Dead < 0f) w.Dead = 0f; else w.Dead += dt;
                if (w.Dead >= MobFeel.WeakFadeOut || !w.Lr.gameObject.activeSelf) { Free(w); continue; }
                float k = MobFeel.WeakOut(w.Dead);
                PlaceWeak(w, cam, w.Half * k, MobFeel.WeakAlpha(1f, weakClock, reduced) * k, 1f);
            }
        }

        // A diamond facing the camera (its corners left, up, right, down across the camera's own axes), at w.At.
        void PlaceWeak(WeakMark w, Camera cam, float half, float alpha, float scale)
        {
            Vector3 right = Vector3.right, up = Vector3.up;
            if (cam != null) { right = cam.transform.right; up = cam.transform.up; }
            else { var dir = w.At - Focus(w.At); dir.y = 0f; if (dir.sqrMagnitude > 1e-4f) right = new Vector3(dir.z, 0f, -dir.x).normalized; }
            float s = half * scale;
            diaBuf[0] = w.At - right * s; diaBuf[1] = w.At + up * s; diaBuf[2] = w.At + right * s; diaBuf[3] = w.At - up * s;
            w.Lr.SetPositions(diaBuf);
            w.Lr.startColor = w.Lr.endColor = MobFeel.WeakColour(MobFeel.WeakHit(w.Hit, FeelSettings.Reduced), alpha);
            if (!w.Lr.gameObject.activeSelf) w.Lr.gameObject.SetActive(true);
        }

        static Enemy Find(Raid raid, int id) { for (int i = 0; i < raid.Enemies.Count; i++) if (raid.Enemies[i].Id == id && raid.Enemies[i].Alive) return raid.Enemies[i]; return null; }

        static Vector3 DroneAt(Raid raid, int id, in HlEvent e)
        {
            var d = Find(raid, id);
            return d != null ? new Vector3(d.X, d.CentreY, d.Z) : new Vector3(e.X, e.Y, e.Z);
        }

        Vector3 Focus(Vector3 fallback) => runner != null && runner.Chase != null ? runner.Chase.Pivot : fallback;

        // A cue at a point: its sound by distance (as HlFeel plays a world cue), its trauma by the same falloff, its burst there.
        void Play(Cue c, Vector3 at)
        {
            if (feel == null) return;
            float fall = FeelCues.Falloff(Vector3.Distance(at, Focus(at)));
            if (c.Sound != Sfx.None && feel.Audio != null && (c.Gap <= 0f || gate.Pass((int)c.Sound, Time.unscaledTime, c.Gap)))
                feel.Audio.Play(c.Sound, c.Volume * Mathf.Lerp(0.35f, 1f, fall), c.Pitch, at);
            if (c.Trauma > 0f && feel.CameraFx != null) feel.CameraFx.Shake.Add(c.Trauma * fall);
            if (c.Burst != Burst.None && feel.Bursts != null) feel.Bursts.Emit(c.Burst, at, c.Count, Vector3.zero, 1.5f);
        }

        void PlayFlat(Cue c)
        {
            if (feel == null || feel.Audio == null || c.Sound == Sfx.None) return;
            if (c.Gap <= 0f || gate.Pass((int)c.Sound, Time.unscaledTime, c.Gap)) feel.Audio.Play(c.Sound, c.Volume, c.Pitch, null);
        }

        // ---- every frame, from sim state

        void Update() { Tick(Time.deltaTime, runner != null ? runner.Raid : null); }

        public void Tick(float dt, Raid raid)
        {
            if (raid != seenRaid) { Clear(); seenRaid = raid; }
            if (raid == null || raid.State != RaidState.Playing) { HideAll(); return; }
            TickCamp(dt, raid);
            TickChevrons(raid);
            TickPeeks(dt);
            TickWalkers(raid);
            TickLurkers(raid);
            TickWeak(dt, raid);
        }

        // A walker that stopped lurking (it rushed, hunts again or died) may be voiced again the next time it slinks off.
        static readonly List<int> lurkGone = new List<int>();
        void TickLurkers(Raid raid)
        {
            if (lurkers.Count == 0) return;
            lurkGone.Clear();
            foreach (int id in lurkers) { var w = Find(raid, id); if (w == null || !w.Lurking) lurkGone.Add(id); }
            for (int i = 0; i < lurkGone.Count; i++) lurkers.Remove(lurkGone[i]);
        }

        void HideAll() { foreach (var w in weak) if (w != null) Free(w); foreach (var c in camp) if (c != null && c.Lr != null) { c.A = 0f; c.Lr.gameObject.SetActive(false); } foreach (var c in chevrons) if (c != null) c.gameObject.SetActive(false); }

        void EnsureMats()
        {
            if (dashMat != null) return;
            var sprite = HlShaderRefs.Find("Sprites/Default");
            dots = new Texture2D(8, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point, name = "mob dashes" };
            for (int i = 0; i < 8; i++) dots.SetPixel(i, 0, i < 5 ? Color.white : new Color(1, 1, 1, 0));
            dots.Apply();
            dashMat = new Material(sprite) { name = "mob dashed ring", mainTexture = dots };
            lineMat = new Material(sprite) { name = "mob chevron" };
            if (unit == null) { unit = new Vector3[MobFeel.RingSegments]; for (int i = 0; i < unit.Length; i++) { float a = i * Mathf.PI * 2f / unit.Length; unit[i] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); } }
        }

        // The camp ring: a dashed ring at each camping mech's anchor, eased in over half a second and out over a third, mine at full strength.
        void TickCamp(float dt, Raid raid)
        {
            bool calm = FeelSettings.Reduced, shown = MobFeel.CampRingVisible;
            for (int i = 0; i < camp.Length; i++)
            {
                var m = i < raid.Mechs.Count ? raid.Mechs[i] : null;
                bool on = shown && m != null && m.Camping && !m.Dead;
                var c = camp[i];
                if (!on && (c == null || c.A <= 0f)) continue;
                if (c == null)
                {
                    EnsureMats();
                    var lr = new GameObject("camp ring").AddComponent<LineRenderer>(); lr.transform.SetParent(transform, false);
                    lr.sharedMaterial = dashMat; lr.useWorldSpace = true; lr.loop = true; lr.positionCount = MobFeel.RingSegments; lr.shadowCastingMode = ShadowCastingMode.Off;
                    lr.textureMode = LineTextureMode.Tile; lr.textureScale = new Vector2(0.25f, 1f); lr.alignment = LineAlignment.View;
                    c = camp[i] = new CampRing { Lr = lr };
                }
                c.A = Mathf.MoveTowards(c.A, on ? 1f : 0f, dt * (on ? 2f : 3f));
                if (c.A <= 0f) { c.Lr.gameObject.SetActive(false); c.Has = false; continue; }
                if (on && (!c.Has || c.At.x != m.CampX || c.At.y != m.CampZ)) PlaceRing(raid, c, m);
                c.Lr.gameObject.SetActive(!HlPhoto.On);   // photo mode (fix round W): the camp ring is a world guide, hidden; it keeps easing underneath
                bool mine = m != null && m.Idx == LocalIdx;
                var col = HlPalette.GovGlow; col.a = c.A * MobFeel.CampAlpha(Time.time, calm) * (mine ? 1f : 0.55f);
                c.Lr.startColor = c.Lr.endColor = col; c.Lr.widthMultiplier = mine ? 0.55f : 0.35f;
            }
        }

        void PlaceRing(Raid raid, CampRing c, Mech m)
        {
            c.At = new Vector2(m.CampX, m.CampZ); c.Has = true;
            float cy = m.Y;
            for (int k = 0; k < MobFeel.RingSegments; k++)
            {
                float x = m.CampX + unit[k].x * MobFeel.CampRingR, z = m.CampZ + unit[k].z * MobFeel.CampRingR;
                float y = Mathf.Clamp(raid.FloorAt(x, z, 0.5f, cy + 2f), cy - 4f, cy + 3f) + 0.25f;   // follows the street, never a roof's edge
                ringBuf[k] = new Vector3(x, y, z);
            }
            c.Lr.SetPositions(ringBuf);
        }

        // The flanker's chevron: at my feet, pointing at a drone that took the slot behind my aim while I camp.
        void TickChevrons(Raid raid)
        {
            int shown = 0;
            int li = LocalIdx; var me = li >= 0 && li < raid.Mechs.Count ? raid.Mechs[li] : null;
            if (me != null && me.Camping && !me.Dead)
            {
                float range = raid.Move.DroneRange * MobFeel.ChevronRangeK, r2 = range * range, reach = raid.Move.MechRadius + MobFeel.ChevronReach;
                for (int k = 0; k < raid.Enemies.Count && shown < MobFeel.MaxChevrons; k++)
                {
                    var d = raid.Enemies[k];
                    if (!d.Alive || d.Kind != EnemyKind.Drone || d.Sq != 4 || d.Dropping || d.Marked) continue;
                    float dx = d.X - me.X, dz = d.Z - me.Z;
                    if (dx * dx + dz * dz > r2) continue;
                    EnsureMats();
                    while (chevrons.Count <= shown)
                    {
                        var lr = new GameObject("flank chevron").AddComponent<LineRenderer>(); lr.transform.SetParent(transform, false);
                        lr.sharedMaterial = lineMat; lr.useWorldSpace = true; lr.loop = false; lr.positionCount = 3; lr.shadowCastingMode = ShadowCastingMode.Off; lr.numCapVertices = 2; lr.numCornerVertices = 2;
                        chevrons.Add(lr);
                    }
                    var ch = chevrons[shown];
                    MobFeel.ChevronPoints(new Vector3(me.X, me.Y + 0.3f, me.Z), Mathf.Atan2(dx, dz), reach, chevBuf);
                    ch.SetPositions(chevBuf); ch.widthMultiplier = 0.45f;
                    var col = HlPalette.GovGlow; col.a = MobFeel.ChevronAlpha(d.Wind > 0f, Time.time, FeelSettings.Reduced); ch.startColor = ch.endColor = col;
                    ch.gameObject.SetActive(true); shown++;
                }
            }
            for (int i = shown; i < chevrons.Count; i++) if (chevrons[i] != null) chevrons[i].gameObject.SetActive(false);
        }

        // A drone that just popped out blinks its lamp twice: the view's own one-shot flash, never held.
        void TickPeeks(float dt)
        {
            if (peeks.Count == 0) return;
            var actors = runner != null ? runner.Actors : null;
            for (int i = peeks.Count - 1; i >= 0; i--)
            {
                var p = peeks[i]; p.Age += dt; peeks[i] = p;
                bool done = p.Age >= MobFeel.PeekSeconds;
                if (actors != null)
                    foreach (var v in actors.EnemyViews)
                        if (v.Id == p.Id && v.Kind == EnemyKind.Drone && (v.Last == null || v.Last.HeldBy == 0)) { v.ExtraFlash = done ? 0f : MobFeel.PeekFlash(p.Age, FeelSettings.Reduced); break; }
                if (done) peeks.RemoveAt(i);
            }
        }

        // The walkers: dust at the paws while one stands for its sprint, a trail while it runs; the engine is cut when the last sprint ends early.
        void TickWalkers(Raid raid)
        {
            if (feel == null || feel.Bursts == null) { prevSprinters = 0; return; }
            int sprinters = 0; float cull2 = MobFeel.CullMetres * MobFeel.CullMetres;
            Vector3 focus = runner != null && runner.Chase != null ? runner.Chase.Pivot : Vector3.zero; bool haveFocus = runner != null && runner.Chase != null;
            for (int i = 0; i < raid.Enemies.Count; i++)
            {
                var w = raid.Enemies[i];
                if (!w.Alive || w.Kind != EnemyKind.Walker || w.State != EState.Sprint) continue;
                sprinters++;
                if (haveFocus) { float dx = w.X - focus.x, dz = w.Z - focus.z; if (dx * dx + dz * dz > cull2) continue; }
                bool telling = Raid.SprintTelling(w);
                float every = telling ? MobFeel.PawEvery : MobFeel.TrailEvery;
                int beat = Mathf.FloorToInt(Time.time / every);
                if (beats.TryGetValue(w.Id, out int last) && last == beat) continue;
                beats[w.Id] = beat;
                var fwd = new Vector3(Mathf.Sin(w.Head), 0f, Mathf.Cos(w.Head));
                feel.Bursts.Floor(w.Y - 0.5f);
                if (telling) feel.Bursts.Emit(Burst.Dust, new Vector3(w.X, w.Y + 0.2f, w.Z) + fwd * (w.R * 0.9f), 2, Vector3.zero, 0.6f);          // it paws the road
                else feel.Bursts.Emit(Burst.Dust, new Vector3(w.X, w.Y + 0.2f, w.Z) - fwd * (w.R * 0.8f), 1, -fwd, 0.5f);                          // and leaves a trail
            }
            if (prevSprinters > 0 && sprinters == 0 && feel.Audio != null) feel.Audio.Stop(Sfx.SprintRev);
            prevSprinters = sprinters;
        }

        void OnDestroy()
        {
            Kill(dashMat); Kill(lineMat); Kill(dots);
        }
        static void Kill(Object o) { if (o == null) return; if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }
    }
}
