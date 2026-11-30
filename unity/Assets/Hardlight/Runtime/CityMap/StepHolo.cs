using System.Collections.Generic;
using Metr0niks.Core;
using UnityEngine;
using UnityEngine.UI;
using Hardlight.Runtime.Ui;

namespace Hardlight.Runtime.CityMap
{
    // The step card's hologram (GDD-D230 (4)). Juicer-owned file: the implementer's slice-A version is the minimal working one, a generic
    // loop for every mission type (the Netsight grid, the kind's caption, a scan bar crossing the rect) and a ? card that turns for an
    // Unknown stop. The juicer ports the lab's Convoy and ? loops and adds the rest (plan slices A and C: Uplink with no waves, Liberation,
    // Sabotage). View only; every part stays inside the holo rect.
    public sealed class StepHolo : MonoBehaviour
    {
        public static readonly Vector2 Size = new Vector2(410, 240);
        RectTransform rt; Text caption; Image scan, qCard, wipe; Text qMark; CanvasGroup group;
        readonly List<Image> grid = new List<Image>();
        readonly Image[] trail = new Image[2], blips = new Image[4];
        static readonly Vector2[] BlipAt = { new Vector2(-140, 30), new Vector2(-40, -60), new Vector2(60, 40), new Vector2(150, -30) };
        float shownAt = -99f, clock;
        public StepKind Kind { get; private set; } = (StepKind)255;
        public string Caption => caption.text;
        public RectTransform Rect => rt;

        public static StepHolo Build(Transform parent, Vector2 pos)
        {
            var back = HlUi.Img(parent, "Holo", HlUi.Panel, NetsightMesh.HoloBack, pos, Size, new Vector2(0.5f, 0.5f));
            back.gameObject.AddComponent<RectMask2D>();
            var h = back.gameObject.AddComponent<StepHolo>(); h.rt = back.rectTransform; h.Make();
            return h;
        }

