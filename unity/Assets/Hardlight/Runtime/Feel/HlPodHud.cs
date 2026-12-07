using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Feel
{
    // The drop-pod screen pieces, on a canvas above the HUD cards (order 11) so an arrow is never hidden by a card:
    //   status line (top right, under the combo): "PODS n - expire at wave clear (k enemies left)"; flashes with the warning
    //   lost line under it: "n pods lost" for a few seconds after the prompt despawns them
    //   edge arrows: one per off-screen pod, on the screen edge, pointing at it, with the distance in metres
    public sealed class HlPodHud : MonoBehaviour
    {
        const int MaxArrows = 8;
        // the pod chip, in 1080 p canvas units: 540 x 44 at the bottom centre (GDD-D253, kr0's sketch: tips and pods bottom centre; the radar took the
        // bottom-right corner), under the tip card's floor (HlHud.HudBottom: the card never goes below y 120) and clear below the cast strip's row
        public const float ChipW = 540f, ChipH = 44f, ChipBottom = 14f;
        /// The central view that must stay clear (a fraction of the screen, centred).
        public const float SafeW = 0.6f, SafeH = 0.6f;
        /// The chip's rectangle for a canvas of this pixel size (origin bottom left, y up).
        public static Rect ChipRect(float w, float h)
        {
            float k = h / 1080f;
            return new Rect(w * 0.5f - ChipW * 0.5f * k, ChipBottom * k, ChipW * k, ChipH * k);
        }
        public static Rect SafeRect(float w, float h) => new Rect(w * (1 - SafeW) * 0.5f, h * (1 - SafeH) * 0.5f, w * SafeW, h * SafeH);
        Text line, lost, lostShadow;
        Image lineBack;
        RectTransform root;
        float lostT;
        struct Arrow { public RectTransform Root, Rot; public Image Fill, Out; public Text Dist; }
        readonly List<Arrow> arrows = new List<Arrow>();
        Sprite tri;
        /// <summary>The "N PODS LOST" line's centre, px from the canvas top: under the combo column (its drain bar at -128 and STILL line at -162 from
        /// ComboY), not on it (QA 2026-11-30: it printed over COMBO X4).</summary>
        /// Review M5 (GDD-D272): it follows the live combo, which rides the OBJECTIVES box's foot, and never drops onto the Krew Ears radar
        /// (bottom right): its centre stays LostRadarGap + half its height above the radar's top. LostY: at the box's live foot (its top with no box).
        public const float LostDrop = 215f, LostHalf = 22f, LostRadarGap = 12f;
        public const float RadarTopFromTop = 1080f - Ui.MinimapRadar.Margin - Ui.MinimapRadar.Size;   // 749 at the 1080 reference (Expand keeps the canvas at least 1080 tall)
        public static float LostYFor(float boxBottom) => Mathf.Max(HlHud.ComboYFor(boxBottom) - LostDrop, -(RadarTopFromTop - LostRadarGap - LostHalf));
        public static float LostY => LostYFor(Ui.HudKeepOut.LiveBoxBottom > 0f ? Ui.HudKeepOut.LiveBoxBottom : Ui.ObjectivesBox.Top);
        public bool LostShown => lostT > 0;
        public string LineText => line != null ? line.text : "";

        public static HlPodHud Create(Transform parent)
        {
            var go = new GameObject("HlPodHud");
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 11;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
            var h = go.AddComponent<HlPodHud>();
            h.Build();
            return h;
        }

        void Build()
        {
            root = (RectTransform)transform;
            tri = Triangle();
            var back = new GameObject("LineBack", typeof(RectTransform), typeof(Image));
            back.transform.SetParent(transform, false);
            lineBack = back.GetComponent<Image>(); lineBack.raycastTarget = false; lineBack.color = new Color(0.10f, 0.09f, 0.16f, 0.62f);
            // a chip at the bottom centre, under the tip card's floor: never in the central view (GDD-D253 layout)
            var br = lineBack.rectTransform; br.anchorMin = br.anchorMax = br.pivot = new Vector2(0.5f, 0);
            br.anchoredPosition = new Vector2(0f, ChipBottom); br.sizeDelta = new Vector2(ChipW, ChipH);
            line = Label("PodLine", 28, new Vector2(0f, ChipBottom), TextAnchor.MiddleCenter);
            line.rectTransform.anchorMin = line.rectTransform.anchorMax = line.rectTransform.pivot = new Vector2(0.5f, 0);
            line.rectTransform.sizeDelta = new Vector2(ChipW - 28, ChipH);
            line.resizeTextForBestFit = true; line.resizeTextMinSize = 20; line.resizeTextMaxSize = 28; line.horizontalOverflow = HorizontalWrapMode.Wrap;  // 28 pt when it fits, shrinks for the long expiry line
            lostShadow = Label("PodLostShadow", 44, new Vector2(-42, LostY - 2f), TextAnchor.MiddleRight);
            lost = Label("PodLost", 44, new Vector2(-44, LostY), TextAnchor.MiddleRight);
            lostShadow.color = PInk.Ink0; lost.color = PInk.Pink;
            line.text = lost.text = lostShadow.text = "";
            lineBack.enabled = false;
        }

        Text Label(string name, int size, Vector2 pos, TextAnchor anchor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(transform, false);
            var t = go.GetComponent<Text>();
            t.font = Resources.Load<Font>(size >= 40 ? "Fonts/Bangers-Regular" : "Fonts/PatrickHandSC-Regular");
            t.fontSize = size; t.alignment = anchor; t.raycastTarget = false; t.color = new Color(0.98f, 0.96f, 0.92f);
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            var r = t.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(1, 1);
            r.anchoredPosition = pos; r.sizeDelta = new Vector2(800, 56);
            return t;
        }

        static Sprite Triangle()
        {
            const int N = 64;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float half = 26f * (60f - x) / 52f;
                    bool inside = x >= 6 && x <= 60 && Mathf.Abs(y - 32) <= half;
                    px[y * N + x] = inside ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
                }
            tex.SetPixels32(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
        }

        Arrow MakeArrow()
        {
            var a = new Arrow();
            var go = new GameObject("PodArrow", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            a.Root = (RectTransform)go.transform; a.Root.anchorMin = a.Root.anchorMax = Vector2.zero; a.Root.sizeDelta = Vector2.zero;
            var rot = new GameObject("Rot", typeof(RectTransform)); rot.transform.SetParent(go.transform, false);
            a.Rot = (RectTransform)rot.transform; a.Rot.sizeDelta = Vector2.zero;
            a.Out = Tri(a.Rot, "Out", 60, PInk.Ink0); a.Fill = Tri(a.Rot, "Fill", 42, Color.white);   // smaller (kr0 2026-11-23: 96 and 68 were noise)
            var t = new GameObject("Dist", typeof(RectTransform), typeof(Text), typeof(Outline));
            t.transform.SetParent(go.transform, false);
            a.Dist = t.GetComponent<Text>();
            a.Dist.font = Resources.Load<Font>("Fonts/Bangers-Regular"); a.Dist.fontSize = 26; a.Dist.alignment = TextAnchor.MiddleCenter;
            a.Dist.raycastTarget = false; a.Dist.rectTransform.sizeDelta = new Vector2(LabelW, 40);
            var ol = t.GetComponent<Outline>(); ol.effectColor = PInk.Ink0; ol.effectDistance = new Vector2(2.5f, -2.5f);
            return a;
        }

        Image Tri(Transform parent, string name, float size, Color c)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var i = go.GetComponent<Image>(); i.sprite = tri; i.color = c; i.raycastTarget = false;
            i.rectTransform.sizeDelta = new Vector2(size, size);
            return i;
        }

        public void ShowLost(string text) { lost.text = lostShadow.text = text; lostT = PodWatch.LostLineTime; lost.color = PInk.Pink; lostShadow.color = PInk.Ink0; }

        public void Clear() { lostT = 0; lost.text = lostShadow.text = ""; line.text = ""; lineBack.enabled = false; HideArrows(0); }

        // text: the status line ("" hides it); pulse 0..1 brightens it; danger tints it pink during the warning.
        public void SetLine(string text, float pulse, bool danger)
        {
            lineBack.enabled = line.enabled = text.Length > 0;
            line.text = text;
            line.color = Color.Lerp(new Color(0.98f, 0.96f, 0.92f), PInk.Pink, danger ? pulse : 0f);
            lineBack.color = new Color(0.10f, 0.09f, 0.16f, danger ? Mathf.Lerp(0.62f, 0.9f, pulse) : 0.62f);
        }

        public const float LabelW = 300f;   // the arrow's label box: REPAIR 70 M, 2 PODS · 70 M (quiet beacons, rec 2; it was 140 for the metres)
        public string ArrowLabel(int k) => k < arrows.Count && arrows[k].Root.gameObject.activeSelf ? arrows[k].Dist.text : null;

        // Arrow k at a screen position (pixels), pointing at angle degrees (0 = right), with the distance.
        public void SetArrow(int k, Vector2 screenPx, float angle, float metres, Color colour, float pulse) => SetArrow(k, screenPx, angle, DistText(metres), colour, pulse);

        // Arrow k with its words (PodWatch.ArrowText).
        public void SetArrow(int k, Vector2 screenPx, float angle, string text, Color colour, float pulse)
        {
            while (arrows.Count <= k && arrows.Count < MaxArrows) arrows.Add(MakeArrow());
            if (k >= arrows.Count) return;
            var a = arrows[k];
            a.Root.gameObject.SetActive(true);
            float s = root.rect.width / Mathf.Max(1, Screen.width);
            if (Dressing.LookProfile.HudKeep) screenPx = PodWatch.KeepOut(screenPx, Screen.width, Screen.height);   // P3 (DP-15): pod arrows out of every HUD panel
            a.Root.anchoredPosition = screenPx * s;
            a.Rot.localRotation = Quaternion.Euler(0, 0, angle);
            colour.a = Mathf.Lerp(0.55f, 1f, pulse);
            a.Fill.color = colour;
            a.Dist.color = colour;
            if (a.Dist.text != text) a.Dist.text = text;
            // the words sit on the centre side of the arrow so they never run off the edge: a side arrow pushes the wide box half its width in
            var inward = -new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            var off = new Vector2(inward.x * (36f + (LabelW * 0.5f - 4f) * Mathf.Abs(inward.x)), inward.y * 36f);
            // release pass (run 2, finding 9: REPAIR 87 M printed on OVERCLOCK 65 M): a label over an earlier arrow's label this frame steps down a row
            if (k == 0) placedLabels.Clear();
            float w = Mathf.Min(LabelW, a.Dist.preferredWidth + 8f);
            var at = a.Root.anchoredPosition + off;
            at = StackLabel(at, w, placedLabels);
            if (Dressing.LookProfile.HudKeep) at = KeepLabel(at, w, root.rect.size);   // P3 (DP-15): out of the HUD panels and off any other layer's label
            off = at - a.Root.anchoredPosition;
            placedLabels.Add(new Rect(at.x - w * 0.5f, at.y - LabelH * 0.5f, w, LabelH));
            if (Dressing.LookProfile.HudKeep) Ui.HudKeepOut.Claim(placedLabels[placedLabels.Count - 1]);
            a.Dist.rectTransform.anchoredPosition = off;
        }

        public const float LabelH = 34f;
        static readonly List<Rect> panels = new List<Rect>(4);
        /// A label centre (canvas units) whose LabelH box of width w is pushed out of the HUD panels, then spread off the labels other layers
        /// placed this frame (HudKeepOut.Claimed; this HUD's own are StackLabel's). Pure but for the frame's claims.
        public static Vector2 KeepLabel(Vector2 at, float w, Vector2 canvas)
        {
            if (canvas.x <= 0f || canvas.y <= 0f) return at;
            Ui.HudKeepOut.Rects(canvas, panels);
            var box = Ui.HudKeepOut.Push(new Rect(at.x - w * 0.5f, at.y - LabelH * 0.5f, w, LabelH), canvas, panels);
            box = Ui.HudKeepOut.Spread(box, Ui.HudKeepOut.Claimed);
            return box.center;
        }
        readonly List<Rect> placedLabels = new List<Rect>(MaxArrows);
        /// The label's centre moved down (then up, past the bottom) a row at a time until its box (width w, LabelH tall) clears every placed box.
        public static Vector2 StackLabel(Vector2 at, float w, IList<Rect> placed)
        {
            for (int pass = 0; pass < 6; pass++)
            {
                var box = new Rect(at.x - w * 0.5f, at.y - LabelH * 0.5f, w, LabelH); bool hit = false;
                for (int i = 0; i < placed.Count; i++) if (box.Overlaps(placed[i])) { at.y = placed[i].yMin - LabelH * 0.5f - 4f; hit = true; break; }
                if (!hit) break;
            }
            return at;
        }
        /// Arrow k's label centre in the HUD's canvas units (tests).
        public Vector2 LabelAt(int k) => arrows[k].Root.anchoredPosition + arrows[k].Dist.rectTransform.anchoredPosition;

        /// The arrow's distance words: whole metres, none past MaxMetres (a pod that far is off the map: verifier 2026-11-16 saw "12136 m").
        public const float MaxMetres = 999f;
        public static string DistText(float metres) => metres > MaxMetres || float.IsNaN(metres) ? "" : Mathf.RoundToInt(metres) + " m";

        public void HideArrows(int from)
        {
            for (int i = from; i < arrows.Count; i++) if (arrows[i].Root.gameObject.activeSelf) arrows[i].Root.gameObject.SetActive(false);
        }

        /// The "n pods lost" line is on screen now (N6: never behind the report or a menu).
        public bool LostVisible => lostT > 0 && lost.enabled && lost.text.Length > 0;

        /// shown: the street HUD is up (HlPodFx's own test: a raid on the street, not a menu, the report or the map). N6 (verifier pass 2: "n pods
        /// lost" stayed on screen behind the receipt): off the street the lost line hides; its timer keeps running.
        public void Tick(float dt, bool shown = true)
        {
            lost.enabled = lostShadow.enabled = shown;
            if (lostT <= 0) return;
            float y = LostY;   // review M5: the line follows the combo as the box grows or shrinks
            if (!Mathf.Approximately(lost.rectTransform.anchoredPosition.y, y)) { lost.rectTransform.anchoredPosition = new Vector2(-44f, y); lostShadow.rectTransform.anchoredPosition = new Vector2(-42f, y - 2f); }
            lostT -= dt;
            if (lostT <= 0) { lost.text = lostShadow.text = ""; return; }
            float a = Mathf.Clamp01(lostT / 1f);
            var c = PInk.Pink; c.a = a; lost.color = c;
            var s = PInk.Ink0; s.a = a; lostShadow.color = s;
        }
    }
}
