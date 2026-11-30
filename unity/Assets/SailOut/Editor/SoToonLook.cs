using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SailOut.EditorTools
{
    // The toon look's screen passes, from Flat Kit's own tools (kr0 2026-11-30: really leverage the pack, toon but moody):
    // an ink outline from depth and normals that fades out with distance, and Flat Kit's gradient fog, night violet near
    // the street to neon magenta haze far off, with a low cyan ground mist. Both live on SailOut's renderer as inactive
    // features named SoToon*; SoLook switches them on with the toon look. Flat Kit has no assembly of its own (it compiles
    // into URP's runtime through an assembly reference, and it is not in git), so everything here goes through reflection by type name.
    public static class SoToonLook
    {
        const string Dir = SoSceneBuilder.Root + "/Rendering";

        [MenuItem("Metr0niks/SailOut/Toon Look Passes")]
        public static string Setup()
        {
            var outline = Type.GetType("FlatKit.FlatKitOutline, Unity.RenderPipelines.Universal.Runtime");
            var fog = Type.GetType("FlatKit.FlatKitFog, Unity.RenderPipelines.Universal.Runtime");
            var outlineSet = Type.GetType("FlatKit.OutlineSettings, Unity.RenderPipelines.Universal.Runtime");
            var fogSet = Type.GetType("FlatKit.FogSettings, Unity.RenderPipelines.Universal.Runtime");
            if (outline == null || fog == null || outlineSet == null || fogSet == null) return "Flat Kit not found";
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Dir + "/SailOut-Renderer.asset");
            if (!data) return "no SailOut-Renderer";

            var os = Settings(outlineSet, "SoToon-Outline");
            Set(os, "edgeColor", new Color(0.02f, 0.01f, 0.05f, 1f));
            Set(os, "thickness", 1);
            Set(os, "resolutionInvariant", true);
            Set(os, "fadeWithDistance", true);
            Set(os, "fadeRangeStart", 40f);
            Set(os, "fadeRangeEnd", 160f);
            Set(os, "useDepth", true);
            Set(os, "minDepthThreshold", 0.02f);
            Set(os, "maxDepthThreshold", 0.2f);
            Set(os, "useNormals", true);
            Set(os, "minNormalsThreshold", 0.25f);
            Set(os, "maxNormalsThreshold", 0.6f);
            Set(os, "useColor", false);
            Set(os, "applyInSceneView", false);

            var fs = Settings(fogSet, "SoToon-Fog");
            Set(fs, "useDistance", true);
            Set(fs, "distanceGradient", Grad((0f, new Color(0.05f, 0.03f, 0.12f), 0f), (0.5f, new Color(0.16f, 0.05f, 0.26f), 0.45f), (1f, new Color(0.2f, 0.06f, 0.26f), 0.5f)));
            Set(fs, "near", 25f);
            Set(fs, "far", 420f);
            Set(fs, "distanceFogIntensity", 0.9f);
            Set(fs, "useHeight", true);
            Set(fs, "heightGradient", Grad((0f, new Color(0.08f, 0.14f, 0.26f), 0.4f), (1f, new Color(0.08f, 0.1f, 0.2f), 0f)));
            Set(fs, "low", -2f);
            Set(fs, "high", 10f);
            Set(fs, "heightFogIntensity", 0.35f);
            Set(fs, "distanceHeightBlend", 0.35f);
            Set(fs, "applyInSceneView", false);

            // fog first, outline over it so far edges stay faint (the outline fades with distance anyway)
            Feature(data, fog, "SoToonFog", fs);
            Feature(data, outline, "SoToonOutline", os);
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            return "ok: " + string.Join(", ", data.rendererFeatures.Where(f => f).Select(f => f.name + (f.isActive ? "+" : "-")));
        }

        static ScriptableObject Settings(Type t, string name)
        {
            string path = $"{Dir}/{name}.asset";
            var so = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
            if (!so) { so = ScriptableObject.CreateInstance(t); so.name = name; AssetDatabase.CreateAsset(so, path); }
            return so;
        }

        static void Feature(UniversalRendererData data, Type t, string name, ScriptableObject settings)
        {
            var f = data.rendererFeatures.FirstOrDefault(x => x && x.name == name);
            if (!f)
            {
                f = (ScriptableRendererFeature)ScriptableObject.CreateInstance(t);
                f.name = name;
                AssetDatabase.AddObjectToAsset(f, data);
                data.rendererFeatures.Add(f);
                var map = typeof(ScriptableRendererData).GetField("m_RendererFeatureMap", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (map?.GetValue(data) is System.Collections.Generic.List<long> ids)
                {
                    AssetDatabase.TryGetGUIDAndLocalFileIdentifier(f, out _, out long id);
                    ids.Add(id);
                }
            }
            t.GetField("settings")?.SetValue(f, settings);
            f.SetActive(false);
            f.Create();
            EditorUtility.SetDirty(f);
            EditorUtility.SetDirty(settings);
        }

        static void Set(object o, string field, object v)
        {
            var f = o.GetType().GetField(field);
            if (f == null) { Debug.LogWarning($"SoToonLook: no {field} on {o.GetType().Name}"); return; }
            f.SetValue(o, v);
        }

        static Gradient Grad(params (float t, Color c, float a)[] keys)
        {
            var g = new Gradient();
            g.SetKeys(keys.Select(k => new GradientColorKey(k.c, k.t)).ToArray(), keys.Select(k => new GradientAlphaKey(k.a, k.t)).ToArray());
            return g;
        }
    }
}
