using UnityEngine;

namespace SailOut
{
    // B-1 / J-4 view of the rocket lock: Bell-E's reticle (centre pip, range ticks, cooldown arc), the hover brackets, the lock ring on the mob
    // and the closing ring, and the grade stamp. Reads SoBellE state only; every rule lives in SoBellE and SoLockRules.
    public static class SoLockView
    {
        static Texture2D ringTex, dotTex;
        public static Texture2D RingTexture { get { Tex(); return ringTex; } }
        static GUIStyle stamp, small;
        static readonly Color Pink = new Color(1f, 0.31f, 0.6f), Cyan = new Color(0.36f, 0.95f, 1f), Amber = new Color(1f, 0.78f, 0.3f), Grey = new Color(0.7f, 0.74f, 0.82f);

        public static bool Reduced => SoDroneFx.Reduced;

        static void Tex()
        {
            if (ringTex) return;
            const int n = 256;
            ringTex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f));
                float a = Mathf.Clamp01(1.6f - Mathf.Abs(d - (n * 0.5f - 3f)) * 0.75f);   // a ~3 px line at 256, soft edge
                ringTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            ringTex.Apply();
            dotTex = SoBellE.SoftDot();
        }

        static void Init()
        {
            Tex();
            if (stamp != null) return;
            stamp = new GUIStyle(GUI.skin.label) { fontSize = 40, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, richText = false };
            small = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        }

        static void Bar(Rect r, Color c) { GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, 0, 0); }
        static void Ring(Vector2 c, float r, Color col) { GUI.color = col; GUI.DrawTexture(new Rect(c.x - r, c.y - r, r * 2f, r * 2f), ringTex); GUI.color = Color.white; }
        static void Glow(Vector2 c, float r, Color col) { GUI.color = col; GUI.DrawTexture(new Rect(c.x - r, c.y - r, r * 2f, r * 2f), dotTex); GUI.color = Color.white; }

        static void Arc(Vector2 c, float r, float frac, Color col)
        {
            int n = Mathf.RoundToInt(48 * frac);
            var m = GUI.matrix;
            for (int i = 0; i < n; i++)
            {
                GUIUtility.RotateAroundPivot(-90f + i * 360f / 48f, c);
                Bar(new Rect(c.x + r - 1f, c.y - 1.5f, 5f, 3f), col);
                GUI.matrix = m;
            }
        }

        static bool ToGui(Camera cam, Vector3 p, float s, out Vector2 g, out float depth)
        {
            var sp = cam.WorldToScreenPoint(p); depth = sp.z;
            g = new Vector2(sp.x / s, (Screen.height - sp.y) / s);
            return sp.z > 0.5f;
        }

        // r in GUI units for a world radius at a depth
        static float Px(Camera cam, float world, float depth, float s) => world / (depth * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad)) * Screen.height * 0.5f / s;

        static void Brackets(Vector2 c, float r, float arm, float th, Color col)
        {
            foreach (var sx in new[] { -1f, 1f }) foreach (var sy in new[] { -1f, 1f })
            {
                float x = c.x + sx * r, y = c.y + sy * r;
                Bar(new Rect(sx < 0 ? x : x - arm, sy < 0 ? y : y - th, arm, th), col);
                Bar(new Rect(sx < 0 ? x : x - th, sy < 0 ? y : y - arm, th, arm), col);
            }
        }

        public static void Draw(SoBellE b, float sw, float sh, float s)
        {
            Init();
            var c = new Vector2(sw * 0.5f, sh * 0.5f);
            var cam = Camera.main;
            bool hit = b.HitMarkOn;
            var cc = hit ? Pink : new Color(1f, 1f, 1f, 0.6f);
            float t = Time.unscaledTime;

            // ---- the reticle: centre pip, four range ticks (they spread as the hovered mob is further), a cooldown arc
            float gap = hit ? 11f : 8f;
            bool hov = b.Hover.Valid && !b.Locking;
            if (hov) gap = 8f + Mathf.Sin(t * 12f) * 0.8f;
            Bar(new Rect(c.x - 1.5f, c.y - 1.5f, 3f, 3f), hov ? Cyan : cc);
            Bar(new Rect(c.x - gap - 8f, c.y - 1f, 8f, 2f), cc); Bar(new Rect(c.x + gap, c.y - 1f, 8f, 2f), cc);
            Bar(new Rect(c.x - 1f, c.y - gap - 8f, 2f, 8f), cc); Bar(new Rect(c.x - 1f, c.y + gap, 2f, 8f), cc);
            for (int i = 1; i <= 2; i++)   // short minor ticks on the lower stem, like a range ladder
                Bar(new Rect(c.x - 3f, c.y + gap + 8f + i * 6f, 6f, 1f), new Color(cc.r, cc.g, cc.b, cc.a * 0.6f));
            float cdTotal = b.UsingArty ? b.ArtyCooldown : b.RocketCooldown, cdLeft = b.UsingArty ? b.ArtyLeft : b.RocketLeft;
            if (cdLeft > 0f) Arc(c, 24f, 1f - Mathf.Clamp01(cdLeft / Mathf.Max(0.01f, cdTotal)), new Color(1f, 0.31f, 0.6f, 0.85f));
            else if (!b.UsingArty) Arc(c, 24f, 1f, new Color(Cyan.r, Cyan.g, Cyan.b, 0.25f));
            if (!cam) return;

            // ---- hover brackets, lock ring, closing ring
            if (b.UsingArty) { DrawStamp(b, cam, s, sw, sh); return; }
            var mob = b.Locking ? b.LockMob : b.Hover;
            if (mob.Valid && mob.Alive && ToGui(cam, mob.Point, s, out var g, out float depth))
            {
                float rT = Mathf.Clamp(Px(cam, mob.Radius, depth, s), 26f, 240f);
                if (!b.Locking)
                {
                    Brackets(g, rT * 0.92f, rT * 0.35f, 2f, new Color(1f, 1f, 1f, 0.8f));
                    Glow(g, 7f, new Color(1f, 1f, 1f, 0.7f));
                    var tag = Mathf.RoundToInt(depth) + " m";
                    GUI.color = new Color(1f, 1f, 1f, 0.75f); GUI.Label(new Rect(g.x - 40f, g.y + rT + 4f, 80f, 20f), tag, small); GUI.color = Color.white;
                }
                else
                {
                    float lt = b.LockT, d = lt - SoLockRules.Window;
                    var grade = SoLockRules.Grade(lt);
                    bool inPerfect = grade == SoGrade.Perfect, inGood = grade == SoGrade.Good;
                    var col = inPerfect ? Cyan : inGood ? Amber : Pink;
                    float pulse = Reduced ? 1f : 0.5f + 0.5f * Mathf.Sin(t * (inPerfect ? 40f : 14f));
                    // the target ring: the line the closing ring must reach, brightest in the Perfect window
                    float w = inPerfect ? 1f : inGood ? 0.7f : 0.45f;
                    Ring(g, rT, new Color(col.r, col.g, col.b, w));
                    if (inPerfect) { Ring(g, rT * (1.04f + 0.06f * pulse), new Color(1f, 1f, 1f, 0.9f)); Glow(g, rT * 1.9f, new Color(Cyan.r, Cyan.g, Cyan.b, 0.35f + 0.25f * pulse)); }
                    else if (lt > 0.55f) Glow(g, rT * 1.5f, new Color(col.r, col.g, col.b, Mathf.Clamp01((lt - 0.55f) / 0.45f) * 0.25f));
                    // the closing ring: 3x the target at the press, on it at 1.0 s, past it and shrinking after
                    float cr = lt <= SoLockRules.Window ? Mathf.Lerp(rT * 3.2f, rT, Mathf.SmoothStep(0f, 1f, lt / SoLockRules.Window)) : rT * Mathf.Max(0.35f, 1f + d * -1.6f);
                    float a = Mathf.Clamp01(0.35f + lt * 0.8f);
                    Ring(g, cr, new Color(1f, 1f, 1f, a));
                    float snap = Reduced ? 1f : 1f + 0.7f * Mathf.Exp(-lt * 16f);   // the brackets snap in onto the mob
                    Brackets(g, rT * 0.8f * snap, rT * 0.3f, 3f, new Color(col.r, col.g, col.b, 0.95f));
                    Glow(g, 8f, new Color(col.r, col.g, col.b, 0.9f));
                }
            }
            DrawStamp(b, cam, s, sw, sh);
        }

        static void DrawStamp(SoBellE b, Camera cam, float s, float sw, float sh)
        {
            if (b.LastGrade == SoGrade.None || b.GradeT > 0.95f) return;
            float k = b.GradeT / 0.95f;
            var g = new Vector2(sw * 0.5f, sh * 0.5f - 70f);
            if (ToGui(cam, b.GradeAt, s, out var p, out _)) g = p + new Vector2(0f, -40f);
            g.y -= k * 36f;
            string word; Color col;
            switch (b.LastGrade) { case SoGrade.Perfect: word = "PERFECT"; col = Cyan; break; case SoGrade.Good: word = "GOOD"; col = Amber; break; default: word = "MISS"; col = Grey; break; }
            float pop = Reduced ? 1f : 1f + 0.6f * Mathf.Exp(-b.GradeT * 14f);
            var m = GUI.matrix;
            GUIUtility.ScaleAroundPivot(Vector2.one * pop, g);
            var r = new Rect(g.x - 200f, g.y - 30f, 400f, 60f);
            GUI.color = new Color(0f, 0f, 0f, (1f - k) * 0.7f); GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), word, stamp);
            GUI.color = new Color(col.r, col.g, col.b, 1f - k * k); GUI.Label(r, word, stamp);
            GUI.color = Color.white; GUI.matrix = m;
        }
    }
}
