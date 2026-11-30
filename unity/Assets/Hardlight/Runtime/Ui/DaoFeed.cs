using System;
using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Ui
{
    // Dao's webcam feed, top left of the city map (GDD-D222 (2), kr0 2026-11-30: "move the dao webcam feed icon to top left of the city
    // map"). The garage's feed look (ASSET-082 canon garage-feed-dao-v1: the painted portrait cropped to the box, scanlines, a red REC dot)
    // with a DAO strip under it, like a Transmission's webcam; framed in the map's Netsight teal and cyan (GDD-D230 (1)). A click replays his city map line (HlGame.OpeningLines.Dao) when no other
    // transmission is up. Solo only: in co-op the feed is hidden (Dao greets solo campaigns). View only: the greeting's once-a-campaign
    // rule is HlGame's (DaoGreetTick, Opening.DaoMet); no scrap comes with it (kr0 2026-11-30).
    public sealed class DaoFeed : MonoBehaviour
    {
        /// The feed's centre and size on the 1920 x 1080 map canvas: inside the map viewport's top left corner, under the CITY MAP title,
        /// over the sky (the globe fills the map's lower half).
        public static readonly Vector2 At = new Vector2(-820f, 340f), Size = new Vector2(220f, 150f);
        public const float VideoH = 118f;

        Func<bool> canReplay; Action replay; CanvasGroup group;
        /// True while the feed shows (solo; hidden in co-op).
        public bool Shown => group == null || group.alpha > 0f;
        /// Shows the feed only in a solo campaign.
        public void Apply() { bool on = canReplay == null || canReplay(); if (group != null) { group.alpha = on ? 1f : 0f; group.blocksRaycasts = on; group.interactable = on; } }
        RawImage pic; Image rec;
        public Button Button { get; private set; }
        public RectTransform Rect => (RectTransform)transform;
        /// The portrait the feed shows (null when the art is missing: the initials show).
        public Texture Portrait => pic != null ? pic.texture : null;

        /// Builds the feed on the city map's root. replay says Dao's line again; solo is false in co-op (the feed hides) and with no campaign.
        public static DaoFeed Build(RectTransform root, Func<bool> canReplay, Action replay)
        {
            DaoFeed f = null;
            var b = HlUi.Button(root, "", At, Size, new Color(0, 0, 0, 0.001f), () => f.Press(), GarageScreen.MinText, false);
            b.name = "DaoFeed";
            f = b.gameObject.AddComponent<DaoFeed>(); f.Button = b; f.canReplay = canReplay; f.replay = replay;
            f.group = b.gameObject.AddComponent<CanvasGroup>(); f.Apply();
            f.BuildFace();
            return f;
        }

        void BuildFace()
        {
            var mid = new Vector2(0.5f, 0.5f);
            var cap = Button.GetComponentInChildren<Text>(); cap.text = ""; cap.raycastTarget = false;
            var frame = HlUi.Img(transform, "Frame", HlUi.Panel, Hardlight.Runtime.CityMap.NetsightMesh.Teal, new Vector2(0, Size.y / 2 - VideoH / 2), new Vector2(Size.x, VideoH), mid);
            frame.raycastTarget = false;
            pic = new GameObject("Feed", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            pic.transform.SetParent(frame.rectTransform, false);
            var fr = pic.rectTransform; fr.anchorMin = fr.anchorMax = fr.pivot = mid; fr.anchoredPosition = Vector2.zero; fr.sizeDelta = new Vector2(Size.x - 10, VideoH - 10);
            pic.raycastTarget = false;
            var tex = Resources.Load<Texture2D>(GarageScreen.FeedPath + GarageScreen.DaoFeedFile); if (tex == null) tex = Krew.Portrait(KrewSpeaker.Dao);
            if (tex != null) { pic.texture = tex; pic.uvRect = GarageScreen.FeedUv(tex.width / (float)tex.height, (Size.x - 10) / (VideoH - 10), 0f, 2); }
            else { pic.gameObject.SetActive(false); HlUi.Label(frame.rectTransform, Krew.Initials(KrewSpeaker.Dao), 48, GarageScreen.TermCyan, Vector2.zero, new Vector2(Size.x, VideoH), TextAnchor.MiddleCenter, true).raycastTarget = false; }
            for (int i = 0; i < 18; i++) HlUi.Img(frame.rectTransform, "Scan", null, new Color(0f, 0.05f, 0.08f, 0.18f), new Vector2(0, VideoH / 2 - 4 - i * 6.4f), new Vector2(Size.x - 10, 2), mid).raycastTarget = false;
            HlUi.Img(frame.rectTransform, "Rim", HlUi.Border, Hardlight.Runtime.CityMap.NetsightMesh.Cyan, Vector2.zero, new Vector2(Size.x, VideoH), mid).raycastTarget = false;
            rec = HlUi.Img(frame.rectTransform, "RecDot", HlUi.Ring, GarageScreen.StateRed, new Vector2(-Size.x / 2 + 18, VideoH / 2 - 16), new Vector2(12, 12), mid); rec.raycastTarget = false;
            HlUi.Label(frame.rectTransform, "REC", GarageScreen.MinText, Color.white, new Vector2(-Size.x / 2 + 52, VideoH / 2 - 16), new Vector2(56, 26), TextAnchor.MiddleLeft, true, 1.5f).raycastTarget = false;
            var strip = HlUi.Img(transform, "Name", HlUi.Panel, Krew.Colour(KrewSpeaker.Dao), new Vector2(0, -Size.y / 2 + 15), new Vector2(Size.x, 30), mid);
            strip.raycastTarget = false;
            HlUi.Label(strip.rectTransform, Krew.Name(KrewSpeaker.Dao), 22, Color.white, Vector2.zero, new Vector2(Size.x - 10, 28), TextAnchor.MiddleCenter, true, 1f).raycastTarget = false;
        }

        /// A click: Dao says his city map line again (never over another transmission).
        public void Press() { if (canReplay == null || canReplay()) replay?.Invoke(); }

        void LateUpdate()
        {
            Apply();
            float t = Time.unscaledTime;
            bool blink = Mathf.Repeat(t, 1.2f) < 0.8f;
            if (rec != null && rec.enabled != blink) rec.enabled = blink;
            if (pic != null && pic.texture != null) pic.uvRect = GarageScreen.FeedUv(pic.texture.width / (float)pic.texture.height, (Size.x - 10) / (VideoH - 10), t, 2);
        }
    }
}
