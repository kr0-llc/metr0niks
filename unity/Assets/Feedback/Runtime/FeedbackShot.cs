using System;
using UnityEngine;

namespace Metr0niks.Feedback
{
    // The screenshot of a report: the frame as shown (grabbed at the end of the frame, before the modal draws), the scene's camera drawn
    // into a texture when the back buffer reads blank (WebGL), at most MaxWidth wide, scaled on the CPU on the stored bytes (the GPU blit
    // Hardlight once used encoded the colours twice and washed large shots out, feedback V1), and pen marks stamped into the pixels.
    // The size, flat check, downscale and stamp are pure functions on arrays. Sent as JPEG (kr0 2026-12-07: PNG shots ran over the Firestore
    // cap and were shrunk twice to 627 px, blurry on the Review Desk); a shot over the cap drops JPEG quality before it drops pixels.
    public static class FeedbackShot
    {
        public const int MaxWidth = 1280, JpegQuality = 90;
        static readonly int[] ShrinkQualities = { 80, 70, 60 };

        /// The picture as base64 JPEG at JpegQuality (null when it cannot be encoded).
        public static string Encode(Texture2D t)
        {
            if (t == null) return null;
            try { return Convert.ToBase64String(ImageConversion.EncodeToJPG(t, JpegQuality)); } catch (Exception) { return null; }
        }

        /// The size to send a w x h screenshot at: unchanged up to MaxWidth wide, else MaxWidth keeping the aspect.
        public static void Fit(int w, int h, out int outW, out int outH)
        {
            if (w <= MaxWidth || w <= 0) { outW = w; outH = h; return; }
            outW = MaxWidth; outH = Math.Max(1, (int)Math.Round(h * (double)MaxWidth / w));
        }

        /// A box-filter downscale of tightly packed RGBA bytes (row 0 first), done on the bytes as stored.
        public static byte[] Downscale(byte[] src, int w, int h, int outW, int outH)
        {
            if (src == null || w <= 0 || h <= 0 || outW <= 0 || outH <= 0 || src.Length < w * h * 4) return null;
            var dst = new byte[outW * outH * 4];
            for (int y = 0; y < outH; y++)
            {
                int y0 = (int)((long)y * h / outH), y1 = Math.Max(y0 + 1, (int)((long)(y + 1) * h / outH));
                for (int x = 0; x < outW; x++)
                {
                    int x0 = (int)((long)x * w / outW), x1 = Math.Max(x0 + 1, (int)((long)(x + 1) * w / outW));
                    int r = 0, g = 0, b = 0, a = 0, n = 0;
                    for (int sy = y0; sy < y1; sy++)
                    {
                        int row = sy * w * 4;
                        for (int sx = x0; sx < x1; sx++) { int i = row + sx * 4; r += src[i]; g += src[i + 1]; b += src[i + 2]; a += src[i + 3]; n++; }
                    }
                    int o = (y * outW + x) * 4;
                    dst[o] = (byte)((r + n / 2) / n); dst[o + 1] = (byte)((g + n / 2) / n); dst[o + 2] = (byte)((b + n / 2) / n); dst[o + 3] = (byte)((a + n / 2) / n);
                }
            }
            return dst;
        }

        /// Every sample within 2 levels of the first: a blank picture, no screenshot.
        public static bool Flat(Color32[] px)
        {
            if (px == null || px.Length == 0) return true;
            var a = px[0];
            foreach (var p in px) if (Math.Abs(p.r - a.r) > 2 || Math.Abs(p.g - a.g) > 2 || Math.Abs(p.b - a.b) > 2) return false;
            return true;
        }

        /// 25 samples of a texture on a 5 x 5 grid; an unreadable texture is trusted.
        public static bool Flat(Texture2D t)
        {
            if (t == null || t.width <= 0 || t.height <= 0) return true;
            try
            {
                var px = new Color32[25];
                for (int j = 0, i = 0; j < 5; j++) for (int k = 0; k < 5; k++, i++) px[i] = t.GetPixel((int)((k + 0.5f) / 5f * t.width), (int)((j + 0.5f) / 5f * t.height));
                return Flat(px);
            }
            catch (Exception) { return false; }
        }

        /// The pen's radius in pixels for a picture this wide.
        public static int PenRadius(int width) => Math.Max(3, width / 220);

