using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Feel
{
    // The Juggernaut event, round 2: the cue table for the new events, the fist smash's look (GDD-D119) and the coordinator that owns the round's views.
    // Views only: reads sim events and sim state (Enemy.State/T/Ax/Ay/Az, Raid.District), writes nothing back; the sim never waits for an effect. Government
    // red and orange-red for every tell; crew pink and cyan are never used here (art/style/hardlight-ink.md). The arm's raised pose is the tech-artist's.

    /// Event to cue for the round 2 events. Proportional: the blow is the loudest thing here but under the boss's slam, the wave a low roll, the spray a small
    /// zing (one per volley: the three bolts of a shot share the Gap), the arrival a rising drone with no shake of its own. No cue holds the frame (only the
    /// pilot the blow hit is held, decided from the tick: SmashFeel.HitStopFor).
    public static class EventCues
    {
        public static Cue For(in HlEvent e)
        {
            switch (e.Type)
            {
                case HlEv.BossIncoming: return new Cue { Sound = Sfx.IncomingDrone, Volume = 0.7f, Pitch = 1f };
                case HlEv.ChargeStart:
                    return e.B == 1 ? new Cue { Sound = Sfx.BossSlam, Volume = 1f, Pitch = 1f, Burst = Burst.DustRing, Count = 50, Trauma = IncomingFeel.LandTrauma, Punch = IncomingFeel.LandPunch, Flash = 0.25f, World = true }
                                    : new Cue { Sound = Sfx.ChargeUp, Volume = 0.7f, Pitch = 1f, Punch = -2f };
                case HlEv.SmashTell:
                    return e.B >= 0 ? new Cue { Sound = Sfx.SmashWarn, Volume = TellLoud.Lock * 0.95f, Pitch = 1f, World = true } : default;   // B -2 is the lock: a look, no second sound
                case HlEv.Smash:
                    return new Cue { Sound = Sfx.SmashBlow, Volume = 1f, Pitch = 1f, Burst = Burst.DustRing, Count = 44, Trauma = SmashFeel.BlowTrauma, Punch = -3f, Flash = 0.2f, World = true, Stop = Sfx.SmashWarn };
                case HlEv.Shockwave:
                    if (e.B == 2) return MobCues.StompBlow;      // GDD-D146: a police walker's stomp, 7.5 m: a thud and a ring of dust, far under the boss's wave (EventViewsFx draws the ring itself)
                    return e.B == 1 ? new Cue { Sound = Sfx.WaveRoll, Volume = 1f, Pitch = 0.7f, Burst = Burst.DustRing, Count = 40, Trauma = 0.3f, Punch = -3f, World = true }   // kr0 2026-11-18: the quake ring, the whole street rolls
                                    : new Cue { Sound = Sfx.WaveRoll, Volume = 0.75f, Pitch = 1f, World = true };
                // kr0 2026-11-18, the dread kit: the leap's whoosh off the ground, its landing (the blow, under the slam), a wreck catching fire (three at once share the Gap)
                case HlEv.BossLeap:
                    return new Cue { Sound = Sfx.ThrowWhoosh, Volume = 0.9f, Pitch = 0.6f, Burst = Burst.DustRing, Count = 30, Trauma = 0.15f, World = true };
                case HlEv.BossLeapLand:
                    return new Cue { Sound = Sfx.BossSlam, Volume = 1f, Pitch = 0.9f, Burst = Burst.DustRing, Count = 50, Trauma = SmashFeel.BlowTrauma, Punch = -4f, Flash = 0.2f, World = true };
                case HlEv.Wreck:
                    return new Cue { Sound = Sfx.Crumble, Volume = 0.6f, Pitch = 0.8f, Burst = Burst.Steam, Count = 12, World = true, Gap = 0.1f };
                case HlEv.Ricochet:
                    return new Cue { Sound = Sfx.SprayZing, Volume = 0.55f, Pitch = 1f, World = true, Gap = 0.08f };
                default: return default;
            }
        }
    }

    /// Pure numbers behind the smash's look and its caps; the EditMode tests read them.
    public static class SmashFeel
    {
        public const float LockSeconds = HlRoster.SmashLock;       // the ring locks exactly when the sim's aim does (the last 0.35 s of the 1.1 s tell)
        public const float BlowR = HlRoster.SmashR, WaveR = HlRoster.QuakeR, WaveSpeed = HlRoster.QuakeSpeed;
        public const float WaveLife = WaveR / WaveSpeed;           // 0.467 s from the impact to the full 14 m
        public const float WaveFade = 0.18f;                       // then the ring fades over this long
        public const float ReticleFar = HlRoster.SmashAhead;       // the reticle closes in from 8 m onto the 5 m blow ring
        public const float BlowTrauma = 0.35f, HitTrauma = 0.15f;  // cue + the pilot the blow hit = 0.5, the cap (ThrowFeel.MaxTrauma)
        public const float HitStopSeconds = 0.05f;                 // under the 0.08 s cap; the pilot the blow hit only
        public const float NudgeMetres = 0.5f;
        public const int MaxWaves = 3, MaxCracks = 3, CracksPer = 7, CrackPoints = 4;
        public const float CrackLife = 6f, CrackFade = 2f;
        public const float WaveWidth = 1.1f, WaveHeight = 0.12f;   // a flat ribbon on the ground: a jumping mech clears it by metres
        // kr0 2026-11-23 ("the shockwave seems arbitrary ... needs like a shockwave or dustwave"): the ring now pushes a dust front. A wide, soft band of dust
        // rides just behind the red line, and dust kicks up along the front as it runs, so the blow reads as a wave rolling over the street, not a line appearing.
        public const float BandWidth = 4.5f, BandAlpha = 0.55f, DustEvery = 0.05f; public const int DustPoints = 12, DustPer = 2;
        public static readonly Color BandColour = new Color(0.62f, 0.56f, 0.5f);   // street dust: warm grey (palette grey and sodium-lit concrete)

        public static bool Locked(float tLeft) => tLeft <= LockSeconds;

        /// The wave's radius after age seconds: 30 m/s from the impact, capped at 14 m.
        public static float WaveRadius(float age) => Mathf.Min(WaveR, WaveSpeed * Mathf.Max(0f, age));

        /// Alpha of the wave ring at age: full while it runs out, fading afterwards, 0 when done.
        public static float WaveAlpha(float age) => age <= WaveLife ? 1f : Mathf.Clamp01(1f - (age - WaveLife) / WaveFade);

        public static bool WaveDone(float age) => age >= WaveLife + WaveFade;

        // kr0 2026-11-18: a wave of any reach and speed (the quake ring runs 34 m at 22 m/s); the three above are these with the smash's numbers.
        public static float WaveRadius(float age, float reach, float speed) => Mathf.Min(reach, speed * Mathf.Max(0f, age));
        public static float WaveAlpha(float age, float life) => age <= life ? 1f : Mathf.Clamp01(1f - (age - life) / WaveFade);
        public static bool WaveDone(float age, float life) => age >= life + WaveFade;
        public const float WreckEvery = 0.22f;                     // seconds between a burning wreck's flame puffs (each wreck, from the raid's list)

        public struct RingLook { public float Reticle, WidthBlow, WidthReticle, Fill, Alpha; public bool Locked; }

        /// The tell ring at tLeft seconds before the blow (total = HlRoster.SmashTell). Unlocked the reticle closes from 8 m onto the 5 m blow ring; locked it sits
        /// on it and every line thickens. The blow ring is never resized: it is the damage, the reticle is the mood.
        public static RingLook Ring(float tLeft, float total, float time, bool reduced)
        {
            bool lk = Locked(tLeft);
            float p = Mathf.Clamp01((total - tLeft) / Mathf.Max(0.01f, total - LockSeconds)); p = 1f - (1f - p) * (1f - p);
            var r = new RingLook { Locked = lk };
            r.Reticle = lk ? BlowR : Mathf.Lerp(ReticleFar, BlowR, p);
            r.WidthBlow = lk ? 1.0f : 0.4f; r.WidthReticle = lk ? 0.9f : 0.3f;
            r.Fill = lk ? 0.4f : 0.15f;
            r.Alpha = lk || reduced ? 1f : 0.7f + 0.3f * Mathf.Sin(time * (6f + 10f * p));
            return r;
        }

        /// Seconds the blow holds the frame for local pilot idx: HitStopSeconds when this tick holds a MechHit for that pilot standing inside the blow (within SmashR
        /// of the impact on the floor plan, and within 6 m of its height, the sim's own test); else 0. From the tick's payloads alone, so a mech in the air
        /// (out of the 6 m) or a pilot the blow missed is never held, and both machines of a co-op raid agree on who is.
        public static float HitStopFor(IReadOnlyList<HlEvent> tick, in HlEvent smash, int localIdx)
        {
            if (tick == null) return 0f;
            for (int i = 0; i < tick.Count; i++)
            {
                var h = tick[i];
                if (h.Type != HlEv.MechHit || h.A != localIdx) continue;
                float dx = h.X - smash.X, dz = h.Z - smash.Z;
                if (dx * dx + dz * dz <= BlowR * BlowR && Mathf.Abs(h.Y - smash.Y) <= 6f) return HitStopSeconds;
            }
            return 0f;
        }

        public static float Nudge(float metres, bool reduced) => NudgeMetres * FeelCues.Falloff(metres) * (reduced ? 0.5f : 1f) * (metres > 80f ? 0f : 1f);

        /// Crack k of n from a fixed pattern (no randomness: the same smash draws the same cracks): the angle round the impact and the reach in metres.
        public static void Crack(int k, int serial, out float angle, out float reach)
        {
            float jitter = Mathf.Sin((k + 1) * 12.9898f + serial * 78.233f) * 0.5f;
            angle = (k + jitter * 0.6f) * Mathf.PI * 2f / CracksPer;
            reach = 3.5f + 5f * (0.5f + 0.5f * Mathf.Sin((k + 3) * 4.1414f + serial * 1.7f));
        }

        /// Point j of a crack: along its angle, with a sideways kink.
        public static Vector2 CrackPoint(int k, int j, int serial)
        {
            Crack(k, serial, out float a, out float reach);
            float r = reach * j / (CrackPoints - 1f), kink = j == 0 ? 0f : Mathf.Sin((k * 5 + j * 3 + serial) * 2.3f) * 0.18f;
            return new Vector2(Mathf.Cos(a + kink) * r, Mathf.Sin(a + kink) * r);
        }

        public static float CrackAlpha(float age) => age >= CrackLife ? 0f : age <= CrackLife - CrackFade ? 0.9f : 0.9f * (CrackLife - age) / CrackFade;
    }

    /// The red ring 8 m ahead of the boss for the 1.1 s smash tell, locking for the last 0.35 s. One at a time (one boss). Reads the boss's Enemy each frame:
    /// State must stay Smash. The same pattern as ThrowTellView.
    public sealed class SmashTellView : MonoBehaviour
    {
        const int Seg = 48;
        static readonly Color Red = ThrowFeel.LockedRed, Pale = ThrowFeel.UnlockedRed;
        static Vector3[] unit;
        readonly float[] delta = new float[ThrowFeel.HeightSamples]; Vector2 sampledAt = new Vector2(float.NaN, 0f); float sampledY;
        LineRenderer reticle, blow; MeshRenderer fill; Material lineMat, fillMat; Mesh disc;
        readonly Vector3[] buf = new Vector3[Seg];
        int bossId; bool wasLocked;
        public bool Active { get; private set; }
        public bool Locked { get; private set; }
        public float ReticleRadius { get; private set; }
        public float WidthBlow { get; private set; }
        public Vector3 AimAt { get; private set; }
        public int LocksSeen { get; private set; }
        public float LockedAtLeft { get; private set; }
        public System.Action<bool> LockEdge;
        public System.Action Ended;

        public void Begin(int boss) { bossId = boss; Active = true; wasLocked = false; Locked = false; sampledAt = new Vector2(float.NaN, 0f); EnsureBuilt(); Show(true); }

        public void End()
        {
            if (!Active) return;
            Active = false; Locked = false; bossId = 0; Show(false); Ended?.Invoke();
        }

        void Show(bool on) { if (reticle == null) return; reticle.gameObject.SetActive(on); blow.gameObject.SetActive(on); fill.gameObject.SetActive(on); }

        void EnsureBuilt()
        {
            if (reticle != null) return;
            if (unit == null) { unit = new Vector3[Seg]; for (int i = 0; i < Seg; i++) { float a = i * Mathf.PI * 2f / Seg; unit[i] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); } }
            var sprite = HlShaderRefs.Find("Sprites/Default");
            lineMat = new Material(sprite) { name = "smash ring" }; fillMat = new Material(sprite) { name = "smash fill" };
            reticle = Ring("reticle"); blow = Ring("blow 5 m");
            disc = new Mesh { name = "smash disc" };
            var v = new Vector3[Seg + 1]; var t = new int[Seg * 3]; v[0] = Vector3.zero;
            for (int i = 0; i < Seg; i++) { v[i + 1] = unit[i]; t[i * 3] = 0; t[i * 3 + 1] = (i + 1) % Seg + 1; t[i * 3 + 2] = i + 1; }
            disc.vertices = v; disc.triangles = t; disc.RecalculateBounds();
            var go = new GameObject("fill"); go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = disc; fill = go.AddComponent<MeshRenderer>(); fill.sharedMaterial = fillMat; fill.shadowCastingMode = ShadowCastingMode.Off;
            Show(false);
        }

        LineRenderer Ring(string name)
        {
            var lr = new GameObject(name).AddComponent<LineRenderer>(); lr.transform.SetParent(transform, false);
            lr.sharedMaterial = lineMat; lr.useWorldSpace = true; lr.loop = true; lr.positionCount = Seg; lr.shadowCastingMode = ShadowCastingMode.Off;
            return lr;
        }

        void Place(LineRenderer lr, Vector3 c, float radius)
        {
            for (int i = 0; i < Seg; i++) { buf[i] = c + unit[i] * radius; buf[i].y += ThrowFeel.RingDelta(delta, i, Seg, radius, SmashFeel.ReticleFar); }
            lr.SetPositions(buf);
        }

        void Update() { var r = HlRunner.Instance; Tick(Time.deltaTime, r != null ? r.Raid : null, r != null ? r.Cam : null, Time.unscaledTime); }

        /// One frame: finds the boss, ends the ring when it leaves its Smash beat, else draws it. No allocation.
        public void Tick(float dt, Raid raid, Camera cam, float time)
        {
            if (!Active) return;
            Enemy b = null;
            if (raid != null) foreach (var e in raid.Enemies) if (e.Id == bossId) { b = e; break; }
            if (b == null || !b.Alive || b.State != EState.Smash) { End(); return; }
            bool reduced = FeelSettings.Reduced;
            var look = SmashFeel.Ring(b.T, HlRoster.SmashTell, time, reduced);
            var c = new Vector3(b.Ax, b.Ay + 0.2f, b.Az); AimAt = c;
            float k = cam != null ? ThrowFeel.DistanceScale(Vector3.Distance(cam.transform.position, c)) : 1f;
            Locked = look.Locked; ReticleRadius = look.Reticle; WidthBlow = look.WidthBlow * k;
            if (Locked && !wasLocked) { LocksSeen++; LockedAtLeft = b.T; LockEdge?.Invoke(true); }
            wasLocked = Locked;
            if (float.IsNaN(sampledAt.x) || Mathf.Abs(sampledAt.x - c.x) + Mathf.Abs(sampledAt.y - c.z) > 0.5f || Mathf.Abs(sampledY - c.y) > 0.5f)
            { ThrowFeel.SampleGround(raid, c.x, c.z, c.y, SmashFeel.ReticleFar, delta); sampledAt = new Vector2(c.x, c.z); sampledY = c.y; }
            Place(reticle, c, look.Reticle); Place(blow, c, SmashFeel.BlowR);
            reticle.widthMultiplier = look.WidthReticle * k; blow.widthMultiplier = look.WidthBlow * k;
            var col = Locked ? Red : Dim(Pale); col.a = look.Alpha; reticle.startColor = reticle.endColor = col;
            var cb = Red; cb.a = Locked ? 1f : 0.55f + 0.3f * look.Alpha; blow.startColor = blow.endColor = cb;
            var fc = Red; fc.a = look.Fill * (reduced ? 0.8f : (0.7f + 0.3f * look.Alpha)); fillMat.color = fc;
            fill.transform.position = c; fill.transform.localScale = new Vector3(SmashFeel.BlowR, 1f, SmashFeel.BlowR);
        }

        static Color Dim(Color c) { c.r *= 0.85f; c.g *= 0.85f; c.b *= 0.85f; return c; }
        public bool ShowingAnything => reticle != null && reticle.gameObject.activeSelf;

        void OnDestroy() { Kill(lineMat); Kill(fillMat); Kill(disc); }
        static void Kill(Object o) { if (o == null) return; if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }
    }

    /// Owns the round 2 views and turns the new events into looks: the INCOMING marker, the smash tell, the crack, the shockwave ring, the held drone falling.
    /// Created by HlFeel. feel may be null in tests (then only the counters and the rings run).
    public sealed class EventViewsFx : MonoBehaviour
    {
        HlRunner runner; HlFeel feel;
        public IncomingView Incoming { get; private set; }
        public SmashTellView Tell { get; private set; }
        public SprayFx Spray { get; private set; }
        sealed class Wave { public LineRenderer Lr, Band; public float DustT; public float Age, R = SmashFeel.WaveR, Speed = SmashFeel.WaveSpeed; public Vector3 C; public readonly float[] Delta = new float[ThrowFeel.HeightSamples]; }
        sealed class Crack { public LineRenderer[] Lines = new LineRenderer[SmashFeel.CracksPer]; public float Age; public bool Used; }
        readonly List<Wave> waves = new List<Wave>(); readonly Stack<Wave> freeWaves = new Stack<Wave>();
        readonly List<Crack> cracks = new List<Crack>(); readonly Stack<Crack> freeCracks = new Stack<Crack>();
        Material waveMat, crackMat, bandMat;
        static Vector3[] unit; readonly Vector3[] buf = new Vector3[48];
        public int DustKicks { get; private set; }   // kr0 2026-11-23: dust puffs kicked up along wave fronts (tests read it)
        int crackSerial;
        // a held drone the sim let fall (BossGripBreak V 3): sparks follow it down
        int fallId; float fallT, fallEmit;
        public const float FallSeconds = 1.2f, FallEvery = 0.07f;
        public int ActiveWaves => waves.Count;
        public int ActiveCracks => cracks.Count;
        public int Smashes { get; private set; }
        public int Landings { get; private set; }
        public int Holds { get; private set; }
        public float HoldTotal { get; private set; }
        public int FallSparks { get; private set; }
        public int Leaps { get; private set; }                     // kr0 2026-11-18: leap landings drawn
        public int WreckPuffs { get; private set; }                // kr0 2026-11-18: flame puffs over the burning wrecks
        float wreckEmit;
        public int ChipBursts { get; private set; }

        public void Init(HlRunner r, HlFeel f)
        {
            runner = r; feel = f;
            Incoming = new GameObject("incoming").AddComponent<IncomingView>(); Incoming.transform.SetParent(transform, false); Incoming.Init(f);
            Tell = new GameObject("smash tell").AddComponent<SmashTellView>(); Tell.transform.SetParent(transform, false);
            Tell.Ended += () => { if (feel != null && feel.Audio != null) feel.Audio.Stop(Sfx.SmashWarn); };   // a tell that dies unsmashed (boss down, Blackout) cuts its tone
            Tell.LockEdge += _ => { if (feel != null && !FeelSettings.Reduced && Tell.AimAt != default) feel.Bursts.Emit(Burst.RedFlare, Tell.AimAt + Vector3.up * 0.5f, 2, Vector3.zero, 2.5f); };
            Spray = new GameObject("spray").AddComponent<SprayFx>(); Spray.transform.SetParent(transform, false); Spray.Init(r, f);
        }

        public void Clear()
        {
            Tell.End(); Incoming.End(); Spray.Clear(); fallId = 0;
            if (feel != null && feel.Audio != null) { feel.Audio.StopAll(Sfx.SmashWarn); feel.Audio.StopAll(Sfx.IncomingDrone); }
            for (int i = waves.Count - 1; i >= 0; i--) { waves[i].Lr.gameObject.SetActive(false); waves[i].Band.gameObject.SetActive(false); freeWaves.Push(waves[i]); }
            waves.Clear();
            for (int i = cracks.Count - 1; i >= 0; i--) { Hide(cracks[i]); freeCracks.Push(cracks[i]); }
            cracks.Clear();
        }

        public void OnSim(in HlEvent e)
        {
            var raid = runner != null ? runner.Raid : null; if (raid == null) return;
            switch (e.Type)
            {
                case HlEv.BossIncoming:
                    if (feel != null && !FeelSettings.Reduced) feel.Bursts.Emit(Burst.RedFlare, new Vector3(e.X, e.Y + 0.6f, e.Z), 3, Vector3.zero, 2.5f);   // the marker locks in
                    break;
                case HlEv.ChargeStart:
                    if (e.B == 1 && raid.BossLandAt >= 0) Landed(raid);
                    break;
                case HlEv.SmashTell:
                    if (e.B >= 0) Tell.Begin(e.A);
                    break;
                case HlEv.Smash: Smash(e, raid); break;
                case HlEv.Shockwave: AddWave(raid, new Vector3(e.X, e.Y + SmashFeel.WaveHeight, e.Z), e.V, e.X2); break;   // the event's own reach and speed (the quake ring: 34 m at 22 m/s)
                case HlEv.BossLeapLand: LeapLand(e, raid); break;
                case HlEv.BossGripBreak:
                    if (e.V >= 3f) { fallId = e.B; fallT = FallSeconds; fallEmit = 0f; if (feel != null) feel.Audio.Play(Sfx.FallWhine, 0.6f, 1f, new Vector3(e.X, e.Y, e.Z)); }   // GDD-D117: the heavy hit made it let go; the drone falls
                    break;
                case HlEv.Ricochet: Spray.OnSim(e, raid); break;
                case HlEv.MechHit: Spray.OnMechHit(e); break;
            }
        }

        void Landed(Raid raid)
        {
            Landings++;
            var spot = new Vector3(raid.BossLandX, raid.BossLandY, raid.BossLandZ);
            if (feel == null || runner.Cam == null) return;
            if (!FeelSettings.Reduced) feel.Bursts.Emit(Burst.RedFlare, spot + Vector3.up * 1f, 4, Vector3.zero, 3f);
            var cp = runner.Cam.transform.position;
            float push = IncomingFeel.Nudge(Vector3.Distance(cp, spot), FeelSettings.Reduced);
            if (push > 0f) feel.CameraFx.PushToward(spot - cp, push);
        }

        void Smash(in HlEvent e, Raid raid)
        {
            Smashes++;
            var at = new Vector3(e.X, e.Y, e.Z);
            Tell.End();
            if (feel != null)
            {
                feel.Bursts.Floor(at.y - 0.5f);
                feel.Bursts.Emit(Burst.Shards, at, ThrowFeel.Count(18, FeelSettings.Reduced), Vector3.zero, SmashFeel.BlowR);
                // debris from what broke within the blow's reach: the chunks this very tick staged or broke (they come before the Smash event)
                var tick = runner.TickEvents;
                for (int i = 0; tick != null && i < tick.Count; i++)
                {
                    var c = tick[i];
                    if ((c.Type != HlEv.ChunkBroken && c.Type != HlEv.ChunkStage) || c.A < 0 || c.A >= raid.District.Chunks.Count) continue;
                    var ch = raid.District.Chunks[c.A];
                    float dx = ch.CentreX - at.x, dz = ch.CentreZ - at.z, reach = HlRoster.SmashBreakR + Mathf.Max(ch.MaxX - ch.MinX, ch.MaxZ - ch.MinZ) * 0.5f;
                    if (dx * dx + dz * dz > reach * reach) continue;
                    ChipBursts++;
                    feel.Bursts.Emit(Burst.Chips, new Vector3(ch.CentreX, Mathf.Max(at.y + 0.5f, ch.MinY + 0.5f), ch.CentreZ), ThrowFeel.Count(14, FeelSettings.Reduced), Vector3.down, 1.4f);
                }
            }
            if (LookGate.Decals) AddCrack(raid, at);
            float hs = SmashFeel.HitStopFor(runner.TickEvents, e, runner.LocalIdx);
            if (hs > 0f)
            {
                Holds++; HoldTotal += hs;
                if (feel != null) { feel.HoldFrame(hs); feel.CameraFx.Shake.Add(SmashFeel.HitTrauma); feel.Hud.Impact(); }
            }
            if (feel != null && runner.Cam != null)
            {
                var cp = runner.Cam.transform.position; float push = SmashFeel.Nudge(Vector3.Distance(cp, at), FeelSettings.Reduced);
                if (push > 0f) feel.CameraFx.PushToward(at - cp, push);
            }
        }

        // kr0 2026-11-18: the leap lands like a smash with a wider blow: shards, a crack, the lens pulled toward it, and the pilot it hit held a beat.
        void LeapLand(in HlEvent e, Raid raid)
        {
            Leaps++;
            var at = new Vector3(e.X, e.Y, e.Z);
            if (feel != null) { feel.Bursts.Floor(at.y - 0.5f); feel.Bursts.Emit(Burst.Shards, at, ThrowFeel.Count(22, FeelSettings.Reduced), Vector3.zero, HlRoster.LeapR); }
            if (LookGate.Decals) AddCrack(raid, at);
            float hold = 0f; var tick = runner.TickEvents;
            for (int i = 0; tick != null && i < tick.Count; i++)
            {
                var h = tick[i];
                if (h.Type != HlEv.MechHit || h.A != runner.LocalIdx) continue;
                float dx = h.X - at.x, dz = h.Z - at.z;
                if (dx * dx + dz * dz <= HlRoster.LeapR * HlRoster.LeapR && Mathf.Abs(h.Y - at.y) <= 6f) { hold = SmashFeel.HitStopSeconds; break; }
            }
            if (hold > 0f) { Holds++; HoldTotal += hold; if (feel != null) { feel.HoldFrame(hold); feel.CameraFx.Shake.Add(SmashFeel.HitTrauma); feel.Hud.Impact(); } }
            if (feel != null && runner.Cam != null)
            {
                var cp = runner.Cam.transform.position; float push = SmashFeel.Nudge(Vector3.Distance(cp, at), FeelSettings.Reduced);
                if (push > 0f) feel.CameraFx.PushToward(at - cp, push);
            }
        }

        void EnsureMats()
        {
            if (waveMat != null) return;
            waveMat = new Material(HlShaderRefs.Find("Sprites/Default")) { name = "smash wave" };
            waveMat.renderQueue = 3500; waveMat.SetInt("unity_GUIZTestMode", (int)CompareFunction.Always);   // above the dust puffs, never lost behind them (it lives 0.65 s)
            crackMat = new Material(HlShaderRefs.Find("Sprites/Default")) { name = "smash crack" };
            bandMat = new Material(HlShaderRefs.Find("Sprites/Default")) { name = "smash dust band" };
            if (unit == null) { unit = new Vector3[48]; for (int i = 0; i < 48; i++) { float a = i * Mathf.PI * 2f / 48; unit[i] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); } }
        }

        void AddWave(Raid raid, Vector3 c, float radius = SmashFeel.WaveR, float speed = SmashFeel.WaveSpeed)
        {
            if (waves.Count >= SmashFeel.MaxWaves) return;
            if (radius <= 0f) radius = SmashFeel.WaveR;
            if (speed <= 0f) speed = SmashFeel.WaveSpeed;
            EnsureMats();
            Wave w;
            if (freeWaves.Count > 0) w = freeWaves.Pop();
            else
            {
                var lr = new GameObject("smash wave").AddComponent<LineRenderer>(); lr.transform.SetParent(transform, false);
                lr.sharedMaterial = waveMat; lr.useWorldSpace = true; lr.loop = true; lr.positionCount = 48; lr.shadowCastingMode = ShadowCastingMode.Off;
                lr.alignment = LineAlignment.TransformZ; lr.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);     // a ribbon lying flat on the ground: a jump clears it
                var band = new GameObject("smash dust band").AddComponent<LineRenderer>(); band.transform.SetParent(transform, false);
                band.sharedMaterial = bandMat; band.useWorldSpace = true; band.loop = true; band.positionCount = 48; band.shadowCastingMode = ShadowCastingMode.Off;
                band.alignment = LineAlignment.TransformZ; band.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
                w = new Wave { Lr = lr, Band = band };
            }
            w.Lr.gameObject.SetActive(true); w.Band.gameObject.SetActive(true); w.DustT = 0f; w.Age = 0f; w.C = c; w.R = radius; w.Speed = speed;
            if (raid != null) ThrowFeel.SampleGround(raid, c.x, c.z, c.y, radius, w.Delta); else System.Array.Clear(w.Delta, 0, w.Delta.Length);
            waves.Add(w);
            if (feel != null && !LookGate.LowQuality) { feel.Bursts.Floor(c.y - 0.5f); feel.Bursts.Emit(Burst.DustRing, c, ThrowFeel.Count(36, FeelSettings.Reduced), Vector3.zero, Mathf.Min(radius, SmashFeel.WaveR) * 0.7f); }
        }

        void AddCrack(Raid raid, Vector3 at)
        {
            EnsureMats();
            Crack c;
            if (cracks.Count >= SmashFeel.MaxCracks) { c = cracks[0]; cracks.RemoveAt(0); }
            else if (freeCracks.Count > 0) c = freeCracks.Pop();
            else
            {
                c = new Crack();
                for (int k = 0; k < c.Lines.Length; k++)
                {
                    var lr = new GameObject("crack").AddComponent<LineRenderer>(); lr.transform.SetParent(transform, false);
                    lr.sharedMaterial = crackMat; lr.useWorldSpace = true; lr.positionCount = SmashFeel.CrackPoints; lr.shadowCastingMode = ShadowCastingMode.Off;
                    lr.alignment = LineAlignment.TransformZ; lr.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
                    lr.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.15f)); lr.numCapVertices = 2;
                    c.Lines[k] = lr;
                }
            }
            c.Age = 0f; crackSerial++;
            for (int k = 0; k < c.Lines.Length; k++)
            {
                var lr = c.Lines[k]; lr.gameObject.SetActive(true); lr.widthMultiplier = 0.55f;
                for (int j = 0; j < SmashFeel.CrackPoints; j++)
                {
                    var o = SmashFeel.CrackPoint(k, j, crackSerial); float x = at.x + o.x, z = at.z + o.y;
                    float y = raid != null ? raid.FloorAt(x, z, 0.5f, at.y + 1f) : at.y;
                    lr.SetPosition(j, new Vector3(x, Mathf.Clamp(y, at.y - 3f, at.y + 2f) + 0.07f, z));
                }
            }
            cracks.Add(c);
        }

        static void Hide(Crack c) { foreach (var lr in c.Lines) lr.gameObject.SetActive(false); }

        void Update() { Tick(Time.deltaTime); }

        /// One frame: advances the wave rings and the cracks, and the sparks that follow a falling drone.
        public void Tick(float dt)
        {
            for (int i = waves.Count - 1; i >= 0; i--)
            {
                var w = waves[i]; w.Age += dt;
                float life = w.R / w.Speed;
                if (SmashFeel.WaveDone(w.Age, life)) { w.Lr.gameObject.SetActive(false); w.Band.gameObject.SetActive(false); freeWaves.Push(w); waves.RemoveAt(i); continue; }
                float r = Mathf.Max(0.3f, SmashFeel.WaveRadius(w.Age, w.R, w.Speed));
                for (int k = 0; k < 48; k++) { buf[k] = w.C + unit[k] * r; buf[k].y += ThrowFeel.RingDelta(w.Delta, k, 48, r, w.R); }
                w.Lr.SetPositions(buf);
                w.Lr.widthMultiplier = SmashFeel.WaveWidth * Mathf.Lerp(1.4f, 0.8f, Mathf.Clamp01(w.Age / life));
                var col = HlPalette.GovFlash; col.a = SmashFeel.WaveAlpha(w.Age, life); w.Lr.startColor = w.Lr.endColor = col;
                // the dust band: wide and soft, a little inside the red front, thinning as it spreads
                float br = Mathf.Max(0.3f, r - SmashFeel.BandWidth * 0.35f);
                for (int k = 0; k < 48; k++) { buf[k] = w.C + unit[k] * br; buf[k].y += ThrowFeel.RingDelta(w.Delta, k, 48, br, w.R) - 0.04f; }
                w.Band.SetPositions(buf);
                w.Band.widthMultiplier = SmashFeel.BandWidth * Mathf.Lerp(1f, 0.6f, Mathf.Clamp01(w.Age / life));
                var bc = SmashFeel.BandColour; bc.a = SmashFeel.BandAlpha * SmashFeel.WaveAlpha(w.Age, life) * Mathf.Lerp(1f, 0.5f, Mathf.Clamp01(w.Age / life)); w.Band.startColor = w.Band.endColor = bc;
                // dust kicked up along the front while it runs
                if (w.Age <= life && (w.DustT -= dt) <= 0f)
                {
                    w.DustT = SmashFeel.DustEvery;
                    if (feel != null && !LookGate.LowQuality && !FeelSettings.Reduced)
                    {
                        int step = 48 / SmashFeel.DustPoints, off = (int)(w.Age * 97f) % step;   // a shifting start, so the puffs don't line up into spokes
                        for (int k = off; k < 48; k += step) feel.Bursts.Emit(Burst.Dust, buf[k] + (unit[k] * SmashFeel.BandWidth * 0.35f) + Vector3.up * 0.3f, SmashFeel.DustPer, unit[k] + Vector3.up * 0.6f, 1.6f, SmashFeel.BandColour);
                    }
                    DustKicks++;
                }
            }
            for (int i = cracks.Count - 1; i >= 0; i--)
            {
                var c = cracks[i]; c.Age += dt; float a = SmashFeel.CrackAlpha(c.Age);
                if (a <= 0f) { Hide(c); freeCracks.Push(c); cracks.RemoveAt(i); continue; }
                var col = HlPalette.GovDark; col.a = a;
                foreach (var lr in c.Lines) lr.startColor = lr.endColor = col;
            }
            wreckEmit -= dt;
            if (wreckEmit <= 0f && feel != null && runner != null && runner.Raid != null && runner.Raid.Wrecks.Count > 0)
            {   // kr0 2026-11-18: the burning span: orange embers and smoke over every live wreck (the sim's list; no state of its own)
                wreckEmit = SmashFeel.WreckEvery;
                var wr = runner.Raid.Wrecks;
                for (int i = 0; i < wr.Count; i++)
                {
                    var w = wr[i]; var c = new Vector3(w.X, w.Y + 0.4f, w.Z);
                    feel.Bursts.Emit(Burst.Sparks, c, ThrowFeel.Count(3, FeelSettings.Reduced), Vector3.up, w.R * 0.5f, GroundTells.WreckOrange);
                    if (!LookGate.LowQuality) feel.Bursts.Emit(Burst.Steam, c + Vector3.up, 1, Vector3.up, w.R * 0.4f);
                    WreckPuffs++;
                }
            }
            if (fallT > 0f && runner != null && runner.Raid != null)
            {
                fallT -= dt; fallEmit -= dt;
                if (fallEmit <= 0f && feel != null)
                {
                    fallEmit = FallEvery;
                    foreach (var en in runner.Raid.Enemies)
                        if (en.Id == fallId) { feel.Bursts.Emit(Burst.Sparks, new Vector3(en.X, en.CentreY, en.Z), ThrowFeel.Count(4, FeelSettings.Reduced), Vector3.down, 0.7f); FallSparks++; break; }
                }
            }
        }

        void OnDestroy() { Kill(waveMat); Kill(crackMat); Kill(bandMat); }
        static void Kill(Object o) { if (o == null) return; if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }
    }
}
