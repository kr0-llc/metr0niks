using System;
using System.Collections.Generic;
using System.IO;
using Hardlight.Runtime;
using UnityEngine;

namespace Hardlight.Dev
{
    // The playtester's entry point. This assembly exists in the Editor and in development builds only (see the asmdef), so a
    // release build has no console at all. Three ways in:
    //   the console:   backquote in the Editor or a development build
    //   the Unity CLI: unity command eval "Hardlight.Dev.HlDev.Run(\"god on; wave 3\")"
    //   launch flags:  -hlscenario file.json   -hldev "level 3; wave 2; god on"   -hlshots DIR
    // Anything that could write a save first moves the session to a temp folder, so kr0's save is never touched.
    public static class HlDev
    {
        public static readonly DevSession Session = new DevSession();
        static DevConsole console;
        public static DevConsole Console => console ??= new DevConsole(DevContext.Live(), Session);

        /// Runs one or more commands ("a; b") and returns what they said. Safe to call from `unity command eval`.
        public static string Run(string commands)
        {
            var res = Console.Run(commands);
            if (!string.IsNullOrEmpty(res)) Debug.Log("HLDEV " + res);
            return res;
        }

        // ---- launch flags

        public sealed class Args { public string Scenario = "", Dev = "", Shots = ""; public bool Any => Scenario.Length > 0 || Dev.Length > 0; }

        public static Args Parse(IList<string> a)
        {
            var r = new Args();
            string Next(int i) => i + 1 < a.Count ? a[i + 1] : "";
            for (int i = 0; i < a.Count; i++)
                switch (a[i].ToLowerInvariant())
                {
                    case "-hlscenario": r.Scenario = Next(i); i++; break;
                    case "-hldev": r.Dev = Next(i); i++; break;
                    case "-hlshots": r.Shots = Next(i); i++; break;
                }
            return r;
        }

        public static Args Launch { get; private set; } = new Args();

        /// Clears the session's switches and any unfinished script steps. Domain reload is off, so without this `freeze on` (or a half-run script) would outlive the Play that set it.
        public static void ResetFlags() { Session.Flags = default; console?.ClearScript(); console?.NetQueue.Clear(); console?.NetQueue.ClearDeferred(); console?.Checks.Reset(); }

        /// TDD-D50 round 2 (exploit-hunter EX-2, review M1): a new or loaded campaign drops the session's switches (god, noclip, freeze,
        /// infinite), so they never carry into a clean campaign. Idempotent (domain reload is off).
        public static void WireGame() { HlGame.CampaignReplaced -= OnCampaignReplaced; HlGame.CampaignReplaced += OnCampaignReplaced; }
        static void OnCampaignReplaced() { Session.Flags = default; }

        // Before the scene loads, so HlGame.Start already sees the temporary save folder: a dev launch never reads or writes kr0's save.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Early()
        {
            ResetFlags(); WireGame();
            try
            {
                Launch = Parse(Environment.GetCommandLineArgs());
                if (Launch.Scenario.Length > 0) Launch.Scenario = DevConsole.FindScenario(Launch.Scenario);   // a repo-relative repro path works as a flag too (review R2-4)
                if (Launch.Shots.Length > 0) Session.ShotsDir = Launch.Shots;
                if (Launch.Any && HlGame.SaveDirOverride == null)
                {
                    HlGame.SaveDirOverride = Path.Combine(Path.GetTempPath(), "hardlight-dev-" + Guid.NewGuid().ToString("N").Substring(0, 8));
                    Session.Sandboxed = true;
                }
            }
            catch (Exception e) { Debug.LogWarning("[Hardlight.Dev] launch flags: " + e.Message); }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void SpawnHost()
        {
            if (UnityEngine.Object.FindFirstObjectByType<DevHost>() != null) return;
            var go = new GameObject("HlDevHost") { hideFlags = HideFlags.HideInHierarchy };
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<DevHost>();
            go.AddComponent<DevWatch>();
        }
    }

    // Once a frame: drops a co-op lobby deferral this machine can no longer send (DevConsole.DropStaleDeferral). And `check watch on`:
    // runs the invariant oracles (DevChecks) once a raid second, after the frame's ticks, and logs a failure line when it changes
    // ("HLDEV check ..."). Read only: it never touches the raid. Watch is off by default.
    public sealed class DevWatch : MonoBehaviour
    {
        Hardlight.Sim.Raid lastRaid; int lastTick = int.MinValue; string last = "ok";

        void LateUpdate()
        {
            var c = HlDev.Console;
            if (c.DropStaleDeferral()) Debug.Log("HLDEV co-op: the lobby's queued mission side was dropped (left the room, a solo mission or a guest now)");   // review #1, EX-2
            if (!c.Checks.Watch) { lastRaid = null; last = "ok"; return; }
            var r = c.Ctx.Raid; if (r == null) return;
            if (r == lastRaid && r.Tick - lastTick < Metr0niks.Core.FixedClock.Hz) return;
            lastRaid = r; lastTick = r.Tick;
            var res = c.CheckNow();
            if (res != last) { last = res; if (!res.StartsWith("ok", StringComparison.Ordinal)) Debug.Log("HLDEV check tick " + r.Tick + " " + res); }
        }
    }
}
