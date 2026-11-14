using System.Collections.Generic;
using Hardlight.InkKit;
using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;
using UnityEngine.Rendering;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Feel
{
    // The Juggernaut's drone grab and throw, feel layer (GDD-D111, kr0 2026-11-14: "picks up drones right from the air and throws them at players").
    // Views only: everything here reads sim events and sim state (Enemy.State/T/Ax/Az/Grip/HeldBy, Raid.Lobs) and writes nothing back; the sim never
    // waits for an effect. Government red rings on the ground are the tell (art/style/hardlight-ink.md); crew pink and cyan are never used here.
    //   Held drone (EnemyView.HoldInHand, ActorViews.FollowHeld): rides the palm, rotors spin down, lamps flicker.
    //   Throw tell (ThrowTellView): the 3 m and 7 m damage bands as two rings, a reticle that tightens onto the 7 m band and locks for the last
    //                 HlRoster.LobLock seconds (ring thickens), a dotted ghost arc fist to aim.
    //   Flight (LobView): the thrown drone tumbles along the sim's arc with a short red-orange trail.
    //   Landing (ThrowFx): flash, ink burst at 3 m, pale ring at 7 m, dust, wreck debris, shake, and a 3 frame held beat for the pilot the burst hit only.

    /// Pure numbers behind the throw's look and its caps; the EditMode tests read them.
    public static class ThrowFeel
    {
        public const float LockSeconds = HlRoster.LobLock;       // the ring locks exactly when the sim's aim does
        public const float FollowAfter = 0.3f;                     // the view follows the hand after the first 0.3 s of the grab; before it eases from the sim position
        public const int HitStopFrames = 3;
        public const float HitStopSeconds = HitStopFrames / 60f;   // under the 0.08 s cap every held frame in the feel layer keeps
        public const float HitTrauma = 0.2f;                       // extra shake for the pilot the burst hit: with the cue's 0.3 the sum is at most 0.5 (MaxTrauma)
        public const float MaxTrauma = 0.5f;
        public const float NudgeMetres = 0.5f;                     // the camera nudge at the release (PushToward caps at 2 m)
        public const int MaxLobViews = 4, ArcDots = 28;
        public const float ReticleFar = 10.5f, ReticleNear = HlRoster.LobFar + 0.4f;
        public const float StingDelay = 0.35f;                     // after the activation thud's attack, so the two never land in one frame

        // Colours (round 2): the government family only. Unlocked: the palette's GovFlash orange-red, dimmer; locked: a hot red, full strength and thicker.
        // Neither is within 25 degrees of crew pink #ff4f9a (hue 335).
        public static readonly Color UnlockedRed = HlPalette.GovFlash, LockedRed = new Color(1f, 0.28f, 0.24f);
        public static readonly Color BurstCore = new Color(1f, 0.5f, 0.08f), BurstInk = new Color(0.1f, 0.08f, 0.14f, 1f);   // a thrown drone's burst: a dark ink burst with an orange core
        public const float PinkHue = 335f, MinHueGap = 25f;
        public static float HueDeg(Color c) { Color.RGBToHSV(c, out float h, out _, out _); return h * 360f; }
        public static float HueGapToPink(Color c) { float d = Mathf.Abs(HueDeg(c) - PinkHue); return d > 180f ? 360f - d : d; }
        /// Particle counts under reduced effects: half, and the one-frame flare none at all.
        public static int Count(int n, bool reduced) => reduced ? n / 2 : n;
        public const int HeightSamples = 12, RingSegments = 48;

        /// A ring point's height above the centre: the ground's rise or fall sampled at HeightSamples directions on the outer ring (delta[k]), scaled by radius / outer,
        /// so a ring on a ramp or ledge follows the floor instead of cutting into it.
        public static float RingDelta(float[] delta, int seg, int segs, float radius, float outer)
        {
            float f = seg * (float)delta.Length / segs; int k = (int)f; float t = f - k;
            float d = Mathf.Lerp(delta[k % delta.Length], delta[(k + 1) % delta.Length], t);
            return d * Mathf.Clamp01(radius / outer);
        }

        /// Samples the ground round (cx, cz) at the outer radius, relative to cy (clamped to -8..3 m: a wall is not a floor).
        public static void SampleGround(Raid raid, float cx, float cz, float cy, float outer, float[] delta)
        {
            for (int k = 0; k < delta.Length; k++)
            {
                float a = k * Mathf.PI * 2f / delta.Length;
                float y = raid.FloorAt(cx + Mathf.Cos(a) * outer, cz + Mathf.Sin(a) * outer, 0.5f, cy);
                delta[k] = Mathf.Clamp(y - cy, -8f, 3f);
            }
        }

        /// A held drone is drawn this much bigger once in the hand (view only: a 3 m drone on a 20 m boss is a speck at 30 m); eased in with the grab.
        public const float HeldScale = 1.9f;
        public static float HeldScaleAt(float age) => Mathf.Lerp(1f, HeldScale, HeldBlend(age));

        public const float RimRadius = 3.4f;             // the held drone's rim: a camera-facing ring in the red family, a little outside its 1.9x body
        public static float RimPulse(float time, bool reduced) => reduced ? 0.85f : 0.7f + 0.3f * Mathf.Sin(time * 11f);
        /// The grab line from hand to drone: alpha falls from 1 to 0.4 over the grab, width pulses; widths scale with distance like the ring.
        public static float GrabLineAlpha(float age) => Mathf.Lerp(1f, 0.4f, Mathf.Clamp01(age / HlRoster.GrabTime));
        public static float GrabLineWidth(float age, float distScale, bool reduced) => (reduced ? 1.0f : 0.9f + 0.5f * Mathf.Abs(Mathf.Sin(age * 22f))) * distScale;

        public static float Smooth(float x) { x = x < 0 ? 0 : x > 1 ? 1 : x; return x * x * (3f - 2f * x); }

        /// Seconds since the grab began for a boss that holds a drone (-1 when it is not in its Grab or Throw beat).
        public static float GripAge(EState state, float t)
        {
            if (state == EState.Grab) return HlRoster.GrabTime - t;
            if (state == EState.Throw) return HlRoster.GrabTime + (HlRoster.ThrowTell - t);
            return -1f;
        }

        /// 0 at the start of the grab, 1 from FollowAfter on: the share of the way from the drone's sim position to the hand.
        public static float HeldBlend(float age) => age >= FollowAfter ? 1f : Smooth(age / FollowAfter);

        /// Where the held drone view stands: its sim position before the hand takes it, the hand (exactly) after FollowAfter.
        public static Vector3 HeldAt(Vector3 sim, Vector3 hand, float age) => age >= FollowAfter ? hand : Vector3.Lerp(sim, hand, HeldBlend(age));

        /// The palm in world space (BossView.HeldWorld), false when the boss shows no hand (F1 primitives).
        public static bool HandWorld(BossView b, out Vector3 at)
        {
            if (b == null || b.HeldAnchor == null) { at = default; return false; }   // no anchor under the primitive (F1) view: the drone stays at its sim position
            at = b.HeldWorld; return true;
        }

        /// A drone in a fist: rotors wind down (degrees per second) and the lamps flicker (a short flash, never a strobe: under 8 Hz, never above 0.35).
        public static float HeldSpinRate(float current, float dt) => Mathf.MoveTowards(current, 60f, 900f * dt);   // the rotors stall in the fist within a second
        public const float FlickerHz = 7f, FlickerMax = 0.35f;
        public const float StallSeconds = 0.2f;          // the pluck: a full flash for the first 0.2 s of the grab (the rotor stall), 0.4 under reduced effects
        public static float Flicker(float time, int id, bool reduced, float age)
        {
            if (age >= 0f && age < StallSeconds) return reduced ? 0.4f : 1f;
            return Flicker(time, id, reduced);
        }
        public static float Flicker(float time, int id, bool reduced)
        {
            if (reduced) return 0.12f;
            float f = time * FlickerHz + id * 0.37f; f -= Mathf.Floor(f);
            return f < 0.3f ? FlickerMax : f < 0.45f ? 0.1f : 0f;
        }

        public static bool Locked(float tLeft) => tLeft <= LockSeconds;

        public struct RingLook { public float Reticle, Width3, Width7, WidthReticle, Fill, Alpha; public bool Locked; }

        /// The ring's drawing at tLeft seconds before the release (total = HlRoster.ThrowTell). Unlocked the reticle closes in from 10.5 m toward the 7 m
        /// band; at the lock it sits on the band and every line thickens. The damage bands (3 m, 7 m) are never resized: the ring is information, not a mood.
        public static RingLook Ring(float tLeft, float total, float time, bool reduced)
        {
            bool lk = Locked(tLeft);
            float p = Mathf.Clamp01((total - tLeft) / Mathf.Max(0.01f, total - LockSeconds)); p = 1f - (1f - p) * (1f - p);
            var r = new RingLook { Locked = lk };
            r.Reticle = lk ? HlRoster.LobFar : Mathf.Lerp(ReticleFar, ReticleNear, p);
            r.Width3 = lk ? 1.3f : 0.75f; r.Width7 = lk ? 0.8f : 0.55f; r.WidthReticle = lk ? 1.1f : 0.6f;
            r.Fill = lk ? 0.4f : 0.18f;
            r.Alpha = lk || reduced ? 1f : 0.85f + 0.15f * Mathf.Sin(time * (6f + 10f * p));
            return r;
        }

        /// Line widths grow with the camera's distance so the ring reads from 40 m (about 20 px at 1080p there).
        public static float DistanceScale(float metres) => Mathf.Clamp(metres / 30f, 1f, 2.2f);

        public static float Flight(float range) => Mathf.Max(HlRoster.LobFlightMin, Mathf.Min(HlRoster.LobFlightMax, range / HlRoster.LobSpeed));

        /// A point on the preview arc, u 0 (fist) to 1 (aim): the sim's flight time and gravity, continuous.
        public static Vector3 ArcPoint(Vector3 from, Vector3 aim, float u)
        {
            float dx = aim.x - from.x, dz = aim.z - from.z, f = Flight(Mathf.Sqrt(dx * dx + dz * dz)), g = HlRoster.LobGravity, t = u * f;
            float vy = (aim.y - from.y + 0.5f * g * f * f) / f;
            return new Vector3(from.x + dx * u, from.y + vy * t - 0.5f * g * t * t, from.z + dz * u);
        }

        /// A lob's drawn position: the sim state of this tick (alpha 0) and of the next (alpha 1), exactly, because the sim steps Vy -= g dt, then Y += Vy dt.
        public static Vector3 LobAt(in Lob l, float alpha)
        {
            const float dt = FixedClock.Dt;
            return new Vector3(l.X + l.Vx * dt * alpha, l.Y + (l.Vy - HlRoster.LobGravity * dt) * dt * alpha, l.Z + l.Vz * dt * alpha);
        }

        /// Seconds the burst holds the frame for local pilot idx: HitStopSeconds when this tick's MechHit for that pilot came from the burst point, else 0.
        /// Derived from the event payloads alone (the tick's events), so both machines of a co-op raid agree on who is held.
        public static float HitStopFor(IReadOnlyList<HlEvent> tick, in HlEvent impact, int localIdx)
        {
            if (tick == null) return 0f;
            for (int i = 0; i < tick.Count; i++)
            {
                var h = tick[i];
                if (h.Type == HlEv.MechHit && h.A == localIdx && h.X == impact.X && h.Y == impact.Y && h.Z == impact.Z) return HitStopSeconds;
            }
            return 0f;
        }

        /// The release's camera nudge in metres at distance from the release: small, fading with distance, none far away.
        public static float Nudge(float metres, bool reduced) => NudgeMetres * FeelCues.Falloff(metres) * (reduced ? 0.5f : 1f) * (metres > 80f ? 0f : 1f);
    }

    /// Event to cue for the five throw events. Proportional: the grab is a mechanical close, the tell a warning as loud as the strike, the burst a boom
    /// quieter than the boss's slam. No hit-stop here: only the pilot the burst hit is held, and that is decided from the tick (ThrowFeel.HitStopFor).
    public static class ThrowCues
    {
        public const float StingVolume = 0.7f;

        public static Cue For(in HlEvent e)
        {
            switch (e.Type)
            {
                case HlEv.BossGrab: return new Cue { Sound = Sfx.GrabServo, Volume = 0.85f, Pitch = 1f, World = true };
                case HlEv.BossThrowTell: return new Cue { Sound = Sfx.ThrowWarn, Volume = TellLoud.Lock * 0.95f, Pitch = 1f, World = true };
                case HlEv.BossThrow: return new Cue { Sound = Sfx.ThrowWhoosh, Volume = 0.85f, Pitch = 1f, Burst = Burst.Steam, Count = 6, Trauma = 0.08f, World = true, Stop = Sfx.ThrowWarn };
                case HlEv.LobImpact: return new Cue { Sound = Sfx.LobBoom, Volume = 1f, Pitch = 1f, Trauma = 0.3f, World = true, Gap = 0.05f };   // only the repeated sound is gated (50 ms), never the landing's looks or the pilot's held beat
                case HlEv.BossGripBreak: return new Cue { Sound = Sfx.GripHiss, Volume = 0.75f, Pitch = e.V >= 1f ? 0.85f : 1f, Burst = Burst.Steam, Count = 12, Trauma = 0.05f, World = true, Stop = Sfx.ThrowWarn };
                default: return default;
            }
        }

        public static Cue Sting() => new Cue { Sound = Sfx.BossSting, Volume = StingVolume, Pitch = 1f };
    }

    /// The boss-arrives stinger fires once per activation, ThrowFeel.StingDelay after Raid.ActivatedAt (a pure function of the sim tick: both machines
    /// agree), never on a stale activation (a loaded or jumped raid), and resets with the raid.
    public sealed class StingClock
    {
        public const int LateTicks = 90;
        int firedFor = -2;
        public static int DelayTicks => Mathf.RoundToInt(ThrowFeel.StingDelay * FixedClock.Hz);
        public bool Poll(int activatedAt, int tick)
        {
            if (activatedAt < 0) { firedFor = -2; return false; }
            if (firedFor == activatedAt || tick < activatedAt + DelayTicks || tick > activatedAt + DelayTicks + LateTicks) return false;
            firedFor = activatedAt; return true;
        }
        public void Clear() => firedFor = -2;
    }

    /// The red ring under the aim point for the 0.9 s throw tell. One at a time (one boss). Reads the boss's Enemy each frame: State must stay Throw.
    public sealed class ThrowTellView : MonoBehaviour
    {
        const int Seg = 48;
        static readonly Color Red = ThrowFeel.LockedRed, Pale = ThrowFeel.UnlockedRed;   // government red family only (hue test): unlocked is thinner and dimmer, locked thick and full
        readonly float[] delta = new float[ThrowFeel.HeightSamples]; Vector2 sampledAt = new Vector2(float.NaN, 0f); float sampledY;
        static Vector3[] unit;
        LineRenderer reticle, r3, r7, arc; MeshRenderer fill, fill7; Material lineMat, fillMat, fill7Mat, arcMat; Texture2D dots; Mesh disc;
        readonly Vector3[] buf = new Vector3[Seg]; readonly Vector3[] arcBuf = new Vector3[ThrowFeel.ArcDots];
        int bossId; bool wasLocked;
        public bool Active { get; private set; }
        public bool Locked { get; private set; }
        public float ReticleRadius { get; private set; }
        public float Width3 { get; private set; }
        public Vector3 AimAt { get; private set; }
        public int BossId => bossId;
        public int LocksSeen { get; private set; }
        public System.Action<bool> LockEdge;                  // true on the frame the ring locks (the feel layer adds the flare)
        public System.Action Ended;

        public void Begin(int boss) { bossId = boss; Active = true; Landing = false; wasLocked = false; sampledAt = new Vector2(float.NaN, 0f); Locked = false; EnsureBuilt(); Show(true); }

        public void End()
        {
            if (!Active) return;
            Active = false; Locked = false; bossId = 0; Show(false); Ended?.Invoke();
        }

        void Show(bool on) { if (reticle == null) return; reticle.gameObject.SetActive(on); r3.gameObject.SetActive(on); r7.gameObject.SetActive(on); arc.gameObject.SetActive(on); fill.gameObject.SetActive(on); fill7.gameObject.SetActive(on); }

        void EnsureBuilt()
        {
            if (reticle != null) return;
            if (unit == null) { unit = new Vector3[Seg]; for (int i = 0; i < Seg; i++) { float a = i * Mathf.PI * 2f / Seg; unit[i] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); } }
            var sprite = HlShaderRefs.Find("Sprites/Default");
            lineMat = new Material(sprite) { name = "throw ring" }; fillMat = new Material(sprite) { name = "throw fill" }; fill7Mat = new Material(sprite) { name = "throw fill 7" };
            dots = new Texture2D(8, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point, name = "throw dots" };
            for (int i = 0; i < 8; i++) dots.SetPixel(i, 0, i < 4 ? Color.white : new Color(1, 1, 1, 0));
            dots.Apply();
            arcMat = new Material(sprite) { name = "throw arc", mainTexture = dots };
            reticle = Ring("reticle"); r3 = Ring("band 3 m"); r7 = Ring("band 7 m");
            arc = new GameObject("arc").AddComponent<LineRenderer>(); arc.transform.SetParent(transform, false);
            arc.sharedMaterial = arcMat; arc.useWorldSpace = true; arc.positionCount = ThrowFeel.ArcDots; arc.shadowCastingMode = ShadowCastingMode.Off;
            arc.textureMode = LineTextureMode.Tile; arc.textureScale = new Vector2(0.6f, 1f); arc.alignment = LineAlignment.View;
            disc = new Mesh { name = "throw disc" };
            var v = new Vector3[Seg + 1]; var t = new int[Seg * 3]; v[0] = Vector3.zero;
            for (int i = 0; i < Seg; i++) { v[i + 1] = unit[i]; t[i * 3] = 0; t[i * 3 + 1] = (i + 1) % Seg + 1; t[i * 3 + 2] = i + 1; }
            disc.vertices = v; disc.triangles = t; disc.RecalculateBounds();
            var go = new GameObject("fill"); go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = disc; fill = go.AddComponent<MeshRenderer>(); fill.sharedMaterial = fillMat; fill.shadowCastingMode = ShadowCastingMode.Off;
            var go7 = new GameObject("fill 7 m"); go7.transform.SetParent(transform, false);
            go7.AddComponent<MeshFilter>().sharedMesh = disc; fill7 = go7.AddComponent<MeshRenderer>(); fill7.sharedMaterial = fill7Mat; fill7.shadowCastingMode = ShadowCastingMode.Off;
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
            for (int i = 0; i < Seg; i++) { buf[i] = c + unit[i] * radius; buf[i].y += ThrowFeel.RingDelta(delta, i, Seg, radius, HlRoster.LobFar); }
            lr.SetPositions(buf);
        }

        void Update() { var r = HlRunner.Instance; Tick(Time.deltaTime, r != null ? r.Raid : null, r != null ? r.Cam : null, Time.unscaledTime); }

        /// One frame: finds the boss in the raid, ends the ring when it is no longer in its Throw beat, else draws it. No allocation.
        public void Tick(float dt, Raid raid, Camera cam, float time)
        {
            if (Landing) { TickLanding(raid, cam, time); return; }
            if (!Active) return;
            Enemy b = null;
            if (raid != null) foreach (var e in raid.Enemies) if (e.Id == bossId) { b = e; break; }
            if (b == null || !b.Alive || b.State != EState.Throw) { End(); return; }
            var look = ThrowFeel.Ring(b.T, HlRoster.ThrowTell, time, FeelSettings.Reduced);
            var c = new Vector3(b.Ax, b.Ay + 0.2f, b.Az);
            Locked = look.Locked; ReticleRadius = look.Reticle;
            if (Locked && !wasLocked) { LocksSeen++; LockEdge?.Invoke(true); }
            wasLocked = Locked;
            Draw(raid, cam, c, look);
            // the ghost arc: fist to aim, the sim's own flight time and gravity; a dotted line in the ring's red
            float k = cam != null ? ThrowFeel.DistanceScale(Vector3.Distance(cam.transform.position, c)) : 1f;
            Vector3 from = new Vector3(b.X, b.Y + b.H * 0.9f, b.Z);
            if (b.Grip != 0) foreach (var e in raid.Enemies) if (e.Id == b.Grip) { from = new Vector3(e.X, e.Y, e.Z); break; }
            for (int i = 0; i < ThrowFeel.ArcDots; i++) arcBuf[i] = ThrowFeel.ArcPoint(from, c, i / (ThrowFeel.ArcDots - 1f));
            arc.SetPositions(arcBuf); arc.widthMultiplier = 0.35f * k;
            var ac = Red; ac.a = Locked ? 0.95f : 0.6f; arc.startColor = arc.endColor = ac;
        }

        /// The release to the burst (GF-4): the ring stays, locked, exactly where the sim aimed, for as long as a lob of this boss is in flight; it goes when the burst does.
        public bool Landing { get; private set; }
        public void BeginLanding(int boss, Vector3 aim)
        {
            EnsureBuilt(); bossId = boss; Landing = true; Locked = true; landAim = aim; AimAt = aim; sampledAt = new Vector2(float.NaN, 0f);
            Show(true); arc.gameObject.SetActive(false);
        }
        public void EndLanding() { if (!Landing) return; Landing = false; Locked = false; Show(false); }
        Vector3 landAim;

        void TickLanding(Raid raid, Camera cam, float time)
        {
            bool flying = false;
            if (raid != null && raid.State == RaidState.Playing) for (int i = 0; i < raid.Lobs.Count; i++) if (raid.Lobs[i].From == bossId) { flying = true; break; }
            if (!flying) { EndLanding(); return; }
            var look = ThrowFeel.Ring(0f, HlRoster.ThrowTell, time, FeelSettings.Reduced);
            ReticleRadius = look.Reticle;
            Draw(raid, cam, landAim, look);
        }

        /// The ring's drawing at centre c: the 3 m band, the 7 m band at their true radii (MeasuredRadius reads the points back), the reticle, two faint fills (3 m and 7 m).
        void Draw(Raid raid, Camera cam, Vector3 c, ThrowFeel.RingLook look)
        {
            bool reduced = FeelSettings.Reduced; AimAt = c;
            float k = cam != null ? ThrowFeel.DistanceScale(Vector3.Distance(cam.transform.position, c)) : 1f;
            Width3 = look.Width3 * k;
            if (raid != null && (float.IsNaN(sampledAt.x) || Mathf.Abs(sampledAt.x - c.x) + Mathf.Abs(sampledAt.y - c.z) > 0.5f || Mathf.Abs(sampledY - c.y) > 0.5f))
            { ThrowFeel.SampleGround(raid, c.x, c.z, c.y, HlRoster.LobFar, delta); sampledAt = new Vector2(c.x, c.z); sampledY = c.y; }   // the rings follow slopes and ledges
            Place(reticle, c, look.Reticle); Place(r3, c, HlRoster.LobNear); Place(r7, c, HlRoster.LobFar);
            reticle.widthMultiplier = look.WidthReticle * k; r3.widthMultiplier = look.Width3 * k; r7.widthMultiplier = look.Width7 * k;
            var col = look.Locked ? Red : Dim(Pale); col.a = look.Alpha; reticle.startColor = reticle.endColor = col;
            var c3 = Red; c3.a = look.Alpha; r3.startColor = r3.endColor = c3;
            var c7 = look.Locked ? Red : Dim(Pale); c7.a = 0.7f + 0.3f * look.Alpha * (look.Locked ? 1f : 0.6f); r7.startColor = r7.endColor = c7;
            var fc = Red; fc.a = look.Fill * (reduced ? 0.8f : (0.7f + 0.3f * look.Alpha)); fillMat.color = fc;
            fill.transform.position = c; fill.transform.localScale = new Vector3(HlRoster.LobNear, 1f, HlRoster.LobNear);
            var f7 = Red; f7.a = look.Fill * 0.35f; fill7Mat.color = f7;                                   // the 14 m damage area reads as an area, not only a line
            fill7.transform.position = c + Vector3.down * 0.02f; fill7.transform.localScale = new Vector3(HlRoster.LobFar, 1f, HlRoster.LobFar);
        }

        /// The horizontal distance from the aim point to a band's first point, as drawn (3 or 7): the tests read the true radii back from the lines.
        public float MeasuredRadius(int band) { var lr = band == 3 ? r3 : r7; var p = lr.GetPosition(0); return new Vector2(p.x - AimAt.x, p.z - AimAt.z).magnitude; }

        static Color Dim(Color c) { c.r *= 0.92f; c.g *= 0.92f; c.b *= 0.92f; return c; }   // same hue, less brightness
        public int LineCount => reticle == null ? 0 : 4;
        public bool ShowingAnything => reticle != null && reticle.gameObject.activeSelf;

        void OnDestroy()
        {
            Kill(lineMat); Kill(fillMat); Kill(fill7Mat); Kill(arcMat); Kill(dots); Kill(disc);
        }
        static void Kill(Object o) { if (o == null) return; if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }
    }

    /// The thrown drones in flight: a spinning, tumbling inked silhouette per Lob in Raid.Lobs, drawn at the sim's arc between ticks, with a short
    /// red-orange trail. A view is bound to its lob by the aim point, so one landing never moves another's drone. Pooled; gone the frame its lob is.
    public sealed class LobView : MonoBehaviour
    {
        sealed class V { public GameObject Go; public Transform Body; public TrailRenderer Trail; public float Age; public int From, Launch; public Vector3 Last; public bool Used; public int Seed; }
        readonly List<V> live = new List<V>(); readonly Stack<V> free = new Stack<V>();
        Material trailMat; int serial;
        public const float MatchMetres = 12f;       // a lob moves at most 32 m/s: a view follows the nearest lob of the same boss within 12 m of where it last was
        public int Active => live.Count;
        public Vector3 PositionOf(int i) => live[i].Go.transform.position;
        public int LaunchOf(int i) => live[i].Launch;
        public float AgeOf(int i) => live[i].Age;

        void Update() { var r = HlRunner.Instance; if (r != null) Tick(Time.deltaTime, r.Raid, r.Alpha); }

        /// One frame. A view is bound to its lob by a stable key: the boss that threw it (From), the tick it was first seen (Launch) and where it last was, matched to the
        /// nearest lob of the same boss, so two lobs with the same aim point never swap views and an earlier lob landing never moves a later one's drone.
        public void Tick(float dt, Raid raid, float alpha)
        {
            for (int i = 0; i < live.Count; i++) live[i].Used = false;
            if (raid != null && raid.State == RaidState.Playing)
                for (int i = 0; i < raid.Lobs.Count; i++)
                {
                    var l = raid.Lobs[i]; V v = null; float best = MatchMetres * MatchMetres; var at = new Vector3(l.X, l.Y, l.Z);
                    for (int k = 0; k < live.Count; k++)
                    {
                        var c = live[k]; if (c.Used || c.From != l.From) continue;
                        float d = (c.Last - at).sqrMagnitude; if (d < best) { best = d; v = c; }
                    }
                    if (v == null) { if (live.Count >= ThrowFeel.MaxLobViews) continue; v = Take(); v.From = l.From; v.Launch = raid.Tick; v.Age = 0f; Place(v, l, alpha); v.Trail.Clear(); }
                    v.Used = true; v.Age += dt; v.Last = at; Place(v, l, alpha);
                    v.Body.localRotation = Quaternion.Euler(v.Age * 640f + v.Seed * 37f, v.Age * 380f, v.Age * 250f);       // spinning and tumbling
                }
            for (int i = live.Count - 1; i >= 0; i--) if (!live[i].Used) { Release(live[i]); live.RemoveAt(i); }
        }

        void Place(V v, in Lob l, float alpha) => v.Go.transform.position = ThrowFeel.LobAt(l, alpha);

        V Take()
        {
            V v;
            if (free.Count > 0) { v = free.Pop(); v.Go.SetActive(true); }
            else
            {
                v = new V { Go = new GameObject("lob drone"), Seed = serial++ };
                v.Go.transform.SetParent(transform, false);
                v.Body = PInk.Pivot(v.Go.transform, "tumble", Vector3.zero);
                float s = HlTune.DroneRadius * 1.4f; v.Body.localScale = Vector3.one * s;
                var red = InkVolumeFactory.Lit(HlPalette.GovRed); var dark = InkVolumeFactory.Lit(HlPalette.GovDark); var lamp = InkVolumeFactory.Lit(HlPalette.GovGlow, HlPalette.GovGlow * 1.6f, HlPalette.GovGlow);
                PInk.Ball(v.Body, new Vector3(0, 0.05f, 0), new Vector3(1.3f, 0.85f, 1.3f), red);
                PInk.Cyl(v.Body, new Vector3(0, -0.12f, 0), 1.45f, 0.2f, dark);
                PInk.Ball(v.Body, new Vector3(0, -0.05f, 0.58f), new Vector3(0.38f, 0.3f, 0.3f), lamp);
                for (int i = 0; i < 4; i++)
                {
                    var arm = PInk.Pivot(v.Body, "Arm", Vector3.zero, new Vector3(0, 45 + i * 90, 0));
                    PInk.Box(arm, new Vector3(0, 0.1f, 0.95f), new Vector3(0.18f, 0.14f, 1.0f), dark);
                    PInk.Cyl(arm, new Vector3(0, 0.22f, 1.5f), 0.85f, 0.04f, dark);
                }
                foreach (var r in v.Go.GetComponentsInChildren<MeshRenderer>(true)) { r.shadowCastingMode = ShadowCastingMode.Off; r.renderingLayerMask = (r.renderingLayerMask & ~HlLook.ActorLayer) | HlLook.EnemyLayer; }
                if (trailMat == null) trailMat = new Material(HlShaderRefs.Find("Sprites/Default")) { name = "lob trail" };
                v.Trail = v.Go.AddComponent<TrailRenderer>(); v.Trail.sharedMaterial = trailMat; v.Trail.time = 0.28f; v.Trail.widthMultiplier = 1.1f; v.Trail.minVertexDistance = 0.4f;
                v.Trail.shadowCastingMode = ShadowCastingMode.Off; v.Trail.numCapVertices = 2;
                var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.55f, 0.15f), 0f), new GradientColorKey(new Color(1f, 0.16f, 0.2f), 1f) }, new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
                v.Trail.colorGradient = g; v.Trail.widthCurve = new AnimationCurve(new Keyframe(0, 1), new Keyframe(1, 0));
            }
            live.Add(v); return v;
        }

        void Release(V v) { v.Trail.Clear(); v.Go.SetActive(false); free.Push(v); }

        public void Clear() { for (int i = live.Count - 1; i >= 0; i--) Release(live[i]); live.Clear(); }

        void OnDestroy() { if (trailMat != null) { if (Application.isPlaying) Destroy(trailMat); else DestroyImmediate(trailMat); } }
    }

    /// Wires the throw's events to its looks: the ring, the held-drone sparks, the release nudge and the landing. Created by HlFeel.
    public sealed class ThrowFx : MonoBehaviour
    {
        HlRunner runner; HlFeel feel;
        public ThrowTellView Tell { get; private set; }
        public LobView Lobs { get; private set; }
        readonly StingClock sting = new StingClock();
        readonly RateGate gate = new RateGate();
        sealed class Wave { public LineRenderer Lr; public float Age, Life, From, To, Width; public Color Col; public readonly float[] Delta = new float[ThrowFeel.HeightSamples]; }
        readonly List<Wave> waves = new List<Wave>(); readonly Stack<Wave> freeWaves = new Stack<Wave>();
        Material waveMat; static Vector3[] unit; readonly Vector3[] buf = new Vector3[48];
        public const int MaxWaves = 6;
        public int ActiveWaves => waves.Count;
        public int Stings { get; private set; }
        public int Landings { get; private set; }          // every LobImpact lands: visuals are never gated (tests read these)
        public int Holds { get; private set; }
        public System.Action<Burst, int> Emitted;        // every burst the landing asks for (tests read it; the same call feeds HlBursts)
        LineRenderer grab, grabCore; Material grabMat; int grabBoss, grabDrone; float grabAge; public bool GrabLineOn => grab != null && grab.gameObject.activeSelf;
        void Emit(Burst b, Vector3 at, int n, Vector3 dir, float size, Color? tint = null) { Emitted?.Invoke(b, n); if (feel != null) feel.Bursts.Emit(b, at, n, dir, size, tint); }
        public float HoldTotal { get; private set; }

        public void Init(HlRunner r, HlFeel f)
        {
            runner = r; feel = f;                                  // f may be null in tests: the looks that need the feel layer are skipped
            Tell = new GameObject("throw tell").AddComponent<ThrowTellView>(); Tell.transform.SetParent(transform, false);
            Tell.Ended += () => { if (feel != null && feel.Audio != null) feel.Audio.Stop(Sfx.ThrowWarn); };   // a tell that dies unthrown (boss down, Blackout) cuts its tone
            Tell.LockEdge += _ => { if (feel != null && !FeelSettings.Reduced && Tell.AimAt != default) feel.Bursts.Emit(Burst.RedFlare, Tell.AimAt + Vector3.up * 0.5f, 2, Vector3.zero, 2.5f); };
            Lobs = new GameObject("lobs").AddComponent<LobView>(); Lobs.transform.SetParent(transform, false);
        }

        public void Clear() { StopGrabLine(); Tell.End(); Tell.EndLanding(); if (feel != null && feel.Audio != null) feel.Audio.Stop(Sfx.ThrowWarn); Lobs.Clear(); sting.Clear(); for (int i = waves.Count - 1; i >= 0; i--) { waves[i].Lr.gameObject.SetActive(false); freeWaves.Push(waves[i]); } waves.Clear(); }

        public void OnSim(in HlEvent e) => OnSim(e, runner != null ? runner.Raid : null);

        public void OnSim(in HlEvent e, Raid raid)
        {
            if (raid == null) return;
            switch (e.Type)
            {
                case HlEv.BossGrab: StartGrabLine(e.A, e.B); break;
                case HlEv.BossThrowTell:
                    StopGrabLine(); Tell.Begin(e.A);
                    if (!FeelSettings.Reduced) Emit(Burst.Sparks, HandOf(raid, e.A), 8, Vector3.down, 1f);      // the fist closing on it
                    break;
                case HlEv.BossThrow:
                    Tell.End(); Tell.BeginLanding(e.A, new Vector3(e.X2, e.Y2 + 0.2f, e.Z2));      // GF-4: the ring stays until the burst
                    if (runner != null && feel != null && runner.Cam != null)
                    {
                        var rel = new Vector3(e.X, e.Y, e.Z); var mid = (rel + new Vector3(e.X2, e.Y2, e.Z2)) * 0.5f; var cp = runner.Cam.transform.position;
                        float push = ThrowFeel.Nudge(Vector3.Distance(cp, rel), FeelSettings.Reduced);
                        if (push > 0f) feel.CameraFx.PushToward(mid - cp, push);
                    }
                    break;
                case HlEv.BossGripBreak:
                    StopGrabLine(); Tell.End(); Tell.EndLanding();
                    Emit(Burst.Sparks, new Vector3(e.X, e.Y, e.Z), ThrowFeel.Count(14, FeelSettings.Reduced), Vector3.down, 1f);
                    break;
                case HlEv.LobImpact: Land(e, raid, runner != null ? runner.TickEvents : null, runner != null ? runner.LocalIdx : 0); break;
            }
        }

        static Vector3 HandOf(Raid raid, int bossId)
        {
            foreach (var en in raid.Enemies) if (en.Id == bossId) return new Vector3(en.X, en.Y + en.H * 0.8f, en.Z);
            return Vector3.zero;
        }

        /// One burst. Every impact draws its flash, shards, rings and dust, and holds the frame for the pilot it hit: nothing here is rate gated (two lobs in one
        /// tick both land). Only the repeated boom is gated, by the cue's 50 ms Gap in HlFeel. feel may be null (tests): then only the counters and rings run.
        public void Land(in HlEvent e, Raid raid, IReadOnlyList<HlEvent> tick, int localIdx)
        {
            var at = new Vector3(e.X, e.Y, e.Z); Landings++;
            bool reduced = FeelSettings.Reduced;
            if (feel != null) feel.Bursts.Floor(at.y - 0.5f);
            if (!reduced) Emit(Burst.RedFlare, at + Vector3.up * 0.8f, 4, Vector3.zero, 3f);                                  // the flash (none under reduced effects)
            Emit(Burst.Kill, at + Vector3.up * 0.6f, ThrowFeel.Count(26, reduced), Vector3.zero, 1.2f, ThrowFeel.BurstCore);   // the wreck: dark ink shards and orange chunks
            Emit(Burst.Shards, at, ThrowFeel.Count(22, reduced), Vector3.zero, HlRoster.LobNear);                             // the ink burst, to 3 m
            Emit(Burst.DustRing, at, ThrowFeel.Count(36, reduced), Vector3.zero, HlRoster.LobFar * 0.7f);                      // dust, out to the pale ring
            AddWave(raid, at + Vector3.up * 0.4f, 0.3f, 2.6f, 0.22f, 3.2f, ThrowFeel.BurstCore);                               // the orange core
            AddWave(raid, at + Vector3.up * 0.3f, 0.6f, HlRoster.LobNear, 0.25f, 2.4f, ThrowFeel.BurstInk);          // ink ring (3 m)
            AddWave(raid, at + Vector3.up * 0.35f, 1.0f, HlRoster.LobFar, 0.45f, 2.2f, new Color(0.96f, 0.9f, 0.88f, 1f));          // pale ring (7 m)
            // only the pilot this burst hit feels it in the lens: a 3 frame held beat, a heavier shake (cue 0.3 + 0.2 <= 0.5), the impact frame (reduced effects drop them)
            float hs = ThrowFeel.HitStopFor(tick, e, localIdx);
            if (hs > 0f)
            {
                Holds++; HoldTotal += hs;
                if (feel != null) { feel.HoldFrame(hs); feel.CameraFx.Shake.Add(ThrowFeel.HitTrauma); feel.Hud.Impact(); }
            }
        }

        void StartGrabLine(int boss, int drone)
        {
            if (grab == null)
            {
                grabMat = new Material(HlShaderRefs.Find("Sprites/Default")) { name = "grab line" };
                grab = new GameObject("grab line").AddComponent<LineRenderer>(); grab.transform.SetParent(transform, false);
                grab.sharedMaterial = grabMat; grab.useWorldSpace = true; grab.positionCount = 2; grab.shadowCastingMode = ShadowCastingMode.Off; grab.alignment = LineAlignment.View;
                grabCore = new GameObject("grab core").AddComponent<LineRenderer>(); grabCore.transform.SetParent(grab.transform, false);   // a hot pale core so the red line is not lost against the red boss
                grabCore.sharedMaterial = grabMat; grabCore.useWorldSpace = true; grabCore.positionCount = 2; grabCore.shadowCastingMode = ShadowCastingMode.Off; grabCore.alignment = LineAlignment.View;
            }
            grabBoss = boss; grabDrone = drone; grabAge = 0f; grab.gameObject.SetActive(true);
        }
        void StopGrabLine() { if (grab != null) grab.gameObject.SetActive(false); grabBoss = 0; }

        /// GF-6: a red line from the boss's hand to the drone for the 0.6 s of the grab, so the pluck reads from far away. Ends with the grab.
        void TickGrab(float dt, Raid raid)
        {
            if (grabBoss == 0 || raid == null) return;
            Enemy b = null, d = null;
            foreach (var e in raid.Enemies) { if (e.Id == grabBoss) b = e; else if (e.Id == grabDrone) d = e; }
            if (b == null || d == null || b.State != EState.Grab) { StopGrabLine(); return; }
            grabAge += dt;
            Vector3 hand = new Vector3(b.X, b.Y + b.H * 0.8f, b.Z);
            if (runner != null && runner.Actors != null) foreach (var v in runner.Actors.EnemyViews) if (v.Id == b.Id) { if (ThrowFeel.HandWorld(v.BossKit, out var h)) hand = h; break; }
            var cam = runner != null ? runner.Cam : null; var dp = new Vector3(d.X, d.Y, d.Z);
            float k = cam != null ? ThrowFeel.DistanceScale(Vector3.Distance(cam.transform.position, dp)) : 1f;
            grab.SetPosition(0, hand); grab.SetPosition(1, dp); grabCore.SetPosition(0, hand); grabCore.SetPosition(1, dp); grabCore.widthMultiplier = ThrowFeel.GrabLineWidth(grabAge, k, FeelSettings.Reduced) * 0.35f; grabCore.startColor = grabCore.endColor = new Color(1f, 0.86f, 0.6f, ThrowFeel.GrabLineAlpha(grabAge)); grab.widthMultiplier = ThrowFeel.GrabLineWidth(grabAge, k, FeelSettings.Reduced);
            var c = ThrowFeel.LockedRed; c.a = ThrowFeel.GrabLineAlpha(grabAge); grab.startColor = grab.endColor = c;
        }

        void AddWave(Raid raid, Vector3 c, float from, float to, float life, float width, Color col)
        {
            if (waves.Count >= MaxWaves) return;
            if (unit == null) { unit = new Vector3[48]; for (int i = 0; i < 48; i++) { float a = i * Mathf.PI * 2f / 48; unit[i] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); } }
            Wave w;
            if (freeWaves.Count > 0) w = freeWaves.Pop();
            else
            {
                if (waveMat == null)
                {
                    waveMat = new Material(HlShaderRefs.Find("Sprites/Default")) { name = "lob wave" };
                    waveMat.renderQueue = 3500;                                                              // above the dust puffs (round 2: the rings were hidden under them)
                    waveMat.SetInt("unity_GUIZTestMode", (int)CompareFunction.LessEqual);                    // depth tested: never painted through a wall, the boss or the pilot's own mech
                }
                var lr = new GameObject("lob wave").AddComponent<LineRenderer>(); lr.transform.SetParent(transform, false);
                lr.sharedMaterial = waveMat; lr.useWorldSpace = true; lr.loop = true; lr.positionCount = 48; lr.shadowCastingMode = ShadowCastingMode.Off;
                w = new Wave { Lr = lr };
            }
            w.Lr.gameObject.SetActive(true); w.Age = 0; w.Life = life; w.From = from; w.To = to; w.Width = width; w.Col = col; w.Lr.transform.position = c;
            if (raid != null) ThrowFeel.SampleGround(raid, c.x, c.z, c.y, HlRoster.LobFar, w.Delta); else System.Array.Clear(w.Delta, 0, w.Delta.Length);   // the ring follows the ground
            waves.Add(w);
        }

        void Update() { Tick(Time.deltaTime); }

        /// One frame: advances the landing rings and plays the boss-arrives stinger when its tick comes.
        public void Tick(float dt) => Tick(dt, runner != null ? runner.Raid : null);

        public void Tick(float dt, Raid raid)
        {
            TickGrab(dt, raid);
            for (int i = waves.Count - 1; i >= 0; i--)
            {
                var w = waves[i]; w.Age += dt; float p = w.Age / w.Life;
                if (p >= 1f) { w.Lr.gameObject.SetActive(false); freeWaves.Push(w); waves.RemoveAt(i); continue; }
                float r = Mathf.Lerp(w.From, w.To, 1f - (1f - p) * (1f - p)); var c = w.Lr.transform.position;
                for (int k = 0; k < 48; k++) { buf[k] = c + unit[k] * r; buf[k].y += ThrowFeel.RingDelta(w.Delta, k, 48, r, HlRoster.LobFar); }
                w.Lr.SetPositions(buf); w.Lr.widthMultiplier = w.Width * (1f - p) + 0.1f;
                var col = w.Col; col.a *= 1f - p; w.Lr.startColor = w.Lr.endColor = col;
            }
            if (feel != null && raid != null && raid.State == RaidState.Playing && sting.Poll(raid.ActivatedAt, raid.Tick))
            {
                Stings++;
                var c = ThrowCues.Sting();
                if (gate.Pass(2, Time.unscaledTime, 2f)) feel.Audio.Play(c.Sound, c.Volume, c.Pitch, null);
            }
        }

        void OnDestroy() { foreach (var m in new[] { waveMat, grabMat }) if (m != null) { if (Application.isPlaying) Destroy(m); else DestroyImmediate(m); } }
    }

    /// Puts the held drones in the boss's palm after BossView has moved it (BossView.LateUpdate runs at order 0). A tiny component of its own, so only this one
    /// LateUpdate runs late and ActorViews.Update keeps its place in the frame.
    [DefaultExecutionOrder(100)]
    public sealed class HeldFollow : MonoBehaviour
    {
        public ActorViews Actors;
        public readonly HeldRim Rim = new HeldRim();
        void LateUpdate()
        {
            if (Actors == null) return;
            Actors.FollowHeld();
            var r = HlRunner.Instance; Rim.Draw(Actors.HeldViews, r != null ? r.Cam : null, Time.unscaledTime, FeelSettings.Reduced, transform);
        }
        void OnDestroy() { Rim.Dispose(); }
    }

    /// GF-9: a bright rim round every held drone (a camera-facing ring in the government red, pulsing), so the one in the fist stands out from free drones and the
    /// walker. Pooled lines, no per-frame allocation; one per held drone (at most 2 drawn).
    public sealed class HeldRim
    {
        public const int Segments = 32, Max = 2;
        readonly LineRenderer[] lines = new LineRenderer[Max]; readonly Vector3[] pts = new Vector3[Segments]; Material mat;
        public int Shown { get; private set; }

        public void Draw(IReadOnlyList<EnemyView> held, Camera cam, float time, bool reduced, Transform parent)
        {
            int n = 0;
            if (held != null && cam != null)
                for (int i = 0; i < held.Count && n < Max; i++)
                {
                    var v = held[i]; if (!v) continue;
                    var lr = lines[n] != null ? lines[n] : (lines[n] = Make(parent));
                    var ct = cam.transform; Vector3 c = v.transform.position, right = ct.right, up = ct.up;
                    float r = ThrowFeel.RimRadius * (v.transform.localScale.x / ThrowFeel.HeldScale);
                    for (int k = 0; k < Segments; k++) { float a = k * Mathf.PI * 2f / Segments; pts[k] = c + (right * Mathf.Cos(a) + up * Mathf.Sin(a)) * r; }
                    lr.SetPositions(pts); lr.gameObject.SetActive(true);
                    float dist = Vector3.Distance(ct.position, c);
                    lr.widthMultiplier = 0.4f * ThrowFeel.DistanceScale(dist);
                    var col = ThrowFeel.LockedRed; col.a = ThrowFeel.RimPulse(time, reduced); lr.startColor = lr.endColor = col;
                    n++;
                }
            for (int i = n; i < Max; i++) if (lines[i] != null && lines[i].gameObject.activeSelf) lines[i].gameObject.SetActive(false);
            Shown = n;
        }

        LineRenderer Make(Transform parent)
        {
            if (mat == null) mat = new Material(HlShaderRefs.Find("Sprites/Default")) { name = "held rim" };
            var lr = new GameObject("held rim").AddComponent<LineRenderer>(); lr.transform.SetParent(parent, false);
            lr.sharedMaterial = mat; lr.useWorldSpace = true; lr.loop = true; lr.positionCount = Segments; lr.shadowCastingMode = ShadowCastingMode.Off;
            return lr;
        }

        public void Dispose() { if (mat != null) { if (Application.isPlaying) Object.Destroy(mat); else Object.DestroyImmediate(mat); } }
    }
}
