using UnityEngine;

namespace Hardlight.Runtime.Ui
{
    /// One moment of the drop splash: every layer's pose at time t, worked out from the scene's sequence.json (ASSET-055 r10, r12; the
    /// renderAt of their anim.html, which drew the animatics). Pure numbers, so the tests read beat order, the end state and reduced effects
    /// without a screen. Plate px, y down, as the sequence file.
    public struct SplashFrame
    {
        public float T, Q;                            // seconds since the splash opened, and since the impact (negative before it)
        public bool BreakerOn, Falling;               // the Breaker shows from fall.start; Falling until the impact
        public float BreakerAlpha, Dy, Sx, Sy;        // its pose about the foot point
        public float AfterAlpha;                      // the afterimages' strength (0 when landed or with reduced effects)
        public float ShadowRx, ShadowAlpha;
        public float DustAlpha, DustSx, DustSy;       // the painted dust, punched out from the feet
        public float RingQ;                           // the faint puff ring's progress 0..1, -1 when off
        public float ChipQ;                           // seconds into the chips and water streaks, -1 when off
        public float RestAlpha, CanonAlpha;           // r10's canon pixels between the limbs; r12's canon taking over
        public float FxAlpha;                         // the fall layers, hidden once the canon has taken over
        public float Dark, Flash, Lens, IdleGlow;     // the dark reveal, the white flash, the lens flash, the pink idle glow
        public float ShakeX, ShakeY, Zoom;            // the plate's shake (plate px) and its scale
        public UiPose[] Ui;                           // the UI layers, in SplashPlayer.Layers order
        public float Bar;                             // the skip bar under the drop button, 0..1
    }

    public struct UiPose { public float Opacity, X, Y, Scale, Rot; }

    public static class SplashPlayer
    {
        /// The UI layers the timeline animates, bottom to top (sequence.json zOrder).
        public static readonly string[] Layers = { "frame", "op", "name", "card1", "card2", "card3", "job", "drop" };
        /// The white flash at the impact (kr0's beats: "white flash ... darkness cuts away"): short and faint, so it covers the cut without
        /// washing the landed frame (the animatics show the frame at impact bright but not white).
        public const float FlashDur = 0.06f, FlashPeak = 0.25f;
        /// With reduced effects the darkness fades out over this long from fall.start instead of cutting at the impact.
        public const float ReducedFade = 0.25f;

        static float C01(float x) => x < 0f ? 0f : x > 1f ? 1f : x;
        static float OutCubic(float x) { x = C01(x); float u = 1f - x; return 1f - u * u * u; }

