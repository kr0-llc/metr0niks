using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hardlight.Runtime.Feel
{
    // Cyberpunk lighting round 1 (BOARD.md plan item 8, tech-artist): the night LUT, a 1024 x 32 LDR strip built in code (no texture asset,
    // no Resources), the grading LUT size of PC_RPAsset (32). Entries are HlNeonMath.LutGrade: teal shadows, magenta mids, sodium highlights,
    // canon pink, cyan and government red held by a hue-protect term. URP's LDR grading looks the strip up in sRGB, so it is a linear
    // (non-sRGB) texture holding sRGB values; ColorLookup refuses an sRGB format.
    public static class HlLut
    {
        public const int Size = 32;

        public static Texture2D Build(bool keepReadable = false)
        {
            var t = new Texture2D(Size * Size, Size, TextureFormat.RGBA32, false, true)
            { name = "hl neon lut", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[Size * Size * Size];
            float k = 1f / (Size - 1);
            for (int g = 0; g < Size; g++)
                for (int b = 0; b < Size; b++)
                    for (int r = 0; r < Size; r++)
                        px[g * Size * Size + b * Size + r] = HlNeonMath.LutGrade(new Color(r * k, g * k, b * k, 1f));   // x = r + b * 32, y = g
            t.SetPixels32(px);
            t.Apply(false, !keepReadable);
            return t;
        }
    }

    // The post-stack half of LookProfile.Neon on the raid's one Volume profile (InkVolumeFactory's runtime profile; HlRunner.InkGrade and
    // HlLook find it with FindAnyObjectByType, so a second Volume would be ambiguous). On: bloom threshold 1.1, intensity 1.25, scatter 0.68,
    // tint d8d0ff, no high-quality filtering, and a ColorLookup with the LUT at 0.5. Off: whatever bloom was there before (InkGrade's values;
    // a snapshot taken whenever the bloom is not already the neon one, so an InkGrade re-run between is handled) and no ColorLookup.
    // The Volume saturation is HlLook.ApplyProfile's (0 under neon; the ink pass desaturates instead).
    public sealed class HlNeonPost
    {
        public const float BloomThreshold = 1.1f, BloomIntensity = 1.25f, BloomScatter = 0.68f;
        public static readonly Color BloomTint = HlPalette.Hex("d8d0ff");

        struct Snap { public float Threshold, Intensity, Scatter; public Color Tint; public bool Hq; public bool OT, OI, OS, OTint, OHq; }
        Snap saved; bool hasSaved; bool addedLut;
        Texture2D lut;
        public Texture2D Lut => lut;
        public bool Applied { get; private set; }

        public static bool IsNeon(Bloom b) => b.threshold.overrideState && b.threshold.value == BloomThreshold && b.intensity.value == BloomIntensity
            && b.scatter.value == BloomScatter && b.tint.value == BloomTint && !b.highQualityFiltering.value;

        public void Apply(VolumeProfile p, bool on)
        {
            Applied = on;
            if (p == null) return;
            if (p.TryGet(out Bloom b))
            {
                if (on)
                {
                    if (!IsNeon(b))
                    {
                        saved = new Snap
                        {
                            Threshold = b.threshold.value, Intensity = b.intensity.value, Scatter = b.scatter.value, Tint = b.tint.value, Hq = b.highQualityFiltering.value,
                            OT = b.threshold.overrideState, OI = b.intensity.overrideState, OS = b.scatter.overrideState, OTint = b.tint.overrideState, OHq = b.highQualityFiltering.overrideState,
                        };
                        hasSaved = true;
                    }
                    b.threshold.Override(BloomThreshold); b.intensity.Override(BloomIntensity); b.scatter.Override(BloomScatter);
                    b.tint.Override(BloomTint); b.highQualityFiltering.Override(false);
                }
                else if (hasSaved && IsNeon(b)) Restore(b);
            }
            if (on)
            {
                if (lut == null) lut = HlLut.Build();
                if (!p.TryGet(out ColorLookup cl)) { cl = p.Add<ColorLookup>(true); addedLut = true; }
                cl.texture.Override(lut); cl.contribution.Override(HlNeonMath.LutContribution);
            }
            else RemoveLut(p);
        }

        void Restore(Bloom b)
        {
            b.threshold.value = saved.Threshold; b.threshold.overrideState = saved.OT;
            b.intensity.value = saved.Intensity; b.intensity.overrideState = saved.OI;
            b.scatter.value = saved.Scatter; b.scatter.overrideState = saved.OS;
            b.tint.value = saved.Tint; b.tint.overrideState = saved.OTint;
            b.highQualityFiltering.value = saved.Hq; b.highQualityFiltering.overrideState = saved.OHq;
        }

        void RemoveLut(VolumeProfile p)
        {
            if (!addedLut) return;
            if (p.TryGet(out ColorLookup cl)) { p.Remove<ColorLookup>(); Kill(cl); }
            addedLut = false;
        }

        /// HlLook.OnDestroy: the profile goes back to what it was (bloom, no ColorLookup) and the LUT texture is freed.
        public void Release(VolumeProfile p)
        {
            if (p != null) { Apply(p, false); }
            if (lut != null) { Kill(lut); lut = null; }
            Applied = false;
        }

        static void Kill(Object o) { if (o == null) return; if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o); }

        // ---- for EditMode tests (the test assemblies do not reference URP): a global Volume on InkVolumeFactory's profile, and a read-out
        public struct State { public float Threshold, Intensity, Scatter, Saturation, LutContribution; public Color Tint; public bool Hq, HasLut, Neon; public int LutWidth, LutHeight; }

        public static GameObject VolumeForTests(float threshold, float intensity, float scatter, Color tint)
        {
            var go = new GameObject("neon test volume"); var v = go.AddComponent<Volume>(); v.isGlobal = true;
            v.sharedProfile = Hardlight.InkKit.InkVolumeFactory.CreateProfile();
            if (v.sharedProfile.TryGet(out Bloom b)) { b.threshold.Override(threshold); b.intensity.Override(intensity); b.scatter.Override(scatter); b.tint.Override(tint); }
            return go;
        }

        public static void FreeVolumeForTests(GameObject go)
        {
            if (go == null) return;
            var v = go.GetComponent<Volume>(); var p = v != null ? v.sharedProfile : null;
            Object.DestroyImmediate(go); if (p != null) Object.DestroyImmediate(p);
        }

        public static State ReadForTests(GameObject go)
        {
            var st = new State();
            var p = go.GetComponent<Volume>().sharedProfile;
            if (p.TryGet(out Bloom b)) { st.Threshold = b.threshold.value; st.Intensity = b.intensity.value; st.Scatter = b.scatter.value; st.Tint = b.tint.value; st.Hq = b.highQualityFiltering.value; st.Neon = IsNeon(b); }
            if (p.TryGet(out ColorAdjustments ca)) st.Saturation = ca.saturation.value;
            if (p.TryGet(out ColorLookup cl)) { st.HasLut = true; st.LutContribution = cl.contribution.value; if (cl.texture.value != null) { st.LutWidth = cl.texture.value.width; st.LutHeight = cl.texture.value.height; } }
            return st;
        }

        public void ReleaseForTests(GameObject go) => Release(go.GetComponent<Volume>().sharedProfile);
    }
}
