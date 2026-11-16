using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Profiling;

namespace Hardlight.Runtime
{
    // The pre-itch preflight probe (tools/playtest/preflight.ps1). It does nothing unless the build is started with
    //   -hlpreflight PATH      write the report here (JSON) and quit
    //   -hlseed N              the raid seed (default 4242), so every preflight plays the same district and waves
    //   -hlpreflightsecs S     seconds of raid to measure (default 90)
    // It plays one solo level-1 raid on the sim autopilot and records: boot time, raid build time, frame times, hitches,
    // memory, error and exception log lines, and every renderer whose shader is missing, unsupported or the pink error
    // shader. The script compares the report with tools/playtest/preflight-budgets.json. Do not pass -autopilot,
    // -quitafter or -shot with it: those wake HlNetBoot, which opens the co-op lobby.
    public sealed class HlPreflightProbe : MonoBehaviour
    {
        [Serializable]
        public sealed class Report
        {
            public string build, unity, gpu, cpu; public int width, height, seed;
            public float bootToFirstFrameS, bootToTitleS, dropInToFirstTickS; public double raidBuildMs;
            public int frames; public float frameAvgMs, frameP50Ms, frameP95Ms, frameP99Ms, frameMaxMs, fpsAvg; public int hitches50Ms, hitches100Ms;
            public int ticks, wave, hashTick; public string raidState, hashAtTick3600 = "";   // hashTick: the tick the hash was read on (3600 unless a slow frame stepped past it)
            public long monoUsedMB, allocatedMB, reservedMB, gfxMB; public int gc0;
            public int renderers, materials, shadersChecked; public List<string> badShaders = new List<string>();
            public int errors, exceptions, warnings; public List<string> firstErrors = new List<string>();
            public bool finished; public string note = "";
        }

        static string outPath; static int seed = 4242; static float raidSecs = 90f;
        static readonly Report rep = new Report();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Early()
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++)
            {
                var k = a[i].ToLowerInvariant();
                if (k == "-hlpreflight") outPath = a[i + 1];
                else if (k == "-hlseed") int.TryParse(a[i + 1], out seed);
                else if (k == "-hlpreflightsecs") float.TryParse(a[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out raidSecs);
            }
            if (string.IsNullOrEmpty(outPath)) return;
            Diag.DisplaySettings.ForceVSyncOff = true;   // VSync off whatever the player's setting, so frame times stay comparable with the pinned budgets
            Application.logMessageReceived += OnLog;
            var go = new GameObject("HlPreflightProbe"); DontDestroyOnLoad(go); go.AddComponent<HlPreflightProbe>();
        }

        static void OnLog(string msg, string stack, LogType type)
        {
            if (type == LogType.Warning) { rep.warnings++; return; }
            if (type == LogType.Log) return;
            if (type == LogType.Exception) rep.exceptions++; else rep.errors++;
            if (rep.firstErrors.Count < 8) rep.firstErrors.Add(type + ": " + (msg.Length > 300 ? msg.Substring(0, 300) : msg));
        }

        enum Step { Boot, Title, Raid, Done }
        Step step; HlGame game; HlRunner run; float raidT, dropT, firstTickT = -1; bool shadersDone, firstFrame;
        readonly List<float> ms = new List<float>(8192);

