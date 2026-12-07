using System.Collections.Generic;
using UnityEngine;

namespace Hardlight.Runtime.Ui
{
    // The HUD's panels as keep-out rects for the world markers (Undercity polish round P3, deep playtest DP-15: CAMERA and pod labels under the
    // Crackdown panel, REPAIR and CAMERA labels stacked). Canvas units of a 1920 x 1080 reference canvas (bottom-left origin), read from HlHud's own
    // constants so a layout move cannot drift from them. GDD-D272 (HUD layout A): the top-left column (scrap plate over the comms card), the
    // calls band at the top centre (deeper while the Juggernaut bar is docked), the right column (Alert Level over the OBJECTIVES box), the
    // bottom-left block (vitals, power tiles, effect chips), the minimap radar at the bottom right and the pod chip at the bottom centre.
    // Markers push out of them (a top panel sends a label below it, a bottom panel above it), and labels placed this frame (Claim) spread so no
    // two stack. `look hudkeep` turns it off. The shaders' strip box stays all zero (no strip since GDD-D272: no dim).
    public static class HudKeepOut
    {
        public const float Gap = 10f;                                  // canvas units kept clear round a panel
        /// The calls band (top centre, GDD-D272): half its width and its depth from the top; CallsDepthBoss while the boss bar is docked.
        public const float StripHalfW = 290f, StripDepth = 100f, CallsDepthBoss = 240f;
        /// The top-left column: the scrap plate over the comms card at its full size (CommsCard.At): 690 x 238.
        public static readonly float TopLeftW = CommsCard.At.x + CommsCard.Width + Gap;
        public static readonly float TopLeftH = -CommsCard.At.y + CommsCard.Height + Gap;
        /// The bottom-left block: the vitals over the power tiles, and the effect chips over them at full capacity.
        public static readonly float BottomLeftW = HlHud.VitalsX + HlHud.VitalsW + Gap;
        public static readonly float BottomLeftH = Mathf.Max(HlHud.VitalsBottom + HlHud.VitalsH, EffectChips.RectOf(EffectChips.Capacity - 1).yMax) + Gap;
        /// The right column: the Alert Level panel over the OBJECTIVES box, 40 in from the right edge.
        public static readonly float TopRightW = CrackdownStrip.W + ObjectivesBox.Right + Gap;
        public static readonly float TopRightMaxH = ObjectivesBox.MaxBottom + Gap;
        /// The right column's depth for a box whose foot sits boxBottom px down (negative: the box at its tallest), capped at TopRightMaxH.
        public static float TopRightH(float boxBottom) => Mathf.Min(TopRightMaxH, (boxBottom < 0f ? ObjectivesBox.MaxBottom : Mathf.Max(ObjectivesBox.Top, boxBottom)) + Gap);
        /// The live box's foot (HlHud sets it each frame; negative before the first): markers then hug the box as it shrinks.
        public static float LiveBoxBottom = -1f;
        /// The Juggernaut bar is docked (HlHud sets it): the calls band reaches CallsDepthBoss down.
        public static bool LiveBossBar;

        /// The panels for a canvas of this size (canvas units, bottom-left origin). into is cleared first.
        public static void Rects(Vector2 canvas, List<Rect> into) => Rects(canvas, into, LiveBoxBottom, LiveBossBar);
        public static void Rects(Vector2 canvas, List<Rect> into, float boxBottom, bool bossBar)
        {
            into.Clear();
            float w = canvas.x, h = canvas.y;
            into.Add(new Rect(0f, h - TopLeftH, TopLeftW, TopLeftH));                                    // scrap plate and comms
            float calls = bossBar ? CallsDepthBoss : StripDepth;
            into.Add(new Rect(w * 0.5f - StripHalfW, h - calls, StripHalfW * 2f, calls));               // the calls band (and the docked boss bar)
            float rh = TopRightH(boxBottom);
            into.Add(new Rect(w - TopRightW, h - rh, TopRightW, rh));                                   // Alert Level and the OBJECTIVES box
            var chip = Feel.HlPodHud.ChipRect(w, h); chip.y = 0f; chip.height += Feel.HlPodHud.ChipBottom + Gap; chip.xMin -= Gap; chip.xMax += Gap; into.Add(chip);   // the pod chip, bottom centre
            into.Add(new Rect(0f, 0f, BottomLeftW, BottomLeftH));                                         // vitals, tiles and effect chips (bottom left)
            var cast = HlHud.CastRect(); into.Add(new Rect(0f, 0f, cast.xMax + Gap, cast.yMax + Gap));    // the power tiles under them
            var radar = MinimapRadar.RectIn(canvas); into.Add(new Rect(radar.x - Gap, 0f, w - radar.x + Gap, radar.yMax + Gap));   // the minimap radar
        }

        /// A box (canvas units) moved out of every panel it overlaps: under a top panel, over a bottom one. Returns the moved box.
        public static Rect Push(Rect box, Vector2 canvas, List<Rect> panels)
        {
            for (int pass = 0; pass < 3; pass++)
            {
                bool moved = false;
                foreach (var p in panels)
                {
                    if (!box.Overlaps(p)) continue;
                    if (p.center.y > canvas.y * 0.5f) box.y = p.yMin - Gap - box.height;   // a top panel: drop under it
                    else box.y = p.yMax + Gap;                                              // a bottom panel: rise over it
                    moved = true;
                }
                if (!moved) break;
            }
            return box;
        }

        static readonly List<Rect> centred = new List<Rect>(8);
        /// kr0 2026-12-07 (QA U1, U2): a HUD item placed from the canvas centre (HlHud's world markers: the Uplink marker, the hold prompts) with
        /// its footprint `foot` round that anchor, moved out of every panel (the Krew card top left first): the moved anchor, from the centre.
        public static Vector2 KeepCentred(Vector2 at, Vector2 canvas, Rect foot)
        {
            Rects(canvas, centred);
            var box = new Rect(canvas.x * 0.5f + at.x + foot.x, canvas.y * 0.5f + at.y + foot.y, foot.width, foot.height);
            var moved = Push(box, canvas, centred);
            return at + (moved.position - box.position);
        }

        /// A point (canvas units) moved out of every panel: as Push for a zero-size box with room metres of margin round it.
        public static Vector2 PushPoint(Vector2 p, Vector2 canvas, List<Rect> panels, float room)
        {
            var b = Push(new Rect(p.x - room, p.y - room, room * 2f, room * 2f), canvas, panels);
            return b.center;
        }

        // ---- the labels placed this frame, so one layer's label never lands on another's (pods now; the CAMERA markers join when their file frees)

        static readonly List<Rect> claimed = new List<Rect>(16);
        static int claimedFrame = -1;
        public static IReadOnlyList<Rect> Claimed { get { Fresh(); return claimed; } }
        static void Fresh() { if (claimedFrame != Time.frameCount) { claimed.Clear(); claimedFrame = Time.frameCount; } }
        public static void Claim(Rect r) { Fresh(); claimed.Add(r); }

        /// A box stepped down a row at a time (then up, past the bottom) until it clears every box in placed. Pure.
        public static Rect Spread(Rect box, IReadOnlyList<Rect> placed, float bottom = 0f)
        {
            for (int pass = 0; pass < 8; pass++)
            {
                bool hit = false;
                for (int i = 0; i < placed.Count; i++)
                    if (box.Overlaps(placed[i])) { box.y = placed[i].yMin - 4f - box.height; hit = true; break; }
                if (!hit) break;
            }
            if (box.yMin < bottom) box.y = bottom;
            return box;
        }
    }
}