        public static SplashFrame At(SplashSequence s, float t, bool reduced)
        {
            var f = new SplashFrame { T = t, Q = t - s.Impact, Sx = 1f, Sy = 1f, DustSx = 1f, DustSy = 1f, RingQ = -1f, ChipQ = -1f, Zoom = s.PlateScale, FxAlpha = 1f };
            float q = f.Q, fs = (t - s.FallStart) / s.FallDur;
            f.BreakerOn = fs >= 0f;
            f.Falling = f.BreakerOn && q < 0f;
            if (reduced)
            {
                // layers just fade: the Breaker fades in where it lands, no stretch, squash, afterimages, shake or flash
                f.BreakerAlpha = C01(fs);
                f.ShadowRx = s.ShadowRx; f.ShadowAlpha = 0.42f * f.BreakerAlpha;
                if (q >= 0f) f.DustAlpha = C01(q / ReducedFade) * Settle(s, q);
                if (q >= 0f && s.Rest.W > 0f) f.RestAlpha = C01(q / ReducedFade);
                f.Dark = 1f - C01((t - s.FallStart) / (s.Impact - s.FallStart + ReducedFade));
            }
            else
            {
                if (f.Falling)
                {
                    float e = C01(fs);
                    f.BreakerAlpha = 1f; f.Dy = -(s.FootY + 60f) * (1f - e * e); f.Sx = s.StretchX; f.Sy = s.StretchY; f.AfterAlpha = 1f;
                    f.ShadowRx = s.ShadowRx * (0.5f + 0.5f * e); f.ShadowAlpha = 0.55f * e * e; f.IdleGlow = 0.1f;
                }
                else if (f.BreakerOn)
                {
                    f.BreakerAlpha = 1f; f.ShadowRx = s.ShadowRx; f.ShadowAlpha = 0.42f;
                    if (q < s.SquashDur) { float k = q / s.SquashDur; f.Sx = 1f + (s.SquashX - 1f) * k; f.Sy = 1f + (s.SquashY - 1f) * k; }
                    else { float k = q - s.SquashDur, w = Mathf.Exp(-k * 7f) * Mathf.Cos(k * 22f); f.Sx = 1f + 0.07f * w; f.Sy = 1f - 0.12f * w; }
                }
                if (q >= 0f)
                {
                    float k = OutCubic(q / s.PunchDur);
                    f.DustSx = s.PunchX0 + (1f - s.PunchX0) * k; f.DustSy = s.PunchY0 + (1f - s.PunchY0) * k;
                    f.DustAlpha = C01(q / s.PunchAlphaIn) * Settle(s, q);
                    if (s.Rest.W > 0f) f.RestAlpha = C01((q + 0.02f) / 0.08f);
                    if (q <= s.RingDur) f.RingQ = q / s.RingDur;
                    if (q < 0.8f) f.ChipQ = q;
                    f.Lens = Mathf.Pow(Mathf.Max(0f, 1f - q / s.LensDur), 1.5f);
                    f.Flash = q < FlashDur ? FlashPeak * (1f - q / FlashDur) : 0f;
                    if (q < s.ShakeDur)
                    {
                        float k2 = 1f - q / s.ShakeDur;
                        f.ShakeX = k2 * s.ShakeX * Mathf.Sin(90f * q); f.ShakeY = k2 * s.ShakeY * Mathf.Cos(77f * q + 1f);
                        if (s.Overscan) f.Zoom = s.PlateScale * (1f + 0.004f * k2);
                    }
                }
                f.Dark = q < 0f ? 1f : 0f;
            }
            if (s.Takeover) { f.CanonAlpha = C01((q - s.TakeoverAfter) / s.TakeoverDur); if (f.CanonAlpha >= 1f) f.FxAlpha = 0f; }
            f.Ui = new UiPose[Layers.Length];
            for (int i = 0; i < Layers.Length; i++) f.Ui[i] = Pose(s.LayerOf(Layers[i]), t, reduced);
            f.Bar = C01(t / s.Duration);
            return f;
        }

        /// r10's painted dust settles to 65% from 0.8 s to 2.2 s after the impact (r8b); r12's dust punch stays at full until the canon takes over.
        static float Settle(SplashSequence s, float q) => s.DustPunch ? 1f : 1f - 0.35f * C01((q - 0.8f) / 1.4f);

        /// A UI layer's opacity and transform at t (anim.html uiAt): hidden before its start, keyframed to its end, plus the name's kick.
        public static UiPose Pose(SplashSequence.Layer l, float t, bool reduced)
        {
            if (l == null) return new UiPose { Opacity = 1f, Scale = 1f };
            float k = (t - l.Start) / l.Dur;
            var p = new UiPose { Scale = 1f, Rot = l.RestRot };
            if (k <= 0f) return p;
            float kc = Mathf.Min(1f, k);
            p.Opacity = l.Opacity != null ? SplashSequence.Eval(l.Opacity, kc) : 1f;
            if (reduced) return p;
            if (l.X != null) p.X = SplashSequence.Eval(l.X, kc);
            if (l.Y != null) p.Y = SplashSequence.Eval(l.Y, kc);
            if (l.Scale != null) p.Scale = SplashSequence.Eval(l.Scale, kc);
            if (l.Rot != null) p.Rot += SplashSequence.Eval(l.Rot, kc);
            if (l.Kick)
            {
                float pk = t - l.Start - l.KickAfter;
                if (pk >= 0f && pk < l.KickDur) { float a = (1f - pk / l.KickDur) * l.KickAmp * Mathf.Sin(pk * l.KickFreq); p.X += a; p.Y += a * l.KickY; }
            }
            return p;
        }

        /// The anim.html hash noise (rnd): deterministic per index, so the puffs and chips land the same every time.
        public static float Rnd(int i) { float s = Mathf.Sin(i * 127.1f + 311.7f) * 43758.5453f; return s - Mathf.Floor(s); }
    }
}
