using System.Collections.Generic;
using UnityEngine;

namespace Hardlight.Runtime.Ui
{
    // The HUD's panels as keep-out rects for the world markers (Undercity polish round P3, deep playtest DP-15: CAMERA and pod labels under the
    // Crackdown panel, REPAIR and CAMERA labels stacked). Canvas units of a 1920 x 1080 reference canvas (bottom-left origin), read from HlHud's own
    // constants so a layout move cannot drift from them: the top-left stack (vitals and the cast list), the objective strip's band at the top
    // centre, the Crackdown and scrap column at the top right, and the pod chip at the bottom right. Markers push out of them (a top panel sends a
    // label below it, a bottom panel above it), and labels placed this frame (Claim) spread so no two stack. `look hudkeep` turns it off.
    // The strip box (P2's _HlStripBox, viewport xMin, yMin, xMax, yMax) has a default here (StripDefault) for the shaders until P2 lands.
    public static class HudKeepOut
    {
        public const float Gap = 10f;                                  // canvas units kept clear round a panel
        /// The objective strip's band (top centre): half its width and its depth from the top, canvas units (ObjectiveStrip MaxW 520 and the camera
        /// pips out to 258 px from the centre; its foot 103 px down, the toast lane under it).
        public const float StripHalfW = 290f, StripDepth = 120f;
        public static readonly float TopLeftW = Mathf.Max(HlHud.VitalsX + HlHud.VitalsW, HlHud.CastW + 40f) + Gap;
        public static readonly float TopLeftH = -HlHud.CastTop + HlHud.CastRows * HlHud.CastStep + Gap;
        public static readonly float TopRightW = HlHud.ScrapW + 40f + 14f + Gap;
        public static readonly float TopRightH = HlHud.ScrapTop + HlHud.ScrapH + Gap;

        /// The panels for a canvas of this size (canvas units, bottom-left origin). into is cleared first.
        public static void Rects(Vector2 canvas, List<Rect> into)
        {
            into.Clear();
            float w = canvas.x, h = canvas.y;
            into.Add(new Rect(0f, h - TopLeftH, TopLeftW, TopLeftH));                                    // vitals and cast list
            into.Add(new Rect(w * 0.5f - StripHalfW, h - StripDepth, StripHalfW * 2f, StripDepth));       // the objective strip
            into.Add(new Rect(w - TopRightW, h - TopRightH, TopRightW, TopRightH));                      // Crackdown and scrap
            var chip = Feel.HlPodHud.ChipRect(w, h); chip.y = 0f; chip.height += Feel.HlPodHud.ChipBottom + Gap; chip.xMin -= Gap; into.Add(chip);   // the pod chip
        }

        /// The strip box in viewport units (xMin, yMin, xMax, yMax) on a canvas of this size: the shaders' default until P2 sets _HlStripBox.
        public static Vector4 StripDefault(Vector2 canvas)
        {
            if (canvas.x <= 0f || canvas.y <= 0f) return Vector4.zero;
            return new Vector4((canvas.x * 0.5f - StripHalfW) / canvas.x, 1f - StripDepth / canvas.y, (canvas.x * 0.5f + StripHalfW) / canvas.x, 1f);
        }
        public static readonly int StripDefaultId = Shader.PropertyToID("_HlStripBoxDefault");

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