        void Update()
        {
            float now = Time.realtimeSinceStartup;
            if (!firstFrame) { firstFrame = true; rep.bootToFirstFrameS = now; }
            if (step == Step.Done) return;
            if (game == null) { game = FindFirstObjectByType<HlGame>(); if (game != null) run = game.GetComponent<HlRunner>(); }
            if (game == null || run == null) { if (now > 60f) Finish("no HlGame in the scene after 60 s"); return; }

            if (step == Step.Boot && game.Store != null && game.Phase == Phase.Title && Time.frameCount > 2)   // Store is set in HlGame.Start
            {
                rep.bootToTitleS = now; step = Step.Title;
                game.NewCampaign(); game.SeedText = ""; game.PendingSeed = seed; rep.seed = seed;
                dropT = now; game.DropIn(); run.Autopilot = true; rep.raidBuildMs = run.BuildMs;
                step = Step.Raid; return;
            }
            if (step != Step.Raid) return;
            var raid = run.Raid;
            if (raid == null) return;
            if (firstTickT < 0 && raid.Tick > 0) { firstTickT = now; rep.dropInToFirstTickS = now - dropT; }
            if (firstTickT < 0) { if (now - dropT > 60f) Finish("the raid never ticked within 60 s of drop-in"); return; }

            raidT += Time.unscaledDeltaTime;
            if (raidT > 3f) ms.Add(Time.unscaledDeltaTime * 1000f);       // the first 3 s are load and shader warm-up, budgeted apart
            if (!shadersDone && raidT > 5f) { shadersDone = true; CheckShaders(); }
            if (raid.Tick >= 3600 && rep.hashAtTick3600.Length == 0) { rep.hashTick = raid.Tick; rep.hashAtTick3600 = raid.StateHash().ToString(); }
            rep.ticks = raid.Tick; rep.wave = raid.Wave; rep.raidState = raid.State.ToString();
            if (raidT >= raidSecs) Finish("");
            else if (game.Phase != Phase.Raid) Finish("the raid ended early (" + raid.State + ") at " + raidT.ToString("0") + " s");
        }

        // Every renderer in the loaded scenes, active or not: a shader that is missing, unsupported on this GPU or the error
        // shader draws pink (or nothing) in the build even when the Editor looked right.
        void CheckShaders()
        {
            var seen = new HashSet<Material>();
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                rep.renderers++;
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null || !seen.Add(m)) continue;
                    var s = m.shader;
                    string why = s == null ? "no shader" : s.name == "Hidden/InternalErrorShader" ? "error shader" : !s.isSupported ? "unsupported: " + s.name : null;
                    if (why != null && rep.badShaders.Count < 30) rep.badShaders.Add($"{r.name} / {m.name}: {why}");
                }
            }
            rep.materials = seen.Count;
            foreach (var n in HlShaderRefs.Required)
            {
                rep.shadersChecked++;
                var s = HlShaderRefs.Find(n);
                if (s == null) rep.badShaders.Add(n + ": not in the build");
                else if (!s.isSupported) rep.badShaders.Add(n + ": unsupported on " + SystemInfo.graphicsDeviceName);
            }
        }

        void Finish(string note)
        {
            step = Step.Done; rep.note = note; rep.finished = note.Length == 0;
            if (!shadersDone) { shadersDone = true; CheckShaders(); }
            ms.Sort(); rep.frames = ms.Count;
            if (ms.Count > 0)
            {
                double sum = 0; foreach (var f in ms) { sum += f; if (f > 50f) rep.hitches50Ms++; if (f > 100f) rep.hitches100Ms++; }
                rep.frameAvgMs = (float)(sum / ms.Count); rep.fpsAvg = 1000f / rep.frameAvgMs;
                float P(float q) => ms[Mathf.Clamp(Mathf.CeilToInt(q * ms.Count) - 1, 0, ms.Count - 1)];
                rep.frameP50Ms = P(0.5f); rep.frameP95Ms = P(0.95f); rep.frameP99Ms = P(0.99f); rep.frameMaxMs = ms[ms.Count - 1];
            }
            rep.build = Application.version + " " + (Resources.Load<TextAsset>("HlBuild")?.text ?? "editor");
            rep.unity = Application.unityVersion; rep.gpu = SystemInfo.graphicsDeviceName + " (" + SystemInfo.graphicsDeviceType + ")";
            rep.cpu = SystemInfo.processorType; rep.width = Screen.width; rep.height = Screen.height;
            const long MB = 1024 * 1024;
            rep.monoUsedMB = Profiler.GetMonoUsedSizeLong() / MB; rep.allocatedMB = Profiler.GetTotalAllocatedMemoryLong() / MB;
            rep.reservedMB = Profiler.GetTotalReservedMemoryLong() / MB; rep.gfxMB = Profiler.GetAllocatedMemoryForGraphicsDriver() / MB;
            rep.gc0 = GC.CollectionCount(0);
            try { System.IO.File.WriteAllText(outPath, JsonUtility.ToJson(rep, true)); Debug.Log("HLPREFLIGHT wrote " + outPath); }
            catch (Exception e) { Debug.LogError("HLPREFLIGHT could not write " + outPath + ": " + e.Message); }
            Application.Quit();
        }
    }
}
