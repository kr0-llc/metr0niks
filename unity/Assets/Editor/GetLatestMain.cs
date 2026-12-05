using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Metr0niks.EditorTools
{
    // Metr0niks > Get Latest Main: fast-forwards this Editor's checkout (any worktree) to origin/main, then refreshes so Unity recompiles.
    // Safe by design: fetch + merge --ff-only only. Never resets, stashes, checks out or forces; local edits stay, and it refuses when an
    // incoming commit touches a file that has local changes, or when the checkout has commits that are not on main.
    public static class GetLatestMain
    {
        const string Title = "Get Latest Main";
        const int MaxListed = 15;

        [MenuItem("Metr0niks/Get Latest Main", false, 0)]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                if (EditorUtility.DisplayDialog(Title, "The Editor is in Play mode. Stop Play mode, then run Get Latest Main again.", "Stop Play mode", "Cancel"))
                    EditorApplication.isPlaying = false;
                return;
            }
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorUtility.DisplayDialog(Title, "Unity is still compiling or importing. Try again when it is idle.", "OK");
                return;
            }

            string unityDir = Path.GetDirectoryName(Application.dataPath);
            try
            {
                var top = Git(unityDir, "rev-parse --show-toplevel");
                if (top.Code != 0) { Fail("This project is not inside a git checkout.\n\n" + top.Err); return; }
                string repo = top.Out.Trim();

                EditorUtility.DisplayProgressBar(Title, "git fetch origin main", 0.2f);
                var fetch = Git(repo, "fetch origin main", 180000);
                EditorUtility.ClearProgressBar();
                if (fetch.Code != 0) { Fail("git fetch origin main failed. Nothing changed.\n\n" + fetch.Err); return; }

                string head = Git(repo, "rev-parse --short HEAD").Out.Trim();
                string main = Git(repo, "rev-parse --short origin/main").Out.Trim();
                string where = Where(repo);
                if (Git(repo, "rev-list --count HEAD..origin/main").Out.Trim() == "0")
                {
                    EditorUtility.DisplayDialog(Title, $"Already up to date with main ({main}).\n\n{repo}\n{where}", "OK");
                    return;
                }
                if (Git(repo, "merge-base --is-ancestor HEAD origin/main").Code != 0)
                {
                    int ahead = ParseInt(Git(repo, "rev-list --count origin/main..HEAD").Out);
                    Fail($"This checkout ({where}, {head}) has {ahead} commit(s) that are not on main, so it cannot fast-forward. " +
                         "Nothing changed. Merge or rebase by hand, or open this Editor on a checkout of main.");
                    return;
                }

                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

                var incoming = Lines(Git(repo, "diff --name-only HEAD origin/main").Out);
                var local = LocalChanges(repo);
                var clash = local.Where(incoming.Contains).ToList();
                if (clash.Count > 0)
                {
                    Fail("These files have local changes and are also changed on main. Nothing changed; commit, move or revert them yourself, then run this again:\n\n" +
                         List(clash));
                    return;
                }

                var log = Lines(Git(repo, "log --oneline --no-decorate HEAD..origin/main").Out);
                var msg = new StringBuilder();
                msg.AppendLine($"{repo}\n{where}: {head} -> {main}\n");
                msg.AppendLine($"{log.Count} new commit(s), {incoming.Count} file(s) change:");
                msg.AppendLine(List(log));
                if (local.Count > 0)
                    msg.AppendLine($"\nYour {local.Count} local change(s) are kept as they are (none of them is touched by main):\n" + List(local));
                msg.AppendLine("\nUnity recompiles after the update.");
                if (!EditorUtility.DisplayDialog(Title, msg.ToString(), "Update", "Cancel")) return;

                EditorUtility.DisplayProgressBar(Title, "git merge --ff-only origin/main", 0.6f);
                var merge = Git(repo, "merge --ff-only origin/main");
                EditorUtility.ClearProgressBar();
                if (merge.Code != 0) { Fail("git merge --ff-only origin/main failed. Git changes nothing when it refuses.\n\n" + merge.Err + merge.Out); return; }

                string now = Git(repo, "rev-parse --short HEAD").Out.Trim();
                var recent = Git(repo, "log --oneline --no-decorate -n 10").Out.TrimEnd();
                Debug.Log($"[Get Latest Main] {repo}: {head} -> {now}\n{string.Join("\n", log)}");
                EditorUtility.DisplayDialog(Title, $"Updated to main {now}.\n\nRecent commits:\n{recent}\n\nUnity now imports and recompiles.", "OK");
                AssetDatabase.Refresh();
            }
            catch (Exception e)
            {
                EditorUtility.ClearProgressBar();
                Fail("Unexpected error: " + e.Message);
            }
        }

        internal static string Where(string repo)
        {
            var b = Git(repo, "symbolic-ref --short -q HEAD");
            return b.Code == 0 ? "branch " + b.Out.Trim() : "detached HEAD";
        }

        // Paths with uncommitted or untracked changes (porcelain v1, -z so odd names survive; renames report both paths).
        internal static List<string> LocalChanges(string repo)
        {
            var parts = Git(repo, "status --porcelain -z").Out.Split('\0');
            var paths = new List<string>();
            for (int i = 0; i < parts.Length; i++)
            {
                var p = parts[i];
                if (p.Length < 4) continue;
                paths.Add(p.Substring(3));
                if ((p[0] == 'R' || p[0] == 'C') && i + 1 < parts.Length) paths.Add(parts[++i]);
            }
            return paths;
        }

        static List<string> Lines(string s) => s.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();

        static string List(List<string> items)
        {
            var shown = string.Join("\n", items.Take(MaxListed));
            return items.Count > MaxListed ? shown + $"\n... and {items.Count - MaxListed} more" : shown;
        }

        static int ParseInt(string s) => int.TryParse(s.Trim(), out var n) ? n : 0;

        static void Fail(string message)
        {
            Debug.LogError("[Get Latest Main] " + message);
            EditorUtility.DisplayDialog(Title, message, "OK");
        }

        internal struct Result { public int Code; public string Out; public string Err; }

        internal static Result Git(string dir, string args, int timeoutMs = 60000)
        {
            var psi = new ProcessStartInfo("git", args)
            {
                WorkingDirectory = dir,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            };
            psi.EnvironmentVariables["GIT_TERMINAL_PROMPT"] = "0";
            using var p = Process.Start(psi);
            var outTask = p.StandardOutput.ReadToEndAsync();
            var errTask = p.StandardError.ReadToEndAsync();
            if (!p.WaitForExit(timeoutMs))
            {
                try { p.Kill(); } catch { }
                return new Result { Code = -1, Out = "", Err = $"git {args} timed out after {timeoutMs / 1000} s." };
            }
            return new Result { Code = p.ExitCode, Out = outTask.Result, Err = errTask.Result };
        }
    }
}
