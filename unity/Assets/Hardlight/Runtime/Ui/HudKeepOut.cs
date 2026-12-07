using System.Collections.Generic;
using UnityEngine;

namespace Hardlight.Runtime.Ui
{
    // The HUD's panels as keep-out rects for the world markers (Undercity polish round P3, deep playtest DP-15: CAMERA and pod labels under the
    // Crackdown panel, REPAIR and CAMERA labels stacked). Canvas units of a 1920 x 1080 reference canvas (bottom-left origin), read from HlHud's own
    // constants so a layout move cannot drift from them: the top-left column (partner card, effects, comms), the vitals and the cast strip at the
    // bottom left, the objective strip's band at the top centre, the Crackdown and scrap column at the top right, the minimap radar at the bottom
    // right and the pod chip at the bottom centre (GDD-D253 layout). Markers push out of them (a top panel sends a
    // label below it, a bottom panel above it), and labels placed this frame (Claim) spread so no two stack. `look hudkeep` turns it off.
    // The shaders' strip box is P2's _HlStripBox alone (all zero while the strip is down means no dim; review 2026-11-30).
    public static class HudKeepOut
    {
        public const float Gap = 10f;                                  // canvas units kept clear round a panel
        /// The objective strip's band (top centre): half its width and its depth from the top, canvas units (ObjectiveStrip MaxW 520 and the camera
        /// pips out to 258 px from the centre; its foot 103 px down, the toast lane under it).
        public const float StripHalfW = 290f, StripDepth = 120f;
        /// The top-left column: the partner card, the effect chips and the comms card at its lowest (CommsCard.At).
        public static readonly float TopLeftW = CommsCard.At.x + CommsCard.Width + Gap;
        public static readonly float TopLeftH = -CommsCard.At.y + CommsCard.Height + Gap;
        /// The bottom-left block: the vitals (with the Bandwidth keys under the bar) over the cast strip.
        public static readonly float BottomLeftW = HlHud.VitalsX + HlHud.VitalsW + Gap, BottomLeftH = HlHud.VitalsBottom + HlHud.VitalsH + Gap;
        public static readonly float TopRightW = HlHud.ScrapW + 40f + 14f + Gap;
        public static readonly float TopRightH = HlHud.ScrapTop + HlHud.ScrapH + Gap;

        /// The panels for a canvas of this size (canvas units, bottom-left origin). into is cleared first.
        public static void Rects(Vector2 canvas, List<Rect> into)
        {
            into.Clear();
            float w = canvas.x, h = canvas.y;
            into.Add(new Rect(0f, h - TopLeftH, TopLeftW, TopLeftH));                                    // partner card, effects and comms
            into.Add(new Rect(w * 0.5f - StripHalfW, h - StripDepth, StripHalfW * 2f, StripDepth));       // the objective strip
            into.Add(new Rect(w - TopRightW, h - TopRightH, TopRightW, TopRightH));                      // Crackdown and scrap
            var chip = Feel.HlPodHud.ChipRect(w, h); chip.y = 0f; chip.height += Feel.HlPodHud.ChipBottom + Gap; chip.xMin -= Gap; chip.xMax += Gap; into.Add(chip);   // the pod chip, bottom centre
            into.Add(new Rect(0f, 0f, BottomLeftW, BottomLeftH));                                         // the vitals (GDD-D253: bottom left)
            var cast = HlHud.CastRect(); into.Add(new Rect(0f, 0f, cast.xMax + Gap, cast.yMax + Gap));    // the cast strip under them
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
