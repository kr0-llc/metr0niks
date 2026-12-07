using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SailOut
{
    // The time of day of a look (SoToonProfile.TimeOfDay and the fields under it): the sun, the ambient light, the sky and the
    // post-process exposure, set on the loaded scene at run time. Nothing is written to a scene or the shared post asset: the
    // sun is found (or made, hidden) and the volume's runtime copy is used. Restore() puts every original value back, which
    // is what the Current look, the packs' lit look and leaving Play do.
    public static class SoLookWorld
    {
        static bool captured, madeSun;
        static Light sun;
        static Color sunCol; static float sunInt; static Quaternion sunRot; static bool sunOn;
        static AmbientMode aMode; static Color aSky, aEq, aGr; static float aInt;
        static Material origSky, skyClone;
        static UnityEngine.Rendering.SphericalHarmonicsL2 aProbe; static Color aLight; static float aReflInt;
        static float exp0, sat0, con0; static bool postCaptured;

        public static void Apply(SoToonProfile p, bool toon)
        {
            if (!p || !Application.isPlaying) return;
            if (SoLevelLook.Active) { RestorePost(); Forget(); return; }   // the level keeps its own sun, ambient and sky (the Foundry's night): nothing captured from another scene is written back
            if (!toon) { ApplyLit(); return; }
            if (!p.TimeOfDay) { Restore(); return; }
            Capture();
            var s = Sun(true);
            if (s)
            {
                s.enabled = true; s.color = p.SunColor; s.intensity = p.SunIntensity;
                s.transform.rotation = Quaternion.Euler(p.SunPitch, p.SunYaw, 0f);
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = p.AmbientSky * p.AmbientIntensity;
            RenderSettings.ambientEquatorColor = p.AmbientEquator * p.AmbientIntensity;
            RenderSettings.ambientGroundColor = p.AmbientGround * p.AmbientIntensity;
            var sh = Shader.Find("FlatKit/GradientSkybox");
            if (sh)
            {
                if (!skyClone) skyClone = new Material(sh) { name = "SoLook sky", hideFlags = HideFlags.DontSave };
                skyClone.SetColor("_Color2", p.SkyTop); skyClone.SetColor("_Color1", p.SkyHorizon); skyClone.SetFloat("_Exponent", p.SkyExponent);
                RenderSettings.skybox = skyClone;
            }
            Post(p.PostExposure, p.PostSaturation, p.PostContrast);
        }

        /// <summary>
        /// The packs' lit look with a fair amount of light (visual critic 2026-12-02: lit route mean 47, 28% near-black, so L was never a fair
        /// comparison): a cool night sun and a trilight ambient on top of the scene's own lamps. Toon values are untouched; Restore() undoes it.
        /// </summary>
        public static float LitSun = 1.4f, LitAmbient = 2.2f, LitExposure = 0.95f;
        public static bool LitLiftOn = true;
        public static void ApplyLit()
        {
            if (!Application.isPlaying) return;
            Restore();
            if (!LitLiftOn) return;
            Capture();
            var s = Sun(true);
            if (s)
            {
                s.enabled = true; s.color = new Color(0.78f, 0.82f, 1f); s.intensity = Mathf.Max(s.intensity, LitSun);
                s.transform.rotation = Quaternion.Euler(52f, 200f, 0f);
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.42f, 0.46f, 0.66f) * LitAmbient;
            RenderSettings.ambientEquatorColor = new Color(0.34f, 0.36f, 0.52f) * LitAmbient;
            RenderSettings.ambientGroundColor = new Color(0.22f, 0.22f, 0.34f) * LitAmbient;
            var v = Object.FindAnyObjectByType<Volume>();
            if (v && v.sharedProfile && v.profile.TryGet<ColorAdjustments>(out var ca)) Post(LitExposure, ca.saturation.value, ca.contrast.value);   // Capture() above kept the scene's own values for Restore
        }

        static void Capture()
        {
            if (captured) return;
            captured = true;
            var s = Sun(false);
            if (s) { sunCol = s.color; sunInt = s.intensity; sunRot = s.transform.rotation; sunOn = s.enabled; }
            aMode = RenderSettings.ambientMode; aSky = RenderSettings.ambientSkyColor; aEq = RenderSettings.ambientEquatorColor;
            aGr = RenderSettings.ambientGroundColor; aInt = RenderSettings.ambientIntensity;
            aProbe = RenderSettings.ambientProbe; aLight = RenderSettings.ambientLight; aReflInt = RenderSettings.reflectionIntensity;
            origSky = RenderSettings.skybox == skyClone ? origSky : RenderSettings.skybox;
        }

        static Light Sun(bool make)
        {
            if (sun) return sun;
            sun = RenderSettings.sun;
            if (!sun) foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) { sun = l; break; }
            if (!sun && make)
            {
                var go = new GameObject("SoSun") { hideFlags = HideFlags.DontSave };
                sun = go.AddComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.None; madeSun = true;
            }
            return sun;
        }

        static void Post(float exposure, float saturation, float contrast)
        {
            var v = Object.FindAnyObjectByType<Volume>();
            if (!v || !v.sharedProfile || !v.profile.TryGet<ColorAdjustments>(out var ca)) return;
            if (!postCaptured) { postCaptured = true; exp0 = ca.postExposure.value; sat0 = ca.saturation.value; con0 = ca.contrast.value; }
            ca.postExposure.value = exposure; ca.saturation.value = saturation; ca.contrast.value = contrast;
        }

        /// <summary>A new level loaded: the next Apply captures its light afresh.</summary>
        public static void Forget() { sun = null; madeSun = false; captured = false; postCaptured = false; skyClone = null; origSky = null; }

        static void RestorePost()
        {
            if (!postCaptured) return;
            var v = Object.FindAnyObjectByType<Volume>();
            if (v && v.sharedProfile && v.profile.TryGet<ColorAdjustments>(out var ca)) { ca.postExposure.value = exp0; ca.saturation.value = sat0; ca.contrast.value = con0; }
            postCaptured = false;
        }

        public static void Restore()
        {
            RestorePost();
            if (!captured) return;
            if (sun)
            {
                if (madeSun) Object.Destroy(sun.gameObject);
                else { sun.color = sunCol; sun.intensity = sunInt; sun.transform.rotation = sunRot; sun.enabled = sunOn; }
            }
            sun = null; madeSun = false;
            RenderSettings.ambientMode = aMode; RenderSettings.ambientSkyColor = aSky; RenderSettings.ambientEquatorColor = aEq;
            RenderSettings.ambientGroundColor = aGr; RenderSettings.ambientIntensity = aInt;
            RenderSettings.ambientLight = aLight; RenderSettings.reflectionIntensity = aReflInt;
            if (RenderSettings.skybox == skyClone) RenderSettings.skybox = origSky;
            RenderSettings.ambientProbe = aProbe;   // the scene's Skybox ambient is a baked probe: restore it as it was (UpdateEnvironment would rebuild it darker from the sky alone)
            if (skyClone) Object.Destroy(skyClone);
            skyClone = null; captured = false;
        }
    }
}
