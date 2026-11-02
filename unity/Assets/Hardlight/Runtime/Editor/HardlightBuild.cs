using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Hardlight.Runtime
{
    // Batch builds of Hardlight Raid for testers. tools/playtest/build.ps1 -Game hardlight calls
    //   Unity -batchmode -quit -projectPath unity -executeMethod Hardlight.Runtime.HardlightBuild.Windows -buildOutput DIR -hlBuildId ID
    // The build id (date.commit) is written to Resources/HlBuild.txt for the build and removed afterwards, so two copies
    // of one build match and a different build is turned away at the door (Hardlight.Netplay.HlBuild). Player settings are
    // put back after the build, so ProjectSettings.asset stays unchanged.
    public static class HardlightBuild
    {
        const string Scene = "Assets/Scenes/HardlightRaid.unity", IdPath = "Assets/Hardlight/Resources/HlBuild.txt";

        /// Build Settings hold exactly one scene, HardlightRaid, first. The Editor's list is written here (never by hand in
        /// ProjectSettings), and a build always starts from it. Menu: Hardlight > Build > Set Build Scenes.
        [MenuItem("Hardlight/Build/Set Build Scenes")]
        public static void SetBuildScenes()
        {
            var scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
            var cur = EditorBuildSettings.scenes;
            if (cur.Length == 1 && cur[0].path == Scene && cur[0].enabled) return;
            EditorBuildSettings.scenes = scenes;
        }

        public static void Windows() => Build(BuildTarget.StandaloneWindows64, "Builds/Hardlight-Win64", "Metr0niks-Hardlight.exe");
        public static void WebGL() => Build(BuildTarget.WebGL, "Builds/Hardlight-WebGL", "");

        static void Build(BuildTarget target, string defaultDir, string exe)
        {
            SetBuildScenes();
            var dir = Arg("-buildOutput") ?? defaultDir;
            var id = Arg("-hlBuildId") ?? DateTime.Now.ToString("yyyy-MM-dd") + ".local";
            var product = PlayerSettings.productName; var company = PlayerSettings.companyName; var fullscreen = PlayerSettings.fullScreenMode;
            var resizable = PlayerSettings.resizableWindow; var w = PlayerSettings.defaultScreenWidth; var h = PlayerSettings.defaultScreenHeight;
            var background = PlayerSettings.runInBackground; var compression = PlayerSettings.WebGL.compressionFormat; var fallback = PlayerSettings.WebGL.decompressionFallback;
            bool ok = false;
            var compressed = new System.Collections.Generic.List<string>();
            var missingShaders = HlShaderRefs.Missing();
            if (missingShaders.Length > 0)
            {
                Debug.LogError("HLBUILD shaders missing from Resources/HlShaderRefs.asset: " + string.Join(", ", missingShaders));
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }
            try
            {
                CompressMeshTextures(compressed);
                File.WriteAllText(IdPath, id); AssetDatabase.ImportAsset(IdPath);
                PlayerSettings.productName = "Metr0niks Hardlight Raid"; PlayerSettings.companyName = "kr0";
                PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.resizableWindow = true;
                PlayerSettings.defaultScreenWidth = 1280; PlayerSettings.defaultScreenHeight = 720;
                PlayerSettings.runInBackground = true;       // a copy that is not focused must keep stepping (two copies on one PC)
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip; PlayerSettings.WebGL.decompressionFallback = true;
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { Scene }, locationPathName = string.IsNullOrEmpty(exe) ? dir : Path.Combine(dir, exe),
                    target = target, options = BuildOptions.None,
                });
                var s = report.summary;
                Debug.Log($"HLBUILD {target}: {s.result}, {s.totalSize / (1024 * 1024)} MB, {s.totalErrors} errors, {s.totalTime.TotalSeconds:F0} s, id {id} -> {dir}");
                ok = s.result == BuildResult.Succeeded;
                LogBreakdown(report);
            }
            finally
            {
                PlayerSettings.productName = product; PlayerSettings.companyName = company; PlayerSettings.fullScreenMode = fullscreen;
                PlayerSettings.resizableWindow = resizable; PlayerSettings.defaultScreenWidth = w; PlayerSettings.defaultScreenHeight = h;
                PlayerSettings.runInBackground = background; PlayerSettings.WebGL.compressionFormat = compression; PlayerSettings.WebGL.decompressionFallback = fallback;
                if (File.Exists(IdPath)) { AssetDatabase.DeleteAsset(IdPath); }
                foreach (var p in compressed) AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate);   // back to the source texture state
                AssetDatabase.SaveAssets();
            }
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        // The Tripo meshes carry one 4096 px texture each, imported uncompressed (RGBA32, 64 MB apiece). For the player they ship
        // block-compressed (BC7, 16 MB, same resolution): the sub-asset textures are compressed in memory before BuildPlayer and the
        // models are reimported afterwards, so the Editor and the source assets are untouched.
        static void CompressMeshTextures(System.Collections.Generic.List<string> touched)
        {
            long before = 0, after = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:GameObject", new[] { "Assets/Hardlight/Resources/Meshes" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid); bool any = false;
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (!(o is Texture2D t) || t.format != TextureFormat.RGBA32 && t.format != TextureFormat.RGB24) continue;
                    before += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t);
                    EditorUtility.CompressTexture(t, TextureFormat.BC7, TextureCompressionQuality.Normal);
                    after += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t); any = true;
                }
                if (any) touched.Add(path);
            }
            Debug.Log($"HLBUILD mesh textures compressed: {touched.Count} models, {before / (1024 * 1024)} MB -> {after / (1024 * 1024)} MB");
        }

        // Where the bytes go: the size by asset type and the 25 biggest assets, so a size budget can be read from the log.
        static void LogBreakdown(BuildReport report)
        {
            var byType = new System.Collections.Generic.Dictionary<string, ulong>();
            var all = new System.Collections.Generic.List<(ulong size, string path)>();
            foreach (var f in report.GetFiles())
            {
                string key = f.role;
                byType[key] = (byType.TryGetValue(key, out var v) ? v : 0) + f.size;
            }
            foreach (var p in report.packedAssets)
                foreach (var a in p.contents) all.Add((a.packedSize, a.sourceAssetPath));
            all.Sort((x, y) => y.size.CompareTo(x.size));
            var sb = new System.Text.StringBuilder("HLBUILD size by file role:");
            foreach (var kv in byType) sb.Append($" {kv.Key}={kv.Value / (1024 * 1024)}MB;");
            Debug.Log(sb.ToString());
            var perType = new System.Collections.Generic.Dictionary<string, ulong>();
            foreach (var (size, path) in all)
            {
                string t = Path.GetExtension(path).ToLowerInvariant(); if (t.Length == 0) t = "(built-in)";
                perType[t] = (perType.TryGetValue(t, out var v) ? v : 0) + size;
            }
            var types = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, ulong>>(perType);
            types.Sort((x, y) => y.Value.CompareTo(x.Value));
            sb.Clear(); sb.Append("HLBUILD packed assets by extension:");
            for (int i = 0; i < types.Count && i < 12; i++) sb.Append($" {types[i].Key}={types[i].Value / (1024 * 1024)}MB;");
            Debug.Log(sb.ToString());
            for (int i = 0; i < all.Count && i < 25; i++) Debug.Log($"HLBUILD top {i + 1}: {all[i].size / 1024} KB {all[i].path}");
        }

        static string Arg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == name) return args[i + 1];
            return null;
        }
    }
}
