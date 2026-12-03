using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Hardlight.Runtime.Dressing
{
    /// One setting of the Flat Kit screen-space outline (its OutlineSettings fields).
    public struct OutlineVariant
    {
        public Color Edge; public int Thickness; public bool Depth, Normals, Color;
        public float DepthMin, DepthMax, NormalsMin, NormalsMax, ColorMin, ColorMax;
    }

    /// The Flat Kit pack's screen-space Outline renderer feature (FlatKit.FlatKitOutline) on the active URP renderer while the look is Flat Kit
    /// (kr0 2026-12-02: more outline). No compile-time reference: the feature and settings types are found by name, the settings are filled by
    /// reflection, and the feature is added to the live renderer's feature list (never to the renderer asset, so nothing is saved to the project).
    /// Without the pack, Available is false and every call is a no-op. View only.
    public static class HlFlatKitOutline
    {
        const string TempDir = "Assets/FlatKit/_HlTemp", TempAsset = TempDir + "/HlOutlineSettings.asset";
        const string FeatureType = "FlatKit.FlatKitOutline", SettingsType = "FlatKit.OutlineSettings", ShaderName = "Hidden/FlatKit/OutlineWrap";
        static Type featureType, settingsType; static bool looked;
        static ScriptableRendererFeature feature; static ScriptableObject settings; static ScriptableRenderer owner;
        static OutlineVariant current = Preset(FlatKitStyle.CleanInk);

        public static bool Available
        {
            get
            {
                if (!looked)
                {
                    looked = true;
                    foreach (var a in AppDomain.CurrentDomain.GetAssemblies())   // once, at the first look; the loaded set is fixed by then
                    {
                        featureType ??= a.GetType(FeatureType, false); settingsType ??= a.GetType(SettingsType, false);
                        if (featureType != null && settingsType != null) break;
                    }
                }
                return featureType != null && settingsType != null && typeof(ScriptableRendererFeature).IsAssignableFrom(featureType);
            }
        }

        /// True while the feature sits on a live renderer.
        public static bool Active => feature != null && owner != null;

        /// The screen-space outline of a style (colour, thickness, thresholds): the four Flat Kit looks.
        public static OutlineVariant Preset(FlatKitStyle s)
        {
            var ink = new Color(0.05f, 0.04f, 0.09f);
            // depth and normals only (colour edges speckle on windows and panels); high normal threshold so small kit detail draws no line
            switch (s)
            {
                case FlatKitStyle.Bold: return new OutlineVariant { Edge = new Color(0.04f, 0.03f, 0.07f), Thickness = 2, Depth = true, Normals = true, Color = true, DepthMin = 0.3f, DepthMax = 1.0f, NormalsMin = 0.8f, NormalsMax = 1f, ColorMin = 0.5f, ColorMax = 0.9f };
                case FlatKitStyle.Comic: return new OutlineVariant { Edge = new Color(0.1f, 0.08f, 0.3f), Thickness = 1, Depth = true, Normals = true, DepthMin = 0.3f, DepthMax = 1.0f, NormalsMin = 0.8f, NormalsMax = 1f, ColorMin = 0.5f, ColorMax = 0.9f };
                default: return new OutlineVariant { Edge = ink, Thickness = 1, Depth = true, Normals = true, DepthMin = 0.3f, DepthMax = 1.0f, NormalsMin = 0.8f, NormalsMax = 1f, ColorMin = 0.5f, ColorMax = 0.9f };
            }
        }

        /// Makes the outline show this variant (and remembers it for when the feature is added).
        public static void Apply(OutlineVariant v)
        {
            current = v;
            if (feature == null || settings == null) return;
            Fill(v);
            try { feature.Create(); } catch (Exception e) { Debug.LogWarning("Flat Kit outline: " + e.Message); }
        }

        /// Adds the feature to the renderer of the main camera (on) or takes it off (off); safe to call every few frames.
        public static void Sync(bool on)
        {
            if (!on || !Available) { Remove(); return; }
            var r = FindRenderer();
            if (r == null) return;
            var list = FeatureList(r);
            if (list == null) return;
            if (feature != null && owner == r && list.Contains(feature)) return;
            Remove();
            try
            {
                settings = ScriptableObject.CreateInstance(settingsType); settings.name = "HlFlatKitOutline";
#if UNITY_EDITOR
                // The pack's Create adds its effect material as a sub-asset of the settings and logs an error when the settings are not an asset:
                // keep a throwaway asset under the (gitignored) pack folder while the feature lives.
                if (!UnityEditor.AssetDatabase.IsValidFolder(TempDir)) UnityEditor.AssetDatabase.CreateFolder("Assets/FlatKit", "_HlTemp");
                UnityEditor.AssetDatabase.DeleteAsset(TempAsset); UnityEditor.AssetDatabase.CreateAsset(settings, TempAsset);
#else
                var sh = Shader.Find(ShaderName);
                if (sh != null) Set(settings, "effectMaterial", new Material(sh) { name = "Flat Kit outline" });   // a player build has no sub-asset step: it needs this material
#endif
                Set(settings, "applyInSceneView", false);
                feature = (ScriptableRendererFeature)ScriptableObject.CreateInstance(featureType); feature.name = "HlFlatKitOutline";
                Set(feature, "settings", settings);
                Fill(current);
                feature.Create(); feature.SetActive(true);
                list.Add(feature); owner = r;
            }
            catch (Exception e) { Debug.LogWarning("Flat Kit outline not added: " + e.Message); Remove(); }
        }

        static void Remove()
        {
            if (feature != null)
            {
                var list = owner != null ? FeatureList(owner) : null; list?.Remove(feature);
                try { feature.SetActive(false); feature.Dispose(); } catch { }
                UnityEngine.Object.Destroy(feature);
            }
            if (settings != null)
            {
#if UNITY_EDITOR
                UnityEditor.AssetDatabase.DeleteAsset(TempAsset);
#else
                var m = Get<Material>(settings, "effectMaterial"); if (m != null) UnityEngine.Object.Destroy(m);
                UnityEngine.Object.Destroy(settings);
#endif
            }
            feature = null; settings = null; owner = null;
        }

        static ScriptableRenderer FindRenderer()
        {
            var cams = Camera.allCameras;
            Camera best = Camera.main;
            if (best == null) foreach (var c in cams) if (c.targetTexture == null && c.enabled) { best = c; break; }
            if (best == null && cams.Length > 0) best = cams[0];
            if (best == null) return null;
            var d = best.GetUniversalAdditionalCameraData();
            return d != null ? d.scriptableRenderer : null;
        }

        static List<ScriptableRendererFeature> FeatureList(ScriptableRenderer r)
        {
            const BindingFlags F = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            for (var t = r.GetType(); t != null; t = t.BaseType)
            {
                var p = t.GetProperty("rendererFeatures", F | BindingFlags.DeclaredOnly); if (p != null) return p.GetValue(r) as List<ScriptableRendererFeature>;
                var f = t.GetField("m_RendererFeatures", F | BindingFlags.DeclaredOnly) ?? t.GetField("rendererFeatures", F | BindingFlags.DeclaredOnly);
                if (f != null) return f.GetValue(r) as List<ScriptableRendererFeature>;
            }
            return null;
        }

        static void Fill(OutlineVariant v)
        {
            Set(settings, "edgeColor", v.Edge); Set(settings, "thickness", v.Thickness);
            Set(settings, "useDepth", v.Depth); Set(settings, "minDepthThreshold", v.DepthMin); Set(settings, "maxDepthThreshold", v.DepthMax);
            Set(settings, "useNormals", v.Normals); Set(settings, "minNormalsThreshold", v.NormalsMin); Set(settings, "maxNormalsThreshold", v.NormalsMax);
            Set(settings, "useColor", v.Color); Set(settings, "minColorThreshold", v.ColorMin); Set(settings, "maxColorThreshold", v.ColorMax);
            // grazing ground far away has big depth steps per pixel (the dark void): fade the lines out with distance
            Set(settings, "fadeWithDistance", true); Set(settings, "fadeRangeStart", 90f); Set(settings, "fadeRangeEnd", 170f);
            Set(settings, "renderEvent", RenderPassEvent.BeforeRenderingPostProcessing);
        }

        static void Set(object o, string field, object value)
        {
            var f = o.GetType().GetField(field, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (f != null) f.SetValue(o, value);
        }

        static T Get<T>(object o, string field) where T : class
        {
            var f = o.GetType().GetField(field, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            return f?.GetValue(o) as T;
        }
    }
}
