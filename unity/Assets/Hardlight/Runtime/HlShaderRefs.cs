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
            "Hardlight/NetMark", "Hardlight/Netsight", "Hardlight/PodBeacon", "Hardlight/Shard",
        };

        /// Names in Required that the asset in Resources does not hold (empty when the build will have them all).
        public static string[] Missing()
        {
            var refs = Resources.Load<HlShaderRefs>("HlShaderRefs");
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
