using Hardlight.Runtime.Ui;
using UnityEngine;

namespace Hardlight.Runtime.Feel
{
    // GDD-D272 juice for the Krew's comms card: it slides in from off screen left, then the portrait glitches once. Pure numbers here.
    public static partial class HudMotion
    {
        public const float CommsFromX = -680f, CommsSlide = 0.28f;                          // x -680 to the card's place (40) in 0.28 s, ease-out
        public const float GlitchAt = CommsSlide, GlitchTime = 0.12f, GlitchX = 4f;         // the portrait: +4 px then -4 px, 0.06 s each, once
        public const float CommsFade = 0.28f;                                               // reduced effects: a fade in place of the slide

        /// The card's x (canvas px, its left edge) t seconds after a new line shows. Reduced: its place, CommsCard.At.x.
        public static float CommsX(float t, bool reduced) => reduced ? CommsCard.At.x : CommsFromX + (CommsCard.At.x - CommsFromX) * Deal(t, 0f, CommsSlide);
        public static float CommsAlpha(float t, bool reduced) => reduced ? Fade(t, 0f, CommsFade) : 1f;
        /// The portrait's glitch offset at t: two steps of +-GlitchX once the card has landed. Reduced: 0.
        public static float GlitchOffset(float t, bool reduced)
        {
            float s = t - GlitchAt;
            if (reduced || s < 0f || s >= GlitchTime) return 0f;
            return s < GlitchTime * 0.5f ? GlitchX : -GlitchX;
        }
    }

    /// <summary>GDD-D272: the comms card's entrance. Sets CommsCard.ExternalSlide (the card keeps its own small slide off) and places Root on
    /// x itself each frame the card is up, at the card's own Top: on a new line (LineSerial) shown from hidden it slides in from x -680 over
    /// 0.28 s, then the portrait slot jumps +-4 px for 0.12 s. A line that replaces one already up only glitches the portrait. Reduced
    /// effects: no slide, no glitch, a 0.28 s fade (a CanvasGroup added once on the card). The type-on and the hold stay the card's own.</summary>
    public sealed class CommsSlideFeel
    {
        CommsCard card; RectTransform portraitSlot; CanvasGroup group; Vector2 portraitHome;
        int serialSeen; bool wasVisible, known; float t = -1f; bool slide;

        /// Tests and the verifier: seconds into the entrance (negative: none running).
        public float T => t;

        public void Bind(CommsCard c)
        {
            Release();
            card = c; known = false;
            if (card == null || card.Root == null) { card = null; return; }
            portraitSlot = card.Root.Find("PortraitSlot") as RectTransform;
            if (portraitSlot != null) portraitHome = portraitSlot.anchoredPosition;
            group = card.Root.GetComponent<CanvasGroup>();
            if (group == null) { group = card.Root.gameObject.AddComponent<CanvasGroup>(); group.interactable = false; group.blocksRaycasts = false; }
            card.ExternalSlide = true;
        }

        /// The HUD gone: the card takes its own slide back.
        public void Release()
        {
            if (card != null)
            {
                card.ExternalSlide = false;
                if (portraitSlot != null) portraitSlot.anchoredPosition = portraitHome;
                if (group != null) group.alpha = 1f;
            }
            card = null; portraitSlot = null; group = null; t = -1f;
        }

        /// A new raid: no entrance running, the card at rest.
        public void Reset()
        {
            t = -1f;
            if (card == null) return;
            if (portraitSlot != null) portraitSlot.anchoredPosition = portraitHome;
            if (group != null) group.alpha = 1f;
        }

        public void Tick(float dt, bool reduced)
        {
            if (card == null) return;
            bool vis = card.Visible;
            int serial = card.LineSerial;
            if (!known) { known = true; serialSeen = serial; wasVisible = vis; }
            if (serial != serialSeen) { serialSeen = serial; t = 0f; slide = !wasVisible; }
            wasVisible = vis;
            if (!vis) { if (t >= 0f) t = -1f; return; }
            float x = CommsCard.At.x, a = 1f;
            if (t >= 0f)
            {
                t += dt;
                if (slide) { x = HudMotion.CommsX(t, reduced); a = HudMotion.CommsAlpha(t, reduced); }
                if (portraitSlot != null) portraitSlot.anchoredPosition = portraitHome + new Vector2(HudMotion.GlitchOffset(t, reduced), 0f);
                if (t >= HudMotion.GlitchAt + HudMotion.GlitchTime && t >= HudMotion.CommsFade) { t = -1f; if (portraitSlot != null) portraitSlot.anchoredPosition = portraitHome; }
            }
            var p = card.Root.anchoredPosition;
            if (p.x != x || p.y != card.Top) card.Root.anchoredPosition = new Vector2(x, card.Top);
            if (group.alpha != a) group.alpha = a;
        }
    }
}
