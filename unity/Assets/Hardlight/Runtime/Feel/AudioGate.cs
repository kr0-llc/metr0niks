using System;
using UnityEngine;

namespace Hardlight.Runtime.Feel
{
    // Automated runs are silent (kr0 2026-11-13: "start with music off unless you are testing the music or juice"; agents share kr0's
    // computer). Muted while the game runs in batchmode or under the Unity Test Runner (the editor hook sets TestRun), unless the run opts
    // in with the env var METR0NIKS_AUDIO=1 or the command-line arg -audio. Music, sound effects, menu sounds and the listener all ask here.
    public static class AudioGate
    {
        public const string EnvVar = "METR0NIKS_AUDIO", Arg = "-audio";

        /// Set by the editor hook (Runtime/Editor/AudioGateTestHook.cs) while a Test Runner run is active, kept across domain reloads.
        public static bool TestRun;

        static bool? optIn;
        /// METR0NIKS_AUDIO=1 or -audio on this process; read once.
        public static bool OptIn => optIn ??= OptInFrom(Environment.GetEnvironmentVariable(EnvVar), Environment.GetCommandLineArgs());

        static bool? automated;
        /// -hlpreflight or -autopilot on this process (the preflight and smoke players run non-batch); read once.
        public static bool Automated => automated ??= AutomatedFrom(Environment.GetCommandLineArgs());

        public static bool Muted => Decide(Application.isBatchMode, TestRun || Automated, OptIn);

        public static bool AutomatedFrom(string[] args)
        {
            if (args != null) foreach (var a in args) if (string.Equals(a, "-hlpreflight", StringComparison.OrdinalIgnoreCase) || string.Equals(a, "-autopilot", StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        /// The rule: an automated run (batchmode or the test runner) is muted unless it opted in.
        public static bool Decide(bool batchMode, bool testRun, bool optIn) => (batchMode || testRun) && !optIn;

        public static bool OptInFrom(string env, string[] args)
        {
            if (!string.IsNullOrEmpty(env) && env.Trim() != "0" && !env.Trim().Equals("false", StringComparison.OrdinalIgnoreCase)) return true;
            if (args != null) foreach (var a in args) if (string.Equals(a, Arg, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        /// The listener volume to apply: the player's master volume, or 0 in a muted run.
        public static float Listener(float volume) => Muted ? 0f : volume;
    }
}
