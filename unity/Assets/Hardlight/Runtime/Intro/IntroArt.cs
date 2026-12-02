using System;
using UnityEngine;

namespace Hardlight.Runtime.Intro
{
    // The intro reel's one code-made shape: a soft round glow for the lights over the painted plates (ASSET-116).
    public static class IntroArt
    {
        static Sprite glow;
        /// A soft round glow (alpha falls off with the square of the radius).
        public static Sprite Glow
        {
            get
            {
                if (glow != null) return glow;
                var px = new Color32[64 * 64];
                for (int j = 0; j < 64; j++) for (int i = 0; i < 64; i++)
                {
                    float r = Mathf.Sqrt((i - 31.5f) * (i - 31.5f) + (j - 31.5f) * (j - 31.5f)) / 32f, a = Mathf.Clamp01(1f - r);
                    px[j * 64 + i] = new Color32(255, 255, 255, (byte)(255f * a * a));
                }
                var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false) { name = "intro glow", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                tex.SetPixels32(px); tex.Apply(false, false);
                return glow = Sprite.Create(tex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            }
        }
    }
}
