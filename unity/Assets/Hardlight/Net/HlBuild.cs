using Metr0niks.Core;
using UnityEngine;

namespace Hardlight.Netplay
{
    // The build id both machines must share, exactly (TDD-D26, narrowed by TDD-D36; no protocol number since kr0 2026-12-15: no
    // backwards compatibility, so any two builds that differ are refused, whatever changed). The build script writes `date.commit`
    // into Resources/HlBuild.txt. In the Editor there is no file, so the id is "dev-<git short hash>": two Editors on one commit
    // match, two on different commits are refused. With no git (or a player built without the file) it is plain "dev".
    // MathTag is this machine's DetMath fingerprint: two machines on one build whose DetMath output, fused multiply-add or
    // flush-to-zero behaviour differs are refused at the door, never desynced. It does NOT detect a runtime that keeps floats wider
    // than float32 between casts (the probes are cast at every step); desktop players are Mono, whose x64 and ARM64 JIT neither fuse
    // nor widen (unverified until the verifier compares the logged tags). MapTag refuses a peer whose authored map files differ.
    public static class HlBuild
    {
        static string id, mathTag;
        public static string MathTag => mathTag ??= DetMath.Fingerprint().ToString("x16");
        /// <summary>The authored maps' hash (AuthoredMap.HashAll over Sim.District.MapNames), sent in the Hello: a peer with another map file is refused.</summary>
        public static string MapTag => Hardlight.Sim.District.MapsHash().ToString("x16");

        // Logged once at startup, so every player's log carries its build id and math tag (the cross-platform evidence).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void LogTag() => Debug.Log($"[Hardlight.Net] build {Id} math {MathTag}");
        public static string Override;            // tests
        public static string Id
        {
            get
            {
                if (Override != null) return Override;
                if (id != null) return id;
                string s = null;
                try { var t = Resources.Load<TextAsset>("HlBuild"); if (t != null) s = t.text.Trim(); } catch (System.Exception) { }
                if (string.IsNullOrEmpty(s)) s = Application.isEditor && GitShort() is string g ? "dev-" + g : "dev";
                return id = s;
            }
        }

#if UNITY_EDITOR
        static string gitShort;
#endif
        /// The checkout's git short hash (Editor only, where Application.dataPath is inside the repo); null without git.
        public static string GitShort()
        {
#if !UNITY_EDITOR
            return null;
#else
            if (gitShort != null) return gitShort.Length == 0 ? null : gitShort;
            gitShort = "";
            try
            {
                var p = new System.Diagnostics.ProcessStartInfo("git", "rev-parse --short=12 HEAD")
                { WorkingDirectory = Application.dataPath, RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true };
                using (var proc = System.Diagnostics.Process.Start(p))
                {
                    var o = proc.StandardOutput.ReadToEnd().Trim();
                    proc.WaitForExit(2000);
                    if (proc.ExitCode == 0) gitShort = o;
                }
            }
            catch (System.Exception) { }
            return gitShort.Length == 0 ? null : gitShort;
#endif
        }
    }
}
