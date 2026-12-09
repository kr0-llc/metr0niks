using UnityEngine;

namespace Hardlight.Runtime
{
    // Keeps the shaders Hardlight finds by name in a player build. Shader.Find only sees shaders that are in the build;
    // an asset in a Resources folder that references them puts them there (Resources/HlShaderRefs.asset). Add a shader
    // here AND to Required when code asks for it by name. HardlightBuild and the EditMode test fail if the two drift.
    public class HlShaderRefs : ScriptableObject
    {
        public Shader[] shaders;

        /// Every shader name Hardlight code requests at run time through Shader.Find (or the InkPoc factories it borrows).
        public static readonly string[] Required =
        {
            "Hardlight/Kit/InkLit", "Hardlight/Kit/InkBlob", "Hardlight/Kit/InkOutline",
            "Hardlight/InkLit", "Hardlight/InkOutline", "Hardlight/Neon", "Hardlight/NeonHalo",
            "Hardlight/NetMark", "Hardlight/Netsight", "Hardlight/PodBeacon", "Hardlight/Shard", "Hardlight/InkJfa", "Hardlight/ZoneField",
            "Hardlight/StreetFog", "Hardlight/Rain", "Hardlight/Card", "Hardlight/Smoke", "Hardlight/Holo", "Hardlight/Molten", "Hardlight/Screen",
            "Hardlight/NetsightWire", "Hardlight/NetsightMark", "Hidden/Hardlight/NetsightPost", "Hardlight/JugDome",
        };

        static HlShaderRefs cached;
        static HlShaderRefs Refs => cached != null ? cached : cached = Resources.Load<HlShaderRefs>("HlShaderRefs");

        /// A Hardlight shader by its name, from the refs asset (the one thing in Resources that holds them), so nothing
        /// else needs a Resources folder; Shader.Find is the fallback for the Editor and for built-in shaders.
        public static Shader Find(string shaderName)
        {
            var r = Refs;
            if (r != null && r.shaders != null)
                foreach (var s in r.shaders) if (s != null && s.name == shaderName) return s;
            return Shader.Find(shaderName);
        }

        /// A material can be drawn: it exists and has a shader. A renderer must never be given a material whose shader is null or gone: the
        /// URP SRP Batcher dereferences it and the player (and the Editor) dies in Shader::GetShaderLabShader (Netsight crash, 2026-11-23).
        public static bool Drawable(Material m) => m != null && m.shader != null;

        /// A new material on the named shader, or null (with one warning) when the shader is not in this build: callers skip what they
        /// would have drawn with it instead of making a material from a null shader.
        public static Material NewMaterial(string shaderName, string materialName)
        {
            var sh = Find(shaderName);
            if (sh == null) { Debug.LogWarning($"[Hardlight] shader '{shaderName}' is missing: '{materialName}' is not drawn"); return null; }
            return new Material(sh) { name = materialName };
        }

        /// Names in Required that the asset in Resources does not hold (empty when the build will have them all).
        public static string[] Missing()
        {
            var refs = Refs;
            var missing = new System.Collections.Generic.List<string>();
            foreach (var n in Required)
            {
                bool found = false;
                if (refs != null && refs.shaders != null)
                    foreach (var s in refs.shaders) if (s != null && s.name == n) { found = true; break; }
                if (!found) missing.Add(n);
            }
            return missing.ToArray();
        }
    }
}
