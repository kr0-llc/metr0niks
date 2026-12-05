using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Metr0niks.EditorTools
{
    // Metr0niks > Check Out Commit...: a small window that puts this Editor's checkout (any worktree) on a chosen commit, tag or branch,
    // picked from the recent commits on main or typed in, and a Back to Latest Main button that returns to the branch the checkout was on
    // and fast-forwards it to origin/main. Safe by design: plain `git checkout` only, never -f, reset, stash or clean. Local changes are
    // listed before anything moves; git carries them along, or refuses and changes nothing when a file would be overwritten.
    public class CheckOutCommit : EditorWindow
    {
        const string Title = "Check Out Commit";
        const int RecentCount = 60;
        const string ReturnKeyPrefix = "Metr0niks.CheckOutCommit.Return.";
        static readonly Regex SafeRef = new Regex(@"^[A-Za-z0-9][A-Za-z0-9._/\-~^@{}]*$");

        struct Commit { public string Hash, Short, When, Author, Subject; }

        string repo, status, target = "", filter = "";
        string headShort, headSubject, where;
        List<Commit> recent = new List<Commit>();
        Vector2 scroll;

        [MenuItem("Metr0niks/Check Out Commit...", false, 1)]
        public static void Open()
        {
            var w = GetWindow<CheckOutCommit>(true, Title);
            w.minSize = new Vector2(560, 420);
            w.Reload(fetch: true);
        }

        void OnEnable()
        {
            if (repo == null) Reload(fetch: false);
        }

        void Reload(bool fetch)
        {
            status = null;
            string unityDir = Path.GetDirectoryName(Application.dataPath);
            var top = GetLatestMain.Git(unityDir, "rev-parse --show-toplevel");
            if (top.Code != 0) { repo = null; status = "This project is not inside a git checkout."; return; }
            repo = top.Out.Trim();

            if (fetch)
            {
                try
                {
                    EditorUtility.DisplayProgressBar(Title, "git fetch origin main --tags", 0.3f);
                    var f = GetLatestMain.Git(repo, "fetch origin main --tags", 180000);
                    if (f.Code != 0) status = "git fetch failed, showing what this checkout already knows.\n" + f.Err.Trim();
                }
                finally { EditorUtility.ClearProgressBar(); }
            }

            headShort = GetLatestMain.Git(repo, "rev-parse --short HEAD").Out.Trim();
            headSubject = GetLatestMain.Git(repo, "log -1 --format=%s").Out.Trim();
            where = GetLatestMain.Where(repo);

            recent.Clear();
            var log = GetLatestMain.Git(repo, $"log origin/main -n {RecentCount} --no-decorate --format=%H%x09%h%x09%ct%x09%an%x09%s");
            foreach (var line in log.Out.Split('\n'))
            {
                var p = line.Split(new[] { '\t' }, 5);
                if (p.Length < 5) continue;
                long.TryParse(p[2], out var t);
                recent.Add(new Commit
                {
                    Hash = p[0], Short = p[1], Author = p[3], Subject = p[4],
                    When = DateTimeOffset.FromUnixTimeSeconds(t).ToLocalTime().ToString("MM-dd HH:mm"),
                });
            }
            Repaint();
        }

        void OnGUI()
        {
            if (repo == null)
            {
                EditorGUILayout.HelpBox(status ?? "No git checkout.", MessageType.Error);
                return;
            }

            EditorGUILayout.LabelField(repo, EditorStyles.miniLabel);
            EditorGUILayout.LabelField($"Now: {where} at {headShort}  {headSubject}", EditorStyles.boldLabel);
            if (!string.IsNullOrEmpty(status)) EditorGUILayout.HelpBox(status, MessageType.Warning);

            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                target = EditorGUILayout.TextField("Commit, tag or branch", target);
                using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(target)))
                    if (GUILayout.Button("Check Out", GUILayout.Width(90))) CheckOut(target.Trim());
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Back to Latest Main")) BackToLatestMain();
                if (GUILayout.Button("Refresh list", GUILayout.Width(100))) Reload(fetch: true);
            }

            EditorGUILayout.Space();
            filter = EditorGUILayout.TextField("Filter", filter);
            EditorGUILayout.LabelField($"Recent commits on main (newest first, {recent.Count}). Click one to check it out.", EditorStyles.miniLabel);

            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (var c in recent)
            {
                if (filter.Length > 0 && c.Subject.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0
                    && !c.Hash.StartsWith(filter, StringComparison.OrdinalIgnoreCase)) continue;
                bool here = c.Short == headShort;
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label(here ? "▶" : "", GUILayout.Width(14));
                    GUILayout.Label(c.Short, EditorStyles.miniBoldLabel, GUILayout.Width(80));
                    GUILayout.Label(c.When, EditorStyles.miniLabel, GUILayout.Width(72));
                    GUILayout.Label(new GUIContent(c.Subject, $"{c.Hash}\n{c.Author}\n{c.Subject}"), EditorStyles.miniLabel, GUILayout.ExpandWidth(true));
                    using (new EditorGUI.DisabledScope(here))
                        if (GUILayout.Button("Check out", EditorStyles.miniButton, GUILayout.Width(70))) { target = c.Short; CheckOut(c.Hash); }
                }
            }
            EditorGUILayout.EndScrollView();
        }

        bool Idle()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(Title, "The Editor is in Play mode. Stop Play mode first.", "OK");
                return false;
            }
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorUtility.DisplayDialog(Title, "Unity is still compiling or importing. Try again when it is idle.", "OK");
                return false;
            }
            return EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
        }

        void CheckOut(string input)
        {
            if (!SafeRef.IsMatch(input)) { Fail($"\"{input}\" does not look like a commit, tag or branch name."); return; }
            if (!Idle()) return;

            bool localBranch = GetLatestMain.Git(repo, $"show-ref --verify --quiet refs/heads/{input}").Code == 0;
            string sha = Resolve(input);
            if (sha == null)
            {
                EditorUtility.DisplayProgressBar(Title, $"git fetch origin {input}", 0.3f);
                var f = GetLatestMain.Git(repo, $"fetch origin {input}", 180000);
                EditorUtility.ClearProgressBar();
                sha = f.Code == 0 ? Resolve("FETCH_HEAD") : null;
                if (sha == null) { Fail($"No commit, tag or branch called \"{input}\" here or on origin. Nothing changed."); return; }
            }

            string what = GetLatestMain.Git(repo, $"log -1 --format=%h%x20%s {sha}").Out.Trim();
            var msg = new StringBuilder();
            msg.AppendLine(localBranch ? $"Switch to branch {input}:\n{what}" : $"Check out (detached HEAD):\n{what}");
            msg.AppendLine($"\nFrom: {where} at {headShort}");
            if (!AddLocalChangesWarning(msg)) return;
            msg.AppendLine("\nUse Back to Latest Main to come back. Unity recompiles after the switch.");
            if (!EditorUtility.DisplayDialog(Title, msg.ToString(), "Check Out", "Cancel")) return;

            RememberReturnBranch();
            Run(localBranch ? $"checkout {input}" : $"checkout --detach {sha}", what);
        }

        void BackToLatestMain()
        {
            if (!Idle()) return;
            EditorUtility.DisplayProgressBar(Title, "git fetch origin main", 0.3f);
            var f = GetLatestMain.Git(repo, "fetch origin main", 180000);
            EditorUtility.ClearProgressBar();
            if (f.Code != 0) { Fail("git fetch origin main failed. Nothing changed.\n\n" + f.Err); return; }
            string mainShort = GetLatestMain.Git(repo, "rev-parse --short origin/main").Out.Trim();

            // Prefer the branch this checkout was on before the first Check Out (main, or a worktree's own branch), then fast-forward it.
            string back = EditorPrefs.GetString(ReturnKeyPrefix + repo, "");
            string current = GetLatestMain.Git(repo, "symbolic-ref --short -q HEAD").Out.Trim();
            if (back.Length > 0 && GetLatestMain.Git(repo, $"show-ref --verify --quiet refs/heads/{back}").Code != 0) back = "";
            if (back.Length == 0) back = current; // on a branch already: just fast-forward it

            var msg = new StringBuilder();
            msg.AppendLine(back.Length > 0
                ? $"Switch back to branch {back}, then fast-forward it to main {mainShort}."
                : $"Check out main {mainShort} (detached HEAD).");
            msg.AppendLine($"\nFrom: {where} at {headShort}");
            if (!AddLocalChangesWarning(msg)) return;
            if (!EditorUtility.DisplayDialog(Title, msg.ToString(), "Go", "Cancel")) return;

            if (back.Length > 0)
            {
                if (back != current)
                {
                    var co = GetLatestMain.Git(repo, $"checkout {back}");
                    if (co.Code != 0) { Fail($"git checkout {back} failed. Git changes nothing when it refuses.\n\n" + co.Err + co.Out); Reload(false); return; }
                }
                var ff = GetLatestMain.Git(repo, "merge --ff-only origin/main");
                EditorPrefs.DeleteKey(ReturnKeyPrefix + repo);
                Reload(false);
                AssetDatabase.Refresh();
                if (ff.Code != 0)
                    Fail($"Back on branch {back} at {headShort}, but it could not fast-forward to main (it has its own commits, or a local change clashes). " +
                         "Merge by hand.\n\n" + ff.Err + ff.Out);
                else
                    Done($"Back on branch {back} at main {headShort}.");
                return;
            }
            EditorPrefs.DeleteKey(ReturnKeyPrefix + repo);
            Run($"checkout --detach {Resolve("origin/main")}", $"main {mainShort}");
        }

        // Lists uncommitted changes to tracked files and asks before going on; git keeps them and refuses if one would be overwritten.
        bool AddLocalChangesWarning(StringBuilder msg)
        {
            var tracked = TrackedChanges();
            if (tracked.Count == 0) return true;
            var warn = $"You have {tracked.Count} uncommitted change(s). Nothing is discarded: git carries them along, " +
                       "or refuses and changes nothing if one of these files differs on the target.\n\n" +
                       string.Join("\n", tracked.Take(12)) + (tracked.Count > 12 ? $"\n... and {tracked.Count - 12} more" : "");
            if (!EditorUtility.DisplayDialog(Title, warn, "Continue", "Cancel")) return false;
            msg.AppendLine($"\nKeeping {tracked.Count} local change(s).");
            return true;
        }

        List<string> TrackedChanges()
        {
            var parts = GetLatestMain.Git(repo, "status --porcelain -z -uno").Out.Split('\0');
            var paths = new List<string>();
            for (int i = 0; i < parts.Length; i++)
            {
                var p = parts[i];
                if (p.Length < 4) continue;
                paths.Add(p.Substring(3));
                if (p[0] == 'R' || p[0] == 'C') i++;
            }
            return paths;
        }

        void RememberReturnBranch()
        {
            string key = ReturnKeyPrefix + repo;
            if (EditorPrefs.HasKey(key)) return; // keep the first branch until Back to Latest Main
            var b = GetLatestMain.Git(repo, "symbolic-ref --short -q HEAD");
            if (b.Code == 0) EditorPrefs.SetString(key, b.Out.Trim());
        }

        string Resolve(string rev)
        {
            var r = GetLatestMain.Git(repo, $"rev-parse --verify --quiet {rev}^{{commit}}");
            return r.Code == 0 ? r.Out.Trim() : null;
        }

        void Run(string args, string what)
        {
            EditorUtility.DisplayProgressBar(Title, "git " + args, 0.6f);
            var r = GetLatestMain.Git(repo, args);
            EditorUtility.ClearProgressBar();
            if (r.Code != 0) { Fail($"git {args} failed. Git changes nothing when it refuses.\n\n" + r.Err + r.Out); return; }
            Reload(false);
            Done($"Now on {what}.");
            AssetDatabase.Refresh();
        }

        void Done(string message)
        {
            Debug.Log($"[Check Out Commit] {repo}: {message}");
            EditorUtility.DisplayDialog(Title, message + "\n\nUnity now imports and recompiles.", "OK");
        }

        static void Fail(string message)
        {
            Debug.LogError("[Check Out Commit] " + message);
            EditorUtility.DisplayDialog(Title, message, "OK");
        }
    }
}
