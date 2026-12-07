using System;
using System.Collections.Generic;
using Hardlight.Runtime.Feel;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Ui
{
    /// One frame in the garage's frame list: its id, the name it prints, its art in Resources (the canon turnaround sheet), whether a pilot
    /// can pick it, and the crop of the sheet the card shows (the front pose, the sheet's first figure). A Model card's frame can be shown in
    /// the bay as a 3D model, turned by dragging, though it cannot be equipped (GarageFramePreview; Bell-E, kr0 2026-12-07).
    public readonly struct FrameCard
    {
        public readonly string Id, Name, ArtPath; public readonly bool Available, Model; public readonly Rect Uv;
        public FrameCard(string id, string name, string artPath, bool available, Rect uv, bool model = false) { Id = id; Name = name; ArtPath = artPath; Available = available; Uv = uv; Model = model; }
    }

    // The garage's frame choice (BOARD.md "Garage finish: plan" (a); kr0 2026-11-20: "tease also the other frame choice"; kr0 2026-11-23,
    // 3979c72b: "frame choices ... work like the other slots: selecting the frame slot change the right panel. you can scroll through and
    // see the different frames"). A FRAME tile tops the slot rail (a slot tile like the six below it, showing the Breaker); picking it
    // swaps the data column to a scroll of frame cards: the Breaker (YOUR FRAME, pink rim) and the Longshot, its canon art greyed under a
    // hatch with a COMING SOON stamp. Frames stay unbuilt (GDD Campaign, "Frames and a simple kit", Planned): the cards are not
    // Selectables, so Tab and the arrows never reach them, and a click on the Longshot is a soft deny (the UI click, quiet and low) that
    // changes nothing. Bell-E (kr0 2026-12-07) is the second coming-soon frame: the same greyed card, hatch and stamp over its concept
    // sheet's front view; a click on it puts its model in the bay (OnShowFrame; drag turns it) and the list's EQUIP button stays disabled.
    // A click on the Breaker brings the Breaker back. Views only: it never reads or writes the campaign.
    public sealed class GarageFrames : MonoBehaviour
    {
        public const string Folder = "Ui/Garage/Frames/", Breaker = "breaker", Longshot = "longshot", BellE = "bell-e";
        /// The FRAME tile's place at 1080p: the top of the left rail (the width of two slot tiles), clear of the mech and the scrap chip.
        public const float X = -760f, TileW = 322f, TileH = 172f, TileY = 289f;
        /// A frame card in the data column's list: its width and height, and the gap between cards.
        public const float ListCardW = GarageScreen.ColW - 40f, ListCardH = 236f, ListGap = 12f;
        // the front pose of each 2400 x 1018 turnaround sheet (u from the left, v from the bottom)
        static readonly FrameCard[] cards =
        {
            new FrameCard(Breaker, PlayerWords.BreakerCaps, Folder + Breaker, true, new Rect(0.005f, 0.04f, 0.25f, 0.92f)),
            new FrameCard(Longshot, PlayerWords.LongshotCaps, Folder + Longshot, false, new Rect(0.025f, 0.04f, 0.245f, 0.92f)),
            new FrameCard(BellE, PlayerWords.BellECaps, Folder + BellE, false, new Rect(0.03f, 0.04f, 0.23f, 0.92f), model: true),   // ASSET-113 r1 four views (draft)
        };

        /// The frames the list shows, in order. Only the Breaker is available until frames are built.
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
        static readonly Color TilePicked = PInk.Hex("3b1631");

        /// The slot tile's holder (the garage's overlap tests read its rect).
        public RectTransform Strip { get; private set; }
        /// The FRAME slot tile on the rail: a click swaps the data column to the frame list.
        public Button Tile { get; private set; }
        /// The data column's frame list (a scroll of frame cards, shown while the FRAME tile is the picked slot).
        public RectTransform List { get; private set; }
        public RectTransform ListContent { get; private set; }
        public ScrollRect Scroll { get; private set; }
        /// The FRAME tile was clicked.
        public event Action OnPick;
        Image tileRim; Text tileHead;
        readonly Dictionary<string, RectTransform> card = new Dictionary<string, RectTransform>();
        readonly Dictionary<string, RawImage> pic = new Dictionary<string, RawImage>();
        public RectTransform Card(string id) => card.TryGetValue(id, out var r) ? r : null;
        public RawImage Picture(string id) => pic.TryGetValue(id, out var r) ? r : null;
        /// Clicks refused on an unavailable frame (tests; the juicer may add a wiggle on OnDenied).
        public int Denies { get; private set; }
        public event Action<string> OnDenied;

        /// Builds the FRAME tile (the rail's top) and the frame list (the data column's panel) under `parent`.
        public static GarageFrames Build(Transform parent)
        {
            var go = new GameObject("FrameStrip", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var f = go.AddComponent<GarageFrames>(); f.Make(parent);
            return f;
        }

        /// The tile is the picked slot (pink, like a picked slot tile) or not.
        public void SetPicked(bool on)
        {
            Tile.GetComponent<Image>().color = on ? TilePicked : GarageScreen.TermPanel;
            tileRim.color = on ? PInk.Pink : GarageScreen.TermCyan;
            tileHead.color = on ? PInk.Pink : GarageScreen.TermCyanSoft;
        }

        void Make(Transform root)
        {
            Strip = (RectTransform)transform;
            var mid = new Vector2(0.5f, 0.5f);
            Strip.anchorMin = Strip.anchorMax = Strip.pivot = mid;
            Strip.anchoredPosition = new Vector2(X, TileY); Strip.sizeDelta = new Vector2(TileW, TileH);
            // the tile: a slot tile like the six below it (its name on top, the Breaker's front pose, the frame's name at the foot)
            Tile = HlUi.Button(Strip, PlayerWords.FrameHead, Vector2.zero, new Vector2(TileW, TileH), GarageScreen.TermPanel, () => OnPick?.Invoke(), 28);
            Tile.name = "Tab " + PlayerWords.FrameHead;
            tileHead = Tile.GetComponentInChildren<Text>(); tileHead.alignment = TextAnchor.MiddleLeft; tileHead.fontSize = 24; tileHead.color = GarageScreen.TermCyanSoft;
            tileHead.rectTransform.anchoredPosition = new Vector2(0, TileH / 2 - 18); tileHead.rectTransform.sizeDelta = new Vector2(TileW - 20, 28); tileHead.horizontalOverflow = HorizontalWrapMode.Overflow;
            tileRim = HlUi.Img(Tile.transform, "Rim", HlUi.Border, GarageScreen.TermCyan, Vector2.zero, new Vector2(TileW, TileH), mid); tileRim.raycastTarget = false;
            var b = cards[0]; var tex = Art(b);
            float aspect = tex != null ? b.Uv.width * tex.width / Mathf.Max(1f, b.Uv.height * tex.height) : 0.64f;
            var raw = new GameObject("Art", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            raw.transform.SetParent(Tile.transform, false);
            var rr = raw.rectTransform; rr.anchorMin = rr.anchorMax = rr.pivot = mid; rr.anchoredPosition = new Vector2(0, -2); rr.sizeDelta = new Vector2(TileH * 0.62f * aspect, TileH * 0.62f);
            raw.raycastTarget = false; if (tex != null) { raw.texture = tex; raw.uvRect = b.Uv; }
            HlUi.Label(Tile.transform, b.Name, GarageScreen.MinText, HlUi.Paper, new Vector2(0, -TileH / 2 + 18), new Vector2(TileW - 12, 28), TextAnchor.MiddleCenter, true).name = "Fitted";

            // the data column's panel: a scroll of frame cards (the other slots' list pattern)
            float colW = GarageScreen.ColW, colH = GarageScreen.ColH;
            var panel = HlUi.Img(root, "FrameList", HlUi.Panel, GarageScreen.TermPanel, new Vector2(GarageScreen.ColX, GarageScreen.ColY), new Vector2(colW, colH), mid);
            List = panel.rectTransform;
            HlUi.Img(List, "Rim", HlUi.Border, GarageScreen.TermCyan, Vector2.zero, new Vector2(colW, colH), mid).raycastTarget = false;
            HlUi.Label(List, PlayerWords.FrameHead, 44, HlUi.Paper, new Vector2(0, colH / 2 - 44), new Vector2(colW - 40, 56), TextAnchor.MiddleLeft, true, 2f).name = "Head";
            float vh = colH - 100f - 16f - EquipRow;
            var vp = HlUi.Img(List, "List", null, new Color(1, 1, 1, 0), new Vector2(0, colH / 2 - 88f - vh / 2f), new Vector2(ListCardW + 4f, vh), mid).rectTransform;
            vp.gameObject.AddComponent<RectMask2D>(); vp.GetComponent<Image>().raycastTarget = true;
            ListContent = new GameObject("Cards", typeof(RectTransform)).GetComponent<RectTransform>();
            ListContent.SetParent(vp, false);
            ListContent.anchorMin = new Vector2(0, 1); ListContent.anchorMax = new Vector2(1, 1); ListContent.pivot = new Vector2(0.5f, 1f);
            ListContent.anchoredPosition = Vector2.zero; ListContent.sizeDelta = new Vector2(0, Mathf.Max(vh, cards.Length * (ListCardH + ListGap)));   // never shorter than the window: a short list stays at the top
            Scroll = vp.gameObject.AddComponent<ScrollRect>(); Scroll.content = ListContent; Scroll.viewport = vp; Scroll.vertical = true; Scroll.horizontal = false;
            Scroll.movementType = ScrollRect.MovementType.Clamped; Scroll.scrollSensitivity = 30f;
            float y = -ListCardH / 2f;
            foreach (var c in cards) { MakeCard(c, y); y -= ListCardH + ListGap; }
            Scroll.verticalNormalizedPosition = 1f;
            // the EQUIP button under the list: never live while frames are unbuilt (EQUIPPED on the Breaker, EQUIP greyed on a coming-soon frame)
            Equip = HlUi.Button(List, PlayerWords.Equip, new Vector2(0f, -colH / 2f + EquipRow / 2f + 6f), new Vector2(ListCardW, EquipRow - 16f), GreyCard, () => { }, 28);
            Equip.name = "Equip"; Equip.interactable = false; Equip.navigation = new Navigation { mode = Navigation.Mode.None };
            SetShown(Breaker);
            List.gameObject.SetActive(false);
        }

        void MakeCard(FrameCard c, float y)
        {
            var mid = new Vector2(0.5f, 0.5f);
            var bg = HlUi.Img(ListContent, "Frame " + c.Id, HlUi.Panel, c.Available ? HlUi.Paper : GreyCard, new Vector2(0, y), new Vector2(ListCardW, ListCardH), mid);
            bg.raycastTarget = true;   // a click lands on the card, never on the bay behind it
            bg.rectTransform.anchorMin = bg.rectTransform.anchorMax = new Vector2(0.5f, 1f); bg.rectTransform.anchoredPosition = new Vector2(0f, y);   // from the list's top
            card[c.Id] = bg.rectTransform; baseX[c.Id] = 0f;
            var rim = HlUi.Img(bg.rectTransform, "Rim", HlUi.Border, c.Available ? PInk.Pink : LockedRim, Vector2.zero, new Vector2(ListCardW, ListCardH), mid);   // a muted grey frame on a locked card
            rim.name = "Rim"; rim.raycastTarget = false;

            // the art: the sheet's front pose at its own aspect on the left, or the hatch when the file is missing
            var tex = Art(c);
            float aspect = tex != null ? c.Uv.width * tex.width / Mathf.Max(1f, c.Uv.height * tex.height) : 0.64f;
            float artH = ListCardH - 36f; var size = new Vector2(artH * aspect, artH);
            float artX = -ListCardW / 2f + 24f + size.x / 2f;
            var raw = new GameObject("Art", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            raw.transform.SetParent(bg.rectTransform, false);
            var rr = raw.rectTransform; rr.anchorMin = rr.anchorMax = rr.pivot = mid; rr.anchoredPosition = new Vector2(artX, 0); rr.sizeDelta = size;
            raw.raycastTarget = false;
            if (tex != null) { raw.texture = tex; raw.uvRect = c.Uv; }
            else { raw.texture = HlUi.Hatch.texture; raw.uvRect = new Rect(0, 0, 1, 1); raw.name = "Hatch"; }
            raw.color = c.Available ? Color.white : Greyed;
            pic[c.Id] = raw;

            float left = artX + size.x / 2f + 20f, tw = ListCardW / 2f - 12f - left, cx = left + tw / 2f;   // the words take the rest of the card
            var nm = HlUi.Label(bg.rectTransform, c.Name, 44, c.Available ? HlUi.Ink0 : HlUi.Dark, new Vector2(cx, 30), new Vector2(tw, 56), TextAnchor.MiddleLeft, true);
            nm.name = "Name"; nm.horizontalOverflow = HorizontalWrapMode.Overflow;
            if (c.Available)
            {
                var sub = HlUi.Label(bg.rectTransform, PlayerWords.YourFrame, 28, PInk.Pink, new Vector2(cx, -22), new Vector2(tw, 34), TextAnchor.MiddleLeft, true);
                sub.name = "Sub";
                bg.gameObject.AddComponent<FrameDeny>().Init(this, c.Id);   // a click brings the Breaker back to the bay
                return;
            }
            // not yet available: the art under ink hatch lines and a stamp across it; the click is a soft deny
            var veil = HlUi.Img(bg.rectTransform, "Veil", Lines(), Color.white, new Vector2(artX, 0), size, mid);
            veil.type = Image.Type.Tiled; veil.raycastTarget = false;
            var stamp = stamps[c.Id] = HlUi.Img(bg.rectTransform, "Stamp", HlUi.Panel, StampPink, new Vector2(artX, -10f), new Vector2(size.x + 24f, 44), mid);   // a pink COMING SOON stamp across the art
            stamp.rectTransform.localRotation = Quaternion.Euler(0, 0, -14f); stamp.raycastTarget = false;
            HlUi.Img(stamp.rectTransform, "StampRim", HlUi.Border, PInk.Pink, Vector2.zero, new Vector2(size.x + 24f, 44), mid).raycastTarget = false;
            var words = HlUi.Label(stamp.rectTransform, PlayerWords.ComingSoon, 22, PInk.Pink, Vector2.zero, new Vector2(size.x + 20f, 42), TextAnchor.MiddleCenter, true);
            words.name = "NotYet"; words.lineSpacing = 0.8f;   // two lines in the narrow portrait
            bg.gameObject.AddComponent<FrameDeny>().Init(this, c.Id);
        }

        // round 4 GF-6: the refused card shakes (DenyShake px, DenyTime s) and its stamp flashes pink; reduced effects: the flash only
        public const float DenyShake = 6f, DenyTime = 0.25f;
        readonly Dictionary<string, Image> stamps = new Dictionary<string, Image>();
        Image stampImg; float denyT = -1f; string denyId; readonly Dictionary<string, float> baseX = new Dictionary<string, float>();   // each card's own x (the shake adds to it)
        /// The shake's x offset at t seconds into a deny (0 before and after, and with reduced effects).
        public static float ShakeAt(float t, bool reduced) => reduced || t < 0f || t >= DenyTime ? 0f : DenyShake * Mathf.Sin(t * 70f) * (1f - t / DenyTime);

        float BaseX(string id) => baseX.TryGetValue(id ?? "", out var x) ? x : 0f;

        public const float EquipRow = 84f;
        /// The list's EQUIP button: always disabled while frames are unbuilt.
        public Button Equip { get; private set; }
        /// The frame the bay shows (the Breaker, or a coming-soon frame's model).
        public string Shown { get; private set; } = Breaker;
        /// The bay should show this frame (the Breaker id puts the fitted Breaker back).
        public event Action<string> OnShowFrame;

        void SetShown(string id)
        {
            Shown = id;
            var t = Equip.GetComponentInChildren<Text>();
            t.text = id == Breaker ? PlayerWords.Equipped : PlayerWords.Equip;
            t.color = id == Breaker ? PInk.Pink : HlUi.Dark;
            foreach (var kv in card) { var rim = kv.Value.Find("Rim")?.GetComponent<Image>(); if (rim != null) rim.color = kv.Key == id ? PInk.Pink : LockedRim; }   // the shown frame's card has the pink rim
        }

        /// Shows the frame in the bay (a model card or the Breaker). False for a frame with no model.
        public bool ShowFrame(string id)
        {
            bool model = id == Breaker; foreach (var c in cards) if (c.Id == id && c.Model) model = true;
            if (!model) return false;
            if (Shown != id) { SetShown(id); OnShowFrame?.Invoke(id); }
            return true;
        }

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
            if (ShowFrame(id)) { if (id != Breaker) UiSfx.Play(Sfx.UiClick); return false; }   // a model frame previews in the bay; equip stays off
            if (Available(id)) return false;
            Denies++;
            UiSfx.Play(Sfx.Denied, 0.35f, 0.75f);   // round 4 GF-6: a soft low deny tone, never the buy click
            if (stampImg != null && stampImg != (stamps.TryGetValue(id, out var si) ? si : null)) stampImg.color = StampPink;
            stamps.TryGetValue(id, out stampImg);
            denyT = 0f; denyId = id;
            OnDenied?.Invoke(id);
            return true;
        }
    }

    /// A frame card's click catcher: not a Selectable (keys never reach it, and it never lights up like a button).
    public sealed class FrameDeny : MonoBehaviour, IPointerClickHandler
    {
        GarageFrames owner; string id;
        public void Init(GarageFrames o, string frame) { owner = o; id = frame; }
        public void OnPointerClick(PointerEventData e) { if (owner != null) owner.Click(id); }
    }
}