        /// A round brush stamped along the stroke (x0,y0) to (x1,y1) in pixels (row 0 at the bottom, as Texture2D stores them), clipped to the
        /// picture. True when a pixel changed colour.
        public static bool Stamp(Color32[] buf, int w, int h, float x0, float y0, float x1, float y1, int radius, Color32 ink)
        {
            if (buf == null || w <= 0 || h <= 0 || buf.Length < w * h) return false;
            int rad = Math.Max(1, radius); bool hit = false;
            float dx = x1 - x0, dy = y1 - y0;
            int steps = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(dx * dx + dy * dy) / (rad * 0.5)));
            for (int s = 0; s <= steps; s++)
            {
                float cx = x0 + dx * s / steps, cy = y0 + dy * s / steps;
                for (int y = -rad; y <= rad; y++)
                    for (int x = -rad; x <= rad; x++)
                    {
                        if (x * x + y * y > rad * rad) continue;
                        int ix = (int)cx + x, iy = (int)cy + y;
                        if (ix < 0 || iy < 0 || ix >= w || iy >= h) continue;
                        int i = iy * w + ix; var c = buf[i];
                        if (c.r != ink.r || c.g != ink.g || c.b != ink.b || c.a != ink.a) { buf[i] = ink; hit = true; }
                    }
            }
            return hit;
        }

        // ---- engine side

        /// The frame as shown; call after WaitForEndOfFrame. A blank read falls back to the scene's camera. Null when there is nothing.
        public static Texture2D Capture()
        {
            Texture2D tex = null;
            try { tex = ScreenCapture.CaptureScreenshotAsTexture(); } catch (Exception) { tex = null; }
            if (tex == null || Flat(tex)) { if (tex != null) UnityEngine.Object.Destroy(tex); tex = CameraShot(FeedbackSource.CameraNow ?? Camera.main); }
            return Opaque(tex);
        }

        /// Every pixel's alpha to 255 (pure, in place). The Editor's back buffer can carry the frame's alpha (the HUD's), and a PNG with alpha shows
        /// washed out pink over a light page (kr0 playtest 2026-12-02: two First Light reports at about 22 percent alpha).
        public static void Opaque(Color32[] px)
        {
            if (px == null) return;
            for (int i = 0; i < px.Length; i++) px[i].a = 255;
        }

        /// The picture with its alpha forced to 255 (the same texture; a texture that cannot be read back is returned as it is).
        public static Texture2D Opaque(Texture2D t)
        {
            if (t == null) return null;
            try { var px = t.GetPixels32(); Opaque(px); t.SetPixels32(px); t.Apply(false); }
            catch (Exception) { }
            return t;
        }

        /// A camera drawn into a texture at screen size: no UI, but the world the player saw.
        public static Texture2D CameraShot(Camera cam)
        {
            if (cam == null || Screen.width <= 0 || Screen.height <= 0) return null;
            int w = Screen.width, h = Screen.height;
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32); var prevTarget = cam.targetTexture; var prev = RenderTexture.active;
            try
            {
                var req = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = rt };
                if (UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(cam, req)) UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam, req);
                else { cam.targetTexture = rt; cam.Render(); }
                RenderTexture.active = rt;
                var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
                t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
                return t;
            }
            catch (Exception e) { Debug.LogWarning("[Feedback] camera shot failed: " + e.Message); return null; }
            finally { cam.targetTexture = prevTarget; RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt); }
        }

        /// The picture as RGBA32, at most MaxWidth wide (the input is destroyed when a new texture is made).
        public static Texture2D Fit(Texture2D tex)
        {
            if (tex == null) return null;
            Fit(tex.width, tex.height, out int w, out int h);
            try
            {
                if (tex.format != TextureFormat.RGBA32)
                {
                    var c = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false);
                    c.SetPixels32(tex.GetPixels32()); c.Apply(false); Kill(tex); tex = c;
                }
                if (w == tex.width && h == tex.height) return tex;
                var bytes = Downscale(Bytes(tex), tex.width, tex.height, w, h);
                if (bytes == null) return tex;
                var small = new Texture2D(w, h, TextureFormat.RGBA32, false);
                small.LoadRawTextureData(bytes); small.Apply(false);
                Kill(tex); return small;
            }
            catch (Exception) { return tex; }
        }

        /// A base64 shot (JPEG or PNG) brought under maxLen characters: first at full size with lower JPEG quality, then smaller (0.85 a step) at
        /// quality 70; null when it cannot be (FeedbackFirestore uses it).
        public static string ShrinkShot(string b64, int maxLen)
        {
            Texture2D t = null;
            try
            {
                t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!ImageConversion.LoadImage(t, Convert.FromBase64String(b64))) return null;
                foreach (int q in ShrinkQualities)
                {
                    string o = Convert.ToBase64String(ImageConversion.EncodeToJPG(t, q));
                    if (o.Length <= maxLen) return o;
                }
                int w = t.width, h = t.height;
                for (int n = 0; n < 6; n++)
                {
                    w = Math.Max(1, (int)(w * 0.85)); h = Math.Max(1, (int)(h * 0.85));
                    var bytes = Downscale(Bytes(t), t.width, t.height, w, h);
                    if (bytes == null) return null;
                    var s = new Texture2D(w, h, TextureFormat.RGBA32, false);
                    s.LoadRawTextureData(bytes); s.Apply(false);
                    string o = Convert.ToBase64String(ImageConversion.EncodeToJPG(s, 70));
                    UnityEngine.Object.DestroyImmediate(s);
                    if (o.Length <= maxLen) return o;
                }
                return null;
            }
            catch (Exception) { return null; }
            finally { if (t != null) UnityEngine.Object.DestroyImmediate(t); }
        }

        /// The texture's pixels as tightly packed RGBA bytes whatever its stored format (a PNG without alpha loads as RGB24 and the Editor's
        /// back buffer as ARGB32; GetRawTextureData read them as RGBA: kr0 2026-12-02, the channels rotated and the shot washed out pink).
        public static byte[] Bytes(Texture2D t)
        {
            var px = t.GetPixels32(); var b = new byte[px.Length * 4];
            for (int i = 0; i < px.Length; i++) { b[i * 4] = px[i].r; b[i * 4 + 1] = px[i].g; b[i * 4 + 2] = px[i].b; b[i * 4 + 3] = px[i].a; }
            return b;
        }

        static void Kill(UnityEngine.Object o) { if (o == null) return; if (Application.isPlaying) UnityEngine.Object.Destroy(o); else UnityEngine.Object.DestroyImmediate(o); }
    }
}
