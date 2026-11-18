using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Runtime.Feel
{
    // The Juggernaut on the overpass, wave 3 (GDD-D134, plan J views): the road smash's feel. Views only (TDD-D16): reads DeckSmashTell, DeckSmash,
    // DeckLand and the span's chunk state (the creak, the fall), and writes nothing back. The span's whole footprint pulses red on the deck and on the
    // street under it from the rear-up through the creak (1.6 s + 1.2 s), quickening to the fall; the blow throws rebar sparks off both ends and a
    // dust curtain down the long sides; the fall adds its own curtain (the landing's dust ring and rubble are HlFeel's ChunkFx, the cracks and the
    // rumble CreakFx's); the boss's landing on the rubble kicks the camera and rings dust. Government red only; never crew pink or cyan.

    /// Event to cue for the deck smash. Proportional: the warning lasts the rear-up and is as loud as the blow; the blow is SmashFx's ground smash
    /// (the same fists); the landing is a slam just under the boss's own.
    public static class DeckCues
    {
        public static Cue For(in HlEvent e)
        {
            switch (e.Type)
            {
                case HlEv.DeckSmashTell: return new Cue { Sound = Sfx.DeckWarn, Volume = 1f, Pitch = 1f, Trauma = 0.08f, World = true };
                case HlEv.DeckSmash: return new Cue { Sound = Sfx.SmashBlow, Volume = 1f, Pitch = 0.9f, Trauma = SmashFeel.BlowTrauma, Punch = -3f, World = true, Stop = Sfx.DeckWarn };
                case HlEv.DeckLand: return new Cue { Sound = Sfx.BossSlam, Volume = 1f, Pitch = 0.9f, Trauma = 0.45f, Punch = -4f, World = true };
                default: return default;
            }
        }

        public static bool Owns(HlEv t) => t == HlEv.DeckSmashTell || t == HlEv.DeckSmash || t == HlEv.DeckLand;
    }

    /// Pure numbers behind the deck smash's look; the EditMode tests read them.
    public static class DeckFeel
    {
        public const float Total = HlRoster.DeckSmashTell + HlTune.SpanCreakTime;   // 2.8 s of red footprint before the span falls (fun criterion a)
        public const float TopLift = 1.08f, StreetLift = 0.15f;
        public const float PulseHzStart = 1.5f, PulseHzEnd = 3.5f;                 // quickening toward the fall, never a strobe
        public const int RebarSparks = 18, CurtainPuffs = 10, CurtainSteps = 5;
        public const float LandNudge = 1.2f, HitStopSeconds = SmashFeel.HitStopSeconds;
        public static readonly Color Red = GroundTells.SlamRed;

        /// Progress through the whole warning: the tell (age since DeckSmashTell over the tell), then the span's creak (CreakFeel.Progress).
        public static float Progress(bool creaking, float tellAge, float creak) =>
            creaking ? (HlRoster.DeckSmashTell + creak * HlTune.SpanCreakTime) / Total : Mathf.Clamp01(tellAge / HlRoster.DeckSmashTell) * (HlRoster.DeckSmashTell / Total);

        public static float PulseHz(float p, bool reduced) => reduced ? 0f : Mathf.Lerp(PulseHzStart, PulseHzEnd, Mathf.Clamp01(p));

        /// The outline's alpha at phase (radians) and progress: never under 0.55, so the footprint always reads.
        public static float LineAlpha(float phase, float p, bool reduced) => reduced ? 0.9f : Mathf.Clamp01(0.55f + 0.2f * p + 0.25f * (0.5f + 0.5f * Mathf.Sin(phase)));

        /// The fill's alpha: it darkens toward the fall; the street copy is a touch stronger (that is where the span lands).
        public static float FillAlpha(float lineAlpha, float p, bool street) => (street ? 0.22f : 0.16f) + (street ? 0.28f : 0.22f) * p * lineAlpha;

        /// The span tracked by the warning is still in it: standing with the boss rearing up, or creaking.
        public static bool Warning(Chunk c, Enemy boss)
        {
            if (c == null) return false;
            if (c.State == ChunkState.Creaking) return true;
            return c.State == ChunkState.Standing && boss != null && boss.Alive && boss.DeckStep == Raid.DeckTell && boss.State == EState.Smash;
        }
    }

    /// Owns the deck smash's looks. Created by HlFeel; feel and runner may be null in tests (OnSim and Tick take the raid).
    public sealed class DeckSmashFx : MonoBehaviour
    {
        HlRunner runner; HlFeel feel;
        GroundShape top, street;
        readonly Vector3[] corners = new Vector3[4];
        int span = -1, boss; float age, phase;
        public bool Active => span >= 0;
        public int Span => span;
        public float Progress { get; private set; }
        public int Curtains { get; private set; }
        public int Landings { get; private set; }
        public int Holds { get; private set; }
        public bool Showing => top != null && top.Go.activeSelf;

        public void Init(HlRunner r, HlFeel f) { runner = r; feel = f; }

        public void Clear() { End(); Progress = 0f; if (feel != null && feel.Audio != null) feel.Audio.StopAll(Sfx.DeckWarn); }

        public void OnSim(in HlEvent e) => OnSim(e, runner != null ? runner.Raid : null);

        public void OnSim(in HlEvent e, Raid raid)
        {
            if (raid == null) return;
            var chunks = raid.District.Chunks;
            switch (e.Type)
            {
                case HlEv.DeckSmashTell:
                    if (e.B < 0 || e.B >= chunks.Count) return;
                    span = e.B; boss = e.A; age = 0f; phase = 0f;
                    if (feel != null && !FeelSettings.Reduced) feel.Bursts.Emit(Burst.RedFlare, new Vector3(e.X, chunks[e.B].MaxY + 2f, e.Z), 2, Vector3.zero);
                    break;
                case HlEv.DeckSmash:
                    if (e.B >= 0 && e.B < chunks.Count) Tear(chunks[e.B], raid, 1f);
                    if (feel != null)
                    {
                        var at = new Vector3(e.X, e.Y, e.Z);
                        feel.Bursts.Emit(Burst.Shards, at, ThrowFeel.Count(18, FeelSettings.Reduced), Vector3.zero, SmashFeel.BlowR);
                    }
                    if (runner != null)
                    {
                        float hs = SmashFeel.HitStopFor(runner.TickEvents, e, runner.LocalIdx);   // the same fists, the same blow ring: only a pilot it hit is held
                        if (hs > 0f) { Holds++; if (feel != null) { feel.HoldFrame(hs); feel.CameraFx.Shake.Add(SmashFeel.HitTrauma); feel.Hud.Impact(); } }
                    }
                    break;
                case HlEv.ChunkFall:
                    if (e.A == span && e.A >= 0 && e.A < chunks.Count) { Tear(chunks[e.A], raid, 0.7f); End(); }   // it goes as one piece: the curtain follows it down
                    break;
                case HlEv.DeckLand:
                    {
                        Landings++;
                        var at = new Vector3(e.X, e.Y, e.Z);
                        if (feel != null)
                        {
                            bool reduced = FeelSettings.Reduced;
                            feel.Bursts.Floor(at.y - 0.5f);
                            feel.Bursts.Emit(Burst.DustRing, at, ThrowFeel.Count(60, reduced), Vector3.zero, HlRoster.BossStompR);
                            feel.Bursts.Emit(Burst.Shards, at + Vector3.up, ThrowFeel.Count(26, reduced), Vector3.zero, 4f);
                            if (runner != null && runner.Cam != null)
                            {
                                var cp = runner.Cam.transform.position; float d = Vector3.Distance(cp, at);
                                if (d < 90f) feel.CameraFx.PushToward(at - cp, DeckFeel.LandNudge * FeelCues.Falloff(d) * (reduced ? 0.5f : 1f));
                            }
                        }
                        if (runner != null)
                        {
                            float hs = WardenFeel.HitStopFor(runner.TickEvents, runner.LocalIdx, at.x, at.y, at.z, HlRoster.BossStompR, DeckFeel.HitStopSeconds);
                            if (hs > 0f) { Holds++; if (feel != null) feel.HoldFrame(hs); }
                        }
                        break;
                    }
            }
        }

        // Rebar sparks off both short ends where the span tears from its caps, and a dust curtain down both long sides. strength 0..1.
        void Tear(Chunk c, Raid raid, float strength)
        {
            Curtains++;
            if (feel == null) return;
            bool reduced = FeelSettings.Reduced;
            float x0 = c.MinX, x1 = c.MaxX + 1f, z0 = c.MinZ, z1 = c.MaxZ + 1f, y = c.MinY;
            bool alongX = x1 - x0 >= z1 - z0;
            float floor = raid.FloorAt((x0 + x1) * 0.5f, (z0 + z1) * 0.5f, Mathf.Min(x1 - x0, z1 - z0) * 0.25f, y - 0.5f);
            feel.Bursts.Floor(floor);
            for (int end = 0; end < 2; end++)
            {
                var p = alongX ? new Vector3(end == 0 ? x0 : x1, c.MaxY, (z0 + z1) * 0.5f) : new Vector3((x0 + x1) * 0.5f, c.MaxY, end == 0 ? z0 : z1);
                feel.Bursts.Emit(Burst.Sparks, p, ThrowFeel.Count(Mathf.RoundToInt(DeckFeel.RebarSparks * strength), reduced), Vector3.down, 1.5f);
                feel.Bursts.Emit(Burst.Chips, p, ThrowFeel.Count(8, reduced), Vector3.up);
            }
            if (LookGate.LowQuality) return;
            for (int side = 0; side < 2; side++)
                for (int k = 0; k < DeckFeel.CurtainSteps; k++)
                {
                    float f = (k + 0.5f) / DeckFeel.CurtainSteps;
                    var p = alongX ? new Vector3(Mathf.Lerp(x0, x1, f), y, side == 0 ? z0 : z1) : new Vector3(side == 0 ? x0 : x1, y, Mathf.Lerp(z0, z1, f));
                    feel.Bursts.Emit(Burst.Dust, p, ThrowFeel.Count(Mathf.Max(1, Mathf.RoundToInt(DeckFeel.CurtainPuffs * strength / 2f)), reduced), Vector3.down, 1.2f);
                }
        }

        void End()
        {
            span = -1; boss = 0;
            if (top != null) top.Go.SetActive(false);
            if (street != null) street.Go.SetActive(false);
        }

        void Update() { Tick(Time.deltaTime, runner != null ? runner.Raid : null); }

        /// One frame: the footprint on the deck and on the street, while the warning runs. No allocation.
        public void Tick(float dt, Raid raid)
        {
            if (span < 0) return;
            if (raid == null || span >= raid.District.Chunks.Count) { End(); return; }
            var c = raid.District.Chunks[span];
            Enemy b = null;
            foreach (var en in raid.Enemies) if (en.Id == boss) { b = en; break; }
            if (!DeckFeel.Warning(c, b))
            {
                if (feel != null && feel.Audio != null && c.State == ChunkState.Standing) feel.Audio.Stop(Sfx.DeckWarn);   // knocked out of its rear-up: the tone stops (a new tell starts it again)
                End(); return;
            }
            age += dt;
            bool reduced = FeelSettings.Reduced, creaking = c.State == ChunkState.Creaking;
            float p = DeckFeel.Progress(creaking, age, CreakFeel.Progress(c));
            Progress = p;
            phase += DeckFeel.PulseHz(p, reduced) * Mathf.PI * 2f * dt;
            float la = DeckFeel.LineAlpha(phase, p, reduced);
            if (top == null) { top = GroundShape.Make(transform, "deck span top"); street = GroundShape.Make(transform, "deck span street"); }
            float x0 = c.MinX + 0.1f, x1 = c.MaxX + 0.9f, z0 = c.MinZ + 0.1f, z1 = c.MaxZ + 0.9f;
            float yTop = c.MaxY + DeckFeel.TopLift - c.Drop;
            float yStreet = raid.FloorAt((x0 + x1) * 0.5f, (z0 + z1) * 0.5f, Mathf.Min(x1 - x0, z1 - z0) * 0.25f, c.MinY - 0.5f) + DeckFeel.StreetLift;
            Draw(top, x0, x1, z0, z1, yTop, la, DeckFeel.FillAlpha(la, p, false), 0.5f + 0.2f * p);
            Draw(street, x0, x1, z0, z1, yStreet, la, DeckFeel.FillAlpha(la, p, true), 0.6f + 0.25f * p);
        }

        void Draw(GroundShape s, float x0, float x1, float z0, float z1, float y, float lineA, float fillA, float width)
        {
            if (!s.Go.activeSelf) s.Go.SetActive(true);
            corners[0] = new Vector3(x0, y, z0); corners[1] = new Vector3(x0, y, z1); corners[2] = new Vector3(x1, y, z1); corners[3] = new Vector3(x1, y, z0);
            s.SetQuad(corners); s.Line.widthMultiplier = width;
            var lc = DeckFeel.Red; lc.a = lineA; var fc = DeckFeel.Red; fc.a = fillA;
            s.Colour(lc, fc);
        }

        void OnDestroy() { if (top != null) top.Destroy(); if (street != null) street.Destroy(); }
    }
}
