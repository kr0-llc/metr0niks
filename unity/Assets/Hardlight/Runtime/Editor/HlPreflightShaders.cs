using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Hardlight.Runtime
{
    // The Editor half of the pre-itch preflight (tools/playtest/preflight.ps1). In batch mode:
    //   Unity -batchmode -quit -projectPath unity -executeMethod Hardlight.Runtime.HlPreflightShaders.Run -hlPreflightOut FILE
    // Checks, with no Play mode and no GPU work beyond the import: every shader under Assets/Hardlight compiles with no error
    // (ShaderUtil messages), every name in HlShaderRefs.Required is in Resources/HlShaderRefs.asset, and no material under
    // Assets/Hardlight points at a missing shader or the error shader. Writes FILE (text, one finding a line) and exits 1 on any.
    // Menu: Hardlight > Build > Preflight Shader Check (logs to the Console).
    public static class HlPreflightShaders
    {
        static readonly string[] Roots = { "Assets/Hardlight" };

        [MenuItem("Hardlight/Build/Preflight Shader Check")]
        public static void Menu()
        {
            var bad = Check(out int shaders, out int materials);
            Debug.Log($"HLPREFLIGHT shaders: {shaders} shaders, {materials} materials, {bad.Count} problems" + (bad.Count > 0 ? "\n" + string.Join("\n", bad) : ""));
        }

        public static void Run()
        {
            var bad = Check(out int shaders, out int materials);
            var lines = new List<string> { $"shaders={shaders} materials={materials} problems={bad.Count}" };
            lines.AddRange(bad);
            var outPath = Arg("-hlPreflightOut");
            if (outPath != null) File.WriteAllLines(outPath, lines);
            foreach (var l in lines) Debug.Log("HLPREFLIGHT " + l);
            if (Application.isBatchMode) EditorApplication.Exit(bad.Count == 0 ? 0 : 1);
        }

        public static List<string> Check(out int shaderCount, out int materialCount)
        {
            var bad = new List<string>();
            shaderCount = 0; materialCount = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Shader", Roots))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var s = AssetDatabase.LoadAssetAtPath<Shader>(path);
                if (s == null) continue;
                shaderCount++;
                if (!s.isSupported) bad.Add($"shader unsupported: {s.name} ({path})");
                foreach (var m in ShaderUtil.GetShaderMessages(s))
                    if (m.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error)
                        bad.Add($"shader error: {s.name} ({path}:{m.line}) {m.message}");
            }
            foreach (var n in HlShaderRefs.Missing()) bad.Add("missing from Resources/HlShaderRefs.asset: " + n);
            foreach (var guid in AssetDatabase.FindAssets("t:Material", Roots))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) continue;
                materialCount++;
                if (m.shader == null) bad.Add("material with no shader: " + path);
                else if (m.shader.name == "Hidden/InternalErrorShader") bad.Add("material on the error shader: " + path);
            }
            return bad;
        }

        static string Arg(string name)
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == name) return args[i + 1];
            return null;
        }
    }
}
