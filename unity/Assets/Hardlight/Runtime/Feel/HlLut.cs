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

        public static Texture2D Build(bool keepReadable = false) => Build(false, keepReadable);

        /// uc: the Undercity's night LUT (HlNeonMath.LutGradeUc).
        public static Texture2D Build(bool uc, bool keepReadable)
        {
            var t = new Texture2D(Size * Size, Size, TextureFormat.RGBA32, false, true)
            { name = uc ? "hl undercity lut" : "hl neon lut", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[Size * Size * Size];
            float k = 1f / (Size - 1);
            for (int g = 0; g < Size; g++)
                for (int b = 0; b < Size; b++)
                    for (int r = 0; r < Size; r++)
                        px[g * Size * Size + b * Size + r] = uc ? HlNeonMath.LutGradeUc(new Color(r * k, g * k, b * k, 1f)) : HlNeonMath.LutGrade(new Color(r * k, g * k, b * k, 1f));   // x = r + b * 32, y = g
            t.SetPixels32(px);
            t.Apply(false, !keepReadable);
            return t;
        }
    }

    // The post-stack half of the day-to-night look on the raid's one Volume profile (InkVolumeFactory's runtime profile; HlRunner.InkGrade and
    // HlLook find it with FindAnyObjectByType, so a second Volume would be ambiguous). Day to night (tech-artist lights review 2026-11-14, section 3c):
    // the bloom has two FIXED endpoints, the day one (InkGrade's: threshold 1.0, intensity 0.7, scatter 0.55, tint ffd1f3) and the neon one (1.1, 1.25,
    // 0.68, d8d0ff, no high-quality filtering), and HlDayNight.Blend owns the values between: nothing is snapshotted or matched by exact value,
    // so a mid-blend bloom can never be taken for "the original". The ColorLookup with the night LUT is added once (contribution 0, inactive) and only
    // its contribution and `active` follow the blend, so no post pass appears or goes mid-game. The Volume saturation is HlLook's.
    public sealed class HlNeonPost
    {
        public const float BloomThreshold = 1.1f, BloomIntensity = 1.25f, BloomScatter = 0.68f;
        public static readonly Color BloomTint = HlPalette.Hex("d8d0ff");
        /// InkGrade's bloom (HlRunner.InkGrade): the day endpoint.
        public const float DayThreshold = 1.0f, DayIntensity = 0.7f, DayScatter = 0.55f;
        public static readonly Color DayTint = new Color(1f, 0.82f, 0.95f);
        /// The LUT is switched on (the pass runs) only above this contribution.
        public const float LutActiveFrom = 0.005f;

        bool addedLut; Texture2D lut, lutUc; bool contrastSaved; float contrast0, exposure0; bool splitSaved, vigSaved; Color sh0, hi0, vig0; float bal0;
        public Texture2D Lut => lut;
        public Texture2D LutUc => lutUc;
        public bool Applied { get; private set; }

        public static bool IsNeon(Bloom b) => b.threshold.overrideState && b.threshold.value == BloomThreshold && b.intensity.value == BloomIntensity
            && b.scatter.value == BloomScatter && b.tint.value == BloomTint && !b.highQualityFiltering.value;

        /// Writes the bloom, LUT weight and saturation of a look (HlDayNight.Blend) onto the profile. bloomOn false switches the bloom off (quality low);
        /// lutOn false keeps the LUT inactive. The Volume's saturation is the caller's (HlLook): pass it in.
        public void Apply(VolumeProfile p, in HlLook.LookValues v, bool bloomOn, bool lutOn, float saturation, bool ucLook = false, bool smog = false)
        {
            Applied = v.LutWeight > LutActiveFrom && lutOn;
            if (p == null) return;
            if (p.TryGet(out Bloom b))
            {
                b.active = bloomOn;
                b.threshold.Override(v.BloomThreshold); b.intensity.Override(v.BloomIntensity); b.scatter.Override(v.BloomScatter);
                b.tint.Override(v.BloomTint); b.highQualityFiltering.Override(false);
            }
            if (p.TryGet(out ColorAdjustments ca))
            {
                ca.saturation.Override(saturation);
                // Undercity night (look swarm S3): post exposure and a contrast add on the profile's own contrast, captured once and put back by Release
                if (!contrastSaved) { contrastSaved = true; contrast0 = ca.contrast.value; exposure0 = ca.postExposure.value; }
                ca.postExposure.Override(exposure0 + v.PostExposure); ca.contrast.Override(contrast0 + v.ContrastAdd);
            }
            // the Volume's split toning shadows are violet (InkVolumeFactory 0.42, 0.40, 0.62): the Undercity night's purple ground. There they go teal-grey.
            if (p.TryGet(out SplitToning st))
            {
                if (!splitSaved) { splitSaved = true; sh0 = st.shadows.value; hi0 = st.highlights.value; bal0 = st.balance.value; }
                bool uc = v.LutKind == 1 && v.LutWeight > 0.5f;
                // the Volume's violet split toning is the violet road by day too (S3 round 8): in the Undercity the day goes neutral grey, the night teal-grey
                if (smog)   // the Foundry smog day (`look smog`, round 3): neutral split toning, so the sky is grey-teal and not violet-navy (HlDayNight.SmogShadows)
                { st.shadows.Override(HlDayNight.SmogShadows); st.highlights.Override(HlDayNight.SmogHighlights); st.balance.Override(0f); }
                else
                {
                    st.shadows.Override(uc ? new Color(0.36f, 0.47f, 0.52f) : ucLook ? new Color(0.5f, 0.5f, 0.52f) : sh0); st.highlights.Override(uc ? new Color(0.56f, 0.5f, 0.42f) : ucLook ? new Color(0.55f, 0.53f, 0.5f) : hi0); st.balance.Override(uc || ucLook ? 0f : bal0);
                }
            }
            if (p.TryGet(out Vignette vg)) { if (!vigSaved) { vigSaved = true; vig0 = vg.color.value; } vg.color.Override(v.LutKind == 1 && v.LutWeight > 0.5f ? new Color(0.02f, 0.04f, 0.06f) : ucLook ? new Color(0.05f, 0.05f, 0.06f) : vig0); }
            if (!p.TryGet(out ColorLookup cl)) { cl = p.Add<ColorLookup>(true); addedLut = true; cl.contribution.Override(0f); cl.active = false; }
            if (lut == null) lut = HlLut.Build();
            Texture2D want = lut;
            if (v.LutKind == 1) { if (lutUc == null) lutUc = HlLut.Build(true, false); want = lutUc; }
            if (cl.texture.value != want) cl.texture.Override(want);
            float w = lutOn ? v.LutWeight : 0f;
            cl.contribution.Override(w);
            cl.active = w > LutActiveFrom;
        }

        /// The two fixed endpoints in one call (the tests' and the old A/B's shape): on = the neon night, off = the day.
        public void Apply(VolumeProfile p, bool on) => Apply(p, on ? HlLook.Night : HlLook.Day, true, true, p != null && p.TryGet(out ColorAdjustments ca) ? ca.saturation.value : 0f);

        void RemoveLut(VolumeProfile p)
        {
            if (!addedLut) return;
            if (p.TryGet(out ColorLookup cl)) { p.Remove<ColorLookup>(); Kill(cl); }
            addedLut = false;
        }

        /// HlLook.OnDestroy: the profile goes back to the day bloom (InkGrade's), no ColorLookup, and the LUT texture is freed.
        public void Release(VolumeProfile p)
        {
            if (p != null)
            {
                if (splitSaved && p.TryGet(out SplitToning st0)) { st0.shadows.Override(sh0); st0.highlights.Override(hi0); st0.balance.Override(bal0); splitSaved = false; }
                if (vigSaved && p.TryGet(out Vignette vg0)) { vg0.color.Override(vig0); vigSaved = false; }
                if (contrastSaved && p.TryGet(out ColorAdjustments ca0)) { ca0.postExposure.Override(exposure0); ca0.contrast.Override(contrast0); contrastSaved = false; }
                if (p.TryGet(out Bloom b)) { b.active = true; b.threshold.Override(DayThreshold); b.intensity.Override(DayIntensity); b.scatter.Override(DayScatter); b.tint.Override(DayTint); b.highQualityFiltering.Override(false); }
                RemoveLut(p);
            }
            if (lut != null) { Kill(lut); lut = null; }
            if (lutUc != null) { Kill(lutUc); lutUc = null; }
            Applied = false;
        }

        static void Kill(Object o) { if (o == null) return; if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o); }

        // ---- for EditMode tests (the test assemblies do not reference URP): a global Volume on InkVolumeFactory's profile, and a read-out
        public struct State { public float Threshold, Intensity, Scatter, Saturation, LutContribution; public Color Tint; public bool Hq, HasLut, Neon; public int LutWidth, LutHeight; public Color SplitShadows, SplitHighlights; public float SplitBalance; }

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
            if (p.TryGet(out SplitToning sp)) { st.SplitShadows = sp.shadows.value; st.SplitHighlights = sp.highlights.value; st.SplitBalance = sp.balance.value; }
            if (p.TryGet(out ColorLookup cl) && cl.active) { st.HasLut = true; st.LutContribution = cl.contribution.value; if (cl.texture.value != null) { st.LutWidth = cl.texture.value.width; st.LutHeight = cl.texture.value.height; } }
            return st;
        }

        /// Apply on a test volume (the smog Volume rule: neutral split toning and the smog's saturation when smog is true).
        public void ApplyForTests(GameObject go, in HlLook.LookValues v, float saturation, bool smog) => Apply(go.GetComponent<Volume>().sharedProfile, v, true, true, HlDayNight.VolumeSaturation(smog, saturation), false, smog);

        public void ReleaseForTests(GameObject go) => Release(go.GetComponent<Volume>().sharedProfile);
    }
}
