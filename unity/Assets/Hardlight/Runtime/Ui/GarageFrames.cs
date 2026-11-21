using System;
using System.Collections.Generic;
using Hardlight.Runtime.Feel;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Ui
{
    /// One frame on the garage's FRAME strip: its id, the name it prints, its art in Resources (the canon turnaround sheet), whether a pilot
    /// can pick it, and the crop of the sheet the card shows (the front pose, the sheet's first figure).
    public readonly struct FrameCard
    {
        public readonly string Id, Name, ArtPath; public readonly bool Available; public readonly Rect Uv;
        public FrameCard(string id, string name, string artPath, bool available, Rect uv) { Id = id; Name = name; ArtPath = artPath; Available = available; Uv = uv; }
    }

    // The garage's frame tease (BOARD.md "Garage finish: plan" (a); kr0 2026-11-20: "tease also the other frame choice. just label it as Not
    // yet available but show the frame art in the selector"). A FRAME column at the left edge of PARTS: the Breaker (YOUR FRAME, pink rim) and
    // the Longshot, its canon art greyed under a hatch with a NOT YET AVAILABLE stamp. Frames stay unbuilt (GDD Campaign, "Frames and a simple
    // kit", Planned): nothing here is a Selectable, so Tab and the arrows never reach it, and a click on the Longshot is a soft deny (the UI
    // click, quiet and low) that changes nothing. Views only: it never reads or writes the campaign.
    public sealed class GarageFrames : MonoBehaviour
    {
        public const string Folder = "Ui/Garage/Frames/", Breaker = "breaker", Longshot = "longshot";
        /// The strip's place at 1080p: a column at the left edge, clear of the mech, the status strip and the shelf.
        public const float X = -760f, Top = 425f, CardW = 145f, Gap = 10f, W = 2 * CardW + Gap, HeadH = 32f, CardH = 196f, Bottom = Top - HeadH - 6f - CardH, ArtH = 110f, ArtY = 26f;   // garage rework: two portraits side by side over the slot rail (A's hero select)
        // the front pose of each 2400 x 1018 turnaround sheet (u from the left, v from the bottom)
        static readonly FrameCard[] cards =
        {
            new FrameCard(Breaker, PlayerWords.BreakerCaps, Folder + Breaker, true, new Rect(0.005f, 0.04f, 0.25f, 0.92f)),
            new FrameCard(Longshot, PlayerWords.LongshotCaps, Folder + Longshot, false, new Rect(0.025f, 0.04f, 0.245f, 0.92f)),
        };

        /// The frames the strip shows, in order. Only the Breaker is available until frames are built.
        public static IReadOnlyList<FrameCard> Cards() => cards;
        public static bool Available(string id) { foreach (var c in cards) if (c.Id == id) return c.Available; return false; }

        static readonly Dictionary<string, Texture2D> art = new Dictionary<string, Texture2D>();
        /// The frame's sheet (cached; null when the file is missing: the card shows the hatch).
        public static Texture2D Art(FrameCard c)
        {
            if (art.TryGetValue(c.Id, out var t) && t != null) return t;
            t = Resources.Load<Texture2D>(c.ArtPath); art[c.Id] = t;
            return t;
        }

        static Sprite lines;
        /// Ink hatch lines on a clear ground (the greyed card's veil): drawn once in code.
        static Sprite Lines()
        {
            if (lines != null) return lines;
            const int n = 32; var px = new Color32[n * n];
            for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) px[j * n + i] = ((i + j) % 8) < 2 ? new Color32(36, 34, 58, 80) : new Color32(36, 34, 58, 0);
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "frame hatch", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            tex.SetPixels32(px); tex.Apply(false, false);
            return lines = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        public static readonly Color Greyed = new Color(0.82f, 0.81f, 0.86f, 0.9f), GreyCard = PInk.Hex("a7a3b2"), LockedRim = PInk.Hex("6e6a80"), StampFlash = PInk.Hex("ffd6e8"), StampPink = PInk.Hex("ffe3ef");

        public RectTransform Strip { get; private set; }
        readonly Dictionary<string, RectTransform> card = new Dictionary<string, RectTransform>();
        readonly Dictionary<string, RawImage> pic = new Dictionary<string, RawImage>();
        public RectTransform Card(string id) => card.TryGetValue(id, out var r) ? r : null;
        public RawImage Picture(string id) => pic.TryGetValue(id, out var r) ? r : null;
        /// Clicks refused on an unavailable frame (tests; the juicer may add a wiggle on OnDenied).
        public int Denies { get; private set; }
        public event Action<string> OnDenied;

        public static GarageFrames Build(Transform parent)
        {
            var go = new GameObject("FrameStrip", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var f = go.AddComponent<GarageFrames>(); f.Make();
            return f;
        }

        void Make()
        {
            Strip = (RectTransform)transform;
            var mid = new Vector2(0.5f, 0.5f);
            Strip.anchorMin = Strip.anchorMax = Strip.pivot = mid;
            float h = Top - Bottom; Strip.anchoredPosition = new Vector2(X, (Top + Bottom) / 2f); Strip.sizeDelta = new Vector2(W, h);
            var head = HlUi.Label(Strip, PlayerWords.FrameHead, 30, HlUi.Paper, new Vector2(0, h / 2 - HeadH / 2), new Vector2(W, HeadH), TextAnchor.MiddleLeft, true, 2f);
            head.name = "Head";
            float y = h / 2 - HeadH - 6f - CardH / 2, x = -(CardW + Gap) / 2f;
            foreach (var c in cards) { MakeCard(c, x, y); x += CardW + Gap; }
        }

        void MakeCard(FrameCard c, float x, float y)
        {
            var mid = new Vector2(0.5f, 0.5f);
            var bg = HlUi.Img(Strip, "Frame " + c.Id, HlUi.Panel, c.Available ? HlUi.Paper : GreyCard, new Vector2(x, y), new Vector2(CardW, CardH), mid);
            bg.raycastTarget = true;   // a click lands on the card, never on the bay behind it
            card[c.Id] = bg.rectTransform; baseX[c.Id] = x;   // QA 2026-11-20: the shake once set x to 0 and left the Longshot over the Breaker
            var rim = HlUi.Img(bg.rectTransform, "Rim", HlUi.Border, c.Available ? PInk.Pink : LockedRim, Vector2.zero, new Vector2(CardW, CardH), mid);   // round 4 GF-6: a muted grey frame on a locked card
            rim.name = "Rim";

            // the art: the sheet's front pose at its own aspect, or the hatch when the file is missing
            var tex = Art(c);
            float aspect = tex != null ? c.Uv.width * tex.width / Mathf.Max(1f, c.Uv.height * tex.height) : 0.64f;
            var size = new Vector2(Mathf.Min(CardW - 16f, ArtH * aspect), ArtH);
            var raw = new GameObject("Art", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            raw.transform.SetParent(bg.rectTransform, false);
            var rr = raw.rectTransform; rr.anchorMin = rr.anchorMax = rr.pivot = mid; rr.anchoredPosition = new Vector2(0, ArtY); rr.sizeDelta = size;
            raw.raycastTarget = false;
            if (tex != null) { raw.texture = tex; raw.uvRect = c.Uv; }
            else { raw.texture = HlUi.Hatch.texture; raw.uvRect = new Rect(0, 0, 1, 1); raw.name = "Hatch"; }
            raw.color = c.Available ? Color.white : Greyed;
            pic[c.Id] = raw;

            var nm = HlUi.Label(bg.rectTransform, c.Name, 28, c.Available ? HlUi.Ink0 : HlUi.Dark, new Vector2(0, -56), new Vector2(CardW - 16f, 32), TextAnchor.MiddleCenter, true);
            nm.name = "Name";
            if (c.Available)
            {
                var sub = HlUi.Label(bg.rectTransform, PlayerWords.YourFrame, 22, PInk.Pink, new Vector2(0, -80), new Vector2(CardW - 16f, 26), TextAnchor.MiddleCenter, true);
                sub.name = "Sub";
                return;
            }
            // not yet available: the art under ink hatch lines and a stamp across it; the click is a soft deny
            var veil = HlUi.Img(bg.rectTransform, "Veil", Lines(), Color.white, new Vector2(0, ArtY), new Vector2(CardW - 16f, ArtH), mid);
            veil.type = Image.Type.Tiled;
            // an ink stamp on a band at the art's foot, so the frame itself reads (review 2026-11-20 #6)
            var stamp = stampImg = HlUi.Img(bg.rectTransform, "Stamp", HlUi.Panel, StampPink, new Vector2(0, ArtY - 6f), new Vector2(CardW + 4f, 40), mid);   // P2: a pink COMING SOON stamp across the art
            stamp.rectTransform.localRotation = Quaternion.Euler(0, 0, -14f);
            HlUi.Img(stamp.rectTransform, "StampRim", HlUi.Border, PInk.Pink, Vector2.zero, new Vector2(CardW + 4f, 40), mid);
            var words = HlUi.Label(stamp.rectTransform, PlayerWords.NotYetAvailable, 24, PInk.Pink, Vector2.zero, new Vector2(CardW - 2f, 38), TextAnchor.MiddleCenter, true);
            words.name = "NotYet"; words.lineSpacing = 0.8f;   // two lines in the narrow portrait
            bg.gameObject.AddComponent<FrameDeny>().Init(this, c.Id);
        }

        // round 4 GF-6: the refused card shakes (DenyShake px, DenyTime s) and its stamp flashes pink; reduced effects: the flash only
        public const float DenyShake = 6f, DenyTime = 0.25f;
        Image stampImg; float denyT = -1f; string denyId; readonly Dictionary<string, float> baseX = new Dictionary<string, float>();   // each card's own x (the shake adds to it)
        /// The shake's x offset at t seconds into a deny (0 before and after, and with reduced effects).
        public static float ShakeAt(float t, bool reduced) => reduced || t < 0f || t >= DenyTime ? 0f : DenyShake * Mathf.Sin(t * 70f) * (1f - t / DenyTime);

        float BaseX(string id) => baseX.TryGetValue(id ?? "", out var x) ? x : 0f;

        void Update()
        {
            if (denyT < 0f) return;
            denyT += Time.unscaledDeltaTime;
            var cr = Card(denyId); bool reduced = FeelSettings.Reduced;
            if (cr != null) { var p = cr.anchoredPosition; p.x = BaseX(denyId) + ShakeAt(denyT, reduced); cr.anchoredPosition = p; }
            if (stampImg != null) stampImg.color = Color.Lerp(PInk.Pink, StampPink, Mathf.Clamp01(denyT / (DenyTime * 1.6f)));
            if (denyT >= DenyTime * 1.6f) { denyT = -1f; if (cr != null) { var p = cr.anchoredPosition; p.x = BaseX(denyId); cr.anchoredPosition = p; } if (stampImg != null) stampImg.color = StampPink; }
        }

        /// A click on a frame card: an unavailable frame plays the soft deny and changes nothing. True when it was refused.
        public bool Click(string id)
        {
            if (Available(id)) return false;
            Denies++;
            UiSfx.Play(Sfx.Denied, 0.35f, 0.75f);   // round 4 GF-6: a soft low deny tone, never the buy click
            denyT = 0f; denyId = id;
            OnDenied?.Invoke(id);
            return true;
        }
    }

    /// The Longshot card's click catcher: not a Selectable (keys never reach it, and it never lights up like a button).
    public sealed class FrameDeny : MonoBehaviour, IPointerClickHandler
    {
        GarageFrames owner; string id;
        public void Init(GarageFrames o, string frame) { owner = o; id = frame; }
        public void OnPointerClick(PointerEventData e) { if (owner != null) owner.Click(id); }
    }
}
