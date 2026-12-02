using System;
using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Intro
{
    public enum GlitchKind { In, Out, Burst }

    // The Metr0niks glitch (kr0 2026-12-02: "a glitch look like in the website. That is part of the brand"), ported from the landing site's
    // CSS (landing/src/music.js m0gin and m0tx, landing/src/site.css pgl and glitch): stepped keyframes (steps(1): each pose holds until the
    // next) that jitter the piece sideways, flicker its alpha, clip it to its top or bottom half (clip-path inset), flash it cyan or pink
    // (hue-rotate) and darken it (contrast), with two pink and cyan tear lines for the site's text-shadow split. In glitches a piece on,
    // Out glitches it off, Burst is the short shudder between two states. One component on the piece; any UI RectTransform can carry it.
    // Reduced effects: In and Out are a short fade, Burst does nothing (the site's prefers-reduced-motion). View only.
    public sealed class GlitchFx : MonoBehaviour
    {
        public struct Frame { public int Step; public float Dx, Dy, Alpha, ClipTop, ClipBottom, Hue, Contrast; }

        /// The site's durations: m0gin 0.9 s, the m0tx tail about 0.9 s, pgl 0.28 s.
        public static float Length(GlitchKind k) => k == GlitchKind.Burst ? 0.28f : 0.9f;
        /// CSS px to canvas px (the site's 1x px at a 1080 canvas read too timid on a TV).
        public const float Px = 2f;
        public const float ReducedFade = 0.18f;

        // (u, dx, dy, alpha, clipTop, clipBottom, hue, contrast): hue > 0 flashes cyan (hue-rotate +), < 0 pink; contrast darkens.
        static readonly float[,] InKeys =
        {
            { 0.00f, -10, 0, 0.0f, 0, 0, 0, 0 },
            { 0.12f, 8, 0, 1.0f, 0, 0, 1, 0 },
            { 0.24f, -5, 0, 0.2f, 0, 0, 0, 0 },
            { 0.38f, 4, 0, 1.0f, 0, 0.5f, 0, 0 },
            { 0.52f, 0, 0, 0.4f, 0, 0, 0, 0 },
            { 0.66f, -2, 0, 1.0f, 0, 0, 0, 1 },
            { 1.00f, 0, 0, 1.0f, 0, 0, 0, 0 },
        };
        static readonly float[,] OutKeys =
        {
            { 0.00f, 0, 0, 1.0f, 0, 0, 0, 0 },
            { 0.20f, 6, 0, 0.35f, 0, 0, -1, 0 },
            { 0.40f, -5, 0, 1.0f, 0, 0.5f, 0, 0 },
            { 0.60f, -10, 0, 0.3f, 0, 0, 0, 0 },
            { 0.80f, -14, 0, 0.8f, 0, 0, 0, 1 },
            { 1.00f, -18, 0, 0.0f, 0, 0, 0, 0 },
        };
        static readonly float[,] BurstKeys =
        {
            { 0.00f, -4, 1, 1, 0, 0, 0.5f, 0 },
            { 0.20f, 5, -2, 1, 0, 0, -0.5f, 0 },
            { 0.40f, -2, 0, 1, 0, 0.55f, 0, 0 },
            { 0.55f, 6, 1, 1, 0.4f, 0, 0, 1 },
            { 0.75f, -3, -1, 1, 0, 0, 1, 0 },
            { 1.00f, 0, 0, 1, 0, 0, 0, 0 },
        };
        static float[,] Keys(GlitchKind k) => k == GlitchKind.In ? InKeys : k == GlitchKind.Out ? OutKeys : BurstKeys;

        /// Pure: the pose `u` (0..1) through a glitch. Stepped like the site's steps(1): a key holds until the next one; u >= 1 is the last key.
        public static Frame Sample(GlitchKind k, float u)
        {
            var t = Keys(k); int n = t.GetLength(0), i = 0;
            for (int j = 0; j < n; j++) if (u >= t[j, 0]) i = j;
            return new Frame { Step = i, Dx = t[i, 1] * Px, Dy = t[i, 2] * Px, Alpha = t[i, 3], ClipTop = t[i, 4], ClipBottom = t[i, 5], Hue = t[i, 6], Contrast = t[i, 7] };
        }

        /// Pure: the reduced-effects alpha `s` seconds into a glitch (a short fade; Burst holds at 1).
        public static float ReducedAlpha(GlitchKind k, float s) => k == GlitchKind.Burst ? 1f : k == GlitchKind.In ? Mathf.Clamp01(s / ReducedFade) : 1f - Mathf.Clamp01(s / ReducedFade);

        RectTransform rt; CanvasGroup cg; RectMask2D mask; Image tint; readonly Image[] tears = new Image[2];
        static int seeds; readonly int seed = ++seeds * 31337;
        Vector2 basePos; GlitchKind kind; float t, len; bool playing; Action done; int shownStep = -1;
        public bool Playing => playing;
        public GlitchKind Kind => kind;
        public float Alpha => cg != null ? cg.alpha : 1f;
        public CanvasGroup Group => cg;

        /// The piece's glitch component (added on first use).
        public static GlitchFx On(RectTransform target)
        {
            var fx = target.GetComponent<GlitchFx>();
            if (fx == null) { fx = target.gameObject.AddComponent<GlitchFx>(); fx.Make(target); }
            return fx;
        }

        void Make(RectTransform target)
        {
            rt = target; basePos = rt.anchoredPosition;
            cg = rt.GetComponent<CanvasGroup>(); if (cg == null) cg = rt.gameObject.AddComponent<CanvasGroup>();
            tint = Overlay("GlitchTint");
            for (int i = 0; i < tears.Length; i++) { tears[i] = Overlay("GlitchTear"); var r = tears[i].rectTransform; r.anchorMin = new Vector2(0, 0.5f); r.anchorMax = new Vector2(1, 0.5f); r.sizeDelta = new Vector2(0, 8); }
        }

        Image Overlay(string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image)); go.transform.SetParent(rt, false);
            var r = (RectTransform)go.transform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>(); img.raycastTarget = false; img.enabled = false;
            return img;
        }

        /// Hidden and unclickable until the next Play (the garage's UI before Spooky's line closes).
        public void Hide()
        {
            Stop(false);
            cg.alpha = 0f; cg.blocksRaycasts = false; cg.interactable = false;
        }

        /// Plays a glitch from its start; done runs once at its end (or when another Play or Stop cuts it). The piece takes clicks at once
        /// on In (only its look is still glitching), and stops taking them at the start of Out.
        public void Play(GlitchKind k, Action onDone = null)
        {
            Stop(true);
            kind = k; t = 0f; len = Length(k); playing = true; done = onDone; shownStep = -1;
            basePos = rt.anchoredPosition;
            bool on = k != GlitchKind.Out; cg.blocksRaycasts = on; cg.interactable = on;
            tint.transform.SetAsLastSibling(); foreach (var x in tears) x.transform.SetAsLastSibling();
            Apply(0f);
        }

        /// Ends a glitch now at its last pose (In: shown, Out: hidden); `invoke` runs its done.
        public void Stop(bool invoke)
        {
            if (!playing) return;
            playing = false;
            Apply(len);
            rt.anchoredPosition = basePos; SetClip(0f, 0f); tint.enabled = false; foreach (var x in tears) x.enabled = false;
            var d = done; done = null;
            if (invoke) d?.Invoke();
        }

        void Update() { if (playing) Tick(Mathf.Min(Time.unscaledDeltaTime, 0.1f)); }

        /// Advances the glitch by dt seconds (Update does it; tests step it by hand).
        public void Tick(float dt)
        {
            if (!playing) return;
            t += dt; Apply(t);
            if (t >= len) Stop(true);
        }

        void Apply(float s)
        {
            if (Feel.FeelSettings.Reduced)
            {
                cg.alpha = ReducedAlpha(kind, s); rt.anchoredPosition = basePos; SetClip(0f, 0f); tint.enabled = false; foreach (var x in tears) x.enabled = false;
                return;
            }
            var f = Sample(kind, len > 0f ? s / len : 1f);
            cg.alpha = f.Alpha;
            rt.anchoredPosition = basePos + new Vector2(f.Dx, f.Dy);
            SetClip(f.ClipTop, f.ClipBottom);
            float flash = Mathf.Abs(f.Hue) * 0.28f + f.Contrast * 0.22f;
            tint.enabled = flash > 0f;
            if (tint.enabled) { var c = f.Contrast > 0f ? new Color(0.02f, 0.02f, 0.05f) : f.Hue > 0f ? PInk.Cyan : PInk.Pink; c.a = flash; tint.color = c; }
            // the site's pink and cyan text-shadow split: two tear lines on a pose that jumps; their rows change with the pose, never per frame
            bool tear = f.Step != 0 && (f.Hue != 0f || f.ClipTop > 0f || f.ClipBottom > 0f || Mathf.Abs(f.Dx) >= 8f) && s < len;
            if (f.Step != shownStep)
            {
                shownStep = f.Step;
                var rnd = new System.Random(f.Step * 7919 + (int)kind * 104729 + seed);
                for (int i = 0; i < tears.Length; i++)
                {
                    var r = tears[i].rectTransform; float y = (float)rnd.NextDouble() - 0.5f;
                    r.anchorMin = new Vector2(0f, 0.5f + y * 0.9f); r.anchorMax = new Vector2(1f, 0.5f + y * 0.9f);
                    r.sizeDelta = new Vector2(0f, 4f + (float)rnd.NextDouble() * 14f); r.anchoredPosition = new Vector2((i == 0 ? 1 : -1) * 3f * Px, 0f);
                    var c = i == 0 ? PInk.Pink : PInk.Cyan; c.a = 0.6f; tears[i].color = c;
                }
            }
            foreach (var x in tears) x.enabled = tear;
        }

        // clip-path: inset(top 0 bottom 0) as a RectMask2D's padding, on only while a pose clips (a mask costs a rebatch)
        void SetClip(float top, float bottom)
        {
            bool on = top > 0f || bottom > 0f;
            if (on && mask == null) { if (rt.GetComponent<RectMask2D>() != null) return; mask = rt.gameObject.AddComponent<RectMask2D>(); }   // a piece with its own mask keeps it: no clip
            if (mask == null) return;
            float h = rt.rect.height;
            mask.padding = new Vector4(0f, bottom * h, 0f, top * h);
            mask.enabled = on;
        }
    }
}
