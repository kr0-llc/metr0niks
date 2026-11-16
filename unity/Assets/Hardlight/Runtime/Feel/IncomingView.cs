using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Feel
{
    // The Juggernaut's arrival, view side (GDD-D116, kr0 2026-11-16: "like risk of rain 2"). Views only: everything here reads Raid.BossIncomingT, BossLandX/Y/Z and
    // the BossIncoming and ChargeStart events and writes nothing back. Government red, never crew pink (art/style/hardlight-ink.md).
    //   HUD strip   : "INCOMING" and the whole seconds left (HlHud, the extraction strip's slot; the label is one constant, wording not cleared by narrative-consistency).
    //   World       : a red streak falling out of the sky onto a ground ring at the fixed spot. The outer ring is the stomp's reach (HlRoster.BossStompR); an inner
    //                 ring grows to meet it and pulses in the last 2 s; dust lifts off the spot, quicker as the landing nears.
    //   Rumble      : IncomingDrone, an 8 s synthesised drone that swells with the countdown (its length is HlTune.BossLandDelay).
    //   Landing     : the ChargeStart (B 1) cue (the stomp), a camera nudge, the sting 0.35 s later (ThrowFx's StingClock, keyed on the landing).

    /// Pure numbers behind the arrival's look; the EditMode tests read them.
    public static class IncomingFeel
    {
        public const string Label = "INCOMING";                      // placeholder wording (one constant): narrative-consistency has not cleared it
        public const float Total = HlTune.BossLandDelay;              // seconds from the activation to the landing: the rumble's length too
        public const float PulseFrom = 2f;                            // the ring pulses in the last 2 s
        public const float SkyHeight = 150f;                          // where the streak starts, metres above the spot
        public const float OuterRadius = HlRoster.BossStompR;         // the stomp's reach: the ring says what the landing hits
        public const float NudgeMetres = 0.6f;                        // the landing's camera nudge (PushToward caps at 2 m)
        public const float LandTrauma = 0.45f, LandPunch = -4f;       // the landing cue (same as the activation thud, under the 0.5 cap)

        /// Seconds to the landing as the sim counts them (0 when it is not staged or has landed).
        public static float Left(Raid r) => r == null ? 0f : r.BossIncomingT;

        /// Seconds left from the event's own payload: B is the landing tick.
        public static float LeftAt(int landingTick, int tick) => Mathf.Max(0, landingTick - tick) * FixedClock.Dt;

        /// The whole seconds the strip writes: 8 at the activation down to 1 in the last second (the sim's tick count, rounded up).
        public static int Whole(float seconds) => seconds <= 0f ? 0 : Mathf.CeilToInt(seconds - 1e-4f);

        /// The strip's text for a countdown (the HUD builds it once a second, never per frame).
        public static string Strip(float seconds) => Label + " · " + Whole(seconds);

        /// True while the marker is up: the activation has fixed a spot and the landing tick has not come.
        public static bool Staged(Raid r) => r != null && r.State == RaidState.Playing && r.BossIncomingT > 0f;

        /// Height of the streak's head above the spot: 150 m at the activation, falling faster as it nears (a body in free fall), 0 at the landing.
        public static float Head(float left) { float u = Mathf.Clamp01(left / Total); return SkyHeight * u * u; }

        /// The inner ring's radius: nothing at the activation, the full stomp reach at the landing, smoothly.
        public static float InnerRadius(float left) { float u = 1f - Mathf.Clamp01(left / Total); return OuterRadius * u * u * (3f - 2f * u); }

        /// The streak head's width: wide up high (it must read at 100 m), thinner and sharper as it lands.
        public static float HeadWidth(float left) => Mathf.Lerp(0.7f, 3.2f, Mathf.Clamp01(left / Total));

        /// Ring alpha: steady, then a pulse in the last 2 s that quickens (2.5 Hz to 4.5 Hz, never near the 8 Hz strobe line). Steady in reduced effects.
        public static float Pulse(float left, float time, bool reduced)
        {
            if (reduced || left > PulseFrom) return 0.8f;
            float rate = Mathf.Lerp(2.5f, 4.5f, 1f - left / PulseFrom);
            return 0.65f + 0.35f * Mathf.Sin(time * rate * Mathf.PI * 2f);
        }

        /// Seconds between dust puffs lifting off the spot: slow, then quick in the last 2 s.
        public static float DustEvery(float left) => left > PulseFrom ? 0.7f : 0.25f;

        public static int DustCount(float left, bool reduced) => ThrowFeel.Count(left > PulseFrom ? 4 : 6, reduced);

        /// The landing nudge: small and fading with distance; none far away; half in reduced effects.
        public static float Nudge(float metres, bool reduced) => NudgeMetres * FeelCues.Falloff(metres) * (reduced ? 0.5f : 1f) * (metres > 90f ? 0f : 1f);
    }

    /// The marker at the landing spot: a streak out of the sky, a ground ring with a growing inner ring. Reads the raid each frame; no allocation.
    public sealed class IncomingView : MonoBehaviour
    {
        const int Seg = 48;
        static readonly Color Red = ThrowFeel.LockedRed, Pale = ThrowFeel.UnlockedRed;
        static Vector3[] unit;
        LineRenderer column, head, outer, inner; Material lineMat, headMat;
        readonly float[] delta = new float[ThrowFeel.HeightSamples]; Vector2 sampledAt = new Vector2(float.NaN, 0f);
        readonly Vector3[] buf = new Vector3[Seg];
        float dustT; HlFeel feel;
        public bool Active { get; private set; }
        public float Left { get; private set; }
        public float HeadHeight { get; private set; }
        public float InnerR { get; private set; }
        public float Alpha { get; private set; }
        public Vector3 Spot { get; private set; }
        public int DustPuffs { get; private set; }
        public bool ShowingAnything => column != null && column.gameObject.activeSelf;

        public void Init(HlFeel f) { feel = f; }

        void Update() { var r = HlRunner.Instance; Tick(Time.deltaTime, r != null ? r.Raid : null, r != null ? r.Cam : null, Time.unscaledTime); }

        /// One frame. Draws the marker while the sim counts down to the landing; hides it the tick the landing comes (or when the raid goes).
        public void Tick(float dt, Raid raid, Camera cam, float time)
        {
            if (!IncomingFeel.Staged(raid)) { if (Active) End(); return; }
            EnsureBuilt();
            if (!Active) { Active = true; dustT = 0f; Show(true); sampledAt = new Vector2(float.NaN, 0f); }
            bool reduced = FeelSettings.Reduced;
            float left = IncomingFeel.Left(raid); Left = left;
            var c = new Vector3(raid.BossLandX, raid.BossLandY + 0.2f, raid.BossLandZ); Spot = c;
            if (float.IsNaN(sampledAt.x) || Mathf.Abs(sampledAt.x - c.x) + Mathf.Abs(sampledAt.y - c.z) > 0.5f)
            { ThrowFeel.SampleGround(raid, c.x, c.z, c.y, IncomingFeel.OuterRadius, delta); sampledAt = new Vector2(c.x, c.z); }
            float alpha = IncomingFeel.Pulse(left, time, reduced); Alpha = alpha;
            float h = IncomingFeel.Head(left); HeadHeight = h;
            float inR = IncomingFeel.InnerRadius(left); InnerR = inR;
            float k = cam != null ? ThrowFeel.DistanceScale(Vector3.Distance(cam.transform.position, c)) : 1f;
            // the streak: a faint column the whole way up (the beacon), a hot head falling down it
            column.SetPosition(0, c); column.SetPosition(1, c + Vector3.up * IncomingFeel.SkyHeight);
            column.widthMultiplier = 0.5f * k;
            var cc = Pale; cc.a = Mathf.Lerp(0.2f, 0.55f, 1f - left / IncomingFeel.Total); column.startColor = cc; cc.a = 0f; column.endColor = cc;
            float trail = 8f + 22f * (h / IncomingFeel.SkyHeight);
            head.SetPosition(0, c + Vector3.up * h); head.SetPosition(1, c + Vector3.up * (h + trail));
            head.widthMultiplier = IncomingFeel.HeadWidth(left) * k;
            var hc = Red; hc.a = 1f; head.startColor = hc; hc.a = 0.1f; head.endColor = hc;
            // the rings, flat on the ground and following slopes
            Place(outer, c, IncomingFeel.OuterRadius); Place(inner, c, Mathf.Max(0.3f, inR));
            outer.widthMultiplier = 0.35f * k; inner.widthMultiplier = (0.5f + 0.5f * (1f - left / IncomingFeel.Total)) * k;
            var oc = Red; oc.a = Mathf.Lerp(0.55f, 1f, alpha); outer.startColor = outer.endColor = oc;
            var ic = left > IncomingFeel.PulseFrom ? Pale : Red; ic.a = alpha; inner.startColor = inner.endColor = ic;
            // dust lifts off the spot, quicker as it nears
            dustT -= dt;
            if (dustT <= 0f && feel != null && feel.Bursts != null && !LookGate.LowQuality)
            {
                dustT = IncomingFeel.DustEvery(left); DustPuffs++;
                feel.Bursts.Floor(c.y - 0.5f);
                feel.Bursts.Emit(Burst.Dust, c, IncomingFeel.DustCount(left, reduced), Vector3.zero, IncomingFeel.OuterRadius * 0.5f);
            }
        }

        void Place(LineRenderer lr, Vector3 c, float radius)
        {
            for (int i = 0; i < Seg; i++) { buf[i] = c + unit[i] * radius; buf[i].y += ThrowFeel.RingDelta(delta, i, Seg, radius, IncomingFeel.OuterRadius); }
            lr.SetPositions(buf);
        }

        public void End() { Active = false; Left = 0f; if (column != null) Show(false); }

        void Show(bool on) { if (column == null) return; column.gameObject.SetActive(on); head.gameObject.SetActive(on); outer.gameObject.SetActive(on); inner.gameObject.SetActive(on); }

        void EnsureBuilt()
        {
            if (column != null) return;
            if (unit == null) { unit = new Vector3[Seg]; for (int i = 0; i < Seg; i++) { float a = i * Mathf.PI * 2f / Seg; unit[i] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); } }
            lineMat = new Material(HlShaderRefs.Find("Sprites/Default")) { name = "incoming line" };
            headMat = new Material(HlShaderRefs.Find("Sprites/Default")) { name = "incoming head" };
            column = Line("column", 2, false, headMat, LineAlignment.View); head = Line("head", 2, false, headMat, LineAlignment.View);
            outer = Line("outer ring", Seg, true, lineMat, LineAlignment.TransformZ); inner = Line("inner ring", Seg, true, lineMat, LineAlignment.TransformZ);
            outer.transform.rotation = inner.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);       // the ribbons lie flat on the ground, a ground read from every side
            head.numCapVertices = 4;
            Show(false);
        }

        LineRenderer Line(string name, int points, bool loop, Material m, LineAlignment align)
        {
            var lr = new GameObject(name).AddComponent<LineRenderer>(); lr.transform.SetParent(transform, false);
            lr.sharedMaterial = m; lr.useWorldSpace = true; lr.loop = loop; lr.positionCount = points; lr.shadowCastingMode = ShadowCastingMode.Off; lr.alignment = align;
            return lr;
        }

        void OnDestroy() { Kill(lineMat); Kill(headMat); }
        static void Kill(Object o) { if (o == null) return; if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }
    }

    /// The look switches the round 2 effects honour: `look quality low` drops the ambient puffs (a look value, like the spill lights); `look decals off` drops the crack decal.
    public static class LookGate
    {
        public static bool LowQuality => Hardlight.Runtime.Dressing.LookProfile.LowQuality;
        public static bool Decals => Hardlight.Runtime.Dressing.LookProfile.Decals;
    }
}
