using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Runtime.Ui
{
    // Where the boss bar and the WEAK POINT banner sit (ship check QA-1, GDD-D105: the chest core window is the main damage route, so the
    // core must never be under the UI). Canvas pixels with the origin bottom left (1920 x 1080 at 16:9, HlHud's CanvasScaler). The bar
    // docks top centre under the wave line; while the Juggernaut's head-to-core column projects onto that band it moves to the bottom band
    // (above the TAB NETSIGHT hint), and comes back once the column is clear of the top band by ReturnMargin. WEAK POINT floats beside the
    // core, never on it. Pure: HlHud feeds it the camera and the core; a test feeds it a chase camera.
    public static class BossBarPlace
    {
        public enum Slot : byte { Top, Bottom }
        public const float BarW = 820f, BarH = 74f, TopFromTop = 222f, BottomY = 152f;   // the bottom band clears the R and Q chips (HandY 58 + 118 x 0.72)
        public const float ReturnMargin = 80f;                   // px the column must clear the top band by before the bar goes back up
        public const float WeakW = 340f, WeakH = 72f, WeakGap = 36f;
        public const float CoreFrac = 0.77f, CoreAhead = 0.67f;  // the chest core: 0.77 of the boss's height, 0.67 radii ahead (BossView's Tripo core, measured)
        public const float CoreRadiusM = 2.6f;                   // the core window plus its vents, in metres, as the player aims at it

        public static Rect Bar(Slot s, Vector2 canvas) => s == Slot.Top
            ? new Rect(canvas.x * 0.5f - BarW * 0.5f, canvas.y - TopFromTop - BarH, BarW, BarH)
            : new Rect(canvas.x * 0.5f - BarW * 0.5f, BottomY, BarW, BarH);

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

        /// The slot for the bar this frame, from the slot it is in and the column to keep clear of.
        public static Slot Choose(Slot now, Rect column, Vector2 canvas)
        {
            if (column.width <= 0f || column.height <= 0f) return Slot.Top;
            float top = Overlap(Bar(Slot.Top, canvas), column), bottom = Overlap(Bar(Slot.Bottom, canvas), column);
            if (now == Slot.Bottom && Overlap(Grow(Bar(Slot.Top, canvas), ReturnMargin), column) <= 0f) return Slot.Top;
            if (now == Slot.Top && top <= 0f) return Slot.Top;
            if (bottom <= 0f) return Slot.Bottom;
            if (top <= 0f) return Slot.Top;
            return top <= bottom ? Slot.Top : Slot.Bottom;   // the boss fills the screen: the smaller cover
        }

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

        /// WEAK POINT's centre when the core is off the canvas or behind the lens: beside the bar, as before.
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
