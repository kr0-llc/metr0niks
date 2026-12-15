using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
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
        const string Scene = "Assets/Scenes/Metr0niks - Latest Game.unity", IdPath = "Assets/Hardlight/Resources/HlBuild.txt";

        /// Build Settings hold exactly one scene, Metr0niks - Latest Game, first. The Editor's list is written here (never by hand in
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
        public static void Linux() => Build(BuildTarget.StandaloneLinux64, "Builds/Hardlight-Linux64", "Metr0niks-Hardlight.x86_64");   // what preflight.sh and smoke.sh run on Ubuntu
        public static void WebGL() => Build(BuildTarget.WebGL, "Builds/Hardlight-WebGL", "");
        /// macOS universal (Intel + Apple Silicon), Mono: IL2CPP for Mac can't be built off a Mac. Needs the Mac Build Support (Mono)
        /// module. Unsigned and not notarized, so testers clear the quarantine flag once (TESTERS-HARDLIGHT.md).
        public static void MacOS() => Build(BuildTarget.StandaloneOSX, "Builds/Hardlight-Mac", "Metr0niks.app");

        // UnityEditor.OSXStandalone.UserBuildSettings.architecture lives in the Mac module's assembly, which only exists where that
        // module is installed, so it is reached by reflection: this file must compile on Editors without the module.
        static object MacArchitecture(object set)
        {
            var t = Type.GetType("UnityEditor.OSXStandalone.UserBuildSettings, UnityEditor.OSXStandalone.Extensions");
            var p = t?.GetProperty("architecture", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            if (p == null) { Debug.LogWarning("HLBUILD macOS architecture setting not found; building the Editor's default"); return null; }
            var old = p.GetValue(null);
            if (set != null) p.SetValue(null, set is string n ? Enum.Parse(p.PropertyType, n) : set);
            return old;
        }

        /// WebGL only (kr0 2026-12-01, "all the frame rate we can get"): the Code Optimization setting of the WebGL build window, which the project never set,
        /// so a build used whatever the Editor last had (Unity's default favours build time or size, not speed). Reads the current value (a string) and sets
        /// `set` when given (an enum name, "RuntimeSpeed"); returns the value it found, which Build puts back in its finally. LTO ("RuntimeSpeedLTO") is faster
        /// still but needs far more memory and minutes in the linker; not used here.
        static string WebCodeOptimization(string set)
        {
            var t = Type.GetType("UnityEditor.WebGL.UserBuildSettings, UnityEditor.WebGL.Extensions");
            var p = t?.GetProperty("codeOptimization", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            if (p == null) { Debug.LogWarning("HLBUILD WebGL code optimization setting not found; building with the Editor's default"); return null; }
            var old = p.GetValue(null)?.ToString();
            if (set != null) { try { p.SetValue(null, Enum.Parse(p.PropertyType, set)); } catch (Exception e) { Debug.LogWarning("HLBUILD WebGL code optimization " + set + ": " + e.Message); } }
            Debug.Log($"HLBUILD WebGL code optimization: {old} -> {p.GetValue(null)}");
            return old;
        }

        /// Mac only (Mac performance plan, kr0 2026-11-15): Retina off, so a Retina MacBook draws the 1280x720 window at 1280x720 and not
        /// 2560x1440 through the ink, SSAO and bloom passes. Returns the setting it found, which Build puts back in its finally.
        public static bool MacRetinaOff(BuildTarget target)
        {
            bool old = PlayerSettings.macRetinaSupport;
            if (target == BuildTarget.StandaloneOSX) PlayerSettings.macRetinaSupport = false;
            return old;
        }

        // TDD-D36: IL2CPP compiles the sim's C# to C++, and clang may fuse a*b+c into one rounding, which DetMath must
        // never see. Every build passes this (Mono ignores it; WebGL and any IL2CPP player use it), and logs it so the
        // verifier can find it in the build log. A machine that still rounds differently fails DetMath.Fingerprint at the door.
        public const string Il2CppNoFma = "--compiler-flags=-ffp-contract=off";

        static string GitShort()
        {
            try
            {
                var p = new System.Diagnostics.ProcessStartInfo("git", "rev-parse --short=12 HEAD")
                { WorkingDirectory = UnityEngine.Application.dataPath, RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true };
                using (var proc = System.Diagnostics.Process.Start(p))
                {
                    var o = proc.StandardOutput.ReadToEnd().Trim();
                    proc.WaitForExit(2000);
                    return proc.ExitCode == 0 && o.Length > 0 ? o : null;
                }
            }
            catch (System.Exception) { return null; }
        }

        static void Build(BuildTarget target, string defaultDir, string exe)
        {
            SetBuildScenes();
            var dir = Arg("-buildOutput") ?? defaultDir;
            var id = Arg("-hlBuildId") ?? DateTime.Now.ToString("yyyy-MM-dd") + "." + (GitShort() ?? "local");   // co-op needs the exact id (TDD-D60): the commit tells two manual builds apart
            bool dev = Array.IndexOf(Environment.GetCommandLineArgs(), "-hlDevBuild") >= 0;
            // -hlDevConsole: a release build (optimised, no profiler) that still carries the dev console, through the HL_DEVCONSOLE define (the hosted web build, kr0 2026-11-23)
            bool publicConsole = Array.IndexOf(Environment.GetCommandLineArgs(), "-hlPublicConsole") >= 0;   // kr0 2026-12-01 (0bf967f1): the console with its short public command list (HL_PUBLICCONSOLE)
            bool console = publicConsole || Array.IndexOf(Environment.GetCommandLineArgs(), "-hlDevConsole") >= 0;
            PlayerSettings.GetScriptingDefineSymbols(target == BuildTarget.WebGL ? NamedBuildTarget.WebGL : NamedBuildTarget.Standalone, out var definesWas);
            var product = PlayerSettings.productName; var company = PlayerSettings.companyName; var fullscreen = PlayerSettings.fullScreenMode;
            var resizable = PlayerSettings.resizableWindow; var w = PlayerSettings.defaultScreenWidth; var h = PlayerSettings.defaultScreenHeight;
            var background = PlayerSettings.runInBackground; var compression = PlayerSettings.WebGL.compressionFormat; var fallback = PlayerSettings.WebGL.decompressionFallback; var hashNames = PlayerSettings.WebGL.nameFilesAsHashes; var webTemplate = PlayerSettings.WebGL.template;
            bool ok = false; bool retina = PlayerSettings.macRetinaSupport;
            object macArch = target == BuildTarget.StandaloneOSX ? MacArchitecture("x64ARM64") : null;   // universal binary
            var buildTarget = target == BuildTarget.WebGL ? NamedBuildTarget.WebGL : NamedBuildTarget.Standalone;
            var stripping = PlayerSettings.GetManagedStrippingLevel(buildTarget);
            var il2cppArgs = PlayerSettings.GetAdditionalIl2CppArgs();
            string webOptWas = null;
            RequireNeonAdKit();   // the Undercity's ad frames (slice 3b-1): a build without the baked kit fails here, not with missing frames
            WarnDroidKit();       // GDD-D278: the field repair droids draw as plain orbs without the baked Maintenance Orb; a warning, never a stop
            var missingShaders = HlShaderRefs.Missing();
            if (missingShaders.Length > 0)
            {
                Debug.LogError("HLBUILD shaders missing from Resources/HlShaderRefs.asset: " + string.Join(", ", missingShaders));
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }
            try
            {
                File.WriteAllText(IdPath, id); AssetDatabase.ImportAsset(IdPath);
                PlayerSettings.productName = "Metr0niks"; PlayerSettings.companyName = "kr0";
                PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.resizableWindow = true;
                PlayerSettings.defaultScreenWidth = 1280; PlayerSettings.defaultScreenHeight = 720;
                PlayerSettings.SetManagedStrippingLevel(buildTarget, ManagedStrippingLevel.Medium);   // smaller managed code; the LAN smoke test proves Netcode survives it
                retina = MacRetinaOff(target);
                PlayerSettings.runInBackground = true;       // a copy that is not focused must keep stepping (two copies on one PC)
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip; PlayerSettings.WebGL.decompressionFallback = true;
                if (target == BuildTarget.WebGL && Array.IndexOf(Environment.GetCommandLineArgs(), "-hlWebHosted") >= 0)
                {   // tools/web/build.sh (TDD-D44): the hosted web build. Brotli with no JS fallback (the host sends Content-Encoding: br), file names hashed so they cache for a year
                    PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli; PlayerSettings.WebGL.decompressionFallback = false;
                    PlayerSettings.WebGL.nameFilesAsHashes = true;
                    PlayerSettings.WebGL.template = "PROJECT:Metr0niks";   // the Metr0niks page (Assets/WebGLTemplates/Metr0niks): ink and paper look, loading screen, usage events; the hosted build only
                    webOptWas = WebCodeOptimization("RuntimeSpeed");   // code optimised for speed, not size or build time
                }
                if (console && !dev)
                {
                    var withConsole = new List<string>(definesWas ?? new string[0]); if (!withConsole.Contains("HL_DEVCONSOLE")) withConsole.Add("HL_DEVCONSOLE"); if (publicConsole && !withConsole.Contains("HL_PUBLICCONSOLE")) withConsole.Add("HL_PUBLICCONSOLE");
                    PlayerSettings.SetScriptingDefineSymbols(buildTarget, withConsole.ToArray());
                }
                var args = (il2cppArgs ?? "").Contains(Il2CppNoFma) ? il2cppArgs : ((il2cppArgs ?? "") + " " + Il2CppNoFma).Trim();
                PlayerSettings.SetAdditionalIl2CppArgs(args);
                Debug.Log($"HLBUILD IL2CPP args: {args} (backend {PlayerSettings.GetScriptingBackend(buildTarget)})");
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { Scene }, locationPathName = string.IsNullOrEmpty(exe) ? dir : Path.Combine(dir, exe),
                    target = target, options = dev ? BuildOptions.Development : BuildOptions.None,   // -hlDevBuild: a development build carries the dev console (Hardlight/Dev); a release build compiles it out
                });
                var s = report.summary;
                Debug.Log($"HLBUILD {target}{(dev ? " (development, with the dev console)" : console ? " (release, with the dev console)" : "")}: {s.result}, {s.totalSize / (1024 * 1024)} MB, {s.totalErrors} errors, {s.totalTime.TotalSeconds:F0} s, id {id} -> {dir}");
                ok = s.result == BuildResult.Succeeded;
                LogBreakdown(report);
            }
            finally
            {
                PlayerSettings.productName = product; PlayerSettings.companyName = company; PlayerSettings.fullScreenMode = fullscreen;
                PlayerSettings.resizableWindow = resizable; PlayerSettings.defaultScreenWidth = w; PlayerSettings.defaultScreenHeight = h;
                PlayerSettings.SetManagedStrippingLevel(buildTarget, stripping);
                PlayerSettings.SetScriptingDefineSymbols(buildTarget, definesWas ?? new string[0]);
                PlayerSettings.SetAdditionalIl2CppArgs(il2cppArgs ?? "");
                if (webOptWas != null) WebCodeOptimization(webOptWas);
                PlayerSettings.runInBackground = background; PlayerSettings.WebGL.compressionFormat = compression; PlayerSettings.WebGL.decompressionFallback = fallback; PlayerSettings.WebGL.nameFilesAsHashes = hashNames; PlayerSettings.WebGL.template = webTemplate;
                if (macArch != null) MacArchitecture(macArch);
                PlayerSettings.macRetinaSupport = retina;
                if (File.Exists(IdPath)) { AssetDatabase.DeleteAsset(IdPath); }
                AssetDatabase.SaveAssets();
            }
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        /// Fail clear (Neon ads 3b-1): the git-ignored, pack-derived Neon ad kit must be baked (npm run packs:link, then Hardlight > Build > Bake Neon Ad Kit) or the build stops.
        public static void RequireNeonAdKit()
        {
            var kit = AssetDatabase.LoadAssetAtPath<Hardlight.Runtime.Dressing.NeonAdKit>("Assets/Hardlight/Resources/NeonAds/NeonAdKit.asset");
            if (kit == null || kit.pieces == null || kit.pieces.Length < Hardlight.Runtime.Dressing.NeonAdKit.Expected) throw new BuildFailedException(Hardlight.Runtime.Dressing.NeonAdKit.MissingMessage);
        }

        /// GDD-D278: the git-ignored, pack-derived droid kit (Resources/Droids, Hardlight > Build > Bake Droid Kit after npm run packs:link). Missing, the
        /// build still runs and the droids draw as plain orbs (DroidKit's fallback), so this only warns.
        public static bool WarnDroidKit()
        {
            bool ok = AssetDatabase.LoadAssetAtPath<GameObject>(DroidKitBake.OutDir + "/" + Hardlight.Runtime.Droids.DroidKit.RepairName + ".prefab") != null
                && AssetDatabase.LoadAssetAtPath<GameObject>(DroidKitBake.OutDir + "/" + Hardlight.Runtime.Droids.DroidKit.OverclockName + ".prefab") != null;
            if (!ok) Debug.LogWarning("HLBUILD " + Hardlight.Runtime.Droids.DroidKit.MissingLine);
            return ok;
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
