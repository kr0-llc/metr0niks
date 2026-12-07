using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Runtime.Ui
{
    // Where the boss bar and the WEAK POINT banner sit (ship check QA-1, GDD-D105: the chest core window is the main damage route, so the
    // core must never be under the UI). Canvas pixels with the origin bottom left (1920 x 1080 at 16:9, HlHud's CanvasScaler). The bar
    // docks top centre under the wave line; while the Juggernaut's head-to-core column projects onto that band it moves to a free band
    // (Choose: clear of the live HUD rects), and comes back once the column is clear of the top band by ReturnMargin. WEAK POINT floats beside the
    // core, never on it. Pure: HlHud feeds it the camera and the core; a test feeds it a chase camera.
    public static class BossBarPlace
    {
        public const float BarW = 820f, BarH = 152f, TopFromTop = 222f;   // UI S4: JUGGERNAUT over the bar and the beat under it; +22 for the zone bar under the beat (S4 review M3)
        public const float LowFloor = 120f;                      // the lowest the bar goes (the footer line and the hint sit under it)
        public const float Step = 8f;                            // the band search step, px
        public const float ReturnMargin = 80f;                   // px the column must clear the top band by before the bar goes back up
        public const float WeakW = 340f, WeakH = 72f, WeakGap = 36f;   // WEAK POINT! beside the open weak point (kr0 report d748db60)
        public const float CoreFrac = 0.77f, CoreAhead = 0.67f;  // the chest core: 0.77 of the boss's height, 0.67 radii ahead (BossView's Tripo core, measured)
        public const float CoreRadiusM = 2.6f;                   // the core window plus its vents, in metres, as the player aims at it

        /// The bar's rect with its foot at y (canvas, bottom-left origin), centred across.
        public static Rect BarAt(float y, Vector2 canvas) => new Rect(canvas.x * 0.5f - BarW * 0.5f, y, BarW, BarH);
        /// The home band: top centre under the wave line.
        public static float TopY(Vector2 canvas) => canvas.y - TopFromTop - BarH;
        /// Review S5 (canon hud-v1): while the beat sits under the bar the top line is hidden, so the bar docks near the top.
        public const float DockTop = 24f;
        public static float TopY(Vector2 canvas, bool docked) => canvas.y - (docked ? DockTop : TopFromTop) - BarH;

        static bool Busy(Rect r, System.Collections.Generic.IReadOnlyList<Rect> busy)
        {
            if (busy != null) for (int i = 0; i < busy.Count; i++) if (Overlap(r, busy[i]) > 0f) return true;
            return false;
        }
        /// A world point on the canvas, given the camera; front is false behind the lens.
        public static Vector2 Project(Vector3 world, Vector3 camPos, Quaternion camRot, float vfovDeg, Vector2 canvas, out bool front, out float depth)
        {
            var v = Quaternion.Inverse(camRot) * (world - camPos);
            depth = v.z; front = v.z > 0.1f;
            float th = Mathf.Tan(vfovDeg * 0.5f * Mathf.Deg2Rad), aspect = canvas.x / canvas.y, z = Mathf.Max(0.1f, v.z);
            return new Vector2((v.x / (z * th * aspect) + 1f) * 0.5f * canvas.x, (v.y / (z * th) + 1f) * 0.5f * canvas.y);
        }

        /// Metres at a depth, as canvas pixels.
        public static float Pixels(float metres, float depth, float vfovDeg, Vector2 canvas) =>
            metres / (Mathf.Max(0.1f, depth) * Mathf.Tan(vfovDeg * 0.5f * Mathf.Deg2Rad)) * 0.5f * canvas.y;

        /// The canvas rect the bar must keep off: the core (a circle of CoreRadiusM) up to the head (feet + h, half the radius wide).
        /// Empty (zero size) when the core is behind the lens.
        public static Rect Column(Vector3 core, Vector3 head, float radius, Vector3 camPos, Quaternion camRot, float vfovDeg, Vector2 canvas, out Vector2 coreAt, out float corePx)
        {
            coreAt = Project(core, camPos, camRot, vfovDeg, canvas, out bool front, out float depth);
            corePx = front ? Pixels(CoreRadiusM, depth, vfovDeg, canvas) : 0f;
            if (!front) return new Rect();
            var r = Rect.MinMaxRect(coreAt.x - corePx, coreAt.y - corePx, coreAt.x + corePx, coreAt.y + corePx);
            var h = Project(head, camPos, camRot, vfovDeg, canvas, out bool hFront, out float hDepth);
            if (hFront)
            {
                float hp = Pixels(radius * 0.5f, hDepth, vfovDeg, canvas);
                r = Rect.MinMaxRect(Mathf.Min(r.xMin, h.x - hp), Mathf.Min(r.yMin, h.y - hp), Mathf.Max(r.xMax, h.x + hp), Mathf.Max(r.yMax, h.y + hp));
            }
            else r.yMax = canvas.y * 2f;   // the head is behind or over the lens: the column runs off the top
            return r;
        }

        static float Overlap(Rect a, Rect b)
        {
            float w = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin), h = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            return w > 0f && h > 0f ? w * h : 0f;
        }

        static Rect Grow(Rect r, float m) => Rect.MinMaxRect(r.xMin - m, r.yMin - m, r.xMax + m, r.yMax + m);

        /// The bar's foot this frame (round 2: a free band from the live HUD rects, not two fixed slots). Order: stay where it is while that band
        /// is free of the HUD and the boss's column; go home (top) once home is free and the column clears it by ReturnMargin; else the lowest
        /// free band from LowFloor up to the middle; else the highest free band from home down to the middle; else the free band (or any band)
        /// with the least cover of the column.
        public static float Choose(float nowY, Rect column, Vector2 canvas, System.Collections.Generic.IReadOnlyList<Rect> busy, bool docked = false)
        {
            float top = TopY(canvas, docked);
            bool none = column.width <= 0f || column.height <= 0f;
            bool homeFree = !Busy(BarAt(top, canvas), busy);
            if (docked && !homeFree) { top = TopY(canvas, false); homeFree = !Busy(BarAt(top, canvas), busy); }   // review R2-M1: the co-op partner card takes the docked band; the old home clears it
            if (homeFree && (none || Overlap(Grow(BarAt(top, canvas), Mathf.Approximately(nowY, top) ? 0f : ReturnMargin), column) <= 0f)) return top;
            if (nowY >= LowFloor && nowY <= top && !Busy(BarAt(nowY, canvas), busy) && (none || Overlap(BarAt(nowY, canvas), column) <= 0f)) return nowY;
            float mid = canvas.y * 0.5f - BarH * 0.5f;
            for (float y = LowFloor; y <= mid; y += Step) { var r = BarAt(y, canvas); if (!Busy(r, busy) && (none || Overlap(r, column) <= 0f)) return y; }
            for (float y = top; y >= mid; y -= Step) { var r = BarAt(y, canvas); if (!Busy(r, busy) && (none || Overlap(r, column) <= 0f)) return y; }
            float best = top, cover = float.MaxValue; bool bestFree = false;
            for (float y = LowFloor; y <= top; y += Step)
            {
                var r = BarAt(y, canvas); bool free = !Busy(r, busy); float c = none ? 0f : Overlap(r, column);
                if ((free && !bestFree) || (free == bestFree && c < cover)) { best = y; cover = c; bestFree = free; }
            }
            return best;
        }

        // Release pass 2026-11-18 (playtester run 2, finding 7): in the far camera Choose sent the bar to the bottom band, onto the mech's feet
        // and the barrage discs the player must read. The live HUD now keeps the bar home (top) and fades it while the boss's column is
        // under it; Choose stays for its tests and a later pass.

        /// The bar's home this frame: docked near the top (or the old home when the co-op partner card takes the docked band).
        public static float Home(Vector2 canvas, System.Collections.Generic.IReadOnlyList<Rect> busy, bool docked)
        {
            float top = TopY(canvas, docked);
            if (docked && Busy(BarAt(top, canvas), busy)) top = TopY(canvas, false);
            return top;
        }

        public const float NameFloor = 0.5f;     // the boss's name never fades under this (review 2026-11-18); the beat cue never fades
        public const float FadedAlpha = 0.35f;   // the bar over the boss: the core and the head read through it
        /// The bar's alpha: faded while the boss's head-to-core column is under it, else full.
        public static float AlphaFor(Rect bar, Rect column) => column.width > 0f && column.height > 0f && Overlap(bar, column) > 0f ? FadedAlpha : 1f;

        /// WEAK POINT's centre: right of the core (left when that runs off the canvas), level with it, kept on the canvas and off the bar.
        public static Vector2 WeakAt(Vector2 coreAt, float corePx, Rect bar, Vector2 canvas)
        {
            float off = corePx + WeakGap + WeakW * 0.5f, x = coreAt.x + off;
            if (x + WeakW * 0.5f > canvas.x - 16f) x = coreAt.x - off;
            x = Mathf.Clamp(x, WeakW * 0.5f + 16f, canvas.x - WeakW * 0.5f - 16f);
            float y = Mathf.Clamp(coreAt.y, WeakH * 0.5f + 16f, canvas.y - WeakH * 0.5f - 16f);
            var r = new Rect(x - WeakW * 0.5f, y - WeakH * 0.5f, WeakW, WeakH);
            if (r.Overlaps(bar)) y = bar.center.y > canvas.y * 0.5f ? bar.yMin - WeakH * 0.5f - 8f : bar.yMax + WeakH * 0.5f + 8f;   // under a top bar, over a bottom one
            return new Vector2(x, y);
        }

        /// WEAK POINT's centre when the core is off the canvas or behind the lens: beside the bar.
        public static Vector2 WeakBesideBar(Rect bar, Vector2 canvas) =>
            new Vector2(bar.center.x + 40f, bar.center.y > canvas.y * 0.5f ? bar.yMin - WeakH * 0.5f - 8f : bar.yMax + WeakH * 0.5f + 8f);

        public static Rect WeakRect(Vector2 at) => new Rect(at.x - WeakW * 0.5f, at.y - WeakH * 0.5f, WeakW, WeakH);

        /// The boss's core and head in the world, from the sim's enemy (BossView gives the real core when it is built).
        public static void Points(Enemy e, out Vector3 core, out Vector3 head)
        {
            var fwd = new Vector3(Mathf.Sin(e.Head), 0f, Mathf.Cos(e.Head));
            core = new Vector3(e.X, e.Y + e.H * CoreFrac, e.Z) + fwd * e.R * CoreAhead;
            head = new Vector3(e.X, e.Y + e.H, e.Z);
        }
    }
}
