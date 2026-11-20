using System.Collections.Generic;
using Hardlight.Runtime.Dressing;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hardlight.Runtime.Feel
{
    // Foundry kit step C (plan design/plans/2026-11-20-foundry-city-kit.md section 4 row 5; kr0, Review Desk q-foundry-kit-rain: "On for op 2
    // at night", "rain and fog must look really nice and be very performant ... the sodium lights going through look cool"). Look only; no rule.
    // The rules (pure, tested by HardlightStreetFogTests): rain shows in op 2 (the Foundry Belt raids) once the night blend is past
    // HlDayNight.RainFrom, never on quality low; `look rain on|off` overrides it anywhere (LookProfile.RainSet); other districts keep the old
    // rule (off unless `look rain on`). Fog and lamp glow show in op 2 with `look fog` on (default), never on quality low; `look fog off`
    // is the district as it was. The web keeps the same fog (it is one full-screen draw either way) and fewer, shorter-range lamp glows.
    public static class HlFogRules
    {
        /// Fog at night: optical density per metre at the street (base height), the height falloff per metre (half every 6.3 m up),
        /// metres of clear air in front of the lens (the mech stays crisp), the most the fog may cover, and the share of the scene it
        /// dims for what it adds (under 1: a sign loses less than the fog adds, so neon cuts through).
        public const float Density = 0.0065f, Falloff = 0.11f, Start = 14f, MaxOpacity = 0.78f, Extinction = 0.8f;
        /// By day the haze is this share of the night's density (op 2 starts in day; depth still reads, lighter).
        public const float DayShare = 0.3f;
        /// The fog colour is the horizon of the blend (HlDayNight.Blend(t).SkyBottom), a little darker so the street sinks into it.
        public const float FogValue = 0.9f;

        /// Lamp glow: the most lamps one glow mesh holds (spread evenly over the district when it has more), and the ranges in metres.
        public const int MaxHalos = 160, MaxHalosWeb = 64;
        public const float HaloRange = 150f, HaloRangeWeb = 90f, ConeRange = 90f, ConeRangeWeb = 55f, NearFade = 5f;
        public const float ConeTopR = 0.35f, ConeBottomR = 2.6f, HaloSize = 2.2f, HaloGain = 1.3f, ConeGain = 0.3f;
        public const int VertsPerLamp = 8, TrisPerLamp = 4;

        /// The WebGL setting (a test sets it; null follows the platform).
        public static bool? WebOverride;
        public static bool Web => WebOverride ?? Application.platform == RuntimePlatform.WebGLPlayer;

        public static bool IsFoundry(Hardlight.Sim.Raid raid) => raid != null && raid.Spec != null && raid.Spec.Profile == Hardlight.Gen.ProfileId.FoundryBelt;

        /// Rain at blend t: never on quality low; `look rain` set by hand decides anywhere; else op 2 rains past RainFrom and other districts do not.
        public static bool RainShown(float t, bool low, bool foundry, bool rainSet, bool rainSwitch)
        {
            if (low || !(t > HlDayNight.RainFrom)) return false;
            return rainSet ? rainSwitch : foundry;
        }

        /// The fog and the lamp glow: op 2 only, `look fog` on, never on quality low (low keeps the plain linear fog of today).
        public static bool FogShown(bool fogSwitch, bool low, bool foundry) => fogSwitch && !low && foundry;

        public static int HaloCap(bool web) => web ? MaxHalosWeb : MaxHalos;
        /// Lamps that get a glow: none on low, else at most the cap.
        public static int HaloCount(int lamps, bool web, bool low) => low || lamps <= 0 ? 0 : Mathf.Min(lamps, HaloCap(web));

        /// Which lamps get a glow when there are more than the cap: an even stride over the list (no region goes dark). Fills into.
        public static void PickHalos(int lamps, int cap, List<int> into)
        {
            into.Clear();
            if (lamps <= 0 || cap <= 0) return;
            if (lamps <= cap) { for (int i = 0; i < lamps; i++) into.Add(i); return; }
            for (int i = 0; i < cap; i++) into.Add((int)((long)i * lamps / cap));
        }

        public struct FogParams
        {
            public float Density, Falloff, Start, MaxOpacity, Base, Extinction;
            public Color Colour;   // sRGB
        }

        static float C(float v, float lo, float hi, float nan) => float.IsNaN(v) ? nan : v < lo ? lo : v > hi ? hi : v;
        /// Every fog value in a range the shader is safe with: density 0..0.05 per m, falloff 0.01..1 per m, start 0..80 m, opacity 0..0.95,
        /// base -50..200 m, extinction 0..1; NaN takes the default.
        public static FogParams Clamp(FogParams p)
        {
            p.Density = C(p.Density, 0f, 0.05f, Density);
            p.Falloff = C(p.Falloff, 0.01f, 1f, Falloff);
            p.Start = C(p.Start, 0f, 80f, Start);
            p.MaxOpacity = C(p.MaxOpacity, 0f, 0.95f, MaxOpacity);
            p.Base = C(p.Base, -50f, 200f, 0f);
            p.Extinction = C(p.Extinction, 0f, 1f, Extinction);
            return p;
        }

        /// The fog at blend t over a street at baseY: the day share by day rising to the full density at night, the horizon colour of the blend.
        public static FogParams At(float t, float baseY)
        {
            t = float.IsNaN(t) ? 0f : Mathf.Clamp01(t);
            var sky = HlDayNight.Blend(t).SkyBottom;
            return Clamp(new FogParams
            {
                Density = Density * Mathf.Lerp(DayShare, 1f, t), Falloff = Falloff, Start = Start, MaxOpacity = MaxOpacity, Base = baseY, Extinction = Extinction,
                Colour = new Color(sky.r * FogValue, sky.g * FogValue, sky.b * FogValue, 1f),
            });
        }
    }

    /// Owns the street fog material and pass (HlLook makes it, after HlWeather). Apply(...) from HlLook.ApplyLights writes the values;
    /// the pass is enqueued for the raid camera only while the fog shows and RenderSettings.fog is on (the Netsight turns it off).
    public sealed class HlLookFog : MonoBehaviour
    {
        HlRunner runner; HlWeather weather; Material mat; HlLookFogPass pass; bool hooked;
        public bool Shown { get; private set; }
        public HlFogRules.FogParams Params { get; private set; }
        public Material Material => mat;
        static readonly int FogA = Shader.PropertyToID("_HlFogA"), FogB = Shader.PropertyToID("_HlFogB"), FogCol = Shader.PropertyToID("_HlFogColor"),
            GlowA = Shader.PropertyToID("_HlGlowA"), GlowB = Shader.PropertyToID("_HlGlowB"), GlowC = Shader.PropertyToID("_HlGlowC"), GlowCol = Shader.PropertyToID("_HlGlowColor");

        public void Init(HlRunner r, HlWeather w)
        {
            runner = r; weather = w;
            var sh = HlShaderRefs.Find("Hardlight/StreetFog");
            if (sh != null) mat = CoreUtils.CreateEngineMaterial(sh);
            pass = new HlLookFogPass { Material = mat };
            if (Application.isPlaying && mat != null) { RenderPipelineManager.beginCameraRendering += Enqueue; hooked = true; }
        }

        /// The look at blend t: shown (HlFogRules.FogShown), the lamps' level (HlWeather.LampLevel) and whether it rains (flecks in the cones).
        public void Apply(float t, bool shown, float lampLevel, bool rain)
        {
            Shown = shown && mat != null;
            var p = HlFogRules.At(t, weather != null ? weather.StreetY : 0f);
            Params = p;
            if (mat == null) return;
            bool web = HlFogRules.Web;
            var fc = p.Colour.linear;
            mat.SetVector(FogA, new Vector4(p.Density, p.Falloff, p.Start, p.MaxOpacity));
            mat.SetVector(FogB, new Vector4(p.Base, p.Extinction, 0f, 0f));
            mat.SetColor(FogCol, fc);
            mat.SetVector(GlowA, new Vector4(Mathf.Clamp01(lampLevel), web ? HlFogRules.HaloRangeWeb : HlFogRules.HaloRange, web ? HlFogRules.ConeRangeWeb : HlFogRules.ConeRange, HlFogRules.NearFade));
            mat.SetVector(GlowB, new Vector4(HlWeather.LampHeight + 0.4f, HlFogRules.ConeTopR, HlFogRules.ConeBottomR, rain ? 1f : 0f));
            mat.SetVector(GlowC, new Vector4(HlFogRules.HaloSize, HlFogRules.HaloGain, HlFogRules.ConeGain, 0f));
            mat.SetColor(GlowCol, HlWeather.Sodium.linear);
            pass.GlowOn = lampLevel > 0.001f;
        }

        void Enqueue(ScriptableRenderContext ctx, Camera cam)
        {
            if (!Shown || !RenderSettings.fog || cam == null || cam.cameraType != CameraType.Game) return;
            if (runner != null && runner.Cam != null && cam != runner.Cam) return;
            pass.Glow = weather != null ? weather.GlowMesh : null;
            float y = weather != null ? weather.StreetY : 0f;   // the lamps may be built after the last Apply (a new raid): follow the street
            if (y != Params.Base) { var p = Params; p.Base = HlFogRules.Clamp(new HlFogRules.FogParams { Base = y, Density = p.Density, Falloff = p.Falloff, Start = p.Start, MaxOpacity = p.MaxOpacity, Extinction = p.Extinction }).Base; Params = p; mat.SetVector(FogB, new Vector4(p.Base, p.Extinction, 0f, 0f)); }
            cam.GetUniversalAdditionalCameraData().scriptableRenderer?.EnqueuePass(pass);
        }

        void OnDestroy()
        {
            if (hooked) RenderPipelineManager.beginCameraRendering -= Enqueue;
            hooked = false;
            if (mat != null) CoreUtils.Destroy(mat);
        }
    }
}