        void Make()
        {
            var line = new Color(NetsightMesh.Cyan.r, NetsightMesh.Cyan.g, NetsightMesh.Cyan.b, 0.18f);
            for (int x = -4; x <= 4; x++) grid.Add(HlUi.Img(rt, "Grid", null, line, new Vector2(x * 46, 0), new Vector2(2, Size.y), new Vector2(0.5f, 0.5f)));
            for (int y = -2; y <= 2; y++) grid.Add(HlUi.Img(rt, "Grid", null, line, new Vector2(0, y * 46), new Vector2(Size.x, 2), new Vector2(0.5f, 0.5f)));
            for (int i = 0; i < blips.Length; i++) blips[i] = HlUi.Img(rt, "Blip", HlUi.Fill, NetsightMesh.Cyan, BlipAt[i], new Vector2(10, 10), new Vector2(0.5f, 0.5f));
            for (int i = 0; i < trail.Length; i++) trail[i] = HlUi.Img(rt, "Trail", null, new Color(NetsightMesh.Cyan.r, NetsightMesh.Cyan.g, NetsightMesh.Cyan.b, 0.22f - 0.1f * i), Vector2.zero, new Vector2(10 + 10 * i, Size.y - 20), new Vector2(0.5f, 0.5f));
            scan = HlUi.Img(rt, "Scan", null, new Color(NetsightMesh.Cyan.r, NetsightMesh.Cyan.g, NetsightMesh.Cyan.b, 0.55f), Vector2.zero, new Vector2(4, Size.y - 20), new Vector2(0.5f, 0.5f));
            qCard = HlUi.Img(rt, "Stop", null, NetsightMesh.Amber, new Vector2(0, -6), new Vector2(110, 140), new Vector2(0.5f, 0.5f));
            qMark = HlUi.Label(qCard.rectTransform, "?", 90, NetsightMesh.Ink, Vector2.zero, new Vector2(110, 140), TextAnchor.MiddleCenter, true);
            caption = HlUi.Label(rt, "", 17, NetsightMesh.Cream, new Vector2(0, 100), new Vector2(390, 30), TextAnchor.MiddleLeft, true, 1.5f);
            wipe = HlUi.Img(rt, "Wipe", null, NetsightMesh.HoloBack, new Vector2(195, 100), new Vector2(390, 30), new Vector2(0.5f, 0.5f));
            wipe.rectTransform.pivot = new Vector2(1f, 0.5f);   // shrinks to the right: the caption types on left to right
            group = gameObject.AddComponent<CanvasGroup>(); group.blocksRaycasts = false;
            foreach (var g in rt.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
        }

        /// The caption over a kind's loop. The Uplink line never says "wave" (GDD-D228: the Uplink has a steady stream, not waves).
        public static string CaptionFor(StepKind k) =>
            k == StepKind.Convoy ? "ESCORT THE TRUCK · BEAT THE IMPOUND CLOCK" : k == StepKind.Strike ? "PLANT A CHARGE AT EVERY GUARDED SITE"
            : k == StepKind.Uplink ? "SPLICE THE RELAYS · HACK IT · BEAT WHAT COMES" : k == StepKind.Liberation ? "HOLD THE ZONE · FILL THE RING"
            : k == StepKind.Unknown ? "A STOP YOU ONLY SEE ON ARRIVAL" : "HOLD THE GROUND";

        public void Show(StepKind k)
        {
            if (k == Kind) return;
            Kind = k;
            caption.text = CaptionFor(k);
            bool stop = Ops.IsRestStop(k);
            qCard.gameObject.SetActive(stop); scan.gameObject.SetActive(!stop);
            foreach (var t in trail) t.gameObject.SetActive(!stop);
            foreach (var b in blips) b.gameObject.SetActive(!stop);
            shownAt = clock;   // a new kind: the feed tunes in (one dip, the caption types on)
        }

        void Update() { clock += Mathf.Min(Time.unscaledDeltaTime, 0.1f); Animate(clock); }

        // ---- the feel of a new feed (juicer 2026-11-30): it tunes in with one brightness dip, never a flicker, and the caption types on
        public const float TuneTime = 0.22f, TuneDip = 0.45f, TypeTime = 0.3f, BlipGlow = 0.35f;
        /// The holo's alpha `since` s after a new kind shows: a single dip to TuneDip, back to 1 by TuneTime. Reduced: 1.
        public static float TuneAlpha(float since, bool reduced)
        {
            if (reduced || since < 0f || since >= TuneTime) return 1f;
            float k = since / TuneTime;
            return Mathf.Lerp(TuneDip, 1f, k * k);
        }
        /// The share of the caption still hidden `since` s after a new kind shows (1 to 0 over TypeTime). Reduced: 0.
        public static float CaptionHidden(float since, bool reduced) => reduced || since < 0f ? 0f : 1f - Mathf.Clamp01(since / TypeTime);
        /// A blip's brightness as the scan bar at x passes its x: full on the bar, fading over BlipGlow of the loop behind it, dim ahead.
        public static float BlipLight(float blipX, float scanX)
        {
            float behind = (scanX - blipX) / Size.x;
            if (behind < 0f) behind += 1f;   // the bar wrapped: the blip was lit on the last pass
            return Mathf.Lerp(1f, 0.15f, Mathf.Clamp01(behind / BlipGlow));
        }

        /// One frame of the loop at time t (3 s a loop).
        public void Animate(float t)
        {
            float u = (t % 3f) / 3f; bool reduced = Feel.FeelSettings.Reduced;
            float since = t - shownAt;
            if (group != null) group.alpha = TuneAlpha(since, reduced);
            if (wipe != null) { float h = CaptionHidden(since, reduced); wipe.enabled = h > 0f; wipe.rectTransform.sizeDelta = new Vector2(390f * h, 30f); }
            if (scan.gameObject.activeSelf)
            {
                float x = Mathf.Lerp(-Size.x * 0.5f + 10f, Size.x * 0.5f - 10f, u);
                scan.rectTransform.anchoredPosition = new Vector2(x, -6f);
                for (int i = 0; i < trail.Length; i++) trail[i].rectTransform.anchoredPosition = new Vector2(Mathf.Max(-Size.x * 0.5f + 10f, x - 8f - 12f * i), -6f);
                for (int i = 0; i < blips.Length; i++)
                {
                    float l = BlipLight(BlipAt[i].x, x); var c = NetsightMesh.Cyan; c.a = l; blips[i].color = c;
                    blips[i].rectTransform.localScale = Vector3.one * (reduced ? 1f : 0.8f + 0.6f * l);
                }
            }
            if (qCard.gameObject.activeSelf)
            {
                float flip = Mathf.Abs(Mathf.Cos(Mathf.Clamp01((u - 0.3f) / 0.4f) * Mathf.PI));
                qCard.rectTransform.localScale = new Vector3(flip, 1f, 1f);
            }
        }
    }
}
