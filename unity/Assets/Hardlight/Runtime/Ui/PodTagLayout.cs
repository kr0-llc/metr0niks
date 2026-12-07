using System.Collections.Generic;
using UnityEngine;

namespace Hardlight.Runtime
{
    // Where a drop-pod tag (the ring and its label under it) may sit on the HUD without printing over the top-left card slot or over another tag
    // (QA run 3, UX-4: "REPAIR 0.2" on the card there, "REPAIRPAIR" from two labels). Pure numbers, so an EditMode test reads them.
    // Positions are canvas-centre coordinates in canvas pixels.
    public static class PodTagLayout
    {
        public const float HalfW = 210f, Above = 27f, Below = 62f, Gap = 8f;   // the label box: 420 wide (GDD-D270: FIELD REPAIR +40%; was 200), from 27 above the ring centre to 62 below
        public static readonly Vector2 CardPos = new Vector2(40, 448), CardSize = new Vector2(470, 104);   // the top-left card slot: top-left offset (x right, y down)

        public static Rect Card(Vector2 canvas) => new Rect(CardPos.x - canvas.x * 0.5f, canvas.y * 0.5f - CardPos.y - CardSize.y, CardSize.x, CardSize.y);
        static Rect Box(Vector2 p) => new Rect(p.x - HalfW, p.y - Below, HalfW * 2, Above + Below);

        // pos moved off the card, then off every tag already placed; floorY is the lowest a tag may sit (above the hand cards).
        public static Vector2 Resolve(Vector2 pos, Vector2 canvas, float floorY, IList<Vector2> placed) => Resolve(pos, canvas, floorY, placed, default);

        /// keepOut: the HUD's beat band (HlHud.BeatBand, canvas units from the bottom left; a zero rect keeps nothing out): a tag over it moves
        /// below it, or above it when below would pass the floor (quiet beacons, rec 2: "HOLD TREPAIRE").
        public static Vector2 Resolve(Vector2 pos, Vector2 canvas, float floorY, IList<Vector2> placed, Rect keepOut)
        {
            if (keepOut.width > 0f)
            {
                var band = new Rect(keepOut.x - canvas.x * 0.5f, keepOut.y - canvas.y * 0.5f, keepOut.width, keepOut.height);   // to centre coordinates
                if (Box(pos).Overlaps(band))
                {
                    float below = band.yMin - Gap - Above;
                    pos.y = below >= floorY ? below : band.yMax + Gap + Below;
                }
            }
            var card = Card(canvas);
            if (Box(pos).Overlaps(card))
            {
                var below = new Vector2(pos.x, card.yMin - Gap - Above);
                var right = new Vector2(card.xMax + Gap + HalfW, pos.y);
                pos = below.y >= floorY ? below : right;
            }
            for (int pass = 0; pass < 4; pass++)
            {
                bool hit = false;
                for (int i = 0; i < placed.Count; i++)
                    if (Box(pos).Overlaps(Box(placed[i])))
                    {
                        float y = placed[i].y - (Above + Below) - Gap;
                        pos.y = y >= floorY ? y : placed[i].y + (Above + Below) + Gap;
                        hit = true; break;
                    }
                if (!hit) break;
            }
            return pos;
        }
    }
}
