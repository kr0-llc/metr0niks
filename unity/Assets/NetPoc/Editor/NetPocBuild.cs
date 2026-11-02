using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace NetPoc.EditorTools
{
    /// Batch-mode builds of the net POC for testers who don't have the Editor. Called by tools/playtest/build.ps1:
    /// `Unity -batchmode -quit -projectPath unity -executeMethod NetPoc.EditorTools.NetPocBuild.Windows -buildOutput DIR`.
    /// Player settings are set for the build and put back afterwards, so ProjectSettings.asset stays unchanged.
    public static class NetPocBuild
    {
        public static void Windows() => Build(BuildTarget.StandaloneWindows64, "Builds/NetPoc-Win64", "Metr0niks-NetPoc.exe");

        public static void WebGL() => Build(BuildTarget.WebGL, "Builds/NetPoc-WebGL", "");

        static void Build(BuildTarget target, string defaultDir, string exe)
        {
            var dir = Arg("-buildOutput") ?? defaultDir;
            var product = PlayerSettings.productName;
            var company = PlayerSettings.companyName;
            var fullscreen = PlayerSettings.fullScreenMode;
            var resizable = PlayerSettings.resizableWindow;
            var width = PlayerSettings.defaultScreenWidth;
            var height = PlayerSettings.defaultScreenHeight;
            var background = PlayerSettings.runInBackground;
            var compression = PlayerSettings.WebGL.compressionFormat;
            var fallback = PlayerSettings.WebGL.decompressionFallback;
            var ok = false;
            try
            {
                PlayerSettings.productName = "Metr0niks Net Test";
                PlayerSettings.companyName = "kr0";
                PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
                PlayerSettings.resizableWindow = true;
                PlayerSettings.defaultScreenWidth = 1280;
                PlayerSettings.defaultScreenHeight = 720;
                PlayerSettings.runInBackground = true;
                // Gzip with the decompression fallback works on any static host, including itch.io, without server setup.
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
                PlayerSettings.WebGL.decompressionFallback = true;

                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { NetPocSetup.ScenePath },
                    locationPathName = string.IsNullOrEmpty(exe) ? dir : Path.Combine(dir, exe),
                    target = target,
                    options = BuildOptions.None,
                });
                var s = report.summary;
                Debug.Log($"NETPOC build {target}: {s.result}, {s.totalSize / (1024 * 1024)} MB, {s.totalErrors} errors, {s.totalTime.TotalSeconds:F0} s -> {dir}");
                ok = s.result == BuildResult.Succeeded;
            }
            finally
            {
                PlayerSettings.productName = product;
                PlayerSettings.companyName = company;
                PlayerSettings.fullScreenMode = fullscreen;
                PlayerSettings.resizableWindow = resizable;
                PlayerSettings.defaultScreenWidth = width;
                PlayerSettings.defaultScreenHeight = height;
                PlayerSettings.runInBackground = background;
                PlayerSettings.WebGL.compressionFormat = compression;
                PlayerSettings.WebGL.decompressionFallback = fallback;
                AssetDatabase.SaveAssets();
            }
            // Exit only after the finally above has put the player settings back.
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        static string Arg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (var i = 0; i < args.Length - 1; i++)
                if (args[i] == name) return args[i + 1];
            return null;
        }
    }
}
